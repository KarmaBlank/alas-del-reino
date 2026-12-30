// Traducido de test/features/scenery/rock_grass_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Scenery;

public static partial class RockGrassTestLib
{

    /// <summary>Pasto encima de algunas piedras (`scenery_v2.md` §20.7).</summary>
    public static void MainOf()
    {
        DartList<double> rock(Biome b, long seed, Vector3 grass = null)
        {
            DartList<double> @out = new DartList<double>();
            RockInstancesLib.AddRock(@out, ground: Vector3.Create(0.0, 100.0, 0.0), up: Vector3.Create(0.0, 1.0, 0.0), yaw: 0.3, width: 1.0, biome: b, seed: seed, worldSeed: 7L, grass: grass);
            return @out;
        }
        var ground = Vector3.Create(0.2, 0.35, 0.1);
        Comprobar.Test("cerca del 30 % en biomas con pasto, ninguna en los demás", () =>
        {
            foreach (var b in Biome.Values)
            {
                long n = 0;
                for (long s = 0; s < 1000; s++)
                {
                    if (RockInstancesLib.HasGrassOnTop(b, s))
                    {
                        n++;
                    }
                }
                if (RockInstancesLib.GrassyBiomes.Contains(b))
                {
                    Comprobar.Expect(n, Comprobar.InInclusiveRange(250L, 350L), reason: $"{D.S(b)}");
                }
                else
                {
                    Comprobar.Expect(n, 0L, reason: $"{D.S(b)}");
                }
            }
        });
        Comprobar.Test("la que lleva pasto: color del suelo, poquito; las demás no cambian", () =>
        {
            long seen = 0;
            for (long s = 0; s < 200; s++)
            {
                var withGrass = rock(Biome.Meadow, s, grass: ground);
                var without = rock(Biome.Meadow, s);
                if (RockInstancesLib.HasGrassOnTop(Biome.Meadow, s))
                {
                    seen++;
                    var c = RockInstancesLib.GrassCapColor(ground);
                    Comprobar.Expect(withGrass[23], RockInstancesLib.GrassCapAmount);
                    Comprobar.Expect(withGrass.Sublist(24L, 27L), DartList<double>.Of(new double[] { c.X, c.Y, c.Z }));
                    // Lo demás del registro es igual.
                    Comprobar.Expect(withGrass.Sublist(0L, 23L), without.Sublist(0L, 23L));
                }
                else
                {
                    Comprobar.Expect(withGrass, without);
                }
            }
            Comprobar.Expect(seen, Comprobar.GreaterThan(30L));
            // En la playa nunca.
            for (long s = 0; s < 50; s++)
            {
                Comprobar.Expect(rock(Biome.Beach, s, grass: ground), rock(Biome.Beach, s));
            }
        });
    }
}
