// Traducido de features/storage/presentation/storage_grid.dart.
#nullable disable
namespace Worldloom.Features.Storage.Presentation;
using Inventory = global::Worldloom.Features.Inventory.Domain.Inventory;


/// <summary>
/// Filtro, búsqueda y orden de una grilla (`inventario.md` §2–§3). Vive
/// lo que dura el panel; la grilla solo dibuja.
/// </summary>
public partial class StorageFilter : ChangeNotifier
{
    public StorageCategory _category;
    public string _query = "";
    public StorageSort _sort = StorageSort.Type;
    public readonly TextEditingController Search = new TextEditingController();
    public readonly FocusNode SearchFocus = new FocusNode(debugLabel: "buscar");

    public StorageFilter()
    {
        Search.AddListener(() =>
        {
            if (Search.Text == _query)
            {
                return;
            }
            _query = Search.Text;
            NotifyListeners();
        });
    }

    public StorageCategory Category
    {
        get => _category;
        set
        {
            if (@value == _category)
            {
                return;
            }
            _category = @value;
            NotifyListeners();
        }
    }

    public string Query
    {
        get => _query;
    }

    public StorageSort Sort
    {
        get => _sort;
        set
        {
            if (@value == _sort)
            {
                return;
            }
            _sort = @value;
            NotifyListeners();
        }
    }

    /// <summary>Si [id] pasa el filtro.</summary>
    public bool Shows(string id)
    {
        return StorageQuery.Matches(id, filter: _category, query: _query);
    }

    public bool Active
    {
        get => (_category is not null) || DartString.IsNotEmpty(DartString.Trim(_query));
    }

    /// <summary>
    /// Las casillas de [inv] desde [from] en el orden en que se dibujan:
    /// sin filtro, todas; con filtro, solo las que coinciden, juntas y en su
    /// orden (lo demás se esconde: §1).
    /// </summary>
    public DartList<long> Order(Inventory inv, long from = 0)
    {
        return D.Build(new DartList<long>(), l1_ =>
        {
            for (long i = from; i < inv.Size; i++)
            {
                if ((!Active) || ((inv.Slots[i] is not null) && Shows(inv.Slots[i].Id)))
                {
                    l1_.Add(i);
                }
            }
        });
    }

    /// <summary>La categoría siguiente (Todo → Materiales → … → Todo).</summary>
    public void NextCategory(long delta)
    {
        var all = StorageCategory.Values;
        long i = (_category is null) ? -1L : all.IndexOf(_category);
        long n = D.Mod((i + 1 + delta), (all.Length + 1));
        Category = (n == 0) ? (StorageCategory)(null) : (StorageCategory)(all[n - 1]);
    }

    /// <summary>Esc: vacía la búsqueda; devuelve false si ya estaba vacía.</summary>
    public bool Clear()
    {
        if (DartString.IsEmpty(_query) && (_category is null))
        {
            return false;
        }
        Search.Clear();
        _query = "";
        _category = null;
        SearchFocus.Unfocus();
        NotifyListeners();
        return true;
    }

    public override void Dispose()
    {
        Search.Dispose();
        SearchFocus.Dispose();
        base.Dispose();
    }
}

/// <summary>
/// Una casilla bonita (como Ecos, en papel): el ícono grande, el número
/// abajo a la derecha, borde de oro con foco y atenuada si no pasa el
/// filtro.
/// </summary>
public partial class StorageCell : StatelessWidget
{
    public readonly ItemStack Stack;
    public readonly double Size;
    public readonly bool Focused;
    public readonly bool Held;
    public readonly bool Dimmed;

    public StorageCell(ItemStack stack, double size, Key key = null, bool focused = false, bool held = false, bool dimmed = false) : base(key: key)
    {
        this.Stack = stack;
        this.Size = size;
        this.Focused = focused;
        this.Held = held;
        this.Dimmed = dimmed;
    }

    public override Widget Build(BuildContext context)
    {
        double k = UiScale.Of(context);
        var s = Stack;
        return new AnimatedOpacity(duration: UiMotion.Quick, opacity: Dimmed ? 0.28 : 1.0, child: new AnimatedContainer(duration: UiMotion.Quick, width: Size, height: Size, decoration: new BoxDecoration(color: Held ? UiColors.Gold.WithValues(alpha: 0.25) : (s is null) ? UiColors.PaperDeep : UiColors.Paper, borderRadius: new BorderRadius(default(BorderRadius.CtorCircular), UiRadius.Sm * k), border: Border.All(color: (Focused || Held) ? UiColors.Gold : UiColors.InkFaint, width: ((Focused || Held) ? 2.4 : 1.2) * k)), child: (s is null) ? (global::Worldloom.Interfaz.Stack)(null) : (global::Worldloom.Interfaz.Stack)(new global::Worldloom.Interfaz.Stack(children: D.Build(new DartList<Widget>(), l2_ =>
        {
            l2_.Add(new Center(child: new ItemIcon(s.Id, size: Size * 0.72)));
            if (s.Count > 1)
            {
                l2_.Add(new Positioned(right: 3L * k, bottom: 1L * k, child: new Text($"{s.Count}", style: UiText.Detail(k, color: UiColors.Ink).CopyWith(fontWeight: FontWeight.W700))));
            }
        })))));
    }
}

