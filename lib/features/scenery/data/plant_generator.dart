import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

import 'branch_skeleton.dart';
import 'cluster_geometry.dart';
import 'bush_geometry.dart';
import 'leaf_atlas.dart';
import 'leaf_geometry.dart';
import 'mesh_arrays.dart';
import 'tree_geometry.dart';
import 'ww_flora.dart';

/// Árboles y arbustos de la escenografía v2 (`scenery_v2.md` §2–§3).
///
/// Cada especie tiene [plantVariantsPerKind] variantes hechas una vez
/// desde la semilla del mundo; cada planta del mundo es una instancia de
/// una (giro, escala, tono).
///
/// - **Ramas**: colonización de espacio (puntos de atracción dentro de la
///   forma de copa; el tronco crece hacia ellos y se ramifica), tubos que
///   se afinan con la regla de Leonardo.
/// - **Copa** (`scenery_v2.md` §12): racimos de hojas en tarjetas de doble
///   cara, recortadas en el shader con borde de hoja ([leafKeeps]),
///   sobre la superficie de unas masas (elipsoides en las puntas de las
///   ramas). Todas llevan la normal de la copa entera, así la luz pinta
///   un degradado suave como en la referencia del dueño. El pino pone
///   ramas de agujas en pisos; el sauce, cortinas que cuelgan.
/// - Medidas en u, con el pie del tronco en el origen e y hacia arriba.
enum PlantKind {
  tallForest,
  oak,
  pine,
  birch,
  willow,
  roundBush,
  berryBush,
  fern,
  dryBush,

  /// Tronco caído del sotobosque (`scenery_v2.md` §16.3).
  log;

  bool get isTree => index <= PlantKind.willow.index;
}

/// Variantes por especie (`scenery_v2.md` §13): cada variante es un
/// dibujo más por cuadro y por pase, así que solo los árboles que forman
/// el dosel (árbol alto y pino) tienen dos; el resto, una. La variedad la
/// dan el giro, el estirado y el tono de cada instancia.
int plantVariantsOf(PlantKind kind) =>
    kind == PlantKind.tallForest || kind == PlantKind.pine ? 2 : 1;

final List<int> _firstPrototype = () {
  final out = <int>[];
  var n = 0;
  for (final k in PlantKind.values) {
    out.add(n);
    n += plantVariantsOf(k);
  }
  return out..add(n);
}();

/// Índice de prototipo de la variante [variant] de [kind] (primero todos
/// los árboles, luego las matas).
int plantPrototype(PlantKind kind, int variant) =>
    _firstPrototype[kind.index] + variant;

/// Cuántos prototipos hay en total y cuántos son árboles.
int get plantPrototypeCount => _firstPrototype.last;
int get treePrototypeCount => _firstPrototype[PlantKind.roundBush.index];

/// Hasta dónde llega el **fuste** del prototipo [proto] de la semilla
/// [seed], como fracción de su alto (`recursos.md` §5.11.2): lo que mide
/// el tronco caído. En los de hoja, el tronco pelado hasta donde empieza
/// la copa. El pino tiene ramas desde abajo: su fuste es el tronco que
/// llega hasta cerca de la punta ([pineStemShare]).
double plantStemShare(int seed, int proto) {
  final kind = plantKindOf(proto);
  if (kind == PlantKind.pine) return pineStemShare;
  final variant = proto - _firstPrototype[kind.index];
  if (kind == PlantKind.oak) {
    final m = measurePlant(kind, seed, variant);
    return ((m.crownCenter.y - m.crownRadii.y) / m.height).clamp(0.1, 1.0);
  }
  final rng = math.Random(seed * 31337 + kind.index * 7907 + variant * 613);
  final s = _specFor(kind, rng, variant);
  if (s.height <= 0) return 1;
  final crownLow = s.crownCenter.y - s.crownRadii.y;
  return (crownLow / s.height).clamp(0.1, 1.0);
}

/// El fuste del pino: hasta ahí llega su tronco (más arriba, solo la
/// punta de ramas). Medido en sus mallas: 0,81–0,84 del alto.
const pineStemShare = 0.8;

/// La especie del prototipo [proto].
PlantKind plantKindOf(int proto) {
  for (final k in PlantKind.values.reversed) {
    if (proto >= _firstPrototype[k.index]) return k;
  }
  return PlantKind.values.first;
}

/// Una variante: [lod0] completa, [lod1] simple; medidas sin la escala de
/// la instancia.
class PlantVariant {
  PlantVariant({
    required this.kind,
    required this.lod0,
    required this.lod1,
    required this.height,
    required this.trunkRadius,
    required this.crownCenter,
    required this.crownRadii,
    required this.boundsCenter,
    required this.boundsRadius,
    required this.berries,
    this.berryMesh,
    this.masses = 0,
    this.tiers = 0,
  });

  final PlantKind kind;
  final MeshArrays lod0, lod1;

  /// Alto total y radio del tronco al pie.
  final double height, trunkRadius;

  /// Elipsoide que envuelve la copa (para chocar y para el musgo de luz).
  final Vector3 crownCenter, crownRadii;

  /// Esfera que envuelve toda la planta (para el impostor).
  final Vector3 boundsCenter;
  final double boundsRadius;
  final bool berries;

  /// La fruta de la mata de bayas, aparte de [lod0] (`recursos.md`
  /// §5.7.1): se dibuja en su propia capa para que se vaya al sacudir la
  /// mata y vuelva al día siguiente. Null: sin fruta.
  final MeshArrays? berryMesh;

  /// Masas de la copa (hoja ancha, §16.1) y pisos (pino, §16.2).
  final int masses, tiers;
}

/// Todas las variantes de todas las especies, en orden de
/// [plantPrototype].
List<PlantVariant> buildPlantVariants(int seed) => [
  for (final k in PlantKind.values)
    for (var v = 0; v < plantVariantsOf(k); v++) buildPlant(k, seed, v),
];

/// Una variante de [kind] (determinista por [seed] y [variant]).
PlantVariant buildPlant(PlantKind kind, int seed, int variant) {
  if (kind == PlantKind.oak) return _cardOak(seed, variant);
  if (kind == PlantKind.pine && wwPineInGame) return _wwPine(seed, variant);
  final rng = math.Random(seed * 31337 + kind.index * 7907 + variant * 613);
  final spec = _specFor(kind, rng, variant);
  if (kind == PlantKind.roundBush && rosetteBushInGame) {
    return _rosetteBush(spec, seed, variant);
  }
  if (isDomeBush(kind)) {
    return _rosetteBush(spec, seed, variant, oakStyle: true, kind: kind);
  }
  return _Grower(kind, spec, rng, seed ^ (kind.index << 8) ^ variant).grow();
}

/// Medidas de una variante sin armar su malla (para la colisión y el
/// reparto, que se arman parche por parche): las mismas que da
/// [buildPlant], salvo que el alto es el de la especie y no el medido.
({double height, double trunkRadius, Vector3 crownCenter, Vector3 crownRadii})
    measurePlant(PlantKind kind, int seed, int variant) {
  if (kind == PlantKind.oak) {
    final s = SkeletonParams.oakCards;
    return (
      height: s.height,
      trunkRadius: _oakTrunk(seed, variant),
      crownCenter: s.crownCenter.clone(),
      crownRadii: s.crownRadii.clone(),
    );
  }
  final rng = math.Random(seed * 31337 + kind.index * 7907 + variant * 613);
  final s = _specFor(kind, rng, variant);
  return (
    height: s.height,
    trunkRadius: s.trunkRadius,
    crownCenter: s.crownCenter,
    crownRadii: s.crownRadii,
  );
}

// --- Roble de planos (§26.5) ----------------------------------------------

/// El atlas de matas del roble: uno por proceso (es determinista).
final ClumpAtlas oakClumpAtlas = buildClumpAtlas(LeafKind.oak);

/// Mata redonda en el lenguaje del roble (§3.15): matas del LOD0 y su
/// ancho (× alto).
const wwBushClumps = 36;
const wwBushClumpWidth = 0.42;

/// Cuánto más grande que la mata de la ficha (§3.15).
const wwBushScale = 1.35;

/// La cúpula WW en el juego (§3.15). Apagada (el dueño, 2026-12-17: la
/// ve de otro estilo que el pino; prefiere la mata de antes): la mata
/// redonda y la de bayas vuelven a la de `_Grower`, con sus bayas.
const wwDomeBush = false;

/// Si [kind] se dibuja como la cúpula WW (su huella, su hundido y su
/// fruta son los de la cúpula).
bool isDomeBush(PlantKind kind) =>
    wwDomeBush && (kind == PlantKind.roundBush || kind == PlantKind.berryBush);

/// Roble simplificado (§3.15): hojas sueltas, tope de matas del LOD0 y su
/// ancho (antes 400, 70 y 1,0).
const oakSingleLeaves = 90, oakClumps0 = 44;
const oakClumpSize0 = 1.35;

/// El atlas de las tarjetas y matas de la escenografía: el del roble, que
/// también lleva las frondas de cuchillas del pino (§3.15).
ClumpAtlas get sceneryAtlas => oakClumpAtlas;

/// El pino del juego: el de estilo Wind Waker (§3.15 de
/// vegetacion_matematica.md, elegido por el dueño el 2026-12-16), con las
/// medidas de su especie (colisión y reparto no cambian).
PlantVariant _wwPine(int seed, int variant) {
  final m = measurePlant(PlantKind.pine, seed, variant);
  // El tronco y las raíces del pino de §3.11 (la tala los corta).
  final rng = math.Random(seed * 31337 + PlantKind.pine.index * 7907 + variant * 613);
  final old = _Grower(PlantKind.pine, _specFor(PlantKind.pine, rng, variant),
          rng, seed ^ (PlantKind.pine.index << 8) ^ variant, trunkOnly: true)
      .grow();
  final mesh = buildWwPine(seed * 31 + variant, oakClumpAtlas,
      height: m.height, trunk: (lod0: _barkOnly(old.lod0), lod1: _barkOnly(old.lod1)));
  final (center, radius) = _Grower._bounds(mesh.lod0);
  return PlantVariant(
    kind: PlantKind.pine,
    lod0: mesh.lod0,
    lod1: mesh.lod1,
    height: m.height,
    trunkRadius: m.trunkRadius,
    crownCenter: m.crownCenter,
    crownRadii: m.crownRadii,
    boundsCenter: center,
    boundsRadius: radius,
    berries: false,
    tiers: 7,
  );
}

/// El pino facetado (§3.16 de vegetacion_matematica.md, etapa 1; todavía
/// fuera del juego): el mismo tronco, los mismos pisos y las mismas
/// frondas que el pino de §3.11, cada fronda en placas facetadas.
PlantVariant buildFacetPine(int seed, int variant) =>
    buildFacetPlant(PlantKind.pine, seed, variant);

/// Un árbol de `_Grower` (pino, abedul, tallForest, sauce) con la copa
/// facetada (§3.16): el mismo esqueleto y las mismas masas que el de
/// tarjetas, que la tala corta igual.
PlantVariant buildFacetPlant(PlantKind kind, int seed, int variant) {
  final rng = math.Random(seed * 31337 + kind.index * 7907 + variant * 613);
  return _Grower(kind, _specFor(kind, rng, variant), rng,
          seed ^ (kind.index << 8) ^ variant, facets: true)
      .grow();
}

/// Solo la corteza de [m] (troncos y ramas): la madera de los árboles WW.
MeshArrays _barkOnly(MeshArrays m) {
  final b = MeshBuilder();
  final map = <int, int>{};
  int at(int i) => map.putIfAbsent(
      i,
      () => b.vertex(m.position(i), m.normal(i),
          Vector3(m.colors[i * 4], m.colors[i * 4 + 1], m.colors[i * 4 + 2]),
          m.colors[i * 4 + 3],
          u: m.uvs[i * 2], v: m.uvs[i * 2 + 1]));
  for (var k = 0; k < m.indices.length; k += 3) {
    final i0 = m.indices[k];
    if ((m.colors[i0 * 4 + 3] - SurfaceMark.bark).abs() > 0.01) continue;
    b.triangle(at(i0), at(m.indices[k + 1]), at(m.indices[k + 2]));
  }
  return b.build();
}

int _oakSeed(int seed, int variant) => seed * 31 + variant * 7 + 3;

final _oakTrunks = <int, double>{};

/// Radio del tronco del roble a ras del suelo (el del esqueleto, sin
/// armar malla).
double _oakTrunk(int seed, int variant) => _oakTrunks.putIfAbsent(
    _oakSeed(seed, variant),
    () => trunkRadiusAt(
        growSkeleton(SkeletonParams.oakCards, _oakSeed(seed, variant)), groundRingHeight));

/// El roble nuevo (§26.5): esqueleto, madera podada y copa de planos con
/// el atlas de matas. Las medidas son las de [measurePlant].
PlantVariant _cardOak(int seed, int variant) {
  if (wwOakInGame) return _wwOak(seed, variant);
  // Simplificado hacia el lenguaje WW (§3.15 de vegetacion_matematica.md):
  // la misma estructura, menos hojas sueltas y matas más grandes.
  final t = buildCardTree(_oakSeed(seed, variant), oakClumpAtlas,
      singleLeaves: oakSingleLeaves, maxClumps0: oakClumps0, size0: oakClumpSize0);
  final m = measurePlant(PlantKind.oak, seed, variant);
  final (center, radius) = _Grower._bounds(t.lod0.mesh);
  return PlantVariant(
    kind: PlantKind.oak,
    lod0: t.lod0.mesh,
    lod1: t.lod1.mesh,
    height: m.height,
    trunkRadius: m.trunkRadius,
    crownCenter: m.crownCenter,
    crownRadii: m.crownRadii,
    boundsCenter: center,
    boundsRadius: radius,
    berries: false,
    masses: crownMasses(t.skeleton).length,
  );
}

