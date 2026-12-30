// Traducido de test/features/building/v2_collision_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Building;
using Pieces = global::Worldloom.Features.Building.Domain.Pieces;

public static partial class V2CollisionTestLib
{
    public const double _r = 12500.0;
    public const double C = 0.7;
    public const double L = 0.735;

    /// <summary>
    /// Suelo liso con una base encima: sus pisos (como `_updateFloors`) y lo
    /// que choca (como `_syncView`), igual que en el juego.
    /// Las puertas, abiertas salvo [closed] (§7.3).
    /// </summary>
    public static ProbeYard YardOf(DartList<PieceRecord> pieces, bool mounted = false, bool closed = false)
    {
        var @base = new BuildBase(1L, Vector3.Create(0.0, V2CollisionTestLib._r, 0.0), Vector3.Create(0.0, 1.0, 0.0), "");
        var solids = new SceneryObstacles();
        solids.Put("base", PieceRecords.Solids(@base, pieces, open: D.Build(new DartSet<long>(), l1_ =>
        {
            if (!closed)
            {
                foreach (var p in pieces)
                {
                    if (p.Def.Use == PieceUse.Door)
                    {
                        l1_.Add(p.Id);
                    }
                }
            }
        }), groundAt: (double _1, double _2) => 0.0));
        return new ProbeYard(@base, pieces, ground: (Vector3 _1) => V2CollisionTestLib._r, push: solids.Push, mounted: mounted);
    }

    /// <summary>
    /// Una montura de tierra (`mount_tuning.dart`): asiento alto, cuerpo
    /// grande y rápida.
    /// </summary>
    public static FlightTuning LandMount(double seat, double size)
    {
        return new FlightTuning(walkSpeed: 3.5, runSpeed: 8.0, groundOffset: seat, bodyRadius: 0.3 * size, jumpLift: 4.5, stepDownToFall: 0.5 * size, faceTurnRate: 3.0);
    }

    public static PieceRecord PieceOf(string type, double x, double z, double h = 0.0, double yaw = 0.0, long id = 0)
    {
        return new PieceRecord(id: id, @base: 1L, type: type, x: x, z: z, h: h, yaw: yaw, author: "", born: 0.0);
    }

    public static DartList<PieceRecord> Numbered(DartList<PieceRecord> ps)
    {
        return D.Build(new DartList<PieceRecord>(), l2_ =>
        {
            foreach (var it3_ in ps.Indexed)
            {
                long i = it3_.Item1;
                var p = it3_.Item2;
                l2_.Add(new PieceRecord(id: i + 1, @base: 1L, type: p.Type, x: p.X, z: p.Z, h: p.H, yaw: p.Yaw, author: "", born: 0.0));
            }
        });
    }

