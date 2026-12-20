using System.Runtime;
using System.Runtime.InteropServices;

namespace GimboDefragger.App.Services;

/// <summary>Gibt ungenutzten Speicher an Windows zurück, nur wenn Gimbo untätig im Infobereich wartet.</summary>
internal static class MemoryTrim
{
    [DllImport("psapi.dll")]
    private static extern bool EmptyWorkingSet(IntPtr process);

    [DllImport("kernel32.dll")]
    private static extern IntPtr GetCurrentProcess();

    public static void Now()
    {
        try
        {
            GCSettings.LargeObjectHeapCompactionMode = GCLargeObjectHeapCompactionMode.CompactOnce;
            GC.Collect(GC.MaxGeneration, GCCollectionMode.Aggressive, blocking: true, compacting: true);
            GC.WaitForPendingFinalizers();
            EmptyWorkingSet(GetCurrentProcess());
        }
        catch
        {
            // nur eine Ersparnis
        }
    }
}
