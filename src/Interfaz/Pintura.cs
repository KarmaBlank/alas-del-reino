namespace Worldloom.Interfaz;

// Con qué se pinta: colores, pinceles, trazos y el lienzo. El lienzo solo
// anota lo que se pidió; quien lo dibuja de verdad es `src/Godot/Lienzo.cs`.

public class Color : System.IEquatable<Color>
{
    public struct CtorFromARGB { }
    public struct CtorFromRGBO { }
    public Color(long value) : this(default(CtorFromARGB), value >> 24 & 255, value >> 16 & 255, value >> 8 & 255, value & 255) { }
    public Color(CtorFromARGB _, long a, long r, long g, long b) : this(a / 255.0, r / 255.0, g / 255.0, b / 255.0) { }
    public Color(CtorFromRGBO _, long r, long g, long b, double opacity) : this(opacity, r / 255.0, g / 255.0, b / 255.0) { }
    public Color(double a, double r, double g, double b) { A = a; R = r; G = g; B = b; }
    /// <summary>De 0 a 1.</summary>
    public readonly double A, R, G, B;

    public Color WithValues(double? alpha = null, double? red = null, double? green = null, double? blue = null, object colorSpace = null) =>
        new(alpha ?? A, red ?? R, green ?? G, blue ?? B);

    public static Color Lerp(Color x, Color y, double t)
    {
        if (x is null && y is null) return null;
        if (x is null) return y.WithValues(alpha: y.A * t);
        if (y is null) return x.WithValues(alpha: x.A * (1 - t));
        double M(double a, double b) => System.Math.Clamp(a + (b - a) * t, 0, 1);
        return new(M(x.A, y.A), M(x.R, y.R), M(x.G, y.G), M(x.B, y.B));
    }

    public bool Equals(Color o) => o is not null && A == o.A && R == o.R && G == o.G && B == o.B;
    /// <summary>El color en un solo número: 0xAARRGGBB.</summary>
    public long ToARGB32() => (long)System.Math.Round(A * 255) << 24 | (long)System.Math.Round(R * 255) << 16 | (long)System.Math.Round(G * 255) << 8 | (long)System.Math.Round(B * 255);
    public override bool Equals(object o) => o is Color c && Equals(c);
    public override int GetHashCode() => System.HashCode.Combine(A, R, G, B);
    public static bool operator ==(Color a, Color b) => a is null ? b is null : a.Equals(b);
    public static bool operator !=(Color a, Color b) => !(a == b);
}

public class HSLColor
{
    public struct CtorFromAHSL { }
    readonly double _a, _h, _s, _l;
    public HSLColor(CtorFromAHSL _, double alpha, double hue, double saturation, double lightness) =>
        (_a, _h, _s, _l) = (alpha, hue, saturation, lightness);
    public Color ToColor()
    {
        double c = (1 - System.Math.Abs(2 * _l - 1)) * _s, x = c * (1 - System.Math.Abs(_h / 60 % 2 - 1)), m = _l - c / 2;
        var (r, g, b) = _h < 60 ? (c, x, 0.0) : _h < 120 ? (x, c, 0.0) : _h < 180 ? (0.0, c, x)
            : _h < 240 ? (0.0, x, c) : _h < 300 ? (x, 0.0, c) : (c, 0.0, x);
        return new(_a, r + m, g + m, b + m);
    }
}

