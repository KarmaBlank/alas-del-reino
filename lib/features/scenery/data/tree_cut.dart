import 'dart:math' as math;
import 'dart:typed_data';

import 'package:vector_math/vector_math.dart';

import 'mesh_arrays.dart';

/// La tala en la **misma malla** del árbol (`recursos.md` §5.11, pedido
/// del dueño 2026-12-09: «debería irse quebrando el modelo que está, y
/// cuando caiga, que caiga el mismo modelo»).
///
/// Trabaja en el marco **derecho** del árbol: el origen en el pie, y = su
/// "arriba", en unidades del mundo (la malla de la variante ya pasada por
/// la escala y el giro de la instancia; ver `uprightTree`).
///
/// - [notch]: le saca una **cuña** al tronco del lado de los golpes: una
///   cara de arriba a 45° y una de abajo a ~30° que se juntan en una
///   arista a [TreeNotch.depth] del borde. Lo que la cuña deja a la vista
///   es **madera clara** (color liso), nunca oscuro.
/// - [fell]: al último golpe, el árbol muescado se parte por el plano de
///   la arista: **tocón** (abajo) y lo de arriba, en **madera** (tronco
///   y ramas) y **hojas** (para que la copa se deshaga sola al caer).
abstract final class TreeCutter {
  /// Madera recién cortada (clara y cálida; color liso del material).
  static final Vector3 woodColor = Vector3(0.93, 0.72, 0.42);

  /// Anillo un poco más oscuro en la cara del tocón.
  static final Vector3 woodRing = Vector3(0.78, 0.55, 0.32);

  /// La cuña [n] quitada de [m].
  static MeshArrays notch(MeshArrays m, TreeNotch n) {
    final out = _Out();
    final reach2 = math.pow(n.radius * 3 + n.depth, 2);
    for (var t = 0; t < m.indices.length; t += 3) {
      final poly = [
        for (var k = 0; k < 3; k++) _vertex(m, m.indices[t + k]),
      ];
      if (!_near(poly, n.apex, reach2.toDouble())) {
        out.polygon(poly);
        continue;
      }
      // El triángulo menos la cuña (convexa: sus dos caras y el
      // octógono del tronco): la parte de afuera de cada plano, dentro de
      // los anteriores. Así no muerde raíces ni ramas de al lado.
      var inside = poly;
      for (final g in n.planes) {
        final outside = _clip(inside, (p) => -g(p));
        if (outside.length >= 3) out.polygon(outside);
        inside = _clip(inside, g);
        if (inside.length < 3) break;
      }
    }
    // Las dos caras de la cuña (lo que queda a la vista adentro).
    final section = _barkNear(m, n);
    for (final face in _caps(section, n.upper, [n.lower, ...n.bounds])) {
      out.cap(face, n.upperNormal, woodColor);
    }
    for (final face in _caps(section, n.lower, [n.upper, ...n.bounds])) {
      out.cap(face, n.lowerNormal, woodColor);
    }
    return out.build();
  }

