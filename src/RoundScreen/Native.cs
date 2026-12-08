using System.Runtime.InteropServices;

namespace RoundScreen;

#pragma warning disable SA1307, SA1310, IDE1006 // Win32 names are kept as documented.

[StructLayout(LayoutKind.Sequential)]
internal struct POINT
{
    public int X;
    public int Y;
}

[StructLayout(LayoutKind.Sequential)]
internal struct SIZE
{
    public int Cx;
    public int Cy;
}

[StructLayout(LayoutKind.Sequential)]
internal struct RECT
{
    public int Left;
    public int Top;
    public int Right;
    public int Bottom;
}

[StructLayout(LayoutKind.Sequential)]
internal struct MSG
{
    public IntPtr Hwnd;
    public uint Message;
    public IntPtr WParam;
    public IntPtr LParam;
    public uint Time;
    public POINT Pt;
    public uint Private;
}

[StructLayout(LayoutKind.Sequential)]
internal unsafe struct WNDCLASSEXW
{
    public uint cbSize;
    public uint style;
    public delegate* unmanaged<IntPtr, uint, IntPtr, IntPtr, IntPtr> lpfnWndProc;
    public int cbClsExtra;
    public int cbWndExtra;
    public IntPtr hInstance;
    public IntPtr hIcon;
    public IntPtr hCursor;
    public IntPtr hbrBackground;
    public char* lpszMenuName;
    public char* lpszClassName;
    public IntPtr hIconSm;
}

[StructLayout(LayoutKind.Sequential)]
internal struct BLENDFUNCTION
{
    public byte BlendOp;
    public byte BlendFlags;
    public byte SourceConstantAlpha;
    public byte AlphaFormat;
}

[StructLayout(LayoutKind.Sequential)]
internal struct BITMAPINFOHEADER
{
    public uint biSize;
    public int biWidth;
    public int biHeight;
    public ushort biPlanes;
    public ushort biBitCount;
    public uint biCompression;
    public uint biSizeImage;
    public int biXPelsPerMeter;
    public int biYPelsPerMeter;
    public uint biClrUsed;
    public uint biClrImportant;
}

[StructLayout(LayoutKind.Sequential)]
internal unsafe struct MONITORINFOEXW
{
    public uint cbSize;
    public RECT rcMonitor;
    public RECT rcWork;
    public uint dwFlags;
    public fixed char szDevice[32];
}

[StructLayout(LayoutKind.Sequential)]
internal unsafe struct DISPLAY_DEVICEW
{
    public uint cb;
    public fixed char DeviceName[32];
    public fixed char DeviceString[128];
    public uint StateFlags;
    public fixed char DeviceID[128];
    public fixed char DeviceKey[128];
}

[StructLayout(LayoutKind.Sequential)]
internal unsafe struct NOTIFYICONDATAW
{
    public uint cbSize;
    public IntPtr hWnd;
    public uint uID;
    public uint uFlags;
    public uint uCallbackMessage;
    public IntPtr hIcon;
    public fixed char szTip[128];
    public uint dwState;
    public uint dwStateMask;
    public fixed char szInfo[256];
    public uint uVersion;
    public fixed char szInfoTitle[64];
    public uint dwInfoFlags;
    public Guid guidItem;
    public IntPtr hBalloonIcon;
}

[StructLayout(LayoutKind.Sequential)]
internal struct INITCOMMONCONTROLSEX
{
    public uint dwSize;
    public uint dwICC;
}

[StructLayout(LayoutKind.Sequential)]
internal unsafe struct CHOOSECOLORW
{
    public uint lStructSize;
    public IntPtr hwndOwner;
    public IntPtr hInstance;
    public uint rgbResult;
    public uint* lpCustColors;
    public uint Flags;
    public IntPtr lCustData;
    public IntPtr lpfnHook;
    public IntPtr lpTemplateName;
}

