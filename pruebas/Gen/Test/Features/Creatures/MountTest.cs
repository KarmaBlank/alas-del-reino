// Traducido de test/features/creatures/mount_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Creatures;

public static partial class MountTestLib
{

    public static void MainOf()
    {
        CreatureGenome withStars(long number, long stars)
        {
            for (long seed = 0; seed < 5000; seed++)
            {
                var g = CreatureGenome.Create(CreatureFamilyLib.SpeciesByNumber(number), seed);
                if (g.StatPotentials[0] == stars)
                {
                    return g;
                }
            }
            throw new DartStateError($"sin individuo de {stars} estrellas");
        }
        Comprobar.Test("terrestre: tope al 65 % del aire; la peor 25 % más lenta (§4.6)", () =>
        {
            var best = MountTuning.ForGenome(withStars(15L, 5L));
            var worst = MountTuning.ForGenome(withStars(15L, 1L));
            Comprobar.Expect(best.RunSpeed, Comprobar.CloseTo(MountTuning.AirTop * 0.65, 1e-9));
            Comprobar.Expect(worst.RunSpeed / best.RunSpeed, Comprobar.CloseTo(0.75, 1e-9));
            // En el agua, lenta.
            Comprobar.Expect(best.SwimFactor, Comprobar.LessThan(0.5));
        });
        Comprobar.Test("acuática: tope al 35 % en el agua, solo agua (§7.3.6)", () =>
        {
            var t = MountTuning.ForGenome(withStars(25L, 5L));
            Comprobar.Expect(t.RunSpeed * t.SwimFactor, Comprobar.CloseTo(MountTuning.AirTop * 0.35, 1e-9));
            Comprobar.Expect(t.WaterMaxSpeed, Comprobar.CloseTo(MountTuning.AirTop * 0.35, 1e-9));
            Comprobar.Expect(t.WaterOnly, Comprobar.IsTrue);
            Comprobar.Expect(t.JumpLift, 0L);
        });
        Comprobar.Test("las que no se montan (o vuelan) no cambian al viajero", () =>
        {
            Comprobar.Expect(MountTuning.ForGenome(CreatureGenome.Create(CreatureFamilyLib.SpeciesByNumber(13L), 1L)), Comprobar.IsNull);
            Comprobar.Expect(MountTuning.ForGenome(CreatureGenome.Create(CreatureFamilyLib.SpeciesByNumber(2L), 1L)), Comprobar.IsNull);
        });
        Comprobar.Test("el lomo queda arriba del suelo", () =>
        {
            foreach (long n in DartList<long>.Of(new long[] { 15L, 17L, 25L, 26L, 27L }))
            {
                var g = CreatureGenome.Create(CreatureFamilyLib.SpeciesByNumber(n), 3L);
                Comprobar.Expect(MountTuning.SaddleHeight(g), Comprobar.GreaterThan(0.05));
                Comprobar.Expect(MountTuning.ForGenome(g).GroundOffset, Comprobar.GreaterThan(0.15));
            }
        });
        Comprobar.Test("la cadera del viajero va sobre el lomo del cuerpo de pie (§7.3)", () =>
        {
            foreach (long n in DartList<long>.Of(new long[] { 15L, 17L, 26L }))
            {
                var g = CreatureGenome.Create(CreatureFamilyLib.SpeciesByNumber(n), 3L);
                var body = new CreatureBody(g, position: new Vector3(default(Vector3.CtorZero)));
                for (long i = 0; i < 180; i++)
                {
                    body.Step((double)1L / 60L);
                }
                var r = g.SpineRadii();
                double back = body.Center.Y + r[D.DivInt(r.Length, 2)];
                double seat = MountTuning.SaddleHeight(g);
                // Encima del lomo, sin flotar: a lo más un 15 % del alto.
                Comprobar.Expect(seat, Comprobar.GreaterThan(back - 0.05 * seat), reason: $"#{n}");
                Comprobar.Expect(seat, Comprobar.LessThan(back + 0.15 * seat), reason: $"#{n}");
            }
        });
    }
}
