// Traducido de test/features/colossi/titans_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Colossi;
using Pieces = global::Worldloom.Features.Building.Domain.Pieces;

public static partial class TitansTestLib
{
    public const double _r = 12500.0;

    /// <summary>Una ruta larga por el ecuador.</summary>
    public static ColossusRoute _route()
    {
        return new ColossusRoute(D.Build(new DartList<Vector3>(), l1_ =>
        {
            for (long i = 0; i <= 80; i++)
            {
                l1_.Add(Vector3.Create(System.Math.Cos(i * 0.004), 0.0, System.Math.Sin(i * 0.004)));
            }
        }), TitansTestLib._r);
    }

    public static double _ground(Vector3 d)
    {
        return TitansTestLib._r + 3L * System.Math.Sin(d.X * 900L);
    }

    public static void MainOf()
    {
        Comprobar.Group("Parar (colosales.md §11.4)", () =>
        {
            Comprobar.Test("frena, se para al fin de un paso y sin pata en el aire", () =>
            {
                var w = new ColossusWalker(TitansTestLib._route(), TitansTestLib._ground, scale: 1.25);
                for (long i = 0; i < 30L * 40L; i++)
                {
                    w.Update(ColossusWalker.Step);
                }
                Comprobar.Expect(w.CurrentSpeed, Comprobar.GreaterThan(2.5));
                w.Hold = true;
                double t = 0.0;
                while ((!w.Stopped) && t < 120L)
                {
                    w.Update(ColossusWalker.Step);
                    t += ColossusWalker.Step;
                }
                Comprobar.Expect(w.Stopped, Comprobar.IsTrue);
                Comprobar.Expect(t, Comprobar.LessThan(60L));
                double q = (ColossusWalker.Stride * 1.25) / 4L;
                double rest = (w.Travel / q) - D.RoundToDouble((w.Travel / q));
                Comprobar.Expect(System.Math.Abs(rest), Comprobar.LessThan(1e-6));
                // Ningún pie sobre el suelo (a lo sumo el que recién sale, a ras).
                for (long k = 0; k < 4; k++)
                {
                    var f = w.Foot(k);
                    Comprobar.Expect(f.Length - TitansTestLib._ground(f.Normalized()), Comprobar.LessThan(0.1));
                }
                double before = w.Distance;
                for (long i = 0; i < 30L * 10L; i++)
                {
                    w.Update(ColossusWalker.Step);
                }
                Comprobar.Expect(w.Distance, before);
                // Seguir: arranca de nuevo.
                w.Hold = false;
                for (long i = 0; i < 30L * 20L; i++)
                {
                    w.Update(ColossusWalker.Step);
                }
                Comprobar.Expect(w.Distance, Comprobar.GreaterThan(before + 10L));
            });
            Comprobar.Test("al doble lejos de la vista (pace)", () =>
            {
                var w = new ColossusWalker(TitansTestLib._route(), TitansTestLib._ground);
                w.Pace = 2.0;
                for (long i = 0; i < 30L * 60L; i++)
                {
                    w.Update(ColossusWalker.Step);
                }
                Comprobar.Expect(w.CurrentSpeed, Comprobar.GreaterThan(5L));
            });
        });
        Comprobar.Group("La calma y el estado (colosales.md §11.2, §11.5)", () =>
        {
            Comprobar.Test("8 s junto a la piedra doma; alejarse la corta", () =>
            {
                var rite = new TitanRite(ColossusKind.Tortuga);
                var last = RiteStep.Calming;
                for (long i = 0; i < 30L * 7L; i++)
                {
                    last = rite.Step((double)1L / 30L, 1.5, onDeck: true);
                }
                Comprobar.Expect(last, RiteStep.Calming);
                for (long i = 0; i < 40 && (last == RiteStep.Calming); i++)
                {
                    last = rite.Step((double)1L / 30L, 3.5, onDeck: true);
                }
                Comprobar.Expect(last, RiteStep.Done);
                var other = new TitanRite(ColossusKind.Escarcha);
                Comprobar.Expect(other.Step(0.1, 5.0, onDeck: true), RiteStep.Broken);
                Comprobar.Expect(other.Step(0.1, 1.0, onDeck: false), RiteStep.Broken);
            });
            Comprobar.Test("JSON de ida y vuelta", () =>
            {
                var book = new TitanBook();
                var o2_ = book["escarcha@3"];
                o2_.Seen = true;
                o2_.Tamed = true;
                o2_.Order = TitanOrder.Ir;
                o2_.Paused = true;
                o2_.Target = Vector3.Create(0.0, 1.0, 0.0);
                o2_.At = Vector3.Create(1.0, 0.0, 0.0);
                o2_.Heading = Vector3.Create(0.0, 0.0, 1.0);
                var back = TitanBook.FromJson(book.ToJson());
                var b = back["escarcha@3"];
                Comprobar.Expect(b.Seen && b.Tamed && b.Paused, Comprobar.IsTrue);
                Comprobar.Expect(b.Order, TitanOrder.Ir);
                Comprobar.Expect(b.Holds, Comprobar.IsTrue);
                Comprobar.Expect(b.Target, Vector3.Create(0.0, 1.0, 0.0));
                Comprobar.Expect(b.At, Vector3.Create(1.0, 0.0, 0.0));
                Comprobar.Expect(b.Heading, Vector3.Create(0.0, 0.0, 1.0));
                Comprobar.Expect(back["tortuga"].Tamed, Comprobar.IsFalse);
                Comprobar.Expect(back["escarcha@4"].Seen, Comprobar.IsFalse);
                Comprobar.Expect(TitanBook.FromJson("basura")["arboleda@1"].Seen, false);
                // La especie sale del id (§12.1).
                Comprobar.Expect(TitanIds.KindOf("isla@100"), ColossusKind.Isla);
                Comprobar.Expect(TitanIds.KindOf("tortuga"), ColossusKind.Tortuga);
                Comprobar.Expect(TitanIds.KindOf("nadie@3"), Comprobar.IsNull);
            });
            Comprobar.Test("ir hacia donde miras: 2,5 km por la superficie", () =>
            {
                var from = Vector3.Create(0.0, 1.0, 0.0);
                var t = TitanCourse.AimTarget(from, Vector3.Create(1.0, 0.3, 0.0), TitansTestLib._r);
                Comprobar.Expect(TitanCourse.Arc(from, t, TitansTestLib._r), Comprobar.CloseTo(2500L, 1L));
                Comprobar.Expect(t.X, Comprobar.GreaterThan(0L));
                Comprobar.Expect(TitanCourse.AimTarget(from, Vector3.Create(0.0, 1.0, 0.0), TitansTestLib._r), Comprobar.IsNull);
            });
        });
        Comprobar.Group("Plazas y obra del lomo (colosales.md §11.3)", () =>
        {
            Comprobar.Test("todos tienen plaza plana; solo la tortuga lleva pueblo", () =>
            {
                foreach (var k in ColossusKind.Values)
                {
                    // Plana y ancha: ≥ 35 u de radio a lo ancho (§11.3, §12.2).
                    Comprobar.Expect(k.ShellW * k.Plaza * k.Scale, Comprobar.GreaterThanOrEqualTo(35L));
                    Comprobar.Expect(k.HasTown, k == ColossusKind.Tortuga);
                    var col = new ColossusCollider(k);
                    double s = k.Scale;
                    double h0 = col.DeckHeight(0.0, 0.0).Value;
                    foreach (var it3_ in DartList<(double, double)>.Of(new (double, double)[]
                    {
                        (k.ShellW * k.Plaza * 0.9 * s, 0.0),
                        (0.0, k.ShellL * k.Plaza * 0.9 * s),
                        (0.0, (-k.ShellL) * k.Plaza * 0.9 * s),
                    }))
                    {
                        double x = it3_.Item1;
                        double z = it3_.Item2;
                        Comprobar.Expect(col.DeckHeight(x, z), Comprobar.CloseTo(h0, 1e-6));
                    }
                    // La piedra y la obra caen en lo plano.
                    Comprobar.Expect(k.OnPlaza(k.Stone.X, k.Stone.Z), Comprobar.IsTrue);
                    Comprobar.Expect(k.OnPlaza(k.BaseCenter.X, k.BaseCenter.Z), Comprobar.IsTrue);
                }
            });
            Comprobar.Test("la guarda: fuera del claro, junto al pueblo y a la piedra", () =>
            {
                var t = ColossusKind.Tortuga;
                var c = t.BaseCenter;
                string at(double bx, double bz)
                {
                    return TitanDeck.Guard(t.EnumName, bx - c.X, bz - c.Z);
                }
                Comprobar.Expect(at(0.0, c.Z), Comprobar.IsNull);
                Comprobar.Expect(at(0.0, 4.0), "Muy cerca del pueblo del lomo");
                Comprobar.Expect(at(t.Stone.X + 1L, t.Stone.Z), "Muy cerca de la piedra del lomo");
                Comprobar.Expect(at(t.ShellW * t.Scale * 0.8, 0.0), "Fuera del claro del lomo");
                // En la Arboleda el centro sí se puede (sin pueblo).
                Comprobar.Expect(TitanDeck.Guard(ColossusKind.Arboleda.EnumName, 0.0, 0.0), Comprobar.IsNull);
                Comprobar.Expect(TitanDeck.Guard("nadie", 0.0, 0.0), Comprobar.IsNull);
                // Por id: la guarda reconoce la especie (§12.7).
                Comprobar.Expect(TitanDeck.Guard("manta@201", 500.0, 0.0), Comprobar.IsNotNull);
                Comprobar.Expect(TitanDeck.Guard("manta@201", 0.0, 0.0), Comprobar.IsNull);
            });
            Comprobar.Test("la piedra: malla chica, cerrada hacia afuera", () =>
            {
                (VillageMesh Runes, VillageMesh Stone) m = TitanStoneMesh.Build();
                Comprobar.Expect(m.Stone.TriangleCount, Comprobar.InInclusiveRange(30L, 60L));
                Comprobar.Expect(m.Runes.TriangleCount, 6L);
                float[] p = m.Stone.Positions;
                float[] n = m.Stone.Normals;
                for (long i = 0; i < p.Length; i += 9L)
                {
                    // El centro del triángulo y su normal apuntan hacia afuera del eje.
                    double cx = ((double)p[i] + (double)p[i + 3] + (double)p[i + 6]) / 3L;
                    double cz = ((double)p[i + 2] + (double)p[i + 5] + (double)p[i + 8]) / 3L;
                    Comprobar.Expect(cx * (double)n[i] + cz * (double)n[i + 2], Comprobar.GreaterThan(-1e-4));
                }
            });
            Comprobar.Test("la obra que viaja sigue la pose y sus choques también", () =>
            {
                var kind = ColossusKind.Tortuga;
                ColossusPose pose(double yaw, Vector3 at)
                {
                    var up = at.Normalized();
                    var @ref = Vector3.Create(System.Math.Cos(yaw), 0.0, System.Math.Sin(yaw));
                    var fwd = (@ref - (up * @ref.Dot(up)));
                    fwd.Normalize();
                    return new ColossusPose(at, D.Also(up.Cross(fwd), o4_ => { o4_.Normalize(); }), up, fwd);
                }
                var a = pose(0.3, Vector3.Create(0.2, 1.0, 0.1).Normalized() * TitansTestLib._r);
                Vector3 center(ColossusPose p)
                {
                    return p.ToWorld(D.Also(kind.BaseCenter, o5_ => { o5_.Y += ColossusCollider.Skin; }));
                }
                var state = new BuildState();
                var auth = new BuildAuthority(state);
                DartList<double> j(Vector3 v)
                {
                    return DartList<double>.Of(new double[] { v.X, v.Y, v.Z });
                }
                var changes = auth.Handle(new DartMap<string, object>
                {
                    { "k", "fundar_lomo" },
                    { "lomo", kind.EnumName },
                    { "nombre", TitanDeck.BaseName(kind) },
                    { "c", j(center(a)) },
                    { "u", j(a.Up) },
                    { "e", j(a.Right) },
                    { "j", "yo" },
                }, 0.0);
                foreach (var c in changes)
                {
                    state.Apply(c);
                }
                var b = ((BuildBase)(object)state.Bases.Values.Single);
                Comprobar.Expect(b.Carrier, kind.EnumName);
                // Una sola por titán.
                Comprobar.Expect(auth.Handle(new DartMap<string, object>
                {
                    { "k", "fundar_lomo" },
                    { "lomo", kind.EnumName },
                    { "c", j(center(a)) },
                    { "u", j(a.Up) },
                    { "e", j(a.Right) },
                }, 0.0), Comprobar.IsEmpty);
                // Un poste en (2, 3) de la obra.
                var rec = new PieceRecord(id: 99L, @base: b.Id, type: ((PieceDef)(object)Pieces.All.First).Id, x: 2.0, z: 3.0, h: 0.0, yaw: 0.4, author: "yo", born: 0.0);
                state.Pieces[99L] = rec;
                var w0 = b.Frame.ToWorld(2.0, 3.0);
                var body = a.ToLocal(w0);
                // Camina y gira: la pieza queda en el mismo lugar del cuerpo.
                var bp = pose(1.1, Vector3.Create(0.25, 1.0, 0.05).Normalized() * TitansTestLib._r);
                b.Frame.MoveTo(center(bp), bp.Up, bp.Right);
                var w1 = b.Frame.ToWorld(2.0, 3.0);
                Comprobar.Expect((bp.ToLocal(w1) - body).Length, Comprobar.LessThan(1e-2));
                // Los choques armados en el marco local y pasados al mundo son los
                // mismos que armados en el mundo.
                var local = new BuildBase(b.Id, new Vector3(default(Vector3.CtorZero)), Vector3.Create(0.0, 1.0, 0.0), "", carrier: kind.EnumName, east: Vector3.Create(1.0, 0.0, 0.0));
                float[] moved = PieceRecords.CarrySolids(PieceRecords.Solids(local, DartList<PieceRecord>.Of(new PieceRecord[] { rec })), b.Frame);
                float[] direct = PieceRecords.Solids(b, DartList<PieceRecord>.Of(new PieceRecord[] { rec }));
                Comprobar.Expect(moved.Length, direct.Length);
                for (long i = 0; i < moved.Length; i++)
                {
                    Comprobar.Expect((double)moved[i], Comprobar.CloseTo((double)direct[i], 2e-2));
                }
                // JSON: vuelve con su titán y su eje x.
                var again = new BuildState();
                again.LoadJson(state.ToJson());
                var b2 = again.Bases[b.Id];
                Comprobar.Expect(b2.Carrier, kind.EnumName);
                Comprobar.Expect((b2.Frame.East - b.Frame.East).Length, Comprobar.LessThan(1e-4));
                // Vacía no se borra: quitar la única pieza deja la obra.
                var @out = auth.Handle(new DartMap<string, object> { { "k", "desarmar" }, { "i", 99L }, { "j", "yo" } }, 1.0);
                foreach (var c in @out)
                {
                    state.Apply(c);
                }
                Comprobar.Expect(state.Bases.ContainsKey(b.Id), Comprobar.IsTrue);
            });
        });
        Comprobar.Group("Los tres caminan y se ven pronto (colosales.md §11.1)", () =>
        {
            TerrainCostMap map = default;
            long home = default;
            Comprobar.SetUpAll(() =>
            {
                var config = new PlanetConfig(seed: 42L);
                var atlas = AtlasBuilder.Build(config);
                config = config.WithAtlas(atlas);
                map = TerrainCostMap.Build(config, zones: ProtectedZones.FromAtlas(atlas));
                var s = TerrainSampler.StartDirection.Normalized();
                home = (long)map.Continents[map.CellOf(s.X, s.Y, s.Z)];
            });
            void expectPlanet(TerrainCostMap m, long seed, long h)
            {
                var lands = ColossusPlan.Lands(m, seed, h);
                var seas = ColossusPlan.Seas(m, seed);
                var skies = ColossusPlan.Skies(seed, m.PlanetRadius);
                D.Print(($"semilla {seed}: {m.Corridors.Length} corredores · " + $"{D.S(D.Build(new DartList<string>(), l6_ =>
                {
                    foreach ((string Id, ColossusKind Kind, ColossusRoute Route) t in D.Build(new DartList<(string Id, ColossusKind Kind, ColossusRoute Route)>(), l7_ =>
                    {
                        l7_.AddAll(lands);
                        l7_.AddAll(seas);
                        l7_.AddAll(skies);
                    }))
                    {
                        l6_.Add($"{t.Id} {D.Round(t.Route.Length)} u");
                    }
                }))}"));
                // Uno por continente con corredor, salvo el de la tortuga (§12.1).
                var others = D.Build(new DartSet<long>(), l8_ =>
                {
                    l8_.AddAll(m.Corridors.Keys);
                });
                others.Remove(h);
                Comprobar.Expect(lands.Length, Comprobar.GreaterThanOrEqualTo(others.Length - 1));
                Comprobar.Expect(lands.Length, Comprobar.LessThanOrEqualTo(others.Length));
                foreach ((string Id, ColossusKind Kind, ColossusRoute Route) t in lands)
                {
                    Comprobar.Expect(t.Kind.Realm, TitanRealm.Tierra);
                    var p = ((Vector3)(object)t.Route.Points.First);
                    Comprobar.Expect((long)m.Continents[m.CellOf(p.X, p.Y, p.Z)], Comprobar.IsNot(h));
                }
                Comprobar.Expect(seas.Length, ColossusPlan.SeaCount);
                foreach ((string Id, ColossusKind Kind, ColossusRoute Route) t in seas)
                {
                    Comprobar.Expect(t.Kind.Realm, TitanRealm.Mar);
                    foreach (var p in t.Route.Points)
                    {
                        Comprobar.Expect(m.Standable(m.CellOf(p.X, p.Y, p.Z), ColossusGait.Ocean), Comprobar.IsTrue);
                    }
                }
                for (long i = 0; i < seas.Length; i++)
                {
                    for (long j = i + 1; j < seas.Length; j++)
                    {
                        var a = ((Vector3)(object)seas[i].Route.Points.First);
                        var b = ((Vector3)(object)seas[j].Route.Points.First);
                        Comprobar.Expect(TitanCourse.Arc(a, b, m.PlanetRadius), Comprobar.GreaterThan(3000L));
                    }
                }
                Comprobar.Expect(skies.Length, ColossusPlan.SkyCount);
                Comprobar.Expect(D.Build(new DartSet<ColossusKind>(), l9_ =>
                {
                    foreach ((string Id, ColossusKind Kind, ColossusRoute Route) t in skies)
                    {
                        l9_.Add(t.Kind);
                    }
                }).Length, 2L);
                var ids = D.Build(new DartList<string>(), l10_ =>
                {
                    foreach ((string Id, ColossusKind Kind, ColossusRoute Route) t in D.Build(new DartList<(string Id, ColossusKind Kind, ColossusRoute Route)>(), l11_ =>
                    {
                        l11_.AddAll(lands);
                        l11_.AddAll(seas);
                        l11_.AddAll(skies);
                    }))
                    {
                        l10_.Add(t.Id);
                    }
                });
                Comprobar.Expect(ids.ToSet().Length, ids.Length);
            }
            Comprobar.Test("en todo el planeta: tierra por continente, mar y cielo", () =>
            {
                expectPlanet(map, 42L, home);
                // Mismo planeta, mismos titanes.
                var again = ColossusPlan.Lands(map, 42L, home);
                Comprobar.Expect(D.Build(new DartList<string>(), l12_ =>
                {
                    foreach ((string Id, ColossusKind Kind, ColossusRoute Route) t in again)
                    {
                        l12_.Add(t.Id);
                    }
                }), D.Build(new DartList<string>(), l13_ =>
                {
                    foreach ((string Id, ColossusKind Kind, ColossusRoute Route) t in ColossusPlan.Lands(map, 42L, home))
                    {
                        l13_.Add(t.Id);
                    }
                }));
            });
            Comprobar.Test(("el primero de mar sale en el agua honda más cercana al inicio " + "(§11.8.1)"), () =>
            {
                var s = TerrainSampler.StartDirection.Normalized();
                var viewer = s * map.PlanetRadius;
                var seas = ColossusPlan.Seas(map, 42L, viewer);
                Comprobar.Expect(seas.Length, ColossusPlan.SeaCount);
                // El agua honda más cercana, contada igual que el plan.
                long v = map.CellOf(viewer.X, viewer.Y, viewer.Z);
                double near = DartDouble.Infinity;
                for (long c = 0; c < map.CellCount; c += 5L)
                {
                    if (!map.Standable(c, ColossusGait.Ocean))
                    {
                        continue;
                    }
                    near = System.Math.Min(near, map.Distance(c, v));
                }
                var p = ((Vector3)(object)(((string Id, ColossusKind Kind, ColossusRoute Route))(object)seas.First).Route.Points.First);
                double from = map.Distance(map.CellOf(p.X, p.Y, p.Z), v);
                D.Print(($"primero de mar: a {D.Round(from)} u del inicio " + $"(agua honda más cercana a {D.Round(near)} u)"));
                // El agua honda más cercana puede ser un lago cerrado: vale la
                // primera donde se puede nadar, y debe quedar al alcance del «que lo
                // vea pronto» (12 km, §12.4) para que venga hacia la costa.
                Comprobar.Expect(from, Comprobar.GreaterThanOrEqualTo(near - map.CellSize));
                Comprobar.Expect(from, Comprobar.LessThan(12000L));
                // Los otros dos siguen lejos de él.
                foreach ((string Id, ColossusKind Kind, ColossusRoute Route) t in seas.Skip(1L))
                {
                    Comprobar.Expect(TitanCourse.Arc(p, ((Vector3)(object)t.Route.Points.First), map.PlanetRadius), Comprobar.GreaterThan(3000L));
                }
            });
            Comprobar.Test("cuatro semillas más: titanes en todo el planeta", () =>
            {
                foreach (long seed in DartList<long>.Of(new long[] { 1L, 2L, 99L, 1234L }))
                {
                    var config = new PlanetConfig(seed: seed);
                    var atlas = AtlasBuilder.Build(config);
                    config = config.WithAtlas(atlas);
                    var m = TerrainCostMap.Build(config, zones: ProtectedZones.FromAtlas(atlas));
                    var s = TerrainSampler.StartDirection.Normalized();
                    expectPlanet(m, seed, (long)m.Continents[m.CellOf(s.X, s.Y, s.Z)]);
                }
            });
            Comprobar.Test("ir hacia donde miras termina caminable cerca del punto", () =>
            {
                var s = TerrainSampler.StartDirection.Normalized();
                var gait = ColossusGait.Land(ColossusKind.Tortuga.Height);
                long tried = 0;
                long found = 0;
                for (long a = 0; a < 8; a++)
                {
                    var aim = Vector3.Create(System.Math.Cos(a * 0.8), 0.2, System.Math.Sin(a * 0.8));
                    var target = TitanCourse.AimTarget(s, aim, map.PlanetRadius);
                    if (target is null)
                    {
                        continue;
                    }
                    tried++;
                    var route = ColossusPlan.Toward(map, s, target, 42L, gait);
                    if (route is null)
                    {
                        continue;
                    }
                    found++;
                    var end = ((Vector3)(object)route.Points.Last);
                    Comprobar.Expect(TitanCourse.Arc(end, target, map.PlanetRadius), Comprobar.LessThan(TitanCourse.AimSlack + map.CellSize * 2L));
                    long c = map.CellOf(end.X, end.Y, end.Z);
                    Comprobar.Expect(map.Standable(c, gait), Comprobar.IsTrue);
                }
                Comprobar.Expect(tried, 8L);
                Comprobar.Expect(found, Comprobar.GreaterThan(0L));
            });
            Comprobar.Test("el isolate de tramos arma ir y acercarse", async () =>
            {
                var worker = await ColossusPlanWorker.Start(map);
                var s = TerrainSampler.StartDirection.Normalized();
                var gait = ColossusGait.Land(ColossusKind.Tortuga.Height);
                var target = TitanCourse.AimTarget(s, Vector3.Create(1.0, 0.0, 0.0), TitansTestLib._r);
                var a = await worker.Toward(s, target, 42L, gait);
                var b = ColossusPlan.Toward(map, s, target, 42L, gait);
                Comprobar.Expect((a is { } t14_ ? ((long?)t14_.Points.Length) : default(long?)), (b is { } t15_ ? ((long?)t15_.Points.Length) : default(long?)));
                var far = TitanCourse.AimTarget(s, Vector3.Create(0.0, 0.0, 1.0), TitansTestLib._r, distance: 6000.0);
                var c = await worker.Approach(far, s, 42L, gait);
                var d = ColossusPlan.Approach(map, far, s, 42L, gait);
                Comprobar.Expect((c is { } t16_ ? ((long?)t16_.Points.Length) : default(long?)), (d is { } t17_ ? ((long?)t17_.Points.Length) : default(long?)));
                worker.Dispose();
            });
        });
    }
}
