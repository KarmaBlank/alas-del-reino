// Traducido de features/vegetation/domain/grass_tile_grid.dart.
#nullable disable
namespace Worldloom.Features.Vegetation.Domain;


public partial class GrassTileGrid
{
    /// <summary>Cuadros del terreno por lado de una tesela.</summary>
    public const long TileQuads = 2;
    public readonly double Radius;
    public readonly long QuadsPerSide;
    public readonly long TilesPerSide;

    public GrassTileGrid(double radius, long maxLevel, long patchResolution)
    {
        this.Radius = radius;
        this.QuadsPerSide = (D.Shl(1L, maxLevel)) * patchResolution;
        this.TilesPerSide = D.DivInt(((D.Shl(1L, maxLevel)) * patchResolution), TileQuads);
    }

    /// <summary>Lado de un cuadro en coordenadas de la cara (de -1 a 1).</summary>
    public double QuadStep
    {
        get => (double)2 / QuadsPerSide;
    }

    /// <summary>Identificador único de una tesela.</summary>
    public long Id(long face, long ti, long tj)
    {
        return (face * TilesPerSide + ti) * TilesPerSide + tj;
    }

    public (long Face, long Ti, long Tj) Decode(long id)
    {
        long tj = D.Mod(id, TilesPerSide);
        long rest = D.DivInt(id, TilesPerSide);
        return (Face: D.DivInt(rest, TilesPerSide), Ti: D.Mod(rest, TilesPerSide), Tj: tj);
    }

    /// <summary>
    /// Dirección unitaria del vértice (i, j) de la rejilla de la cara (en
    /// cuadros, de 0 a [quadsPerSide]).
    /// </summary>
    public Vector3 VertexDirection(long face, long i, long j)
    {
        return new PatchKey(face, 0L, 0L, 0L).Direction((-1L) + i * QuadStep, (-1L) + j * QuadStep);
    }

    /// <summary>
    /// Coordenadas (u, v) de [dir] en la cara [face] (pueden salir de -1..1
    /// si el punto está en otra cara; la proyección sigue siendo continua).
    /// Inversa de [cubeToSphere] por Newton.
    ///
    /// Fuera de |u|, |v| ≤ 1,2 la raíz de [cubeToSphere] se vuelve negativa
    /// y Newton daba NaN: un punto de la cara vecina con el arranque
    /// gnomónico más allá de eso (~10 % del planeta pasa el filtro de
    /// [around]) mataba la revisión del pasto y lo dejaba quieto
    /// (2026-12-17). Arranque y pasos quedan dentro de ±[_uvLimit].
    /// </summary>
    public (double, double) FaceCoords(long face, Vector3 dir)
    {
        (Vector3 A, Vector3 B, Vector3 N) f = TerrainLodLib.CubeFaces[face];
        double dn = dir.Dot(f.N);
        double u = D.Clamp((double)(dir.Dot(f.A) / dn), -GrassTileGridLib._uvLimit, GrassTileGridLib._uvLimit);
        double v = D.Clamp((double)(dir.Dot(f.B) / dn), -GrassTileGridLib._uvLimit, GrassTileGridLib._uvLimit);
        var key = new PatchKey(face, 0L, 0L, 0L);
        for (long it = 0; it < 5; it++)
        {
            var p = key.Direction(u, v);
            const double h = 0.00001;
            var du = (key.Direction(u + h, v) - p) / h;
            var dv = (key.Direction(u, v + h) - p) / h;
            var r = dir - p;
            // Mínimos cuadrados 2×2: (Jᵀ J) δ = Jᵀ r.
            double a11 = du.Dot(du);
            double a12 = du.Dot(dv);
            double a22 = dv.Dot(dv);
            double b1 = du.Dot(r);
            double b2 = dv.Dot(r);
            double det = a11 * a22 - a12 * a12;
            if (System.Math.Abs(det) < 1e-20)
            {
                break;
            }
            u = D.Clamp((double)(u + ((a22 * b1 - a12 * b2) / det)), -GrassTileGridLib._uvLimit, GrassTileGridLib._uvLimit);
            v = D.Clamp((double)(v + ((a11 * b2 - a12 * b1) / det)), -GrassTileGridLib._uvLimit, GrassTileGridLib._uvLimit);
        }
        return (u, v);
    }

