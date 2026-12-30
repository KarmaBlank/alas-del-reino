namespace Worldloom.Interfaz;

// Puntos, tamaños y cajas de la pantalla, con los mismos nombres de siempre.

public class Offset(double dx, double dy) : System.IEquatable<Offset>
{
    public readonly double Dx = dx, Dy = dy;
    public static readonly Offset Zero = new(0, 0);
    public double Distance => System.Math.Sqrt(Dx * Dx + Dy * Dy);
    public static Offset operator +(Offset a, Offset b) => new(a.Dx + b.Dx, a.Dy + b.Dy);
    public static Offset operator -(Offset a, Offset b) => new(a.Dx - b.Dx, a.Dy - b.Dy);
    public static Offset operator -(Offset a) => new(-a.Dx, -a.Dy);
    public static Offset operator *(Offset a, double k) => new(a.Dx * k, a.Dy * k);
    public static Offset operator /(Offset a, double k) => new(a.Dx / k, a.Dy / k);
    public static Rect operator &(Offset a, Size s) => new(a.Dx, a.Dy, a.Dx + s.Width, a.Dy + s.Height);
    public bool Equals(Offset o) => o is not null && Dx == o.Dx && Dy == o.Dy;
    public override bool Equals(object o) => o is Offset p && Equals(p);
    public static bool operator ==(Offset a, Offset b) => object.Equals(a, b);
    public static bool operator !=(Offset a, Offset b) => !object.Equals(a, b);
    public override int GetHashCode() => System.HashCode.Combine(Dx, Dy);
    public override string ToString() => $"Offset({Dx:0.0}, {Dy:0.0})";
}

public class Size : System.IEquatable<Size>
{
    public Size(double width, double height) { Width = width; Height = height; }
    public struct CtorSquare { }
    public Size(CtorSquare _, double dimension) : this(dimension, dimension) { }
    public readonly double Width, Height;
    public static readonly Size Zero = new(0, 0), Infinite = new(double.PositiveInfinity, double.PositiveInfinity);
    public double ShortestSide => System.Math.Min(Width, Height);
    public double LongestSide => System.Math.Max(Width, Height);
    public bool IsEmpty => Width <= 0 || Height <= 0;
    public Offset Center(Offset origin) => new(origin.Dx + Width / 2, origin.Dy + Height / 2);
    public static Size operator *(Size a, double k) => new(a.Width * k, a.Height * k);
    public static Size operator /(Size a, double k) => new(a.Width / k, a.Height / k);
    public bool Equals(Size o) => o is not null && Width == o.Width && Height == o.Height;
    public override bool Equals(object o) => o is Size p && Equals(p);
    public static bool operator ==(Size a, Size b) => object.Equals(a, b);
    public static bool operator !=(Size a, Size b) => !object.Equals(a, b);
    public override int GetHashCode() => System.HashCode.Combine(Width, Height);
    public override string ToString() => $"Size({Width:0.0}, {Height:0.0})";
}

public class Rect : System.IEquatable<Rect>
{
    public struct CtorFromLTRB { }
    public struct CtorFromLTWH { }
    public struct CtorFromCenter { }
    public struct CtorFromCircle { }
    public Rect(double left, double top, double right, double bottom) { Left = left; Top = top; Right = right; Bottom = bottom; }
    public Rect(CtorFromLTRB _, double left, double top, double right, double bottom) : this(left, top, right, bottom) { }
    public Rect(CtorFromLTWH _, double left, double top, double width, double height) : this(left, top, left + width, top + height) { }
    public Rect(CtorFromCenter _, Offset center, double width, double height)
        : this(center.Dx - width / 2, center.Dy - height / 2, center.Dx + width / 2, center.Dy + height / 2) { }
    public Rect(CtorFromCircle _, Offset center, double radius) : this(default(CtorFromCenter), center, radius * 2, radius * 2) { }
    public readonly double Left, Top, Right, Bottom;
    public static readonly Rect Zero = new(0, 0, 0, 0);
    public double Width => Right - Left;
    public double Height => Bottom - Top;
    public double ShortestSide => System.Math.Min(Width, Height);
    public Size Size => new(Width, Height);
    public Offset Center => new((Left + Right) / 2, (Top + Bottom) / 2);
    public Offset TopLeft => new(Left, Top);
    public bool Contains(Offset p) => p.Dx >= Left && p.Dx < Right && p.Dy >= Top && p.Dy < Bottom;
    public bool Overlaps(Rect o) => !(Right <= o.Left || o.Right <= Left || Bottom <= o.Top || o.Bottom <= Top);
    public Rect Inflate(double d) => new(Left - d, Top - d, Right + d, Bottom + d);
    public Rect Shift(Offset o) => new(Left + o.Dx, Top + o.Dy, Right + o.Dx, Bottom + o.Dy);
    public bool Equals(Rect o) => o is not null && Left == o.Left && Top == o.Top && Right == o.Right && Bottom == o.Bottom;
    public override bool Equals(object o) => o is Rect p && Equals(p);
    public static bool operator ==(Rect a, Rect b) => object.Equals(a, b);
    public static bool operator !=(Rect a, Rect b) => !object.Equals(a, b);
    public override int GetHashCode() => System.HashCode.Combine(Left, Top, Right, Bottom);
}

