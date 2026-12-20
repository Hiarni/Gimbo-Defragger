using System.Diagnostics;
using System.Runtime.InteropServices;

namespace GimboDefragger.Core.Util;

/// <summary>Friert alle Threads ein (z. B. chkdsk), laufende Lese- und Schreibvorgänge enden vorher; Beenden geht auch angehalten.</summary>
public static class ProcessPause
{
    [DllImport("ntdll.dll")]
    private static extern int NtSuspendProcess(IntPtr process);

    [DllImport("ntdll.dll")]
    private static extern int NtResumeProcess(IntPtr process);

    public static bool Suspend(Process p)
    {
        try { return !p.HasExited && NtSuspendProcess(p.Handle) == 0; }
        catch { return false; }
    }

    public static bool Resume(Process p)
    {
        try { return !p.HasExited && NtResumeProcess(p.Handle) == 0; }
        catch { return false; }
    }
}
