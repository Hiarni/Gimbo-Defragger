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
    public long FilesMoved { get; init; }
    public long BytesMoved { get; init; }
    public TimeSpan Duration { get; init; }
    public string Text { get; init; } = "";
}

/// <summary>Verlauf aller Läufe (höchstens 500 Einträge) in %APPDATA%\GimboDefragger\history.json.</summary>
public static class RunHistory
{
    private static readonly object Lock = new();
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = false, Converters = { new JsonStringEnumConverter() } };

    public static string? OverridePath { get; set; }

    private static string FilePath => OverridePath ?? Path.Combine(AppSettings.Folder, "history.json");

    public static List<HistoryEntry> Load()
    {
        lock (Lock)
        {
            try
            {
                if (File.Exists(FilePath))
                    return JsonSerializer.Deserialize<List<HistoryEntry>>(File.ReadAllText(FilePath), Json) ?? new();
            }
            catch
            {
                // beschädigt: neu beginnen
            }
            return new();
        }
    }

    public static void Add(HistoryEntry e)
    {
        lock (Lock)
        {
            var list = Load();
            list.Insert(0, e);
            if (list.Count > 500) list.RemoveRange(500, list.Count - 500);
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
                File.WriteAllText(FilePath + ".tmp", JsonSerializer.Serialize(list, Json));
                File.Move(FilePath + ".tmp", FilePath, true);
            }
            catch
            {
                // Verlauf ist nicht kritisch
            }
        }
    }

    public static void Clear()
    {
        lock (Lock)
        {
            try { File.Delete(FilePath); } catch { }
        }
    }
}
