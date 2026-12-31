// Traducido de features/building/presentation/build_catalog.dart.
#nullable disable
namespace Worldloom.Features.Building.Presentation;
using Pieces = global::Worldloom.Features.Building.Domain.Pieces;


/// <summary>
/// El catálogo del martillo (`construccion.md` §2): pestañas por categoría
/// y las piezas de cada una con su costo, más la de **Planos** (§9). Clic
/// elige y cierra; Q o Esc cierran. [onClose] vuelve a capturar el mouse.
/// </summary>
public partial class BuildCatalog : StatefulWidget
{
    public readonly BuildingController Controller;
    public readonly System.Action OnClose;

    public BuildCatalog(BuildingController controller, Key key = null, System.Action onClose = null) : base(key: key)
    {
        this.Controller = controller;
        this.OnClose = onClose;
    }

    public override State<BuildCatalog> CreateState()
    {
        return new BuildCatalogState();
    }
}

public partial class BuildCatalogState : State<BuildCatalog>
{
    public const string _plansTab = "planos";
    /// <summary>La pestaña: una [PieceCategory] o [_plansTab].</summary>
    public object _tab;

    public BuildingController C
    {
        get => ((BuildCatalog)(object)Widget).Controller;
    }

    public void _close()
    {
        C.Catalog.Value = false;
        if (((BuildCatalog)(object)Widget).OnClose is { } t1_) t1_();
    }

    public override global::Worldloom.Interfaz.Widget Build(BuildContext context)
    {
        return new ValueListenableBuilder<bool>(valueListenable: C.Catalog, builder: (BuildContext context2, bool open, global::Worldloom.Interfaz.Widget _1) => open ? (global::Worldloom.Interfaz.Widget)(_sheet(context2)) : (global::Worldloom.Interfaz.Widget)(new SizedBox()));
    }

