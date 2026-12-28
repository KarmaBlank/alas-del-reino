import 'dart:async';
import 'dart:math' as math;

import 'package:flutter/foundation.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../../../core/display/draw_distance.dart';
import '../../building/data/obra_laps.dart';
import '../../building/data/obra_fuse_worker.dart';

import '../../building/domain/base_grid.dart';
import '../../building/domain/walk_surfaces.dart';
import '../../camp/domain/local_lights.dart';
import '../../flight/domain/flight_state.dart';
import '../../player/domain/traveler_body.dart';
import '../../world/presentation/world_game.dart';
import '../data/folk_records.dart';
import '../domain/folk_house.dart';
import '../domain/village.dart';
import 'folk_house_view.dart';

/// Las casas de piezas de los asentamientos cercanos en el juego
/// (`aldeas_y_liga.md` §16): las dibuja, abre sus puertas, las hace
/// chocar y pisar, no deja que la cámara atraviese sus techos y pide la
/// luz de sus faroles. La lleva el controlador de aldeas.
class FolkTowns {
  FolkTowns(this.game);

  final WorldGame game;
  FolkHouseView? _view;
  bool _creating = false, _disposed = false;
  final Map<int, _Town> _towns = {};

  /// Planos por subir (de a pocos por cuadro: llegar a una ciudad no da
  /// un tirón).
  final List<(_Town, int)> _pending = [];

  /// A esta distancia (u) de la cámara la casa carga la pieza entera.
  static const nearReach = 150.0;

  /// Choques y pisos: a esta distancia del viajero.
  static const solidReach = 40.0;

  /// Las puertas se mueven hasta aquí del viajero (se ve a los aldeanos
  /// entrar desde lejos).
  static const doorReach = 70.0;

  /// Faroles que piden luz: a esta distancia de la cámara.
  static const lightReach = 60.0;

  /// Cuánto tarda la hoja en abrirse (s, §16.3). La foto de la puerta la
  /// hace más lenta para pescarla a medio abrir.
  static double doorTime = 0.45;

  static const _floorKey = 'casas-aldea';
  static const _roofKey = 'techos-aldea';

  double _scanAt = 0, _clock = 0;
  bool _lit = false;
  final Set<FolkBuilt> _solid = {};
  final List<FolkBuilt> _roofs = [];

  int get townsLoaded => _towns.length;
  int get housesLoaded => _towns.values.fold(0, (n, t) => n + t.loaded);
  int get liveMeshes => _view?.liveMeshes ?? 0;

  /// Lo que se dibuja ya cargado de [villageId] (para las fotos).
  Iterable<FolkBuilt> builtOf(int villageId) =>
      _towns[villageId]?.built.take(_towns[villageId]!.loaded) ?? const [];

  void dispose() {
    _disposed = true;
    for (final id in _towns.keys.toList()) {
      drop(id);
    }
    game.flightWorld.floors.remove(_floorKey);
    game.flightWorld.cameraSolids.remove(_roofKey);
    game.rainRoofs.remove(_roofKey);
    final g = game.grassTiles;
    if (g != null && g.hiders.remove(_grassHook)) g.refreshHidden();
    _view?.dispose();
  }

  /// Carga las piezas de [v] (se ven hasta [reach] u de la cámara, con
  /// fundido en los últimos 200 u).
  void load(Village v, double reach) {
    if (v.plans.isEmpty || _towns.containsKey(v.id)) return;
    final r = game.config!.radius;
    final t = _Town(v, [
      for (final (i, p) in v.plans.indexed) FolkBuilt(v, i, p, r),
    ], reach);
    _towns[v.id] = t;
    for (var i = 0; i < t.built.length; i++) {
      _pending.add((t, i));
    }
  }

