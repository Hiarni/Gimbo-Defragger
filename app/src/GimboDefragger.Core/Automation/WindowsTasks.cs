using System.Globalization;
using System.Security;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Xml.Linq;
using GimboDefragger.Core.Settings;

namespace GimboDefragger.Core.Automation;

/// <summary>Über die Aufgabenplanung startet Gimbo ohne UAC-Abfrage mit Adminrechten; ein Eintrag unter "Run" würde beim Anmelden blockiert.</summary>
public static partial class WindowsTasks
{
    public const string Folder = @"\Gimbo Defragger\";
    public const string ScheduleName = Folder + "Zeitplan";
    public const string AutostartName = Folder + "Autostart";

    /// <summary>Rückgabe: Fehlertext oder null.</summary>
    public static string? SetSchedule(AppSettings s, string exePath)
    {
        if (!s.ScheduleEnabled) return Delete(ScheduleName);
        return Register(ScheduleName, exePath, exe => ScheduleXml(s, exe));
    }

    public static string? SetAutostart(bool enabled, bool minimized, string exePath)
    {
        if (!enabled) return Delete(AutostartName);
        return Register(AutostartName, exePath, exe => LogonXml(exe, minimized ? "--tray" : ""));
    }

    public const string ResumeName = Folder + "Fortsetzen";

    /// <summary>Nur während eines Laufs ohne Autostart: nach einem Neustart mitten im Lauf startet Gimbo beim Anmelden und macht weiter.</summary>
    public static string? SetResume(bool enabled, string exePath)
    {
        if (!enabled) return Delete(ResumeName);
        return Register(ResumeName, exePath, exe => LogonXml(exe, "--resume --tray"));
    }

    /// <summary>Nur mit sicherer EXE (<see cref="SafeExe"/>); gibt es keine, wird die Aufgabe entfernt und der Grund gemeldet.</summary>
    private static string? Register(string name, string exePath, Func<string, string> xml)
    {
        if (UnsafeLocation(exePath) is not { } why) return CreateVia(name, exePath, xml);
        // Setup ohne seine DLLs (alter Updater tauschte nur die EXE): bis zur Reparatur keine Aufgabe (die EXE entpackt nach %TEMP%),
        // der Schalter bleibt aber an (RefusedAsUnsafe), der nächste Start danach trägt sie wieder ein
        if (NeedsRepair(exePath)) return Delete(name) is { } notDeleted ? why + "\n" + notDeleted : why;
        // ist eine Version installiert (gemeinsame Einstellungen): für sie eintragen, statt den Zeitplan für beide auszuschalten
        if (InstalledExe() is { } exe) return CreateVia(name, exe, xml);
        // der installierten fehlen gerade nur ihre DLLs: deren Grund melden, der Schalter (gemeinsame Einstellungen) bleibt wie oben an
        if (InstallDir() is { } dir && Path.Combine(dir, Util.AppUpdate.ExeName) is var broken && NeedsRepair(broken) && UnsafeLocation(broken) is { } repair)
            return Delete(name) is { } left ? repair + "\n" + left : repair;
        // Grund bleibt vorn, auch wenn das Löschen scheitert: sonst bliebe der Schalter an und die unsichere Aufgabe stehen
        return Delete(name) is { } failed ? why + "\n" + failed : why;
    }

    /// <summary>Über den <see cref="Starter"/> neben der EXE; lässt er sich nicht anlegen, der Fehler statt der EXE direkt.</summary>
    private static string? CreateVia(string name, string exe, Func<string, string> xml)
    {
        if (ForeignOwner(ScheduleCheck.ReadTask(name)) is { } other) return TakenBy(other);
        // mit dem Kennwort eines anderen Kontos gestartet: die Aufgabe liefe nur, wenn das angemeldet ist. Der Schalter bleibt (kein
        // RefusedAsUnsafe), er gehört zu den Einstellungen jenes Kontos und gilt wieder, sobald es selbst angemeldet ist
        if (OtherSessionUser() is { } session)
            return Util.L.T($"Angemeldet ist „{session}“, Gimbo läuft aber mit einem anderen Administratorkonto. Aufgaben starten nur, wenn das Konto angemeldet ist: dort anmelden und hier noch einmal einschalten.",
                            $"“{session}” is signed in, but Gimbo runs with a different administrator account. Tasks only start when that account is signed in: sign in there and turn this on again.");
        string command;
        try { command = Starter.Provide(exe); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return ex.Message; }
        return Create(name, xml(command));
    }

