#nullable disable
using System.Collections.Concurrent;
using System.Runtime.InteropServices;
using System.Text;
namespace Worldloom.Features.Coop.Data;

/// <summary>
/// La conexión por internet (`coop.md` §3) con libwebrtc, a través del puente
/// `nativo/webrtc/puente.cc`. libwebrtc avisa desde sus hilos; aquí todo se
/// pasa al hilo desde el que se abrió la conexión.
/// </summary>
public static class WebrtcNative
{
    const string Lib = "worldloom_rtc";
    delegate void Event(long peer, int channel, int kind, int value, nint a, int aLength, nint b, int bLength);
    // Guardado: si no, el recolector se lo lleva con libwebrtc usándolo.
    static readonly Event _event = OnEvent;
    static readonly ConcurrentDictionary<long, Peer> _peers = new();
    static long _next;
    static bool _started;
    static readonly bool Log = System.Environment.GetEnvironmentVariable("WL_RTC") == "1";

    /// <summary>Carpetas donde puede estar la biblioteca (junto al juego, o en el proyecto).</summary>
    public static readonly List<string> Folders = [System.AppContext.BaseDirectory];

    [DllImport(Lib)] static extern int wl_rtc_start(Event e);
    [DllImport(Lib)] static extern void wl_rtc_stop();
    [DllImport(Lib)] static extern nint wl_rtc_peer(long id, [MarshalAs(UnmanagedType.LPUTF8Str)] string stun);
    [DllImport(Lib)] static extern nint wl_rtc_channel(nint peer, [MarshalAs(UnmanagedType.LPUTF8Str)] string label, int id, int ordered, int maxRetransmits);
    [DllImport(Lib)] static extern void wl_rtc_create(nint peer, int request, int offer);
    [DllImport(Lib)] static extern void wl_rtc_describe(nint peer, int request, int local, [MarshalAs(UnmanagedType.LPUTF8Str)] string sdp, [MarshalAs(UnmanagedType.LPUTF8Str)] string type);
    [DllImport(Lib)] static extern void wl_rtc_candidate(nint peer, [MarshalAs(UnmanagedType.LPUTF8Str)] string mid, int index, [MarshalAs(UnmanagedType.LPUTF8Str)] string candidate);
    [DllImport(Lib)] static extern long wl_rtc_buffered(nint channel);
    [DllImport(Lib)] static extern void wl_rtc_send(nint channel, byte[] data, int length, int binary);
    [DllImport(Lib)] static extern void wl_rtc_channel_close(nint channel);
    [DllImport(Lib)] static extern void wl_rtc_free(nint peer, nint[] channels, int count);

    /// <summary>Deja lista la conexión; no carga nada hasta que se use.</summary>
    public static void Install()
    {
        NativeLibrary.SetDllImportResolver(typeof(WebrtcNative).Assembly, (name, _, _) =>
        {
            if (name != Lib) return 0;
            foreach (var f in Folders)
            {
                var path = System.IO.Path.Combine(f, Lib + ".dll");
                if (!System.IO.File.Exists(path)) continue;
                // Primero la grande: el puente la busca por nombre.
                NativeLibrary.Load(System.IO.Path.Combine(f, "libwebrtc.dll"));
                return NativeLibrary.Load(path);
            }
            return 0;
        });
        FactoryImplLib.Make = Open;
    }

    /// <summary>Al salir del juego: cierra lo que quede y apaga la biblioteca.</summary>
    public static void Stop()
    {
        if (!_started) return;
        _started = false;
        foreach (var p in _peers.Values) p.Free();
        wl_rtc_stop();
    }

    static async Task<RTCPeerConnection> Open(DartMap<string, object> config)
    {
        // La primera vez abre sus hilos: fuera del hilo del juego.
        if (!_started)
        {
            if (await Task.Run(() => wl_rtc_start(_event)) == 0) throw new System.InvalidOperationException("No arrancó la conexión por internet");
            _started = true;
        }
        var p = new Peer(System.Threading.Interlocked.Increment(ref _next), System.Threading.SynchronizationContext.Current);
        _peers[p.Id] = p;
        p.Handle = wl_rtc_peer(p.Id, "stun:stun.l.google.com:19302");
        if (p.Handle != 0) return p;
        _peers.TryRemove(p.Id, out _);
        throw new System.InvalidOperationException("No se pudo abrir la conexión");
    }

    static byte[] Bytes(nint at, int length)
    {
        var b = new byte[length];
        if (length > 0) Marshal.Copy(at, b, 0, length);
        return b;
    }

    static void OnEvent(long peer, int channel, int kind, int value, nint a, int aLength, nint b, int bLength)
    {
        if (!_peers.TryGetValue(peer, out var p)) return;
        byte[] first = Bytes(a, aLength), second = Bytes(b, bLength);
        if (Log) System.Console.WriteLine($"rtc {peer} canal {channel} aviso {kind} valor {value} {(kind == 3 ? aLength : Encoding.UTF8.GetString(first).Replace("\r\n", "|"))}");
        void Do() { if (p.Handle != 0) p.On(channel, kind, value, first, second); }
        if (p.Loop == null) Do(); else p.Loop.Post(_ => Do(), null);
    }

