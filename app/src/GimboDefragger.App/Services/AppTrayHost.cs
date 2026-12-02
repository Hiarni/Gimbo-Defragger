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
            AutoPaused = paused && vm.StatusLine.Contains(L.T("PC", "PC")),
            Profile = running.Count == 0 ? L.T($"{vm.Drives.Count(d => d.Supported)} Laufwerke", $"{vm.Drives.Count(d => d.Supported)} drives") : "",
            ListPercent = vm.OverallProgress * 100,
            Done = Math.Max(0, total - running.Count),
            Total = total,
            Slots = running.Select(d => new TraySlot($"{d.Name} · {(d.State == DriveState.Queued ? L.T("wartet", "queued") : d.Phase.Split("  (")[0])}",
                d.Progress * 100, d.State == DriveState.Queued, 0, d.SpeedText, d.RemainingSeconds)).ToList(),
            RemainingSeconds = running.Count == 0 ? null : running.Max(d => d.RemainingSeconds),
            Status = vm.StatusLine,
            LastRun = last == null ? "" : $"{last.Time} · {last.Drive} · {last.Job}",
            Update = vm.UpdateAvailable ? vm.UpdateStatus : "",
            CanStart = vm.CanWork && running.Count == 0,
            CanPause = running.Count > 0,
            CanStop = running.Count > 0,
            CanCancel = running.Count > 0,
            PauseOnUse = vm.Settings.PauseWhenUserActive,
            AfterRun = vm.Settings.After,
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

    public void SetAfterRun(AfterRunAction action) => vm.AfterRunIndex = (int)action;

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
