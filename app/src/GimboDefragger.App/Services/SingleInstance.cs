using System.Diagnostics;
using System.IO.Pipes;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text.Json;

namespace GimboDefragger.App.Services;

/// <summary>
/// Nur ein Programm gleichzeitig. Ein zweiter Start meldet sich beim ersten: "anzeigen" (normaler Start), "Automatik"
/// (Zeitplan, während das Programm schon im Infobereich läuft) oder ein Auftrag (Befehlszeile, Explorer), und beendet sich.
/// Aufträge kommen über eine benannte Pipe, die nur Administratoren und SYSTEM öffnen dürfen: ein Programm ohne Adminrechte
/// kann so keine unterschieben (Auftragsdateien in %APPDATA% hätte es austauschen können).
/// </summary>
public sealed class SingleInstance : IDisposable
{
    private const string MutexName = @"Local\GimboDefragger.Instanz";
    private const string ShowName = @"Local\GimboDefragger.Anzeigen";
    private const string AutoName = @"Local\GimboDefragger.Automatik";
    // Pipes kennen kein „Local\“: die Sitzung im Namen trennt angemeldete Benutzer
    private static readonly string PipeName = $"GimboDefragger.Auftrag.{Process.GetCurrentProcess().SessionId}";
    private const int MaxCommandBytes = 64 * 1024;

    private readonly Mutex _mutex;
    private readonly EventWaitHandle? _show;
    private readonly EventWaitHandle? _auto;
    private readonly bool _owner;
    private RegisteredWaitHandle? _waitShow, _waitAuto;
    private Action<string[]>? _onCommand;
    private CancellationTokenSource? _listen;
    private Task _loop = Task.CompletedTask;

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

    /// <summary>
    /// Auftrag an das laufende Programm übergeben. Wartet bis zu 60 s auf die Pipe (langsamer Start, Neustart: dann nimmt ihn
    /// das neue an). false, wenn das nicht ging.
    /// </summary>
    public static bool SendCommand(string[] args)
    {
        try
        {
            // nur Identifikation: ein fremder Server dürfte sich nicht als dieses Programm (mit Adminrechten) ausgeben
            using var pipe = new NamedPipeClientStream(".", PipeName, PipeDirection.Out, PipeOptions.None, TokenImpersonationLevel.Identification);
            pipe.Connect(60000);
            // ein Programm ohne Adminrechte könnte den Namen vorab belegt haben: dann nicht „übergeben“ melden
            if (!ServerIsElevated(pipe.SafePipeHandle)) return false;
            pipe.Write(JsonSerializer.SerializeToUtf8Bytes(args));
            return true;
        }
        catch
        {
            return false;
        }
    }

    public void OnRequests(Action show, Action auto, Action<string[]> command)
    {
        if (_show != null) _waitShow = ThreadPool.RegisterWaitForSingleObject(_show, (_, _) => show(), null, Timeout.Infinite, executeOnlyOnce: false);
        if (_auto != null) _waitAuto = ThreadPool.RegisterWaitForSingleObject(_auto, (_, _) => auto(), null, Timeout.Infinite, executeOnlyOnce: false);
        _onCommand = command;
        Listen();
    }

    /// <summary>Aufträge annehmen, einen nach dem anderen (so läuft keiner doppelt).</summary>
    public void Listen()
    {
        if (_onCommand is not { } command || _listen != null) return;
        var cts = _listen = new CancellationTokenSource();
        _loop = Task.Run(async () =>
        {
            while (!cts.IsCancellationRequested)
            {
                try
                {
                    // FirstPipeInstance: hat ein anderes Programm den Namen schon belegt, nicht dessen Pipe mitbenutzen
                    await using var pipe = NamedPipeServerStreamAcl.Create(PipeName, PipeDirection.In, 1, PipeTransmissionMode.Byte,
                        PipeOptions.Asynchronous | PipeOptions.FirstPipeInstance, 0, 0, Security());
                    await pipe.WaitForConnectionAsync(cts.Token);
                    // angenommen ist angenommen: das Lesen bricht beim Beenden nicht ab, nur bei einem zu langsamen Sender
                    using var slow = new CancellationTokenSource(5000);
                    var data = new byte[MaxCommandBytes];
                    int n = 0, r;
                    while (n < data.Length && (r = await pipe.ReadAsync(data.AsMemory(n), slow.Token)) > 0) n += r;
                    if (JsonSerializer.Deserialize<string[]>(data.AsSpan(0, n)) is { } a) command(a);
                }
                catch (OperationCanceledException) when (cts.IsCancellationRequested)
                {
                    return;
                }
                catch
                {
                    // kaputter Auftrag, zu langsamer Sender oder Name belegt: kurz warten, weiter annehmen
                    try { await Task.Delay(1000, cts.Token); } catch { return; }
                }
            }
        });
    }

    /// <summary>
    /// Beim Beenden oder Neustart: keine Aufträge mehr annehmen. Wer jetzt sendet, wartet auf die Pipe des neuen Prozesses,
    /// statt dass der Auftrag hier im Beenden verloren geht. Fertig, wenn ein gerade gelesener Auftrag übergeben ist.
    /// </summary>
    public Task StopListening()
    {
        _listen?.Cancel();
        _listen = null;
        return _loop;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GetNamedPipeServerProcessId(SafePipeHandle pipe, out uint processId);

    [DllImport("advapi32.dll", SetLastError = true)]
    private static extern bool OpenProcessToken(IntPtr process, uint access, out SafeAccessTokenHandle token);

    [DllImport("advapi32.dll", SetLastError = true)]
    private static extern bool GetTokenInformation(SafeAccessTokenHandle token, int infoClass, out int info, int length, out int returned);

    /// <summary>Läuft der Server der Pipe mit Adminrechten (wie Gimbo selbst)?</summary>
    private static bool ServerIsElevated(SafePipeHandle pipe)
    {
        try
        {
            if (!GetNamedPipeServerProcessId(pipe, out uint pid)) return false;
            using var p = Process.GetProcessById((int)pid);
            const uint TokenQuery = 0x8;
            const int TokenElevation = 20;
            if (!OpenProcessToken(p.Handle, TokenQuery, out var token)) return false;
            using (token) return GetTokenInformation(token, TokenElevation, out int elevated, 4, out _) && elevated != 0;
        }
        catch
        {
            return false;
        }
    }

    private static PipeSecurity Security()
    {
        var s = new PipeSecurity();
        s.AddAccessRule(new PipeAccessRule(new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null), PipeAccessRights.FullControl, AccessControlType.Allow));
        s.AddAccessRule(new PipeAccessRule(new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null), PipeAccessRights.FullControl, AccessControlType.Allow));
        return s;
    }

    public void Dispose()
    {
        _waitShow?.Unregister(null);
        _waitAuto?.Unregister(null);
        StopListening();
        _show?.Dispose();
        _auto?.Dispose();
        if (_owner)
        {
            try { _mutex.ReleaseMutex(); } catch { }
        }
        _mutex.Dispose();
    }
}
