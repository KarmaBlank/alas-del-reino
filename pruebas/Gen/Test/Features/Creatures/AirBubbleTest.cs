// Traducido de test/features/creatures/air_bubble_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Creatures;

public static partial class AirBubbleTestLib
{

    /// <summary>Burbuja de aire al bucear montado (`criaturas.md` §18.6).</summary>
    public static void MainOf()
    {
        // Una columna de 3 eslabones a lo largo de x; el jinete encima.
        double[] pos = DartTyped.Float64ListFromList(DartList<double>.Of(new double[] { 0.0, 0.0, 0.0, 1.0, 0.0, 0.0, 2.0, 0.0, 0.0 }));
        double[] radii = DartTyped.Float64ListFromList(DartList<double>.Of(new double[] { 0.3, 0.4, 0.2 }));
        var rider = Vector3.Create(1.0, 0.6, 0.0);
        Comprobar.Test("envuelve toda la columna y al jinete, con holgura", () =>
        {
            var (c, r) = AirBubble.Enclose(pos, radii, rider);
            for (long i = 0; i < 3; i++)
            {
                var p = Vector3.Create(pos[i * 3], pos[i * 3 + 1], pos[i * 3 + 2]);
                Comprobar.Expect(p.DistanceTo(c) + radii[i], Comprobar.LessThanOrEqualTo(r - AirBubble.Margin + 1e-9));
            }
            Comprobar.Expect(rider.DistanceTo(c) + AirBubble.RiderReach, Comprobar.LessThanOrEqualTo(r - AirBubble.Margin + 1e-9));
            // Ajustada: no mucho más grande que lo que envuelve (2,5 u de largo).
            Comprobar.Expect(r, Comprobar.LessThan(2.0));
        });
        Comprobar.Test("entra y sale con un fundido de 0,6 s", () =>
        {
            var b = new AirBubble();
            var (c, r) = AirBubble.Enclose(pos, radii, rider);
            Comprobar.Expect(b.Visible, Comprobar.IsFalse);
            b.Step(0.3, on: true, wantCenter: c, wantRadius: r);
            Comprobar.Expect(b.Fade, Comprobar.CloseTo(0.5, 1e-9));
            // Aparece ya del tamaño justo.
            Comprobar.Expect(b.Radius, r);
            b.Step(0.3, on: true, wantCenter: c, wantRadius: r);
            Comprobar.Expect(b.Fade, 1L);
            b.Step(0.3, on: false, wantCenter: c, wantRadius: r);
            Comprobar.Expect(b.Fade, Comprobar.CloseTo(0.5, 1e-9));
            b.Step(0.6, on: false, wantCenter: c, wantRadius: r);
            Comprobar.Expect(b.Visible, Comprobar.IsFalse);
        });
        Comprobar.Test("el radio se acomoda sin saltos", () =>
        {
            var b = new AirBubble();
            b.Step(1.0, on: true, wantCenter: new Vector3(default(Vector3.CtorZero)), wantRadius: 2.0);
            b.Step((double)1L / 60L, on: true, wantCenter: new Vector3(default(Vector3.CtorZero)), wantRadius: 3.0);
            Comprobar.Expect(b.Radius, Comprobar.GreaterThan(2L));
            Comprobar.Expect(b.Radius, Comprobar.LessThan(2.3));
            for (long i = 0; i < 60; i++)
            {
                b.Step((double)1L / 60L, on: true, wantCenter: new Vector3(default(Vector3.CtorZero)), wantRadius: 3.0);
            }
            Comprobar.Expect(b.Radius, Comprobar.CloseTo(3L, 0.01));
        });
    }
}
