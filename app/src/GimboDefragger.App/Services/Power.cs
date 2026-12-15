using System.Diagnostics;
using System.Runtime.InteropServices;
using GimboDefragger.Core.Util;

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
            // voller Pfad: ein Name allein würde auch im Programm- und im aktuellen Ordner gesucht (läuft mit Adminrechten)
            Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "shutdown.exe"), L.T("/s /t 15 /c \"Gimbo Defragger: Pflege erledigt, der PC wird heruntergefahren.\"", "/s /t 15 /c \"Gimbo Defragger: maintenance done, shutting down the PC.\""))
            {
                CreateNoWindow = true,
                UseShellExecute = false,
            });
            return true;
        }
        catch
        {
            return false;
        }
    }
}
