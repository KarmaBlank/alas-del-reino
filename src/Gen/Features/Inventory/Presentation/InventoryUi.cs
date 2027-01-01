// Traducido de features/inventory/presentation/inventory_ui.dart.
#nullable disable
namespace Worldloom.Features.Inventory.Presentation;
using Inventory = global::Worldloom.Features.Inventory.Domain.Inventory;


/// <summary>
/// Lo que la UI del inventario necesita del juego (`recursos.md` §8). La
/// UI no conoce el mundo: solo lee estos valores y llama estas acciones.
/// </summary>
public interface InventoryUiModel
{

    global::Worldloom.Features.Inventory.Domain.Inventory Inventory { get; }

    /// <summary>Sube cuando cambia el inventario o las recetas (rearmar).</summary>
    ValueListenable<long> Revision { get; }

    ValueListenable<long> Selected { get; }

    ValueListenable<bool> Open { get; }

    ValueListenable<string> Prompt { get; }

    ValueListenable<DartList<string>> Toasts { get; }

    /// <summary>Lo elegido en la barra y qué hace, un momento (o null).</summary>
    ValueListenable<string> SlotHint { get; }

    ValueListenable<bool> HudVisible { get; }

    /// <summary>0..1: barra tenue montado o volando.</summary>
    ValueListenable<bool> BarDimmed { get; }

    DartList<Recipe> KnownRecipes { get; }

    bool NearCampfire();

    /// <summary>Junto a una mesa de trabajo (`construccion.md` §4).</summary>
    bool NearWorkbench();

    /// <summary>Lo que llevas puesto, para comparar en la ficha (§1).</summary>
    (string Armor, string Trinket) Worn { get; }

    void Craft(Recipe r);

    void Select(long slot);

    void MoveSlot(long from, long to);

    void SplitSlot(long i);

    void QuickMoveSlot(long i);

    void DropSlot(long i);

    /// <summary>Ordena la mochila (sin la barra) con [key] (`inventario.md` §3).</summary>
    void SortBag(StorageSort key = null);

    void CloseInventory();
}

/// <summary>
/// Atajo histórico: los colores salen de `UiColors` (`docs/specs/ui.md`).
/// Lo nuevo usa `lib/core/ui/` directamente.
/// </summary>
public static partial class Notebook
{
    public static readonly Color Paper = UiColors.Paper;
    public static readonly Color PaperSolid = UiColors.PaperSolid;
    public static readonly Color Ink = UiColors.Ink;
    public static readonly Color InkSoft = UiColors.InkSoft;
    public static readonly Color Gold = UiColors.Gold;
    public static readonly Color Missing = UiColors.Missing;

    public static TextStyle Text(double size, bool bold = false, Color color = null)
    {
        return new TextStyle(color: color ?? Ink, fontSize: size, fontWeight: bold ? FontWeight.W700 : FontWeight.W500, height: 1.15);
    }

    public static BoxDecoration Card(double radius = 14.0)
    {
        return new BoxDecoration(color: Paper, borderRadius: new BorderRadius(default(BorderRadius.CtorCircular), radius), border: Border.All(color: InkSoft, width: 1.6));
    }
}

// ── Una casilla ──────────────────────────────────────────────────────
public partial class InventoryUiSlot : StatelessWidget
{
    public readonly ItemStack Stack;
    public readonly double Size;
    public readonly bool Selected;
    public readonly bool Focused;
    public readonly bool Dim;

    public InventoryUiSlot(ItemStack stack, double size, bool selected = false, bool focused = false, bool dim = false)
    {
        this.Stack = stack;
        this.Size = size;
        this.Selected = selected;
        this.Focused = focused;
        this.Dim = dim;
    }

    public override Widget Build(BuildContext context)
    {
        var s = Stack;
        return new Container(width: Size, height: Size, decoration: new BoxDecoration(color: Notebook.Paper.WithValues(alpha: Dim ? 0.45 : 0.85), borderRadius: new BorderRadius(default(BorderRadius.CtorCircular), Size * 0.18), border: Border.All(color: Selected ? Notebook.Gold : Focused ? Notebook.Ink : Notebook.InkSoft, width: (Selected || Focused) ? 3.0 : 1.4)), child: (s is null) ? (Opacity)(null) : (Opacity)(new Opacity(opacity: Dim ? 0.55 : 1.0, child: new global::Worldloom.Interfaz.Stack(children: D.Build(new DartList<Widget>(), l1_ =>
        {
            l1_.Add(new Center(child: new ItemIcon(s.Id, size: Size * 0.78)));
            if (s.Count > 1)
            {
                l1_.Add(new Positioned(right: Size * 0.08, bottom: Size * 0.02, child: new Text($"{s.Count}", style: Notebook.Text(Size * 0.28, bold: true))));
            }
        })))));
    }
}

