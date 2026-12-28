import 'dart:async';
import 'dart:io';
import 'dart:math' as math;
import 'dart:ui' as ui;

import 'package:flutter/foundation.dart';
import 'package:flutter/scheduler.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../../../core/session/test_mode.dart';
import '../../../core/workers/worker_pool.dart';
import '../../coop/presentation/coop_controller.dart';
import '../../interaction/domain/interact_target.dart';
import '../../planet/domain/planet_config.dart';
import '../../scenery/data/scenery_placement.dart';
import '../../coop/domain/radar.dart';
import '../../sky/presentation/cloud_renderer.dart';
import '../../sky/presentation/cloud_shadow_params.dart';
import '../../trailer/presentation/trailer_capture.dart';
import '../../villages/domain/village.dart';
import '../../villages/domain/village_planner.dart';
import '../../flight/domain/flight_state.dart';
import '../../player/domain/traveler_body.dart';
import '../../world/presentation/world_game.dart';
import '../data/colossus_mesh.dart';
import '../data/deck_probe.dart';
import '../data/colossus_plan_worker.dart';
import '../data/colossus_town_mesh.dart';
import '../data/titan_store.dart';
import '../domain/colossus_collider.dart';
import '../domain/colossus_kinds.dart';
import '../domain/titan_forms.dart';
import '../domain/colossus_pathfinder.dart';
import '../domain/colossus_plan.dart';
import '../domain/colossus_steer.dart';
import '../domain/colossus_town.dart';
import '../domain/colossus_walker.dart';
import '../domain/protected_zones.dart';
import '../domain/terrain_cost_map.dart';
import '../domain/titan_bond.dart';
import '../domain/titan_hints.dart';
import '../domain/titan_sun_shadow.dart';
import 'colossus_town_view.dart';
import 'colossus_view.dart';
import 'titan_panel.dart';
import 'titan_stone_view.dart';

/// Un colosal vivo: su especie, cómo camina, su rumbo, su choque y su
/// dibujo.
class _Live {
  _Live(this.id, this.index, this.kind, this.walker, this.view)
    : stone = TitanStoneView(kind),
      collider = ColossusCollider(kind),
      steer = ColossusSteer(halfWidth: kind.halfWidth),
      gait = kind.realm == TitanRealm.mar
          ? ColossusGait.ocean
          : ColossusGait.land(kind.height),
      swimGait = kind.realm == TitanRealm.tierra
          ? ColossusGait.tamed(kind.height)
          : null;

  /// Su id (§12.1: `especie@n`; la tortuga de inicio, `tortuga`).
  final String id;

  /// Su lugar en el plan (para que cada ruta sea distinta).
  final int index;
  final ColossusKind kind;
  final ColossusWalker walker;
  final ColossusView view;

  /// La piedra del lomo (§11.2).
  final TitanStoneView stone;
  final ColossusCollider collider;
  final ColossusSteer steer;
  final ColossusGait gait;

  /// El de tierra domado: además cruza el mar nadando (§11.4).
  final ColossusGait? swimGait;
  ColossusPose? before;
  int leg = 0;
  bool planning = false;
  double retryAt = 0;
  bool solid = false;

  /// El pueblo del lomo (§10), si la especie tiene plaza y ya se armó.
  ColossusTownView? town;

  /// Va hacia el viajero para que lo vea (§11.1).
  bool approaching = false;

  /// Cuántas veces cambió de ruta (el coop la reconoce por esto, §11.5).
  int routeId = 0;

  /// Invitado: rapidez para alcanzar el recorrido del anfitrión.
  double guestPace = 1;

  /// Avanza barato lejos de la vista (§12.5).
  bool coasting = false;

