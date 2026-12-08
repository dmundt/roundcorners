using RoundScreen.Core;
using System.Diagnostics;

namespace RoundScreen.Companion;

internal static class RoundScreenControl
{
    public static void Start()
    {
        Process.Start(new ProcessStartInfo(FindExecutablePath(), "--start") { UseShellExecute = true });
    }

    public static void Stop() => ControlMessages.StopRunningInstance();

    /// <summary>Opens the overlay's settings window, starting the overlay if it is not running.</summary>
    public static void Configure()
    {
        if (!ControlMessages.ShowSettings())
        {
            Process.Start(new ProcessStartInfo(FindExecutablePath(), "--settings") { UseShellExecute = true });
        }
    }

    private static string FindExecutablePath()
    {
        AppConfig config = ConfigStore.Load();
        if (File.Exists(config.ExecutablePath))
        {
            return config.ExecutablePath;
        }

        string? registeredPath = StartupRegistration.GetExecutablePath();
        return registeredPath is not null && File.Exists(registeredPath)
            ? registeredPath
            : throw new InvalidOperationException("Install RoundScreen or run it once first.");
    }
}
