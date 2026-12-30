// Traducido de features/storage/domain/chest_stacks.dart.
#nullable disable
namespace Worldloom.Features.Storage.Domain;


/// <summary>
/// Apilar cofres (`inventario.md` §7). Dart puro: la construcción lo
/// llama al colocar y la UI al abrir una pila.
/// </summary>
public static partial class ChestStacks
{
    /// <summary>Hasta cuántos de alto.</summary>
    public const long MaxHeight = 4;
    /// <summary>
    /// Dos cofres están en la misma columna si sus centros están a menos
    /// de esto (× el radio del cofre).
    /// </summary>
    public const double SameColumn = 0.6;
    /// <summary>Agarre: apuntar a menos de esto (× el radio) de una columna apila.</summary>
    public const double Grab = 1.4;

    /// <summary>
    /// Las columnas de [chests]: cada una de abajo arriba. Las columnas
    /// salen en el orden del primer cofre de cada una en [chests].
    /// </summary>
    public static DartList<DartList<(double H, long Id, double X, double Yaw, double Z)>> Columns(DartList<(double H, long Id, double X, double Yaw, double Z)> chests, double radius)
    {
        DartList<DartList<(double H, long Id, double X, double Yaw, double Z)>> cols = new DartList<DartList<(double H, long Id, double X, double Yaw, double Z)>>();
        double lim = radius * SameColumn;
        foreach ((double H, long Id, double X, double Yaw, double Z) c in chests)
        {
            DartList<(double H, long Id, double X, double Yaw, double Z)> home = default;
            foreach (var col in cols)
            {
                (double H, long Id, double X, double Yaw, double Z) b = (((double H, long Id, double X, double Yaw, double Z))(object)col.First);
                if (System.Math.Abs((b.X - c.X)) < lim && System.Math.Abs((b.Z - c.Z)) < lim)
                {
                    home = col;
                    break;
                }
            }
            if (home is null)
            {
                cols.Add(DartList<(double H, long Id, double X, double Yaw, double Z)>.Of(new (double H, long Id, double X, double Yaw, double Z)[]
                {
                    c,
                }));
            }
            else
            {
                home.Add(c);
            }
        }
        foreach (var col in cols)
        {
            col.Sort(((double H, long Id, double X, double Yaw, double Z) a, (double H, long Id, double X, double Yaw, double Z) b) =>
            {
                long d = D.Compare(a.H, b.H);
                return (d != 0) ? d : D.Compare(a.Id, b.Id);
            });
        }
        return cols;
    }

    /// <summary>La columna donde está el cofre [id] (de abajo arriba), o solo él.</summary>
    public static DartList<(double H, long Id, double X, double Yaw, double Z)> ColumnOf(long id, DartList<(double H, long Id, double X, double Yaw, double Z)> chests, double radius)
    {
        foreach (var col in Columns(chests, radius: radius))
        {
            if (col.Any(((double H, long Id, double X, double Yaw, double Z) c) => c.Id == id))
            {
                return col;
            }
        }
        return new DartList<(double H, long Id, double X, double Yaw, double Z)>();
    }

    /// <summary>
    /// Si colocar un cofre apuntando a ([x], [z]) lo apila: misma posición
    /// y giro que la columna más cercana, sobre su tapa. null si no hay
    /// columna a mano o ya está llena ([maxHeight]).
    /// </summary>
    public static (long Below, double H, double X, double Yaw, double Z)? Snap(DartList<(double H, long Id, double X, double Yaw, double Z)> chests, double x, double z, double radius, double height)
    {
        (long Below, double H, double X, double Yaw, double Z)? best = default;
        double bestD = DartDouble.Infinity;
        foreach (var col in Columns(chests, radius: radius))
        {
            if (col.Length >= MaxHeight)
            {
                continue;
            }
            (double H, long Id, double X, double Yaw, double Z) top = (((double H, long Id, double X, double Yaw, double Z))(object)col.Last);
            double dx = top.X - x;
            double dz = top.Z - z;
            double d = dx * dx + dz * dz;
            double lim = radius * Grab;
            if (d > lim * lim || d >= bestD)
            {
                continue;
            }
            bestD = d;
            best = (Below: top.Id, H: top.H + height, X: top.X, Yaw: top.Yaw, Z: top.Z);
        }
        return best;
    }

    /// <summary>
    /// Si [id] tiene otro cofre encima (no se desarma: «Saca primero el de
    /// arriba»).
    /// </summary>
    public static bool HasAbove(long id, DartList<(double H, long Id, double X, double Yaw, double Z)> chests, double radius)
    {
        var col = ColumnOf(id, chests, radius: radius);
        return col.IsNotEmpty && ((((double H, long Id, double X, double Yaw, double Z))(object)col.Last).Id != id);
    }
}
