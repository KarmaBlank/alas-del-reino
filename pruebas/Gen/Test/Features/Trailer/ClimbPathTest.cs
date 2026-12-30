// Traducido de test/features/trailer/climb_path_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Trailer;

public static partial class ClimbPathTestLib
{

    // La subida del tráiler v2 (`trailer.md` §3): tierra adentro, por las
    // nubes, y en la cima mirando de vuelta al lago.
    public static void MainOf()
    {
        const double radius = 12500.0;
        var up = Vector3.Create(0.0, 1.0, 0.0);
        var start = up * (radius + 2L);
        var look = Vector3.Create(1.0, 0.0, 0.0);
        // el lago
        var cloudAt = Vector3.Create(-80.0, 0.0, 40.0);
        // una nube tierra adentro
        double low(Vector3 p, double t)
        {
            double h = p.Length - radius;
            if (h < 50L || h > 170L)
            {
                return 0.0;
            }
            var flat = (p.Normalized() * radius) - (up * radius);
            return (flat.DistanceTo(cloudAt) < 60L) ? 1.0 : 0.0;
        }
        Comprobar.Test("cruza la nube, sube a la cima y vuelve mirando al lago", () =>
        {
            (double Below, double Clouds, ClimbPath Path) r = ClimbPath.Plan(start: start, away: -look, sunFlat: -look, radius: radius, seconds: 11.0, low: low, high: (Vector3 _1, double _2) => 0.0);
            var path = r.Path;
            Comprobar.Expect(r.Clouds, Comprobar.GreaterThan(0L));
            Comprobar.Expect(path.Altitude(0.0), Comprobar.CloseTo(2L, 1e-6));
            Comprobar.Expect(path.Altitude(1.0), TrailerPlan.ReleaseAboveSea);
            // Sale tierra adentro…
            Comprobar.Expect(path.Heading(0.05).Dot(-look), Comprobar.GreaterThan(0.3));
            // …y en la cima va de vuelta hacia el lago.
            Comprobar.Expect(path.Heading(0.99).Dot(look), Comprobar.GreaterThan(0.3));
            // Sin saltos: menos de 2,5 u por cuadro a 60 FPS.
            var prev = path.At(0.0);
            for (long i = 1; i <= 660; i++)
            {
                var p = path.At((double)i / 660);
                Comprobar.Expect(p.DistanceTo(prev), Comprobar.LessThan(2.5));
                prev = p;
            }
        });
    }
}
