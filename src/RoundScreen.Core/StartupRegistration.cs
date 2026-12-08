using Microsoft.Win32;

namespace RoundScreen.Core;

/// <summary>Start with Windows via the per-user Run key.</summary>
public static class StartupRegistration
{
    private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "RoundScreen";

    public static void Apply(bool enabled, string? exePath)
    {
        using RegistryKey key = Registry.CurrentUser.CreateSubKey(RunKeyPath, writable: true);
        if (enabled && !string.IsNullOrEmpty(exePath))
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

    public static string? GetExecutablePath()
    {
        using RegistryKey? appPaths = Registry.LocalMachine.OpenSubKey(
            @"Software\Microsoft\Windows\CurrentVersion\App Paths\RoundScreen.exe");
        string? installPath = appPaths?.GetValue(null) as string;
        if (!string.IsNullOrWhiteSpace(installPath))
        {
            return installPath.Trim('"');
        }

        using RegistryKey? key = Registry.CurrentUser.OpenSubKey(RunKeyPath);
        string? command = key?.GetValue(ValueName) as string;
        if (string.IsNullOrWhiteSpace(command))
        {
            return null;
        }

        return command.Trim().Trim('"');
    }
}
