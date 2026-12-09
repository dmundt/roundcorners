using System.Runtime.InteropServices;
using RoundCorners.Core;
using static RoundCorners.Native;

namespace RoundCorners;

/// <summary>
/// Owns the corner overlay windows. Each enabled monitor gets four tiny layered windows (one per corner),
/// which keeps memory and compositor cost proportional to the radius instead of the screen size.
/// The windows are topmost, click-through, never activated and excluded from screen capture.
/// </summary>
internal static unsafe class Overlays
{
    public const string ClassName = "RoundCorners.Corner";

    private static readonly List<IntPtr> Windows = [];
    private static bool s_affinityWarningLogged;

    public static int Count => Windows.Count;

    public static void RegisterClass() =>
        App.RegisterWindowClass(ClassName, &WndProc, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero);

    /// <summary>Reconciles the overlay windows with the configuration and monitor layout, then redraws them.</summary>
    public static void Apply(AppConfig config, IReadOnlyList<MonitorInfo> monitors)
    {
        try
        {
            List<CornerPlacement> corners = CornerLayout.Plan(config, monitors);
            while (Windows.Count > corners.Count)
            {
                DestroyWindow(Windows[^1]);
                Windows.RemoveAt(Windows.Count - 1);
            }

            if (corners.Count == 0)
            {
                return;
            }

            using var renderer = new CornerRenderer();
            for (int i = 0; i < corners.Count; i++)
            {
                if (i == Windows.Count)
                {
                    IntPtr hwnd = CreateCornerWindow();
                    if (hwnd == IntPtr.Zero)
                    {
                        Log.Error($"Cannot create corner window (error {Marshal.GetLastPInvokeError()})");
                        break;
                    }

                    Windows.Add(hwnd);
                }

                Draw(Windows[i], corners[i], renderer, config.ColorRgb);
            }

            BringToFront();
        }
        catch (Exception ex)
        {
            Log.Error("Cannot draw corner overlays", ex);
        }
    }

    /// <summary>Re-asserts the topmost position (other topmost windows such as the taskbar may have moved above).</summary>
    public static void BringToFront()
    {
        foreach (IntPtr hwnd in Windows)
        {
            SetWindowPos(hwnd, HWND_TOPMOST, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE | SWP_NOOWNERZORDER);
        }
    }

    public static void DestroyAll()
    {
        foreach (IntPtr hwnd in Windows)
        {
            DestroyWindow(hwnd);
        }

        Windows.Clear();
    }

    private static IntPtr CreateCornerWindow()
    {
        IntPtr hwnd = CreateWindowExW(
            WS_EX_LAYERED | WS_EX_TRANSPARENT | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE | WS_EX_TOPMOST,
            ClassName, "RoundCorners corner", WS_POPUP, 0, 0, 0, 0,
            IntPtr.Zero, IntPtr.Zero, App.Instance, IntPtr.Zero);

        // Physical rounded corners never show up in screenshots or recordings; neither should ours.
        if (hwnd != IntPtr.Zero && SetWindowDisplayAffinity(hwnd, WDA_EXCLUDEFROMCAPTURE) == 0 && !s_affinityWarningLogged)
        {
            s_affinityWarningLogged = true;
            Log.Warn($"SetWindowDisplayAffinity failed (error {Marshal.GetLastPInvokeError()}); corners will appear in screenshots");
        }

        return hwnd;
    }

    private static void Draw(IntPtr hwnd, CornerPlacement corner, CornerRenderer renderer, uint rgb)
    {
        int size = corner.Bounds.Width;
        IntPtr dc = CreateCompatibleDC(IntPtr.Zero);
        if (dc == IntPtr.Zero)
        {
            throw new InvalidOperationException("CreateCompatibleDC failed.");
        }

        IntPtr bitmap = IntPtr.Zero;
        IntPtr previous = IntPtr.Zero;
        try
        {
            var header = new BITMAPINFOHEADER
            {
                biSize = (uint)sizeof(BITMAPINFOHEADER),
                biWidth = size,
                biHeight = -size, // top-down
                biPlanes = 1,
                biBitCount = 32,
            };
            void* bits;
            bitmap = CreateDIBSection(dc, &header, 0, &bits, IntPtr.Zero, 0);
            if (bitmap == IntPtr.Zero)
            {
                throw new InvalidOperationException("CreateDIBSection failed.");
            }

            previous = SelectObject(dc, bitmap);
            renderer.Render(dc, size, corner.Corner, rgb);

            var position = new POINT { X = corner.Bounds.Left, Y = corner.Bounds.Top };
            var extent = new SIZE { Cx = size, Cy = size };
            var source = default(POINT);
            var blend = new BLENDFUNCTION { SourceConstantAlpha = 255, AlphaFormat = AC_SRC_ALPHA };
            if (UpdateLayeredWindow(hwnd, IntPtr.Zero, &position, &extent, dc, &source, 0, &blend, ULW_ALPHA) == 0)
            {
                Log.Warn($"UpdateLayeredWindow failed (error {Marshal.GetLastPInvokeError()})");
            }

            ShowWindow(hwnd, SW_SHOWNOACTIVATE);
        }
        finally
        {
            if (previous != IntPtr.Zero)
            {
                SelectObject(dc, previous);
            }

            if (bitmap != IntPtr.Zero)
            {
                DeleteObject(bitmap);
            }

            DeleteDC(dc);
        }
    }

    [UnmanagedCallersOnly]
    private static IntPtr WndProc(IntPtr hwnd, uint msg, IntPtr wParam, IntPtr lParam)
    {
        switch (msg)
        {
            case WM_NCHITTEST:
                return HTTRANSPARENT;
            case WM_MOUSEACTIVATE:
                return MA_NOACTIVATE;
            case WM_DPICHANGED:
            case WM_DISPLAYCHANGE:
                // Ignore the suggested rectangle; re-layout everything once things settle.
                App.ScheduleRebuild();
                return IntPtr.Zero;
            case WM_CLOSE:
                // Lifetime is owned by the application, not by external WM_CLOSE requests.
                return IntPtr.Zero;
            default:
                return DefWindowProcW(hwnd, msg, wParam, lParam);
        }
    }
}
