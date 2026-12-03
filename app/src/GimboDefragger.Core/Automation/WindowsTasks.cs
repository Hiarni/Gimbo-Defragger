using System.Diagnostics;
using System.Security;
using System.Text;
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
        return Create(ScheduleName, ScheduleXml(s, exePath));
    }

    public static string? SetAutostart(bool enabled, bool minimized, string exePath)
    {
        if (!enabled) return Delete(AutostartName);
        return Create(AutostartName, LogonXml(exePath, minimized ? "--tray" : ""));
    }

    public const string ResumeName = Folder + "Fortsetzen";

    /// <summary>
    /// Nur solange ein Lauf aktiv ist und Gimbo nicht ohnehin mit Windows startet: Nach einem Neustart mitten im Lauf
    /// startet die Aufgabe Gimbo beim Anmelden, damit es weitermachen kann.
    /// </summary>
    public static string? SetResume(bool enabled, string exePath)
    {
        if (!enabled) return Delete(ResumeName);
        return Create(ResumeName, LogonXml(exePath, "--resume --tray"));
    }

    public static bool Exists(string name) => Run($"/Query /TN \"{name}\"", out _) == 0;

    /// <summary>Nächster Termin laut Aufgabenplanung (leer, wenn unbekannt).</summary>
    public static string NextRun(string name)
    {
        if (Run($"/Query /TN \"{name}\" /FO LIST", out var output) != 0) return "";
        foreach (var line in output.Split('\n'))
        {
            int colon = line.IndexOf(':');
            if (colon < 0) continue;
            string key = line[..colon].Trim();
            if (key.StartsWith("Next Run", StringComparison.OrdinalIgnoreCase) || key.StartsWith("Nächste Laufzeit", StringComparison.OrdinalIgnoreCase))
                return line[(colon + 1)..].Trim();
        }
        return "";
    }

    private static string? Delete(string name)
    {
        if (!Exists(name)) return null;
        return Run($"/Delete /TN \"{name}\" /F", out var o) == 0 ? null : o.Trim();
    }

    private static string? Create(string name, string xml)
    {
        string file = Path.Combine(Path.GetTempPath(), $"gimbo-defragger-task-{Guid.NewGuid():N}.xml");
        try
        {
            File.WriteAllText(file, xml, new UnicodeEncoding(false, true));
            return Run($"/Create /TN \"{name}\" /XML \"{file}\" /F", out var o) == 0 ? null : o.Trim();
        }
        finally
        {
            try { File.Delete(file); } catch { }
        }
    }

    private static int Run(string args, out string output)
    {
        try
        {
            System.Text.Encoding.RegisterProvider(System.Text.CodePagesEncodingProvider.Instance);
            var psi = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "schtasks.exe"), args)
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                // schtasks schreibt in der Konsolen-Codepage (sonst kaputte Umlaute, „Nächste Laufzeit“ wird nicht erkannt)
                StandardOutputEncoding = System.Text.Encoding.GetEncoding(System.Globalization.CultureInfo.CurrentCulture.TextInfo.OEMCodePage),
                StandardErrorEncoding = System.Text.Encoding.GetEncoding(System.Globalization.CultureInfo.CurrentCulture.TextInfo.OEMCodePage),
            };
            using var p = Process.Start(psi)!;
            // beide Ausgaben gleichzeitig lesen und die Zeitgrenze wirklich einhalten (hängt schtasks, nicht ewig warten)
            var stdout = p.StandardOutput.ReadToEndAsync();
            var stderr = p.StandardError.ReadToEndAsync();
            if (!p.WaitForExit(15000))
            {
                try { p.Kill(); } catch { }
                output = "schtasks: Zeitüberschreitung";
                return -1;
            }
            output = stdout.GetAwaiter().GetResult() + stderr.GetAwaiter().GetResult();
            return p.ExitCode;
        }
        catch (Exception ex)
        {
            output = ex.Message;
            return -1;
        }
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
        var time = TimeOnly.TryParse(s.ScheduleTime, out var t) ? t : new TimeOnly(3, 0);
        var start = DateTime.Today.Add(time.ToTimeSpan()).ToString("yyyy-MM-ddTHH:mm:ss");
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

    private static readonly string[] Days = ["Sunday", "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday"];

    private static readonly string[] Months = ["January", "February", "March", "April", "May", "June", "July", "August", "September", "October", "November", "December"];
}
