import 'dart:io';
import 'dart:math' as math;

import 'package:vector_math/vector_math.dart' as vm;

import '../../flight/domain/flight_state.dart';
import '../../flight/domain/flight_world.dart';
import '../domain/body/creature_body.dart';
import '../domain/creature_family.dart';
import '../domain/planet_species.dart';
import 'creature_controller.dart';

/// `--foto-cuerpos <carpeta>` (`criaturas.md` §19.5): en un llano, una
/// por una, 12 criaturas variadas de lado y de tres cuartos, a la misma
/// escala relativa (la cámara se aleja según su tamaño). Sirve para la
/// hoja de antes y después de las proporciones. Cada vista va a
/// `estado.txt` y lo medido (largo y grosor de pata, radio del torso) a
/// `medidas.txt`.
class CuerposPhoto {
  CuerposPhoto(this.dir);

  final String dir;

  /// Encendido por `main.dart`.
  static bool on = false;

  /// `--trote`: en vez de quieta, al trote (1,3 largos de pata por
  /// segundo), con 4 cuadros de lado separados 0,35 s
  /// (`fauna_por_planeta.md` §6, (e)).
  static bool trot = false;

  /// Separación de los cuadros al trote (s).
  static const trotEvery = 0.35;

  /// Variadas: grandes y chicas, bípeda, de caparazón, de muchas
  /// vértebras y montables.
  /// `--foto-planetas 20261214,777001` (`fauna_por_planeta.md` §6): las
  /// especies generadas de cada semilla (`PlanetSpecies.sampler`) en
  /// fila, de lado; después una por una, de lado y de tres cuartos.
  static List<int> planetSeeds = const [];

  /// Las generadas (null: las del Códice de [species]).
  List<SpeciesDef>? _defs;
  int _seedI = 0;
  final List<String> _row = [];
  double _rowLength = 0;

  int get _count => _defs?.length ?? species.length;

  static List<SpeciesDef> generated(int seed) => [
    for (var i = 0; i < PlanetSpecies.sampler.length; i++)
      PlanetSpecies.make(seed, i + 1, PlanetSpecies.sampler[i]),
  ];

  static List<int> species = const [
    42, // Oso de escarcha
    65, // Hipopótamo de loto
    63, // Guardián del juncal
    112, // Elefante blanco
    46, // Jaguar de jade
    68, // Caballo alado
    102, // Tortuga gigante
    82, // Selkie
    108, // Mangosta de cobre
    86, // Nutria del arroyo
    52, // Mono del alba (bípeda)
    13, // Colafarol
  ];

  double _clock = 0, _at = 0;
  int _phase = 0, _i = 0;
  vm.Vector3? _eye, _look, _spot, _dir;
  void Function(double dt)? _hook;
  String? _key;

