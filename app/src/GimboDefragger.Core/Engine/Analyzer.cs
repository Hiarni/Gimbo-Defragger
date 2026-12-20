using GimboDefragger.Core.Model;
using GimboDefragger.Core.Settings;
using GimboDefragger.Core.Volumes;

namespace GimboDefragger.Core.Engine;

public static class Analyzer
{
    /// <summary>Liest das Laufwerk ein und ordnet die Dateien ein.</summary>
    public static VolumeModel Analyze(IVolume volume, AppSettings settings, IProgress<ScanProgress>? progress, CancellationToken ct)
    {
        var model = volume.Scan(progress, ct);
        var boot = volume is WindowsVolume && volume.Info.IsSystem ? Classifier.ReadBootLayout(volume.Info.Root) : null;
        Classifier.Apply(model, settings, boot);
        return model;
    }
}
