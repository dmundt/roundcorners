using System.Diagnostics;
using RoundScreen.Core;
using static RoundScreen.Native;

namespace RoundScreen;

internal static class Program
{
    private const string MutexName = @"Local\RoundScreen.SingleInstance";

    [STAThread]
    private static int Main(string[] args)
    {
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
            Log.Error("Unhandled exception", e.ExceptionObject as Exception);

        // Native AOT turns any unhandled exception into a fail-fast ("stack-based buffer overrun") system error.
        try
        {
            return Run(args);
        }
        catch (Exception ex)
        {
            Log.Error("Fatal error", ex);
            return 1;
        }
    }

    private static int Run(string[] args)
    {
        string command = args.Length > 0 ? args[0].ToLowerInvariant() : string.Empty;
        if (command is "--exit" or "--stop")
        {
            return StopRunningInstance() ? 0 : 1;
        }

        if (command == "--uninstall")
        {
            return Uninstall();
        }

        bool startRequested = command == "--start";
        bool settingsRequested = command == "--settings";
        if (startRequested)
        {
            AppConfig config = ConfigStore.Load();
            config.Enabled = true;
            config.ExecutablePath = Environment.ProcessPath ?? config.ExecutablePath;
            ConfigStore.Save(config);
            try
            {
                ControlMessages.NotifyConfigurationChanged();
            }
            catch (InvalidOperationException ex)
            {
                Log.Error("Cannot notify running instance", ex);
            }
        }

        using var mutex = new Mutex(initiallyOwned: true, MutexName, out bool createdNew);
        if (!createdNew)
        {
            // Launching again (e.g. from the Start menu) opens the settings of the running instance.
            if (!startRequested)
            {
                ControlMessages.ShowSettings();
            }

            return 0;
        }

        try
        {
            return App.Run(settingsRequested);
        }
        catch (Exception ex)
        {
            Log.Error("Fatal error", ex);
            MessageBoxW(IntPtr.Zero, $"RoundScreen could not start.\n\n{ex.Message}\n\nDetails: {Log.FilePath}",
                "RoundScreen", MB_ICONERROR);
            return 1;
        }
    }

    /// <summary>Invoked by the MSI on uninstall: remove the Run entry and stop a running instance.</summary>
    private static int Uninstall()
    {
        try
        {
            StartupRegistration.Apply(false, null);
        }
        catch (Exception ex)
        {
            Log.Error("Cannot remove Start with Windows registration", ex);
        }

        StopRunningInstance();
        return 0;
    }

    /// <summary>
    /// Invoked by the MSI before it checks for files in use: asks a running instance to exit
    /// and waits briefly so its executable can be replaced or removed.
    /// </summary>
    private static bool StopRunningInstance()
    {
        try
        {
            ControlMessages.StopRunningInstance();
            return true;
        }
        catch (Exception ex) when (ex is InvalidOperationException or TimeoutException)
        {
            Log.Error("Cannot stop running instance", ex);
            return false;
        }
    }
}
