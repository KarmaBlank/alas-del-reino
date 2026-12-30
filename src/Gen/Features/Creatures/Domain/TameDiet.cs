// Traducido de features/creatures/domain/tame_diet.dart.
#nullable disable
namespace Worldloom.Features.Creatures.Domain;


/// <summary>Lo que pide una especie rara: un objeto concreto y su pista.</summary>
public partial class Craving
{
    /// <summary>El id del objeto (cultivo o pez).</summary>
    public readonly string Item;
    /// <summary>
    /// Qué le gusta, en palabras del mundo («los peces dorados de los
    /// ríos»).
    /// </summary>
    public readonly string Hint;

    public Craving(string item, string hint)
    {
        this.Item = item;
        this.Hint = hint;
    }
}

/// <summary>Cómo le cae una comida a una especie.</summary>
public sealed partial class Taste : DartEnum
{
    /// <summary>La que pide (la rara) o la de su tipo favorito (la común): +20.</summary>
    public static readonly Taste Loved = new("loved", 0);
    /// <summary>
    /// A medias, +10: la favorita cruda de una grande o un plato cualquiera
    /// de una gigante (`progreso_doma.md` §4).
    /// </summary>
    public static readonly Taste Half = new("half", 1);
    /// <summary>Le queda chica: la gigante quiere un plato. No suma ni gasta.</summary>
    public static readonly Taste Small = new("small", 2);
    /// <summary>Otra comida (solo las comunes): +5.</summary>
    public static readonly Taste Liked = new("liked", 3);
    /// <summary>La huele y no la quiere (la rara con otra comida): no suma ni gasta.</summary>
    public static readonly Taste Refused = new("refused", 4);

    public static readonly DartList<Taste> Values = DartList<Taste>.Unmodifiable(new Taste[] { Loved, Half, Small, Liked, Refused });

