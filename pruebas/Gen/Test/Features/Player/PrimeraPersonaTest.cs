// Traducido de test/features/player/primera_persona_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Player;

public static partial class PrimeraPersonaTestLib
{

    /// <summary>`primera_persona.md` §8.</summary>
    public static void MainOf()
    {
        Comprobar.Group("TravelerBody", () =>
        {
            Comprobar.Test("los ojos quedan a ~0,44 u del suelo y en proporción", () =>
            {
                double eyesFromFeet = TravelerBody.EyeAboveCenter() + TravelerBody.FeetBelowCenter;
                Comprobar.Expect(eyesFromFeet, Comprobar.CloseTo(0.441, 0.01));
                // Un roble de 5–8 u es 11–18 veces los ojos (la vida real, ~12).
                Comprobar.Expect(5L / eyesFromFeet, Comprobar.InInclusiveRange(10L, 13L));
                Comprobar.Expect(8L / eyesFromFeet, Comprobar.InInclusiveRange(16L, 20L));
            });
            Comprobar.Test("la raíz sube para que los pies no se hundan; montado no", () =>
            {
                // Pies del modelo grande = centro + subida − 0,12·escala.
                double feet = TravelerBody.RootLift(0.0) - TravelerBody.FeetBelowCenter * TravelerBody.Scale;
                Comprobar.Expect(feet, Comprobar.CloseTo(-TravelerBody.FeetBelowCenter, 1e-12));
                Comprobar.Expect(TravelerBody.RootLift(1.0), 0L);
                Comprobar.Expect(TravelerBody.RootLift(0.5), Comprobar.CloseTo(TravelerBody.RootLift(0.0) / 2L, 1e-12));
                // Montado, los ojos bajan lo que no subió la raíz.
                Comprobar.Expect(TravelerBody.EyeAboveCenter() - TravelerBody.EyeAboveCenter(seated: 1.0), Comprobar.CloseTo(TravelerBody.RootLift(0.0), 1e-12));
            });
            Comprobar.Test("el pecho y el alcance crecen con el viajero", () =>
            {
                Comprobar.Expect(TravelerBody.ChestAboveCenter, Comprobar.GreaterThan(0.1));
                Comprobar.Expect(TravelerBody.Reach, Comprobar.GreaterThan(0.35));
                // El tajo pega a la cintura.
                Comprobar.Expect(TravelerBody.FeetBelowCenter + TravelerBody.StrikeUp, Comprobar.CloseTo(TravelerBody.ChopHeight, 1e-9));
            });
        });
        Comprobar.Group("ChopSwing", () =>
        {
            var p = new ChopPose();
            double sweep(double t, bool hit)
            {
                ChopSwing.Pose(t, hit, p);
                return p.Sweep;
            }
            Comprobar.Test("carga atrás a la derecha y barre hacia la izquierda", () =>
            {
                Comprobar.Expect(sweep(0.25, true), Comprobar.CloseTo(ChopSwing.Back, 1e-9));
                Comprobar.Expect(sweep(0.1, true), Comprobar.GreaterThan(ChopSwing.Guard));
                // Impacto al frente, a los 0,33 s.
                Comprobar.Expect(sweep(ChopSwing.ImpactAt - 1e-9, false), Comprobar.CloseTo(0L, 1e-3));
                // Fallando sigue de largo a la izquierda.
                Comprobar.Expect(sweep(0.35, false), Comprobar.LessThan(-0.5));
            });
            Comprobar.Test("pegando rebota hacia atrás y vuelve a la guardia", () =>
            {
                double after = sweep(0.45, true);
                Comprobar.Expect(after, Comprobar.GreaterThan(0L));
                Comprobar.Expect(sweep(0.45, false), Comprobar.LessThan(after));
                Comprobar.Expect(sweep(ChopSwing.Duration, true), ChopSwing.Guard);
                Comprobar.Expect(sweep(ChopSwing.Duration - 1e-6, true), Comprobar.CloseTo(ChopSwing.Guard, 1e-3));
            });
            Comprobar.Test("sin saltos fuera del impacto (continuo cuadro a cuadro)", () =>
            {
                foreach (bool hit in DartList<bool>.Of(new bool[] { true, false }))
                {
                    double last = sweep(0.0, hit);
                    for (double t = (double)1L / 240L; t <= ChopSwing.Duration; t += (double)1L / 240L)
                    {
                        double s = sweep(t, hit);
                        // El barrido más rápido del tajo (~70 rad/s): < 0,35 rad por
                        // 1/240 s.
                        Comprobar.Expect(System.Math.Abs((s - last)), Comprobar.LessThan(0.35), reason: $"t={D.S(t)} hit={D.S(hit)}");
                        last = s;
                    }
                }
            });
            Comprobar.Test("el brazo sube a horizontal y baja; el torso acompaña", () =>
            {
                ChopSwing.Pose(0.3, true, p);
                Comprobar.Expect(p.Raise, Comprobar.CloseTo(1L, 1e-9));
                Comprobar.Expect(double.IsFinite(p.Twist), Comprobar.IsTrue);
                ChopSwing.Pose(0.2, true, p);
                Comprobar.Expect(p.Twist, Comprobar.GreaterThan(0L));
                // cargando: torso a la derecha
                ChopSwing.Pose(0.0, true, p);
                Comprobar.Expect(p.Raise, 0L);
                Comprobar.Expect(p.Twist, 0L);
            });
        });
        Comprobar.Group("HandSway", () =>
        {
            Comprobar.Test("respiración y paso acotados; la inercia vuelve a 0", () =>
            {
                var h = new HandSway();
                double maxX = 0.0;
                double maxY = 0.0;
                double gait = 0.0;
                for (long i = 0; i < 600; i++)
                {
                    gait += ((double)1L / 60L) * 2L * System.Math.PI * 2.7;
                    h.Step((double)1L / 60L, gait: gait, walk: 1.0, run: 1.0);
                    maxX = System.Math.Max(maxX, System.Math.Abs(h.X));
                    maxY = System.Math.Max(maxY, System.Math.Abs(h.Y));
                }
                Comprobar.Expect(maxX, Comprobar.LessThanOrEqualTo(0.009 * 1.8 + 1e-9));
                Comprobar.Expect(maxX, Comprobar.GreaterThan(0.012), reason: "se nota el paso");
                Comprobar.Expect(maxY, Comprobar.LessThan(0.02));
                for (long i = 0; i < 30; i++)
                {
                    h.Step((double)1L / 60L, yawRate: 6.0);
                }
                Comprobar.Expect(h.LagYaw, Comprobar.CloseTo(-HandSway.MaxLag, 0.02));
                for (long i = 0; i < 120; i++)
                {
                    h.Step((double)1L / 60L);
                }
                Comprobar.Expect(System.Math.Abs(h.LagYaw), Comprobar.LessThan(1e-3));
            });
            Comprobar.Test("cambiar de casilla baja, cambia una vez abajo y sube sin saltos", () =>
            {
                var h = new HandSway();
                h.StartSwap();
                long swaps = 0;
                double last = 0.0;
                double maxLower = 0.0;
                for (long i = 0; i < 40; i++)
                {
                    if (h.Step((double)1L / 60L))
                    {
                        swaps++;
                        Comprobar.Expect(h.Lower, Comprobar.GreaterThan(0.9));
                    }
                    Comprobar.Expect(System.Math.Abs((h.Lower - last)), Comprobar.LessThan(0.2));
                    maxLower = System.Math.Max(maxLower, h.Lower);
                    last = h.Lower;
                }
                Comprobar.Expect(swaps, 1L);
                Comprobar.Expect(maxLower, Comprobar.GreaterThan(0.95));
                Comprobar.Expect(h.Lower, 0L);
                Comprobar.Expect(h.Swapping, Comprobar.IsFalse);
            });
            Comprobar.Test("saltando, cayendo o deslizando la mano queda quieta (§12.1)", () =>
            {
                // A toda carrera, primero pisando (se mueve) y luego en el aire o
                // deslizando: pasado el resorte, la mano no se mueve más de 4 mm.
                foreach (var it1_ in DartList<(bool, bool)>.Of(new (bool, bool)[] { (false, false), (true, true) }))
                {
                    bool grounded = it1_.Item1;
                    bool sliding = it1_.Item2;
                    var h = new HandSway();
                    double gait = 0.0;
                    for (long i = 0; i < 60; i++)
                    {
                        gait += ((double)1L / 60L) * 2L * System.Math.PI * 2L;
                        h.Step((double)1L / 60L, gait: gait, walk: 1.0, run: 1.0);
                    }
                    // 0,25 s: tres veces el resorte de [HandSway.stillTime].
                    for (long i = 0; i < 15; i++)
                    {
                        gait += ((double)1L / 60L) * 2L * System.Math.PI * 2L;
                        h.Step((double)1L / 60L, gait: gait, walk: 1.0, run: 1.0, grounded: grounded, sliding: sliding, climb: 6.0);
                    }
                    double lo = DartDouble.Infinity;
                    double hi = -DartDouble.Infinity;
                    double maxX = 0.0;
                    double maxRoll = 0.0;
                    for (long i = 0; i < 60; i++)
                    {
                        gait += ((double)1L / 60L) * 2L * System.Math.PI * 2L;
                        h.Step((double)1L / 60L, gait: gait, walk: 1.0, run: 1.0, grounded: grounded, sliding: sliding, climb: grounded ? 0.0 : 6L - i * 0.2);
                        lo = System.Math.Min(lo, h.Y);
                        hi = System.Math.Max(hi, h.Y);
                        maxX = System.Math.Max(maxX, System.Math.Abs(h.X));
                        maxRoll = System.Math.Max(maxRoll, System.Math.Abs(h.Roll));
                    }
                    string what = sliding ? "deslizando" : "en el aire";
                    Comprobar.Expect(hi - lo, Comprobar.LessThan(0.008), reason: $"{what}: alto");
                    Comprobar.Expect(maxX, Comprobar.LessThan(0.004), reason: $"{what}: de lado");
                    Comprobar.Expect(maxRoll, Comprobar.LessThan(0.01), reason: $"{what}: alabeo");
                }
            });
            Comprobar.Test("al aterrizar la mano baja apenas y vuelve", () =>
            {
                var h = new HandSway();
                for (long i = 0; i < 60; i++)
                {
                    h.Step((double)1L / 60L, grounded: false);
                }
                double inAir = h.Y;
                Comprobar.Expect(System.Math.Abs(inAir), Comprobar.LessThan(0.004), reason: "en el aire no sube");
                h.Step((double)1L / 60L);
                Comprobar.Expect(h.Y, Comprobar.LessThan(inAir));
                Comprobar.Expect(inAir - h.Y, Comprobar.LessThanOrEqualTo(HandSway.LandDip + 0.001));
                for (long i = 0; i < 120; i++)
                {
                    h.Step((double)1L / 60L);
                }
                Comprobar.Expect(System.Math.Abs(h.Y), Comprobar.LessThan(0.005));
            });
        });
        Comprobar.Group("NotchVoxels", () =>
        {
            Comprobar.Test("sin golpes no falta ninguno; más golpes, más faltan", () =>
            {
                Comprobar.Expect(NotchVoxels.MissingCount(0.0, 1.0, 7L), 0L);
                long last = 0;
                for (long k = 1; k <= 10; k++)
                {
                    long n = NotchVoxels.MissingCount((double)k / 10, 1.0, 7L);
                    Comprobar.Expect(n, Comprobar.GreaterThanOrEqualTo(last));
                    last = n;
                }
                Comprobar.Expect(last, Comprobar.GreaterThan(D.DivInt(NotchVoxels.Count, 2)));
            });
            Comprobar.Test("faltan del lado golpeado y al final queda la bisagra", () =>
            {
                const double side = 2.0;
                for (long i = 0; i < NotchVoxels.Count; i++)
                {
                    if (!NotchVoxels.Missing(i, 0.3, side, 3L))
                    {
                        continue;
                    }
                    double d = D.Mod(System.Math.Abs((NotchVoxels.AngleOf(i) - side)), (2L * System.Math.PI));
                    if (d > System.Math.PI)
                    {
                        d = 2L * System.Math.PI - d;
                    }
                    Comprobar.Expect(d, Comprobar.LessThan(System.Math.PI * 0.35));
                    // De afuera hacia adentro: con poca hondura, solo corteza.
                    Comprobar.Expect(NotchVoxels.LayerOf(i), 0L);
                }
                // Bisagra: del lado opuesto, adentro, queda madera.
                long hinge = 0;
                for (long i = 0; i < NotchVoxels.Count; i++)
                {
                    if (!NotchVoxels.Missing(i, 1.0, side, 3L))
                    {
                        hinge++;
                    }
                }
                Comprobar.Expect(hinge, Comprobar.GreaterThan(0L));
            });
            Comprobar.Test("el mismo árbol da lo mismo; otro árbol cambia un poco", () =>
            {
                var a = D.Build(new DartList<bool>(), l2_ =>
                {
                    for (long i = 0; i < NotchVoxels.Count; i++)
                    {
                        l2_.Add(NotchVoxels.Missing(i, 0.5, 0.4, 11L));
                    }
                });
                var b = D.Build(new DartList<bool>(), l3_ =>
                {
                    for (long i = 0; i < NotchVoxels.Count; i++)
                    {
                        l3_.Add(NotchVoxels.Missing(i, 0.5, 0.4, 11L));
                    }
                });
                Comprobar.Expect(a, b);
                Comprobar.Expect(NotchVoxels.Index(3L, 2L, 1L), Comprobar.LessThan(NotchVoxels.Count));
                Comprobar.Expect(NotchVoxels.AroundOf(NotchVoxels.Index(3L, 2L, 1L)), 3L);
                Comprobar.Expect(NotchVoxels.RowOf(NotchVoxels.Index(3L, 2L, 1L)), 2L);
                Comprobar.Expect(NotchVoxels.LayerOf(NotchVoxels.Index(3L, 2L, 1L)), 1L);
            });
        });
    }
}
