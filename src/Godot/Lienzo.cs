#nullable disable
namespace Worldloom.Dibujo;

using Godot;
using RS = Godot.RenderingServer;
using Color = Worldloom.Interfaz.Color;
using Gradient = Worldloom.Interfaz.Gradient;
using Image = Worldloom.Interfaz.Image;
using Layer = Worldloom.Interfaz.Layer;

/// <summary>
/// Dibuja la interfaz: pasa a Godot lo que cada parte de la pantalla anotó
/// en su `Layer`, y solo lo repite cuando esa parte cambió.
/// </summary>
public sealed class Lienzo
{
    /// <summary>Lo de una parte que está en Godot.</summary>
    sealed class Parte
    {
        public Rid Root = RS.CanvasItemCreate();
        public readonly List<Rid> Items = [];
        public List<Layer> Parts = [];
        public readonly List<object> Keep = [];
        /// <summary>Tinta, partes y la ventana al mundo (null), en su orden.</summary>
        public readonly List<object> Order = [];
        public int Version = -1;
        /// <summary>Dónde está en la pantalla, en píxeles.</summary>
        public Transform2D Place = Transform2D.Identity;
        static readonly System.Collections.Concurrent.ConcurrentQueue<Rid> _gone = new();
        ~Parte() { foreach (var r in Items) _gone.Enqueue(r); _gone.Enqueue(Root); }
        public static void Sweep() { while (_gone.TryDequeue(out var r)) RS.FreeRid(r); }
    }

    readonly Rid _canvas;
    Layer _top;
    public Lienzo(Rid canvas) => _canvas = canvas;

    public void Draw(Layer top, double ratio)
    {
        Parte.Sweep();
        if (top == null) return;
        var p = Of(top);
        if (_top != top)
        {
            if (_top?.Drawn is Parte old) RS.CanvasItemSetParent(old.Root, default);
            _top = top;
            RS.CanvasItemSetParent(p.Root, _canvas);
        }
        RS.CanvasItemSetTransform(p.Root, p.Place = new Transform2D(0, Vector2.One * (float)ratio, 0, Vector2.Zero));
        _changed = false;
        Visit(top, ratio);
        if (_changed) Uncover(top);
    }

    static bool _changed;

    /// <summary>
    /// Lo que se dibujó antes que el mundo queda detrás de él: se esconde.
    /// Recorre las piezas en el orden en que se dibujan.
    /// </summary>
    static void Uncover(Layer top)
    {
        var order = new List<Rid>();
        var world = -1;
        void Walk(Layer l)
        {
            var p = Of(l);
            foreach (var x in p.Order)
            {
                if (x is Rid r) order.Add(r);
                else if (x is Layer k) Walk(k);
                else world = order.Count;
            }
        }
        Walk(top);
        for (var i = 0; i < order.Count; i++) RS.CanvasItemSetVisible(order[i], i >= world);
    }

    static Parte Of(Layer l) => (Parte)(l.Drawn ??= new Parte());

    static void Visit(Layer l, double ratio)
    {
        var p = Of(l);
        if (p.Version != l.Version)
        {
            p.Version = l.Version;
            foreach (var r in p.Items) RS.FreeRid(r);
            p.Items.Clear();
            p.Keep.Clear();
            p.Order.Clear();
            _changed = true;
            RS.CanvasItemClear(p.Root);
            var old = p.Parts;
            p.Parts = [];
            new Pluma(p.Root, p.Items, p.Keep, p.Parts, p.Order, ratio, p.Place).Play(l.Traces);
            foreach (var k in old) if (!p.Parts.Contains(k) && k.Drawn is Parte q) RS.CanvasItemSetParent(q.Root, default);
        }
        foreach (var k in p.Parts) Visit(k, ratio);
    }

    /// <summary>Cuelga la parte [l] de [parent].</summary>
    internal static void Hang(Layer l, Rid parent, Transform2D at, int index, Transform2D place)
    {
        var p = Of(l);
        p.Place = place;
        RS.CanvasItemSetParent(p.Root, parent);
        RS.CanvasItemSetTransform(p.Root, at);
        RS.CanvasItemSetDrawIndex(p.Root, index);
    }
}

/// <summary>Repite una lista de trazos sobre piezas de lienzo de Godot.</summary>
sealed class Pluma(Rid root, List<Rid> items, List<object> keep, List<Layer> parts, List<object> order, double ratio, Transform2D place)
{
    // Lo que recorta o apaga es un grupo: lo que sigue cuelga de él.
    struct Estado { public Rid Group; public Transform2D At, Place; }
    Estado _now = new() { Group = root, At = Transform2D.Identity, Place = place };
    readonly Stack<Estado> _saved = new();
    /// <summary>La pieza donde se está dibujando (cambia al entrar o salir de un grupo).</summary>
    Rid _ink;
    Rid _inkGroup;
    Transform2D _inkAt;
    int _index;

