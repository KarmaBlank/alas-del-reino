#nullable disable
using System.Collections.Generic;
namespace Worldloom.Features.Farm.Domain;

/// <summary>
/// La huerta de unos vecinos (`granja.md` §4.8): las mismas celdas, plantas y crecimiento que
/// las del jugador. Lo que hacen los vecinos sale de la semilla y del reloj; solo se guarda lo
/// que tocó un jugador.
/// </summary>
public sealed class NeighborGarden(string id, long wide, long deep, long seed)
{
    /// <summary>Lo que se puede tomar por día sin que les moleste.</summary>
    public const int Free = 3;
    /// <summary>Lo que siembran: lo común.</summary>
    static readonly PlantDef[] Common = System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Where(Plants.All, p => p.Rarity == PlantRarity.Common));

    public readonly string Id = id;
    public readonly long Wide = wide, Deep = deep;
    readonly long _roll = PlantsLib.MixRoll(seed, Hash(id));
    /// <summary>Lo último que hizo un jugador en cada celda: cosechar (sin planta) o sembrar.</summary>
    public readonly Dictionary<long, (double At, string Plant)> Touched = [];

    /// <summary>Igual en todas las PC (el de C# cambia cada vez que se abre el juego).</summary>
    public static long Hash(string s)
    {
        uint h = 2166136261;
        foreach (char c in s) h = (h ^ c) * 16777619;
        return h & 0x7fffffff;
    }

    public IEnumerable<long> Cells()
    {
        for (long j = 0; j < Deep; j++) for (long i = 0; i < Wide; i++) yield return PlotRules.Key(i, j);
    }

    /// <summary>Cada surco lleva un cultivo.</summary>
    public PlantDef CropOf(long key) => Common[D.Mod(_roll + PlotRules.Unkey(key).Item2 * 3, Common.Length)];

    /// <summary>Lo que tardan en volver a sembrar (s).</summary>
    public double Resow(long key) => 240 + D.Mod(PlantsLib.MixRoll(_roll, key, 1), 240);
    double Hold(long key) => 900 + D.Mod(PlantsLib.MixRoll(_roll, key, 2), 900);

    /// <summary>Si lo que hay ahí lo sembró un jugador.</summary>
    public bool Mine(long key) => Touched.TryGetValue(key, out var t) && t.Plant is not null;

    /// <summary>La celda a la hora [now].</summary>
    public PlotState At(long key, double now)
    {
        var def = CropOf(key);
        double first;
        if (Touched.TryGetValue(key, out var t))
        {
            // Lo que sembraste no lo tocan; lo riegan igual.
            if (t.Plant is not null) return Growing(Plants.Of(t.Plant), t.At);
            first = t.At + Resow(key);
            if (now < first) return new PlotState();
        }
        else first = -D.Mod(PlantsLib.MixRoll(_roll, key, 3), 2400);
        // Siembran, riegan hasta que madura, la dejan un rato y la cosechan ellos.
        double grown = def.GrowSec + Hold(key), into = (now - first) % (grown + Resow(key));
        return into < grown ? Growing(def, now - into) : new PlotState();
    }

    static PlotState Growing(PlantDef p, double from) =>
        new(plant: p.Id, plantedAt: from, wet: DartList<(double, double)>.Of([(from, from + p.GrowSec)]));
}
