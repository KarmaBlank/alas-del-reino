// Traducido de test/features/fishing/rod_aim_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Fishing;

public static partial class RodAimTestLib
{

    /// <summary>
    /// La caña en la mano de la vista y el pez sacado (`pesca_y_cocina.md`
    /// §4.2.3 y §4.2.5).
    /// </summary>
    public static void MainOf()
    {
        FishingMinigame fighting()
        {
            var rnd = new DartRandom(3L);
            var g = new FishingMinigame((() => rnd.NextDouble()));
            g.Press();
            g.Tick(0.5 * FishingTuning.ChargeSec);
            g.Release();
            g.Tick(FishingTuning.FlySec + 0.02);
            g.Tick(g.BiteAt + 0.02);
            g.Hook(new FishCatch(new FishDef("p", "P", FishWater.Sea, FishRarity.Common, minCm: 1L, maxCm: 2L, color: 0L), 1L));
            return g;
        }
        Comprobar.Test("al cargar el lance la caña sube con la fuerza", () =>
        {
            var g = new FishingMinigame(D.Let<DartRandom, System.Func<double>>(new DartRandom(1L), o_ => (() => o_.NextDouble())));
            g.Press();
            var (e0, _) = RodAim.Target(g, 0.0);
            g.Tick(FishingTuning.ChargeSec);
            var (e1, s1) = RodAim.Target(g, 0.0);
            Comprobar.Expect(e1, Comprobar.CloseTo(e0 + RodAim.ChargeLift, 1e-9));
            Comprobar.Expect(s1, RodAim.CenterBias);
        });
        Comprobar.Test("al soltar da el latigazo hacia abajo y vuelve", () =>
        {
            var g = new FishingMinigame(D.Let<DartRandom, System.Func<double>>(new DartRandom(1L), o_ => (() => o_.NextDouble())));
            g.Press();
            g.Tick(FishingTuning.ChargeSec);
            g.Release();
            Comprobar.Expect(g.Phase, FishPhase.Flying);
            g.Tick(RodAim.WhipSec / 2L);
            Comprobar.Expect(RodAim.Target(g, 0.0).Item1, Comprobar.CloseTo(RodAim.RestElevation - RodAim.WhipDip, 0.02));
            g.Tick((RodAim.WhipSec / 2L) + 0.02);
            if (g.Phase == FishPhase.Flying)
            {
                Comprobar.Expect(RodAim.Target(g, 0.0).Item1, Comprobar.CloseTo(RodAim.RestElevation, 1e-9));
            }
        });
        Comprobar.Test("jalar a la derecha dobla la caña a la derecha, y al revés", () =>
        {
            var g = fighting();
            g.SteerKeys(1.0);
            Comprobar.Expect(RodAim.Target(g, 0.0).Item2, Comprobar.CloseTo(RodAim.CenterBias + RodAim.SideBend, 1e-9));
            g.SteerKeys(-1.0);
            Comprobar.Expect(RodAim.Target(g, 0.0).Item2, Comprobar.CloseTo(RodAim.CenterBias - RodAim.SideBend, 1e-9));
        });
        Comprobar.Test("la tensión baja la punta y recoger la sube", () =>
        {
            var g = fighting();
            g.Tension = 0.0;
            var (free, _) = RodAim.Target(g, 0.0);
            g.Tension = 1.0;
            var (taut, _) = RodAim.Target(g, 0.0);
            Comprobar.Expect(taut, Comprobar.LessThan(free));
            g.Press();
            var (reeling, _) = RodAim.Target(g, 0.0);
            Comprobar.Expect(reeling, Comprobar.GreaterThan(taut));
        });
        Comprobar.Test("el resorte llega al objetivo sin saltar", () =>
        {
            var g = fighting();
            g.SteerKeys(1.0);
            var aim = new RodAim();
            aim.Step(g, (double)1L / 60L, 0.0);
            Comprobar.Expect(aim.Side - RodAim.CenterBias, Comprobar.LessThan(RodAim.SideBend * 0.3));
            for (long i = 0; i < 60; i++)
            {
                g.SteerKeys(1.0);
                aim.Step(g, (double)1L / 60L, 0.0);
            }
            Comprobar.Expect(aim.Side, Comprobar.CloseTo(RodAim.CenterBias + RodAim.SideBend, 0.01));
        });
        Comprobar.Group("la tensión que se ve (§4.2.10)", () =>
        {
            RodAim settle(FishingMinigame g, double pull, RodAim aim = null, double sec = 1.5)
            {
                var a = aim ?? new RodAim();
                for (long i = 0; i < sec * 60L; i++)
                {
                    g.SteerKeys(pull);
                    a.Step(g, (double)1L / 60L, (double)i / 60);
                }
                return a;
            }
            Comprobar.Test("cambiar de lado cruza con peso: pasa de largo y vuelve", () =>
            {
                var g = fighting();
                g.Tension = 0.6;
                var aim = settle(g, 1.0);
                double most = 0.0;
                for (long i = 0; i < 90; i++)
                {
                    g.SteerKeys(-1.0);
                    aim.Step(g, (double)1L / 60L, 0.0);
                    most = System.Math.Min(most, aim.Lean);
                }
                Comprobar.Expect(most, Comprobar.LessThan(-1.08), reason: "rebota más allá del lado");
                Comprobar.Expect(most, Comprobar.GreaterThan(-1.4), reason: "sin latigazo exagerado");
                Comprobar.Expect(aim.Lean, Comprobar.CloseTo(-1L, 0.03));
            });
            Comprobar.Test(("jalar a la derecha gira cuerpo y cámara a la derecha; suelto, al " + "centro"), () =>
            {
                var g = fighting();
                g.Tension = 0.8;
                var aim = settle(g, 1.0);
                Comprobar.Expect(aim.CamYaw, Comprobar.GreaterThan(0.04));
                Comprobar.Expect(aim.CamYaw, Comprobar.LessThan(0.1));
                Comprobar.Expect(aim.CamRoll, Comprobar.GreaterThan(0L));
                // El modelo tiene +X a la izquierda: a la derecha es Y negativo.
                Comprobar.Expect(aim.TorsoYaw, Comprobar.LessThan(-0.2));
                Comprobar.Expect(aim.TorsoRoll, Comprobar.GreaterThan(0L));
                settle(g, -1.0, aim: aim);
                Comprobar.Expect(aim.CamYaw, Comprobar.LessThan(-0.04));
                Comprobar.Expect(aim.TorsoYaw, Comprobar.GreaterThan(0.2));
                settle(g, 0.0, aim: aim);
                Comprobar.Expect(System.Math.Abs(aim.CamYaw), Comprobar.LessThan(0.005));
                Comprobar.Expect(System.Math.Abs(aim.TorsoYaw), Comprobar.LessThan(0.02));
            });
            Comprobar.Test("con más tensión el cuerpo y la cámara se van más", () =>
            {
                var low = settle(D.Also(fighting(), o1_ => { o1_.Tension = 0.1; }), 1.0);
                var high = settle(D.Also(fighting(), o2_ => { o2_.Tension = 0.95; }), 1.0);
                Comprobar.Expect(high.CamYaw, Comprobar.GreaterThan(low.CamYaw * 1.5));
                Comprobar.Expect(System.Math.Abs(high.TorsoYaw), Comprobar.GreaterThan(System.Math.Abs(low.TorsoYaw) * 1.5));
            });
            Comprobar.Test("el sedal va tenso si el pez tira o recoges, y cuelga si descansa", () =>
            {
                var g = fighting();
                g.Tension = 0.5;
                g.Mood = FishMood.Run;
                Comprobar.Expect(settle(g, 0.0).Taut, Comprobar.GreaterThan(0.65));
                g.Mood = FishMood.Tired;
                Comprobar.Expect(settle(g, 0.0).Taut, Comprobar.LessThan(0.3));
                g.Press();
                // Recoger al pez cansado lo trae recto del todo (§4.2.14).
                Comprobar.Expect(RodAim.TautTarget(g), 1.0);
                g.Mood = FishMood.Run;
                Comprobar.Expect(RodAim.TautTarget(g), Comprobar.GreaterThanOrEqualTo(0.6));
            });
            Comprobar.Test("la punta se dobla en arco con la tensión y tiembla en el tope", () =>
            {
                var g = fighting();
                g.Tension = 0.2;
                var soft = settle(g, 0.0);
                g.Tension = 1.0;
                var hard = settle(g, 0.0);
                Comprobar.Expect(hard.Bend(0.3), Comprobar.GreaterThan(soft.Bend(0.3) + 0.4));
                var samples = D.Build(new DartList<double>(), l3_ =>
                {
                    for (double t = 0.0; t < 0.2; t += 0.01)
                    {
                        l3_.Add(hard.Bend(t));
                    }
                });
                double spread = samples.Reduce(System.Math.Max) - samples.Reduce(System.Math.Min);
                Comprobar.Expect(spread, Comprobar.GreaterThan(0.02), reason: "tiembla");
                var calm = D.Build(new DartList<double>(), l4_ =>
                {
                    for (double t = 0.0; t < 0.2; t += 0.01)
                    {
                        l4_.Add(soft.Bend(t));
                    }
                });
                Comprobar.Expect(calm.Reduce(System.Math.Max) - calm.Reduce(System.Math.Min), Comprobar.LessThan(1e-9));
            });
        });
        Comprobar.Test("la punta de la caña de la mano queda dentro de la vista", () =>
        {
            // Mano y largo de la caña de la vista (`HandView`, §4.2.5), campo
            // vertical de 50° y pantalla 16:9.
            const double hx = 0.115;
            const double hy = -0.124;
            const double hz = 0.2;
            const double len = 0.28;
            double tanV = System.Math.Tan((25L * System.Math.PI) / 180L);
            double tanH = (tanV * 16L) / 9L;
            foreach (double e in DartList<double>.Of(new double[]
            {
                RodAim.RestElevation,
                RodAim.RestElevation + RodAim.ChargeLift,
                RodAim.RestElevation - RodAim.WhipDip,
                RodAim.RestElevation + RodAim.ReelLift - RodAim.TensionDrop,
            }))
            {
                foreach (double s in DartList<double>.Of(new double[]
                {
                    RodAim.CenterBias - RodAim.SideBend,
                    RodAim.CenterBias + RodAim.SideBend,
                }))
                {
                    double x = hx + len * System.Math.Cos(e) * System.Math.Sin(s);
                    double y = hy + len * System.Math.Sin(e);
                    double z = hz + len * System.Math.Cos(e) * System.Math.Cos(s);
                    Comprobar.Expect(System.Math.Abs((x / z)), Comprobar.LessThan(tanH * 0.9), reason: $"e={D.S(e)} s={D.S(s)}");
                    Comprobar.Expect(System.Math.Abs((y / z)), Comprobar.LessThan(tanV * 0.9), reason: $"e={D.S(e)} s={D.S(s)}");
                }
            }
        });
        Comprobar.Test("el pez sacado vuela a la cámara, se queda y se desvanece", () =>
        {
            Comprobar.Expect(FishLanding.Travel(0.0), 0L);
            Comprobar.Expect(FishLanding.Lift(0.0), 0L);
            Comprobar.Expect(FishLanding.Travel(FishLanding.FlySec), Comprobar.CloseTo(1L, 1e-9));
            Comprobar.Expect(FishLanding.Lift(FishLanding.FlySec), Comprobar.CloseTo(0L, 1e-9));
            Comprobar.Expect(FishLanding.Lift(FishLanding.FlySec / 2L), Comprobar.CloseTo(FishLanding.ArcHeight, 1e-9));
            Comprobar.Expect(FishLanding.Alpha(FishLanding.FlySec + FishLanding.HoldSec), 1L);
            Comprobar.Expect(FishLanding.Alpha(FishLanding.TotalSec), Comprobar.CloseTo(0L, 1e-9));
            Comprobar.Expect(FishLanding.Done(FishLanding.TotalSec), Comprobar.IsTrue);
            Comprobar.Expect(FishLanding.Done(FishLanding.FlySec), Comprobar.IsFalse);
        });
        Comprobar.Test("el pez sacado es largo, alto y delgado, con ojos y aletas (§4.2.8)", () =>
        {
            var @out = D.Build(new DartList<PartPose>(), l5_ =>
            {
                for (long i = 0; i < AnimalRig.TrophyParts; i++)
                {
                    l5_.Add(new PartPose());
                }
            });
            AnimalRig.TrophyFishPose(1.0, 0.3, @out);
            var body = ((PartPose)(object)@out.First);
            Comprobar.Expect(body.Sx, Comprobar.LessThan(body.Sy * 0.6));
            // delgado de perfil
            Comprobar.Expect(body.Sz, Comprobar.GreaterThan(body.Sy * 2L));
            // alargado
            double zMin = 0.0;
            double zMax = 0.0;
            foreach (var p in @out)
            {
                Comprobar.Expect(DartList<double>.Of(new double[] { p.X, p.Y, p.Z, p.Sx, p.Sy, p.Sz }).Every((double v) => double.IsFinite(v)), Comprobar.IsTrue);
                zMin = System.Math.Min(zMin, p.Z - p.Sz);
                zMax = System.Math.Max(zMax, p.Z + p.Sz);
            }
            Comprobar.Expect(zMax - zMin, Comprobar.GreaterThan(0.9));
            Comprobar.Expect(D.Build(new DartSet<long>(), l6_ =>
            {
                foreach (var p in @out)
                {
                    l6_.Add(p.Slot);
                }
            }), DartSet<long>.Of(new long[] { 0L, 1L, 2L, 3L, 4L }));
        });
    }
}
