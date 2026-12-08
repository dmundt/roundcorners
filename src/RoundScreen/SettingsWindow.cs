using System.Runtime.InteropServices;
using RoundScreen.Core;
using static RoundScreen.Native;

namespace RoundScreen;

/// <summary>
/// Small native settings window. Every change applies immediately; there is no OK/Apply step.
/// Controls are recreated when the DPI or the monitor list changes, which keeps layout code trivial.
/// </summary>
internal static unsafe class SettingsWindow
{
    private const string ClassName = "RoundScreen.Settings";
    private const string Title = "RoundScreen Settings";

    private const int EnableId = 100;
    private const int RadiusId = 101;
    private const int RadiusValueId = 102;
    private const int SwatchId = 103;
    private const int ChooseColorId = 104;
    private const int StartupId = 105;
    private const int PresetFirstId = 110;
    private const int MonitorFirstId = 200;

    private const int ClientWidth = 360;
    private const int Margin = 16;

    private static readonly (string Text, int Radius)[] Presets =
        [("Small", 16), ("Medium", 24), ("Large", 36), ("OLED", 48)];

    private static readonly uint[] s_customColors = new uint[16];
    private static readonly List<IntPtr> s_controls = [];
    private static readonly List<string> s_monitorIds = [];

    private static IntPtr s_hwnd;
    private static IntPtr s_font;
    private static IntPtr s_swatchBrush;
    private static uint s_swatchColor = uint.MaxValue;
    private static uint s_dpi = 96;

    public static IntPtr Handle => s_hwnd;

    public static void RegisterClass(IntPtr icon, IntPtr smallIcon) =>
        App.RegisterWindowClass(ClassName, &WndProc, icon, smallIcon,
            LoadCursorW(IntPtr.Zero, IDC_ARROW), COLOR_BTNFACE + 1);

    public static void Show()
    {
        if (s_hwnd != IntPtr.Zero)
        {
            ShowWindow(s_hwnd, SW_RESTORE);
            SetForegroundWindow(s_hwnd);
            return;
        }

        // Open on the monitor that has the mouse cursor (where the tray icon was clicked).
        POINT cursor;
        if (GetCursorPos(&cursor) == 0)
        {
            Log.Error($"Cannot locate mouse cursor (error {Marshal.GetLastPInvokeError()})");
            return;
        }

        IntPtr monitor = MonitorFromPoint(cursor, MONITOR_DEFAULTTONEAREST);
        var info = new MONITORINFOEXW { cbSize = (uint)sizeof(MONITORINFOEXW) };
        if (GetMonitorInfoW(monitor, &info) == 0)
        {
            Log.Error($"Cannot find settings monitor (error {Marshal.GetLastPInvokeError()})");
            return;
        }

        RECT work = info.rcWork;
        int x = work.Left + ((work.Right - work.Left) / 2);
        int y = work.Top + ((work.Bottom - work.Top) / 2);
        SIZE size = WindowSize(96, 0);

        s_hwnd = CreateWindowExW(WS_EX_CONTROLPARENT, ClassName, Title, Style, x, y, size.Cx, size.Cy,
            IntPtr.Zero, IntPtr.Zero, App.Instance, IntPtr.Zero);
        if (s_hwnd == IntPtr.Zero)
        {
            Log.Error($"Cannot create settings window (error {Marshal.GetLastPInvokeError()})");
            return;
        }

        uint dpi = GetDpiForWindow(s_hwnd);
        if (dpi == 0)
        {
            Log.Error("Cannot query settings window DPI");
            DestroyWindow(s_hwnd);
            return;
        }
        int height = CreateControls(dpi);
        size = WindowSize(dpi, height);
        x = work.Left + (work.Right - work.Left - size.Cx) / 2;
        y = work.Top + (work.Bottom - work.Top - size.Cy) / 2;
        SetWindowPos(s_hwnd, IntPtr.Zero, x, y, size.Cx, size.Cy, SWP_NOZORDER | SWP_NOACTIVATE);

        ShowWindow(s_hwnd, SW_SHOWNORMAL);
        SetForegroundWindow(s_hwnd);
    }

