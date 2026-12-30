// Traducido de features/coop/presentation/coop_panels.dart.
#nullable disable
namespace Worldloom.Features.Coop.Presentation;
using Worlds = global::Worldloom.Features.Worlds.Presentation.Worlds;


/// <summary>
/// Pantalla de inicio sobre el mundo (`coop.md` §7): jugar solo, crear
/// sala o unirse con un código.
/// </summary>
public partial class CoopStartPanel : StatefulWidget
{
    /// <summary>Para `--foto-dev`: abre directo en la lista de mundos.</summary>
    public static bool OpenWorlds = false;
    public readonly CoopController Coop;
    /// <summary>Se cierra (jugar solo, o ya entró a una sala).</summary>
    public readonly System.Action OnClose;

    public CoopStartPanel(CoopController coop, System.Action onClose, Key key = null) : base(key: key)
    {
        this.Coop = coop;
        this.OnClose = onClose;
    }

    public override State<CoopStartPanel> CreateState()
    {
        return new CoopStartPanelState();
    }
}

public partial class CoopStartPanelState : State<CoopStartPanel>
{
    private TextEditingController _nameLate;
    private bool _nameLateSet;
    public TextEditingController _name
    {
        get
        {
            if (!_nameLateSet) { _nameLate = new TextEditingController(text: ((CoopStartPanel)(object)Widget).Coop.Name); _nameLateSet = true; }
            return _nameLate;
        }
        set { _nameLate = value; _nameLateSet = true; }
    }
    public readonly TextEditingController _code = new TextEditingController();
    /// <summary>La lista de mundos en vez del inicio (`mundos.md` §5).</summary>
    private bool _worldsLate;
    private bool _worldsLateSet;
    public bool _worlds
    {
        get
        {
            if (!_worldsLateSet) { _worldsLate = CoopStartPanel.OpenWorlds; _worldsLateSet = true; }
            return _worldsLate;
        }
        set { _worldsLate = value; _worldsLateSet = true; }
    }

    public override void Dispose()
    {
        _name.Dispose();
        _code.Dispose();
        base.Dispose();
    }

    public async Task _run(System.Func<Task> action)
    {
        ((CoopStartPanel)(object)Widget).Coop.Name = _name.Text;
        await action();
        if (Mounted && ((CoopStartPanel)(object)Widget).Coop.InRoom)
        {
            ((CoopStartPanel)(object)Widget).OnClose();
        }
    }

