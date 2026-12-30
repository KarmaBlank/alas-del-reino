// Traducido de test/core/span_allocator_test.dart.
#nullable disable
namespace Worldloom.Test.Core;

public static partial class SpanAllocatorTestLib
{

    public static void MainOf()
    {
        Comprobar.Test("nunca reparte dos veces lo mismo y al final queda todo libre", () =>
        {
            for (long seed = 0; seed < 40; seed++)
            {
                var r = new DartRandom(seed);
                var a = new SpanAllocator(200L);
                var used = new DartMap<long, long>();
                var owner = DartList<long?>.Filled(1600L, null);
                for (long step = 0; step < 400; step++)
                {
                    if (used.IsNotEmpty && r.NextBool())
                    {
                        long at = used.Keys.ElementAt(r.NextInt(used.Length));
                        long n = used.RemoveOrNull(at).Value;
                        for (long i = at; i < at + n; i++)
                        {
                            owner[i] = null;
                        }
                        a.Give(at, n);
                    }
                    else
                    {
                        long n = 1 + r.NextInt(40L);
                        long? at = a.Take(n);
                        if ((at is null) && a.Capacity < 1600)
                        {
                            a.Grow(a.Capacity * 2);
                            at = a.Take(n);
                        }
                        if (at is null)
                        {
                            continue;
                        }
                        for (long i = at.Value; i < at.Value + n; i++)
                        {
                            Comprobar.Expect(owner[i], Comprobar.IsNull);
                            owner[i] = at.Value;
                        }
                        used[at.Value] = n;
                    }
                    long last = owner.LastIndexWhere((long? o) => o is not null) + 1;
                    Comprobar.Expect(a.End, last);
                }
                foreach (var e in used.Entries)
                {
                    a.Give(D.L(e.Key), D.L(e.Value));
                }
                Comprobar.Expect(a.End, 0L);
                Comprobar.Expect(a.Take(a.Capacity), 0L);
            }
        });
    }
}
