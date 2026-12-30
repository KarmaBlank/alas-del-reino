// Traducido de test/core/buffer_pool_test.dart.
#nullable disable
namespace Worldloom.Test.Core;

public static partial class BufferPoolTestLib
{

    /// <summary>
    /// El pool de buffers de GPU (`rendimiento.md` §7.2), sin GPU: el buffer
    /// es un objeto con su tamaño.
    /// </summary>
    public static void MainOf()
    {
        BufferPool<DartList<long>> poolOf(long maxFree = 1073741824)
        {
            return new BufferPool<DartList<long>>((long bytes) => DartList<long>.Of(new long[] { bytes }), minBytes: 1024L, holdFrames: 4L, maxFreeBytes: maxFree);
        }
        Comprobar.Test("capacidades por clases: ≥ lo pedido, ≤ 12,5 % de más", () =>
        {
            var p = poolOf();
            Comprobar.Expect(p.CapacityFor(1L), 1024L);
            Comprobar.Expect(p.CapacityFor(1024L), 1024L);
            foreach (long b in DartList<long>.Of(new long[] { 1025L, 3000L, 300000L, 6100000L, 8388608L }))
            {
                long c = p.CapacityFor(b);
                Comprobar.Expect(c, Comprobar.GreaterThanOrEqualTo(b));
                Comprobar.Expect(c, Comprobar.LessThanOrEqualTo(b * 1.125 + 1024L));
            }
        });
        Comprobar.Test("lo soltado no se vuelve a dar antes de 4 cuadros", () =>
        {
            var p = poolOf();
            var (a, cap) = p.Acquire(1500L);
            p.Release(a, cap);
            for (long f = 0; f < 3; f++)
            {
                p.EndFrame();
                var (b, c2) = p.Acquire(1500L);
                Comprobar.Expect(D.Identical(a, b), Comprobar.IsFalse, reason: $"cuadro {f}: la GPU lo lee");
                p.Release(b, c2);
            }
            p.EndFrame();
            var (c, _) = p.Acquire(1500L);
            Comprobar.Expect(D.Identical(a, c), Comprobar.IsTrue);
        });
        Comprobar.Test("rehacer la misma malla 1000 veces no crea más de 5 buffers", () =>
        {
            var p = poolOf();
            (DartList<long>, long)? live = default;
            for (long k = 0; k < 1000; k++)
            {
                (DartList<long>, long) next = p.Acquire(40000 + (D.Mod(k, 7)) * 100);
                if (live is not null)
                {
                    p.Release(live.Value.Item1, live.Value.Item2);
                }
                live = next;
                p.EndFrame();
            }
            D.Print($"1000 rehechas: {p.Created} creados, {p.Reused} reusados");
            Comprobar.Expect(p.Created, Comprobar.LessThanOrEqualTo(5L));
            Comprobar.Expect(p.LiveBytes, p.CapacityFor(40600L));
        });
        Comprobar.Test("lo libre tiene tope: lo que sobra se deja al GC", () =>
        {
            var p = poolOf(maxFree: 4096L);
            var bufs = D.Build(new DartList<(DartList<long>, long)>(), l1_ =>
            {
                for (long k = 0; k < 4; k++)
                {
                    l1_.Add(p.Acquire(2000L));
                }
            });
            foreach ((DartList<long>, long) b in bufs)
            {
                p.Release(b.Item1, b.Item2);
            }
            for (long f = 0; f < 4; f++)
            {
                p.EndFrame();
            }
            Comprobar.Expect(p.FreeBytes, 4096L);
            Comprobar.Expect(p.Dropped, 2L);
            Comprobar.Expect(p.LiveBytes, 0L);
            Comprobar.Expect(p.HeldBytes, 0L);
        });
    }
}
