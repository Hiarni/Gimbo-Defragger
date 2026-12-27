using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using GimboDefragger.App.Controls;
using GimboDefragger.Core.Util;
using Wpf.Ui.Controls;
using TextBlock = System.Windows.Controls.TextBlock;

namespace GimboDefragger.App;

public enum DialogKind
{
    Info,
    Question,
    Warning,
}

/// <summary>Statt MessageBox: deren Knöpfe folgen der Windows-Sprache, und sie bleibt bei dunkler App hell. Texte kommen übersetzt (L.T).</summary>
internal static class Dialog
{
    /// <summary>Rückfrage; die Knöpfe sagen, was passiert. <paramref name="defaultNo"/>: Enter wählt den ungefährlichen. <paramref name="danger"/>: löscht oder ersetzt etwas, roter Knopf.</summary>
    public static bool Ask(string text, string yes, string no, DialogKind kind = DialogKind.Question, bool defaultNo = false, bool danger = false) =>
        Show(new DialogWindow(text, kind, yes, no, defaultNo || danger, danger));

    public static void Info(string text, DialogKind kind = DialogKind.Info) => Show(new DialogWindow(text, kind, L.T("Schließen", "Close"), null, false, false));

    private static bool Show(DialogWindow window)
    {
        if (FindOwner() is { } owner)
        {
            // Während des Schließens (Rückfrage beim Beenden) ist das Hauptfenster noch gültig; scheitert es doch, ohne Besitzer.
            try { window.Owner = owner; } catch (InvalidOperationException) { }
        }
        window.WindowStartupLocation = window.Owner is null ? WindowStartupLocation.CenterScreen : WindowStartupLocation.CenterOwner;
        window.ShowInTaskbar = window.Owner is null;
        return window.ShowDialog() == true;
    }

    private static Window? FindOwner()
    {
        if (Application.Current is not { } app) return null;
        return app.Windows.OfType<Window>().FirstOrDefault(w => w.IsActive && w.IsVisible && w is not DialogWindow)
               ?? (app.MainWindow is { IsVisible: true } main ? main : null);
    }
}

internal sealed class DialogWindow : AppWindow
{
    public DialogWindow(string text, DialogKind kind, string yes, string? no, bool defaultNo, bool danger)
    {
        Title = App.Title;
        Icon = Application.Current?.MainWindow?.Icon;
        SizeToContent = SizeToContent.Height;
        ResizeMode = ResizeMode.NoResize;
        WindowStyle = WindowStyle.None;
        CaptionHeight = 0;
        Width = 480;
        SetResourceReference(BackgroundProperty, "Bg1");

        var (tone, symbol) = danger ? (UiTone.Error, SymbolRegular.Delete24) : kind switch
        {
            DialogKind.Warning => (UiTone.Warn, SymbolRegular.Warning24),
            DialogKind.Question => (UiTone.Info, SymbolRegular.QuestionCircle24),
            _ => (UiTone.Info, SymbolRegular.Info24),
        };
        var (heading, body) = Split(text, kind);
        var title = TrayUi.Styled(heading, "H2", 17);
        title.TextWrapping = TextWrapping.Wrap;
        var head = TrayUi.TintedHead(tone, TrayUi.Tile(symbol, tone, round: false), title);
        head.Padding = new Thickness(22, 20, 22, 20);
        head.MouseLeftButtonDown += (_, e) => { if (e.ButtonState == MouseButtonState.Pressed) DragMove(); };

        var message = new TextBlock { Text = body, TextWrapping = TextWrapping.Wrap, FontSize = 13.5, LineHeight = 21 };
        message.SetResourceReference(TextBlock.ForegroundProperty, "Text2");
        // Lange Texte (z. B. viele Hinweise zur Gesundheit) scrollen, statt über den Bildschirm hinauszuwachsen.
        var scroll = new ScrollViewer
        {
            Content = message,
            Margin = new Thickness(22, 16, 14, 0),
            Padding = new Thickness(0, 0, 8, 0),
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            MaxHeight = Math.Max(200, SystemParameters.WorkArea.Height * 0.6),
            Focusable = false,
            Visibility = body.Length > 0 ? Visibility.Visible : Visibility.Collapsed,
        };

        var yesButton = NewButton(yes, true, danger ? ControlAppearance.Danger : ControlAppearance.Primary);
        var buttons = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(12, 14, 22, 20) };
        var first = yesButton;
        if (no is null) yesButton.IsCancel = true;
        else
        {
            var noButton = NewButton(no, false, ControlAppearance.Secondary);
            noButton.IsCancel = true;
            buttons.Children.Add(noButton);
            if (defaultNo) first = noButton;
        }
        buttons.Children.Add(yesButton);
        first.IsDefault = true;

        var root = new StackPanel();
        root.Children.Add(head);
        root.Children.Add(scroll);
        root.Children.Add(buttons);
        Content = root;
        Loaded += (_, _) => first.Focus();
    }

    /// <summary>Kurzer erster Absatz mit weiterem Text: Überschrift; sonst eine Überschrift passend zur Art.</summary>
    internal static (string Heading, string Body) Split(string text, DialogKind kind)
    {
        text = text.Trim();
        var cut = text.IndexOf("\n\n", StringComparison.Ordinal);
        if (cut > 0 && cut <= 120 && text[..cut].IndexOf('\n') < 0)
            return (text[..cut], text[(cut + 2)..].Trim());
        var heading = kind switch
        {
            DialogKind.Warning => L.T("Achtung", "Attention"),
            DialogKind.Question => L.T("Bitte bestätigen", "Please confirm"),
            _ => L.T("Hinweis", "Note"),
        };
        return (heading, text);
    }

    private Wpf.Ui.Controls.Button NewButton(string text, bool result, ControlAppearance look)
    {
        // Als TextBlock, damit ein Unterstrich im Text nicht als Zugriffstaste verschluckt wird.
        var b = new Wpf.Ui.Controls.Button { Content = new TextBlock { Text = text }, MinWidth = 100, Margin = new Thickness(10, 10, 0, 0), Appearance = look };
        AutomationProperties.SetName(b, text);
        b.Click += (_, _) => DialogResult = result;
        return b;
    }
}
