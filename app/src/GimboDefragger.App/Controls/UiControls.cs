using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Wpf.Ui.Controls;

namespace GimboDefragger.App.Controls;

/// <summary>Symbol in der Farbe eines Tons (siehe <see cref="UiTheme"/>); neutral = grau wie Nebentext.</summary>
public sealed class UiIcon : Border
{
    public static readonly DependencyProperty SymbolProperty = DependencyProperty.Register(nameof(Symbol), typeof(SymbolRegular), typeof(UiIcon),
        new PropertyMetadata(SymbolRegular.Empty, (d, _) => ((UiIcon)d).Update()));

    public static readonly DependencyProperty ToneProperty = DependencyProperty.Register(nameof(Tone), typeof(UiTone), typeof(UiIcon),
        new PropertyMetadata(UiTone.Neutral, (d, _) => ((UiIcon)d).Update()));

    public static readonly DependencyProperty SizeProperty = DependencyProperty.Register(nameof(Size), typeof(double), typeof(UiIcon),
        new PropertyMetadata(20d, (d, _) => ((UiIcon)d).Update()));

    private readonly SymbolIcon _icon = new();

    public UiIcon()
    {
        Child = _icon;
        VerticalAlignment = VerticalAlignment.Center;
        Focusable = false;
        Update();
    }

    public SymbolRegular Symbol { get => (SymbolRegular)GetValue(SymbolProperty); set => SetValue(SymbolProperty, value); }

    public UiTone Tone { get => (UiTone)GetValue(ToneProperty); set => SetValue(ToneProperty, value); }

    public double Size { get => (double)GetValue(SizeProperty); set => SetValue(SizeProperty, value); }

    private void Update()
    {
        _icon.Symbol = Symbol;
        _icon.FontSize = Size;
        _icon.SetResourceReference(IconElement.ForegroundProperty, Tone == UiTone.Neutral ? "Text2" : UiTheme.Key(Tone));
    }
}

/// <summary>Abzeichen mit farbigem Punkt und kurzem Text, z. B. „läuft“, „gesund“; ohne Text ausgeblendet.</summary>
public sealed class UiChip : Border
{
    public static readonly DependencyProperty TextProperty = DependencyProperty.Register(nameof(Text), typeof(string), typeof(UiChip),
        new PropertyMetadata("", (d, _) => ((UiChip)d).Update()));

    public static readonly DependencyProperty ToneProperty = DependencyProperty.Register(nameof(Tone), typeof(UiTone), typeof(UiChip),
        new PropertyMetadata(UiTone.Neutral, (d, _) => ((UiChip)d).Update()));

    // Ohne Text unsichtbar, sonst wie von der Seite vorgegeben (auch per Bindung).
    static UiChip() => VisibilityProperty.OverrideMetadata(typeof(UiChip), new PropertyMetadata { CoerceValueCallback = (d, v) => string.IsNullOrEmpty(((UiChip)d).Text) ? Visibility.Collapsed : v });

    private readonly UiDot _dot = new() { Width = 6, Height = 6, Margin = new Thickness(0, 2, 6, 0) };
    private readonly System.Windows.Controls.TextBlock _text = new() { FontSize = 12, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };

    public UiChip()
    {
        Height = 22;
        Padding = new Thickness(9, 0, 9, 1);
        CornerRadius = new CornerRadius(7);
        BorderThickness = new Thickness(1);
        VerticalAlignment = VerticalAlignment.Center;
        HorizontalAlignment = HorizontalAlignment.Left;
        SnapsToDevicePixels = true;
        SetResourceReference(BackgroundProperty, "ChipFill");
        SetResourceReference(BorderBrushProperty, "ChipStroke");
        _text.SetResourceReference(System.Windows.Controls.TextBlock.ForegroundProperty, "Text2");
        var row = new DockPanel();
        row.Children.Add(_dot);
        row.Children.Add(_text);
        Child = row;
        Update();
    }

    public string Text { get => (string)GetValue(TextProperty); set => SetValue(TextProperty, value); }

    public UiTone Tone { get => (UiTone)GetValue(ToneProperty); set => SetValue(ToneProperty, value); }

    private void Update()
    {
        _text.Text = Text;
        _dot.Tone = Tone;
        CoerceValue(VisibilityProperty);
    }
}