    public override global::Worldloom.Interfaz.Widget Build(BuildContext context)
    {
        bool online = CoopController.Online;
        return new ValueListenableBuilder<(string Busy, string Code, bool IsHost, string Notice, long? Ping, DartList<(string Name, long? Ping)> Players)>(valueListenable: ((CoopStartPanel)(object)Widget).Coop.View, builder: (BuildContext context2, (string Busy, string Code, bool IsHost, string Notice, long? Ping, DartList<(string Name, long? Ping)> Players) v, global::Worldloom.Interfaz.Widget _1) =>
        {
            bool busy = v.Busy is not null;
            // Panel modal de papel (`ui.md` R10) con el tema de papel para
            // los campos y botones.
            double k = UiScale.Of(context2);
            return new Center(child: new UiEnter(child: new UiPaperTheme(child: new Builder(builder: (BuildContext context3) =>
            {
                var theme = Theme.Of(context3);
                return new Container(constraints: new BoxConstraints(maxWidth: 420L * k), decoration: new BoxDecoration(color: UiColors.PaperSolid, borderRadius: new BorderRadius(default(BorderRadius.CtorCircular), UiRadius.Lg * k), border: Border.All(color: UiColors.InkSoft, width: 1.6 * k), boxShadow: UiShadows.Card(k)), child: new Padding(padding: new EdgeInsets(default(EdgeInsets.CtorAll), UiSpace.Xl * k), child: _worlds ? (global::Worldloom.Interfaz.Widget)(new WorldsPanel(onBack: () => { SetState(() => { _worlds = false; }); })) : (global::Worldloom.Interfaz.Widget)(new Column(mainAxisSize: MainAxisSize.Min, crossAxisAlignment: CrossAxisAlignment.Stretch, children: D.Build(new DartList<global::Worldloom.Interfaz.Widget>(), l1_ =>
                {
                    l1_.Add(new Text("Worldloom", textAlign: TextAlign.Center, style: UiText.Title(k).CopyWith(fontSize: 34L * k)));
                    l1_.Add(new SizedBox(height: 16.0));
                    l1_.Add(new TextField(controller: _name, enabled: !busy, maxLength: 20L, decoration: new InputDecoration(labelText: "Tu nombre", counterText: ""), onSubmitted: (string t) => { ((CoopStartPanel)(object)Widget).Coop.Name = t; }));
                    l1_.Add(new SizedBox(height: 16.0));
                    l1_.Add(new FilledButton(onPressed: busy ? (System.Action)(null) : (System.Action)(() =>
                    {
                        ((CoopStartPanel)(object)Widget).Coop.Name = _name.Text;
                        ((CoopStartPanel)(object)Widget).OnClose();
                    }), child: new Text($"Continuar · {Worlds.Current.Name}")));
                    l1_.Add(new SizedBox(height: 8.0));
                    l1_.Add(new OutlinedButton(onPressed: busy ? (System.Action)(null) : (System.Action)(() => { SetState(() => { _worlds = true; }); }), child: new Text("Mundos")));
                    l1_.Add(new SizedBox(height: 8.0));
                    l1_.Add(new FilledButton(default(FilledButton.CtorTonal), onPressed: busy ? (System.Action)(null) : (System.Action)(() => { _run(((CoopStartPanel)(object)Widget).Coop.CreateRoom); }), child: new Text("Crear sala")));
                    l1_.Add(new SizedBox(height: 8.0));
                    l1_.Add(new Row(children: D.Build(new DartList<global::Worldloom.Interfaz.Widget>(), l2_ =>
                    {
                        if (online)
                        {
                            l2_.Add(new Expanded(child: new TextField(controller: _code, enabled: !busy, textCapitalization: TextCapitalization.Characters, decoration: new InputDecoration(labelText: "Código de la sala"), onSubmitted: (string _1) => { _run(() => ((CoopStartPanel)(object)Widget).Coop.JoinRoom(_code.Text)); })));
                        }
                        if (online)
                        {
                            l2_.Add(new SizedBox(width: 8.0));
                        }
                        l2_.Add(new Expanded(flex: online ? 0L : 1L, child: new OutlinedButton(onPressed: busy ? (System.Action)(null) : (System.Action)(() => { _run(() => ((CoopStartPanel)(object)Widget).Coop.JoinRoom(_code.Text)); }), child: new Text(online ? "Unirse" : "Unirse a la sala local"))));
                    })));
                    if (!online)
                    {
                        l1_.AddAll(DartList<global::Worldloom.Interfaz.Widget>.Of(new global::Worldloom.Interfaz.Widget[]
                        {
                            new SizedBox(height: 8.0),
                            new Text(("Sala local: para probar con dos copias del juego " + "en esta PC (el coop por internet se activa con el " + "proyecto de Firebase)."), style: theme.TextTheme.BodySmall),
                        }));
                    }
                    if (v.Busy is not null)
                    {
                        l1_.AddAll(DartList<global::Worldloom.Interfaz.Widget>.Of(new global::Worldloom.Interfaz.Widget[]
                        {
                            new SizedBox(height: 12.0),
                            new Row(children: DartList<global::Worldloom.Interfaz.Widget>.Of(new global::Worldloom.Interfaz.Widget[]
                            {
                                new SizedBox(width: 16.0, height: 16.0, child: new CircularProgressIndicator(strokeWidth: 2.0)),
                                new SizedBox(width: 10.0),
                                new Expanded(child: new Text(v.Busy, style: theme.TextTheme.BodySmall)),
                            })),
                        }));
                    }
                    if (v.Notice is not null)
                    {
                        l1_.AddAll(DartList<global::Worldloom.Interfaz.Widget>.Of(new global::Worldloom.Interfaz.Widget[]
                        {
                            new SizedBox(height: 12.0),
                            new Text(v.Notice, style: UiText.Detail(k, color: UiColors.Ember)),
                        }));
                    }
                })))));
            }))));
        });
    }
}

