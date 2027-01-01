#nullable disable
namespace Worldloom.Features.Creatures.Domain;

/// <summary>
/// Qué enseñarle al jugador de lo que come cada especie (`criaturas.md`
/// §17.10.10): un objeto que le encanta y, si acepta otra cosa, uno fácil.
/// </summary>
public static class Meals
{
    static string Sample(Food f) =>
        f == Food.Fish ? FishCatalog.All.First.ItemId : f == Food.Fruit ? "calabaza_sendero" : f == Food.Seeds ? "trigo_dorado"
        : f == Food.Kelp ? "helecho_dulce" : f == Food.Mushrooms ? "seta_reloj" : f == Food.Honey ? "flor_runica" : Items.Baya;

    /// <summary>[Best]: lo que le encanta. [Also]: lo que también acepta (null: nada más).</summary>
    public static (string Best, string Also) Of(SpeciesDef s, bool grown = true)
    {
        if (TameDiet.CravingOf(s) is { } c) return (c.Item, null);
        var size = grown ? MountClass.Of(s) : null;
        var own = Sample(s.Favorite);
        if (size == MountClass.Giant) return ("brocheta_fino", own);
        if (size == MountClass.Large) return ("brocheta", own);
        return (own, own == Items.Baya ? null : Items.Baya);
    }

    /// <summary>De qué color se ve en la mano, en la imagen.</summary>
    public static double[] ColorOf(string item)
    {
        var f = TameDiet.FoodOf(item);
        return f is null ? [0.56, 0.29, 0.20] : f == Food.Fish ? [0.50, 0.66, 0.78] : f == Food.Fruit ? [0.93, 0.55, 0.16] : f == Food.Seeds ? [0.85, 0.70, 0.32]
            : f == Food.Kelp ? [0.30, 0.62, 0.36] : f == Food.Mushrooms ? [0.80, 0.42, 0.34] : f == Food.Honey ? [0.55, 0.62, 0.95] : [0.78, 0.16, 0.30];
    }
}
