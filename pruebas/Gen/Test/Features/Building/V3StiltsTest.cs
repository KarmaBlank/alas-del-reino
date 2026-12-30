// Traducido de test/features/building/v3_stilts_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Building;
using Pieces = global::Worldloom.Features.Building.Domain.Pieces;

public static partial class V3StiltsTestLib
{

    /// <summary>
    /// Etapa 5 (`construccion_v3.md` §8): en una loma alta el asiento pone
    /// pilares con vigas en vez de un cimiento-pedestal, y la entrada baja
    /// en escalinata de sillar hasta el suelo.
    /// </summary>
    public static void MainOf()
    {
        const double c = 0.7;
        const double l = 0.735;
        // Dos piezas de grilla en la misma casilla chocan (los muebles no
        // tienen casilla).
        void noClash(DartList<(double H, string Type, double X, double Yaw, double Z)> pieces)
        {
            long id = 0;
            var all = D.WhereType<string>(D.Build(new DartList<string>(), l1_ =>
            {
                foreach ((double H, string Type, double X, double Yaw, double Z) p in pieces)
                {
                    l1_.Add(new PieceRecord(id: id++, @base: 1L, type: p.Type, x: p.X, z: p.Z, h: p.H, yaw: p.Yaw, author: "", born: 0.0).Slot);
                }
            })).ToList();
            Comprobar.Expect(all.ToSet().Length, all.Length);
        }
        var cabin = Blueprints.Of("cabana");
        Comprobar.Test("loma suave: cimiento de celda, sin pilares", () =>
        {
            double g(double x, double z)
            {
                return ((-x) / c) * 0.12;
            }
            var s = PlanSeat.Seat(cabin, 0L, 0.0, 0.0, g);
            Comprobar.Expect(s.Why, Comprobar.IsNull);
            Comprobar.Expect(s.Pieces.Where(((double H, string Type, double X, double Yaw, double Z) p) => p.Type == Pieces.CimientoPiedra), Comprobar.IsNotEmpty);
            Comprobar.Expect(s.Pieces.Skip(s.Pieces.Length - s.Foundations).Where(((double H, string Type, double X, double Yaw, double Z) p) => p.Type == Pieces.PilarPiedra), Comprobar.IsEmpty);
        });
        Comprobar.Test("loma alta: cimiento del lado alto, pocos pilares del bajo", () =>
        {
            foreach (var g in DartList<System.Func<double, double, double>>.Of(new System.Func<double, double, double>[]
            {
                (double x, double z) => ((-x) / c) * 0.35,
                (double x, double z) => ((-x) / c) * 0.3 - (z / c) * 0.2,
            }))
            {
                var s = PlanSeat.Seat(cabin, 0L, 0.0, 0.0, g);
                Comprobar.Expect(s.Why, Comprobar.IsNull);
                double floor = s.Level * l;
                var floors = D.Build(new DartList<(double H, string Type, double X, double Yaw, double Z)>(), l2_ =>
                {
                    foreach ((double H, string Type, double X, double Yaw, double Z) p in s.Pieces)
                    {
                        if ((p.Type == Pieces.Suelo) && System.Math.Abs((p.H - floor)) < 1e-6)
                        {
                            l2_.Add(p);
                        }
                    }
                });
                var posts = D.Build(new DartList<(long, (double H, string Type, double X, double Yaw, double Z))>(), l3_ =>
                {
                    foreach (var it4_ in s.Pieces.Indexed)
                    {
                        long k = it4_.Item1;
                        (double H, string Type, double X, double Yaw, double Z) p = it4_.Item2;
                        if (PlanSeat.StiltTypes.Contains(p.Type))
                        {
                            l3_.Add((k, p));
                        }
                    }
                });
                var feet = s.Pieces.Where(((double H, string Type, double X, double Yaw, double Z) p) => p.Type == Pieces.CimientoPiedra);
                // Por celda: las dos cosas, y menos pilares que esquinas de celda.
                Comprobar.Expect(posts, Comprobar.IsNotEmpty);
                Comprobar.Expect(feet, Comprobar.IsNotEmpty);
                Comprobar.Expect(posts.Length, Comprobar.LessThan(floors.Length * 2));
                foreach (var it5_ in posts)
                {
                    long k = it5_.Item1;
                    (double H, string Type, double X, double Yaw, double Z) p = it5_.Item2;
                    Comprobar.Expect(p.H, Comprobar.CloseTo((s.Level - 1) * l, 1e-9));
                    // Llega justo al terreno.
                    Comprobar.Expect(PillarDepth.DepthOf(s.Masks.Get(k).Value), Comprobar.CloseTo(System.Math.Max(0.0, p.H - g(p.X, p.Z)), 0.011));
                }
                // Ningún cimiento asoma más del corte.
                foreach ((double H, string Type, double X, double Yaw, double Z) f in feet)
                {
                    double lo = D.Build(new DartList<double>(), l6_ =>
                    {
                        foreach (var it7_ in DartList<(double, double)>.Of(new (double, double)[]
                        {
                            (0.0, 0.0),
                            (-1.0, -1.0),
                            (1.0, -1.0),
                            (-1.0, 1.0),
                            (1.0, 1.0),
                        }))
                        {
                            double dx = it7_.Item1;
                            double dz = it7_.Item2;
                            l6_.Add(g(f.X + ((dx * c) / 2L), f.Z + ((dz * c) / 2L)));
                        }
                    }).Reduce(System.Math.Min);
                    // (los de la escalinata van bajo un tramo, más abajo)
                    if (System.Math.Abs((f.H - (s.Level - 1) * l)) > 1e-6)
                    {
                        continue;
                    }
                    Comprobar.Expect(floor - lo, Comprobar.LessThanOrEqualTo(PlanSeat.TallFooting + 1e-6));
                }
                Comprobar.Expect(s.Pieces.Where(((double H, string Type, double X, double Yaw, double Z) p) => BuildSupport.Beam(p.Type)), Comprobar.IsNotEmpty);
                // Nada en el mismo lugar y nada en el aire.
                noClash(s.Pieces);
                Comprobar.Expect(PlanSeat.LooseOf(s, g), Comprobar.IsEmpty);
                // La copia es igual: con sus cimientos, pilares y vigas.
                var copy = Blueprint.FromPieces("c", "Copia", D.Build(new DartList<((double H, string Type, double X, double Yaw, double Z), long)>(), l8_ =>
                {
                    foreach ((double H, string Type, double X, double Yaw, double Z) p in s.Pieces)
                    {
                        l8_.Add((p, 0L));
                    }
                }));
                Comprobar.Expect(copy.Pieces.Length, s.Pieces.Length);
            }
        });
        Comprobar.Test("casa de madera: pilotes y vigas de tronco; de piedra: pilares", () =>
        {
            double g(double x, double z)
            {
                return ((-x) / c) * 0.4;
            }
            var wood = PlanSeat.Seat(cabin, 0L, 0.0, 0.0, g);
            Comprobar.Expect(wood.Pieces.Where(((double H, string Type, double X, double Yaw, double Z) p) => p.Type == Pieces.PiloteTronco), Comprobar.IsNotEmpty);
            Comprobar.Expect(wood.Pieces.Where(((double H, string Type, double X, double Yaw, double Z) p) => p.Type == Pieces.PilarPiedra), Comprobar.IsEmpty);
            Comprobar.Expect(wood.Pieces.Where(((double H, string Type, double X, double Yaw, double Z) p) => p.Type == Pieces.VigaTroncos), Comprobar.IsNotEmpty);
            var stone = new Blueprint("p", "P", cabin.Width, cabin.Depth, D.Build(new DartList<(double H, string Type, double X, double Yaw, double Z)>(), l9_ =>
            {
                foreach ((double H, string Type, double X, double Yaw, double Z) p in cabin.Pieces)
                {
                    l9_.Add((H: p.H, Type: (p.Type == Pieces.ParedTroncos) ? Pieces.ParedPiedra : p.Type, X: p.X, Yaw: p.Yaw, Z: p.Z));
                }
            }));
            var st = PlanSeat.Seat(stone, 0L, 0.0, 0.0, g);
            Comprobar.Expect(st.Pieces.Where(((double H, string Type, double X, double Yaw, double Z) p) => p.Type == Pieces.PilarPiedra), Comprobar.IsNotEmpty);
            Comprobar.Expect(st.Pieces.Where(((double H, string Type, double X, double Yaw, double Z) p) => p.Type == Pieces.PiloteTronco), Comprobar.IsEmpty);
            Comprobar.Expect(PlanSeat.LooseOf(st, g), Comprobar.IsEmpty);
        });
        Comprobar.Test("la escalinata baja hacia afuera hasta el suelo", () =>
        {
            // Afuera del frente (z < 0) el suelo cae un escalón de 1,3 u y sigue
            // bajando: más de un tramo.
            double g(double x, double z)
            {
                return (z < 0L) ? (-1.3) + (z / c) * 0.3 : 0.0;
            }
            var s = PlanSeat.Seat(cabin, 0L, 0.0, 0.0, g);
            Comprobar.Expect(s.Why, Comprobar.IsNull);
            var steps = s.Pieces.Where(((double H, string Type, double X, double Yaw, double Z) p) => p.Type == PlanSeat.StoneStep).ToList();
            steps.Sort(((double H, string Type, double X, double Yaw, double Z) a, (double H, string Type, double X, double Yaw, double Z) b) => D.Compare(b.H, a.H));
            Comprobar.Expect(steps.Length, Comprobar.GreaterThan(1L));
            for (long k = 0; k < steps.Length; k++)
            {
                // Cada tramo un nivel más abajo y una celda más afuera.
                Comprobar.Expect(steps[k].H, Comprobar.CloseTo((s.Level - 1 - k) * l, 1e-9));
                if (k > 0)
                {
                    Comprobar.Expect(steps[k].Z, Comprobar.CloseTo(steps[k - 1].Z - c, 1e-9));
                    Comprobar.Expect(steps[k].X, Comprobar.CloseTo(steps[0].X, 1e-9));
                }
            }
            // El último queda a menos de medio nivel del suelo (o lleva cimiento).
            (double H, string Type, double X, double Yaw, double Z) last = (((double H, string Type, double X, double Yaw, double Z))(object)steps.Last);
            double under = last.H - g(last.X, last.Z);
            bool foot = s.Pieces.Any(((double H, string Type, double X, double Yaw, double Z) p) => (p.Type == Pieces.CimientoPiedra) && System.Math.Abs((p.X - last.X)) < 1e-6 && System.Math.Abs((p.Z - last.Z)) < 1e-6);
            Comprobar.Expect(under <= (l / 2L) || foot, Comprobar.IsTrue);
            noClash(s.Pieces);
        });
        Comprobar.Test("los 6 planos, en una ladera de 15°: todo apoyado (§8)", () =>
        {
            double k = System.Math.Tan((15L * System.Math.PI) / 180L);
            foreach (var bp in Blueprints.All)
            {
                long seated = 0;
                foreach (var it10_ in DartList<(double, double)>.Of(new (double, double)[] { (k, 0.0), (0.0, k), (-k, 0.0), (0.0, -k) }))
                {
                    double sx = it10_.Item1;
                    double sz = it10_.Item2;
                    double g(double x, double z)
                    {
                        return sx * x + sz * z;
                    }
                    var s = PlanSeat.Seat(bp, 0L, 0.0, 0.0, g);
                    if (s.Why is not null)
                    {
                        continue;
                    }
                    seated++;
                    Comprobar.Expect(PlanSeat.LooseOf(s, g).Map((System.Func<PieceRecord, string>)((PieceRecord p) => p.Type)), Comprobar.IsEmpty, reason: $"{bp.Id} ({D.S(sx)}, {D.S(sz)})");
                    noClash(s.Pieces);
                    // Ningún bloque: el kit (etapa 5b).
                    Comprobar.Expect(s.Pieces.Where(((double H, string Type, double X, double Yaw, double Z) p) => (Pieces.Of(p.Type).Layer == CellLayer.Block) && (p.Type != Pieces.CimientoPiedra)), Comprobar.IsEmpty, reason: bp.Id);
                }
                Comprobar.Expect(seated, Comprobar.GreaterThan(0L), reason: $"{bp.Id}: muy desnivelado");
            }
        });
    }
}
