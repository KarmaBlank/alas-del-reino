import 'dart:math' as math;
import 'dart:typed_data';

import 'package:vector_math/vector_math.dart';

import '../../planet/domain/biome.dart';
import '../domain/scenery_fade.dart';
import 'rock_variants.dart';

/// Registro de una piedra instanciada (`scenery_v2.md` §5), de a
/// [rockStride] números en un `Float32List`:
///
/// - 0..15: la matriz (columnas): ejes de la piedra × ancho y su base;
/// - 16..19 `fade`: nacimiento (lo pone quien la muestra), inicio y fin
///   de su fundido de salida, nivel (0 o 1, lo pone quien la muestra);
/// - 20..23 `look`: tono de la piedra (rgb) y cuánto musgo (a);
/// - 24..26: color del musgo; 27: índice de la variante.
const rockStride = 28;

/// Primer número de los atributos de instancia (`scenery.fmat`).
const rockAttributesOffset = 16;

/// Cuántos números de atributos (fade, look, moss).
const rockAttributesLength = 12;

/// Arma el registro de una piedra de [width] de ancho en [ground] (sobre
/// el suelo, con "arriba" [up]) y lo agrega a [out]. Todo lo demás sale
/// de [seed]: la misma piedra en el mismo lugar para todos. Devuelve su
/// "arriba" (ya inclinado) y su variante, para armar su forma sólida.
({Vector3 up, int variant}) addRock(
  List<double> out, {
  required Vector3 ground,
  required Vector3 up,
  required double yaw,
  required double width,
  required Biome biome,
  required int seed,
}) {
  final rng = math.Random(seed);
  final big = width >= SceneryFade.bigRockWidth;
  final variant = _pickVariant(rng, biome, big: big);
  // Algo inclinada, como caída ahí (las losas, menos).
  final tilt = (rng.nextDouble() - 0.5) *
      (slabVariants.contains(variant) ? 0.25 : 0.6);
  final tiltYaw = rng.nextDouble() * 2 * math.pi;
  final t1 = _tangent(up);
  final t2 = up.cross(t1);
  final lean = t1 * math.cos(tiltYaw) + t2 * math.sin(tiltYaw);
  final rockUp = (up * math.cos(tilt) + lean * math.sin(tilt))..normalize();
  final r1 = _tangent(rockUp);
  final r2 = rockUp.cross(r1);
  final x = r1 * math.cos(yaw) + r2 * math.sin(yaw);
  // (x, arriba, z) de mano derecha: si no, la piedra sale espejada y sus
  // caras miran hacia adentro.
  final z = x.cross(rockUp);
  final tone = 0.85 + rng.nextDouble() * 0.3;
  final moss = _moss[biome] ?? _noMoss;
  final mossAmount = moss.amount * (0.6 + 0.6 * rng.nextDouble());

  out
    ..addAll([x.x * width, x.y * width, x.z * width, 0])
    ..addAll([rockUp.x * width, rockUp.y * width, rockUp.z * width, 0])
    ..addAll([z.x * width, z.y * width, z.z * width, 0])
    ..addAll([ground.x, ground.y, ground.z, 1])
    ..addAll([
      0,
      big ? SceneryFade.bigRockOutStart : SceneryFade.smallRockOutStart,
      big ? SceneryFade.bigRockOutEnd : SceneryFade.smallRockOutEnd,
      0,
    ])
    // Gris azulado (0,25; 0,28; 0,32), como las losas de `scenery.md` §8.
    ..addAll([0.25 * tone, 0.28 * tone, 0.32 * tone, mossAmount])
    ..addAll([moss.color.x, moss.color.y, moss.color.z, variant.toDouble()]);
  return (up: rockUp, variant: variant);
}

int _pickVariant(math.Random rng, Biome biome, {required bool big}) {
  final flatLand = biome == Biome.plateau ||
      biome == Biome.cliffs ||
      biome == Biome.rock;
  final r = rng.nextDouble();
  final List<int> pool;
  if (flatLand && r < 0.55) {
    pool = slabVariants;
  } else if (big) {
    pool = boulderVariants;
  } else {
    pool = roundRockVariants;
  }
  return pool[rng.nextInt(pool.length)];
}

Vector3 _tangent(Vector3 up) {
  final t = up.cross(up.y.abs() < 0.9 ? Vector3(0, 1, 0) : Vector3(1, 0, 0));
  return t..normalize();
}

typedef _Moss = ({Vector3 color, double amount});

final _Moss _noMoss = (color: Vector3(0.4, 0.38, 0.3), amount: 0.0);

/// Musgo verde donde es húmedo, liquen ocre donde es seco, casi nada en
/// el frío (`scenery_v2.md` §2).
final Map<Biome, _Moss> _moss = {
  Biome.forest: (color: Vector3(0.16, 0.32, 0.07), amount: 0.85),
  Biome.swamp: (color: Vector3(0.18, 0.3, 0.08), amount: 0.9),
  Biome.coldForest: (color: Vector3(0.18, 0.3, 0.12), amount: 0.6),
  Biome.meadow: (color: Vector3(0.2, 0.36, 0.08), amount: 0.45),
  Biome.hills: (color: Vector3(0.22, 0.36, 0.1), amount: 0.4),
  Biome.dryGrass: (color: Vector3(0.45, 0.4, 0.2), amount: 0.35),
  Biome.plateau: (color: Vector3(0.48, 0.42, 0.22), amount: 0.3),
  Biome.rock: (color: Vector3(0.45, 0.42, 0.28), amount: 0.25),
  Biome.cliffs: (color: Vector3(0.45, 0.42, 0.28), amount: 0.2),
  Biome.tundra: (color: Vector3(0.4, 0.42, 0.3), amount: 0.12),
};

/// Índice de variante de la piedra que empieza en [offset] de [records].
int rockVariantOf(Float32List records, int offset) =>
    records[offset + 27].round();
