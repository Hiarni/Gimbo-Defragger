using System.Windows.Controls;

namespace GimboDefragger.App.Views;

/// <summary>
/// Einstellungen in fünf Reitern (Allgemein, Optimieren, Sicherheit, Erweitert, Über), je eine Spalte mit Gruppenkästen.
/// Der offene Reiter bleibt, solange Gimbo läuft (Bindung an <c>SettingsTab</c>); nach dem Start immer „Allgemein“.
/// </summary>
public partial class SettingsView : UserControl
{
    public SettingsView()
    {
        InitializeComponent();
        // Viele Schalter und Felder binden direkt an die Einstellungen: nach jeder Änderung sofort sichern
        PageLayout.AutoSave(this);
    }

    /// <summary>Für Screenshots: einen Reiter zeigen (0 Allgemein … 4 Über).</summary>
    public void ShowTab(int index) => Tabs.SelectedIndex = index;

    /// <summary>Für Screenshots: im aktuellen Reiter ans Ende scrollen.</summary>
    public void ScrollToEnd()
    {
        if (Tabs.SelectedContent is ScrollViewer sv) sv.ScrollToEnd();
    }
}
