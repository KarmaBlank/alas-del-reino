import 'package:alas_del_reino/features/digging/data/dig_base.dart';
import 'package:alas_del_reino/features/digging/domain/cave_field.dart';
import 'package:alas_del_reino/features/digging/domain/dig_ops.dart';
import 'package:alas_del_reino/features/digging/domain/voxel_grid.dart';
import 'package:alas_del_reino/features/planet/domain/planet_config.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// El pasto sobre una entrada de las cuevas de ruido (`cuevas_v2.md`
/// §13.7; pasto flotando, 2026-12-16). El hueco de una entrada lo abre
/// [CaveField] (el techo sube sobre el suelo); su operación
/// [DigOpKind.window] no cambia la densidad. El pasto miraba solo las
/// operaciones y quedaba tendido sobre el pozo.
void main() {
  const config = PlanetConfig(seed: 42);
  final base = DigBase.of(config);
  final sea = config.radius;
  final field = CaveField(42, sea);
  double ground(Vector3 d) {
    final f = VoxelGrid.faceUv(d);
    return base.radiusAt(f.face, f.u, f.v);
  }

  // Puntos 0,4 u bajo el suelo (donde mira el pasto) abiertos por el ruido
  // cerca de las entradas de tierra alta.
  final open = <(Vector3, double, DigOp)>[];
  for (var face = 0; face < 6 && open.length < 12; face++) {
    for (var i = 0; i < 40 && open.length < 12; i++) {
      for (var j = 0; j < 40 && open.length < 12; j++) {
        final d = VoxelGrid.direction(face, -0.8 + i * 0.04, -0.8 + j * 0.04);
        for (final s in field.entrancesNear(d.x * sea, d.y * sea, d.z * sea,
            CaveField.entranceCell)) {
          final sd = s.normalized();
          final g0 = ground(sd);
          if (g0 < sea + CaveField.entranceGround) continue;
          final window = DigOp.window(sd * g0, CaveField.entranceRadius + 1);
          final (e1, e2) = _axes(sd);
          for (var a = -10.0; a <= 10; a += 2.5) {
            for (var b = -10.0; b <= 10; b += 2.5) {
              final q = (sd * g0 + e1 * a + e2 * b).normalized();
              final g = ground(q);
              final p = q * (g - 0.4);
              if (DigOps.densityWith(g, p.x, p.y, p.z, [window],
                      caves: field) <
                  0) {
                open.add((p, g, window));
              }
            }
          }
          if (open.isNotEmpty) break;
        }
      }
    }
  }

  test('hay entradas que abren el suelo donde crece el pasto', () {
    expect(open, isNotEmpty);
  });

  test('solo con la operación de la entrada, el suelo parece entero', () {
    // La causa: así miraba el pasto (sin las cuevas de ruido).
    for (final (p, g, w) in open) {
      expect(DigOps.densityWith(g, p.x, p.y, p.z, [w]), greaterThan(0));
    }
  });

  test('con las cuevas de ruido, ahí no hay suelo y no nace pasto', () {
    for (final (p, g, w) in open) {
      expect(DigOps.densityWith(g, p.x, p.y, p.z, [w], caves: field),
          lessThan(0));
    }
  });

  test('lejos de toda entrada el suelo sigue entero a 0,4 u', () {
    var checked = 0;
    for (var i = 0; i < 30; i++) {
      final d = VoxelGrid.direction(1, -0.6 + i * 0.04, 0.1);
      final g = ground(d);
      final p = d * (g - 0.4);
      if (field.entrancesNear(p.x, p.y, p.z, 30).isNotEmpty) continue;
      checked++;
      expect(DigOps.densityWith(g, p.x, p.y, p.z, const [], caves: field),
          greaterThan(0));
    }
    expect(checked, greaterThan(10));
  });

  test('la capa de las cuevas empieza 2 u antes de su techo', () {
    expect(CaveField.inLayer(CaveField.top - 2.5), isFalse);
    expect(CaveField.inLayer(CaveField.top - 1.5), isTrue);
    expect(CaveField.inLayer(40), isTrue);
  });
}

(Vector3, Vector3) _axes(Vector3 up) {
  var t = up.cross(Vector3(0, 0, 1));
  if (t.length2 < 1e-6) t = up.cross(Vector3(1, 0, 0));
  t.normalize();
  return (t, up.cross(t)..normalize());
}
