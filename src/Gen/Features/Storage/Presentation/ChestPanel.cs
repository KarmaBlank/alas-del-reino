// Traducido de features/storage/presentation/chest_panel.dart.
#nullable disable
namespace Worldloom.Features.Storage.Presentation;
using Inventory = global::Worldloom.Features.Inventory.Domain.Inventory;


/// <summary>
/// El panel del cofre (`inventario.md` §4): el cofre a la izquierda y la
/// mochila a la derecha, con filtro, buscador y orden en cada lado; la
/// pila arriba; tipo y nivel del cofre; depositar y tomar. Teclado y
/// ratón.
/// </summary>
public partial class ChestPanelOfChestPanel : StatelessWidget
{
    public const double _cell = 50.0;
    public readonly ChestStorage Storage;
    /// <summary>
    /// Lo que cambia el contenido (revisión de la construcción y del
    /// inventario).
    /// </summary>
    public readonly Listenable Refresh;
    public readonly System.Action OnClose;

    public ChestPanelOfChestPanel(ChestStorage storage, Listenable refresh, Key key = null, System.Action onClose = null) : base(key: key)
    {
        this.Storage = storage;
        this.Refresh = refresh;
        this.OnClose = onClose;
    }

    public override Widget Build(BuildContext context)
    {
        return new ListenableBuilder(listenable: Listenable.Merge(DartList<Listenable>.Of(new Listenable[] { Refresh, Storage.Tick, Storage.ChestFilter, Storage.BagFilter })), builder: (BuildContext context2, Widget _1) =>
        {
            var chest = Storage.Chest;
            if (chest is null)
            {
                return new SizedBox(default(SizedBox.CtorShrink));
            }
            double k = UiScale.Of(context2);
            double gridW = 8L * _cell * k + 7L * UiSpace.Xs * k;
            return new UiPanel(open: true, title: ChestRules.Title(Storage.Meta), closeHint: "Esc cerrar", onClose: OnClose, maxWidth: 1100.0, maxHeight: 1000.0, child: new SingleChildScrollView(child: new Column(crossAxisAlignment: CrossAxisAlignment.Start, mainAxisSize: MainAxisSize.Min, children: DartList<Widget>.Of(new Widget[]
            {
                new Row(crossAxisAlignment: CrossAxisAlignment.Start, mainAxisSize: MainAxisSize.Min, children: DartList<Widget>.Of(new Widget[]
                {
                    _chestSide(context2, chest, gridW, k),
                    new SizedBox(width: UiSpace.Xl * k),
                    _bagSide(context2, gridW, k),
                })),
                new SizedBox(height: UiSpace.Sm * k),
                new StorageTip(inv: (Storage.Hover is not null) ? ((Storage.Hover.Value >= 1000) ? Storage.Host.Inventory : chest) : ((Storage.Side == 0) ? chest : Storage.Host.Inventory), index: (Storage.Hover is not null) ? D.Mod(Storage.Hover.Value, 1000) : Storage.Focus),
                new UiKeyLegend(DartList<(string, string)>.Unmodifiable(new (string, string)[]
                {
                    ("Clic", "pasar al otro lado"),
                    ("Tab", "cambiar de lado"),
                    ("K", "depositar"),
                    ("T", "tomar lo filtrado"),
                    ("R", "ordenar"),
                    ("U", "mejorar"),
                    ("/", "buscar"),
                })),
            }))));
        });
    }

