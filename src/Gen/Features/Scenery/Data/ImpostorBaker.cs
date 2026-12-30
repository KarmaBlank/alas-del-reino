// Traducido de features/scenery/data/impostor_baker.dart.
#nullable disable
namespace Worldloom.Features.Scenery.Data;


/// <summary>Los dos atlas y dónde quedó cada variante.</summary>
public partial class ImpostorAtlas
{
    public readonly long Width;
    public readonly long Height;
    /// <summary>Lado de cada vista (px).</summary>
    public readonly long Frame;
    public readonly byte[] Color;
    public readonly byte[] Normal;
    /// <summary>
    /// Por variante (en el orden recibido): esquina de su cuadro de 5 × 5
    /// en el atlas (px), centro de la esfera que la envuelve (en la planta)
    /// y su radio.
    /// </summary>
    public readonly DartList<(Vector3 Center, double Radius, long X, long Y)> Tiles;

    public ImpostorAtlas(long width, long height, long frame, byte[] color, byte[] normal, DartList<(Vector3 Center, double Radius, long X, long Y)> tiles)
    {
        this.Width = width;
        this.Height = height;
        this.Frame = frame;
        this.Color = color;
        this.Normal = normal;
        this.Tiles = tiles;
    }

    public long TileSize
    {
        get => Frame * ImpostorBakerLib.ImpostorFramesPerSide;
    }
}
public static partial class ImpostorBakerLib
{
    /// <summary>
    /// Impostores de los árboles (`scenery_v2.md` §5): cada variante vista
    /// desde [impostorFrames] direcciones, pintada con un rasterizador propio
    /// (determinista, sin GPU) en dos atlas:
    ///
    /// - **color**: rgb = √albedo (más precisión en los verdes oscuros; el
    ///   shader lo eleva al cuadrado), a = cobertura;
    /// - **normal**: rgb = normal en el espacio de la planta (× 0,5 + 0,5),
    ///   a = marca de superficie (0,9 hojas, 0,3 corteza).
    ///
    /// Las tarjetas de hojas se recortan con [leafKeeps], como en el juego;
    /// los planos con atlas del roble (§26.5) con el alfa del atlas y su
    /// erosión por ángulo, y su color se multiplica por el del atlas.
    ///
    /// Vistas: 8 alrededor × 3 alturas (0°, 30°, 60°) + 1 desde arriba = 25,
    /// en un cuadro de 5 × 5 por variante. `impostor.fmat` elige la vista con
    /// la misma cuenta que [impostorFrameFor].
    /// </summary>
    public const long ImpostorFrames = 25;
    public const long ImpostorFramesPerSide = 5;
    public const long ImpostorAzimuths = 8;
    public const long ImpostorElevations = 3;
    /// <summary>Variantes por fila del atlas.</summary>
    public const long ImpostorTilesPerRow = 4;

    /// <summary>Dirección (en la planta, y arriba) desde la que se ve la vista [frame].</summary>
    public static Vector3 ImpostorViewDir(long frame)
    {
        if (frame == (ImpostorBakerLib.ImpostorFrames - 1))
        {
            return Vector3.Create(0.0, 1.0, 0.0);
        }
        double e = ((D.DivInt(frame, ImpostorBakerLib.ImpostorAzimuths)) * System.Math.PI) / 6L;
        double a = ((D.Mod(frame, ImpostorBakerLib.ImpostorAzimuths)) * 2 * System.Math.PI) / ImpostorBakerLib.ImpostorAzimuths;
        return Vector3.Create(System.Math.Cos(e) * System.Math.Cos(a), System.Math.Sin(e), System.Math.Cos(e) * System.Math.Sin(a));
    }

