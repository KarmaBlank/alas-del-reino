namespace Worldloom.Interfaz;

// Lo que se mueve en la interfaz: relojes, curvas y piezas que pasan solas
// de un aspecto a otro.

public class Ticker(System.Action<DartDuration> onTick)
{
    static readonly List<Ticker> _all = [];
    DartDuration _from;
    public bool IsActive { get; private set; }
    public Task Start() { if (!IsActive) { IsActive = true; _from = null; _all.Add(this); } return Task.CompletedTask; }
    public void Stop(bool canceled = false) { IsActive = false; _all.Remove(this); }
    public void Dispose() => Stop();
    internal static void TickAll(DartDuration now)
    {
        if (_all.Count == 0) return;
        foreach (var t in _all.ToArray())
        {
            if (!t.IsActive) continue;
            t._from ??= now;
            onTickOf(t)(now - t._from);
        }
    }
    static System.Action<DartDuration> onTickOf(Ticker t) => t._onTick;
    readonly System.Action<DartDuration> _onTick = onTick;
}

public interface TickerProvider { Ticker CreateTicker(System.Action<DartDuration> onTick); }

/// <summary>Un estado que tiene relojes; se paran solos al irse.</summary>
public abstract class TickerState<T> : State<T>, TickerProvider where T : StatefulWidget
{
    readonly List<Ticker> _tickers = [];
    public virtual Ticker CreateTicker(System.Action<DartDuration> onTick)
    {
        var t = new Ticker(onTick);
        _tickers.Add(t);
        return t;
    }
    public override void Dispose() { foreach (var t in _tickers) t.Dispose(); base.Dispose(); }
}

public abstract class Curve { public abstract double At(double t); public double Transform(double t) => t <= 0 ? 0 : t >= 1 ? 1 : At(t); }
sealed class Straight : Curve { public override double At(double t) => t; }
public class Cubic(double a, double b, double c, double d) : Curve
{
    static double E(double a, double b, double m) => 3 * a * (1 - m) * (1 - m) * m + 3 * b * (1 - m) * m * m + m * m * m;
    public override double At(double t)
    {
        double lo = 0, hi = 1;
        for (var i = 0; ; i++)
        {
            var m = (lo + hi) / 2;
            var x = E(a, c, m);
            if (System.Math.Abs(t - x) < 0.001 || i > 40) return E(b, d, m);
            if (x < t) lo = m; else hi = m;
        }
    }
}
public static class Curves
{
    public static readonly Curve Linear = new Straight();
    public static readonly Cubic Ease = new(0.25, 0.1, 0.25, 1), EaseIn = new(0.42, 0, 1, 1), EaseInCubic = new(0.55, 0.055, 0.675, 0.19),
        EaseOut = new(0, 0, 0.58, 1), EaseOutCubic = new(0.215, 0.61, 0.355, 1), EaseInOut = new(0.42, 0, 0.58, 1);
}
public class Interval(double begin, double end, Curve curve = null) : Curve
{ public override double At(double t) => (curve ?? Curves.Linear).Transform(System.Math.Clamp((t - begin) / (end - begin), 0, 1)); }

public sealed class AnimationStatus(string n, long i) : DartEnum(n, i)
{
    public static readonly AnimationStatus Dismissed = new("dismissed", 0), Forward = new("forward", 1),
        Reverse = new("reverse", 2), Completed = new("completed", 3);
}

public abstract class Animation<T> : ChangeNotifier, ValueListenable<T>
{
    public virtual T Value { get => default; set => throw new DartUnsupportedError("solo lectura"); }
    public virtual AnimationStatus Status => AnimationStatus.Completed;
}
public class AlwaysStoppedAnimation<T>(T value) : Animation<T> { public override T Value => value; }

public class AnimationController : Animation<double>
{
    readonly Ticker _ticker;
    double _value, _from, _to = 1;
    DartDuration _span;
    bool _loop, _swing;
    AnimationStatus _status = AnimationStatus.Dismissed;
    public DartDuration Duration;
    public AnimationController(TickerProvider vsync, double? value = null, DartDuration duration = null)
    {
        _value = value ?? 0;
        if (_value >= 1) _status = AnimationStatus.Completed;
        Duration = duration;
        _ticker = vsync.CreateTicker(Tick);
    }
    double IValue { get => _value; set { _value = value; NotifyListeners(); } }
    public override double Value { get => _value; set { Stop(); IValue = value; } }
    public override AnimationStatus Status => _status;
    public bool IsAnimating => _ticker.IsActive;

