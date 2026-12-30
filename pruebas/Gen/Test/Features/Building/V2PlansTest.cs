// Traducido de test/features/building/v2_plans_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Building;
using Inventory = global::Worldloom.Features.Inventory.Domain.Inventory;
using Pieces = global::Worldloom.Features.Building.Domain.Pieces;


/// <summary>
/// Sala de prueba (`construccion.md` §9): el anfitrión decide, dos
/// jugadores aplican.
/// </summary>
public partial class V2PlansTestRoom
{
    public readonly BuildState Host = new BuildState();
    public readonly BuildState Guest = new BuildState();
    public BuildAuthority Authority;

    public V2PlansTestRoom()
    {
        Authority = new BuildAuthority(Host);
    }

    public DartList<DartMap<string, object>> Ask(DartMap<string, object> req)
    {
        var @out = Authority.Handle(D.Build(new DartMap<string, object>(), l1_ =>
        {
            l1_.AddAll(req);
            l1_["j"] = "1";
        }), 100.0);
        foreach (var c in @out)
        {
            Host.Apply(c, me: "1");
            Guest.Apply(c, me: "2");
        }
        return @out;
    }

    /// <summary>
    /// Proyecta [b] girado [q] con la esquina en (ox, oz); funda si hace
    /// falta.
    /// </summary>
    public DartList<DartMap<string, object>> Project(Blueprint b, long q = 0, double ox = 0.0, double oz = 0.0, long? @base = default)
    {
        var at = Vector3.Create(0.0, 12500.0, 0.0);
        return Ask(D.Build(new DartMap<string, object>(), l2_ =>
        {
            l2_["k"] = "proyectar";
            if (@base is { } t3_) l2_["b"] = t3_;
            if (@base is null)
            {
                l2_["fb"] = new DartMap<string, DartList<double>>
                {
                    { "c", BuildStateLib.BuildVecJson(at) },
                    { "u", BuildStateLib.BuildVecJson(at.Normalized()) },
                };
            }
            l2_["nombre"] = b.Name;
            l2_["p"] = D.Build(new DartList<DartList<object>>(), l4_ =>
            {
                foreach ((double H, string Type, double X, double Yaw, double Z) p in b.Placed(ox, oz, 0.0, q))
                {
                    l4_.Add(ScaffoldOfBlueprints.Row(p));
                }
            });
        }));
    }
}
public static partial class V2PlansTestLib
{

    /// <summary>Todo el costo de una lista de piezas.</summary>
    public static DartMap<string, long> _cost(IEnumerable<(double H, string Type, double X, double Yaw, double Z)> ps)
    {
        var @out = new DartMap<string, long>();
        foreach ((double H, string Type, double X, double Yaw, double Z) p in ps)
        {
            foreach (var e in Pieces.Of(p.Type).Cost.Entries)
            {
                @out[((string)(object)e.Key)] = (@out.Get(((string)(object)e.Key)) ?? 0) + D.L(e.Value);
            }
        }
        return @out;
    }

    public static string _slot((double H, string Type, double X, double Yaw, double Z) p)
    {
        var def = Pieces.Of(p.Type);
        return BuildGrid.SlotOfPlaced(def, p.X, p.Z, p.Yaw, p.H);
    }

