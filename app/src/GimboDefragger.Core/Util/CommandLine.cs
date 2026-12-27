using GimboDefragger.Core.Engine;

namespace GimboDefragger.Core.Util;

public enum CliAction
{
    None,
    Help,
    Analyze,
    Run,
    /// <summary>Wie der Zeitplan: HDD optimieren, SSD TRIM.</summary>
    Maintain,
}

/// <summary>Von der Befehlszeile oder aus dem Explorer-Kontextmenü.</summary>
public sealed record CliCommand
{
    public CliAction Action { get; init; }
    public JobKind Job { get; init; }
    /// <summary>"D:"; leer mit <see cref="AllDrives"/> = alle.</summary>
    public List<string> Drives { get; init; } = new();
    public bool AllDrives { get; init; }
    /// <summary>Nur für <see cref="JobKind.Files"/>.</summary>
    public List<string> Paths { get; init; } = new();
    /// <summary>Nur, wenn dieser Start das Programm geöffnet hat.</summary>
    public bool Exit { get; init; }
    public string? Error { get; init; }
}

/// <summary>Z. B. <c>gimbo-defragger --optimize D: E: --exit</c> oder <c>--files "D:\Spiele\x.bin"</c>.</summary>
public static class CommandLine
{
    private static readonly Dictionary<string, (CliAction Action, JobKind Job)> Verbs = new(StringComparer.OrdinalIgnoreCase)
    {
        ["--optimize"] = (CliAction.Run, JobKind.Optimize),
        ["--optimieren"] = (CliAction.Run, JobKind.Optimize),
        ["--defrag"] = (CliAction.Run, JobKind.Defragment),
        ["--defragment"] = (CliAction.Run, JobKind.Defragment),
        ["--trim"] = (CliAction.Run, JobKind.Retrim),
        ["--consolidate"] = (CliAction.Run, JobKind.Consolidate),
        ["--boot"] = (CliAction.Run, JobKind.BootOptimize),
        ["--mft"] = (CliAction.Run, JobKind.MftOptimize),
        ["--check"] = (CliAction.Run, JobKind.Check),
        ["--pruefen"] = (CliAction.Run, JobKind.Check),
        ["--files"] = (CliAction.Run, JobKind.Files),
        ["--dateien"] = (CliAction.Run, JobKind.Files),
        ["--analyze"] = (CliAction.Analyze, JobKind.Analyze),
        ["--analyse"] = (CliAction.Analyze, JobKind.Analyze),
        ["--maintain"] = (CliAction.Maintain, JobKind.Optimize),
        ["--pflegen"] = (CliAction.Maintain, JobKind.Optimize),
    };

    /// <summary>Programmschalter, die kein Auftrag sind, mit Anzahl folgender Werte.</summary>
    private static readonly Dictionary<string, int> Internal = new(StringComparer.OrdinalIgnoreCase)
    {
        ["--demo"] = 0, ["--auto"] = 0, ["--tray"] = 0, ["--restart"] = 0, ["--resume"] = 0, ["--real"] = 0, ["--map-styles"] = 0,
        ["--ohne-analyse"] = 0, ["--screenshots"] = 1, ["--lang"] = 1,
    };

    public static bool IsHelp(string a) => a is "-h" or "-?" or "/?" or "/h" || a.Equals("--help", StringComparison.OrdinalIgnoreCase) || a.Equals("--hilfe", StringComparison.OrdinalIgnoreCase);

    /// <summary>"D", "d:", "D:\" → "D:"; sonst null.</summary>
    public static string? DriveOf(string s)
    {
        s = s.Trim().Trim('"');
        if (s.Length is >= 1 and <= 3 && char.IsAsciiLetter(s[0]) && (s.Length == 1 || s[1] == ':') && (s.Length < 3 || s[2] == '\\'))
            return char.ToUpperInvariant(s[0]) + ":";
        return null;
    }

    /// <summary>Vom Starter (app\starter): der Ordner, aus dem Gimbo aufgerufen wurde; Gimbo selbst läuft im Programmordner.</summary>
    public const string CallerDirVariable = "GIMBO_CWD";

    private static string? _callerDir;

    /// <summary>Einmal beim Start: Ordner des Aufrufers übernehmen und aus der Umgebung nehmen (sonst erbten ihn Programme, die Gimbo startet).</summary>
    public static void TakeCallerDir()
    {
        var d = Environment.GetEnvironmentVariable(CallerDirVariable);
        Environment.SetEnvironmentVariable(CallerDirVariable, null);
        _callerDir = d is { Length: > 0 } && Path.IsPathFullyQualified(d) ? d : null;
    }

    /// <summary>Action None, wenn die Argumente nur Programmschalter enthalten.</summary>
    public static CliCommand Parse(IReadOnlyList<string> args) => Parse(args, _callerDir);

