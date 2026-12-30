// Traducido de test/features/wildlife/fauna_tamanos_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Wildlife;

public static partial class FaunaTamanosTestLib
{

    /// <summary>
    /// Metros a la cruz de [d] (lo alto del lomo sobre el suelo), a tamaño 1,
    /// junto al viajero dibujado (~0,27 u del modelo × [TravelerBody.scale]
    /// = 1,75 m).
    /// </summary>
    public static double _withers(AnimalDef d)
    {
        const double metre = 0.27771428571428575;
        double top = 0.0;
        double bottom = 0.0;
        foreach (var p in AnimalRig.Parts[d.Kind])
        {
            if (p.Role == PartRole.Body)
            {
                top = DartList<double>.Of(new double[] { top, p.Py + p.Oy + p.Ry }).Reduce((double a, double b) => (a > b) ? a : b);
            }
            if ((p.Role == PartRole.Leg) || (p.Role == PartRole.LegSide))
            {
                double b = p.Py + p.Oy - p.Ry;
                if (b < bottom)
                {
                    bottom = b;
                }
            }
        }
        return ((top - bottom) * d.Length) / metre;
    }

    public static void MainOf()
    {
        Comprobar.Group("tamaños junto al viajero (fauna_por_planeta.md §8.2)", () =>
        {
            Comprobar.Test("ciervo ~1,45 m a la cruz", () =>
            {
                Comprobar.Expect(FaunaTamanosTestLib._withers(Animals.Deer), Comprobar.CloseTo(1.45, 0.1));
            });
            Comprobar.Test("uro, oveja y cerdo, en escala de cuento (§8.7)", () =>
            {
                Comprobar.Expect(FaunaTamanosTestLib._withers(Animals.Aurochs), Comprobar.CloseTo(1.95, 0.15));
                Comprobar.Expect(FaunaTamanosTestLib._withers(Animals.Sheep), Comprobar.CloseTo(1.0, 0.1));
                Comprobar.Expect(FaunaTamanosTestLib._withers(Animals.Pig), Comprobar.CloseTo(1.0, 0.1));
                // El uro, el más alto; la oveja y el cerdo, más bajos que el ciervo.
                Comprobar.Expect(FaunaTamanosTestLib._withers(Animals.Aurochs), Comprobar.GreaterThan(FaunaTamanosTestLib._withers(Animals.Deer)));
                Comprobar.Expect(FaunaTamanosTestLib._withers(Animals.Sheep), Comprobar.LessThan(FaunaTamanosTestLib._withers(Animals.Deer)));
            });
        });
    }
}
