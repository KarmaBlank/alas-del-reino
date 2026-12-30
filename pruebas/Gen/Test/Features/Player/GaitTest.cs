// Traducido de test/features/player/gait_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Player;

public static partial class GaitTestLib
{

    /// <summary>Correr no es caminar rápido (`flight.md`, `audio.md` §10.2).</summary>
    public static void MainOf()
    {
        Comprobar.Test("al doble de rapidez, la cadencia sube solo 20–30 %", () =>
        {
            double walk = GaitOfGait.Cycles(2.2);
            double twice = GaitOfGait.Cycles(4.4);
            Comprobar.Expect(twice / walk, Comprobar.InInclusiveRange(1.2, 1.3));
        });
        Comprobar.Test("correr (4,2) da menos de 4,5 pasos por segundo", () => { Comprobar.Expect(2L * GaitOfGait.Cycles(4.2), Comprobar.LessThan(4.5)); });
        Comprobar.Test("la rapidez sale de la zancada: el paso corriendo es ≥ 1,5 × más largo", () =>
        {
            Comprobar.Expect(GaitOfGait.StepLength(4.2) / GaitOfGait.StepLength(2.2), Comprobar.GreaterThan(1.5));
            Comprobar.Expect(GaitOfGait.Swing(4.2), Comprobar.GreaterThan(GaitOfGait.Swing(2.2) * 1.5));
            Comprobar.Expect(GaitOfGait.Swing(2.2), Comprobar.CloseTo(0.45, 1e-9));
        });
        Comprobar.Test("caminando no cambia y la curva es continua", () =>
        {
            Comprobar.Expect(GaitOfGait.Cycles(2.0), Comprobar.CloseTo(1.6, 1e-9));
            Comprobar.Expect(GaitOfGait.Cycles(2.2001), Comprobar.CloseTo(GaitOfGait.Cycles(2.2), 1e-3));
            for (double v = 0.0; v < 8L; v += 0.1)
            {
                Comprobar.Expect(GaitOfGait.Cycles(v + 0.1), Comprobar.GreaterThan(GaitOfGait.Cycles(v)));
            }
        });
        Comprobar.Test("las pisadas siguen la misma cadencia que el dibujo", () =>
        {
            foreach (double v in DartList<double>.Of(new double[] { 1.0, 2.2, 4.2, 6.0 }))
            {
                Comprobar.Expect(SfxRules.TravelerCycles(v), GaitOfGait.Cycles(v));
            }
        });
        Comprobar.Test("corriendo hay fase en el aire; caminando no", () =>
        {
            Comprobar.Expect(GaitOfGait.Flight(2.0), 0L);
            Comprobar.Expect(GaitOfGait.Flight(4.2), Comprobar.GreaterThan(0.2));
        });
    }
}
