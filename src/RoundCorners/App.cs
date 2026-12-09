using System.Runtime.InteropServices;
using RoundCorners.Core;
using static RoundCorners.Native;

namespace RoundCorners;

/// <summary>
/// Application core: a hidden top-level window receives display, power, session and tray notifications.
/// Everything runs on the UI thread; nothing runs while idle (no polling, no redraw loop).
/// </summary>
internal static unsafe class App
{
    public const uint WM_APP_TRAY = WM_APP + 1;

    private const uint WM_APP_WARNING = WM_APP + 2;
    private const int SaveWarning = 1;
    private const int StartupWarning = 2;
    private const nuint RebuildTimerId = 1;
    private const uint RebuildDelayMs = 300;

    private static IntPtr s_main;
    private static IntPtr s_icon;
    private static IntPtr s_smallIcon;
    private static IntPtr s_foregroundHook;
    private static uint s_taskbarCreatedMessage;
    private static bool s_configDirty;
    private static bool s_saveWarningIssued;
    private static bool s_startupWarningIssued;
    private static bool s_shuttingDown;

    public static IntPtr Instance { get; private set; }

    public static AppConfig Config { get; private set; } = new();

    public static IReadOnlyList<MonitorInfo> Monitors { get; private set; } = [];

    public static bool StartupRegistrationFailed { get; private set; }

    public static int Run(bool showSettings, bool enable)
    {
        Instance = GetModuleHandleW(IntPtr.Zero);
        SetProcessDpiAwarenessContext(DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2); // No-op when the manifest already did it.
        var icc = new INITCOMMONCONTROLSEX { dwSize = (uint)sizeof(INITCOMMONCONTROLSEX), dwICC = ICC_BAR_CLASSES | ICC_STANDARD_CLASSES };
        InitCommonControlsEx(&icc);
        LoadIcons();

        Config = ConfigStore.Load();
        if (enable)
        {
            Config.Enabled = true;
        }

        s_configDirty = !ConfigStore.Save(Config);
        if (s_configDirty && enable)
        {
            throw new IOException("Cannot save enabled state.");
        }
        bool startupRegistered = ApplyStartupRegistration();

        RegisterWindowClass(ControlMessages.MainWindowClass, &MainWndProc, s_icon, s_smallIcon, IntPtr.Zero, IntPtr.Zero);
        Overlays.RegisterClass();
        SettingsWindow.RegisterClass(s_icon, s_smallIcon);

        s_main = CreateWindowExW(WS_EX_TOOLWINDOW, ControlMessages.MainWindowClass, "RoundCorners", WS_POPUP, 0, 0, 0, 0,
            IntPtr.Zero, IntPtr.Zero, Instance, IntPtr.Zero);
        if (s_main == IntPtr.Zero)
        {
            throw new InvalidOperationException($"Cannot create main window (error {Marshal.GetLastPInvokeError()}).");
        }

        s_taskbarCreatedMessage = RegisterWindowMessageW("TaskbarCreated");
        Tray.Add(s_main, s_smallIcon, Config.Enabled);
        Rebuild();
        if (s_configDirty)
        {
            QueueWarning(SaveWarning);
        }

        if (!startupRegistered)
        {
            QueueWarning(StartupWarning);
        }

        // Other topmost windows (e.g. the taskbar) jump above us when activated; re-assert on foreground changes.
        s_foregroundHook = SetWinEventHook(EVENT_SYSTEM_FOREGROUND, EVENT_SYSTEM_FOREGROUND, IntPtr.Zero,
            &OnForegroundChanged, 0, 0, WINEVENT_OUTOFCONTEXT | WINEVENT_SKIPOWNPROCESS);

        // Restart Manager can restore this instance after an upgrade in the same user session.
        int restartResult = RegisterApplicationRestart(Program.RestartArgument,
            RESTART_NO_CRASH | RESTART_NO_HANG | RESTART_NO_REBOOT);
        if (restartResult < 0)
        {
            Log.Warn($"Cannot register for restart (HRESULT 0x{restartResult:X8})");
        }

        Log.Info($"Started: {Monitors.Count} monitor(s), {Overlays.Count} corner window(s)");
        if (showSettings)
        {
            SettingsWindow.Show();
        }

        RunMessageLoop();
        Shutdown();
        Log.Info("Exited");
        return 0;
    }