  bool tick(double dt) {
    if (_phase == 9) return false;
    final cc = CreatureController.live;
    if (cc == null) return true;
    final game = cc.game;
    if (!game.loadTimes.containsKey('shaders')) return true;
    _clock += dt;
    if (_hook == null || !identical(game.onBuildFrame, _hook)) {
      final previous = game.onBuildFrame;
      _hook = (dt) {
        previous?.call(dt);
        if (_eye != null) {
          game.followOverride(_eye, (_look! - _eye!)..normalize(), 1);
        }
      };
      game.onBuildFrame = _hook;
    }
    final w = game.flightWorld;
    final r = game.localState.rider;
    switch (_phase) {
      case 0:
        if (_clock < 12) return true;
        if (game.localState.mounted) return true;
        if (game.firstPersonAmount > 0.01) {
          game.zoom(40);
          return true;
        }
        final flat = _flatSpot(w, r.position);
        if (flat == null) {
          _log('Sin llano a < 600 u.');
          _write('estado.txt', 'fin');
          return false;
        }
        _spot = flat.$1;
        _dir = flat.$2;
        _phase = planetSeeds.isEmpty ? 1 : 20;
        _at = _clock;
      case 1:
        final s =
            _defs?[_i] ??
            codexSpecies.firstWhere((x) => x.number == species[_i]);
        // Las acuáticas, en el agua (§6): el viajero en la orilla.
        _wetNow = _wetOf(s) ? (_shoreFound ??= _shore(w, _spot!)) : null;
        _standFor(w, r);
        if (_clock - _at < 1) return true;
        final wet = _wetNow;
        if (wet != null) {
          final up = wet.$2.normalized();
          final depth = w.surfaceRadius(up) - w.floorRadius(up);
          // Casi a flor de agua: el lomo asoma y se ve desde la orilla.
          final sink = math.min(depth * 0.3, 0.15 * s.maxSize);
          _key = cc.debugSpawnWild(
            s,
            up * (w.surfaceRadius(up) - sink),
            seed: 900 + _i,
            heading: _dir,
          );
        } else {
          final up = _spot!.normalized();
          _key = cc.debugSpawnWild(
            s,
            up * w.surfaceRadius(up),
            seed: 900 + _i,
          );
        }
        // De pie y quieta, mirando adelante: así se juzga la silueta
        // (`fauna_por_planeta.md` §6).
        final leg = cc.debugBody(_key!)?.genome.legLength ?? 0;
        cc.debugHold(_key!, walk: trot ? leg * 1.3 : 0);
        _phase = 2;
        _at = _clock;
      case 2:
        _standFor(w, r);
        final b = cc.debugBody(_key!);
        if (b == null) {
          _log('$_i: se fue.');
          _next(cc);
          return true;
        }
        final view = trot || _clock - _at < 3.2 ? 0 : 1;
        _frame(b, view);
        final s = b.genome.species;
        final name = _defs != null
            ? 'p${_i ~/ PlanetSpecies.sampler.length + 1}_${s.number}_${_slug(s.name)}'
            : '${s.number.toString().padLeft(3, '0')}_${_slug(s.name)}';
        if (trot) {
          final t = _clock - _at - 2.0;
          final k = (t / trotEvery).floor();
          if (t >= 0 && k < 4) _shot('${name}_trote_${k + 1}');
          if (t < 4 * trotEvery + 0.3) return true;
          _next(cc);
          return true;
        }
        if (_clock - _at > 2.4 && view == 0) _shot('${name}_lado');
        if (_clock - _at > 5.0 && _clock - _at < 5.6) {
          _shot('${name}_tres_cuartos');
        }
        // Las aladas, también con las alas abiertas de planear (§6).
        if (s.wings && s.plan != BodyPlan.manta) {
          if (_clock - _at > 5.6) b.gliding = true;
          if (_clock - _at > 7.4) _shot('${name}_alas_abiertas');
          if (_clock - _at < 8.0) return true;
          b.gliding = false;
        }
        if (_clock - _at < 5.6) return true;
        _measure(b);
        _next(cc);
      case 20:
        // La fila de un planeta (§6): de lado, todas mirando igual.
        final seed = planetSeeds[_seedI];
        final defs = generated(seed).where((d) => !_wetOf(d)).toList();
        final up = _spot!.normalized();
        final side = up.cross(_dir!)..normalize();
        // El viajero lejos, al fondo de la fila.
        _stand(w, r, _spot! + _dir! * 45, _dir!);
        final reach = [
          for (final d in defs)
            d.maxSize * (d.bodyLength + 0.6 * d.tailLength) + 0.6,
        ];
        _rowLength = reach.fold(0.0, (a, b) => a + b);
        var x = -_rowLength / 2;
        _row.clear();
        for (var i = 0; i < defs.length; i++) {
          x += reach[i] / 2;
          final p = (_spot! + _dir! * x + side * 0.0).normalized();
          final key = cc.debugSpawnWild(
            defs[i],
            p * w.surfaceRadius(p),
            seed: 1000 + _seedI * 20 + i,
            heading: _dir,
          );
          cc.debugHold(key);
          _row.add(key);
          x += reach[i] / 2;
          _log(
            'Planeta $seed · ${defs[i].name} — ${defs[i].mythIdea} '
            '(${defs[i].plan.name}, pata ${defs[i].legLength.toStringAsFixed(2)}, '
            'tamaño ${defs[i].maxSize.toStringAsFixed(2)})',
          );
        }
        _phase = 21;
        _at = _clock;
      case 21:
        final seed = planetSeeds[_seedI];
        _stand(w, r, _spot! + _dir! * 45, _dir!);
        final up = _spot!.normalized();
        final side = up.cross(_dir!)..normalize();
        final t = _clock - _at;
        // Toda la fila y luego cada mitad, más cerca.
        final part = t < 4 ? 0 : (t < 6.5 ? 1 : 2);
        final span = part == 0 ? _rowLength : _rowLength / 2;
        final c = _spot! +
            _dir! * (part == 0 ? 0 : (part == 1 ? -1 : 1) * _rowLength / 4);
        final d = 1.5 + span * 0.62;
        _eye = c + side * d + up * (0.6 + span * 0.08);
        _look = c + up * 0.45;
        if (t > 3.3 && part == 0) _shot('planeta${_seedI + 1}_${seed}_fila');
        if (t > 5.8 && part == 1) _shot('planeta${_seedI + 1}_${seed}_mitad1');
        if (t > 8.3) _shot('planeta${_seedI + 1}_${seed}_mitad2');
        if (t < 8.9) return true;
        for (final k in _row) {
          cc.debugRemoveWild(k);
        }
        _row.clear();
        _seedI++;
        if (_seedI < planetSeeds.length) {
          _phase = 20;
        } else {
          _defs = [for (final s in planetSeeds) ...generated(s)];
          _i = 0;
          _phase = 1;
        }
        _at = _clock;
      case 5:
        // Cuáles se montan (§19.4): una montable a 2,5 u del viajero, con
        // sus corazones y la línea de debajo; luego el Códice.
        _stand(w, r, _spot!, _dir!);
        if (_key == null) {
          final s = codexSpecies.firstWhere((x) => x.number == 87);
          final at = (_spot! + _dir! * 2.5).normalized();
          _key = cc.debugSpawnWild(s, at * w.surfaceRadius(at), seed: 950);
          cc.debugSetTrust(_key!, 30);
        }
        final b = cc.debugBody(_key!);
        if (b != null) {
          final up = _spot!.normalized();
          final side = up.cross(_dir!)..normalize();
          _eye = _spot! + up * 1.6 - _dir! * 2.2 + side * 1.2;
          _look = b.center + up * 0.5;
        }
        if (_clock - _at > 3) _shot('zz_se_monta_corazones');
        if (_clock - _at < 3.5) return true;
        cc.toggleCodex();
        _phase = 6;
        _at = _clock;
      case 6:
        if (_clock - _at > 1.2) _shot('zz_codice');
        if (_clock - _at < 2) return true;
        cc.toggleCodex();
        _log('Fin.');
        _write('estado.txt', 'fin');
        _phase = 9;
    }
    return true;
  }

