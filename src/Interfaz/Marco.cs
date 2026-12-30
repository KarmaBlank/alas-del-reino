namespace Worldloom.Interfaz;

// El armado de la pantalla. Cada pieza (`Widget`) solo dice cómo debería
// verse; el marco guarda una rama por pieza (`Element`), compara la nueva
// descripción con la vieja y toca solo lo que cambió.

public abstract class Key
{
    public override string ToString() => GetType().Name;
}

public class ValueKey<T>(T value) : Key
{
    public readonly T Value = value;
    public override bool Equals(object o) => o is ValueKey<T> k && EqualityComparer<T>.Default.Equals(Value, k.Value);
    public static bool operator ==(ValueKey<T> a, ValueKey<T> b) => object.Equals(a, b);
    public static bool operator !=(ValueKey<T> a, ValueKey<T> b) => !object.Equals(a, b);
    public override int GetHashCode() => Value?.GetHashCode() ?? 0;
}

public abstract class GlobalKey : Key
{
    internal Element Held;
    public BuildContext CurrentContext => Held;
}
public class GlobalKey<T>(string debugLabel = null) : GlobalKey where T : class
{
    public T CurrentState => (Held as StatefulElement)?.State as T;
}

public abstract class Widget(Key key = null)
{
    public readonly Key Key = key;
    internal abstract Element CreateElement();
}

public abstract class StatelessWidget(Key key = null) : Widget(key)
{
    public abstract Widget Build(BuildContext context);
    internal override Element CreateElement() => new StatelessElement(this);
}

public abstract class StatefulWidget(Key key = null) : Widget(key)
{
    public abstract State CreateState();
    internal override Element CreateElement() => new StatefulElement(this);
}

/// <summary>Lo que una pieza recuerda entre un dibujo y otro.</summary>
public abstract class State
{
    internal StatefulElement Owner;
    public BuildContext Context => Owner;
    public bool Mounted => Owner is { Alive: true };
    public virtual void InitState() { }
    public virtual void DidChangeDependencies() { }
    public virtual void Dispose() { }
    public virtual void Deactivate() { }
    internal virtual void Updated(StatefulWidget old) { }
    public abstract Widget Build(BuildContext context);
    public void SetState(System.Action fn)
    {
        fn();
        Owner?.MarkNeedsBuild();
    }
}

public abstract class State<T> : State where T : StatefulWidget
{
    public T Widget => (T)Owner.Widget;
    public virtual void DidUpdateWidget(T oldWidget) { }
    internal override void Updated(StatefulWidget old) => DidUpdateWidget((T)old);
}

/// <summary>Un dato que ven todas las piezas de abajo.</summary>
public abstract class InheritedWidget(Widget child, Key key = null) : Widget(key)
{
    public readonly Widget Child = child;
    public virtual bool UpdateShouldNotify(InheritedWidget old) => true;
    internal override Element CreateElement() => new InheritedElement(this);
}

public abstract class BuildContext
{
    public abstract Widget Widget { get; }
    public abstract bool Mounted { get; }
    public abstract RenderBox FindRenderObject();
    public Size Size => FindRenderObject()?.Size;
    public abstract T FindAncestorWidgetOfExactType<T>() where T : Widget;
    public abstract T FindAncestorState<T>() where T : State;
    public abstract T DependOn<T>() where T : InheritedWidget;
}

// ── Las ramas ──────────────────────────────────────────────────────────

public abstract class Element(Widget widget) : BuildContext
{
    protected Widget _widget = widget;
    public override Widget Widget => _widget;
    internal Element Parent;
    internal int Depth;
    internal bool Alive, Dirty = true;
    public override bool Mounted => Alive;
    HashSet<InheritedElement> _reads;

    internal static bool CanUpdate(Widget a, Widget b) => a.GetType() == b.GetType() && Equals(a.Key, b.Key);

    internal virtual void Mount(Element parent)
    {
        Parent = parent;
        Depth = parent == null ? 0 : parent.Depth + 1;
        Alive = true;
        if (_widget.Key is GlobalKey g) g.Held = this;
    }

    internal virtual void Unmount()
    {
        Alive = false;
        if (_reads != null) foreach (var r in _reads) r.Readers.Remove(this);
        if (_widget.Key is GlobalKey g && g.Held == this) g.Held = null;
        EachChild(c => c.Unmount());
    }

