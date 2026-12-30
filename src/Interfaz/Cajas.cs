namespace Worldloom.Interfaz;

// Las piezas que acomodan y pintan: filas, columnas, márgenes, texto…

public sealed class MainAxisAlignment(string n, long i) : DartEnum(n, i)
{
    public static readonly MainAxisAlignment Start = new("start", 0), End = new("end", 1), Center = new("center", 2),
        SpaceBetween = new("spaceBetween", 3), SpaceAround = new("spaceAround", 4), SpaceEvenly = new("spaceEvenly", 5);
}
public sealed class CrossAxisAlignment(string n, long i) : DartEnum(n, i)
{
    public static readonly CrossAxisAlignment Start = new("start", 0), End = new("end", 1), Center = new("center", 2),
        Stretch = new("stretch", 3), Baseline = new("baseline", 4);
}
public sealed class MainAxisSize(string n, long i) : DartEnum(n, i)
{ public static readonly MainAxisSize Min = new("min", 0), Max = new("max", 1); }
public sealed class StackFit(string n, long i) : DartEnum(n, i)
{ public static readonly StackFit Loose = new("loose", 0), Expand = new("expand", 1); }
public sealed class WrapCrossAlignment(string n, long i) : DartEnum(n, i)
{ public static readonly WrapCrossAlignment Start = new("start", 0), End = new("end", 1), Center = new("center", 2); }

// ── Un hijo ────────────────────────────────────────────────────────────

/// <summary>Una pieza que solo pasa a su hijo (para lo que aquí no hace nada).</summary>
public abstract class JustChild(Widget child, Key key) : StatelessWidget(key)
{
    public readonly Widget Child = child;
    public override Widget Build(BuildContext context) => Child;
}
public class KeyedSubtree(Widget child, Key key = null) : JustChild(child, key);
public class ExcludeSemantics(bool excluding = true, Widget child = null, Key key = null) : JustChild(child, key);
public class Semantics(Widget child = null, bool? button = null, bool? selected = null, string label = null, Key key = null) : JustChild(child, key);
public class Builder(System.Func<BuildContext, Widget> builder, Key key = null) : StatelessWidget(key)
{ public override Widget Build(BuildContext context) => builder(context); }

public class RepaintBoundary(Widget child = null, Key key = null) : SingleChildWidget(child, key)
{ public override RenderBox CreateRender(BuildContext context) => new RenderRepaintBoundary(); }
public class RenderRepaintBoundary : RenderBox
{
    public override bool OwnLayer => true;
    /// <summary>La pantalla tal como está (la da el dibujante).</summary>
    public static System.Func<double, Image> Grab;
    public Image ToImageSync(double pixelRatio = 1) => Grab(pixelRatio);
}

public class Padding(EdgeInsetsGeometry padding, Widget child = null, Key key = null) : SingleChildWidget(child, key)
{
    public override RenderBox CreateRender(BuildContext context) => new R { E = padding };
    public override void UpdateRender(BuildContext context, RenderBox b)
    { var r = (R)b; if (!r.E.Equals(padding)) { r.E = padding; r.MarkNeedsLayout(); } }
    sealed class R : RenderBox
    {
        public EdgeInsetsGeometry E;
        protected override void PerformLayout()
        {
            Kid?.Layout(Given.Deflate(E));
            if (Kid != null) Kid.At = new(E.Left, E.Top);
            Size = Given.Constrain((Kid?.Size.Width ?? 0) + E.Horizontal, (Kid?.Size.Height ?? 0) + E.Vertical);
        }
        public override double WantsWidth(double h) => base.WantsWidth(h - E.Vertical) + E.Horizontal;
        public override double WantsHeight(double w) => base.WantsHeight(w - E.Horizontal) + E.Vertical;
    }
}

public class Align(AlignmentGeometry alignment = null, double? widthFactor = null, double? heightFactor = null, Widget child = null, Key key = null)
    : SingleChildWidget(child, key)
{
    readonly AlignmentGeometry _a = alignment ?? Alignment.Center;
    public override RenderBox CreateRender(BuildContext context) => new RenderAlign { A = _a, W = widthFactor, H = heightFactor };
    public override void UpdateRender(BuildContext context, RenderBox b)
    { var r = (RenderAlign)b; (r.A, r.W, r.H) = (_a, widthFactor, heightFactor); r.MarkNeedsLayout(); }
}
sealed class RenderAlign : RenderBox
{
    public AlignmentGeometry A;
    public double? W, H;
    protected override void PerformLayout()
    {
        Kid?.Layout(Given.Loosen());
        var k = Kid?.Size ?? Size.Zero;
        bool fitW = W != null || double.IsInfinity(Given.MaxWidth), fitH = H != null || double.IsInfinity(Given.MaxHeight);
        Size = Given.Constrain(fitW ? k.Width * (W ?? 1) : double.PositiveInfinity, fitH ? k.Height * (H ?? 1) : double.PositiveInfinity);
        if (Kid != null) Kid.At = A.Place(Size, k);
    }
}
public class Center(Widget child = null, double? widthFactor = null, double? heightFactor = null, Key key = null)
    : Align(Alignment.Center, widthFactor, heightFactor, child, key);

