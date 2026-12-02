namespace GimboDefragger.App.Services;

/// <summary>
/// Nur ein Programm gleichzeitig. Ein zweiter Start meldet sich beim ersten: "anzeigen" (normaler Start) oder
/// "Automatik" (Zeitplan, während das Programm schon im Infobereich läuft), und beendet sich.
/// </summary>
public sealed class SingleInstance : IDisposable
{
    private const string MutexName = @"Local\GimboDefragger.Instanz";
    private const string ShowName = @"Local\GimboDefragger.Anzeigen";
    private const string AutoName = @"Local\GimboDefragger.Automatik";

    private readonly Mutex _mutex;
    private readonly EventWaitHandle? _show;
    private readonly EventWaitHandle? _auto;
    private readonly bool _owner;
    private RegisteredWaitHandle? _waitShow, _waitAuto;

    public SingleInstance(TimeSpan wait = default)
    {
        _mutex = new Mutex(false, MutexName);
        try
        {
            _owner = _mutex.WaitOne(wait);
        }
        catch (AbandonedMutexException)
        {
            _owner = true;
        }
        try
        {
            _show = new EventWaitHandle(false, EventResetMode.AutoReset, ShowName);
            _auto = new EventWaitHandle(false, EventResetMode.AutoReset, AutoName);
        }
        catch
        {
            // ohne Benachrichtigung weiter
        }
    }

    public bool IsFirst => _owner;

    public void SignalFirst(bool auto = false)
    {
        try { (auto ? _auto : _show)?.Set(); } catch { }
    }

    public void OnRequests(Action show, Action auto)
    {
        if (_show != null) _waitShow = ThreadPool.RegisterWaitForSingleObject(_show, (_, _) => show(), null, Timeout.Infinite, executeOnlyOnce: false);
        if (_auto != null) _waitAuto = ThreadPool.RegisterWaitForSingleObject(_auto, (_, _) => auto(), null, Timeout.Infinite, executeOnlyOnce: false);
    }

    public void Dispose()
    {
        _waitShow?.Unregister(null);
        _waitAuto?.Unregister(null);
        _show?.Dispose();
        _auto?.Dispose();
        if (_owner)
        {
            try { _mutex.ReleaseMutex(); } catch { }
        }
        _mutex.Dispose();
    }
}
