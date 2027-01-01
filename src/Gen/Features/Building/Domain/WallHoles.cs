// Traducido de features/building/domain/wall_holes.dart.
#nullable disable
namespace Worldloom.Features.Building.Domain;


/// <summary>
/// Paredes editables (`construccion_v3.md` §5): la rejilla de huecos de
/// una pared. Dart puro.
///
/// La máscara `m` de la pieza guarda, en sus 16 bits bajos, qué cuadros
/// están abiertos (bit `fila * 4 + columna`; la fila 0 abajo, la columna
/// 0 a la −x de la pieza) y, en los 16 siguientes, cuáles de esos huecos
/// llevan vidrio.
/// </summary>
public static partial class WallHoles
{
    public const long Cols = 4;
    /// <summary>Las paredes que se pueden abrir.</summary>
    public static readonly DartSet<string> Holeable = DartSet<string>.Of(new string[] { Pieces.Pared, Pieces.ParedPiedra, Pieces.ParedSillar, Pieces.ParedLadrillo, Pieces.ParedAdobe, Pieces.MediaPared, Pieces.MediaParedSillar, Pieces.ParedTroncos, Pieces.MediaParedTroncos, Pieces.MediaParedAdobe });
    /// <summary>Ancho y alto de un cuadro, en unidades de modelo.</summary>
    public const double CellW = 0.1;
    public const double CellH = 0.105;

    public static bool CanHole(string type)
    {
        return Holeable.Contains(type);
    }

    /// <summary>Filas de la rejilla: 4 en una pared entera, 2 en una media.</summary>
    public static long RowsOf(string type)
    {
        return (((Pieces.Of(type) is { } t1_ ? ((double?)t1_.ModelHeight) : default(double?)) ?? BaseRules.ModelLevel) > BaseRules.ModelLevel * 0.75) ? 4L : 2L;
    }

    public static long Holes(long mask)
    {
        return mask & 0xFFFF;
    }

    public static long Glass(long mask)
    {
        return ((D.Shr(mask, 16)) & 0xFFFF) & Holes(mask);
    }

    public static long Bit(long row, long col)
    {
        return D.Shl(1L, (row * Cols + col));
    }

    /// <summary>
    /// El cuadro (fila, columna) de un punto de la pared en unidades de
    /// modelo ([along] a lo largo, de −0,2 a 0,2; [y] desde el pie), o null
    /// si cae afuera.
    /// </summary>
    public static (long, long)? CellAt(string type, double along, double y)
    {
        long rows = RowsOf(type);
        long col = D.Floor(((along + (BaseRules.ModelCell / 2L)) / CellW));
        long row = D.Floor((y / CellH));
        if (col < 0 || col >= Cols || row < 0 || row >= rows)
        {
            return null;
        }
        return (row, col);
    }

    /// <summary>
    /// Por qué no vale la máscara [mask] en una pared [type], o null.
    ///
    /// No se puede dejar una fila o una columna entera sin material (la
    /// pared se partiría), ni un pedazo suelto (cuadros con material que
    /// no se tocan de lado con el resto).
    /// </summary>
    public static string Why(string type, long mask)
    {
        if (!CanHole(type))
        {
            return "Esa pieza no se abre";
        }
        long rows = RowsOf(type);
        long h = Holes(mask);
        if ((D.Shr(h, (rows * Cols))) != 0)
        {
            return "Fuera de la pared";
        }
        const string fall = "El hueco es demasiado grande";
        for (long r = 0; r < rows; r++)
        {
            bool all = true;
            for (long c = 0; c < Cols && all; c++)
            {
                all = (h & Bit(r, c)) != 0;
            }
            if (all)
            {
                return fall;
            }
        }
        for (long c = 0; c < Cols; c++)
        {
            bool all = true;
            for (long r = 0; r < rows && all; r++)
            {
                all = (h & Bit(r, c)) != 0;
            }
            if (all)
            {
                return fall;
            }
        }
        // Lo que queda con material, de una pieza.
        var solid = D.Build(new DartSet<long>(), l2_ =>
        {
            for (long r = 0; r < rows; r++)
            {
                for (long c = 0; c < Cols; c++)
                {
                    if ((h & Bit(r, c)) == 0)
                    {
                        l2_.Add(r * Cols + c);
                    }
                }
            }
        });
        var seen = DartSet<long>.Of(new long[] { D.L(solid.First) });
        var todo = DartList<long>.Of(new long[] { D.L(solid.First) });
        while (todo.IsNotEmpty)
        {
            long k = todo.RemoveLast();
            long r = D.DivInt(k, Cols);
            long c = D.Mod(k, Cols);
            foreach (var it3_ in DartList<(long, long)>.Unmodifiable(new (long, long)[] { (1L, 0L), (-1L, 0L), (0L, 1L), (0L, -1L) }))
            {
                long dr = it3_.Item1;
                long dc = it3_.Item2;
                long rr = r + dr;
                long cc = c + dc;
                if (rr < 0 || rr >= rows || cc < 0 || cc >= Cols)
                {
                    continue;
                }
                long n = rr * Cols + cc;
                if (solid.Contains(n) && seen.Add(n))
                {
                    todo.Add(n);
                }
            }
        }
        if (seen.Length != solid.Length)
        {
            return fall;
        }
        return null;
    }

    /// <summary>
    /// Lo que cuesta pasar de [from] a [to] en una pared [type]: abrir es
    /// gratis; cerrar un cuadro, un cuarto del material principal de la
    /// pared (redondeado arriba); vidrio, 1 por cuadro nuevo.
    /// </summary>
    public static DartMap<string, long> Cost(string type, long from, long to)
    {
        var def = Pieces.Of(type);
        if ((def is null) || def.Cost.IsEmpty)
        {
            return new DartMap<string, long>();
        }
        long closed = Holes(from) & (~Holes(to));
        long newGlass = Glass(to) & (~Glass(from));
        var @out = new DartMap<string, long>();
        long n = _count(closed);
        if (n > 0)
        {
            var main = ((DartMapEntry<string, long>)(object)def.Cost.Entries.First);
            @out[((string)(object)main.Key)] = n * (D.DivInt((D.L(main.Value) + 3), 4));
        }
        long g = _count(newGlass);
        if (g > 0)
        {
            @out["vidrio"] = g;
        }
        return @out;
    }

    public static long _count(long bits)
    {
        long n = 0;
        for (long b = bits; b != 0; b &= b - 1)
        {
            n++;
        }
        return n;
    }
}
