import 'package:alas_del_reino/features/resources/domain/glow_lights.dart';
import 'package:alas_del_reino/features/resources/domain/night_glow.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

GlowPlantAt plant(int id, double x, double z,
        {GlowSpecies s = GlowSpecies.mushroom, double scale = 1}) =>
    (
      id: id,
      base: Vector3(x, 100, z),
      up: Vector3(0, 1, 0),
      species: s,
      scale: scale,
    );

void main() {
  test('un racimo alumbra como una sola luz, sobre su centro', () {
    final c = GlowLights.cluster([
      plant(5, 0, 0),
      plant(3, 0.4, 0),
      plant(9, 0, 0.4),
    ]);
    expect(c, hasLength(1));
    final g = c.single;
    expect(g.key, 3);
    expect(g.count, 3);
    expect(g.position.x, closeTo(0.4 / 3, 1e-5));
    expect(g.position.y, closeTo(100 + GlowLights.lift, 1e-4));
    // Más fuerte que una sola, pero no tres veces.
    final one = GlowLights.cluster([plant(1, 0, 0)]).single;
    expect(g.intensity, greaterThan(one.intensity));
    expect(g.intensity, lessThan(3 * one.intensity));
    expect(g.range, greaterThan(one.range));
  });

  test('las lejanas van aparte y la cueva no se junta con la superficie', () {
    final c = GlowLights.cluster([
      plant(1, 0, 0),
      plant(2, 10, 0),
      plant(3, 0.5, 0, s: GlowSpecies.caveMushroom),
    ]);
    expect(c, hasLength(3));
    expect(c.where((g) => g.alwaysOn), hasLength(1));
  });

  test('igual sin importar el orden en que llegan', () {
    final ps = [for (var i = 0; i < 20; i++) plant(i * 7 % 20, i * 0.9, 0)];
    final a = GlowLights.cluster(ps);
    final b = GlowLights.cluster(ps.reversed);
    expect([for (final g in a) (g.key, g.count)],
        [for (final g in b) (g.key, g.count)]);
  });

  test('el color mezcla las especies del grupo', () {
    final g = GlowLights.cluster([
      plant(1, 0, 0, s: GlowSpecies.caveMushroom),
      plant(2, 0.3, 0, s: GlowSpecies.caveFlower),
    ]).single;
    final a = GlowSpecies.caveMushroom.glow, b = GlowSpecies.caveFlower.glow;
    expect(g.color.x, inInclusiveRange(a.x, b.x));
    expect(g.color.z, closeTo(1, 1e-5));
  });

  test('menos luciérnagas por enjambre (3 a 6) y en un área amplia', () {
    expect(FireflySwarm.countFor(0), 3);
    expect(FireflySwarm.countFor(0.999), 6);
    expect(FireflySwarm.radius, greaterThanOrEqualTo(3));
    final s = FireflySwarm(Vector3(0, 100, 0), Vector3(0, 1, 0), 7, count: 5);
    final at = Vector3.zero();
    final sum = s.glowCenter(at);
    expect(sum, greaterThan(0));
    expect(at.distanceTo(s.anchor), lessThan(FireflySwarm.radius + 1));
  });
}
