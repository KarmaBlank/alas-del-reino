// Traducido de features/guide/domain/practice_clearing.dart.
#nullable disable
namespace Worldloom.Features.Guide.Domain;


/// <summary>Dónde va cada pieza del claro de práctica (`tutorial_combate.md` §2).</summary>
public partial class ClearingLayout
{
    /// <summary>Centro (el armero), hacia dónde mira (el inicio) y el arriba.</summary>
    public readonly Vector3 Center;
    /// <summary>Centro (el armero), hacia dónde mira (el inicio) y el arriba.</summary>
    public readonly Vector3 Forward;
    /// <summary>Centro (el armero), hacia dónde mira (el inicio) y el arriba.</summary>
    public readonly Vector3 Up;

    public ClearingLayout(Vector3 center, Vector3 forward, Vector3 up)
    {
        this.Center = center;
        this.Forward = forward;
        this.Up = up;
    }

    public Vector3 Side
    {
        get
        {
            var o1_ = Up.Cross(Forward);
            o1_.Normalize();
            return o1_;
        }
    }

    /// <summary>
    /// Las piezas, con los pies al ras del centro (el que pone el mundo
    /// las baja o sube al suelo).
    /// Compacto (§2.1): todo a ≤ 6 u del armero y del estandarte.
    /// </summary>
    public Vector3 Rack
    {
        get => Center.Clone();
    }

    public Vector3 DummyA
    {
        get => Center + (Side * 2.5);
    }

    public Vector3 DummyB
    {
        get => Center - (Side * 2.5);
    }

    public Vector3 ArmDummy
    {
        get => Center + (Forward * 3.5);
    }

    public Vector3 Target
    {
        get => Center - (Forward * 5.5);
    }
}

/// <summary>
/// El claro de práctica: determinista por la semilla, en tierra firme, de
/// poca pendiente y sin escenografía cerca (§2). Dart puro: lo que sabe
/// del mundo entra por funciones.
/// </summary>
public static partial class PracticeClearing
{
    public const double MinDistance = 12.0;
    public const double MaxDistance = 24.0;
    public const double ClearRadius = 6.0;
    /// <summary>Pendiente máxima (tangente de 15°).</summary>
    public static readonly double MaxSlope = System.Math.Tan((15L * System.Math.PI) / 180L);

    /// <summary>Un número de 0 a 1 de la semilla (el ángulo de partida).</summary>
    public static double _hash01(long seed)
    {
        long x = (seed * 0x9E3779B1L + 0x7F4A7C15) & 0xFFFFFFFFL;
        x ^= D.Shr(x, 15);
        x = (x * 0x2C1B3C6D) & 0xFFFFFFFFL;
        x ^= D.Shr(x, 12);
        return (double)(x & 0xFFFFFF) / 0x1000000;
    }

    /// <summary>
    /// Los candidatos, en orden: anillos de 12 a 24 u, 8 por anillo, desde
    /// un ángulo que sale de la semilla.
    /// </summary>
    public static DartList<Vector3> Candidates(Vector3 start, long seed)
    {
        var up = start.Normalized();
        double r = start.Length;
        var e1 = up.Cross(Vector3.Create(0.0, 1.0, 0.0));
        if (e1.Length2 < 1e-6)
        {
            e1 = up.Cross(Vector3.Create(1.0, 0.0, 0.0));
        }
        e1.Normalize();
        var e2 = up.Cross(e1);
        e2.Normalize();
        double a0 = _hash01(seed) * 2L * System.Math.PI;
        return D.Build(new DartList<Vector3>(), l2_ =>
        {
            for (double d = MinDistance; d <= MaxDistance; d += 4L)
            {
                for (long k = 0; k < 8; k++)
                {
                    l2_.Add((up + (((e1 * System.Math.Cos(a0 + ((k * System.Math.PI) / 4L))) + (e2 * System.Math.Sin(a0 + ((k * System.Math.PI) / 4L)))) * (d / r))).Normalized());
                }
            }
        });
    }

