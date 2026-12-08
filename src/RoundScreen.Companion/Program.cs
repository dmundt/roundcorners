using Microsoft.CommandPalette.Extensions;
using Shmuelie.WinRTServer;
using Shmuelie.WinRTServer.CsWinRT;
using System.Threading;

namespace RoundScreen.Companion;

/// <summary>Out-of-process COM server that PowerToys Command Palette activates. It has no UI of its own.</summary>
public static class Program
{
    private static void Main(string[] args)
    {
        if (args.Length > 0 && args[0] == "-RegisterProcessAsComServer")
        {
            RunCommandPaletteServer();
            return;
        }

        // Started directly: open the overlay's built-in settings window.
        try
        {
            RoundScreenControl.Configure();
        }
        catch (Exception ex)
        {
            RoundScreen.Core.Log.Error("Cannot open RoundScreen Settings", ex);
        }
    }

    private static void RunCommandPaletteServer()
    {
        var disposed = new ManualResetEvent(false);
        var extension = new RoundScreenExtension(disposed);
        var server = new ComServer();
        server.RegisterClass<RoundScreenExtension, IExtension>(() => extension);
        server.Start();
        disposed.WaitOne();
        server.Stop();
        server.UnsafeDispose();
        disposed.Dispose();
    }
}