    Rid NewItem(Rid parent)
    {
        var i = RS.CanvasItemCreate();
        RS.CanvasItemSetParent(i, parent);
        RS.CanvasItemSetDrawIndex(i, _index++);
        items.Add(i);
        return i;
    }

    Rid Ink()
    {
        if (!_ink.IsValid || _inkGroup != _now.Group)
        {
            _ink = NewItem(_now.Group);
            order.Add(_ink);
            _inkGroup = _now.Group;
            _inkAt = Transform2D.Identity;
        }
        if (_inkAt != _now.At) RS.CanvasItemAddSetTransform(_ink, _inkAt = _now.At);
        return _ink;
    }

    Rid Group()
    {
        var g = NewItem(_now.Group);
        RS.CanvasItemSetTransform(g, _now.At);
        _now = new() { Group = g, At = Transform2D.Identity, Place = _now.Place * _now.At };
        _ink = default;
        return g;
    }

    static Vector2 V(Offset o) => new((float)o.Dx, (float)o.Dy);
    static Rect2 R(Worldloom.Interfaz.Rect r) => new((float)r.Left, (float)r.Top, (float)r.Width, (float)r.Height);
    static Godot.Color C(Color c) => new((float)c.R, (float)c.G, (float)c.B, (float)c.A);

    public void Play(List<Trace> traces)
    {
        foreach (var t in traces)
        {
            switch (t)
            {
                case Trace.Save: _saved.Push(_now); break;
                case Trace.World: order.Add(null); _ink = default; break;
                case Trace.Restore: if (_saved.Count > 0) _now = _saved.Pop(); break;
                case Trace.Move m:
                    _now.At *= new Transform2D(new Vector2((float)m.A, (float)m.B), new Vector2((float)m.C, (float)m.D), new Vector2((float)m.X, (float)m.Y));
                    break;
                case Trace.ClipBox c:
                {
                    var g = Group();
                    if (c.Corner > 10)
                    {
                        // Las esquinas muy redondas recortan con su forma.
                        RS.CanvasItemSetCanvasGroupMode(g, RS.CanvasGroupMode.ClipOnly, 0, true);
                        Panel(g, c.Area, c.Corner, Colors.White);
                    }
                    else
                    {
                        RS.CanvasItemSetCustomRect(g, true, R(c.Area));
                        RS.CanvasItemSetClip(g, true);
                    }
                    break;
                }
                case Trace.ClipShape c:
                {
                    var g = Group();
                    RS.CanvasItemSetCanvasGroupMode(g, RS.CanvasGroupMode.ClipOnly, 0, true);
                    Fill(g, c.Form, new Paint { Color = new Color(0xFFFFFFFF) });
                    break;
                }
                case Trace.Fade f: RS.CanvasItemSetModulate(Group(), new Godot.Color(1, 1, 1, (float)f.Alpha)); break;
                case Trace.Box b: Box(b.Area, b.Corner, b.Paint); break;
                case Trace.Oval o: Oval(o); break;
                case Trace.Line l: Stroke([V(l.A), V(l.B)], false, l.Paint); break;
                case Trace.Shape s:
                    if (s.Paint.Style == PaintingStyle.Fill) Fill(Ink(), s.Path, s.Paint);
                    else foreach (var c in s.Path.Contours) Stroke(Points(c), c.Closed, s.Paint);
                    break;
                case Trace.Picture_ i:
                {
                    var r = Tinta.Of(i.Image);
                    if (r.IsValid) RS.CanvasItemAddTextureRectRegion(Ink(), R(i.Target), r, R(i.Source), new Godot.Color(1, 1, 1, (float)i.Paint.Color.A));
                    keep.Add(i.Image);
                    break;
                }
                case Trace.Words w: ((Renglones)w.Layout).Draw(Ink(), _now.At, V(w.At), ratio, _now.Place); RS.CanvasItemAddSetTransform(_ink, _now.At); break;
                case Trace.Panel p: Look(p.Area, p.Look); break;
                case Trace.Part p:
                    parts.Add(p.Layer);
                    order.Add(p.Layer);
                    Lienzo.Hang(p.Layer, _now.Group, _now.At, _index++, _now.Place * _now.At);
                    _ink = default;
                    break;
            }
        }
    }

