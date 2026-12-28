import 'dart:async';
import 'dart:convert';
import 'dart:typed_data';

import '../../../app/app_version.dart';
import '../../creatures/domain/planet_codex.dart';
import '../../mount/domain/ride.dart';
import 'coop_link.dart';
import 'player_snapshot.dart';
import 'remote_player.dart';

/// Versión del protocolo: quien trae otra recibe «Tu juego es de otra
/// versión». La 2: las obras v3 y las monturas que vuelan (hasta la
/// v0.5.6 era la 1). La 3: aldeas con otras casas y olas de mar abierto
/// (hasta la v0.6.1 era la 2): con la misma semilla, otro mundo.
const wireVersion = 3;

/// Jugadores por sala, contando al anfitrión (`coop.md` §11).
const maxPlayers = 4;

/// Una sala de coop (`coop.md`): cada uno simula a su jugador y manda su
/// estado; el anfitrión reenvía a los demás y es dueño de la hora del
/// mundo.
///
/// Topología en estrella: los invitados solo hablan con el anfitrión. El
/// anfitrión es el jugador 0; los invitados, 1, 2 y 3.
///
/// El reloj [now] (segundos, monótono) lo pone quien la usa: así las
/// pruebas avanzan el tiempo a mano.
class CoopSession {
  CoopSession._({
    required this.isHost,
    required this.code,
    required this.localName,
    required this._birdSeed,
    required this._transport,
  });

  final bool isHost;
  final String code;
  final String localName;
  final CoopTransport _transport;
  int _birdSeed;

  /// Nuestro número en la sala.
  int localId = 0;

  /// Semilla del planeta de la sala (la del anfitrión).
  int planetSeed = 0;

  /// El modo del Códice de la sala (el del anfitrión,
  /// `fauna_por_planeta.md` §6): con la semilla, el mismo Códice en todos.
  CodexMode codexMode = CodexMode.planet;

  /// Los demás jugadores, por id.
  final Map<int, RemotePlayer> players = {};

  /// Cambió la lista de jugadores o un nombre, ave o ping (para el HUD).
  void Function()? onChange;

  /// Invitado: la hora del mundo del anfitrión (segundos del ciclo).
  void Function(double worldTime)? onClock;

  /// Invitado: se cerró la sala (el anfitrión se fue o se cortó).
  void Function(String reason)? onClosed;

  /// Llegó un mensaje de juego (carreras, `coop_loop.md` §3) del jugador
  /// [from]. Lo que mandamos nosotros no vuelve.
  void Function(int from, Map<String, Object?> data)? onGame;

  /// Anfitrión: la hora del mundo para mandar.
  double Function()? worldTime;

  /// Invitado: la hora del mundo que vino en la bienvenida.
  double? welcomeTime;

  /// Ida y vuelta con el anfitrión (invitado), en ms.
  double? hostPingMs;

  // Anfitrión: conexión por jugador. Invitado: solo la del anfitrión.
  final Map<int, CoopLink> _links = {};
  CoopLink? _host;
  final List<StreamSubscription<Object?>> _subs = [];

  double _now = 0;
  double _lastState = double.negativeInfinity;
  double _lastClock = double.negativeInfinity;
  double _lastPing = double.negativeInfinity;
  int _seq = 0;
  final Map<int, double> _pingSent = {};
  int _pingCount = 0;
  bool _closed = false;

  static const stateInterval = 1 / 20;
  static const clockInterval = 10.0;
  static const pingInterval = 2.0;

  // ── Crear y unirse ────────────────────────────────────────────────

  /// Abre una sala con el planeta [planetSeed].
  static Future<CoopSession> host(
    CoopTransport transport, {
    required String name,
    required int birdSeed,
    required int planetSeed,
    required double Function() worldTime,
  }) async {
    late final CoopSession session;
    final code = await transport.host((link) => session._accept(link));
    session = CoopSession._(
      isHost: true,
      code: code,
      localName: name,
      birdSeed: birdSeed,
      transport: transport,
    )
      ..planetSeed = planetSeed
      ..worldTime = worldTime;
    return session;
  }

  /// Se une a la sala [code]. Lanza [CoopException] con el motivo.
  static Future<CoopSession> join(
    CoopTransport transport,
    String code, {
    required String name,
    required int birdSeed,
    Duration timeout = const Duration(seconds: 10),
  }) async {
    final clean = normalizeCode(code);
    final link = await transport.join(clean);
    final session = CoopSession._(
      isHost: false,
      code: clean,
      localName: name,
      birdSeed: birdSeed,
      transport: transport,
    ).._host = link;
    final welcome = Completer<void>();
    session._subs
      ..add(link.events.listen((text) {
        final m = _decode(text);
        if (m == null) return;
        if (!welcome.isCompleted) {
          if (m['t'] == 'rechazo') {
            welcome.completeError(CoopException('${m['motivo']}'));
            return;
          }
          if (m['t'] == 'bienvenido') {
            session._welcome(m);
            welcome.complete();
          }
          return;
        }
        session._fromHost(m);
      }))
      ..add(link.states.listen(session._stateFromHost));
    unawaited(link.closed.then((_) {
      if (!welcome.isCompleted) {
        welcome.completeError(
            const CoopException('El anfitrión cortó la conexión.'));
      }
      session._lost('El anfitrión cerró la sala');
    }));
    link.sendEvent(jsonEncode({
      't': 'hola',
      'v': wireVersion,
      'juego': appVersion,
      'nombre': name,
      'ave': birdSeed,
    }));
    try {
      await welcome.future.timeout(timeout);
    } on TimeoutException {
      await session.leave();
      throw const CoopException('La sala no respondió. Prueba de nuevo.');
    } on CoopException {
      await session.leave();
      rethrow;
    }
    return session;
  }

