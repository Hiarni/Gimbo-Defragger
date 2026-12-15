using System.Globalization;
using System.Xml.Linq;
using GimboDefragger.Core.Settings;

namespace GimboDefragger.Core.Automation;

/// <summary>
/// Prüft unabhängig von der Windows-Aufgabe, ob ein Zeitplan-Lauf wirklich fällig ist, und ob die eingetragene Aufgabe zu den
/// Einstellungen passt. Schützt davor, dass eine veraltete Aufgabe (z. B. noch täglich und zur ersten Uhrzeit) jeden Tag pflegt,
/// obwohl „monatlich“ eingestellt ist.
/// </summary>
public static class ScheduleCheck
{
    /// <summary>Windows startet eine Aufgabe auch etwas früher oder später; so viel Spielraum gilt noch als Termin.</summary>
    public static readonly TimeSpan Slack = TimeSpan.FromMinutes(10);

    public static TimeOnly TimeOf(AppSettings s) =>
        TimeOnly.TryParseExact(s.ScheduleTime, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var t)
            ? t
            : TimeOnly.TryParse(s.ScheduleTime, CultureInfo.InvariantCulture, out t) ? t : new TimeOnly(3, 0);

    /// <summary>Letzter planmäßiger Termin bis einschließlich <paramref name="now"/>.</summary>
    public static DateTime LastOccurrence(AppSettings s, DateTime now)
    {
        var time = TimeOf(s).ToTimeSpan();
        switch (s.ScheduleFrequency)
        {
            case ScheduleFrequency.Daily:
            {
                var d = now.Date + time;
                return d <= now ? d : d.AddDays(-1);
            }
            case ScheduleFrequency.Monthly:
            {
                int day = Math.Clamp(s.ScheduleMonthDay, 1, 28);
                var d = new DateTime(now.Year, now.Month, day) + time;
                return d <= now ? d : d.AddMonths(-1);
            }
            default:
            {
                var days = s.ScheduleDays.Count > 0 ? s.ScheduleDays : [0];
                for (int i = 0; i <= 7; i++)
                {
                    var d = now.Date.AddDays(-i) + time;
                    if (d <= now && days.Contains((int)d.DayOfWeek)) return d;
                }
                return now.Date.AddDays(-7) + time;
            }
        }
    }

    /// <summary>
    /// Darf die Pflege im Leerlauf heute laufen? Gezählt ab dem letzten automatischen Lauf (auch nach Zeitplan):
    /// täglich = anderer Kalendertag, wöchentlich = 7 Tage später, monatlich = einen Kalendermonat später.
    /// Eine zurückgestellte Uhr (letzter Lauf in der Zukunft) blockiert nicht.
    /// </summary>
    public static bool IdleDue(AppSettings s, DateTime now)
    {
        var last = s.LastAutoRun;
        // nur eine deutlich zurückgestellte Uhr gilt als fällig: nicht die Stunde der Winterzeit-Umstellung oder eine Korrektur aus dem Netz
        if (last == default || last > now + TimeSpan.FromHours(2)) return true;
        return s.IdleFrequency switch
        {
            IdleFrequency.Weekly => now.Date >= last.Date.AddDays(7),
            IdleFrequency.Monthly => now.Date >= last.Date.AddMonths(1),
            _ => now.Date > last.Date,
        };
    }

    /// <summary>Nächster planmäßiger Termin nach <paramref name="now"/> (für die Anzeige „Nächster Lauf“).</summary>
    public static DateTime NextOccurrence(AppSettings s, DateTime now)
    {
        var time = TimeOf(s).ToTimeSpan();
        switch (s.ScheduleFrequency)
        {
            case ScheduleFrequency.Daily:
            {
                var d = now.Date + time;
                return d > now ? d : d.AddDays(1);
            }
            case ScheduleFrequency.Monthly:
            {
                int day = Math.Clamp(s.ScheduleMonthDay, 1, 28);
                var d = new DateTime(now.Year, now.Month, day) + time;
                return d > now ? d : d.AddMonths(1);
            }
            default:
            {
                var days = s.ScheduleDays.Count > 0 ? s.ScheduleDays : [0];
                for (int i = 0; i <= 7; i++)
                {
                    var d = now.Date.AddDays(i) + time;
                    if (d > now && days.Contains((int)d.DayOfWeek)) return d;
                }
                return now.Date.AddDays(7) + time;
            }
        }
    }

