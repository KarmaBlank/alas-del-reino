import 'dart:async';
import 'dart:isolate';
import 'dart:math' as math;
import 'dart:typed_data';

import 'package:vector_math/vector_math.dart' as vm;

import '../../interaction/domain/interact_target.dart';
import '../../planet/domain/planet_config.dart';
import '../../villages/data/village_mesh_builder.dart';
import '../../villages/domain/village.dart';
import '../../villages/domain/village_planner.dart';
import '../../world/presentation/world_game.dart';
import '../data/colossus_mesh.dart';
import '../data/colossus_plan_worker.dart';
import '../data/colossus_town_mesh.dart';
import '../domain/colossus_collider.dart';
import '../domain/colossus_kinds.dart';
import '../domain/colossus_pathfinder.dart';
import '../domain/colossus_plan.dart';
import '../domain/colossus_steer.dart';
import '../domain/colossus_town.dart';
import '../domain/colossus_walker.dart';
import '../domain/protected_zones.dart';
import '../domain/terrain_cost_map.dart';
import 'colossus_town_view.dart';
import 'colossus_view.dart';

/// Un colosal vivo: su especie, cómo camina, su rumbo, su choque y su
/// dibujo.
class _Live {
  _Live(this.kind, this.walker, this.view)
    : collider = ColossusCollider(kind),
      steer = ColossusSteer(halfWidth: kind.halfWidth),
      gait = ColossusGait.land(kind.height);

  final ColossusKind kind;
  final ColossusWalker walker;
  final ColossusView view;
  final ColossusCollider collider;
  final ColossusSteer steer;
  final ColossusGait gait;
  ColossusPose? before;
  int leg = 0;
  bool planning = false;
  double retryAt = 0;
  bool solid = false;

  /// El pueblo del lomo (§10), si la especie tiene plaza y ya se armó.
  ColossusTownView? town;
}

/// Los colosales del planeta (`colosales.md` §7, §9): la tortuga del
/// continente de inicio (pasa a la vista) y los de otros continentes.
/// Arma su mapa y sus rutas en un isolate, los hace caminar a paso fijo,
/// los dibuja con LOD y fundido, los hace sólidos cerca del viajero (con
/// el lomo como suelo que lo lleva), los desvía de lo que hay que cuidar
/// y a cada pisada levanta polvo, espanta a la fauna, tiembla la cámara
/// y suena.
class ColossusController {
  ColossusController(
    this.game, {
    required this.villages,
    this.scare,
    this.keepouts,
    this.step,
    this.talk,
  }) {
    game.onColossusFrame = _frame;
  }

  final WorldGame game;

  /// Las aldeas (sus zonas protegidas); null mientras se planean.
  final VillageWorld? Function() villages;

  /// Asusta a la fauna a [radius] u de [at] (la fase 8).
  final void Function(vm.Vector3 at, double radius)? scare;

  /// Lo construido por los jugadores (bases, fogatas, …) que el rumbo
  /// esquiva (§9.2). Se lee cada vez que un colosal mira adelante.
  final List<ProtectedZone> Function()? keepouts;

  /// El sonido de una pisada a [distance] u, de tamaño relativo [size]
  /// (§9.5; lo hace la música: `GameSounds.colossusStep`).
  final void Function(double distance, double size)? step;

  /// Abre el panel de un aldeano del pueblo del lomo (§10.1; lo hacen las
  /// aldeas: `VillageController.talkTo`).
  final void Function(Village v, Villager p)? talk;

  /// Radio del susto de una pisada (§7.3).
  static const scareRadius = 160.0;

  /// Cuánto espera a las aldeas antes de armar el mapa sin ellas (s).
  static const _villageWait = 20.0;

  /// Sólido (choque y lomo) a ≤ esto del viajero (u).
  static const solidReach = 1500.0;

  /// Temblor de cámara (§9.5): giro máximo (rad) a ≤ [shakeNear] u de la
  /// pisada, nada desde [shakeFar] u (por la escala de cada uno).
  static const shakeMax = 0.006, shakeNear = 120.0, shakeFar = 900.0;

  int? _seed;
  bool _loading = false;
  double _waited = 0, _clock = 0;
  TerrainCostMap? _map;

  /// El isolate que guarda una copia del mapa y arma los tramos (§9:
  /// copiar el mapa cuesta ~0,7 ms; así se copia una sola vez).
  ColossusPlanWorker? _worker;
  List<ProtectedZone> _zones = const [];
  final List<_Live> _live = [];

  /// El temblor que queda: fuerza y cuánto dura.
  double _quake = 0, _quakeLeft = 0, _quakeT = 0;

