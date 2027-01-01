#nullable disable
namespace Worldloom.Features.Inventory.Presentation;
using Inventory = global::Worldloom.Features.Inventory.Domain.Inventory;

/// <summary>Una de tus criaturas ([Pal] null: el ave).</summary>
public sealed record CreatureRow(Companion Pal, string Name, string Role, long Color, bool Equipped);

/// <summary>Lo que llevas puesto tú: leerlo, ponértelo y quitártelo.</summary>
public sealed record WornHooks(Listenable Changed, System.Func<string> Armor, System.Func<string> Trinket, System.Func<string, bool> Wear, System.Func<bool, bool> TakeOff);

/// <summary>Tus criaturas y lo que lleva la que va contigo.</summary>
public sealed record CreatureGearHooks(
    Listenable Changed,
    System.Func<DartList<CreatureRow>> Rows,
    /// <summary>De quién es el equipo que se lee y se cambia (null: el ave).</summary>
    System.Action<Companion> Show,
    System.Func<Gear> Gear,
    System.Func<GearBody> Body,
    System.Func<BirdGenome> Bird,
    /// <summary>Ponerle lo de una casilla de la mochila.</summary>
    System.Action<long> Put,
    System.Action<GearSlot, long> TakeOff,
    System.Action OpenBags,
    /// <summary>Que vaya contigo: la que V llama.</summary>
    System.Action<Companion> Equip,
    /// <summary>Por qué no se puede cambiar ahora (null: se puede).</summary>
    System.Func<string> Blocked,
    /// <summary>Ponerle o quitarle el pelaje raro (null: no lo tienes ganado).</summary>
    System.Func<Companion, System.Action> Coat,
    /// <summary>Su trabajo en la base (`granja.md` §9.2).</summary>
    System.Func<Companion, PalWork> Work);

/// <summary>Lo puesto que se está arrastrando: [Off] se lo quita.</summary>
public sealed record WornDrag(System.Action Off);

/// <summary>
/// La izquierda de la mochila (`inventario.md` §2.3): lo tuyo puesto, la criatura
/// que va contigo con su equipo, y todas las demás. Se arrastra de un lado a
/// otro; con Ctrl+clic, va solo a su lugar.
/// </summary>
public class WornColumn(WornHooks you, CreatureGearHooks pals, Inventory bag, Key key = null) : StatelessWidget(key)
{
    public const double Width = 244;
    const double Slot = 54;

    public override Widget Build(BuildContext context) => new ListenableBuilder(listenable: Listenable.Merge(DartList<Listenable>.Of([you.Changed, pals.Changed])), builder: (c, _) =>
    {
        double k = UiScale.Of(c);
        var rows = pals.Rows();
        CreatureRow mine = null;
        var rest = new DartList<Widget>();
        foreach (var r in rows) if (r.Equipped) mine = r; else rest.Add(Other(r, k));
        var l = new DartList<Widget>
        {
            new Text("Puesto", style: UiText.Title(k)),
            new SizedBox(height: UiSpace.Sm * k),
            new Row(children: DartList<Widget>.Of(
            [
                Mine(you.Armor(), true, k),
                new SizedBox(width: 5 * k),
                Mine(you.Trinket(), false, k),
            ])),
            new SizedBox(height: UiSpace.Md * k),
            new UiSectionTitle("Va contigo"),
            new SizedBox(height: UiSpace.Xs * k),
        };
        if (mine is null) l.Add(new Text(rows.IsEmpty ? "Todavía no tienes criaturas. Acércate a una salvaje con su comida favorita." : "Ninguna", style: UiText.Detail(k)));
        else l.Add(With(mine, k));
        if (rest.IsNotEmpty)
        {
            l.Add(new SizedBox(height: UiSpace.Md * k));
            l.Add(new UiSectionTitle("Tus criaturas"));
            l.Add(new SizedBox(height: UiSpace.Xs * k));
            l.Add(new SizedBox(height: System.Math.Min(2.6, System.Math.Ceiling(rest.Length / 4.0)) * (Slot + 5) * k, child: new SingleChildScrollView(child: new Wrap(spacing: 5 * k, runSpacing: 5 * k, children: rest))));
        }
        return new SizedBox(width: Width * k, child: new Column(crossAxisAlignment: CrossAxisAlignment.Start, mainAxisSize: MainAxisSize.Min, children: l));
    });

