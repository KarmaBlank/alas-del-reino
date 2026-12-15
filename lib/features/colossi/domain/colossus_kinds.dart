import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

import 'titan_forms.dart';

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
    baseScale: 1.25,
    baseShellW: 122,
    baseShellL: 168,
    baseRimY: 92,
    baseTopY: 200,
    basePlaza: 0.55,
  ),

  /// Guardaescarcha: caparazón más bajo y ancho, gris azulado, nieve en
  /// el lomo y agujas de cristal de hielo, con un claro de nieve arriba
  /// (§11.3).
  escarcha(
    'Guardaescarcha',
    baseScale: 1.15,
    baseShellW: 130,
    baseShellL: 160,
    baseRimY: 82,
    baseTopY: 178,
    basePlaza: 0.45,
  ),

  /// Arboleda andante: caparazón alto de corteza con un bosquecito de
  /// pinos encima y un claro en el medio (§11.3).
  arboleda(
    'Arboleda andante',
    baseScale: 1.1,
    baseShellW: 118,
    baseShellL: 165,
    baseRimY: 92,
    baseTopY: 210,
    basePlaza: 0.45,
  ),

  /// Cresta de piedra: larga y angosta, con una fila de lajas de roca a lo
  /// largo del lomo (§12.2).
  cresta(
    'Cresta de piedra',
    baseScale: 1.15,
    baseShellW: 95,
    baseShellL: 190,
    baseRimY: 90,
    baseTopY: 190,
    basePlaza: 0.4,
  ),

  /// Duna andante: muy baja y ancho, color arena, con matas secas.
  duna(
    'Duna andante',
    baseScale: 1.2,
    baseShellW: 150,
    baseShellL: 165,
    baseRimY: 78,
    baseTopY: 150,
    basePlaza: 0.5,
  ),

  /// Isla nadadora (mar): ancha y chata; asoma como una isla con pasto y
  /// rocas. Aletas.
  isla(
    'Isla nadadora',
    realm: TitanRealm.mar,
    baseFins: true,
    baseScale: 1.3,
    baseShellW: 160,
    baseShellL: 185,
    baseRimY: 80,
    baseTopY: 160,
    basePlaza: 0.55,
  ),

  /// Caracola errante (mar): caparazón en cono alto que asoma como un
  /// peñón. Aletas.
  caracola(
    'Caracola errante',
    realm: TitanRealm.mar,
    baseFins: true,
    baseCone: 0.85,
    baseScale: 1.2,
    baseShellW: 110,
    baseShellL: 120,
    baseRimY: 85,
    baseTopY: 260,
    basePlaza: 0.3,
  ),

  /// Manta de nubes (cielo): lomo angosto y bajo entre aletas enormes
  /// que baten por encima de él (prueba 2026-12-08: desde un lomo alto y
  /// ancho no se veían ni las aletas ni la cabeza; era una llanura gris).
  manta(
    'Manta de nubes',
    realm: TitanRealm.cielo,
    baseFins: true,
    baseScale: 1.2,
    baseShellW: 115,
    baseShellL: 150,
    baseRimY: 80,
    baseTopY: 118,
    basePlaza: 0.4,
  ),

  /// Ballena de viento (cielo): larga y alta, cola larga.
  ballena(
    'Ballena de viento',
    realm: TitanRealm.cielo,
    baseFins: true,
    baseScale: 1.15,
    baseShellW: 100,
    baseShellL: 210,
    baseRimY: 88,
    baseTopY: 185,
    basePlaza: 0.4,
  );

  const ColossusKind(
    this.baseLabel, {
    this.realm = TitanRealm.tierra,
    this.baseFins = false,
    this.baseCone = 0,
    required this.baseScale,
    required this.baseShellW,
    required this.baseShellL,
    required this.baseRimY,
    required this.baseTopY,
    required this.basePlaza,
  });

  /// El nombre de siempre.
  final String baseLabel;

  /// Tierra, mar o cielo (§12).
  final TitanRealm realm;

  /// Los valores de siempre (modo clásico, `colosales.md` §12.2).
  final bool baseFins;
  final double baseCone, baseScale, baseShellW, baseShellL, baseRimY;
  final double baseTopY, basePlaza;

  /// La forma de ahora: la del planeta (`fauna_por_planeta.md` §7) o la
  /// de siempre en modo clásico.
  TitanForm get form => TitanForms.of(this);

  /// El nombre que se muestra (en un planeta generado, el de la semilla).
  String get label => form.name;

  /// Las medidas del esqueleto.
  ColossusDims get dims => form.dims;

  /// Aletas (paletas chatas) en vez de patas con pie (mar y cielo).
  bool get fins => form.fins;

  /// Caparazón: 0 cúpula, 1 cono (§12.2).
  double get cone => form.cone;

  /// Tamaño respecto de las medidas base de `ColossusShape`.
  double get scale => form.scale;

  /// Caparazón en el marco del cuerpo a escala 1 (suelo en y = 0):
  /// semiejes de costado y de largo, altura del borde y de la cima.
  double get shellW => form.shellW;
  double get shellL => form.shellL;
  double get rimY => form.rimY;
  double get topY => form.topY;

  /// Radio de la plaza plana de lo alto, como fracción del caparazón (0:
  /// sin plaza).
  double get plaza => form.plaza;

  /// Alto total (u), ya escalado: el de la marcha (`ColossusGait.land`).
  double get height => topY * scale;

  /// Medio ancho para los desvíos (u, escalado): el pie más afuera.
  double get halfWidth => math.max(140.0, shellW + 20) * scale;

  /// Alto del caparazón (0–1 sobre el borde) a la fracción radial [u]:
  /// cúpula, o cono con [cone].
  double profile(double u) {
    final dome = _round(u);
    return cone == 0 ? dome : dome * (1 - cone) + (1 - u) * cone;
  }

  /// La cúpula (`backPower` 2) o un lomo más chato de costados empinados
  /// (`fauna_por_planeta.md` §7.1).
  double _round(double u) {
    final p = form.backPower;
    final uu = p == 2 ? u * u : math.pow(u.abs(), p).toDouble();
    return math.sqrt(math.max(0.0, 1 - uu));
  }

  /// Altura de la plaza (marco del cuerpo, escala 1).
  double get plazaY => rimY + (topY - rimY) * profile(plaza);

  /// Los de mar: el agua en el marco del cuerpo ya escalado (la plaza
  /// asoma 5 u; el cangrejo lleva la isla alta, sobre su caparazón).
  double get waterY =>
      plazaY * scale -
      (form.archetype == TitanArchetype.islandCrab && form.generated ? 48 : 5);

  /// Las especies de [realm], en orden.
  /// (En un planeta generado, solo las que tiene: `TitanForms.kindsOf`.)
  static List<ColossusKind> of(TitanRealm realm) => TitanForms.kindsOf(realm);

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
  double radial(double x, double z) {
    final w = shellW * form.widthAt(z);
    return math.sqrt((x / w) * (x / w) + (z / shellL) * (z / shellL));
  }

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
    var c = math.cos(theta);
    // Lomo chato (§7.1): la misma altura que [profile] sobre el borde.
    if (c >= 0 && form.backPower != 2) c = _round(s);
    // El cono, solo sobre el borde (lo de abajo sigue la cúpula).
    final h = cone == 0 || c < 0 ? c : c * (1 - cone) + (1 - s) * cone;
    final z = (shellL + bump) * s * math.cos(phi);
    return Vector3(
      (shellW * form.widthAt(z * shellL / (shellL + bump)) + bump) *
          s *
          math.sin(phi),
      rimY + (topY - rimY + bump) * h,
      z,
    );
  }
}
