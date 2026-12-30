namespace Worldloom.Interfaz;

// Ratón, teclado y foco.

public sealed class PointerDeviceKind(string n, long i) : DartEnum(n, i)
{
    public static readonly PointerDeviceKind Touch = new("touch", 0), Mouse = new("mouse", 1), Stylus = new("stylus", 2), Trackpad = new("trackpad", 4);
}
public sealed class HitTestBehavior(string n, long i) : DartEnum(n, i)
{ public static readonly HitTestBehavior DeferToChild = new("deferToChild", 0), Opaque = new("opaque", 1), Translucent = new("translucent", 2); }

public static class EventsLib { public const long KPrimaryMouseButton = 1, KSecondaryMouseButton = 2, KMiddleMouseButton = 4; }

public abstract class PointerEvent
{
    /// <summary>Dónde, visto desde la pieza que lo recibe.</summary>
    public Offset LocalPosition = Offset.Zero;
    public Offset Position = Offset.Zero, Delta = Offset.Zero;
    public long Buttons;
    public PointerDeviceKind Kind = PointerDeviceKind.Mouse;
    public PointerEvent To(Offset local) { var e = (PointerEvent)MemberwiseClone(); e.LocalPosition = local; return e; }
}
public class PointerDownEvent : PointerEvent;
public class PointerMoveEvent : PointerEvent;
public class PointerUpEvent : PointerEvent;
public class PointerHoverEvent : PointerEvent;
public class PointerEnterEvent : PointerEvent;
public class PointerExitEvent : PointerEvent;
public class PointerCancelEvent : PointerEvent;
public abstract class PointerSignalEvent : PointerEvent;
public class PointerScrollEvent : PointerSignalEvent { public Offset ScrollDelta = Offset.Zero; }

public class TapDownDetails(Offset global, Offset local) { public readonly Offset GlobalPosition = global, LocalPosition = local; }
public class TapUpDetails(Offset global, Offset local) { public readonly Offset GlobalPosition = global, LocalPosition = local; }

public class MouseCursor(string name)
{
    public readonly string Name = name;
    public static readonly MouseCursor Defer = new("");
}
public static class SystemMouseCursors
{
    public static readonly MouseCursor Click = new("click"), None = new("none"), Text = new("text"), Basic = new("basic");
}

/// <summary>Reparte lo que hace el ratón entre las piezas.</summary>
public static class Mouse
{
    static Offset _at = Offset.Zero;
    static long _buttons;
    static List<(RenderBox Box, Offset At)> _held;
    static HashSet<RenderBox> _over = [];
    /// <summary>El puntero que pide lo que hay debajo.</summary>
    public static MouseCursor Cursor { get; private set; } = SystemMouseCursors.Basic;
    public static System.Action<MouseCursor> OnCursor;
    /// <summary>Alguna pieza se lleva el botón (el mundo no).</summary>
    internal static object TapOwner;
    internal static bool ScrollTaken;
    /// <summary>Se enteran de todo hasta que se suelta (arrastrar).</summary>
    internal static System.Action<PointerEvent> Drag;

    static List<(RenderBox Box, Offset At)> Hits(Offset p)
    {
        var l = new List<(RenderBox, Offset)>();
        Ui.Root?.Render?.HitTest(p, l);
        return l;
    }

    static void Send(PointerEvent e, List<(RenderBox Box, Offset At)> to)
    {
        e.Position = _at;
        e.Buttons = _buttons;
        foreach (var (b, _) in to) if (b.Attached) b.Pointer(e.To(b.GlobalToLocal(_at)));
    }

    public static void Move(double x, double y, double dx, double dy)
    {
        _at = new(x, y);
        PointerEvent e = _held != null ? new PointerMoveEvent() : new PointerHoverEvent();
        e.Delta = new(dx, dy);
        if (_held != null) Send(e, _held);
        Drag?.Invoke(e);
        Hover();
    }

