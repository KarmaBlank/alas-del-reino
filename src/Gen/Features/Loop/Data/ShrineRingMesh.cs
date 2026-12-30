// Traducido de features/loop/data/shrine_ring_mesh.dart.
#nullable disable
namespace Worldloom.Features.Loop.Data;


/// <summary>
/// Un anillo de piedra roto, de bloques sueltos (`santuarios_y_mazmorras.md`
/// §1.1): cada bloque es un tramo de arco con las orillas en chaflán; el
/// largo, el corrimiento y los que faltan salen del ruido de su número.
/// </summary>
public static partial class ShrineRingMesh
{

    /// <summary>
    /// [radius] al centro del bloque, [blocks] tramos, [thick] de alto y
    /// ancho; el eje es Y.
    /// </summary>
    public static MeshArrays Build(double radius, long blocks, double thick, long seed)
    {
        var m = new MeshArrays();
        double n(long i, long salt)
        {
            double v = System.Math.Sin(i * 127.1 + salt * 311.7 + seed * 74.7) * 43758.5453;
            return v - System.Math.Floor((double)v);
        }
        double gap = (2L * System.Math.PI) / blocks;
        for (long i = 0; i < blocks; i++)
        {
            if (n(i, 1L) < 0.14)
            {
                continue;
            }
            // se cayó
            double half = gap * (0.36 + 0.09 * n(i, 2L));
            double mid = gap * i;
            double r = radius + (n(i, 3L) - 0.5) * thick * 0.35;
            double y = (n(i, 4L) - 0.5) * thick * 0.3;
            double w = thick * (0.85 + 0.3 * n(i, 5L));
            double tone = 0.52 + 0.14 * n(i, 6L);
            const long cuts = 3;
            DartList<Vector3> section(double t)
            {
                double a = mid + half * t;
                // Las puntas del bloque, un poco más angostas.
                double k = (System.Math.Abs(t) > 0.99) ? 0.8 : 1.0;
                double h = w * 0.5 * k;
                double c = h * 0.45;
                Vector3 at(double dr, double dy)
                {
                    return Vector3.Create((r + dr) * System.Math.Cos(a), y + dy, (r + dr) * System.Math.Sin(a));
                }
                return DartList<Vector3>.Of(new Vector3[]
                {
                    at(h, -c),
                    at(h, c),
                    at(c, h),
                    at(-c, h),
                    at(-h, c),
                    at(-h, -c),
                    at(-c, -h),
                    at(c, -h),
                });
            }
            Vector3 col(double k)
            {
                return Vector3.Create(tone * k, tone * 0.97 * k, tone * 0.9 * k);
            }
            var rings = D.Build(new DartList<DartList<Vector3>>(), l1_ =>
            {
                for (long j = 0; j <= cuts; j++)
                {
                    l1_.Add(section((-1L) + ((double)(2 * j) / cuts)));
                }
            });
            for (long j = 0; j < cuts; j++)
            {
                for (long k = 0; k < 8; k++)
                {
                    var a = rings[j][k];
                    var b = rings[j][D.Mod((k + 1), 8)];
                    var c = rings[j + 1][D.Mod((k + 1), 8)];
                    var d = rings[j + 1][k];
                    // La cara de adentro lleva una veta clara: el hilo del telar.
                    Vector3 s = (k == 4) ? col(1.45) : col(1.0);
                    m.Tri(a, b, c, s, s, s);
                    m.Tri(a, c, d, s, s, s);
                }
            }
            for (long k = 1; k < 7; k++)
            {
                var e = col(0.8);
                m.Tri(rings[0][0], rings[0][k + 1], rings[0][k], e, e, e);
                m.Tri(rings[cuts][0], rings[cuts][k], rings[cuts][k + 1], e, e, e);
            }
        }
        return m;
    }
}
