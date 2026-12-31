// Traducido de test/features/creatures/mount_class_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Creatures;

public static partial class MountClassTestLib
{

    /// <summary>Se inclina bien desde [late] s después del aviso.</summary>
    public static HoldOn Play(HoldOn h, double late)
    {
        double seen = 0.0;
        Buck was = default;
        for (double t = 0.0; t < 90L && (h.Result == HoldResult.Going); t += (double)1L / 60L)
        {
            if (h.Buck != was)
            {
                was = h.Buck;
                seen = 0.0;
            }
            seen += (double)1L / 60L;
            Buck b = (seen >= late) ? (Buck)(h.Buck) : (Buck)(null);
            h.Step((double)1L / 60L, (b is { } t1_ ? ((double?)t1_.X) : default(double?)) ?? 0.0, (b is { } t2_ ? ((double?)t2_.Y) : default(double?)) ?? 0.0);
        }
        return h;
    }

    /// <summary>`progreso_doma.md`.</summary>
    public static void MainOf()
    {
        Comprobar.TearDown(() => { PlanetCodex.Use(0L, CodexMode.Classic); });
        var seeds = DartList<long>.Unmodifiable(new long[] { 7L, 42L, 99L, 777L, 2024L, 31337L });
        Comprobar.Test(("todos los mundos tienen 9 chicas, 11 medianas, 8 grandes y 4 " + "gigantes"), () =>
        {
            for (long seed = 1; seed <= 30; seed++)
            {
                // Las que se montan por su cuerpo no ocupan puesto (§2).
                var all = PlanetCodex.Generate(seed * 101).Species;
                var r = MountClass.Rank(all);
                r.RemoveWhere((long n, MountClass _1) => all[(int)n - 1].MountByBody);
                Comprobar.Expect(D.Build(new DartList<long>(), l3_ =>
                {
                    foreach (var c in MountClass.Values)
                    {
                        l3_.Add(r.Values.Where((MountClass x) => x == c).Length);
                    }
                }), DartList<long>.Of(new long[] { 9L, 11L, 8L, 4L }), reason: $"semilla {seed}");
            }
        });
        Comprobar.Test("las legendarias son gigantes; la que no se monta no tiene clase", () =>
        {
            foreach (long seed in seeds)
            {
                PlanetCodex.Use(seed, CodexMode.Planet);
                foreach (var l in PlanetCodex.Active.Legends)
                {
                    if (!l.Species.Rideable)
                    {
                        continue;
                    }
                    Comprobar.Expect(MountClass.Of(l.Species), MountClass.Giant);
                    Comprobar.Expect(Reins.Needed(l.Species), 3L);
                }
                foreach (var s in PlanetCodex.Active.Species)
                {
                    Comprobar.Expect(MountClass.Of(s) is null, !s.Rideable, reason: s.Name);
                }
            }
        });
        Comprobar.Test("las riendas: la mejor que llevas y las que pide cada clase", () =>
        {
            Comprobar.Expect(Reins.Best((string _1) => 0), 0L);
            Comprobar.Expect(Reins.Best((string id) => (id == Reins.Fibra) ? 1L : 0L), 1L);
            Comprobar.Expect(Reins.Best((string _1) => 1), 3L);
            PlanetCodex.Use(7L, CodexMode.Planet);
            foreach (var s in PlanetCodex.Active.Species.Where((SpeciesDef s2) => s2.Rideable))
            {
                long @base = MountClass.Of(s).Index;
                Comprobar.Expect(Reins.Needed(s), (s.AirStyle == AirStyle.Fly) ? D.Clamp((@base + 1), 0L, 3L) : @base);
            }
            foreach (var id in Reins.Ids)
            {
                Comprobar.Expect(Items.IsKnown(id), Comprobar.IsTrue);
                var r = ((Recipe)(object)Recipes.All.Where((Recipe r2) => r2.Result == id).Single);
                foreach (var i in r.Ingredients.Keys)
                {
                    Comprobar.Expect(Items.IsKnown(i), Comprobar.IsTrue, reason: i);
                }
            }
        });
        Comprobar.Test(("con una clase de menos no se gana ni jugando perfecto; con las " + "justas, sí"), () =>
        {
            for (long seed = 0; seed < 1000; seed++)
            {
                foreach (double d in DartList<double>.Unmodifiable(new double[] { 0.0, 0.5 }))
                {
                    Comprobar.Expect(MountClassTestLib.Play(new HoldOn(seed: seed, difficulty: d, missing: 1L), 0.0).Result, HoldResult.Thrown);
                    Comprobar.Expect(MountClassTestLib.Play(new HoldOn(seed: seed, difficulty: d), 0.35).Result, HoldResult.Tamed);
                }
            }
        });
        Comprobar.Test("cada linaje se gana atendiendo y no con una tecla", () =>
        {
            foreach (var l in BirdLineage.Values)
            {
                (double Difficulty, BuckStyle Style, double Top) f = WildRide.FlightOf(l);
                long idle = 0;
                for (long seedLoop = 0; seedLoop < 300; seedLoop++)
                {
                    long seed = seedLoop;
                    HoldOn h()
                    {
                        return new HoldOn(seed: seed, difficulty: f.Difficulty, style: f.Style);
                    }
                    Comprobar.Expect(MountClassTestLib.Play(h(), 0.35).Result, HoldResult.Tamed, reason: $"{D.S(l)} {seed}");
                    foreach (var b in Buck.Values)
                    {
                        var k = h();
                        for (double t = 0.0; t < 60L && (k.Result == HoldResult.Going); t += 0.05)
                        {
                            k.Step(0.05, b.X, b.Y);
                        }
                        if (k.Result == HoldResult.Tamed)
                        {
                            idle++;
                        }
                    }
                }
                Comprobar.Expect((double)idle / 900, Comprobar.LessThan(0.02), reason: $"{D.S(l)}");
            }
        });
        Comprobar.Test("comida: cruda, plato y plato en su punto", () =>
        {
            PlanetCodex.Use(7L, CodexMode.Planet);
            SpeciesDef a(MountClass c)
            {
                return PlanetCodex.Active.Species.FirstWhere((SpeciesDef s) => (MountClass.Of(s) == c) && (!TameDiet.IsRare(s)) && (s.Favorite == s.Favorite));
            }
            string raw(SpeciesDef s)
            {
                return ((string)(s.Favorite switch
                {
                    var c4_ when c4_ == Food.Berries => Items.Baya,
                    var c5_ when c5_ == Food.Fruit => "nabo_claro",
                    var c6_ when c6_ == Food.Fish => "pez_trucha",
                    var c7_ when c7_ == Food.Seeds => "trigo_dorado",
                    var c8_ when c8_ == Food.Mushrooms => "seta_reloj",
                    var c9_ when c9_ == Food.Kelp => "helecho_dulce",
                    var c10_ when c10_ == Food.Honey => "flor_cristal",
                }));
            }
            var small = a(MountClass.Small);
            var big = a(MountClass.Large);
            var giant = a(MountClass.Giant);
            Comprobar.Expect(TameDiet.Taste(small, raw(small)), Taste.Loved);
            Comprobar.Expect(TameDiet.Taste(big, raw(big)), Taste.Half);
            Comprobar.Expect(TameDiet.Taste(big, "brocheta"), Taste.Loved);
            Comprobar.Expect(TameDiet.Taste(big, "brocheta_quemado"), Taste.Liked);
            Comprobar.Expect(TameDiet.Taste(giant, raw(giant)), Taste.Small);
            Comprobar.Expect(TameDiet.Taste(giant, "brocheta"), Taste.Half);
            Comprobar.Expect(TameDiet.Taste(giant, "brocheta_fino"), Taste.Loved);
            Comprobar.Expect(TameDiet.Taste(giant, "brocheta_quemado"), Taste.Small);
            // La cría come como siempre.
            Comprobar.Expect(TameDiet.Taste(giant, raw(giant), grown: false), Taste.Loved);
        });
        Comprobar.Test("la fuerza sale del cuerpo: clase, tamaño y edad", () =>
        {
            PlanetCodex.Use(7L, CodexMode.Planet);
            var sp = PlanetCodex.Active.Species;
            var small = sp.FirstWhere((SpeciesDef s) => MountClass.Of(s) == MountClass.Small);
            var giant = sp.FirstWhere((SpeciesDef s) => MountClass.Of(s) == MountClass.Giant);
            CreatureGenome big = null, little = null;
            for (long seed = 0; seed < 60; seed++)
            {
                var g = CreatureGenome.Create(small, seed);
                Comprobar.Expect(BodyGrade.Of(g), Comprobar.InInclusiveRange(2L, 8L));
                Comprobar.Expect(BodyGrade.Of(CreatureGenome.Create(giant, seed)) > BodyGrade.Of(CreatureGenome.Create(giant, seed, growth: 0.4)), Comprobar.IsTrue);
                if (big is null || g.Size > big.Size) big = g;
                if (little is null || g.Size < little.Size) little = g;
            }
            Comprobar.Expect(BodyGrade.Of(big) > BodyGrade.Of(little) + 3, Comprobar.IsTrue);
            // La cría solo sabe la básica; de adulta, las suyas.
            Comprobar.Expect(BodyGrade.Knows(CreatureGenome.Create(small, 3L, growth: 0.4), 1L), 1L);
            Comprobar.Expect(BodyGrade.Knows(CreatureGenome.Create(small, 3L), 4L), 10L);
        });
        // El inicio de verdad de cada mundo.
        (TerrainSampler, FlightCreatureWorld, Vector3) world(long seed)
        {
            PlanetCodex.Use(seed, CodexMode.Planet);
            var cycle = new DayCycle();
            var s = new TerrainSampler(new PlanetConfig(seed: seed));
            var fw = new PlanetFlightWorld(s);
            var d = SpawnPointLib.FindSpawnDirection(elevationAt: (Vector3 d2) => s.Elevation(d2.X, d2.Y, d2.Z), preferred: cycle.SunDirection(((12L - cycle.StartHour) / 24L) * cycle.DayLength), seed: seed, accept: (Vector3 d2) => s.Plates.ContinentAt(d2.X, d2.Y, d2.Z).Id == s.Plates.StartId);
            return (s, new FlightCreatureWorld(fw), d * fw.SurfaceRadius(d));
        }
        Comprobar.Test(("30 mundos: el inicio da una chica de tierra y hay una gigante a " + "menos de 4000 u"), () =>
        {
            for (long seed = 1; seed <= 30; seed++)
            {
                var (s, w, start) = world(seed * 37);
                var t = new SpawnTable(seed * 37, start: start);
                var first = t.StarterMount(start, w.HabitatAt);
                Comprobar.Expect(first, Comprobar.IsNotNull, reason: $"{seed}");
                Comprobar.Expect(SpawnTable.IsStarter(first.Species), Comprobar.IsTrue);
                var up = start.Normalized();
                var a = up.Cross(Vector3.Create(0.0, 1.0, 0.0));
                a.Normalize();
                var b = up.Cross(a);
                bool found = false;
                for (double r = 1500.0; r < 4000L && (!found); r += 100L)
                {
                    for (long k = 0; k < 24 && (!found); k++)
                    {
                        double c = (k * System.Math.PI) / 12L;
                        var d = (start + (((a * System.Math.Cos(c)) + (b * System.Math.Sin(c))) * r)).Normalized();
                        var p = d * s.Config.Radius;
                        var h = w.HabitatAt(p);
                        if (h is null)
                        {
                            continue;
                        }
                        found = DayPhase.Values.Expand((System.Func<DayPhase, IEnumerable<(SpeciesDef, double)>>)((DayPhase f) => SpawnTable.Candidates(h, f))).Any(((SpeciesDef, double) o) => MountClass.Of(o.Item1) == MountClass.Giant);
                    }
                }
                Comprobar.Expect(found, Comprobar.IsTrue, reason: $"mundo {seed * 37}");
            }
        });
        Comprobar.Test("en 6 mundos, lo que sale cerca: gigantes menos del 5 %", () =>
        {
            foreach (long seed in seeds)
            {
                var (_, w, start) = world(seed);
                var t = new SpawnTable(seed, start: start);
                // Todo lo que sale a menos de 1200 u, con el código del juego.
                long near = 0;
                long giants = 0;
                var (cx, cy, cz) = SpawnTable.CellOf(start);
                for (long x = -5; x <= 5; x++)
                {
                    for (long y = -5; y <= 5; y++)
                    {
                        for (long z = -5; z <= 5; z++)
                        {
                            for (long k = 0; k < SpawnTable.SlotsPerCell; k++)
                            {
                                var p = t.Slot(cx + x, cy + y, cz + z, k, 0L, DayPhase.Day, w.HabitatAt, near: (Vector3 p2) => p2.DistanceTo(start) < 1200L);
                                MountClass c = (p is null) ? (MountClass)(null) : (MountClass)(MountClass.Of(p.Species));
                                if (c is null)
                                {
                                    continue;
                                }
                                near++;
                                if (c == MountClass.Giant)
                                {
                                    giants++;
                                }
                            }
                        }
                    }
                }
                Comprobar.Expect((double)giants / near, Comprobar.LessThan(0.05), reason: $"{seed}: {giants} de {near}");
            }
        });
    }
}
