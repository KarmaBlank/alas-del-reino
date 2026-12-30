// Traducido de features/scenery/data/leaf_atlas.dart.
#nullable disable
namespace Worldloom.Features.Scenery.Data;


public partial class ClumpAtlas
{
    /// <summary>
    /// Casillas de matas (las primeras) y de hojas sueltas (las que siguen,
    /// `vegetacion_matematica.md` §3.9).
    /// </summary>
    public readonly long ClumpVariants;
    /// <summary>
    /// Casillas de matas (las primeras) y de hojas sueltas (las que siguen,
    /// `vegetacion_matematica.md` §3.9).
    /// </summary>
    public readonly long LeafVariants;
    /// <summary>
    /// Frondas de pino (§3.11, etapa 2): van después de las hojas sueltas.
    /// Por cada una, cómo se pasa de su plano (x a lo largo del tallo, z
    /// de costado, en u de fronda) a la UV de su casilla:
    /// `((x − cx) / span + ½, (z − cz) / span + ½)`.
    /// </summary>
    public readonly DartList<(DartList<Vector2> CoarseOutline, double Cx, double Cz, DartList<DartList<(double X, double Z)>> Halves, double Span)> FrondFrames;
    /// <summary>Lado del atlas en píxeles y casillas por lado.</summary>
    public readonly long Size;
    /// <summary>Lado del atlas en píxeles y casillas por lado.</summary>
    public readonly long Tiles;
    /// <summary>Píxeles RGBA (alfa 0 o 255: alpha-test, sin mezcla).</summary>
    public readonly byte[] Rgba;
    /// <summary>
    /// El contorno de cada mata, en UV de su casilla (0..1): un polígono
    /// convexo de [outlineSides] vértices que abraza las hojas (el plano se
    /// recorta a él para pintar menos hueco).
    /// </summary>
    public readonly DartList<DartList<Vector2>> Outlines;

    public ClumpAtlas(long size, long tiles, byte[] rgba, DartList<DartList<Vector2>> outlines, long clumpVariants = 4, long leafVariants = 0, DartList<(DartList<Vector2> CoarseOutline, double Cx, double Cz, DartList<DartList<(double X, double Z)>> Halves, double Span)> frondFrames = null)
    {
        frondFrames ??= new DartList<(DartList<Vector2> CoarseOutline, double Cx, double Cz, DartList<DartList<(double X, double Z)>> Halves, double Span)>();
        this.Size = size;
        this.Tiles = tiles;
        this.Rgba = rgba;
        this.Outlines = outlines;
        this.ClumpVariants = clumpVariants;
        this.LeafVariants = leafVariants;
        this.FrondFrames = frondFrames;
    }

    /// <summary>La casilla de la hoja suelta [i] (0..[leafVariants]).</summary>
    public long LeafTile(long i)
    {
        return ClumpVariants + i;
    }

    public long FrondVariants
    {
        get => FrondFrames.Length;
    }

    /// <summary>La casilla de la fronda [i].</summary>
    public long FrondTile(long i)
    {
        return ClumpVariants + LeafVariants + i;
    }

    /// <summary>UV del atlas del punto (x, z) del plano de la fronda [i].</summary>
    public Vector2 FrondUv(long i, double x, double z)
    {
        (DartList<Vector2> CoarseOutline, double Cx, double Cz, DartList<DartList<(double X, double Z)>> Halves, double Span) f = FrondFrames[i];
        return AtlasUv(FrondTile(i), Vector2.Create(((x - f.Cx) / f.Span) + 0.5, ((z - f.Cz) / f.Span) + 0.5));
    }

    public long Variants
    {
        get => ClumpVariants;
    }

    /// <summary>UV del atlas de un punto (u, v) de la casilla [variant].</summary>
    public Vector2 AtlasUv(long variant, Vector2 uv)
    {
        long tx = D.Mod(variant, Tiles);
        long ty = D.DivInt(variant, Tiles);
        return Vector2.Create((tx + uv.X) / Tiles, (ty + uv.Y) / Tiles);
    }
}
public static partial class LeafAtlasLib
{
    /// <summary>
    /// Normal del plano guardada en la parte entera de la UV (§26.5): el
    /// atributo `normal` lleva la de la envolvente (la luz) y el shader no
    /// puede sacar la del plano de las derivadas (en este motor `dFdx` da 0 en
    /// el material). Octaédrica, [cardNormalSteps] pasos por eje; la parte
    /// fraccionaria es la UV del atlas. Todos los vértices de un plano tienen
    /// la misma parte entera: interpolar (shader, horneado, tala) no la toca.
    /// </summary>
    public const long CardNormalSteps = 64;
    /// <summary>
    /// La normal del plano guardada por [packCardUv].
    /// Mata que mira a la cámara (`vegetacion_matematica.md` §3.10): la
    /// parte entera de la UV lleva el ancho ([billboardWidthSteps] pasos por
    /// unidad) y el giro propio en pantalla (64 pasos en ±[billboardRollMax]);
    /// la fraccionaria, el atlas.
    /// </summary>
    public const long BillboardWidthSteps = 16;
    public const double BillboardRollMax = 0.45;
    /// <summary>Píxeles (de la casilla) hasta donde sube y baja el SDF del alfa.</summary>
    public const double SdfInside = 7.0;
    /// <summary>Píxeles (de la casilla) hasta donde sube y baja el SDF del alfa.</summary>
    public const double SdfOutside = 3.0;
    /// <summary>Lados del contorno de cada mata.</summary>
    public const long OutlineSides = 6;

    /// <summary>[atlas] (0–1) con la normal [n] del plano en la parte entera.</summary>
    public static Vector2 PackCardUv(Vector2 atlas, Vector3 n)
    {
        var m = n.Normalized();
        double s = System.Math.Abs(m.X) + System.Math.Abs(m.Y) + System.Math.Abs(m.Z);
        double ox = m.X / s;
        double oy = m.Z / s;
        if (m.Y < 0L)
        {
            double tx = (1L - System.Math.Abs(oy)) * ((ox >= 0L) ? 1L : -1L);
            double ty = (1L - System.Math.Abs(ox)) * ((oy >= 0L) ? 1L : -1L);
            ox = tx;
            oy = ty;
        }
        long q(double o)
        {
            return D.Round(((o * 0.5 + 0.5) * (LeafAtlasLib.CardNormalSteps - 1)));
        }
        const double top = 0.999755859375;
        return Vector2.Create(q(ox) + D.Clamp((double)atlas.X, 0.0, top), q(oy) + D.Clamp((double)atlas.Y, 0.0, top));
    }