    // ── Casillas ─────────────────────────────────────────────────────

    static Widget Frame(double size, double k, Widget child, bool over = false, bool full = true) => new Container(width: size, height: size, alignment: Alignment.Center,
        decoration: new BoxDecoration(color: over ? UiColors.Gold.WithValues(alpha: 0.3) : full ? Notebook.Paper.WithValues(alpha: 0.85) : UiColors.PaperDeep, borderRadius: new BorderRadius(default(BorderRadius.CtorCircular), UiRadius.Md * k),
            border: Border.All(color: over ? UiColors.Gold : UiColors.InkSoft, width: (over ? 2.4 : 1.4) * k)), child: child);

    /// <summary>Un lugar de equipo: recibe lo que [takes] acepta; lo puesto se arrastra afuera.</summary>
    Widget Place(string id, string hint, double k, System.Func<string, bool> takes, System.Action<long> put, System.Action off, System.Func<Widget> tip, System.Action tap = null)
    {
        double size = Slot * k;
        Widget Look(bool over) => Frame(size, k, new Opacity(opacity: id is null ? 0.22 : 1.0, child: new ItemIcon(id ?? hint, size: size * 0.78)), over, id is not null);
        return new DragTarget<object>(
            onWillAcceptWithDetails: d => d.Data is long i && bag.Slots[i] is { } s && takes(s.Id),
            onAcceptWithDetails: d => put((long)d.Data),
            builder: (_, over, _) =>
            {
                var look = new UiTip(tip, Look(over.IsNotEmpty));
                if (id is null) return look;
                return new MouseRegion(cursor: SystemMouseCursors.Click, child: new GestureDetector(
                    onTap: () => { if (HardwareKeyboard.Instance.IsControlPressed) off(); else tap?.Invoke(); },
                    child: new Draggable<WornDrag>(data: new WornDrag(off), feedback: new ItemIcon(id, size: size * 0.8), childWhenDragging: Frame(size, k, new SizedBox(default(SizedBox.CtorShrink)), full: false), child: look)));
            });
    }

    static Widget Tip(string title, string under, string effect, string keys, double k)
    {
        var l = new DartList<Widget> { new Text(title, style: UiText.Subtitle(k)), new Text(under, style: UiText.Detail(k)) };
        if (effect is not null) l.Add(new Text(effect, style: UiText.Detail(k, color: UiColors.Ink)));
        if (keys is not null) l.Add(new Text(keys, style: UiText.Detail(k)));
        return new Column(crossAxisAlignment: CrossAxisAlignment.Start, mainAxisSize: MainAxisSize.Min, children: l);
    }

    Widget Mine(string id, bool armor, double k)
    {
        var name = armor ? "Armadura" : "Complemento";
        return Place(id, armor ? "peto_corteza" : CombatItems.Lazo, k, x => armor ? Equipment.IsArmor(x) : Equipment.IsTrinket(x),
            i => you.Wear(bag.Slots[i].Id), () => you.TakeOff(armor),
            () => id is null ? Tip(name, "Arrastra una aquí", null, null, k) : Tip(Items.Of(id).Name, name, CharacterSheet.Effects(armor ? GearSlotOfCharacterSheet.Armor : GearSlotOfCharacterSheet.Trinket, id).Join("\n"), "Ctrl+clic: quitártela", k));
    }

    // ── La que va contigo ────────────────────────────────────────────

