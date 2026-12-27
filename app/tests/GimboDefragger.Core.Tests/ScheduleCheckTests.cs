using GimboDefragger.Core.Automation;
using GimboDefragger.Core.Settings;

namespace GimboDefragger.Core.Tests;

public class ScheduleCheckTests
{
    private static AppSettings With(AppSettings s, Action<AppSettings> change)
    {
        var c = s.ForDrive("Z:");
        change(c);
        return c;
    }

    private static AppSettings Monthly(int day, string time) =>
        new() { ScheduleEnabled = true, ScheduleFrequency = ScheduleFrequency.Monthly, ScheduleMonthDay = day, ScheduleTime = time };

    [Fact]
    public void Monthly_runs_only_once_a_month()
    {
        var s = Monthly(5, "21:15");
        var ran = new DateTime(2026, 12, 5, 21, 15, 30);
        // eine veraltete tägliche Aufgabe startet Gimbo jeden Tag zur alten Uhrzeit: nicht fällig
        for (int d = 6; d <= 31; d++)
            Assert.False(ScheduleCheck.IsDue(s, new DateTime(2026, 12, d, 3, 0, 0), ran));
        Assert.True(ScheduleCheck.IsDue(s, new DateTime(2027, 1, 5, 21, 15, 2), ran));
        // etwas zu früh gestartet zählt noch
        Assert.True(ScheduleCheck.IsDue(s, new DateTime(2027, 1, 5, 21, 10, 0), ran));
        // verpasster Termin (PC war aus) wird nachgeholt
        Assert.True(ScheduleCheck.IsDue(s, new DateTime(2027, 1, 9, 8, 0, 0), ran));
        Assert.False(ScheduleCheck.IsDue(s, new DateTime(2027, 1, 9, 8, 0, 0), new DateTime(2027, 1, 9, 8, 0, 0)));
    }

    [Fact]
    public void Weekly_and_daily_occurrences()
    {
        var w = new AppSettings { ScheduleEnabled = true, ScheduleFrequency = ScheduleFrequency.Weekly, ScheduleDays = [1], ScheduleTime = "03:00" };
        // Mo 7.12.2026 03:00
        Assert.Equal(new DateTime(2026, 12, 7, 3, 0, 0), ScheduleCheck.LastOccurrence(w, new DateTime(2026, 12, 10, 12, 0, 0)));
        Assert.False(ScheduleCheck.IsDue(w, new DateTime(2026, 12, 10, 3, 0, 0), new DateTime(2026, 12, 7, 3, 0, 5)));
        var d = new AppSettings { ScheduleEnabled = true, ScheduleFrequency = ScheduleFrequency.Daily, ScheduleTime = "20:00" };
        Assert.True(ScheduleCheck.IsDue(d, new DateTime(2026, 12, 8, 20, 0, 0), new DateTime(2026, 12, 7, 20, 0, 0)));
        Assert.False(ScheduleCheck.IsDue(With(d, c => c.ScheduleEnabled = false), new DateTime(2026, 12, 8, 20, 0, 0), default));
    }

    [Fact]
    public void Clock_set_back_does_not_block_the_schedule()
    {
        var d = new AppSettings { ScheduleEnabled = true, ScheduleFrequency = ScheduleFrequency.Daily, ScheduleTime = "20:00" };
        // letzter Lauf mit vorgestellter Uhr (ein Jahr voraus): danach wieder normale Zeit, der Termin ist trotzdem fällig
        Assert.True(ScheduleCheck.IsDue(d, new DateTime(2026, 12, 8, 20, 0, 0), new DateTime(2027, 12, 8, 20, 0, 0)));
        // innerhalb des Spielraums gilt es noch als gerade gelaufen
        Assert.False(ScheduleCheck.IsDue(d, new DateTime(2026, 12, 8, 20, 0, 0), new DateTime(2026, 12, 8, 20, 5, 0)));
    }

    [Fact]
    public void Schedule_days_are_normalized()
    {
        var s = new AppSettings { ScheduleDays = [3, 9, -1, 3, 6] };
        s.Normalize();
        Assert.Equal([3, 6], s.ScheduleDays);
        var e = new AppSettings { ScheduleDays = [7, 8] };
        e.Normalize();
        Assert.Equal([0], e.ScheduleDays);
    }

