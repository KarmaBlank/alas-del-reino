// Traducido de features/worlds/presentation/worlds_panel.dart.
#nullable disable
namespace Worldloom.Features.Worlds.Presentation;


/// <summary>
/// La lista de mundos del menú principal (`menu_principal.md` §4): cada uno
/// con su nombre, semilla y última partida; jugar, renombrar y borrar; y
/// «Nuevo mundo» con nombre y semilla al azar (editable).
/// </summary>
public partial class WorldsPanel : StatefulWidget
{
    /// <summary>Jugar en el mundo que ya está abierto.</summary>
    public readonly System.Action OnPlay;
    /// <summary>Abre un mundo (por defecto, [Worlds.open]: sin cerrar el juego).</summary>
    public readonly System.Func<string, Task> OnOpen;

    public WorldsPanel(System.Action onPlay, Key key = null, System.Func<string, Task> onOpen = null) : base(key: key)
    {
        this.OnPlay = onPlay;
        this.OnOpen = onOpen;
    }

    public override State<WorldsPanel> CreateState()
    {
        return new WorldsPanelState();
    }
}

public partial class WorldsPanelState : State<WorldsPanel>
{
    public bool _creating = false;
    public bool _opening = false;
    /// <summary>El que se está renombrando o por borrar.</summary>
    public WorldEntry _renaming;
    public WorldEntry _deleting;
    public string _problem;
    public readonly TextEditingController _name = new TextEditingController();
    public readonly TextEditingController _seed = new TextEditingController();

    public override void Dispose()
    {
        _name.Dispose();
        _seed.Dispose();
        base.Dispose();
    }

    public void _startNew()
    {
        SetState(() =>
        {
            _creating = true;
            _name.Text = $"Mundo {Worlds.List.Worlds.Length + 1}";
            _seed.Text = $"{WorldList.RandomSeed()}";
        });
    }

    public async Task _open(string id)
    {
        if ((id == Worlds.Current.Id) && (Worlds.Visiting is null))
        {
            ((WorldsPanel)(object)Widget).OnPlay();
            return;
        }
        SetState(() => { _opening = true; });
        await (((WorldsPanel)(object)Widget).OnOpen ?? (System.Func<string, Task>)((a0) => Worlds.Open(a0)))(id);
    }

    public async Task _create()
    {
        long seed = DartInt.TryParse(DartString.Trim(_seed.Text)) ?? WorldList.RandomSeed();
        var w = Worlds.Create(_name.Text, D.Mod(System.Math.Abs(seed), (D.Shl(1L, 30))));
        await _open(w.Id);
    }

    public void _rename()
    {
        Worlds.Rename(_renaming.Id, _name.Text);
        SetState(() => { _renaming = null; });
    }

    public async Task _delete()
    {
        var w = _deleting;
        SetState(() => { _deleting = null; });
        bool gone = await Worlds.Delete(w.Id);
        if (Mounted)
        {
            SetState(() => { _problem = gone ? null : $"No se pudo borrar «{w.Name}»."; });
        }
    }

    public static string _date(DartDateTime d)
    {
        if (d is null)
        {
            return "sin jugar";
        }
        string two(long n)
        {
            return DartString.PadLeft(D.S(n), 2L, "0");
        }
        return $"{two(d.Day)}/{two(d.Month)}/{d.Year} {two(d.Hour)}:{two(d.Minute)}";
    }