    internal virtual void Update(Widget next)
    {
        _widget = next;
        if (next.Key is GlobalKey g) g.Held = this;
    }

    internal abstract void EachChild(System.Action<Element> f);
    internal abstract void Rebuild();

    public void MarkNeedsBuild()
    {
        if (!Alive || Dirty) return;
        Dirty = true;
        Ui.Dirty(this);
    }

    /// <summary>
    /// Pone [next] donde estaba [old]: si es la misma clase de pieza se
    /// actualiza; si no, se cambia entera.
    /// </summary>
    internal Element UpdateChild(Element old, Widget next)
    {
        if (next == null) { old?.Unmount(); return null; }
        if (old != null)
        {
            if (ReferenceEquals(old._widget, next)) return old;
            if (CanUpdate(old._widget, next)) { old.Update(next); return old; }
            old.Unmount();
        }
        var e = next.CreateElement();
        e.Mount(this);
        return e;
    }

    internal abstract RenderBox Render { get; }
    public override RenderBox FindRenderObject() => Render;

    /// <summary>Cambió la caja de abajo: avisa hasta la primera caja de arriba.</summary>
    internal virtual void ChildRenderChanged() => Parent?.ChildRenderChanged();

    public override T FindAncestorWidgetOfExactType<T>()
    {
        for (var e = Parent; e != null; e = e.Parent) if (e._widget.GetType() == typeof(T)) return (T)e._widget;
        return null;
    }
    public override T FindAncestorState<T>()
    {
        for (var e = Parent; e != null; e = e.Parent) if (e is StatefulElement { State: T s }) return s;
        return null;
    }
    public override T DependOn<T>()
    {
        for (var e = Parent; e != null; e = e.Parent)
            if (e is InheritedElement i && i.Widget is T t)
            {
                i.Readers.Add(this);
                (_reads ??= []).Add(i);
                return t;
            }
        return null;
    }
}

abstract class ComponentElement(Widget w) : Element(w)
{
    Element _child;
    internal override RenderBox Render => _child?.Render;
    protected abstract Widget Build();
    internal override void Mount(Element parent) { base.Mount(parent); Rebuild(); }
    internal override void EachChild(System.Action<Element> f) { if (_child != null) f(_child); }
    internal override void Rebuild()
    {
        Dirty = false;
        var was = _child?.Render;
        _child = UpdateChild(_child, Build());
        if (was != null && was != _child?.Render) ChildRenderChanged();
    }
}

sealed class StatelessElement(StatelessWidget w) : ComponentElement(w)
{
    protected override Widget Build() => ((StatelessWidget)_widget).Build(this);
    internal override void Update(Widget next) { base.Update(next); Rebuild(); }
}

sealed class StatefulElement(StatefulWidget w) : ComponentElement(w)
{
    public State State;
    protected override Widget Build() => State.Build(this);
    internal override void Mount(Element parent)
    {
        State = ((StatefulWidget)_widget).CreateState();
        State.Owner = this;
        Alive = true;
        Parent = parent;
        State.InitState();
        State.DidChangeDependencies();
        base.Mount(parent);
    }
    internal override void Update(Widget next)
    {
        var old = (StatefulWidget)_widget;
        base.Update(next);
        State.Updated(old);
        Rebuild();
    }
    internal override void Unmount()
    {
        base.Unmount();
        State.Deactivate();
        Alive = true; // `Dispose` todavía puede mirar su pieza.
        State.Dispose();
        Alive = false;
    }
}

sealed class InheritedElement(InheritedWidget w) : ComponentElement(w)
{
    public readonly HashSet<Element> Readers = [];
    protected override Widget Build() => ((InheritedWidget)_widget).Child;
    internal override void Update(Widget next)
    {
        var old = (InheritedWidget)_widget;
        base.Update(next);
        if (((InheritedWidget)next).UpdateShouldNotify(old))
            foreach (var r in new List<Element>(Readers)) r.MarkNeedsBuild();
        Rebuild();
    }
}

/// <summary>Una pieza que ocupa lugar: tiene su caja.</summary>
public abstract class RenderWidget(Key key = null) : Widget(key)
{
    public abstract RenderBox CreateRender(BuildContext context);
    public virtual void UpdateRender(BuildContext context, RenderBox box) { }
    public virtual IEnumerable<Widget> Kids => [];
    internal override Element CreateElement() => new RenderElement(this);
}