public sealed class PaintingStyle(string n, long i) : DartEnum(n, i)
{ public static readonly PaintingStyle Fill = new("fill", 0), Stroke = new("stroke", 1); }
public sealed class StrokeCap(string n, long i) : DartEnum(n, i)
{ public static readonly StrokeCap Butt = new("butt", 0), Round = new("round", 1); }
public sealed class StrokeJoin(string n, long i) : DartEnum(n, i)
{ public static readonly StrokeJoin Miter = new("miter", 0), Round = new("round", 1); }
public sealed class BlurStyle(string n, long i) : DartEnum(n, i)
{ public static readonly BlurStyle Normal = new("normal", 0); }
public sealed class FilterQuality(string n, long i) : DartEnum(n, i)
{ public static readonly FilterQuality None = new("none", 0), Low = new("low", 1), Medium = new("medium", 2), High = new("high", 3); }
public sealed class Clip(string n, long i) : DartEnum(n, i)
{ public static readonly Clip None = new("none", 0), HardEdge = new("hardEdge", 1), AntiAlias = new("antiAlias", 2); }
public sealed class PathFillType(string n, long i) : DartEnum(n, i)
{ public static readonly PathFillType NonZero = new("nonZero", 0), EvenOdd = new("evenOdd", 1); }
public sealed class Brightness(string n, long i) : DartEnum(n, i)
{ public static readonly Brightness Dark = new("dark", 0), Light = new("light", 1); }

public class MaskFilter
{
    public struct CtorBlur { }
    public MaskFilter(CtorBlur _, BlurStyle style, double sigma) => Sigma = sigma;
    public readonly double Sigma;
}

public abstract class Shader;

/// <summary>Un degradado ya puesto en su lugar.</summary>
public class Gradient : Shader
{
    public struct CtorLinear { }
    public struct CtorRadial { }
    public Gradient(CtorLinear _, Offset from, Offset to, DartList<Color> colors, DartList<double> colorStops = null, object tileMode = null, double[] matrix4 = null)
    { From = from; To = to; Colors = colors; Stops = colorStops; }
    public Gradient(CtorRadial _, Offset center, double radius, DartList<Color> colors, DartList<double> colorStops = null, object tileMode = null, double[] matrix4 = null)
    { From = center; Radius = radius; Colors = colors; Stops = colorStops; }
    public readonly Offset From, To;
    /// <summary>Mayor que 0 si es redondo.</summary>
    public readonly double Radius;
    public readonly DartList<Color> Colors;
    public readonly DartList<double> Stops;

    /// <summary>El color en un punto.</summary>
    public Color At(double x, double y)
    {
        double t;
        if (Radius > 0) t = System.Math.Sqrt((x - From.Dx) * (x - From.Dx) + (y - From.Dy) * (y - From.Dy)) / Radius;
        else
        {
            double dx = To.Dx - From.Dx, dy = To.Dy - From.Dy, l = dx * dx + dy * dy;
            t = l <= 0 ? 0 : ((x - From.Dx) * dx + (y - From.Dy) * dy) / l;
        }
        return Sample(Colors, Stops, System.Math.Clamp(t, 0, 1));
    }

    public static Color Sample(DartList<Color> colors, DartList<double> stops, double t)
    {
        var n = colors.Length;
        double Stop(long i) => stops != null ? stops[i] : i / (double)(n - 1);
        for (long i = 1; i < n; i++)
        {
            if (t > Stop(i)) continue;
            double a = Stop(i - 1), b = Stop(i);
            return Color.Lerp(colors[i - 1], colors[i], b <= a ? 1 : System.Math.Clamp((t - a) / (b - a), 0, 1));
        }
        return colors[n - 1];
    }
}

public sealed class Paint
{
    public Color Color = new(0xFF000000);
    public PaintingStyle Style = PaintingStyle.Fill;
    public double StrokeWidth;
    public StrokeCap StrokeCap = StrokeCap.Butt;
    public StrokeJoin StrokeJoin = StrokeJoin.Miter;
    public MaskFilter MaskFilter;
    public Shader Shader;
    public FilterQuality FilterQuality = FilterQuality.None;
    public bool IsAntiAlias = true;
    public Paint Copy() => (Paint)MemberwiseClone();
}

/// <summary>Un trazo: tramos ya partidos en puntos.</summary>
public class Path
{
    public sealed class Contour { public readonly List<(double X, double Y)> Points = []; public bool Closed; }
    public readonly List<Contour> Contours = [];
    public PathFillType FillType = PathFillType.NonZero;
    Contour _now;
    double _x, _y;

