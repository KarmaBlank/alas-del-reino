// Traducido de features/inventory/domain/recipe_search.dart.
#nullable disable
namespace Worldloom.Features.Inventory.Domain;


/// <summary>
/// El buscador de recetas (`inventario.md` §2.1): sin distinguir
/// mayúsculas ni tildes, por el nombre de lo que se fabrica y por sus
/// ingredientes («palo» muestra todo lo que usa palos). Todas las palabras
/// tienen que aparecer. Dart puro.
/// </summary>
public static partial class RecipeSearch
{

    /// <summary>El texto donde se busca: nombre, ingredientes y sus ids.</summary>
    public static string Haystack(Recipe r)
    {
        return StorageQuery.Fold(D.Build(new DartList<string>(), l1_ =>
        {
            l1_.Add(Items.Of(r.Result).Name);
            l1_.Add(r.Result);
            foreach (var id in r.Ingredients.Keys)
            {
                l1_.AddAll(DartList<string>.Of(new string[] { Items.Of(id).Name, id }));
            }
        }).Join(" "));
    }

    public static DartList<string> _words(string query)
    {
        return DartString.Split(StorageQuery.Fold(query), new DartRegExp("\\s+")).Where((string w) => DartString.IsNotEmpty(w)).ToList();
    }

    /// <summary>Si [r] pasa la búsqueda [query] (vacía: todas).</summary>
    public static bool Matches(Recipe r, string query)
    {
        var words = _words(query);
        if (words.IsEmpty)
        {
            return true;
        }
        var text = Haystack(r);
        return words.Every(((a0) => DartString.Contains(text, a0)));
    }

    /// <summary>Las de [recipes] que pasan [query], en su orden.</summary>
    public static DartList<Recipe> Filter(DartList<Recipe> recipes, string query)
    {
        if (_words(query).IsEmpty)
        {
            return recipes;
        }
        return D.Build(new DartList<Recipe>(), l2_ =>
        {
            foreach (var r in recipes)
            {
                if (Matches(r, query))
                {
                    l2_.Add(r);
                }
            }
        });
    }
}
