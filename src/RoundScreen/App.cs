using System.Runtime.InteropServices;
using RoundScreen.Core;
using static RoundScreen.Native;

namespace RoundScreen;

/// <summary>
/// Application core: a hidden top-level window receives display, power, session and tray notifications.
/// Everything runs on the UI thread; nothing runs while idle (no polling, no redraw loop).
/// </summary>
internal static unsafe class App
{
    public const string MainClassName = "RoundScreen.Main";
    public const uint WM_APP_TRAY = WM_APP + 1;

    private const nuint RebuildTimerId = 1;
    private const uint RebuildDelayMs = 300;

    private static IntPtr s_main;
    private static IntPtr s_icon;
    private static IntPtr s_smallIcon;
    private static IntPtr s_foregroundHook;
    private static uint s_taskbarCreatedMessage;
    private static bool s_configDirty;

    public static IntPtr Instance { get; private set; }

    public static AppConfig Config { get; private set; } = new();

    public static IReadOnlyList<MonitorInfo> Monitors { get; private set; } = [];

    public static int Run(bool showSettings)
    {
        Instance = GetModuleHandleW(IntPtr.Zero);
        SetProcessDpiAwarenessContext(DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2); // No-op when the manifest already did it.
        var icc = new INITCOMMONCONTROLSEX { dwSize = (uint)sizeof(INITCOMMONCONTROLSEX), dwICC = ICC_BAR_CLASSES | ICC_STANDARD_CLASSES };
        InitCommonControlsEx(&icc);
        LoadIcons();

        Config = ConfigStore.Load();
        Config.ExecutablePath = Environment.ProcessPath ?? Config.ExecutablePath;
        ConfigStore.Save(Config);
        ApplyStartupRegistration();

        RegisterWindowClass(MainClassName, &MainWndProc, s_icon, s_smallIcon, IntPtr.Zero, IntPtr.Zero);
        Overlays.RegisterClass();
        SettingsWindow.RegisterClass(s_icon, s_smallIcon);

        s_main = CreateWindowExW(WS_EX_TOOLWINDOW, MainClassName, "RoundScreen", WS_POPUP, 0, 0, 0, 0,
            IntPtr.Zero, IntPtr.Zero, Instance, IntPtr.Zero);
        if (s_main == IntPtr.Zero)
        {
            throw new InvalidOperationException($"Cannot create main window (error {Marshal.GetLastPInvokeError()}).");
        }

        s_taskbarCreatedMessage = RegisterWindowMessageW("TaskbarCreated");
        Tray.Add(s_main, s_smallIcon, Config.Enabled);
        Rebuild();

        // Other topmost windows (e.g. the taskbar) jump above us when activated; re-assert on foreground changes.
        s_foregroundHook = SetWinEventHook(EVENT_SYSTEM_FOREGROUND, EVENT_SYSTEM_FOREGROUND, IntPtr.Zero,
            &OnForegroundChanged, 0, 0, WINEVENT_OUTOFCONTEXT | WINEVENT_SKIPOWNPROCESS);

        // Let Restart Manager restart us after an installer upgrade, but never after crashes/hangs.
        RegisterApplicationRestart(null, RESTART_NO_CRASH | RESTART_NO_HANG | RESTART_NO_REBOOT);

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
    public static void ChangeConfig(Action<AppConfig> change, bool persist = true)
    {
        bool startWithWindows = Config.StartWithWindows;
        change(Config);
        Config.Normalize();

        if (Config.StartWithWindows != startWithWindows)
        {
            ApplyStartupRegistration();
        }

        Overlays.Apply(Config, Monitors);
        Tray.Update(Config.Enabled);
        SettingsWindow.Sync();
        s_configDirty = true;
        if (persist)
        {
            SaveConfig();
        }
    }

    private static void ReloadConfiguration()
    {
        Config = ConfigStore.Load();
        Config.ExecutablePath = Environment.ProcessPath ?? Config.ExecutablePath;
        ConfigStore.Save(Config);
        ApplyStartupRegistration();
        Overlays.Apply(Config, Monitors);
        Tray.Update(Config.Enabled);
        SettingsWindow.Sync();
    }

    public static void SaveConfig()
    {
        if (s_configDirty && ConfigStore.Save(Config))
        {
            s_configDirty = false;
        }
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

    private static void ApplyStartupRegistration()
    {
        try
        {
            StartupRegistration.Apply(Config.StartWithWindows, Environment.ProcessPath);
        }
        catch (Exception ex)
        {
            Log.Error("Cannot update Start with Windows registration", ex);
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
        if (ControlMessages.ConfigurationChanged != 0 && msg == ControlMessages.ConfigurationChanged)
        {
            ReloadConfiguration();
            return IntPtr.Zero;
        }

        if (ControlMessages.ShowSettingsRequested != 0 && msg == ControlMessages.ShowSettingsRequested)
        {
            SettingsWindow.Show();
            return IntPtr.Zero;
        }

        if (msg == s_taskbarCreatedMessage && msg != 0)
        {
            Tray.Add(s_main, s_smallIcon, Config.Enabled);
            return IntPtr.Zero;
        }

        switch (msg)
        {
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
