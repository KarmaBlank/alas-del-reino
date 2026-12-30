// Traducido de test/features/creatures/air_land_pitch_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Creatures;

public static partial class AirLandPitchTestLib
{

    /// <summary>
    /// `criaturas.md` §20.9.6: por el aire el lomo va a nivel también cayendo
    /// rápido, y al posarse no cabecea. `_levelInAir` frenaba la bajada de
    /// todo el cuerpo: a −9,5 u/s (picada o alas cerradas) el lomo quedaba
    /// ~1 u sobre la cabeza, de nariz a −69°, y al tocar se enderezaba de golpe
    /// (en el juego, Grozis cabeceó ±35° a 470°/s).
    /// </summary>
    public static void MainOf()
    {
        double pitchOf(CreatureBody b)
        {
            var seat = new Vector3(default(Vector3.CtorZero));
            var up = new Vector3(default(Vector3.CtorZero));
            var fwd = new Vector3(default(Vector3.CtorZero));
            b.SaddleFrom(b.Frames, seat, up, fwd, gap: 0.05);
            return (System.Math.Atan2(fwd.Y, System.Math.Sqrt(fwd.X * fwd.X + fwd.Z * fwd.Z)) * 180L) / System.Math.PI;
        }
        var mounts = D.Build(new DartSet<SpeciesDef>(), l1_ =>
        {
            foreach (long seed in DartList<long>.Unmodifiable(new long[] { 7L, 42L, 1234L }))
            {
                l1_.AddAll(PlanetCodex.Generate(seed).Species.Where((SpeciesDef s) => (s.LegCount == 4) && ((s.GlidePart == GlidePart.Membrane) || (s.GlidePart == GlidePart.RibSail))));
            }
            l1_.AddAll(CreatureFamilyLib.ClassicSpecies.Where((SpeciesDef s) => s.FliesMounted).Take(2L));
        });
        foreach (var s in mounts)
        {
            Comprobar.Test($"{s.Name}: cae a 9,5 u/s y se posa sin cabecear", () =>
            {
                var g = CreatureGenome.Create(s, 3L);
                var b = new CreatureBody(g, position: new Vector3(default(Vector3.CtorZero)));
                b.Ridden = true;
                b.AccelScale = 6.0;
                for (long i = 0; i < 90; i++)
                {
                    b.Step((double)1L / 60L);
                }
                double rest = pitchOf(b);
                double seatH = MountTuning.SaddleHeight(g);
                double rise = b.SaddleRise(0.05);
                var r = b.SaddleSpine + Vector3.Create(0.0, rise + 6L, 0.0);
                var v = Vector3.Create(9.0, -9.5, 0.0);
                b.LiftOff(Vector3.Create(0.0, 6.0, 0.0));
                long landed = -1;
                double air = 0.0;
                double rate = 0.0;
                double last = pitchOf(b);
                for (long i = 0; i < 300; i++)
                {
                    if (landed < 0 && r.Y <= seatH)
                    {
                        landed = i;
                        r.Y = seatH;
                        v.Y = 0.0;
                        b.Airborne = false;
                    }
                    if (landed >= 0)
                    {
                        v.X = System.Math.Max(0.0, v.X - ((double)6L / 60L));
                    }
                    r = r + (v / 60.0);
                    var err = b.RideError(r - Vector3.Create(0.0, (landed < 0) ? rise : seatH, 0.0), Vector3.Create(1.0, 0.0, 0.0));
                    var dv = v.Clone();
                    if (landed >= 0)
                    {
                        err.Y = 0.0;
                        dv.Y = 0.0;
                    }
                    b.DesiredVelocity.SetFrom(dv + (err * 6.0));
                    b.Step((double)1L / 60L);
                    double p = pitchOf(b);
                    // Nariz abajo cayendo (las de cuello alto van de nariz arriba).
                    if (landed < 0 && i > 30)
                    {
                        air = System.Math.Max(air, -p);
                    }
                    // Pasado el golpe (3 cuadros: la cabeza toca su tope en el aire
                    // y se posa), sin vaivén.
                    if (landed >= 0 && i > landed + 3)
                    {
                        rate = System.Math.Max(rate, System.Math.Abs((p - last)) * 60L);
                    }
                    last = p;
                }
                D.Print(($"{s.Name}: cayendo nariz abajo {D.ToStringAsFixed(air, 1L)}°, al posarse " + $"{D.ToStringAsFixed(rate, 0L)}°/s (de pie {D.ToStringAsFixed(rest, 1L)}°)"));
                Comprobar.Expect(landed, Comprobar.GreaterThan(0L));
                Comprobar.Expect(air, Comprobar.LessThan(15L));
                Comprobar.Expect(rate, Comprobar.LessThan(200L));
            });
        }
    }
}