    /// <summary>La UV del atlas (parte fraccionaria).</summary>
    public static double CardAtlasCoord(double c)
    {
        return c - System.Math.Floor((double)c);
    }

    public static Vector2 PackBillboardUv(Vector2 atlas, double width, double roll)
    {
        long qx = D.Clamp(D.Round((width * LeafAtlasLib.BillboardWidthSteps)), 1L, 63L);
        long qy = D.Clamp(D.Round((((roll / LeafAtlasLib.BillboardRollMax) * 0.5 + 0.5) * 63L)), 0L, 63L);
        const double top = 0.999755859375;
        return Vector2.Create(qx + D.Clamp((double)atlas.X, 0.0, top), qy + D.Clamp((double)atlas.Y, 0.0, top));
    }

    /// <summary>Ancho y giro de una mata desde su UV.</summary>
    public static (double, double) UnpackBillboard(double u, double v)
    {
        return (System.Math.Floor((double)u) / LeafAtlasLib.BillboardWidthSteps, ((System.Math.Floor((double)v) / 63L) * 2L - 1L) * LeafAtlasLib.BillboardRollMax);
    }

    /// <summary>
    /// La esquina de una mata vista desde [toViewer] (hacia quien mira,
    /// unitario) con [up] el eje del árbol: lo mismo que el vértice de
    /// `scenery.fmat` (§3.10). [tileUv] es el punto en la casilla (0..1).
    /// </summary>
    public static Vector3 BillboardCorner(Vector3 center, Vector2 tileUv, double width, double roll, Vector3 toViewer, Vector3 up)
    {
        var right = up.Cross(toViewer);
        if (right.Length2 < 1e-8)
        {
            right = Vector3.Create(1.0, 0.0, 0.0).Cross(toViewer);
        }
        right.Normalize();
        var top = toViewer.Cross(right);
        top.Normalize();
        double x = (tileUv.X - 0.5) * width;
        double y = (0.5 - tileUv.Y) * width;
        double c = System.Math.Cos(roll);
        double s = System.Math.Sin(roll);
        return center + (right * (x * c - y * s)) + (top * (x * s + y * c));
    }

    /// <summary>Si la marca [a] es de una mata que mira a la cámara (0,845–0,875).</summary>
    public static bool IsBillboardMark(double a)
    {
        return a > 0.845 && a < 0.875;
    }

    /// <summary>
    /// Copia de [m] con cada mata (§3.10) abierta hacia [toViewer]: para el
    /// impostor y el render aislado, que no tienen el vértice del shader.
    /// </summary>
    public static MeshArraysOfMeshArrays ExpandBillboards(MeshArraysOfMeshArrays m, Vector3 toViewer, long tiles, Vector3 up = null)
    {
        var v = toViewer.Normalized();
        var u = up ?? Vector3.Create(0.0, 1.0, 0.0);
        float[] pos = DartTyped.Float32ListFromList(m.Positions);
        float[] nor = DartTyped.Float32ListFromList(m.Normals);
        for (long i = 0; i < m.VertexCount; i++)
        {
            if (!LeafAtlasLib.IsBillboardMark((double)m.Colors[i * 4 + 3]))
            {
                continue;
            }
            double uu = (double)m.Uvs[i * 2];
            double vv = (double)m.Uvs[i * 2 + 1];
            var (w, roll) = LeafAtlasLib.UnpackBillboard(uu, vv);
            double ax = (uu - System.Math.Floor((double)uu)) * tiles;
            double ay = (vv - System.Math.Floor((double)vv)) * tiles;
            var tile = Vector2.Create(ax - System.Math.Floor((double)ax), ay - System.Math.Floor((double)ay));
            var c = m.Position(i);
            var p = LeafAtlasLib.BillboardCorner(c, tile, w, roll, v, u);
            pos[i * 3] = (float)(p.X);
            pos[i * 3 + 1] = (float)(p.Y);
            pos[i * 3 + 2] = (float)(p.Z);
            // El abombado de pelota del shader.
            var n = (m.Normal(i).Normalized() + ((p - c) * (0.7 / System.Math.Max(0.5 * w, 1e-3))) + (v * 0.4));
            n.Normalize();
            nor[i * 3] = (float)(n.X);
            nor[i * 3 + 1] = (float)(n.Y);
            nor[i * 3 + 2] = (float)(n.Z);
        }
        return new MeshArraysOfMeshArrays(pos, nor, m.Colors, m.Uvs, m.Indices);
    }

    public static Vector3 UnpackCardNormal(double u, double v)
    {
        double ox = (System.Math.Floor((double)u) / (LeafAtlasLib.CardNormalSteps - 1)) * 2L - 1L;
        double oy = (System.Math.Floor((double)v) / (LeafAtlasLib.CardNormalSteps - 1)) * 2L - 1L;
        double y = 1L - System.Math.Abs(ox) - System.Math.Abs(oy);
        if (y < 0L)
        {
            double tx = (1L - System.Math.Abs(oy)) * ((ox >= 0L) ? 1L : -1L);
            double ty = (1L - System.Math.Abs(ox)) * ((oy >= 0L) ? 1L : -1L);
            ox = tx;
            oy = ty;
        }
        var o1_ = Vector3.Create(ox, y, oy);
        o1_.Normalize();
        return o1_;
    }

