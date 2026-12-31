// Traducido de test/features/villages/settlements_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Villages;
using Building = global::Worldloom.Features.Villages.Domain.Building;

public static partial class SettlementsTestLib
{

    /// <summary>`aldeas_y_liga.md` §14: asentamientos al azar, razas, ruinas y vida.</summary>
    public static void MainOf()
    {
        PlanetConfig config = default;
        VillageWorld world = default;
        long planMs = default;
        PlanetConfig planet(long seed)
        {
            var bare = new PlanetConfig(seed: seed);
            return bare.WithAtlas(AtlasBuilder.Build(bare));
        }
        Comprobar.SetUpAll(() =>
        {
            config = planet(42L);
            var sw = new DartStopwatch();
            sw.Start();
            world = VillagePlanner.Build(config);
            planMs = sw.ElapsedMilliseconds;
            var kinds = new DartMap<VillageKind, long>();
            foreach (var v in world.Villages)
            {
                kinds[v.Kind] = (kinds.Get(v.Kind) ?? 0) + 1;
            }
            D.Print(($"asentamientos: {planMs} ms, {D.S(kinds)}, razas: " + $"{D.S(D.Build(new DartList<string>(), l1_ =>
            {
                foreach (var f in world.Roster.All)
                {
                    l1_.Add($"{f.Name} ({f.Fate.EnumName})");
                }
            }))}"));
        });
        IEnumerable<Village> scattered()
        {
            return world.Villages.Where((Village v) => (v.Kind == VillageKind.Hamlet) || (v.Kind == VillageKind.Town) || (v.Kind == VillageKind.Metropolis));
        }
        Comprobar.Test("razas: 1–2 extintas, ≥ 4 vivas, Llaneros vivos y 2–3 raras", () =>
        {
            foreach (long seed in DartList<long>.Of(new long[] { 42L, 7L, 1234L, 99L, 2026L, 5L }))
            {
                var r = FolkRoster.Of(seed);
                Comprobar.Expect(r.Extinct.Length, Comprobar.InInclusiveRange(1L, 2L), reason: $"semilla {seed}");
                Comprobar.Expect(r.Living.Length, Comprobar.GreaterThanOrEqualTo(4L));
                Comprobar.Expect(r.Rare.Length, Comprobar.InInclusiveRange(2L, 3L));
                Comprobar.Expect(r[0L].Name, "Llaneros");
                Comprobar.Expect(r[0L].Alive, Comprobar.IsTrue);
                Comprobar.Expect(D.Build(new DartSet<string>(), l2_ =>
                {
                    foreach (var f in r.All)
                    {
                        l2_.Add(f.Name);
                    }
                }).Length, r.All.Length, reason: "nombres repetidos");
                foreach (var f in r.All)
                {
                    Comprobar.Expect(f.Height, Comprobar.InInclusiveRange(0.78, 1.3));
                    Comprobar.Expect(f.Girth, Comprobar.InInclusiveRange(0.8, 1.3));
                }
            }
            // Alguna semilla deja extinta a una de las cinco de siempre.
            bool someBaseGone = D.Build(new DartList<FolkRoster>(), l3_ =>
            {
                for (long s = 0; s < 40; s++)
                {
                    l3_.Add(FolkRoster.Of(s));
                }
            }).Any((FolkRoster r) => r.Extinct.Any((Folk f) => f.Base));
            Comprobar.Expect(someBaseGone, Comprobar.IsTrue);
        });
        Comprobar.Test("determinista: misma semilla, mismos lugares, razas y crónicas", () =>
        {
            var again = VillagePlanner.Build(config);
            Comprobar.Expect(again.Villages.Length, world.Villages.Length);
            for (long i = 0; i < world.Villages.Length; i++)
            {
                var a = world.Villages[i];
                var b = again.Villages[i];
                Comprobar.Expect(b.Name, a.Name);
                Comprobar.Expect(b.Kind, a.Kind);
                Comprobar.Expect(b.Folk, a.Folk);
                Comprobar.Expect(b.Rumors, a.Rumors);
                Comprobar.Expect(b.People.Map((System.Func<Villager, string>)((Villager p) => p.Name)).ToList(), a.People.Map((System.Func<Villager, string>)((Villager p) => p.Name)).ToList());
            }
            Comprobar.Expect(D.Build(new DartList<DartList<string>>(), l4_ =>
            {
                foreach (var c in again.Chronicles)
                {
                    l4_.Add(c.Chapters);
                }
            }), D.Build(new DartList<DartList<string>>(), l5_ =>
            {
                foreach (var c in world.Chronicles)
                {
                    l5_.Add(c.Chapters);
                }
            }));
        });
        Comprobar.Test("otra semilla: el mismo sitio puede quedar vacío", () =>
        {
            var other = VillagePlanner.Build(planet(7L));
            var here = D.Build(new DartSet<string>(), l6_ =>
            {
                foreach (var v in scattered())
                {
                    l6_.Add(D.ToStringAsFixed(v.X, 5L));
                }
            });
            var there = D.Build(new DartSet<string>(), l7_ =>
            {
                foreach (var v in other.Villages)
                {
                    if ((v.Kind == VillageKind.Hamlet) || (v.Kind == VillageKind.Town))
                    {
                        l7_.Add(D.ToStringAsFixed(v.X, 5L));
                    }
                }
            });
            Comprobar.Expect(here.Difference(there), Comprobar.IsNotEmpty);
        });
        Comprobar.Test("hay caseríos y pueblos, ≤ 3 ciudades nuevas, separados", () =>
        {
            var list = scattered().ToList();
            Comprobar.Expect(list.Where((Village v) => v.Kind == VillageKind.Hamlet).Length, Comprobar.GreaterThanOrEqualTo(10L));
            Comprobar.Expect(list.Where((Village v) => v.Kind == VillageKind.Town).Length, Comprobar.GreaterThanOrEqualTo(5L));
            Comprobar.Expect(list.Where((Village v) => v.Kind == VillageKind.Metropolis).Length, Comprobar.LessThanOrEqualTo(VillagePlanner.MaxCities));
            Comprobar.Expect(list.Length, Comprobar.LessThanOrEqualTo(VillagePlanner.MaxScattered + 3));
            var all = world.Villages.Where((Village v) => (v.Kind != VillageKind.Camp) && (v.People.Length != 1)).ToList();
            // El ermitaño (§14.3) vive a propósito junto a su ciudad muerta.
            foreach (var v in list.Where((Village v2) => v2.People.Length != 1))
            {
                foreach (var o in all)
                {
                    if (D.Identical(v, o))
                    {
                        continue;
                    }
                    Comprobar.Expect(config.Atlas.Distance(v.Direction, o.Direction), Comprobar.GreaterThanOrEqualTo(VillagePlanner.ScatterSpacing - 1L));
                }
            }
            // Casi todos los pueblos tienen torre (en laderas puede no caber).
            var towns = list.Where((Village v) => v.Kind == VillageKind.Town).ToList();
            var withTower = towns.Where((Village v) => v.Buildings.Any((Building b) => b.Kind == BuildingKind.Tower));
            Comprobar.Expect(withTower.Length, Comprobar.GreaterThanOrEqualTo(towns.Length * 0.8));
            // Cada uno con gente, casas y el tamaño de su clase.
            foreach (var v in list)
            {
                Comprobar.Expect(v.People, Comprobar.IsNotEmpty);
                long houses = v.Buildings.Where((Building b) => b.Kind == BuildingKind.House).Length;
                if (v.Kind == VillageKind.Town)
                {
                    Comprobar.Expect(v.People.Any((Villager p) => p.Night), Comprobar.IsTrue, reason: "sereno");
                }
                if ((v.Kind == VillageKind.Hamlet) && v.People.Length > 1)
                {
                    Comprobar.Expect(houses, Comprobar.InInclusiveRange(1L, 6L));
                }
            }
        });
        Comprobar.Test("nadie vive donde su raza se extinguió; cada extinta deja ruinas", () =>
        {
            var roster = world.Roster;
            foreach (var v in world.Villages.Where((Village v2) => v2.Inhabited))
            {
                if ((v.People.Length == 1) && (v.Kind == VillageKind.Hamlet))
                {
                    continue;
                }
                Comprobar.Expect(roster[v.Folk].Alive, Comprobar.IsTrue, reason: v.Name);
                foreach (var p in v.People)
                {
                    if (p.Folk >= 0)
                    {
                        Comprobar.Expect(roster[p.Folk].Alive, Comprobar.IsTrue);
                    }
                }
            }
            foreach (var f in roster.Extinct)
            {
                var ruins = world.Villages.Where((Village v) => (v.Kind == VillageKind.Ruin) && (v.Folk == f.Id)).ToList();
                Comprobar.Expect(ruins, Comprobar.IsNotEmpty, reason: $"sin ruinas de los {f.Name}");
                var dead = ((Village)(object)ruins.First);
                Comprobar.Expect(dead.Name, world.Chronicles[f.Id].City);
                Comprobar.Expect(dead.People, Comprobar.IsEmpty);
                Comprobar.Expect(dead.Buildings.Where((Building b) => b.Kind == BuildingKind.Stele).Length, 3L);
                Comprobar.Expect(dead.Buildings.Any((Building b) => b.Kind == BuildingKind.Tower), Comprobar.IsTrue);
                Comprobar.Expect(world.Chronicles[f.Id].Chapters, Comprobar.HasLength(4L));
                Comprobar.Expect(world.Chronicles[f.Id].Fell, Comprobar.IsNotNull);
            }
        });
        Comprobar.Test("casas en ladera: zócalo hundido y escalones (§14.11)", () =>
        {
            long stepped = 0;
            foreach (var v in world.Villages)
            {
                // Las casas de piezas se asientan como un plano del jugador (§16.1,
                // `folk_house_test.dart`): su escalera de entrada cuenta aquí.
                var pieceBuilt = D.Build(new DartMap<long, FolkPlan>(), l8_ =>
                {
                    foreach (var p in v.Plans)
                    {
                        if (p.House is not null)
                        {
                            l8_[p.Building] = p;
                        }
                    }
                });
                foreach (var it9_ in v.Buildings.Indexed)
                {
                    long i = it9_.Item1;
                    var b = it9_.Item2;
                    if (b.Kind != BuildingKind.House)
                    {
                        continue;
                    }
                    if (pieceBuilt[i] is var s10_ && s10_ is { } t11_ && t11_ is var plan)
                    {
                        if (plan.Pieces.Any(((double H, string Type, double X, double Yaw, double Z) x) => ((x.Type == "escalera") || (x.Type == PlanSeat.StoneStep)) && x.H < 0L))
                        {
                            stepped++;
                        }
                        continue;
                    }
                    Comprobar.Expect(b.Door, Comprobar.LessThanOrEqualTo(b.Floor + 1e-9));
                    Comprobar.Expect(b.Floor - b.Base, Comprobar.GreaterThanOrEqualTo(0.35 * v.Scale - 1e-9));
                    var s = b.ScaledDown(v.Scale);
                    Comprobar.Expect(s.Door, Comprobar.LessThanOrEqualTo(s.Floor + 1e-9));
                    if (b.Floor - b.Door >= 0.05 * v.Scale)
                    {
                        stepped++;
                    }
                }
            }
            // En el mundo de prueba hay casas en ladera con escalones.
            Comprobar.Expect(stepped, Comprobar.GreaterThan(10L));
        });
        Comprobar.Test("la malla sale en trozos que suman lo mismo (§14.6)", () =>
        {
            var b = new VillageMeshBuilder(config.Radius);
            var city = scattered().FirstWhere((Village v) => v.Kind == VillageKind.Metropolis);
            var whole = b.Build(city);
            var parts = b.BuildParts(city);
            Comprobar.Expect(parts.Length, Comprobar.GreaterThan(2L));
            Comprobar.Expect(parts.Fold(0L, (long n, VillageMeshes p) => n + p.Solid.VertexCount), whole.Solid.VertexCount);
            Comprobar.Expect(parts.Fold(0L, (long n, VillageMeshes p) => n + p.Windows.VertexCount), whole.Windows.VertexCount);
            foreach (var p in parts)
            {
                // Un trozo: ≤ 4000 vértices más el último edificio.
                Comprobar.Expect(p.Solid.VertexCount, Comprobar.LessThan(6000L));
            }
        });
        Comprobar.Test("claro sin árboles y borde libre para F12 (§14.9, §14.10)", () =>
        {
            foreach (var v in scattered())
            {
                double cr = v.ClearRadius;
                foreach (var b in v.Buildings)
                {
                    double reach = Vector2.Create(b.U, b.V).Length;
                    // Toda casa queda dentro del claro con ≥ 8 u de margen.
                    Comprobar.Expect(cr, Comprobar.GreaterThanOrEqualTo(reach + Village.ClearMargin - 1e-6));
                    Comprobar.Expect(v.ClearOf(b.U, b.V, 0.0), Comprobar.IsFalse);
                }
                // Pasando el borde, sin muros ni calles cerca, en algún lado.
                double edge = cr - Village.ClearMargin;
                bool some = false;
                for (long t = 0; t < 16 && (!some); t++)
                {
                    double a = (t * System.Math.PI) / 8L;
                    some = v.ClearOf((edge + 4L) * System.Math.Cos(a), (edge + 4L) * System.Math.Sin(a), 3.0);
                }
                Comprobar.Expect(some, Comprobar.IsTrue, reason: v.Name);
            }
        });
        Comprobar.Test("las calles van a ras del suelo, también en ladera (§19.6)", () =>
        {
            var ground = new TerrainSampler(config);
            long seen = 0;
            foreach (var v in scattered())
            {
                if (v.Streets.IsEmpty) continue;
                var road = new FolkStreets(v);
                foreach (var l in v.Streets)
                {
                    for (var i = 0; i + 5 < l.Length; i += 9)
                    {
                        double du = l[i + 3] - l[i], dv = l[i + 4] - l[i + 1], len = System.Math.Sqrt(du * du + dv * dv);
                        foreach (var e in new[] { -0.7, 0.0, 0.7 })
                        {
                            double u = l[i] - dv / len * v.StreetWidth / 2 * e, w = l[i + 1] + du / len * v.StreetWidth / 2 * e;
                            var d = v.At(u, w, config.Radius);
                            double gap = road.At(u, w).H - ground.Elevation(d.X, d.Y, d.Z) * config.MaxElevation;
                            seen++;
                            if (gap < -0.15 || gap > 0.45) throw new System.Exception($"{v.Name}: la calle queda a {gap:0.00} u del suelo");
                        }
                    }
                }
            }
            Comprobar.Expect(seen, Comprobar.GreaterThan(500L));
        });
        Comprobar.Test("escala y trazado (§14.10): calles, muralla, huerta, a la medida", () =>
        {
            var cities = scattered().Where((Village v) => v.Kind == VillageKind.Metropolis).ToList();
            Comprobar.Expect(cities, Comprobar.IsNotEmpty);
            foreach (var c in cities)
            {
                Comprobar.Expect(c.Scale, VillageScale.K);
                Comprobar.Expect(c.Streets.Length, 6L);
                Comprobar.Expect(c.Buildings.Where((Building b) => b.Kind == BuildingKind.House).Length, Comprobar.GreaterThanOrEqualTo(25L));
                Comprobar.Expect(c.Buildings.Where((Building b) => b.Kind == BuildingKind.Wall).Length, Comprobar.GreaterThanOrEqualTo(12L));
            }
            var towns = scattered().Where((Village v) => v.Kind == VillageKind.Town);
            foreach (var t in towns)
            {
                Comprobar.Expect(t.Streets, Comprobar.HasLength(1L));
                Comprobar.Expect(t.StreetWidth, Comprobar.GreaterThan(1.5));
            }
            var hamlets = scattered().Where((Village v) => (v.Kind == VillageKind.Hamlet) && v.People.Length > 1).ToList();
            var withGarden = hamlets.Where((Village v) => v.Buildings.Any((Building b) => b.Kind == BuildingKind.Garden));
            Comprobar.Expect(withGarden.Length, Comprobar.GreaterThanOrEqualTo(hamlets.Length * 0.8));
            // Casas a la medida del viajero de 0,49 u: pared ≥ 1 u (puerta al
            // 62 %, más alta que él).
            foreach (var v in scattered())
            {
                foreach (var b in v.Buildings.Where((Building b2) => b2.Kind == BuildingKind.House))
                {
                    Comprobar.Expect(b.Height * 0.62, Comprobar.GreaterThan(0.49), reason: v.Name);
                }
            }
        });
        Comprobar.Test("las raras viven solo en caseríos", () =>
        {
            foreach (var v in world.Villages.Where((Village v2) => v2.Inhabited))
            {
                if (world.Roster[v.Folk].Fate == FolkFate.Rare)
                {
                    Comprobar.Expect(v.Kind, VillageKind.Hamlet, reason: v.Name);
                }
            }
        });
        Comprobar.Test("rutina: el sereno sale de noche y el trabajador trabaja", () =>
        {
            var town = scattered().FirstWhere((Village v) => v.People.Any((Villager p) => p.Night));
            var watch = town.People.FirstWhere((Villager p) => p.Night);
            var pose = new VillagerPose();
            const double sph = 30.0;
            Routine.Pose(watch, 2.0, sph, pose);
            // las 2 de la mañana
            Comprobar.Expect(pose.Visible, Comprobar.IsTrue);
            Comprobar.Expect(pose.Moving, Comprobar.IsTrue, reason: "da vueltas a la plaza");
            Routine.Pose(watch, 13.0, sph, pose);
            // a mediodía duerme
            // En su casa de piezas se lo ve adentro (§16.6).
            Comprobar.Expect(pose.Visible, watch.Indoors);
            Comprobar.Expect(pose.U, Comprobar.CloseTo(watch.Home.X, 1e-4));
            var worker = town.People.FirstWhere((Villager p) => (p.Role == VillagerRole.Neighbor) && (!p.Night));
            Routine.Pose(worker, 15.0, sph, pose);
            Comprobar.Expect(pose.Working, Comprobar.IsTrue);
            Routine.Pose(worker, 19.5, sph, pose);
            Comprobar.Expect(pose.Working, Comprobar.IsFalse);
        });
        Comprobar.Test("charla: no repite seguido y los rumores nombran lugares reales", () =>
        {
            var v = scattered().FirstWhere((Village v2) => v2.Rumors.IsNotEmpty);
            var p = ((Villager)(object)v.People.First);
            var lines = VillageChatter.Lines(v, p, world.Roster[v.Folk], 10.0);
            Comprobar.Expect(lines.Length, Comprobar.GreaterThanOrEqualTo(3L));
            string last = default;
            for (long salt = 0; salt < 30; salt++)
            {
                var l = VillageChatter.Pick(lines, salt * 7, last);
                Comprobar.Expect(l, Comprobar.IsNot(last));
                last = l;
            }
            var kinds = D.Build(new DartSet<string>(), l12_ =>
            {
                foreach (var o in world.Villages)
                {
                    l12_.Add(o.KindWithArticle);
                }
            });
            long named = 0;
            foreach (var o in world.Villages.Where((Village o2) => o2.Inhabited))
            {
                foreach (var r in o.Rumors)
                {
                    if (DartString.StartsWith(r, "Hay "))
                    {
                        Comprobar.Expect(kinds.Any((string k) => DartString.StartsWith(r, $"Hay {k}")), Comprobar.IsTrue, reason: r);
                        named++;
                    }
                    else if (DartString.StartsWith(r, "Dicen que los "))
                    {
                        var name = ((string)(object)DartString.Split(DartString.Substring(r, 14L), " ").First);
                        Comprobar.Expect(world.Roster.Extinct.Map((System.Func<Folk, string>)((Folk f) => f.Name)), Comprobar.Contains(name));
                    }
                }
            }
            Comprobar.Expect(named, Comprobar.GreaterThan(10L));
        });
        Comprobar.Test("mallas: ruinas, torres y humo con caras bien orientadas", () =>
        {
            var ruin = world.Villages.FirstWhere((Village v) => v.Kind == VillageKind.Ruin);
            var town = scattered().FirstWhere((Village v) => v.Kind == VillageKind.Town);
            foreach (var v in DartList<Village>.Of(new Village[] { ruin, town }))
            {
                var m = new VillageMeshBuilder(config.Radius).Build(v);
                Comprobar.Expect(m.Solid.TriangleCount, Comprobar.GreaterThan(50L));
                SettlementsTestLib._windingMatches(m.Solid, maxBad: 0.08);
            }
            var puff = SmokeMesh.Puff();
            Comprobar.Expect(puff.TriangleCount, 20L);
            SettlementsTestLib._windingMatches(puff, maxBad: 0.0);
            Comprobar.Expect(SmokeMesh.Light().TriangleCount, 8L);
        });
        Comprobar.Test("progreso: visitados y crónica van y vuelven, y lee lo viejo", () =>
        {
            var p = new VillageProgress();
            p.Visited.AddAll(DartList<long>.Of(new long[] { 3L, 9L }));
            p.Lore.Add("estela:120:1");
            var back = VillageProgress.FromJson(D.AsMap<string, object>(D.JsonDecode(D.JsonEncode(p.ToJson()))));
            Comprobar.Expect(back.Visited, DartSet<long>.Of(new long[] { 3L, 9L }));
            Comprobar.Expect(back.Lore, DartSet<string>.Of(new string[] { "estela:120:1" }));
            var old = VillageProgress.FromJson(new DartMap<string, object> { { "insignias", DartList<long>.Of(new long[] { 1L }) } });
            Comprobar.Expect(old.Visited, Comprobar.IsEmpty);
            Comprobar.Expect(old.Lore, Comprobar.IsEmpty);
            Comprobar.Expect(old.Badges, DartSet<long>.Of(new long[] { 1L }));
        });
        Comprobar.Test("armar todo tarda < 2 s", () => { Comprobar.Expect(planMs, Comprobar.LessThan(2000L)); });
    }

    /// <summary>
    /// El orden de los vértices de cada cara coincide con su normal (si no,
    /// el motor la descarta y se ve por dentro).
    /// </summary>
    public static void _windingMatches(VillageMesh m, double maxBad)
    {
        float[] p = m.Positions;
        uint[] idx = m.Indices;
        long bad = 0;
        Vector3 at(long i)
        {
            return Vector3.Create((double)p[i * 3], (double)p[i * 3 + 1], (double)p[i * 3 + 2]);
        }
        float[] n = m.Normals;
        for (long t = 0; t < idx.Length; t += 3L)
        {
            var a = at((long)idx[t]);
            var b = at((long)idx[t + 1]);
            var d = at((long)idx[t + 2]);
            var geo = (b - a).Cross(d - a);
            var stored = Vector3.Create((double)n[(long)idx[t] * 3], (double)n[(long)idx[t] * 3 + 1], (double)n[(long)idx[t] * 3 + 2]);
            if (geo.Dot(stored) < 0L)
            {
                bad++;
            }
        }
        Comprobar.Expect(bad / ((double)idx.Length / 3), Comprobar.LessThanOrEqualTo(maxBad));
        Comprobar.Expect(p, Comprobar.IsA<float[]>());
    }
}