/// El roble WW en el juego (§3.15): en el lenguaje del pino WW. Apagado
/// hasta que el dueño lo vea (prototipo del 2026-12-17).
const wwOakInGame = false;

/// El roble WW (§3.15): la madera del roble de planos (el mismo esqueleto:
/// la tala corta el mismo tronco) y, en cada masa de su copa, pisos de
/// frondas de cuchillas como el pino WW ([buildWwOakCrown]).
PlantVariant wwOakVariant(int seed, int variant) => _wwOak(seed, variant);

PlantVariant _wwOak(int seed, int variant) {
  final t = buildCardTree(_oakSeed(seed, variant), oakClumpAtlas,
      singleLeaves: oakSingleLeaves, maxClumps0: oakClumps0, size0: oakClumpSize0);
  final m = measurePlant(PlantKind.oak, seed, variant);
  final masses = crownMasses(t.skeleton);
  final mesh = buildWwOakDomes(seed * 31 + variant, oakClumpAtlas,
      masses: [for (final k in masses) (center: k.center, radius: k.radius, out: k.out)],
      wood: (lod0: _barkOnly(t.lod0.mesh), lod1: _barkOnly(t.lod1.mesh)));
  final (center, radius) = _Grower._bounds(mesh.lod0);
  return PlantVariant(
    kind: PlantKind.oak,
    lod0: mesh.lod0,
    lod1: mesh.lod1,
    height: m.height,
    trunkRadius: m.trunkRadius,
    crownCenter: m.crownCenter,
    crownRadii: m.crownRadii,
    boundsCenter: center,
    boundsRadius: radius,
    berries: false,
    masses: masses.length,
  );
}

/// Interruptor del arbusto de rosetas (§3.14): en pausa desde el
/// 2026-12-16 mientras el dueño elige entre este look y el de Wind Waker
/// (§3.15). Apagado, la mata redonda es la de antes.
const rosetteBushInGame = false;

/// El arbusto redondo de rosetas (`vegetacion_matematica.md` §3.14): las
/// medidas de su especie y la malla de `buildRosetteBush`. La caja suma
/// media mata (las matas se abren en el shader).
/// [oakStyle]: la mata en el lenguaje del roble simplificado (§3.15): las
/// matas del atlas del roble, pocas y grandes, con sus colores, sobre el
/// mismo núcleo oscuro. Va en la capa de las matas (atlas de la escena).
/// [kind]: la de bayas lleva además su fruta sobre la cúpula
/// (`buildDomeBerries`, `recursos.md` §5.7.1).
PlantVariant _rosetteBush(_Spec s, int seed, int variant,
    {bool oakStyle = false, PlantKind kind = PlantKind.roundBush}) {
  final b = oakStyle
      ? buildRosetteBush(seed * 613 + variant,
          // Una cúpula (la de WW): más grande que la mata de la ficha, con
          // matas más chicas y más (el borde se lee redondo, no pinchudo).
          height: s.height * wwBushScale,
          count: wwBushClumps,
          count1: 11,
          width: wwBushClumpWidth * s.height * wwBushScale,
          width1: 0.7 * s.height * wwBushScale,
          atlas: oakClumpAtlas,
          // Los del roble, más claros: la mata es baja y el núcleo, la
          // oclusión (0,6 abajo) y la sombra la oscurecían; arriba, lima
          // al sol.
          low: Vector3(0.74, 0.88, 0.7) * 1.1,
          high: Vector3(1.45, 1.42, 0.86),
          core: Vector3(0.32, 0.5, 0.27),
          grounded: true)
      : buildRosetteBush(seed * 613 + variant, height: s.height);
  final (center, radius) = _Grower._bounds(b.lod0);
  final berries = kind == PlantKind.berryBush;
  return PlantVariant(
    kind: kind,
    lod0: b.lod0,
    lod1: b.lod1,
    height: s.height,
    trunkRadius: s.trunkRadius,
    crownCenter: s.crownCenter,
    crownRadii: s.crownRadii,
    boundsCenter: center,
    boundsRadius: radius + 0.3 * s.height,
    berries: berries,
    berryMesh: berries
        ? buildDomeBerries(seed * 613 + variant,
            height: oakStyle ? s.height * wwBushScale : s.height)
        : null,
  );
}

// --- Especies -----------------------------------------------------------

class _Spec {
  _Spec({
    required this.height,
    required this.trunkRadius,
    required this.trunkTop,
    required this.crownCenter,
    required this.crownRadii,
    required this.attractors,
    required this.step,
    required this.influence,
    required this.kill,
    required this.blob,
    required this.blobFlat,
    required this.minBranch,
    required this.dark,
    required this.light,
    required this.bark,
    this.lean = 0,
    this.maxBranches = 70,
    this.twist = 0.03,
    double? card,
  }) : card = card ?? blob * 0.75;

  final double height, trunkRadius, trunkTop;
  final Vector3 crownCenter, crownRadii;
  final int attractors;
  final double step, influence, kill, blob, blobFlat, minBranch, lean;
  final Vector3 dark, light, bark;
  final int maxBranches;

  /// Cuánto se tuerce el tronco (u por u de alto) y medio lado de un
  /// racimo de hojas.
  final double twist, card;
}

_Spec _specFor(PlantKind kind, math.Random rng, int variant) {
  double between(double a, double b) => a + (b - a) * rng.nextDouble();
  Vector3 hue(Vector3 c) => c * between(0.9, 1.1);
  switch (kind) {
    case PlantKind.tallForest:
      final h = between(9, 14), r = between(2.5, 3.5);
      return _Spec(
        height: h, trunkRadius: between(0.16, 0.21), trunkTop: 0.4 * h,
        crownCenter: Vector3(0, 0.67 * h, 0),
        crownRadii: Vector3(r, 0.33 * h, r * between(0.85, 1)),
        attractors: 260, step: 0.45, influence: 3.0, kill: 0.7,
        blob: 1.05, blobFlat: 0.8, minBranch: 0.05,
        // §17: verde vivo y saturado; tronco marrón rojizo.
        dark: hue(Vector3(0.012, 0.13, 0.05)), light: hue(Vector3(0.07, 0.5, 0.12)),
        bark: Vector3(0.34, 0.13, 0.07), lean: 0.04, twist: 0.12, card: 0.8,
      );
    case PlantKind.oak:
      // §17: copa redonda sobre un tronco delgado y algo curvo.
      final h = between(5.5, 8), r = between(2.6, 3.6);
      return _Spec(
        height: h, trunkRadius: between(0.19, 0.25), trunkTop: 0.34 * h,
        crownCenter: Vector3(0, 0.6 * h, 0),
        crownRadii: Vector3(r, 0.37 * h, r * between(0.85, 1)),
        attractors: 230, step: 0.4, influence: 2.8, kill: 0.6,
        blob: 1.15, blobFlat: 0.75, minBranch: 0.05,
        dark: hue(Vector3(0.015, 0.15, 0.05)), light: hue(Vector3(0.09, 0.55, 0.12)),
        bark: Vector3(0.36, 0.15, 0.08), lean: 0.12, twist: 0.24,
        card: 0.85,
      );
    case PlantKind.pine:
      // §16.2: la variante 0 alta y derecha; la 1 más baja y torcida.
      final crooked = variant.isOdd;
      final h = crooked ? between(6, 9) : between(8, 12);
      // §24.2: altos y angostos, como la referencia (antes 2,1–2,9).
      // §25 (la foto del dueño): cono de base ancha, ~0,45 del alto.
      final r = h * between(0.2, 0.24);
      return _Spec(
        height: h, trunkRadius: between(0.15, 0.2), trunkTop: 0.9 * h,
        crownCenter: Vector3(0, 0.52 * h, 0),
        crownRadii: Vector3(r, 0.42 * h, r),
        attractors: 0, step: 0.5, influence: 0, kill: 0,
        blob: 0, blobFlat: 0.3, minBranch: 0.05,
        // §17: verde vivo algo más hondo y frío que la hoja ancha.
        // §25: verde hondo, menos frío.
        // §25 (la foto del dueño): verde grisáceo apagado y suave.
        dark: hue(Vector3(0.08, 0.19, 0.1)), light: hue(Vector3(0.34, 0.55, 0.3)),
        // §3.11 (tanda del 2026-12-16: gris azulado y plano se leía como
        // piedra): corteza castaña, con variación por tramo.
        bark: Vector3(0.4, 0.26, 0.16),
        // §25: rectos (≤ 3°); el torcido apenas.
        lean: crooked ? 0.03 : 0.01, twist: crooked ? 0.05 : 0.02,
      );
    case PlantKind.birch:
      final h = between(6, 9), r = between(1.25, 1.75);
      return _Spec(
        height: h, trunkRadius: between(0.1, 0.13), trunkTop: 0.42 * h,
        crownCenter: Vector3(0, 0.68 * h, 0),
        crownRadii: Vector3(r, 0.3 * h, r),
        attractors: 130, step: 0.35, influence: 1.8, kill: 0.45,
        blob: 0.6, blobFlat: 0.85, minBranch: 0.03,
        dark: hue(Vector3(0.03, 0.18, 0.06)), light: hue(Vector3(0.14, 0.58, 0.13)),
        bark: Vector3(0.75, 0.73, 0.68), lean: 0.05, twist: 0.06,
        card: 0.5,
      );
    case PlantKind.willow:
      final h = between(5, 7), r = between(3, 4);
      return _Spec(
        height: h, trunkRadius: between(0.25, 0.32), trunkTop: 0.45 * h,
        crownCenter: Vector3(0, 0.74 * h, 0),
        crownRadii: Vector3(r, 0.24 * h, r),
        attractors: 180, step: 0.4, influence: 2.6, kill: 0.6,
        blob: 0.8, blobFlat: 0.7, minBranch: 0.05,
        dark: hue(Vector3(0.03, 0.17, 0.07)), light: hue(Vector3(0.12, 0.5, 0.15)),
        bark: Vector3(0.32, 0.16, 0.09), lean: 0.18, twist: 0.15, card: 0.6,
      );
    case PlantKind.roundBush:
    case PlantKind.berryBush:
      final h = between(0.6, 1.0);
      return _Spec(
        height: h, trunkRadius: 0, trunkTop: 0,
        // §24.3: una cúpula (la mata entera se sombrea como una bola).
        crownCenter: Vector3(0, 0.42 * h, 0),
        crownRadii: Vector3(0.62 * h, 0.52 * h, 0.62 * h),
        attractors: 0, step: 0, influence: 0, kill: 0,
        blob: 0.36 * h, blobFlat: 0.8, minBranch: 0,
        // §25: densos y oscuros, como la referencia.
        dark: hue(Vector3(0.03, 0.16, 0.06)), light: hue(Vector3(0.36, 0.74, 0.2)),
        bark: Vector3(0.2, 0.15, 0.1),
      );
    case PlantKind.fern:
      final h = between(0.35, 0.55);
      return _Spec(
        height: h, trunkRadius: 0, trunkTop: 0,
        crownCenter: Vector3(0, 0.5 * h, 0),
        crownRadii: Vector3(1.4 * h, 0.6 * h, 1.4 * h),
        attractors: 0, step: 0, influence: 0, kill: 0,
        blob: 0.42 * h, blobFlat: 0.45, minBranch: 0,
        dark: hue(Vector3(0.03, 0.18, 0.05)), light: hue(Vector3(0.1, 0.5, 0.1)),
        bark: Vector3(0.2, 0.15, 0.1),
      );
    case PlantKind.dryBush:
      final h = between(0.5, 0.8);
      return _Spec(
        height: h, trunkRadius: 0.02, trunkTop: 0.08,
        crownCenter: Vector3(0, 0.5 * h, 0),
        crownRadii: Vector3(0.55 * h, 0.45 * h, 0.55 * h),
        attractors: 70, step: 0.07, influence: 0.4, kill: 0.09,
        blob: 0, blobFlat: 1, minBranch: 0.003,
        dark: Vector3.zero(), light: Vector3.zero(),
        bark: hue(Vector3(0.42, 0.33, 0.18)), maxBranches: 36,
      );
    case PlantKind.log:
      // Acostado a lo largo de x: [crownRadii].x es medio largo.
      final len = between(2.2, 3.2), rad = between(0.18, 0.26);
      return _Spec(
        height: rad * 2, trunkRadius: rad, trunkTop: 0,
        crownCenter: Vector3(0, rad, 0),
        crownRadii: Vector3(len / 2, rad, rad),
        attractors: 0, step: 0, influence: 0, kill: 0,
        blob: rad, blobFlat: 1, minBranch: 0,
        // El musgo de encima.
        dark: hue(Vector3(0.03, 0.14, 0.04)), light: hue(Vector3(0.09, 0.42, 0.1)),
        bark: hue(Vector3(0.33, 0.15, 0.08)), card: rad * 1.1,
      );
  }
}

