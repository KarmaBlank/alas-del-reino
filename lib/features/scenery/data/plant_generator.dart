import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

import 'mesh_arrays.dart';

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
  dryBush;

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
}

/// Todas las variantes de todas las especies, en orden de
/// [plantPrototype].
List<PlantVariant> buildPlantVariants(int seed) => [
  for (final k in PlantKind.values)
    for (var v = 0; v < plantVariantsOf(k); v++) buildPlant(k, seed, v),
];

/// Una variante de [kind] (determinista por [seed] y [variant]).
PlantVariant buildPlant(PlantKind kind, int seed, int variant) {
  final rng = math.Random(seed * 31337 + kind.index * 7907 + variant * 613);
  final spec = _specFor(kind, rng);
  return _Grower(kind, spec, rng, seed ^ (kind.index << 8) ^ variant).grow();
}

/// Medidas de una variante sin armar su malla (para la colisión y el
/// reparto, que se arman parche por parche): las mismas que da
/// [buildPlant], salvo que el alto es el de la especie y no el medido.
({double height, double trunkRadius, Vector3 crownCenter, Vector3 crownRadii})
    measurePlant(PlantKind kind, int seed, int variant) {
  final rng = math.Random(seed * 31337 + kind.index * 7907 + variant * 613);
  final s = _specFor(kind, rng);
  return (
    height: s.height,
    trunkRadius: s.trunkRadius,
    crownCenter: s.crownCenter,
    crownRadii: s.crownRadii,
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

_Spec _specFor(PlantKind kind, math.Random rng) {
  double between(double a, double b) => a + (b - a) * rng.nextDouble();
  Vector3 hue(Vector3 c) => c * between(0.9, 1.1);
  switch (kind) {
    case PlantKind.tallForest:
      final h = between(9, 14), r = between(2.5, 3.5);
      return _Spec(
        height: h, trunkRadius: between(0.2, 0.26), trunkTop: 0.4 * h,
        crownCenter: Vector3(0, 0.67 * h, 0),
        crownRadii: Vector3(r, 0.33 * h, r * between(0.85, 1)),
        attractors: 260, step: 0.45, influence: 3.0, kill: 0.7,
        blob: 1.05, blobFlat: 0.8, minBranch: 0.05,
        dark: hue(Vector3(0.04, 0.12, 0.1)), light: hue(Vector3(0.3, 0.4, 0.1)),
        bark: Vector3(0.42, 0.27, 0.17), lean: 0.04, twist: 0.12, card: 0.8,
      );
    case PlantKind.oak:
      final h = between(5, 8), r = between(3, 4.5);
      return _Spec(
        height: h, trunkRadius: between(0.28, 0.36), trunkTop: 0.32 * h,
        crownCenter: Vector3(0, 0.62 * h, 0),
        crownRadii: Vector3(r, 0.36 * h, r * between(0.8, 0.95)),
        attractors: 230, step: 0.4, influence: 2.8, kill: 0.6,
        blob: 1.15, blobFlat: 0.75, minBranch: 0.05,
        dark: hue(Vector3(0.05, 0.14, 0.11)), light: hue(Vector3(0.38, 0.44, 0.12)),
        bark: Vector3(0.44, 0.28, 0.17), lean: 0.1, twist: 0.2,
        card: 0.85,
      );
    case PlantKind.pine:
      final h = between(7, 12), r = between(1.9, 2.6);
      return _Spec(
        height: h, trunkRadius: between(0.15, 0.2), trunkTop: 0.9 * h,
        crownCenter: Vector3(0, 0.52 * h, 0),
        crownRadii: Vector3(r, 0.42 * h, r),
        attractors: 0, step: 0.5, influence: 0, kill: 0,
        blob: 0, blobFlat: 0.3, minBranch: 0.05,
        dark: hue(Vector3(0.025, 0.08, 0.075)), light: hue(Vector3(0.14, 0.26, 0.12)),
        bark: Vector3(0.36, 0.2, 0.12),
      );
    case PlantKind.birch:
      final h = between(6, 9), r = between(1.25, 1.75);
      return _Spec(
        height: h, trunkRadius: between(0.1, 0.13), trunkTop: 0.42 * h,
        crownCenter: Vector3(0, 0.68 * h, 0),
        crownRadii: Vector3(r, 0.3 * h, r),
        attractors: 130, step: 0.35, influence: 1.8, kill: 0.45,
        blob: 0.6, blobFlat: 0.85, minBranch: 0.03,
        dark: hue(Vector3(0.07, 0.19, 0.1)), light: hue(Vector3(0.42, 0.5, 0.14)),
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
        dark: hue(Vector3(0.08, 0.19, 0.12)), light: hue(Vector3(0.4, 0.48, 0.18)),
        bark: Vector3(0.38, 0.28, 0.18), lean: 0.18, twist: 0.15, card: 0.6,
      );
    case PlantKind.roundBush:
    case PlantKind.berryBush:
      final h = between(0.6, 1.0);
      return _Spec(
        height: h, trunkRadius: 0, trunkTop: 0,
        crownCenter: Vector3(0, 0.45 * h, 0),
        crownRadii: Vector3(0.6 * h, 0.5 * h, 0.6 * h),
        attractors: 0, step: 0, influence: 0, kill: 0,
        blob: 0.36 * h, blobFlat: 0.8, minBranch: 0,
        dark: hue(Vector3(0.06, 0.16, 0.1)), light: hue(Vector3(0.34, 0.45, 0.12)),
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
        dark: hue(Vector3(0.07, 0.2, 0.08)), light: hue(Vector3(0.3, 0.5, 0.12)),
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
  }
}

// --- Crecimiento ---------------------------------------------------------

class _Blob {
  _Blob(this.c, this.r, {this.curtain = false});
  final Vector3 c, r;

  /// Cortina de sauce (tiras que cuelgan).
  final bool curtain;
}

/// Una tangente cualquiera a [n].
Vector3 tangentTo(Vector3 n) =>
    n.cross(n.y.abs() < 0.9 ? Vector3(0, 1, 0) : Vector3(1, 0, 0))..normalize();

class _Grower {
  _Grower(this.kind, this.s, this.rng, this.noiseSeed);

  final PlantKind kind;
  final _Spec s;
  final math.Random rng;
  final int noiseSeed;

  // Esqueleto: posición, padre y radio de cada nodo.
  final _px = <double>[], _py = <double>[], _pz = <double>[];
  final _parent = <int>[];
  final _radius = <double>[];
  final _blobs = <_Blob>[];

  /// Pino: ramas de cada piso (pie, punta, radio del piso) y los pisos
  /// (alto, radio).
  final _pineBranches = <(Vector3, Vector3, double)>[];
  final _pineTierLevels = <(double, double)>[];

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
      default:
        _tipBlobs();
        if (kind == PlantKind.willow) _curtains();
    }

    final fine = MeshBuilder(), coarse = MeshBuilder();
    if (_count > 1) {
      fine.append(_branches(sides: 4, minRadius: s.minBranch, max: s.maxBranches));
      coarse.append(_branches(
          sides: 4,
          minRadius: kind == PlantKind.dryBush ? s.minBranch * 3 : s.trunkRadius * 0.45,
          max: kind == PlantKind.dryBush ? 8 : 10));
    }
    // Racimos (topes de triángulos de §3: cada tarjeta son 4, doble cara).
    switch (kind) {
      case PlantKind.pine:
        fine.append(_pineCards(coarse: false));
        coarse.append(_pineCards(coarse: true));
      case PlantKind.fern:
        fine.append(_fernCards(coarse: false));
        coarse.append(_fernCards(coarse: true));
      case PlantKind.dryBush:
        break;
      default:
        final tree = kind.isTree;
        // Cada tarjeta se paga en píxeles en la escena y la profundidad
        // (§14): de cerca, 150 racimos algo más grandes y más afuera.
        fine.append(_clusterCards(tree ? 150 : 50, s.card * (tree ? 1.2 : 1.15)));
        coarse.append(_clusterCards(tree ? 38 : 9, s.card * (tree ? 2.1 : 1.8)));
    }
    final berries = kind == PlantKind.berryBush;
    if (berries) fine.append(_berries());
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

  bool _isTip(int i, List<int> children) => children[i] == 0;

  List<int> _children() {
    final c = List<int>.filled(_count, 0);
    for (final p in _parent) {
      if (p >= 0) c[p]++;
    }
    return c;
  }

  /// Copa: un elipsoide en cada punta de rama (o en una de cada tantas).
  void _tipBlobs() {
    final children = _children();
    final tips = [
      for (var i = 0; i < _count; i++)
        if (_isTip(i, children) && _py[i] > s.trunkTop * 0.8) i,
    ];
    final every = math.max(1, tips.length ~/ 120);
    for (var k = 0; k < tips.length; k += every) {
      final b = s.blob * (0.75 + 0.5 * rng.nextDouble());
      _blobs.add(_Blob(_at(tips[k]), Vector3(b, b * s.blobFlat, b)));
    }
    // Un núcleo para que no se vea el cielo a través de la copa.
    _blobs.add(_Blob(s.crownCenter, s.crownRadii * 0.6));
  }

  /// Sauce: cortinas que cuelgan de las puntas altas.
  void _curtains() {
    final tips = List.of(_blobs.take(_blobs.length - 1));
    // Las cortinas no llevan núcleo: sus tarjetas son tiras.
    final floor = s.height * 0.15;
    for (var k = 0; k < tips.length; k += 2) {
      final t = tips[k];
      final out = Vector3(t.c.x, 0, t.c.z);
      if (out.length < s.crownRadii.x * 0.45) continue;
      final drop = (t.c.y - floor) * (0.55 + 0.3 * rng.nextDouble());
      _blobs.add(_Blob(
        Vector3(t.c.x * 1.08, t.c.y - drop * 0.5, t.c.z * 1.08),
        Vector3(0.38, drop * 0.5, 0.38),
        curtain: true,
      ));
    }
  }

  /// Pino: pisos de ramas que salen del tronco y caen, más cortas hacia
  /// la punta (se agregan al esqueleto antes de los radios).
  void _pineSkeleton() {
    final h = s.height, r = s.crownRadii.x;
    final trunk = _count;
    final tiers = 7 + rng.nextInt(3);
    final y0 = 0.2 * h, y1 = 0.84 * h;
    for (var t = 0; t < tiers; t++) {
      final f = t / (tiers - 1);
      final y = y0 + (y1 - y0) * f;
      final rt = r * math.pow(1 - f * 0.85, 0.9).toDouble() + 0.25;
      _pineTierLevels.add((y, rt));
      // El nodo del tronco más cercano a esta altura.
      var at = 0;
      for (var i = 0; i < trunk; i++) {
        if ((_py[i] - y).abs() < (_py[at] - y).abs()) at = i;
      }
      final base = _at(at);
      final n = f > 0.7 ? 4 : 5 + rng.nextInt(2);
      final turn = rng.nextDouble() * math.pi;
      for (var k = 0; k < n; k++) {
        final a = turn + (k + 0.3 * (rng.nextDouble() - 0.5)) * 2 * math.pi / n;
        final len = rt * (0.85 + 0.25 * rng.nextDouble());
        final tip = Vector3(base.x + math.cos(a) * len, y - 0.3 * rt,
            base.z + math.sin(a) * len);
        final mid = base + (tip - base) * 0.5 + Vector3(0, 0.08 * rt, 0);
        final m = _addNode(mid.x, mid.y, mid.z, at);
        _addNode(tip.x, tip.y, tip.z, m);
        _pineBranches.add((base, tip, rt));
      }
    }
  }

  /// Arbusto: 5–8 masas en una cúpula.
  void _bushBlobs() {
    final n = 5 + rng.nextInt(4);
    final c = s.crownCenter, r = s.crownRadii;
    for (var k = 0; k < n; k++) {
      final a = rng.nextDouble() * 2 * math.pi;
      final out = 0.35 + 0.45 * rng.nextDouble();
      final b = s.blob * (0.8 + 0.4 * rng.nextDouble());
      _blobs.add(_Blob(
        Vector3(math.cos(a) * r.x * out * 0.7,
            c.y + (rng.nextDouble() - 0.4) * r.y * 0.6,
            math.sin(a) * r.z * out * 0.7),
        Vector3(b, b * s.blobFlat, b),
      ));
    }
    _blobs.add(_Blob(c, r * 0.45));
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
        if (_parent[i] >= 0 && _radius[i] >= minRadius) i,
    ]..sort((a, c) => _radius[c].compareTo(_radius[a]));
    for (final i in order.take(max)) {
      final p = _parent[i];
      final a = _at(p), c = _at(i);
      final dir = c - a;
      final len = dir.length;
      if (len < 1e-6) continue;
      dir.scale(1 / len);
      // Empieza algo antes, dentro del padre: sin huecos en las uniones.
      final start = a - dir * (_radius[p] * 0.5);
      final t1 = (dir.cross(dir.y.abs() < 0.9 ? Vector3(0, 1, 0) : Vector3(1, 0, 0)))
        ..normalize();
      final t2 = dir.cross(t1);
      final tone = 0.9 + 0.15 * rng.nextDouble();
      final low = <int>[], high = <int>[];
      for (var k = 0; k < sides; k++) {
        final ang = k * 2 * math.pi / sides;
        final n = t1 * math.cos(ang) + t2 * math.sin(ang);
        low.add(b.vertex(start + n * _radius[p], n, s.bark * (tone * 0.9),
            SurfaceMark.bark));
        high.add(b.vertex(c + n * _radius[i], n, s.bark * tone, SurfaceMark.bark));
      }
      for (var k = 0; k < sides; k++) {
        final k1 = (k + 1) % sides;
        // Antihorario visto desde afuera.
        b
          ..triangle(low[k], low[k1], high[k1])
          ..triangle(low[k], high[k1], high[k]);
      }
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
  void _card(MeshBuilder b, Vector3 p, Vector3 face, double hx, double hy,
      int shape, {Vector3? along}) {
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
    final color = _leafColor(p);
    final first = b.vertexCount;
    for (final (cx, cy) in const [(-1.0, -1.0), (1.0, -1.0), (1.0, 1.0), (-1.0, 1.0)]) {
      final q = p + right * (cx * hx) + up * (cy * hy);
      // La normal de la masa, algo abierta hacia la esquina: cada
      // racimo se ve redondeado.
      final n = (_sphereNormal(q) * 0.85 + (right * cx + up * cy) * 0.15)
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

  /// Copa de hoja ancha (o mata): [count] racimos de medio lado [size]
  /// sobre la superficie de las masas.
  MeshArrays _clusterCards(int count, double size) {
    final b = MeshBuilder();
    if (_blobs.isEmpty) return b.build();
    final weights = [for (final bl in _blobs) bl.r.x * bl.r.z + bl.r.y * bl.r.x];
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
      final depth = 0.66 + 0.26 * rng.nextDouble();
      final p = bl.c +
          Vector3(dir.x * bl.r.x, dir.y * bl.r.y, dir.z * bl.r.z) * depth;
      // Lo muy hondo no se ve: mejor gastar la tarjeta en el borde.
      if (_field(p.x, p.y, p.z) < -size * 0.6) continue;
      if (bl.curtain) {
        // Cortina de sauce: tiras que cuelgan, mirando hacia afuera.
        final out = Vector3(p.x, 0, p.z);
        if (out.length2 < 1e-6) out.setValues(1, 0, 0);
        out.normalize();
        _card(b, p, out + _randomDir() * 0.4, size * 1.3, size * 0.45,
            LeafShape.needles, along: Vector3(0, -1, 0));
      } else {
        // Mira hacia afuera de la masa, con un giro al azar.
        final face = _sphereNormal(p) + _randomDir() * 0.9;
        final k = 0.8 + 0.4 * rng.nextDouble();
        _card(b, p, face, size * k, size * k, LeafShape.cluster);
      }
      placed++;
    }
    return b.build();
  }

  /// Pino: tarjetas de agujas a lo largo de cada rama de piso, caídas, y
  /// unas pocas alrededor del tronco y en la punta. [coarse]: menos y más
  /// grandes.
  MeshArrays _pineCards({required bool coarse}) {
    final b = MeshBuilder();
    for (var i = 0; i < _pineBranches.length; i++) {
      if (coarse && i.isOdd) continue;
      final (base, tip, rt) = _pineBranches[i];
      final dir = tip - base;
      final len = dir.length;
      dir.normalize();
      final steps = coarse ? 1 : 2;
      final out = Vector3(dir.x, 0, dir.z)..normalize();
      for (var k = 0; k < steps; k++) {
        final t = coarse ? 0.55 : 0.32 + 0.36 * k;
        final p = base + dir * (len * t);
        // Casi horizontal, mirando arriba y algo hacia afuera; de cerca,
        // una segunda tarjeta cruzada da volumen a la rama.
        final hx = len * (coarse ? 0.66 : 0.46) * (1.1 - 0.2 * k);
        final face = Vector3(0, 1, 0) + out * 0.35 + _randomDir() * 0.25;
        _card(b, p, face, hx, hx * 0.62, LeafShape.needles, along: dir);
        if (!coarse && k < 1) {
          final side = out.cross(Vector3(0, 1, 0)) + Vector3(0, 0.5, 0);
          _card(b, p - Vector3(0, 0.08 * rt, 0), side, hx * 0.85, hx * 0.5,
              LeafShape.needles, along: dir);
        }
      }
    }
    // Relleno del cono: tarjetas paradas alrededor del tronco.
    final h = s.height;
    final ring = coarse ? 1 : 3;
    for (final (y, rt) in _pineTierLevels) {
      for (var k = 0; k < ring; k++) {
        final a = rng.nextDouble() * 2 * math.pi;
        final out = Vector3(math.cos(a), 0, math.sin(a));
        final p = Vector3(0, y - 0.15 * rt, 0) + out * (0.4 * rt);
        _card(b, p, out, 0.55 * rt, 0.42 * rt, LeafShape.needles,
            along: out - Vector3(0, 0.6, 0));
      }
    }
    // La punta: dos tarjetas cruzadas.
    for (var k = 0; k < 2; k++) {
      final a = k * math.pi / 2 + rng.nextDouble() * 0.3;
      final face = Vector3(math.cos(a), 0, math.sin(a));
      _card(b, Vector3(0, 0.89 * h, 0), face, 0.07 * h, 0.05 * h,
          LeafShape.needles, along: Vector3(0, 1, 0));
    }
    return b.build();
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

  /// Oscuro abajo y adentro, claro arriba y afuera, con manchas.
  Vector3 _leafColor(Vector3 p) {
    final c = s.crownCenter, r = s.crownRadii;
    final h = ((p.y - (c.y - r.y)) / (2 * r.y)).clamp(0.0, 1.0);
    final q = Vector3((p.x - c.x) / r.x, (p.y - c.y) / r.y, (p.z - c.z) / r.z);
    final out = q.length.clamp(0.0, 1.0);
    final spot = _noise(p.x * 1.7, p.y * 1.7, p.z * 1.7);
    final t = (0.05 + 0.5 * h + 0.3 * out + 0.2 * (spot - 0.5)).clamp(0.0, 1.0);
    return s.dark + (s.light - s.dark) * t;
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
      const r = 0.045;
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
