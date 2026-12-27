using System.Diagnostics;
using System.Runtime.ExceptionServices;
using GimboDefragger.Core.Model;
using GimboDefragger.Core.Settings;
using GimboDefragger.Core.Util;
using GimboDefragger.Core.Volumes;

namespace GimboDefragger.Core.Engine;

/// <summary>Jeder Schritt prüft vorher die Wirklichkeit (Lage der Datei, Ziel frei) und plant um, wenn sich von außen etwas ändert.</summary>
public sealed class DefragEngine
{
    /// <summary>Größe eines Verschiebeschritts in Clustern (0 = aus <see cref="ChunkBytes"/>); dazwischen lässt sich pausieren und abbrechen.</summary>
    public int ChunkClusters { get; set; }

    /// <summary>Größe eines Verschiebeschritts in Bytes: groß genug für wenige Metadaten-Schreibvorgänge, klein genug für schnelles Pausieren.</summary>
    public long ChunkBytes { get; set; } = 64L * 1024 * 1024;

    private long Chunk => ChunkClusters > 0 ? ChunkClusters : Math.Clamp(ChunkBytes / Math.Max(512, _m.Info.ClusterSize), 16, 1 << 20);

    /// <summary>Wartezeit, wenn NTFS frisch freigegebene Cluster noch nicht hergibt.</summary>
    public TimeSpan BusyWait { get; set; } = TimeSpan.FromMilliseconds(500);

    /// <summary>Wie oft während des Laufs nachgesehen wird, ob Windows inzwischen Fehler im Dateisystem bemerkt hat.</summary>
    public TimeSpan DirtyEvery { get; set; } = TimeSpan.FromSeconds(30);
    private long _dirtyNext;

    /// <summary>Wiederholungen bei frisch freigegebenen Clustern (12 × 500 ms, wie bei der MFT).</summary>
    public int BusyRetries { get; set; } = 12;

    private readonly IVolume _vol;
    private readonly VolumeModel _m;
    private readonly AppSettings _s;
    private readonly ManualResetEventSlim _running = new(true);
    private readonly object _statusLock = new();
    private EngineStatus _status = new();
    private readonly Stopwatch _clock = new();
    private CancellationToken _ct;
    private bool _dry;
    private long _filesMoved, _filesSkipped, _bytesMoved;
    private readonly List<string> _notes = new();

    // Jede Datei zählt je Lauf nur einmal als verschoben bzw. übersprungen, auch wenn mehrere Schritte sie anfassen
    private readonly HashSet<FileItem> _movedThisRun = new(ReferenceEqualityComparer.Instance);
    private readonly HashSet<FileItem> _skippedThisRun = new(ReferenceEqualityComparer.Instance);
    // in wenige große Stücke gelegt: die Nacharbeit versucht sie nur noch am Stück, zerlegt sie nicht erneut
    private readonly HashSet<FileItem> _inPieces = new(ReferenceEqualityComparer.Instance);
    /// <summary>Ein großes Stück mit kleinem Rest woanders: bleibt so (ganz neu schreiben lohnt nicht).</summary>
    private readonly HashSet<FileItem> _bigLeft = new(ReferenceEqualityComparer.Instance);
    /// <summary>Ohne passende Lücke geblieben (je Lauf, ein späterer Schritt kann sie noch zusammenfügen).</summary>
    private readonly HashSet<FileItem> _noSpace = new(ReferenceEqualityComparer.Instance);

    // Vom Lauf (nicht der Analyse) als gesperrt/verschoben markiert; das Modell lebt über Läufe, der nächste versucht gesperrte erneut
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<VolumeModel, HashSet<FileItem>> MarkedByRun = new();

    // Fortschritt innerhalb der gerade verschobenen Datei (nicht beim Lücken schließen, das zählt nach Lage)
    private bool _partProgress = true;

    public DefragEngine(IVolume volume, VolumeModel model, AppSettings settings)
    {
        _vol = volume;
        _m = model;
        _s = settings;
    }

    /// <summary>Für Tests: nach jedem Verschiebeversuch.</summary>
    internal Action<FileItem>? AfterEachMove { get; set; }

    public EngineStatus Status
    {
        get { lock (_statusLock) return _status with { Elapsed = _clock.Elapsed, Paused = !_running.IsSet }; }
    }

    public bool IsPaused => !_running.IsSet;

    private volatile bool _active;

    /// <summary>Anhalten am nächsten Prüfpunkt (spätestens nach einem Verschiebeschritt); die Laufzeit steht solange still.</summary>
    public void Pause()
    {
        _running.Reset();
        lock (_statusLock) _clock.Stop();
    }

    public void Resume()
    {
        _running.Set();
        lock (_statusLock) if (_active) _clock.Start();
    }

    private void SetStatus(Func<EngineStatus, EngineStatus> f)
    {
        lock (_statusLock) _status = f(_status);
    }

    /// <summary>Gehört nach vorn: schnelle Ordner, mit „Startdateien nach vorn“ auch Start-Dateien und Ordner.</summary>
    private bool IsHot(FileItem f) =>
        (f.Flags & FileFlags.Fast) != 0 || (_s.HddBootFilesFront && ((f.Flags & FileFlags.Boot) != 0 || f.IsDirectory));

    /// <summary>Hinweis, der vor dem Lauf feststeht (z. B. „schonend wegen Wiederherstellungspunkten“), landet im Ergebnis.</summary>
    public void Remark(string text) => _notes.Add(text);

    /// <summary>Für <see cref="JobKind.Files"/>: welche Dateien gemeint sind.</summary>
    public Func<FileItem, bool>? Only { get; set; }

    /// <summary>Niedrige E/A-Priorität (Hintergrundmodus des Threads): andere Programme merken kaum etwas.</summary>
    public bool LowIoPriority { get; set; }

    [System.Runtime.InteropServices.DllImport("kernel32.dll")]
    private static extern bool SetThreadPriority(IntPtr thread, int priority);

    [System.Runtime.InteropServices.DllImport("kernel32.dll")]
    private static extern IntPtr GetCurrentThread();

    public RunReport Run(JobKind job, CancellationToken ct)
    {
        bool background = LowIoPriority && SetThreadPriority(GetCurrentThread(), 0x00010000);
        try
        {
            return RunCore(job, ct);
        }
        finally
        {
            if (background) SetThreadPriority(GetCurrentThread(), 0x00020000);
        }
    }

    private RunReport RunCore(JobKind job, CancellationToken ct)
    {
        _ct = ct;
        _dry = _s.DryRun;
        // sonst scheiterte jede Datei einzeln (Minuten bei vielen Dateien) und hieße am Ende „übersprungen“ oder „gesperrt“
        if (_vol.Info.ReadOnly && !_dry)
            throw new IOException(L.T("Das Laufwerk ist schreibgeschützt, es lässt sich nichts verschieben.", "The drive is write-protected; nothing can be moved."));
        ThrowIfDirty(force: true);
        lock (_statusLock)
        {
            _active = true;
            _clock.Reset();
            if (_running.IsSet) _clock.Start(); // schon vor dem Start pausiert: Uhr erst beim Fortsetzen
        }
        lock (_m.Sync)
        {
            // Sperren und „verschoben“ aus früheren Läufen auf demselben Modell gelten nicht mehr (die Sperre aus der Analyse bleibt)
            if (MarkedByRun.TryGetValue(_m, out var earlier))
            {
                foreach (var f in earlier) _m.SetFlags(f, FileFlags.None, FileFlags.Locked | FileFlags.Moved);
                earlier.Clear();
            }
        }
        var before = _m.ComputeStats();
        bool ssd = _vol.Info.Media == MediaKind.Ssd;
        var phases = new List<(string Name, Action Work)>();
        double[]? weights = null;

        switch (job)
        {
            case JobKind.Defragment:
                // große, selten genutzte Dateien gehören ans Ende (wie beim Optimieren), nicht zusammengefügt nach vorn
                if (!ssd && _s.HddLargeToEnd) PlanBack();
                phases.Add((L.T("Defragmentieren", "Defragmenting"), () => Defragment(ssd ? Math.Max(2, _s.SsdMinFragments) : 2)));
                break;
            case JobKind.Optimize when ssd:
                // SSD (z. B. ohne TRIM im USB-Gehäuse): Umsortieren bringt dort nichts und kostet nur Schreiblast
                phases.Add((L.T("Defragmentieren", "Defragmenting"), () => Defragment(Math.Max(2, _s.SsdMinFragments))));
                Remark(L.T("SSD: nur stark zersplitterte Dateien zusammengefügt, nichts umsortiert", "SSD: only heavily split files joined, nothing rearranged"));
                break;
            case JobKind.Optimize:
            {
                // vorab festlegen, was nach hinten kommt: der erste Schritt fügt es nicht vorn zusammen (sonst zweimal geschrieben)
                if (_s.HddLargeToEnd) PlanBack();
                var cold = _coldSet;
                var est = new List<long>();
                phases.Add((L.T("Defragmentieren", "Defragmenting"), () => Defragment(2, cold == null ? null : f => !cold.Contains(f))));
                lock (_m.Sync) est.Add(_m.Files.Where(f => f.Fragments >= 2 && f.Movable && !_m.LeftAsIs(f) && (cold == null || !cold.Contains(f))).Sum(f => f.Clusters));
                // was hinten noch keinen Platz hat (dort liegen gewöhnliche Dateien), kommt erst nach „Lücken schließen“
                long coldEst = 0, coldNow = 0, firstLeft = long.MaxValue;
                if (_s.HddLargeToEnd)
                {
                    phases.Add((L.T("Große Dateien nach hinten", "Large files to the end"), LargeToEnd));
                    var todo = _coldList?.Where(f => NeedsBack(f)).ToList() ?? [];
                    coldEst = todo.Sum(f => f.Clusters);
                    List<LcnRange> back;
                    lock (_m.Sync) back = _backStart < _m.TotalClusters ? FreeIn(_backStart, _m.TotalClusters - _backStart) : [];
                    (coldNow, firstLeft) = FitsNow(todo, back);
                    est.Add(coldNow);
                }
                bool fast;
                lock (_m.Sync) fast = _s.FastFolders.Count > 0 && _m.Files.Any(f => (f.Flags & FileFlags.Fast) != 0);
                if (_s.HddBootFilesFront || fast)
                {
                    phases.Add((_s.HddBootFilesFront ? L.T("Start- und Ordnerdaten nach vorn", "Boot files and folders to the front") : L.T("Schnelle Ordner nach vorn", "Fast folders to the front"), HotToFront));
                    est.Add(HotPlan(sorted: false, out _).Sum(f => f.Clusters));
                }
                if (_s.HddConsolidate)
                {
                    phases.Add((L.T("Lücken schließen", "Closing gaps"), () => { Consolidate(); _closedAt = _bytesMoved; }));
                    long work, span1, span2 = 0;
                    lock (_m.Sync)
                    {
                        long limit = Math.Min(_backStart, _m.TotalClusters);
                        long firstGap = _m.Free.GapAtOrAfter(0)?.Lcn ?? limit;
                        work = Math.Max(0, limit - firstGap - FreeIn(firstGap, limit - firstGap).Sum(r => r.Length) - StayingIn(firstGap, limit));
                        long dataEnd = DataEnd(limit, firstGap);
                        span1 = Math.Max(0, dataEnd - firstGap);
                        // findet „nach hinten“ jetzt keinen Platz für alles, schließt ein zweites Mal ab der vordersten davon: die Arbeit nach Strecke aufteilen
                        if (_coldList != null && firstLeft < dataEnd) span2 = dataEnd - firstLeft;
                    }
                    long work2 = span1 + span2 > 0 ? (long)((double)work * span2 / (span1 + span2)) : 0; // double: work·span2 überliefe bei 20-TB-Platten long
                    est.Add(work - work2);
                    // was mangels Lücke noch zersplittert ist, jetzt zusammenfügen, vor dem letzten Lückenschließen: danach blieben seine alten
                    // Plätze als Löcher liegen, und der nächste Lauf schriebe die ganze Kette dahinter neu
                    phases.Add((L.T("Nacharbeit", "Final pass"), () => Defragment(2)));
                    est.Add(0);
                    // erst „Lücken schließen“ räumt gewöhnliche Dateien aus dem Bereich am Ende: was davor dort keinen Platz fand, im selben Lauf nachziehen
                    if (_coldList != null)
                    {
                        phases.Add((L.T("Große Dateien nach hinten", "Large files to the end"), LargeToEndAgain));
                        _againPhase = phases.Count - 1;
                        est.Add(coldEst - coldNow);
                    }
                    // eigener Schritt: im vorigen setzte er den Fortschritt zurück
                    phases.Add((L.T("Lücken schließen", "Closing gaps"), () =>
                    {
                        if (_bytesMoved == _closedAt) return;
                        Consolidate();
                        Defragment(2, null, sameStep: true); // dabei Geteiltes und was erst jetzt eine Lücke findet
                    }));
                    est.Add(work2);
                }
                else
                {
                    phases.Add((L.T("Nacharbeit", "Final pass"), () => Defragment(2)));
                    est.Add(0);
                }
                weights = Weights(est);
                break;
            }
            case JobKind.BootOptimize:
                // erst zusammenfügen, dann legen: eine erst beim Legen weiter hinten zusammengefügte ließe vorn ein Loch, das der nächste Lauf
                // mit der ganzen Kette dahinter neu füllte
                phases.Add((L.T("Startdateien zusammenfügen", "Joining boot files"), () => Defragment(2, f => (f.Flags & FileFlags.Boot) != 0)));
                phases.Add((L.T("Startdateien nach vorn", "Boot files to the front"), () => { BootFront(); JoinSplit(); }));
                // Gewichte nach Arbeit: sonst stünde der Balken nach dem Zusammenfügen weniger Dateien schon bei der Hälfte
                lock (_m.Sync)
                {
                    var boot = _m.Files.Where(f => (f.Flags & FileFlags.Boot) != 0 && f.Movable).ToList();
                    weights = Weights([boot.Where(f => f.Fragments >= 2).Sum(f => f.Clusters), boot.Sum(f => f.Clusters)]);
                }
                break;
            case JobKind.Consolidate:
                // Bereich am Ende kennen: sonst füllten dessen große Dateien die Lücken vorn, und Optimieren schöbe sie zurück
                if (!ssd && _s.HddLargeToEnd)
                {
                    PlanBack();
                    // ohne „nach hinten“ davor ist der Bereich nicht gefüllt: bis zum Ende arbeiten, aber nichts hineinschieben
                    _evictEnd = _backStart;
                    _backStart = long.MaxValue;
                }
                phases.Add((L.T("Lücken schließen", "Closing gaps"), () => { Consolidate(); JoinSplit(); }));
                break;
            case JobKind.MftOptimize:
                phases.Add((L.T("MFT zusammenfügen", "Joining the MFT"), MftJoin));
                break;
            case JobKind.Files:
                phases.Add((L.T("Gewählte Dateien zusammenfügen", "Joining the chosen files"), DefragmentChosen));
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(job));
        }