    public static void MainOf()
    {
        const double c = 0.7;
        Comprobar.Group("Planos del juego (§9.1)", () =>
        {
            Comprobar.Test("seis planos, cada uno en su caja y sin dos piezas en un lugar", () =>
            {
                Comprobar.Expect(Blueprints.All, Comprobar.HasLength(6L));
                foreach (var b in Blueprints.All)
                {
                    Comprobar.Expect(b.Pieces, Comprobar.IsNotEmpty, reason: b.Id);
                    var slots = new DartSet<string>();
                    foreach ((double H, string Type, double X, double Yaw, double Z) p in b.Pieces)
                    {
                        Comprobar.Expect(Pieces.Of(p.Type), Comprobar.IsNotNull, reason: $"{b.Id} {p.Type}");
                        Comprobar.Expect(p.X, Comprobar.InInclusiveRange(-1e-9, b.Width * c + 1e-9), reason: $"{b.Id} {p.Type} x");
                        Comprobar.Expect(p.Z, Comprobar.InInclusiveRange(-1e-9, b.Depth * c + 1e-9), reason: $"{b.Id} {p.Type} z");
                        var s = V2PlansTestLib._slot(p);
                        if (s is not null)
                        {
                            Comprobar.Expect(slots.Add(s), Comprobar.IsTrue, reason: $"{b.Id}: {s} repetido");
                        }
                    }
                }
            });
            Comprobar.Test("girado sigue en la grilla, en su caja y sin repetir", () =>
            {
                foreach (var b in Blueprints.All)
                {
                    for (long q = 0; q < 4; q++)
                    {
                        var (w, d) = b.SizeTurned(q);
                        var ps = b.Placed(0.0, 0.0, 0.0, q);
                        var slots = new DartSet<string>();
                        foreach ((double H, string Type, double X, double Yaw, double Z) p in ps)
                        {
                            Comprobar.Expect(p.X, Comprobar.InInclusiveRange(-1e-6, w * c + 1e-6), reason: $"{b.Id} q{q}");
                            Comprobar.Expect(p.Z, Comprobar.InInclusiveRange(-1e-6, d * c + 1e-6), reason: $"{b.Id} q{q}");
                            var s = V2PlansTestLib._slot(p);
                            if (s is not null)
                            {
                                Comprobar.Expect(slots.Add(s), Comprobar.IsTrue, reason: $"{b.Id} q{q}");
                            }
                        }
                        Comprobar.Expect(slots.Length, b.Pieces.Where(((double H, string Type, double X, double Yaw, double Z) p) => V2PlansTestLib._slot(p) is not null).Length);
                    }
                }
            });
        });
        Comprobar.Group("Andamios (§9.2)", () =>
        {
            Comprobar.Test("proyectar funda la obra y no cobra; el otro jugador lo ve", () =>
            {
                var r = new V2PlansTestRoom();
                var b = Blueprints.Of("cabana");
                var @out = r.Project(b, ox: -0.4, oz: -0.4);
                Comprobar.Expect(@out.Map((System.Func<DartMap<string, object>, object>)((DartMap<string, object> e) => e["k"])), DartList<string>.Of(new string[] { "fundada", "proyectado" }));
                var sc = ((ScaffoldOfBlueprints)(object)r.Host.Scaffolds.Values.Single);
                Comprobar.Expect(sc.Pending.Length, b.Pieces.Length);
                Comprobar.Expect(((ScaffoldOfBlueprints)(object)r.Guest.Scaffolds.Values.Single).Pending.Length, b.Pieces.Length);
                Comprobar.Expect(r.Host.Pieces, Comprobar.IsEmpty);
            });
            Comprobar.Test("construir una pendiente la saca; otra igual ya no vale", () =>
            {
                var r = new V2PlansTestRoom();
                r.Project(Blueprints.Of("cabana"), ox: -0.4, oz: -0.4);
                var sc = ((ScaffoldOfBlueprints)(object)r.Host.Scaffolds.Values.Single);
                var (i, p) = (((long, (double H, string Type, double X, double Yaw, double Z)))(object)sc.Pending.Entries.Map((DartMapEntry<long, (double H, string Type, double X, double Yaw, double Z)> e) => (D.L(e.Key), (((double H, string Type, double X, double Yaw, double Z))(object)e.Value))).First);
                DartMap<string, object> req()
                {
                    return new DartMap<string, object>
                    {
                        { "k", "construir" },
                        { "b", sc.Base },
                        { "a", DartList<long>.Of(new long[] { sc.Id, i }) },
                        { "o", p.Type },
                        { "x", p.X },
                        { "z", p.Z },
                        { "h", p.H },
                        { "g", p.Yaw },
                        { "inv", Pieces.Of(p.Type).Cost },
                        { "cofres", new DartMap<string, object>() },
                    };
                }
                Comprobar.Expect(r.Ask(req()), Comprobar.HasLength(1L));
                Comprobar.Expect(sc.Pending.ContainsKey(i), Comprobar.IsFalse);
                Comprobar.Expect(((PieceRecord)(object)r.Host.Pieces.Values.Single).Type, p.Type);
                Comprobar.Expect(r.Ask(req()), Comprobar.IsEmpty);
            });
            Comprobar.Test("Enter construye todas de una, con un solo pago, y el andamio se va", () =>
            {
                var r = new V2PlansTestRoom();
                var b = Blueprints.Of("torre");
                r.Project(b, ox: -0.4, oz: -0.4);
                var sc = ((ScaffoldOfBlueprints)(object)r.Host.Scaffolds.Values.Single);
                var all = sc.Pending.Keys.ToList();
                var cost = V2PlansTestLib._cost(sc.Pending.Values);
                // Pagando de menos, nada.
                var @short = D.Build(new DartMap<string, long>(), l5_ =>
                {
                    l5_.AddAll(cost);
                    l5_["sillar"] = (cost.Get("sillar") ?? 1) - 1;
                });
                Comprobar.Expect(r.Ask(new DartMap<string, object> { { "k", "construir_todo" }, { "i", sc.Id }, { "x", all }, { "inv", @short } }), Comprobar.IsEmpty);
                var @out = r.Ask(new DartMap<string, object>
                {
                    { "k", "construir_todo" },
                    { "i", sc.Id },
                    { "x", all },
                    { "inv", cost },
                    { "cofres", new DartMap<string, object>() },
                });
                Comprobar.Expect(@out, Comprobar.HasLength(b.Pieces.Length));
                Comprobar.Expect(r.Host.Scaffolds, Comprobar.IsEmpty);
                Comprobar.Expect(r.Guest.Pieces.Length, b.Pieces.Length);
            });
            Comprobar.Test("cada plano del juego se construye entero en una obra vacía", () =>
            {
                foreach (var b in Blueprints.All)
                {
                    var r = new V2PlansTestRoom();
                    r.Project(b, q: 1L, ox: -0.8, oz: -0.8);
                    var sc = ((ScaffoldOfBlueprints)(object)r.Host.Scaffolds.Values.Single);
                    var @out = r.Ask(new DartMap<string, object>
                    {
                        { "k", "construir_todo" },
                        { "i", sc.Id },
                        { "x", sc.Pending.Keys.ToList() },
                        { "inv", V2PlansTestLib._cost(sc.Pending.Values) },
                    });
                    Comprobar.Expect(@out, Comprobar.HasLength(b.Pieces.Length), reason: b.Id);
                }
            });
            Comprobar.Test("quitar el andamio; el guardado lo conserva", () =>
            {
                var r = new V2PlansTestRoom();
                r.Project(Blueprints.Of("hobbit"), ox: -0.8, oz: -0.8);
                var copy = new BuildState();
                copy.LoadJson(r.Host.ToJson());
                var sc = ((ScaffoldOfBlueprints)(object)copy.Scaffolds.Values.Single);
                Comprobar.Expect(sc.Pending.Length, ((ScaffoldOfBlueprints)(object)r.Host.Scaffolds.Values.Single).Pending.Length);
                Comprobar.Expect(sc.Name, "Casa del Hobbit");
                r.Ask(new DartMap<string, object> { { "k", "quitar_andamio" }, { "i", sc.Id } });
                Comprobar.Expect(r.Host.Scaffolds, Comprobar.IsEmpty);
                Comprobar.Expect(r.Guest.Scaffolds, Comprobar.IsEmpty);
            });
        });
        Comprobar.Group("Planos propios (§9.3)", () =>
        {
            Comprobar.Test("capturar una caja y colocarla girada da las mismas piezas", () =>
            {
                var r = new V2PlansTestRoom();
                r.Project(Blueprints.Of("cabana"), ox: 0.0, oz: 0.0);
                var sc = ((ScaffoldOfBlueprints)(object)r.Host.Scaffolds.Values.Single);
                r.Ask(new DartMap<string, object>
                {
                    { "k", "construir_todo" },
                    { "i", sc.Id },
                    { "x", sc.Pending.Keys.ToList() },
                    { "inv", V2PlansTestLib._cost(sc.Pending.Values) },
                });
                var built = D.Build(new DartList<(double H, string Type, double X, double Yaw, double Z)>(), l6_ =>
                {
                    foreach (var p in r.Host.Pieces.Values)
                    {
                        l6_.Add((H: p.H, Type: p.Type, X: p.X, Yaw: p.Yaw, Z: p.Z));
                    }
                });
                var mine = Blueprint.Capture("p1", "Plano 1", built, i0: 0L, j0: 0L, i1: 3L, j1: 1L, lo: 0.0, hi: 1.0);
                Comprobar.Expect(mine.Pieces.Length, built.Length);
                Comprobar.Expect(mine.Width, 4L);
                Comprobar.Expect(mine.Depth, 2L);
                var back = Blueprint.FromJson(mine.ToJson());
                Comprobar.Expect(back.Pieces.Length, mine.Pieces.Length);
                var turned = back.Placed(0.0, 0.0, 0.0, 1L);
                var slots = D.Build(new DartSet<string>(), l7_ =>
                {
                    foreach ((double H, string Type, double X, double Yaw, double Z) p in turned)
                    {
                        l7_.Add(V2PlansTestLib._slot(p));
                    }
                });
                slots.Remove(null);
                Comprobar.Expect(slots.Length, mine.Pieces.Where(((double H, string Type, double X, double Yaw, double Z) p) => V2PlansTestLib._slot(p) is not null).Length);
            });
        });
        Comprobar.Group("Malla unida (§13)", () =>
        {
            Comprobar.Test("suma los triángulos y lleva cada pieza a su lugar", () =>
            {
                var a = PieceMeshes.Build(Pieces.Pared);
                var m = PlanMeshes.Merge(DartList<(string, Matrix4)>.Of(new (string, Matrix4)[]
                {
                    (Pieces.Pared, Matrix4.Identity()),
                    (Pieces.Pared, Matrix4.TranslationValues(10.0, 0.0, 0.0)),
                }));
                Comprobar.Expect(m.TriangleCount, 2 * a.TriangleCount);
                Comprobar.Expect(m.Position(a.VertexCount).X, Comprobar.CloseTo(a.Position(0L).X + 10L, 1e-4));
                for (long i = 0; i < m.VertexCount; i++)
                {
                    Comprobar.Expect(m.Normal(i).Length, Comprobar.CloseTo(1L, 1e-3));
                }
            });
        });
        Comprobar.Group("Fantasma visible (§2)", () =>
        {
            // Signo de (b − a) × (c − a) contra la normal del vértice: el mismo
            // giro en todas las mallas del juego (si no, el motor las descarta).
            double winding(MeshArraysOfMeshArrays m, long t)
            {
                var a = m.Position((long)m.Indices[t * 3]);
                var b = m.Position((long)m.Indices[t * 3 + 1]);
                var cc = m.Position((long)m.Indices[t * 3 + 2]);
                return (b - a).Cross(cc - a).Dot(m.Normal((long)m.Indices[t * 3]));
            }
            Comprobar.Test("el fantasma no hereda el alfa de la marca de superficie", () =>
            {
                var m = PlanMeshes.Opaque(PieceMeshes.Build(Pieces.Suelo));
                for (long i = 3; i < m.Colors.Length; i += 4L)
                {
                    Comprobar.Expect((double)m.Colors[i], 1L);
                }
            });
            Comprobar.Test("la caja de selección asoma sobre el pasto con el giro del juego", () =>
            {
                var box = PlanMeshes.SelectionBox(Vector3.Create(-0.2, 0.0, -0.2), Vector3.Create(0.2, 0.04, 0.2));
                Comprobar.Expect(box.TriangleCount, 12L * 12L);
                double top = -1.0;
                for (long i = 0; i < box.VertexCount; i++)
                {
                    if (box.Position(i).Y > top)
                    {
                        top = box.Position(i).Y;
                    }
                }
                Comprobar.Expect(top, Comprobar.GreaterThanOrEqualTo(0.3));
                var @ref = PieceMeshes.Build(Pieces.Pared);
                double sign = D.Sign(winding(@ref, 0L));
                for (long t = 0; t < box.TriangleCount; t++)
                {
                    Comprobar.Expect(D.Sign(winding(box, t)), sign, reason: $"triángulo {t}");
                }
            });
        });
        Comprobar.Group("Planos prácticos (§9.2, §9.3)", () =>
        {
            const double l = 0.735;
            Comprobar.Test("en llano no lleva cimiento y el piso no queda enterrado", () =>
            {
                var b = Blueprints.Of("cabana");
                var s = PlanSeat.Seat(b, 0L, 0.0, 0.0, (double x, double z) => 0.05);
                Comprobar.Expect(s.Why, Comprobar.IsNull);
                Comprobar.Expect(s.Foundations, 0L);
                Comprobar.Expect(s.Pieces.Length, b.Pieces.Length);
                Comprobar.Expect(s.Level * l, Comprobar.GreaterThanOrEqualTo(0.05 - PlanSeat.Sink));
                // Más alto que un nivel justo: zócalo de cimiento y escalón.
                var up = PlanSeat.Seat(b, 0L, 0.0, 0.0, (double x, double z) => 0.3);
                Comprobar.Expect(up.Level * l, Comprobar.GreaterThanOrEqualTo(0.3 - PlanSeat.Sink));
                Comprobar.Expect(up.Foundations, Comprobar.GreaterThan(0L));
            });
            Comprobar.Test("en una loma suave pone cimiento bajo las celdas bajas", () =>
            {
                var b = Blueprints.Of("cabana");
                // Baja 0,15 u por celda hacia +x (lo que asoma no pasa de
                // [PlanSeat.tallFooting]: más, van pilares).
                var s = PlanSeat.Seat(b, 0L, 0.0, 0.0, (double x, double z) => ((-x) / c) * 0.15);
                Comprobar.Expect(s.Why, Comprobar.IsNull);
                Comprobar.Expect(s.Foundations, Comprobar.GreaterThan(0L));
                var found = s.Pieces.Sublist(s.Pieces.Length - s.Foundations);
                Comprobar.Expect(found.Where(((double H, string Type, double X, double Yaw, double Z) f) => f.Type == PlanSeat.StoneFooting), Comprobar.IsNotEmpty);
                // Una pieza de cimiento por celda (v3: no una pila de bloques).
                var cols = D.Build(new DartSet<string>(), l8_ =>
                {
                    foreach ((double H, string Type, double X, double Yaw, double Z) f in found)
                    {
                        if (f.Type == PlanSeat.StoneFooting)
                        {
                            l8_.Add($"{D.S(f.X)}:{D.S(f.Z)}");
                        }
                    }
                });
                Comprobar.Expect(cols.Length, found.Where(((double H, string Type, double X, double Yaw, double Z) f) => f.Type == PlanSeat.StoneFooting).Length);
                foreach ((double H, string Type, double X, double Yaw, double Z) f in found)
                {
                    // Cimiento o escalón de entrada, siempre bajo el piso.
                    Comprobar.Expect(f.Type, Comprobar.IsIn(DartList<string>.Of(new string[] { PlanSeat.StoneFooting, PlanSeat.StoneStep })));
                    Comprobar.Expect(f.H, Comprobar.LessThan(s.Level * l));
                }
                // Cada cimiento se puede construir: el plano entero no choca.
                var r = new V2PlansTestRoom();
                r.Project(Blueprints.Of("torre"), ox: 3.0, oz: 3.0);
                long @base = D.L(r.Host.Bases.Keys.Single);
                Comprobar.Expect(r.Host.PlanClashes(@base, s.Pieces), Comprobar.IsEmpty);
            });
            Comprobar.Test("muy desnivelado: no va", () =>
            {
                var b = Blueprints.Of("cabana");
                var s = PlanSeat.Seat(b, 0L, 0.0, 0.0, (double x, double z) => (-x) * 3L);
                Comprobar.Expect(s.Why, Comprobar.IsNotNull);
            });
            Comprobar.Test("los caminos van pegados al suelo", () =>
            {
                var b = Blueprints.Of("plaza_pozo");
                double g(double x, double z)
                {
                    return 0.05 * x;
                }
                var s = PlanSeat.Seat(b, 0L, 0.0, 0.0, g);
                var paths = s.Pieces.Where(((double H, string Type, double X, double Yaw, double Z) p) => Pieces.Of(p.Type).IsPath).ToList();
                Comprobar.Expect(paths, Comprobar.IsNotEmpty);
                foreach ((double H, string Type, double X, double Yaw, double Z) p in paths)
                {
                    Comprobar.Expect(p.H, Comprobar.CloseTo(g(p.X, p.Z), 1e-9));
                }
            });
            Comprobar.Test("choca con otro andamio y con lo construido; no se proyecta", () =>
            {
                var r = new V2PlansTestRoom();
                var b = Blueprints.Of("cabana");
                r.Project(b, ox: -0.4, oz: -0.4);
                var sc = ((ScaffoldOfBlueprints)(object)r.Host.Scaffolds.Values.Single);
                var again = b.Placed(-0.4, -0.4, 0.0, 0L);
                var clash = r.Host.PlanClashes(sc.Base, again);
                Comprobar.Expect(clash, Comprobar.IsNotEmpty);
                Comprobar.Expect((((long Index, string Why))(object)clash.First).Why, "Choca con otro andamio");
                // El anfitrión tampoco lo deja.
                Comprobar.Expect(r.Project(b, ox: -0.4, oz: -0.4, @base: sc.Base), Comprobar.IsEmpty);
                // Construido, choca con la pieza.
                r.Ask(new DartMap<string, object>
                {
                    { "k", "construir_todo" },
                    { "i", sc.Id },
                    { "x", sc.Pending.Keys.ToList() },
                    { "inv", V2PlansTestLib._cost(sc.Pending.Values) },
                });
                var c2 = r.Host.PlanClashes(sc.Base, again);
                Comprobar.Expect((((long Index, string Why))(object)c2.First).Why, Comprobar.StartsWith("Choca con "));
                Comprobar.Expect((((long Index, string Why))(object)c2.First).Why, Comprobar.IsNot("Choca con otro andamio"));
                // Al lado sí.
                Comprobar.Expect(r.Host.PlanClashes(sc.Base, b.Placed((-0.4) + 5L * c, -0.4, 0.0, 0L)), Comprobar.IsEmpty);
            });
            Comprobar.Test("clic derecho quita una pendiente; la última se lleva el andamio", () =>
            {
                var r = new V2PlansTestRoom();
                r.Project(Blueprints.Of("torre"), ox: -0.4, oz: -0.4);
                var sc = ((ScaffoldOfBlueprints)(object)r.Host.Scaffolds.Values.Single);
                long n = sc.Pending.Length;
                long first = D.L(sc.Pending.Keys.First);
                Comprobar.Expect(r.Ask(new DartMap<string, object> { { "k", "quitar_pendiente" }, { "i", sc.Id }, { "x", first } }), Comprobar.HasLength(1L));
                Comprobar.Expect(sc.Pending.Length, n - 1);
                Comprobar.Expect(((ScaffoldOfBlueprints)(object)r.Guest.Scaffolds.Values.Single).Pending.Length, n - 1);
                Comprobar.Expect(r.Ask(new DartMap<string, object> { { "k", "quitar_pendiente" }, { "i", sc.Id }, { "x", first } }), Comprobar.IsEmpty);
                foreach (long k in sc.Pending.Keys.ToList())
                {
                    r.Ask(new DartMap<string, object> { { "k", "quitar_pendiente" }, { "i", sc.Id }, { "x", k } });
                }
                Comprobar.Expect(r.Host.Scaffolds, Comprobar.IsEmpty);
                Comprobar.Expect(r.Guest.Scaffolds, Comprobar.IsEmpty);
            });
            Comprobar.Test("Ctrl+C toma todos los niveles de la huella (techo incluido)", () =>
            {
                var b = Blueprints.Of("casa_ladrillo");
                (double Hi, double Lo, double Top) hs = Blueprint.HeightsIn(b.Pieces, 0L, 0L, b.Width - 1, b.Depth - 1).Value;
                Comprobar.Expect(hs.Lo, 0L);
                Comprobar.Expect(hs.Top, Comprobar.GreaterThan(2L * l));
                var mine = Blueprint.Capture("p", "P", b.Pieces, i0: 0L, j0: 0L, i1: b.Width - 1, j1: b.Depth - 1, lo: hs.Lo, hi: hs.Hi);
                Comprobar.Expect(mine.Pieces.Length, b.Pieces.Length);
                Comprobar.Expect(Blueprint.HeightsIn(b.Pieces, 20L, 20L, 21L, 21L), Comprobar.IsNull);
            });
            Comprobar.Test("costo del plano y lo que falta", () =>
            {
                var b = Blueprints.Of("cabana");
                var cost = b.Cost;
                Comprobar.Expect(cost, V2PlansTestLib._cost(b.Pieces));
                var st = new BuildState();
                var inv = new Inventory();
                var (item, n) = (((string)(object)cost.Keys.First), D.L(cost.Values.First));
                inv.Add(item, n - 1);
                var m = st.Missing(cost, inv, null);
                Comprobar.Expect(m.Get(item), 1L);
                Comprobar.Expect(m.Length, cost.Length);
            });
            Comprobar.Test("el cuerpo del fantasma, movido por el marco, cae donde las piezas", () =>
            {
                var b = Blueprints.Of("torre");
                var @base = new BuildBase(1L, Vector3.Create(3.0, 12500.0, -2.0), Vector3.Create(0.1, 1.0, 0.2), "");
                const double ox = 0.8;
                const double oz = -1.2;
                const double oh = 0.84;
                var body = PlanMeshes.PlanBody(b, 1L);
                var m = PlanMeshes.FrameMatrix(@base.Frame);
                m.Multiply(Matrix4.TranslationValues(ox, oh, oz));
                var moved = PlanMeshes.Moved(body, m);
                var @ref = PlanMeshes.Merge(D.Build(new DartList<(string, Matrix4)>(), l9_ =>
                {
                    foreach ((double H, string Type, double X, double Yaw, double Z) p in b.Placed(ox, oz, oh, 1L))
                    {
                        l9_.Add((p.Type, PieceRecords.Matrix(@base, new PieceRecord(id: 0L, @base: 1L, type: p.Type, x: p.X, z: p.Z, h: p.H, yaw: p.Yaw, author: "", born: 0.0))));
                    }
                }));
                Comprobar.Expect(moved.VertexCount, @ref.VertexCount);
                for (long i = 0; i < @ref.VertexCount; i += 37L)
                {
                    Comprobar.Expect(moved.Position(i).DistanceTo(@ref.Position(i)), Comprobar.LessThan(2e-2));
                }
            });
            Comprobar.Test("el corral: asentar y probar choques cabe en el cuadro", () =>
            {
                var b = Blueprints.Of("corral_establo");
                var r = new V2PlansTestRoom();
                r.Project(Blueprints.Of("cabana"), ox: -2.0, oz: -2.0);
                long @base = ((ScaffoldOfBlueprints)(object)r.Host.Scaffolds.Values.Single).Base;
                var sw = new DartStopwatch();
                sw.Start();
                for (long k = 0; k < 20; k++)
                {
                    var s = PlanSeat.Seat(b, D.Mod(k, 4), k * 0.4, 0.0, (double x, double z) => 0.02 * x);
                    r.Host.PlanClashes(@base, s.Pieces);
                }
                double perCell = ((double)sw.ElapsedMicroseconds / 20) / 1000L;
                sw.Reset();
                var body = PlanMeshes.PlanBody(b, 0L);
                double bodyMs = (double)sw.ElapsedMicroseconds / 1000;
                D.Print(($"corral: asentar + choques {D.ToStringAsFixed(perCell, 2L)} ms por " + $"celda; cuerpo {body.TriangleCount} triángulos en " + $"{D.ToStringAsFixed(bodyMs, 1L)} ms (una vez por plano y giro)"));
                Comprobar.Expect(perCell, Comprobar.LessThan(8L));
            });
        });
    }
}
