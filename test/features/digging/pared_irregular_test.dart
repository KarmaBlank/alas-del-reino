import 'dart:math' as math;

import 'package:alas_del_reino/features/digging/domain/dig_ops.dart';
import 'package:alas_del_reino/features/flight/domain/flight_input.dart';
import 'package:alas_del_reino/features/flight/domain/flight_physics.dart';
import 'package:alas_del_reino/features/flight/domain/flight_state.dart';
import 'package:alas_del_reino/features/flight/domain/flight_world.dart';
import 'package:alas_del_reino/features/mount/domain/bird.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// Paredes irregulares de cueva (2026-12-16: «en paredes muy irregulares
/// de cueva o roca el personaje se queda medio trabado»). La densidad de
/// las cuevas de ruido no es una distancia (llega a ~5 × más empinada, y
/// en otras partes es más tendida): [DigOps.wallPush] estima la distancia
/// como densidad / |gradiente| y corrige varias veces.
const _r = 12500.0;

/// Arriba es +y; el suelo es la esfera de radio [_r].
Vector3 _at(double x, double y, double z) => Vector3(x, _r + y, z);

/// Una pared ondulada en z ≈ 1 (sólido del lado +z), con la densidad
/// multiplicada por [k] (no es una distancia).
class _WavyWall implements FlightWorld {
  _WavyWall(this.k);
  final double k;

  static double wallZ(double x, double y) =>
      1 + 0.25 * math.sin(3 * x) + 0.15 * math.sin(7.3 * x + 1) +
      0.1 * math.sin(5 * y);

  double density(Vector3 p) => k * (p.z - wallZ(p.x, p.y - _r));

  @override
  double get seaRadius => _r - 10;
  @override
  double surfaceRadius(Vector3 d) => _r;
  @override
  double floorRadius(Vector3 d) => _r;
  @override
  bool isWater(Vector3 d) => false;
  @override
  double updraft(Vector3 p) => 0;
  @override
  Vector3? obstaclePush(Vector3 p, double r) =>
      DigOps.wallPush(density, p, r);
}

void main() {
  group('wallPush con densidad que no es distancia', () {
    // Pared plana z = 0 (sólido en z > 0); la esfera se mide un radio
    // arriba del centro, así que su centro de prueba es (0, r, z).
    for (final k in [0.3, 1.0, 5.0]) {
      test('pendiente $k: la saca justo hasta tocar, sin pasarse', () {
        const r = 0.15;
        double dens(Vector3 p) => k * p.z;
        // Metida 0,05 u en la pared.
        final c = _at(0, 0, -r + 0.05);
        final push = DigOps.wallPush(dens, c, r)!;
        expect(push.z, closeTo(-0.05, 0.005));
        expect(push.x.abs() + push.y.abs(), lessThan(1e-3));
      });
    }

    test('lejos de la pared empinada, nada', () {
      double dens(Vector3 p) => 5 * p.z;
      expect(DigOps.wallPush(dens, _at(0, 0, -0.3), 0.15), isNull);
    });

    test('en un rincón (dos paredes) sale de las dos', () {
      const r = 0.15;
      // Sólido en z > 0 o en x > 0 (4 × la distancia). Más metida en la
      // de x: con una sola corrección quedaba dentro de la de z.
      double dens(Vector3 p) => math.max(4 * p.z, 4 * p.x);
      final c = _at(-0.08, 0, -0.12);
      final push = DigOps.wallPush(dens, c, r)!;
      final out = c + push + Vector3(0, r, 0);
      // Afuera de las dos (a ~radio de cada una; junto al pliegue el
      // gradiente mezcla las dos caras: con tolerancia).
      expect(out.z, lessThan(-r + 0.03));
      expect(out.x, lessThan(-r + 0.03));
    });
  });

  test('caminando en diagonal contra una pared ondulada y empinada, '
      'se resbala por ella sin tirones hacia atrás ni meterse', () {
    for (final k in [0.4, 4.0]) {
      final world = _WavyWall(k);
      final phys = FlightPhysics(
          world: world,
          abilities: walkerAbilities,
          canFly: false,
          tuning: FlightTuning.traveler);
      final a = 25 * math.pi / 180;
      final w = Vector3(math.cos(a), 0, math.sin(a));
      final s = FlightState(position: _at(0, 0.12, 0.3), forward: w)
        ..mode = MotionMode.grounded;
      var maxBack = 0.0, maxIn = -1.0;
      var last = s.position.clone();
      for (var i = 0; i < 60 * 4; i++) {
        phys.step(s, FlightInput(walk: w, pitch: 1), 1 / 60);
        final mv = s.position - last;
        maxBack = math.max(maxBack, -mv.dot(w));
        final q = s.position + Vector3(0, 0.15, 0);
        final gz = world.density(q + Vector3(0, 0, 0.01)) -
            world.density(q - Vector3(0, 0, 0.01));
        final gx = world.density(q + Vector3(0.01, 0, 0)) -
            world.density(q - Vector3(0.01, 0, 0));
        final dist = world.density(q) / (math.sqrt(gz * gz + gx * gx) / 0.02);
        maxIn = math.max(maxIn, dist + 0.15);
        last = s.position.clone();
      }
      // Avanzó a lo largo de la pared (las ondas lo frenan, pero sigue).
      expect(s.position.x, greaterThan(2.5), reason: 'k=$k');
      // Sin el tirón hacia atrás (antes, con k = 4: 0,23 u en un cuadro)
      // ni metido en la roca (antes 0,13 u de un radio de 0,15).
      expect(maxBack, lessThan(0.08), reason: 'k=$k: rebotó hacia atrás');
      expect(maxIn, lessThan(0.06), reason: 'k=$k: se metió en la roca');
    }
  });
}
