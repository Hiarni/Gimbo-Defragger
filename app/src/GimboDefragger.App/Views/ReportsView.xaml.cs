using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using GimboDefragger.App.ViewModels;

namespace GimboDefragger.App.Views;

public partial class ReportsView : UserControl
{
    public ReportsView()
    {
        InitializeComponent();
        // Doppelklick auf einen Knopf der Zeile: der zweite Klick soll keinen Knopf mehr drücken (nach dem Löschen
        // rutscht der nächste Bericht an dieselbe Stelle und würde sonst mit gelöscht)
        ReportList.PreviewMouseLeftButtonDown += (_, e) =>
        {
            if (e.ClickCount > 1 && Controls.TrayUi.InButton(e.OriginalSource as DependencyObject)) e.Handled = true;
        };
    }

    /// <summary>Doppelklick auf einen Bericht öffnet ihn (nicht auf einem der Knöpfe der Zeile).</summary>
    private void OnReportDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (Controls.TrayUi.InButton(e.OriginalSource as DependencyObject)) return;
        if (e.OriginalSource is System.Windows.DependencyObject src && ItemsControl.ContainerFromElement(ReportList, src) is ListBoxItem { DataContext: ReportRow row }
            && DataContext is MainViewModel vm)
            vm.OpenReportCommand.Execute(row);
    }
}
