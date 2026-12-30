// Traducido de test/core/worker_pool_test.dart.
#nullable disable
namespace Worldloom.Test.Core;

public static partial class WorkerPoolTestLib
{

    public static long _square(long x)
    {
        return x * x;
    }

    public static DartList<double> _range(long n)
    {
        return D.Build(new DartList<double>(), l1_ =>
        {
            for (long i = 0; i < n; i++)
            {
                l1_.Add((double)i);
            }
        });
    }

    public static long _fail(long _)
    {
        throw new DartStateError("falla a propósito");
    }

    public static async Task<long> _later(long x)
    {
        await DartFuture.Delayed(new DartDuration(milliseconds: 5L));
        return x + 1;
    }

    // Fuera de main: el cierre no debe capturar el pool.
    public static System.Func<long, DartList<long>> _scaler(DartList<long> @base)
    {
        return (long k) => D.Build(new DartList<long>(), l2_ =>
        {
            foreach (long b in @base)
            {
                l2_.Add(b * k);
            }
        });
    }

    public static void MainOf()
    {
        var pool = new WorkerPool(2L, "prueba");
        Comprobar.Test("corre el trabajo en otro isolate y devuelve el resultado", async () =>
        {
            Comprobar.Expect(await pool.Run<long, long>((a0) => WorkerPoolTestLib._square(a0), 12L), 144L);
            Comprobar.Expect(await pool.Run<long, DartList<double>>((a0) => WorkerPoolTestLib._range(a0), 4L), DartList<double>.Of(new double[] { 0.0, 1.0, 2.0, 3.0 }));
            Comprobar.Expect(await pool.Run<long, long>(WorkerPoolTestLib._later, 1L), 2L);
        });
        Comprobar.Test("muchos trabajos a la vez no se mezclan", async () =>
        {
            var r = await DartFuture.Wait(D.Build(new DartList<Task<long>>(), l3_ =>
            {
                for (long i = 0; i < 50; i++)
                {
                    l3_.Add(pool.Run<long, long>((a0) => WorkerPoolTestLib._square(a0), i));
                }
            }));
            Comprobar.Expect(r, D.Build(new DartList<long>(), l4_ =>
            {
                for (long i = 0; i < 50; i++)
                {
                    l4_.Add(i * i);
                }
            }));
        });
        Comprobar.Test("un cierre que solo captura datos también viaja", async () =>
        {
            Comprobar.Expect(await pool.Run<long, DartList<long>>((a0) => (WorkerPoolTestLib._scaler(DartList<long>.Of(new long[] { 1L, 2L, 3L })))(a0), 10L), DartList<long>.Of(new long[] { 10L, 20L, 30L }));
        });
        Comprobar.Test("cada isolate hace un trabajo a la vez y la cola se vacía", async () =>
        {
            var f = D.Build(new DartList<Task<long>>(), l5_ =>
            {
                for (long i = 0; i < 6; i++)
                {
                    l5_.Add(pool.Run<long, long>(WorkerPoolTestLib._later, i));
                }
            });
            Comprobar.Expect(pool.Queued, Comprobar.GreaterThan(0L));
            Comprobar.Expect(await DartFuture.Wait(f), DartList<long>.Of(new long[] { 1L, 2L, 3L, 4L, 5L, 6L }));
            Comprobar.Expect(pool.Queued, 0L);
        });
        Comprobar.Test("lo urgente pasa delante de los que esperan", async () =>
        {
            DartList<string> done = new DartList<string>();
            var f = D.Build(new DartList<Task>(), l6_ =>
            {
                for (long iLoop = 0; iLoop < 12; iLoop++)
                {
                    long i = iLoop;
                    l6_.Add(pool.Run<long, long>(WorkerPoolTestLib._later, i).Then((long _1) => { done.Add($"{i}"); }));
                }
                l6_.Add(pool.Run<long, long>(WorkerPoolTestLib._later, 99L, first: true).Then((long _1) => { done.Add("urgente"); }));
            });
            await DartFuture.Wait(f);
            Comprobar.Expect(done.IndexOf("urgente"), Comprobar.LessThan(6L));
        });
        Comprobar.Test("lo que no se puede mandar falla sin trabar el pool", async () =>
        {
            var port = new DartReceivePort();
            await Comprobar.ExpectLater(pool.Run<long, long>((long x) => D.Hash(port) + x, 1L), Comprobar.ThrowsA(Comprobar.Anything));
            port.Close();
            Comprobar.Expect(await pool.Run<long, long>((a0) => WorkerPoolTestLib._square(a0), 4L), 16L);
        });
        Comprobar.Test("el pool de trozos se adapta a los núcleos", () =>
        {
            Comprobar.Expect(D.Build(new DartMap<long, long>(), l7_ =>
            {
                foreach (long c in DartList<long>.Of(new long[] { 2L, 4L, 6L, 8L, 10L, 12L, 16L, 32L }))
                {
                    l7_[c] = WorkerPool.SharedSizeFor(c);
                }
            }), new DartMap<long, long>
            {
                { 2L, 1L },
                { 4L, 1L },
                { 6L, 2L },
                { 8L, 2L },
                { 10L, 2L },
                { 12L, 4L },
                { 16L, 4L },
                { 32L, 4L },
            });
        });
        Comprobar.Test("un error vuelve como error y el pool sigue andando", async () =>
        {
            await Comprobar.ExpectLater(pool.Run<long, long>((a0) => WorkerPoolTestLib._fail(a0), 0L), Comprobar.ThrowsA(Comprobar.Contains("falla a propósito")));
            Comprobar.Expect(await pool.Run<long, long>((a0) => WorkerPoolTestLib._square(a0), 3L), 9L);
        });
    }
}
