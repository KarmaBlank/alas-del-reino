// Traducido de features/coop/domain/coop_session.dart.
#nullable disable
namespace Worldloom.Features.Coop.Domain;


/// <summary>
/// Una sala de coop (`coop.md`): cada uno simula a su jugador y manda su
/// estado; el anfitrión reenvía a los demás y es dueño de la hora del
/// mundo.
///
/// Topología en estrella: los invitados solo hablan con el anfitrión. El
/// anfitrión es el jugador 0; los invitados, 1, 2 y 3.
///
/// El reloj [now] (segundos, monótono) lo pone quien la usa: así las
/// pruebas avanzan el tiempo a mano.
/// </summary>
public partial class CoopSession
{
    public const double StateInterval = 0.05;
    public const double ClockInterval = 10.0;
    public const double PingInterval = 2.0;
    public readonly bool IsHost;
    public readonly string Code;
    public readonly string LocalName;
    public readonly CoopTransport _transport;
    public long _birdSeed;
    /// <summary>Nuestro número en la sala.</summary>
    public long LocalId = 0;
    /// <summary>Semilla del planeta de la sala (la del anfitrión).</summary>
    public long PlanetSeed = 0;
    /// <summary>El terreno del mundo del anfitrión (`worldgen.md` §22.5).</summary>
    public long Terrain = 1;
    /// <summary>
    /// El modo del Códice de la sala (el del anfitrión,
    /// `fauna_por_planeta.md` §6): con la semilla, el mismo Códice en todos.
    /// </summary>
    public global::Worldloom.Features.Creatures.Domain.CodexMode CodexMode = global::Worldloom.Features.Creatures.Domain.CodexMode.Planet;
    /// <summary>
    /// El identificador del mundo del anfitrión (`coop.md` §9.2): el invitado
    /// guarda lo suyo por este. Siempre con la forma válida.
    /// </summary>
    public string WorldId;
    /// <summary>Los demás jugadores, por id.</summary>
    public readonly DartMap<long, RemotePlayer> Players = new DartMap<long, RemotePlayer>();
    /// <summary>Cambió la lista de jugadores o un nombre, ave o ping (para el HUD).</summary>
    public System.Action OnChange;
    /// <summary>Invitado: la hora del mundo del anfitrión (segundos del ciclo).</summary>
    public System.Action<double> OnClock;
    /// <summary>Invitado: se cerró la sala (el anfitrión se fue o se cortó).</summary>
    public System.Action<string> OnClosed;
    /// <summary>
    /// Llegó un mensaje de juego (carreras, `coop_loop.md` §3) del jugador
    /// [from]. Lo que mandamos nosotros no vuelve.
    /// </summary>
    public System.Action<long, DartMap<string, object>> OnGame;
    /// <summary>Anfitrión: la hora del mundo para mandar.</summary>
    public System.Func<double> WorldTime;
    /// <summary>Invitado: la hora del mundo que vino en la bienvenida.</summary>
    public double? WelcomeTime;
    /// <summary>Ida y vuelta con el anfitrión (invitado), en ms.</summary>
    public double? HostPingMs;
    // Anfitrión: conexión por jugador. Invitado: solo la del anfitrión.
    public readonly DartMap<long, CoopLink> _links = new DartMap<long, CoopLink>();
    public CoopLink _host;
    public readonly DartList<DartStreamSubscription> _subs = new DartList<DartStreamSubscription>();
    public double _now = 0.0;
    public double _lastState = DartDouble.NegativeInfinity;
    public double _lastClock = DartDouble.NegativeInfinity;
    public double _lastPing = DartDouble.NegativeInfinity;
    public long _seq = 0;
    public readonly DartMap<long, double> _pingSent = new DartMap<long, double>();
    public long _pingCount = 0;
    public bool _closed = false;

    public struct CtorPrivate { }
    public CoopSession(CtorPrivate _, bool isHost, string code, string localName, long birdSeed, CoopTransport transport)
    {
        this.IsHost = isHost;
        this.Code = code;
        this.LocalName = localName;
        this._birdSeed = birdSeed;
        this._transport = transport;
    }

    /// <summary>Si la sala ya se cerró (para quien todavía está cargando).</summary>
    public bool Closed
    {
        get => _closed;
    }

