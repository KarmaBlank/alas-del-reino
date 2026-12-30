// Traducido de test/features/building/v3_support_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Building;
using Pieces = global::Worldloom.Features.Building.Domain.Pieces;

public static partial class V3SupportTestLib
{

    // Apoyo entre piezas (`construccion_v3.md` §4).
    public static void MainOf()
    {
        const double c = 0.7;
        const double l = 0.735;
        long next = 1;
        PieceRecord rec(string type, double x, double z, double h, double yaw)
        {
            return new PieceRecord(id: next++, @base: 1L, type: type, x: x, z: z, h: h, yaw: yaw, author: "a", born: 0.0);
        }
        // Pieza de celda (i, j) del nivel [lvl].
        PieceRecord cell(string type, long i, long j, long lvl)
        {
            return rec(type, (i + 0.5) * c, (j + 0.5) * c, lvl * l, 0.0);
        }
        // Borde horizontal (corre en x) en z = j·c, de x = i·c a (i + 1)·c.
        PieceRecord edgeX(string type, long i, long j, long lvl)
        {
            return rec(type, (i + 0.5) * c, j * c, lvl * l, 0.0);
        }
        // Borde vertical (corre en z) en x = i·c.
        PieceRecord edgeZ(string type, long i, long j, long lvl)
        {
            return rec(type, i * c, (j + 0.5) * c, lvl * l, System.Math.PI / 2L);
        }
        PieceRecord vertex(string type, long i, long j, long lvl)
        {
            return rec(type, i * c, j * c, lvl * l, 0.0);
        }
        double flat(double x, double z)
        {
            return 0.0;
        }
        Comprobar.Group("apoyo", () =>
        {
            Comprobar.Test("una pared en el suelo y otra encima tienen apoyo", () =>
            {
                var a = edgeX(Pieces.Pared, 0L, 0L, 0L);
                var b = edgeX(Pieces.Pared, 0L, 0L, 1L);
                var s = new BuildSupport(DartList<PieceRecord>.Of(new PieceRecord[] { a, b }), flat);
                Comprobar.Expect(s.Of(a.Id), 1L);
                Comprobar.Expect(s.Of(b.Id), Comprobar.CloseTo(1L - BuildSupport.UpLoss, 1e-9));
            });
            Comprobar.Test("un balcón de madera sale 3 celdas de su pared; uno de piedra, 1", () =>
            {
                var wall = edgeX(Pieces.Pared, 0L, 0L, 0L);
                var wood = D.Build(new DartList<PieceRecord>(), l1_ =>
                {
                    for (long j = 0; j < 4; j++)
                    {
                        l1_.Add(cell(Pieces.Suelo, 0L, j, 1L));
                    }
                });
                var s = new BuildSupport(D.Build(new DartList<PieceRecord>(), l2_ =>
                {
                    l2_.Add(wall);
                    l2_.AddAll(wood);
                }), flat);
                Comprobar.Expect(s.Supported(wood[0].Id), Comprobar.IsTrue);
                Comprobar.Expect(s.Supported(wood[1].Id), Comprobar.IsTrue);
                Comprobar.Expect(s.Supported(wood[2].Id), Comprobar.IsTrue);
                Comprobar.Expect(s.Supported(wood[3].Id), Comprobar.IsFalse);
                var stone = D.Build(new DartList<PieceRecord>(), l3_ =>
                {
                    for (long j = 0; j < 2; j++)
                    {
                        l3_.Add(cell(Pieces.SueloPiedra, 0L, j, 1L));
                    }
                });
                var t = new BuildSupport(D.Build(new DartList<PieceRecord>(), l4_ =>
                {
                    l4_.Add(wall);
                    l4_.AddAll(stone);
                }), flat);
                Comprobar.Expect(t.Supported(stone[0].Id), Comprobar.IsTrue);
                Comprobar.Expect(t.Supported(stone[1].Id), Comprobar.IsFalse);
            });
            Comprobar.Test("nada flota: una pieza en el aire no tiene apoyo", () =>
            {
                var s = new BuildSupport(new DartList<PieceRecord>(), flat);
                Comprobar.Expect(s.Candidate(cell(Pieces.Suelo, 3L, 3L, 2L)), 0L);
                Comprobar.Expect(s.Candidate(edgeX(Pieces.Pared, 3L, 3L, 2L)), 0L);
                // En el suelo, sí.
                Comprobar.Expect(s.Candidate(cell(Pieces.Suelo, 3L, 3L, 0L)), 1L);
            });
            Comprobar.Test("el pilar se hunde hasta 2 niveles; la pared no", () =>
            {
                // Ladera: el terreno 1,2 u bajo el pie.
                double low(double x, double z)
                {
                    return -1.2;
                }
                var s = new BuildSupport(new DartList<PieceRecord>(), low);
                Comprobar.Expect(s.Candidate(vertex(Pieces.PilarPiedra, 0L, 0L, 0L)), 1L);
                Comprobar.Expect(s.Candidate(edgeX(Pieces.ZocaloPiedra, 0L, 0L, 0L)), 1L);
                Comprobar.Expect(s.Candidate(edgeX(Pieces.Pared, 0L, 0L, 0L)), 0L);
                // Más de 2 niveles: tampoco el pilar.
                double cliff(double x, double z)
                {
                    return -2.5;
                }
                Comprobar.Expect(new BuildSupport(new DartList<PieceRecord>(), cliff).Candidate(vertex(Pieces.PilarPiedra, 0L, 0L, 0L)), 0L);
            });
            Comprobar.Test("una casa en la ladera sobre pilares: el piso apoya en ellos", () =>
            {
                double low(double x, double z)
                {
                    return -1.0;
                }
                var pillars = D.Build(new DartList<PieceRecord>(), l5_ =>
                {
                    foreach (var it6_ in DartList<(long, long)>.Of(new (long, long)[] { (0L, 0L), (1L, 0L), (0L, 1L), (1L, 1L) }))
                    {
                        long i = it6_.Item1;
                        long j = it6_.Item2;
                        l5_.Add(vertex(Pieces.PilarPiedra, i, j, 0L));
                    }
                });
                var floor = cell(Pieces.Suelo, 0L, 0L, 1L);
                var wall = edgeX(Pieces.Pared, 0L, 0L, 1L);
                var s = new BuildSupport(D.Build(new DartList<PieceRecord>(), l7_ =>
                {
                    l7_.AddAll(pillars);
                    l7_.Add(floor);
                    l7_.Add(wall);
                }), low);
                Comprobar.Expect(s.Of(floor.Id), Comprobar.CloseTo(1L - BuildSupport.UpLoss, 1e-9));
                Comprobar.Expect(s.Supported(wall.Id), Comprobar.IsTrue);
            });
            Comprobar.Test("la viga sobre postes sostiene un piso sin perder", () =>
            {
                var posts = DartList<PieceRecord>.Of(new PieceRecord[]
                {
                    vertex(Pieces.Poste, 0L, 0L, 0L),
                    vertex(Pieces.Poste, 1L, 0L, 0L),
                });
                var beam = edgeX(Pieces.VigaMadera, 0L, 0L, 1L);
                var s = new BuildSupport(D.Build(new DartList<PieceRecord>(), l8_ =>
                {
                    l8_.AddAll(posts);
                    l8_.Add(beam);
                }), flat);
                Comprobar.Expect(s.Supported(beam.Id), Comprobar.IsTrue);
                Comprobar.Expect(s.Of(beam.Id), Comprobar.CloseTo(1L - BuildSupport.UpLoss, 1e-9));
                // Al lado de los postes, el piso solo toca la viga: sube sin perder
                // de costado.
                var floor = cell(Pieces.Suelo, 0L, 0L, 1L);
                var alone = new BuildSupport(DartList<PieceRecord>.Of(new PieceRecord[] { beam }), (double x, double z) => -5.0);
                alone.Stability[beam.Id] = 1.0;
                Comprobar.Expect(alone.Candidate(floor), Comprobar.CloseTo(1L - BuildSupport.UpLoss, 1e-9));
                Comprobar.Expect(s.Candidate(floor), Comprobar.GreaterThan(0.9));
            });
            Comprobar.Test("quitar lo que sostiene dice qué se cae", () =>
            {
                var wall = edgeX(Pieces.Pared, 0L, 0L, 0L);
                var f0 = cell(Pieces.Suelo, 0L, 0L, 1L);
                var f1 = cell(Pieces.Suelo, 0L, 1L, 1L);
                var side = edgeZ(Pieces.Pared, 0L, 0L, 1L);
                var s = new BuildSupport(DartList<PieceRecord>.Of(new PieceRecord[] { wall, f0, f1, side }), flat);
                Comprobar.Expect(s.OrphansWithout(wall.Id), Comprobar.UnorderedEquals(DartList<object>.Of(new object[] { f0.Id, f1.Id, side.Id })));
                Comprobar.Expect(s.OrphansWithout(f1.Id), Comprobar.IsEmpty);
            });
            Comprobar.Test(("el bug del cubo estirado: lo de encima apoya en el piso, sin " + "tocar el terreno"), () =>
            {
                // Un piso de madera sobre una pared, y encima una pared de piedra:
                // se apoya en el piso (su pie es el del piso), no baja al terreno.
                var wall = edgeX(Pieces.Pared, 0L, 0L, 0L);
                var floor = cell(Pieces.Suelo, 0L, 0L, 1L);
                var stone = edgeX(Pieces.ParedPiedra, 0L, 1L, 1L);
                var s = new BuildSupport(DartList<PieceRecord>.Of(new PieceRecord[] { wall, floor, stone }), flat);
                Comprobar.Expect(s.Supported(stone.Id), Comprobar.IsTrue);
                Comprobar.Expect(stone.H, l);
            });
            Comprobar.Test(("el bug del dueño: un bloque de piedra sobre un piso de madera " + "elevado se apoya en el piso y no baja al suelo"), () =>
            {
                // Piso de madera a un nivel (0,735 u) sobre dos paredes; encima, en
                // su misma celda, el bloque de piedra (de v2) y una pared de piedra.
                var walls = DartList<PieceRecord>.Of(new PieceRecord[]
                {
                    edgeX(Pieces.Pared, 0L, 0L, 0L),
                    edgeX(Pieces.Pared, 0L, 1L, 0L),
                });
                var floor = cell(Pieces.Suelo, 0L, 0L, 1L);
                var block = cell(Pieces.BloquePiedra, 0L, 0L, 1L);
                var stoneWall = edgeZ(Pieces.ParedPiedra, 1L, 0L, 1L);
                var s = new BuildSupport(D.Build(new DartList<PieceRecord>(), l9_ =>
                {
                    l9_.AddAll(walls);
                    l9_.Add(floor);
                    l9_.Add(block);
                    l9_.Add(stoneWall);
                }), flat);
                foreach (var p in DartList<PieceRecord>.Of(new PieceRecord[] { floor, block, stoneWall }))
                {
                    // Su pie es el del piso: 0,735 u sobre el terreno, no 0.
                    Comprobar.Expect(p.H, Comprobar.CloseTo(l, 1e-9));
                    Comprobar.Expect(p.Level, 1L);
                    Comprobar.Expect(s.Supported(p.Id), Comprobar.IsTrue, reason: p.Type);
                }
                // También se apoya directo en el tope de las paredes, así que quitar
                // el piso no lo deja suelto.
                var lone = new BuildSupport(D.Build(new DartList<PieceRecord>(), l10_ =>
                {
                    l10_.AddAll(walls);
                    l10_.Add(block);
                }), flat);
                Comprobar.Expect(lone.Supported(block.Id), Comprobar.IsTrue);
                Comprobar.Expect(s.OrphansWithout(floor.Id), Comprobar.IsEmpty);
                // En un balcón (piso que sale de otro apoyado en un poste), el
                // bloque depende de los pisos: quitar el que toca el poste lo deja
                // sin apoyo, en vez de estirarlo hasta el suelo.
                var post = vertex(Pieces.Poste, 4L, 4L, 0L);
                var fa = cell(Pieces.Suelo, 4L, 4L, 1L);
                var fb = cell(Pieces.Suelo, 5L, 4L, 1L);
                var b2 = cell(Pieces.BloquePiedra, 5L, 4L, 1L);
                var t = new BuildSupport(DartList<PieceRecord>.Of(new PieceRecord[] { post, fa, fb, b2 }), flat);
                Comprobar.Expect(t.Supported(b2.Id), Comprobar.IsTrue);
                Comprobar.Expect(t.OrphansWithout(fa.Id), Comprobar.ContainsAll(DartList<object>.Of(new object[] { fb.Id, b2.Id })));
                // Y sin paredes ni piso, el bloque elevado no tiene apoyo: no se
                // estira hasta el suelo.
                Comprobar.Expect(new BuildSupport(DartList<PieceRecord>.Of(new PieceRecord[] { block }), flat).Supported(block.Id), Comprobar.IsFalse);
            });
            Comprobar.Test("incremental: poner y quitar da lo mismo que recalcular todo", () =>
            {
                var rnd = new DartRandom(7L);
                var pool = D.Build(new DartList<PieceRecord>(), l11_ =>
                {
                    for (long i = 0; i < 4; i++)
                    {
                        for (long j = 0; j < 4; j++)
                        {
                            l11_.AddAll(DartList<PieceRecord>.Of(new PieceRecord[]
                            {
                                edgeX(Pieces.Pared, i, j, 0L),
                                edgeZ(Pieces.Pared, i, j, 0L),
                                cell(Pieces.Suelo, i, j, 1L),
                                edgeX(Pieces.ParedPiedra, i, j, 1L),
                                cell(Pieces.SueloPiedra, i, j, 2L),
                                vertex(Pieces.Poste, i, j, 1L),
                            }));
                        }
                    }
                });
                DartList<PieceRecord> live = new DartList<PieceRecord>();
                var inc = new BuildSupport(new DartList<PieceRecord>(), flat);
                for (long step = 0; step < 300; step++)
                {
                    if (live.IsNotEmpty && rnd.NextDouble() < 0.4)
                    {
                        var p = live.RemoveAt(rnd.NextInt(live.Length));
                        inc.Remove(p.Id);
                    }
                    else
                    {
                        var p = pool[rnd.NextInt(pool.Length)];
                        if (live.Contains(p))
                        {
                            continue;
                        }
                        live.Add(p);
                        inc.Add(p);
                    }
                    var full = new BuildSupport(live, flat);
                    foreach (var p in live)
                    {
                        Comprobar.Expect(inc.Of(p.Id), Comprobar.CloseTo(full.Of(p.Id), 1e-9), reason: $"paso {step}, {p.Type}");
                    }
                }
            });
            Comprobar.Test("un cambio en una obra de 2 000 piezas cuesta < 2 ms", () =>
            {
                DartList<PieceRecord> ps = new DartList<PieceRecord>();
                for (long i = 0; i < 20; i++)
                {
                    for (long j = 0; j < 10; j++)
                    {
                        for (long k = 0; k < 5; k++)
                        {
                            ps.Add(edgeX(Pieces.Pared, i, j, k));
                            ps.Add(cell(Pieces.Suelo, i, j, k + 1));
                        }
                    }
                }
                var s = new BuildSupport(ps, flat);
                var top = cell(Pieces.Suelo, 5L, 5L, 6L);
                var wall = ps.FirstWhere((PieceRecord p) => (p.Type == Pieces.Pared) && (p.Level == 2) && p.X > 3L && p.Z > 3L);
                // Calentar (JIT).
                for (long k = 0; k < 20; k++)
                {
                    s.Add(top);
                    s.Remove(top.Id);
                    s.OrphansWithout(wall.Id);
                }
                var w = new DartStopwatch();
                w.Start();
                const long n = 50;
                for (long k = 0; k < n; k++)
                {
                    s.Add(top);
                    s.Remove(top.Id);
                    s.OrphansWithout(wall.Id);
                    s.Remove(wall.Id);
                    s.Add(wall);
                }
                w.Stop();
                double perChange = ((double)w.ElapsedMicroseconds / (n * 5)) / 1000L;
                D.Print($"apoyo: {D.ToStringAsFixed(perChange, 3L)} ms por cambio");
                Comprobar.Expect(perChange, Comprobar.LessThan(2L));
                Comprobar.Expect(ps.Every((PieceRecord p) => s.Supported(p.Id)), Comprobar.IsTrue);
            });
            Comprobar.Test("el techo apoya en el tope de las paredes de su nivel", () =>
            {
                // El faldón de la celda (0, 0), nivel 0, se dibuja sobre el tope de
                // las paredes del nivel 0: sube sin perder.
                var wall = edgeX(Pieces.Pared, 0L, 0L, 0L);
                var roof = cell(Pieces.Techo, 0L, 0L, 0L);
                var s = new BuildSupport(DartList<PieceRecord>.Of(new PieceRecord[] { wall, roof }), flat);
                Comprobar.Expect(s.Of(roof.Id), Comprobar.CloseTo(1L - BuildSupport.UpLoss, 1e-9));
                // Sin pared, el techo en el aire no tiene apoyo.
                Comprobar.Expect(new BuildSupport(DartList<PieceRecord>.Of(new PieceRecord[] { roof }), (double x, double z) => -3.0).Supported(roof.Id), Comprobar.IsFalse);
                // El hastial ofrece su tope como una pared.
                var gable = edgeX(Pieces.Hastial, 0L, 0L, 0L);
                var g = new BuildSupport(DartList<PieceRecord>.Of(new PieceRecord[] { gable, roof }), flat);
                Comprobar.Expect(g.Of(roof.Id), Comprobar.CloseTo(1L - BuildSupport.UpLoss, 1e-9));
            });
            Comprobar.Test("ámbar al borde del voladizo", () =>
            {
                // Madera: 0,98 / 0,65 / 0,31 → solo la 3.ª va ámbar.
                Comprobar.Expect(BuildState.WeakSupport(Pieces.Suelo, 0.98), Comprobar.IsFalse);
                Comprobar.Expect(BuildState.WeakSupport(Pieces.Suelo, 0.98 - ((double)1L / 3L)), Comprobar.IsFalse);
                Comprobar.Expect(BuildState.WeakSupport(Pieces.Suelo, 0.98 - ((double)2L / 3L)), Comprobar.IsTrue);
                // Lo firme (en el suelo, sobre una pared) no; sin apoyo tampoco.
                Comprobar.Expect(BuildState.WeakSupport(Pieces.ParedPiedra, 1.0), Comprobar.IsFalse);
                Comprobar.Expect(BuildState.WeakSupport(Pieces.SueloPiedra, 0.98), Comprobar.IsFalse);
                Comprobar.Expect(BuildState.WeakSupport(Pieces.Suelo, 0.0), Comprobar.IsFalse);
                // Techo (voladizo 2): el 2.º faldón de costado va ámbar.
                Comprobar.Expect(BuildState.WeakSupport(Pieces.Techo, 0.98 - ((double)1L / 2L)), Comprobar.IsTrue);
            });
            Comprobar.Test("casa de fondo 3 con techo de 45° y cumbrera: todo apoyado", () =>
            {
                // Paredes de 3 × 3 celdas, hastiales de 45° en los costados del
                // piso de arriba, faldones de 45° en j = 0 y j = 2 (enfrentados) y
                // la cumbrera en j = 1.
                var ps = D.Build(new DartList<PieceRecord>(), l12_ =>
                {
                    for (long i = 0; i < 3; i++)
                    {
                        l12_.AddAll(DartList<PieceRecord>.Of(new PieceRecord[]
                        {
                            edgeX(Pieces.Pared, i, 0L, 0L),
                            edgeX(Pieces.Pared, i, 3L, 0L),
                        }));
                    }
                    for (long j = 0; j < 3; j++)
                    {
                        l12_.AddAll(DartList<PieceRecord>.Of(new PieceRecord[]
                        {
                            edgeZ(Pieces.Pared, 0L, j, 0L),
                            edgeZ(Pieces.Pared, 3L, j, 0L),
                            edgeZ(Pieces.Hastial45, 0L, j, 1L),
                            edgeZ(Pieces.Hastial45, 3L, j, 1L),
                        }));
                    }
                    for (long i = 0; i < 3; i++)
                    {
                        l12_.AddAll(DartList<PieceRecord>.Of(new PieceRecord[]
                        {
                            cell(Pieces.Faldon45Tejas, i, 0L, 0L),
                            rec(Pieces.Faldon45Tejas, (i + 0.5) * c, 2.5 * c, 0.0, System.Math.PI),
                            cell(Pieces.Cumbrera45Tejas, i, 1L, 0L),
                        }));
                    }
                });
                var s = new BuildSupport(ps, flat);
                Comprobar.Expect(ps.Where((PieceRecord p) => !s.Supported(p.Id)).Map((System.Func<PieceRecord, string>)((PieceRecord p) => p.Type)), Comprobar.IsEmpty);
            });
            Comprobar.Test("las piezas de la etapa 2 existen y se pisa el faldón de 45°", () =>
            {
                foreach (var id in D.Build(new DartList<string>(), l13_ =>
                {
                    l13_.AddAll(Pieces.SteepRoofs);
                    l13_.Add(Pieces.CumbreraTablas);
                    l13_.Add(Pieces.CumbreraTejas);
                    l13_.Add(Pieces.Cumbrera45Tablas);
                    l13_.Add(Pieces.Cumbrera45Tejas);
                    l13_.Add(Pieces.Hastial45);
                    l13_.Add(Pieces.Hastial45Ladrillo);
                }))
                {
                    Comprobar.Expect(Pieces.Of(id), Comprobar.IsNotNull, reason: id);
                }
                (double H, long Id, WalkShape Shape, double X, double Yaw, double Z) a = (H: 0.0, Id: 1L, Shape: WalkShape.Roof45, X: 0.35, Yaw: 0.0, Z: 0.35);
                (double H, long Id, WalkShape Shape, double X, double Yaw, double Z) b = (H: 0.0, Id: 2L, Shape: WalkShape.Roof, X: 0.35, Yaw: 0.0, Z: 0.35);
                // En el caballete (+z), el de 45° sube el doble que el de 26°.
                double steep = WalkSurfaces.TopOf(a, 0.35, 0.69).Value;
                double low = WalkSurfaces.TopOf(b, 0.35, 0.69).Value;
                Comprobar.Expect(steep - l, Comprobar.CloseTo(0.47 * 1.75 + 0.01 * 1.75, 0.03));
                Comprobar.Expect(steep - l, Comprobar.GreaterThan(1.8 * (low - l)));
            });
            Comprobar.Test("pared diagonal: va de esquina a esquina y apoya en ellas", () =>
            {
                var d = Pieces.Of(Pieces.ParedDiagonal);
                (bool Ground, double H, double Nx, double Ny, double Nz, double X, double Z) aim = (Ground: true, H: 0.0, Nx: 0.0, Ny: 1.0, Nz: 0.0, X: 0.3, Z: 0.3);
                (bool Free, double H, long Level, string Slot, double X, double Yaw, double Z) a = BuildGrid.Place(d, aim, 0.0, grid: true, groundAt: flat);
                Comprobar.Expect(a.Yaw, Comprobar.CloseTo(System.Math.PI / 4L, 1e-9));
                Comprobar.Expect(a.X, Comprobar.CloseTo(0.5 * c, 1e-9));
                (bool Free, double H, long Level, string Slot, double X, double Yaw, double Z) b = BuildGrid.Place(d, aim, System.Math.PI / 2L, grid: true, groundAt: flat);
                Comprobar.Expect(b.Yaw, Comprobar.CloseTo((3L * System.Math.PI) / 4L, 1e-9));
                Comprobar.Expect(a.Slot, b.Slot);
                // una por celda y nivel
                // En el aire, sobre los postes de sus dos esquinas: con apoyo; con
                // postes en las otras dos esquinas, sin.
                double deep(double x, double z)
                {
                    return -5.0;
                }
                var up = rec(Pieces.ParedDiagonal, 0.5 * c, 0.5 * c, l, System.Math.PI / 4L);
                var posts = D.Build(new DartList<PieceRecord>(), l14_ =>
                {
                    foreach (var it15_ in DartList<(long, long)>.Of(new (long, long)[] { (0L, 0L), (1L, 1L) }))
                    {
                        long i = it15_.Item1;
                        long j = it15_.Item2;
                        l14_.Add(rec(Pieces.Poste, i * c, j * c, 0.0, 0.0));
                    }
                });
                var grounded = new BuildSupport(posts, (double x, double z) => (x < 0.01 && z < 0.01) ? 0.0 : -5.0);
                Comprobar.Expect(grounded.Candidate(up), Comprobar.GreaterThan(0L));
                var other = D.Build(new DartList<PieceRecord>(), l16_ =>
                {
                    foreach (var it17_ in DartList<(long, long)>.Of(new (long, long)[] { (1L, 0L), (0L, 1L) }))
                    {
                        long i = it17_.Item1;
                        long j = it17_.Item2;
                        l16_.Add(rec(Pieces.Poste, i * c, j * c, 0.0, 0.0));
                    }
                });
                Comprobar.Expect(new BuildSupport(other, flat).Candidate(up), 0L);
                Comprobar.Expect(new BuildSupport(posts, deep).Candidate(up), 0L);
                // Choca a lo largo de la diagonal: 2 cápsulas (como una pared).
                var @base = new BuildBase(1L, Vector3.Create(0.0, 12500.0, 0.0), Vector3.Create(0.0, 1.0, 0.0), "A");
                float[] solids = PieceRecords.Solids(@base, DartList<PieceRecord>.Of(new PieceRecord[] { up }));
                Comprobar.Expect(solids.Length, 2 * Obstacle.Stride);
            });
            Comprobar.Test("los muebles y caminos no entran en el apoyo", () =>
            {
                var chest = rec(Pieces.Cofre, 0.3, 0.3, 5.0, 0.0);
                var s = new BuildSupport(DartList<PieceRecord>.Of(new PieceRecord[] { chest }), flat);
                Comprobar.Expect(s.Of(chest.Id), 1L);
                Comprobar.Expect(s.Candidate(chest), 1L);
            });
            Comprobar.Test("los planos del juego, en un llano, quedan apoyados", () =>
            {
                foreach (var b in Blueprints.All)
                {
                    long id = 1;
                    var ps = D.Build(new DartList<PieceRecord>(), l18_ =>
                    {
                        foreach ((double H, string Type, double X, double Yaw, double Z) p in b.Placed(0.0, 0.0, 0.0, 0L))
                        {
                            l18_.Add(new PieceRecord(id: id++, @base: 1L, type: p.Type, x: p.X, z: p.Z, h: p.H, yaw: p.Yaw, author: "a", born: 0.0));
                        }
                    });
                    var s = new BuildSupport(ps, flat);
                    var loose = D.Build(new DartList<string>(), l19_ =>
                    {
                        foreach (var p in ps)
                        {
                            if (!s.Supported(p.Id))
                            {
                                l19_.Add($"{p.Type}@{D.ToStringAsFixed(p.H, 2L)}");
                            }
                        }
                    });
                    Comprobar.Expect(loose, Comprobar.IsEmpty, reason: b.Id);
                }
            });
            Comprobar.Test("las obras de la foto de v3: pilares en la ladera y el balcón", () =>
            {
                DartList<PieceRecord> recs(IEnumerable<(double H, string Type, double X, double Yaw, double Z)> ps, double h0)
                {
                    long id = 1;
                    return D.Build(new DartList<PieceRecord>(), l20_ =>
                    {
                        foreach ((double H, string Type, double X, double Yaw, double Z) p in ps)
                        {
                            l20_.Add(new PieceRecord(id: id++, @base: 1L, type: p.Type, x: p.X, z: p.Z, h: p.H + h0, yaw: p.Yaw, author: "a", born: 0.0));
                        }
                    });
                }
                // Ladera: baja 0,4 u por celda hacia +x; la casa se asienta arriba.
                double slope(double x, double z)
                {
                    return ((-0.4) * x) / c;
                }
                var house = recs(ObraProbe.PillarHouse.Placed(0.0, 0.0, 0.0, 0L), 0.0);
                var s = new BuildSupport(house, slope);
                Comprobar.Expect(house.Where((PieceRecord p) => !s.Supported(p.Id)), Comprobar.IsEmpty);
                var steep = recs(ObraProbe.SteepHouse.Placed(0.0, 0.0, 0.0, 0L), 0.0);
                var st = new BuildSupport(steep, flat);
                Comprobar.Expect(steep.Where((PieceRecord p) => !st.Supported(p.Id)).Map((System.Func<PieceRecord, string>)((PieceRecord p) => p.Type)), Comprobar.IsEmpty);
                // Nada comparte lugar (la grilla lo impediría al construir).
                var slots = D.WhereType<string>(D.Build(new DartList<string>(), l21_ =>
                {
                    foreach (var p in steep)
                    {
                        l21_.Add(p.Slot);
                    }
                }));
                Comprobar.Expect(slots.ToSet().Length, slots.Length);
                // En la ladera, el asiento de los planos v3 no dice «muy
                // desnivelado» (sin piso a ras no hay cimiento: decide el apoyo).
                foreach (var bp in DartList<Blueprint>.Of(new Blueprint[] { ObraProbe.PillarHouse, ObraProbe.Balcony }))
                {
                    var seat = PlanSeat.Seat(bp, 0L, 0.0, 0.0, slope);
                    Comprobar.Expect(seat.Why, Comprobar.IsNull, reason: bp.Id);
                    var placed = recs(seat.Pieces, 0.0);
                    var ss = new BuildSupport(placed, slope);
                    Comprobar.Expect(placed.Where((PieceRecord p) => !ss.Supported(p.Id)).Map((System.Func<PieceRecord, string>)((PieceRecord p) => p.Type)), Comprobar.IsEmpty, reason: bp.Id);
                }
                var deck = recs(ObraProbe.Balcony.Placed(0.0, 0.0, 0.0, 0L), 0.0);
                var t = new BuildSupport(deck, flat);
                Comprobar.Expect(deck.Where((PieceRecord p) => !t.Supported(p.Id)), Comprobar.IsEmpty);
                // La 4.ª celda hacia afuera (j = 4) no tiene apoyo.
                Comprobar.Expect(t.Candidate(cell(Pieces.Suelo, 1L, 4L, 1L)), Comprobar.LessThanOrEqualTo(0L));
            });
            Comprobar.Test("el pilar es una pieza que baja justo hasta el terreno", () =>
            {
                // Ladera: el asiento pone a cada pilar lo que le falta hasta el
                // suelo; la máscara lo guarda y la malla llega ahí, con su basa.
                double slope(double x, double z)
                {
                    return ((-0.4) * x) / c;
                }
                var seat = PlanSeat.Seat(ObraProbe.PillarHouse, 0L, 0.0, 0.0, slope);
                long n = 0;
                foreach (var it22_ in seat.Pieces.Indexed)
                {
                    long i = it22_.Item1;
                    (double H, string Type, double X, double Yaw, double Z) p = it22_.Item2;
                    if (p.Type != Pieces.PilarPiedra)
                    {
                        continue;
                    }
                    n++;
                    long m = seat.Masks.Get(i).Value;
                    Comprobar.Expect(PieceMasks.Valid(p.Type, m), Comprobar.IsTrue);
                    Comprobar.Expect(PillarDepth.DepthOf(m), Comprobar.CloseTo(p.H - slope(p.X, p.Z), (PillarDepth.Step / 2L) + 1e-9));
                    var mesh = WallHoleMeshes.Build(p.Type, m);
                    double low = DartDouble.Infinity;
                    for (long k = 1; k < mesh.Positions.Length; k += 3L)
                    {
                        low = System.Math.Min(low, (double)mesh.Positions[k]);
                    }
                    // La basa, un poco hundida bajo el terreno (y no más de 0,1).
                    Comprobar.Expect((-low) - PillarDepth.DepthOf(m), Comprobar.InInclusiveRange(0.0, 0.1));
                }
                Comprobar.Expect(n, 16L);
                // Las vigas no pisan el borde de una pared.
                var slots = D.WhereType<string>(D.Build(new DartList<string>(), l23_ =>
                {
                    foreach ((double H, string Type, double X, double Yaw, double Z) p in seat.Pieces)
                    {
                        l23_.Add(rec(p.Type, p.X, p.Z, p.H, p.Yaw).Slot);
                    }
                }));
                Comprobar.Expect(slots.ToSet().Length, slots.Length);
                // Solo el pilar lleva esa máscara; una pared no la acepta como hueco
                // fuera de regla, y la de antes (0) baja lo máximo.
                Comprobar.Expect(PieceMasks.Variant(Pieces.PilarPiedra, 0L), Comprobar.IsFalse);
                Comprobar.Expect(PillarDepth.DepthOf(0L), PillarDepth.Max);
                Comprobar.Expect(PillarDepth.MaskFor(99.0), PillarDepth.MaskFor(PillarDepth.Max));
                // El anfitrión guarda la máscara del pilar al construirlo.
                var host = new BuildState();
                var authority = new BuildAuthority(host);
                var at = Vector3.Create(4000.0, 11000.0, 5000.0).Normalized() * 12500.0;
                var @out = authority.Handle(new DartMap<string, object>
                {
                    { "k", "construir" },
                    { "fb", new DartMap<string, DartList<double>>
                    {
                        { "c", BuildStateLib.BuildVecJson(at) },
                        { "u", BuildStateLib.BuildVecJson(at.Normalized()) },
                    } },
                    { "o", Pieces.PilarPiedra },
                    { "x", c },
                    { "z", c },
                    { "h", 0.0 },
                    { "g", 0.0 },
                    { "m", PillarDepth.MaskFor(0.5) },
                    { "inv", Pieces.Of(Pieces.PilarPiedra).Cost },
                    { "cofres", new DartMap<string, object>() },
                    { "j", "1" },
                }, 100.0);
                foreach (var e in @out)
                {
                    host.Apply(e, me: "1");
                }
                var pillar = ((PieceRecord)(object)host.Pieces.Values.Single);
                Comprobar.Expect(PillarDepth.DepthOf(pillar.Mask), Comprobar.CloseTo(0.5, 0.011));
            });
            Comprobar.Test("2 000 piezas se calculan rápido", () =>
            {
                DartList<PieceRecord> ps = new DartList<PieceRecord>();
                // Cinco pisos: paredes y encima su suelo.
                for (long i = 0; i < 20; i++)
                {
                    for (long j = 0; j < 10; j++)
                    {
                        for (long k = 0; k < 5; k++)
                        {
                            ps.Add(edgeX(Pieces.Pared, i, j, k));
                            ps.Add(cell(Pieces.Suelo, i, j, k + 1));
                        }
                    }
                }
                var w = new DartStopwatch();
                w.Start();
                var s = new BuildSupport(ps, flat);
                w.Stop();
                Comprobar.Expect(s.Stability.Length, 2000L);
                Comprobar.Expect(ps.Every((PieceRecord p) => s.Supported(p.Id)), Comprobar.IsTrue);
                // Holgado para la máquina de pruebas (en el juego: < 2 ms, §4).
                Comprobar.Expect(w.ElapsedMilliseconds, Comprobar.LessThan(200L));
            });
        });
    }
}
