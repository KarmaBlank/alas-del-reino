// Traducido de features/scenery/data/rock_break.dart.
#nullable disable
namespace Worldloom.Features.Scenery.Data;


/// <summary>
/// Una piedra que se pica (`recursos.md` §5.12): el poliedro convexo de su
/// variante (`scenery_v2.md` §20, en su marco: ancho 1, y arriba) con las
/// caras que dejó el pico marcadas como **frescas** (piedra más clara).
/// </summary>
public partial class RockSolid
{
    public const long FreshId = 1000;
    /// <summary>Polígonos planos, antihorarios vistos desde afuera.</summary>
    public readonly DartList<DartList<Vector3>> Faces;
    /// <summary>
    /// De dónde salió cada cara: su índice en la variante (así conserva su
    /// tono) o, desde [freshId], un corte del pico.
    /// </summary>
    public readonly DartList<long> Ids;
    /// <summary>El alto propio de la variante (el oscurecido de la base).</summary>
    public readonly double Height;

    public RockSolid(DartList<DartList<Vector3>> faces, DartList<long> ids, double height)
    {
        this.Faces = faces;
        this.Ids = ids;
        this.Height = height;
    }

    /// <summary>La variante [variant] de la semilla [seed], entera.</summary>
    public static RockSolid Variant(long seed, long variant)
    {
        (DartList<DartList<Vector3>> Faces, double Height) v = RockVariantsLib.RockVariantSolid(seed, variant);
        return new RockSolid(D.Build(new DartList<DartList<Vector3>>(), l1_ =>
        {
            foreach (var f in v.Faces)
            {
                l1_.Add(D.Build(new DartList<Vector3>(), l2_ =>
                {
                    foreach (var p in f)
                    {
                        l2_.Add(p.Clone());
                    }
                }));
            }
        }), D.Build(new DartList<long>(), l3_ =>
        {
            for (long i = 0; i < v.Faces.Length; i++)
            {
                l3_.Add(i);
            }
        }), v.Height);
    }

    public bool IsFresh(long face)
    {
        return Ids[face] >= FreshId;
    }

    public bool IsEmpty
    {
        get => Faces.Length < 4;
    }

    /// <summary>Lo más lejos que llega en la dirección [n].</summary>
    public double Reach(Vector3 n)
    {
        double hi = -DartDouble.Infinity;
        foreach (var f in Faces)
        {
            foreach (var p in f)
            {
                hi = System.Math.Max(hi, n.Dot(p));
            }
        }
        return hi;
    }

    /// <summary>El promedio de sus vértices (adentro: es convexo).</summary>
    public Vector3 Center
    {
        get
        {
            var s = new Vector3(default(Vector3.CtorZero));
            long k = 0;
            foreach (var f in Faces)
            {
                foreach (var p in f)
                {
                    s.Add(p);
                    k++;
                }
            }
            return (k == 0) ? s : s / (double)k;
        }
    }

    /// <summary>Sus vértices, sin repetir.</summary>
    public DartList<Vector3> Vertices
    {
        get
        {
            DartList<Vector3> @out = new DartList<Vector3>();
            foreach (var f in Faces)
            {
                foreach (var p in f)
                {
                    if (@out.Every((Vector3 q) => q.DistanceToSquared(p) > 1e-10))
                    {
                        @out.Add(p);
                    }
                }
            }
            return @out;
        }
    }