    /// <summary>Updates control states after the configuration changed elsewhere.</summary>
    public static void Sync()
    {
        if (s_hwnd == IntPtr.Zero)
        {
            return;
        }

        AppConfig config = App.Config;
        SetCheck(EnableId, config.Enabled);
        SetCheck(StartupId, config.StartWithWindows);
        SetWindowTextW(Control(StartupId), App.StartupRegistrationFailed
            ? "Start with &Windows (update failed)"
            : "Start with &Windows");
        SendMessageW(Control(RadiusId), TBM_SETPOS, 1, config.Radius);
        SetWindowTextW(Control(RadiusValueId), $"{config.Radius} px");
        for (int i = 0; i < s_monitorIds.Count; i++)
        {
            SetCheck(MonitorFirstId + i, !config.ExcludedMonitors.Contains(s_monitorIds[i]));
        }

        if (config.ColorRgb != s_swatchColor)
        {
            InvalidateRect(Control(SwatchId), null, 1);
        }
    }

    /// <summary>Rebuilds the monitor checkboxes after the display layout changed.</summary>
    public static void MonitorsChanged()
    {
        if (s_hwnd != IntPtr.Zero)
        {
            int height = CreateControls(s_dpi);
            RECT rect;
            GetWindowRect(s_hwnd, &rect);
            SIZE size = WindowSize(s_dpi, height);
            SetWindowPos(s_hwnd, IntPtr.Zero, rect.Left, rect.Top, size.Cx, size.Cy, SWP_NOZORDER | SWP_NOACTIVATE);
        }
    }

    private const uint Style = WS_CAPTION | WS_SYSMENU | WS_MINIMIZEBOX;

    private static int Scale(int value, uint dpi) => (int)((value * dpi + 48) / 96);

    private static SIZE WindowSize(uint dpi, int clientHeight)
    {
        var rect = new RECT { Right = Scale(ClientWidth, dpi), Bottom = Scale(clientHeight, dpi) };
        AdjustWindowRectExForDpi(&rect, Style, 0, WS_EX_CONTROLPARENT, dpi);
        return new SIZE { Cx = rect.Right - rect.Left, Cy = rect.Bottom - rect.Top };
    }

