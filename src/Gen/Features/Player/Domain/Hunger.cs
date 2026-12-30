// Traducido de features/player/domain/hunger.dart.
#nullable disable
namespace Worldloom.Features.Player.Domain;


/// <summary>
/// Lo que hace el viajero mientras pasa el tiempo (para cuánto baja la
/// saciedad).
/// </summary>
public sealed partial class HungerPace : DartEnum
{
    public static readonly HungerPace Rest = new("rest", 0);
    public static readonly HungerPace Run = new("run", 1);
    public static readonly HungerPace Swim = new("swim", 2);
    public static readonly HungerPace Fight = new("fight", 3);

    public static readonly DartList<HungerPace> Values = DartList<HungerPace>.Unmodifiable(new HungerPace[] { Rest, Run, Swim, Fight });

    private HungerPace(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>
/// El hambre suave del viajero (`progresion_y_automatizacion.md` §3 y
/// §3.1): una barra de saciedad que baja despacio. En 0 no hay estamina
/// (impulso a pie ni esquiva) y la vida no se regenera; **nunca mata**.
/// Dart puro.
/// </summary>
public partial class PlayerHunger
{
    public const double Max = 100.0;
    /// <summary>Un día de juego (s), como `DayCycle.dayLength`.</summary>
    public const double Day = 1440.0;
    /// <summary>Llena dura 2 días caminando.</summary>
    public const double RestDrain = 0.034722222222222224;
    /// <summary>
    /// Lo que llena lo crudo y un plato cocinado (por el factor de su
    /// calidad).
    /// </summary>
    public const double Raw = 8.0;
    /// <summary>
    /// Lo que llena lo crudo y un plato cocinado (por el factor de su
    /// calidad).
    /// </summary>
    public const double Dish = 35.0;
    /// <summary>La barra late por debajo de esto.</summary>
    public const double WarnAt = 0.15;
    public double Value = Max;

    /// <summary>Multiplicadores por lo que se hace.</summary>
    public static double PaceOf(HungerPace p)
    {
        return ((double)(p switch
        {
            var c1_ when c1_ == HungerPace.Rest => 1.0,
            var c2_ when c2_ == HungerPace.Run => 2.0,
            var c3_ when c3_ == HungerPace.Swim => 2.0,
            var c4_ when c4_ == HungerPace.Fight => 2.5,
        }));
    }

    public double Fraction
    {
        get => D.Clamp((double)(Value / Max), 0.0, 1.0);
    }

    /// <summary>Con hambre: sin estamina ni regeneración.</summary>
    public bool Starving
    {
        get => Value <= 0L;
    }

    /// <summary>
    /// Avanza [dt] s de juego real (dormir salta la hora del mundo y no
    /// pasa por aquí).
    /// </summary>
    public void Step(double dt, HungerPace pace)
    {
        if (dt <= 0L)
        {
            return;
        }
        Value = D.Clamp((double)(Value - RestDrain * PaceOf(pace) * dt), 0.0, Max);
    }

    public void Eat(double amount)
    {
        if (amount <= 0L)
        {
            return;
        }
        Value = D.Clamp((double)(Value + amount), 0.0, Max);
    }

    /// <summary>Un plato de calidad con factor [factor] (`Dishes.factor`).</summary>
    public void EatDish(double factor)
    {
        Eat(Dish * factor);
    }

    public void EatRaw()
    {
        Eat(Raw);
    }

    public object ToJson()
    {
        return DartDouble.Parse(D.ToStringAsFixed(Value, 2L));
    }

    public void Load(object v)
    {
        Value = D.Clamp((double)(((D.NumOrNull(v)) is { } t5_ ? t5_ : default(double?)) ?? Max), 0.0, Max);
    }
}
