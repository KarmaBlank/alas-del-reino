// Traducido de test/features/building/v3_drag_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Building;
using Pieces = global::Worldloom.Features.Building.Domain.Pieces;

public static partial class V3DragTestLib
{
    public const double C = 0.7;
    public const double L = 0.735;

    public static (bool Free, double H, long Level, string Slot, double X, double Yaw, double Z) At(string type, double x, double z, long level, double yaw = 0.0)
    {
        var d = Pieces.Of(type);
        return (Free: false, H: level * V3DragTestLib.L, Level: level, Slot: BuildGrid.SlotOf(d, x, z, yaw, level), X: x, Yaw: yaw, Z: z);
    }

    public static (double, double, double) Towards((double, double, double) from, (double, double, double) to)
    {
        double x = to.Item1 - from.Item1;
        double y = to.Item2 - from.Item2;
        double z = to.Item3 - from.Item3;
        double n = System.Math.Sqrt(x * x + y * y + z * z);
        return (x / n, y / n, z / n);
    }

    /// <summary>Arrastra de [a] a [b] y da los lugares por los que pasa.</summary>
    public static DartList<(bool Free, double H, long Level, string Slot, double X, double Yaw, double Z)> Drag(string type, (bool Free, double H, long Level, string Slot, double X, double Yaw, double Z) p, (double, double, double) eye, (double, double, double) a, (double, double, double) b)
    {
        var d = BuildDrag.Start(Pieces.Of(type), p, eye, V3DragTestLib.Towards(eye, a));
        DartList<(bool Free, double H, long Level, string Slot, double X, double Yaw, double Z)> @out = new DartList<(bool Free, double H, long Level, string Slot, double X, double Yaw, double Z)>();
        for (long k = 0; k < 100; k++)
        {
            (bool Free, double H, long Level, string Slot, double X, double Yaw, double Z)? n = d.Next(eye, V3DragTestLib.Towards(eye, b));
            if (n is null)
            {
                break;
            }
            @out.Add(n.Value);
            d.Advance(n.Value);
        }
        return @out;
    }

    public static PieceRecord Rec(long id, string type, (bool Free, double H, long Level, string Slot, double X, double Yaw, double Z) p, long mask = 0)
    {
        return new PieceRecord(id: id, @base: 1L, type: type, x: p.X, z: p.Z, h: p.H, yaw: p.Yaw, author: "", born: 0.0, mask: mask);
    }

