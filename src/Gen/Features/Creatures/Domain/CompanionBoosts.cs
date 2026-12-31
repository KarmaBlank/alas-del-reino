// Traducido de features/creatures/domain/companion_boosts.dart.
#nullable disable
namespace Worldloom.Features.Creatures.Domain;


/// <summary>
/// Lo que suman el nivel, el cariño y el equipo de una compañera
/// (`criaturas.md` §17.6, §17.7): multiplicadores que leen el combate y
/// las monturas. Todos valen 1 sin nada. Dart puro.
/// </summary>
public partial class CompanionBoosts
{
    /// <summary>Aguante máximo en pelea.</summary>
    public readonly double Vigor;
    /// <summary>Daño de sus técnicas (a pie, montada y la que sueltas).</summary>
    public readonly double Damage;
    /// <summary>Daño que recibe.</summary>
    public readonly double DamageTaken;
    /// <summary>Rapidez al correr y montada.</summary>
    public readonly double Speed;
    /// <summary>Estamina máxima de montura.</summary>
    public readonly double Stamina;
    /// <summary>× de la recarga de la estamina montada (silla de juncos: 1,25).</summary>
    public readonly double StaminaRegen;
    /// <summary>× de la estamina del impulso (silla de montura: 0,85).</summary>
    public readonly double SprintCost;
    /// <summary>× de lo que cae planeando (amuleto de planeo, arnés).</summary>
    public readonly double GlideSink;
    /// <summary>× de la rapidez nadando (aletas).</summary>
    public readonly double SwimSpeed;
    /// <summary>Carga de la habilidad que sueltas (Q).</summary>
    public readonly double AbilityCharge;
    /// <summary>Recuperación de aguante fuera de pelea.</summary>
    public readonly double Recovery;

    public CompanionBoosts(double vigor = 1.0, double damage = 1.0, double damageTaken = 1.0, double speed = 1.0, double stamina = 1.0, double staminaRegen = 1.0, double sprintCost = 1.0, double glideSink = 1.0, double swimSpeed = 1.0, double abilityCharge = 1.0, double recovery = 1.0)
    {
        this.Vigor = vigor;
        this.Damage = damage;
        this.DamageTaken = damageTaken;
        this.Speed = speed;
        this.Stamina = stamina;
        this.StaminaRegen = staminaRegen;
        this.SprintCost = sprintCost;
        this.GlideSink = glideSink;
        this.SwimSpeed = swimSpeed;
        this.AbilityCharge = abilityCharge;
        this.Recovery = recovery;
    }

    /// <summary>
    /// Lo que crece en todo por su nivel: de 0 a +25 % en el 30. El cariño pone el
    /// tope, +5 % por corazón (§17.6).
    /// </summary>
    public static double Growth(long level, double bond) =>
        System.Math.Min(LevelGrowth(level), HeartCap(bond));

    public static double LevelGrowth(long level) => 0.25 * (level - 1) / (Companion.MaxLevel - 1);
    public static double HeartCap(double bond) => 0.05 * D.Clamp(Hearts.Of(bond), 1L, 5L);

    public static CompanionBoosts Of(Companion c, long? level = null)
    {
        double g = Growth(level ?? c.Level, c.Bond);
        // El equipo (`fauna_por_planeta.md` §5): todo lo puesto, multiplicado.
        var fx = c.Gear.Effects;
        return new CompanionBoosts(vigor: 1 + g, damage: (1 + g) * fx.Damage, damageTaken: (1 - g) * fx.DamageTaken, speed: (1 + g) * fx.Speed, stamina: (1 + g) * fx.MaxStamina, staminaRegen: fx.StaminaRegen, sprintCost: fx.SprintCost, glideSink: fx.GlideSink, swimSpeed: fx.SwimSpeed, abilityCharge: (1 + g) * fx.AbilityCharge, recovery: fx.Recovery);
    }
}