    public void MoveTo(double x, double y)
    {
        Contours.Add(_now = new Contour());
        _now.Points.Add((_x = x, _y = y));
    }

    void Need() { if (_now == null) MoveTo(_x, _y); }

    public void LineTo(double x, double y)
    {
        Need();
        _now.Points.Add((_x = x, _y = y));
    }

    public void CubicTo(double x1, double y1, double x2, double y2, double x3, double y3)
    {
        Need();
        double x0 = _x, y0 = _y;
        var n = Steps(System.Math.Abs(x1 - x0) + System.Math.Abs(y1 - y0) + System.Math.Abs(x2 - x1) + System.Math.Abs(y2 - y1) + System.Math.Abs(x3 - x2) + System.Math.Abs(y3 - y2));
        for (var i = 1; i <= n; i++)
        {
            double t = i / (double)n, u = 1 - t;
            LineTo(u * u * u * x0 + 3 * u * u * t * x1 + 3 * u * t * t * x2 + t * t * t * x3,
                u * u * u * y0 + 3 * u * u * t * y1 + 3 * u * t * t * y2 + t * t * t * y3);
        }
    }

    public void QuadraticBezierTo(double x1, double y1, double x2, double y2)
    {
        Need();
        CubicTo(_x + (x1 - _x) * 2 / 3, _y + (y1 - _y) * 2 / 3, x2 + (x1 - x2) * 2 / 3, y2 + (y1 - y2) * 2 / 3, x2, y2);
    }

    static int Steps(double length) => (int)System.Math.Clamp(System.Math.Sqrt(length) * 2.5, 6, 48);

    public void Close()
    {
        if (_now == null) return;
        _now.Closed = true;
        (_x, _y) = _now.Points[0];
        _now = null;
    }

    public void AddOval(Rect o)
    {
        var c = new Contour { Closed = true };
        var n = Steps((o.Width + o.Height) * 1.6);
        for (var i = 0; i < n; i++)
        {
            var a = i * 2 * System.Math.PI / n;
            c.Points.Add((o.Center.Dx + System.Math.Cos(a) * o.Width / 2, o.Center.Dy + System.Math.Sin(a) * o.Height / 2));
        }
        Contours.Add(c);
    }

    public void AddRect(Rect r)
    {
        var c = new Contour { Closed = true };
        c.Points.AddRange([(r.Left, r.Top), (r.Right, r.Top), (r.Right, r.Bottom), (r.Left, r.Bottom)]);
        Contours.Add(c);
    }

    public void AddPolygon(DartList<Offset> points, bool close)
    {
        var c = new Contour { Closed = close };
        foreach (var p in points) c.Points.Add((p.Dx, p.Dy));
        Contours.Add(c);
    }
}

// ── El lienzo ──────────────────────────────────────────────────────────

/// <summary>Una cosa que se pidió dibujar.</summary>
public abstract record Trace
{
    public sealed record Save : Trace;
    public sealed record Restore : Trace;
    /// <summary>Mueve lo que sigue: x' = A·x + C·y + X, y' = B·x + D·y + Y.</summary>
    public sealed record Move(double A, double B, double C, double D, double X, double Y) : Trace;
    public sealed record ClipBox(Rect Area, double Corner) : Trace;
    public sealed record ClipShape(Path Form) : Trace;
    /// <summary>Todo lo que sigue hasta su cierre, a esta opacidad.</summary>
    public sealed record Fade(double Alpha) : Trace;
    public sealed record Box(Rect Area, double Corner, Paint Paint) : Trace;
    public sealed record Oval(Offset Center, double Radius, Paint Paint) : Trace;
    public sealed record Line(Offset A, Offset B, Paint Paint) : Trace;
    public sealed record Shape(Path Path, Paint Paint) : Trace;
    public sealed record Picture_(Image Image, Rect Source, Rect Target, Paint Paint) : Trace;
    public sealed record Words(TextLayout Layout, Offset At) : Trace;
    /// <summary>Una caja con relleno, borde y sombra de una vez.</summary>
    public sealed record Panel(Rect Area, BoxDecoration Look) : Trace;
    /// <summary>Otra parte de la pantalla, que guarda su propio dibujo.</summary>
    public sealed record Part(Layer Layer) : Trace;
    /// <summary>Aquí se ve el mundo: tapa todo lo dibujado antes.</summary>
    public sealed record World : Trace;
}