public class ConstrainedBox(BoxConstraints constraints, Widget child = null, Key key = null) : SingleChildWidget(child, key)
{
    public override RenderBox CreateRender(BuildContext context) => new RenderConstrained { C = constraints };
    public override void UpdateRender(BuildContext context, RenderBox b)
    { var r = (RenderConstrained)b; if (!r.C.Equals(constraints)) { r.C = constraints; r.MarkNeedsLayout(); } }
}
sealed class RenderConstrained : RenderBox
{
    public BoxConstraints C;
    protected override void PerformLayout()
    {
        var c = C.Enforce(Given);
        if (Kid == null) { Size = c.Smallest; return; }
        Kid.Layout(c);
        Kid.At = Offset.Zero;
        Size = Kid.Size;
    }
    public override double WantsWidth(double h) => C.Width(base.WantsWidth(h));
    public override double WantsHeight(double w) => C.Height(base.WantsHeight(w));
}

public class SizedBox : ConstrainedBox
{
    public struct CtorExpand { }
    public struct CtorShrink { }
    public struct CtorSquare { }
    public SizedBox(double? width = null, double? height = null, Widget child = null, Key key = null)
        : base(BoxConstraints.TightFor(width, height), child, key) { }
    public SizedBox(CtorExpand _, Widget child = null, Key key = null) : this(double.PositiveInfinity, double.PositiveInfinity, child, key) { }
    public SizedBox(CtorShrink _, Widget child = null, Key key = null) : this(0, 0, child, key) { }
    public SizedBox(CtorSquare _, double? dimension = null, Widget child = null, Key key = null) : this(dimension, dimension, child, key) { }
}

public class FractionallySizedBox(AlignmentGeometry alignment = null, double? widthFactor = null, double? heightFactor = null, Widget child = null, Key key = null)
    : SingleChildWidget(child, key)
{
    public override RenderBox CreateRender(BuildContext context) { var r = new R(); UpdateRender(context, r); return r; }
    public override void UpdateRender(BuildContext context, RenderBox b)
    { var r = (R)b; (r.A, r.W, r.H) = (alignment ?? Alignment.Center, widthFactor, heightFactor); r.MarkNeedsLayout(); }
    sealed class R : RenderBox
    {
        public AlignmentGeometry A;
        public double? W, H;
        protected override void PerformLayout()
        {
            double? w = W * Given.MaxWidth, h = H * Given.MaxHeight;
            Kid?.Layout(new(w ?? Given.MinWidth, w ?? Given.MaxWidth, h ?? Given.MinHeight, h ?? Given.MaxHeight));
            Size = Given.Constrain(Kid?.Size ?? Size.Zero);
            if (Kid != null) Kid.At = A.Place(Size, Kid.Size);
        }
    }
}

public class IntrinsicHeight(Widget child = null, Key key = null) : SingleChildWidget(child, key)
{
    public override RenderBox CreateRender(BuildContext context) => new R();
    sealed class R : RenderBox
    {
        protected override void PerformLayout()
        {
            var h = Given.Height(Kid.WantsHeight(Given.MaxWidth));
            Kid.Layout(new(Given.MinWidth, Given.MaxWidth, h, h));
            Kid.At = Offset.Zero;
            Size = Kid.Size;
        }
    }
}

public class FittedBox(Widget child = null, Key key = null) : SingleChildWidget(child, key)
{
    public override RenderBox CreateRender(BuildContext context) => new R();
    sealed class R : RenderBox
    {
        double _k = 1;
        protected override void PerformLayout()
        {
            Kid.Layout(new());
            var s = Kid.Size;
            _k = s.IsEmpty ? 1 : System.Math.Min(Given.MaxWidth / s.Width, Given.MaxHeight / s.Height);
            if (double.IsInfinity(_k)) _k = 1;
            Size = Given.Constrain(s.Width * _k, s.Height * _k);
            Kid.At = new((Size.Width - s.Width * _k) / 2, (Size.Height - s.Height * _k) / 2);
        }
        public override void Paint(Canvas c)
        {
            c.Save(); c.Translate(Kid.At.Dx, Kid.At.Dy); c.Scale(_k);
            var at = Kid.At;
            Kid.At = Offset.Zero;
            PaintKid(c, Kid);
            Kid.At = at;
            c.Restore();
        }
        protected override Offset ToKid(RenderBox k, Offset p) => (p - k.At) / _k;
        protected override Offset FromKid(RenderBox k, Offset p) => p * _k + k.At;
    }
}

