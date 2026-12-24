import 'dart:async';
import 'dart:io';
import 'dart:math' as math;

import 'package:vector_math/vector_math.dart' as vm;

import '../../creatures/presentation/creature_controller.dart';
import '../../flight/domain/flight_state.dart';
import '../../flight/presentation/follow_camera.dart';
import '../../resources/data/scenery_tree_source.dart';
import '../../resources/domain/resource_nodes.dart';
import '../../scenery/data/plant_generator.dart';
import '../../world/presentation/world_game.dart';
import 'camp_controller.dart';

/// `--foto-bosque <carpeta>` (`scenery_v2.md` §24): con `--prueba`, saca
/// un bosque de pinos (de lejos y un pino de cerca), arbustos de cerca,
/// rocas y un árbol de hoja con viento fuerte (dos cuadros a 0,6 s: el
/// pie del tronco no debe moverse entre uno y otro). Cada vista se
/// anuncia en `estado.txt` (un script saca la captura) y lo encontrado y
/// desde dónde se sacó cada foto va a `medidas.txt`.
class BosquePhoto {
  BosquePhoto._();

  /// Carpeta de las fotos (null: apagado). La pone `main.dart`.
  static String? dir;

  /// `--roble` (§26.5): en vez de pinos, arbustos y rocas, un roble a
  /// 20/30/60/90/120 u (los fundidos de nivel), uno de cerca y un claro
  /// con robles de día.
  static bool oaks = false;

  /// `--pino` (o `--especie birch`) con `--roble`: la misma secuencia,
  /// sobre otra especie.
  static PlantKind species = PlantKind.oak;

  /// `--distancias 6,10,14`: las distancias de la secuencia (u).
  static List<double> steps = const [20, 30, 60, 90, 120];

  /// Prefijo de las fotos de la secuencia.
  static String get _tag => switch (species) {
        PlantKind.pine => 'pino',
        PlantKind.oak => 'roble',
        final k => k.name,
      };

  static BosquePhoto? _run;

