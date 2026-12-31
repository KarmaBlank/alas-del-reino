#nullable disable
namespace Worldloom.Features.Inventory.Presentation;
using Inventory = global::Worldloom.Features.Inventory.Domain.Inventory;

/// <summary>Lo que dicen las ventanitas de la mochila, el cofre y el crafteo (`inventario.md` §1.1).</summary>
public static class ItemCards
{
    static Widget Lines(DartList<Widget> l) => new Column(crossAxisAlignment: CrossAxisAlignment.Start, mainAxisSize: MainAxisSize.Min, children: l);

    /// <summary>Una sola frase (las pestañas de íconos).</summary>
    public static Widget Name(string text, BuildContext c) => Lines(new DartList<Widget> { new Text(text, style: UiText.Body(UiScale.Of(c))) });

    static void Head(DartList<Widget> l, string id, string under, (string Armor, string Trinket) worn, double k)
    {
        l.Add(new Text(Items.Of(id).Name, style: UiText.Subtitle(k)));
        l.Add(new Text(under, style: UiText.Detail(k)));
        if (ItemUse.What(id) is { } what) l.Add(new Text(what, style: UiText.Detail(k, color: UiColors.Ink)));
        if (ItemUse.EatenBy(id) is { } eaten) l.Add(new Text(eaten, style: UiText.Detail(k, color: UiColors.Ink)));
        foreach (var line in CharacterSheet.ItemLines(id, armor: worn.Armor, trinket: worn.Trinket)) l.Add(new Text(line, style: UiText.Detail(k, color: UiColors.Ink)));
    }

    public static Widget Item(Inventory inv, long slot, (string Armor, string Trinket) worn, string keys, BuildContext c)
    {
        double k = UiScale.Of(c);
        var id = inv.Slots[slot].Id;
        var l = new DartList<Widget>();
        Head(l, id, $"{StorageCategory.Of(id).Label} · {inv.Count(id)} en total", worn, k);
        if (keys != null) { l.Add(new SizedBox(height: UiSpace.Xs * k)); l.Add(new Text(keys, style: UiText.Detail(k))); }
        return Lines(l);
    }

    /// <summary>Qué lleva la receta (lo que falta, en rojo) y dónde se hace.</summary>
    public static Widget Craft(Recipe r, InventoryUiModel m, BuildContext c)
    {
        double k = UiScale.Of(c);
        bool here = Crafting.InTab(r) && Crafting.AtStation(r, nearCampfire: m.NearCampfire(), nearWorkbench: m.NearWorkbench());
        var l = new DartList<Widget>();
        Head(l, r.Result, StorageCategory.Of(r.Result).Label + (r.Count > 1 ? $" · salen {r.Count}" : ""), m.Worn, k);
        l.Add(new SizedBox(height: UiSpace.Sm * k));
        foreach (var e in r.Ingredients.Entries)
        {
            long have = m.Inventory.Count(e.Key);
            l.Add(new Padding(padding: new EdgeInsets(default(EdgeInsets.CtorSymmetric), vertical: 1.5 * k), child: new Row(children: DartList<Widget>.Of(new Widget[]
            {
                new ItemIcon(e.Key, size: 26 * k),
                new SizedBox(width: 6 * k),
                new Expanded(child: new Text(Items.Of(e.Key).Name, style: UiText.Detail(k, color: UiColors.Ink))),
                new Text($"{have} / {e.Value}", style: UiText.Detail(k, color: have >= e.Value ? UiColors.Ink : UiColors.Ember)),
            }))));
        }
        l.Add(new SizedBox(height: UiSpace.Sm * k));
        l.Add(new Text(Place(r, here), style: UiText.Detail(k, color: here ? UiColors.InkMuted : UiColors.Ember)));
        return Lines(l);
    }

    static string Place(Recipe r, bool here)
    {
        const string click = "Clic: fabricar · mantén: varias";
        if (r.Station == StationOfRecipes.Hand) return click;
        if (r.Station == StationOfRecipes.Campfire) return here ? click : "Acércate a una fogata";
        var at = r.Station == StationOfRecipes.Kiln ? "el horno"
            : r.Station == StationOfRecipes.Mason ? "la mesa de cantero"
            : r.Station == StationOfRecipes.Loom ? "el telar"
            : r.Station == StationOfRecipes.Anvil ? "el yunque"
            : r.Station == StationOfRecipes.Woodpile ? "la leñera" : "la mesa de trabajo";
        return $"Se hace en {at}. Se construye con el martillo, en Estaciones.";
    }
}