    public override global::Worldloom.Interfaz.Widget Build(BuildContext context)
    {
        double k = UiScale.Of(context);
        var theme = Theme.Of(context);
        if (_opening)
        {
            return new Padding(padding: new EdgeInsets(default(EdgeInsets.CtorAll), 24L * k), child: new Text("Abriendo el mundo…", textAlign: TextAlign.Center, style: theme.TextTheme.TitleMedium));
        }
        if (_creating)
        {
            return new Column(mainAxisSize: MainAxisSize.Min, crossAxisAlignment: CrossAxisAlignment.Stretch, children: DartList<global::Worldloom.Interfaz.Widget>.Of(new global::Worldloom.Interfaz.Widget[]
            {
                new Text("Nuevo mundo", style: UiText.Subtitle(k)),
                new SizedBox(height: 12.0),
                new TextField(controller: _name, maxLength: 28L, decoration: new InputDecoration(labelText: "Nombre", counterText: "")),
                new SizedBox(height: 8.0),
                new Row(children: DartList<global::Worldloom.Interfaz.Widget>.Of(new global::Worldloom.Interfaz.Widget[]
                {
                    new Expanded(child: new TextField(controller: _seed, keyboardType: TextInputType.Number, inputFormatters: DartList<TextInputFormatter>.Of(new TextInputFormatter[] { FilteringTextInputFormatter.DigitsOnly }), decoration: new InputDecoration(labelText: "Semilla"))),
                    new IconButton(tooltip: "Otra al azar", onPressed: () => { SetState(() => { _seed.Text = $"{WorldList.RandomSeed()}"; }); }, icon: new Icon(Icons.CasinoOutlined)),
                })),
                new SizedBox(height: 6.0),
                new Text(("Empieza desde cero: Códice y titanes propios de la semilla. " + "Tus otros mundos no se tocan."), style: theme.TextTheme.BodySmall),
                new SizedBox(height: 12.0),
                new FilledButton(onPressed: () => _create(), child: new Text("Crear y jugar")),
                new SizedBox(height: 8.0),
                new TextButton(onPressed: () => { SetState(() => { _creating = false; }); }, child: new Text("Volver")),
            }));
        }
        if (_renaming is not null)
        {
            return new Column(mainAxisSize: MainAxisSize.Min, crossAxisAlignment: CrossAxisAlignment.Stretch, children: DartList<global::Worldloom.Interfaz.Widget>.Of(new global::Worldloom.Interfaz.Widget[]
            {
                new TextField(controller: _name, maxLength: 28L, decoration: new InputDecoration(labelText: "Nombre", counterText: ""), onSubmitted: (string _1) => { _rename(); }),
                new SizedBox(height: 12.0),
                new FilledButton(onPressed: _rename, child: new Text("Guardar nombre")),
                new SizedBox(height: 8.0),
                new TextButton(onPressed: () => { SetState(() => { _renaming = null; }); }, child: new Text("Volver")),
            }));
        }
        if (_deleting is not null)
        {
            return new Column(mainAxisSize: MainAxisSize.Min, crossAxisAlignment: CrossAxisAlignment.Stretch, children: DartList<global::Worldloom.Interfaz.Widget>.Of(new global::Worldloom.Interfaz.Widget[]
            {
                new Text($"¿Borrar «{_deleting.Name}»?", style: UiText.Subtitle(k)),
                new SizedBox(height: 8.0),
                new Text("Se va todo lo de ese mundo: tus cosas, tus criaturas y lo que construiste. Su carpeta queda en la Papelera de reciclaje.", style: UiText.Body(k)),
                new SizedBox(height: 16.0),
                new FilledButton(onPressed: () => { SetState(() => { _deleting = null; }); }, child: new Text("Conservarlo")),
                new SizedBox(height: 8.0),
                new TextButton(onPressed: () => { D.Unawaited(_delete()); }, child: new Text("Borrar el mundo", style: UiText.Body(k, color: UiColors.Ember))),
            }));
        }
        var worlds = Worlds.List.Sorted;
        return new Column(mainAxisSize: MainAxisSize.Min, crossAxisAlignment: CrossAxisAlignment.Stretch, children: DartList<global::Worldloom.Interfaz.Widget>.Of(new global::Worldloom.Interfaz.Widget[]
        {
            new ConstrainedBox(constraints: new BoxConstraints(maxHeight: 420L * k), child: new ListView(shrinkWrap: true, children: D.Build(new DartList<global::Worldloom.Interfaz.Widget>(), l1_ =>
            {
                foreach (var w in worlds)
                {
                    l1_.Add(new Card(margin: new EdgeInsets(default(EdgeInsets.CtorOnly), bottom: 6L * k), child: new ListTile(title: new Text(w.Name), subtitle: new Text($"Semilla {w.Seed} · {_date(w.LastPlayed)}"), trailing: new Row(mainAxisSize: MainAxisSize.Min, children: D.Build(new DartList<global::Worldloom.Interfaz.Widget>(), l2_ =>
                    {
                        l2_.Add(new TextButton(onPressed: () => { SetState(() => { _name.Text = w.Name; _renaming = w; }); }, child: new Text("Renombrar")));
                        if (Worlds.CanDelete(w))
                        {
                            l2_.Add(new TextButton(onPressed: () => { SetState(() => { _deleting = w; }); }, child: new Text("Borrar")));
                        }
                        l2_.Add(new SizedBox(width: 6L * k));
                        l2_.Add(new FilledButton(default(FilledButton.CtorTonal), onPressed: () => { _open(w.Id); }, child: new Text("Jugar")));
                    })), onTap: () => { _open(w.Id); })));
                }
            }))),
            new SizedBox(height: 10.0),
            new FilledButton(onPressed: _startNew, child: new Text("Nuevo mundo")),
            new SizedBox(height: (_problem is null) ? 0.0 : 8.0),
            new Text(_problem ?? "", style: UiText.Detail(k, color: UiColors.Ember)),
        }));
    }
}
