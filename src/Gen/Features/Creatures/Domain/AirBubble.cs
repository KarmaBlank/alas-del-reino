// Traducido de features/creatures/domain/air_bubble.dart.
#nullable disable
namespace Worldloom.Features.Creatures.Domain;


/// <summary>
/// La burbuja de aire de la montura que bucea (`criaturas.md` §18.6):
/// montado en una criatura de agua, al sumergirte te envuelve una burbuja
/// muy transparente a ti y a ella. Mientras vas montado respiras (el
/// oxígeno lo lleva Pesca: montado no baja, `pesca_y_cocina.md` §5.5).
///
/// Solo el estado que se dibuja: cuánto se ve (fundido), dónde va y de
/// qué tamaño. Dart puro, para probarlo y para el coop (se deriva de
/// «montado y bajo el agua», no hace falta mandarlo).
/// </summary>
public partial class AirBubble
{
    /// <summary>Segundos del fundido al entrar y al salir.</summary>
    public const double FadeTime = 0.6;
    /// <summary>Holgura alrededor de lo que envuelve (u).</summary>
    public const double Margin = 0.25;
    /// <summary>
    /// Lo que ocupa el jinete alrededor de su centro (u): el viajero mide
    /// ~0,49 u (dibujado ×1,8).
    /// </summary>
    public const double RiderReach = 0.35;
    /// <summary>Cuánto se ve (0–1, suave).</summary>
    public double Fade = 0.0;
    /// <summary>Radio actual (u); sigue al pedido sin saltos.</summary>
    public double Radius = 0.0;
    /// <summary>Centro actual.</summary>
    public readonly Vector3 Center = new Vector3(default(Vector3.CtorZero));

    public bool Visible
    {
        get => Fade > 0.001;
    }

    /// <summary>
    /// Un paso: [on] si vas montado bajo el agua; [wantCenter] y
    /// [wantRadius], lo que envuelve ahora.
    /// </summary>
    public void Step(double dt, bool on, Vector3 wantCenter, double wantRadius)
    {
        bool wasHidden = Fade <= 0.001;
        double d = dt / FadeTime;
        Fade = D.Clamp((double)(Fade + (on ? d : -d)), 0.0, 1.0);
        // Recién aparece: ya del tamaño justo (crece solo con el fundido).
        if (Radius <= 0L || wasHidden)
        {
            Radius = wantRadius;
            Center.SetFrom(wantCenter);
            return;
        }
        // El centro va pegado (la montura nada rápido); el radio se acomoda
        // en ~0,3 s cuando la criatura se estira o encoge.
        Center.SetFrom(wantCenter);
        double k = 1L - System.Math.Exp((-10L) * dt);
        Radius += (wantRadius - Radius) * k;
    }

    /// <summary>Opacidad del dibujo (0–1), con la curva suave del fundido.</summary>
    public double Shown
    {
        get => Fade * Fade * (3L - 2L * Fade);
    }

    /// <summary>
    /// La esfera que envuelve la columna de la criatura ([pos] x, y, z por
    /// eslabón; [radii]) y al jinete en [rider]: centro entre los dos
    /// extremos y radio hasta el borde más lejano, más [margin].
    /// </summary>
    public static (Vector3, double) Enclose(double[] pos, double[] radii, Vector3 rider)
    {
        // Centro: el medio de la caja que contiene todo (barato y estable).
        var lo = rider - Vector3.All(RiderReach);
        var hi = rider + Vector3.All(RiderReach);
        for (long i = 0; i < radii.Length; i++)
        {
            double r = radii[i];
            for (long a = 0; a < 3; a++)
            {
                double v = pos[i * 3 + a];
                lo[a] = System.Math.Min(lo[a], v - r);
                hi[a] = System.Math.Max(hi[a], v + r);
            }
        }
        var c = (lo + hi);
        c.Scale(0.5);
        double reach = rider.DistanceTo(c) + RiderReach;
        for (long i = 0; i < radii.Length; i++)
        {
            double dx = pos[i * 3] - c.X;
            double dy = pos[i * 3 + 1] - c.Y;
            double dz = pos[i * 3 + 2] - c.Z;
            reach = System.Math.Max(reach, System.Math.Sqrt(dx * dx + dy * dy + dz * dz) + radii[i]);
        }
        return (c, reach + Margin);
    }
}