    /// <summary>
    /// Distancia (chamfer 3-4, en píxeles) de cada píxel al semillero más
    /// cercano ([seed] true): dos pasadas, ida y vuelta.
    /// </summary>
    public static double[] _chamfer(long n, System.Func<long, bool> seed)
    {
        double[] d = new double[n * n];
        for (long i = 0; i < n * n; i++)
        {
            d[i] = seed(i) ? 0.0 : 1e9;
        }
        void relax(long i, long x, long y, long dx, long dy, double w)
        {
            long xx = x + dx;
            long yy = y + dy;
            if (xx < 0 || yy < 0 || xx >= n || yy >= n)
            {
                return;
            }
            double c = d[yy * n + xx] + w;
            if (c < d[i])
            {
                d[i] = c;
            }
        }
        for (long y = 0; y < n; y++)
        {
            for (long x = 0; x < n; x++)
            {
                long i = y * n + x;
                relax(i, x, y, -1L, 0L, 1.0);
                relax(i, x, y, 0L, -1L, 1.0);
                relax(i, x, y, -1L, -1L, 1.4142);
                relax(i, x, y, 1L, -1L, 1.4142);
            }
        }
        for (long y = n - 1; y >= 0; y--)
        {
            for (long x = n - 1; x >= 0; x--)
            {
                long i = y * n + x;
                relax(i, x, y, 1L, 0L, 1.0);
                relax(i, x, y, 0L, 1L, 1.0);
                relax(i, x, y, 1L, 1L, 1.4142);
                relax(i, x, y, -1L, 1L, 1.4142);
            }
        }
        return d;
    }

    /// <summary>
    /// Umbral del alpha-test según el ángulo entre el plano y la vista
    /// (§26.5): de frente, 0,5 (el borde de la hoja); de canto, 1 (no queda
    /// nada). El shader hace la misma cuenta.
    /// </summary>
    public static double ErosionThreshold(double cosView)
    {
        double c = System.Math.Abs(cosView);
        double s = D.Clamp((double)((c - 0.08) / (0.45 - 0.08)), 0.0, 1.0);
        double k = s * s * (3L - 2L * s);
        // Pasa de 1 (1,02) del todo de canto: el corazón de cada hoja tiene
        // alpha 1 y con el tope justo en 1 sobrevivía como una tira estirada
        // (la «tira diagonal» arriba de la copa, 2026-12-15).
        return 0.5 + 0.52 * (1L - k);
    }

    /// <summary>
    /// Una mata en 3D, con la mata mirando a +y (hacia quien la ve):
    /// filotaxis de Vogel (radio ∝ √i, ángulo áureo). Las del centro, más
    /// arriba y paradas; las del borde, más bajas, acostadas y más grandes:
    /// un montoncito como las matas de la referencia.
    /// </summary>
    public static DartList<LeafPlacement> ClumpLeaves(long count, DartRandom rng)
    {
        DartList<LeafPlacement> @out = new DartList<LeafPlacement>();
        double phase = rng.NextDouble() * 2L * System.Math.PI;
        for (long i = count - 1; i >= 0; i--)
        {
            double f = System.Math.Sqrt((i + 0.5) / count);
            // 0 centro, 1 borde
            double a = phase + i * ClusterGeometryLib.GoldenAngle + (rng.NextDouble() - 0.5) * 0.25;
            var radial = Vector3.Create(System.Math.Cos(a), 0.0, System.Math.Sin(a));
            double elev = 0.6 - 0.5 * f + (rng.NextDouble() - 0.5) * 0.15;
            var axis = ((radial * System.Math.Cos(elev)) + (Vector3.Create(0.0, 1.0, 0.0) * System.Math.Sin(elev)));
            axis.Normalize();
            double size = 0.42 + 0.2 * f + 0.05 * rng.NextDouble();
            // Las del centro nacen del otro lado y lo cruzan: sin hueco.
            var @base = (radial * (0.34 * f - 0.16 * (1L - f))) + Vector3.Create(0.0, 0.22 * (1L - f * f), 0.0);
            @out.Add(new LeafPlacement(@base, axis, ClusterGeometryLib.Skyward(axis, Vector3.Create(0.0, 1.0, 0.0)), size));
        }
        return @out;
    }