    /// <summary>Applies a configuration change immediately. Use persist: false for high-frequency changes.</summary>
    public static bool ChangeConfig(Action<AppConfig> change, bool persist = true)
    {
        bool startWithWindows = Config.StartWithWindows;
        bool wasEnabled = Config.Enabled;
        string[] excludedMonitors = [.. Config.ExcludedMonitors];
        change(Config);
        Config.Normalize();

        bool startupRegistered = true;
        if (Config.StartWithWindows != startWithWindows && !ApplyStartupRegistration())
        {
            Config.StartWithWindows = startWithWindows;
            startupRegistered = false;
            QueueWarning(StartupWarning);
        }

        s_configDirty = true;
        if (Config.Enabled && (!wasEnabled || !Config.ExcludedMonitors.SequenceEqual(excludedMonitors)))
        {
            Monitors = MonitorCatalog.Enumerate();
        }

        Overlays.Apply(Config, Monitors);
        Tray.Update(Config.Enabled);
        SettingsWindow.Sync();
        return (!persist || SaveConfig()) && startupRegistered;
    }

    public static bool SaveConfig()
    {
        if (!s_configDirty)
        {
            return true;
        }

        if (ConfigStore.Save(Config))
        {
            s_configDirty = false;
            s_saveWarningIssued = false;
            return true;
        }

        QueueWarning(SaveWarning);
        return false;
    }

    /// <summary>Coalesces bursts of display notifications into a single rebuild.</summary>
    public static void ScheduleRebuild()
    {
        if (s_main != IntPtr.Zero)
        {
            SetTimer(s_main, RebuildTimerId, RebuildDelayMs, IntPtr.Zero);
        }
    }

    public static void Exit()
    {
        s_shuttingDown = true;
        // Close settings first: this also ends a modal color dialog it owns, so its nested loop cannot swallow WM_QUIT.
        if (SettingsWindow.Handle != IntPtr.Zero)
        {
            DestroyWindow(SettingsWindow.Handle);
        }

        if (s_main != IntPtr.Zero)
        {
            DestroyWindow(s_main);
        }
    }

    public static void RegisterWindowClass(string name, delegate* unmanaged<IntPtr, uint, IntPtr, IntPtr, IntPtr> wndProc,
        IntPtr icon, IntPtr smallIcon, IntPtr cursor, IntPtr background)
    {
        fixed (char* className = name)
        {
            var wc = new WNDCLASSEXW
            {
                cbSize = (uint)sizeof(WNDCLASSEXW),
                lpfnWndProc = wndProc,
                hInstance = Instance,
                hIcon = icon,
                hIconSm = smallIcon,
                hCursor = cursor,
                hbrBackground = background,
                lpszClassName = className,
            };
            if (RegisterClassExW(&wc) == 0)
            {
                throw new InvalidOperationException($"Cannot register window class {name} (error {Marshal.GetLastPInvokeError()}).");
            }
        }
    }

    private static void RunMessageLoop()
    {
        MSG msg;
        int result;
        // s_main is cleared on WM_DESTROY; checking it also ends the loop if a nested modal loop consumed WM_QUIT.
        while (s_main != IntPtr.Zero && (result = GetMessageW(&msg, IntPtr.Zero, 0, 0)) != 0)
        {
            if (result == -1)
            {
                Log.Error($"GetMessage failed (error {Marshal.GetLastPInvokeError()})");
                break;
            }

            IntPtr settings = SettingsWindow.Handle;
            if (settings != IntPtr.Zero && IsDialogMessageW(settings, &msg) != 0)
            {
                continue;
            }

            TranslateMessage(&msg);
            DispatchMessageW(&msg);
        }
    }

    private static void Shutdown()
    {
        s_shuttingDown = true;
        if (s_foregroundHook != IntPtr.Zero)
        {
            UnhookWinEvent(s_foregroundHook);
            s_foregroundHook = IntPtr.Zero;
        }

        if (SettingsWindow.Handle != IntPtr.Zero)
        {
            DestroyWindow(SettingsWindow.Handle);
        }

        Tray.Remove();
        Overlays.DestroyAll();
        SaveConfig();
    }

    private static void Rebuild()
    {
        Monitors = MonitorCatalog.Enumerate();
        Overlays.Apply(Config, Monitors);
        SettingsWindow.MonitorsChanged();
    }

    private static bool ApplyStartupRegistration()
    {
        try
        {
            StartupRegistration.Apply(Config.StartWithWindows, Environment.ProcessPath);
            StartupRegistrationFailed = false;
            s_startupWarningIssued = false;
            return true;
        }
        catch (Exception ex)
        {
            Log.Error("Cannot update Start with Windows registration", ex);
            StartupRegistrationFailed = true;
            return false;
        }
    }

    private static void QueueWarning(int warning)
    {
        if (s_main == IntPtr.Zero || s_shuttingDown ||
            (warning == SaveWarning ? s_saveWarningIssued : s_startupWarningIssued))
        {
            return;
        }

        if (PostMessageW(s_main, WM_APP_WARNING, warning, IntPtr.Zero) == 0)
        {
            Log.Error($"Cannot queue warning (error {Marshal.GetLastPInvokeError()})");
            return;
        }

        if (warning == SaveWarning)
        {
            s_saveWarningIssued = true;
        }
        else
        {
            s_startupWarningIssued = true;
        }
    }

