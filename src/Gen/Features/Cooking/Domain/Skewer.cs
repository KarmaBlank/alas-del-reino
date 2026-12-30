// Traducido de features/cooking/domain/skewer.dart.
#nullable disable
namespace Worldloom.Features.Cooking.Domain;


/// <summary>
/// Un pez o un trozo de carne en un palo sobre el fuego. Tiene
/// [sides] caras alrededor del palo; la que mira al fuego se cocina más
/// rápido y la de arriba casi nada. Se gira con la rueda o con E.
///
/// Cocción de una cara: 0 crudo, ~0,5 dorado, [perfectLo]..[perfectHi]
/// en su punto, desde [burntAt] quemado.
/// </summary>
public partial class Skewer
{
    public const long Sides = 8;
    /// <summary>Segundos en llegar al punto una cara de frente al fuego.</summary>
    public const double SecondsFacing = 8.0;
    /// <summary>
    /// Lo que se cocina la cara de arriba (fracción de la de abajo): el
    /// calor que sube alrededor.
    /// </summary>
    public const double Ambient = 0.18;
    public const double GoldenAt = 0.45;
    public const double PerfectLo = 0.85;
    public const double PerfectHi = 1.35;
    public const double BurntAt = 1.55;
    /// <summary>Las caras que todavía están crudas no dejan sacarlo como plato.</summary>
    public const double RawBelow = 0.6;
    /// <summary>Rapidez del giro (rad/s) al girar con la rueda o la tecla.</summary>
    public const double TurnSpeed = 7.0;
    /// <summary>Lo ensartado (id del pez o `carne`).</summary>
    public readonly string Food;
    /// <summary>Lo que sale.</summary>
    public readonly DishDef Dish;
    /// <summary>Cocción de cada cara.</summary>
    public readonly DartList<double> Cook = DartList<double>.Filled(Sides, 0.0);
    /// <summary>Giro del palo (rad). Con 0 la cara 0 mira al fuego (abajo).</summary>
    public double Angle = 0.0;
    /// <summary>Giro que falta dar (se da de a poco: se ve girar).</summary>
    public double _turnLeft = 0.0;
    /// <summary>Cuánto calienta el fuego (1 lleno; 0 apagado).</summary>
    public double Heat = 1.0;

    public Skewer(string food, DishDef dish)
    {
        this.Food = food;
        this.Dish = dish;
    }

    /// <summary>Gira [radians] (positivo: hacia adelante).</summary>
    public void Turn(double radians)
    {
        _turnLeft += radians;
    }

    /// <summary>Un cuarto de vuelta (E).</summary>
    public void QuarterTurn()
    {
        Turn(System.Math.PI / 2L);
    }

    /// <summary>
    /// Hacia dónde mira la cara [i] respecto del fuego: 1 de frente, -1
    /// arriba.
    /// </summary>
    public double Facing(long i)
    {
        return System.Math.Cos(Angle + ((i * 2 * System.Math.PI) / Sides));
    }

    /// <summary>Lo que calienta la cara [i] (fracción de la de frente).</summary>
    public double HeatOf(long i)
    {
        double f = System.Math.Max(0.0, Facing(i));
        return Ambient + (1L - Ambient) * D.Pow(f, 1.5);
    }

    public void Step(double dt)
    {
        if (_turnLeft != 0)
        {
            double most = TurnSpeed * dt;
            double d = D.Clamp((double)_turnLeft, -most, most);
            Angle += d;
            _turnLeft -= d;
            if (System.Math.Abs(_turnLeft) < 1e-6)
            {
                _turnLeft = 0.0;
            }
        }
        if (Heat <= 0L)
        {
            return;
        }
        for (long i = 0; i < Sides; i++)
        {
            Cook[i] += (HeatOf(i) * Heat * dt) / SecondsFacing;
        }
    }

    public double Least
    {
        get => Cook.Reduce(System.Math.Min);
    }

    public double Most
    {
        get => Cook.Reduce(System.Math.Max);
    }

    /// <summary>
    /// La cara más cocida mirando al fuego chisporrotea y gotea grasa: más
    /// cerca de quemarse, más.
    /// </summary>
    public double Sizzle
    {
        get
        {
            double s = 0.0;
            for (long i = 0; i < Sides; i++)
            {
                if (Facing(i) < 0.5)
                {
                    continue;
                }
                s = System.Math.Max(s, D.Clamp((double)(Cook[i] / PerfectLo), 0.0, 1.6));
            }
            return s * Heat;
        }
    }