    /// <summary>Abre una sala con el planeta [planetSeed] del mundo [worldId].</summary>
    public static async Task<CoopSession> Host(CoopTransport transport, string name, long birdSeed, long planetSeed, System.Func<double> worldTime, string worldId, long terrain = 1)
    {
        CoopSession session = default;
        var code = await transport.Host((CoopLink link) => { session._accept(link); });
        var o1_ = new CoopSession(default(CoopSession.CtorPrivate), isHost: true, code: code, localName: name, birdSeed: birdSeed, transport: transport);
        o1_.PlanetSeed = planetSeed;
        o1_.Terrain = terrain;
        o1_.WorldId = worldId;
        o1_.WorldTime = worldTime;
        session = o1_;
        return session;
    }

    /// <summary>Se une a la sala [code]. Lanza [CoopException] con el motivo.</summary>
    public static async Task<CoopSession> Join(CoopTransport transport, string code, string name, long birdSeed, DartDuration timeout = null)
    {
        timeout ??= new DartDuration(seconds: 10L);
        var clean = NormalizeCode(code);
        var link = await transport.Join(clean);
        var session = new CoopSession(default(CoopSession.CtorPrivate), isHost: false, code: clean, localName: name, birdSeed: birdSeed, transport: transport);
        session._host = link;
        var welcome = new DartCompleter<object>();
        var o2_ = session._subs;
        o2_.Add(link.Events.Listen((string text) =>
        {
            var m = _decode(text);
            if (m is null)
            {
                return;
            }
            if (!welcome.IsCompleted)
            {
                if (D.Eq(m["t"], "rechazo"))
                {
                    welcome.CompleteError(new CoopException($"{D.S(m["motivo"])}"));
                    return;
                }
                if (D.Eq(m["t"], "bienvenido"))
                {
                    session._welcome(m);
                    welcome.Complete();
                }
                return;
            }
            session._fromHost(m);
        }));
        o2_.Add(link.States.Listen(session._stateFromHost));
        D.Unawaited(link.Closed.Then((object _1) =>
        {
            if (!welcome.IsCompleted)
            {
                welcome.CompleteError(new CoopException("El anfitrión cortó la conexión."));
            }
            session._lost("El anfitrión cerró la sala");
        }));
        link.SendEvent(D.JsonEncode(new DartMap<string, object>
        {
            { "t", "hola" },
            { "v", CoopSessionLib.WireVersion },
            { "juego", AppVersionLib.AppVersion },
            { "nombre", name },
            { "ave", birdSeed },
        }));
        try
        {
            await welcome.Future.Timeout(timeout);
        }
        catch (DartTimeoutException)
        {
            await session.Leave();
            throw new CoopException("La sala no respondió. Prueba de nuevo.");
        }
        catch (CoopException)
        {
            await session.Leave();
            throw;
        }
        if (session.WorldId is null)
        {
            // Sin saber qué mundo es, lo del invitado se perdería o se
            // mezclaría con el de otro amigo (`coop.md` §9.2).
            await session.Leave();
            throw new CoopException(CoopSessionLib.NoWorldId);
        }
        return session;
    }

    /// <summary>El código como lo escribe la gente: minúsculas y espacios valen.</summary>
    public static string NormalizeCode(string code)
    {
        return DartString.ToUpperCase(DartString.ReplaceAll(code, new DartRegExp("\\s"), ""));
    }

    /// <summary>
    /// Manda nuestro estado (20 por segundo), la hora y el ping, y calcula
    /// lo que se dibuja de los demás. [now] en segundos.
    /// </summary>
    public void Update(double now, double dt, RideState local)
    {
        if (_closed)
        {
            return;
        }
        _now = now;
        if (now - _lastState >= StateInterval)
        {
            _lastState = now;
            byte[] bytes = PlayerSnapshot.Encode(playerId: LocalId, seq: _seq++, time: now, s: local);
            foreach (var l in _directLinks)
            {
                l.SendState(bytes);
            }
        }
        if (IsHost && now - _lastClock >= ClockInterval)
        {
            _lastClock = now;
            double? time = (WorldTime is { } t3_ ? t3_() : default(double?));
            if (time is not null)
            {
                _broadcast(new DartMap<string, object> { { "t", "hora" }, { "tiempo", time.Value } });
            }
        }
        if (now - _lastPing >= PingInterval)
        {
            _lastPing = now;
            long n = _pingCount++;
            _pingSent[n] = now;
            _pingSent.RemoveWhere((long k, double _1) => k < n - 10);
            foreach (var l in _directLinks)
            {
                l.SendEvent(D.JsonEncode(new DartMap<string, object> { { "t", "ping" }, { "n", n } }));
            }
        }
        foreach (var p in Players.Values)
        {
            p.Update(now, dt);
        }
    }

