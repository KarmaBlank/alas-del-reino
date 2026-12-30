// Traducido de test/features/liquid/bucket_full_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Liquid;

public static partial class BucketFullTestLib
{

    public static void MainOf()
    {
        Comprobar.Group("balde abierto (water.md §12.4)", () =>
        {
            Comprobar.Test("las caras miran afuera: paredes, adentro hacia el centro", () =>
            {
                var m = ResourceMeshes.Held(LiquidItems.Balde);
                float[] p = m.Positions;
                float[] n = m.Normals;
                long outer = 0;
                long inner = 0;
                long wrong = 0;
                for (long i = 0; i < p.Length; i += 9L)
                {
                    // El centro del triángulo y su normal.
                    var c = Vector3.Create(((double)p[i] + (double)p[i + 3] + (double)p[i + 6]) / 3L, ((double)p[i + 1] + (double)p[i + 4] + (double)p[i + 7]) / 3L, ((double)p[i + 2] + (double)p[i + 5] + (double)p[i + 8]) / 3L);
                    var nn = Vector3.Create((double)n[i], (double)n[i + 1], (double)n[i + 2]);
                    double rad = System.Math.Sqrt(c.X * c.X + c.Z * c.Z);
                    if (System.Math.Abs(nn.Y) > 0.9)
                    {
                        continue;
                    }
                    // tapas y fondos
                    if (c.Y > (-ResourceMeshes.BucketRim) + 0.002)
                    {
                        continue;
                    }
                    // el asa
                    if (rad < 0.0185)
                    {
                        inner++;
                        if (nn.X * c.X + nn.Z * c.Z > 0L)
                        {
                            wrong++;
                        }
                    }
                    else
                    {
                        outer++;
                        if (nn.X * c.X + nn.Z * c.Z < 0L)
                        {
                            wrong++;
                        }
                    }
                }
                Comprobar.Expect(outer, Comprobar.GreaterThan(0L));
                Comprobar.Expect(inner, Comprobar.GreaterThan(0L));
                Comprobar.Expect(wrong, 0L);
            });
            Comprobar.Test("el agua va adentro, bajo el borde y cabe entre las paredes", () =>
            {
                Comprobar.Expect(ResourceMeshes.BucketWaterAt, Comprobar.GreaterThan(ResourceMeshes.BucketRim));
                float[] w = ResourceMeshes.BucketWater().Positions;
                for (long i = 0; i < w.Length; i += 3L)
                {
                    Comprobar.Expect(System.Math.Sqrt((double)w[i] * (double)w[i] + (double)w[i + 2] * (double)w[i + 2]), Comprobar.LessThan(ResourceMeshes.BucketInner));
                    Comprobar.Expect((double)w[i + 1], 0L);
                }
            });
        });
        Comprobar.Group("chapoteo", () =>
        {
            var up = Vector3.Create(0.0, 1.0, 0.0);
            Comprobar.Test("quieto queda nivelado", () =>
            {
                var s = new BucketSlosh();
                for (long k = 0; k < 120; k++)
                {
                    s.Step((double)1L / 60L, Vector3.Create(0.0, 1.0, 0.0), up);
                }
                Comprobar.Expect(s.Lean.Length, Comprobar.LessThan(1e-9));
                Comprobar.Expect(s.SurfaceNormal(up, up).DistanceTo(up), Comprobar.LessThan(1e-9));
            });
            Comprobar.Test("al arrancar se ladea hacia atrás, se mece y se calma", () =>
            {
                var s = new BucketSlosh();
                var at = Vector3.Create(0.0, 1.0, 0.0);
                // Quieto, luego acelera hacia +X un rato y sigue a velocidad pareja.
                double v = 0.0;
                double maxBack = 0.0;
                long crossings = 0;
                double prev = 0.0;
                for (long k = 0; k < 240; k++)
                {
                    if (k > 10 && k < 25)
                    {
                        v += (double)4L / 60L;
                    }
                    at.X += v / 60L;
                    s.Step((double)1L / 60L, at, up);
                    maxBack = System.Math.Min(maxBack, s.Lean.X);
                    if (k > 25 && ((s.Lean.X > 0L) != (prev > 0L)))
                    {
                        crossings++;
                    }
                    prev = s.Lean.X;
                }
                Comprobar.Expect(maxBack, Comprobar.LessThan(-0.05));
                // hacia atrás
                Comprobar.Expect(crossings, Comprobar.GreaterThan(0L));
                // se mece
                Comprobar.Expect(s.Lean.Length, Comprobar.LessThan(0.01));
                // y se calma (4 s)
                Comprobar.Expect(s.Lean.Y, Comprobar.CloseTo(0L, 1e-9));
                // siempre de lado
            });
            Comprobar.Test("nunca pasa el tope ni atraviesa las paredes", () =>
            {
                var s = new BucketSlosh();
                var at = new Vector3(default(Vector3.CtorZero));
                for (long k = 0; k < 60; k++)
                {
                    at.X += (D.IsEven(k) ? 1L : -1L) * 0.5;
                    s.Step((double)1L / 60L, at, up);
                    Comprobar.Expect(s.Lean.Length, Comprobar.LessThanOrEqualTo(BucketSlosh.MaxLean + 1e-9));
                }
                // Con el balde inclinado (echando), el agua no se aparta del eje
                // más que el tope.
                var axis = Vector3.Create(1.0, 1.0, 0.0);
                axis.Normalize();
                var n = s.SurfaceNormal(axis, up);
                Comprobar.Expect(System.Math.Acos(D.Clamp((double)n.Dot(axis), -1.0, 1.0)), Comprobar.LessThanOrEqualTo(BucketSlosh.MaxFromAxis + 1e-6));
            });
        });
    }
}