    /// <summary>
    /// El claro cerca de [start]: de los candidatos en tierra con
    /// pendiente &lt; 15° a [clearRadius], **el más plano a la vista** desde
    /// el inicio (sin una loma en medio); si ninguno está a la vista, el
    /// más plano; si ninguno es tan plano, el más plano en tierra (en el
    /// inicio, el jugador nacía dentro del armero); si todo es agua, el
    /// inicio. A igual pendiente, el
    /// primero. La escenografía no pone nada en él (`SceneryKeepout`).
    /// [surface]: radio del suelo en una dirección; [water]: si es agua.
    /// </summary>
    public static ClearingLayout Find(Vector3 start, long seed, System.Func<Vector3, double> surface, System.Func<Vector3, bool> water)
    {
        var dry = D.Build(new DartList<(Vector3, double)>(), l3_ =>
        {
            foreach (var dir2 in Candidates(start, seed))
            {
                if (!water(dir2))
                {
                    l3_.Add((dir2, SlopeAt(dir2, surface)));
                }
            }
        });
        var ok = dry.Where(((Vector3, double) c) => c.Item2 <= MaxSlope).ToList();
        Vector3 best(IEnumerable<(Vector3, double)> cs)
        {
            (Vector3, double)? b = default;
            foreach ((Vector3, double) c in cs)
            {
                // Por pasos de 1°: casi igual de plano cuenta igual (gana el
                // primero, determinista).
                if ((b is null) || _deg(c.Item2) < _deg(b.Value.Item2))
                {
                    b = c;
                }
            }
            return (b is { } t4_ ? t4_.Item1 : default(Vector3));
        }
        var dir = best(ok.Where(((Vector3, double) c) => InSight(start, c.Item1, surface))) ?? best(ok) ?? best(dry);
        if (dir is not null)
        {
            return Layout(dir * surface(dir), start);
        }
        return Layout(start.Clone(), start);
    }

    /// <summary>
    /// Desde los ojos en [start] ([eye] u sobre el suelo) se ve el armero
    /// del claro en [dir] (a [eye] u sobre su suelo): ningún punto del
    /// terreno entre los dos tapa la línea.
    /// </summary>
    public static bool InSight(Vector3 start, Vector3 dir, System.Func<Vector3, double> surface, double eye = 0.45)
    {
        var from = start + (start.Normalized() * eye);
        var to = dir * (surface(dir) + eye);
        for (long i = 1; i < 12; i++)
        {
            var p = from + ((to - from) * ((double)i / 12));
            var d = p.Normalized();
            if (surface(d) > p.Length)
            {
                return false;
            }
        }
        return true;
    }

    /// <summary>Las piezas alrededor de [center], el armero mirando a [toward].</summary>
    public static ClearingLayout Layout(Vector3 center, Vector3 toward)
    {
        var up = center.Normalized();
        var f = toward - center;
        f = f - (up * f.Dot(up));
        if (f.Length2 < 1e-8)
        {
            f = up.Cross(Vector3.Create(0.0, 1.0, 0.0));
            if (f.Length2 < 1e-8)
            {
                f = up.Cross(Vector3.Create(1.0, 0.0, 0.0));
            }
        }
        f.Normalize();
        return new ClearingLayout(center, f, up);
    }

    public static long _deg(double tan)
    {
        return D.Floor(((System.Math.Atan(tan) * 180L) / System.Math.PI));
    }

    /// <summary>
    /// La pendiente (tangente) más fuerte del claro: 8 direcciones, a 3 y
    /// a [clearRadius] u del centro.
    /// </summary>
    public static double SlopeAt(Vector3 dir, System.Func<Vector3, double> surface)
    {
        double h0 = surface(dir);
        var e1 = dir.Cross(Vector3.Create(0.0, 1.0, 0.0));
        if (e1.Length2 < 1e-6)
        {
            e1 = dir.Cross(Vector3.Create(1.0, 0.0, 0.0));
        }
        e1.Normalize();
        var e2 = dir.Cross(e1);
        e2.Normalize();
        double worst = 0.0;
        for (long k = 0; k < 8; k++)
        {
            double a = (k * System.Math.PI) / 4L;
            var e = (e1 * System.Math.Cos(a)) + (e2 * System.Math.Sin(a));
            foreach (double r in DartList<double>.Of(new double[] { 3.0, ClearRadius }))
            {
                var d = (dir + (e * (r / h0))).Normalized();
                worst = System.Math.Max(worst, System.Math.Abs((surface(d) - h0)) / r);
            }
        }
        return worst;
    }
}
