// Traducido de test/features/building/v2_scale_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Building;
using Pieces = global::Worldloom.Features.Building.Domain.Pieces;

public static partial class V2ScaleTestLib
{

    /// <summary>Escala de la obra para el viajero de 0,49 u (`construccion.md` §3.1).</summary>
    public static void MainOf()
    {
        const double traveler = 0.49;
        const double c = 0.7;
        const double l = 0.735;
        Comprobar.Group("Escala ×1,75 (§3.1)", () =>
        {
            Comprobar.Test("celda, nivel y piezas del tamaño del viajero", () =>
            {
                Comprobar.Expect(c, Comprobar.CloseTo(0.4 * BaseRules.Scale, 1e-9));
                Comprobar.Expect(l, Comprobar.CloseTo(0.42 * BaseRules.Scale, 1e-9));
                // Una pared es 1,5× el viajero.
                Comprobar.Expect(Pieces.Of(Pieces.Pared).Height, Comprobar.GreaterThan(1.4 * traveler));
                // La malla de la pared llega al nivel y ocupa la celda.
                var m = PieceMeshes.Build(Pieces.Pared);
                double top = 0.0;
                double wide = 0.0;
                for (long i = 0; i < m.VertexCount; i++)
                {
                    var p = m.Position(i);
                    if (p.Y > top)
                    {
                        top = p.Y;
                    }
                    if (System.Math.Abs(p.X) > wide)
                    {
                        wide = System.Math.Abs(p.X);
                    }
                }
                Comprobar.Expect(top, Comprobar.CloseTo(l, 0.02));
                // Llega al borde de la celda (los postes asoman un poco).
                Comprobar.Expect(wide, Comprobar.InInclusiveRange((c / 2L) - 0.01, (c / 2L) + 0.1 * BaseRules.Scale));
            });
            Comprobar.Test("por las puertas pasa el viajero (sus postes, afuera del hueco)", () =>
            {
                foreach (var door in DartList<string>.Of(new string[] { Pieces.Puerta, Pieces.PuertaRedonda }))
                {
                    var b = new BuildBase(1L, Vector3.Create(0.0, 12500.0, 0.0), Vector3.Create(0.0, 1.0, 0.0), "");
                    var rec = new PieceRecord(id: 1L, @base: 1L, type: door, x: 0.0, z: 0.0, h: 0.0, yaw: 0.0, author: "", born: 0.0);
                    // Abierta (cerrada, la hoja tapa el hueco, §7.3).
                    float[] s = PieceRecords.Solids(b, DartList<PieceRecord>.Of(new PieceRecord[] { rec }), open: DartSet<long>.Of(new long[] { 1L }));
                    // Obstacle: centro (3), eje (3), radio, medio largo, achate.
                    double gap = DartDouble.Infinity;
                    for (long k = 0; k + 9 <= s.Length; k += 9L)
                    {
                        double along = ((double)s[k] - b.Frame.Center.X) * b.Frame.East.X + ((double)s[k + 1] - b.Frame.Center.Y) * b.Frame.East.Y + ((double)s[k + 2] - b.Frame.Center.Z) * b.Frame.East.Z;
                        // El dintel queda arriba del viajero (más de 0,6 u).
                        double up = ((double)s[k] - b.Frame.Center.X) * b.Frame.Up.X + ((double)s[k + 1] - b.Frame.Center.Y) * b.Frame.Up.Y + ((double)s[k + 2] - b.Frame.Center.Z) * b.Frame.Up.Z;
                        if (up > 0.6)
                        {
                            continue;
                        }
                        double free = System.Math.Abs(along) - (double)s[k + 6] - (double)s[k + 7];
                        if (free < gap)
                        {
                            gap = free;
                        }
                    }
                    // Medio hueco libre: más que el radio del cuerpo (0,1).
                    Comprobar.Expect(gap, Comprobar.GreaterThan(0.15), reason: door);
                }
            });
            Comprobar.Test("los muebles crecen ×1,5", () =>
            {
                var d = Pieces.Of(Pieces.Cofre);
                Comprobar.Expect(d.Radius, Comprobar.CloseTo(d.ModelRadius * 1.5, 1e-9));
                Comprobar.Expect(Pieces.Of(Pieces.Pared).Scale, BaseRules.Scale);
            });
        });
        Comprobar.Group("Se sube con el paso del viajero (§7)", () =>
        {
            (double H, long Id, WalkShape Shape, double X, double Yaw, double Z) wp(string type, double yaw = 0.0)
            {
                return (H: 0.0, Id: 1L, Shape: Pieces.Of(type).Walk, X: c / 2L, Yaw: yaw, Z: c / 2L);
            }
            Comprobar.Test("suelo, camino y escalera sí; medio bloque y bloque no", () =>
            {
                Comprobar.Expect(WalkSurfaces.TopOf(wp(Pieces.Suelo), c / 2L, c / 2L), Comprobar.LessThan(WalkSurfaces.StepUp));
                Comprobar.Expect(Pieces.Of(Pieces.CaminoTierra).Height, Comprobar.LessThan(WalkSurfaces.StepUp));
                Comprobar.Expect(WalkSurfaces.TopOf(wp(Pieces.MedioMadera), c / 2L, c / 2L), Comprobar.GreaterThan(WalkSurfaces.StepUp));
                // La escalera arranca a ras y sube pareja hasta un nivel.
                (double H, long Id, WalkShape Shape, double X, double Yaw, double Z) st = wp(Pieces.Escalera);
                double low = WalkSurfaces.TopOf(st, c / 2L, 0.001).Value;
                Comprobar.Expect(low, Comprobar.LessThan(WalkSurfaces.StepUp));
                double prev = low;
                for (double z = 0.05; z < c; z += 0.05)
                {
                    double t = WalkSurfaces.TopOf(st, c / 2L, z).Value;
                    Comprobar.Expect(t - prev, Comprobar.LessThan(WalkSurfaces.StepUp));
                    prev = t;
                }
                Comprobar.Expect(prev, Comprobar.CloseTo(l, 0.08));
            });
            Comprobar.Test("cada escalera de los planos se pisa: la sube un paso", () =>
            {
                var surf = new WalkSurfaces(D.Build(new DartList<(double H, long Id, WalkShape Shape, double X, double Yaw, double Z)>(), l1_ =>
                {
                    foreach (var it2_ in Blueprints.Of("casa_ladrillo").Pieces.Indexed)
                    {
                        long i = it2_.Item1;
                        (double H, string Type, double X, double Yaw, double Z) p = it2_.Item2;
                        l1_.Add((H: p.H, Id: i, Shape: Pieces.Of(p.Type).Walk, X: p.X, Yaw: p.Yaw, Z: p.Z));
                    }
                }));
                // Escalera en (3, 0), sube al este: del suelo al piso alto.
                double y = 0.5 * c;
                double feet = 0.0;
                for (double x = 3L * c - 0.1; x < 4L * c - 0.02; x += 0.02)
                {
                    double? f = surf.FloorAt(x, y, feet);
                    if (f is not null)
                    {
                        feet = f.Value;
                    }
                }
                Comprobar.Expect(feet, Comprobar.CloseTo(l, 0.08));
            });
        });
        Comprobar.Group("Planos que sirven de casa (§9.1)", () =>
        {
            // Celdas del piso 0 que tapa algo (muebles, escaleras, bloques).
            DartSet<(long, long)> busy(Blueprint b)
            {
                var @out = new DartSet<(long, long)>();
                foreach ((double H, string Type, double X, double Yaw, double Z) p in b.Pieces)
                {
                    var d = Pieces.Of(p.Type);
                    if (p.H > 0.06)
                    {
                        continue;
                    }
                    long i = D.Floor((p.X / c));
                    long j = D.Floor((p.Z / c));
                    if (d.Snap == Snap.Free)
                    {
                        // El mueble y su radio.
                        foreach (var it3_ in DartList<(long, long)>.Of(new (long, long)[] { (-1L, -1L), (-1L, 1L), (1L, -1L), (1L, 1L) }))
                        {
                            long dx = it3_.Item1;
                            long dz = it3_.Item2;
                            @out.Add((D.Floor(((p.X + dx * d.Radius) / c)), D.Floor(((p.Z + dz * d.Radius) / c))));
                        }
                    }
                    else if ((d.Snap == Snap.Cell) && ((d.Walk == WalkShape.Block) || (d.Walk == WalkShape.HalfBlock) || (d.Walk == WalkShape.Stair)))
                    {
                        @out.Add((i, j));
                    }
                }
                return @out;
            }
            foreach (var id in DartList<string>.Of(new string[] { "hobbit", "cabana", "casa_ladrillo" }))
            {
                Comprobar.Test($"{id}: puerta despejada, cofre y lugar para lecho y fogata", () =>
                {
                    var b = Blueprints.Of(id);
                    var taken = busy(b);
                    // Puerta en la orilla, con su celda de adentro libre.
                    var doors = b.Pieces.Where(((double H, string Type, double X, double Yaw, double Z) p) => ((Pieces.Of(p.Type) is { } t4_ ? t4_.Use : default(PieceUse)) == PieceUse.Door) && p.H < 0.06);
                    Comprobar.Expect(doors, Comprobar.IsNotEmpty);
                    foreach ((double H, string Type, double X, double Yaw, double Z) p in doors)
                    {
                        long i = D.Floor((p.X / c));
                        long j = D.Round((p.Z / c));
                        (long, long) inside = (j <= 0) ? (i, 0L) : (i, j - 1);
                        Comprobar.Expect(taken.Contains(inside), Comprobar.IsFalse, reason: $"{id}: entrada");
                    }
                    Comprobar.Expect(b.Pieces.Any(((double H, string Type, double X, double Yaw, double Z) p) => p.Type == Pieces.Cofre), Comprobar.IsTrue);
                    // Nada sólido de piso en el nivel 0 que no sea mueble o escalera:
                    // el techo queda a un nivel entero.
                    long free = 0;
                    for (long i = 0; i < b.Width; i++)
                    {
                        for (long j = 0; j < b.Depth; j++)
                        {
                            if (!taken.Contains((i, j)))
                            {
                                free++;
                            }
                        }
                    }
                    Comprobar.Expect(free, Comprobar.GreaterThanOrEqualTo(3L), reason: id);
                });
            }
            Comprobar.Test("el Hobbit mide 5 × 5 y su domo va encima de las paredes", () =>
            {
                var b = Blueprints.Of("hobbit");
                Comprobar.Expect((b.Width, b.Depth), (5L, 5L));
                foreach ((double H, string Type, double X, double Yaw, double Z) p in b.Pieces.Where(((double H, string Type, double X, double Yaw, double Z) p2) => p2.Type == Pieces.Loma))
                {
                    Comprobar.Expect(Pieces.Of(p.Type).Layer, CellLayer.Roof);
                }
                foreach ((double H, string Type, double X, double Yaw, double Z) p in b.Pieces.Where(((double H, string Type, double X, double Yaw, double Z) p2) => p2.Type == Pieces.BloqueTierra))
                {
                    Comprobar.Expect(p.H, Comprobar.CloseTo(l, 1e-9));
                }
            });
            Comprobar.Test("una puerta alta lleva escalón de entrada que sube hacia ella", () =>
            {
                var b = Blueprints.Of("cabana");
                // Afuera del frente (z < 0) el suelo está 0,4 abajo.
                double g(double x, double z)
                {
                    return (z < 0L) ? -0.4 : 0.0;
                }
                var s = PlanSeat.Seat(b, 0L, 0.0, 0.0, g);
                Comprobar.Expect(s.Why, Comprobar.IsNull);
                (double H, string Type, double X, double Yaw, double Z) st = (((double H, string Type, double X, double Yaw, double Z))(object)s.Pieces.Where(((double H, string Type, double X, double Yaw, double Z) p) => p.Type == PlanSeat.StoneStep).Single);
                Comprobar.Expect(st.Z, Comprobar.LessThan(0L));
                Comprobar.Expect(st.H, Comprobar.CloseTo((s.Level - 1) * l, 1e-9));
                (double H, long Id, WalkShape Shape, double X, double Yaw, double Z) w = (H: st.H, Id: 1L, Shape: WalkShape.Stair, X: st.X, Yaw: st.Yaw, Z: st.Z);
                double far = WalkSurfaces.TopOf(w, st.X, st.Z - (c / 2L) + 0.01).Value;
                double near = WalkSurfaces.TopOf(w, st.X, st.Z + (c / 2L) - 0.01).Value;
                Comprobar.Expect(near, Comprobar.GreaterThan(far));
                Comprobar.Expect(near, Comprobar.CloseTo(s.Level * l, 0.05));
                // Al costado (puerta al oeste) también sube hacia la casa.
                var turned = PlanSeat.Seat(b, 1L, 0.0, 0.0, (double x, double z) => (x > 1.4) ? -0.4 : 0.0);
                foreach ((double H, string Type, double X, double Yaw, double Z) p in turned.Pieces.Where(((double H, string Type, double X, double Yaw, double Z) p2) => p2.Type == PlanSeat.StoneStep))
                {
                    (double H, long Id, WalkShape Shape, double X, double Yaw, double Z) w2 = (H: p.H, Id: 2L, Shape: WalkShape.Stair, X: p.X, Yaw: p.Yaw, Z: p.Z);
                    double a = WalkSurfaces.TopOf(w2, p.X - (c / 2L) + 0.01, p.Z).Value;
                    double z = WalkSurfaces.TopOf(w2, p.X + (c / 2L) - 0.01, p.Z).Value;
                    Comprobar.Expect(a, Comprobar.GreaterThan(z), reason: "sube hacia −x, la casa");
                }
            });
        });
        Comprobar.Group("Migración de guardados (§10)", () =>
        {
            DartMap<string, object> old()
            {
                return new DartMap<string, object>
                {
                    { "v", 1L },
                    { "seq", 3L },
                    { "next", 10L },
                    { "bases", DartList<DartMap<string, object>>.Of(new DartMap<string, object>[]
                    {
                        new DartMap<string, object>
                        {
                            { "b", 1L },
                            { "c", DartList<double>.Of(new double[] { 0.0, 12500.0, 0.0 }) },
                            { "u", DartList<double>.Of(new double[] { 0.0, 1.0, 0.0 }) },
                            { "nombre", "Vieja" },
                        },
                    }) },
                    { "piezas", DartList<DartMap<string, object>>.Of(new DartMap<string, object>[]
                    {
                        new DartMap<string, object>
                        {
                            { "i", 2L },
                            { "b", 1L },
                            { "o", Pieces.Pared },
                            { "x", 0.2 },
                            { "z", 0.4 },
                            { "h", 0.42 },
                            { "g", 0.0 },
                            { "j", "1" },
                            { "t", 0.0 },
                        },
                    }) },
                    { "deshacer", DartList<DartMap<string, object>>.Of(new DartMap<string, object>[]
                    {
                        new DartMap<string, object>
                        {
                            { "e", 3L },
                            { "c", true },
                            { "p", new DartMap<string, object>
                            {
                                { "i", 2L },
                                { "b", 1L },
                                { "o", Pieces.Pared },
                                { "x", 0.2 },
                                { "z", 0.4 },
                                { "h", 0.42 },
                                { "g", 0.0 },
                            } },
                        },
                    }) },
                    { "andamios", DartList<DartMap<string, object>>.Of(new DartMap<string, object>[]
                    {
                        new DartMap<string, object>
                        {
                            { "i", 4L },
                            { "b", 1L },
                            { "nombre", "Cabaña" },
                            { "p", new DartMap<string, DartList<object>>
                            {
                                { "0", DartList<object>.Of(new object[] { Pieces.Suelo, 0.6, 0.2, 0.0, 0.0 }) },
                            } },
                        },
                    }) },
                };
            }
            Comprobar.Test("un guardado viejo crece ×1,75 alrededor del centro de su base", () =>
            {
                var s = new BuildState();
                s.LoadJson(old());
                var p = s.Pieces[2L];
                Comprobar.Expect(p.X, Comprobar.CloseTo(0.35, 1e-9));
                Comprobar.Expect(p.Z, Comprobar.CloseTo(0.7, 1e-9));
                Comprobar.Expect(p.H, Comprobar.CloseTo(l, 1e-9));
                // La misma celda y el mismo nivel que antes.
                Comprobar.Expect(p.Slot, BuildGrid.SlotOfPlaced(p.Def, 0.35, 0.7, 0.0, l));
                Comprobar.Expect(((UndoEntry)(object)s.Undo.Single).Piece.X, Comprobar.CloseTo(0.35, 1e-9));
                Comprobar.Expect(s.Scaffolds[4L].Pending.Get(0L).Value.X, Comprobar.CloseTo(1.05, 1e-9));
            });
            Comprobar.Test("no se aplica dos veces", () =>
            {
                var once = new BuildState();
                once.LoadJson(old());
                var json = once.ToJson();
                Comprobar.Expect(json["v"], BuildState.FormatVersion);
                var twice = new BuildState();
                twice.LoadJson(json);
                Comprobar.Expect(twice.Pieces[2L].X, Comprobar.CloseTo(0.35, 1e-9));
                Comprobar.Expect(BuildState.Migrate(json), Comprobar.Same(json));
            });
            Comprobar.Test("un plano propio sin versión crece; uno nuevo no", () =>
            {
                var rows = DartList<DartList<object>>.Of(new DartList<object>[]
                {
                    DartList<object>.Of(new object[] { Pieces.Pared, 0.2, 0.4, 0.42, 0.0 }),
                });
                var oldPlan = Blueprint.FromJson(new DartMap<string, object> { { "id", "p" }, { "nombre", "P" }, { "w", 1L }, { "d", 1L }, { "p", rows } });
                Comprobar.Expect((((double H, string Type, double X, double Yaw, double Z))(object)oldPlan.Pieces.Single).X, Comprobar.CloseTo(0.35, 1e-9));
                var again = Blueprint.FromJson(oldPlan.ToJson());
                Comprobar.Expect((((double H, string Type, double X, double Yaw, double Z))(object)again.Pieces.Single).X, Comprobar.CloseTo(0.35, 1e-9));
            });
        });
    }
}