    // ── Cajas ──────────────────────────────────────────────────────────

    static void Panel(Rid to, Worldloom.Interfaz.Rect area, double corner, Godot.Color fill, Border border = null, float blur = 0, Vector2 shift = default, float spread = 0)
    {
        using var s = new StyleBoxFlat { BgColor = fill, DrawCenter = blur == 0 && fill.A > 0, AntiAliasing = true };
        var r = R(area);
        var c = (int)System.Math.Round(System.Math.Min(corner, System.Math.Min(r.Size.X, r.Size.Y) / 2));
        s.SetCornerRadiusAll(c);
        s.CornerDetail = System.Math.Clamp(c / 2, 4, 16);
        if (border != null)
        {
            s.BorderColor = C((border.Top.Width > 0 ? border.Top : border.Bottom.Width > 0 ? border.Bottom : border.Left.Width > 0 ? border.Left : border.Right).Color);
            s.BorderWidthTop = W(border.Top); s.BorderWidthBottom = W(border.Bottom); s.BorderWidthLeft = W(border.Left); s.BorderWidthRight = W(border.Right);
        }
        if (blur > 0)
        {
            (s.ShadowColor, s.ShadowSize, s.ShadowOffset) = (fill, System.Math.Max(1, (int)(blur + spread)), shift);
            s.DrawCenter = false;
        }
        s.Draw(to, r);
        static int W(BorderSide b) => b.Width <= 0 ? 0 : System.Math.Max(1, (int)System.Math.Round(b.Width));
    }

    void Look(Worldloom.Interfaz.Rect area, BoxDecoration d)
    {
        var corner = d.CornerOf(area);
        if (d.BoxShadow != null)
            foreach (var s in d.BoxShadow)
                if (s.BlurRadius <= 0) Panel(Ink(), area.Shift(s.Offset).Inflate(s.SpreadRadius), corner, C(s.Color));
                else Panel(Ink(), area, corner, C(s.Color), blur: (float)System.Math.Max(s.BlurRadius, 1), shift: V(s.Offset), spread: (float)s.SpreadRadius);
        if (d.Gradient != null) Shade(area, corner, (Gradient)d.Gradient.CreateShader(area), 1);
        else if (d.Color is not null && d.Color.A > 0)
        {
            if (corner <= 0) RS.CanvasItemAddRect(Ink(), R(area), C(d.Color));
            else Panel(Ink(), area, corner, C(d.Color));
        }
        if (d.Border != null) Panel(Ink(), area, corner, new Godot.Color(0, 0, 0, 0), d.Border);
    }

    void Box(Worldloom.Interfaz.Rect area, double corner, Paint p)
    {
        if (p.Style == PaintingStyle.Stroke)
        {
            var w = System.Math.Max(p.StrokeWidth, 1);
            Panel(Ink(), area.Inflate(w / 2), corner > 0 ? corner + w / 2 : 0, new Godot.Color(0, 0, 0, 0), Border.All(p.Color, w));
        }
        else if (p.Shader is Gradient g) Shade(area, corner, g, p.Color.A);
        else if (p.MaskFilter is { } m) Panel(Ink(), area, corner, C(p.Color), blur: (float)m.Sigma * 2);
        else if (corner > 0) Panel(Ink(), area, corner, C(p.Color));
        else RS.CanvasItemAddRect(Ink(), R(area), C(p.Color));
    }

    /// <summary>Una caja con degradado: se calcula en una imagen y se estira.</summary>
    void Shade(Worldloom.Interfaz.Rect area, double corner, Gradient g, double alpha)
    {
        if (area.Width <= 0 || area.Height <= 0) return;
        var k = System.Math.Min(ratio, (corner > 0 ? 512 : 128) / System.Math.Max(area.Width, area.Height));
        // Uno redondo puede venir en unidades chicas y agrandado por el lienzo
        // (el resplandor de la carga mide 2×2): con dos puntos salía un cuadro.
        if (g.Radius > 0) k = System.Math.Max(k, 96 / System.Math.Max(area.Width, area.Height));
        int w = System.Math.Max(2, (int)(area.Width * k)), h = System.Math.Max(2, (int)(area.Height * k));
        var key = Key(area, corner, g, alpha, w, h);
        if (!_shades.TryGetValue(key, out var i))
        {
            i = Shaded(area, corner, g, alpha, k, w, h);
            // Lo que cambia siempre no puede llenar la memoria.
            if ((_shadeBytes += w * h * 4) > 16 << 20) { _shades.Clear(); _shadeBytes = w * h * 4; }
            _shades[key] = i;
        }
        keep.Add(i);
        RS.CanvasItemAddTextureRectRegion(Ink(), R(area), Tinta.Of(i), new Rect2(0, 0, w, h));
    }

