// Traducido de test/features/mount/bird_keep_out_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Mount;

public static partial class BirdKeepOutTestLib
{

    /// <summary>
    /// `mount.md` §19: a pie, retroceder contra el ave no mete al viajero (ni
    /// su cámara de 1.ª persona) en las plumas.
    /// </summary>
    public static void MainOf()
    {
        // Distancia en planta del viajero al eje cola–pecho del ave.
        double gap(RideState r)
        {
            var b = r.Bird.Body;
            var up = r.Rider.Up;
            var flat = b.Position - r.Rider.Position;
            flat.Sub(up * flat.Dot(up));
            var fwd = (b.Forward - (up * b.Forward.Dot(up)));
            fwd.Normalize();
            double s = r.Bird.Genome.Size;
            double along = D.Clamp((double)(-flat.Dot(fwd)), (-0.6) * s, 0.3 * s);
            return (flat + (fwd * along)).Length;
        }
        foreach (long seed in DartList<long>.Of(new long[] { 1L, 3L, 5L, 8L }))
        {
            Comprobar.Test($"semilla {seed}: de espaldas contra el costado y la cola", () =>
            {
                var g = BirdGenome.FromSeed(seed);
                var ride = new Ride(world: new FakeWorld(), genome: g);
                double need = 0.8 * g.BodyRadius + ride.Walker.Tuning.BodyRadius + Ride.BirdCameraMargin;
                // Desde el costado (z) y desde atrás de la cola (−x).
                foreach (var from in DartList<Vector3>.Of(new Vector3[] { Vector3.Create(0.0, 0.0, 1.5), Vector3.Create(-1.8, 0.0, 0.1) }))
                {
                    var dir = Vector3.Create(0.0, FlightPhysicsTestLib.RadiusOf, 0.0).Normalized();
                    var r = new RideState(rider: new FlightState(position: (Vector3.Create(0.0, FlightPhysicsTestLib.RadiusOf, 0.0) + from).Normalized() * (FlightPhysicsTestLib.RadiusOf + 1L + 0.12), forward: from.Normalized()), bird: new BirdState(genome: g, body: new FlightState(position: dir * (FlightPhysicsTestLib.RadiusOf + 1L + g.GroundOffset), forward: Vector3.Create(1.0, 0.0, 0.0))));
                    // S: camina hacia atrás (hacia el ave) 3 s.
                    double minGap = DartDouble.Infinity;
                    for (long i = 0; i < 360; i++)
                    {
                        ride.Step(r, new FlightInput(walk: -from.Normalized()), (double)1L / 120L);
                        minGap = (minGap < gap(r)) ? minGap : gap(r);
                    }
                    Comprobar.Expect(minGap, Comprobar.GreaterThan(need - 0.02), reason: $"desde {D.S(from)}");
                }
            });
        }
    }
}
