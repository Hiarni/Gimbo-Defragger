using System.Text.Json;
using System.Text.Json.Serialization;
using GimboDefragger.Core.Engine;
using GimboDefragger.Core.Settings;

namespace GimboDefragger.Core.Automation;

/// <summary>Ein Eintrag im Verlauf.</summary>
public sealed record HistoryEntry
{
    public DateTime Time { get; init; }
    public string Drive { get; init; } = "";
    public string Label { get; init; } = "";
    public JobKind Job { get; init; }
    public bool Automatic { get; init; }
    public bool Cancelled { get; init; }
    public bool DryRun { get; init; }
    public bool Failed { get; init; }
    public double FragmentationBefore { get; init; }
    public double FragmentationAfter { get; init; }
    /// <summary>Vorher und nachher wirklich gemessen (false: Windows-Optimierung ohne Vorher- oder Nachher-Wert).</summary>
    public bool FragMeasured { get; init; } = true;
    public long FilesMoved { get; init; }
    public long BytesMoved { get; init; }
    public TimeSpan Duration { get; init; }
    public string Text { get; init; } = "";
    /// <summary>Auslöser eines automatischen Laufs: "schedule" oder "idle" (null: von Hand oder ältere Einträge).</summary>
    public string? Trigger { get; init; }
    /// <summary>Warum die Automatik das Laufwerk gepflegt hat, wenn es nicht die Fragmentierung war (z. B. zersplitterter freier Platz).</summary>
    public string? Reason { get; init; }
}

/// <summary>Verlauf aller Läufe (höchstens 500 Einträge) in %APPDATA%\GimboDefragger\history.json.</summary>
public static class RunHistory
{
    private static readonly object Lock = new();
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = false, Converters = { new JsonStringEnumConverter() } };

    public static string? OverridePath { get; set; }

    /// <summary>Wie viele Tage Einträge bleiben (0 = unbegrenzt); setzt die App aus den Einstellungen.</summary>
    public static Func<int>? KeepDays { get; set; }

    private static bool Expired(DateTime t, int days) => days > 0 && t < DateTime.Now.AddDays(-days);

    private static string FilePath => OverridePath ?? Path.Combine(AppSettings.Folder, "history.json");

    /// <summary>
    /// Einträge roh laden: Einträge, die diese Version nicht lesen kann (z. B. eine Laufart einer neueren Version), bleiben so
    /// erhalten und gehen beim nächsten Speichern nicht verloren. damaged: die Datei war nicht lesbar.
    /// </summary>
    private static List<JsonElement> LoadRaw(out bool damaged) =>
        SafeFile.Load(FilePath, t => JsonSerializer.Deserialize<List<JsonElement>>(t), out damaged) ?? new();

    private static HistoryEntry? Parse(JsonElement e)
    {
        try { return e.ValueKind == JsonValueKind.Object ? e.Deserialize<HistoryEntry>(Json) : null; }
        catch { return null; }
    }

    /// <summary>Zeitpunkt eines Eintrags; Einträge ohne lesbare Zeit verfallen nie.</summary>
    private static DateTime TimeOf(JsonElement e) =>
        Parse(e)?.Time ?? (e.ValueKind == JsonValueKind.Object && e.TryGetProperty(nameof(HistoryEntry.Time), out var t) && t.TryGetDateTime(out var d) ? d : DateTime.MaxValue);

    /// <summary>Einträge aus dem Text der Datei; einzelne unlesbare Einträge werden übersprungen.</summary>
    internal static List<HistoryEntry> ParseAll(string json) =>
        (JsonSerializer.Deserialize<List<JsonElement>>(json) ?? new()).Select(Parse).OfType<HistoryEntry>().ToList();

    public static List<HistoryEntry> Load()
    {
        lock (Lock)
        {
            return LoadRaw(out _).Select(Parse).OfType<HistoryEntry>().ToList();
        }
    }

    public static void Add(HistoryEntry e)
    {
        lock (Lock)
        {
            var list = LoadRaw(out bool damaged);
            // eine unlesbare Datei nicht still überschreiben, sondern beiseitelegen
            if (damaged) SafeFile.KeepDamaged(FilePath);
            list.Insert(0, JsonSerializer.SerializeToElement(e, Json));
            if (list.Count > 500) list.RemoveRange(500, list.Count - 500);
            int days = KeepDays?.Invoke() ?? 0;
            bool expired = list.RemoveAll(x => Expired(TimeOf(x), days)) > 0;
            Write(list, dropOld: expired);
        }
    }

    /// <summary>Einträge löschen, die älter als die eingestellte Zahl Tage sind; gibt die Anzahl zurück.</summary>
    public static int Prune(int? keepDays = null)
    {
        int days = keepDays ?? KeepDays?.Invoke() ?? 0;
        if (days <= 0) return 0;
        lock (Lock)
        {
            if (!File.Exists(FilePath)) return 0;
            var list = LoadRaw(out bool damaged);
            if (damaged) return 0; // nichts Lesbares: nichts anfassen
            int removed = list.RemoveAll(x => Expired(TimeOf(x), days));
            if (removed > 0) Write(list, dropOld: true);
            return removed;
        }
    }

    private static void Write(List<JsonElement> list, bool dropOld = false)
    {
        try
        {
            SafeFile.Write(FilePath, JsonSerializer.Serialize(list, Json), dropOld);
        }
        catch
        {
            // Verlauf ist nicht kritisch
        }
    }

    public static void Clear()
    {
        lock (Lock)
        {
            SafeFile.Delete(FilePath);
        }
    }
}
