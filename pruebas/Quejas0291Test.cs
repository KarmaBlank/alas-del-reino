#nullable disable
namespace Worldloom.Test.Features;

using Worldloom.Features.Colossi.Domain;
using Worldloom.Features.Digging.Domain;
using Worldloom.Features.Inventory.Domain;
using Worldloom.Features.Player.Domain;

/// <summary>Lo que el dueño encontró jugando la 0.29.0, una prueba por queja (`ESTADO.md`).</summary>
public static class Quejas0291TestLib
{
    public static void MainOf()
    {
        Comprobar.Group("brazos (`primera_persona.md` §3.5)", () =>
        {
            const double bone = 0.079;
            Comprobar.Test("ningún hueso del brazo pasa de su largo, esté la mano donde esté", () =>
            {
                var dice = new DartRandom(7);
                double Roll(double a, double b) => a + (b - a) * dice.NextDouble();
                for (int i = 0; i < 20000; i++)
                {
                    var at = Vector3.Create(Roll(-0.3, 0.3), Roll(-0.5, -0.05), Roll(-0.3, 0.1));
                    var wrist = Vector3.Create(Roll(-0.5, 0.5), Roll(-0.5, 0.4), Roll(0.08, 0.6));
                    var pole = Vector3.Create(Roll(-1, 1), Roll(-1, 0.2), Roll(-1, 1));
                    if (pole.Length < 0.1) continue;
                    wrist *= OwnBody.Within(at, wrist, bone);
                    var elbow = OwnBody.Elbow(at, wrist, pole, bone);
                    var from = OwnBody.Shoulder(elbow, at, bone);
                    Comprobar.Expect(elbow.DistanceTo(wrist), Comprobar.LessThan(bone * OwnBody.MostForearm + 1e-6));
                    Comprobar.Expect(elbow.DistanceTo(from), Comprobar.LessThan(bone * OwnBody.MostUpper + 1e-6));
                }
            });
            Comprobar.Test("acercar la mano no la mueve en pantalla, y si llega no se toca", () =>
            {
                var at = Vector3.Create(0.15, -0.2, -0.05);
                Comprobar.Expect(OwnBody.Within(at, Vector3.Create(0.1, -0.1, 0.2), bone), 1.0);
                double k = OwnBody.Within(at, Vector3.Create(0.1, -0.1, 0.6), bone);
                Comprobar.Expect(k > OwnBody.MostNear && k < 1, true);
            });
            Comprobar.Test("nadando las manos van parejas: sin saltos en toda la brazada, arriba y abajo del agua", () =>
            {
                foreach (double under in new[] { 0.0, 0.5, 1.0 })
                    foreach (double move in new[] { 0.0, 0.3, 1.0 })
                        for (int side = 0; side < 2; side++)
                        {
                            var last = SwimHands.At(side, 0, move, move, under);
                            for (int i = 1; i <= 720; i++)
                            {
                                var h = SwimHands.At(side, i * System.Math.Tau / 360, move, move, under);
                                double step = System.Math.Sqrt((h.X - last.X) * (h.X - last.X) + (h.Y - last.Y) * (h.Y - last.Y) + (h.Z - last.Z) * (h.Z - last.Z));
                                Comprobar.Expect(step, Comprobar.LessThan(0.02));
                                // Por delante de los ojos y cada una de su lado.
                                Comprobar.Expect(h.Z > 0.04 && h.X > 0, true);
                                last = h;
                            }
                        }
            });
        });
        Comprobar.Group("sobre el titán (`colosales.md` §12.6.5)", () =>
        {
            Comprobar.Test("te lleva entero encima y te suelta de a poco", () =>
            {
                Comprobar.Expect(DeckGrip.Of(0, 3), 1.0);
                Comprobar.Expect(DeckGrip.Of(3, 3), 1.0);
                Comprobar.Expect(DeckGrip.Of(3 + DeckGrip.Fade, 3), 0.0);
                for (double u = 0; u < 20; u += 0.1)
                {
                    Comprobar.Expect(DeckGrip.Of(u + 0.1, 3) <= DeckGrip.Of(u, 3), true);
                    Comprobar.Expect(DeckGrip.Of(u, 3) - DeckGrip.Of(u + 0.1, 3), Comprobar.LessThan(0.02));
                }
            });
        });
        Comprobar.Group("avisos (`ui.md` §12.7)", () =>
        {
            Comprobar.Test("muchas recetas de una vez son un solo aviso, y no sale otro enseguida", () =>
            {
                var news = new RecipeNews(); double t = 0; int shown = 0; bool was = false;
                for (int i = 0; i < 12; i++) news.Learn($"receta{i}", 0);
                for (; t < 60; t += 1 / 60.0)
                {
                    if (System.Math.Abs(t - 6) < 1e-3) news.Learn("otra", t);
                    news.Step(t);
                    bool now = news.Now.Count > 0;
                    if (now && !was) { shown++; if (shown == 1) Comprobar.Expect(news.Now.Count, 12); else Comprobar.Expect(t, Comprobar.GreaterThan(20.0)); }
                    was = now;
                    Comprobar.Expect(news.Alpha(t) >= 0 && news.Alpha(t) <= 1, true);
                }
                Comprobar.Expect(shown, 2);
            });
            Comprobar.Test("investigar no regala herramientas", () =>
            {
                foreach ((long Points, ResearchReward Reward) m in CodexResearch.Milestones)
                {
                    var label = CodexResearch.RewardLabel(m.Reward).ToLowerInvariant();
                    Comprobar.Expect(label.Contains("pico") || label.Contains("azada") || label.Contains("regadera"), false, reason: label);
                }
            });
        });
        Comprobar.Group("la E alcanza a una criatura grande (`criaturas.md` §17.10.9)", () =>
        {
            Comprobar.Test("con más alcance se ofrece, y de espaldas no", () =>
            {
                var eye = new Vector3(default(Vector3.CtorZero));
                var far = new InteractOffer(key: "a", point: Vector3.Create(0.0, 0.0, 5.0), radius: 0.3, reach: 6.0, label: "E  Dar baya", name: "x", act: () => false);
                Comprobar.Expect(InteractPicker.OffCenter(far, eye, Vector3.Create(0.0, 0.0, 1.0), eye), Comprobar.IsNull);
                far.Range = 6.0;
                Comprobar.Expect(InteractPicker.OffCenter(far, eye, Vector3.Create(0.0, 0.0, 1.0), eye), Comprobar.IsNotNull);
                Comprobar.Expect(InteractPicker.OffCenter(far, eye, Vector3.Create(0.0, 0.0, -1.0), eye), Comprobar.IsNull);
            });
        });
        Comprobar.Group("nubes y montañas (`clouds.md` §17.3)", () =>
        {
            var peak = MassifPlace.Put(new PlanetConfig(183972034, terrain: 3));
            var top = Vector3.Create(peak.Massifs[0].X, peak.Massifs[0].Y, peak.Massifs[0].Z);
            var side = top.Cross(Vector3.Create(0.3, 1, 0.1)).Normalized();
            Vector3 Off(double u) => top * System.Math.Cos(u / 12500) + side * System.Math.Sin(u / 12500);
            Comprobar.Test("el cielo se abre cerca de la cumbre, sin borde", () =>
            {
                Comprobar.Expect(MountainSky.Open(peak.Massifs, Off(0), 12500), 1.0);
                Comprobar.Expect(MountainSky.Open(null, Off(0), 12500), 0.0);
                double last = 1;
                for (double u = 0; u < 2400; u += 5)
                {
                    double o = MountainSky.Open(peak.Massifs, Off(u), 12500);
                    Comprobar.Expect(System.Math.Abs(o - last), Comprobar.LessThan(0.02));
                    last = o;
                }
            });
            Comprobar.Test("una tormenta pasa igual", () =>
            {
                for (double c = 0.5; c <= 1; c += 0.05) Comprobar.Expect(MountainSky.Charge(c, 1), Comprobar.CloseTo(c, 1e-9));
                Comprobar.Expect(MountainSky.Charge(0, 1), -1.0);
                Comprobar.Expect(MountainSky.Charge(0.2, 0), 0.2);
            });
            Comprobar.Test("al llegar una tormenta el techo de nubes sube de a poco", () =>
            {
                // El aire se carga de golpe a los 20 s: lo que se ve, no.
                var map = new WeatherMap((p, t) => t < 20 ? 0.1 : 0.95);
                var eye = Vector3.Create(3, 12520, -40);
                map.Update(eye, 0);
                double last = map.Seen;
                for (int i = 1; i < 60 * 90; i++)
                {
                    map.Update(eye, i / 60.0);
                    Comprobar.Expect(System.Math.Abs(map.Seen - last), Comprobar.LessThan(WeatherMap.PeakPace / 60 + 1e-6));
                    last = map.Seen;
                }
                Comprobar.Expect(last, Comprobar.GreaterThan(0.8));
            });
        });
        Comprobar.Group("dónde empieza un mundo nuevo (`worldgen.md` §22.7)", () =>
        {
            foreach (long seed in new long[] { 183972034, 99, 555001, 7 })
                Comprobar.Test($"semilla {seed}: una montaña grande de frente y una cueva a la mano", () =>
                {
                    var c = StartPlace.Put(MassifPlace.Put(new PlanetConfig(seed, terrain: 3)));
                    var z = c.Start.Value;
                    double Away(Vector3 a, Vector3 b) => System.Math.Acos(System.Math.Min(1, a.Dot(b))) * c.Radius;
                    var top = Vector3.Create(c.Massifs[0].X, c.Massifs[0].Y, c.Massifs[0].Z);
                    Comprobar.Expect(Away(z.At, top) > 500 && Away(z.At, top) < 2000, true, reason: $"montaña a {Away(z.At, top):0}");
                    var to = (top - z.At * top.Dot(z.At)).Normalized();
                    Comprobar.Expect(to.Dot(z.Look), Comprobar.GreaterThan(0.7));
                    double cave = double.MaxValue;
                    foreach (var m in StartPlace.Mouths(c, z.At, 200)) cave = System.Math.Min(cave, Away(m.At, z.At));
                    Comprobar.Expect(cave, Comprobar.LessThan(70.0));
                    Comprobar.Expect(new TerrainSampler(c).GroundHeight(z.At.X, z.At.Y, z.At.Z) > 0, true);
                });
            Comprobar.Test("los mundos de antes empiezan donde empezaban", () => Comprobar.Expect(StartPlace.Put(new PlanetConfig(7, terrain: 2)).Start is null, true));
        });
        Comprobar.Group("el mar al moverse (`water.md` §24)", () =>
        {
            var pos = OceanBuilderLib.BuildOceanCap(radius: 12500.0).Positions;
            int n = pos.Length / 3;
            DartList<double> Frame(double dx) => DartList<double>.Of(new double[] { 1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0, dx, 12500, 0, 1 });
            float Field(double x, double z) => (float)(System.Math.Sin(x / 60) + System.Math.Cos(z / 45));
            var values = new float[n];
            for (int i = 0; i < n; i++) values[i] = Field(pos[i * 3], pos[i * 3 + 2]);
            Comprobar.Test("sin moverse, lo mismo", () =>
            {
                var same = OceanBuilderLib.Carried(pos, values, Frame(0), Frame(0));
                for (int i = 128; i < n; i++) Comprobar.Expect((double)same[i], Comprobar.CloseTo(values[i], 2e-2));
            });
            Comprobar.Test("corrido 6 u, cerca da lo que había en ese lugar", () =>
            {
                var now = OceanBuilderLib.Carried(pos, values, Frame(0), Frame(6)); int seen = 0;
                for (int i = 0; i < n; i++)
                {
                    double x = pos[i * 3] + 6, z = pos[i * 3 + 2];
                    if (System.Math.Sqrt(x * x + z * z) > 60) continue;
                    seen++;
                    Comprobar.Expect((double)now[i], Comprobar.CloseTo(Field(x, z), 0.05));
                }
                Comprobar.Expect(seen, Comprobar.GreaterThan(500));
            });
        });
        Comprobar.Group("el suelo de los animales sobre lo picado (`picar.md` §6.2)", () =>
        {
            var up = Vector3.Create(0.0, 1.0, 0.0);
            Comprobar.Test("en una loma pareja, el centro; en un canto o un hueco, la cuenta entera", () =>
            {
                double Hill(Vector3 d) => 12500 + 0.4 * d.X * 12500;
                Comprobar.Expect(DugFooting.StandQuick(Hill, up, 12500, 0.3, 12500), 12500.0);
                double Hole(Vector3 d) => 12500 - (System.Math.Sqrt(d.X * d.X + d.Z * d.Z) * 12500 < 0.15 ? 1 : 0);
                Comprobar.Expect(DugFooting.StandQuick(Hole, up, 12500, 0.3, Hole(up)), DugFooting.Stand(Hole, up, 12500, 0.3));
                Comprobar.Expect(DugFooting.StandQuick(Hole, up, 12500, 0.3, Hole(up)), Comprobar.GreaterThan(12499.7));
            });
        });
        Comprobar.Group("las casas de la aldea (`aldeas_y_liga.md` §16.9)", () =>
        {
            foreach (long seed in new long[] { 42, 183972034 })
                Comprobar.Test($"semilla {seed}: al mercado, al sabio y al maestro se entra", () =>
                {
                    var bare = new PlanetConfig(seed: seed);
                    var world = VillagePlanner.Build(bare.WithAtlas(AtlasBuilder.Build(bare)));
                    int all = 0, open = 0;
                    foreach (var v in world.Villages)
                    {
                        if (v.Kind == VillageKind.Ruin) continue;
                        for (long i = 0; i < v.Buildings.Length; i++)
                        {
                            var kind = v.Buildings[i].Kind;
                            if (kind != BuildingKind.Market && kind != BuildingKind.Sage && kind != BuildingKind.MasterHall) continue;
                            all++;
                            if (System.Linq.Enumerable.Any(v.Plans, p => p.Building == i && p.House is not null)) open++;
                        }
                    }
                    Comprobar.Expect(all, Comprobar.GreaterThan(20));
                    Comprobar.Expect(open / (double)all, Comprobar.GreaterThan(0.9), reason: $"{open} de {all}");
                });
        });
        Comprobar.Test("la entrada de una cueva no pela el pasto a 12 u; lo picado sí (`grass_v2.md`)", () =>
        {
            const double r = 12500;
            var mouth = new DigOp(DigOpKind.Window, r, 0, 0, 12, 0);
            var dug = new DigOp(DigOpKind.Dig, r, 30, 0, 1, 0);
            var ops = new DigOps(r);
            ops.SetNatural(new[] { mouth, dug }, open: DartSet<DigOp>.Of(new[] { mouth, dug }));
            Comprobar.Expect(ops.Nearest(Vector3.Create(r, 5, 0)).Length, 0L);
            Comprobar.Expect(ops.BareAt(Vector3.Create(r, 5, 0)), false);
            Comprobar.Expect(ops.Nearest(Vector3.Create(r, 29, 0)).Length, 1L);
            Comprobar.Expect(ops.BareAt(Vector3.Create(r, 30, 0)), true);
        });
        Comprobar.Test("el cambio de detalle de los árboles es largo y empieza lejos (`scenery_v2.md` §26.6)", () =>
        {
            Comprobar.Expect(SceneryPlacementLib.TreeLodStart >= 30 && SceneryPlacementLib.TreeLodEnd - SceneryPlacementLib.TreeLodStart >= 20, true);
            Comprobar.Expect(SceneryPlacementLib.BushLodEnd - SceneryPlacementLib.BushLodStart >= 10, true);
        });
    }
}
