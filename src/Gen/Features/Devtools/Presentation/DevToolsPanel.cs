// Traducido de features/devtools/presentation/dev_tools_panel.dart.
#nullable disable
namespace Worldloom.Features.Devtools.Presentation;


/// <summary>
/// Lo que el panel le pide al juego (`herramientas_dev.md`). Lo arma la
/// página del mundo con sus controladores.
/// </summary>
public partial class DevHost
{
    public readonly System.Action<string, long> Give;
    public readonly System.Action<SpeciesDef> SpawnWild;
    public readonly System.Action<SpeciesDef> Tame;
    public readonly System.Action<AnimalDef> SpawnAnimal;
    public readonly ValueListenable<double> Hour;
    public readonly System.Action<double> SetHour;
    public readonly System.Action<double> SetWeather;
    public readonly System.Func<bool, bool> GoCave;
    public readonly System.Func<bool> GoTitan;
    public readonly System.Func<bool> GoVillage;
    public readonly System.Action<string> Say;

    public DevHost(System.Action<string, long> give, System.Action<SpeciesDef> spawnWild, System.Action<SpeciesDef> tame, System.Action<AnimalDef> spawnAnimal, ValueListenable<double> hour, System.Action<double> setHour, System.Action<double> setWeather, System.Func<bool, bool> goCave, System.Func<bool> goTitan, System.Func<bool> goVillage, System.Action<string> say)
    {
        this.Give = give;
        this.SpawnWild = spawnWild;
        this.Tame = tame;
        this.SpawnAnimal = spawnAnimal;
        this.Hour = hour;
        this.SetHour = setHour;
        this.SetWeather = setWeather;
        this.GoCave = goCave;
        this.GoTitan = goTitan;
        this.GoVillage = goVillage;
        this.Say = say;
    }
}

public sealed partial class DevToolsPanelTab : DartEnum
{
    public static readonly DevToolsPanelTab Items = new("items", 0);
    public static readonly DevToolsPanelTab Creatures = new("creatures", 1);
    public static readonly DevToolsPanelTab World = new("world", 2);

    public static readonly DartList<DevToolsPanelTab> Values = DartList<DevToolsPanelTab>.Unmodifiable(new DevToolsPanelTab[] { Items, Creatures, World });

