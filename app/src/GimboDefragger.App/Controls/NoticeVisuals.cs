using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using GimboDefragger.App.Services;
using GimboDefragger.Core.Util;
using Wpf.Ui.Controls;
using Button = Wpf.Ui.Controls.Button;
using TextBlock = System.Windows.Controls.TextBlock;

namespace GimboDefragger.App.Controls;

/// <summary>Hinweiskarte als Rückfall, wenn Windows-Benachrichtigungen nicht gehen.</summary>
internal static class NoticeCard
{
    public static Border Build(Notice n, Action<string> act, Action close)
    {
        var (tone, symbol) = Look(n.Kind);
        var x = new Button
        {
            Icon = new SymbolIcon { Symbol = SymbolRegular.Dismiss24, FontSize = 14 },
            Appearance = ControlAppearance.Transparent,
            Margin = new Thickness(8, -8, -8, -8),
            Focusable = false,
            ToolTip = L.T("Schließen", "Close"),
        };
        System.Windows.Automation.AutomationProperties.SetName(x, L.T("Schließen", "Close"));
        x.Click += (_, _) => close();
        var line = TrayUi.Columns(TrayUi.Star, GridLength.Auto);
        line.Children.Add(TrayUi.Text($"{App.Title} · {n.Time.ToString("HH:mm", L.Culture)}", 12, "Text2"));
        line.Children.Add(TrayUi.At(x, 1));

        var texts = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        texts.Children.Add(line);
        var title = TrayUi.Styled(n.Title, "H2", 15);
        title.TextWrapping = TextWrapping.Wrap;
        title.Margin = new Thickness(0, 1, 0, 0);
        texts.Children.Add(title);
        if (n.Text.Length > 0)
        {
            var t = TrayUi.Text(n.Text, 12.5, "Text2", wrap: true);
            t.MaxHeight = 88;
            t.Margin = new Thickness(0, 2, 0, 0);
            texts.Children.Add(t);
        }
        var head = TrayUi.TintedHead(tone, TrayUi.Tile(symbol, tone, round: true), texts);
        head.Padding = new Thickness(18, 16, 18, 16);
        var root = new StackPanel();
        root.Children.Add(head);

        var body = new StackPanel { Margin = new Thickness(18, 14, 18, 16) };
        if (n.Counts is { Any: true } c)
        {
            var bar = TrayUi.StackBar(c);
            bar.Margin = new Thickness(0, 0, 0, 9);
            body.Children.Add(bar);
            var legend = new WrapPanel();
            foreach (var (count, dot, label) in TrayUi.Segments(c)) legend.Children.Add(Entry(dot, count.ToString("N0", L.Culture) + " " + label));
            if (c.HasGain) legend.Children.Add(TrayUi.Styled(c.Gain, "Num", 13));
            body.Children.Add(legend);
        }
        var buttons = Notifier.Buttons(n);
        if (buttons.Count > 0)
        {
            // der erste ist der Hauptknopf und steht ganz rechts
            var row = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, n.Counts is { Any: true } ? 6 : -6, 0, 0) };
            for (var i = buttons.Count - 1; i >= 0; i--)
            {
                var (label, action) = buttons[i];
                var b = new Button { Content = label, Focusable = false, Appearance = i == 0 ? ControlAppearance.Primary : ControlAppearance.Secondary, Margin = new Thickness(10, 6, 0, 0) };
                b.Click += (_, _) => act(action);
                row.Children.Add(b);
            }
            body.Children.Add(row);
        }
        root.Children.Add(body);
        return TrayUi.Surface(root, 390, 0);
    }

    private static StackPanel Entry(UiTone dot, string text)
    {
        var item = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 14, 2) };
        item.Children.Add(new UiDot { Tone = dot, Margin = new Thickness(0, 0, 6, 0) });
        item.Children.Add(TrayUi.Text(text, 12, "Text2"));
        return item;
    }

    public static (UiTone Tone, SymbolRegular Symbol) Look(NoticeKind kind) => kind switch
    {
        NoticeKind.Done => (UiTone.Ok, SymbolRegular.Checkmark24),
        NoticeKind.Warning => (UiTone.Warn, SymbolRegular.Warning24),
        NoticeKind.Error => (UiTone.Error, SymbolRegular.ErrorCircle24),
        NoticeKind.Update => (UiTone.Info, SymbolRegular.ArrowDownload24),
        _ => (UiTone.Info, SymbolRegular.Info24),
    };
}

/// <summary>Bilder für Windows-Benachrichtigungen; hell/dunkel nach Windows, denn Windows zeigt sie im Windows-Design, nicht im Design des Programms.</summary>
internal static class ToastImages
{
    private const double Scale = 2;