    // Los degradados ya calculados: el mismo se pide una y otra vez.
    static readonly Dictionary<string, Image> _shades = [];
    static int _shadeBytes;

    /// <summary>Todo lo que decide cómo se ve un degradado, sin importar dónde está.</summary>
    static string Key(Worldloom.Interfaz.Rect area, double corner, Gradient g, double alpha, int w, int h)
    {
        var b = new System.Text.StringBuilder(160);
        void N(double x) => b.Append(System.Math.Round(x, 4).ToString(System.Globalization.CultureInfo.InvariantCulture)).Append(' ');
        N(w); N(h); N(area.Width); N(area.Height); N(corner); N(alpha); N(g.Radius);
        N(g.From.Dx - area.Left); N(g.From.Dy - area.Top);
        if (g.To is not null) { N(g.To.Dx - area.Left); N(g.To.Dy - area.Top); }
        b.Append('|');
        foreach (var c in g.Colors) { N(c.R); N(c.G); N(c.B); N(c.A); }
        b.Append('|');
        if (g.Stops != null) foreach (var t in g.Stops) N(t);
        return b.ToString();
    }

    static Image Shaded(Worldloom.Interfaz.Rect area, double corner, Gradient g, double alpha, double k, int w, int h)
    {
        var px = new byte[w * h * 4];
        for (var y = 0; y < h; y++)
            for (var x = 0; x < w; x++)
            {
                double u = (x + 0.5) / w * area.Width, v = (y + 0.5) / h * area.Height;
                var c = g.At(area.Left + u, area.Top + v);
                var a = c.A * alpha;
                if (corner > 0)
                {
                    double qx = System.Math.Abs(u - area.Width / 2) - area.Width / 2 + corner, qy = System.Math.Abs(v - area.Height / 2) - area.Height / 2 + corner;
                    var d = System.Math.Sqrt(System.Math.Pow(System.Math.Max(qx, 0), 2) + System.Math.Pow(System.Math.Max(qy, 0), 2)) + System.Math.Min(System.Math.Max(qx, qy), 0) - corner;
                    a *= System.Math.Clamp(0.5 - d * k, 0, 1);
                }
                var o = (y * w + x) * 4;
                (px[o], px[o + 1], px[o + 2], px[o + 3]) = (B(c.R), B(c.G), B(c.B), B(a));
            }
        return new Image(w, h, px);
        static byte B(double x) => (byte)System.Math.Clamp(x * 255 + 0.5, 0, 255);
    }

    void Oval(Trace.Oval o)
    {
        var p = o.Paint;
        if (o.Radius <= 0) return;
        if (p.Style == PaintingStyle.Stroke)
        {
            var n = System.Math.Clamp((int)(System.Math.Sqrt(o.Radius * ratio) * 9), 16, 128);
            var pts = new Vector2[n];
            for (var i = 0; i < n; i++) pts[i] = V(o.Center) + Vector2.FromAngle(i * System.MathF.Tau / n) * (float)o.Radius;
            Stroke(pts, true, p);
        }
        else if (p.Shader is Gradient || p.MaskFilter != null)
        {
            var soft = p.MaskFilter?.Sigma * 2 ?? 0;
            var r = o.Radius + soft;
            var g = p.Shader as Gradient ?? new Gradient(default(Gradient.CtorRadial), o.Center, r,
                [p.Color, p.Color, p.Color.WithValues(alpha: 0)], [0, System.Math.Max(0, (o.Radius - soft) / r), 1]);
            Shade(new(o.Center.Dx - r, o.Center.Dy - r, o.Center.Dx + r, o.Center.Dy + r), r, g, p.Shader != null ? p.Color.A : 1);
        }
        else RS.CanvasItemAddCircle(Ink(), V(o.Center), (float)o.Radius, C(p.Color), true);
    }

    // ── Trazos ─────────────────────────────────────────────────────────

    static Vector2[] Points(Worldloom.Interfaz.Path.Contour c)
    {
        var l = new List<Vector2>(c.Points.Count);
        foreach (var (x, y) in c.Points)
        {
            var v = new Vector2((float)x, (float)y);
            if (l.Count == 0 || !l[^1].IsEqualApprox(v)) l.Add(v);
        }
        if (c.Closed && l.Count > 2 && l[0].IsEqualApprox(l[^1])) l.RemoveAt(l.Count - 1);
        return [.. l];
    }

