// Traducido de features/coop/presentation/coop_controller.dart.
#nullable disable
namespace Worldloom.Features.Coop.Presentation;


/// <summary>
/// Une la sala de coop con el juego (`coop.md`): manda nuestro estado,
/// dibuja a los demás, sincroniza la hora y el planeta.
/// </summary>
public partial class CoopController
{
    /// <summary>`--sala-local`: usa la sala local aunque haya Firebase.</summary>
    public static bool ForceLocal = false;
    /// <summary>
    /// `--jugador N`: otro nombre y otro archivo de preferencias, para abrir
    /// dos copias en la misma PC.
    /// </summary>
    public static long Profile = 1;
    /// <summary>`--crear-sala` y `--unirse CÓDIGO`: entra sin pasar por el inicio.</summary>
    public static bool AutoCreate = false;
    public static string AutoJoin;
    public static readonly string _lentNotice = ("Este mundo es de tu amigo: lo que cambies ya no " + "se guarda. El tuyo está intacto; vuelve a entrar para seguirlo.");
    public static readonly object _keep = new object();
    public readonly WorldGame Game;
    public readonly ValueNotifier<(string Busy, string Code, bool IsHost, string Notice, long? Ping, DartList<(string Name, long? Ping)> Players)> View = new ValueNotifier<(string Busy, string Code, bool IsHost, string Notice, long? Ping, DartList<(string Name, long? Ping)> Players)>((Busy: (string)(null), Code: (string)(null), IsHost: false, Notice: (string)(null), Ping: (long?)(null), Players: new DartList<(string Name, long? Ping)>()));
    /// <summary>Los demás en el radar (`coop.md` §6.1); vacío fuera de una sala.</summary>
    public readonly ValueNotifier<DartList<(double Distance, bool Edge, long Height, long Id, string Name, double X, double Y)>> Radar = new ValueNotifier<DartList<(double Distance, bool Edge, long Height, long Id, string Name, double X, double Y)>>(new DartList<(double Distance, bool Edge, long Height, long Id, string Name, double X, double Y)>());
    public double _lastRadar = 0.0;
    public CoopSession _session;
    /// <summary>De quién es el mundo cargado: el de un amigo no se guarda (§9).</summary>
    public readonly WorldGate Gate = new WorldGate();
    public readonly DartMap<long, RemoteAvatar> _avatars = new DartMap<long, RemoteAvatar>();
    public readonly DartStopwatch _clock = D.Also(new DartStopwatch(), o1_ => { o1_.Start(); });
    public double _lastViewUpdate = 0.0;
    public string _name = "Viajero";
    /// <summary>Mensajes de juego de la sala (carreras); se conecta al entrar.</summary>
    public System.Action<long, DartMap<string, object>> OnGame;

    public CoopController(WorldGame game)
    {
        this.Game = game;
        _name = _loadName();
        Game.OnFrame = _frame;
        Game.OnBirdChanged = (long seed) => { if (_session is { } t2_) t2_.SetBird(seed); };
        Game.NameTags = _tags;
        // Los demás también apartan las nubes (`clouds.md` §4.1).
        Game.CloudMovers = () => D.Build(new DartList<(object Id, Vector3 Position, double Size)>(), l3_ =>
        {
            foreach (var e in ((_session is { } t4_ ? t4_.Players : default(DartMap<long, RemotePlayer>)) ?? new DartMap<long, RemotePlayer>()).Entries)
            {
                if (((RemotePlayer)(object)e.Value).HasState)
                {
                    l3_.AddAll(WorldGame.CloudMoversOf(D.L(e.Key), ((RemotePlayer)(object)e.Value).View));
                }
            }
        });
    }

    /// <summary>Si las salas son por internet (si no, la sala local de prueba).</summary>
    public static bool Online
    {
        get => FirebaseConfig.IsConfigured && (!ForceLocal);
    }

    /// <summary>Los amigos que se ven ahora, por su número en la sala.</summary>
    public IEnumerable<(long, RemoteAvatar)> Friends
    {
        get => _avatars.Entries.Map((DartMapEntry<long, RemoteAvatar> e) => (D.L(e.Key), ((RemoteAvatar)(object)e.Value)));
    }

