#nullable disable
namespace Worldloom.Test.Features.Player;

/// <summary>El cuerpo en 1.ª persona (`primera_persona_v2.md` §3).</summary>
public static class CuerpoPropioTestLib
{
    const double G = System.Math.PI / 180;

    public static void MainOf()
    {
        Comprobar.Test("quieto, hasta 50° gira solo la cabeza; más allá da el paso hasta alcanzarla", () =>
        {
            var b = new OwnBody();
            Comprobar.Expect(b.Heading(0, 45 * G, null), Comprobar.CloseTo(0, 1e-9));
            Comprobar.Expect(b.Heading(0, 55 * G, null), Comprobar.CloseTo(55 * G, 1e-9));
            Comprobar.Expect(b.Stepping, true);
            Comprobar.Expect(b.Heading(40 * G, 55 * G, null), Comprobar.CloseTo(55 * G, 1e-9));
            Comprobar.Expect(b.Heading(53 * G, 55 * G, null), Comprobar.CloseTo(53 * G, 1e-9));
            Comprobar.Expect(b.Stepping, false);
        });
        Comprobar.Test("montado, mirando atrás el cuerpo queda derecho y detrás de la vista", () =>
        {
            Comprobar.Expect(OwnBody.LookingBack(40 * G), Comprobar.CloseTo(0, 1e-9));
            Comprobar.Expect(OwnBody.LookingBack(-110 * G), Comprobar.CloseTo(1, 1e-9));
            Comprobar.Expect(OwnBody.LookingBack(70 * G), Comprobar.InInclusiveRange(0.2, 0.8));
        });
        Comprobar.Test("mirándose los pies el cuerpo se alinea antes", () =>
        {
            var b = new OwnBody();
            Comprobar.Expect(b.Heading(0, 30 * G, null, 0.9), Comprobar.CloseTo(30 * G, 1e-9));
            Comprobar.Expect(OwnBody.Limit(0), Comprobar.CloseTo(OwnBody.HeadTurn, 1e-9));
        });
        Comprobar.Test("caminando de lado se tuerce hasta 50°; hacia atrás, mira al frente y va al revés", () =>
        {
            var b = new OwnBody();
            Comprobar.Expect(b.Heading(0, 0, 90 * G), Comprobar.CloseTo(50 * G, 1e-9));
            Comprobar.Expect(b.Back, false);
            Comprobar.Expect(b.Heading(0, 0, 180 * G), Comprobar.CloseTo(0, 1e-9));
            Comprobar.Expect(b.Back, true);
            Comprobar.Expect(System.Math.Abs(b.Heading(0, 0, 135 * G)), Comprobar.CloseTo(45 * G, 1e-9));
        });
        Comprobar.Test("el codo queda del lado del polo y el antebrazo no se estira", () =>
        {
            foreach (var far in new[] { 0.05, 0.15, 0.4 })
            {
                var s = Vector3.Create(0.07, -0.09, 0); var w = s + Vector3.Create(0, 0, far);
                var e = OwnBody.Elbow(s, w, Vector3.Create(0.5, -1, 0), 0.08);
                // De cerca, los dos huesos iguales; de lejos, el antebrazo llega a su tope.
                if (far < 0.16) Comprobar.Expect(e.DistanceTo(s), Comprobar.CloseTo(e.DistanceTo(w), 1e-6));
                else Comprobar.Expect(e.DistanceTo(w), Comprobar.CloseTo(0.08 * OwnBody.MostForearm, 1e-6));
                Comprobar.Expect(e.Y < s.Y, true);
                Comprobar.Expect(e.DistanceTo(s) >= 0.08 - 1e-6, true);
            }
        });
    }
}
