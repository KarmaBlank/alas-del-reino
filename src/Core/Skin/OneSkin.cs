#nullable disable
using V = System.Numerics.Vector3;
using System.Collections.Generic;
namespace Worldloom.Core.Skin;

/// <summary>Hasta cuatro huesos y cuánto manda cada uno.</summary>
public struct BoneMix
{
    public int A, B, C, D;
    public float Wa, Wb, Wc, Wd;

    public static BoneMix One(int j) => new() { A = j, Wa = 1 };
    public static BoneMix Two(int a, int b, float wb) => new() { A = a, Wa = 1 - wb, B = b, Wb = wb };

    /// <summary>Suma [w] del hueso [j]; si no cabe, reemplaza al que menos pesa.</summary>
    public void Add(int j, float w)
    {
        if (w <= 0) return;
        if (Wa > 0 && A == j) { Wa += w; return; }
        if (Wb > 0 && B == j) { Wb += w; return; }
        if (Wc > 0 && C == j) { Wc += w; return; }
        if (Wd > 0 && D == j) { Wd += w; return; }
        var least = System.Math.Min(System.Math.Min(Wa, Wb), System.Math.Min(Wc, Wd));
        if (w <= least) return;
        if (Wa == least) { A = j; Wa = w; }
        else if (Wb == least) { B = j; Wb = w; }
        else if (Wc == least) { C = j; Wc = w; }
        else { D = j; Wd = w; }
    }

    public void Add(in BoneMix o, float k)
    {
        Add(o.A, o.Wa * k); Add(o.B, o.Wb * k); Add(o.C, o.Wc * k); Add(o.D, o.Wd * k);
    }

    public BoneMix Normalized()
    {
        var s = Wa + Wb + Wc + Wd;
        if (s <= 0) return One(A);
        var m = this;
        m.Wa /= s; m.Wb /= s; m.Wc /= s; m.Wd /= s;
        return m;
    }

    /// <summary>El hueso que más manda.</summary>
    public readonly int Main => Wa >= Wb && Wa >= Wc && Wa >= Wd ? A : Wb >= Wc && Wb >= Wd ? B : Wc >= Wd ? C : D;
}

/// <summary>Un volumen de los que forman el cuerpo.</summary>
public abstract class SkinPart
{
    /// <summary>Cuánto se funde con el tronco (u).</summary>
    public float Blend;
    /// <summary>−1: tronco y cabeza. Las patas, cada una su grupo: no se pegan entre sí.</summary>
    public int Group = -1;
    /// <summary>Distancia con signo (aproximada) a su piel; [t] sirve para lo demás.</summary>
    public abstract float Distance(V p, out float t);
    public abstract BoneMix Bones(V p, float t);
    public abstract V Color(V p, float t);
    public abstract void Bounds(ref V min, ref V max);
    public abstract float Area { get; }
}

/// <summary>Un cono de puntas redondas entre dos puntos, aplastable en un eje.</summary>
public sealed class ConePart : SkinPart
{
    public V A, B;
    public float Ra, Rb;
    /// <summary>Eje en que es más ancho o angosto, y cuánto (1 = redondo).</summary>
    public V Axis;
    public float Wide = 1;
    public System.Func<float, BoneMix> Weights;
    public System.Func<V, float, V> Paint;

    public override float Distance(V p, out float t)
    {
        var ab = B - A;
        t = System.Math.Clamp(V.Dot(p - A, ab) / System.Math.Max(ab.LengthSquared(), 1e-12f), 0, 1);
        var q = p - (A + ab * t);
        var r = Ra + (Rb - Ra) * t;
        if (Wide == 1) return q.Length() - r;
        var x = V.Dot(q, Axis);
        var len = (q + Axis * (x / Wide - x)).Length();
        return (len - r) * System.Math.Min(1, Wide);
    }

    public override BoneMix Bones(V p, float t) => Weights(t);
    public override V Color(V p, float t) => Paint(p, t);
    public override void Bounds(ref V min, ref V max)
    {
        var r = new V(System.Math.Max(Ra, Rb) * System.Math.Max(1, Wide));
        min = V.Min(min, V.Min(A, B) - r);
        max = V.Max(max, V.Max(A, B) + r);
    }
    public override float Area => (float)(System.Math.PI * (Ra + Rb) * ((B - A).Length() + 0.5 * (Ra + Rb)));
}