// --- Crecimiento ---------------------------------------------------------

/// Una pieza facetada de la copa (§3.16): dónde, sus vértices de cerca
/// y de lejos (relativos), color, fase y peso del vaivén.
/// Una tira del sauce (§3.16 e2): de dónde cuelga, largo, ancho, hacia
/// afuera, color, fase del vaivén y giro de sus caras.
class _Strand {
  _Strand(this.top, this.len, this.width, this.outward, this.color, this.phase,
      this.twist);
  final Vector3 top;
  final double len, width;
  final Vector3 outward, color;
  final double phase, twist;
}

class _Facet {
  _Facet(this.at, this.fine, this.coarse, this.color, this.phase, this.weight,
      {this.curtain = false, this.step = 0});
  final Vector3 at;
  final List<Vector3> fine, coarse;
  final Vector3 color;
  final double phase, weight;

  /// De una cortina de sauce, y cuál de arriba abajo.
  final bool curtain;
  final int step;
}

class _Blob {
  _Blob(this.c, this.r,
      {this.curtain = false, this.core = false, this.loose = false});
  final Vector3 c, r;

  /// Cortina de sauce (tiras que cuelgan).
  final bool curtain;

  /// Núcleo de la copa: tapa el cielo del centro; pocas tarjetas y sin
  /// luz propia.
  final bool core;

  /// Mata suelta del borde (silueta irregular).
  final bool loose;

  /// Normal del elipsoide en [q].
  Vector3 normalAt(Vector3 q) {
    final n = Vector3((q.x - c.x) / (r.x * r.x), (q.y - c.y) / (r.y * r.y),
        (q.z - c.z) / (r.z * r.z));
    if (n.length2 < 1e-10) return Vector3(0, 1, 0);
    return n..normalize();
  }
}

/// Una tangente cualquiera a [n].
Vector3 tangentTo(Vector3 n) =>
    n.cross(n.y.abs() < 0.9 ? Vector3(0, 1, 0) : Vector3(1, 0, 0))..normalize();

class _Grower {
  _Grower(this.kind, this.s, this.rng, this.noiseSeed,
      {this.trunkOnly = false, this.facets = false});

  final PlantKind kind;

  /// Solo el tronco y las ramas (el pino WW pone sus frondas, §3.15).
  final bool trunkOnly;

  /// Copa de piezas facetadas en vez de tarjetas (§3.16 de
  /// vegetacion_matematica.md; por ahora solo el pino).
  final bool facets;
  final _Spec s;
  final math.Random rng;
  final int noiseSeed;

  // Esqueleto: posición, padre y radio de cada nodo.
  final _px = <double>[], _py = <double>[], _pz = <double>[];
  final _parent = <int>[];
  final _radius = <double>[];
  final _blobs = <_Blob>[];

  /// Pino: ramas de cada piso (pie, medio, punta, radio del piso, piso) y
  /// los pisos (alto, radio, nodo del tronco).
  final _pineBranches = <(Vector3, Vector3, Vector3, double, int)>[];
  final _pineTierLevels = <(double, double, int)>[];
  var _pineTrunkTop = -1;

  /// Puntas de rama dentro de la copa (las cortinas del sauce cuelgan de
  /// ellas).
  final _tips = <Vector3>[];

  /// Helecho: ángulo y cuánto sube cada fronda.
  final _fronds = <(double, double)>[];

  int get _count => _px.length;

  int _addNode(double x, double y, double z, int parent) {
    _px.add(x);
    _py.add(y);
    _pz.add(z);
    _parent.add(parent);
    _radius.add(0);
    return _count - 1;
  }

  Vector3 _at(int i) => Vector3(_px[i], _py[i], _pz[i]);

  PlantVariant grow() {
    if (s.trunkTop > 0) _trunk();
    if (s.attractors > 0) _colonize();
    if (kind == PlantKind.pine) _pineSkeleton();
    _radii();
    if (kind == PlantKind.pine) _pineTaper();
    switch (kind) {
      case PlantKind.pine:
        break;
      case PlantKind.roundBush:
      case PlantKind.berryBush:
        _bushBlobs();
      case PlantKind.fern:
        _fernFronds();
      case PlantKind.dryBush:
        break;
      case PlantKind.log:
        break;
      default:
        _masses();
        if (kind == PlantKind.willow) _curtains();
    }

    final fine = MeshBuilder(), coarse = MeshBuilder();
    if (_count > 1) {
      fine.append(_branches(sides: 4, minRadius: s.minBranch, max: s.maxBranches));
      coarse.append(_branches(
          sides: 4,
          minRadius: kind == PlantKind.dryBush ? s.minBranch * 3 : s.trunkRadius * 0.45,
          max: 8));
    }
    // §25: el pino sin raíces a la vista (solo el fuste oscuro).
    if (kind.isTree && kind != PlantKind.pine) {
      fine.append(_roots(coarse: false));
      coarse.append(_roots(coarse: true));
    }
    // Racimos (topes de triángulos de §3: cada tarjeta son 4, doble cara).
    switch (kind) {
      case PlantKind.pine:
        if (facets) {
          fine.append(_pineFacets(coarse: false));
          coarse.append(_pineFacets(coarse: true));
        } else if (!trunkOnly) {
          fine.append(_pineFronds(coarse: false));
          coarse.append(_pineFronds(coarse: true));
        }
      case PlantKind.fern:
        fine.append(_fernCards(coarse: false));
        coarse.append(_fernCards(coarse: true));
      case PlantKind.dryBush:
        break;
      case PlantKind.log:
        fine.append(_logMesh(coarse: false));
        coarse.append(_logMesh(coarse: true));
      case _ when facets:
        fine.append(_crownFacets(coarse: false));
        coarse.append(_crownFacets(coarse: true));
      default:
        final tree = kind.isTree;
        // Cada tarjeta se paga en píxeles en la escena y la profundidad
        // (§14): de cerca, 150 racimos algo más grandes y más afuera.
        // Matas (§17): muchas hojitas dentadas, más chicas.
        // §18: debajo de los racimos, un domo facetado por masa (la masa
        // se lee como un grupo con su luz) y los racimos en su borde.
        // El sauce también (§22): antes solo tarjetas y se veía de papel.
        fine.append(_massShells(coarse: false));
        // Las matas solo usan su malla completa (capa de un nivel, §13).
        if (tree) coarse.append(_massShells(coarse: true));
        // §24.3: las matas con más racimos chicos (antes 50 de 0,85).
        // §25: menos racimos de tarjeta y más chicos (la textura de
        // hojitas en el borde); el volumen lo dan las bolitas.
        // §25 (técnica del dueño): las matas, una esfera de rosetas de
        // hojas recortadas (se ve cada hoja) sobre un domo oscuro; el boj
        // (redonda) denso de rosetas chicas, la de bayas con menos y más
        // grandes.
        fine.append(tree
            ? _clusterCards(60, s.card * 0.7)
            : _clusterCards(kind == PlantKind.roundBush ? 80 : 60,
                s.crownRadii.x * (kind == PlantKind.roundBush ? 0.4 : 0.46),
                shape: LeafShape.rosette));
        coarse.append(_clusterCards(tree ? 16 : 5, s.card * (tree ? 1.6 : 1.5)));
    }
    final berries = kind == PlantKind.berryBush;
    // Aparte de la mata (§5.7.1 de `recursos.md`); en el mismo punto de la
    // tirada que antes, para que la mata salga igual.
    final berryMesh = berries ? _berries() : null;
    final lod0 = fine.build(), lod1 = coarse.build();
    final (center, radius) = _bounds(lod0);
    return PlantVariant(
      kind: kind,
      lod0: lod0,
      lod1: lod1,
      // El de la especie (lo que da `measurePlant` sin armar la malla;
      // la copa real queda a pocos % de esto).
      height: s.height,
      trunkRadius: s.trunkRadius,
      crownCenter: s.crownCenter,
      crownRadii: s.crownRadii,
      boundsCenter: center,
      boundsRadius: radius,
      berries: berries,
      berryMesh: berryMesh,
      masses: kind.isTree
          ? _blobs.where((b) => !b.core && !b.curtain && !b.loose).length
          : 0,
      tiers: _pineTierLevels.length,
    );
  }

  /// El tronco: de a [step] desde el pie hasta donde empieza la copa,
  /// algo inclinado y ondulado.
  void _trunk() {
    final step = s.step > 0 ? s.step : 0.5;
    final lean = rng.nextDouble() * 2 * math.pi;
    final lx = math.cos(lean) * s.lean, lz = math.sin(lean) * s.lean;
    // Torcido y algo ondulado (tronco liso de la referencia).
    final ph1 = rng.nextDouble() * 6.283, ph2 = rng.nextDouble() * 6.283;
    var i = _addNode(0, 0, 0, -1);
    var x = 0.0, y = 0.0, z = 0.0;
    while (y < s.trunkTop) {
      final w = (rng.nextDouble() - 0.5) * 0.04;
      final d = Vector3(lx + w + s.twist * math.sin(y * 0.8 + ph1), 1,
          lz - w + s.twist * math.cos(y * 0.6 + ph2))
        ..normalize();
      x += d.x * step;
      y += d.y * step;
      z += d.z * step;
      i = _addNode(x, y, z, i);
    }
  }

  /// Colonización de espacio.
  void _colonize() {
    final ax = <double>[], ay = <double>[], az = <double>[];
    final c = s.crownCenter, r = s.crownRadii;
    while (ax.length < s.attractors) {
      final u = rng.nextDouble() * 2 - 1;
      final v = rng.nextDouble() * 2 - 1;
      final w = rng.nextDouble() * 2 - 1;
      if (u * u + v * v + w * w > 1) continue;
      ax.add(c.x + u * r.x);
      ay.add(c.y + v * r.y);
      az.add(c.z + w * r.z);
    }
    final alive = List<bool>.filled(ax.length, true);
    final di2 = s.influence * s.influence, dk2 = s.kill * s.kill;
    for (var it = 0; it < 90; it++) {
      final pull = <int, Vector3>{};
      for (var a = 0; a < ax.length; a++) {
        if (!alive[a]) continue;
        var best = -1;
        var bestD = double.infinity;
        for (var n = 0; n < _count; n++) {
          final dx = ax[a] - _px[n], dy = ay[a] - _py[n], dz = az[a] - _pz[n];
          final d = dx * dx + dy * dy + dz * dz;
          if (d < bestD) {
            bestD = d;
            best = n;
          }
        }
        if (bestD < dk2) {
          alive[a] = false;
        } else if (bestD < di2) {
          final d = math.sqrt(bestD);
          (pull[best] ??= Vector3.zero()).add(Vector3(
              (ax[a] - _px[best]) / d,
              (ay[a] - _py[best]) / d,
              (az[a] - _pz[best]) / d));
        }
      }
      if (pull.isEmpty) break;
      for (final MapEntry(key: n, value: dir) in pull.entries) {
        if (dir.length2 < 1e-6) continue;
        dir
          ..normalize()
          ..y += 0.15
          ..normalize();
        _addNode(_px[n] + dir.x * s.step, _py[n] + dir.y * s.step,
            _pz[n] + dir.z * s.step, n);
      }
    }
  }

  /// Radios: de las puntas hacia el pie (regla de Leonardo, exponente
  /// 2,5), escalados para que el pie mida [_Spec.trunkRadius].
  void _radii() {
    if (_count == 0) return;
    final acc = List<double>.filled(_count, 0);
    const tip = 0.02, e = 2.5;
    for (var i = _count - 1; i >= 0; i--) {
      final r = acc[i] == 0 ? tip : math.pow(acc[i], 1 / e).toDouble();
      _radius[i] = r;
      final p = _parent[i];
      if (p >= 0) acc[p] += math.pow(r, e).toDouble();
    }
    final k = s.trunkRadius / _radius[0];
    for (var i = 0; i < _count; i++) {
      _radius[i] = math.max(_radius[i] * k, s.minBranch * 0.5);
    }
  }

  /// §3.11: el tronco del pino se afina con la altura hasta la punta,
  /// `r = max(R·(1 − y/0,95H)^1,1; rama mínima)` (con Leonardo quedaba
  /// grueso hasta arriba y se veía como una línea oscura entre los pisos).
  void _pineTaper() {
    final h = s.height;
    for (var i = 0; i <= _pineTrunkTop; i++) {
      final f = math.max(0.0, 1 - _py[i] / (0.95 * h));
      _radius[i] = math.max(s.trunkRadius * math.pow(f, 1.1).toDouble(),
          s.minBranch);
    }
  }

  bool _isTip(int i, List<int> children) => children[i] == 0;

  List<int> _children() {
    final c = List<int>.filled(_count, 0);
    for (final p in _parent) {
      if (p >= 0) c[p]++;
    }
    return c;
  }

