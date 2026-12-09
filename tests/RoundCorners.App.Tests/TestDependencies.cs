namespace RoundCorners.Core
{
    public static class MonitorCatalog
    {
        public static int Calls;
        public static List<MonitorInfo> Enumerate()
        {
            Calls++;
            return [];
        }
    }

    public static class ConfigStore
    {
        public static bool Result = true;
        public static int Calls;
        public static readonly List<int> SavedRadii = [];
        public static AppConfig Load() => new();
        public static bool Save(AppConfig config)
        {
            Calls++;
            SavedRadii.Add(config.Radius);
            return Result;
        }
    }

    public static class StartupRegistration
    {
        public static bool Fail;
        public static int Calls;
        public static void Apply(bool enabled, string? path)
        {
            Calls++;
            if (Fail)
            {
                throw new UnauthorizedAccessException("Test failure");
            }
        }
    }

    public static class ControlMessages
    {
        public const string MainWindowClass = "RoundCorners.Test";
        public static uint ShowSettingsRequested => 0xC010;
        public static uint EnableRequested => 0xC011;
        public static bool StopFails;
        public static int StopCalls;
        public static int ShowSettingsCalls;
        public static int EnableCalls;
        public static bool ShowSettings() { ShowSettingsCalls++; return false; }
        public static bool Enable() { EnableCalls++; return false; }
        public static void StopRunningInstance()
        {
            StopCalls++;
            if (StopFails)
            {
                throw new TimeoutException("Test failure");
            }
        }
    }

    public static class Log
    {
        public static string FilePath => "test.log";
        public static int Errors;
        public static void Info(string message) { }
        public static void Warn(string message) { }
        public static void Error(string message, Exception? ex = null) => Errors++;
    }
}

namespace RoundCorners
{
    internal static class Overlays
    {
        public static int Count => 0;
        public static int ApplyCalls;
        public static void RegisterClass() { }
        public static void Apply(Core.AppConfig config, IReadOnlyList<Core.MonitorInfo> monitors) => ApplyCalls++;
        public static void BringToFront() { }
        public static void DestroyAll() { }
    }

    internal static class SettingsWindow
    {
        public static int ShowCalls;
        public static IntPtr Handle => IntPtr.Zero;
        public static void RegisterClass(IntPtr icon, IntPtr smallIcon) { }
        public static void Show() => ShowCalls++;
        public static void Sync() { }
        public static void MonitorsChanged() { }
    }

    internal static class Tray
    {
        public const int CommandEnable = 1;
        public const int CommandDisable = 2;
        public const int CommandSettings = 3;
        public const int CommandExit = 4;
        public static void Add(IntPtr hwnd, IntPtr icon, bool enabled) { }
        public static void Update(bool enabled) { }
        public static void Remove() { }
        public static int ShowMenu(int x, int y, bool enabled) => 0;
    }
}
