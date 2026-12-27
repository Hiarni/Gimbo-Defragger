using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace GimboDefragger.App.Controls;

/// <summary>Einfachauswahl, die nie leer wird: Strg+Klick (links wie rechts) und Strg+Leertaste auf den gewählten Eintrag heben die Auswahl sonst auf.</summary>
public static class KeepSelection
{
    public static readonly DependencyProperty OnProperty = DependencyProperty.RegisterAttached("On", typeof(bool), typeof(KeepSelection), new PropertyMetadata(false, (d, e) =>
    {
        if (d is not ListBox list) return;
        list.PreviewMouseLeftButtonDown -= OnMouse;
        list.PreviewMouseRightButtonDown -= OnMouse;
        list.PreviewKeyDown -= OnKey;
        if (e.NewValue is not true) return;
        list.PreviewMouseLeftButtonDown += OnMouse;
        list.PreviewMouseRightButtonDown += OnMouse;
        list.PreviewKeyDown += OnKey;
    }));

    public static bool GetOn(DependencyObject d) => (bool)d.GetValue(OnProperty);

    public static void SetOn(DependencyObject d, bool value) => d.SetValue(OnProperty, value);

    private static bool Ctrl => (Keyboard.Modifiers & ModifierKeys.Control) != 0;

    private static void OnMouse(object sender, MouseButtonEventArgs e)
    {
        if (Ctrl && HitsSelected(e.OriginalSource as DependencyObject)) e.Handled = true;
    }

    private static void OnKey(object sender, KeyEventArgs e)
    {
        if (Ctrl && e.Key == Key.Space && HitsSelected(e.OriginalSource as DependencyObject)) e.Handled = true;
    }

    /// <summary>Haken und Knöpfe in der Zeile bleiben bedienbar.</summary>
    internal static bool HitsSelected(DependencyObject? d)
    {
        while (d is not (null or ButtonBase or ListBoxItem)) d = d is Visual ? VisualTreeHelper.GetParent(d) : LogicalTreeHelper.GetParent(d);
        return d is ListBoxItem { IsSelected: true };
    }
}
