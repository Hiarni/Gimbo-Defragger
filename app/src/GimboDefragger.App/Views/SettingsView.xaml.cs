using System.Windows;
using System.Windows.Controls;

namespace GimboDefragger.App.Views;

/// <summary>
/// Einstellungen, dynamisch: schmal eine Spalte über die ganze Breite, ab <see cref="TwoColumnWidth"/> zwei Spalten
/// (links Programm, rechts Laufwerke). Wird das Fenster breiter als <see cref="MaxContentWidth"/>, bleibt der Inhalt mittig.
/// </summary>
public partial class SettingsView : UserControl
{
    /// <summary>Ab dieser Breite der Seite zwei Spalten (jede Spalte hat dann mindestens rund 560 px).</summary>
    public const double TwoColumnWidth = 1160;

    /// <summary>Breiter wird der Inhalt nicht, darüber steht er mittig.</summary>
    public const double MaxContentWidth = 1480;

    private bool? _wide;

    public SettingsView()
    {
        InitializeComponent();
        Scroller.SizeChanged += (_, _) => ApplyLayout();
        Loaded += (_, _) => ApplyLayout();
    }

    /// <summary>Für Screenshots: ans Seitenende scrollen.</summary>
    public void ScrollToEnd() => Scroller.ScrollToEnd();

    private void ApplyLayout()
    {
        // Platz ohne Bildlaufleiste und Rand rechts (Margin des Layouts)
        double avail = Math.Max(0, Scroller.ViewportWidth - Layout.Margin.Left - Layout.Margin.Right);
        if (avail <= 0) return;
        bool wide = avail >= TwoColumnWidth;
        Layout.Width = Math.Min(avail, wide ? MaxContentWidth : TwoColumnWidth);
        if (_wide == wide) return;
        _wide = wide;
        ColGap.Width = new GridLength(wide ? 20 : 0);
        ColRight.Width = wide ? new GridLength(1, GridUnitType.Star) : new GridLength(0);
        Grid.SetRow(RightCol, wide ? 1 : 2);
        Grid.SetColumn(RightCol, wide ? 2 : 0);
    }
}