    static readonly RTCPeerConnectionState[] PeerStates =
    [
        RTCPeerConnectionState.RTCPeerConnectionStateNew, RTCPeerConnectionState.RTCPeerConnectionStateConnecting,
        RTCPeerConnectionState.RTCPeerConnectionStateConnected, RTCPeerConnectionState.RTCPeerConnectionStateDisconnected,
        RTCPeerConnectionState.RTCPeerConnectionStateFailed, RTCPeerConnectionState.RTCPeerConnectionStateClosed,
    ];
    static readonly RTCDataChannelState[] ChannelStates =
    [
        RTCDataChannelState.RTCDataChannelConnecting, RTCDataChannelState.RTCDataChannelOpen,
        RTCDataChannelState.RTCDataChannelClosing, RTCDataChannelState.RTCDataChannelClosed,
    ];

    sealed class Channel(Peer peer, nint handle) : RTCDataChannel
    {
        public readonly nint Handle = handle;
        bool Alive => peer.Handle != 0;
        // El de la biblioteca trae basura hasta el primer aviso: vale el último avisado.
        public RTCDataChannelState Last = RTCDataChannelState.RTCDataChannelConnecting;
        public override RTCDataChannelState State => Alive ? Last : RTCDataChannelState.RTCDataChannelClosed;
        public override long? BufferedAmount => Alive ? wl_rtc_buffered(Handle) : 0;
        public override Task Send(RTCDataChannelMessage m)
        {
            if (!Alive) return Task.CompletedTask;
            var data = m.IsBinary ? m.Binary : Encoding.UTF8.GetBytes(m.Text);
            wl_rtc_send(Handle, data, data.Length, m.IsBinary ? 1 : 0);
            return Task.CompletedTask;
        }
        public override Task Close() { if (Alive) wl_rtc_channel_close(Handle); return Task.CompletedTask; }
    }

    sealed class Peer(long id, System.Threading.SynchronizationContext loop) : RTCPeerConnection
    {
        public readonly long Id = id;
        public readonly System.Threading.SynchronizationContext Loop = loop;
        public nint Handle;
        readonly Dictionary<int, Channel> _channels = [];
        readonly ConcurrentDictionary<int, TaskCompletionSource<RTCSessionDescription>> _asked = new();
        int _request;

        public void On(int channel, int kind, int value, byte[] a, byte[] b)
        {
            switch (kind)
            {
                case 0: OnConnectionState?.Invoke(PeerStates[value]); break;
                case 1: OnIceCandidate?.Invoke(new(Encoding.UTF8.GetString(a), Encoding.UTF8.GetString(b), value)); break;
                case 2: if (_channels.TryGetValue(channel, out var c)) { c.Last = ChannelStates[value]; c.OnDataChannelState?.Invoke(c.Last); } break;
                case 3:
                    if (_channels.TryGetValue(channel, out c))
                        c.OnMessage?.Invoke(value != 0 ? new(default(RTCDataChannelMessage.CtorFromBinary), a) : new(Encoding.UTF8.GetString(a)));
                    break;
                case 4: if (_asked.TryRemove(value, out var t)) t.TrySetResult(new(Encoding.UTF8.GetString(a), Encoding.UTF8.GetString(b))); break;
                case 5: if (_asked.TryRemove(value, out t)) t.TrySetException(new System.InvalidOperationException(Encoding.UTF8.GetString(a))); break;
            }
        }

        Task<RTCSessionDescription> Ask(System.Action<int> send)
        {
            if (Handle == 0) return Task.FromException<RTCSessionDescription>(new System.InvalidOperationException("La conexión ya está cerrada"));
            var n = System.Threading.Interlocked.Increment(ref _request);
            var t = _asked[n] = new(TaskCreationOptions.RunContinuationsAsynchronously);
            send(n);
            return t.Task;
        }

        public override Task<RTCDataChannel> CreateDataChannel(string label, RTCDataChannelInit init)
        {
            var h = Handle == 0 ? 0 : wl_rtc_channel(Handle, label, (int)init.Id, init.Ordered ? 1 : 0, (int)init.MaxRetransmits);
            if (h == 0) throw new System.InvalidOperationException($"No se pudo abrir el canal {label}");
            return Task.FromResult<RTCDataChannel>(_channels[(int)init.Id] = new Channel(this, h));
        }
        public override Task<RTCSessionDescription> CreateOffer(DartMap<string, object> _ = null) => Ask(n => wl_rtc_create(Handle, n, 1));
        public override Task<RTCSessionDescription> CreateAnswer(DartMap<string, object> _ = null) => Ask(n => wl_rtc_create(Handle, n, 0));
        public override Task SetLocalDescription(RTCSessionDescription d) => Ask(n => wl_rtc_describe(Handle, n, 1, d.Sdp, d.Type));
        public override Task SetRemoteDescription(RTCSessionDescription d) => Ask(n => wl_rtc_describe(Handle, n, 0, d.Sdp, d.Type));
        public override Task AddCandidate(RTCIceCandidate c)
        {
            if (Handle != 0) wl_rtc_candidate(Handle, c.SdpMid ?? "", (int)(c.SdpMLineIndex ?? 0), c.Candidate);
            return Task.CompletedTask;
        }
        readonly object _gate = new();
        /// <summary>Espera a los hilos de libwebrtc.</summary>
        public void Free()
        {
            nint h;
            lock (_gate) { h = Handle; Handle = 0; }
            if (h == 0) return;
            nint[] channels = [.. System.Linq.Enumerable.Select(_channels.Values, c => c.Handle)];
            wl_rtc_free(h, channels, channels.Length);
            _peers.TryRemove(Id, out _);
        }
        public override async Task Close()
        {
            if (Handle == 0) return;
            await Task.Run(Free);
            foreach (var t in _asked.Values) t.TrySetException(new System.InvalidOperationException("La conexión se cerró"));
            _asked.Clear();
        }
        public override Task Dispose() => Close();
    }
}