    /// <summary>
    /// Las teselas cuyo centro queda a menos de [reach] (medido sobre el
    /// suelo) de [player], con su distancia.
    ///
    /// Recorre solo las caras que pueden tocar el círculo; dentro de cada
    /// una mide con la métrica local (precisa de sobra a esta escala).
    /// </summary>
    public DartList<(double Distance, long Id)> Around(Vector3 player, double reach)
    {
        var dir = player.Normalized();
        DartList<(double Distance, long Id)> @out = new DartList<(double Distance, long Id)>();
        for (long face = 0; face < 6; face++)
        {
            // Más de ~60° de la cara: el círculo (de decenas de u en un planeta
            // de 12 500) no la toca.
            if (dir.Dot(TerrainLodLib.CubeFaces[face].N) < 0.5)
            {
                continue;
            }
            var (u, v) = FaceCoords(face, dir);
            // Muy afuera de la cara (miles de u del borde, el alcance es de
            // decenas): no tiene teselas cerca.
            if (System.Math.Abs(u) > 1.1 || System.Math.Abs(v) > 1.1)
            {
                continue;
            }
            double tileStep = QuadStep * TileQuads;
            // Posición del viajero en teselas.
            double tu = (u + 1L) / tileStep;
            double tv = (v + 1L) / tileStep;
            var key = new PatchKey(face, 0L, 0L, 0L);
            var here = key.Direction(u, v);
            var along = (key.Direction(u + tileStep, v) - here) * Radius;
            var across = (key.Direction(u, v + tileStep) - here) * Radius;
            long span = D.Ceil((reach / System.Math.Min(along.Length, across.Length))) + 1;
            long i0 = System.Math.Max(0L, D.Floor(tu) - span);
            long i1 = System.Math.Min(TilesPerSide - 1, D.Floor(tu) + span);
            long j0 = System.Math.Max(0L, D.Floor(tv) - span);
            long j1 = System.Math.Min(TilesPerSide - 1, D.Floor(tv) + span);
            if (i0 > i1 || j0 > j1)
            {
                continue;
            }
            double aa = along.Dot(along);
            double ab = along.Dot(across);
            double bb = across.Dot(across);
            double reach2 = reach * reach;
            for (long i = i0; i <= i1; i++)
            {
                double di = i + 0.5 - tu;
                for (long j = j0; j <= j1; j++)
                {
                    double dj = j + 0.5 - tv;
                    double d2 = di * di * aa + 2L * di * dj * ab + dj * dj * bb;
                    if (d2 < reach2)
                    {
                        @out.Add((Distance: System.Math.Sqrt(d2), Id: Id(face, i, j)));
                    }
                }
            }
        }
        return @out;
    }
}

/// <summary>
/// Los tres anillos de la hierba v2 y su histéresis (`grass_v2.md`).
///
/// Una tesela solo cambia de anillo donde las briznas que la versión más
/// rala no tiene ya se desvanecieron en el shader: el cambio no se ve.
/// </summary>
public partial class GrassRings
{
    /// <summary>Hasta dónde va cada versión (centro de la tesela al viajero, u).</summary>
    public readonly double Near;
    /// <summary>Hasta dónde va cada versión (centro de la tesela al viajero, u).</summary>
    public readonly double Full;
    /// <summary>Hasta dónde va cada versión (centro de la tesela al viajero, u).</summary>
    public readonly double Mid;
    /// <summary>Hasta dónde va cada versión (centro de la tesela al viajero, u).</summary>
    public readonly double Far;
    /// <summary>
    /// Histéresis: se pasa a la más densa al bajar de `límite - margen/2` y a
    /// la más rala al pasar `límite + margen/2`.
    /// </summary>
    public readonly double Margin;

    public GrassRings(double near = 8.0, double full = 16.0, double mid = 36.0, double far = 52.0, double margin = 0.6)
    {
        this.Near = near;
        this.Full = full;
        this.Mid = mid;
        this.Far = far;
        this.Margin = margin;
    }

    /// <summary>
    /// 0 completa de cerca (hojas en más tramos), 1 completa, 2 media,
    /// 3 rala, -1 fuera. [current]: el anillo que tiene
    /// ahora (para la histéresis).
    /// </summary>
    public long RingFor(double distance, long current, double stretch = 1.0)
    {
        double edge(double limit, long ring)
        {
            return (current >= 0 && current <= ring) ? limit + (Margin / 2L) : limit - (Margin / 2L);
        }
        if (distance < edge(Near, 0L))
        {
            return 0;
        }
        if (distance < edge(Full, 1L))
        {
            return 1;
        }
        if (distance < edge(Mid, 2L))
        {
            return 2;
        }
        if (distance < edge(Far * stretch, 3L))
        {
            return 3;
        }
        return -1;
    }
}
public static partial class GrassTileGridLib
{
    /// <summary>
    /// La rejilla de teselas de la hierba v2 (`grass_v2.md`): cada tesela son
    /// 2×2 cuadros de la rejilla del terreno más fino, así cada brizna se apoya
    /// en el mismo triángulo que dibuja el terreno.
    ///
    /// Dart puro: decide qué teselas van alrededor del viajero y en qué anillo
    /// (completa, media o rala).
    /// Hasta dónde se busca (u, v) fuera de la cara: ahí la proyección del
    /// cubo a la esfera sigue definida.
    /// </summary>
    public const double _uvLimit = 1.2;
}
