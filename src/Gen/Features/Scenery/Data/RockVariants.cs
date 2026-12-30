// Traducido de features/scenery/data/rock_variants.dart.
#nullable disable
namespace Worldloom.Features.Scenery.Data;


/// <summary>
/// Una variante: [lod0] (de cerca) y [lod1] (de lejos); [height] es su
/// alto sobre el suelo (para la colisión).
///
/// §20: con pocas caras grandes, la piedra ya es barata (≤ 80
/// triángulos): los dos niveles son la **misma malla**, así el fundido
/// entre ellos no cambia nada a la vista.
/// </summary>
public partial class RockVariant
{
    public readonly MeshArraysOfMeshArrays Lod0;
    public readonly MeshArraysOfMeshArrays Lod1;
    public readonly double Height;

    public RockVariant(MeshArraysOfMeshArrays lod0, MeshArraysOfMeshArrays lod1, double height)
    {
        this.Lod0 = lod0;
        this.Lod1 = lod1;
        this.Height = height;
    }
}

/// <summary>
/// Un poliedro convexo: caras planas (polígonos antihorarios vistos desde
/// afuera).
/// </summary>
public partial class RockVariantsRockShape
{
    /// <summary>El elipsoide del que se talló (§24.4): la normal suave de los bordes.</summary>
    public readonly Vector3 Center;
    /// <summary>El elipsoide del que se talló (§24.4): la normal suave de los bordes.</summary>
    public readonly Vector3 Axes;
    public readonly DartList<DartList<Vector3>> Faces;
    public readonly double Height;

    public RockVariantsRockShape(DartList<DartList<Vector3>> faces, double height, Vector3 center = null, Vector3 axes = null)
    {
        this.Faces = faces;
        this.Height = height;
        this.Center = center ?? new Vector3(default(Vector3.CtorZero));
        this.Axes = axes ?? Vector3.Create(1.0, 1.0, 1.0);
    }

    /// <summary>
    /// Talla la variante [index]: un bloque de 2 × alto × 2·fondo, hundido,
    /// al que se le cortan esquinas y aristas con planos al azar.
    /// </summary>
    public static RockVariantsRockShape Carve(long seed, long index)
    {
        var rng = new DartRandom(seed * 7919 + index * 104729 + 17);
        bool slab = RockVariantsLib.SlabVariants.Contains(index);
        bool boulder = RockVariantsLib.BoulderVariants.Contains(index);
        // §24.4: redondas y medio enterradas (la referencia). Un elipsoide de
        // semiejes (1, hy, depth) con el centro casi a ras del suelo, tallado
        // con planos tangentes: sale redonda con facetas, sin aristas de
        // bloque. Sigue siendo un poliedro convexo (choque y pico exactos).
        double hy = slab ? 0.3 + rng.NextDouble() * 0.08 : (boulder ? 0.72 : 0.55) + rng.NextDouble() * 0.15;
        double depth = slab ? 0.8 + rng.NextDouble() * 0.15 : 0.75 + rng.NextDouble() * 0.2;
        // Asoma ~55 % del alto del elipsoide.
        var center = Vector3.Create(0.0, hy * 0.1, 0.0);
        var axes = Vector3.Create(1.0, hy, depth);
        double height = hy * 1.1;
        var faces = RockVariantsLib._box(center, axes);
        // Direcciones repartidas (espiral de Fibonacci), más densas arriba:
        // abajo casi no se ve (está enterrado).
        long count = slab ? 26L : (boulder ? 34L : 30L);
        double turn = rng.NextDouble() * 2L * System.Math.PI;
        for (long k = 0; k < count; k++)
        {
            // y de 1 a −0,45: la mitad de arriba lleva casi todos los cortes.
            double y = 1L - ((1.45 * (k + 0.5)) / count);
            double ring = System.Math.Sqrt(System.Math.Max((double)0L, 1L - y * y));
            double a = turn + k * 2.39996 + (rng.NextDouble() - 0.5) * 0.35;
            var d = Vector3.Create(ring * System.Math.Cos(a), y, ring * System.Math.Sin(a));
            // La normal del elipsoide en la dirección d: el plano tangente ahí.
            var q = Vector3.Create(d.X * axes.X, d.Y * axes.Y, d.Z * axes.Z);
            var n = Vector3.Create(q.X / (axes.X * axes.X), q.Y / (axes.Y * axes.Y), q.Z / (axes.Z * axes.Z));
            n.Normalize();
            double reach = System.Math.Sqrt(D.Pow(n.X * axes.X, 2L) + D.Pow(n.Y * axes.Y, 2L) + D.Pow(n.Z * axes.Z, 2L));
            faces = RockVariantsLib._clip(faces, n, n.Dot(center) + reach * (0.97 + 0.03 * rng.NextDouble()));
        }
        return new RockVariantsRockShape(faces, height, center: center, axes: axes);
    }