/// <summary>Win32 declarations used by RoundScreen. Only what is needed.</summary>
internal static unsafe partial class Native
{
    // Window styles
    public const uint WS_POPUP = 0x80000000;
    public const uint WS_CHILD = 0x40000000;
    public const uint WS_VISIBLE = 0x10000000;
    public const uint WS_BORDER = 0x00800000;
    public const uint WS_CAPTION = 0x00C00000;
    public const uint WS_SYSMENU = 0x00080000;
    public const uint WS_MINIMIZEBOX = 0x00020000;
    public const uint WS_TABSTOP = 0x00010000;

    public const uint WS_EX_TOPMOST = 0x00000008;
    public const uint WS_EX_TRANSPARENT = 0x00000020;
    public const uint WS_EX_TOOLWINDOW = 0x00000080;
    public const uint WS_EX_CONTROLPARENT = 0x00010000;
    public const uint WS_EX_LAYERED = 0x00080000;
    public const uint WS_EX_NOACTIVATE = 0x08000000;

    // Control styles
    public const uint BS_PUSHBUTTON = 0x0;
    public const uint BS_DEFPUSHBUTTON = 0x1;
    public const uint BS_AUTOCHECKBOX = 0x3;
    public const uint SS_LEFT = 0x0;
    public const uint SS_RIGHT = 0x2;
    public const uint TBS_NOTICKS = 0x10;

    // Messages
    public const uint WM_NULL = 0x0000;
    public const uint WM_DESTROY = 0x0002;
    public const uint WM_CLOSE = 0x0010;
    public const uint WM_QUERYENDSESSION = 0x0011;
    public const uint WM_ENDSESSION = 0x0016;
    public const uint WM_MOUSEACTIVATE = 0x0021;
    public const uint WM_SETFONT = 0x0030;
    public const uint WM_CONTEXTMENU = 0x007B;
    public const uint WM_DISPLAYCHANGE = 0x007E;
    public const uint WM_NCHITTEST = 0x0084;
    public const uint WM_COMMAND = 0x0111;
    public const uint WM_TIMER = 0x0113;
    public const uint WM_HSCROLL = 0x0114;
    public const uint WM_CTLCOLORSTATIC = 0x0138;
    public const uint WM_POWERBROADCAST = 0x0218;
    public const uint WM_DPICHANGED = 0x02E0;
    public const uint WM_APP = 0x8000;

    public const uint BM_GETCHECK = 0x00F0;
    public const uint BM_SETCHECK = 0x00F1;
    public const uint TBM_GETPOS = 0x0400;
    public const uint TBM_SETPOS = 0x0405;
    public const uint TBM_SETRANGEMIN = 0x0407;
    public const uint TBM_SETRANGEMAX = 0x0408;
    public const uint TBM_SETPAGESIZE = 0x0415;
    public const uint TBM_SETLINESIZE = 0x0417;

    public const int TB_THUMBTRACK = 5;
    public const int TB_ENDTRACK = 8;
    public const int BN_CLICKED = 0;
    public const int IDOK = 1;
    public const int IDCANCEL = 2;
    public const int HTTRANSPARENT = -1;
    public const int MA_NOACTIVATE = 3;
    public const int PBT_APMRESUMEAUTOMATIC = 0x12;

    // ShowWindow / SetWindowPos
    public const int SW_SHOWNORMAL = 1;
    public const int SW_SHOWNOACTIVATE = 4;
    public const int SW_RESTORE = 9;
    public const uint SWP_NOSIZE = 0x0001;
    public const uint SWP_NOMOVE = 0x0002;
    public const uint SWP_NOZORDER = 0x0004;
    public const uint SWP_NOACTIVATE = 0x0010;
    public const uint SWP_NOOWNERZORDER = 0x0200;
    public static readonly IntPtr HWND_TOPMOST = -1;

    // Layered windows
    public const uint ULW_ALPHA = 0x2;
    public const byte AC_SRC_ALPHA = 0x1;
    public const uint WDA_EXCLUDEFROMCAPTURE = 0x11;