/// <summary>Seitenkopf: kleine Zeile, Titel, Unterzeile; der Inhalt (z. B. Knöpfe) steht rechts.</summary>
public sealed class UiPageHeader : ContentControl
{
    public static readonly DependencyProperty KickerProperty = DependencyProperty.Register(nameof(Kicker), typeof(string), typeof(UiPageHeader), new PropertyMetadata(""));
    public static readonly DependencyProperty KickerBrushProperty = DependencyProperty.Register(nameof(KickerBrush), typeof(Brush), typeof(UiPageHeader), new PropertyMetadata(null));
    public static readonly DependencyProperty TitleProperty = DependencyProperty.Register(nameof(Title), typeof(string), typeof(UiPageHeader), new PropertyMetadata(""));
    public static readonly DependencyProperty SubtitleProperty = DependencyProperty.Register(nameof(Subtitle), typeof(string), typeof(UiPageHeader), new PropertyMetadata(""));

    public string Kicker { get => (string)GetValue(KickerProperty); set => SetValue(KickerProperty, value); }
    public Brush? KickerBrush { get => (Brush?)GetValue(KickerBrushProperty); set => SetValue(KickerBrushProperty, value); }
    public string Title { get => (string)GetValue(TitleProperty); set => SetValue(TitleProperty, value); }
    public string Subtitle { get => (string)GetValue(SubtitleProperty); set => SetValue(SubtitleProperty, value); }
}

/// <summary>Hinweisband; ohne Text (und ohne <see cref="AlwaysVisible"/>) ausgeblendet, damit eine Bindung an eine leere Meldung genügt.</summary>
[System.Windows.Markup.ContentProperty(nameof(Action))]
public sealed class UiInfoBar : Border
{
    public static readonly DependencyProperty TextProperty = DependencyProperty.Register(nameof(Text), typeof(string), typeof(UiInfoBar),
        new PropertyMetadata("", (d, _) => ((UiInfoBar)d).Update()));

    public static readonly DependencyProperty ToneProperty = DependencyProperty.Register(nameof(Tone), typeof(UiTone), typeof(UiInfoBar),
        new PropertyMetadata(UiTone.Info, (d, _) => ((UiInfoBar)d).Update()));

    public static readonly DependencyProperty SymbolProperty = DependencyProperty.Register(nameof(Symbol), typeof(SymbolRegular), typeof(UiInfoBar),
        new PropertyMetadata(SymbolRegular.Empty, (d, _) => ((UiInfoBar)d).Update()));

    public static readonly DependencyProperty ActionProperty = DependencyProperty.Register(nameof(Action), typeof(object), typeof(UiInfoBar),
        new PropertyMetadata(null, (d, _) => ((UiInfoBar)d).Update()));

    public static readonly DependencyProperty AlwaysVisibleProperty = DependencyProperty.Register(nameof(AlwaysVisible), typeof(bool), typeof(UiInfoBar),
        new PropertyMetadata(false, (d, _) => ((UiInfoBar)d).Update()));

    public static readonly DependencyProperty TitleProperty = DependencyProperty.Register(nameof(Title), typeof(string), typeof(UiInfoBar),
        new PropertyMetadata("", (d, _) => ((UiInfoBar)d).Update()));

    public static readonly DependencyProperty PartsProperty = DependencyProperty.Register(nameof(Parts), typeof(IReadOnlyList<string>), typeof(UiInfoBar),
        new PropertyMetadata(null, (d, _) => ((UiInfoBar)d).Update()));

