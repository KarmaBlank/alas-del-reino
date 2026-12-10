import 'dart:math' as math;

import 'package:alas_del_reino/features/building/data/base_border_meshes.dart';
import 'package:alas_del_reino/features/building/domain/base_border.dart';
import 'package:alas_del_reino/features/building/domain/base_grid.dart';
import 'package:alas_del_reino/features/building/domain/build_state.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// El borde de la base (`construccion.md` §4.1): postes en el perímetro,
/// el anillo con la herramienta de obra y el aviso al cruzarlo.
void main() {
  // Lejos de los ejes, a radio 12 500.
  final up = Vector3(4000, 11000, 5000).normalized();
  final center = up * 12500.0;
  double flat(Vector3 d) => 12500.0;
  final frame = BaseFrame(center, up);

  test('postes cada ~6 u, al menos 8', () {
    expect(BaseBorder.postCount(1), 8);
    expect(BaseBorder.postCount(16), 17);
    expect(BaseBorder.postCount(64), 67);
  });

  test('el anillo, con el martillo o la azada', () {
    expect(BaseBorder.showsRing('martillo'), isTrue);
    expect(BaseBorder.showsRing('azada'), isTrue);
    expect(BaseBorder.showsRing('pico_piedra'), isFalse);
    expect(BaseBorder.showsRing(null), isFalse);
  });

  test('el borde está donde el suelo corta la esfera de la base', () {
    for (var k = 0; k < 12; k++) {
      final a = k * math.pi / 6;
      final p = BaseBorder.edgePoint(frame, 20, a, flat)!;
      expect(p.length, closeTo(12500, 1e-3));
      expect(p.distanceTo(center), closeTo(20, 0.02));
    }
    // En una loma que sube hacia el este: en planta queda más cerca.
    double slope(Vector3 d) {
      final x = (d * 12500.0 - center).dot(frame.east);
      return 12500.0 + 0.5 * x;
    }
    final east = BaseBorder.edgePoint(frame, 20, 0, slope)!;
    expect(east.distanceTo(center), closeTo(20, 0.05));
    final along = (east - center).dot(frame.east);
    expect(along, lessThan(19));
    // Un acantilado más alto que el radio: no hay borde en ese rumbo.
    double cliff(Vector3 d) => 12530.0;
    expect(BaseBorder.edgePoint(frame, 20, 0, cliff), isNull);
  });

  test('al cruzar avisa una vez, con margen y no al cargar', () {
    final s = BuildState();
    s.bases[1] = BuildBase(1, center, up, 'Robledal');
    final r = s.radiusOf(1);
    Vector3 at(double d) => center + frame.east * d;
    final c = BaseCrossing();
    expect(c.step(s, at(2)), isNull); // al cargar adentro: nada
    expect(c.inside, 1);
    expect(c.step(s, at(r + 0.3)), isNull); // en la línea: nada
    expect(c.step(s, at(r + 1)), BaseCrossing.leave);
    expect(c.step(s, at(r + 2)), isNull);
    expect(c.step(s, at(r - 0.3)), isNull); // en la línea: nada
    expect(c.step(s, at(r - 1)), 'Entras a tu base: Robledal');
    expect(c.step(s, at(r - 2)), isNull);
    // Se borra la base estando adentro: se va en silencio.
    s.bases.clear();
    expect(c.step(s, at(0)), isNull);
    expect(c.inside, isNull);
    c.reset();
    s.bases[1] = BuildBase(1, center, up, 'Robledal');
    expect(c.step(s, at(0)), isNull);
  });

  test('las mallas: un poste con banderín por punto y el anillo cerrado', () {
    final posts = BaseBorderMeshes.posts(
        frame, 16, flat, BaseBorderMeshes.flagColor(3));
    // 8 caras del poste + 4 de la punta + 2 del banderín (dos caras).
    expect(posts.triangleCount, BaseBorder.postCount(16) * 14);
    final ring = BaseBorderMeshes.ring(frame, 16, flat);
    final pos = ring.positions;
    for (var k = 0; k < pos.length; k += 3) {
      final p = Vector3(pos[k], pos[k + 1], pos[k + 2]) + center;
      final d = p.distanceTo(center);
      expect(d, closeTo(16, BaseBorder.ringWidth));
      expect(p.length - 12500, closeTo(0.07, 0.02));
    }
    final n = (2 * math.pi * 16 / BaseBorder.ringStep).ceil();
    expect(ring.triangleCount, n * 4);
  });
}