  /// La tortuga (null si todavía no camina): para el coop y las pruebas en
  /// vivo.
  ColossusWalker? get walker => _live.isEmpty ? null : _live.first.walker;

  /// Todos los que caminan.
  Iterable<ColossusWalker> get walkers => _live.map((l) => l.walker);

  void dispose() {
    _clearAll();
    _worker?.dispose();
    _worker = null;
    game.onColossusFrame = null;
  }

  void _clearAll() {
    for (final l in _live) {
      l.view.dispose();
      l.town?.dispose();
      game.flightWorld.obstacles.remove(('coloso', l.kind.name));
    }
    _live.clear();
    game.flightWorld.deck = null;
  }

  void _frame(double dt) {
    final config = game.config;
    if (config?.atlas == null) return;
    if (config!.seed != _seed) _reset(config.seed);
    if (_live.isEmpty) {
      if (!_loading) {
        _waited += dt;
        final v = villages();
        if (v != null || _waited > _villageWait) _load(config, v);
      }
      return;
    }
    _clock += dt;
    final camera = game.cameraPosition;
    final me = game.localState.active.position;
    _Live? riding;
    for (final l in _live) {
      final w = l.walker;
      l.before = l.collider.pose;
      w.update(dt);
      l.collider.update(w);
      if (w.atEnd && !l.planning && _clock >= l.retryAt) _planNext(l);
      _steer(l);
      final near = w.center.distanceTo(me) < solidReach * l.kind.scale;
      _solid(l, near);
      if (near && riding == null && l.collider.above(me)) riding = l;
      for (final f in w.footfalls) {
        final d = f.distanceTo(camera);
        if (d < ColossusView.dustReach) l.view.footfall(f);
        scare?.call(f, scareRadius * l.kind.scale);
        step?.call(f.distanceTo(me), l.kind.scale);
        _shake(d, l.kind.scale);
      }
      w.footfalls.clear();
      l.view.update(dt, w.frames, w.center, camera);
      final pose = l.collider.pose;
      if (pose != null) l.town?.update(dt, pose, me, game.hour.value);
    }
    _ride(riding, me);
    _stepQuake(dt);
  }

  /// Choque cerca del viajero (§9.1): las formas del cuerpo en los
  /// obstáculos del mundo; lejos se quitan.
  void _solid(_Live l, bool near) {
    final obstacles = game.flightWorld.obstacles;
    final key = ('coloso', l.kind.name);
    if (near) {
      final body = l.collider.obstacles(l.walker);
      final town = l.town, pose = l.collider.pose;
      if (town == null || pose == null) {
        obstacles.put(key, body);
      } else {
        // Las casas del pueblo van con el cuerpo, en la misma clave (§10.2).
        final out = <double>[...body];
        town.obstacles(pose, out);
        obstacles.put(key, Float32List.fromList(out));
      }
      l.solid = true;
    } else if (l.solid) {
      obstacles.remove(key);
      l.solid = false;
    }
  }

  /// El lomo como suelo y quien va encima se mueve con él (§9.1).
  void _ride(_Live? l, vm.Vector3 me) {
    final world = game.flightWorld;
    if (l == null) {
      world.deck = null;
      return;
    }
    world.deck = l.collider.deckRadius;
    final from = l.before;
    if (from == null) return;
    // Solo si va pisándolo (no volando alto encima).
    final local = l.collider.pose!.toLocal(me);
    final h = l.collider.deckHeight(local.x, local.z);
    if (h == null || local.y - h > 3) return;
    final delta = l.collider.carry(me, from) - me;
    if (delta.length2 > 1e-10 && delta.length < 5) game.carry(delta);
  }

  /// Rumbo (§9.2): cada 6 s mira adelante y se desvía si hace falta.
  void _steer(_Live l) {
    if (_clock < l.steer.nextCheck) return;
    final map = _map;
    final w = l.walker;
    final zones = [..._zones, ...?keepouts?.call()];
    if (zones.isEmpty) {
      l.steer.nextCheck = _clock + ColossusSteer.every;
      return;
    }
    final out = l.steer.update(
      _clock,
      w.route,
      w.distance,
      zones,
      walkable: map == null
          ? null
          : (d) => map.standable(map.cellOf(d.x, d.y, d.z), l.gait),
    );
    if (out != null) w.follow(out);
  }

  /// Temblor por cercanía (§9.5): suave, «que tiemble un poquito».
  void _shake(double distance, double scale) {
    final near = shakeNear * scale, far = shakeFar * scale;
    if (distance >= far) return;
    final k = 1 - ((distance - near) / (far - near)).clamp(0.0, 1.0);
    final strength = shakeMax * k * k;
    if (strength > _quake * (_quakeLeft / 0.6)) {
      _quake = strength;
      _quakeLeft = 0.6;
      _quakeT = 0;
    }
  }