/// <summary>
/// El tronco: anillos de cualquier contorno a lo largo de la columna. Entre
/// anillo y anillo el contorno pasa de uno a otro.
/// </summary>
public sealed class TrunkPart : SkinPart
{
    const int Angles = 32;
    public readonly List<V> Centers = [], Ups = [], Sides = [];
    /// <summary>El eslabón (con decimales) y el lugar 0–1 de cada anillo.</summary>
    public readonly List<float> Links = [];
    readonly List<float[]> _radii = [];
    readonly List<float> _widest = [];
    public int Last;
    /// <summary>Color según lugar (0 cabeza → 1 cola), altura (−1 a 1) y vuelta.</summary>
    public System.Func<double, double, double, V> Paint;

    public void Add(V center, V up, V side, float link, IReadOnlyList<V> ring)
    {
        Centers.Add(center); Ups.Add(up); Sides.Add(side); Links.Add(link);
        var n = ring.Count;
        var ang = new double[n];
        var len = new double[n];
        for (var k = 0; k < n; k++)
        {
            var q = ring[k] - center;
            double x = V.Dot(q, side), y = V.Dot(q, up);
            ang[k] = System.Math.Atan2(x, y);
            len[k] = System.Math.Sqrt(x * x + y * y);
        }
        var table = new float[Angles];
        for (var a = 0; a < Angles; a++)
        {
            var want = a * 2 * System.Math.PI / Angles;
            double best = len[0], gap = 9;
            for (var k = 0; k < n; k++)
            {
                var k1 = (k + 1) % n;
                var span = Turn(ang[k1] - ang[k]);
                var into = Turn(want - ang[k]);
                if (System.Math.Abs(span) < 1e-6) continue;
                var f = into / span;
                if (f is < -0.001 or > 1.001 || System.Math.Abs(into) > gap) continue;
                gap = System.Math.Abs(into);
                best = len[k] + (len[k1] - len[k]) * f;
            }
            table[a] = (float)best;
        }
        _radii.Add(table);
        _widest.Add(System.Linq.Enumerable.Max(table));
    }

    static double Turn(double a)
    {
        while (a > System.Math.PI) a -= 2 * System.Math.PI;
        while (a < -System.Math.PI) a += 2 * System.Math.PI;
        return a;
    }

    float Radius(int ring, float turn)
    {
        var at = turn / (2 * System.MathF.PI) * Angles;
        if (at < 0) at += Angles;
        var i = (int)at % Angles;
        var f = at - (int)at;
        var r = _radii[ring];
        return r[i] + (r[(i + 1) % Angles] - r[i]) * f;
    }

    /// <summary>[t]: anillo con decimales.</summary>
    public override float Distance(V p, out float t)
    {
        // Gana el tramo cuya piel queda más cerca (no el del centro más
        // cercano): donde el lomo se dobla la superficie no salta.
        var best = float.MaxValue;
        t = 0;
        for (var k = 0; k + 1 < Centers.Count; k++)
        {
            var ab = Centers[k + 1] - Centers[k];
            var g = System.Math.Clamp(V.Dot(p - Centers[k], ab) / System.Math.Max(ab.LengthSquared(), 1e-12f), 0, 1);
            var q = p - Centers[k] - ab * g;
            var len = q.Length();
            if (len - System.Math.Max(_widest[k], _widest[k + 1]) >= best) continue;
            var up = Ups[k] + (Ups[k + 1] - Ups[k]) * g;
            var side = Sides[k] + (Sides[k + 1] - Sides[k]) * g;
            var turn = System.MathF.Atan2(V.Dot(q, side), V.Dot(q, up));
            var d = len - (Radius(k, turn) * (1 - g) + Radius(k + 1, turn) * g);
            if (d < best) { best = d; t = k + g; }
        }
        return best;
    }

    public float LinkAt(float t)
    {
        var k = System.Math.Clamp((int)t, 0, Links.Count - 2);
        return Links[k] + (Links[k + 1] - Links[k]) * (t - k);
    }

