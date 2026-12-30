// Traducido de features/scenery/data/mesh_arrays.dart.
#nullable disable
namespace Worldloom.Features.Scenery.Data;


/// <summary>
/// Una malla en arreglos planos (posición, normal, color rgba, uv,
/// índices), para armarse en un isolate y probarse sin motor gráfico.
///
/// El alfa del color le dice a `scenery.fmat` qué es cada vértice:
/// 1 color liso (bayas), 0,9 hojas (tarjetas de la copa), 0,85 hojas de
/// plano con atlas (§26.5), 0,6 piedra,
/// 0,3 corteza. En las hojas, el uv dice qué recortar ([leafKeeps]).
/// </summary>
public partial class MeshArraysOfMeshArrays
{
    public readonly float[] Positions;
    public readonly float[] Normals;
    public readonly float[] Colors;
    public readonly float[] Uvs;
    public readonly uint[] Indices;

    public MeshArraysOfMeshArrays(float[] positions, float[] normals, float[] colors, float[] uvs, uint[] indices)
    {
        this.Positions = positions;
        this.Normals = normals;
        this.Colors = colors;
        this.Uvs = uvs;
        this.Indices = indices;
    }

    public long VertexCount
    {
        get => D.DivInt(Positions.Length, 3);
    }

    public long TriangleCount
    {
        get => D.DivInt(Indices.Length, 3);
    }

    public bool IsEmpty
    {
        get => Indices.IsEmpty;
    }

    public Vector3 Position(long i)
    {
        return Vector3.Create((double)Positions[i * 3], (double)Positions[i * 3 + 1], (double)Positions[i * 3 + 2]);
    }

    public Vector3 Normal(long i)
    {
        return Vector3.Create((double)Normals[i * 3], (double)Normals[i * 3 + 1], (double)Normals[i * 3 + 2]);
    }
}

/// <summary>Marcas del alfa del color (ver [MeshArrays]).</summary>
public static partial class SurfaceMark
{
    public const double Plain = 1.0;
    public const double Leaves = 0.9;
    /// <summary>
    /// Hojas de plano con atlas (roble, §26.5): el uv es del atlas de
    /// matas y el recorte es su alfa (SDF), no [leafKeeps].
    /// </summary>
    public const double CardLeaves = 0.85;
    /// <summary>
    /// Hoja suelta de cerca (`vegetacion_matematica.md` §3.9): un quad con
    /// una hoja del atlas; mismo camino del shader que [cardLeaves].
    /// </summary>
    public const double SingleLeaf = 0.83;
    /// <summary>
    /// Mata de fondo (§3.9): la parte de las matas que se queda detrás de
    /// las hojas sueltas de cerca, para que la copa no se vea rala.
    /// </summary>
    public const double CardBacking = 0.86;
    /// <summary>
    /// Fronda de pino de plano (`vegetacion_matematica.md` §3.11): plano
    /// fijo con atlas, como la hoja suelta, pero sin el fundido de cerca
    /// (≥ 0,84) ni el giro hacia la cámara (&lt; 0,845).
    /// </summary>
    public const double FrondCard = 0.842;
    public const double Stone = 0.6;
    public const double Bark = 0.3;
    /// <summary>
    /// Pieza facetada de copa (`vegetacion_matematica.md` §3.16): hoja sin
    /// recorte ni atlas. El uv lleva la fase (u) y el peso (v) del vaivén
    /// de la pieza entera.
    /// </summary>
    public const double FacetLeaves = 0.92;
    /// <summary>
    /// Madera recién cortada (la muesca, el tocón y las puntas de los
    /// troncos, `recursos.md` §5.11.6): color liso como [plain] (&gt; 0,97 en
    /// el shader), pero en la sombra guarda su tibieza (la savia clara no
    /// se lava de gris azulado).
    /// </summary>
    public const double CutWood = 0.985;

    /// <summary>
    /// Si la marca [a] es de un plano de atlas (mata, mata de fondo u hoja
    /// suelta): el mismo corte del shader (0,8–0,875).
    /// </summary>
    public static bool IsCard(double a)
    {
        return a > 0.8 && a < 0.875;
    }
}

