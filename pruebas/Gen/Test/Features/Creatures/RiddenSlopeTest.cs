// Traducido de test/features/creatures/ridden_slope_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Creatures;

public static partial class RiddenSlopeTestLib
{

    /// <summary>
    /// `criaturas.md` §20.9.6: montada en una ladera, la columna va atada al
    /// rumbo. Suelta, solo seguía a la cabeza: la silla se corría ladera
    /// abajo, el resorte del jinete empujaba la cabeza hacia atrás y la cadena
    /// se plegaba como un remolque en reversa. Grozis daba vueltas en el lugar
    /// (rumbo hasta 180°, cabeceo hasta 1682°/s en 40°).
    /// </summary>
    public static void MainOf()
    {
        const double radius = 12500.0;
        var mounts = D.Build(new DartSet<SpeciesDef>(), l1_ =>
        {
            foreach (long seed in DartList<long>.Unmodifiable(new long[] { 7L, 42L, 1234L }))
            {
                l1_.AddAll(PlanetCodex.Generate(seed).Species.Where((SpeciesDef s) => (s.LegCount == 4) && ((s.GlidePart == GlidePart.Membrane) || (s.GlidePart == GlidePart.RibSail))));
            }
            l1_.AddAll(CreatureFamilyLib.ClassicSpecies.Where((SpeciesDef s) => s.FliesMounted && s.LegCount == 4).Take(1L));
            // Sin patas también se monta: la Serpiente emplumada daba media vuelta (2026-12-30).
            l1_.AddAll(CreatureFamilyLib.ClassicSpecies.Where((SpeciesDef s) => s.FliesMounted && s.LegCount == 0).Take(1L));
        });
        foreach (long fps in DartList<long>.Unmodifiable(new long[] { 60L, 25L }))
        {
            foreach (double deg in DartList<double>.Unmodifiable(new double[] { 0.0, 20.0, 40.0 }))
            {
                foreach (double walk in DartList<double>.Unmodifiable(new double[] { 0.0, 1.5 }))
                {
                    Comprobar.Test(($"{fps} FPS, ladera de {D.S(deg)}°, {((walk == 0) ? "quieta" : "andando")}: " + "no gira en el lugar"), () =>
                    {
                        double a = (deg * System.Math.PI) / 180L;
                        // Plano que sube hacia +x; el jinete mira a lo largo (+z).
                        var n = Vector3.Create(-System.Math.Sin(a), System.Math.Cos(a), 0.0);
                        var @base = Vector3.Create(0.0, radius, 0.0);
                        var up = Vector3.Create(0.0, 1.0, 0.0);
                        var fwd = Vector3.Create(0.0, 0.0, 1.0);
                        Vector3 onGround(Vector3 p)
                        {
                            return Vector3.Create(p.X, @base.Y + System.Math.Tan(a) * (p.X - @base.X), p.Z);
                        }
                        var @out = new DartStringBuffer();
                        foreach (var s in mounts)
                        {
                            var g = CreatureGenome.Create(s, 3L);
                            var b = new CreatureBody(g, position: @base.Clone(), ground: new LocalGround(point: @base.Clone(), normal: n));
                            b.Ridden = true;
                            b.AccelScale = 6.0;
                            var target = onGround(b.SaddleSpine);
                            double yawMax = 0.0;
                            double rate = 0.0;
                            double miss = 0.0;
                            double? last = default;
                            double dt = (double)1 / fps;
                            double acc = 0.0;
                            for (long i = 0; i < fps * 4; i++)
                            {
                                var v = fwd * walk;
                                target = onGround(target + (v * dt));
                                // Como `CreatureController._carry`: el error en planta.
                                var err = b.RideError(target, fwd);
                                err.Y = 0.0;
                                b.DesiredVelocity.SetFrom(v + (err * 6.0));
                                b.FaceTarget = b.Center + (fwd * 10.0);
                                b.LookTarget = b.HeadPosition + (fwd * 5.0);
                                b.Gesture = BodyGesture.Stand;
                                acc += dt;
                                while (acc >= ((double)1L / 60L) - 1e-9)
                                {
                                    b.Step((double)1L / 60L);
                                    acc -= (double)1L / 60L;
                                }
                                var p = new Vector3(default(Vector3.CtorZero));
                                var u = new Vector3(default(Vector3.CtorZero));
                                var f = new Vector3(default(Vector3.CtorZero));
                                b.SaddleFrom(b.Frames, p, u, f, gap: 0.05);
                                double yaw = (System.Math.Atan2(f.X, f.Z) * 180L) / System.Math.PI;
                                double pitch = (System.Math.Asin(D.Clamp((double)f.Dot(up), -1.0, 1.0)) * 180L) / System.Math.PI;
                                if (i > fps)
                                {
                                    yawMax = System.Math.Max(yawMax, System.Math.Abs(yaw));
                                    if (last is not null)
                                    {
                                        rate = System.Math.Max(rate, System.Math.Abs((pitch - last.Value)) / dt);
                                    }
                                    var d = b.SaddleSpine - target;
                                    d.Y = 0.0;
                                    miss = System.Math.Max(miss, d.Length);
                                }
                                last = pitch;
                            }
                            @out.Writeln(($"  {s.Name}: rumbo {D.ToStringAsFixed(yawMax, 0L)}°, cabeceo " + $"{D.ToStringAsFixed(rate, 0L)}°/s, silla a {D.ToStringAsFixed(miss, 2L)} u"));
                            Comprobar.Expect(yawMax, Comprobar.LessThan(40L), reason: s.Name);
                            // La serpiente ondula: su lomo cabecea más que uno con patas.
                            Comprobar.Expect(rate, Comprobar.LessThan(s.LegCount == 0 ? 160L : 60L), reason: s.Name);
                            Comprobar.Expect(miss, Comprobar.LessThan(0.15), reason: s.Name);
                        }
                        D.Print($"{fps} FPS, ladera {D.S(deg)}°, anda {D.S(walk)}\n{D.S(@out)}");
                    });
                }
            }
        }
    }
}
