import 'dart:async';
import 'dart:io';
import 'dart:math' as math;

import 'package:vector_math/vector_math.dart' as vm;

import '../../flight/domain/flight_state.dart';
import '../../flight/domain/flight_world.dart';
import '../../resources/domain/planted_trees.dart';
import 'camp_controller.dart';

/// `--foto-semillas <carpeta>` (`recursos.md` §5.16): con `--prueba`, en
/// un llano: una bellota en la mano (1.ª persona), el fantasma del brote
/// con «Clic  Plantar», el brote recién plantado (y regado), las etapas
/// con el reloj del mundo adelantado (también a mitad de cada paso entre
/// etapas) y el árbol adulto, que se tala a hachazos y suelta semillas.
/// Cada vista va a `estado.txt` y lo medido a `medidas.txt`.
class SemillasPhoto {
  SemillasPhoto._(this.dir);

  final String dir;

  /// Carpeta de las fotos (null: apagado). La pone `main.dart`.
  static String? on;

  static void start() {
    final d = on;
    if (d == null) return;
    final run = SemillasPhoto._(d);
    var last = DateTime.now();
    Timer.periodic(const Duration(milliseconds: 16), (t) {
      final now = DateTime.now();
      final dt = now.difference(last).inMicroseconds / 1e6;
      last = now;
      if (!run._tick(dt.clamp(0.0, 0.1))) t.cancel();
    });
  }

  /// Las etapas que se fotografían (fracción del crecimiento) y su nombre.
  static const _stages = [
    (0.15, '04_etapa_brote'),
    (0.25, '05_paso_brote_a_arbolito'),
    (0.45, '06_etapa_arbolito'),
    (0.85, '07_arbolito_grande'),
    (0.97, '08_paso_a_arbol'),
    (1.0, '09_arbol_adulto'),
  ];

  double _clock = 0, _at = 0, _wait = 0, _waitLog = 0;
  int _phase = 0, _stage = 0, _hits = 0;
  vm.Vector3? _eye, _look, _spot, _dir;
  void Function(double dt)? _hook;
  PlantedTree? _tree;
  double _fellAt = -1;
  int _logged = -1;