    public string Name
    {
        get => _name;
        set
        {
            var v = DartString.Trim(@value);
            _name = DartString.IsEmpty(v) ? "Viajero" : ((DartString.Length(v) > 20) ? DartString.Substring(v, 0L, 20L) : v);
            _saveName();
        }
    }

    public bool InRoom
    {
        get => _session is not null;
    }

    /// <summary>La sala actual (para las carreras).</summary>
    public CoopSession Session
    {
        get => _session;
    }

    public CoopTransport _transport()
    {
        return Online ? (CoopTransport)(new WebRtcTransport(signaling: new FirestoreRestSignaling(projectId: FirebaseConfig.ProjectId, apiKey: FirebaseConfig.ApiKey))) : (CoopTransport)(new LocalUdpTransport());
    }

    // ── Crear, unirse, salir ──────────────────────────────────────────
    public async Task CreateRoom()
    {
        if (InRoom || ((((string Busy, string Code, bool IsHost, string Notice, long? Ping, DartList<(string Name, long? Ping)> Players))(object)View.Value).Busy is not null))
        {
            return;
        }
        _set(busy: "Creando la sala…", notice: null);
        try
        {
            var s = await CoopSession.Host(_transport(), name: _name, birdSeed: Game.BirdSeed, planetSeed: Game.Config.Seed, worldTime: () => Game.WorldTime);
            _attach(s);
        }
        catch (CoopException e)
        {
            _set(busy: null, notice: e.Message);
        }
        catch (System.Exception e)
        {
            _set(busy: null, notice: $"No se pudo crear la sala: {D.S(e)}");
        }
    }

    public async Task JoinRoom(string code)
    {
        if (InRoom || ((((string Busy, string Code, bool IsHost, string Notice, long? Ping, DartList<(string Name, long? Ping)> Players))(object)View.Value).Busy is not null))
        {
            return;
        }
        string clean = Online ? CoopSession.NormalizeCode(code) : LocalUdpTransport.Code;
        if (Online && (DartString.Length(clean) != 5))
        {
            _set(notice: "El código de la sala tiene 5 letras.");
            return;
        }
        _set(busy: $"Entrando a la sala {clean}…", notice: null);
        long? seedBefore = (Game.Config is { } t5_ ? ((long?)t5_.Seed) : default(long?));
        void undo()
        {
            if ((_session is null) && ((Game.Config is { } t6_ ? ((long?)t6_.Seed) : default(long?)) == seedBefore))
            {
                Gate.Cancel();
            }
        }
        try
        {
            var s = await CoopSession.Join(_transport(), clean, name: _name, birdSeed: Game.BirdSeed);
            // Lo propio se guarda ahora y desde aquí no se escribe más.
            Gate.EnterAsGuest(s.PlanetSeed);
            // El planeta de la sala (la semilla del anfitrión).
            if ((Game.Config.Seed != s.PlanetSeed) || (PlanetCodex.Active.Mode != s.CodexMode))
            {
                _set(busy: "Cargando el planeta de la sala…");
                Game.NextCodexMode = s.CodexMode;
                await Game.LoadPlanet(Game.Config.CopyWith(seed: s.PlanetSeed));
            }
            // Cada uno aparece al lado del anterior y con su propia ave.
            Game.SpawnSlot = s.LocalId;
            Game.Respawn();
            Game.SetBird(WorldGame.PreferredBird ?? (s.PlanetSeed * 31 + 1 + 7 * s.LocalId));
            var sync = new WorldClockSync();
            double? time = s.WelcomeTime;
            if (time is not null)
            {
                Game.SetWorldTime(time.Value);
                sync.Receive(time.Value);
            }
            Game.ClockSync = sync;
            s.OnClock = sync.Receive;
            _attach(s);
        }
        catch (CoopException e)
        {
            undo();
            _set(busy: null, notice: e.Message);
        }
        catch (System.Exception e)
        {
            undo();
            _set(busy: null, notice: $"No se pudo entrar a la sala: {D.S(e)}");
        }
    }

