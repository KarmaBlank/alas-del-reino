// Traducido de features/menu/presentation/character_view.dart.
#nullable disable
namespace Worldloom.Features.Menu.Presentation;


/// <summary>Lo que la pantalla de personaje lee y cambia del juego.</summary>
public partial class CharacterHooks
{
    /// <summary>
    /// La mano, que es la barra (`combate.md` §6). Sin ella, solo se
    /// explica con texto.
    /// </summary>
    public readonly HandHooks Hand;
    /// <summary>Lo puesto ahora (id o null).</summary>
    public readonly System.Func<string> Armor;
    /// <summary>Lo puesto ahora (id o null).</summary>
    public readonly System.Func<string> Trinket;
    /// <summary>Avisa cuando cambia lo puesto (el equipo del combate).</summary>
    public readonly Listenable Changed;
    /// <summary>Cuántos hay de un id en la mochila.</summary>
    public readonly System.Func<string, long> Count;
    /// <summary>
    /// Ponerse [id] (lo anterior vuelve a la mochila). false: no se pudo
    /// (en plena pelea; el juego lo dice).
    /// </summary>
    public readonly System.Func<string, bool> Wear;
    /// <summary>Quitarse lo de la ranura (vuelve a la mochila).</summary>
    public readonly System.Func<GearSlotOfCharacterSheet, bool> TakeOff;

    public CharacterHooks(System.Func<string> armor, System.Func<string> trinket, Listenable changed, System.Func<string, long> count, System.Func<string, bool> wear, System.Func<GearSlotOfCharacterSheet, bool> takeOff, HandHooks hand = null)
    {
        this.Armor = armor;
        this.Trinket = trinket;
        this.Changed = changed;
        this.Count = count;
        this.Wear = wear;
        this.TakeOff = takeOff;
        this.Hand = hand;
    }
}

/// <summary>
/// La barra vista desde Personaje: lo que hay en cada casilla, cuál
/// está elegida (lo que llevas en la mano) y cómo elegir otra.
/// </summary>
public partial class HandHooks
{
    /// <summary>Las casillas de la barra, de la 1 a la 8.</summary>
    public readonly System.Func<DartList<ItemStack>> Bar;
    /// <summary>La casilla elegida (0–7).</summary>
    public readonly System.Func<long> Selected;
    /// <summary>Elegir otra casilla: es lo mismo que apretar 1–8.</summary>
    public readonly System.Action<long> Select;
    /// <summary>Avisa cuando cambia la barra o la casilla elegida.</summary>
    public readonly Listenable Changed;

    public HandHooks(System.Func<DartList<ItemStack>> bar, System.Func<long> selected, System.Action<long> select, Listenable changed)
    {
        this.Bar = bar;
        this.Selected = selected;
        this.Select = select;
        this.Changed = changed;
    }
}

/// <summary>
/// Personaje (`ui.md` §13.7): el viajero a la izquierda con lo puesto, las
/// dos ranuras con sus efectos y, abajo, lo que tienes para ponerte. Clic
/// en un objeto lo pone en su ranura; también se arrastra a la ranura.
/// </summary>
public partial class CharacterView : StatefulWidget
{
    public readonly CharacterHooks Hooks;

    public CharacterView(CharacterHooks hooks, Key key = null) : base(key: key)
    {
        this.Hooks = hooks;
    }

    public override State<CharacterView> CreateState()
    {
        return new CharacterViewState();
    }
}

public partial class CharacterViewState : State<CharacterView>
{

    public void _wear(string id)
    {
        _ = ((CharacterView)(object)Widget).Hooks.Wear(id);
        SetState(() =>
        {
        });
    }

    public void _takeOff(GearSlotOfCharacterSheet s)
    {
        _ = ((CharacterView)(object)Widget).Hooks.TakeOff(s);
        SetState(() =>
        {
        });
    }