    // Menus
    public const uint MF_STRING = 0x0000;
    public const uint MF_CHECKED = 0x0008;
    public const uint MF_SEPARATOR = 0x0800;
    public const uint TPM_RIGHTBUTTON = 0x0002;
    public const uint TPM_BOTTOMALIGN = 0x0020;
    public const uint TPM_NONOTIFY = 0x0080;
    public const uint TPM_RETURNCMD = 0x0100;

    // Shell notify icon
    public const uint NIM_ADD = 0;
    public const uint NIM_MODIFY = 1;
    public const uint NIM_DELETE = 2;
    public const uint NIM_SETVERSION = 4;
    public const uint NIF_MESSAGE = 0x01;
    public const uint NIF_ICON = 0x02;
    public const uint NIF_TIP = 0x04;
    public const uint NIF_SHOWTIP = 0x80;
    public const uint NOTIFYICON_VERSION_4 = 4;
    public const int NIN_SELECT = 0x0400;
    public const int NIN_KEYSELECT = 0x0401;

    // Misc
    public const uint MONITOR_DEFAULTTONEAREST = 2;
    public const uint MONITORINFOF_PRIMARY = 1;
    public const uint EDD_GET_DEVICE_INTERFACE_NAME = 1;
    public const int MDT_EFFECTIVE_DPI = 0;
    public const uint EVENT_SYSTEM_FOREGROUND = 0x0003;
    public const uint WINEVENT_OUTOFCONTEXT = 0x0000;
    public const uint WINEVENT_SKIPOWNPROCESS = 0x0002;
    public const uint ICC_BAR_CLASSES = 0x0004;
    public const uint ICC_STANDARD_CLASSES = 0x4000;
    public const uint CC_RGBINIT = 0x1;
    public const uint CC_FULLOPEN = 0x2;
    public const int COLOR_BTNFACE = 15;
    public const int IDI_APPLICATION = 32512;
    public const int IDC_ARROW = 32512;
    public const int LIM_SMALL = 0;
    public const int LIM_LARGE = 1;
    public const uint MB_ICONERROR = 0x10;
    public const uint RESTART_NO_CRASH = 1;
    public const uint RESTART_NO_HANG = 2;
    public const uint RESTART_NO_REBOOT = 8;
    public static readonly IntPtr DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2 = -4;

    public static int LoWord(IntPtr value) => (int)((long)value & 0xFFFF);

    public static int HiWord(IntPtr value) => (int)(((long)value >> 16) & 0xFFFF);

    /// <summary>Signed low word, for screen coordinates.</summary>
    public static int SignedLoWord(IntPtr value) => (short)((long)value & 0xFFFF);

    public static int SignedHiWord(IntPtr value) => (short)(((long)value >> 16) & 0xFFFF);

    /// <summary>Copies a string into a fixed-size, NUL-terminated buffer, truncating if needed.</summary>
    public static void CopyTo(string value, char* buffer, int capacity)
    {
        int length = Math.Min(value.Length, capacity - 1);
        value.AsSpan(0, length).CopyTo(new Span<char>(buffer, capacity));
        buffer[length] = '\0';
    }

    // user32
    [LibraryImport("user32.dll", SetLastError = true)]
    public static partial ushort RegisterClassExW(WNDCLASSEXW* wc);

    [LibraryImport("user32.dll", SetLastError = true, StringMarshalling = StringMarshalling.Utf16)]
    public static partial IntPtr CreateWindowExW(uint exStyle, string className, string? windowName, uint style,
        int x, int y, int width, int height, IntPtr parent, IntPtr menu, IntPtr instance, IntPtr param);

    [LibraryImport("user32.dll")]
    public static partial int DestroyWindow(IntPtr hwnd);

    [LibraryImport("user32.dll")]
    public static partial IntPtr DefWindowProcW(IntPtr hwnd, uint msg, IntPtr wParam, IntPtr lParam);

    [LibraryImport("user32.dll")]
    public static partial int GetMessageW(MSG* msg, IntPtr hwnd, uint filterMin, uint filterMax);

    [LibraryImport("user32.dll")]
    public static partial int TranslateMessage(MSG* msg);

