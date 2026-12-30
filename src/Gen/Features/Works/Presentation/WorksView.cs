// Traducido de features/works/presentation/works_view.dart.
#nullable disable
namespace Worldloom.Features.Works.Presentation;


/// <summary>Los hilos del cielo y la luz del corazón (`obras_grandes.md` §6).</summary>
public partial class WorksView
{
    public const double Height = 3000.0;
    public const long _gold = 16758344;
    public const long _white = 16774096;
    public readonly global::Worldloom.Motor.Scene Scene;
    public PartBatch _threads;
    public PartBatch _beads;

    public WorksView(global::Worldloom.Motor.Scene scene)
    {
        this.Scene = scene;
        var (tube, bead) = EnergyView.GlowParts();
        _threads = tube;
        _beads = bead;
        var o1_ = Scene;
        o1_.Add(_threads.Node);
        o1_.Add(_beads.Node);
    }

    public void Begin()
    {
        _threads.Begin();
        _beads.Begin();
    }

    public double _wide(Vector3 p, Vector3 eye, double least)
    {
        return System.Math.Max(least, 0.0032 * p.DistanceTo(eye));
    }

    /// <summary>El hilo que sube al cielo, crecido [k] (0–1), con cuentas que suben.</summary>
    public void Beam(Vector3 tip, Vector3 up, Vector3 eye, double k, double clock)
    {
        if (k <= 0L)
        {
            return;
        }
        const long n = 14;
        // Tramos cada vez más largos: cerca se cuida el ancho.
        double h(long i)
        {
            return Height * k * D.Pow((double)i / n, 2.4);
        }
        for (long i = 0; i < n; i++)
        {
            var a = tip + (up * h(i));
            var b = tip + (up * h(i + 1));
            double thin = 1L - ((0.75 * (i + 0.5)) / n);
            _threads.Stretch(a, b, _wide((a + b) * 0.5, eye, 0.09) * thin, _gold);
        }
        for (long i = 0; i < 10; i++)
        {
            double t = D.Mod((clock * 0.05 + ((double)i / 10)), 1.0);
            var p = tip + (up * (Height * k * 0.25 * t * t));
            double edge = System.Math.Min(1.0, System.Math.Min(t, 1L - t) * 8L);
            double r = _wide(p, eye, 0.13) * 1.5 * edge;
            if (r < 0.002)
            {
                continue;
            }
            _beads.Stretch(p - (up * (r * 2L)), p + (up * (r * 2L)), r, _white);
        }
    }

    /// <summary>Un arco de luz entre dos torres, crecido [k] desde [a].</summary>
    public void Arc(Vector3 a, Vector3 b, Vector3 eye, double k)
    {
        const long n = 24;
        double ra = a.Length;
        double rb = b.Length;
        var da = a / ra;
        var db = b / rb;
        double w = System.Math.Acos(D.Clamp((double)da.Dot(db), -1.0, 1.0));
        if (w < 1e-6)
        {
            return;
        }
        Vector3 at(double t)
        {
            var d = ((da * System.Math.Sin((1L - t) * w)) + (db * System.Math.Sin(t * w)));
            d.Scale(1L / System.Math.Sin(w));
            return d * (ra + (rb - ra) * t + 900L * System.Math.Sin(System.Math.PI * t));
        }
        var p = at(0.0);
        for (long i = 1; i <= n; i++)
        {
            double t = (double)i / n;
            if (t > k + ((double)1 / n))
            {
                break;
            }
            var q = at(System.Math.Min(t, k));
            _threads.Stretch(p, q, _wide((p + q) * 0.5, eye, 0.05), _gold);
            p = q;
        }
    }

    /// <summary>La luz que late sobre la piedra del corazón.</summary>
    public void Heart(Vector3 foot, Vector3 up, double clock, double k)
    {
        double beat = 0.85 + 0.15 * System.Math.Sin(clock * 1.8);
        var p = foot + (up * (1.22 + 0.03 * System.Math.Sin(clock * 0.9)));
        double r = 0.12 * (0.75 + 0.45 * k) * beat;
        _beads.Stretch(p - (up * (r * 1.4)), p + (up * (r * 1.4)), r, _gold);
    }

    public void End()
    {
        _threads.End();
        _beads.End();
    }

    public void Dispose()
    {
        var o2_ = Scene;
        o2_.Remove(_threads.Node);
        o2_.Remove(_beads.Node);
    }
}
