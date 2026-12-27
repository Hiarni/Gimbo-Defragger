using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using GimboDefragger.App.Services;
using GimboDefragger.Core.Util;
using Wpf.Ui.Controls;
using Button = Wpf.Ui.Controls.Button;
using Image = System.Windows.Controls.Image;
using TextBlock = System.Windows.Controls.TextBlock;

namespace GimboDefragger.App.Controls;

/// <summary>Bausteine für Karte, Hinweise und Menü am Infobereich und für Rückfragen.</summary>
internal static class TrayUi
{
    public const double CardWidth = 340;

    public static readonly GridLength Star = new(1, GridUnitType.Star);

    public static TextBlock Text(string text, double size = 13, string brush = "Text1", FontWeight? weight = null, bool wrap = false)
    {
        var t = new TextBlock
        {
            Text = text,
            FontSize = size,
            FontWeight = weight ?? FontWeights.Normal,
            TextTrimming = TextTrimming.CharacterEllipsis,
            TextWrapping = wrap ? TextWrapping.Wrap : TextWrapping.NoWrap,
            VerticalAlignment = VerticalAlignment.Center,
        };
        t.SetResourceReference(TextBlock.ForegroundProperty, brush);
        return t;
    }

    /// <summary>Text in einem Stil aus Styles.xaml („Caps“, „Num“, „H2“).</summary>
    public static TextBlock Styled(string text, string style, double size = 0)
    {
        var t = new TextBlock { Text = text, VerticalAlignment = VerticalAlignment.Center };
        t.SetResourceReference(FrameworkElement.StyleProperty, style);
        if (size > 0) t.FontSize = size;
        return t;
    }

    public static Grid Columns(params GridLength[] widths)
    {
        var g = new Grid();
        foreach (var w in widths) g.ColumnDefinitions.Add(new ColumnDefinition { Width = w });
        return g;
    }

    public static T At<T>(T element, int column) where T : UIElement
    {
        Grid.SetColumn(element, column);
        return element;
    }

    /// <summary>Balken über die ganze Breite; ohne Ton in der Hauptfarbe.</summary>
    public static ProgressBar Bar(double percent, UiTone? tone = null, double height = 5)
    {
        var b = new ProgressBar { Height = height, Value = double.IsNaN(percent) ? 0 : Math.Clamp(percent, 0, 100) / 100 };
        if (tone is { } t) b.SetResourceReference(Control.ForegroundProperty, UiTheme.Key(t));
        return b;
    }

