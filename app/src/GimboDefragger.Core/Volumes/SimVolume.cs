using GimboDefragger.Core.Model;

namespace GimboDefragger.Core.Volumes;

/// <summary>
/// Simuliertes Laufwerk, das beim Verschieben wie NTFS reagiert (Ziel muss frei sein, frisch Freigegebenes erst nach einem
/// Prüfpunkt, MFT-Reserve tabu, gesperrte Dateien bleiben); für Tests, Vorführung und Screenshots.
/// </summary>
public sealed class SimVolume : IVolume
{
    internal sealed class SimFile
    {
        public required FileItem Template;
        public Extent[] Extents = [];
        public bool Locked;
    }

    private readonly Dictionary<ulong, SimFile> _files = new();
    private readonly ClusterBitmap _bitmap;
    private readonly List<LcnRange> _pendingFree = new();
    private int _movesSinceCheckpoint;
    private readonly object _sync = new();

    public SimVolume(VolumeInfo info)
    {
        Info = info;
        _bitmap = new ClusterBitmap(info.TotalClusters);
    }

    public VolumeInfo Info { get; private set; }

    /// <summary>Nach so vielen Verschiebungen werden frisch freigegebene Cluster wieder nutzbar (0 = sofort).</summary>
    public int CheckpointEvery { get; set; } = 3;

    /// <summary>Simulierte Schreibgeschwindigkeit in Bytes/s für die Vorführung (0 = ohne Wartezeit).</summary>
    public double BytesPerSecond { get; set; }

    public long MoveCalls { get; private set; }

    private readonly Dictionary<ulong, int> _callsOf = new();

    /// <summary>Tests: wie oft die Datei verschoben werden sollte (auch abgelehnte Versuche).</summary>
    public int MoveCallsOf(FileItem file) { lock (_sync) return _callsOf.GetValueOrDefault(file.Id); }

    /// <summary>Tests: „abgezogen“; Lage, Belegung und Verschieben enden wie bei WindowsVolume mit <see cref="VolumeLostException"/>.</summary>
    public bool Gone { get; set; }

    public bool IsAlive() => !Gone;

    /// <summary>
    /// Tests: frisch freigegebene Ziele wie NTFS mit ERROR_ACCESS_DENIED ablehnen (Belegung meldet sie frei), zugeordnet über
    /// <see cref="WindowsVolume.MapMoveError"/>; sonst TargetBusy.
    /// </summary>
    public bool WindowsErrors { get; set; }

    /// <summary>
    /// Tests: wie mit Xbox-Spielefilter; Belegung meldet alles frei, Ablehnung erst beim Verschieben als <see cref="MoveResult.Refused"/>
    /// (belegtes Ziel, frisch freigegebenes Ziel und gesperrte Datei sehen gleich aus).
    /// </summary>
    public bool BitmapBlocked { get; set; }

    public bool IsDirty { get; set; }

    /// <summary>Ablehnung wie bei NTFS (ERROR_ACCESS_DENIED), zugeordnet wie beim echten Laufwerk.</summary>
    private MoveResult Denied(long lcn, long count) => WindowsVolume.MapMoveError(Native.ERROR_ACCESS_DENIED, BitmapBlocked, () => _bitmap.IsFree(lcn, count));

    private void ThrowIfGone()
    {
        if (Gone) throw new VolumeLostException();
    }

    /// <summary>Erlaubt das Verschieben der MFT (wie NTFS ab Windows 7, außer dem ersten Stück); sonst verweigert.</summary>
    public bool AllowMftMove { get; set; }

    public long ClustersMoved { get; private set; }

    /// <summary>Wird vor jedem Verschieben aufgerufen (Tests: Datei "von außen" ändern).</summary>
    public Action<SimVolume>? BeforeMove { get; set; }

    public LcnRange MftZone => Info.MftZoneStart >= 0 ? new LcnRange(Info.MftZoneStart, Info.MftZoneEnd - Info.MftZoneStart) : default;

    internal IEnumerable<SimFile> AllFiles => _files.Values;

    internal ClusterBitmap Bitmap => _bitmap;