    /// <summary>Hasta dónde sube la piedra sobre el suelo.</summary>
    public double Top
    {
        get
        {
            double hi = 0.0;
            foreach (var f in Faces)
            {
                foreach (var p in f)
                {
                    hi = System.Math.Max(hi, p.Y);
                }
            }
            return hi;
        }
    }

    /// <summary>
    /// La malla: cada cara con sus propios vértices y su normal (facetas
    /// netas), en abanico. Color: oscurece hacia la base (se asienta) y
    /// cada cara un pelín distinta (piedra pintada, no plástico).
    /// </summary>
    public MeshArraysOfMeshArrays Mesh
    {
        get
        {
            DartList<double> pos = new DartList<double>();
            DartList<double> nor = new DartList<double>();
            DartList<double> col = new DartList<double>();
            DartList<long> idx = new DartList<long>();
            long face = 0;
            foreach (var f in Faces)
            {
                var n = RockVariantsLib._normal(f);
                double shade = 0.94 + 0.12 * RockVariantsLib._hash(face++);
                long @base = D.DivInt(pos.Length, 3);
                foreach (var p in f)
                {
                    pos.AddAll(DartList<double>.Of(new double[] { p.X, p.Y, p.Z }));
                    // §24.4: bordes suaves: 55 % la cara, 45 % el elipsoide. Las
                    // facetas se ven; las aristas no cortan.
                    var e = Vector3.Create((p.X - Center.X) / (Axes.X * Axes.X), (p.Y - Center.Y) / (Axes.Y * Axes.Y), (p.Z - Center.Z) / (Axes.Z * Axes.Z));
                    Vector3 soft = (e.Length2 > 1e-12) ? ((n * 0.55) + (e.Normalized() * 0.45)).Normalized() : n;
                    nor.AddAll(DartList<double>.Of(new double[] { soft.X, soft.Y, soft.Z }));
                    // Más oscura abajo (donde toca el suelo), sin llegar al negro.
                    double ao = 0.72 + 0.28 * RockVariantsLib._smooth((-0.1) * Height, 0.45 * Height, p.Y);
                    double c = shade * ao;
                    // Marca de piedra para el material (alfa 0,6).
                    col.AddAll(DartList<double>.Of(new double[] { c, c, c, 0.6 }));
                }
                for (long i = 1; i + 1 < f.Length; i++)
                {
                    idx.AddAll(DartList<long>.Of(new long[] { @base, @base + i, @base + i + 1 }));
                }
            }
            return new MeshArraysOfMeshArrays(DartTyped.Float32ListFromList(pos), DartTyped.Float32ListFromList(nor), DartTyped.Float32ListFromList(col), new float[(D.DivInt(pos.Length, 3)) * 2], DartTyped.Uint32ListFromList(idx));
        }
    }
}
public static partial class RockVariantsLib
{
    /// <summary>
    /// Piedras de la escenografía v2 (`scenery_v2.md` §2–§4 y §20): unas
    /// pocas **variantes** hechas una vez desde una semilla; cada piedra del
    /// mundo es una instancia de una de ellas (giro, inclinación, escala,
    /// tono).
    ///
    /// §20 (pedido del dueño): piedra **low-poly tallada**, pocas caras
    /// grandes y planas, como talladas a cincel. Cada variante es un bloque
    /// al que se le cortan las esquinas con planos (un poliedro convexo): así
    /// cada cara es plana de verdad y el sombreado por bandas (cel) la pinta
    /// de un solo tono.
    ///
    /// Cada variante mide 1 de radio de lado (x, z) y su alto propio en y;
    /// la instancia la escala por el ancho. El origen queda en el suelo: la
    /// base se hunde para que se asiente y no flote.
    /// Cuántas variantes hay y cuáles son de cada tipo. Cuatro: cada variante
    /// es un dibujo más por cuadro y por pase (`scenery_v2.md` §13); la
    /// variedad la dan el giro, la inclinación, la escala y el tono.
    /// </summary>
    public const long RockVariantCount = 4;
    /// <summary>Redondeadas chicas y medianas.</summary>
    public static readonly DartList<long> RoundRockVariants = DartList<long>.Unmodifiable(new long[] { 0L, 1L });
    /// <summary>Peñones (más cortes, más altos).</summary>
    public static readonly DartList<long> BoulderVariants = DartList<long>.Unmodifiable(new long[] { 2L });
    /// <summary>Losas (anchas y bajas, de cara de arriba casi plana).</summary>
    public static readonly DartList<long> SlabVariants = DartList<long>.Unmodifiable(new long[] { 3L });
    [System.ThreadStatic] static DartMap<long, double> _bottomsOwn; [System.ThreadStatic] static bool _bottomsHas;
    public static DartMap<long, double> _bottoms
    {
        get { if (!_bottomsHas) { _bottomsOwn = new DartMap<long, double>(); _bottomsHas = true; } return _bottomsOwn; }
        set { _bottomsOwn = value; _bottomsHas = true; }
    }
    [System.ThreadStatic] static DartMap<long, RockVariantsRockShape> _shapesOwn; [System.ThreadStatic] static bool _shapesHas;
    public static DartMap<long, RockVariantsRockShape> _shapes
    {
        get { if (!_shapesHas) { _shapesOwn = new DartMap<long, RockVariantsRockShape>(); _shapesHas = true; } return _shapesOwn; }
        set { _shapesOwn = value; _shapesHas = true; }
    }