    /// <summary>Gestapelter Balken: optimiert, schon in Ordnung, übersprungen, Fehler. <paramref name="light"/>: feste Farben fürs Benachrichtigungsbild statt der App-Farben.</summary>
    public static Grid StackBar(RunCounts c, double height = 6, bool? light = null)
    {
        var g = new Grid { Height = height };
        var parts = Segments(c).ToList();
        for (var i = 0; i < parts.Count; i++)
        {
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(parts[i].Count, GridUnitType.Star), MinWidth = 6 });
            var seg = new Border { CornerRadius = new CornerRadius(height / 2), Margin = new Thickness(0, 0, i == parts.Count - 1 ? 0 : 3, 0) };
            if (light is { } l) seg.Background = ThemeBrushes.Fixed(parts[i].Tone, l);
            else seg.SetResourceReference(Border.BackgroundProperty, UiTheme.Key(parts[i].Tone));
            g.Children.Add(At(seg, i));
        }
        return g;
    }

    /// <summary>Teile des gestapelten Balkens: Anzahl, Ton und Beschriftung.</summary>
    public static IEnumerable<(int Count, UiTone Tone, string Label)> Segments(RunCounts c)
    {
        if (c.Compressed > 0) yield return (c.Compressed, UiTone.Ok, L.T("optimiert", "optimized"));
        if (c.Ok > 0) yield return (c.Ok, UiTone.Info, L.T("schon in Ordnung", "already fine"));
        if (c.Skipped > 0) yield return (c.Skipped, UiTone.Warn, L.T("übersprungen", "skipped"));
        if (c.Errors > 0) yield return (c.Errors, UiTone.Error, c.Errors == 1 ? L.T("Fehler", "error") : L.T("Fehler", "errors"));
    }

    /// <summary>Liegt das Element in einem Knopf? (Klick auf Karte, Hinweis oder Berichtszeile soll dann nichts anderes auslösen)</summary>
    public static bool InButton(DependencyObject? d)
    {
        for (; d != null; d = d is Visual or System.Windows.Media.Media3D.Visual3D ? VisualTreeHelper.GetParent(d) : LogicalTreeHelper.GetParent(d))
            if (d is System.Windows.Controls.Primitives.ButtonBase) return true;
        return false;
    }

    /// <summary>Knöpfe gleich breit nebeneinander.</summary>
    public static UIElement ButtonRow(params (string Label, SymbolRegular Icon, bool Primary, bool Enabled, Action Click)[] buttons)
    {
        var row = new System.Windows.Controls.Primitives.UniformGrid { Rows = 1, Margin = new Thickness(-5, 14, -5, 0) };
        foreach (var (label, icon, primary, enabled, click) in buttons)
        {
            var b = new Button
            {
                Content = label,
                Icon = new SymbolIcon { Symbol = icon },
                Appearance = primary ? ControlAppearance.Primary : ControlAppearance.Secondary,
                HorizontalAlignment = HorizontalAlignment.Stretch,
                Margin = new Thickness(5, 0, 5, 0),
                IsEnabled = enabled,
                Focusable = false,
            };
            b.Click += (_, _) => click();
            row.Children.Add(b);
        }
        return row;
    }

    /// <summary>Das Symbol aus dem Infobereich.</summary>
    public static Image AppIcon(double size)
    {
        var img = new Image { Width = size, Height = size, VerticalAlignment = VerticalAlignment.Center };
        try
        {
            img.Source = new BitmapImage(new Uri(size > 24 ? "pack://application:,,,/GimboDefragger;component/Assets/tray-256.png" : "pack://application:,,,/GimboDefragger;component/Assets/tray-64.png"));
        }
        catch
        {
        }
        RenderOptions.SetBitmapScalingMode(img, BitmapScalingMode.HighQuality);
        return img;
    }

    /// <summary>Kachel 48 × 48 mit Symbol in der Farbe des Tons.</summary>
    public static Border Tile(SymbolRegular symbol, UiTone tone, bool round)
    {
        var inner = new Border
        {
            CornerRadius = new CornerRadius(round ? 24 : 13),
            Child = new UiIcon { Symbol = symbol, Tone = tone, Size = 24, HorizontalAlignment = HorizontalAlignment.Center },
        };
        inner.Background = new SolidColorBrush(Contrast.WithAlpha(UiTheme.ToneColor(tone), 0.26));
        // deckender Grund darunter, damit die Kachel auf dem getönten Kopf ihre Farbe behält
        var tile = new Border { Width = 48, Height = 48, CornerRadius = inner.CornerRadius, Margin = new Thickness(0, 0, 16, 0), VerticalAlignment = VerticalAlignment.Center, Child = inner };
        tile.SetResourceReference(Border.BackgroundProperty, "Bg1");
        return tile;
    }

    /// <summary>Kopf in der Statusfarbe (nach rechts auslaufend): Kachel und daneben der Inhalt.</summary>
    public static Border TintedHead(UiTone tone, UIElement tile, UIElement content)
    {
        var row = Columns(GridLength.Auto, Star);
        row.Children.Add(tile);
        row.Children.Add(At(content, 1));
        var c = UiTheme.ToneColor(tone);
        return new Border
        {
            Child = row,
            CornerRadius = new CornerRadius(13, 13, 0, 0),
            Background = new LinearGradientBrush(Contrast.WithAlpha(c, Design.IsLight ? 0.18 : 0.22), Contrast.WithAlpha(c, 0), new Point(0, 0), new Point(0.7, 1)),
        };
    }

    /// <summary>Karte mit feinem Rand; deckend, damit die Schrift scharf bleibt.</summary>
    public static Border Surface(UIElement content, double width, double padding)
    {
        var card = new Border { Width = width, Padding = new Thickness(padding), CornerRadius = new CornerRadius(14), BorderThickness = new Thickness(1), Child = content };
        card.SetResourceReference(Border.BackgroundProperty, "Bg1");
        card.SetResourceReference(Border.BorderBrushProperty, "Stroke2");
        card.SetResourceReference(System.Windows.Documents.TextElement.FontFamilyProperty, "UiFont");
        RenderOptions.SetClearTypeHint(card, ClearTypeHint.Enabled);
        TextOptions.SetTextFormattingMode(card, TextFormattingMode.Ideal);
        TextOptions.SetTextHintingMode(card, TextHintingMode.Animated);
        return card;
    }

    /// <summary>Rand mit Schatten um eine Karte (das Fenster ist durchsichtig). Der Schatten liegt als eigene Fläche dahinter: ein Effekt auf der Karte selbst machte ihre Schrift unscharf.</summary>
    public static Grid Shadowed(FrameworkElement card)
    {
        var shade = new Border
        {
            Margin = new Thickness(ShadowMargin),
            CornerRadius = new CornerRadius(14),
            Effect = new DropShadowEffect { BlurRadius = 22, ShadowDepth = 4, Direction = 270, Opacity = Design.IsLight ? 0.22 : 0.5, Color = Colors.Black },
        };
        shade.SetResourceReference(Border.BackgroundProperty, "Bg1");
        var root = new Grid { Background = Brushes.Transparent };
        root.Children.Add(shade);
        card.Margin = new Thickness(ShadowMargin);
        root.Children.Add(card);
        return root;
    }

    public const double ShadowMargin = 18;
}