    public override global::Worldloom.Interfaz.Widget Build(BuildContext context)
    {
        double k = UiScale.Of(context);
        var h = ((CharacterView)(object)Widget).Hooks;
        return new ListenableBuilder(listenable: Listenable.Merge(DartList<Listenable>.Of(new Listenable[]
        {
            h.Changed,
            (h.Hand is { } t1_ ? t1_.Changed : default(Listenable)),
        })), builder: (BuildContext context2, global::Worldloom.Interfaz.Widget _1) =>
        {
            var armor = h.Armor();
            var trinket = h.Trinket();
            var bag = CharacterSheet.Wearables(h.Count);
            return new SingleChildScrollView(child: new Column(crossAxisAlignment: CrossAxisAlignment.Start, mainAxisSize: MainAxisSize.Min, children: D.Build(new DartList<global::Worldloom.Interfaz.Widget>(), l2_ =>
            {
                l2_.Add(new Row(crossAxisAlignment: CrossAxisAlignment.Start, children: DartList<global::Worldloom.Interfaz.Widget>.Of(new global::Worldloom.Interfaz.Widget[]
                {
                    new TravelerFigure(armor: armor, trinket: trinket),
                    new SizedBox(width: UiSpace.Xl * k),
                    new Expanded(child: new Column(crossAxisAlignment: CrossAxisAlignment.Stretch, children: D.Build(new DartList<global::Worldloom.Interfaz.Widget>(), l3_ =>
                    {
                        foreach (var it4_ in DartList<(GearSlotOfCharacterSheet, string)>.Of(new (GearSlotOfCharacterSheet, string)[]
                        {
                            (GearSlotOfCharacterSheet.Armor, armor),
                            (GearSlotOfCharacterSheet.Trinket, trinket),
                        }))
                        {
                            var slot = it4_.Item1;
                            var id = it4_.Item2;
                            l3_.Add(new Padding(padding: new EdgeInsets(default(EdgeInsets.CtorOnly), bottom: UiSpace.Md * k), child: new SlotCard(slot: slot, id: id, onDrop: _wear, onTakeOff: () => { _takeOff(slot); })));
                        }
                        if (h.Hand is var s5_ && s5_ is { } t6_ && t6_ is var hand)
                        {
                            l3_.Add(new HandCard(hand: hand));
                        }
                        else
                        {
                            l3_.Add(new Text(("En la mano va lo de la barra (1–8): herramientas " + "y armas no van aquí."), style: UiText.Detail(k)));
                        }
                    }))),
                })));
                l2_.Add(new SizedBox(height: UiSpace.Md * k));
                l2_.Add(new UiSectionTitle("En la mochila"));
                l2_.Add(new SizedBox(height: UiSpace.Xs * k));
                if (bag.IsEmpty)
                {
                    l2_.Add(new Text(("No tienes armaduras ni complementos. Se fabrican a mano o " + "en la mesa de trabajo."), style: UiText.Detail(k)));
                }
                else
                {
                    l2_.Add(new Wrap(spacing: UiSpace.Sm * k, runSpacing: UiSpace.Sm * k, children: D.Build(new DartList<global::Worldloom.Interfaz.Widget>(), l7_ =>
                    {
                        foreach (var id in bag)
                        {
                            l7_.Add(new BagItem(id: id, count: h.Count(id), onTap: () => { _wear(id); }));
                        }
                    })));
                }
                l2_.Add(new SizedBox(height: UiSpace.Sm * k));
                l2_.Add(new UiKeyLegend(D.Build(new DartList<(string, string)>(), l8_ =>
                {
                    l8_.Add(("Clic", "ponerte"));
                    if (h.Hand is not null)
                    {
                        l8_.Add(("1–8", "cambiar la mano"));
                    }
                    l8_.Add(("Arrastrar", "a su ranura"));
                    l8_.Add(("Esc", "volver"));
                })));
            })));
        });
    }
}

/// <summary>
/// Una ranura: ícono, nombre, efectos y «Quitar». Recibe lo que se
/// arrastra si es de esa ranura (borde de oro mientras pasa encima).
/// </summary>
public partial class SlotCard : StatelessWidget
{
    public readonly GearSlotOfCharacterSheet Slot;
    public readonly string Id;
    public readonly System.Action<string> OnDrop;
    public readonly System.Action OnTakeOff;

    public SlotCard(GearSlotOfCharacterSheet slot, string id, System.Action<string> onDrop, System.Action onTakeOff)
    {
        this.Slot = slot;
        this.Id = id;
        this.OnDrop = onDrop;
        this.OnTakeOff = onTakeOff;
    }

