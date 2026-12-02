using System.Diagnostics;
using GimboDefragger.Core.Model;
using GimboDefragger.Core.Settings;
using GimboDefragger.Core.Volumes;

namespace GimboDefragger.Core.Engine;

public static class Analyzer
{
    /// <summary>Liest das Laufwerk ein und ordnet die Dateien ein.</summary>
    public static VolumeModel Analyze(IVolume volume, AppSettings settings, IProgress<ScanProgress>? progress, CancellationToken ct)
    {
        var sw = Stopwatch.StartNew();
        var model = volume.Scan(progress, ct);
        var boot = volume is WindowsVolume && volume.Info.IsSystem ? Classifier.ReadBootLayout(volume.Info.Root) : null;
        Classifier.Apply(model, settings, boot);
        model.AnalyzeTime = sw.Elapsed;
        return model;
    }
}
