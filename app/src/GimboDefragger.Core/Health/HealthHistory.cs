using System.Text.Json;
using GimboDefragger.Core.Settings;
using GimboDefragger.Core.Util;

namespace GimboDefragger.Core.Health;

/// <summary>Ein Messpunkt der Zähler, die nur steigen sollten, wenn etwas nicht stimmt.</summary>
public sealed record HealthSample
{
    public DateTime Time { get; init; }
    public int? Temperature { get; init; }
    public long? PowerOnHours { get; init; }
    public long? Reallocated { get; init; }
    public long? Pending { get; init; }
    public long? Uncorrectable { get; init; }
    public long? ReadErrorsUncorrected { get; init; }
    public long? MediaErrors { get; init; }
    public long? WarnTempMinutes { get; init; }
    public long? CritTempMinutes { get; init; }
    public int? Wear { get; init; }

    public static HealthSample From(DriveHealth h, DateTime time) => new()
    {
        Time = time,
        Temperature = h.Temperature,
        PowerOnHours = h.PowerOnHours,
        Reallocated = h.Reallocated,
        Pending = h.Pending,
        Uncorrectable = h.Uncorrectable,
        ReadErrorsUncorrected = h.ReadErrorsUncorrected,
        MediaErrors = h.MediaErrors,
        WarnTempMinutes = h.WarnTempMinutes,
        CritTempMinutes = h.CritTempMinutes,
        Wear = h.Wear,
    };
}

/// <summary>Was seit einem früheren Messpunkt gestiegen ist.</summary>
public sealed record HealthChange(string Name, long Before, long After, bool Heat, bool Critical)
{
    public string Text => Heat
        ? L.T($"{Name}: {Fmt.Number(After - Before)} min mehr (jetzt {Fmt.Number(After)} min)", $"{Name}: {Fmt.Number(After - Before)} min more (now {Fmt.Number(After)} min)")
        : $"{Name}: {Fmt.Number(Before)} → {Fmt.Number(After)}";
}

/// <summary>Verlauf über die Zeit: seit wann gemessen wird und was sich verschlechtert hat.</summary>
public sealed record HealthTrend(DateTime Since, int Samples, List<HealthChange> Changes)
{
    public bool Worse => Changes.Count > 0;
}

/// <summary>
/// SMART-Verlauf je Platte in %APPDATA%\GimboDefragger\health-history.json: höchstens ein Messpunkt am Tag,
/// so fällt auf, wenn defekte Sektoren, Fehler oder Hitzeminuten dazukommen.
/// </summary>
public static class HealthHistory
{
    private static readonly object Lock = new();
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = false };

    public static string? OverridePath { get; set; }

    private static string FilePath => OverridePath ?? Path.Combine(AppSettings.Folder, "health-history.json");

    /// <summary>Schlüssel der Platte: Seriennummer, sonst Modell und Nummer.</summary>
    public static string KeyOf(DriveHealth h, string model, int disk) =>
        h.Serial.Length > 0 ? "SN:" + h.Serial : $"M:{model}#{disk}";

    /// <summary>Was zwischen zwei Messpunkten gestiegen ist (nur Zähler, die bei einer gesunden Platte gleich bleiben).</summary>
    public static List<HealthChange> Compare(HealthSample a, HealthSample b)
    {
        var list = new List<HealthChange>();
        void Check(string name, long? x, long? y, bool heat = false, bool critical = false)
        {
            if (x is { } before && y is { } after && after > before) list.Add(new HealthChange(name, before, after, heat, critical));
        }
        Check(L.T("Neu zugewiesene Sektoren", "Reallocated sectors"), a.Reallocated, b.Reallocated, critical: true);
        Check(L.T("Schwebende Sektoren", "Pending sectors"), a.Pending, b.Pending, critical: true);
        Check(L.T("Nicht korrigierbare Sektoren", "Uncorrectable sectors"), a.Uncorrectable, b.Uncorrectable, critical: true);
        Check(L.T("Nicht korrigierbare Lesefehler", "Uncorrectable read errors"), a.ReadErrorsUncorrected, b.ReadErrorsUncorrected, critical: true);
        Check(L.T("Medien- und Integritätsfehler", "Media and integrity errors"), a.MediaErrors, b.MediaErrors, critical: true);
        Check(L.T("Über kritischer Temperatur", "Above critical temperature"), a.CritTempMinutes, b.CritTempMinutes, heat: true, critical: true);
        Check(L.T("Über Warntemperatur", "Above warning temperature"), a.WarnTempMinutes, b.WarnTempMinutes, heat: true);
        return list;
    }

    private static Dictionary<string, List<HealthSample>> LoadAll()
    {
        try
        {
            if (File.Exists(FilePath))
                return JsonSerializer.Deserialize<Dictionary<string, List<HealthSample>>>(File.ReadAllText(FilePath), Json) ?? new();
        }
        catch
        {
            // beschädigt: neu beginnen
        }
        return new();
    }

    public static List<HealthSample> Load(string key)
    {
        lock (Lock) return LoadAll().TryGetValue(key, out var l) ? l : new();
    }

    /// <summary>
    /// Neuen Messpunkt speichern (am selben Tag ersetzt er den vorigen) und zurückgeben, was seit dem letzten Messpunkt
    /// gestiegen ist. So kommt jede Verschlechterung genau einmal als Warnung.
    /// </summary>
    public static List<HealthChange> Record(string key, DriveHealth h, DateTime? now = null)
    {
        var sample = HealthSample.From(h, now ?? DateTime.Now);
        lock (Lock)
        {
            var all = LoadAll();
            if (!all.TryGetValue(key, out var list)) all[key] = list = new();
            var changes = list.Count > 0 ? Compare(list[^1], sample) : new List<HealthChange>();
            if (list.Count > 0 && list[^1].Time.Date == sample.Time.Date) list[^1] = sample;
            else list.Add(sample);
            if (list.Count > 400) list.RemoveRange(0, list.Count - 400);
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
            return changes;
        }
    }

    /// <summary>Vergleich des ersten mit dem letzten Messpunkt.</summary>
    public static HealthTrend? Trend(List<HealthSample> list) =>
        list.Count == 0 ? null : new HealthTrend(list[0].Time, list.Count, list.Count > 1 ? Compare(list[0], list[^1]) : new());
}
