import 'dart:math' as math;

import 'package:vector_math/vector_math.dart' as vm;

/// Un jugador en el radar (`coop.md` §6.1).
typedef RadarBlip = ({
  int id,
  String name,

  /// -1..1: derecha (+x) y adelante (+y) respecto a la cámara, con el
  /// borde del radar en 1.
  double x,
  double y,

  /// Más lejos que el alcance: va pegado al borde.
  bool edge,

  /// Distancia sobre la superficie, en unidades del mundo.
  double distance,

  /// +1 bastante más arriba, -1 bastante más abajo, 0 parecido.
  int height,
});

abstract final class Radar {
  /// Unidades del mundo que caben del centro al borde.
  static const range = 600.0;

  /// Diferencia de altura que ya marca ▲ / ▼.
  static const heightStep = 15.0;

  /// 1 u ≈ 8,5 m (el viajero mide 0,2 u ≈ 1,7 m).
  static const metersPerUnit = 8.5;

  /// Coloca a [others] alrededor de [me] (planeta centrado en el origen),
  /// con [heading] hacia arriba del radar.
  static List<RadarBlip> blips({
    required vm.Vector3 me,
    required vm.Vector3 heading,
    required List<({int id, String name, vm.Vector3 at})> others,
  }) {
    final r = me.length;
    if (r < 1e-6) return const [];
    final up = me / r;
    var forward = heading - up * heading.dot(up);
    if (forward.length2 < 1e-9) {
      // Mirando justo arriba o abajo: cualquier dirección tangente.
      forward = up.cross(vm.Vector3(0, 1, 0));
      if (forward.length2 < 1e-9) forward = up.cross(vm.Vector3(1, 0, 0));
    }
    forward.normalize();
    // Igual que la cámara (`FollowCamera.project`): derecha = arriba × adelante.
    final right = up.cross(forward);
    final out = <RadarBlip>[];
    for (final o in others) {
      final q = o.at;
      final ql = q.length;
      if (ql < 1e-6) continue;
      final angle = math.acos((up.dot(q / ql)).clamp(-1.0, 1.0));
      final distance = angle * r;
      final d = q - me;
      var t = d - up * d.dot(up);
      double x = 0, y = 0;
      if (t.length2 > 1e-12) {
        t = t.normalized();
        final scale = math.min(distance / range, 1.0);
        x = t.dot(right) * scale;
        y = t.dot(forward) * scale;
      }
      final dh = ql - r;
      out.add((
        id: o.id,
        name: o.name,
        x: x,
        y: y,
        edge: distance > range,
        distance: distance,
        height: dh > heightStep ? 1 : (dh < -heightStep ? -1 : 0),
      ));
    }
    return out;
  }

  /// «120 m», «3,4 km».
  static String formatDistance(double units) {
    final m = units * metersPerUnit;
    if (m < 1000) return '${(m / 10).round() * 10} m';
    final km = m / 1000;
    final s = km < 10 ? km.toStringAsFixed(1) : km.toStringAsFixed(0);
    return '${s.replaceAll('.', ',')} km';
  }
}