    public override BoneMix Bones(V p, float t)
    {
        var link = LinkAt(t);
        var i = System.Math.Clamp((int)link, 0, System.Math.Max(0, Last - 1));
        var f = System.Math.Clamp(link - i, 0, 1);
        return BoneMix.Two(i, System.Math.Min(i + 1, Last), f * f * (3 - 2 * f));
    }

    public BoneMix BonesAt(V p)
    {
        Distance(p, out var t);
        return Bones(p, t);
    }

    public override V Color(V p, float t)
    {
        var k = System.Math.Clamp((int)t, 0, Centers.Count - 2);
        var g = t - k;
        var q = p - (Centers[k] + (Centers[k + 1] - Centers[k]) * g);
        float x = V.Dot(q, Sides[k]), y = V.Dot(q, Ups[k]);
        var l = System.Math.Max(System.MathF.Sqrt(x * x + y * y), 1e-6f);
        return Paint(LinkAt(t) / System.Math.Max(Last, 1), y / l, System.Math.Atan2(x, y));
    }

    public override void Bounds(ref V min, ref V max)
    {
        for (var i = 0; i < Centers.Count; i++)
        {
            var r = new V(System.Linq.Enumerable.Max(_radii[i]));
            min = V.Min(min, Centers[i] - r);
            max = V.Max(max, Centers[i] + r);
        }
    }

    public override float Area
    {
        get
        {
            var a = 0f;
            for (var i = 0; i + 1 < Centers.Count; i++)
                a += 2 * System.MathF.PI * System.Linq.Enumerable.Average(_radii[i]) * (Centers[i + 1] - Centers[i]).Length();
            return a;
        }
    }
}

/// <summary>
/// Una sola piel (`criaturas.md` §4.6.1): los volúmenes del cuerpo se funden
/// en una superficie continua y cada punto sigue a los huesos que tiene cerca.
/// </summary>
public sealed class OneSkin
{
    public readonly List<SkinPart> Parts = [];
    public readonly List<V> Points = [], Normals = [], Colors = [];
    public readonly List<BoneMix> Mixes = [];
    public readonly List<(int, int, int)> Triangles = [];

    static float Union(float a, float b, float k)
    {
        if (k <= 0) return System.Math.Min(a, b);
        var h = System.Math.Max(k - System.Math.Abs(a - b), 0) / k;
        return System.Math.Min(a, b) - h * h * k * 0.25f;
    }

    public float Distance(V p)
    {
        var core = float.MaxValue;
        foreach (var s in Parts)
            if (s.Group < 0) { var d = s.Distance(p, out _); core = core == float.MaxValue ? d : Union(core, d, s.Blend); }
        var all = core;
        int group = -1;
        float limb = 0, blend = 0;
        foreach (var s in Parts)
        {
            if (s.Group < 0) continue;
            var d = s.Distance(p, out _);
            if (s.Group != group)
            {
                if (group >= 0) all = System.Math.Min(all, Union(core, limb, blend));
                group = s.Group; limb = d; blend = s.Blend;
            }
            else limb = Union(limb, d, s.Blend * 0.5f);
        }
        if (group >= 0) all = System.Math.Min(all, Union(core, limb, blend));
        return all;
    }

    V Gradient(V p, float e)
    {
        var g = new V(Distance(p + new V(e, 0, 0)) - Distance(p - new V(e, 0, 0)),
            Distance(p + new V(0, e, 0)) - Distance(p - new V(0, e, 0)),
            Distance(p + new V(0, 0, e)) - Distance(p - new V(0, 0, e)));
        return g.LengthSquared() > 1e-14f ? V.Normalize(g) : V.UnitY;
    }

