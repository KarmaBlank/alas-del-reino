// Traducido de test/features/loop/track_air_gate_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Loop;

public static partial class TrackAirGateTestLib
{

    /// <summary>El arco de vuelo de las pistas (`coop_loop.md` §3.2).</summary>
    public static void MainOf()
    {
        const double r = 12500.0;
        // Suelo con lomas: sube y baja unas 8 u cada ~150 u.
        double bumpy(Vector3 d)
        {
            return r + 30L + 8L * System.Math.Sin((d.X * r) / 25L) * System.Math.Cos((d.Z * r) / 21L);
        }
        Site site(long id, Vector3 dir)
        {
            var d = dir.Normalized();
            var o1_ = new Site(kind: SiteKind.Track, x: d.X, y: d.Y, z: d.Z, radius: 80.0, flatness: 0.9, height: 30.0);
            o1_.Id = id;
            return o1_;
        }
        Comprobar.Test("de pie sobre lo más alto del suelo, con su eje tangente", () =>
        {
            for (long id = 0; id < 40; id++)
            {
                var dir = Vector3.Create(System.Math.Cos(id * 0.7), 0.3 * System.Math.Sin(id), System.Math.Sin(id * 0.7));
                var s = site(id, dir);
                var g = TrackAirGate.Of(s, bumpy);
                var up = g.Center.Normalized();
                Comprobar.Expect(g.Axis.Length, Comprobar.CloseTo(1L, 1e-6));
                Comprobar.Expect(System.Math.Abs(g.Axis.Dot(up)), Comprobar.LessThan(1e-3));
                Comprobar.Expect(g.Radius, TrackAirGate.Radius);
                // El borde de abajo, ≥ clearance sobre el suelo bajo el aro.
                double bottom = g.Center.Length - g.Radius;
                for (long k = 0; k < 16; k++)
                {
                    double a = (k * System.Math.PI) / 8L;
                    var side = up.Cross(g.Axis);
                    side.Normalize();
                    var p = g.Center + (side * (g.Radius * System.Math.Cos(a)));
                    double under = bumpy(p.Normalized());
                    Comprobar.Expect(bottom - under, Comprobar.GreaterThan(TrackAirGate.Clearance - 3L), reason: $"sitio {id}, punto {k}");
                }
                // Su hilo baja hasta el suelo, justo debajo.
                Comprobar.Expect(g.Ground.Length, Comprobar.CloseTo(bumpy(up), 1e-3));
                // Lo mismo dos veces.
                var again = TrackAirGate.Of(s, bumpy);
                Comprobar.Expect(again.Center, g.Center);
                Comprobar.Expect(again.Axis, g.Axis);
            }
        });
        Comprobar.Test("se cruza volando por el medio, no por al lado", () =>
        {
            var g = TrackAirGate.Of(site(7L, Vector3.Create(0.2, 0.5, 0.8)), bumpy);
            var through = g.Center - (g.Axis * 3.0);
            var @out = g.Center + (g.Axis * 3.0);
            Comprobar.Expect(g.Crossed(through, @out, slack: TrackAirGate.Slack), Comprobar.IsTrue);
            // Al revés también (entrando por el otro lado).
            Comprobar.Expect(g.Crossed(@out, through, slack: TrackAirGate.Slack), Comprobar.IsTrue);
            var side = g.Center.Normalized().Cross(g.Axis);
            side.Normalize();
            var off = side * (g.Radius + 3L);
            Comprobar.Expect(g.Crossed(through + off, @out + off, slack: TrackAirGate.Slack), Comprobar.IsFalse);
            // A 300 u/s en un cuadro (5 u) también cuenta.
            Comprobar.Expect(g.Crossed(g.Center - (g.Axis * 2.5), g.Center + (g.Axis * 2.5)), Comprobar.IsTrue);
        });
        Comprobar.Test("la salida es el centro del aro hacia su eje", () =>
        {
            var g = TrackAirGate.Of(site(3L, Vector3.Create(1.0, 0.1, 0.4)), bumpy);
            (Vector3 At, Vector3 Forward) s = TrackAirGate.Start(g);
            Comprobar.Expect(s.At, g.Center);
            Comprobar.Expect(s.Forward, g.Axis);
            Comprobar.Expect(D.Identical(s.At, g.Center), Comprobar.IsFalse);
        });
    }
}