  /// No vuelve a probar venir a la vista hasta entonces (s del reloj).
  double approachRetry = 0;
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
    this.coop,
    this.say,
    this.carried,
    this.foundBase,
    TitanStore? store,
  }) : _store = store ?? TitanStore() {
    live = this;
    game.onColossusFrame = _frame;
    // F11 en `--prueba` (§11.8): aparecer junto a un titán.
    final previousSpawn = game.spawnSpot;
    game.spawnSpot = () => _jumpSpot ?? previousSpawn?.call();
    final c = coop;
    if (c != null) {
      final previous = c.onGame;
      c.onGame = (from, data) {
        if (!_onGame(from, data)) previous?.call(from, data);
      };
    }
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

  /// La sala (§11.5): el anfitrión simula; el invitado sigue sus rutas.
  final CoopController? coop;

  /// Un aviso corto en pantalla (la fase 3).
  final void Function(String text)? say;

  /// La obra del lomo de [carrier] toma su marco (centro, arriba y x en
  /// el mundo) cada cuadro (§11.3; lo hace la construcción).
  final void Function(
    String carrier,
    vm.Vector3 center,
    vm.Vector3 up,
    vm.Vector3 east,
  )?
  carried;

  /// Funda la obra del lomo de un titán recién domado (§11.3).
  final void Function(
    String carrier,
    String name,
    vm.Vector3 center,
    vm.Vector3 up,
    vm.Vector3 east,
  )?
  foundBase;

  final TitanStore _store;

  /// Radio del susto de una pisada (§7.3).
  static const scareRadius = 160.0;

  /// Cuánto espera a las aldeas antes de armar el mapa sin ellas (s).
  static const _villageWait = 20.0;

  /// Sólido (choque y lomo) a ≤ esto del viajero (u).
  static const solidReach = 1500.0;

  /// Más lejos que esto del viajero avanza barato (§12.5, u).
  static const coastReach = 4500.0;

  /// Hasta dónde viene a la vista el no visto más cercano (§12.4, u).
  static const scanReach = 12000.0;

  /// Temblor de cámara (§9.5): giro máximo (rad) a ≤ [shakeNear] u de la
  /// pisada, nada desde [shakeFar] u (por la escala de cada uno).
  static const shakeMax = 0.006, shakeNear = 120.0, shakeFar = 900.0;

  int? _seed;
  bool _loading = false;

  /// Lo que se sabe de cada titán (§11.5).
  TitanBook _book = TitanBook();
  bool _bookDirty = false;
  double _bookSaveAt = 0, _placeAt = 0, _scanAt = 0, _poseAt = 0;

  /// La calma en curso (§11.2) y de quién.
  TitanRite? _rite;
  _Live? _riteOf;

  /// El panel del titán domado (§11.4) y de cuál.
  final ValueNotifier<TitanPanel?> panel = ValueNotifier(null);
  _Live? _panelOf;
  String? _panelMsg;
  double _panelAt = 0;

  /// La sala vista por última vez, y si el invitado ya recibió los
  /// titanes del anfitrión.
  Object? _sessionSeen;
  bool _gotWorld = false;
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
    if (identical(live, this)) live = null;
    _saveBook();
    _clearAll();
    _worker?.dispose();
    _worker = null;
    // Un `ColossusPlanWorker.start` todavía en vuelo ve otra semilla y
    // suelta su hilo (`mundos.md` §8.5).
    _seed = null;
    panel.dispose();
    game.onColossusFrame = null;
  }

  void _clearAll() {
    for (final l in _live) {
      l.view.dispose();
      l.stone.dispose();
      l.town?.dispose();
      game.flightWorld.obstacles.remove(('coloso', l.id));
      game.flightWorld.cameraSolids.remove(('coloso', l.id));
      game.flightWorld.decks.remove(('coloso', l.id));
    }
    _live.clear();
    _rite = null;
    _riteOf = null;
    _closePanel();
    game.flightWorld.deck = null;
    game.flightWorld.floors.remove(_campKey);
    game.rainRoofs.remove(_campKey);
  }

  /// Si esta máquina simula los titanes: sola o anfitriona (§11.5).
  bool get _authority {
    final s = coop?.session;
    return s == null || s.isHost;
  }

  void _frame(double dt) {
    _runDeckProbe();
    final config = game.config;
    if (config?.atlas == null) return;
    if (config!.seed != _seed) _reset(config.seed);
    _watchSession();
    if (_live.isEmpty) {
      if (!_loading && _authority) {
        _waited += dt;
        final v = villages();
        if (v != null || _waited > _villageWait) _load(config, v);
      }
      return;
    }
    _clock += dt;
    if (photoDir != null) _photoTick(dt);
    if (jitterProbe) _jitterTick();
    final camera = game.cameraPosition;
    final me = game.localState.active.position;
    final host = _authority;
    _Live? riding;
    _Live? shadowOf;
    var shadowD = ColossusView.farOut;
    for (final l in _live) {
      final w = l.walker;
      final bond = _book[l.id];
      // Quieto mientras se calma o se fotografía (`--foto-titanes`).
      // (La vista de la sombra pasando lo deja andar.)
      // El de tierra domado nada por el mar (§11.4): medio hundido, con el
      // lomo y la aldea afuera.
      if (l.swimGait != null) {
        w.swimWater = _radius;
        w.swimFloor = bond.tamed
            ? _radius - l.kind.rimY * l.kind.scale * swimSink
            : null;
      }
      w.hold = shotHold || bond.holds ||
          identical(_riteOf, l) ||
          (identical(_photoOf, l) && _photoWhat != 'paso');
      // Lejos de la vista, el que viene a mostrarse camina al doble.
      w.pace = !host
          ? l.guestPace
          : (!bond.tamed && l.approaching && w.center.distanceTo(me) > 4500)
          ? 2
          : 1;
      // Lejos de la vista y sin nadie: avanza barato (§12.5).
      l.coasting =
          w.center.distanceTo(me) > coastReach &&
          !identical(_riteOf, l) &&
          !identical(_panelOf, l);
      if (l.coasting) {
        w.coast(dt);
        if (l.solid) _solid(l, false);
        if (host) _atEnd(l, bond);
        continue;
      }
      l.before = l.collider.pose;
      w.update(dt);
      l.collider.update(w);
      if (host) _atEnd(l, bond);
      if (host && l.kind.realm == TitanRealm.tierra) _steer(l);
      if (!bond.seen && w.center.distanceTo(me) <= 3800) {
        bond.seen = true;
        _bookDirty = true;
      }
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
      // La gran sombra del de cielo en el suelo (§12.3): la del más
      // cercano a la cámara.
      if (l.kind.realm == TitanRealm.cielo) {
        final d = w.center.distanceTo(camera);
        if (d < shadowD) {
          shadowD = d;
          shadowOf = l;
        }
      }
      final pose = l.collider.pose;
      if (pose != null) {
        l.town?.update(dt, pose, me, game.hour.value);
        l.stone.update(
          dt,
          pose,
          me,
          tamed: bond.tamed,
          calm: identical(_riteOf, l) ? _rite?.fraction : null,
        );
        // La obra del lomo va con él (§11.3).
        if (bond.tamed) {
          final c = l.kind.baseCenter..y += ColossusCollider.skin;
          carried?.call(l.id, pose.toWorld(c), pose.up, pose.right);
        }
      }
    }
    if (shadowOf case final l?) {
      // Proyectada por el sol; lo que tapa en la cámara apaga los rayos
      // de sol del aire (§12.3).
      game.titanShade = l.view.groundShadow(
        dt,
        l.walker.center,
        game.sunDirection,
        l.walker.heading,
        (l.kind.shellW + 150) * l.kind.scale * 1.2,
        camera,
        _shadowGround,
      );
    } else {
      TitanGroundShadow.clear();
      game.titanShade = 0;
    }
    _cloudShadow(camera);
    _hearRumors(me);
    _ride(riding, me);
    _campFloors(riding);
    _carryBird(riding);
    game.onDecksMoved?.call(_deckMotion);
    _stepQuake(dt);
    _stepRite(dt, me);
    _stepPanel(me);
    if (host) {
      _scan(me);
      _keepPlaces();
      _broadcastPoses();
      if (_bookDirty && _clock - _bookSaveAt > 15) _saveBook();
    }
  }

  /// Choque cerca del viajero (§9.1): las formas del cuerpo en los
  /// obstáculos del mundo; lejos se quitan.
  void _solid(_Live l, bool near) {
    final obstacles = game.flightWorld.obstacles;
    final key = ('coloso', l.id);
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
      // La cámara no se mete en el caparazón (§9.1), vayas encima o no.
      game.flightWorld.cameraSolids[key] = town == null
          ? l.collider.insideShell
          : (p) {
              final pose = l.collider.pose;
              return l.collider.insideShell(p) ||
                  (pose != null && town.inRoof(pose, p));
            };
      // Las criaturas pisan el lomo aunque el viajero no vaya encima
      // (§12.6.4).
      game.flightWorld.decks[key] = l.collider.deckRadius;
      l.solid = true;
    } else if (l.solid) {
      obstacles.remove(key);
      game.flightWorld.cameraSolids.remove(key);
      game.flightWorld.decks.remove(key);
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
    // En el campamento (§10.4) los pisos llegan más alto.
    final camp = l.town?.holds(l.collider.pose!, me) ?? false;
    if (h == null || local.y - h > (camp ? 5.5 : 3)) return;
    final delta = l.collider.carry(me, from) - me;
    if (delta.length2 > 1e-10 && delta.length < 5) game.carry(delta);
    _keepOnDeck(l);
  }

  static const _campKey = ('coloso', 'campamento');

  /// Los pisos, escaleras y techos del campamento del lomo (§10.4), como
  /// los de una obra: se suben, tapan la cabeza y no dejan pasar la lluvia.
  void _campFloors(_Live? l) {
    final world = game.flightWorld, state = game.localState;
    final body = state.mounted ? state.bird.body : state.rider;
    final town = l?.town, pose = l?.collider.pose;
    if (town == null || pose == null || !town.holds(pose, body.position)) {
      world.floors.remove(_campKey);
      game.rainRoofs.remove(_campKey);
      return;
    }
    vm.Vector3 local() => l!.collider.pose!.toLocal(body.position);
    final at = local();
    final feet = at.y -
        town.town.deck -
        (state.mounted
            ? state.bird.genome.groundOffset
            : TravelerBody.feetBelowCenter);
    if (!state.mounted && state.rider.mode != MotionMode.grounded) {
      final most = ColossusTown.walkway.headroom(at.x, at.z, feet);
      if (most != null && feet > most) {
        game.carry(-body.position.normalized() * (feet - most));
        state.rider.climb = math.min(state.rider.climb, 0);
      }
    }
    final r = body.position.length;
    world.floors[_campKey] =
        (d) => town.floorRadius(l!.collider.pose!, d, r, feet);
    game.rainRoofs[_campKey] =
        (d) => town.floorRadius(l!.collider.pose!, d, r, double.infinity);
  }

  /// `--sin-sombra-nubes`: sin la sombra en las nubes (para comparar
  /// antes y después con el mismo juego).
  static bool noCloudShadow = false;

  /// La sombra del titán del cielo más cercano en las nubes (§12.4):
  /// la elipse de su cuerpo con las aletas, para el shader de nubes.
  void _cloudShadow(vm.Vector3 camera) {
    _Live? best;
    var bestD = 4000.0;
    for (final l in _live) {
      if (l.kind.realm != TitanRealm.cielo || l.coasting) continue;
      final d = l.walker.center.distanceTo(camera);
      if (d < bestD) {
        bestD = d;
        best = l;
      }
    }
    final l = best;
    if (l == null || noCloudShadow) {
      CloudRenderer.titanShadow = null;
      return;
    }
    final w = l.walker, k = l.kind;
    final up = w.center.normalized();
    final c = w.center + up * (k.rimY * k.scale);
    final half = k.halfWidth;
    final long = (k.shellL + 70) * k.scale;
    CloudRenderer.titanShadow = vm.Vector4(c.x, c.y, c.z, half);
    final f = w.forward;
    CloudRenderer.titanAxis = vm.Vector4(f.x, f.y, f.z, long / half);
  }

  /// Caminando no se pasa del borde del lomo ([ColossusCollider.edge]):
  /// de un titán solo te baja el salto (§12.6.1; antes se salía caminando
  /// por el costado y caía a la nieve).
  void _keepOnDeck(_Live l) {
    final s = game.localState;
    if (s.mounted || !s.rider.isGrounded) return;
    final me = s.rider.position;
    final to = l.collider.keepIn(me);
    if (to == null) return;
    final delta = to - me;
    if (delta.length < 5) game.carry(delta);
  }

  /// El ave sola, posada en un lomo, va con él (§12.6.1: si no, el titán
  /// se iba y el ave quedaba flotando donde estaba; no se podía volver a
  /// montar). Si el viajero está en el lomo de [riding], también la lleva
  /// mientras vuela sobre él (hasta 150 u arriba): así se posa a su lado
  /// como en tierra firme (antes perseguía un punto que se le iba y no se
  /// posaba nunca).
  void _carryBird(_Live? riding) {
    final s = game.localState;
    if (s.mounted) return;
    // Su ancla (donde se posa o espera), si cae en un lomo: va con él
    // (§12.6.4). Hasta 150 u sobre él: se posa bajando.
    final anchor = s.bird.anchor;
    if (anchor.length2 > 1) {
      for (final l in _live) {
        final from = l.before;
        if (l.coasting || from == null || !l.solid) continue;
        final m = l.collider.deckMotion(anchor, from, above: 150);
        if (m == null) continue;
        if (m.length2 > 1e-12 && m.length < 5) game.carryBirdAnchor(m);
        break;
      }
    }
    final bird = s.bird.body.position;
    for (final l in _live) {
      final from = l.before, pose = l.collider.pose;
      if (l.coasting || from == null || pose == null) continue;
      if (l.walker.center.distanceTo(bird) > solidReach * l.kind.scale) {
        continue;
      }
      final local = from.toLocal(bird);
      final h = l.collider.deckHeight(local.x, local.z);
      if (h == null) continue;
      final over = local.y - h;
      final near = identical(l, riding) ? over < 150 && over > -3 : over.abs() <= 3;
      if (!near) continue;
      final delta = pose.toWorld(local) - bird;
      if (delta.length2 > 1e-10 && delta.length < 5) game.carryBird(delta);
      return;
    }
  }

  /// Cuánto se movió en este paso el lomo bajo [p] (§12.6.4), o null.
  vm.Vector3? _deckMotion(vm.Vector3 p, double above) {
    for (final l in _live) {
      final from = l.before;
      if (l.coasting || from == null || !l.solid) continue;
      final m = l.collider.deckMotion(p, from, above: above);
      if (m != null) return m.length < 5 ? m : null;
    }
    return null;
  }

  /// Aparta al ave posada junto a la piedra de [l] (no tapa el panel).
  void _clearStone(_Live l) {
    final s = game.localState, pose = l.collider.pose;
    if (s.mounted || pose == null) return;
    final stone = pose.toWorld(l.kind.stone);
    final bird = s.bird.body.position;
    final away = bird - stone;
    away.sub(pose.up * away.dot(pose.up));
    if (away.length > 6) return;
    final dir = away.length2 < 1e-6 ? -pose.right : away.normalized();
    // Del otro lado de la piedra que el viajero, a 8 u.
    final me = game.localState.active.position - stone;
    final side = me.dot(dir) > 0 ? -dir : dir;
    final to = stone + side * 8;
    final local = pose.toLocal(to);
    final h = l.collider.deckHeight(local.x, local.z);
    if (h == null) return;
    game.carryBird(pose.toWorld(vm.Vector3(local.x, h, local.z)) - bird);
  }

  /// Rumbo (§9.2): cada 6 s mira adelante y se desvía si hace falta.
  void _steer(_Live l) {
    if (_clock < l.steer.nextCheck) return;
    final map = _map;
    final w = l.walker;
    // Lo que va sobre su propio lomo (su obra, una fogata) no se esquiva
    // (§11.3): está a menos de su medio ancho de él.
    final d = w.direction, r = w.route.planetRadius, half = l.kind.halfWidth;
    final zones = [
      ..._zones,
      for (final z in keepouts?.call() ?? const <ProtectedZone>[])
        if (((z.x - d.x) * (z.x - d.x) +
                    (z.y - d.y) * (z.y - d.y) +
                    (z.z - d.z) * (z.z - d.z)) *
                r *
                r >
            half * half)
          z,
    ];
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
          : (d) => map.standable(map.cellOf(d.x, d.y, d.z), _gaitOf(l)),
    );
    if (out != null) _follow(l, out);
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
    if (_seed != null) _saveBook();
    _seed = seed;
    _clearAll();
    _map = null;
    _worker?.dispose();
    _worker = null;
    _zones = const [];
    _loading = false;
    _waited = 0;
    _clock = 0;
    _gotWorld = false;
    _book = TitanBook.fromJson(_authority ? _store.load(seed) : null);
    _bookDirty = false;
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
    final plan = <TitanPlan>[
      if (first != null)
        (id: 'tortuga', kind: ColossusKind.tortuga, route: first),
      ...others,
    ];
    for (final (:id, :kind, route: planned) in plan) {
      // Domado: aparece donde quedó (§11.5).
      final bond = _book[id];
      final at = bond.at, heading = bond.heading;
      final parked = bond.tamed && at != null && heading != null
          ? _parking(at, heading)
          : null;
      final route = parked ?? planned;
      await _spawn(
        id,
        kind,
        route,
        seed,
        start: parked == null ? 0 : route.length,
      );
      if (_seed != seed) return;
      if (parked != null && bond.order == TitanOrder.ir) {
        final target = bond.target;
        if (target != null) unawaited(_goToward(_live.last, target));
      }
    }
    // Sin colosales (ningún lugar a la vista ni corredores): no se
    // vuelve a probar hasta otro planeta.
  }

  /// El suelo para la sombra: el terreno o el agua, lo más alto.
  double _shadowGround(vm.Vector3 d) =>
      math.max(game.flightWorld.floorRadius(d), _radius);

  /// Las mallas, una por especie (§12.5): las comparten todos los de esa
  /// especie.
  // Por forma: cada planeta generado tiene las suyas (§7).
  final Map<TitanForm, Future<ColossusMeshData>> _meshes = {};

  /// Pone a andar el titán [id] ([kind]) por [route] desde [start]: de
  /// tierra camina; de mar nada y de cielo vuela (§12.3).
  Future<_Live?> _spawn(
    String id,
    ColossusKind kind,
    ColossusRoute route,
    int seed, {
    double start = 0,
  }) async {
    final mesh = await _meshes.putIfAbsent(kind.form, () => _meshAsync(kind));
    if (_seed != seed || _liveOf(id) != null) return null;
    final ground = game.flightWorld.floorRadius;
    final w = kind.realm == TitanRealm.tierra
        ? ColossusWalker(
            route,
            ground,
            speed: ColossusPlan.speed * kind.form.speedScale,
            start: start,
            scale: kind.scale,
            dims: kind.dims,
          )
        : ColossusFloater(
            route,
            ground,
            flies: kind.realm == TitanRealm.cielo,
            seaRadius: _radius,
            waterY: kind.waterY,
            speed:
                ColossusPlan.speed *
                kind.form.speedScale *
                (kind.realm == TitanRealm.mar ? seaPace : 1),
            start: start,
            scale: kind.scale,
            dims: kind.dims,
            flyHeight: kind.form.flyHeight ?? ColossusFloater.skyHeight,
          );
    final view = ColossusView(
      mesh,
      skyShadow: kind.realm == TitanRealm.cielo,
      skyFill: kind.realm == TitanRealm.cielo && kind.form.generated
          ? vm.Vector3(0.09, 0.11, 0.14)
          : null,
    );
    final live = _Live(id, _live.length, kind, w, view);
    // Lo sólido de encima del lomo (§12.6.2).
    live.collider.props = mesh.props;
    game.scene.add(view.root);
    game.scene.add(live.stone.root);
    _live.add(live);
    if (kind.hasTown) unawaited(_addTown(live, seed));
    return live;
  }

  /// Una ruta corta que termina en [at] mirando a [heading]: el titán
  /// domado vuelve a aparecer ahí, quieto.
  ColossusRoute _parking(vm.Vector3 at, vm.Vector3 heading) {
    final r = game.flightWorld.floorRadius(at.normalized());
    final up = at.normalized();
    final h = (heading - up * heading.dot(up))..normalize();
    final back = (up - h * (40 / r))..normalize();
    return ColossusRoute([back, up], r);
  }

  /// Arma el pueblo del lomo de [l] (§10) en un isolate y lo pone.
  Future<void> _addTown(_Live l, int seed) async {
    final town = ColossusTown.of(l.kind, seed);
    if (town == null) return;
    final meshes = await _townMeshAsync();
    if (_seed != seed || !_live.contains(l)) return;
    final view = ColossusTownView(town, meshes);
    game.scene.add(view.root);
    l.town = view;
  }

  /// La gente de los pueblos del lomo y las piedras de los titanes a las
  /// que la E puede hablarle o tocar (`recursos.md` §5.1, §11.2).
  Iterable<InteractOffer> interactOffers() sync* {
    final me = game.localState.active.position;
    final talk = this.talk;
    for (final l in _live) {
      final town = l.town;
      if (town != null && talk != null) yield* town.offers(me, talk);
      final pose = l.collider.pose;
      if (pose == null || identical(_riteOf, l)) continue;
      final foot = pose.toWorld(l.kind.stone);
      if (foot.distanceTo(me) > TitanRite.startReach + 2) continue;
      final tamed = _book[l.id].tamed;
      final name = 'la ${l.kind.label}';
      yield InteractOffer(
        key: ('titan', l.id),
        point: foot + pose.up * 1.7,
        radius: 0.8,
        reach: TitanRite.startReach + 1.2,
        label: tamed ? 'E  Guiar a $name' : 'E  Calmar a $name',
        name: 'Piedra del lomo',
        act: () {
          tamed ? _togglePanel(l) : _startRite(l);
          return true;
        },
      );
    }
  }

  // ── Brújula y atajo de prueba (§11.8) ─────────────────────────────

  /// Lo que se sabe de cada titán vivo, para las pistas (§11.8.1).
  List<TitanSpot> _spots() => [
    for (final l in _live)
      (
        realm: l.kind.realm,
        at: l.walker.center,
        seen: _book[l.id].seen || _book[l.id].tamed,
        rumored: _book[l.id].rumored,
      ),
  ];

  /// El de la partida (para el tráiler, `trailer.md` §2).
  static ColossusController? live;

  /// Dónde está cada titán vivo ahora (centro del cuerpo) y si es del
  /// cielo (`trailer.md` §2–§3).
  List<({vm.Vector3 at, bool sky})> get titanCenters => [
    for (final l in _live)
      (at: l.walker.center.clone(), sky: l.kind.realm == TitanRealm.cielo),
  ];

  /// Los titanes vivos, para las tomas (`trailer.md` §6.2).
  List<({ColossusKind kind, ColossusWalker walker})> get titans => [
    for (final l in _live) (kind: l.kind, walker: l.walker),
  ];

  /// Para las tomas: todos quietos mientras carga el lugar.
  static bool shotHold = false;

  /// Para las tomas: el viajero de pie en (x, z) del lomo de [w], mirando
  /// adelante. false si el lomo todavía no tiene pose.
  bool standOnDeck(ColossusWalker w, double x, double z) {
    for (final l in _live) {
      if (!identical(l.walker, w)) continue;
      w.update(0);
      l.collider.update(w);
      return _putOnDeck(l, x: x, z: z);
    }
    return false;
  }

  /// Los titanes de la brújula (§11.8, §11.8.1; ids negativos, propios):
  /// los de tierra a ≤ 3 km, los de mar y cielo a ≤ 9 km y, de cada
  /// reino, el más cercano visto o rumoreado a cualquier distancia.
  List<({int id, String name, vm.Vector3 at})> radarBlips() {
    final me = game.localState.active.position;
    final spots = _spots();
    return [
      for (final i in TitanHints.marked(spots, me))
        (
          id: -100 - _live[i].index,
          name: spots[i].seen || !spots[i].rumored
              ? _live[i].kind.label
              : '${_live[i].kind.label} (rumor)',
          at: _live[i].walker.center.clone(),
        ),
    ];
  }

  /// Cuándo se vuelve a mirar si hay una aldea cerca (s de [_clock]).
  double _rumorAt = 0;

  /// Rumores en las aldeas (§11.8.1): cerca de una, el más cercano no
  /// visto de cada reino queda rumoreado y sale un aviso.
  void _hearRumors(vm.Vector3 me) {
    if (_clock < _rumorAt) return;
    _rumorAt = _clock + 2;
    final world = villages();
    if (world == null ||
        world.near(me, TitanHints.villageReach, _radius).isEmpty) {
      return;
    }
    final spots = _spots();
    final heard = TitanHints.rumors(spots, me);
    if (heard.isEmpty) return;
    for (final i in heard) {
      _book[_live[i].id].rumored = true;
    }
    _bookDirty = true;
    _notify(
      TitanHints.rumorText([
        for (final i in heard)
          (
            label: _live[i].kind.label,
            realm: spots[i].realm,
            // En metros (1 u ≈ 8,5 m).
            d: spots[i].at.distanceTo(me) * Radar.metersPerUnit,
            toward: TitanHints.toward(me, spots[i].at),
          ),
      ]),
    );
  }

  /// F11 (§12.6): los ya visitados y el reino que toca.
  final Set<String> _jumped = {};
  int _jumpRealm = 0;
  (vm.Vector3, vm.Vector3)? _jumpSpot;

  /// F11 en `--prueba` (§11.8, §12.6): recorre los titanes por reino (el
  /// más cercano de tierra, de cielo, de mar, y después los siguientes).
  /// Montado deja al viajero en el aire a ~60 u del costado del titán, a
  /// la altura de su lomo y mirándolo; a pie, en su plaza junto a la
  /// piedra. Cada F11 pasa al siguiente sin repetir ([_nextJump]). false si no
  /// es `--prueba`.
  bool testJump({bool dev = false}) {
    if (!TestMode.on && !dev) return false;
    if (_live.isEmpty) {
      say?.call('Los titanes todavía no caminan');
      return true;
    }
    final s = game.localState;
    final me = s.active.position;
    final l = _nextJump(me);
    final w = l.walker, k = l.kind;
    // Si avanzaba barato, que acomode el cuerpo y el choque ya.
    if (l.coasting) {
      w.update(0);
      l.collider.update(w);
      l.coasting = false;
    }
    // La plaza (el suelo del cuerpo está a la altura de la cadera abajo).
    final lift = (k.plazaY - k.dims.hipHeight) * k.scale;
    final plaza = w.center + w.up * lift;
    if (s.mounted) {
      final side = k.halfWidth + 60;
      final air = plaza + w.right * side + w.up * 30;
      game.carry(air - s.active.position);
      final body = s.active;
      final toward = w.center - air;
      final look = (toward - body.up * toward.dot(body.up))..normalize();
      final f = body.forward - body.up * body.forward.dot(body.up);
      final ang = math.atan2(f.cross(look).dot(body.up), f.dot(look));
      // El signo del giro de `turnBy`, comprobado con el mismo cuaternión.
      final t = vm.Quaternion.axisAngle(body.up, ang).rotated(f.normalized());
      game.turnBy(t.dot(look) > 0.99 ? ang : -ang);
    } else if (k.realm == TitanRealm.tierra) {
      // A pie, el de tierra: en un claro a ~60 u de su costado, mirándolo
      // (pedido 2026-12-08: no en un bosque cerrado ni bajo el cuerpo).
      final spot = _clearing(w, k.halfWidth + 60);
      _jumpSpot = (spot, w.center.clone());
      game.respawn();
      _jumpSpot = null;
    } else {
      // A pie, el de mar o de cielo: en su plaza junto a la piedra (de
      // otro modo no se llega a pie).
      final stone = plaza + w.forward * (k.stone.z);
      final spot = stone + w.right * 3 + w.up * 1.5;
      _jumpSpot = (spot, stone);
      game.respawn();
      _jumpSpot = null;
      // El aparecer va al suelo: de ahí, al lomo (con el ave, lejos de la
      // piedra).
      final delta = spot - game.localState.active.position;
      game.carry(delta);
      game.carryBird(delta);
      _solid(l, true);
      _clearStone(l);
    }
    final realm = switch (k.realm) {
      TitanRealm.tierra => 'tierra',
      TitanRealm.mar => 'mar',
      TitanRealm.cielo => 'cielo',
    };
    say?.call('Prueba ($realm): junto a la ${k.label} · F11 el siguiente');
    return true;
  }

  /// El lugar más despejado a [reach] u del centro de [w], alrededor de
  /// él (12 rumbos, empezando por su derecha): sin copas de árboles, ni
  /// agua, ni bajo el cuerpo.
  vm.Vector3 _clearing(ColossusWalker w, double reach) {
    final world = game.flightWorld;
    final sea = world.seaRadius;
    final up = w.direction;
    vm.Vector3? best;
    var bestScore = double.infinity;
    for (var i = 0; i < 12; i++) {
      final a = i * math.pi / 6;
      final side = w.right * math.cos(a) + w.heading * math.sin(a);
      final dir = (up + side * (reach / _radius))..normalize();
      final ground = world.floorRadius(dir);
      final height = ground - sea;
      final p = dir * ground;
      final cover = height <= 1
          ? 2.0
          : canopyCover(
              p,
              world.sampler.sample(dir.x, dir.y, dir.z).biome,
              height,
            ).cover;
      // A igual cobertura, el de la derecha (el primero).
      final score = cover + i * 0.001;
      if (score < bestScore) {
        bestScore = score;
        best = p;
      }
    }
    return best ?? w.center.clone();
  }

  /// El próximo de F11 (§12.6): rota tierra → cielo → mar; en cada
  /// reino, el más cercano a [me] que todavía no se visitó. Nunca vuelve a
  /// uno ya visitado hasta pasar por todos (prueba 2026-12-08: volvía a la
  /// Manta y no llegaba a ninguno de mar).
  _Live _nextJump(vm.Vector3 me) {
    const order = [TitanRealm.tierra, TitanRealm.cielo, TitanRealm.mar];
    if (_live.every((l) => _jumped.contains(l.id))) _jumped.clear();
    for (var k = 0; k < order.length; k++) {
      final realm = order[(_jumpRealm + k) % order.length];
      _Live? best;
      for (final l in _live) {
        if (l.kind.realm != realm || _jumped.contains(l.id)) continue;
        if (best == null ||
            l.walker.center.distanceTo(me) <
                best.walker.center.distanceTo(me)) {
          best = l;
        }
      }
      if (best != null) {
        _jumpRealm = (_jumpRealm + k + 1) % order.length;
        _jumped.add(best.id);
        return best;
      }
    }
    return _live.first;
  }

  // ── Fotos de prueba (`--foto-titanes`, §12.7) ─────────────────────

  /// `--foto-titanes <carpeta>`: con `--prueba`, pasa solo por vistas
  /// fijas de los titanes (el lomo a pie, desde 300 u, desde abajo y la
  /// sombra) y escribe el nombre de cada una en `estado.txt` cuando está
  /// lista; un script de afuera saca la captura. Al final escribe «fin».
  static String? photoDir;

  /// `--prueba-lomo` (§12.6.2): al cargar corre la prueba del lomo de
  /// todas las especies y escribe `prueba_lomo.txt` (en la carpeta de
  /// `--foto-titanes` si la hay; si no, donde se abrió el juego).
  static bool deckProbe = false;
  bool _deckProbeStarted = false;

  void _runDeckProbe() {
    if (!deckProbe || _deckProbeStarted) return;
    _deckProbeStarted = true;
    say?.call('Prueba del lomo: corriendo…');
    final forms = TitanForms.active;
    WorkerPool.heavy.run(_deckProbeJob, forms).then((text) {
      final dir = photoDir ?? Directory.current.path;
      File('$dir${Platform.pathSeparator}prueba_lomo.txt').writeAsStringSync(
        text,
      );
      say?.call('Prueba del lomo: ${text.split('\n').first}');
    });
  }

  /// Mayús+F11 en `--prueba` (§12.6.2): a pie en el centro del lomo del
  /// titán más cercano, de cualquier reino. false si no es `--prueba`.
  bool testDeck() {
    if (!TestMode.on) return false;
    if (_live.isEmpty) {
      say?.call('Los titanes todavía no caminan');
      return true;
    }
    final s = game.localState;
    if (s.mounted) {
      say?.call('Shift+F11 es a pie: baja del ave primero');
      return true;
    }
    final me = s.active.position;
    _Live? l;
    for (final c in _live) {
      if (l == null ||
          c.walker.center.distanceTo(me) < l.walker.center.distanceTo(me)) {
        l = c;
      }
    }
    final live = l!;
    if (!_putOnDeck(live)) return true;
    say?.call('Prueba: en el centro del lomo de la ${live.kind.label}');
    return true;
  }

  /// Pone al viajero a pie en el centro del lomo de [live] (false si el
  /// lomo todavía no tiene pose).
  bool _putOnDeck(_Live live, {double x = 0, double z = 0}) {
    final w = live.walker;
    if (live.coasting) {
      w.update(0);
      live.collider.update(w);
      live.coasting = false;
    }
    final col = live.collider;
    final pose = col.pose;
    final h = col.deckHeight(x, z);
    if (pose == null || h == null) return false;
    final spot = pose.toWorld(vm.Vector3(x, h + 0.15, z));
    _jumpSpot = (spot, spot + pose.forward * 10);
    game.respawn();
    _jumpSpot = null;
    final delta = spot - game.localState.active.position;
    game.carry(delta);
    game.carryBird(delta);
    _solid(live, true);
    _clearStone(live);
    return true;
  }

  // ── Prueba del temblor en el lomo (§12.6.3) ──────────────────────────

  /// `--prueba-temblor`: a pie y quieto en el centro del lomo de la
  /// tortuga, la isla y la Manta (andando), mide cuadro a cuadro dónde se
  /// dibujan el viajero y la cámara respecto del lomo dibujado, y escribe
  /// `prueba_temblor.txt`.
  static bool jitterProbe = false;

  static const _jitterKinds = [
    ColossusKind.tortuga,
    ColossusKind.isla,
    ColossusKind.manta,
  ];

  int _jitterStage = -1;
  double _jitterAt = 0;
  _Live? _jitterOf;
  bool _jitterHooked = false;
  final _jitterRider = <vm.Vector3>[];
  final _jitterEye = <vm.Vector3>[];
  final _jitterOrigin = <vm.Vector3>[];
  final _jitterLines = <String>[];

  void _jitterTick() {
    if (!_jitterHooked) {
      // Se mide al final del cuadro: lo que se dibuja (viajero, cámara y
      // lomo) ya está puesto.
      _jitterHooked = true;
      final previous = game.onBuildFrame;
      game.onBuildFrame = (dt) {
        previous?.call(dt);
        _jitterSample();
      };
    }
    if (_jitterStage < 0) {
      if (_clock < 25) return;
      _jitterStage = 0;
      _jitterStart();
      return;
    }
    if (_jitterStage >= _jitterKinds.length) return;
    if (_clock - _jitterAt <= 10) return;
    _jitterReport();
    _jitterStage++;
    if (_jitterStage < _jitterKinds.length) {
      _jitterStart();
      return;
    }
    final text = _jitterLines.join('\n');
    try {
      File('${Directory.current.path}${Platform.pathSeparator}'
              'prueba_temblor.txt')
          .writeAsStringSync('$text\n');
    } on FileSystemException {
      // Sin carpeta.
    }
    say?.call('Prueba del temblor: lista');
  }

  void _jitterStart() {
    _jitterAt = _clock;
    _jitterRider.clear();
    _jitterEye.clear();
    _jitterOrigin.clear();
    final kind = _jitterKinds[_jitterStage];
    _jitterOf = null;
    for (final l in _live) {
      if (l.kind == kind) {
        _jitterOf = l;
        break;
      }
    }
    final l = _jitterOf;
    if (l == null || !_putOnDeck(l)) _jitterOf = null;
  }

  void _jitterSample() {
    final l = _jitterOf;
    if (l == null || _jitterStage < 0) return;
    final t = _clock - _jitterAt;
    // 4 s para asentarse, 6 s de medición.
    if (t < 4 || t > 10) return;
    final pose = l.collider.pose;
    if (pose == null) return;
    _jitterRider.add(pose.toLocal(game.riderDrawBase));
    _jitterEye.add(pose.toLocal(game.cameraPosition));
    _jitterOrigin.add(pose.origin.clone());
  }

  void _jitterReport() {
    final name = _jitterKinds[_jitterStage].name;
    if (_jitterOf == null || _jitterRider.length < 10) {
      _jitterLines.add('$name: sin datos');
      return;
    }
    // Paso de un cuadro al siguiente (mm) y su segunda diferencia (el
    // temblor: un movimiento parejo no la sube).
    List<double> steps(List<vm.Vector3> p) => [
      for (var i = 1; i < p.length; i++) p[i].distanceTo(p[i - 1]) * 1000,
    ];
    List<double> jerk(List<vm.Vector3> p) => [
      for (var i = 2; i < p.length; i++)
        (p[i] - p[i - 1] * 2 + p[i - 2]).length * 1000,
    ];
    String stats(List<double> v) {
      final s = [...v]..sort();
      final mean = s.reduce((a, b) => a + b) / s.length;
      final p95 = s[(s.length * 0.95).floor().clamp(0, s.length - 1)];
      return 'media ${mean.toStringAsFixed(2)} · p95 '
          '${p95.toStringAsFixed(2)} · máx ${s.last.toStringAsFixed(2)} mm';
    }

    final r = _jitterRider, e = _jitterEye, o = _jitterOrigin;
    final drift = r.last.distanceTo(r.first) * 1000;
    final speed = o.last.distanceTo(o.first) / 6;
    _jitterLines
      ..add('$name (${r.length} cuadros, el lomo anda a '
          '${speed.toStringAsFixed(2)} u/s):')
      ..add('  viajero/lomo, paso por cuadro: ${stats(steps(r))}')
      ..add('  viajero/lomo, temblor (2.ª dif.): ${stats(jerk(r))}')
      ..add('  viajero/lomo, deriva en 6 s: ${drift.toStringAsFixed(1)} mm')
      ..add('  cámara/lomo, paso por cuadro: ${stats(steps(e))}')
      ..add('  cámara/lomo, temblor (2.ª dif.): ${stats(jerk(e))}');
  }

  /// `--foto-titanes-planeta`: en vez de las vistas fijas, cada titán del
  /// planeta de lejos, de cerca y en su lomo (`fauna_por_planeta.md` §7).
  static bool planetPhotos = false;

  /// Las vistas: nombre, especie y qué hacer.
  static List<(String, ColossusKind, String)> get _photos => campPhotos
      ? _campPhotos
      : sunPhotos
      ? _sunPhotos
      : planetPhotos
      ? _planetPhotos()
      : _classicPhotos;

  /// `ALAS_FOTO_TITAN=campamento` (§10.4): el campamento del lomo de cerca.
  static final bool campPhotos =
      Platform.environment['ALAS_FOTO_TITAN'] == 'campamento';

  static const _campPhotos = [
    ('campamento_frente', ColossusKind.tortuga, 'camp0'),
    ('campamento_lado', ColossusKind.tortuga, 'camp1'),
    ('campamento_arriba', ColossusKind.tortuga, 'camp2'),
    ('campamento_lejos', ColossusKind.tortuga, 'camp3'),
  ];

  /// `--foto-titan-sol` (§12.7): la Manta delante del sol, desde su sombra
  /// en el suelo, y su sombra proyectada vista de costado.
  static bool sunPhotos = false;

  static const _sunPhotos = [
    ('sol_contraluz', ColossusKind.manta, 'contraluz'),
    ('sol_contraluz_cerca', ColossusKind.manta, 'contraluz2'),
    ('sol_sombra', ColossusKind.manta, 'sombrasol'),
    ('sol_sombra_a_pie', ColossusKind.manta, 'sombrapie'),
    ('sol_agua_brillo', ColossusKind.manta, 'aguabrillo'),
  ];

  /// `--foto-titan-cruza` (§11.4): la tortuga de la aldea, domada, a mitad
  /// de un cruce de mar hacia otro continente.
  static bool crossPhoto = false;
  bool _crossReady = false;

  static List<(String, ColossusKind, String)>? _planetList;
  static List<(String, ColossusKind, String)> _planetPhotos() =>
      _planetList ??= crossPhoto
      ? [
          // Primero en el lomo, mirando la aldea: lleva al viajero allá
          // (lo lejano no se dibuja).
          ('cruza_aldea', ColossusKind.tortuga, 'aldea'),
          ('cruza_lejos', ColossusKind.tortuga, 'lejos2'),
          ('cruza_entero', ColossusKind.tortuga, 'entero'),
          ('cruza_perfil', ColossusKind.tortuga, 'perfil'),
          ('cruza_borde', ColossusKind.tortuga, 'borde'),
        ]
      : [
        for (final r in TitanRealm.values)
          for (final k in ColossusKind.of(r)) ...[
            ('${k.name}_lejos', k, 'lejos2'),
            ('${k.name}_entero', k, 'entero'),
            ('${k.name}_perfil', k, 'perfil'),
          ],
      ];

  static const _classicPhotos = [
    ('manta_lomo', ColossusKind.manta, 'lomo'),
    ('manta_lomo_atras', ColossusKind.manta, 'atras'),
    ('manta_lomo_lado', ColossusKind.manta, 'lado'),
    ('manta_borde', ColossusKind.manta, 'borde'),
    ('manta_300', ColossusKind.manta, '300'),
    ('manta_abajo', ColossusKind.manta, 'abajo'),
    ('manta_suelo_lejos', ColossusKind.manta, 'lejos'),
    ('manta_sombra', ColossusKind.manta, 'sombra'),
    ('manta_sombra_paso', ColossusKind.manta, 'paso'),
    ('nubes_debajo', ColossusKind.manta, 'debajo'),
    ('nubes_arriba', ColossusKind.manta, 'arriba'),
    ('tortuga_lomo', ColossusKind.tortuga, 'lomo'),
    ('tortuga_borde', ColossusKind.tortuga, 'borde'),
    ('tortuga_300', ColossusKind.tortuga, '300'),
    ('isla_300', ColossusKind.isla, '300'),
    ('isla_lomo', ColossusKind.isla, 'lomo'),
  ];

  int _photo = -1;
  double _photoAt = 0;
  bool _photoShot = false;
  _Live? _photoOf;
  String _photoWhat = '';
  bool _photoHooked = false;

  void _photoTick(double dt) {
    if (!_timingsOn) {
      _timingsOn = true;
      SchedulerBinding.instance.addTimingsCallback(_onTimings);
    }
    if (!_photoHooked) {
      // La cámara libre se pone después de la construcción (que la apaga
      // cada cuadro).
      _photoHooked = true;
      final previous = game.onBuildFrame;
      game.onBuildFrame = (dt) {
        previous?.call(dt);
        _photoCamera();
      };
    }
    // Espera a que el mundo cargue alrededor.
    if (_photo < 0) {
      if (_clock < 25) return;
      if (crossPhoto && !_crossReady) {
        _crossReady = _crossSetup();
        return;
      }
      _photo = 0;
      _photoStart();
      return;
    }
    if (_photo >= _photos.length) return;
    final t = _clock - _photoAt;
    if (t > 2 && t <= 5) _photoMs ??= [];
    // La sombra pasando (§12.3): 9 cuadros, uno cada 0,5 s, cámara fija.
    if (_photoWhat == 'paso') {
      final i = ((t - 5) / 0.5).floor();
      if (i >= 0 && i < 9 && i != _pasoShot) {
        if (i == 0) _photoLog(_photos[_photo].$1);
        _pasoShot = i;
        _photoWrite('${_photos[_photo].$1}_$i');
      }
      if (t <= 10) return;
      _photoShot = true;
    }
    if (!_photoShot && t > 5) {
      _photoShot = true;
      _photoLog(_photos[_photo].$1);
      final pl = _photoOf;
      if (planetPhotos && pl != null) {
        final c = pl.walker.center;
        _photoNote('  ${pl.id}: a ${c.distanceTo(game.localState.active.position).toStringAsFixed(0)} u del viajero, '
            'centro ${(c.length - _radius).toStringAsFixed(0)} u sobre el mar, '
            'coasting ${pl.coasting}, visible ${pl.view.root.visible}, '
            'aldea ${pl.town == null ? 'no' : pl.town!.drawCost}');
      }
      if (sunPhotos && pl != null) {
        final c = pl.walker.center;
        final e = game.sunDirection.dot(c.normalized());
        _photoNote('  sol a ${(math.asin(e.clamp(-1.0, 1.0)) * 180 / math.pi).toStringAsFixed(0)}° '
            'sobre el titán, centro ${(c.length - _shadowGround(c.normalized())).toStringAsFixed(0)} u '
            'sobre el suelo, sombra en cámara ${game.titanShade.toStringAsFixed(2)}');
        final (sc, sr, ss) = pl.view.shadowNow ?? (vm.Vector3(0, 1, 0), 0.0, 0.0);
        final eye = game.cameraPosition;
        _photoNote('  mancha: radio ${sr.toStringAsFixed(0)} u, fuerza ${ss.toStringAsFixed(2)}, '
            'a ${(sc * _shadowGround(sc)).distanceTo(eye).toStringAsFixed(0)} u de la cámara, '
            'viajero a ${(sc * _shadowGround(sc)).distanceTo(game.localState.active.position).toStringAsFixed(0)} u');
      }
      _photoWrite(_photos[_photo].$1);
    } else if (t > 7) {
      _photo++;
      if (_photo >= _photos.length) {
        game.followOverride(null, null, 0);
        _photoWrite('fin');
        return;
      }
      _photoStart();
    }
  }

  /// ms de raster y de armado de cada cuadro de la vista (de 2 a 5 s),
  /// para comparar costos (`FrameTiming`, como `--medir`).
  List<(double, double)>? _photoMs;
  bool _timingsOn = false;

  void _onTimings(List<ui.FrameTiming> list) {
    final ms = _photoMs;
    if (ms == null) return;
    for (final f in list) {
      ms.add((
        f.rasterDuration.inMicroseconds / 1000,
        f.buildDuration.inMicroseconds / 1000,
      ));
    }
  }

  void _photoLog(String name) {
    final ms = _photoMs;
    _photoMs = null;
    final dir = photoDir;
    if (ms == null || ms.isEmpty || dir == null) return;
    final raster = ms.map((m) => m.$1).toList()..sort();
    final build = ms.map((m) => m.$2).reduce((a, b) => a + b) / ms.length;
    final avg = raster.reduce((a, b) => a + b) / raster.length;
    final p95 = raster[(raster.length * 0.95).floor().clamp(0, raster.length - 1)];
    try {
      File('$dir${Platform.pathSeparator}medidas.txt').writeAsStringSync(
        '$name · raster ${avg.toStringAsFixed(2)} ms (p95 '
        '${p95.toStringAsFixed(2)}) · armado ${build.toStringAsFixed(2)} ms · '
        '${ms.length} cuadros\n',
        mode: FileMode.append,
      );
    } on FileSystemException {
      // Sin carpeta.
    }
  }

  /// Doma la tortuga, le busca un cruce de mar a otro continente y la
  /// pone a mitad del tramo de agua honda más largo. False: aún no.
  bool _crossSetup() {
    final map = _map, seed = _seed;
    _Live? l;
    for (final x in _live) {
      if (x.kind == ColossusKind.tortuga) l = x;
    }
    final g = l?.swimGait;
    if (map == null || seed == null || l == null || g == null) return false;
    final from = l.walker.direction;
    final here = map.continents[map.cellOf(from.x, from.y, from.z)];
    final targets = [
      for (final c in map.corridors.values)
        if (c.continent != here) map.direction(c.cells[c.cells.length ~/ 2]),
    ]..sort((a, b) => b.dot(from).compareTo(a.dot(from)));
    // La ruta con el tramo de agua honda más largo (de las 8 más cerca).
    (ColossusRoute, double, double, vm.Vector3)? pick;
    for (final t in targets.take(8)) {
      final r = ColossusPlan.toward(map, from, t, seed, g);
      if (r == null) continue;
      // El tramo de agua honda más largo.
      var best = (0.0, 0.0), run = -1.0;
      for (var s = 0.0; s <= r.length; s += 40) {
        final p = r.at(s);
        final deep = map.kinds[map.cellOf(p.x, p.y, p.z)] ==
            CellKind.deep.index;
        if (deep && run < 0) run = s;
        if ((!deep || s + 40 > r.length) && run >= 0) {
          if (s - run > best.$2 - best.$1) best = (run, s);
          run = -1;
        }
      }
      if (pick == null || best.$2 - best.$1 > pick.$3 - pick.$2) {
        pick = (r, best.$1, best.$2, t);
      }
    }
    if (pick != null) {
      final (r, a, b, t) = pick;
      final best = (a, b);
      final mid = (best.$1 + best.$2) / 2;
      final rest = ColossusRoute([
        r.at(mid),
        for (var k = 0; k < r.points.length; k++)
          if (r.lengths[k] > mid + 1) r.points[k],
      ], r.planetRadius);
      _book[l.id]
        ..tamed = true
        ..order = TitanOrder.ir
        ..target = t.clone()
        ..paused = false;
      l.walker.place(rest);
      l.routeId++;
      _photoNote(
        'cruce: ruta ${(r.length / 1000).toStringAsFixed(1)} km, agua honda '
        '${((best.$2 - best.$1) / 1000).toStringAsFixed(1)} km; puesta a la '
        'mitad',
      );
      return true;
    }
    _photoNote('cruce: sin ruta con mar hondo');
    return true;
  }

  /// Las cámaras ya elegidas de la vista de ahora.
  final Map<String, vm.Vector3> _photoEyes = {};

  /// El agua que mira la vista `aguabrillo`.
  vm.Vector3? _aguaAt;

  /// Si de [eye] a [at] no hay terreno en medio.
  bool _clearSight(vm.Vector3 eye, vm.Vector3 at) {
    for (var i = 1; i < 24; i++) {
      final p = eye + (at - eye) * (i / 24);
      final floor = game.flightWorld.floorRadius(p.normalized());
      if (p.length < floor + 4) return false;
    }
    return true;
  }

  void _photoNote(String text) {
    final dir = photoDir;
    if (dir == null) return;
    try {
      File('$dir${Platform.pathSeparator}medidas.txt')
          .writeAsStringSync('$text\n', mode: FileMode.append);
    } on FileSystemException {
      // Sin carpeta.
    }
  }

  void _photoWrite(String text) {
    if (campPhotos && text != 'fin') TrailerCapture.grab(name: text);
    final dir = photoDir;
    if (dir == null) return;
    try {
      File('$dir${Platform.pathSeparator}estado.txt').writeAsStringSync(text);
    } on FileSystemException {
      // Sin carpeta: no hay fotos.
    }
  }

  /// La vista de la sombra pasando: cámara fija desde que empieza.
  int _pasoShot = -1;
  vm.Vector3? _pasoEye, _pasoLook;

  void _photoStart() {
    _photoAt = _clock;
    _photoShot = false;
    _pasoShot = -1;
    _pasoEye = null;
    final (_, kind, what) = _photos[_photo];
    _photoWhat = what;
    _photoEyes.clear();
    _photoOf = null;
    for (final l in _live) {
      if (l.kind == kind) {
        _photoOf = l;
        break;
      }
    }
    final l = _photoOf;
    if (l == null) {
      _photoNote('sin titán vivo de ${kind.name}; vivos: '
          '${[for (final x in _live) x.id].join(', ')}');
      return;
    }
    final w = l.walker, k = l.kind;
    if (l.coasting) {
      w.update(0);
      l.collider.update(w);
      l.coasting = false;
    }
    // Las del planeta: el viajero en su lomo (lo que está a > 3800 u de
    // él no se dibuja), la cámara afuera (§7).
    if (what == 'lomo' ||
        what == 'borde' ||
        what == 'atras' ||
        what == 'lado' ||
        what == 'aldea' ||
        what.startsWith('camp') ||
        what == 'lejos2') {
      final pose = l.collider.pose!;
      // Lomo: junto a la piedra mirando adelante; borde: al 85 % del
      // ancho, mirando afuera.
      final camp = what.startsWith('camp');
      final x = what == 'borde' ? k.shellW * 0.8 * k.scale : camp ? 1.5 : 4.0;
      final z = what == 'borde'
          ? 0.0
          : camp
          ? -4.2
          : k.stone.z;
      final h = l.collider.deckHeight(x, z) ?? k.plazaY * k.scale;
      final spot = pose.toWorld(vm.Vector3(x, h + 0.2, z));
      final look = switch (what) {
        'borde' => pose.toWorld(vm.Vector3(x + 50, h, z)),
        'atras' => pose.toWorld(vm.Vector3(x, h, z - 60)),
        'lado' => pose.toWorld(vm.Vector3(x + 60, h, z)),
        _ => pose.toWorld(vm.Vector3(x, h, z + 60)),
      };
      _jumpSpot = (spot, look);
      game.respawn();
      _jumpSpot = null;
      final delta = spot - game.localState.active.position;
      game.carry(delta);
      game.carryBird(delta + pose.right * -8);
      _solid(l, true);
      // De día donde está el titán (las del planeta, §7).
      if (planetPhotos || campPhotos) game.setHour(10.5);
    }
    // Media mañana: el sol a media altura, detrás del titán (§12.7). El
    // viajero va a pie a su sombra: lo lejano del viajero es la malla
    // lejana del suelo, que no dibuja la sombra del titán.
    if (sunPhotos) {
      final c = w.center;
      final under = c.normalized();
      _jumpSpot = (under * _shadowGround(under), c.clone());
      game.respawn();
      _jumpSpot = null;
      game.setHour(9.5);
      final ground = TitanSunShadow.groundPoint(c, game.sunDirection, _shadowGround);
      _jumpSpot = (ground * _shadowGround(ground), c.clone());
      game.respawn();
      _jumpSpot = null;
      game.setHour(9.5);
    }
  }

  /// La cámara libre de las vistas de afuera (cada cuadro: el titán
  /// se mueve un poco con el vaivén).
  void _photoCamera() {
    final l = _photoOf;
    if (l == null || _photo < 0 || _photo >= _photos.length) return;
    final w = l.walker;
    final c = w.center;
    final up = w.direction;
    switch (_photoWhat) {
      case 'lejos2' || 'entero' || 'perfil':
        // De lejos (720 u); entero (de tres cuartos, todo el titán en
        // cuadro, a ~1,8 alturas o más si es largo); de perfil, a la misma
        // distancia para todos (la hoja compara siluetas a escala).
        final k = l.kind, f = k.form, d = k.dims;
        final h = k.height;
        final long = (k.shellL * 2 + d.neck + d.head + d.tail) * k.scale;
        final span = f.archetype == TitanArchetype.skyRay && f.generated
            ? k.shellW * 2.15 * 2 * k.scale
            : f.archetype == TitanArchetype.islandCrab && f.generated
            // Las patas abiertas alrededor del caparazón.
            ? (k.shellW * k.plaza * 1.8 + 110) * 2 * k.scale
            : k.shellW * 2 * k.scale;
        final extent = math.max(long, span);
        // Los de mar: lo que asoma es bajo; más cerca.
        final dist0 = k.realm == TitanRealm.mar
            ? 0.55 * extent
            : math.max(1.6 * h, 0.62 * extent);
        final mid = c + up * (h * 0.4);
        // Los de mar: se mira lo que asoma del agua.
        final aim = k.realm == TitanRealm.mar
            ? up * (_radius + 25) + (c - up * c.dot(up))
            : mid;
        // El rumbo pedido y, si el terreno tapa, otros alrededor (fija
        // por vista: no salta cuadro a cuadro).
        final eye = _photoEyes[_photoWhat] ??= () {
          final (dist, lift, angles) = switch (_photoWhat) {
            'lejos2' => (900.0, h * 0.7, [0.3, 1.0, -0.4, 2.2, 3.4, 4.4]),
            'entero' => (dist0, h * 0.3, [0.72, 2.4, -0.72, 3.9, 1.57]),
            _ => (560.0, 20.0, [0.0, math.pi]),
          };
          for (final extra in [0.0, 80.0, 200.0]) {
            for (final a in angles) {
              final side = w.right * math.cos(a) + w.forward * math.sin(a);
              var e = aim + side * dist + up * (lift + extra);
              final g = e.normalized();
              final floor = math.max(game.flightWorld.floorRadius(g), _radius);
              if (e.length < floor + 15) e = g * (floor + 15);
              if (_clearSight(e, aim)) return e;
            }
          }
          // Todo tapado: desde arriba, mirando hacia abajo.
          final side = w.right * math.cos(angles.first) +
              w.forward * math.sin(angles.first);
          return aim + side * (dist * 0.7) + up * (dist * 0.7 + lift);
        }();
        game.followOverride(eye, (aim - eye)..normalize(), 1);
      case 'camp0' || 'camp1' || 'camp2' || 'camp3':
        final pose = l.collider.pose;
        if (pose == null) return;
        final y = l.town?.town.deck ?? l.kind.plazaY * l.kind.scale;
        final (e, a) = switch (_photoWhat) {
          'camp0' => (vm.Vector3(-3.6, 2.4, -4.8), vm.Vector3(0.3, 1.3, 0)),
          'camp1' => (vm.Vector3(5.2, 2.2, -4.4), vm.Vector3(0.8, 1.5, 0)),
          // En la plataforma alta, a la altura de los ojos.
          'camp2' => (vm.Vector3(1.25, 1.95, -0.2), vm.Vector3(3.4, 1.8, -0.1)),
          _ => (vm.Vector3(-26, 13, -30), vm.Vector3(0, 1, 0)),
        };
        final eye = pose.toWorld(e + vm.Vector3(0, y, 0));
        final to = pose.toWorld(a + vm.Vector3(0, y, 0));
        game.followOverride(eye, (to - eye)..normalize(), 1);
      case 'aldea':
        // La aldea del lomo desde arriba y atrás, de tres cuartos (el
        // agua alrededor en cuadro).
        final pose = l.collider.pose;
        if (pose == null) return;
        final k = l.kind, y = k.plazaY * k.scale;
        final at = pose.toWorld(vm.Vector3(0, y, 0));
        final eye = pose.toWorld(vm.Vector3(110, y + 120, -230));
        game.followOverride(eye, (at - eye)..normalize(), 1);
      case '300':
        final eye = c + w.right * 300 + w.forward * 120 + up * 40;
        game.followOverride(eye, (c - eye)..normalize(), 1);
      case 'abajo':
        // Desde el suelo, a 250 u de su vertical, mirando arriba hacia él.
        final g = (up + w.right * (250 / _radius))..normalize();
        final eye = g * (math.max(game.flightWorld.floorRadius(g), _radius) + 3);
        game.followOverride(eye, (c - eye)..normalize(), 1);
      case 'lejos':
        // Desde el suelo a 1200 u de su vertical (donde cruzan las dos
        // mallas), mirándolo.
        final g = (up + w.right * (1200 / _radius))..normalize();
        final eye =
            g * (math.max(game.flightWorld.floorRadius(g), _radius) + 3);
        game.followOverride(eye, (c - eye)..normalize(), 1);
      case 'debajo':
        // Bajo la capa de nubes (a 30 u del mar o del suelo), a 150 u de
        // su vertical, mirando arriba hacia él.
        final g = (up + w.right * (150 / _radius))..normalize();
        final floor = math.max(game.flightWorld.floorRadius(g), _radius);
        final eye = g * (floor + 30);
        game.followOverride(eye, (c - eye)..normalize(), 1);
      case 'arriba':
        // Sobre la capa de nubes, a 450 u de costado y a la altura de su
        // lomo, mirando las nubes bajo él.
        final g = (up - w.right * (450 / _radius))..normalize();
        final eye = g * (c.length + 40);
        final under = up * (_radius + 120);
        game.followOverride(eye, (under - eye)..normalize(), 1);
      case 'paso':
        // A ras de suelo (2 u, los ojos del viajero) dentro de su sombra,
        // a 250 u por delante de su vertical, fija, mirando hacia adelante
        // y un poco abajo: se ve el borde suave de la sombra avanzar.
        if (_pasoEye == null) {
          final world = game.flightWorld;
          final g = (up + w.forward * (250 / _radius))..normalize();
          _pasoEye = g * (math.max(world.floorRadius(g), _radius) + 2);
          final ahead = (up + w.forward * (650 / _radius))..normalize();
          final far = ahead * math.max(world.floorRadius(ahead), _radius);
          _pasoLook = (far - _pasoEye!)..normalize();
        }
        game.followOverride(_pasoEye, _pasoLook, 1);
      case 'contraluz' || 'contraluz2':
        // De pie en su sombra (donde la proyecta el sol), mirando al sol:
        // el titán tiene que taparlo. «2»: a mitad de camino del cuerpo.
        final ground = TitanSunShadow.groundPoint(c, game.sunDirection, _shadowGround);
        var eye = ground * (_shadowGround(ground) + 2);
        if (_photoWhat == 'contraluz2') {
          final mid = (eye + c) * 0.5;
          eye = mid.normalized() * math.max(mid.length, _shadowGround(mid.normalized()) + 15);
        }
        game.followOverride(eye, (c - eye)..normalize(), 1);
      case 'sombrasol':
        // La sombra proyectada por el sol, de cerca: desde 220 u de alto y
        // 380 u de costado (bajo el cuerpo), mirándola.
        final ground = TitanSunShadow.groundPoint(c, game.sunDirection, _shadowGround);
        final at = ground * _shadowGround(ground);
        final g = (ground - w.right * (380 / _radius))..normalize();
        final eye = g * (_shadowGround(g) + 220);
        game.followOverride(eye, (at - eye)..normalize(), 1);
      case 'sombrapie':
        // A pie (2 u) al sol, a 1,3 radios del centro de la sombra, de
        // costado, mirándola: lo que ve el viajero al llegar.
        final ground = TitanSunShadow.groundPoint(c, game.sunDirection, _shadowGround);
        final r = l.view.shadowNow?.$2 ?? 400.0;
        final g = (ground - w.right * (r * 1.3 / _radius))..normalize();
        final eye = g * (_shadowGround(g) + 2);
        final at = ground * _shadowGround(ground);
        game.followOverride(eye, (at - eye)..normalize(), 1);
      case 'aguabrillo':
        // Agua (mar o lago al nivel del mar) dentro de la sombra, vista
        // desde donde el sol se refleja en ella (`water.md` §18): al sol,
        // ahí brilla; a la sombra, no. Fija por vista.
        final eye = _photoEyes['aguabrillo'] ??= () {
          final sun = game.sunDirection;
          final ground = TitanSunShadow.groundPoint(c, sun, _shadowGround);
          final r = l.view.shadowNow?.$2 ?? 400.0;
          final world = game.flightWorld;
          vm.Vector3? water;
          for (var ring = 0.0; ring <= 0.7 && water == null; ring += 0.1) {
            for (var a = 0.0; a < 2 * math.pi; a += math.pi / 8) {
              final off = w.right * math.cos(a) + w.forward * math.sin(a);
              final g = (ground + off * (ring * r / _radius))..normalize();
              if (world.floorRadius(g) < _radius - 0.5) {
                water = g * _radius;
                break;
              }
            }
          }
          final at = water ?? ground * _shadowGround(ground);
          _photoNote('  agua en la sombra: ${water == null ? 'no hay' : 'sí'}');
          final up = at.normalized();
          final mirror = (up * (2 * sun.dot(up)) - sun)..normalize();
          _aguaAt = at;
          return at + mirror * 90;
        }();
        final at = _aguaAt ?? c;
        game.followOverride(eye, (at - eye)..normalize(), 1);
      case 'sombra':
        // A 120 u del suelo, a 420 u de la sombra, mirándola.
        final floor = up * math.max(game.flightWorld.floorRadius(up), _radius);
        final g = (up - w.right * (420 / _radius))..normalize();
        final eye = g * (math.max(game.flightWorld.floorRadius(g), _radius) + 120);
        game.followOverride(eye, (floor - eye)..normalize(), 1);
      default:
        game.followOverride(null, null, 0);
    }
  }

  // ── Rutas ──────────────────────────────────────────────────────────

  /// Cambia la ruta de [l] (y la manda a la sala, §11.5).
  void _follow(_Live l, ColossusRoute route) {
    l.walker.follow(route);
    l.routeId++;
    _send({'k': 't9ruta', ..._routeJson(l)});
  }

  /// Al final de su ruta (§7.1, §11.4): salvaje o paseando, otra; domado
  /// con «ir», llegó y se para.
  void _atEnd(_Live l, TitanBond bond) {
    final w = l.walker;
    if (!w.atEnd) return;
    l.approaching = false;
    if (bond.tamed && bond.order == TitanOrder.ir) {
      bond
        ..order = TitanOrder.parado
        ..target = null;
      _bookDirty = true;
      _notify('La ${l.kind.label} llegó');
      _sendBook();
      return;
    }
    if (bond.tamed && bond.order != TitanOrder.pasear) return;
    if (!l.planning && _clock >= l.retryAt) _planNext(l);
  }

  Future<void> _planNext(_Live l) async {
    final map = _map, seed = _seed;
    if (seed == null) return;
    final w = l.walker;
    final leg = l.leg + 1 + 1000 * l.index;
    // El de cielo, en línea: al instante (§12.3).
    if (l.kind.realm == TitanRealm.cielo) {
      l.leg++;
      _follow(l, ColossusPlan.skyNext(w.direction, seed, leg, _radius));
      return;
    }
    if (map == null) return;
    l.leg++;
    l.planning = true;
    final from = w.direction.clone();
    final worker = _worker;
    final next = worker != null
        ? await worker.next(from, seed, leg, l.gait)
        : await _solve(map, (0, from, null, seed, leg, l.gait));
    l.planning = false;
    if (_seed != seed || !_live.contains(l)) return;
    // Si no encontró, espera y vuelve a probar (otro destino).
    if (next != null) {
      _follow(l, next);
    } else {
      l.retryAt = _clock + 30;
    }
  }

  /// Que lo vea pronto (§11.1, §12.4): cada 10 s, el no visto más
  /// cercano de cada reino (a ≤ [scanReach]) viene hacia el viajero: el de
  /// tierra si camina en su continente; el de mar, si hay mar hondo cerca;
  /// el de cielo, siempre.
  void _scan(vm.Vector3 me) {
    if (_clock < _scanAt) return;
    _scanAt = _clock + 10;
    final map = _map, seed = _seed;
    if (map == null || seed == null) return;
    final mine = map.continents[map.cellOf(me.x, me.y, me.z)];
    for (final realm in TitanRealm.values) {
      _Live? best;
      var bestD = scanReach;
      var busy = false;
      for (final l in _live) {
        if (l.kind.realm != realm) continue;
        final bond = _book[l.id];
        if (bond.seen || bond.tamed) continue;
        if (l.approaching) busy = true;
        if (l.planning || _clock < l.approachRetry) continue;
        // La tortuga todavía en su primera ruta ya viene a la vista (§4).
        if (l.leg == 0 && l.walker.route.sightingDistance > 0) continue;
        final w = l.walker;
        if (realm == TitanRealm.tierra) {
          final at = map.cellOf(w.direction.x, w.direction.y, w.direction.z);
          if (map.continents[at] != mine) continue;
        }
        final d = w.center.distanceTo(me);
        if (d < bestD) {
          bestD = d;
          best = l;
        }
      }
      if (!busy && best != null) {
        unawaited(_approach(best, me.normalized(), seed));
      }
    }
  }

  Future<void> _approach(_Live l, vm.Vector3 viewer, int seed) async {
    final from = l.walker.direction.clone();
    ColossusRoute? route;
    if (l.kind.realm == TitanRealm.cielo) {
      // En línea por encima del viajero y 2 km más allá: su gran sombra
      // le pasa por encima (§12.4).
      route = ColossusPlan.skyOver(from, viewer, _radius);
    } else {
      final map = _map;
      if (map == null) return;
      l.planning = true;
      final worker = _worker;
      route = worker != null
          ? await worker.approach(from, viewer, seed, l.gait)
          : await _solve(map, (2, from, viewer, seed, 0, l.gait));
      l.planning = false;
    }
    if (_seed != seed || !_live.contains(l)) return;
    if (route == null) {
      l.approachRetry = _clock + 60;
      return;
    }
    if (_book[l.id].tamed) return;
    l.approaching = true;
    _follow(l, route);
  }

  /// Cuánto del alto del borde del lomo va bajo el agua al nadar (§11.4).
  static const swimSink = 0.85;

  /// Los de mar, un poco más rápidos (§12.3): nítidamente más que uno de
  /// tierra nadando.
  static const seaPace = 1.3;

  /// Cómo va [l] ahora: el de tierra domado también nada.
  ColossusGait _gaitOf(_Live l) =>
      l.swimGait != null && _book[l.id].tamed ? l.swimGait! : l.gait;

  /// «Ir hacia donde miras» (§11.4) hasta [target] (dirección).
  Future<void> _goToward(_Live l, vm.Vector3 target) async {
    final map = _map, seed = _seed;
    if (seed == null) return;
    final from = l.walker.direction.clone();
    final ColossusRoute? route;
    if (l.kind.realm == TitanRealm.cielo) {
      // Vuela en línea (§12.3).
      route = ColossusPlan.skyLine(from, target, _radius);
    } else {
      if (map == null) return;
      l.planning = true;
      final worker = _worker;
      route = worker != null
          ? await worker.toward(from, target, seed, _gaitOf(l))
          : await _solve(map, (1, from, target, seed, 0, _gaitOf(l)));
      l.planning = false;
    }
    if (_seed != seed || !_live.contains(l)) return;
    final bond = _book[l.id];
    if (route == null) {
      bond.order = TitanOrder.parado;
      _bookDirty = true;
      _sendBook();
      _notify('No encuentra camino por ahí');
      return;
    }
    bond
      ..order = TitanOrder.ir
      ..target = target.clone()
      ..paused = false;
    _bookDirty = true;
    _follow(l, route);
    _sendBook();
    _notify(
      'La ${l.kind.label} va hacia allá · '
      '${(route.length / 1000).toStringAsFixed(1).replaceAll('.', ',')} km',
    );
  }

  // ── La calma (§11.2) ───────────────────────────────────────────────

  void _startRite(_Live l) {
    if (_book[l.id].tamed || _rite != null) return;
    _rite = TitanRite(l.kind);
    _riteOf = l;
    _clearStone(l);
    _closePanel();
    say?.call('Calmas a la ${l.kind.label}… quédate junto a la piedra');
  }

  void _stepRite(double dt, vm.Vector3 me) {
    final rite = _rite, l = _riteOf;
    if (rite == null || l == null) return;
    final pose = l.collider.pose;
    if (pose == null || !_live.contains(l)) {
      _rite = null;
      _riteOf = null;
      return;
    }
    final d = pose.toWorld(l.kind.stone).distanceTo(me);
    switch (rite.step(dt, d, onDeck: l.collider.above(me))) {
      case RiteStep.calming:
        break;
      case RiteStep.broken:
        _rite = null;
        _riteOf = null;
        say?.call('Se te escapó la calma');
      case RiteStep.done:
        _rite = null;
        _riteOf = null;
        if (_authority) {
          _tame(l);
        } else {
          _send({'k': 't9pedido', 'q': 'domar', 'o': l.id});
        }
    }
  }

  /// Domado por la sala (§11.2): parado, con su obra del lomo (§11.3).
  void _tame(_Live l) {
    final bond = _book[l.id];
    if (bond.tamed) return;
    bond
      ..tamed = true
      ..seen = true
      ..order = TitanOrder.parado
      ..paused = false
      ..target = null;
    l.approaching = false;
    _keepPlace(l);
    _saveBook();
    final pose = l.collider.pose;
    if (pose != null) {
      final c = l.kind.baseCenter..y += ColossusCollider.skin;
      foundBase?.call(
        l.id,
        TitanDeck.baseName(l.kind),
        pose.toWorld(c),
        pose.up,
        pose.right,
      );
    }
    _sendBook(tamed: l.id);
    _tamedNotice(l.kind);
  }

  void _tamedNotice(ColossusKind kind) =>
      say?.call('La ${kind.label} es de la sala: E en la piedra para guiarla');

  // ── Panel y órdenes (§11.4) ────────────────────────────────────────

  /// Hasta dónde sigue abierto el panel (u de la piedra).
  static const panelReach = 6.0;

  void _togglePanel(_Live l) {
    if (identical(_panelOf, l)) {
      _closePanel();
      return;
    }
    _panelOf = l;
    _panelMsg = null;
    _clearStone(l);
    _refreshPanel();
  }

  void _closePanel() {
    _panelOf = null;
    _panelMsg = null;
    panel.value = null;
  }

  /// Esc: cierra el panel si estaba abierto.
  bool closePanel() {
    if (_panelOf == null) return false;
    _closePanel();
    return true;
  }

  /// 1–3 en el panel: ir, parar o seguir, pasear. false si no hay panel.
  bool panelPick(int i) {
    final l = _panelOf;
    if (l == null || i < 0 || i > 2) return false;
    final what = const ['ir', 'parar', 'pasear'][i];
    final aim = game.cameraHeading.clone();
    if (_authority) {
      _order(l, what, aim);
    } else {
      _send({
        'k': 't9pedido',
        'q': what,
        'o': l.id,
        'a': [aim.x, aim.y, aim.z],
      });
      _panelMsg = 'Pedido a la sala…';
      _refreshPanel();
    }
    return true;
  }

  /// Aplica una orden (anfitrión o solo).
  void _order(_Live l, String what, vm.Vector3 aim) {
    final bond = _book[l.id];
    if (!bond.tamed) return;
    switch (what) {
      case 'ir':
        final w = l.walker;
        final target = TitanCourse.aimTarget(
          w.direction,
          aim,
          w.route.planetRadius,
        );
        if (target == null) return;
        _notify('La ${l.kind.label} busca el camino…');
        unawaited(_goToward(l, target));
      case 'parar':
        if (bond.holds) {
          bond.paused = false;
          if (bond.order == TitanOrder.parado) {
            bond.order = TitanOrder.pasear;
            if (l.walker.atEnd && !l.planning) _planNext(l);
          }
          _notify('La ${l.kind.label} sigue');
        } else {
          bond.paused = true;
          _notify('La ${l.kind.label} frena');
        }
      case 'pasear':
        bond
          ..order = TitanOrder.pasear
          ..paused = false
          ..target = null;
        if (!l.planning) _planNext(l);
        _notify('La ${l.kind.label} pasea a su aire');
    }
    _bookDirty = true;
    _sendBook();
    _refreshPanel();
  }

  /// Un aviso de una orden: al panel si está abierto, si no en pantalla.
  void _notify(String text) {
    if (_panelOf != null) {
      _panelMsg = text;
      _refreshPanel();
    } else {
      say?.call(text);
    }
  }

  void _stepPanel(vm.Vector3 me) {
    final l = _panelOf;
    if (l == null) return;
    final pose = l.collider.pose;
    if (!_live.contains(l) ||
        pose == null ||
        pose.toWorld(l.kind.stone).distanceTo(me) > panelReach) {
      _closePanel();
      return;
    }
    if (_clock >= _panelAt) _refreshPanel();
  }

  void _refreshPanel() {
    final l = _panelOf;
    if (l == null) return;
    _panelAt = _clock + 0.5;
    final bond = _book[l.id], w = l.walker;
    String km(double u) =>
        '${(u / 1000).toStringAsFixed(1).replaceAll('.', ',')} km';
    final state = bond.holds
        ? (w.currentSpeed > 0.05 ? 'Frenando…' : 'Parada')
        : bond.order == TitanOrder.ir
        ? 'Va a su destino · ${km(w.route.length - w.distance)}'
        : 'Pasea a su aire';
    panel.value = TitanPanel(
      title: l.kind.label,
      state: state,
      options: TitanDeck.orders(l.kind.realm, holds: bond.holds),
      message: _panelMsg,
    );
  }

  // ── Guardado (§11.5) ───────────────────────────────────────────────

  /// Cada 10 s anota dónde está cada titán domado.
  void _keepPlaces() {
    if (_clock < _placeAt) return;
    _placeAt = _clock + 10;
    for (final l in _live) {
      if (_book[l.id].tamed) _keepPlace(l);
    }
  }

  void _keepPlace(_Live l) {
    final bond = _book[l.id], w = l.walker;
    final at = bond.at, now = w.direction;
    if (at != null && at.distanceTo(now) < 1e-6) return;
    bond
      ..at = now.clone()
      ..heading = w.heading.clone();
    _bookDirty = true;
  }

  void _saveBook() {
    final seed = _seed;
    _bookSaveAt = _clock;
    if (seed == null || !_bookDirty || !_authority) return;
    _bookDirty = false;
    _store.save(seed, _book.toJson());
  }

  // ── Coop (§11.5) ───────────────────────────────────────────────────

  void _send(Map<String, Object?> data) {
    final s = coop?.session;
    if (s != null) s.sendGame(data);
  }

  void _sendBook({String? tamed}) {
    if (!_authority) return;
    _send({'k': 't9lazos', 'b': _book.toJson(), 'domado': ?tamed});
  }

  Map<String, Object?> _routeJson(_Live l) => {
    'o': l.id,
    'id': l.routeId,
    'd': l.walker.distance,
    'p': [
      for (final p in l.walker.route.points) ...[p.x, p.y, p.z],
    ],
  };

  void _broadcastPoses() {
    final s = coop?.session;
    if (s == null || !s.isHost || _clock < _poseAt) return;
    _poseAt = _clock + 2;
    s.sendGame({
      'k': 't9pose',
      'p': [
        for (final l in _live)
          {'o': l.id, 'id': l.routeId, 'd': l.walker.distance},
      ],
    });
  }

  /// Si esta máquina es invitada de una sala (sus titanes son los del
  /// anfitrión).
  bool _guest = false;

  void _watchSession() {
    final s = coop?.session;
    if (identical(s, _sessionSeen)) return;
    _sessionSeen = s;
    final guest = s != null && !s.isHost;
    final seed = _seed;
    // Al entrar como invitado o al dejar de serlo, se rehacen los titanes.
    if (guest != _guest && seed != null) {
      _guest = guest;
      _reset(seed);
    }
    _guest = guest;
    if (guest) s.sendGame({'k': 't9hola'});
  }

  _Live? _liveOf(Object? id) {
    for (final l in _live) {
      if (l.id == id) return l;
    }
    return null;
  }

  static ColossusRoute? _routeFrom(Object? flat, double radius) {
    if (flat is! List || flat.length < 6) return null;
    final pts = <vm.Vector3>[];
    for (var i = 0; i + 2 < flat.length; i += 3) {
      final x = flat[i], y = flat[i + 1], z = flat[i + 2];
      if (x is! num || y is! num || z is! num) return null;
      pts.add(vm.Vector3(x.toDouble(), y.toDouble(), z.toDouble()));
    }
    return ColossusRoute(pts, radius);
  }

  double get _radius => game.config?.radius ?? 12500;

  bool _onGame(int from, Map<String, Object?> d) {
    final k = d['k'];
    if (k is! String || !k.startsWith('t9')) return false;
    final s = coop?.session;
    if (s == null) return true;
    switch (k) {
      case 't9hola':
        if (!s.isHost) return true;
        s.sendGame({
          'k': 't9mundo',
          'para': '$from',
          'b': _book.toJson(),
          't': [for (final l in _live) _routeJson(l)],
        });
      case 't9mundo':
        if (s.isHost || d['para'] != '${s.localId}' || _gotWorld) return true;
        if (_seed == null) return true;
        _gotWorld = true;
        _book = TitanBook.fromJson(d['b']);
        unawaited(_spawnAll(d['t']));
      case 't9ruta':
        if (s.isHost) return true;
        final l = _liveOf(d['o']);
        final route = _routeFrom(d['p'], _radius);
        if (l == null || route == null) return true;
        l.walker.follow(route);
        l.walker.distance = ((d['d'] as num?) ?? 0).toDouble();
        l.routeId = ((d['id'] as num?) ?? 0).toInt();
      case 't9pose':
        if (s.isHost) return true;
        for (final p in (d['p'] as List?) ?? const []) {
          if (p is! Map) continue;
          final l = _liveOf(p['o']);
          if (l == null || p['id'] != l.routeId) continue;
          _correct(l, ((p['d'] as num?) ?? 0).toDouble());
        }
      case 't9lazos':
        if (s.isHost) return true;
        _book = TitanBook.fromJson(d['b']);
        final tamed = TitanIds.kindOf(d['domado']);
        if (tamed != null) _tamedNotice(tamed);
        _refreshPanel();
      case 't9pedido':
        if (!s.isHost) return true;
        final l = _liveOf(d['o']);
        if (l == null) return true;
        final q = d['q'];
        if (q == 'domar') {
          _tame(l);
        } else if (q is String) {
          final a = d['a'];
          final aim = a is List && a.length == 3
              ? vm.Vector3(
                  (a[0] as num).toDouble(),
                  (a[1] as num).toDouble(),
                  (a[2] as num).toDouble(),
                )
              : l.walker.heading.clone();
          _order(l, q, aim);
        }
    }
    return true;
  }

  /// Invitado: los titanes del anfitrión, cada uno en su ruta y recorrido.
  Future<void> _spawnAll(Object? list) async {
    final seed = _seed;
    if (seed == null || list is! List) return;
    for (final t in list) {
      if (t is! Map) continue;
      final id = t['o'], kind = TitanIds.kindOf(id);
      final route = _routeFrom(t['p'], _radius);
      if (id is! String ||
          kind == null ||
          route == null ||
          _liveOf(id) != null) {
        continue;
      }
      final l = await _spawn(
        id,
        kind,
        route,
        seed,
        start: ((t['d'] as num?) ?? 0).toDouble().clamp(0, route.length),
      );
      if (l == null) return;
      l.routeId = ((t['id'] as num?) ?? 0).toInt();
    }
  }

  /// Invitado: alcanza el recorrido [host] del anfitrión sin saltos (hasta
  /// ±30 % de rapidez); muy desfasado, salta solo si no se ve (§11.5).
  void _correct(_Live l, double host) {
    final w = l.walker;
    // Lo que el anfitrión avanzó mientras llegaba el mensaje (~0,1 s).
    final diff = host + w.currentSpeed * 0.1 - w.distance;
    final me = game.localState.active.position;
    if (diff.abs() > 300 && w.center.distanceTo(me) > 3800) {
      w.distance = host.clamp(0, w.route.length);
      l.guestPace = 1;
      return;
    }
    l.guestPace = (1 + diff / 60).clamp(0.7, 1.3);
  }
}