    private static void LoadIcons()
    {
        // The .NET SDK embeds ApplicationIcon as icon group 32512.
        IntPtr icon;
        s_smallIcon = LoadIconMetric(Instance, IDI_APPLICATION, LIM_SMALL, &icon) >= 0 ? icon : LoadIconW(IntPtr.Zero, IDI_APPLICATION);
        s_icon = LoadIconMetric(Instance, IDI_APPLICATION, LIM_LARGE, &icon) >= 0 ? icon : LoadIconW(IntPtr.Zero, IDI_APPLICATION);
    }

    private static void HandleTrayMessage(IntPtr wParam, IntPtr lParam)
    {
        switch (LoWord(lParam))
        {
            case (int)WM_CONTEXTMENU:
                HandleCommand(Tray.ShowMenu(SignedLoWord(wParam), SignedHiWord(wParam), Config.Enabled));
                break;
            case NIN_SELECT:
            case NIN_KEYSELECT:
                SettingsWindow.Show();
                break;
        }
    }

    private static void HandleCommand(int command)
    {
        switch (command)
        {
            case Tray.CommandEnable:
                ChangeConfig(c => c.Enabled = true);
                break;
            case Tray.CommandDisable:
                ChangeConfig(c => c.Enabled = false);
                break;
            case Tray.CommandSettings:
                SettingsWindow.Show();
                break;
            case Tray.CommandExit:
                Exit();
                break;
        }
    }

    private static IntPtr HandleMainMessage(IntPtr hwnd, uint msg, IntPtr wParam, IntPtr lParam)
    {
        if (ControlMessages.ShowSettingsRequested != 0 && msg == ControlMessages.ShowSettingsRequested)
        {
            SettingsWindow.Show();
            return IntPtr.Zero;
        }

        if (ControlMessages.EnableRequested != 0 && msg == ControlMessages.EnableRequested)
        {
            return ChangeConfig(c => c.Enabled = true) ? (IntPtr)1 : IntPtr.Zero;
        }

        if (msg == s_taskbarCreatedMessage && msg != 0)
        {
            Tray.Add(s_main, s_smallIcon, Config.Enabled);
            return IntPtr.Zero;
        }

        switch (msg)
        {
            case WM_APP_WARNING:
                if (!s_shuttingDown &&
                    (wParam == SaveWarning ? s_configDirty : s_startupWarningIssued))
                {
                    string message = wParam == SaveWarning
                        ? "Settings could not be saved. Changes remain active in memory and will be retried."
                        : "Start with Windows could not be updated.";
                    MessageBoxW(s_main, $"{message}\n\nDetails: {Log.FilePath}", "RoundCorners", MB_ICONERROR);
                }

                return IntPtr.Zero;
            case WM_APP_TRAY:
                HandleTrayMessage(wParam, lParam);
                return IntPtr.Zero;
            case WM_DISPLAYCHANGE:
            case WM_DPICHANGED:
                ScheduleRebuild();
                return IntPtr.Zero;
            case WM_POWERBROADCAST:
                if (wParam == PBT_APMRESUMEAUTOMATIC)
                {
                    ScheduleRebuild();
                }

                return 1;
            case WM_TIMER when wParam == (IntPtr)RebuildTimerId:
                KillTimer(hwnd, RebuildTimerId);
                Rebuild();
                return IntPtr.Zero;
            case WM_QUERYENDSESSION:
                return 1;
            case WM_ENDSESSION:
                if (wParam != IntPtr.Zero)
                {
                    Exit();
                }

                return IntPtr.Zero;
            case WM_CLOSE:
                Exit();
                return IntPtr.Zero;
            case WM_DESTROY:
                s_main = IntPtr.Zero;
                PostQuitMessage(0);
                return IntPtr.Zero;
            default:
                return DefWindowProcW(hwnd, msg, wParam, lParam);
        }
    }

    [UnmanagedCallersOnly]
    private static IntPtr MainWndProc(IntPtr hwnd, uint msg, IntPtr wParam, IntPtr lParam)
    {
        try
        {
            return HandleMainMessage(hwnd, msg, wParam, lParam);
        }
        catch (Exception ex)
        {
            Log.Error($"Error handling message 0x{msg:X4}", ex);
            return DefWindowProcW(hwnd, msg, wParam, lParam);
        }
    }

    [UnmanagedCallersOnly]
    private static void OnForegroundChanged(IntPtr hook, uint eventType, IntPtr hwnd, int objectId, int childId, uint thread, uint time)
    {
        try
        {
            Overlays.BringToFront();
        }
        catch (Exception ex)
        {
            Log.Error("Cannot bring corners to front", ex);
        }
    }
}