/// <summary>Karte beim Klick auf das Symbol im Infobereich.</summary>
internal static class TrayCard
{
    /// <param name="act">Knopf gedrückt: Aktion und ob die Karte danach zu ist; null ohne Funktion (Bilder)</param>
    public static Border Build(TrayState s, DateTime now, ITrayHost? host = null, Action<Action, bool>? act = null)
    {
        void Do(Action a, bool close) => act?.Invoke(a, close);
        var root = new StackPanel();

        var head = TrayUi.Columns(GridLength.Auto, TrayUi.Star, GridLength.Auto);
        head.Children.Add(TrayUi.AppIcon(24));
        var title = TrayUi.Text(App.Title, 14.5, weight: FontWeights.SemiBold);
        title.Margin = new Thickness(10, 0, 10, 0);
        head.Children.Add(TrayUi.At(title, 1));
        head.Children.Add(TrayUi.At(new UiChip
        {
            Text = s.PhaseText,
            MaxWidth = 170,
            Tone = s.Phase switch { TrayPhase.Paused => UiTone.Warn, TrayPhase.Running => UiTone.Info, _ => UiTone.Ok },
        }, 2));
        root.Children.Add(head);

        if (s.Active) Running(root, s, now);
        else Ready(root, s);

        if (s.Update.Length > 0)
        {
            var row = TrayUi.Columns(GridLength.Auto, TrayUi.Star);
            row.Margin = new Thickness(0, 12, 0, 0);
            row.Children.Add(new UiDot { Tone = UiTone.Info, Margin = new Thickness(0, 5, 9, 0), VerticalAlignment = VerticalAlignment.Top });
            row.Children.Add(TrayUi.At(TrayUi.Text(s.Update, 12.5, wrap: true), 1));
            root.Children.Add(row);
        }

        var open = (L.T("Öffnen", "Open"), SymbolRegular.Open24, s.Active, true, (Action)(() => Do(() => host?.Open(), true)));
        root.Children.Add(s.Active
            ? TrayUi.ButtonRow((s.PauseIsResume ? L.T("Fortsetzen", "Resume") : "Pause", s.PauseIsResume ? SymbolRegular.Play24 : SymbolRegular.Pause24, false, s.CanPause, () => Do(() => host?.PauseResume(), false)), open)
            : TrayUi.ButtonRow(open, (L.T("Jetzt pflegen", "Maintain now"), SymbolRegular.Flash24, true, s.CanStart, () => Do(() => host?.Start(), false))));
        return TrayUi.Surface(root, TrayUi.CardWidth, 18);
    }