    static void Hover()
    {
        var hits = Hits(_at);
        var now = new HashSet<RenderBox>();
        MouseCursor cursor = null;
        foreach (var (b, _) in hits)
            if (b is RenderMouse m)
            {
                now.Add(m);
                if (cursor == null && m.Cursor != MouseCursor.Defer) cursor = m.Cursor;
            }
        foreach (var b in _over) if (!now.Contains(b)) ((RenderMouse)b).Exit?.Invoke(new PointerExitEvent());
        foreach (var b in now) if (!_over.Contains(b)) ((RenderMouse)b).Enter?.Invoke(new PointerEnterEvent());
        _over = now;
        cursor ??= SystemMouseCursors.Basic;
        if (cursor != Cursor) { Cursor = cursor; OnCursor?.Invoke(cursor); }
    }

    public static void Button(double x, double y, long button, bool down)
    {
        _at = new(x, y);
        var was = _buttons;
        _buttons = down ? _buttons | button : _buttons & ~button;
        if (down && was == 0)
        {
            TapOwner = null;
            _held = Hits(_at);
            Focus.PressedAt(_held);
            Send(new PointerDownEvent(), _held);
        }
        else if (!down && _buttons == 0)
        {
            var h = _held ?? [];
            _held = null;
            var up = new PointerUpEvent { Position = _at };
            Send(up, h);
            Drag?.Invoke(up);
            Drag = null;
            Hover();
        }
        else if (_held != null) Send(new PointerMoveEvent(), _held);
    }

    public static void Wheel(double x, double y, double dx, double dy)
    {
        _at = new(x, y);
        ScrollTaken = false;
        Send(new PointerScrollEvent { ScrollDelta = new(dx, dy) }, Hits(_at));
    }
}

public class Listener(
    System.Action<PointerDownEvent> onPointerDown = null, System.Action<PointerMoveEvent> onPointerMove = null,
    System.Action<PointerUpEvent> onPointerUp = null, System.Action<PointerSignalEvent> onPointerSignal = null,
    HitTestBehavior behavior = null, Widget child = null, Key key = null) : SingleChildWidget(child, key)
{
    public override RenderBox CreateRender(BuildContext context) { var r = new R(); UpdateRender(context, r); return r; }
    public override void UpdateRender(BuildContext context, RenderBox b)
    { var r = (R)b; (r.Down, r.Move, r.Up, r.Signal, r.Whole) = (onPointerDown, onPointerMove, onPointerUp, onPointerSignal, behavior == HitTestBehavior.Opaque); }
    sealed class R : RenderBox
    {
        public System.Action<PointerDownEvent> Down;
        public System.Action<PointerMoveEvent> Move;
        public System.Action<PointerUpEvent> Up;
        public System.Action<PointerSignalEvent> Signal;
        public bool Whole;
        protected override bool HitSelf(Offset p) => Whole;
        public override void Pointer(PointerEvent e)
        {
            switch (e)
            {
                case PointerDownEvent d: Down?.Invoke(d); break;
                case PointerMoveEvent m: Move?.Invoke(m); break;
                case PointerUpEvent u: Up?.Invoke(u); break;
                case PointerSignalEvent s: Signal?.Invoke(s); break;
            }
        }
    }
}

public class MouseRegion(
    System.Action<PointerEnterEvent> onEnter = null, System.Action<PointerExitEvent> onExit = null,
    MouseCursor cursor = null, Widget child = null, Key key = null) : SingleChildWidget(child, key)
{
    public override RenderBox CreateRender(BuildContext context) { var r = new RenderMouse(); UpdateRender(context, r); return r; }
    public override void UpdateRender(BuildContext context, RenderBox b)
    { var r = (RenderMouse)b; (r.Enter, r.Exit, r.Cursor) = (onEnter, onExit, cursor ?? MouseCursor.Defer); }
}
sealed class RenderMouse : RenderBox
{
    public System.Action<PointerEnterEvent> Enter;
    public System.Action<PointerExitEvent> Exit;
    public MouseCursor Cursor;
    protected override bool HitSelf(Offset p) => true;
}

