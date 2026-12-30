// Traducido de test/features/dungeons/temple_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Dungeons;
using Pieces = global::Worldloom.Features.Building.Domain.Pieces;

public static partial class TempleTestLib
{

    /// <summary>El templo (`mazmorras.md`).</summary>
    public static void MainOf()
    {
        Comprobar.Test("todas sus piezas existen y cada sala cabe en una obra", () =>
        {
            foreach (var r in TempleRoom.Values)
            {
                var ps = TemplePlan.Room(r);
                Comprobar.Expect(ps.Length, Comprobar.LessThan(2000L), reason: $"{D.S(r)} {ps.Length}");
                foreach ((double H, string Type, double X, double Yaw, double Z) p in ps)
                {
                    Comprobar.Expect(Pieces.Of(p.Type), Comprobar.IsNotNull, reason: p.Type);
                }
            }
        });
        Comprobar.Test("el foso se cruza a saltos: ningún paso de más de 1,5 u", () =>
        {
            const double c = 0.7;
            double top((long, long) a, (long, long) b)
            {
                return System.Math.Sqrt(D.Pow((a.Item1 - b.Item1) * c, 2L) + D.Pow((a.Item2 - b.Item2) * c, 2L));
            }
            (long, long) prev = (6L, 0L);
            foreach ((long, long) p in TemplePlan.Pillars)
            {
                Comprobar.Expect(top(prev, p), Comprobar.LessThanOrEqualTo(1.6), reason: $"{D.S(prev)} → {D.S(p)}");
                prev = p;
            }
            Comprobar.Expect(TempleRoom.Foso.Depth - 1 - prev.Item2, Comprobar.LessThanOrEqualTo(2L));
        });
        Comprobar.Test("las galerías siempre tienen salida y un rincón a oscuras", () =>
        {
            long longest = 0;
            long same = 0;
            DartList<(long, long)> last = default;
            for (long seed = 0; seed < 400; seed++)
            {
                var m = new TempleMaze(seed);
                Comprobar.Expect((((long, long))(object)m.Path.First), (TempleMaze.Door, 0L));
                Comprobar.Expect((((long, long))(object)m.Path.Last), (TempleMaze.Door, TempleMaze.Size - 1));
                for (long i = 1; i < m.Path.Length; i++)
                {
                    (long, long) a = m.Path[i - 1];
                    (long, long) b = m.Path[i];
                    Comprobar.Expect(m.Open(a.Item1, a.Item2, b.Item1, b.Item2), Comprobar.IsTrue);
                }
                Comprobar.Expect(m.Path.Contains(m.Nook), Comprobar.IsFalse, reason: $"{seed}");
                Comprobar.Expect(m.Torches, Comprobar.IsNotEmpty);
                longest = System.Math.Max(longest, m.Path.Length);
                if ((last is not null) && ($"{D.S(last)}" == $"{D.S(m.Path)}"))
                {
                    same++;
                }
                last = m.Path;
            }
            D.Print($"galerías: el camino más largo, {longest} tramos de 1,4 u");
            Comprobar.Expect(same, Comprobar.LessThan(8L));
        });
        Comprobar.Test("buscar un templo en pasos da lo mismo que de una vez", () =>
        {
            const double r = 12500.0;
            // Un suelo barato con lomas: solo importa que las cuentas coincidan.
            double g(Vector3 d)
            {
                return r + 6L + 5L * System.Math.Sin(d.X * 70L) * System.Math.Cos(d.Z * 60L + d.Y * 40L);
            }
            DungeonField @field()
            {
                return new DungeonField(seed: 7L, seaRadius: r, ground: g);
            }
            var whole = @field();
            var steps = @field();
            long found = 0;
            long longest = 0;
            foreach (var it1_ in whole.CellsNear(Vector3.Create(0.0, r, 0.0), 6000.0))
            {
                long x = it1_.Item1;
                long y = it1_.Item2;
                long z = it1_.Item3;
                var a = whole.At(x, y, z);
                long n = 0;
                foreach (var _ in steps.Search(x, y, z))
                {
                    n++;
                    Comprobar.Expect(steps.Known(x, y, z), Comprobar.IsFalse);
                }
                longest = System.Math.Max(longest, n);
                Comprobar.Expect(steps.Known(x, y, z), Comprobar.IsTrue);
                var b = steps.At(x, y, z);
                Comprobar.Expect((b is { } t2_ ? t2_.Center : default(Vector3)), (a is { } t3_ ? t3_.Center : default(Vector3)));
                Comprobar.Expect(((b is { } t4_ ? ((double?)t4_.Yaw) : default(double?)), (b is { } t5_ ? ((double?)t5_.Floor) : default(double?)), (b is { } t6_ ? ((long?)t6_.Steps) : default(long?)), (b is { } t7_ ? ((long?)t7_.Skirt) : default(long?))), ((a is { } t8_ ? ((double?)t8_.Yaw) : default(double?)), (a is { } t9_ ? ((double?)t9_.Floor) : default(double?)), (a is { } t10_ ? ((long?)t10_.Steps) : default(long?)), (a is { } t11_ ? ((long?)t11_.Skirt) : default(long?))));
                if (a is not null)
                {
                    found++;
                }
            }
            Comprobar.Expect(found, Comprobar.GreaterThan(0L));
            Comprobar.Expect(longest, Comprobar.GreaterThan(20L));
        });
        Comprobar.Test("las losas abren con lo suyo, en cualquier orden", () =>
        {
            var s = new TempleState();
            Comprobar.Expect(s.Open(TempleRoom.Guardia), Comprobar.IsFalse);
            Comprobar.Expect(s.Open(TempleRoom.Fuego), Comprobar.IsFalse);
            foreach (long i in DartList<long>.Of(new long[] { 3L, 0L, 2L }))
            {
                Comprobar.Expect(s.Light(i), Comprobar.IsTrue);
            }
            Comprobar.Expect(s.Light(0L), Comprobar.IsFalse);
            Comprobar.Expect(s.Open(TempleRoom.Fuego), Comprobar.IsFalse);
            s.Light(1L);
            Comprobar.Expect(s.Open(TempleRoom.Fuego), Comprobar.IsTrue);
            Comprobar.Expect(s.Light(9L), Comprobar.IsFalse);
            s.GuardsDown = true;
            Comprobar.Expect(s.Open(TempleRoom.Guardia), Comprobar.IsTrue);
            Comprobar.Expect(s.Open(TempleRoom.Tesoro), Comprobar.IsFalse);
            Comprobar.Expect(new TempleState(cleared: true).Open(TempleRoom.Tesoro), Comprobar.IsTrue);
        });
        foreach (long seed in DartList<long>.Of(new long[] { 42L, 7L, 1234L }))
        {
            Comprobar.Test($"semilla {seed}: hay de sobra, y se pisa desde afuera", () =>
            {
                var bare = new PlanetConfig(seed: seed);
                var t = new TerrainSampler(new PlanetConfig(seed: seed, atlas: AtlasBuilder.Build(bare)));
                System.Func<Vector3, double> g = TempleSiteLib.DungeonGround(t);
                var f = new DungeonField(seed: seed, seaRadius: t.Config.Radius, ground: g);
                var w = new DartStopwatch();
                w.Start();
                var all = f.Near(Vector3.Create(0.0, 0.0, 0.0), 40000.0);
                D.Print(($"semilla {seed}: {all.Length} templos, " + $"{w.ElapsedMilliseconds} ms, escalones " + $"{all.Map((DungeonSite s) => s.Steps).Reduce(System.Math.Max)} máx."));
                Comprobar.Expect(all.Length, Comprobar.GreaterThan(40L));
                foreach (var s in all.Take(12L))
                {
                    var site = new TempleSite(s, t.Config.Radius);
                    // Ida y vuelta del marco.
                    (double H, double X, double Z) p = site.Local(site.World(TemplePlan.Chest));
                    Comprobar.Expect(p.X, Comprobar.CloseTo(TemplePlan.Chest.X, 1e-2));
                    Comprobar.Expect(p.Z, Comprobar.CloseTo(TemplePlan.Chest.Z, 1e-2));
                    // En seco, también al pie de la escalinata.
                    foreach (double z in DartList<double>.Of(new double[] { -5.0, 0.0, TemplePlan.HalfDepth * 2L }))
                    {
                        Comprobar.Expect(g(site.World((H: 0.0, X: TemplePlan.HalfWidth, Z: z)).Normalized()), Comprobar.GreaterThan(t.Config.Radius));
                    }
                    // El suelo no asoma dentro y las salas calzan entre sí.
                    foreach (var r in TempleRoom.Values)
                    {
                        var m = site.World(TemplePlan.Middle(r));
                        Comprobar.Expect(g(m.Normalized()), Comprobar.LessThan(m.Length - TemplePlan.Podium * TemplePlan.L));
                        var b = new FolkBuilt(site.Village, r.Index, site.Village.Plans[r.Index], t.Config.Radius);
                        (double H, double X, double Z) l = b.Base.Frame.ToLocal(m);
                        Comprobar.Expect(l.X, Comprobar.CloseTo(0L, 0.02));
                        Comprobar.Expect(l.Z, Comprobar.CloseTo(0L, 0.02));
                        Comprobar.Expect(b.Over(m), Comprobar.IsTrue);
                    }
                }
            });
        }
    }
}
