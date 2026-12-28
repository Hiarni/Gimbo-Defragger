using System.Net;
using System.Text;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using GimboDefragger.App.Controls;
using GimboDefragger.App.ViewModels;
using GimboDefragger.Core.Automation;
using GimboDefragger.Core.Engine;
using GimboDefragger.Core.Health;
using GimboDefragger.Core.Model;
using GimboDefragger.Core.Settings;
using GimboDefragger.Core.Util;

namespace GimboDefragger.App;

/// <summary>Berichte als eigenständige HTML-Dateien mit eingebetteten Bildern: Laufwerk, alle Laufwerke, Läufe eines Zeitraums.</summary>
public static class ReportWriter
{
    public static string DefaultFolder => Path.Combine(AppSettings.Folder, "reports");

    /// <summary>Alter Standardordner; darin je nach Sprache „Berichte“ oder „Reports“.</summary>
    public static string OldDocumentsFolder => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Gimbo Defragger");

    /// <summary>Nur für Screenshots: Berichte woanders ablegen, ohne die Anzeige des Ordners zu ändern.</summary>
    public static string? FolderOverride { get; set; }

    /// <summary>Berichtsordner laut Einstellung (leer = Standard unter %APPDATA%).</summary>
    public static string FolderFor(AppSettings s) => FolderOverride ?? ConfiguredFolder(s);

    public static string ConfiguredFolder(AppSettings s) =>
        string.IsNullOrWhiteSpace(s.ReportFolder) || !MayWrite(s.ReportFolder) ? DefaultFolder : s.ReportFolder!;

    /// <summary>Ein eigener Ordner ist eingestellt, gilt aber nicht, weil dort nur Administratoren schreiben dürfen.</summary>
    public static bool FolderRefused(AppSettings s) => !string.IsNullOrWhiteSpace(s.ReportFolder) && !MayWrite(s.ReportFolder);

    private sealed record WriteCheck(string Folder, bool Ok);
    private static volatile WriteCheck? _lastCheck;

    /// <summary>
    /// UserMayWrite je Ordner nur einmal: sie liest die Rechte die Ordner hinauf, und die Anzeige fragt mehrmals je Aktualisierung im UI-Thread.
    /// Antwortet der Ordner nicht rechtzeitig (schlafende Platte), gilt er bis zur nächsten Frage als erlaubt; die Proben danach greifen dann.
    /// </summary>
    private static bool MayWrite(string folder)
    {
        if (_lastCheck is { } c && c.Folder == folder) return c.Ok;
        bool ok = true;
        if (!ReportFiles.Responds(() => ok = ReportFiles.UserMayWrite(folder), ReportFiles.ProbeTimeout)) return true;
        _lastCheck = new WriteCheck(folder, ok);
        return ok;
    }

