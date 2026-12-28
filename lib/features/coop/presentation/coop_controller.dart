import 'dart:async';
import 'dart:convert';
import 'dart:io';

import 'package:flutter/foundation.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../../world/presentation/world_game.dart';
import '../../creatures/domain/planet_codex.dart';
import '../data/firebase_config.dart';
import '../data/firestore_rest_signaling.dart';
import '../data/local_udp_transport.dart';
import '../data/webrtc_transport.dart';
import '../domain/coop_link.dart';
import '../domain/coop_session.dart';
import '../domain/world_owner.dart';
import '../domain/radar.dart';
import '../domain/world_clock_sync.dart';
import 'remote_avatar.dart';

/// Lo que la pantalla muestra del coop.
typedef CoopView = ({
  /// Conectando o cargando el planeta de la sala (texto), o `null`.
  String? busy,

  /// Código de la sala si estamos en una.
  String? code,
  bool isHost,

  /// Los demás: nombre y ping (ms) si se sabe.
  List<({String name, int? ping})> players,

  /// Nuestro ping con el anfitrión (invitado).
  int? ping,

  /// Último aviso (error al conectar, «El anfitrión cerró la sala»…).
  String? notice,
});

/// Une la sala de coop con el juego (`coop.md`): manda nuestro estado,
/// dibuja a los demás, sincroniza la hora y el planeta.
class CoopController {
  CoopController(this.game) {
    _name = _loadName();
    game.onFrame = _frame;
    game.onBirdChanged = (seed) => _session?.setBird(seed);
    game.nameTags = _tags;
    // Los demás también apartan las nubes (`clouds.md` §4.1).
    game.cloudMovers = () => [
          for (final e in (_session?.players ?? const {}).entries)
            if (e.value.hasState)
              ...WorldGame.cloudMoversOf(e.key, e.value.view),
        ];
  }

  final WorldGame game;

  /// `--sala-local`: usa la sala local aunque haya Firebase.
  static bool forceLocal = false;

  /// `--jugador N`: otro nombre y otro archivo de preferencias, para abrir
  /// dos copias en la misma PC.
  static int profile = 1;

  /// `--crear-sala` y `--unirse CÓDIGO`: entra sin pasar por el inicio.
  static bool autoCreate = false;
  static String? autoJoin;

  /// Si las salas son por internet (si no, la sala local de prueba).
  static bool get online => FirebaseConfig.isConfigured && !forceLocal;

  final ValueNotifier<CoopView> view = ValueNotifier((
    busy: null,
    code: null,
    isHost: false,
    players: const [],
    ping: null,
    notice: null,
  ));

  /// Los demás en el radar (`coop.md` §6.1); vacío fuera de una sala.
  final ValueNotifier<List<RadarBlip>> radar = ValueNotifier(const []);
  double _lastRadar = 0;

  CoopSession? _session;

  /// De quién es el mundo cargado: el de un amigo no se guarda (§9).
  final WorldGate gate = WorldGate();
  final Map<int, RemoteAvatar> _avatars = {};

  /// Los amigos que se ven ahora, por su número en la sala.
  Iterable<(int, RemoteAvatar)> get friends =>
      _avatars.entries.map((e) => (e.key, e.value));
  final Stopwatch _clock = Stopwatch()..start();
  double _lastViewUpdate = 0;

  String _name = 'Viajero';
  String get name => _name;
  set name(String value) {
    final v = value.trim();
    _name = v.isEmpty ? 'Viajero' : (v.length > 20 ? v.substring(0, 20) : v);
    _saveName();
  }

  bool get inRoom => _session != null;

  /// La sala actual (para las carreras).
  CoopSession? get session => _session;

  /// Mensajes de juego de la sala (carreras); se conecta al entrar.
  void Function(int from, Map<String, Object?> data)? onGame;

  CoopTransport _transport() => online
      ? WebRtcTransport(
          signaling: FirestoreRestSignaling(
            projectId: FirebaseConfig.projectId,
            apiKey: FirebaseConfig.apiKey,
          ),
        )
      : LocalUdpTransport();

  // ── Crear, unirse, salir ──────────────────────────────────────────

