using GimboDefragger.App.Controls;
using GimboDefragger.App.ViewModels;
using GimboDefragger.Core.Settings;
using GimboDefragger.Core.Util;

namespace GimboDefragger.App.Services;

internal sealed class AppTrayHost(App app, MainViewModel vm) : ITrayHost
{
    public TrayState State() => Snapshot(vm);

    public static TrayState Snapshot(MainViewModel vm)
    {
        // das Einlesen vor einer Pflege gehört dazu: sonst stünde dort „Bereit“ ohne Stopp
        bool busy = vm.AnyRunning;
        var running = vm.Drives.Where(d => d.IsRunning || d.State == DriveState.Queued || busy && d.State == DriveState.Analyzing && vm.PartOfRun(d)).ToList();
        bool paused = running.Count > 0 && running.All(d => d.State is DriveState.Paused or DriveState.Queued) && running.Any(d => d.State == DriveState.Paused);
        var phase = running.Count == 0 && !busy ? TrayPhase.Ready : paused ? TrayPhase.Paused : TrayPhase.Running;
        // Zählung des laufenden Durchgangs (nicht fertige Laufwerke früherer Durchgänge)
        int total = vm.BatchTotal > 0 ? Math.Max(vm.BatchTotal, running.Count) : running.Count;
        int done = vm.BatchTotal > 0 ? Math.Min(vm.BatchDone, total) : 0;
        // ungefiltert: der Zeitraum im Verlauf soll den letzten Lauf nicht verstecken
        var last = vm.LastRun;
        return new TrayState
        {
            Phase = phase,
            Stage = running.Count == 1 ? running[0].Phase.Split("  (")[0] : L.T("Pflege", "Maintenance"),
            AutoPaused = paused && vm.AutoPaused,
            BatteryPaused = paused && vm.BatteryPaused,
            ListPercent = vm.OverallProgress * 100,
            Done = done,
            Total = total,
            // Wartende Laufwerke haben noch nicht begonnen: keine Werte aus ihrem vorigen Lauf zeigen
            Slots = running.Select(d => d.State == DriveState.Queued
                ? new TraySlot(d.Name, L.T("wartet", "queued"), 0, true, "", 0)
                : new TraySlot(d.Name, d.Phase.Split("  (")[0], d.Progress * 100, false, d.SpeedText, d.RemainingSeconds)).ToList(),
            Drives = phase != TrayPhase.Ready ? [] : vm.Drives.Where(d => d.Supported).Select(d => Row(d, vm.Settings)).ToList(),
            RemainingSeconds = running.Count == 0 ? null : running.Max(d => d.State == DriveState.Queued ? 0 : d.RemainingSeconds),
            Status = vm.StatusLine,
            LastRun = last == null ? "" : $"{last.Time} · {last.Drive} · {last.Job}" + (last.FragBefore.Length > 0 ? " · " + $"{last.FragBefore} {last.FragAfter}".Replace(' ', '\u00A0') : ""),
            Update = vm.UpdateAvailable ? vm.UpdateStatus : "",
            CanStart = vm.CanWork && running.Count == 0 && !busy,
            // dieselbe Entscheidung wie „Alle pausieren“ im Fenster (TRIM und Windows-Optimierung lassen sich nicht anhalten)
            CanPause = vm.CanPauseAll,
            PauseIsResume = vm.PauseAllSymbol == Wpf.Ui.Controls.SymbolRegular.Play24,
            CanCancel = running.Count > 0 || busy,
            AfterWaiting = vm.AfterWaiting,
            PauseOnUse = vm.Settings.PauseWhenUserActive,
            // dieselbe Regel wie die Leiste im Fenster (Prüfen, TRIM, Leerlauf, Fortsetzen: nichts)
            AfterRun = (AfterRunAction)vm.AfterThisRunIndex,
        };
    }

    public void Open() => app.ShowMainWindow();

    public void Start() => _ = vm.RunAutomaticAsync("tray");

    public void PauseResume() => vm.PauseAll();

    public void Cancel() => vm.StopAll();

    public void SetPauseOnUse(bool on)
    {
        vm.Settings.PauseWhenUserActive = on;
        vm.Settings.Save();
        vm.RefreshSettings(); // der Schalter auf der Seite Zeitplan zeigt sonst bis zum Neustart den alten Stand
    }

    /// <summary>Gilt nur für den laufenden Durchgang (die gespeicherte Einstellung bleibt für Zeitplan-Läufe).</summary>
    public void SetAfterRun(AfterRunAction action, bool forRun)
    {
        // endete der Lauf, während das Menü offen war, oder wartet nur noch seine Danach-Aktion, würde die Wahl sonst zur Grundeinstellung (ab dann bei jedem Lauf)
        if (!vm.AnyRunning && (forRun || vm.AfterWaiting))
        {
            vm.ChooseHeld(action);
            return;
        }
        vm.AfterThisRun = action;
    }

    public void OpenTargetFolder()
    {
        app.ShowMainWindow();
        vm.NavigateCommand.Execute("schedule");
    }

    public void OpenLog()
    {
        app.ShowMainWindow();
        vm.NavigateCommand.Execute("history");
    }

    public void Exit() => app.ExitApp();

    /// <summary>Wert dieser Sitzung, sonst der letzte bekannte; Ton wie das Urteil auf der Laufwerksseite.</summary>
    private static TrayDrive Row(DriveViewModel d, AppSettings settings)
    {
        double? frag = d.FragUnknown ? null : d.Stats?.Fragmentation ?? d.Known?.Fragmentation;
        double? limit = d.FragUnknown ? null : d.Stats?.ActionableFragmentation ?? d.Known?.ForLimit;
        var tone = limit is not { } f ? UiTone.Neutral
            : d.IsSsd ? f < 0.02 ? UiTone.Ok : UiTone.Info
            : MainViewModel.FragLevel(f, settings.AutoMinFragmentation) switch { 0 => UiTone.Ok, 1 => UiTone.Warn, _ => UiTone.Error };
        return new TrayDrive(d.Name, frag, tone);
    }
}