  /// El árbol ya muescado [m] partido por la arista de la cuña [n]:
  /// tocón, madera de arriba y hojas de arriba.
  static ({MeshArrays stump, MeshArrays wood, MeshArrays leaves}) fell(
      MeshArrays m, TreeNotch n) {
    final stump = _Out(), wood = _Out(), leaves = _Out();
    final y = n.apex.y;
    final twig = _twigs(m);
    for (var t = 0; t < m.indices.length; t += 3) {
      final poly = [
        for (var k = 0; k < 3; k++) _vertex(m, m.indices[t + k]),
      ];
      final leaf = twig[t ~/ 3] || poly.every((v) => _isLeaf(v[9]));
      final top = leaf ? leaves : wood;
      var lo = poly[0][1], hi = lo;
      for (final v in poly) {
        lo = math.min(lo, v[1]);
        hi = math.max(hi, v[1]);
      }
      if (lo >= y) {
        top.polygon(poly);
      } else if (hi <= y) {
        stump.polygon(poly);
      } else {
        final up = _clip(poly, (p) => p.y - y);
        if (up.length >= 3) top.polygon(up);
        final down = _clip(poly, (p) => y - p.y);
        if (down.length >= 3) stump.polygon(down);
      }
    }
    // La cara del corte: el tronco a la altura de la arista, menos lo que
    // ya se llevó la cuña (de la arista hacia el lado de los golpes).
    final section = _barkNear(m, n);
    double flat(Vector3 p) => p.y - y;
    double behind(Vector3 p) => -(p - n.apex).dot(n.side);
    // Una cara por pieza (el fuste y cada raíz que cruza el corte); el
    // anillo de madera más oscura, alrededor del eje.
    final axis = Vector3(n.center.x, y, n.center.z);
    for (final face in _caps(section, flat, [behind, ...n.bounds])) {
      stump.cap(face, Vector3(0, 1, 0), woodColor, ring: woodRing, center: axis);
      wood.cap(face, Vector3(0, -1, 0), woodColor);
    }
    return (stump: stump.build(), wood: wood.build(), leaves: leaves.build());
  }

  /// La malla [m] de una variante (en su marco, escalable) pasada al marco
  /// derecho del árbol: [linear] es la parte 3×3 de la matriz de la
  /// instancia; [basis] las columnas (x, arriba, z) ortonormales del
  /// marco. Las normales se pasan con la inversa traspuesta.
  static MeshArrays uprightTree(MeshArrays m, Matrix3 linear, Matrix3 basis) {
    final toFrame = basis.transposed()..multiply(linear);
    final normalM = Matrix3.copy(toFrame)
      ..invert()
      ..transpose();
    final n = m.vertexCount;
    final pos = Float32List(n * 3), nor = Float32List(n * 3);
    final p = Vector3.zero();
    for (var i = 0; i < n; i++) {
      p.setValues(m.positions[i * 3], m.positions[i * 3 + 1],
          m.positions[i * 3 + 2]);
      final q = toFrame.transformed(p);
      pos[i * 3] = q.x;
      pos[i * 3 + 1] = q.y;
      pos[i * 3 + 2] = q.z;
      p.setValues(
          m.normals[i * 3], m.normals[i * 3 + 1], m.normals[i * 3 + 2]);
      final r = normalM.transformed(p);
      if (r.length2 > 1e-20) r.normalize();
      nor[i * 3] = r.x;
      nor[i * 3 + 1] = r.y;
      nor[i * 3 + 2] = r.z;
    }
    return MeshArrays(pos, nor, Float32List.fromList(m.colors),
        Float32List.fromList(m.uvs), Uint32List.fromList(m.indices));
  }

  /// Dónde está el eje del tronco y qué tan grueso es a la altura [y] del
  /// marco derecho (de la corteza cercana): para que la cuña muerda el
  /// tronco que se ve y no el que dice la ficha.
  static ({Vector3 center, double radius})? trunkAt(
      MeshArrays m, double y, double nominalRadius) {
    final band = math.max(nominalRadius * 1.2, 0.02);
    var sx = 0.0, sz = 0.0, k = 0;
    final pts = <Vector3>[];
    for (var i = 0; i < m.vertexCount; i++) {
      if (!_isBark(m.colors[i * 4 + 3])) continue;
      final py = m.positions[i * 3 + 1];
      if ((py - y).abs() > band) continue;
      final px = m.positions[i * 3], pz = m.positions[i * 3 + 2];
      // Solo el fuste (las raíces del sauce se abren mucho más).
      if (px * px + pz * pz > math.pow(nominalRadius * 1.6 + 0.02, 2)) continue;
      sx += px;
      sz += pz;
      k++;
      pts.add(Vector3(px, py, pz));
    }
    if (k < 3) return null;
    final c = Vector3(sx / k, y, sz / k);
    var r = 0.0;
    for (final p in pts) {
      r = math.max(r, math.sqrt(
          (p.x - c.x) * (p.x - c.x) + (p.z - c.z) * (p.z - c.z)));
    }
    return (center: c, radius: r);
  }

