// Traducido de features/building/presentation/building_ui.dart.
#nullable disable
namespace Worldloom.Features.Building.Presentation;
using Inventory = global::Worldloom.Features.Inventory.Domain.Inventory;
using Pieces = global::Worldloom.Features.Building.Domain.Pieces;


/// <summary>
/// Lo que se ve de la fase 9 (`construccion.md` §5–§8), con el estilo
/// cuaderno de la fase 3: la barra de piezas y el aviso del modo
/// construcción, el aviso de la E a pie, los paneles (cofre, alforjas,
/// viaje, ave) y el negro del viaje rápido.
/// </summary>
public partial class BuildingOverlay : StatelessWidget
{
    /// <summary>
    /// El panel de la estación abierta (`estaciones.md` §4): lo pone el
    /// controlador de las estaciones.
    /// </summary>
    public static System.Func<Widget> StationPanel;
    public readonly BuildingController Controller;

    public BuildingOverlay(BuildingController controller, Key key = null) : base(key: key)
    {
        this.Controller = controller;
    }

    public override Widget Build(BuildContext context)
    {
        var c = Controller;
        return new Stack(children: DartList<Widget>.Of(new Widget[]
        {
            new Positioned(default(Positioned.CtorFill), child: new IgnorePointer(child: new ValueListenableBuilder<double>(valueListenable: c.Fade, builder: (BuildContext context2, double f, Widget _1) => (f <= 0L) ? (SingleChildRenderObjectWidget)(new SizedBox(default(SizedBox.CtorShrink))) : (SingleChildRenderObjectWidget)(new ColoredBox(color: new Color(0xFF000000L).WithValues(alpha: f)))))),
            new Positioned(default(Positioned.CtorFill), child: new ValueListenableBuilder<bool>(valueListenable: c.Active, builder: (BuildContext context2, bool active, Widget _1) => active ? (SingleChildRenderObjectWidget)(new IgnorePointer(child: new BuildBar(c))) : (SingleChildRenderObjectWidget)(new SizedBox(default(SizedBox.CtorShrink))))),
            new Positioned(default(Positioned.CtorFill), child: new ValueListenableBuilder<BuildPanel>(valueListenable: c.Panel, builder: (BuildContext context2, BuildPanel p, Widget _1) => new AnimatedSwitcher(duration: UiMotion.Enter, reverseDuration: UiMotion.Exit, transitionBuilder: (Widget child, Animation<double> anim) => new FadeTransition(opacity: anim, child: new IgnoreWhileLeaving(animation: anim, child: child)), child: (p is null) ? (Widget)(new SizedBox(default(SizedBox.CtorShrink))) : (Widget)(new ListenableBuilder(key: new ValueKey<BuildPanel>(p), listenable: new WhileOpen(c.Revision, () => ((BuildPanel)(object)c.Panel.Value) == p), builder: (BuildContext context3, Widget _1) => ((Widget)(p switch
            {
                var c1_ when c1_ == BuildPanel.Chest => new ChestPanelOfChestPanel(storage: c.Storage, refresh: new WhileOpen(Listenable.Merge(DartList<Listenable>.Of(new Listenable[] { c.Revision, c.Camp.Revision })), () => ((BuildPanel)(object)c.Panel.Value) == p), onClose: c.ClosePanel),
                var c2_ when c2_ == BuildPanel.Bags => new ChestPanel(c),
                var c3_ when c3_ == BuildPanel.Travel => new TravelPanel(c),
                var c4_ when c4_ == BuildPanel.Gear => new GearPanel(c),
                var c5_ when c5_ == BuildPanel.Station => (StationPanel is { } t6_ ? t6_() : default(Widget)) ?? new SizedBox(default(SizedBox.CtorShrink)),
            }))))))),
        }));
    }
}

/// <summary>Pasa los avisos de [source] solo mientras [open] diga que sí.</summary>
public partial class WhileOpen : Listenable
{
    public readonly Listenable Source;
    public readonly System.Func<bool> Open;
    public readonly DartMap<System.Action, System.Action> _wrapped = new DartMap<System.Action, System.Action>();

    public WhileOpen(Listenable source, System.Func<bool> open)
    {
        this.Source = source;
        this.Open = open;
    }

