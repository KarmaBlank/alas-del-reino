// Traducido de features/combat/domain/wild_moves.dart.
#nullable disable
namespace Worldloom.Features.Combat.Domain;


/// <summary>Cómo se prepara un ataque en el cuerpo (`combate.md` §18.2).</summary>
public sealed partial class WildTell : DartEnum
{
    /// <summary>Echa la cabeza atrás (mordida).</summary>
    public static readonly WildTell RearBack = new("rearBack", 0);
    /// <summary>Se agacha y se carga a un lado (zarpazo).</summary>
    public static readonly WildTell Crouch = new("crouch", 1);
    /// <summary>Baja la cabeza y raspa el suelo (embestida).</summary>
    public static readonly WildTell LowerHead = new("lowerHead", 2);
    /// <summary>Se agacha hondo (salto).</summary>
    public static readonly WildTell Coil = new("coil", 3);

    public static readonly DartList<WildTell> Values = DartList<WildTell>.Unmodifiable(new WildTell[] { RearBack, Crouch, LowerHead, Coil });

    private WildTell(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>Los ataques propios de las salvajes (§18.2).</summary>
public sealed partial class WildMoveKind : DartEnum
{
    public static readonly WildMoveKind Bite = new("bite", 0);
    public static readonly WildMoveKind Sweep = new("sweep", 1);
    public static readonly WildMoveKind Lunge = new("lunge", 2);
    public static readonly WildMoveKind Leap = new("leap", 3);

    public static readonly DartList<WildMoveKind> Values = DartList<WildMoveKind>.Unmodifiable(new WildMoveKind[] { Bite, Sweep, Lunge, Leap });

    private WildMoveKind(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>Un ataque de salvaje: preparación legible, golpe y recuperación.</summary>
public partial class WildMove
{
    public readonly WildMoveKind Kind;
    public readonly string Name;
    /// <summary>Preparación y recuperación (s, antes de la rapidez).</summary>
    public readonly double Windup;
    /// <summary>Preparación y recuperación (s, antes de la rapidez).</summary>
    public readonly double Recover;
    /// <summary>Alcance como múltiplo del zarpazo de la criatura.</summary>
    public readonly double Reach;
    /// <summary>Cuánto se lanza al golpear (u): la embestida y el salto.</summary>
    public readonly double Dash;
    /// <summary>Peso del golpe (daño y postura).</summary>
    public readonly double Weight;
    /// <summary>Ancho del golpe (grados, frente a la salvaje).</summary>
    public readonly double ArcDeg;
    public readonly WildTell Tell;

    public WildMove(WildMoveKind kind, string name, double windup, double reach, double weight, double recover, WildTell tell, double dash = 0.0, double arcDeg = 90.0)
    {
        this.Kind = kind;
        this.Name = name;
        this.Windup = windup;
        this.Reach = reach;
        this.Weight = weight;
        this.Recover = recover;
        this.Tell = tell;
        this.Dash = dash;
        this.ArcDeg = arcDeg;
    }

    /// <summary>Hasta dónde llega desde el centro de una salvaje con zarpazo [base].</summary>
    public double RangeFor(double @base)
    {
        return @base * Reach + Dash;
    }
}

/// <summary>
/// El catálogo y el patrón de cada especie (§18.2). Dart puro y
/// determinista: el mismo patrón en todas las PCs.
/// </summary>
public static partial class WildMoves
{
    public static readonly WildMove Bite = new WildMove(WildMoveKind.Bite, "Mordida", windup: 0.45, reach: 1.0, weight: 0.8, recover: 0.55, tell: WildTell.RearBack, arcDeg: 70.0);
    public static readonly WildMove Sweep = new WildMove(WildMoveKind.Sweep, "Zarpazo", windup: 0.65, reach: 1.25, weight: 1.1, recover: 0.7, tell: WildTell.Crouch, arcDeg: 160.0);
    public static readonly WildMove Lunge = new WildMove(WildMoveKind.Lunge, "Embestida", windup: 0.9, reach: 1.0, dash: 4.0, weight: 1.4, recover: 1.0, tell: WildTell.LowerHead, arcDeg: 60.0);
    public static readonly WildMove Leap = new WildMove(WildMoveKind.Leap, "Salto", windup: 0.8, reach: 1.0, dash: 5.5, weight: 1.3, recover: 1.1, tell: WildTell.Coil, arcDeg: 360.0);
    public static readonly DartList<WildMove> All = DartList<WildMove>.Unmodifiable(new WildMove[] { Bite, Sweep, Lunge, Leap });

    /// <summary>
    /// El patrón de la especie [species] de tamaño [size]: la mordida
    /// siempre; ≥ 1 de tamaño suma el zarpazo; la especie elige embestida o
    /// salto.
    /// </summary>
    public static DartList<WildMove> PatternOf(long species, double size)
    {
        WildMove big = D.IsEven(species) ? Lunge : Leap;
        return (size >= 1L) ? DartList<WildMove>.Of(new WildMove[] { Bite, Sweep, big }) : DartList<WildMove>.Of(new WildMove[] { Bite, big });
    }
}