/// <summary>Formas de recorte de una tarjeta de hojas (`scenery_v2.md` §12).</summary>
public static partial class LeafShape
{
    /// <summary>Racimo de hoja ancha: borde festoneado de hojas.</summary>
    public const long Cluster = 0;
    /// <summary>Rama de pino: larga, aserrada y en punta.</summary>
    public const long Needles = 1;
    /// <summary>Fronda de helecho: larga, con folíolos.</summary>
    public const long Frond = 2;
    /// <summary>
    /// Piso de pino en abanico o pluma (§17): angosto en la base, ancho
    /// afuera, con dientes de sierra que apuntan a la punta.
    /// </summary>
    public const long Fan = 3;
    /// <summary>
    /// Rama de pino (§25): nervio central y muchas agujas sueltas con
    /// huecos entre ellas.
    /// </summary>
    public const long Sprig = 4;
    /// <summary>Roseta (§25): 6–10 hojas en punta desde el centro, con huecos.</summary>
    public const long Rosette = 5;
}

/// <summary>Arma una [MeshArrays] de a vértices y triángulos.</summary>
public partial class MeshBuilder
{
    public readonly DartList<double> _pos = new DartList<double>();
    public readonly DartList<double> _nor = new DartList<double>();
    public readonly DartList<double> _col = new DartList<double>();
    public readonly DartList<double> _uv = new DartList<double>();
    public readonly DartList<long> _idx = new DartList<long>();

    public long VertexCount
    {
        get => D.DivInt(_pos.Length, 3);
    }

    public long TriangleCount
    {
        get => D.DivInt(_idx.Length, 3);
    }

    public long Vertex(Vector3 p, Vector3 n, Vector3 c, double mark, double u = 0.0, double v = 0.0)
    {
        _pos.AddAll(DartList<double>.Of(new double[] { p.X, p.Y, p.Z }));
        _nor.AddAll(DartList<double>.Of(new double[] { n.X, n.Y, n.Z }));
        _col.AddAll(DartList<double>.Of(new double[] { c.X, c.Y, c.Z, mark }));
        _uv.AddAll(DartList<double>.Of(new double[] { u, v }));
        return VertexCount - 1;
    }

    public void Triangle(long a, long b, long c)
    {
        _idx.AddAll(DartList<long>.Of(new long[] { a, b, c }));
    }

    public Vector3 PositionOf(long i)
    {
        return Vector3.Create(_pos[i * 3], _pos[i * 3 + 1], _pos[i * 3 + 2]);
    }

    /// <summary>Agrega otra malla entera.</summary>
    public void Append(MeshArraysOfMeshArrays m)
    {
        long first = VertexCount;
        _pos.AddAll(D.Wide(m.Positions));
        _nor.AddAll(D.Wide(m.Normals));
        _col.AddAll(D.Wide(m.Colors));
        _uv.AddAll(D.Wide(m.Uvs));
        _idx.AddAll(D.Wide(m.Indices).Map((long i) => i + first));
    }

    public MeshArraysOfMeshArrays Build()
    {
        return new MeshArraysOfMeshArrays(DartTyped.Float32ListFromList(_pos), DartTyped.Float32ListFromList(_nor), DartTyped.Float32ListFromList(_col), DartTyped.Float32ListFromList(_uv), DartTyped.Uint32ListFromList(_idx));
    }
}
public static partial class MeshArraysLib2
{
    /// <summary>Variantes de recorte por forma (se guardan en el uv).</summary>
    public const long LeafSeeds = 16;

    /// <summary>
    /// uv de la esquina ([x], [y] en −1..1) de una tarjeta de forma [shape]
    /// con variante [seed] (0..[leafSeeds) − 1): la parte entera lleva la
    /// forma y la variante, la fracción la esquina. Igual en `scenery.fmat`.
    /// </summary>
    public static (double, double) LeafUv(double x, double y, long shape, long seed)
    {
        return (x + 4.0 * seed, y + 4.0 * shape);
    }

