// Traducido de test/features/combat/mount_aim_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Combat;

public static partial class MountAimTestLib
{

    /// <summary>`combate.md` §9.2: a quién le pega la montura.</summary>
    public static void MainOf()
    {
        // La montura sobre el planeta (arriba = +Y); la cámara mira a +Z.
        var from = Vector3.Create(0.0, 100.0, 0.0);
        var look = Vector3.Create(0.0, -0.4, 1.0);
        Comprobar.Test("pegada al costado (fuera de la vista) recibe igual", () =>
        {
            var side = Vector3.Create(-1.4, 100.0, 0.0);
            Comprobar.Expect(MountAim.Pick(from, look, DartList<(Vector3, double)>.Of(new (Vector3, double)[] { (side, 0.4) }), 2.4), DartList<long>.Of(new long[] { 0L }));
        });
        Comprobar.Test("al alcance y fuera del cono: apunta sola a la más cercana", () =>
        {
            var a = Vector3.Create(2.2, 100.0, -1.0);
            var b = Vector3.Create(-2.0, 100.0, -1.5);
            Comprobar.Expect(MountAim.Pick(from, look, DartList<(Vector3, double)>.Of(new (Vector3, double)[] { (a, 0.2), (b, 0.2) }), 2.6), DartList<long>.Of(new long[] { 0L }));
        });
        Comprobar.Test("en el cono pega a esas, no a la de atrás lejos", () =>
        {
            var front = Vector3.Create(0.0, 100.0, 2.4);
            var back = Vector3.Create(0.0, 100.0, -2.5);
            Comprobar.Expect(MountAim.Pick(from, look, DartList<(Vector3, double)>.Of(new (Vector3, double)[] { (front, 0.3), (back, 0.3) }), 2.6), DartList<long>.Of(new long[] { 0L }));
        });
        Comprobar.Test("fuera del alcance no pega a nadie", () =>
        {
            Comprobar.Expect(MountAim.Pick(from, look, DartList<(Vector3, double)>.Of(new (Vector3, double)[] { (Vector3.Create(0.0, 100.0, 6.0), 0.4) }), 2.4), Comprobar.IsEmpty);
        });
        Comprobar.Test("el borde cuenta desde el cuerpo de la montura (el ala del ave)", () =>
        {
            var wing = Vector3.Create(-3.5, 100.0, -2.0);
            Comprobar.Expect(MountAim.Pick(from, look, DartList<(Vector3, double)>.Of(new (Vector3, double)[] { (wing, 0.4) }), 4.5, mountRadius: 2.5), DartList<long>.Of(new long[] { 0L }));
        });
    }
}
