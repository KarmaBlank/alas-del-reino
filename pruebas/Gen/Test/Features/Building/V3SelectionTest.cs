// Traducido de test/features/building/v3_selection_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Building;
using Pieces = global::Worldloom.Features.Building.Domain.Pieces;

public static partial class V3SelectionTestLib
{

    /// <summary>
    /// Modo construcción (`construccion_v3.md` §7): la selección, los planos
    /// copiados con sus huecos y la obra entera por apoyo.
    /// </summary>
    public static void MainOf()
    {
        const double c = 0.7;
        const double l = 0.735;
        long door = ((((WallHoles.Bit(0L, 1L) | WallHoles.Bit(0L, 2L)) | WallHoles.Bit(1L, 1L)) | WallHoles.Bit(1L, 2L)) | WallHoles.Bit(2L, 1L)) | WallHoles.Bit(2L, 2L);
        long glassWindow = (WallHoles.Bit(2L, 1L) | WallHoles.Bit(2L, 2L)) * 0x10001;
        (double H, string Type, double X, double Yaw, double Z) pp(string t, double x, double z, double h, double yaw = 0.0)
        {
            return (H: h, Type: t, X: x, Yaw: yaw, Z: z);
        }
        Comprobar.Group("planos con huecos", () =>
        {
            Comprobar.Test("fromPieces: relativo a la celda y nivel más bajos, con máscaras", () =>
            {
                var bp = Blueprint.FromPieces("c", "Copia", DartList<((double H, string Type, double X, double Yaw, double Z), long)>.Of(new ((double H, string Type, double X, double Yaw, double Z), long)[]
                {
                    (pp(Pieces.Suelo, 3.5 * c, 2.5 * c, l), 0L),
                    (pp(Pieces.ParedPiedra, 3.5 * c, 3L * c, l), door),
                    (pp(Pieces.Pared, 4L * c, 2.5 * c, l, 1.5707963), glassWindow),
                }));
                Comprobar.Expect(bp.Width, 1L);
                Comprobar.Expect(bp.Depth, 1L);
                Comprobar.Expect((((double H, string Type, double X, double Yaw, double Z))(object)bp.Pieces.First).X, Comprobar.CloseTo(0.5 * c, 1e-9));
                Comprobar.Expect((((double H, string Type, double X, double Yaw, double Z))(object)bp.Pieces.First).H, Comprobar.CloseTo(0L, 1e-9));
                Comprobar.Expect(bp.Masks, new DartMap<long, long> { { 1L, door }, { 2L, glassWindow } });
            });
            Comprobar.Test("el plano guarda los huecos (v 3) y los lee; uno de v2 sin ellos", () =>
            {
                var bp = new Blueprint("p", "P", 1L, 1L, DartList<(double H, string Type, double X, double Yaw, double Z)>.Of(new (double H, string Type, double X, double Yaw, double Z)[]
                {
                    pp(Pieces.ParedPiedra, 0.5 * c, 0.0, 0.0),
                    pp(Pieces.Suelo, 0.5 * c, 0.5 * c, 0.0),
                }), masks: new DartMap<long, long> { { 0L, door } });
                var j = bp.ToJson();
                Comprobar.Expect(j["v"], 3L);
                var back = Blueprint.FromJson(j);
                Comprobar.Expect(back.Masks, new DartMap<long, long> { { 0L, door } });
                // Una máscara que no vale (fila entera) no se lee.
                var bad = Blueprint.FromJson(D.Build(new DartMap<string, object>(), l1_ =>
                {
                    l1_.AddAll(j);
                    l1_["p"] = DartList<DartList<object>>.Of(new DartList<object>[]
                    {
                        DartList<object>.Of(new object[] { Pieces.ParedPiedra, 0.5 * c, 0L, 0L, 0L, 0xFL }),
                    });
                }));
                Comprobar.Expect(bad.Masks, Comprobar.IsEmpty);
            });
            Comprobar.Test("capture (Ctrl+C por esquinas) se lleva los huecos", () =>
            {
                var bp = Blueprint.Capture("x", "X", DartList<(double H, string Type, double X, double Yaw, double Z)>.Of(new (double H, string Type, double X, double Yaw, double Z)[]
                {
                    pp(Pieces.ParedPiedra, 0.5 * c, 0.0, 0.0),
                    pp(Pieces.Suelo, 5.5 * c, 0.5 * c, 0.0),
                    pp(Pieces.Pared, 1.5 * c, 0.0, 0.0),
                }), i0: 0L, j0: 0L, i1: 1L, j1: 0L, lo: 0.0, hi: 0.0, masks: DartList<long>.Of(new long[] { door, 0L, glassWindow }));
                Comprobar.Expect(bp.Pieces.Length, 2L);
                Comprobar.Expect(bp.Masks, new DartMap<long, long> { { 0L, door }, { 1L, glassWindow } });
            });
            Comprobar.Test("el andamio guarda los huecos y la pared se construye con ellos", () =>
            {
                var host = new BuildState();
                var auth = new BuildAuthority(host);
                var at = Vector3.Create(4000.0, 11000.0, 5000.0).Normalized() * 12500.0;
                var plan = new Blueprint("p", "P", 1L, 1L, DartList<(double H, string Type, double X, double Yaw, double Z)>.Of(new (double H, string Type, double X, double Yaw, double Z)[]
                {
                    pp(Pieces.Suelo, 0.5 * c, 0.5 * c, 0.0),
                    pp(Pieces.ParedPiedra, 0.5 * c, 0.0, 0.0),
                }), masks: new DartMap<long, long> { { 1L, door } });
                void run(DartMap<string, object> req)
                {
                    foreach (var ch in auth.Handle(D.Build(new DartMap<string, object>(), l2_ =>
                    {
                        l2_.AddAll(req);
                        l2_["j"] = "1";
                    }), 100.0))
                    {
                        host.Apply(ch, me: "1");
                    }
                }
                run(new DartMap<string, object>
                {
                    { "k", "proyectar" },
                    { "fb", new DartMap<string, DartList<double>>
                    {
                        { "c", BuildStateLib.BuildVecJson(at) },
                        { "u", BuildStateLib.BuildVecJson(at.Normalized()) },
                    } },
                    { "nombre", "P" },
                    { "p", D.Build(new DartList<DartList<object>>(), l3_ =>
                    {
                        foreach (var it4_ in plan.Pieces.Indexed)
                        {
                            long i = it4_.Item1;
                            (double H, string Type, double X, double Yaw, double Z) p = it4_.Item2;
                            l3_.Add(ScaffoldOfBlueprints.Row(p, plan.Masks.Get(i) ?? 0));
                        }
                    }) },
                });
                var sc = ((ScaffoldOfBlueprints)(object)host.Scaffolds.Values.Single);
                Comprobar.Expect(sc.Masks, new DartMap<long, long> { { 1L, door } });
                // Se guarda y se lee con la máscara.
                Comprobar.Expect(ScaffoldOfBlueprints.FromJson(sc.ToJson()).Masks, new DartMap<long, long> { { 1L, door } });
                var cost = new DartMap<string, long>();
                foreach ((double H, string Type, double X, double Yaw, double Z) p in sc.Pending.Values)
                {
                    foreach (var e in Pieces.Of(p.Type).Cost.Entries)
                    {
                        cost[((string)(object)e.Key)] = (cost.Get(((string)(object)e.Key)) ?? 0) + D.L(e.Value);
                    }
                }
                run(new DartMap<string, object>
                {
                    { "k", "construir_todo" },
                    { "i", sc.Id },
                    { "x", sc.Pending.Keys.ToList() },
                    { "inv", cost },
                    { "cofres", new DartMap<string, object>() },
                });
                var wall = host.Pieces.Values.FirstWhere((PieceRecord p) => p.Type == Pieces.ParedPiedra);
                Comprobar.Expect(wall.Mask, door);
                var floor = host.Pieces.Values.FirstWhere((PieceRecord p) => p.Type == Pieces.Suelo);
                Comprobar.Expect(floor.Mask, 0L);
            });
        });
        Comprobar.Test("la caja arrastrada elige lo que cae dentro, todos los niveles", () =>
        {
            var st = new BuildState();
            long id = 0;
            void put(string t, double x, double z, double h)
            {
                var p = new PieceRecord(id: (++id), @base: 1L, type: t, x: x, z: z, h: h, yaw: 0.0, author: "", born: 0.0);
                st.Pieces[p.Id] = p;
            }
            put(Pieces.Suelo, 0.5 * c, 0.5 * c, 0.0);
            put(Pieces.Suelo, 0.5 * c, 0.5 * c, l);
            put(Pieces.Pared, 0.5 * c, 0.0, 0.0);
            put(Pieces.Suelo, 3.5 * c, 0.5 * c, 0.0);
            Comprobar.Expect(st.PiecesInBox(1L, 0.0, 0.0, c, c), DartSet<long>.Of(new long[] { 1L, 2L, 3L }));
            Comprobar.Expect(st.PiecesInBox(1L, 4L * c, c, 0.0, 0.0), DartSet<long>.Of(new long[] { 1L, 2L, 3L, 4L }));
            Comprobar.Expect(st.PiecesInBox(2L, 0.0, 0.0, c, c), Comprobar.IsEmpty);
        });
        Comprobar.Test("doble clic: la obra entera son las piezas unidas por apoyo", () =>
        {
            long id = 0;
            PieceRecord rec(string t, double x, double z, double h, double yaw = 0.0)
            {
                return new PieceRecord(id: id++, @base: 1L, type: t, x: x, z: z, h: h, yaw: yaw, author: "", born: 0.0);
            }
            var house = DartList<PieceRecord>.Of(new PieceRecord[]
            {
                rec(Pieces.Suelo, 0.5 * c, 0.5 * c, 0.0),
                rec(Pieces.Pared, 0.5 * c, 0.0, 0.0),
                rec(Pieces.Pared, 0.5 * c, 0.0, l),
            });
            // Otra, lejos: no entra.
            var shed = DartList<PieceRecord>.Of(new PieceRecord[] { rec(Pieces.Suelo, 6.5 * c, 6.5 * c, 0.0) });
            var s = new BuildSupport(D.Build(new DartList<PieceRecord>(), l5_ =>
            {
                l5_.AddAll(house);
                l5_.AddAll(shed);
            }), (double _1, double _2) => 0.0);
            Comprobar.Expect(s.Connected(((PieceRecord)(object)house.Last).Id), D.Build(new DartSet<long>(), l6_ =>
            {
                foreach (var p in house)
                {
                    l6_.Add(p.Id);
                }
            }));
            Comprobar.Expect(s.Connected(((PieceRecord)(object)shed.Single).Id), DartSet<long>.Of(new long[] { ((PieceRecord)(object)shed.Single).Id }));
        });
        Comprobar.Test("doble clic: los cimientos que se tocan no unen dos obras", () =>
        {
            long id = 0;
            PieceRecord rec(string t, double x, double z, double h, double yaw = 0.0)
            {
                return new PieceRecord(id: id++, @base: 1L, type: t, x: x, z: z, h: h, yaw: yaw, author: "", born: 0.0);
            }
            // La casa A en la celda (1, 0) sobre su bloque; la B al lado, un nivel
            // más abajo, sobre el suyo. Solo se tocan los bloques y el bloque de A
            // con el piso de B (antes el doble clic se traía las dos).
            var a = DartList<PieceRecord>.Of(new PieceRecord[]
            {
                rec(Pieces.BloquePiedra, 1.5 * c, 0.5 * c, -l),
                rec(Pieces.Suelo, 1.5 * c, 0.5 * c, 0.0),
                rec(Pieces.Pared, c, 0.5 * c, 0.0, System.Math.PI / 2L),
            });
            var b = DartList<PieceRecord>.Of(new PieceRecord[]
            {
                rec(Pieces.BloquePiedra, 2.5 * c, 0.5 * c, (-2L) * l),
                rec(Pieces.Suelo, 2.5 * c, 0.5 * c, -l),
                rec(Pieces.Pared, 3L * c, 0.5 * c, -l, System.Math.PI / 2L),
            });
            var s = new BuildSupport(D.Build(new DartList<PieceRecord>(), l7_ =>
            {
                l7_.AddAll(a);
                l7_.AddAll(b);
            }), (double _1, double _2) => (-2L) * l);
            Comprobar.Expect(s.Connected(a[2].Id), D.Build(new DartSet<long>(), l8_ =>
            {
                foreach (var p in a)
                {
                    l8_.Add(p.Id);
                }
            }));
            Comprobar.Expect(s.Connected(b[2].Id), D.Build(new DartSet<long>(), l9_ =>
            {
                foreach (var p in b)
                {
                    l9_.Add(p.Id);
                }
            }));
            // Del bloque: la obra que está parada encima.
            Comprobar.Expect(s.Connected(a[0].Id), D.Build(new DartSet<long>(), l10_ =>
            {
                foreach (var p in a)
                {
                    l10_.Add(p.Id);
                }
            }));
            // Una pila de bloques bajo un piso es de esa obra.
            var pile = DartList<PieceRecord>.Of(new PieceRecord[]
            {
                rec(Pieces.BloquePiedra, 6.5 * c, 6.5 * c, (-2L) * l),
                rec(Pieces.BloquePiedra, 6.5 * c, 6.5 * c, -l),
                rec(Pieces.Suelo, 6.5 * c, 6.5 * c, 0.0),
            });
            var s2 = new BuildSupport(pile, (double _1, double _2) => (-2L) * l);
            Comprobar.Expect(s2.Connected(((PieceRecord)(object)pile.Last).Id), D.Build(new DartSet<long>(), l11_ =>
            {
                foreach (var p in pile)
                {
                    l11_.Add(p.Id);
                }
            }));
            // Sin rellenos, igual que antes: las piezas que se tocan son una.
            Comprobar.Expect(BuildSupport.IsFill(Pieces.BloqueTierra), Comprobar.IsTrue);
            Comprobar.Expect(BuildSupport.IsFill(Pieces.Suelo), Comprobar.IsFalse);
        });
        // Un piso de 3 × 3 en el aire sobre pilotes en las esquinas.
        var onPosts = D.Build(new DartList<(double H, string Type, double X, double Yaw, double Z)>(), l12_ =>
        {
            for (long i = 0; i < 3; i++)
            {
                for (long j = 0; j < 3; j++)
                {
                    l12_.Add(pp(Pieces.Suelo, (i + 0.5) * c, (j + 0.5) * c, l));
                }
            }
            foreach (long i in DartList<long>.Of(new long[] { 0L, 3L }))
            {
                foreach (long j in DartList<long>.Of(new long[] { 0L, 3L }))
                {
                    l12_.Add(pp(Pieces.PiloteTronco, i * c, j * c, 0.0));
                }
            }
        });
        // Igual hasta la décima de milímetro (el redondeo de la suma).
        (string, long, long, long) near((double H, string Type, double X, double Yaw, double Z) p)
        {
            return (p.Type, D.Round((p.X * 1e4)), D.Round((p.Z * 1e4)), D.Round((p.H * 1e4)));
        }
        Comprobar.Test("pegar no agrega nada: el piso sobre postes queda igual", () =>
        {
            var sel = Blueprint.FromPieces("c", "Copia", D.Build(new DartList<((double H, string Type, double X, double Yaw, double Z), long)>(), l13_ =>
            {
                foreach ((double H, string Type, double X, double Yaw, double Z) p in onPosts)
                {
                    l13_.Add((p, 0L));
                }
            }));
            var box = Blueprint.Capture("k", "K", onPosts, i0: 0L, j0: 0L, i1: 2L, j1: 2L, lo: 0.0, hi: l);
            // También guardado y vuelto a leer.
            foreach (var copy in DartList<Blueprint>.Of(new Blueprint[] { sel, box, Blueprint.FromJson(sel.ToJson()) }))
            {
                Comprobar.Expect(copy.Exact, Comprobar.IsTrue);
                foreach (var g in DartList<System.Func<double, double, double>>.Of(new System.Func<double, double, double>[]
                {
                    (double x, double z) => 0.0,
                    (double x, double z) => 0.3,
                    (double x, double z) => 0.3 - x * 0.15,
                }))
                {
                    long level = PlanSeat.ExactLevel(copy, 0L, 0.0, 0.0, g);
                    Comprobar.Expect(level, 0L, reason: "la misma altura que el original");
                    var s = PlanSeat.Exact(copy, 0L, 0.0, 0.0, level, g);
                    Comprobar.Expect(s.Why, Comprobar.IsNull);
                    Comprobar.Expect(s.Foundations, 0L);
                    Comprobar.Expect(s.Pieces.Map(near), onPosts.Map(near));
                    Comprobar.Expect(PlanSeat.Holds(s, g), Comprobar.IsTrue);
                    foreach (var it14_ in s.Pieces.Indexed)
                    {
                        long k = it14_.Item1;
                        (double H, string Type, double X, double Yaw, double Z) p = it14_.Item2;
                        if (!PillarDepth.Applies(p.Type))
                        {
                            continue;
                        }
                        Comprobar.Expect(PillarDepth.DepthOf(s.Masks.Get(k).Value), Comprobar.CloseTo(System.Math.Max(0.0, p.H - g(p.X, p.Z)), 0.011));
                    }
                }
            }
        });
        Comprobar.Test("basta con apoyarse en algo: el suelo u otra pieza", () =>
        {
            double g(double x, double z)
            {
                return 0.0;
            }
            var slab = Blueprint.FromPieces("s", "S", DartList<((double H, string Type, double X, double Yaw, double Z), long)>.Of(new ((double H, string Type, double X, double Yaw, double Z), long)[]
            {
                (pp(Pieces.Suelo, 0.5 * c, 0.5 * c, 0.0), 0L),
                (pp(Pieces.Suelo, 9.5 * c, 0.5 * c, 0.0), 0L),
            }));
            // En el aire no; con una sola punta en una loma, sí.
            var up = PlanSeat.Exact(slab, 0L, 0.0, 0.0, 3L, g);
            Comprobar.Expect(PlanSeat.Holds(up, g), Comprobar.IsFalse);
            Comprobar.Expect(PlanSeat.Holds(up, (double x, double z) => (x < c) ? 3L * l : 0.0), Comprobar.IsTrue);
            // Encima de una pared que ya está.
            var wall = D.Build(new DartList<PieceRecord>(), l15_ =>
            {
                for (long k = 0; k < 3; k++)
                {
                    l15_.Add(new PieceRecord(id: k + 1, @base: 1L, type: Pieces.Pared, x: 0.5 * c, z: 0.0, h: k * l, yaw: 0.0, author: "", born: 0.0));
                }
            });
            Comprobar.Expect(PlanSeat.Holds(up, g, existing: wall), Comprobar.IsTrue);
        });
        Comprobar.Test("postes apilados: solo el de abajo baja hasta el suelo", () =>
        {
            var two = Blueprint.FromPieces("s", "S", DartList<((double H, string Type, double X, double Yaw, double Z), long)>.Of(new ((double H, string Type, double X, double Yaw, double Z), long)[]
            {
                (pp(Pieces.PiloteTronco, 0.0, 0.0, 0.0), 0L),
                (pp(Pieces.PiloteTronco, 0.0, 0.0, l), 0L),
            }));
            var s = PlanSeat.Exact(two, 0L, 0.0, 0.0, 0L, (double x, double z) => -0.5);
            Comprobar.Expect(PillarDepth.DepthOf(s.Masks.Get(0L).Value), Comprobar.CloseTo(0.5, 0.011));
            Comprobar.Expect(PillarDepth.DepthOf(s.Masks.Get(1L).Value), 0L);
        });
        Comprobar.Test("la copia proyectada se construye de una, entera", () =>
        {
            var host = new BuildState();
            var auth = new BuildAuthority(host);
            var at = Vector3.Create(4000.0, 11000.0, 5000.0).Normalized() * 12500.0;
            var copy = Blueprint.FromPieces("c", "Copia", D.Build(new DartList<((double H, string Type, double X, double Yaw, double Z), long)>(), l16_ =>
            {
                foreach ((double H, string Type, double X, double Yaw, double Z) p in onPosts)
                {
                    l16_.Add((p, 0L));
                }
            }));
            var s = PlanSeat.Exact(copy, 0L, 0.0, 0.0, 0L, (double x, double z) => -0.4);
            void run(DartMap<string, object> req)
            {
                foreach (var ch in auth.Handle(D.Build(new DartMap<string, object>(), l17_ =>
                {
                    l17_.AddAll(req);
                    l17_["j"] = "1";
                }), 100.0))
                {
                    host.Apply(ch, me: "1");
                }
            }
            run(new DartMap<string, object>
            {
                { "k", "proyectar" },
                { "fb", new DartMap<string, DartList<double>>
                {
                    { "c", BuildStateLib.BuildVecJson(at) },
                    { "u", BuildStateLib.BuildVecJson(at.Normalized()) },
                } },
                { "nombre", "Copia" },
                { "p", D.Build(new DartList<DartList<object>>(), l18_ =>
                {
                    foreach (var it19_ in s.Pieces.Indexed)
                    {
                        long i = it19_.Item1;
                        (double H, string Type, double X, double Yaw, double Z) p = it19_.Item2;
                        l18_.Add(ScaffoldOfBlueprints.Row(p, s.Masks.Get(i) ?? 0));
                    }
                }) },
            });
            var sc = ((ScaffoldOfBlueprints)(object)host.Scaffolds.Values.Single);
            run(new DartMap<string, object>
            {
                { "k", "construir_todo" },
                { "i", sc.Id },
                { "x", sc.Pending.Keys.ToList() },
                { "inv", Blueprint.CostOf(sc.Pending.Values) },
                { "cofres", new DartMap<string, object>() },
            });
            Comprobar.Expect(D.Also(D.Build(new DartList<string>(), l21_ =>
            {
                foreach (var p in host.Pieces.Values)
                {
                    l21_.Add(p.Type);
                }
            }), o20_ => { o20_.Sort(); }), D.Also(D.Build(new DartList<string>(), l23_ =>
            {
                foreach ((double H, string Type, double X, double Yaw, double Z) p in onPosts)
                {
                    l23_.Add(p.Type);
                }
            }), o22_ => { o22_.Sort(); }));
        });
    }
}
