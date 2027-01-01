#nullable disable
namespace Worldloom.Test.Features.Farm;
using System.Linq;

/// <summary>Las huertas de los vecinos (`granja.md` §4.8).</summary>
public static class NeighborGardenTestLib
{
    public static void MainOf()
    {
        NeighborGarden G(long seed = 7) => new("v3:0", 5, 4, seed);
        Comprobar.Group("huertas de vecinos", () =>
        {
            Comprobar.Test("igual en todas las PC, y siempre con algo maduro", () =>
            {
                for (double now = 0; now < 30000; now += 1500)
                {
                    int ripe = 0;
                    foreach (long k in G().Cells())
                    {
                        Comprobar.Expect(G().At(k, now).Plant, G().At(k, now).Plant);
                        Comprobar.Expect(G().At(k, now).Growth(now), G().At(k, now).Growth(now));
                        if (G().At(k, now).Ripe(now)) ripe++;
                    }
                    Comprobar.Expect(ripe > 0, Comprobar.IsTrue);
                }
            });
            Comprobar.Test("solo cultivos comunes, uno por surco", () =>
            {
                var g = G();
                foreach (long k in g.Cells())
                {
                    Comprobar.Expect(g.CropOf(k).Rarity == PlantRarity.Common, Comprobar.IsTrue);
                    Comprobar.Expect(g.CropOf(k).Id, g.CropOf(PlotRules.Key(0, PlotRules.Unkey(k).Item2)).Id);
                }
            });
            Comprobar.Test("lo cosechado queda vacío, y los vecinos lo vuelven a sembrar hasta que madura", () =>
            {
                var g = G();
                double now = 20000;
                long k = g.Cells().First(c => g.At(c, now).Ripe(now));
                g.Touched[k] = (now, null);
                Comprobar.Expect(g.At(k, now).Plant is null, Comprobar.IsTrue);
                Comprobar.Expect(g.At(k, now + g.Resow(k) - 1).Plant is null, Comprobar.IsTrue);
                double later = now + g.Resow(k) + g.CropOf(k).GrowSec;
                Comprobar.Expect(g.At(k, later - 60).Ripe(later - 60), Comprobar.IsFalse);
                Comprobar.Expect(g.At(k, later + 1).Ripe(later + 1), Comprobar.IsTrue);
            });
            Comprobar.Test("lo que sembraste crece, es tuyo y nadie lo toca", () =>
            {
                var g = G();
                var p = Plants.All[3];
                g.Touched[0] = (100, p.Id);
                Comprobar.Expect(g.Mine(0), Comprobar.IsTrue);
                Comprobar.Expect(g.At(0, 101).Ripe(101), Comprobar.IsFalse);
                Comprobar.Expect(g.At(0, 101 + p.GrowSec).Ripe(101 + p.GrowSec), Comprobar.IsTrue);
                Comprobar.Expect(g.At(0, 1e6).Plant, p.Id);
            });
        });
    }
}