public abstract class SingleChildWidget(Widget child, Key key = null) : RenderWidget(key)
{
    public readonly Widget Child = child;
    public override IEnumerable<Widget> Kids => Child == null ? [] : [Child];
}

/// <summary>Dice algo de su hijo al que lo acomoda (`Expanded`, `Positioned`).</summary>
public abstract class ParentDataWidget(Widget child, Key key = null) : Widget(key)
{
    public readonly Widget Child = child;
    internal override Element CreateElement() => new ParentDataElement(this);
}
sealed class ParentDataElement(ParentDataWidget w) : ComponentElement(w)
{
    protected override Widget Build() => ((ParentDataWidget)_widget).Child;
    internal override void Update(Widget next) { base.Update(next); Rebuild(); ChildRenderChanged(); }
}

class RenderElement(RenderWidget w) : Element(w)
{
    protected RenderBox _box;
    protected List<Element> _kids = [];
    internal override RenderBox Render => _box;
    internal override void EachChild(System.Action<Element> f) { foreach (var k in _kids) f(k); }

    internal override void Mount(Element parent)
    {
        base.Mount(parent);
        _box = ((RenderWidget)_widget).CreateRender(this);
        _box.Element = this;
        Rebuild();
    }

    internal override void Unmount() { base.Unmount(); _box.Detach(); }

    internal override void Update(Widget next)
    {
        base.Update(next);
        ((RenderWidget)next).UpdateRender(this, _box);
        Rebuild();
    }

    internal override void Rebuild()
    {
        Dirty = false;
        UpdateKids(((RenderWidget)_widget).Kids);
    }

    bool _changed;
    protected void UpdateKids(IEnumerable<Widget> next)
    {
        _changed = false;
        var old = _kids;
        var now = new List<Element>();
        Dictionary<Key, Element> keyed = null;
        foreach (var o in old) if (o.Widget.Key is { } k) (keyed ??= [])[k] = o;
        var used = new HashSet<Element>();
        var i = 0;
        foreach (var w in next)
        {
            Element match = null;
            if (w.Key != null) keyed?.TryGetValue(w.Key, out match);
            else
            {
                while (i < old.Count && (used.Contains(old[i]) || old[i].Widget.Key != null)) i++;
                if (i < old.Count) match = old[i++];
            }
            if (match != null && !Element.CanUpdate(match.Widget, w)) match = null;
            if (match != null) used.Add(match);
            now.Add(UpdateChild(match, w));
        }
        foreach (var o in old) if (!used.Contains(o)) o.Unmount();
        _kids = now;
        Attach();
    }

    internal override void ChildRenderChanged() => Attach();

    void Attach()
    {
        var kids = new List<RenderBox>();
        foreach (var k in _kids)
        {
            var b = k.Render;
            if (b == null) continue;
            var data = default(ParentDataWidget);
            for (var e = k; e is ComponentElement; )
            {
                if (e.Widget is ParentDataWidget p) { data = p; break; }
                Element c = null;
                e.EachChild(x => c = x);
                e = c;
            }
            if (!ReferenceEquals(b.Place, data)) { b.Place = data; _changed = true; }
            kids.Add(b);
        }
        if (_changed || !Same(kids, _box.Kids)) _box.SetKids(kids);
        _changed = false;
    }

    static bool Same(List<RenderBox> a, List<RenderBox> b)
    {
        if (a.Count != b.Count) return false;
        for (var i = 0; i < a.Count; i++) if (a[i] != b[i]) return false;
        return true;
    }
}

// ── Cajas ──────────────────────────────────────────────────────────────

/// <summary>
/// Una caja en la pantalla: se mide con lo que le dejan, se pinta en su
/// lugar y dice si el ratón le pega.
/// </summary>
public class RenderBox
{
    internal Element Element;
    public RenderBox Parent;
    public List<RenderBox> Kids = [];
    /// <summary>Lo que pidió su `Expanded` o `Positioned`.</summary>
    public ParentDataWidget Place;
    /// <summary>Dónde quedó dentro de su padre.</summary>
    public Offset At = Offset.Zero;
    public Size Size = Size.Zero;
    public RenderBox Kid => Kids.Count > 0 ? Kids[0] : null;

    BoxConstraints _given;
    public BoxConstraints Given => _given;
    bool _layout = true;
    internal bool Attached = true;
    internal void Detach() => Attached = false;

