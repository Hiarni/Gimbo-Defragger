using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using Wpf.Ui.Controls;

namespace GimboDefragger.App.Controls;

public sealed class SettingCard : ContentControl
{

    public static readonly DependencyProperty HeaderProperty =
        DependencyProperty.Register(nameof(Header), typeof(string), typeof(SettingCard), new PropertyMetadata(""));

    public static readonly DependencyProperty DescriptionProperty =
        DependencyProperty.Register(nameof(Description), typeof(string), typeof(SettingCard), new PropertyMetadata(""));

    public static readonly DependencyProperty IconProperty =
        DependencyProperty.Register(nameof(Icon), typeof(SymbolRegular), typeof(SettingCard), new PropertyMetadata(SymbolRegular.Empty));

    public static readonly DependencyProperty ToneProperty =
        DependencyProperty.Register(nameof(Tone), typeof(UiTone), typeof(SettingCard), new PropertyMetadata(UiTone.Accent));

    public static readonly DependencyProperty WideProperty =
        DependencyProperty.Register(nameof(Wide), typeof(bool), typeof(SettingCard), new PropertyMetadata(false));

    /// <summary>
    /// Sprachausgabe: das Eingabefeld heißt wie die Karte, sonst hört man nur „Umschalter, Aus“ oder „Bearbeiten“. Erst hier,
    /// wenn der Inhalt fertig aufgebaut ist (auch das Feld in einem Panel); Knöpfe mit Text (auch Wochentage) behalten ihn.
    /// </summary>
    protected override void OnInitialized(EventArgs e)
    {
        base.OnInitialized(e);
        var field = Content switch
        {
            Panel p => p.Children.OfType<Control>().FirstOrDefault(c => c is System.Windows.Controls.TextBox or System.Windows.Controls.ComboBox or ToggleButton),
            Control c => c,
            _ => null,
        };
        if (field is null or ButtonBase { Content: not null }) return;
        if (field.ReadLocalValue(AutomationProperties.NameProperty) == DependencyProperty.UnsetValue)
            field.SetBinding(AutomationProperties.NameProperty, new Binding(nameof(Header)) { Source = this });
    }

    public string Header
    {
        get => (string)GetValue(HeaderProperty);
        set => SetValue(HeaderProperty, value);
    }

    public string Description
    {
        get => (string)GetValue(DescriptionProperty);
        set => SetValue(DescriptionProperty, value);
    }

    public SymbolRegular Icon
    {
        get => (SymbolRegular)GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    /// <summary>Farbe des Symbol-Kreises (nur mit den Ui-Stilen, siehe UiStyles.xaml).</summary>
    public UiTone Tone
    {
        get => (UiTone)GetValue(ToneProperty);
        set => SetValue(ToneProperty, value);
    }

    public bool Wide
    {
        get => (bool)GetValue(WideProperty);
        set => SetValue(WideProperty, value);
    }

    /// <summary>Steht in einer <see cref="SettingGroup"/>: als Zeile mit Trennlinie statt als eigene Karte (geerbt).</summary>
    public static readonly DependencyProperty GroupedProperty =
        SettingGroup.GroupedProperty.AddOwner(typeof(SettingCard),
            new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.Inherits));

    public bool Grouped
    {
        get => (bool)GetValue(GroupedProperty);
        set => SetValue(GroupedProperty, value);
    }

    /// <summary>Hängt von der Zeile darüber ab: eingerückt, ohne Symbol.</summary>
    public static readonly DependencyProperty SubProperty =
        DependencyProperty.Register(nameof(Sub), typeof(bool), typeof(SettingCard), new PropertyMetadata(false));

    public bool Sub
    {
        get => (bool)GetValue(SubProperty);
        set => SetValue(SubProperty, value);
    }

    /// <summary>Ausführliche Erklärung: erscheint als Tooltip über der ganzen Zeile, ein kleines Info-Symbol zeigt, dass es sie gibt.</summary>
    public static readonly DependencyProperty HelpProperty =
        DependencyProperty.Register(nameof(Help), typeof(string), typeof(SettingCard), new PropertyMetadata("", OnHelpChanged));

    public string Help
    {
        get => (string)GetValue(HelpProperty);
        set => SetValue(HelpProperty, value);
    }

    private static void OnHelpChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var card = (SettingCard)d;
        if (e.NewValue is string { Length: > 0 } text)
        {
            card.ToolTip = new System.Windows.Controls.ToolTip
            {
                Content = new System.Windows.Controls.TextBlock { Text = text, TextWrapping = TextWrapping.Wrap, MaxWidth = 380 },
            };
            ToolTipService.SetShowDuration(card, 60000);
            ToolTipService.SetInitialShowDelay(card, 350);
            // gerade ausgegraute (abhängige) Zeilen erklären im Tooltip, warum sie aus sind
            ToolTipService.SetShowOnDisabled(card, true);
        }
        else card.ClearValue(ToolTipProperty);
    }
}
