// Traducido de test/features/resources/tool_blade_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Resources;

public static partial class ToolBladeTestLib
{

    /// <summary>
    /// `recursos.md` §5.14, `combate.md` §19: la hoja del hacha es un volumen
    /// que sigue el barrido de la animación y pega solo donde toca.
    /// </summary>
    public static void MainOf()
    {
        // Pies en el origen, mirando a +z; la derecha del viajero es +x
        // (arriba × adelante, como la cámara).
        var center = Vector3.Create(0.0, TravelerBody.FeetBelowCenter, 0.0);
        var up = Vector3.Create(0.0, 1.0, 0.0);
        var forward = Vector3.Create(0.0, 0.0, 1.0);
        ChopBlade blade(double height)
        {
            return new ChopBlade(center: center, up: up, forward: forward, height: height);
        }
        (Vector3 A, Vector3 B, double Radius) trunk(double x, double z, double r = 0.06)
        {
            return (A: Vector3.Create(x, 0.0, z), B: Vector3.Create(x, 3.0, z), Radius: r);
        }
        double from = ChopSwing.SweepAt(ChopSwing.CutFrom);
        double to = ChopSwing.SweepAt(ChopSwing.CutTo);
        Comprobar.Test("el barrido del tajo va de atrás a la derecha a la izquierda", () =>
        {
            Comprobar.Expect(from, Comprobar.GreaterThan(1L));
            Comprobar.Expect(to, Comprobar.LessThan(-0.5));
            var (a, b) = blade(0.3).Segment(0.0);
            Comprobar.Expect(a.Z, Comprobar.CloseTo(ChopBlade.Inner, 1e-6));
            Comprobar.Expect(b.Z, Comprobar.CloseTo(ChopBlade.Outer, 1e-6));
            Comprobar.Expect(a.Y, Comprobar.CloseTo(0.3, 1e-6), reason: "a la altura de la hoja");
            // Con barrido + la hoja está a la derecha (+x).
            Comprobar.Expect(blade(0.3).Segment(0.5).Item2.X, Comprobar.GreaterThan(0L));
        });
        Comprobar.Test("pega en el tronco del frente, a la altura y del lado del filo", () =>
        {
            var h = blade(0.35).SweepTo(from, to, trunk(0.0, 0.55));
            // A la altura de la hoja sobre la base.
            Comprobar.Expect(h.Along, Comprobar.CloseTo(0.35, 1e-6));
            // La hoja viene de la derecha: entra por el lado derecho (+x) del
            // tronco, no por el que mira al viajero.
            var side = h.Point - Vector3.Create(0.0, h.Point.Y, 0.55);
            Comprobar.Expect(side.X, Comprobar.GreaterThan(0L));
            Comprobar.Expect(side.Length, Comprobar.CloseTo(0.06, 1e-3));
            // Toca antes de llegar al frente (barrido > 0).
            Comprobar.Expect(h.Sweep, Comprobar.GreaterThan(0L));
        });
        Comprobar.Test("la altura de la hoja decide la de la muesca", () =>
        {
            var low = blade(0.08).SweepTo(from, to, trunk(0.0, 0.5));
            var high = blade(0.5).SweepTo(from, to, trunk(0.0, 0.5));
            Comprobar.Expect(low.Along, Comprobar.CloseTo(0.08, 1e-6));
            Comprobar.Expect(high.Along, Comprobar.CloseTo(0.5, 1e-6));
        });
        Comprobar.Test("lejos, detrás o por debajo de la hoja no pega", () =>
        {
            Comprobar.Expect(blade(0.3).SweepTo(from, to, trunk(0.0, 0.95)), Comprobar.IsNull, reason: "fuera del alcance del filo");
            Comprobar.Expect(blade(0.3).SweepTo(from, to, trunk(-0.2, -0.5)), Comprobar.IsNull, reason: "detrás");
            // Una mata de 0,15 u con la hoja a 0,3 u: pasa por encima.
            (Vector3 A, Vector3 B, double Radius) grass = (A: Vector3.Create(0.0, 0.0, 0.5), B: Vector3.Create(0.0, 0.15, 0.5), Radius: 0.08);
            Comprobar.Expect(blade(0.3).SweepTo(from, to, grass), Comprobar.IsNull);
            Comprobar.Expect(blade(0.1).SweepTo(from, to, grass), Comprobar.IsNotNull);
        });
        Comprobar.Test("un tajo rápido no atraviesa un tronco fino (barrido entre pasos)", () =>
        {
            // Todo el tajo en un solo paso: de +70° a −70°. Un tronco fino
            // (radio 0,02) a la izquierda del frente.
            (Vector3 A, Vector3 B, double Radius) thin = trunk(-0.2, 0.55, r: 0.02);
            var b = blade(0.3);
            var swept = b.SweepTo(from, to, thin);
            Comprobar.Expect(swept, Comprobar.IsNotNull);
            // Mirando solo el comienzo y el final del paso, no lo vería.
            Comprobar.Expect(b.SweepTo(from, from, thin), Comprobar.IsNull);
            Comprobar.Expect(b.SweepTo(to, to, thin), Comprobar.IsNull);
        });
        Comprobar.Test("de dos troncos, pega primero en el que la hoja encuentra antes", () =>
        {
            var b = blade(0.3);
            var right = b.SweepTo(from, to, trunk(0.35, 0.45));
            var left = b.SweepTo(from, to, trunk(-0.35, 0.45));
            Comprobar.Expect(right.K, Comprobar.LessThan(left.K));
        });
        Comprobar.Test("la animación se queda donde tocó la hoja y rebota desde ahí", () =>
        {
            var p = new ChopPose();
            // Sin decir cuándo, como antes: en el impacto, al frente.
            ChopSwing.Pose(ChopSwing.ImpactAt, true, p);
            Comprobar.Expect(p.Sweep, Comprobar.CloseTo(0L, 1e-6));
            // Tocó antes (a la derecha): en ese instante, el barrido de entonces.
            const double at = 0.31;
            ChopSwing.Pose(at, true, p, hitAt: at);
            Comprobar.Expect(p.Sweep, Comprobar.CloseTo(ChopSwing.SweepAt(at), 1e-9));
            Comprobar.Expect(p.Sweep, Comprobar.GreaterThan(0L));
            // Y no sigue de largo.
            ChopSwing.Pose(at + 0.03, true, p, hitAt: at);
            Comprobar.Expect(p.Sweep, Comprobar.GreaterThan(ChopSwing.SweepAt(at + 0.03)));
        });
        Comprobar.Test("segmentos: puntos más cercanos", () =>
        {
            var (p, q, along) = ChopBlade.ClosestSegments(Vector3.Create(-1.0, 1.0, 0.0), Vector3.Create(1.0, 1.0, 0.0), Vector3.Create(0.0, 0.0, -1.0), Vector3.Create(0.0, 0.0, 1.0));
            Comprobar.Expect(p.DistanceTo(Vector3.Create(0.0, 1.0, 0.0)), Comprobar.LessThan(1e-6));
            Comprobar.Expect(q.DistanceTo(Vector3.Create(0.0, 0.0, 0.0)), Comprobar.LessThan(1e-6));
            Comprobar.Expect(along, Comprobar.CloseTo(1L, 1e-6));
        });
    }
}