public class IgnorePointer(bool ignoring = true, Widget child = null, Key key = null) : SingleChildWidget(child, key)
{
    public override RenderBox CreateRender(BuildContext context) => new R { Off = ignoring };
    public override void UpdateRender(BuildContext context, RenderBox b) => ((R)b).Off = ignoring;
    sealed class R : RenderBox
    {
        public bool Off;
        public override bool HitTest(Offset p, List<(RenderBox, Offset)> hits) => !Off && base.HitTest(p, hits);
    }
}
public class AbsorbPointer(bool absorbing = true, Widget child = null, Key key = null) : SingleChildWidget(child, key)
{
    public override RenderBox CreateRender(BuildContext context) => new R { On = absorbing };
    public override void UpdateRender(BuildContext context, RenderBox b) => ((R)b).On = absorbing;
    sealed class R : RenderBox
    {
        public bool On;
        public override bool HitTest(Offset p, List<(RenderBox, Offset)> hits) => On ? Contains(p) : base.HitTest(p, hits);
    }
}

public class GestureDetector(
    Widget child = null, System.Action<TapDownDetails> onTapDown = null, System.Action<TapUpDetails> onTapUp = null,
    System.Action onTap = null, System.Action onTapCancel = null, System.Action onSecondaryTap = null,
    HitTestBehavior behavior = null, Key key = null) : SingleChildWidget(child, key)
{
    public override RenderBox CreateRender(BuildContext context) { var r = new R(); UpdateRender(context, r); return r; }
    public override void UpdateRender(BuildContext context, RenderBox b)
    { var r = (R)b; (r.Down, r.Up, r.Tap, r.Cancel, r.Second) = (onTapDown, onTapUp, onTap, onTapCancel, onSecondaryTap); }
    /// <summary>El toque es de la pieza más adentro que lo quiera.</summary>
    sealed class R : RenderBox
    {
        public System.Action<TapDownDetails> Down;
        public System.Action<TapUpDetails> Up;
        public System.Action Tap, Cancel, Second;
        Offset _from;
        bool _second;
        protected override bool HitSelf(Offset p) => Kid == null;
        public override void Pointer(PointerEvent e)
        {
            switch (e)
            {
                case PointerDownEvent:
                    _second = e.Buttons == EventsLib.KSecondaryMouseButton;
                    var wants = _second ? Second != null : e.Buttons == EventsLib.KPrimaryMouseButton && (Tap ?? Cancel) != null | Down != null | Up != null;
                    if (!wants || Mouse.TapOwner != null) return;
                    Mouse.TapOwner = this;
                    _from = e.Position;
                    if (!_second) Down?.Invoke(new(e.Position, e.LocalPosition));
                    break;
                case PointerMoveEvent when Mouse.TapOwner == this && (e.Position - _from).Distance > 18:
                    Mouse.TapOwner = null;
                    if (!_second) Cancel?.Invoke();
                    break;
                case PointerUpEvent when Mouse.TapOwner == this:
                    Mouse.TapOwner = null;
                    if (_second) { Second(); return; }
                    Up?.Invoke(new(e.Position, e.LocalPosition));
                    Tap?.Invoke();
                    break;
            }
        }
    }
}

// ── Teclado ────────────────────────────────────────────────────────────

public class PhysicalKeyboardKey(long usbHidUsage)
{
    public readonly long UsbHidUsage = usbHidUsage;
    public override bool Equals(object o) => o is PhysicalKeyboardKey k && k.UsbHidUsage == UsbHidUsage;
    public static bool operator ==(PhysicalKeyboardKey a, PhysicalKeyboardKey b) => object.Equals(a, b);
    public static bool operator !=(PhysicalKeyboardKey a, PhysicalKeyboardKey b) => !object.Equals(a, b);
    public override int GetHashCode() => UsbHidUsage.GetHashCode();
}

public class LogicalKeyboardKey(long keyId)
{
    public readonly long KeyId = keyId;
    static readonly Dictionary<long, string> _names = [];
    public string KeyLabel => _names.TryGetValue(KeyId, out var s) ? s : KeyId is > 32 and < 0x10000 ? ((char)KeyId).ToString().ToUpperInvariant() : "";
    public override bool Equals(object o) => o is LogicalKeyboardKey k && k.KeyId == KeyId;
    // El juego las compara con ==, como en Dart: sin esto solo valdría el mismo objeto.
    public static bool operator ==(LogicalKeyboardKey a, LogicalKeyboardKey b) => a?.KeyId == b?.KeyId;
    public static bool operator !=(LogicalKeyboardKey a, LogicalKeyboardKey b) => a?.KeyId != b?.KeyId;
    public override int GetHashCode() => KeyId.GetHashCode();

