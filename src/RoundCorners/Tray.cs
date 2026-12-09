using RoundCorners.Core;
using static RoundCorners.Native;

namespace RoundCorners;

/// <summary>Notification area icon and its context menu.</summary>
internal static unsafe class Tray
{
    public const int CommandEnable = 1;
    public const int CommandDisable = 2;
    public const int CommandSettings = 3;
    public const int CommandExit = 4;

    private const uint IconId = 1;

    private static IntPtr s_hwnd;
    private static IntPtr s_icon;
    private static bool s_added;

    /// <summary>Adds the icon. Safe to call again after Explorer restarts (TaskbarCreated).</summary>
    public static void Add(IntPtr hwnd, IntPtr icon, bool enabled)
    {
        s_hwnd = hwnd;
        s_icon = icon;
        NOTIFYICONDATAW data = Create(enabled);
        s_added = Shell_NotifyIconW(NIM_ADD, &data) != 0;
        if (!s_added)
        {
            // Typical at logon before the taskbar exists; TaskbarCreated will trigger another attempt.
            Log.Warn("Cannot add notification area icon yet");
            return;
        }

        data.uVersion = NOTIFYICON_VERSION_4;
        Shell_NotifyIconW(NIM_SETVERSION, &data);
    }

    public static void Update(bool enabled)
    {
        if (s_added)
        {
            NOTIFYICONDATAW data = Create(enabled);
            Shell_NotifyIconW(NIM_MODIFY, &data);
        }
    }

    public static void Remove()
    {
        if (s_added)
        {
            NOTIFYICONDATAW data = Create(false);
            Shell_NotifyIconW(NIM_DELETE, &data);
            s_added = false;
        }
    }

    /// <summary>Shows the context menu and returns the chosen command, or 0.</summary>
    public static int ShowMenu(int x, int y, bool enabled)
    {
        IntPtr menu = CreatePopupMenu();
        if (menu == IntPtr.Zero)
        {
            return 0;
        }

        try
        {
            AppendMenuW(menu, MF_STRING | (enabled ? MF_CHECKED : 0), CommandEnable, "&Enable");
            AppendMenuW(menu, MF_STRING | (enabled ? 0 : MF_CHECKED), CommandDisable, "&Disable");
            AppendMenuW(menu, MF_SEPARATOR, 0, null);
            AppendMenuW(menu, MF_STRING, CommandSettings, "&Settings…");
            AppendMenuW(menu, MF_SEPARATOR, 0, null);
            AppendMenuW(menu, MF_STRING, CommandExit, "E&xit");
            SetMenuDefaultItem(menu, CommandSettings, 0);

            // Required so the menu closes when the user clicks elsewhere.
            SetForegroundWindow(s_hwnd);
            int command = TrackPopupMenuEx(menu, TPM_RETURNCMD | TPM_NONOTIFY | TPM_RIGHTBUTTON | TPM_BOTTOMALIGN,
                x, y, s_hwnd, IntPtr.Zero);
            PostMessageW(s_hwnd, WM_NULL, IntPtr.Zero, IntPtr.Zero);
            return command;
        }
        finally
        {
            DestroyMenu(menu);
        }
    }

    private static NOTIFYICONDATAW Create(bool enabled)
    {
        var data = new NOTIFYICONDATAW
        {
            cbSize = (uint)sizeof(NOTIFYICONDATAW),
            hWnd = s_hwnd,
            uID = IconId,
            uFlags = NIF_MESSAGE | NIF_ICON | NIF_TIP | NIF_SHOWTIP,
            uCallbackMessage = App.WM_APP_TRAY,
            hIcon = s_icon,
        };
        CopyTo(enabled ? "Round Corners" : "Round Corners (disabled)", data.szTip, 128);
        return data;
    }
}
