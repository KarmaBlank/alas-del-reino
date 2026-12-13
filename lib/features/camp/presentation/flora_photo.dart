import 'dart:async';
import 'dart:io';
import 'dart:math' as math;

import 'package:vector_math/vector_math.dart' as vm;

import '../../flight/domain/flight_state.dart';
import '../../flight/presentation/follow_camera.dart';
import '../../resources/data/scenery_tree_source.dart';
import '../../resources/data/small_node_field.dart';
import '../../resources/domain/night_glow.dart';
import '../../resources/domain/resource_nodes.dart';
import '../../scenery/data/plant_generator.dart';
import '../../vegetation/data/lily_pad_field.dart';
import '../../vegetation/domain/lily_pads.dart';
import '../../world/presentation/world_game.dart';
import 'camp_controller.dart';

/// `--foto-flora <carpeta>` (`scenery_v2.md` §21–22, `water.md` §13): con
/// `--prueba`, saca el sauce (de cerca, de lado y de lejos, y junto a un
/// roble o árbol alto), una planta de luz de noche con sus luciérnagas y
/// un grupo de nenúfares. Cada vista se anuncia en `estado.txt` (un
/// script saca la captura) y lo que encontró va a `medidas.txt`.
class FloraPhoto {
  FloraPhoto._();

  /// Carpeta de las fotos (null: apagado). La pone `main.dart`.
  static String? dir;

  static FloraPhoto? _run;

  static void start() {
    if (dir == null || _run != null) return;
    final run = _run = FloraPhoto._();
    var last = DateTime.now();
    Timer.periodic(const Duration(milliseconds: 16), (t) {
      final now = DateTime.now();
      final dt = now.difference(last).inMicroseconds / 1e6;
      last = now;
      if (!run._tick(dt.clamp(0.0, 0.1))) t.cancel();
    });
  }

  double _clock = 0, _at = 0;
  int _phase = 0;
  bool _hooked = false;
  vm.Vector3? _eye, _look;
  SceneryTreeSource? _trees;
  SmallNodeField? _small;
  LilyPadField? _lilies;
  ResourceNode? _willow, _other, _glow;
  LilyPad? _pad;
  String? _lastShot;
  WorldGame? _game;

  static int _speciesOf(PlantKind k) => k.index + 1;