public class Transform : SingleChildWidget
{
    public struct CtorRotate { }
    public struct CtorScale { }
    public struct CtorTranslate { }
    readonly double _a, _k = 1;
    readonly Offset _o = Offset.Zero;
    readonly AlignmentGeometry _at = Alignment.Center;
    public Transform(CtorRotate _, double angle, AlignmentGeometry alignment = null, Widget child = null, Key key = null) : base(child, key)
    { _a = angle; _at = alignment ?? _at; }
    public Transform(CtorScale _, double? scale = null, AlignmentGeometry alignment = null, Widget child = null, Key key = null) : base(child, key)
    { _k = scale ?? 1; _at = alignment ?? _at; }
    public Transform(CtorTranslate _, Offset offset, Widget child = null, Key key = null) : base(child, key) => _o = offset;
    public override RenderBox CreateRender(BuildContext context) { var r = new RenderTransform(); r.Set(_a, _k, _o, _at); return r; }
    public override void UpdateRender(BuildContext context, RenderBox b) => ((RenderTransform)b).Set(_a, _k, _o, _at);
}
/// <summary>Gira, agranda o corre a su hijo sin cambiar lo que ocupa.</summary>
sealed class RenderTransform : RenderBox
{
    double _a, _k = 1;
    Offset _o = Offset.Zero;
    AlignmentGeometry _at = Alignment.Center;
    public void Set(double a, double k, Offset o, AlignmentGeometry at)
    {
        if (a == _a && k == _k && o.Equals(_o) && at == _at) return;
        (_a, _k, _o, _at) = (a, k, o, at);
        MarkNeedsPaint();
    }
    Offset Pivot => _at.At(new Rect(0, 0, Size.Width, Size.Height));
    public override void Paint(Canvas c)
    {
        var p = Pivot;
        c.Save();
        c.Translate(p.Dx + _o.Dx, p.Dy + _o.Dy);
        if (_a != 0) c.Rotate(_a);
        if (_k != 1) c.Scale(_k);
        c.Translate(-p.Dx, -p.Dy);
        PaintKids(c);
        c.Restore();
    }
    protected override Offset ToKid(RenderBox k, Offset p)
    {
        var q = p - _o - Pivot;
        double c = System.Math.Cos(-_a), s = System.Math.Sin(-_a), z = _k == 0 ? 1e-9 : _k;
        return new Offset((q.Dx * c - q.Dy * s) / z, (q.Dx * s + q.Dy * c) / z) + Pivot;
    }
    protected override Offset FromKid(RenderBox k, Offset p)
    {
        var q = (p - Pivot) * _k;
        double c = System.Math.Cos(_a), s = System.Math.Sin(_a);
        return new Offset(q.Dx * c - q.Dy * s, q.Dx * s + q.Dy * c) + Pivot + _o;
    }
    public override bool HitTest(Offset p, List<(RenderBox, Offset)> hits) => HitKids(p, hits);
}

public class Opacity(double opacity, Widget child = null, Key key = null) : SingleChildWidget(child, key)
{
    public override RenderBox CreateRender(BuildContext context) => new RenderOpacity { Value = opacity };
    public override void UpdateRender(BuildContext context, RenderBox b) => ((RenderOpacity)b).Set(opacity);
}
sealed class RenderOpacity : RenderBox
{
    public double Value = 1;
    public void Set(double v) { if (v != Value) { Value = v; MarkNeedsPaint(); } }
    public override void Paint(Canvas c)
    {
        if (Value <= 0) return;
        if (Value >= 1) { PaintKids(c); return; }
        c.Save();
        c.Fade(Value);
        PaintKids(c);
        c.Restore();
    }
}

public class ClipRRect(BorderRadiusGeometry borderRadius = null, Clip clipBehavior = null, Widget child = null, Key key = null) : SingleChildWidget(child, key)
{
    public override RenderBox CreateRender(BuildContext context) => new RenderClip { Corner = borderRadius?.Corner ?? 0 };
    public override void UpdateRender(BuildContext context, RenderBox b)
    { var r = (RenderClip)b; var c = borderRadius?.Corner ?? 0; if (r.Corner != c) { r.Corner = c; r.MarkNeedsPaint(); } }
}
sealed class RenderClip : RenderBox
{
    public double Corner;
    public override void Paint(Canvas c)
    {
        c.Save();
        c.ClipRRect(new RRect(new Rect(0, 0, Size.Width, Size.Height), Corner));
        PaintKids(c);
        c.Restore();
    }
}

