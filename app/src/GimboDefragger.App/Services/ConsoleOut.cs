using System.Runtime.InteropServices;

namespace GimboDefragger.App.Services;

/// <summary>Ausgabe in die Startkonsole (ein Fensterprogramm hat sonst keine); klappt nur, wenn die Konsole als Administrator läuft.</summary>
public static partial class ConsoleOut
{
    [LibraryImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool AttachConsole(int processId);

    private static bool? _attached;

    public static bool Available => _attached ??= Attach();

    private static bool Attach()
    {
        try
        {
            if (!AttachConsole(-1)) return false;
            var stdout = new StreamWriter(Console.OpenStandardOutput()) { AutoFlush = true };
            Console.SetOut(stdout);
            Console.WriteLine();
            return true;
        }
        catch
        {
            return false;
        }
    }

    [LibraryImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool FreeConsole();

    public static void Release()
    {
        if (_attached != true) return;
        try { Console.Out.Flush(); } catch { }
        FreeConsole();
        _attached = false;
    }

    public static void Write(string text)
    {
        if (!Available) return;
        try { Console.WriteLine(text); } catch { }
    }
}
