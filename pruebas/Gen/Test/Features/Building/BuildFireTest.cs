// Traducido de test/features/building/build_fire_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Building;

public static partial class BuildFireTestLib
{

    /// <summary>
    /// El modo obra completo solo cerca de una fogata (`construccion_v3.md`
    /// §7.1).
    /// </summary>
    public static void MainOf()
    {
        // Un lugar sobre el planeta (radio 12 500) y fogatas alrededor.
        var here = Vector3.Create(0.0, 12500.0, 0.0);
        Comprobar.Test("sin fogatas no hay modo obra", () => { Comprobar.Expect(BuildFire.Nearest(new DartList<Vector3>(), here), Comprobar.IsNull); });
        Comprobar.Test("el radio es una esfera de 40 u al centro de la fogata", () =>
        {
            Comprobar.Expect(BuildFire.Reach, 40L);
            Comprobar.Expect(BuildFire.Nearest(DartList<Vector3>.Of(new Vector3[] { here + Vector3.Create(39.9, 0.0, 0.0) }), here), Comprobar.IsNotNull);
            Comprobar.Expect(BuildFire.Nearest(DartList<Vector3>.Of(new Vector3[] { here + Vector3.Create(40.0, 0.0, 0.0) }), here), Comprobar.IsNotNull);
            Comprobar.Expect(BuildFire.Nearest(DartList<Vector3>.Of(new Vector3[] { here + Vector3.Create(40.1, 0.0, 0.0) }), here), Comprobar.IsNull);
            // También para arriba y abajo (una fogata en un acantilado).
            Comprobar.Expect(BuildFire.Nearest(DartList<Vector3>.Of(new Vector3[] { here + Vector3.Create(0.0, 41.0, 0.0) }), here), Comprobar.IsNull);
            Comprobar.Expect(BuildFire.Nearest(DartList<Vector3>.Of(new Vector3[] { here + Vector3.Create(20.0, -20.0, 20.0) }), here), Comprobar.IsNotNull);
        });
        Comprobar.Test("elige la fogata más cercana; prender otra habilita ahí", () =>
        {
            var far = here + Vector3.Create(100.0, 0.0, 0.0);
            var near = here + Vector3.Create(0.0, 0.0, 30.0);
            var closer = here + Vector3.Create(10.0, 0.0, 0.0);
            Comprobar.Expect(BuildFire.Nearest(DartList<Vector3>.Of(new Vector3[] { far }), here), Comprobar.IsNull);
            Comprobar.Expect(BuildFire.Nearest(DartList<Vector3>.Of(new Vector3[] { far, near }), here), near);
            Comprobar.Expect(BuildFire.Nearest(DartList<Vector3>.Of(new Vector3[] { far, near, closer }), here), closer);
            // Lejos de todo, una fogata nueva junto al viajero.
            var elsewhere = here + Vector3.Create(500.0, 0.0, 0.0);
            Comprobar.Expect(BuildFire.Nearest(DartList<Vector3>.Of(new Vector3[] { far, near }), elsewhere), Comprobar.IsNull);
            Comprobar.Expect(BuildFire.Nearest(DartList<Vector3>.Of(new Vector3[] { far, near, elsewhere + Vector3.Create(2.0, 0.0, 0.0) }), elsewhere), Comprobar.IsNotNull);
        });
        Comprobar.Test("la cámara libre no sale de la esfera", () =>
        {
            var fire = here + Vector3.Create(5.0, 0.0, 0.0);
            var inside = here + Vector3.Create(10.0, 10.0, 0.0);
            Comprobar.Expect(BuildFire.ClampToSphere(fire, inside), inside);
            var @out = fire + Vector3.Create(0.0, 60.0, 80.0);
            // a 100 u
            var c = BuildFire.ClampToSphere(fire, @out);
            Comprobar.Expect(c.DistanceTo(fire), Comprobar.CloseTo(40L, 1e-2));
            // float32 a 12 500 u
            // Sigue en la misma dirección desde la fogata.
            var dir = (c - fire);
            dir.Normalize();
            Comprobar.Expect(dir.Dot(D.Also((@out - fire), o1_ => { o1_.Normalize(); })), Comprobar.CloseTo(1L, 1e-6));
        });
    }
}