  bool _tick(double dt) {
    _wait += dt;
    final camp = CampController.live;
    if (camp == null) return _waiting('sin campamento');
    final game = camp.game;
    if (!game.loadTimes.containsKey('shaders')) {
      return _waiting('sombreadores sin cargar');
    }
    _clock += dt;
    if (_hook == null || !identical(game.onBuildFrame, _hook)) {
      final previous = game.onBuildFrame;
      _hook = (dt) {
        previous?.call(dt);
        if (_eye != null) {
          game.followOverride(_eye, (_look! - _eye!)..normalize(), 1);
        } else {
          game.followOverride(null, null, 0);
        }
      };
      game.onBuildFrame = _hook;
    }
    final w = game.flightWorld;
    final r = game.localState.rider;
    final t = _clock - _at;
    switch (_phase) {
      case 0:
        if (_clock < 12) return true;
        if (game.localState.mounted) return _waiting('montado en el ave');
        final flat = _flatSpot(w, r.position);
        if (flat == null) return _fail('Sin llano a < 600 u.');
        _spot = flat.$1;
        _dir = flat.$2;
        camp.debugHold(TreeSeeds.bellota, 5);
        _next(1);
      case 1:
        // La bellota en la mano, en 1.ª persona.
        _stand(w, r, _spot!);
        if (game.firstPersonAmount < 0.99) {
          game.zoom(-40);
          return true;
        }
        if (t > 2) _shot('01_semilla_en_la_mano');
        if (t < 2.6) return true;
        _next(2);
      case 2:
        // El fantasma del brote y el aviso, en 3.ª persona.
        _stand(w, r, _spot!);
        if (game.firstPersonAmount > 0.01) {
          game.zoom(40);
          return true;
        }
        final up = _spot!.normalized();
        final fw = _tangentTo(up, _dir!);
        final side = up.cross(fw)..normalize();
        final ghost = r.position + fw * 0.6;
        _eye = r.position - fw * 0.4 + side * 0.7 + up * 0.55;
        _look = ghost + up * 0.03;
        if (t > 1.5) _shot('02_plantar_fantasma');
        if (t < 2) return true;
        _log('Aviso: «${camp.prompt.value}».');
        camp.use();
        _next(3);
      case 3:
        _stand(w, r, _spot!);
        final list = camp.planted.toList();
        if (list.isEmpty) {
          if (t > 3) return _fail('No se plantó.');
          return true;
        }
        _tree = list.last;
        final tr = _tree!;
        _log(
          'Plantado: especie ${tr.kind}, a '
          '${tr.position.distanceTo(r.position).toStringAsFixed(2)} u; '
          'quedan ${camp.inHand?.count ?? 0} bellotas en la mano.',
        );
        // Regado: crece a ritmo 1 mientras está mojado.
        final watered = camp.waterSapling(tr.id);
        _log('Regado: $watered.');
        _next(4);
      case 4:
        _stand(w, r, _spot!);
        _closeUp(_tree!, 0.22);
        if (t > 1.2) _shot('03_brote_recien_plantado');
        if (t < 1.8) return true;
        _log('Mojado ahora: ${_tree!.wetAt(camp.worldAge)}.');
        _next(5);
      case 5:
        // Las etapas: adelanta el reloj hasta la que sigue.
        final tr = _tree!;
        _standAway(w, r);
        final (goal, name) = _stages[_stage];
        if (_logged != _stage) {
          _logged = _stage;
          var guard = 0;
          while (tr.growth(camp.worldAge) < goal - 1e-6 && guard++ < 4000) {
            camp.debugAdvanceAge(2);
          }
          final look = tr.look(camp.worldAge);
          _log(
            '$name: crecimiento '
            '${(tr.growth(camp.worldAge) * 100).toStringAsFixed(1)} %, '
            'etapa ${tr.stage(camp.worldAge).name}, brote '
            '${look.sprout.toStringAsFixed(2)}, árbol '
            '${look.tree.toStringAsFixed(2)}.',
          );
        }
        final look = tr.look(camp.worldAge);
        _closeUp(tr, math.max(0.22, look.tree * 7));
        if (t > 1.2) _shot(name);
        if (t < 1.8) return true;
        _stage++;
        if (_stage < _stages.length) {
          _next(5);
        } else {
          _next(6);
        }
      case 6:
        // A hachazos, como uno del mundo.
        final tr = _tree!;
        final up = tr.position.normalized();
        final fw = _tangentTo(up, _dir!);
        final stand = tr.position - fw * 0.45;
        _stand(w, r, stand);
        final side = up.cross(fw)..normalize();
        _eye = tr.position - fw * 3.5 + side * 2.5 + up * 1.6;
        _look = tr.position + up * 1.0;
        if (_fellAt < 0 && t > 0.6 + _hits * 0.35) {
          if (!camp.debugChop(tr.id)) {
            if (t > 5) return _fail('El adulto no es un nodo de árbol.');
            return true;
          }
          _hits++;
          if (_hits == 3) _shot('10_hachazos');
        }
        if (_fellAt < 0 && _isFelled(camp, tr)) {
          _fellAt = _clock;
          _log('Cayó con $_hits hachazos.');
        }
        if (_fellAt >= 0 && _clock - _fellAt > 0.8) _shot('11_cae');
        if (_fellAt >= 0 && _clock - _fellAt > 6) {
          _shot('12_tocon_y_tronco');
          _log('Semillas en el suelo: ${camp.seedDrops}.');
          _next(7);
        }
        if (t > 30) return _fail('No cayó en 30 s ($_hits hachazos).');
      case 7:
        if (t < 1) return true;
        _eye = null;
        _log('Fin.');
        _write('estado.txt', 'fin');
        return false;
    }
    return true;
  }

  bool _isFelled(CampController camp, PlantedTree tr) =>
      !camp.treeStandingDebug(tr.id);

