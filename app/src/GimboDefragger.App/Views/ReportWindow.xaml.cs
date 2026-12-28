using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using GimboDefragger.Core.Automation;
using GimboDefragger.Core.Util;
using Microsoft.Web.WebView2.Core;
using Wpf.Ui.Controls;

namespace GimboDefragger.App.Views;

/// <summary>Bericht im eigenen Fenster (WebView2) mit Suche, Zoom, Druck, PDF. Der Bericht darf nur sich selbst anzeigen: Links nach außen
/// gehen in den Browser, Entwicklerwerkzeuge sind aus. Hell/Dunkel folgt der App (prefers-color-scheme), „Warm“ färbt das Fenster selbst.</summary>
public partial class ReportWindow : Controls.AppWindow
{
    private static readonly Dictionary<string, ReportWindow> OpenWindows = new(StringComparer.OrdinalIgnoreCase);
    private static Task<CoreWebView2Environment>? _environment;
    private static bool? _available;

    private static readonly double[] ZoomSteps = [0.5, 0.67, 0.75, 0.8, 0.9, 1.0, 1.1, 1.25, 1.5, 1.75, 2.0, 2.5, 3.0];

    private readonly string _path;
    private readonly Uri _uri;
    private bool _shown;
    private bool _closed;
    private string? _pdf;
    private readonly DispatcherTimer _statusTimer = new() { Interval = TimeSpan.FromSeconds(8) };