    void Tick(DartDuration t)
    {
        var k = _span.InMicroseconds <= 0 ? 1 : t.InMicroseconds / (double)_span.InMicroseconds;
        if (_loop) { IValue = _swing && (long)k % 2 == 1 ? 1 - k % 1 : k % 1; return; }
        if (k < 1) { IValue = _from + (_to - _from) * k; return; }
        _ticker.Stop();
        _status = _to > 0 ? AnimationStatus.Completed : AnimationStatus.Dismissed;
        IValue = _to;
    }
    Task Go(double to, AnimationStatus s)
    {
        _ticker.Stop();
        (_from, _to, _loop, _status) = (_value, to, false, s);
        _span = new DartDuration(microseconds: (long)(Duration.InMicroseconds * System.Math.Abs(to - _value)));
        return _ticker.Start();
    }
    public Task Forward(double? from = null) { if (from != null) _value = from.Value; return Go(1, AnimationStatus.Forward); }
    public Task Reverse(double? from = null) { if (from != null) _value = from.Value; return Go(0, AnimationStatus.Reverse); }
    /// <summary>Sin parar; con [reverse], va y vuelve.</summary>
    public Task Repeat(DartDuration period = null, bool reverse = false)
    {
        _swing = reverse;
        _ticker.Stop();
        (_loop, _span, _status) = (true, period ?? Duration, AnimationStatus.Forward);
        return _ticker.Start();
    }
    public void Stop(bool canceled = true) => _ticker.Stop();
    public override void Dispose() { _ticker.Dispose(); base.Dispose(); }
}

public class Tween<T>(T begin = default, T end = default)
{
    public T Begin = begin, End = end;
    public virtual T Lerp(double t) => (T)Mix(Begin, End, t);
    static object Mix(object a, object b, double t) => (a, b) switch
    {
        (double x, double y) => x + (y - x) * t,
        (Offset x, Offset y) => x + (y - x) * t,
        (Color x, Color y) => Color.Lerp(x, y, t),
        _ => t < 1 ? a : b,
    };
}

// ── Piezas que siguen a algo ───────────────────────────────────────────

/// <summary>Se rehace cuando [Listens] avisa.</summary>
public abstract class ListenWidget(Listenable listens, Key key) : StatefulWidget(key)
{
    internal readonly Listenable Listens = listens;
    protected internal abstract Widget Build(BuildContext context);
    public override State CreateState() => new S();
    sealed class S : State<ListenWidget>
    {
        void Again() { if (Mounted) Owner.MarkNeedsBuild(); }
        public override void InitState() => Widget.Listens.AddListener(Again);
        public override void DidUpdateWidget(ListenWidget old)
        {
            if (ReferenceEquals(old.Listens, Widget.Listens)) return;
            old.Listens.RemoveListener(Again);
            Widget.Listens.AddListener(Again);
        }
        public override void Dispose() => Widget.Listens.RemoveListener(Again);
        public override Widget Build(BuildContext context) => Widget.Build(context);
    }
}
public class ListenableBuilder(Listenable listenable, System.Func<BuildContext, Widget, Widget> builder, Widget child = null, Key key = null) : ListenWidget(listenable, key)
{ protected internal override Widget Build(BuildContext context) => builder(context, child); }
public class AnimatedBuilder(Listenable animation, System.Func<BuildContext, Widget, Widget> builder, Widget child = null, Key key = null) : ListenWidget(animation, key)
{ protected internal override Widget Build(BuildContext context) => builder(context, child); }
public class ValueListenableBuilder<T>(ValueListenable<T> valueListenable, System.Func<BuildContext, T, Widget, Widget> builder, Widget child = null, Key key = null) : ListenWidget(valueListenable, key)
{ protected internal override Widget Build(BuildContext context) => builder(context, valueListenable.Value, child); }
public class FadeTransition(Animation<double> opacity, Widget child = null, Key key = null) : ListenWidget(opacity, key)
{ protected internal override Widget Build(BuildContext context) => new Opacity(opacity.Value, child); }

/// <summary>
/// Pasa sola de lo que mostraba a lo nuevo. [Read] junta lo que cambia;
/// [Show] lo dibuja a medio camino.
/// </summary>
public abstract class Smooth<T>(DartDuration duration, Curve curve, Key key) : StatefulWidget(key)
{
    internal readonly DartDuration Duration = duration;
    internal readonly Curve Curve = curve ?? Curves.Linear;
    protected internal abstract T Read();
    protected internal abstract T Mix(T a, T b, double t);
    protected internal abstract Widget Show(BuildContext context, T now);
    protected internal virtual T First() => Read();
    public override State CreateState() => new S();
    sealed class S : TickerState<Smooth<T>>
    {
        T _from, _to;
        AnimationController _c;
        T Now => Widget.Mix(_from, _to, Widget.Curve.Transform(_c.Value));
        public override void InitState()
        {
            _from = Widget.First();
            _to = Widget.Read();
            _c = new(this, 1, Widget.Duration);
            _c.AddListener(() => { if (Mounted) Owner.MarkNeedsBuild(); });
            if (!Equals(_from, _to)) _c.Forward(0);
        }
        public override void DidUpdateWidget(Smooth<T> old)
        {
            _c.Duration = Widget.Duration;
            var next = Widget.Read();
            if (Equals(next, _to)) return;
            _from = old.Mix(_from, _to, old.Curve.Transform(_c.Value));
            _to = next;
            _c.Forward(0);
        }
        public override Widget Build(BuildContext context) => Widget.Show(context, Now);
    }
}