    public void AddListener(System.Action listener)
    {
        void gated()
        {
            if (Open())
            {
                listener();
            }
        }
        _wrapped[listener] = gated;
        Source.AddListener(gated);
    }

    public void RemoveListener(System.Action listener)
    {
        System.Action gated = _wrapped.Remove(listener);
        if (gated is not null)
        {
            Source.RemoveListener(gated);
        }
    }
}

/// <summary>Deja pasar los clics a través de un panel que se está yendo.</summary>
public partial class IgnoreWhileLeaving : StatelessWidget
{
    public readonly global::Worldloom.Interfaz.Animation<double> Animation;
    public readonly Widget Child;

    public IgnoreWhileLeaving(global::Worldloom.Interfaz.Animation<double> animation, Widget child)
    {
        this.Animation = animation;
        this.Child = child;
    }

    public override Widget Build(BuildContext context)
    {
        return new AnimatedBuilder(animation: Animation, builder: (BuildContext context2, Widget child) => new IgnorePointer(ignoring: (Animation.Status == AnimationStatus.Reverse) || (Animation.Status == AnimationStatus.Dismissed), child: child), child: Child);
    }
}

/// <summary>
/// La pista de construir (`'B  Fundar una base aquí'`, …) como aviso de
/// interacción con teclas (`ui.md` R8), con fundido.
/// </summary>
public partial class BuildingHintView : StatelessWidget
{
    public readonly BuildingController Controller;

    public BuildingHintView(BuildingController controller, Key key = null) : base(key: key)
    {
        this.Controller = controller;
    }

    public override Widget Build(BuildContext context)
    {
        return new ValueListenableBuilder<string>(valueListenable: Controller.Hint, builder: (BuildContext context2, string text, Widget _1) => new AnimatedSwitcher(duration: UiMotion.Quick, child: (text is null) ? (Widget)(new SizedBox(default(SizedBox.CtorShrink))) : (Widget)(new UiPrompt(text, key: new ValueKey<string>(text)))));
    }
}

/// <summary>La barra de piezas: la página de 9, con el costo de la elegida.</summary>
public partial class BuildBar : StatelessWidget
{
    public readonly BuildingController C;

    public BuildBar(BuildingController c)
    {
        this.C = c;
    }

