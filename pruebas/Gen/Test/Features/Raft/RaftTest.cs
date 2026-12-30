// Traducido de test/features/raft/raft_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Raft;
using Pieces = global::Worldloom.Features.Building.Domain.Pieces;

public static partial class RaftTestLib
{
    /// <summary>`balsa_y_viento.md` §9.</summary>
    public const double _r = 12500.0;
    public static long _id = 0;

    public static PieceRecord _at(string type, double x, double z, double h = 0.0)
    {
        return new PieceRecord(id: (++RaftTestLib._id), @base: 1L, type: type, x: x, z: z, h: h, yaw: 0.0, author: "", born: 0.0);
    }

    public static DartList<PieceRecord> _raft(long w, long d)
    {
        return D.Build(new DartList<PieceRecord>(), l1_ =>
        {
            for (long i = 0; i < w; i++)
            {
                for (long j = 0; j < d; j++)
                {
                    l1_.Add(RaftTestLib._at(Pieces.BalsaTroncos, (i + 0.5) * 0.7, (j + 0.5) * 0.7));
                }
            }
        });
    }

    public static RaftBody _body(System.Func<Vector3OfVector3, double> water = null, System.Func<Vector3OfVector3, double> floor = null)
    {
        return new RaftBody(pivot: Vector3OfVector3.Create(0.0, RaftTestLib._r, 0.0), bow: Vector3OfVector3.Create(0.0, 0.0, 1.0), water: water ?? (System.Func<Vector3OfVector3, double>)((Vector3OfVector3 _1) => RaftTestLib._r), floor: floor ?? (System.Func<Vector3OfVector3, double>)((Vector3OfVector3 _1) => RaftTestLib._r - 30L));
    }