  static void start() {
    if (dir == null || _run != null) return;
    final run = _run = BosquePhoto._();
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
  void Function(double)? _hook;
  vm.Vector3? _eye, _look;
  SceneryTreeSource? _trees;
  ResourceNode? _pine, _bush, _rock, _windy;
  vm.Vector3? _grove;

  /// El rumbo de la secuencia de distancias del roble: uno solo para las
  /// cinco, como quien camina hacia él (antes cada distancia buscaba su
  /// lugar y, tapado por una loma, se quedaba mirando el pasto).
  double? _oakLine;
  String? _lastShot, _framed;
  WorldGame? _game;

  /// Especie de un árbol en los nodos: el pino es 0, el resto índice + 1.
  static int _speciesOf(PlantKind k) => k == PlantKind.pine ? 0 : k.index + 1;

  bool _tick(double dt) {
    final camp = CampController.live;
    if (camp == null) return true;
    final game = _game = camp.game;
    if (!game.loadTimes.containsKey('shaders')) return true;
    _clock += dt;
    // Otro sistema puede cambiar el gancho al arrancar: se vuelve a poner.
    if (_hook == null || !identical(game.onBuildFrame, _hook)) {
      final previous = game.onBuildFrame;
      _hook = (dt) {
        previous?.call(dt);
        final eye = _eye;
        if (eye != null) {
          game.followOverride(eye, (_look! - eye)..normalize(), 1);
        }
      };
      game.onBuildFrame = _hook;
    }
    // El aviso de cómo se doma tapaba la foto, y la compañera (que vuela
    // pegada a la cámara) también: se guarda.
    final cc = CreatureController.live;
    cc?.closeTameIntro();
    if (cc != null && cc.party.outIndex != null) cc.toggleCompanion();
    final rider = game.localState.rider;
    final t = _clock - _at;
    switch (_phase) {
      // ── Buscar: pinos juntos, un arbusto, una roca y un árbol de hoja ──
      case 0:
        if (_clock < 14 || game.localState.mounted) return true;
        game.weather?.windBaseOverride = 0.15;
        _trees ??= SceneryTreeSource(game.flightWorld.sampler);
        final reach = math.min(80 + 40 * (_clock - 14), 900.0);
        final here = rider.position;
        final all = _trees!.near(here, reach).toList();
        final pines = [
          for (final n in all)
            if (n.kind == NodeKind.tree &&
                n.species == (oaks ? _speciesOf(species) : 0))
              n,
        ];
        // El pino con más pinos a menos de 14 u: el centro del bosque.
        ResourceNode? best;
        var most = 0;
        for (final p in pines) {
          var k = 0;
          for (final q in pines) {
            if (q.base.distanceToSquared(p.base) < 14 * 14) k++;
          }
          if (k > most ||
              (k == most &&
                  best != null &&
                  p.base.distanceTo(here) < best.base.distanceTo(here))) {
            most = k;
            best = p;
          }
        }
        ResourceNode? nearest(bool Function(ResourceNode) ok) {
          ResourceNode? b;
          for (final n in all) {
            if (!ok(n)) continue;
            if (game.flightWorld.isWater(n.base.normalized())) continue;
            if (b == null ||
                n.base.distanceToSquared(here) <
                    b.base.distanceToSquared(here)) {
              b = n;
            }
          }
          return b;
        }

        // Un arbusto a campo abierto: sin rocas a menos de 6 u.
        final rocks = [for (final n in all) if (n.kind == NodeKind.rock) n];
        bool open(ResourceNode n) => rocks.every((r) =>
            r.base.distanceTo(n.base) > 6 + r.scale);
        final bush = nearest((n) =>
            n.kind == NodeKind.bush &&
            n.species == _speciesOf(PlantKind.roundBush) &&
            open(n));
        final rock = nearest((n) => n.kind == NodeKind.rock && n.scale > 1.0);
        final windy = nearest((n) =>
            n.kind == NodeKind.tree &&
            (n.species == _speciesOf(PlantKind.oak) ||
                n.species == _speciesOf(PlantKind.tallForest)));
        if (oaks) {
          // El roble con más robles cerca (el claro) que tenga lugar para
          // alejarse; con 3 alcanza.
          if ((best == null || most < 3) && _clock < 45) return true;
          _pine = best;
          if (best != null) {
            final c = vm.Vector3.zero();
            var k = 0;
            for (final q in pines) {
              if (q.base.distanceToSquared(best.base) < 14 * 14) {
                c.add(q.base);
                k++;
              }
            }
            _grove = c / k.toDouble();
          }
          _log('Robles: $most juntos; roble '
              '${best == null ? 'ninguno' : '${best.id}, alto ${best.height.toStringAsFixed(1)}'}.');
          _next(10);
          return true;
        }
        if ((best == null || most < 6 || bush == null || rock == null ||
                windy == null) &&
            _clock < 45) {
          return true;
        }
        _pine = best;
        _bush = bush;
        _rock = rock;
        _windy = windy;
        if (best != null) {
          final c = vm.Vector3.zero();
          var k = 0;
          for (final q in pines) {
            if (q.base.distanceToSquared(best.base) < 14 * 14) {
              c.add(q.base);
              k++;
            }
          }
          _grove = c / k.toDouble();
        }
        String at(ResourceNode? n) => n == null
            ? 'ninguno'
            : '${n.id} a ${n.base.distanceTo(here).toStringAsFixed(0)} u, '
                'alto ${n.height.toStringAsFixed(1)}';
        _log('Bosque de pinos: $most pinos juntos; pino ${at(best)}.');
        _log('Arbusto ${at(bush)}. Roca ${at(rock)}, ancho '
            '${rock?.scale.toStringAsFixed(1)}. Árbol de hoja ${at(windy)}.');
        _next(1);
      // ── Pinos ───────────────────────────────────────────────────────
      case 1:
        final p = _pine, g = _grove;
        if (p == null || g == null) {
          _next(2);
          return true;
        }
        final h = p.height;
        if (t < 4) {
          final look = g + p.up * (h * 0.45);
          _frame(game, 'bosque', _spotAt(game, g, p.up, 0, h * 2.6 + 12,
              look: look, lift: h * 0.2, skip: 12) + p.up * (h * 0.2), look);
          if (t > 3.5) _shot('bosque_pinos');
        } else if (t < 8) {
          // Como la referencia (§25): desde abajo de la loma, lejos y con
          // la cámara baja: los pinos contra el cielo y el pasto delante.
          _lomaAngle ??= _downhill(game, g, p.up, h * 3.2 + 14);
          final look = g + p.up * (h * 0.55);
          _frame(game, 'loma', _spotAt(game, g, p.up, _lomaAngle!,
                  h * 3.2 + 14, look: look, lift: 1.2, skip: 12) +
              p.up * 1.2, look);
          if (t > 7.5) _shot('loma_referencia');
        } else if (t < 12) {
          final look = p.base + p.up * (h * 0.5);
          _frame(game, 'pino', _spotAt(game, p.base, p.up, 1.2, h * 1.25,
              look: look, lift: h * 0.15) + p.up * (h * 0.15), look);
          if (t > 11.5) _shot('pino_cerca');
        } else if (t < 16) {
          // Como la foto del dueño (§25): un pino entero, de costado, con
          // la cámara a media altura.
          final look = p.base + p.up * (h * 0.45);
          // Como la referencia: a media altura del pino y de lejos.
          _frame(game, 'pino_ref', _spotAt(game, p.base, p.up, 2.4, h * 2.6,
                  look: look, lift: h * 0.5) + p.up * (h * 0.5), look);
          if (t > 15.5) _shot('pino_referencia');
        } else {
          _next(2);
        }
      // ── Arbustos y rocas ────────────────────────────────────────────
      case 2:
        final b = _bush, r = _rock;
        if (t < 4) {
          if (b == null) {
            _at -= 4;
            return true;
          }
          final hb = math.max(b.height, 0.5);
          final look = b.base + b.up * (hb * 0.4);
          _frame(game, 'arbusto', _spotAt(game, b.base, b.up, 0.6, hb * 1.6 + 0.6,
              look: look, lift: hb * 0.8, bushGap: hb * 1.5) +
              b.up * (hb * 0.8), look);
          if (t > 3.5) _shot('arbustos_cerca');
        } else if (t < 8) {
          if (r == null) {
            _next(3);
            return true;
          }
          final w = r.scale;
          final look = r.base + r.up * (r.height * 0.3);
          _frame(game, 'roca', _spotAt(game, r.base, r.up, 0.3, w * 2.2 + 2,
              look: look, lift: w * 0.6 + 0.4) + r.up * (w * 0.6 + 0.4), look);
          if (t > 7.5) _shot('rocas');
        } else {
          _next(3);
        }
      // ── Viento fuerte: el pie del tronco quieto ─────────────────────
      case 3:
        final w = _windy;
        if (w == null) {
          _next(4);
          return true;
        }
        game.weather?.windBaseOverride = 1.0;
        final h = w.height;
        final look = w.base + w.up * (h * 0.5);
        final eye = _spotAt(game, w.base, w.up, -0.8, h * 1.5,
                look: look, lift: h * 0.3) +
            w.up * (h * 0.3);
        _frame(game, 'viento', eye, look);
        if (t > 6 && t < 6.5) _shot('viento_a');
        if (t > 6.6) _shot('viento_b');
        if (t > 7.5) _next(4);
      // ── Roble (§26.5): distancias, de cerca y el claro ─────────────────
      case 10:
        final o = _pine, g = _grove;
        if (o == null || g == null) {
          _next(4);
          return true;
        }
        final h = o.height;
        // A la altura de los ojos de un caminante, mirando a media copa.
        final steps = BosquePhoto.steps;
        final k = (t / 4).floor();
        // Lo que sigue a las distancias corre desde el fin de ellas.
        final u = t - (steps.length * 4 - 20);
        if (k < steps.length) {
          final dist = steps[k];
          final look = o.base + o.up * (h * 0.5);
          final a = _tangent(o.up), b = o.up.cross(a).normalized();
          vm.Vector3 eyeAt(double turn, double d) =>
              _ground(game, o.base - (a * math.cos(turn) + b * math.sin(turn)) * d) +
              o.up * 1.7;
          _oakLine ??= () {
            var best = 0.0, score = -1;
            for (var j = 0; j < 36; j++) {
              final turn = j * math.pi / 18;
              var s = 0;
              for (final d in steps) {
                final e = eyeAt(turn, d);
                if (game.flightWorld.isWater(e.normalized())) continue;
                // La cámara de primera persona va más baja que el ojo
                // pedido (el jugador se para en el suelo): la loma se
                // mira desde ahí.
                final low = e - o.up * 1.2;
                if (_seen(e, look, o.base, skip: 3) && _overGround(game, low, look)) {
                  s += d < 50 ? 2 : 1; // de cerca pesa más
                }
              }
              if (s > score) {
                score = s;
                best = turn;
              }
            }
            _log('Roble: rumbo ${(best * 180 / math.pi).round()}°, '
                'se ve en $score/8 puntos.');
            return best;
          }();
          // Si la loma tapa desde el ojo de un caminante, el ojo sube lo
          // justo para verlo (de lejos lo que importa es el cambio de
          // detalle, no la altura).
          var eye = eyeAt(_oakLine!, dist);
          var lift = 0.0;
          for (final extra in const [0.0, 2.0, 4.0, 7.0, 11.0, 16.0, 24.0]) {
            lift = extra;
            if (_overGround(game, eye + o.up * extra, look)) break;
          }
          eye += o.up * lift;
          _frame(game, 'roble_$k', eye, look);
          if (t - k * 4 > 3.5) {
            final cam = game.cameraPosition;
            if (t - k * 4 < 3.55) {
              _log('${_tag}_${dist.round()}u: cámara a '
                  '${cam.distanceTo(o.base).toStringAsFixed(1)} u, '
                  '${(cam.length - game.flightWorld.surfaceRadius(cam.normalized())).toStringAsFixed(2)} '
                  'sobre el suelo (subido $lift).');
            }
            _shot('${_tag}_${dist.round()}u');
          }
        } else if (u < 24) {
          final look = o.base + o.up * (h * 0.55);
          _frame(game, 'roble_cerca', _spotAt(game, o.base, o.up, 0.4, h * 1.3,
                  look: look, lift: 1.7, skip: 3) + o.up * 1.7, look);
          if (u > 23.5) _shot('${_tag}_cerca');
        } else if (u < 28) {
          final look = g + o.up * (h * 0.4);
          _frame(game, 'claro', _spotAt(game, g, o.up, 1.6, 34,
                  look: look, lift: 1.7, skip: 10) + o.up * 1.7, look);
          if (u > 27.5) _shot('claro_robles');
        } else if (u < 32) {
          // A ~12 u con el sol de costado (§26.5: el volumen de la copa).
          final up = o.up;
          final sun = game.sunDirection;
          final s = (sun - up * sun.dot(up))..normalize();
          final off = up.cross(s)..normalize();
          final a = _tangent(up), b = up.cross(a).normalized();
          final ang = math.atan2(-off.dot(b), -off.dot(a));
          final look = o.base + up * (h * 0.55);
          _frame(game, 'roble_12', _spotAt(game, o.base, up, ang, 12,
                  look: look, lift: 1.7, skip: 3) + up * 1.7, look);
          if (u > 31.5) _shot('${_tag}_12u_sol_costado');
        } else if (u < 52) {
          // Giro a 12 u (`vegetacion_matematica.md` §3.9, el criterio del
          // dueño: «giras el árbol y se ve como el culo»): 0, 45, 90, 135 y
          // 180° desde el lado del sol de costado, 4 s cada uno.
          final g = ((u - 32) / 4).floor().clamp(0, 4);
          final up = o.up;
          final sun = game.sunDirection;
          final sv = (sun - up * sun.dot(up))..normalize();
          final off = up.cross(sv)..normalize();
          final a = _tangent(up), bb = up.cross(a).normalized();
          final ang = math.atan2(-off.dot(bb), -off.dot(a)) + g * math.pi / 4;
          final look = o.base + up * (h * 0.55);
          final eye = _ground(game, o.base - (a * math.cos(ang) + bb * math.sin(ang)) * 12) +
              up * 1.7;
          _frame(game, 'giro_$g', eye, look);
          if (u - 32 - g * 4 > 3.5) _shot('${_tag}_giro_${g * 45}');
        } else {
          _next(4);
        }
      case 4:
        game.weather?.windBaseOverride = null;
        _eye = _look = null;
        game.followOverride(null, null, 0);
        _write('estado.txt', 'fin');
        return false;
    }
    return true;
  }

  /// Una vista: la primera vez para al viajero bajo [eye] (así el pasto
  /// y lo chico se arman alrededor de la cámara), fija la cámara y gira
  /// la vista de 1.ª persona hacia [look].
  void _frame(WorldGame game, String name, vm.Vector3 eye, vm.Vector3 look) {
    // Nunca mirar hacia arriba: con la cámara inclinada las verticales se
    // abren hacia los bordes (un pino del costado parecía torcido 30°).
    // Si [look] está más alto que el ojo, el ojo sube a su altura y la
    // vista queda horizontal. Mirar hacia abajo (desde una loma) queda.
    // Al subir, el ojo no puede quedar dentro de una copa (la toma del
    // bosque quedó dentro de un pino): se prueba de a cuartos hacia abajo
    // y, si nada sirve, el ojo queda donde estaba (mirando hacia arriba).
    final up = eye.normalized();
    final rise = (look - eye).dot(up);
    // (Lo que tapa la línea ya lo miró [_spotAt] desde esta misma altura.)
    if (rise > 0) {
      for (final f in const [1.0, 0.75, 0.5, 0.25, 0.0]) {
        final e = eye + up * (rise * f);
        if (f == 0 || !_inCrown(e)) {
          eye = e;
          break;
        }
      }
    }
    if (_framed != name) {
      _framed = name;
      _put(game, eye);
    }
    _eye = eye;
    _look = look;
    _aimAt(game, look);
  }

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

  /// Un lugar en el suelo a [dist] u de [at], girado [angle], libre de
  /// agua y de troncos (prueba vueltas de 30° si no).
  /// [look] y [lift]: además, que nada tape la vista desde [lift] u
  /// sobre el lugar hasta [look].
  vm.Vector3 _spotAt(WorldGame game, vm.Vector3 at, vm.Vector3 up,
      double angle, double dist,
      {vm.Vector3? look, double lift = 0, double skip = 1.5, double bushGap = 2.5}) {
    final a = _tangent(up), b = up.cross(a).normalized();
    // Más lejos si de cerca no hay lugar (un bosque cerrado); si nada
    // sirve, el lugar con más aire alrededor.
    vm.Vector3? roomy;
    var room = -1.0;
    // En un bosque cerrado, más lejos todavía antes de rendirse.
    for (final far in const [1.0, 1.35, 1.8, 2.5, 3.5]) {
      for (var k = 0; k < 12; k++) {
        final turn = angle + (k.isEven ? 1 : -1) * ((k + 1) ~/ 2) * math.pi / 6;
        final p = at - (a * math.cos(turn) + b * math.sin(turn)) * (dist * far);
        final free = _room(p);
        if (free > room && !game.flightWorld.isWater(p.normalized()) &&
            !_inCrown(_ground(game, p) + up * math.max(lift, 1.7))) {
          room = free;
          roomy = p;
        }
        if (!_clear(game, p, bushGap: bushGap)) continue;
        final g = _ground(game, p);
        if (look == null) return g;
        // Desde donde va a quedar el ojo: [_frame] lo sube hasta la altura
        // de [look] (vista horizontal).
        var e = g + up * lift;
        final rise = (look - e).dot(up);
        if (rise > 0) e += up * rise;
        if (!_inCrown(e) && _seen(e, look, at, skip: skip)) return g;
      }
    }
    return _ground(game, roomy ??
        at - (a * math.cos(angle) + b * math.sin(angle)) * dist);
  }

  double? _lomaAngle;

  /// El giro (de 12) en el que el suelo a [dist] de [at] queda más bajo.
  double _downhill(WorldGame game, vm.Vector3 at, vm.Vector3 up, double dist) {
    final a = _tangent(up), b = up.cross(a).normalized();
    var best = 0.0, low = double.infinity;
    for (var k = 0; k < 12; k++) {
      final turn = k * math.pi / 6;
      final p = at - (a * math.cos(turn) + b * math.sin(turn)) * dist;
      if (game.flightWorld.isWater(p.normalized())) continue;
      final hgt = _ground(game, p).length;
      if (hgt < low) {
        low = hgt;
        best = turn;
      }
    }
    return best;
  }

  /// Distancia al tronco o arbusto más cercano (hasta 8 u).
  double _room(vm.Vector3 p) {
    var best = 8.0;
    for (final n in _trees?.near(p, 8) ?? const <ResourceNode>[]) {
      if (n.kind != NodeKind.tree && n.kind != NodeKind.bush) continue;
      best = math.min(best, n.base.distanceTo(p));
    }
    return best;
  }

  bool _clear(WorldGame game, vm.Vector3 p, {double bushGap = 2.5}) {
    if (game.flightWorld.isWater(p.normalized())) return false;
    for (final n in _trees?.near(p, 6) ?? const <ResourceNode>[]) {
      // Ni pegado a un tronco ni bajo una copa (~3 u de radio).
      // La falda baja del pino WW llega a 0,4·H del eje (§3.15).
      if (n.kind == NodeKind.tree &&
          n.base.distanceTo(p) < math.max(4.5, n.height * 0.45)) {
        return false;
      }
      if (n.kind == NodeKind.bush && n.base.distanceTo(p) < bushGap) {
        return false;
      }
      if (n.kind == NodeKind.rock && n.base.distanceTo(p) < n.scale + 0.8) {
        return false;
      }
    }
    return true;
  }

  /// Que ninguna roca ni tronco quede entre [eye] y [look] (salvo lo que
  /// está a menos de 1,5 u de [target]: lo fotografiado).
  bool _seen(vm.Vector3 eye, vm.Vector3 look, vm.Vector3 target,
      {double skip = 1.5}) {
    final seg = look - eye;
    final len = seg.length;
    if (len < 1e-3) return true;
    final dir = seg / len;
    double gap(vm.Vector3 q) {
      final s = (q - eye).dot(dir).clamp(0.0, len);
      return (eye + dir * s).distanceTo(q);
    }

    final mid = (eye + look) * 0.5;
    for (final n in _trees?.near(mid, len * 0.5 + 6) ?? const <ResourceNode>[]) {
      if (n.base.distanceTo(target) < skip) continue;
      if (n.kind == NodeKind.rock &&
          gap(n.base + n.up * (n.height * 0.4)) < n.scale * 0.9 + 0.2) {
        return false;
      }
      if (n.kind == NodeKind.bush &&
          gap(n.base + n.up * (n.height * 0.5)) < n.height * 0.7 + 0.2) {
        return false;
      }
      if (n.kind == NodeKind.tree &&
          (gap(n.base + n.up * math.min(n.height * 0.25, 2.0)) <
                  n.trunkRadius + 0.5 ||
              // La copa (pinos ~2 u de radio, hoja ancha ~3).
              gap(n.base + n.up * (n.height * 0.55)) < 2.4)) {
        return false;
      }
    }
    return true;
  }

  /// Si [p] queda dentro de la copa de un árbol (a menos de 0,42·H —
  /// mínimo 3 u — de su eje y entre su pie y su punta).
  bool _inCrown(vm.Vector3 p) {
    for (final n in _trees?.near(p, 8) ?? const <ResourceNode>[]) {
      if (n.kind != NodeKind.tree) continue;
      final d = p - n.base;
      final h = d.dot(n.up);
      if (h < 0 || h > n.height) continue;
      if ((d - n.up * h).length < math.max(3.0, n.height * 0.42)) return true;
    }
    return false;
  }

  /// Que el suelo no tape la línea de [eye] a [look] (una loma).
  static bool _overGround(WorldGame game, vm.Vector3 eye, vm.Vector3 look) {
    for (var i = 1; i < 24; i++) {
      final q = eye + (look - eye) * (i / 24);
      final d = q.normalized();
      // 1,5 u de aire: de lejos el terreno se dibuja más grueso (sus
      // facetas quedan más altas que el suelo exacto) y una línea al ras
      // quedaba tapada.
      if (q.length < game.flightWorld.surfaceRadius(d) + 1.5) return false;
    }
    return true;
  }

  static vm.Vector3 _ground(WorldGame game, vm.Vector3 p) {
    final d = p.normalized();
    return d * game.flightWorld.surfaceRadius(d);
  }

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

  void _next(int phase) {
    _phase = phase;
    _at = _clock;
  }

  /// Anuncia la captura y anota desde dónde se sacó de verdad.
  void _shot(String name) {
    if (_lastShot == name) return;
    _lastShot = name;
    _write('estado.txt', name);
    final game = _game, look = _look;
    if (game == null || look == null) return;
    final cam = game.cameraPosition;
    final to = (look - cam)..normalize();
    final up = cam.normalized();
    final p = game.lookPitch;
    final ahead = (game.cameraHeading * math.cos(p) - up * math.sin(p))
      ..normalize();
    final off = math.acos(to.dot(ahead).clamp(-1.0, 1.0)) * 180 / math.pi;
    _log('$name: cámara a ${cam.distanceTo(look).toStringAsFixed(1)} u del '
        'objetivo, desvío ${off.toStringAsFixed(0)}°.');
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