/// <summary>
/// La grilla de [inv] desde la casilla [from], en [columns] columnas.
/// Clic, clic derecho y pasar el mouse se avisan con el índice real.
/// </summary>
public partial class StorageGrid : StatelessWidget
{
    public readonly Inventory Inv;
    public readonly StorageFilter Filter;
    public readonly long From;
    public readonly long Columns;
    /// <summary>Lado de la casilla a 1080p (px).</summary>
    public readonly double Cell;
    public readonly long? Focus;
    public readonly long? Held;
    public readonly System.Action<long> OnTap;
    public readonly System.Action<long> OnSecondary;
    public readonly System.Action<long?> OnHover;

    public StorageGrid(Inventory inv, StorageFilter filter, Key key = null, long from = 0, long columns = 8, double cell = 50.0, long? focus = default, long? held = default, System.Action<long> onTap = null, System.Action<long> onSecondary = null, System.Action<long?> onHover = null) : base(key: key)
    {
        this.Inv = inv;
        this.Filter = filter;
        this.From = from;
        this.Columns = columns;
        this.Cell = cell;
        this.Focus = focus;
        this.Held = held;
        this.OnTap = onTap;
        this.OnSecondary = onSecondary;
        this.OnHover = onHover;
    }

    public override Widget Build(BuildContext context)
    {
        double k = UiScale.Of(context);
        double size = Cell * k;
        double gap = UiSpace.Xs * k;
        // Con filtro, lo que coincide va junto al principio y lo demás se
        // esconde; los huecos que quedan mantienen el tamaño de la grilla.
        var order = Filter.Order(Inv, from: From);
        long blanks = Inv.Size - From - order.Length;
        return new SizedBox(width: Columns * size + (Columns - 1) * gap, child: new Wrap(spacing: gap, runSpacing: gap, children: D.Build(new DartList<Widget>(), l3_ =>
        {
            foreach (long i in order)
            {
                l3_.Add(new MouseRegion(onEnter: (PointerEnterEvent _1) => { if (OnHover is { } t4_) t4_(i); }, onExit: (PointerExitEvent _1) => { if (OnHover is { } t5_) t5_(null); }, child: new GestureDetector(onTap: (OnTap is null) ? (System.Action)(null) : (System.Action)(() => { OnTap(i); }), onSecondaryTap: (OnSecondary is null) ? (System.Action)(null) : (System.Action)(() => { OnSecondary(i); }), child: new StorageCell(key: new ValueKey<long>(i), stack: Inv.Slots[i], size: size, focused: i == Focus, held: i == Held))));
            }
            for (long b = 0; b < blanks; b++)
            {
                l3_.Add(new StorageCell(stack: null, size: size, dimmed: true));
            }
        })));
    }
}

/// <summary>Filtro (píldoras con cuántas hay), buscador y orden (§2–§3).</summary>
public partial class StorageToolbar : StatelessWidget
{
    public readonly Inventory Inv;
    public readonly StorageFilter Filter;
    public readonly long From;
    /// <summary>Elegir un orden (null: no se ordena aquí).</summary>
    public readonly System.Action<StorageSort> OnSort;
    /// <summary>Ancho de la grilla (px reales).</summary>
    public readonly double? Width;

    public StorageToolbar(Inventory inv, StorageFilter filter, Key key = null, long from = 0, System.Action<StorageSort> onSort = null, double? width = default) : base(key: key)
    {
        this.Inv = inv;
        this.Filter = filter;
        this.From = from;
        this.OnSort = onSort;
        this.Width = width;
    }