    public override Widget Build(BuildContext context)
    {
        double k = InventoryUiLib.UiScaleOf(context);
        return new ListenableBuilder(listenable: Listenable.Merge(DartList<Listenable>.Of(new Listenable[] { C.Selected, C.Revision })), builder: (BuildContext context2, Widget _1) =>
        {
            long sel = D.L(C.Selected.Value);
            long page = D.DivInt(sel, BuildingController.PageSize);
            long pages = D.Ceil(((double)Pieces.All.Length / BuildingController.PageSize));
            long first = page * BuildingController.PageSize;
            var def = Pieces.All[sel];
            var @base = C.ActiveBase;
            DartList<(long, Inventory)> chests = (@base is null) ? new DartList<(long, Inventory)>() : C.State.ChestsOf(@base.Id);
            long have(string id)
            {
                long n = C.Inventory.Count(id);
                foreach (var it7_ in chests)
                {
                    var ch = it7_.Item2;
                    n += ch.Count(id);
                }
                return n;
            }
            return new Stack(children: DartList<Widget>.Of(new Widget[]
            {
                new Center(child: new Container(width: 6L * k, height: 6L * k, decoration: new BoxDecoration(color: Notebook.PaperSolid, shape: BoxShape.Circle, border: Border.All(color: Notebook.Ink, width: 1.2)))),
                new Align(alignment: Alignment.TopCenter, child: new Padding(padding: new EdgeInsets(default(EdgeInsets.CtorOnly), top: UiSpace.Edge * k), child: new UiCard(child: new Text((@base is null) ? "Modo construcción" : $"{@base.Name}  ·  {C.State.CountOf(@base.Id)} piezas", style: UiText.Subtitle(k))))),
                new Align(alignment: Alignment.BottomCenter, child: new Padding(padding: new EdgeInsets(default(EdgeInsets.CtorOnly), bottom: UiSpace.Edge * k), child: new Column(mainAxisSize: MainAxisSize.Min, children: DartList<Widget>.Of(new Widget[]
                {
                    new BuildingHintView(controller: C),
                    new SizedBox(height: UiSpace.Sm * k),
                    new UiCard(padding: new EdgeInsets(default(EdgeInsets.CtorAll), UiSpace.Md * k), child: new Column(mainAxisSize: MainAxisSize.Min, children: DartList<Widget>.Of(new Widget[]
                    {
                        new Text(def.Name, style: UiText.Subtitle(k)),
                        new SizedBox(height: UiSpace.Xs * k),
                        new Row(mainAxisSize: MainAxisSize.Min, children: D.Build(new DartList<Widget>(), l8_ =>
                        {
                            foreach (var e in def.Cost.Entries)
                            {
                                l8_.AddAll(DartList<Widget>.Of(new Widget[]
                                {
                                    new ItemIcon(((string)(object)e.Key), size: 22L * k),
                                    new Text($" {have(((string)(object)e.Key))}/{D.L(e.Value)}   ", style: UiText.Body(k, color: (have(((string)(object)e.Key)) >= D.L(e.Value)) ? UiColors.Ink : UiColors.Ember)),
                                }));
                            }
                            if (def.Stone)
                            {
                                l8_.Add(new Text("· pide mesa de trabajo", style: UiText.Detail(k)));
                            }
                        })),
                        new SizedBox(height: 6L * k),
                        new Row(mainAxisSize: MainAxisSize.Min, children: D.Build(new DartList<Widget>(), l9_ =>
                        {
                            for (long i = 0; i < BuildingController.PageSize; i++)
                            {
                                if (first + i < Pieces.All.Length)
                                {
                                    l9_.Add(new Padding(padding: new EdgeInsets(default(EdgeInsets.CtorSymmetric), horizontal: 3L * k), child: new PieceSlot(Pieces.All[first + i], key: new ValueKey<long>(first + i), number: i + 1, selected: (first + i) == sel, size: 54L * k)));
                                }
                            }
                        })),
                        new SizedBox(height: UiSpace.Sm * k),
                        new UiKeyLegend(DartList<(string, string)>.Of(new (string, string)[]
                        {
                            ("F", $"página {page + 1}/{pages}"),
                            ("WASD · Espacio / Ctrl o C · Shift", "mover · subir / bajar · rápido"),
                            ("Q", "catálogo"),
                            ("Rueda", "acercar"),
                            ("B", "salir"),
                        })),
                    }))),
                })))),
            }));
        });
    }
}

public partial class PieceSlot : StatelessWidget
{
    public readonly PieceDef Def;
    public readonly long Number;
    public readonly bool Selected;
    public readonly double Size;

    public PieceSlot(PieceDef def, long number, bool selected, double size, Key key = null) : base(key: key)
    {
        this.Def = def;
        this.Number = number;
        this.Selected = selected;
        this.Size = size;
    }

    public override Widget Build(BuildContext context)
    {
        return new Container(width: Size, height: Size, decoration: new BoxDecoration(color: Notebook.Paper.WithValues(alpha: 0.85), borderRadius: new BorderRadius(default(BorderRadius.CtorCircular), Size * 0.18), border: Border.All(color: Selected ? Notebook.Gold : Notebook.InkSoft, width: Selected ? 3.0 : 1.4)), child: new Stack(children: DartList<Widget>.Of(new Widget[]
        {
            new Positioned(default(Positioned.CtorFill), child: new Padding(padding: new EdgeInsets(default(EdgeInsets.CtorAll), Size * 0.12), child: new CustomPaint(painter: new PieceIconPainter(Def.Id)))),
            new Positioned(left: Size * 0.08, top: Size * 0.02, child: new Text($"{Number}", style: Notebook.Text(Size * 0.22, bold: true))),
        })));
    }
}

/// <summary>Un panel de papel centrado con título y «Esc cerrar».</summary>
public partial class BuildingUiSheet : StatelessWidget
{
    public readonly string Title;
    public readonly Widget Child;
    public readonly BuildingController C;

