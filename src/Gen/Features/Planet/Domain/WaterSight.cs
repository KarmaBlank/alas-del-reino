// Traducido de features/planet/domain/water_sight.dart.
#nullable disable
namespace Worldloom.Features.Planet.Domain;


/// <summary>
/// Dónde hay agua en el casquete del mar, en bloques, para saber si alguno
/// se ve (`rendimiento.md` §10.13). El reflejo dibuja la escena otra vez:
/// sin agua a la vista es trabajo tirado, y tierra adentro casi siempre hay
/// agua cerca pero detrás de una loma o de la espalda.
///
/// En duda, se ve: cada bloque cubre los bordes con sus vecinos y lo que
/// suben las olas.
/// </summary>
public partial class WaterSight
{
    /// <summary>Anillos y gajos de la malla por bloque.</summary>
    public const long RingStep = 8;
    /// <summary>Anillos y gajos de la malla por bloque.</summary>
    public const long SegmentStep = 4;
    /// <summary>Lo que puede subir una ola en mar abierto (u).</summary>
    public const double WaveTop = 8.0;
    /// <summary>Lo que puede girar la cámara entre la cuenta y el dibujo (rad).</summary>
    public const double TurnMargin = 0.26;
    /// <summary>
    /// Por bloque: caja (x0, y0, z0, x1, y1, z1) y el arco del punto más
    /// cercano al centro del casquete. Del más cercano al más lejano.
    /// </summary>
    public readonly double[] _blocks;

    public struct CtorPrivate { }
    public WaterSight(CtorPrivate _, double[] _blocks)
    {
        this._blocks = _blocks;
    }

    public long Count
    {
        get => D.DivInt(_blocks.Length, 7);
    }

    /// <summary>
    /// [positions]: la malla (`buildOceanCap`, [segments] por anillo);
    /// [seabed] &gt; 0 donde hay agua; [swell], cuánto oleaje lleva; [frame], el
    /// casquete en el mundo (columnas de una Matrix4).
    /// </summary>
    public static WaterSight Of(float[] positions, float[] seabed, float[] swell, DartList<double> frame, double radius, long segments = 128)
    {
        long rings = (D.DivInt(seabed.Length, segments)) - 1;
        DartList<double[]> found = new DartList<double[]>();
        for (long i0 = 0; i0 < rings; i0 += RingStep)
        {
            long i1 = System.Math.Min(i0 + RingStep, rings);
            for (long j0 = 0; j0 < segments; j0 += SegmentStep)
            {
                bool wet = false;
                double rise = 0.0;
                double arc = DartDouble.Infinity;
                double[] b = new double[7L];
                b.FillRange(0L, 3L, DartDouble.Infinity);
                b.FillRange(3L, 6L, DartDouble.NegativeInfinity);
                for (long i = i0; i <= i1; i++)
                {
                    for (long j = j0; j <= j0 + SegmentStep; j++)
                    {
                        long v = i * segments + (D.Mod(j, segments));
                        if ((double)seabed[v] > 0L)
                        {
                            wet = true;
                        }
                        rise = System.Math.Max(rise, (double)swell[v]);
                        double x = (double)positions[v * 3];
                        double y = (double)positions[v * 3 + 1];
                        double z = (double)positions[v * 3 + 2];
                        arc = System.Math.Min(arc, System.Math.Acos(D.Clamp((double)((y + radius) / radius), -1.0, 1.0)) * radius);
                        for (long a = 0; a < 3; a++)
                        {
                            double w = frame[a] * x + frame[4 + a] * y + frame[8 + a] * z + frame[12 + a];
                            b[a] = System.Math.Min(b[a], w);
                            b[3 + a] = System.Math.Max(b[3 + a], w);
                        }
                    }
                }
                if (!wet)
                {
                    continue;
                }
                double up = 0.5 + WaveTop * rise;
                for (long a = 0; a < 3; a++)
                {
                    b[a] -= up;
                    b[3 + a] += up;
                }
                b[6] = arc;
                found.Add(b);
            }
        }
        found.Sort((double[] a, double[] b) => D.Compare(a[6], b[6]));
        double[] @out = new double[found.Length * 7];
        for (long i = 0; i < found.Length; i++)
        {
            @out.SetAll(i * 7, found[i]);
        }
        return new WaterSight(default(WaterSight.CtorPrivate), @out);
    }

    /// <summary>
    /// Si desde [eye], mirando a [forward] con media diagonal [half] (rad),
    /// puede verse agua a menos de [reach] u del centro del casquete.
    /// [hides]: si una caja está tapada entera por el terreno.
    /// </summary>
    public bool Sees(Vector3 eye, Vector3 forward, double half, double reach, System.Func<double, double, double, double, double, double, bool> hides = null)
    {
        double[] b = _blocks;
        for (long i = 0; i < b.Length; i += 7L)
        {
            if (b[i + 6] > reach)
            {
                return false;
            }
            double hx = (b[i + 3] - b[i]) / 2L;
            double hy = (b[i + 4] - b[i + 1]) / 2L;
            double hz = (b[i + 5] - b[i + 2]) / 2L;
            double x = b[i] + hx - eye.X;
            double y = b[i + 1] + hy - eye.Y;
            double z = b[i + 2] + hz - eye.Z;
            double d = System.Math.Sqrt(x * x + y * y + z * z);
            double r = System.Math.Sqrt(hx * hx + hy * hy + hz * hz);
            if (d > r)
            {
                double off = System.Math.Acos(D.Clamp((double)((x * forward.X + y * forward.Y + z * forward.Z) / d), -1.0, 1.0));
                if (off > half + System.Math.Asin(r / d) + TurnMargin)
                {
                    continue;
                }
                if ((hides is not null) && hides(b[i], b[i + 1], b[i + 2], b[i + 3], b[i + 4], b[i + 5]))
                {
                    continue;
                }
            }
            return true;
        }
        return false;
    }
}