    /// <summary>
    /// Ist ein Zeitplan-Lauf jetzt fällig? Ja, wenn seit dem letzten planmäßigen Termin noch keiner lief. Ein verpasster Termin
    /// (PC war aus) wird so nachgeholt, ein zu häufiger Start der Aufgabe aber nicht.
    /// </summary>
    public static bool IsDue(AppSettings s, DateTime now, DateTime lastScheduledRun)
    {
        if (!s.ScheduleEnabled) return false;
        // letzter Lauf in der Zukunft: die Uhr ging vor und wurde zurückgestellt; sonst bliebe der Zeitplan bis dahin gesperrt
        if (lastScheduledRun > now + Slack) return true;
        var last = LastOccurrence(s, now + Slack);
        return lastScheduledRun < last - Slack;
    }

    /// <summary>Die eingetragene Aufgabe als XML (null, wenn es sie nicht gibt oder sie nicht lesbar ist, z. B. ohne Adminrechte).</summary>
    public static string? ReadTask(string name = WindowsTasks.ScheduleName)
    {
        try
        {
            var (code, xml) = ConsoleTool.Run("schtasks.exe", $"/Query /TN \"{name}\" /XML", 15000);
            return code == 0 && xml.Contains("<Task", StringComparison.Ordinal) ? xml[xml.IndexOf('<')..] : null;
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// Bringt die Windows-Aufgabe in Einklang mit den Einstellungen: fehlt sie, ist sie veraltet (andere Häufigkeit, Uhrzeit,
    /// Tage oder Programmpfad) oder ist der Zeitplan aus und sie steht noch da, wird sie neu eingetragen bzw. entfernt.
    /// Rückgabe: true, wenn etwas geändert wurde; Fehlertext in <paramref name="error"/>.
    /// </summary>
    public static bool Repair(AppSettings s, string exePath, out string? error)
    {
        error = null;
        if (!s.ScheduleEnabled)
        {
            if (!WindowsTasks.Exists(WindowsTasks.ScheduleName)) return false;
            error = WindowsTasks.SetSchedule(s, exePath);
            return error == null;
        }
        var xml = ReadTask();
        // gegen die EXE prüfen, mit der SetSchedule eintragen würde (portable: die der installierten Version; keine: neu eintragen lassen, SetSchedule entfernt sie)
        if (xml != null && WindowsTasks.SafeExe(exePath, xml) is { } exe && Matches(xml, s, exe)) return false;
        error = WindowsTasks.SetSchedule(s, exePath);
        return error == null;
    }

    /// <summary>Programmpfad der Aufgabe (ohne Anführungszeichen), null bei unlesbarem XML.</summary>
    public static string? CommandOf(string taskXml)
    {
        try
        {
            var doc = XDocument.Parse(taskXml);
            XNamespace ns = doc.Root?.Name.Namespace ?? XNamespace.None;
            return doc.Descendants(ns + "Command").FirstOrDefault()?.Value.Trim().Trim('"') ?? "";
        }
        catch
        {
            return null;
        }
    }

    /// <summary>Passt die von Windows gelesene Aufgabe (XML) zu den Einstellungen? Häufigkeit, Uhrzeit, Tage und Programmpfad.</summary>
    public static bool Matches(string taskXml, AppSettings s, string exePath)
    {
        try
        {
            var doc = XDocument.Parse(taskXml);
            XNamespace ns = doc.Root?.Name.Namespace ?? XNamespace.None;
            var trigger = doc.Descendants(ns + "CalendarTrigger").SingleOrDefault();
            if (trigger == null) return false;
            string start = trigger.Element(ns + "StartBoundary")?.Value ?? "";
            if (!DateTime.TryParse(start, CultureInfo.InvariantCulture, DateTimeStyles.None, out var st) || TimeOnly.FromDateTime(st) != TimeOf(s))
                return false;
            switch (s.ScheduleFrequency)
            {
                case ScheduleFrequency.Daily:
                    if (trigger.Element(ns + "ScheduleByDay") == null) return false;
                    break;
                case ScheduleFrequency.Monthly:
                    var day = trigger.Descendants(ns + "Day").Select(e => e.Value).ToList();
                    if (trigger.Element(ns + "ScheduleByMonth") == null || day.Count != 1 || day[0] != Math.Clamp(s.ScheduleMonthDay, 1, 28).ToString(CultureInfo.InvariantCulture))
                        return false;
                    break;
                default:
                    var week = trigger.Element(ns + "ScheduleByWeek")?.Element(ns + "DaysOfWeek");
                    if (week == null) return false;
                    var want = (s.ScheduleDays.Count > 0 ? s.ScheduleDays : [0]).Distinct().Select(d => WindowsTasks.Days[Math.Clamp(d, 0, 6)]).Order().ToList();
                    var have = week.Elements().Select(e => e.Name.LocalName).Order().ToList();
                    if (!want.SequenceEqual(have)) return false;
                    break;
            }
            return string.Equals(CommandOf(taskXml), exePath, StringComparison.OrdinalIgnoreCase);
        }
        catch
        {
            return false;
        }
    }
}