    private readonly UiIcon _icon = new() { Margin = new Thickness(0, 5, 14, 0), VerticalAlignment = VerticalAlignment.Top };
    private readonly System.Windows.Controls.TextBlock _text = new() { TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 6, 0, 6) };
    private readonly WrapPanel _rich = new() { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 3, 0, 3) };
    private readonly ContentPresenter _action = new() { Margin = new Thickness(12, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };

    static UiInfoBar() => VisibilityProperty.OverrideMetadata(typeof(UiInfoBar), new PropertyMetadata { CoerceValueCallback = (d, v) => d is UiInfoBar { AlwaysVisible: false } b && string.IsNullOrWhiteSpace(b.Text) && string.IsNullOrWhiteSpace(b.Title) ? Visibility.Collapsed : v });

    public UiInfoBar()
    {
        Padding = new Thickness(18, 9, 14, 9);
        CornerRadius = new CornerRadius(14);
        BorderThickness = new Thickness(1);
        SnapsToDevicePixels = true;
        _text.SetResourceReference(System.Windows.Controls.TextBlock.ForegroundProperty, "Text1");
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        Grid.SetColumn(_text, 1);
        Grid.SetColumn(_rich, 1);
        Grid.SetColumn(_action, 2);
        grid.Children.Add(_icon);
        grid.Children.Add(_text);
        grid.Children.Add(_rich);
        grid.Children.Add(_action);
        Child = grid;
        Update();
        IsVisibleChanged += (_, e) =>
        {
            if (e.NewValue is not true || !SystemParameters.ClientAreaAnimation) return;
            BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(220)) { EasingFunction = new QuadraticEase() });
        };
    }

    public string Text { get => (string)GetValue(TextProperty); set => SetValue(TextProperty, value); }

    public UiTone Tone { get => (UiTone)GetValue(ToneProperty); set => SetValue(ToneProperty, value); }

    /// <summary>Eigenes Symbol; leer = passend zum Ton (Info, Häkchen, Warnung, Fehler).</summary>
    public SymbolRegular Symbol { get => (SymbolRegular)GetValue(SymbolProperty); set => SetValue(SymbolProperty, value); }

    /// <summary>Rechts neben dem Text, z. B. ein Knopf.</summary>
    public object? Action { get => GetValue(ActionProperty); set => SetValue(ActionProperty, value); }

    public bool AlwaysVisible { get => (bool)GetValue(AlwaysVisibleProperty); set => SetValue(AlwaysVisibleProperty, value); }

    /// <summary>Kurzes Ergebnis fett vorn (z. B. „Fertig“); ist es gesetzt, ersetzt es zusammen mit <see cref="Parts"/> den Text.</summary>
    public string Title { get => (string)GetValue(TitleProperty); set => SetValue(TitleProperty, value); }

    /// <summary>Zahlen und Einzelheiten hinter dem Titel als ruhige Chips (brechen bei wenig Platz um).</summary>
    public IReadOnlyList<string>? Parts { get => (IReadOnlyList<string>?)GetValue(PartsProperty); set => SetValue(PartsProperty, value); }

    private void Update()
    {
        CoerceValue(VisibilityProperty);
        var rich = !string.IsNullOrWhiteSpace(Title);
        _text.Text = Text;
        _text.Visibility = rich ? Visibility.Collapsed : Visibility.Visible;
        _rich.Visibility = rich ? Visibility.Visible : Visibility.Collapsed;
        _rich.Children.Clear();
        if (rich)
        {
            _rich.Children.Add(Piece(Title, 13.5, "Text1", new Thickness(0, 2, 14, 2), FontWeights.SemiBold));
            foreach (var p in Parts ?? [])
                if (!string.IsNullOrWhiteSpace(p)) _rich.Children.Add(Piece(p, 12.5, "Text2", new Thickness(0, 2, 14, 2), FontWeights.Normal));
        }
        _action.Content = Action;
        _action.Visibility = Action is null ? Visibility.Collapsed : Visibility.Visible;
        _icon.Tone = Tone;
        _icon.Symbol = Symbol != SymbolRegular.Empty ? Symbol : Tone switch
        {
            UiTone.Ok => SymbolRegular.CheckmarkCircle24,
            UiTone.Warn => SymbolRegular.Warning24,
            UiTone.Error => SymbolRegular.ErrorCircle24,
            _ => SymbolRegular.Info24,
        };
        // Hinweise ohne Dringlichkeit sehen aus wie eine Karte, nur Warnung und Fehler sind getönt
        var (fill, stroke) = Tone switch { UiTone.Warn => ("WarnFill", "WarnStroke"), UiTone.Error => ("StopFill", "StopStroke"), _ => ("Bg2", "Stroke") };
        SetResourceReference(BackgroundProperty, fill);
        SetResourceReference(BorderBrushProperty, stroke);
    }

    private static System.Windows.Controls.TextBlock Piece(string text, double size, string brush, Thickness margin, FontWeight weight)
    {
        var t = new System.Windows.Controls.TextBlock { Text = text, FontSize = size, FontWeight = weight, Margin = margin, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center };
        t.SetResourceReference(System.Windows.Controls.TextBlock.ForegroundProperty, brush);
        return t;
    }
}

/// <summary>Farbiger Punkt im Ton, z. B. in Filter-Chips.</summary>
public sealed class UiDot : Border
{
    public static readonly DependencyProperty ToneProperty = DependencyProperty.Register(nameof(Tone), typeof(UiTone), typeof(UiDot),
        new PropertyMetadata(UiTone.Neutral, (d, _) => ((UiDot)d).Update()));

    public UiDot()
    {
        Width = 8;
        Height = 8;
        CornerRadius = new CornerRadius(4);
        VerticalAlignment = VerticalAlignment.Center;
        Update();
    }

    public UiTone Tone { get => (UiTone)GetValue(ToneProperty); set => SetValue(ToneProperty, value); }

    private void Update() => SetResourceReference(BackgroundProperty, UiTheme.Key(Tone));
}