        SetStatus(_ => new EngineStatus { Job = job, Running = true, PhaseCount = phases.Count, PhaseWeights = weights });
        bool cancelled = false;
        try
        {
            for (int i = 0; i < phases.Count; i++)
            {
                ct.ThrowIfCancellationRequested();
                int idx = i;
                SetStatus(s => s with { Phase = phases[idx].Name, PhaseIndex = idx, Done = 0, Total = 0, PartDone = 0 });
                ThrowIfDirty(force: true);
                phases[i].Work();
            }
        }
        catch (OperationCanceledException)
        {
            cancelled = true;
        }
        finally
        {
            ReleaseAvoided();
            _m.Map!.Busy = [];
            lock (_statusLock)
            {
                _active = false;
                _clock.Stop();
            }
            SetStatus(s => s with { Running = false, CurrentFile = "", PhaseIndex = phases.Count, Done = 0, Total = 0, PartDone = 0 });
        }

        // einmal am Ende (Optimieren fügt in zwei Schritten zusammen); ein späterer Schritt kann eine solche Datei noch ganz zusammengefügt haben
        int inPieces = _inPieces.Count(f => f.Fragments > 1);
        if (inPieces > 0)
            Remark(inPieces == 1
                ? L.T("1 große Datei: keine Lücke für das Ganze, deshalb in wenige große Stücke zusammengelegt",
                      "1 large file: no gap for the whole file, so it was joined into a few large pieces")
                : L.T($"{Fmt.Number(inPieces)} große Dateien: keine Lücke für das Ganze, deshalb in wenige große Stücke zusammengelegt",
                      $"{Fmt.Number(inPieces)} large files: no gap for the whole file, so they were joined into a few large pieces"));
        int bigLeft = _bigLeft.Count(f => f.Fragments > 1 && !_inPieces.Contains(f));
        if (bigLeft > 0)
            Remark(bigLeft == 1
                ? L.T("1 große Datei liegt in großen Stücken (höchstens ein kleiner Rest woanders), ganz neu schreiben lohnt nicht; sie bleibt so",
                      "1 large file lies in large pieces (at most a small remainder elsewhere), rewriting it whole is not worth it; it stays as is")
                : L.T($"{Fmt.Number(bigLeft)} große Dateien liegen in großen Stücken (höchstens ein kleiner Rest woanders), ganz neu schreiben lohnt nicht; sie bleiben so",
                      $"{Fmt.Number(bigLeft)} large files lie in large pieces (at most a small remainder elsewhere), rewriting them whole is not worth it; they stay as they are"));
        int noSpace = _noSpace.Count(f => f.Movable && f.Fragments > 1);
        if (noSpace > 0)
            Remark(L.T($"{Plural.Of(noSpace, "Datei", "Dateien", "file", "files")}: keine zusammenhängende freie Lücke, die groß genug ist",
                     $"{Plural.Of(noSpace, "Datei", "Dateien", "file", "files")}: no contiguous free gap large enough"));
        var after = _m.ComputeStats();
        return new RunReport
        {
            Job = job,
            Cancelled = cancelled,
            DryRun = _dry,
            FilesMoved = _filesMoved,
            FilesSkipped = _filesSkipped,
            BytesMoved = _bytesMoved,
            FragmentationBefore = before.Fragmentation,
            FragmentationAfter = after.Fragmentation,
            ActionableAfter = after.ActionableFragmentation,
            Duration = _clock.Elapsed,
            Notes = _notes.ToList(),
        };
    }

    private void Checkpoint()
    {
        _ct.ThrowIfCancellationRequested();
        // erst warten, dann nachsehen: in einer langen Pause kann Windows einen Fehler bemerkt haben
        if (!_running.IsSet) _running.Wait(_ct);
        ThrowIfDirty(force: false);
    }

    /// <summary>
    /// Nach einem Absturz oder einem Fehler, den NTFS erst im Lauf bemerkt, kann die Belegung belegte Cluster als frei führen:
    /// dorthin verschoben, überschriebe Gimbo eine andere Datei. Zu Beginn, bei jedem Schritt und sonst alle DirtyEvery nachsehen.
    /// </summary>
    private void ThrowIfDirty(bool force)
    {
        if (_dry) return;
        long now = Environment.TickCount64;
        if (!force && now < _dirtyNext) return;
        _dirtyNext = now + (long)DirtyEvery.TotalMilliseconds;
        if (_vol.IsDirty)
            throw new IOException(L.T("Windows hat Fehler im Dateisystem bemerkt, Gimbo verschiebt deshalb nichts mehr. ", "Windows has noticed file system errors, so Gimbo moves nothing more. ")
                + Automation.DiskCheck.RepairHint(_vol.Info.Letter, _vol.Info.IsSystem));
    }

    private void BeginPhase(long total) => SetStatus(s => s with { Done = 0, Total = Math.Max(1, total), PartDone = 0 });

    private void Advance(long clusters)
    {
        SetStatus(s => s with { Done = Math.Min(s.Total, s.Done + clusters), PartDone = 0, FilesMoved = _filesMoved, FilesSkipped = _filesSkipped, BytesMoved = _bytesMoved });
    }

    /// <summary>Schätzung: wie viel davon jetzt schon am Stück in die Lücken passt (jede Datei in die größte, wie LastFit nur ohne Lage).</summary>
    /// <remarks>FirstLeft: Lage der vordersten, die nicht passt (dort beginnt das zweite Lückenschließen).</remarks>
    private static (long Fit, long FirstLeft) FitsNow(List<FileItem> files, List<LcnRange> gaps)
    {
        var q = new PriorityQueue<long, long>();
        foreach (var g in gaps) q.Enqueue(g.Length, -g.Length);
        long fit = 0, firstLeft = long.MaxValue;
        foreach (var f in files)
        {
            long c = f.Clusters;
            if (q.Count == 0 || q.Peek() < c)
            {
                firstLeft = Math.Min(firstLeft, f.FirstLcn);
                continue;
            }
            long g = q.Dequeue();
            fit += c;
            if (g > c) q.Enqueue(g - c, c - g);
        }
        return (fit, firstLeft);
    }

    /// <summary>Anteil je Schritt nach geschätzter Arbeit (Cluster), damit sofort fertige Schritte den Balken nicht springen lassen; mindestens 2 %.</summary>
    private static double[]? Weights(List<long> est)
    {
        double sum = est.Sum(e => (double)Math.Max(0, e));
        if (sum <= 0) return null;
        var w = est.Select(e => Math.Max(0.02, Math.Max(0, e) / sum)).ToArray();
        double total = w.Sum();
        for (int i = 0; i < w.Length; i++) w[i] /= total;
        return w;
    }

    /// <summary>Nur die gewählten Dateien (auch auf SSDs, der Nutzer hat sie ausdrücklich gewählt).</summary>
    private void DefragmentChosen()
    {
        var only = Only ?? (_ => false);
        List<FileItem> files;
        lock (_m.Sync) files = _m.Files.Where(f => !f.IsDirectory).ToList();
        // Pfade außerhalb der Sperre prüfen: dauert bei Millionen Dateien, die Oberfläche braucht die Sperre
        var all = files.Where(only).ToList();
        int chosen = all.Count;
        var split = all.Where(f => f.Fragments > 1).ToList();
        if (chosen == 0)
        {
            Remark(L.T("Die gewählten Dateien wurden nicht gefunden oder sind so klein, dass sie ganz im Dateiverzeichnis (MFT) liegen; dort gibt es nichts zusammenzufügen.",
                       "The chosen files were not found or are so small that they live entirely in the file table (MFT), where there is nothing to join."));
            return;
        }
        // z. B. mit „compact /exe“ gepackt: die Daten liegen in einem eigenen Datenstrom, den Gimbo nicht verschiebt
        int packed = all.Count(f => f.Fragments <= 1 && f.Clusters == 0 && f.OtherExtents is { } o && Extents.CountFragments(o) > 1);
        if (split.Count == 0 && packed == 0)
        {
            Remark(chosen == 1
                ? L.T("Die gewählte Datei liegt schon am Stück.", "The chosen file is already in one piece.")
                : L.T($"Alle {Fmt.Number(chosen)} gewählten Dateien liegen schon am Stück.", $"All {Fmt.Number(chosen)} chosen files are already in one piece."));
            return;
        }
        int compressed = packed, locked = 0, excluded = 0, system = 0;
        if (split.Any(f => f.Movable))
        {
            var set = new HashSet<FileItem>(split, ReferenceEqualityComparer.Instance);
            Defragment(2, set.Contains, whole: true);
        }
        // Gründe getrennt nennen: komprimiert ist weder gesperrt noch ausgeschlossen
        foreach (var f in split)
        {
            if (f.Fragments <= 1 || f.Movable) continue;
            if ((f.Flags & FileFlags.Compressed) != 0) compressed++;
            else if ((f.Flags & FileFlags.Locked) != 0) locked++;
            else if ((f.Flags & FileFlags.Excluded) != 0) excluded++;
            else system++;
        }
        if (compressed > 0)
            Remark(compressed == 1
                ? L.T("1 gewählte Datei ist komprimiert und wird nicht verschoben.", "1 chosen file is compressed and is not moved.")
                : L.T($"{Fmt.Number(compressed)} gewählte Dateien sind komprimiert und werden nicht verschoben.", $"{Fmt.Number(compressed)} chosen files are compressed and are not moved."));
        if (locked > 0)
            Remark(locked == 1
                ? L.T("1 gewählte Datei ist gesperrt oder in Benutzung und bleibt, wie sie ist.", "1 chosen file is locked or in use and stays as it is.")
                : L.T($"{Fmt.Number(locked)} gewählte Dateien sind gesperrt oder in Benutzung und bleiben, wie sie sind.", $"{Fmt.Number(locked)} chosen files are locked or in use and stay as they are."));
        if (excluded > 0)
            Remark(excluded == 1
                ? L.T("1 gewählte Datei ist in den Einstellungen ausgeschlossen und bleibt, wie sie ist.", "1 chosen file is excluded in the settings and stays as it is.")
                : L.T($"{Fmt.Number(excluded)} gewählte Dateien sind in den Einstellungen ausgeschlossen und bleiben, wie sie sind.", $"{Fmt.Number(excluded)} chosen files are excluded in the settings and stay as they are."));
        if (system > 0)
            Remark(system == 1
                ? L.T("1 gewählte Datei ist eine Systemdatei und wird nicht verschoben.", "1 chosen file is a system file and is not moved.")
                : L.T($"{Fmt.Number(system)} gewählte Dateien sind Systemdateien und werden nicht verschoben.", $"{Fmt.Number(system)} chosen files are system files and are not moved."));
    }

    /// <summary>Fügt fragmentierte Dateien zusammen (bei SSDs nur stark zersplitterte).</summary>
    private void Defragment(int minFragments) => Defragment(minFragments, null);

    /// <summary>Von einem abgelehnten Schritt mitten in der Datei geteilt (siehe MoveCore): am Ende wieder zusammenfügen.</summary>
    private readonly HashSet<FileItem> _split = new(ReferenceEqualityComparer.Instance);

    /// <summary>Beim Umlegen geteilte Dateien noch im laufenden Schritt zusammenfügen (Optimieren: in der Nacharbeit).</summary>
    private void JoinSplit()
    {
        if (_split.Count > 0) Defragment(2, _split.Contains, sameStep: true);
    }

    /// <summary>
    /// <paramref name="whole"/>: auch ein großes Stück mit kleinem Rest zusammenfügen (vom Nutzer gewählte Dateien).
    /// <paramref name="sameStep"/>: gehört zum laufenden Schritt, dessen Fortschritt bleibt stehen.
    /// </summary>
    private void Defragment(int minFragments, Func<FileItem, bool>? only, bool whole = false, bool sameStep = false)
    {
        List<FileItem> list;
        // unter der Sperre nur auswählen, sortiert wird danach (die Oberfläche liest dasselbe Modell)
        lock (_m.Sync)
            list = _m.Files.Where(f => f.Fragments >= minFragments && f.Movable && (only == null || only(f))).ToList();
        list = list.OrderByDescending(f => f.Fragments).ThenBy(f => f.Clusters).ToList();
        if (!sameStep) BeginPhase(list.Sum(f => f.Clusters));
        foreach (var f in list)
        {
            Checkpoint();
            long n = f.Clusters;
            if (f.Fragments < minFragments || !f.Movable) { Advance(n); continue; }

            bool ok = false;
            // vom Lauf selbst geteilt: ganz zusammenfügen, außer ab 1 GB, dafür lohnt das nochmalige Schreiben nicht
            bool keep = !whole && _m.LeftAsIs(f) && !(_split.Contains(f) && f.Clusters < 16 * _m.BigPiece);
            // nur große Stücke (oder der Rest um das größte ist selbst groß): am Ort zusammenfügen schriebe ebenso viel wie ganz neu
            if (keep && f.Clusters - Extents.Pieces(f.Extents, _m.BigPiece).Largest >= _m.BigPiece)
            {
                _bigLeft.Add(f);
                Advance(n);
                continue;
            }
            // 0. Gehört ans Ende und liegt davor: gleich dort am Stück ablegen; am Ort zusammengefügt schriebe Optimieren sie noch einmal ganz
            //    (eine, die bleibt, wie sie ist, nur mit einem großen Stück davor, nicht für einen kleinen Rest)
            if (_coldSet?.Contains(f) == true && (keep ? NeedsBack(f) : f.FirstLcn < _backStart))
            {
                long back;
                lock (_m.Sync) back = _m.Free.LastFit(f.Clusters, _backStart);
                if (back >= 0) ok = MoveFile(f, back);
            }
            // 1. Am Ort: das größte Stück bleibt, die übrigen direkt davor und dahinter (nur schreiben, was fehlt)
            if (!ok) ok = JoinInPlace(f, aroundLargest: true);
            // 2. Am Ort verlängern: hinter dem ersten Stück ist genug frei für den Rest
            if (!ok) ok = JoinInPlace(f, aroundLargest: false);
            // 2b. kleiner Rest neben großen Stücken (VolumeModel.LeftAsIs), z. B. eine gewachsene VM-Datei: nicht ganz neu schreiben
            //     (Optimieren schriebe sie sonst zweimal, jede Nacht wieder); die Automatik zählt sie deshalb auch nicht
            if (!ok && keep)
            {
                _bigLeft.Add(f);
                ok = true;
            }

            // 3. Sonst als Ganzes in die erste passende Lücke (vorn = schneller auf HDDs); war das Ziel seit der Analyse
            //    belegt worden, ist es jetzt als fremd gebucht: mit der nächsten Lücke neu planen
            if (!ok)
            {
                long last = -1;
                Extent[]? lastExt = null;
                for (int attempt = 0; attempt < 3 && !ok; attempt++)
                {
                    // auch vor dem ersten Versuch: beim Zusammenfügen am Ort kann sich die Datei als gelöscht oder schon am Stück erwiesen haben
                    if (!f.Movable || f.Fragments < 2) break;
                    long target;
                    lock (_m.Sync)
                    {
                        // gehört ans Ende: dort am Stück ablegen, nur ohne Platz dort vorn
                        target = _coldSet?.Contains(f) == true ? _m.Free.LastFit(f.Clusters, _backStart) : -1;
                        if (target < 0) target = _m.Free.FirstFit(f.Clusters);
                    }
                    // dieselbe Lücke bei unveränderter Datei (nichts fremd gebucht, z. B. frisch frei): nicht erneut warten
                    if (target >= 0 && target == last && lastExt != null && Extents.SameLayout(f.Extents, lastExt)) break;
                    last = target;
                    lastExt = f.Extents;
                    if (target >= 0) ok = MoveFile(f, target);
                    else
                    {
                        // schon in wenige große Stücke gelegt und noch immer keine Lücke für das Ganze: so bleibt sie
                        if (_inPieces.Contains(f)) { ok = true; break; }
                        if (MoveInFewPieces(f)) { ok = true; _inPieces.Add(f); Unskip(f); }
                        else _noSpace.Add(f);
                        break;
                    }
                }
            }
            if (!ok && f.Fragments > 1) Skip(f);
            Advance(n);
        }
    }

    /// <summary>Am Ort zusammenfügen: das größte bzw. erste Stück bleibt, die übrigen direkt davor und dahinter, wenn dort frei.</summary>
    private bool JoinInPlace(FileItem f, bool aroundLargest)
    {
        var phys = f.Extents.Where(e => !e.IsVirtual && e.Length > 0).ToList();
        if (phys.Count < 2) return false;
        int ai = 0;
        if (aroundLargest)
        {
            for (int i = 1; i < phys.Count; i++)
                if (phys[i].Length > phys[ai].Length) ai = i;
            if (ai == 0) return false; // dasselbe wie der Weg über das erste Stück
        }
        var anchor = phys[ai];
        long before = 0, after = 0;
        for (int i = 0; i < phys.Count; i++)
        {
            if (i < ai) before += phys[i].Length;
            else if (i > ai) after += phys[i].Length;
        }
        bool fits;
        lock (_m.Sync)
            fits = (before == 0 || (anchor.Lcn >= before && _m.Free.IsFree(anchor.Lcn - before, before)))
                && (after == 0 || _m.Free.IsFree(anchor.End, after));
        if (!fits) return false;
        // Zielbereiche in Dateireihenfolge: erst alles vor dem Anker, dann alles dahinter
        var targets = new List<LcnRange>(2);
        if (before > 0) targets.Add(new LcnRange(anchor.Lcn - before, before));
        if (after > 0) targets.Add(new LcnRange(anchor.End, after));
        return MoveCore(f, need => need == before + after ? targets : null, keepIndex: ai, countAsMoved: true, allowSystem: false);
    }

    /// <summary>Ohne passende Lücke in die größten Lücken; nur wenn das die Zahl der Stücke mindestens halbiert, sonst lohnt das Schreiben nicht.</summary>
    private bool MoveInFewPieces(FileItem f)
    {
        long n = f.Clusters;
        if (n <= 0 || f.Fragments < 4) return false;
        int maxPieces = f.Fragments / 2;
        List<LcnRange> largest;
        lock (_m.Sync)
        {
            if (_m.Free.TotalFree < n) return false;
            // selbst die größten erlaubten Lücken reichen nicht: abbrechen, ohne die Lücken zu durchsuchen
            if (_m.Free.Largest * (long)maxPieces < n) return false;
            // nur die maxPieces größten Lücken gebraucht (größte zuerst), ohne alle Lücken zu kopieren
            largest = _m.Free.LargestGaps(maxPieces);
        }
        var chosen = new List<LcnRange>();
        long sum = 0;
        foreach (var g in largest)
        {
            if (sum >= n || chosen.Count >= maxPieces) break;
            long take = Math.Min(g.Length, n - sum);
            chosen.Add(new LcnRange(g.Lcn, take));
            sum += take;
        }
        if (sum < n || chosen.Count < 2) return false;
        chosen.Sort((a, b) => a.Lcn.CompareTo(b.Lcn));
        return MoveCore(f, need => need == n ? chosen : null, keepIndex: -1, countAsMoved: true, allowSystem: false);
    }

    /// <summary>Bereich am Ende für große, selten genutzte Dateien.</summary>
    private long _backStart = long.MaxValue;
    /// <summary>Bis hierher dürfen Dateien beim Platzmachen ausweichen (der Bereich dahinter ist für große Dateien).</summary>
    private long _evictEnd = long.MaxValue;

    /// <summary>Optimieren: Schritt „Große Dateien nach hinten“ nach dem Lückenschließen (-1: keiner).</summary>
    private int _againPhase = -1;
    private double[]? _againWeights;

    /// <summary>
    /// Beim Lückenschließen ans Ende gelegt, was der zweite Durchgang „nach hinten“ erledigen sollte (<paramref name="left"/>: so viel lag
    /// zu Beginn noch davor): dessen Anteil und den des Lückenschließens danach dem laufenden Schritt geben, sonst stünde der Balken nach
    /// getaner Arbeit weit zurück und spränge auf 100 %.
    /// </summary>
    private void TakeOver(long clusters, long left)
    {
        if (_againPhase < 0 || left <= 0) return;
        double share = Math.Min(1, (double)clusters / left);
        SetStatus(s =>
        {
            if (s.PhaseWeights is not { } w || s.PhaseIndex >= _againPhase || _againPhase + 1 >= w.Length) return s;
            _againWeights ??= [w[_againPhase], w[_againPhase + 1]];
            var n = (double[])w.Clone();
            for (int k = 0; k < 2; k++)
            {
                double d = Math.Min(n[_againPhase + k], _againWeights[k] * share);
                n[_againPhase + k] -= d;
                n[s.PhaseIndex] += d;
            }
            return s with { PhaseWeights = n };
        });
    }

    /// <summary>Daten in [from, to), die „Lücken schließen“ nicht verschiebt (unbeweglich, große alte, die bleiben): für die Schätzung der Arbeit.</summary>
    private long StayingIn(long from, long to)
    {
        long sum = 0;
        foreach (var f in _m.Files)
            if (!f.Movable || _staySet?.Contains(f) == true)
                foreach (var e in f.Extents)
                    if (!e.IsVirtual && e.Length > 0 && e.Lcn < to && e.End > from) sum += Math.Min(e.End, to) - Math.Max(e.Lcn, from);
        return sum;
    }

    /// <summary>Große, selten genutzte Dateien, die nach hinten kommen (null: nichts nach hinten).</summary>
    private HashSet<FileItem>? _coldSet;

    private List<FileItem>? _coldList;

    private bool _coldTooMuch;

    /// <summary>Große alte Dateien, die bleiben, wo sie sind (überwiegen sie): weder als Füllung nach vorn holen noch ausweichen lassen.</summary>
    private HashSet<FileItem>? _staySet;

    /// <summary>Vor dem ersten Schritt: was ans Ende kommt und wo der Bereich beginnt; Zersplitterte werden dort gleich am Stück abgelegt.</summary>
    private void PlanBack()
    {
        List<FileItem> cold;
        long used;
        lock (_m.Sync)
        {
            // Startdateien bleiben vorn, auch wenn sie groß und alt sind (sonst je Lauf erst nach hinten, dann wieder nach vorn)
            cold = _m.Files.Where(f => f.Movable && !f.IsDirectory && Classifier.IsCold(f, _s) && !IsHot(f))
                .OrderByDescending(f => f.Clusters).ToList();
            used = _m.Files.Where(f => f.Movable).Sum(f => f.Clusters);
        }
        long sum = cold.Sum(f => f.Clusters);
        if (sum == 0) return;
        // Datenlaufwerk, das fast nur aus großen Dateien besteht: nichts umschichten (brächte nur Schreiblast)
        if (sum > used * 6 / 10)
        {
            _coldTooMuch = true;
            // sonst holte „Lücken schließen“ genau sie nach vorn, und fällt der Anteil wieder unter 60 %, kämen sie zurück
            _staySet = new HashSet<FileItem>(cold, ReferenceEqualityComparer.Instance);
            return;
        }
        long slack = Math.Max(_m.TotalClusters / 200, 1);
        _backStart = Math.Max(0, _m.TotalClusters - sum - slack);
        _coldList = cold;
        _coldSet = new HashSet<FileItem>(cold, ReferenceEqualityComparer.Instance);
    }

    /// <summary>
    /// Muss die Datei noch nach hinten? Eine, die bleibt, wie sie ist (großes Stück und kleiner Rest), nur wegen eines großen Stücks
    /// vor dem Bereich hinten: für einen kleinen Rest vorn würde sie sonst ganz neu geschrieben.
    /// </summary>
    private bool NeedsBack(FileItem f) => _m.LeftAsIs(f)
        ? f.Extents.Any(e => !e.IsVirtual && e.Lcn < _backStart && e.Length >= _m.BigPiece)
        : f.Fragments > 1 || f.FirstLcn < _backStart;

    /// <summary>HDD: große, lange nicht geänderte Dateien ans Ende (innen = langsam, stört dort nicht).</summary>
    private void LargeToEnd()
    {
        if (_coldTooMuch)
            Remark(L.T("Große Dateien bleiben, wo sie sind: Das Laufwerk besteht überwiegend aus ihnen.", "Large files stay where they are: they make up most of this drive."));
        if (_coldList == null) return;
        List<FileItem> todo;
        lock (_m.Sync) todo = _coldList.Where(f => f.Movable && (NeedsBack(f))).ToList();
        BeginPhase(todo.Sum(f => f.Clusters));
        foreach (var f in todo)
        {
            Checkpoint();
            long target;
            // zersplitterte Dateien landen dabei am Stück; findet sich kein Platz, fügt die Nacharbeit sie zusammen
            lock (_m.Sync) target = _m.Free.LastFit(f.Clusters, _backStart);
            if (target >= 0) MoveFile(f, target);
            Advance(f.Clusters);
        }
    }

    /// <summary>Zweiter Durchgang nach „Lücken schließen“; was dabei vorn frei wird, gleich wieder schließen.</summary>
    private void LargeToEndAgain()
    {
        bool left;
        lock (_m.Sync) left = _coldList!.Any(f => f.Movable && (NeedsBack(f)));
        if (!left) return;
        LargeToEnd();
    }

    /// <summary>Stand von <see cref="_bytesMoved"/> nach dem ersten Lückenschließen: kam danach etwas dazu, die frei gewordenen Lücken noch einmal schließen.</summary>
    private long _closedAt;

    /// <summary>Dateien aus Prefetch\Layout.ini in Ladereihenfolge nach vorn, jede am Stück: eine HDD liest beim Start fast ohne Sprünge.</summary>
    private void BootFront()
    {
        List<FileItem> boot;
        lock (_m.Sync)
            boot = _m.Files.Where(f => (f.Flags & FileFlags.Boot) != 0 && f.Movable).ToList();
        if (boot.Count == 0)
        {
            Remark(L.T("Keine Startdateien gefunden (nur auf dem Windows-Laufwerk, Layout entsteht nach einigen Starts).", "No boot files found (only on the Windows drive; the layout appears after a few starts)."));
            return;
        }
        // Rang laut Start-Layout: einmal als Wörterbuch, jeder Pfad nur einmal gebildet (sonst Tausende × Tausende Vergleiche)
        var rank = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var order = BootOrder ?? [];
        for (int i = 0; i < order.Count; i++) rank.TryAdd(order[i], i);
        boot = boot.Select(f => (File: f, Rank: _m.PathsOf(f).Min(p => rank.TryGetValue(p, out int r) ? r : int.MaxValue)))
            .OrderBy(x => x.Rank).Select(x => x.File).ToList();
        long bootSum = boot.Sum(f => f.Clusters);
        BeginPhase(bootSum);
        // dieselbe Reichweite für gelegte und liegen gebliebene: sonst holte ein zweiter Lauf die Lücken, die der erste hinter sich ließ,
        // und verschöbe jedes Mal wieder dieselben Dateien
        long reach = bootSum * 16;
        long cursor = 0;
        foreach (var f in boot)
        {
            Checkpoint();
            long target;
            lock (_m.Sync) target = _m.Free.FirstFit(f.Clusters, cursor);
            // nur nach vorn oder zum Zusammenfügen, nie nach hinten
            if (target >= 0 && (target < f.FirstLcn || f.Fragments > 1))
            {
                // nur nach vorn gelegt rückt die Stelle weiter; weiter hinten zusammengefügt käme sonst keine weitere mehr nach vorn
                long was = f.FirstLcn;
                if (MoveFile(f, target) && target < was && target - cursor < Math.Max(f.Clusters, reach)) cursor = target + f.Clusters;
            }
            // liegt schon in Reichweite hinter dem Gelegten: die nächsten dahinter statt in Löcher davor (Ladereihenfolge); weiter hinten
            // nicht, sonst käme keine weitere mehr nach vorn
            else if (f.Fragments <= 1 && f.FirstLcn >= cursor && f.FirstLcn - cursor < Math.Max(f.Clusters, reach)) cursor = f.FirstLcn + f.Clusters;
            Advance(f.Clusters);
        }
    }

    /// <summary>Reihenfolge der Startdateien laut Windows (Pfade), für die Boot-Optimierung.</summary>
    public List<string>? BootOrder { get; set; }

    /// <summary>MFT-Teile hinter das erste Stück (oder in eine Lücke); das erste bleibt, wo NTFS es angelegt hat; verweigert Windows es, bleibt die MFT unverändert.</summary>
    private void MftJoin()
    {
        FileItem? mft;
        lock (_m.Sync) mft = _m.Files.FirstOrDefault(f => (f.Flags & FileFlags.Mft) != 0);
        if (mft == null || mft.Fragments <= 1)
        {
            Remark(L.T("Die MFT liegt bereits in einem Stück.", "The MFT is already in one piece."));
            return;
        }
        var parts = mft.Extents.Where(e => !e.IsVirtual && e.Length > 0).ToList();
        int before = parts.Count;
        long rest = parts.Skip(1).Sum(e => e.Length);
        BeginPhase(rest);

        // hinter dem ersten Stück liegt meist die MFT-Reserve (im Modell nicht frei): echte Belegung fragen; frisch freigegebene
        // Cluster gibt NTFS erst nach dem nächsten Sicherungspunkt her, darum einige Sekunden nachfragen
        long target = parts[0].End;
        bool inPlace = false;
        // nur für diesen Schritt als frei geführte Reserve: danach wieder heraus, sonst kann die MFT nicht mehr am Stück wachsen
        List<LcnRange>? borrowed = null;
        for (int i = 0; i < (_dry ? 1 : 12) && !inPlace; i++)
        {
            if (i > 0) { Checkpoint(); Thread.Sleep(500); }
            lock (_m.Sync) inPlace = _m.Free.IsFree(target, rest);
            // bei gesperrter Belegungsabfrage sagt IsFreeNow immer „frei“ (erst der Aufruf setzt BitmapBlocked): dann nur dem Modell trauen
            if (!inPlace && !_dry && _vol.IsFreeNow(target, rest) && !_vol.BitmapBlocked)
            {
                lock (_m.Sync)
                {
                    borrowed = Extents.Subtract([new LcnRange(target, rest)], FreeIn(target, rest));
                    _m.Free.Release(target, rest);
                }
                inPlace = true;
            }
            if (_vol.BitmapBlocked) break; // ohne Belegungsabfrage wird die Reserve nie „frei“: nicht umsonst warten
        }
        if (!inPlace)
        {
            // sonst alle übrigen Teile gemeinsam in eine Lücke (aus vielen werden zwei); bei schon zwei bringt das nichts
            if (before <= 2)
            {
                Remark(L.T("Direkt hinter der MFT ist kein Platz frei, sie bleibt in zwei Teilen.", "There is no free space right behind the MFT, it stays in two pieces."));
                Advance(rest);
                return;
            }
            lock (_m.Sync) target = _m.Free.FirstFit(rest);
            if (target < 0)
            {
                Remark(L.T("Für die MFT gibt es keine ausreichend große freie Lücke.", "There is no free gap large enough for the MFT."));
                Advance(rest);
                return;
            }
        }
        bool ok;
        try
        {
            ok = MoveFile(mft, target, keepFirst: true, allowSystem: true);
        }
        finally
        {
            // was die MFT jetzt belegt, hat der Abgleich schon aus den Lücken genommen; der Rest ist wieder Reserve
            if (borrowed != null)
                lock (_m.Sync)
                    foreach (var r in borrowed) _m.Free.Occupy(r.Lcn, r.Length);
        }
        int after = Extents.CountFragments(mft.Extents);
        // nur eine wirklich verweigerte MFT gilt als gesperrt; sonst hatte sich die MFT oder das Ziel seit der Analyse geändert
        bool refused = (mft.Flags & FileFlags.Locked) != 0;
        Remark(!ok
            ? refused
                ? L.T("Windows erlaubt das Verschieben der MFT hier nicht.", "Windows does not allow moving the MFT here.")
                : after > before
                    ? L.T($"Die MFT ließ sich nur zum Teil verschieben und liegt jetzt in {after} Teilen, bitte neu analysieren und noch einmal zusammenfügen.",
                          $"The MFT could only be moved in part and is now in {after} pieces, please analyze and join it again.")
                    : L.T("Die MFT hat sich seit der Analyse geändert, bitte neu analysieren.", "The MFT has changed since the analysis, please analyze again.")
            : after <= 1
                ? L.T($"MFT von {before} Teilen auf ein Stück zusammengefügt.", $"MFT joined from {before} pieces into one.")
                : L.T($"MFT von {before} auf {after} Teile verringert.", $"MFT reduced from {before} to {after} pieces."));
        Advance(rest);
    }

    /// <summary>Was nach vorn gehört und noch nicht dort liegt; ohne <paramref name="sorted"/> nur zur Schätzung (Pfade bilden kostet).</summary>
    private List<FileItem> HotPlan(bool sorted, out long frontEnd)
    {
        List<FileItem> hot;
        long movableUsed;
        lock (_m.Sync)
        {
            hot = _m.Files.Where(f => f.Movable && IsHot(f)).ToList();
            movableUsed = _m.Files.Where(f => f.Movable).Sum(f => f.Clusters);
        }
        frontEnd = 0;
        if (hot.Count == 0) return hot;
        // schon vorne (im ersten Zehntel der Daten bzw. knapp hinter dem, was nach vorn gehört): bleibt
        long hotSum = hot.Sum(f => f.Clusters);
        long front = Math.Max(movableUsed / 10, Math.Min(hotSum * 2, hotSum + movableUsed / 20));
        frontEnd = front;
        var todo = hot.Where(f => f.FirstLcn > front);
        if (!sorted) return todo.ToList();
        return todo.OrderBy(f => (f.Flags & FileFlags.Boot) != 0 ? 0 : (f.Flags & FileFlags.Fast) != 0 ? 1 : 2)
            .ThenBy(f => _m.PathOf(f), StringComparer.OrdinalIgnoreCase).ToList();
    }

    /// <summary>Teile des Bereichs, die das Modell als frei führt (Aufrufer hält die Modell-Sperre).</summary>
    private List<LcnRange> FreeIn(long lcn, long len)
    {
        var res = new List<LcnRange>();
        long end = lcn + len, pos = lcn;
        while (pos < end && _m.Free.GapAtOrAfter(pos) is { } g && g.Lcn < end)
        {
            long s = Math.Max(g.Lcn, lcn), e = Math.Min(g.End, end);
            if (e > s) res.Add(new LcnRange(s, e - s));
            pos = g.End;
        }
        return res;
    }

    /// <summary>Ende der vorderen Zone aus „nach vorn“ in diesem Lauf (0: lief nicht); dort liegende heiße Dateien weichen nicht aus.</summary>
    private long _hotFrontEnd;

    private void HotToFront()
    {
        var todo = HotPlan(sorted: true, out long frontEnd);
        _hotFrontEnd = frontEnd;
        if (todo.Count == 0) return;
        BeginPhase(todo.Sum(f => f.Clusters));
        foreach (var f in todo)
        {
            Checkpoint();
            long target;
            lock (_m.Sync) target = _m.Free.FirstFit(f.Clusters, 0, f.FirstLcn);
            // in die vordere Zone immer, sonst nur mit deutlichem Gewinn: eine große Datei kröche sonst je Lauf ein Stück weiter
            long minGain = Math.Max(_m.TotalClusters / 20, Math.Min(f.Clusters * 4, _m.TotalClusters / 5));
            if (target >= 0 && (target + f.Clusters <= frontEnd || f.FirstLcn - target >= minGain))
                MoveFile(f, target);
            Advance(f.Clusters);
        }
    }

    /// <summary>File trägt die Datei gleich mit (ein Wörterbuch weniger je Datei); verglichen wird nur nach Größe, Lage, Key.</summary>
    private readonly record struct SizeKey(long Clusters, long Lcn, ulong Key, FileItem? File);

    /// <summary>
    /// HDD: Lücken von vorn nach hinten schließen mit der größten passenden Datei von weiter hinten; passt keine, weicht
    /// die Datei direkt hinter der Lücke nach hinten aus, damit die Lücke wächst.
    /// </summary>
    private void Consolidate()
    {
        // Fortschritt zählt hier nach Lage der Lücken, nicht nach verschobenen Clustern
        _partProgress = false;
        try
        {
            ConsolidateCore();
        }
        finally
        {
            _partProgress = true;
        }
    }

    private void ConsolidateCore()
    {
        // ohne „nach vorn“ davor die vordere Zone trotzdem schützen, sonst wanderte sie ans Ende und Optimieren holte sie zurück
        if (_hotFrontEnd == 0) HotPlan(sorted: false, out _hotFrontEnd);
        long limit = Math.Min(_backStart, _m.TotalClusters);
        long maxEvict = Math.Max(1, (long)_s.ConsolidateMoveMaxMb * 1024 * 1024 / _m.Info.ClusterSize);
        // was der zweite Durchgang „nach hinten“ noch vor sich hat (nur im ersten Lückenschließen)
        long coldLeft = 0;
        if (_againPhase >= 0 && _coldList != null && Status.PhaseIndex < _againPhase)
            lock (_m.Sync) coldLeft = _coldList.Where(f => f.Movable && (NeedsBack(f))).Sum(f => f.Clusters);
        var bySize = new OrderedIndex<SizeKey>(Comparer<SizeKey>.Create((a, b) =>
        {
            int c = a.Clusters.CompareTo(b.Clusters);
            if (c != 0) return c;
            c = a.Lcn.CompareTo(b.Lcn); // gleich groß: TryFloor liefert damit die weiter hinten liegende (ein Umzug statt zwei)
            return c != 0 ? c : a.Key.CompareTo(b.Key);
        }));
        var byStart = new Dictionary<long, FileItem>();
        ulong nextKey = 1;
        // je Datei der Schlüssel, unter dem sie im Index steht (Größe und Lage zum Zeitpunkt der Aufnahme)
        var keyOf = new Dictionary<FileItem, SizeKey>(ReferenceEqualityComparer.Instance);
        HashSet<FileItem> atEnd = new(ReferenceEqualityComparer.Instance);

        // gewöhnliche Dateien auch aus dem Bereich am Ende nach vorn holen: sonst fände dort nie eine große alte Platz
        bool Candidate(FileItem f) => f.Movable && f.Fragments == 1 && (f.FirstLcn < limit || !Back(f)) && !atEnd.Contains(f) && _staySet?.Contains(f) != true;
        // höchstens das Achtfache der Lücke (mindestens 16 MB): eine gelöschte Kleinigkeit soll keine 500 MB neu schreiben;
        // was ohnehin nach hinten gehört, darf ganz (bis ConsolidateMoveMaxMb)
        long minEvict = Math.Max(1, (16L << 20) / _m.Info.ClusterSize);
        long EvictCap(long gapLen) => Math.Min(maxEvict, Math.Max(gapLen * 8, minEvict));
        // gehört nach hinten: nie nach vorn in eine Lücke, nur beim Platzmachen nach hinten ausweichen
        bool Back(FileItem f) => _coldSet?.Contains(f) == true;

        void AddIdx(FileItem f)
        {
            if (!Candidate(f)) return;
            var key = new SizeKey(f.Clusters, f.FirstLcn, nextKey++, f);
            keyOf[f] = key;
            byStart[f.FirstLcn] = f;
            if (Back(f)) return;
            bySize.Add(key);
        }

        void RemoveIdx(FileItem f)
        {
            if (!keyOf.Remove(f, out var key)) return;
            bySize.Remove(key);
            if (byStart.TryGetValue(key.Lcn, out var s) && ReferenceEquals(s, f)) byStart.Remove(key.Lcn);
        }

        // Ausweichen nur mit sicherem Gewinn: die Lücke wächst mit der nächsten zusammen (Dateien dazwischen zusammen höchstens EvictCap)
        // oder eine größere Datei füllt sie danach mindestens zur Hälfte. Hängt nur von der Lage ab, nicht von diesem Lauf: was hier
        // liegen bleibt, bleibt auch beim nächsten Mal liegen (eine Obergrenze je Lauf ließe jeden Lauf ein Stück weiterschieben)
        long mergeAt = -1;
        bool Gains(LcnRange gap, long len, FileItem next)
        {
            long end = next.FirstLcn + next.Clusters;
            LcnRange? after;
            lock (_m.Sync) after = _m.Free.GapAtOrAfter(gap.End);
            if (after is { } a && a.Lcn < limit && a.Lcn - gap.End <= EvictCap(gap.Length))
            {
                if (a.Lcn == mergeAt) return true;
                long pos = gap.End;
                while (pos < a.Lcn && byStart.TryGetValue(pos, out var f) && f.FirstLcn == pos && !(IsHot(f) && pos < _hotFrontEnd)) pos += f.Clusters;
                if (pos == a.Lcn) { mergeAt = pos; return true; }
            }
            var bound = new SizeKey(len + next.Clusters, long.MaxValue, ulong.MaxValue, null);
            while (bySize.TryFloor(bound, out var k) && k.Clusters - next.Clusters >= (len + 1) / 2)
            {
                var f = k.File!;
                if (f.FirstLcn > end && f.Fragments == 1 && f.Movable) return true;
                bound = k with { Key = k.Key - 1 };
            }
            return false;
        }

        // nur die Liste unter der Sperre kopieren: Einordnen dauert bei Millionen Dateien, die Oberfläche braucht die Sperre
        List<FileItem> all;
        lock (_m.Sync) all = _m.Files.ToList();
        if (_s.HddLargeToEnd)
        {
            // große Datei, die schon dort liegt, wo alle großen zusammen am Ende lägen: bleibt; eine einmal geänderte VM-Datei
            // käme sonst nach vorn und, wieder alt, zurück ans Ende (je Änderung zweimal ganz geschrieben)
            var large = all.Where(f => f.Movable && (f.Flags & FileFlags.Large) != 0).ToList();
            long largeStart = _m.TotalClusters - Math.Max(_m.TotalClusters / 200, 1) - large.Sum(f => f.Clusters);
            foreach (var f in large) if (!Back(f) && !IsHot(f) && f.FirstLcn >= largeStart) atEnd.Add(f);
        }
        foreach (var f in all) AddIdx(f);

        long firstGap, spanEnd;
        lock (_m.Sync)
        {
            firstGap = _m.Free.GapAtOrAfter(0)?.Lcn ?? limit;
            spanEnd = DataEnd(limit, firstGap);
        }
        // Fortschritt nach verdichteten Daten: die freien Lücken der Strecke zählen nicht (am Ende liegen die Daten vorn, die Lücken dahinter),
        // übersprungene Lücken auch nicht (sonst stünde der Balken beim letzten Verschieben weit vor dem Ende und spränge auf 100 %), der
        // Bereich ab _evictEnd auch nicht (dorthin weicht nichts aus, er bliebe ohne Arbeit übrig)
        long countEnd = Math.Max(firstGap, Math.Min(spanEnd, _evictEnd));
        // was hier nie verschoben wird (bleibt stehen, gehört nach hinten, unbeweglich) ist auch keine Arbeit
        var stay = new List<(long Lcn, long End)>();
        foreach (var f in all)
            if (!Candidate(f) || Back(f))
                foreach (var e in f.Extents)
                    if (!e.IsVirtual && e.Length > 0 && e.Lcn < countEnd && e.End > firstGap)
                        stay.Add((Math.Max(e.Lcn, firstGap), Math.Min(e.End, countEnd)));
        stay.Sort();
        // aneinandergrenzende zusammenlegen: bei Millionen Stücken sonst viel Speicher
        int merged = 0;
        for (int i = 0; i < stay.Count; i++)
        {
            var r = stay[i]; // nicht foreach: das Schreiben über den Indexer bräche die Aufzählung ab
            if (merged > 0 && r.Lcn <= stay[merged - 1].End) stay[merged - 1] = (stay[merged - 1].Lcn, Math.Max(stay[merged - 1].End, r.End));
            else stay[merged++] = r;
        }
        stay.RemoveRange(merged, stay.Count - merged);
        stay.TrimExcess();
        var staySum = new long[stay.Count + 1];
        for (int i = 0; i < stay.Count; i++) staySum[i + 1] = staySum[i] + stay[i].End - stay[i].Lcn;
        long StayBefore(long x)
        {
            int lo = 0, hi = stay.Count;
            while (lo < hi) { int mid = (lo + hi) / 2; if (stay[mid].Lcn < x) lo = mid + 1; else hi = mid; }
            return lo == 0 ? 0 : staySum[lo] - Math.Max(0, stay[lo - 1].End - x);
        }
        // von hinter countEnd nach vorn Geholtes füllt Lücken der Strecke: auch das ist Arbeit, sonst stünde der Balken zu früh voll
        long fromBehind = all.Where(f => f.FirstLcn >= countEnd && Candidate(f) && !Back(f)).Sum(f => f.Clusters);
        long total;
        lock (_m.Sync) total = Math.Max(1, countEnd - firstGap - Math.Max(0, FreeIn(firstGap, countEnd - firstGap).Sum(r => r.Length) - fromBehind) - staySum[^1]);
        BeginPhase(total);
        // left: was als bleibend galt (gehört nach hinten) und doch aus der Strecke auswich
        long skipped = 0, reported = 0, left = 0;
        LcnRange current = default;
        long cursor = 0, evictions = 0, evictBudget = Math.Max(100, bySize.Count * 2L);
        int stuck = 0;
        // abgelehnt, weil die Lücke gerade erst frei wurde (NTFS gibt sie erst nach dem nächsten Prüfpunkt her): an späteren Lücken
        // wieder mitbewerben, aber nur einmal je Durchgang, sonst kostete eine andere Ablehnung jede Lücke die volle Wartezeit
        var refused = new List<FileItem>();
        var secondChance = new HashSet<FileItem>(ReferenceEqualityComparer.Instance);
        void MoveCursor(long to)
        {
            // die Lücke bleibt: ihr Teil vor countEnd zählt nicht als verdichtet
            if (to >= current.End) skipped += Math.Max(0, Math.Min(current.End, countEnd) - Math.Min(current.Lcn, countEnd));
            cursor = to;
            stuck = 0; // Fehlschläge an der vorigen Lücke zählen an der nächsten nicht mit
            foreach (var f in refused) AddIdx(f);
            refused.Clear();
        }
        while (true)
        {
            Checkpoint();
            LcnRange? g;
            lock (_m.Sync) g = _m.Free.GapAtOrAfter(cursor);
            if (g is not { } gap || gap.Lcn >= limit) break;
            current = gap;
            long at = Math.Min(gap.Lcn, countEnd);
            long done = at - firstGap - skipped - StayBefore(at) + left;
            if (done > reported) { Advance(done - reported); reported = done; }
            long len = Math.Min(gap.Length, limit - gap.Lcn);

            // größte passende Datei hinter der Lücke; Dateien davor sind fertig (Lücken wandern nur nach hinten) und fliegen aus dem Index
            FileItem? pick = null;
            // Schranke hinter allen gleich großen (größte Lage), damit TryFloor bei gleicher Größe die hinterste liefert
            var bound = new SizeKey(len, long.MaxValue, ulong.MaxValue, null);
            while (bySize.TryFloor(bound, out var k))
            {
                var f = k.File!;
                if (f.FirstLcn > gap.Lcn && f.Fragments == 1 && f.Movable) { pick = f; break; }
                RemoveIdx(f);
            }
            if (pick != null)
            {
                RemoveIdx(pick);
                if (!MoveFile(pick, gap.Lcn))
                {
                    // nur weil das Ziel gerade erst frei wurde: für diese Lücke draußen, an späteren wieder dabei; sonst bleibt sie draußen
                    if (RecentlyFreed(gap.Lcn, pick.Clusters) && secondChance.Add(pick)) refused.Add(pick);
                    if (++stuck > 50) MoveCursor(gap.End);
                }
                else stuck = 0;
                continue;
            }

            // nichts passt: Datei direkt hinter der Lücke nach hinten ausweichen lassen
            FileItem? next = null;
            if (byStart.TryGetValue(gap.End, out var nf) && keyOf.ContainsKey(nf) && nf.FirstLcn == gap.End) next = nf;
            // was „nach vorn“ eben dorthin gelegt hat, nicht wieder nach hinten schieben (sonst bei jedem Lauf neu geschrieben)
            if (next != null && (Back(next) ? next.Clusters <= maxEvict : next.Clusters <= EvictCap(gap.Length) && Gains(gap, len, next)) && evictions < evictBudget && !(IsHot(next) && next.FirstLcn < _hotFrontEnd))
            {
                long target;
                // hinterste passende Lücke bis limit (ragt die letzte darüber, zählt ihr Teil davor), andere nicht in den Bereich am Ende;
                // große, alte Dateien zuerst gleich dorthin (davor abgelegt schriebe „Große Dateien nach hinten“ sie im selben Lauf noch
                // einmal), ist dort kein Platz, bis limit
                long from = next.FirstLcn + next.Clusters, end = Math.Min(limit, _evictEnd);
                target = -1;
                if (Back(next))
                {
                    end = limit;
                    lock (_m.Sync) target = _m.Free.LastFit(next.Clusters, Math.Max(from, Math.Min(_backStart, _evictEnd)), _m.TotalClusters);
                    if (target >= 0) end = _m.TotalClusters;
                }
                if (target < 0) lock (_m.Sync) target = _m.Free.LastFit(next.Clusters, from, end);
                if (target >= 0 && target + next.Clusters <= end)
                {
                    RemoveIdx(next);
                    evictions++;
                    long was = Math.Max(0, Math.Min(from, countEnd) - next.FirstLcn);
                    bool moved = MoveFile(next, target, countAsMoved: false);
                    if (moved && Back(next) && target >= countEnd) left += was;
                    AddIdx(next);
                    if (moved && Back(next) && target >= _backStart) TakeOver(next.Clusters, coldLeft);
                    if (moved) continue;
                }
            }
            MoveCursor(gap.End);
        }
        Advance(total);
    }

    /// <summary>
    /// Ende der Daten vor limit (Beginn der freien Strecke, die bis limit reicht); der Fortschritt beim Lückenschließen misst nur bis dorthin,
    /// sonst stünde der Balken beim letzten Verschieben weit vor dem Ende und spränge dann auf 100 %. Nur unter _m.Sync.
    /// </summary>
    private long DataEnd(long limit, long firstGap) =>
        limit > 0 && _m.Free.GapAtOrAfter(limit - 1) is { } tail && tail.Lcn < limit ? Math.Max(tail.Lcn, firstGap) : limit;

    /// <summary>Am Stück nach target (keepFirst: erstes Stück bleibt, Rest direkt dahinter); true, wenn sie danach wie geplant liegt.</summary>
    private bool MoveFile(FileItem f, long target, bool keepFirst = false, bool countAsMoved = true, bool allowSystem = false) =>
        MoveCore(f, n => [new LcnRange(target, n)], keepFirst ? 0 : -1, countAsMoved, allowSystem);

    private static VolumeLostException Gone() => new();

    /// <summary>
    /// Füllt die Zielbereiche aus <paramref name="plan"/> (je zu verschiebender Clusterzahl) der Reihe nach in Dateireihenfolge;
    /// <paramref name="keepIndex"/>: dieses physische Stück (ohne virtuelle Teile) bleibt, -1 = alles.
    /// </summary>
    private bool MoveCore(FileItem f, Func<long, List<LcnRange>?> plan, int keepIndex, bool countAsMoved, bool allowSystem)
    {
        Checkpoint();
        if (!f.Movable && !(allowSystem && (f.Flags & FileFlags.Mft) != 0 && (f.Flags & FileFlags.Locked) == 0)) return false;
        SetStatus(s => s with { CurrentFile = _m.PathOf(f), PartDone = 0 });

        // 1. Wirklichkeit prüfen
        if (!_dry)
        {
            var fresh = _vol.QueryExtents(f);
            if (fresh == null)
            {
                // Lässt sich die Datei nicht öffnen, weil das Laufwerk weg ist, ist sie nicht gesperrt: Lauf beenden
                if (!_vol.IsAlive()) throw Gone();
                MarkLocked(f);
                return false;
            }
            if (!Extents.SameLayout(fresh, f.Extents))
            {
                lock (_m.Sync)
                {
                    var old = f.Extents;
                    _m.ApplyNewLayout(f, fresh, f.Kind);
                    NoteFreed(old, fresh);
                }
                return false; // geändert: der Aufrufer bewertet neu
            }
        }

        var parts = f.Extents.Where(e => !e.IsVirtual && e.Length > 0).ToList();
        if (keepIndex >= 0 && keepIndex < parts.Count) parts.RemoveAt(keepIndex);
        long n = parts.Sum(e => e.Length);
        if (n == 0) return true;
        var targets = plan(n);
        if (targets == null || targets.Count == 0 || targets.Sum(r => r.Length) != n) return false;

        lock (_m.Sync)
        {
            foreach (var r in targets)
                if (!_m.Free.IsFree(r.Lcn, r.Length)) return false;
        }
        if (!_dry)
        {
            foreach (var r in targets)
            {
                if (_vol.IsFreeNow(r.Lcn, r.Length)) continue;
                if (!_vol.IsAlive()) throw Gone();
                // inzwischen von außen belegt: nur die wirklich belegten Teile merken, nicht den ganzen Zielbereich
                // (eine kleine Protokolldatei soll keine 20-GB-Lücke kosten); ohne Belegungsabfrage nichts buchen.
                // Abgefragt wird die ganze Lücke um das Ziel (höchstens ±16 Mi Cluster): ein Download dort belegt meist mehr als
                // dieses eine Ziel, sonst bekäme die nächste Datei den Platz direkt dahinter und scheiterte ebenso
                long from = r.Lcn, to = r.End;
                lock (_m.Sync)
                    if (_m.Free.GapAtOrAfter(r.Lcn) is { } g && g.Lcn <= r.Lcn)
                    {
                        from = Math.Max(g.Lcn, r.Lcn - (1L << 24));
                        to = Math.Min(g.End, r.End + (1L << 24));
                    }
                BookForeign(_vol.UsedIn(from, to - from));
                return false;
            }
        }

        // VCN-zusammenhängende Stücke als ein Lauf (ein Aufruf nimmt viele Fragmente mit); virtuelle Lücken (sparse) und das
        // liegen bleibende Stück trennen die Läufe, weil die VCNs dort nicht anschließen
        var runs = new List<(long Vcn, long Length)>();
        foreach (var p in parts)
        {
            if (runs.Count > 0 && runs[^1].Vcn + runs[^1].Length == p.Vcn)
                runs[^1] = (runs[^1].Vcn, runs[^1].Length + p.Length);
            else
                runs.Add((p.Vcn, p.Length));
        }

        lock (_m.Sync)
            foreach (var r in targets) _m.Free.Allocate(r.Lcn, r.Length);
        var oldKind = f.Kind;
        var busy = Extents.Physical(f.Extents);
        busy.AddRange(targets);
        _m.Map!.Busy = busy.ToArray();

        // 2. In Schritten verschieben (Abbruch zwischen zwei Schritten ist sicher, danach wird trotzdem abgeglichen)
        long chunk = Chunk;
        int ti = 0;
        long toff = 0;
        bool failed = false;
        bool gone = false;
        VolumeLostException? lost = null;
        Exception? cancel = null;
        var expected = f.Extents;
        // bestätigte Schritte erst am Ende in einem Durchgang umrechnen: Remap kopiert alle Stücke der Datei, je Schritt oder
        // Zielwechsel wäre das bei einer stark zerstückelten Riesendatei quadratisch viel
        long pendVcn = 0, pendCount = 0, pendLcn = 0;
        var steps = new List<Extent>();
        bool locked = false, hardFail = false;
        bool deleted = false;
        LcnRange? refused = null, avoid = null;
        bool refusedBlind = false;
        long moved = 0;
        long lastPart = Environment.TickCount64;
        try
        {
            foreach (var run in runs)
            {
                long done = 0;
                while (done < run.Length)
                {
                    Checkpoint();
                    var tr = targets[ti];
                    long dest = tr.Lcn + toff;
                    long cnt = Math.Min(chunk, Math.Min(run.Length - done, tr.Length - toff));
                    bool fresh = false, suspect = false;
                    var r = _dry ? MoveResult.Ok : MoveWithRetry(f, run.Vcn + done, dest, cnt, out fresh, out suspect);
                    if (r != MoveResult.Ok)
                    {
                        failed = true;
                        // Laufwerk weg: weder die Datei als gesperrt noch das Ziel als belegt merken
                        if (!_dry && !_vol.IsAlive()) { gone = true; break; }
                        // nur den abgelehnten Schritt als belegt merken, nicht den ganzen Zielbereich
                        var step = new LcnRange(dest, cnt);
                        switch (r)
                        {
                            case MoveResult.Locked:
                                locked = true;
                                break;
                            case MoveResult.Failed:
                            {
                                // dauerhafter Fehler: diesen Lauf übergehen; hat sich nur die Datei geändert, hebt der Abgleich das auf. Erst ein Fehler
                                // an einem zweiten Ziel, sonst scheiterte an einer defekten Stelle im freien Platz jede Datei, die dorthin soll
                                int times = _refusals[f] = _refusals.GetValueOrDefault(f) + 1;
                                if (times >= 2) locked = hardFail = true;
                                else { refused = step; refusedBlind = true; }
                                break;
                            }
                            case MoveResult.Gone:
                                deleted = true; // gelöscht: im Abgleich freigeben statt als gesperrt zu führen
                                break;
                            case MoveResult.TargetBusy:
                                refused = step;
                                break;
                            case MoveResult.Refused when !fresh && !_vol.BitmapBlocked && moved == 0:
                                // Ziel laut Belegung frei und nicht gerade erst frei geworden: die Datei selbst lässt sich nicht verschieben.
                                // Das Ziel trotzdem als frisch frei merken: hat es ein anderes Programm gerade frei gemacht, wartet die nächste
                                // Datei dort auf den Prüfpunkt, statt ebenfalls als gesperrt zu gelten (nur bis das Warten einmal vergeblich war)
                                locked = true;
                                lock (_freed)
                                    if (!_notFresh.Any(n => Environment.TickCount64 - n.At <= FreshMs && n.Range.Overlaps(step.Lcn, step.Length)))
                                        _freed.Add((step, Environment.TickCount64, true));
                                break;
                            case MoveResult.Refused:
                            {
                                // ohne Belegungsabfrage (oder nach vergeblichem Warten) ist offen, ob Ziel oder Datei schuld ist: erst
                                // eine Ablehnung an einem zweiten Ziel sperrt die Datei (kostet höchstens einen Schritt Platz, keine Lücke je Phase).
                                // fresh: selbst frei gemachtes Ziel, nur diesmal auslassen; zählt nicht als Ablehnung der Datei
                                if (fresh)
                                {
                                    // nur vermutet frisch und auch nach dem Warten abgelehnt: die Datei ist schuld, und hier wartet keine mehr
                                    if (suspect)
                                    {
                                        locked = true;
                                        lock (_freed)
                                        {
                                            _freed.RemoveAll(e => e.Suspect && e.Range.Overlaps(step.Lcn, step.Length));
                                            _notFresh.Add((step, Environment.TickCount64));
                                        }
                                    }
                                    break;
                                }
                                int times = _refusals[f] = _refusals.GetValueOrDefault(f) + 1;
                                if (times >= 2) locked = true;
                                // laut Belegung frei, und ein Schritt gelang schon: das Ziel ist schuld (etwa gerade erst von einem anderen
                                // Programm frei gemacht); in diesem Lauf meiden, aber nicht als belegt führen
                                else if (!_vol.BitmapBlocked)
                                {
                                    avoid = step;
                                    // der frei gemachte Bereich kann größer sein als ein Schritt: im Rest dieser Lücke wartet der nächste Versuch
                                    // auf den Prüfpunkt, statt die Datei als gesperrt zu führen
                                    long end = tr.Lcn + tr.Length;
                                    lock (_m.Sync)
                                        if (_m.Free.GapAtOrAfter(end) is { } rest && rest.Lcn == end) end += rest.Length;
                                    lock (_freed) _freed.Add((new LcnRange(dest, end - dest), Environment.TickCount64, true));
                                }
                                else { refused = step; refusedBlind = true; }
                                break;
                            }
                        }
                        break;
                    }
                    long vcn = run.Vcn + done;
                    if (pendCount > 0 && vcn == pendVcn + pendCount && dest == pendLcn + pendCount) pendCount += cnt;
                    else
                    {
                        if (pendCount > 0) steps.Add(new Extent(pendVcn, pendLcn, pendCount));
                        (pendVcn, pendCount, pendLcn) = (vcn, cnt, dest);
                    }
                    done += cnt;
                    toff += cnt;
                    moved += cnt;
                    if (toff == tr.Length && ti < targets.Count - 1) { ti++; toff = 0; }
                    _bytesMoved += cnt * _m.Info.ClusterSize;
                    // Zwischenstand für große Dateien, gedrosselt
                    long now = Environment.TickCount64;
                    if (_partProgress && now - lastPart >= 250)
                    {
                        lastPart = now;
                        long part = moved;
                        SetStatus(s => s with { PartDone = part, BytesMoved = _bytesMoved });
                    }
                }
                if (failed) break;
            }
        }
        catch (OperationCanceledException ex)
        {
            cancel = ex;
            failed = true;
        }
        catch (IOException ex) when (ex is not VolumeLostException)
        {
            // z. B. Fehler im Dateisystem bemerkt: wie ein Abbruch erst nach dem Abgleich weitergeben
            cancel = ex;
            failed = true;
        }
        catch (VolumeLostException ex)
        {
            // Laufwerk mitten im Schritt verschwunden: Reservierung trotzdem zurückgeben, dann den Fehler weiterreichen
            lost = ex;
            gone = true;
            failed = true;
        }

        if (pendCount > 0) steps.Add(new Extent(pendVcn, pendLcn, pendCount));
        if (steps.Count > 0)
        {
            steps.Sort((a, b) => a.Vcn.CompareTo(b.Vcn));
            expected = Extents.RemapAll(expected, steps) ?? steps.Aggregate(expected, (x, s) => Extents.Remap(x, s.Vcn, s.Length, s.Lcn) ?? x);
        }

        // 3. Abgleich mit der Wirklichkeit (ist das Laufwerk weg, gilt der Stand nach den bestätigten Schritten)
        Extent[] after = expected;
        List<LcnRange>? refusedUsed = null;
        if (!_dry && !gone)
        {
            try
            {
                // gelöschte Datei: nichts mehr zu öffnen, ihre Cluster sind frei
                after = _vol.QueryExtents(f) ?? (deleted ? [] : expected);
                // abgelehntes Ziel: nur die wirklich belegten Teile (ohne Belegungs-Abfrage den abgelehnten Schritt)
                if (refused is { } rf) refusedUsed = refusedBlind ? [rf] : _vol.UsedIn(rf.Lcn, rf.Length);
            }
            catch (VolumeLostException ex)
            {
                lost = ex;
                gone = true;
            }
        }
        lock (_m.Sync)
        {
            // Reservierung zurückgeben; ApplyNewLayout belegt danach die wirklich genutzten neuen Bereiche
            foreach (var r in targets) _m.Free.Release(r.Lcn, r.Length);
            if (avoid is { } a)
            {
                _m.Free.Occupy(a.Lcn, a.Length);
                _avoided.Add(a);
            }
            // „dauerhaft“ war nur eine geänderte Datei (gekürzt, neu geschrieben): nicht sperren, mit der neuen Lage neu planen
            if (hardFail && !Extents.SameLayout(after, expected)) locked = false;
            var old = f.Extents;
            int pieces = f.Fragments;
            _m.ApplyNewLayout(f, after, oldKind);
            if (failed && moved > 0 && f.Fragments > pieces) _split.Add(f);
            if (!_dry) NoteFreed(old, after);
            if (!failed && countAsMoved)
            {
                _m.SetFlags(f, FileFlags.Moved);
                if (!_dry) MarkedByRun.GetOrCreateValue(_m).Add(f);
            }
        }
        // Ziel von NTFS abgelehnt, obwohl es frei schien: als belegt merken, sonst würde es immer wieder versucht
        if (!gone) BookForeign(refusedUsed);
        _m.Map!.Busy = [];
        if (lost != null) throw lost;
        if (gone) throw Gone();
        if (locked) MarkLocked(f);
        AfterEachMove?.Invoke(f);
        if (cancel != null)
        {
            // wer nach einem Fehler den Stand liest, bekommt auch den angefangenen Schritt
            SetStatus(s => s with { BytesMoved = _bytesMoved });
            ExceptionDispatchInfo.Throw(cancel);
        }
        if (failed) return false;
        if (countAsMoved && _movedThisRun.Add(f)) _filesMoved++;
        // ein früherer Schritt fand keine Lücke, ein späterer hat sie zusammengefügt: nicht mehr „übersprungen“
        if (f.Fragments <= 1) Unskip(f);
        SetStatus(s => s with { FilesMoved = _filesMoved, BytesMoved = _bytesMoved });
        return true;
    }

    /// <summary>Belegte Teile als fremd buchen, nur was das Modell als frei führt (null: nicht abfragbar, nichts buchen).</summary>
    private void BookForeign(List<LcnRange>? used)
    {
        if (used == null || used.Count == 0) return;
        lock (_m.Sync)
            foreach (var u in used) _m.MarkForeign(u);
    }

    // Bereiche, die dieser Lauf gerade frei gemacht hat, mit Zeitpunkt: NTFS gibt sie erst nach dem nächsten Prüfpunkt wieder her
    // Suspect: nicht selbst frei gemacht, nur vermutet (abgelehnt, obwohl laut Belegung frei)
    private readonly List<(LcnRange Range, long At, bool Suspect)> _freed = new();

    // vermutet frische Ziele, an denen das Warten nichts brachte: dort eine Weile nicht noch einmal warten
    private readonly List<(LcnRange Range, long At)> _notFresh = new();

    /// <summary>So lange gilt ein frei gewordener Bereich als „frisch“ (Ablehnungen dort sind dann kein Zeichen für eine gesperrte Datei).</summary>
    private const long FreshMs = 30_000;

    /// <summary>Freier Platz, den NTFS nicht hergab: für diesen Lauf aus den Lücken genommen, am Ende wieder dabei.</summary>
    private readonly List<LcnRange> _avoided = new();

    private void ReleaseAvoided()
    {
        lock (_m.Sync)
            foreach (var r in _avoided)
                foreach (var (part, used) in _m.Bitmap.Runs(r.Lcn, r.Length).ToList())
                {
                    if (used) continue;
                    _m.ReleaseOutsideZone(part);
                }
        _avoided.Clear();
    }

    // je Datei: wie oft NTFS sie ohne erkennbaren Grund abgelehnt hat (Refused)
    private readonly Dictionary<FileItem, int> _refusals = new(ReferenceEqualityComparer.Instance);

    private void NoteFreed(Extent[] before, Extent[] after)
    {
        var freed = Extents.Subtract(Extents.Physical(before), Extents.Physical(after));
        if (freed.Count == 0) return;
        long now = Environment.TickCount64;
        lock (_freed)
        {
            // nach Zeit geordnet: Abgelaufenes steht vorn
            int stale = 0;
            while (stale < _freed.Count && now - _freed[stale].At > FreshMs) stale++;
            if (stale > 0) _freed.RemoveRange(0, stale);
            foreach (var r in freed) _freed.Add((r, now, false));
        }
    }

    private bool RecentlyFreed(long lcn, long count) => RecentlyFreed(lcn, count, out _);

    /// <param name="suspectOnly">nur vermutet frisch (kein selbst frei gemachter Bereich darunter)</param>
    private bool RecentlyFreed(long lcn, long count, out bool suspectOnly)
    {
        long now = Environment.TickCount64;
        bool any = false;
        suspectOnly = true;
        lock (_freed)
        {
            for (int i = _freed.Count - 1; i >= 0; i--)
            {
                var (r, at, s) = _freed[i];
                if (now - at > FreshMs) break;
                if (!r.Overlaps(lcn, count)) continue;
                any = true;
                if (!s) suspectOnly = false;
            }
        }
        if (!any) suspectOnly = false;
        return any;
    }

    /// <summary>
    /// Wartet nur, wo es lohnt: Ziel belegt gemeldet, aber frei (Wettlauf), oder abgelehnt in selbst frei gemachten Clustern
    /// (<paramref name="fresh"/>; NTFS gibt sie erst nach dem nächsten Prüfpunkt her). Eine gesperrte Datei kostet keine Wartezeit.
    /// </summary>
    private MoveResult MoveWithRetry(FileItem f, long vcn, long lcn, long count, out bool fresh, out bool suspect)
    {
        fresh = suspect = false;
        for (int attempt = 0; ; attempt++)
        {
            var r = _vol.Move(f, vcn, lcn, count);
            // Failed: dauerhafter Fehler (z. B. schreibgeschützt), Warten hilft nicht
            if (r is MoveResult.Ok or MoveResult.Locked or MoveResult.Gone or MoveResult.Failed) return r;
            if (r == MoveResult.Refused)
            {
                if (!RecentlyFreed(lcn, count, out suspect)) return r;
                fresh = true;
            }
            if (attempt >= BusyRetries) return r;
            if (r == MoveResult.TargetBusy && !_vol.IsFreeNow(lcn, count)) return r;
            if (BusyWait > TimeSpan.Zero) _ct.WaitHandle.WaitOne(BusyWait);
            Checkpoint();
        }
    }

    /// <summary>Für den Rest des Laufs übergehen; der nächste Lauf versucht sie wieder (vielleicht nur kurz in Benutzung).</summary>
    private void MarkLocked(FileItem f)
    {
        lock (_m.Sync)
        {
            if ((f.Flags & FileFlags.Locked) == 0)
            {
                _m.SetFlags(f, FileFlags.Locked);
                MarkedByRun.GetOrCreateValue(_m).Add(f);
            }
        }
        Skip(f);
    }

    private void Skip(FileItem f)
    {
        if (_skippedThisRun.Add(f)) _filesSkipped++;
    }

    /// <summary>Ein früherer Schritt fand keine Lücke, ein späterer hat sie gelegt: nicht mehr „übersprungen“ (sonst zählte sie doppelt).</summary>
    private void Unskip(FileItem f)
    {
        _noSpace.Remove(f);
        if (_skippedThisRun.Remove(f)) _filesSkipped--;
    }
}