    private static int CreateControls(uint dpi)
    {
        DestroyControls();
        s_dpi = dpi;
        s_font = CreateFontW(-Scale(12, dpi), 0, 0, 0, 400, 0, 0, 0, 1, 0, 0, 5, 0, "Segoe UI");

        AppConfig config = App.Config;
        const int width = ClientWidth - (2 * Margin);
        int y = Margin;

        Add("BUTTON", "&Enable rounded corners", BS_AUTOCHECKBOX | WS_TABSTOP, EnableId, Margin, y, width, 20);
        y += 36;

        Add("STATIC", "Corner &radius", SS_LEFT, 0, Margin, y, 200, 20);
        Add("STATIC", $"{config.Radius} px", SS_RIGHT, RadiusValueId, ClientWidth - Margin - 80, y, 80, 20);
        y += 22;

        IntPtr slider = Add("msctls_trackbar32", null, TBS_NOTICKS | WS_TABSTOP, RadiusId, Margin - 6, y, width + 12, 30);
        SendMessageW(slider, TBM_SETRANGEMIN, 0, AppConfig.MinRadius);
        SendMessageW(slider, TBM_SETRANGEMAX, 0, AppConfig.MaxRadius);
        SendMessageW(slider, TBM_SETLINESIZE, 0, 1);
        SendMessageW(slider, TBM_SETPAGESIZE, 0, 5);
        y += 34;

        int presetWidth = (width - ((Presets.Length - 1) * 8)) / Presets.Length;
        for (int i = 0; i < Presets.Length; i++)
        {
            Add("BUTTON", $"{Presets[i].Text} ({Presets[i].Radius})", BS_PUSHBUTTON | WS_TABSTOP,
                PresetFirstId + i, Margin + (i * (presetWidth + 8)), y, presetWidth, 26);
        }

        y += 44;
        Add("STATIC", "Corner color", SS_LEFT, 0, Margin, y + 4, 160, 20);
        Add("STATIC", null, SS_LEFT | WS_BORDER, SwatchId, ClientWidth - Margin - 130, y, 26, 26);
        Add("BUTTON", "&Choose…", BS_PUSHBUTTON | WS_TABSTOP, ChooseColorId, ClientWidth - Margin - 96, y, 96, 26);
        y += 42;

        Add("STATIC", "Show corners on these monitors:", SS_LEFT, 0, Margin, y, width, 20);
        y += 24;
        s_monitorIds.Clear();
        foreach (MonitorInfo monitor in App.Monitors)
        {
            Add("BUTTON", MonitorCatalog.Describe(monitor), BS_AUTOCHECKBOX | WS_TABSTOP,
                MonitorFirstId + s_monitorIds.Count, Margin + 8, y, width - 8, 20);
            s_monitorIds.Add(monitor.Id);
            y += 24;
        }

        y += 12;
        Add("BUTTON", "Start with &Windows", BS_AUTOCHECKBOX | WS_TABSTOP, StartupId, Margin, y, width, 20);
        y += 38;
        Add("BUTTON", "Close", BS_DEFPUSHBUTTON | WS_TABSTOP, IDCANCEL, ClientWidth - Margin - 88, y, 88, 26);

        Sync();
        return y + 26 + Margin;
    }

    private static IntPtr Add(string className, string? text, uint style, int id, int x, int y, int width, int height)
    {
        IntPtr hwnd = CreateWindowExW(0, className, text, WS_CHILD | WS_VISIBLE | style,
            Scale(x, s_dpi), Scale(y, s_dpi), Scale(width, s_dpi), Scale(height, s_dpi),
            s_hwnd, id, App.Instance, IntPtr.Zero);
        SendMessageW(hwnd, WM_SETFONT, s_font, 0);
        s_controls.Add(hwnd);
        return hwnd;
    }

    private static void DestroyControls()
    {
        foreach (IntPtr control in s_controls)
        {
            DestroyWindow(control);
        }

        s_controls.Clear();
        if (s_font != IntPtr.Zero)
        {
            DeleteObject(s_font);
            s_font = IntPtr.Zero;
        }
    }

    private static IntPtr Control(int id) => GetDlgItem(s_hwnd, id);

    private static void SetCheck(int id, bool check) => SendMessageW(Control(id), BM_SETCHECK, check ? 1 : 0, 0);

    private static bool IsChecked(int id) => SendMessageW(Control(id), BM_GETCHECK, 0, 0) == 1;

    private static void OnCommand(int id)
    {
        switch (id)
        {
            case EnableId:
                App.ChangeConfig(c => c.Enabled = IsChecked(EnableId));
                break;
            case StartupId:
                App.ChangeConfig(c => c.StartWithWindows = IsChecked(StartupId));
                break;
            case ChooseColorId:
                ChooseCornerColor();
                break;
            case IDOK:
            case IDCANCEL:
                DestroyWindow(s_hwnd);
                break;
            case >= PresetFirstId when id < PresetFirstId + Presets.Length:
                int radius = Presets[id - PresetFirstId].Radius;
                App.ChangeConfig(c => c.Radius = radius);
                break;
            case >= MonitorFirstId when id < MonitorFirstId + s_monitorIds.Count:
                string monitorId = s_monitorIds[id - MonitorFirstId];
                bool include = IsChecked(id);
                App.ChangeConfig(c =>
                {
                    c.ExcludedMonitors.Remove(monitorId);
                    if (!include)
                    {
                        c.ExcludedMonitors.Add(monitorId);
                    }
                });
                break;
        }
    }

