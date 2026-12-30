// Traducido de test/features/coop/radar_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Coop;

public static partial class RadarTestLib
{

    public static void MainOf()
    {
        // Parado en el "polo" (0, 0, 2500), mirando hacia +x.
        var me = Vector3.Create(0.0, 0.0, 2500.0);
        var heading = Vector3.Create(1.0, 0.0, 0.0);
        Vector3 onSurface(double ax, double ay, double r = 2500.0)
        {
            // Un punto a ax (hacia +x) y ay (hacia +y) de arco desde el polo.
            var d = Vector3.Create(ax / 2500L, ay / 2500L, 1.0);
            d.Normalize();
            return d * r;
        }
        (double Distance, bool Edge, long Height, long Id, string Name, double X, double Y) one(Vector3 at)
        {
            return (((double Distance, bool Edge, long Height, long Id, string Name, double X, double Y))(object)Radar.Blips(me: me, heading: heading, others: DartList<(Vector3 At, long Id, string Name)>.Of(new (Vector3 At, long Id, string Name)[]
            {
                (At: at, Id: 1L, Name: "Ana"),
            })).Single);
        }
        Comprobar.Test("adelante queda arriba, a la mitad del alcance", () =>
        {
            (double Distance, bool Edge, long Height, long Id, string Name, double X, double Y) b = one(onSurface(300.0, 0.0));
            Comprobar.Expect(b.Y, Comprobar.CloseTo(0.5, 0.01));
            Comprobar.Expect(b.X, Comprobar.CloseTo(0L, 1e-6));
            Comprobar.Expect(b.Edge, Comprobar.IsFalse);
            Comprobar.Expect(b.Distance, Comprobar.CloseTo(300L, 2L));
            // arco, no recta
        });
        Comprobar.Test("derecha y atrás según la cámara", () =>
        {
            // Como en la cámara: derecha = arriba × adelante = z × x = +y.
            (double Distance, bool Edge, long Height, long Id, string Name, double X, double Y) r = one(onSurface(0.0, 150.0));
            Comprobar.Expect(r.X, Comprobar.CloseTo(0.25, 0.01));
            Comprobar.Expect(r.Y, Comprobar.CloseTo(0L, 1e-6));
            (double Distance, bool Edge, long Height, long Id, string Name, double X, double Y) back = one(onSurface(-60.0, 0.0));
            Comprobar.Expect(back.Y, Comprobar.CloseTo(-0.1, 0.01));
        });
        Comprobar.Test("lejos: pegado al borde en su dirección", () =>
        {
            (double Distance, bool Edge, long Height, long Id, string Name, double X, double Y) b = one(onSurface(5000.0, 0.0));
            Comprobar.Expect(b.Edge, Comprobar.IsTrue);
            Comprobar.Expect(b.Y, Comprobar.CloseTo(1L, 1e-6));
            Comprobar.Expect(b.Distance, Comprobar.GreaterThan(Radar.Range));
        });
        Comprobar.Test("altura: ▲ y ▼ pasado el umbral", () =>
        {
            Comprobar.Expect(one(onSurface(100.0, 0.0, r: 2540.0)).Height, 1L);
            Comprobar.Expect(one(onSurface(100.0, 0.0, r: 2460.0)).Height, -1L);
            Comprobar.Expect(one(onSurface(100.0, 0.0, r: 2505.0)).Height, 0L);
        });
        Comprobar.Test("distancias en metros", () =>
        {
            Comprobar.Expect(Radar.FormatDistance(10.0), "90 m");
            Comprobar.Expect(Radar.FormatDistance(400.0), "3,4 km");
            Comprobar.Expect(Radar.FormatDistance(2000.0), "17 km");
        });
    }
}
