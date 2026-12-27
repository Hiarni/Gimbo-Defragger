using System.Windows;
using GimboDefragger.App.Controls;
using GimboDefragger.App.ViewModels;
using GimboDefragger.Core.Health;
using GimboDefragger.Core.Util;

namespace GimboDefragger.App.Views;

/// <summary>Alle SMART-Werte eines Laufwerks: NVMe-Health-Protokoll oder ATA-Attributtabelle.</summary>
public partial class SmartWindow
{
    public SmartWindow(DriveViewModel drive)
    {
        InitializeComponent();
        // Esc schließt wie bei anderen Dialogen
        PreviewKeyDown += (_, e) => { if (e.Key == System.Windows.Input.Key.Escape) { Close(); e.Handled = true; } };
        var h = drive.Health ?? new DriveHealth();
        Title = $"SMART · {drive.Name}";
        Bar.Text = Title.ToUpper(L.Culture);
        Head.Kicker = $"{drive.Name} · {drive.KindText}";
        Head.Subtitle = drive.Info.Model;
        var tone = h.State switch { HealthState.Good => UiTone.Ok, HealthState.Warning => UiTone.Warn, HealthState.Bad => UiTone.Error, _ => UiTone.Neutral };
        Head.SetResourceReference(UiPageHeader.KickerBrushProperty, UiTheme.Key(tone));
        State.Text = h.Summary;
        State.Tone = tone;
        if (h.NvmeValues.Count > 0)
        {
            NvmeList.ItemsSource = h.NvmeValues;
            NvmeList.Visibility = Visibility.Visible;
        }
        else if (h.Attributes.Count > 0)
        {
            AtaList.ItemsSource = h.Attributes;
            AtaPanel.Visibility = Visibility.Visible;
        }
        else
        {
            Empty.Visibility = Visibility.Visible;
        }
    }
}

