import 'dart:io';
import 'dart:math' as math;

import 'package:vector_math/vector_math.dart' as vm;

import '../../flight/domain/flight_state.dart';
import '../../flight/presentation/follow_camera.dart';
import '../../world/presentation/world_game.dart';
import '../data/rock_variants.dart';
import '../domain/rock_hull.dart';
import '../domain/scenery_obstacles.dart';

/// `--foto-losa <carpeta>` (`scenery_v2.md` §20.6): busca la losa más
/// grande cerca del inicio y deja al viajero **dentro** de su borde, justo
/// donde el elipsoide de antes no llegaba (la franja de la base). La física
/// debe sacarlo y la cámara no debe quedar dentro: vistas en 1.ª persona
/// mirándola, 3.ª de espaldas a ella (la cámara se acerca) y de frente, y
/// una de afuera (con `--choques` se ve el poliedro). Escribe cada vista
/// en `estado.txt` para la captura y en `medidas.txt` si el viajero y los
/// ojos quedaron fuera de la piedra.
class SlabPhoto {
  SlabPhoto(this.game);

  final WorldGame game;

  static const _views = [
    'losa_1p',
    'losa_1p_pegado',
    'losa_3p_espalda',
    'losa_3p_frente',
    'losa_afuera',
  ];

  double _clock = 0;
  int _view = -1;
  double _viewAt = 0, _cycledAt = -9;
  bool _shot = false, _hooked = false;
  vm.Vector3? _eye, _look;
  Obstacle? _slab;
  vm.Vector3? _edge, _outward;

  void tick(double dt) {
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
    if (_view < 0) {
      if (_clock < 25 || game.localState.mounted) return;
      if (!_find()) {
        _write('estado.txt', 'fin');
        _write('medidas.txt', 'No encontré una losa cerca del inicio.\n');
        _view = _views.length;
        return;
      }
      _view = 0;
      _viewAt = _clock;
      return;
    }
    if (_view >= _views.length) return;
    final name = _views[_view];
    final t = _clock - _viewAt;
    final firstPerson = name.contains('1p');
    // A la vista que toca: acercar del todo entra a 1.ª persona y alejar
    // un paso sale (`FollowCamera.zoom`).
    final fpNow = game.firstPersonAmount > 0.5;
    if (fpNow != firstPerson && _clock - _cycledAt > 0.6) {
      _cycledAt = _clock;
      game.zoom(firstPerson ? -40 : 1);
    }
    // Al empezar, el viajero va adentro del borde de la losa (lo que antes
    // quedaba fuera del elipsoide); de ahí lo saca la física.
    if (t < 0.4 && name != 'losa_afuera') _place(name);
    // En 1.ª persona la vista no vuelve sola detrás: se gira con el mouse
    // hasta mirar la losa.
    if (firstPerson && t > 0.5 && t < 3) _aimAtSlab();
    if (name == 'losa_afuera' && _eye == null) {
      final up = _edge!.normalized();
      final p = game.localState.rider.position;
      _eye = p + _outward! * 1.6 + up * 0.9;
      _look = p.clone();
    }
    if (!_shot && t > 4.5) {
      _shot = true;
      _report(name);
      _write('estado.txt', name);
    } else if (t > 6.5) {
      _view++;
      _viewAt = _clock;
      _shot = false;
      if (_view >= _views.length) {
        _eye = _look = null;
        game.followOverride(null, null, 0);
        _write('estado.txt', 'fin');
      }
    }
  }

