using System.Runtime.InteropServices;

namespace NetworkToolbox.Core.Services;

/// <summary>
/// Sends Ctrl+C to a console process started with CreateNoWindow (it owns a hidden console).
/// We attach to that console, ignore Ctrl+C ourselves, raise the event, and detach.
/// Killing dumpcap instead would leave a corrupt pcapng. Windows only.
/// </summary>
internal static class ConsoleControl
{
    public const uint CtrlC = 0, CtrlBreak = 1;
    private static readonly Lock Gate = new();
    private static readonly int[] StdHandles = [-10, -11, -12]; // STD_INPUT, STD_OUTPUT, STD_ERROR

    public static bool Send(int processId, uint ctrlEvent)
    {
        lock (Gate)
        {
            var saved = StdHandles.Select(GetStdHandle).ToArray();
            if (!AttachConsole((uint)processId)) return false;
            try { return OnlyMembers(processId) && SetConsoleCtrlHandler(IntPtr.Zero, true) && GenerateConsoleCtrlEvent(ctrlEvent, 0); }
            finally
            {
                FreeConsole();
                RestoreStdHandles(saved);
            }
        }
    }

    /// <summary>
    /// AttachConsole swaps our std handles for the console's and FreeConsole closes them, leaving stale
    /// values behind; a later Process.Start would then fail with "handle is invalid". Put the originals back.
    /// </summary>
    private static void RestoreStdHandles(IntPtr[] saved)
    {
        for (var i = 0; i < StdHandles.Length; i++) SetStdHandle(StdHandles[i], saved[i]);
    }

    /// <summary>Call before starting a capture: "ignore Ctrl+C" is inherited by child processes.</summary>
    public static void RestoreCtrlC() => SetConsoleCtrlHandler(IntPtr.Zero, false);

    /// <summary>Refuse to signal a console shared with anything but us and the capture.</summary>
    private static bool OnlyMembers(int processId)
    {
        var members = new uint[16];
        var count = GetConsoleProcessList(members, (uint)members.Length);
        var allowed = new[] { (uint)Environment.ProcessId, (uint)processId };
        return count is > 0 and <= 16 && members.Take((int)count).All(allowed.Contains);
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool AttachConsole(uint processId);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool FreeConsole();

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern IntPtr GetStdHandle(int stdHandle);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool SetStdHandle(int stdHandle, IntPtr handle);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool SetConsoleCtrlHandler(IntPtr handler, bool add);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GenerateConsoleCtrlEvent(uint ctrlEvent, uint processGroupId);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern uint GetConsoleProcessList([Out] uint[] processList, uint processCount);
}
