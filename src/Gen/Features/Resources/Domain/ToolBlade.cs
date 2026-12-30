// Traducido de features/resources/domain/tool_blade.dart.
#nullable disable
namespace Worldloom.Features.Resources.Domain;


/// <summary>Dónde tocó la hoja (`combate.md` §19, `recursos.md` §5.14).</summary>
public partial class BladeHit
{
    /// <summary>Qué fracción del tramo del paso había barrido (0–1) al tocar.</summary>
    public readonly double K;
    /// <summary>El barrido del hacha al tocar (rad, como [ChopPose.sweep]).</summary>
    public readonly double Sweep;
    /// <summary>El punto de la superficie del blanco donde entró el filo.</summary>
    public readonly Vector3 Point;
    /// <summary>
    /// Cuánto del eje del blanco, desde [BladeTarget.a] (u): en un tronco
    /// en pie, la altura del corte sobre su base.
    /// </summary>
    public readonly double Along;

    public BladeHit(double k, double sweep, Vector3 point, double along)
    {
        this.K = k;
        this.Sweep = sweep;
        this.Point = point;
        this.Along = along;
    }
}

/// <summary>
/// La hoja del hacha como volumen (`combate.md` §19, pedido del dueño
/// 2026-12-13: «el filo del hacha tiene su volumen y pega solo donde
/// toca»). Antes el tajo era un área: un arco de ±75° evaluado una vez en
/// el impacto (`ToolSweep`). Ahora la hoja es una **cápsula** que sigue
/// el barrido de la animación ([ChopSwing]): radial al cuerpo, de
/// [inner] a [outer] del eje, a la altura del tajo, y gira con el
/// barrido. Cada paso fijo se barre del ángulo del paso anterior al de
/// ahora en subpasos de ≤ [maxStepAngle] (un tajo rápido no atraviesa
/// un tronco fino) y el primer contacto gana. Dart puro.
/// </summary>
public partial class ChopBlade
{
    /// <summary>
    /// Del eje del cuerpo: donde empieza la parte que corta (la mano y el
    /// mango cerca de la cabeza) y la punta del filo (u).
    /// </summary>
    public const double Inner = 0.3;
    /// <summary>
    /// Del eje del cuerpo: donde empieza la parte que corta (la mano y el
    /// mango cerca de la cabeza) y la punta del filo (u).
    /// </summary>
    public const double Outer = 0.72;
    /// <summary>Medio grosor de la cabeza del hacha (u).</summary>
    public const double Thickness = 0.05;
    /// <summary>
    /// Lo más que gira la hoja entre dos pruebas (rad, ~3,4°: a 0,72 u del
    /// eje son 4 cm; el tronco más fino mide ~6).
    /// </summary>
    public const double MaxStepAngle = 0.06;
    /// <summary>Centro del cuerpo físico del viajero.</summary>
    public readonly Vector3 Center;
    public readonly Vector3 Up;
    /// <summary>El frente del tajo (barrido 0), en el plano del suelo.</summary>
    public readonly Vector3 Forward;
    /// <summary>La derecha del viajero (barrido +: atrás a la derecha).</summary>
    public Vector3 Right;
    /// <summary>Altura de la hoja sobre los pies (u).</summary>
    public readonly double Height;

    public ChopBlade(Vector3 center, Vector3 up, Vector3 forward, double height)
    {
        this.Center = center;
        this.Height = height;
        this.Up = up.Normalized();
        this.Forward = _flat(forward, up.Normalized());
        // Como la cámara y el combate (`HandView`, `_bladeWorld`): derecha =
        // arriba × adelante. Al revés quedaba espejado y la muesca salía a la
        // izquierda (dueño, 2026-12-13).
        var o1_ = this.Up.Cross(this.Forward);
        o1_.Normalize();
        Right = o1_;
    }

    public static Vector3 _flat(Vector3 f, Vector3 up)
    {
        var v = f - (up * f.Dot(up));
        if (v.Length2 > 1e-10)
        {
            return v.Normalized();
        }
        var o2_ = up.Cross((System.Math.Abs(up.Y) < 0.9) ? Vector3.Create(0.0, 1.0, 0.0) : Vector3.Create(1.0, 0.0, 0.0));
        o2_.Normalize();
        return o2_;
    }

    /// <summary>
    /// La hoja con el barrido [sweep]: de [inner] a [outer] por el rumbo
    /// del brazo, a [height] sobre los pies.
    /// </summary>
    public (Vector3, Vector3) Segment(double sweep)
    {
        var dir = (Forward * System.Math.Cos(sweep)) + (Right * System.Math.Sin(sweep));
        var mid = Center + (Up * (Height - TravelerBody.FeetBelowCenter));
        return (mid + (dir * Inner), mid + (dir * Outer));
    }

