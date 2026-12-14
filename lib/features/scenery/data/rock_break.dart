import 'dart:math' as math;
import 'dart:typed_data';

import 'package:vector_math/vector_math.dart';

import 'mesh_arrays.dart';
import 'rock_variants.dart';

/// Una piedra que se pica (`recursos.md` §5.12): el poliedro convexo de su
/// variante (`scenery_v2.md` §20, en su marco: ancho 1, y arriba) con las
/// caras que dejó el pico marcadas como **frescas** (piedra más clara).
class RockSolid {
  RockSolid(this.faces, this.ids, this.height)
      : assert(faces.length == ids.length);

  /// La variante [variant] de la semilla [seed], entera.
  factory RockSolid.variant(int seed, int variant) {
    final v = rockVariantSolid(seed, variant);
    return RockSolid([for (final f in v.faces) [for (final p in f) p.clone()]],
        [for (var i = 0; i < v.faces.length; i++) i], v.height);
  }

  /// Polígonos planos, antihorarios vistos desde afuera.
  final List<List<Vector3>> faces;

  /// De dónde salió cada cara: su índice en la variante (así conserva su
  /// tono) o, desde [freshId], un corte del pico.
  final List<int> ids;

  static const freshId = 1000;

  bool isFresh(int face) => ids[face] >= freshId;

  /// El alto propio de la variante (el oscurecido de la base).
  final double height;

  bool get isEmpty => faces.length < 4;

  /// Lo más lejos que llega en la dirección [n].
  double reach(Vector3 n) {
    var hi = -double.infinity;
    for (final f in faces) {
      for (final p in f) {
        hi = math.max(hi, n.dot(p));
      }
    }
    return hi;
  }

  /// El promedio de sus vértices (adentro: es convexo).
  Vector3 get center {
    final s = Vector3.zero();
    var k = 0;
    for (final f in faces) {
      for (final p in f) {
        s.add(p);
        k++;
      }
    }
    return k == 0 ? s : s / k.toDouble();
  }

  /// Sus vértices, sin repetir.
  List<Vector3> get vertices {
    final out = <Vector3>[];
    for (final f in faces) {
      for (final p in f) {
        if (out.every((q) => q.distanceToSquared(p) > 1e-10)) out.add(p);
      }
    }
    return out;
  }

  /// Corta con el plano `n·p = d` y se queda con lo de abajo
  /// (`n·p ≤ d`); la tapa es una cara fresca.
  RockSolid clip(Vector3 n, double d) {
    const eps = 1e-7;
    final out = <List<Vector3>>[];
    final outIds = <int>[];
    var nextFresh = freshId;
    for (final id in ids) {
      if (id >= nextFresh) nextFresh = id + 1;
    }
    final cap = <Vector3>[];
    for (var i = 0; i < faces.length; i++) {
      final f = faces[i];
      final kept = <Vector3>[];
      for (var k = 0; k < f.length; k++) {
        final a = f[k], b = f[(k + 1) % f.length];
        final da = n.dot(a) - d, db = n.dot(b) - d;
        if (da <= eps) kept.add(a);
        if (da.abs() <= eps) cap.add(a);
        if ((da < -eps && db > eps) || (da > eps && db < -eps)) {
          final q = a + (b - a) * (da / (da - db));
          kept.add(q);
          cap.add(q);
        }
      }
      final clean = _dedupe(kept);
      if (clean.length >= 3 && _normal(clean).length2 > 0) {
        out.add(clean);
        outIds.add(ids[i]);
      }
    }
    final ring = <Vector3>[];
    for (final p in cap) {
      if (ring.every((q) => q.distanceToSquared(p) > 1e-10)) ring.add(p);
    }
    if (ring.length >= 3) {
      final c = ring.fold(Vector3.zero(), (s, p) => s + p) /
          ring.length.toDouble();
      var u = n.cross(Vector3(0, 1, 0));
      if (u.length2 < 1e-6) u = n.cross(Vector3(1, 0, 0));
      u.normalize();
      final v = n.cross(u);
      double angle(Vector3 p) => math.atan2((p - c).dot(v), (p - c).dot(u));
      ring.sort((a, b) => angle(a).compareTo(angle(b)));
      out.add(ring);
      outIds.add(nextFresh);
    }
    return RockSolid(out, outIds, height);
  }

