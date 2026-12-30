// Traducido de test/features/mount/bird_genome_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Mount;

public static partial class BirdGenomeTestLib
{

    public static void MainOf()
    {
        Comprobar.Test("la misma semilla da la misma ave", () =>
        {
            var a = BirdGenome.FromSeed(42L);
            var b = BirdGenome.FromSeed(42L);
            Comprobar.Expect(a.Size, b.Size);
            Comprobar.Expect(a.Palette.Name, b.Palette.Name);
            Comprobar.Expect(a.Tail, b.Tail);
            Comprobar.Expect(a.Lineage, b.Lineage);
            Comprobar.Expect(a.RibbonCount, b.RibbonCount);
            Comprobar.Expect(a.WingLength, b.WingLength);
        });
        Comprobar.Test("toda ave alcanza para montarla y hay variedad", () =>
        {
            var palettes = new DartSet<string>();
            var lineages = new DartSet<BirdLineage>();
            DartList<double> sizes = new DartList<double>();
            for (long seed = 0; seed < 300; seed++)
            {
                var g = BirdGenome.FromSeed(seed);
                // Cuerpo de al menos 2,5 veces el viajero (~0,28 u): cabe agachado.
                Comprobar.Expect(BirdGenome.BodyLength * g.Size, Comprobar.GreaterThanOrEqualTo(0.68));
                Comprobar.Expect(g.Wingspan, Comprobar.GreaterThan(2.0));
                Comprobar.Expect(g.SaddleHeight, Comprobar.GreaterThan(0.22));
                palettes.Add(g.Palette.Name);
                lineages.Add(g.Lineage);
                // Cada linaje con su forma (§14.1).
                switch (g.Lineage)
                {
                    case var c1_ when c1_ == BirdLineage.Phoenix:
                        Comprobar.Expect(g.Tail, TailStyle.Ribbons);
                        Comprobar.Expect(g.RibbonCount, Comprobar.InInclusiveRange(3L, 4L));
                        break;
                    case var c2_ when c2_ == BirdLineage.Garuda:
                        Comprobar.Expect(g.Crest, CrestStyle.Crown);
                        break;
                    case var c3_ when c3_ == BirdLineage.Hamsa:
                        Comprobar.Expect(g.Tail, TailStyle.Curls);
                        break;
                    case var c4_ when c4_ == BirdLineage.Adarna:
                        Comprobar.Expect(g.Tail, TailStyle.Flames);
                        break;
                    default: throw new DartStateError("switch");
                }
                sizes.Add(g.Size);
            }
            Comprobar.Expect(palettes.Length, BirdGenomeLib.BirdPalettes.Length);
            Comprobar.Expect(lineages.Length, BirdLineage.Values.Length);
            sizes.Sort();
            Comprobar.Expect(D.R(sizes.Last) - D.R(sizes.First), Comprobar.GreaterThan(0.35));
        });
        Comprobar.Test("la malla del ave se arma igual y con un presupuesto de triángulos", () =>
        {
            foreach (var lineage in BirdLineage.Values)
            {
                long seed = BirdGenomeLib.FirstSeedOf(lineage);
                var g = BirdGenome.FromSeed(seed);
                var a = new BirdMesh(g);
                var b = new BirdMesh(g);
                long triangles = 0;
                foreach (var p in a.AllParts)
                {
                    triangles += p.Main.TriangleCount + p.Glow.TriangleCount;
                }
                // Presupuesto de §14.4.
                Comprobar.Expect(triangles, Comprobar.InInclusiveRange(1500L, 9000L), reason: lineage.EnumName);
                Comprobar.Expect(a.Ribbons.Length, g.RibbonCount);
                foreach (var chain in a.Ribbons)
                {
                    Comprobar.Expect(chain.Length, BirdMesh.RibbonSegments);
                    // Cada tramo tiene malla (nada invisible).
                    foreach (var part in chain)
                    {
                        Comprobar.Expect(part.Main.TriangleCount + part.Glow.TriangleCount, Comprobar.GreaterThan(0L));
                    }
                }
                Comprobar.Expect(a.Arms[1].Main.Positions, b.Arms[1].Main.Positions);
                // Ala derecha hacia +x, izquierda hacia −x.
                Comprobar.Expect(a.Arms[1].Main.Bounds.Max.X, Comprobar.GreaterThan(0.5));
                Comprobar.Expect(a.Arms[0].Main.Bounds.Min.X, Comprobar.LessThan(-0.5));
            }
        });
    }
}