/// <summary>Un dibujo que se guarda y solo se rehace si cambia.</summary>
public sealed class Layer
{
    public List<Trace> Traces = [];
    public int Version;
    public object Drawn;
}

public class PictureRecorder
{
    internal readonly List<Trace> Traces = [];
    public Picture EndRecording() => new(Traces);
}

public class Picture(List<Trace> traces)
{
    public readonly List<Trace> Traces = traces;
    public Task<Image> ToImage(long width, long height) => PaintEngine.Active.Render(this, (int)width, (int)height);
}

public class Canvas
{
    public readonly List<Trace> Traces;
    public Canvas(PictureRecorder recorder, Rect cullRect = null) => Traces = recorder.Traces;
    public Canvas(List<Trace> traces) => Traces = traces;

    void Put(Trace t) => Traces.Add(t);
    public void ShowWorld() => Put(new Trace.World());
    public void Save() => Put(new Trace.Save());
    public void Restore() => Put(new Trace.Restore());
    public void SaveLayer(Rect bounds, Paint paint) { Save(); Put(new Trace.Fade(paint.Color.A)); }
    public void Translate(double dx, double dy) => Put(new Trace.Move(1, 0, 0, 1, dx, dy));
    public void Scale(double sx, double? sy = null) => Put(new Trace.Move(sx, 0, 0, sy ?? sx, 0, 0));
    public void Rotate(double radians)
    {
        double c = System.Math.Cos(radians), s = System.Math.Sin(radians);
        Put(new Trace.Move(c, s, -s, c, 0, 0));
    }
    public void ClipRect(Rect rect, object clipOp = null, bool doAntiAlias = true) => Put(new Trace.ClipBox(rect, 0));
    public void ClipRRect(RRect rrect, bool doAntiAlias = true) => Put(new Trace.ClipBox(rrect.OuterRect, rrect.Corner));
    public void ClipPath(Path path, bool doAntiAlias = true) => Put(new Trace.ClipShape(path));

    public void DrawRect(Rect rect, Paint paint) => Put(new Trace.Box(rect, 0, paint.Copy()));
    public void DrawRRect(RRect rrect, Paint paint) => Put(new Trace.Box(rrect.OuterRect, rrect.Corner, paint.Copy()));
    public void DrawCircle(Offset c, double radius, Paint paint) => Put(new Trace.Oval(c, radius, paint.Copy()));
    public void DrawLine(Offset p1, Offset p2, Paint paint) => Put(new Trace.Line(p1, p2, paint.Copy()));
    public void DrawPath(Path path, Paint paint) => Put(new Trace.Shape(path, paint.Copy()));
    public void DrawPicture(Picture picture) { Save(); Traces.AddRange(picture.Traces); Restore(); }
    public void DrawImage(Image image, Offset offset, Paint paint) =>
        DrawImageRect(image, new Rect(0, 0, image.Width, image.Height), new Rect(offset.Dx, offset.Dy, offset.Dx + image.Width, offset.Dy + image.Height), paint);
    public void DrawImageRect(Image image, Rect src, Rect dst, Paint paint) => Put(new Trace.Picture_(image, src, dst, paint.Copy()));

    public void DrawArc(Rect rect, double startAngle, double sweepAngle, bool useCenter, Paint paint)
    {
        var p = new Path();
        var c = rect.Center;
        if (useCenter) p.MoveTo(c.Dx, c.Dy);
        var n = System.Math.Max(2, (int)(System.Math.Abs(sweepAngle) / (2 * System.Math.PI) * System.Math.Clamp(rect.Width * 1.5, 24, 96)));
        for (var i = 0; i <= n; i++)
        {
            var a = startAngle + sweepAngle * i / n;
            double x = c.Dx + System.Math.Cos(a) * rect.Width / 2, y = c.Dy + System.Math.Sin(a) * rect.Height / 2;
            if (i == 0 && !useCenter) p.MoveTo(x, y); else p.LineTo(x, y);
        }
        if (useCenter) p.Close();
        DrawPath(p, paint);
    }