  // ── Polígonos con atributos ─────────────────────────────────────────

  /// Un vértice: posición (3), normal (3), color (4), uv (2).
  static List<double> _vertex(MeshArrays m, int i) => [
        m.positions[i * 3], m.positions[i * 3 + 1], m.positions[i * 3 + 2],
        m.normals[i * 3], m.normals[i * 3 + 1], m.normals[i * 3 + 2],
        m.colors[i * 4], m.colors[i * 4 + 1], m.colors[i * 4 + 2],
        m.colors[i * 4 + 3],
        m.uvs[i * 2], m.uvs[i * 2 + 1],
      ];

  static bool _isLeaf(double a) => a > 0.8 && a < 0.97;
  static bool _isBark(double a) => a < 0.45;

  static bool _near(List<List<double>> poly, Vector3 c, double r2) {
    for (final v in poly) {
      final dx = v[0] - c.x, dy = v[1] - c.y, dz = v[2] - c.z;
      if (dx * dx + dy * dy + dz * dz < r2) return true;
    }
    return false;
  }

  /// Lo de [poly] donde [f] ≥ 0 (Sutherland–Hodgman, con atributos).
  static List<List<double>> _clip(
      List<List<double>> poly, double Function(Vector3 p) f) {
    if (poly.isEmpty) return poly;
    final out = <List<double>>[];
    final p = Vector3.zero();
    double at(List<double> v) {
      p.setValues(v[0], v[1], v[2]);
      return f(p);
    }

    for (var i = 0; i < poly.length; i++) {
      final a = poly[i], b = poly[(i + 1) % poly.length];
      final fa = at(a), fb = at(b);
      if (fa >= 0) out.add(a);
      if ((fa >= 0) != (fb >= 0)) {
        final t = fa / (fa - fb);
        out.add([for (var k = 0; k < a.length; k++) a[k] + (b[k] - a[k]) * t]);
      }
    }
    return out;
  }

  /// Por triángulo: si es una ramita suelta dentro de una mata de hojas
  /// (una pieza de corteza chica, < 15 % del alto, con su centro dentro
  /// de una mata). Sin las hojas quedaría flotando: se va con la copa.
  static List<bool> _twigs(MeshArrays m) {
    final count = m.indices.length ~/ 3;
    final ids = <(int, int, int), int>{};
    int weld(int i) => ids.putIfAbsent(
        ((m.positions[i * 3] * 1e4).round(),
            (m.positions[i * 3 + 1] * 1e4).round(),
            (m.positions[i * 3 + 2] * 1e4).round()),
        () => ids.length);
    final key = List<int>.generate(m.vertexCount, weld);
    final parent = List<int>.generate(ids.length, (i) => i);
    int find(int a) {
      while (parent[a] != a) {
        parent[a] = parent[parent[a]];
        a = parent[a];
      }
      return a;
    }

    final leafTri = List<bool>.generate(count, (t) {
      for (var k = 0; k < 3; k++) {
        if (!_isLeaf(m.colors[m.indices[t * 3 + k] * 4 + 3])) return false;
      }
      return true;
    });
    for (var t = 0; t < count; t++) {
      final a = find(key[m.indices[t * 3]]);
      parent[find(key[m.indices[t * 3 + 1]])] = a;
      parent[find(key[m.indices[t * 3 + 2]])] = a;
    }
    // Cajas de cada pieza (de hojas y de corteza).
    final lo = <int, Vector3>{}, hi = <int, Vector3>{};
    final isLeaf = <int, bool>{};
    var top = 0.0;
    for (var t = 0; t < count; t++) {
      final c = find(key[m.indices[t * 3]]);
      isLeaf[c] = (isLeaf[c] ?? true) && leafTri[t];
      for (var k = 0; k < 3; k++) {
        final p = m.position(m.indices[t * 3 + k]);
        top = math.max(top, p.y);
        final l = lo[c], h = hi[c];
        if (l == null || h == null) {
          lo[c] = p.clone();
          hi[c] = p.clone();
        } else {
          Vector3.min(l, p, l);
          Vector3.max(h, p, h);
        }
      }
    }
    final clumps = [
      for (final c in lo.keys)
        if (isLeaf[c]!) (lo[c]!, hi[c]!),
    ];
    final loose = <int>{};
    for (final c in lo.keys) {
      if (isLeaf[c]!) continue;
      final size = (hi[c]! - lo[c]!).length;
      if (size > top * 0.15) continue;
      final mid = (lo[c]! + hi[c]!) * 0.5;
      for (final (l, h) in clumps) {
        if (mid.x >= l.x && mid.y >= l.y && mid.z >= l.z &&
            mid.x <= h.x && mid.y <= h.y && mid.z <= h.z) {
          loose.add(c);
          break;
        }
      }
    }
    return [
      for (var t = 0; t < count; t++)
        !leafTri[t] && loose.contains(find(key[m.indices[t * 3]])),
    ];
  }