    internal void SetKids(List<RenderBox> kids)
    {
        foreach (var k in Kids) if (k.Parent == this) k.Parent = null;
        Kids = kids;
        foreach (var k in kids) k.Parent = this;
        MarkNeedsLayout();
        MarkNeedsPaint();
    }

    public void MarkNeedsLayout()
    {
        for (var b = this; b != null; b = b.Parent)
        {
            if (b._layout && b != this) return;
            b._layout = true;
            // Su tamaño no depende de lo de adentro: el cambio no sale de aquí.
            if (b._given is { IsTight: true } && b.Parent != null) { Ui.NeedsLayout(b); return; }
            if (b.Parent == null) Ui.NeedsLayout(b);
        }
    }

    internal void Relayout()
    {
        if (!_layout || _given == null || !Attached) return;
        _layout = false;
        PerformLayout();
        MarkNeedsPaint();
    }

    public void Layout(BoxConstraints c)
    {
        if (!_layout && c.Equals(_given)) return;
        _given = c;
        _layout = false;
        var was = Size;
        var spots = Spots();
        PerformLayout();
        if (was.Equals(Size) && spots == Spots()) return;
        MarkNeedsPaint();
        // Con dibujo propio, quien la contiene igual puede haber corrido lo demás.
        if (Apart) Parent?.MarkAround();
    }

    /// <summary>Un número que cambia si algún hijo cambia de lugar.</summary>
    double Spots()
    {
        var n = 0.0;
        for (var i = 0; i < Kids.Count; i++) n += Kids[i].At.Dx * (i * 3 + 1) + Kids[i].At.Dy * (i * 5 + 2.5);
        return n;
    }

    protected virtual void PerformLayout()
    {
        if (Kid == null) { Size = Given.Smallest; return; }
        foreach (var k in Kids) { k.Layout(Given); k.At = Offset.Zero; }
        Size = Given.Constrain(Kid.Size);
    }

    /// <summary>Lo que le basta de ancho o de alto (para `IntrinsicHeight` y botones).</summary>
    public virtual double WantsWidth(double height)
    {
        var w = 0.0;
        foreach (var k in Kids) w = System.Math.Max(w, k.WantsWidth(height));
        return w;
    }
    public virtual double WantsHeight(double width)
    {
        var h = 0.0;
        foreach (var k in Kids) h = System.Math.Max(h, k.WantsHeight(width));
        return h;
    }
    public virtual double? Baseline
    {
        get
        {
            foreach (var k in Kids) if (k.Baseline is { } b) return b + k.At.Dy;
            return null;
        }
    }

    // ── Pintar ──

    /// <summary>Si guarda su propio dibujo (`RepaintBoundary`).</summary>
    public virtual bool OwnLayer => false;
    internal Layer Layer;
    bool _paint = true;
    // Lo que cambia cuadro tras cuadro (una barra, un contador, un aro) pasa a
    // tener su propio dibujo: si no, arrastra a rehacer la pantalla entera.
    const int Restless = 5;
    bool _alone;
    int _streak;
    long _changedAt;
    bool Apart => _alone || OwnLayer;

    public void MarkNeedsPaint()
    {
        if (!Apart && Parent != null && _changedAt != Ui.Count)
        {
            _streak = Ui.Count - _changedAt <= 3 ? _streak + 1 : 1;
            _changedAt = Ui.Count;
            if (_streak > Restless)
            {
                // Quien la contiene se pinta una vez más, para hacerle lugar.
                Parent.MarkAround();
                _alone = _paint = true;
                return;
            }
        }
        MarkAround();
    }

    void MarkAround()
    {
        for (var b = this; b != null; b = b.Parent)
        {
            if (b.Apart || b.Parent == null)
            {
                if (!b._paint) { b._paint = true; Ui.NeedsPaint(b); }
                else Ui.NeedsPaint(b);
                return;
            }
        }
    }

    internal void Repaint()
    {
        if (!_paint) return;
        _paint = false;
        Layer ??= new Layer();
        var c = new Canvas([]);
        Paint(c);
        Layer.Traces = c.Traces;
        Layer.Version++;
    }

    /// <summary>Pinta con el origen en su propia esquina.</summary>
    public virtual void Paint(Canvas c) => PaintKids(c);

    protected void PaintKids(Canvas c) { foreach (var k in Kids) PaintKid(c, k); }

