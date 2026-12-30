// Traducido de features/worlds/presentation/worlds_panel.dart.
#nullable disable
namespace Worldloom.Features.Worlds.Presentation;


/// <summary>
/// La lista de mundos del inicio (`mundos.md` §5): cada uno con su nombre,
/// semilla y última partida, y «Nuevo mundo» con nombre y semilla al azar
/// (editable). Va dentro del panel de inicio.
/// </summary>
public partial class WorldsPanel : StatefulWidget
{
    /// <summary>Vuelve al inicio.</summary>
    public readonly System.Action OnBack;
    /// <summary>Abre un mundo (por defecto, [Worlds.open]: sin cerrar el juego).</summary>
    public readonly System.Func<string, Task> OnOpen;

    public WorldsPanel(System.Action onBack, Key key = null, System.Func<string, Task> onOpen = null) : base(key: key)
    {
        this.OnBack = onBack;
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
        if (id == Worlds.Current.Id)
        {
            ((WorldsPanel)(object)Widget).OnBack();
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
                new Text("Nuevo mundo", style: UiText.Title(k)),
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
        var worlds = Worlds.List.Sorted;
        return new Column(mainAxisSize: MainAxisSize.Min, crossAxisAlignment: CrossAxisAlignment.Stretch, children: DartList<global::Worldloom.Interfaz.Widget>.Of(new global::Worldloom.Interfaz.Widget[]
        {
            new Text("Mundos", style: UiText.Title(k)),
            new SizedBox(height: 10.0),
            new ConstrainedBox(constraints: new BoxConstraints(maxHeight: 300L * k), child: new ListView(shrinkWrap: true, children: D.Build(new DartList<global::Worldloom.Interfaz.Widget>(), l1_ =>
            {
                foreach (var w in worlds)
                {
                    l1_.Add(new Card(margin: new EdgeInsets(default(EdgeInsets.CtorOnly), bottom: 6L * k), child: new ListTile(title: new Text(w.Name), subtitle: new Text($"Semilla {w.Seed} · {_date(w.LastPlayed)}"), trailing: (w.Id == Worlds.Current.Id) ? (global::Worldloom.Interfaz.Widget)(new Text("Abierto")) : (global::Worldloom.Interfaz.Widget)(new FilledButton(default(FilledButton.CtorTonal), onPressed: () => { _open(w.Id); }, child: new Text("Jugar"))), onTap: () => { _open(w.Id); })));
                }
            }))),
            new SizedBox(height: 10.0),
            new FilledButton(onPressed: _startNew, child: new Text("Nuevo mundo")),
            new SizedBox(height: 8.0),
            new TextButton(onPressed: ((WorldsPanel)(object)Widget).OnBack, child: new Text("Volver")),
        }));
    }
}
