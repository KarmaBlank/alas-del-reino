import 'dart:math' as math;

import 'package:alas_del_reino/features/colossi/data/colossus_mesh.dart';
import 'package:alas_del_reino/features/colossi/domain/colossus_pathfinder.dart';
import 'package:alas_del_reino/features/colossi/domain/colossus_walker.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

const _r = 12500.0;

/// Una ruta por el ecuador con una curva suave, sobre suelo ondulado.
ColossusRoute _route() {
  final pts = <Vector3>[];
  for (var i = 0; i <= 40; i++) {
    final a = i * 0.004; // ~50 u por punto
    final lat = 0.02 * math.sin(i * 0.15);
    pts.add(
      Vector3(
        math.cos(a) * math.cos(lat),
        math.sin(lat),
        math.sin(a) * math.cos(lat),
      )..normalize(),
    );
  }
  return ColossusRoute(pts, _r);
}

double _ground(Vector3 d) =>
    _r + 6 * math.sin(d.x * 900) + 4 * math.cos(d.z * 700 + d.y * 300);

void main() {
  group('Colosal que camina (colosales.md §7)', () {
    test('el pie apoyado no se desliza', () {
      final w = ColossusWalker(_route(), _ground);
      final planted = List<Vector3?>.filled(4, null);
      var checks = 0;
      for (var i = 0; i < 60 * 30; i++) {
        w.update(ColossusWalker.step);
        for (var k = 0; k < 4; k++) {
          if (w.swinging(k)) {
            planted[k] = null;
          } else if (planted[k] == null) {
            planted[k] = w.foot(k).clone();
          } else {
            expect(
              w.foot(k).distanceTo(planted[k]!),
              lessThan(0.01),
              reason: 'pata $k, paso $i',
            );
            checks++;
          }
        }
      }
      expect(checks, greaterThan(1000));
    });

    test('una pisada por pata cada ciclo y nunca dos patas en el aire', () {
      final w = ColossusWalker(_route(), _ground);
      // Ya a velocidad de crucero.
      for (var i = 0; i < 30 * 30; i++) {
        w.update(ColossusWalker.step);
      }
      w.footfalls.clear();
      final t0 = w.travel;
      while (w.travel - t0 < ColossusWalker.stride * 2) {
        w.update(ColossusWalker.step);
        var air = 0;
        for (var k = 0; k < 4; k++) {
          if (w.swinging(k)) air++;
        }
        expect(air, lessThanOrEqualTo(1));
      }
      expect(w.footfalls.length, inInclusiveRange(7, 9));
    });

    test('avanza a 3 u/s por la ruta y gira despacio', () {
      final w = ColossusWalker(_route(), _ground);
      for (var i = 0; i < 15 * 30; i++) {
        w.update(ColossusWalker.step);
      }
      final d0 = w.distance;
      final h0 = w.heading.clone();
      for (var i = 0; i < 10 * 30; i++) {
        w.update(ColossusWalker.step);
      }
      expect((w.distance - d0) / 10, closeTo(3, 0.15));
      final turned = math.acos(h0.dot(w.heading).clamp(-1.0, 1.0));
      expect(turned, lessThanOrEqualTo(ColossusWalker.maxTurn * 10 + 0.01));
      // El cuerpo va sobre el suelo, a la altura de las caderas.
      final up = w.center.normalized();
      final h = w.center.length - _ground(up);
      expect(h, closeTo(ColossusShape.hipHeight, 15));
    });

    test('las patas llegan a sus pies (IK) y los marcos son ortonormales', () {
      final w = ColossusWalker(_route(), _ground);
      for (var i = 0; i < 40 * 30; i++) {
        w.update(ColossusWalker.step);
      }
      final f = w.frames;
      for (var j = 0; j < ColossusShape.jointCount; j++) {
        final x = Vector3(f[j * 12 + 3], f[j * 12 + 4], f[j * 12 + 5]);
        final y = Vector3(f[j * 12 + 6], f[j * 12 + 7], f[j * 12 + 8]);
        final z = Vector3(f[j * 12 + 9], f[j * 12 + 10], f[j * 12 + 11]);
        expect(x.length, closeTo(1, 1e-3), reason: 'articulación $j');
        expect(x.dot(y).abs(), lessThan(1e-3));
        expect(y.dot(z).abs(), lessThan(1e-3));
        expect(x.cross(y).dot(z), greaterThan(0.99), reason: 'diestro');
      }
      for (var k = 0; k < 4; k++) {
        final sh = ColossusShape.thigh(k) + 1;
        final knee = Vector3(f[sh * 12], f[sh * 12 + 1], f[sh * 12 + 2]);
        final y = Vector3(f[sh * 12 + 6], f[sh * 12 + 7], f[sh * 12 + 8]);
        final end = knee + y * ColossusShape.lower;
        expect(end.distanceTo(w.foot(k)), lessThan(1), reason: 'pata $k');
      }
    });

    test('reposo: cuerpo en el origen, de pie sobre y = 0', () {
      final rest = ColossusWalker.restFrames();
      expect(rest[1], closeTo(ColossusShape.hipHeight, 0.2));
      expect(rest[0].abs() + rest[2].abs(), lessThan(0.2));
      // Ejes del cuerpo: los del mundo.
      expect(rest[3], closeTo(1, 1e-3));
      expect(rest[7], closeTo(1, 1e-3));
      expect(rest[11], closeTo(1, 1e-3));
      for (var k = 0; k < 4; k++) {
        final sh = ColossusShape.thigh(k) + 1;
        final footY =
            rest[sh * 12 + 1] + rest[sh * 12 + 7] * ColossusShape.lower;
        expect(footY, closeTo(0, 0.3), reason: 'pata $k');
      }
    });

    test('mallas: cerca detallada, lejos liviana, mismas articulaciones', () {
      final near = ColossusMesh();
      final far = ColossusMesh(reduced: true);
      // ignore: avoid_print
      print(
        'colosal: ${near.arrays.triangleCount} triángulos cerca, '
        '${far.arrays.triangleCount} lejos',
      );
      expect(near.arrays.triangleCount, inInclusiveRange(4000, 20000));
      expect(far.arrays.triangleCount, lessThan(2000));
      for (final m in [near, far]) {
        expect(
          m.arrays.jointOfVertex.every(
            (j) => j >= 0 && j < ColossusShape.jointCount,
          ),
          isTrue,
        );
        // Ningún vértice bajo el suelo ni más alto que el caparazón.
        final p = m.arrays.positions;
        for (var i = 1; i < p.length; i += 3) {
          expect(p[i], greaterThan(-1));
          expect(p[i], lessThan(ColossusShape.height + 25));
        }
      }
      final data = ColossusMeshData.build();
      expect(data.near.length, near.arrays.vertexCount * 26);
    });
  });
}
