using System.Diagnostics;
using System.Windows;
using System.Windows.Threading;
using GimboDefragger.App.Controls;
using GimboDefragger.Core.Settings;
using GimboDefragger.Core.Util;
using Microsoft.Toolkit.Uwp.Notifications;

namespace GimboDefragger.App.Services;

public enum NoticeKind
{
    Info,
    Done,
    Warning,
    Error,
    Update,
}

public sealed record Notice(NoticeKind Kind, string Title, string Text)
{
    public RunCounts? Counts { get; init; }
    public bool CanInstallUpdate { get; init; }

    /// <summary>Zusätzlicher Knopf vor „Öffnen“ (Beschriftung, Aktion).</summary>
    public (string Label, string Action)? Extra { get; init; }
    public DateTime Time { get; init; } = DateTime.Now;

    /// <summary>Gleicher Schlüssel ersetzt den älteren Hinweis im Infocenter; leer: eigener Eintrag.</summary>
    public string ReplaceKey { get; init; } = "";

    public const string ReplaceUpdate = "update";
}

/// <summary>
/// Hinweise als Windows-Benachrichtigung, sonst (Richtlinie, abgeschaltet, Fehler) als eigenes Fenster am Infobereich; Klicks kommen als
/// Aktion zurück, solange Gimbo läuft. Danach startet ein Klick nichts: Windows startet dafür ohne Adminrechte, Gimbo braucht sie.
/// </summary>
public sealed class Notifier : IDisposable
{
    public const string ActionOpen = "open", ActionUpdate = "update", ActionInstall = "install", ActionReports = "reports", ActionSmart = "smart:";

    private readonly Action<string> _activated;
    private readonly Dispatcher _dispatcher;
    private bool _registered;
    private bool _toastBroken;
    private NoticeWindow? _window;
    private bool _disposed;

    /// <summary>Wo das Hinweisfenster erscheinen soll (Lage des Symbols im Infobereich), null = unten rechts.</summary>
    public Func<TrayNative.Rect?>? Anchor { get; set; }

    public Notifier(Action<string> activated)
    {
        _activated = activated;
        _dispatcher = Dispatcher.CurrentDispatcher;
    }

    /// <summary>Für Benachrichtigungen anmelden: danach kommen Klicks an, solange Gimbo läuft.</summary>
    public void Register()
    {
        if (_registered || _toastBroken || App.ScreenshotFolder is not null) return;
        try
        {
            ToastNotificationManagerCompat.OnActivated += OnToastActivated;
            _registered = true;
            NameInLanguage();
        }
        catch (Exception ex)
        {
            _toastBroken = true;
            Log("Windows-Benachrichtigungen nicht verfügbar: " + ex.Message);
        }
    }

    /// <summary>Windows zeigt Name und Symbol der Anmeldung über jeder Benachrichtigung: Name in der App-Sprache, Symbol wie im Infobereich (nicht mit anderen Gimbo-Programmen zu verwechseln).</summary>
    private void NameInLanguage()
    {
        try
        {
            using var ids = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Classes\AppUserModelId");
            if (ids is null) return;
            var names = ids.GetSubKeyNames().ToHashSet(StringComparer.OrdinalIgnoreCase);
            var aumid = typeof(ToastNotificationManagerCompat)
                .GetFields(System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public)
                .Where(f => f.FieldType == typeof(string))
                .Select(f => f.GetValue(null) as string)
                .FirstOrDefault(v => v is { Length: > 0 } && names.Contains(v));
            if (aumid is null) return;
            using var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Classes\AppUserModelId\" + aumid, writable: true);
            if (key is null) return;
            if (key.GetValue("DisplayName") as string != App.Title) key.SetValue("DisplayName", App.Title);
            string icon = AppLogo(ImageFolder());
            if (key.GetValue("IconUri") as string != icon) key.SetValue("IconUri", icon);
        }
        catch (Exception ex)
        {
            Log("Name oder Symbol für Windows-Benachrichtigungen nicht gesetzt: " + ex.Message);
        }
    }

    private void OnToastActivated(ToastNotificationActivatedEventArgsCompat e)
    {
        var args = ToastArguments.Parse(e.Argument);
        var action = args.TryGetValue("action", out var a) ? a : ActionOpen;
        _dispatcher.BeginInvoke(() => _activated(action));
    }

