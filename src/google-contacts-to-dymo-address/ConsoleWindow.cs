using System.Runtime.InteropServices;

namespace GoogleContactsToDymoAddress;

public static class ConsoleWindow
{
    /// <summary>
    /// When the program was started by double-click, its window closes as soon as it exits.
    /// Wait for a key so the messages can be read.
    /// </summary>
    public static void WaitIfClosing()
    {
        if (!OperatingSystem.IsWindows() || Console.IsInputRedirected || Console.IsOutputRedirected)
        {
            return;
        }

        // Being the only process attached means the window belongs to us, not to a terminal.
        if (GetConsoleProcessList(new uint[2], 2) == 1)
        {
            Console.WriteLine();
            Console.Write("Press any key to close this window.");
            Console.ReadKey(intercept: true);
        }
    }

    [DllImport("kernel32.dll")]
    private static extern uint GetConsoleProcessList(uint[] processList, uint processCount);
}