    public override Widget Build(BuildContext context)
    {
        double k = UiScale.Of(context);
        var id = this.Id;
        return new DragTarget<string>(onWillAcceptWithDetails: (DragTargetDetails<string> d) => CharacterSheet.SlotOf(((string)(object)d.Data)) == Slot, onAcceptWithDetails: (DragTargetDetails<string> d) => { OnDrop(((string)(object)d.Data)); }, builder: (BuildContext context2, DartList<string> candidates, DartList<object> _1) => new UiCard(shadow: false, highlight: candidates.IsNotEmpty ? 1.0 : 0.0, padding: new EdgeInsets(default(EdgeInsets.CtorAll), UiSpace.Md * k), child: new Row(crossAxisAlignment: CrossAxisAlignment.Start, children: D.Build(new DartList<Widget>(), l9_ =>
        {
            l9_.Add(new Container(width: 56L * k, height: 56L * k, alignment: Alignment.Center, decoration: new BoxDecoration(color: UiColors.PaperDeep, borderRadius: new BorderRadius(default(BorderRadius.CtorCircular), UiRadius.Md * k), border: Border.All(color: UiColors.InkSoft, width: 1.2 * k)), child: (id is null) ? (StatelessWidget)(new Text(DartString.At(Slot.Label, 0L), style: UiText.Subtitle(k, color: UiColors.Missing))) : (StatelessWidget)(new ItemIcon(id, size: 44L * k))));
            l9_.Add(new SizedBox(width: UiSpace.Md * k));
            l9_.Add(new Expanded(child: new Column(crossAxisAlignment: CrossAxisAlignment.Start, children: D.Build(new DartList<Widget>(), l10_ =>
            {
                l10_.Add(new Text(Slot.Label, style: UiText.Label(k)));
                l10_.Add(new Text((id is null) ? "Nada puesto" : CharacterSheet.Name(id), style: UiText.Body(k).CopyWith(fontWeight: FontWeight.W700)));
                foreach (var line in CharacterSheet.Effects(Slot, id))
                {
                    l10_.Add(new Text(line, style: UiText.Detail(k, color: (id is null) ? UiColors.InkMuted : UiColors.Moss)));
                }
            }))));
            if (id is not null)
            {
                l9_.Add(new UiButton(label: "Quitar", onTap: OnTakeOff));
            }
        }))));
    }
}

/// <summary>
/// La mano: lo elegido en la barra, cómo pega y las 8 casillas para
/// elegir otra con un clic (igual que 1–8). No es una ranura aparte: la
/// mano es la barra (`combate.md` §6).
/// </summary>
public partial class HandCard : StatelessWidget
{
    public readonly HandHooks Hand;

    public HandCard(HandHooks hand)
    {
        this.Hand = hand;
    }

    public override Widget Build(BuildContext context)
    {
        double k = UiScale.Of(context);
        var bar = Hand.Bar();
        long sel = Hand.Selected();
        ItemStack held = (sel < bar.Length) ? (ItemStack)(bar[sel]) : (ItemStack)(null);
        return new UiCard(shadow: false, padding: new EdgeInsets(default(EdgeInsets.CtorAll), UiSpace.Md * k), child: new Column(crossAxisAlignment: CrossAxisAlignment.Start, children: D.Build(new DartList<Widget>(), l11_ =>
        {
            l11_.Add(new Text($"Mano · casilla {sel + 1} de la barra", style: UiText.Label(k)));
            l11_.Add(new Text((held is null) ? "Nada: los puños" : held.Def.Name, style: UiText.Body(k).CopyWith(fontWeight: FontWeight.W700)));
            foreach (var line in CharacterSheet.HandLines((held is { } t12_ ? t12_.Id : default(string))))
            {
                l11_.Add(new Text(line, style: UiText.Detail(k, color: UiColors.Moss)));
            }
            l11_.Add(new SizedBox(height: UiSpace.Sm * k));
            l11_.Add(new Wrap(spacing: UiSpace.Xs * k, runSpacing: UiSpace.Xs * k, children: D.Build(new DartList<Widget>(), l13_ =>
            {
                for (long iLoop = 0; iLoop < bar.Length; iLoop++)
                {
                    long i = iLoop;
                    l13_.Add(new BarSlot(number: i + 1, stack: bar[i], selected: i == sel, onTap: () => { Hand.Select(i); }));
                }
            })));
        })));
    }
}

/// <summary>
/// Una casilla de la barra en Personaje: número, ícono y borde de oro
/// si es la elegida (R5: además, el número va en negrita).
/// </summary>
public partial class BarSlot : StatelessWidget
{
    public readonly long Number;
    public readonly ItemStack Stack;
    public readonly bool Selected;
    public readonly System.Action OnTap;

    public BarSlot(long number, ItemStack stack, bool selected, System.Action onTap)
    {
        this.Number = number;
        this.Stack = stack;
        this.Selected = selected;
        this.OnTap = onTap;
    }

