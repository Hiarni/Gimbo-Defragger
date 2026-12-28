using System.Windows.Media;
using GimboDefragger.Core.Model;

namespace GimboDefragger.App.Controls;

/// <summary>Farben der Kartenkategorien für hell und dunkel; „Warm“ nimmt die hellen, nur Freies passt zum Leinengrund (Blau Dateien, Rot fragmentiert, Gelb Ordner, Türkis groß, Violett Start, Magenta MFT, Gelbgrün optimiert), wahlweise farbenblind-freundlich.</summary>
public static class Palette
{
    public static SolidColorBrush B(string hex)
    {
        var b = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
        b.Freeze();
        return b;
    }

    public static bool Light => Design.IsLight;

    public static Color Of(ClusterKind k) => Of(k, Design.Current);

    /// <summary>Farbenblind-freundliche Kartenfarben (nach Okabe-Ito) statt Rot/Grün; gilt für Karte, Legende, Tooltip und Berichte.</summary>
    public static bool ColorBlind { get; set; }

    public static Color Of(ClusterKind k, Look look) =>
        (k, look) is (ClusterKind.Free, Look.Warm) ? Color.FromRgb(0xE9, 0xDE, 0xCD)
        : ColorBlind ? Accessible(k, look != Look.Dark) : Standard(k, look != Look.Dark);

    private static Color Accessible(ClusterKind k, bool light) => (k, light) switch
    {
        (ClusterKind.Free, false) => Color.FromRgb(0x23, 0x26, 0x2F),
        (ClusterKind.Free, true) => Color.FromRgb(0xDD, 0xE1, 0xE8),
        (ClusterKind.MftZone, false) => Color.FromRgb(0x4A, 0x45, 0x60),
        (ClusterKind.MftZone, true) => Color.FromRgb(0xDC, 0xD6, 0xEC),
        (ClusterKind.File, false) => Color.FromRgb(0x3D, 0x8F, 0xD6),
        (ClusterKind.File, true) => Color.FromRgb(0x00, 0x72, 0xB2),
        (ClusterKind.Fragmented, false) => Color.FromRgb(0xFF, 0x8A, 0x1F),
        (ClusterKind.Fragmented, true) => Color.FromRgb(0xD5, 0x5E, 0x00),
        (ClusterKind.Directory, false) => Color.FromRgb(0xF0, 0xE4, 0x42),
        (ClusterKind.Directory, true) => Color.FromRgb(0xC9, 0xB8, 0x00),
        (ClusterKind.Large, false) => Color.FromRgb(0x8F, 0xD3, 0xF7),
        (ClusterKind.Large, true) => Color.FromRgb(0x56, 0xB4, 0xE9),
        (ClusterKind.Boot, _) => Color.FromRgb(0xCC, 0x79, 0xA7),
        (ClusterKind.Mft, false) => Color.FromRgb(0xE0, 0xA0, 0xC8),
        (ClusterKind.Mft, true) => Color.FromRgb(0xA0, 0x50, 0x7F),
        (ClusterKind.System, false) => Color.FromRgb(0x7A, 0x80, 0x92),
        (ClusterKind.System, true) => Color.FromRgb(0x8E, 0x96, 0xA8),
        (ClusterKind.Optimized, false) => Color.FromRgb(0x14, 0xB8, 0x8A),
        (ClusterKind.Optimized, true) => Color.FromRgb(0x00, 0x9E, 0x73),
        _ => Colors.Gray,
    };

    private static Color Standard(ClusterKind k, bool light) => (k, light) switch
    {
        (ClusterKind.Free, false) => Color.FromRgb(0x23, 0x26, 0x2F),
        (ClusterKind.Free, true) => Color.FromRgb(0xDD, 0xE1, 0xE8),
        (ClusterKind.MftZone, false) => Color.FromRgb(0x4A, 0x3F, 0x6B),
        (ClusterKind.MftZone, true) => Color.FromRgb(0xD9, 0xD0, 0xF2),
        (ClusterKind.File, false) => Color.FromRgb(0x4C, 0x8D, 0xF0),
        (ClusterKind.File, true) => Color.FromRgb(0x2F, 0x6F, 0xE0),
        (ClusterKind.Fragmented, false) => Color.FromRgb(0xF2, 0x4E, 0x5E),
        (ClusterKind.Fragmented, true) => Color.FromRgb(0xDC, 0x2E, 0x45),
        (ClusterKind.Directory, false) => Color.FromRgb(0xF5, 0xB8, 0x3D),
        (ClusterKind.Directory, true) => Color.FromRgb(0xD9, 0x96, 0x14),
        (ClusterKind.Large, false) => Color.FromRgb(0x2D, 0xC2, 0xB4),
        (ClusterKind.Large, true) => Color.FromRgb(0x0E, 0x9A, 0x8F),
        (ClusterKind.Boot, false) => Color.FromRgb(0xA7, 0x8B, 0xFA),
        (ClusterKind.Boot, true) => Color.FromRgb(0x83, 0x63, 0xEE),
        (ClusterKind.Mft, false) => Color.FromRgb(0xE0, 0x6C, 0xF0),
        (ClusterKind.Mft, true) => Color.FromRgb(0xC1, 0x3F, 0xD4),
        (ClusterKind.System, false) => Color.FromRgb(0x7A, 0x80, 0x92),
        (ClusterKind.System, true) => Color.FromRgb(0x8E, 0x96, 0xA8),
        // Gelbgrün: deutlich weg vom Türkis der großen Dateien
        (ClusterKind.Optimized, false) => Color.FromRgb(0x8A, 0xDB, 0x5A),
        (ClusterKind.Optimized, true) => Color.FromRgb(0x4E, 0x9E, 0x1E),
        _ => Colors.Gray,
    };

    private static readonly Dictionary<(ClusterKind, Look, bool), SolidColorBrush> Brushes = new();

    public static SolidColorBrush BrushOf(ClusterKind k)
    {
        var key = (k, Design.Current, ColorBlind);
        if (!Brushes.TryGetValue(key, out var b))
        {
            b = new SolidColorBrush(Of(k));
            b.Freeze();
            Brushes[key] = b;
        }
        return b;
    }

    public static Color Mix(Color a, Color b, double t)
    {
        t = Math.Clamp(t, 0, 1);
        return Color.FromRgb((byte)(a.R + (b.R - a.R) * t), (byte)(a.G + (b.G - a.G) * t), (byte)(a.B + (b.B - a.B) * t));
    }

    /// <summary>Kategorien in Legendenreihenfolge.</summary>
    public static readonly ClusterKind[] Legend =
    [
        ClusterKind.File, ClusterKind.Fragmented, ClusterKind.Directory, ClusterKind.Large, ClusterKind.Boot,
        ClusterKind.Mft, ClusterKind.MftZone, ClusterKind.System, ClusterKind.Optimized, ClusterKind.Free,
    ];
}