    private static void ChooseCornerColor()
    {
        uint rgb = App.Config.ColorRgb;
        fixed (uint* custom = s_customColors)
        {
            var cc = new CHOOSECOLORW
            {
                lStructSize = (uint)sizeof(CHOOSECOLORW),
                hwndOwner = s_hwnd,
                rgbResult = ToColorRef(rgb),
                lpCustColors = custom,
                Flags = CC_RGBINIT | CC_FULLOPEN,
            };
            if (ChooseColorW(&cc) != 0)
            {
                uint chosen = ToColorRef(cc.rgbResult); // COLORREF <-> RGB swap is symmetric.
                App.ChangeConfig(c => c.Color = AppConfig.FormatColor(chosen));
            }
        }
    }

    private static uint ToColorRef(uint rgb) => ((rgb & 0xFF) << 16) | (rgb & 0xFF00) | ((rgb >> 16) & 0xFF);

    private static IntPtr SwatchBrush()
    {
        uint rgb = App.Config.ColorRgb;
        if (s_swatchBrush == IntPtr.Zero || rgb != s_swatchColor)
        {
            if (s_swatchBrush != IntPtr.Zero)
            {
                DeleteObject(s_swatchBrush);
            }

            s_swatchBrush = CreateSolidBrush(ToColorRef(rgb));
            s_swatchColor = rgb;
        }

        return s_swatchBrush;
    }

    private static void OnDestroy()
    {
        DestroyControls();
        if (s_swatchBrush != IntPtr.Zero)
        {
            DeleteObject(s_swatchBrush);
            s_swatchBrush = IntPtr.Zero;
            s_swatchColor = uint.MaxValue;
        }

        s_monitorIds.Clear();
        s_hwnd = IntPtr.Zero;
        App.SaveConfig();
    }

    private static IntPtr HandleMessage(IntPtr hwnd, uint msg, IntPtr wParam, IntPtr lParam)
    {
        switch (msg)
        {
            case WM_COMMAND when HiWord(wParam) == BN_CLICKED:
                OnCommand(LoWord(wParam));
                return IntPtr.Zero;
            case WM_HSCROLL when lParam != IntPtr.Zero && lParam == Control(RadiusId):
                int radius = (int)SendMessageW(lParam, TBM_GETPOS, 0, 0);
                bool done = LoWord(wParam) == TB_ENDTRACK;
                if (radius != App.Config.Radius || done)
                {
                    App.ChangeConfig(c => c.Radius = radius, persist: done);
                }

                return IntPtr.Zero;
            case WM_CTLCOLORSTATIC when lParam == Control(SwatchId):
                return SwatchBrush();
            case WM_DPICHANGED:
                var suggested = (RECT*)lParam;
                int height = CreateControls((uint)HiWord(wParam));
                SIZE size = WindowSize(s_dpi, height);
                SetWindowPos(hwnd, IntPtr.Zero, suggested->Left, suggested->Top, size.Cx, size.Cy,
                    SWP_NOZORDER | SWP_NOACTIVATE);
                return IntPtr.Zero;
            case WM_CLOSE:
                DestroyWindow(hwnd);
                return IntPtr.Zero;
            case WM_DESTROY:
                OnDestroy();
                return IntPtr.Zero;
            default:
                return DefWindowProcW(hwnd, msg, wParam, lParam);
        }
    }

    [UnmanagedCallersOnly]
    private static IntPtr WndProc(IntPtr hwnd, uint msg, IntPtr wParam, IntPtr lParam)
    {
        try
        {
            return HandleMessage(hwnd, msg, wParam, lParam);
        }
        catch (Exception ex)
        {
            Log.Error($"Error handling settings message 0x{msg:X4}", ex);
            return DefWindowProcW(hwnd, msg, wParam, lParam);
        }
    }
}
