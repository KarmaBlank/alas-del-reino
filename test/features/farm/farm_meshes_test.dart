import 'package:alas_del_reino/features/building/domain/base_grid.dart';
import 'package:alas_del_reino/features/farm/data/farm_meshes.dart';
import 'package:alas_del_reino/features/scenery/data/mesh_arrays.dart';
import 'package:flutter_test/flutter_test.dart';

void main() {
  void check(MeshArrays m, double half) {
    expect(m.triangleCount, greaterThan(10));
    for (var i = 0; i < m.vertexCount; i++) {
      expect(m.normal(i).length, closeTo(1, 1e-4));
      final p = m.position(i);
      expect(p.x.abs(), lessThanOrEqualTo(half + 1e-6));
      expect(p.z.abs(), lessThanOrEqualTo(half + 1e-6));
    }
  }

  test('la tierra arada entra en su celda y mira hacia arriba', () {
    final m = FarmMeshes.soil();
    check(m, BaseRules.cell / 2);
    // Las caras de arriba de los surcos tienen normal hacia arriba.
    var up = 0;
    for (var i = 0; i < m.vertexCount; i++) {
      if (m.normal(i).y > 0.9) up++;
    }
    expect(up, greaterThan(12));
  });

  test('la jaula es chica', () => check(FarmMeshes.cage(), 0.17));

  test('el cantero asoma sobre el suelo (no lo tapa el terreno)', () {
    final m = FarmMeshes.soil();
    var top = -1.0;
    for (var i = 0; i < m.vertexCount; i++) {
      top = top > m.position(i).y ? top : m.position(i).y;
    }
    expect(top, greaterThanOrEqualTo(FarmMeshes.soilTop + 0.02));
    expect(FarmMeshes.soilTop, greaterThanOrEqualTo(0.04));
  });

  test('el cantero es tierra lisa y oscura, con talud y no escalón', () {
    final m = FarmMeshes.soil();
    for (var i = 0; i < m.vertexCount; i++) {
      // Marca lisa (alfa 1): sin vetas de piedra.
      expect(m.colors[i * 4 + 3], 1.0);
      // Oscura pero no negra: ni tostado claro (#5a3d26 tal cual) ni casi
      // 0 (en lineal salía negra en pantalla).
      expect(m.colors[i * 4],
          lessThanOrEqualTo(FarmMeshes.soilColor.x * 1.09 + 1e-6));
      expect(m.colors[i * 4], inInclusiveRange(0.12, 0.3));
      // Sobre el suelo no hay paredes verticales: solo taludes.
      final p = m.position(i), n = m.normal(i);
      if (n.y.abs() < 0.05) {
        final onClod = p.y > 0.02 && p.x.abs() < BaseRules.cell / 2 - 0.06;
        final onRidge = p.y > 0.02 && p.x.abs() >= BaseRules.cell / 2 - 0.07;
        expect(p.y <= 1e-6 || onClod || onRidge, isTrue,
            reason: 'pared en $p');
      }
    }
    expect(FarmMeshes.wetTint.x, inInclusiveRange(0.5, 0.75));
  });
}
