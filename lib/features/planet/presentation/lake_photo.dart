import 'dart:async';
import 'dart:io';
import 'dart:math' as math;

import 'package:vector_math/vector_math.dart' as vm;

import '../../camp/presentation/camp_controller.dart';
import '../../colossi/presentation/colossus_controller.dart';
import '../../flight/domain/flight_state.dart';
import '../../flight/presentation/follow_camera.dart';
import '../../trailer/domain/trailer_plan.dart';
import '../../world/presentation/world_game.dart';
import '../domain/world_atlas.dart';

/// `--foto-lagos <carpeta>` (`worldgen.md` §13.3): con `--prueba`, la
/// orilla del lago del tráiler (la misma búsqueda que el director) y tres
/// lagos con cascada cerca del inicio, cada uno desde la orilla y desde el
/// aire. Sirve para comparar antes y después del arreglo del agua que
/// flotaba. Cada vista se anuncia en `estado.txt` (captura de afuera); los
/// lagos elegidos van a `medidas.txt`.
class LakePhoto {
  LakePhoto._();

  /// Carpeta de las fotos (null: apagado). La pone `main.dart`.
  static String? dir;

  static LakePhoto? _run;

  static void start() {
    if (dir == null || _run != null) return;
    final run = _run = LakePhoto._();
    var last = DateTime.now();
    Timer.periodic(const Duration(milliseconds: 16), (t) {
      final now = DateTime.now();
      final dt = now.difference(last).inMicroseconds / 1e6;
      last = now;
      if (!run._tick(dt.clamp(0.0, 0.1))) t.cancel();
    });
  }

  double _clock = 0, _at = 0, _shotAt = -99;
  int _phase = 0, _view = 0;
  final _views = <_View>[];
  vm.Vector3? _hold;
  String? _lastShot;

  bool _tick(double dt) {
    final camp = CampController.live;
    if (camp == null) return true;
    final game = camp.game;
    if (!game.loadTimes.containsKey('shaders')) return true;
    _clock += dt;
    final rider = game.localState.rider;
    final hold = _hold;
    if (hold != null) {
      rider.position.setFrom(hold);
      rider.speed = 0;
      rider.climb = 0;
      rider.drift.setZero();
    }
    if (_clock - _shotAt < 1.5) return true;
    final since = _clock - _at;
    void next() {
      _phase++;
      _at = _clock;
    }

    switch (_phase) {
      case 0:
        if (_clock < 6) return true;
        _plan(game, rider.position.normalized());
        if (_views.isEmpty) {
          _write('estado.txt', 'fin');
          return false;
        }
        next();
      case 1:
        // Ir a la vista y esperar a que cargue el terreno de alrededor.
        final v = _views[_view];
        final w = game.flightWorld;
        final up = v.eye.normalized();
        final ground = math.max(w.floorRadius(up), w.surfaceRadius(up));
        _hold = up * (ground + v.above);
        rider.mode = v.above > 1 ? MotionMode.airborne : MotionMode.grounded;
        final f = v.target - v.eye;
        rider.forward = (f - up * f.dot(up))..normalize();
        if (since < 7) return true;
        next();
      case 2:
        // Girar y bajar la vista hacia el blanco (resorte, como el director
        // del tráiler: en 1.ª persona el rumbo es de la cámara).
        final v = _views[_view];
        final eye = game.cameraPosition;
        final up = eye.normalized();
        final f = v.target - eye;
        final flat = (f - up * f.dot(up))..normalize();
        final h = game.cameraHeading;
        final yaw = math.atan2(h.cross(flat).dot(up), h.dot(flat));
        final to = f.normalized();
        final want = -math.asin(to.dot(up).clamp(-1.0, 1.0)) + v.tilt;
        final cur = -math.asin(game.cameraLook.dot(up).clamp(-1.0, 1.0));
        final dp = (want - cur) * 0.3;
        game.look(
          yaw * 0.3 / FollowCamera.sensitivity,
          (FollowCamera.invertY ? -dp : dp) / FollowCamera.sensitivity,
        );
        if (since < 2.5) return true;
        _shot(v.name);
        next();
      case 3:
        _view++;
        if (_view >= _views.length) {
          _hold = null;
          _write('estado.txt', 'fin');
          return false;
        }
        _phase = 1;
        _at = _clock;
    }
    return true;
  }