    /// <summary>Cambiamos de ave: los demás la ven al tiro.</summary>
    public void SetBird(long seed)
    {
        if (seed == _birdSeed)
        {
            return;
        }
        _birdSeed = seed;
        _broadcast(new DartMap<string, object> { { "t", "ave" }, { "id", LocalId }, { "ave", seed } });
    }

    /// <summary>
    /// Manda un mensaje de juego a todos los de la sala (el anfitrión lo
    /// reenvía a los demás invitados).
    /// </summary>
    public void SendGame(DartMap<string, object> data)
    {
        _broadcast(new DartMap<string, object> { { "t", "juego" }, { "id", LocalId }, { "d", data } });
    }

    /// <summary>El ping con [id] en ms (invitado: siempre con el anfitrión).</summary>
    public double? PingTo(long id)
    {
        return IsHost ? (Players[id] is { } t4_ ? t4_.PingMs : default(double?)) : HostPingMs;
    }

    /// <summary>Salir de la sala (el anfitrión la cierra).</summary>
    public async Task Leave()
    {
        if (_closed)
        {
            return;
        }
        _closed = true;
        _broadcast(new DartMap<string, object> { { "t", "adios" }, { "id", LocalId } });
        foreach (var s in _subs)
        {
            await s.Cancel();
        }
        _subs.Clear();
        foreach (var l in D.Build(new DartList<CoopLink>(), l5_ =>
        {
            l5_.AddAll(_links.Values);
            if (_host is { } t6_) l5_.Add(t6_);
        }))
        {
            await l.Close();
        }
        _links.Clear();
        await _transport.Close();
    }

    public IEnumerable<CoopLink> _directLinks
    {
        get => IsHost ? (IEnumerable<CoopLink>)(_links.Values) : (IEnumerable<CoopLink>)(D.Build(new DartList<CoopLink>(), l7_ =>
        {
            if (_host is { } t8_) l7_.Add(t8_);
        }));
    }

    // ── Anfitrión ─────────────────────────────────────────────────────
    public void _accept(CoopLink link)
    {
        long? id = default;
        DartStreamSubscription events = default;
        DartStreamSubscription states = default;
        events = link.Events.Listen((string text) =>
        {
            var m = _decode(text);
            if (m is null)
            {
                return;
            }
            if (id is null)
            {
                if (!D.Eq(m["t"], "hola"))
                {
                    return;
                }
                id = _hello(link, m);
                if (id is null)
                {
                    D.Unawaited(DartFuture.Delayed(new DartDuration(milliseconds: 300L), link.Close));
                }
                return;
            }
            _fromGuest(id.Value, link, m);
        });
        states = link.States.Listen((byte[] bytes) =>
        {
            long? from = id;
            if ((from is null) || (PlayerSnapshot.PlayerOf(bytes) is null))
            {
                return;
            }
            PlayerSnapshot.SetPlayer(bytes, from.Value);
            if (Players[from.Value] is { } t9_) t9_.Receive(bytes, _now);
            foreach (var e in _links.Entries)
            {
                if (D.L(e.Key) != from.Value)
                {
                    ((CoopLink)(object)e.Value).SendState(bytes);
                }
            }
        });
        var o10_ = _subs;
        o10_.Add(events);
        o10_.Add(states);
        D.Unawaited(link.Closed.Then((object _1) =>
        {
            D.Unawaited(events.Cancel());
            D.Unawaited(states.Cancel());
            long? gone = id;
            if ((gone is null) || (!D.Eq(_links[gone.Value], link)))
            {
                return;
            }
            _links.Remove(gone.Value);
            Players.Remove(gone.Value);
            _broadcast(new DartMap<string, object> { { "t", "salio" }, { "id", gone.Value } });
            if (OnChange is { } t11_) t11_();
        }));
    }

