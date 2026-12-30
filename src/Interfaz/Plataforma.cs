namespace Worldloom.Interfaz;

// Lo que se le pide a la ventana y al sistema. En las pruebas no hay nada
// detrás; en el juego lo pone `src/Godot/Ventana.cs`.

public sealed class AppLifecycleState(string n, long i) : DartEnum(n, i)
{
    public static readonly AppLifecycleState Resumed = new("resumed", 1), Inactive = new("inactive", 2), Hidden = new("hidden", 3);
}
public class AppLifecycleListener
{
    static readonly List<AppLifecycleListener> _all = [];
    readonly System.Action<AppLifecycleState> _on;
    public AppLifecycleListener(System.Action<AppLifecycleState> onStateChange = null) { _on = onStateChange; _all.Add(this); }
    public void Dispose() => _all.Remove(this);
    public static void Tell(AppLifecycleState s) { foreach (var l in _all.ToArray()) l._on?.Invoke(s); }
}
public sealed class DartPerformanceMode(string n, long i) : DartEnum(n, i)
{ public static readonly DartPerformanceMode Balanced = new("balanced", 0), Latency = new("latency", 1); }

public class FlutterView
{
    public Size PhysicalSize => Ui.Screen * Ui.PixelRatio;
    public double DevicePixelRatio => Ui.PixelRatio;
}
public class PlatformDispatcher
{
    public static readonly PlatformDispatcher Instance = new();
    readonly FlutterView _view = new();
    public IEnumerable<FlutterView> Views => [_view];
    public FlutterView ImplicitView => _view;
    public void RequestDartPerformanceMode(DartPerformanceMode mode) { }
}
public static class View { public static FlutterView Of(BuildContext context) { MediaQuery.SizeOf(context); return PlatformDispatcher.Instance.ImplicitView; } }

public class ClipboardData(string text) { public readonly string Text = text; }
public static class Clipboard
{
    public static System.Action<string> Put = _ => { };
    public static System.Func<string> Take = () => "";
    public static Task SetData(ClipboardData data) { Put(data.Text); return Task.CompletedTask; }
}

public class PlatformException(string code) : DartException(code);
public class MissingPluginException(string message = null) : DartException(message);

/// <summary>Un pedido a la ventana por su nombre.</summary>
public class MethodChannel(string name)
{
    /// <summary>Quien contesta: (canal, pedido, datos) → respuesta.</summary>
    public static System.Func<string, string, object, object> Answer = (_, _, _) => null;
    public Task<T> InvokeMethod<T>(string method, object arguments = null) =>
        Task.FromResult(Answer(name, method, arguments) is T t ? t : default);
}

public class AssetBundle
{
    /// <summary>De dónde se leen los archivos del juego.</summary>
    public static System.Func<string, string> Read = System.IO.File.ReadAllText;
    public static System.Func<IEnumerable<string>> ListAll = () => [];
    public Task<string> LoadString(string key, bool cache = true) => Task.FromResult(Read(key));
}
public static class AssetBundleLib { public static readonly AssetBundle RootBundle = new(); }
public class AssetManifest
{
    public DartList<string> ListAssets() => DartList<string>.Of(AssetBundle.ListAll());
    public static Task<AssetManifest> LoadFromAssetBundle(AssetBundle bundle) => Task.FromResult(new AssetManifest());
}

// ── Mandos ─────────────────────────────────────────────────────────────

public sealed class GamepadAxis(string n, long i) : DartEnum(n, i)
{
    public static readonly GamepadAxis LeftStickX = new("leftStickX", 0), LeftStickY = new("leftStickY", 1), RightStickX = new("rightStickX", 2),
        RightStickY = new("rightStickY", 3), LeftTrigger = new("leftTrigger", 4), RightTrigger = new("rightTrigger", 5);
}
public sealed class GamepadButton(string n, long i) : DartEnum(n, i)
{
    public static readonly GamepadButton A = new("a", 0), B = new("b", 1), X = new("x", 2), Y = new("y", 3), LeftBumper = new("leftBumper", 4),
        RightBumper = new("rightBumper", 5), LeftTrigger = new("leftTrigger", 6), RightTrigger = new("rightTrigger", 7), Back = new("back", 8),
        Start = new("start", 9), Home = new("home", 10), LeftStick = new("leftStick", 11), RightStick = new("rightStick", 12),
        DpadUp = new("dpadUp", 13), DpadDown = new("dpadDown", 14), DpadLeft = new("dpadLeft", 15), DpadRight = new("dpadRight", 16);
}
public class NormalizedGamepadEvent { public GamepadAxis Axis; public GamepadButton Button; public double Value; }
public class GamepadController { public string Name; }
public sealed class GamepadConnectionEventType(string n, long i) : DartEnum(n, i)
{ public static readonly GamepadConnectionEventType Connected = new("connected", 0), Disconnected = new("disconnected", 1); }
public class GamepadConnectionEvent { public GamepadConnectionEventType Type; public string Name; }
public static class Gamepads
{
    public static readonly DartStreamController<NormalizedGamepadEvent> Moves = DartStreamController<NormalizedGamepadEvent>.Broadcast();
    public static readonly DartStreamController<GamepadConnectionEvent> Plugs = DartStreamController<GamepadConnectionEvent>.Broadcast();
    public static System.Func<IEnumerable<string>> Names = () => [];
    public static DartStream<NormalizedGamepadEvent> NormalizedEvents => Moves.Stream;
    public static DartStream<GamepadConnectionEvent> ConnectionEvents => Plugs.Stream;
    public static Task<DartList<GamepadController>> List()
    {
        var l = new DartList<GamepadController>();
        foreach (var n in Names()) l.Add(new GamepadController { Name = n });
        return Task.FromResult(l);
    }
}

