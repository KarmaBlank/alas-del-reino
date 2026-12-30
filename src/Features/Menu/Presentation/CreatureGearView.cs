#nullable disable
namespace Worldloom.Features.Menu.Presentation;
using Inventory = global::Worldloom.Features.Inventory.Domain.Inventory;

/// <summary>Una de tus criaturas en la lista ([Pal] null: el ave).</summary>
public sealed record CreatureRow(Companion Pal, string Name, string Detail, string Role, long Color, bool Equipped, bool Resting);

/// <summary>Lo que la pestaña «Tus criaturas» lee y cambia del juego.</summary>
public sealed record CreatureGearHooks(
    Listenable Changed,
    System.Func<DartList<CreatureRow>> Rows,
    /// <summary>La que se mira: la de la lista elegida (null: el ave).</summary>
    System.Func<Companion> Shown,
    System.Action<Companion> Show,
    System.Func<Gear> Gear,
    System.Func<GearBody> Body,
    System.Func<Inventory> Bag,
    /// <summary>Ponerle lo de una casilla de la mochila.</summary>
    System.Action<long> Put,
    System.Action<GearSlot, long> TakeOff,
    System.Action OpenBags,
    /// <summary>Equiparla: la que V llama.</summary>
    System.Action<Companion> Equip,
    /// <summary>Por qué no se puede cambiar ahora (null: se puede).</summary>
    System.Func<string> Blocked);

/// <summary>
/// Equipo → «Tus criaturas» (`ui.md` §13.7.1): a la izquierda todas, con su
/// propia barra para bajar; a la derecha la elegida, con el botón de equiparla,
/// sus cuatro ranuras y lo de la mochila que le va.
/// </summary>
public class CreatureGearView(CreatureGearHooks hooks, Key key = null) : StatelessWidget(key)
{
    public override Widget Build(BuildContext context) => new ListenableBuilder(listenable: hooks.Changed, builder: (c, _) =>
    {
        double k = UiScale.Of(c);
        var rows = hooks.Rows();
        if (rows.IsEmpty)
            return new Text("Todavía no tienes criaturas. Acércate a una salvaje con su comida favorita.", style: UiText.Body(k, color: UiColors.InkMuted));
        var shown = hooks.Shown();
        CreatureRow at = null;
        foreach (var r in rows) if (ReferenceEquals(r.Pal, shown)) at = r;
        if (at is null)
        {
            at = rows[0];
            hooks.Show(at.Pal);
        }
        return new SizedBox(height: 500 * k, child: new Row(crossAxisAlignment: CrossAxisAlignment.Start, children: DartList<Widget>.Of(new Widget[]
        {
            new SizedBox(width: 270 * k, height: 500 * k, child: new SingleChildScrollView(child: Names(rows, at, k))),
            new SizedBox(width: UiSpace.Lg * k),
            new Expanded(child: new SingleChildScrollView(child: One(at, k))),
        })));
    });

