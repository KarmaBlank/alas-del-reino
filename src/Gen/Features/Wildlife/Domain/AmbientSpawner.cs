// Traducido de features/wildlife/domain/ambient_spawner.dart.
#nullable disable
namespace Worldloom.Features.Wildlife.Domain;


/// <summary>
/// Una bandada o un grupo de patos que nace en una celda
/// (`pesca_y_cocina.md` §13.2). Sale de la semilla del mundo y la celda:
/// igual en cualquier máquina, aunque no se sincroniza.
/// </summary>
public partial class AmbientGroupSpawn
{
    public readonly long Id;
    /// <summary>Lugar dentro de la celda (0–1 en cada lado).</summary>
    public readonly double Fu;
    /// <summary>Lugar dentro de la celda (0–1 en cada lado).</summary>
    public readonly double Fv;
    public readonly long Count;
    public readonly long Seed;

    public AmbientGroupSpawn(long id, double fu, double fv, long count, long seed)
    {
        this.Id = id;
        this.Fu = fu;
        this.Fv = fv;
        this.Count = count;
        this.Seed = seed;
    }
}

public static partial class AmbientSpawner
{
    /// <summary>Parte de las celdas de pradera o borde con bandada de gorriones.</summary>
    public const double FlockChance = 0.35;
    /// <summary>Parte de las celdas de agua dulce o bahía con patos.</summary>
    public const double DuckChance = 0.4;

    public static DartRandom _rand(long seed, SurfaceCell c, long salt)
    {
        return new DartRandom(CreatureGenomeLib.MixSeed(seed, c.Face * 1000003 + c.I, c.J, salt));
    }

    /// <summary>La bandada de [c] (o null) según su hábitat.</summary>
    public static AmbientGroupSpawn FlockIn(long worldSeed, SurfaceCell c, AnimalHabitat habitat)
    {
        if ((habitat != AnimalHabitat.Meadow) && (habitat != AnimalHabitat.Edge))
        {
            return null;
        }
        var r = _rand(worldSeed, c, 0x5a77L);
        if (r.NextDouble() >= FlockChance)
        {
            return null;
        }
        return new AmbientGroupSpawn(id: CreatureGenomeLib.MixSeed(worldSeed, c.Face, c.I, c.J ^ 0x5a77) & 0x3fffffff, fu: 0.2 + 0.6 * r.NextDouble(), fv: 0.2 + 0.6 * r.NextDouble(), count: 6 + r.NextInt(7L), seed: r.NextInt(D.Shl(1L, 30)));
    }

    /// <summary>Los patos de [c] (o null): solo en agua dulce o bahía ([calm]).</summary>
    public static AmbientGroupSpawn DucksIn(long worldSeed, SurfaceCell c, bool calm)
    {
        if (!calm)
        {
            return null;
        }
        var r = _rand(worldSeed, c, 0xd0cL);
        if (r.NextDouble() >= DuckChance)
        {
            return null;
        }
        return new AmbientGroupSpawn(id: CreatureGenomeLib.MixSeed(worldSeed, c.Face, c.I, c.J ^ 0xd0c) & 0x3fffffff, fu: 0.2 + 0.6 * r.NextDouble(), fv: 0.2 + 0.6 * r.NextDouble(), count: 2 + r.NextInt(4L), seed: r.NextInt(D.Shl(1L, 30)));
    }
}