    public Widget _chestSide(BuildContext context, Inventory chest, double gridW, double k)
    {
        var s = Storage;
        var stack = s.Stack;
        var meta = s.Meta;
        var missing = s.UpgradeMissing;
        return new SizedBox(width: gridW, child: new Column(crossAxisAlignment: CrossAxisAlignment.Start, mainAxisSize: MainAxisSize.Min, children: D.Build(new DartList<Widget>(), l1_ =>
        {
            if (stack.Length > 1)
            {
                l1_.AddAll(DartList<Widget>.Of(new Widget[]
                {
                    new Wrap(spacing: UiSpace.Xs * k, runSpacing: UiSpace.Xs * k, crossAxisAlignment: WrapCrossAlignment.Center, children: D.Build(new DartList<Widget>(), l2_ =>
                    {
                        for (long iLoop = 0; iLoop < stack.Length; iLoop++)
                        {
                            long i = iLoop;
                            l2_.AddAll(DartList<Widget>.Of(new Widget[]
                            {
                                new UiKey($"{i + 1}"),
                                new UiChip(label: ChestStorage.StackLabel(i, stack.Length), selected: stack[i] == s.ChestId, onTap: () => { s.OpenStack(i); }),
                            }));
                        }
                    })),
                    new SizedBox(height: UiSpace.Sm * k),
                }));
            }
            l1_.Add(new Row(children: DartList<Widget>.Of(new Widget[]
            {
                new Expanded(child: new Text($"Nivel {meta.Level} · {s.Usage}", style: UiText.Body(k))),
                new UiChip(label: $"Tipo: {((meta.Tag is { } t3_ ? t3_.Label : default(string)) ?? "Auto")}", selected: meta.Tag is not null, onTap: s.CycleTag),
            })));
            l1_.Add(new SizedBox(height: UiSpace.Xs * k));
            l1_.Add(_upgradeLine(missing, meta, k));
            l1_.Add(new SizedBox(height: UiSpace.Sm * k));
            l1_.Add(new StorageToolbar(inv: chest, filter: s.ChestFilter, onSort: (StorageSort key) =>
            {
                s.Side = 0L;
                s.Sort(key);
            }, width: gridW));
            l1_.Add(new SizedBox(height: UiSpace.Sm * k));
            l1_.Add(new StorageGrid(inv: chest, filter: s.ChestFilter, cell: _cell, focus: (s.Side == 0) ? (long?)(s.Focus) : (long?)(null), onTap: s.TapChest, onHover: (long? i) =>
            {
                s.Hover = i;
                s.Tick.Value++;
            }));
            l1_.Add(new SizedBox(height: UiSpace.Sm * k));
            l1_.Add(new Wrap(spacing: UiSpace.Sm * k, runSpacing: UiSpace.Xs * k, children: DartList<Widget>.Of(new Widget[]
            {
                new UiButton(label: "Depositar  [K]", primary: true, onTap: () => s.Deposit()),
                new UiButton(label: "Tomar  [T]", onTap: s.TakeFiltered),
            })));
        })));
    }

    public Widget _upgradeLine(DartMap<string, long> missing, ChestMeta meta, double k)
    {
        if (missing is null)
        {
            return new Text("Nivel máximo", style: UiText.Detail(k));
        }
        long next = meta.Level + 1;
        var cost = ChestRules.CostTo(next).Entries.Map((System.Func<DartMapEntry<string, long>, string>)((DartMapEntry<string, long> e) => $"{DartString.ToLowerCase(Items.Of(((string)(object)e.Key)).Name)} {D.L(e.Value)}")).Join(", ");
        bool can = missing.IsEmpty && (!Storage.NeedsWorkbench);
        return new Row(children: DartList<Widget>.Of(new Widget[]
        {
            new Expanded(child: new Text(Storage.NeedsWorkbench ? ($"Nivel {next} ({ChestRules.SlotsAt(next)} casillas): " + "pide una mesa de trabajo en la base") : $"Nivel {next} ({ChestRules.SlotsAt(next)} casillas): {cost}", style: UiText.Detail(k, color: can ? UiColors.InkMuted : UiColors.Ember))),
            new SizedBox(width: UiSpace.Sm * k),
            new UiButton(label: "Mejorar  [U]", enabled: can, onTap: Storage.Upgrade),
        }));
    }

    public Widget _bagSide(BuildContext context, double gridW, double k)
    {
        var s = Storage;
        var bag = s.Host.Inventory;
        return new SizedBox(width: gridW, child: new Column(crossAxisAlignment: CrossAxisAlignment.Start, mainAxisSize: MainAxisSize.Min, children: DartList<Widget>.Of(new Widget[]
        {
            new Text("Mochila", style: UiText.Subtitle(k)),
            new SizedBox(height: UiSpace.Xs * k),
            new Text("La barra (1–8) no se deposita", style: UiText.Detail(k)),
            new SizedBox(height: UiSpace.Sm * k),
            new StorageToolbar(inv: bag, filter: s.BagFilter, from: Inventory.HotbarSize, onSort: (StorageSort key) =>
            {
                s.Side = 1L;
                s.Sort(key);
            }, width: gridW),
            new SizedBox(height: UiSpace.Sm * k),
            new StorageGrid(inv: bag, filter: s.BagFilter, from: Inventory.HotbarSize, cell: _cell, focus: (s.Side == 1) ? (long?)(s.Focus) : (long?)(null), onTap: s.TapBag, onHover: (long? i) =>
            {
                s.Hover = (i is null) ? (long?)(null) : (long?)(1000 + i.Value);
                s.Tick.Value++;
            }),
        })));
    }
}
