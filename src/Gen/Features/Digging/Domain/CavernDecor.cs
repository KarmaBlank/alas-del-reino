// Traducido de features/digging/domain/cavern_decor.dart.
#nullable disable
namespace Worldloom.Features.Digging.Domain;


/// <summary>
/// Lo que adorna la sala del fondo de una cueva (`picar.md` §15.3): la
/// poza, la cascada y dónde van las flores de cueva. Sale solo de la
/// esfera de la sala (que sale de la semilla): igual en todas las PCs,
/// sin guardar nada. Dart puro.
/// </summary>
public partial class CavernDecor
{
    /// <summary>
    /// Una esfera más grande que esto es una sala (los túneles llegan a
    /// [DigCaves.maxRadius]; la sala más chica, 1,2 × 1,7 = 2,04).
    /// </summary>
    public const double HallFrom = 1.95;
    /// <summary>Salas con poza.</summary>
    public const double PoolOdds = 0.7;
    /// <summary>
    /// La poza, sobre el piso de la sala: × el medio alto (en una sala de
    /// 6 × 4 u, 0,4 u de hondo al medio y 2,6 u de radio: ~0,44 del ancho;
    /// con 0,22 llenaba dos tercios del piso y desde la orilla de la sala
    /// no se la veía entera).
    /// </summary>
    public const double PoolLevel = 0.1;
    /// <summary>
    /// El disco de la poza llega a esto × donde el agua toca la roca: la
    /// orilla se funde antes (`lake.fmat`) y el corte con la piedra
    /// queda casi transparente (con 1,04 se leía un disco recortado).
    /// </summary>
    public const double PoolReach = 1.1;
    /// <summary>
    /// La cascada cae del techo a esta distancia del eje (× el ancho):
    /// adentro de la poza, cerca de su orilla.
    /// </summary>
    public const double FallAcross = 0.36;
    /// <summary>
    /// Lo que la cascada nace adentro de la roca del techo (u): sale de
    /// una grieta.
    /// </summary>
    public const double FallTuck = 0.3;
    /// <summary>Ancho de la cascada (u).</summary>
    public const double MinFallWidth = 0.9;
    /// <summary>Ancho de la cascada (u).</summary>
    public const double MaxFallWidth = 1.4;
    /// <summary>Flores por sala.</summary>
    public const long MinFlowers = 6;
    /// <summary>Flores por sala.</summary>
    public const long MaxFlowers = 10;
    /// <summary>
    /// Cuánto se aparta la cascada (rad, a cada lado) de quedar justo
    /// enfrente de la entrada.
    /// </summary>
    public const double FallSpread = 0.6;
    /// <summary>La esfera de la sala.</summary>
    public readonly DigOp Hall;
    /// <summary>
    /// La poza: centro (a [poolLevel] sobre el piso) y radio; null si la
    /// sala no tiene.
    /// </summary>
    public readonly (Vector3 Center, double Radius)? Pool;
    /// <summary>La cascada: de arriba (en la pared) hasta la poza; vacía si no hay.</summary>
    public readonly DartList<Vector3> Fall;
    public readonly double FallWidth;
    /// <summary>
    /// Dónde va cada flor de cueva (su pie, sobre el piso de la sala) y
    /// hacia dónde mira (hacia el centro de la sala).
    /// </summary>
    public readonly DartList<(Vector3 At, Vector3 Up)> Flowers;

    public struct CtorPrivate { }
    public CavernDecor(CtorPrivate _, DigOp hall, (Vector3 Center, double Radius)? pool, DartList<Vector3> fall, double fallWidth, DartList<(Vector3 At, Vector3 Up)> flowers)
    {
        this.Hall = hall;
        this.Pool = pool;
        this.Fall = fall;
        this.FallWidth = fallWidth;
        this.Flowers = flowers;
    }

    /// <summary>
    /// Si [op] es la sala de una cueva (las esferas de paso de las bocas
    /// grandes y los barrancos, con fuerza [DigCaves.passage], no).
    /// </summary>
    public static bool IsHall(DigOp op)
    {
        return (op.Kind == DigOpKind.Carve) && op.Radius > HallFrom && (op.Amount == 0);
    }