    void Stroke(Vector2[] p, bool closed, Paint paint)
    {
        if (p.Length < 2) return;
        var w = (float)System.Math.Max(paint.StrokeWidth, 1 / ratio);
        var color = paint.Shader is Gradient ? Colors.White : C(paint.Color);
        var ends = p;
        if (closed) p = [.. p, p[0], p[1]];
        var colors = new Godot.Color[p.Length];
        for (var i = 0; i < p.Length; i++) colors[i] = paint.Shader is Gradient g ? C(g.At(p[i].X, p[i].Y)) : color;
        RS.CanvasItemAddPolyline(Ink(), p, colors, w, true);
        if (closed || paint.StrokeCap != StrokeCap.Round || w < 2) return;
        RS.CanvasItemAddCircle(Ink(), ends[0], w / 2, colors[0], true);
        RS.CanvasItemAddCircle(Ink(), ends[^1], w / 2, colors[^1], true);
    }

    /// <summary>Los triángulos de un contorno sin entrantes (un disco), o null si los tiene.</summary>
    static int[] Fan(Vector2[] p)
    {
        int side = 0, turns = 0;
        for (var i = 0; i < p.Length; i++)
        {
            Vector2 a = p[i], b = p[(i + 1) % p.Length], c = p[(i + 2) % p.Length];
            var z = System.Math.Sign((b - a).Cross(c - b));
            if (z != 0 && side != 0 && z != side) return null;
            if (z != 0) side = z;
            // Una estrella gira siempre al mismo lado, pero da más de una vuelta.
            if (a.X <= b.X != b.X <= c.X) turns++;
        }
        if (side == 0 || turns > 2) return null;
        var t = new int[(p.Length - 2) * 3];
        for (var i = 0; i < p.Length - 2; i++) (t[i * 3], t[i * 3 + 1], t[i * 3 + 2]) = (0, i + 1, i + 2);
        return t;
    }

    static void Fill(Rid to, Worldloom.Interfaz.Path path, Paint paint)
    {
        var all = new List<Vector2[]>();
        foreach (var c in path.Contours) { var p = Points(c); if (p.Length > 2) all.Add(p); }
        // Un contorno dentro de otro, con par e impar, es un agujero.
        if (path.FillType == PathFillType.EvenOdd && all.Count == 2)
        {
            var hole = Geometry2D.IsPointInPolygon(all[1][0], all[0]) ? 1 : Geometry2D.IsPointInPolygon(all[0][0], all[1]) ? 0 : -1;
            if (hole >= 0) all = [Bridge(all[1 - hole], all[hole])];
        }
        foreach (var p in all)
        {
            var tris = paint.Shader is Gradient ? Geometry2D.TriangulatePolygon(p) : Fan(p) ?? Geometry2D.TriangulatePolygon(p);
            if (tris.Length == 0) continue;
            var colors = new Godot.Color[p.Length];
            for (var i = 0; i < p.Length; i++) colors[i] = paint.Shader is Gradient g ? C(g.At(p[i].X, p[i].Y)) : C(paint.Color);
            RS.CanvasItemAddTriangleArray(to, tris, p, colors);
        }
    }

    /// <summary>Une el agujero al borde por su punto más cercano: queda un solo contorno.</summary>
    static Vector2[] Bridge(Vector2[] outer, Vector2[] hole)
    {
        if (Geometry2D.IsPolygonClockwise(outer) == Geometry2D.IsPolygonClockwise(hole)) System.Array.Reverse(hole = (Vector2[])hole.Clone());
        int a = 0, b = 0;
        var best = float.MaxValue;
        for (var i = 0; i < outer.Length; i++)
            for (var j = 0; j < hole.Length; j++)
                if (outer[i].DistanceSquaredTo(hole[j]) is var d && d < best) (best, a, b) = (d, i, j);
        var r = new List<Vector2>();
        for (var i = 0; i <= outer.Length; i++) r.Add(outer[(a + i) % outer.Length]);
        for (var j = 0; j <= hole.Length; j++) r.Add(hole[(b + j) % hole.Length] + Vector2.One * 0.001f);
        return [.. r];
    }
}

/// <summary>Una imagen de la interfaz subida a la placa.</summary>
sealed class Tinta : EnPlaca
{
    public static Rid Of(Image i)
    {
        if (i.Drawn is Tinta t) return t.Rid;
        if (i.Pixels == null || i.Width == 0) return default;
        var img = Sueltas.Sent(Godot.Image.CreateFromData((int)i.Width, (int)i.Height, false, Godot.Image.Format.Rgba8, i.Pixels));
        i.Drawn = t = new Tinta { Rid = RS.Texture2DCreate(img) };
        return t.Rid;
    }
}