public class Radius
{
    public struct CtorCircular { }
    public Radius(CtorCircular _, double radius) { X = radius; }
    public readonly double X;
    public static readonly Radius Zero = new(default(CtorCircular), 0);
}

/// <summary>Un rectángulo de puntas redondas.</summary>
public class RRect(Rect rect, double radius)
{
    public struct CtorFromRectAndRadius { }
    public RRect(CtorFromRectAndRadius _, Rect rect, Radius radius) : this(rect, radius.X) { }
    public readonly Rect OuterRect = rect;
    public readonly double Corner = radius;
    public double Width => OuterRect.Width;
    public double Height => OuterRect.Height;
    public RRect Inflate(double d) => new(OuterRect.Inflate(d), System.Math.Max(0, Corner + d));
    public RRect Shift(Offset o) => new(OuterRect.Shift(o), Corner);
}

public class AlignmentGeometry(double x, double y)
{
    public readonly double X = x, Y = y;
    /// <summary>Dónde queda algo de [inner] dentro de [outer].</summary>
    public Offset Place(Size outer, Size inner) =>
        new((outer.Width - inner.Width) / 2 * (1 + X), (outer.Height - inner.Height) / 2 * (1 + Y));
    public Offset At(Rect r) => new(r.Left + r.Width / 2 * (1 + X), r.Top + r.Height / 2 * (1 + Y));
}

public class Alignment(double x, double y) : AlignmentGeometry(x, y)
{
    public static readonly Alignment TopLeft = new(-1, -1), TopCenter = new(0, -1), TopRight = new(1, -1),
        CenterLeft = new(-1, 0), Center = new(0, 0), CenterRight = new(1, 0),
        BottomLeft = new(-1, 1), BottomCenter = new(0, 1), BottomRight = new(1, 1);
}

public class EdgeInsetsGeometry(double left, double top, double right, double bottom)
{
    public readonly double Left = left, Top = top, Right = right, Bottom = bottom;
    public double Horizontal => Left + Right;
    public double Vertical => Top + Bottom;
    public static EdgeInsets Lerp(EdgeInsetsGeometry a, EdgeInsetsGeometry b, double t)
    {
        a ??= EdgeInsets.Zero;
        b ??= EdgeInsets.Zero;
        return new(a.Left + (b.Left - a.Left) * t, a.Top + (b.Top - a.Top) * t,
            a.Right + (b.Right - a.Right) * t, a.Bottom + (b.Bottom - a.Bottom) * t);
    }
    public override bool Equals(object o) =>
        o is EdgeInsetsGeometry e && Left == e.Left && Top == e.Top && Right == e.Right && Bottom == e.Bottom;
    public static bool operator ==(EdgeInsetsGeometry a, EdgeInsetsGeometry b) => object.Equals(a, b);
    public static bool operator !=(EdgeInsetsGeometry a, EdgeInsetsGeometry b) => !object.Equals(a, b);
    public override int GetHashCode() => System.HashCode.Combine(Left, Top, Right, Bottom);
}