  void drop(int villageId) {
    final t = _towns.remove(villageId);
    if (t == null) return;
    ObraFuseWorker.instance.forgetTown(villageId);
    _view?.dropTown(_townKey(t));
    _pending.removeWhere((e) => identical(e.$1, t));
    _fuseQueue.removeWhere((e) => identical(e.$1, t));
    for (final b in t.built) {
      _fuseAsked.remove(b);
      _view?.remove(_key(b));
      _view?.remove(_leafKey(b));
      if (_solid.remove(b)) game.flightWorld.obstacles.remove(_solidKey(b));
    }
    _roofs.removeWhere((b) => identical(b.village, t.village));
  }

  // ── Piezas sueltas que se mueven (`mazmorras.md` §2) ───────────────

  /// Pone [b] con el marco que tenga ahora (una losa que baja); [solid]:
  /// si choca. False si la vista aún no está.
  bool putLoose(Object key, FolkBuilt b, {required bool solid}) {
    final view = _view;
    if (view == null) return false;
    final r = b.records(
        fadeStart: nearReach, fadeEnd: nearReach + 40, lit: false);
    view.put(key, r.records, r.count, born: view.clock - 10, near: true);
    if (solid) {
      game.flightWorld.obstacles.put(key, b.solids((x, z) => -1e3));
    } else {
      game.flightWorld.obstacles.remove(key);
    }
    return true;
  }

  void removeLoose(Object key) {
    _view?.remove(key);
    game.flightWorld.obstacles.remove(key);
  }

  static Object _townKey(_Town t) => ('aldea-lejos', t.village.id);
  static Object _key(FolkBuilt b) => ('casa-aldea', b.village.id, b.index);
  static Object _leafKey(FolkBuilt b) => ('hoja-aldea', b.village.id, b.index);
  static Object _solidKey(FolkBuilt b) =>
      ('choque-aldea', b.village.id, b.index);

  /// Un cuadro: [me] el viajero; [walkers], dónde están los aldeanos que
  /// se ven (abren las puertas); [night] 0 de día, 1 de noche.
  void update(double dt, vm.Vector3 me, Iterable<vm.Vector3> walkers,
      double night) {
    _clock += dt;
    final view = _view;
    if (view == null) {
      if (!_creating && _towns.isNotEmpty) {
        _creating = true;
        unawaited(FolkHouseView.create(game.scene,
                shareLook: game.shareSceneryLook)
            .then((v) {
          if (_disposed) {
            v.dispose();
            return;
          }
          _view = v;
        }));
      }
      return;
    }
    view.update(dt);
    final cam = game.cameraPosition;
    ObraLaps.time('aldea pedir', () => _fuseNext(view));
    ObraLaps.time('aldea subir trozo', view.pumpFused);
    // De a 3 planos por cuadro.
    for (var k = 0; k < 3 && _pending.isNotEmpty; k++) {
      final (t, i) = _pending.removeAt(0);
      _put(view, t, t.built[i], cam, born: view.clock);
      t.loaded++;
    }
    final lit = night > 0.5;
    if (lit != _lit) {
      _lit = lit;
      for (final t in _towns.values) {
        for (final b in t.built.take(t.loaded)) {
          _put(view, t, b, cam, born: t.born[b.index]);
        }
      }
    }
    if (_clock >= _scanAt) {
      _scanAt = _clock + 0.25;
      _scan(view, cam, me);
      _hookGrass();
    }
    _farTowns(view, cam);
    _doors(view, dt, me, walkers);
    _floors(dt);
  }

