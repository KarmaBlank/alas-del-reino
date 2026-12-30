// Traducido de test/features/colossi/titan_sun_shadow_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Colossi;

public static partial class TitanSunShadowTestLib
{
    public const double _r = 12500.0;

    public static double _flat(Vector3 _)
    {
        return TitanSunShadowTestLib._r;
    }

    /// <summary>
    /// `colosales.md` §12.3 (dueño, 2026-12-18: «el titán no genera sombra…
    /// deja pasar el sol»): la mancha va donde el sol proyecta el cuerpo, y
    /// quien ve el sol detrás del titán queda en su sombra.
    /// </summary>
    public static void MainOf()
    {
        var up = Vector3.Create(0.0, 1.0, 0.0);
        // El de cielo: 450 u sobre el suelo.
        var body = up * (TitanSunShadowTestLib._r + 450L);
        const double radius = 500.0;
        var forward = Vector3.Create(0.0, 0.0, 1.0);
        // El sol a [deg] grados sobre el horizonte, del lado +x.
        Vector3 sun(double deg)
        {
            double a = (deg * System.Math.PI) / 180L;
            return Vector3.Create(System.Math.Cos(a), System.Math.Sin(a), 0.0);
        }
        Comprobar.Test("con el sol a 50° la mancha cae ~380 u del lado opuesto al sol", () =>
        {
            var g = TitanSunShadow.GroundPoint(body, sun(50.0), TitanSunShadowTestLib._flat);
            var shift = ((g * TitanSunShadowTestLib._r) - (up * TitanSunShadowTestLib._r));
            D.Print(($"corrimiento: {D.ToStringAsFixed(shift.Length, 0L)} u, " + $"x {D.ToStringAsFixed(shift.X, 0L)}"));
            Comprobar.Expect(shift.Length, Comprobar.CloseTo(450L / System.Math.Tan((50L * System.Math.PI) / 180L), 3L));
            Comprobar.Expect(shift.X, Comprobar.LessThan(0L));
        });
        Comprobar.Test("con el sol en lo alto, justo debajo", () =>
        {
            var g = TitanSunShadow.GroundPoint(body, up, TitanSunShadowTestLib._flat);
            Comprobar.Expect(g.AngleTo(up) * TitanSunShadowTestLib._r, Comprobar.LessThan(0.01));
        });
        Comprobar.Test("con el sol bajo, el corrimiento se topa y la mancha se funde", () =>
        {
            var g = TitanSunShadow.GroundPoint(body, sun(2.0), TitanSunShadowTestLib._flat);
            Comprobar.Expect(g.AngleTo(up) * TitanSunShadowTestLib._r, Comprobar.CloseTo(450L * TitanSunShadow.MaxShift, 20L));
            Comprobar.Expect(TitanSunShadow.SunFade(System.Math.Sin((2L * System.Math.PI) / 180L)), 0L);
            Comprobar.Expect(TitanSunShadow.SunFade(System.Math.Sin((30L * System.Math.PI) / 180L)), 1L);
            // De noche: debajo (y sin fuerza).
            var night = TitanSunShadow.GroundPoint(body, -up, TitanSunShadowTestLib._flat);
            Comprobar.Expect(night.AngleTo(up), Comprobar.LessThan(1e-9));
        });
        Comprobar.Test("quien ve el sol detrás del cuerpo está en la sombra; antes no", () =>
        {
            foreach (double deg in DartList<double>.Of(new double[] { 35.0, 50.0, 70.0 }))
            {
                var s = sun(deg);
                // El viajero en el suelo, mirando al sol a través del centro del
                // cuerpo: donde el rayo del sol por el centro toca el suelo.
                var g = TitanSunShadow.GroundPoint(body, s, TitanSunShadowTestLib._flat);
                var me = g * (TitanSunShadowTestLib._r + 1.8);
                // El rayo de la cámara al sol pasa por el cuerpo.
                var toBody = (body - me).Normalized();
                Comprobar.Expect(toBody.AngleTo(s), Comprobar.LessThan(0.02));
                double now = TitanSunShadow.Amount(me, g, radius, forward, 1.0);
                // Antes: justo debajo y con el perfil viejo, `(1 − ρ²)^1,25`.
                var n = me.Normalized();
                var t = (n - (up * n.Dot(up))) * me.Length;
                double x = t.Dot(up.Cross(forward)) / radius;
                double z = t.Dot(forward) / (radius * 1.25);
                double q = System.Math.Max(1.0 - (x * x + z * z), 0.0);
                double before = q * System.Math.Sqrt(System.Math.Sqrt(q));
                D.Print(($"sol a {D.ToStringAsFixed(deg, 0L)}°: sombra en el viajero " + $"ahora {D.ToStringAsFixed(now, 2L)}, antes {D.ToStringAsFixed(before, 2L)}"));
                Comprobar.Expect(now, Comprobar.CloseTo(1L, 1e-6));
                if (deg <= 50L)
                {
                    Comprobar.Expect(before, Comprobar.LessThan(0.5));
                }
            }
        });
        Comprobar.Test("núcleo lleno hasta el 80 % del radio y borde suave", () =>
        {
            Vector3 at(double f)
            {
                return Vector3.Create(System.Math.Sin((f * radius) / TitanSunShadowTestLib._r), System.Math.Cos((f * radius) / TitanSunShadowTestLib._r), 0.0) * TitanSunShadowTestLib._r;
            }
            Comprobar.Expect(TitanSunShadow.Amount(at(0.5), up, radius, forward, 1.0), 1L);
            Comprobar.Expect(TitanSunShadow.Amount(at(0.79), up, radius, forward, 1.0), Comprobar.CloseTo(1L, 0.02));
            double edge = TitanSunShadow.Amount(at(0.9), up, radius, forward, 1.0);
            Comprobar.Expect(edge, Comprobar.InInclusiveRange(0.2, 0.8));
            Comprobar.Expect(TitanSunShadow.Amount(at(1.01), up, radius, forward, 1.0), 0L);
        });
        Comprobar.Test("la elipse es la de los .fmat: 1 en el centro, 0 en el borde", () =>
        {
            var at = up * TitanSunShadowTestLib._r;
            Comprobar.Expect(TitanSunShadow.Amount(at, up, radius, forward, 1.0), 1L);
            var side = Vector3.Create(System.Math.Sin(radius / TitanSunShadowTestLib._r), System.Math.Cos(radius / TitanSunShadowTestLib._r), 0.0);
            Comprobar.Expect(TitanSunShadow.Amount(side * TitanSunShadowTestLib._r, up, radius, forward, 1.0), Comprobar.LessThan(1e-3));
            var @long = Vector3.Create(0.0, System.Math.Cos(radius / TitanSunShadowTestLib._r), System.Math.Sin(radius / TitanSunShadowTestLib._r));
            Comprobar.Expect(TitanSunShadow.Amount(@long * TitanSunShadowTestLib._r, up, radius, forward, 1.0), Comprobar.GreaterThan(0.2));
        });
    }
}