    /// <summary>La vista más parecida a mirar desde [dir] (en la planta).</summary>
    public static long ImpostorFrameFor(Vector3 dir)
    {
        var d = dir.Normalized();
        double e = System.Math.Asin(D.Clamp((double)d.Y, -1.0, 1.0));
        if (e > ((75L * System.Math.PI) / 180L))
        {
            return ImpostorBakerLib.ImpostorFrames - 1;
        }
        long elev = D.Clamp(D.Round((e / (System.Math.PI / 6L))), 0L, ImpostorBakerLib.ImpostorElevations - 1);
        double a = System.Math.Atan2(d.Z, d.X);
        if (a < 0L)
        {
            a += 2L * System.Math.PI;
        }
        long az = D.Mod(D.Round((a / ((2L * System.Math.PI) / ImpostorBakerLib.ImpostorAzimuths))), ImpostorBakerLib.ImpostorAzimuths);
        return elev * ImpostorBakerLib.ImpostorAzimuths + az;
    }

    /// <summary>
    /// Ejes de la imagen de una vista desde [dir]: derecha y arriba. Los
    /// mismos que usa el shader para orientar el cuadro hacia la cámara.
    /// </summary>
    public static (Vector3, Vector3) ImpostorAxes(Vector3 dir)
    {
        var d = dir.Normalized();
        var right = Vector3.Create(0.0, 1.0, 0.0).Cross(d);
        if (right.Length2 < 1e-6)
        {
            right = Vector3.Create(1.0, 0.0, 0.0);
        }
        else
        {
            right.Normalize();
        }
        var up = d.Cross(right);
        up.Normalize();
        return (right, up);
    }

    /// <summary>Pinta los impostores de [plants] con vistas de [frame] px.</summary>
    public static ImpostorAtlas BakeImpostors(DartList<PlantVariant> plants, long frame = 64)
    {
        long tile = frame * ImpostorBakerLib.ImpostorFramesPerSide;
        long cols = System.Math.Min(ImpostorBakerLib.ImpostorTilesPerRow, System.Math.Max(1L, plants.Length));
        long rows = D.Ceil(((double)plants.Length / cols));
        long w = cols * tile;
        long h = System.Math.Max(1L, rows) * tile;
        byte[] color = new byte[w * h * 4];
        byte[] normal = new byte[w * h * 4];
        DartList<(Vector3 Center, double Radius, long X, long Y)> tiles = new DartList<(Vector3 Center, double Radius, long X, long Y)>();
        for (long p = 0; p < plants.Length; p++)
        {
            long tx = (D.Mod(p, cols)) * tile;
            long ty = (D.DivInt(p, cols)) * tile;
            var plant = plants[p];
            tiles.Add((Center: plant.BoundsCenter, Radius: plant.BoundsRadius, X: tx, Y: ty));
            for (long f = 0; f < ImpostorBakerLib.ImpostorFrames; f++)
            {
                long fx = tx + (D.Mod(f, ImpostorBakerLib.ImpostorFramesPerSide)) * frame;
                long fy = ty + (D.DivInt(f, ImpostorBakerLib.ImpostorFramesPerSide)) * frame;
                ImpostorBakerLib._bakeFrame(plant, ImpostorBakerLib.ImpostorViewDir(f), frame, color, normal, w, fx, fy);
            }
        }
        return new ImpostorAtlas(w, h, frame, color, normal, tiles);
    }