  void _put(FolkHouseView view, _Town t, FolkBuilt b, vm.Vector3 cam,
      {required double born}) {
    t.born[b.index] = born;
    final near = b.base.center.distanceTo(cam) < nearReach;
    t.near[b.index] = near;
    final fadeEnd = t.reach, fadeStart = math.max(0.0, t.reach - 200);
    final tone = _tone(b);
    // Con la malla unida (`construccion_v3.md` §10), aquí solo lo que
    // cambia: faroles y lecho. Hasta que esté, la casa entera.
    final fused = view.hasFused(_key(b));
    final r = b.records(
        fadeStart: fadeStart,
        fadeEnd: fadeEnd,
        lit: _lit,
        tone: tone,
        fused: fused);
    view.put(_key(b), r.records, r.count, born: born, near: near);
    if (!fused && _fuseAsked.add(b)) _fuseQueue.add((t, b));
    if (b.doors.isNotEmpty) {
      view.put(_leafKey(b),
          b.leafRecords(fadeStart: fadeStart, fadeEnd: fadeEnd), b.doors.length,
          born: born, near: near);
    }
  }

  /// Un tono parejo por casa (0,94..1,06): no salen todas iguales.
  /// Las mazmorras, de piedra vieja y oscura (`mazmorras.md` §2.2).
  static double _tone(FolkBuilt b) => (b.plan.house?.bare ?? false)
      ? ruinTone
      : 0.94 + 0.12 * ((b.index * 0.618034) % 1.0);

  static const ruinTone = 0.5;

  // ── Casas unidas (`construccion_v3.md` §10) ────────────────────────

  final List<(_Town, FolkBuilt)> _fuseQueue = [];
  final Set<FolkBuilt> _fuseAsked = {};
  int _fusing = 0;

  /// Casas con malla unida y horneados en marcha (para las fotos).
  int get housesFused => _fuseAsked.length - _fuseQueue.length - _fusing;

  /// Hornea de a 2 casas a la vez en un isolate.
  void _fuseNext(FolkHouseView view) {
    while (_fusing < 2 && _fuseQueue.isNotEmpty) {
      final (t, b) = _fuseQueue.removeAt(0);
      if (!identical(_towns[t.village.id], t)) {
        _fuseAsked.remove(b);
        continue;
      }
      _fusing++;
      ObraFuseWorker.instance
          .fuse(b.fuseParts(tone: _tone(b)), house: (t.village.id, b.index))
          .then((m) {
        _fusing--;
        ObraLaps.add('#aldea horneado llega', 1);
        final v = _view;
        if (_disposed || v == null || !identical(_towns[t.village.id], t)) {
          _fuseAsked.remove(b);
          return;
        }
        final fadeEnd = t.reach, fadeStart = math.max(0.0, t.reach - 200);
        v.putFused(_key(b), b.frameMatrix, m,
            born: t.born[b.index],
            fadeStart: fadeStart,
            fadeEnd: fadeEnd,
            near: t.near[b.index], ready: () {
          // Ya se dibuja (subida de a un trozo por cuadro): ahora la capa
          // instanciada se queda solo con faroles y lecho.
          if (_disposed || !identical(_towns[t.village.id], t)) return;
          ObraLaps.time('aldea cambio a unida',
              () => _put(v, t, b, game.cameraPosition, born: t.born[b.index]));
        });
      }, onError: (Object e) {
        _fusing--;
        debugPrint('casa unida: $e');
      });
    }
  }

  // ── La aldea lejana, una sola cosa (`rendimiento.md` §10.8) ────────

  /// Para comparar (`ALAS_RAMAS=aldea-junta`): cada casa por separado.
  static bool joinFar = true;

  /// Si toda la aldea está más allá de la banda de detalle y antes del
  /// fundido de salida, cada casa se ve entera con su malla simple: se
  /// dibuja la aldea junta. Una distancia por aldea y cuadro.
  void _farTowns(FolkHouseView view, vm.Vector3 cam) {
    for (final t in _towns.values) {
      if (t.built.length < 2) continue;
      if (!t.joinAsked) {
        if (t.loaded < t.built.length ||
            !t.built.every((b) => view.hasFused(_key(b)))) {
          continue;
        }
        t.joinAsked = true;
        _joinTown(view, t);
        continue;
      }
      if (!view.hasTown(_townKey(t))) continue;
      final d = t.center.distanceTo(cam);
      final fade = math.max(0.0, t.reach - 200) * math.min(1, DrawDistance.scale);
      final on = joinFar &&
          d - t.radius > FolkHouseView.nearFadeEnd + 1 &&
          d + t.radius < fade - 1 &&
          // El último en nacer ya terminó de aparecer.
          view.clock - t.born.reduce(math.max) > 0.6;
      view.showTown(_townKey(t), on, t.built.map(_key));
    }
  }

