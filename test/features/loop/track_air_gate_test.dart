import 'dart:math' as math;

import 'package:alas_del_reino/features/loop/domain/track_air_gate.dart';
import 'package:alas_del_reino/features/planet/domain/world_atlas.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// El arco de vuelo de las pistas (`coop_loop.md` §3.2).
void main() {
  const r = 12500.0;
  // Suelo con lomas: sube y baja unas 8 u cada ~150 u.
  double bumpy(Vector3 d) =>
      r + 30 + 8 * math.sin(d.x * r / 25) * math.cos(d.z * r / 21);

  Site site(int id, Vector3 dir) {
    final d = dir.normalized();
    return Site(
      kind: SiteKind.track,
      x: d.x,
      y: d.y,
      z: d.z,
      radius: 80,
      flatness: 0.9,
      height: 30,
    )..id = id;
  }

  test('de pie sobre lo más alto del suelo, con su eje tangente', () {
    for (var id = 0; id < 40; id++) {
      final dir = Vector3(
        math.cos(id * 0.7),
        0.3 * math.sin(id),
        math.sin(id * 0.7),
      );
      final s = site(id, dir);
      final g = TrackAirGate.of(s, bumpy);
      final up = g.center.normalized();
      expect(g.axis.length, closeTo(1, 1e-6));
      expect(g.axis.dot(up).abs(), lessThan(1e-3));
      expect(g.radius, TrackAirGate.radius);
      // El borde de abajo, ≥ clearance sobre el suelo bajo el aro.
      final bottom = g.center.length - g.radius;
      for (var k = 0; k < 16; k++) {
        final a = k * math.pi / 8;
        final side = up.cross(g.axis)..normalize();
        final p = g.center + side * (g.radius * math.cos(a));
        final under = bumpy(p.normalized());
        expect(
          bottom - under,
          greaterThan(TrackAirGate.clearance - 3),
          reason: 'sitio $id, punto $k',
        );
      }
      // Su hilo baja hasta el suelo, justo debajo.
      expect(g.ground!.length, closeTo(bumpy(up), 1e-3));
      // Lo mismo dos veces.
      final again = TrackAirGate.of(s, bumpy);
      expect(again.center, g.center);
      expect(again.axis, g.axis);
    }
  });

  test('se cruza volando por el medio, no por al lado', () {
    final g = TrackAirGate.of(site(7, Vector3(0.2, 0.5, 0.8)), bumpy);
    final through = g.center - g.axis * 3, out = g.center + g.axis * 3;
    expect(g.crossed(through, out, slack: TrackAirGate.slack), isTrue);
    // Al revés también (entrando por el otro lado).
    expect(g.crossed(out, through, slack: TrackAirGate.slack), isTrue);
    final side = g.center.normalized().cross(g.axis)..normalize();
    final off = side * (g.radius + 3);
    expect(
      g.crossed(through + off, out + off, slack: TrackAirGate.slack),
      isFalse,
    );
    // A 300 u/s en un cuadro (5 u) también cuenta.
    expect(g.crossed(g.center - g.axis * 2.5, g.center + g.axis * 2.5), isTrue);
  });

  test('la salida es el centro del aro hacia su eje', () {
    final g = TrackAirGate.of(site(3, Vector3(1, 0.1, 0.4)), bumpy);
    final s = TrackAirGate.start(g);
    expect(s.at, g.center);
    expect(s.forward, g.axis);
    expect(identical(s.at, g.center), isFalse);
  });
}
