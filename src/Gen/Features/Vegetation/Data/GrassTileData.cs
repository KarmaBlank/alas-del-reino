// Traducido de features/vegetation/data/grass_tile_data.dart.
#nullable disable
namespace Worldloom.Features.Vegetation.Data;

public static partial class GrassTileDataLib
{
    /// <summary>Floats por tesela en [buildGrassTile].</summary>
    public const long GrassTileFloats = 32;
    /// <summary>
    /// Cuánto se entierra una tesela de hierba escondida: más que el hoyo
    /// más hondo (12 u) y que el parche hundido (12,3 u), `picar.md` §1.
    /// </summary>
    public const double GrassBuryDepth = 16.0;

    /// <summary>
    /// Lo que necesita la GPU para dibujar una tesela de hierba v2
    /// (`grass_v2.md`), en [grassTileFloats] floats:
    ///
    /// - 0..15: la matriz de la instancia (columnas): x = un cuadro de la
    ///   rejilla en la dirección i, y = "arriba" unitario, z = un cuadro en la
    ///   dirección j, origen = el vértice (0, 0) sobre el suelo.
    /// - 16..27: las 9 alturas de la rejilla 3×3 respecto del origen (orden
    ///   h00 h10 h20 h01 | h11 h21 h02 h12 | h22), densidad y máscara, alto
    ///   relativo y, al final, el momento en que apareció (lo pone el dibujo).
    ///   Densidad y máscara van juntas ([packGrassDensity]): la parte entera
    ///   es la máscara de [grassOpenMask], la fraccionaria la densidad.
    /// - 28..31: color del prado (rgb) y 1.
    ///
    /// Devuelve null si ahí no crece hierba (agua, playa, roca, nieve…).
    ///
    /// [openings]: sin briznas ni flores donde una cueva abrió el suelo
    /// ([grassOpenMask]).
    /// </summary>
    public static float[] BuildGrassTile(TerrainSampler sampler, GrassTileGrid grid, long tileId, SurfaceOpenings openings = null)
    {
        (long Face, long Ti, long Tj) t = grid.Decode(tileId);
        long i0 = t.Ti * GrassTileGrid.TileQuads;
        long j0 = t.Tj * GrassTileGrid.TileQuads;
        double radius = sampler.Config.Radius;
        double maxElevation = sampler.Config.MaxElevation;
        // Bioma y color del centro.
        var center = grid.VertexDirection(t.Face, i0 + 1, j0 + 1);
        var s = sampler.Sample(center.X, center.Y, center.Z);
        (double Density, double Height)? grassy = GrassPatchBuilderLib.Grassiness.Get(s.Biome);
        if (grassy is null)
        {
            return null;
        }
        float[] @out = new float[GrassTileDataLib.GrassTileFloats];
        var heights = DartList<double>.Filled(9L, 0.0);
        for (long j = 0; j <= 2; j++)
        {
            for (long i = 0; i <= 2; i++)
            {
                var d = grid.VertexDirection(t.Face, i0 + i, j0 + j);
                heights[j * 3 + i] = radius + sampler.Elevation(d.X, d.Y, d.Z) * maxElevation;
            }
        }
        double @base = heights[0];
        var d00 = grid.VertexDirection(t.Face, i0, j0);
        var d20 = grid.VertexDirection(t.Face, i0 + 2, j0);
        var d02 = grid.VertexDirection(t.Face, i0, j0 + 2);
        var origin = d00 * @base;
        var along = ((d20 * @base) - origin) / 2.0;
        var across = ((d02 * @base) - origin) / 2.0;
        var up = along.Cross(across);
        up.Normalize();
        // Hacia afuera del planeta (x × z puede salir al revés según la cara).
        if (up.Dot(d00) < 0L)
        {
            up.Negate();
        }
        void column(long c, double x, double y, double z)
        {
            @out[c * 4] = (float)(x);
            @out[c * 4 + 1] = (float)(y);
            @out[c * 4 + 2] = (float)(z);
            @out[c * 4 + 3] = (float)((c == 3) ? 1.0 : 0.0);
        }
        column(0L, along.X, along.Y, along.Z);
        column(1L, up.X, up.Y, up.Z);
        column(2L, across.X, across.Y, across.Z);
        column(3L, origin.X, origin.Y, origin.Z);
        for (long k = 0; k < 9; k++)
        {
            @out[16 + k] = (float)(heights[k] - @base);
        }
        long mask = (openings is null) ? 0L : GrassTileDataLib.GrassOpenMask(openings, origin, along, across, up, D.Build(new DartList<double>(), l1_ =>
        {
            foreach (double h in heights)
            {
                l1_.Add(h - @base);
            }
        }));
        // Toda abierta: no hay pasto.
        if (mask == 0xFFFF)
        {
            return null;
        }
        @out[25] = (float)(GrassTileDataLib.PackGrassDensity(grassy.Value.Density * (0.7 + 0.3 * s.Moisture), mask));
        @out[26] = (float)(grassy.Value.Height);
        @out[27] = (float)(0.0);
        @out[28] = (float)(s.Color.R);
        @out[29] = (float)(s.Color.G);
        @out[30] = (float)(s.Color.B);
        @out[31] = (float)(1.0);
        return @out;
    }

    /// <summary>
    /// Densidad (0..1) y máscara de [grassOpenMask] en un número: la máscara
    /// entera y la densidad en la fracción (con 16 bits de máscara quedan 8
    /// de fracción en un float32: pasos de 1/256).
    /// </summary>
    public static double PackGrassDensity(double density, long mask)
    {
        return mask + D.Clamp((double)density, 0.0, 0.996);
    }

