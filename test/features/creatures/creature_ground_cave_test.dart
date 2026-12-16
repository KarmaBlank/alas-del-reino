import 'package:alas_del_reino/features/creatures/data/creature_world_adapter.dart';
import 'package:alas_del_reino/features/planet/domain/planet_config.dart';
import 'package:alas_del_reino/features/planet/domain/terrain_sampler.dart';
import 'package:alas_del_reino/features/world/data/planet_flight_world.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// Las criaturas en una cueva (2026-12-16: las que caían a la cueva
/// rebotaban, temblaban o cruzaban paredes). Su suelo es el de su propia
/// altura ([PlanetFlightWorld.floorRadiusFor]), no el que el pico calcula
/// para los pies del viajero ([PlanetFlightWorld.voxelGround]), que lejos
/// de él es la superficie de arriba.
void main() {
  const config = PlanetConfig(seed: 42);
  final sampler = TerrainSampler(config);
  final d = Vector3(0.3, 0.8, 0.52)..normalize();
  final natural =
      config.radius + sampler.elevation(d.x, d.y, d.z) * config.maxElevation;
  // Una cueva cuyo piso está 20 u bajo el suelo natural, de 30 u de ancho.
  final floor = natural - 20;
  final world = PlanetFlightWorld(sampler);
  // Para el viajero (afuera, lejos): la superficie de arriba.
  world.voxelGround = (_) => natural;
  // Para cada cuerpo: el primer suelo bajo sus pies.
  world.voxelGroundFor = (dir, feet) {
    if (dir.angleTo(d) * natural > 15) return null;
    return feet < natural - 3 ? floor : natural;
  };
  final creatures = FlightCreatureWorld(world);

  test('una criatura en la cueva pisa el piso de la cueva', () {
    final p = d * (floor + 0.6);
    expect(creatures.groundPoint(p).length, closeTo(floor, 1e-3));
  });

  test('cayendo por el pozo, su suelo es el de abajo y no el de afuera', () {
    for (var h = natural - 4; h > floor + 0.5; h -= 2) {
      expect(creatures.groundPoint(d * h).length, closeTo(floor, 1e-3),
          reason: 'a ${(natural - h).toStringAsFixed(0)} u bajo el suelo');
    }
  });

  test('su plano local queda parejo (sin mezclar la superficie)', () {
    final g = creatures.localGround(d * (floor + 0.6), reach: 1.2);
    expect(g.point.length, closeTo(floor, 1e-3));
    expect(g.normal.dot(d), greaterThan(0.999));
  });

  test('afuera, sobre el suelo, todo como antes', () {
    final p = d * (natural + 0.6);
    expect(creatures.groundPoint(p).length, closeTo(natural, 1e-3));
  });

  test('si su sección aún no tiene malla, el suelo de antes', () {
    final w2 = PlanetFlightWorld(sampler)
      ..voxelGround = ((_) => natural)
      ..voxelGroundFor = ((_, _) => double.nan);
    final c2 = FlightCreatureWorld(w2);
    expect(c2.groundPoint(d * (floor + 0.6)).length, closeTo(natural, 1e-3));
  });
}