  /// El código como lo escribe la gente: minúsculas y espacios valen.
  static String normalizeCode(String code) =>
      code.replaceAll(RegExp(r'\s'), '').toUpperCase();

  // ── Cada cuadro ───────────────────────────────────────────────────

  /// Manda nuestro estado (20 por segundo), la hora y el ping, y calcula
  /// lo que se dibuja de los demás. [now] en segundos.
  void update(double now, double dt, RideState local) {
    if (_closed) return;
    _now = now;
    if (now - _lastState >= stateInterval) {
      _lastState = now;
      final bytes = PlayerSnapshot.encode(
        playerId: localId,
        seq: _seq++,
        time: now,
        s: local,
      );
      for (final l in _directLinks) {
        l.sendState(bytes);
      }
    }
    if (isHost && now - _lastClock >= clockInterval) {
      _lastClock = now;
      final time = worldTime?.call();
      if (time != null) _broadcast({'t': 'hora', 'tiempo': time});
    }
    if (now - _lastPing >= pingInterval) {
      _lastPing = now;
      final n = _pingCount++;
      _pingSent[n] = now;
      _pingSent.removeWhere((k, _) => k < n - 10);
      for (final l in _directLinks) {
        l.sendEvent(jsonEncode({'t': 'ping', 'n': n}));
      }
    }
    for (final p in players.values) {
      p.update(now, dt);
    }
  }

  /// Cambiamos de ave: los demás la ven al tiro.
  void setBird(int seed) {
    if (seed == _birdSeed) return;
    _birdSeed = seed;
    _broadcast({'t': 'ave', 'id': localId, 'ave': seed});
  }

  /// Manda un mensaje de juego a todos los de la sala (el anfitrión lo
  /// reenvía a los demás invitados).
  void sendGame(Map<String, Object?> data) =>
      _broadcast({'t': 'juego', 'id': localId, 'd': data});

  /// El ping con [id] en ms (invitado: siempre con el anfitrión).
  double? pingTo(int id) => isHost ? players[id]?.pingMs : hostPingMs;

  /// Salir de la sala (el anfitrión la cierra).
  Future<void> leave() async {
    if (_closed) return;
    _closed = true;
    _broadcast({'t': 'adios', 'id': localId});
    for (final s in _subs) {
      await s.cancel();
    }
    _subs.clear();
    for (final l in [..._links.values, ?_host]) {
      await l.close();
    }
    _links.clear();
    await _transport.close();
  }

  Iterable<CoopLink> get _directLinks =>
      isHost ? _links.values : [?_host];

  // ── Anfitrión ─────────────────────────────────────────────────────

  void _accept(CoopLink link) {
    int? id;
    late final StreamSubscription<String> events;
    late final StreamSubscription<Uint8List> states;
    events = link.events.listen((text) {
      final m = _decode(text);
      if (m == null) return;
      if (id == null) {
        if (m['t'] != 'hola') return;
        id = _hello(link, m);
        if (id == null) {
          unawaited(Future<void>.delayed(
              const Duration(milliseconds: 300), link.close));
        }
        return;
      }
      _fromGuest(id!, link, m);
    });
    states = link.states.listen((bytes) {
      final from = id;
      if (from == null || PlayerSnapshot.playerOf(bytes) == null) return;
      PlayerSnapshot.setPlayer(bytes, from);
      players[from]?.receive(bytes, _now);
      for (final e in _links.entries) {
        if (e.key != from) e.value.sendState(bytes);
      }
    });
    _subs
      ..add(events)
      ..add(states);
    unawaited(link.closed.then((_) {
      unawaited(events.cancel());
      unawaited(states.cancel());
      final gone = id;
      if (gone == null || _links[gone] != link) return;
      _links.remove(gone);
      players.remove(gone);
      _broadcast({'t': 'salio', 'id': gone});
      onChange?.call();
    }));
  }

