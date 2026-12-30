// Traducido de test/features/planet/river_current_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Planet;

public static partial class RiverCurrentTestLib
{

    public static void MainOf()
    {
        Comprobar.Test("flow: a lo largo del cauce, hacia el mar y quieto en la orilla", () =>
        {
            var up = Vector3.Create(0.0, 1.0, 0.0);
            // La rareza sube hacia +X: el cauce va en Z. El mar queda hacia +Z
            // (ahí baja la continentalidad).
            var gw = Vector3.Create(1.0, 0.0, 0.0);
            var gc = Vector3.Create(0.0, 0.0, -1.0);
            var v = RiverCurrent.Flow(up, gw, gc, 0.0);
            Comprobar.Expect(v.Z, Comprobar.CloseTo(RiverCurrent.Speed, 1e-5));
            Comprobar.Expect(System.Math.Abs(v.X) + System.Math.Abs(v.Y), Comprobar.LessThan(1e-5));
            // Con el mar del otro lado, al revés.
            Comprobar.Expect(RiverCurrent.Flow(up, gw, -gc, 0.0).Z, Comprobar.LessThan(0L));
            // En la orilla, quieto.
            Comprobar.Expect(RiverCurrent.Flow(up, gw, gc, 1.0).Length, Comprobar.LessThan(1e-5));
            Comprobar.Expect(RiverCurrent.Flow(up, gw, gc, 0.6).Length, Comprobar.InExclusiveRange(0L, RiverCurrent.Speed));
        });
        Comprobar.Test("los ríos de la semilla corren por su cauce y el mar no tiene corriente", () =>
        {
            var config = new PlanetConfig(seed: 42L);
            var sampler = new TerrainSampler(config);
            var river = new RiverCurrent(sampler);
            double r = config.Radius;
            var rng = new DartRandom(7L);
            long found = 0;
            long stayed = 0;
            long steps = 0;
            long sea = 0;
            for (long k = 0; k < 40000 && found < 6; k++)
            {
                var d = Vector3.Create(rng.NextDouble() * 2L - 1L, rng.NextDouble() * 2L - 1L, rng.NextDouble() * 2L - 1L);
                d.Normalize();
                var c = sampler.Climate(d.X, d.Y, d.Z, shapeOnly: true);
                if (c.Continentalness < (-0.3) && sea < 3)
                {
                    // Mar abierto: nada.
                    Comprobar.Expect(river.At(d * r).Length, 0L);
                    sea++;
                    continue;
                }
                if (System.Math.Abs(c.Weirdness) > 0.03)
                {
                    continue;
                }
                if (sampler.GroundHeight(d.X, d.Y, d.Z) > (-1.0))
                {
                    continue;
                }
                var v = river.At(d * r);
                if (v.Length == 0)
                {
                    continue;
                }
                found++;
                Comprobar.Expect(System.Math.Abs(v.Dot(d)), Comprobar.LessThan(1e-4));
                // tangente
                Comprobar.Expect(v.Length, Comprobar.LessThanOrEqualTo(RiverCurrent.Speed + 1e-5));
                // Seguir la corriente 30 u (de a 2 u): casi siempre sigue en el agua.
                var p = d * r;
                for (long s = 0; s < 15; s++)
                {
                    var w = river.At(p);
                    if (w.Length == 0)
                    {
                        break;
                    }
                    p.Add(w.Normalized() * 2.0);
                    p.Scale(r / p.Length);
                    var q = p.Normalized();
                    steps++;
                    if (sampler.GroundHeight(q.X, q.Y, q.Z) < 0L)
                    {
                        stayed++;
                    }
                }
            }
            Comprobar.Expect(found, Comprobar.GreaterThan(0L), reason: "no encontré ríos en la semilla");
            Comprobar.Expect(sea, Comprobar.GreaterThan(0L));
            Comprobar.Expect((double)stayed / steps, Comprobar.GreaterThan(0.8));
        });
    }
}
