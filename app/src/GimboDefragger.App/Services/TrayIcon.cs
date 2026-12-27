using System.Runtime.InteropServices;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls.Primitives;
using System.Windows.Interop;
using System.Windows.Threading;
using GimboDefragger.App.Controls;
using GimboDefragger.Core.Util;
using Forms = System.Windows.Forms;

namespace GimboDefragger.App.Services;

/// <summary>Symbol im Infobereich: Linksklick schaltet eine Karte mit dem Fortschritt, Doppelklick öffnet das Fenster, Rechtsklick ein Menü im Stil des Programms.</summary>
public sealed class TrayIcon : IDisposable
{
    /// <summary>So lange bleibt die Karte, wenn die Maus weder über Symbol noch Karte ist (sonst bis zum Klick daneben).</summary>
    private const int AwayMs = 6000;

    private readonly ITrayHost _host;
    private readonly Notifier _notices;
    private System.Drawing.Icon _iconImage;
    private int _iconPx;
    private readonly DispatcherTimer _iconCheck;
    private readonly ShellIcon _shell;
    private readonly DispatcherTimer _click;
    private readonly DispatcherTimer _watch;
    private readonly DispatcherTimer _tip;
    private FlyoutWindow? _card;
    private System.Windows.Controls.ContextMenu? _menu;
    private TrayNative.Point _lastPoint;
    private long _lastMove;
    private long _awaySince;
    private long _dblClickAt;
    private bool _buttonWasDown;
    private int _ticks;
    private bool _visible;
    private bool _disposed;