    // Lo que usa el marco (no el juego).
    public void Panel(Rect area, BoxDecoration look) => Put(new Trace.Panel(area, look));
    public void Part(Layer layer) => Put(new Trace.Part(layer));
    public void Fade(double alpha) => Put(new Trace.Fade(alpha));
    public void Words(TextLayout l, Offset at) => Put(new Trace.Words(l, at));
}

public sealed class ImageByteFormat(string n, long i) : DartEnum(n, i)
{ public static readonly ImageByteFormat RawRgba = new("rawRgba", 0), Png = new("png", 3); }

/// <summary>Una imagen ya en memoria (4 bytes por punto).</summary>
/// <summary>Las funciones sueltas de imágenes.</summary>
public static class UiLib
{
    public static void DecodeImageFromPixels(byte[] pixels, long width, long height, Motor.PixelFormat format, System.Action<Image> callback) =>
        callback(new Image((int)width, (int)height, pixels));
}

public class Image(int width, int height, byte[] pixels)
{
    public readonly long Width = width, Height = height;
    public readonly byte[] Pixels = pixels;
    public System.IDisposable Drawn;
    public void Dispose() { Drawn?.Dispose(); Drawn = null; }
    public Task<DartByteData> ToByteData(ImageByteFormat format = null) =>
        Task.FromResult(DartByteData.SublistView(format == ImageByteFormat.Png ? PaintEngine.Active.Png(this) : Pixels));
}

// ── Texto ──────────────────────────────────────────────────────────────

public sealed class FontWeight(string n, long i, int value) : DartEnum(n, i)
{
    public readonly int Value = value;
    public static readonly FontWeight W400 = new("w400", 3, 400), W500 = new("w500", 4, 500), W600 = new("w600", 5, 600),
        W700 = new("w700", 6, 700), W800 = new("w800", 7, 800), W900 = new("w900", 8, 900), Normal = W400, Bold = W700;
}
public sealed class FontStyle(string n, long i) : DartEnum(n, i)
{ public static readonly FontStyle Normal = new("normal", 0), Italic = new("italic", 1); }
public class FontFeature
{
    public struct CtorTabularFigures { }
    public FontFeature(CtorTabularFigures _) { }
}
public sealed class TextAlign(string n, long i) : DartEnum(n, i)
{
    public static readonly TextAlign Left = new("left", 0), Right = new("right", 1), Center = new("center", 2),
        Justify = new("justify", 3), Start = new("start", 4), End = new("end", 5);
}
public sealed class TextBaseline(string n, long i) : DartEnum(n, i)
{ public static readonly TextBaseline Alphabetic = new("alphabetic", 0); }
public sealed class TextDirection(string n, long i) : DartEnum(n, i)
{ public static readonly TextDirection Rtl = new("rtl", 0), Ltr = new("ltr", 1); }
public sealed class TextOverflow(string n, long i) : DartEnum(n, i)
{ public static readonly TextOverflow Clip = new("clip", 0), Fade = new("fade", 1), Ellipsis = new("ellipsis", 2), Visible = new("visible", 3); }

public class Shadow(Color color = null, Offset offset = null, double blurRadius = 0)
{
    public readonly Color Color = color ?? new Color(0xFF000000);
    public readonly Offset Offset = offset ?? Offset.Zero;
    public readonly double BlurRadius = blurRadius;

    /// <summary>Si dos listas de sombras se ven igual.</summary>
    internal static bool Same<T>(DartList<T> a, DartList<T> b) where T : Shadow
    {
        if (ReferenceEquals(a, b)) return true;
        if (a == null || b == null || a.Length != b.Length) return false;
        for (var i = 0; i < a.Length; i++)
        {
            Shadow x = a[i], y = b[i];
            if (x.Color != y.Color || x.Offset != y.Offset || x.BlurRadius != y.BlurRadius ||
                (x as BoxShadow)?.SpreadRadius != (y as BoxShadow)?.SpreadRadius) return false;
        }
        return true;
    }
}

