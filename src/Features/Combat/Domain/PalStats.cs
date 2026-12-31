#nullable disable
namespace Worldloom.Features.Combat.Domain;

/// <summary>
/// Con qué entra tu criatura a pelear (`criaturas.md` §17.5): su nivel, su
/// cariño y lo que lleva puesto. La mochila muestra estos mismos números.
/// </summary>
public static class PalStats
{
    public static Combatant Of(Companion c, long? level = null, string id = "", string owner = "")
    {
        var g = Combatant.FromGenome(id, Side.Party, c.Genome, level: level ?? c.Strength, owner: owner, name: c.Name);
        var b = CompanionBoosts.Of(c, level);
        // Recibir menos daño, dicho como defensa (cada punto resta 3 %).
        double def = System.Math.Max(0, (1 - (1 - System.Math.Min(0.6, g.Def * 0.03)) * b.DamageTaken) / 0.03);
        return new Combatant(id: id, side: Side.Party, species: g.Species, seed: g.Seed, level: g.Level, elements: g.Elements, maxHp: D.Round(g.MaxHp * b.Vigor), atk: g.Atk * b.Damage, def: def, spd: g.Spd, techniques: g.Techniques, owner: owner, name: g.Name, aquatic: g.Aquatic);
    }

    /// <summary>Vida, fuerza, defensa y rapidez, como se muestran.</summary>
    public static long[] Shown(Companion c)
    {
        var s = Of(c);
        return [s.MaxHp, D.Round(s.Atk), D.Round(s.Def), D.Round(s.Spd * CompanionBoosts.Of(c).Speed)];
    }
}