    [Fact]
    public void Task_disabled_or_changed_in_windows_is_not_accepted()
    {
        const string exe = @"C:\Tools\Gimbo Defragger.exe";
        var s = new AppSettings { ScheduleEnabled = true, ScheduleFrequency = ScheduleFrequency.Daily };
        string xml = WindowsTasks.ScheduleXml(s, exe), on = "<Enabled>true</Enabled>", off = "<Enabled>false</Enabled>";
        int trigger = xml.IndexOf(on, StringComparison.Ordinal), task = xml.LastIndexOf(on, StringComparison.Ordinal);
        Assert.True(trigger < task);
        Assert.True(ScheduleCheck.Matches(xml.Remove(task, on.Length), s, exe)); // fehlt der Eintrag, gilt „an“
        Assert.False(ScheduleCheck.Matches(xml.Remove(task, on.Length).Insert(task, off), s, exe));
        Assert.False(ScheduleCheck.Matches(xml.Remove(trigger, on.Length).Insert(trigger, off), s, exe));
        Assert.False(ScheduleCheck.Matches(xml.Replace("HighestAvailable", "LeastPrivilege"), s, exe));
        Assert.False(ScheduleCheck.Matches(xml.Replace("--auto", "--tray"), s, exe));
    }

    [Fact]
    public void Task_and_check_read_the_same_time()
    {
        const string exe = @"C:\Tools\Gimbo Defragger.exe";
        // unlesbare Uhrzeit: Aufgabe und Prüfung nehmen beide 03:00
        var s = new AppSettings { ScheduleEnabled = true, ScheduleFrequency = ScheduleFrequency.Daily, ScheduleTime = "kaputt" };
        Assert.True(ScheduleCheck.Matches(WindowsTasks.ScheduleXml(s, exe), s, exe));
        Assert.Contains("T03:00:00", WindowsTasks.ScheduleXml(s, exe));
    }

    [Theory]
    [InlineData(ScheduleFrequency.Daily)]
    [InlineData(ScheduleFrequency.Weekly)]
    [InlineData(ScheduleFrequency.Monthly)]
    public void Registered_task_matches_the_settings(ScheduleFrequency f)
    {
        const string exe = @"C:\Tools\Gimbo Defragger.exe";
        var s = new AppSettings { ScheduleEnabled = true, ScheduleFrequency = f, ScheduleDays = [1, 4], ScheduleMonthDay = 15, ScheduleTime = "02:30" };
        string xml = WindowsTasks.ScheduleXml(s, exe);
        Assert.True(ScheduleCheck.Matches(xml, s, exe));
        Assert.False(ScheduleCheck.Matches(xml, With(s, c => c.ScheduleTime = "04:00"), exe));
        Assert.False(ScheduleCheck.Matches(xml, With(s, c => c.ScheduleFrequency = f == ScheduleFrequency.Monthly ? ScheduleFrequency.Daily : ScheduleFrequency.Monthly), exe));
        Assert.False(ScheduleCheck.Matches(xml, s, @"D:\anders\Gimbo Defragger.exe"));
        Assert.False(ScheduleCheck.Matches("kaputt", s, exe));
    }

    [Fact]
    public void Next_occurrence_for_the_header()
    {
        var m = Monthly(5, "21:15");
        Assert.Equal(new DateTime(2026, 12, 5, 21, 15, 0), ScheduleCheck.NextOccurrence(m, new DateTime(2026, 12, 5, 21, 0, 0)));
        Assert.Equal(new DateTime(2027, 1, 5, 21, 15, 0), ScheduleCheck.NextOccurrence(m, new DateTime(2026, 12, 5, 21, 15, 0)));
        var w = new AppSettings { ScheduleEnabled = true, ScheduleFrequency = ScheduleFrequency.Weekly, ScheduleDays = [1, 4], ScheduleTime = "03:00" };
        // So 6.12.2026 → Mo 7.12.; Mo nach dem Termin → Do 10.12.
        Assert.Equal(new DateTime(2026, 12, 7, 3, 0, 0), ScheduleCheck.NextOccurrence(w, new DateTime(2026, 12, 6, 20, 0, 0)));
        Assert.Equal(new DateTime(2026, 12, 10, 3, 0, 0), ScheduleCheck.NextOccurrence(w, new DateTime(2026, 12, 7, 3, 0, 0)));
        var d = new AppSettings { ScheduleEnabled = true, ScheduleFrequency = ScheduleFrequency.Daily, ScheduleTime = "03:00" };
        Assert.Equal(new DateTime(2026, 12, 7, 3, 0, 0), ScheduleCheck.NextOccurrence(d, new DateTime(2026, 12, 6, 3, 0, 1)));
    }

