using System.Runtime.InteropServices;

namespace RoundScreen.Core;

/// <summary>Enumerates attached monitors and describes them for the settings UI.</summary>
public static unsafe partial class MonitorCatalog
{
    private const uint EDD_GET_DEVICE_INTERFACE_NAME = 0x00000001;
    private const uint MONITORINFOF_PRIMARY = 0x00000001;
    private const uint MONITOR_DEFAULTTONEAREST = 0x00000002;
    private const int MDT_EFFECTIVE_DPI = 0;

    private static List<IntPtr>? s_handles;

    public static List<MonitorInfo> Enumerate()
    {
        s_handles = [];
        try
        {
            EnumDisplayMonitors(IntPtr.Zero, null, &Collect, IntPtr.Zero);
            var monitors = new List<MonitorInfo>(s_handles.Count);
            foreach (IntPtr handle in s_handles)
            {
                if (TryGetInfo(handle, out MonitorInfo info))
                {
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
            s_handles = null;
        }
    }

    public static string Describe(MonitorInfo monitor)
    {
        string number = new(monitor.DeviceName.Reverse().TakeWhile(char.IsAsciiDigit).Reverse().ToArray());
        string name = number.Length > 0 ? $"Display {number}" : monitor.DeviceName;
        string primary = monitor.IsPrimary ? " (primary)" : string.Empty;
        return $"{name} — {monitor.Bounds.Width} × {monitor.Bounds.Height}{primary}";
    }

    private static bool TryGetInfo(IntPtr handle, out MonitorInfo info)
    {
        info = default;
        var mi = new MONITORINFOEXW { cbSize = (uint)sizeof(MONITORINFOEXW) };
        if (GetMonitorInfoW(handle, &mi) == 0)
        {
            return false;
        }

        uint dpiX = 96;
        uint dpiY = 96;
        if (GetDpiForMonitor(handle, MDT_EFFECTIVE_DPI, &dpiX, &dpiY) < 0)
        {
            dpiX = 96;
        }

        string device = new(mi.szDevice);

        var display = new DISPLAY_DEVICEW { cb = (uint)sizeof(DISPLAY_DEVICEW) };
        string id = EnumDisplayDevicesW(mi.szDevice, 0, &display, EDD_GET_DEVICE_INTERFACE_NAME) != 0
            ? ReadDeviceId(&display)
            : string.Empty;

        RECT r = mi.rcMonitor;
        info = new MonitorInfo(
            id.Length > 0 ? id : device,
            device,
            new PixelRect(r.Left, r.Top, r.Right, r.Bottom),
            dpiX,
            (mi.dwFlags & MONITORINFOF_PRIMARY) != 0);
        return true;
    }

    private static string ReadDeviceId(DISPLAY_DEVICEW* device) => new(device->DeviceID);

    [UnmanagedCallersOnly]
    private static int Collect(IntPtr monitor, IntPtr hdc, RECT* clip, IntPtr data)
    {
        s_handles?.Add(monitor);
        return 1;
    }

    [LibraryImport("user32.dll", SetLastError = true)]
    private static partial int EnumDisplayMonitors(IntPtr hdc, RECT* clip,
        delegate* unmanaged<IntPtr, IntPtr, RECT*, IntPtr, int> callback, IntPtr data);

    [LibraryImport("user32.dll", EntryPoint = "GetMonitorInfoW", SetLastError = true)]
    private static partial int GetMonitorInfoW(IntPtr monitor, MONITORINFOEXW* info);

    [LibraryImport("user32.dll", EntryPoint = "EnumDisplayDevicesW", SetLastError = true)]
    private static partial int EnumDisplayDevicesW(char* device, uint deviceNumber, DISPLAY_DEVICEW* display, uint flags);

    [LibraryImport("shcore.dll", EntryPoint = "GetDpiForMonitor")]
    private static partial int GetDpiForMonitor(IntPtr monitor, int dpiType, uint* dpiX, uint* dpiY);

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