  /// La losa más ancha a ≤ 150 u y el punto de su base que más sale.
  bool _find() {
    final solids = game.flightWorld.obstacles;
    Obstacle? best;
    solids.forEachNear(game.localState.rider.position, 150, (o) {
      if (!o.isRock) return;
      if (!slabVariants.contains(RockHull.variantOf(o.squash))) return;
      if (best == null || o.radius > best!.radius) best = o;
    });
    final slab = best;
    final v = slab == null ? -1 : RockHull.variantOf(slab.squash);
    if (slab == null || v >= solids.rockHulls.length) return false;
    final planes = solids.rockHulls[v];
    final up = slab.up;
    final x = RockHull.sideAxis(up, RockHull.yawOf(slab.squash));
    final z = x.cross(up);
    var far = 0.0;
    vm.Vector3? dir;
    for (var k = 0; k < 32; k++) {
      final a = k / 32 * 2 * math.pi;
      final lx = math.cos(a), lz = math.sin(a);
      // Hasta dónde llega la piedra a ras del suelo en esa dirección.
      var reach = double.infinity;
      for (var i = 0; i + 3 < planes.length; i += 4) {
        final along = planes[i] * lx + planes[i + 2] * lz;
        if (along > 1e-6) reach = math.min(reach, planes[i + 3] / along);
      }
      if (reach.isFinite && reach > far) {
        far = reach;
        dir = x * lx + z * lz;
      }
    }
    if (dir == null) return false;
    _slab = slab;
    _outward = dir..normalize();
    // 0,1 u adentro del borde: el elipsoide de antes medía 0,67 del ancho
    // en la base; esto queda en la piedra para cualquier losa ancha.
    _edge = slab.center + dir * (far * slab.radius - 0.1);
    _write(
      'medidas.txt',
      'Losa de ${slab.radius.toStringAsFixed(2)} u de ancho; su base llega '
          'a ${(far * slab.radius).toStringAsFixed(2)} u del centro '
          '(el elipsoide de antes, a '
          '${(0.67 * slab.radius).toStringAsFixed(2)} u).\n',
    );
    return true;
  }

  void _place(String name) {
    final edge = _edge!;
    final rider = game.localState.rider;
    final up = edge.normalized();
    final floor = game.flightWorld.floorRadius(up);
    rider.position.setFrom(up * (floor + 0.12));
    // Mirando la losa (1.ª y de frente) o de espaldas a ella.
    final toward = -_outward!;
    final face = name == 'losa_3p_espalda' ? -toward : toward;
    rider.forward = (face - up * face.dot(up))..normalize();
    rider.speed = 0;
    rider.mode = MotionMode.grounded;
  }

  void _aimAtSlab() {
    final up = game.localState.rider.position.normalized();
    final h = game.cameraHeading;
    var want = -_outward!;
    want = want - up * want.dot(up);
    if (h.length2 < 1e-8 || want.length2 < 1e-8) return;
    want.normalize();
    final angle = math.atan2(h.cross(want).dot(up), h.dot(want));
    if (angle.abs() > 0.01) game.look(angle / FollowCamera.sensitivity, 0);
  }

  void _report(String name) {
    final solids = game.flightWorld.obstacles;
    final slab = _slab!;
    final body = game.localState.rider.position;
    final eye = game.cameraPosition;
    bool inside(vm.Vector3 p) =>
        slab.push(p, 0.001, solids.rockHulls) != null;
    final gap = body.distanceTo(_edge!);
    _write(
      'medidas.txt',
      '$name · viajero ${inside(body) ? 'DENTRO' : 'fuera'} '
          '(salió ${gap.toStringAsFixed(2)} u) · ojos '
          '${inside(eye) ? 'DENTRO' : 'fuera'} · 1.ª persona '
          '${game.firstPersonAmount.toStringAsFixed(2)}\n',
    );
  }

  void _write(String file, String text) {
    final d = SlabPhoto.dir;
    if (d == null) return;
    try {
      File('$d${Platform.pathSeparator}$file').writeAsStringSync(
        text,
        mode: file == 'estado.txt' ? FileMode.write : FileMode.append,
      );
    } on FileSystemException {
      // Sin carpeta.
    }
  }

  /// Carpeta de las fotos (null: apagado). La pone `main.dart`.
  static String? dir;
}