public class TextStyle(
    bool inherit = true, Color color = null, Color backgroundColor = null, double? fontSize = null,
    FontWeight fontWeight = null, FontStyle fontStyle = null, double? letterSpacing = null, double? height = null,
    DartList<Shadow> shadows = null, DartList<FontFeature> fontFeatures = null, string fontFamily = null)
{
    public readonly bool Inherit = inherit;
    public readonly Color Color = color, BackgroundColor = backgroundColor;
    public readonly double? FontSize = fontSize, LetterSpacing = letterSpacing, Height = height;
    public readonly FontWeight FontWeight = fontWeight;
    public readonly FontStyle FontStyle = fontStyle;
    public readonly DartList<Shadow> Shadows = shadows;
    public readonly DartList<FontFeature> FontFeatures = fontFeatures;
    public readonly string FontFamily = fontFamily;

    public TextStyle CopyWith(
        bool? inherit = null, Color color = null, Color backgroundColor = null, double? fontSize = null,
        FontWeight fontWeight = null, FontStyle fontStyle = null, double? letterSpacing = null, double? height = null,
        DartList<Shadow> shadows = null, DartList<FontFeature> fontFeatures = null, string fontFamily = null) =>
        new(inherit ?? Inherit, color ?? Color, backgroundColor ?? BackgroundColor, fontSize ?? FontSize,
            fontWeight ?? FontWeight, fontStyle ?? FontStyle, letterSpacing ?? LetterSpacing, height ?? Height,
            shadows ?? Shadows, fontFeatures ?? FontFeatures, fontFamily ?? FontFamily);

    /// <summary>Este estilo con lo que diga [o] encima.</summary>
    public TextStyle Merge(TextStyle o) => o == null ? this : !o.Inherit ? o : CopyWith(
        null, o.Color, o.BackgroundColor, o.FontSize, o.FontWeight, o.FontStyle, o.LetterSpacing, o.Height,
        o.Shadows, o.FontFeatures, o.FontFamily);
}

public abstract class InlineSpan;
public class TextSpan(string text = null, DartList<InlineSpan> children = null, TextStyle style = null) : InlineSpan
{
    public readonly string Text = text;
    public readonly DartList<InlineSpan> Children = children;
    public readonly TextStyle Style = style;

    /// <summary>Los pedazos seguidos, cada uno con su estilo completo.</summary>
    public void Flatten(TextStyle from, List<(string, TextStyle)> into)
    {
        var s = from.Merge(Style);
        if (!string.IsNullOrEmpty(Text)) into.Add((Text, s));
        if (Children != null) foreach (var c in Children) (c as TextSpan)?.Flatten(s, into);
    }
}

/// <summary>Un texto ya acomodado en renglones.</summary>
public abstract class TextLayout
{
    public double Width, Height;
    /// <summary>De arriba al pie del primer renglón.</summary>
    public double Baseline;
    /// <summary>Lo que mide en un solo renglón, y su palabra más ancha.</summary>
    public double MaxIntrinsic, MinIntrinsic;
    /// <summary>Dónde queda, a lo ancho, la letra número [index].</summary>
    public abstract double XOf(int index);
}

/// <summary>Lo que necesita la interfaz de quien dibuja de verdad.</summary>
public abstract class PaintEngine
{
    public static PaintEngine Active = new PlainEngine();
    public abstract TextLayout Layout(List<(string Text, TextStyle Style)> runs, double maxWidth, int maxLines, TextAlign align, bool ellipsis);
    public abstract Task<Image> Render(Picture picture, int width, int height);
    public abstract byte[] Png(Image image);
}

