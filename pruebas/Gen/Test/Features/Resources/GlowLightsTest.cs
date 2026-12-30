// Traducido de test/features/resources/glow_lights_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Resources;

public static partial class GlowLightsTestLib
{

    public static (Vector3 Base, long Id, double Scale, GlowSpecies Species, Vector3 Up) Plant(long id, double x, double z, GlowSpecies s = null, double scale = 1.0)
    {
        s ??= GlowSpecies.Mushroom;
        return (Base: Vector3.Create(x, 100.0, z), Id: id, Scale: scale, Species: s, Up: Vector3.Create(0.0, 1.0, 0.0));
    }

    public static void MainOf()
    {
        Comprobar.Test("un racimo alumbra como una sola luz, sobre su centro", () =>
        {
            var c = GlowLights.Cluster(DartList<(Vector3 Base, long Id, double Scale, GlowSpecies Species, Vector3 Up)>.Of(new (Vector3 Base, long Id, double Scale, GlowSpecies Species, Vector3 Up)[]
            {
                GlowLightsTestLib.Plant(5L, 0.0, 0.0),
                GlowLightsTestLib.Plant(3L, 0.4, 0.0),
                GlowLightsTestLib.Plant(9L, 0.0, 0.4),
            }));
            Comprobar.Expect(c, Comprobar.HasLength(1L));
            var g = ((GlowCluster)(object)c.Single);
            Comprobar.Expect(g.Key, 3L);
            Comprobar.Expect(g.Count, 3L);
            Comprobar.Expect(g.Position.X, Comprobar.CloseTo(0.4 / 3L, 1e-5));
            Comprobar.Expect(g.Position.Y, Comprobar.CloseTo(100L + GlowLights.Lift, 1e-4));
            // Más fuerte que una sola, pero no tres veces.
            var one = ((GlowCluster)(object)GlowLights.Cluster(DartList<(Vector3 Base, long Id, double Scale, GlowSpecies Species, Vector3 Up)>.Of(new (Vector3 Base, long Id, double Scale, GlowSpecies Species, Vector3 Up)[]
            {
                GlowLightsTestLib.Plant(1L, 0.0, 0.0),
            })).Single);
            Comprobar.Expect(g.Intensity, Comprobar.GreaterThan(one.Intensity));
            Comprobar.Expect(g.Intensity, Comprobar.LessThan(3L * one.Intensity));
            Comprobar.Expect(g.Range, Comprobar.GreaterThan(one.Range));
        });
        Comprobar.Test("las lejanas van aparte y la cueva no se junta con la superficie", () =>
        {
            var c = GlowLights.Cluster(DartList<(Vector3 Base, long Id, double Scale, GlowSpecies Species, Vector3 Up)>.Of(new (Vector3 Base, long Id, double Scale, GlowSpecies Species, Vector3 Up)[]
            {
                GlowLightsTestLib.Plant(1L, 0.0, 0.0),
                GlowLightsTestLib.Plant(2L, 10.0, 0.0),
                GlowLightsTestLib.Plant(3L, 0.5, 0.0, s: GlowSpecies.CaveMushroom),
            }));
            Comprobar.Expect(c, Comprobar.HasLength(3L));
            Comprobar.Expect(c.Where((GlowCluster g) => g.AlwaysOn), Comprobar.HasLength(1L));
        });
        Comprobar.Test("igual sin importar el orden en que llegan", () =>
        {
            var ps = D.Build(new DartList<(Vector3 Base, long Id, double Scale, GlowSpecies Species, Vector3 Up)>(), l1_ =>
            {
                for (long i = 0; i < 20; i++)
                {
                    l1_.Add(GlowLightsTestLib.Plant(D.Mod((i * 7), 20), i * 0.9, 0.0));
                }
            });
            var a = GlowLights.Cluster(ps);
            var b = GlowLights.Cluster(ps.Reversed);
            Comprobar.Expect(D.Build(new DartList<(long, long)>(), l2_ =>
            {
                foreach (var g in a)
                {
                    l2_.Add((g.Key, g.Count));
                }
            }), D.Build(new DartList<(long, long)>(), l3_ =>
            {
                foreach (var g in b)
                {
                    l3_.Add((g.Key, g.Count));
                }
            }));
        });
        Comprobar.Test("el color mezcla las especies del grupo", () =>
        {
            var g = ((GlowCluster)(object)GlowLights.Cluster(DartList<(Vector3 Base, long Id, double Scale, GlowSpecies Species, Vector3 Up)>.Of(new (Vector3 Base, long Id, double Scale, GlowSpecies Species, Vector3 Up)[]
            {
                GlowLightsTestLib.Plant(1L, 0.0, 0.0, s: GlowSpecies.CaveMushroom),
                GlowLightsTestLib.Plant(2L, 0.3, 0.0, s: GlowSpecies.CaveFlower),
            })).Single);
            var a = GlowSpecies.CaveMushroom.Glow;
            var b = GlowSpecies.CaveFlower.Glow;
            Comprobar.Expect(g.Color.X, Comprobar.InInclusiveRange(a.X, b.X));
            Comprobar.Expect(g.Color.Z, Comprobar.CloseTo(1L, 1e-5));
        });
        Comprobar.Test("menos luciérnagas por enjambre (3 a 6) y en un área amplia", () =>
        {
            Comprobar.Expect(FireflySwarm.CountFor(0.0), 3L);
            Comprobar.Expect(FireflySwarm.CountFor(0.999), 6L);
            Comprobar.Expect(FireflySwarm.Radius, Comprobar.GreaterThanOrEqualTo(3L));
            var s = new FireflySwarm(Vector3.Create(0.0, 100.0, 0.0), Vector3.Create(0.0, 1.0, 0.0), 7L, count: 5L);
            var at = new Vector3(default(Vector3.CtorZero));
            double sum = s.GlowCenter(at);
            Comprobar.Expect(sum, Comprobar.GreaterThan(0L));
            Comprobar.Expect(at.DistanceTo(s.Anchor), Comprobar.LessThan(FireflySwarm.Radius + 1L));
        });
    }
}