public class ColoredBox(Color color, Widget child = null, Key key = null) : DecoratedBox(new BoxDecoration(color), child, key);

public class DecoratedBox(Decoration decoration, Widget child = null, Key key = null) : SingleChildWidget(child, key)
{
    public override RenderBox CreateRender(BuildContext context) => new R { D = (BoxDecoration)decoration };
    public override void UpdateRender(BuildContext context, RenderBox b)
    { var r = (R)b; var d = (BoxDecoration)decoration; var same = r.D == null ? d == null : r.D.SameAs(d); r.D = d; if (!same) r.MarkNeedsPaint(); }
    sealed class R : RenderBox
    {
        public BoxDecoration D;
        public override void Paint(Canvas c)
        {
            c.Panel(new Rect(0, 0, Size.Width, Size.Height), D);
            PaintKids(c);
        }
        protected override bool HitSelf(Offset p) => true;
    }
}

public class Container(
    AlignmentGeometry alignment = null, EdgeInsetsGeometry padding = null, Color color = null, Decoration decoration = null,
    double? width = null, double? height = null, BoxConstraints constraints = null, EdgeInsetsGeometry margin = null,
    Widget child = null, Clip clipBehavior = null, Key key = null) : StatelessWidget(key)
{
    public override Widget Build(BuildContext context)
    {
        var w = child;
        if (w == null && constraints == null && width == null && height == null) w = new ConstrainedBox(new(double.PositiveInfinity, double.PositiveInfinity, double.PositiveInfinity, double.PositiveInfinity));
        if (alignment != null) w = new Align(alignment, child: w);
        var border = (decoration as BoxDecoration)?.Border;
        var pad = padding;
        if (border != null)
            pad = new EdgeInsetsGeometry((pad?.Left ?? 0) + border.Left.Width, (pad?.Top ?? 0) + border.Top.Width,
                (pad?.Right ?? 0) + border.Right.Width, (pad?.Bottom ?? 0) + border.Bottom.Width);
        if (pad != null) w = new Padding(pad, w);
        if (clipBehavior != null && clipBehavior != Clip.None) w = new ClipRRect((decoration as BoxDecoration)?.BorderRadius, clipBehavior, w);
        if (color is not null) w = new ColoredBox(color, w);
        if (decoration != null) w = new DecoratedBox(decoration, w);
        var c = constraints;
        if (width != null || height != null)
            c = c == null ? BoxConstraints.TightFor(width, height)
                : new(width ?? c.MinWidth, width ?? c.MaxWidth, height ?? c.MinHeight, height ?? c.MaxHeight);
        if (c != null) w = new ConstrainedBox(c, w);
        if (margin != null) w = new Padding(margin, w);
        return w;
    }
}

public abstract class CustomPainter(Listenable repaint = null)
{
    internal readonly Listenable Again = repaint;
    public abstract void Paint(Canvas canvas, Size size);
    public abstract bool ShouldRepaint(CustomPainter oldDelegate);
}

public class CustomPaint(CustomPainter painter = null, CustomPainter foregroundPainter = null, Size size = null, Widget child = null, Key key = null)
    : SingleChildWidget(child, key)
{
    public override RenderBox CreateRender(BuildContext context) { var r = new R(); r.Set(painter, foregroundPainter, size); return r; }
    public override void UpdateRender(BuildContext context, RenderBox b) => ((R)b).Set(painter, foregroundPainter, size);
    sealed class R : RenderBox
    {
        CustomPainter _p, _f;
        Size _want = Size.Zero;
        readonly System.Action _again;
        public R() => _again = MarkNeedsPaint;
        public void Set(CustomPainter p, CustomPainter f, Size size)
        {
            var paint = Swap(ref _p, p) | Swap(ref _f, f);
            if (paint) MarkNeedsPaint();
            if (!(size ?? Size.Zero).Equals(_want)) { _want = size ?? Size.Zero; MarkNeedsLayout(); }
        }
        bool Swap(ref CustomPainter was, CustomPainter now)
        {
            if (ReferenceEquals(was, now)) return false;
            var changed = was == null || now == null || was.GetType() != now.GetType() || now.ShouldRepaint(was);
            was?.Again?.RemoveListener(_again);
            now?.Again?.AddListener(_again);
            was = now;
            return changed;
        }
        protected override void PerformLayout()
        {
            if (Kid != null) { base.PerformLayout(); return; }
            Size = Given.Constrain(_want);
        }
        public override void Paint(Canvas c)
        {
            if (_p != null) { c.Save(); _p.Paint(c, Size); c.Restore(); }
            PaintKids(c);
            if (_f != null) { c.Save(); _f.Paint(c, Size); c.Restore(); }
        }
        protected override bool HitSelf(Offset p) => _p != null;
        public override double WantsWidth(double h) => System.Math.Max(_want.Width, base.WantsWidth(h));
        public override double WantsHeight(double w) => System.Math.Max(_want.Height, base.WantsHeight(w));
    }
}

