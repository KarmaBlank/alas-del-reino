// Traducido de test/features/map/map_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Map;

public static partial class MapTestLib
{

    public static void MainOf()
    {
        const double r = 12500.0;
        Comprobar.Group("grilla (mapa_y_marcas.md §3.1)", () =>
        {
            Comprobar.Test("ida y vuelta dirección → celda → centro, a menos de ½ celda", () =>
            {
                var rnd = new DartRandom(3L);
                for (long k = 0; k < 2000; k++)
                {
                    var d = Vector3.Create(rnd.NextDouble() * 2L - 1L, rnd.NextDouble() * 2L - 1L, rnd.NextDouble() * 2L - 1L);
                    if (d.Length2 < 1e-6)
                    {
                        continue;
                    }
                    d.Normalize();
                    (long Face, long I, long J) c = MapGrid.CellOf(d);
                    var back = MapGrid.CenterOf(c);
                    double ang = System.Math.Acos(D.Clamp((double)back.Dot(d), -1.0, 1.0));
                    // Una celda es ≤ (π/2)/512 rad por lado: media diagonal ≤ 0,71.
                    Comprobar.Expect(ang * r, Comprobar.LessThan((((0.75 * System.Math.PI) / 2L) / MapGrid.N) * r), reason: $"{D.S(d)} → {D.S(c)}");
                    Comprobar.Expect(MapGrid.CellOf(back), c);
                }
            });
            Comprobar.Test("las seis caras se tocan sin huecos en las aristas", () =>
            {
                // Un arco que cruza la arista entre +X y +Z: celdas vecinas cerca.
                (long Face, long I, long J)? last = default;
                for (double t = 0.0; t <= 1.0; t += 0.0005)
                {
                    var d = Vector3.Create(System.Math.Cos((t * System.Math.PI) / 2L), 0.1, System.Math.Sin((t * System.Math.PI) / 2L));
                    d.Normalize();
                    (long Face, long I, long J) c = MapGrid.CellOf(d);
                    var p = MapGrid.CenterOf(c);
                    Comprobar.Expect(p.Dot(d), Comprobar.GreaterThan(System.Math.Cos(((1.5 * System.Math.PI) / 2L) / MapGrid.N)));
                    last = c;
                }
                Comprobar.Expect(last.Value.Face, 4L);
            });
        });
        Comprobar.Group("revelar (§3.2)", () =>
        {
            Comprobar.Test("el radio crece con la altura hasta el tope", () =>
            {
                Comprobar.Expect(Reveal.Radius(0.0), Reveal.Ground);
                Comprobar.Expect(Reveal.Radius(100.0), Reveal.Ground + 120L);
                Comprobar.Expect(Reveal.Radius(5000.0), Reveal.Max);
                Comprobar.Expect(Reveal.Radius(-30.0), Reveal.Ground);
            });
            Comprobar.Test("revela el disco y nada fuera, también sobre una arista", () =>
            {
                foreach (var center in DartList<Vector3>.Of(new Vector3[]
                {
                    D.Also(Vector3.Create(0.3, 0.2, 1.0), o1_ => { o1_.Normalize(); }),
                    D.Also(Vector3.Create(1.0, 1.0, 0.999), o2_ => { o2_.Normalize(); }),
                }))
                {
                    var g = new MapGrid();
                    var cells = g.RevealDisc(center, 600.0, r);
                    Comprobar.Expect(cells, Comprobar.IsNotEmpty);
                    // Las celdas nuevas no se repiten y ya quedan marcadas.
                    Comprobar.Expect(cells.ToSet().Length, cells.Length);
                    foreach ((long Face, long I, long J) c in cells)
                    {
                        Comprobar.Expect(g.Explored(c), Comprobar.IsTrue);
                        double ang = System.Math.Acos(D.Clamp((double)MapGrid.CenterOf(c).Dot(center), -1L, 1L));
                        // El centro de cada celda está dentro del disco (más ½ celda).
                        Comprobar.Expect(ang * r, Comprobar.LessThan(600L + 40L));
                    }
                    // Un punto bien adentro está revelado; uno fuera, no.
                    Comprobar.Expect(g.Explored(MapGrid.CellOf(center)), Comprobar.IsTrue);
                    var t = Vector3.Create(0.0, 1.0, 0.0).Cross(center);
                    t.Normalize();
                    var far = ((center * System.Math.Cos(900L / r)) + (t * System.Math.Sin(900L / r)));
                    Comprobar.Expect(g.Explored(MapGrid.CellOf(far)), Comprobar.IsFalse);
                    var near = ((center * System.Math.Cos(500L / r)) + (t * System.Math.Sin(500L / r)));
                    Comprobar.Expect(g.Explored(MapGrid.CellOf(near)), Comprobar.IsTrue);
                    // Revelar otra vez no da celdas nuevas.
                    Comprobar.Expect(g.RevealDisc(center, 600.0, r), Comprobar.IsEmpty);
                }
            });
            Comprobar.Test("el área revelada es la del disco (±15 %)", () =>
            {
                var g = new MapGrid();
                var c = Vector3.Create(0.2, 0.9, 0.1);
                c.Normalize();
                g.RevealDisc(c, 1000.0, r);
                // Área media de una celda: 4πr² / (6·512²).
                double cell = (4L * System.Math.PI * r * r) / (6 * MapGrid.N * MapGrid.N);
                double area = g.ExploredCount * cell;
                Comprobar.Expect(area / (System.Math.PI * 1000L * 1000L), Comprobar.CloseTo(1L, 0.15));
            });
        });
        Comprobar.Group("guardado (§7)", () =>
        {
            Comprobar.Test("ida y vuelta; los trozos vacíos no se guardan", () =>
            {
                var g = new MapGrid();
                g.RevealDisc(D.Also(Vector3.Create(1.0, 0.2, 0.1), o3_ => { o3_.Normalize(); }), 300.0, r);
                // Un trozo tocado sin celdas (setColor no crea nada).
                var json = g.ToJson();
                Comprobar.Expect(json, Comprobar.IsNotEmpty);
                var h = new MapGrid();
                var cells = h.Load(json.Cast<string, object>());
                Comprobar.Expect(cells.Length, g.ExploredCount);
                Comprobar.Expect(h.ExploredCount, g.ExploredCount);
                foreach ((long Face, long I, long J) c in cells)
                {
                    Comprobar.Expect(g.Explored(c), Comprobar.IsTrue);
                }
                Comprobar.Expect(new MapGrid().ToJson(), Comprobar.IsEmpty);
            });
            Comprobar.Test("un guardado roto no rompe nada", () =>
            {
                var g = new MapGrid();
                Comprobar.Expect(g.Load(new DartMap<string, object> { { "x", "y" }, { "9:0:0", "AAAA" }, { "0:0:0", 3L } }), Comprobar.IsEmpty);
                Comprobar.Expect(g.Load(null), Comprobar.IsEmpty);
            });
            Comprobar.Test("empaquetar celdas", () =>
            {
                foreach ((long Face, long I, long J) c in DartList<(long Face, long I, long J)>.Of(new (long Face, long I, long J)[]
                {
                    (Face: 0L, I: 0L, J: 0L),
                    (Face: 5L, I: 511L, J: 511L),
                    (Face: 3L, I: 17L, J: 400L),
                }))
                {
                    Comprobar.Expect(MapPainterLib.UnpackCell(MapPainterLib.PackCell(c)), c);
                }
            });
        });
        Comprobar.Group("marcas (§5)", () =>
        {
            Comprobar.Test("poner, quitar, haz y tope", () =>
            {
                var m = new MapMarks();
                var a = m.Add(Vector3.Create(0.0, 0.0, 1.0), MarkIcon.Gema, beam: true);
                Comprobar.Expect(a.Beam, Comprobar.IsTrue);
                Comprobar.Expect(m.ToggleBeam(a.Id), Comprobar.IsTrue);
                Comprobar.Expect(a.Beam, Comprobar.IsFalse);
                for (long k = 1; k < MapMarks.Limit; k++)
                {
                    Comprobar.Expect(m.Add(Vector3.Create((double)k, 1.0, 0.0), MarkIcon.Hoja), Comprobar.IsNotNull);
                }
                Comprobar.Expect(m.Full, Comprobar.IsTrue);
                Comprobar.Expect(m.Add(Vector3.Create(0.0, 1.0, 0.0), MarkIcon.Ojo), Comprobar.IsNull);
                Comprobar.Expect(m.Remove(a.Id), Comprobar.IsTrue);
                Comprobar.Expect(m.Remove(a.Id), Comprobar.IsFalse);
                Comprobar.Expect(m.Full, Comprobar.IsFalse);
            });
            Comprobar.Test("la más cercana dentro de un ángulo", () =>
            {
                var m = new MapMarks();
                var a = m.Add(Vector3.Create(0.0, 0.0, 1.0), MarkIcon.Casa);
                m.Add(Vector3.Create(0.0, 1.0, 0.0), MarkIcon.Casa);
                Comprobar.Expect((m.Nearest(Vector3.Create(0.01, 0.0, 1.0), 0.05) is { } t4_ ? ((long?)t4_.Id) : default(long?)), a.Id);
                Comprobar.Expect(m.Nearest(Vector3.Create(1.0, 0.0, 1.0), 0.05), Comprobar.IsNull);
            });
            Comprobar.Test("la que se apunta desde el ojo", () =>
            {
                var m = new MapMarks();
                var a = m.Add(Vector3.Create(0.0, 0.0, 1.0), MarkIcon.Casa);
                var eye = Vector3.Create(0.0, 0.0, r + 50L) + (Vector3.Create(0.0, 1.0, 0.0) * 500.0);
                var at = Vector3.Create(0.0, 0.0, r) - eye;
                Comprobar.Expect((m.Aimed(eye, at, 0.02, (Vector3 _1) => r) is { } t5_ ? ((long?)t5_.Id) : default(long?)), a.Id);
                Comprobar.Expect(m.Aimed(eye, -at, 0.02, (Vector3 _1) => r), Comprobar.IsNull);
            });
            Comprobar.Test("ida y vuelta en JSON", () =>
            {
                var m = new MapMarks();
                m.Add(Vector3.Create(0.0, 0.0, 1.0), MarkIcon.Gema, beam: true);
                m.Add(Vector3.Create(0.0, 1.0, 0.0), MarkIcon.Bandera);
                var n = new MapMarks();
                n.Load(m.ToJson());
                Comprobar.Expect(n.Length, 2L);
                Comprobar.Expect(((MapMark)(object)n.All.First).Icon, MarkIcon.Gema);
                Comprobar.Expect(((MapMark)(object)n.All.First).Beam, Comprobar.IsTrue);
                Comprobar.Expect(((MapMark)(object)n.All.Last).Beam, Comprobar.IsFalse);
                // El id siguiente no choca.
                var c = n.Add(Vector3.Create(1.0, 0.0, 0.0), MarkIcon.Ojo);
                Comprobar.Expect(n.All.Where((MapMark x) => x.Id == c.Id).Length, 1L);
                n.Load("basura");
                Comprobar.Expect(n.Length, 0L);
            });
        });
        Comprobar.Group("proyección del mapa grande (§4)", () =>
        {
            Comprobar.Test("ida y vuelta, norte arriba y distancias reales", () =>
            {
                var center = Vector3.Create(0.4, 0.3, 0.8);
                center.Normalize();
                var p = new MapProjection(center, r);
                foreach (var it6_ in DartList<(double, double)>.Of(new (double, double)[] { (0.0, 0.0), (300.0, -200.0), (-4000.0, 6000.0) }))
                {
                    double x = it6_.Item1;
                    double y = it6_.Item2;
                    var d = p.ToSphere(x, y);
                    (double X, double Y) q2 = p.ToPlane(d);
                    Comprobar.Expect(q2.X, Comprobar.CloseTo(x, 0.05));
                    Comprobar.Expect(q2.Y, Comprobar.CloseTo(y, 0.05));
                    double ang = System.Math.Acos(D.Clamp((double)d.Dot(center), -1L, 1L));
                    Comprobar.Expect(ang * r, Comprobar.CloseTo(System.Math.Sqrt(x * x + y * y), 0.05));
                }
                // Un punto un poco más al norte (+Y del planeta) sale arriba.
                var north = (center + Vector3.Create(0.0, 0.01, 0.0));
                north.Normalize();
                (double X, double Y) q = p.ToPlane(north);
                Comprobar.Expect(q.Y, Comprobar.GreaterThan(0L));
                Comprobar.Expect(System.Math.Abs(q.X), Comprobar.LessThan(q.Y * 0.01));
            });
            Comprobar.Test("derecha = arriba × adelante, como el radar", () =>
            {
                var p = new MapProjection(Vector3.Create(0.0, 0.0, 1.0), r, heading: Vector3.Create(0.0, 1.0, 0.0));
                // Arriba (0,0,1) × adelante (0,1,0) = (−1,0,0).
                Comprobar.Expect(p.East.X, Comprobar.CloseTo(-1L, 1e-9));
                (double X, double Y) q = p.ToPlane(D.Also(Vector3.Create(-0.01, 0.0, 1.0), o7_ => { o7_.Normalize(); }));
                Comprobar.Expect(q.X, Comprobar.GreaterThan(0L));
            });
            Comprobar.Test("en el polo no se rompe", () =>
            {
                var p = new MapProjection(Vector3.Create(0.0, 1.0, 0.0), r);
                Comprobar.Expect(p.North.Length, Comprobar.CloseTo(1L, 1e-9));
                var d = p.ToSphere(100.0, 50.0);
                (double X, double Y) q = p.ToPlane(d);
                Comprobar.Expect(q.X, Comprobar.CloseTo(100L, 0.05));
            });
        });
        Comprobar.Group("dibujo (§3.4, §8)", () =>
        {
            Comprobar.Test("lo cartografiado en color, lo demás papel, borde suave", () =>
            {
                var g = new MapGrid();
                var c = Vector3.Create(0.2, 0.9, 0.1);
                c.Normalize();
                foreach ((long Face, long I, long J) cell in g.RevealDisc(c, 300.0, r))
                {
                    g.SetColor(cell, 0xFF208040L);
                }
                var p = new MapProjection(c, r);
                var sw = new DartStopwatch();
                sw.Start();
                byte[] px = MapRaster.Render(g, p, 128L, 600.0);
                long mini = sw.ElapsedMicroseconds;
                long at(long x, long y, long ch)
                {
                    return (long)px[(y * 128 + x) * 4 + ch];
                }
                // El centro, verde; la esquina (fuera del disco), papel.
                Comprobar.Expect(at(64L, 64L, 1L), Comprobar.GreaterThan(at(64L, 64L, 0L) + 40));
                Comprobar.Expect(at(2L, 2L, 0L), MapColors.Paper.R);
                Comprobar.Expect(at(2L, 2L, 2L), MapColors.Paper.B);
                // Junto al borde del disco (300 u = 32 px), un tono intermedio.
                long edge = at(64L + 30L, 64L, 0L);
                Comprobar.Expect(edge, Comprobar.LessThan(MapColors.Paper.R));
                Comprobar.Expect(edge, Comprobar.GreaterThan(0x20L));
                sw.Reset();
                MapRaster.Render(g, p, 512L, 4000.0);
                D.Print(($"minimapa 128²: {D.S((double)mini / 1000)} ms; mapa 512²: " + $"{D.S((double)sw.ElapsedMicroseconds / 1000)} ms (isolate)"));
            });
        });
    }
}