    /// <summary>Legt eine Datei an der angegebenen Lage an (Cluster müssen frei sein).</summary>
    public FileItem AddFile(FileItem template, Extent[] extents, bool locked = false)
    {
        foreach (var e in extents)
        {
            if (e.IsVirtual) continue;
            if (_bitmap.CountUsed(e.Lcn, e.Length) != 0) throw new InvalidOperationException($"Cluster {e.Lcn}+{e.Length} sind schon belegt ({template.Name})");
            _bitmap.Set(e.Lcn, e.Length, true);
        }
        _files[template.Id] = new SimFile { Template = template, Extents = extents, Locked = locked };
        return template;
    }

    /// <summary>Belegt Cluster ohne Datei (Bootsektor, unbekannte Systembereiche).</summary>
    public void Reserve(long lcn, long count)
    {
        _reserved.Add(new LcnRange(lcn, count));
        _bitmap.Set(lcn, count, true);
    }

    public void RemoveFile(ulong id)
    {
        if (_files.Remove(id, out var f))
            foreach (var e in f.Extents)
                if (!e.IsVirtual) _bitmap.Set(e.Lcn, e.Length, false);
    }

    /// <summary>Tests: ein anderes Programm löscht die Datei; ihre Cluster gelten bis zum nächsten Prüfpunkt als frisch frei.</summary>
    public void DeleteLikeOtherProgram(ulong id)
    {
        lock (_sync)
        {
            if (!_files.Remove(id, out var f)) return;
            foreach (var e in f.Extents)
                if (!e.IsVirtual)
                {
                    _bitmap.Set(e.Lcn, e.Length, false);
                    _pendingFree.Add(new LcnRange(e.Lcn, e.Length));
                }
            _movesSinceCheckpoint = 0;
        }
    }

    /// <summary>Ändert die Lage einer Datei an der Engine vorbei (wie ein anderes Programm).</summary>
    public void Relocate(ulong id, Extent[] extents)
    {
        var f = _files[id];
        foreach (var e in f.Extents) if (!e.IsVirtual) _bitmap.Set(e.Lcn, e.Length, false);
        foreach (var e in extents) if (!e.IsVirtual) _bitmap.Set(e.Lcn, e.Length, true);
        f.Extents = extents;
    }

    public Extent[] TruthOf(ulong id) => _files[id].Extents;

    public void FinishSetup()
    {
        Info = Info with { FreeBytes = _bitmap.FreeClusters * Info.ClusterSize };
    }

    public ClusterBitmap ReadBitmap(CancellationToken ct)
    {
        ThrowIfGone();
        lock (_sync) return _bitmap.Clone();
    }

    public bool IsFreeNow(long lcn, long count)
    {
        ThrowIfGone();
        if (BitmapBlocked) return true;
        lock (_sync) return _bitmap.IsFree(lcn, count);
    }

    public List<LcnRange>? UsedIn(long lcn, long count)
    {
        ThrowIfGone();
        if (BitmapBlocked) return null;
        lock (_sync)
        {
            if (lcn < 0 || count <= 0 || lcn + count > _bitmap.Length) return null;
            return _bitmap.Runs(lcn, count).Where(x => x.Used).Select(x => x.Range).ToList();
        }
    }

    public VolumeModel Scan(IProgress<ScanProgress>? progress, CancellationToken ct)
    {
        lock (_sync)
        {
            var files = new List<FileItem>(_files.Count);
            long i = 0;
            foreach (var sf in _files.Values)
            {
                ct.ThrowIfCancellationRequested();
                var t = sf.Template;
                var f = new FileItem
                {
                    Id = t.Id,
                    ParentId = t.ParentId,
                    Name = t.Name,
                    Path = t.Path,
                    OtherNames = t.OtherNames,
                    Size = t.Size,
                    Modified = t.Modified,
                    Flags = t.Flags & ~(FileFlags.Moved | FileFlags.Locked),
                    Extents = (Extent[])sf.Extents.Clone(),
                    OtherExtents = t.OtherExtents,
                };
                f.Update();
                files.Add(f);
                if (++i % 5000 == 0) progress?.Report(new ScanProgress(i, _files.Count));
            }
            var model = new VolumeModel(Info, ReadBitmap(ct), files, MftZone) { ScanMethod = "Simulation" };
            return model;
        }
    }