    /// <summary>
    /// Si el punto (u, v) de una tarjeta de hojas queda dentro del recorte.
    /// La misma cuenta que `LeafKeeps` en `scenery.fmat` (el impostor la usa
    /// para pintarse igual).
    /// </summary>
    public static bool LeafKeeps(double u, double v)
    {
        double si = System.Math.Floor((double)((u + 2L) / 4L));
        double shape = System.Math.Floor((double)((v + 2L) / 4L));
        double x = u - 4L * si;
        double y = v - 4L * shape;
        double s = si / MeshArraysLib2.LeafSeeds;
        if (shape < 0.5)
        {
            // Racimo (§17): 7–10 hojas en punta alrededor, con dientes chicos.
            double r = System.Math.Sqrt(x * x + y * y);
            double a = System.Math.Atan2(y, x);
            double lobes = 7L + System.Math.Floor((double)(s * 4L));
            double tip = D.Pow(System.Math.Abs(System.Math.Cos(0.5 * lobes * a + 6.283 * s)), 2.5);
            double edge = 0.6 + 0.32 * tip + 0.04 * System.Math.Sin(17L * a + 29.3 * s);
            return r < edge;
        }
        // A lo largo de x: de la base (−1) a la punta (1).
        double t = x * 0.5 + 0.5;
        double hash(double id)
        {
            double h = System.Math.Sin(id * 12.9898 + s * 78.233) * 43758.5453;
            return h - System.Math.Floor((double)h);
        }
        if (shape > 4.5)
        {
            double r = System.Math.Sqrt(x * x + y * y);
            if (r < 0.14)
            {
                return true;
            }
            double k = 6L + System.Math.Floor((double)(s * 5L));
            double seg = (2L * System.Math.PI) / k;
            double a = D.Mod((System.Math.Atan2(y, x) + s * 2L * System.Math.PI), (2L * System.Math.PI));
            double id = System.Math.Floor((double)((a / seg) + 0.5));
            double d = a - id * seg;
            id = D.Mod(id, k);
            double l = 0.78 + 0.22 * hash(id);
            double q = r / l;
            if (q > 1L || System.Math.Cos(d) < 0L)
            {
                return false;
            }
            double hw = 0.34 * l * D.Pow(System.Math.Sin(System.Math.PI * q), 0.75);
            return System.Math.Abs((r * System.Math.Sin(d))) < hw;
        }
        if (shape > 3.5)
        {
            double ay = System.Math.Abs(y);
            double env = 0.95 * D.Pow(System.Math.Sin(System.Math.PI * D.Clamp((double)(t * 0.92 + 0.04), 0.0, 1.0)), 0.55) * (1L - 0.35 * t * t);
            if (ay > env)
            {
                return false;
            }
            if (ay < 0.07)
            {
                return true;
            }
            double u2 = t * 3.6 - ay * 3.0 + s * 3L;
            double id = System.Math.Floor((double)u2);
            double len = 0.7 + 0.3 * hash(id);
            if (ay > env * len)
            {
                return false;
            }
            return u2 - id < 0.78 + 0.12 * (1L - ay);
        }
        if (shape < 1.5)
        {
            double w2 = 0.75 * (1L - D.Pow(t, 2.2)) * (0.7 + 0.3 * System.Math.Abs(System.Math.Sin(x * 14L + s * 6.283)));
            return System.Math.Abs(y) < w2;
        }
        if (shape < 2.5)
        {
            double w2 = 0.58 * (1L - t * t) * (0.55 + 0.45 * System.Math.Abs(System.Math.Sin(x * 9L + s * 6.283)));
            return System.Math.Abs(y) < w2;
        }
        double saw = t * 6L + s * 3L - System.Math.Floor((double)(t * 6L + s * 3L));
        double w = 0.95 * D.Pow(t, 0.45) * (1L - D.Pow(t, 5L)) * (0.62 + 0.38 * saw);
        return System.Math.Abs(y) < w;
    }

    /// <summary>
    /// La malla que da sombra por una pieza de la tala (`recursos.md` §5.11):
    /// la misma, con la corteza y la madera (marca &lt; 0,45) metidas [by] hacia
    /// adentro por su normal. Si la sombra la da la misma superficie que se
    /// ve, el mapa de sombras la tapa a sí misma (rayas negras por el tronco
    /// y las raíces al hachar, 2026-12-17). Los árboles de pie ya la daban con
    /// el sustituto simple, que queda adentro del tronco.
    /// </summary>
    public static MeshArraysOfMeshArrays ShadowInset(MeshArraysOfMeshArrays m, double by = 0.025)
    {
        float[] pos = DartTyped.Float32ListFromList(m.Positions);
        for (long i = 0; i < m.VertexCount; i++)
        {
            if ((double)m.Colors[i * 4 + 3] >= 0.45)
            {
                continue;
            }
            var n = m.Normal(i);
            double l = n.Length;
            if (l < 1e-9)
            {
                continue;
            }
            for (long k = 0; k < 3; k++)
            {
                pos[i * 3 + k] = (float)((double)pos[i * 3 + k] - (((double)m.Normals[i * 3 + k] / l) * by));
            }
        }
        return new MeshArraysOfMeshArrays(pos, m.Normals, m.Colors, m.Uvs, m.Indices);
    }
}