/// <summary>Un texto en renglones, listo para dibujar.</summary>
sealed class Renglones : TextLayout
{
    internal sealed class Pedazo { public string Text; public TextStyle Style; public float X, Y, Width; public int At; }
    internal readonly List<Pedazo> Bits = [];
    internal readonly List<(int At, float X)> Stops = [];
    public override double XOf(int index)
    {
        foreach (var (at, x) in Stops) if (at == index) return x;
        return Stops.Count > 0 ? Stops[^1].X : 0;
    }

    public void Draw(Rid to, Transform2D at, Vector2 from, double ratio, Transform2D place)
    {
        foreach (var b in Bits)
        {
            var f = Letras.Of(b.Style);
            var (px, k) = Letras.Size(b.Style, ratio);
            // La letra se dibuja al tamaño real de la pantalla: así no se ve borrosa.
            // Y empieza en un píxel entero, salvo que la interfaz se esté moviendo o girando.
            var spot = at * new Transform2D(0, Vector2.One * k, 0, from + new Vector2(b.X, b.Y));
            var whole = place * spot;
            if (whole.X.IsEqualApprox(Vector2.Right)) spot.Origin = place.AffineInverse() * whole.Origin.Round();
            RS.CanvasItemAddSetTransform(to, spot);
            if (b.Style.BackgroundColor is { A: > 0 } bg)
                RS.CanvasItemAddRect(to, new Rect2(0, -f.GetAscent(px), b.Width / k, f.GetHeight(px)), new((float)bg.R, (float)bg.G, (float)bg.B, (float)bg.A));
            if (b.Style.Shadows != null)
                foreach (var s in b.Style.Shadows)
                {
                    var c = new Godot.Color((float)s.Color.R, (float)s.Color.G, (float)s.Color.B, (float)s.Color.A);
                    var shift = new Vector2((float)s.Offset.Dx, (float)s.Offset.Dy) / k;
                    var wide = (int)System.Math.Round(s.BlurRadius / k);
                    if (wide > 2) Letras.Write(to, b.Style, shift, b.Text, px, k, c with { A = c.A * 0.08f }, wide);
                    if (wide > 0) Letras.Write(to, b.Style, shift, b.Text, px, k, c with { A = c.A * 0.18f }, (wide + 1) / 2);
                    Letras.Write(to, b.Style, shift, b.Text, px, k, wide > 2 ? c with { A = c.A * 0.4f } : c);
                }
            var ink = b.Style.Color;
            Letras.Write(to, b.Style, Vector2.Zero, b.Text, px, k, new((float)ink.R, (float)ink.G, (float)ink.B, (float)ink.A));
        }
    }
}

/// <summary>Las letras: Segoe UI, como siempre.</summary>
static class Letras
{
    static readonly Dictionary<string, Font> _fonts = [];
    static readonly Dictionary<(string, string, int), float> _widths = [];
    public static double Ratio = 1;

    static string Key(TextStyle s) => $"{s.FontFamily}|{s.FontWeight?.Value ?? 400}|{s.FontStyle == FontStyle.Italic}";

    public static Font Of(TextStyle s)
    {
        var key = Key(s);
        if (_fonts.TryGetValue(key, out var f)) return f;
        f = new SystemFont
        {
            FontNames = [s.FontFamily ?? "Segoe UI", "Segoe UI"], FontWeight = s.FontWeight?.Value ?? 400,
            FontItalic = s.FontStyle == FontStyle.Italic, SubpixelPositioning = TextServer.SubpixelPositioning.OneQuarter, Hinting = TextServer.Hinting.Light,
        };
        return _fonts[key] = f;
    }

    /// <summary>El tamaño en puntos de pantalla y cuánto vale cada uno en la interfaz.</summary>
    public static (int Px, float Each) Size(TextStyle s, double ratio)
    {
        var size = s.FontSize ?? 14;
        var px = System.Math.Max(1, (int)System.Math.Round(size * ratio));
        return (px, (float)(1 / ratio));
    }

    /// <summary>El aire entre letras, en píxeles (puede ser menos de uno).</summary>
    static float Gap(TextStyle s, float each) => (float)(s.LetterSpacing ?? 0) / each;
    static int Count(string t) { var n = 0; foreach (var _ in t.EnumerateRunes()) n++; return n; }

