// Traducido de features/dungeons/domain/temple_maze.dart.
#nullable disable
namespace Worldloom.Features.Dungeons.Domain;


/// <summary>
/// Las galerías de una mazmorra (`mazmorras.md` §2.1): pasillos de dos
/// celdas en una cuadrícula de [size] × [size], distintos en cada una. Puro
/// y con la semilla: igual en todas las PC.
/// </summary>
public partial class TempleMaze
{
    public const long Size = 7;
    /// <summary>La columna por la que se entra y se sale.</summary>
    public const long Door = 3;
    public static readonly DartList<(long, long)> _dirs = DartList<(long, long)>.Unmodifiable(new (long, long)[] { (1L, 0L), (-1L, 0L), (0L, 1L), (0L, -1L) });
    public readonly DartSet<(long, long)> _links = new DartSet<(long, long)>();
    /// <summary>El camino del portal al fondo.</summary>
    public DartList<(long, long)> Path;
    /// <summary>Dónde está escondido el cofre chico.</summary>
    public (long, long) Nook = (0L, 0L);

    public TempleMaze(long seed)
    {
        var r = new DartRandom(D.Mod((seed * 2654435761L), 0x7fffffff));
        // Un árbol: siempre hay camino, y uno solo, del portal al fondo.
        var seen = DartSet<long>.Of(new long[] { _key(Door, 0L) });
        var stack = DartList<(long, long)>.Of(new (long, long)[] { (Door, 0L) });
        while (stack.IsNotEmpty)
        {
            var (a, b) = (((long, long))(object)stack.Last);
            var next = D.Build(new DartList<(long, long)>(), l1_ =>
            {
                foreach (var it2_ in _dirs)
                {
                    long da = it2_.Item1;
                    long db = it2_.Item2;
                    if (_in(a + da, b + db) && (!seen.Contains(_key(a + da, b + db))))
                    {
                        l1_.Add((a + da, b + db));
                    }
                }
            });
            if (next.IsEmpty)
            {
                stack.RemoveLast();
                continue;
            }
            (long, long) to = next[r.NextInt(next.Length)];
            var o3_ = _links;
            o3_.Add((_key(a, b), _key(to.Item1, to.Item2)));
            o3_.Add((_key(to.Item1, to.Item2), _key(a, b)));
            seen.Add(_key(to.Item1, to.Item2));
            stack.Add(to);
        }
        Path = _way((Door, 0L), (Door, Size - 1));
        // El rincón: el final sin salida más lejos de la luz del camino.
        var lit = D.Build(new DartSet<long>(), l4_ =>
        {
            foreach (var it5_ in Path)
            {
                long a = it5_.Item1;
                long b = it5_.Item2;
                l4_.Add(_key(a, b));
            }
        });
        long best = -1;
        for (long a = 0; a < Size; a++)
        {
            for (long b = 0; b < Size; b++)
            {
                if (lit.Contains(_key(a, b)) || (_doors(a, b) != 1))
                {
                    continue;
                }
                var w = _way((a, b), (Door, 0L));
                long dark = w.IndexWhere(((long, long) c) => lit.Contains(_key(c.Item1, c.Item2)));
                if (dark > best)
                {
                    best = dark;
                    Nook = (a, b);
                }
            }
        }
    }

    public static long _key(long a, long b)
    {
        return a * Size + b;
    }

    public static bool _in(long a, long b)
    {
        return a >= 0 && b >= 0 && a < Size && b < Size;
    }

    /// <summary>Si se pasa de (a, b) a la vecina (c, d).</summary>
    public bool Open(long a, long b, long c, long d)
    {
        return _links.Contains((_key(a, b), _key(c, d)));
    }

    public long _doors(long a, long b)
    {
        return _dirs.Where(((long, long) d) => Open(a, b, a + d.Item1, b + d.Item2)).Length;
    }

    public DartList<(long, long)> _way((long, long) from, (long, long) to)
    {
        var back = new DartMap<long, (long, long)>();
        var queue = DartList<(long, long)>.Of(new (long, long)[] { from });
        var seen = DartSet<long>.Of(new long[] { _key(from.Item1, from.Item2) });
        for (long i = 0; i < queue.Length; i++)
        {
            var (a, b) = queue[i];
            if (D.Eq((a, b), to))
            {
                break;
            }
            foreach (var it6_ in _dirs)
            {
                long da = it6_.Item1;
                long db = it6_.Item2;
                long c = a + da;
                long d = b + db;
                if ((!_in(c, d)) || (!Open(a, b, c, d)) || (!seen.Add(_key(c, d))))
                {
                    continue;
                }
                back[_key(c, d)] = (a, b);
                queue.Add((c, d));
            }
        }
        var @out = DartList<(long, long)>.Of(new (long, long)[] { to });
        while (!D.Eq((((long, long))(object)@out.Last), from))
        {
            @out.Add(back.Get(_key((((long, long))(object)@out.Last).Item1, (((long, long))(object)@out.Last).Item2)).Value);
        }
        return @out.Reversed.ToList();
    }

    /// <summary>
    /// Las antorchas del camino: (columna, fila, lado del muro). Cada tres
    /// pasos, contra un muro cerrado; lo oscuro no lleva a la salida.
    /// </summary>
    public DartList<(long, long, long, long)> Torches
    {
        get
        {
            DartList<(long, long, long, long)> @out = new DartList<(long, long, long, long)>();
            long since = 2;
            foreach (var it7_ in Path)
            {
                long a = it7_.Item1;
                long b = it7_.Item2;
                if ((++since) < 3)
                {
                    continue;
                }
                foreach (var it8_ in _dirs)
                {
                    long da = it8_.Item1;
                    long db = it8_.Item2;
                    bool portal = (a == Door) && ((b == 0) && db < 0 || (b == (Size - 1)) && db > 0);
                    if (portal || _in(a + da, b + db) && Open(a, b, a + da, b + db))
                    {
                        continue;
                    }
                    @out.Add((a, b, da, db));
                    since = 0L;
                    break;
                }
            }
            return @out;
        }
    }
}