    public override Widget Build(BuildContext context)
    {
        double k = UiScale.Of(context);
        var counts = StorageQuery.Counts(Inv, from: From);
        return new SizedBox(width: Width, child: new Column(crossAxisAlignment: CrossAxisAlignment.Start, mainAxisSize: MainAxisSize.Min, children: D.Build(new DartList<Widget>(), l6_ =>
        {
            l6_.Add(new Wrap(spacing: UiSpace.Xs * k, runSpacing: UiSpace.Xs * k, children: D.Build(new DartList<Widget>(), l7_ =>
            {
                l7_.Add(new UiChip(label: "Todo", selected: Filter.Category is null, onTap: () => { Filter.Category = null; }));
                foreach (var c in StorageCategory.Values)
                {
                    if ((counts.Get(c) ?? 0) > 0 || (Filter.Category == c))
                    {
                        l7_.Add(new UiChip(label: $"{c.Label} {(counts.Get(c) ?? 0)}", selected: Filter.Category == c, onTap: () => { Filter.Category = c; }));
                    }
                }
            })));
            l6_.Add(new SizedBox(height: UiSpace.Sm * k));
            l6_.Add(new SizedBox(width: DartDouble.Infinity, height: 38L * k, child: new UiPaperTheme(child: new TextField(controller: Filter.Search, focusNode: Filter.SearchFocus, style: UiText.Body(k), decoration: new InputDecoration(isDense: true, hintText: "Buscar…  ( / )", hintStyle: UiText.Detail(k), prefixIcon: new Icon(Icons.Search, size: 18L * k, color: UiColors.InkMuted), contentPadding: new EdgeInsets(default(EdgeInsets.CtorSymmetric), horizontal: UiSpace.Sm * k, vertical: UiSpace.Xs * k))))));
            if (OnSort is not null)
            {
                l6_.AddAll(DartList<Widget>.Of(new Widget[]
                {
                    new SizedBox(height: UiSpace.Sm * k),
                    new Wrap(spacing: UiSpace.Xs * k, runSpacing: UiSpace.Xs * k, crossAxisAlignment: WrapCrossAlignment.Center, children: D.Build(new DartList<Widget>(), l8_ =>
                    {
                        l8_.Add(new Text("Ordenar", style: UiText.Detail(k)));
                        foreach (var s in StorageSort.Values)
                        {
                            l8_.Add(new UiChip(label: s.Label, selected: Filter.Sort == s, onTap: () =>
                            {
                                Filter.Sort = s;
                                OnSort(s);
                            }));
                        }
                    })),
                }));
            }
        })));
    }
}

/// <summary>
/// La ficha de lo que está bajo el mouse o el foco (§1): nombre,
/// categoría y cuántas hay en total; debajo, para qué sirve si es arma,
/// equipo o herramienta. Alto fijo y sin fundido cruzado:
/// al pasar rápido de una casilla a otra dos fichas no se enciman.
/// </summary>
public partial class StorageTip : StatelessWidget
{
    public readonly Inventory Inv;
    /// <summary>Lo que llevas puesto, para comparar.</summary>
    public readonly (string Armor, string Trinket) Worn;
    public readonly long? Index;

    public StorageTip(Inventory inv, long? index, Key key = null, (string Armor, string Trinket)? wornOrDefault = null) : base(key: key)
    {
        (string Armor, string Trinket) worn = wornOrDefault ?? (Armor: (string)(null), Trinket: (string)(null));
        this.Inv = inv;
        this.Index = index;
        this.Worn = worn;
    }

    public override Widget Build(BuildContext context)
    {
        double k = UiScale.Of(context);
        long? i = Index;
        ItemStack s = ((i is null) || i.Value < 0 || i.Value >= Inv.Size) ? (ItemStack)(null) : (ItemStack)(Inv.Slots[i.Value]);
        return new SizedBox(height: 68L * k, child: (s is null) ? (RenderObjectWidget)(new SizedBox(default(SizedBox.CtorShrink))) : (RenderObjectWidget)(new Column(crossAxisAlignment: CrossAxisAlignment.Start, children: DartList<Widget>.Of(new Widget[]
        {
            new Text(default(Text.CtorRich), new TextSpan(children: DartList<InlineSpan>.Of(new InlineSpan[]
            {
                new TextSpan(text: Items.Of(s.Id).Name, style: UiText.Body(k).CopyWith(fontWeight: FontWeight.W700)),
                new TextSpan(text: ($"  ·  {StorageCategory.Of(s.Id).Label}" + $"  ·  {Inv.Count(s.Id)} en total"), style: UiText.Detail(k)),
            })), maxLines: 1L, overflow: TextOverflow.Ellipsis),
            new Text(CharacterSheet.ItemLines(s.Id, armor: Worn.Armor, trinket: Worn.Trinket).Join("  ·  "), maxLines: 2L, overflow: TextOverflow.Ellipsis, style: UiText.Detail(k)),
        }))));
    }
}
