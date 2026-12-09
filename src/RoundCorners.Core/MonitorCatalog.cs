using System.Runtime.InteropServices;

namespace RoundCorners.Core;

/// <summary>Enumerates attached monitors and describes them for the settings UI.</summary>
public static unsafe partial class MonitorCatalog
{
    private const uint EDD_GET_DEVICE_INTERFACE_NAME = 0x00000001;
    private const uint MONITORINFOF_PRIMARY = 0x00000001;
    private const uint WS_POPUP = 0x80000000;
    private const uint WS_EX_TOOLWINDOW = 0x00000080;
    private const uint WS_EX_NOACTIVATE = 0x08000000;

    public static List<MonitorInfo> Enumerate()
    {
        var state = new EnumerationState();
        GCHandle handle = GCHandle.Alloc(state);
        try
        {
            int result = EnumDisplayMonitors(IntPtr.Zero, null, &Collect, GCHandle.ToIntPtr(handle));
            if (state.Error is not null)
            {
                throw new InvalidOperationException("Cannot collect display monitors.", state.Error);
            }

            if (result == 0)
            {
                throw new InvalidOperationException("Cannot enumerate display monitors.");
            }

            Dictionary<string, string> friendlyNames = MonitorFriendlyNames.Read();
            var monitors = new List<MonitorInfo>(state.Handles.Count);
            foreach (IntPtr monitor in state.Handles)
            {
                if (TryGetInfo(monitor, out MonitorInfo info))
                {
                    if (friendlyNames.TryGetValue(info.Id, out string? friendlyName))
                    {
                        info = info with { FriendlyName = friendlyName };
                    }
                    monitors.Add(info);
                }
            }

            monitors.Sort((a, b) => a.Bounds.Left != b.Bounds.Left
                ? a.Bounds.Left.CompareTo(b.Bounds.Left)
                : a.Bounds.Top.CompareTo(b.Bounds.Top));
            return monitors;
        }
        finally
        {
            handle.Free();
        }
    }

    public static string Describe(MonitorInfo monitor)
    {
        string number = new(monitor.DeviceName.Reverse().TakeWhile(char.IsAsciiDigit).Reverse().ToArray());
        string name = number.Length > 0 ? $"Display {number}" : monitor.DeviceName;
        if (!string.IsNullOrWhiteSpace(monitor.FriendlyName))
        {
            name += $" — {monitor.FriendlyName.Trim()}";
        }
        string primary = monitor.IsPrimary ? " (primary)" : string.Empty;
        return $"{name} — {monitor.Bounds.Width} × {monitor.Bounds.Height}{primary}";
    }

    private static bool TryGetInfo(IntPtr handle, out MonitorInfo info)
    {
        info = default;
        var mi = new MONITORINFOEXW { cbSize = (uint)sizeof(MONITORINFOEXW) };
        if (GetMonitorInfoW(handle, &mi) == 0)
        {
            Log.Warn($"Cannot read display information (error {Marshal.GetLastPInvokeError()}).");
            return false;
        }

        string device = new(mi.szDevice);

        var display = new DISPLAY_DEVICEW { cb = (uint)sizeof(DISPLAY_DEVICEW) };
        string id = EnumDisplayDevicesW(mi.szDevice, 0, &display, EDD_GET_DEVICE_INTERFACE_NAME) != 0
            ? ReadDeviceId(&display)
            : string.Empty;

        RECT r = mi.rcMonitor;
        uint dpi = ReadDpi(r);
        info = new MonitorInfo(
            id.Length > 0 ? id : device,
            device,
            new PixelRect(r.Left, r.Top, r.Right, r.Bottom),
            dpi,
            (mi.dwFlags & MONITORINFOF_PRIMARY) != 0);
        return true;
    }

    private static uint ReadDpi(RECT bounds)
    {
        int x = bounds.Left + ((bounds.Right - bounds.Left) / 2);
        int y = bounds.Top + ((bounds.Bottom - bounds.Top) / 2);
        IntPtr window = CreateWindowExW(WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE, "STATIC", null, WS_POPUP,
            x, y, 1, 1, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero);
        if (window == IntPtr.Zero)
        {
            throw new InvalidOperationException($"Cannot create DPI probe window (error {Marshal.GetLastPInvokeError()}).");
        }

        try
        {
            uint dpi = GetDpiForWindow(window);
            return dpi != 0 ? dpi : throw new InvalidOperationException("Cannot query display DPI.");
        }
        finally
        {
            if (DestroyWindow(window) == 0)
            {
                Log.Error($"Cannot destroy DPI probe window (error {Marshal.GetLastPInvokeError()}).");
            }
        }
    }

    private static string ReadDeviceId(DISPLAY_DEVICEW* device) => new(device->DeviceID);

    [UnmanagedCallersOnly]
    private static int Collect(IntPtr monitor, IntPtr hdc, RECT* clip, IntPtr data)
    {
        var state = (EnumerationState)GCHandle.FromIntPtr(data).Target!;
        try
        {
            state.Handles.Add(monitor);
            return 1;
        }
        catch (Exception ex)
        {
            state.Error = ex;
            return 0;
        }
    }

    private sealed class EnumerationState
    {
        public readonly List<IntPtr> Handles = [];
        public Exception? Error;
    }

    [LibraryImport("user32.dll", SetLastError = true)]
    private static partial int EnumDisplayMonitors(IntPtr hdc, RECT* clip,
        delegate* unmanaged<IntPtr, IntPtr, RECT*, IntPtr, int> callback, IntPtr data);

    [LibraryImport("user32.dll", EntryPoint = "GetMonitorInfoW", SetLastError = true)]
    private static partial int GetMonitorInfoW(IntPtr monitor, MONITORINFOEXW* info);

    [LibraryImport("user32.dll", EntryPoint = "EnumDisplayDevicesW", SetLastError = true)]
    private static partial int EnumDisplayDevicesW(char* device, uint deviceNumber, DISPLAY_DEVICEW* display, uint flags);

    [LibraryImport("user32.dll", EntryPoint = "CreateWindowExW", SetLastError = true, StringMarshalling = StringMarshalling.Utf16)]
    private static partial IntPtr CreateWindowExW(uint exStyle, string className, string? windowName, uint style,
        int x, int y, int width, int height, IntPtr parent, IntPtr menu, IntPtr instance, IntPtr parameter);

    [LibraryImport("user32.dll", SetLastError = true)]
    private static partial int DestroyWindow(IntPtr window);

    [LibraryImport("user32.dll")]
    private static partial uint GetDpiForWindow(IntPtr window);

    [StructLayout(LayoutKind.Sequential)]
    private struct RECT
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    [StructLayout(LayoutKind.Sequential)]
    private unsafe struct MONITORINFOEXW
    {
        public uint cbSize;
        public RECT rcMonitor;
        public RECT rcWork;
        public uint dwFlags;
        public fixed char szDevice[32];
    }

    [StructLayout(LayoutKind.Sequential)]
    private unsafe struct DISPLAY_DEVICEW
    {
        public uint cb;
        public fixed char DeviceName[32];
        public fixed char DeviceString[128];
        public uint StateFlags;
        public fixed char DeviceID[128];
        public fixed char DeviceKey[128];
    }
}
