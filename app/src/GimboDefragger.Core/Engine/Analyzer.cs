using GimboDefragger.Core.Model;
using GimboDefragger.Core.Settings;
using GimboDefragger.Core.Volumes;

namespace GimboDefragger.Core.Engine;

public static class Analyzer
{
    public static VolumeModel Analyze(IVolume volume, AppSettings settings, IProgress<ScanProgress>? progress, CancellationToken ct)
    {
        var model = volume.Scan(progress, ct);
        // was eine Datei belegt, nie als frei führen, auch wenn die Belegung es sagt (nach einem Absturz falsch; oder gerade gelöscht)
        lock (model.Sync)
            foreach (var f in model.Files)
                foreach (var e in f.OtherExtents is { } o ? f.Extents.Concat(o) : f.Extents)
                    if (!e.IsVirtual && e.Length > 0) model.Free.Occupy(e.Lcn, e.Length);
        var boot = volume is WindowsVolume && volume.Info.IsSystem ? Classifier.ReadBootLayout(volume.Info.Root) : null;
        Classifier.Apply(model, settings, boot);
        return model;
    }
}