    internal static CliCommand Parse(IReadOnlyList<string> args, string? callerDir)
    {
        CliAction action = CliAction.None;
        JobKind job = JobKind.Analyze;
        var drives = new List<string>();
        var paths = new List<string>();
        bool all = false, exit = false;
        string? error = null;
        for (int i = 0; i < args.Count; i++)
        {
            string a = args[i];
            if (IsHelp(a)) return new CliCommand { Action = CliAction.Help };
            if (Internal.TryGetValue(a, out int skip)) { i += skip; continue; }
            if (a.Equals("--exit", StringComparison.OrdinalIgnoreCase) || a.Equals("--beenden", StringComparison.OrdinalIgnoreCase)) { exit = true; continue; }
            if (a.Equals("--all", StringComparison.OrdinalIgnoreCase) || a.Equals("--alle", StringComparison.OrdinalIgnoreCase)) { all = true; continue; }
            if (Verbs.TryGetValue(a, out var v))
            {
                if (action != CliAction.None) error ??= L.T("Bitte nur einen Auftrag auf einmal angeben.", "Please give only one task at a time.");
                (action, job) = v;
                continue;
            }
            if (a.StartsWith("--", StringComparison.Ordinal))
            {
                error ??= L.T($"Unbekannter Schalter: {a}", $"Unknown switch: {a}");
                continue;
            }
            if (action == CliAction.Run && job == JobKind.Files)
            {
                var p = a.Trim().Trim('"');
                if (p.Length == 0) continue;
                // relative Pfade hier auflösen: ein schon laufendes Gimbo hat einen anderen aktuellen Ordner
                try
                {
                    // reines „D:“ meint das ganze Laufwerk, nicht den aktuellen Ordner darauf (so löst Windows „D:“ auf)
                    paths.Add(DriveOf(p) is { } dr && p.TrimEnd('\\', '/').Length == 2 ? dr + "\\"
                        : callerDir != null ? Path.GetFullPath(p, callerDir) : Path.GetFullPath(p));
                }
                catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException or System.Security.SecurityException)
                {
                    error ??= L.T($"Ungültiger Pfad: {a}", $"Invalid path: {a}");
                }
                continue;
            }
            if (DriveOf(a) is { } d)
            {
                if (!drives.Contains(d)) drives.Add(d);
                continue;
            }
            error ??= L.T($"Unbekannte Angabe: {a}", $"Unknown argument: {a}");
        }
        if (action == CliAction.None)
            return new CliCommand { Error = error != null && (drives.Count > 0 || exit || all || error.Contains("--")) ? error : null };
        if (error == null && action == CliAction.Run && job == JobKind.Files && paths.Count == 0)
            error = L.T("--files braucht mindestens eine Datei oder einen Ordner.", "--files needs at least one file or folder.");
        if (error == null && action is CliAction.Run or CliAction.Analyze && job is not (JobKind.Files or JobKind.BootOptimize) && drives.Count == 0 && !all)
            error = L.T("Bitte ein Laufwerk angeben (z. B. D:) oder --all.", "Please name a drive (e.g. D:) or --all.");
        if (job == JobKind.Files)
            foreach (var p in paths)
                if (DriveOf(p.Length >= 2 ? p[..2] : p) is { } pd && !drives.Contains(pd)) drives.Add(pd);
        return new CliCommand { Action = action, Job = job, Drives = drives, Paths = paths, AllDrives = all, Exit = exit, Error = error };
    }

    /// <summary>
    /// Aus dem geprüften Auftrag neu gebildet, nie interne Schalter (--deinstallieren, --screenshots …) aus den rohen Angaben;
    /// Pfade absolut, der Empfänger hat einen anderen aktuellen Ordner.
    /// </summary>
    public static string[] ForwardArgs(CliCommand cmd)
    {
        // erster Eintrag je Auftrag ist der englische Name
        var list = new List<string> { Verbs.First(kv => kv.Value == (cmd.Action, cmd.Job)).Key };
        // bei --files die Laufwerke davor (dahinter wären sie Pfade „D:\“); sie enthalten auch die der Pfade, das schadet nicht
        if (cmd.Job == JobKind.Files) { list.InsertRange(0, cmd.Drives); list.AddRange(cmd.Paths); }
        else list.AddRange(cmd.Drives);
        if (cmd.AllDrives) list.Add("--all");
        if (cmd.Exit) list.Add("--exit");
        return list.ToArray();
    }

    public static string Help => L.T(
        """
        Gimbo Defragger – Befehlszeile

          gimbo-defragger --optimize D: [E: …]   Optimieren (HDD: zusammenfügen, ordnen, Lücken schließen)
          gimbo-defragger --defrag D:            Nur zersplitterte Dateien zusammenfügen
          gimbo-defragger --trim C:              SSD: TRIM ausführen
          gimbo-defragger --consolidate D:       Nur Lücken schließen
          gimbo-defragger --boot                 Boot-Optimierung (Windows-Laufwerk)
          gimbo-defragger --mft D:               MFT zusammenfügen
          gimbo-defragger --check D:             Dateisystem prüfen (chkdsk /scan)
          gimbo-defragger --analyze D:           Nur analysieren
          gimbo-defragger --maintain [D: …]      Pflegen, was nötig ist (wie der Zeitplan)
          gimbo-defragger --files "Pfad" …       Bestimmte Dateien oder Ordner zusammenfügen

          --all     alle unterstützten Laufwerke     --exit    danach beenden
          Läuft Gimbo schon, übernimmt das offene Fenster den Auftrag.
          Exit-Code mit --exit: 0 erledigt, 1 nicht (ganz) möglich, 2 Befehl nicht verstanden
        """,
        """
        Gimbo Defragger – command line

          gimbo-defragger --optimize D: [E: …]   Optimize (HDD: join, order, close gaps)
          gimbo-defragger --defrag D:            Only join split files
          gimbo-defragger --trim C:              SSD: run TRIM
          gimbo-defragger --consolidate D:       Only close gaps
          gimbo-defragger --boot                 Boot optimization (Windows drive)
          gimbo-defragger --mft D:               Join the MFT
          gimbo-defragger --check D:             Check the file system (chkdsk /scan)
          gimbo-defragger --analyze D:           Analyse only
          gimbo-defragger --maintain [D: …]      Maintain what is needed (like the schedule)
          gimbo-defragger --files "path" …       Join specific files or folders

          --all     all supported drives             --exit    close afterwards
          If Gimbo is already running, the open window takes over the task.
          Exit code with --exit: 0 done, 1 not (fully) possible, 2 command not understood
        """);
}
