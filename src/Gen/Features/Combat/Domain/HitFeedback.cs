// Traducido de features/combat/domain/hit_feedback.dart.
#nullable disable
namespace Worldloom.Features.Combat.Domain;


/// <summary>
/// De qué está hecho lo que golpeas (`combate.md` §4.6): elige el
/// sonido del impacto.
/// </summary>
public sealed partial class HitMaterial : DartEnum
{
    public static readonly HitMaterial Flesh = new("flesh", 0);
    public static readonly HitMaterial Hard = new("hard", 1);
    public static readonly HitMaterial Wet = new("wet", 2);

    public static readonly DartList<HitMaterial> Values = DartList<HitMaterial>.Unmodifiable(new HitMaterial[] { Flesh, Hard, Wet });

    private HitMaterial(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>
/// El feedback de un golpe que conecta o no (`combate.md` §4.6): parón,
/// temblor, retroceso y material. Dart puro.
/// </summary>
public static partial class HitFeedback
{
    /// <summary>Pausa al recibir un golpe y al bloquearlo (s).</summary>
    public const double HurtStop = 0.06;
    /// <summary>Pausa al recibir un golpe y al bloquearlo (s).</summary>
    public const double BlockStop = 0.04;
    /// <summary>
    /// Cuánto dura el rebote del arma al conectar y el desacomodo de la
    /// mano al recibir (s).
    /// </summary>
    public const double BounceTime = 0.15;
    /// <summary>
    /// Cuánto dura el rebote del arma al conectar y el desacomodo de la
    /// mano al recibir (s).
    /// </summary>
    public const double KnockTime = 0.25;
    /// <summary>La cámara lenta del parry: (segundos, escala del tiempo).</summary>
    public static readonly (double, double) ParrySlow = (0.2, 0.25);
    /// <summary>El destello del parry (s).</summary>
    public const double ParryFlash = 0.15;

    /// <summary>El material del cuerpo de una criatura.</summary>
    public static HitMaterial MaterialOf(BodyPlan plan, DartList<CreatureElement> elements)
    {
        if ((plan == BodyPlan.Fish) || (plan == BodyPlan.Manta))
        {
            return HitMaterial.Wet;
        }
        CreatureElement first = elements.IsEmpty ? (CreatureElement)(null) : (CreatureElement)(((CreatureElement)(object)elements.First));
        if (first == CreatureElement.Water)
        {
            return HitMaterial.Wet;
        }
        if ((first == CreatureElement.Stone) || (first == CreatureElement.Earth))
        {
            return HitMaterial.Hard;
        }
        if ((plan == BodyPlan.Serpent) || (plan == BodyPlan.Tentacled))
        {
            return HitMaterial.Hard;
        }
        return HitMaterial.Flesh;
    }

    /// <summary>
    /// Cuánto se congela el mundo al conectar (s, §4.6.1): el fuerte sube
    /// con la carga hasta 90 ms.
    /// </summary>
    public static double HitStop(SwingKind k, double charge = 0.0)
    {
        return ((double)(k switch
        {
            var c1_ when (c1_ == SwingKind.Light1 || c1_ == SwingKind.Light2) => 0.055,
            var c2_ when c2_ == SwingKind.Light3 => 0.065,
            var c3_ when c3_ == SwingKind.Heavy => 0.075 + 0.015 * D.Clamp((double)charge, 0.0, 1.0),
        }));
    }

    /// <summary>Cuánto retrocede la cabeza de la criatura (pico, × su tamaño).</summary>
    public static double Recoil(SwingKind k)
    {
        return ((double)(k switch
        {
            var c4_ when (c4_ == SwingKind.Light1 || c4_ == SwingKind.Light2) => 0.12,
            var c5_ when c5_ == SwingKind.Light3 => 0.18,
            var c6_ when c6_ == SwingKind.Heavy => 0.28,
        }));
    }

    /// <summary>El retroceso de una flecha o un hechizo (a tope, el doble).</summary>
    public static double RecoilRanged(double charge)
    {
        return (charge >= 0.95) ? 0.2 : 0.1;
    }

    /// <summary>La sacudida al recibir [damage] (rad): sube con el daño, con tope.</summary>
    public static double HurtKick(double damage)
    {
        return D.Clamp((double)(0.015 + 0.0015 * damage), 0.015, 0.06);
    }

    /// <summary>El temblor de cámara (giro, cabeceo) en rad.</summary>
    public static (double, double) Kick(SwingKind k)
    {
        return (((double, double))(k switch
        {
            var c7_ when c7_ == SwingKind.Light1 => (0.02, 0.012),
            var c8_ when c8_ == SwingKind.Light2 => (-0.02, 0.012),
            var c9_ when c9_ == SwingKind.Light3 => (0.0, 0.02),
            var c10_ when c10_ == SwingKind.Heavy => (0.05, 0.03),
        }));
    }

    /// <summary>Cuánto retrocede la salvaje (u).</summary>
    public static double Knockback(SwingKind k)
    {
        return ((double)(k switch
        {
            var c11_ when (c11_ == SwingKind.Light1 || c11_ == SwingKind.Light2) => 0.4,
            var c12_ when c12_ == SwingKind.Light3 => 0.6,
            var c13_ when c13_ == SwingKind.Heavy => 1.0,
        }));
    }
}