    /// <summary>Ordner zum Anzeigen: unter %APPDATA% oder „Dokumente“ ohne den Benutzerpfad davor.</summary>
    public static string Friendly(string folder)
    {
        string roaming = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData).TrimEnd('\\');
        if (roaming.Length > 0 && folder.StartsWith(roaming + "\\", StringComparison.OrdinalIgnoreCase))
            return "%APPDATA%" + folder[roaming.Length..];
        string docs = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments).TrimEnd('\\');
        if (docs.Length > 0 && folder.StartsWith(docs + "\\", StringComparison.OrdinalIgnoreCase))
            return L.T("Dokumente", "Documents") + folder[docs.Length..];
        string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile).TrimEnd('\\');
        if (home.Length > 0 && folder.StartsWith(home + "\\", StringComparison.OrdinalIgnoreCase))
            return "%USERPROFILE%" + folder[home.Length..];
        return folder;
    }

    private static string Stamp => DateTime.Now.ToString("yyyy-MM-dd HHmmss");

    private static string Save(string folder, string name, string html) => ReportFiles.Write(folder, name, html);

    public static string WriteDrive(DriveViewModel d, IReadOnlyList<HistoryEntry> history, AppSettings settings, string? folder = null, bool auto = false)
    {
        string html = DriveHtml(d, history, settings);
        return Save(folder ?? FolderFor(settings), $"{L.T("Laufwerk", "Drive")} {d.Letter.TrimEnd(':')} {Stamp}", auto ? ReportFiles.MarkAuto(html) : html);
    }

    public static string DriveHtml(DriveViewModel d, IReadOnlyList<HistoryEntry> history, AppSettings settings)
    {
        var i = d.Info;
        var model = d.Model;
        var s = d.Stats;
        var h = d.Health;
        var sb = new StringBuilder();
        Head(sb, ReportKind.Drive, d.Name, L.T("Laufwerksbericht", "Drive report"), d.Name,
            $"{d.KindText} · {d.LongDetail}",
            h == null ? "" : $"<span class=\"pill {HealthClass(h.State)}\">{E(h.Summary)}</span>");

        sb.Append("<div class=\"grid\">");
        if (s == null && d.Supported)
        {
            // in dieser Sitzung nicht analysiert: den letzten bekannten Stand zeigen, sonst ausdrücklich „nicht analysiert“
            if (d.Known is { } k)
                Kpi(sb, L.T("Fragmentierung", "Fragmentation"), Fmt.Percent(k.Fragmentation), Advice(d, settings), FragClass(d, k.ForLimit, settings));
            else
                Kpi(sb, L.T("Fragmentierung", "Fragmentation"), "–", L.T("nicht analysiert", "not analysed"));
        }
        if (s != null)
        {
            if (d.FragUnknown)
                Kpi(sb, L.T("Fragmentierung", "Fragmentation"), L.T("unbekannt", "unknown"), Advice(d, settings));
            else
                Kpi(sb, L.T("Fragmentierung", "Fragmentation"), Fmt.Percent(s.Fragmentation), Advice(d, settings) + (MainViewModel.FixedShare(s.Fragmentation, s.ActionableFragmentation) is { } fixedNote ? " · " + fixedNote : ""), FragClass(d, s.ActionableFragmentation, settings));
            if (!d.Blocked)
            {
                Kpi(sb, L.T("Dateien", "Files"), Fmt.Number(s.Files), L.T($"{Fmt.Number(s.Folders)} Ordner", s.Folders == 1 ? "1 folder" : $"{Fmt.Number(s.Folders)} folders"));
                Kpi(sb, L.T("Fragmentiert", "Fragmented"), Fmt.Number(s.FragmentedFiles), Fmt.Bytes(s.Bytes(s.FragmentedClusters)));
                Kpi(sb, L.T("Überzählige Teile", "Extra pieces"), Fmt.Number(s.ExcessFragments));
                Kpi(sb, L.T("Freie Lücken", "Free gaps"), Fmt.Number(s.FreeGaps), L.T($"größte {Fmt.Bytes(s.Bytes(s.LargestGap))}", $"largest {Fmt.Bytes(s.Bytes(s.LargestGap))}"));
                Kpi(sb, "MFT", Fmt.Bytes(s.Bytes(s.MftClusters)), MftPieces(model));
            }
        }
        Kpi(sb, L.T("Frei", "Free"), Fmt.Bytes(i.FreeBytes), Fmt.Percent((double)i.FreeBytes / Math.Max(1, i.TotalBytes), 0));
        if (h != null) Kpi(sb, L.T("Gesundheit", "Health"), h.Summary, h.Temperature is { } t ? $"{t} °C" : "", HealthClass(h.State));
        sb.Append("</div>");
        if (d.Blocked) sb.Append($"<div class=\"card sub\">{E(d.BlockedText)}</div>");

        if (model?.Map is { } map)
        {
            sb.Append($"<div class=\"card\"><h2>{E(L.T("Karte", "Map"))}</h2>{MapTag(map, 100, 40, 9)}");
            Legend(sb, map);
            sb.Append("</div>");
        }

        HealthCard(sb, h);

        if (model != null)
        {
            var top = model.MostFragmented(30);
            if (top.Count > 0)
            {
                sb.Append($"<div class=\"card\"><h2>{E(L.T("Am stärksten zersplittert", "Most fragmented"))}</h2><table><tr><th>{E(L.T("Datei", "File"))}</th><th class=\"r\">{E(L.T("Teile", "Pieces"))}</th><th class=\"r\">{E(L.T("Größe", "Size"))}</th></tr>");
                foreach (var f in top)
                    sb.Append($"<tr><td class=\"path\">{E(model.PathOf(f))}</td><td class=\"r\">{f.Fragments}</td><td class=\"r\">{E(Fmt.Bytes(f.Size > 0 ? f.Size : f.Clusters * i.ClusterSize))}</td></tr>");
                sb.Append("</table></div>");
            }
        }

        RunsTable(sb, L.T("Verlauf", "History"), history.Where(e => e.Drive == d.Letter).Take(50), withDrive: false);
        Foot(sb, model?.ScanMethod);
        return sb.ToString();
    }

    public static string WriteOverall(IReadOnlyList<DriveViewModel> drives, IReadOnlyList<HistoryEntry> history, AppSettings settings, string? folder = null) =>
        Save(folder ?? FolderFor(settings), $"{L.T("Gesamtbericht", "Overall report")} {Stamp}", OverallHtml(drives, history, settings));

    public static string OverallHtml(IReadOnlyList<DriveViewModel> drives, IReadOnlyList<HistoryEntry> history, AppSettings settings)
    {
        var sb = new StringBuilder();
        string subject = drives.Count == 1 ? L.T("1 Laufwerk", "1 drive") : L.T($"{drives.Count} Laufwerke", $"{drives.Count} drives");
        Head(sb, ReportKind.Overall, subject, L.T("Gesamtbericht", "Overall report"), L.T("Alle Laufwerke", "All drives"),
            string.Join(" · ", drives.Select(d => d.Letter)));

        var hdds = drives.Where(d => d.Supported && d.IsHdd && Frag(d) != null).ToList();
        var since = DateTime.Now.AddDays(-30);
        var recent = history.Where(e => e.Time >= since && !e.DryRun).ToList();
        int warn = drives.Count(d => d.Health is { State: HealthState.Warning or HealthState.Bad });
        var verdicts = drives.Select(d => NeedsOptimize(d, settings)).ToList();
        int todo = verdicts.Count(v => v == true);
        int unrated = verdicts.Count(v => v == null);

        sb.Append("<div class=\"grid\">");
        int hddCount = drives.Count(d => d.IsHdd), ssdCount = drives.Count(d => d.IsSsd);
        Kpi(sb, L.T("Laufwerke", "Drives"), Fmt.Number(drives.Count),
            L.T($"{hddCount} HDD · {ssdCount} SSD", $"{hddCount} HDD · {ssdCount} SSD"));
        Kpi(sb, L.T("Speicher gesamt", "Total storage"), Fmt.Bytes(drives.Sum(d => d.Info.TotalBytes)),
            L.T($"{Fmt.Bytes(drives.Sum(d => d.Info.FreeBytes))} frei", $"{Fmt.Bytes(drives.Sum(d => d.Info.FreeBytes))} free"));
        if (hdds.Count > 0)
        {
            double avg = hdds.Average(d => Frag(d)!.Value);
            Kpi(sb, L.T("Fragmentierung HDDs", "HDD fragmentation"), Fmt.Percent(avg), L.T("Durchschnitt", "average"), FragClass(hdds[0], hdds.Average(d => FragForLimit(d)!.Value), settings));
        }
        // „alles in Ordnung“ nur, wenn auch wirklich alle Festplatten bewertet sind
        string todoHint = unrated > 0 ? L.T($"{unrated} nicht analysiert", $"{unrated} not analysed")
            : todo == 0 ? L.T("alles in Ordnung", "all fine") : todo == 1 ? L.T("Laufwerk", "drive") : L.T("Laufwerke", "drives");
        Kpi(sb, L.T("Optimieren empfohlen", "Optimization advised"), Fmt.Number(todo), todoHint, todo > 0 ? "warn" : unrated > 0 ? "" : "ok");
        // „alle gesund“ nur, wenn auch alle Werte liefern
        int noHealth = drives.Count(d => d.Health is null or { State: HealthState.Unknown });
        string healthHint = warn > 0 ? L.T("bitte prüfen", "please check")
            : noHealth == 0 ? L.T("alle gesund", "all healthy") : L.T($"{noHealth} ohne Gesundheitswerte", $"{noHealth} without health data");
        Kpi(sb, L.T("Gesundheit auffällig", "Health issues"), Fmt.Number(warn), healthHint, warn > 0 ? "err" : noHealth > 0 ? "" : "ok");
        Kpi(sb, L.T("Läufe (30 Tage)", "Runs (30 days)"), Fmt.Number(recent.Count),
            L.T($"{Fmt.Bytes(recent.Sum(e => e.BytesMoved))} verschoben", $"{Fmt.Bytes(recent.Sum(e => e.BytesMoved))} moved"));
        sb.Append("</div>");

        sb.Append($"<div class=\"card\"><h2>{E(L.T("Laufwerke", "Drives"))}</h2><table><tr><th>{E(L.T("Laufwerk", "Drive"))}</th><th>{E(L.T("Art", "Type"))}</th><th class=\"r\">{E(L.T("Größe", "Size"))}</th><th class=\"r\">{E(L.T("Frei", "Free"))}</th><th class=\"r\">{E(L.T("Fragmentierung", "Fragmentation"))}</th><th>{E(L.T("Gesundheit", "Health"))}</th><th>{E(L.T("Letzter Lauf", "Last run"))}</th><th>{E(L.T("Empfehlung", "Advice"))}</th></tr>");
        foreach (var d in drives)
        {
            var last = history.FirstOrDefault(e => e.Drive == d.Letter && !e.DryRun);
            string type = string.Join(" · ", new[] { d.Info.MediaText, d.Info.Bus }.Where(x => !string.IsNullOrEmpty(x)));
            double? fv = FragForLimit(d);
            string frag = !d.Supported ? "–"
                : d.FragUnknown ? L.T("unbekannt", "unknown")
                : d.Stats is { } st ? Fmt.Percent(st.Fragmentation)
                : d.Known is { } k ? Fmt.Percent(k.Fragmentation) + " · " + DriveViewModel.KnownDate(k)
                : L.T("nicht analysiert", "not analysed");
            string health = d.Health is { } hh ? hh.Summary + (hh.Temperature is { } t ? $" · {t} °C" : "") : "–";
            sb.Append($"<tr><td><b>{E(d.Name)}</b><div class=\"sub\">{E(d.Info.Model)}</div></td><td>{E(type)}</td><td class=\"r\">{E(Fmt.Bytes(d.Info.TotalBytes))}</td><td class=\"r\">{E(Fmt.Bytes(d.Info.FreeBytes))}</td>" +
                      $"<td class=\"r {(fv is { } f2 ? FragClass(d, f2, settings) : "")}\">{E(frag)}</td><td class=\"{HealthClass(d.Health?.State ?? HealthState.Unknown)}\">{E(health)}</td>" +
                      $"<td>{E(last != null ? Time(last.Time) + " · " + new HistoryRow(last).Job : "–")}</td><td>{E(Advice(d, settings))}</td></tr>");
        }
        sb.Append("</table></div>");

        var withMap = drives.Where(d => d.Model?.Map != null).ToList();
        if (withMap.Count > 0)
        {
            sb.Append($"<div class=\"card\"><h2>{E(L.T("Karten", "Maps"))}</h2><div class=\"maps\">");
            foreach (var d in withMap)
                sb.Append($"<figure>{MapTag(d.Model!.Map!, 60, 22, 6)}<figcaption><b>{E(d.Name)}</b> · {E(d.Stats is { } st ? Fmt.Percent(st.Fragmentation) : "")}</figcaption></figure>");
            sb.Append("</div>");
            Legend(sb, withMap[0].Model!.Map!, all: true);
            sb.Append("</div>");
        }

        var notes = drives.Where(d => d.Health is { Notes.Count: > 0 }).ToList();
        if (notes.Count > 0)
        {
            sb.Append($"<div class=\"card\"><h2>{E(L.T("Hinweise zur Gesundheit", "Health notes"))}</h2>");
            foreach (var d in notes)
                foreach (var n in d.Health!.Notes)
                    sb.Append($"<p><b>{E(d.Name)}:</b> <span class=\"warn\">{E(n)}</span></p>");
            sb.Append("</div>");
        }

        RunsTable(sb, L.T("Letzte Läufe", "Recent runs"), history.Take(25), withDrive: true);
        Foot(sb, null);
        return sb.ToString();
    }

    /// <summary>Laufbericht über die letzten <paramref name="days"/> Tage (0 = alle).</summary>
    public static string WriteRuns(IReadOnlyList<HistoryEntry> history, int days, AppSettings settings, string? folder = null) =>
        Save(folder ?? FolderFor(settings), $"{L.T("Läufe", "Runs")} {RangeText(days)} {Stamp}", RunsHtml(history, days));

    public static string RangeText(int days) => days switch
    {
        <= 0 => L.T("gesamt", "all time"),
        1 => L.T("heute", "today"),
        _ => L.T($"{days} Tage", $"{days} days"),
    };

    public static string RunsHtml(IReadOnlyList<HistoryEntry> history, int days)
    {
        var since = days <= 0 ? DateTime.MinValue : days == 1 ? DateTime.Today : DateTime.Now.AddDays(-days);
        var runs = history.Where(e => e.Time >= since).ToList();
        var real = runs.Where(e => !e.DryRun && !e.Failed).ToList();
        var sb = new StringBuilder();
        string range = days <= 0 ? L.T("alle Läufe", "all runs") : days == 1 ? L.T("heute", "today") : L.T($"letzte {days} Tage", $"last {days} days");
        Head(sb, ReportKind.Runs, L.T($"Läufe, {range}", $"Runs, {range}"), L.T("Laufbericht", "Run report"), L.T($"Läufe: {range}", $"Runs: {range}"),
            runs.Count > 0 ? $"{Time(runs[^1].Time)} – {Time(runs[0].Time)}" : L.T("keine Läufe im Zeitraum", "no runs in this period"));

        sb.Append("<div class=\"grid\">");
        Kpi(sb, L.T("Läufe", "Runs"), Fmt.Number(runs.Count), L.T($"{runs.Count(e => e.Automatic)} automatisch", $"{runs.Count(e => e.Automatic)} automatic"));
        Kpi(sb, L.T("Dateien verschoben", "Files moved"), Fmt.Number(real.Sum(e => e.FilesMoved)), Fmt.Bytes(real.Sum(e => e.BytesMoved)));
        Kpi(sb, L.T("Laufzeit gesamt", "Total time"), Fmt.Duration(TimeSpan.FromTicks(runs.Sum(e => e.Duration.Ticks))));
        // nur Läufe, die die Fragmentierung wirklich verändern (kein TRIM, keine Prüfung, nicht gestoppt)
        var opt = real.Where(e => HistoryRow.HasFragDelta(e) && e.FragmentationBefore > 0).ToList();
        if (opt.Count > 0)
            Kpi(sb, L.T("Fragmentierung gesenkt", "Fragmentation reduced"), Fmt.Percent(opt.Average(e => e.FragmentationBefore - e.FragmentationAfter)), L.T("im Schnitt je Lauf", "average per run"), "ok");
        Kpi(sb, "TRIM", Fmt.Number(real.Count(e => e.Job == JobKind.Retrim && !e.Cancelled)), L.T("Läufe", "runs"));
        int problems = runs.Count(e => e.Failed) + runs.Count(e => e.Cancelled);
        Kpi(sb, L.T("Fehler / gestoppt", "Errors / stopped"), $"{runs.Count(e => e.Failed)} / {runs.Count(e => e.Cancelled)}", "", problems == 0 ? "ok" : "warn");
        sb.Append("</div>");

        var byDrive = runs.GroupBy(e => e.Drive).OrderBy(g => g.Key).ToList();
        if (byDrive.Count > 0)
        {
            sb.Append($"<div class=\"card\"><h2>{E(L.T("Je Laufwerk", "Per drive"))}</h2><table><tr><th>{E(L.T("Laufwerk", "Drive"))}</th><th class=\"r\">{E(L.T("Läufe", "Runs"))}</th><th class=\"r\">{E(L.T("Dateien", "Files"))}</th><th class=\"r\">{E(L.T("Daten", "Data"))}</th><th class=\"r\">{E(L.T("Laufzeit", "Time"))}</th><th>{E(L.T("Fragmentierung", "Fragmentation"))}</th></tr>");
            foreach (var g in byDrive)
            {
                var ok = g.Where(e => !e.DryRun && !e.Failed).ToList();
                // wie in der Zusammenfassung: nur Läufe mit bekanntem Vorher-Wert (Windows-Optimierung ohne Messung hat dort 0)
                var optRuns = ok.Where(e => HistoryRow.HasFragDelta(e) && e.FragmentationBefore > 0).OrderBy(e => e.Time).ToList();
                string frag = optRuns.Count > 0 ? $"{Fmt.Percent(optRuns[0].FragmentationBefore)} → {Fmt.Percent(optRuns[^1].FragmentationAfter)}" : "–";
                string label = g.First().Label;
                sb.Append($"<tr><td><b>{E(string.IsNullOrEmpty(label) ? g.Key : $"{g.Key} {label}")}</b></td><td class=\"r\">{g.Count()}</td><td class=\"r\">{E(Fmt.Number(ok.Sum(e => e.FilesMoved)))}</td><td class=\"r\">{E(Fmt.Bytes(ok.Sum(e => e.BytesMoved)))}</td><td class=\"r\">{E(Fmt.Duration(TimeSpan.FromTicks(g.Sum(e => e.Duration.Ticks))))}</td><td>{E(frag)}</td></tr>");
            }
            sb.Append("</table></div>");
        }

        RunsTable(sb, L.T("Alle Läufe", "All runs"), runs, withDrive: true);
        if (runs.Count == 0) sb.Append($"<div class=\"card\"><p class=\"sub\">{E(L.T("In diesem Zeitraum gab es keine Läufe.", "There were no runs in this period."))}</p></div>");
        Foot(sb, null);
        return sb.ToString();
    }

    private static string E(string? s) => WebUtility.HtmlEncode(s ?? "");

    private static string Time(DateTime t) => t.ToString(L.German ? "dd.MM.yyyy HH:mm" : "yyyy-MM-dd HH:mm", L.Culture);

    // SSD: wie das Urteil in der App nie Warnung oder Fehler, nur ein Hinweis
    private static string FragClass(DriveViewModel d, double f, AppSettings s) => d.IsSsd ? (f < 0.02 ? "ok" : "info") : MainViewModel.FragLevel(f, s.AutoMinFragmentation) switch { 0 => "ok", 1 => "warn", _ => "err" };

    private static string HealthClass(HealthState s) => s switch { HealthState.Good => "ok", HealthState.Warning => "warn", HealthState.Bad => "err", _ => "" };

    private static string MftPieces(VolumeModel? model)
    {
        var mft = model?.Files.FirstOrDefault(f => (f.Flags & FileFlags.Mft) != 0);
        if (mft == null) return "";
        return mft.Fragments <= 1 ? L.T("1 Stück", "1 piece") : L.T($"{mft.Fragments} Teile", $"{mft.Fragments} pieces");
    }

    /// <summary>Empfehlung wie auf der Laufwerksseite.</summary>
    private static string Advice(DriveViewModel d, AppSettings settings)
    {
        if (!d.Supported) return L.T("nicht unterstützt", "not supported");
        if (d.Blocked) return L.T("über Windows pflegen", "maintain via Windows");
        // SSD: hängt nicht von der Fragmentierung ab (TRIM oder nichts)
        if (d.IsSsd) return AutoPlan.Choose(d.Info, null, settings) == JobKind.Retrim ? "TRIM" : L.T("alles in Ordnung", "all fine");
        // mit Laufwerksregel und schonendem Modus: schließt der Lauf dort keine Lücken, zählt zersplitterter freier Platz nicht
        if (d.Stats is { } s)
            return AutoPlan.Choose(d.Info, s, settings, d.Effective(settings)) switch
            {
                JobKind.Optimize => L.T("Optimieren", "Optimize"),
                JobKind.Defragment => L.T("Defragmentieren", "Defragment"),
                JobKind.Retrim => "TRIM",
                _ => L.T("alles in Ordnung", "all fine"),
            };
        // nicht analysiert: nach dem letzten bekannten Stand (AutoPlan ohne Werte hieße bei HDDs immer „Optimieren“)
        if (d.Known is { } k)
        {
            string date = DriveViewModel.KnownDate(k);
            return NeedsOptimize(d, settings) == true
                ? L.T($"Optimieren ({date})", $"Optimize ({date})")
                : L.T($"alles in Ordnung ({date})", $"all fine ({date})");
        }
        return L.T("erst analysieren", "analyse first");
    }

    /// <summary>Fragmentierung aus dieser Sitzung, sonst der letzte bekannte Stand; null = unbekannt oder nicht analysiert.</summary>
    private static double? Frag(DriveViewModel d) =>
        !d.Supported || d.FragUnknown ? null : d.Stats?.Fragmentation ?? d.Known?.Fragmentation;

    /// <summary>Wie <see cref="Frag"/>, aber der behebbare Anteil: danach richten sich Farbe und Automatik.</summary>
    private static double? FragForLimit(DriveViewModel d) =>
        !d.Supported || d.FragUnknown ? null : d.Stats?.ActionableFragmentation ?? d.Known?.ForLimit;

    /// <summary>Braucht die Festplatte Optimieren? null = nicht bewertbar (nicht analysiert, Wert unbekannt); SSDs nie.</summary>
    private static bool? NeedsOptimize(DriveViewModel d, AppSettings settings)
    {
        if (!d.Supported || d.IsSsd) return false;
        if (d.FragUnknown) return null;
        if (d.Stats is { } s) return AutoPlan.Choose(d.Info, s, settings, d.Effective(settings)) is JobKind.Optimize or JobKind.Defragment;
        if (d.Known is { } k) return k.ForLimit * 100 >= settings.AutoMinFragmentation;
        return null;
    }

    /// <summary>Berichte folgen Windows (hell oder dunkel). Im Berichtsfenster kommt „Warm“ dazu, auch für ältere Berichte; Zustandsfarben wie im Hellen.</summary>
    internal static string WarmStyle { get; } = $":root[data-theme=warm] {{ --bg:{Hex("Bg0", Look.Warm)}; --bg1:{Hex("Bg1", Look.Warm)}; --card:{Hex("Bg2", Look.Warm)}; --line:{Hex("Stroke", Look.Warm)}; --text:{Hex("Text1", Look.Warm)}; --muted:{Hex("Text2", Look.Warm)}; --faint:{Hex("Text3", Look.Warm)}; }}";

    private static string Hex(string key, Look look) => Design.Color(key, look) is var c && c.A == 255 ? $"#{c.R:X2}{c.G:X2}{c.B:X2}" : $"#{c.R:X2}{c.G:X2}{c.B:X2}{c.A:X2}";

    private static void Kpi(StringBuilder sb, string label, string value, string hint = "", string cls = "") =>
        sb.Append($"<div class=\"kpi\"><div class=\"l\">{E(label)}</div><div class=\"v {cls}{(value.Length > 14 ? " long" : "")}\">{E(value)}</div><div class=\"h\">{E(hint)}</div></div>");

    private static void Head(StringBuilder sb, ReportKind kind, string subject, string kindText, string title, string sub, string pill = "")
    {
        sb.Append($$"""
            <!DOCTYPE html>
            <html lang="{{(L.German ? "de" : "en")}}"><head><meta charset="utf-8">
            {{ReportFiles.MetaTags(kind, subject)}}
            <meta name="viewport" content="width=device-width, initial-scale=1">
            <title>Gimbo Defragger – {{E(kindText)}}: {{E(title)}}</title>
            <style>
            :root { color-scheme: light dark; --bg:{{Hex("Bg0", Look.Light)}}; --bg1:{{Hex("Bg1", Look.Light)}}; --card:{{Hex("Bg2", Look.Light)}}; --line:{{Hex("Stroke", Look.Light)}}; --text:{{Hex("Text1", Look.Light)}}; --muted:{{Hex("Text2", Look.Light)}}; --faint:{{Hex("Text3", Look.Light)}}; --ok:{{ThemeBrushes.OkHex.Light}}; --warn:{{ThemeBrushes.WarnHex.Light}}; --err:{{ThemeBrushes.ErrHex.Light}}; --info:{{ThemeBrushes.InfoHex.Light}}; --teal:{{ThemeBrushes.TealHex.Light}}; --purple:{{ThemeBrushes.PurpleHex.Light}}; --amber:{{ThemeBrushes.OrangeHex.Light}}; }
            @media (prefers-color-scheme: dark) { :root { --bg:{{Hex("Bg0", Look.Dark)}}; --bg1:{{Hex("Bg1", Look.Dark)}}; --card:{{Hex("Bg2", Look.Dark)}}; --line:{{Hex("Stroke", Look.Dark)}}; --text:{{Hex("Text1", Look.Dark)}}; --muted:{{Hex("Text2", Look.Dark)}}; --faint:{{Hex("Text3", Look.Dark)}}; --ok:{{ThemeBrushes.OkHex.Dark}}; --warn:{{ThemeBrushes.WarnHex.Dark}}; --err:{{ThemeBrushes.ErrHex.Dark}}; --info:{{ThemeBrushes.InfoHex.Dark}}; --teal:{{ThemeBrushes.TealHex.Dark}}; --purple:{{ThemeBrushes.PurpleHex.Dark}}; --amber:{{ThemeBrushes.OrangeHex.Dark}}; } }
            * { box-sizing: border-box; }
            body { font: 13.5px/1.5 "Segoe UI Variable Text", "Segoe UI", sans-serif; background: var(--bg); color: var(--text); margin: 0; padding: 32px 40px; }
            .wrap { max-width: 1180px; margin: 0 auto; }
            header { display: flex; align-items: center; gap: 16px; margin-bottom: 22px; } header > div { flex: 1; min-width: 0; }
            .caps, .kind, th, .kpi .l { font: 600 11.5px/1.4 Bahnschrift, "DIN Alternate", sans-serif; letter-spacing: .2px; text-transform: uppercase; color: var(--faint); }
            .kind.overall { color: var(--purple); } .kind.drive { color: var(--teal); } .kind.runs { color: var(--info); }
            h1 { font: 600 30px/1.25 "Segoe UI Variable Display", "Segoe UI", sans-serif; margin: 2px 0 3px; }
            h2 { font: 600 16px/1.3 "Segoe UI Variable Display", "Segoe UI", sans-serif; margin: 0 0 14px; }
            .sub { color: var(--muted); font-size: 12.5px; }
            .pill { display: inline-flex; align-items: center; gap: 7px; border: 1px solid var(--line); background: var(--card); border-radius: 9px; padding: 4px 11px; font-size: 12.5px; white-space: nowrap; }
            .pill::before, .kpi .l::before { content: ""; width: 7px; height: 7px; border-radius: 50%; background: var(--faint); }
            .pill.ok::before { background: var(--ok); } .pill.warn::before { background: var(--warn); } .pill.err::before { background: var(--err); }
            .card { background: var(--card); border: 1px solid var(--line); border-radius: 14px; padding: 20px; margin-bottom: 16px; }
            .grid { display: grid; grid-template-columns: repeat(auto-fit, minmax(max(210px, 22%), 1fr)); gap: 16px; margin-bottom: 16px; }
            .grid:has(> :nth-child(6):last-child) { grid-template-columns: repeat(auto-fit, minmax(max(210px, 30%), 1fr)); }
            .kpi { background: var(--card); border: 1px solid var(--line); border-radius: 14px; padding: 14px 18px; break-inside: avoid; }
            .kpi .l { display: flex; align-items: center; gap: 8px; }
            .kpi:nth-child(4n+1) .l::before { background: var(--teal); } .kpi:nth-child(4n+2) .l::before { background: var(--info); }
            .kpi:nth-child(4n+3) .l::before { background: var(--purple); } .kpi:nth-child(4n) .l::before { background: var(--amber); }
            .kpi .v { font: 600 26px/1.3 Bahnschrift, "DIN Alternate", sans-serif; margin-top: 4px; } .kpi .v.long { font-size: 18px; line-height: 1.9; }
            .kpi .h { color: var(--muted); font-size: 12px; min-height: 18px; }
            table { width: 100%; border-collapse: collapse; font-size: 13px; }
            th { text-align: left; padding: 0 10px 8px; }
            td { border-top: 1px solid var(--line); padding: 8px 10px; vertical-align: top; } td.r, th.r { text-align: right; white-space: nowrap; }
            td.r { padding-top: 10px; padding-bottom: 6px; font-family: Bahnschrift, "DIN Alternate", sans-serif; font-weight: 600; }
            tr { break-inside: avoid; }
            td.path { word-break: break-all; }
            .ok { color: var(--ok); } .warn { color: var(--warn); } .err { color: var(--err); } .info { color: var(--info); } td.ok, td.warn, td.err { font-weight: 600; }
            .pill.ok, .pill.warn, .pill.err { color: var(--text); }
            .legend { display: flex; flex-wrap: wrap; gap: 6px 16px; font-size: 12px; color: var(--muted); margin-top: 14px; }
            .legend span i { background: var(--hell); display: inline-block; width: 10px; height: 10px; border-radius: 3px; margin-right: 7px; vertical-align: -1px; }
            @media (prefers-color-scheme: dark) { .legend span i { background: var(--dunkel); } }
            :root[data-theme=warm] .legend span i { background: var(--warm); }
            .map { width: 100%; image-rendering: pixelated; border-radius: 6px; display: block; }
            .map.warm, :root[data-theme=warm] picture { display: none; } :root[data-theme=warm] .map.warm { display: block; }
            .maps { display: grid; grid-template-columns: repeat(auto-fill, minmax(420px, 1fr)); gap: 16px; }
            figure { margin: 0; } figcaption { font-size: 12px; color: var(--muted); margin-top: 6px; }
            footer { display: flex; align-items: center; gap: 9px; color: var(--faint); font-size: 12px; margin-top: 22px; } footer img { width: 20px; height: 20px; }
            @media print { body { padding: 0; background: #fff; } .card, .kpi { border-color: #ccc; } }
            </style></head><body><div class="wrap">
            <header><div>
            <div class="kind {{kind.ToString().ToLowerInvariant()}}">{{E(kindText)}}</div>
            <h1>{{E(title)}}</h1>
            <div class="sub">{{E(sub)}} · {{E(L.T("erstellt", "created"))}} {{Time(DateTime.Now)}}</div>
            </div>{{pill}}</header>
            """);
    }

    private static void Foot(StringBuilder sb, string? extra) =>
        sb.Append($"<footer><img src=\"data:image/png;base64,{IconBase64()}\" alt=\"\">Gimbo Defragger {E(MainViewModel.AppVersion)}{(string.IsNullOrEmpty(extra) ? "" : " · " + E(extra))}</footer></div></body></html>");

    private static void Legend(StringBuilder sb, ClusterMap map, bool all = false)
    {
        sb.Append("<div class=\"legend\">");
        var totals = map.Totals();
        foreach (var k in Palette.Legend)
        {
            if (!all && totals[(int)k] == 0) continue;
            Color c = Palette.Of(k, Look.Light), warm = Palette.Of(k, Look.Warm), dark = Palette.Of(k, Look.Dark);
            string share = all ? "" : " " + Fmt.Percent((double)totals[(int)k] / Math.Max(1, map.TotalClusters));
            sb.Append($"<span><i style=\"--hell:#{c.R:X2}{c.G:X2}{c.B:X2};--warm:#{warm.R:X2}{warm.G:X2}{warm.B:X2};--dunkel:#{dark.R:X2}{dark.G:X2}{dark.B:X2}\"></i>{E(ClusterKinds.Name(k))}{E(share)}</span>");
        }
        sb.Append("</div>");
    }

    private static void HealthCard(StringBuilder sb, DriveHealth? h)
    {
        if (h == null) return;
        sb.Append($"<div class=\"card\"><h2>{E(L.T("Gesundheit (SMART)", "Health (SMART)"))}: <span class=\"{HealthClass(h.State)}\">{E(h.Summary)}</span></h2>");
        foreach (var n in h.Notes) sb.Append($"<p class=\"warn\">{E(n)}</p>");
        if (h.NvmeValues.Count > 0)
        {
            sb.Append($"<table><tr><th>{E(L.T("Wert", "Value"))}</th><th class=\"r\"></th><th></th></tr>");
            foreach (var v in h.NvmeValues)
                sb.Append($"<tr><td>{E(v.Name)}<div class=\"sub\">{E(v.Explain)}</div></td><td class=\"r\"><b>{E(v.Value)}</b></td><td class=\"{Cls(v.Status)}\">{E(SmartConverters.Describe(v.Status))}</td></tr>");
            sb.Append("</table>");
        }
        else if (h.Attributes.Count > 0)
        {
            sb.Append($"<table><tr><th>ID</th><th>{E(L.T("Attribut", "Attribute"))}</th><th class=\"r\">{E(L.T("Wert", "Value"))}</th><th class=\"r\">{E(L.T("Tiefst", "Worst"))}</th><th class=\"r\">{E(L.T("Grenze", "Thresh."))}</th><th class=\"r\">{E(L.T("Rohwert", "Raw"))}</th><th></th></tr>");
            foreach (var a in h.Attributes)
                sb.Append($"<tr><td>{a.Id}</td><td>{E(a.Name)}</td><td class=\"r\">{a.Current}</td><td class=\"r\">{a.Worst}</td><td class=\"r\">{a.Threshold}</td><td class=\"r\"><b>{E(a.RawText)}</b></td><td class=\"{Cls(a.Status)}\">{E(SmartConverters.Describe(a.Status))}</td></tr>");
            sb.Append("</table>");
        }
        sb.Append("</div>");
    }

    private static void RunsTable(StringBuilder sb, string title, IEnumerable<HistoryEntry> entries, bool withDrive)
    {
        var list = entries.ToList();
        if (list.Count == 0) return;
        sb.Append($"<div class=\"card\"><h2>{E(title)}</h2><table><tr><th>{E(L.T("Zeit", "Time"))}</th>{(withDrive ? $"<th>{E(L.T("Laufwerk", "Drive"))}</th>" : "")}<th>{E(L.T("Aktion", "Action"))}</th><th>{E(L.T("Ergebnis", "Result"))}</th><th>{E(L.T("Details", "Details"))}</th></tr>");
        foreach (var e in list)
        {
            var row = new HistoryRow(e);
            string cls = e.Failed ? "err" : e.Cancelled ? "warn" : "ok";
            sb.Append($"<tr><td style=\"white-space:nowrap\">{E(Time(e.Time))}</td>{(withDrive ? $"<td style=\"white-space:nowrap\">{E(row.Drive)}</td>" : "")}<td>{E(row.Job)}</td><td class=\"{cls}\">{E(row.Outcome)}</td><td>{E(row.Detail)}</td></tr>");
        }
        sb.Append("</table></div>");
    }

    private static string Cls(SmartStatus s) => s switch { SmartStatus.Bad => "err", SmartStatus.Warn => "warn", SmartStatus.Info => "info", _ => "ok" };

    private static string IconBase64()
    {
        try
        {
            var info = Application.GetResourceStream(new Uri("pack://application:,,,/GimboDefragger;component/Assets/tray-64.png"));
            using var ms = new MemoryStream();
            info!.Stream.CopyTo(ms);
            return Convert.ToBase64String(ms.ToArray());
        }
        catch
        {
            return "";
        }
    }

    /// <summary>Karte in allen Designs: freie Kästchen wären sonst im hellen Bericht fast schwarz.</summary>
    private static string MapTag(ClusterMap map, int cols, int maxRows, int cell) =>
        $"<picture><source media=\"(prefers-color-scheme: dark)\" srcset=\"data:image/png;base64,{MapBase64(map, cols, maxRows, cell, Look.Dark)}\">" +
        $"<img class=\"map\" src=\"data:image/png;base64,{MapBase64(map, cols, maxRows, cell, Look.Light)}\" alt=\"\"></picture>" +
        $"<img class=\"map warm\" src=\"data:image/png;base64,{MapBase64(map, cols, maxRows, cell, Look.Warm)}\" alt=\"\">";

    /// <summary>Karte als flaches Bild in kräftigen Farben (lesbar auf hellem und dunklem Grund), höchstens <paramref name="cols"/> × <paramref name="maxRows"/> Kacheln; je Kachel die häufigste Art, Fragmentiertes gewinnt schon ab einem Viertel, damit es nicht verschwindet.</summary>
    private static string MapBase64(ClusterMap map, int cols, int maxRows, int cell, Look look)
    {
        const int gap = 1;
        int cells = Math.Max(1, map.Cells);
        int tiles = Math.Min(cells, cols * maxRows);
        int rows = (tiles + cols - 1) / cols;
        int w = cols * (cell + gap) - gap, hgt = rows * (cell + gap) - gap;
        var px = new int[w * hgt];
        var kinds = Enum.GetValues<ClusterKind>();
        var count = new int[kinds.Max(k => (int)k) + 1];
        lock (map.Sync)
        {
            for (int idx = 0; idx < tiles; idx++)
            {
                int from = (int)((long)idx * cells / tiles), to = Math.Max(from + 1, (int)((long)(idx + 1) * cells / tiles));
                Array.Clear(count);
                for (int c = from; c < to && c < map.Cells; c++) count[(int)map.Dominant(c, out _)]++;
                int n = to - from, best = 0;
                for (int k = 1; k < count.Length; k++) if (count[k] > count[best]) best = k;
                if (count[(int)ClusterKind.Fragmented] * 4 >= n && count[(int)ClusterKind.Fragmented] > 0) best = (int)ClusterKind.Fragmented;
                var col = Palette.Of((ClusterKind)best, look);
                int argb = unchecked((int)(0xFF000000 | (uint)(col.R << 16 | col.G << 8 | col.B)));
                int x0 = idx % cols * (cell + gap), y0 = idx / cols * (cell + gap);
                for (int y = 0; y < cell; y++)
                    for (int x = 0; x < cell; x++)
                        px[(y0 + y) * w + x0 + x] = argb;
            }
        }
        var bmp = new WriteableBitmap(w, hgt, 96, 96, PixelFormats.Bgra32, null);
        bmp.WritePixels(new Int32Rect(0, 0, w, hgt), px, w * 4, 0);
        var enc = new PngBitmapEncoder();
        enc.Frames.Add(BitmapFrame.Create(bmp));
        using var ms = new MemoryStream();
        enc.Save(ms);
        return Convert.ToBase64String(ms.ToArray());
    }
}