// ── Varios hijos ───────────────────────────────────────────────────────

public class Flexible(Widget child, long flex = 1, Key key = null) : ParentDataWidget(child, key)
{
    public readonly long Flex = flex;
    public virtual bool Fills => false;
}
public class Expanded(Widget child, long flex = 1, Key key = null) : Flexible(child, flex, key) { public override bool Fills => true; }
public class Spacer(long flex = 1, Key key = null) : Expanded(new SizedBox(default(SizedBox.CtorShrink)), flex, key);

public abstract class Flex(
    bool row, MainAxisAlignment main, MainAxisSize size, CrossAxisAlignment cross, double spacing, DartList<Widget> children, Key key) : RenderWidget(key)
{
    public override IEnumerable<Widget> Kids => children ?? [];
    public override RenderBox CreateRender(BuildContext context) { var r = new RenderFlex { Row = row }; UpdateRender(context, r); return r; }
    public override void UpdateRender(BuildContext context, RenderBox b)
    {
        var r = (RenderFlex)b;
        var (m, s, c) = (main ?? MainAxisAlignment.Start, size ?? MainAxisSize.Max, cross ?? CrossAxisAlignment.Center);
        if (r.Main == m && r.AxisSize == s && r.Cross == c && r.Spacing == spacing) return;
        (r.Main, r.AxisSize, r.Cross, r.Spacing) = (m, s, c, spacing);
        r.MarkNeedsLayout();
    }
}
public class Row(
    MainAxisAlignment mainAxisAlignment = null, MainAxisSize mainAxisSize = null, CrossAxisAlignment crossAxisAlignment = null,
    TextBaseline textBaseline = null, double spacing = 0, DartList<Widget> children = null, Key key = null)
    : Flex(true, mainAxisAlignment, mainAxisSize, crossAxisAlignment, spacing, children, key);
public class Column(
    MainAxisAlignment mainAxisAlignment = null, MainAxisSize mainAxisSize = null, CrossAxisAlignment crossAxisAlignment = null,
    TextBaseline textBaseline = null, double spacing = 0, DartList<Widget> children = null, Key key = null)
    : Flex(false, mainAxisAlignment, mainAxisSize, crossAxisAlignment, spacing, children, key);

sealed class RenderFlex : RenderBox
{
    public bool Row;
    public MainAxisAlignment Main;
    public MainAxisSize AxisSize;
    public CrossAxisAlignment Cross;
    public double Spacing;

    double M(Size s) => Row ? s.Width : s.Height;
    double X(Size s) => Row ? s.Height : s.Width;
    BoxConstraints C(double m0, double m1, double x0, double x1) => Row ? new(m0, m1, x0, x1) : new(x0, x1, m0, m1);

    protected override void PerformLayout()
    {
        double max = Row ? Given.MaxWidth : Given.MaxHeight, xMin = Row ? Given.MinHeight : Given.MinWidth, xMax = Row ? Given.MaxHeight : Given.MaxWidth;
        var stretch = Cross == CrossAxisAlignment.Stretch && !double.IsInfinity(xMax);
        double x0 = stretch ? xMax : 0, used = Spacing * System.Math.Max(0, Kids.Count - 1), cross = 0;
        long flex = 0;
        foreach (var k in Kids)
        {
            if (k.Place is Flexible { Flex: > 0 } f && !double.IsInfinity(max)) { flex += f.Flex; continue; }
            k.Layout(C(0, double.PositiveInfinity, x0, xMax));
            used += M(k.Size);
            cross = System.Math.Max(cross, X(k.Size));
        }
        if (flex > 0)
        {
            var each = System.Math.Max(0, max - used) / flex;
            foreach (var k in Kids)
            {
                if (k.Place is not Flexible { Flex: > 0 } f) continue;
                var m = each * f.Flex;
                k.Layout(C(f.Fills ? m : 0, m, x0, xMax));
                used += M(k.Size);
                cross = System.Math.Max(cross, X(k.Size));
            }
        }
        double up = 0, down = 0;
        if (Row && Cross == CrossAxisAlignment.Baseline)
        {
            foreach (var k in Kids)
            {
                var b = k.Baseline ?? k.Size.Height;
                up = System.Math.Max(up, b);
                down = System.Math.Max(down, k.Size.Height - b);
            }
            cross = System.Math.Max(cross, up + down);
        }
        var main = AxisSize == MainAxisSize.Max && !double.IsInfinity(max) ? max : used;
        Size = Row ? Given.Constrain(main, cross) : Given.Constrain(cross, main);
        double free = System.Math.Max(0, M(Size) - used), at = 0, gap = Spacing;
        var n = Kids.Count;
        if (Main == MainAxisAlignment.End) at = free;
        else if (Main == MainAxisAlignment.Center) at = free / 2;
        else if (Main == MainAxisAlignment.SpaceBetween && n > 1) gap += free / (n - 1);
        else if (Main == MainAxisAlignment.SpaceAround && n > 0) { gap += free / n; at = free / n / 2; }
        else if (Main == MainAxisAlignment.SpaceEvenly) { gap += free / (n + 1); at = free / (n + 1); }
        foreach (var k in Kids)
        {
            var room = X(Size) - X(k.Size);
            var x = Cross == CrossAxisAlignment.End ? room : Cross == CrossAxisAlignment.Center ? room / 2
                : Row && Cross == CrossAxisAlignment.Baseline ? up - (k.Baseline ?? k.Size.Height) : 0;
            k.At = Row ? new(at, x) : new(x, at);
            at += M(k.Size) + gap;
        }
    }