    /// <summary>
    /// Escribe [t]. Con aire entre letras va letra por letra, cada una en su
    /// cuarto de píxel, como en Flutter.
    /// </summary>
    public static void Write(Rid to, TextStyle s, Vector2 at, string t, int px, float each, Godot.Color c, int outline = 0)
    {
        var f = Of(s);
        var gap = Gap(s, each);
        if (System.Math.Abs(gap) < 0.01f) { One(at, t); return; }
        var n = 0;
        foreach (var r in t.EnumerateRunes())
        {
            var end = n + r.Utf16SequenceLength;
            if (r.Value != ' ')
            {
                var x = n == 0 ? 0 : f.GetStringSize(t[..n], HorizontalAlignment.Left, -1, px).X + gap * Count(t[..n]);
                One(at + new Vector2(x, 0), t[n..end]);
            }
            n = end;
        }
        void One(Vector2 p, string w)
        {
            if (outline > 0) f.DrawStringOutline(to, p, w, HorizontalAlignment.Left, -1, px, outline, c);
            else f.DrawString(to, p, w, HorizontalAlignment.Left, -1, px, c);
        }
    }

    public static float Width(string t, TextStyle s)
    {
        var (px, each) = Size(s, Ratio);
        var key = (Key(s) + "|" + s.LetterSpacing, t, px);
        if (!_widths.TryGetValue(key, out var w))
        {
            if (_widths.Count > 20000) _widths.Clear();
            _widths[key] = w = Of(s).GetStringSize(t, HorizontalAlignment.Left, -1, px).X + Gap(s, each) * Count(t);
        }
        return w * each;
    }

    /// <summary>Alto sobre y bajo el pie del renglón.</summary>
    public static (float Up, float Down) Line(TextStyle s)
    {
        var (px, each) = Size(s, Ratio);
        var f = Of(s);
        float up = f.GetAscent(px) * each, down = f.GetDescent(px) * each;
        if (s.Height is not { } h) return (up, down);
        var k = (float)(h * (s.FontSize ?? 14)) / (up + down);
        return (up * k, down * k);
    }
}

