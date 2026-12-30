// Traducido de test/features/resources/night_glow_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Resources;


/// <summary>Sin cuevas: aquí se mira el reparto, no las bocas.</summary>
public partial class None : SurfaceOpenings
{

    public None()
    {
    }

    public bool AnyNear(double x, double y, double z, double reach)
    {
        return false;
    }

    public bool OpenAt(double x, double y, double z, double ground)
    {
        return false;
    }
}
public static partial class NightGlowTestLib
{

    /// <summary>Plantas que brillan y luciérnagas (`scenery_v2.md` §21).</summary>
    public static void MainOf()
    {
        Comprobar.Group("brillo con la noche", () =>
        {
            Comprobar.Test("nada de día, pleno de noche, sube sin saltos", () =>
            {
                Comprobar.Expect(GlowPlants.Strength(0.0), 0L);
                Comprobar.Expect(GlowPlants.Strength(0.1), 0L);
                Comprobar.Expect(GlowPlants.Strength(1.0), Comprobar.CloseTo(1L, 1e-9));
                double last = 0.0;
                for (long i = 0; i <= 100; i++)
                {
                    double k = GlowPlants.Strength((double)i / 100);
                    Comprobar.Expect(k, Comprobar.GreaterThanOrEqualTo(last));
                    Comprobar.Expect(k - last, Comprobar.LessThan(0.05), reason: "fundido, no de golpe");
                    last = k;
                }
            });
            Comprobar.Test("el pulso no apaga ni enciende de más", () =>
            {
                foreach (var s in GlowSpecies.Values)
                {
                    for (double t = 0.0; t < 30L; t += 0.37)
                    {
                        double p = GlowPlants.Pulse(s, t);
                        Comprobar.Expect(p, Comprobar.InInclusiveRange(0.85, 1.0));
                    }
                }
            });
        });
        Comprobar.Test("cada especie tiene tallo y parte que brilla", () =>
        {
            foreach (var s in GlowSpecies.Values)
            {
                (MeshArrays Body, MeshArrays Glow) m = GlowMeshes.Of(s);
                Comprobar.Expect(m.Body.TriangleCount, Comprobar.GreaterThan(0L), reason: s.EnumName);
                Comprobar.Expect(m.Glow.TriangleCount, Comprobar.GreaterThan(0L), reason: s.EnumName);
                Comprobar.Expect(m.Body.MaxY, Comprobar.LessThan(0.4), reason: $"{s.EnumName}: planta chica");
            }
        });
        Comprobar.Group("reparto por semilla", () =>
        {
            var sampler = new TerrainSampler(new PlanetConfig(seed: 42L));
            var @field = new SmallNodeField(sampler);
            var keys = D.Build(new DartList<long>(), l1_ =>
            {
                for (long face = 0; face < 6; face++)
                {
                    for (long i = 0; i < 6; i++)
                    {
                        l1_.Add(((D.Shl(face, 24)) | (D.Shl((10 + i * 9), 12))) | (12 + i * 7));
                    }
                }
            });
            Comprobar.Test("solo en bosque, pantano u orilla, y la especie del lugar", () =>
            {
                long count = 0;
                foreach (long key in keys)
                {
                    foreach (var n in @field.BuildNow(key, openings: new None()))
                    {
                        if (n.Kind != NodeKind.GlowPlant)
                        {
                            continue;
                        }
                        count++;
                        var d = n.Base.Normalized();
                        var t = sampler.Sample(d.X, d.Y, d.Z);
                        bool shore = t.Elevation <= 0.004;
                        if (shore)
                        {
                            Comprobar.Expect(GlowSpecies.Of(n.Species), GlowSpecies.Flower);
                        }
                        else
                        {
                            Comprobar.Expect(GlowPlants.Odds.Keys, Comprobar.Contains(t.Biome));
                            if (t.Biome == Biome.ColdForest)
                            {
                                Comprobar.Expect(GlowSpecies.Of(n.Species), GlowSpecies.Fern);
                            }
                        }
                    }
                }
                Comprobar.Expect(count, Comprobar.GreaterThan(0L), reason: "debe haber alguna");
            });
            Comprobar.Test("las mismas en cualquier PC (misma semilla, mismo id)", () =>
            {
                var other = new SmallNodeField(new TerrainSampler(new PlanetConfig(seed: 42L)));
                foreach (long key in keys.Take(12L))
                {
                    var a = @field.BuildNow(key, openings: new None());
                    var b = other.BuildNow(key, openings: new None());
                    Comprobar.Expect(D.Build(new DartList<(long, NodeKind, long)>(), l2_ =>
                    {
                        foreach (var n in a)
                        {
                            l2_.Add((n.Id, n.Kind, n.Species));
                        }
                    }), D.Build(new DartList<(long, NodeKind, long)>(), l3_ =>
                    {
                        foreach (var n in b)
                        {
                            l3_.Add((n.Id, n.Kind, n.Species));
                        }
                    }));
                }
            });
        });
        Comprobar.Group("luciérnagas", () =>
        {
            FireflySwarm swarm(long seed = 3)
            {
                return new FireflySwarm(Vector3.Create(0.0, 100.0, 0.0), Vector3.Create(0.0, 1.0, 0.0), seed);
            }
            Comprobar.Test("vagan cerca de su lugar, a poca altura", () =>
            {
                var s = swarm();
                var far = Vector3.Create(50.0, 100.0, 50.0);
                for (long i = 0; i < 60L * 30L; i++)
                {
                    s.Advance((double)1L / 60L, far);
                    foreach (var f in s.Flies)
                    {
                        var d = f.Position - s.Anchor;
                        double h = d.Y;
                        Comprobar.Expect(h, Comprobar.InInclusiveRange(0.0, FireflySwarm.High + 0.3));
                        Comprobar.Expect(Vector2.Create(d.X, d.Z).Length, Comprobar.LessThan(FireflySwarm.Radius + 0.6));
                    }
                }
            });
            Comprobar.Test("se prenden y se apagan", () =>
            {
                var s = swarm();
                var f = ((Firefly)(object)s.Flies.First);
                double lo = 1.0;
                double hi = 0.0;
                for (long i = 0; i < 60L * 8L; i++)
                {
                    s.Advance((double)1L / 60L, Vector3.Create(50.0, 100.0, 50.0));
                    double b = s.Brightness(f);
                    if (b < lo)
                    {
                        lo = b;
                    }
                    if (b > hi)
                    {
                        hi = b;
                    }
                }
                Comprobar.Expect(lo, Comprobar.LessThan(0.15));
                Comprobar.Expect(hi, Comprobar.GreaterThan(0.9));
            });
            Comprobar.Test("se apartan del viajero", () =>
            {
                var s = swarm();
                var me = ((Firefly)(object)s.Flies.First).Position.Clone();
                for (long i = 0; i < 60; i++)
                {
                    s.Advance((double)1L / 60L, me);
                }
                foreach (var f in s.Flies)
                {
                    Comprobar.Expect(f.Position.DistanceTo(me), Comprobar.GreaterThan(FireflySwarm.Shy * 0.6));
                }
            });
            Comprobar.Test("igual con la misma semilla, a cualquier ritmo de cuadros", () =>
            {
                var a = swarm();
                var b = swarm();
                var me = Vector3.Create(50.0, 100.0, 50.0);
                for (long i = 0; i < 120; i++)
                {
                    a.Advance((double)1L / 60L, me);
                }
                for (long i = 0; i < 60; i++)
                {
                    b.Advance((double)1L / 30L, me);
                }
                for (long k = 0; k < a.Flies.Length; k++)
                {
                    Comprobar.Expect(a.Flies[k].Position.DistanceTo(b.Flies[k].Position), Comprobar.LessThan(1e-9));
                }
            });
        });
        Comprobar.Group("hongos de cueva (§21.4)", () =>
        {
            // Un túnel de 60 esferas a 6 u bajo el suelo, y una boca.
            var up = Vector3.Create(0.3, 0.9, 0.2);
            up.Normalize();
            var side = up.Cross(Vector3.Create(1.0, 0.0, 0.0));
            side.Normalize();
            var tunnel = D.Build(new DartList<DigOp>(), l4_ =>
            {
                for (long k = 0; k < 60; k++)
                {
                    l4_.Add(DigOp.Carve((up * 12494.0) + (side * (k * 1.1)), radius: 1.5));
                }
            });
            var mouth = DartSet<DigOp>.Of(new DigOp[] { ((DigOp)(object)tunnel.First), tunnel[1] });
            Comprobar.Test("en el piso de verdad, nunca en la boca ni flotando", () =>
            {
                var plants = CaveGlow.Plants(tunnel, open: mouth);
                Comprobar.Expect(plants, Comprobar.IsNotEmpty);
                // Racimos de hongos y, desde `picar.md` §15.3, flores de cueva.
                var mushrooms = plants.Where((ResourceNode n) => GlowSpecies.Of(n.Species) == GlowSpecies.CaveMushroom);
                Comprobar.Expect(mushrooms, Comprobar.IsNotEmpty);
                Comprobar.Expect(mushrooms.Length, Comprobar.LessThan(tunnel.Length * 0.5));
                foreach (var n in plants)
                {
                    Comprobar.Expect(GlowSpecies.Of(n.Species), Comprobar.AnyOf(GlowSpecies.CaveMushroom, GlowSpecies.CaveFlower));
                    Comprobar.Expect(n.Kind, NodeKind.GlowPlant);
                    // Sobre el borde de alguna esfera, no adentro de otra.
                    long inside = 0;
                    long onEdge = 0;
                    foreach (var o in tunnel)
                    {
                        double d = n.Base.DistanceTo(o.Center);
                        if (d < o.Radius - 0.1)
                        {
                            inside++;
                        }
                        if (System.Math.Abs((d - o.Radius)) < 0.1)
                        {
                            onEdge++;
                        }
                    }
                    Comprobar.Expect(inside, 0L);
                    Comprobar.Expect(onEdge, Comprobar.GreaterThan(0L));
                    foreach (var o in mouth)
                    {
                        Comprobar.Expect(n.Base.DistanceTo(o.Center), Comprobar.GreaterThan(o.Radius - 0.1));
                    }
                }
                var ids = D.Build(new DartSet<long>(), l5_ =>
                {
                    foreach (var n in plants)
                    {
                        l5_.Add(n.Id);
                    }
                });
                Comprobar.Expect(ids.Length, plants.Length, reason: "ids únicos");
            });
            Comprobar.Test("los mismos aunque cambie el orden", () =>
            {
                var a = CaveGlow.Plants(tunnel, open: mouth);
                var b = CaveGlow.Plants(tunnel.Reversed.ToList(), open: mouth);
                Comprobar.Expect(D.Build(new DartSet<long>(), l6_ =>
                {
                    foreach (var n in a)
                    {
                        l6_.Add(n.Id);
                    }
                }), D.Build(new DartSet<long>(), l7_ =>
                {
                    foreach (var n in b)
                    {
                        l7_.Add(n.Id);
                    }
                }));
            });
            Comprobar.Test("lo que se picó se lleva su piso", () =>
            {
                var before = CaveGlow.Plants(tunnel, open: mouth);
                var n = ((ResourceNode)(object)before.First);
                var after = CaveGlow.Plants(tunnel, open: mouth, carved: DartList<DigOp>.Of(new DigOp[] { DigOp.Carve(n.Base, radius: 0.6) }));
                Comprobar.Expect(after.Any((ResourceNode m) => m.Id == n.Id), Comprobar.IsFalse);
            });
            Comprobar.Test("brillan de día", () =>
            {
                var cave = DartSet<GlowSpecies>.Of(new GlowSpecies[] { GlowSpecies.CaveMushroom, GlowSpecies.CaveFlower });
                foreach (var s in GlowSpecies.Values)
                {
                    Comprobar.Expect(s.AlwaysOn, cave.Contains(s), reason: s.EnumName);
                }
            });
        });
    }
}
