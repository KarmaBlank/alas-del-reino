// Traducido de features/belts/domain/belt_rules.dart.
#nullable disable
namespace Worldloom.Features.Belts.Domain;
using Pieces = global::Worldloom.Features.Building.Domain.Pieces;


/// <summary>El objeto con el que se tiende una cinta (`cintas.md` §3).</summary>
public static partial class BeltItems
{
    public const string Cinta = "cinta_urdimbre";
    public static readonly DartList<ItemDef> All = DartList<ItemDef>.Unmodifiable(new ItemDef[] { new ItemDef(Cinta, "Cinta transportadora", ItemKind.Material) });
    public static readonly DartList<Recipe> Recipes = DartList<Recipe>.Unmodifiable(new Recipe[]
    {
        new Recipe(result: Cinta, count: 6L, ingredients: new DartMap<string, long> { { "fibra", 4L }, { "madera", 2L } }, learnedBy: DartSet<string>.Of(new string[] { "fibra" }), group: RecipeGroup.Materials, station: StationOfRecipes.Loom, seconds: 8.0),
    });
}

/// <summary>Qué es una pieza para una cinta.</summary>
public sealed partial class BeltEnd : DartEnum
{
    public static readonly BeltEnd Chest = new("chest", 0);
    public static readonly BeltEnd Drill = new("drill", 1);
    public static readonly BeltEnd Roller = new("roller", 2);

    public static readonly DartList<BeltEnd> Values = DartList<BeltEnd>.Unmodifiable(new BeltEnd[] { Chest, Drill, Roller });

    private BeltEnd(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>Los números de las cintas (`cintas.md` §6).</summary>
public static partial class BeltRules
{
    public const double Speed = 1.0;
    public const double Spacing = 1.0;
    /// <summary>Paso fijo de la cuenta (s).</summary>
    public const double Step = 0.05;
    /// <summary>Lo que mide un tramo y hasta dónde te sigue la punta (u).</summary>
    public const double MaxSpan = 12.0;
    /// <summary>Lo que mide un tramo y hasta dónde te sigue la punta (u).</summary>
    public const double MinSpan = 0.6;
    /// <summary>Lo que mide un tramo y hasta dónde te sigue la punta (u).</summary>
    public const double DropSpan = 16.0;
    public const double PerItem = 2.0;
    public const double TieReach = 2.4;
    public static readonly double MaxRise = System.Math.Sin((40L * System.Math.PI) / 180L);
    public const long MaxBelts = 120;
    /// <summary>Cada cuánto vuelve a mirar una cinta que no encontró qué subir (s).</summary>
    public const double Retry = 0.5;
    /// <summary>A qué alto va la banda sobre el pie de las piezas (u).</summary>
    public const double Height = 0.36;

    public static BeltEnd EndOf(string type)
    {
        return ((BeltEnd)(type switch
        {
            var c1_ when c1_ == Pieces.Cofre => BeltEnd.Chest,
            var c2_ when c2_ == Pieces.Taladro => BeltEnd.Drill,
            var c3_ when c3_ == Pieces.Rodillo => BeltEnd.Roller,
            _ => null,
        }));
    }

    public static long MaxTies(BeltEnd e)
    {
        return (e == BeltEnd.Drill) ? 1L : 4L;
    }

    public static long CostOf(double length)
    {
        return System.Math.Max(1L, D.Ceil(((length / PerItem) - 1e-9)));
    }
}
