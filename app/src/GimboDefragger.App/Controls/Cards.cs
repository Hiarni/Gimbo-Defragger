using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using Wpf.Ui.Controls;

namespace GimboDefragger.App.Controls;

/// <summary>
/// Kennzahlkarte: Symbol im getönten Kreis, Beschriftung, große Zahl in der Kartenfarbe, Nebenzeile und optional ein dünner Anteilsbalken.
/// Aussehen in Controls/Visuals.xaml.
/// </summary>
public sealed class KpiCard : Control
{
    public static readonly DependencyProperty SymbolProperty = DependencyProperty.Register(nameof(Symbol), typeof(SymbolRegular), typeof(KpiCard), new PropertyMetadata(SymbolRegular.Empty));
    public static readonly DependencyProperty ToneProperty = DependencyProperty.Register(nameof(Tone), typeof(Brush), typeof(KpiCard), new PropertyMetadata(null));
    public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(nameof(Value), typeof(string), typeof(KpiCard), new PropertyMetadata(""));
    public static readonly DependencyProperty CaptionProperty = DependencyProperty.Register(nameof(Caption), typeof(string), typeof(KpiCard), new PropertyMetadata(""));
    public static readonly DependencyProperty DetailProperty = DependencyProperty.Register(nameof(Detail), typeof(string), typeof(KpiCard), new PropertyMetadata(""));
    public static readonly DependencyProperty ShareProperty = DependencyProperty.Register(nameof(Share), typeof(double), typeof(KpiCard), new PropertyMetadata(double.NaN));

    public SymbolRegular Symbol { get => (SymbolRegular)GetValue(SymbolProperty); set => SetValue(SymbolProperty, value); }
    public Brush? Tone { get => (Brush?)GetValue(ToneProperty); set => SetValue(ToneProperty, value); }
    public string Value { get => (string)GetValue(ValueProperty); set => SetValue(ValueProperty, value); }
    public string Caption { get => (string)GetValue(CaptionProperty); set => SetValue(CaptionProperty, value); }
    public string Detail { get => (string)GetValue(DetailProperty); set => SetValue(DetailProperty, value); }

    /// <summary>Anteil 0–100 für den Balken unten, NaN blendet ihn aus.</summary>
    public double Share { get => (double)GetValue(ShareProperty); set => SetValue(ShareProperty, value); }
}

/// <summary>Kopf einer Karte: Symbol im getönten Kreis, Titel, optional Untertitel; Content steht rechts (z. B. Knöpfe).</summary>
public sealed class PanelHeader : ContentControl
{
    public static readonly DependencyProperty SymbolProperty = DependencyProperty.Register(nameof(Symbol), typeof(SymbolRegular), typeof(PanelHeader), new PropertyMetadata(SymbolRegular.Empty));
    public static readonly DependencyProperty ToneProperty = DependencyProperty.Register(nameof(Tone), typeof(Brush), typeof(PanelHeader), new PropertyMetadata(null));
    public static readonly DependencyProperty TitleProperty = DependencyProperty.Register(nameof(Title), typeof(string), typeof(PanelHeader), new PropertyMetadata(""));
    public static readonly DependencyProperty SubtitleProperty = DependencyProperty.Register(nameof(Subtitle), typeof(string), typeof(PanelHeader), new PropertyMetadata(""));

    public SymbolRegular Symbol { get => (SymbolRegular)GetValue(SymbolProperty); set => SetValue(SymbolProperty, value); }
    public Brush? Tone { get => (Brush?)GetValue(ToneProperty); set => SetValue(ToneProperty, value); }
    public string Title { get => (string)GetValue(TitleProperty); set => SetValue(TitleProperty, value); }
    public string Subtitle { get => (string)GetValue(SubtitleProperty); set => SetValue(SubtitleProperty, value); }
}

/// <summary>Brush → gleiche Farbe mit Deckkraft aus dem Parameter (Standard 0,16), für getönte Flächen.</summary>
public sealed class TintConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        var o = double.TryParse(parameter as string, NumberStyles.Float, CultureInfo.InvariantCulture, out var p) ? p : 0.16;
        return Tones.Tint(value as Brush, o);
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => Binding.DoNothing;
}

/// <summary>
/// Brush → Schrift in derselben Farbe, die auf der Tönung dieser Farbe (Deckkraft aus dem Parameter, Standard 0,16; 0 = ohne Tönung)
/// mindestens 4,5:1 erreicht. Mit Parameter „graphic:0.18“ für Symbole: mindestens 3:1. Folgt dem Design (siehe ThemeBrushes).
/// </summary>
public sealed class ReadableConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        var p = parameter as string ?? "";
        var graphic = p.StartsWith("graphic", StringComparison.Ordinal);
        if (graphic) p = p.Contains(':') ? p[(p.IndexOf(':') + 1)..] : "";
        var o = double.TryParse(p, NumberStyles.Float, CultureInfo.InvariantCulture, out var x) ? x : graphic ? 0.18 : 0.16;
        return graphic ? ThemeBrushes.ReadableGraphic(value as Brush, o) : ThemeBrushes.ReadableText(value as Brush, o);
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => Binding.DoNothing;
}

/// <summary>Zahl &gt; 0 → sichtbar; Parameter "number": jede Zahl außer NaN; "invert" kehrt um.</summary>
public sealed class PositiveVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        var v = value switch { int i => i, double d => d, long l => l, _ => double.NaN };
        var show = parameter as string == "number" ? !double.IsNaN(v) : v > 0 && !double.IsNaN(v);
        if (parameter as string == "invert") show = !show;
        return show ? Visibility.Visible : Visibility.Collapsed;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => Binding.DoNothing;
}
