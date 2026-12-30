// Traducido de test/features/fishing/fishing_fight_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Fishing;

public static partial class FishingFightTestLib
{

    /// <summary>Pelea por lados (`pesca_y_cocina.md` §4.2.2).</summary>
    public static void MainOf()
    {
        FishCatch catchOf(FishRarity r)
        {
            return new FishCatch(new FishDef("p", "P", FishWater.Sea, r, minCm: 1L, maxCm: 2L, color: 0L), 1L);
        }
        // Lanza con [power] de carga y clava un pez de rareza [r].
        FishingMinigame hooked(FishRarity r, double power = 0.55, long seed = 1)
        {
            var rnd = new DartRandom(seed);
            var g = new FishingMinigame((() => rnd.NextDouble()));
            g.Press();
            g.Tick(power * FishingTuning.ChargeSec);
            g.Release();
            g.Tick(FishingTuning.FlySec + 0.02);
            Comprobar.Expect(g.Phase, FishPhase.Waiting);
            g.Tick(g.BiteAt + 0.02);
            Comprobar.Expect(g.Phase, FishPhase.Bite);
            g.Hook(catchOf(r));
            Comprobar.Expect(g.Phase, FishPhase.Fight);
            return g;
        }
        // Juega un cuadro de [dt] como un jugador que contrarresta siempre y
        // recoge solo con el pez cansado.
        void perfect(FishingMinigame g, double dt)
        {
            g.SteerKeys((g.Mood == FishMood.Run) ? (double)g.PullHint : 0.0);
            if ((g.Mood == FishMood.Tired) && (!g.Reeling))
            {
                g.Press();
            }
            if ((g.Mood == FishMood.Run) && g.Reeling)
            {
                g.Release();
            }
            g.Tick(dt);
        }
        // Corre hasta que la pelea termina; devuelve los segundos.
        double play(FishingMinigame g, System.Action<FishingMinigame, double> bot, double dt = 0.016666666666666666, double limit = 120.0)
        {
            double t = 0.0;
            while ((g.Phase == FishPhase.Fight) && t < limit)
            {
                bot(g, dt);
                t += dt;
            }
            return t;
        }
        Comprobar.Test("contrarrestar cansa al pez; cansado, recoger lo acerca", () =>
        {
            var g = hooked(FishRarity.Common);
            double d0 = g.Distance;
            double t = 0.0;
            while ((g.Mood == FishMood.Run) && t < 10L)
            {
                g.SteerKeys((double)g.PullHint);
                g.Tick((double)1L / 60L);
                t += (double)1L / 60L;
            }
            Comprobar.Expect(g.Mood, FishMood.Tired);
            // Un tirón perfecto dura ~runSec (más un poco por la gracia del
            // aviso, que no cansa tanto).
            Comprobar.Expect(t, Comprobar.LessThan(FishingTuning.RunSec(0.6) * 1.6));
            Comprobar.Expect(g.Distance, Comprobar.LessThan(d0 + 0.6));
            double before = g.Distance;
            g.SteerKeys(0.0);
            g.Press();
            g.Tick(1.0);
            Comprobar.Expect(g.Distance, Comprobar.CloseTo(before - FishingTuning.ReelSpeed, 0.05));
            Comprobar.Expect(g.Tension, Comprobar.LessThan(0.5));
        });
        Comprobar.Test("seguirlo lo aleja hasta llevarse el sedal", () =>
        {
            var g = hooked(FishRarity.Rare);
            play(g, (FishingMinigame g2, double dt) =>
            {
                g2.SteerKeys(-(double)g2.PullHint);
                g2.Tick(dt);
            });
            Comprobar.Expect(g.Phase, FishPhase.Lost);
            Comprobar.Expect(g.LostReason, Comprobar.Contains("sedal"));
            Comprobar.Expect(g.LostReason, Comprobar.Contains("llevó"));
        });
        Comprobar.Test("recoger mientras tira sin contrarrestar rompe el sedal", () =>
        {
            var g = hooked(FishRarity.Common);
            g.Press();
            double t = play(g, (FishingMinigame g2, double dt) =>
            {
                g2.SteerKeys(0.0);
                g2.Tick(dt);
            });
            Comprobar.Expect(g.Phase, FishPhase.Lost);
            Comprobar.Expect(g.LostReason, Comprobar.Contains("rompió"));
            Comprobar.Expect(t, Comprobar.LessThan(3L));
        });
        Comprobar.Test("se recupera con menos fuerza y vuelve a tirar", () =>
        {
            var g = hooked(FishRarity.Epic, power: 1.0);
            bool sawRest = false;
            play(g, (FishingMinigame g2, double dt) =>
            {
                perfect(g2, dt);
                if (g2.Rests >= 1 && (g2.Mood == FishMood.Run) && (!sawRest))
                {
                    sawRest = true;
                    Comprobar.Expect(g2.StaminaCap, Comprobar.CloseTo(FishingTuning.RecoverDecay, 1e-9));
                }
            });
            Comprobar.Expect(sawRest, Comprobar.IsTrue);
        });
        Comprobar.Test("avisa antes de cambiar de lado y la guía ya apunta al nuevo", () =>
        {
            var g = hooked(FishRarity.Common);
            long side = g.FishSide;
            bool warned = false;
            for (long i = 0; i < 600 && (g.FishSide == side); i++)
            {
                g.SteerKeys((double)g.PullHint);
                if (g.Warning)
                {
                    warned = true;
                    Comprobar.Expect(g.PullHint, side);
                    // Jalar ya al lado nuevo no castiga durante el aviso.
                    g.Tick((double)1L / 60L);
                    Comprobar.Expect(g.PullKind == PullKind.Follow, Comprobar.IsTrue);
                    continue;
                }
                g.Tick((double)1L / 60L);
            }
            Comprobar.Expect(warned, Comprobar.IsTrue);
            Comprobar.Expect(g.FishSide, -side);
        });
        Comprobar.Test("un jugador perfecto saca un común en ~7 s y un legendario en ~30 s (§4.2.8)", () =>
        {
            var common = hooked(FishRarity.Common, power: 0.55);
            Comprobar.Expect(common.CastDistance, Comprobar.CloseTo(4L, 0.1));
            double tc = play(common, perfect);
            Comprobar.Expect(common.Phase, FishPhase.Won);
            Comprobar.PrintOnFailure($"común: {D.S(tc)} s");
            Comprobar.Expect(tc, Comprobar.InInclusiveRange(4L, 12L));
            var legend = hooked(FishRarity.Legendary, power: 1.0);
            double tl = play(legend, perfect);
            Comprobar.Expect(legend.Phase, FishPhase.Won);
            Comprobar.Expect(tl, Comprobar.InInclusiveRange(20L, 45L));
            Comprobar.Expect(legend.Rests, Comprobar.GreaterThanOrEqualTo(3L));
        });
        Comprobar.Test("sin contrarrestar no se cansa y se lleva el sedal pronto (§4.2.8)", () =>
        {
            var g = hooked(FishRarity.Rare);
            double t = play(g, (FishingMinigame g2, double dt) =>
            {
                g2.SteerKeys(0.0);
                g2.Tick(dt);
            });
            Comprobar.Expect(g.Mood, FishMood.Run);
            Comprobar.Expect(g.LostReason, "Se llevó todo el sedal");
            Comprobar.Expect(t, Comprobar.LessThan(40L));
        });
        Comprobar.Test("recoger contrarrestando acerca el pez sin romper el sedal (§4.2.8)", () =>
        {
            var g = hooked(FishRarity.Common);
            double d0 = g.Distance;
            g.Press();
            for (long i = 0; i < 60; i++)
            {
                g.SteerKeys((double)g.PullHint);
                g.Tick((double)1L / 60L);
            }
            Comprobar.Expect(g.Phase, FishPhase.Fight);
            Comprobar.Expect(g.Distance, Comprobar.LessThan(d0));
        });
        Comprobar.Test("el paso fijo da lo mismo con cuadros de 1/30 y de 1/144", () =>
        {
            (FishPhase, double, long) run(double dt)
            {
                var g = hooked(FishRarity.Rare, power: 0.8, seed: 7L);
                double t = play(g, perfect, dt: dt);
                return (g.Phase, t, g.Rests);
            }
            (FishPhase, double, long) a = run((double)1L / 30L);
            (FishPhase, double, long) b = run((double)1L / 144L);
            Comprobar.Expect(a.Item1, FishPhase.Won);
            Comprobar.Expect(b.Item1, a.Item1);
            Comprobar.Expect(b.Item3, a.Item3);
            Comprobar.Expect(b.Item2, Comprobar.CloseTo(a.Item2, 0.1));
        });
        Comprobar.Test("el ratón jala y vuelve solo a cero", () =>
        {
            var g = hooked(FishRarity.Common);
            g.SteerMouse(100.0);
            Comprobar.Expect(g.Pull, Comprobar.CloseTo(1L, 1e-9));
            g.Tick(1.0);
            Comprobar.Expect(System.Math.Abs(g.Pull), Comprobar.LessThan(0.1));
        });
        Comprobar.Test("soltar la línea termina sin aviso", () =>
        {
            var g = hooked(FishRarity.Common);
            g.ReelIn();
            Comprobar.Expect(g.Phase, FishPhase.Idle);
            Comprobar.Expect(g.Active, Comprobar.IsFalse);
        });
    }
}
