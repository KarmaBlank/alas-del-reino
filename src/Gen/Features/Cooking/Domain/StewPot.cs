// Traducido de features/cooking/domain/stew_pot.dart.
#nullable disable
namespace Worldloom.Features.Cooking.Domain;


/// <summary>
/// Una olla colgada sobre el fuego. Se echan los ingredientes a mano, de a
/// uno; se cocina sola y hay que revolver: si pasa mucho sin revolver, se
/// pega al fondo. El color va del agua clara al del plato, y el vapor sube
/// con la cocción.
///
/// Cocción: 0 recién echado; listo desde [readyAt], en su punto entre
/// [readyAt] y [perfectHi]; desde [overAt] se pasa (sale quemado).
/// </summary>
public partial class StewPot
{
    public const long MaxItems = 8;
    /// <summary>Segundos en estar listo desde el primer ingrediente, a fuego lleno.</summary>
    public const double SecondsToReady = 18.0;
    public const double ReadyAt = 1.0;
    public const double PerfectHi = 1.4;
    public const double OverAt = 1.9;
    /// <summary>Sin revolver, después de esto empieza a pegarse.</summary>
    public const double StickAfter = 7.0;
    /// <summary>Lo que se pega por segundo sin revolver.</summary>
    public const double StickRate = 0.08;
    /// <summary>Pegado desde esto, sale quemado; hasta [fineStuck], puede salir fino.</summary>
    public const double BurntStuck = 0.5;
    /// <summary>Pegado desde esto, sale quemado; hasta [fineStuck], puede salir fino.</summary>
    public const double FineStuck = 0.12;
    /// <summary>Un ingrediente frío baja la cocción esta fracción.</summary>
    public const double CoolPerItem = 0.15;
    /// <summary>Si un id es un pez (para `#pez`).</summary>
    public readonly System.Func<string, bool> IsFish;
    /// <summary>Lo echado, en orden.</summary>
    public readonly DartList<string> Added = new DartList<string>();
    public double Cook = 0.0;
    /// <summary>Lo pegado al fondo (0..1).</summary>
    public double Stuck = 0.0;
    /// <summary>Segundos desde la última revuelta.</summary>
    public double SinceStir = 0.0;
    /// <summary>Giro de la cuchara (rad): para verla dar vueltas.</summary>
    public double Spoon = 0.0;
    /// <summary>Cuánto calienta el fuego (1 lleno).</summary>
    public double Heat = 1.0;

    public StewPot(System.Func<string, bool> isFish = null)
    {
        isFish ??= _noFish;
        this.IsFish = isFish;
    }

    public static bool _noFish(string id)
    {
        return false;
    }

    public bool IsEmpty
    {
        get => Added.IsEmpty;
    }

    public bool Full
    {
        get => Added.Length >= MaxItems;
    }

    /// <summary>Echa [item]. false si ya está llena.</summary>
    public bool Add(string item)
    {
        if (Full)
        {
            return false;
        }
        Added.Add(item);
        Cook = System.Math.Max(0.0, Cook - CoolPerItem);
        return true;
    }

    /// <summary>Una revuelta (la cuchara da una vuelta).</summary>
    public void Stir(double radians = 1.5707963267948966)
    {
        Spoon += radians;
        SinceStir = 0.0;
    }

    public void Step(double dt)
    {
        if (IsEmpty || Heat <= 0L)
        {
            return;
        }
        Cook += (Heat * dt) / SecondsToReady;
        SinceStir += dt;
        if (SinceStir > StickAfter)
        {
            Stuck = System.Math.Min(1.0, Stuck + StickRate * Heat * dt);
        }
    }

    /// <summary>Cuántos de [key] (id o `#pez`) hay echados.</summary>
    public long CountOf(string key)
    {
        return (key == Dishes.FishTag) ? Added.Where(IsFish).Length : Added.Where((string a) => a == key).Length;
    }

