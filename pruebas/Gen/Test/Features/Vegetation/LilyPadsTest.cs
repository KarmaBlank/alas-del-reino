// Traducido de test/features/vegetation/lily_pads_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Vegetation;

public static partial class LilyPadsTestLib
{

    /// <summary>Nenúfares (`water.md` §13).</summary>
    public static void MainOf()
    {
        Comprobar.Group("reparto", () =>
        {
            var sampler = new TerrainSampler(new PlanetConfig(seed: 42L));
            var @field = new LilyPadField(new SmallNodeField(sampler));
            var keys = D.Build(new DartList<long>(), l1_ =>
            {
                for (long face = 0; face < 6; face++)
                {
                    for (long i = 0; i < 12; i++)
                    {
                        l1_.Add(((D.Shl(face, 24)) | (D.Shl((5 + i * 13), 12))) | (8 + i * 11));
                    }
                }
            });
            var built = D.Build(new DartMap<long, DartList<LilyPad>>(), l2_ =>
            {
                foreach (long k in keys)
                {
                    l2_[k] = @field.BuildNow(k);
                }
            });
            Comprobar.Test("solo en agua quieta y baja", () =>
            {
                long count = 0;
                foreach (var pads in built.Values)
                {
                    foreach (var p in pads)
                    {
                        count++;
                        var d = p.Dir;
                        double r = sampler.Config.Radius;
                        double top = sampler.Config.MaxElevation;
                        double e = sampler.Elevation(d.X, d.Y, d.Z);
                        double depth = (e <= 0L) ? (-e) * top : (sampler.LakeLevel(d.X, d.Y, d.Z) ?? (-1.0)) - e * top;
                        Comprobar.Expect(depth, Comprobar.GreaterThan(0.04), reason: "en el agua");
                        Comprobar.Expect(depth, Comprobar.LessThanOrEqualTo(LilyRules.MaxDepth + 1e-9));
                        if (e <= 0L)
                        {
                            Comprobar.Expect(p.Level, r);
                        }
                        Comprobar.Expect(p.Radius, Comprobar.InInclusiveRange(LilyRules.MinRadius, LilyRules.MaxRadius));
                    }
                }
                Comprobar.Expect(count, Comprobar.GreaterThan(0L), reason: "debe haber alguno");
            });
            Comprobar.Test("los mismos en cualquier PC", () =>
            {
                var other = new LilyPadField(new SmallNodeField(new TerrainSampler(new PlanetConfig(seed: 42L))));
                foreach (long k in keys.Take(20L))
                {
                    Comprobar.Expect(D.Build(new DartList<(long, bool, double)>(), l3_ =>
                    {
                        foreach (var p in other.BuildNow(k))
                        {
                            l3_.Add((p.Id, p.Flower, p.Yaw));
                        }
                    }), D.Build(new DartList<(long, bool, double)>(), l4_ =>
                    {
                        foreach (var p in built[k])
                        {
                            l4_.Add((p.Id, p.Flower, p.Yaw));
                        }
                    }));
                }
            });
            Comprobar.Test("alguno con flor, la mayoría sin", () =>
            {
                var all = built.Values.Expand((System.Func<DartList<LilyPad>, IEnumerable<LilyPad>>)((DartList<LilyPad> l) => l)).ToList();
                long flowers = all.Where((LilyPad p) => p.Flower).Length;
                Comprobar.Expect(flowers, Comprobar.GreaterThan(0L));
                Comprobar.Expect((double)flowers / all.Length, Comprobar.LessThan(0.4));
            });
        });
        Comprobar.Group("empuje", () =>
        {
            Comprobar.Test("se aparta de quien pasa y vuelve a su sitio", () =>
            {
                var push = new LilyPush();
                var away = Vector3.Create(0.1, 0.0, 0.0);
                for (long i = 0; i < 30; i++)
                {
                    push.Advance((double)1L / 60L, away);
                }
                Comprobar.Expect(push.Offset.X, Comprobar.GreaterThan(0.05), reason: "se corre afuera");
                Comprobar.Expect(push.Offset.Length, Comprobar.LessThanOrEqualTo(LilyPush.MaxOffset));
                for (long i = 0; i < 60L * 12L; i++)
                {
                    push.Advance((double)1L / 60L, null);
                }
                Comprobar.Expect(push.Offset.Length, Comprobar.LessThan(0.02), reason: "vuelve");
            });
            Comprobar.Test("lejos no se mueve", () =>
            {
                var push = new LilyPush();
                push.Advance(1.0, Vector3.Create(3.0, 0.0, 0.0));
                Comprobar.Expect(push.Resting, Comprobar.IsTrue);
            });
            Comprobar.Test("igual a 30 y a 60 cuadros", () =>
            {
                var a = new LilyPush();
                var b = new LilyPush();
                for (long i = 0; i < 60; i++)
                {
                    a.Advance((double)1L / 60L, Vector3.Create(0.2, 0.0, 0.1));
                }
                for (long i = 0; i < 30; i++)
                {
                    b.Advance((double)1L / 30L, Vector3.Create(0.2, 0.0, 0.1));
                }
                Comprobar.Expect(a.Offset.DistanceTo(b.Offset), Comprobar.LessThan(1e-9));
            });
        });
        Comprobar.Test("mallas chicas y planas", () =>
        {
            var pad = LilyPadMesh.Pad();
            var flower = LilyPadMesh.Flower();
            Comprobar.Expect(pad.MaxY, Comprobar.LessThan(0.1));
            Comprobar.Expect(pad.TriangleCount, Comprobar.LessThanOrEqualTo(80L));
            Comprobar.Expect(flower.TriangleCount, Comprobar.LessThanOrEqualTo(60L));
        });
    }
}