    /// <summary>
    /// Las celdas de la tesela sin pasto porque una cueva abrió el suelo
    /// (el dueño vio un piso de pasto colgado sobre una grieta, 2026-12-17):
    /// 4 × 4 celdas de medio cuadro, bit `cj * 4 + ci`.
    ///
    /// Mira 13 × 13 puntos (cada cuarto de cuadro, ~0,3 u; una celda más
    /// allá de cada borde: el hueco puede empezar en la tesela de al lado y
    /// quedaba una franja de pasto colgada, 2026-12-28) sobre el mismo
    /// suelo de facetas que dibuja el shader; una celda se apaga si alguno de
    /// sus puntos (bordes incluidos) está abierto, y también sus vecinas
    /// (una brizna junto al borde de la celda puede caer en la grieta entre
    /// dos puntos). Lejos de toda boca, una sola pregunta.
    /// </summary>
    public static long GrassOpenMask(SurfaceOpenings openings, Vector3 origin, Vector3 along, Vector3 across, Vector3 up, DartList<double> h)
    {
        var center = origin + along + across + (up * h[4]);
        double reach = (along + across).Length * 1.8;
        if (!openings.AnyNear(center.X, center.Y, center.Z, reach))
        {
            return 0;
        }
        // Los puntos −2..10 (0..8 son los de la tesela) y las celdas −1..4.
        const long side = 13;
        var open = DartList<bool>.Filled(side * side, false);
        bool any = false;
        for (long sj = 0; sj < side; sj++)
        {
            for (long si = 0; si < side; si++)
            {
                double a = (double)(si - 2) / 4;
                double b = (double)(sj - 2) / 4;
                var p = GrassTileDataLib.GrassGroundAt(origin, along, across, up, h, a, b);
                bool o = openings.OpenAt(p.X, p.Y, p.Z, p.Length);
                open[sj * side + si] = o;
                any |= o;
            }
        }
        if (!any)
        {
            return 0;
        }
        var cells = DartList<bool>.Filled(36L, false);
        for (long cj = 0; cj < 6; cj++)
        {
            for (long ci = 0; ci < 6; ci++)
            {
                bool hit = false;
                for (long dj = 0; dj <= 2 && (!hit); dj++)
                {
                    for (long di = 0; di <= 2 && (!hit); di++)
                    {
                        hit = open[(cj * 2 + dj) * side + ci * 2 + di];
                    }
                }
                cells[cj * 6 + ci] = hit;
            }
        }
        long mask = 0;
        for (long cj = 0; cj < 4; cj++)
        {
            for (long ci = 0; ci < 4; ci++)
            {
                bool hit = false;
                for (long dj = 0; dj <= 2 && (!hit); dj++)
                {
                    for (long di = 0; di <= 2 && (!hit); di++)
                    {
                        hit = cells[(cj + dj) * 6 + ci + di];
                    }
                }
                if (hit)
                {
                    mask |= D.Shl(1L, (cj * 4 + ci));
                }
            }
        }
        return mask;
    }

    /// <summary>
    /// La raíz de una brizna en (a, b) cuadros de la tesela: el mismo
    /// triángulo del terreno que `grass_tiles.fmat` (diagonal de (i+1, j) a
    /// (i, j+1)), con [h] las 9 alturas respecto del origen.
    /// </summary>
    public static Vector3 GrassGroundAt(Vector3 origin, Vector3 along, Vector3 across, Vector3 up, DartList<double> h, double a, double b)
    {
        long i = D.Clamp(D.Floor(a), 0L, 1L);
        long j = D.Clamp(D.Floor(b), 0L, 1L);
        double fa = a - i;
        double fb = b - j;
        double h00 = h[j * 3 + i];
        double h10 = h[j * 3 + i + 1];
        double h01 = h[(j + 1) * 3 + i];
        double h11 = h[(j + 1) * 3 + i + 1];
        double hgt = (fa + fb <= 1L) ? h00 + (h10 - h00) * fa + (h01 - h00) * fb : h11 + (h01 - h11) * (1L - fa) + (h10 - h11) * (1L - fb);
        return origin + (along * a) + (across * b) + (up * hgt);
    }

    /// <summary>
    /// La matriz de una tesela escondida ([d] de [buildGrassTile]): la misma,
    /// enterrada [grassBuryDepth] u bajo su suelo. No se aplasta en cero: el
    /// shader saca «arriba» y la pendiente de las columnas de la matriz, y con
    /// ejes nulos (normalize de cero) dibujaba pedazos de briznas sueltos
    /// flotando junto al hoyo.
    /// </summary>
    public static Matrix4 BuriedGrassTransform(float[] d)
    {
        // Copia: fromFloat32List envuelve el arreglo y tocaría los datos.
        var m = new Matrix4(default(Matrix4.CtorFromFloat32List), DartTyped.Float32ListFromList(d.Sublist(0L, 16L)));
        var up = Vector3.Create((double)d[4], (double)d[5], (double)d[6]);
        double len = up.Length;
        if (len > 0L)
        {
            up.Scale(GrassTileDataLib.GrassBuryDepth / len);
        }
        m[12L] = (double)d[12] - up.X;
        m[13L] = (double)d[13] - up.Y;
        m[14L] = (double)d[14] - up.Z;
        return m;
    }
}