    /// <summary>Si la trayectoria cruzó la línea z = 0 entre [x0] y [x1].</summary>
    public static bool Crosses((double Feet, bool Fell, double MaxFeet, double MinFeet, double Path, DartList<(double, double, double)> Track, double X, double Z) w, double x0, double x1)
    {
        for (long i = 1; i < w.Track.Length; i++)
        {
            var (ax, az, _) = w.Track[i - 1];
            var (bx, bz, _) = w.Track[i];
            if ((D.Sign(az) == D.Sign(bz)) || (az == 0))
            {
                continue;
            }
            double t = az / (az - bz);
            double x = ax + (bx - ax) * t;
            if (x > x0 && x < x1)
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>Lo más cerca que pasó el centro del cuerpo de (cx, cz), en el plano.</summary>
    public static double Closest((double Feet, bool Fell, double MaxFeet, double MinFeet, double Path, DartList<(double, double, double)> Track, double X, double Z) w, double cx, double cz)
    {
        double best = DartDouble.Infinity;
        foreach (var it4_ in w.Track)
        {
            double x = it4_.Item1;
            double z = it4_.Item2;
            best = System.Math.Min(best, System.Math.Sqrt((x - cx) * (x - cx) + (z - cz) * (z - cz)));
        }
        return best;
    }

    /// <summary>Camina (o corre) con la física de verdad (`probeWalk`).</summary>
    public static (double Feet, bool Fell, double MaxFeet, double MinFeet, double Path, DartList<(double, double, double)> Track, double X, double Z) Run(ProbeYard yard, double x, double z, double dirX, double dirZ, double seconds = 3.0, bool boost = true, double h = 0.0, FlightTuning tuning = null, double? jumpAt = default, double? reach = default)
    {
        tuning ??= new FlightTuning();
        return ObraProbeLib.ProbeWalk(yard, x, z, dirX, dirZ, seconds: seconds, boost: boost, h: h, tuning: tuning, jumpAt: jumpAt, reach: reach);
    }

    /// <summary>Lo más lejos que llegó en z.</summary>
    public static double MaxZ((double Feet, bool Fell, double MaxFeet, double MinFeet, double Path, DartList<(double, double, double)> Track, double X, double Z) w)
    {
        return w.Track.Map(((double, double, double) t) => t.Item2).Reduce(System.Math.Max);
    }

    public static void MainOf()
    {
        // Una pieza de borde sobre z = 0 (corre en x, de 0 a c).
        const double edgeX = 0.35;
        // Las de borde que cierran el paso, por su alto.
        var closed = DartList<string>.Unmodifiable(new string[]
        {
            Pieces.Pared,
            Pieces.ParedPiedra,
            Pieces.ParedSillar,
            Pieces.ParedLadrillo,
            Pieces.ParedAdobe,
            Pieces.MediaPared,
            Pieces.MediaParedSillar,
            Pieces.Hastial,
            Pieces.HastialLadrillo,
            Pieces.Ventana,
            Pieces.VentanaSillar,
            Pieces.VentanaLadrillo,
            Pieces.VentanaRedonda,
            Pieces.Cerca,
            Pieces.VallaTablas,
            Pieces.Baranda,
            Pieces.MuroBajo,
        });
        Comprobar.Group("No se atraviesa (§7.1)", () =>
        {
            foreach (var type in closed)
            {
                foreach (var it5_ in DartList<(string, FlightTuning)>.Of(new (string, FlightTuning)[]
                {
                    ("a pie", new FlightTuning()),
                    ("montado bajo", V2CollisionTestLib.LandMount(0.55, 0.8)),
                    ("montado alto", V2CollisionTestLib.LandMount(1.3, 1.6)),
                }))
                {
                    var who = it5_.Item1;
                    var tuning = it5_.Item2;
                    Comprobar.Test($"{type}, {who}: de frente, de lado y en diagonal", () =>
                    {
                        bool mounted = tuning.GroundOffset > 0.2;
                        // Una hilera larga: de lado se resbala, pero no da la vuelta.
                        var yard = V2CollisionTestLib.YardOf(V2CollisionTestLib.Numbered(D.Build(new DartList<PieceRecord>(), l6_ =>
                        {
                            for (long i = -12; i <= 12; i++)
                            {
                                l6_.Add(V2CollisionTestLib.PieceOf(type, edgeX + i * V2CollisionTestLib.C, 0.0));
                            }
                        })), mounted: mounted);
                        foreach (double off in DartList<double>.Of(new double[] { -0.25, 0.0, 0.25 }))
                        {
                            foreach (var it7_ in DartList<(double, double)>.Of(new (double, double)[] { (0.0, 1.0), (0.6, 0.8), (-0.6, 0.8) }))
                            {
                                double dx = it7_.Item1;
                                double dz = it7_.Item2;
                                foreach (double side in DartList<double>.Of(new double[] { -1.0, 1.0 }))
                                {
                                    (double Feet, bool Fell, double MaxFeet, double MinFeet, double Path, DartList<(double, double, double)> Track, double X, double Z) w = V2CollisionTestLib.Run(yard, edgeX + off - dx * 1.2, (-side) * 1.5 * dz, dx, side * dz, seconds: 1.2, tuning: tuning);
                                    Comprobar.Expect(V2CollisionTestLib.Crosses(w, (-12L) * V2CollisionTestLib.C, 13L * V2CollisionTestLib.C), Comprobar.IsFalse, reason: ($"{type} {who} desde {((side > 0L) ? "adelante" : "atrás")} " + $"off {D.S(off)} dir ({D.S(dx)}, {D.S(dz)})"));
                                }
                            }
                        }
                    });
                }
            }
            foreach (var type in DartList<string>.Of(new string[]
            {
                Pieces.Poste,
                Pieces.Columna,
                Pieces.Mesa,
                Pieces.Cofre,
                Pieces.Horno,
                Pieces.MesaCantero,
                Pieces.Banco,
                Pieces.MesaComer,
                Pieces.Altar,
            }))
            {
                Comprobar.Test($"{type}: no se camina a través", () =>
                {
                    var def = Pieces.Of(type);
                    double x = (def.Snap == Snap.Vertex) ? V2CollisionTestLib.C : 0.5;
                    var yard = V2CollisionTestLib.YardOf(DartList<PieceRecord>.Of(new PieceRecord[] { V2CollisionTestLib.PieceOf(type, x, 0.0) }));
                    foreach (bool boost in DartList<bool>.Of(new bool[] { false, true }))
                    {
                        (double Feet, bool Fell, double MaxFeet, double MinFeet, double Path, DartList<(double, double, double)> Track, double X, double Z) w = V2CollisionTestLib.Run(yard, x, -1.2, 0.0, 1.0, seconds: 1.5, boost: boost);
                        // El cuerpo (0,15) no se mete en el mueble: se frena o lo rodea.
                        Comprobar.Expect(V2CollisionTestLib.Closest(w, x, 0.0), Comprobar.GreaterThan(def.Radius + 0.1), reason: type);
                    }
                });
            }
            foreach (var type in DartList<string>.Of(new string[]
            {
                Pieces.BloquePiedra,
                Pieces.BloqueTierra,
                Pieces.MedioMadera,
                Pieces.MedioSillar,
            }))
            {
                foreach (bool mounted in DartList<bool>.Of(new bool[] { false, true }))
                {
                    Comprobar.Test(($"{type}{(mounted ? ", montado" : "")}: ni se cruza ni se sube " + "caminando"), () =>
                    {
                        // Una hilera: de frente no se rodea.
                        var yard = V2CollisionTestLib.YardOf(V2CollisionTestLib.Numbered(D.Build(new DartList<PieceRecord>(), l8_ =>
                        {
                            for (long i = -4; i <= 4; i++)
                            {
                                l8_.Add(V2CollisionTestLib.PieceOf(type, (i + 0.5) * V2CollisionTestLib.C, V2CollisionTestLib.C / 2L));
                            }
                        })), mounted: mounted);
                        FlightTuning tuning = mounted ? V2CollisionTestLib.LandMount(1.0, 1.2) : new FlightTuning();
                        foreach (double off in DartList<double>.Of(new double[] { -0.2, 0.0, 0.2 }))
                        {
                            (double Feet, bool Fell, double MaxFeet, double MinFeet, double Path, DartList<(double, double, double)> Track, double X, double Z) w = V2CollisionTestLib.Run(yard, (V2CollisionTestLib.C / 2L) + off, -1.2, 0.0, 1.0, seconds: 1.5, tuning: tuning);
                            Comprobar.Expect(V2CollisionTestLib.MaxZ(w), Comprobar.LessThan(V2CollisionTestLib.C / 2L), reason: $"{type} off {D.S(off)}");
                            Comprobar.Expect(w.MaxFeet, Comprobar.LessThan(0.1), reason: $"{type} off {D.S(off)}");
                        }
                    });
                }
            }
            Comprobar.Test("puertas cerradas: no se pasa, ni a pie ni montado (§7.3)", () =>
            {
                foreach (var type in DartList<string>.Of(new string[] { Pieces.Puerta, Pieces.PuertaRedonda }))
                {
                    foreach (bool mounted in DartList<bool>.Of(new bool[] { false, true }))
                    {
                        var yard = V2CollisionTestLib.YardOf(V2CollisionTestLib.Numbered(D.Build(new DartList<PieceRecord>(), l9_ =>
                        {
                            for (long i = -5; i <= 5; i++)
                            {
                                l9_.Add(V2CollisionTestLib.PieceOf((i == 0) ? type : Pieces.Pared, edgeX + i * V2CollisionTestLib.C, 0.0));
                            }
                        })), mounted: mounted, closed: true);
                        FlightTuning tuning = mounted ? V2CollisionTestLib.LandMount(1.0, 1.2) : new FlightTuning();
                        foreach (double side in DartList<double>.Of(new double[] { -1.0, 1.0 }))
                        {
                            foreach (bool boost in DartList<bool>.Of(new bool[] { false, true }))
                            {
                                (double Feet, bool Fell, double MaxFeet, double MinFeet, double Path, DartList<(double, double, double)> Track, double X, double Z) w = V2CollisionTestLib.Run(yard, edgeX, (-side) * 1.2, 0.0, side, seconds: 1.5, boost: boost, tuning: tuning);
                                Comprobar.Expect(w.Z * side, Comprobar.LessThan(0L), reason: $"{type} {D.S(mounted)}");
                            }
                        }
                    }
                }
            });
            Comprobar.Test("puertas y arco: se pasa por el medio, no por el marco", () =>
            {
                foreach (var type in DartList<string>.Of(new string[] { Pieces.Puerta, Pieces.PuertaRedonda, Pieces.Arco }))
                {
                    var yard = V2CollisionTestLib.YardOf(V2CollisionTestLib.Numbered(D.Build(new DartList<PieceRecord>(), l10_ =>
                    {
                        for (long i = -5; i <= 5; i++)
                        {
                            l10_.Add(V2CollisionTestLib.PieceOf((i == 0) ? type : Pieces.Pared, edgeX + i * V2CollisionTestLib.C, 0.0));
                        }
                    })));
                    foreach (double side in DartList<double>.Of(new double[] { -1.0, 1.0 }))
                    {
                        foreach (bool boost in DartList<bool>.Of(new bool[] { false, true }))
                        {
                            (double Feet, bool Fell, double MaxFeet, double MinFeet, double Path, DartList<(double, double, double)> Track, double X, double Z) w = V2CollisionTestLib.Run(yard, edgeX, (-side) * 1.2, 0.0, side, seconds: 1.5, boost: boost);
                            Comprobar.Expect(w.Z * side, Comprobar.GreaterThan(0.6), reason: $"{type} pasa");
                            // Por el marco o la unión con la pared: no.
                            foreach (double off in DartList<double>.Of(new double[] { 0.3, 0.37, 0.45, -0.37 }))
                            {
                                (double Feet, bool Fell, double MaxFeet, double MinFeet, double Path, DartList<(double, double, double)> Track, double X, double Z) m = V2CollisionTestLib.Run(yard, edgeX + off, (-side) * 1.2, 0.0, side, seconds: 1.2, boost: boost);
                                // Puede resbalar hacia el hueco y pasar por él (el cuerpo,
                                // a < 0,2 del medio); fuera del hueco, no.
                                double o = D.Sign(off);
                                Comprobar.Expect(V2CollisionTestLib.Crosses(m, System.Math.Min(edgeX + o * 0.2, edgeX + o * 0.8), System.Math.Max(edgeX + o * 0.2, edgeX + o * 0.8)), Comprobar.IsFalse, reason: $"{type} marco {D.S(off)}");
                            }
                        }
                    }
                }
            });
            Comprobar.Test("pisos y techos: saltando desde abajo no se pasa", () =>
            {
                foreach (var type in DartList<string>.Of(new string[]
                {
                    Pieces.Suelo,
                    Pieces.SueloPiedra,
                    Pieces.SueloSillar,
                    Pieces.SueloLadrillo,
                    Pieces.BloquePiedra,
                    Pieces.Techo,
                    Pieces.TechoTablas,
                    Pieces.TechoTejas,
                    Pieces.Loma,
                }))
                {
                    DartList<PieceRecord> ps = new DartList<PieceRecord>();
                    for (long i = -1; i <= 1; i++)
                    {
                        for (long j = -1; j <= 1; j++)
                        {
                            // Los techos van del nivel de las paredes (se dibujan desde
                            // h + un nivel); los pisos, en el nivel 1.
                            bool roof = Pieces.Of(type).Walk == WalkShape.Roof;
                            ps.Add(V2CollisionTestLib.PieceOf(type, (i + 0.5) * V2CollisionTestLib.C, (j + 0.5) * V2CollisionTestLib.C, h: roof ? 0.0 : V2CollisionTestLib.L));
                        }
                    }
                    var yard = V2CollisionTestLib.YardOf(V2CollisionTestLib.Numbered(ps));
                    foreach (var it11_ in DartList<(double, double)>.Of(new (double, double)[]
                    {
                        (V2CollisionTestLib.C / 2L, V2CollisionTestLib.C / 2L),
                        (0.0, 0.0),
                        (V2CollisionTestLib.C * 0.9, V2CollisionTestLib.C / 2L),
                    }))
                    {
                        double x = it11_.Item1;
                        double z = it11_.Item2;
                        (double Feet, bool Fell, double MaxFeet, double MinFeet, double Path, DartList<(double, double, double)> Track, double X, double Z) w = V2CollisionTestLib.Run(yard, x, z, 0.0, 1.0, seconds: 1.5, boost: false, jumpAt: 0.05);
                        // Da la cabeza y vuelve a caer (sin subirse encima).
                        Comprobar.Expect(w.MaxFeet, Comprobar.LessThan(V2CollisionTestLib.L - 0.05), reason: $"{type} en ({D.S(x)}, {D.S(z)})");
                        Comprobar.Expect(w.Feet, Comprobar.LessThan(0.05), reason: $"{type}: vuelve al suelo");
                    }
                }
            });
        });
        Comprobar.Test("todo suelo se pisa: un piso alto de cada material sostiene", () =>
        {
            foreach (var def in Pieces.All)
            {
                if (def.Category != PieceCategory.Floors)
                {
                    continue;
                }
                var yard = V2CollisionTestLib.YardOf(V2CollisionTestLib.Numbered(D.Build(new DartList<PieceRecord>(), l12_ =>
                {
                    for (long i = 0; i < 4; i++)
                    {
                        l12_.Add(V2CollisionTestLib.PieceOf(def.Id, (i + 0.5) * V2CollisionTestLib.C, V2CollisionTestLib.C / 2L, h: V2CollisionTestLib.L));
                    }
                })));
                (double Feet, bool Fell, double MaxFeet, double MinFeet, double Path, DartList<(double, double, double)> Track, double X, double Z) w = V2CollisionTestLib.Run(yard, 0.2, V2CollisionTestLib.C / 2L, 1.0, 0.0, seconds: 2.0, reach: 2L * V2CollisionTestLib.C, boost: false, h: V2CollisionTestLib.L + WalkSurfaces.SlabTop);
                Comprobar.Expect(w.MinFeet, Comprobar.GreaterThan(V2CollisionTestLib.L - 0.01), reason: def.Id);
            }
        });
        Comprobar.Group("Escaleras (§7)", () =>
        {
            // Escalera en la celda (0, 0) que sube hacia [yaw] (0: +z).
            DartList<PieceRecord> flight(double yaw, bool walls = false, bool floor = false)
            {
                // El piso de arriba en la celda a la que sube la escalera, y el de
                // abajo antes de su pie.
                var (ux, uz) = (((long, long))(GridSnap.Quarter(yaw) switch
                {
                    0 => (0L, 1L),
                    1 => (-1L, 0L),
                    2 => (0L, -1L),
                    _ => (1L, 0L),
                }));
                var ps = D.Build(new DartList<PieceRecord>(), l14_ =>
                {
                    l14_.Add(V2CollisionTestLib.PieceOf(Pieces.Escalera, V2CollisionTestLib.C / 2L, V2CollisionTestLib.C / 2L, yaw: yaw));
                    for (long k = 1; k <= 3; k++)
                    {
                        l14_.Add(V2CollisionTestLib.PieceOf(Pieces.Suelo, (0.5 + ux * k) * V2CollisionTestLib.C, (0.5 + uz * k) * V2CollisionTestLib.C, h: V2CollisionTestLib.L));
                    }
                    if (floor)
                    {
                        l14_.AddAll(DartList<PieceRecord>.Of(new PieceRecord[]
                        {
                            V2CollisionTestLib.PieceOf(Pieces.Suelo, V2CollisionTestLib.C / 2L, V2CollisionTestLib.C / 2L),
                            V2CollisionTestLib.PieceOf(Pieces.Suelo, (0.5 - ux) * V2CollisionTestLib.C, (0.5 - uz) * V2CollisionTestLib.C),
                        }));
                    }
                    if (walls)
                    {
                        foreach (double h in DartList<double>.Of(new double[] { 0.0, V2CollisionTestLib.L }))
                        {
                            if (ux == 0)
                            {
                                l14_.AddAll(DartList<PieceRecord>.Of(new PieceRecord[]
                                {
                                    V2CollisionTestLib.PieceOf(Pieces.Pared, 0.0, V2CollisionTestLib.C / 2L, h: h, yaw: System.Math.PI / 2L),
                                    V2CollisionTestLib.PieceOf(Pieces.Pared, V2CollisionTestLib.C, V2CollisionTestLib.C / 2L, h: h, yaw: System.Math.PI / 2L),
                                }));
                            }
                            else
                            {
                                l14_.AddAll(DartList<PieceRecord>.Of(new PieceRecord[]
                                {
                                    V2CollisionTestLib.PieceOf(Pieces.Pared, V2CollisionTestLib.C / 2L, 0.0, h: h),
                                    V2CollisionTestLib.PieceOf(Pieces.Pared, V2CollisionTestLib.C / 2L, V2CollisionTestLib.C, h: h),
                                }));
                            }
                        }
                    }
                });
                return V2CollisionTestLib.Numbered(ps);
            }
            foreach (long q in DartList<long>.Of(new long[] { 0L, 1L, 2L, 3L }))
            {
                foreach (var it15_ in DartList<(string, bool, bool)>.Of(new (string, bool, bool)[]
                {
                    ("en el suelo", false, false),
                    ("entre paredes", true, false),
                    ("sobre un piso", false, true),
                }))
                {
                    var name = it15_.Item1;
                    bool walls = it15_.Item2;
                    bool floor = it15_.Item3;
                    Comprobar.Test($"giro {q}, {name}: se sube y se baja caminando", () =>
                    {
                        double yaw = (q * System.Math.PI) / 2L;
                        var yard = V2CollisionTestLib.YardOf(flight(yaw, walls: walls, floor: floor));
                        var (ux, uz) = (((double, double))(q switch
                        {
                            0 => (0.0, 1.0),
                            1 => (-1.0, 0.0),
                            2 => (0.0, -1.0),
                            _ => (1.0, 0.0),
                        }));
                        foreach (bool boost in DartList<bool>.Of(new bool[] { false, true }))
                        {
                            // Desde 1 celda antes del pie, hacia arriba.
                            double x0 = (V2CollisionTestLib.C / 2L) - ux * V2CollisionTestLib.C * 1.4;
                            double z0 = (V2CollisionTestLib.C / 2L) - uz * V2CollisionTestLib.C * 1.4;
                            (double Feet, bool Fell, double MaxFeet, double MinFeet, double Path, DartList<(double, double, double)> Track, double X, double Z) up = V2CollisionTestLib.Run(yard, x0, z0, ux, uz, seconds: 4.0, reach: 3.2 * V2CollisionTestLib.C, boost: boost, h: floor ? 0.06 : 0.0);
                            Comprobar.Expect(up.Feet, Comprobar.CloseTo(V2CollisionTestLib.L + WalkSurfaces.SlabTop, 0.03), reason: $"arriba (corre: {D.S(boost)})");
                            Comprobar.Expect(up.Fell, Comprobar.IsFalse, reason: "sin caerse al subir");
                            // Y de vuelta, desde el piso de arriba.
                            double sx = (V2CollisionTestLib.C / 2L) + ux * V2CollisionTestLib.C * 2.2;
                            double sz = (V2CollisionTestLib.C / 2L) + uz * V2CollisionTestLib.C * 2.2;
                            (double Feet, bool Fell, double MaxFeet, double MinFeet, double Path, DartList<(double, double, double)> Track, double X, double Z) down = V2CollisionTestLib.Run(yard, sx, sz, -ux, -uz, seconds: 4.0, reach: 3.4 * V2CollisionTestLib.C, boost: boost, h: V2CollisionTestLib.L + WalkSurfaces.SlabTop);
                            Comprobar.Expect(down.Feet, Comprobar.LessThan(floor ? 0.08 : 0.02), reason: $"abajo (corre: {D.S(boost)})");
                            Comprobar.Expect(down.Fell, Comprobar.IsFalse, reason: "sin caerse al bajar");
                            Comprobar.Expect(down.Path, Comprobar.GreaterThan(2.2 * V2CollisionTestLib.C), reason: "no se traba");
                        }
                    });
                }
            }
            Comprobar.Test("de costado no se atraviesa la parte alta", () =>
            {
                var yard = V2CollisionTestLib.YardOf(DartList<PieceRecord>.Of(new PieceRecord[]
                {
                    V2CollisionTestLib.PieceOf(Pieces.Escalera, V2CollisionTestLib.C / 2L, V2CollisionTestLib.C / 2L),
                }));
                (double Feet, bool Fell, double MaxFeet, double MinFeet, double Path, DartList<(double, double, double)> Track, double X, double Z) w = V2CollisionTestLib.Run(yard, -1.0, V2CollisionTestLib.C * 0.8, 1.0, 0.0, seconds: 1.5);
                Comprobar.Expect(w.X, Comprobar.LessThan(V2CollisionTestLib.C / 2L), reason: "no sale del otro lado");
            });
            Comprobar.Test("a un bloque desde la escalera, sin trabarse", () =>
            {
                var yard = V2CollisionTestLib.YardOf(V2CollisionTestLib.Numbered(DartList<PieceRecord>.Of(new PieceRecord[]
                {
                    V2CollisionTestLib.PieceOf(Pieces.Escalera, V2CollisionTestLib.C / 2L, V2CollisionTestLib.C / 2L),
                    V2CollisionTestLib.PieceOf(Pieces.BloquePiedra, V2CollisionTestLib.C / 2L, V2CollisionTestLib.C * 1.5),
                    V2CollisionTestLib.PieceOf(Pieces.BloquePiedra, V2CollisionTestLib.C / 2L, V2CollisionTestLib.C * 2.5),
                })));
                (double Feet, bool Fell, double MaxFeet, double MinFeet, double Path, DartList<(double, double, double)> Track, double X, double Z) w = V2CollisionTestLib.Run(yard, V2CollisionTestLib.C / 2L, -V2CollisionTestLib.C, 0.0, 1.0, seconds: 4.0, reach: 3.3 * V2CollisionTestLib.C, boost: false);
                Comprobar.Expect(w.Feet, Comprobar.CloseTo(V2CollisionTestLib.L, 0.03));
                Comprobar.Expect(w.Z, Comprobar.GreaterThan(V2CollisionTestLib.C * 2L));
            });
        });
        Comprobar.Group("Uniones: no se traba (§7.1)", () =>
        {
            Comprobar.Test("a lo largo de una pared de 5 tramos, rozándola", () =>
            {
                var yard = V2CollisionTestLib.YardOf(V2CollisionTestLib.Numbered(D.Build(new DartList<PieceRecord>(), l17_ =>
                {
                    for (long i = 0; i < 5; i++)
                    {
                        l17_.Add(V2CollisionTestLib.PieceOf(Pieces.ParedPiedra, (i + 0.5) * V2CollisionTestLib.C, 0.0));
                    }
                })));
                // En diagonal contra la pared: se resbala a lo largo.
                (double Feet, bool Fell, double MaxFeet, double MinFeet, double Path, DartList<(double, double, double)> Track, double X, double Z) w = V2CollisionTestLib.Run(yard, -0.4, -0.3, 1.0, 0.5, seconds: 2.0, boost: false);
                Comprobar.Expect(w.Z, Comprobar.LessThan(0L));
                Comprobar.Expect(w.X, Comprobar.GreaterThan(4L * V2CollisionTestLib.C), reason: "se resbala hasta el final");
            });
            Comprobar.Test("por un pasillo de piso alto de 4 celdas, sin caer", () =>
            {
                var yard = V2CollisionTestLib.YardOf(V2CollisionTestLib.Numbered(D.Build(new DartList<PieceRecord>(), l18_ =>
                {
                    for (long i = 0; i < 4; i++)
                    {
                        for (long j = 0; j < 2; j++)
                        {
                            l18_.Add(V2CollisionTestLib.PieceOf(Pieces.Suelo, (i + 0.5) * V2CollisionTestLib.C, (j + 0.5) * V2CollisionTestLib.C, h: V2CollisionTestLib.L));
                        }
                    }
                    for (long i = 0; i < 4; i++)
                    {
                        l18_.Add(V2CollisionTestLib.PieceOf(Pieces.BloquePiedra, (i + 0.5) * V2CollisionTestLib.C, (-0.5) * V2CollisionTestLib.C));
                    }
                })));
                foreach (var it19_ in DartList<(double, double)>.Of(new (double, double)[] { (1.0, 0.0), (1.0, 0.3) }))
                {
                    double dx = it19_.Item1;
                    double dz = it19_.Item2;
                    (double Feet, bool Fell, double MaxFeet, double MinFeet, double Path, DartList<(double, double, double)> Track, double X, double Z) w = V2CollisionTestLib.Run(yard, 0.2, 0.3, dx, dz, seconds: 0.6, boost: false, h: V2CollisionTestLib.L + WalkSurfaces.SlabTop);
                    Comprobar.Expect(w.Fell, Comprobar.IsFalse);
                    Comprobar.Expect(w.MinFeet, Comprobar.GreaterThan(V2CollisionTestLib.L - 0.01));
                }
            });
            Comprobar.Test("en una esquina interior no se cuela", () =>
            {
                var yard = V2CollisionTestLib.YardOf(V2CollisionTestLib.Numbered(DartList<PieceRecord>.Of(new PieceRecord[]
                {
                    V2CollisionTestLib.PieceOf(Pieces.Pared, V2CollisionTestLib.C / 2L, 0.0),
                    V2CollisionTestLib.PieceOf(Pieces.Pared, 0.0, V2CollisionTestLib.C / 2L, yaw: System.Math.PI / 2L),
                })));
                (double Feet, bool Fell, double MaxFeet, double MinFeet, double Path, DartList<(double, double, double)> Track, double X, double Z) w = V2CollisionTestLib.Run(yard, V2CollisionTestLib.C, V2CollisionTestLib.C, -1.0, -1.0);
                Comprobar.Expect(w.X, Comprobar.GreaterThan(0L));
                Comprobar.Expect(w.Z, Comprobar.GreaterThan(0L));
            });
            Comprobar.Test("dentro de una casa: entra por la puerta y recorre sin trabarse", () =>
            {
                DartList<PieceRecord> ps = new DartList<PieceRecord>();
                for (long i = 0; i < 3; i++)
                {
                    for (long j = 0; j < 3; j++)
                    {
                        ps.Add(V2CollisionTestLib.PieceOf(Pieces.Suelo, (i + 0.5) * V2CollisionTestLib.C, (j + 0.5) * V2CollisionTestLib.C));
                    }
                    ps.Add(V2CollisionTestLib.PieceOf((i == 1) ? Pieces.Puerta : Pieces.Pared, (i + 0.5) * V2CollisionTestLib.C, 0.0));
                    ps.Add(V2CollisionTestLib.PieceOf(Pieces.Pared, (i + 0.5) * V2CollisionTestLib.C, 3L * V2CollisionTestLib.C));
                    ps.Add(V2CollisionTestLib.PieceOf(Pieces.Pared, 0.0, (i + 0.5) * V2CollisionTestLib.C, yaw: System.Math.PI / 2L));
                    ps.Add(V2CollisionTestLib.PieceOf(Pieces.Pared, 3L * V2CollisionTestLib.C, (i + 0.5) * V2CollisionTestLib.C, yaw: System.Math.PI / 2L));
                }
                var yard = V2CollisionTestLib.YardOf(V2CollisionTestLib.Numbered(ps));
                (double Feet, bool Fell, double MaxFeet, double MinFeet, double Path, DartList<(double, double, double)> Track, double X, double Z) w = V2CollisionTestLib.Run(yard, 1.5 * V2CollisionTestLib.C, -1.0, 0.0, 1.0, seconds: 3.0, boost: false);
                Comprobar.Expect(w.Z, Comprobar.GreaterThan(2L * V2CollisionTestLib.C));
                Comprobar.Expect(w.Z, Comprobar.LessThan(3L * V2CollisionTestLib.C));
            });
        });
    }
}