  /// El lago del tráiler (búsqueda del director) y tres lagos con cascada.
  void _plan(WorldGame game, vm.Vector3 here) {
    final w = game.flightWorld;
    final s = w.sampler;
    final atlas = s.atlas;
    if (atlas == null) return;
    final radius = w.seaRadius;
    final titans = ColossusController.live?.titanCenters ?? const [];
    final finder = ShoreFinder(
      isLake: (d) => s.lakeLevel(d.x, d.y, d.z) != null && w.isWater(d),
      isWater: w.isWater,
      ground: w.surfaceRadius,
      radius: radius,
      titans: [for (final t in titans) t.at],
    );
    final lakes =
        [
          for (final l in atlas.landmarks)
            if (l.kind == LandmarkKind.mountainLake) l,
        ]..sort(
          (a, b) => b.direction
              .normalized()
              .dot(here)
              .compareTo(a.direction.normalized().dot(here)),
        );
    double away(Landmark l) =>
        math.acos(l.direction.normalized().dot(here).clamp(-1.0, 1.0)) * radius;
    // Como el director: el mejor puntaje entre los 12 más cercanos.
    ShoreSpot? spot;
    Landmark? trailer;
    var best = -double.infinity;
    for (final l in lakes.take(12)) {
      final a = away(l);
      if (a > 12000) break;
      final found = finder.find(l.direction.normalized(), reach: 400);
      if (found == null) continue;
      final score = found.score - a / 12000;
      if (score > best) {
        best = score;
        spot = found;
        trailer = l;
      }
    }
    if (spot != null && trailer != null) {
      _log(
        'Tráiler: lago ${atlas.landmarks.indexOf(trailer)} '
        '(r ${trailer.radius.toStringAsFixed(0)}, nivel '
        '${trailer.a.toStringAsFixed(1)}, salida ${trailer.d > 0}), '
        'orilla a ${(spot.stand.distanceTo(here * radius)).toStringAsFixed(0)} u.',
      );
      _views.add(_View('lago1_trailer', spot.stand, spot.lake, 0, 0.06));
    }
    final chosen = <Landmark>[?trailer];
    for (final l in lakes) {
      if (chosen.length >= 4) break;
      if (l == trailer || l.d <= 0 || l.radius < 40 || l.parent >= 0) continue;
      if (away(l) > 6000) break;
      chosen.add(l);
    }
    for (var k = 0; k < chosen.length; k++) {
      final l = chosen[k];
      final n = k + 1;
      _log(
        'Lago $n: ${atlas.landmarks.indexOf(l)} (r '
        '${l.radius.toStringAsFixed(0)}, nivel ${l.a.toStringAsFixed(1)}, '
        'a ${away(l).toStringAsFixed(0)} u del inicio).',
      );
      if (l.d <= 0) {
        _addAir('lago${n}_aire', l, radius);
        continue;
      }
      // Desde la orilla, mirando la salida (donde el borde baja).
      final c = l.direction.normalized();
      final out = vm.Vector3(l.path[0], l.path[1], l.path[2]);
      final side = c.cross(out)..normalize();
      final lip = (c * radius + out * l.radius) * 1.0;
      final standDir = (out * math.cos(1.1) + side * math.sin(1.1))
        ..normalize();
      final stand = c * radius + standDir * (l.radius * 1.2);
      _views.add(
        _View(
          'lago${n}_orilla',
          stand,
          lip.normalized() * (radius + l.a),
          0,
          0.02,
        ),
      );
      _addAir('lago${n}_aire', l, radius);
    }
  }

  void _addAir(String name, Landmark l, double radius) {
    final c = l.direction.normalized();
    final helper = c.y.abs() < 0.9 ? vm.Vector3(0, 1, 0) : vm.Vector3(1, 0, 0);
    final e = c.cross(helper)..normalize();
    final dirOut = l.d > 0 ? vm.Vector3(l.path[0], l.path[1], l.path[2]) : e;
    // Del lado opuesto a la salida, mirando hacia ella por encima del agua.
    final eye = c * radius - dirOut * (l.radius * 1.9);
    _views.add(_View(name, eye, c * (radius + l.a), 45, 0));
  }

  void _shot(String name) {
    if (_lastShot == name) return;
    _lastShot = name;
    _shotAt = _clock;
    _write('estado.txt', name);
  }

  void _log(String text) => _write('medidas.txt', '$text\n', append: true);

  void _write(String file, String text, {bool append = false}) {
    final d = dir;
    if (d == null) return;
    try {
      File('$d${Platform.pathSeparator}$file').writeAsStringSync(
        text,
        mode: append ? FileMode.append : FileMode.write,
      );
    } on FileSystemException {
      // Sin carpeta: no hay fotos.
    }
  }
}

class _View {
  _View(this.name, this.eye, this.target, this.above, this.tilt);
  final String name;
  final vm.Vector3 eye, target;
  final double above, tilt;
}