  /// La de ahora va en el agua: (orilla, agua).
  (vm.Vector3, vm.Vector3)? _wetNow, _shoreFound;

  static bool _wetOf(SpeciesDef s) =>
      s.aquatic || s.mount == MountKind.water;

  void _standFor(FlightWorld w, FlightState r) {
    final wet = _wetNow;
    if (wet == null) {
      _stand(w, r, _spot! - _dir! * 25, _dir!);
    } else {
      _stand(w, r, wet.$1, wet.$2 - wet.$1);
    }
  }

  /// Una orilla cerca de [from]: tierra con agua honda (≥ 2,5 u) a 12 u.
  (vm.Vector3, vm.Vector3)? _shore(FlightWorld w, vm.Vector3 from) {
    final up0 = from.normalized();
    final t0 = _tangent(up0), b0 = up0.cross(t0)..normalize();
    for (var rad = 0.0; rad < 1500; rad += 12) {
      final n = math.max(1, (2 * math.pi * rad / 12).ceil());
      for (var k = 0; k < n; k++) {
        final a = 2 * math.pi * k / n;
        final p = from + t0 * (rad * math.cos(a)) + b0 * (rad * math.sin(a));
        final up = p.normalized();
        if (w.isWater(up)) continue;
        final t = _tangent(up), b = up.cross(t)..normalize();
        final land = up * w.surfaceRadius(up);
        for (var j = 0; j < 8; j++) {
          final c = 2 * math.pi * j / 8;
          final q = (land + (t * math.cos(c) + b * math.sin(c)) * 12)
              .normalized();
          if (!w.isWater(q)) continue;
          if (w.surfaceRadius(q) - w.floorRadius(q) < 2.5) continue;
          return (land, q * w.surfaceRadius(q));
        }
      }
    }
    return null;
  }

