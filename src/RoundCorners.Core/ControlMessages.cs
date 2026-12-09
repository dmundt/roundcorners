using System.Runtime.InteropServices;
using System.Diagnostics;

namespace RoundCorners.Core;

/// <summary>Window-message helpers for communication between application instances.</summary>
public static partial class ControlMessages
{
    public const string MainWindowClass = "RoundCorners.Main";

    public const uint WM_CLOSE = 0x0010;

    private const uint SMTO_ABORTIFHUNG = 0x0002;
    private const uint SMTO_ERRORONEXIT = 0x0020;

    public static uint ShowSettingsRequested { get; } =
        RegisterWindowMessageW("RoundCorners.ShowSettings");

    public static uint EnableRequested { get; } =
        RegisterWindowMessageW("RoundCorners.Enable");

    /// <summary>Asks the running overlay to open its settings window. Returns false when it is not running.</summary>
    public static bool ShowSettings()
    {
        IntPtr hwnd = FindWindowW(MainWindowClass, null);
        if (hwnd == IntPtr.Zero)
        {
            return false;
        }

        // Lets the overlay bring its settings window to the foreground on our behalf.
        if (GetWindowThreadProcessId(hwnd, out uint processId) == 0 || processId == 0)
        {
            throw new InvalidOperationException($"Cannot identify the running RoundCorners process (error {Marshal.GetLastPInvokeError()}).");
        }

        AllowSetForegroundWindow(processId);
        if (ShowSettingsRequested == 0 || PostMessageW(hwnd, ShowSettingsRequested, IntPtr.Zero, IntPtr.Zero) == 0)
        {
            throw new InvalidOperationException($"Cannot open RoundCorners settings (error {Marshal.GetLastPInvokeError()}).");
        }

        return true;
    }

    public static bool Enable()
    {
        IntPtr hwnd = FindWindowW(MainWindowClass, null);
        if (hwnd == IntPtr.Zero)
        {
            return false;
        }

        if (EnableRequested == 0)
        {
            throw new InvalidOperationException("Cannot register the RoundCorners enable message.");
        }

        IntPtr sent = SendMessageTimeoutW(hwnd, EnableRequested, IntPtr.Zero, IntPtr.Zero,
            SMTO_ABORTIFHUNG | SMTO_ERRORONEXIT, 5000, out nuint result);
        if (sent == IntPtr.Zero)
        {
            throw new InvalidOperationException($"Cannot enable RoundCorners (error {Marshal.GetLastPInvokeError()}).");
        }

        if (result != 1)
        {
            throw new InvalidOperationException("The running RoundCorners instance could not enable and save settings. Check the log for details.");
        }

        return true;
    }

    public static void StopRunningInstance()
    {
        IntPtr hwnd = FindWindowW(MainWindowClass, null);
        if (hwnd == IntPtr.Zero)
        {
            return;
        }

        if (GetWindowThreadProcessId(hwnd, out uint processId) == 0 || processId == 0)
        {
            throw new InvalidOperationException($"Cannot identify the running RoundCorners process (error {Marshal.GetLastPInvokeError()}).");
        }

        if (PostMessageW(hwnd, WM_CLOSE, IntPtr.Zero, IntPtr.Zero) == 0)
        {
            throw new InvalidOperationException($"Cannot stop RoundCorners (error {Marshal.GetLastPInvokeError()}).");
        }

        try
        {
            using Process process = Process.GetProcessById((int)processId);
            if (!process.WaitForExit(5000))
            {
                throw new TimeoutException("RoundCorners did not close within five seconds.");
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

    [LibraryImport("user32.dll", EntryPoint = "PostMessageW", SetLastError = true)]
    private static partial int PostMessageW(IntPtr hwnd, uint message, IntPtr wParam, IntPtr lParam);

    [LibraryImport("user32.dll", EntryPoint = "SendMessageTimeoutW", SetLastError = true)]
    private static partial IntPtr SendMessageTimeoutW(IntPtr hwnd, uint message, IntPtr wParam, IntPtr lParam,
        uint flags, uint timeout, out nuint result);

    [LibraryImport("user32.dll", EntryPoint = "GetWindowThreadProcessId", SetLastError = true)]
    private static partial uint GetWindowThreadProcessId(IntPtr hwnd, out uint processId);

    [LibraryImport("user32.dll", EntryPoint = "AllowSetForegroundWindow")]
    private static partial int AllowSetForegroundWindow(uint processId);
}
