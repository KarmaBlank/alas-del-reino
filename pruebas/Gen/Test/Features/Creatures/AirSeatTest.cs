// Traducido de test/features/creatures/air_seat_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Creatures;

public static partial class AirSeatTestLib
{

    /// <summary>
    /// `criaturas.md` §20.9.6: picando, la silla dibujada va bajo el jinete
    /// dibujado, a 60 y a 25 FPS. Se arma el cuadro como en el juego: el
    /// jinete a 120 Hz interpolado, el controlador una vez por cuadro (resorte
    /// en la silla, `_carry`), el cuerpo a 60 Hz interpolado y luego
    /// `seatFramesAt` (`_seatRider`). Sin él, la silla quedaba a 0,42 u a 60
    /// FPS y a 0,92 a 25 (Caballo alado, el jinete se corre hasta 0,89).
    /// </summary>
    public static void MainOf()
    {
        // Plano 1 s, luego pica a −40° y acelera a 4 u/s² hasta 17,5 u/s.
        Vector3 vel(double t)
        {
            if (t < 1L)
            {
                return Vector3.Create(6.0, 0.0, 0.0);
            }
            double k = System.Math.Min(1.0, (t - 1L) / 0.5);
            double pitch = (-0.7) * k;
            double speed = System.Math.Min(17.5, 6L + 4L * (t - 1L));
            return Vector3.Create(System.Math.Cos(pitch), System.Math.Sin(pitch), 0.0) * speed;
        }
        (double Lag, double Seat) dive(SpeciesDef s, double fps, bool fix)
        {
            var g = CreatureGenome.Create(s, 3L);
            const double gap = 0.05;
            var b = new CreatureBody(g, position: new Vector3(default(Vector3.CtorZero)));
            b.Ridden = true;
            b.AccelScale = 6.0;
            for (long i = 0; i < 30; i++)
            {
                b.Step((double)1L / 60L);
            }
            b.LiftOff(Vector3.Create(0.0, 60.0, 0.0));
            double[] shown = new double[b.Frames.Length];
            var seat = new Vector3(default(Vector3.CtorZero));
            var up = new Vector3(default(Vector3.CtorZero));
            var fwd = new Vector3(default(Vector3.CtorZero));
            b.SaddleFrom(b.Frames, seat, up, fwd, gap: gap);
            var r = seat.Clone();
            var prev = r.Clone();
            var rider = new FixedStep();
            var body = new StepClockOfCreatureLod(7L);
            double t = 0.0;
            double sim = 0.0;
            double lag = 0.0;
            double worst = 0.0;
            for (long f = 0; f < D.Round((5L * fps)); f++)
            {
                double dt = 1L / fps;
                t += dt;
                for (long i = rider.Advance(dt); i > 0; i--)
                {
                    prev = r.Clone();
                    sim += rider.Step;
                    r = r + (vel(sim) * rider.Step);
                }
                var draw = prev + ((r - prev) * rider.Alpha);
                var err = b.RideError(r - Vector3.Create(0.0, b.SaddleRise(gap), 0.0), Vector3.Create(1.0, 0.0, 0.0));
                b.DesiredVelocity.SetFrom(vel(sim) + (err * 6.0));
                for (long i = body.Advance(dt, 60.0); i > 0; i--)
                {
                    b.Step((double)1L / 60L);
                }
                b.InterpolatedFrames(body.Alpha, shown);
                double moved = fix ? b.SeatFramesAt(shown, draw, gap: gap, most: 1.5 * g.Size) : 0.0;
                b.SaddleFrom(shown, seat, up, fwd, gap: gap);
                if (t > 1L)
                {
                    lag = System.Math.Max(lag, moved);
                    worst = System.Math.Max(worst, seat.DistanceTo(draw));
                }
            }
            return (Lag: lag, Seat: worst);
        }
        var all = D.Build(new DartList<SpeciesDef>(), l1_ =>
        {
            l1_.AddAll(CreatureFamilyLib.ClassicSpecies);
            l1_.AddAll(PlanetCodex.Generate(1234L).Species);
        });
        var mounts = D.Build(new DartList<SpeciesDef>(), l2_ =>
        {
            foreach (var n in DartList<string>.Unmodifiable(new string[] { "Caballo alado", "Grifo" }))
            {
                l2_.Add(all.FirstWhere((SpeciesDef s) => s.Name == n));
            }
            l2_.Add(all.FirstWhere((SpeciesDef s) => (s.LegCount == 4) && (s.GlidePart == GlidePart.Membrane)));
        });
        Comprobar.Test("sin el arreglo, a 25 FPS la silla se iba (lo que se arregla)", () =>
        {
            (double Lag, double Seat) caballo = dive(((SpeciesDef)(object)mounts.First), 25.0, false);
            Comprobar.Expect(caballo.Seat, Comprobar.GreaterThan(0.6 * 0.6 * 1.48));
        });
        foreach (var s in mounts)
        {
            foreach (double fps in DartList<double>.Unmodifiable(new double[] { 60.0, 25.0 }))
            {
                Comprobar.Test($"{s.Name} a {D.S(fps)} FPS: picando, la silla bajo el jinete", () =>
                {
                    double size = CreatureGenome.Create(s, 3L).Size;
                    (double Lag, double Seat) r = dive(s, fps, true);
                    D.Print(($"{s.Name} {D.S(fps)} FPS: corre el dibujo {D.ToStringAsFixed(r.Lag, 2L)} u, " + $"silla a {D.ToStringAsFixed(r.Seat, 3L)} u"));
                    Comprobar.Expect(r.Seat, Comprobar.LessThan(0.02));
                    // El tope no muerde: el dibujo nunca va más de 1,5 × tamaño.
                    Comprobar.Expect(r.Lag, Comprobar.LessThan(1.5 * size));
                });
            }
        }
        Comprobar.Test("ya en el suelo, el corrimiento se apaga en ~0,25 s", () =>
        {
            var b = new CreatureBody(CreatureGenome.Create(((SpeciesDef)(object)mounts.First), 3L), position: new Vector3(default(Vector3.CtorZero)));
            double[] f = DartTyped.Float64ListFromList(b.Frames);
            var seat = new Vector3(default(Vector3.CtorZero));
            var up = new Vector3(default(Vector3.CtorZero));
            var fwd = new Vector3(default(Vector3.CtorZero));
            b.SaddleFrom(f, seat, up, fwd);
            b.SeatFramesAt(f, seat + Vector3.Create(0.5, 0.0, 0.0));
            double last = 0.5;
            for (long i = 0; i < 20; i++)
            {
                double[] g = DartTyped.Float64ListFromList(b.Frames);
                b.FadeSeatFrames(g, (double)1L / 60L);
                var s2 = new Vector3(default(Vector3.CtorZero));
                b.SaddleFrom(g, s2, up, fwd);
                double now = s2.DistanceTo(seat);
                Comprobar.Expect(now, Comprobar.LessThan(last + 1e-9));
                last = now;
            }
            Comprobar.Expect(last, Comprobar.LessThan(0.5 * 0.05));
        });
    }
}
