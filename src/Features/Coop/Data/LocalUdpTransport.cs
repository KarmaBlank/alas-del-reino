#nullable disable
using System.Net;
using System.Net.Sockets;
namespace Worldloom.Features.Coop.Data;

/// <summary>
/// Coop entre dos copias del juego en la misma PC, por UDP. Sin internet ni
/// salas: sirve para probar. El primer byte dice qué es: 0 saludo, 1 estado,
/// 2 evento, 3 adiós, 4 latido.
/// </summary>
public sealed class LocalUdpTransport : CoopTransport
{
    public const string Code = "LOCAL";
    public const long Port = 47777;
    public static readonly DartDuration Timeout = new(seconds: 6), Beat = new(seconds: 1);

    UdpClient _socket;
    readonly Dictionary<IPEndPoint, UdpLink> _peers = [];
    DartTimer _beat;

    static UdpClient Bind(int port)
    {
        var s = new UdpClient(new IPEndPoint(IPAddress.Loopback, port));
        // Que un "puerto cerrado" del otro lado no corte la escucha.
        s.Client.IOControl(-1744830452, [0], null);
        return s;
    }

    /// <summary>Recibe hasta que se cierre el socket. Los avisos llegan en el hilo del juego.</summary>
    static async Task Listen(UdpClient socket, System.Action<IPEndPoint, byte[]> on)
    {
        while (true)
        {
            UdpReceiveResult r;
            try { r = await socket.ReceiveAsync(); }
            catch (System.ObjectDisposedException) { return; }
            catch (SocketException) { if (socket.Client == null) return; continue; }
            if (r.Buffer.Length > 0) on(r.RemoteEndPoint, r.Buffer);
        }
    }

    public Task<string> Host(System.Action<CoopLink> onPeer)
    {
        try { _socket = Bind((int)Port); }
        catch (SocketException) { throw new CoopException("Ya hay una sala local abierta en esta PC (otra copia del juego)."); }
        var socket = _socket;
        _ = Listen(socket, (from, data) =>
        {
            if (_peers.TryGetValue(from, out var link)) { link.Receive(data); return; }
            if (data[0] != 0) return;
            _peers[from] = link = new UdpLink(socket, from, () => _peers.Remove(from));
            link.Send(0, []);
            onPeer(link);
        });
        StartBeat();
        return Task.FromResult(Code);
    }

    public async Task<CoopLink> Join(string code)
    {
        if (code != Code) throw new CoopException("La sala local se llama LOCAL.");
        var socket = _socket = Bind(0);
        var host = new IPEndPoint(IPAddress.Loopback, (int)Port);
        var link = new UdpLink(socket, host, () => { });
        var welcomed = new TaskCompletionSource();
        _ = Listen(socket, (from, data) =>
        {
            if (from.Port != Port) return;
            if (data[0] == 0) welcomed.TrySetResult(); else link.Receive(data);
        });
        for (var i = 0; i < 50 && !welcomed.Task.IsCompleted; i++)
        {
            link.Send(0, []);
            await Task.WhenAny(welcomed.Task, Task.Delay(200));
        }
        if (!welcomed.Task.IsCompleted)
        {
            socket.Close();
            throw new CoopException("No hay ninguna sala local abierta. Abre otra copia del juego y crea la sala primero.");
        }
        _peers[host] = link;
        StartBeat();
        return link;
    }

    void StartBeat() => _beat = DartTimer.Periodic(Beat, _ => { foreach (var l in new List<UdpLink>(_peers.Values)) l.Tick(); });

    public async Task Close()
    {
        _beat?.Cancel();
        foreach (var l in new List<UdpLink>(_peers.Values)) await l.Close();
        _peers.Clear();
        _socket?.Close();
        _socket = null;
    }
}

sealed class UdpLink(UdpClient socket, IPEndPoint to, System.Action onClosed) : CoopLink
{
    readonly DartStreamController<byte[]> _states = new();
    readonly DartStreamController<string> _events = new();
    readonly TaskCompletionSource _closed = new();
    long _heard = System.Environment.TickCount64;

    public void Send(byte type, byte[] body)
    {
        if (_closed.Task.IsCompleted) return;
        try { socket.Send([type, .. body], body.Length + 1, to); }
        catch (System.Exception e) when (e is SocketException or System.ObjectDisposedException) { }
    }

    public void Receive(byte[] data)
    {
        _heard = System.Environment.TickCount64;
        if (_closed.Task.IsCompleted) return;
        switch (data[0])
        {
            case 1: _states.Add(data[1..]); break;
            case 2: _events.Add(System.Text.Encoding.UTF8.GetString(data, 1, data.Length - 1)); break;
            case 3: _ = Close(); break;
        }
    }

    public void Tick()
    {
        if (System.Environment.TickCount64 - _heard > LocalUdpTransport.Timeout.InMilliseconds) _ = Close();
        else Send(4, []);
    }

    public DartStream<byte[]> States => _states.Stream;
    public DartStream<string> Events => _events.Stream;
    public Task Closed => _closed.Task;
    public void SendState(byte[] bytes) => Send(1, bytes);
    public void SendEvent(string text) => Send(2, System.Text.Encoding.UTF8.GetBytes(text));

    public Task Close()
    {
        if (_closed.Task.IsCompleted) return Task.CompletedTask;
        Send(3, []);
        _closed.SetResult();
        _ = _states.Close();
        _ = _events.Close();
        onClosed();
        return Task.CompletedTask;
    }
}