    /// <summary>
    /// Hacia dónde entra el túnel a la sala [hall] (horizontal, desde su
    /// centro): la primera esfera del túnel antes de la sala, en [natural]
    /// (las esferas de las cuevas en orden), que queda fuera de ella. Null
    /// si no se halla.
    /// </summary>
    public static Vector3 EntranceOf(DartList<DigOp> natural, DigOp hall)
    {
        long i = natural.IndexOf(hall);
        if (i < 0)
        {
            return null;
        }
        var up = hall.Center.Normalized();
        for (long k = i - 1; k >= 0 && k >= i - 40; k--)
        {
            var o = natural[k];
            if (IsHall(o))
            {
                break;
            }
            if (o.Center.DistanceTo(hall.Center) < hall.Radius + 0.3)
            {
                continue;
            }
            var dir = o.Center - hall.Center;
            dir.Sub(up * dir.Dot(up));
            if (dir.Length2 < 1e-6)
            {
                return null;
            }
            dir.Normalize();
            return dir;
        }
        return null;
    }

    /// <summary>
    /// El adorno de la sala [hall]. Con [entrance] (de [entranceOf]) la
    /// cascada cae enfrente de la entrada (± [fallSpread]): se la ve al
    /// entrar, al otro lado de la sala. Las flores no dependen de ella.
    /// Hacia dónde cae la cascada de [hall] desde el eje (horizontal), o
    /// null si la sala no tiene poza: lo mismo que usa [of], para que la
    /// forma de la sala ([DigCaves.hallShape]) no la tape.
    /// </summary>
    public static Vector3 FallOut(DigOp hall, Vector3 entrance = null)
    {
        var r = new DartRandom(HashOf(hall.Center));
        if (r.NextDouble() >= PoolOdds)
        {
            return null;
        }
        var (e1, e2) = Axes(hall.Center.Normalized());
        return _out(r.NextDouble() * 2L * System.Math.PI, e1, e2, entrance);
    }

    public static Vector3 _out(double a, Vector3 e1, Vector3 e2, Vector3 entrance)
    {
        if (entrance is null)
        {
            return (e1 * System.Math.Cos(a)) + (e2 * System.Math.Sin(a));
        }
        // Enfrente de la entrada, corrida al azar hasta ± fallSpread.
        double b = System.Math.Atan2(-entrance.Dot(e2), -entrance.Dot(e1)) + ((a / System.Math.PI) - 1L) * FallSpread;
        return (e1 * System.Math.Cos(b)) + (e2 * System.Math.Sin(b));
    }

    /// <summary>
    /// Las operaciones de la forma de [hall] ([DigCaves.hallShape]): las que
    /// le siguen en [natural] cerca de ella.
    /// </summary>
    public static DartList<DigOp> ShapeOf(DartList<DigOp> natural, DigOp hall)
    {
        long i = natural.IndexOf(hall);
        DartList<DigOp> @out = new DartList<DigOp>();
        if (i < 0)
        {
            return @out;
        }
        double near = hall.Radius * 1.4;
        for (long k = i + 1; k < natural.Length; k++)
        {
            var o = natural[k];
            if (IsHall(o) || o.Center.DistanceTo(hall.Center) > near)
            {
                break;
            }
            @out.Add(o);
        }
        return @out;
    }

