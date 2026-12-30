// Traducido de test/features/creatures/taming_clarity_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Creatures;

public static partial class TamingClarityTestLib
{

    /// <summary>La doma que se entiende (`criaturas.md` §17.10).</summary>
    public static void MainOf()
    {
        Comprobar.Group("Aviso de la primera vez (§17.10.1)", () =>
        {
            Comprobar.Test("se guarda con el Códice y no vuelve a salir", () =>
            {
                var c = new Codex();
                Comprobar.Expect(c.TameIntroSeen, Comprobar.IsFalse);
                c.TameIntroSeen = true;
                var back = Codex.FromJson(c.ToJson());
                Comprobar.Expect(back.TameIntroSeen, Comprobar.IsTrue);
                // Uno viejo, sin la marca: aún no lo vio.
                Comprobar.Expect(Codex.FromJson(new DartMap<string, object> { { "v", 1L }, { "e", new DartMap<object, object>() } }).TameIntroSeen, Comprobar.IsFalse);
            });
        });
        Comprobar.Group("Corazones que saltan (§17.10.2)", () =>
        {
            Comprobar.Test("salta al subir, no al bajar ni en la primera lectura", () =>
            {
                var p = new HeartPulse();
                Comprobar.Expect(p.Update(2L, 0.0), Comprobar.IsFalse, reason: "ya tenía 2 de antes");
                Comprobar.Expect(p.T(0.1), 0L);
                Comprobar.Expect(p.Update(3L, 1.0), Comprobar.IsTrue);
                Comprobar.Expect(p.Which, 2L);
                Comprobar.Expect(p.T(1.3), Comprobar.CloseTo(0.5, 1e-9));
                Comprobar.Expect(p.Scale(1.3), Comprobar.CloseTo(1.7, 1e-9));
                Comprobar.Expect(p.T(1L + HeartPulse.Time), 0L, reason: "ya terminó");
                Comprobar.Expect(p.Update(2L, 2.0), Comprobar.IsFalse, reason: "bajar no salta");
                Comprobar.Expect(p.T(2.1), 0L);
            });
            Comprobar.Test("el sonido del corazón es suave y se apaga", () =>
            {
                var synth = new SfxSynth();
                synth.Volume = 1.0;
                synth.Play(new SfxEvent(SfxKind.HeartUp));
                double peak = 0.0;
                double tail = 0.0;
                const long n = 44100;
                for (long done = 0; done < n; done += 1024L)
                {
                    long k = System.Math.Min(1024L, n - done);
                    double[] l = new double[k];
                    double[] r = new double[k];
                    synth.Render(l, r, k);
                    for (long i = 0; i < k; i++)
                    {
                        double v = System.Math.Abs(l[i]);
                        if (v > peak)
                        {
                            peak = v;
                        }
                        if (done + i > n * 0.9 && v > tail)
                        {
                            tail = v;
                        }
                    }
                }
                Comprobar.Expect(peak, Comprobar.GreaterThan(0.005), reason: "suena");
                Comprobar.Expect(peak, Comprobar.LessThan(0.15), reason: "suave (≈ −24 dBFS)");
                Comprobar.Expect(tail, Comprobar.LessThan(peak * 0.05), reason: "se apaga en 1 s");
            });
        });
        Comprobar.Group("Acariciar (§17.10.5)", () =>
        {
            Comprobar.Test("sin corazones no suma; con 1 ♥ suma +4, una vez cada 8 s", () =>
            {
                var none = new TrustState(value: 10.0);
                Comprobar.Expect(none.CanPet, Comprobar.IsFalse);
                Comprobar.Expect(TrustRules.Pet(none), 0L);
                Comprobar.Expect(none.Value, 10L);
                var s = new TrustState(value: 40.0);
                Comprobar.Expect(s.CanPet, Comprobar.IsTrue);
                Comprobar.Expect(TrustRules.Pet(s), TrustRules.PetGain);
                Comprobar.Expect(s.Value, 44L);
                Comprobar.Expect(s.CanPet, Comprobar.IsFalse);
                Comprobar.Expect(TrustRules.Pet(s), 0L, reason: "antes de 8 s");
                var calm = new TrustContext(distance: 50.0);
                TrustRules.Tick(s, Temperament.Curious, calm, 7.9);
                Comprobar.Expect(s.CanPet, Comprobar.IsFalse);
                TrustRules.Tick(s, Temperament.Curious, calm, 0.2);
                Comprobar.Expect(s.CanPet, Comprobar.IsTrue);
                Comprobar.Expect(TrustRules.Pet(s), TrustRules.PetGain);
            });
        });
        Comprobar.Group("Se aparta asustada (§17.10.3)", () =>
        {
            Comprobar.Test("la curiosa retrocede; la tímida huye; la territorial advierte", () =>
            {
                var scare = new TrustContext(distance: 5.0, abrupt: true);
                TrustReaction react(Temperament t)
                {
                    return TrustRules.Tick(new TrustState(value: 30.0), t, scare, 0.1);
                }
                Comprobar.Expect(react(Temperament.Curious), TrustReaction.BackOff);
                Comprobar.Expect(react(Temperament.Shy), TrustReaction.Flee);
                Comprobar.Expect(react(Temperament.Territorial), TrustReaction.Warn);
            });
        });
        Comprobar.Group("Comida favorita en el Códice (§17.10.4)", () =>
        {
            Comprobar.Test("conocerla ya dice qué le encanta, sin verla comer", () =>
            {
                var c = new Codex();
                c.MarkKnown(13L);
                Comprobar.Expect(c.Entry(13L).FavoriteKnown, Comprobar.IsTrue);
                Comprobar.Expect(Codex.FoodLabel(Food.Berries), "bayas");
                Comprobar.Expect(Codex.FoodLabel(Food.Fish), "peces");
            });
        });
    }
}