/// <summary>
/// Sin pantalla (las pruebas): los textos miden a ojo, media letra de ancho
/// por letra.
/// </summary>
sealed class PlainEngine : PaintEngine
{
    sealed class L : TextLayout { public double Each; public override double XOf(int i) => i * Each; }
    public override TextLayout Layout(List<(string Text, TextStyle Style)> runs, double maxWidth, int maxLines, TextAlign align, bool ellipsis)
    {
        double w = 0, size = 14, k = 1.17;
        var n = 0;
        foreach (var (t, s) in runs)
        {
            size = System.Math.Max(s.FontSize ?? 14, size);
            k = s.Height ?? k;
            w += t.Length * (s.FontSize ?? 14) * 0.5;
            n += t.Length;
        }
        var lines = double.IsInfinity(maxWidth) || maxWidth <= 0 ? 1 : System.Math.Max(1, (int)System.Math.Ceiling(w / maxWidth));
        if (maxLines > 0) lines = System.Math.Min(lines, maxLines);
        return new L { Width = System.Math.Min(w, maxWidth), Height = lines * size * k, Baseline = size * 0.9, MaxIntrinsic = w, MinIntrinsic = size * 3, Each = n > 0 ? w / n : 0 };
    }
    public override Task<Image> Render(Picture picture, int width, int height) => Task.FromResult(new Image(width, height, new byte[width * height * 4]));
    public override byte[] Png(Image image) => [];
}

public class TextPainter(
    InlineSpan text = null, TextAlign textAlign = null, TextDirection textDirection = null, long? maxLines = null, string ellipsis = null)
{
    public InlineSpan Text = text;
    TextLayout _l;
    public double Width => _l.Width;
    public double Height => _l.Height;
    public Size Size => new(_l.Width, _l.Height);
    static readonly TextStyle Plain = new(color: new Color(0xFFFFFFFF), fontSize: 14);
    public void Layout(double minWidth = 0, double maxWidth = double.PositiveInfinity)
    {
        var runs = new List<(string, TextStyle)>();
        ((TextSpan)Text).Flatten(Plain, runs);
        _l = PaintEngine.Active.Layout(runs, maxWidth, (int)(maxLines ?? 0), textAlign ?? TextAlign.Start, ellipsis != null);
    }
    public void Paint(Canvas canvas, Offset offset) => canvas.Words(_l, offset);
    public void Dispose() { }
}

// ── Cajas decoradas ────────────────────────────────────────────────────

public class BorderSide(Color color = null, double width = 1)
{
    public readonly Color Color = color ?? new Color(0xFF000000);
    public readonly double Width = width;
    public static readonly BorderSide None = new(new Color(0), 0);
}
public abstract class BoxBorder;
public class Border(BorderSide top = null, BorderSide right = null, BorderSide bottom = null, BorderSide left = null) : BoxBorder
{
    public readonly BorderSide Top = top ?? BorderSide.None, Right = right ?? BorderSide.None,
        Bottom = bottom ?? BorderSide.None, Left = left ?? BorderSide.None;
    public static Border All(Color color = null, double width = 1)
    {
        var s = new BorderSide(color, width);
        return new(s, s, s, s);
    }
    public static Border Lerp(Border a, Border b, double t)
    {
        static BorderSide S(BorderSide x, BorderSide y, double t) =>
            new(Color.Lerp(x?.Color, y?.Color, t), (x?.Width ?? 0) + ((y?.Width ?? 0) - (x?.Width ?? 0)) * t);
        if (a == null && b == null) return null;
        return new(S(a?.Top, b?.Top, t), S(a?.Right, b?.Right, t), S(a?.Bottom, b?.Bottom, t), S(a?.Left, b?.Left, t));
    }
}
public sealed class BoxShape(string n, long i) : DartEnum(n, i)
{ public static readonly BoxShape Rectangle = new("rectangle", 0), Circle = new("circle", 1); }
public class BoxShadow(Color color = null, Offset offset = null, double blurRadius = 0, double spreadRadius = 0)
    : Shadow(color, offset, blurRadius) { public readonly double SpreadRadius = spreadRadius; }