    /// <summary>Das angemeldete Konto dieser Sitzung, wenn Gimbo unter einem anderen läuft; im Zweifel null.</summary>
    private static string? OtherSessionUser()
    {
        using var me = WindowsIdentity.GetCurrent();
        return SessionInfo(5) is { } name && OtherAccount(SessionInfo(7) is { } domain ? domain + "\\" + name : name, me.User) ? name : null;
    }

    internal static bool OtherAccount(string account, SecurityIdentifier? me)
    {
        try { return me != null && ToSid(account) != me; }
        catch (SystemException) { return false; }
    }

    /// <summary>5: Benutzername, 7: Domäne der eigenen Sitzung (WTS_INFO_CLASS).</summary>
    private static string? SessionInfo(int what)
    {
        if (!WTSQuerySessionInformation(0, -1, what, out nint p, out _)) return null;
        try { return System.Runtime.InteropServices.Marshal.PtrToStringUni(p) is { Length: > 0 } s ? s : null; }
        finally { WTSFreeMemory(p); }
    }

    [System.Runtime.InteropServices.LibraryImport("wtsapi32.dll", EntryPoint = "WTSQuerySessionInformationW")]
    [return: System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.Bool)]
    private static partial bool WTSQuerySessionInformation(nint server, int session, int what, out nint buffer, out int bytes);

    [System.Runtime.InteropServices.LibraryImport("wtsapi32.dll")]
    private static partial void WTSFreeMemory(nint buffer);

    /// <summary>Die AppId steht auch im Setup-Skript.</summary>
    public const string UninstallKey = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\{6F8941C1-033D-4F16-AFE7-988FF9C15F78}_is1";

    /// <summary>Nur wenn sie unter „Programme“ liegt und da ist; sonst null.</summary>
    internal static string? InstalledExe()
    {
        if (InstallDir() is not { } dir) return null;
        string exe = Path.Combine(dir, "Gimbo Defragger.exe");
        return UnsafeLocation(exe) == null && File.Exists(exe) ? exe : null;
    }

    /// <summary>Ordner, den das Setup eingetragen hat (auch außerhalb von „Programme“), sonst null.</summary>
    internal static string? InstallDir()
    {
        try
        {
            using var k = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(UninstallKey);
            return k?.GetValue("InstallLocation") is string dir && dir.Length > 0 ? dir : null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException or ArgumentException)
        {
            return null;
        }
    }

    /// <summary>Die eigene EXE unter „Programme“, sonst die installierte (portable daneben); null: keine sichere.
    /// Nie den Befehl einer vorhandenen Aufgabe: den Aufgabenordner dürfen alle Benutzer beschreiben.</summary>
    internal static string? SafeExe(string exePath) => UnsafeLocation(exePath) == null ? exePath : InstalledExe();

    /// <summary>Nur bei diesen Gründen (unsicherer Ort, Aufgabe eines anderen Kontos) den Schalter ausschalten; ein Aussetzer der
    /// Aufgabenplanung soll nichts dauerhaft abschalten.</summary>
    public static bool RefusedAsUnsafe([System.Diagnostics.CodeAnalysis.NotNullWhen(true)] string? error, string exePath) =>
        error != null && (error.StartsWith(TakenStart, StringComparison.Ordinal)
            || UnsafeLocation(exePath) is { } why && error.StartsWith(why, StringComparison.Ordinal) && !NeedsRepair(exePath));

    private static string TakenStart => Util.L.T("Diese Aufgabe gehört dem Konto ", "This task belongs to the account ");

    private static string TakenBy(string other) => TakenStart + other + Util.L.T(
        ": Zeitplan, Autostart und Fortsetzen gibt es nur einmal je PC. Dort ausschalten, dann hier einschalten.",
        ": schedule, autostart and resume exist only once per PC. Turn it off there, then turn it on here.");

    /// <summary>Aufgabennamen gelten für den ganzen PC, Einstellungen je Konto: das Konto, dem die Aufgabe gehört, wenn es nicht das eigene ist.
    /// Ein nicht mehr auflösbares Konto (gelöscht) zählt nicht, sonst ließe sich die Aufgabe nie mehr übernehmen; ein Konto ohne Adminrechte
    /// auch nicht: es kann Gimbo nicht starten, aber Aufgaben in diesem Ordner anlegen und so Zeitplan und Autostart sperren.</summary>
    public static string? ForeignOwner(string? taskXml)
    {
        using var me = WindowsIdentity.GetCurrent();
        return ForeignOwner(taskXml, me.User, IsLocalAdmin);
    }

    /// <summary>Läuft die Aufgabe unter dem eigenen Konto? Unter einem gelöschten oder einem ohne Adminrechte liefe sie nie: neu eintragen.</summary>
    public static bool RunsAsMe(string taskXml)
    {
        using var me = WindowsIdentity.GetCurrent();
        return RunsAs(taskXml, me.User);
    }

    internal static bool RunsAs(string taskXml, SecurityIdentifier? me)
    {
        try { return me == null || UserIdOf(taskXml) is { } id && ToSid(id) == me; }
        catch (SystemException) { return false; }
    }

    private static SecurityIdentifier ToSid(string account) => account.StartsWith("S-1-", StringComparison.OrdinalIgnoreCase)
        ? new SecurityIdentifier(account)
        : (SecurityIdentifier)new NTAccount(account).Translate(typeof(SecurityIdentifier));

    /// <summary>Konto laut Aufgabe (Name oder Kennung), null: keins oder unlesbar.</summary>
    private static string? UserIdOf(string taskXml)
    {
        try
        {
            var doc = XDocument.Parse(taskXml);
            var ns = doc.Root?.Name.Namespace ?? XNamespace.None;
            return doc.Descendants(ns + "Principal").Elements(ns + "UserId").FirstOrDefault()?.Value.Trim() is { Length: > 0 } id ? id : null;
        }
        catch (System.Xml.XmlException)
        {
            return null;
        }
    }

    internal static string? ForeignOwner(string? taskXml, SecurityIdentifier? me, Func<SecurityIdentifier, bool> isAdmin)
    {
        if (taskXml == null || me == null || UserIdOf(taskXml) is not { } id) return null;
        try
        {
            var sid = ToSid(id);
            if (sid == me || !isAdmin(sid)) return null;
            return ((NTAccount)sid.Translate(typeof(NTAccount))).Value;
        }
        catch (SystemException)
        {
            return null;
        }
    }

    [System.Runtime.InteropServices.LibraryImport("netapi32.dll", StringMarshalling = System.Runtime.InteropServices.StringMarshalling.Utf16)]
    private static partial int NetUserGetLocalGroups(string? server, string user, int level, int flags, out nint buffer, int maxLength, out int read, out int total);

    [System.Runtime.InteropServices.LibraryImport("netapi32.dll")]
    private static partial int NetApiBufferFree(nint buffer);

    /// <summary>Lokales System oder (auch über Gruppen) in der lokalen Gruppe Administratoren; im Zweifel nein.</summary>
    internal static bool IsLocalAdmin(SecurityIdentifier sid)
    {
        if (sid.IsWellKnown(WellKnownSidType.LocalSystemSid)) return true;
        try
        {
            string user = ((NTAccount)sid.Translate(typeof(NTAccount))).Value;
            string admins = ((NTAccount)new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null).Translate(typeof(NTAccount))).Value;
            admins = admins[(admins.IndexOf('\\') + 1)..];
            // 1: LG_INCLUDE_INDIRECT (auch über eine Domänengruppe), -1: so viel wie nötig
            if (NetUserGetLocalGroups(null, user, 0, 1, out nint buf, -1, out int read, out _) != 0) return false;
            try
            {
                for (int i = 0; i < read; i++)
                    if (string.Equals(System.Runtime.InteropServices.Marshal.PtrToStringUni(System.Runtime.InteropServices.Marshal.ReadIntPtr(buf, i * nint.Size)), admins, StringComparison.OrdinalIgnoreCase))
                        return true;
                return false;
            }
            finally { NetApiBufferFree(buf); }
        }
        catch (SystemException)
        {
            return false;
        }
    }

    /// <summary>Die installierte EXE ohne ihre DLLs daneben: das Update-Paket bringt sie nach (Reparatur), bis dahin entpackt sie nach %TEMP%.</summary>
    public static bool NeedsRepair(string exePath) => NeedsRepair(exePath, InstallDir());

    internal static bool NeedsRepair(string exePath, string? installDir)
    {
        string full = Path.GetFullPath(exePath);
        return installDir != null && SelfExtracts(full) && Util.AppUpdate.SameFile(full, Path.Combine(installDir, Util.AppUpdate.ExeName));
    }

    /// <summary>Aufgaben starten Gimbo ohne Rückfrage mit Adminrechten: nur unter „Programme“ kann kein Programm ohne Adminrechte die EXE austauschen.</summary>
    public static string? UnsafeLocation(string exePath) => UnsafeLocation(exePath, Util.ProcessGuard.GuardMissing);

    internal static string? UnsafeLocation(string exePath, bool guardMissing)
    {
        if (guardMissing)
            return Util.L.T("Geht erst ab Windows 11: dieser Windows-Version fehlt der Schutz vor untergeschobenen Verknüpfungen, ohne den andere Programme eine Aufgabe mit Administratorrechten ausnutzen könnten. Von Hand starten geht weiterhin.",
                            "Only available from Windows 11: this Windows version lacks the protection against planted links, without which other programs could abuse a task with administrator rights. Starting by hand still works.");
        string full = Path.GetFullPath(exePath);
        foreach (var root in new[] { Environment.SpecialFolder.ProgramFiles, Environment.SpecialFolder.ProgramFilesX86 }.Select(Environment.GetFolderPath))
            if (root.Length > 0 && full.StartsWith(root.TrimEnd('\\') + "\\", StringComparison.OrdinalIgnoreCase) && !ChangeableByOthers(full))
                return SelfExtracts(full)
                    ? NeedsRepair(full)
                        ? Util.L.T("Programmteile fehlen neben der EXE: unter Einstellungen → Update nachinstallieren, bis dahin bleiben Aufgaben unverändert.",
                                   "Program parts are missing next to the EXE: install them under Settings → Update; until then tasks stay unchanged.")
                        : Util.L.T("Geht nur mit dem Setup: Diese portable Version entpackt beim Start Programmteile in den Temp-Ordner, wo andere Programme sie austauschen könnten.",
                                   "Only available with the setup: this portable version unpacks program parts into the temp folder at start, where other programs could replace them.")
                    : null;
        return Util.L.T("Geht nur, wenn Gimbo unter „Programme“ liegt (mit dem Setup neu installieren): Dieser Ordner (portable Version oder eigener Installationsordner) lässt sich von anderen Programmen ändern, die Gimbo dann ohne Rückfrage mit Administratorrechten starten würde.",
                        "Only available when Gimbo is in “Program Files” (reinstall with the setup): this folder (portable version or a custom install folder) can be changed by other programs, which Gimbo would then start with administrator rights without asking.");
    }

    /// <summary>Portable Fassung (ohne ihre DLLs daneben, oder sie lädt sie nicht von dort): lädt die DLLs aus %TEMP%. Nur für eine vorhandene EXE.</summary>
    private static bool SelfExtracts(string exe) =>
        exe.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) && File.Exists(exe) && !Util.AppUpdate.NativeBeside(exe);

    /// <summary>Manche Programme geben ihren Ordner unter „Programme“ für alle frei: dort könnte jedes Programm die EXE tauschen.
    /// Nicht lesbare Rechte zählen als änderbar.</summary>
    private static bool ChangeableByOthers(string exe)
    {
        try
        {
            var dir = new DirectoryInfo(Path.GetDirectoryName(exe)!);
            if (dir.Exists && WritableByOthers(dir.GetAccessControl())) return true;
            var file = new FileInfo(exe);
            return file.Exists && WritableByOthers(file.GetAccessControl());
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            return true;
        }
    }

    /// <summary>Darf Dateien und Ordner anlegen (oder sich das Recht dazu nehmen).</summary>
    internal const FileSystemRights Creating = FileSystemRights.WriteData | FileSystemRights.AppendData | FileSystemRights.ChangePermissions
        | FileSystemRights.TakeOwnership | (FileSystemRights)0x50000000;

    private const FileSystemRights Changing = FileSystemRights.WriteData | FileSystemRights.AppendData | FileSystemRights.WriteAttributes
        | FileSystemRights.WriteExtendedAttributes | FileSystemRights.Delete | FileSystemRights.DeleteSubdirectoriesAndFiles
        | FileSystemRights.ChangePermissions | FileSystemRights.TakeOwnership | (FileSystemRights)0x50000000; // GENERIC_WRITE, GENERIC_ALL

    /// <summary>Besitzer oder Schreibrecht bei jemand anderem als Administratoren, SYSTEM und Diensten (TrustedInstaller);
    /// „Ersteller-Besitzer“ und andere nur vererbte Regeln gelten nicht für diesen Ordner selbst.</summary>
    internal static bool WritableByOthers(FileSystemSecurity s, FileSystemRights rights = Changing)
    {
        static bool Trusted(SecurityIdentifier sid) =>
            sid.IsWellKnown(WellKnownSidType.BuiltinAdministratorsSid) || sid.IsWellKnown(WellKnownSidType.LocalSystemSid)
            || sid.Value.StartsWith("S-1-5-80-", StringComparison.Ordinal);
        if (s.GetOwner(typeof(SecurityIdentifier)) is not SecurityIdentifier owner || !Trusted(owner)) return true;
        foreach (FileSystemAccessRule r in s.GetAccessRules(includeExplicit: true, includeInherited: true, typeof(SecurityIdentifier)))
        {
            if (r.AccessControlType != AccessControlType.Allow || (r.PropagationFlags & PropagationFlags.InheritOnly) != 0) continue;
            if ((r.FileSystemRights & rights) != 0 && r.IdentityReference is SecurityIdentifier sid && !Trusted(sid)) return true;
        }
        return false;
    }

    public static bool Exists(string name) => Run($"/Query /TN \"{name}\"", out _) == 0;

    /// <summary>Beim Deinstallieren.</summary>
    public static void RemoveAll()
    {
        foreach (var name in new[] { ScheduleName, AutostartName, ResumeName })
            try { Delete(name, anyOwner: true); } catch { }
        try
        {
            // schtasks kann keine Ordner löschen
            dynamic service = Activator.CreateInstance(Type.GetTypeFromProgID("Schedule.Service")!)!;
            service.Connect();
            service.GetFolder("\\").DeleteFolder(Folder.Trim('\\'), 0);
        }
        catch
        {
            // Ordner bleibt (leer) stehen
        }
    }

    private static string? Delete(string name, bool anyOwner = false)
    {
        // nur „nicht gefunden“ (1) heißt erledigt; hängt die Aufgabenplanung (-1), bliebe die Aufgabe sonst still stehen
        int found = Run($"/Query /TN \"{name}\"", out var why);
        if (found == 1) return null;
        if (found != 0) return why.Trim();
        // die eines anderen Kontos bleibt: dessen Einstellungen wollen sie (nur das Deinstallieren entfernt alle)
        if (!anyOwner && ForeignOwner(ScheduleCheck.ReadTask(name)) != null) return null;
        return Run($"/Delete /TN \"{name}\" /F", out var o) == 0 ? null : o.Trim();
    }

    /// <summary>Direkt, nicht über eine XML-Datei für schtasks: im Temp-Ordner ließe sie sich ohne Adminrechte austauschen.</summary>
    private static string? Create(string name, string xml)
    {
        try
        {
            dynamic service = Activator.CreateInstance(Type.GetTypeFromProgID("Schedule.Service")!)!;
            service.Connect();
            dynamic folder;
            try { folder = service.GetFolder(Folder.TrimEnd('\\')); }
            catch { folder = service.GetFolder("\\").CreateFolder(Folder.Trim('\\')); }
            // 6 = TASK_CREATE_OR_UPDATE, 3 = TASK_LOGON_INTERACTIVE_TOKEN (wie im Principal der XML)
            folder.RegisterTask(name[Folder.Length..], xml, 6, null, null, 3);
            return null;
        }
        catch (Exception ex)
        {
            return ex.Message;
        }
    }

    private static int Run(string args, out string output)
    {
        // ConsoleTool: OEM-Codepage (sonst kaputte Umlaute) und echte Zeitgrenze, falls schtasks hängt
        (int code, output) = ConsoleTool.Run("schtasks.exe", args, 15000);
        return code;
    }

    private static string User => SecurityElement.Escape(Environment.UserDomainName + "\\" + Environment.UserName);

    private static string Header(string description) => $"""
        <?xml version="1.0" encoding="UTF-16"?>
        <Task version="1.4" xmlns="http://schemas.microsoft.com/windows/2004/02/mit/task">
          <RegistrationInfo>
            <Author>Gimbo Defragger</Author>
            <Description>{SecurityElement.Escape(description)}</Description>
          </RegistrationInfo>
        """;

    private static string Principal => $"""
          <Principals>
            <Principal id="Author">
              <UserId>{User}</UserId>
              <LogonType>InteractiveToken</LogonType>
              <RunLevel>HighestAvailable</RunLevel>
            </Principal>
          </Principals>
        """;

    private static string Action(string exe, string args) => $"""
          <Actions Context="Author">
            <Exec>
              <Command>"{SecurityElement.Escape(exe)}"</Command>
              <Arguments>{SecurityElement.Escape(args)}</Arguments>
              <WorkingDirectory>{SecurityElement.Escape(Path.GetDirectoryName(exe) ?? "")}</WorkingDirectory>
            </Exec>
          </Actions>
        </Task>
        """;

    internal static string ScheduleXml(AppSettings s, string exe)
    {
        // dieselbe Uhrzeit wie die Fälligkeitsprüfung (sprachunabhängig)
        var time = ScheduleCheck.TimeOf(s);
        var start = DateTime.Today.Add(time.ToTimeSpan()).ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture);
        string trigger = s.ScheduleFrequency switch
        {
            ScheduleFrequency.Daily => "<ScheduleByDay><DaysInterval>1</DaysInterval></ScheduleByDay>",
            ScheduleFrequency.Monthly => $"<ScheduleByMonth><DaysOfMonth><Day>{Math.Clamp(s.ScheduleMonthDay, 1, 28)}</Day></DaysOfMonth><Months>{string.Concat(Months.Select(m => $"<{m} />"))}</Months></ScheduleByMonth>",
            _ => $"<ScheduleByWeek><DaysOfWeek>{string.Concat((s.ScheduleDays.Count > 0 ? s.ScheduleDays : [0]).Distinct().Order().Select(d => $"<{Days[Math.Clamp(d, 0, 6)]} />"))}</DaysOfWeek><WeeksInterval>1</WeeksInterval></ScheduleByWeek>",
        };
        return Header("Optimiert die Laufwerke nach Zeitplan / Optimizes the drives on schedule") + $"""
              <Triggers>
                <CalendarTrigger>
                  <StartBoundary>{start}</StartBoundary>
                  <Enabled>true</Enabled>
                  {trigger}
                </CalendarTrigger>
              </Triggers>
            """ + Principal + """
              <Settings>
                <MultipleInstancesPolicy>IgnoreNew</MultipleInstancesPolicy>
                <DisallowStartIfOnBatteries>false</DisallowStartIfOnBatteries>
                <StopIfGoingOnBatteries>false</StopIfGoingOnBatteries>
                <AllowHardTerminate>true</AllowHardTerminate>
                <StartWhenAvailable>true</StartWhenAvailable>
                <RunOnlyIfNetworkAvailable>false</RunOnlyIfNetworkAvailable>
                <IdleSettings>
                  <StopOnIdleEnd>false</StopOnIdleEnd>
                  <RestartOnIdle>false</RestartOnIdle>
                </IdleSettings>
                <AllowStartOnDemand>true</AllowStartOnDemand>
                <Enabled>true</Enabled>
                <Hidden>false</Hidden>
                <RunOnlyIfIdle>false</RunOnlyIfIdle>
                <WakeToRun>false</WakeToRun>
                <ExecutionTimeLimit>PT0S</ExecutionTimeLimit>
                <Priority>7</Priority>
              </Settings>
            """ + Action(exe, "--auto");
    }

    internal static string LogonXml(string exe, string args) =>
        Header("Startet Gimbo Defragger mit Windows / Starts Gimbo Defragger with Windows") + $"""
              <Triggers>
                <LogonTrigger>
                  <Enabled>true</Enabled>
                  <UserId>{User}</UserId>
                  <Delay>PT20S</Delay>
                </LogonTrigger>
              </Triggers>
            """ + Principal + """
              <Settings>
                <MultipleInstancesPolicy>IgnoreNew</MultipleInstancesPolicy>
                <DisallowStartIfOnBatteries>false</DisallowStartIfOnBatteries>
                <StopIfGoingOnBatteries>false</StopIfGoingOnBatteries>
                <AllowHardTerminate>true</AllowHardTerminate>
                <StartWhenAvailable>false</StartWhenAvailable>
                <AllowStartOnDemand>true</AllowStartOnDemand>
                <Enabled>true</Enabled>
                <Hidden>false</Hidden>
                <ExecutionTimeLimit>PT0S</ExecutionTimeLimit>
                <Priority>7</Priority>
              </Settings>
            """ + Action(exe, args);

    internal static readonly string[] Days = ["Sunday", "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday"];

    private static readonly string[] Months = ["January", "February", "March", "April", "May", "June", "July", "August", "September", "October", "November", "December"];
}
