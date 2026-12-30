// Traducido de features/creatures/domain/mount_strike.dart.
#nullable disable
namespace Worldloom.Features.Creatures.Domain;


/// <summary>Cómo se mueve la montura al pegar con ella (`combate.md` §9.1).</summary>
public sealed partial class MountStrikeKind : DartEnum
{
    /// <summary>Clic: la técnica básica, un mordisco o zarpazo al frente.</summary>
    public static readonly MountStrikeKind Bite = new("bite", 0);
    /// <summary>Clic derecho de golpe: se encabrita y lanza al frente.</summary>
    public static readonly MountStrikeKind Shot = new("shot", 1);
    /// <summary>Clic derecho de área: se alza y pisa fuerte.</summary>
    public static readonly MountStrikeKind Stomp = new("stomp", 2);
    /// <summary>Q: la embestida, cabeza baja y adelante.</summary>
    public static readonly MountStrikeKind Ram = new("ram", 3);

    public static readonly DartList<MountStrikeKind> Values = DartList<MountStrikeKind>.Unmodifiable(new MountStrikeKind[] { Bite, Shot, Stomp, Ram });

    private MountStrikeKind(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>
/// La animación procedural de un golpe montado: a cada instante dice
/// cuánto se adelanta el cuerpo, cuánto baja la cabeza, el cabeceo del
/// lomo y el rebote de la silla. Tres tiempos: preparar (hacia atrás o
/// arriba), golpe (rápido) y volver (suave). Dart puro, sin memoria por
/// cuadro.
/// </summary>
public partial class MountStrike
{
    /// <summary>Dónde termina el preparar y el golpe (fracción de [duration]).</summary>
    public const double WindupEnd = 0.3;
    /// <summary>Dónde termina el preparar y el golpe (fracción de [duration]).</summary>
    public const double StrikeEnd = 0.55;
    public readonly MountStrikeKind Kind;
    public double T = 0.0;

    public MountStrike(MountStrikeKind kind)
    {
        this.Kind = kind;
    }

    /// <summary>Lo que dura cada una (s).</summary>
    public static double Duration(MountStrikeKind k)
    {
        return ((double)(k switch
        {
            var c1_ when c1_ == MountStrikeKind.Bite => 0.35,
            var c2_ when c2_ == MountStrikeKind.Shot => 0.45,
            var c3_ when c3_ == MountStrikeKind.Stomp => 0.55,
            var c4_ when c4_ == MountStrikeKind.Ram => 0.6,
        }));
    }

    public bool Done
    {
        get => T >= Duration(Kind);
    }

    public void Step(double dt)
    {
        T = System.Math.Min(Duration(Kind), T + dt);
    }

    /// <summary>La curva del golpe: −[back] al preparar, 1 en el golpe y vuelve a 0.</summary>
    public static double Swing(double u, double back = 0.3)
    {
        double ease(double k)
        {
            double c = D.Clamp((double)k, 0.0, 1.0);
            return c * c * (3L - 2L * c);
        }
        if (u <= 0L || u >= 1L)
        {
            return 0.0;
        }
        if (u < WindupEnd)
        {
            return (-back) * ease(u / WindupEnd);
        }
        if (u < StrikeEnd)
        {
            return (-back) + (1L + back) * ease((u - WindupEnd) / (StrikeEnd - WindupEnd));
        }
        return 1L - ease((u - StrikeEnd) / (1L - StrikeEnd));
    }

    /// <summary>
    /// La pose ahora, para una montura de tamaño [size]:
    /// - surge: cuánto se adelanta el cuerpo (u, + adelante);
    /// - dip: cuánto baja la cabeza (u);
    /// - pitch: cabeceo del lomo (rad, + nariz abajo);
    /// - bob: rebote de la silla (u, + arriba).
    /// </summary>
    public (double Bob, double Dip, double Pitch, double Surge) Pose(double size)
    {
        double u = T / Duration(Kind);
        switch (Kind)
        {
            case var c5_ when c5_ == MountStrikeKind.Bite:
                double s = Swing(u);
                return (Bob: 0.0, Dip: 0.5 * size * System.Math.Max(0.0, s), Pitch: 0.12 * s, Surge: 0.35 * size * s);
            case var c6_ when c6_ == MountStrikeKind.Shot:
                // Se encabrita (nariz arriba) y suelta al frente.
                double s2 = Swing(u, back: 0.8);
                return (Bob: 0.1 * size * System.Math.Max(0.0, -s2), Dip: 0.2 * size * System.Math.Max(0.0, s2), Pitch: 0.1 * s2, Surge: 0.2 * size * System.Math.Max(0.0, s2));
            case var c7_ when c7_ == MountStrikeKind.Stomp:
                // Se alza (rebote arriba) y pisa (abajo, cabeza baja).
                double s3 = Swing(u, back: 1.0);
                return (Bob: 0.25 * size * (-s3), Dip: 0.3 * size * System.Math.Max(0.0, s3), Pitch: 0.14 * s3, Surge: 0.0);
            case var c8_ when c8_ == MountStrikeKind.Ram:
                double s4 = Swing(u, back: 0.2);
                return (Bob: 0.0, Dip: 0.4 * size * System.Math.Max(0.0, s4), Pitch: 0.1 * s4, Surge: 1.0 * size * s4);
            default: throw new DartStateError("switch");
        }
    }
}