// ── Barra de herramientas (§4.3, §8.2) ───────────────────────────────
public partial class HotbarView : StatelessWidget
{
    public readonly InventoryUiModel Model;

    public HotbarView(InventoryUiModel model, Key key = null) : base(key: key)
    {
        this.Model = model;
    }

    public override Widget Build(BuildContext context)
    {
        double k = InventoryUiLib.UiScaleOf(context);
        return new ValueListenableBuilder<bool>(valueListenable: Model.HudVisible, builder: (BuildContext context2, bool visible, Widget _1) => (!visible) ? (SingleChildRenderObjectWidget)(new SizedBox(default(SizedBox.CtorShrink))) : (SingleChildRenderObjectWidget)(new RepaintBoundary(child: new AnimatedBuilder(animation: Listenable.Merge(DartList<Listenable>.Of(new Listenable[] { Model.Revision, Model.Selected, Model.BarDimmed })), builder: (BuildContext context3, Widget _1) =>
        {
            var inv = Model.Inventory;
            long sel = D.L(Model.Selected.Value);
            bool dim = ((bool)(object)Model.BarDimmed.Value);
            var row = new Row(mainAxisSize: MainAxisSize.Min, children: D.Build(new DartList<Widget>(), l2_ =>
            {
                for (long i = 0; i < Inventory.HotbarSize; i++)
                {
                    l2_.Add(new Padding(padding: new EdgeInsets(default(EdgeInsets.CtorAll), 3L * k), child: new Column(mainAxisSize: MainAxisSize.Min, children: DartList<Widget>.Of(new Widget[]
                    {
                        new InventoryUiSlot(stack: inv.Slots[i], size: 52L * k, selected: i == sel, dim: dim),
                        new Text($"{i + 1}", style: Notebook.Text(13L * k, bold: true, color: UiColors.OnWorld).CopyWith(shadows: UiShadows.Text)),
                    }))));
                }
            }));
            return new Column(mainAxisSize: MainAxisSize.Min, children: DartList<Widget>.Of(new Widget[]
            {
                new IgnorePointer(child: new ValueListenableBuilder<string>(valueListenable: Model.SlotHint, builder: (BuildContext context4, string hint, Widget _1) => new AnimatedSwitcher(duration: UiMotion.Change, child: (hint is null) ? new SizedBox(height: 26L * k) : new SizedBox(key: new ValueKey<string>(hint), height: 26L * k, child: new Text(hint, style: Notebook.Text(14L * k, bold: true, color: UiColors.OnWorld).CopyWith(shadows: UiShadows.Text)))))),
                row,
            }));
        }))));
    }
}

/// <summary>Aviso del nodo apuntado junto a la mira (§5.1).</summary>
public partial class PromptView : StatelessWidget
{
    public readonly InventoryUiModel Model;

    public PromptView(InventoryUiModel model, Key key = null) : base(key: key)
    {
        this.Model = model;
    }

    public override Widget Build(BuildContext context)
    {
        // Entra y sale con fundido corto (`docs/specs/ui.md` §5).
        return new RepaintBoundary(child: new ValueListenableBuilder<string>(valueListenable: Model.Prompt, builder: (BuildContext context2, string text, Widget _1) => new AnimatedSwitcher(duration: UiMotion.Quick, child: (text is null) ? (Widget)(new SizedBox(default(SizedBox.CtorShrink))) : (Widget)(new UiPrompt(text, key: new ValueKey<string>(text))))));
    }
}

/// <summary>
/// Por qué no se pudo («Mochila llena»): una línea sobre la barra, de a una (`ui.md` §12.7). Lo que entra a la mochila va en `LootFeedView`.
/// </summary>
public partial class ToastView : StatelessWidget
{
    public readonly InventoryUiModel Model;

    public ToastView(InventoryUiModel model, Key key = null) : base(key: key)
    {
        this.Model = model;
    }