    public void _attach(CoopSession s)
    {
        _session = s;
        // El ave que ya tenemos (al entrar se cambia según el lugar).
        s.SetBird(Game.BirdSeed);
        var o7_ = s;
        o7_.OnGame = ((long from, DartMap<string, object> data) => { if (OnGame is { } t8_) t8_(from, data); });
        o7_.OnChange = _publish;
        o7_.OnClosed = (string reason) =>
        {
            _detach();
            _set(notice: Gate.IsGuestWorld((Game.Config is { } t9_ ? ((long?)t9_.Seed) : default(long?))) ? $"{reason}. {_lentNotice}" : $"{reason}. Sigues jugando solo en el mismo mundo.");
        };
        _set(busy: null);
        _publish();
    }

    public async Task Leave()
    {
        var s = _session;
        if (s is null)
        {
            return;
        }
        _detach();
        await s.Leave();
        _set(notice: Gate.IsGuestWorld((Game.Config is { } t10_ ? ((long?)t10_.Seed) : default(long?))) ? (string)(_lentNotice) : (string)(null));
    }

    public void _detach()
    {
        _session = null;
        Game.ClockSync = null;
        foreach (var a in _avatars.Values)
        {
            a.Leaving = true;
        }
        _publish();
    }

    // ── Cada cuadro ───────────────────────────────────────────────────
    public void _frame(double dt)
    {
        double now = _clock.ElapsedMicroseconds / 1e6;
        var s = _session;
        if (s is not null)
        {
            s.Update(now, dt, Game.LocalState);
            foreach (var p in s.Players.Values)
            {
                _avatars.PutIfAbsent(p.Id, () => new RemoteAvatar(Game.Scene, p));
            }
            foreach (var e in _avatars.Entries)
            {
                if (!s.Players.ContainsKey(D.L(e.Key)))
                {
                    ((RemoteAvatar)(object)e.Value).Leaving = true;
                }
            }
        }
        var camera = Game.CameraPosition;
        DartList<long> gone = new DartList<long>();
        foreach (var e in _avatars.Entries)
        {
            var p = (s is { } t11_ ? t11_.Players[D.L(e.Key)] : default(RemotePlayer));
            if (p is not null)
            {
                ((RemoteAvatar)(object)e.Value).Update(p, camera, dt);
            }
            else
            {
                ((RemoteAvatar)(object)e.Value).Leaving = true;
                // Sin datos: solo se encoge en el lugar.
                ((RemoteAvatar)(object)e.Value).Shrink(dt);
            }
            if (((RemoteAvatar)(object)e.Value).Gone)
            {
                gone.Add(D.L(e.Key));
            }
        }
        foreach (long id in gone)
        {
            _avatars.Remove(id).Dispose();
        }
        if (now - _lastRadar > 0.1)
        {
            _lastRadar = now;
            _updateRadar(s);
        }
        // El ping cambia seguido: el panel se refresca 2 veces por segundo.
        if ((s is not null) && now - _lastViewUpdate > 0.5)
        {
            _lastViewUpdate = now;
            _publish();
        }
    }

    public void _updateRadar(CoopSession s)
    {
        if (s is null)
        {
            if (((DartList<(double Distance, bool Edge, long Height, long Id, string Name, double X, double Y)>)(object)Radar.Value).IsNotEmpty)
            {
                Radar.Value = new DartList<(double Distance, bool Edge, long Height, long Id, string Name, double X, double Y)>();
            }
            return;
        }
        Radar.Value = global::Worldloom.Features.Coop.Domain.Radar.Blips(me: Game.LocalState.Active.Position, heading: Game.CameraHeading, others: D.Build(new DartList<(Vector3 At, long Id, string Name)>(), l12_ =>
        {
            foreach (var p in s.Players.Values)
            {
                if (p.HasState)
                {
                    l12_.Add((At: p.View.Active.Position, Id: p.Id, Name: p.Name));
                }
            }
        }));
    }

