// Traducido de test/features/building/v3_holes_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Building;
using Pieces = global::Worldloom.Features.Building.Domain.Pieces;

public static partial class V3HolesTestLib
{

    /// <summary>Paredes editables (`construccion_v3.md` §5).</summary>
    public static void MainOf()
    {
        long cells(DartList<(long, long)> rc)
        {
            return rc.Fold(0L, (long m, (long, long) c) => m | WallHoles.Bit(c.Item1, c.Item2));
        }
        // Una puerta: las columnas 1 y 2, filas 0 a 2.
        long door = cells(DartList<(long, long)>.Of(new (long, long)[] { (0L, 1L), (0L, 2L), (1L, 1L), (1L, 2L), (2L, 1L), (2L, 2L) }));
        // Una ventana: el cuadro (2, 1) y (2, 2).
        long window = cells(DartList<(long, long)>.Of(new (long, long)[] { (2L, 1L), (2L, 2L) }));
        Comprobar.Group("la regla", () =>
        {
            Comprobar.Test("una puerta y una ventana valen", () =>
            {
                Comprobar.Expect(WallHoles.Why(Pieces.ParedPiedra, door), Comprobar.IsNull);
                Comprobar.Expect(WallHoles.Why(Pieces.Pared, window), Comprobar.IsNull);
                Comprobar.Expect(WallHoles.Why(Pieces.ParedLadrillo, door | window), Comprobar.IsNull);
            });
            Comprobar.Test("una fila o una columna entera abierta: «El hueco es demasiado grande»", () =>
            {
                long row = cells(DartList<(long, long)>.Of(new (long, long)[] { (1L, 0L), (1L, 1L), (1L, 2L), (1L, 3L) }));
                long col = cells(DartList<(long, long)>.Of(new (long, long)[] { (0L, 3L), (1L, 3L), (2L, 3L), (3L, 3L) }));
                Comprobar.Expect(WallHoles.Why(Pieces.ParedPiedra, row), "El hueco es demasiado grande");
                Comprobar.Expect(WallHoles.Why(Pieces.ParedPiedra, col), "El hueco es demasiado grande");
            });
            Comprobar.Test("un pedazo suelto tampoco", () =>
            {
                // El cuadro (2, 1) queda rodeado de huecos.
                long island = cells(DartList<(long, long)>.Of(new (long, long)[] { (2L, 0L), (2L, 2L), (1L, 1L), (3L, 1L) }));
                Comprobar.Expect(WallHoles.Why(Pieces.ParedPiedra, island), "El hueco es demasiado grande");
            });
            Comprobar.Test("la media pared tiene 2 filas", () =>
            {
                Comprobar.Expect(WallHoles.RowsOf(Pieces.MediaPared), 2L);
                Comprobar.Expect(WallHoles.RowsOf(Pieces.ParedSillar), 4L);
                Comprobar.Expect(WallHoles.Why(Pieces.MediaPared, cells(DartList<(long, long)>.Of(new (long, long)[] { (1L, 1L) }))), Comprobar.IsNull);
                Comprobar.Expect(WallHoles.Why(Pieces.MediaPared, cells(DartList<(long, long)>.Of(new (long, long)[] { (2L, 1L) }))), Comprobar.IsNotNull);
            });
            Comprobar.Test("solo las paredes se abren", () =>
            {
                Comprobar.Expect(WallHoles.Why(Pieces.Suelo, cells(DartList<(long, long)>.Of(new (long, long)[] { (0L, 0L) }))), Comprobar.IsNotNull);
                Comprobar.Expect(WallHoles.CanHole(Pieces.ParedAdobe), Comprobar.IsTrue);
            });
            Comprobar.Test("el cuadro de un punto de la pared", () =>
            {
                Comprobar.Expect(WallHoles.CellAt(Pieces.Pared, -0.19, 0.01), (0L, 0L));
                Comprobar.Expect(WallHoles.CellAt(Pieces.Pared, 0.19, 0.41), (3L, 3L));
                Comprobar.Expect(WallHoles.CellAt(Pieces.Pared, 0.05, 0.2), (1L, 2L));
                Comprobar.Expect(WallHoles.CellAt(Pieces.Pared, 0.25, 0.2), Comprobar.IsNull);
            });
            Comprobar.Test("abrir es gratis; cerrar, un cuarto del material; vidrio, 1", () =>
            {
                Comprobar.Expect(WallHoles.Cost(Pieces.ParedPiedra, 0L, door), Comprobar.IsEmpty);
                Comprobar.Expect(WallHoles.Cost(Pieces.ParedPiedra, door, 0L), new DartMap<string, long> { { "piedra", 6L } });
                Comprobar.Expect(WallHoles.Cost(Pieces.Pared, window, 0L), new DartMap<string, long> { { "madera", 2L } });
                long glass = window | (D.Shl(WallHoles.Bit(2L, 1L), 16));
                Comprobar.Expect(WallHoles.Cost(Pieces.Pared, window, glass), new DartMap<string, long> { { "vidrio", 1L } });
                Comprobar.Expect(WallHoles.Glass(glass), WallHoles.Bit(2L, 1L));
            });
        });
        Comprobar.Test("los huecos de la prueba v3_ventanas valen y caen en sus paredes", () =>
        {
            var types = D.Build(new DartSet<string>(), l1_ =>
            {
                foreach ((double H, string Type, double X, double Yaw, double Z) p in ObraProbe.HoledWalls.Pieces)
                {
                    l1_.Add(p.Type);
                }
            });
            foreach (var e in ObraProbe.HoleMasks.Entries)
            {
                Comprobar.Expect(WallHoles.Why(((string)(object)e.Key), D.L(e.Value)), Comprobar.IsNull, reason: ((string)(object)e.Key));
                Comprobar.Expect(types, Comprobar.Contains(((string)(object)e.Key)));
            }
        });
        Comprobar.Test("la máscara se guarda como m y vuelve", () =>
        {
            var p = new PieceRecord(id: 3L, @base: 1L, type: Pieces.Pared, x: 0.35, z: 0.0, h: 0.0, yaw: 0.0, author: "a", born: 0.0, mask: window);
            Comprobar.Expect(p.ToJson()["m"], window);
            Comprobar.Expect(PieceRecord.FromJson(p.ToJson()).Mask, window);
            var plain = p.WithMask(0L);
            Comprobar.Expect(plain.ToJson().ContainsKey("m"), Comprobar.IsFalse);
            Comprobar.Expect(PieceRecord.FromJson(plain.ToJson()).Mask, 0L);
        });
        Comprobar.Test("el anfitrión valida el pedido hueco y el cambio huecos lo aplica", () =>
        {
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
                { "o", Pieces.ParedPiedra },
                { "x", 0.35 },
                { "z", 0.0 },
                { "h", 0.0 },
                { "g", 0.0 },
                { "inv", Pieces.Of(Pieces.ParedPiedra).Cost },
                { "cofres", new DartMap<string, object>() },
                { "j", "1" },
            }, 100.0);
            foreach (var c in @out)
            {
                host.Apply(c, me: "1");
            }
            var wall = ((PieceRecord)(object)host.Pieces.Values.Single);
            DartMap<string, object> ask(long m)
            {
                return new DartMap<string, object>
                {
                    { "k", "hueco" },
                    { "p", wall.Id },
                    { "m", m },
                    { "inv", WallHoles.Cost(wall.Type, host.Pieces[wall.Id].Mask, m) },
                    { "cofres", new DartMap<string, object>() },
                    { "j", "1" },
                };
            }
            // Una fila entera: no.
            Comprobar.Expect(authority.Handle(ask(cells(DartList<(long, long)>.Of(new (long, long)[] { (1L, 0L), (1L, 1L), (1L, 2L), (1L, 3L) }))), 101.0), Comprobar.IsEmpty);
            @out = authority.Handle(ask(door), 101.0);
            Comprobar.Expect(((DartMap<string, object>)(object)@out.Single)["k"], "huecos");
            var fx = host.Apply(((DartMap<string, object>)(object)@out.Single), me: "1");
            Comprobar.Expect(host.Pieces[wall.Id].Mask, door);
            Comprobar.Expect(fx.Spent, Comprobar.IsEmpty);
            // Cerrar la puerta cuesta piedra.
            @out = authority.Handle(ask(0L), 102.0);
            var fx2 = host.Apply(((DartMap<string, object>)(object)@out.Single), me: "1");
            Comprobar.Expect(host.Pieces[wall.Id].Mask, 0L);
            Comprobar.Expect(fx2.Spent, new DartMap<string, long> { { "piedra", 6L } });
        });
        Comprobar.Group("la malla", () =>
        {
            foreach (var type in WallHoles.Holeable)
            {
                Comprobar.Test($"{type}: sin nada dentro del hueco, salvo el marco", () =>
                {
                    long rows = WallHoles.RowsOf(type);
                    long mask = (rows == 4) ? door | window : cells(DartList<(long, long)>.Of(new (long, long)[] { (1L, 1L), (1L, 2L) }));
                    var m = WallHoleMeshes.Model(type, mask);
                    var whole = PieceMeshes.Model(type);
                    Comprobar.Expect(m.TriangleCount, Comprobar.GreaterThan(0L));
                    const double half = 0.2;
                    const double cw = 0.1;
                    const double ch = 0.105;
                    // El centro de cada cuadro abierto, con 0,02 de margen para el
                    // marco: ningún triángulo lo cruza.
                    for (long r = 0; r < rows; r++)
                    {
                        for (long c = 0; c < WallHoles.Cols; c++)
                        {
                            if ((mask & WallHoles.Bit(r, c)) == 0)
                            {
                                continue;
                            }
                            double x0 = (-half) + c * cw + 0.02;
                            double x1 = (-half) + (c + 1) * cw - 0.02;
                            double y0 = r * ch + 0.025;
                            double y1 = (r + 1) * ch - 0.025;
                            for (long t = 0; t < m.Indices.Length; t += 3L)
                            {
                                var ps = D.Build(new DartList<Vector3>(), l2_ =>
                                {
                                    for (long k = 0; k < 3; k++)
                                    {
                                        l2_.Add(m.Position((long)m.Indices[t + k]));
                                    }
                                });
                                double cx = (ps[0].X + ps[1].X + ps[2].X) / 3L;
                                double cy = (ps[0].Y + ps[1].Y + ps[2].Y) / 3L;
                                bool inside = cx > x0 && cx < x1 && cy > y0 && cy < y1;
                                Comprobar.Expect(inside, Comprobar.IsFalse, reason: $"{type}: triángulo en el hueco ({r}, {c})");
                            }
                        }
                    }
                    // No crece sin medida (el marco suma pocas cajas).
                    Comprobar.Expect(m.TriangleCount, Comprobar.LessThan(whole.TriangleCount * 4 + 400));
                });
            }
            Comprobar.Test("el vidrio tapa el hueco con un panel", () =>
            {
                long glass = window | (D.Shl(window, 16));
                var a = WallHoleMeshes.Model(Pieces.Pared, window);
                var b = WallHoleMeshes.Model(Pieces.Pared, glass);
                Comprobar.Expect(b.TriangleCount, a.TriangleCount + 2L * 12L);
            });
            Comprobar.Test("armar una variante tarda ≤ 2 ms", () =>
            {
                var masks = DartList<long>.Of(new long[]
                {
                    door,
                    window,
                    door | window,
                    cells(DartList<(long, long)>.Of(new (long, long)[] { (3L, 0L) })),
                    cells(DartList<(long, long)>.Of(new (long, long)[] { (1L, 1L) })),
                    cells(DartList<(long, long)>.Of(new (long, long)[] { (0L, 0L), (1L, 0L) })),
                });
                foreach (long m in masks)
                {
                    WallHoleMeshes.Build(Pieces.ParedLadrillo, m);
                    // calentar
                }
                var sw = new DartStopwatch();
                sw.Start();
                long n = 0;
                foreach (var type in WallHoles.Holeable)
                {
                    foreach (long m in masks)
                    {
                        if (WallHoles.Why(type, m) is not null)
                        {
                            continue;
                        }
                        WallHoleMeshes.Build(type, m);
                        n++;
                    }
                }
                double ms = ((double)sw.ElapsedMicroseconds / 1000) / n;
                D.Print($"variante de pared con huecos: {D.ToStringAsFixed(ms, 2L)} ms");
                Comprobar.Expect(ms, Comprobar.LessThan(2.0));
            });
        });
        Comprobar.Test("por el hueco de la puerta se pasa: no hay cápsula ahí", () =>
        {
            var b = new BuildBase(1L, Vector3.Create(0.0, 12500.0, 0.0), Vector3.Create(0.0, 1.0, 0.0), "x");
            var wall = new PieceRecord(id: 1L, @base: 1L, type: Pieces.ParedPiedra, x: 0.35, z: 0.0, h: 0.0, yaw: 0.0, author: "", born: 0.0);
            DartList<Vector2> centers(PieceRecord p)
            {
                float[] r = PieceRecords.Solids(b, DartList<PieceRecord>.Of(new PieceRecord[] { p }));
                return D.Build(new DartList<Vector2>(), l3_ =>
                {
                    for (long iLoop = 0; iLoop < r.Length; iLoop += Obstacle.Stride)
                    {
                        long i = iLoop;
                        l3_.Add(((System.Func<Vector2>)(() =>
                        {
                            (double H, double X, double Z) l = b.Frame.ToLocal(Vector3.Create((double)r[i], (double)r[i + 1], (double)r[i + 2]));
                            return Vector2.Create(l.X, l.H);
                        }))());
                    }
                });
            }
            double s = Pieces.Of(Pieces.ParedPiedra).Scale;
            // Entera: algo choca al medio, abajo.
            bool blocksDoor(DartList<Vector2> cs, double half)
            {
                return cs.Any((Vector2 c) => System.Math.Abs((c.X - 0.35)) < half && c.Y < 2L * WallHoles.CellH * s);
            }
            Comprobar.Expect(blocksDoor(centers(wall), 0.1), Comprobar.IsTrue);
            var holed = centers(wall.WithMask(door));
            // Con la puerta: las de abajo quedan a los costados (afuera de las
            // columnas 1 y 2) y arriba sigue el dintel.
            foreach (var c in holed)
            {
                if (c.Y > 3L * WallHoles.CellH * s)
                {
                    continue;
                }
                Comprobar.Expect(System.Math.Abs((c.X - 0.35)), Comprobar.GreaterThan(0.12 * s), reason: $"cápsula en el hueco: {D.S(c)}");
            }
            Comprobar.Expect(holed.Any((Vector2 c) => c.Y > 3L * WallHoles.CellH * s), Comprobar.IsTrue);
        });
    }
}
