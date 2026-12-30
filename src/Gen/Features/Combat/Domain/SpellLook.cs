// Traducido de features/combat/domain/spell_look.dart.
#nullable disable
namespace Worldloom.Features.Combat.Domain;


/// <summary>La forma de los efectos de un hechizo (`combate.md` §18.31).</summary>
public sealed partial class SpellShape : DartEnum
{
    public static readonly SpellShape Fire = new("fire", 0);
    public static readonly SpellShape Ice = new("ice", 1);
    public static readonly SpellShape Water = new("water", 2);
    public static readonly SpellShape Zap = new("zap", 3);
    public static readonly SpellShape Earth = new("earth", 4);
    public static readonly SpellShape Heal = new("heal", 5);
    public static readonly SpellShape Ward = new("ward", 6);
    public static readonly SpellShape Wind = new("wind", 7);

    public static readonly DartList<SpellShape> Values = DartList<SpellShape>.Unmodifiable(new SpellShape[] { Fire, Ice, Water, Zap, Earth, Heal, Ward, Wind });

    private SpellShape(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>
/// Cómo se ve un hechizo en sus cinco momentos (§18.31): la carga, el
/// disparo, la estela y el impacto. Dart puro: los números y los topes;
/// el color lo pone la vista.
///
/// §18.32: el impacto suma una cúpula del color que se infla ([dome]),
/// las motas salen alargadas y cada elemento su forma: el rayo cae del
/// cielo, el hielo brota en astillas, el agua salpica en columna.
/// </summary>
public partial class SpellLook
{
    /// <summary>
    /// El círculo que se abre delante de la mano al soltar: radio (u) y
    /// tiempo (s).
    /// </summary>
    public const double CastRing = 0.22;
    /// <summary>
    /// El círculo que se abre delante de la mano al soltar: radio (u) y
    /// tiempo (s).
    /// </summary>
    public const double CastRingTime = 0.3;
    /// <summary>
    /// Lo más que suman las chispas de un impacto: el estallido grande (40)
    /// y su centro (18) no cuentan; las motas del elemento sí.
    /// </summary>
    public const long MaxMotes = 24;
    /// <summary>Chispas del destello al soltar.</summary>
    public const long FlashSparks = 6;
    public const double FlashTime = 0.2;
    public static readonly DartMap<string, SpellLook> _all = new DartMap<string, SpellLook>
    {
        { Spells.Fuego, new SpellLook(SpellShape.Fire, ring: 1.3, ringTime: 0.45, light: 7.0, lightTime: 0.45, motes: 18L, dome: 0.9, domeTime: 0.4) },
        { Spells.Hielo, new SpellLook(SpellShape.Ice, ring: 1.3, ringTime: 0.5, light: 6.0, lightTime: 0.4, motes: 16L, dome: 0.95, domeTime: 0.45) },
        { Spells.Agua, new SpellLook(SpellShape.Water, ring: 1.8, ringTime: 0.6, light: 5.0, lightTime: 0.35, motes: 24L, dome: 1.05, domeTime: 0.5) },
        { Spells.Rayo, new SpellLook(SpellShape.Zap, ring: 0.9, ringTime: 0.3, light: 9.0, lightTime: 0.2, motes: 12L, dome: 0.55, domeTime: 0.22) },
        { Spells.Tierra, new SpellLook(SpellShape.Earth, ring: 2.0, ringTime: 0.6, motes: 20L, dome: 1.1, domeTime: 0.5) },
        { Spells.Curar, new SpellLook(SpellShape.Heal, ring: 1.1, ringTime: 0.7, light: 4.0, lightTime: 0.5, motes: 18L) },
        { Spells.Sanar, new SpellLook(SpellShape.Heal, ring: 1.1, ringTime: 0.7, light: 4.0, lightTime: 0.5, motes: 18L) },
        { Spells.Vigor, new SpellLook(SpellShape.Ward, ring: 1.1, ringTime: 0.7, light: 4.0, lightTime: 0.5, motes: 18L) },
        { Spells.Aura, new SpellLook(SpellShape.Ward, ring: 1.1, ringTime: 0.7, light: 4.0, lightTime: 0.5, motes: 18L) },
        { Spells.Impulso, new SpellLook(SpellShape.Wind, ring: 1.5, ringTime: 0.55, motes: 16L, dome: 0.9, domeTime: 0.45) },
        { Spells.Soplo, new SpellLook(SpellShape.Wind, ring: 0.9, ringTime: 0.35, motes: 8L) },
        { Spells.PasoFugaz, new SpellLook(SpellShape.Wind, ring: 0.9, ringTime: 0.35, motes: 10L) },
        { Spells.CaidaLenta, new SpellLook(SpellShape.Wind, ring: 0.9, ringTime: 0.35, motes: 10L) },
    };
    public readonly SpellShape Shape;
    /// <summary>Radio al que se abre el anillo del impacto (u) y cuánto tarda (s).</summary>
    public readonly double Ring;
    /// <summary>Radio al que se abre el anillo del impacto (u) y cuánto tarda (s).</summary>
    public readonly double RingTime;
    /// <summary>Alcance de la luz del impacto (u; 0 sin luz) y cuánto dura (s).</summary>
    public readonly double Light;
    /// <summary>Alcance de la luz del impacto (u; 0 sin luz) y cuánto dura (s).</summary>
    public readonly double LightTime;
    /// <summary>Motas propias del elemento en el impacto.</summary>
    public readonly long Motes;
    /// <summary>Radio al que se infla la cúpula del impacto (u) y cuánto tarda (s).</summary>
    public readonly double Dome;
    /// <summary>Radio al que se infla la cúpula del impacto (u) y cuánto tarda (s).</summary>
    public readonly double DomeTime;

    public SpellLook(SpellShape shape, double ring, double ringTime, double light = 0.0, double lightTime = 0.0, long motes = 14, double dome = 0.7, double domeTime = 0.4)
    {
        this.Shape = shape;
        this.Ring = ring;
        this.RingTime = ringTime;
        this.Light = light;
        this.LightTime = lightTime;
        this.Motes = motes;
        this.Dome = dome;
        this.DomeTime = domeTime;
    }

    /// <summary>
    /// Chispas de la forma propia del impacto: los tramos del rayo (7 y una
    /// rama) y las astillas del hielo (7).
    /// </summary>
    public long Extra
    {
        get => ((long)(Shape switch
        {
            var c1_ when c1_ == SpellShape.Zap => 8L,
            var c2_ when c2_ == SpellShape.Ice => 7L,
            _ => 0L,
        }));
    }

    /// <summary>Chispas de la carga por segundo con la carga [c] (0–1).</summary>
    public static double ChargeRate(double c)
    {
        return 12L + 18L * D.Clamp((double)c, 0.0, 1.0);
    }

    /// <summary>
    /// Tope de chispas que suma un hechizo entero (carga de 1 s, disparo e
    /// impacto) sin contar el estallido de siempre (§18.31: ≤ 60).
    /// </summary>
    public static long Budget(SpellLook l)
    {
        return D.Ceil((ChargeRate(1.0))) + FlashSparks + l.Motes + l.Extra;
    }

    /// <summary>El retroceso de la cámara al soltar con la carga [c]: (lado, alto).</summary>
    public static (double, double) Kick(double c)
    {
        double k = D.Clamp((double)c, 0.0, 1.0);
        return (0.012 + 0.006 * k, 0.02 + 0.025 * k);
    }

    /// <summary>Cuánto se infla la luz de la mano al soltar, a los [t] s (0,2 s).</summary>
    public static double FlashScale(double t)
    {
        if (t < 0L || t >= FlashTime)
        {
            return 0.0;
        }
        double u = t / FlashTime;
        return (u < 0.25) ? u / 0.25 : 1L - ((u - 0.25) / 0.75);
    }

    /// <summary>El de cada hechizo (null: no tiene efectos propios, la Barrera).</summary>
    public static SpellLook Of(string id)
    {
        return _all[id];
    }
}