    protected static void PaintKid(Canvas c, RenderBox k)
    {
        var move = k.At.Dx != 0 || k.At.Dy != 0;
        if (move) { c.Save(); c.Translate(k.At.Dx, k.At.Dy); }
        if (k.Apart)
        {
            k.Repaint();
            c.Part(k.Layer);
        }
        else k.Paint(c);
        if (move) c.Restore();
    }

    // ── Ratón ──

    /// <summary>Lo que hay bajo [p], de adentro hacia afuera.</summary>
    public virtual bool HitTest(Offset p, List<(RenderBox Box, Offset At)> hits)
    {
        if (!Contains(p)) return false;
        var kid = HitKids(p, hits);
        if (!kid && !HitSelf(p)) return false;
        hits.Add((this, p));
        return true;
    }
    protected bool Contains(Offset p) => p.Dx >= 0 && p.Dy >= 0 && p.Dx < Size.Width && p.Dy < Size.Height;
    protected bool HitKids(Offset p, List<(RenderBox, Offset)> hits)
    {
        for (var i = Kids.Count - 1; i >= 0; i--) if (Kids[i].HitTest(ToKid(Kids[i], p), hits)) return true;
        return false;
    }
    /// <summary>Un punto mío, visto desde un hijo.</summary>
    protected virtual Offset ToKid(RenderBox k, Offset p) => p - k.At;
    protected virtual Offset FromKid(RenderBox k, Offset p) => p + k.At;
    protected virtual bool HitSelf(Offset p) => false;
    public virtual void Pointer(PointerEvent e) { }

    public Offset LocalToGlobal(Offset p)
    {
        for (var b = this; b.Parent != null; b = b.Parent) p = b.Parent.FromKid(b, p);
        return p;
    }
    public Offset GlobalToLocal(Offset p)
    {
        if (Parent == null) return p;
        return Parent.ToKid(this, Parent.GlobalToLocal(p));
    }
}

// ── El cuadro ──────────────────────────────────────────────────────────

/// <summary>
/// La pantalla entera. En cada cuadro (`Frame`): rehace las piezas marcadas,
/// mide lo que cambió y vuelve a pintar solo esas partes.
/// </summary>
public static class Ui
{
    static readonly List<Element> _dirty = [];
    static readonly List<RenderBox> _layout = [], _paint = [];
    static Element _root;
    static Size _size = new(1920, 1080);
    static double _ratio = 1;
    /// <summary>Cuántos cuadros van.</summary>
    internal static long Count { get; private set; }

    public static Element Root => _root;
    public static Size Screen => _size;
    public static double PixelRatio => _ratio;
    /// <summary>El dibujo de la pantalla entera.</summary>
    public static Layer Picture => _root?.Render?.Layer;
    public static readonly ValueNotifier<Size> Resized = new(null);

    internal static void Dirty(Element e) { lock (_dirty) _dirty.Add(e); }
    internal static void NeedsLayout(RenderBox b) => _layout.Add(b);
    internal static void NeedsPaint(RenderBox b) => _paint.Add(b);

    public static void Run(Widget app)
    {
        _root = new ScreenData(app).CreateElement();
        _root.Mount(null);
    }

    public static void Resize(double width, double height, double ratio)
    {
        var s = new Size(width, height);
        if (s.Equals(_size) && ratio == _ratio) return;
        (_size, _ratio) = (s, ratio);
        Resized.Value = s;
        _root?.Render?.MarkNeedsLayout();
    }

    /// <summary>Un cuadro: animaciones, piezas, medidas, dibujo y avisos.</summary>
    public static void Frame(DartDuration now)
    {
        Count++;
        Ticker.TickAll(now);
        Build();
        if (_root?.Render is not { } top) return;
        top.Layout(BoxConstraints.Tight(_size));
        // Al medir se pueden armar piezas (`LayoutBuilder`) y al revés.
        for (var guard = 0; guard < 8 && (_layout.Count > 0 || _dirty.Count > 0); guard++)
        {
            var l = _layout.ToArray();
            _layout.Clear();
            foreach (var b in l) b.Relayout();
            Build();
        }
        // Las partes que cambiaron se pintan aparte: la que las contiene no
        // se toca.
        var p = _paint.ToArray();
        _paint.Clear();
        foreach (var b in p) if (b.Attached && (b.Parent != null || b == top)) b.Repaint();
        top.Repaint();
        SchedulerBinding.Instance.AfterFrame(now);
    }