public class EdgeInsets : EdgeInsetsGeometry
{
    public struct CtorAll { }
    public struct CtorFromLTRB { }
    public struct CtorOnly { }
    public struct CtorSymmetric { }
    public EdgeInsets(double left, double top, double right, double bottom) : base(left, top, right, bottom) { }
    public EdgeInsets(CtorAll _, double value) : base(value, value, value, value) { }
    public EdgeInsets(CtorFromLTRB _, double left, double top, double right, double bottom) : base(left, top, right, bottom) { }
    public EdgeInsets(CtorOnly _, double left = 0, double top = 0, double right = 0, double bottom = 0) : base(left, top, right, bottom) { }
    public EdgeInsets(CtorSymmetric _, double vertical = 0, double horizontal = 0) : base(horizontal, vertical, horizontal, vertical) { }
    public static readonly EdgeInsets Zero = new(0, 0, 0, 0);
}

public class BorderRadiusGeometry(double radius)
{
    public readonly double Corner = radius;
    public override bool Equals(object o) => o is BorderRadiusGeometry b && b.Corner == Corner;
    public static bool operator ==(BorderRadiusGeometry a, BorderRadiusGeometry b) => object.Equals(a, b);
    public static bool operator !=(BorderRadiusGeometry a, BorderRadiusGeometry b) => !object.Equals(a, b);
    public override int GetHashCode() => Corner.GetHashCode();
}

public class BorderRadius : BorderRadiusGeometry
{
    public struct CtorCircular { }
    public BorderRadius(CtorCircular _, double radius) : base(radius) { }
    public static readonly BorderRadius Zero = new(default(CtorCircular), 0);
}

/// <summary>Entre qué medidas puede quedar algo.</summary>
public class BoxConstraints(
    double minWidth = 0, double maxWidth = double.PositiveInfinity,
    double minHeight = 0, double maxHeight = double.PositiveInfinity)
{
    public readonly double MinWidth = minWidth, MaxWidth = maxWidth, MinHeight = minHeight, MaxHeight = maxHeight;

    public static BoxConstraints Tight(Size s) => new(s.Width, s.Width, s.Height, s.Height);
    public static BoxConstraints TightFor(double? width, double? height) =>
        new(width ?? 0, width ?? double.PositiveInfinity, height ?? 0, height ?? double.PositiveInfinity);

    static double Clamp(double v, double lo, double hi) => v < lo ? lo : v > hi ? hi : v;
    public double Width(double w) => Clamp(w, MinWidth, MaxWidth);
    public double Height(double h) => Clamp(h, MinHeight, MaxHeight);
    public Size Constrain(Size s) => new(Width(s.Width), Height(s.Height));
    public Size Constrain(double w, double h) => new(Width(w), Height(h));
    public Size Smallest => new(MinWidth, MinHeight);
    public Size Biggest => new(Width(double.PositiveInfinity), Height(double.PositiveInfinity));
    public bool IsTight => MinWidth >= MaxWidth && MinHeight >= MaxHeight;
    public BoxConstraints Loosen() => new(0, MaxWidth, 0, MaxHeight);

    /// <summary>Estas medidas, sin salirse de [o].</summary>
    public BoxConstraints Enforce(BoxConstraints o) =>
        new(o.Width(MinWidth), o.Width(MaxWidth), o.Height(MinHeight), o.Height(MaxHeight));

    public BoxConstraints Deflate(EdgeInsetsGeometry e)
    {
        double w = System.Math.Max(0, MinWidth - e.Horizontal), h = System.Math.Max(0, MinHeight - e.Vertical);
        return new(w, System.Math.Max(w, MaxWidth - e.Horizontal), h, System.Math.Max(h, MaxHeight - e.Vertical));
    }

    public override bool Equals(object o) => o is BoxConstraints c && MinWidth == c.MinWidth && MaxWidth == c.MaxWidth &&
        MinHeight == c.MinHeight && MaxHeight == c.MaxHeight;
    public static bool operator ==(BoxConstraints a, BoxConstraints b) => object.Equals(a, b);
    public static bool operator !=(BoxConstraints a, BoxConstraints b) => !object.Equals(a, b);
    public override int GetHashCode() => System.HashCode.Combine(MinWidth, MaxWidth, MinHeight, MaxHeight);
}
