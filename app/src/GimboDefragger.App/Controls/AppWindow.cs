using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Shell;
using GimboDefragger.Core.Util;

namespace GimboDefragger.App.Controls;

/// <summary>Fenster der App mit eigener Titelleiste (52 oder 44 hoch): Farben, Schrift und Rand wie das Design; das Aussehen steht in Controls/Styles.xaml.</summary>
public class AppWindow : Window
{
    public AppWindow()
    {
        SetResourceReference(StyleProperty, typeof(AppWindow));
        SourceInitialized += (_, _) =>
        {
            PaintFrame();
            HwndSource.FromHwnd(new WindowInteropHelper(this).Handle)?.AddHook(Hook);
        };
        ThemeBrushes.Changed += PaintFrame;
        Closed += (_, _) => ThemeBrushes.Changed -= PaintFrame;
    }

    /// <summary>Höhe der Titelleiste, an der sich das Fenster ziehen lässt.</summary>
    public double CaptionHeight
    {
        get => WindowChrome.GetWindowChrome(this)?.CaptionHeight ?? 0;
        set => WindowChrome.SetWindowChrome(this, new WindowChrome { CaptionHeight = value, CornerRadius = new CornerRadius(0), GlassFrameThickness = new Thickness(0, 0, 0, 1), ResizeBorderThickness = new Thickness(6), UseAeroCaptionButtons = false });
    }

    /// <summary>Knöpfe rechts oben; meldet sich selbst an, damit Windows 11 am Maximieren-Knopf die Fensteranordnung zeigt.</summary>
    internal CaptionButtons? Buttons { get; set; }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

    /// <summary>Den Rand, den Windows zeichnet, an das Design anpassen (ab Windows 11, davor ohne Wirkung).</summary>
    private void PaintFrame()
    {
        var hwnd = new WindowInteropHelper(this).Handle;
        if (hwnd == IntPtr.Zero) return;
        int dark = Design.IsLight ? 0 : 1, round = 2;
        var c = Design.Color("Stroke2");
        int border = c.R | c.G << 8 | c.B << 16;
        _ = DwmSetWindowAttribute(hwnd, 20, ref dark, sizeof(int));
        _ = DwmSetWindowAttribute(hwnd, 33, ref round, sizeof(int));
        _ = DwmSetWindowAttribute(hwnd, 34, ref border, sizeof(int));
    }

    private const int NcHitTest = 0x84, NcMouseMove = 0xA0, ClientMouseMove = 0x200, NcMouseLeave = 0x2A2, NcLeftDown = 0xA1, NcLeftUp = 0xA2, OnMaxButton = 9, GetMinMaxInfo = 0x24;

    private IntPtr Hook(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == GetMinMaxInfo) LeaveTaskbarStrip(hwnd, lParam);
        if (Buttons is not { } buttons) return IntPtr.Zero;
        switch (msg)
        {
            case NcHitTest when buttons.OverMaximize(new Point((short)(lParam.ToInt64() & 0xFFFF), (short)(lParam.ToInt64() >> 16 & 0xFFFF))):
                handled = true;
                return OnMaxButton;
            case NcMouseMove:
                buttons.HoverMaximize(wParam == OnMaxButton);
                break;
            case NcMouseLeave or ClientMouseMove: // in den Fensterinhalt kommt nur MouseMove
                buttons.HoverMaximize(false);
                break;
            case NcLeftDown when wParam == OnMaxButton:
                handled = true;
                break;
            case NcLeftUp when wParam == OnMaxButton:
                handled = true;
                buttons.ToggleMaximize();
                break;
        }
        return IntPtr.Zero;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MinMaxInfo
    {
        public int ReservedX, ReservedY, Width, Height, X, Y, MinWidth, MinHeight, MaxWidth, MaxHeight;
    }

    /// <summary>
    /// Maximiert ohne Windows-Rahmen deckt der Inhalt den ganzen Bildschirm ab, eine automatisch ausgeblendete Taskleiste käme dann nicht mehr
    /// hervor: an ihrer Seite bleiben zwei Pixel frei. Windows rechnet die Werte selbst vom Haupt- auf den jeweiligen Bildschirm um.
    /// </summary>
    private static void LeaveTaskbarStrip(IntPtr hwnd, IntPtr lParam)
    {
        if (Services.TrayNative.AutoHideEdge(hwnd) is not { } edge) return;
        var info = Marshal.PtrToStructure<MinMaxInfo>(lParam);
        // X und Y sind um die Rahmenbreite negativ; der kleinere Wert zählt, weil Windows die hier gesetzte Lage beim nächsten Mal wieder mitbringt
        int cut = 2 - Math.Min(info.X, info.Y);
        if (edge is Services.TrayNative.Edge.Left or Services.TrayNative.Edge.Right) info.Width -= cut;
        else info.Height -= cut;
        if (edge == Services.TrayNative.Edge.Left) info.X = 2;
        if (edge == Services.TrayNative.Edge.Top) info.Y = 2;
        Marshal.StructureToPtr(info, lParam, false);
    }
}

/// <summary>Minimieren, Maximieren, Schließen im Stil der App; bei <see cref="CloseOnly"/> nur Schließen.</summary>
public sealed class CaptionButtons : StackPanel
{
    private readonly Button _min, _max, _close;
    private AppWindow? _window;

    public CaptionButtons()
    {
        Orientation = Orientation.Horizontal;
        VerticalAlignment = VerticalAlignment.Top;
        _min = Add("\uE921", L.T("Minimieren", "Minimize"), "Caption", () => SystemCommands.MinimizeWindow(_window));
        _max = Add("\uE922", L.T("Maximieren", "Maximize"), "Caption", ToggleMaximize);
        _close = Add("\uE8BB", L.T("Schließen", "Close"), "CaptionClose", () => _window?.Close());
        Loaded += (_, _) =>
        {
            if (_window != null || Window.GetWindow(this) is not AppWindow w) return;
            _window = w;
            if (!CloseOnly) w.Buttons = this;
            w.StateChanged += (_, _) => ShowState();
            ShowState();
        };
    }

    public bool CloseOnly
    {
        get => _min.Visibility != Visibility.Visible;
        set => _min.Visibility = _max.Visibility = value ? Visibility.Collapsed : Visibility.Visible;
    }

    private Button Add(string glyph, string name, string style, Action click)
    {
        var b = new Button { Content = glyph };
        b.SetResourceReference(StyleProperty, style);
        AutomationProperties.SetName(b, name);
        b.Click += (_, _) => click();
        Children.Add(b);
        return b;
    }

    private void ShowState()
    {
        bool max = _window?.WindowState == WindowState.Maximized;
        _max.Content = max ? "\uE923" : "\uE922";
        AutomationProperties.SetName(_max, max ? L.T("Wiederherstellen", "Restore") : L.T("Maximieren", "Maximize"));
    }

    internal bool OverMaximize(Point screen) =>
        _max.IsVisible && PresentationSource.FromVisual(_max) != null && new Rect(_max.RenderSize).Contains(_max.PointFromScreen(screen));

    /// <summary>Über dem Maximieren-Knopf meldet Windows die Maus nur noch als Rahmen, das Hervorheben geschieht deshalb hier.</summary>
    internal void HoverMaximize(bool on) => _max.Tag = on ? "hover" : null;

    internal void ToggleMaximize()
    {
        HoverMaximize(false);
        if (_window == null) return;
        if (_window.WindowState == WindowState.Maximized) SystemCommands.RestoreWindow(_window);
        else SystemCommands.MaximizeWindow(_window);
    }
}