    Widget Names(DartList<CreatureRow> rows, CreatureRow at, double k)
    {
        var l = new DartList<Widget>();
        bool resting = false;
        foreach (var r in rows)
        {
            if (r.Resting && !resting)
            {
                resting = true;
                l.Add(new SizedBox(height: UiSpace.Sm * k));
                l.Add(new UiSectionTitle("En el establo"));
            }
            bool on = ReferenceEquals(r, at);
            l.Add(new Padding(padding: new EdgeInsets(default(EdgeInsets.CtorOnly), bottom: UiSpace.Xs * k, right: UiSpace.Sm * k),
                child: new MouseRegion(cursor: SystemMouseCursors.Click, child: new GestureDetector(onTap: () => hooks.Show(r.Pal),
                    child: new Container(padding: new EdgeInsets(default(EdgeInsets.CtorSymmetric), horizontal: UiSpace.Sm * k, vertical: UiSpace.Xs * k),
                        decoration: new BoxDecoration(color: on ? UiColors.Gold.WithValues(alpha: 0.25) : UiColors.PaperDeep, borderRadius: new BorderRadius(default(BorderRadius.CtorCircular), UiRadius.Md * k),
                            border: Border.All(color: on ? UiColors.Gold : UiColors.InkFaint, width: (on ? 2.2 : 1.2) * k)),
                        child: new Row(children: DartList<Widget>.Of(new Widget[]
                        {
                            new Dot(r.Color, k),
                            new SizedBox(width: UiSpace.Sm * k),
                            new Expanded(child: new Column(crossAxisAlignment: CrossAxisAlignment.Start, mainAxisSize: MainAxisSize.Min, children: DartList<Widget>.Of(new Widget[]
                            {
                                new Text(r.Name, style: UiText.Body(k), maxLines: 1, overflow: TextOverflow.Ellipsis),
                                new Text(r.Equipped ? "Equipada" : r.Detail, style: UiText.Detail(k, color: r.Equipped ? UiColors.Moss : UiColors.InkMuted), maxLines: 1, overflow: TextOverflow.Ellipsis),
                            }))),
                        })))))));
        }
        return new Column(crossAxisAlignment: CrossAxisAlignment.Stretch, mainAxisSize: MainAxisSize.Min, children: l);
    }

    Widget One(CreatureRow at, double k)
    {
        var gear = hooks.Gear();
        var body = hooks.Body();
        var bag = hooks.Bag();
        string blocked = hooks.Blocked();
        var l = new DartList<Widget>
        {
            new Row(children: DartList<Widget>.Of(new Widget[]
            {
                new Expanded(child: new Column(crossAxisAlignment: CrossAxisAlignment.Start, mainAxisSize: MainAxisSize.Min, children: DartList<Widget>.Of(new Widget[]
                {
                    new Text(at.Name, style: UiText.Subtitle(k)),
                    new Text(at.Role, style: UiText.Detail(k)),
                }))),
                new SizedBox(width: UiSpace.Md * k),
                at.Equipped ? new Text("Equipada · V la llama", style: UiText.Detail(k, color: UiColors.Moss))
                    : blocked != null ? new Text(blocked, style: UiText.Detail(k))
                    : new UiButton(label: "Equipar", primary: true, onTap: () => hooks.Equip(at.Pal)),
            })),
            new SizedBox(height: UiSpace.Md * k),
        };
        foreach (var (slot, i) in new[] { (GearSlot.Saddle, 0L), (GearSlot.Bags, 0L), (GearSlot.Amulet, 0L), (GearSlot.Amulet, 1L) })
            l.Add(Slot(gear, body, slot, i, k));
        l.Add(new SizedBox(height: UiSpace.Sm * k));
        l.Add(new UiSectionTitle("En la mochila"));
        var fits = new DartList<Widget>();
        for (long i = 0; i < bag.Size; i++)
        {
            if (bag.Slots[i] is not { } s || GearItems.ById(s.Id) is not { } piece || !piece.Fits(body) || gear.Amulets.Contains(s.Id)) continue;
            long at_ = i;
            fits.Add(new UiTip(() => Tip(piece, k), new MouseRegion(cursor: SystemMouseCursors.Click,
                child: new GestureDetector(onTap: () => hooks.Put(at_), child: new Cell(s, size: 56 * k)))));
        }
        l.Add(fits.IsEmpty ? new Text("Nada le va. Se fabrica en la mesa de trabajo y en el telar.", style: UiText.Detail(k))
            : new Wrap(spacing: UiSpace.Xs * k, runSpacing: UiSpace.Xs * k, children: fits));
        return new Column(crossAxisAlignment: CrossAxisAlignment.Stretch, mainAxisSize: MainAxisSize.Min, children: l);
    }

