// Traducido de test/features/creatures/aquatic_taming_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Creatures;

public static partial class AquaticTamingTestLib
{

    /// <summary>Doma en el agua y patos a escala (`criaturas.md` §6.1.1).</summary>
    public static void MainOf()
    {
        var guardian = CreatureFamilyLib.CodexSpecies.FirstWhere((SpeciesDef s) => s.Number == 27);
        Comprobar.Group("Nadar es acercarse con calma (§6.1.1)", () =>
        {
            Comprobar.Test("quieto, despacio, rápido: nunca brusco", () =>
            {
                Comprobar.Expect(TrustRules.SwimMotion(0.0), PlayerMotion.Still);
                // Nado normal en la superficie (2,2 × 0,55 ≈ 1,2 u/s): con calma.
                Comprobar.Expect(TrustRules.SwimMotion(1.2), PlayerMotion.Crouched);
                // Nado rápido (4,2 × 0,55 ≈ 2,3 u/s): caminar, no asusta.
                Comprobar.Expect(TrustRules.SwimMotion(2.3), PlayerMotion.Walking);
                // Buceando a su paso normal (1,4 u/s): con calma; rápido (2,2), no.
                Comprobar.Expect(TrustRules.SwimMotion(1.4, diving: true), PlayerMotion.Crouched);
                Comprobar.Expect(TrustRules.SwimMotion(2.2, diving: true), PlayerMotion.Walking);
            });
            Comprobar.Test("nadando despacio a 5 u, la territorial llega a 3 corazones", () =>
            {
                var s = new TrustState();
                var motion = TrustRules.SwimMotion(1.2);
                double secs = 0.0;
                while ((!s.Ready) && secs < 120L)
                {
                    TrustRules.Tick(s, guardian.Temperament, new TrustContext(distance: 5.0, crouched: motion == PlayerMotion.Crouched, abrupt: motion == PlayerMotion.Running), 0.1);
                    secs += 0.1;
                }
                Comprobar.Expect(s.Ready, Comprobar.IsTrue);
                Comprobar.Expect(secs, Comprobar.LessThan(60L));
            });
            Comprobar.Test("con peces, tres bastan (la favorita del guardián)", () =>
            {
                Comprobar.Expect(guardian.Favorite, Food.Fish);
                var s = new TrustState();
                for (long i = 0; i < 3; i++)
                {
                    TrustRules.Feed(s, Food.Fish, guardian.Favorite);
                    TrustRules.Tick(s, guardian.Temperament, new TrustContext(distance: 5.0), 10.5);
                }
                Comprobar.Expect(s.Ready, Comprobar.IsTrue);
            });
        });
        Comprobar.Group("Alcance al cuerpo, en 3D (§6.1.1)", () =>
        {
            Comprobar.Test("el guardián a media agua queda a tiro de H desde la superficie", () =>
            {
                var g = CreatureGenome.Create(guardian, 4242L);
                // Agua de 5 u: la acuática salvaje nada a media agua.
                var b = new CreatureBody(g, position: Vector3.Create(0.0, 2.5, 0.0), heading: Vector3.Create(1.0, 0.0, 0.0), ground: new LocalGround(waterHeight: 5.0));
                for (long i = 0; i < 60L * 3L; i++)
                {
                    b.Step((double)1L / 60L);
                }
                var c = b.Center;
                // El viajero flota justo encima de su lomo.
                var me = Vector3.Create(c.X, 5.12, c.Z);
                double gap = TrustRules.BodyGap(b.Spine.Pos, b.Spine.Radii, me);
                Comprobar.Expect(gap, Comprobar.LessThan(TrustRules.BondReach));
                Comprobar.Expect(gap, Comprobar.LessThan(c.DistanceTo(me)));
            });
            Comprobar.Test("la distancia es al borde del eslabón más cercano", () =>
            {
                double[] pos = DartTyped.Float64ListFromList(DartList<double>.Of(new double[] { 0.0, 0.0, 0.0, 4.0, 0.0, 0.0 }));
                double[] radii = DartTyped.Float64ListFromList(DartList<double>.Of(new double[] { 1.0, 0.5 }));
                Comprobar.Expect(TrustRules.BodyGap(pos, radii, Vector3.Create(4.0, 2.0, 0.0)), Comprobar.CloseTo(1.5, 1e-9));
                Comprobar.Expect(TrustRules.BodyGap(pos, radii, Vector3.Create(0.0, 0.0, 3.0)), Comprobar.CloseTo(2L, 1e-9));
            });
        });
        Comprobar.Test("el pato mide la mitad del viajero (~0,49 u)", () =>
        {
            // Lo que se ve de pico a cola, con las piezas de su pose.
            var parts = DartList<PartPose>.Generate(AmbientRig.DuckParts, (long _1) => new PartPose());
            AmbientRig.DuckPose(Duck.Size, 0.5, 0.0, 0.0, 0.0, 0.0, parts);
            double lo = DartDouble.Infinity;
            double hi = -DartDouble.Infinity;
            foreach (var p in parts)
            {
                if (p.Sz <= 0L)
                {
                    continue;
                }
                lo = System.Math.Min(lo, p.Z - p.Sz);
                hi = System.Math.Max(hi, p.Z + p.Sz);
            }
            // Más grande que uno real (0,34): la escala de toda la fauna
            // desde la 0.20 (`fauna_por_planeta.md` §8.7).
            Comprobar.Expect((hi - lo) / 0.49, Comprobar.InInclusiveRange(0.5, 0.6));
            var d = new Duck(id: 1L, home: Vector3.Create(0.0, 100.0, 0.0), seed: 1L);
            Comprobar.Expect(d.Length, Duck.Size);
        });
    }
}