    /// <summary>La arma con unos [quads] cuadros parejos.</summary>
    public void Build(int quads)
    {
        V min = new(float.MaxValue), max = new(float.MinValue);
        var area = 0f;
        foreach (var s in Parts) { s.Bounds(ref min, ref max); area += s.Area; }
        var cell = System.MathF.Sqrt(area * 0.8f / quads);
        min -= new V(cell * 2.3f, cell * 2.3f, cell * 2.3f);
        max += new V(cell * 2.3f);
        // Simétrica: el centro cae en un borde de la grilla.
        min.X = -System.MathF.Ceiling(-min.X / cell) * cell;
        int nx = (int)((max.X - min.X) / cell) + 2, ny = (int)((max.Y - min.Y) / cell) + 2, nz = (int)((max.Z - min.Z) / cell) + 2;
        var d = new float[nx * ny * nz];
        int At(int x, int y, int z) => x + nx * (y + ny * z);
        V Pos(float x, float y, float z) => min + new V(x, y, z) * cell;
        // Por bloques: si el centro queda lejos de la piel, no se calcula más.
        const int B = 4;
        for (var z = 0; z < nz; z += B)
            for (var y = 0; y < ny; y += B)
                for (var x = 0; x < nx; x += B)
                {
                    var far = Distance(Pos(x + 1.5f, y + 1.5f, z + 1.5f));
                    var skip = System.Math.Abs(far) > cell * 6;
                    for (var c = z; c < System.Math.Min(z + B, nz); c++)
                        for (var b = y; b < System.Math.Min(y + B, ny); b++)
                            for (var a = x; a < System.Math.Min(x + B, nx); a++)
                                d[At(a, b, c)] = skip ? far : Distance(Pos(a, b, c));
                }
        var id = new int[d.Length];
        System.Array.Fill(id, -1);
        System.Span<float> v = stackalloc float[8];
        for (var z = 0; z + 1 < nz; z++)
            for (var y = 0; y + 1 < ny; y++)
                for (var x = 0; x + 1 < nx; x++)
                {
                    var inside = 0;
                    for (var c = 0; c < 8; c++) if ((v[c] = d[At(x + (c & 1), y + (c >> 1 & 1), z + (c >> 2))]) < 0) inside++;
                    if (inside is 0 or 8) continue;
                    var sum = V.Zero;
                    var n = 0;
                    for (var a = 0; a < 8; a++)
                        for (var bit = 1; bit < 8; bit <<= 1)
                        {
                            var b = a | bit;
                            if (b == a || v[a] < 0 == v[b] < 0) continue;
                            var f = v[a] / (v[a] - v[b]);
                            V pa = new(a & 1, a >> 1 & 1, a >> 2), pb = new(b & 1, b >> 1 & 1, b >> 2);
                            sum += pa + (pb - pa) * f;
                            n++;
                        }
                    id[At(x, y, z)] = Points.Count;
                    Points.Add(Pos(x, y, z) + sum / n * cell);
                }
        List<(int, int, int, int)> faces = [];
        void Face(int a, int b, int c, int e, bool flip)
        {
            if (a < 0 || b < 0 || c < 0 || e < 0) return;
            faces.Add(flip ? (a, e, c, b) : (a, b, c, e));
        }
        for (var z = 1; z + 1 < nz; z++)
            for (var y = 1; y + 1 < ny; y++)
                for (var x = 1; x + 1 < nx; x++)
                {
                    var o = d[At(x, y, z)] < 0;
                    if (o != d[At(x + 1, y, z)] < 0) Face(id[At(x, y - 1, z - 1)], id[At(x, y, z - 1)], id[At(x, y, z)], id[At(x, y - 1, z)], !o);
                    if (o != d[At(x, y + 1, z)] < 0) Face(id[At(x - 1, y, z - 1)], id[At(x - 1, y, z)], id[At(x, y, z)], id[At(x, y, z - 1)], !o);
                    if (o != d[At(x, y, z + 1)] < 0) Face(id[At(x - 1, y - 1, z)], id[At(x, y - 1, z)], id[At(x, y, z)], id[At(x - 1, y, z)], !o);
                }
        Relax(faces, cell);
        for (var i = 0; i < Points.Count; i++)
        {
            var out1 = Gradient(Points[i], cell * 0.3f);
            if (Puff != null) Points[i] += out1 * Puff(Points[i], out1);
            Finish(Points[i], cell);
        }
        if (Puff != null) Smooth(faces);
        if (Shade > 0) Occlude();
        foreach (var (a, b, c, e) in faces)
        {
            // Se parte por la diagonal corta: caras parejas.
            if ((Points[a] - Points[c]).LengthSquared() <= (Points[b] - Points[e]).LengthSquared()) { Triangles.Add((a, b, c)); Triangles.Add((a, c, e)); }
            else { Triangles.Add((a, b, e)); Triangles.Add((b, c, e)); }
        }
    }