    private static void Running(StackPanel root, TrayState s, DateTime now)
    {
        var sum = TrayUi.Columns(GridLength.Auto, TrayUi.Star);
        var ring = new Grid { Width = 74, Height = 74 };
        ring.Children.Add(new RingGauge { Value = s.ListPercent, Thickness = 8 });
        var pct = TrayUi.Styled(s.PercentText + "\u00A0%", "Num", 18);
        pct.Padding = default;
        pct.HorizontalAlignment = HorizontalAlignment.Center;
        ring.Children.Add(pct);
        sum.Children.Add(ring);

        var lines = new StackPanel { Margin = new Thickness(16, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
        lines.Children.Add(TrayUi.Text(s.FilesText, 13.5, weight: FontWeights.SemiBold, wrap: true));
        var rest = s.RemainingText(now);
        if (s.Phase == TrayPhase.Paused) rest = s.BatteryPaused ? L.T("geht am Netz von selbst weiter", "continues on mains power") : s.AutoPaused ? L.T("geht von selbst weiter, wenn der PC frei ist", "continues on its own when the PC is free") : L.T("angehalten", "on hold");
        else if (rest.Length == 0 && s.Slots.Count == 0 && s.Status.Length > 0) rest = s.Status;
        foreach (var part in rest.Split(" · ", StringSplitOptions.RemoveEmptyEntries).Prepend(s.BusyText))
        {
            if (part.Length == 0) continue;
            var r = TrayUi.Text(part, 12, "Text2", wrap: true);
            r.MaxHeight = 34;
            r.Margin = new Thickness(0, 2, 0, 0);
            lines.Children.Add(r);
        }
        sum.Children.Add(TrayUi.At(lines, 1));
        var box = new Border { Child = sum, Margin = new Thickness(0, 14, 0, 14) };
        box.SetResourceReference(FrameworkElement.StyleProperty, "Inset");
        box.SetResourceReference(Border.BackgroundProperty, "Bg2");
        root.Children.Add(box);

        if (s.Slots.Count == 0) return;
        root.Children.Add(TrayUi.Styled(L.T("LAUFWERKE", "DRIVES"), "Caps"));
        foreach (var slot in s.Slots.OrderBy(x => x.Indeterminate).Take(MaxDrives)) root.Children.Add(SlotRow(slot));
        if (s.Slots.Count > MaxDrives) root.Children.Add(TrayUi.Text(L.T($"und {s.Slots.Count - MaxDrives} weitere", $"and {s.Slots.Count - MaxDrives} more"), 12, "Text2"));
    }

    private static UIElement SlotRow(TraySlot slot)
    {
        var box = new StackPanel { Margin = new Thickness(0, 8, 0, 0) };
        var top = TrayUi.Columns(GridLength.Auto, TrayUi.Star, GridLength.Auto);
        var name = TrayUi.Text(slot.Drive, 13);
        name.MaxWidth = 150;
        top.Children.Add(name);
        var job = TrayUi.Text(slot.Job, 12, "Text2");
        job.Margin = new Thickness(7, 1, 0, 0);
        top.Children.Add(TrayUi.At(job, 1));
        var pct = TrayUi.Styled(slot.PercentText, "Num", 13.5);
        pct.Margin = new Thickness(10, 0, 0, 0);
        top.Children.Add(TrayUi.At(pct, 2));
        box.Children.Add(top);
        var bar = TrayUi.Bar(slot.Indeterminate ? 0 : slot.Percent, UiTone.Teal);
        bar.Margin = new Thickness(0, 5, 0, 3);
        box.Children.Add(bar);
        if (slot.Detail.Length > 0) box.Children.Add(TrayUi.Text(slot.Detail, 12, "Text2"));
        return box;
    }

    /// <summary>So viele Laufwerke zeigt die Karte höchstens, der Rest steht als Zahl darunter.</summary>
    private const int MaxDrives = 8;

    private static void Ready(StackPanel root, TrayState s)
    {
        void Line(string text, double maxHeight = 34)
        {
            if (text.Length == 0) return;
            var t = TrayUi.Text(text, 12, "Text2", wrap: true);
            t.MaxHeight = maxHeight;
            t.Margin = new Thickness(0, root.Children.Count == 1 ? 12 : 4, 0, 0);
            root.Children.Add(t);
        }
        Line(s.LastRun.Length > 0 ? L.T("Letzter Lauf: ", "Last run: ") + s.LastRun : "");
        if (s.Status.Length > 0 && s.Status != s.PhaseText) Line(s.Status, 17);
        for (var i = 0; i < Math.Min(s.Drives.Count, MaxDrives); i++)
        {
            var d = s.Drives[i];
            var row = TrayUi.Columns(GridLength.Auto, TrayUi.Star, new GridLength(96), new GridLength(54));
            row.Height = 28;
            if (i == 0) row.Margin = new Thickness(0, 8, 0, 0);
            row.Children.Add(new UiDot { Tone = d.Tone, Margin = new Thickness(0, 0, 9, 0) });
            var name = TrayUi.Text(d.Name, 13);
            name.Margin = new Thickness(0, 0, 10, 0);
            row.Children.Add(TrayUi.At(name, 1));
            // ab einem Viertel Fragmentierung ist der Balken voll, sonst wären übliche Werte kaum zu sehen
            if (d.Fragmentation is { } f) row.Children.Add(TrayUi.At(TrayUi.Bar(f * 400, d.Tone), 2));
            var value = TrayUi.Styled(d.Fragmentation is { } v ? Fmt.Percent(v) : "–", "Num", 13.5);
            value.HorizontalAlignment = HorizontalAlignment.Right;
            row.Children.Add(TrayUi.At(value, 3));
            root.Children.Add(row);
        }
        if (s.Drives.Count > MaxDrives) Line(L.T($"und {s.Drives.Count - MaxDrives} weitere", $"and {s.Drives.Count - MaxDrives} more"));
    }
}