    public Extent[]? QueryExtents(FileItem file)
    {
        ThrowIfGone();
        if (QueryFails?.Invoke(file) == true) return null;
        lock (_sync) return _files.TryGetValue(file.Id, out var f) ? (Extent[])f.Extents.Clone() : []; // unbekannt = gelöscht
    }

    /// <summary>Tests: die Lage-Abfrage scheitert (Windows: Datei nicht zu öffnen, etwa ohne Datei-ID nach dem Löschen).</summary>
    public Func<FileItem, bool>? QueryFails { get; set; }

    public MoveResult Move(FileItem file, long vcn, long lcn, long count)
    {
        BeforeMove?.Invoke(this);
        ThrowIfGone();
        double wait = 0;
        lock (_sync)
        {
            MoveCalls++;
            _callsOf[file.Id] = _callsOf.GetValueOrDefault(file.Id) + 1;
            // Prüfpunkt: wie bei NTFS nach einiger Zeit, hier nach einigen Aufrufen (auch fehlgeschlagenen)
            if (CheckpointEvery > 0 && ++_movesSinceCheckpoint > CheckpointEvery)
            {
                _pendingFree.Clear();
                _movesSinceCheckpoint = 0;
            }
            if (!_files.TryGetValue(file.Id, out var f)) return MoveResult.Gone;
            bool isMft = (f.Template.Flags & FileFlags.Mft) != 0;
            // gesperrte Datei: im Windows-Modus verweigert NTFS wie bei EFS ohne Zugriff (der Grund steht nicht im Fehler)
            if (f.Locked) return WindowsErrors || BitmapBlocked ? Denied(lcn, count) : MoveResult.Locked;
            if ((f.Template.Flags & FileFlags.Metafile) != 0 || (isMft && (!AllowMftMove || vcn == 0))) return MoveResult.Locked;
            if (lcn < 0 || lcn + count > _bitmap.Length) return MoveResult.Failed;
            var zone = MftZone;
            if (!isMft && zone.Length > 0 && zone.Overlaps(lcn, count)) return BitmapBlocked ? MoveResult.Refused : MoveResult.TargetBusy;
            if (!_bitmap.IsFree(lcn, count)) return BitmapBlocked ? MoveResult.Refused : MoveResult.TargetBusy;
            foreach (var p in _pendingFree)
                if (p.Overlaps(lcn, count))
                    return WindowsErrors || BitmapBlocked ? Denied(lcn, count) : MoveResult.TargetBusy;
            var remapped = Extents.Remap(f.Extents, vcn, count, lcn);
            if (remapped == null) return MoveResult.Failed;

            var oldR = Extents.Physical(f.Extents);
            var newR = Extents.Physical(remapped);
            foreach (var r in Extents.Subtract(oldR, newR))
            {
                _bitmap.Set(r.Lcn, r.Length, false);
                if (CheckpointEvery > 0) _pendingFree.Add(r);
            }
            _bitmap.Set(lcn, count, true);
            f.Extents = remapped;
            ClustersMoved += count;
            if (BytesPerSecond > 0) wait = count * Info.ClusterSize / BytesPerSecond;
        }
        if (wait > 0) Thread.Sleep(TimeSpan.FromSeconds(Math.Min(wait, 2)));
        return MoveResult.Ok;
    }

    /// <summary>Prüft, dass sich keine Dateien überschneiden und die Belegung genau der Dateien entspricht.</summary>
    public string? Verify()
    {
        lock (_sync)
        {
            var check = new ClusterBitmap(_bitmap.Length);
            foreach (var r in _reserved) check.Set(r.Lcn, r.Length, true);
            foreach (var f in _files.Values)
            {
                foreach (var e in f.Extents)
                {
                    if (e.IsVirtual) continue;
                    if (check.CountUsed(e.Lcn, e.Length) != 0) return $"Überschneidung bei {f.Template.Name} ({e.Lcn}+{e.Length})";
                    check.Set(e.Lcn, e.Length, true);
                }
            }
            for (long i = 0; i < _bitmap.Length; i++)
                if (check[i] != _bitmap[i]) return $"Belegung weicht ab bei Cluster {i}";
            return null;
        }
    }

    private readonly List<LcnRange> _reserved = new();

    public void Dispose()
    {
    }
}
