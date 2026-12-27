using System.Windows;
using System.Windows.Media;

namespace GimboDefragger.App.Controls;

/// <summary>Kontrast nach WCAG 2.x: relative Leuchtdichte, Kontrastverhältnis, Mischen mit Deckkraft, lesbar machen.</summary>
public static class Contrast
{
    public static double Luminance(Color c)
    {
        static double Lin(byte v) { var s = v / 255d; return s <= 0.04045 ? s / 12.92 : Math.Pow((s + 0.055) / 1.055, 2.4); }
        return 0.2126 * Lin(c.R) + 0.7152 * Lin(c.G) + 0.0722 * Lin(c.B);
    }

    /// <summary>Kontrastverhältnis (1 bis 21) zweier deckender Farben.</summary>
    public static double Ratio(Color a, Color b)
    {
        double la = Luminance(a), lb = Luminance(b);
        return (Math.Max(la, lb) + 0.05) / (Math.Min(la, lb) + 0.05);
    }

    /// <summary>Legt <paramref name="top"/> mit seiner Deckkraft auf die deckende Farbe <paramref name="bottom"/>.</summary>
    public static Color Over(Color top, Color bottom)
    {
        var a = top.A / 255d;
        byte Mix(byte t, byte b) => (byte)Math.Round(t * a + b * (1 - a));
        return Color.FromRgb(Mix(top.R, bottom.R), Mix(top.G, bottom.G), Mix(top.B, bottom.B));
    }

    public static Color WithAlpha(Color c, double opacity) => Color.FromArgb((byte)Math.Round(255 * Math.Clamp(opacity, 0, 1)), c.R, c.G, c.B);

    /// <summary>Dieselbe Farbe, so weit abgedunkelt bzw. aufgehellt, dass sie auf <paramref name="background"/> mindestens <paramref name="min"/>:1 erreicht; der Farbton bleibt erkennbar.</summary>
    public static Color Readable(Color color, Color background, double min) => Readable(color, _ => background, min);

    /// <summary>Wie oben, aber der Hintergrund hängt von der Farbe selbst ab (z. B. Chip auf eigener Tönung); jede Stufe wird gegen ihren eigenen Hintergrund geprüft.</summary>
    public static Color Readable(Color color, Func<Color, Color> background, double min)
    {
        var c = Color.FromRgb(color.R, color.G, color.B);
        if (Ratio(c, background(c)) >= min) return c;
        var toward = Luminance(background(c)) > 0.18 ? Colors.Black : Colors.White;
        for (var t = 0.02; t <= 1.0001; t += 0.02)
        {
            byte Mix(byte from, byte to) => (byte)Math.Round(from + (to - from) * t);
            var x = Color.FromRgb(Mix(c.R, toward.R), Mix(c.G, toward.G), Mix(c.B, toward.B));
            if (Ratio(x, background(x)) >= min) return x;
        }
        return toward;
    }
}

/// <summary>Bedeutungs- und Diagrammfarben. Die Pinsel sind feste Objekte, deren Farbe beim Designwechsel umgestellt wird, so zeigen Halter ohne neue Bindung die neue Farbe.
/// Regeln: Textfarben mindestens 4,5:1 (WCAG AA) gegen Karte, ungünstigsten Grund und eigene Tönung, Flächen- und Symbolfarben 3:1.</summary>
public static class ThemeBrushes
{
    /// <summary>Mindestkontrast für Text (etwas über 4,5:1, damit Rundung und Untergrund-Schwankungen nicht darunter fallen).</summary>
    public const double TextMin = 4.6;

    /// <summary>Mindestkontrast für Symbole, Balken, Ringe (WCAG 1.4.11: 3:1).</summary>
    public const double GraphicMin = 3.0;

    /// <summary>Deckkraft der getönten Flächen hinter Text (Chips, Abzeichen), gegen die Textfarben geprüft werden.</summary>
    public const double ChipTint = 0.18;

    internal static readonly (string Light, string Dark) OkHex = ("#12723F", "#3DD68C");
    internal static readonly (string Light, string Dark) WarnHex = ("#855600", "#F5B83D");
    internal static readonly (string Light, string Dark) ErrHex = ("#BC2B39", "#F0525F");
    internal static readonly (string Light, string Dark) InfoHex = ("#2B68D8", "#4F8BEF");
    internal static readonly (string Light, string Dark) PurpleHex = ("#6D3FE0", "#8B5CF6");
    internal static readonly (string Light, string Dark) OrangeHex = ("#A96300", "#F2A93B");
    internal static readonly (string Light, string Dark) TealHex = ("#0B7F8D", "#19B3C4");

    // Diagramme, Ringe, Balken, Punkte: Blau, Violett, Bernstein, Rosa, Grün, Türkis, Schiefer, Rot
    private static readonly (string Light, string Dark)[] SeriesHex =
    [
        ("#2B68D8", "#4F8BEF"), ("#6D3FE0", "#8B5CF6"), ("#A96300", "#F2A93B"), ("#C02672", "#E86AA6"),
        ("#12723F", "#3DD68C"), ("#0B7F8D", "#19B3C4"), ("#6B7690", "#6B7690"), ("#BC2B39", "#F0525F"),
    ];

    private static SolidColorBrush New() => new(Colors.Gray);