    static LogicalKeyboardKey N(long id, string name = null)
    {
        if (name != null) _names[id] = name;
        return new(id);
    }
    // Los mismos números de siempre: van en las teclas guardadas.
    public static readonly LogicalKeyboardKey
        Space = N(0x20, " "), Slash = N(0x2f), Backspace = N(0x100000008, "Backspace"), Tab = N(0x100000009, "Tab"),
        Enter = N(0x10000000d, "Enter"), Escape = N(0x10000001b, "Escape"), Delete = N(0x10000007f, "Delete"),
        CapsLock = N(0x100000104, "Caps Lock"),
        ArrowDown = N(0x100000301, "Arrow Down"), ArrowLeft = N(0x100000302, "Arrow Left"),
        ArrowRight = N(0x100000303, "Arrow Right"), ArrowUp = N(0x100000304, "Arrow Up"),
        End = N(0x100000305, "End"), Home = N(0x100000306, "Home"), PageDown = N(0x100000307, "Page Down"),
        PageUp = N(0x100000308, "Page Up"), Insert = N(0x100000407, "Insert"),
        F1 = N(0x100000801, "F1"), F2 = N(0x100000802, "F2"), F3 = N(0x100000803, "F3"), F4 = N(0x100000804, "F4"),
        F5 = N(0x100000805, "F5"), F6 = N(0x100000806, "F6"), F7 = N(0x100000807, "F7"), F8 = N(0x100000808, "F8"),
        F9 = N(0x100000809, "F9"), F10 = N(0x10000080a, "F10"), F11 = N(0x10000080b, "F11"), F12 = N(0x10000080c, "F12"),
        ControlLeft = N(0x200000100, "Control Left"), ControlRight = N(0x200000101, "Control Right"),
        ShiftLeft = N(0x200000102, "Shift Left"), ShiftRight = N(0x200000103, "Shift Right"),
        AltLeft = N(0x200000104, "Alt Left"), AltRight = N(0x200000105, "Alt Right"),
        MetaLeft = N(0x200000106, "Meta Left"), MetaRight = N(0x200000107, "Meta Right"),
        NumpadEnter = N(0x20000020d, "Numpad Enter"), NumpadMultiply = N(0x20000022a, "Numpad Multiply"),
        NumpadAdd = N(0x20000022b, "Numpad Add"), NumpadSubtract = N(0x20000022d, "Numpad Subtract"),
        NumpadDecimal = N(0x20000022e, "Numpad Decimal"), NumpadDivide = N(0x20000022f, "Numpad Divide"),
        Numpad0 = N(0x200000230, "Numpad 0"), Numpad1 = N(0x200000231, "Numpad 1"), Numpad2 = N(0x200000232, "Numpad 2"),
        Numpad3 = N(0x200000233, "Numpad 3"), Numpad4 = N(0x200000234, "Numpad 4"), Numpad5 = N(0x200000235, "Numpad 5"),
        Numpad6 = N(0x200000236, "Numpad 6"), Numpad7 = N(0x200000237, "Numpad 7"), Numpad8 = N(0x200000238, "Numpad 8"),
        Numpad9 = N(0x200000239, "Numpad 9"),
        Digit0 = N('0'), Digit1 = N('1'), Digit2 = N('2'), Digit3 = N('3'), Digit4 = N('4'), Digit5 = N('5'),
        Digit6 = N('6'), Digit7 = N('7'), Digit8 = N('8'), Digit9 = N('9'),
        KeyA = N('a'), KeyB = N('b'), KeyC = N('c'), KeyD = N('d'), KeyE = N('e'), KeyF = N('f'), KeyG = N('g'),
        KeyH = N('h'), KeyI = N('i'), KeyJ = N('j'), KeyK = N('k'), KeyL = N('l'), KeyM = N('m'), KeyN = N('n'),
        KeyO = N('o'), KeyP = N('p'), KeyQ = N('q'), KeyR = N('r'), KeyS = N('s'), KeyT = N('t'), KeyU = N('u'),
        KeyV = N('v'), KeyW = N('w'), KeyX = N('x'), KeyY = N('y'), KeyZ = N('z');
}