  void _joinTown(FolkHouseView view, _Town t) {
    final frame = t.built.first.frameMatrix;
    ObraFuseWorker.instance.fuseTown(t.village.id, {
      for (final b in t.built) b.index: houseToTown(frame, b.frameMatrix),
    }).then((m) {
      if (_disposed || !identical(_towns[t.village.id], t)) return;
      final fadeEnd = t.reach;
      view.putTown(_townKey(t), frame, m,
          fadeStart: math.max(0.0, fadeEnd - 200), fadeEnd: fadeEnd);
    }, onError: (Object e) => debugPrint('aldea unida: $e'));
  }

  void _scan(FolkHouseView view, vm.Vector3 cam, vm.Vector3 me) {
    _roofs.clear();
    for (final t in _towns.values) {
      for (final b in t.built.take(t.loaded)) {
        final d = b.base.center.distanceTo(cam);
        final was = t.near[b.index];
        final near = was ? d < nearReach + 10 : d < nearReach - 10;
        if (near != was) {
          t.near[b.index] = near;
          view.setNear(_key(b), near);
          if (b.doors.isNotEmpty) view.setNear(_leafKey(b), near);
        }
        // Choques (§16.4): las piezas cercanas al viajero.
        final dm = b.base.center.distanceTo(me) - b.reach;
        final solid = dm < solidReach;
        if (solid && !_solid.contains(b)) {
          _solid.add(b);
          _putSolid(b);
        } else if (!solid && dm > solidReach + 5 && _solid.remove(b)) {
          game.flightWorld.obstacles.remove(_solidKey(b));
        }
        if (b.house != null && dm < 20) _roofs.add(b);
      }
    }
    final w = game.flightWorld;
    if (_roofs.isEmpty) {
      w.cameraSolids.remove(_roofKey);
      game.rainRoofs.remove(_roofKey);
    } else {
      // Bajo el techo no llueve (`clima.md` §10.11).
      game.rainRoofs[_roofKey] = (d) {
        double? top;
        for (final b in _roofs) {
          final t = b.roofTop(d);
          if (t != null && (top == null || t > top)) top = t;
        }
        return top;
      };
      w.cameraSolids[_roofKey] = (p) {
        for (final b in _roofs) {
          if (b.inRoof(p)) return true;
        }
        return false;
      };
    }
  }

  void _putSolid(FolkBuilt b) {
    final f = b.base.frame;
    game.flightWorld.obstacles
        .put(_solidKey(b), b.solids((x, z) => _terrainH(f, x, z)));
  }

  /// El alto del terreno (sin las piezas) en (x, z) del marco [f].
  double _terrainH(BaseFrame f, double x, double z) {
    final d = f.toWorld(x, z).normalized();
    return f.toLocal(d * game.flightWorld.floorRadius(d)).h;
  }

