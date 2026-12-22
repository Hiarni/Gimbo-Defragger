using System.Text.Json;
using GimboDefragger.Core.Settings;
using GimboDefragger.Core.Util;

namespace GimboDefragger.Core.Automation;

/// <summary>Fragmentierung eines Laufwerks zu einem Zeitpunkt; <see cref="AfterRun"/>: Wert direkt nach einer Optimierung.</summary>
/// <param name="Actionable">Behebbarer Anteil für die Grenze; null bei älteren Punkten (dann gilt der Gesamtwert).</param>
public sealed record FragPoint(DateTime Time, double Fragmentation, bool AfterRun = false, double? Actionable = null);

public sealed record FragForecast(double PerWeek, double? DaysUntilThreshold, string Text);

/// <summary>Schlüssel Buchstabe und Größe, damit ein anderes Laufwerk unter demselben Buchstaben neu beginnt; höchstens 400 Punkte je Laufwerk.</summary>
public static class FragHistory
{
    private static readonly object Lock = new();
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = false };

    public static string? OverridePath { get; set; }

    /// <summary>0 = unbegrenzt; setzt die App aus den Einstellungen.</summary>
    public static Func<int>? KeepDays { get; set; }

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

    public static void Prune(int? keepDays = null)
    {
        int days = keepDays ?? KeepDays?.Invoke() ?? 0;
        if (days <= 0) return;
        lock (Lock)
        {
            if (!File.Exists(FilePath)) return;
            var all = LoadAll(out bool damaged);
            if (damaged) return; // nichts Lesbares: nichts anfassen
            if (Trim(all, days)) Write(all, dropOld: true);
        }
    }

    private static void Write(Dictionary<string, List<FragPoint>> all, bool dropOld = false)
    {
        try
        {
            SafeFile.Write(FilePath, JsonSerializer.Serialize(all, Json), dropOld);
        }
        catch
        {
            // Verlauf ist nicht kritisch
        }
    }

    private static string FilePath => OverridePath ?? Path.Combine(AppSettings.Folder, "frag-history.json");

    public static string KeyOf(string letter, long totalBytes) => $"{letter.TrimEnd('\\').ToUpperInvariant()}|{totalBytes}";

    /// <summary>damaged: die Datei (samt Sicherung) war nicht lesbar.</summary>
    private static Dictionary<string, List<FragPoint>> LoadAll(out bool damaged) =>
        SafeFile.Load(FilePath, t => JsonSerializer.Deserialize<Dictionary<string, List<FragPoint>>>(t, Json), out damaged) ?? new();

    public static List<FragPoint> Load(string key)
    {
        lock (Lock) return LoadAll(out _).TryGetValue(key, out var l) ? l : new();
    }

    /// <summary>Innerhalb einer Stunde ersetzt ein Punkt den vorigen derselben Art; nie den Höchststand vor einem Lauf (gehört zur Prognose).</summary>
    public static void Add(string key, FragPoint p)
    {
        lock (Lock)
        {
            var all = LoadAll(out bool damaged);
            // unlesbare Datei nicht still überschreiben, sondern beiseitelegen
            if (damaged) SafeFile.KeepDamaged(FilePath);
            if (!all.TryGetValue(key, out var list)) all[key] = list = new();
            Append(list, p);
            bool expired = Trim(all, KeepDays?.Invoke() ?? 0);
            Write(all, dropOld: expired);
        }
    }

    internal static void Append(List<FragPoint> list, FragPoint p)
    {
        if (list.Count > 0 && p.Time - list[^1].Time < TimeSpan.FromHours(1) && p.AfterRun == list[^1].AfterRun) list[^1] = p;
        else list.Add(p);
        if (list.Count > 400) list.RemoveRange(0, list.Count - 400);
    }

    /// <summary>
    /// Zuwachs pro Woche seit der letzten Optimierung; liegt der letzte Punkt direkt nach einem Lauf, zählt der letzte vollständige Zyklus davor.
    /// null bei weniger als zwei Punkten oder weniger als zwei Tagen Abstand.
    /// </summary>
    public static FragForecast? Forecast(List<FragPoint> points, double thresholdPercent)
    {
        if (points.Count < 2) return null;
        int last = points.FindLastIndex(p => p.AfterRun);
        int start, end = points.Count - 1;
        if (last < 0) start = 0;
        else if (last < end) start = last;
        else
        {
            // alte Anstiege und Abstürze nicht mischen, nur den letzten vollständigen Zyklus
            end = last - 1;
            int prev = last > 0 ? points.FindLastIndex(last - 1, p => p.AfterRun) : -1;
            start = prev < 0 ? 0 : prev;
        }
        if (end - start + 1 < 2) return null;
        var seg = points.Skip(start).Take(end - start + 1).ToList();
        double days = (seg[^1].Time - seg[0].Time).TotalDays;
        if (days < 2) return null;
        // Steigung nach kleinsten Quadraten (robuster als nur erster und letzter Punkt)
        double t0 = seg[0].Time.Ticks;
        var xs = seg.Select(p => (p.Time.Ticks - t0) / TimeSpan.TicksPerDay).ToList();
        // ältere Punkte kennen nur den Gesamtwert: durchgehend ein Maß, sonst kippt die Gerade beim Wechsel
        bool act = seg.All(p => p.Actionable != null) && points[^1].Actionable != null;
        double Y(FragPoint p) => (act ? p.Actionable!.Value : p.Fragmentation) * 100;
        var ys = seg.Select(Y).ToList();
        double mx = xs.Average(), my = ys.Average();
        double sxx = xs.Sum(x => (x - mx) * (x - mx));
        double perDay = sxx > 0 ? xs.Zip(ys).Sum(t => (t.First - mx) * (t.Second - my)) / sxx : 0;
        double perWeek = perDay * 7;
        // Ausgangspunkt ist der neueste Wert, im behebbaren Anteil, sobald er ihn kennt: daran misst die Automatik
        double now = (points[^1].Actionable ?? points[^1].Fragmentation) * 100;
        double? until = null;
        if (perDay > 0.0005)
            until = now >= thresholdPercent ? 0 : (thresholdPercent - now) / perDay;

        string text;
        // schon über der Schwelle: egal wie es weitergeht, jetzt lohnt es sich (sonst riete die Prognose daneben „nichts zu tun“)
        if (now >= thresholdPercent && (perWeek < 0.05 || until == null))
            text = (perWeek <= -0.05 ? L.T("Wird eher weniger, ", "Is rather going down, ") : L.T("Bleibt praktisch gleich, ", "Stays practically the same, "))
                + L.T($"liegt aber über der Schwelle von {thresholdPercent:0.#} %: Optimieren lohnt sich jetzt.",
                      $"but is above the {thresholdPercent:0.#} % threshold: optimizing pays off now.");
        else if (perWeek <= -0.05)
            text = L.T("Wird eher weniger: nichts zu tun.", "Is rather going down: nothing to do.");
        else if (perWeek < 0.05 || until == null)
            text = L.T("Bleibt praktisch gleich: Optimieren ist selten nötig, ein monatlicher Zeitplan reicht.",
                       "Stays practically the same: optimizing is rarely needed, a monthly schedule is enough.");
        else if (until is 0)
            text = L.T($"Steigt um {perWeek:0.0} % pro Woche und liegt über der Schwelle von {thresholdPercent:0.#} %: Optimieren lohnt sich jetzt.",
                       $"Rises {perWeek:0.0} % per week and is above the {thresholdPercent:0.#} % threshold: optimizing pays off now.");
        else
        {
            double d = until.Value;
            string when = d < 10 ? L.T("ein wöchentlicher Zeitplan passt", "a weekly schedule fits")
                : d < 45 ? L.T("alle zwei bis vier Wochen reicht", "every two to four weeks is enough")
                : L.T("ein monatlicher Zeitplan reicht", "a monthly schedule is enough");
            text = L.T($"Steigt um {perWeek:0.0} % pro Woche, die Schwelle von {thresholdPercent:0.#} % wäre in etwa {Math.Ceiling(d):0} Tagen erreicht: {when}.",
                       $"Rises {perWeek:0.0} % per week, the {thresholdPercent:0.#} % threshold would be reached in about {Math.Ceiling(d):0} days: {when}.");
        }
        return new FragForecast(perWeek, until, text);
    }
}