    [LibraryImport("user32.dll")]
    public static partial IntPtr DispatchMessageW(MSG* msg);

    [LibraryImport("user32.dll")]
    public static partial int IsDialogMessageW(IntPtr dialog, MSG* msg);

    [LibraryImport("user32.dll")]
    public static partial int PostMessageW(IntPtr hwnd, uint msg, IntPtr wParam, IntPtr lParam);

    [LibraryImport("user32.dll")]
    public static partial IntPtr SendMessageW(IntPtr hwnd, uint msg, IntPtr wParam, IntPtr lParam);

    [LibraryImport("user32.dll")]
    public static partial void PostQuitMessage(int exitCode);

    [LibraryImport("user32.dll")]
    public static partial int ShowWindow(IntPtr hwnd, int cmd);

    [LibraryImport("user32.dll")]
    public static partial int EnableWindow(IntPtr hwnd, int enable);

    [LibraryImport("user32.dll")]
    public static partial IntPtr GetDlgItem(IntPtr dialog, int id);

    [LibraryImport("user32.dll")]
    public static partial int SetWindowPos(IntPtr hwnd, IntPtr insertAfter, int x, int y, int cx, int cy, uint flags);

    [LibraryImport("user32.dll")]
    public static partial int GetWindowRect(IntPtr hwnd, RECT* rect);

    [LibraryImport("user32.dll", StringMarshalling = StringMarshalling.Utf16)]
    public static partial int SetWindowTextW(IntPtr hwnd, string text);

    [LibraryImport("user32.dll")]
    public static partial int InvalidateRect(IntPtr hwnd, RECT* rect, int erase);

    [LibraryImport("user32.dll", SetLastError = true)]
    public static partial int UpdateLayeredWindow(IntPtr hwnd, IntPtr hdcDst, POINT* pptDst, SIZE* psize,
        IntPtr hdcSrc, POINT* pptSrc, uint crKey, BLENDFUNCTION* blend, uint flags);

    [LibraryImport("user32.dll", SetLastError = true)]
    public static partial int SetWindowDisplayAffinity(IntPtr hwnd, uint affinity);

    [LibraryImport("user32.dll")]
    public static partial int EnumDisplayMonitors(IntPtr hdc, RECT* clip,
        delegate* unmanaged<IntPtr, IntPtr, RECT*, IntPtr, int> callback, IntPtr data);

    [LibraryImport("user32.dll")]
    public static partial int GetMonitorInfoW(IntPtr monitor, MONITORINFOEXW* info);

    [LibraryImport("user32.dll")]
    public static partial IntPtr MonitorFromPoint(POINT pt, uint flags);

    [LibraryImport("user32.dll")]
    public static partial int EnumDisplayDevicesW(char* device, uint index, DISPLAY_DEVICEW* displayDevice, uint flags);

    [LibraryImport("user32.dll", StringMarshalling = StringMarshalling.Utf16)]
    public static partial uint RegisterWindowMessageW(string name);

    [LibraryImport("user32.dll")]
    public static partial nuint SetTimer(IntPtr hwnd, nuint id, uint elapse, IntPtr timerProc);

    [LibraryImport("user32.dll")]
    public static partial int KillTimer(IntPtr hwnd, nuint id);

    [LibraryImport("user32.dll")]
    public static partial IntPtr CreatePopupMenu();

    [LibraryImport("user32.dll", StringMarshalling = StringMarshalling.Utf16)]
    public static partial int AppendMenuW(IntPtr menu, uint flags, nuint id, string? text);

    [LibraryImport("user32.dll")]
    public static partial int SetMenuDefaultItem(IntPtr menu, uint item, uint byPosition);

    [LibraryImport("user32.dll")]
    public static partial int TrackPopupMenuEx(IntPtr menu, uint flags, int x, int y, IntPtr hwnd, IntPtr tpm);

    [LibraryImport("user32.dll")]
    public static partial int DestroyMenu(IntPtr menu);

    [LibraryImport("user32.dll")]
    public static partial int SetForegroundWindow(IntPtr hwnd);

