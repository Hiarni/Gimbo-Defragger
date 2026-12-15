using System.Diagnostics;
using System.Globalization;
using System.Security;
using GimboDefragger.Core.Settings;

namespace GimboDefragger.Core.Automation;

/// <summary>
/// Zeitplan und Autostart über die Windows-Aufgabenplanung. Weil das Programm Administratorrechte braucht, startet es
/// so ohne UAC-Abfrage ("mit höchsten Rechten"); ein Eintrag unter "Run" würde beim Anmelden blockiert.
/// </summary>
public static class WindowsTasks
{
    public const string Folder = @"\Gimbo Defragger\";
    public const string ScheduleName = Folder + "Zeitplan";
    public const string AutostartName = Folder + "Autostart";

    /// <summary>Aufgabe für den Zeitplan anlegen oder entfernen. Rückgabe: Fehlertext oder null.</summary>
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

    /// <summary>
    /// Nur solange ein Lauf aktiv ist und Gimbo nicht ohnehin mit Windows startet: Nach einem Neustart mitten im Lauf
    /// startet die Aufgabe Gimbo beim Anmelden, damit es weitermachen kann.
    /// </summary>
    public static string? SetResume(bool enabled, string exePath)
    {
        if (!enabled) return Delete(ResumeName);
        return Register(ResumeName, exePath, exe => LogonXml(exe, "--resume --tray"));
    }

    /// <summary>
    /// Aufgabe mit einer sicheren EXE eintragen (siehe <see cref="SafeExe"/>). Gibt es keine, wird sie entfernt und der Grund gemeldet.
    /// </summary>
    private static string? Register(string name, string exePath, Func<string, string> xml)
    {
        if (UnsafeLocation(exePath) is not { } why) return Create(name, xml(exePath));
        string? task = ScheduleCheck.ReadTask(name);
        // nicht lesbar, aber schtasks antwortete nicht mit seinem allgemeinen Fehlercode 1 („nicht gefunden“ und fast alles andere):
        // da, aber unlesbar, oder Zeitüberschreitung (-1, beim Anmelden üblich). In Ruhe lassen statt eine funktionierende zu
        // löschen, und nicht „Programme“ als Grund melden (das schaltete den Zeitplan aus)
        if (task == null && Run($"/Query /TN \"{name}\"", out _) != 1)
            return Util.L.T("Die Aufgabenplanung antwortet gerade nicht, später noch einmal versuchen.", "Task Scheduler is not responding right now, try again later.");
        // fehlt die Aufgabe, ist aber eine Version installiert (gemeinsame Einstellungen): für sie eintragen, statt den Zeitplan
        // für beide auszuschalten
        if ((SafeExe(exePath, task) ?? InstalledExe()) is { } exe) return Create(name, xml(exe));
        // der Grund bleibt vorn, auch wenn das Löschen scheitert: sonst bliebe der Schalter an und die unsichere Aufgabe stehen
        return Delete(name) is { } failed ? why + "\n" + failed : why;
    }

    /// <summary>Eintrag des Setups unter „Apps“ (die AppId steht auch im Setup-Skript).</summary>
    public const string UninstallKey = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\{6F8941C1-033D-4F16-AFE7-988FF9C15F78}_is1";

    /// <summary>Die installierte EXE laut diesem Eintrag, wenn sie unter „Programme“ liegt und da ist; sonst null.</summary>
    internal static string? InstalledExe()
    {
        try
        {
            using var k = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(UninstallKey);
            if (k?.GetValue("InstallLocation") is not string dir || dir.Length == 0) return null;
            string exe = Path.Combine(dir, "Gimbo Defragger.exe");
            return UnsafeLocation(exe) == null && File.Exists(exe) ? exe : null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException or ArgumentException)
        {
            return null;
        }
    }

    /// <summary>
    /// EXE, die eine Aufgabe starten darf: die eigene unter „Programme“; sonst die installierte Version, auf die die Aufgabe schon
    /// zeigt (portable daneben gestartet, gleiche Einstellungen). Null: keine sichere EXE.
    /// </summary>
    internal static string? SafeExe(string exePath, string? taskXml) =>
        UnsafeLocation(exePath) == null ? exePath
        : taskXml != null && ScheduleCheck.CommandOf(taskXml) is { Length: > 0 } exe && UnsafeLocation(exe) == null && File.Exists(exe) ? exe : null;