    /// <summary>
    /// Responde un `hola`. Devuelve el id del nuevo jugador, o `null` si se
    /// le rechazó.
    /// </summary>
    public long? _hello(CoopLink link, DartMap<string, object> m)
    {
        void reject(string why)
        {
            link.SendEvent(D.JsonEncode(new DartMap<string, string> { { "t", "rechazo" }, { "motivo", why } }));
        }
        if (!D.Eq(m["v"], CoopSessionLib.WireVersion))
        {
            var theirs = m["juego"];
            reject(((theirs is string) && (((string)theirs) != AppVersionLib.AppVersion)) ? ($"Tu juego es la v{((string)theirs)} y el del anfitrión la v{AppVersionLib.AppVersion}. " + "Actualiza el juego (los dos a la misma versión).") : ("Tu juego es de otra versión que el del anfitrión. " + "Actualiza el juego (los dos a la misma versión)."));
            return null;
        }
        if (_links.Length + 1 >= CoopSessionLib.MaxPlayers)
        {
            reject($"La sala está llena ({CoopSessionLib.MaxPlayers} jugadores).");
            return null;
        }
        long id = 1;
        while (_links.ContainsKey(id))
        {
            id++;
        }
        var name = _name(m["nombre"]);
        long bird = _int(m["ave"]);
        link.SendEvent(D.JsonEncode(new DartMap<string, object>
        {
            { "t", "bienvenido" },
            { "id", id },
            { "semilla", PlanetSeed },
            { "terreno", Terrain },
            { "mundo", WorldId },
            { "codice", PlanetCodex.Active.IsClassic ? "clasico" : "planeta" },
            { "tiempo", (WorldTime is { } t12_ ? t12_() : default(double?)) ?? 0.0 },
            { "jugadores", D.Build(new DartList<DartMap<string, object>>(), l13_ =>
            {
                l13_.Add(new DartMap<string, object> { { "id", LocalId }, { "nombre", LocalName }, { "ave", _birdSeed } });
                foreach (var p in Players.Values)
                {
                    l13_.Add(new DartMap<string, object> { { "id", p.Id }, { "nombre", p.Name }, { "ave", p.BirdSeed } });
                }
            }) },
        }));
        _broadcast(new DartMap<string, object> { { "t", "entro" }, { "id", id }, { "nombre", name }, { "ave", bird } });
        _links[id] = link;
        Players[id] = new RemotePlayer(id: id, name: name, birdSeed: bird);
        if (OnChange is { } t14_) t14_();
        return id;
    }

    public void _fromGuest(long id, CoopLink link, DartMap<string, object> m)
    {
        switch (m["t"])
        {
            case "ave":
                if (Players[id] is { } t15_) t15_.SetBird(_int(m["ave"]));
                _broadcast(new DartMap<string, object> { { "t", "ave" }, { "id", id }, { "ave", _int(m["ave"]) } }, except: id);
                if (OnChange is { } t16_) t16_();
                break;
            case "ping":
                link.SendEvent(D.JsonEncode(new DartMap<string, object> { { "t", "pong" }, { "n", m["n"] } }));
                break;
            case "pong":
                if (Players[id] is { } t17_) t17_.PingMs = _pong(m);
                if (OnChange is { } t18_) t18_();
                break;
            case "juego":
                var data = m["d"];
                if (D.IsMap(data))
                {
                    _broadcast(new DartMap<string, object> { { "t", "juego" }, { "id", id }, { "d", D.AsMap<string, object>(data) } }, except: id);
                    if (OnGame is { } t19_) t19_(id, D.AsMap<string, object>(data));
                }
                break;
            case "adios":
                D.Unawaited(link.Close());
                break;
        }
    }

    // ── Invitado ──────────────────────────────────────────────────────
    public void _welcome(DartMap<string, object> m)
    {
        LocalId = _int(m["id"]);
        PlanetSeed = _int(m["semilla"]);
        Terrain = System.Math.Max(1, _int(m["terreno"]));
        WorldId = global::Worldloom.Features.Worlds.Domain.WorldIdentity.IsValid(m["mundo"] as string) ? (string)m["mundo"] : null;
        // Un anfitrión de antes no lo manda: su Códice era el fijo.
        CodexMode = (D.Eq(m["codice"], "planeta")) ? global::Worldloom.Features.Creatures.Domain.CodexMode.Planet : global::Worldloom.Features.Creatures.Domain.CodexMode.Classic;
        var list = m["jugadores"];
        if (D.IsList(list))
        {
            foreach (var p in D.WhereType<DartMap<object, object>>(D.AsList<object>(list)))
            {
                long id = _int(p["id"]);
                if (id == LocalId)
                {
                    continue;
                }
                Players[id] = new RemotePlayer(id: id, name: _name(p["nombre"]), birdSeed: _int(p["ave"]));
            }
        }
        var time = m["tiempo"];
        if (D.IsNum(time))
        {
            WelcomeTime = D.Num(time);
        }
        if (OnChange is { } t20_) t20_();
    }

