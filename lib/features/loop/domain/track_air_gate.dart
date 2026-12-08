import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

import '../../planet/domain/world_atlas.dart';
import 'shrine_field.dart';

/// El **arco de vuelo** de una pista del atlas (`coop_loop.md` §3.2): un
/// aro dorado parado sobre el sitio `track`. Cruzarlo volando, montado,
/// larga la carrera aérea de esa pista (como el rayo de un santuario).
abstract final class TrackAirGate {
  /// Radio del aro (u): grande, para pasarlo en el ave sin frenar.
  static const radius = 6.0;

  /// Alto del borde de abajo del aro sobre lo más alto del suelo (u).
  static const clearance = 8.0;

  /// Se dibuja y se puede cruzar a ≤ esto (u).
  static const showRange = 1500.0;

  /// Lejos del aro para volver a armarse tras usarlo (u).
  static const rearm = 30.0;

  /// Cuánto se perdona al cruzarlo (u).
  static const slack = 1.0;

  static const _golden = 0.6180339887;

  /// El rumbo de la carrera de la pista [id] (el mismo que usaba la
  /// salida de la pista, `worldgen.md` §14).
  static Vector3 forwardOf(int id, Vector3 up) {
    final ref = up.x.abs() < 0.9 ? Vector3(1, 0, 0) : Vector3(0, 0, 1);
    final a = up.cross(ref)..normalize();
    final b = up.cross(a)..normalize();
    final angle = ((id * _golden) % 1.0) * 2 * math.pi;
    return a * math.cos(angle) + b * math.sin(angle);
  }

  /// El aro de [site]: de pie (su eje es el rumbo de la carrera), con el
  /// borde de abajo [clearance] u sobre lo más alto del suelo o del agua
  /// bajo él ([surfaceRadius] da la superficie en una dirección).
  static ShrineGate of(Site site, double Function(Vector3 dir) surfaceRadius) {
    final up = site.direction.normalized();
    final forward = forwardOf(site.id, up);
    final side = up.cross(forward)..normalize();
    var top = surfaceRadius(up);
    final r = top;
    // El suelo bajo el aro y un poco más allá: dos anillos de 8 muestras.
    for (final reach in const [radius * 0.5, radius + 2]) {
      for (var k = 0; k < 8; k++) {
        final a = k * math.pi / 4;
        final p =
            up +
            (forward * math.cos(a) + side * math.sin(a)) *
                (reach / math.max(r, 1));
        top = math.max(top, surfaceRadius(p.normalized()));
      }
    }
    final center = up * (top + clearance + radius);
    return ShrineGate(center, forward, radius, ground: up * surfaceRadius(up));
  }

  /// La salida de la carrera aérea de ese aro: su centro, hacia su eje.
  static ({Vector3 at, Vector3 forward}) start(ShrineGate gate) =>
      (at: gate.center.clone(), forward: gate.axis.clone());
}
