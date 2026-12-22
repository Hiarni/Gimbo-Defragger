using System.Diagnostics;
using System.Runtime.InteropServices;

namespace GimboDefragger.App.Services;

internal static partial class Power
{
    private const uint EsContinuous = 0x80000000;
    private const uint EsSystemRequired = 0x00000001;

    [LibraryImport("kernel32.dll")]
    private static partial uint SetThreadExecutionState(uint flags);

    [LibraryImport("powrprof.dll", SetLastError = true)]
    // BOOLEAN (1 Byte), nicht BOOL: sonst können die oberen Bytes von EAX einen Fehlschlag als Erfolg zeigen
    [return: MarshalAs(UnmanagedType.U1)]
    private static partial bool SetSuspendState([MarshalAs(UnmanagedType.U1)] bool hibernate, [MarshalAs(UnmanagedType.U1)] bool force, [MarshalAs(UnmanagedType.U1)] bool disableWakeEvent);

    public static void KeepAwake(bool on)
    {
        try { SetThreadExecutionState(on ? EsContinuous | EsSystemRequired : EsContinuous); } catch { }
    }

    public static bool Sleep() => Suspend(false);

    public static bool Hibernate() => Suspend(true);

    private static bool Suspend(bool hibernate)
    {
        try { return SetSuspendState(hibernate, false, false); } catch { return false; }
    }

    public static bool Shutdown()
    {
        try
        {
            // voller Pfad: ein Name allein würde auch im Programm- und im aktuellen Ordner gesucht (läuft mit Adminrechten).
            // Ohne Wartezeit: jede Wartezeit über 0 erzwingt das Schließen anderer Programme (ungespeicherte Arbeit ginge verloren);
            // so hält ein Programm mit offenen Änderungen das Herunterfahren an, und der PC bleibt an
            using var p = Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "shutdown.exe"), "/s /t 0")
            {
                CreateNoWindow = true,
                UseShellExecute = false,
            });
            // lehnt Windows ab (etwa schon ein Herunterfahren unterwegs), meldet Gimbo das, statt Berichte zu verwerfen
            return p != null && p.WaitForExit(10_000) && p.ExitCode == 0;
        }
        catch
        {
            return false;
        }
    }
}
