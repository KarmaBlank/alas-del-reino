import 'package:alas_del_reino/features/combat/data/arrow_mesh.dart';
import 'package:alas_del_reino/features/combat/domain/combat_items.dart';
import 'package:alas_del_reino/features/resources/data/resource_meshes.dart';
import 'package:flutter_test/flutter_test.dart';

void main() {
  test('la flecha tirada se dibuja como flecha acostada, no como guijarro',
      () {
    final b = ResourceMeshes.item(CombatItems.flecha).bounds;
    final long = b.max.z - b.min.z;
    expect(long, closeTo(ArrowMesh.length, 0.01));
    // Acostada: más larga que alta, apoyada sobre el suelo.
    expect(b.max.y - b.min.y, lessThan(long / 4));
    expect(b.min.y, greaterThanOrEqualTo(-0.001));
    // Centrada: el objeto suelto gira sobre su centro.
    expect((b.max.z + b.min.z).abs(), lessThan(0.01));
  });
}