    /// <summary>
    /// Arma el atlas de [kind]: [tiles]² matas, cada una de 15–20 hojas.
    ///
    /// El alfa no es 0/255 sino la distancia al borde de cada hoja (SDF:
    /// 0,5 en el borde, ver [sdfInside]); el alpha-test corta en 0,5 de
    /// frente y sube con el ángulo ([erosionThreshold]).
    ///
    /// Rasterizado con z-buffer (sobremuestreo 2× para el borde), vista
    /// ortográfica desde arriba de la mata con un leve giro por variante. El
    /// color de cada hoja es su tono por Lambert con la normal real de la
    /// hoja: el pliegue del nervio deja una mitad clara y otra oscura, y así
    /// cada hojita se lee aunque esté en un plano. Abajo, más oscuro (AO por
    /// altura dentro de la mata).
    ///
    /// Casillas 0–3: matas. Casillas 4–11: hojas sueltas (§3.9), una hoja por
    /// casilla, acostada y vista de arriba, con su contorno (un rectángulo
    /// ajustado a la hoja) para que el quad pinte poco hueco.
    /// </summary>
    public static ClumpAtlas BuildClumpAtlas(LeafKind kind, long seed = 1, long size = 1024, long tiles = 4, long clumps = 4, long leaves = 8, long fronds = 4, Vector3 color = null, bool rosettes = false)
    {
        var @base = color ?? Vector3.Create(0.3, 0.56, 0.22);
        // Lóbulos más marcados que la hoja suelta: se leen de lejos.
        var lp = LeafParams.Of(kind);
        LeafParams @params = (lp.Lobes > 0L) ? new LeafParams(width: lp.Width, a: lp.A, b: lp.B, lobes: lp.Lobes, lobeDepth: System.Math.Min(0.6, lp.LobeDepth * 1.6), fold: lp.Fold, curl: lp.Curl, samples: lp.Samples, lobePoints: lp.LobePoints) : rosettes ? new LeafParams(width: lp.Width * 1.45, a: lp.A, b: lp.B * 0.75, fold: lp.Fold, curl: lp.Curl, samples: lp.Samples) : lp;
        var leafMesh = LeafGeometryLib.BuildLeaf(@params, color: @base, petiole: 0.08);
        // Borde: q = distancia al nervio (0) o al borde (1), de la forma local.
        var edge = D.Build(new DartList<double>(), l2_ =>
        {
            for (long kLoop = 0; kLoop < leafMesh.VertexCount; kLoop++)
            {
                long k = kLoop;
                l2_.Add(((System.Func<double>)(() =>
                {
                    var p = leafMesh.Position(k);
                    double w = @params.HalfWidth(D.Clamp((double)p.X, 0.0, 1.0)) * System.Math.Cos(@params.Fold);
                    return (w < 1e-6) ? 0.0 : D.Clamp((double)(System.Math.Abs(p.Z) / w), 0.0, 1.0);
                }))());
            }
        });
        // Del verde azulado al lima amarillento (la referencia).
        // La roseta (§3.14 de vegetacion_matematica.md), del verde hondo al lima vivo de su referencia.
        Vector3 blueGreen = rosettes ? Vector3.Create(0.3, 0.58, 0.3) : Vector3.Create(0.17, 0.46, 0.33);
        Vector3 lime = rosettes ? Vector3.Create(0.86, 0.97, 0.44) : Vector3.Create(0.58, 0.72, 0.2);
        long cell = D.DivInt(size, tiles);
        const long ss = 2;
        long big = cell * ss;
        byte[] rgba = new byte[size * size * 4];
        DartList<DartList<Vector2>> outlines = new DartList<DartList<Vector2>>();
        var light = Vector3.Create(-0.45, 0.8, 0.4);
        light.Normalize();
        for (long v = 0; v < clumps + leaves; v++)
        {
            var rng = new DartRandom(seed * 1013 + v * 7 + kind.Index * 101);
            bool single = v >= clumps;
            long count = 15 + rng.NextInt(6L);
            // Leve giro: la mata vista un poco de costado (la hoja suelta, casi de
            // frente: se ve el pliegue del nervio).
            Matrix3 tilt = D.As<Matrix3>(single ? (object)(Matrix3.RotationX(0.12 + 0.1 * rng.NextDouble())) : (object)(Matrix3.RotationX(0.25 + 0.15 * rng.NextDouble()) * Matrix3.RotationY(rng.NextDouble() * 2L * System.Math.PI)));
            var b = new MeshBuilder();
            DartList<Vector3> tints = new DartList<Vector3>();
            if (single)
            {
                // Una hoja: el ancho y la hondura de los lóbulos varían por casilla;
                // el tono va del verde azulado al lima a lo largo de las variantes.
                long i = v - clumps;
                var vp = new LeafParams(width: @params.Width * (0.9 + 0.2 * rng.NextDouble()), a: @params.A, b: @params.B, lobes: @params.Lobes, lobeDepth: @params.LobeDepth * (0.85 + 0.3 * rng.NextDouble()), fold: @params.Fold, curl: @params.Curl, samples: @params.Samples, lobePoints: @params.LobePoints);
                var one = LeafGeometryLib.BuildLeaf(vp, color: @base, petiole: 0.08);
                ClusterGeometryLib.AppendLeaf(b, one, new LeafPlacement(Vector3.Create(-0.5, 0.0, 0.0), Vector3.Create(1.0, 0.0, 0.0), Vector3.Create(0.0, 1.0, 0.0), 1.0));
                double s = D.Clamp((double)(0.15 + ((0.75 * i) / System.Math.Max((double)1L, (double)(leaves - 1))) + (rng.NextDouble() - 0.5) * 0.1), 0.0, 1.0);
                var tint = blueGreen + ((lime - blueGreen) * s);
                for (long k = 0; k < one.VertexCount; k++)
                {
                    var p = one.Position(k);
                    double w = vp.HalfWidth(D.Clamp((double)p.X, 0.0, 1.0)) * System.Math.Cos(vp.Fold);
                    double q = (w < 1e-6) ? 0.0 : D.Clamp((double)(System.Math.Abs(p.Z) / w), 0.0, 1.0);
                    // Borde más claro y el nervio más oscuro.
                    tints.Add(tint * (0.92 + 0.3 * q * q) * ((q < 0.08) ? 0.8 : 1.0));
                }
            }
            // Arbusto de rosetas (§3.14 de vegetacion_matematica.md): la casilla es una roseta (§3.2: verticilos
            // de hojas en punta girados por el ángulo áureo) vista desde arriba,
            // con el anillo de afuera más verde azulado y el centro lima.
            DartList<LeafPlacement> placements = single ? new DartList<LeafPlacement>() : rosettes ? ClusterGeometryLib.RosetteLeaves(center: new Vector3(default(Vector3.CtorZero)), rings: DartList<long>.Of(new long[] { 7 + rng.NextInt(3L), 6 + rng.NextInt(2L), 4 + rng.NextInt(2L) }), leafSize: 0.5) : LeafAtlasLib.ClumpLeaves(count, rng);
            foreach (var p in placements)
            {
                ClusterGeometryLib.AppendLeaf(b, leafMesh, p);
                // Tinte por hoja: al azar en todo el rango, y las de arriba de la
                // mata (más altas) hacia el lima; en la roseta, los anillos de
                // adentro (más parados).
                double s = D.Clamp((double)(rosettes ? 0.1 + 0.25 * rng.NextDouble() + 0.9 * p.Axis.Y : 0.15 + 0.6 * rng.NextDouble() + 1.4 * p.Base.Y), 0.0, 1.0);
                var tint = blueGreen + ((lime - blueGreen) * s);
                for (long k = 0; k < leafMesh.VertexCount; k++)
                {
                    // El borde de la hoja, más claro que el centro.
                    tints.Add(tint * (0.92 + 0.3 * edge[k] * edge[k]));
                }
            }
            var m = b.Build();
            // Proyección: x, z → pantalla; y (hacia quien mira) → profundidad.
            long n = m.VertexCount;
            double[] sx = new double[n];
            double[] sy = new double[n];
            double[] sz = new double[n];
            var col = DartList<Vector3>.Filled(n, new Vector3(default(Vector3.CtorZero)));
            double lo = DartDouble.Infinity;
            double hi = -DartDouble.Infinity;
            for (long i = 0; i < n; i++)
            {
                var p = tilt.Transformed(m.Position(i));
                sx[i] = p.X;
                sy[i] = p.Z;
                sz[i] = p.Y;
                lo = System.Math.Min(lo, p.Y);
                hi = System.Math.Max(hi, p.Y);
            }
            for (long i = 0; i < n; i++)
            {
                var nn = tilt.Transformed(m.Normal(i));
                if (nn.Y < 0L)
                {
                    nn.Negate();
                }
                // dos caras: se ve la de arriba
                double lambert = System.Math.Max(0.0, nn.Dot(light));
                double ao = 0.62 + 0.38 * ((sz[i] - lo) / (hi - lo + 1e-9));
                // Contraste fuerte: el pliegue parte cada hoja en clara y oscura.
                double k = (0.3 + 0.95 * lambert * lambert + 0.1 * lambert) * ao;
                col[i] = tints[i] * k;
            }
            // Encuadre: la mata ocupa la casilla con un margen.
            double minX = DartDouble.Infinity;
            double maxX = -DartDouble.Infinity;
            double minY = DartDouble.Infinity;
            double maxY = -DartDouble.Infinity;
            for (long i = 0; i < n; i++)
            {
                minX = System.Math.Min(minX, sx[i]);
                maxX = System.Math.Max(maxX, sx[i]);
                minY = System.Math.Min(minY, sy[i]);
                maxY = System.Math.Max(maxY, sy[i]);
            }
            // Margen 1,18: el hexágono que abraza la mata sobresale hasta 1/cos 30°
            // (15 %) del círculo; con 1,06 (bastaba para el octágono) asomaba de
            // la casilla y leía la vecina.
            double span = System.Math.Max(maxX - minX, maxY - minY) * (single ? 1.06 : 1.18);
            double cx = (minX + maxX) / 2L;
            double cy = (minY + maxY) / 2L;
            double px(double x)
            {
                return (((x - cx) / span) + 0.5) * big;
            }
            double py(double y)
            {
                return (((y - cy) / span) + 0.5) * big;
            }
            double[] zbuf = new double[big * big];
            zbuf.FillRange(0L, big * big, -DartDouble.Infinity);
            var cbuf = DartList<Vector3>.Filled(big * big, null);
            // Qué hoja cubre cada punto (para la distancia al borde de cada una).
            int[] lbuf = new int[big * big];
            lbuf.FillRange(0L, big * big, -1L);
            long perLeaf = leafMesh.TriangleCount * 3;
            uint[] idx = m.Indices;
            for (long t = 0; t < idx.Length; t += 3L)
            {
                long a = (long)idx[t];
                long bb = (long)idx[t + 1];
                long c = (long)idx[t + 2];
                double x0 = px(sx[a]);
                double y0 = py(sy[a]);
                double x1 = px(sx[bb]);
                double y1 = py(sy[bb]);
                double x2 = px(sx[c]);
                double y2 = py(sy[c]);
                double area = (x1 - x0) * (y2 - y0) - (x2 - x0) * (y1 - y0);
                if (System.Math.Abs(area) < 1e-9)
                {
                    continue;
                }
                long ix0 = System.Math.Max(0L, D.Floor(System.Math.Min(x0, System.Math.Min(x1, x2))));
                long ix1 = System.Math.Min(big - 1, D.Ceil(System.Math.Max(x0, System.Math.Max(x1, x2))));
                long iy0 = System.Math.Max(0L, D.Floor(System.Math.Min(y0, System.Math.Min(y1, y2))));
                long iy1 = System.Math.Min(big - 1, D.Ceil(System.Math.Max(y0, System.Math.Max(y1, y2))));
                for (long y = iy0; y <= iy1; y++)
                {
                    for (long x = ix0; x <= ix1; x++)
                    {
                        double qx = x + 0.5;
                        double qy = y + 0.5;
                        double w0 = ((x1 - qx) * (y2 - qy) - (x2 - qx) * (y1 - qy)) / area;
                        double w1 = ((x2 - qx) * (y0 - qy) - (x0 - qx) * (y2 - qy)) / area;
                        double w2 = 1L - w0 - w1;
                        if (w0 < 0L || w1 < 0L || w2 < 0L)
                        {
                            continue;
                        }
                        double z = w0 * sz[a] + w1 * sz[bb] + w2 * sz[c];
                        long o = y * big + x;
                        if (z <= zbuf[o])
                        {
                            continue;
                        }
                        zbuf[o] = z;
                        cbuf[o] = (col[a] * w0) + (col[bb] * w1) + (col[c] * w2);
                        lbuf[o] = (int)(single ? 0L : D.DivInt(t, perLeaf));
                    }
                }
            }
            // Sombra de contacto: si lo que hay hacia la luz (en pantalla) está
            // bastante más arriba, este punto queda a la sombra de esa hoja.
            long lx = D.Round(((-light.X) * big * 0.035));
            long ly = D.Round(((-light.Z) * big * 0.035));
            var shaded = DartList<bool>.Filled(big * big, false);
            for (long y = 0; y < big; y++)
            {
                for (long x = 0; x < big; x++)
                {
                    long o = y * big + x;
                    if (cbuf[o] is null)
                    {
                        continue;
                    }
                    long xx = x - lx;
                    long yy = y - ly;
                    if (xx < 0 || yy < 0 || xx >= big || yy >= big)
                    {
                        continue;
                    }
                    if (zbuf[yy * big + xx] > zbuf[o] + 0.04)
                    {
                        shaded[o] = true;
                    }
                }
            }
            for (long o = 0; o < big * big; o++)
            {
                if (shaded[o])
                {
                    cbuf[o] = cbuf[o] * 0.68;
                }
            }
            // Bajar a la casilla: color promedio de lo cubierto; qué hoja (la de
            // la mayoría de las muestras); cubierta si la mayoría tiene hoja.
            long tx = D.Mod(v, tiles);
            long ty = D.DivInt(v, tiles);
            DartList<Vector2> pts = new DartList<Vector2>();
            int[] leafOf = new int[cell * cell];
            leafOf.FillRange(0L, cell * cell, -1L);
            for (long y = 0; y < cell; y++)
            {
                for (long x = 0; x < cell; x++)
                {
                    double r = 0.0;
                    double g = 0.0;
                    double bl = 0.0;
                    long hits = 0;
                    for (long dy = 0; dy < ss; dy++)
                    {
                        for (long dx = 0; dx < ss; dx++)
                        {
                            var c = cbuf[(y * ss + dy) * big + x * ss + dx];
                            if (c is null)
                            {
                                continue;
                            }
                            leafOf[y * cell + x] = (int)((long)lbuf[(y * ss + dy) * big + x * ss + dx]);
                            r += c.X;
                            g += c.Y;
                            bl += c.Z;
                            hits++;
                        }
                    }
                    long o = ((ty * cell + y) * size + tx * cell + x) * 4;
                    if (hits == 0)
                    {
                        continue;
                    }
                    rgba[o] = (byte)(D.Clamp(D.Round(((r / hits) * 255L)), 0L, 255L));
                    rgba[o + 1] = (byte)(D.Clamp(D.Round(((g / hits) * 255L)), 0L, 255L));
                    rgba[o + 2] = (byte)(D.Clamp(D.Round(((bl / hits) * 255L)), 0L, 255L));
                    if (hits * 2 >= ss * ss)
                    {
                        pts.Add(Vector2.Create((x + 0.5) / cell, (y + 0.5) / cell));
                    }
                    else
                    {
                        leafOf[y * cell + x] = (int)(-1L);
                    }
                }
            }
            // Alfa = distancia al borde de CADA hoja (SDF chico, §26.5): 0,5 en
            // el borde, sube hacia el centro de la hoja (1 a [sdfInside] píxeles)
            // y baja afuera (0 a [sdfOutside]). Un borde con otra hoja también es
            // borde: al subir el umbral (plano de canto) cada hoja se achica desde
            // su contorno hasta desaparecer, sin tramas.
            double[] din = LeafAtlasLib._chamfer(cell, (long i) =>
            {
                long id = (long)leafOf[i];
                if (id < 0)
                {
                    return true;
                }
                long x = D.Mod(i, cell);
                long y = D.DivInt(i, cell);
                foreach (var it3_ in DartList<(long, long)>.Unmodifiable(new (long, long)[] { (1L, 0L), (-1L, 0L), (0L, 1L), (0L, -1L) }))
                {
                    long dx = it3_.Item1;
                    long dy = it3_.Item2;
                    long xx = x + dx;
                    long yy = y + dy;
                    if (xx < 0 || yy < 0 || xx >= cell || yy >= cell)
                    {
                        return true;
                    }
                    if ((long)leafOf[yy * cell + xx] != id)
                    {
                        return true;
                    }
                }
                return false;
            });
            double[] dout = LeafAtlasLib._chamfer(cell, (long i) => (long)leafOf[i] >= 0);
            for (long i = 0; i < cell * cell; i++)
            {
                long x = D.Mod(i, cell);
                long y = D.DivInt(i, cell);
                long o = ((ty * cell + y) * size + tx * cell + x) * 4;
                double a = ((long)leafOf[i] >= 0) ? 0.5 + 0.5 * System.Math.Min(1.0, (din[i] + 0.5) / LeafAtlasLib.SdfInside) : 0.5 - 0.5 * System.Math.Min(1.0, dout[i] / LeafAtlasLib.SdfOutside);
                rgba[o + 3] = (byte)(D.Clamp(D.Round((a * 255L)), 0L, 255L));
            }
            if (single)
            {
                // Hexágono ajustado a la hoja (§3.9), con el borde del SDF de
                // afuera: pinta ~30 % menos hueco que el rectángulo (4 triángulos
                // en vez de 2; manda el sobredibujo).
                outlines.Add(LeafAtlasLib.EnclosingPolygon(pts, LeafAtlasLib.OutlineSides, pad: (LeafAtlasLib.SdfOutside + 1L) / cell));
            }
            else
            {
                outlines.Add(LeafAtlasLib.EnclosingPolygon(pts, LeafAtlasLib.OutlineSides, pad: 1.5 / cell));
            }
        }
        var frames = D.Build(new DartList<(DartList<Vector2> CoarseOutline, double Cx, double Cz, DartList<DartList<(double X, double Z)>> Halves, double Span)>(), l4_ =>
        {
            for (long i = 0; i < fronds; i++)
            {
                l4_.Add(LeafAtlasLib._bakeFrondTile(rgba, size, tiles, clumps + leaves + i, seed * 389 + i * 17));
            }
        });
        return new ClumpAtlas(size, tiles, rgba, outlines, clumpVariants: clumps, leafVariants: leaves, frondFrames: frames);
    }

