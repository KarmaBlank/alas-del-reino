// Traducido de features/coop/presentation/coop_panels.dart.
#nullable disable
namespace Worldloom.Features.Coop.Presentation;
using Worlds = global::Worldloom.Features.Worlds.Presentation.Worlds;


/// <summary>
/// Crear una sala o unirse a una (`menu_principal.md` §5): desde el menú
/// principal y desde la pausa. El marco lo pone quien lo muestra.
/// </summary>
public partial class FriendsPanel : StatefulWidget
{
    public readonly CoopController Coop;
    /// <summary>Se cierra (ya entró a una sala).</summary>
    public readonly System.Action OnClose;

    public FriendsPanel(CoopController coop, System.Action onClose, Key key = null) : base(key: key)
    {
        this.Coop = coop;
        this.OnClose = onClose;
    }

    public override State<FriendsPanel> CreateState()
    {
        return new FriendsPanelState();
    }
}

public partial class FriendsPanelState : State<FriendsPanel>
{
    private TextEditingController _nameLate;
    private bool _nameLateSet;
    public TextEditingController _name
    {
        get
        {
            if (!_nameLateSet) { _nameLate = new TextEditingController(text: ((FriendsPanel)(object)Widget).Coop.Name); _nameLateSet = true; }
            return _nameLate;
        }
        set { _nameLate = value; _nameLateSet = true; }
    }
    public readonly TextEditingController _code = new TextEditingController();
    public override void Dispose()
    {
        _name.Dispose();
        _code.Dispose();
        base.Dispose();
    }

    public async Task _run(System.Func<Task> action)
    {
        ((FriendsPanel)(object)Widget).Coop.Name = _name.Text;
        await action();
        if (Mounted && ((FriendsPanel)(object)Widget).Coop.InRoom)
        {
            ((FriendsPanel)(object)Widget).OnClose();
        }
    }

    public override global::Worldloom.Interfaz.Widget Build(BuildContext context)
    {
        bool online = CoopController.Online;
        return new ValueListenableBuilder<(string Busy, string Code, bool IsHost, string Notice, long? Ping, DartList<(string Name, long? Ping)> Players)>(valueListenable: ((FriendsPanel)(object)Widget).Coop.View, builder: (BuildContext context2, (string Busy, string Code, bool IsHost, string Notice, long? Ping, DartList<(string Name, long? Ping)> Players) v, global::Worldloom.Interfaz.Widget _1) =>
        {
            bool busy = v.Busy is not null;
            double k = UiScale.Of(context2);
            return new Builder(builder: (BuildContext context3) =>
            {
                var theme = Theme.Of(context3);
                return new Column(mainAxisSize: MainAxisSize.Min, crossAxisAlignment: CrossAxisAlignment.Stretch, children: D.Build(new DartList<global::Worldloom.Interfaz.Widget>(), l1_ =>
                {
                    l1_.Add(new TextField(controller: _name, enabled: !busy, maxLength: 20L, decoration: new InputDecoration(labelText: "Tu nombre", counterText: ""), onSubmitted: (string t) => { ((FriendsPanel)(object)Widget).Coop.Name = t; }));
                    l1_.Add(new SizedBox(height: 16.0));
                    l1_.Add(new Text($"Creas la sala en «{Worlds.Current.Name}» y les pasas el código.", style: theme.TextTheme.BodySmall));
                    l1_.Add(new SizedBox(height: 8.0));
                    l1_.Add(new FilledButton(onPressed: busy ? (System.Action)(null) : (System.Action)(() => { _run(((FriendsPanel)(object)Widget).Coop.CreateRoom); }), child: new Text("Crear sala")));
                    l1_.Add(new SizedBox(height: 20.0));
                    l1_.Add(new Row(children: D.Build(new DartList<global::Worldloom.Interfaz.Widget>(), l2_ =>
                    {
                        if (online)
                        {
                            l2_.Add(new Expanded(child: new TextField(controller: _code, enabled: !busy, textCapitalization: TextCapitalization.Characters, decoration: new InputDecoration(labelText: "Código de la sala"), onSubmitted: (string _1) => { _run(() => ((FriendsPanel)(object)Widget).Coop.JoinRoom(_code.Text)); })));
                        }
                        if (online)
                        {
                            l2_.Add(new SizedBox(width: 8.0));
                        }
                        l2_.Add(new Expanded(flex: online ? 0L : 1L, child: new OutlinedButton(onPressed: busy ? (System.Action)(null) : (System.Action)(() => { _run(() => ((FriendsPanel)(object)Widget).Coop.JoinRoom(_code.Text)); }), child: new Text(online ? "Unirse" : "Unirse a la sala local"))));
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
                }));
            });
        });
    }
}

/// <summary>
/// La sala, con el mouse suelto (Esc): código para copiar, jugadores con
/// su ping y salir. Fuera de una sala, solo el aviso si lo hay: para jugar con
/// amigos están el menú principal y Esc (`textos_viejos.md`).
/// </summary>
public partial class CoopRoomPanel : StatelessWidget
{
    public readonly CoopController Coop;

    public CoopRoomPanel(CoopController coop, Key key = null) : base(key: key)
    {
        this.Coop = coop;
    }

    public override Widget Build(BuildContext context)
    {
        double k = UiScale.Of(context);
        var small = UiText.Detail(k);
        // Tarjeta de papel en la columna de arriba a la derecha (zona C).
        return new ValueListenableBuilder<(string Busy, string Code, bool IsHost, string Notice, long? Ping, DartList<(string Name, long? Ping)> Players)>(valueListenable: Coop.View, builder: (BuildContext context2, (string Busy, string Code, bool IsHost, string Notice, long? Ping, DartList<(string Name, long? Ping)> Players) v, Widget _1) =>
        {
            var code = v.Code;
            if (code is null && v.Notice is null) return new SizedBox(default(SizedBox.CtorShrink));
            return new UiPaperTheme(child: new UiCard(padding: new EdgeInsets(default(EdgeInsets.CtorAll), UiSpace.Md * k), child: new Column(crossAxisAlignment: CrossAxisAlignment.Start, mainAxisSize: MainAxisSize.Min, children: (code is null) ? D.Build(new DartList<Widget>(), l3_ =>
            {
                if (v.Notice is not null)
                {
                    l3_.Add(new SizedBox(width: 260L * k, child: new Text(v.Notice, style: UiText.Detail(k, color: UiColors.Ember))));
                }
                if (Worlds.Visiting is not null)
                {
                    l3_.Add(new TextButton(onPressed: () => { D.Unawaited(CoopController.GoHome()); }, child: new Text("Volver a mi mundo")));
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
                l4_.Add(new TextButton(onPressed: () => Coop.LeaveRoom(), child: new Text("Salir de la sala")));
            }))));
        });
    }
}