    public void Show(Notice n)
    {
        if (!_dispatcher.CheckAccess())
        {
            _dispatcher.BeginInvoke(() => Show(n));
            return;
        }
        if (_disposed || App.ScreenshotFolder is not null) return;
        var shown = TryToast(n, out var userDisabled);
        // Hat der Nutzer die Benachrichtigungen des Programms in Windows abgeschaltet, nur Warnungen trotzdem zeigen.
        if (!shown && (!userDisabled || n.Kind is NoticeKind.Warning or NoticeKind.Error)) ShowWindow(n);
    }

    /// <summary>Knöpfe eines Hinweises (Beschriftung, Aktion), der Hauptknopf zuerst.</summary>
    public static List<(string Label, string Action)> Buttons(Notice n)
    {
        var list = new List<(string, string)>();
        switch (n.Kind)
        {
            case NoticeKind.Update:
                if (n.CanInstallUpdate) list.Add((L.T("Jetzt aktualisieren", "Update now"), ActionInstall));
                list.Add((L.T("Ansehen", "View"), ActionUpdate));
                break;
            case NoticeKind.Done or NoticeKind.Warning or NoticeKind.Error:
                list.Add((L.T("Öffnen", "Open"), ActionOpen));
                if (n.Extra is { } extra) list.Add(extra);
                break;
        }
        return list;
    }

    private bool TryToast(Notice n, out bool userDisabled)
    {
        userDisabled = false;
        if (_toastBroken) return false;
        ToastNotifierCompat notifier;
        try
        {
            Register();
            if (_toastBroken) return false;
            notifier = ToastNotificationManagerCompat.CreateToastNotifier();
            var setting = notifier.Setting;
            if (setting != Windows.UI.Notifications.NotificationSetting.Enabled)
            {
                userDisabled = setting is Windows.UI.Notifications.NotificationSetting.DisabledForApplication or Windows.UI.Notifications.NotificationSetting.DisabledForUser;
                return false;
            }
        }
        catch (Exception ex)
        {
            // Anmeldung oder Benachrichtiger gehen nicht (ältere Windows-Version, Richtlinie, kaputte Registrierung): ab jetzt das eigene Fenster.
            _toastBroken = true;
            Log("Windows-Benachrichtigungen nicht verfügbar, nutze eigenes Hinweisfenster: " + ex.Message);
            return false;
        }
        try
        {
            Windows.Data.Xml.Dom.XmlDocument xml;
            try
            {
                xml = Content(n, withImages: true);
            }
            catch (Exception ex)
            {
                // Bild ließ sich nicht anlegen (Ordner gesperrt, Platte voll …): dieselbe Benachrichtigung ohne Bilder.
                Log("Bild für die Windows-Benachrichtigung fehlgeschlagen, sende ohne Bild: " + ex.Message);
                xml = Content(n, withImages: false);
            }
            var toast = new Windows.UI.Notifications.ToastNotification(xml)
            {
                Group = "gimbo",
                // Gleiches Tag ersetzt den älteren Eintrag im Infocenter: nur bei bewusst ersetzbaren Hinweisen.
                Tag = NoticeRules.ToastTag(n.ReplaceKey, Guid.NewGuid()),
                ExpirationTime = DateTimeOffset.Now.AddDays(n.Kind == NoticeKind.Info ? 1 : 3),
            };
            notifier.Show(toast);
            return true;
        }
        catch (Exception ex)
        {
            // Nur dieser Hinweis scheitert: diesmal das eigene Fenster, beim nächsten Mal wieder Windows versuchen.
            Log("Windows-Benachrichtigung fehlgeschlagen, zeige eigenes Hinweisfenster: " + ex.Message);
            return false;
        }
    }

