// Traducido de test/features/combat/blade_contact_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Combat;

public static partial class BladeContactTestLib
{

    /// <summary>`combate.md` §18.8: el daño sale del contacto de la hoja que se ve.</summary>
    public static void MainOf()
    {
        var eye = new Vector3(default(Vector3.CtorZero));
        WeaponPose at(SwingKind k, double progress)
        {
            var m = new Melee();
            m.Swing = k;
            m.Phase = MeleePhase.Active;
            m.T = progress * Melee.Timings.Get(k).Value.Item2;
            return WeaponPose.Of(m);
        }
        // El tajo entero en [steps] pasos (ejes de la cámara = mundo).
        Vector3 swing(SwingKind k, Vector3 center, double radius, double reach = 1.6, long steps = 8)
        {
            var (h0, t0) = HandView.BladeInView(at(k, 0.0));
            for (long i = 1; i <= steps; i++)
            {
                var (h1, t1) = HandView.BladeInView(at(k, (double)i / steps));
                var p = BladeSweep.Sweep(eye: eye, hand0: h0, tip0: t0, hand1: h1, tip1: t1, reach: reach, center: center, radius: radius);
                if (p is not null)
                {
                    return p;
                }
                h0 = h1;
                t0 = t1;
            }
            return null;
        }
        Comprobar.Test("el tajo toca a la criatura de enfrente, en su cuerpo", () =>
        {
            foreach (var k in SwingKind.Values)
            {
                var c = Vector3.Create(0.0, -0.25, 1.3);
                var p = swing(k, c, 0.4);
                Comprobar.Expect(p, Comprobar.IsNotNull, reason: $"{D.S(k)} no la tocó");
                Comprobar.Expect(p.DistanceTo(c), Comprobar.LessThanOrEqualTo(0.4 + BladeSweep.Thickness));
            }
        });
        Comprobar.Test("al aire más allá del alcance: nada", () =>
        {
            foreach (var k in SwingKind.Values)
            {
                Comprobar.Expect(swing(k, Vector3.Create(0.0, -0.25, 3.0), 0.4), Comprobar.IsNull, reason: $"{D.S(k)}");
            }
        });
        Comprobar.Test("de costado o detrás: el tajo no la alcanza", () =>
        {
            Comprobar.Expect(swing(SwingKind.Light3, Vector3.Create(1.4, -0.2, 0.0), 0.4), Comprobar.IsNull);
            Comprobar.Expect(swing(SwingKind.Light1, Vector3.Create(0.0, -0.2, -1.2), 0.4), Comprobar.IsNull);
        });
        Comprobar.Test("el barrido no se salta un blanco chico entre dos pasos", () =>
        {
            // Tres pasos para todo el tajo (en el juego son 7: 0,12 s a 60 Hz):
            // sin pasos intermedios, la hoja pasaría de un lado al otro sin tocarla.
            // El blanco justo donde pasa la punta entre el paso 0 y el 1.
            var (_, mid) = HandView.BladeInView(at(SwingKind.Light1, (double)1L / 6L));
            var p = swing(SwingKind.Light1, mid * 1.45, 0.12, steps: 3L);
            Comprobar.Expect(p, Comprobar.IsNotNull);
        });
        Comprobar.Test("el débil 1 cruza el centro de la vista de derecha a izquierda", () =>
        {
            var (_, from) = HandView.BladeInView(at(SwingKind.Light1, 0.0));
            var (_, to) = HandView.BladeInView(at(SwingKind.Light1, 1.0));
            Comprobar.Expect(from.X, Comprobar.GreaterThan(0.3));
            Comprobar.Expect(to.X, Comprobar.LessThan(-0.3));
        });
    }
}
