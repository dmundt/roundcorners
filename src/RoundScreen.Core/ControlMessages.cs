using System.Runtime.InteropServices;
using System.Diagnostics;

namespace RoundScreen.Core;

/// <summary>Window-message helpers shared by the overlay and its Command Palette extension.</summary>
public static partial class ControlMessages
{
    public const string MainWindowClass = "RoundScreen.Main";

    public const uint WM_CLOSE = 0x0010;

    public static uint ConfigurationChanged { get; } =
        RegisterWindowMessageW("RoundScreen.ConfigurationChanged");

    public static uint ShowSettingsRequested { get; } =
        RegisterWindowMessageW("RoundScreen.ShowSettings");

    /// <summary>Asks the running overlay to open its settings window. Returns false when it is not running.</summary>
    public static bool ShowSettings()
    {
        IntPtr hwnd = FindWindowW(MainWindowClass, null);
        if (hwnd == IntPtr.Zero)
        {
            return false;
        }

        // Lets the overlay bring its settings window to the foreground on our behalf.
        GetWindowThreadProcessId(hwnd, out uint processId);
        AllowSetForegroundWindow(processId);
        return PostMessageW(hwnd, ShowSettingsRequested, IntPtr.Zero, IntPtr.Zero) != 0;
    }

    public static void NotifyConfigurationChanged()
    {
        IntPtr hwnd = FindWindowW(MainWindowClass, null);
        if (hwnd != IntPtr.Zero && PostMessageW(hwnd, ConfigurationChanged, IntPtr.Zero, IntPtr.Zero) == 0)
        {
            throw new InvalidOperationException($"Cannot notify RoundScreen (error {Marshal.GetLastPInvokeError()}).");
        }
    }

    public static void StopRunningInstance()
    {
        IntPtr hwnd = FindWindowW(MainWindowClass, null);
        if (hwnd == IntPtr.Zero)
        {
            return;
        }

        GetWindowThreadProcessId(hwnd, out uint processId);
        if (PostMessageW(hwnd, WM_CLOSE, IntPtr.Zero, IntPtr.Zero) == 0)
        {
            throw new InvalidOperationException($"Cannot stop RoundScreen (error {Marshal.GetLastPInvokeError()}).");
        }

        try
        {
            using Process process = Process.GetProcessById((int)processId);
            if (!process.WaitForExit(5000))
            {
                throw new TimeoutException("RoundScreen did not close within five seconds.");
            }
        }
        catch (ArgumentException)
        {
            // The process exited before it could be opened.
        }
    }

    [LibraryImport("user32.dll", EntryPoint = "FindWindowW", StringMarshalling = StringMarshalling.Utf16)]
    private static partial IntPtr FindWindowW(string? className, string? windowName);

    [LibraryImport("user32.dll", EntryPoint = "RegisterWindowMessageW", StringMarshalling = StringMarshalling.Utf16)]
    private static partial uint RegisterWindowMessageW(string message);

    [LibraryImport("user32.dll", EntryPoint = "PostMessageW")]
    private static partial int PostMessageW(IntPtr hwnd, uint message, IntPtr wParam, IntPtr lParam);

    [LibraryImport("user32.dll", EntryPoint = "GetWindowThreadProcessId")]
    private static partial uint GetWindowThreadProcessId(IntPtr hwnd, out uint processId);

    [LibraryImport("user32.dll", EntryPoint = "AllowSetForegroundWindow")]
    private static partial int AllowSetForegroundWindow(uint processId);
}