    public global::Worldloom.Interfaz.Widget _sheet(BuildContext context)
    {
        double k = UiScale.Of(context);
        var sel = C.SelectedPiece;
        var tab = _tab ?? ((C.Plan is not null) ? (object)(_plansTab) : C.HasWorkbench ? (object)(sel.Category) : (object)(PieceCategory.Stations));
        DartList<PieceDef> pieces = (tab is PieceCategory) ? D.Build(new DartList<PieceDef>(), l2_ =>
        {
            foreach (var p in Pieces.InCategory(((PieceCategory)tab)))
            {
                // El altar de carreras solo queda para obras viejas que lo tengan.
                if (p.Id != Pieces.Altar)
                {
                    l2_.Add(p);
                }
            }
        }) : new DartList<PieceDef>();
        return new Stack(children: DartList<global::Worldloom.Interfaz.Widget>.Of(new global::Worldloom.Interfaz.Widget[]
        {
            new Positioned(default(Positioned.CtorFill), child: new GestureDetector(onTap: _close, child: new ColoredBox(color: UiColors.Scrim))),
            new Center(child: new UiEnter(child: new Container(width: 760L * k, padding: new EdgeInsets(default(EdgeInsets.CtorAll), UiSpace.Xl * k), decoration: new BoxDecoration(color: UiColors.PaperSolid, borderRadius: new BorderRadius(default(BorderRadius.CtorCircular), UiRadius.Lg * k), border: Border.All(color: UiColors.InkSoft, width: 1.6 * k), boxShadow: UiShadows.Card(k)), child: new Column(mainAxisSize: MainAxisSize.Min, children: D.Build(new DartList<global::Worldloom.Interfaz.Widget>(), l3_ =>
            {
                l3_.Add(new Row(children: DartList<global::Worldloom.Interfaz.Widget>.Of(new global::Worldloom.Interfaz.Widget[]
                {
                    new Text("Qué construir", style: UiText.Title(k)),
                    new Spacer(),
                    new GestureDetector(onTap: _close, child: new UiKeyHint(keyLabel: "Q", action: "cerrar")),
                })));
                l3_.Add(new SizedBox(height: UiSpace.Md * k));
                l3_.Add(new Wrap(spacing: UiSpace.Xs * k, runSpacing: UiSpace.Xs * k, children: D.Build(new DartList<global::Worldloom.Interfaz.Widget>(), l4_ =>
                {
                    foreach (var it5_ in D.Build(new DartList<(object, string)>(), l6_ =>
                    {
                        foreach (var cc in PieceCategory.Values)
                        {
                            if (cc.InCatalog)
                            {
                                l6_.Add((cc, cc.Label));
                            }
                        }
                        l6_.Add((_plansTab, "Planos"));
                    }))
                    {
                        var cat = it5_.Item1;
                        var label = it5_.Item2;
                        l4_.Add(new GestureDetector(onTap: () => { SetState(() => { _tab = cat; }); }, child: new Container(padding: new EdgeInsets(default(EdgeInsets.CtorSymmetric), horizontal: UiSpace.Md * k, vertical: UiSpace.Xs * k), decoration: new BoxDecoration(color: (D.Eq(cat, tab)) ? UiColors.PaperDeep : UiColors.Paper, borderRadius: new BorderRadius(default(BorderRadius.CtorCircular), UiRadius.Sm * k), border: Border.All(color: (D.Eq(cat, tab)) ? UiColors.Gold : UiColors.InkFaint, width: ((D.Eq(cat, tab)) ? 2.4 : 1.2) * k)), child: new Text(label, style: UiText.Body(k)))));
                    }
                })));
                l3_.Add(new SizedBox(height: UiSpace.Lg * k));
                l3_.Add(new Wrap(spacing: UiSpace.Sm * k, runSpacing: UiSpace.Sm * k, children: D.Build(new DartList<global::Worldloom.Interfaz.Widget>(), l7_ =>
                {
                    if (D.Eq(tab, _plansTab))
                    {
                        foreach (var b in D.Build(new DartList<Blueprint>(), l8_ =>
                        {
                            l8_.AddAll(Blueprints.All);
                            l8_.AddAll(C.MyPlans);
                        }))
                        {
                            l7_.Add(new GestureDetector(onTap: () =>
                            {
                                C.SelectPlan(b);
                                _close();
                            }, onSecondaryTap: C.MyPlans.Contains(b) ? (System.Action)(() => { SetState(() => { C.RemovePlan(b); }); }) : (System.Action)(null), child: new PlanCell(b, selected: D.Identical(C.Plan, b), mine: C.MyPlans.Contains(b), missing: C.MissingFor(b.Cost), k: k)));
                        }
                    }
                    foreach (var p in pieces)
                    {
                        l7_.Add(new GestureDetector(onTap: () =>
                        {
                            C.Select(Pieces.IndexOf(p.Id));
                            _close();
                        }, child: PieceGuide.Says(p.Id) is null ? new CatalogCell(p, selected: p.Id == sel.Id, k: k) : new StationCell(p, p.Id == sel.Id, C.MissingFor(p.Cost), k)));
                    }
                })));
                l3_.Add(new SizedBox(height: UiSpace.Lg * k));
                if (D.Eq(tab, _plansTab))
                {
                    l3_.Add(new Padding(padding: new EdgeInsets(default(EdgeInsets.CtorOnly), bottom: UiSpace.Sm * k), child: new Text(("Clic proyecta un andamio azul (se asienta solo, con " + "cimiento si hace falta); clic en cada pieza o Enter para " + "todas; Supr quita el andamio. Ctrl+C en dos esquinas " + "guarda un plano tuyo (clic derecho aquí lo borra)."), style: UiText.Detail(k))));
                }
                l3_.Add(new UiKeyLegend(DartList<(string, string)>.Unmodifiable(new (string, string)[]
                {
                    ("G", "grilla sí / no"),
                    ("R · Rueda", "girar"),
                    ("F", "copiar la apuntada"),
                    ("Ctrl+C", "plano propio"),
                    ("Ctrl+Z", "deshacer"),
                })));
            }))))),
        }));
    }
}

/// <summary>Una estación o máquina: además del costo, para qué sirve (`construccion.md` §5.2.1).</summary>
public class StationCell(PieceDef def, bool selected, DartMap<string, long> missing, double k) : StatelessWidget
{
    public override Widget Build(BuildContext context)
    {
        double size = 58L * k;
        return new Container(width: 350L * k, padding: new EdgeInsets(default(EdgeInsets.CtorAll), UiSpace.Sm * k), decoration: new BoxDecoration(color: UiColors.Paper, borderRadius: new BorderRadius(default(BorderRadius.CtorCircular), UiRadius.Md * k), border: Border.All(color: selected ? UiColors.Gold : UiColors.InkSoft, width: selected ? 3.0 : 1.4)), child: new Row(crossAxisAlignment: CrossAxisAlignment.Start, children: DartList<Widget>.Of(new Widget[]
        {
            new SizedBox(width: size, height: size, child: new CustomPaint(painter: new PieceIconPainter(def.Id))),
            new SizedBox(width: UiSpace.Sm * k),
            new Expanded(child: new Column(crossAxisAlignment: CrossAxisAlignment.Start, mainAxisSize: MainAxisSize.Min, children: D.Build(new DartList<Widget>(), l =>
            {
                l.Add(new Text(def.Name, style: UiText.Body(k)));
                l.Add(new Text(PieceGuide.Says(def.Id), style: UiText.Detail(k)));
                l.Add(new SizedBox(height: UiSpace.Xs * k));
                l.Add(new Wrap(spacing: UiSpace.Sm * k, children: D.Build(new DartList<Widget>(), w =>
                {
                    foreach (var e in def.Cost.Entries)
                    {
                        w.Add(new Row(mainAxisSize: MainAxisSize.Min, children: DartList<Widget>.Of(new Widget[]
                        {
                            new ItemIcon(e.Key, size: 18L * k),
                            new Text($" {e.Value} {DartString.ToLowerCase(Items.Of(e.Key).Name)}", style: UiText.Detail(k, color: missing.ContainsKey(e.Key) ? UiColors.Ember : UiColors.Ink)),
                        })));
                    }
                })));
            }))),
        })));
    }
}