    public BuildingUiSheet(string title, Widget child, BuildingController c)
    {
        this.Title = title;
        this.Child = child;
        this.C = c;
    }

    public override Widget Build(BuildContext context)
    {
        double k = InventoryUiLib.UiScaleOf(context);
        // Panel modal del sistema (`ui.md` R10).
        return new Stack(children: DartList<Widget>.Of(new Widget[]
        {
            new Positioned(default(Positioned.CtorFill), child: new GestureDetector(onTap: C.ClosePanel, child: new ColoredBox(color: UiColors.Scrim))),
            new Center(child: new UiEnter(child: new Container(padding: new EdgeInsets(default(EdgeInsets.CtorAll), UiSpace.Xl * k), decoration: new BoxDecoration(color: UiColors.PaperSolid, borderRadius: new BorderRadius(default(BorderRadius.CtorCircular), UiRadius.Lg * k), border: Border.All(color: UiColors.InkSoft, width: 1.6 * k), boxShadow: UiShadows.Card(k)), child: new Column(mainAxisSize: MainAxisSize.Min, children: DartList<Widget>.Of(new Widget[]
            {
                new Row(mainAxisSize: MainAxisSize.Min, children: DartList<Widget>.Of(new Widget[]
                {
                    new Text(Title, style: UiText.Title(k)),
                    new SizedBox(width: UiSpace.Xl * k),
                    new GestureDetector(onTap: C.ClosePanel, child: new UiKeyHint(keyLabel: "Esc", action: "cerrar")),
                })),
                new SizedBox(height: UiSpace.Md * k),
                Child,
            }))))),
        }));
    }
}

public partial class Grid : StatelessWidget
{
    public readonly Inventory Inv;
    public readonly long Columns;
    public readonly System.Action<long> OnTap;
    /// <summary>
    /// Casillas a mostrar (las alforjas: 10, o 14 con una compañera de
    /// carga); null: todas.
    /// </summary>
    public readonly long? Count;

    public Grid(Inventory inv, long columns, System.Action<long> onTap, long? count = default)
    {
        this.Inv = inv;
        this.Columns = columns;
        this.OnTap = onTap;
        this.Count = count;
    }

    public override Widget Build(BuildContext context)
    {
        double k = InventoryUiLib.UiScaleOf(context);
        double s = 50L * k;
        return new SizedBox(width: Columns * (s + 4L * k), child: new Wrap(spacing: 4L * k, runSpacing: 4L * k, children: D.Build(new DartList<Widget>(), l10_ =>
        {
            for (long iLoop = 0; iLoop < (Count ?? Inv.Size); iLoop++)
            {
                long i = iLoop;
                l10_.Add(new GestureDetector(onTap: () => { OnTap(i); }, child: new Cell(Inv.Slots[i], size: s)));
            }
        })));
    }
}

public partial class Cell : StatelessWidget
{
    public readonly ItemStack Stack;
    public readonly double Size;

    public Cell(ItemStack stack, double size)
    {
        this.Stack = stack;
        this.Size = size;
    }

    public override Widget Build(BuildContext context)
    {
        var s = Stack;
        return new Container(width: Size, height: Size, decoration: new BoxDecoration(color: Notebook.Paper.WithValues(alpha: 0.85), borderRadius: new BorderRadius(default(BorderRadius.CtorCircular), Size * 0.18), border: Border.All(color: Notebook.InkSoft, width: 1.4)), child: (s is null) ? (global::Worldloom.Interfaz.Stack)(null) : (global::Worldloom.Interfaz.Stack)(new global::Worldloom.Interfaz.Stack(children: D.Build(new DartList<Widget>(), l11_ =>
        {
            l11_.Add(new Center(child: new ItemIcon(s.Id, size: Size * 0.78)));
            if (s.Count > 1)
            {
                l11_.Add(new Positioned(right: Size * 0.08, bottom: Size * 0.02, child: new Text($"{s.Count}", style: Notebook.Text(Size * 0.26, bold: true))));
            }
        }))));
    }
}

/// <summary>
/// Cofre (o alforjas) a la izquierda y la mochila a la derecha: clic
/// mueve la casilla entera al otro lado (§6).
/// </summary>
public partial class ChestPanel : StatelessWidget
{
    public readonly BuildingController C;