  Future<void> createRoom() async {
    if (inRoom || view.value.busy != null) return;
    _set(busy: 'Creando la sala…', notice: null);
    try {
      final s = await CoopSession.host(
        _transport(),
        name: _name,
        birdSeed: game.birdSeed,
        planetSeed: game.config!.seed,
        worldTime: () => game.worldTime,
      );
      _attach(s);
    } on CoopException catch (e) {
      _set(busy: null, notice: e.message);
    } on Object catch (e) {
      _set(busy: null, notice: 'No se pudo crear la sala: $e');
    }
  }

  Future<void> joinRoom(String code) async {
    if (inRoom || view.value.busy != null) return;
    final clean = online
        ? CoopSession.normalizeCode(code)
        : LocalUdpTransport.code;
    if (online && clean.length != 5) {
      _set(notice: 'El código de la sala tiene 5 letras.');
      return;
    }
    _set(busy: 'Entrando a la sala $clean…', notice: null);
    final seedBefore = game.config?.seed;
    void undo() {
      if (_session == null && game.config?.seed == seedBefore) gate.cancel();
    }

    try {
      final s = await CoopSession.join(
        _transport(),
        clean,
        name: _name,
        birdSeed: game.birdSeed,
      );
      // Lo propio se guarda ahora y desde aquí no se escribe más.
      gate.enterAsGuest(s.planetSeed);
      // El planeta de la sala (la semilla del anfitrión).
      if (game.config!.seed != s.planetSeed ||
          PlanetCodex.active.mode != s.codexMode) {
        _set(busy: 'Cargando el planeta de la sala…');
        game.nextCodexMode = s.codexMode;
        await game.loadPlanet(game.config!.copyWith(seed: s.planetSeed));
      }
      // Cada uno aparece al lado del anterior y con su propia ave.
      game.spawnSlot = s.localId;
      game.respawn();
      game.setBird(
          WorldGame.preferredBird ?? s.planetSeed * 31 + 1 + 7 * s.localId);
      final sync = WorldClockSync();
      final time = s.welcomeTime;
      if (time != null) {
        game.setWorldTime(time);
        sync.receive(time);
      }
      game.clockSync = sync;
      s.onClock = sync.receive;
      _attach(s);
    } on CoopException catch (e) {
      undo();
      _set(busy: null, notice: e.message);
    } on Object catch (e) {
      undo();
      _set(busy: null, notice: 'No se pudo entrar a la sala: $e');
    }
  }

  void _attach(CoopSession s) {
    _session = s;
    // El ave que ya tenemos (al entrar se cambia según el lugar).
    s.setBird(game.birdSeed);
    s
      ..onGame = ((from, data) => onGame?.call(from, data))
      ..onChange = _publish
      ..onClosed = (reason) {
        _detach();
        _set(notice: gate.isGuestWorld(game.config?.seed)
            ? '$reason. $_lentNotice'
            : '$reason. Sigues jugando solo en el mismo mundo.');
      };
    _set(busy: null);
    _publish();
  }

  static const _lentNotice = 'Este mundo es de tu amigo: lo que cambies ya no '
      'se guarda. El tuyo está intacto; vuelve a entrar para seguirlo.';

  Future<void> leave() async {
    final s = _session;
    if (s == null) return;
    _detach();
    await s.leave();
    _set(
        notice:
            gate.isGuestWorld(game.config?.seed) ? _lentNotice : null);
  }

  void _detach() {
    _session = null;
    game.clockSync = null;
    for (final a in _avatars.values) {
      a.leaving = true;
    }
    _publish();
  }

  // ── Cada cuadro ───────────────────────────────────────────────────