    /// <summary>Las [rockVariantCount] variantes de la semilla [seed].</summary>
    public static DartList<RockVariant> BuildRockVariants(long seed)
    {
        return D.Build(new DartList<RockVariant>(), l1_ =>
        {
            for (long v = 0; v < RockVariantsLib.RockVariantCount; v++)
            {
                l1_.Add(RockVariantsLib._variant(seed, v));
            }
        });
    }

    public static RockVariant _variant(long seed, long index)
    {
        var shape = RockVariantsLib._shapeFor(seed, index);
        var mesh = shape.Mesh;
        return new RockVariant(mesh, mesh, shape.Top);
    }

    /// <summary>
    /// Alto sobre el suelo de la variante [index] (sin armar su malla): para
    /// la colisión, que se arma parche por parche.
    /// </summary>
    public static double RockVariantHeight(long seed, long index)
    {
        return RockVariantsLib._shapeFor(seed, index).Top;
    }

    /// <summary>
    /// Lo más bajo de la variante [index] (ancho 1; negativo: bajo el suelo).
    /// Con lo que baja el suelo en la huella dice cuánto más hundirla
    /// (`addRock`, §2 de scenery_v2.md).
    /// </summary>
    public static double RockVariantBottom(long seed, long index)
    {
        return RockVariantsLib._bottoms.PutIfAbsent(seed * 16 + index, () => RockVariantsLib._shapeFor(seed, index).Faces.Expand((System.Func<DartList<Vector3>, IEnumerable<Vector3>>)((DartList<Vector3> f) => f)).Map((Vector3 p) => p.Y).Reduce(System.Math.Min));
    }

    /// <summary>
    /// Las caras del poliedro de la variante [index] (ancho 1) y su alto
    /// propio (para el oscurecido de la base): lo que pica el pico
    /// (`RockBreaker`, `recursos.md` §5.12).
    /// </summary>
    public static (DartList<DartList<Vector3>> Faces, double Height) RockVariantSolid(long seed, long index)
    {
        var s = RockVariantsLib._shapeFor(seed, index);
        return (Faces: s.Faces, Height: s.Height);
    }

    /// <summary>
    /// Los planos de cada variante (nx, ny, nz, d por cara, normal hacia
    /// afuera; ancho 1): su sólido exacto para chocar (`RockHull`, §20.6).
    /// </summary>
    public static DartList<float[]> BuildRockHulls(long seed)
    {
        return D.Build(new DartList<float[]>(), l2_ =>
        {
            for (long v = 0; v < RockVariantsLib.RockVariantCount; v++)
            {
                l2_.Add(DartTyped.Float32ListFromList(D.Build(new DartList<double>(), l3_ =>
                {
                    foreach (var f in RockVariantsLib._shapeFor(seed, v).Faces)
                    {
                        l3_.AddAll(((System.Func<DartList<double>>)(() =>
                        {
                            var n = RockVariantsLib._normal(f);
                            var c = f.Fold(new Vector3(default(Vector3.CtorZero)), (System.Func<Vector3, Vector3, Vector3>)((Vector3 a, Vector3 p) => a + p)) / (double)f.Length;
                            return DartList<double>.Of(new double[] { n.X, n.Y, n.Z, n.Dot(c) });
                        }))());
                    }
                })));
            }
        });
    }

    /// <summary>Las caras de cada variante (para dibujar el choque con `--choques`).</summary>
    public static DartList<DartList<DartList<Vector3>>> BuildRockHullFaces(long seed)
    {
        return D.Build(new DartList<DartList<DartList<Vector3>>>(), l4_ =>
        {
            for (long v = 0; v < RockVariantsLib.RockVariantCount; v++)
            {
                l4_.Add(D.Build(new DartList<DartList<Vector3>>(), l5_ =>
                {
                    foreach (var f in RockVariantsLib._shapeFor(seed, v).Faces)
                    {
                        l5_.Add(D.Build(new DartList<Vector3>(), l6_ =>
                        {
                            foreach (var p in f)
                            {
                                l6_.Add(p.Clone());
                            }
                        }));
                    }
                }));
            }
        });
    }

