// Traducido de test/features/fishing/cast_guide_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Fishing;

public static partial class CastGuideTestLib
{

    /// <summary>Apuntar el lance y sus avisos (`pesca_y_cocina.md` §4.2.6).</summary>
    public static void MainOf()
    {
        var up = Vector3.Create(0.0, 1.0, 0.0);
        Comprobar.Test("el lance sale hacia la cámara aplanada, no hacia el cuerpo", () =>
        {
            var @out = new Vector3(default(Vector3.CtorZero));
            // La cámara mira a la derecha y un poco abajo; el cuerpo, adelante.
            CastGuide.Direction(Vector3.Create(1.0, -0.4, 0.0).Normalized(), Vector3.Create(0.0, 0.0, 1.0), up, @out);
            Comprobar.Expect(@out.X, Comprobar.CloseTo(1L, 1e-9));
            Comprobar.Expect(@out.Y, Comprobar.CloseTo(0L, 1e-9));
            Comprobar.Expect(@out.Length, Comprobar.CloseTo(1L, 1e-9));
        });
        Comprobar.Test("mirando recto abajo usa el adelante del cuerpo", () =>
        {
            var @out = new Vector3(default(Vector3.CtorZero));
            CastGuide.Direction(Vector3.Create(0.01, -1.0, 0.0).Normalized(), Vector3.Create(0.0, 0.0, 1.0), up, @out);
            Comprobar.Expect(@out.Z, Comprobar.CloseTo(1L, 1e-9));
        });
        Comprobar.Test("el anillo de dónde caerá crece con la carga", () =>
        {
            Comprobar.Expect(CastGuide.RingRadius(0.0), CastGuide.RingBase);
            Comprobar.Expect(CastGuide.RingRadius(1.0), CastGuide.RingBase + CastGuide.RingGrow);
            Comprobar.Expect(CastGuide.RingRadius(0.5), Comprobar.GreaterThan(CastGuide.RingRadius(0.2)));
            Comprobar.Expect(CastGuide.RingRadius(3.0), CastGuide.RingRadius(1.0));
        });
        Comprobar.Test("el corcho nunca se achica y crece de lejos", () =>
        {
            Comprobar.Expect(CastGuide.BobberScale(0.5), 1L);
            Comprobar.Expect(CastGuide.BobberScale(6.0), Comprobar.CloseTo(1.8, 1e-9));
            Comprobar.Expect(CastGuide.BobberScale(8.0), Comprobar.GreaterThan(CastGuide.BobberScale(6.0)));
        });
        Comprobar.Test("los anillos de agua se abren y se desvanecen", () =>
        {
            var (r0, a0) = CastGuide.SplashRing(0.0);
            var (r1, a1) = CastGuide.SplashRing(CastGuide.SplashSec);
            Comprobar.Expect(r0, CastGuide.SplashFrom);
            Comprobar.Expect(a0, 1L);
            Comprobar.Expect(r1, Comprobar.CloseTo(CastGuide.SplashTo, 1e-9));
            Comprobar.Expect(a1, Comprobar.CloseTo(0L, 1e-9));
            // El chico de la espera no sale mientras se ve el de caída.
            Comprobar.Expect(CastGuide.IdleRing(0.3).Item2, 0L);
            var (ri, ai) = CastGuide.IdleRing(CastGuide.SplashSec + CastGuide.IdleEvery * 0.5);
            Comprobar.Expect(ri, Comprobar.GreaterThan(CastGuide.SplashFrom));
            Comprobar.Expect(ri, Comprobar.LessThan(CastGuide.IdleTo));
            Comprobar.Expect(ai, Comprobar.CloseTo(0.5, 1e-9));
        });
        Comprobar.Test("cada final tiene su cartel", () =>
        {
            Comprobar.Expect(CastGuide.LostNotice("Cayó en tierra"), CastGuide.LandText);
            Comprobar.Expect(CastGuide.LostNotice("Se fue sin picar"), CastGuide.EscapedText);
            Comprobar.Expect(CastGuide.LostNotice("Se rompió el sedal"), "Se rompió el sedal");
        });
        Comprobar.Group("el corcho cae donde apunta la mira (§4.2.7)", () =>
        {
            // Suelo plano y = 1000 (radio por dirección); el viajero encima.
            double surface(Vector3 d)
            {
                return 1000L / d.Y;
            }
            var from = Vector3.Create(0.0, 1000.12, 0.0);
            var eye = Vector3.Create(0.0, 1000.3, 0.0);
            var body = Vector3.Create(0.0, 0.0, 1.0);
            double flat(Vector3 p)
            {
                return System.Math.Sqrt(p.X * p.X + p.Z * p.Z);
            }
            Vector3 lookDown(double rad)
            {
                return Vector3.Create(0.0, -System.Math.Sin(rad), System.Math.Cos(rad));
            }
            Comprobar.Test("pega donde mira si la carga alcanza", () =>
            {
                var @out = new Vector3(default(Vector3.CtorZero));
                // Baja 0,3 u en ~6 u: ~2,86°.
                var look = lookDown(System.Math.Atan(0.3 / 6L));
                CastGuide.Target(eye, look, from, body, up, 1.0, surface, @out);
                Comprobar.Expect(flat(@out), Comprobar.CloseTo(6L, 0.05));
                Comprobar.Expect(@out.Z, Comprobar.GreaterThan(0L));
            });
            Comprobar.Test("a 12 u también (antes el tope era 6)", () =>
            {
                var @out = new Vector3(default(Vector3.CtorZero));
                CastGuide.Target(eye, lookDown(System.Math.Atan(0.3 / 12L)), from, body, up, 1.0, surface, @out);
                Comprobar.Expect(flat(@out), Comprobar.CloseTo(12L, 0.1));
            });
            Comprobar.Test("si la carga no alcanza, cae al alcance", () =>
            {
                var @out = new Vector3(default(Vector3.CtorZero));
                CastGuide.Target(eye, lookDown(System.Math.Atan(0.3 / 12L)), from, body, up, 0.2, surface, @out);
                Comprobar.Expect(flat(@out), Comprobar.CloseTo(CastGuide.Reach(0.2), 1e-6));
            });
            Comprobar.Test("mirando al cielo cae al alcance hacia la mira", () =>
            {
                var @out = new Vector3(default(Vector3.CtorZero));
                var look = Vector3.Create(1.0, 0.5, 0.0).Normalized();
                CastGuide.Target(eye, look, from, body, up, 1.0, surface, @out);
                Comprobar.Expect(flat(@out), Comprobar.CloseTo(CastGuide.MaxReach, 1e-6));
                Comprobar.Expect(@out.X, Comprobar.CloseTo(CastGuide.MaxReach, 1e-6));
            });
            Comprobar.Test("mirando agua a 25 u: cae al alcance y no avisa (ui.md §12)", () =>
            {
                var @out = new Vector3(default(Vector3.CtorZero));
                var hit = new Vector3(default(Vector3.CtorZero));
                double d = CastGuide.Target(eye, lookDown(System.Math.Atan(0.3 / 25L)), from, body, up, 1.0, surface, @out, aimHit: hit);
                Comprobar.Expect(flat(@out), Comprobar.CloseTo(CastGuide.MaxReach, 1e-6));
                Comprobar.Expect(d, Comprobar.CloseTo(25L, 0.3));
                Comprobar.Expect(flat(hit), Comprobar.CloseTo(25L, 0.3));
                Comprobar.Expect(CastGuide.AimHint(landingWater: false, aimWater: true, aimDist: d), Comprobar.IsNull);
            });
            Comprobar.Test("mirando agua a 10 u con poca carga dice «Carga más»", () =>
            {
                var @out = new Vector3(default(Vector3.CtorZero));
                double d = CastGuide.Target(eye, lookDown(System.Math.Atan(0.3 / 10L)), from, body, up, 0.1, surface, @out);
                Comprobar.Expect(d, Comprobar.CloseTo(10L, 0.1));
                Comprobar.Expect(CastGuide.AimHint(landingWater: false, aimWater: true, aimDist: d), CastGuide.MoreText);
                Comprobar.Expect(CastGuide.AimHint(landingWater: false, aimWater: false, aimDist: d), CastGuide.LandText);
                Comprobar.Expect(CastGuide.AimHint(landingWater: true, aimWater: true, aimDist: d), Comprobar.IsNull);
            });
            Comprobar.Test("mirando al cielo no pega", () =>
            {
                var @out = new Vector3(default(Vector3.CtorZero));
                double d = CastGuide.Target(eye, Vector3.Create(0.0, 0.5, 1.0).Normalized(), from, body, up, 1.0, surface, @out);
                Comprobar.Expect(d, Comprobar.LessThan(0L));
            });
            Comprobar.Test("mirando a los pies cae a 1,5 u", () =>
            {
                var @out = new Vector3(default(Vector3.CtorZero));
                CastGuide.Target(eye, lookDown(1.3), from, body, up, 1.0, surface, @out);
                Comprobar.Expect(flat(@out), Comprobar.CloseTo(CastGuide.MinReach, 1e-6));
            });
        });
        Comprobar.Test("se pesca parado en agua bajita, no flotando ni montado", () =>
        {
            bool can(bool foot = true, bool ground = true, bool water = false, double depth = 0.0)
            {
                return CastGuide.CanFish(onFoot: foot, grounded: ground, inWater: water, depth: depth);
            }
            Comprobar.Expect(can(), Comprobar.IsTrue);
            Comprobar.Expect(can(water: true, depth: 0.05), Comprobar.IsTrue);
            Comprobar.Expect(can(water: true, depth: CastGuide.WadeMaxDepth), Comprobar.IsTrue);
            Comprobar.Expect(can(water: true, depth: 0.5), Comprobar.IsFalse);
            Comprobar.Expect(can(ground: false), Comprobar.IsFalse);
            Comprobar.Expect(can(foot: false), Comprobar.IsFalse);
        });
        Comprobar.Test("montado en una de agua: quieta o lenta en la superficie (§4.2.11)", () =>
        {
            bool can(bool water = true, bool diving = false, double speed = 0.0, bool lineOut = false)
            {
                return CastGuide.CanFishMounted(inWater: water, diving: diving, speed: speed, lineOut: lineOut);
            }
            Comprobar.Expect(can(), Comprobar.IsTrue);
            Comprobar.Expect(can(speed: 0.5), Comprobar.IsTrue);
            // Avanzando: guarda la caña.
            Comprobar.Expect(can(speed: 1.2), Comprobar.IsFalse);
            // Con la línea afuera tolera el vaivén, no nadar.
            Comprobar.Expect(can(speed: 0.8), Comprobar.IsFalse);
            Comprobar.Expect(can(speed: 0.8, lineOut: true), Comprobar.IsTrue);
            Comprobar.Expect(can(speed: 1.5, lineOut: true), Comprobar.IsFalse);
            // Buceando o fuera del agua, no.
            Comprobar.Expect(can(diving: true), Comprobar.IsFalse);
            Comprobar.Expect(can(water: false), Comprobar.IsFalse);
        });
        Comprobar.Test(("peleando montado la caña se lee: más alta, más gruesa y la cámara " + "más al hombro que a pie (§4.2.13)"), () =>
        {
            Comprobar.Expect(CastGuide.MountedLift, Comprobar.InInclusiveRange(0.3, 0.8));
            Comprobar.Expect(CastGuide.MountedLine, Comprobar.GreaterThan(1.0));
            Comprobar.Expect(CastGuide.MountedShoulder, Comprobar.GreaterThan(0.6));
            Comprobar.Expect(CastGuide.MountedShoulder, Comprobar.LessThanOrEqualTo(1.0));
        });
    }
}
