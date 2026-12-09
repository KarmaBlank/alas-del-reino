import 'package:alas_del_reino/features/planet/domain/biome.dart';
import 'package:alas_del_reino/features/scenery/data/rock_instances.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// Pasto encima de algunas piedras (`scenery_v2.md` §20.7).
void main() {
  List<double> rock(Biome b, int seed, {Vector3? grass}) {
    final out = <double>[];
    addRock(out,
        ground: Vector3(0, 100, 0),
        up: Vector3(0, 1, 0),
        yaw: 0.3,
        width: 1,
        biome: b,
        seed: seed,
        worldSeed: 7,
        grass: grass);
    return out;
  }

  final ground = Vector3(0.2, 0.35, 0.1);

  test('cerca del 30 % en biomas con pasto, ninguna en los demás', () {
    for (final b in Biome.values) {
      var n = 0;
      for (var s = 0; s < 1000; s++) {
        if (hasGrassOnTop(b, s)) n++;
      }
      if (grassyBiomes.contains(b)) {
        expect(n, inInclusiveRange(250, 350), reason: '$b');
      } else {
        expect(n, 0, reason: '$b');
      }
    }
  });

  test('la que lleva pasto: color del suelo, poquito; las demás no cambian',
      () {
    var seen = 0;
    for (var s = 0; s < 200; s++) {
      final withGrass = rock(Biome.meadow, s, grass: ground);
      final without = rock(Biome.meadow, s);
      if (hasGrassOnTop(Biome.meadow, s)) {
        seen++;
        final c = grassCapColor(ground);
        expect(withGrass[23], grassCapAmount);
        expect(withGrass.sublist(24, 27), [c.x, c.y, c.z]);
        // Lo demás del registro es igual.
        expect(withGrass.sublist(0, 23), without.sublist(0, 23));
      } else {
        expect(withGrass, without);
      }
    }
    expect(seen, greaterThan(30));
    // En la playa nunca.
    for (var s = 0; s < 50; s++) {
      expect(rock(Biome.beach, s, grass: ground), rock(Biome.beach, s));
    }
  });
}