  bool _tick(double dt) {
    final camp = CampController.live;
    if (camp == null) return true;
    final game = _game = camp.game;
    if (!game.loadTimes.containsKey('shaders')) return true;
    _clock += dt;
    if (!_hooked) {
      _hooked = true;
      final previous = game.onBuildFrame;
      game.onBuildFrame = (dt) {
        previous?.call(dt);
        if (_eye != null) {
          game.followOverride(_eye, (_look! - _eye!)..normalize(), 1);
        }
      };
    }
    final rider = game.localState.rider;
    final sampler = game.flightWorld.sampler;
    final t = _clock - _at;
    switch (_phase) {
      // ── El sauce ──────────────────────────────────────────────────
      case 0:
        if (_clock < 14 || game.localState.mounted) return true;
        _trees ??= SceneryTreeSource(sampler);
        final reach = math.min(60 + 40 * (_clock - 14), 900.0);
        ResourceNode? best;
        var bestD = double.infinity;
        for (final n in _trees!.near(rider.position, reach)) {
          if (n.kind != NodeKind.tree ||
              n.species != _speciesOf(PlantKind.willow)) {
            continue;
          }
          final d = n.base.distanceTo(rider.position);
          if (d < bestD) {
            bestD = d;
            best = n;
          }
        }
        if (best == null) {
          if (_clock > 40) {
            _log('No encontré un sauce.');
            _next(3);
          }
          return true;
        }
        _willow = best;
        // Un roble o árbol alto cerca, para comparar.
        var od = double.infinity;
        for (final n in _trees!.near(best.base, 60)) {
          if (n.kind != NodeKind.tree) continue;
          if (n.species != _speciesOf(PlantKind.oak) &&
              n.species != _speciesOf(PlantKind.tallForest)) {
            continue;
          }
          final d = n.base.distanceTo(best.base);
          if (d > 4 && d < od) {
            od = d;
            _other = n;
          }
        }
        _log('Sauce ${best.id} a ${bestD.toStringAsFixed(0)} u, alto '
            '${best.height.toStringAsFixed(1)}; vecino: '
            '${_other == null ? 'ninguno' : '${_other!.id} a ${od.toStringAsFixed(1)} u'}.');
        _next(1);
      case 1:
        final w = _willow!;
        final h = w.height;
        final mid = w.base + w.up * (h * 0.55);
        if (t < 3.5) {
          _frame(game, 'cerca', _spotAt(game, w, 0, h * 1.3) + w.up * (h * 0.15),
              mid);
          if (t > 3) _shot('sauce_cerca');
        } else if (t < 7) {
          _frame(game, 'lado',
              _spotAt(game, w, math.pi / 2, h * 1.4) + w.up * (h * 0.1), mid);
          if (t > 6.5) _shot('sauce_lado');
        } else if (t < 10.5) {
          _frame(game, 'lejos',
              _spotAt(game, w, 0, h * 3.2) + w.up * (h * 0.45), mid);
          if (t > 10) _shot('sauce_lejos');
        } else if (t < 14) {
          final o = _other;
          if (o == null) {
            _next(2);
            return true;
          }
          final both = (w.base + o.base) * 0.5 + w.up * (h * 0.5);
          final span = w.base.distanceTo(o.base);
          final across = (o.base - w.base).normalized();
          var out = w.up.cross(across).normalized();
          final dist = span * 0.9 + h * 1.4;
          if (!_clear(game, both + out * dist)) out = -out;
          _frame(game, 'vecino',
              _ground(game, both + out * dist) + w.up * (h * 0.25), both);
          if (t > 13.5) _shot('sauce_y_vecino');
        } else {
          _next(2);
        }
      // ── De noche: plantas de luz y luciérnagas ────────────────────
      case 2:
        if (t < 0.1) {
          _eye = _look = null;
          game.followOverride(null, null, 0);
          game.setHour(22);
          _framed = null;
        }
        _small ??= SmallNodeField(sampler);
        final reach = math.min(40 + 30 * t, 600.0);
        ResourceNode? best;
        var bestD = double.infinity;
        for (final n in _small!.near(rider.position, reach)) {
          if (n.kind != NodeKind.glowPlant) continue;
          final d = n.base.distanceTo(rider.position);
          if (d < bestD) {
            bestD = d;
            best = n;
          }
        }
        if (best == null) {
          if (t > 25) {
            _log('No encontré plantas de luz.');
            _next(4);
          }
          return true;
        }
        _glow = best;
        _log('Planta de luz ${GlowSpecies.of(best.species).label} a '
            '${bestD.toStringAsFixed(0)} u.');
        _next(3);
      case 3:
        final g = _glow;
        if (g == null) {
          _next(4);
          return true;
        }
        final mid = g.base + g.up * 0.15;
        if (t < 5) {
          // De cerca (4 u), a la altura de los ojos.
          _frame(game, 'n_cerca', _spotAt(game, g, 0, 4) + g.up * 0.55, mid);
          if (t > 4.5 && _lastShot != 'noche_planta') {
            _log('Luces locales: ${camp.localLightsLine}');
          }
          if (t > 4.5) _shot('noche_planta');
        } else if (t < 9) {
          _frame(game, 'n_lejos', _spotAt(game, g, 0, 20) + g.up * 1.2, mid);
          if (t > 8.5) _shot('noche_lejos');
        } else {
          _next(4);
        }
      // ── Nenúfares ─────────────────────────────────────────────────
      case 4:
        if (t < 0.1) {
          _eye = _look = null;
          game.followOverride(null, null, 0);
          game.setHour(10);
        }
        _lilies ??= LilyPadField(_small ?? SmallNodeField(sampler));
        final reach = math.min(60 + 40 * t, 1500.0);
        LilyPad? best;
        var bestD = double.infinity;
        final r = sampler.config.radius;
        for (final p in _lilies!.near(rider.position, reach)) {
          final d = (p.dir * r).distanceTo(rider.position);
          if (d < bestD) {
            bestD = d;
            best = p;
          }
        }
        if (best == null) {
          if (t > 40) {
            _log('No encontré nenúfares.');
            _finish();
            return false;
          }
          return true;
        }
        _pad = best;
        _log('Nenúfares a ${bestD.toStringAsFixed(0)} u.');
        final at = best.dir * best.level;
        _put(game, at + _tangent(best.dir) * 4);
        _next(5);
      case 5:
        final p = _pad!;
        final up = p.dir;
        final at = up * p.level;
        final side = _tangent(up);
        if (t > 4 && t < 7) {
          _view(at + side * 2.2 + up * 1.1, at);
          if (t > 6) _shot('nenufares');
        } else if (t >= 7 && t < 10) {
          _view(at + side * 0.8 + up * 0.45, at);
          if (t > 9) _shot('nenufares_cerca');
        } else if (t >= 10) {
          _finish();
          return false;
        }
    }
    return true;
  }

  String? _framed;

  /// Una vista: la primera vez para al viajero bajo [eye] (así el pasto
  /// y lo chico se arman alrededor de la cámara) y fija la cámara.
  void _frame(WorldGame game, String name, vm.Vector3 eye, vm.Vector3 look) {
    if (_framed != name) {
      _framed = name;
      _put(game, eye);
    }
    _view(eye, look);
    _aimAt(game, look);
  }

