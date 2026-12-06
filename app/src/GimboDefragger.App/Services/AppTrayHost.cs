using GimboDefragger.App.ViewModels;
using GimboDefragger.Core.Settings;
using GimboDefragger.Core.Util;

namespace GimboDefragger.App.Services;

/// <summary>Verbindet Karte und Menü am Infobereich mit dem Programm.</summary>
internal sealed class AppTrayHost(App app, MainViewModel vm) : ITrayHost
{
    public TrayState State() => Snapshot(vm);

    public static TrayState Snapshot(MainViewModel vm)
    {
        var running = vm.Drives.Where(d => d.IsRunning || d.State == DriveState.Queued).ToList();
        bool paused = running.Count > 0 && running.All(d => d.State is DriveState.Paused or DriveState.Queued) && running.Any(d => d.State == DriveState.Paused);
        var phase = running.Count == 0 ? TrayPhase.Ready : paused ? TrayPhase.Paused : TrayPhase.Running;
        int total = running.Count + vm.Drives.Count(d => d.State == DriveState.Done && d.LastReport != null && d.LastReport.Duration > TimeSpan.Zero && running.Count > 0);
        var last = vm.History.FirstOrDefault();
        return new TrayState
        {
            Phase = phase,
            Stage = running.Count == 1 ? running[0].Phase.Split("  (")[0] : L.T("Pflege", "Maintenance"),
            // nur der genaue Pausentext der Automatik zählt (nicht „PC frei: geht weiter“ von einer früheren Pause)
            AutoPaused = paused && vm.StatusLine == L.T("Pausiert: PC wird benutzt", "Paused: PC in use"),
            BatteryPaused = paused && vm.StatusLine == L.T("Akkubetrieb: pausiert", "On battery: paused"),
            Profile = running.Count == 0 ? L.T($"{vm.Drives.Count(d => d.Supported)} Laufwerke", $"{vm.Drives.Count(d => d.Supported)} drives") : "",
            ListPercent = vm.OverallProgress * 100,
            Done = Math.Max(0, total - running.Count),
            Total = total,
            // Wartende Laufwerke haben noch nicht begonnen: keine Werte aus ihrem vorigen Lauf zeigen
            Slots = running.Select(d => d.State == DriveState.Queued
                ? new TraySlot($"{d.Name} · {L.T("wartet", "queued")}", 0, true, 0, "", 0)
                : new TraySlot($"{d.Name} · {d.Phase.Split("  (")[0]}", d.Progress * 100, false, 0, d.SpeedText, d.RemainingSeconds)).ToList(),
            RemainingSeconds = running.Count == 0 ? null : running.Max(d => d.State == DriveState.Queued ? 0 : d.RemainingSeconds),
            Status = vm.StatusLine,
            LastRun = last == null ? "" : $"{last.Time} · {last.Drive} · {last.Job}",
            Update = vm.UpdateAvailable ? vm.UpdateStatus : "",
            CanStart = vm.CanWork && running.Count == 0,
            // dieselbe Entscheidung wie „Alle pausieren“ im Fenster (TRIM und Windows-Optimierung lassen sich nicht anhalten)
            CanPause = vm.CanPauseAll,
            PauseIsResume = vm.PauseAllSymbol == Wpf.Ui.Controls.SymbolRegular.Play24,
            CanStop = running.Count > 0,
            CanCancel = running.Count > 0,
            PauseOnUse = vm.Settings.PauseWhenUserActive,
            AfterRun = vm.AfterThisRun ?? vm.Settings.After,
        };
    }

    public void Open() => app.ShowMainWindow();

    public void Start() => _ = vm.RunAutomaticAsync("tray");

    public void PauseResume() => vm.PauseAll();

    public void StopAfterCurrent() => vm.StopAll();

    public void Cancel() => vm.StopAll();

    public void SetPauseOnUse(bool on)
    {
        vm.Settings.PauseWhenUserActive = on;
        vm.Settings.Save();
    }

    /// <summary>Gilt nur für den laufenden Durchgang (die gespeicherte Einstellung bleibt für Zeitplan-Läufe).</summary>
    public void SetAfterRun(AfterRunAction action) => vm.AfterThisRun = action;

    public void SelectProfile(string name)
    {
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

    public void OpenConvert()
    {
    }

    public void Exit() => app.ExitApp();
}
