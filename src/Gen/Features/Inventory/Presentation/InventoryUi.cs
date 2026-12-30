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
/// Avisos cortos arriba al centro («Receta nueva…», «Mochila llena»),
/// máx. 4 (§8.2). Lo que entra a la mochila va en `LootFeedView`.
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
                l3_.Add(new Padding(padding: new EdgeInsets(default(EdgeInsets.CtorOnly), bottom: 4L * k), child: new UiToast(t)));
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

    public InventoryPanel(InventoryUiModel model, DartStream<PanelCommand> commands, Key key = null) : base(key: key)
    {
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
    public Recipe _recipe;
    public DartTimer _repeat;
    public DartStreamSubscription _sub;
    /// <summary>Filtro, buscador y orden de la mochila (`inventario.md` §2–§3).</summary>
    public readonly StorageFilter _filter = new StorageFilter();
    /// <summary>Lo que está bajo el mouse, para la ficha.</summary>
    public readonly ValueNotifier<long?> _tip = new ValueNotifier<long?>(null);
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
        _tip.Dispose();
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
            // Con algo escrito se busca en todas las pestañas (`inventario.md` §2.1).
            if (DartString.IsNotEmpty(DartString.Trim(_recipeQuery.Text)))
            {
                return RecipeSearch.Filter(known, _recipeQuery.Text);
            }
            var tab = _tab;
            return (tab is null) ? known : known.Where((Recipe r) => r.Group == tab).ToList();
        }
    }

    public void _clickSlot(long i)
    {
        bool shift = HardwareKeyboard.Instance.IsShiftPressed;
        if (shift)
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
                        _focus = 1000 + (D.Clamp((_focus - 1000 - 1), 0L, recipes.Length - 1));
                    }
                    else if (pos >= _cols)
                    {
                        _focus = at(pos - _cols);
                    }
                    break;
                case var c7_ when c7_ == PanelCommand.Down:
                    if (inRecipes)
                    {
                        _focus = 1000 + (D.Clamp((_focus - 1000 + 1), 0L, recipes.Length - 1));
                    }
                    else if (pos + _cols < count)
                    {
                        _focus = at(pos + _cols);
                    }
                    break;
                case var c8_ when c8_ == PanelCommand.Left:
                    if (inRecipes)
                    {
                        _focus = _cols - 1;
                    }
                    else if ((D.Mod(pos, _cols)) > 0)
                    {
                        _focus = at(pos - 1);
                    }
                    break;
                case var c9_ when c9_ == PanelCommand.Right:
                    if ((!inRecipes) && ((D.Mod(pos, _cols)) == (_cols - 1)) && recipes.IsNotEmpty)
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
                            _recipe = r;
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
            if (_focus >= 1000 && recipes.IsNotEmpty)
            {
                _recipe = recipes[D.Clamp((_focus - 1000), 0L, recipes.Length - 1)];
            }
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
        return new RepaintBoundary(child: new ValueListenableBuilder<long>(valueListenable: M.Revision, builder: (BuildContext context2, long _1, global::Worldloom.Interfaz.Widget _2) => new ColoredBox(color: UiColors.Scrim, child: new Center(child: new UiEnter(child: new Container(padding: new EdgeInsets(default(EdgeInsets.CtorAll), UiSpace.Xl * k), decoration: new BoxDecoration(color: UiColors.PaperSolid, borderRadius: new BorderRadius(default(BorderRadius.CtorCircular), UiRadius.Lg * k), border: Border.All(color: UiColors.InkSoft, width: 1.6 * k), boxShadow: UiShadows.Card(k)), child: new Stack(children: DartList<global::Worldloom.Interfaz.Widget>.Of(new global::Worldloom.Interfaz.Widget[]
        {
            new Row(mainAxisSize: MainAxisSize.Min, crossAxisAlignment: CrossAxisAlignment.Start, children: DartList<global::Worldloom.Interfaz.Widget>.Of(new global::Worldloom.Interfaz.Widget[]
            {
                _grid(k),
                new SizedBox(width: UiSpace.Xl * k),
                new SizedBox(width: CraftingWidth * k),
            })),
            new Positioned(top: 0.0, bottom: 0.0, right: 0.0, width: CraftingWidth * k, child: _crafting(k)),
        }))))))));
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
                _tip.Value = i;
            }, onExit: (PointerExitEvent _1) =>
            {
                _hover = (_hover == i) ? (long?)(null) : (long?)(_hover);
                if (((long?)(object)_tip.Value) == i)
                {
                    _tip.Value = null;
                }
            }, child: new DragTarget<object>(onAcceptWithDetails: (DragTargetDetails<object> d) =>
            {
                M.MoveSlot(D.Int(d.Data), i);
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
            }, child: view))))));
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
            l18_.Add(new Text("Mochila", style: UiText.Title(k)));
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
            l18_.Add(new SizedBox(height: UiSpace.Md * k));
            l18_.Add(new SizedBox(width: (slot + 5L * k) * _cols, child: new UiKeyLegend(DartList<(string, string)>.Unmodifiable(new (string, string)[]
            {
                ("Clic", "tomar / soltar"),
                ("Clic der.", "partir"),
                ("Shift + clic", "barra ↔ mochila"),
                ("Q", "tirar"),
                ("R", "ordenar"),
                ("/", "buscar"),
                ("Tab", "cerrar"),
            }))));
            l18_.Add(new ValueListenableBuilder<long?>(valueListenable: _tip, builder: (BuildContext context, long? i, global::Worldloom.Interfaz.Widget _1) => new SizedBox(width: (slot + 5L * k) * _cols, child: new StorageTip(inv: inv, index: i ?? _focus, wornOrDefault: M.Worn))));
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
        Recipe chosen = ((_recipe is not null) && recipes.Contains(_recipe)) ? (Recipe)(_recipe) : (Recipe)(null);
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
                l30_.Add(_tabChip("Todo", (_tab is null) && (!searching), () =>
                {
                    SetState(() =>
                    {
                        _tab = null;
                        _recipeQuery.Clear();
                    });
                }, k));
                foreach (var g in groups)
                {
                    l30_.Add(_tabChip(groupName(g), (_tab == g) && (!searching), () =>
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
            l29_.Add(new Expanded(child: new HintedScrollList(key: new ValueKey<string>("lista-recetas"), itemCount: recipes.Length, empty: known.IsEmpty ? (global::Worldloom.Interfaz.Widget)(new SizedBox(default(SizedBox.CtorShrink))) : (global::Worldloom.Interfaz.Widget)(new Text($"Ninguna receta coincide con «{DartString.Trim(_recipeQuery.Text)}».", style: UiText.Detail(k))), itemBuilder: (BuildContext context, long i) =>
            {
                var r = recipes[i];
                bool ok = Crafting.InTab(r) && Crafting.CanCraft(r, M.Inventory, nearCampfire: M.NearCampfire(), nearWorkbench: M.NearWorkbench());
                bool focused = _focus == (1000 + i);
                // Filas compactas: 10–12 a la vista a 1080p (§2.1).
                return new GestureDetector(key: new ValueKey<string>($"receta-{i}"), onTap: () =>
                {
                    SetState(() =>
                    {
                        _recipe = r;
                        _focus = 1000 + i;
                    });
                }, child: new Container(margin: new EdgeInsets(default(EdgeInsets.CtorOnly), bottom: 2L * k), padding: new EdgeInsets(default(EdgeInsets.CtorSymmetric), horizontal: 5L * k, vertical: 3L * k), decoration: new BoxDecoration(borderRadius: new BorderRadius(default(BorderRadius.CtorCircular), UiRadius.Md * k), color: (r == chosen) ? UiColors.PaperDeep : Colors.Transparent, border: Border.All(color: (r == chosen) ? UiColors.Gold : focused ? UiColors.Ink : Colors.Transparent, width: 2L * k)), child: new Row(children: DartList<global::Worldloom.Interfaz.Widget>.Of(new global::Worldloom.Interfaz.Widget[]
                {
                    new ItemIcon(r.Result, size: 28L * k),
                    new SizedBox(width: 8L * k),
                    new Expanded(child: new Text(Items.Of(r.Result).Name, maxLines: 1L, overflow: TextOverflow.Ellipsis, style: UiText.Body(k, color: ok ? UiColors.Ink : UiColors.Missing))),
                }))));
            })));
            if (chosen is not null)
            {
                l29_.AddAll(DartList<global::Worldloom.Interfaz.Widget>.Of(new global::Worldloom.Interfaz.Widget[]
                {
                    new SizedBox(height: UiSpace.Sm * k),
                    _detail(chosen, k),
                }));
            }
        })));
    }

    public global::Worldloom.Interfaz.Widget _tabChip(string label, bool on, System.Action tap, double k)
    {
        return new UiChip(label: label, selected: on, onTap: tap);
    }

    public global::Worldloom.Interfaz.Widget _detail(Recipe r, double k)
    {
        var inv = M.Inventory;
        bool near = M.NearCampfire();
        bool bench = M.NearWorkbench();
        // Lo de estación se encarga en ella (`estaciones.md` §2).
        bool tab = Crafting.InTab(r);
        bool atStation = tab && Crafting.AtStation(r, nearCampfire: near, nearWorkbench: bench);
        bool ok = tab && Crafting.CanCraft(r, inv, nearCampfire: near, nearWorkbench: bench);
        return new Container(padding: new EdgeInsets(default(EdgeInsets.CtorAll), UiSpace.Md * k), decoration: new BoxDecoration(color: UiColors.PaperDeep.WithValues(alpha: 0.5), borderRadius: new BorderRadius(default(BorderRadius.CtorCircular), UiRadius.Md * k), border: Border.All(color: UiColors.InkSoft, width: 1.2 * k)), child: new Column(crossAxisAlignment: CrossAxisAlignment.Start, children: D.Build(new DartList<global::Worldloom.Interfaz.Widget>(), l31_ =>
        {
            l31_.Add(new Text(Items.Of(r.Result).Name, style: UiText.Subtitle(k)));
            foreach (var line in CharacterSheet.ItemLines(r.Result, armor: M.Worn.Armor, trinket: M.Worn.Trinket))
            {
                l31_.Add(new Text(line, style: UiText.Detail(k)));
            }
            l31_.Add(new SizedBox(height: UiSpace.Xs * k));
            foreach (var e in r.Ingredients.Entries)
            {
                l31_.Add(new Padding(padding: new EdgeInsets(default(EdgeInsets.CtorSymmetric), vertical: 1.5 * k), child: new Row(children: DartList<global::Worldloom.Interfaz.Widget>.Of(new global::Worldloom.Interfaz.Widget[]
                {
                    new ItemIcon(((string)(object)e.Key), size: 24L * k),
                    new SizedBox(width: 6L * k),
                    new Text($"{Items.Of(((string)(object)e.Key)).Name}  {inv.Count(((string)(object)e.Key))} / {D.L(e.Value)}", style: UiText.Detail(k, color: (inv.Count(((string)(object)e.Key)) >= D.L(e.Value)) ? UiColors.Ink : UiColors.Ember)),
                }))));
            }
            l31_.Add(new SizedBox(height: 4L * k));
            l31_.Add(new Text(((string)((r.Station, atStation) switch
            {
                var c32_ when c32_.Item1 == StationOfRecipes.Hand => "Se hace a mano",
                var c33_ when c33_.Item1 == StationOfRecipes.Campfire && c33_.Item2 == true => "Junto a la fogata",
                var c34_ when c34_.Item1 == StationOfRecipes.Campfire && c34_.Item2 == false => "Necesitas estar junto a una fogata",
                var c35_ when c35_.Item1 == StationOfRecipes.Workbench => "Se encarga en la mesa de trabajo",
                var c36_ when c36_.Item1 == StationOfRecipes.Kiln => "Se encarga en el horno",
                var c37_ when c37_.Item1 == StationOfRecipes.Mason => "Se encarga en la mesa de cantero",
                var c38_ when c38_.Item1 == StationOfRecipes.Loom => "Se encarga en el telar",
                var c39_ when c39_.Item1 == StationOfRecipes.Anvil => "Se encarga en el yunque",
                var c40_ when c40_.Item1 == StationOfRecipes.Woodpile => "Sale de la leñera",
            })), style: UiText.Detail(k, color: atStation ? UiColors.InkMuted : UiColors.Ember)));
            l31_.Add(new SizedBox(height: UiSpace.Sm * k));
            l31_.Add(new UiButton(label: "Fabricar (mantén para varias)", primary: true, enabled: ok, onTapDown: (TapDownDetails _1) => { _startRepeat(r); }, onTapUp: (TapUpDetails _1) => { if (_repeat is { } t41_) t41_.Cancel(); }, onTapCancel: () => { if (_repeat is { } t42_) t42_.Cancel(); }));
        })));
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