    public override double WantsWidth(double h) => Wants(true, h);
    public override double WantsHeight(double w) => Wants(false, w);
    double Wants(bool width, double other)
    {
        var total = 0.0;
        if (width == Row)
        {
            foreach (var k in Kids) total += width ? k.WantsWidth(other) : k.WantsHeight(other);
            return total + Spacing * System.Math.Max(0, Kids.Count - 1);
        }
        // Lo que mide de costado depende de cuánto le toca a cada uno.
        double used = 0;
        long flex = 0;
        foreach (var k in Kids)
        {
            if (k.Place is Flexible { Flex: > 0 } f) { flex += f.Flex; continue; }
            var m = Row ? k.WantsWidth(double.PositiveInfinity) : k.WantsHeight(double.PositiveInfinity);
            used += m;
            total = System.Math.Max(total, width ? k.WantsWidth(m) : k.WantsHeight(m));
        }
        foreach (var k in Kids)
            if (k.Place is Flexible { Flex: > 0 } f)
            {
                var m = System.Math.Max(0, other - used) / flex * f.Flex;
                total = System.Math.Max(total, width ? k.WantsWidth(m) : k.WantsHeight(m));
            }
        return total;
    }
    public override bool HitTest(Offset p, List<(RenderBox, Offset)> hits)
    {
        if (!Contains(p) || !HitKids(p, hits)) return false;
        hits.Add((this, p));
        return true;
    }
}

public class Positioned : ParentDataWidget
{
    public struct CtorFill { }
    public Positioned(Widget child, double? left = null, double? top = null, double? right = null, double? bottom = null,
        double? width = null, double? height = null, Key key = null) : base(child, key) =>
        (Left, Top, Right, Bottom, Width, Height) = (left, top, right, bottom, width, height);
    public Positioned(CtorFill _, Widget child, double? left = 0, double? top = 0, double? right = 0, double? bottom = 0, Key key = null)
        : this(child, left, top, right, bottom, null, null, key) { }
    public readonly double? Left, Top, Right, Bottom, Width, Height;
}

public class Stack(AlignmentGeometry alignment = null, StackFit fit = null, Clip clipBehavior = null, DartList<Widget> children = null, Key key = null) : RenderWidget(key)
{
    public override IEnumerable<Widget> Kids => children ?? [];
    public override RenderBox CreateRender(BuildContext context) { var r = new R(); UpdateRender(context, r); return r; }
    public override void UpdateRender(BuildContext context, RenderBox b)
    {
        var r = (R)b;
        var (a, e, c) = (alignment ?? Alignment.TopLeft, fit == StackFit.Expand, clipBehavior != Clip.None);
        if (r.A == a && r.Expand == e && r.Clips == c) return;
        (r.A, r.Expand, r.Clips) = (a, e, c);
        r.MarkNeedsLayout();
    }
    sealed class R : RenderBox
    {
        public AlignmentGeometry A;
        public bool Expand, Clips;
        bool _over;
        protected override void PerformLayout()
        {
            double w = Given.MinWidth, h = Given.MinHeight;
            var free = false;
            var c = Expand ? BoxConstraints.Tight(Given.Biggest) : Given.Loosen();
            foreach (var k in Kids)
            {
                if (k.Place is Positioned) continue;
                free = true;
                k.Layout(c);
                (w, h) = (System.Math.Max(w, k.Size.Width), System.Math.Max(h, k.Size.Height));
            }
            Size = free ? Given.Constrain(w, h) : Given.Biggest;
            _over = false;
            foreach (var k in Kids)
            {
                if (k.Place is not Positioned p) { k.At = A.Place(Size, k.Size); continue; }
                double? pw = p.Left != null && p.Right != null ? Size.Width - p.Left - p.Right : p.Width;
                double? ph = p.Top != null && p.Bottom != null ? Size.Height - p.Top - p.Bottom : p.Height;
                if (pw < 0) pw = 0;
                if (ph < 0) ph = 0;
                k.Layout(BoxConstraints.TightFor(pw, ph));
                var a = A.Place(Size, k.Size);
                k.At = new(p.Left ?? (p.Right != null ? Size.Width - p.Right.Value - k.Size.Width : a.Dx),
                    p.Top ?? (p.Bottom != null ? Size.Height - p.Bottom.Value - k.Size.Height : a.Dy));
                _over |= k.At.Dx < 0 || k.At.Dy < 0 || k.At.Dx + k.Size.Width > Size.Width || k.At.Dy + k.Size.Height > Size.Height;
            }
        }
        public override void Paint(Canvas c)
        {
            if (!_over || !Clips) { PaintKids(c); return; }
            c.Save();
            c.ClipRect(new Rect(0, 0, Size.Width, Size.Height));
            PaintKids(c);
            c.Restore();
        }
    }
}

