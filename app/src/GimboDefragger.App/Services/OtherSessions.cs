using System.Runtime.InteropServices;

namespace GimboDefragger.App.Services;

/// <summary>Arbeitet jemand in einer anderen Windows-Sitzung (Benutzerwechsel, Fernzugriff)? <see cref="UserPresence.IdleTime"/> sieht nur die eigene.</summary>
public static unsafe class OtherSessions
{
    private const int WtsActive = 0;
    private const int WtsSessionInfoEx = 25;
    private const int SessionStateLocked = 0; // WTS_SESSIONSTATE_LOCK

    // WTS_SESSION_INFOW
    [StructLayout(LayoutKind.Sequential)]
    private struct SessionInfo
    {
        public int Id;
        public char* Station;
        public int State;
    }

    // WTSINFOEXW mit WTSINFOEX_LEVEL1_W, nur bis zum Benutzernamen
    [StructLayout(LayoutKind.Explicit)]
    private struct InfoEx
    {
        [FieldOffset(0)] public int Level;
        [FieldOffset(8)] public int Id;
        [FieldOffset(12)] public int State;
        [FieldOffset(16)] public int Flags;
        [FieldOffset(20)] public fixed char Station[33];
        [FieldOffset(86)] public fixed char User[21];
    }

    [DllImport("wtsapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool WTSEnumerateSessionsW(IntPtr server, int reserved, int version, out SessionInfo* sessions, out int count);

    [DllImport("wtsapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool WTSQuerySessionInformationW(IntPtr server, int session, int infoClass, out InfoEx* buffer, out int bytes);

    [DllImport("wtsapi32.dll")]
    private static extern void WTSFreeMemory(void* memory);

    /// <summary>
    /// Aktive Sitzung mit angemeldetem, nicht gesperrtem Benutzer außer der eigenen. Im Zweifel nein.
    /// shortcut: ob dort noch jemand sitzt, bleibt offen; ein offen gelassenes Konto hält den PC an, bis es gesperrt ist.
    /// </summary>
    public static bool InUse()
    {
        try
        {
            using var self = System.Diagnostics.Process.GetCurrentProcess();
            return Active().Any(s => s.Id != self.SessionId && s.User.Length > 0 && !s.Locked);
        }
        catch
        {
            return false;
        }
    }

    internal static List<(int Id, string User, bool Locked)> Active()
    {
        var list = new List<(int, string, bool)>();
        if (!WTSEnumerateSessionsW(IntPtr.Zero, 0, 1, out var sessions, out int count)) return list;
        try
        {
            for (int i = 0; i < count; i++)
            {
                if (sessions[i].State != WtsActive) continue;
                if (!WTSQuerySessionInformationW(IntPtr.Zero, sessions[i].Id, WtsSessionInfoEx, out var info, out int bytes)) continue;
                try
                {
                    if (bytes >= sizeof(InfoEx) && info->Level == 1)
                        list.Add((sessions[i].Id, new string(info->User), info->Flags == SessionStateLocked));
                }
                finally { WTSFreeMemory(info); }
            }
        }
        finally { WTSFreeMemory(sessions); }
        return list;
    }
}