    public void _fromHost(DartMap<string, object> m)
    {
        switch (m["t"])
        {
            case "entro":
                long id = _int(m["id"]);
                if (id != LocalId)
                {
                    Players[id] = new RemotePlayer(id: id, name: _name(m["nombre"]), birdSeed: _int(m["ave"]));
                    if (OnChange is { } t21_) t21_();
                }
                break;
            case "salio":
                Players.Remove(_int(m["id"]));
                if (OnChange is { } t22_) t22_();
                break;
            case "ave":
                if (Players[_int(m["id"])] is { } t23_) t23_.SetBird(_int(m["ave"]));
                if (OnChange is { } t24_) t24_();
                break;
            case "hora":
                var time = m["tiempo"];
                if (D.IsNum(time))
                {
                    if (OnClock is { } t25_) t25_(D.Num(time));
                }
                break;
            case "ping":
                if (_host is { } t26_) t26_.SendEvent(D.JsonEncode(new DartMap<string, object> { { "t", "pong" }, { "n", m["n"] } }));
                break;
            case "pong":
                HostPingMs = _pong(m);
                if (OnChange is { } t27_) t27_();
                break;
            case "juego":
                var data = m["d"];
                long from = _int(m["id"]);
                if ((D.IsMap(data)) && (from != LocalId))
                {
                    if (OnGame is { } t28_) t28_(from, D.AsMap<string, object>(data));
                }
                break;
            case "adios":
                _lost("El anfitrión cerró la sala");
                break;
        }
    }

    public void _stateFromHost(byte[] bytes)
    {
        long? id = PlayerSnapshot.PlayerOf(bytes);
        if ((id is null) || (id.Value == LocalId))
        {
            return;
        }
        if (Players[id.Value] is { } t29_) t29_.Receive(bytes, _now);
    }

    public void _lost(string reason)
    {
        if (_closed)
        {
            return;
        }
        D.Unawaited(Leave());
        Players.Clear();
        if (OnClosed is { } t30_) t30_(reason);
        if (OnChange is { } t31_) t31_();
    }

    // ── Utilidades ────────────────────────────────────────────────────
    public void _broadcast(DartMap<string, object> m, long? except = default)
    {
        var text = D.JsonEncode(m);
        if (IsHost)
        {
            foreach (var e in _links.Entries)
            {
                if (D.L(e.Key) != except)
                {
                    ((CoopLink)(object)e.Value).SendEvent(text);
                }
            }
        }
        else
        {
            if (_host is { } t32_) t32_.SendEvent(text);
        }
    }

    public double? _pong(DartMap<string, object> m)
    {
        double? sent = _pingSent.Get(_int(m["n"]));
        return (sent is null) ? (double?)(null) : (double?)((_now - sent.Value) * 1000L);
    }

    public static DartMap<string, object> _decode(string text)
    {
        try
        {
            var m = D.JsonDecode(text);
            return (D.IsMap(m)) ? (DartMap<string, object>)(D.AsMap<string, object>(m)) : (DartMap<string, object>)(null);
        }
        catch (DartFormatException)
        {
            return null;
        }
    }

    public static long _int(object v)
    {
        return (D.IsNum(v)) ? D.Whole(v) : 0L;
    }

    public static string _name(object v)
    {
        var s = DartString.Trim(((v is string) ? ((string)v) : ""));
        if (DartString.IsEmpty(s))
        {
            return "Viajero";
        }
        return (DartString.Length(s) > 20) ? DartString.Substring(s, 0L, 20L) : s;
    }
}
public static partial class CoopSessionLib
{
    /// <summary>
    /// Versión del protocolo: quien trae otra recibe «Tu juego es de otra
    /// versión». La 2: las obras v3 y las monturas que vuelan (hasta la
    /// v0.5.6 era la 1). La 3: aldeas con otras casas y olas de mar abierto
    /// (hasta la v0.6.1 era la 2): con la misma semilla, otro mundo. La 4: el terreno de cada mundo.
    /// La 5: cuevas con guarida (`mazmorras_v2.md` §12).
    /// La 6: la gente de los pueblos con oficio (`vida_y_economia.md` §13): con otra versión se la vería en otro sitio.
    /// La 7: dónde empieza un mundo nuevo y sus cuevas a la vista (`worldgen.md` §22.7).
    /// La 8: las columnas quebradas del terreno 4 (§23).
    /// La 9: las huertas de los pueblos, donde se puede arar (`granja.md` §4.8).
    /// La 10: las cordilleras del terreno 5 (`worldgen.md` §24).
    /// </summary>
    public const long WireVersion = 11;
    /// <summary>Jugadores por sala, contando al anfitrión (`coop.md` §11).</summary>
    public const long MaxPlayers = 4;
    /// <summary>El anfitrión es de antes de que cada invitado guardara por mundo.</summary>
    public const string NoWorldId = "El juego del anfitrión es de una versión anterior y no dice qué mundo es: lo que juntes ahí se perdería. Actualicen los dos a la última versión.";
}