public class Wrap(double spacing = 0, double runSpacing = 0, WrapCrossAlignment crossAxisAlignment = null, DartList<Widget> children = null, Key key = null) : RenderWidget(key)
{
    public override IEnumerable<Widget> Kids => children ?? [];
    public override RenderBox CreateRender(BuildContext context) { var r = new R(); UpdateRender(context, r); return r; }
    public override void UpdateRender(BuildContext context, RenderBox b)
    { var r = (R)b; (r.Gap, r.RunGap, r.Mid) = (spacing, runSpacing, crossAxisAlignment == WrapCrossAlignment.Center); r.MarkNeedsLayout(); }
    sealed class R : RenderBox
    {
        public double Gap, RunGap;
        public bool Mid;
        protected override void PerformLayout()
        {
            var (w, h) = Run(Given.MaxWidth, true);
            Size = Given.Constrain(w, h);
        }
        (double, double) Run(double max, bool place)
        {
            double x = 0, y = 0, row = 0, wide = 0;
            var line = new List<RenderBox>();
            void End()
            {
                if (place) foreach (var k in line) k.At = new(k.At.Dx, y + (Mid ? (row - k.Size.Height) / 2 : 0));
                line.Clear();
            }
            foreach (var k in Kids)
            {
                if (place) k.Layout(new(0, max));
                double kw = place ? k.Size.Width : System.Math.Min(k.WantsWidth(double.PositiveInfinity), max), kh = place ? k.Size.Height : k.WantsHeight(kw);
                if (x > 0 && x + kw > max) { End(); y += row + RunGap; x = row = 0; }
                if (place) k.At = new(x, y);
                line.Add(k);
                x += kw;
                wide = System.Math.Max(wide, x);
                x += Gap;
                row = System.Math.Max(row, kh);
            }
            End();
            return (wide, Kids.Count == 0 ? 0 : y + row);
        }
        public override double WantsHeight(double w) => Run(w, false).Item2;
        public override double WantsWidth(double h) => Run(double.PositiveInfinity, false).Item1;
    }
}

// ── Texto ──────────────────────────────────────────────────────────────

public class DefaultTextStyle(TextStyle style, Widget child, TextAlign textAlign = null, Key key = null) : InheritedWidget(child, key)
{
    public readonly TextStyle Style = style;
    public readonly TextAlign Align = textAlign;
    public override bool UpdateShouldNotify(InheritedWidget old) => !ReferenceEquals(((DefaultTextStyle)old).Style, Style);
    static readonly TextStyle Plain = new(color: new Color(0xFFFFFFFF), fontSize: 14);
    public static TextStyle Of(BuildContext c) => c.DependOn<DefaultTextStyle>()?.Style ?? Plain;
}

public class Text : StatelessWidget
{
    public struct CtorRich { }
    readonly InlineSpan _span;
    readonly TextStyle _style;
    readonly TextAlign _align;
    readonly TextOverflow _over;
    readonly long? _max;
    readonly bool _wrap;
    public Text(string data, TextStyle style = null, TextAlign textAlign = null, bool? softWrap = null, TextOverflow overflow = null, long? maxLines = null, Key key = null) : base(key) =>
        (_span, _style, _align, _wrap, _over, _max) = (new TextSpan(data), style, textAlign, softWrap ?? true, overflow, maxLines);
    public Text(CtorRich _, InlineSpan textSpan, TextStyle style = null, TextAlign textAlign = null, bool? softWrap = null, TextOverflow overflow = null, long? maxLines = null, Key key = null) : base(key) =>
        (_span, _style, _align, _wrap, _over, _max) = (textSpan, style, textAlign, softWrap ?? true, overflow, maxLines);
    public override Widget Build(BuildContext context)
    {
        var runs = new List<(string, TextStyle)>();
        ((TextSpan)_span).Flatten(DefaultTextStyle.Of(context).Merge(_style), runs);
        return new RawText(runs, _align ?? TextAlign.Start, _wrap, _over == TextOverflow.Ellipsis, (int)(_max ?? 0));
    }
}

