using System.Text.Json;
using GimboDefragger.Core.Settings;
using GimboDefragger.Core.Util;

namespace GimboDefragger.Core.Automation;

/// <summary>Fragmentierung eines Laufwerks zu einem Zeitpunkt; <see cref="AfterRun"/>: Wert direkt nach einer Optimierung.</summary>
public sealed record FragPoint(DateTime Time, double Fragmentation, bool AfterRun = false);

/// <summary>Wie schnell ein Laufwerk wieder zersplittert und wann sich Optimieren lohnt.</summary>
public sealed record FragForecast(double PerWeek, double? DaysUntilThreshold, string Text);

/// <summary>
/// Verlauf der Fragmentierung je Laufwerk in %APPDATA%\GimboDefragger\frag-history.json (Schlüssel: Buchstabe und Größe,
/// damit ein anderes Laufwerk unter demselben Buchstaben neu beginnt). Höchstens 400 Punkte je Laufwerk.
/// </summary>
public static class FragHistory
{
    private static readonly object Lock = new();
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = false };

    public static string? OverridePath { get; set; }

    /// <summary>Wie viele Tage Punkte bleiben (0 = unbegrenzt); setzt die App aus den Einstellungen.</summary>
    public static Func<int>? KeepDays { get; set; }

    /// <summary>Zu alte Punkte entfernen; true, wenn sich etwas geändert hat.</summary>
    private static bool Trim(Dictionary<string, List<FragPoint>> all, int days)
    {
        if (days <= 0) return false;
        var limit = DateTime.Now.AddDays(-days);
        bool changed = false;
        foreach (var key in all.Keys.ToList())
        {
            if (all[key].RemoveAll(p => p.Time < limit) > 0) changed = true;
            if (all[key].Count == 0) all.Remove(key);
        }
        return changed;
    }

    /// <summary>Punkte löschen, die älter als die eingestellte Zahl Tage sind.</summary>
    public static void Prune(int? keepDays = null)
    {
        int days = keepDays ?? KeepDays?.Invoke() ?? 0;
        if (days <= 0) return;
        lock (Lock)
        {
            if (!File.Exists(FilePath)) return;
            var all = LoadAll();
            if (Trim(all, days)) Write(all);
        }
    }

    private static void Write(Dictionary<string, List<FragPoint>> all)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            File.WriteAllText(FilePath + ".tmp", JsonSerializer.Serialize(all, Json));
            File.Move(FilePath + ".tmp", FilePath, true);
        }
        catch
        {
            // Verlauf ist nicht kritisch
        }
    }

    private static string FilePath => OverridePath ?? Path.Combine(AppSettings.Folder, "frag-history.json");

    public static string KeyOf(string letter, long totalBytes) => $"{letter.TrimEnd('\\').ToUpperInvariant()}|{totalBytes}";

    private static Dictionary<string, List<FragPoint>> LoadAll()
    {
        try
        {
            if (File.Exists(FilePath))
                return JsonSerializer.Deserialize<Dictionary<string, List<FragPoint>>>(File.ReadAllText(FilePath), Json) ?? new();
        }
        catch
        {
            // beschädigt: neu beginnen
        }
        return new();
    }

    public static List<FragPoint> Load(string key)
    {
        lock (Lock) return LoadAll().TryGetValue(key, out var l) ? l : new();
    }

    /// <summary>
    /// Punkt anhängen. Innerhalb einer Stunde ersetzt ein neuer Punkt den vorigen (außer der vorige stammt von einem Lauf
    /// und der neue nicht: dann bleibt der Wert nach dem Lauf stehen).
    /// </summary>
    public static void Add(string key, FragPoint p)
    {
        lock (Lock)
        {
            var all = LoadAll();
            if (!all.TryGetValue(key, out var list)) all[key] = list = new();
            if (list.Count > 0 && p.Time - list[^1].Time < TimeSpan.FromHours(1) && (p.AfterRun || !list[^1].AfterRun)) list[^1] = p;
            else list.Add(p);
            if (list.Count > 400) list.RemoveRange(0, list.Count - 400);
            Trim(all, KeepDays?.Invoke() ?? 0);
            Write(all);
        }
    }

    /// <summary>
    /// Zuwachs seit der letzten Optimierung (pro Woche) und wann die Schwelle der Automatik erreicht wäre.
    /// null, wenn es noch zu wenig Punkte gibt (mindestens zwei, mindestens zwei Tage auseinander).
    /// </summary>
    public static FragForecast? Forecast(List<FragPoint> points, double thresholdPercent)
    {
        if (points.Count < 2) return null;
        int start = points.FindLastIndex(p => p.AfterRun);
        if (start < 0 || start == points.Count - 1) start = 0;
        var seg = points.Skip(start).ToList();
        if (seg.Count < 2) return null;
        double days = (seg[^1].Time - seg[0].Time).TotalDays;
        if (days < 2) return null;
        // Steigung nach kleinsten Quadraten (robuster als nur erster und letzter Punkt)
        double t0 = seg[0].Time.Ticks;
        var xs = seg.Select(p => (p.Time.Ticks - t0) / TimeSpan.TicksPerDay).ToList();
        var ys = seg.Select(p => p.Fragmentation * 100).ToList();
        double mx = xs.Average(), my = ys.Average();
        double sxx = xs.Sum(x => (x - mx) * (x - mx));
        double perDay = sxx > 0 ? xs.Zip(ys).Sum(t => (t.First - mx) * (t.Second - my)) / sxx : 0;
        double perWeek = perDay * 7;
        double now = seg[^1].Fragmentation * 100;
        double? until = null;
        if (perDay > 0.0005)
            until = now >= thresholdPercent ? 0 : (thresholdPercent - now) / perDay;

        string text;
        if (perWeek < 0.05)
            text = L.T("Bleibt praktisch gleich: Optimieren ist selten nötig, ein monatlicher Zeitplan reicht.",
                       "Stays practically the same: optimizing is rarely needed, a monthly schedule is enough.");
        else if (until is 0)
            text = L.T($"Steigt um {perWeek:0.0} % pro Woche und liegt über der Schwelle von {thresholdPercent:0.#} %: Optimieren lohnt sich jetzt.",
                       $"Rises {perWeek:0.0} % per week and is above the {thresholdPercent:0.#} % threshold: optimizing pays off now.");
        else if (until is { } d)
        {
            string when = d < 10 ? L.T("ein wöchentlicher Zeitplan passt", "a weekly schedule fits")
                : d < 45 ? L.T("alle zwei bis vier Wochen reicht", "every two to four weeks is enough")
                : L.T("ein monatlicher Zeitplan reicht", "a monthly schedule is enough");
            text = L.T($"Steigt um {perWeek:0.0} % pro Woche, die Schwelle von {thresholdPercent:0.#} % wäre in etwa {Math.Ceiling(d):0} Tagen erreicht: {when}.",
                       $"Rises {perWeek:0.0} % per week, the {thresholdPercent:0.#} % threshold would be reached in about {Math.Ceiling(d):0} days: {when}.");
        }
        else
            text = L.T("Wird eher weniger: nichts zu tun.", "Is rather going down: nothing to do.");
        return new FragForecast(perWeek, until, text);
    }
}