    /// <summary>
    /// Corta con el plano `n·p = d` y se queda con lo de abajo
    /// (`n·p ≤ d`); la tapa es una cara fresca.
    /// </summary>
    public RockSolid Clip(Vector3 n, double d)
    {
        const double eps = 1e-7;
        DartList<DartList<Vector3>> @out = new DartList<DartList<Vector3>>();
        DartList<long> outIds = new DartList<long>();
        long nextFresh = FreshId;
        foreach (long id in Ids)
        {
            if (id >= nextFresh)
            {
                nextFresh = id + 1;
            }
        }
        DartList<Vector3> cap = new DartList<Vector3>();
        for (long i = 0; i < Faces.Length; i++)
        {
            var f = Faces[i];
            DartList<Vector3> kept = new DartList<Vector3>();
            for (long k = 0; k < f.Length; k++)
            {
                var a = f[k];
                var b = f[D.Mod((k + 1), f.Length)];
                double da = n.Dot(a) - d;
                double db = n.Dot(b) - d;
                if (da <= eps)
                {
                    kept.Add(a);
                }
                if (System.Math.Abs(da) <= eps)
                {
                    cap.Add(a);
                }
                if ((da < (-eps) && db > eps) || (da > eps && db < (-eps)))
                {
                    var q = a + ((b - a) * (da / (da - db)));
                    kept.Add(q);
                    cap.Add(q);
                }
            }
            var clean = RockBreakLib._dedupe(kept);
            if (clean.Length >= 3 && RockBreakLib._normal(clean).Length2 > 0L)
            {
                @out.Add(clean);
                outIds.Add(Ids[i]);
            }
        }
        DartList<Vector3> ring = new DartList<Vector3>();
        foreach (var p in cap)
        {
            if (ring.Every((Vector3 q) => q.DistanceToSquared(p) > 1e-10))
            {
                ring.Add(p);
            }
        }
        if (ring.Length >= 3)
        {
            var c = ring.Fold(new Vector3(default(Vector3.CtorZero)), (System.Func<Vector3, Vector3, Vector3>)((Vector3 s, Vector3 p) => s + p)) / (double)ring.Length;
            var u = n.Cross(Vector3.Create(0.0, 1.0, 0.0));
            if (u.Length2 < 1e-6)
            {
                u = n.Cross(Vector3.Create(1.0, 0.0, 0.0));
            }
            u.Normalize();
            var v = n.Cross(u);
            double angle(Vector3 p)
            {
                return System.Math.Atan2((p - c).Dot(v), (p - c).Dot(u));
            }
            ring.Sort((Vector3 a, Vector3 b) => D.Compare(angle(a), angle(b)));
            @out.Add(ring);
            outIds.Add(nextFresh);
        }
        return new RockSolid(@out, outIds, Height);
    }

    /// <summary>
    /// La malla: como la de la variante (cada cara con sus vértices y su
    /// normal, más oscura abajo, cada cara un pelín distinta), y las caras
    /// frescas más claras (×[RockBreaker.freshTone]).
    /// </summary>
    public MeshArraysOfMeshArrays Mesh
    {
        get
        {
            DartList<double> pos = new DartList<double>();
            DartList<double> nor = new DartList<double>();
            DartList<double> col = new DartList<double>();
            DartList<long> idx = new DartList<long>();
            for (long i = 0; i < Faces.Length; i++)
            {
                var f = Faces[i];
                var n = RockBreakLib._normal(f);
                double shade = (0.94 + 0.12 * RockBreakLib._hash(Ids[i])) * (IsFresh(i) ? RockBreaker.FreshTone : 1.0);
                long @base = D.DivInt(pos.Length, 3);
                foreach (var p in f)
                {
                    pos.AddAll(DartList<double>.Of(new double[] { p.X, p.Y, p.Z }));
                    nor.AddAll(DartList<double>.Of(new double[] { n.X, n.Y, n.Z }));
                    double ao = 0.72 + 0.28 * RockBreakLib._smooth((-0.1) * Height, 0.45 * Height, p.Y);
                    double c = shade * ao;
                    col.AddAll(DartList<double>.Of(new double[] { c, c, c, 0.6 }));
                }
                for (long k = 1; k + 1 < f.Length; k++)
                {
                    idx.AddAll(DartList<long>.Of(new long[] { @base, @base + k, @base + k + 1 }));
                }
            }
            return new MeshArraysOfMeshArrays(DartTyped.Float32ListFromList(pos), DartTyped.Float32ListFromList(nor), DartTyped.Float32ListFromList(col), new float[(D.DivInt(pos.Length, 3)) * 2], DartTyped.Uint32ListFromList(idx));
        }
    }
}

/// <summary>
/// Cómo se pica y se parte una piedra (`recursos.md` §5.12). Todo en el
/// marco de la variante (ancho 1; y arriba): lo mismo en todas las PCs.
/// </summary>
public static partial class RockBreaker
{
    /// <summary>Cuánto más clara es la piedra fresca.</summary>
    public const double FreshTone = 1.3;
    /// <summary>Inclinación de cada lasca hacia arriba.</summary>
    public const double ChipTilt = 0.6108652381980153;
    /// <summary>
    /// Qué parte del grosor de la piedra (en la dirección de la lasca) se
    /// lleva cada lasca.
    /// </summary>
    public const double ChipShare = 0.22;