  /// Responde un `hola`. Devuelve el id del nuevo jugador, o `null` si se
  /// le rechazó.
  int? _hello(CoopLink link, Map<String, Object?> m) {
    void reject(String why) =>
        link.sendEvent(jsonEncode({'t': 'rechazo', 'motivo': why}));
    if (m['v'] != wireVersion) {
      final theirs = m['juego'];
      reject(theirs is String && theirs != appVersion
          ? 'Tu juego es la v$theirs y el del anfitrión la v$appVersion. '
              'Actualiza el juego (los dos a la misma versión).'
          : 'Tu juego es de otra versión que el del anfitrión. '
              'Actualiza el juego (los dos a la misma versión).');
      return null;
    }
    if (_links.length + 1 >= maxPlayers) {
      reject('La sala está llena ($maxPlayers jugadores).');
      return null;
    }
    var id = 1;
    while (_links.containsKey(id)) {
      id++;
    }
    final name = _name(m['nombre']);
    final bird = _int(m['ave']);
    link.sendEvent(jsonEncode({
      't': 'bienvenido',
      'id': id,
      'semilla': planetSeed,
      'codice': PlanetCodex.active.isClassic ? 'clasico' : 'planeta',
      'tiempo': worldTime?.call() ?? 0,
      'jugadores': [
        {'id': localId, 'nombre': localName, 'ave': _birdSeed},
        for (final p in players.values)
          {'id': p.id, 'nombre': p.name, 'ave': p.birdSeed},
      ],
    }));
    _broadcast({'t': 'entro', 'id': id, 'nombre': name, 'ave': bird});
    _links[id] = link;
    players[id] = RemotePlayer(id: id, name: name, birdSeed: bird);
    onChange?.call();
    return id;
  }

  void _fromGuest(int id, CoopLink link, Map<String, Object?> m) {
    switch (m['t']) {
      case 'ave':
        players[id]?.setBird(_int(m['ave']));
        _broadcast({'t': 'ave', 'id': id, 'ave': _int(m['ave'])},
            except: id);
        onChange?.call();
      case 'ping':
        link.sendEvent(jsonEncode({'t': 'pong', 'n': m['n']}));
      case 'pong':
        players[id]?.pingMs = _pong(m);
        onChange?.call();
      case 'juego':
        final data = m['d'];
        if (data is Map<String, Object?>) {
          _broadcast({'t': 'juego', 'id': id, 'd': data}, except: id);
          onGame?.call(id, data);
        }
      case 'adios':
        unawaited(link.close());
    }
  }

  // ── Invitado ──────────────────────────────────────────────────────

  void _welcome(Map<String, Object?> m) {
    localId = _int(m['id']);
    planetSeed = _int(m['semilla']);
    // Un anfitrión de antes no lo manda: su Códice era el fijo.
    codexMode = m['codice'] == 'planeta' ? CodexMode.planet : CodexMode.classic;
    final list = m['jugadores'];
    if (list is List) {
      for (final p in list.whereType<Map<Object?, Object?>>()) {
        final id = _int(p['id']);
        if (id == localId) continue;
        players[id] = RemotePlayer(
            id: id, name: _name(p['nombre']), birdSeed: _int(p['ave']));
      }
    }
    final time = m['tiempo'];
    if (time is num) welcomeTime = time.toDouble();
    onChange?.call();
  }

  void _fromHost(Map<String, Object?> m) {
    switch (m['t']) {
      case 'entro':
        final id = _int(m['id']);
        if (id != localId) {
          players[id] = RemotePlayer(
              id: id, name: _name(m['nombre']), birdSeed: _int(m['ave']));
          onChange?.call();
        }
      case 'salio':
        players.remove(_int(m['id']));
        onChange?.call();
      case 'ave':
        players[_int(m['id'])]?.setBird(_int(m['ave']));
        onChange?.call();
      case 'hora':
        final time = m['tiempo'];
        if (time is num) onClock?.call(time.toDouble());
      case 'ping':
        _host?.sendEvent(jsonEncode({'t': 'pong', 'n': m['n']}));
      case 'pong':
        hostPingMs = _pong(m);
        onChange?.call();
      case 'juego':
        final data = m['d'];
        final from = _int(m['id']);
        if (data is Map<String, Object?> && from != localId) {
          onGame?.call(from, data);
        }
      case 'adios':
        _lost('El anfitrión cerró la sala');
    }
  }

  void _stateFromHost(Uint8List bytes) {
    final id = PlayerSnapshot.playerOf(bytes);
    if (id == null || id == localId) return;
    players[id]?.receive(bytes, _now);
  }

  void _lost(String reason) {
    if (_closed) return;
    unawaited(leave());
    players.clear();
    onClosed?.call(reason);
    onChange?.call();
  }

  // ── Utilidades ────────────────────────────────────────────────────

  void _broadcast(Map<String, Object?> m, {int? except}) {
    final text = jsonEncode(m);
    if (isHost) {
      for (final e in _links.entries) {
        if (e.key != except) e.value.sendEvent(text);
      }
    } else {
      _host?.sendEvent(text);
    }
  }

  double? _pong(Map<String, Object?> m) {
    final sent = _pingSent[_int(m['n'])];
    return sent == null ? null : (_now - sent) * 1000;
  }

  static Map<String, Object?>? _decode(String text) {
    try {
      final m = jsonDecode(text);
      return m is Map<String, Object?> ? m : null;
    } on FormatException {
      return null;
    }
  }

  static int _int(Object? v) => v is num ? v.toInt() : 0;

  static String _name(Object? v) {
    final s = (v is String ? v : '').trim();
    if (s.isEmpty) return 'Viajero';
    return s.length > 20 ? s.substring(0, 20) : s;
  }
}
