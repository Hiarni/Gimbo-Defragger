using System.Reflection;
using System.Windows;
using GimboDefragger.Core.Util;

namespace GimboDefragger.App.Views;

/// <summary>Lizenz des Programms und Hinweise zu den enthaltenen Bibliotheken, aus der EXE gelesen (auch offline).</summary>
public partial class LicensesWindow
{
    public LicensesWindow()
    {
        InitializeComponent();
        // Esc schließt wie bei anderen Dialogen
        PreviewKeyDown += (_, e) => { if (e.Key == System.Windows.Input.Key.Escape) { Close(); e.Handled = true; } };
        Title = L.T("Lizenzen", "Licenses");
        Bar.Title = Title;
        Head.Title = L.T("Lizenzen und Hinweise", "Licenses and notices");
        Head.Subtitle = L.T("Gimbo Defragger steht unter der MIT-Lizenz und wird ohne Gewähr bereitgestellt.",
            "Gimbo Defragger is licensed under the MIT License and provided without warranty.");
        BtnNotices.Content = L.T("Drittanbieter", "Third parties");
        BtnLicense.Content = L.T("Lizenz", "License");
        OnNotices(null, null);
    }

    public static string Read(string name)
    {
        try
        {
            using var s = Assembly.GetExecutingAssembly().GetManifestResourceStream(name);
            if (s == null) return "";
            using var r = new StreamReader(s);
            return r.ReadToEnd();
        }
        catch { return ""; }
    }

    private void Show(string name, bool primaryNotices)
    {
        Body.Text = Read(name);
        Body.ScrollToHome();
        BtnNotices.Appearance = primaryNotices ? Wpf.Ui.Controls.ControlAppearance.Primary : Wpf.Ui.Controls.ControlAppearance.Secondary;
        BtnLicense.Appearance = primaryNotices ? Wpf.Ui.Controls.ControlAppearance.Secondary : Wpf.Ui.Controls.ControlAppearance.Primary;
    }

    private void OnNotices(object? sender, RoutedEventArgs? e) => Show("THIRD-PARTY-NOTICES.txt", true);
    private void OnLicense(object sender, RoutedEventArgs e) => Show("LICENSE.txt", false);
}