    public static void MainOf()
    {
        Comprobar.Test("un poste arrastrado hacia abajo baja en línea, tramo a tramo", () =>
        {
            (double, double, double) eye = (-2.0, 1.5, 0.3);
            var @out = V3DragTestLib.Drag(Pieces.PiloteTronco, V3DragTestLib.At(Pieces.PiloteTronco, 0.0, 0.0, 0L), eye, (0.0, 0.3, 0.0), (0.0, 0.3 - 5L * V3DragTestLib.L, 0.0));
            Comprobar.Expect(D.Build(new DartList<long>(), l1_ =>
            {
                foreach ((bool Free, double H, long Level, string Slot, double X, double Yaw, double Z) p in @out)
                {
                    l1_.Add(p.Level);
                }
            }), DartList<long>.Of(new long[] { -1L, -2L, -3L, -4L, -5L }));
            Comprobar.Expect(@out.Every(((bool Free, double H, long Level, string Slot, double X, double Yaw, double Z) p) => (p.X == 0) && (p.Z == 0)), Comprobar.IsTrue);
            Comprobar.Expect(D.Build(new DartSet<string>(), l2_ =>
            {
                foreach ((bool Free, double H, long Level, string Slot, double X, double Yaw, double Z) p in @out)
                {
                    l2_.Add(p.Slot);
                }
            }).Length, 5L);
        });
        Comprobar.Test("bajando se corta en el tramo que ya toca el suelo", () =>
        {
            (double, double, double) eye = (-2.0, 1.5, 0.3);
            var type = Pieces.PiloteTronco;
            const double ground = -2.07;
            var d = BuildDrag.Start(Pieces.Of(type), V3DragTestLib.At(type, 0.0, 0.0, 0L), eye, V3DragTestLib.Towards(eye, (0.0, 0.3, 0.0)));
            DartList<double> feet = new DartList<double>();
            while (true)
            {
                (bool Free, double H, long Level, string Slot, double X, double Yaw, double Z)? n = d.Next(eye, V3DragTestLib.Towards(eye, (0.0, 0.3 - 9L * V3DragTestLib.L, 0.0)));
                if ((n is null) || d.Buried(n.Value, ground))
                {
                    break;
                }
                feet.Add(n.Value.H);
                d.Advance(n.Value);
            }
            Comprobar.Expect(feet.Length, 2L);
            // El último se ajusta lo que le falta: no hace falta otro adentro.
            Comprobar.Expect(PillarDepth.DepthOf(PillarDepth.MaskAt(type, D.R(feet.Last) - ground)), Comprobar.CloseTo(0.6, 0.02));
        });
        Comprobar.Test("un clic corto no pone de más", () =>
        {
            (double, double, double) eye = (-2.0, 1.5, 0.3);
            foreach (var t in DartList<string>.Of(new string[] { Pieces.PiloteTronco, Pieces.Suelo }))
            {
                (bool Free, double H, long Level, string Slot, double X, double Yaw, double Z) p = (t == Pieces.Suelo) ? V3DragTestLib.At(t, V3DragTestLib.C / 2L, V3DragTestLib.C / 2L, 0L) : V3DragTestLib.At(t, 0.0, 0.0, 0L);
                Comprobar.Expect(V3DragTestLib.Drag(t, p, eye, (0.1, 0.0, 0.1), (0.1, 0.05, 0.12)), Comprobar.IsEmpty, reason: t);
            }
        });
        Comprobar.Test("un piso sigue en su nivel y una pared en su plano", () =>
        {
            (double, double, double) eye = (0.35, 1.6, -2.0);
            var floor = V3DragTestLib.Drag(Pieces.Suelo, V3DragTestLib.At(Pieces.Suelo, V3DragTestLib.C / 2L, V3DragTestLib.C / 2L, 0L), eye, (V3DragTestLib.C / 2L, 0.0, V3DragTestLib.C / 2L), ((V3DragTestLib.C / 2L) + 2L * V3DragTestLib.C, 0.0, (V3DragTestLib.C / 2L) + V3DragTestLib.C));
            Comprobar.Expect(floor.Length, 3L);
            Comprobar.Expect(floor.Every(((bool Free, double H, long Level, string Slot, double X, double Yaw, double Z) p) => p.Level == 0), Comprobar.IsTrue);
            Comprobar.Expect((((bool Free, double H, long Level, string Slot, double X, double Yaw, double Z))(object)floor.Last).X, Comprobar.CloseTo((V3DragTestLib.C / 2L) + 2L * V3DragTestLib.C, 1e-9));
            Comprobar.Expect((((bool Free, double H, long Level, string Slot, double X, double Yaw, double Z))(object)floor.Last).Z, Comprobar.CloseTo((V3DragTestLib.C / 2L) + V3DragTestLib.C, 1e-9));
            var wall = Pieces.All.FirstWhere((PieceDef d) => (d.Category == PieceCategory.Walls) && (d.Snap == Snap.Edge) && System.Math.Abs(((d.ModelHeight / BaseRules.ModelLevel) - 1L)) < 0.05).Id;
            foreach (double yaw in DartList<double>.Of(new double[] { 0.0, System.Math.PI }))
            {
                var w = V3DragTestLib.Drag(wall, V3DragTestLib.At(wall, V3DragTestLib.C / 2L, 0.0, 0L, yaw), eye, (V3DragTestLib.C / 2L, 0.3, 0.0), ((V3DragTestLib.C / 2L) + 3L * V3DragTestLib.C, 0.3 + V3DragTestLib.L, 0.0));
                Comprobar.Expect(w.Length, 4L, reason: $"giro {D.S(yaw)}");
                Comprobar.Expect((((bool Free, double H, long Level, string Slot, double X, double Yaw, double Z))(object)w.Last).Level, 1L);
                Comprobar.Expect((((bool Free, double H, long Level, string Slot, double X, double Yaw, double Z))(object)w.Last).X, Comprobar.CloseTo((V3DragTestLib.C / 2L) + 3L * V3DragTestLib.C, 1e-9));
                Comprobar.Expect(D.Build(new DartSet<string>(), l3_ =>
                {
                    foreach ((bool Free, double H, long Level, string Slot, double X, double Yaw, double Z) p in w)
                    {
                        l3_.Add(p.Slot);
                    }
                }).Length, 4L);
            }
        });
        Comprobar.Test("las vallas, caminos, puertas y muebles no se arrastran", () =>
        {
            foreach (var d in Pieces.All)
            {
                if ((d.Category == PieceCategory.Fences) || d.IsPath || (d.Category == PieceCategory.Openings) || (d.Category == PieceCategory.Furniture) || (d.Category == PieceCategory.Stations) || (d.Category == PieceCategory.Energy) || (d.Category == PieceCategory.Raft))
                {
                    Comprobar.Expect(BuildDrag.Works(d), Comprobar.IsFalse, reason: d.Id);
                }
            }
        });
        Comprobar.Test("un poste mide un piso: solo el último baja a tocar el suelo", () =>
        {
            var t = Pieces.PilarPiedra;
            Comprobar.Expect(PillarDepth.DepthOf(PillarDepth.MaskAt(t, 0.4)), Comprobar.CloseTo(0.4, 0.011));
            Comprobar.Expect(PillarDepth.DepthOf(PillarDepth.MaskAt(t, V3DragTestLib.L + 0.05)), 0L);
            Comprobar.Expect(PillarDepth.DepthOf(PillarDepth.MaskAt(t, 30.0)), 0L);
            // El cimiento de celda sigue como antes.
            Comprobar.Expect(PillarDepth.DepthOf(PillarDepth.MaskAt(Pieces.CimientoPiedra, 1.2)), Comprobar.CloseTo(1.2, 0.011));
        });
        foreach (var t in DartList<string>.Of(new string[] { Pieces.PilarPiedra, Pieces.PiloteTronco }))
        {
            Comprobar.Test($"acantilado: {t} cuelga tramo a tramo hasta el fondo", () =>
            {
                const double cliff = -8.620000000000001;
                double ground(double x, double z)
                {
                    return (x < 0.1) ? 0.0 : cliff;
                }
                var sup = new BuildSupport(DartList<PieceRecord>.Of(new PieceRecord[]
                {
                    V3DragTestLib.Rec(1L, Pieces.Suelo, V3DragTestLib.At(Pieces.Suelo, (-V3DragTestLib.C) / 2L, V3DragTestLib.C / 2L, 0L)),
                    V3DragTestLib.Rec(2L, Pieces.Suelo, V3DragTestLib.At(Pieces.Suelo, V3DragTestLib.C / 2L, V3DragTestLib.C / 2L, 0L)),
                }), ground);
                // En el aire, sin nada al lado, no se puede.
                (bool Free, double H, long Level, string Slot, double X, double Yaw, double Z) far = V3DragTestLib.At(t, 5L * V3DragTestLib.C, 5L * V3DragTestLib.C, -1L);
                Comprobar.Expect(sup.Candidate(V3DragTestLib.Rec(9L, t, far, mask: PillarDepth.MaskAt(t, 20.0))), 0L);
                for (long k = 1; k <= 12; k++)
                {
                    (bool Free, double H, long Level, string Slot, double X, double Yaw, double Z) p = V3DragTestLib.At(t, V3DragTestLib.C, 0.0, -k);
                    var r = V3DragTestLib.Rec(10 + k, t, p, mask: PillarDepth.MaskAt(t, p.H - cliff));
                    Comprobar.Expect(sup.Candidate(r), Comprobar.GreaterThan(BuildSupport.Eps), reason: $"{k}");
                    sup.Add(r);
                }
                // El de abajo llegó al suelo: sostiene a todos.
                Comprobar.Expect(sup.Of(22L), 1L);
                Comprobar.Expect(sup.Of(11L), Comprobar.GreaterThan(0.7));
                // Quitar uno del medio no deja nada en el aire: arriba cuelga y
                // abajo está parado.
                Comprobar.Expect(sup.OrphansWithout(16L), Comprobar.IsEmpty);
            });
        }
        Comprobar.Test("una copia conserva el largo de sus postes en un acantilado", () =>
        {
            (bool Free, double H, long Level, string Slot, double X, double Yaw, double Z) deck = V3DragTestLib.At(Pieces.Suelo, V3DragTestLib.C / 2L, V3DragTestLib.C / 2L, 1L);
            (bool Free, double H, long Level, string Slot, double X, double Yaw, double Z) post = V3DragTestLib.At(Pieces.PilarPiedra, 0.0, 0.0, 0L);
            (double H, string Type, double X, double Yaw, double Z) plan(string t, (bool Free, double H, long Level, string Slot, double X, double Yaw, double Z) p)
            {
                return (H: p.H, Type: t, X: p.X, Yaw: p.Yaw, Z: p.Z);
            }
            foreach (double was in DartList<double>.Of(new double[] { 0.1, 1.2 }))
            {
                var bp = Blueprint.FromPieces("t", "t", DartList<((double H, string Type, double X, double Yaw, double Z), long)>.Of(new ((double H, string Type, double X, double Yaw, double Z), long)[]
                {
                    (plan(Pieces.PilarPiedra, post), PillarDepth.MaskFor(was)),
                    (plan(Pieces.Suelo, deck), 0L),
                }));
                var s = PlanSeat.Exact(bp, 0L, 0.0, 0.0, 0L, (double x, double z) => -20.0);
                Comprobar.Expect(PillarDepth.DepthOf(s.Masks.Get(0L).Value), Comprobar.CloseTo(was, 0.011));
                Comprobar.Expect(PlanSeat.Holds(s, (double x, double z) => -20.0), Comprobar.IsFalse);
                var near = PlanSeat.Exact(bp, 0L, 0.0, 0.0, 0L, (double x, double z) => -0.5);
                Comprobar.Expect(PillarDepth.DepthOf(near.Masks.Get(0L).Value), Comprobar.CloseTo(0.5, 0.011));
                Comprobar.Expect(PlanSeat.Holds(near, (double x, double z) => -0.5), Comprobar.IsTrue);
            }
        });
    }
}
