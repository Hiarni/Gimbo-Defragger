using System.Windows.Controls;

namespace GimboDefragger.App.Views;

/// <summary>Zeitplan und Automatik wie die Einstellungen aufgebaut (<see cref="PageLayout"/>): links wann gepflegt wird, rechts was die Automatik tut.</summary>
public partial class ScheduleView : UserControl
{
    public ScheduleView()
    {
        InitializeComponent();
        PageLayout.TwoColumns(Scroller, Layout, ColGap, ColRight, RightCol);
        // „Pausieren, solange jemand arbeitet“ und Co. binden direkt an die Einstellungen: sofort sichern
        PageLayout.AutoSave(this);
    }
}