    public ChestPanel(BuildingController c)
    {
        this.C = c;
    }

    public override Widget Build(BuildContext context)
    {
        double k = InventoryUiLib.UiScaleOf(context);
        var chest = C.OpenChest;
        if (chest is null)
        {
            return new SizedBox(default(SizedBox.CtorShrink));
        }
        return new BuildingUiSheet(title: C.OpenChestName, c: C, child: new Row(mainAxisSize: MainAxisSize.Min, crossAxisAlignment: CrossAxisAlignment.Start, children: DartList<Widget>.Of(new Widget[]
        {
            new Column(mainAxisSize: MainAxisSize.Min, children: DartList<Widget>.Of(new Widget[]
            {
                new Grid(chest, columns: 6L, onTap: C.TakeFromChest, count: (((BuildPanel)(object)C.Panel.Value) == BuildPanel.Bags) ? (long?)(C.Gear.ShownSlots) : (long?)(null)),
                new SizedBox(height: 8L * k),
                new UiButton(label: "Dejar lo que ya hay aquí", onTap: C.DepositMatching),
            })),
            new SizedBox(width: 18L * k),
            new Column(mainAxisSize: MainAxisSize.Min, children: DartList<Widget>.Of(new Widget[]
            {
                new Text("Mochila", style: UiText.Subtitle(k)),
                new SizedBox(height: UiSpace.Sm * k),
                new Grid(C.Inventory, columns: 8L, onTap: C.PutInChest),
            })),
        })));
    }
}

/// <summary>Destinos con su costo en cristales de viaje (§7).</summary>
public partial class TravelPanel : StatelessWidget
{
    public readonly BuildingController C;

    public TravelPanel(BuildingController c)
    {
        this.C = c;
    }

    public override Widget Build(BuildContext context)
    {
        double k = InventoryUiLib.UiScaleOf(context);
        var list = C.Destinations;
        long have = C.Inventory.Count(TravelRules.Crystal);
        return new BuildingUiSheet(title: "Viaje rápido", c: C, child: new SizedBox(width: 420L * k, child: new Column(mainAxisSize: MainAxisSize.Min, children: D.Build(new DartList<Widget>(), l12_ =>
        {
            l12_.Add(new Row(children: DartList<Widget>.Of(new Widget[]
            {
                new ItemIcon(TravelRules.Crystal, size: 24L * k),
                new Text($"  Tienes {have}", style: UiText.Body(k)),
            })));
            l12_.Add(new SizedBox(height: 8L * k));
            if (list.IsEmpty)
            {
                l12_.Add(new Text(("Aún no hay otro lugar al que viajar: enciende fogatas o " + "despierta santuarios."), style: UiText.Detail(k)));
            }
            l12_.Add(new ConstrainedBox(constraints: new BoxConstraints(maxHeight: 360L * k), child: new ListView(shrinkWrap: true, children: D.Build(new DartList<Widget>(), l13_ =>
            {
                foreach (var it14_ in list)
                {
                    var spot = it14_.Item1;
                    long cost = it14_.Item2;
                    l13_.Add(new GestureDetector(onTap: () => { C.Travel(spot, cost); }, child: new Container(margin: new EdgeInsets(default(EdgeInsets.CtorOnly), bottom: 4L * k), padding: new EdgeInsets(default(EdgeInsets.CtorSymmetric), horizontal: 10L * k, vertical: 6L * k), decoration: new BoxDecoration(color: UiColors.PaperDeep, borderRadius: new BorderRadius(default(BorderRadius.CtorCircular), UiRadius.Md * k), border: Border.All(color: UiColors.InkFaint, width: 1.2 * k)), child: new Row(children: D.Build(new DartList<Widget>(), l15_ =>
                    {
                        l15_.Add(new Expanded(child: new Text($"{spot.Name}  ·  {D.ToStringAsFixed((C.DistanceTo(spot) / 1000L), 1L)} km", style: UiText.Body(k))));
                        l15_.Add(new Text((cost == 0) ? "gratis" : $"{cost} ", style: UiText.Body(k, color: (have >= cost) ? UiColors.Ink : UiColors.Ember).CopyWith(fontWeight: FontWeight.W700)));
                        if (cost > 0)
                        {
                            l15_.Add(new ItemIcon(TravelRules.Crystal, size: 20L * k));
                        }
                    })))));
                }
            }))));
        }))));
    }
}

