/// Tipos de terreno del planeta. El color de cada uno vive en
/// `BiomePalette` para que la paleta se pueda ajustar sin tocar la lógica.
enum Biome {
  deepSea,
  shallowSea,
  beach,
  meadow,
  dryGrass,
  forest,
  hills,
  rock,
  snow,
}

/// Color lineal RGB (no sRGB): es lo que espera el motor en vertex colors.
class LinearColor {
  const LinearColor(this.r, this.g, this.b);
  final double r, g, b;

  LinearColor lerp(LinearColor o, double t) =>
      LinearColor(r + (o.r - r) * t, g + (o.g - g) * t, b + (o.b - b) * t);

  LinearColor scale(double s) => LinearColor(r * s, g * s, b * s);
}

/// Paleta de fantasía clásica: prados verdes, bosques oscuros, playas claras.
abstract final class BiomePalette {
  static const deepSea = LinearColor(0.28, 0.27, 0.19);
  static const shallowSea = LinearColor(0.58, 0.50, 0.30);
  static const beach = LinearColor(0.72, 0.61, 0.30);
  static const meadow = LinearColor(0.15, 0.39, 0.065);
  static const lushMeadow = LinearColor(0.07, 0.28, 0.045);
  static const dryGrass = LinearColor(0.35, 0.40, 0.10);
  static const forest = LinearColor(0.022, 0.11, 0.026);
  static const hills = LinearColor(0.19, 0.19, 0.08);
  static const rock = LinearColor(0.17, 0.155, 0.14);
  static const snow = LinearColor(0.87, 0.91, 0.95);
  static const water = LinearColor(0.02, 0.13, 0.26);
}