    public override Widget Build(BuildContext context)
    {
        double k = UiScale.Of(context);
        var stack = this.Stack;
        return new Semantics(button: true, selected: Selected, label: $"Casilla {Number}{((stack is null) ? ", vacía" : $", {stack.Def.Name}")}", child: new MouseRegion(cursor: SystemMouseCursors.Click, child: new GestureDetector(onTap: OnTap, child: new AnimatedContainer(duration: UiMotion.Quick, width: 44L * k, height: 44L * k, decoration: new BoxDecoration(color: Selected ? UiColors.PaperSolid : UiColors.PaperDeep, borderRadius: new BorderRadius(default(BorderRadius.CtorCircular), UiRadius.Sm * k), border: Border.All(color: Selected ? UiColors.Gold : UiColors.InkSoft, width: (Selected ? 2.4 : 1.2) * k)), child: new ExcludeSemantics(child: new global::Worldloom.Interfaz.Stack(children: D.Build(new DartList<Widget>(), l14_ =>
        {
            if (stack is not null)
            {
                l14_.Add(new Center(child: new ItemIcon(stack.Id, size: 30L * k)));
            }
            l14_.Add(new Positioned(left: 3L * k, top: 1L * k, child: new Text($"{Number}", style: UiText.Detail(k, color: Selected ? UiColors.GoldInk : UiColors.InkMuted).CopyWith(fontSize: UiFontSize.Tiny * k, fontWeight: Selected ? FontWeight.W800 : FontWeight.W500))));
        })))))));
    }
}

/// <summary>
/// Un objeto de la mochila que se puede poner: clic lo pone; también se
/// arrastra a su ranura.
/// </summary>
public partial class BagItem : StatelessWidget
{
    public readonly string Id;
    public readonly long Count;
    public readonly System.Action OnTap;

    public BagItem(string id, long count, System.Action onTap)
    {
        this.Id = id;
        this.Count = count;
        this.OnTap = onTap;
    }

    public override Widget Build(BuildContext context)
    {
        double k = UiScale.Of(context);
        var slot = CharacterSheet.SlotOf(Id);
        var card = new UiCard(shadow: false, width: 200.0, padding: new EdgeInsets(default(EdgeInsets.CtorAll), UiSpace.Sm * k), child: new Row(children: DartList<Widget>.Of(new Widget[]
        {
            new ItemIcon(Id, size: 32L * k),
            new SizedBox(width: UiSpace.Sm * k),
            new Expanded(child: new Column(crossAxisAlignment: CrossAxisAlignment.Start, children: D.Build(new DartList<Widget>(), l15_ =>
            {
                l15_.Add(new Text((Count > 1) ? $"{CharacterSheet.Name(Id)} ×{Count}" : CharacterSheet.Name(Id), style: UiText.Detail(k, color: UiColors.Ink), maxLines: 1L, overflow: TextOverflow.Ellipsis));
                l15_.Add(new Text(slot.Label, style: UiText.Detail(k)));
                foreach (var line in CharacterSheet.Effects(slot, Id))
                {
                    l15_.Add(new Text(line, style: UiText.Detail(k)));
                }
            }))),
        })));
        return new MouseRegion(cursor: SystemMouseCursors.Click, child: new Draggable<string>(data: Id, feedback: new MaterialSheet(type: MaterialType.Transparency, child: new Opacity(opacity: 0.85, child: new ItemIcon(Id, size: 44L * k))), childWhenDragging: new Opacity(opacity: 0.4, child: card), child: new GestureDetector(onTap: OnTap, child: card)));
    }
}

/// <summary>
/// El viajero dibujado en tinta sobre el papel, con el color de la
/// armadura en el torso y el complemento como un dije al cuello. Una
/// silueta y no una vista 3D: cuesta nada y se lee igual (§13.7).
/// </summary>
public partial class TravelerFigure : StatelessWidget
{
    public readonly string Armor;
    public readonly string Trinket;

    public TravelerFigure(Key key = null, string armor = null, string trinket = null) : base(key: key)
    {
        this.Armor = armor;
        this.Trinket = trinket;
    }

    /// <summary>El tono de cada armadura en la figura (ropa de viaje: lino).</summary>
    public static Color Tint(string armor)
    {
        return ((Color)(armor switch
        {
            "peto_corteza" => new Color(0xFF8B5E3CL),
            "cota_cuero" => new Color(0xFFA8703FL),
            "cota_escamas" => new Color(0xFF4E7D73L),
            "manto_plumas" => new Color(0xFFE6D8B8L),
            _ => new Color(0xFFCFC2A4L),
        }));
    }

    public override Widget Build(BuildContext context)
    {
        double k = UiScale.Of(context);
        return new Container(width: 170L * k, height: 250L * k, decoration: new BoxDecoration(color: UiColors.PaperDeep, borderRadius: new BorderRadius(default(BorderRadius.CtorCircular), UiRadius.Lg * k), border: Border.All(color: UiColors.InkSoft, width: 1.2 * k)), child: new AnimatedSwitcher(duration: UiMotion.Change, child: new CustomPaint(key: new ValueKey<string>($"{D.S(Armor)}-{D.S(Trinket)}"), size: new Size(170L * k, 250L * k), painter: new FigurePainter(Tint(Armor), Trinket is not null, Armor == "manto_plumas"))));
    }
}