public abstract class KeyEvent(PhysicalKeyboardKey physicalKey, LogicalKeyboardKey logicalKey, DartDuration timeStamp, string character)
{
    public readonly PhysicalKeyboardKey PhysicalKey = physicalKey;
    public readonly LogicalKeyboardKey LogicalKey = logicalKey;
    public readonly DartDuration TimeStamp = timeStamp;
    public readonly string Character = character;
}
public class KeyDownEvent(PhysicalKeyboardKey physicalKey, LogicalKeyboardKey logicalKey, DartDuration timeStamp, string character = null)
    : KeyEvent(physicalKey, logicalKey, timeStamp, character);
public class KeyUpEvent(PhysicalKeyboardKey physicalKey, LogicalKeyboardKey logicalKey, DartDuration timeStamp)
    : KeyEvent(physicalKey, logicalKey, timeStamp, null);
public class KeyRepeatEvent(PhysicalKeyboardKey physicalKey, LogicalKeyboardKey logicalKey, DartDuration timeStamp, string character = null)
    : KeyEvent(physicalKey, logicalKey, timeStamp, character);

public sealed class KeyEventResult(string n, long i) : DartEnum(n, i)
{ public static readonly KeyEventResult Handled = new("handled", 0), Ignored = new("ignored", 1); }

public class HardwareKeyboard
{
    public static readonly HardwareKeyboard Instance = new();
    readonly Dictionary<LogicalKeyboardKey, bool> _down = [];
    readonly List<System.Func<KeyEvent, bool>> _handlers = [];
    public DartSet<LogicalKeyboardKey> LogicalKeysPressed
    {
        get { var s = new DartSet<LogicalKeyboardKey>(); foreach (var k in _down.Keys) s.Add(k); return s; }
    }
    bool Any(LogicalKeyboardKey a, LogicalKeyboardKey b) => _down.ContainsKey(a) || _down.ContainsKey(b);
    public bool IsAltPressed => Any(LogicalKeyboardKey.AltLeft, LogicalKeyboardKey.AltRight);
    public bool IsControlPressed => Any(LogicalKeyboardKey.ControlLeft, LogicalKeyboardKey.ControlRight);
    public bool IsShiftPressed => Any(LogicalKeyboardKey.ShiftLeft, LogicalKeyboardKey.ShiftRight);
    public void AddHandler(System.Func<KeyEvent, bool> handler) => _handlers.Add(handler);
    public void RemoveHandler(System.Func<KeyEvent, bool> handler) => _handlers.Remove(handler);

    /// <summary>Una tecla (la da la ventana): primero los atajos, después el foco.</summary>
    public void Take(KeyEvent e)
    {
        if (e is KeyDownEvent) _down[e.LogicalKey] = true;
        else if (e is KeyUpEvent) _down.Remove(e.LogicalKey);
        var used = false;
        foreach (var h in _handlers.ToArray()) used |= h(e);
        if (!used) FocusManager.Instance.Take(e);
    }

    /// <summary>La ventana perdió el foco: se sueltan todas.</summary>
    public void ReleaseAll()
    {
        foreach (var k in new List<LogicalKeyboardKey>(_down.Keys)) Take(new KeyUpEvent(new(0), k, DartDuration.Zero));
    }
}

// ── Foco ───────────────────────────────────────────────────────────────

public class FocusManager : ChangeNotifier
{
    public static readonly FocusManager Instance = new();
    public FocusNode PrimaryFocus { get; private set; }
    internal readonly List<FocusNode> All = [];

    internal void Set(FocusNode n)
    {
        if (PrimaryFocus == n) return;
        var was = PrimaryFocus;
        PrimaryFocus = n;
        was?.NotifyListeners();
        n?.NotifyListeners();
        NotifyListeners();
    }

    internal void Take(KeyEvent e)
    {
        // Del que tiene el foco hacia afuera, hasta que alguno la use.
        for (var x = PrimaryFocus?.Held; x != null; x = x.Parent)
            if (x is StatefulElement { State: Focus.S s } && s.Node.OnKeyEvent?.Invoke(s.Node, e) == KeyEventResult.Handled) return;
    }
}