/// <summary>Mide textos y saca imágenes de la interfaz, con Godot.</summary>
public sealed class Imprenta : PaintEngine
{
    public override TextLayout Layout(List<(string Text, TextStyle Style)> runs, double maxWidth, int maxLines, TextAlign align, bool ellipsis)
    {
        var l = new Renglones();
        var line = new List<Renglones.Pedazo>();
        float x = 0, y = 0, widest = 0, whole = 0, wholeNow = 0;
        var at = 0;
        var lines = 0;
        var full = false;
        var max = (float)System.Math.Min(maxWidth, 1e7) + 0.01f;
        var ends = new List<(int From, int To, float Width)>();
        TextStyle last = runs.Count > 0 ? runs[0].Style : new TextStyle(fontSize: 14);

        void EndLine()
        {
            float up = 0, down = 0;
            if (line.Count == 0) (up, down) = Letras.Line(last);
            foreach (var b in line) { var (u, d) = Letras.Line(b.Style); up = System.Math.Max(up, u); down = System.Math.Max(down, d); }
            if (lines == 0) l.Baseline = up;
            var from = l.Bits.Count;
            foreach (var b in line) { b.Y = y + up; l.Bits.Add(b); }
            // El espacio del final no cuenta.
            var wide = x;
            if (line.Count > 0 && line[^1].Text.EndsWith(' ')) wide -= Letras.Width(line[^1].Text, line[^1].Style) - Letras.Width(line[^1].Text.TrimEnd(' '), line[^1].Style);
            ends.Add((from, l.Bits.Count, wide));
            widest = System.Math.Max(widest, wide);
            y += up + down;
            line.Clear();
            x = 0;
            if (++lines == maxLines) full = true;
        }

        void Put(string t, TextStyle s, float w)
        {
            if (line.Count > 0 && ReferenceEquals(line[^1].Style, s))
            {
                line[^1].Text += t;
                var nw = Letras.Width(line[^1].Text, s);
                x = line[^1].X + nw;
                line[^1].Width = nw;
            }
            else { line.Add(new() { Text = t, Style = s, X = x, Width = w, At = at }); x += w; }
        }

        foreach (var (text, style) in runs)
        {
            last = style;
            var i = 0;
            while (i < text.Length && !full)
            {
                if (text[i] == '\n') { EndLine(); i++; at++; whole = System.Math.Max(whole, wholeNow); wholeNow = 0; continue; }
                var j = i;
                while (j < text.Length && text[j] != ' ' && text[j] != '\n') j++;
                while (j < text.Length && text[j] == ' ') j++;
                var word = text[i..j];
                float w = Letras.Width(word, style), tight = Letras.Width(word.TrimEnd(' '), style);
                l.MinIntrinsic = System.Math.Max(l.MinIntrinsic, tight);
                wholeNow += w;
                if (x > 0 && x + tight > max)
                {
                    if (maxLines > 0 && lines == maxLines - 1 && ellipsis) { Cut(style); full = true; break; }
                    EndLine();
                    if (full) break;
                }
                if (x == 0 && tight > max && ellipsis && (maxLines == 0 || lines == maxLines - 1)) { Put(word, style, w); Cut(style); full = true; break; }
                Put(word, style, w);
                l.Stops.Add((at, x - w));
                at += word.Length;
                i = j;
            }
            if (full) break;
        }
        if (!(full && line.Count == 0)) EndLine();
        l.Stops.Add((at, x));
        if (runs.Count == 1 && lines == 1)
        {
            // Para el cursor al escribir: dónde cae cada letra.
            l.Stops.Clear();
            var (t, s) = runs[0];
            for (var i = 0; i <= t.Length; i++) l.Stops.Add((i, i == 0 ? 0 : Letras.Width(t[..i], s)));
        }
        whole = System.Math.Max(whole, wholeNow);
        l.MaxIntrinsic = whole;
        // Al ancho de la caja sí le cuenta el espacio del final («Sala »), como en Flutter.
        widest = System.Math.Max(widest, System.Math.Min(whole, max));
        (l.Width, l.Height) = (System.Math.Ceiling(widest), y);
        var room = double.IsInfinity(maxWidth) ? l.Width : align == TextAlign.Left || align == TextAlign.Start ? l.Width : maxWidth;
        if (align != TextAlign.Left && align != TextAlign.Start)
        {
            l.Width = room;
            foreach (var (from, to, wide) in ends)
            {
                var shift = (float)(room - wide) * (align == TextAlign.Center ? 0.5f : align == TextAlign.Justify ? 0 : 1);
                for (var i = from; i < to; i++) l.Bits[i].X += shift;
            }
        }
        return l;

        // Corta el renglón y le pone «…».
        void Cut(TextStyle s)
        {
            var dots = Letras.Width("…", s);
            while (line.Count > 0)
            {
                var b = line[^1];
                while (b.Text.Length > 0 && b.X + Letras.Width(b.Text, b.Style) + dots > max) b.Text = b.Text[..^1];
                if (b.Text.Length > 0) { b.Text = b.Text.TrimEnd() + "…"; x = b.X + Letras.Width(b.Text, b.Style); return; }
                line.RemoveAt(line.Count - 1);
            }
            Put("…", s, dots);
        }
    }

    /// <summary>Dibuja aparte, en una imagen (los iconos del inventario, el mapa).</summary>
    public override async Task<Image> Render(Picture picture, int width, int height)
    {
        Rid view = RS.ViewportCreate(), canvas = RS.CanvasCreate();
        RS.ViewportSetSize(view, width, height);
        RS.ViewportSetDisable3D(view, true);
        RS.ViewportSetTransparentBackground(view, true);
        RS.ViewportSetMsaa2D(view, RS.ViewportMsaa.Msaa4X);
        RS.ViewportAttachCanvas(view, canvas);
        RS.ViewportSetUpdateMode(view, RS.ViewportUpdateMode.Once);
        RS.ViewportSetActive(view, true);
        var top = new Layer { Traces = picture.Traces, Version = 1 };
        var l = new Lienzo(canvas);
        l.Draw(top, 1);
        // El hilo que dibuja va un cuadro o dos detrás: se espera a que haya algo.
        Godot.Image img = null;
        for (var i = 0; i < 30; i++)
        {
            await Juego.One.ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            if (i == 0) continue;
            img?.Dispose();
            img = RS.Texture2DGet(RS.ViewportGetTexture(view));
            if (!img.IsInvisible()) break;
        }
        img.Convert(Godot.Image.Format.Rgba8);
        var data = img.GetData();
        img.Dispose();
        RS.FreeRid(view);
        RS.FreeRid(canvas);
        System.GC.KeepAlive(top);
        return new Image(width, height, data);
    }

    public override byte[] Png(Image image)
    {
        using var img = Godot.Image.CreateFromData((int)image.Width, (int)image.Height, false, Godot.Image.Format.Rgba8, image.Pixels);
        return img.SavePngToBuffer();
    }
}