public partial class CatalogCell : StatelessWidget
{
    public readonly PieceDef Def;
    public readonly bool Selected;
    public readonly double K;

    public CatalogCell(PieceDef def, bool selected, double k)
    {
        this.Def = def;
        this.Selected = selected;
        this.K = k;
    }

    public override Widget Build(BuildContext context)
    {
        double size = 64L * K;
        return new SizedBox(width: 112L * K, child: new Column(mainAxisSize: MainAxisSize.Min, children: DartList<Widget>.Of(new Widget[]
        {
            new Container(width: size, height: size, decoration: new BoxDecoration(color: UiColors.Paper, borderRadius: new BorderRadius(default(BorderRadius.CtorCircular), size * 0.18), border: Border.All(color: Selected ? UiColors.Gold : UiColors.InkSoft, width: Selected ? 3.0 : 1.4)), padding: new EdgeInsets(default(EdgeInsets.CtorAll), size * 0.12), child: new CustomPaint(painter: new PieceIconPainter(Def.Id))),
            new SizedBox(height: UiSpace.Xs * K),
            new Text(Def.Name, textAlign: TextAlign.Center, maxLines: 2L, style: UiText.Detail(K, color: UiColors.Ink)),
            new Row(mainAxisSize: MainAxisSize.Min, children: D.Build(new DartList<Widget>(), l9_ =>
            {
                foreach (var e in Def.Cost.Entries)
                {
                    l9_.AddAll(DartList<Widget>.Of(new Widget[]
                    {
                        new ItemIcon(((string)(object)e.Key), size: 16L * K),
                        new Text($"{D.L(e.Value)} ", style: UiText.Detail(K)),
                    }));
                }
            })),
        })));
    }
}

public partial class PlanCell : StatelessWidget
{
    public readonly Blueprint Plan;
    public readonly bool Selected;
    public readonly bool Mine;
    /// <summary>Lo que falta para construirlo entero (§9.2).</summary>
    public readonly DartMap<string, long> Missing;
    public readonly double K;

    public PlanCell(Blueprint plan, bool selected, bool mine, DartMap<string, long> missing, double k)
    {
        this.Plan = plan;
        this.Selected = selected;
        this.Mine = mine;
        this.Missing = missing;
        this.K = k;
    }

    public override Widget Build(BuildContext context)
    {
        return new Container(width: 220L * K, padding: new EdgeInsets(default(EdgeInsets.CtorAll), UiSpace.Sm * K), decoration: new BoxDecoration(color: UiColors.Paper, borderRadius: new BorderRadius(default(BorderRadius.CtorCircular), UiRadius.Md * K), border: Border.All(color: Selected ? UiColors.Gold : UiColors.InkSoft, width: Selected ? 3.0 : 1.4)), child: new Column(crossAxisAlignment: CrossAxisAlignment.Start, mainAxisSize: MainAxisSize.Min, children: D.Build(new DartList<Widget>(), l10_ =>
        {
            l10_.Add(new Text(Plan.Name, style: UiText.Body(K)));
            l10_.Add(new Text(($"{Plan.Width} × {Plan.Depth} celdas · {Plan.Pieces.Length} " + $"piezas{(Mine ? " · tuyo" : "")}"), style: UiText.Detail(K)));
            l10_.Add(new SizedBox(height: UiSpace.Xs * K));
            l10_.Add(new Wrap(spacing: UiSpace.Xs * K, runSpacing: 2L * K, children: D.Build(new DartList<Widget>(), l11_ =>
            {
                foreach (var e in Plan.Cost.Entries)
                {
                    l11_.Add(new Row(mainAxisSize: MainAxisSize.Min, children: DartList<Widget>.Of(new Widget[]
                    {
                        new ItemIcon(((string)(object)e.Key), size: 16L * K),
                        new Text(Missing.ContainsKey(((string)(object)e.Key)) ? $"{D.L(e.Value)} (faltan {D.S(Missing.Get(((string)(object)e.Key)))})" : $"{D.L(e.Value)}", style: UiText.Detail(K, color: Missing.ContainsKey(((string)(object)e.Key)) ? UiColors.Ember : UiColors.InkMuted)),
                    })));
                }
            })));
            if (Missing.IsEmpty)
            {
                l10_.Add(new Text("Tienes todo", style: UiText.Detail(K, color: UiColors.Moss)));
            }
        })));
    }
}