public abstract class PaintGradient(DartList<Color> colors, DartList<double> stops)
{
    public readonly DartList<Color> Colors = colors;
    public readonly DartList<double> Stops = stops;
    public abstract Shader CreateShader(Rect rect, TextDirection textDirection = null);
}
public class LinearGradient(DartList<Color> colors, AlignmentGeometry begin = null, AlignmentGeometry end = null, DartList<double> stops = null)
    : PaintGradient(colors, stops)
{
    public override Shader CreateShader(Rect rect, TextDirection textDirection = null) =>
        new Gradient(default(Gradient.CtorLinear), (begin ?? Alignment.CenterLeft).At(rect), (end ?? Alignment.CenterRight).At(rect), Colors, Stops);
}
public class RadialGradient(DartList<Color> colors, AlignmentGeometry center = null, double radius = 0.5, DartList<double> stops = null)
    : PaintGradient(colors, stops)
{
    public override Shader CreateShader(Rect rect, TextDirection textDirection = null) =>
        new Gradient(default(Gradient.CtorRadial), (center ?? Alignment.Center).At(rect), radius * rect.ShortestSide, Colors, Stops);
}

public abstract class Decoration;
public class BoxDecoration(
    Color color = null, BoxBorder border = null, BorderRadiusGeometry borderRadius = null,
    DartList<BoxShadow> boxShadow = null, PaintGradient gradient = null, BoxShape shape = null) : Decoration
{
    public readonly Color Color = color;
    public readonly Border Border = (Border)border;
    public readonly BorderRadiusGeometry BorderRadius = borderRadius;
    public readonly DartList<BoxShadow> BoxShadow = boxShadow;
    public readonly PaintGradient Gradient = gradient;
    public readonly BoxShape Shape = shape ?? BoxShape.Rectangle;
    /// <summary>Si se ven igual: al rehacer una pieza suele venir otra idéntica.</summary>
    internal bool SameAs(BoxDecoration o)
    {
        if (ReferenceEquals(this, o)) return true;
        return o != null && Color == o.Color && BorderRadius == o.BorderRadius && Shape == o.Shape && ReferenceEquals(Gradient, o.Gradient)
            && Shadow.Same(BoxShadow, o.BoxShadow) && (ReferenceEquals(Border, o.Border) || Border != null && o.Border != null
                && Side(Border.Top, o.Border.Top) && Side(Border.Right, o.Border.Right) && Side(Border.Bottom, o.Border.Bottom) && Side(Border.Left, o.Border.Left));
        static bool Side(BorderSide a, BorderSide b) => a.Width == b.Width && a.Color == b.Color;
    }

    public double CornerOf(Rect r) => Shape == BoxShape.Circle ? r.ShortestSide / 2 : BorderRadius?.Corner ?? 0;

    public static BoxDecoration Lerp(BoxDecoration a, BoxDecoration b, double t) => a == null || b == null ? b : new(
        a.Color is null && b.Color is null ? null : Color.Lerp(a.Color, b.Color, t), Border.Lerp(a.Border, b.Border, t),
        a.BorderRadius == null && b.BorderRadius == null ? null : new BorderRadiusGeometry(
            (a.BorderRadius?.Corner ?? 0) + ((b.BorderRadius?.Corner ?? 0) - (a.BorderRadius?.Corner ?? 0)) * t),
        t < 0.5 ? a.BoxShadow : b.BoxShadow, t < 0.5 ? a.Gradient : b.Gradient, b.Shape);
}

public abstract class ShapeBorder;
public abstract class OutlinedBorder(BorderSide side, BorderRadiusGeometry radius) : ShapeBorder
{
    public readonly BorderSide Side = side ?? BorderSide.None;
    public readonly BorderRadiusGeometry BorderRadius = radius ?? Interfaz.BorderRadius.Zero;
}
public class RoundedRectangleBorder(BorderSide side = null, BorderRadiusGeometry borderRadius = null) : OutlinedBorder(side, borderRadius);