  /// La corteza cerca de la cuña, por pieza: los triángulos del tronco
  /// agrupados por las piezas de la malla que se tocan (el fuste, cada
  /// raíz abierta, cada rama baja), soldando vértices en el mismo lugar.
  static List<List<List<Vector3>>> _barkNear(MeshArrays m, TreeNotch n) {
    final r2 = math.pow(n.radius * 3 + n.depth, 2).toDouble();
    final tris = <List<Vector3>>[];
    final keys = <List<int>>[];
    final ids = <(int, int, int), int>{};
    int weld(Vector3 p) => ids.putIfAbsent(
        ((p.x * 1e4).round(), (p.y * 1e4).round(), (p.z * 1e4).round()),
        () => ids.length);
    for (var t = 0; t < m.indices.length; t += 3) {
      final tri = [for (var k = 0; k < 3; k++) m.indices[t + k]];
      if (!tri.every((i) => _isBark(m.colors[i * 4 + 3]))) continue;
      final pts = [for (final i in tri) m.position(i)];
      if (!pts.any((p) => p.distanceToSquared(n.apex) < r2)) continue;
      tris.add(pts);
      keys.add([for (final p in pts) weld(p)]);
    }
    final parent = List<int>.generate(ids.length, (i) => i);
    int find(int a) {
      while (parent[a] != a) {
        parent[a] = parent[parent[a]];
        a = parent[a];
      }
      return a;
    }

    for (final k in keys) {
      final r = find(k[0]);
      parent[find(k[1])] = r;
      parent[find(k[2])] = r;
    }
    final pieces = <int, List<List<Vector3>>>{};
    for (var t = 0; t < tris.length; t++) {
      (pieces[find(keys[t][0])] ??= []).add(tris[t]);
    }
    return pieces.values.toList();
  }

  /// El corte de cada pieza por el plano [on] = 0 (su envolvente convexa:
  /// cada pieza es casi convexa; la unión no, por eso van por separado),
  /// recortado del lado de [clips] ≥ 0.
  static List<List<Vector3>> _caps(List<List<List<Vector3>>> pieces,
      double Function(Vector3) on, List<double Function(Vector3)> clips) {
    final out = <List<Vector3>>[];
    for (final piece in pieces) {
      final pts = <Vector3>[];
      for (final tri in piece) {
        for (var i = 0; i < 3; i++) {
          final a = tri[i], b = tri[(i + 1) % 3];
          final fa = on(a), fb = on(b);
          if ((fa >= 0) == (fb >= 0)) continue;
          pts.add(a + (b - a) * (fa / (fa - fb)));
        }
      }
      if (pts.length < 3) continue;
      final o = pts.fold(Vector3.zero(), (s, p) => s + p) /
          pts.length.toDouble();
      final g = Vector3(
        on(o + Vector3(1e-3, 0, 0)) - on(o),
        on(o + Vector3(0, 1e-3, 0)) - on(o),
        on(o + Vector3(0, 0, 1e-3)) - on(o),
      )..normalize();
      var e1 = g.cross(Vector3(0, 1, 0));
      if (e1.length2 < 1e-8) e1 = g.cross(Vector3(1, 0, 0));
      e1.normalize();
      final e2 = g.cross(e1)..normalize();
      var poly = _hull([
        for (final p in pts) (x: (p - o).dot(e1), y: (p - o).dot(e2), p: p),
      ]);
      for (final f in clips) {
        if (poly.length < 3) break;
        poly = _clipPoints(poly, f);
      }
      if (poly.length >= 3) out.add(poly);
    }
    return out;
  }

