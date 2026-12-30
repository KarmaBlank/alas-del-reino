// Traducido de test/features/farm/farm_collision_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Farm;
using Pieces = global::Worldloom.Features.Building.Domain.Pieces;


/// <summary>
/// Suelo liso con una base, lo que choca como en el juego
/// (`PieceRecords.solids` y la gente de `FarmSolids`) y, si hay, el bancal
/// de la huerta como piso.
/// </summary>
public partial class FarmYard : FlightWorld
{
    public readonly BuildBase Base;
    public readonly SceneryObstacles Obstacles = new SceneryObstacles();
    /// <summary>Celdas aradas (i, j).</summary>
    public readonly DartSet<(long, long)> Bed;

    public FarmYard(DartList<PieceRecord> pieces, DartList<(Vector3 At, double Radius)> people = null, DartSet<(long, long)> bed = null, bool border = false)
    {
        people ??= new DartList<(Vector3 At, double Radius)>();
        bed ??= new DartSet<(long, long)>();
        this.Bed = bed;
        this.Base = new BuildBase(1L, Vector3.Create(0.0, FarmCollisionTestLib._r, 0.0), Vector3.Create(0.0, 1.0, 0.0), "");
        Obstacles.Put("base", PieceRecords.Solids(Base, pieces));
        if (border)
        {
            Obstacles.Put("borde", BedBorder.Solids(D.Build(new DartList<long>(), l1_ =>
            {
                foreach (var it2_ in Bed)
                {
                    long i = it2_.Item1;
                    long j = it2_.Item2;
                    l1_.Add(PlotRules.Key(i, j));
                }
            }), ((long Dx, long Dz, long I, long J) e) =>
            {
                var (x, z) = BedBorder.Mid(e);
                return (Along: (e.Dx != 0) ? F.North : F.East, At: F.ToWorld(x, z), Up: F.Up);
            }));
        }
        if (people.IsNotEmpty)
        {
            Obstacles.Put("gente", FarmSolids.Standing(people));
        }
    }

    public BaseFrame F
    {
        get => Base.Frame;
    }

    public double SeaRadius
    {
        get => FarmCollisionTestLib._r - 10L;
    }

    public double SurfaceRadius(Vector3 d)
    {
        (double H, double X, double Z) l = F.ToLocal(d * FarmCollisionTestLib._r);
        if (Bed.Contains(PlotRules.CellOf(l.X, l.Z)))
        {
            return FarmCollisionTestLib._r + PlotRules.BedTop;
        }
        return FarmCollisionTestLib._r;
    }

    public double FloorRadius(Vector3 d)
    {
        return FarmCollisionTestLib._r;
    }

    public bool IsWater(Vector3 d)
    {
        return false;
    }

    public double Updraft(Vector3 p)
    {
        return 0.0;
    }

    public Vector3 ObstaclePush(Vector3 p, double r)
    {
        return Obstacles.Push(p, r);
    }
}
public static partial class FarmCollisionTestLib
{
    public const double _r = 12500.0;

    /// <summary>Una criatura de tierra alta (como `MountTuning.forGenome`).</summary>
    public static FlightTuning TallMount(double seat, double size)
    {
        return new FlightTuning(walkSpeed: 3.5, runSpeed: 8.0, groundOffset: seat, bodyRadius: 0.3 * size, jumpLift: 4.5, stepDownToFall: 0.5 * size, faceTurnRate: 3.0);
    }

    public static PieceRecord PieceOf(string type, double x = 0.0, double z = 0.0, double yaw = 0.0)
    {
        return new PieceRecord(id: 1L, @base: 1L, type: type, x: x, z: z, h: 0.0, yaw: yaw, author: "", born: 0.0);
    }

    /// <summary>
    /// Camina 3 s desde (x, z) de la base hacia (tx, tz) con la física del
    /// juego; devuelve dónde quedó y lo más bajo que pisó.
    /// </summary>
    public static (double Feet, double X, double Z) Walk(FarmYard w, double x, double z, double tx, double tz, FlightTuning tuning = null, double seconds = 3.0)
    {
        tuning ??= new FlightTuning();
        var f = w.F;
        var s = new FlightState(position: f.ToWorld(x, z, tuning.GroundOffset), forward: D.Also(((f.East * (tx - x)) + (f.North * (tz - z))), o3_ => { o3_.Normalize(); }));
        var phys = new FlightPhysics(world: w, abilities: BirdLib.WalkerAbilities, canFly: false, tuning: tuning);
        var dir = s.Forward.Clone();
        double feet = DartDouble.Infinity;
        const double dt = 0.008333333333333333;
        for (long k = 0; k < (seconds / dt); k++)
        {
            phys.Step(s, new FlightInput(walk: dir, boost: true), dt);
            feet = System.Math.Min(feet, f.ToLocal(s.Position).H - tuning.GroundOffset);
        }
        (double H, double X, double Z) l = f.ToLocal(s.Position);
        return (Feet: feet, X: l.X, Z: l.Z);
    }

