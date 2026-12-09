using System.Diagnostics;
using RoundCorners.Core;
using static RoundCorners.Native;

namespace RoundCorners;

internal static class Program
{
    private const string MutexName = @"Local\RoundCorners.SingleInstance";
    internal const string RestartArgument = "--restart";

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
        if (command == "--stop")
        {
            return StopRunningInstance() ? 0 : 1;
        }

        if (command == "--uninstall")
        {
            return Uninstall();
        }

        bool startRequested = command == "--start";
        bool settingsRequested = command == "--settings";
        bool restartRequested = command == RestartArgument;
        if (command.Length != 0 && !startRequested && !settingsRequested && !restartRequested)
        {
            Log.Error($"Unknown command: {command}");
            return 1;
        }

        using var mutex = new Mutex(initiallyOwned: true, MutexName, out bool createdNew);
        if (!createdNew && !ForwardOrAcquire(mutex, startRequested, restartRequested))
        {
            return 0;
        }

        try
        {
            return App.Run(settingsRequested, startRequested);
        }
        catch (Exception ex)
        {
            Log.Error("Fatal error", ex);
            MessageBoxW(IntPtr.Zero, $"RoundCorners could not start.\n\n{ex.Message}\n\nDetails: {Log.FilePath}",
                "RoundCorners", MB_ICONERROR);
            return 1;
        }
    }

    private static bool ForwardOrAcquire(Mutex mutex, bool enable, bool restart)
    {
        if (restart)
        {
            try
            {
                return mutex.WaitOne(0);
            }
            catch (AbandonedMutexException)
            {
                return true;
            }
        }

        var timer = Stopwatch.StartNew();
        while (timer.Elapsed < TimeSpan.FromSeconds(5))
        {
            if (enable ? ControlMessages.Enable() : ControlMessages.ShowSettings())
            {
                return false;
            }

            try
            {
                if (mutex.WaitOne(0))
                {
                    return true;
                }
            }
            catch (AbandonedMutexException)
            {
                return true;
            }

            Thread.Sleep(50);
        }

        throw new TimeoutException("The running RoundCorners instance did not become ready.");
    }

    /// <summary>Invoked by the MSI on uninstall: remove the Run entry and stop a running instance.</summary>
    private static int Uninstall()
    {
        bool success = true;
        try
        {
            StartupRegistration.Apply(false, null);
        }
        catch (Exception ex)
        {
            Log.Error("Cannot remove Start with Windows registration", ex);
            success = false;
        }

        if (!StopRunningInstance())
        {
            success = false;
        }

        return success ? 0 : 1;
    }

    /// <summary>
    /// Asks a running instance to exit and waits briefly for it to release the executable.
    /// </summary>
    private static bool StopRunningInstance()
    {
        try
        {
            ControlMessages.StopRunningInstance();
            return true;
        }
        catch (Exception ex) when (ex is InvalidOperationException or TimeoutException or
            UnauthorizedAccessException or System.ComponentModel.Win32Exception)
        {
            Log.Error("Cannot stop running instance", ex);
            return false;
        }
    }
}