public class AnimatedOpacity(double opacity, DartDuration duration, Widget child = null, Curve curve = null, Key key = null) : Smooth<double>(duration, curve, key)
{
    protected internal override double Read() => opacity;
    protected internal override double Mix(double a, double b, double t) => a + (b - a) * t;
    protected internal override Widget Show(BuildContext context, double now) => new Opacity(now, child);
}
public class AnimatedScale(double scale, DartDuration duration, Widget child = null, Curve curve = null, Key key = null) : Smooth<double>(duration, curve, key)
{
    protected internal override double Read() => scale;
    protected internal override double Mix(double a, double b, double t) => a + (b - a) * t;
    protected internal override Widget Show(BuildContext context, double now) => new Transform(default(Transform.CtorScale), now, child: child);
}
public class AnimatedAlign(AlignmentGeometry alignment, DartDuration duration, Widget child = null, Curve curve = null, Key key = null) : Smooth<Offset>(duration, curve, key)
{
    protected internal override Offset Read() => new(alignment.X, alignment.Y);
    protected internal override Offset Mix(Offset a, Offset b, double t) => a + (b - a) * t;
    protected internal override Widget Show(BuildContext context, Offset now) => new Align(new Alignment(now.Dx, now.Dy), child: child);
}
public class AnimatedContainer(
    DartDuration duration, EdgeInsetsGeometry padding = null, Color color = null, Decoration decoration = null,
    double? width = null, double? height = null, EdgeInsetsGeometry margin = null, Widget child = null, Curve curve = null, Key key = null)
    : Smooth<(EdgeInsetsGeometry Pad, EdgeInsetsGeometry Margin, BoxDecoration Look, double? W, double? H)>(duration, curve, key)
{
    protected internal override (EdgeInsetsGeometry Pad, EdgeInsetsGeometry Margin, BoxDecoration Look, double? W, double? H) Read() =>
        (padding, margin, (BoxDecoration)decoration ?? (color is null ? null : new BoxDecoration(color)), width, height);
    protected internal override (EdgeInsetsGeometry Pad, EdgeInsetsGeometry Margin, BoxDecoration Look, double? W, double? H) Mix(
        (EdgeInsetsGeometry Pad, EdgeInsetsGeometry Margin, BoxDecoration Look, double? W, double? H) a,
        (EdgeInsetsGeometry Pad, EdgeInsetsGeometry Margin, BoxDecoration Look, double? W, double? H) b, double t) => t >= 1 ? b :
        (b.Pad == null ? null : EdgeInsetsGeometry.Lerp(a.Pad, b.Pad, t), b.Margin == null ? null : EdgeInsetsGeometry.Lerp(a.Margin, b.Margin, t),
            BoxDecoration.Lerp(a.Look, b.Look, t), a.W + (b.W - a.W) * t ?? b.W, a.H + (b.H - a.H) * t ?? b.H);
    protected internal override Widget Show(BuildContext context, (EdgeInsetsGeometry Pad, EdgeInsetsGeometry Margin, BoxDecoration Look, double? W, double? H) n) =>
        new Container(padding: n.Pad, margin: n.Margin, decoration: n.Look, width: n.W, height: n.H, child: child);
}
public class TweenAnimationBuilder<T>(
    Tween<T> tween, DartDuration duration, System.Func<BuildContext, T, Widget, Widget> builder, Curve curve = null,
    System.Action onEnd = null, Widget child = null, Key key = null) : Smooth<T>(duration, curve, key)
{
    protected internal override T First() => tween.Begin is null ? tween.End : tween.Begin;
    protected internal override T Read() => tween.End;
    protected internal override T Mix(T a, T b, double t) => t >= 1 ? b : new Tween<T>(a, b).Lerp(t);
    protected internal override Widget Show(BuildContext context, T now) => builder(context, now, child);
}

