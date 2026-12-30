// Traducido de features/planet/data/terrain_vertex_pack.dart.
#nullable disable
namespace Worldloom.Features.Planet.Data;


/// <summary>
/// El vértice compacto del terreno (`rendimiento.md` §7.4): 32 B en vez
/// de los 72 del formato de flutter_scene. Cada parche vive dos veces en
/// la memoria (la copia en CPU del buffer y la del driver de GLES), así
/// que esto baja la geometría del terreno a menos de la mitad.
///
/// 8 floats por vértice:
/// - 0–2: la posición, como siempre;
/// - 3–5: tres enteros de hasta 24 bits, exactos en un float32, que el
///   `vertex { }` de `terrain.fmat` desarma con cuentas de float (sin
///   enteros en el GLSL de GLES):
///   - la normal en octaedro, 12 + 12 bits;
///   - el rojo y el verde, 12 + 12 bits;
///   - el azul (12 bits), el alfa (0 a 1000: 0 = hundido bajo lo
///     picado; de 1 a 0,85, la máscara de los charcos, `clima.md` §10.6) y
///     la marca [marker]: con ella el shader reconoce lo empacado (una
///     normal de verdad mide 1; esto, más de un millón) y las demás mallas
///     con `terrain.fmat` (rocas, el picado) siguen igual;
/// - 6–7: la uv (la alfombra de copas), tal cual.
///
/// Van en las entradas `normal` y `texture_coords` del shader de
/// flutter_scene: así no hace falta declarar atributos propios.
/// </summary>
public static partial class TerrainVertexPack
{
    public const long FloatsPerVertex = 8;
    public const long BytesPerVertex = 32;
    /// <summary>Suma al tercer entero: lo empacado mide más de esto.</summary>
    public const double Marker = 1048576.0;
    public const double _q = 4095.0;
    /// <summary>Pasos del alfa: caben sin pasar de 24 bits (con la marca, 5,1 M).</summary>
    public const double AlphaSteps = 1000.0;

    /// <summary>
    /// Empaca [positions] (3 por vértice), [normals] (3, unitarias),
    /// [colors] (4, en 0..1) y [uvs] (2, o null: cero).
    /// </summary>
    public static float[] Pack(float[] positions, float[] normals, float[] colors, float[] uvs)
    {
        long n = D.DivInt(positions.Length, 3);
        float[] @out = new float[n * FloatsPerVertex];
        for (long v = 0; v < n; v++)
        {
            long o = v * FloatsPerVertex;
            @out[o] = (float)((double)positions[v * 3]);
            @out[o + 1] = (float)((double)positions[v * 3 + 1]);
            @out[o + 2] = (float)((double)positions[v * 3 + 2]);
            var (eu, ev) = OctEncode((double)normals[v * 3], (double)normals[v * 3 + 1], (double)normals[v * 3 + 2]);
            @out[o + 3] = (float)(_q12(eu * 0.5 + 0.5) * 4096L + _q12(ev * 0.5 + 0.5));
            @out[o + 4] = (float)(_q12((double)colors[v * 4]) * 4096L + _q12((double)colors[v * 4 + 1]));
            @out[o + 5] = (float)(Marker + D.RoundToDouble(D.Clamp((double)colors[v * 4 + 3], 0.0, 1.0) * AlphaSteps) * 4096L + _q12((double)colors[v * 4 + 2]));
            if (uvs is not null)
            {
                @out[o + 6] = (float)((double)uvs[v * 2]);
                @out[o + 7] = (float)((double)uvs[v * 2 + 1]);
            }
        }
        return @out;
    }

    public static double _q12(double x)
    {
        return D.RoundToDouble((D.Clamp((double)x, 0.0, 1.0) * _q));
    }

    /// <summary>La normal unitaria en el octaedro, en [-1, 1]².</summary>
    public static (double, double) OctEncode(double x, double y, double z)
    {
        double l1 = System.Math.Abs(x) + System.Math.Abs(y) + System.Math.Abs(z);
        if (l1 < 1e-12)
        {
            return (0.0, 0.0);
        }
        double u = x / l1;
        double w = y / l1;
        if (z < 0L)
        {
            double nu = (1L - System.Math.Abs(w)) * ((u >= 0L) ? 1L : -1L);
            double nw = (1L - System.Math.Abs(u)) * ((w >= 0L) ? 1L : -1L);
            u = nu;
            w = nw;
        }
        return (u, w);
    }

    /// <summary>
    /// Lo que hace el shader (para los tests): normal, color y alfa del
    /// vértice [v] de [packed].
    /// </summary>
    public static (DartList<double> Color, DartList<double> Normal) Unpack(float[] packed, long v)
    {
        long o = v * FloatsPerVertex;
        double a = (double)packed[o + 3];
        double b = (double)packed[o + 4];
        double c = (double)packed[o + 5] - Marker;
        double nu = System.Math.Floor((double)(a / 4096L));
        double nv = a - nu * 4096L;
        double eu = (nu / _q) * 2L - 1L;
        double ev = (nv / _q) * 2L - 1L;
        double x = eu;
        double y = ev;
        double z = 1L - System.Math.Abs(eu) - System.Math.Abs(ev);
        if (z < 0L)
        {
            x = (1L - System.Math.Abs(ev)) * ((eu >= 0L) ? 1L : -1L);
            y = (1L - System.Math.Abs(eu)) * ((ev >= 0L) ? 1L : -1L);
        }
        double l = System.Math.Sqrt(x * x + y * y + z * z);
        double r = System.Math.Floor((double)(b / 4096L));
        double g = b - r * 4096L;
        double al = System.Math.Floor((double)(c / 4096L));
        double bl = c - al * 4096L;
        return (Color: DartList<double>.Of(new double[] { r / _q, g / _q, bl / _q, al / AlphaSteps }), Normal: DartList<double>.Of(new double[] { x / l, y / l, z / l }));
    }
}