    /// <summary>
    /// El primer contacto al barrer de [from] a [to] (rad) contra
    /// [target]; null si no lo toca. Prueba el comienzo, cada subpaso y el
    /// final.
    /// </summary>
    public BladeHit SweepTo(double from, double to, (Vector3 A, Vector3 B, double Radius) target)
    {
        long n = System.Math.Max(1L, D.Ceil((System.Math.Abs((to - from)) / MaxStepAngle)));
        return SweepPath(D.Build(new DartList<(double K, (Vector3, Vector3) Seg, double Sweep)>(), l3_ =>
        {
            for (long i = 0; i <= n; i++)
            {
                l3_.Add((K: (double)i / n, Seg: Segment(from + (((to - from) * i) / n)), Sweep: from + (((to - from) * i) / n)));
            }
        }), target);
    }

    /// <summary>Cuántas pruebas hacen falta para barrer de [from] a [to] (rad).</summary>
    public static long StepsFor(double from, double to)
    {
        return System.Math.Max(1L, D.Ceil((System.Math.Abs((to - from)) / MaxStepAngle)));
    }

    /// <summary>
    /// Como [sweepTo], con la hoja dada pose por pose (dueño, 2026-12-15:
    /// «todavía está por aproximación»): [path] es el filo de verdad del
    /// hacha en la mano en cada prueba (`CampController._filoAt`), no un
    /// segmento ideal alrededor del eje. El primer contacto gana.
    /// </summary>
    public BladeHit SweepPath(DartList<(double K, (Vector3, Vector3) Seg, double Sweep)> path, (Vector3 A, Vector3 B, double Radius) target, double edge = 0.05)
    {
        foreach ((double K, (Vector3, Vector3) Seg, double Sweep) p in path)
        {
            var (a, b) = p.Seg;
            var (onBlade, onTarget, along) = ClosestSegments(a, b, target.A, target.B);
            var gap = onBlade - onTarget;
            double d = gap.Length;
            if (d > target.Radius + edge)
            {
                continue;
            }
            // El punto de la superficie que mira a la hoja.
            Vector3 @out = default;
            if (d > 1e-6)
            {
                @out = gap / d;
            }
            else
            {
                // La hoja pasa por el eje: el lado que mira al viajero.
                var back = Center - onTarget;
                @out = back - (Up * back.Dot(Up));
                if (@out.Length2 < 1e-10)
                {
                    @out.SetFrom(-Forward);
                }
                @out.Normalize();
            }
            return new BladeHit(k: p.K, sweep: p.Sweep, point: onTarget + (@out * target.Radius), along: along);
        }
        return null;
    }

    /// <summary>
    /// Los puntos más cercanos entre [p1]–[q1] y [p2]–[q2], y cuánto del
    /// segundo (u desde [p2]).
    /// </summary>
    public static (Vector3, Vector3, double) ClosestSegments(Vector3 p1, Vector3 q1, Vector3 p2, Vector3 q2)
    {
        var d1 = q1 - p1;
        var d2 = q2 - p2;
        var r = p1 - p2;
        double a = d1.Length2;
        double e = d2.Length2;
        double f = d2.Dot(r);
        double s = default;
        double t = default;
        if (a < 1e-12 && e < 1e-12)
        {
            s = t = 0.0;
        }
        else if (a < 1e-12)
        {
            s = 0.0;
            t = D.Clamp((double)(f / e), 0.0, 1.0);
        }
        else
        {
            double c = d1.Dot(r);
            if (e < 1e-12)
            {
                t = 0.0;
                s = D.Clamp((double)((-c) / a), 0.0, 1.0);
            }
            else
            {
                double b = d1.Dot(d2);
                double denom = a * e - b * b;
                s = (denom > 1e-12) ? D.Clamp((double)((b * f - c * e) / denom), 0.0, 1.0) : 0.0;
                t = (b * s + f) / e;
                if (t < 0L)
                {
                    t = 0.0;
                    s = D.Clamp((double)((-c) / a), 0.0, 1.0);
                }
                else if (t > 1L)
                {
                    t = 1.0;
                    s = D.Clamp((double)((b - c) / a), 0.0, 1.0);
                }
            }
        }
        return (p1 + (d1 * s), p2 + (d2 * t), t * System.Math.Sqrt(e));
    }
}
