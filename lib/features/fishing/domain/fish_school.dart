import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

import 'fish_catalog.dart';

/// Un pez de un cardumen (`pesca_y_cocina.md` §5.1).
class SchoolFish {
  SchoolFish(this.id, this.position, this.velocity);
  final int id;
  final Vector3 position, velocity;

  /// Reloj propio de la ondulación.
  double phase = 0;

  /// Aparecer o irse (0–1).
  double fade = 0;
}

/// Un cardumen: peces de una especie alrededor de su casa, con boids
/// simples (separación, alineación, cohesión, volver a casa y huir del
/// nadador rápido). Sin física del mundo: se mantiene entre el fondo y la
/// superficie que le dice quien lo mueve.
class FishSchool {
  FishSchool({
    required this.def,
    required this.home,
    required this.fish,
    required this.length,
  });

  final FishDef def;

  /// Casa (en el agua, a media hondura).
  final Vector3 home;
  final List<SchoolFish> fish;

  /// Largo de cada pez (u).
  final double length;

  static const homeRadius = 4.0;
  static const cruise = 0.6, fleeSpeed = 3.0;
  static const scareDist = 1.5, scareSpeed = 2.5;

  /// Hondura donde nadan: entre [floor] y [surface] (radios).
  double floor = 0, surface = 0;

  /// Se dispersó (el nadador fue rápido cerca): segundos que quedan.
  double scared = 0;

  final Vector3 _sep = Vector3.zero(),
      _ali = Vector3.zero(),
      _coh = Vector3.zero(),
      _acc = Vector3.zero(),
      _tmp = Vector3.zero();

  /// Un paso de [dt] con el nadador en [swimmer] yendo a [swimmerSpeed].
  void step(double dt, Vector3 swimmer, double swimmerSpeed) {
    if (scared > 0) scared -= dt;
    final n = fish.length;
    for (var i = 0; i < n; i++) {
      final f = fish[i];
      f.fade = math.min(1, f.fade + dt / 0.8);
      _sep.setZero();
      _ali.setZero();
      _coh.setZero();
      var near = 0;
      for (var j = 0; j < n; j++) {
        if (i == j) continue;
        final o = fish[j];
        final d2 = f.position.distanceToSquared(o.position);
        if (d2 > 1.0) continue;
        near++;
        _ali.add(o.velocity);
        _coh.add(o.position);
        if (d2 < length * length * 9 && d2 > 1e-12) {
          _tmp
            ..setFrom(f.position)
            ..sub(o.position)
            ..scale(1 / d2);
          _sep.add(_tmp);
        }
      }
      _acc.setZero();
      if (near > 0) {
        _ali.scale(1 / near);
        _acc.addScaled(_ali..sub(f.velocity), 0.8);
        _coh.scale(1 / near);
        _acc.addScaled(_coh..sub(f.position), 0.6);
        _acc.addScaled(_sep, length * 0.6);
      }
      // Volver a casa (más fuerte cuanto más lejos).
      _tmp
        ..setFrom(home)
        ..sub(f.position);
      final dHome = _tmp.length;
      if (dHome > 1e-6) {
        _acc.addScaled(_tmp, 0.15 + math.max(0, dHome - homeRadius) * 0.8);
      }
      // Huir del nadador rápido.
      _tmp
        ..setFrom(f.position)
        ..sub(swimmer);
      final dSw = _tmp.length;
      final fast = swimmerSpeed > scareSpeed;
      if (dSw < scareDist && fast) scared = 3;
      if (dSw < (scared > 0 ? scareDist * 2.5 : scareDist * 0.4) &&
          dSw > 1e-6) {
        _acc.addScaled(_tmp, 6 / dSw);
      }
      // Entre el fondo y la superficie.
      final r = f.position.length;
      if (r > 0) {
        _tmp
          ..setFrom(f.position)
          ..scale(1 / r);
        if (r < floor + length * 2) _acc.addScaled(_tmp, 3);
        if (r > surface - length * 2) _acc.addScaled(_tmp, -3);
      }
      f.velocity.addScaled(_acc, dt);
      final top = scared > 0 ? fleeSpeed : cruise;
      final sp = f.velocity.length;
      if (sp > top) f.velocity.scale(top / sp);
      if (sp < cruise * 0.3 && sp > 1e-9) f.velocity.scale(cruise * 0.3 / sp);
      f.position.addScaled(f.velocity, dt);
      if (!(f.position.x.isFinite &&
          f.position.y.isFinite &&
          f.position.z.isFinite &&
          f.velocity.x.isFinite &&
          f.velocity.y.isFinite &&
          f.velocity.z.isFinite)) {
        // Red de seguridad: nunca dejar un pez sin número.
        f.position.setFrom(home);
        f.velocity.setZero();
      }
      f.phase += dt * (1 + f.velocity.length * 2);
    }
  }

  /// El pez más cercano a [p] a ≤ [reach] u, si el nadador va despacio y
  /// el cardumen no está disperso (§5.2).
  SchoolFish? grabbable(Vector3 p, double swimmerSpeed, {double reach = 0.3}) {
    if (swimmerSpeed > scareSpeed || scared > 0) return null;
    SchoolFish? best;
    var bd = reach * reach;
    for (final f in fish) {
      final d = f.position.distanceToSquared(p);
      if (d <= bd) {
        bd = d;
        best = f;
      }
    }
    return best;
  }

  /// Alcance de la mano buceando (`pesca_y_cocina.md` §5.2): radio
  /// alrededor de un punto [handAhead] delante de los ojos y el cono de
  /// la mirada (coseno de 50°).
  static const handReach = 0.5, handAhead = 0.25;
  static final double handCone = math.cos(50 * math.pi / 180);

  /// El pez a mano: el más cercano a ≤ [handReach] del punto [handAhead]
  /// delante de [eye] en la dirección [look] (unitaria), dentro del cono
  /// de la mirada y ya visible (fundido ≥ 0,5). Null si no hay o si el
  /// cardumen está disperso. No mira la rapidez: eso lo decide quien
  /// agarra (§5.2).
  SchoolFish? inReach(Vector3 eye, Vector3 look) {
    if (scared > 0) return null;
    final hand = eye + look * handAhead;
    SchoolFish? best;
    var bd = handReach * handReach;
    for (final f in fish) {
      if (f.fade < 0.5) continue;
      final d = f.position.distanceToSquared(hand);
      if (d > bd) continue;
      _tmp
        ..setFrom(f.position)
        ..sub(eye);
      final len = _tmp.length;
      if (len > 1e-6 && _tmp.dot(look) / len < handCone) continue;
      bd = d;
      best = f;
    }
    return best;
  }

  /// Largo de un pez en u (a 1,5× de lo real, para que se vea).
  static double lengthOf(int cm) => cm * 0.0018;
}