    public static void SavePng(FrameworkElement e, double width, double height, string file)
    {
        e.Measure(new Size(width, height > 0 ? height : double.PositiveInfinity));
        if (height <= 0) height = Math.Ceiling(e.DesiredSize.Height);
        e.Arrange(new Rect(0, 0, width, height));
        e.UpdateLayout();
        var rtb = new RenderTargetBitmap((int)Math.Ceiling(width * Scale), (int)Math.Ceiling(height * Scale), 96 * Scale, 96 * Scale, PixelFormats.Pbgra32);
        rtb.Render(e);
        var enc = new PngBitmapEncoder();
        enc.Frames.Add(BitmapFrame.Create(rtb));
        var tmp = file + ".tmp";
        File.Delete(tmp); // eine vorab gelegte Verknüpfung nur entfernen, nie durch sie schreiben
        using (var fs = new FileStream(tmp, FileMode.CreateNew)) enc.Save(fs);
        File.Move(tmp, file, true);
    }

    /// <summary>Runder Statuskreis mit Symbol, gezeichnet (nicht aus der Symbolschrift), damit er überall gleich aussieht.</summary>
    public static FrameworkElement StatusLogo(NoticeKind kind)
    {
        // die Farben des hellen Designs tragen ein weißes Zeichen mit mindestens 4,5:1
        var fill = ThemeBrushes.Fixed(NoticeCard.Look(kind).Tone, light: true);
        var g = new Grid { Width = 48, Height = 48 };
        g.Children.Add(new Ellipse { Fill = fill });
        var pen = new Pen(Brushes.White, 4.5) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round, LineJoin = PenLineJoin.Round };
        Geometry geo = kind switch
        {
            NoticeKind.Done => Geometry.Parse("M 14,25 L 21,32 L 34,17"),
            NoticeKind.Warning => Geometry.Parse("M 24,13 L 24,27 M 24,34.5 L 24,35"),
            NoticeKind.Error => Geometry.Parse("M 16,16 L 32,32 M 32,16 L 16,32"),
            NoticeKind.Update => Geometry.Parse("M 24,13 L 24,31 M 17,24 L 24,31 L 31,24 M 15,36 L 33,36"),
            _ => Geometry.Parse("M 24,22 L 24,34 M 24,14.5 L 24,15"),
        };
        g.Children.Add(new System.Windows.Shapes.Path { Data = geo, Stroke = pen.Brush, StrokeThickness = pen.Thickness, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, StrokeLineJoin = PenLineJoin.Round });
        return g;
    }

    /// <summary>Balken mit Zahlen für „Lauf fertig“: durchsichtiger Grund, Schrift passend zum Windows-Design.</summary>
    public static FrameworkElement Summary(RunCounts c, bool light)
    {
        var look = light ? Look.Light : Look.Dark;
        var primary = new SolidColorBrush(Design.Color("Text1", look));
        var secondary = new SolidColorBrush(Design.Color("Text2", look));
        var root = new StackPanel { Margin = new Thickness(2, 4, 2, 4) };
        root.Children.Add(TrayUi.StackBar(c, 10, light));

        // Zahlen unter dem Balken (umbrechend), darunter der Gewinn: ein Toast ist nur etwa 360 Pixel breit.
        var legend = new WrapPanel { Margin = new Thickness(0, 8, 0, 0) };
        foreach (var (count, tone, label) in TrayUi.Segments(c))
        {
            var item = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 2, 14, 2) };
            item.Children.Add(new Ellipse { Width = 10, Height = 10, Fill = ThemeBrushes.Fixed(tone, light), Margin = new Thickness(0, 1, 6, 0), VerticalAlignment = VerticalAlignment.Center });
            item.Children.Add(new TextBlock { Text = count.ToString("N0", L.Culture), FontSize = 14, FontWeight = FontWeights.SemiBold, Foreground = primary, VerticalAlignment = VerticalAlignment.Center });
            item.Children.Add(new TextBlock { Text = " " + label, FontSize = 14, Foreground = secondary, VerticalAlignment = VerticalAlignment.Center });
            legend.Children.Add(item);
        }
        root.Children.Add(legend);
        if (c.HasGain)
        {
            root.Children.Add(new TextBlock
            {
                Text = c.Gain,
                FontSize = 14,
                FontWeight = FontWeights.SemiBold,
                Foreground = primary,
                Margin = new Thickness(0, 4, 0, 0),
            });
        }
        TextOptions.SetTextFormattingMode(root, TextFormattingMode.Ideal);
        if (Application.Current.TryFindResource("UiFont") is FontFamily font) System.Windows.Documents.TextElement.SetFontFamily(root, font);
        TextOptions.SetTextRenderingMode(root, TextRenderingMode.Grayscale);
        return new Border { Background = Brushes.Transparent, Child = root, Width = SummaryWidth };
    }

    public const double SummaryWidth = 364;
    /// <summary>0: Höhe nach Inhalt.</summary>
    public const double SummaryHeight = 0;
}