    private static Windows.Data.Xml.Dom.XmlDocument Content(Notice n, bool withImages)
    {
        var b = new ToastContentBuilder().AddArgument("action", ActionOpen);
        if (withImages)
        {
            var folder = ImageFolder();
            if (n.Kind == NoticeKind.Info) b.AddAppLogoOverride(new Uri(AppLogo(folder)));
            else b.AddAppLogoOverride(new Uri(StatusLogo(folder, n.Kind)), ToastGenericAppLogoCrop.Circle);
            if (n.Counts is { Any: true } c) b.AddInlineImage(new Uri(SummaryImage(folder, c)));
        }
        b.AddText(n.Title, hintMaxLines: 1);
        var lines = n.Text.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (lines.Length > 0) b.AddText(lines[0]);
        if (lines.Length > 1) b.AddText(string.Join(" · ", lines[1..]));
        b.AddAttributionText(App.Title);
        foreach (var (label, action) in Buttons(n))
            b.AddButton(new ToastButton().SetContent(label).AddArgument("action", action));
        return b.GetXml();
    }

    /// <summary>%LOCALAPPDATA%\GimboDefragger\toast: Bilder der Benachrichtigungen; alte werden nach drei Tagen gelöscht (so lange bleiben Benachrichtigungen höchstens im Infocenter).</summary>
    public static string ImageFolder()
    {
        var root = AppSettings.RealDir(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GimboDefragger"));
        return AppSettings.RealDir(Path.Combine(root, "toast"));
    }

    /// <summary>Das Infobereich-Symbol als Datei (Windows braucht für Benachrichtigungen einen Pfad).</summary>
    private static string AppLogo(string folder)
    {
        // neuer Name bei neuem Symbol, sonst zeigt Windows weiter das zwischengespeicherte alte Bild
        var file = Path.Combine(folder, "symbol-v2.png");
        if (File.Exists(file)) return file;
        try { File.Delete(Path.Combine(folder, "symbol-v1.png")); } catch { }
        var info = Application.GetResourceStream(new Uri("pack://application:,,,/GimboDefragger;component/Assets/tray-256.png"));
        File.Delete(file + ".tmp"); // eine vorab gelegte Verknüpfung nur entfernen, nie durch sie schreiben
        using (var s = info!.Stream)
        using (var fs = new FileStream(file + ".tmp", FileMode.CreateNew))
            s.CopyTo(fs);
        File.Move(file + ".tmp", file, true);
        return file;
    }

    private static string StatusLogo(string folder, NoticeKind kind)
    {
        var file = Path.Combine(folder, $"status-{kind.ToString().ToLowerInvariant()}-v2.png");
        try { File.Delete(file.Replace("-v2", "-v1")); } catch { }
        if (!File.Exists(file)) ToastImages.SavePng(ToastImages.StatusLogo(kind), 48, 48, file);
        return file;
    }

    public static string SummaryImage(string folder, RunCounts c)
    {
        Cleanup(folder);
        var file = Path.Combine(folder, $"lauf-{DateTime.Now:yyyyMMdd-HHmmss}-{Guid.NewGuid().ToString("N")[..6]}.png");
        ToastImages.SavePng(ToastImages.Summary(c, TrayNative.SystemUsesLightTheme()), ToastImages.SummaryWidth, ToastImages.SummaryHeight, file);
        return file;
    }

    private static void Cleanup(string folder)
    {
        try
        {
            foreach (var f in Directory.EnumerateFiles(folder, "lauf-*.png"))
                if (File.GetLastWriteTimeUtc(f) < DateTime.UtcNow.AddDays(-3)) File.Delete(f);
        }
        catch
        {
        }
    }

    private void ShowWindow(Notice n)
    {
        try
        {
            _window?.Close();
            var w = new NoticeWindow(n, action => { _window?.Close(); _activated(action); });
            w.Closed += (_, _) => { if (_window == w) _window = null; };
            _window = w;
            w.ShowNear(Anchor?.Invoke());
        }
        catch (Exception ex)
        {
            Log("Hinweisfenster fehlgeschlagen: " + ex.Message);
        }
    }

    private static void Log(string text) => Debug.WriteLine(text);

    public void Dispose()
    {
        _disposed = true;
        _window?.Close();
        if (_registered)
        {
            try { ToastNotificationManagerCompat.OnActivated -= OnToastActivated; } catch { }
            // „Jetzt aktualisieren“ ginge nach dem Beenden ins Leere; die nächste Prüfung meldet das Update wieder
            try { ToastNotificationManagerCompat.History.Remove(NoticeRules.ToastTag(Notice.ReplaceUpdate, Guid.Empty), "gimbo"); } catch { }
        }
    }
}