    /// <summary>
    /// La piedra con una lasca por cada lado de [sides] (horizontales, en
    /// su marco), en orden.
    /// </summary>
    public static RockSolid Chipped(RockSolid s, DartList<Vector3> sides)
    {
        return Chip(s, sides).Solid;
    }

    /// <summary>
    /// Como [chipped], y además los planos de los cortes que se hicieron
    /// (nx, ny, nz, d en el marco de la variante, ancho 1; lo de adentro es
    /// `n·p ≤ d`): el choque de la piedra picada es el de la variante más
    /// estos planos (`RockHull`, es convexa), así sigue a lo que queda.
    /// </summary>
    public static (float[] Planes, RockSolid Solid) Chip(RockSolid s, DartList<Vector3> sides)
    {
        var @out = s;
        DartList<double> planes = new DartList<double>();
        foreach (var side in sides)
        {
            var flat = Vector3.Create(side.X, 0.0, side.Z);
            if (flat.Length2 < 1e-10)
            {
                continue;
            }
            flat.Normalize();
            var n = ((flat * System.Math.Cos(ChipTilt)) + Vector3.Create(0.0, System.Math.Sin(ChipTilt), 0.0));
            n.Normalize();
            double hi = @out.Reach(n);
            double lo = -@out.Reach(-n);
            double d = hi - (hi - lo) * ChipShare;
            var cut = @out.Clip(n, d);
            if (!cut.IsEmpty)
            {
                @out = cut;
                planes.AddAll(DartList<double>.Of(new double[] { n.X, n.Y, n.Z, d }));
            }
        }
        return (Planes: DartTyped.Float32ListFromList(planes), Solid: @out);
    }

    /// <summary>
    /// La piedra partida en 4 con dos cortes verticales por su centro,
    /// girados [angle].
    /// </summary>
    public static DartList<RockSolid> Shatter(RockSolid s, double angle)
    {
        var c = s.Center;
        var a = Vector3.Create(System.Math.Cos(angle), 0.0, System.Math.Sin(angle));
        var b = Vector3.Create(-System.Math.Sin(angle), 0.0, System.Math.Cos(angle));
        DartList<RockSolid> @out = new DartList<RockSolid>();
        foreach (double sa in DartList<double>.Of(new double[] { 1.0, -1.0 }))
        {
            var na = a * sa;
            var half = s.Clip(na, na.Dot(c));
            if (half.IsEmpty)
            {
                continue;
            }
            foreach (double sb in DartList<double>.Of(new double[] { 1.0, -1.0 }))
            {
                var nb = b * sb;
                var q = half.Clip(nb, nb.Dot(c));
                if (!q.IsEmpty)
                {
                    @out.Add(q);
                }
            }
        }
        return @out;
    }
}
public static partial class RockBreakLib
{

    public static DartList<Vector3> _dedupe(DartList<Vector3> pts)
    {
        DartList<Vector3> @out = new DartList<Vector3>();
        foreach (var p in pts)
        {
            if (@out.IsEmpty || ((Vector3)(object)@out.Last).DistanceToSquared(p) > 1e-10)
            {
                @out.Add(p);
            }
        }
        while (@out.Length > 1 && ((Vector3)(object)@out.First).DistanceToSquared(((Vector3)(object)@out.Last)) <= 1e-10)
        {
            @out.RemoveLast();
        }
        return @out;
    }

    public static Vector3 _normal(DartList<Vector3> f)
    {
        var n = new Vector3(default(Vector3.CtorZero));
        for (long i = 0; i < f.Length; i++)
        {
            var a = f[i];
            var b = f[D.Mod((i + 1), f.Length)];
            n.X += (a.Y - b.Y) * (a.Z + b.Z);
            n.Y += (a.Z - b.Z) * (a.X + b.X);
            n.Z += (a.X - b.X) * (a.Y + b.Y);
        }
        return (n.Length2 > 1e-14) ? n.Normalized() : new Vector3(default(Vector3.CtorZero));
    }

    public static double _hash(long i)
    {
        double x = System.Math.Sin(i * 12.9898 + 4.1414) * 43758.5453;
        return x - System.Math.Floor((double)x);
    }

    public static double _smooth(double e0, double e1, double x)
    {
        double t = D.Clamp((double)((x - e0) / (e1 - e0)), 0.0, 1.0);
        return t * t * (3L - 2L * t);
    }
}
