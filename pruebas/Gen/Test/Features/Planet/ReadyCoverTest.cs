// Traducido de test/features/planet/ready_cover_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Planet;

public static partial class ReadyCoverTestLib
{

    /// <summary>El suelo cambia por zonas (`rendimiento.md` §10.15).</summary>
    public static void MainOf()
    {
        const double r = 12500.0;
        var lod = new TerrainLod(radius: r, maxLevel: 7L, splitFactor: 2.2 / 8L, maxElevation: 300.0, merge: 3L);
        // Cubre todo una sola vez: las áreas suman las 6 caras y nadie está bajo
        // otro.
        void covers(DartSet<PatchKey> s)
        {
            double area = 0.0;
            foreach (var k in s)
            {
                area += D.Pow(4L, -k.Level);
                for (PatchKey p = k.Parent; p is not null; p = p.Parent)
                {
                    Comprobar.Expect(s.Contains(p), Comprobar.IsFalse, reason: $"{D.S(k)} bajo {D.S(p)}");
                }
            }
            Comprobar.Expect(area, Comprobar.CloseTo(6L, 1e-9));
        }
        Comprobar.Test("nunca hay huecos ni encimados, falte lo que falte", () =>
        {
            var rnd = new DartRandom(3L);
            Vector3 at()
            {
                var o1_ = Vector3.Create(rnd.NextDouble() - 0.5, rnd.NextDouble() - 0.5, rnd.NextDouble() - 0.5);
                o1_.Normalize();
                o1_.Scale(r + 20L);
                return o1_;
            }
            var shown = lod.Leaves(at());
            for (long i = 0; i < 60; i++)
            {
                var wanted = lod.Leaves(at());
                var ready = D.Build(new DartSet<PatchKey>(), l2_ =>
                {
                    l2_.AddAll(shown);
                    foreach (var k in wanted)
                    {
                        if (rnd.NextInt(4L) > 0)
                        {
                            l2_.Add(k);
                        }
                    }
                });
                var next = TerrainLodLib.ReadyCover(wanted, shown, ((a0) => ready.Contains(a0)));
                covers(next);
                Comprobar.Expect(next.Difference(ready), Comprobar.IsEmpty);
                Comprobar.Expect(TerrainLodLib.ReadyCover(wanted, next, ((a0) => wanted.Contains(a0))), wanted);
                shown = next;
            }
        });
        Comprobar.Test(("corriendo tras un salto, el suelo fino llega aunque siempre falte " + "algo"), () =>
        {
            var shown = lod.Leaves(Vector3.Create(0.0, r + 2L, 0.0));
            var cache = D.Build(new DartSet<PatchKey>(), l3_ =>
            {
                l3_.AddAll(shown);
            });
            var start = Vector3.Create(1.0, 0.3, 0.2).Normalized();
            var side = start.Cross(Vector3.Create(0.0, 1.0, 0.0));
            side.Normalize();
            long steps = 0;
            while (steps < 200)
            {
                // 8 u/s, una vuelta cada 0,3 s.
                var cam = ((start * r) + (side * (steps * 2.4))).Normalized() * (r + 2L);
                var wanted = lod.Leaves(cam);
                var here = wanted.Reduce((PatchKey a, PatchKey b) => (a.CenterDirection.Dot(cam) > b.CenterDirection.Dot(cam)) ? a : b);
                var missing = wanted.Difference(cache).ToList();
                missing.Sort((PatchKey a, PatchKey b) => D.Compare(b.CenterDirection.Dot(cam), a.CenterDirection.Dot(cam)));
                cache.AddAll(missing.Take(6L));
                shown = TerrainLodLib.ReadyCover(wanted, shown, ((a0) => cache.Contains(a0)));
                covers(shown);
                if (shown.Contains(here))
                {
                    break;
                }
                steps++;
            }
            D.Print($"suelo fino tras {steps} vueltas");
            Comprobar.Expect(steps, Comprobar.LessThan(20L));
        });
    }
}
