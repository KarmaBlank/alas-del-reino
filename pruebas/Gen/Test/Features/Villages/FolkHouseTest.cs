// Traducido de test/features/villages/folk_house_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Villages;
using Building = global::Worldloom.Features.Villages.Domain.Building;
using Pieces = global::Worldloom.Features.Building.Domain.Pieces;

public static partial class FolkHouseTestLib
{

    /// <summary>
    /// `aldeas_y_liga.md` §16: casas de aldea hechas con piezas de
    /// construcción, que se asientan sin flotar ni enterrarse y en las que se
    /// entra caminando.
    /// </summary>
    public static void MainOf()
    {
        const double r = 12500.0;
        const double c = 0.7;
        // Las casas que se prueban: cada estilo, cada ancho y la de dos pisos.
        var kinds = D.Build(new DartList<(FolkStyle, long, bool)>(), l1_ =>
        {
            foreach (var s in FolkStyle.Values)
            {
                foreach (long w in DartList<long>.Of(new long[] { 3L, 4L, 5L }))
                {
                    l1_.Add((s, w, false));
                }
            }
            foreach (var s in FolkStyle.Values)
            {
                l1_.Add((s, 4L, true));
            }
        });
        // Suelos: llano, lomas hacia cada lado (hasta 0,35) y con baches.
        var grounds = DartList<(string, System.Func<double, double, double>)>.Of(new (string, System.Func<double, double, double>)[]
        {
            ("llano", (System.Func<double, double, double>)((double u, double v) => 5.0)),
            ("loma 0,2 hacia el frente", (System.Func<double, double, double>)((double u, double v) => 5L + 0.2 * u)),
            ("loma 0,35 hacia el fondo", (System.Func<double, double, double>)((double u, double v) => 5L - 0.35 * u)),
            ("loma 0,3 de costado", (System.Func<double, double, double>)((double u, double v) => 5L + 0.3 * v)),
            ("loma en diagonal con baches", (System.Func<double, double, double>)((double u, double v) => 5L + 0.2 * u - 0.15 * v + 0.08 * System.Math.Sin(5L * u) * System.Math.Cos(4L * v))),
        });
        Comprobar.Test("cada pieza es del sistema de construcción (o el lecho)", () =>
        {
            var ids = D.Build(new DartSet<string>(), l2_ =>
            {
                foreach (var p in Pieces.All)
                {
                    l2_.Add(p.Id);
                }
            });
            foreach (var it3_ in kinds)
            {
                var s = it3_.Item1;
                long w = it3_.Item2;
                bool two = it3_.Item3;
                ((double H, double X, double Yaw, double Z) Bed, long Door, Blueprint Plan, (double H, double X, double Z) Stand, double WallTop) lay = FolkHouses.Layout(w, s, twoStory: two);
                foreach ((double H, string Type, double X, double Yaw, double Z) p in lay.Plan.Pieces)
                {
                    Comprobar.Expect(ids, Comprobar.Contains(p.Type), reason: $"{D.S(s)} {w}: {p.Type}");
                }
                // Una puerta con hoja, en el frente, que gira hacia adentro.
                (double H, string Type, double X, double Yaw, double Z) door = lay.Plan.Pieces[lay.Door];
                Comprobar.Expect(Pieces.Of(door.Type).Use, PieceUse.Door);
                Comprobar.Expect(PieceRecords.LeafIds, Comprobar.Contains(door.Type));
                Comprobar.Expect(door.Z, 0L);
                // Adentro: lecho, mesa, banco, cofre y farol.
                var types = D.Build(new DartSet<string>(), l4_ =>
                {
                    foreach ((double H, string Type, double X, double Yaw, double Z) p in lay.Plan.Pieces)
                    {
                        l4_.Add(p.Type);
                    }
                });
                Comprobar.Expect(types, Comprobar.ContainsAll(DartList<object>.Of(new object[] { Pieces.MesaComer, Pieces.Banco, Pieces.Cofre, Pieces.Farol })));
                Comprobar.Expect(lay.Bed.X, Comprobar.InExclusiveRange(0L, lay.Plan.Width * c));
                Comprobar.Expect(lay.Bed.Z, Comprobar.InExclusiveRange(0L, FolkHouses.Depth * c));
            }
        });
        Comprobar.Test("la hoja abierta queda adentro de la casa", () =>
        {
            foreach (var it5_ in kinds)
            {
                var s = it5_.Item1;
                long w = it5_.Item2;
                bool two = it5_.Item3;
                ((double H, double X, double Yaw, double Z) Bed, long Door, Blueprint Plan, (double H, double X, double Z) Stand, double WallTop) lay = FolkHouses.Layout(w, s, twoStory: two);
                (double H, string Type, double X, double Yaw, double Z) door = lay.Plan.Pieces[lay.Door];
                var @base = new BuildBase(1L, Vector3.Create(0.0, r, 0.0), Vector3.Create(0.0, 1.0, 0.0), "", east: Vector3.Create(1.0, 0.0, 0.0));
                var rec = new PieceRecord(id: 1L, @base: 1L, type: door.Type, x: door.X, z: door.Z, h: door.H, yaw: door.Yaw, author: "", born: 0.0);
                var m = PieceRecords.Matrix(@base, rec, scale: rec.Def.Scale);
                m.Multiply(PieceMeshes.LeafPose(rec.Type, open: true));
                // El centro de la hoja (a media hoja del gozne, en modelo).
                var mid = m.Transformed3(Vector3.Create(PieceMeshes.DoorOpen, 0.15, 0.0));
                (double H, double X, double Z) local = @base.Frame.ToLocal(mid);
                Comprobar.Expect(local.Z, Comprobar.GreaterThan(0.05), reason: $"{D.S(s)} {w}: abre hacia afuera");
            }
        });
        foreach (var it6_ in grounds)
        {
            var name = it6_.Item1;
            var ground = it6_.Item2;
            Comprobar.Test($"asentada en {name}: no flota ni se entierra", () =>
            {
                foreach (var it7_ in kinds)
                {
                    var s = it7_.Item1;
                    long w = it7_.Item2;
                    bool two = it7_.Item3;
                    foreach (double yaw in DartList<double>.Of(new double[] { 0.0, 1.1, System.Math.PI }))
                    {
                        var plan = FolkHouses.Seat(u: 0.4, v: -0.3, yaw: yaw, width: w, style: s, heightAt: ground, twoStory: two);
                        var house = plan.House;
                        double g(double x, double z)
                        {
                            var (u, v) = plan.UvOf(x, z);
                            return ground(u, v) - plan.H0;
                        }
                        // El piso sobre todo el terreno de la huella.
                        double hw = house.HalfWidth;
                        double hd = house.HalfDepth;
                        for (long i = 0; i <= 10; i++)
                        {
                            for (long j = 0; j <= 10; j++)
                            {
                                double x = (-hw) + ((2L * hw * i) / 10L);
                                double z = (-hd) + ((2L * hd * j) / 10L);
                                Comprobar.Expect(g(x, z), Comprobar.LessThan(0.001), reason: $"{name} {D.S(s)} {w}: el terreno atraviesa el piso");
                            }
                        }
                        // Bajo cada celda del piso, cimiento hasta el suelo.
                        var floorCells = D.Build(new DartList<(double H, string Type, double X, double Yaw, double Z)>(), l8_ =>
                        {
                            foreach ((double H, string Type, double X, double Yaw, double Z) p in plan.Pieces)
                            {
                                if ((Pieces.Of(p.Type).Snap == Snap.Cell) && System.Math.Abs(p.H) < 0.01 && (p.Type != Pieces.Escalera) && (p.Type != PlanSeat.StoneStep))
                                {
                                    l8_.Add(p);
                                }
                            }
                        });
                        Comprobar.Expect(floorCells, Comprobar.IsNotEmpty);
                        foreach ((double H, string Type, double X, double Yaw, double Z) cellPiece in floorCells)
                        {
                            double low = D.Build(new DartList<double>(), l9_ =>
                            {
                                foreach (var it10_ in DartList<(double, double)>.Of(new (double, double)[]
                                {
                                    (0.0, 0.0),
                                    (-1.0, -1.0),
                                    (1.0, -1.0),
                                    (-1.0, 1.0),
                                    (1.0, 1.0),
                                }))
                                {
                                    double dx = it10_.Item1;
                                    double dz = it10_.Item2;
                                    l9_.Add(g(cellPiece.X + ((dx * c) / 2L), cellPiece.Z + ((dz * c) / 2L)));
                                }
                            }).Reduce(System.Math.Min);
                            // Bloques o el cimiento de celda (v3), que sin máscara baja
                            // lo más ([PillarDepth.max]).
                            var blocks = plan.Pieces.Where(((double H, string Type, double X, double Yaw, double Z) p) => ((p.Type == PlanSeat.Foundation) || (p.Type == PlanSeat.StoneFooting)) && System.Math.Abs((p.X - cellPiece.X)) < 1e-6 && System.Math.Abs((p.Z - cellPiece.Z)) < 1e-6);
                            // Celda alta (§8 de `construccion_v3.md`): sobre vigas y
                            // pilares, que sin máscara bajan lo más; lo mira el apoyo
                            // (abajo), no la celda.
                            if (blocks.IsEmpty && (-low) > PlanSeat.TallFooting)
                            {
                                continue;
                            }
                            double bottom = blocks.IsEmpty ? 0.0 : blocks.Map(((double H, string Type, double X, double Yaw, double Z) p) => (p.Type == PlanSeat.StoneFooting) ? p.H - PillarDepth.Max : p.H).Reduce(System.Math.Min);
                            Comprobar.Expect(bottom - low, Comprobar.LessThanOrEqualTo(PlanSeat.Gap + 1e-6), reason: $"{name} {D.S(s)} {w}: celda en el aire");
                        }
                        // Los pilares del asiento llegan al terreno.
                        foreach ((double H, string Type, double X, double Yaw, double Z) p in plan.Pieces.Where(((double H, string Type, double X, double Yaw, double Z) p2) => PlanSeat.StiltTypes.Contains(p2.Type)))
                        {
                            Comprobar.Expect(p.H - PillarDepth.Max - g(p.X, p.Z), Comprobar.LessThanOrEqualTo(PlanSeat.Gap + 1e-6), reason: $"{name} {D.S(s)} {w}: pilar corto");
                        }
                        // Puerta alta: escalera de entrada.
                        (double H, string Type, double X, double Yaw, double Z) door = plan.Pieces[house.Door];
                        double @out = g(door.X, door.Z - (c / 2L));
                        if ((-@out) > PlanSeat.DoorStep)
                        {
                            Comprobar.Expect(plan.Pieces.Any(((double H, string Type, double X, double Yaw, double Z) p) => (p.Type == PlanSeat.StoneStep) && p.Z < door.Z), Comprobar.IsTrue, reason: $"{name} {D.S(s)} {w}: sin escalera");
                        }
                    }
                }
            });
        }
        Comprobar.Test("la plaza del pozo: cada pieza apoyada en su suelo", () =>
        {
            foreach (var it11_ in grounds)
            {
                var name = it11_.Item1;
                var ground = it11_.Item2;
                var plaza = FolkHouses.Plaza(ground);
                Comprobar.Expect(plaza.Pieces.Where(((double H, string Type, double X, double Yaw, double Z) p) => p.Type == Pieces.MuroBajo), Comprobar.HasLength(4L));
                foreach ((double H, string Type, double X, double Yaw, double Z) p in plaza.Pieces)
                {
                    var (u, v) = plaza.UvOf(p.X, p.Z);
                    double g = ground(u, v) - plaza.H0;
                    Comprobar.Expect(p.H, Comprobar.LessThanOrEqualTo(g + 1e-6), reason: $"{name} {p.Type} flota");
                    Comprobar.Expect(p.H, Comprobar.GreaterThan(g - 0.4), reason: $"{name} {p.Type} enterrada");
                }
            }
        });
        Comprobar.Test("se entra caminando por la puerta abierta; cerrada no pasa", () =>
        {
            foreach (var it12_ in grounds)
            {
                var gname = it12_.Item1;
                var ground = it12_.Item2;
                foreach (var it13_ in kinds)
                {
                    var s = it13_.Item1;
                    long w = it13_.Item2;
                    bool two = it13_.Item3;
                    var plan = FolkHouses.Seat(u: 0.0, v: 0.0, yaw: 0.0, width: w, style: s, heightAt: ground, twoStory: two);
                    var house = plan.House;
                    var @base = new BuildBase(1L, Vector3.Create(0.0, r, 0.0), Vector3.Create(0.0, 1.0, 0.0), "", east: Vector3.Create(1.0, 0.0, 0.0));
                    var f = @base.Frame;
                    double g(double x, double z)
                    {
                        var (u, v) = plan.UvOf(x, z);
                        return ground(u, v) - plan.H0;
                    }
                    var pieces = D.Build(new DartList<PieceRecord>(), l14_ =>
                    {
                        foreach (var it15_ in plan.Pieces.Indexed)
                        {
                            long i = it15_.Item1;
                            (double H, string Type, double X, double Yaw, double Z) p = it15_.Item2;
                            l14_.Add(new PieceRecord(id: i + 1, @base: 1L, type: p.Type, x: p.X, z: p.Z, h: p.H, yaw: p.Yaw, author: "", born: 0.0));
                        }
                    });
                    long doorId = house.Door + 1;
                    var solids = new SceneryObstacles();
                    void setDoor(bool open)
                    {
                        solids.Put("casa", PieceRecords.Solids(@base, pieces, open: D.Build(new DartSet<long>(), l16_ =>
                        {
                            if (open)
                            {
                                l16_.Add(doorId);
                            }
                        }), groundAt: g));
                    }
                    var yard = new ProbeYard(@base, pieces, ground: (Vector3 d) =>
                    {
                        (double H, double X, double Z) p = f.ToLocal(d * (r + 6L));
                        return f.ToWorld(p.X, p.Z, g(p.X, p.Z)).Length;
                    }, push: solids.Push);
                    (double H, double X, double Z) o = house.Outside;
                    (double H, double X, double Z) t = house.Threshold;
                    (double H, double X, double Z) st = house.Stand;
                    // Desde afuera, derecho hacia la puerta y adentro.
                    setDoor(true);
                    (double Feet, bool Fell, double MaxFeet, double MinFeet, double Path, DartList<(double, double, double)> Track, double X, double Z) inWalk = ObraProbeLib.ProbeWalk(yard, o.X, o.Z, 0.0, 1.0, seconds: 4.0, h: o.H, boost: false, reach: t.Z - o.Z + 0.5);
                    Comprobar.Expect(inWalk.Z, Comprobar.GreaterThan(t.Z + 0.35), reason: ($"{gname} {D.S(s)} {w} {(two ? "alta" : "")}: no entra " + $"(quedó en {D.ToStringAsFixed(inWalk.X, 2L)}, " + $"{D.ToStringAsFixed(inWalk.Z, 2L)})"));
                    Comprobar.Expect(inWalk.Feet, Comprobar.CloseTo(0L, 0.08), reason: $"{gname} {D.S(s)} {w}: adentro no pisa el piso");
                    // Hasta el lecho (al lado): de la entrada al punto del aldeano.
                    double dx = st.X - inWalk.X;
                    double dz = st.Z - inWalk.Z;
                    (double Feet, bool Fell, double MaxFeet, double MinFeet, double Path, DartList<(double, double, double)> Track, double X, double Z) toBed = ObraProbeLib.ProbeWalk(yard, inWalk.X, inWalk.Z, dx, dz, seconds: 3.0, h: 0.0, boost: false, reach: System.Math.Sqrt(dx * dx + dz * dz) - 0.05);
                    Comprobar.Expect(System.Math.Sqrt(D.Pow(toBed.X - st.X, 2L) + D.Pow(toBed.Z - st.Z, 2L)), Comprobar.LessThan(0.15), reason: $"{gname} {D.S(s)} {w}: se traba adentro");
                    // Y vuelve a salir.
                    (double Feet, bool Fell, double MaxFeet, double MinFeet, double Path, DartList<(double, double, double)> Track, double X, double Z) outWalk = ObraProbeLib.ProbeWalk(yard, st.X, st.Z, t.X - st.X, t.Z - st.Z, seconds: 4.0, h: 0.0, boost: false);
                    Comprobar.Expect(outWalk.Z, Comprobar.LessThan(t.Z - 0.3), reason: $"{gname} {D.S(s)} {w}: no sale");
                    // Cerrada no pasa.
                    setDoor(false);
                    (double Feet, bool Fell, double MaxFeet, double MinFeet, double Path, DartList<(double, double, double)> Track, double X, double Z) shut = ObraProbeLib.ProbeWalk(yard, o.X, o.Z, 0.0, 1.0, seconds: 4.0, h: o.H, boost: false);
                    Comprobar.Expect(shut.Z, Comprobar.LessThan(t.Z), reason: $"{gname} {D.S(s)} {w}: atraviesa la hoja");
                }
            }
        });
        Comprobar.Test("el marco de la casa y el plano de la aldea coinciden", () =>
        {
            var dir = Vector3.Create(0.3, 0.8, -0.52);
            dir.Normalize();
            var village = new Village(id: 1L, name: "Prueba", kind: VillageKind.Town, culture: CultureId.WestEurope, continentId: 0L, x: dir.X, y: dir.Y, z: dir.Z, ground: 5.0, radius: 20.0, buildings: new DartList<Building>(), people: new DartList<Villager>(), level: 5L);
            var plan = FolkHouses.Seat(u: 3.0, v: -2.0, yaw: 0.7, width: 4L, style: FolkStyle.Brick, heightAt: (double u, double v) => 5.0);
            var frame = plan.Frame(village, r);
            foreach (var it17_ in DartList<(double, double)>.Of(new (double, double)[] { (0.0, 0.0), (1.2, -0.5), (-1.4, 0.7) }))
            {
                double x = it17_.Item1;
                double z = it17_.Item2;
                var (u, v) = plan.UvOf(x, z);
                var a = frame.ToWorld(x, z).Normalized();
                var b = village.At(u, v, r);
                Comprobar.Expect(a.DistanceTo(b) * r, Comprobar.LessThan(0.002));
            }
            // El frente (−z) mira hacia +f (yaw).
            var front = frame.ToWorld(0.0, -1.0) - frame.ToWorld(0.0, 0.0);
            var (e1, e2) = village.Basis;
            var f = (e1 * System.Math.Cos(0.7)) + (e2 * System.Math.Sin(0.7));
            Comprobar.Expect(front.Normalized().Dot(f), Comprobar.GreaterThan(0.999));
        });
        Comprobar.Group("en el mundo de la semilla 42", () =>
        {
            VillageWorld world = default;
            Comprobar.SetUpAll(() =>
            {
                var bare = new PlanetConfig(seed: 42L);
                world = VillagePlanner.Build(bare.WithAtlas(AtlasBuilder.Build(bare)));
            });
            Comprobar.Test("las casas con gente son de piezas y no se pisan", () =>
            {
                long houses = 0;
                long twoStory = 0;
                foreach (var v in world.Villages)
                {
                    var plans = D.Build(new DartList<FolkPlan>(), l18_ =>
                    {
                        foreach (var p in v.Plans)
                        {
                            if (p.House is not null)
                            {
                                l18_.Add(p);
                            }
                        }
                    });
                    houses += plans.Length;
                    twoStory += plans.Where((FolkPlan p) => p.House.Floors == 2).Length;
                    foreach (var p in plans)
                    {
                        var kind = v.Buildings[p.Building].Kind;
                        // El mercado, el sabio y el maestro también se abren (§16.10).
                        Comprobar.Expect((p.House.Grand == FolkHouses.Sage) ? kind == BuildingKind.Sage : kind == BuildingKind.House || kind == BuildingKind.Market || kind == BuildingKind.Sage || kind == BuildingKind.MasterHall, true);
                    }
                    // Las huellas (con la escalera de entrada) no se cruzan.
                    for (long i = 0; i < plans.Length; i++)
                    {
                        for (long j = i + 1; j < plans.Length; j++)
                        {
                            var a = plans[i];
                            var b = plans[j];
                            double d = System.Math.Sqrt(D.Pow(a.U - b.U, 2L) + D.Pow(a.V - b.V, 2L));
                            double ra = a.House.HalfWidth;
                            double rb = b.House.HalfWidth;
                            Comprobar.Expect(d, Comprobar.GreaterThan(System.Math.Max(ra, rb) * 0.9), reason: $"{v.Name}: casas {i} y {j} encimadas");
                        }
                    }
                }
                D.Print($"casas de piezas: {houses} ({twoStory} de dos pisos)");
                Comprobar.Expect(houses, Comprobar.GreaterThan(200L));
                Comprobar.Expect(twoStory, Comprobar.GreaterThan(5L));
            });
            Comprobar.Test("pueblos y caseríos con plaza del pozo; el pueblo con faroles", () =>
            {
                foreach (var v in world.Villages)
                {
                    // La choza del último de una raza es una casa sola (§14.3).
                    bool hermit = (v.Kind == VillageKind.Hamlet) && (v.People.Length == 1);
                    if ((!hermit) && ((v.Kind == VillageKind.Hamlet) || (v.Kind == VillageKind.Town) || (v.Kind == VillageKind.Metropolis)))
                    {
                        Comprobar.Expect(v.WellPlaza, Comprobar.IsTrue, reason: v.Name);
                    }
                    if (v.Kind == VillageKind.Town)
                    {
                        Comprobar.Expect(v.Plans.Any((FolkPlan p) => p.Pieces.Any(((double H, string Type, double X, double Yaw, double Z) x) => x.Type == Pieces.Farol) && (p.House is null) && (!p.Pieces.Any(((double H, string Type, double X, double Yaw, double Z) x) => x.Type == Pieces.Losas))), Comprobar.IsTrue, reason: $"{v.Name}: sin faroles");
                    }
                }
            });
            Comprobar.Test("el aldeano entra y sale por la puerta y se lo ve adentro", () =>
            {
                long @checked = 0;
                foreach (var v in world.Villages)
                {
                    foreach (var p in v.People)
                    {
                        // El sereno trabaja de noche (§14.4).
                        if ((!p.Indoors) || p.Night)
                        {
                            continue;
                        }
                        @checked++;
                        // De noche llega a su casa y se lo sigue viendo.
                        var pose = new VillagerPose();
                        Routine.Pose(p, 3.0, 60.0, pose, pace: Routine.Speed * v.Scale);
                        Comprobar.Expect(pose.Visible, Comprobar.IsTrue);
                        Comprobar.Expect(pose.U, Comprobar.CloseTo(p.Home.X, 1e-4));
                        // El camino de la noche termina umbral → adentro.
                        float[] back = p.Legs[2];
                        long n = D.DivInt(back.Length, 3);
                        Comprobar.Expect((double)back[(n - 1) * 3], Comprobar.CloseTo(p.Home.X, 1e-4));
                    }
                }
                Comprobar.Expect(@checked, Comprobar.GreaterThan(100L));
            });
            Comprobar.Test("mismo mundo, mismas casas", () =>
            {
                var bare = new PlanetConfig(seed: 42L);
                var again = VillagePlanner.Build(bare.WithAtlas(AtlasBuilder.Build(bare)));
                for (long i = 0; i < world.Villages.Length; i++)
                {
                    var a = world.Villages[i].Plans;
                    var b = again.Villages[i].Plans;
                    Comprobar.Expect(b.Length, a.Length);
                    for (long j = 0; j < a.Length; j++)
                    {
                        Comprobar.Expect(b[j].Pieces.Length, a[j].Pieces.Length);
                        Comprobar.Expect(b[j].H0, a[j].H0);
                        Comprobar.Expect((((double H, string Type, double X, double Yaw, double Z))(object)b[j].Pieces.First).Type, (((double H, string Type, double X, double Yaw, double Z))(object)a[j].Pieces.First).Type);
                    }
                }
            });
        });
    }
}