  /// La malla: como la de la variante (cada cara con sus vértices y su
  /// normal, más oscura abajo, cada cara un pelín distinta), y las caras
  /// frescas más claras (×[RockBreaker.freshTone]).
  MeshArrays get mesh {
    final pos = <double>[], nor = <double>[], col = <double>[];
    final idx = <int>[];
    for (var i = 0; i < faces.length; i++) {
      final f = faces[i];
      final n = _normal(f);
      final shade = (0.94 + 0.12 * _hash(ids[i])) *
          (isFresh(i) ? RockBreaker.freshTone : 1.0);
      final base = pos.length ~/ 3;
      for (final p in f) {
        pos.addAll([p.x, p.y, p.z]);
        nor.addAll([n.x, n.y, n.z]);
        final ao = 0.72 + 0.28 * _smooth(-0.1 * height, 0.45 * height, p.y);
        final c = shade * ao;
        col.addAll([c, c, c, 0.6]);
      }
      for (var k = 1; k + 1 < f.length; k++) {
        idx.addAll([base, base + k, base + k + 1]);
      }
    }
    return MeshArrays(
      Float32List.fromList(pos),
      Float32List.fromList(nor),
      Float32List.fromList(col),
      Float32List(pos.length ~/ 3 * 2),
      Uint32List.fromList(idx),
    );
  }
}

/// Cómo se pica y se parte una piedra (`recursos.md` §5.12). Todo en el
/// marco de la variante (ancho 1; y arriba): lo mismo en todas las PCs.
abstract final class RockBreaker {
  /// Cuánto más clara es la piedra fresca.
  static const freshTone = 1.3;

  /// Inclinación de cada lasca hacia arriba.
  static const chipTilt = 35 * math.pi / 180;

  /// Qué parte del grosor de la piedra (en la dirección de la lasca) se
  /// lleva cada lasca.
  static const chipShare = 0.22;

  /// La piedra con una lasca por cada lado de [sides] (horizontales, en
  /// su marco), en orden.
  static RockSolid chipped(RockSolid s, List<Vector3> sides) =>
      chip(s, sides).solid;

  /// Como [chipped], y además los planos de los cortes que se hicieron
  /// (nx, ny, nz, d en el marco de la variante, ancho 1; lo de adentro es
  /// `n·p ≤ d`): el choque de la piedra picada es el de la variante más
  /// estos planos (`RockHull`, es convexa), así sigue a lo que queda.
  static ({RockSolid solid, Float32List planes}) chip(
      RockSolid s, List<Vector3> sides) {
    var out = s;
    final planes = <double>[];
    for (final side in sides) {
      final flat = Vector3(side.x, 0, side.z);
      if (flat.length2 < 1e-10) continue;
      flat.normalize();
      final n = (flat * math.cos(chipTilt) + Vector3(0, math.sin(chipTilt), 0))
        ..normalize();
      final hi = out.reach(n), lo = -out.reach(-n);
      final d = hi - (hi - lo) * chipShare;
      final cut = out.clip(n, d);
      if (!cut.isEmpty) {
        out = cut;
        planes.addAll([n.x, n.y, n.z, d]);
      }
    }
    return (solid: out, planes: Float32List.fromList(planes));
  }

  /// La piedra partida en 4 con dos cortes verticales por su centro,
  /// girados [angle].
  static List<RockSolid> shatter(RockSolid s, double angle) {
    final c = s.center;
    final a = Vector3(math.cos(angle), 0, math.sin(angle));
    final b = Vector3(-math.sin(angle), 0, math.cos(angle));
    final out = <RockSolid>[];
    for (final sa in [1.0, -1.0]) {
      final na = a * sa;
      final half = s.clip(na, na.dot(c));
      if (half.isEmpty) continue;
      for (final sb in [1.0, -1.0]) {
        final nb = b * sb;
        final q = half.clip(nb, nb.dot(c));
        if (!q.isEmpty) out.add(q);
      }
    }
    return out;
  }
}

List<Vector3> _dedupe(List<Vector3> pts) {
  final out = <Vector3>[];
  for (final p in pts) {
    if (out.isEmpty || out.last.distanceToSquared(p) > 1e-10) out.add(p);
  }
  while (out.length > 1 && out.first.distanceToSquared(out.last) <= 1e-10) {
    out.removeLast();
  }
  return out;
}

Vector3 _normal(List<Vector3> f) {
  final n = Vector3.zero();
  for (var i = 0; i < f.length; i++) {
    final a = f[i], b = f[(i + 1) % f.length];
    n.x += (a.y - b.y) * (a.z + b.z);
    n.y += (a.z - b.z) * (a.x + b.x);
    n.z += (a.x - b.x) * (a.y + b.y);
  }
  return n.length2 > 1e-14 ? n.normalized() : Vector3.zero();
}

double _hash(int i) {
  final x = math.sin(i * 12.9898 + 4.1414) * 43758.5453;
  return x - x.floorToDouble();
}

double _smooth(double e0, double e1, double x) {
  final t = ((x - e0) / (e1 - e0)).clamp(0.0, 1.0);
  return t * t * (3 - 2 * t);
}
