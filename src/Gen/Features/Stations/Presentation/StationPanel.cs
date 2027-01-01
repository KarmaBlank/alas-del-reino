// Traducido de features/stations/presentation/station_panel.dart.
#nullable disable
namespace Worldloom.Features.Stations.Presentation;


/// <summary>
/// El panel de una estación (`estaciones.md` §4), con el estilo cuaderno
/// de `ui.md`: sus recetas a la izquierda, la cola a la derecha y la
/// bandeja abajo.
/// </summary>
public partial class StationPanel : StatefulWidget
{
    public readonly StationController Controller;

    public StationPanel(StationController controller, Key key = null) : base(key: key)
    {
        this.Controller = controller;
    }

    public override State<StationPanel> CreateState()
    {
        return new StationPanelState();
    }
}

public partial class StationPanelState : State<StationPanel>
{
    public Recipe _chosen;
    /// <summary>En el yunque, «A tu medida» abierto (`forja_y_hechizos.md` §2.5).</summary>
    bool _custom = true;
    /// <summary>El buscador de recetas (`inventario.md` §2.1).</summary>
    public readonly TextEditingController _query = new TextEditingController();
    /// <summary>
    /// La última estación abierta: al cerrar, el panel se sigue viendo
    /// mientras se funde (`ui.md` R7).
    /// </summary>
    public long? _last;

    public override void InitState()
    {
        base.InitState();
        _query.AddListener(_onQuery);
    }