    /// <summary>Un relieve encima de la piel (la lana), o null.</summary>
    public System.Func<V, V, float> Puff;
    /// <summary>Hasta dónde mira cada punto si algo lo tapa; 0, no mira.</summary>
    public float Shade;

    /// <summary>
    /// Sombra propia: si a [Shade] de la piel, hacia afuera, sigue habiendo
    /// cuerpo cerca, el punto está metido (axila, ingle, papada) y va más
    /// oscuro y más cálido. Se paga una vez, al armarla.
    /// </summary>
    void Occlude()
    {
        for (var i = 0; i < Points.Count; i++)
        {
            float open = 0, all = 0;
            foreach (var (h, w) in new[] { (0.35f, 0.6f), (1f, 0.4f) })
            {
                open += w * System.Math.Clamp(Distance(Points[i] + Normals[i] * (Shade * h)) / (Shade * h), 0, 1);
                all += w;
            }
            var dark = System.Math.Clamp(1 - open / all, 0, 1);
            Colors[i] *= V.One - new V(0.62f, 0.72f, 0.7f) * dark;
        }
    }

    // Con relieve, la normal sale de las caras.
    void Smooth(List<(int, int, int, int)> faces)
    {
        var sum = new V[Points.Count];
        foreach (var (a, b, c, e) in faces)
        {
            var n = V.Cross(Points[c] - Points[a], Points[e] - Points[b]);
            if (V.Dot(n, Normals[a]) < 0) n = -n;
            sum[a] += n; sum[b] += n; sum[c] += n; sum[e] += n;
        }
        for (var i = 0; i < sum.Length; i++) if (sum[i].LengthSquared() > 1e-20f) Normals[i] = V.Normalize(sum[i]);
    }

    /// <summary>Reparte los puntos sobre la piel: caras parejas, sin la grilla.</summary>
    void Relax(List<(int, int, int, int)> faces, float cell)
    {
        var sum = new V[Points.Count];
        var n = new int[Points.Count];
        for (var pass = 0; pass < 3; pass++)
        {
            System.Array.Clear(sum);
            System.Array.Clear(n);
            void Link(int a, int b) { sum[a] += Points[b]; n[a]++; sum[b] += Points[a]; n[b]++; }
            foreach (var (a, b, c, e) in faces) { Link(a, b); Link(b, c); Link(c, e); Link(e, a); }
            for (var i = 0; i < Points.Count; i++)
            {
                if (n[i] == 0) continue;
                var p = Points[i] + (sum[i] / n[i] - Points[i]) * 0.6f;
                var g = Gradient(p, cell * 0.2f);
                Points[i] = p - g * System.Math.Clamp(Distance(p), -cell, cell);
            }
        }
    }

    void Finish(V p, float cell)
    {
        Normals.Add(Gradient(p, cell * 0.3f));
        var least = float.MaxValue;
        System.Span<float> d = stackalloc float[Parts.Count];
        System.Span<float> t = stackalloc float[Parts.Count];
        for (var i = 0; i < Parts.Count; i++)
        {
            d[i] = Parts[i].Distance(p, out t[i]);
            least = System.Math.Min(least, d[i]);
        }
        var mix = new BoneMix();
        var col = V.Zero;
        var all = 0f;
        for (var i = 0; i < Parts.Count; i++)
        {
            var reach = System.Math.Max(Parts[i].Blend * 1.2f, cell);
            var w = 1 - (d[i] - least) / reach;
            if (w <= 0) continue;
            w *= w;
            mix.Add(Parts[i].Bones(p, t[i]), w);
            col += Parts[i].Color(p, t[i]) * w;
            all += w;
        }
        Mixes.Add(mix.Normalized());
        Colors.Add(col / all);
    }
}