public class FocusNode(
    string debugLabel = null, System.Func<FocusNode, KeyEvent, KeyEventResult> onKeyEvent = null,
    bool skipTraversal = false, bool canRequestFocus = true) : ChangeNotifier
{
    public System.Func<FocusNode, KeyEvent, KeyEventResult> OnKeyEvent = onKeyEvent;
    internal Element Held;
    public string DebugLabel => debugLabel;
    public BuildContext Context => Held;
    public bool HasFocus
    {
        get
        {
            for (var x = FocusManager.Instance.PrimaryFocus?.Held; x != null; x = x.Parent) if (x == Held) return true;
            return FocusManager.Instance.PrimaryFocus == this;
        }
    }
    public void RequestFocus(FocusNode node = null) { if (canRequestFocus) FocusManager.Instance.Set(node ?? this); }
    public void Unfocus()
    {
        if (FocusManager.Instance.PrimaryFocus != this) return;
        // Vuelve al de afuera (la página del juego).
        for (var x = Held?.Parent; x != null; x = x.Parent)
            if (x is StatefulElement { State: Focus.S s }) { FocusManager.Instance.Set(s.Node); return; }
        FocusManager.Instance.Set(null);
    }
    public override void Dispose()
    {
        if (FocusManager.Instance.PrimaryFocus == this) Unfocus();
        base.Dispose();
    }
}

public class Focus(
    Widget child, FocusNode focusNode = null, bool autofocus = false,
    System.Func<FocusNode, KeyEvent, KeyEventResult> onKeyEvent = null, bool? skipTraversal = null, Key key = null) : StatefulWidget(key)
{
    readonly Widget _child = child;
    readonly FocusNode _node = focusNode;
    readonly bool _auto = autofocus;
    readonly System.Func<FocusNode, KeyEvent, KeyEventResult> _onKey = onKeyEvent;
    public override State CreateState() => new S();

    internal static void PressedAt(List<(RenderBox Box, Offset At)> hits)
    {
        // Tocar fuera de un campo de texto le quita el foco.
        if (FocusManager.Instance.PrimaryFocus is not { } f || f.Held is not StatefulElement { State: S { Leaves: true } }) return;
        foreach (var (b, _) in hits) if (b == f.Held.Render) return;
        f.Unfocus();
    }

    internal sealed class S : State<Focus>
    {
        public FocusNode Node;
        FocusNode _own;
        public bool Leaves => Widget is TextFocus;
        void Take()
        {
            Node = Widget._node ?? (_own ??= new FocusNode());
            Node.Held = Owner;
            if (Widget._onKey != null) Node.OnKeyEvent = Widget._onKey;
        }
        public override void InitState()
        {
            Take();
            if (Widget._auto) SchedulerBinding.Instance.AddPostFrameCallback(_ =>
            {
                if (Mounted && FocusManager.Instance.PrimaryFocus?.Held is not { Alive: true }) Node.RequestFocus();
            });
        }
        public override void DidUpdateWidget(Focus old) => Take();
        public override void Dispose()
        {
            if (FocusManager.Instance.PrimaryFocus == Node) Node.Unfocus();
            if (Node.Held == Owner) Node.Held = null;
        }
        public override Widget Build(BuildContext context) => Widget._child;
    }
}
/// <summary>El foco de un campo de texto: tocar afuera lo suelta.</summary>
sealed class TextFocus(Widget child, FocusNode focusNode, System.Func<FocusNode, KeyEvent, KeyEventResult> onKeyEvent)
    : Focus(child, focusNode, false, onKeyEvent);

public class ExcludeFocus(Widget child, bool excluding = true, Key key = null) : JustChild(child, key);

// ── Arrastrar cosas ────────────────────────────────────────────────────

public class DragTargetDetails<T>(T data, Offset offset) { public readonly T Data = data; public readonly Offset Offset = offset; }
public class DraggableDetails(bool wasAccepted) { public readonly bool WasAccepted = wasAccepted; }

/// <summary>Quien puede recibir lo que se arrastra.</summary>
interface IDropPlace { bool Offer(object data); bool Drop(object data, Offset at); void Over(object data); void Out(); }