    internal static void Build()
    {
        for (var guard = 0; _dirty.Count > 0 && guard < 100; guard++)
        {
            Element[] now;
            lock (_dirty) { now = [.. _dirty]; _dirty.Clear(); }
            System.Array.Sort(now, (a, b) => a.Depth - b.Depth);
            foreach (var e in now) if (e.Alive && e.Dirty) e.Rebuild();
        }
    }
}

/// <summary>Avisa a las piezas cuando la ventana cambia de tamaño.</summary>
sealed class ScreenData(Widget child) : StatefulWidget
{
    public readonly Widget Child = child;
    public override State CreateState() => new S();
    sealed class S : State<ScreenData>
    {
        public override void InitState() => Ui.Resized.AddListener(() => SetState(() => { }));
        public override Widget Build(BuildContext context) => new MediaQuery(Ui.Screen, Ui.PixelRatio, Widget.Child);
    }
}

public class MediaQuery(Size size, double ratio, Widget child) : InheritedWidget(child)
{
    readonly Size _size = size;
    readonly double _ratio = ratio;
    public override bool UpdateShouldNotify(InheritedWidget old) => !((MediaQuery)old)._size.Equals(_size) || ((MediaQuery)old)._ratio != _ratio;
    public static Size SizeOf(BuildContext context) => context.DependOn<MediaQuery>()?._size ?? Ui.Screen;
    public static double? MaybeDevicePixelRatioOf(BuildContext context) => context.DependOn<MediaQuery>()?._ratio;
}

public static class BindingLib { public static void RunApp(Widget app) => Ui.Run(app); }

public class WidgetsBinding : SchedulerBinding
{
    public static new readonly WidgetsBinding Instance = new();
    public PlatformDispatcher PlatformDispatcher => PlatformDispatcher.Instance;
}
public static class WidgetsFlutterBinding { public static WidgetsBinding EnsureInitialized() => WidgetsBinding.Instance; }

public class SchedulerBinding
{
    public static SchedulerBinding Instance => WidgetsBinding.Instance;
    List<System.Action<DartDuration>> _after = [];
    readonly List<System.Action<DartList<FrameTiming>>> _timings = [];
    TaskCompletionSource _end;
    public bool HasScheduledFrame => true;
    public void ScheduleFrame() { }
    public void AddPostFrameCallback(System.Action<DartDuration> callback, string debugLabel = null) => _after.Add(callback);
    public void AddTimingsCallback(System.Action<DartList<FrameTiming>> callback) => _timings.Add(callback);
    public void RemoveTimingsCallback(System.Action<DartList<FrameTiming>> callback) => _timings.Remove(callback);
    public Task EndOfFrame => (_end ??= new(TaskCreationOptions.RunContinuationsAsynchronously)).Task;

    internal void AfterFrame(DartDuration now)
    {
        var a = _after;
        _after = [];
        foreach (var f in a) f(now);
        var e = _end;
        _end = null;
        e?.SetResult();
    }

    /// <summary>Cuánto tardó el último cuadro (lo da el dibujante).</summary>
    public void Report(FrameTiming t)
    {
        if (_timings.Count == 0) return;
        var l = new DartList<FrameTiming> { t };
        foreach (var f in _timings.ToArray()) f(l);
    }
}

public sealed class FramePhase(string n, long i) : DartEnum(n, i)
{
    public static readonly FramePhase VsyncStart = new("vsyncStart", 0), BuildStart = new("buildStart", 1),
        BuildFinish = new("buildFinish", 2), RasterStart = new("rasterStart", 3), RasterFinish = new("rasterFinish", 4);
}

/// <summary>Los cinco momentos de un cuadro, en microsegundos.</summary>
public class FrameTiming(long vsyncStart, long buildStart, long buildFinish, long rasterStart, long rasterFinish)
{
    readonly long[] _at = [vsyncStart, buildStart, buildFinish, rasterStart, rasterFinish];
    public DartDuration BuildDuration => new(microseconds: _at[2] - _at[1]);
    public DartDuration RasterDuration => new(microseconds: _at[4] - _at[3]);
    public DartDuration TotalSpan => new(microseconds: _at[4] - _at[0]);
    public DartDuration VsyncOverhead => new(microseconds: _at[1] - _at[0]);
    public long TimestampInMicroseconds(FramePhase phase) => _at[phase.Index];
}
