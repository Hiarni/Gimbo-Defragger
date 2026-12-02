using System.Diagnostics;
using GimboDefragger.Core.Model;
using GimboDefragger.Core.Settings;
using GimboDefragger.Core.Util;
using GimboDefragger.Core.Volumes;

namespace GimboDefragger.Core.Engine;

/// <summary>
/// Plant und führt das Verschieben aus. Jeder Schritt prüft vorher die Wirklichkeit (Lage der Datei, Ziel wirklich frei)
/// und gleicht danach ab; ändert sich etwas von außen, wird umgeplant statt blind weitergemacht.
/// </summary>
public sealed class DefragEngine
{
    /// <summary>Größe eines Verschiebeschritts (Cluster); dazwischen lässt sich pausieren und abbrechen.</summary>
    public int ChunkClusters { get; set; } = 8192;

    /// <summary>Wartezeit, wenn NTFS frisch freigegebene Cluster noch nicht hergibt.</summary>
    public TimeSpan BusyWait { get; set; } = TimeSpan.FromMilliseconds(400);

    public int BusyRetries { get; set; } = 6;

    private readonly IVolume _vol;
    private readonly VolumeModel _m;
    private readonly AppSettings _s;
    private readonly ManualResetEventSlim _running = new(true);
    private readonly object _statusLock = new();
    private EngineStatus _status = new();
    private readonly Stopwatch _clock = new();
    private CancellationToken _ct;
    private bool _dry;
    private long _filesMoved, _filesSkipped, _bytesMoved, _done;
    private readonly List<string> _notes = new();

    public DefragEngine(IVolume volume, VolumeModel model, AppSettings settings)
    {
        _vol = volume;
        _m = model;
        _s = settings;
    }

    public event Action<string>? Log;

    /// <summary>Für Tests: nach jedem Verschiebeversuch.</summary>
    internal Action<FileItem>? AfterEachMove { get; set; }

    public EngineStatus Status
    {
        get { lock (_statusLock) return _status with { Elapsed = _clock.Elapsed, Paused = !_running.IsSet }; }
    }

    public bool IsPaused => !_running.IsSet;

    public void Pause() => _running.Reset();

    public void Resume() => _running.Set();

    private void SetStatus(Func<EngineStatus, EngineStatus> f)
    {
        lock (_statusLock) _status = f(_status);
    }

    private void Note(string text)
    {
        _notes.Add(text);
        Log?.Invoke(text);
    }

    // ================= Ablauf =================

    /// <summary>Mit niedriger Ein-/Ausgabe-Priorität arbeiten (Windows-Hintergrundmodus des Threads): andere Programme merken kaum etwas.</summary>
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
        _clock.Restart();
        var before = _m.ComputeStats();
        bool ssd = _vol.Info.Media == MediaKind.Ssd;
        var phases = new List<(string Name, Action Work)>();

