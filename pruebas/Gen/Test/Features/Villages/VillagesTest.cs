// Traducido de test/features/villages/villages_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Villages;
using Building = global::Worldloom.Features.Villages.Domain.Building;
using Inventory = global::Worldloom.Features.Inventory.Domain.Inventory;

public static partial class VillagesTestLib
{

    /// <summary>`aldeas_y_liga.md` §13.</summary>
    public static void MainOf()
    {
        var bare = new PlanetConfig(seed: 42L);
        PlanetConfig config = default;
        VillageWorld world = default;
        TerrainSampler sampler = default;
        Comprobar.SetUpAll(() =>
        {
            config = bare.WithAtlas(AtlasBuilder.Build(bare));
            sampler = new TerrainSampler(config);
            var sw = new DartStopwatch();
            sw.Start();
            world = VillagePlanner.Build(config);
            D.Print(($"aldeas: {sw.ElapsedMilliseconds} ms, " + $"{world.Villages.Where((Village v) => v.Kind == VillageKind.Village).Length} " + $"aldeas, {world.Villages.Where((Village v) => v.Kind == VillageKind.Camp).Length} " + "campamentos, " + $"{world.Villages.Fold(0L, (long n, Village v) => n + v.Buildings.Length)} edificios, " + $"{world.Villages.Fold(0L, (long n, Village v) => n + v.People.Length)} aldeanos"));
        });
        IEnumerable<Village> towns()
        {
            return world.Villages.Where((Village v) => v.Kind != VillageKind.Camp);
        }
        Comprobar.Test("determinista: misma semilla, mismas aldeas, gente y equipos", () =>
        {
            var again = VillagePlanner.Build(config);
            Comprobar.Expect(again.Villages.Length, world.Villages.Length);
            for (long i = 0; i < world.Villages.Length; i++)
            {
                var a = world.Villages[i];
                var b = again.Villages[i];
                Comprobar.Expect(b.Name, a.Name);
                Comprobar.Expect(b.Buildings.Length, a.Buildings.Length);
                Comprobar.Expect(D.Build(new DartList<string>(), l1_ =>
                {
                    foreach (var p in b.People)
                    {
                        l1_.Add($"{p.Name}{D.S(p.Team)}");
                    }
                }), D.Build(new DartList<string>(), l2_ =>
                {
                    foreach (var p in a.People)
                    {
                        l2_.Add($"{p.Name}{D.S(p.Team)}");
                    }
                }));
            }
            Comprobar.Expect(D.Build(new DartList<string>(), l3_ =>
            {
                foreach (var m in again.League.Masters)
                {
                    l3_.Add(m.Title);
                }
            }), D.Build(new DartList<string>(), l4_ =>
            {
                foreach (var m in world.League.Masters)
                {
                    l4_.Add(m.Title);
                }
            }));
        });
        Comprobar.Test("una o dos aldeas por continente con tierra, una ciudad", () =>
        {
            var cities = world.Villages.Where((Village v) => v.Kind == VillageKind.City);
            Comprobar.Expect(cities.Length, 1L);
            var perContinent = new DartMap<long, long>();
            foreach (var v in world.Villages.Where((Village v2) => v2.Kind == VillageKind.Village))
            {
                perContinent[v.ContinentId] = (perContinent.Get(v.ContinentId) ?? 0) + 1;
            }
            foreach (long n in perContinent.Values)
            {
                Comprobar.Expect(n, Comprobar.InInclusiveRange(1L, 2L));
            }
            var plates = config.Atlas.Continents.Plates;
            var landWithVillage = perContinent.Keys.Where((long c) => plates[c].Character != ContinentCharacter.OpenSea);
            Comprobar.Expect(landWithVillage.Length, Comprobar.GreaterThanOrEqualTo(6L));
            // Separadas (las de la liga; las al azar, §14.2, tienen su prueba).
            var list = world.Villages.Where((Village v) => v.LeagueSite).ToList();
            for (long i = 0; i < list.Length; i++)
            {
                for (long j = i + 1; j < list.Length; j++)
                {
                    Comprobar.Expect(config.Atlas.Distance(list[i].Direction, list[j].Direction), Comprobar.GreaterThanOrEqualTo(VillagePlanner.Spacing - 1L));
                }
            }
        });
        Comprobar.Test("8 maestros en aldeas distintas, niveles de 8 a 40", () =>
        {
            var m = world.League.Masters;
            Comprobar.Expect(m.Length, 8L);
            Comprobar.Expect(D.Build(new DartSet<long>(), l5_ =>
            {
                foreach (var x in m)
                {
                    l5_.Add(x.VillageId);
                }
            }).Length, 8L);
            Comprobar.Expect(D.Build(new DartSet<string>(), l6_ =>
            {
                foreach (var x in m)
                {
                    l6_.Add(x.Element);
                }
            }).Length, 8L);
            Comprobar.Expect(((LeagueMember)(object)m.First).Level, 8L);
            Comprobar.Expect(((LeagueMember)(object)m.Last).Level, 40L);
            var continents = D.Build(new DartSet<long>(), l7_ =>
            {
                foreach (var x in m)
                {
                    l7_.Add(world.Village(x.VillageId).ContinentId);
                }
            });
            Comprobar.Expect(continents.Length, Comprobar.GreaterThanOrEqualTo(System.Math.Min((double)8L, (double)9L)));
            foreach (var x in m)
            {
                Comprobar.Expect(world.Village(x.VillageId).Kind, VillageKind.Village);
                Comprobar.Expect(x.Team.Length, 3L);
                var v = world.Village(x.VillageId);
                Comprobar.Expect(v.People.Any((Villager p) => p.Id == x.VillagerId), Comprobar.IsTrue);
            }
            Comprobar.Expect(world.League.Council.Length, 4L);
            Comprobar.Expect(world.League.Champion.Level, Comprobar.GreaterThan(50L));
            // El consejo y el campeón esperan en el estadio de la ciudad.
            var city = world.Village(world.League.CityId);
            foreach (var c in D.Build(new DartList<LeagueMember>(), l8_ =>
            {
                l8_.AddAll(world.League.Council);
                l8_.Add(world.League.Champion);
            }))
            {
                Comprobar.Expect(city.People.Any((Villager p) => p.Id == c.VillagerId), Comprobar.IsTrue);
            }
        });
        Comprobar.Test("casas en seco, sin pendiente y con zócalo hasta el suelo", () =>
        {
            double r = config.Radius;
            double g(Vector3 d)
            {
                return sampler.Elevation(d.X, d.Y, d.Z) * config.MaxElevation;
            }
            long count = 0;
            foreach (var v in towns())
            {
                Comprobar.Expect(v.Buildings.Length, ((Matcher)(v.Kind switch
                {
                    var c9_ when c9_ == VillageKind.City => Comprobar.GreaterThanOrEqualTo(20L),
                    var c10_ when c10_ == VillageKind.Village => Comprobar.GreaterThanOrEqualTo(5L),
                    _ => Comprobar.GreaterThanOrEqualTo(1L),
                })));
                foreach (var b in v.Buildings)
                {
                    if (b.Kind == BuildingKind.Stadium)
                    {
                        continue;
                    }
                    double cy = System.Math.Cos(b.Yaw);
                    double sy = System.Math.Sin(b.Yaw);
                    foreach (var it12_ in DartList<(double, double)>.Unmodifiable(new (double, double)[]
                    {
                        (-1.0, -1.0),
                        (1.0, -1.0),
                        (1.0, 1.0),
                        (-1.0, 1.0),
                    }))
                    {
                        double a = it12_.Item1;
                        double w = it12_.Item2;
                        double lu = (a * b.Depth) / 2L;
                        double lv = (w * b.Width) / 2L;
                        var d = v.At(b.U + lu * cy - lv * sy, b.V + lu * sy + lv * cy, r);
                        double h = g(d);
                        Comprobar.Expect(h, Comprobar.GreaterThan(0.5), reason: "casa en el agua");
                        Comprobar.Expect(b.Base, Comprobar.LessThanOrEqualTo(h), reason: "el zócalo flota");
                        Comprobar.Expect(b.Floor, Comprobar.GreaterThanOrEqualTo(h - 1e-6));
                    }
                    // Zócalo 0,3 bajo el suelo y piso 0,05 sobre él, × la escala
                    // (§14.10, §14.11). La
                    // muralla y sus torres aceptan más pendiente (0,6).
                    bool steep = (b.Kind == BuildingKind.Wall) || (b.Kind == BuildingKind.Tower);
                    Comprobar.Expect((b.Floor - b.Base - 0.35 * v.Scale) / System.Math.Sqrt(b.Width * b.Width + b.Depth * b.Depth), Comprobar.LessThanOrEqualTo((steep ? 0.6 : VillagePlanner.MaxSlope) + 1e-6));
                    count++;
                }
            }
            Comprobar.Expect(count, Comprobar.GreaterThan(100L));
        });
        Comprobar.Test("mallas: ≤ 2 por aldea, caras hacia afuera", () =>
        {
            var builder = new VillageMeshBuilder(config.Radius);
            var city = world.Village(world.League.CityId);
            var sample = D.Build(new DartList<Village>(), l13_ =>
            {
                l13_.Add(city);
                l13_.AddAll(towns().Take(4L));
            });
            foreach (var v in sample)
            {
                var m = builder.Build(v);
                Comprobar.Expect(m.Solid.TriangleCount, Comprobar.GreaterThan(100L));
                Comprobar.Expect(m.Windows.TriangleCount, Comprobar.GreaterThan(0L));
                foreach (var mesh in DartList<VillageMesh>.Of(new VillageMesh[] { m.Solid, m.Windows }))
                {
                    float[] p = mesh.Positions;
                    float[] n = mesh.Normals;
                    uint[] idx = mesh.Indices;
                    for (long t = 0; t < idx.Length; t += 3L)
                    {
                        Vector3 at(long i)
                        {
                            return Vector3.Create((double)p[i * 3], (double)p[i * 3 + 1], (double)p[i * 3 + 2]);
                        }
                        var a = at((long)idx[t]);
                        var b = at((long)idx[t + 1]);
                        var c = at((long)idx[t + 2]);
                        var face = (b - a).Cross(c - a);
                        long i0 = (long)idx[t];
                        var normal = Vector3.Create((double)n[i0 * 3], (double)n[i0 * 3 + 1], (double)n[i0 * 3 + 2]);
                        Comprobar.Expect(face.Dot(normal), Comprobar.GreaterThan(0L));
                    }
                }
            }
            var (body, head) = PersonMesh.Build();
            Comprobar.Expect(body.TriangleCount + head.TriangleCount, Comprobar.LessThan(400L));
        });
        Comprobar.Test("rutina: de día en el trabajo, a la noche en su casa", () =>
        {
            var v = towns().FirstWhere((Village v2) => v2.People.Length > 4);
            var pose = new VillagerPose();
            // El sereno vive de noche (§14.4): tiene su prueba.
            foreach (var p in v.People.Where((Villager p2) => (p2.Role != VillagerRole.Master) && (!p2.Night)))
            {
                Routine.Pose(p, 12L + p.Shift, 60.0, pose, pace: Routine.Speed * v.Scale);
                Comprobar.Expect(pose.Visible, Comprobar.IsTrue);
                Comprobar.Expect(pose.Moving, Comprobar.IsFalse);
                Comprobar.Expect(pose.U, Comprobar.CloseTo(p.Work.X, 1e-4));
                Comprobar.Expect(pose.V, Comprobar.CloseTo(p.Work.Y, 1e-4));
                Routine.Pose(p, 2L + p.Shift, 60.0, pose, pace: Routine.Speed * v.Scale);
                // En una casa de piezas se lo sigue viendo, adentro (§16.6).
                Comprobar.Expect(pose.Visible, p.Indoors);
                Comprobar.Expect(pose.U, Comprobar.CloseTo(p.Home.X, 1e-4));
                Routine.Pose(p, 20.5 + p.Shift, 60.0, pose, pace: Routine.Speed * v.Scale);
                Comprobar.Expect(pose.U, Comprobar.CloseTo(p.Plaza.X, 1e-4));
                // Recién empezado el día, caminando (si el camino es largo).
                double len = (p.Work.Xy - p.Home.Xy).Length;
                if (len > 1L)
                {
                    Routine.Pose(p, 6.001 + p.Shift, 60.0, pose, pace: Routine.Speed * v.Scale);
                    Comprobar.Expect(pose.Moving, Comprobar.IsTrue);
                    Comprobar.Expect(pose.Visible, Comprobar.IsTrue);
                }
            }
        });
        Comprobar.Test("rutina barata: 40 aldeanos por cuadro en < 0,05 ms", () =>
        {
            var people = D.Build(new DartList<Villager>(), l14_ =>
            {
                foreach (var v in towns())
                {
                    l14_.AddAll(v.People);
                }
            }).Take(40L).ToList();
            var pose = new VillagerPose();
            double best = DartDouble.Infinity;
            for (long run = 0; run < 5; run++)
            {
                var sw = new DartStopwatch();
                sw.Start();
                for (long f = 0; f < 200; f++)
                {
                    foreach (var p in people)
                    {
                        Routine.Pose(p, 6L + f * 0.01, 60.0, pose);
                    }
                }
                best = System.Math.Min(best, (double)sw.ElapsedMicroseconds / 200);
            }
            D.Print($"rutina: {D.S(best)} µs por cuadro con 40 aldeanos");
            Comprobar.Expect(best, Comprobar.LessThan(50L));
        });
        Comprobar.Group("reglas", () =>
        {
            Village v = default;
            Villager trader = default;
            Comprobar.SetUp(() =>
            {
                v = ((Village)(object)towns().First);
                trader = v.People.FirstWhere((Villager p) => p.Role == VillagerRole.Trader);
            });
            Comprobar.Test("trueque: hace falta lo que das y hay tope por día", () =>
            {
                var p = new VillageProgress();
                var inv = new Inventory();
                var o = ((TradeOffer)(object)VillageRules.Offers(trader, v).First);
                Comprobar.Expect(VillageRules.TradeBlocked(o, p, inv, 1L), Comprobar.IsNotNull);
                inv.Add(o.Give, o.GiveCount * 5);
                for (long i = 0; i < VillageRules.TradesPerDay; i++)
                {
                    Comprobar.Expect(VillageRules.Trade(o, trader, p, inv, 1L), Comprobar.IsTrue);
                }
                Comprobar.Expect(VillageRules.Trade(o, trader, p, inv, 1L), Comprobar.IsFalse);
                Comprobar.Expect(inv.Count(o.Get), o.GetCount * VillageRules.TradesPerDay);
                // Otro día, de nuevo.
                Comprobar.Expect(VillageRules.Trade(o, trader, p, inv, 2L), Comprobar.IsTrue);
            });
            Comprobar.Test("amistad: charla una vez por día; abre ofertas y enseñanzas", () =>
            {
                var p = new VillageProgress();
                VillageRules.Talk(trader, v, p, 1L, 10.0);
                VillageRules.Talk(trader, v, p, 1L, 11.0);
                Comprobar.Expect(p.FriendOf(trader.Id), VillageRules.TalkGain);
                Comprobar.Expect(VillageRules.VisibleOffers(trader, p), 1L);
                p.AddFriend(trader.Id, 30L);
                Comprobar.Expect(VillageRules.VisibleOffers(trader, p), 3L);
                var sage = v.People.FirstWhere((Villager x) => x.Role == VillagerRole.Sage);
                var what = ((string)(object)VillageRules.Teachings(v).First);
                Comprobar.Expect(VillageRules.Teach(sage, p, what), Comprobar.IsFalse);
                p.AddFriend(sage.Id, VillageRules.TeachAt);
                Comprobar.Expect(VillageRules.Teach(sage, p, what), Comprobar.IsTrue);
                Comprobar.Expect(p.Learned, Comprobar.Contains(what));
            });
            Comprobar.Test("encargos: traer y mostrar", () =>
            {
                var p = new VillageProgress();
                var inv = new Inventory();
                var bring = towns().Expand((System.Func<Village, IEnumerable<Villager>>)((Village v2) => v2.People)).FirstWhere((Villager x) => (x.Quest is not null) && (!x.Quest.IsShow));
                var q = bring.Quest;
                Comprobar.Expect(VillageRules.TurnIn(bring, p, inv, null), Comprobar.IsNull, reason: "sin aceptar");
                VillageRules.Accept(bring, p);
                Comprobar.Expect(VillageRules.TurnIn(bring, p, inv, null), Comprobar.IsNull, reason: "sin materiales");
                inv.Add(q.Item, q.Count);
                Comprobar.Expect(VillageRules.TurnIn(bring, p, inv, null), Comprobar.IsNotNull);
                Comprobar.Expect(inv.Count(q.Item), 0L);
                Comprobar.Expect(inv.Count(q.RewardItem), q.RewardCount);
                Comprobar.Expect(p.Quests[q.Id], QuestStatus.Done);
                Comprobar.Expect(p.FriendOf(bring.Id), VillageRules.QuestGain);
                var show = towns().Expand((System.Func<Village, IEnumerable<Villager>>)((Village v2) => v2.People)).FirstWhere((Villager x) => (x.Quest is not null) && x.Quest.IsShow);
                var sq = show.Quest;
                VillageRules.Accept(show, p);
                Comprobar.Expect(VillageRules.TurnIn(show, p, inv, (9999L, "nada")), Comprobar.IsNull);
                (long, string) ok = (sq.Species is not null) ? (sq.Species.Value, "x") : (0L, sq.Family);
                Comprobar.Expect(VillageRules.TurnIn(show, p, inv, ok), Comprobar.IsNotNull);
            });
            Comprobar.Test("liga: insignias en cualquier orden; consejo y campeón en orden", () =>
            {
                var league = world.League;
                var p = new VillageProgress();
                Comprobar.Expect(league.Blocked(((LeagueMember)(object)league.Council.First), p), Comprobar.IsNotNull);
                Comprobar.Expect(league.Blocked(league.Champion, p), Comprobar.IsNotNull);
                foreach (var m in league.Masters.Reversed)
                {
                    Comprobar.Expect(league.Blocked(m, p), Comprobar.IsNull);
                    league.Win(m, p);
                }
                Comprobar.Expect(p.Badges.Length, 8L);
                Comprobar.Expect(league.Blocked(((LeagueMember)(object)league.Masters.First), p), Comprobar.IsNotNull);
                Comprobar.Expect(league.Blocked(league.Champion, p), Comprobar.IsNotNull);
                foreach (var c in league.Council)
                {
                    Comprobar.Expect(league.Blocked(c, p), Comprobar.IsNull);
                    league.Win(c, p);
                }
                Comprobar.Expect(league.Blocked(league.Champion, p), Comprobar.IsNull);
                league.Win(league.Champion, p);
                Comprobar.Expect(p.LeagueWon, Comprobar.IsTrue);
            });
        });
        Comprobar.Group("legendarios", () =>
        {
            Comprobar.Test("8, del #144 al #151, con hogar", () =>
            {
                Comprobar.Expect(D.Build(new DartList<long>(), l15_ =>
                {
                    foreach (var l in LegendariesLib.Legends)
                    {
                        l15_.Add(l.Number);
                    }
                }), DartList<long>.Of(new long[] { 144L, 145L, 146L, 147L, 148L, 149L, 150L, 151L }));
                Comprobar.Expect(world.LegendHomes.Length, 8L);
                var teachers = D.Build(new DartList<long?>(), l16_ =>
                {
                    for (long i = 0; i < 8; i++)
                    {
                        if (LegendariesLib.Legends[i].Condition == LegendCondition.Melody)
                        {
                            l16_.Add(world.LegendHomes[i].TeacherVillage);
                        }
                    }
                });
                Comprobar.Expect(teachers.Every((long? t) => t is not null), Comprobar.IsTrue);
                // El 149 está en la ciudad.
                var city = world.Village(world.League.CityId);
                Comprobar.Expect(config.Atlas.Distance(world.LegendHomes[5].Direction, city.Direction), Comprobar.LessThan(30L));
            });
            Comprobar.Test("cada cuerpo procedural se arma (fase 5)", () =>
            {
                foreach (var l in LegendariesLib.Legends)
                {
                    var m = new CreatureMesh(CreatureGenome.Create(l.Species, 7L));
                    Comprobar.Expect(m.Main.VertexCount, Comprobar.GreaterThan(50L), reason: l.Species.Name);
                    Comprobar.Expect(m.Glow.VertexCount, Comprobar.GreaterThan(0L), reason: l.Species.Name);
                    Comprobar.Expect(m.Genome.Size, Comprobar.InInclusiveRange(2.5, 6.0));
                }
            });
            Comprobar.Test("luna llena el día 4 del ciclo", () =>
            {
                Comprobar.Expect(D.Build(new DartList<long>(), l17_ =>
                {
                    for (long d = 0; d < 16; d++)
                    {
                        if (Moon.IsFull(d))
                        {
                            l17_.Add(d);
                        }
                    }
                }), DartList<long>.Of(new long[] { 4L, 12L }));
                Comprobar.Expect(Moon.DaysToFull(0L), 4L);
                Comprobar.Expect(Moon.DaysToFull(4L), 0L);
            });
            Comprobar.Test("cada condición, a favor y en contra", () =>
            {
                bool met(long n, LegendContext c)
                {
                    return LegendariesLib.LegendByNumber(n).Met(c);
                }
                Comprobar.Expect(met(144L, new LegendContext(day: 4L, hour: 23.0)), Comprobar.IsTrue);
                Comprobar.Expect(met(144L, new LegendContext(day: 5L, hour: 23.0)), Comprobar.IsFalse);
                Comprobar.Expect(met(144L, new LegendContext(day: 4L, hour: 12.0)), Comprobar.IsFalse);
                Comprobar.Expect(met(146L, new LegendContext(day: 0L, hour: 18.0, learned: DartSet<string>.Of(new string[] { "melodia_146" }))), Comprobar.IsTrue);
                Comprobar.Expect(met(146L, new LegendContext(day: 0L, hour: 18.0)), Comprobar.IsFalse);
                Comprobar.Expect(met(146L, new LegendContext(day: 0L, hour: 12.0, learned: DartSet<string>.Of(new string[] { "melodia_146" }))), Comprobar.IsFalse);
                Comprobar.Expect(met(148L, new LegendContext(day: 0L, hour: 2.0, cloudCover: 0.7)), Comprobar.IsTrue);
                Comprobar.Expect(met(148L, new LegendContext(day: 0L, hour: 2.0, cloudCover: 0.2)), Comprobar.IsFalse);
                Comprobar.Expect(met(149L, new LegendContext(day: 0L, hour: 12.0, leagueWon: true)), Comprobar.IsTrue);
                Comprobar.Expect(met(149L, new LegendContext(day: 0L, hour: 12.0)), Comprobar.IsFalse);
                Comprobar.Expect(met(150L, new LegendContext(day: 0L, hour: 10.0, companionFamily: "foxSpirits")), Comprobar.IsTrue);
                Comprobar.Expect(met(150L, new LegendContext(day: 0L, hour: 10.0, companionFamily: "reef")), Comprobar.IsFalse);
                Comprobar.Expect(met(151L, new LegendContext(day: 0L, hour: 10.0, bondedSpecies: 50L)), Comprobar.IsTrue);
                Comprobar.Expect(met(151L, new LegendContext(day: 0L, hour: 10.0, bondedSpecies: 49L)), Comprobar.IsFalse);
            });
        });
        Comprobar.Test("el progreso va y vuelve por JSON", () =>
        {
            var p = new VillageProgress();
            p.Badges.AddAll(DartList<long>.Of(new long[] { 1L, 5L }));
            p.Council.Add(2L);
            p.LeagueWon = true;
            p.Friendship["a"] = 40L;
            p.TalkedDay["a"] = 3L;
            p.Quests["q"] = QuestStatus.Accepted;
            p.Trades["t"] = (3L, 2L);
            p.Learned.Add("melodia_146");
            p.TrainersBeaten["e"] = 3L;
            p.LegendSeen.Add(144L);
            p.LegendDefeated.Add(149L);
            var back = VillageProgress.FromJson((D.AsMap<object, object>(D.JsonDecode(D.JsonEncode(p.ToJson())))).Cast<string, object>());
            Comprobar.Expect(back.ToJson(), p.ToJson());
        });
        Comprobar.Test("duelos: el anfitrión de prueba avisa y no da premios", () =>
        {
            DartList<string> lines = new DartList<string>();
            bool ended = false;
            new PendingDuelHost(((a0) => lines.Add(a0))).RequestDuel(new DuelRequest(id: "x", kind: DuelKind.Trainer, title: "Entrenador X", center: new Vector3(default(Vector3.CtorZero)), zoneRadius: 6.0, team: DartList<DuelCreature>.Unmodifiable(new DuelCreature[] { new DuelCreature(13L, 5L, 1L) })), (DuelOutcome _1) => { ended = true; });
            Comprobar.Expect(((string)(object)lines.Single), Comprobar.Contains("combate"));
            Comprobar.Expect(ended, Comprobar.IsFalse);
        });
    }
}