    public DartList<(Vector3 At, double Far, string Name)> _tags()
    {
        var s = _session;
        if (s is null)
        {
            return new DartList<(Vector3 At, double Far, string Name)>();
        }
        var camera = Game.CameraPosition;
        return D.Build(new DartList<(Vector3 At, double Far, string Name)>(), l13_ =>
        {
            foreach (var p in s.Players.Values)
            {
                if (p.HasState)
                {
                    l13_.Add((At: p.View.Rider.Position + (p.View.Rider.Up * 0.25), Far: D.Clamp((double)((p.View.Rider.Position.DistanceTo(camera) - 20L) / 300L), 0.0, 1.0), Name: p.Name));
                }
            }
        });
    }

    // ── Panel ─────────────────────────────────────────────────────────
    public void _publish()
    {
        var s = _session;
        (string Busy, string Code, bool IsHost, string Notice, long? Ping, DartList<(string Name, long? Ping)> Players) v = (((string Busy, string Code, bool IsHost, string Notice, long? Ping, DartList<(string Name, long? Ping)> Players))(object)View.Value);
        View.Value = (Busy: v.Busy, Code: (s is { } t14_ ? t14_.Code : default(string)), IsHost: (s is { } t15_ ? ((bool?)t15_.IsHost) : default(bool?)) ?? false, Notice: v.Notice, Ping: (s is { } t19_ && t19_.HostPingMs is { } t18_ ? D.Round(t18_) : default(long?)), Players: D.Build(new DartList<(string Name, long? Ping)>(), l16_ =>
        {
            if (s is not null)
            {
                foreach (var p in s.Players.Values)
                {
                    l16_.Add((Name: p.Name, Ping: ((s.IsHost ? p.PingMs : s.HostPingMs) is { } t17_ ? D.Round(t17_) : default(long?))));
                }
            }
        }));
    }

    public void _set(object busy = null, object notice = null)
    {
        busy ??= _keep;
        notice ??= _keep;
        (string Busy, string Code, bool IsHost, string Notice, long? Ping, DartList<(string Name, long? Ping)> Players) v = (((string Busy, string Code, bool IsHost, string Notice, long? Ping, DartList<(string Name, long? Ping)> Players))(object)View.Value);
        View.Value = (Busy: D.Identical(busy, _keep) ? v.Busy : (string)busy, Code: v.Code, IsHost: v.IsHost, Notice: D.Identical(notice, _keep) ? v.Notice : (string)notice, Ping: v.Ping, Players: v.Players);
    }

    /// <summary>Al cerrar el juego: avisar y cerrar la sala.</summary>
    public async Task Dispose()
    {
        await Leave();
        var o20_ = Game;
        o20_.OnFrame = null;
        o20_.OnBirdChanged = null;
        o20_.NameTags = null;
        o20_.CloudMovers = null;
    }

    // ── Nombre guardado ───────────────────────────────────────────────
    public static DartFile _file
    {
        get
        {
            var @base = DartPlatform.Environment["APPDATA"];
            if (@base is null)
            {
                return null;
            }
            string suffix = (Profile == 1) ? "" : $"{Profile}";
            return new DartFile(($"{@base}{DartPlatform.PathSeparator}alas_del_reino" + $"{DartPlatform.PathSeparator}coop{suffix}.json"));
        }
    }

    public static string _loadName()
    {
        string fallback = (Profile == 1) ? "Viajero" : $"Viajero {Profile}";
        try
        {
            var f = _file;
            if ((f is null) || (!f.ExistsSync()))
            {
                return fallback;
            }
            var data = D.AsMap<string, object>(D.JsonDecode(f.ReadAsStringSync()));
            var n = data["nombre"];
            return ((n is string) && DartString.IsNotEmpty(DartString.Trim(((string)n)))) ? ((string)n) : fallback;
        }
        catch (System.Exception _)
        {
            return fallback;
        }
    }

    public void _saveName()
    {
        try
        {
            var f = _file;
            if (f is null)
            {
                return;
            }
            f.Parent.CreateSync(recursive: true);
            f.WriteAsStringSync(D.JsonEncode(new DartMap<string, string> { { "nombre", _name } }));
        }
        catch (System.Exception _)
        {
        }
    }
}
