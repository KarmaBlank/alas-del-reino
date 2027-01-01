#nullable disable
using System.Collections.Generic;
using System.Linq;
namespace Worldloom.Features.Farm.Domain;
using Inventory = global::Worldloom.Features.Inventory.Domain.Inventory;

/// <summary>Dar de comer en el corral: a quién, con qué, y cómo se cuenta (`granja.md` §7.1 y §7.2).</summary>
public static class PenFeeding
{
    /// <summary>Una pareja lista para criar y dos comidas suyas del cofre; null si el corral está lleno o falta algo.</summary>
    public static (long A, long B, string Food)? Pair(IEnumerable<PenAnimal> pen, IEnumerable<(long, Inventory)> chests, double now)
    {
        var all = Enumerable.ToList(pen);
        if (all.Count >= PenRules.Capacity) return null;
        foreach (var s in FarmAnimals.All)
        {
            var two = Enumerable.ToList(Enumerable.Take(Enumerable.OrderBy(Enumerable.Where(all, a => a.Species == s && a.Adult(now) && !a.InLove(now) && now >= a.CoolUntil), a => a.Id), 2));
            if (two.Count < 2) continue;
            var have = new SortedDictionary<string, long>(System.StringComparer.Ordinal);
            foreach (var (_, chest) in chests)
                foreach (var slot in chest.Slots)
                    if (slot is not null && s.Eats(slot.Id)) have[slot.Id] = have.GetValueOrDefault(slot.Id) + slot.Count;
            foreach (var (id, n) in have) if (n >= 2) return (two[0].Id, two[1].Id, id);
        }
        return null;
    }

    /// <summary>Lo que come [s], para dibujarlo; «semillas» es la del primer cultivo.</summary>
    public static IEnumerable<string> Shown(FarmSpecies s) => Enumerable.Select(s.Foods, f => f == "*semilla" ? Seed : f);
    static string Seed => _seed ??= Enumerable.First(Enumerable.Select(Plants.All, p => p.Seed), x => x.StartsWith("semilla_"));
    static string _seed;
}