    /// <summary>
    /// El plato que se arma con lo echado: el de la olla cuyos
    /// ingredientes estén todos, el que use más. null si ninguno.
    /// </summary>
    public DishDef Recipe
    {
        get
        {
            DishDef best = default;
            long bestN = 0;
            foreach (var d in Dishes.All)
            {
                if (d.Method != CookMethod.Pot)
                {
                    continue;
                }
                bool ok = d.Ingredients.Entries.Every((DartMapEntry<string, long> e) => CountOf(((string)(object)e.Key)) >= D.L(e.Value));
                if (!ok)
                {
                    continue;
                }
                long n = d.Ingredients.Values.Fold(0L, (long a, long b) => a + b);
                if (n > bestN)
                {
                    best = d;
                    bestN = n;
                }
            }
            return best;
        }
    }

    /// <summary>Lo echado que no es de la receta (lo que sobra).</summary>
    public long Extras
    {
        get
        {
            var d = Recipe;
            if (d is null)
            {
                return Added.Length;
            }
            long n = d.Ingredients.Values.Fold(0L, (long a, long b) => a + b);
            return Added.Length - n;
        }
    }

    /// <summary>Cómo sale si se sirve ahora.</summary>
    public DishGrade Grade
    {
        get
        {
            if ((Recipe is null) || Cook < ReadyAt)
            {
                return DishGrade.Raw;
            }
            if (Stuck >= BurntStuck || Cook >= OverAt)
            {
                return DishGrade.Burnt;
            }
            if (Cook <= PerfectHi && Stuck <= FineStuck && (Extras == 0))
            {
                return DishGrade.Fine;
            }
            return DishGrade.Normal;
        }
    }

    /// <summary>Lo que falta para la receta más cercana (para el aviso), o vacío.</summary>
    public DartMap<string, long> Missing
    {
        get
        {
            DartMap<string, long> best = default;
            foreach (var d in Dishes.All)
            {
                if (d.Method != CookMethod.Pot)
                {
                    continue;
                }
                var need = new DartMap<string, long>();
                foreach (var e in d.Ingredients.Entries)
                {
                    long left = D.L(e.Value) - CountOf(((string)(object)e.Key));
                    if (left > 0)
                    {
                        need[((string)(object)e.Key)] = left;
                    }
                }
                bool have = d.Ingredients.Keys.Any((string k) => CountOf(k) > 0);
                if (!have)
                {
                    continue;
                }
                if ((best is null) || _sum(need) < _sum(best))
                {
                    best = need;
                }
            }
            return best ?? new DartMap<string, long>();
        }
    }

    public static long _sum(DartMap<string, long> m)
    {
        return m.Values.Fold(0L, (long a, long b) => a + b);
    }

    /// <summary>Vapor (0..1): sube con la cocción.</summary>
    public double Steam
    {
        get => IsEmpty ? 0.0 : D.Clamp((double)(Cook / ReadyAt), 0.15, 1.0) * Heat;
    }

    /// <summary>
    /// Color del caldo (RGB 0..1): del agua al del plato, y más oscuro si se
    /// pega o se pasa.
    /// </summary>
    public (double, double, double) Color
    {
        get
        {
            (double, double, double) water = (0.55, 0.62, 0.66);
            var d = Recipe;
            long c = (d is { } t1_ ? ((long?)t1_.Color) : default(long?)) ?? 0xFF9A8A6AL;
            (double, double, double) target = ((double)((D.Shr(c, 16)) & 0xFF) / 255, (double)((D.Shr(c, 8)) & 0xFF) / 255, (double)(c & 0xFF) / 255);
            double t = IsEmpty ? 0.0 : D.Clamp((double)(Cook / ReadyAt), 0.0, 1.0);
            double r = water.Item1 + (target.Item1 - water.Item1) * t;
            double g = water.Item2 + (target.Item2 - water.Item2) * t;
            double b = water.Item3 + (target.Item3 - water.Item3) * t;
            double dark = D.Clamp((double)System.Math.Max(Stuck / BurntStuck, D.Clamp((double)((Cook - PerfectHi) / (OverAt - PerfectHi)), 0.0, 1.0)), 0.0, 1.0) * 0.6;
            r *= 1L - dark;
            g *= 1L - dark;
            b *= 1L - dark;
            return (r, g, b);
        }
    }

    /// <summary>Vacía la olla (al servir).</summary>
    public void Clear()
    {
        Added.Clear();
        Cook = 0.0;
        Stuck = 0.0;
        SinceStir = 0.0;
    }
}