    /// <summary>Una vista: rasteriza la malla completa con 2 × 2 muestras por píxel.</summary>
    public static void _bakeFrame(PlantVariant plant, Vector3 dir, long frame, byte[] color, byte[] normal, long atlasWidth, long fx, long fy)
    {
        const long ss = 2;
        long s = frame * ss;
        var c = plant.BoundsCenter;
        double r = plant.BoundsRadius;
        var d = dir.Normalized();
        // Las matas que miran a la cámara (§3.10 de vegetacion_matematica.md),
        // abiertas hacia esta vista como en el shader.
        var m = LeafAtlasLib.ExpandBillboards(plant.Lod0, d, PlantGeneratorLib.SceneryAtlas.Tiles);
        var (right, up) = ImpostorBakerLib.ImpostorAxes(d);
        long n = m.VertexCount;
        double[] sx = new double[n];
        double[] sy = new double[n];
        double[] sz = new double[n];
        for (long i = 0; i < n; i++)
        {
            var p = m.Position(i) - c;
            sx[i] = ((p.Dot(right) / r) * 0.5 + 0.5) * s;
            sy[i] = (0.5 - (p.Dot(up) / r) * 0.5) * s;
            sz[i] = p.Dot(d);
        }
        double[] depth = new double[s * s];
        depth.FillRange(0L, s * s, DartDouble.NegativeInfinity);
        int[] tri = new int[s * s];
        tri.FillRange(0L, s * s, -1L);
        double[] bu = new double[s * s];
        double[] bv = new double[s * s];
        uint[] idx = m.Indices;
        float[] uv = m.Uvs;
        for (long t = 0; t < idx.Length; t += 3L)
        {
            long a = (long)idx[t];
            long b = (long)idx[t + 1];
            long e = (long)idx[t + 2];
            // Las hojas sueltas (§3.9 de `vegetacion_matematica.md`) solo se ven
            // de cerca: de lejos, las matas.
            if (System.Math.Abs(((double)m.Colors[a * 4 + 3] - SurfaceMark.SingleLeaf)) < 0.005)
            {
                continue;
            }
            // Tarjeta de hojas: se recorta como en el shader.
            bool leaf = System.Math.Abs(((double)m.Colors[a * 4 + 3] - SurfaceMark.Leaves)) < 0.01;
            bool card = SurfaceMark.IsCard((double)m.Colors[a * 4 + 3]);
            long cut = 0;
            if (card)
            {
                var pa = m.Position(a);
                var fn = (m.Position(b) - pa).Cross(m.Position(e) - pa);
                if (fn.Length2 < 1e-18)
                {
                    continue;
                }
                // Fronda de pino (§3.11): dos caras gemelas; como en la GPU, solo
                // la que mira a esta vista (la de abajo es oscura).
                if (System.Math.Abs(((double)m.Colors[a * 4 + 3] - SurfaceMark.FrondCard)) < 0.001 && fn.Dot(d) <= 0L)
                {
                    continue;
                }
                cut = D.Ceil((LeafAtlasLib.ErosionThreshold(fn.Normalized().Dot(d)) * 255L));
                if (cut > 255)
                {
                    continue;
                }
            }
            double area = (sx[b] - sx[a]) * (sy[e] - sy[a]) - (sx[e] - sx[a]) * (sy[b] - sy[a]);
            if (System.Math.Abs(area) < 1e-12)
            {
                continue;
            }
            long x0 = System.Math.Max(0L, D.Floor(System.Math.Min(sx[a], System.Math.Min(sx[b], sx[e]))));
            long x1 = System.Math.Min(s - 1, D.Ceil(System.Math.Max(sx[a], System.Math.Max(sx[b], sx[e]))));
            long y0 = System.Math.Max(0L, D.Floor(System.Math.Min(sy[a], System.Math.Min(sy[b], sy[e]))));
            long y1 = System.Math.Min(s - 1, D.Ceil(System.Math.Max(sy[a], System.Math.Max(sy[b], sy[e]))));
            for (long y = y0; y <= y1; y++)
            {
                double py = y + 0.5;
                for (long x = x0; x <= x1; x++)
                {
                    double px2 = x + 0.5;
                    double w1 = ((sx[e] - sx[a]) * (py - sy[a]) - (px2 - sx[a]) * (sy[e] - sy[a])) / (-area);
                    double w2 = ((px2 - sx[a]) * (sy[b] - sy[a]) - (sx[b] - sx[a]) * (py - sy[a])) / (-area);
                    double w0 = 1L - w1 - w2;
                    if (w0 < 0L || w1 < 0L || w2 < 0L)
                    {
                        continue;
                    }
                    double z = w0 * sz[a] + w1 * sz[b] + w2 * sz[e];
                    long k = y * s + x;
                    if (z <= depth[k])
                    {
                        continue;
                    }
                    if (leaf && (!MeshArraysLib2.LeafKeeps(w0 * (double)uv[a * 2] + w1 * (double)uv[b * 2] + w2 * (double)uv[e * 2], w0 * (double)uv[a * 2 + 1] + w1 * (double)uv[b * 2 + 1] + w2 * (double)uv[e * 2 + 1])))
                    {
                        continue;
                    }
                    if (card && ImpostorBakerLib._atlasAt(w0 * (double)uv[a * 2] + w1 * (double)uv[b * 2] + w2 * (double)uv[e * 2], w0 * (double)uv[a * 2 + 1] + w1 * (double)uv[b * 2 + 1] + w2 * (double)uv[e * 2 + 1], 3L) < cut)
                    {
                        continue;
                    }
                    depth[k] = z;
                    tri[k] = (int)(t);
                    bu[k] = w1;
                    bv[k] = w2;
                }
            }
        }
        // Promedio de cada 2 × 2 muestras; lo vacío toma el color medio de la
        // vista (si no, los mipmaps oscurecen el borde).
        var mean = new Vector3(default(Vector3.CtorZero));
        long meanN = 0;
        double[] px = new double[frame * frame * 8];
        for (long y = 0; y < frame; y++)
        {
            for (long x = 0; x < frame; x++)
            {
                long hits = 0;
                var col = new Vector3(default(Vector3.CtorZero));
                var nor = new Vector3(default(Vector3.CtorZero));
                double mark = 0.0;
                for (long j = 0; j < ss; j++)
                {
                    for (long i = 0; i < ss; i++)
                    {
                        long k = (y * ss + j) * s + x * ss + i;
                        long t = (long)tri[k];
                        if (t < 0)
                        {
                            continue;
                        }
                        hits++;
                        long a = (long)idx[t];
                        long b = (long)idx[t + 1];
                        long e = (long)idx[t + 2];
                        double w1 = bu[k];
                        double w2 = bv[k];
                        double w0 = 1L - w1 - w2;
                        bool card = SurfaceMark.IsCard((double)m.Colors[a * 4 + 3]);
                        double tu = w0 * (double)uv[a * 2] + w1 * (double)uv[b * 2] + w2 * (double)uv[e * 2];
                        double tv = w0 * (double)uv[a * 2 + 1] + w1 * (double)uv[b * 2 + 1] + w2 * (double)uv[e * 2 + 1];
                        for (long ch = 0; ch < 3; ch++)
                        {
                            col[ch] += ((double)m.Colors[a * 4 + ch] * w0 + (double)m.Colors[b * 4 + ch] * w1 + (double)m.Colors[e * 4 + ch] * w2) * (card ? (double)(ImpostorBakerLib._linear(ImpostorBakerLib._atlasAt(tu, tv, ch))) : (double)(1L));
                            nor[ch] += (double)m.Normals[a * 3 + ch] * w0 + (double)m.Normals[b * 3 + ch] * w1 + (double)m.Normals[e * 3 + ch] * w2;
                        }
                        // Los planos con atlas cuentan como hojas para el impostor.
                        mark += card ? SurfaceMark.Leaves : (double)m.Colors[a * 4 + 3];
                    }
                }
                long o = (y * frame + x) * 8;
                if (hits > 0)
                {
                    col.Scale((double)1 / hits);
                    if (nor.Length2 > 1e-12)
                    {
                        nor.Normalize();
                    }
                    // Las caras de atrás (vistas por un hueco) no deben verse claras.
                    // Las hojas no: llevan la normal de la copa entera.
                    bool leafPx = System.Math.Abs(((mark / hits) - SurfaceMark.Leaves)) < 0.05;
                    if ((!leafPx) && nor.Dot(d) < 0L)
                    {
                        nor.Sub(d * (2L * nor.Dot(d)));
                    }
                    mean.Add(col);
                    meanN++;
                    px[o] = col.X;
                    px[o + 1] = col.Y;
                    px[o + 2] = col.Z;
                    px[o + 3] = (double)hits / (ss * ss);
                    px[o + 4] = nor.X;
                    px[o + 5] = nor.Y;
                    px[o + 6] = nor.Z;
                    px[o + 7] = mark / hits;
                }
                else
                {
                    px[o + 3] = -1.0;
                }
            }
        }
        ImpostorBakerLib._softenCanopy(px, frame);
        if (meanN > 0)
        {
            mean.Scale((double)1 / meanN);
        }
        long @byte(double v)
        {
            return D.Round((D.Clamp((double)v, 0.0, 1.0) * 255L));
        }
        for (long y = 0; y < frame; y++)
        {
            for (long x = 0; x < frame; x++)
            {
                long o = (y * frame + x) * 8;
                long q = ((fy + y) * atlasWidth + fx + x) * 4;
                if (px[o + 3] < 0L)
                {
                    var o1_ = color;
                    o1_[q] = (byte)(@byte(System.Math.Sqrt(mean.X)));
                    o1_[q + 1] = (byte)(@byte(System.Math.Sqrt(mean.Y)));
                    o1_[q + 2] = (byte)(@byte(System.Math.Sqrt(mean.Z)));
                    o1_[q + 3] = (byte)(0L);
                    var o2_ = normal;
                    o2_[q] = (byte)(@byte(d.X * 0.5 + 0.5));
                    o2_[q + 1] = (byte)(@byte(d.Y * 0.5 + 0.5));
                    o2_[q + 2] = (byte)(@byte(d.Z * 0.5 + 0.5));
                    o2_[q + 3] = (byte)(@byte(0.9));
                    continue;
                }
                var o3_ = color;
                o3_[q] = (byte)(@byte(System.Math.Sqrt(px[o])));
                o3_[q + 1] = (byte)(@byte(System.Math.Sqrt(px[o + 1])));
                o3_[q + 2] = (byte)(@byte(System.Math.Sqrt(px[o + 2])));
                o3_[q + 3] = (byte)(@byte(px[o + 3]));
                var o4_ = normal;
                o4_[q] = (byte)(@byte(px[o + 4] * 0.5 + 0.5));
                o4_[q + 1] = (byte)(@byte(px[o + 5] * 0.5 + 0.5));
                o4_[q + 2] = (byte)(@byte(px[o + 6] * 0.5 + 0.5));
                o4_[q + 3] = (byte)(@byte(px[o + 7]));
            }
        }
    }