  void _next(CreatureController cc) {
    if (_key != null) cc.debugRemoveWild(_key!);
    _key = null;
    _i++;
    if (_i >= _count) {
      if (trot || _defs != null) {
        _write('estado.txt', 'fin');
        _phase = 9;
        return;
      }
      _phase = 5;
      _at = _clock;
      return;
    }
    _phase = 1;
    _at = _clock;
  }

  void _measure(CreatureBody b) {
    final g = b.genome;
    final radii = b.spine.radii;
    var big = 0.0;
    for (final x in radii) {
      big = math.max(big, x);
    }
    final w = g.legRadius;
    _log(
      '${g.species.name} (#${g.species.number}): tamaño '
      '${g.size.toStringAsFixed(2)}, pata ${g.legLength.toStringAsFixed(2)} '
      'u, grosor ${w.toStringAsFixed(3)} u, torso ${big.toStringAsFixed(2)} '
      'u (pata/torso ${(g.legLength / big).toStringAsFixed(2)}, '
      'grosor/torso ${(w / big).toStringAsFixed(2)}).',
    );
  }

  /// Cámara de lado (0) o de tres cuartos por delante (1), a una
  /// distancia según el largo del cuerpo.
  void _frame(CreatureBody b, int view) {
    final c = b.center;
    final up = c.normalized();
    var fwd = b.forward - up * b.forward.dot(up);
    if (fwd.length2 < 1e-8) fwd = _dir!.clone();
    fwd.normalize();
    final side = up.cross(fwd)..normalize();
    final g = b.genome;
    final reach = math.max(
      g.spineLength + g.tailLength * 0.5,
      g.legLength * 2.2,
    );
    final d = 1.2 + 1.5 * reach;
    final h = g.legLength * 0.7;
    final toEye = view == 0 ? side : (side + fwd * 1.1)
      ..normalize();
    // De lado, a la altura del lomo (para juzgar la silueta, §6).
    _eye = c + toEye * d + up * (view == 0 ? h * 0.6 : h + 0.15 * d);
    _look = c + up * (h * 0.1);
    // En el agua, la cámara siempre arriba de la superficie, mirando
    // hacia abajo al lomo que asoma.
    if (_wetNow != null) {
      _eye = c + toEye * d + up * (0.6 + 0.45 * d);
    }
  }

  void _stand(FlightWorld w, FlightState r, vm.Vector3 at, vm.Vector3 dir) {
    final up = at.normalized();
    final f = dir - up * dir.dot(up);
    r
      ..position = up * (w.surfaceRadius(up) + 0.3)
      ..forward = f.normalized()
      ..speed = 0
      ..mode = MotionMode.grounded
      ..inWater = false;
  }

  /// Un llano cerca de [from]: 14 u sin agua y con la tierra a ±0,3 u.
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
          for (var x = -26.0; x <= 14 && worst <= 0.35; x += 2) {
            for (final y in [-8.0, 0.0, 8.0]) {
              final q = (up * h0 + dir * x + side * y).normalized();
              worst = w.isWater(q)
                  ? 99
                  : math.max(worst, (w.surfaceRadius(q) - h0).abs());
            }
          }
          if (worst <= 0.35) return (up * h0, dir);
        }
      }
    }
    return null;
  }

  static vm.Vector3 _tangent(vm.Vector3 up) =>
      up.cross(up.y.abs() < 0.9 ? vm.Vector3(0, 1, 0) : vm.Vector3(1, 0, 0))
        ..normalize();

  static String _slug(String name) => name
      .toLowerCase()
      .replaceAll(RegExp('[áà]'), 'a')
      .replaceAll(RegExp('[éè]'), 'e')
      .replaceAll(RegExp('[íì]'), 'i')
      .replaceAll(RegExp('[óò]'), 'o')
      .replaceAll(RegExp('[úù]'), 'u')
      .replaceAll('ñ', 'n')
      .replaceAll(RegExp('[^a-z0-9]+'), '_');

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
