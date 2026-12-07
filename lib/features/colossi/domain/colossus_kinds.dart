import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

/// Las especies de colosales de tierra (`colosales.md` §9.4). Todas usan
/// el esqueleto de cuatro patas de `ColossusWalker` con su escala; cambian
/// el caparazón, los colores y lo que crece encima. El nombre del valor va
/// al guardado y a la red: no renombrar.
enum ColossusKind {
  /// La tortuga de montaña del continente de inicio: musgo, pasto y
  /// rocas, con la **plaza** plana en lo alto (donde nace el pueblo o la
  /// base).
  tortuga(
    'Tortuga de montaña',
    scale: 1.25,
    shellW: 122,
    shellL: 168,
    rimY: 92,
    topY: 200,
    plaza: 0.55,
  ),

  /// Guardaescarcha: caparazón más bajo y ancho, gris azulado, nieve en
  /// el lomo y agujas de cristal de hielo.
  escarcha(
    'Guardaescarcha',
    scale: 1.15,
    shellW: 130,
    shellL: 160,
    rimY: 82,
    topY: 178,
    plaza: 0,
  ),

  /// Arboleda andante: caparazón alto de corteza con un bosquecito de
  /// pinos encima.
  arboleda(
    'Arboleda andante',
    scale: 1.1,
    shellW: 118,
    shellL: 165,
    rimY: 92,
    topY: 210,
    plaza: 0,
  );

  const ColossusKind(
    this.label, {
    required this.scale,
    required this.shellW,
    required this.shellL,
    required this.rimY,
    required this.topY,
    required this.plaza,
  });

  final String label;

  /// Tamaño respecto de las medidas base de `ColossusShape`.
  final double scale;

  /// Caparazón en el marco del cuerpo a escala 1 (suelo en y = 0):
  /// semiejes de costado y de largo, altura del borde y de la cima.
  final double shellW, shellL, rimY, topY;

  /// Radio de la plaza plana de lo alto, como fracción del caparazón (0:
  /// sin plaza).
  final double plaza;

  /// Alto total (u), ya escalado: el de la marcha (`ColossusGait.land`).
  double get height => topY * scale;

  /// Medio ancho para los desvíos (u, escalado): el pie más afuera.
  double get halfWidth => 140 * scale;

  /// Altura de la plaza (marco del cuerpo, escala 1).
  double get plazaY => rimY + (topY - rimY) * math.sqrt(1 - plaza * plaza);

  static ColossusKind? byName(Object? name) {
    for (final k in values) {
      if (k.name == name) return k;
    }
    return null;
  }

  /// Fracción radial del caparazón (0 en el centro, 1 en el borde) del
  /// punto (x, z) del marco del cuerpo a escala 1.
  double radial(double x, double z) =>
      math.sqrt((x / shellW) * (x / shellW) + (z / shellL) * (z / shellL));

  /// Altura del lomo en (x, z), a escala 1: la cúpula, aplanada en la
  /// plaza. null fuera del caparazón.
  double? shellTop(double x, double z) {
    final u = radial(x, z);
    if (u >= 1) return null;
    final dome = rimY + (topY - rimY) * math.sqrt(1 - u * u);
    return plaza > 0 ? math.min(dome, plazaY) : dome;
  }

  /// Punto de la cúpula (sin aplanar) en ángulos de esfera: [theta] desde
  /// la cima, [phi] alrededor (0 adelante). [bump] la agranda.
  Vector3 domeAt(double theta, double phi, [double bump = 0]) {
    final s = math.sin(theta);
    return Vector3(
      (shellW + bump) * s * math.sin(phi),
      rimY + (topY - rimY + bump) * math.cos(theta),
      (shellL + bump) * s * math.cos(phi),
    );
  }
}