    public void _onQuery()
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
        _query.Dispose();
        base.Dispose();
    }

    public StationController C
    {
        get => ((StationPanel)(object)Widget).Controller;
    }

    public override global::Worldloom.Interfaz.Widget Build(BuildContext context)
    {
        return new ListenableBuilder(listenable: Listenable.Merge(DartList<Listenable>.Of(new Listenable[] { C.Revision, C.Opened, C.Camp.Revision, C.Building.Revision })), builder: (BuildContext context2, global::Worldloom.Interfaz.Widget _1) => _panel(context2));
    }

    public global::Worldloom.Interfaz.Widget _panel(BuildContext context)
    {
        long? id = _last = ((long?)(object)C.Opened.Value) ?? _last;
        StationOfRecipes kind = (id is null) ? (StationOfRecipes)(null) : (StationOfRecipes)(StationState.StationOf(C.Build, id.Value));
        if ((id is null) || (kind is null))
        {
            return new SizedBox(default(SizedBox.CtorShrink));
        }
        double k = UiScale.Of(context);
        var known = C.KnownOf(kind);
        var recipes = RecipeSearch.Filter(known, _query.Text);
        Recipe chosen = recipes.Contains(_chosen) ? _chosen : (recipes.IsEmpty ? (Recipe)(null) : (Recipe)(((Recipe)(object)recipes.First)));
        var q = C.State.Queues[id.Value];
        return new UiPanel(key: new ValueKey<long>(id.Value), open: true, title: StationRules.NameOf(kind), closeHint: "Esc cerrar", onClose: C.Close, maxWidth: 980.0, maxHeight: kind == StationOfRecipes.Anvil ? 900.0 : 720.0, child: new UiEnter(child: new SingleChildScrollView(child: new Column(crossAxisAlignment: CrossAxisAlignment.Start, mainAxisSize: MainAxisSize.Min, children: DartList<global::Worldloom.Interfaz.Widget>.Of(new global::Worldloom.Interfaz.Widget[]
        {
            new Row(crossAxisAlignment: CrossAxisAlignment.Start, children: DartList<global::Worldloom.Interfaz.Widget>.Of(new global::Worldloom.Interfaz.Widget[]
            {
                new SizedBox(width: 300L * k, child: _list(kind, known, recipes, chosen, k)),
                new SizedBox(width: UiSpace.Lg * k),
                new Expanded(child: new Column(crossAxisAlignment: CrossAxisAlignment.Start, mainAxisSize: MainAxisSize.Min, children: D.Build(new DartList<global::Worldloom.Interfaz.Widget>(), l1_ =>
                {
                    if (kind == StationOfRecipes.Anvil && _custom) l1_.Add(new ForgeBench(C, k));
                    else if (chosen is not null)
                    {
                        l1_.Add(_detail(chosen, k));
                    }
                    l1_.Add(new SizedBox(height: UiSpace.Md * k));
                    l1_.Add(_queue(q, k));
                    if (C.Crew is not null && C.Build.Pieces[id.Value] is { } piece)
                    {
                        l1_.Add(new SizedBox(height: UiSpace.Md * k));
                        l1_.Add(_crew(C.Crew(kind, piece.Base), k));
                    }
                }))),
            })),
            new SizedBox(height: UiSpace.Md * k),
            _tray(q, k),
            new UiKeyLegend(DartList<(string, string)>.Unmodifiable(new (string, string)[]
            {
                ("Clic", "ver qué es"),
                ("Shift+clic", "encargar 5"),
                ("Clic der. en receta", "mantener 20"),
                ("Clic der. en pedido", "cancelarlo"),
            })),
        })))));
    }

    /// <summary>Las recetas; en el yunque, arriba va la espada a tu medida.</summary>
    Widget _list(StationOfRecipes kind, DartList<Recipe> known, DartList<Recipe> recipes, Recipe chosen, double k)
    {
        if (kind != StationOfRecipes.Anvil) return _recipes(known, recipes, chosen, k);
        return new Column(crossAxisAlignment: CrossAxisAlignment.Start, mainAxisSize: MainAxisSize.Min, children: new DartList<Widget>
        {
            new GestureDetector(onTap: () => SetState(() => { _custom = true; }), child: new Container(padding: new EdgeInsets(default(EdgeInsets.CtorAll), 7L * k), decoration: new BoxDecoration(borderRadius: new BorderRadius(default(BorderRadius.CtorCircular), UiRadius.Md * k), color: _custom ? UiColors.PaperDeep : new Color(0x00000000L), border: Border.All(color: _custom ? UiColors.Gold : UiColors.InkSoft, width: 2L * k)), child: new Row(children: new DartList<Widget>
            {
                new ItemIcon("forja_50311230", size: 38L * k),
                new SizedBox(width: 8L * k),
                new Expanded(child: new Text("Forjar espada", style: UiText.Body(k))),
            }))),
            new SizedBox(height: UiSpace.Md * k),
            _recipes(known, recipes, _custom ? null : chosen, k),
        });
    }

    public global::Worldloom.Interfaz.Widget _recipes(DartList<Recipe> known, DartList<Recipe> recipes, Recipe chosen, double k)
    {
        if (known.IsEmpty)
        {
            return new Text(("Aún no conoces recetas de aquí: recoge materiales nuevos para " + "aprenderlas."), style: UiText.Detail(k));
        }
        return new Column(crossAxisAlignment: CrossAxisAlignment.Start, mainAxisSize: MainAxisSize.Min, children: DartList<global::Worldloom.Interfaz.Widget>.Of(new global::Worldloom.Interfaz.Widget[]
        {
            new UiSectionTitle("Recetas"),
            new SizedBox(height: UiSpace.Xs * k),
            new RecipeSearchField(controller: _query),
            new SizedBox(height: UiSpace.Sm * k),
            new SizedBox(height: 340L * k, child: new HintedScrollList(itemCount: recipes.Length, empty: new Text($"Ninguna receta coincide con «{DartString.Trim(_query.Text)}».", style: UiText.Detail(k)), itemBuilder: (BuildContext context, long i) =>
            {
                var r = recipes[i];
                bool ok = _enough(r);
                return new GestureDetector(onTap: () =>
                {
                    // Elegir solo muestra qué es; se encarga con «Pedir» (dueño, 2026-12-30).
                    SetState(() => { _chosen = r; _custom = false; });
                    if (HardwareKeyboard.Instance.IsShiftPressed) C.Order(r, 5L);
                }, onSecondaryTap: () =>
                {
                    SetState(() => { _chosen = r; _custom = false; });
                    C.Keep(r);
                }, child: new Container(margin: new EdgeInsets(default(EdgeInsets.CtorOnly), bottom: UiSpace.Xs * k), padding: new EdgeInsets(default(EdgeInsets.CtorAll), 5L * k), decoration: new BoxDecoration(borderRadius: new BorderRadius(default(BorderRadius.CtorCircular), UiRadius.Md * k), color: (r == chosen) ? UiColors.PaperDeep : new Color(0x00000000L), border: Border.All(color: (r == chosen) ? UiColors.Gold : new Color(0x00000000L), width: 2L * k)), child: new Row(children: DartList<global::Worldloom.Interfaz.Widget>.Of(new global::Worldloom.Interfaz.Widget[]
                {
                    new ItemIcon(r.Result, size: 34L * k),
                    new SizedBox(width: 8L * k),
                    new Expanded(child: new Text((r.Count > 1) ? $"{Items.Of(r.Result).Name} ×{r.Count}" : Items.Of(r.Result).Name, style: UiText.Body(k, color: ok ? UiColors.Ink : UiColors.Missing))),
                    new Text($"{D.Round(StationRules.SecondsOf(r))} s", style: UiText.Detail(k)),
                }))));
            })),
        }));
    }

    public bool _enough(Recipe r)
    {
        return r.Ingredients.Entries.Every((DartMapEntry<string, long> e) => C.Available(((string)(object)e.Key)) >= D.L(e.Value));
    }

    public global::Worldloom.Interfaz.Widget _detail(Recipe r, double k)
    {
        return new Container(padding: new EdgeInsets(default(EdgeInsets.CtorAll), UiSpace.Md * k), decoration: new BoxDecoration(color: UiColors.PaperDeep.WithValues(alpha: 0.5), borderRadius: new BorderRadius(default(BorderRadius.CtorCircular), UiRadius.Md * k), border: Border.All(color: UiColors.InkSoft, width: 1.2 * k)), child: new Column(crossAxisAlignment: CrossAxisAlignment.Start, mainAxisSize: MainAxisSize.Min, children: D.Build(new DartList<global::Worldloom.Interfaz.Widget>(), l2_ =>
        {
            l2_.Add(new Text(Items.Of(r.Result).Name, style: UiText.Subtitle(k)));
            l2_.Add(new SizedBox(height: UiSpace.Xs * k));
            l2_.Add(new Text(ItemUse.Of(r.Result), style: UiText.Body(k)));
            l2_.Add(new SizedBox(height: UiSpace.Sm * k));
            foreach (var e in r.Ingredients.Entries)
            {
                l2_.Add(new Padding(padding: new EdgeInsets(default(EdgeInsets.CtorSymmetric), vertical: 1.5 * k), child: new Row(children: DartList<global::Worldloom.Interfaz.Widget>.Of(new global::Worldloom.Interfaz.Widget[]
                {
                    new ItemIcon(((string)(object)e.Key), size: 24L * k),
                    new SizedBox(width: 6L * k),
                    new Text(($"{Items.Of(((string)(object)e.Key)).Name}  {C.Available(((string)(object)e.Key))} / " + $"{D.L(e.Value)}"), style: UiText.Detail(k, color: (C.Available(((string)(object)e.Key)) >= D.L(e.Value)) ? UiColors.Ink : UiColors.Ember)),
                }))));
            }
            l2_.Add(new SizedBox(height: 4L * k));
            l2_.Add(new Text("Cuenta tu mochila y los cofres de la base", style: UiText.Detail(k)));
            l2_.Add(new SizedBox(height: UiSpace.Sm * k));
            l2_.Add(new Row(children: DartList<global::Worldloom.Interfaz.Widget>.Of(new global::Worldloom.Interfaz.Widget[]
            {
                new UiButton(label: "Pedir", primary: true, onTap: () => C.Order(r, 1L)),
                new SizedBox(width: UiSpace.Sm * k),
                new UiButton(label: "Pedir 5", onTap: () => C.Order(r, 5L)),
            })));
        })));
    }

    public global::Worldloom.Interfaz.Widget _queue(StationQueue q, double k)
    {
        var orders = (q is { } t3_ ? t3_.Orders : default(DartList<StationOrder>)) ?? new DartList<StationOrder>();
        return new Column(crossAxisAlignment: CrossAxisAlignment.Start, mainAxisSize: MainAxisSize.Min, children: D.Build(new DartList<global::Worldloom.Interfaz.Widget>(), l4_ =>
        {
            l4_.Add(new UiSectionTitle($"Cola  {orders.Length} / {StationRules.MaxOrders}"));
            l4_.Add(new SizedBox(height: UiSpace.Xs * k));
            if (orders.IsEmpty)
            {
                l4_.Add(new Text("Cola vacía", style: UiText.Detail(k)));
            }
            foreach (var o in orders)
            {
                l4_.Add(new UiEnter(key: new ValueKey<long>(o.Id), child: _orderRow(q, o, k)));
            }
            if ((q is not null) && q.Speed > 0L)
            {
                l4_.Add(new Padding(padding: new EdgeInsets(default(EdgeInsets.CtorOnly), top: UiSpace.Xs * k), child: new Text(q.Workers.Any(StationRules.IsHelper) ? "Trabajando, con ayuda" : "Trabajando", style: UiText.Detail(k, color: UiColors.Moss))));
            }
        }));
    }

    /// <summary>Quién la atiende mientras no estás, o qué falta (`estaciones.md` §4.1).</summary>
    global::Worldloom.Interfaz.Widget _crew(CrewInfo crew, double k)
    {
        var l = new DartList<global::Worldloom.Interfaz.Widget> { new UiSectionTitle("Quién la atiende"), new SizedBox(height: UiSpace.Xs * k) };
        if (crew.Missing is not null) l.Add(new Text(crew.Missing, style: UiText.Detail(k)));
        foreach (var m in crew.Members)
        {
            l.Add(new Padding(padding: new EdgeInsets(default(EdgeInsets.CtorOnly), bottom: UiSpace.Xs * k), child: new Row(children: DartList<global::Worldloom.Interfaz.Widget>.Of(new global::Worldloom.Interfaz.Widget[]
            {
                new Expanded(child: new Text(m.Doing is null ? m.Name : $"{m.Name} · {m.Doing}", style: UiText.Body(k))),
                m.Put is null ? new Text("Trabaja aquí", style: UiText.Body(k, color: UiColors.Moss)) : new UiButton(label: "Que la atienda", onTap: m.Put),
            }))));
        }
        return new Column(crossAxisAlignment: CrossAxisAlignment.Start, mainAxisSize: MainAxisSize.Min, children: l);
    }

    public global::Worldloom.Interfaz.Widget _orderRow(StationQueue q, StationOrder o, double k)
    {
        var r = o.Def;
        bool current = (q.Unit is { } t5_ ? ((long?)t5_.Order) : default(long?)) == o.Id;
        bool waiting = C.Waiting(q, o);
        return new GestureDetector(onSecondaryTap: () => { C.Cancel(o.Id); }, child: new Container(margin: new EdgeInsets(default(EdgeInsets.CtorOnly), bottom: UiSpace.Xs * k), padding: new EdgeInsets(default(EdgeInsets.CtorAll), 5L * k), decoration: new BoxDecoration(borderRadius: new BorderRadius(default(BorderRadius.CtorCircular), UiRadius.Sm * k), border: Border.All(color: current ? UiColors.Gold : UiColors.InkFaint, width: 1.2 * k)), child: new Column(crossAxisAlignment: CrossAxisAlignment.Start, mainAxisSize: MainAxisSize.Min, children: D.Build(new DartList<global::Worldloom.Interfaz.Widget>(), l6_ =>
        {
            l6_.Add(new Row(children: D.Build(new DartList<global::Worldloom.Interfaz.Widget>(), l7_ =>
            {
                l7_.Add(new ItemIcon((r is { } t8_ ? t8_.Result : default(string)) ?? o.Recipe, size: 26L * k));
                l7_.Add(new SizedBox(width: 6L * k));
                l7_.Add(new Expanded(child: new Text((o.Keep is null) ? $"{(Items.Of((r is { } t9_ ? t9_.Result : default(string)) ?? o.Recipe).Name)}  ×{o.Left}" : ($"{(Items.Of((r is { } t10_ ? t10_.Result : default(string)) ?? o.Recipe).Name)}  " + $"mantener {D.S(o.Keep)} · hay " + $"{StationState.HaveOf(C.Build, q, o)}"), style: UiText.Body(k))));
                if (waiting)
                {
                    l7_.Add(new Text("Faltan materiales", style: UiText.Detail(k, color: UiColors.Ember)));
                }
            })));
            if (current)
            {
                l6_.AddAll(DartList<global::Worldloom.Interfaz.Widget>.Of(new global::Worldloom.Interfaz.Widget[]
                {
                    new SizedBox(height: 4L * k),
                    _bar(q.Unit.Progress, k),
                }));
            }
        }))));
    }

    public global::Worldloom.Interfaz.Widget _bar(double p, double k)
    {
        return new ClipRRect(borderRadius: new BorderRadius(default(BorderRadius.CtorCircular), 3L * k), child: new SizedBox(height: 7L * k, child: new Stack(children: DartList<global::Worldloom.Interfaz.Widget>.Of(new global::Worldloom.Interfaz.Widget[]
        {
            new Positioned(default(Positioned.CtorFill), child: new ColoredBox(color: UiColors.PaperDeep)),
            new FractionallySizedBox(widthFactor: D.Clamp((double)p, 0.0, 1.0), child: new ColoredBox(color: UiColors.Gold)),
        }))));
    }

    public global::Worldloom.Interfaz.Widget _tray(StationQueue q, double k)
    {
        var tray = (q is { } t11_ ? t11_.Tray : default(DartMap<string, long>)) ?? new DartMap<string, long>();
        if (tray.IsEmpty)
        {
            return new SizedBox(default(SizedBox.CtorShrink));
        }
        return new Padding(padding: new EdgeInsets(default(EdgeInsets.CtorOnly), bottom: UiSpace.Sm * k), child: new Row(children: D.Build(new DartList<global::Worldloom.Interfaz.Widget>(), l12_ =>
        {
            l12_.Add(new Text("Bandeja", style: UiText.Subtitle(k)));
            l12_.Add(new SizedBox(width: UiSpace.Sm * k));
            foreach (var e in tray.Entries)
            {
                l12_.AddAll(DartList<global::Worldloom.Interfaz.Widget>.Of(new global::Worldloom.Interfaz.Widget[]
                {
                    new ItemIcon(((string)(object)e.Key), size: 28L * k),
                    new Text($" {D.L(e.Value)}  ", style: UiText.Body(k)),
                }));
            }
            l12_.Add(new Spacer());
            l12_.Add(new UiButton(label: "Recoger", primary: true, onTap: C.Collect));
        })));
    }
}
