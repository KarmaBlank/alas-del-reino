import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

import '../../planet/domain/biome.dart';
import '../domain/rock_hull.dart';
import '../domain/scenery_fade.dart';
import 'rock_variants.dart';

// Las piedras usan el registro común de `scenery_records.dart`: el
// prototipo (28) es la variante, el alto (29) su cima sobre el suelo.

/// Arma el registro de una piedra de [width] de ancho en [ground] (sobre
/// el suelo, con "arriba" [up]) y lo agrega a [out]. Todo lo demás sale
/// de [seed]: la misma piedra en el mismo lugar para todos. Devuelve su
/// "arriba" (ya inclinado), su variante y su base, para armar su forma
/// sólida.
///
/// [footDrop]: cuánto baja el suelo en su huella (a 0,9 del ancho) bajo
/// [ground]. Si su forma no alcanza a enterrarse ahí, la piedra se hunde
/// lo que falta más 0,1 del ancho (lo que baja entre las muestras): en
/// una ladera el borde de abajo flotaba (hasta 0,37 u en una roca de 3,2).
({Vector3 up, int variant, Vector3 base}) addRock(
  List<double> out, {
  required Vector3 ground,
  double footDrop = 0,
  required Vector3 up,
  required double yaw,
  required double width,
  required Biome biome,
  required int seed,
  required int worldSeed,
  Vector3? grass,
}) {
  final seed0 = worldSeed;
  final rng = math.Random(seed);
  final big = width >= SceneryFade.bigRockWidth;
  final variant = _pickVariant(rng, biome, big: big);
  // Algo inclinada, como caída ahí (las losas, menos). Poco: la base se
  // hunde un 40 % del alto y con más inclinación un borde quedaba en el
  // aire (§20).
  final tilt = (rng.nextDouble() - 0.5) *
      (slabVariants.contains(variant) ? 0.16 : 0.34);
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
  final sink = math.max(
      0.0, footDrop + 0.1 * width + rockVariantBottom(seed0, variant) * width);
  final base = ground - up * sink;
  final tone = 0.88 + rng.nextDouble() * 0.24;
  final stone = rockStoneColor(biome, rng.nextDouble()) * tone;
  var moss = _moss[biome] ?? _noMoss;
  var mossAmount = moss.amount * (0.6 + 0.6 * rng.nextDouble());
  // Pasto encima (pedido del dueño, `scenery_v2.md` §20.7): algunas, al
  // azar por su semilla, donde el bioma tiene pasto. Va en el mismo
  // musgo (las caras que miran arriba): del color del pasto del suelo y
  // solo en la cara de arriba. Su propia tirada: lo demás no cambia.
  if (grass != null && hasGrassOnTop(biome, seed)) {
    moss = (color: grassCapColor(grass), amount: 0.0);
    mossAmount = grassCapAmount;
  }

  out
    ..addAll([x.x * width, x.y * width, x.z * width, 0])
    ..addAll([rockUp.x * width, rockUp.y * width, rockUp.z * width, 0])
    ..addAll([z.x * width, z.y * width, z.z * width, 0])
    ..addAll([base.x, base.y, base.z, 1])
    ..addAll([
      0,
      big ? SceneryFade.bigRockOutStart : SceneryFade.smallRockOutStart,
      big ? SceneryFade.bigRockOutEnd : SceneryFade.smallRockOutEnd,
      0,
    ])
    // Color de piedra cálido (§20): gris tibio a ocre según el bioma.
    ..addAll([stone.x, stone.y, stone.z, mossAmount])
    // Las piedras no se mecen con el viento: w = −alto de la piedra (u),
    // para el gorro de musgo (§3.15 de vegetacion_matematica.md).
    ..addAll([
      moss.color.x,
      moss.color.y,
      moss.color.z,
      -rockVariantHeight(seed0, variant) * width,
    ])
    ..addAll([
      variant.toDouble(),
      rockVariantHeight(seed0, variant) * width,
      0,
      0,
    ]);
  return (up: rockUp, variant: variant, base: base);
}

/// Los biomas con pasto, donde algunas piedras lo llevan encima.
const grassyBiomes = {
  Biome.meadow,
  Biome.forest,
  Biome.hills,
  Biome.coldForest,
};

/// Qué parte de las piedras de un bioma con pasto lo lleva encima.
const grassTopShare = 0.3;

/// La marca del pasto en el canal del musgo: 1 + cuánto (0,2). El
/// material pinta solo un parche irregular de la cara de arriba (casi
/// plana), no la tapa entera (pedido: «poquito»).
const grassCapAmount = 1.2;

/// La piedra de [seed] lleva pasto encima (en un bioma que lo tiene).
bool hasGrassOnTop(Biome biome, int seed) =>
    grassyBiomes.contains(biome) &&
    math.Random(seed ^ 0x5A17).nextDouble() < grassTopShare;

/// El pasto de arriba: el color del suelo, algo más claro y lima (como
/// la punta del pasto al sol).
Vector3 grassCapColor(Vector3 ground) =>
    Vector3(ground.x * 1.05 + 0.05, ground.y * 1.15 + 0.06, ground.z * 0.9);

/// Color propio de una piedra (§20): entre gris tibio y ocre, con [t]
/// (0..1) al azar. En lo seco tira a ocre; en el frío, a gris parejo.
/// Nunca el gris azulado de antes (se leía azul marino en sombra).
Vector3 rockStoneColor(Biome biome, double t) {
  final grey = Vector3(0.44, 0.41, 0.36);
  final ochre = Vector3(0.52, 0.43, 0.3);
  final cold = Vector3(0.43, 0.42, 0.4);
  final ochreShare = switch (biome) {
    Biome.dryGrass || Biome.plateau || Biome.rock || Biome.cliffs => 0.35 + 0.65 * t,
    Biome.tundra || Biome.coldForest => 0.0,
    _ => 0.6 * t * t,
  };
  final base = biome == Biome.tundra || biome == Biome.coldForest
      ? grey + (cold - grey) * t
      : grey;
  return base + (ochre - base) * ochreShare;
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

// El mismo eje que usa el choque exacto (`RockHull`, §20.6).
Vector3 _tangent(Vector3 up) => RockHull.tangent(up);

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