    public static RockVariantsRockShape _shapeFor(long seed, long index)
    {
        return RockVariantsLib._shapes.PutIfAbsent(seed * 16 + index, () => RockVariantsRockShape.Carve(seed, index));
    }

    /// <summary>Las seis caras de una caja (antihorarias vistas desde afuera).</summary>
    public static DartList<DartList<Vector3>> _box(Vector3 c, Vector3 h)
    {
        Vector3 p(double x, double y, double z)
        {
            return Vector3.Create(c.X + x * h.X, c.Y + y * h.Y, c.Z + z * h.Z);
        }
        return DartList<DartList<Vector3>>.Of(new DartList<Vector3>[]
        {
            DartList<Vector3>.Of(new Vector3[]
            {
                p(1.0, -1.0, -1.0),
                p(1.0, 1.0, -1.0),
                p(1.0, 1.0, 1.0),
                p(1.0, -1.0, 1.0),
            }),
            DartList<Vector3>.Of(new Vector3[]
            {
                p(-1.0, -1.0, -1.0),
                p(-1.0, -1.0, 1.0),
                p(-1.0, 1.0, 1.0),
                p(-1.0, 1.0, -1.0),
            }),
            DartList<Vector3>.Of(new Vector3[]
            {
                p(-1.0, 1.0, -1.0),
                p(-1.0, 1.0, 1.0),
                p(1.0, 1.0, 1.0),
                p(1.0, 1.0, -1.0),
            }),
            DartList<Vector3>.Of(new Vector3[]
            {
                p(-1.0, -1.0, -1.0),
                p(1.0, -1.0, -1.0),
                p(1.0, -1.0, 1.0),
                p(-1.0, -1.0, 1.0),
            }),
            DartList<Vector3>.Of(new Vector3[]
            {
                p(-1.0, -1.0, 1.0),
                p(1.0, -1.0, 1.0),
                p(1.0, 1.0, 1.0),
                p(-1.0, 1.0, 1.0),
            }),
            DartList<Vector3>.Of(new Vector3[]
            {
                p(-1.0, -1.0, -1.0),
                p(-1.0, 1.0, -1.0),
                p(1.0, 1.0, -1.0),
                p(1.0, -1.0, -1.0),
            }),
        });
    }

    /// <summary>
    /// Corta el poliedro convexo [faces] con el plano `n·p = d` y se queda con
    /// lo de abajo (`n·p ≤ d`); tapa el corte con una cara nueva.
    /// </summary>
    public static DartList<DartList<Vector3>> _clip(DartList<DartList<Vector3>> faces, Vector3 n, double d)
    {
        const double eps = 1e-7;
        DartList<DartList<Vector3>> @out = new DartList<DartList<Vector3>>();
        DartList<Vector3> cap = new DartList<Vector3>();
        foreach (var f in faces)
        {
            DartList<Vector3> kept = new DartList<Vector3>();
            for (long i = 0; i < f.Length; i++)
            {
                var a = f[i];
                var b = f[D.Mod((i + 1), f.Length)];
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
            var clean = RockVariantsLib._dedupe(kept);
            if (clean.Length >= 3 && RockVariantsLib._normal(clean).Length2 > 0L)
            {
                @out.Add(clean);
            }
        }
        var ring = RockVariantsLib._dedupeAll(cap);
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
            // Antihorario visto desde afuera (desde +n): ángulo creciente en la
            // base (u, v) con u × v = n.
            double angle(Vector3 p)
            {
                return System.Math.Atan2((p - c).Dot(v), (p - c).Dot(u));
            }
            ring.Sort((Vector3 a, Vector3 b) => D.Compare(angle(a), angle(b)));
            @out.Add(ring);
        }
        return @out;
    }

    /// <summary>Sin puntos repetidos seguidos (ni el último igual al primero).</summary>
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

    /// <summary>Sin puntos repetidos en ninguna parte.</summary>
    public static DartList<Vector3> _dedupeAll(DartList<Vector3> pts)
    {
        DartList<Vector3> @out = new DartList<Vector3>();
        foreach (var p in pts)
        {
            if (@out.Every((Vector3 q) => q.DistanceToSquared(p) > 1e-10))
            {
                @out.Add(p);
            }
        }
        return @out;
    }

    /// <summary>Normal de un polígono plano (Newell), unitaria; cero si está vacío.</summary>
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
