using System.Globalization;
using System.Xml.Linq;
using GimboDefragger.Core.Settings;

namespace GimboDefragger.Core.Automation;

/// <summary>Prüft unabhängig von der Windows-Aufgabe, ob ein Lauf fällig ist: eine veraltete Aufgabe soll nicht täglich pflegen, wenn „monatlich“ eingestellt ist.</summary>
public static class ScheduleCheck
{
    /// <summary>Windows startet Aufgaben etwas früher oder später; so viel Spielraum gilt noch als Termin.</summary>
    public static readonly TimeSpan Slack = TimeSpan.FromMinutes(10);

    /// <summary>Ein Lauf so kurz vor dem Termin (z. B. ein nachgeholter) deckt ihn mit ab, sonst liefe die Pflege zweimal hintereinander.</summary>
    public static readonly TimeSpan Cover = TimeSpan.FromHours(6);

    public static TimeOnly TimeOf(AppSettings s) =>
        TimeOnly.TryParseExact(s.ScheduleTime, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var t)
            ? t
            : TimeOnly.TryParse(s.ScheduleTime, CultureInfo.InvariantCulture, out t) ? t : new TimeOnly(3, 0);

    /// <summary>Bis einschließlich <paramref name="now"/>.</summary>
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
    /// Ab dem letzten automatischen Lauf (auch Zeitplan): täglich = anderer Kalendertag und 12 h, wöchentlich = 7 Tage, monatlich = ein Kalendermonat.
    /// Eine zurückgestellte Uhr blockiert nicht.
    /// </summary>
    public static bool IdleDue(AppSettings s, DateTime now)
    {
        var last = s.LastAutoRun;
        // nur deutlich zurückgestellte Uhr gilt: nicht die Winterzeit-Stunde oder eine Korrektur aus dem Netz
        if (last == default || last > now + TimeSpan.FromHours(2)) return true;
        return s.IdleFrequency switch
        {
            IdleFrequency.Weekly => now.Date >= last.Date.AddDays(7),
            IdleFrequency.Monthly => now.Date >= last.Date.AddMonths(1),
            // nicht kurz vor und kurz nach Mitternacht
            _ => now.Date > last.Date && now - last >= TimeSpan.FromHours(12),
        };
    }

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

    /// <summary>Fällig, wenn seit dem letzten Termin keiner lief: Verpasstes wird nachgeholt, zu häufige Starts der Aufgabe nicht.</summary>
    public static bool IsDue(AppSettings s, DateTime now, DateTime lastScheduledRun)
    {
        if (!s.ScheduleEnabled) return false;
        // Lauf in der Zukunft: Uhr wurde zurückgestellt; sonst bliebe der Zeitplan bis dahin gesperrt
        if (lastScheduledRun > now + Slack) return true;
        var last = LastOccurrence(s, now + Slack);
        return lastScheduledRun < last - Cover;
    }

    /// <summary>null, wenn es sie nicht gibt oder sie nicht lesbar ist (z. B. ohne Adminrechte).</summary>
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

    /// <summary>Fehlende oder veraltete Aufgabe neu eintragen, bei ausgeschaltetem Zeitplan entfernen; true, wenn etwas geändert wurde.</summary>
    public static bool Repair(AppSettings s, string exePath, out string? error)
    {
        error = null;
        if (!s.ScheduleEnabled)
        {
            // die Aufgabe eines anderen Kontos bleibt (SetSchedule ließe sie stehen, das wäre keine Änderung)
            if (!WindowsTasks.Exists(WindowsTasks.ScheduleName) || WindowsTasks.ForeignOwner(ReadTask()) != null) return false;
            error = WindowsTasks.SetSchedule(s, exePath);
            return error == null;
        }
        var xml = ReadTask();
        // gegen die EXE prüfen, die SetSchedule eintragen würde (portable: die installierte; keine: neu eintragen, SetSchedule entfernt sie)
        if (xml != null && WindowsTasks.RunsAsMe(xml) && WindowsTasks.SafeExe(exePath) is { } exe && Starter.Current(exe) && Matches(xml, s, Starter.CommandFor(exe))) return false;
        error = WindowsTasks.SetSchedule(s, exePath);
        return error == null;
    }

    /// <summary>Ohne Anführungszeichen; null bei unlesbarem XML.</summary>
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

    /// <summary>Vergleicht Häufigkeit, Uhrzeit, Tage und Programmpfad; eine in Windows deaktivierte, ohne Adminrechte oder mit anderen Argumenten passt nicht.</summary>
    public static bool Matches(string taskXml, AppSettings s, string exePath)
    {
        try
        {
            var doc = XDocument.Parse(taskXml);
            XNamespace ns = doc.Root?.Name.Namespace ?? XNamespace.None;
            var trigger = doc.Descendants(ns + "CalendarTrigger").SingleOrDefault();
            if (trigger == null) return false;
            // ältere Aufgaben starteten im Akkubetrieb nicht (Termin verpasst); jetzt pausiert Gimbo selbst
            if (doc.Descendants(ns + "DisallowStartIfOnBatteries").Any(e => e.Value == "true")) return false;
            // in der Aufgabenplanung deaktiviert (Aufräumprogramm): Gimbo zeigt den Zeitplan als an, er liefe aber nie; fehlt der Eintrag, gilt „an“
            if (trigger.Element(ns + "Enabled")?.Value.Trim() is "false" or "0" || doc.Root?.Element(ns + "Settings")?.Element(ns + "Enabled")?.Value.Trim() is "false" or "0") return false;
            if (doc.Descendants(ns + "RunLevel").FirstOrDefault()?.Value.Trim() != "HighestAvailable") return false;
            if (doc.Descendants(ns + "Arguments").FirstOrDefault()?.Value.Trim() != "--auto") return false;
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