    [Fact]
    public void Tasks_of_another_account_are_recognised()
    {
        // Aufgabennamen gelten für den ganzen PC: ein zweites Admin-Konto darf Zeitplan und Autostart des ersten nicht löschen oder übernehmen
        using var id = System.Security.Principal.WindowsIdentity.GetCurrent();
        var me = id.User!;
        static string Task(string principal, string trigger = "") => $"""
            <?xml version="1.0" encoding="UTF-16"?>
            <Task version="1.4" xmlns="http://schemas.microsoft.com/windows/2004/02/mit/task">
              <Triggers><LogonTrigger>{trigger}</LogonTrigger></Triggers>
              <Principals><Principal id="Author"><UserId>{principal}</UserId></Principal></Principals>
            </Task>
            """;
        static bool Admin(System.Security.Principal.SecurityIdentifier _) => true;
        Assert.Null(WindowsTasks.ForeignOwner(Task(me.Value), me, Admin));
        Assert.Null(WindowsTasks.ForeignOwner(Task(id.Name), me, Admin));
        // das Konto im Auslöser zählt nicht, nur das, unter dem die Aufgabe läuft
        Assert.NotNull(WindowsTasks.ForeignOwner(Task("S-1-5-18", $"<UserId>{id.Name}</UserId>"), me, Admin));
        Assert.NotNull(WindowsTasks.ForeignOwner(Task(@"NT AUTHORITY\SYSTEM"), me, Admin));
        // gelöschtes Konto: übernehmen, sonst bliebe die Aufgabe für immer gesperrt
        Assert.Null(WindowsTasks.ForeignOwner(Task("S-1-5-21-1-2-3-9999"), me, Admin));
        Assert.Null(WindowsTasks.ForeignOwner(null, me, Admin));
        Assert.Null(WindowsTasks.ForeignOwner("kaputt", me, Admin));
        // ein Konto ohne Adminrechte kann Gimbo nicht starten, aber die Aufgabe anlegen: übernehmen, sonst sperrte es Zeitplan und Autostart
        Assert.Null(WindowsTasks.ForeignOwner(Task(@"NT AUTHORITY\SYSTEM"), me, _ => false));
        Assert.NotNull(WindowsTasks.ForeignOwner(Task(@"NT AUTHORITY\SYSTEM"), me, WindowsTasks.IsLocalAdmin));
        Assert.Null(WindowsTasks.ForeignOwner(Task(@"NT AUTHORITY\LOCAL SERVICE"), me, WindowsTasks.IsLocalAdmin));
    }

    [Fact]
    public void Local_admins_are_recognised()
    {
        var admins = new System.Security.Principal.SecurityIdentifier(System.Security.Principal.WellKnownSidType.BuiltinAdministratorsSid, null);
        using var id = System.Security.Principal.WindowsIdentity.GetCurrent();
        // ohne erhöhte Rechte steht die Gruppe nur als „nur verweigern“ im Token, gehört aber trotzdem dazu
        bool expected = id.Groups!.Contains(admins) || id.Claims.Any(c => c.Type.EndsWith("/denyonlysid", StringComparison.Ordinal) && c.Value == admins.Value);
        Assert.Equal(expected, WindowsTasks.IsLocalAdmin(id.User!));
        Assert.True(WindowsTasks.IsLocalAdmin(new("S-1-5-18")));
        Assert.False(WindowsTasks.IsLocalAdmin(new("S-1-5-19")));
        Assert.False(WindowsTasks.IsLocalAdmin(new("S-1-5-21-1-2-3-9999")));
    }
}
