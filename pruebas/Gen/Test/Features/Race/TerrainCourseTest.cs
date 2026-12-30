// Traducido de test/features/race/terrain_course_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Race;

public static partial class TerrainCourseTestLib
{

    /// <summary>`carreras_tierra_agua.md` §9.</summary>
    public static void MainOf()
    {
        WorldAtlas atlas = default;
        SamplerCourseGround ground = default;
        DartList<RaceTrack> tracks = default;
        Comprobar.SetUpAll(() =>
        {
            var config = new PlanetConfig(seed: 42L);
            atlas = AtlasBuilder.Build(config);
            config = config.WithAtlas(atlas);
            ground = new SamplerCourseGround(new TerrainSampler(config));
            tracks = RaceTracks.Near(atlas, ground);
        });
        RaceCourse courseOf(RaceTrack t)
        {
            return TerrainCourse.Build(at: t.Start, forward: t.Forward, kind: t.Kind, ground: ground);
        }
        // Recorre la vuelta cada 4 u (por la superficie) y revisa la regla.
        void expectRideable(RaceCourse c, RaceKind kind)
        {
            var pts = D.Build(new DartList<Vector3>(), l1_ =>
            {
                l1_.Add(c.Start);
                foreach (var r in c.Rings)
                {
                    l1_.Add(r.Center);
                }
            });
            double? prevH = default;
            Vector3 prevD = default;
            for (long i = 1; i < pts.Length; i++)
            {
                var a = pts[i - 1].Normalized();
                var b = pts[i].Normalized();
                long n = System.Math.Max(2L, D.ToInt((double)((a - b).Length * ground.Radius) / 4L));
                for (long k = 0; k <= n; k++)
                {
                    var d = ((a * (1L - ((double)k / n))) + (b * ((double)k / n)));
                    d.Normalize();
                    double h = ground.Height(d);
                    double? w = ground.WaterLevel(d);
                    if (kind == RaceKind.Water)
                    {
                        // Entre muestras del circuito puede rozar un bajo: se mira con
                        // margen (la regla es cada 8 u por el óvalo).
                        Comprobar.Expect(w, Comprobar.IsNotNull, reason: $"tramo {i} en tierra");
                    }
                    else
                    {
                        Comprobar.Expect((w is null) || w.Value - h <= TerrainCourse.MaxFord + 0.6, Comprobar.IsTrue, reason: $"tramo {i} en agua honda");
                        var pd = prevD;
                        double? ph = prevH;
                        if ((pd is not null) && (ph is not null))
                        {
                            double step = (d - pd).Length * ground.Radius;
                            if (step > 1L)
                            {
                                Comprobar.Expect(System.Math.Abs((h - ph.Value)) / step, Comprobar.LessThan(0.9), reason: $"tramo {i} muy empinado");
                            }
                        }
                    }
                    prevD = d;
                    prevH = h;
                }
            }
            // Las puertas sobre la superficie.
            foreach (var r in c.Rings)
            {
                var d = r.Center.Normalized();
                double surf = (kind == RaceKind.Water) ? ground.WaterLevel(d).Value : ground.Height(d);
                if (kind == RaceKind.Land)
                {
                    Comprobar.Expect(ground.WaterLevel(d), Comprobar.IsNull);
                }
                double above = r.Center.Length - ground.Radius - surf;
                Comprobar.Expect(above, Comprobar.CloseTo((kind == RaceKind.Water) ? TerrainCourse.WaterGateHeight : TerrainCourse.LandGateHeight, 1e-3));
            }
        }
        Comprobar.Test("pistas de tierra: ≥ 60 % con circuito, sobre tierra y caminables", () =>
        {
            var land = tracks.Where((RaceTrack t) => t.Kind == RaceKind.Land).ToList();
            var sw = new DartStopwatch();
            sw.Start();
            long ok = 0;
            var sample = D.Build(new DartList<RaceTrack>(), l2_ =>
            {
                for (long i = 0; i < land.Length; i += 10L)
                {
                    l2_.Add(land[i]);
                }
            });
            DartList<double> lengths = new DartList<double>();
            foreach (var t in sample)
            {
                var c = courseOf(t);
                if (c is null)
                {
                    continue;
                }
                ok++;
                expectRideable(c, RaceKind.Land);
                lengths.Add(TerrainCourse.LapLength(c));
            }
            lengths.Sort();
            D.Print(($"tierra: {ok}/{sample.Length} con circuito, vuelta " + $"{D.Round(D.R(lengths.First))}–{D.Round(D.R(lengths.Last))} u, " + $"{D.Round(((double)sw.ElapsedMilliseconds / sample.Length))} ms cada una"));
            Comprobar.Expect((double)ok / sample.Length, Comprobar.GreaterThanOrEqualTo(0.6));
            Comprobar.Expect(D.R(lengths.Last), Comprobar.LessThanOrEqualTo(2500L));
        });
        Comprobar.Test("pistas de agua: hay ≥ 10 y van por agua honda", () =>
        {
            var water = tracks.Where((RaceTrack t) => t.Kind == RaceKind.Water).ToList();
            long ok = 0;
            foreach (var t in water.Take(24L))
            {
                var c = courseOf(t);
                if (c is null)
                {
                    continue;
                }
                ok++;
                expectRideable(c, RaceKind.Water);
            }
            D.Print(($"agua: {water.Length} muelles, {ok}/{System.Math.Min(24L, water.Length)} " + "con circuito"));
            Comprobar.Expect(ok, Comprobar.GreaterThanOrEqualTo(10L));
        });
        Comprobar.Test("mismo pedido, mismo circuito; mar abierto sin tierra y al revés", () =>
        {
            var t = tracks.FirstWhere((RaceTrack t2) => (t2.Kind == RaceKind.Land) && (courseOf(t2) is not null));
            var a = courseOf(t);
            var b = courseOf(t);
            for (long i = 0; i < a.Rings.Length; i++)
            {
                Comprobar.Expect(a.Rings[i].Center, b.Rings[i].Center);
            }
            // Un circuito de tierra a escala completa mide 1000–2500 u.
            double full = TerrainCourse.LapLength(a);
            Comprobar.Expect(full, Comprobar.GreaterThan(300L));
            // En mar abierto (lejos de toda costa) no hay de tierra.
            var rng = new DartRandom(3L);
            Vector3 sea = default;
            while (sea is null)
            {
                var d = Vector3.Create(rng.NextDouble() * 2L - 1L, rng.NextDouble() * 2L - 1L, rng.NextDouble() * 2L - 1L);
                d.Normalize();
                if (ground.Height(d) < (-15L))
                {
                    sea = d;
                }
            }
            Comprobar.Expect(TerrainCourse.Build(at: sea, forward: Vector3.Create(0.0, 1.0, 0.0), kind: RaceKind.Land, ground: ground), Comprobar.IsNull);
            // En un llano seco, lejos del agua, no hay de agua.
            var dry = tracks.FirstWhere((RaceTrack t2) => (t2.Kind == RaceKind.Land) && (RaceTracks.NearestWater(t2.Start, ground) is null) && ground.Height(t2.Start) > 20L);
            Comprobar.Expect(TerrainCourse.Build(at: dry.Start, forward: dry.Forward, kind: RaceKind.Water, ground: ground), Comprobar.IsNull);
        });
        Comprobar.Group("cristales (§4)", () =>
        {
            Comprobar.Test("primera vez por pista, cada 3 carreras y tope de 9", () =>
            {
                var c = new RaceCrystals();
                var first = c.Finish(trackKey: "42:10", time: 80.0);
                Comprobar.Expect(first, DartList<SkillCrystal>.Of(new SkillCrystal[] { RaceCrystals.OfTrack("42:10") }));
                Comprobar.Expect(c.Finish(trackKey: "42:10", time: 70.0), Comprobar.IsEmpty);
                Comprobar.Expect(c.Bests.Get("42:10"), 70L);
                // La tercera carrera da uno al azar.
                Comprobar.Expect(c.Finish(time: 90.0), Comprobar.HasLength(1L));
                Comprobar.Expect(c.Finishes, 3L);
                for (long i = 0; i < 60; i++)
                {
                    c.Finish(trackKey: $"42:{100 + i}", time: 60.0);
                }
                foreach (var k in SkillCrystal.Values)
                {
                    Comprobar.Expect(c.Count(k), Comprobar.LessThanOrEqualTo(RaceCrystals.MaxEach));
                }
            });
            Comprobar.Test("uno por montura, efectos y JSON de ida y vuelta", () =>
            {
                var c = new RaceCrystals();
                Comprobar.Expect(c.Toggle("ave", SkillCrystal.Puerta), Comprobar.IsFalse);
                c.Owned[SkillCrystal.Puerta] = 1L;
                c.Owned[SkillCrystal.Calma] = 1L;
                Comprobar.Expect(c.Toggle("ave", SkillCrystal.Puerta), Comprobar.IsTrue);
                Comprobar.Expect(c.EffectsFor("ave").RingBoost, 1.25);
                Comprobar.Expect(c.Toggle("ave", SkillCrystal.Calma), Comprobar.IsTrue);
                Comprobar.Expect(c.Equipped["ave"], SkillCrystal.Calma);
                Comprobar.Expect(c.EffectsFor("ave").HitTime, 0.5);
                Comprobar.Expect(c.EffectsFor("otra").RingBoost, 1L);
                c.Toggle("ave", SkillCrystal.Calma);
                Comprobar.Expect(c.Equipped.ContainsKey("ave"), Comprobar.IsFalse);
                c.Toggle("7", SkillCrystal.Puerta);
                c.Finish(trackKey: "42:2", time: 61.5);
                c.Opened.Add("42:4");
                var back = RaceCrystals.FromJson(c.ToJson());
                Comprobar.Expect(back.ToJson(), c.ToJson());
                Comprobar.Expect(RaceEffects.Of(SkillCrystal.Chispa).StartPower, RacePower.Gust);
                Comprobar.Expect(RaceEffects.Of(SkillCrystal.Brisa).TailwindEvery, 3L);
                Comprobar.Expect(RaceEffects.Of(SkillCrystal.Escudo).StartShield, Comprobar.IsTrue);
                Comprobar.Expect(RaceEffects.Of(SkillCrystal.Estela).DraftRange, 1.5);
            });
        });
    }
}