public partial class FigurePainter : CustomPainter
{
    public readonly Color Body;
    public readonly bool Charm;
    public readonly bool Cape;

    public FigurePainter(Color body, bool charm, bool cape)
    {
        this.Body = body;
        this.Charm = charm;
        this.Cape = cape;
    }

    public override void Paint(Canvas canvas, Size size)
    {
        double w = size.Width;
        double h = size.Height;
        double cx = w / 2L;
        var ink = new global::Worldloom.Interfaz.Paint();
        ink.Color = UiColors.Ink;
        ink.Style = PaintingStyle.Stroke;
        ink.StrokeWidth = w * 0.018;
        ink.StrokeJoin = StrokeJoin.Round;
        var skin = new global::Worldloom.Interfaz.Paint();
        skin.Color = new Color(0xFFF0D9B5L);
        var cloth = new global::Worldloom.Interfaz.Paint();
        cloth.Color = Body;
        var legs = new global::Worldloom.Interfaz.Paint();
        legs.Color = new Color(0xFF6E5C48L);
        // Piernas.
        foreach (double dx in DartList<double>.Of(new double[] { -0.07, 0.07 }))
        {
            var r = new RRect(default(RRect.CtorFromRectAndRadius), new Rect(default(Rect.CtorFromCenter), center: new Offset(cx + dx * w, h * 0.78), width: w * 0.11, height: h * 0.26), new Radius(default(Radius.CtorCircular), w * 0.04));
            canvas.DrawRRect(r, legs);
            canvas.DrawRRect(r, ink);
        }
        // Capa (manto de plumas): detrás del torso, más ancha abajo.
        if (Cape)
        {
            var p = new Path();
            p.MoveTo(cx - w * 0.17, h * 0.33);
            p.LineTo(cx + w * 0.17, h * 0.33);
            p.LineTo(cx + w * 0.30, h * 0.72);
            p.QuadraticBezierTo(cx, h * 0.78, cx - w * 0.30, h * 0.72);
            p.Close();
            canvas.DrawPath(p, cloth);
            canvas.DrawPath(p, ink);
        }
        // Brazos.
        foreach (double s in DartList<double>.Of(new double[] { -1.0, 1.0 }))
        {
            var r = new RRect(default(RRect.CtorFromRectAndRadius), new Rect(default(Rect.CtorFromCenter), center: new Offset(cx + s * w * 0.22, h * 0.46), width: w * 0.09, height: h * 0.24), new Radius(default(Radius.CtorCircular), w * 0.04));
            canvas.DrawRRect(r, cloth);
            canvas.DrawRRect(r, ink);
        }
        // Torso.
        var torso = new RRect(default(RRect.CtorFromRectAndRadius), new Rect(default(Rect.CtorFromLTRB), cx - w * 0.17, h * 0.31, cx + w * 0.17, h * 0.66), new Radius(default(Radius.CtorCircular), w * 0.07));
        canvas.DrawRRect(torso, cloth);
        canvas.DrawRRect(torso, ink);
        // Cinturón.
        canvas.DrawLine(new Offset(cx - w * 0.17, h * 0.6), new Offset(cx + w * 0.17, h * 0.6), ink);
        // Cabeza.
        var head = new Offset(cx, h * 0.2);
        canvas.DrawCircle(head, w * 0.1, skin);
        canvas.DrawCircle(head, w * 0.1, ink);
        // Complemento: un dije de oro al cuello.
        if (Charm)
        {
            var at = new Offset(cx, h * 0.37);
            canvas.DrawLine(new Offset(cx - w * 0.06, h * 0.31), at, D.Also(ink, o17_ => { o17_.StrokeWidth = w * 0.01; }));
            canvas.DrawLine(new Offset(cx + w * 0.06, h * 0.31), at, ink);
            canvas.DrawCircle(at, w * 0.035, D.Also(new global::Worldloom.Interfaz.Paint(), o18_ => { o18_.Color = UiColors.Gold; }));
            canvas.DrawCircle(at, w * 0.035, ink);
        }
    }

    public override bool ShouldRepaint(CustomPainter old_)
    {
        FigurePainter old = (FigurePainter)old_;
        return (old.Body != Body) || (old.Charm != Charm) || (old.Cape != Cape);
    }
}