    public static readonly SolidColorBrush Ok = New(), Warn = New(), Err = New(), Info = New(), Purple = New(), Neutral = New(), Orange = New(), Teal = New();

    // Schriftfarben als feste Pinsel (für Code, der Pinsel speichert, z. B. Listenzeilen)
    public static readonly SolidColorBrush TextPrimary = New(), TextSecondary = New(), TextTertiary = New();

    public static readonly SolidColorBrush[] Series = SeriesHex.Select(_ => New()).ToArray();

    private static int _sinceSweep;
    private static readonly List<(WeakReference<SolidColorBrush> Target, SolidColorBrush Source, Func<Color, Color> Make)> Derived = [];

    /// <summary>Nach dem Umstellen aller Farben (für Steuerelemente, die ihre Formen selbst zeichnen).</summary>
    public static event Action? Changed;

    /// <summary>Unterlage, gegen die Text geprüft wird (ungünstigster Fall des aktuellen Designs).</summary>
    public static Color Base => Design.Color(Design.IsLight ? "Bg0" : "Bg3");

    /// <summary>Kartenfarbe des aktuellen Designs.</summary>
    public static Color Card => Design.Color("Bg2");

    static ThemeBrushes() => UpdateColors();

    private static Color C(string hex) => (Color)ColorConverter.ConvertFromString(hex);

    /// <summary>Textfarbe, die auf Karte, Seitengrund und auf ihrer eigenen Tönung (Chip) mindestens 4,5:1 erreicht.</summary>
    public static Color TextOn(Color c) => Contrast.Readable(c, x => Contrast.Over(Contrast.WithAlpha(x, ChipTint), Base), TextMin);

    /// <summary>Symbol- oder Flächenfarbe, die auf ihrer eigenen Tönung (Symbolkreis) mindestens 3:1 erreicht.</summary>
    public static Color GraphicOn(Color c) => Contrast.Readable(c, x => Contrast.Over(Contrast.WithAlpha(x, ChipTint), Card), GraphicMin);

    /// <summary>Stellt alle Pinsel auf das aktuelle Design um (von <see cref="Design.Apply"/> aufgerufen).</summary>
    internal static void UpdateColors()
    {
        Color Pick((string Light, string Dark) p) => C(Design.IsLight ? p.Light : p.Dark);

        Ok.Color = TextOn(Pick(OkHex));
        Warn.Color = TextOn(Pick(WarnHex));
        Err.Color = TextOn(Pick(ErrHex));
        Info.Color = TextOn(Pick(InfoHex));
        Purple.Color = TextOn(Pick(PurpleHex));
        Orange.Color = TextOn(Pick(OrangeHex));
        Neutral.Color = TextOn(Design.Color("Text2"));
        Teal.Color = TextOn(Pick(SeriesHex[5]));
        TextPrimary.Color = Design.Color("Text1");
        TextSecondary.Color = Design.Color("Text2");
        TextTertiary.Color = Design.Color("Text3");
        for (var i = 0; i < Series.Length; i++) Series[i].Color = GraphicOn(Pick(SeriesHex[i]));

        lock (Derived)
        {
            Derived.RemoveAll(d => !d.Target.TryGetTarget(out _));
            foreach (var (target, source, make) in Derived)
                if (target.TryGetTarget(out var b)) b.Color = make(source.Color);
        }
    }

    /// <summary>Farbe eines Status-Tons für ein festes Design (Bild der Windows-Benachrichtigung: nach Windows, nicht nach der App).</summary>
    internal static SolidColorBrush Fixed(UiTone tone, bool light)
    {
        var p = tone switch { UiTone.Ok => OkHex, UiTone.Warn => WarnHex, UiTone.Error => ErrHex, _ => InfoHex };
        return Palette.B(light ? p.Light : p.Dark);
    }

    internal static void NotifyChanged() => Changed?.Invoke();

    /// <summary>Pinsel mit aus <paramref name="source"/> berechneter Farbe, die beim Designwechsel neu berechnet wird; nur schwach gehalten.</summary>
    public static SolidColorBrush Derive(Brush? source, Func<Color, Color> make)
    {
        var src = source as SolidColorBrush ?? new SolidColorBrush(Colors.Gray);
        var b = new SolidColorBrush(make(src.Color));
        if (Application.Current?.Dispatcher.CheckAccess() != true)
        {
            b.Freeze();
            return b;
        }
        lock (Derived)
        {
            if (++_sinceSweep >= 256)
            {
                _sinceSweep = 0;
                Derived.RemoveAll(d => !d.Target.TryGetTarget(out _));
            }
            Derived.Add((new WeakReference<SolidColorBrush>(b), src, make));
        }
        return b;
    }

    /// <summary>Gleiche Farbe mit geringerer Deckkraft (getönter Grund), folgt dem Design.</summary>
    public static SolidColorBrush Tint(Brush? source, double opacity) => Derive(source, c => Contrast.WithAlpha(c, opacity));

    /// <summary>Schrift in der Farbe von <paramref name="source"/>, auf deren Tönung (Deckkraft <paramref name="tint"/>) mindestens 4,5:1.</summary>
    public static SolidColorBrush ReadableText(Brush? source, double tint) =>
        Derive(source, c => Contrast.Readable(c, Contrast.Over(Contrast.WithAlpha(c, tint), Base), TextMin));
}