  /// Copa de hoja ancha (§16.1): pocas **masas** grandes elegidas entre
  /// las puntas de las ramas (la más alta primero y luego siempre la más
  /// lejos de las elegidas: bien repartidas, en varias alturas), unas
  /// matas sueltas chicas en el borde y un núcleo chico. Entre masas
  /// quedan huecos por donde asoman las ramas.
  void _masses() {
    final children = _children();
    final tips = [
      for (var i = 0; i < _count; i++)
        if (_isTip(i, children) && _py[i] > s.trunkTop * 0.8) i,
    ];
    for (final t in tips) {
      _tips.add(_at(t));
    }
    final c = s.crownCenter, r = s.crownRadii;
    if (tips.isEmpty) {
      _blobs.add(_Blob(c, r * 0.8));
      return;
    }
    final (lo, hi, grow) = switch (kind) {
      PlantKind.tallForest => (9, 12, 1.45),
      PlantKind.oak => (8, 11, 1.45),
      PlantKind.birch => (6, 8, 1.5),
      _ => (7, 9, 1.4),
    };
    final want = math.min(tips.length, lo + rng.nextInt(hi - lo + 1));
    // Muestreo del más lejano (con algo de azar para que no sea una
    // rejilla).
    final near = List<double>.filled(tips.length, double.infinity);
    var pick = 0;
    for (var k = 1; k < tips.length; k++) {
      if (_py[tips[k]] > _py[tips[pick]]) pick = k;
    }
    final chosen = <int>[];
    while (chosen.length < want) {
      chosen.add(pick);
      final a = _at(tips[pick]);
      var best = -1.0;
      for (var k = 0; k < tips.length; k++) {
        near[k] = math.min(near[k], _at(tips[k]).distanceTo(a));
        final score = near[k] * (0.8 + 0.2 * rng.nextDouble());
        if (score > best) {
          best = score;
          pick = k;
        }
      }
      if (best <= 1e-6) break;
    }
    // Cada masa, en su punta pero corrida hacia la superficie de la copa.
    Vector3 toSurface(Vector3 p, double depth) {
      final q = Vector3((p.x - c.x) / r.x, (p.y - c.y) / r.y, (p.z - c.z) / r.z);
      if (q.length2 < 1e-6) q.setValues(0, 1, 0);
      q.normalize();
      final onShell = c + Vector3(q.x * r.x, q.y * r.y, q.z * r.z) * depth;
      return p * 0.45 + onShell * 0.55;
    }
    for (final k in chosen) {
      final b = s.blob * grow * (0.8 + 0.45 * rng.nextDouble());
      _blobs.add(_Blob(toSurface(_at(tips[k]), 0.62),
          Vector3(b, b * s.blobFlat, b)));
    }
    // Matas sueltas en el borde: la silueta irregular de la referencia.
    final loose = 2 + rng.nextInt(4);
    for (var n = 0; n < loose; n++) {
      final t = _at(tips[rng.nextInt(tips.length)]);
      final b = s.blob * (0.5 + 0.25 * rng.nextDouble());
      _blobs.add(_Blob(toSurface(t, 0.95), Vector3(b, b * s.blobFlat, b),
          loose: true));
    }
    // Un núcleo chico para que no se vea el cielo por el medio.
    _blobs.add(_Blob(c, r * 0.45, core: true));
  }

  /// Sauce: cortinas que cuelgan de las puntas altas.
  ///
  /// §22 (2026-12-09, «una gran separación, aire, y de repente están las
  /// hojas que caen»): cada cortina es un **volumen** facetado alargado
  /// que nace en la punta de su rama (arranca un poco más arriba, la
  /// envuelve) y se angosta al caer; ya no tiras planas corridas afuera.
  void _curtains() {
    final floor = s.height * 0.15;
    final every = math.max(1, _tips.length ~/ 18);
    for (var k = 0; k < _tips.length; k += every) {
      final t = _tips[k];
      final out = Vector3(t.x, 0, t.z);
      if (out.length < s.crownRadii.x * 0.4) continue;
      final drop = (t.y - floor) * (0.5 + 0.3 * rng.nextDouble());
      final top = t.y + 0.25;
      final w = 0.5 + 0.2 * rng.nextDouble();
      _blobs.add(_Blob(
        Vector3(t.x, top - drop * 0.5, t.z),
        Vector3(w, drop * 0.5, w),
        curtain: true,
      ));
    }
  }

  /// Pino (§16.2): 6–9 pisos con separación irregular, cada uno una
  /// falda de ramas que salen del tronco y caen; a veces falta una rama.
  /// Cada piso gira medio paso respecto del de abajo (escalonados). Se
  /// agregan al esqueleto antes de los radios.
  void _pineSkeleton() {
    final h = s.height, r = s.crownRadii.x;
    final trunk = _count;
    _pineTrunkTop = trunk - 1;
    // §25: el follaje baja casi al pasto (el primer piso a ~0,08 del
    // alto; lo más bajo de sus frondas queda sobre 0,35 u). La tala solo
    // mira la corteza y corta a 0,2 u: las hojas no la estorban.
    final y0 = math.max(0.08 * h, 0.75), y1 = 0.9 * h;
    // §25: radio del piso según la altura (cono limpio, punta fina).
    double radiusAt(double f) => r * (1 - f * 0.82) + 0.2;
    // Cada piso tapa el de abajo: la separación es una fracción del largo
    // de sus frondas (más juntos hacia la punta). Se escala para llegar
    // justo a [y1].
    // 12–18 pisos: si salen más, se separan un poco más.
    var ys = <double>[y0];
    for (var g = 0.36; ; g *= 1.08) {
      ys = [y0];
      while (ys.last < y1 && ys.length < 60) {
        final f = (ys.last - y0) / (y1 - y0);
        ys.add(ys.last + g * radiusAt(f));
      }
      // §3.11: ≤ 13 pisos (antes 16): placas grandes que se separan y
      // dejan ver el piso de abajo, como la referencia.
      if (ys.length <= 13) break;
    }
    final stretch = (y1 - y0) / (ys[ys.length - 1] - y0);
    final tiers = ys.length;
    var turn = rng.nextDouble() * math.pi;
    for (var t = 0; t < tiers; t++) {
      final y = y0 + (ys[t] - y0) * stretch;
      final f = ((y - y0) / (y1 - y0)).clamp(0.0, 1.0);
      final rt = radiusAt(f) * (0.97 + 0.06 * rng.nextDouble());
      // El nodo del tronco más cercano a esta altura.
      var at = 0;
      for (var i = 0; i < trunk; i++) {
        if ((_py[i] - y).abs() < (_py[at] - y).abs()) at = i;
      }
      _pineTierLevels.add((y, rt, at));
      final base = _at(at);
      // §3.11 de vegetacion_matematica.md: pocas frondas anchas por piso
      // (placas que se enciman), menos arriba.
      // §3.11 (rendimiento, 2026-12-16): 5 y 4, antes 6 y 4.
      final n = f > 0.65 ? 4 : 5;
      turn += math.pi / n;
      for (var k = 0; k < n; k++) {
        final a = turn + (k + 0.1 * (rng.nextDouble() - 0.5)) * 2 * math.pi / n;
        final len = rt * (0.97 + 0.06 * rng.nextDouble());
        // Caen más (§25), sin bajar de 0,35 u sobre el pasto.
        final droop = math.min(0.75 * rt * (0.9 + 0.2 * rng.nextDouble()),
            math.max(y - 0.35 - 0.25 * rt, 0.1));
        final dx = math.cos(a), dz = math.sin(a);
        final tip = base + Vector3(dx * len, -droop, dz * len);
        final mid = base + Vector3(dx * len * 0.5, -droop * 0.2, dz * len * 0.5);
        final m = _addNode(mid.x, mid.y, mid.z, at);
        _addNode(tip.x, tip.y, tip.z, m);
        _pineBranches.add((base, mid, tip, rt, t));
      }
    }
  }

  /// Arbusto (§24.3): una cúpula grande y 4–6 lóbulos más chicos sobre
  /// su mitad de arriba: de lejos una bola, de cerca abollada.
  void _bushBlobs() {
    final c = s.crownCenter, r = s.crownRadii;
    _blobs.add(_Blob(c.clone(), Vector3(r.x * 0.92, r.y * 0.9, r.z * 0.92)));
    final n = 4 + rng.nextInt(3);
    final turn = rng.nextDouble() * 2 * math.pi;
    for (var k = 0; k < n; k++) {
      final a = turn + (k + 0.3 * (rng.nextDouble() - 0.5)) * 2 * math.pi / n;
      final up = 0.25 + 0.45 * rng.nextDouble();
      final d = Vector3(math.cos(a) * math.cos(up), math.sin(up),
          math.sin(a) * math.cos(up));
      final b = r.x * 0.42 * (0.85 + 0.3 * rng.nextDouble());
      _blobs.add(_Blob(
        c + Vector3(d.x * r.x, d.y * r.y, d.z * r.z) * 0.62,
        Vector3(b, b * 0.85, b),
      ));
    }
  }

  /// Helecho: frondas que salen en abanico y se arquean.
  void _fernFronds() {
    final n = 6 + rng.nextInt(3);
    for (var k = 0; k < n; k++) {
      _fronds.add((
        k * 2 * math.pi / n + rng.nextDouble() * 0.5,
        0.6 + 0.25 * rng.nextDouble(),
      ));
    }
  }

  // --- Mallas -----------------------------------------------------------

  /// Tubos de [sides] lados por cada tramo de rama de radio ≥ [minRadius]
  /// (los [max] más gruesos), con corteza.
  MeshArrays _branches({required int sides, required double minRadius,
      required int max}) {
    final b = MeshBuilder();
    final order = [
      for (var i = 1; i < _count; i++)
        if (_parent[i] >= 0 && _radius[i] >= minRadius &&
            // §25: las ramas del pino quedan bajo los mechones; abajo
            // (donde se tala) no llevan tubo de corteza.
            !(kind == PlantKind.pine && i > _pineTrunkTop && _py[i] < 1.8) &&
            // §3.11: el tronco del pino termina a 0,8 del alto (lo que la
            // tala llama fuste, [pineStemShare]), dentro de los pisos de
            // arriba; más arriba asomaba como un palito sobre la punta.
            !(kind == PlantKind.pine &&
                i <= _pineTrunkTop &&
                _py[i] > pineStemShare * s.height))
          i,
    ]..sort((a, c) => _radius[c].compareTo(_radius[a]));
    for (final i in order.take(max)) {
      final p = _parent[i];
      final a = _at(p), c = _at(i);
      final dir = c - a;
      if (dir.length2 < 1e-12) continue;
      dir.normalize();
      // Empieza algo antes, dentro del padre: sin huecos en las uniones.
      _tube(b, a - dir * (_radius[p] * 0.5), _radius[p], c, _radius[i], sides);
    }
    return b.build();
  }

  /// Un tramo de tubo con corteza de [a] (radio [ra]) a [c] (radio [rc]).
  void _tube(MeshBuilder b, Vector3 a, double ra, Vector3 c, double rc,
      int sides, {Vector3? color}) {
    final dir = c - a;
    if (dir.length2 < 1e-12) return;
    dir.normalize();
    final t1 = (dir.cross(dir.y.abs() < 0.9 ? Vector3(0, 1, 0) : Vector3(1, 0, 0)))
      ..normalize();
    final t2 = dir.cross(t1);
    // El pino varía más por tramo (corteza castaña con vetas, §3.11).
    final tone = kind == PlantKind.pine
        ? 0.8 + 0.3 * rng.nextDouble()
        : 0.9 + 0.15 * rng.nextDouble();
    final col = color ?? s.bark;
    final low = <int>[], high = <int>[];
    for (var k = 0; k < sides; k++) {
      final ang = k * 2 * math.pi / sides;
      final n = t1 * math.cos(ang) + t2 * math.sin(ang);
      low.add(b.vertex(a + n * ra, n, col * (tone * 0.9), SurfaceMark.bark));
      high.add(b.vertex(c + n * rc, n, col * tone, SurfaceMark.bark));
    }
    for (var k = 0; k < sides; k++) {
      final k1 = (k + 1) % sides;
      // Antihorario visto desde afuera.
      b
        ..triangle(low[k], low[k1], high[k1])
        ..triangle(low[k], high[k1], high[k]);
    }
  }

  /// Raíces (§16.1): 4–5 que salen del pie, se abren y se hunden; en el
  /// nivel simple, 3 de un tramo.
  MeshArrays _roots({required bool coarse}) {
    final b = MeshBuilder();
    final R = s.trunkRadius;
    final n = coarse ? 3 : 4 + rng.nextInt(2);
    final turn = rng.nextDouble() * 2 * math.pi;
    for (var k = 0; k < n; k++) {
      final a = turn + (k + 0.3 * (rng.nextDouble() - 0.5)) * 2 * math.pi / n;
      final d = Vector3(math.cos(a), 0, math.sin(a));
      final reach = R * (2.6 + 0.6 * rng.nextDouble());
      final p0 = d * (R * 0.2) + Vector3(0, R * 2.2, 0);
      final p1 = d * (R * 1.5) + Vector3(0, R * 0.5, 0);
      final p2 = d * reach + Vector3(0, -0.12, 0);
      if (coarse) {
        _tube(b, p0, R * 0.5, p2, R * 0.12, 4);
      } else {
        _tube(b, p0, R * 0.5, p1, R * 0.38, 4);
        _tube(b, p1, R * 0.38, p2, R * 0.1, 4);
      }
    }
    return b.build();
  }

