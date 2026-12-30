// Traducido de test/features/combat/weighty_view_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Combat;

public static partial class WeightyViewTestLib
{

    /// <summary>La vista a lo largo de un golpe entero, en 60 pasos por fase.</summary>
    public static DartList<CombatLean> Swing(WeaponKind w, SwingKind k, double charge = 0.0)
    {
        return D.Build(new DartList<CombatLean>(), l1_ =>
        {
            foreach (var ph in DartList<MeleePhase>.Of(new MeleePhase[] { MeleePhase.Windup, MeleePhase.Active, MeleePhase.Recover }))
            {
                for (long i = 0; i <= 60; i++)
                {
                    l1_.Add(WeightyView.Of(kind: w, phase: ph, swing: k, progress: (double)i / 60, charge: charge));
                }
            }
        });
    }

    public static void MainOf()
    {
        Comprobar.Test("el tajo a dos manos inclina la vista y cruza de lado (§18.11)", () =>
        {
            var v = WeightyViewTestLib.Swing(WeaponKind.TwoHand, SwingKind.Light1);
            var rolls = v.Map((CombatLean l) => l.Roll);
            Comprobar.Expect(rolls.Reduce((double a, double b) => (a > b) ? a : b), Comprobar.GreaterThan(0.04));
            Comprobar.Expect(rolls.Reduce((double a, double b) => (a < b) ? a : b), Comprobar.LessThan(-0.06));
            // Termina derecha.
            Comprobar.Expect(System.Math.Abs(((CombatLean)(object)v.Last).Roll), Comprobar.LessThan(1e-9));
            Comprobar.Expect(((CombatLean)(object)v.Last).Push, 0L);
            // La de una mano, mucho menos.
            var one = WeightyViewTestLib.Swing(WeaponKind.OneHand, SwingKind.Light1);
            double maxOne = one.Map((CombatLean l) => System.Math.Abs(l.Roll)).Reduce((double a, double b) => (a > b) ? a : b);
            Comprobar.Expect(maxOne, Comprobar.LessThan(0.5 * 0.0699));
        });
        Comprobar.Test("el fuerte se recoge y después empuja la cámara al frente", () =>
        {
            var v = WeightyViewTestLib.Swing(WeaponKind.TwoHand, SwingKind.Heavy, charge: 1.0);
            var push = v.Map((CombatLean l) => l.Push).ToList();
            Comprobar.Expect(push.Reduce((double a, double b) => (a < b) ? a : b), Comprobar.LessThan(-0.02));
            double most = push.Reduce((double a, double b) => (a > b) ? a : b);
            Comprobar.Expect(most, Comprobar.GreaterThan(0.1));
            // Nunca tanto que la cámara salga del margen del cuerpo (§18.10).
            Comprobar.Expect(most, Comprobar.LessThanOrEqualTo(0.12));
            Comprobar.Expect(v.Any((CombatLean l) => l.Pitch > 0.03), Comprobar.IsTrue, reason: "cabecea al bajar");
            var charging = WeightyView.Of(kind: WeaponKind.OneHand, phase: MeleePhase.Charging, swing: SwingKind.Heavy, progress: 0.5, charge: 1.0);
            Comprobar.Expect(charging.Push, Comprobar.LessThan(0L));
        });
        Comprobar.Test("sin saltos: cada paso cambia poco", () =>
        {
            foreach (var w in DartList<WeaponKind>.Of(new WeaponKind[] { WeaponKind.OneHand, WeaponKind.Shield, WeaponKind.TwoHand }))
            {
                foreach (var k in SwingKind.Values)
                {
                    var v = WeightyViewTestLib.Swing(w, k, charge: 1.0);
                    for (long i = 1; i < v.Length; i++)
                    {
                        // Entre fases el progreso salta de 1 a 0: se permite poco.
                        Comprobar.Expect(System.Math.Abs((v[i].Roll - v[i - 1].Roll)), Comprobar.LessThan(0.03), reason: $"{D.S(w)} {D.S(k)} {i}");
                        Comprobar.Expect(System.Math.Abs((v[i].Push - v[i - 1].Push)), Comprobar.LessThan(0.03), reason: $"{D.S(w)} {D.S(k)} {i}");
                    }
                }
            }
        });
        Comprobar.Test("bastón y reposo: la vista quieta", () =>
        {
            foreach (var ph in MeleePhase.Values)
            {
                var l = WeightyView.Of(kind: WeaponKind.Caster, phase: ph, swing: SwingKind.Heavy, progress: 0.5, charge: 1.0);
                Comprobar.Expect(DartList<double>.Of(new double[] { l.Roll, l.Pitch, l.Push }), DartList<long>.Of(new long[] { 0L, 0L, 0L }));
            }
            foreach (var ph in DartList<MeleePhase>.Of(new MeleePhase[] { MeleePhase.Idle, MeleePhase.Blocking, MeleePhase.Staggered }))
            {
                Comprobar.Expect(WeightyView.Of(kind: WeaponKind.TwoHand, phase: ph, swing: SwingKind.Light1, progress: 0.5).Roll, 0L);
            }
        });
        Comprobar.Test("sonido en capas: la capa grave crece con el peso", () =>
        {
            (double Gain, double Pitch) l1 = ImpactLayers.Thump(SwingKind.Light1, WeaponKind.OneHand);
            (double Gain, double Pitch) h = ImpactLayers.Thump(SwingKind.Heavy, WeaponKind.OneHand, charge: 1.0);
            (double Gain, double Pitch) h2 = ImpactLayers.Thump(SwingKind.Heavy, WeaponKind.TwoHand, charge: 1.0);
            Comprobar.Expect(h.Gain, Comprobar.GreaterThan(l1.Gain * 2L));
            Comprobar.Expect(h2.Gain, Comprobar.GreaterThanOrEqualTo(h.Gain));
            Comprobar.Expect(h2.Pitch, Comprobar.LessThan(h.Pitch));
            Comprobar.Expect(ImpactLayers.Swish(SwingKind.Light1, WeaponKind.TwoHand).Pitch, Comprobar.LessThan(ImpactLayers.Swish(SwingKind.Light1, WeaponKind.OneHand).Pitch));
            Comprobar.Expect(ImpactLayers.Received(GuardResult.Parried, 1.0), Comprobar.IsNull);
            Comprobar.Expect(ImpactLayers.Received(GuardResult.GuardBroken, 1.0).Value.Gain, Comprobar.GreaterThan(ImpactLayers.Received(GuardResult.Blocked, 1.0).Value.Gain));
        });
    }
}
