// Traducido de test/features/building/v2_plan_anchor_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Building;
using Pieces = global::Worldloom.Features.Building.Domain.Pieces;

public static partial class V2PlanAnchorTestLib
{

    /// <summary>Distancia del punto (px, pz) a la huella [w] × [d] con esquina (ox, oz).</summary>
    public static double _gapTo(double px, double pz, double ox, double oz, long w, long d)
    {
        const double c = 0.7;
        double dx = System.Math.Max(0.0, System.Math.Max(ox - px, px - (ox + w * c)));
        double dz = System.Math.Max(0.0, System.Math.Max(oz - pz, pz - (oz + d * c)));
        return System.Math.Sqrt(dx * dx + dz * dz);
    }

    public static void MainOf()
    {
        Comprobar.Group("Plano anclado delante (construccion.md §9.2)", () =>
        {
            Comprobar.Test("el borde cercano queda a ~1,5 u y nunca estás dentro", () =>
            {
                const double c = 0.7;
                foreach (var it1_ in DartList<(long, long)>.Of(new (long, long)[] { (5L, 5L), (4L, 2L), (2L, 4L), (3L, 3L), (1L, 1L) }))
                {
                    long w = it1_.Item1;
                    long d = it1_.Item2;
                    for (long k = 0; k < 16; k++)
                    {
                        double a = (k * System.Math.PI) / 8L;
                        double fx = System.Math.Cos(a);
                        double fz = System.Math.Sin(a);
                        foreach (var it2_ in DartList<(double, double)>.Of(new (double, double)[] { (0.0, 0.0), (1.23, -0.4), (-3.3, 2.71) }))
                        {
                            double px = it2_.Item1;
                            double pz = it2_.Item2;
                            var (ox, oz) = PlanAnchor.Corner(w, d, px, pz, fx, fz);
                            // En la grilla.
                            Comprobar.Expect(System.Math.Abs(((ox / c) - D.Round((ox / c)))), Comprobar.LessThan(1e-9));
                            Comprobar.Expect(System.Math.Abs(((oz / c) - D.Round((oz / c)))), Comprobar.LessThan(1e-9));
                            double g = V2PlanAnchorTestLib._gapTo(px, pz, ox, oz, w, d);
                            Comprobar.Expect(g, Comprobar.GreaterThan(1.0), reason: $"{w}×{d} a={D.S(a)} ({D.S(px)}, {D.S(pz)})");
                            Comprobar.Expect(g, Comprobar.LessThan(2.3), reason: $"{w}×{d} a={D.S(a)} ({D.S(px)}, {D.S(pz)})");
                            // Delante: el centro va hacia donde miras.
                            double cx = ox + ((w * c) / 2L) - px;
                            double cz = oz + ((d * c) / 2L) - pz;
                            Comprobar.Expect(cx * fx + cz * fz, Comprobar.GreaterThan(1.5));
                        }
                    }
                }
            });
            Comprobar.Test("mirando de frente, el borde cercano a 1,5 u", () =>
            {
                var (_, oz) = PlanAnchor.Corner(5L, 5L, 0.0, 0.0, 0.0, 1.0);
                Comprobar.Expect(oz, Comprobar.CloseTo(1.4, 1e-9));
                // 1,5 encajado a 0,7
                var (cx, cz) = PlanAnchor.Center(5L, 5L, 0.0, 0.0, 0.0, 1.0);
                Comprobar.Expect(cx, 0L);
                Comprobar.Expect(cz - ((5L * BaseRules.Cell) / 2L), Comprobar.CloseTo(PlanAnchor.Gap, 1e-9));
            });
            Comprobar.Test("sin dirección, mira hacia +z", () =>
            {
                var (_, cz) = PlanAnchor.Center(2L, 2L, 0.0, 0.0, 0.0, 0.0);
                Comprobar.Expect(cz, Comprobar.GreaterThan(PlanAnchor.Gap));
            });
        });
        Comprobar.Group("Puertas y contorno (construccion.md §9.2)", () =>
        {
            Comprobar.Test("la puerta del Hobbit da afuera en cada giro", () =>
            {
                var bp = Blueprints.Of("hobbit");
                for (long q = 0; q < 4; q++)
                {
                    var (w, d) = bp.SizeTurned(q);
                    var ps = bp.Placed(0.0, 0.0, 0.0, q);
                    var doors = PlanSeat.DoorsOf(ps, w, d, 0.0, 0.0, 0.0);
                    Comprobar.Expect(doors, Comprobar.HasLength(1L), reason: $"giro {q}");
                    (double Cx, double Cz, double Nx, double Nz, double X, double Z) e = (((double Cx, double Cz, double Nx, double Nz, double X, double Z))(object)doors.Single);
                    // La celda de afuera queda fuera de la huella, del lado de n.
                    const double c = 0.7;
                    bool inX = e.Cx > 0L && e.Cx < w * c;
                    bool inZ = e.Cz > 0L && e.Cz < d * c;
                    Comprobar.Expect(inX && inZ, Comprobar.IsFalse);
                    Comprobar.Expect((e.Cx - e.X) * e.Nx + (e.Cz - e.Z) * e.Nz, Comprobar.GreaterThan(0L));
                }
            });
            Comprobar.Test("la escalera de entrada sigue igual con doorsOf", () =>
            {
                var bp = Blueprints.Of("casa_ladrillo");
                // Terreno que baja hacia afuera de todas partes: puerta alta.
                double ground(double x, double z)
                {
                    return (x < 0L || z < 0L || x > 2.8 || z > 2.8) ? -0.4 : 0.0;
                }
                for (long q = 0; q < 4; q++)
                {
                    var seat = PlanSeat.Seat(bp, q, 0.0, 0.0, ground);
                    var stairs = seat.Pieces.Where(((double H, string Type, double X, double Yaw, double Z) p) => p.Type == "escalera");
                    Comprobar.Expect(stairs, Comprobar.IsNotEmpty, reason: $"giro {q}");
                }
            });
            Comprobar.Test("contorno y flecha: malla no vacía, pegada al suelo", () =>
            {
                var bp = Blueprints.Of("hobbit");
                var (w, d) = bp.SizeTurned(0L);
                var doors = PlanSeat.DoorsOf(bp.Placed(0.0, 0.0, 0.0, 0L), w, d, 0.0, 0.0, 0.0);
                double ground(double x, double z)
                {
                    return 0.1 * x;
                }
                var m = PlanMeshes.Outline(w, d, 0.0, 0.0, doors, ground);
                Comprobar.Expect(m.VertexCount, Comprobar.GreaterThan(40L));
                Comprobar.Expect(D.Mod(m.Indices.Length, 3), 0L);
                for (long k = 0; k < m.VertexCount; k++)
                {
                    double x = (double)m.Positions[k * 3];
                    double y = (double)m.Positions[k * 3 + 1];
                    double z = (double)m.Positions[k * 3 + 2];
                    // Sobre el suelo y a menos de un palmo (la flecha toma el más alto
                    // de sus puntos).
                    Comprobar.Expect(y, Comprobar.GreaterThanOrEqualTo(ground(x, z) - 0.2));
                    Comprobar.Expect(y, Comprobar.LessThan(ground(x, z) + 0.3));
                    Comprobar.Expect(double.IsFinite(z), Comprobar.IsTrue);
                }
                // Sin puertas: solo la cinta.
                var bare = PlanMeshes.Outline(w, d, 0.0, 0.0, new DartList<(double Cx, double Cz, double Nx, double Nz, double X, double Z)>(), ground);
                Comprobar.Expect(bare.VertexCount, Comprobar.LessThan(m.VertexCount));
                Comprobar.Expect(BuildGrid.Cell, BaseRules.Cell);
            });
        });
        Comprobar.Group("Casas de tierra (construccion.md §9.2)", () =>
        {
            Comprobar.Test("el Hobbit en pendiente: cimiento de piedra y terraplén", () =>
            {
                var bp = Blueprints.Of("hobbit");
                Comprobar.Expect(bp.Earthy, Comprobar.IsTrue);
                Comprobar.Expect(Blueprints.Of("casa_ladrillo").Earthy, Comprobar.IsFalse);
                // Baja hacia el norte (+z): atrás, el suelo queda bajo el piso.
                double ground(double x, double z)
                {
                    return (-0.12) * z;
                }
                var seat = PlanSeat.Seat(bp, 0L, 0.0, 0.0, ground);
                Comprobar.Expect(seat.Why, Comprobar.IsNull);
                var added = seat.Pieces.Sublist(seat.Pieces.Length - seat.Foundations);
                Comprobar.Expect(added.Where(((double H, string Type, double X, double Yaw, double Z) p) => p.Type == Pieces.BloquePiedra), Comprobar.IsEmpty);
                // Etapa 5b de v3: cimiento de pieza, no bloques de tierra.
                Comprobar.Expect(added.Where(((double H, string Type, double X, double Yaw, double Z) p) => p.Type == Pieces.BloqueTierra), Comprobar.IsEmpty);
                Comprobar.Expect(added.Where(((double H, string Type, double X, double Yaw, double Z) p) => p.Type == Pieces.CimientoPiedra), Comprobar.IsNotEmpty);
                var berm = added.Where(((double H, string Type, double X, double Yaw, double Z) p) => p.Type == Pieces.Loma).ToList();
                Comprobar.Expect(berm, Comprobar.IsNotEmpty);
                const double c = 0.7;
                foreach ((double H, string Type, double X, double Yaw, double Z) p in berm)
                {
                    // Afuera de la huella y nunca en el frente (la puerta da a −z).
                    bool @out = p.X < 0L || p.X > 5L * c || p.Z < 0L || p.Z > 5L * c;
                    Comprobar.Expect(@out, Comprobar.IsTrue);
                    Comprobar.Expect(p.Z, Comprobar.GreaterThan(0L), reason: "el frente queda a la vista");
                    Comprobar.Expect(p.H, (seat.Level - 1) * BuildGrid.Level);
                }
                // Lo de afuera al norte sube hacia la casa (−z: giro π).
                var north = berm.Where(((double H, string Type, double X, double Yaw, double Z) p) => p.Z > 5L * c);
                Comprobar.Expect(north, Comprobar.IsNotEmpty);
                foreach ((double H, string Type, double X, double Yaw, double Z) p in north)
                {
                    Comprobar.Expect(p.Yaw, Comprobar.CloseTo(System.Math.PI, 1e-9));
                }
            });
            Comprobar.Test("en llano no hay terraplén", () =>
            {
                var seat = PlanSeat.Seat(Blueprints.Of("hobbit"), 0L, 0.0, 0.0, (double x, double z) => 0.0);
                Comprobar.Expect(seat.Foundations, 0L);
            });
            Comprobar.Test("la casa de ladrillo sigue con cimiento de piedra", () =>
            {
                var seat = PlanSeat.Seat(Blueprints.Of("casa_ladrillo"), 0L, 0.0, 0.0, (double x, double z) => (-0.12) * z);
                var added = seat.Pieces.Sublist(seat.Pieces.Length - seat.Foundations);
                Comprobar.Expect(added.Where(((double H, string Type, double X, double Yaw, double Z) p) => p.Type == Pieces.BloqueTierra), Comprobar.IsEmpty);
                Comprobar.Expect(added.Where(((double H, string Type, double X, double Yaw, double Z) p) => p.Type == Pieces.Loma), Comprobar.IsEmpty);
            });
        });
        Comprobar.Test("el aviso de terminado concuerda con el género (§9.2)", () =>
        {
            var want = new DartMap<string, string>
            {
                { "hobbit", "construida" },
                { "cabana", "construida" },
                { "casa_ladrillo", "construida" },
                { "torre", "construida" },
                { "plaza_pozo", "construida" },
                { "corral_establo", "construido" },
            };
            foreach (var e in want.Entries)
            {
                Comprobar.Expect(Blueprint.BuiltWord(Blueprints.Of(((string)(object)e.Key)).Name), ((string)(object)e.Value), reason: ((string)(object)e.Key));
            }
            Comprobar.Expect(Blueprint.BuiltWord("Pozo de piedra"), "construido");
            Comprobar.Expect(Blueprint.BuiltWord("Plano 3"), "construido");
        });
    }
}
