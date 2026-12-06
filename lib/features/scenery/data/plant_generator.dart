import 'dart:math' as math;
import 'dart:typed_data';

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
/// - **Copa**: unión suave de elipsoides en las puntas de las ramas,
///   abollada con ruido, pasada a malla facetada y cerrada con *marching
///   tetrahedra* (no necesita tablas y no deja agujeros). El pino arma su
///   copa con pisos; el sauce agrega cortinas que caen.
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

/// Variantes por especie (`scenery_v2.md` §10: 4 en vez de 6, para tener
/// menos mallas que dibujar).
const plantVariantsPerKind = 4;

/// Índice de prototipo de la variante [variant] de [kind].
int plantPrototype(PlantKind kind, int variant) =>
    kind.index * plantVariantsPerKind + variant;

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
    for (var v = 0; v < plantVariantsPerKind; v++) buildPlant(k, seed, v),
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
    this.lumps = 0.25,
    this.lean = 0,
    this.fineCells = 16,
    this.coarseCells = 6,
    this.maxBranches = 70,
  });

  final double height, trunkRadius, trunkTop;
  final Vector3 crownCenter, crownRadii;
  final int attractors;
  final double step, influence, kill, blob, blobFlat, minBranch, lumps, lean;
  final Vector3 dark, light, bark;
  final int fineCells, coarseCells, maxBranches;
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
        dark: hue(Vector3(0.04, 0.12, 0.05)), light: hue(Vector3(0.18, 0.34, 0.11)),
        bark: Vector3(0.24, 0.17, 0.11), lean: 0.04,
      );
    case PlantKind.oak:
      final h = between(5, 8), r = between(3, 4.5);
      return _Spec(
        height: h, trunkRadius: between(0.28, 0.36), trunkTop: 0.32 * h,
        crownCenter: Vector3(0, 0.62 * h, 0),
        crownRadii: Vector3(r, 0.36 * h, r * between(0.8, 0.95)),
        attractors: 230, step: 0.4, influence: 2.8, kill: 0.6,
        blob: 1.15, blobFlat: 0.75, minBranch: 0.05,
        dark: hue(Vector3(0.06, 0.15, 0.05)), light: hue(Vector3(0.28, 0.42, 0.12)),
        bark: Vector3(0.23, 0.17, 0.12), lean: 0.08, lumps: 0.3,
      );
    case PlantKind.pine:
      final h = between(7, 12), r = between(1.5, 2.2);
      return _Spec(
        height: h, trunkRadius: between(0.15, 0.2), trunkTop: 0.72 * h,
        crownCenter: Vector3(0, 0.52 * h, 0),
        crownRadii: Vector3(r, 0.42 * h, r),
        attractors: 0, step: 0.5, influence: 0, kill: 0,
        blob: 0, blobFlat: 0.3, minBranch: 0.05,
        dark: hue(Vector3(0.02, 0.07, 0.045)), light: hue(Vector3(0.08, 0.2, 0.1)),
        bark: Vector3(0.25, 0.15, 0.09), lumps: 0.15, fineCells: 18,
      );
    case PlantKind.birch:
      final h = between(6, 9), r = between(1.25, 1.75);
      return _Spec(
        height: h, trunkRadius: between(0.1, 0.13), trunkTop: 0.42 * h,
        crownCenter: Vector3(0, 0.68 * h, 0),
        crownRadii: Vector3(r, 0.3 * h, r),
        attractors: 130, step: 0.35, influence: 1.8, kill: 0.45,
        blob: 0.6, blobFlat: 0.85, minBranch: 0.03,
        dark: hue(Vector3(0.08, 0.2, 0.05)), light: hue(Vector3(0.3, 0.48, 0.14)),
        bark: Vector3(0.75, 0.73, 0.68), lean: 0.05, lumps: 0.35,
      );
    case PlantKind.willow:
      final h = between(5, 7), r = between(3, 4);
      return _Spec(
        height: h, trunkRadius: between(0.25, 0.32), trunkTop: 0.45 * h,
        crownCenter: Vector3(0, 0.74 * h, 0),
        crownRadii: Vector3(r, 0.24 * h, r),
        attractors: 180, step: 0.4, influence: 2.6, kill: 0.6,
        blob: 0.8, blobFlat: 0.7, minBranch: 0.05,
        dark: hue(Vector3(0.09, 0.19, 0.07)), light: hue(Vector3(0.32, 0.45, 0.19)),
        bark: Vector3(0.22, 0.18, 0.12), lean: 0.18,
      );
    case PlantKind.roundBush:
    case PlantKind.berryBush:
      final h = between(0.6, 1.0);
      return _Spec(
        height: h, trunkRadius: 0, trunkTop: 0,
        crownCenter: Vector3(0, 0.45 * h, 0),
        crownRadii: Vector3(0.6 * h, 0.5 * h, 0.6 * h),
        attractors: 0, step: 0, influence: 0, kill: 0,
        blob: 0.36 * h, blobFlat: 0.8, minBranch: 0, lumps: 0.4,
        dark: hue(Vector3(0.07, 0.17, 0.05)), light: hue(Vector3(0.3, 0.46, 0.12)),
        bark: Vector3(0.2, 0.15, 0.1), fineCells: 12, coarseCells: 4,
      );
    case PlantKind.fern:
      final h = between(0.35, 0.55);
      return _Spec(
        height: h, trunkRadius: 0, trunkTop: 0,
        crownCenter: Vector3(0, 0.5 * h, 0),
        crownRadii: Vector3(1.4 * h, 0.6 * h, 1.4 * h),
        attractors: 0, step: 0, influence: 0, kill: 0,
        blob: 0.42 * h, blobFlat: 0.45, minBranch: 0,
        dark: hue(Vector3(0.08, 0.22, 0.05)), light: hue(Vector3(0.28, 0.5, 0.11)),
        bark: Vector3(0.2, 0.15, 0.1), lumps: 0.1, fineCells: 20, coarseCells: 7,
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
  _Blob(this.c, this.r);
  final Vector3 c, r;
}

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
    _radii();
    switch (kind) {
      case PlantKind.pine:
        _pineTiers();
      case PlantKind.roundBush:
      case PlantKind.berryBush:
        _bushBlobs();
      case PlantKind.fern:
        _fernBlobs();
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
    if (_blobs.isNotEmpty) {
      // Topes de triángulos de §3 (lo que dejan las ramas).
      final tree = kind.isTree;
      final extent = _crownExtent();
      fine.append(_crownWithin(
          extent, s.fineCells, (tree ? 2500 : 300) - fine.triangleCount));
      coarse.append(_crownWithin(
          extent, s.coarseCells, (tree ? 250 : 40) - coarse.triangleCount));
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
    var i = _addNode(0, 0, 0, -1);
    var x = 0.0, y = 0.0, z = 0.0;
    while (y < s.trunkTop) {
      final w = (rng.nextDouble() - 0.5) * 0.06;
      final d = Vector3(lx + w, 1, lz - w)..normalize();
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
    final floor = s.height * 0.15;
    for (var k = 0; k < tips.length; k += 2) {
      final t = tips[k];
      final out = Vector3(t.c.x, 0, t.c.z);
      if (out.length < s.crownRadii.x * 0.45) continue;
      final drop = (t.c.y - floor) * (0.55 + 0.3 * rng.nextDouble());
      _blobs.add(_Blob(
        Vector3(t.c.x * 1.08, t.c.y - drop * 0.5, t.c.z * 1.08),
        Vector3(0.38, drop * 0.5, 0.38),
      ));
    }
  }

  /// Pino: pisos de masas que caen, más chicos hacia la punta.
  void _pineTiers() {
    final h = s.height, r = s.crownRadii.x;
    final tiers = 6 + rng.nextInt(3);
    final y0 = 0.17 * h, y1 = 0.9 * h;
    for (var t = 0; t < tiers; t++) {
      final f = t / (tiers - 1);
      final y = y0 + (y1 - y0) * f;
      final rt = r * math.pow(1 - f * 0.88, 0.9).toDouble() + 0.2;
      final ring = 6;
      final turn = rng.nextDouble() * math.pi;
      for (var k = 0; k < ring; k++) {
        final a = turn + k * 2 * math.pi / ring;
        _blobs.add(_Blob(
          Vector3(math.cos(a) * 0.5 * rt, y - 0.14 * rt, math.sin(a) * 0.5 * rt),
          Vector3(0.55 * rt, 0.22 * rt, 0.55 * rt),
        ));
      }
      _blobs.add(_Blob(Vector3(0, y + 0.05 * rt, 0),
          Vector3(0.45 * rt, 0.4 * rt, 0.45 * rt)));
    }
    _blobs.add(_Blob(Vector3(0, 0.96 * h, 0), Vector3(0.18, 0.45, 0.18)));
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
  void _fernBlobs() {
    final n = 6 + rng.nextInt(3);
    final len = s.crownRadii.x * 0.9;
    for (var k = 0; k < n; k++) {
      final a = k * 2 * math.pi / n + rng.nextDouble() * 0.5;
      for (var t = 0.25; t < 1; t += 0.25) {
        final w = s.blob * (1.1 - 0.6 * t);
        _blobs.add(_Blob(
          Vector3(math.cos(a) * len * t,
              math.sin(math.pi * t * 0.85) * s.height * 0.75 + 0.03,
              math.sin(a) * len * t),
          Vector3(w, w * s.blobFlat, w),
        ));
      }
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
      final tone = 0.8 + 0.3 * rng.nextDouble();
      final low = <int>[], high = <int>[];
      for (var k = 0; k < sides; k++) {
        final ang = k * 2 * math.pi / sides;
        final n = t1 * math.cos(ang) + t2 * math.sin(ang);
        low.add(b.vertex(start + n * _radius[p], n, s.bark * (tone * 0.8),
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

  double _crownExtent() {
    var lo = Vector3.all(double.infinity), hi = Vector3.all(-double.infinity);
    for (final bl in _blobs) {
      Vector3.min(lo, bl.c - bl.r, lo);
      Vector3.max(hi, bl.c + bl.r, hi);
    }
    final d = hi - lo;
    return math.max(d.x, math.max(d.y, d.z));
  }

  /// El campo de la copa: < 0 adentro.
  double _field(double x, double y, double z) {
    var d = 1e9;
    // Unión suave proporcional al tamaño de las masas (en un helecho, una
    // unión de 0,35 u lo volvía un disco).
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
    final scale = math.max(s.blob, 0.2);
    return d + (_noise(x / scale, y / scale, z / scale) - 0.5) * s.lumps * scale;
  }

  /// La copa como malla facetada de a lo sumo [budget] triángulos: se
  /// arma con celdas de `extent / cells` y, si se pasa, con celdas más
  /// grandes (así el tope del spec se cumple siempre).
  MeshArrays _crownWithin(double extent, int cells, int budget) {
    var cell = extent / cells;
    var m = _crown(cell);
    for (var tries = 0; tries < 6 && m.triangleCount > budget; tries++) {
      cell *= math.sqrt(m.triangleCount / budget) * 1.04;
      m = _crown(cell);
    }
    return m;
  }

  /// La copa como malla facetada (*surface nets*, celdas de [cell]): un
  /// vértice por celda que corta la superficie y un cuadro por cada arista
  /// de la rejilla que la cruza. Sale cerrada y sin tablas.
  MeshArrays _crown(double cell) {
    var lo = Vector3.all(double.infinity), hi = Vector3.all(-double.infinity);
    for (final bl in _blobs) {
      Vector3.min(lo, bl.c - bl.r, lo);
      Vector3.max(hi, bl.c + bl.r, hi);
    }
    final pad = cell * 1.5 + s.lumps * math.max(s.blob, 0.2);
    lo -= Vector3.all(pad);
    hi += Vector3.all(pad);
    final nx = ((hi.x - lo.x) / cell).ceil() + 1;
    final ny = ((hi.y - lo.y) / cell).ceil() + 1;
    final nz = ((hi.z - lo.z) / cell).ceil() + 1;
    final f = Float64List(nx * ny * nz);
    int gi(int i, int j, int k) => (k * ny + j) * nx + i;
    for (var k = 0; k < nz; k++) {
      for (var j = 0; j < ny; j++) {
        for (var i = 0; i < nx; i++) {
          f[gi(i, j, k)] =
              _field(lo.x + i * cell, lo.y + j * cell, lo.z + k * cell);
        }
      }
    }
    Vector3 gp(int i, int j, int k) =>
        Vector3(lo.x + i * cell, lo.y + j * cell, lo.z + k * cell);

    final b = MeshBuilder();
    // Vértice de cada celda que corta la superficie: el promedio de los
    // cruces en sus 12 aristas.
    final cellVertex = <int, int>{};
    const edges = [
      [0, 1], [2, 3], [4, 5], [6, 7], [0, 2], [1, 3],
      [4, 6], [5, 7], [0, 4], [1, 5], [2, 6], [3, 7],
    ];
    int vertexOf(int i, int j, int k) {
      final key = gi(i, j, k);
      return cellVertex.putIfAbsent(key, () {
        final sum = Vector3.zero();
        var n = 0;
        for (final e in edges) {
          final a = e[0], c = e[1];
          final ia = i + (a & 1), ja = j + ((a >> 1) & 1), ka = k + ((a >> 2) & 1);
          final ic = i + (c & 1), jc = j + ((c >> 1) & 1), kc = k + ((c >> 2) & 1);
          final fa = f[gi(ia, ja, ka)], fc = f[gi(ic, jc, kc)];
          if ((fa < 0) == (fc < 0)) continue;
          final t = (fa / (fa - fc)).clamp(0.0, 1.0);
          sum.add(gp(ia, ja, ka) + (gp(ic, jc, kc) - gp(ia, ja, ka)) * t);
          n++;
        }
        final p = sum / n.toDouble();
        return b.vertex(p, _normal(p, cell), _leafColor(p), SurfaceMark.leaves);
      });
    }

    void quad(int a, int c, int d, int e, Vector3 inside, Vector3 outside) {
      void tri(int x, int y, int z) {
        final px = b.positionOf(x), py = b.positionOf(y), pz = b.positionOf(z);
        final n = (py - px).cross(pz - px);
        if (n.length2 < 1e-14) return;
        // Que la cara mire hacia afuera (hacia donde el campo crece).
        if (n.dot(outside - inside) >= 0) {
          b.triangle(x, y, z);
        } else {
          b.triangle(x, z, y);
        }
      }

      tri(a, c, d);
      tri(a, d, e);
    }

    // Cada arista de la rejilla que cruza la superficie: un cuadro con los
    // vértices de las 4 celdas que la rodean.
    for (var k = 1; k < nz - 1; k++) {
      for (var j = 1; j < ny - 1; j++) {
        for (var i = 1; i < nx - 1; i++) {
          final f0 = f[gi(i, j, k)];
          final p0 = gp(i, j, k);
          // A lo largo de x.
          if (i < nx - 1 && (f0 < 0) != (f[gi(i + 1, j, k)] < 0)) {
            final (inP, outP) = f0 < 0 ? (p0, gp(i + 1, j, k)) : (gp(i + 1, j, k), p0);
            quad(vertexOf(i, j - 1, k - 1), vertexOf(i, j, k - 1),
                vertexOf(i, j, k), vertexOf(i, j - 1, k), inP, outP);
          }
          // A lo largo de y.
          if (j < ny - 1 && (f0 < 0) != (f[gi(i, j + 1, k)] < 0)) {
            final (inP, outP) = f0 < 0 ? (p0, gp(i, j + 1, k)) : (gp(i, j + 1, k), p0);
            quad(vertexOf(i - 1, j, k - 1), vertexOf(i, j, k - 1),
                vertexOf(i, j, k), vertexOf(i - 1, j, k), inP, outP);
          }
          // A lo largo de z.
          if (k < nz - 1 && (f0 < 0) != (f[gi(i, j, k + 1)] < 0)) {
            final (inP, outP) = f0 < 0 ? (p0, gp(i, j, k + 1)) : (gp(i, j, k + 1), p0);
            quad(vertexOf(i - 1, j - 1, k), vertexOf(i, j - 1, k),
                vertexOf(i, j, k), vertexOf(i - 1, j, k), inP, outP);
          }
        }
      }
    }
    return b.build();
  }

  Vector3 _normal(Vector3 p, double cell) {
    final h = cell * 0.25;
    final g = Vector3(
      _field(p.x + h, p.y, p.z) - _field(p.x - h, p.y, p.z),
      _field(p.x, p.y + h, p.z) - _field(p.x, p.y - h, p.z),
      _field(p.x, p.y, p.z + h) - _field(p.x, p.y, p.z - h),
    );
    if (g.length2 < 1e-12) g.setValues(0, 1, 0);
    g.normalize();
    // Mezclada con la del volumen entero: se lee como masas grandes.
    final radial = p - s.crownCenter;
    if (radial.length2 > 1e-8) {
      radial.normalize();
      g
        ..scale(0.6)
        ..add(radial * 0.4)
        ..normalize();
    }
    return g;
  }

  /// Oscuro abajo y adentro, claro arriba y afuera, con manchas.
  Vector3 _leafColor(Vector3 p) {
    final c = s.crownCenter, r = s.crownRadii;
    final h = ((p.y - (c.y - r.y)) / (2 * r.y)).clamp(0.0, 1.0);
    final q = Vector3((p.x - c.x) / r.x, (p.y - c.y) / r.y, (p.z - c.z) / r.z);
    final out = q.length.clamp(0.0, 1.0);
    final spot = _noise(p.x * 1.7, p.y * 1.7, p.z * 1.7);
    final t = (0.1 + 0.45 * h + 0.35 * out + 0.25 * (spot - 0.5)).clamp(0.0, 1.0);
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