    [LibraryImport("user32.dll")]
    public static partial int AllowSetForegroundWindow(uint processId);

    [LibraryImport("user32.dll")]
    public static partial uint GetWindowThreadProcessId(IntPtr hwnd, uint* processId);

    [LibraryImport("user32.dll")]
    public static partial int GetCursorPos(POINT* point);

    [LibraryImport("user32.dll")]
    public static partial IntPtr LoadIconW(IntPtr instance, IntPtr name);

    [LibraryImport("user32.dll")]
    public static partial IntPtr LoadCursorW(IntPtr instance, IntPtr name);

    [LibraryImport("user32.dll", StringMarshalling = StringMarshalling.Utf16)]
    public static partial IntPtr FindWindowW(string className, string? windowName);

    [LibraryImport("user32.dll")]
    public static partial uint GetDpiForWindow(IntPtr hwnd);

    [LibraryImport("user32.dll")]
    public static partial int AdjustWindowRectExForDpi(RECT* rect, uint style, int menu, uint exStyle, uint dpi);

    [LibraryImport("user32.dll")]
    public static partial int SetProcessDpiAwarenessContext(IntPtr context);

    [LibraryImport("user32.dll", StringMarshalling = StringMarshalling.Utf16)]
    public static partial int MessageBoxW(IntPtr hwnd, string text, string caption, uint type);

    [LibraryImport("user32.dll")]
    public static partial IntPtr SetWinEventHook(uint eventMin, uint eventMax, IntPtr module,
        delegate* unmanaged<IntPtr, uint, IntPtr, int, int, uint, uint, void> callback,
        uint processId, uint threadId, uint flags);

    [LibraryImport("user32.dll")]
    public static partial int UnhookWinEvent(IntPtr hook);

    // gdi32
    [LibraryImport("gdi32.dll")]
    public static partial IntPtr CreateCompatibleDC(IntPtr hdc);

    [LibraryImport("gdi32.dll")]
    public static partial int DeleteDC(IntPtr hdc);

    [LibraryImport("gdi32.dll")]
    public static partial IntPtr CreateDIBSection(IntPtr hdc, BITMAPINFOHEADER* info, uint usage, void** bits,
        IntPtr section, uint offset);

    [LibraryImport("gdi32.dll")]
    public static partial IntPtr SelectObject(IntPtr hdc, IntPtr obj);

    [LibraryImport("gdi32.dll")]
    public static partial int DeleteObject(IntPtr obj);

    [LibraryImport("gdi32.dll")]
    public static partial IntPtr CreateSolidBrush(uint colorRef);

    [LibraryImport("gdi32.dll", StringMarshalling = StringMarshalling.Utf16)]
    public static partial IntPtr CreateFontW(int height, int width, int escapement, int orientation, int weight,
        uint italic, uint underline, uint strikeOut, uint charSet, uint outPrecision, uint clipPrecision,
        uint quality, uint pitchAndFamily, string faceName);

    // shell32
    [LibraryImport("shell32.dll")]
    public static partial int Shell_NotifyIconW(uint message, NOTIFYICONDATAW* data);

    // shcore
    [LibraryImport("shcore.dll")]
    public static partial int GetDpiForMonitor(IntPtr monitor, int dpiType, uint* dpiX, uint* dpiY);

    // comctl32 / comdlg32
    [LibraryImport("comctl32.dll")]
    public static partial int InitCommonControlsEx(INITCOMMONCONTROLSEX* init);

    [LibraryImport("comctl32.dll")]
    public static partial int LoadIconMetric(IntPtr instance, IntPtr name, int metric, IntPtr* icon);

    [LibraryImport("comdlg32.dll")]
    public static partial int ChooseColorW(CHOOSECOLORW* chooseColor);

    // kernel32
    [LibraryImport("kernel32.dll")]
    public static partial IntPtr GetModuleHandleW(IntPtr moduleName);

    [LibraryImport("kernel32.dll", StringMarshalling = StringMarshalling.Utf16)]
    public static partial int RegisterApplicationRestart(string? commandLine, uint flags);
}
