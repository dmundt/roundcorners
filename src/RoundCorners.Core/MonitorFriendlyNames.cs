using System.Runtime.InteropServices;

namespace RoundCorners.Core;

internal static unsafe partial class MonitorFriendlyNames
{
    private const uint QDC_ONLY_ACTIVE_PATHS = 2;
    private const uint DISPLAYCONFIG_DEVICE_INFO_GET_TARGET_NAME = 2;
    private const int ERROR_INSUFFICIENT_BUFFER = 122;

    public static Dictionary<string, string> Read()
    {
        var names = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        for (int attempt = 0; attempt < 3; attempt++)
        {
            int result = GetDisplayConfigBufferSizes(QDC_ONLY_ACTIVE_PATHS, out uint pathCount, out uint modeCount);
            if (result != 0)
            {
                Log.Warn($"Cannot query display configuration buffer sizes (error {result}).");
                return names;
            }

            var paths = new DISPLAYCONFIG_PATH_INFO[Math.Max(pathCount, 1)];
            var modes = new DISPLAYCONFIG_MODE_INFO[Math.Max(modeCount, 1)];
            fixed (DISPLAYCONFIG_PATH_INFO* pathBuffer = paths)
            fixed (DISPLAYCONFIG_MODE_INFO* modeBuffer = modes)
            {
                result = QueryDisplayConfig(QDC_ONLY_ACTIVE_PATHS, &pathCount, pathBuffer, &modeCount, modeBuffer, null);
            }

            if (result == ERROR_INSUFFICIENT_BUFFER)
            {
                continue;
            }
            if (result != 0)
            {
                Log.Warn($"Cannot query display configuration (error {result}).");
                return names;
            }

            for (int i = 0; i < pathCount; i++)
            {
                DISPLAYCONFIG_PATH_TARGET_INFO target = paths[i].Target;
                var name = new DISPLAYCONFIG_TARGET_DEVICE_NAME
                {
                    Header = new DISPLAYCONFIG_DEVICE_INFO_HEADER
                    {
                        Type = DISPLAYCONFIG_DEVICE_INFO_GET_TARGET_NAME,
                        Size = (uint)sizeof(DISPLAYCONFIG_TARGET_DEVICE_NAME),
                        AdapterId = target.AdapterId,
                        Id = target.Id,
                    },
                };
                result = DisplayConfigGetDeviceInfo(&name.Header);
                if (result != 0)
                {
                    Log.Warn($"Cannot query monitor name (error {result}).");
                    continue;
                }

                string path = new(name.MonitorDevicePath);
                string friendlyName = new(name.MonitorFriendlyDeviceName);
                if (!string.IsNullOrWhiteSpace(path) && !string.IsNullOrWhiteSpace(friendlyName))
                {
                    names[path] = friendlyName;
                }
            }
            return names;
        }

        Log.Warn("Cannot query display configuration: display topology kept changing.");
        return names;
    }

    [LibraryImport("user32.dll")]
    private static partial int GetDisplayConfigBufferSizes(uint flags, out uint pathCount, out uint modeCount);

    [LibraryImport("user32.dll")]
    private static partial int QueryDisplayConfig(uint flags, uint* pathCount, DISPLAYCONFIG_PATH_INFO* paths,
        uint* modeCount, DISPLAYCONFIG_MODE_INFO* modes, uint* topologyId);

    [LibraryImport("user32.dll")]
    private static partial int DisplayConfigGetDeviceInfo(DISPLAYCONFIG_DEVICE_INFO_HEADER* request);

    [StructLayout(LayoutKind.Sequential)]
    private struct LUID
    {
        public uint LowPart;
        public int HighPart;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct DISPLAYCONFIG_PATH_SOURCE_INFO
    {
        public LUID AdapterId;
        public uint Id;
        public uint ModeInfoIndex;
        public uint StatusFlags;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct DISPLAYCONFIG_PATH_TARGET_INFO
    {
        public LUID AdapterId;
        public uint Id;
        public uint ModeInfoIndex;
        public uint OutputTechnology;
        public uint Rotation;
        public uint Scaling;
        public uint RefreshRateNumerator;
        public uint RefreshRateDenominator;
        public uint ScanLineOrdering;
        public int TargetAvailable;
        public uint StatusFlags;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct DISPLAYCONFIG_PATH_INFO
    {
        public DISPLAYCONFIG_PATH_SOURCE_INFO Source;
        public DISPLAYCONFIG_PATH_TARGET_INFO Target;
        public uint Flags;
    }

    // The mode union's largest member is DISPLAYCONFIG_TARGET_MODE (48 bytes).
    [StructLayout(LayoutKind.Sequential, Size = 64)]
    private struct DISPLAYCONFIG_MODE_INFO
    {
        public uint InfoType;
        public uint Id;
        public LUID AdapterId;
        public ulong UnionAlignment;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct DISPLAYCONFIG_DEVICE_INFO_HEADER
    {
        public uint Type;
        public uint Size;
        public LUID AdapterId;
        public uint Id;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct DISPLAYCONFIG_TARGET_DEVICE_NAME
    {
        public DISPLAYCONFIG_DEVICE_INFO_HEADER Header;
        public uint Flags;
        public uint OutputTechnology;
        public ushort EdidManufactureId;
        public ushort EdidProductCodeId;
        public uint ConnectorInstance;
        public fixed char MonitorFriendlyDeviceName[64];
        public fixed char MonitorDevicePath[128];
    }
}