    public override Widget Build(BuildContext context)
    {
        double k = InventoryUiLib.UiScaleOf(context);
        return new RepaintBoundary(child: new ValueListenableBuilder<DartList<string>>(valueListenable: Model.Toasts, builder: (BuildContext context2, DartList<string> list, Widget _1) => new Column(mainAxisSize: MainAxisSize.Min, children: D.Build(new DartList<Widget>(), l3_ =>
        {
            foreach (var t in list)
            {
                l3_.Add(new Padding(padding: new EdgeInsets(default(EdgeInsets.CtorOnly), bottom: 4L * k), child: new PlainNotice(t)));
            }
        }))));
    }
}

/// <summary>Pide al panel que mueva el foco o actúe (control y teclado).</summary>
public sealed partial class PanelCommand : DartEnum
{
    public static readonly PanelCommand Up = new("up", 0);
    public static readonly PanelCommand Down = new("down", 1);
    public static readonly PanelCommand Left = new("left", 2);
    public static readonly PanelCommand Right = new("right", 3);
    public static readonly PanelCommand Confirm = new("confirm", 4);
    public static readonly PanelCommand Split = new("split", 5);
    public static readonly PanelCommand Quick = new("quick", 6);
    public static readonly PanelCommand Drop = new("drop", 7);
    public static readonly PanelCommand Sort = new("sort", 8);
    /// <summary>/ : al buscador (`inventario.md` §2).</summary>
    public static readonly PanelCommand Search = new("search", 9);

    public static readonly DartList<PanelCommand> Values = DartList<PanelCommand>.Unmodifiable(new PanelCommand[] { Up, Down, Left, Right, Confirm, Split, Quick, Drop, Sort, Search });

