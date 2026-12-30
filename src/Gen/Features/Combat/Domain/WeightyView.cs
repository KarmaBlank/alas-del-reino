// Traducido de features/combat/domain/weighty_view.dart.
#nullable disable
namespace Worldloom.Features.Combat.Domain;


/// <summary>
/// La vista con peso (`combate.md` §18.11): cuánto se inclina, cabecea y
/// avanza la cámara (y con ella los brazos) según el golpe. Dart puro.
/// </summary>
public partial class CombatLean
{
    public static readonly CombatLean None = new CombatLean();
    /// <summary>Inclinación lateral (rad); + baja el lado derecho.</summary>
    public readonly double Roll;
    /// <summary>Cabeceo (rad); + mira hacia abajo.</summary>
    public readonly double Pitch;
    /// <summary>Avance de la cámara hacia donde mira (u); − hacia atrás.</summary>
    public readonly double Push;

    public CombatLean(double roll = 0.0, double pitch = 0.0, double push = 0.0)
    {
        this.Roll = roll;
        this.Pitch = pitch;
        this.Push = push;
    }
}

public static partial class WeightyView
{
    /// <summary>Inclinación máxima del tajo a dos manos y del fuerte (rad).</summary>
    public const double TwoHandRoll = 0.06981317007977318;
    /// <summary>Inclinación máxima del tajo a dos manos y del fuerte (rad).</summary>
    public const double HeavyRoll = 0.10471975511965977;
    /// <summary>Las armas de una mano se inclinan esto respecto de las de dos.</summary>
    public const double OneHandShare = 0.4;
    /// <summary>
    /// Lo que avanza el fuerte al soltarse (u, con carga 1) y lo que se
    /// recoge al cargarlo.
    /// </summary>
    public const double HeavyPush = 0.11;
    /// <summary>
    /// Lo que avanza el fuerte al soltarse (u, con carga 1) y lo que se
    /// recoge al cargarlo.
    /// </summary>
    public const double HeavyGather = 0.03;
    /// <summary>La estocada avanza poco.</summary>
    public const double ThrustPush = 0.04;
    /// <summary>Cuánto cierra el campo de visión el arco tenso a tope (§17.3).</summary>
    public const double BowFovClose = 0.2;

    /// <summary>Hacia dónde está alzada la hoja en la preparación: +1 a la derecha.</summary>
    public static double _side(SwingKind k)
    {
        return ((double)(k switch
        {
            var c1_ when (c1_ == SwingKind.Light1 || c1_ == SwingKind.Heavy) => 1.0,
            var c2_ when c2_ == SwingKind.Light2 => -1.0,
            var c3_ when c3_ == SwingKind.Light3 => 0.0,
        }));
    }

    public static double _ease(double p)
    {
        return p * p * (3L - 2L * p);
    }

    /// <summary>
    /// La vista para el cuerpo a cuerpo con [kind] en [phase] de [swing], a
    /// [progress] (0–1) de la fase, con [charge] (0–1) del fuerte.
    /// </summary>
    public static CombatLean Of(WeaponKind kind, MeleePhase phase, SwingKind swing, double progress, double charge = 0.0)
    {
        if (kind == WeaponKind.Caster)
        {
            return CombatLean.None;
        }
        double p = D.Clamp((double)progress, 0.0, 1.0);
        bool two = kind == WeaponKind.TwoHand;
        double share = two ? 1.0 : OneHandShare;
        bool heavy = swing == SwingKind.Heavy;
        double maxRoll = (heavy ? HeavyRoll : TwoHandRoll) * share;
        double side = _side(swing);
        double pushK = two ? 1.3 : 1.0;
        switch (phase)
        {
            case var c4_ when c4_ == MeleePhase.Charging:
                // Se recoge: atrás, el lado del arma bajo, mirando un poco arriba.
                double c = D.Clamp((double)charge, 0.0, 1.0);
                return new CombatLean(roll: maxRoll * 0.7 * c, pitch: (-0.02) * c * share, push: (-HeavyGather) * c * pushK);
            case var c5_ when c5_ == MeleePhase.Windup:
                // Lleva el peso al lado donde alza la hoja.
                double e = _ease(p);
                return new CombatLean(roll: side * maxRoll * 0.7 * e, pitch: (-0.015) * e * share, push: heavy ? (-HeavyGather) * pushK * e : 0.0);
            case var c6_ when c6_ == MeleePhase.Active:
                // Cruza al otro lado con el tajo; el fuerte y la estocada avanzan.
                double e2 = _ease(p);
                double from = side * maxRoll * 0.7;
                double to = (-side) * maxRoll;
                double f = System.Math.Sin(System.Math.PI * System.Math.Min(1.0, p * 1.2));
                double push = heavy ? HeavyPush * (0.6 + 0.4 * D.Clamp((double)charge, 0.0, 1.0)) * pushK : (swing == SwingKind.Light3) ? ThrustPush * pushK : 0.0;
                // El fuerte sale de donde se recogió (sin saltos).
                double gather = heavy ? (-HeavyGather) * pushK * (1L - e2) : 0.0;
                return new CombatLean(roll: from + (to - from) * e2, pitch: (heavy ? 0.045 : 0.015) * share * f, push: gather + push * f);
            case var c7_ when c7_ == MeleePhase.Recover:
                // Vuelve a su sitio en la primera mitad del reposo.
                double k = 1L - _ease(System.Math.Min(1.0, p * 2L));
                return new CombatLean(roll: (-side) * maxRoll * k);
            case var c8_ when c8_ == MeleePhase.Idle:
            case var c9_ when c9_ == MeleePhase.Blocking:
            case var c10_ when c10_ == MeleePhase.Staggered:
                return CombatLean.None;
            default: throw new DartStateError("switch");
        }
    }
}