    /// <summary>
    /// Una fronda de pino (§3.11) vista de arriba, plana (sin caída ni «V»:
    /// las pone la tarjeta), en la casilla [v]. Su color es el de sus agujas
    /// (la placa clara arriba) con un relieve suave: con la luz fuerte las
    /// ramillas se marcaban como costillas. El alfa es el SDF del contorno
    /// entero (el de la hoja suelta): de canto se achica desde los dientes.
    /// </summary>
    public static (DartList<Vector2> CoarseOutline, double Cx, double Cz, DartList<DartList<(double X, double Z)>> Halves, double Span) _bakeFrondTile(byte[] rgba, long size, long tiles, long v, long seed)
    {
        var rng = new DartRandom(seed);
        var m = ConiferGeometryLib.BuildFrond(new FrondParams(droop: 0.0, fold: 0.0, underColor: Vector3.Create(0.2, 0.44, 0.28), sideTwigs: 9 + rng.NextInt(3L), needleLength: 0.11 + 0.02 * rng.NextDouble(), sideShare: 0.66 + 0.08 * rng.NextDouble()), seed: seed);
        long cell = D.DivInt(size, tiles);
        const long ss = 2;
        long big = cell * ss;
        long n = m.VertexCount;
        double minX = DartDouble.Infinity;
        double maxX = -DartDouble.Infinity;
        double minZ = DartDouble.Infinity;
        double maxZ = -DartDouble.Infinity;
        for (long i = 0; i < n; i++)
        {
            var p = m.Position(i);
            minX = System.Math.Min(minX, p.X);
            maxX = System.Math.Max(maxX, p.X);
            minZ = System.Math.Min(minZ, p.Z);
            maxZ = System.Math.Max(maxZ, p.Z);
        }
        // Margen para el SDF de afuera.
        double span = System.Math.Max(maxX - minX, maxZ - minZ) * 1.06;
        double cx = (minX + maxX) / 2L;
        double cz = (minZ + maxZ) / 2L;
        var light = Vector3.Create(-0.45, 0.8, 0.4);
        light.Normalize();
        double[] sx = new double[n];
        double[] sy = new double[n];
        double[] sz = new double[n];
        var col = DartList<Vector3>.Filled(n, new Vector3(default(Vector3.CtorZero)));
        for (long i = 0; i < n; i++)
        {
            var p = m.Position(i);
            sx[i] = (((p.X - cx) / span) + 0.5) * big;
            sy[i] = (((p.Z - cz) / span) + 0.5) * big;
            sz[i] = p.Y;
            var nn = m.Normal(i);
            if (nn.Y < 0L)
            {
                nn.Negate();
            }
            float[] c = m.Colors;
            // Algo más hondo y frío que la fronda suelta: en el árbol entero el
            // lima la volvía amarilla (la referencia es verde hondo con las
            // puntas claras).
            col[i] = Vector3.Create((double)c[i * 4] * 0.82, (double)c[i * 4 + 1] * 0.9, (double)c[i * 4 + 2]) * (0.66 + 0.26 * System.Math.Max(0.0, nn.Dot(light)));
        }
        double[] zbuf = new double[big * big];
        zbuf.FillRange(0L, big * big, -DartDouble.Infinity);
        var cbuf = DartList<Vector3>.Filled(big * big, null);
        uint[] idx = m.Indices;
        for (long t = 0; t < idx.Length; t += 3L)
        {
            long a = (long)idx[t];
            long bb = (long)idx[t + 1];
            long c = (long)idx[t + 2];
            double x0 = sx[a];
            double y0 = sy[a];
            double x1 = sx[bb];
            double y1 = sy[bb];
            double x2 = sx[c];
            double y2 = sy[c];
            double area = (x1 - x0) * (y2 - y0) - (x2 - x0) * (y1 - y0);
            if (System.Math.Abs(area) < 1e-9)
            {
                continue;
            }
            long ix0 = System.Math.Max(0L, D.Floor(System.Math.Min(x0, System.Math.Min(x1, x2))));
            long ix1 = System.Math.Min(big - 1, D.Ceil(System.Math.Max(x0, System.Math.Max(x1, x2))));
            long iy0 = System.Math.Max(0L, D.Floor(System.Math.Min(y0, System.Math.Min(y1, y2))));
            long iy1 = System.Math.Min(big - 1, D.Ceil(System.Math.Max(y0, System.Math.Max(y1, y2))));
            for (long y = iy0; y <= iy1; y++)
            {
                for (long x = ix0; x <= ix1; x++)
                {
                    double qx = x + 0.5;
                    double qy = y + 0.5;
                    double w0 = ((x1 - qx) * (y2 - qy) - (x2 - qx) * (y1 - qy)) / area;
                    double w1 = ((x2 - qx) * (y0 - qy) - (x0 - qx) * (y2 - qy)) / area;
                    double w2 = 1L - w0 - w1;
                    if (w0 < 0L || w1 < 0L || w2 < 0L)
                    {
                        continue;
                    }
                    double z = w0 * sz[a] + w1 * sz[bb] + w2 * sz[c];
                    long o = y * big + x;
                    if (z <= zbuf[o])
                    {
                        continue;
                    }
                    zbuf[o] = z;
                    cbuf[o] = (col[a] * w0) + (col[bb] * w1) + (col[c] * w2);
                }
            }
        }
        long tx = D.Mod(v, tiles);
        long ty = D.DivInt(v, tiles);
        var cover = DartList<bool>.Filled(cell * cell, false);
        for (long y = 0; y < cell; y++)
        {
            for (long x = 0; x < cell; x++)
            {
                double r = 0.0;
                double g = 0.0;
                double bl = 0.0;
                long hits = 0;
                for (long dy = 0; dy < ss; dy++)
                {
                    for (long dx = 0; dx < ss; dx++)
                    {
                        var c = cbuf[(y * ss + dy) * big + x * ss + dx];
                        if (c is null)
                        {
                            continue;
                        }
                        r += c.X;
                        g += c.Y;
                        bl += c.Z;
                        hits++;
                    }
                }
                if (hits == 0)
                {
                    continue;
                }
                long o = ((ty * cell + y) * size + tx * cell + x) * 4;
                rgba[o] = (byte)(D.Clamp(D.Round(((r / hits) * 255L)), 0L, 255L));
                rgba[o + 1] = (byte)(D.Clamp(D.Round(((g / hits) * 255L)), 0L, 255L));
                rgba[o + 2] = (byte)(D.Clamp(D.Round(((bl / hits) * 255L)), 0L, 255L));
                cover[y * cell + x] = hits * 2 >= ss * ss;
            }
        }
        // El contorno de cada mitad: el polígono de [sides] rectas de apoyo
        // en direcciones parejas de 0° (hacia la punta) a 180° (hacia la
        // base), cerrado por el tallo; cada vértice es el cruce de dos rectas
        // vecinas (abraza siempre, nunca corta la fronda). Más el SDF de afuera.
        double lx(long x)
        {
            return cx + (((x + 0.5) / cell) - 0.5) * span;
        }
        double lz(long y)
        {
            return cz + (((y + 0.5) / cell) - 0.5) * span;
        }
        double pad = ((LeafAtlasLib.SdfOutside + 1L) / cell) * span;
        DartList<Vector2> pos = new DartList<Vector2>();
        DartList<Vector2> neg = new DartList<Vector2>();
        for (long i = 0; i < cell * cell; i++)
        {
            if (!cover[i])
            {
                continue;
            }
            double x = lx(D.Mod(i, cell));
            double z = lz(D.DivInt(i, cell));
            ((z >= 0L) ? pos : neg).Add(Vector2.Create(x, System.Math.Abs(z)));
            // El tallo es de las dos mitades.
            if (System.Math.Abs(z) < (span / cell))
            {
                ((z >= 0L) ? neg : pos).Add(Vector2.Create(x, 0.0));
            }
        }
        DartList<(double X, double Z)> half(DartList<Vector2> pts, long sides)
        {
            var h = D.Build(new DartList<double>(), l5_ =>
            {
                for (long kLoop = 0; kLoop < sides; kLoop++)
                {
                    long k = kLoop;
                    l5_.Add(((System.Func<double>)(() =>
                    {
                        double a = (k * System.Math.PI) / (sides - 1);
                        var u = Vector2.Create(System.Math.Cos(a), System.Math.Sin(a));
                        return pts.Map((Vector2 p) => p.Dot(u)).Reduce(System.Math.Max) + pad;
                    }))());
                }
            });
            var @out = DartList<(double X, double Z)>.Of(new (double X, double Z)[] { (X: h[0], Z: 0.0) });
            for (long k = 0; k + 1 < sides; k++)
            {
                double a0 = (k * System.Math.PI) / (sides - 1);
                double a1 = ((k + 1) * System.Math.PI) / (sides - 1);
                double c0 = System.Math.Cos(a0);
                double s0 = System.Math.Sin(a0);
                double c1 = System.Math.Cos(a1);
                double s1 = System.Math.Sin(a1);
                double det = c0 * s1 - s0 * c1;
                @out.Add((X: (h[k] * s1 - h[k + 1] * s0) / det, Z: (c0 * h[k + 1] - c1 * h[k]) / det));
            }
            // La última recta (180°) es x = −h: cierra en el tallo.
            @out.Add((X: -h[sides - 1], Z: 0.0));
            return @out;
        }
        double[] din = LeafAtlasLib._chamfer(cell, (long i) => !cover[i]);
        double[] dout = LeafAtlasLib._chamfer(cell, (long i) => cover[i]);
        // Color de la referencia (revisión del 2026-12-17): verde azulado
        // hondo y frío, y menta solo en el borde de afuera de la placa (los
        // dientes de la mitad de la punta). El relieve de cada aguja queda como
        // un ×0,75–1,15 sobre el tono.
        var teal = Vector3.Create(0.14, 0.34, 0.26);
        var mint = Vector3.Create(0.4, 0.66, 0.46);
        double meanG = 0.0;
        long nG = 0;
        for (long i = 0; i < cell * cell; i++)
        {
            if (!cover[i])
            {
                continue;
            }
            long x = D.Mod(i, cell);
            long y = D.DivInt(i, cell);
            meanG += (long)rgba[((ty * cell + y) * size + tx * cell + x) * 4 + 1];
            nG++;
        }
        meanG /= System.Math.Max((double)1L, (double)nG);
        for (long i = 0; i < cell * cell; i++)
        {
            long x = D.Mod(i, cell);
            long y = D.DivInt(i, cell);
            long o = ((ty * cell + y) * size + tx * cell + x) * 4;
            if (((long)rgba[o + 1] == 0) && ((long)rgba[o] == 0))
            {
                continue;
            }
            double relief = D.Clamp((double)((long)rgba[o + 1] / meanG), 0.75, 1.15);
            // Borde ancho y suave (~18 px de la casilla): fino se leía como un
            // trazo de neón.
            double rim = 1L - D.Clamp((double)((din[i] - 1L) / 18L), 0.0, 1.0);
            double outward = D.Clamp((double)((lx(x) - 0.2) / 0.5), 0.0, 1.0);
            double m2 = rim * rim * outward * 0.7;
            var c = (teal + ((mint - teal) * m2)) * relief;
            rgba[o] = (byte)(D.Clamp(D.Round((c.X * 255L)), 0L, 255L));
            rgba[o + 1] = (byte)(D.Clamp(D.Round((c.Y * 255L)), 0L, 255L));
            rgba[o + 2] = (byte)(D.Clamp(D.Round((c.Z * 255L)), 0L, 255L));
        }
        for (long i = 0; i < cell * cell; i++)
        {
            long x = D.Mod(i, cell);
            long y = D.DivInt(i, cell);
            long o = ((ty * cell + y) * size + tx * cell + x) * 4;
            double a = cover[i] ? 0.5 + 0.5 * System.Math.Min(1.0, (din[i] + 0.5) / LeafAtlasLib.SdfInside) : 0.5 - 0.5 * System.Math.Min(1.0, dout[i] / LeafAtlasLib.SdfOutside);
            rgba[o + 3] = (byte)(D.Clamp(D.Round((a * 255L)), 0L, 255L));
        }
        return D.Let<(double, double, double, DartList<DartList<(double X, double Z)>>, DartList<Vector2>), (DartList<Vector2> CoarseOutline, double Cx, double Cz, DartList<DartList<(double X, double Z)>> Halves, double Span)>((cx, cz, span, DartList<DartList<(double X, double Z)>>.Of(new DartList<(double X, double Z)>[]
        {
            half(pos, 4L),
            half(neg, 4L),
        }), LeafAtlasLib.EnclosingPolygon(D.Build(new DartList<Vector2>(), l6_ =>
        {
            l6_.AddAll(pos);
            foreach (var q in neg)
            {
                l6_.Add(Vector2.Create(q.X, -q.Y));
            }
        }), LeafAtlasLib.OutlineSides, pad: pad)), static r_ => (CoarseOutline: r_.Item5, Cx: r_.Item1, Cz: r_.Item2, Halves: r_.Item4, Span: r_.Item3));
    }