  /// Envolvente convexa (cadena monótona), antihoraria en (x, y).
  static List<Vector3> _hull(List<({double x, double y, Vector3 p})> pts) {
    pts.sort((a, b) => a.x != b.x ? a.x.compareTo(b.x) : a.y.compareTo(b.y));
    double cross(({double x, double y, Vector3 p}) o,
            ({double x, double y, Vector3 p}) a,
            ({double x, double y, Vector3 p}) b) =>
        (a.x - o.x) * (b.y - o.y) - (a.y - o.y) * (b.x - o.x);
    final lower = <({double x, double y, Vector3 p})>[];
    for (final p in pts) {
      while (lower.length >= 2 &&
          cross(lower[lower.length - 2], lower.last, p) <= 0) {
        lower.removeLast();
      }
      lower.add(p);
    }
    final upper = <({double x, double y, Vector3 p})>[];
    for (final p in pts.reversed) {
      while (upper.length >= 2 &&
          cross(upper[upper.length - 2], upper.last, p) <= 0) {
        upper.removeLast();
      }
      upper.add(p);
    }
    lower.removeLast();
    upper.removeLast();
    return [for (final h in [...lower, ...upper]) h.p];
  }

  static List<Vector3> _clipPoints(
      List<Vector3> poly, double Function(Vector3) f) {
    final next = <Vector3>[];
    for (var i = 0; i < poly.length; i++) {
      final a = poly[i], b = poly[(i + 1) % poly.length];
      final fa = f(a), fb = f(b);
      if (fa >= 0) next.add(a);
      if ((fa >= 0) != (fb >= 0)) next.add(a + (b - a) * (fa / (fa - fb)));
    }
    return next;
  }

}

/// La cuña de la muesca en el marco derecho del árbol: arista horizontal
/// en [apex], que entra desde el lado [side] (horizontal, unitario) con
/// [depth] de hondo en un tronco de [radius].
class TreeNotch {
  TreeNotch({
    required Vector3 center,
    required this.side,
    required this.radius,
    required this.depth,
  })  : center = center.clone(),
        apex = center + side * (radius - depth),
        upperNormal = (side - Vector3(0, 1, 0))..normalize(),
        lowerNormal = (Vector3(0, 1, 0) + side * 0.6)..normalize() {
    // La normal de la cara de abajo apunta hacia la cuña (arriba y
    // afuera); hacia afuera del tronco queda al revés: se ve desde la
    // cuña, que es por donde se mira.
  }

  final Vector3 center, side, apex, upperNormal, lowerNormal;
  final double radius, depth;

  /// Hasta dónde llega la cuña alrededor del eje (× el radio): solo el
  /// fuste, nunca las raíces abiertas ni las ramas bajas de al lado.
  static const reach = 1.15;

  /// El octógono del tronco: ≥ 0 adentro (en el plano horizontal).
  late final List<double Function(Vector3)> bounds = [
    for (var k = 0; k < 8; k++) _bound(k * math.pi / 4),
  ];

  double Function(Vector3) _bound(double a) {
    final d = Vector3(math.cos(a), 0, math.sin(a));
    final lim = radius * reach;
    return (p) => lim - (p - center).dot(d);
  }

  /// Los planos de la cuña (≥ 0 adentro): sus dos caras y el octógono.
  late final List<double Function(Vector3)> planes = [upper, lower, ...bounds];

  /// ≥ 0 debajo de la cara de arriba (lado de la cuña).
  double upper(Vector3 p) => (p - apex).dot(upperNormal);