    /// <summary>Cómo sale si se saca ahora.</summary>
    public DishGrade Grade
    {
        get
        {
            if (Most >= BurntAt)
            {
                return DishGrade.Burnt;
            }
            if (Least < RawBelow)
            {
                return DishGrade.Raw;
            }
            if (Least >= PerfectLo && Most <= PerfectHi)
            {
                return DishGrade.Fine;
            }
            return DishGrade.Normal;
        }
    }

    /// <summary>En qué punto está una cara (para el color y el texto).</summary>
    public static global::Worldloom.Features.Cooking.Domain.Doneness DonenessOf(double c)
    {
        return (c >= BurntAt) ? global::Worldloom.Features.Cooking.Domain.Doneness.Burnt : (c >= PerfectLo) ? global::Worldloom.Features.Cooking.Domain.Doneness.Perfect : (c >= GoldenAt) ? global::Worldloom.Features.Cooking.Domain.Doneness.Golden : global::Worldloom.Features.Cooking.Domain.Doneness.Raw;
    }

    /// <summary>
    /// El punto de toda la pieza: la cara más quemada manda, si no la más
    /// cruda.
    /// </summary>
    public global::Worldloom.Features.Cooking.Domain.Doneness Doneness
    {
        get => (Most >= BurntAt) ? global::Worldloom.Features.Cooking.Domain.Doneness.Burnt : (Least >= PerfectLo) ? global::Worldloom.Features.Cooking.Domain.Doneness.Perfect : (Least >= GoldenAt) ? global::Worldloom.Features.Cooking.Domain.Doneness.Golden : global::Worldloom.Features.Cooking.Domain.Doneness.Raw;
    }

    /// <summary>
    /// Color de una cara con cocción [c] ([fish]: carne blanca de pez;
    /// si no, carne roja). RGB 0..1.
    /// </summary>
    public static (double, double, double) ColorOf(double c, bool fish, long? rawColor = default)
    {
        // Crudo: el pez claro, la carne rosada; un cultivo, su propio color
        // (`fauna_por_planeta.md` §4).
        (double, double, double) raw = (rawColor is not null) ? ((double)((D.Shr(rawColor.Value, 16)) & 0xff) / 255, (double)((D.Shr(rawColor.Value, 8)) & 0xff) / 255, (double)(rawColor.Value & 0xff) / 255) : fish ? (0.78, 0.72, 0.70) : (0.78, 0.36, 0.36);
        (double, double, double) golden = (0.86, 0.62, 0.30);
        (double, double, double) perfect = (0.62, 0.36, 0.14);
        (double, double, double) burnt = (0.10, 0.07, 0.05);
        (double, double, double) mix((double, double, double) a, (double, double, double) b, double t)
        {
            return (a.Item1 + (b.Item1 - a.Item1) * t, a.Item2 + (b.Item2 - a.Item2) * t, a.Item3 + (b.Item3 - a.Item3) * t);
        }
        if (c <= GoldenAt)
        {
            return mix(raw, golden, D.Clamp((double)(c / GoldenAt), 0.0, 1.0));
        }
        if (c <= PerfectLo)
        {
            return mix(golden, perfect, (c - GoldenAt) / (PerfectLo - GoldenAt));
        }
        if (c <= PerfectHi)
        {
            return perfect;
        }
        return mix(perfect, burnt, D.Clamp((double)((c - PerfectHi) / (BurntAt - PerfectHi)), 0.0, 1.0));
    }
}

public sealed partial class Doneness : DartEnum
{
    public static readonly Doneness Raw = new("raw", 0);
    public static readonly Doneness Golden = new("golden", 1);
    public static readonly Doneness Perfect = new("perfect", 2);
    public static readonly Doneness Burnt = new("burnt", 3);

    public static readonly DartList<Doneness> Values = DartList<Doneness>.Unmodifiable(new Doneness[] { Raw, Golden, Perfect, Burnt });

    private Doneness(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}
public static partial class SkewerLib
{

    public static string DonenessLabel(Doneness d)
    {
        return ((string)(d switch
        {
            var c1_ when c1_ == Doneness.Raw => "crudo",
            var c2_ when c2_ == Doneness.Golden => "dorándose",
            var c3_ when c3_ == Doneness.Perfect => "en su punto",
            var c4_ when c4_ == Doneness.Burnt => "quemado",
        }));
    }
}
