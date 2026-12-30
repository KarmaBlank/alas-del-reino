// Traducido de test/features/liquid/pour_arc_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Liquid;

public static partial class PourArcTestLib
{

    public static void MainOf()
    {
        var up = Vector3.Create(0.0, 1.0, 0.0);
        var mouth = Vector3.Create(0.0, 1.2, 0.0);
        var land = Vector3.Create(0.0, 0.0, 1.5);
        Comprobar.Test("el chorro va de la boca al suelo y cae cada vez más parado", () =>
        {
            Comprobar.Expect(PourArc.Point(mouth, land, up, 0.0), mouth);
            Comprobar.Expect(PourArc.Point(mouth, land, up, 1.0).DistanceTo(land), Comprobar.LessThan(1e-9));
            // Al salir avanza más de lo que cae; al llegar cae más de lo que avanza.
            var a = PourArc.Point(mouth, land, up, 0.1) - mouth;
            var b = land - PourArc.Point(mouth, land, up, 0.9);
            Comprobar.Expect(System.Math.Abs(a.Z), Comprobar.GreaterThan(-a.Y));
            Comprobar.Expect(-b.Y, Comprobar.GreaterThan(System.Math.Abs(b.Z)));
        });
        Comprobar.Test("sale, cae entero y se corta por arriba", () =>
        {
            double fall = PourArc.FallTime(1.2);
            Comprobar.Expect(fall, Comprobar.InInclusiveRange(0.12, 0.6));
            // Antes de salir: nada.
            var (tail, head) = PourArc.Span(0.05, fall);
            Comprobar.Expect(head, 0L);
            // Saliendo: la punta baja, la cola sigue en la boca.
            _ = (tail, head) = PourArc.Span(PourArc.Delay + (fall / 2L), fall);
            Comprobar.Expect(tail, 0L);
            Comprobar.Expect(head, Comprobar.CloseTo(0.5, 1e-9));
            // Tocó el suelo: el chorro entero.
            _ = (tail, head) = PourArc.Span(PourArc.LandAt(fall) + 0.05, fall);
            Comprobar.Expect((tail, head), (0.0, 1.0));
            // Al final la cola también llegó.
            _ = (tail, head) = PourArc.Span(PourArc.EndAt(fall), fall);
            Comprobar.Expect(tail, Comprobar.CloseTo(1L, 1e-9));
            // En las fotos queda entero.
            _ = (tail, head) = PourArc.Span(PourArc.HeldAt(fall), fall);
            Comprobar.Expect((tail, head), (0.0, 1.0));
        });
        Comprobar.Test("moja recién cuando llega: de más alto tarda más", () =>
        {
            Comprobar.Expect(PourArc.FallTime(2.0), Comprobar.GreaterThan(PourArc.FallTime(0.5)));
            Comprobar.Expect(PourArc.LandAt(PourArc.FallTime(1.0)), Comprobar.GreaterThan(PourArc.Delay));
        });
        Comprobar.Test("grosor: el de la boca arriba y se afina abajo", () =>
        {
            Comprobar.Expect(PourArc.Radius(0.0, 0.04), Comprobar.CloseTo(0.028, 1e-9));
            Comprobar.Expect(PourArc.Radius(1.0, 0.04), PourArc.LandRadius);
            // En 1.ª persona la boca es chica (pegada al ojo): el chorro también.
            Comprobar.Expect(PourArc.Radius(0.0, 0.004), Comprobar.LessThan(0.01));
        });
    }
}
