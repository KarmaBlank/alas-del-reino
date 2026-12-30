// Traducido de features/creatures/domain/planet_flight.dart.
#nullable disable
namespace Worldloom.Features.Creatures.Domain;


/// <summary>
/// Quién vuela y quién planea en el Códice de un planeta
/// (`criaturas.md` §20.5–20.6). Dart puro.
///
/// Se aplica **después** de generar cada especie y sin tiradas nuevas: los
/// nombres, colores, tamaños y números no cambian (las partidas guardadas
/// siguen igual). Solo agrega el medio de aire y la parte del cuerpo con
/// [PlanetSpecies.copy].
/// </summary>
public static partial class PlanetFlight
{
    /// <summary>
    /// Lo que gana cada bioma, en orden, entre sus monturas sin alas (la más
    /// chica primero): (aire, parte, si le salen alas).
    /// </summary>
    public static readonly DartMap<Habitat, DartList<(AirStyle, GlidePart, bool)>> Quotas = new DartMap<Habitat, DartList<(AirStyle, GlidePart, bool)>>
    {
        { Habitat.Meadow, DartList<(AirStyle, GlidePart, bool)>.Unmodifiable(new (AirStyle, GlidePart, bool)[]
        {
            (AirStyle.Glide, GlidePart.ShortWings, true),
        }) },
        { Habitat.Forest, DartList<(AirStyle, GlidePart, bool)>.Unmodifiable(new (AirStyle, GlidePart, bool)[]
        {
            (AirStyle.Glide, GlidePart.Membrane, false),
            (AirStyle.Glide, GlidePart.Membrane, false),
        }) },
        { Habitat.Dryland, DartList<(AirStyle, GlidePart, bool)>.Unmodifiable(new (AirStyle, GlidePart, bool)[]
        {
            (AirStyle.Glide, GlidePart.RibSail, false),
        }) },
        { Habitat.Peaks, DartList<(AirStyle, GlidePart, bool)>.Unmodifiable(new (AirStyle, GlidePart, bool)[]
        {
            (AirStyle.Glide, GlidePart.ShortWings, true),
        }) },
        { Habitat.Rocky, DartList<(AirStyle, GlidePart, bool)>.Unmodifiable(new (AirStyle, GlidePart, bool)[]
        {
            (AirStyle.Fly, GlidePart.None, true),
        }) },
    };

    /// <summary>
    /// Las monturas que ya nacen con alas (reino aire): en las cumbres
    /// vuelan; en el bosque y la pradera (el 12 % al azar), planean.
    /// </summary>
    public static (AirStyle, GlidePart) _winged(Habitat b)
    {
        return (b == Habitat.Peaks) ? (AirStyle.Fly, GlidePart.None) : (AirStyle.Glide, GlidePart.ShortWings);
    }

    /// <summary>
    /// Las 143 comunes, con su aire. [niches] y [species] van en el mismo
    /// orden (el de `PlanetCodex.niches`).
    /// </summary>
    public static DartList<SpeciesDef> Assign(DartList<Niche> niches, DartList<SpeciesDef> species)
    {
        var @out = DartList<SpeciesDef>.Of(species);
        var byBiome = new DartMap<Habitat, DartList<long>>();
        for (long i = 0; i < species.Length && i < niches.Length; i++)
        {
            var n = niches[i];
            if ((n.Role != NicheRole.Mount) || (!species[i].Rideable))
            {
                continue;
            }
            if (species[i].Mount != MountKind.Land)
            {
                continue;
            }
            if (species[i].Wings)
            {
                var (air, part) = _winged(n.Biome);
                @out[i] = PlanetSpecies.Copy(species[i], airStyle: air, glidePart: part);
                continue;
            }
            (byBiome[n.Biome] ??= new DartList<long>()).Add(i);
        }
        foreach (var it1_ in Quotas.Entries)
        {
            var b = it1_.Key;
            var quota = it1_.Value;
            var list = byBiome[b] ?? new DartList<long>();
            var order = D.Build(new DartList<long>(), l2_ =>
            {
                l2_.AddAll(list);
            });
            order.Sort((long x, long y) =>
            {
                long c = D.Compare(species[x].MaxSize, species[y].MaxSize);
                return (c != 0) ? c : D.Compare(species[x].Number, species[y].Number);
            });
            for (long k = 0; k < quota.Length && k < order.Length; k++)
            {
                var (air, part, wings) = quota[k];
                long i = order[k];
                @out[i] = PlanetSpecies.Copy(species[i], wings: wings || species[i].Wings, airStyle: air, glidePart: part);
            }
        }
        return @out;
    }

    /// <summary>
    /// Las legendarias (§20.5): vuelan la de cumbres (#145) y la de
    /// roquedal (#151); planea la de bosque (#144). [legends] en el orden
    /// de `PlanetCodex` (bosque, cumbres, tundra, meseta, pradera, bahía,
    /// pantano, roquedal).
    /// </summary>
    public static DartList<Legend> AssignLegends(DartList<Legend> legends)
    {
        return D.Build(new DartList<Legend>(), l3_ =>
        {
            for (long i = 0; i < legends.Length; i++)
            {
                l3_.Add(((Legend)(i switch
                {
                    0 => _legend(legends[i], AirStyle.Glide, GlidePart.Membrane, false),
                    var c4_ when (c4_ == 1L || c4_ == 7L) => _legend(legends[i], AirStyle.Fly, GlidePart.None, true),
                    _ => legends[i],
                })));
            }
        });
    }

    public static Legend _legend(Legend l, AirStyle air, GlidePart part, bool wings)
    {
        return new Legend(PlanetSpecies.Copy(l.Species, wings: wings || l.Species.Wings, airStyle: air, glidePart: part), l.Condition, bondedNeeded: l.BondedNeeded);
    }
}
