using System.Net;
using System.Text;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using GimboDefragger.App.Controls;
using GimboDefragger.App.ViewModels;
using GimboDefragger.Core.Automation;
using GimboDefragger.Core.Model;
using GimboDefragger.Core.Util;

namespace GimboDefragger.App;

/// <summary>Bericht zu einem Laufwerk als eigenständige HTML-Datei (Karte als Bild eingebettet), zum Ansehen, Drucken oder Weitergeben.</summary>
public static class ReportWriter
{
    public static string Folder => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Gimbo Defragger", L.T("Berichte", "Reports"));

    public static string Write(DriveViewModel d, IReadOnlyList<HistoryEntry> history, string? folder = null)
    {
        folder ??= Folder;
        Directory.CreateDirectory(folder);
        string file = Path.Combine(folder, $"{L.T("Bericht", "Report")} {d.Letter.TrimEnd(':')} {DateTime.Now:yyyy-MM-dd HHmm}.html");
        File.WriteAllText(file, Html(d, history), new UTF8Encoding(false));
        return file;
    }

    private static string E(string? s) => WebUtility.HtmlEncode(s ?? "");

    public static string Html(DriveViewModel d, IReadOnlyList<HistoryEntry> history)
    {
        var i = d.Info;
        var model = d.Model;
        var s = d.Stats;
        var h = d.Health;
        var sb = new StringBuilder();
        string icon = IconBase64();
        sb.Append($$"""
            <!DOCTYPE html>
            <html lang="{{(L.German ? "de" : "en")}}"><head><meta charset="utf-8">
            <title>{{E(L.T("Gimbo Defragger – Bericht", "Gimbo Defragger – report"))}} {{E(d.Name)}}</title>
            <style>
            :root { color-scheme: light dark; --bg:#f3f3f3; --card:#fff; --text:#1b1b1b; --muted:#5f6368; --line:#e3e3e3; --ok:#116329; --warn:#7d4e00; --err:#b42318; }
            @media (prefers-color-scheme: dark) { :root { --bg:#202020; --card:#2b2b2b; --text:#f3f3f3; --muted:#b4b4b4; --line:#3a3a3a; --ok:#56d364; --warn:#e3b341; --err:#ff7b72; } }
            body { font-family: "Segoe UI Variable", "Segoe UI", sans-serif; background: var(--bg); color: var(--text); margin: 0; padding: 32px; }
            .wrap { max-width: 1060px; margin: 0 auto; }
            header { display: flex; align-items: center; gap: 16px; margin-bottom: 20px; }
            header img { width: 56px; height: 56px; }
            h1 { font-size: 26px; margin: 0; font-weight: 600; } h2 { font-size: 16px; margin: 0 0 12px; font-weight: 600; }
            .sub { color: var(--muted); font-size: 13px; }
            .card { background: var(--card); border: 1px solid var(--line); border-radius: 8px; padding: 16px 18px; margin-bottom: 14px; }
            .grid { display: grid; grid-template-columns: repeat(auto-fill, minmax(170px, 1fr)); gap: 10px; }
            .kpi { border: 1px solid var(--line); border-radius: 6px; padding: 8px 10px; }
            .kpi .l { color: var(--muted); font-size: 12px; } .kpi .v { font-size: 18px; font-weight: 600; } .kpi .h { color: var(--muted); font-size: 11px; }
            table { width: 100%; border-collapse: collapse; font-size: 13px; }
            th { text-align: left; color: var(--muted); font-weight: 600; border-bottom: 1px solid var(--line); padding: 6px 8px; }
            td { border-bottom: 1px solid var(--line); padding: 6px 8px; vertical-align: top; } td.r, th.r { text-align: right; }
            .ok { color: var(--ok); font-weight: 600; } .warn { color: var(--warn); font-weight: 600; } .err { color: var(--err); font-weight: 600; }
            .legend { display: flex; flex-wrap: wrap; gap: 6px 16px; font-size: 12px; margin-top: 10px; }
            .legend span i { display: inline-block; width: 11px; height: 11px; border-radius: 2px; margin-right: 6px; vertical-align: -1px; }
            .map { width: 100%; image-rendering: pixelated; border-radius: 6px; }
            footer { color: var(--muted); font-size: 12px; margin-top: 18px; }
            </style></head><body><div class="wrap">
            <header><img src="data:image/png;base64,{{icon}}" alt=""><div>
            <h1>{{E(d.Name)}}</h1>
            <div class="sub">{{E(d.LongDetail)}} · {{E(Fmt.Bytes(i.TotalBytes))}} · {{E(L.T("Bericht vom", "Report of"))}} {{DateTime.Now.ToString(L.German ? "dd.MM.yyyy HH:mm" : "yyyy-MM-dd HH:mm", L.Culture)}}</div>
            </div></header>
            """);

        // Zustand
        sb.Append($"<div class=\"card\"><h2>{E(L.T("Zustand", "Status"))}</h2><div class=\"grid\">");
        void Kpi(string label, string value, string hint = "") =>
            sb.Append($"<div class=\"kpi\"><div class=\"l\">{E(label)}</div><div class=\"v\">{E(value)}</div><div class=\"h\">{E(hint)}</div></div>");
        if (s != null)
        {
            Kpi(L.T("Fragmentierung", "Fragmentation"), Fmt.Percent(s.Fragmentation));
            if (!d.Blocked)
            {
                Kpi(L.T("Dateien", "Files"), Fmt.Number(s.Files), L.T($"{Fmt.Number(s.Folders)} Ordner", $"{Fmt.Number(s.Folders)} folders"));
                Kpi(L.T("Fragmentiert", "Fragmented"), Fmt.Number(s.FragmentedFiles), Fmt.Bytes(s.Bytes(s.FragmentedClusters)));
                Kpi(L.T("Überzählige Teile", "Extra pieces"), Fmt.Number(s.ExcessFragments));
                Kpi(L.T("Freie Lücken", "Free gaps"), Fmt.Number(s.FreeGaps), L.T($"größte {Fmt.Bytes(s.Bytes(s.LargestGap))}", $"largest {Fmt.Bytes(s.Bytes(s.LargestGap))}"));
                Kpi("MFT", Fmt.Bytes(s.Bytes(s.MftClusters)));
            }
        }
        Kpi(L.T("Frei", "Free"), Fmt.Bytes(i.FreeBytes), Fmt.Percent((double)i.FreeBytes / Math.Max(1, i.TotalBytes), 0));
        sb.Append("</div>");
        if (d.Blocked) sb.Append($"<p class=\"sub\">{E(d.BlockedText)}</p>");
        sb.Append("</div>");

        // Karte
        if (model?.Map is { } map)
        {
            sb.Append($"<div class=\"card\"><h2>{E(L.T("Karte", "Map"))}</h2><img class=\"map\" src=\"data:image/png;base64,{MapBase64(map)}\" alt=\"\"><div class=\"legend\">");
            var totals = map.Totals();
            foreach (var k in Palette.Legend)
            {
                if (totals[(int)k] == 0) continue;
                var c = Palette.Of(k, false);
                sb.Append($"<span><i style=\"background:#{c.R:X2}{c.G:X2}{c.B:X2}\"></i>{E(ClusterKinds.Name(k))} {E(Fmt.Percent((double)totals[(int)k] / Math.Max(1, map.TotalClusters)))}</span>");
            }
            sb.Append("</div></div>");
        }

        // Gesundheit
        if (h != null)
        {
            string cls = h.State switch { Core.Health.HealthState.Good => "ok", Core.Health.HealthState.Warning => "warn", Core.Health.HealthState.Bad => "err", _ => "" };
            sb.Append($"<div class=\"card\"><h2>{E(L.T("Gesundheit (SMART)", "Health (SMART)"))}: <span class=\"{cls}\">{E(h.Summary)}</span></h2>");
            foreach (var n in h.Notes) sb.Append($"<p class=\"warn\">{E(n)}</p>");
            if (h.NvmeValues.Count > 0)
            {
                sb.Append($"<table><tr><th>{E(L.T("Wert", "Value"))}</th><th class=\"r\"></th><th></th></tr>");
                foreach (var v in h.NvmeValues)
                    sb.Append($"<tr><td>{E(v.Name)}<div class=\"sub\">{E(v.Explain)}</div></td><td class=\"r\"><b>{E(v.Value)}</b></td><td class=\"{Cls(v.Status)}\">{E(StatusText(v.Status))}</td></tr>");
                sb.Append("</table>");
            }
            else if (h.Attributes.Count > 0)
            {
                sb.Append($"<table><tr><th>ID</th><th>{E(L.T("Attribut", "Attribute"))}</th><th class=\"r\">{E(L.T("Wert", "Value"))}</th><th class=\"r\">{E(L.T("Tiefst", "Worst"))}</th><th class=\"r\">{E(L.T("Grenze", "Thresh."))}</th><th class=\"r\">{E(L.T("Rohwert", "Raw"))}</th><th></th></tr>");
                foreach (var a in h.Attributes)
                    sb.Append($"<tr><td>{a.Id}</td><td>{E(a.Name)}</td><td class=\"r\">{a.Current}</td><td class=\"r\">{a.Worst}</td><td class=\"r\">{a.Threshold}</td><td class=\"r\"><b>{E(a.RawText)}</b></td><td class=\"{Cls(a.Status)}\">{E(StatusText(a.Status))}</td></tr>");
                sb.Append("</table>");
            }
            sb.Append("</div>");
        }

        // Am stärksten zersplittert
        if (model != null)
        {
            var top = model.MostFragmented(30);
            if (top.Count > 0)
            {
                sb.Append($"<div class=\"card\"><h2>{E(L.T("Am stärksten zersplittert", "Most fragmented"))}</h2><table><tr><th>{E(L.T("Datei", "File"))}</th><th class=\"r\">{E(L.T("Teile", "Pieces"))}</th><th class=\"r\">{E(L.T("Größe", "Size"))}</th></tr>");
                foreach (var f in top)
                    sb.Append($"<tr><td>{E(model.PathOf(f))}</td><td class=\"r\">{f.Fragments}</td><td class=\"r\">{E(Fmt.Bytes(f.Size > 0 ? f.Size : f.Clusters * i.ClusterSize))}</td></tr>");
                sb.Append("</table></div>");
            }
        }

        // Verlauf
        if (history.Count > 0)
        {
            sb.Append($"<div class=\"card\"><h2>{E(L.T("Verlauf", "History"))}</h2><table><tr><th>{E(L.T("Zeit", "Time"))}</th><th>{E(L.T("Aktion", "Action"))}</th><th>{E(L.T("Ergebnis", "Result"))}</th><th>{E(L.T("Details", "Details"))}</th></tr>");
            foreach (var e in history.Take(50))
            {
                var row = new HistoryRow(e);
                sb.Append($"<tr><td>{E(row.Time)}</td><td>{E(row.Job)}</td><td>{E(row.Outcome)}</td><td>{E(row.Detail)}</td></tr>");
            }
            sb.Append("</table></div>");
        }

        sb.Append($"<footer>Gimbo Defragger {E(MainViewModel.AppVersion)} · {E(model?.ScanMethod ?? "")}</footer></div></body></html>");
        return sb.ToString();
    }