    public static CavernDecor Of(DigOp hall, Vector3 entrance = null, DartList<DigOp> shape = null)
    {
        shape ??= new DartList<DigOp>();
        var r = new DartRandom(HashOf(hall.Center));
        var c = hall.Center;
        // A lo ancho y de alto: la caverna es un elipsoide aplanado.
        double big = hall.Radius;
        double tall = hall.Rise;
        var up = c.Normalized();
        var (e1, e2) = Axes(up);
        var bottom = c - (up * tall);
        double wall(double h)
        {
            return (big / tall) * System.Math.Sqrt(System.Math.Max(0.0, 2L * tall * h - h * h));
        }
        bool hasPool = r.NextDouble() < PoolOdds;
        (Vector3 Center, double Radius)? pool = default;
        DartList<Vector3> fall = new DartList<Vector3>();
        double width = 0.0;
        if (hasPool)
        {
            double level = PoolLevel * tall;
            pool = (Center: bottom + (up * level), Radius: wall(level) * PoolReach);
            // La cascada cae a plomo desde una grieta del techo hasta la poza,
            // cerca de su orilla (en una sala de 4 u, ~6,6 u de caída).
            var @out = _out(r.NextDouble() * 2L * System.Math.PI, e1, e2, entrance);
            width = MinFallWidth + (MaxFallWidth - MinFallWidth) * r.NextDouble();
            const long rows = 14;
            double across = FallAcross * big;
            double top = tall + hall.Drop(across) + FallTuck;
            for (long i = 0; i <= rows; i++)
            {
                double h = top + (level - top) * ((double)i / rows);
                fall.Add(bottom + (up * h) + (@out * across));
            }
        }
        // Las flores: en el piso, alrededor de la poza (fuera del agua).
        long n = MinFlowers + r.NextInt(MaxFlowers - MinFlowers + 1);
        DartList<(Vector3 At, Vector3 Up)> flowers = new DartList<(Vector3 At, Vector3 Up)>();
        double inner = (pool is null) ? big * 0.2 : pool.Value.Radius * 1.1;
        double outer = big * 0.84;
        // Las columnas de la sala (sumas): ninguna flor adentro.
        var columns = D.Build(new DartList<DigOp>(), l1_ =>
        {
            foreach (var o in shape)
            {
                if (o.Kind == DigOpKind.Add)
                {
                    l1_.Add(o);
                }
            }
        });
        for (long k = 0, tries = 0; k < n && tries < n * 4; tries++)
        {
            double a = r.NextDouble() * 2L * System.Math.PI;
            double rho = inner + (outer - inner) * r.NextDouble();
            double h = tall - hall.Drop(rho);
            var onWall = bottom + (up * h) + (((e1 * System.Math.Cos(a)) + (e2 * System.Math.Sin(a))) * rho);
            // Apenas hacia adentro (que el pie no quede en la piedra).
            var at = onWall + ((c - onWall) * 0.02);
            if (columns.Any((DigOp o) => o.Center.DistanceTo(at) < o.Radius + 0.3))
            {
                continue;
            }
            // Derecha sobre la pared (su normal hacia adentro): en la caverna
            // aplanada, hacia el centro quedaba muy tumbada en la orilla.
            var rel = at - c;
            double v = rel.Dot(up);
            var @out = ((rel - (up * v)) / (big * big)) + (up * (v / (tall * tall)));
            flowers.Add((At: at, Up: D.Also(-@out, o2_ => { o2_.Normalize(); })));
            k++;
        }
        return new CavernDecor(default(CavernDecor.CtorPrivate), hall, pool, fall, width, flowers);
    }

    /// <summary>Dos ejes tangentes a [up].</summary>
    public static (Vector3, Vector3) Axes(Vector3 up)
    {
        Vector3 helper = (System.Math.Abs(up.Y) < 0.9) ? Vector3.Create(0.0, 1.0, 0.0) : Vector3.Create(1.0, 0.0, 0.0);
        var e1 = up.Cross(helper);
        e1.Normalize();
        var e2 = up.Cross(e1);
        e2.Normalize();
        return (e1, e2);
    }

    /// <summary>Semilla de una esfera: su centro a 1 cm (no depende del orden).</summary>
    public static long HashOf(Vector3 c)
    {
        long h = 0x51ED270B;
        foreach (double x in DartList<double>.Of(new double[] { c.X, c.Y, c.Z }))
        {
            h = (h * 31 + D.Round((x * 100L))) & 0x3FFFFFFF;
        }
        return h;
    }

    /// <summary>
    /// Si alguna operación de [carved] (lo que picó o sumó el jugador)
    /// toca la sala: su agua se va (§15.3).
    /// </summary>
    public bool TouchedBy(IEnumerable<DigOp> carved)
    {
        foreach (var o in carved)
        {
            if (Hall.CarveDistance(o.X, o.Y, o.Z) < o.Radius)
            {
                return true;
            }
        }
        return false;
    }
}