    public static void MainOf()
    {
        var oar = RaftTestLib._at(Pieces.Espadilla, 1.05, 0.1);
        var full = D.Build(new DartList<PieceRecord>(), l2_ =>
        {
            l2_.AddAll(RaftTestLib._raft(3L, 4L));
            l2_.Add(oar);
            l2_.Add(RaftTestLib._at(Pieces.MastilVela, 1.05, 1.4));
        });
        var l = RaftRules.Layout(full);
        Comprobar.Test("la proa queda del lado contrario a la espadilla", () =>
        {
            Comprobar.Expect((l.BowX, l.BowZ), (0L, 1L));
            Comprobar.Expect(l.HalfLength, Comprobar.CloseTo(1.4, 1e-9));
            Comprobar.Expect(l.HalfWidth, Comprobar.CloseTo(1.05, 1e-9));
            Comprobar.Expect(l.Sails, 1L);
        });
        Comprobar.Test("flota a la altura del agua según la carga", () =>
        {
            var b = RaftTestLib._body();
            b.Advance(0.25, l, new RaftDrive());
            for (long i = 0; i < 40; i++)
            {
                b.Advance(0.25, l, new RaftDrive());
            }
            Comprobar.Expect(b.Radius, Comprobar.CloseTo(RaftTestLib._r + RaftBody.Freeboard(l.Load), 1e-3));
        });
        Comprobar.Test("sigue las olas de mar abierto y da igual a 30 que a 60 FPS", () =>
        {
            foreach (double storm in DartList<double>.Of(new double[] { 0.0, 1.0 }))
            {
                RaftBody run(long fps, System.Action<RaftBody, double> see)
                {
                    double t = 0.0;
                    var sea = SeaWaves.Calm();
                    sea.Storm = storm;
                    double water(Vector3OfVector3 d)
                    {
                        return RaftTestLib._r + sea.Surface(Vector3.Create(d.X * RaftTestLib._r, d.Y * RaftTestLib._r, d.Z * RaftTestLib._r), t, open: 1.0);
                    }
                    var b = RaftTestLib._body(water: water);
                    for (long i = 0; i < 20L * 60L; i++)
                    {
                        t += (double)1L / 60L;
                        // A 30 FPS el agua también avanza por pasos de 1/60 aquí.
                        if ((fps == 60) || D.IsOdd(i))
                        {
                            b.Advance((double)1 / fps, l, new RaftDrive(row: 1.0));
                        }
                        if (i > 180)
                        {
                            if (see is { } t3_) t3_(b, water(b.Radial));
                        }
                    }
                    return b;
                }
                double worst = 0.0;
                var a = run(60L, (RaftBody b, double w) =>
                {
                    worst = System.Math.Max(worst, System.Math.Abs((b.Radius - RaftBody.Freeboard(l.Load) - w)));
                });
                var c = run(30L, null);
                D.Print($"tormenta {D.S(storm)}: se aparta {D.ToStringAsFixed(worst, 3L)} u");
                Comprobar.Expect(worst, Comprobar.LessThan((storm > 0L) ? 0.35 : 0.2));
                Comprobar.Expect((a.Radial - c.Radial).Length * RaftTestLib._r, Comprobar.LessThan(0.1));
            }
        });
        Comprobar.Test("rema hasta 2,6 u/s y se frena sola", () =>
        {
            var b = RaftTestLib._body();
            for (long i = 0; i < 100; i++)
            {
                b.Advance(0.2, l, new RaftDrive(row: 1.0));
            }
            Comprobar.Expect(b.Speed, Comprobar.InInclusiveRange(2.2, 2.6));
            for (long i = 0; i < 150; i++)
            {
                b.Advance(0.2, l, new RaftDrive());
            }
            Comprobar.Expect(b.Speed, Comprobar.LessThan(0.1));
        });
        Comprobar.Test("dobla a la derecha, y sin espadilla no dobla", () =>
        {
            var b = RaftTestLib._body();
            for (long i = 0; i < 10; i++)
            {
                b.Advance(0.1, l, new RaftDrive(turn: 1.0));
            }
            Comprobar.Expect(b.Bow.X, Comprobar.LessThan(-0.1));
            // derecha de +z con arriba +y
            var loose = RaftRules.Layout(RaftTestLib._raft(3L, 4L));
            var c = RaftTestLib._body();
            c.Advance(0.25, loose, new RaftDrive(turn: 1.0, row: 1.0));
            Comprobar.Expect(c.Spin, 0L);
            Comprobar.Expect(c.Speed, 0L);
        });
        Comprobar.Test("la vela empuja de atrás y de costado, nunca contra el viento", () =>
        {
            Comprobar.Expect(RaftWind.Efficiency(-1.0), 0L);
            Comprobar.Expect(RaftWind.Efficiency(System.Math.Cos(System.Math.PI * 0.8)), 0L);
            Comprobar.Expect(RaftWind.Efficiency(0.0), 1L);
            Comprobar.Expect(RaftWind.Efficiency(1.0), 1L);
            Comprobar.Expect(RaftWind.Speed(0.3, 1.0), Comprobar.InInclusiveRange(2.6, 3.4));
            Comprobar.Expect(RaftWind.Speed(1.0, 1.0), 7L);
            double go(Vector3OfVector3 to)
            {
                var b = RaftTestLib._body();
                for (long i = 0; i < 100; i++)
                {
                    b.Advance(0.2, l, new RaftDrive(hoisted: true, wind: 0.3, windTo: to));
                }
                return b.Speed;
            }
            Comprobar.Expect(go(Vector3OfVector3.Create(0.0, 0.0, 1.0)), Comprobar.GreaterThan(2.3));
            Comprobar.Expect(go(Vector3OfVector3.Create(0.0, 0.0, -1.0)), Comprobar.CloseTo(0L, 1e-9));
        });
        Comprobar.Test("encalla en la orilla y sale remando hacia atrás", () =>
        {
            // El fondo sube hacia +z: a 10 u toca.
            var b = RaftTestLib._body(floor: (Vector3OfVector3 d) => RaftTestLib._r - 1L + System.Math.Max((double)0L, d.Z * RaftTestLib._r) * 0.1);
            for (long i = 0; i < 100; i++)
            {
                b.Advance(0.2, l, new RaftDrive(row: 1.0));
            }
            Comprobar.Expect(b.Radial.Z * RaftTestLib._r, Comprobar.LessThan(9L));
            Comprobar.Expect(System.Math.Abs(b.Speed), Comprobar.LessThan(0.4));
            double stuck = b.Radial.Z;
            for (long i = 0; i < 30; i++)
            {
                b.Advance(0.2, l, new RaftDrive(row: -1.0));
            }
            Comprobar.Expect((stuck - b.Radial.Z) * RaftTestLib._r, Comprobar.GreaterThan(3L));
        });
        Comprobar.Test("con poca agua y fondo parejo, una ola no la traba", () =>
        {
            // Hondura media 0,2 (menos que el calado): roza todo el tiempo.
            var b = RaftTestLib._body(floor: (Vector3OfVector3 _1) => RaftTestLib._r - 0.2, water: (Vector3OfVector3 d) => RaftTestLib._r + 0.08 * System.Math.Sin(d.Z * RaftTestLib._r * 2L));
            for (long i = 0; i < 50; i++)
            {
                b.Advance(0.2, l, new RaftDrive(row: 1.0));
            }
            Comprobar.Expect(b.Radial.Z * RaftTestLib._r, Comprobar.GreaterThan(12L));
        });
        Comprobar.Test("el marco va y vuelve", () =>
        {
            var b = RaftTestLib._body();
            b.Pitch = 0.1;
            b.Roll = -0.05;
            b.Advance((double)1L / 60L, l, new RaftDrive(row: 1.0));
            (Vector3OfVector3 Center, Vector3OfVector3 East, Vector3OfVector3 Up) f = b.Frame(l);
            var c = RaftTestLib._body();
            c.SetFrame(l, f.Center, f.Up, f.East);
            (Vector3OfVector3 Center, Vector3OfVector3 East, Vector3OfVector3 Up) g = c.Frame(l);
            Comprobar.Expect((f.Center - g.Center).Length, Comprobar.LessThan(1e-3));
            Comprobar.Expect((f.Up - g.Up).Length, Comprobar.LessThan(1e-3));
            Comprobar.Expect((f.East - g.East).Length, Comprobar.LessThan(1e-3));
        });
        Comprobar.Group("armarla", () =>
        {
            var logs = RaftTestLib._raft(3L, 1L);
            PieceDef def(string t)
            {
                return Pieces.Of(t);
            }
            Comprobar.Test("los troncos van pegados y lo demás encima", () =>
            {
                Comprobar.Expect(RaftRules.PlaceProblem(logs, def(Pieces.BalsaTroncos), 2.45, 0.35), Comprobar.IsNull);
                Comprobar.Expect(RaftRules.PlaceProblem(logs, def(Pieces.BalsaTroncos), 3.85, 0.35), RaftRules.Apart);
                Comprobar.Expect(RaftRules.PlaceProblem(logs, def(Pieces.Cofre), 1.0, 0.3), Comprobar.IsNull);
                Comprobar.Expect(RaftRules.PlaceProblem(logs, def(Pieces.Cofre), 1.0, 2.0), RaftRules.OffDeck);
            });
            Comprobar.Test("no pasa del tope de peso", () =>
            {
                var heavy = D.Build(new DartList<PieceRecord>(), l4_ =>
                {
                    l4_.AddAll(RaftTestLib._raft(1L, 1L));
                    for (long i = 0; i < 6; i++)
                    {
                        l4_.Add(RaftTestLib._at(Pieces.Pared, 0.3, 0.3));
                    }
                });
                Comprobar.Expect(RaftRules.PlaceProblem(heavy, def(Pieces.Pared), 0.3, 0.3), RaftRules.TooHeavy);
                Comprobar.Expect(RaftRules.Layout(heavy).Load, 1L);
            });
            Comprobar.Test("no se parte ni deja cosas en el aire", () =>
            {
                Comprobar.Expect(RaftRules.RemoveProblem(logs, logs[1]), RaftRules.Splits);
                Comprobar.Expect(RaftRules.RemoveProblem(logs, logs[2]), Comprobar.IsNull);
                var chest = RaftTestLib._at(Pieces.Cofre, 1.7, 0.3);
                Comprobar.Expect(RaftRules.RemoveProblem(D.Build(new DartList<PieceRecord>(), l5_ =>
                {
                    l5_.AddAll(logs);
                    l5_.Add(chest);
                }), logs[2]), RaftRules.Holds);
            });
        });
    }
}