    private static string Cls(Core.Health.SmartStatus s) => s switch { Core.Health.SmartStatus.Bad => "err", Core.Health.SmartStatus.Warn => "warn", _ => "ok" };

    private static string StatusText(Core.Health.SmartStatus s) => s switch
    {
        Core.Health.SmartStatus.Bad => L.T("kritisch", "critical"),
        Core.Health.SmartStatus.Warn => L.T("auffällig", "attention"),
        Core.Health.SmartStatus.Info => L.T("Hinweis", "note"),
        _ => "OK",
    };

    private static string IconBase64()
    {
        try
        {
            var info = Application.GetResourceStream(new Uri("pack://application:,,,/GimboDefragger;component/Assets/icon-256.png"));
            using var ms = new MemoryStream();
            info!.Stream.CopyTo(ms);
            return Convert.ToBase64String(ms.ToArray());
        }
        catch
        {
            return "";
        }
    }

    /// <summary>Die Karte als flaches Bild (dunkle Farben, gut lesbar auf hellem wie dunklem Grund).</summary>
    private static string MapBase64(ClusterMap map)
    {
        int cols = 100, cell = 9, gap = 1;
        int rows = (map.Cells + cols - 1) / cols;
        int w = cols * (cell + gap), hgt = rows * (cell + gap);
        var bmp = new WriteableBitmap(w, hgt, 96, 96, PixelFormats.Bgra32, null);
        var px = new int[w * hgt];
        for (int c = 0; c < map.Cells; c++)
        {
            ClusterKind kind;
            double fill;
            lock (map.Sync) kind = map.Dominant(c, out fill);
            var col = Palette.Of(kind, false);
            int argb = unchecked((int)(0xFF000000 | (uint)(col.R << 16 | col.G << 8 | col.B)));
            int x0 = c % cols * (cell + gap), y0 = c / cols * (cell + gap);
            for (int y = 0; y < cell; y++)
                for (int x = 0; x < cell; x++)
                    px[(y0 + y) * w + x0 + x] = argb;
        }
        bmp.WritePixels(new Int32Rect(0, 0, w, hgt), px, w * 4, 0);
        var enc = new PngBitmapEncoder();
        enc.Frames.Add(BitmapFrame.Create(bmp));
        using var ms = new MemoryStream();
        enc.Save(ms);
        return Convert.ToBase64String(ms.ToArray());
    }
}
