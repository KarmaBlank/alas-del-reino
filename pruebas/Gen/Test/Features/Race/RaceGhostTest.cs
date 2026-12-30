// Traducido de test/features/race/race_ghost_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Race;

public static partial class RaceGhostTestLib
{

    public static void MainOf()
    {
        Comprobar.Test("el fantasma graba cada 0,1 s e interpola", () =>
        {
            var g = new RaceGhost();
            Comprobar.Expect(g.Sample(0.0), Comprobar.IsNull);
            for (double t = 0.0; t <= 1.0001; t += 0.05)
            {
                g.Record(t, Vector3.Create(t * 10L, 0.0, 0.0), Vector3.Create(1.0, 0.0, 0.0));
            }
            Comprobar.Expect(g.Duration, Comprobar.CloseTo(1.0, 0.11));
            (Vector3 At, Vector3 Forward) s = g.Sample(0.45).Value;
            Comprobar.Expect(s.At.X, Comprobar.CloseTo(4.5, 0.6));
            Comprobar.Expect(s.Forward.Length, Comprobar.CloseTo(1L, 1e-6));
            // Fuera del rango se queda en los extremos.
            Comprobar.Expect(g.Sample(-1.0).Value.At.X, Comprobar.CloseTo(0L, 1e-6));
            Comprobar.Expect(g.Sample(99.0).Value.At.X, Comprobar.CloseTo(g.Sample(g.Duration).Value.At.X, 1e-6));
        });
        Comprobar.Test("un cuadro largo no deja huecos", () =>
        {
            var g = new RaceGhost();
            g.Record(0.0, new Vector3(default(Vector3.CtorZero)), Vector3.Create(0.0, 0.0, 1.0));
            g.Record(0.55, Vector3.Create(5.0, 0.0, 0.0), Vector3.Create(0.0, 0.0, 1.0));
            Comprobar.Expect(g.Duration, Comprobar.CloseTo(0.5, 1e-9));
        });
    }
}
