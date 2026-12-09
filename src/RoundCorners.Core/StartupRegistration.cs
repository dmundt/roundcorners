using Microsoft.Win32;

namespace RoundCorners.Core;

/// <summary>Start with Windows via the per-user Run key.</summary>
public static class StartupRegistration
{
    private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "RoundCorners";

    public static void Apply(bool enabled, string? exePath)
    {
        if (enabled && string.IsNullOrWhiteSpace(exePath))
        {
            throw new ArgumentException("Executable path is required when enabling startup.", nameof(exePath));
        }

        using RegistryKey key = Registry.CurrentUser.CreateSubKey(RunKeyPath, writable: true);
        if (enabled)
        {
            string command = $"\"{exePath}\"";
            if (!string.Equals(key.GetValue(ValueName) as string, command, StringComparison.OrdinalIgnoreCase))
            {
                key.SetValue(ValueName, command, RegistryValueKind.String);
            }
        }
        else if (key.GetValue(ValueName) is not null)
        {
            key.DeleteValue(ValueName, throwOnMissingValue: false);
        }
    }

}