sealed class RawText(List<(string, TextStyle)> runs, TextAlign align, bool wrap, bool dots, int max) : RenderWidget
{
    public override RenderBox CreateRender(BuildContext context) { var r = new RenderText(); r.Set(runs, align, wrap, dots, max); return r; }
    public override void UpdateRender(BuildContext context, RenderBox b) => ((RenderText)b).Set(runs, align, wrap, dots, max);
}

sealed class RenderText : RenderBox
{
    List<(string Text, TextStyle Style)> _runs;
    TextAlign _align;
    bool _wrap, _dots;
    int _max;
    public TextLayout L;
    double _for = -1;

    public void Set(List<(string Text, TextStyle Style)> runs, TextAlign align, bool wrap, bool dots, int max)
    {
        if (_runs != null && align == _align && wrap == _wrap && dots == _dots && max == _max && Same(runs, _runs)) return;
        (_runs, _align, _wrap, _dots, _max) = (runs, align, wrap, dots, max);
        L = null;
        MarkNeedsLayout();
    }

    static bool Same(List<(string Text, TextStyle Style)> a, List<(string Text, TextStyle Style)> b)
    {
        if (a.Count != b.Count) return false;
        for (var i = 0; i < a.Count; i++)
        {
            TextStyle s = a[i].Style, t = b[i].Style;
            if (a[i].Text != b[i].Text) return false;
            if (ReferenceEquals(s, t)) continue;
            if (s.Color != t.Color || s.FontSize != t.FontSize || s.FontWeight != t.FontWeight || s.FontStyle != t.FontStyle ||
                s.Height != t.Height || s.LetterSpacing != t.LetterSpacing || s.FontFamily != t.FontFamily || !Shadow.Same(s.Shadows, t.Shadows)) return false;
        }
        return true;
    }

    TextLayout At(double width) => PaintEngine.Active.Layout(_runs, _wrap || _dots ? width : double.PositiveInfinity, _dots && _max == 0 ? 1 : _max, _align, _dots);

    protected override void PerformLayout()
    {
        if (L == null || _for != Given.MaxWidth)
        {
            _for = Given.MaxWidth;
            L = At(_for);
            MarkNeedsPaint();
        }
        // Centrado y con ancho dado, el texto ocupa ese ancho.
        Size = Given.Constrain(L.Width, L.Height);
    }
    public override void Paint(Canvas c)
    {
        var x = _align == TextAlign.Center ? (Size.Width - L.Width) / 2 : _align == TextAlign.Right || _align == TextAlign.End ? Size.Width - L.Width : 0;
        c.Words(L, new(x, 0));
    }
    public override double WantsWidth(double h) => At(double.PositiveInfinity).Width;
    public override double WantsHeight(double w) => At(w).Height;
    public override double? Baseline => L?.Baseline;
    protected override bool HitSelf(Offset p) => true;
}

// ── Según el espacio ───────────────────────────────────────────────────

public class LayoutBuilder(System.Func<BuildContext, BoxConstraints, Widget> builder, Key key = null) : RenderWidget(key)
{
    readonly System.Func<BuildContext, BoxConstraints, Widget> _builder = builder;
    public override RenderBox CreateRender(BuildContext context) => new R();
    internal override Element CreateElement() => new E(this);
    sealed class E(LayoutBuilder w) : RenderElement(w)
    {
        internal override void Rebuild() { Dirty = false; ((R)_box).Again = true; _box.MarkNeedsLayout(); }
        public void Fill(BoxConstraints c) => UpdateKids([((LayoutBuilder)_widget)._builder(this, c)]);
    }
    sealed class R : RenderBox
    {
        public bool Again = true;
        BoxConstraints _for;
        protected override void PerformLayout()
        {
            if (Again || !Given.Equals(_for))
            {
                Again = false;
                _for = Given;
                ((E)Element).Fill(Given);
            }
            if (Kid == null) { Size = Given.Smallest; return; }
            Kid.Layout(Given);
            Kid.At = Offset.Zero;
            Size = Given.Constrain(Kid.Size);
        }
    }
}