/// <summary>
/// La sala, con el mouse suelto (Esc): código para copiar, jugadores con
/// su ping y salir. Fuera de una sala, un botón para abrir el inicio.
/// </summary>
public partial class CoopRoomPanel : StatelessWidget
{
    public readonly CoopController Coop;
    public readonly System.Action OnOpenStart;

    public CoopRoomPanel(CoopController coop, System.Action onOpenStart, Key key = null) : base(key: key)
    {
        this.Coop = coop;
        this.OnOpenStart = onOpenStart;
    }

    public override Widget Build(BuildContext context)
    {
        double k = UiScale.Of(context);
        var small = UiText.Detail(k);
        // Tarjeta de papel en la columna de arriba a la derecha (zona C).
        return new ValueListenableBuilder<(string Busy, string Code, bool IsHost, string Notice, long? Ping, DartList<(string Name, long? Ping)> Players)>(valueListenable: Coop.View, builder: (BuildContext context2, (string Busy, string Code, bool IsHost, string Notice, long? Ping, DartList<(string Name, long? Ping)> Players) v, Widget _1) =>
        {
            var code = v.Code;
            return new UiPaperTheme(child: new UiCard(padding: new EdgeInsets(default(EdgeInsets.CtorAll), UiSpace.Md * k), child: new Column(crossAxisAlignment: CrossAxisAlignment.Start, mainAxisSize: MainAxisSize.Min, children: (code is null) ? D.Build(new DartList<Widget>(), l3_ =>
            {
                l3_.Add(new TextButton(onPressed: OnOpenStart, child: new Text("Jugar con amigos")));
                if (v.Notice is not null)
                {
                    l3_.Add(new SizedBox(width: 260L * k, child: new Text(v.Notice, style: UiText.Detail(k, color: UiColors.Ember))));
                }
            }) : D.Build(new DartList<Widget>(), l4_ =>
            {
                l4_.Add(new Row(mainAxisSize: MainAxisSize.Min, children: DartList<Widget>.Of(new Widget[]
                {
                    new Text("Sala ", style: small),
                    new SelectableText(code, style: UiText.Subtitle(k).CopyWith(letterSpacing: 3.0)),
                    new SizedBox(width: 6.0),
                    new IconButton(tooltip: "Copiar código", icon: new Icon(Icons.Copy, size: 16.0), onPressed: () => { Clipboard.SetData(new ClipboardData(text: code)); }),
                })));
                l4_.Add(new Text(($"{(v.IsHost ? "Eres el anfitrión" : "Invitado")}" + $"{((v.Ping is null) ? "" : $" · ping {D.S(v.Ping)} ms")}"), style: small));
                l4_.Add(new SizedBox(height: UiSpace.Xs * k));
                if (v.Players.IsEmpty)
                {
                    l4_.Add(new Text("Esperando a los demás…", style: small));
                }
                foreach ((string Name, long? Ping) p in v.Players)
                {
                    l4_.Add(new Text(($"{p.Name}" + $"{((v.IsHost && (p.Ping is not null)) ? $" · {D.S(p.Ping)} ms" : "")}"), style: UiText.Body(k)));
                }
                l4_.Add(new SizedBox(height: UiSpace.Xs * k));
                l4_.Add(new TextButton(onPressed: () => Coop.Leave(), child: new Text("Salir de la sala")));
            }))));
        });
    }
}
