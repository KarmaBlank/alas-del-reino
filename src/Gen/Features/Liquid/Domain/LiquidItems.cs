// Traducido de features/liquid/domain/liquid_items.dart.
#nullable disable
namespace Worldloom.Features.Liquid.Domain;


/// <summary>El balde (`water.md` §12.4).</summary>
public static partial class LiquidItems
{
    public const string Balde = "balde";
    public const string BaldeAgua = "balde_agua";
    /// <summary>Lo que lleva un balde lleno (8 celdas llenas).</summary>
    public const long Bucket = 512;
    /// <summary>Menos que esto en las celdas: «Hay muy poca agua».</summary>
    public const long MinTake = 64;
    public static readonly DartList<ItemDef> All = DartList<ItemDef>.Of(new ItemDef[]
    {
        new ItemDef(Balde, "Balde", ItemKind.Tool),
        new ItemDef(BaldeAgua, "Balde con agua", ItemKind.Tool),
    });
    /// <summary>A mano; se aprende al recoger cuerda.</summary>
    public static readonly DartList<Recipe> Recipes = DartList<Recipe>.Unmodifiable(new Recipe[]
    {
        new Recipe(result: Balde, ingredients: new DartMap<string, long> { { Items.Madera, 4L }, { Items.Cuerda, 1L } }, learnedBy: DartSet<string>.Of(new string[] { Items.Cuerda }), group: RecipeGroup.Tools),
    });
}
