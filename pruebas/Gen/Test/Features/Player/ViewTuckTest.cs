// Traducido de test/features/player/view_tuck_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Player;

public static partial class ViewTuckTestLib
{

    /// <summary>
    /// `combate.md` §18.27: la vista de 1.ª persona se encoge hacia los ojos
    /// para no entrar en el mundo.
    /// </summary>
    public static void MainOf()
    {
        var eye = Vector3.Create(0.0, 0.35, 0.0);
        // Suelo plano en y = 0.
        bool ground(Vector3 p)
        {
            return p.Y < 0.01;
        }
        Comprobar.Test("sin nada cerca, tamaño completo", () =>
        {
            Comprobar.Expect(ViewTuck.Solve(eye, DartList<Vector3>.Of(new Vector3[] { Vector3.Create(0.1, 0.2, 0.3) }), ground), 1L);
        });
        Comprobar.Test("mirando abajo: la punta en el suelo se acerca justo hasta salir", () =>
        {
            var tip = Vector3.Create(0.05, -0.15, 0.2);
            // 0,15 bajo el suelo
            double s = ViewTuck.Solve(eye, DartList<Vector3>.Of(new Vector3[] { tip, Vector3.Create(0.1, 0.1, 0.25) }), ground);
            // eye.y + s·(tip.y − eye.y) ≥ 0,01 → s ≤ 0,34/0,5.
            Comprobar.Expect(s, Comprobar.CloseTo(0.68, 0.01));
            Comprobar.Expect(s, Comprobar.LessThanOrEqualTo(0.68));
            Comprobar.Expect(ground(eye + ((tip - eye) * s)), Comprobar.IsFalse);
        });
        Comprobar.Test("encoger no mueve nada en pantalla (cada punto sigue en su rayo)", () =>
        {
            var p = Vector3.Create(0.2, -0.1, 0.5);
            var q = eye + ((p - eye) * 0.4);
            var a = (p - eye).Normalized();
            var b = (q - eye).Normalized();
            Comprobar.Expect(a.DistanceTo(b), Comprobar.LessThan(1e-9));
        });
        Comprobar.Test("si ni encogida al mínimo sale, se queda en el mínimo", () =>
        {
            bool wall(Vector3 p)
            {
                return p.Z > 0.01;
            }
            Comprobar.Expect(ViewTuck.Solve(eye, DartList<Vector3>.Of(new Vector3[] { Vector3.Create(0.0, 0.3, 0.4) }), wall), ViewTuck.Minimum);
        });
    }
}