public class DragTarget<T>(
    System.Func<BuildContext, DartList<T>, DartList<object>, Widget> builder,
    System.Func<DragTargetDetails<T>, bool> onWillAcceptWithDetails = null,
    System.Action<DragTargetDetails<T>> onAcceptWithDetails = null, Key key = null) : StatefulWidget(key)
{
    readonly System.Func<BuildContext, DartList<T>, DartList<object>, Widget> _builder = builder;
    readonly System.Func<DragTargetDetails<T>, bool> _will = onWillAcceptWithDetails;
    readonly System.Action<DragTargetDetails<T>> _accept = onAcceptWithDetails;
    public override State CreateState() => new S();
    sealed class S : State<DragTarget<T>>, IDropPlace
    {
        readonly DartList<T> _over = new();
        public bool Offer(object data) => data is T t && (Widget._will?.Invoke(new(t, Offset.Zero)) ?? true);
        public bool Drop(object data, Offset at) { Widget._accept?.Invoke(new((T)data, at)); return true; }
        public void Over(object data) => SetState(() => { _over.Clear(); _over.Add((T)data); });
        public void Out() => SetState(() => _over.Clear());
        public override Widget Build(BuildContext context) => new DropBox(this, Widget._builder(context, _over, new DartList<object>()));
    }
}
sealed class DropBox(IDropPlace place, Widget child) : SingleChildWidget(child)
{
    public override RenderBox CreateRender(BuildContext context) => new R { Place_ = place };
    public sealed class R : RenderBox { public IDropPlace Place_; protected override bool HitSelf(Offset p) => true; }
}

public class Draggable<T>(
    Widget child, Widget feedback, T data = default, Widget childWhenDragging = null,
    System.Action<DraggableDetails> onDragEnd = null, Key key = null) : StatefulWidget(key)
{
    readonly Widget _child = child, _feedback = feedback, _left = childWhenDragging;
    readonly T _data = data;
    readonly System.Action<DraggableDetails> _end = onDragEnd;
    public override State CreateState() => new S();
    sealed class S : State<Draggable<T>>
    {
        Offset _press, _inside;
        OverlayEntry _ghost;
        IDropPlace _over;
        bool _dragging;
        void Down(PointerDownEvent e)
        {
            if (e.Buttons != EventsLib.KPrimaryMouseButton) return;
            (_press, _inside) = (e.Position, e.LocalPosition);
            Mouse.Drag = Move;
        }
        void Move(PointerEvent e)
        {
            if (!_dragging)
            {
                if (e is PointerUpEvent || (e.Position - _press).Distance < 4) return;
                _dragging = true;
                Mouse.TapOwner = this;
                if (Mounted) SetState(() => { });
                var feedback = Widget._feedback;
                _ghost = new OverlayEntry(_ => new Positioned(new IgnorePointer(child: feedback), left: At.Dx, top: At.Dy));
                At = e.Position - _inside;
                Overlay.Main?.Insert(_ghost);
            }
            At = e.Position - _inside;
            _ghost.MarkNeedsBuild();
            IDropPlace now = null;
            var hits = new List<(RenderBox Box, Offset At)>();
            Ui.Root.Render.HitTest(e.Position, hits);
            foreach (var (b, _) in hits) if (b is DropBox.R d && d.Place_.Offer(Widget._data)) { now = d.Place_; break; }
            if (now != _over) { _over?.Out(); _over = now; now?.Over(Widget._data); }
            if (e is not PointerUpEvent) return;
            _ghost.Remove();
            _dragging = false;
            var ok = _over != null && _over.Drop(Widget._data, At);
            _over?.Out();
            _over = null;
            var end = Widget._end;
            if (Mounted) SetState(() => { });
            end?.Invoke(new DraggableDetails(ok));
        }
        Offset At = Offset.Zero;
        public override Widget Build(BuildContext context) =>
            new Listener(onPointerDown: Down, child: _dragging && Widget._left != null ? Widget._left : Widget._child);
    }
}

/// <summary>Los giros de cámara con el ratón, para mirar el planeta sin jugador (no se usa jugando).</summary>
public class CameraControls(Motor.OrbitCameraController controller, Widget child, bool enabled = true, Key key = null) : StatelessWidget(key)
{
    public override Widget Build(BuildContext context) => child;
}