  /// ≥ 0 encima de la cara de abajo (lado de la cuña).
  double lower(Vector3 p) => (p - apex).dot(lowerNormal);

  /// Dentro de la cuña (lo que se quitó).
  bool removes(Vector3 p) => planes.every((g) => g(p) > 1e-6);
}

/// Junta polígonos (con atributos) y tapas en una malla.
class _Out {
  final pos = <double>[], nor = <double>[], col = <double>[], uv = <double>[];
  final idx = <int>[];

  void polygon(List<List<double>> poly) {
    final base = pos.length ~/ 3;
    for (final v in poly) {
      pos.addAll([v[0], v[1], v[2]]);
      final n = Vector3(v[3], v[4], v[5]);
      if (n.length2 > 1e-20) n.normalize();
      nor.addAll([n.x, n.y, n.z]);
      col.addAll([v[6], v[7], v[8], v[9]]);
      uv.addAll([v[10], v[11]]);
    }
    for (var i = 1; i + 1 < poly.length; i++) {
      idx.addAll([base, base + i, base + i + 1]);
    }
  }

  /// Una tapa plana de madera (color liso) con normal [n]: el polígono
  /// [face] en el orden que tenga, girado para mirar hacia [n]. Con
  /// [ring], un anillo más oscuro a media distancia del centro.
  void cap(List<Vector3> face, Vector3 n, Vector3 color,
      {Vector3? ring, Vector3? center}) {
    if (face.length < 3) return;
    var poly = face;
    // Antihoraria vista desde [n].
    final c = poly.fold(Vector3.zero(), (s, p) => s + p) / poly.length.toDouble();
    final turn = (poly[1] - poly[0]).cross(poly[2] - poly[0]);
    var area = Vector3.zero();
    for (var i = 0; i < poly.length; i++) {
      area += (poly[i] - c).cross(poly[(i + 1) % poly.length] - c);
    }
    if (area.dot(n) < 0 || (area.length2 < 1e-16 && turn.dot(n) < 0)) {
      poly = poly.reversed.toList();
    }
    final base = pos.length ~/ 3;
    void put(Vector3 p, Vector3 rgb) {
      pos.addAll([p.x, p.y, p.z]);
      nor.addAll([n.x, n.y, n.z]);
      col.addAll([rgb.x, rgb.y, rgb.z, SurfaceMark.plain]);
      uv.addAll([0, 0]);
    }

    // El anillo, solo en la pieza que tiene el eje adentro (el fuste).
    if (ring != null && center != null) {
      for (var i = 0; i < poly.length; i++) {
        final a = poly[i], b = poly[(i + 1) % poly.length];
        if ((b - a).cross(center - a).dot(n) < 0) {
          ring = null;
          break;
        }
      }
    }
    if (ring == null) {
      for (final p in poly) {
        put(p, color);
      }
      for (var i = 1; i + 1 < poly.length; i++) {
        idx.addAll([base, base + i, base + i + 1]);
      }
      return;
    }
    // Centro claro, anillo oscuro y borde claro: tres coronas (alrededor
    // de [center], el del tronco, si es un gajo del abanico).
    final o = center ?? c;
    put(o, color);
    final k = poly.length;
    for (final f in const [0.45, 0.6, 1.0]) {
      for (final p in poly) {
        put(o + (p - o) * f, f == 0.6 ? ring : color);
      }
    }
    for (var i = 0; i < k; i++) {
      final j = (i + 1) % k;
      idx.addAll([base, base + 1 + i, base + 1 + j]);
      for (var r = 0; r < 2; r++) {
        final a = base + 1 + r * k, b = a + k;
        idx.addAll([a + i, b + i, b + j, a + i, b + j, a + j]);
      }
    }
  }

  MeshArrays build() => MeshArrays(
        Float32List.fromList(pos),
        Float32List.fromList(nor),
        Float32List.fromList(col),
        Float32List.fromList(uv),
        Uint32List.fromList(idx),
      );
}