/// <summary>
/// El sonido en capas de cada golpe (`combate.md` §18.11): el silbido al
/// aire, el choque según el material (lo elige el controlador) y la capa
/// grave del peso. Dart puro.
/// </summary>
public static partial class ImpactLayers
{

    /// <summary>El silbido: el arma pesada y el fuerte, más graves y fuertes.</summary>
    public static (double Gain, double Pitch) Swish(SwingKind k, WeaponKind w)
    {
        bool two = w == WeaponKind.TwoHand;
        bool heavy = k == SwingKind.Heavy;
        return (Gain: (heavy ? 1.0 : 0.75) * (two ? (double)(1.15) : (double)(1L)), Pitch: (heavy ? 0.7 : ((k == SwingKind.Light3) ? (double)(1.2) : (double)(1L))) * (two ? 0.82 : 1.0));
    }

    /// <summary>El choque del material: el fuerte, más fuerte y grave.</summary>
    public static (double Gain, double Pitch) Material(SwingKind k, WeaponKind w)
    {
        bool two = w == WeaponKind.TwoHand;
        bool heavy = k == SwingKind.Heavy;
        return (Gain: heavy ? 1.3 : 1.0, Pitch: (heavy ? 0.75 : ((k == SwingKind.Light3) ? (double)(1.1) : (double)(1L))) * (two ? 0.9 : 1.0));
    }

    /// <summary>La capa grave del golpe que conecta: crece con el peso.</summary>
    public static (double Gain, double Pitch) Thump(SwingKind k, WeaponKind w, double charge = 0.0)
    {
        bool two = w == WeaponKind.TwoHand;
        double @base = ((double)(k switch
        {
            var c11_ when (c11_ == SwingKind.Light1 || c11_ == SwingKind.Light2) => 0.35,
            var c12_ when c12_ == SwingKind.Light3 => 0.5,
            var c13_ when c13_ == SwingKind.Heavy => 0.8 + 0.4 * D.Clamp((double)charge, 0.0, 1.0),
        }));
        return (Gain: System.Math.Min(1.4, @base * (two ? (double)(1.3) : (double)(1L))), Pitch: ((k == SwingKind.Heavy) ? (double)(0.8) : (double)(1L)) * (two ? 0.85 : 1.0));
    }

    /// <summary>
    /// La capa grave de un golpe que te llega: bloqueado, suave; con la
    /// guardia rota o recibido, fuerte; con parry, nada (suena la
    /// campanada).
    /// </summary>
    public static (double Gain, double Pitch)? Received(GuardResult r, double weight)
    {
        return (((double Gain, double Pitch)?)(r switch
        {
            var c14_ when c14_ == GuardResult.Parried => null,
            var c15_ when c15_ == GuardResult.Blocked => (Gain: 0.45 * weight, Pitch: 1.1),
            var c16_ when c16_ == GuardResult.GuardBroken => (Gain: 0.9 * weight, Pitch: 0.85),
            var c17_ when c17_ == GuardResult.Hit => (Gain: 0.7 * weight, Pitch: 0.9),
        }));
    }
}