  void _frame(double dt) {
    final now = _clock.elapsedMicroseconds / 1e6;
    final s = _session;
    if (s != null) {
      s.update(now, dt, game.localState);
      for (final p in s.players.values) {
        _avatars.putIfAbsent(p.id, () => RemoteAvatar(game.scene, p));
      }
      for (final e in _avatars.entries) {
        if (!s.players.containsKey(e.key)) e.value.leaving = true;
      }
    }
    final camera = game.cameraPosition;
    final gone = <int>[];
    for (final e in _avatars.entries) {
      final p = s?.players[e.key];
      if (p != null) {
        e.value.update(p, camera, dt);
      } else {
        e.value.leaving = true;
        // Sin datos: solo se encoge en el lugar.
        e.value.shrink(dt);
      }
      if (e.value.gone) gone.add(e.key);
    }
    for (final id in gone) {
      _avatars.remove(id)!.dispose();
    }
    if (now - _lastRadar > 0.1) {
      _lastRadar = now;
      _updateRadar(s);
    }
    // El ping cambia seguido: el panel se refresca 2 veces por segundo.
    if (s != null && now - _lastViewUpdate > 0.5) {
      _lastViewUpdate = now;
      _publish();
    }
  }

  /// Otras marcas del radar (santuarios, `coop_loop.md` §6), también
  /// jugando solo. Usan id negativo (color propio en el radar).
  List<({int id, String name, vm.Vector3 at})> Function()? extraBlips;

  void _updateRadar(CoopSession? s) {
    final extra = extraBlips?.call() ?? const [];
    if (s == null && extra.isEmpty) {
      if (radar.value.isNotEmpty) radar.value = const [];
      return;
    }
    radar.value = Radar.blips(
      me: game.localState.active.position,
      heading: game.cameraHeading,
      others: [
        if (s != null)
          for (final p in s.players.values)
            if (p.hasState)
              (id: p.id, name: p.name, at: p.view.active.position),
        ...extra,
      ],
    );
  }

  List<NameTag> _tags() {
    final s = _session;
    if (s == null) return const [];
    final camera = game.cameraPosition;
    return [
      for (final p in s.players.values)
        if (p.hasState)
          (
            at: p.view.rider.position + p.view.rider.up * 0.25,
            name: p.name,
            far: ((p.view.rider.position.distanceTo(camera) - 20) / 300)
                .clamp(0.0, 1.0),
          ),
    ];
  }

  // ── Panel ─────────────────────────────────────────────────────────

  void _publish() {
    final s = _session;
    final v = view.value;
    view.value = (
      busy: v.busy,
      code: s?.code,
      isHost: s?.isHost ?? false,
      players: [
        if (s != null)
          for (final p in s.players.values)
            (
              name: p.name,
              ping: (s.isHost ? p.pingMs : s.hostPingMs)?.round(),
            ),
      ],
      ping: s?.hostPingMs?.round(),
      notice: v.notice,
    );
  }

  static const _keep = Object();

  void _set({Object? busy = _keep, Object? notice = _keep}) {
    final v = view.value;
    view.value = (
      busy: identical(busy, _keep) ? v.busy : busy as String?,
      code: v.code,
      isHost: v.isHost,
      players: v.players,
      ping: v.ping,
      notice: identical(notice, _keep) ? v.notice : notice as String?,
    );
  }

  /// Al cerrar el juego: avisar y cerrar la sala.
  Future<void> dispose() async {
    await leave();
    game
      ..onFrame = null
      ..onBirdChanged = null
      ..nameTags = null
      ..cloudMovers = null;
  }

  // ── Nombre guardado ───────────────────────────────────────────────

  static File? get _file {
    final base = Platform.environment['APPDATA'];
    if (base == null) return null;
    final suffix = profile == 1 ? '' : '$profile';
    return File('$base${Platform.pathSeparator}alas_del_reino'
        '${Platform.pathSeparator}coop$suffix.json');
  }

  static String _loadName() {
    final fallback = profile == 1 ? 'Viajero' : 'Viajero $profile';
    try {
      final f = _file;
      if (f == null || !f.existsSync()) return fallback;
      final data = jsonDecode(f.readAsStringSync()) as Map<String, Object?>;
      final n = data['nombre'];
      return n is String && n.trim().isNotEmpty ? n : fallback;
    } catch (_) {
      return fallback;
    }
  }

  void _saveName() {
    try {
      final f = _file;
      if (f == null) return;
      f.parent.createSync(recursive: true);
      f.writeAsStringSync(jsonEncode({'nombre': _name}));
    } catch (_) {}
  }
}