  /// Tronco caído (§16.3): acostado a lo largo de x, algo curvo, con el
  /// corte claro en las puntas, muñones de ramas y musgo encima.
  MeshArrays _logMesh({required bool coarse}) {
    final b = MeshBuilder();
    final half = s.crownRadii.x, rad = s.trunkRadius;
    final sides = coarse ? 4 : 6, segs = coarse ? 1 : 3;
    final bend = (rng.nextDouble() - 0.5) * 0.25;
    Vector3 axis(double t) => Vector3(-half + 2 * half * t,
        rad * 0.75 + 0.05 * math.sin(math.pi * t),
        bend * math.sin(math.pi * t));
    double radius(double t) => rad * (1 - 0.2 * t);
    for (var k = 0; k < segs; k++) {
      _tube(b, axis(k / segs), radius(k / segs), axis((k + 1) / segs),
          radius((k + 1) / segs), sides);
    }
    // Las puntas cortadas, de madera clara.
    final wood = Vector3(0.78, 0.62, 0.42);
    for (final t in [0.0, 1.0]) {
      final c = axis(t);
      final out = (axis(t == 0 ? 0.0 : 1.0) - axis(t == 0 ? 0.05 : 0.95))
        ..normalize();
      final t1 = tangentTo(out), t2 = out.cross(t1);
      final first = b.vertexCount;
      for (var k = 0; k < sides; k++) {
        final ang = k * 2 * math.pi / sides;
        b.vertex(c + (t1 * math.cos(ang) + t2 * math.sin(ang)) * radius(t),
            out, wood, SurfaceMark.bark);
      }
      for (var k = 1; k < sides - 1; k++) {
        // Antihorario visto desde afuera (desde [out]).
        final pa = b.positionOf(first), pb = b.positionOf(first + k);
        final pc = b.positionOf(first + k + 1);
        if ((pb - pa).cross(pc - pa).dot(out) >= 0) {
          b.triangle(first, first + k, first + k + 1);
        } else {
          b.triangle(first, first + k + 1, first + k);
        }
      }
    }
    if (!coarse) {
      // Muñones de ramas rotas.
      final stubs = 2 + rng.nextInt(2);
      for (var k = 0; k < stubs; k++) {
        final t = 0.2 + 0.6 * rng.nextDouble();
        final a = (rng.nextDouble() - 0.5) * math.pi * 1.2;
        final d = Vector3(0.3, math.cos(a), math.sin(a))..normalize();
        final p = axis(t);
        _tube(b, p, rad * 0.35, p + d * (rad * (1.4 + rng.nextDouble())),
            rad * 0.15, 4);
      }
    }
    // Musgo encima: matas de hojas (con la luz de las copas).
    final moss = coarse ? 2 : 4;
    for (var k = 0; k < moss; k++) {
      final t = (k + 0.5) / moss + (rng.nextDouble() - 0.5) * 0.15;
      final p = axis(t) + Vector3(0, radius(t) * 0.85, 0);
      final size = s.card * (coarse ? 1.3 : 0.8 + 0.4 * rng.nextDouble());
      _card(b, p, Vector3(0, 1, 0) + _randomDir() * 0.3, size * 1.3, size,
          LeafShape.cluster, along: Vector3(1, 0, 0));
    }
    return b.build();
  }

  /// El campo de las masas de la copa: < 0 adentro.
  double _field(double x, double y, double z) {
    var d = 1e9;
    final k = math.min(0.35, math.max(s.blob, 0.05) * 0.3);
    for (final b in _blobs) {
      final qx = (x - b.c.x) / b.r.x;
      final qy = (y - b.c.y) / b.r.y;
      final qz = (z - b.c.z) / b.r.z;
      final m = math.min(b.r.x, math.min(b.r.y, b.r.z));
      final e = (math.sqrt(qx * qx + qy * qy + qz * qz) - 1) * m;
      if (e - d > k) continue;
      final h = (0.5 + 0.5 * (d - e) / k).clamp(0.0, 1.0);
      d = d * (1 - h) + e * h - k * h * (1 - h);
    }
    return d;
  }

  /// Normal "esférica" de la copa en [p]: la del elipsoide que la envuelve.
  /// Todas las tarjetas se iluminan como una sola masa (de ahí el degradado
  /// de la referencia: arriba y al sol amarillo, abajo azulado).
  Vector3 _sphereNormal(Vector3 p) {
    final c = s.crownCenter, r = s.crownRadii;
    final n = Vector3((p.x - c.x) / (r.x * r.x), (p.y - c.y) / (r.y * r.y),
        (p.z - c.z) / (r.z * r.z));
    if (n.length2 < 1e-10) return Vector3(0, 1, 0);
    return n..normalize();
  }

  /// Una tarjeta de hojas de doble cara centrada en [p], que mira hacia
  /// [face], con medio largo [hx] (a lo largo de [along], si se da) y
  /// medio ancho [hy]; recorte [shape].
  ///
  /// Luz (§16): con [mass], la normal es 60 % la de esa masa y 40 % la de
  /// la copa (cada masa redondeada, el árbol entero como un todo); con
  /// [lightN] (los pisos del pino), 55 % esa y 45 % la de la copa.
  /// [local]: dónde queda dentro de su masa o piso (0 abajo, 1 arriba).
  void _card(MeshBuilder b, Vector3 p, Vector3 face, double hx, double hy,
      int shape, {Vector3? along, _Blob? mass, Vector3? lightN,
      double? local}) {
    face = face.normalized();
    Vector3 right;
    if (along != null) {
      right = (along - face * along.dot(face));
      if (right.length2 < 1e-8) right = tangentTo(face);
      right.normalize();
    } else {
      final t = tangentTo(face);
      final roll = rng.nextDouble() * 2 * math.pi;
      right = t * math.cos(roll) + face.cross(t) * math.sin(roll);
    }
    final up = face.cross(right)..normalize();
    final seed = rng.nextInt(leafSeeds);
    final color = _leafColor(p, mass: mass, local: local);
    final ownMass = mass != null && !mass.core && !mass.curtain;
    Vector3 baseNormal(Vector3 q) {
      final crown = _sphereNormal(q);
      // §18: cada racimo con su propia luz (arriba claro, abajo oscuro):
      // así la copa se lee por grupos y no como una sola masa.
      if (ownMass) {
        // §24.3: en las matas manda la cúpula entera (luz que envuelve).
        final own = kind.isTree ? 0.75 : 0.1;
        return (mass.normalAt(q) * own + crown * (1 - own))..normalize();
      }
      if (lightN != null) return (lightN * 0.55 + crown * 0.45)..normalize();
      return crown;
    }
    final first = b.vertexCount;
    for (final (cx, cy) in const [(-1.0, -1.0), (1.0, -1.0), (1.0, 1.0), (-1.0, 1.0)]) {
      final q = p + right * (cx * hx) + up * (cy * hy);
      // La normal de la masa, algo abierta hacia la esquina: cada
      // racimo se ve redondeado.
      final n = (baseNormal(q) * 0.85 + (right * cx + up * cy) * 0.15)
        ..normalize();
      final (u, v) = leafUv(cx, cy, shape, seed);
      b.vertex(q, n, color, SurfaceMark.leaves, u: u, v: v);
    }
    b
      ..triangle(first, first + 1, first + 2)
      ..triangle(first, first + 2, first + 3)
      ..triangle(first, first + 2, first + 1)
      ..triangle(first, first + 3, first + 2);
  }

  /// Domos facetados de las masas (§18): un elipsoide low-poly algo más
  /// chico que la masa (los racimos quedan en su borde), con la luz de la
  /// masa (arriba claro, abajo oscuro, borde neto) y caras planas a la
  /// vista. Hoja con el uv en el centro del racimo (el recorte no lo toca).
  /// Tapa los huecos sin tarjetas de más y le da sombra a lo de abajo.
  MeshArrays _massShells({required bool coarse}) {
    final b = MeshBuilder();
    // Lejos (LOD1): 2 anillos de 5 lados (20 triángulos). Con uno solo
    // (bipirámide) se leía como rombos o platillos. Las matas, de cerca,
    // con 6 lados (son chicas).
    final (u, v) = leafUv(0, 0, LeafShape.cluster, 0);
    var curtains = 0;
    for (final bl in _blobs) {
      // Lejos, las matas sueltas del borde solo con sus racimos.
      if (coarse && bl.loose) continue;
      // Las cortinas del sauce (§22), más simples: son muchas y angostas.
      // Lejos, una de cada dos y de 4 lados (gruesas, se leen igual).
      if (bl.curtain && coarse && (curtains++).isOdd) continue;
      // §25: de cerca cada masa (y cada lóbulo de la mata) es una
      // **nube de racimos**: bolitas facetadas chicas sobre su cara de
      // afuera, con un domo interior más chico detrás. La masa se lee
      // abollonada (coliflor), no como una pelota lisa.
      final puffs = kind.isTree && !coarse && !bl.curtain && !bl.core;
      if (puffs) _puffs(b, bl, u, v);
      // §25: la mata es un domo compacto (boj podado): una sola cáscara
      // redonda; los lóbulos solo reparten las hojitas, sin domo propio.
      final mainBush = !kind.isTree && identical(bl, _blobs.first);
      if (!kind.isTree && !coarse && !mainBush) continue;
      final rings = bl.curtain && coarse
          ? 2
          : (puffs ? 3 : (!kind.isTree && !coarse ? 5 : (!coarse && !bl.curtain ? 4 : 3)));
      // §24.3: las matas, más redondas (4 × 8; antes 3 × 6).
      final bushy = !kind.isTree && !coarse;
      final segs = bl.curtain
          ? (coarse ? 4 : 6)
          : (coarse ? 5 : (puffs ? 6 : (bushy ? 10 : (kind.isTree ? 8 : 6))));
      final k = bl.core
          ? 0.9
          : (bl.curtain ? 0.85 : (puffs ? 0.66 : (bushy ? 0.72 : 0.78)));
      final r = bl.r * k;
      if (bl.curtain && coarse) {
        r.x *= 1.35;
        r.z *= 1.35;
      }
      final turn = rng.nextDouble() * math.pi;
      final idx = <int>[];
      final top = b.vertex(bl.c + Vector3(0, r.y, 0),
          _shellNormal(bl, Vector3(0, 1, 0)),
          _leafColor(bl.c + Vector3(0, r.y, 0), mass: bl), SurfaceMark.leaves,
          u: u, v: v);
      for (var i = 1; i < rings; i++) {
        final th = math.pi * i / rings;
        for (var j = 0; j < segs; j++) {
          final ph = turn + 2 * math.pi * (j + 0.5 * (i % 2)) / segs;
          // Algo de abolladura: facetas desparejas, no una pelota.
          final w = 0.88 + 0.24 * rng.nextDouble();
          final d = Vector3(math.sin(th) * math.cos(ph), math.cos(th),
              math.sin(th) * math.sin(ph));
          // Cortina de sauce (§22): gota al revés, ancha arriba (pegada a
          // la rama) y angosta abajo.
          final taper = bl.curtain ? 0.35 + 0.65 * (1 + d.y) / 2 : 1.0;
          final p = bl.c +
              Vector3(d.x * r.x * taper, d.y * r.y, d.z * r.z * taper) * w;
          idx.add(b.vertex(p, _shellNormal(bl, d), _leafColor(p, mass: bl),
              SurfaceMark.leaves, u: u, v: v));
        }
      }
      final bot = b.vertex(bl.c - Vector3(0, r.y, 0),
          _shellNormal(bl, Vector3(0, -1, 0)),
          _leafColor(bl.c - Vector3(0, r.y, 0), mass: bl), SurfaceMark.leaves,
          u: u, v: v);
      int at(int i, int j) => idx[(i - 1) * segs + j % segs];
      for (var j = 0; j < segs; j++) {
        b.triangle(top, at(1, j + 1), at(1, j));
        b.triangle(bot, at(rings - 1, j), at(rings - 1, j + 1));
        for (var i = 1; i < rings - 1; i++) {
          b
            ..triangle(at(i, j), at(i, j + 1), at(i + 1, j + 1))
            ..triangle(at(i, j), at(i + 1, j + 1), at(i + 1, j));
        }
      }
    }
    return b.build();
  }