    /// <summary>
    /// Scheiterte das Eintragen, weil die EXE nicht unter „Programme“ liegt (und keine installierte Version da ist)? Nur dann den
    /// Schalter ausschalten; ein kurzer Aussetzer der Aufgabenplanung soll nichts dauerhaft abschalten (die Einstellungen teilen
    /// sich portable und installierte Version).
    /// </summary>
    public static bool RefusedAsUnsafe([System.Diagnostics.CodeAnalysis.NotNullWhen(true)] string? error, string exePath) => error != null && UnsafeLocation(exePath) is { } why && error.StartsWith(why, StringComparison.Ordinal);

    /// <summary>
    /// Aufgaben starten Gimbo mit Adminrechten ohne Rückfrage. Das ist nur sicher, wenn die EXE unter „Programme“ liegt: In einem
    /// Benutzerordner (portable Version) könnte jedes Programm ohne Adminrechte sie austauschen. Rückgabe: Grund oder null.
    /// </summary>
    public static string? UnsafeLocation(string exePath)
    {
        string full = Path.GetFullPath(exePath);
        foreach (var root in new[] { Environment.SpecialFolder.ProgramFiles, Environment.SpecialFolder.ProgramFilesX86 }.Select(Environment.GetFolderPath))
            if (root.Length > 0 && full.StartsWith(root.TrimEnd('\\') + "\\", StringComparison.OrdinalIgnoreCase)) return null;
        return Util.L.T("Geht nur, wenn Gimbo unter „Programme“ liegt (mit dem Setup neu installieren): Dieser Ordner (portable Version oder eigener Installationsordner) lässt sich von anderen Programmen ändern, die Gimbo dann ohne Rückfrage mit Administratorrechten starten würde.",
                        "Only available when Gimbo is in “Program Files” (reinstall with the setup): this folder (portable version or a custom install folder) can be changed by other programs, which Gimbo would then start with administrator rights without asking.");
    }

    public static bool Exists(string name) => Run($"/Query /TN \"{name}\"", out _) == 0;

    /// <summary>Beim Deinstallieren: alle Aufgaben von Gimbo (Zeitplan, Autostart, Fortsetzen) und ihren Ordner entfernen.</summary>
    public static void RemoveAll()
    {
        foreach (var name in new[] { ScheduleName, AutostartName, ResumeName })
            try { Delete(name); } catch { }
        try
        {
            // leeren Ordner in der Aufgabenplanung wegräumen (schtasks kann keine Ordner löschen)
            dynamic service = Activator.CreateInstance(Type.GetTypeFromProgID("Schedule.Service")!)!;
            service.Connect();
            service.GetFolder("\\").DeleteFolder(Folder.Trim('\\'), 0);
        }
        catch
        {
            // Ordner bleibt (leer) stehen
        }
    }

    private static string? Delete(string name)
    {
        if (!Exists(name)) return null;
        return Run($"/Delete /TN \"{name}\" /F", out var o) == 0 ? null : o.Trim();
    }

    /// <summary>Aufgabe direkt über die Aufgabenplanung eintragen. Nicht über eine XML-Datei für schtasks: im Temp-Ordner
    /// könnte ein Programm ohne Adminrechte sie zwischen Schreiben und Einlesen austauschen.</summary>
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
        // schtasks schreibt in der OEM-Codepage des Systems (sonst kaputte Umlaute, „Nächste Laufzeit“ wird nicht erkannt);
        // beide Ausgaben gleichzeitig lesen und die Zeitgrenze wirklich einhalten (hängt schtasks, nicht ewig warten)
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
        // dieselbe Uhrzeit wie die Prüfung, ob ein Termin fällig ist (unabhängig von der Sprache des Systems)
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
                <DisallowStartIfOnBatteries>true</DisallowStartIfOnBatteries>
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
