import 'dart:math' as math;

import 'package:alas_del_reino/features/creatures/domain/body/creature_body.dart';
import 'package:alas_del_reino/features/creatures/domain/body/verlet_chain.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_family.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_genome.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// Criaturas en bordes y paredes de cueva (`criaturas.md` §4.7.1;
/// 2026-12-16: las que caían a la cueva «hacen una explosión de
/// polígonos»). Arriba es +y.
final _up = Vector3(0, 1, 0);

/// Un escalón: piso en y = 0 hasta x = [edge] y en y = -[drop] después.
Vector3 Function(Vector3) _step(double edge, double drop) =>
    (p) => Vector3(p.x, p.x < edge ? 0 : -drop, p.z);

CreatureBody _body(SpeciesDef s, Vector3 Function(Vector3) groundAt) {
  final at = Vector3(0, 0, 0);
  final b = CreatureBody(
    CreatureGenome(s, 1),
    position: at + _up * 0.6,
    heading: Vector3(1, 0, 0),
    ground: LocalGround.fit(at, groundAt, up: _up, reach: 1.0),
  );
  // Como el juego (`CreatureController`): el parche y, para los pies y
  // los eslabones lejos del parche, el suelo de verdad.
  b.groundSource = (probe, reach) =>
      LocalGround.fit(probe, groundAt, up: _up, reach: reach);
  b.footQuery = groundAt;
  return b;
}

/// Lo peor de la columna en [seconds] s: lo más que un eslabón se movió
/// en un paso y lo más que se estiró un eslabón (× su largo de antes).
({double jump, double stretch, double endY}) _walk(
  CreatureBody b, {
  double seconds = 5,
  double speed = 2,
}) {
  final n = b.spine.count;
  for (var t = 0; t < 60; t++) {
    b.step(1 / 60);
  }
  final rest = [
    for (var i = 0; i < n - 1; i++) b.spine.point(i).distanceTo(b.spine.point(i + 1)),
  ];
  final last = [for (var i = 0; i < n; i++) b.spine.point(i)];
  var jump = 0.0, stretch = 0.0;
  for (var t = 0; t < seconds * 60; t++) {
    b.desiredVelocity.setValues(speed, 0, 0);
    b.step(1 / 60);
    for (var i = 0; i < n; i++) {
      final q = b.spine.point(i);
      final jj = q.distanceTo(last[i]);
      jump = math.max(jump, jj);
      last[i] = q;
      if (i < n - 1) {
        stretch =
            math.max(stretch, q.distanceTo(b.spine.point(i + 1)) / rest[i]);
      }
    }
  }
  return (jump: jump, stretch: stretch, endY: b.center.y);
}

void main() {
  final legged = codexSpecies
      .where((s) => s.plan == BodyPlan.quadruped || s.plan == BodyPlan.biped)
      .toList()
    ..sort((a, b) => a.maxSize.compareTo(b.maxSize));
  final some = [legged.first, legged[legged.length ~/ 2], legged.last];

  for (final s in some) {
    test('${s.name}: baja un escalón de 4 u sin estallar', () {
      final b = _body(s, _step(1.5, 4));
      final r = _walk(b, speed: 1.5);
      // Abajo, en el piso de abajo.
      expect(r.endY, lessThan(-2));
      // Sin estirarse como goma (antes, con el suelo real de cada eslabón
      // como en el juego: × 48 la chica y × 10 la mediana, y saltos de
      // 1,3–1,6 u en un paso; ahora × 8 y × 2,5, y 0,4 u). La grande, que
      // cruza el borde con medio cuerpo arriba, todavía salta ~2 u cuando
      // el parche cambia de nivel (un solo plano no sigue un risco).
      expect(r.stretch, lessThan(9));
      expect(r.jump, lessThan(s == some.last ? 2.6 : 0.8));
    });

    test('${s.name}: un suelo por encima de su centro (metida en la roca '
        'de una pared) no la sube a través de ella', () {
      var buried = false;
      Vector3 groundAt(Vector3 p) =>
          buried ? Vector3(p.x, p.y + 1.0, p.z) : Vector3(p.x, 0, p.z);
      final b = _body(s, groundAt);
      for (var t = 0; t < 60; t++) {
        b.step(1 / 60);
      }
      final y0 = b.center.y;
      buried = true;
      for (var t = 0; t < 120; t++) {
        b.desiredVelocity.setValues(1, 0, 0);
        b.step(1 / 60);
      }
      // Antes subía ~1,35 u por consulta: 126–254 u en 2 s.
      expect(b.center.y - y0, lessThan(0.5));
    });
  }
}