  /// Las puertas (§16.3): se abren con alguien cerca del umbral.
  void _doors(FolkHouseView view, double dt, vm.Vector3 me,
      Iterable<vm.Vector3> walkers) {
    const reach2 = FolkHouses.doorReach * FolkHouses.doorReach;
    for (final t in _towns.values) {
      for (final b in t.built.take(t.loaded)) {
        if (b.doors.isEmpty) continue;
        if (b.doors.first.at.distanceToSquared(me) > doorReach * doorReach &&
            b.doors.every((d) => d.open == 0)) {
          continue;
        }
        var moved = false, hit = false;
        for (final d in b.doors) {
          var want = d.at.distanceToSquared(me) < reach2;
          if (!want) {
            for (final p in walkers) {
              if (p.distanceToSquared(d.at) < reach2) {
                want = true;
                break;
              }
            }
          }
          if (d.open == (want ? 1.0 : 0.0)) continue;
          moved = true;
          final step = dt / doorTime;
          d.open = want
              ? math.min(1.0, d.open + step)
              : math.max(0.0, d.open - step);
          // Choca la hoja mientras no esté casi abierta.
          final open = d.open > 0.6;
          if (open != d.solidOpen) {
            d.solidOpen = open;
            hit = true;
          }
        }
        if (!moved) continue;
        final fadeEnd = t.reach, fadeStart = math.max(0.0, t.reach - 200);
        view.put(_leafKey(b),
            b.leafRecords(fadeStart: fadeStart, fadeEnd: fadeEnd),
            b.doors.length,
            born: t.born[b.index], near: t.near[b.index]);
        if (hit && _solid.contains(b)) _putSolid(b);
      }
    }
  }

  /// El piso de la casa donde está el viajero (§16.4), como las obras.
  void _floors(double dt) {
    final floors = game.flightWorld.floors;
    final state = game.localState;
    final mounted = state.mounted;
    final body = mounted ? state.bird.body : state.rider;
    final at = body.position;
    // Las salas de un templo se tocan: en el borde se pisan las dos.
    final insides = [
      for (final b in _solid)
        if (b.over(at, margin: 0.3)) b,
    ];
    // Donde se pisan dos, manda la que tiene la escalera de mano al alcance.
    var inside = insides.firstOrNull;
    if (!mounted && insides.length > 1) {
      for (final b in insides) {
        final l = b.base.frame.toLocal(at);
        if (b.walk.ladderAt(l.x, l.z, l.h - TravelerBody.feetBelowCenter) ==
            null) {
          continue;
        }
        inside = b;
        insides
          ..remove(b)
          ..insert(0, b);
        break;
      }
    }
    if (inside == null) {
      floors.remove(_floorKey);
      return;
    }
    final w = inside.walk;
    final f = inside.base.frame;
    final me = f.toLocal(at);
    final feet = me.h -
        (mounted
            ? state.bird.genome.groundOffset
            : TravelerBody.feetBelowCenter);
    final r = at.length;
    // La escalera de mano de la torre (§17.4): como en las obras (§7.2 de
    // `construccion.md`), adelante sube y atrás baja.
    final ladder = mounted ? null : w.ladderAt(me.x, me.z, feet);
    double? climbed;
    if (ladder != null) {
      final input = game.lastInput, walk = game.debugWalk ?? input.walk;
      final toward = f.east * ladder.fx + f.north * ladder.fz;
      climbed = WalkSurfaces.climb(
          ladder,
          feet,
          walk != null && walk.length2 > 0.01
              ? walk.dot(toward).clamp(-1.0, 1.0)
              : input.pitch,
          dt);
    }
    // Saltando bajo el techo, la cabeza da contra él y se vuelve a caer.
    final rider = state.rider;
    if (!mounted && rider.mode != MotionMode.grounded && climbed == null) {
      final most = w.headroom(me.x, me.z, feet);
      if (most != null && feet > most) {
        game.carry(-at.normalized() * (feet - most));
        rider.climb = math.min(rider.climb, 0);
      }
    }
    // En un templo cuentan todas sus salas: la guardia de la de al lado
    // no se cae al terreno.
    final next = inside.house?.bare ?? false
        ? [
            for (final b in _solid)
              if (!identical(b, inside) && identical(b.village, inside.village))
                b,
          ]
        : insides.length > 1
            ? insides.sublist(1)
            : const <FolkBuilt>[];
    final nextFeet = [
      for (final b in next)
        // Desde el foso, las salas de al lado se miran a su piso (§16.4).
        math.max(b.base.frame.toLocal(at).h - (me.h - feet), 0.1),
    ];
    floors[_floorKey] = (d) {
      final l = f.toLocal(d * r);
      var top = w.floorAt(l.x, l.z, feet);
      if (climbed != null && (top == null || climbed > top)) top = climbed;
      var out = top == null ? null : f.toWorld(l.x, l.z, top).length;
      for (var i = 0; i < next.length; i++) {
        final g = next[i].base.frame;
        final q = g.toLocal(d * r);
        final t = next[i].walk.floorAt(q.x, q.z, nextFeet[i]);
        if (t == null) continue;
        final h = g.toWorld(q.x, q.z, t).length;
        if (out == null || h > out) out = h;
      }
      return out;
    };
  }