    static Widget Tip(GearPiece p, double k) => new Column(crossAxisAlignment: CrossAxisAlignment.Start, mainAxisSize: MainAxisSize.Min, children: DartList<Widget>.Of(new Widget[]
    {
        new Text(p.Name, style: UiText.Subtitle(k)),
        new Text(GearItems.Label(p.Slot) + (p.ForWhom == "" ? "" : $" · {p.ForWhom}"), style: UiText.Detail(k)),
        new Text(p.Effect, style: UiText.Detail(k, color: UiColors.Ink)),
        new Text("Clic: ponérsela", style: UiText.Detail(k)),
    }));

    Widget Slot(Gear gear, GearBody body, GearSlot slot, long i, double k)
    {
        var id = gear.Worn(slot, i);
        var piece = GearItems.ById(id);
        bool never = slot == GearSlot.Saddle && !body.Rideable;
        var row = new DartList<Widget>
        {
            new Container(width: 48 * k, height: 48 * k, alignment: Alignment.Center,
                decoration: new BoxDecoration(color: UiColors.PaperDeep, borderRadius: new BorderRadius(default(BorderRadius.CtorCircular), UiRadius.Md * k), border: Border.All(color: UiColors.InkSoft, width: 1.2 * k)),
                child: id is null ? new SizedBox(default(SizedBox.CtorShrink)) : new ItemIcon(id, size: 38 * k)),
            new SizedBox(width: UiSpace.Md * k),
            new Expanded(child: new Column(crossAxisAlignment: CrossAxisAlignment.Start, mainAxisSize: MainAxisSize.Min, children: DartList<Widget>.Of(new Widget[]
            {
                new Text(slot == GearSlot.Amulet ? $"{GearItems.Label(slot)} {i + 1}" : GearItems.Label(slot), style: UiText.Detail(k)),
                new Text(piece?.Name ?? (never ? "No se monta" : "Vacía"), style: UiText.Body(k, color: piece is null ? UiColors.InkMuted : UiColors.Ink)),
                piece is null ? new SizedBox(default(SizedBox.CtorShrink)) : new Text(piece.Effect, style: UiText.Detail(k, color: UiColors.Moss)),
            }))),
        };
        if (piece is not null)
        {
            bool full = slot == GearSlot.Bags && !gear.Bags.IsEmpty;
            if (slot == GearSlot.Bags) row.Add(new UiButton(label: "Abrir", onTap: hooks.OpenBags));
            row.Add(new SizedBox(width: UiSpace.Xs * k));
            row.Add(full ? new Text("Con cosas", style: UiText.Detail(k)) : new UiButton(label: "Quitar", onTap: () => hooks.TakeOff(slot, i)));
        }
        return new Padding(padding: new EdgeInsets(default(EdgeInsets.CtorOnly), bottom: UiSpace.Sm * k), child: new Row(children: row));
    }
}

/// <summary>Las dos pestañas de Equipo: «Tú» y «Tus criaturas».</summary>
public class EquipmentView(PauseMenuController menu, CharacterHooks you, CreatureGearHooks creatures, Key key = null) : StatelessWidget(key)
{
    public override Widget Build(BuildContext context)
    {
        double k = UiScale.Of(context);
        bool pals = menu.State.Creatures;
        return new Column(crossAxisAlignment: CrossAxisAlignment.Start, mainAxisSize: MainAxisSize.Min, children: DartList<Widget>.Of(new Widget[]
        {
            new Row(mainAxisSize: MainAxisSize.Min, children: DartList<Widget>.Of(new Widget[]
            {
                new UiChip("Tú", !pals, onTap: () => menu.PickCreatures(false)),
                new SizedBox(width: UiSpace.Sm * k),
                new UiChip("Tus criaturas", pals, onTap: () => menu.PickCreatures(true)),
            })),
            new SizedBox(height: UiSpace.Md * k),
            new Flexible(child: pals ? new CreatureGearView(creatures) : new CharacterView(you)),
        }));
    }
}
