#nullable disable
namespace Worldloom.Test;

using Worldloom.Features.Vegetation.Presentation;

/// <summary>La malla del pasto según lo tupido del suelo (`rendimiento.md` §10.23).</summary>
public static class PastoPorDensidadTestLib
{
    public static void MainOf()
    {
        // La placa deja crecer la mata si su tirada no pasa la densidad, y la
        // malla número t trae las tiradas de hasta (Thins - t) / Thins.
        Comprobar.Test("la malla elegida trae todas las matas que ahí crecen", () =>
        {
            for (var d = 0.0; d <= 0.996; d += 0.001)
            {
                var t = GrassRingComponent.ThinFor((float)d);
                Comprobar.Expect((GrassRingComponent.Thins - t) / (double)GrassRingComponent.Thins >= d - 1e-6, true);
            }
        });
        Comprobar.Test("en el bosque (densidad 0,3) sobra más de la mitad de la malla", () =>
        {
            Comprobar.Expect(GrassRingComponent.ThinFor(0.3) >= GrassRingComponent.Thins / 2, true);
            Comprobar.Expect(GrassRingComponent.ThinFor(0.996), 0);
        });
    }
}