  // ── Sin pasto adentro (§16.4) ─────────────────────────────────────

  late final bool Function(vm.Vector3) _grassHook = _grassHidden;
  int _grassKey = -1;

  /// Suma las casas a los escondites de teselas de hierba (sin
  /// encadenarse con la granja ni el pico, que reponen el suyo); se mira
  /// de nuevo solo cuando cambian las casas cargadas.
  void _hookGrass() {
    final g = game.grassTiles;
    if (g == null) return;
    var dirty = false;
    if (!g.hiders.contains(_grassHook)) {
      g.hiders.add(_grassHook);
      dirty = true;
    }
    final key = Object.hashAll([
      for (final t in _towns.values) Object.hash(t.village.id, t.loaded),
    ]);
    if (key != _grassKey) {
      _grassKey = key;
      dirty = true;
    }
    if (dirty) g.refreshHidden();
  }

  bool _grassHidden(vm.Vector3 center) {
    for (final t in _towns.values) {
      final v = t.village;
      if (v.direction.dot(center) * center.length <= 0) continue;
      for (final b in t.built.take(t.loaded)) {
        if (b.house == null) continue;
        if (b.base.center.distanceToSquared(center) > 64) continue;
        if (b.floorCovers(center)) return true;
      }
    }
    return false;
  }

  /// Luz de verdad de los faroles cercanos (§16.5).
  void lights(LocalLightPicker lights, double night) {
    if (night < 0.02 || _view == null) return;
    final cam = game.cameraPosition;
    for (final t in _towns.values) {
      for (final b in t.built.take(t.loaded)) {
        if (b.base.center.distanceTo(cam) > lightReach + b.reach) continue;
        final house = b.house != null;
        final lamps = b.lampsWorld;
        for (var k = 0; k < lamps.length; k++) {
          final p = lamps[k];
          if (p.distanceToSquared(cam) > lightReach * lightReach) continue;
          final flicker = 0.92 +
              0.08 * math.sin(_clock * 5.3 + p.x * 1.7) *
                  math.sin(_clock * 3.1 + p.z);
          lights.ask(('farol-aldea', b.village.id, b.index, k))
            ..position.setFrom(p)
            ..range = house ? 3.5 : 5.0
            ..color.setValues(1, 0.66, 0.34)
            ..intensity = (house ? 2.2 : 2.6) * night * flicker
            ..weight = (house ? 2.2 : 2.6) * night;
        }
      }
    }
  }
}

class _Town {
  _Town(this.village, this.built, this.reach)
      : near = List.filled(built.length, false),
        born = List.filled(built.length, 0) {
    center = vm.Vector3.zero();
    for (final b in built) {
      center.add(b.base.center);
    }
    if (built.isNotEmpty) center.scale(1 / built.length);
    for (final b in built) {
      radius = math.max(radius, b.base.center.distanceTo(center));
    }
  }

  /// El medio de las casas y lo que se aparta el centro de la más lejana
  /// (el fundido de cada una se mide desde su centro).
  late final vm.Vector3 center;
  double radius = 0;
  bool joinAsked = false;
  final Village village;
  final List<FolkBuilt> built;
  final double reach;
  final List<bool> near;
  final List<double> born;
  int loaded = 0;
}