    private DevToolsPanelTab(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>El panel de F9 (`herramientas_dev.md` §1): objetos, criaturas y mundo.</summary>
public partial class DevToolsPanel : StatefulWidget
{
    public readonly DevHost Host;
    public readonly System.Action OnClose;
    /// <summary>La pestaña al abrir (0 objetos, 1 criaturas, 2 mundo; para fotos).</summary>
    public readonly long InitialTab;

    public DevToolsPanel(DevHost host, System.Action onClose, Key key = null, long initialTab = 0) : base(key: key)
    {
        this.Host = host;
        this.OnClose = onClose;
        this.InitialTab = initialTab;
    }

    public override State<DevToolsPanel> CreateState()
    {
        return new DevToolsPanelState();
    }
}

public partial class DevToolsPanelState : State<DevToolsPanel>
{
    private DevToolsPanelTab _tabLate;
    private bool _tabLateSet;
    public DevToolsPanelTab _tab
    {
        get
        {
            if (!_tabLateSet) { _tabLate = DevToolsPanelTab.Values[D.Clamp(((DevToolsPanel)(object)Widget).InitialTab, 0L, 2L)]; _tabLateSet = true; }
            return _tabLate;
        }
        set { _tabLate = value; _tabLateSet = true; }
    }
    public DevCategory _cat = DevCategory.All;
    public readonly TextEditingController _query = new TextEditingController();
    public readonly TextEditingController _creatureQuery = new TextEditingController();
    public readonly HashSet<DevCreatureFilter> _filters = new HashSet<DevCreatureFilter>();

    public override void Dispose()
    {
        _query.Dispose();
        _creatureQuery.Dispose();
        base.Dispose();
    }

    public override global::Worldloom.Interfaz.Widget Build(BuildContext context)
    {
        double k = UiScale.Of(context);
        return new Align(alignment: Alignment.CenterRight, child: new Padding(padding: new EdgeInsets(default(EdgeInsets.CtorFromLTRB), 16L * k, 60L * k, 16L * k, 200L * k), child: new UiPaperTheme(child: new Builder(builder: (BuildContext context2) =>
        {
            return new Container(width: 470L * k, decoration: new BoxDecoration(color: UiColors.PaperSolid, borderRadius: new BorderRadius(default(BorderRadius.CtorCircular), UiRadius.Lg * k), border: Border.All(color: UiColors.InkSoft, width: 1.6 * k), boxShadow: UiShadows.Card(k)), padding: new EdgeInsets(default(EdgeInsets.CtorAll), UiSpace.Md * k), child: new Column(crossAxisAlignment: CrossAxisAlignment.Stretch, children: DartList<global::Worldloom.Interfaz.Widget>.Of(new global::Worldloom.Interfaz.Widget[]
            {
                new Row(children: DartList<global::Worldloom.Interfaz.Widget>.Of(new global::Worldloom.Interfaz.Widget[]
                {
                    new Text("Herramientas de desarrollo", style: UiText.Title(k).CopyWith(fontSize: 20L * k)),
                    new Spacer(),
                    new Text("F9", style: UiText.Detail(k)),
                    new IconButton(onPressed: ((DevToolsPanel)(object)Widget).OnClose, icon: new Icon(Icons.Close), tooltip: "Cerrar (F9)"),
                })),
                new SegmentedButton<DevToolsPanelTab>(segments: DartList<ButtonSegment<DevToolsPanelTab>>.Unmodifiable(new ButtonSegment<DevToolsPanelTab>[]
                {
                    new ButtonSegment<DevToolsPanelTab>(value: DevToolsPanelTab.Items, label: new Text("Objetos")),
                    new ButtonSegment<DevToolsPanelTab>(value: DevToolsPanelTab.Creatures, label: new Text("Criaturas")),
                    new ButtonSegment<DevToolsPanelTab>(value: DevToolsPanelTab.World, label: new Text("Mundo")),
                }), selected: DartSet<DevToolsPanelTab>.Of(new DevToolsPanelTab[] { _tab }), showSelectedIcon: false, onSelectionChanged: (DartSet<DevToolsPanelTab> s) => { SetState(() => { _tab = ((DevToolsPanelTab)(object)s.First); }); }),
                new SizedBox(height: 10L * k),
                new Expanded(child: ((global::Worldloom.Interfaz.Widget)(_tab switch
                {
                    var c1_ when c1_ == DevToolsPanelTab.Items => _items(k),
                    var c2_ when c2_ == DevToolsPanelTab.Creatures => _creatures(k),
                    var c3_ when c3_ == DevToolsPanelTab.World => _world(k),
                }))),
            })));
        }))));
    }

    public global::Worldloom.Interfaz.Widget _items(double k)
    {
        var list = DevTools.Items(_query.Text, _cat);
        return new Column(crossAxisAlignment: CrossAxisAlignment.Stretch, children: DartList<global::Worldloom.Interfaz.Widget>.Of(new global::Worldloom.Interfaz.Widget[]
        {
            new TextField(controller: _query, decoration: new InputDecoration(labelText: "Buscar", prefixIcon: new Icon(Icons.Search), isDense: true), onChanged: (string _1) =>
            {
                SetState(() =>
                {
                });
            }),
            new SizedBox(height: 8L * k),
            new Wrap(spacing: 6L * k, runSpacing: 4L * k, children: D.Build(new DartList<global::Worldloom.Interfaz.Widget>(), l4_ =>
            {
                foreach (var c in DevCategory.Values)
                {
                    l4_.Add(new ChoiceChip(label: new Text(c.Label), selected: _cat == c, visualDensity: VisualDensity.Compact, onSelected: (bool _1) => { SetState(() => { _cat = c; }); }));
                }
            })),
            new SizedBox(height: 6L * k),
            new Text($"Clic: 1 · Shift+clic: un montón · {list.Length} objetos", style: UiText.Detail(k)),
            new SizedBox(height: 6L * k),
            new Expanded(child: new GridView(default(GridView.CtorBuilder), gridDelegate: new SliverGridDelegateWithMaxCrossAxisExtent(maxCrossAxisExtent: 52L * k, mainAxisSpacing: 4L * k, crossAxisSpacing: 4L * k), itemCount: list.Length, itemBuilder: (BuildContext context, long i) =>
            {
                var d = list[i];
                return new Tooltip(message: d.Name, waitDuration: new DartDuration(milliseconds: 250L), child: new InkWell(borderRadius: new BorderRadius(default(BorderRadius.CtorCircular), 8L * k), onTap: () =>
                {
                    long n = DevTools.AmountFor(d, shift: HardwareKeyboard.Instance.IsShiftPressed);
                    ((DevToolsPanel)(object)Widget).Host.Give(d.Id, n);
                }, child: new Container(decoration: new BoxDecoration(color: UiColors.Paper, borderRadius: new BorderRadius(default(BorderRadius.CtorCircular), 8L * k), border: Border.All(color: UiColors.InkSoft)), alignment: Alignment.Center, child: new ItemIcon(d.Id, size: 38L * k))));
            })),
        }));
    }

    public global::Worldloom.Interfaz.Widget _creatures(double k)
    {
        var codex = PlanetCodex.Active;
        var species = DevTools.CreatureSearch(codex.Species, _creatureQuery.Text, _filters);
        global::Worldloom.Interfaz.Widget row(string title, string sub, DartList<global::Worldloom.Interfaz.Widget> actions)
        {
            return new Padding(padding: new EdgeInsets(default(EdgeInsets.CtorSymmetric), vertical: 2L * k), child: new Row(children: D.Build(new DartList<global::Worldloom.Interfaz.Widget>(), l6_ =>
            {
                l6_.Add(new Expanded(child: new Column(crossAxisAlignment: CrossAxisAlignment.Start, children: D.Build(new DartList<global::Worldloom.Interfaz.Widget>(), l7_ =>
                {
                    l7_.Add(new Text(title, style: UiText.Body(k)));
                    if (DartString.IsNotEmpty(sub))
                    {
                        l7_.Add(new Text(sub, style: UiText.Detail(k)));
                    }
                }))));
                l6_.AddAll(actions);
            })));
        }
        return new Column(crossAxisAlignment: CrossAxisAlignment.Stretch, children: DartList<global::Worldloom.Interfaz.Widget>.Of(new global::Worldloom.Interfaz.Widget[]
        {
            new TextField(controller: _creatureQuery, decoration: new InputDecoration(labelText: "Buscar en el Códice", prefixIcon: new Icon(Icons.Search), isDense: true), onChanged: (string _1) =>
            {
                SetState(() =>
                {
                });
            }),
            new SizedBox(height: 6L * k),
            new Wrap(spacing: 4L * k, runSpacing: 4L * k, children: D.Build(new DartList<global::Worldloom.Interfaz.Widget>(), l10_ =>
            {
                foreach (var f in DevCreatureFilter.Values)
                {
                    l10_.Add(new ChoiceChip(label: new Text(f.Label), selected: _filters.Contains(f), visualDensity: VisualDensity.Compact, onSelected: (bool _1) => { SetState(() => { if (!_filters.Remove(f)) _filters.Add(f); }); }));
                }
            })),
            new SizedBox(height: 6L * k),
            new Expanded(child: new ListView(children: D.Build(new DartList<global::Worldloom.Interfaz.Widget>(), l8_ =>
            {
                l8_.Add(new Text(($"Códice {(codex.IsClassic ? "clásico" : "del planeta")} · " + ((species.Length == codex.Species.Length) ? $"{codex.Species.Length} especies" : $"{species.Length} de {codex.Species.Length} especies")), style: UiText.Detail(k)));
                foreach (var s in species)
                {
                    l8_.Add(row($"#{DartString.PadLeft(D.S(s.Number), 3L, "0")} {s.Name}", D.Build(new DartList<string>(), l9_ =>
                    {
                        l9_.AddAll(s.Elements.Map(Elements.Label));
                        l9_.Add(Codex.RideLabel(s));
                    }).Join(" · "), DartList<global::Worldloom.Interfaz.Widget>.Of(new global::Worldloom.Interfaz.Widget[]
                    {
                        new TextButton(onPressed: () => { ((DevToolsPanel)(object)Widget).Host.SpawnWild(s); }, child: new Text("Salvaje")),
                        new TextButton(onPressed: () => { ((DevToolsPanel)(object)Widget).Host.Tame(s); }, child: new Text("Domada")),
                    })));
                }
                l8_.Add(new Divider());
                l8_.Add(new Text("Titanes", style: UiText.Title(k).CopyWith(fontSize: 16L * k)));
                l8_.Add(row("El más cercano", "Te deja junto a él (otra vez: el siguiente)", DartList<global::Worldloom.Interfaz.Widget>.Of(new global::Worldloom.Interfaz.Widget[]
                {
                    new TextButton(onPressed: () =>
                    {
                        _report(((DevToolsPanel)(object)Widget).Host.GoTitan(), "Los titanes todavía no caminan");
                    }, child: new Text("Ir")),
                })));
                l8_.Add(new Divider());
                l8_.Add(new Text("Granja", style: UiText.Title(k).CopyWith(fontSize: 16L * k)));
                foreach (var a in Animals.Farm)
                {
                    l8_.Add(row(a.Name, "", DartList<global::Worldloom.Interfaz.Widget>.Of(new global::Worldloom.Interfaz.Widget[]
                    {
                        new TextButton(onPressed: () => { ((DevToolsPanel)(object)Widget).Host.SpawnAnimal(a); }, child: new Text("Aparecer")),
                    })));
                }
                l8_.Add(new Divider());
                l8_.Add(new Text("Fauna", style: UiText.Title(k).CopyWith(fontSize: 16L * k)));
                foreach (var a in Animals.All)
                {
                    l8_.Add(row(a.Name, "", DartList<global::Worldloom.Interfaz.Widget>.Of(new global::Worldloom.Interfaz.Widget[]
                    {
                        new TextButton(onPressed: () => { ((DevToolsPanel)(object)Widget).Host.SpawnAnimal(a); }, child: new Text("Aparecer")),
                    })));
                }
            }))),
        }));
    }

    public void _report(bool ok, string failure)
    {
        if (!ok)
        {
            ((DevToolsPanel)(object)Widget).Host.Say(failure);
        }
    }

    public global::Worldloom.Interfaz.Widget _world(double k)
    {
        global::Worldloom.Interfaz.Widget toggle(string label, string sub, bool value, System.Action<bool> set)
        {
            return new SwitchListTile(dense: true, contentPadding: EdgeInsets.Zero, title: new Text(label), subtitle: new Text(sub), value: value, onChanged: (bool v) => { SetState(() => { set(v); }); });
        }
        return new ListView(children: DartList<global::Worldloom.Interfaz.Widget>.Of(new global::Worldloom.Interfaz.Widget[]
        {
            new Text("Hora del día", style: UiText.Body(k)),
            new ValueListenableBuilder<double>(valueListenable: ((DevToolsPanel)(object)Widget).Host.Hour, builder: (BuildContext context, double h, global::Worldloom.Interfaz.Widget _1) => new Row(children: DartList<global::Worldloom.Interfaz.Widget>.Of(new global::Worldloom.Interfaz.Widget[]
            {
                new Expanded(child: new Slider(value: D.Clamp((double)h, 0.0, 24.0), max: 24.0, divisions: 48L, label: _clock(h), onChanged: ((DevToolsPanel)(object)Widget).Host.SetHour)),
                new SizedBox(width: 52L * k, child: new Text(_clock(h), style: UiText.Body(k))),
            }))),
            new Text("Clima", style: UiText.Body(k)),
            new SizedBox(height: 4L * k),
            new Wrap(spacing: 6L * k, children: D.Build(new DartList<global::Worldloom.Interfaz.Widget>(), l10_ =>
            {
                foreach (var it11_ in DartList<(string, double)>.Unmodifiable(new (string, double)[]
                {
                    ("Despejado", 0.0),
                    ("Nublado", 0.35),
                    ("Lluvia", 0.6),
                    ("Tormenta", 0.95),
                }))
                {
                    var name = it11_.Item1;
                    double i = it11_.Item2;
                    l10_.Add(new OutlinedButton(onPressed: () => { ((DevToolsPanel)(object)Widget).Host.SetWeather(i); }, child: new Text(name)));
                }
            })),
            new Divider(),
            new Text("Ir a…", style: UiText.Body(k)),
            new SizedBox(height: 4L * k),
            new Wrap(spacing: 6L * k, runSpacing: 4L * k, children: DartList<global::Worldloom.Interfaz.Widget>.Of(new global::Worldloom.Interfaz.Widget[]
            {
                new OutlinedButton(onPressed: () =>
                {
                    _report(((DevToolsPanel)(object)Widget).Host.GoCave(false), "No hay bocas de cueva cerca");
                }, child: new Text("Boca de cueva")),
                new OutlinedButton(onPressed: () =>
                {
                    _report(((DevToolsPanel)(object)Widget).Host.GoCave(true), "No hay cavernas cerca");
                }, child: new Text("Caverna")),
                new OutlinedButton(onPressed: () =>
                {
                    _report(((DevToolsPanel)(object)Widget).Host.GoTitan(), "Los titanes todavía no caminan");
                }, child: new Text("Titán")),
                new OutlinedButton(onPressed: () => { _report(((DevToolsPanel)(object)Widget).Host.GoVillage(), "No hay aldeas"); }, child: new Text("Aldea")),
            })),
            new Divider(),
            toggle("Volar libre", "Espacio sube · C baja · Shift acelera", DevTools.FreeFly, (bool v) => { DevTools.FreeFly = v; }),
            toggle("Sin daño", "Nada te quita vida", DevTools.NoDamage, (bool v) => { DevTools.NoDamage = v; }),
            toggle("Recetas: todas", "Todas a la vista; no se aprenden", DevTools.AllRecipes, (bool v) => { DevTools.AllRecipes = v; }),
            new SizedBox(height: 6L * k),
            new Text(("Nada de esto se guarda: al cerrar el juego se apaga. " + "Solo quedan los objetos y las criaturas que te diste."), style: UiText.Detail(k)),
        }));
    }

    public static string _clock(double h)
    {
        long m = D.Round(((D.Mod(h, 24L)) * 60L));
        return ($"{DartString.PadLeft(D.S((D.DivInt(m, 60))), 2L, "0")}:" + $"{DartString.PadLeft(D.S((D.Mod(m, 60))), 2L, "0")}");
    }
}
