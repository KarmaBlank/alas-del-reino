// Traducido de test/features/digging/lluvia_cueva_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Digging;

public static partial class LluviaCuevaTestLib
{

    /// <summary>
    /// En una caverna de ruido (sin nada picado) no llueve adentro
    /// (`cuevas_v2.md` §6, `clima.md` §10.11).
    /// </summary>
    public static void MainOf()
    {
        const double radius = 12500.0;
        var frame = new BaseFrame(Vector3.Create(radius, 0.0, 0.0), Vector3.Create(1.0, 0.0, 0.0));
        Vector3 at(double x, double z, double h)
        {
            return frame.ToWorld(x, z, h);
        }
        // El suelo natural, parejo a 0 u; la caverna, a 40 u bajo él.
        double ground = at(0.0, 0.0, 0.0).Length;
        RainShelter shelterFor(Vector3 camera)
        {
            double? roof(Vector3 d)
            {
                return DigController.RainRoofFor(hasOps: false, ground: ground, camera: camera.Length, surface: () => Comprobar.Fail("sin picado no se busca la superficie"));
            }
            var o1_ = new RainShelter();
            o1_.Build(camera, roof);
            return o1_;
        }
        Comprobar.Test("dentro de una caverna sin picar, sin gotas", () =>
        {
            var cam = at(0.0, 0.0, -40.0);
            var s = shelterFor(cam);
            // En la caja de gotas (±3,5 u alrededor de la cámara).
            foreach (var p in DartList<Vector3>.Of(new Vector3[] { at(0.0, 0.0, -41.0), at(3.0, -2.0, -39.0), at(-2.5, 3.0, -40.5) }))
            {
                Comprobar.Expect(s.OpenAt(p), Comprobar.LessThan(0.01));
            }
        });
        Comprobar.Test("al aire libre, el suelo natural no tapa", () =>
        {
            var cam = at(0.0, 0.0, 1.6);
            var s = shelterFor(cam);
            Comprobar.Expect(s.OpenAt(at(2.0, 1.0, 0.5)), Comprobar.GreaterThan(0.99));
            Comprobar.Expect(DigController.RainRoofFor(hasOps: false, ground: ground, camera: ground - 1L, surface: () => 0.0), Comprobar.IsNull);
        });
        Comprobar.Test("con lo picado, manda la superficie de arriba", () =>
        {
            Comprobar.Expect(DigController.RainRoofFor(hasOps: true, ground: ground, camera: ground + 5L, surface: () => ground - 3L), ground - 3L);
        });
    }
}