  /// Racimos tipo nube de la masa [bl] (§25): bolitas facetadas (2
  /// anillos de 6, 24 triángulos) sobre su cara de afuera y de arriba.
  /// Luz: 35 % la de la bolita, 35 % la de la masa y 30 % la de la copa
  /// (envuelve, abollonada); abajo de cada bolita, más oscuro (oclusión).
  void _puffs(MeshBuilder b, _Blob bl, double u, double v) {
    final tree = kind.isTree;
    final n = tree ? (bl.loose ? 2 : 4) : (identical(bl, _blobs.first) ? 7 : 2);
    final r = bl.r;
    final rad = math.min(r.x, math.min(r.y, r.z)) * (tree ? 0.55 : 0.5);
    final cc = s.crownCenter;
    for (var k = 0; k < n; k++) {
      // Hacia afuera de la copa y hacia arriba.
      Vector3 d;
      var tries = 0;
      do {
        d = _randomDir();
        final away = (bl.c - cc)..y = 0;
        if (away.length2 > 1e-6) away.normalize();
        if (d.y > -0.15 && d.dot(away) > -0.35) break;
      } while (++tries < 12);
      final pc = bl.c + Vector3(d.x * r.x, d.y * r.y, d.z * r.z) * 0.72;
      final pr = rad * (0.82 + 0.36 * rng.nextDouble());
      final turn = rng.nextDouble() * math.pi;
      int put(Vector3 dir) {
        final p = pc + dir * pr;
        final nrm = (dir * 0.35 + bl.normalAt(p) * 0.35 + _sphereNormal(p) * 0.3)
          ..normalize();
        final ao = 0.72 + 0.28 * (dir.y + 1) / 2;
        return b.vertex(p, nrm, _leafColor(p, mass: bl) * ao,
            SurfaceMark.leaves, u: u, v: v);
      }

      final top = put(Vector3(0, 1, 0));
      final ring = <List<int>>[];
      for (var i = 1; i <= 2; i++) {
        final th = math.pi * i / 3;
        ring.add([
          for (var j = 0; j < 6; j++)
            put(() {
              final ph = turn + 2 * math.pi * (j + 0.5 * i) / 6;
              final w = 0.9 + 0.2 * rng.nextDouble();
              return Vector3(math.sin(th) * math.cos(ph) * w, math.cos(th),
                  math.sin(th) * math.sin(ph) * w);
            }()),
        ]);
      }
      final bot = put(Vector3(0, -1, 0));
      for (var j = 0; j < 6; j++) {
        final j1 = (j + 1) % 6;
        b
          ..triangle(top, ring[0][j1], ring[0][j])
          ..triangle(ring[0][j], ring[0][j1], ring[1][j1])
          ..triangle(ring[0][j], ring[1][j1], ring[1][j])
          ..triangle(bot, ring[1][j], ring[1][j1]);
      }
    }
  }

  /// La normal de la luz de un domo en la dirección [d] de su masa.
  Vector3 _shellNormal(_Blob bl, Vector3 d) {
    final q = bl.c + Vector3(d.x * bl.r.x, d.y * bl.r.y, d.z * bl.r.z);
    if (bl.core) return _sphereNormal(q);
    // §24.3: la mata, con la luz de la cúpula entera (envuelve, sin
    // bloques); un 30 % la de su lóbulo (abollada).
    if (!kind.isTree) {
      // §25: normal de esfera (la cúpula entera): luz suave, arriba clara.
      return _sphereNormal(q);
    }
    return (bl.normalAt(q) * 0.75 + _sphereNormal(q) * 0.25)..normalize();
  }

  /// Copa de hoja ancha (o mata): [count] racimos de medio lado [size]
  /// sobre la superficie de las masas (el núcleo, pocos).
  MeshArrays _clusterCards(int count, double size,
      {int shape = LeafShape.cluster}) {
    final b = MeshBuilder();
    if (_blobs.isEmpty) return b.build();
    final weights = [
      for (final bl in _blobs)
        (bl.r.x * bl.r.z + bl.r.y * bl.r.x) * (bl.core ? 0.3 : 1),
    ];
    final total = weights.fold(0.0, (a, w) => a + w);
    var placed = 0;
    for (var tries = 0; placed < count && tries < count * 30; tries++) {
      var pick = rng.nextDouble() * total;
      var bi = 0;
      while (bi < _blobs.length - 1 && pick > weights[bi]) {
        pick -= weights[bi];
        bi++;
      }
      final bl = _blobs[bi];
      final dir = _randomDir();
      // Sobre el domo (§18), algo afuera: el borde dentado.
      final depth = 0.8 + 0.22 * rng.nextDouble();
      final p = bl.c +
          Vector3(dir.x * bl.r.x, dir.y * bl.r.y, dir.z * bl.r.z) * depth;
      // Lo muy hondo no se ve: mejor gastar la tarjeta en el borde.
      if (_field(p.x, p.y, p.z) < -size * 0.6) continue;
      if (bl.curtain) {
        // Cortina de sauce (§22): racimos sobre su volumen, de frente
        // hacia afuera y algo largos hacia abajo (no tiras de papel).
        final q = p - bl.c;
        final face = Vector3(q.x, q.y * 0.3, q.z);
        if (face.length2 < 1e-6) face.setValues(1, 0, 0);
        face.normalize();
        final k = 0.75 + 0.35 * rng.nextDouble();
        _card(b, p, face + _randomDir() * 0.25, size * k * 1.15, size * k * 0.8,
            LeafShape.cluster, along: Vector3(0, -1, 0), mass: bl);
      } else {
        // Mira hacia afuera de su masa, con un giro al azar.
        // §18: poco giro, casi de frente hacia afuera (como escamas). Con
        // giros grandes muchas quedaban de canto: astillas largas y ruido.
        final face = (bl.core ? _sphereNormal(p) : bl.normalAt(p)) +
            _randomDir() * 0.35;
        final k = 0.8 + 0.4 * rng.nextDouble();
        if (shape == LeafShape.rosette) {
          // §25: claroscuro por hoja: cada roseta con su luz (la de arriba
          // clara, la de abajo honda) y un degradé fuerte de arriba abajo.
          final c = s.crownCenter, r = s.crownRadii;
          final hy = ((p.y - (c.y - r.y)) / (2 * r.y)).clamp(0.0, 1.0);
          _card(b, p, face, size * k, size * k, shape,
              lightN: face.normalized(),
              local: (hy * 1.2 - 0.15 + 0.2 * rng.nextDouble()).clamp(0.0, 1.0));
        } else {
          _card(b, p, face, size * k, size * k, shape, mass: bl);
        }
      }
      placed++;
    }
    return b.build();
  }

  /// Pino de planos (`vegetacion_matematica.md` §3.11, etapa 3): cada
  /// rama es una **fronda del atlas** en un plano que sigue su caída y
  /// se pliega en «V» por el tallo. Las frondas de un piso se enciman y
  /// los pisos también: de lejos, placas macizas que cuelgan.
  ///
  /// Dos caras gemelas por plano (la GPU descarta la de atrás): la de
  /// arriba con la luz del cono y la de abajo verde azulado oscuro.
  /// [coarse] (LOD1): las mismas frondas, con la misma silueta y masa
  /// que el LOD0 (con la mitad se veía ralo y con huecos); cada una en un
  /// hexágono de orillas caídas (8 triángulos en vez de ~17).
  MeshArrays _pineFronds({required bool coarse}) {
    final b = MeshBuilder();
    final atlas = oakClumpAtlas;
    final upY = Vector3(0, 1, 0);
    final h = s.height;
    var lastTier = -1, inTier = 0;
    for (final (base, _, tip, _, tier) in _pineBranches) {
      final variant = rng.nextInt(atlas.frondVariants);
      inTier = tier == lastTier ? inTier + 1 : 0;
      lastTier = tier;
      // LOD1 (§3.11, rendimiento): una fronda de cada dos, más ancha y
      // larga, para la misma masa con la mitad del relleno.
      final thin = coarse && _pineLod1Half;
      if (thin && inTier.isOdd) continue;
      final jitter = 0.92 + 0.16 * rng.nextDouble();
      final d = tip - base;
      final out = Vector3(d.x, 0, d.z);
      final len = out.length;
      if (len < 1e-4) continue;
      out.scale(1 / len);
      // Caen la mitad que la rama del esqueleto (la de las plumas viejas):
      // placas que bajan ~25°, no cortinas.
      _frondCard(b, atlas, variant, base, out, len * (thin ? 1.15 : 1.1),
          (base.y - tip.y) * 0.75,
          width: thin ? 1.25 : 0.85, tone: jitter * (0.9 + 0.2 * base.y / h),
          coarse: coarse);
    }
    // La punta: dos pisos chicos más caídos hasta la cima y un pico de
    // dos frondas cruzadas, paradas.
    final top = _pineTrunkTop >= 0 ? _at(_pineTrunkTop) : Vector3(0, 0.9 * h, 0);
    if (_pineTierLevels.isNotEmpty) {
      final (y0, r0, _) = _pineTierLevels.last;
      final y1 = top.y;
      const levels = 2;
      for (var k = 1; k <= levels; k++) {
        final f = k / (levels + 1);
        final len = r0 * (1 - f * 0.7) * 0.85;
        final turn = rng.nextDouble() * 2 * math.pi;
        final at = Vector3(top.x, y0 + (y1 - y0) * f, top.z);
        const m = 4;
        for (var j = 0; j < m; j++) {
          final a = turn + j * 2 * math.pi / m;
          _frondCard(b, atlas, rng.nextInt(atlas.frondVariants), at,
              Vector3(math.cos(a), 0, math.sin(a)), len, len * 0.5,
              width: 0.85, tone: 1.08, coarse: coarse);
        }
      }
      final spike = 0.1 * h;
      final turn = rng.nextDouble() * math.pi;
      for (var j = 0; j < 2; j++) {
        final a = turn + j * math.pi / 2;
        _frondCard(b, atlas, rng.nextInt(atlas.frondVariants),
            top - upY * (spike * 0.4), upY, spike, 0,
            width: 0.5, tone: 1.1, side: Vector3(math.cos(a), 0, math.sin(a)),
            coarse: coarse, lightBack: true);
      }
    }
    return b.build();
  }

  /// Pino facetado (§3.16, etapa 1): cada fronda de la falda son 2
  /// placas facetadas (bipirámides hexagonales estiradas a lo largo de la
  /// rama, anchas y finas: una hoja con nervio) que bajan como la fronda de §3.11: la misma
  /// silueta, los mismos pisos encimados y el verde hondo. Sin textura ni
  /// recorte; cada placa se mece entera. La punta: pisos chicos y un pico
  /// parado. LOD1: las mismas frondas con una placa ancha cada una
  /// (antiprisma), una de cada dos por piso más grandes, como el LOD1 de
  /// frondas.
  MeshArrays _pineFacets({required bool coarse}) {
    final b = MeshBuilder();
    final upY = Vector3(0, 1, 0);
    final h = s.height;
    final dark = Vector3(0.04, 0.13, 0.07), light = Vector3(0.17, 0.4, 0.16);
    final center = s.crownCenter, radii = s.crownRadii;

    // Una placa de [len] × [wide] × [thick] (medios) centrada en [at], con
    // su largo hacia [along]; [tone] 0..1 de oscuro a claro.
    void plate(Vector3 at, Vector3 along, double len, double wide,
        double thick, double tone) {
      final x = along.normalized();
      var z = x.cross(upY);
      if (z.length2 < 1e-6) z = Vector3(1, 0, 0);
      z.normalize();
      final y = z.cross(x)..normalize();
      final pts = coarse ? facetAntiprism : facetBipyramid;
      final local = [
        for (final v in pts)
          () {
            final w = coarse ? 1.0 : 0.88 + 0.24 * rng.nextDouble();
            // El antiprisma tiene el alto en y: tapas arriba y abajo.
            return (x * (v.x * len) + y * (v.y * thick) + z * (v.z * wide)) * w;
          }(),
      ];
      final warm = rng.nextDouble() * 2 - 1;
      final tint = Vector3(1 + 0.08 * warm, 1, 1 - 0.1 * warm);
      final col = (dark + (light - dark) * tone.clamp(0.0, 1.0))
        ..multiply(tint);
      final hRel = (at.y / h).clamp(0.0, 1.0);
      addFacetPiece(b, at, local, coarse ? facetAntiprismFaces : facetBipyramidFaces,
          phase: rng.nextDouble(), weight: 0.4 + 0.6 * hRel,
          vertex: (q, own) {
        // La luz del cono (afuera y arriba) mezclada con la de la placa.
        final cq = Vector3((q.x - center.x) / (radii.x * radii.x), 0.55 / radii.y,
            (q.z - center.z) / (radii.z * radii.z));
        final cone = cq.length2 > 1e-12 ? cq.normalized() : upY;
        final n = (own * 0.4 + cone * 0.6)..normalize();
        // La cara de abajo de la placa, verde azulado más oscuro.
        final under = own.dot(y) < 0 ? 0.72 : 1.0;
        return (n, col * under);
      });
    }

    // Una fronda: de [origin] hacia [axis], largo [len], cae [drop] en la
    // punta (parábola), como `_frondCard`.
    void frond(Vector3 origin, Vector3 axis, double len, double drop,
        {required double width, required double tone}) {
      final a = axis.normalized();
      Vector3 at(double t) => origin + a * (len * t) - upY * (drop * t * t);
      Vector3 slope(double t) => a * len - upY * (2 * drop * t);
      if (coarse) {
        plate(at(0.52), slope(0.52), len * 0.55, len * width * 0.42,
            len * 0.07, tone);
        return;
      }
      // Dos placas encimadas: la de adentro ancha, la de la punta angosta.
      const ts = [0.34, 0.74];
      const ls = [0.36, 0.3];
      const ws = [0.4, 0.3];
      for (var k = 0; k < 2; k++) {
        plate(at(ts[k]), slope(ts[k]), len * ls[k], len * width * ws[k],
            len * 0.07, tone + 0.08 * k);
      }
    }

    var lastTier = -1, inTier = 0;
    for (final (base, _, tip, _, tier) in _pineBranches) {
      inTier = tier == lastTier ? inTier + 1 : 0;
      lastTier = tier;
      final thin = coarse && _pineLod1Half;
      if (thin && inTier.isOdd) continue;
      final jitter = 0.92 + 0.16 * rng.nextDouble();
      final d = tip - base;
      final out = Vector3(d.x, 0, d.z);
      final len = out.length;
      if (len < 1e-4) continue;
      out.scale(1 / len);
      final hRel = base.y / h;
      frond(base, out, len * (thin ? 1.15 : 1.1), (base.y - tip.y) * 0.75,
          width: thin ? 1.25 : 0.85,
          tone: (0.25 + 0.45 * hRel) * jitter);
    }
    // La punta: dos pisos chicos más caídos y un pico parado.
    final top = _pineTrunkTop >= 0 ? _at(_pineTrunkTop) : Vector3(0, 0.9 * h, 0);
    if (_pineTierLevels.isNotEmpty) {
      final (y0, r0, _) = _pineTierLevels.last;
      final y1 = top.y;
      const levels = 2;
      for (var k = 1; k <= levels; k++) {
        final f = k / (levels + 1);
        final len = r0 * (1 - f * 0.7) * 0.85;
        final turn = rng.nextDouble() * 2 * math.pi;
        final at = Vector3(top.x, y0 + (y1 - y0) * f, top.z);
        const m = 4;
        for (var j = 0; j < m; j++) {
          if (coarse && j.isOdd) continue;
          final a = turn + j * 2 * math.pi / m;
          frond(at, Vector3(math.cos(a), 0, math.sin(a)), len, len * 0.5,
              width: coarse ? 1.25 : 0.85, tone: 0.8);
        }
      }
      final spike = 0.1 * h;
      plate(top + upY * (spike * 0.1), upY, spike * 0.55, spike * 0.16,
          spike * 0.16, 0.85);
    }
    return b.build();
  }

