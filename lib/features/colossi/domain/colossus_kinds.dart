import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

/// Los tres reinos de los titanes (`colosales.md` §12). El nombre va al
/// guardado: no renombrar.
enum TitanRealm { tierra, mar, cielo }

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
  /// el lomo y agujas de cristal de hielo, con un claro de nieve arriba
  /// (§11.3).
  escarcha(
    'Guardaescarcha',
    scale: 1.15,
    shellW: 130,
    shellL: 160,
    rimY: 82,
    topY: 178,
    plaza: 0.45,
  ),

  /// Arboleda andante: caparazón alto de corteza con un bosquecito de
  /// pinos encima y un claro en el medio (§11.3).
  arboleda(
    'Arboleda andante',
    scale: 1.1,
    shellW: 118,
    shellL: 165,
    rimY: 92,
    topY: 210,
    plaza: 0.45,
  ),

  /// Cresta de piedra: larga y angosta, con una fila de lajas de roca a lo
  /// largo del lomo (§12.2).
  cresta(
    'Cresta de piedra',
    scale: 1.15,
    shellW: 95,
    shellL: 190,
    rimY: 90,
    topY: 190,
    plaza: 0.4,
  ),

  /// Duna andante: muy baja y ancho, color arena, con matas secas.
  duna(
    'Duna andante',
    scale: 1.2,
    shellW: 150,
    shellL: 165,
    rimY: 78,
    topY: 150,
    plaza: 0.5,
  ),

  /// Isla nadadora (mar): ancha y chata; asoma como una isla con pasto y
  /// rocas. Aletas.
  isla(
    'Isla nadadora',
    realm: TitanRealm.mar,
    fins: true,
    scale: 1.3,
    shellW: 160,
    shellL: 185,
    rimY: 80,
    topY: 160,
    plaza: 0.55,
  ),

  /// Caracola errante (mar): caparazón en cono alto que asoma como un
  /// peñón. Aletas.
  caracola(
    'Caracola errante',
    realm: TitanRealm.mar,
    fins: true,
    cone: 0.85,
    scale: 1.2,
    shellW: 110,
    shellL: 120,
    rimY: 85,
    topY: 260,
    plaza: 0.3,
  ),

  /// Manta de nubes (cielo): lomo angosto y bajo entre aletas enormes
  /// que baten por encima de él (prueba 2026-12-08: desde un lomo alto y
  /// ancho no se veían ni las aletas ni la cabeza; era una llanura gris).
  manta(
    'Manta de nubes',
    realm: TitanRealm.cielo,
    fins: true,
    scale: 1.2,
    shellW: 115,
    shellL: 150,
    rimY: 80,
    topY: 118,
    plaza: 0.4,
  ),

  /// Ballena de viento (cielo): larga y alta, cola larga.
  ballena(
    'Ballena de viento',
    realm: TitanRealm.cielo,
    fins: true,
    scale: 1.15,
    shellW: 100,
    shellL: 210,
    rimY: 88,
    topY: 185,
    plaza: 0.4,
  );

  const ColossusKind(
    this.label, {
    this.realm = TitanRealm.tierra,
    this.fins = false,
    this.cone = 0,
    required this.scale,
    required this.shellW,
    required this.shellL,
    required this.rimY,
    required this.topY,
    required this.plaza,
  });

  final String label;

  /// Tierra, mar o cielo (§12).
  final TitanRealm realm;

  /// Aletas (paletas chatas) en vez de patas con pie (mar y cielo).
  final bool fins;

  /// Caparazón: 0 cúpula, 1 cono (§12.2).
  final double cone;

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
  double get halfWidth => math.max(140.0, shellW + 20) * scale;

  /// Alto del caparazón (0–1 sobre el borde) a la fracción radial [u]:
  /// cúpula, o cono con [cone].
  double profile(double u) {
    final dome = math.sqrt(math.max(0.0, 1 - u * u));
    return cone == 0 ? dome : dome * (1 - cone) + (1 - u) * cone;
  }

  /// Altura de la plaza (marco del cuerpo, escala 1).
  double get plazaY => rimY + (topY - rimY) * profile(plaza);

  /// Las especies de [realm], en orden.
  static List<ColossusKind> of(TitanRealm realm) =>
      [for (final k in values) if (k.realm == realm) k];

  /// Solo la tortuga lleva el pueblo del lomo (§10).
  bool get hasTown => this == ColossusKind.tortuga;

  /// La piedra del lomo (§11.2), en el marco del cuerpo ya escalado: al
  /// frente de la plaza, sobre las losas.
  Vector3 get stone =>
      Vector3(0, plazaY * scale, shellL * plaza * 0.75 * scale);

  /// El centro de la obra del lomo (§11.3), en el marco del cuerpo ya
  /// escalado: detrás del pueblo en la tortuga, al centro en los otros.
  Vector3 get baseCenter =>
      Vector3(0, plazaY * scale, hasTown ? -shellL * plaza * 0.4 * scale : 0);

  /// Si (x, z) del marco del cuerpo ya escalado cae en lo plano de la
  /// plaza (con un margen al borde).
  bool onPlaza(double x, double z) =>
      plaza > 0 && radial(x / scale, z / scale) <= plaza * 0.95;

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
    final dome = rimY + (topY - rimY) * profile(u);
    return plaza > 0 ? math.min(dome, plazaY) : dome;
  }

  /// Punto de la cúpula (sin aplanar) en ángulos de esfera: [theta] desde
  /// la cima, [phi] alrededor (0 adelante). [bump] la agranda.
  Vector3 domeAt(double theta, double phi, [double bump = 0]) {
    final s = math.sin(theta);
    final c = math.cos(theta);
    // El cono, solo sobre el borde (lo de abajo sigue la cúpula).
    final h = cone == 0 || c < 0 ? c : c * (1 - cone) + (1 - s) * cone;
    return Vector3(
      (shellW + bump) * s * math.sin(phi),
      rimY + (topY - rimY + bump) * h,
      (shellL + bump) * s * math.cos(phi),
    );
  }
}