// Fuera de la clase: los cierres no deben capturar el controlador.
// Los isolates no ven las formas del planeta: viajan con el trabajo
// (`fauna_por_planeta.md` §7).
Future<(TerrainCostMap, ColossusRoute?, List<TitanPlan>)> _all(PlanetConfig config, List<ProtectedZone> zones, vm.Vector3 viewer) {
  return WorkerPool.heavy.run(
    _allJob,
    (TitanForms.active, config, zones, viewer),
  );
}

typedef _Forms = Map<ColossusKind, TitanForm>?;

// Los trabajos van al pool fijo (`rendimiento.md` §9.6.2): crear un
// isolate en pleno juego frena a todo el grupo.
String _deckProbeJob(_Forms forms) {
  TitanForms.active = forms;
  return DeckProbe.reportAll();
}

(TerrainCostMap, ColossusRoute?, List<TitanPlan>) _allJob(
  (_Forms, PlanetConfig, List<ProtectedZone>, vm.Vector3) a,
) {
  TitanForms.active = a.$1;
  return ColossusPlan.all(a.$2, a.$3, a.$4);
}

ColossusRoute? _solveJob(
  (TerrainCostMap, (int, vm.Vector3, vm.Vector3?, int, int, ColossusGait)) a,
) => solvePlanJob(a.$1, a.$2);

ColossusMeshData _meshJob((_Forms, ColossusKind) a) {
  TitanForms.active = a.$1;
  return ColossusMeshData.build(a.$2);
}

ColossusTownMeshes _townMeshJob(int _) => ColossusTownMesh.build();

Future<ColossusRoute?> _solve(
  TerrainCostMap map,
  (int, vm.Vector3, vm.Vector3?, int, int, ColossusGait) job,
) => WorkerPool.heavy.run(_solveJob, (map, job));

Future<ColossusMeshData> _meshAsync(ColossusKind kind) {
  return WorkerPool.heavy.run(_meshJob, (TitanForms.active, kind));
}

Future<ColossusTownMeshes> _townMeshAsync() =>
    WorkerPool.heavy.run(_townMeshJob, 0);