    Widget With(CreatureRow r, double k)
    {
        pals.Show(r.Pal);
        var gear = pals.Gear();
        var body = pals.Body();
        Widget Gear(GearSlot slot, long i, string hint)
        {
            var piece = GearItems.ById(gear.Worn(slot, i));
            bool never = slot == GearSlot.Saddle && !body.Rideable;
            return Place(piece?.Id, hint, k, x => GearItems.ById(x) is { } p && p.Slot == slot && p.Fits(body), pals.Put, () => pals.TakeOff(slot, i),
                () => piece is null ? Tip(GearItems.Label(slot), never ? "No se monta" : "Arrastra una aquí", null, null, k)
                    : Tip(piece.Name, GearItems.Label(slot), piece.Effect, slot == GearSlot.Bags ? "Clic: abrirlas · Ctrl+clic: quitárselas" : "Ctrl+clic: quitárselo", k),
                slot == GearSlot.Bags ? pals.OpenBags : null);
        }
        double big = 2 * Slot + 5;
        return new Column(crossAxisAlignment: CrossAxisAlignment.Start, mainAxisSize: MainAxisSize.Min, children: DartList<Widget>.Of(
        [
            new Row(children: DartList<Widget>.Of(
            [
                new DragTarget<object>(onWillAcceptWithDetails: d => d.Data is CreatureRow && pals.Blocked() is null, onAcceptWithDetails: d => pals.Equip(((CreatureRow)d.Data).Pal),
                    builder: (_, over, _) => new UiTip(() => Tip(r.Name, r.Role, null, pals.Blocked() ?? "V: llamar o guardar", k), Frame(big * k, k, Face(r, (big - 8) * k), over.IsNotEmpty))),
                new SizedBox(width: 8 * k),
                new Column(children: DartList<Widget>.Of(
                [
                    new Row(children: DartList<Widget>.Of([Gear(GearSlot.Saddle, 0, GearItems.Silla), new SizedBox(width: 5 * k), Gear(GearSlot.Bags, 0, GearItems.Alforjas)])),
                    new SizedBox(height: 5 * k),
                    new Row(children: DartList<Widget>.Of([Gear(GearSlot.Amulet, 0, GearItems.AmuletoPlaneo), new SizedBox(width: 5 * k), Gear(GearSlot.Amulet, 1, GearItems.AmuletoPlaneo)])),
                ])),
            ])),
            new SizedBox(height: UiSpace.Xs * k),
            new Text(r.Name, style: UiText.Subtitle(k), maxLines: 1, overflow: TextOverflow.Ellipsis),
        ]));
    }

    Widget Face(CreatureRow r, double size) => new PortraitView(r.Pal?.Genome, r.Pal is null ? pals.Bird() : null, r.Color, size);

    /// <summary>Otra de las tuyas: se arrastra al lugar grande, o Ctrl+clic y cambian.</summary>
    Widget Other(CreatureRow r, double k)
    {
        double size = Slot * k;
        var tile = Frame(size, k, Face(r, size * 0.9));
        return new MouseRegion(cursor: SystemMouseCursors.Click, child: new GestureDetector(
            onTap: () => { if (HardwareKeyboard.Instance.IsControlPressed) pals.Equip(r.Pal); },
            child: new Draggable<CreatureRow>(data: r, feedback: Face(r, size), childWhenDragging: Frame(size, k, new SizedBox(default(SizedBox.CtorShrink)), full: false),
                child: new UiTip(() => Tip(r.Name, r.Role, null, pals.Blocked() ?? "Ctrl+clic o arrastra para elegirla como compañera", k), tile))));
    }

    /// <summary>Ctrl+clic en la casilla [i] de la mochila: ponértelo, o ponérselo a ella. false: no es equipo.</summary>
    public static bool Swap(WornHooks you, CreatureGearHooks pals, Inventory bag, long i)
    {
        if (bag.Slots[i] is not { } s) return false;
        if (Equipment.IsGear(s.Id)) { you.Wear(s.Id); return true; }
        if (GearItems.ById(s.Id) is null) return false;
        foreach (var r in pals.Rows()) if (r.Equipped) { pals.Show(r.Pal); pals.Put(i); }
        return true;
    }
}