/// <summary>
/// Equipo de tu criatura (`fauna_por_planeta.md` §5): silla, alforjas y
/// dos amuletos de la que tienes a mano (ave, montura o compañera), y lo
/// de la mochila que le va.
/// </summary>
public partial class GearPanel : StatelessWidget
{
    public readonly BuildingController C;

    public GearPanel(BuildingController c)
    {
        this.C = c;
    }

    public override Widget Build(BuildContext context)
    {
        double k = InventoryUiLib.UiScaleOf(context);
        var inv = C.Inventory;
        var g = C.ShownGear;
        var body = C.ShownBody;
        var wearable = D.Build(new DartList<long>(), l16_ =>
        {
            for (long i = 0; i < inv.Size; i++)
            {
                if (inv.Slots[i] is var s17_ && s17_ is { } t18_ && t18_ is var s && ((GearItems.ById(s.Id) is { } t19_ ? t19_.Fits(body) : default(bool?)) ?? false))
                {
                    l16_.Add(i);
                }
            }
        });
        var cells = D.Build(new DartList<(GearSlot, long)>(), l20_ =>
        {
            l20_.Add((GearSlot.Saddle, 0L));
            l20_.Add((GearSlot.Bags, 0L));
            for (long i = 0; i < Gear.AmuletSlots; i++)
            {
                l20_.Add((GearSlot.Amulet, i));
            }
        });
        return new BuildingUiSheet(title: $"Equipo de tu criatura · {C.ShownName}", c: C, child: new SizedBox(width: 480L * k, child: new Column(mainAxisSize: MainAxisSize.Min, children: D.Build(new DartList<Widget>(), l21_ =>
        {
            l21_.Add(new Row(mainAxisAlignment: MainAxisAlignment.SpaceEvenly, children: D.Build(new DartList<Widget>(), l22_ =>
            {
                foreach (var it23_ in cells)
                {
                    var s = it23_.Item1;
                    long i = it23_.Item2;
                    l22_.Add(new GestureDetector(onTap: () => { C.Unequip(s, i); }, child: new Column(mainAxisSize: MainAxisSize.Min, children: DartList<Widget>.Of(new Widget[]
                    {
                        new Cell((g.Worn(s, i) is null) ? (ItemStack)(null) : (ItemStack)(new ItemStack(g.Worn(s, i), 1L)), size: 60L * k),
                        new SizedBox(height: 4L * k),
                        new Text(((s == GearSlot.Saddle) && (!body.Rideable)) ? "No se monta" : (s == GearSlot.Amulet) ? $"{GearItems.Label(s)} {i + 1}" : GearItems.Label(s), style: UiText.Detail(k, color: UiColors.Ink)),
                    }))));
                }
            })));
            l21_.Add(new SizedBox(height: 8L * k));
            l21_.Add(new Text(g.Describe(), textAlign: TextAlign.Center, style: UiText.Detail(k)));
            l21_.Add(new SizedBox(height: 10L * k));
            if (g.HasBags)
            {
                l21_.Add(new UiButton(label: "Abrir alforjas", onTap: C.OpenBags));
            }
            l21_.Add(new SizedBox(height: 10L * k));
            l21_.Add(new Text(wearable.IsEmpty ? "Nada de tu mochila le va. Fabrica equipo en la mesa de trabajo." : "Clic para ponerlo (clic en un hueco lo quita):", style: UiText.Detail(k, color: UiColors.Ink)));
            l21_.Add(new SizedBox(height: UiSpace.Sm * k));
            l21_.Add(new Wrap(spacing: 4L * k, children: D.Build(new DartList<Widget>(), l24_ =>
            {
                foreach (long i in wearable)
                {
                    l24_.Add(new GestureDetector(onTap: () => { C.EquipFromSlot(i); }, child: new Cell(inv.Slots[i], size: 50L * k)));
                }
            })));
        }))));
    }
}