  /// Gira la vista de 1.ª persona hacia [target] (rumbo y cabeceo), como
  /// lo haría el jugador con el mouse.
  void _aimAt(WorldGame game, vm.Vector3 target) {
    final eye = game.cameraPosition;
    final up = eye.normalized();
    final to = target - eye;
    final flat = to - up * to.dot(up);
    final h = game.cameraHeading;
    if (flat.length2 < 1e-8 || h.length2 < 1e-8) return;
    final want = flat.normalized();
    final yaw = math.atan2(h.cross(want).dot(up), h.dot(want));
    final pitch = -math.atan2(to.dot(up), flat.length);
    game.look(yaw / FollowCamera.sensitivity,
        (pitch - game.lookPitch) / FollowCamera.sensitivity);
  }

  /// Un lugar en el suelo a [dist] u de [n], girado [angle] desde su
  /// frente, libre de agua y de troncos (prueba vueltas de 30° si no).
  vm.Vector3 _spotAt(WorldGame game, ResourceNode n, double angle, double dist) {
    final a = _away(n), b = _side(n);
    for (var k = 0; k < 12; k++) {
      final turn = angle + (k.isEven ? 1 : -1) * ((k + 1) ~/ 2) * math.pi / 6;
      final p = n.base - (a * math.cos(turn) + b * math.sin(turn)) * dist;
      if (_clear(game, p)) return _ground(game, p);
    }
    return _ground(
        game, n.base - (a * math.cos(angle) + b * math.sin(angle)) * dist);
  }

  /// Sin agua y sin un tronco a menos de 1,5 u.
  bool _clear(WorldGame game, vm.Vector3 p) {
    final d = p.normalized();
    if (game.flightWorld.isWater(d)) return false;
    for (final n in _trees?.near(p, 6) ?? const <ResourceNode>[]) {
      if (n.kind != NodeKind.tree) continue;
      if (n.base.distanceTo(p) < n.trunkRadius + 1.5) return false;
    }
    return true;
  }

  static vm.Vector3 _ground(WorldGame game, vm.Vector3 p) {
    final d = p.normalized();
    return d * game.flightWorld.surfaceRadius(d);
  }

  void _next(int phase) {
    _phase = phase;
    _at = _clock;
  }

  void _finish() {
    _write('estado.txt', 'fin');
  }

  void _view(vm.Vector3 eye, vm.Vector3 look) {
    _eye = eye;
    _look = look;
  }

  /// Para al viajero en [at] (sobre el suelo o el agua).
  void _put(WorldGame game, vm.Vector3 at) {
    final rider = game.localState.rider;
    final up = at.normalized();
    rider.position.setFrom(up * (game.flightWorld.surfaceRadius(up) + 0.12));
    rider.speed = 0;
    rider.mode = MotionMode.grounded;
  }

  static vm.Vector3 _tangent(vm.Vector3 up) =>
      up.cross(up.y.abs() < 0.9 ? vm.Vector3(0, 1, 0) : vm.Vector3(1, 0, 0))
        ..normalize();

  static vm.Vector3 _side(ResourceNode n) => _tangent(n.up);
  static vm.Vector3 _away(ResourceNode n) =>
      n.up.cross(_side(n)).normalized();

  /// Anuncia la captura y anota desde dónde se sacó de verdad: la
  /// cámara del cuadro y su distancia al objetivo (para comprobar que el
  /// viajero se movió y que mira lo que debe).
  void _shot(String name) {
    if (_lastShot == name) return;
    _lastShot = name;
    _write('estado.txt', name);
    final game = _game, look = _look;
    if (game == null || look == null) return;
    final cam = game.cameraPosition;
    final to = (look - cam)..normalize();
    // Hacia dónde mira: el rumbo inclinado por el cabeceo (positivo,
    // hacia abajo; el mismo convenio que [_aimAt]).
    final up = cam.normalized();
    final p = game.lookPitch;
    final ahead = (game.cameraHeading * math.cos(p) - up * math.sin(p))
      ..normalize();
    _log('$name: cámara a ${cam.distanceTo(look).toStringAsFixed(1)} u del '
        'objetivo, desvío ${(math.acos(to.dot(ahead).clamp(-1.0, 1.0)) * 180 / math.pi).toStringAsFixed(0)}°, '
        'viajero a ${game.localState.rider.position.distanceTo(look).toStringAsFixed(1)} u.');
  }

  void _log(String text) => _write('medidas.txt', '$text\n', append: true);

  void _write(String file, String text, {bool append = false}) {
    final d = dir;
    if (d == null) return;
    try {
      File('$d/$file').writeAsStringSync(text,
          mode: append ? FileMode.append : FileMode.write);
    } catch (_) {}
  }
}
