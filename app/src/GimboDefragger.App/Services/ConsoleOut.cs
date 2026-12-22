using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace GimboDefragger.App.Services;

/// <summary>
/// Ausgabe in die Startkonsole (ein Fensterprogramm hat sonst keine); klappt nur, wenn die Konsole als Administrator läuft.
/// Nur für die Dauer einer Zeile angehängt: Schließt der Nutzer die Konsole oder drückt Strg+C, beendete Windows sonst Gimbo mitten im Lauf.
/// </summary>
public static partial class ConsoleOut
{
    [LibraryImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool AttachConsole(int processId);

    [LibraryImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool FreeConsole();

    [LibraryImport("kernel32.dll", EntryPoint = "CreateFileW", StringMarshalling = StringMarshalling.Utf16, SetLastError = true)]
    private static partial SafeFileHandle CreateFile(string name, uint access, uint share, nint security, uint disposition, uint flags, nint template);

    [LibraryImport("kernel32.dll", EntryPoint = "WriteConsoleW", StringMarshalling = StringMarshalling.Utf16)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool WriteConsole(SafeFileHandle console, string text, int length, out int written, nint reserved);

    private static bool _wrote;

    /// <summary>Schreibt eine Zeile in die Konsole des Aufrufers; false: keine da.</summary>
    public static bool Write(string text)
    {
        if (!AttachConsole(-1)) return false;
        try
        {
            // CONOUT$ statt der Standardausgabe (deren Handle bliebe nach FreeConsole veraltet), WriteConsoleW für Umlaute in jeder Codepage
            using var h = CreateFile("CONOUT$", 0xC0000000 /* GENERIC_READ | GENERIC_WRITE */, 3 /* FILE_SHARE_READ | FILE_SHARE_WRITE */, 0, 3 /* OPEN_EXISTING */, 0, 0);
            // die erste Zeile nicht hinter die Eingabeaufforderung
            string line = (_wrote ? "" : Environment.NewLine) + text + Environment.NewLine;
            if (h.IsInvalid || !WriteConsole(h, line, line.Length, out _, 0)) return false;
            _wrote = true;
            return true;
        }
        finally
        {
            FreeConsole();
        }
    }
}