    /// <summary>
    /// Hojas de una vista [px] (8 canales por píxel; cobertura −1 = vacío):
    /// cierra los agujeritos dentro de la copa y suaviza su color a medias con
    /// las vecinas. De lejos la copa se lee como una masa pintada (la
    /// referencia del dueño) y no como puntitos que chispean al achicarse.
    /// </summary>
    public static void _softenCanopy(double[] px, long frame)
    {
        // Hasta que no quede hueco por cerrar (un hueco de varios píxeles se
        // cierra de afuera hacia adentro); el color se suaviza una sola vez.
        for (long pass = 0; pass < 8; pass++)
        {
            if ((!ImpostorBakerLib._softenPass(px, frame, smooth: pass == 0)) && pass > 0)
            {
                break;
            }
        }
    }

    /// <summary>Una pasada; true si llenó algún hueco.</summary>
    public static bool _softenPass(double[] px, long frame, bool smooth)
    {
        bool filled = false;
        bool leafAt(long x, long y)
        {
            if (x < 0 || y < 0 || x >= frame || y >= frame)
            {
                return false;
            }
            long o = (y * frame + x) * 8;
            return px[o + 3] >= 0.5 && System.Math.Abs((px[o + 7] - SurfaceMark.Leaves)) < 0.05;
        }
        bool solidAt(long x, long y)
        {
            if (x < 0 || y < 0 || x >= frame || y >= frame)
            {
                return false;
            }
            return px[(y * frame + x) * 8 + 3] >= 0.5;
        }
        double[] src = DartTyped.Float64ListFromList(px);
        var solid = D.Build(new DartList<bool>(), l5_ =>
        {
            for (long y = 0; y < frame; y++)
            {
                for (long x = 0; x < frame; x++)
                {
                    l5_.Add(solidAt(x, y));
                }
            }
        });
        var leaf = D.Build(new DartList<bool>(), l6_ =>
        {
            for (long y = 0; y < frame; y++)
            {
                for (long x = 0; x < frame; x++)
                {
                    l6_.Add(leafAt(x, y));
                }
            }
        });
        for (long y = 0; y < frame; y++)
        {
            for (long x = 0; x < frame; x++)
            {
                long o = (y * frame + x) * 8;
                double[] sumAll = new double[8L];
                double[] sumLeaf = new double[8L];
                long nAll = 0;
                long nLeaf = 0;
                for (long j = -1; j <= 1; j++)
                {
                    for (long i = -1; i <= 1; i++)
                    {
                        long xx = x + i;
                        long yy = y + j;
                        if (((i == 0) && (j == 0)) || xx < 0 || yy < 0 || xx >= frame || yy >= frame)
                        {
                            continue;
                        }
                        long k2 = yy * frame + xx;
                        if (!solid[k2])
                        {
                            continue;
                        }
                        for (long ch = 0; ch < 8; ch++)
                        {
                            sumAll[ch] += src[k2 * 8 + ch];
                            if (leaf[k2])
                            {
                                sumLeaf[ch] += src[k2 * 8 + ch];
                            }
                        }
                        nAll++;
                        if (leaf[k2])
                        {
                            nLeaf++;
                        }
                    }
                }
                long k = y * frame + x;
                if (!solid[k])
                {
                    // Hueco rodeado (6 de 8 vecinas con algo): se llena con ellas.
                    if (nAll < 6)
                    {
                        continue;
                    }
                    for (long ch = 0; ch < 8; ch++)
                    {
                        px[o + ch] = sumAll[ch] / nAll;
                    }
                    filled = true;
                    continue;
                }
                // Hoja: la mitad de su color, la otra mitad el de las hojas vecinas.
                if ((!smooth) || (!leaf[k]) || (nLeaf == 0))
                {
                    continue;
                }
                for (long ch = 0; ch < 3; ch++)
                {
                    px[o + ch] = src[o + ch] * 0.5 + (sumLeaf[ch] / nLeaf) * 0.5;
                }
            }
        }
        return filled;
    }

    /// <summary>
    /// Canal [ch] del atlas de matas del roble en (u, v) (el texel más
    /// cercano).
    /// </summary>
    public static long _atlasAt(double u, double v, long ch)
    {
        var a = PlantGeneratorLib.SceneryAtlas;
        long x = D.Clamp(D.Floor((LeafAtlasLib.CardAtlasCoord(u) * a.Size)), 0L, a.Size - 1);
        long y = D.Clamp(D.Floor((LeafAtlasLib.CardAtlasCoord(v) * a.Size)), 0L, a.Size - 1);
        return (long)a.Rgba[(y * a.Size + x) * 4 + ch];
    }

    /// <summary>
    /// Un canal del atlas (sRGB, 0–255) a lineal, como en `scenery.fmat`
    /// (cuadrado: barato y cerca de la curva).
    /// </summary>
    public static double _linear(long c)
    {
        return ((double)c / 255) * ((double)c / 255);
    }
}