  void _stepQuake(double dt) {
    if (_quakeLeft <= 0) return;
    _quakeT += dt;
    _quakeLeft -= dt;
    // Una oscilación que se apaga en ~0,6 s (la cámara suma y amortigua).
    final fade = math.max(0.0, _quakeLeft / 0.6);
    final a = _quake * fade * dt * 30;
    game.cameraKick(
      a * 0.4 * math.sin(_quakeT * 37),
      a * math.sin(_quakeT * 53 + 1.3),
    );
  }

  void _reset(int seed) {
    _seed = seed;
    _clearAll();
    _map = null;
    _worker?.dispose();
    _worker = null;
    _zones = const [];
    _loading = false;
    _waited = 0;
    _clock = 0;
  }

  Future<void> _load(PlanetConfig config, VillageWorld? v) async {
    _loading = true;
    final seed = config.seed;
    final zones = [
      ...ProtectedZones.fromAtlas(config.atlas!),
      if (v != null) ...ProtectedZones.fromVillages(v),
    ];
    final viewer = game.localState.active.position.normalized();
    final (map, first, others) = await _all(config, zones, viewer);
    if (_seed != seed) return;
    _map = map;
    // El isolate de los tramos se queda con su copia del mapa.
    unawaited(
      ColossusPlanWorker.start(map)
          .then((w) {
            if (_seed == seed && _worker == null) {
              _worker = w;
            } else {
              w.dispose();
            }
          })
          .catchError((Object _) {}),
    );
    _zones = zones;
    final world = game.flightWorld;
    final plan = [if (first != null) (ColossusKind.tortuga, first), ...others];
    for (final (kind, route) in plan) {
      final mesh = await _meshAsync(kind);
      if (_seed != seed) return;
      final w = ColossusWalker(
        route,
        world.floorRadius,
        speed: ColossusPlan.speed,
        scale: kind.scale,
      );
      final view = ColossusView(mesh);
      game.scene.add(view.root);
      final live = _Live(kind, w, view);
      _live.add(live);
      if (kind.plaza > 0) unawaited(_addTown(live, seed));
    }
    // Sin colosales (ningún lugar a la vista ni corredores): no se
    // vuelve a probar hasta otro planeta.
  }

  /// Arma el pueblo del lomo de [l] (§10) en un isolate y lo pone.
  Future<void> _addTown(_Live l, int seed) async {
    final town = ColossusTown.of(l.kind, seed);
    if (town == null) return;
    final meshes = await _townMeshAsync(l.kind, seed);
    if (meshes == null || _seed != seed || !_live.contains(l)) return;
    final view = ColossusTownView(town, meshes);
    game.scene.add(view.root);
    l.town = view;
  }

  /// La gente de los pueblos del lomo a la que la E puede hablarle
  /// (`recursos.md` §5.1).
  Iterable<InteractOffer> interactOffers() sync* {
    final talk = this.talk;
    if (talk == null) return;
    final me = game.localState.active.position;
    for (final l in _live) {
      final town = l.town;
      if (town != null) yield* town.offers(me, talk);
    }
  }

  Future<void> _planNext(_Live l) async {
    final map = _map, seed = _seed;
    if (map == null || seed == null) return;
    final w = l.walker;
    l.planning = true;
    final from = w.direction.clone();
    final leg = ++l.leg + 1000 * l.kind.index;
    final worker = _worker;
    final next = worker != null
        ? await worker.next(from, seed, leg, l.gait)
        : await _next(map, from, seed, leg, l.gait);
    l.planning = false;
    if (_seed != seed || !_live.contains(l)) return;
    // Si no encontró, espera y vuelve a probar (otro destino).
    if (next != null) {
      w.follow(next);
    } else {
      l.retryAt = _clock + 30;
    }
  }
}

// Fuera de la clase: los cierres no deben capturar el controlador.
Future<(TerrainCostMap, ColossusRoute?, List<(ColossusKind, ColossusRoute)>)>
_all(PlanetConfig config, List<ProtectedZone> zones, vm.Vector3 viewer) =>
    Isolate.run(() => ColossusPlan.all(config, zones, viewer));

Future<ColossusRoute?> _next(
  TerrainCostMap map,
  vm.Vector3 from,
  int seed,
  int leg,
  ColossusGait gait,
) => Isolate.run(() => ColossusPlan.next(map, from, seed, leg, gait: gait));

Future<ColossusMeshData> _meshAsync(ColossusKind kind) =>
    Isolate.run(() => ColossusMeshData.build(kind));

Future<VillageMeshes?> _townMeshAsync(ColossusKind kind, int seed) =>
    Isolate.run(() => ColossusTownMesh.build(kind, seed));
