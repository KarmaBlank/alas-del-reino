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

    /// <summary>«trigo dorado, fibra».</summary>
    public static string Foods(FarmSpecies s) => string.Join(", ", Enumerable.Select(s.Foods, f => f == "*semilla" ? "semillas" : Items.Of(f).Name.ToLowerInvariant()));

    /// <summary>Cómo va el corral y qué conviene, en una línea.</summary>
    public static string Say(IEnumerable<PenAnimal> pen, double now)
    {
        var all = Enumerable.ToList(pen);
        if (all.Count == 0) return "Corral vacío: trae un animal con un lazo o con su comida en la mano";
        var head = $"Corral {all.Count}/{PenRules.Capacity}";
        if (all.Count >= PenRules.Capacity) return $"{head}: está lleno";
        if (Enumerable.FirstOrDefault(all, a => a.InLove(now)) is { } love) return $"{head}: dale de comer a otra {love.Species.Role} y tendrán una cría";
        foreach (var g in Enumerable.GroupBy(Enumerable.Where(all, a => a.Adult(now)), a => a.Species))
        {
            if (Enumerable.Count(g) < 2) continue;
            if (Enumerable.Count(g, a => now >= a.CoolUntil) >= 2) return $"{head}: dale {Foods(g.Key)} a dos y tendrán una cría";
            var wait = System.Math.Ceiling((Enumerable.ElementAt(Enumerable.OrderBy(g, a => a.CoolUntil), 1).CoolUntil - now) / 60);
            return $"{head}: podrán criar otra vez en {wait:0} min";
        }
        return Enumerable.Any(all, a => !a.Adult(now)) ? $"{head}: la cría está creciendo; si come, crece antes" : $"{head}: con otro igual podrán criar";
    }
}
