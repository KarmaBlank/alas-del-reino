import 'package:alas_del_reino/features/camp/presentation/scenery_logs.dart';
import 'package:alas_del_reino/features/scenery/data/mesh_arrays.dart';
import 'package:alas_del_reino/features/scenery/data/scenery_records.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart' as vm;

/// El tronco y el tocón genéricos van con el material de la escenografía
/// (`recursos.md` §5.11.5): corteza con su marca, tapas de madera recién cortada (§5.11.6) y un
/// registro que se ve de cerca (sin fundido de entrada).
void main() {
  test('lados de corteza y tapas de madera lisa, normales unitarias', () {
    final m = logMesh();
    var bark = 0, plain = 0;
    for (var i = 0; i < m.vertexCount; i++) {
      final mark = m.colors[i * 4 + 3];
      if ((mark - SurfaceMark.bark).abs() < 1e-4) bark++;
      if ((mark - SurfaceMark.cutWood).abs() < 1e-4) plain++;
      expect(m.normal(i).length, closeTo(1, 1e-5));
      final p = m.position(i);
      expect(p.y.abs(), lessThanOrEqualTo(0.5 + 1e-6));
      expect(p.x * p.x + p.z * p.z, lessThanOrEqualTo(1 + 1e-5));
    }
    expect(bark, 7 * 4);
    expect(plain, 2 * (1 + 2 * 7));
    expect(m.triangleCount, 7 * 2 + 2 * 7);
  });

  test('el registro: su matriz, sin fundido de entrada, tono del quemado', () {
    final mat = vm.Matrix4.compose(vm.Vector3(1, 2, 3), vm.Quaternion.identity(),
        vm.Vector3(0.2, 3, 0.2));
    final r = logRecord(mat, tone: vm.Vector3(0.5, 0.4, 0.3));
    expect(r.length, recordStride);
    for (var i = 0; i < 16; i++) {
      expect(r[i], closeTo(mat.storage[i], 1e-6));
    }
    expect(r[16], lessThan(-1000)); // nació «desde siempre»
    expect(r[17], greaterThan(100)); // se ve hasta lejos
    expect(r[18], greaterThan(r[17]));
    expect([r[20], r[21], r[22]], [closeTo(0.5, 1e-6), closeTo(0.4, 1e-6), closeTo(0.3, 1e-6)]);
    expect(r[27], 0); // no se mece
    expect(prototypeOf(r, 0), 0);
  });
}
