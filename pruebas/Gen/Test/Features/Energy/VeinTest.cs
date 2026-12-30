// Traducido de test/features/energy/vein_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Energy;

public static partial class VeinTestLib
{

    public static VeinField _field(TerrainSampler s)
    {
        return new VeinField(seed: s.Config.Seed, seaRadius: s.Config.Radius, ground: TempleSiteLib.DungeonGround(s), start: PracticeSite.StartOf(s));
    }

    public static void MainOf()
    {
        foreach (long seed in DartList<long>.Unmodifiable(new long[] { 42L, 7L }))
        {
            Comprobar.Test($"semilla {seed}: hay vetas cerca del inicio y las mismas siempre", () =>
            {
                var s = new TerrainSampler(new PlanetConfig(seed: seed));
                var f = VeinTestLib._field(s);
                var start = PracticeSite.StartOf(s);
                DartList<LivingVein> all = new DartList<LivingVein>();
                foreach (var it1_ in f.CellsNear(start, 2400.0))
                {
                    long x = it1_.Item1;
                    long y = it1_.Item2;
                    long z = it1_.Item3;
                    var v = f.At(x, y, z);
                    if (v is not null)
                    {
                        all.Add(v);
                    }
                }
                var d = D.Build(new DartList<double>(), l2_ =>
                {
                    foreach (var v in all)
                    {
                        l2_.Add(v.Position.DistanceTo(start));
                    }
                });
                d.Sort();
                var kinds = new DartMap<VeinKind, long>();
                foreach (var v in all)
                {
                    kinds[v.Kind] = (kinds.Get(v.Kind) ?? 0) + 1;
                    if (v.Position.DistanceTo(start) < VeinField.NearStart)
                    {
                        Comprobar.Expect(v.Kind, Comprobar.AnyOf(VeinKind.Cobre, VeinKind.Piedra));
                    }
                    Comprobar.Expect(v.Position.Length, Comprobar.GreaterThan(s.Config.Radius));
                }
                D.Print(($"semilla {seed}: {all.Length} vetas, la más cercana a " + $"{D.Round(D.R(d.First))} u, {D.S(kinds)}"));
                Comprobar.Expect(D.R(d.First), Comprobar.LessThan(1200L));
                Comprobar.Expect(all.Length, Comprobar.GreaterThan(6L));
                var g = VeinTestLib._field(s);
                foreach (var v in all.Take(5L))
                {
                    var p = v.Position / VeinField.Cell;
                    var u = (v.Position.Normalized() * s.Config.Radius) / VeinField.Cell;
                    Comprobar.Expect(p.Length, Comprobar.GreaterThan(0L));
                    var w = g.At(D.Floor(u.X), D.Floor(u.Y), D.Floor(u.Z));
                    Comprobar.Expect(w.Id, v.Id);
                    Comprobar.Expect(w.Kind, v.Kind);
                    Comprobar.Expect(w.Position.DistanceTo(v.Position), 0L);
                    Comprobar.Expect((g.Touching(v.Position + Vector3.Create(v.Radius + 1L, 0.0, 0.0), 1.6) is { } t3_ ? ((long?)t3_.Id) : default(long?)), v.Id);
                }
            });
        }
        Comprobar.Test("las proporciones de mena son las del spec", () =>
        {
            var r = new DartRandom(3L);
            var n = new DartMap<VeinKind, long>();
            for (long i = 0; i < 20000; i++)
            {
                var k = VeinKind.Of(r.NextDouble());
                n[k] = (n.Get(k) ?? 0) + 1;
            }
            foreach (var k in VeinKind.Values)
            {
                Comprobar.Expect((double)n.Get(k).Value / 20000, Comprobar.CloseTo(k.Share, 0.02));
            }
        });
        Comprobar.Test("la malla del peñasco es chica, sin huecos raros y con mena", () =>
        {
            for (long s = 0; s < VeinMesh.Shapes; s++)
            {
                var rock = VeinMesh.Rock(s);
                Comprobar.Expect(rock.TriangleCount, Comprobar.InInclusiveRange(200L, 700L));
                Comprobar.Expect(rock.MaxY, Comprobar.InInclusiveRange(0.7, 1.15));
                foreach (var k in VeinKind.Values)
                {
                    Comprobar.Expect(VeinMesh.Ore(s, k).TriangleCount, Comprobar.InInclusiveRange(200L, 1000L));
                }
            }
        });
    }
}