// ── Red entre jugadores ────────────────────────────────────────────────

public sealed class RTCDataChannelState(string n, long i) : DartEnum(n, i)
{
    public static readonly RTCDataChannelState RTCDataChannelConnecting = new("RTCDataChannelConnecting", 0),
        RTCDataChannelOpen = new("RTCDataChannelOpen", 1), RTCDataChannelClosing = new("RTCDataChannelClosing", 2), RTCDataChannelClosed = new("RTCDataChannelClosed", 3);
}
public sealed class RTCPeerConnectionState(string n, long i) : DartEnum(n, i)
{
    public static readonly RTCPeerConnectionState RTCPeerConnectionStateClosed = new("RTCPeerConnectionStateClosed", 0),
        RTCPeerConnectionStateFailed = new("RTCPeerConnectionStateFailed", 1), RTCPeerConnectionStateDisconnected = new("RTCPeerConnectionStateDisconnected", 2),
        RTCPeerConnectionStateNew = new("RTCPeerConnectionStateNew", 3), RTCPeerConnectionStateConnecting = new("RTCPeerConnectionStateConnecting", 4),
        RTCPeerConnectionStateConnected = new("RTCPeerConnectionStateConnected", 5);
}
public class RTCDataChannelInit { public long Id, MaxRetransmits = -1; public bool Negotiated, Ordered = true; }
public class RTCDataChannelMessage
{
    public struct CtorFromBinary { }
    public RTCDataChannelMessage(string text) => Text = text;
    public RTCDataChannelMessage(CtorFromBinary _, byte[] binary) { Binary = binary; IsBinary = true; }
    public readonly string Text;
    public readonly byte[] Binary;
    public readonly bool IsBinary;
}
public class RTCIceCandidate(string candidate, string sdpMid, long? sdpMLineIndex)
{
    public readonly string Candidate = candidate, SdpMid = sdpMid;
    public readonly long? SdpMLineIndex = sdpMLineIndex;
    public object ToMap() => new DartMap<string, object> { ["candidate"] = Candidate, ["sdpMid"] = SdpMid, ["sdpMLineIndex"] = SdpMLineIndex };
}
public class RTCSessionDescription(string sdp, string type) { public readonly string Sdp = sdp, Type = type; }
public abstract class RTCDataChannel
{
    public System.Action<RTCDataChannelState> OnDataChannelState;
    public System.Action<RTCDataChannelMessage> OnMessage;
    public abstract RTCDataChannelState State { get; }
    public abstract long? BufferedAmount { get; }
    public abstract Task Send(RTCDataChannelMessage message);
    public abstract Task Close();
}
public abstract class RTCPeerConnection
{
    public System.Action<RTCPeerConnectionState> OnConnectionState;
    public System.Action<RTCIceCandidate> OnIceCandidate;
    public abstract Task<RTCDataChannel> CreateDataChannel(string label, RTCDataChannelInit dataChannelDict);
    public abstract Task<RTCSessionDescription> CreateOffer(DartMap<string, object> constraints = null);
    public abstract Task<RTCSessionDescription> CreateAnswer(DartMap<string, object> constraints = null);
    public abstract Task SetLocalDescription(RTCSessionDescription description);
    public abstract Task SetRemoteDescription(RTCSessionDescription description);
    public abstract Task AddCandidate(RTCIceCandidate candidate);
    public abstract Task Close();
    public abstract Task Dispose();
}
public static class FactoryImplLib
{
    /// <summary>Quien arma la conexión (todavía no está puesta en Godot).</summary>
    public static System.Func<DartMap<string, object>, Task<RTCPeerConnection>> Make =
        _ => throw new MissingPluginException("Todavía no hay conexión por internet en esta versión");
    public static Task<RTCPeerConnection> CreatePeerConnection(DartMap<string, object> configuration, DartMap<string, object> constraints = null) => Make(configuration);
}

public sealed class DartCharacters(string s)
{
    readonly string[] _all = Split(s);
    static string[] Split(string s)
    {
        var l = new List<string>();
        var e = System.Globalization.StringInfo.GetTextElementEnumerator(s);
        while (e.MoveNext()) l.Add(e.GetTextElement());
        return [.. l];
    }
    public long Length => _all.Length;
    public DartCharacters Take(long n) => new(string.Concat(_all[..(int)System.Math.Min(n, _all.Length)]));
    public string First => _all[0];
    public override string ToString() => string.Concat(_all);
}
public static class StringCharacters { extension(string self) { public DartCharacters Characters => new(self); } }
