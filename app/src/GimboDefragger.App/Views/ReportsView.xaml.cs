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
            if (e.ClickCount > 1 && InButton(e.OriginalSource as DependencyObject)) e.Handled = true;
        };
    }

    private static bool InButton(DependencyObject? d)
    {
        for (; d != null && d is not ListBoxItem; d = d is Visual or System.Windows.Media.Media3D.Visual3D ? VisualTreeHelper.GetParent(d) : LogicalTreeHelper.GetParent(d))
            if (d is ButtonBase) return true;
        return false;
    }

    /// <summary>Doppelklick auf einen Bericht öffnet ihn im Browser (nicht auf einem der Knöpfe der Zeile).</summary>
    private void OnReportDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (InButton(e.OriginalSource as DependencyObject)) return;
        if (e.OriginalSource is System.Windows.DependencyObject src && ItemsControl.ContainerFromElement(ReportList, src) is ListBoxItem { DataContext: ReportRow row }
            && DataContext is MainViewModel vm)
            vm.OpenReportCommand.Execute(row);
    }
}