    public TrayIcon(ITrayHost host, Notifier notices)
    {
        _host = host;
        _notices = notices;
        _iconPx = Forms.SystemInformation.SmallIconSize.Width;
        _iconImage = LoadIcon(_iconPx);
        _shell = new ShellIcon(_iconImage.Handle, App.Title, text => Debug.WriteLine(text));
        _shell.Message += OnMessage;
        _shell.AddedChanged += _ => RaiseAvailable();
        // Skalierung geändert: Symbol in passender Größe neu laden, sonst unscharf; kurz danach und gesammelt, Windows schickt oft mehrere Meldungen.
        _iconCheck = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
        _iconCheck.Tick += (_, _) => { _iconCheck.Stop(); UpdateIconSize(); };
        _shell.IconSizeMayHaveChanged += () => { _iconCheck.Stop(); _iconCheck.Start(); };
        UpdateIconSize(); // die Größe beim Start kann schon von der beim Anmelden abweichen
        // Ein einfacher Klick zählt erst, wenn kein Doppelklick mehr kommen kann (sonst blitzt die Karte vor dem Fenster auf)
        _click = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(Math.Clamp(Forms.SystemInformation.DoubleClickTime, 200, 900)) };
        _click.Tick += (_, _) => { _click.Stop(); ToggleCard(); };
        _watch = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(150) };
        _watch.Tick += (_, _) => Watch();
        _tip = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };
        _tip.Tick += (_, _) => UpdateTip();
        _notices.Anchor = () => _visible ? _shell.Bounds() : null;
    }

    /// <summary>Ob das Symbol nach Wunsch des Nutzers sichtbar ist. Ob es wirklich da ist: <see cref="Available"/>.</summary>
    public bool Visible
    {
        get => _visible;
        set
        {
            _visible = value;
            _shell.Visible = value;
            if (value) { UpdateTip(); _tip.Start(); }
            else { _tip.Stop(); HideCard(); }
            RaiseAvailable();
        }
    }

    /// <summary>Gewünscht und wirklich im Infobereich: nur dann darf sich das Fenster dorthin verstecken, sonst wäre das Programm nicht erreichbar.</summary>
    public bool Available => !_disposed && _visible && _shell.Added;

    public event Action<bool>? AvailableChanged;

    private bool _lastAvailable;

    private void RaiseAvailable()
    {
        var now = Available;
        if (now == _lastAvailable) return;
        _lastAvailable = now;
        if (!now) HideCard();
        AvailableChanged?.Invoke(now);
    }

    private static System.Drawing.Icon LoadIcon(int px)
    {
        var info = System.Windows.Application.GetResourceStream(new Uri("pack://application:,,,/GimboDefragger;component/Assets/GimboDefragger-tray.ico"));
        using var s = info!.Stream;
        return new System.Drawing.Icon(s, new System.Drawing.Size(px, px));
    }

    /// <summary>Symbol in der Größe laden, die Windows für die aktuelle Skalierung erwartet (nur wenn sie sich geändert hat).</summary>
    private void UpdateIconSize()
    {
        if (_disposed) return;
        int px = TrayNative.SmallIconPx(_shell.Handle);
        if (px <= 0 || px == _iconPx) return;
        System.Drawing.Icon fresh;
        try { fresh = LoadIcon(px); }
        catch (Exception ex) { Debug.WriteLine("Symbol im Infobereich: " + ex.Message); return; }
        var old = _iconImage;
        _iconImage = fresh;
        _iconPx = px;
        _shell.SetIcon(fresh.Handle);
        _drawn = null;
        FreeRing();
        old.Dispose(); // erst nach dem Umstellen, damit der Explorer nie ein freigegebenes Bild bekommt
    }

    private IntPtr _ring;
    private (int Percent, bool Paused)? _drawn;

    [DllImport("user32.dll")]
    private static extern bool DestroyIcon(IntPtr icon);

    private void FreeRing()
    {
        if (_ring != IntPtr.Zero) DestroyIcon(_ring);
        _ring = IntPtr.Zero;
    }

    /// <summary>Während eines Laufs das Symbol mit Fortschrittsring zeigen, danach wieder das normale.</summary>
    private void UpdateRing(TrayState s)
    {
        // in Zwanzigsteln: feinere Schritte sieht man bei 16 bis 32 Pixeln nicht
        (int, bool)? want = s.Active ? ((int)(double.IsNaN(s.ListPercent) ? 0 : Math.Clamp(s.ListPercent, 0, 100)) / 5 * 5, s.Phase == TrayPhase.Paused) : null;
        if (want == _drawn) return;
        IntPtr old = _ring;
        _ring = IntPtr.Zero;
        if (want is { } w)
            using (var bmp = Draw(_iconPx, w.Item1, w.Item2)) _ring = bmp.GetHicon();
        _shell.SetIcon(_ring != IntPtr.Zero ? _ring : _iconImage.Handle);
        _drawn = want;
        if (old != IntPtr.Zero) DestroyIcon(old); // erst nach dem Umstellen
    }

    /// <summary>Kleines Logo im Ring, blau beim Laufen, gelb in der Pause; auf heller und dunkler Taskleiste lesbar.</summary>
    internal static System.Drawing.Bitmap Draw(int px, int percent, bool paused)
    {
        var bmp = new System.Drawing.Bitmap(px, px, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
        using var g = System.Drawing.Graphics.FromImage(bmp);
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
        g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.HighQuality;
        float width = Math.Max(2f, px / 8f), inner = width + Math.Max(1f, px / 16f);
        var ring = new System.Drawing.RectangleF(width / 2, width / 2, px - width, px - width);
        using (var track = new System.Drawing.Pen(System.Drawing.Color.FromArgb(110, 128, 136, 152), width)) g.DrawEllipse(track, ring);
        using (var fill = new System.Drawing.Pen(paused ? System.Drawing.Color.FromArgb(0xE0, 0x9A, 0x1A) : System.Drawing.Color.FromArgb(0x4F, 0x8B, 0xEF), width))
            g.DrawArc(fill, ring, -90, 3.6f * Math.Max(2, percent));
        using var logo = LoadIcon(32);
        using var image = logo.ToBitmap();
        g.DrawImage(image, new System.Drawing.RectangleF(inner, inner, px - 2 * inner, px - 2 * inner));
        return bmp;
    }

    private void OnMessage(int msg, int x, int y)
    {
        if (_disposed) return;
        switch (msg)
        {
            case ShellIcon.WmMouseMove:
                _lastPoint = new TrayNative.Point { X = x, Y = y };
                _lastMove = Environment.TickCount64;
                break;
            case ShellIcon.WmLButtonUp:
                // das Loslassen nach einem Doppelklick ist kein neuer Klick
                if (Environment.TickCount64 - _dblClickAt < 1000) { _dblClickAt = 0; break; }
                _lastPoint = new TrayNative.Point { X = x, Y = y };
                if (_click.IsEnabled) { OpenWindow(); break; } // zweiter Klick ohne eigene Doppelklick-Meldung
                _click.Start();
                break;
            case ShellIcon.WmLButtonDblClk:
                _dblClickAt = Environment.TickCount64;
                OpenWindow();
                break;
            case ShellIcon.NinKeySelect:
                // Tastatur (Eingabe/Leertaste auf dem Symbol): Karte wie beim Klick
                ToggleCard();
                break;
            case ShellIcon.WmContextMenu:
                _click.Stop();
                HideCard();
                ShowMenu(x, y);
                break;
        }
    }

    private TrayNative.Rect IconRect() =>
        _shell.Bounds() ?? new TrayNative.Rect { Left = _lastPoint.X - 12, Top = _lastPoint.Y - 12, Right = _lastPoint.X + 12, Bottom = _lastPoint.Y + 12 };

    private bool OverIcon(int grow) => IconRect().Contains(TrayNative.Cursor(), grow);

    // Liegt das Symbol im Überlaufbereich, meldet Windows nicht immer seine Lage; dann zählen die Mausmeldungen des Symbols.
    private bool MovedRecently(int ms) => Environment.TickCount64 - _lastMove < ms;

    private void OpenWindow()
    {
        _click.Stop();
        HideCard();
        _host.Open();
    }

    private void ToggleCard()
    {
        if (_card is { IsVisible: true }) HideCard();
        else if (_menu?.IsOpen != true) ShowCard();
    }

    private void ShowCard()
    {
        if (_disposed || !_visible) return;
        try
        {
            if (_card is null)
            {
                _card = new FlyoutWindow { Title = App.Title };
                _card.MouseLeftButtonUp += (_, e) => { if (Controls.TrayUi.InButton(e.OriginalSource as DependencyObject)) return; HideCard(); _host.Open(); };
                _card.Closed += (_, _) => _card = null;
            }
            _card.SetCard(BuildCard());
            _card.ShowAt(_shell.Bounds() ?? IconRect(), corner: false);
            _awaySince = 0;
            _buttonWasDown = true; // der Klick, der die Karte geöffnet hat, zählt nicht als Klick daneben
            _ticks = 0;
            _watch.Start();
        }
        catch (Exception ex)
        {
            Debug.WriteLine("Karte am Infobereich: " + ex.Message);
            HideCard();
        }
    }

    private System.Windows.Controls.Border BuildCard() => TrayCard.Build(_host.State(), DateTime.Now, _host, (action, close) =>
    {
        if (close) HideCard();
        action();
        if (!close) _card?.SetCard(BuildCard());
    });

    private void HideCard()
    {
        _watch.Stop();
        if (_card is { } c)
        {
            _card = null;
            try { c.Close(); } catch { }
        }
    }

    /// <summary>Die Karte bleibt bis zum Klick daneben (oder auf das Symbol), frischt sich jede Sekunde auf und schließt, wenn die Maus länger weg ist.</summary>
    private void Watch()
    {
        if (_card is not { IsVisible: true } card) { _watch.Stop(); return; }
        var p = TrayNative.Cursor();
        bool near = OverIcon(4) || card.CardRect().Contains(p, 6);
        // Klick daneben: Maustaste gedrückt, aber weder über Karte noch über Symbol (das Symbol schaltet selbst um)
        bool down = TrayNative.AnyMouseButtonDown();
        if (down && !_buttonWasDown && !near) { HideCard(); return; }
        _buttonWasDown = down;
        long now = Environment.TickCount64;
        if (near || MovedRecently(1500)) _awaySince = 0;
        else if (_awaySince == 0) _awaySince = now;
        else if (now - _awaySince > AwayMs) { HideCard(); return; }
        // nicht während die Maustaste gedrückt ist: der Knopf darunter würde ausgetauscht, der Klick ginge verloren
        if (++_ticks % 7 == 0 && !down)
        {
            try { card.SetCard(BuildCard()); }
            catch { HideCard(); }
        }
    }

    /// <summary>x, y: Lage aus WM_CONTEXTMENU (Bildschirmpixel), bei Tastatur (Win+B, Menütaste) die des Symbols.</summary>
    private void ShowMenu(int x, int y)
    {
        if (_menu?.IsOpen == true) _menu.IsOpen = false;
        var menu = TrayMenu.Build(_host.State(), _host);
        menu.Placement = PlacementMode.MousePoint;
        if (!OverIcon(4))
        {
            // per Tastatur geöffnet: am Symbol statt an der Maus (die kann auf einem anderen Bildschirm stehen)
            // shortcut: Skalierung des unsichtbaren Infobereich-Fensters, bei anders skaliertem Bildschirm der Taskleiste leicht versetzt; reicht für die Tastaturbedienung
            double k = TrayNative.Scale(_shell.Handle);
            menu.Placement = PlacementMode.AbsolutePoint;
            menu.HorizontalOffset = x / k;
            menu.VerticalOffset = y / k;
        }
        menu.Closed += (_, _) =>
        {
            if (_menu == menu) _menu = null;
            _shell.AfterMenu();
        };
        _menu = menu;
        menu.IsOpen = true;
        // Ohne Vordergrundfenster schließt das Menü beim Klick daneben nicht und Tastatur geht nicht; Vordergrund bekommt das Popup selbst (erst nach IsOpen vorhanden).
        var popup = PresentationSource.FromVisual(menu) is HwndSource source ? source.Handle : IntPtr.Zero;
        ShellIcon.TakeForeground(popup);
    }

    private void UpdateTip()
    {
        try
        {
            var s = _host.State();
            var tip = App.Title + " – " + s.PhaseText;
            // Fortschritt auch ohne Karte (Sprachausgabe, Darüberfahren), bei mehreren Laufwerken mit ihrer Zahl
            if (s.Phase is TrayPhase.Running or TrayPhase.Paused)
            {
                tip += " · " + s.PercentText + " %";
                if (s.Slots.Count > 1) tip += " · " + L.T($"{s.Slots.Count} Laufwerke", $"{s.Slots.Count} drives");
            }
            _shell.Tip = tip;
            UpdateRing(s);
        }
        catch
        {
        }
    }

    public void Dispose()
    {
        _disposed = true;
        AvailableChanged = null;
        _click.Stop();
        _watch.Stop();
        _tip.Stop();
        _iconCheck.Stop();
        HideCard();
        if (_menu is { IsOpen: true } m) m.IsOpen = false;
        _shell.Dispose();
        FreeRing();
        _iconImage.Dispose();
    }
}