  /// Piezas facetadas de la copa de hoja ancha (§3.16), una sola vez:
  /// los dos LOD las ponen en el mismo lugar.
  List<_Facet>? _facetPieces;

  List<_Facet> _crownPieces() {
    final c = s.crownCenter, r = s.crownRadii;
    final birch = kind == PlantKind.birch;
    // Verdes de la especie, más claros (como el roble facetado).
    final lo = s.dark + (s.light - s.dark) * 0.3;
    final hi = (s.light * 1.3)..clamp(Vector3.zero(), Vector3.all(1));
    final out = <_Facet>[];
    final ico = facetIcosahedron();
    _Facet piece(Vector3 at, Vector3 size, double tone, double weight,
        {bool curtain = false, int step = 0}) {
      final yaw = Matrix3.rotationY(rng.nextDouble() * 2 * math.pi);
      // Las cortinas, husos (bipirámide parada, 12 caras).
      final fine = <Vector3>[
        for (final v in curtain ? facetBipyramid : ico)
          yaw *
              (Vector3(v.x * size.x, v.y * size.y, v.z * size.z) *
                  (0.86 + 0.28 * rng.nextDouble())),
      ];
      final coarse = <Vector3>[
        for (final v in facetAntiprism)
          yaw * Vector3(v.x * size.x, v.y * size.y, v.z * size.z) * 1.18,
      ];
      final warm = rng.nextDouble() * 2 - 1;
      final tint = Vector3(1 + 0.12 * warm, 1 + 0.04 * rng.nextDouble(),
          1 - 0.18 * warm);
      final col = (lo + (hi - lo) * tone.clamp(0.0, 1.0))..multiply(tint);
      return _Facet(at, fine, coarse, col, rng.nextDouble(),
          weight.clamp(0.0, 1.0), curtain: curtain, step: step);
    }

    void strand(Vector3 top, double len, double width, Vector3 outward,
        double tone) {
      final warm = rng.nextDouble() * 2 - 1;
      final tint = Vector3(1 + 0.1 * warm, 1, 1 - 0.14 * warm);
      _facetStrands.add(_Strand(top, len, width, outward,
          (lo + (hi - lo) * tone.clamp(0.0, 1.0))..multiply(tint),
          rng.nextDouble(), rng.nextDouble() * math.pi));
    }

    for (final bl in _blobs) {
      if (bl.core) continue;
      if (bl.curtain) {
        // Sauce (§22): la cortina, dos tiras lado a lado desde arriba de
        // la masa hasta abajo.
        final h = ((bl.c.y - (c.y - r.y)) / (2 * r.y)).clamp(0.0, 1.0);
        final flat = Vector3(bl.c.x - c.x, 0, bl.c.z - c.z);
        final out0 = flat.length2 > 1e-6 ? flat.normalized() : Vector3(1, 0, 0);
        final side = Vector3(-out0.z, 0, out0.x);
        for (final k in const [-1.0, 1.0]) {
          strand(
              bl.c + Vector3(0, bl.r.y, 0) + side * (k * bl.r.x * 0.35),
              2 * bl.r.y * (0.9 + 0.2 * rng.nextDouble()),
              bl.r.x * 0.42,
              out0,
              0.25 + 0.3 * h + 0.15 * rng.nextDouble());
        }
        continue;
      }
      final h = ((bl.c.y - (c.y - r.y)) / (2 * r.y)).clamp(0.0, 1.0);
      final flat = Vector3(bl.c.x - c.x, 0, bl.c.z - c.z);
      final facing = ((flat.length2 > 1e-6 ? flat.normalized() : Vector3.zero()) +
          Vector3(0, 0.6, 0))
        ..normalize();
      final mean = (bl.r.x + bl.r.y + bl.r.z) / 3;
      // El abedul, ralo: menos piezas y más chicas.
      final n = bl.loose
          ? (birch ? 4 : 3)
          : switch (kind) {
              // §3.16 e2: algo más tupido (s1 quedaba pelado).
              PlantKind.birch => 9,
              // El sauce: copa baja y chica; lo que se lee son las cortinas.
              PlantKind.willow => 5,
              _ => 8,
            };
      final size = mean * (birch ? 0.33 : 0.36);
      final dirs = [
        for (final d in fibonacciSphere(n * 2))
          if (d.dot(facing) > -0.3) d,
      ]..sort((a, b) => b.dot(facing).compareTo(a.dot(facing)));
      final turn = Matrix3.rotationY(rng.nextDouble() * 2 * math.pi);
      for (final d0 in dirs.take(n)) {
        final d = (turn * d0)..normalize();
        final o = (d.dot(facing) * 0.5 + 0.5).clamp(0.0, 1.0);
        final at = bl.c +
            Vector3(d.x * bl.r.x, d.y * bl.r.y, d.z * bl.r.z) *
                (0.62 + 0.16 * rng.nextDouble());
        final sz = size * (0.8 + 0.4 * rng.nextDouble());
        out.add(piece(at, Vector3(sz, sz * 0.75, sz),
            0.15 + 0.35 * h + 0.35 * o + 0.25 * (rng.nextDouble() - 0.5),
            (0.5 + 0.5 * o) * (0.6 + 0.4 * h)));
        // Sauce: del borde de la copa cuelgan tiras, así cae por todos
        // lados y no solo donde hay cortina.
        if (kind == PlantKind.willow && !bl.loose && d.y < 0.35 &&
            rng.nextDouble() < 0.6) {
          final len = (at.y - s.height * 0.25) * (0.45 + 0.3 * rng.nextDouble());
          if (len > 0.5) {
            final o2 = Vector3(d.x, 0, d.z);
            strand(at - Vector3(0, sz * 0.35, 0), len, sz * 0.4,
                o2.length2 > 1e-6 ? o2.normalized() : facing,
                0.2 + 0.3 * h + 0.15 * rng.nextDouble());
          }
        }
      }
    }
    return out;
  }

  /// Copa facetada de hoja ancha (§3.16, etapa 1 del abedul, el
  /// tallForest y el sauce): las masas de siempre ([_masses]), cada una
  /// un racimo de icosaedros chicos sobre su mitad de afuera, sin núcleo
  /// (entre pieza y pieza se ve cielo y rama); las cortinas del sauce,
  /// filas de husos que cuelgan, y del borde de la copa, hebras de 3
  /// husos (cae por todos lados). LOD1: las mismas piezas como
  /// antiprismas; la mitad más grande de las de las masas y un solo huso
  /// largo por cortina o hebra.
  MeshArrays _crownFacets({required bool coarse}) {
    final pieces = _facetPieces ??= _crownPieces();
    final b = MeshBuilder();
    final c = s.crownCenter, r = s.crownRadii;
    Vector3 crownNormal(Vector3 p) {
      final q = Vector3((p.x - c.x) / (r.x * r.x), (p.y - c.y) / (r.y * r.y),
          (p.z - c.z) / (r.z * r.z));
      return q.length2 > 1e-12 ? q.normalized() : Vector3(0, 1, 0);
    }

    var kept = pieces;
    if (coarse) {
      final masses = [for (final p in pieces) if (!p.curtain) p]
        ..sort((a, b) => b.fine.first.length2.compareTo(a.fine.first.length2));
      kept = [
        // El abedul tiene pocas: de lejos quedaba pelado.
        ...masses.take(
            (masses.length * (kind == PlantKind.birch ? 0.65 : 0.6)).ceil()),
        // Cada hebra o cortina, un solo huso largo.
        for (final p in pieces) if (p.curtain && p.step == 0) p,
      ];
    }
    // De lejos, una tira de cada dos (más ancha).
    for (var i = 0; i < _facetStrands.length; i++) {
      if (coarse && i.isOdd) continue;
      _drawStrand(b, _facetStrands[i], coarse: coarse, crownNormal: crownNormal);
    }
    for (final p in kept) {
      // De lejos, la hebra es su primer huso, más largo (el antiprisma
      // estirado se leía como caja).
      final local = coarse
          ? (p.curtain
              ? [for (final v in p.fine) Vector3(v.x * 1.15, v.y * 2.6, v.z * 1.15)]
              : p.coarse)
          : p.fine;
      final at = coarse && p.curtain
          ? p.at - Vector3(0, local.map((v) => v.y).reduce(math.max) * 0.6, 0)
          : p.at;
      addFacetPiece(b, at, local,
          p.curtain
              ? facetBipyramidFaces
              : (coarse ? facetAntiprismFaces : facetIcoFaces),
          phase: p.phase, weight: p.weight, vertex: (q, own) {
        final n = (own * 0.4 + crownNormal(q) * 0.6)..normalize();
        final under = 0.86 + 0.14 * (n.y * 0.5 + 0.5);
        return (n, p.color * under);
      });
    }
    return b.build();
  }

  /// Tiras del sauce (§3.16 e2), del primer armado de la copa.
  final _facetStrands = <_Strand>[];

  /// Una tira del sauce (§3.16 e2): un tubo facetado de 4 lados y 4
  /// tramos (de lejos 3 lados y 2 tramos, una de cada dos y más ancha), chato (0,55 de fondo), que cae de [_Strand.top] con algo de
  /// panza hacia afuera y se angosta hasta la punta. Sin cintura: una
  /// sola superficie continua. El peso del vaivén crece hacia abajo
  /// (0,25 → 1): la tira se dobla como cortina, no se mueve entera.
  void _drawStrand(MeshBuilder b, _Strand t,
      {required bool coarse, required Vector3 Function(Vector3) crownNormal}) {
    final rings = coarse ? 2 : 4;
    final sides = coarse ? 3 : 4;
    final up = Vector3(0, 1, 0);
    final out = t.outward;
    final side = Vector3(-out.z, 0, out.x);
    final ids = <List<int>>[];
    final centers = <Vector3>[];
    for (var k = 0; k <= rings; k++) {
      final f = k / rings;
      final at = t.top - up * (t.len * f) + out * (t.len * 0.1 * math.sin(math.pi * f * 0.7));
      centers.add(at);
      final w = t.width * (1 - 0.85 * math.pow(f, 1.3)) * (coarse ? 1.5 : 1);
      final ring = <int>[];
      for (var j = 0; j < sides; j++) {
        final a = t.twist + 2 * math.pi * (j + 0.5 * (k % 2)) / sides;
        final radial = side * math.cos(a) + out * (math.sin(a) * 0.55);
        final q = at + radial * w;
        final n = (radial.normalized() * 0.5 + crownNormal(q) * 0.5)..normalize();
        final shade = 0.92 - 0.12 * f;
        ring.add(b.vertex(q, n, t.color * shade, SurfaceMark.facetLeaves,
            u: t.phase, v: 0.25 + 0.75 * f));
      }
      ids.add(ring);
    }
    void tri(int a, int c, int d, Vector3 mid) {
      final pa = b.positionOf(a), pc = b.positionOf(c), pd = b.positionOf(d);
      final outward =
          (pc - pa).cross(pd - pa).dot((pa + pc + pd) / 3.0 - mid) > 0;
      outward ? b.triangle(a, c, d) : b.triangle(a, d, c);
    }
    for (var k = 0; k < rings; k++) {
      final mid = (centers[k] + centers[k + 1]) * 0.5;
      for (var j = 0; j < sides; j++) {
        final a0 = ids[k][j], a1 = ids[k][(j + 1) % sides];
        final b0 = ids[k + 1][j], b1 = ids[k + 1][(j + 1) % sides];
        tri(a0, a1, b0, mid);
        tri(a1, b1, b0, mid);
      }
    }
    // Tapa de arriba (dentro de la copa, pero que no quede abierta).
    for (var j = 1; j + 1 < sides; j++) {
      tri(ids[0][0], ids[0][j], ids[0][j + 1], centers[0] + up);
    }
  }

  /// LOD1 del pino con hexágonos (antes de la tanda del 2026-12-16: 44 %
  /// del hexágono quedaba vacío). Ahora el LOD1 usa el mismo contorno
  /// ajustado de dos mitades que el LOD0.
  static const _pineHexLod1 = false;