        switch (job)
        {
            case JobKind.Defragment:
                phases.Add((L.T("Defragmentieren", "Defragmenting"), () => Defragment(ssd ? Math.Max(2, _s.SsdMinFragments) : 2)));
                break;
            case JobKind.Optimize:
                phases.Add((L.T("Defragmentieren", "Defragmenting"), () => Defragment(2)));
                if (_s.HddLargeToEnd) phases.Add((L.T("Große Dateien nach hinten", "Large files to the end"), LargeToEnd));
                if (_s.HddBootFilesFront) phases.Add((L.T("Start- und Ordnerdaten nach vorn", "Boot files and folders to the front"), HotToFront));
                if (_s.HddConsolidate) phases.Add((L.T("Lücken schließen", "Closing gaps"), Consolidate));
                phases.Add((L.T("Nacharbeit", "Final pass"), () => Defragment(2)));
                break;
            case JobKind.BootOptimize:
                phases.Add((L.T("Startdateien nach vorn", "Boot files to the front"), BootFront));
                break;
            case JobKind.Consolidate:
                phases.Add((L.T("Lücken schließen", "Closing gaps"), Consolidate));
                break;
            case JobKind.MftOptimize:
                phases.Add((L.T("MFT zusammenfügen", "Joining the MFT"), MftJoin));
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(job));
        }

        SetStatus(_ => new EngineStatus { Job = job, Running = true, PhaseCount = phases.Count });
        bool cancelled = false;
        try
        {
            for (int i = 0; i < phases.Count; i++)
            {
                ct.ThrowIfCancellationRequested();
                int idx = i;
                SetStatus(s => s with { Phase = phases[idx].Name, PhaseIndex = idx, Done = 0, Total = 0 });
                Log?.Invoke(phases[i].Name);
                phases[i].Work();
            }
        }
        catch (OperationCanceledException)
        {
            cancelled = true;
        }
        finally
        {
            _m.Map!.Busy = [];
            _clock.Stop();
            SetStatus(s => s with { Running = false, CurrentFile = "", PhaseIndex = phases.Count, Done = 0, Total = 0 });
        }

        var after = _m.ComputeStats();
        return new RunReport
        {
            Job = job,
            Cancelled = cancelled,
            DryRun = _dry,
            FilesMoved = _filesMoved,
            FilesSkipped = _filesSkipped,
            BytesMoved = _bytesMoved,
            FragmentedBefore = before.FragmentedFiles,
            FragmentedAfter = after.FragmentedFiles,
            FragmentationBefore = before.Fragmentation,
            FragmentationAfter = after.Fragmentation,
            GapsBefore = before.FreeGaps,
            GapsAfter = after.FreeGaps,
            Duration = _clock.Elapsed,
            Notes = _notes.ToList(),
        };
    }

    private void Checkpoint()
    {
        _ct.ThrowIfCancellationRequested();
        if (!_running.IsSet)
        {
            _running.Wait(_ct);
        }
    }

    private void BeginPhase(long total) => SetStatus(s => s with { Done = 0, Total = Math.Max(1, total) });

    private void Advance(long clusters)
    {
        _done += clusters;
        SetStatus(s => s with { Done = Math.Min(s.Total, s.Done + clusters), FilesMoved = _filesMoved, FilesSkipped = _filesSkipped, BytesMoved = _bytesMoved });
    }

    // ================= Schritte =================

    /// <summary>Fügt fragmentierte Dateien zusammen (bei SSDs nur stark zersplitterte).</summary>
    private void Defragment(int minFragments)
    {
        List<FileItem> list;
        lock (_m.Sync)
            list = _m.Files.Where(f => f.Fragments >= minFragments && f.Movable)
                .OrderByDescending(f => f.Fragments).ThenBy(f => f.Clusters).ToList();
        BeginPhase(list.Sum(f => f.Clusters));
        int noSpace = 0;
        foreach (var f in list)
        {
            Checkpoint();
            long n = f.Clusters;
            if (f.Fragments < minFragments || !f.Movable) { Advance(n); continue; }

            bool ok = false;
            // 1. Am Ort verlängern: hinter dem ersten Stück ist genug frei für den Rest
            var first = f.Extents.FirstOrDefault(e => !e.IsVirtual && e.Length > 0);
            long rest = n - first.Length;
            bool inPlace;
            lock (_m.Sync) inPlace = first.Length > 0 && rest > 0 && _m.Free.IsFree(first.End, rest);
            if (inPlace) ok = MoveFile(f, first.End, keepFirst: true);

            // 2. Sonst als Ganzes in die erste passende Lücke (vorne = schneller bei HDDs)
            if (!ok)
            {
                long target;
                lock (_m.Sync) target = _m.Free.FirstFit(n);
                if (target >= 0) ok = MoveFile(f, target);
                else noSpace++;
            }
            if (!ok && f.Fragments > 1) _filesSkipped++;
            Advance(n);
        }
        if (noSpace > 0)
            Note(L.T($"{noSpace} Dateien: keine zusammenhängende freie Lücke, die groß genug ist", $"{noSpace} files: no contiguous free gap large enough"));
    }

    /// <summary>Bereich am Ende für große, selten genutzte Dateien.</summary>
    private long _backStart = long.MaxValue;

    /// <summary>HDD: große, lange nicht geänderte Dateien ans Ende (innen = langsam, stört dort nicht).</summary>
    private void LargeToEnd()
    {
        List<FileItem> cold;
        long used;
        lock (_m.Sync)
        {
            cold = _m.Files.Where(f => f.Movable && !f.IsDirectory && f.Fragments <= 1 && Classifier.IsCold(f, _s))
                .OrderByDescending(f => f.Clusters).ToList();
            used = _m.Files.Where(f => f.Movable).Sum(f => f.Clusters);
        }
        long sum = cold.Sum(f => f.Clusters);
        if (sum == 0) return;
        // Datenlaufwerk, das fast nur aus großen Dateien besteht: nichts umschichten (brächte nur Schreiblast)
        if (sum > used * 6 / 10)
        {
            Note(L.T("Große Dateien bleiben, wo sie sind: Das Laufwerk besteht überwiegend aus ihnen.", "Large files stay where they are: they make up most of this drive."));
            return;
        }
        long slack = Math.Max(_m.TotalClusters / 200, 1);
        _backStart = Math.Max(0, _m.TotalClusters - sum - slack);
        var todo = cold.Where(f => f.FirstLcn < _backStart).ToList();
        BeginPhase(todo.Sum(f => f.Clusters));
        foreach (var f in todo)
        {
            Checkpoint();
            long target;
            lock (_m.Sync) target = _m.Free.LastFit(f.Clusters, Math.Max(_backStart, f.FirstLcn + 1));
            if (target >= 0) MoveFile(f, target);
            Advance(f.Clusters);
        }
    }

    /// <summary>HDD: Startdateien (in Ladereihenfolge) und Ordner nach vorn in die schnellste Zone.</summary>
    /// <summary>
    /// Boot-Optimierung: Dateien aus dem Start-Layout von Windows (Prefetch\Layout.ini) in Ladereihenfolge nach vorn,
    /// jede zusammenhängend. So liest eine HDD beim Start fast ohne Sprünge.
    /// </summary>
    private void BootFront()
    {
        List<FileItem> boot;
        lock (_m.Sync)
            boot = _m.Files.Where(f => (f.Flags & FileFlags.Boot) != 0 && f.Movable).ToList();
        if (boot.Count == 0)
        {
            Note(L.T("Keine Startdateien gefunden (nur auf dem Windows-Laufwerk, Layout entsteht nach einigen Starts).", "No boot files found (only on the Windows drive; the layout appears after a few starts)."));
            return;
        }
        var order = BootOrder ?? [];
        int Rank(FileItem f)
        {
            int i = order.FindIndex(p => p.Equals(_m.PathOf(f), StringComparison.OrdinalIgnoreCase));
            return i < 0 ? int.MaxValue : i;
        }
        boot = boot.OrderBy(Rank).ToList();
        BeginPhase(boot.Sum(f => f.Clusters));
        long cursor = 0;
        foreach (var f in boot)
        {
            Checkpoint();
            long target;
            lock (_m.Sync) target = _m.Free.FirstFit(f.Clusters, cursor);
            // nur nach vorn oder zum Zusammenfügen, nie nach hinten
            if (target >= 0 && (target < f.FirstLcn || f.Fragments > 1))
            {
                if (MoveFile(f, target)) cursor = target + f.Clusters;
            }
            Advance(f.Clusters);
        }
    }

    /// <summary>Reihenfolge der Startdateien laut Windows (Pfade), für die Boot-Optimierung.</summary>
    public List<string>? BootOrder { get; set; }

    /// <summary>
    /// MFT zusammenfügen: alle Teile hinter das erste Stück (oder in eine passende Lücke). Das erste Stück bleibt,
    /// wo NTFS es angelegt hat. Verweigert Windows das Verschieben, bleibt die MFT unverändert.
    /// </summary>
    private void MftJoin()
    {
        FileItem? mft;
        lock (_m.Sync) mft = _m.Files.FirstOrDefault(f => (f.Flags & FileFlags.Mft) != 0);
        if (mft == null || mft.Fragments <= 1)
        {
            Note(L.T("Die MFT liegt bereits in einem Stück.", "The MFT is already in one piece."));
            return;
        }
        var parts = mft.Extents.Where(e => !e.IsVirtual && e.Length > 0).ToList();
        int before = parts.Count;
        long rest = parts.Skip(1).Sum(e => e.Length);
        BeginPhase(rest);

        // Ziel ist direkt hinter dem ersten Stück: Dort liegt meist die MFT-Reserve, die das Modell nicht als frei
        // führt. Deshalb die echte Belegung fragen; frisch freigegebene Cluster gibt NTFS erst nach dem nächsten
        // Sicherungspunkt frei, darum einige Sekunden nachfragen.
        long target = parts[0].End;
        bool inPlace = false;
        for (int i = 0; i < (_dry ? 1 : 12) && !inPlace; i++)
        {
            if (i > 0) { Checkpoint(); Thread.Sleep(500); }
            lock (_m.Sync) inPlace = _m.Free.IsFree(target, rest);
            if (!inPlace && !_dry && _vol.IsFreeNow(target, rest))
            {
                lock (_m.Sync) _m.Free.Release(target, rest);
                inPlace = true;
            }
        }
        if (!inPlace)
        {
            // Sonst alle übrigen Teile gemeinsam in eine Lücke: aus vielen Teilen werden zwei. Bei schon zwei Teilen bringt das nichts.
            if (before <= 2)
            {
                Note(L.T("Direkt hinter der MFT ist kein Platz frei, sie bleibt in zwei Teilen.", "There is no free space right behind the MFT, it stays in two pieces."));
                Advance(rest);
                return;
            }
            lock (_m.Sync) target = _m.Free.FirstFit(rest);
            if (target < 0)
            {
                Note(L.T("Für die MFT gibt es keine ausreichend große freie Lücke.", "There is no free gap large enough for the MFT."));
                Advance(rest);
                return;
            }
        }
        bool ok = MoveFile(mft, target, keepFirst: true, allowSystem: true);
        int after = Extents.CountFragments(mft.Extents);
        Note(!ok
            ? L.T("Windows erlaubt das Verschieben der MFT hier nicht.", "Windows does not allow moving the MFT here.")
            : after <= 1
                ? L.T($"MFT von {before} Teilen auf ein Stück zusammengefügt.", $"MFT joined from {before} pieces into one.")
                : L.T($"MFT von {before} auf {after} Teile verringert.", $"MFT reduced from {before} to {after} pieces."));
        Advance(rest);
    }

    private void HotToFront()
    {
        List<FileItem> hot;
        long movableUsed;
        lock (_m.Sync)
        {
            hot = _m.Files.Where(f => f.Movable && ((f.Flags & FileFlags.Boot) != 0 || f.IsDirectory)).ToList();
            movableUsed = _m.Files.Where(f => f.Movable).Sum(f => f.Clusters);
        }
        if (hot.Count == 0) return;
        // schon vorne (im ersten Zehntel der Daten): bleibt
        long frontEnd = Math.Max(movableUsed / 10, hot.Sum(f => f.Clusters) * 2);
        var todo = hot.Where(f => f.FirstLcn > frontEnd)
            .OrderBy(f => (f.Flags & FileFlags.Boot) != 0 ? 0 : 1)
            .ThenBy(f => _m.PathOf(f), StringComparer.OrdinalIgnoreCase).ToList();
        BeginPhase(todo.Sum(f => f.Clusters));
        foreach (var f in todo)
        {
            Checkpoint();
            long target;
            lock (_m.Sync) target = _m.Free.FirstFit(f.Clusters, 0, f.FirstLcn);
            if (target >= 0) MoveFile(f, target);
            Advance(f.Clusters);
        }
    }

    private readonly record struct SizeKey(long Clusters, long Lcn, ulong Key);

    /// <summary>
    /// HDD: Lücken von vorne nach hinten schließen. In jede Lücke kommt die größte passende Datei von weiter hinten;
    /// passt keine, weicht die Datei direkt hinter der Lücke kurz nach hinten aus, damit die Lücke wächst.
    /// Ergebnis: Daten am Stück vorne, freier Platz am Stück dahinter.
    /// </summary>
    private void Consolidate()
    {
        long limit = Math.Min(_backStart, _m.TotalClusters);
        long maxEvict = Math.Max(1, (long)_s.ConsolidateMoveMaxMb * 1024 * 1024 / _m.Info.ClusterSize);
        var bySize = new SortedSet<SizeKey>(Comparer<SizeKey>.Create((a, b) =>
        {
            int c = a.Clusters.CompareTo(b.Clusters);
            if (c != 0) return c;
            c = b.Lcn.CompareTo(a.Lcn); // gleich groß: die weiter hinten zuerst
            return c != 0 ? c : a.Key.CompareTo(b.Key);
        }));
        var byKey = new Dictionary<ulong, FileItem>();
        var byStart = new Dictionary<long, FileItem>();
        ulong nextKey = 1;
        var keyOf = new Dictionary<FileItem, ulong>(ReferenceEqualityComparer.Instance);

        bool Candidate(FileItem f) => f.Movable && f.Fragments == 1 && f.FirstLcn < limit
            && !(_backStart != long.MaxValue && Classifier.IsCold(f, _s));

        void AddIdx(FileItem f)
        {
            if (!Candidate(f)) return;
            var k = nextKey++;
            keyOf[f] = k;
            byKey[k] = f;
            bySize.Add(new SizeKey(f.Clusters, f.FirstLcn, k));
            byStart[f.FirstLcn] = f;
        }

        void RemoveIdx(FileItem f, long oldLcn)
        {
            if (!keyOf.Remove(f, out var k)) return;
            byKey.Remove(k);
            bySize.Remove(new SizeKey(f.Clusters, oldLcn, k));
            if (byStart.TryGetValue(oldLcn, out var s) && ReferenceEquals(s, f)) byStart.Remove(oldLcn);
        }

        lock (_m.Sync)
            foreach (var f in _m.Files) AddIdx(f);

        long firstGap;
        lock (_m.Sync) firstGap = _m.Free.GapAtOrAfter(0)?.Lcn ?? limit;
        BeginPhase(Math.Max(1, limit - firstGap));
        long cursor = 0, evictions = 0, evictBudget = Math.Max(100, byKey.Count * 2L);
        long lastReported = firstGap;
        int stuck = 0;
        while (true)
        {
            Checkpoint();
            LcnRange? g;
            lock (_m.Sync) g = _m.Free.GapAtOrAfter(cursor);
            if (g is not { } gap || gap.Lcn >= limit) break;
            if (gap.Lcn > lastReported) { Advance(gap.Lcn - lastReported); lastReported = gap.Lcn; }
            long len = Math.Min(gap.Length, limit - gap.Lcn);

            // größte Datei hinter der Lücke, die hineinpasst
            FileItem? pick = null;
            foreach (var k in bySize.GetViewBetween(new SizeKey(1, long.MaxValue, 0), new SizeKey(len, long.MinValue, ulong.MaxValue)).Reverse())
            {
                var f = byKey[k.Key];
                if (f.FirstLcn > gap.Lcn && f.Fragments == 1 && f.Movable) { pick = f; break; }
            }
            if (pick != null)
            {
                long old = pick.FirstLcn;
                RemoveIdx(pick, old);
                if (!MoveFile(pick, gap.Lcn))
                {
                    // nicht verschiebbar: bleibt draußen; die Lücke wird im nächsten Durchgang neu bewertet
                    if (++stuck > 50) { cursor = gap.End; stuck = 0; }
                }
                else stuck = 0;
                continue;
            }

            // nichts passt: Datei direkt hinter der Lücke nach hinten ausweichen lassen
            FileItem? next = null;
            if (byStart.TryGetValue(gap.End, out var nf) && keyOf.ContainsKey(nf) && nf.FirstLcn == gap.End) next = nf;
            if (next != null && next.Clusters <= maxEvict && evictions < evictBudget)
            {
                long target;
                lock (_m.Sync) target = _m.Free.LastFit(next.Clusters, next.FirstLcn + next.Clusters);
                if (target >= 0 && target + next.Clusters <= limit)
                {
                    long old = next.FirstLcn;
                    RemoveIdx(next, old);
                    evictions++;
                    bool moved = MoveFile(next, target, countAsMoved: false);
                    AddIdx(next);
                    if (moved) continue;
                }
            }
            cursor = gap.End;
        }
        if (limit > lastReported) Advance(limit - lastReported);
    }

    // ================= Verschieben einer Datei =================

    /// <summary>
    /// Verschiebt die Datei zusammenhängend nach target (bei keepFirst bleibt das erste Stück liegen und der Rest kommt direkt dahinter).
    /// true, wenn die Datei danach so liegt wie geplant.
    /// </summary>
    private bool MoveFile(FileItem f, long target, bool keepFirst = false, bool countAsMoved = true, bool allowSystem = false)
    {
        Checkpoint();
        if (!f.Movable && !(allowSystem && (f.Flags & FileFlags.Mft) != 0 && (f.Flags & FileFlags.Locked) == 0)) return false;
        string name = f.Name;
        SetStatus(s => s with { CurrentFile = _m.PathOf(f) });

        // 1. Wirklichkeit prüfen
        if (!_dry)
        {
            var fresh = _vol.QueryExtents(f);
            if (fresh == null) { MarkLocked(f); return false; }
            if (!Extents.SameLayout(fresh, f.Extents))
            {
                lock (_m.Sync) _m.ApplyNewLayout(f, fresh, f.Kind);
                return false; // geändert: der Aufrufer bewertet neu
            }
        }

        var parts = f.Extents.Where(e => !e.IsVirtual && e.Length > 0).ToList();
        if (keepFirst && parts.Count > 0) parts.RemoveAt(0);
        long n = parts.Sum(e => e.Length);
        if (n == 0) return true;

        lock (_m.Sync)
        {
            if (!_m.Free.IsFree(target, n)) return false;
        }
        if (!_dry && !_vol.IsFreeNow(target, n))
        {
            // Windows oder ein anderes Programm hat dort inzwischen geschrieben
            lock (_m.Sync) _m.MarkForeign(new LcnRange(target, n));
            return false;
        }

        lock (_m.Sync) _m.Free.Allocate(target, n);
        var oldKind = f.Kind;
        var busy = Extents.Physical(f.Extents);
        busy.Add(new LcnRange(target, n));
        _m.Map!.Busy = busy.ToArray();

        // 2. In Schritten verschieben (Abbruch zwischen zwei Schritten ist sicher, danach wird trotzdem abgeglichen)
        long dest = target;
        bool failed = false;
        OperationCanceledException? cancel = null;
        var expected = f.Extents;
        bool locked = false;
        bool refused = false;
        try
        {
            foreach (var part in parts)
            {
                long done = 0;
                while (done < part.Length)
                {
                    Checkpoint();
                    long cnt = Math.Min(ChunkClusters, part.Length - done);
                    var r = _dry ? MoveResult.Ok : MoveWithRetry(f, part.Vcn + done, dest, cnt);
                    if (r != MoveResult.Ok)
                    {
                        failed = true;
                        locked = r is MoveResult.Locked or MoveResult.Gone;
                        refused = r == MoveResult.TargetBusy && dest == target;
                        break;
                    }
                    expected = Extents.Remap(expected, part.Vcn + done, cnt, dest) ?? expected;
                    done += cnt;
                    dest += cnt;
                    _bytesMoved += cnt * _m.Info.ClusterSize;
                }
                if (failed) break;
            }
        }
        catch (OperationCanceledException ex)
        {
            cancel = ex;
            failed = true;
        }

        // 3. Abgleich mit der Wirklichkeit
        var after = _dry ? expected : (_vol.QueryExtents(f) ?? expected);
        lock (_m.Sync)
        {
            _m.Free.Release(target, n);
            // Reservierung nur für Teile zurückgeben, die nicht genutzt wurden: ApplyNewLayout belegt die echten neuen Bereiche
            _m.ApplyNewLayout(f, after, oldKind);
            if (!failed && countAsMoved) _m.SetFlags(f, FileFlags.Moved);
            // Ziel von NTFS abgelehnt, obwohl es frei schien: als belegt merken, sonst würde es immer wieder versucht
            if (refused && _m.Free.IsFree(target, n)) _m.MarkForeign(new LcnRange(target, n));
        }
        _m.Map!.Busy = [];
        if (locked) MarkLocked(f);
        AfterEachMove?.Invoke(f);
        if (cancel != null) throw cancel;
        if (failed)
        {
            Log?.Invoke(L.T($"Übersprungen: {name}", $"Skipped: {name}"));
            return false;
        }
        if (countAsMoved) _filesMoved++;
        SetStatus(s => s with { FilesMoved = _filesMoved, BytesMoved = _bytesMoved });
        return true;
    }

    private MoveResult MoveWithRetry(FileItem f, long vcn, long lcn, long count)
    {
        for (int attempt = 0; ; attempt++)
        {
            var r = _vol.Move(f, vcn, lcn, count);
            if (r is MoveResult.Ok or MoveResult.Locked or MoveResult.Gone) return r;
            if (attempt >= BusyRetries) return r;
            // Frisch freigegebene Cluster gibt NTFS erst nach dem nächsten Prüfpunkt her: kurz warten
            if (r == MoveResult.TargetBusy && !_vol.IsFreeNow(lcn, count)) return r;
            if (BusyWait > TimeSpan.Zero) _ct.WaitHandle.WaitOne(BusyWait);
            Checkpoint();
        }
    }

    private void MarkLocked(FileItem f)
    {
        lock (_m.Sync) _m.SetFlags(f, FileFlags.Locked);
        _filesSkipped++;
    }
}