    public static void MainOf()
    {
        const double half = 1.3475000000000001;
        var mounts = new DartMap<string, FlightTuning>
        {
            { "a pie", new FlightTuning() },
            { "montado (asiento 0,7, tamaño 1)", FarmCollisionTestLib.TallMount(0.7, 1.0) },
            { "montado (asiento 1,1, tamaño 1,6)", FarmCollisionTestLib.TallMount(1.1, 1.6) },
            { "ave en el suelo", new FlightTuning(walkSpeed: 2.0, runSpeed: 5.0, groundOffset: 0.55, bodyRadius: 0.45) },
        };
        foreach (var m in mounts.Entries)
        {
            Comprobar.Group($"Corral, {((string)(object)m.Key)} (granja.md §6.1)", () =>
            {
                var w = new FarmYard(DartList<PieceRecord>.Of(new PieceRecord[] { FarmCollisionTestLib.PieceOf(Pieces.Corral) }));
                Comprobar.Test("la cerca de atrás y la de los lados no se cruzan", () =>
                {
                    Comprobar.Expect(FarmCollisionTestLib.Walk(w, 0.0, (-half) - 1.2, 0.0, 0.0, tuning: ((FlightTuning)(object)m.Value)).Z, Comprobar.LessThan(-half));
                    Comprobar.Expect(FarmCollisionTestLib.Walk(w, (-half) - 1.2, 0.0, 0.0, 0.0, tuning: ((FlightTuning)(object)m.Value)).X, Comprobar.LessThan(-half));
                    Comprobar.Expect(FarmCollisionTestLib.Walk(w, half + 1.2, 0.3, 0.0, 0.3, tuning: ((FlightTuning)(object)m.Value)).X, Comprobar.GreaterThan(half));
                });
                Comprobar.Test("la del frente tampoco, salvo la tranquera", () =>
                {
                    Comprobar.Expect(FarmCollisionTestLib.Walk(w, 1.0, half + 1.2, 1.0, 0.0, tuning: ((FlightTuning)(object)m.Value)).Z, Comprobar.GreaterThan(half));
                    if (((FlightTuning)(object)m.Value).BodyRadius < 0.2)
                    {
                        Comprobar.Expect(FarmCollisionTestLib.Walk(w, 0.0, half + 1.2, 0.0, 0.0, tuning: ((FlightTuning)(object)m.Value)).Z, Comprobar.LessThan(half - 0.5));
                    }
                });
            });
        }
        Comprobar.Group("Comedero y bebedero (§6.1)", () =>
        {
            var w = new FarmYard(DartList<PieceRecord>.Of(new PieceRecord[] { FarmCollisionTestLib.PieceOf(Pieces.Corral) }));
            foreach ((double X0, double X1, double Z0, double Z1) t in FarmSolids.Troughs)
            {
                double cx = (t.X0 + t.X1) / 2L;
                double cz = (t.Z0 + t.Z1) / 2L;
                Comprobar.Test($"a pie no se entra al de x {D.ToStringAsFixed(cx, 2L)}", () =>
                {
                    (double Feet, double X, double Z) end = FarmCollisionTestLib.Walk(w, cx, cz + 1.0, cx, cz - 1L);
                    Comprobar.Expect(end.Z, Comprobar.GreaterThan(t.Z1));
                });
            }
            Comprobar.Test("el ganado los rodea", () =>
            {
                foreach ((double X0, double X1, double Z0, double Z1) t in FarmSolids.Troughs)
                {
                    var (x, z) = FarmSolids.OutOfTroughs((t.X0 + t.X1) / 2L, ((t.Z0 + t.Z1) / 2L) + 0.01, 0.08);
                    bool inside = x > t.X0 - 0.079 && x < t.X1 + 0.079 && z > t.Z0 - 0.079 && z < t.Z1 + 0.079;
                    Comprobar.Expect(inside, Comprobar.IsFalse);
                }
                var walker = new PenWalker(3L, walkSpeed: 0.6);
                for (long k = 0; k < 30L * 600L; k++)
                {
                    walker.Advance(0.0);
                    foreach ((double X0, double X1, double Z0, double Z1) t in FarmSolids.Troughs)
                    {
                        bool inside = walker.X > t.X0 && walker.X < t.X1 && walker.Z > t.Z0 && walker.Z < t.Z1;
                        Comprobar.Expect(inside, Comprobar.IsFalse, reason: $"paso {k}");
                    }
                }
            });
        });
        Comprobar.Group("Establo (§6.1)", () =>
        {
            var w = new FarmYard(DartList<PieceRecord>.Of(new PieceRecord[] { FarmCollisionTestLib.PieceOf(Pieces.Establo) }));
            const double s = 1.4000000000000001;
            foreach (var m in mounts.Entries)
            {
                Comprobar.Test($"{((string)(object)m.Key)}: no se cruza la pared de atrás", () =>
                {
                    Comprobar.Expect(FarmCollisionTestLib.Walk(w, 0.0, (-s) - 1.2, 0.0, 0.0, tuning: ((FlightTuning)(object)m.Value)).Z, Comprobar.LessThan((-s) + 0.05));
                });
            }
            Comprobar.Test("se entra por delante y el comedero no se atraviesa", () =>
            {
                (double Feet, double X, double Z) end = FarmCollisionTestLib.Walk(w, 0.0, s + 1.2, 0.0, -s);
                Comprobar.Expect(end.Z, Comprobar.GreaterThan((s / 2L) * 0.8));
                Comprobar.Expect(end.Z, Comprobar.LessThan(s));
                // Por el costado del comedero sí se pasa al fondo.
                Comprobar.Expect(FarmCollisionTestLib.Walk(w, 0.9, s + 1.2, 0.9, 0.0).Z, Comprobar.LessThan(0.2));
            });
        });
        Comprobar.Group("Ayudantes (§6.1)", () =>
        {
            var f = new BuildBase(1L, Vector3.Create(0.0, FarmCollisionTestLib._r, 0.0), Vector3.Create(0.0, 1.0, 0.0), "").Frame;
            foreach (var it4_ in DartList<(string, double)>.Of(new (string, double)[]
            {
                ("persona contratada", FarmSolids.PersonRadius),
                ("criatura chica", FarmSolids.CreatureRadius(0.7)),
                ("criatura grande", FarmSolids.CreatureRadius(1.8)),
            }))
            {
                var name = it4_.Item1;
                double radius = it4_.Item2;
                foreach (var m in mounts.Entries)
                {
                    Comprobar.Test($"{name}, {((string)(object)m.Key)}: no se atraviesa", () =>
                    {
                        var w = new FarmYard(new DartList<PieceRecord>(), people: DartList<(Vector3 At, double Radius)>.Of(new (Vector3 At, double Radius)[]
                        {
                            (At: f.ToWorld(0.0, 0.0), Radius: radius),
                        }));
                        (double Feet, double X, double Z) end = FarmCollisionTestLib.Walk(w, 0.0, -2.0, 0.0, 2.0, tuning: ((FlightTuning)(object)m.Value));
                        Comprobar.Expect(end.Z, Comprobar.LessThan(0L));
                    });
                }
            }
        });
        Comprobar.Group("Huerta (§6.1)", () =>
        {
            Comprobar.Test(("se pisa el bancal (los pies no se hunden) y las plantas no " + "frenan"), () =>
            {
                var cells = D.Build(new DartSet<(long, long)>(), l5_ =>
                {
                    for (long i = -2; i <= 2; i++)
                    {
                        for (long j = -2; j <= 2; j++)
                        {
                            l5_.Add((i, j));
                        }
                    }
                });
                var w = new FarmYard(new DartList<PieceRecord>(), bed: cells);
                const double c = 0.7;
                (double Feet, double X, double Z) end = FarmCollisionTestLib.Walk(w, 0.0, -1.6, 0.0, 1.6, seconds: 0.8);
                // Cruzó la huerta sin chocar con nada.
                Comprobar.Expect(end.Z, Comprobar.GreaterThan(0L));
                (double Feet, double X, double Z) at = FarmCollisionTestLib.Walk(w, 0.0, -0.1, 0.0, 0.1, seconds: 0.4);
                Comprobar.Expect(at.Feet, Comprobar.CloseTo(PlotRules.BedTop, 0.01));
                Comprobar.Expect(2.5 * c, Comprobar.GreaterThan(1.6));
            });
        });
        Comprobar.Group("Borde de la huerta (§4.7)", () =>
        {
            Comprobar.Test("una celda: tres lados con tabla y la entrada", () =>
            {
                (DartList<(long Dx, long Dz, long I, long J)> Door, DartList<(long Dx, long Dz, long I, long J)> Fence) b = BedBorder.Of(DartList<long>.Of(new long[] { PlotRules.Key(3L, 3L) }));
                Comprobar.Expect(b.Fence, Comprobar.HasLength(3L));
                Comprobar.Expect(b.Door, Comprobar.HasLength(1L));
                // La entrada mira a la casa (el centro de la base, abajo a la
                // izquierda).
                (long Dx, long Dz, long I, long J) d = (((long Dx, long Dz, long I, long J))(object)b.Door.Single);
                Comprobar.Expect(d.Dx + d.Dz, -1L);
            });
            Comprobar.Test("un bancal de 3 × 2: entrada de dos lados seguidos hacia la casa", () =>
            {
                var cells = D.Build(new DartList<long>(), l6_ =>
                {
                    for (long i = 2; i <= 4; i++)
                    {
                        for (long j = 2; j <= 3; j++)
                        {
                            l6_.Add(PlotRules.Key(i, j));
                        }
                    }
                });
                (DartList<(long Dx, long Dz, long I, long J)> Door, DartList<(long Dx, long Dz, long I, long J)> Fence) b = BedBorder.Of(cells);
                Comprobar.Expect(b.Fence.Length + b.Door.Length, 10L);
                Comprobar.Expect(b.Door, Comprobar.HasLength(2L));
                var (d0, d1) = (b.Door[0], b.Door[1]);
                Comprobar.Expect((d0.Dx, d0.Dz), (d1.Dx, d1.Dz));
                Comprobar.Expect(d0.Dx + d0.Dz, -1L);
                // Lo mismo con las celdas en otro orden (igual en todas las PC).
                (DartList<(long Dx, long Dz, long I, long J)> Door, DartList<(long Dx, long Dz, long I, long J)> Fence) again = BedBorder.Of(cells.Reversed);
                Comprobar.Expect(again.Door.ToSet(), b.Door.ToSet());
            });
            Comprobar.Test("dos bancales separados: una entrada cada uno", () =>
            {
                (DartList<(long Dx, long Dz, long I, long J)> Door, DartList<(long Dx, long Dz, long I, long J)> Fence) b = BedBorder.Of(DartList<long>.Of(new long[]
                {
                    PlotRules.Key(2L, 2L),
                    PlotRules.Key(3L, 2L),
                    PlotRules.Key(8L, 8L),
                    PlotRules.Key(8L, 9L),
                }));
                Comprobar.Expect(b.Door, Comprobar.HasLength(4L));
                Comprobar.Expect(b.Fence.Length + b.Door.Length, 12L);
            });
            const double c = 0.7;
            var bed = D.Build(new DartSet<(long, long)>(), l7_ =>
            {
                for (long i = 2; i <= 4; i++)
                {
                    for (long j = 2; j <= 4; j++)
                    {
                        l7_.Add((i, j));
                    }
                }
            });
            var w = new FarmYard(new DartList<PieceRecord>(), bed: bed, border: true);
            var door = BedBorder.Of(D.Build(new DartList<long>(), l8_ =>
            {
                foreach (var it9_ in bed)
                {
                    long i = it9_.Item1;
                    long j = it9_.Item2;
                    l8_.Add(PlotRules.Key(i, j));
                }
            })).Door;
            foreach (var m in mounts.Entries)
            {
                Comprobar.Test($"{((string)(object)m.Key)}: no se cruza por los lados", () =>
                {
                    // Desde el lado de lejos de la casa (+x) y de arriba (+z).
                    Comprobar.Expect(FarmCollisionTestLib.Walk(w, 5L * c + 1.2, 3.5 * c, 0.0, 3.5 * c, tuning: ((FlightTuning)(object)m.Value)).X, Comprobar.GreaterThan(5L * c));
                    Comprobar.Expect(FarmCollisionTestLib.Walk(w, 3.5 * c, 5L * c + 1.2, 3.5 * c, 0.0, tuning: ((FlightTuning)(object)m.Value)).Z, Comprobar.GreaterThan(5L * c));
                });
            }
            foreach (var m in mounts.Entries)
            {
                Comprobar.Test($"{((string)(object)m.Key)}: se entra por la entrada", () =>
                {
                    var (x0, z0) = BedBorder.Mid(door[0]);
                    var (x1, z1) = BedBorder.Mid(door[1]);
                    double mx = (x0 + x1) / 2L;
                    double mz = (z0 + z1) / 2L;
                    double nx = (double)door[0].Dx;
                    double nz = (double)door[0].Dz;
                    (double Feet, double X, double Z) end = FarmCollisionTestLib.Walk(w, mx + nx * 1.2, mz + nz * 1.2, mx - nx * 3L, mz - nz * 3L, seconds: 0.9, tuning: ((FlightTuning)(object)m.Value));
                    Comprobar.Expect(end.X, Comprobar.InInclusiveRange(2L * c, 5L * c));
                    Comprobar.Expect(end.Z, Comprobar.InInclusiveRange(2L * c, 5L * c));
                });
            }
            Comprobar.Test("los animales chicos tampoco pasan", () =>
            {
                // Una gallina (R ≈ 0,05) contra el medio del lado de +x.
                var p = w.F.ToWorld(5L * c + 0.02, 3.5 * c) + (w.F.Up * 0.05);
                Comprobar.Expect(w.Obstacles.Push(p, 0.05), Comprobar.IsNotNull);
            });
        });
    }
}