    private Taste(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

public static partial class TameDiet
{
    public static readonly DartMap<string, Food> _foods = new DartMap<string, Food>
    {
        { Items.Baya, Food.Berries },
        { "arandano_sombra", Food.Berries },
        { "frutilla_rocio", Food.Berries },
        { "calabaza_sendero", Food.Fruit },
        { "nabo_claro", Food.Fruit },
        { "papa_piedra", Food.Fruit },
        { "cebolla_cobre", Food.Fruit },
        { "trigo_dorado", Food.Seeds },
        { FarmItems.Trufa, Food.Mushrooms },
        { "seta_reloj", Food.Mushrooms },
        { "helecho_dulce", Food.Kelp },
        { "flor_cristal", Food.Honey },
        { "flor_runica", Food.Honey },
        { "rosa_reloj", Food.Honey },
    };
    /// <summary>Las especies raras y lo que piden (§17.12), por número.</summary>
    public static readonly DartMap<long, Craving> Cravings = new DartMap<long, Craving>
    {
        { 2L, new Craving("frutilla_rocio", "las frutas rojas que piden rocío") },
        { 4L, new Craving(_fish("atun"), "los peces grandes de mar abierto") },
        { 15L, new Craving("trigo_dorado", "el grano dorado de la huerta") },
        { 25L, new Craving(_fish("lenguado"), "los peces chatos de las bahías") },
        { 38L, new Craving("arandano_sombra", "las bayas azules que crecen a la sombra") },
        { 42L, new Craving(_fish("farol"), "los peces de agua fría y honda, los que brillan") },
        { 68L, new Craving("trigo_dorado", "el grano dorado de la huerta") },
        { 70L, new Craving(_fish("atun"), "los peces grandes de mar abierto") },
        { 112L, new Craving("calabaza_sendero", "las calabazas grandes de la huerta") },
        { 116L, new Craving(_fish("pez_luna"), "los peces que pican de noche en los ríos") },
        { 124L, new Craving(_fish("carpa_dorada"), "los peces dorados de los ríos") },
        { 130L, new Craving("flor_cristal", "las flores que brillan como hielo") },
        { 134L, new Craving(_fish("atun"), "los peces grandes de mar abierto") },
    };

    public static string _fish(string id)
    {
        return FishCatalog.All.FirstWhere((FishDef f) => f.Id == id).ItemId;
    }

    /// <summary>
    /// Qué tipo de comida es [item] (null: no se come). Las semillas de
    /// sembrar no cuentan: en la mano siembran.
    /// </summary>
    public static Food FoodOf(string item)
    {
        if (item is null)
        {
            return null;
        }
        if (FishCatalog.IsFish(item))
        {
            return Food.Fish;
        }
        return _foods[item];
    }

    public static Craving CravingOf(SpeciesDef s)
    {
        return Cravings[s.Number];
    }

    public static bool IsRare(SpeciesDef s)
    {
        return Cravings.ContainsKey(s.Number);
    }

    /// <summary>
    /// Cómo le cae [item] a [s].
    /// [grown]: adulta (la cría come como una chica).
    /// </summary>
    public static global::Worldloom.Features.Creatures.Domain.Taste Taste(SpeciesDef s, string item, bool grown = true)
    {
        var c = Cravings[s.Number];
        if (c is not null)
        {
            return (item == c.Item) ? global::Worldloom.Features.Creatures.Domain.Taste.Loved : global::Worldloom.Features.Creatures.Domain.Taste.Refused;
        }
        MountClass size = grown ? (MountClass)(MountClass.Of(s)) : (MountClass)(null);
        var dish = (Dishes.OfItem(item) is { } t1_ ? t1_.Item2 : default(DishGrade));
        if (dish is not null)
        {
            if ((dish == DishGrade.Burnt) || (dish == DishGrade.Raw))
            {
                return (size == MountClass.Giant) ? global::Worldloom.Features.Creatures.Domain.Taste.Small : global::Worldloom.Features.Creatures.Domain.Taste.Liked;
            }
            return ((size == MountClass.Giant) && (dish != DishGrade.Fine)) ? global::Worldloom.Features.Creatures.Domain.Taste.Half : global::Worldloom.Features.Creatures.Domain.Taste.Loved;
        }
        var f = FoodOf(item);
        if (f is null)
        {
            return global::Worldloom.Features.Creatures.Domain.Taste.Refused;
        }
        if (size == MountClass.Giant)
        {
            return global::Worldloom.Features.Creatures.Domain.Taste.Small;
        }
        if (f != s.Favorite)
        {
            return global::Worldloom.Features.Creatures.Domain.Taste.Liked;
        }
        return (size == MountClass.Large) ? global::Worldloom.Features.Creatures.Domain.Taste.Half : global::Worldloom.Features.Creatures.Domain.Taste.Loved;
    }

    /// <summary>Si [item] es de lo que más le gusta, aunque le sume poco.</summary>
    public static bool IsFavorite(SpeciesDef s, string item)
    {
        var c = Cravings[s.Number];
        return (c is not null) ? item == c.Item : FoodOf(item) == s.Favorite;
    }

    /// <summary>Lo que hay que llevarle para que se deje montar (null: su comida).</summary>
    public static string MealFor(SpeciesDef s)
    {
        return IsRare(s) ? (string)(null) : (string)(((string)(MountClass.Of(s) switch
        {
            var c2_ when c2_ == MountClass.Large => "un plato cocinado",
            var c3_ when c3_ == MountClass.Giant => "un plato en su punto",
            _ => null,
        })));
    }

    /// <summary>La pista de la ficha antes de conocerla: «Le gustan …».</summary>
    public static string Hint(SpeciesDef s)
    {
        var c = Cravings[s.Number];
        if (c is not null)
        {
            return $"{(c.Hint.StartsWith("el ") ? "Le gusta" : "Le gustan")} {c.Hint}";
        }
        return $"Le gustan {_category(s.Favorite)}";
    }

    /// <summary>Lo exacto, al conocerla: el objeto (rara) o el tipo (común).</summary>
    public static string FavoriteLabel(SpeciesDef s)
    {
        var c = Cravings[s.Number];
        if (c is not null)
        {
            return NameOf(c.Item);
        }
        return _category(s.Favorite);
    }

    /// <summary>El nombre del objeto [item] (pez o cultivo).</summary>
    public static string NameOf(string item)
    {
        var f = FishCatalog.ByItem(item);
        if (f is not null)
        {
            return f.Name;
        }
        var p = Plants.Of(item);
        if (p is not null)
        {
            return p.Name;
        }
        return item;
    }

    public static string _category(Food f)
    {
        return ((string)(f switch
        {
            var c5_ when c5_ == Food.Berries => "las bayas",
            var c6_ when c6_ == Food.Fruit => "las frutas y verduras de la huerta",
            var c7_ when c7_ == Food.Fish => "los peces",
            var c8_ when c8_ == Food.Seeds => "los granos",
            var c9_ when c9_ == Food.Kelp => "las hojas tiernas",
            var c10_ when c10_ == Food.Mushrooms => "los hongos",
            var c11_ when c11_ == Food.Honey => "las flores con néctar",
        }));
    }
}