  /// LOD1 con una fronda de cada dos (prueba de rendimiento).
  static const _pineLod1Half = true;

  /// Una fronda del atlas ([variant]) desde [origin] hacia [axis], de
  /// largo [len] (la fronda mide 1 en el atlas), cayendo [drop] en la
  /// punta (parábola) y con [width] de su ancho. El plano se pliega en
  /// «V» por el tallo (cada mitad baja 0,35 rad) y se recorta al contorno
  /// de la casilla ([FrondFrame.halves]).
  void _frondCard(MeshBuilder b, ClumpAtlas atlas, int variant, Vector3 origin,
      Vector3 axis, double len, double drop,
      {required double width, required double tone, Vector3? side,
      bool coarse = false, bool lightBack = false}) {
    final upY = Vector3(0, 1, 0);
    final a = axis.normalized();
    // El +z de la fronda (§3.11): x × y.
    final sd = (side ?? a.cross(upY))..normalize();
    final u = sd.cross(a)..normalize(); // la cara de arriba
    const fold = 0.35;
    final cf = math.cos(fold), sf = math.sin(fold);
    final frame = atlas.frondFrames[variant];
    Vector3 at(double x, double z) =>
        origin +
        a * (len * x) -
        upY * (drop * x * x) +
        sd * (z * len * width * cf) -
        u * (z.abs() * len * width * sf);
    // Hacia dónde mira la fronda (para la luz del cono): afuera del tronco.
    final cone = (Vector3(a.x, 0, a.z).length2 > 1e-6
            ? Vector3(a.x, 0, a.z).normalized()
            : Vector3(sd.x, 0, sd.z).normalized()) +
        upY * 0.55;
    cone.normalize();
    // La cara de abajo deja pasar algo de luz (§3.11, tanda del
    // 2026-12-16: era un techo oscuro): más clara y con la normal menos
    // hacia el suelo.
    final under = Vector3(0.44, 0.58, 0.52);
    if (coarse && _pineHexLod1) {
      // Nivel simple: un hexágono por cara, con las orillas caídas. La luz
      // del pliegue la imita la normal: cada orilla se inclina a su lado.
      final outline = frame.coarseOutline;
      final along = a * len - upY * (drop * 1.0);
      var pn = along.cross(sd)..normalize();
      if (pn.dot(u) < 0) pn = -pn;
      var zMax = 1e-6;
      for (final q in outline) {
        zMax = math.max(zMax, q.y.abs());
      }
      final top = <int>[], bottom = <int>[];
      for (final q in outline) {
        // Las orillas bajan como la «V» (el hexágono no tiene vértice en
        // el tallo: queda una teja combada); de canto plana dejaba huecos.
        final p = at(q.x, q.y);
        final uv = atlas.frondUv(variant, q.x, q.y);
        final ao = (0.55 + 0.35 * q.x.clamp(0.0, 1.0)) * tone;
        final side = sd * (0.35 * q.y / zMax);
        final nTop = (cone * 0.5 + pn * 0.3 + upY * 0.2 + side)..normalize();
        final ct = packCardUv(uv, pn);
        top.add(b.vertex(p, nTop, Vector3.all(ao), SurfaceMark.frondCard,
            u: ct.x, v: ct.y));
        final nBot = lightBack ? nTop : (-pn * 0.6 + upY * 0.1)
          ..normalize();
        final cb = packCardUv(uv, -pn);
        bottom.add(b.vertex(p, nBot,
            lightBack ? Vector3.all(ao) : under * (0.75 + 0.25 * ao),
            SurfaceMark.frondCard, u: cb.x, v: cb.y));
      }
      for (var k = 1; k + 1 < outline.length; k++) {
        for (final (v, flip) in [(top, false), (bottom, true)]) {
          final pa = b.positionOf(v[0]), pb = b.positionOf(v[k]);
          final pc = b.positionOf(v[k + 1]);
          final ccw = (pb - pa).cross(pc - pa).dot(pn) > 0;
          if (ccw != flip) {
            b.triangle(v[0], v[k], v[k + 1]);
          } else {
            b.triangle(v[0], v[k + 1], v[k]);
          }
        }
      }
      return;
    }
    for (var hi = 0; hi < 2; hi++) {
      final sign = hi == 0 ? 1.0 : -1.0;
      // La normal del plano de esta mitad, en el medio de la fronda.
      final along = a * len - upY * (drop * 1.0);
      final across = sd * (sign * cf) - u * sf;
      var pn = along.cross(across)..normalize();
      if (pn.dot(u) < 0) pn = -pn;
      final outline = frame.halves[hi];
      final top = <int>[], bottom = <int>[];
      for (final st in outline) {
        for (final zz in [0.0, sign * st.z]) {
          final p = at(st.x, zz);
          final uv = atlas.frondUv(variant, st.x, zz);
          // Hondo junto al tronco (lo tapa el piso de encima), claro afuera.
          final ao = (0.55 + 0.35 * st.x.clamp(0.0, 1.0)) * tone;
          final nTop = (cone * 0.5 + pn * 0.3 + upY * 0.2)..normalize();
          final ct = packCardUv(uv, pn);
          top.add(b.vertex(p, nTop, Vector3.all(ao), SurfaceMark.frondCard,
              u: ct.x, v: ct.y));
          // El pico (parado) tiene las dos caras al sol.
          final nBot = lightBack ? nTop : (-pn * 0.6 + upY * 0.1)
            ..normalize();
          final cb = packCardUv(uv, -pn);
          bottom.add(b.vertex(p, nBot,
              lightBack ? Vector3.all(ao) : under * (0.75 + 0.25 * ao),
              SurfaceMark.frondCard, u: cb.x, v: cb.y));
        }
      }
      // Tiras entre puntos vecinos del contorno; en la punta y en la base
      // el borde toca el tallo y el tramo es un solo triángulo.
      void tri(List<int> v, int i, int j, int k, bool flip) {
        final pa = b.positionOf(v[i]), pb = b.positionOf(v[j]);
        final pc = b.positionOf(v[k]);
        final n = (pb - pa).cross(pc - pa);
        if (n.length2 < 1e-12) return;
        if ((n.dot(pn) > 0) != flip) {
          b.triangle(v[i], v[j], v[k]);
        } else {
          b.triangle(v[i], v[k], v[j]);
        }
      }

      for (var k = 0; k + 1 < outline.length; k++) {
        final i0 = 2 * k, i1 = 2 * k + 1, j0 = 2 * k + 2, j1 = 2 * k + 3;
        for (final (v, flip) in [(top, false), (bottom, true)]) {
          tri(v, i0, j0, j1, flip);
          tri(v, i0, j1, i1, flip);
        }
      }
    }
  }


  /// Helecho: una fronda (o dos tarjetas) por hoja del abanico.
  MeshArrays _fernCards({required bool coarse}) {
    final b = MeshBuilder();
    for (final (a, lift) in _fronds) {
      final out = Vector3(math.cos(a), 0, math.sin(a));
      final len = s.crownRadii.x * 0.95;
      final parts = coarse ? 1 : 2;
      for (var k = 0; k < parts; k++) {
        final t0 = k / parts, t1 = (k + 1) / parts;
        Vector3 at(double t) => out * (len * t) +
            Vector3(0, math.sin(math.pi * t * 0.85) * s.height * lift + 0.03, 0);
        final p0 = at(t0), p1 = at(t1);
        final along = p1 - p0;
        final face = Vector3(0, 1, 0) + out * 0.2;
        _card(b, (p0 + p1) * 0.5, face, along.length * 0.55,
            s.blob * (coarse ? 0.9 : 0.8), LeafShape.frond, along: along);
      }
    }
    return b.build();
  }

  Vector3 _randomDir() {
    while (true) {
      final v = Vector3(rng.nextDouble() * 2 - 1, rng.nextDouble() * 2 - 1,
          rng.nextDouble() * 2 - 1);
      final l = v.length2;
      if (l > 1e-4 && l <= 1) return v..normalize();
    }
  }

  /// Oscuro abajo y adentro, claro arriba y afuera, con manchas (§16.1):
  /// claro arriba de cada masa (o piso) y oscuro abajo; lo hondo dentro
  /// de la copa, además, más oscuro y frío (la sombra azul verdosa).
  Vector3 _leafColor(Vector3 p, {_Blob? mass, double? local}) {
    final c = s.crownCenter, r = s.crownRadii;
    final h = ((p.y - (c.y - r.y)) / (2 * r.y)).clamp(0.0, 1.0);
    final q = Vector3((p.x - c.x) / r.x, (p.y - c.y) / r.y, (p.z - c.z) / r.z);
    final out = q.length.clamp(0.0, 1.0);
    final spot = _noise(p.x * 1.7, p.y * 1.7, p.z * 1.7);
    final own = local ??
        (mass != null && !mass.core && !mass.curtain
            ? ((p.y - (mass.c.y - mass.r.y)) / (2 * mass.r.y)).clamp(0.0, 1.0)
            : h);
    final t = (0.05 + 0.25 * h + 0.3 * own + 0.25 * out + 0.2 * (spot - 0.5))
        .clamp(0.0, 1.0);
    final col = s.dark + (s.light - s.dark) * t;
    if (_blobs.isEmpty) return col;
    final deep = (-_field(p.x, p.y, p.z) / math.max(s.blob * 0.8, 0.05))
        .clamp(0.0, 1.0);
    return Vector3(col.x * (1 - 0.28 * deep), col.y * (1 - 0.16 * deep),
        col.z * (1 - 0.05 * deep));
  }

  /// Bayas: octaedros chicos sobre la superficie de la mata.
  MeshArrays _berries() {
    final b = MeshBuilder();
    final red = rng.nextBool();
    final color = red ? Vector3(0.55, 0.04, 0.07) : Vector3(0.28, 0.07, 0.42);
    final n = 8 + rng.nextInt(7);
    for (var k = 0; k < n; k++) {
      final dir = Vector3(rng.nextDouble() - 0.5, rng.nextDouble() * 0.8,
          rng.nextDouble() - 0.5)
        ..normalize();
      var p = s.crownCenter.clone();
      for (var step = 0; step < 60 && _field(p.x, p.y, p.z) < 0; step++) {
        p += dir * 0.02;
      }
      // Chiquitas (de lejos, puntitos; no cuadrados).
      const r = 0.028;
      final first = b.vertexCount;
      final axes = [
        Vector3(1, 0, 0), Vector3(-1, 0, 0), Vector3(0, 1, 0),
        Vector3(0, -1, 0), Vector3(0, 0, 1), Vector3(0, 0, -1),
      ];
      for (final a in axes) {
        b.vertex(p + a * r, a, color * (0.8 + 0.4 * rng.nextDouble()),
            SurfaceMark.plain);
      }
      const faces = [
        [0, 2, 4], [4, 2, 1], [1, 2, 5], [5, 2, 0],
        [4, 3, 0], [1, 3, 4], [5, 3, 1], [0, 3, 5],
      ];
      for (final f in faces) {
        // Orden para que miren hacia afuera.
        final pa = b.positionOf(first + f[0]);
        final pb = b.positionOf(first + f[1]);
        final pc = b.positionOf(first + f[2]);
        final nrm = (pb - pa).cross(pc - pa);
        if (nrm.dot((pa + pb + pc) / 3 - p) >= 0) {
          b.triangle(first + f[0], first + f[1], first + f[2]);
        } else {
          b.triangle(first + f[0], first + f[2], first + f[1]);
        }
      }
    }
    return b.build();
  }

  // --- Medidas ----------------------------------------------------------

  static (Vector3, double) _bounds(MeshArrays m) {
    var lo = Vector3.all(double.infinity), hi = Vector3.all(-double.infinity);
    for (var i = 0; i < m.vertexCount; i++) {
      final p = m.position(i);
      Vector3.min(lo, p, lo);
      Vector3.max(hi, p, hi);
    }
    final c = (lo + hi) * 0.5;
    var r = 0.0;
    for (var i = 0; i < m.vertexCount; i++) {
      r = math.max(r, m.position(i).distanceTo(c));
    }
    return (c, r);
  }

  // Ruido de valor 3D (0..1), determinista por [noiseSeed].
  double _noise(double x, double y, double z) {
    final ix = x.floor(), iy = y.floor(), iz = z.floor();
    final fx = x - ix, fy = y - iy, fz = z - iz;
    final ux = fx * fx * (3 - 2 * fx);
    final uy = fy * fy * (3 - 2 * fy);
    final uz = fz * fz * (3 - 2 * fz);
    double h(int a, int b, int c) {
      var n = (a * 73856093) ^ (b * 19349663) ^ (c * 83492791) ^ noiseSeed;
      n = (n ^ (n >> 13)) * 1274126177;
      n = n ^ (n >> 16);
      return (n & 0xffff) / 0xffff;
    }

    double lerp(double a, double b, double t) => a + (b - a) * t;
    return lerp(
      lerp(lerp(h(ix, iy, iz), h(ix + 1, iy, iz), ux),
          lerp(h(ix, iy + 1, iz), h(ix + 1, iy + 1, iz), ux), uy),
      lerp(lerp(h(ix, iy, iz + 1), h(ix + 1, iy, iz + 1), ux),
          lerp(h(ix, iy + 1, iz + 1), h(ix + 1, iy + 1, iz + 1), ux), uy),
      uz,
    );
  }
}