/// <summary>Cambia de tamaño de a poco cuando cambia lo de adentro.</summary>
public class AnimatedSize(DartDuration duration, Widget child = null, AlignmentGeometry alignment = null, Curve curve = null, Key key = null) : StatefulWidget(key)
{
    readonly Widget _child = child;
    readonly DartDuration _span = duration;
    readonly AlignmentGeometry _at = alignment ?? Alignment.Center;
    readonly Curve _curve = curve ?? Curves.Linear;
    public override State CreateState() => new S();
    sealed class S : TickerState<AnimatedSize>
    {
        internal AnimationController C;
        public override void InitState() => C = new(this, 1, Widget._span);
        public override Widget Build(BuildContext context) => new B(this, Widget._child, Widget._at, Widget._curve);
    }
    sealed class B(S s, Widget child, AlignmentGeometry at, Curve curve) : SingleChildWidget(child)
    {
        public override RenderBox CreateRender(BuildContext context) { var r = new R { C = s.C, A = at, V = curve }; s.C.AddListener(r.MarkNeedsLayout); return r; }
    }
    sealed class R : RenderBox
    {
        public AnimationController C;
        public AlignmentGeometry A;
        public Curve V;
        Size _from, _to;
        protected override void PerformLayout()
        {
            Kid?.Layout(Given);
            var want = Kid?.Size ?? Size.Zero;
            if (_to == null) _from = _to = want;
            else if (!want.Equals(_to))
            {
                (_from, _to) = (Size, want);
                C.Forward(0);
            }
            var t = V.Transform(C.Value);
            Size = Given.Constrain(_from.Width + (_to.Width - _from.Width) * t, _from.Height + (_to.Height - _from.Height) * t);
            if (Kid != null) Kid.At = A.Place(Size, want);
        }
        public override void Paint(Canvas c)
        {
            c.Save();
            c.ClipRect(new Rect(0, 0, Size.Width, Size.Height));
            PaintKids(c);
            c.Restore();
        }
    }
}

/// <summary>Cuando cambia el hijo, el viejo se va mientras entra el nuevo.</summary>
public class AnimatedSwitcher(
    DartDuration duration, Widget child = null, DartDuration reverseDuration = null, Curve switchInCurve = null, Curve switchOutCurve = null,
    System.Func<Widget, Animation<double>, Widget> transitionBuilder = null, System.Func<Widget, DartList<Widget>, Widget> layoutBuilder = null,
    Key key = null) : StatefulWidget(key)
{
    readonly Widget _child = child;
    readonly DartDuration _in = duration, _out = reverseDuration ?? duration;
    readonly Curve _cin = switchInCurve ?? Curves.Linear, _cout = switchOutCurve ?? Curves.Linear;
    readonly System.Func<Widget, Animation<double>, Widget> _show = transitionBuilder ?? ((w, a) => new FadeTransition(a, w));
    readonly System.Func<Widget, DartList<Widget>, Widget> _place = layoutBuilder ?? Pile;
    static Widget Pile(Widget now, DartList<Widget> old)
    {
        var l = DartList<Widget>.Of(old);
        if (now != null) l.Add(now); return new Stack(Alignment.Center, children: l);
    }
    public override State CreateState() => new S();

    sealed class Curved(AnimationController c, Curve a, Curve b) : Animation<double>
    {
        public Curved Hook() { c.AddListener(NotifyListeners); return this; }
        public override double Value => (c.Status == AnimationStatus.Reverse ? b : a).Transform(c.Value);
        public override AnimationStatus Status => c.Status;
    }
    sealed class Entry { public Widget Child; public AnimationController C; public Animation<double> A; public long Id; }
    sealed class S : TickerState<AnimatedSwitcher>
    {
        Entry _now;
        readonly List<Entry> _old = [];
        long _ids;
        Entry Make(bool show)
        {
            if (Widget._child == null) return null;
            var c = new AnimationController(this, show ? 1 : 0, Widget._in);
            var e = new Entry { Child = Widget._child, C = c, A = new Curved(c, Widget._cin, Widget._cout).Hook(), Id = _ids++ };
            if (!show) c.Forward();
            return e;
        }
        public override void InitState() => _now = Make(true);
        public override void DidUpdateWidget(AnimatedSwitcher old)
        {
            var next = Widget._child;
            if (next != null && _now != null && Element.CanUpdate(next, _now.Child)) { _now.Child = next; return; }
            if (next == null && _now == null) return;
            if (_now is { } gone)
            {
                _old.Add(gone);
                gone.C.Duration = Widget._out;
                gone.C.Reverse();
                gone.C.AddListener(() =>
                {
                    if (gone.C.Status != AnimationStatus.Dismissed || !_old.Remove(gone)) return;
                    if (Mounted) Owner.MarkNeedsBuild();
                });
            }
            _now = Make(false);
        }
        Widget Show(Entry e) => new KeyedSubtree(Widget._show(e.Child, e.A), new ValueKey<long>(e.Id));
        public override Widget Build(BuildContext context)
        {
            var old = new DartList<Widget>();
            foreach (var e in _old) old.Add(Show(e));
            return Widget._place(_now == null ? null : Show(_now), old);
        }
    }
}
