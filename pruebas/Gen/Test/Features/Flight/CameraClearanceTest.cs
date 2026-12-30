// Traducido de test/features/flight/camera_clearance_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Flight;

public static partial class CameraClearanceTestLib
{

    public static void MainOf()
    {
        Comprobar.Group("Cámara de 3.ª contra rocas (primera_persona.md §3.1)", () =>
        {
            var pivot = new Vector3(default(Vector3.CtorZero));
            var eye = Vector3.Create(0.0, 0.0, -4.0);
            Comprobar.Test("nada tapa: el brazo entero", () => { Comprobar.Expect(CameraClearance.Reach(pivot, eye, (Vector3 _1) => false), 1L); });
            Comprobar.Test("una roca a 2 u: la cámara queda antes de la roca", () =>
            {
                double k = CameraClearance.Reach(pivot, eye, (Vector3 p) => p.Z < (-2L));
                Comprobar.Expect(k * 4L, Comprobar.LessThan(2L));
                Comprobar.Expect(k * 4L, Comprobar.GreaterThan(1L));
            });
            Comprobar.Test("tapado desde el principio: pegada al viajero", () => { Comprobar.Expect(CameraClearance.Reach(pivot, eye, (Vector3 _1) => true), 0L); });
        });
        Comprobar.Group("Cámara en un hoyo: sin temblor (primera_persona.md §3.1)", () =>
        {
            // El viajero en el fondo de un hoyo: detrás, la pared (todo lo que
            // está a más de 0,9 u hacia atrás y bajo 0,8 u de alto está tapado).
            var pivot = Vector3.Create(0.0, 0.3, 0.0);
            var desired = Vector3.Create(0.0, 1.4, -3.2);
            bool wall(Vector3 p)
            {
                return p.Z < (-0.9) && p.Y < 0.8 + ((-p.Z) - 0.9) * 0.6;
            }
            // Sigue a la cámara [frames] cuadros a 60 Hz y devuelve las
            // posiciones que se vieron.
            DartList<Vector3> run(bool @fixed, long frames = 240)
            {
                Vector3 stored = default;
                double k = 1.0;
                DartList<Vector3> shown = new DartList<Vector3>();
                const double dt = 0.016666666666666666;
                for (long f = 0; f < frames; f++)
                {
                    double t = 1L - System.Math.Exp((-8L) * dt);
                    Vector3 eye = (stored is null) ? desired.Clone() : stored + ((desired - stored) * t);
                    if (@fixed)
                    {
                        stored = eye.Clone();
                        k = CameraClearance.Follow(k, CameraClearance.ReachFine(pivot, eye, wall), dt);
                        shown.Add(pivot + ((eye - pivot) * k));
                    }
                    else
                    {
                        // Como era: el ojo recortado se guardaba.
                        double kk = CameraClearance.Reach(pivot, eye, wall);
                        if (kk < 1L)
                        {
                            eye.SetFrom(pivot + ((eye - pivot) * kk));
                        }
                        stored = eye;
                        shown.Add(eye.Clone());
                    }
                }
                return shown;
            }
            double wobble(DartList<Vector3> shown)
            {
                double most = 0.0;
                for (long i = shown.Length - 60; i < shown.Length; i++)
                {
                    most = System.Math.Max(most, shown[i].DistanceTo(shown[i - 1]));
                }
                return most;
            }
            Comprobar.Test("antes temblaba: el ojo saltaba cuadro a cuadro", () => { Comprobar.Expect(wobble(run(@fixed: false)), Comprobar.GreaterThan(0.05)); });
            Comprobar.Test("ahora queda quieta y fuera de la pared", () =>
            {
                var shown = run(@fixed: true);
                Comprobar.Expect(wobble(shown), Comprobar.LessThan(1e-4));
                Comprobar.Expect(wall(((Vector3)(object)shown.Last)), Comprobar.IsFalse);
            });
        });
        Comprobar.Group("Bajo el suelo: se acerca antes de subir (pesca_y_cocina.md §4.2.12)", () =>
        {
            var pivot = Vector3.Create(0.0, 1.0, 0.0);
            var eye = Vector3.Create(0.0, 0.5, -4.0);
            Comprobar.Test("al pie de un barranco: queda en la línea de vista, cerca", () =>
            {
                // El barranco empieza a 2 u detrás y sube a 3 u de alto.
                bool above(Vector3 p)
                {
                    return p.Y >= ((p.Z < (-2L)) ? 3.0 : 0.0) + 0.25;
                }
                var c = CameraClearance.PullIn(pivot, eye, above);
                Comprobar.Expect(c, Comprobar.IsNotNull);
                Comprobar.Expect(c.Z, Comprobar.GreaterThanOrEqualTo(-2L));
                // Sigue en la línea de vista: no sube a la cima (3 u).
                Comprobar.Expect(c.Y, Comprobar.LessThan(1.1));
            });
            Comprobar.Test("sin lugar en el brazo: null (se sube como antes)", () =>
            {
                Comprobar.Expect(CameraClearance.PullIn(pivot, eye, (Vector3 _1) => false), Comprobar.IsNull);
            });
            Comprobar.Test("el primer punto libre desde lejos", () =>
            {
                var c = CameraClearance.PullIn(pivot, eye, (Vector3 _1) => true);
                Comprobar.Expect((c - (pivot + ((eye - pivot) * 0.85))).Length, Comprobar.LessThan(1e-9));
            });
        });
    }
}