    private PanelCommand(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

public partial class InventoryPanel : StatefulWidget
{
    public readonly InventoryUiModel Model;
    /// <summary>Órdenes del control o del teclado (cruceta, A, X…).</summary>
    public readonly DartStream<PanelCommand> Commands;

    /// <summary>Lo puesto y tus criaturas, a la izquierda (`inventario.md` §2.3).</summary>
    public readonly WornHooks You;
    public readonly CreatureGearHooks Pals;

    public InventoryPanel(InventoryUiModel model, DartStream<PanelCommand> commands, WornHooks you, CreatureGearHooks pals, Key key = null) : base(key: key)
    {
        this.You = you;
        this.Pals = pals;
        this.Model = model;
        this.Commands = commands;
    }

    public override State<InventoryPanel> CreateState()
    {
        return new InventoryPanelState();
    }
}

public partial class InventoryPanelState : State<InventoryPanel>
{
    public const long _cols = 8;
    /// <summary>Ancho de la columna de crafteo (por [uiScale]).</summary>
    public const double CraftingWidth = 330.0;
    /// <summary>Casilla tomada con un clic (el próximo clic la suelta ahí).</summary>
    public long? _held;
    /// <summary>Foco del control: casilla (0..39) o receta (1000 + índice).</summary>
    public long _focus = 0;
    public long? _hover;
    public RecipeGroup _tab;
    /// <summary>Casillas de receta por fila.</summary>
    public const long CraftCols = 6;
    /// <summary>Se está moviendo el foco con teclas: su ventanita queda puesta.</summary>
    public bool _keys;
    /// <summary>
    /// El orden del crafteo: primero lo que se puede hacer ya. Se calcula al
    /// abrir, cambiar de pestaña o buscar, no al fabricar: nada salta bajo el
    /// mouse (`inventario.md` §2.1).
    /// </summary>
    public DartList<Recipe> _order;
    public DartTimer _repeat;
    public DartStreamSubscription _sub;
    /// <summary>Filtro, buscador y orden de la mochila (`inventario.md` §2–§3).</summary>
    public readonly StorageFilter _filter = new StorageFilter();
    /// <summary>
    /// El buscador de recetas (`inventario.md` §2.1): busca en todas las
    /// pestañas.
    /// </summary>
    public readonly TextEditingController _recipeQuery = new TextEditingController();

    public override void InitState()
    {
        base.InitState();
        _sub = ((InventoryPanel)(object)Widget).Commands.Listen(_command);
        _filter.AddListener(_onFilter);
        _recipeQuery.AddListener(_onFilter);
        RecipePhoto.Typed.AddListener(_photoTyped);
    }

    /// <summary>`--foto-recetas`: escribe en el buscador como si fuera el jugador.</summary>
    public void _photoTyped()
    {
        var t = ((string)(object)RecipePhoto.Typed.Value);
        if (t is not null)
        {
            _recipeQuery.Text = t;
        }
    }

    /// <summary>Al escribir o elegir categoría la grilla se rearma (§1).</summary>
    public void _onFilter()
    {
        if (Mounted)
        {
            SetState(() =>
            {
            });
        }
    }

    public override void Dispose()
    {
        if (_repeat is { } t4_) t4_.Cancel();
        if (_sub is { } t5_) t5_.Cancel();
        _filter.Dispose();
        RecipePhoto.Typed.RemoveListener(_photoTyped);
        _recipeQuery.Dispose();
        base.Dispose();
    }

    public InventoryUiModel M
    {
        get => ((InventoryPanel)(object)Widget).Model;
    }

    public DartList<Recipe> _recipes
    {
        get
        {
            var known = M.KnownRecipes;
            if (_order is not null && _order.Length > 0 && _orderOf == (known.Length, _tab, _recipeQuery.Text))
            {
                return _order;
            }
            _orderOf = (known.Length, _tab, _recipeQuery.Text);
            // Con algo escrito se busca en todas las pestañas (`inventario.md` §2.1).
            var list = DartString.IsNotEmpty(DartString.Trim(_recipeQuery.Text)) ? RecipeSearch.Filter(known, _recipeQuery.Text)
                : (_tab is null) ? known : known.Where((Recipe r) => r.Group == _tab).ToList();
            _order = new DartList<Recipe>();
            _order.AddAll(System.Linq.Enumerable.OrderBy(list, _can, System.Collections.Generic.Comparer<bool>.Create((x, y) => y.CompareTo(x))));
            return _order;
        }
    }

    (long, RecipeGroup, string) _orderOf;

    public bool _can(Recipe r)
    {
        return Crafting.InTab(r) && Crafting.CanCraft(r, M.Inventory, nearCampfire: M.NearCampfire(), nearWorkbench: M.NearWorkbench());
    }

    public void _clickSlot(long i)
    {
        bool shift = HardwareKeyboard.Instance.IsShiftPressed;
        var panel = (InventoryPanel)(object)Widget;
        if (HardwareKeyboard.Instance.IsControlPressed && WornColumn.Swap(panel.You, panel.Pals, M.Inventory, i))
        {
            _held = null;
        }
        else if (shift)
        {
            M.QuickMoveSlot(i);
            _held = null;
        }
        else if (_held is null)
        {
            if (M.Inventory.Slots[i] is not null)
            {
                _held = i;
            }
            if (i < Inventory.HotbarSize)
            {
                M.Select(i);
            }
        }
        else
        {
            M.MoveSlot(_held.Value, i);
            _held = null;
        }
        SetState(() => { _focus = i; });
    }

    public void _command(PanelCommand c)
    {
        if (Creatures)
        {
            return;
        }
        if (!Mounted)
        {
            return;
        }
        bool inRecipes = _focus >= 1000;
        var recipes = _recipes;
        // Las flechas van por lo que se ve: con filtro, la mochila muestra
        // solo lo que coincide, junto (`inventario.md` §1).
        const long bar = 8;
        var order = _filter.Order(M.Inventory, from: bar);
        long count = bar + order.Length;
        long pos = (_focus < bar) ? _focus : bar + D.Clamp(order.IndexOf(_focus), 0L, D.Shl(1L, 30));
        long at(long p)
        {
            return (p < bar) ? p : order[D.Clamp((p - bar), 0L, order.Length - 1)];
        }
        SetState(() =>
        {
            switch (c)
            {
                case var c6_ when c6_ == PanelCommand.Up:
                    if (inRecipes)
                    {
                        _focus = (_focus - 1000 >= CraftCols) ? _focus - CraftCols : _focus;
                    }
                    else if (pos >= _cols)
                    {
                        _focus = at(pos - _cols);
                    }
                    break;
                case var c7_ when c7_ == PanelCommand.Down:
                    if (inRecipes)
                    {
                        _focus = 1000 + (D.Clamp((_focus - 1000 + CraftCols), 0L, recipes.Length - 1));
                    }
                    else if (pos + _cols < count)
                    {
                        _focus = at(pos + _cols);
                    }
                    break;
                case var c8_ when c8_ == PanelCommand.Left:
                    if (inRecipes)
                    {
                        _focus = (D.Mod(_focus - 1000, CraftCols) > 0) ? _focus - 1 : _cols - 1;
                    }
                    else if ((D.Mod(pos, _cols)) > 0)
                    {
                        _focus = at(pos - 1);
                    }
                    break;
                case var c9_ when c9_ == PanelCommand.Right:
                    if (inRecipes)
                    {
                        _focus = 1000 + D.Clamp(_focus - 1000 + 1, 0L, recipes.Length - 1);
                    }
                    else if ((!inRecipes) && ((D.Mod(pos, _cols)) == (_cols - 1)) && recipes.IsNotEmpty)
                    {
                        _focus = 1000L;
                    }
                    else if ((!inRecipes) && pos + 1 < count)
                    {
                        _focus = at(pos + 1);
                    }
                    break;
                case var c10_ when c10_ == PanelCommand.Confirm:
                    if (inRecipes)
                    {
                        if (recipes.IsNotEmpty)
                        {
                            var r = recipes[D.Clamp((_focus - 1000), 0L, recipes.Length - 1)];
                            M.Craft(r);
                        }
                    }
                    else
                    {
                        _clickSlot(_focus);
                    }
                    break;
                case var c11_ when c11_ == PanelCommand.Split:
                    if (!inRecipes)
                    {
                        M.SplitSlot(_hover ?? _focus);
                    }
                    break;
                case var c12_ when c12_ == PanelCommand.Quick:
                    if (!inRecipes)
                    {
                        M.QuickMoveSlot(_hover ?? _focus);
                    }
                    break;
                case var c13_ when c13_ == PanelCommand.Drop:
                    if (!inRecipes)
                    {
                        M.DropSlot(_hover ?? _focus);
                    }
                    break;
                case var c14_ when c14_ == PanelCommand.Sort:
                    M.SortBag(_filter.Sort);
                    break;
                case var c15_ when c15_ == PanelCommand.Search:
                    _filter.SearchFocus.RequestFocus();
                    break;
                default: throw new DartStateError("switch");
            }
            _keys = true;
        });
    }

    public void _startRepeat(Recipe r)
    {
        M.Craft(r);
        if (_repeat is { } t16_) t16_.Cancel();
        _repeat = DartTimer.Periodic(new DartDuration(milliseconds: 250L), (DartTimer _1) =>
        {
            if ((!Crafting.InTab(r)) || (!Crafting.CanCraft(r, M.Inventory, nearCampfire: M.NearCampfire(), nearWorkbench: M.NearWorkbench())))
            {
                if (_repeat is { } t17_) t17_.Cancel();
                return;
            }
            M.Craft(r);
        });
    }

    public override global::Worldloom.Interfaz.Widget Build(BuildContext context)
    {
        double k = InventoryUiLib.UiScaleOf(context);
        return new RepaintBoundary(child: new ValueListenableBuilder<long>(valueListenable: M.Revision, builder: (BuildContext context2, long _1, global::Worldloom.Interfaz.Widget _2) => new ColoredBox(color: UiColors.Scrim, child: new Center(child: new UiEnter(child: new Container(padding: new EdgeInsets(default(EdgeInsets.CtorAll), UiSpace.Xl * k), decoration: new BoxDecoration(color: UiColors.PaperSolid, borderRadius: new BorderRadius(default(BorderRadius.CtorCircular), UiRadius.Lg * k), border: Border.All(color: UiColors.InkSoft, width: 1.6 * k), boxShadow: UiShadows.Card(k)), child: _pages(k)))))));
    }

    /// <summary>El apartado «Criaturas» en vez de la mochila (`inventario.md` §2.4). Se recuerda al cerrar.</summary>
    public static bool Creatures;

    /// <summary>Las dos pestañas, y la elegida debajo.</summary>
    global::Worldloom.Interfaz.Widget _pages(double k)
    {
        global::Worldloom.Interfaz.Widget tab(string label, bool on) => new Padding(padding: new EdgeInsets(default(EdgeInsets.CtorOnly), right: UiSpace.Sm * k), child: new UiChip(label: label, selected: Creatures == on, onTap: () => SetState(() => { Creatures = on; _held = null; })));
        var pals = ((InventoryPanel)(object)Widget).Pals;
        return new Column(crossAxisAlignment: CrossAxisAlignment.Start, mainAxisSize: MainAxisSize.Min, children: DartList<global::Worldloom.Interfaz.Widget>.Of(new global::Worldloom.Interfaz.Widget[]
        {
            new Row(mainAxisSize: MainAxisSize.Min, children: DartList<global::Worldloom.Interfaz.Widget>.Of(new[] { tab("Mochila", false), tab("Criaturas", true) })),
            new SizedBox(height: UiSpace.Md * k),
            Creatures ? new SizedBox(width: 1000.0 * k, height: 600.0 * k, child: new PalsPage(pals)) : _bagPage(k),
        }));
    }

    global::Worldloom.Interfaz.Widget _bagPage(double k)
    {
        return new Stack(children: DartList<global::Worldloom.Interfaz.Widget>.Of(new global::Worldloom.Interfaz.Widget[]
        {
            new Row(mainAxisSize: MainAxisSize.Min, crossAxisAlignment: CrossAxisAlignment.Start, children: DartList<global::Worldloom.Interfaz.Widget>.Of(new global::Worldloom.Interfaz.Widget[]
            {
                new WornColumn(((InventoryPanel)(object)Widget).You, ((InventoryPanel)(object)Widget).Pals, M.Inventory),
                new SizedBox(width: UiSpace.Xl * k),
                _grid(k),
                new SizedBox(width: UiSpace.Xl * k),
                new SizedBox(width: CraftingWidth * k),
            })),
            new Positioned(top: 0.0, bottom: 0.0, right: 0.0, width: CraftingWidth * k, child: _crafting(k)),
        }));
    }

    public global::Worldloom.Interfaz.Widget _grid(double k)
    {
        var inv = M.Inventory;
        double slot = 54L * k;
        global::Worldloom.Interfaz.Widget cell(long i)
        {
            var s = inv.Slots[i];
            var view = new InventoryUiSlot(stack: s, size: slot, selected: (i == _held) || (i < Inventory.HotbarSize && (i == D.L(M.Selected.Value)) && (_held is null)), focused: (i == _focus) || (i == _hover));
            return new MouseRegion(onEnter: (PointerEnterEvent _1) =>
            {
                _hover = i;
                _keys = false;
            }, onExit: (PointerExitEvent _1) =>
            {
                _hover = (_hover == i) ? (long?)(null) : (long?)(_hover);
            }, child: new DragTarget<object>(onWillAcceptWithDetails: d => d.Data is long or WornDrag, onAcceptWithDetails: (DragTargetDetails<object> d) =>
            {
                if (d.Data is WornDrag worn)
                {
                    worn.Off();
                }
                else
                {
                    M.MoveSlot(D.Int(d.Data), i);
                }
                SetState(() => { _held = null; });
            }, builder: (BuildContext context, DartList<object> cand, DartList<object> _1) => new Listener(onPointerDown: (PointerDownEvent e) =>
            {
                if (e.Buttons == EventsLib.KSecondaryMouseButton)
                {
                    M.SplitSlot(i);
                }
            }, child: new GestureDetector(onTap: () => { _clickSlot(i); }, child: (s is null) ? (global::Worldloom.Interfaz.Widget)(view) : (global::Worldloom.Interfaz.Widget)(new Draggable<long>(data: i, feedback: new MaterialSheet(color: Colors.Transparent, child: new ItemIcon(s.Id, size: slot * 0.8)), childWhenDragging: new InventoryUiSlot(stack: null, size: slot), onDragEnd: (DraggableDetails d) =>
            {
                // Soltado fuera de cualquier casilla: al suelo.
                if (!d.WasAccepted)
                {
                    M.DropSlot(i);
                }
            }, child: (_held is null) ? new UiTip(() => ItemCards.Item(inv, i, M.Worn, Equipment.IsGear(s.Id) || GearItems.ById(s.Id) is not null ? "Ctrl+clic: poner · Q: tirar" : "Clic der.: partir · Q: tirar", Context), view, pinned: _keys && i == _focus) : view))))));
        }
        long rows = D.DivInt(inv.Size, _cols);
        // Con filtro, lo que coincide se junta al principio de la mochila y lo
        // demás se esconde (`inventario.md` §1); la barra no se filtra.
        const long bar = 8;
        var order = _filter.Order(inv, from: bar);
        global::Worldloom.Interfaz.Widget at(long p)
        {
            if (p < bar)
            {
                return cell(p);
            }
            if (p - bar < order.Length)
            {
                return cell(order[p - bar]);
            }
            return new Opacity(opacity: 0.35, child: new InventoryUiSlot(stack: null, size: slot));
        }
        return new Column(crossAxisAlignment: CrossAxisAlignment.Start, mainAxisSize: MainAxisSize.Min, children: D.Build(new DartList<global::Worldloom.Interfaz.Widget>(), l18_ =>
        {
            l18_.Add(new SizedBox(width: (slot + 5L * k) * _cols, child: new Row(children: DartList<global::Worldloom.Interfaz.Widget>.Of(new global::Worldloom.Interfaz.Widget[]
            {
                new Expanded(child: new Text("Mochila", style: UiText.Title(k))),
            }))));
            l18_.Add(new SizedBox(height: UiSpace.Sm * k));
            l18_.Add(new ListenableBuilder(listenable: _filter, builder: (BuildContext context, global::Worldloom.Interfaz.Widget _1) => new StorageToolbar(inv: inv, filter: _filter, from: Inventory.HotbarSize, width: (slot + 5L * k) * _cols, onSort: M.SortBag)));
            l18_.Add(new SizedBox(height: UiSpace.Sm * k));
            for (long r = 0; r < rows; r++)
            {
                l18_.AddAll(D.Build(new DartList<global::Worldloom.Interfaz.Widget>(), l19_ =>
                {
                    l19_.Add(new Row(mainAxisSize: MainAxisSize.Min, children: D.Build(new DartList<global::Worldloom.Interfaz.Widget>(), l20_ =>
                    {
                        for (long c = 0; c < _cols; c++)
                        {
                            l20_.Add(new Padding(padding: new EdgeInsets(default(EdgeInsets.CtorAll), 2.5 * k), child: at(r * _cols + c)));
                        }
                    })));
                    if (r == 0)
                    {
                        l19_.Add(new Padding(padding: new EdgeInsets(default(EdgeInsets.CtorSymmetric), vertical: 4L * k), child: new Container(height: 1.4 * k, width: (slot + 5L * k) * _cols, color: UiColors.InkFaint)));
                    }
                }));
            }
        }));
    }

    public global::Worldloom.Interfaz.Widget _crafting(double k)
    {
        var recipes = _recipes;
        var known = M.KnownRecipes;
        var groups = D.Build(new DartSet<RecipeGroup>(), l21_ =>
        {
            foreach (var r in known)
            {
                l21_.Add(r.Group);
            }
        }).ToList();
        groups.Sort((RecipeGroup a, RecipeGroup b) => D.Compare(a.Index, b.Index));
        bool searching = DartString.IsNotEmpty(DartString.Trim(_recipeQuery.Text));
        string groupName(RecipeGroup g)
        {
            return ((string)(g switch
            {
                var c22_ when c22_ == RecipeGroup.Tools => "Herramientas",
                var c23_ when c23_ == RecipeGroup.Fire => "Luz y fuego",
                var c24_ when c24_ == RecipeGroup.Materials => "Materiales",
                var c25_ when c25_ == RecipeGroup.Rest => "Descanso",
                var c26_ when c26_ == RecipeGroup.Cooking => "Cocina",
                var c27_ when c27_ == RecipeGroup.Mounts => "Monturas",
                var c28_ when c28_ == RecipeGroup.Travel => "Viaje",
            }));
        }
        return new SizedBox(key: new ValueKey<string>("crafteo"), width: CraftingWidth * k, child: new Column(crossAxisAlignment: CrossAxisAlignment.Start, children: D.Build(new DartList<global::Worldloom.Interfaz.Widget>(), l29_ =>
        {
            l29_.Add(new Text("Crafteo", style: UiText.Title(k)));
            l29_.Add(new SizedBox(height: UiSpace.Sm * k));
            l29_.Add(new Wrap(spacing: UiSpace.Sm * k, runSpacing: UiSpace.Xs * k, children: D.Build(new DartList<global::Worldloom.Interfaz.Widget>(), l30_ =>
            {
                l30_.Add(_tabIcon("Todo", null, (_tab is null) && (!searching), () =>
                {
                    SetState(() =>
                    {
                        _tab = null;
                        _recipeQuery.Clear();
                    });
                }, k));
                foreach (var g in groups)
                {
                    l30_.Add(_tabIcon(groupName(g), known.FirstWhere((Recipe r) => r.Group == g).Result, (_tab == g) && (!searching), () =>
                    {
                        SetState(() =>
                        {
                            _tab = g;
                            _recipeQuery.Clear();
                        });
                    }, k));
                }
            })));
            l29_.Add(new SizedBox(height: UiSpace.Sm * k));
            if (known.IsEmpty)
            {
                l29_.Add(new Text(("Recoge cosas del mundo para aprender recetas: " + "ramas, guijarros y pasto alto."), style: UiText.Detail(k)));
            }
            if (known.IsNotEmpty)
            {
                l29_.AddAll(DartList<global::Worldloom.Interfaz.Widget>.Of(new global::Worldloom.Interfaz.Widget[]
                {
                    new RecipeSearchField(controller: _recipeQuery),
                    new SizedBox(height: UiSpace.Sm * k),
                }));
            }
            double cell = 48L * k;
            l29_.Add(new Expanded(child: new HintedScrollList(key: new ValueKey<string>("lista-recetas"), itemCount: D.DivInt(recipes.Length + CraftCols - 1, CraftCols), empty: known.IsEmpty ? (global::Worldloom.Interfaz.Widget)(new SizedBox(default(SizedBox.CtorShrink))) : (global::Worldloom.Interfaz.Widget)(new Text($"Ninguna receta coincide con «{DartString.Trim(_recipeQuery.Text)}».", style: UiText.Detail(k))), itemBuilder: (BuildContext context, long row) => new Row(children: D.Build(new DartList<global::Worldloom.Interfaz.Widget>(), l30_ =>
            {
                for (long i = row * CraftCols; i < System.Math.Min((row + 1) * CraftCols, recipes.Length); i++)
                {
                    l30_.Add(new Padding(padding: new EdgeInsets(default(EdgeInsets.CtorAll), 2L * k), child: _recipeCell(recipes[i], i, cell)));
                }
            })))));
        })));
    }

    /// <summary>
    /// Una receta: su ícono, apagado si falta algo. Clic la fabrica y mantener
    /// fabrica varias; lo que lleva va en su ventanita.
    /// </summary>
    public global::Worldloom.Interfaz.Widget _recipeCell(Recipe r, long i, double cell)
    {
        bool ok = _can(r);
        return new UiTip(() => ItemCards.Craft(r, M, Context), key: new ValueKey<string>($"receta-{r.Result}-{i}"), pinned: _keys && _focus == 1000 + i, child: new GestureDetector(onTapDown: (TapDownDetails _1) =>
        {
            SetState(() =>
            {
                _focus = 1000 + i;
                _keys = false;
            });
            if (_can(r))
            {
                _startRepeat(r);
            }
        }, onTapUp: (TapUpDetails _1) => { _repeat?.Cancel(); }, onTapCancel: () => { _repeat?.Cancel(); }, child: new InventoryUiSlot(stack: new ItemStack(r.Result, r.Count), size: cell, focused: _keys && _focus == 1000 + i, dim: !ok)));
    }

    /// <summary>Una pestaña del crafteo: un ícono, con su nombre en la ventanita.</summary>
    public global::Worldloom.Interfaz.Widget _tabIcon(string label, string icon, bool on, System.Action tap, double k)
    {
        if (icon is null)
        {
            return new UiChip(label: label, selected: on, onTap: tap);
        }
        return new UiTip(() => ItemCards.Name(label, Context), new GestureDetector(onTap: tap, child: new Container(width: 32L * k, height: 32L * k, decoration: new BoxDecoration(color: on ? UiColors.Gold.WithValues(alpha: 0.3) : Colors.Transparent, borderRadius: new BorderRadius(default(BorderRadius.CtorCircular), UiRadius.Md * k), border: Border.All(color: on ? UiColors.Gold : UiColors.InkFaint, width: (on ? 2.0 : 1.2) * k)), child: new Center(child: new ItemIcon(icon, size: 24L * k)))));
    }
}
public static partial class InventoryUiLib
{

    /// <summary>Escala de la UI con el alto de la ventana (1 a 1080 p).</summary>
    public static double UiScaleOf(BuildContext context)
    {
        return UiScale.Of(context);
    }
}
