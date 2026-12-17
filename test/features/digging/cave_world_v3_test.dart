import 'package:alas_del_reino/features/digging/data/cave_v3_switch.dart';
import 'package:alas_del_reino/features/digging/data/dig_base.dart';
import 'package:alas_del_reino/features/digging/domain/cave_bricks.dart';
import 'package:alas_del_reino/features/digging/domain/cave_geology.dart';
import 'package:alas_del_reino/features/digging/domain/cave_world_v3.dart';
import 'package:alas_del_reino/features/digging/domain/voxel_grid.dart';
import 'package:alas_del_reino/features/planet/domain/planet_config.dart';
import 'package:flutter/foundation.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// El hilo del juego no arma redes v3 (`cuevas_v3.md` §6.1): llegan de un
/// isolate y, hasta entonces, el campo es «roca lejos» (con dato).
void main() {
  const config = PlanetConfig(seed: 42);
  final sea = config.radius;
  final base = DigBase.of(config);
  double ground(double x, double y, double z) {
    final uv = VoxelGrid.faceUv(Vector3(x, y, z).normalized());
    final g = base.at(uv.face, uv.u, uv.v);
    return g.wet ? sea : g.radius;
  }

  test('la red armada en un isolate es la misma; antes, roca lejos', () async {
    final local = CaveWorldV3(CaveGeology(42, sea), ground);
    // Una región con boca.
    var r = (0, 0, 0);
    for (var t = 0; t < 200; t++) {
      r = (t % 6, 4 + (t * 7) % 40, 4 + (t * 13) % 40);
      if (local.network(r.$1, r.$2, r.$3).mouths.isNotEmpty) break;
    }
    final mine = local.network(r.$1, r.$2, r.$3);
    final probes = [
      for (final p in mine.pieces)
        for (final q in p.probes.take(20)) q,
    ];

    final game = CaveWorldV3(CaveGeology(42, sea), ground)
      ..waitForNetworks = true;
    // Sin la red: roca lejos en todo, sin bocas, y no se armó nada.
    for (final q in probes) {
      expect(game.distance(q.$1, q.$2, q.$3), CaveChunkField.clampDistance);
    }
    final m = mine.mouths.first;
    expect(game.mouthsNear(m.$1, m.$2, m.$3, 5), isEmpty);
    expect(game.networkCount, 0);

    final sw = Stopwatch()..start();
    final net = await compute(buildCaveNetwork, (config: config, region: r));
    final ms = sw.elapsedMilliseconds;
    game.adopt(r, net);
    expect(net.pieces.length, mine.pieces.length);
    expect(net.mouths, mine.mouths);
    var same = 0;
    for (final q in probes) {
      final a = game.distance(q.$1, q.$2, q.$3);
      final b = local.distance(q.$1, q.$2, q.$3);
      if ((a - b).abs() < 1e-9) same++;
    }
    expect(game.mouthsNear(m.$1, m.$2, m.$3, 5), hasLength(1));
    // ignore: avoid_print
    print('red en un isolate: $ms ms con la ida y vuelta; '
        '$same de ${probes.length} puntos iguales a la armada aquí');
    expect(same, probes.length);
  });
}