  /// La cámara de costado mirando el plantado, a [size] u de alto.
  void _closeUp(PlantedTree tr, double size) {
    final up = tr.position.normalized();
    final fw = _tangentTo(up, _dir!);
    final side = up.cross(fw)..normalize();
    // Desde arriba del pasto (el brote mide ~0,22 u).
    final d = 0.45 + size * 0.9;
    // Chico, casi desde arriba: el pasto del prado lo tapa de costado.
    final high = size < 0.3 ? 0.75 : 0.3;
    _eye =
        tr.position - fw * d * 0.5 + side * d * 0.5 + up * (high + size * 0.45);
    _look = tr.position + up * (size * 0.4);
  }

  void _next(int phase) {
    _phase = phase;
    _at = _clock;
  }

  /// El viajero a un lado, fuera de cuadro.
  void _standAway(FlightWorld w, FlightState r) {
    final up = _spot!.normalized();
    final fw = _tangentTo(up, _dir!);
    _stand(w, r, _spot! - fw * 3);
  }

  void _stand(FlightWorld w, FlightState r, vm.Vector3 at) {
    final up = at.normalized();
    r
      ..position = up * (w.surfaceRadius(up) + 0.3)
      ..forward = _tangentTo(up, _dir!)
      ..speed = 0
      ..mode = MotionMode.grounded
      ..inWater = false;
  }

  static vm.Vector3 _tangentTo(vm.Vector3 up, vm.Vector3 dir) =>
      (dir - up * dir.dot(up))..normalize();

  /// Un llano cerca de [from]: 30 u sin agua y con la tierra a ±0,4 u.
  (vm.Vector3, vm.Vector3)? _flatSpot(FlightWorld w, vm.Vector3 from) {
    final up0 = from.normalized();
    final t0 = _tangent(up0), b0 = up0.cross(t0)..normalize();
    for (var rad = 0.0; rad < 600; rad += 8) {
      final n = math.max(1, (2 * math.pi * rad / 8).ceil());
      for (var k = 0; k < n; k++) {
        final a = 2 * math.pi * k / n;
        final p = from + t0 * (rad * math.cos(a)) + b0 * (rad * math.sin(a));
        final up = p.normalized();
        if (w.isWater(up)) continue;
        final h0 = w.surfaceRadius(up);
        final t = _tangent(up), b = up.cross(t)..normalize();
        for (var j = 0; j < 8; j++) {
          final c = 2 * math.pi * j / 8;
          final dir = t * math.cos(c) + b * math.sin(c);
          final side = up.cross(dir)..normalize();
          var worst = 0.0;
          for (var x = -16.0; x <= 4 && worst <= 0.4; x += 2) {
            for (final y in [-4.0, 0.0, 4.0]) {
              final q = (up * h0 + dir * x + side * y).normalized();
              worst = w.isWater(q)
                  ? 99
                  : math.max(worst, (w.surfaceRadius(q) - h0).abs());
            }
          }
          // Sin nada sólido donde va el árbol.
          if (worst <= 0.4 &&
              w.obstaclePush(up * h0 + dir * 0.6 + up * 0.3, 1.2) == null) {
            return (up * h0, dir);
          }
        }
      }
    }
    return null;
  }

  static vm.Vector3 _tangent(vm.Vector3 up) =>
      up.cross(up.y.abs() < 0.9 ? vm.Vector3(0, 1, 0) : vm.Vector3(1, 0, 0))
        ..normalize();

  bool _waiting(String why) {
    if (_wait - _waitLog >= 10) {
      _waitLog = _wait;
      _log('Esperando (${_wait.toStringAsFixed(0)} s): $why.');
    }
    return true;
  }

  bool _fail(String why) {
    _log(why);
    _write('estado.txt', 'fin');
    return false;
  }

  String? _lastShot;

  void _shot(String name) {
    if (_lastShot == name) return;
    _lastShot = name;
    _write('estado.txt', name);
  }

  void _log(String text) => _write('medidas.txt', '$text\n', append: true);

  void _write(String file, String text, {bool append = false}) {
    try {
      File('$dir${Platform.pathSeparator}$file').writeAsStringSync(
        text,
        mode: append ? FileMode.append : FileMode.write,
      );
    } on FileSystemException {
      // Sin carpeta.
    }
  }
}
