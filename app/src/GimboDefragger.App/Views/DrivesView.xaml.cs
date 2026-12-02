using System.Windows;
using System.Windows.Controls;
using GimboDefragger.App.Controls;
using GimboDefragger.App.ViewModels;
using GimboDefragger.Core.Model;
using GimboDefragger.Core.Util;

namespace GimboDefragger.App.Views;

public partial class DrivesView : UserControl
{
    private MainViewModel? _vm;

    public DrivesView()
    {
        InitializeComponent();
        Map.MapRequested += cells => _vm?.RequestMap(cells);
        Map.Describe = DescribeCell;
        DataContextChanged += (_, _) => Attach(DataContext as MainViewModel);
        ThemeBrushes.Changed += () => Map.Redraw();
    }

    private void Attach(MainViewModel? vm)
    {
        if (_vm != null)
        {
            _vm.MapChanged -= Map.SetMap;
            _vm.PropertyChanged -= OnVmChanged;
        }
        _vm = vm;
        if (vm == null) return;
        vm.MapChanged += Map.SetMap;
        vm.PropertyChanged += OnVmChanged;
        Map.SetMap(vm.Selected?.Model?.Map);
    }

    private void OnVmChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MainViewModel.BlockSize)) Map.Relayout();
    }

    /// <summary>Menü „Weitere Aktionen“ unter dem Knopf.</summary>
    private void OnMore(object sender, RoutedEventArgs e)
    {
        if (_vm?.Selected is not { } d) return;
        var menu = new ContextMenu { PlacementTarget = MoreButton, Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom, MinWidth = 300 };
        MenuItem Item(string text, string tip, Wpf.Ui.Controls.SymbolRegular icon, System.Windows.Input.ICommand cmd, bool enabled = true)
        {
            var mi = new MenuItem
            {
                Header = text,
                ToolTip = tip,
                Icon = new Wpf.Ui.Controls.SymbolIcon { Symbol = icon, FontSize = 16 },
                Command = cmd,
                IsEnabled = enabled,
            };
            return mi;
        }
        bool hdd = !d.IsSsd;
        menu.Items.Add(Item(L.T("Freien Platz zusammenfassen", "Consolidate free space"),
            L.T("Nur Lücken schließen, ohne den Rest neu zu ordnen", "Only close gaps without reordering the rest"),
            Wpf.Ui.Controls.SymbolRegular.ArrowMinimizeVertical24, _vm.ConsolidateCommand, !d.Blocked));
        menu.Items.Add(Item(L.T("Boot-Optimierung", "Boot optimization"),
            L.T("Windows erstellt das Start-Layout neu, danach kommen die Startdateien in Ladereihenfolge nach vorn (nur Windows-Laufwerk)", "Windows rebuilds the boot layout, then boot files move to the front in load order (Windows drive only)"),
            Wpf.Ui.Controls.SymbolRegular.Rocket24, _vm.BootOptimizeCommand, d.Info.IsSystem && !d.Blocked));
        menu.Items.Add(Item(L.T("MFT optimieren", "Optimize the MFT"),
            L.T("Fügt die Master File Table (Inhaltsverzeichnis von NTFS) zu einem Stück zusammen", "Joins the Master File Table (the NTFS index) into one piece"),
            Wpf.Ui.Controls.SymbolRegular.Database24, _vm.MftOptimizeCommand, d.Info.IsNtfs && !d.Blocked));
        menu.Items.Add(new Separator());
        menu.Items.Add(Item(hdd ? L.T("Defragmentieren (nur zersplitterte Dateien)", "Defragment (split files only)") : L.T("Defragmentieren (sehr zersplitterte Dateien)", "Defragment (heavily split files)"),
            L.T("Fügt zersplitterte Dateien zusammen, ohne sonst etwas umzuordnen", "Joins split files without reordering anything else"),
            Wpf.Ui.Controls.SymbolRegular.PuzzlePiece24, _vm.DefragmentCommand));
        if (d.IsSsd)
            menu.Items.Add(Item(L.T("TRIM ausführen", "Run TRIM"), L.T("Meldet der SSD alle freien Bereiche", "Tells the SSD about all free areas"), Wpf.Ui.Controls.SymbolRegular.Flash24, _vm.TrimCommand, d.CanTrim));
        menu.IsOpen = true;
    }

    /// <summary>Inhalt beim Darüberfahren über ein Kästchen: Bereich, Anteile, Dateien darin.</summary>
    private object? DescribeCell(ClusterMap map, int cell)
    {
        var model = _vm?.Selected?.Model;
        if (model == null) return null;
        long start = map.CellStart(cell), len = map.CellLength(cell);
        long cs = model.Info.ClusterSize;
        var panel = new StackPanel { MaxWidth = 440 };
        panel.Children.Add(new TextBlock { Text = L.T($"Kästchen {cell + 1:N0}", $"Block {cell + 1:N0}"), FontWeight = FontWeights.SemiBold, FontSize = 13 });
        panel.Children.Add(new TextBlock
        {
            Text = L.T($"Cluster {start:N0} bis {start + len - 1:N0} · {Fmt.Bytes(len * cs)} · bei {Fmt.Percent((double)start / model.TotalClusters, 0)} der Platte",
                       $"clusters {start:N0} to {start + len - 1:N0} · {Fmt.Bytes(len * cs)} · at {Fmt.Percent((double)start / model.TotalClusters, 0)} of the disk"),
            FontSize = 11.5,
            Opacity = 0.8,
            Margin = new Thickness(0, 0, 0, 6),
        });
        lock (map.Sync)
        {
            foreach (var k in Palette.Legend)
            {
                long c = map.Count(cell, k);
                if (c <= 0) continue;
                var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 1, 0, 1) };
                row.Children.Add(new Border { Width = 10, Height = 10, CornerRadius = new CornerRadius(2), Background = Palette.BrushOf(k), Margin = new Thickness(0, 0, 6, 0), VerticalAlignment = VerticalAlignment.Center });
                row.Children.Add(new TextBlock { Text = $"{ClusterKinds.Name(k)}  {Fmt.Percent((double)c / len, 0)}", FontSize = 12 });
                panel.Children.Add(row);
            }
        }
        var files = model.FilesIn(start, len, 7);
        if (files.Count > 0)
        {
            panel.Children.Add(new TextBlock { Text = L.T("Dateien darin", "Files in it"), FontWeight = FontWeights.SemiBold, FontSize = 12, Margin = new Thickness(0, 8, 0, 2) });
            foreach (var f in files.Take(6))
            {
                string text = model.PathOf(f);
                if (f.Fragments > 1) text += L.T($"  ({f.Fragments} Teile)", $"  ({f.Fragments} pieces)");
                panel.Children.Add(new TextBlock { Text = text, FontSize = 11.5, TextTrimming = TextTrimming.CharacterEllipsis });
            }
            if (files.Count > 6) panel.Children.Add(new TextBlock { Text = "…", FontSize = 11.5 });
        }
        return panel;
    }
}
