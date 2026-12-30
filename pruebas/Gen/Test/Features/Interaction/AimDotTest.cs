// Traducido de test/features/interaction/aim_dot_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Interaction;

public static partial class AimDotTestLib
{

    /// <summary>El punto de mira (`recursos.md` §5.1.1).</summary>
    public static void MainOf()
    {
        Comprobar.Group("cuándo se ve", () =>
        {
            bool vis(bool inWorld = true, bool captured = true, bool menuOpen = false, bool bowAiming = false, bool frontView = false)
            {
                return AimDot.Visible(inWorld: inWorld, captured: captured, menuOpen: menuOpen, bowAiming: bowAiming, frontView: frontView);
            }
            Comprobar.Test("jugando, con el ratón capturado, se ve", () => { Comprobar.Expect(vis(), Comprobar.IsTrue); });
            Comprobar.Test("lo esconden menús, ratón suelto, mapa, arco tensado y frente", () =>
            {
                Comprobar.Expect(vis(menuOpen: true), Comprobar.IsFalse);
                Comprobar.Expect(vis(captured: false), Comprobar.IsFalse);
                Comprobar.Expect(vis(inWorld: false), Comprobar.IsFalse);
                Comprobar.Expect(vis(bowAiming: true), Comprobar.IsFalse);
                Comprobar.Expect(vis(frontView: true), Comprobar.IsFalse);
            });
            Comprobar.Test("con acción crece y sin acción es el punto chico", () =>
            {
                Comprobar.Expect(AimDot.SizeFor(false), 4L);
                Comprobar.Expect(AimDot.SizeFor(true), Comprobar.GreaterThan(AimDot.SizeFor(false)));
            });
        });
        Comprobar.Group("el golpe cae sobre el rayo del punto", () =>
        {
            Comprobar.Test("en 1.ª persona, justo delante del ojo", () =>
            {
                var eye = Vector3.Create(0.0, 1.6, 0.0);
                var look = Vector3.Create(0.0, 0.0, -1.0);
                var p = AimDot.StrikePoint(eye, look, Vector3.Create(0.0, 1.3, 0.0));
                Comprobar.Expect(p.X, Comprobar.CloseTo(0L, 1e-5));
                Comprobar.Expect(p.Y, Comprobar.CloseTo(1.6, 1e-5));
                Comprobar.Expect(p.Z, Comprobar.CloseTo(-0.22, 1e-5));
            });
            Comprobar.Test("en 3.ª persona, delante del viajero y no detrás de la cámara", () =>
            {
                // Cámara 2 u atrás y algo arriba, mirando al frente.
                var eye = Vector3.Create(0.3, 2.0, 2.0);
                var look = Vector3.Create(0.0, -0.2, -1.0);
                look.Normalize();
                var chest = Vector3.Create(0.0, 1.3, 0.0);
                var p = AimDot.StrikePoint(eye, look, chest);
                // Queda pasando al viajero, sobre el rayo.
                Comprobar.Expect(p.Z, Comprobar.LessThan(chest.Z));
                double onRay = (p - eye).Cross(look).Length;
                Comprobar.Expect(onRay, Comprobar.CloseTo(0L, 1e-5));
            });
        });
        Comprobar.Test("entre dos cosas cercanas gana la que está bajo el punto", () =>
        {
            // El selector de §5.1 mide desde la cámara por el centro: es el rayo
            // del punto.
            var eye = Vector3.Create(0.0, 1.6, 0.0);
            // El punto mira justo a la rama de la derecha.
            var fwd = Vector3.Create(0.1, -0.4, -1.5);
            fwd.Normalize();
            var me = Vector3.Create(0.0, 1.3, 0.0);
            InteractOffer offer(string id, Vector3 at)
            {
                return new InteractOffer(key: ("x", id), point: at, radius: 0.05, reach: 1.0, label: "E  Recoger", name: id, act: () => true);
            }
            // Dos ramas a 1,5 u, a 0,2 u una de otra; el punto apunta a la
            // derecha.
            var left = offer("izq", Vector3.Create(-0.1, 1.2, -1.5));
            var right = offer("der", Vector3.Create(0.1, 1.2, -1.5));
            var got = InteractPicker.Pick(DartList<InteractOffer>.Of(new InteractOffer[] { left, right }), eye: eye, forward: fwd, traveler: me);
            Comprobar.Expect((got is { } t1_ ? t1_.Name : default(string)), "der");
        });
    }
}