    /// <summary>Browserdaten nicht neben der EXE: mit Adminrechten in %ProgramData% in einem Ordner nur für Administratoren (der Browser
    /// läuft dann erhöht), ohne (Screenshots) unter %LOCALAPPDATA%.</summary>
    private static string DataFolder()
    {
        if (!Environment.IsPrivilegedProcess)
            return Core.Settings.AppSettings.RealDir(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GimboDefragger", "WebView2"));
        // erbt die Rechte des geschützten Ordners
        return Directory.CreateDirectory(Path.Combine(Core.Settings.AdminFolder.Ensure("GimboDefragger"), "WebView2")).FullName;
    }

    /// <summary>Ist die WebView2-Runtime da (in Windows 11 immer, in Windows 10 meist mit Edge)?</summary>
    private static bool Available
    {
        get
        {
            if (_available is { } a) return a;
            // mit Adminrechten nur die für alle installierte: gibt es die nicht, nähme WebView2 die aus HKCU, und die kann jedes Programm vorgeben
            try { _available = (!Environment.IsPrivilegedProcess || MachineRuntime()) && !string.IsNullOrEmpty(CoreWebView2Environment.GetAvailableBrowserVersionString()); }
            catch { _available = false; }
            return _available.Value;
        }
    }

    /// <summary>WebView2-Runtime für alle Benutzer eingetragen und da (an derselben Stelle sucht WebView2 zuerst).</summary>
    private static bool MachineRuntime()
    {
        using var hklm = Microsoft.Win32.RegistryKey.OpenBaseKey(Microsoft.Win32.RegistryHive.LocalMachine, Microsoft.Win32.RegistryView.Registry32);
        using var k = hklm.OpenSubKey(@"SOFTWARE\Microsoft\EdgeUpdate\ClientState\{F3017226-FE2A-4295-8BDF-00C3A9A7E4C5}");
        return k?.GetValue("EBWebView") is string { Length: > 0 } dir && File.Exists(Path.Combine(dir, "msedgewebview2.exe"));
    }

    /// <summary>Bericht zeigen: im eigenen Fenster, wenn gewünscht und möglich, sonst im Standardbrowser.</summary>
    public static void Show(string path, bool inApp)
    {
        var app = Application.Current;
        if (app != null && !app.Dispatcher.CheckAccess())
        {
            app.Dispatcher.BeginInvoke(() => Show(path, inApp));
            return;
        }
        if (!File.Exists(path))
        {
            Dialog.Info(L.T("Der Bericht ist nicht mehr da (gelöscht oder verschoben).", "The report is gone (deleted or moved)."), DialogKind.Warning);
            return;
        }
        try
        {
            if (inApp && Open(path)) return;
        }
        catch (Exception ex) { Debug.WriteLine(ex); }
        try { OpenOutside(path); }
        catch (Exception ex) { Dialog.Info(ex.Message, DialogKind.Warning); }
    }

    /// <summary>Datei oder Adresse mit dem Standardprogramm öffnen, aber über den Explorer des Nutzers: Gimbo läuft als Admin,
    /// direkt gestartet liefe auch der Browser als Admin (und die Dateizuordnung kann jedes Programm ohne Adminrechte ändern).</summary>
    public static void OpenOutside(string target) => StartExplorer($"\"{target}\"");

    /// <summary>Datei im Explorer des Nutzers markieren (ohne Adminrechte, wie <see cref="OpenOutside"/>).</summary>
    public static void ShowInFolder(string path) => StartExplorer($"/select,\"{path}\"");

    private static void StartExplorer(string args)
    {
        // ohne laufende Shell startete explorer.exe selbst als Shell, mit Adminrechten: dann lieber nichts öffnen
        if (GetShellWindow() == IntPtr.Zero) return;
        // voller Pfad: ein Name allein würde auch im aktuellen Ordner gesucht (z. B. eine fremde explorer.exe in Downloads)
        string exe = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe");
        Process.Start(new ProcessStartInfo(exe, args) { UseShellExecute = false });
    }

    [DllImport("user32.dll")]
    private static extern IntPtr GetShellWindow();

    /// <summary>Öffnet den Bericht (oder holt sein schon offenes Fenster nach vorn). False, wenn WebView2 fehlt.</summary>
    private static bool Open(string path)
    {
        if (!Available) return false;
        string full = Path.GetFullPath(path);
        // „%41“ o. Ä. im Pfad liest die Adresse als Zeichen: das Fenster zeigte eine andere oder keine Datei, dann den Browser nehmen
        if (!Uri.TryCreate(full, UriKind.Absolute, out var uri) || !uri.IsFile || !string.Equals(uri.LocalPath, full, StringComparison.OrdinalIgnoreCase))
            return false;
        if (OpenWindows.TryGetValue(full, out var open))
        {
            if (open.WindowState == WindowState.Minimized) open.WindowState = WindowState.Normal;
            open.Activate();
            return true;
        }
        var w = new ReportWindow(full, ReportFiles.Read(full));
        OpenWindows[full] = w;
        w.Closed += (_, _) => OpenWindows.Remove(full);
        w.Show();
        w.Activate();
        return true;
    }

    private readonly TaskCompletionSource<bool> _loaded = new();

    /// <summary>Nur für den Screenshot-Modus: Fenster anlegen, ohne es in die Liste offener Berichte aufzunehmen.</summary>
    internal static ReportWindow ForScreenshot(string path) => new(Path.GetFullPath(path), ReportFiles.Read(path));

    /// <summary>Fensterbild samt Bericht: WebView2 zeichnet außerhalb von WPF, daher wird die Seite eigens aufgenommen und eingesetzt.</summary>
    internal async Task SaveScreenshotAsync(string file)
    {
        await Task.WhenAny(_loaded.Task, Task.Delay(15000));
        await Task.Delay(600);
        var root = (FrameworkElement)Content;
        root.UpdateLayout();
        var dpi = VisualTreeHelper.GetDpi(this);
        int w = (int)Math.Ceiling(root.ActualWidth * dpi.DpiScaleX), h = (int)Math.Ceiling(root.ActualHeight * dpi.DpiScaleY);
        var web = new System.Windows.Media.Imaging.BitmapImage();
        using (var ms = new MemoryStream())
        {
            await Web.CoreWebView2.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png, ms);
            ms.Position = 0;
            web.BeginInit();
            web.CacheOption = System.Windows.Media.Imaging.BitmapCacheOption.OnLoad;
            web.StreamSource = ms;
            web.EndInit();
        }
        var at = Web.TransformToAncestor(root).Transform(new Point(0, 0));
        var area = new Rect(at, new Size(Web.ActualWidth, Web.ActualHeight));
        var dv = new DrawingVisual();
        using (var dc = dv.RenderOpen())
        {
            dc.DrawRectangle(Controls.Design.Brush("Bg0"), null, new Rect(0, 0, root.ActualWidth, root.ActualHeight));
            dc.DrawRectangle(new VisualBrush(root), null, new Rect(0, 0, root.ActualWidth, root.ActualHeight));
            dc.PushClip(new RectangleGeometry(area, 7, 7));
            dc.DrawImage(web, area);
            dc.Pop();
        }
        var rtb = new System.Windows.Media.Imaging.RenderTargetBitmap(w, h, 96 * dpi.DpiScaleX, 96 * dpi.DpiScaleY, PixelFormats.Pbgra32);
        rtb.Render(dv);
        var enc = new System.Windows.Media.Imaging.PngBitmapEncoder();
        enc.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(rtb));
        using var fs = File.Create(file);
        enc.Save(fs);
    }

    /// <summary>Nur für den Screenshot-Modus: Suchbegriff setzen, damit die Trefferanzeige zu sehen ist.</summary>
    internal async Task SearchForScreenshotAsync(string term)
    {
        await Task.WhenAny(_loaded.Task, Task.Delay(15000));
        Search.Text = term;
        await Task.Delay(800);
    }

    private ReportWindow(string path, ReportFile? meta)
    {
        _path = path;
        _uri = new Uri(path);
        InitializeComponent();
        string subject = meta?.Subject ?? Path.GetFileNameWithoutExtension(path);
        Title = L.T("Bericht · ", "Report · ") + subject;
        Head.Text = subject;
        Head.ToolTip = path;
        if (meta != null)
        {
            // Art und Symbol wie in der Liste der Berichte
            var row = new ViewModels.ReportRow(meta);
            Badge.Symbol = row.Symbol;
            Badge.Tone = row.Tone;
            Sub.Text = $"{row.KindText} · {meta.Created.ToString(L.German ? "dd.MM.yyyy · HH:mm" : "yyyy-MM-dd · HH:mm", L.Culture)}";
        }
        else Sub.Text = Path.GetFileName(path);

        // Fenstergröße: nicht größer als der Arbeitsbereich
        var area = SystemParameters.WorkArea;
        Width = Math.Min(Width, area.Width - 40);
        Height = Math.Min(Height, area.Height - 40);

        _statusTimer.Tick += (_, _) => { _statusTimer.Stop(); Status.Visibility = Visibility.Collapsed; };
        SizeChanged += (_, e) => Narrow(e.NewSize.Width < NarrowBelow);
        Loaded += async (_, _) => await InitAsync();
        PreviewKeyDown += OnKeys;
        Controls.ThemeBrushes.Changed += OnThemeChanged;
        Closed += (_, _) =>
        {
            _closed = true;
            Controls.ThemeBrushes.Changed -= OnThemeChanged;
            _statusTimer.Stop();
            try { Web.Dispose(); } catch { }
        };
    }

    /// <summary>Grund der Seite wie im Bericht: kein Aufblitzen, bevor er gezeichnet ist.</summary>
    private static System.Drawing.Color Back => Controls.Design.Color("Bg0") is var c ? System.Drawing.Color.FromArgb(c.R, c.G, c.B) : default;

    private async Task InitAsync()
    {
        try
        {
            // der Browser läuft wie Gimbo mit Adminrechten und schreibt und löscht hier: ein Ordner, den nur Admins ändern dürfen
            string data = DataFolder();
            _environment ??= CoreWebView2Environment.CreateAsync(null, data,
                new CoreWebView2EnvironmentOptions { Language = L.German ? "de-DE" : "en-US" });
            var env = await _environment;
            Web.DefaultBackgroundColor = Back;
            await Web.EnsureCoreWebView2Async(env);
            var core = Web.CoreWebView2;
            var s = core.Settings;
            s.AreDevToolsEnabled = false;
            // Berichte brauchen kein Skript (Suche, Druck und PDF laufen über das Fenster); fremdes HTML im Berichtsordner
            // soll im Programm mit Administratorrechten nichts ausführen und keine Fenster öffnen
            s.IsScriptEnabled = false;
            s.IsStatusBarEnabled = false;
            s.AreHostObjectsAllowed = false;
            s.IsWebMessageEnabled = false;
            s.IsGeneralAutofillEnabled = false;
            s.IsPasswordAutosaveEnabled = false;
            s.IsZoomControlEnabled = true;
            // Strg+F, Strg+P usw. übernimmt das Fenster selbst (eigene Suche, Druckvorschau)
            s.AreBrowserAcceleratorKeysEnabled = false;
            ApplyTheme();

            core.NavigationStarting += (_, e) =>
            {
                if (IsOwn(e.Uri)) return;
                e.Cancel = true;
                // nur nach einem Klick: ein untergeschobener Bericht (meta refresh) öffnete sonst ohne Zutun den Browser
                if (e.IsUserInitiated) OpenExternal(e.Uri);
            };
            // eingebettete Seiten (iframe) und nachgeladene fremde Inhalte (Bilder, Formatvorlagen): eigene Berichte haben nur
            // eingebettete Bilder, ein untergeschobener soll im Fenster mit Adminrechten nichts von außen holen
            core.FrameNavigationStarting += (_, e) => e.Cancel = true;
            core.AddWebResourceRequestedFilter("*", CoreWebView2WebResourceContext.All);
            core.WebResourceRequested += (_, e) =>
            {
                if (IsOwn(e.Request.Uri) || e.Request.Uri.StartsWith("data:", StringComparison.OrdinalIgnoreCase)) return;
                e.Response = env.CreateWebResourceResponse(null, 403, "Blocked", "");
            };
            // Downloads aus einem (untergeschobenen) Bericht: nie mit Adminrechten herunterladen
            core.DownloadStarting += (_, e) => e.Cancel = true;
            core.NewWindowRequested += (_, e) =>
            {
                e.Handled = true;
                OpenExternal(e.Uri);
            };
            core.NavigationCompleted += async (_, e) =>
            {
                bool first = !_shown;
                _shown = true; // vor dem Warten: eine abgebrochene zweite Navigation zählt sonst als gescheitertes Laden
                // vor dem Zeigen, sonst blitzt der Bericht erst hell auf
                if (e.IsSuccess && Controls.Design.Current == Controls.Look.Warm) await PaintWarmAsync();
                if (!first || _closed) return;
                if (!e.IsSuccess)
                {
                    LoadingText.Text = L.T("Der Bericht konnte nicht geladen werden.", "The report could not be loaded.");
                    return;
                }
                Loading.Visibility = Visibility.Collapsed;
                Web.Visibility = Visibility.Visible;
                Web.Focus();
                _loaded.TrySetResult(true);
            };
            Web.ZoomFactorChanged += (_, _) => ZoomText.Content = $"{Math.Round(Web.ZoomFactor * 100):0} %";
            try
            {
                core.Find.MatchCountChanged += (_, _) => ShowCount();
                core.Find.ActiveMatchIndexChanged += (_, _) => ShowCount();
            }
            catch
            {
                Search.IsEnabled = false; // sehr alte Runtime ohne Suche
            }

            Web.Source = _uri;
        }
        catch (Exception ex)
        {
            Debug.WriteLine(ex);
            // gescheiterter Start der Runtime: beim nächsten Bericht neu versuchen, nicht bis zum Neustart immer den Browser
            if (_environment is { IsFaulted: true } or { IsCanceled: true }) _environment = null;
            if (_closed) return; // schon geschlossen (Esc beim Laden): nicht doch noch den Browser öffnen
            OpenInBrowser();
            Close();
        }
    }

    private bool IsOwn(string uri)
    {
        if (uri == "about:blank") return true;
        return Uri.TryCreate(uri, UriKind.Absolute, out var u) && u.IsFile
               && string.Equals(Path.GetFullPath(u.LocalPath), _path, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Nur Webseiten und Mail gehen nach außen; alles andere (fremde Dateien, Skript-Adressen) wird nicht geöffnet.</summary>
    private static void OpenExternal(string uri)
    {
        if (!Uri.TryCreate(uri, UriKind.Absolute, out var u) || u.Scheme is not ("http" or "https" or "mailto")) return;
        try { OpenOutside(u.AbsoluteUri); }
        catch (Exception ex) { Debug.WriteLine(ex); }
    }

    private void ApplyTheme()
    {
        if (Web.CoreWebView2 is not { } core) return;
        Web.DefaultBackgroundColor = Back;
        core.Profile.PreferredColorScheme = Controls.Design.IsLight ? CoreWebView2PreferredColorScheme.Light : CoreWebView2PreferredColorScheme.Dark;
    }

    /// <summary>Setzt oder entfernt „Warm“ im geladenen Bericht. Läuft auch bei abgeschaltetem Seitenskript, das gilt nur für Skripte im Bericht.</summary>
    private async Task PaintWarmAsync()
    {
        try
        {
            if (Web.CoreWebView2 is not { } core) return;
            await core.ExecuteScriptAsync(Controls.Design.Current == Controls.Look.Warm
                ? "(function(){var r=document.documentElement;if(!document.getElementById('gimbo-warm')){var s=document.createElement('style');s.id='gimbo-warm';" +
                  "s.textContent='" + ReportWriter.WarmStyle + "';r.appendChild(s);}r.setAttribute('data-theme','warm');})()"
                : "document.documentElement.removeAttribute('data-theme')");
        }
        catch (Exception ex) { Debug.WriteLine(ex); } // Fenster gerade geschlossen: der Bericht bleibt hell
    }

    private async void OnThemeChanged()
    {
        try
        {
            ApplyTheme();
            await PaintWarmAsync();
        }
        catch (Exception ex) { Debug.WriteLine(ex); }
    }

    /// <summary>Darunter passt die volle Leiste nicht (rund 860 DIP und der Name); ein halber 1920er-Bildschirm bei 125 % hat 768.</summary>
    private const double NarrowBelow = 1120;

    private bool? _narrow;

    // schmal kurz: sonst verdrängte der Hinweis mit Suche und Trefferzahl die Knöpfe rechts
    private string PdfSavedText() => _narrow == true ? L.T("PDF · öffnen", "PDF · open") : L.T("PDF gespeichert · öffnen", "PDF saved · open");

    /// <summary>Schmales Fenster: kürzeres Suchfeld, Drucken und PDF nur als Symbol, damit rechts nichts abgeschnitten wird.</summary>
    private void Narrow(bool on)
    {
        if (_narrow == on) return;
        _narrow = on;
        Search.Width = on ? 140 : 230;
        Search.PlaceholderText = on ? L.T("Suchen", "Search") : L.T("Im Bericht suchen", "Search report");
        if (Status.Visibility == Visibility.Visible) Status.Content = PdfSavedText();
        foreach (var (b, text) in new[] { (BtnPrint, L.T("Drucken", "Print")), (BtnPdf, "PDF") })
        {
            b.Content = on ? null : text;
        }
    }

    private async void OnSearchChanged(object sender, System.Windows.Controls.TextChangedEventArgs e) => await FindAsync();

    private async Task FindAsync()
    {
        try
        {
            // im try: nach dem Schließen wirft schon der Zugriff
            var core = Web.CoreWebView2;
            if (core == null) return;
            string term = Search.Text;
            if (term.Length == 0)
            {
                core.Find.Stop();
                Count.Text = "";
                BtnPrev.IsEnabled = BtnNext.IsEnabled = false;
                return;
            }
            var o = core.Environment.CreateFindOptions();
            o.FindTerm = term;
            o.SuppressDefaultFindDialog = true;
            o.ShouldHighlightAllMatches = true;
            await core.Find.StartAsync(o);
            ShowCount();
        }
        catch (Exception ex) { Debug.WriteLine(ex); }
    }

    private void ShowCount()
    {
        var core = Web.CoreWebView2;
        if (core == null || Search.Text.Length == 0)
        {
            Count.Text = "";
            return;
        }
        int n = core.Find.MatchCount, i = core.Find.ActiveMatchIndex;
        Count.Text = n <= 0 ? L.T("keine Treffer", "no matches") : i > 0 ? L.T($"{i} von {n}", $"{i} of {n}") : n.ToString(L.Culture);
        BtnPrev.IsEnabled = BtnNext.IsEnabled = n > 1;
    }

    private void FindStep(bool back)
    {
        var core = Web.CoreWebView2;
        if (core == null || Search.Text.Length == 0) return;
        try
        {
            if (back) core.Find.FindPrevious();
            else core.Find.FindNext();
        }
        catch (Exception ex) { Debug.WriteLine(ex); }
    }

    private void OnPrev(object sender, RoutedEventArgs e) => FindStep(back: true);

    private void OnNext(object sender, RoutedEventArgs e) => FindStep(back: false);

    private void OnSearchKey(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            FindStep(back: (Keyboard.Modifiers & ModifierKeys.Shift) != 0);
            e.Handled = true;
        }
    }

    private void OnKeys(object sender, KeyEventArgs e)
    {
        var mods = Keyboard.Modifiers;
        var key = e.Key == Key.System ? e.SystemKey : e.Key;
        bool ctrl = (mods & ModifierKeys.Control) != 0;
        if (ctrl && key == Key.F)
        {
            Search.Focus();
            Search.SelectAll();
        }
        else if (ctrl && key == Key.P) Print();
        else if (ctrl && key == Key.S) _ = SavePdfAsync();
        else if (ctrl && key is Key.OemPlus or Key.Add) Zoom(+1);
        else if (ctrl && key is Key.OemMinus or Key.Subtract) Zoom(-1);
        else if (ctrl && key is Key.D0 or Key.NumPad0) Web.ZoomFactor = 1;
        else if (key == Key.F3) FindStep(back: (mods & ModifierKeys.Shift) != 0);
        else if (key == Key.Escape)
        {
            if (Search.Text.Length > 0) Search.Text = "";
            else Close();
        }
        else return;
        e.Handled = true;
    }

    private void Zoom(int dir)
    {
        double now = Web.ZoomFactor;
        double next = dir > 0 ? ZoomSteps.FirstOrDefault(z => z > now + 0.001, ZoomSteps[^1]) : ZoomSteps.LastOrDefault(z => z < now - 0.001, ZoomSteps[0]);
        Web.ZoomFactor = next;
    }

    private void OnZoomIn(object sender, RoutedEventArgs e) => Zoom(+1);

    private void OnZoomOut(object sender, RoutedEventArgs e) => Zoom(-1);

    private void OnZoomReset(object sender, RoutedEventArgs e) => Web.ZoomFactor = 1;

    private void Print()
    {
        try { Web.CoreWebView2?.ShowPrintUI(CoreWebView2PrintDialogKind.Browser); }
        catch (Exception ex) { Dialog.Info(ex.Message, DialogKind.Warning); }
    }

    private void OnPrint(object sender, RoutedEventArgs e) => Print();

    private async void OnPdf(object sender, RoutedEventArgs e) => await SavePdfAsync();

    private bool _pdfBusy;

    private async Task SavePdfAsync()
    {
        var core = Web.CoreWebView2;
        if (core == null || _pdfBusy) return;
        var dlg = new Microsoft.Win32.SaveFileDialog
        {
            Title = L.T("Bericht als PDF speichern", "Save report as PDF"),
            Filter = "PDF (*.pdf)|*.pdf",
            FileName = Path.GetFileNameWithoutExtension(_path) + ".pdf",
            InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
            OverwritePrompt = true,
        };
        if (dlg.ShowDialog(this) != true) return;
        _pdfBusy = true;
        try
        {
            var settings = core.Environment.CreatePrintSettings();
            settings.ShouldPrintBackgrounds = true;
            settings.MarginTop = settings.MarginBottom = settings.MarginLeft = settings.MarginRight = 0.4;
            bool ok = await core.PrintToPdfAsync(dlg.FileName, settings);
            if (ok)
            {
                _pdf = dlg.FileName;
                Status.Content = PdfSavedText();
                Status.ToolTip = dlg.FileName;
                Status.Visibility = Visibility.Visible;
                _statusTimer.Stop();
                _statusTimer.Start();
            }
            else Dialog.Info(L.T("Das PDF konnte nicht gespeichert werden.", "The PDF could not be saved."), DialogKind.Warning);
        }
        catch (Exception ex) { Dialog.Info(ex.Message, DialogKind.Warning); }
        finally { _pdfBusy = false; }
    }

    private void OnStatus(object sender, RoutedEventArgs e)
    {
        if (_pdf == null || !File.Exists(_pdf)) return;
        try { OpenOutside(_pdf); }
        catch (Exception ex) { Dialog.Info(ex.Message, DialogKind.Warning); }
    }

    private void OpenInBrowser()
    {
        try { OpenOutside(_path); }
        catch (Exception ex) { Dialog.Info(ex.Message, DialogKind.Warning); }
    }

    private void OnBrowser(object sender, RoutedEventArgs e) => OpenInBrowser();

    private void OnFolder(object sender, RoutedEventArgs e)
    {
        try { ShowInFolder(_path); }
        catch (Exception ex) { Dialog.Info(ex.Message, DialogKind.Warning); }
    }
}