    /// <summary>
    /// Polígono convexo de [sides] lados que encierra todos los [pts]: la
    /// intersección de los semiplanos de apoyo en [sides] direcciones
    /// parejas (siempre abraza, nunca corta una hoja).
    /// </summary>
    public static DartList<Vector2> EnclosingPolygon(DartList<Vector2> pts, long sides, double pad = 0.0)
    {
        var h = D.Build(new DartList<double>(), l7_ =>
        {
            for (long kLoop = 0; kLoop < sides; kLoop++)
            {
                long k = kLoop;
                l7_.Add(((System.Func<double>)(() =>
                {
                    double a = (k * 2 * System.Math.PI) / sides;
                    var u = Vector2.Create(System.Math.Cos(a), System.Math.Sin(a));
                    return pts.Map((Vector2 p) => p.Dot(u)).Reduce(System.Math.Max) + pad;
                }))());
            }
        });
        return D.Build(new DartList<Vector2>(), l8_ =>
        {
            for (long kLoop = 0; kLoop < sides; kLoop++)
            {
                long k = kLoop;
                l8_.Add(((System.Func<Vector2>)(() =>
                {
                    // Cruce de las rectas k y k+1: u_k·p = h_k.
                    double a0 = (k * 2 * System.Math.PI) / sides;
                    double a1 = ((k + 1) * 2 * System.Math.PI) / sides;
                    double c0 = System.Math.Cos(a0);
                    double s0 = System.Math.Sin(a0);
                    double c1 = System.Math.Cos(a1);
                    double s1 = System.Math.Sin(a1);
                    double det = c0 * s1 - s0 * c1;
                    double h0 = h[k];
                    double h1 = h[D.Mod((k + 1), sides)];
                    return Vector2.Create((h0 * s1 - h1 * s0) / det, (c0 * h1 - c1 * h0) / det);
                }))());
            }
        });
    }
}
