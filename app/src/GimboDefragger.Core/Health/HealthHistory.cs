using System.Text.Json;
using GimboDefragger.Core.Automation;
using GimboDefragger.Core.Settings;
using GimboDefragger.Core.Util;

namespace GimboDefragger.Core.Health;

/// <summary>Zähler, die nur steigen sollten, wenn etwas nicht stimmt.</summary>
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

public sealed record HealthChange(string Name, long Before, long After, bool Heat, bool Critical)
{
    public string Text => Heat
        ? L.T($"{Name}: {Fmt.Number(After - Before)} min mehr (jetzt {Fmt.Number(After)} min)", $"{Name}: {Fmt.Number(After - Before)} min more (now {Fmt.Number(After)} min)")
        : $"{Name}: {Fmt.Number(Before)} → {Fmt.Number(After)}";
}

public sealed record HealthTrend(DateTime Since, int Samples, List<HealthChange> Changes)
{
    public bool Worse => Changes.Count > 0;
}

/// <summary>Höchstens ein Messpunkt je Platte und Tag; so fällt auf, wenn defekte Sektoren, Fehler oder Hitzeminuten dazukommen.</summary>
public static class HealthHistory
{
    private static readonly object Lock = new();
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = false };

    public static string? OverridePath { get; set; }

    private static string FilePath => OverridePath ?? Path.Combine(AppSettings.Folder, "health-history.json");

    /// <summary>Seriennummer, sonst Modell und Nummer.</summary>
    public static string KeyOf(DriveHealth h, string model, int disk) =>
        h.Serial.Length > 0 ? "SN:" + h.Serial : $"M:{model}#{disk}";

    /// <summary>Ohne Seriennummer kann die Nummer beim Umstecken zu einer baugleichen Platte wandern: nur als Verlauf zeigen, nicht melden.</summary>
    public static bool IsFallbackKey(string key) => key.StartsWith("M:", StringComparison.Ordinal);

    /// <summary>Nur Zähler, die bei einer gesunden Platte gleich bleiben.</summary>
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

    /// <summary>damaged: die Datei (samt Sicherung) war nicht lesbar.</summary>
    private static Dictionary<string, List<HealthSample>> LoadAll(out bool damaged) =>
        SafeFile.Load(FilePath, t => JsonSerializer.Deserialize<Dictionary<string, List<HealthSample>>>(t, Json), out damaged) ?? new();

    public static List<HealthSample> Load(string key)
    {
        lock (Lock) return LoadAll(out _).TryGetValue(key, out var l) ? l : new();
    }

    /// <summary>Gibt zurück, was seit dem letzten Messpunkt gestiegen ist: so kommt jede Verschlechterung genau einmal als Warnung.</summary>
    public static List<HealthChange> Record(string key, DriveHealth h, DateTime? now = null)
    {
        var sample = HealthSample.From(h, now ?? DateTime.Now);
        lock (Lock)
        {
            var all = LoadAll(out bool damaged);
            if (!all.TryGetValue(key, out var list)) list = new();
            var changes = Apply(list, sample, out bool store);
            if (!store) return changes;
            all[key] = list;
            try
            {
                // unlesbare Datei nicht still überschreiben, sondern beiseitelegen
                if (damaged) SafeFile.KeepDamaged(FilePath);
                SafeFile.Write(FilePath, JsonSerializer.Serialize(all, Json));
            }
            catch
            {
                // Verlauf ist nicht kritisch
            }
            return changes;
        }
    }

    /// <summary>Am selben Tag ergänzt der Punkt den vorigen; store: false ohne jeden Zähler (Abfrage gescheitert).</summary>
    internal static List<HealthChange> Apply(List<HealthSample> list, HealthSample sample, out bool store)
    {
        store = HasCounters(sample);
        if (!store) return new();
        if (list.Count > 0 && OtherDisk(Latest(list), sample))
        {
            // andere Platte unter demselben Schlüssel: Verlauf neu beginnen
            list.Clear();
            list.Add(sample);
            return new();
        }
        // je Zähler gegen den letzten bekannten Wert: ein Messpunkt mit Lücken verschluckt so keinen Anstieg
        var changes = list.Count > 0 ? Compare(Latest(list), sample) : new List<HealthChange>();
        if (list.Count > 0 && list[^1].Time.Date == sample.Time.Date) list[^1] = Merge(sample, list[^1]);
        else list.Add(sample);
        if (list.Count > 400) list.RemoveRange(0, list.Count - 400);
        return changes;
    }

    private static bool HasCounters(HealthSample s) =>
        s.PowerOnHours != null || s.Reallocated != null || s.Pending != null || s.Uncorrectable != null || s.ReadErrorsUncorrected != null
        || s.MediaErrors != null || s.WarnTempMinutes != null || s.CritTempMinutes != null || s.Wear != null;

    private static HealthSample Merge(HealthSample s, HealthSample old) => s with
    {
        Temperature = s.Temperature ?? old.Temperature,
        PowerOnHours = s.PowerOnHours ?? old.PowerOnHours,
        Reallocated = s.Reallocated ?? old.Reallocated,
        Pending = s.Pending ?? old.Pending,
        Uncorrectable = s.Uncorrectable ?? old.Uncorrectable,
        ReadErrorsUncorrected = s.ReadErrorsUncorrected ?? old.ReadErrorsUncorrected,
        MediaErrors = s.MediaErrors ?? old.MediaErrors,
        WarnTempMinutes = s.WarnTempMinutes ?? old.WarnTempMinutes,
        CritTempMinutes = s.CritTempMinutes ?? old.CritTempMinutes,
        Wear = s.Wear ?? old.Wear,
    };

    /// <summary>Je Zähler der letzte bekannte Wert.</summary>
    private static HealthSample Latest(List<HealthSample> list)
    {
        var r = list[0];
        for (int i = 1; i < list.Count; i++) r = Merge(list[i], r);
        return r;
    }

    /// <summary>Je Zähler der erste bekannte Wert.</summary>
    private static HealthSample Earliest(List<HealthSample> list)
    {
        var r = list[^1];
        for (int i = list.Count - 2; i >= 0; i--) r = Merge(list[i], r);
        return r;
    }

    /// <summary>Betriebsstunden, neu zugewiesene Sektoren und NVMe-Medienfehler sinken nie; sind sie kleiner, ist es eine andere Platte.</summary>
    private static bool OtherDisk(HealthSample before, HealthSample now) =>
        (before.PowerOnHours is { } h0 && now.PowerOnHours is { } h1 && h1 + 24 < h0)
        || (before.Reallocated is { } r0 && now.Reallocated is { } r1 && r1 < r0)
        || (before.MediaErrors is { } m0 && now.MediaErrors is { } m1 && m1 < m0);

    /// <summary>Erster gegen letzten bekannten Wert je Zähler.</summary>
    public static HealthTrend? Trend(List<HealthSample> list) =>
        list.Count == 0 ? null : new HealthTrend(list[0].Time, list.Count, list.Count > 1 ? Compare(Earliest(list), Latest(list)) : new());
}
