import 'dart:math' as math;
import 'dart:typed_data';

import 'package:vector_math/vector_math.dart';

import 'leaf_atlas.dart';
import 'mesh_arrays.dart';

/// La tala en la **misma malla** del árbol (`recursos.md` §5.11, pedido
/// del dueño 2026-12-09: «debería irse quebrando el modelo que está, y
/// cuando caiga, que caiga el mismo modelo»).
///
/// Trabaja en el marco **derecho** del árbol: el origen en el pie, y = su
/// "arriba", en unidades del mundo (la malla de la variante ya pasada por
/// la escala y el giro de la instancia; ver `uprightTree`).
///
/// - [TreeTrunk.carve]: le saca al tronco las **mordidas** del hacha
///   ([TreeNotch]), cada una donde entró el filo (`golpes_reales.md` §2).
///   Lo que queda a la vista es **madera clara** (color liso).
/// - [TreeTrunk.fell]: al último golpe, el árbol mordido se parte por la
///   altura del corte: **tocón** (abajo) y lo de arriba, en **madera**
///   (tronco y ramas) y **hojas** (la copa se deshace sola al caer).
abstract final class TreeCutter {
  /// Madera recién cortada (clara y cálida; color liso del material).
  static final Vector3 woodColor = Vector3(0.93, 0.72, 0.42);

  /// Anillo un poco más oscuro en la cara del tocón.
  static final Vector3 woodRing = Vector3(0.78, 0.55, 0.32);

  /// La cara de arriba de la muesca mira hacia abajo, al suelo: más
  /// oscura que la de abajo, que mira al cielo (§5.11.6). Así la V se lee
  /// por sus dos tonos aun en la sombra, donde no hay sol que las separe.
  static const upperTone = 0.74;

  /// Lo que se oscurece la madera en la arista del fondo de la V
  /// (oclusión: le llega menos cielo), hasta nada en el borde de afuera.
  static const creaseDark = 0.42;

  /// Los costados de la mordida, entre el tono de la cara de arriba y el de
  /// la de abajo.
  static const sideTone = 0.86;

  /// Reparte [m] una sola vez, al primer golpe, para cortar un tronco de
  /// radio [radius] entre las alturas [y] y [top] (`recursos.md` §5.11.3):
  /// - [TreeSplit.band]: los tramos de corteza que cruzan esa franja (con
  ///   [cutBandRadii]·[radius] de margen). Es lo único que tocan los
  ///   golpes: rehacen esto y no el árbol entero.
  /// - [TreeSplit.below] / [TreeSplit.aboveWood]: el resto de la madera,
  ///   abajo y arriba de la franja (el tocón y lo que cae).
  /// - [TreeSplit.leaves]: hojas y ramitas sueltas, que se van con la
  ///   copa.
  ///
  /// Cada tramo de corteza va entero a un lado: cortarlo necesita saber su
  /// forma completa ([TreeTrunk]).
  static TreeSplit split(MeshArrays m, double y, double radius, {double? top}) {
    final half = cutBandRadii * radius + 0.05;
    final y0 = y - half, y1 = (top ?? y) + half;
    final band = _Out(), below = _Out(), above = _Out(), leaves = _Out();
    final twig = _twigs(m);
    final piece = _pieces(m);
    final lo = <int, double>{}, hi = <int, double>{};
    for (var t = 0; t < piece.length; t++) {
      for (var k = 0; k < 3; k++) {
        final v = m.positions[m.indices[t * 3 + k] * 3 + 1];
        lo[piece[t]] = math.min(lo[piece[t]] ?? v, v);
        hi[piece[t]] = math.max(hi[piece[t]] ?? v, v);
      }
    }
    for (var t = 0; t < piece.length; t++) {
      final leaf = twig[t] || _all(m, t, _isLeaf);
      final out = leaf
          ? leaves
          : hi[piece[t]]! < y0
              ? below
              : lo[piece[t]]! > y1
                  ? above
                  : band;
      out.copy(m, t);
    }
    return TreeSplit(
      y: y,
      top: top ?? y,
      half: half,
      band: band.build(),
      below: below.build(),
      aboveWood: above.build(),
      leaves: leaves.build(),
    );
  }

  /// Margen de la franja de [split], en radios del tronco.
  static const cutBandRadii = 2.0;

  /// El tramo de cada triángulo de corteza: lo que va de un anillo al
  /// siguiente (o la punta en cono), que es convexo aunque la cadena
  /// entera doble o se abra al pie, como el tronco del roble. Las mallas
  /// los emiten seguidos: una tira de T triángulos tiene T + 2 vértices, y
  /// T cuando da la vuelta y se cierra (una punta en cono, T + 1).
  static List<int> _pieces(MeshArrays m) {
    final out = List<int>.filled(m.indices.length ~/ 3, 0);
    var id = 0, count = 0;
    final seen = <int, int>{};
    void close() {
      id++;
      count = 0;
      seen.clear();
    }

    for (var t = 0; t < out.length; t++) {
      if (!_all(m, t, _isBark)) {
        if (count > 0) close();
        out[t] = id;
        close();
        continue;
      }
      final v = [for (var k = 0; k < 3; k++) m.indices[t * 3 + k]];
      if (count > 0 && !v.any(seen.containsKey)) close();
      out[t] = id;
      count++;
      for (final i in v) {
        seen[i] = (seen[i] ?? 0) + 1;
      }
      final tube = seen.length == count;
      // En una punta, todos comparten el vértice de la punta y los demás
      // están en dos.
      final cone = count >= 3 &&
          seen.length == count + 1 &&
          seen.values.where((n) => n == 2).length == count;
      if (tube || cone) close();
    }
    return out;
  }

  static bool _all(MeshArrays m, int t, bool Function(double a) f) {
    for (var k = 0; k < 3; k++) {
      if (!f(m.colors[m.indices[t * 3 + k] * 4 + 3])) return false;
    }
    return true;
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
    // Lo que el shader saca de la matriz de la instancia y la copia ya no
    // tiene (su matriz es el marco, sin escala; el dueño vio el árbol
    // golpeado «plano», 2026-12-17):
    // - la normal del plano de hojas sueltas y frondas (0,8–0,845) va en
    //   la UV en el modelo: se pasa al marco;
    // - el ancho de las matas que miran a la cámara se escalaba con el
    //   largo de la columna x: se hornea.
    final uvs = Float32List.fromList(m.uvs);
    final widthScale = linear.getColumn(0).length;
    for (var i = 0; i < n; i++) {
      final a = m.colors[i * 4 + 3];
      final u = uvs[i * 2], v = uvs[i * 2 + 1];
      if (a > 0.845 && a < 0.875) {
        final (w, roll) = unpackBillboard(u, v);
        final q = packBillboardUv(
            Vector2(cardAtlasCoord(u), cardAtlasCoord(v)), w * widthScale, roll);
        uvs[i * 2] = q.x;
        uvs[i * 2 + 1] = q.y;
      } else if (a > 0.8 && a < 0.845) {
        final o = toFrame.transformed(unpackCardNormal(u, v));
        if (o.length2 < 1e-12) continue;
        final q = packCardUv(Vector2(cardAtlasCoord(u), cardAtlasCoord(v)), o);
        uvs[i * 2] = q.x;
        uvs[i * 2 + 1] = q.y;
      }
    }
    return MeshArrays(pos, nor, Float32List.fromList(m.colors), uvs,
        Uint32List.fromList(m.indices));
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

  /// Lo de [poly] donde [f] ≥ 0 (Sutherland–Hodgman, con atributos).
  static List<List<double>> _clip(
      List<List<double>> poly, double Function(List<double> v) f) {
    if (poly.isEmpty) return poly;
    final out = <List<double>>[];
    for (var i = 0; i < poly.length; i++) {
      final a = poly[i], b = poly[(i + 1) % poly.length];
      final fa = f(a), fb = f(b);
      if (fa >= 0) out.add(a);
      if ((fa >= 0) != (fb >= 0)) {
        final t = fa / (fa - fb);
        out.add(List<double>.generate(
            a.length, (k) => a[k] + (b[k] - a[k]) * t,
            growable: false));
      }
    }
    return out;
  }

  /// [poly] partido por [f]: lo de afuera (≤ 0) y lo de adentro.
  static (List<List<double>>, List<List<double>>) _split(
      List<List<double>> poly, _Plane f) {
    final out = <List<double>>[], inside = <List<double>>[];
    var a = poly.last, fa = f.atV(a);
    for (final b in poly) {
      final fb = f.atV(b);
      if ((fa >= 0) != (fb >= 0)) {
        final t = fa / (fa - fb);
        final m = List<double>.filled(a.length, 0);
        for (var k = 0; k < m.length; k++) {
          m[k] = a[k] + (b[k] - a[k]) * t;
        }
        out.add(m);
        inside.add(m);
      }
      (fb >= 0 ? inside : out).add(b);
      a = b;
      fa = fb;
    }
    return (out, inside);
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
      // Un tramo del fuste (parado y alrededor del eje) nunca es ramita:
      // el tronco del pino va en tramos sueltos y el del primer piso caía
      // dentro de la caja de sus frondas. Se iba con la copa, la franja
      // quedaba sin fuste y no había mordida: cubitos y tala trabada
      // (dueño, 2026-12-18).
      final l = lo[c]!, h = hi[c]!;
      final wide = math.max(h.x - l.x, h.z - l.z);
      if (l.x <= 0 && h.x >= 0 && l.z <= 0 && h.z >= 0 &&
          h.y - l.y > wide * 1.2) {
        continue;
      }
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

}

/// Una mordida del hacha en el marco derecho del árbol: una V acostada con
/// la arista del fondo a la altura del filo, que entra por [entry] (donde
/// pegó, en la corteza) contra [side] (horizontal, unitario) y es simétrica
/// a los dos lados de esa línea.
///
/// Es convexa (6 planos): lo quitado es la suma de las mordidas.
class TreeNotch {
  TreeNotch({
    required Vector3 entry,
    required this.side,
    required this.radius,
    required this.depth,
    required this.halfWidth,
  })  : entry = entry.clone(),
        apex = entry - side * depth,
        across = Vector3(0, 1, 0).cross(side)..normalize() {
    // 45° arriba y ~31° abajo; en una raíz larga, más cerrada, para que la
    // boca no pase de 0,9 radios.
    final up = math.min(1.0, 0.9 * radius / math.max(depth, 1e-6));
    // La cara de abajo no entra en la tierra (el pie del tronco es un tubo
    // abierto): pegada al suelo, queda casi plana.
    final reach = depth + outer * radius;
    final low = math.min(0.6 * up, math.max(0.02, (entry.y + 0.02) / reach));
    // Los costados se cierran un poco hacia el fondo.
    final k = math.min(0.35, 0.5 * halfWidth / math.max(depth, 1e-6));
    final y = Vector3(0, 1, 0);
    _faces = [
      _Plane(side * up - y, apex),
      _Plane(side * low + y, apex),
      _Plane(side * k + across, entry - across * halfWidth),
      _Plane(side * k - across, entry + across * halfWidth),
      // Hasta dónde llega el golpe por fuera de la corteza: una raíz que
      // sigue más allá queda entera.
      _Plane(-side, entry + side * (outer * radius)),
    ];
    _far = depth * math.sqrt(1 + up * up);
    lo = entry.y - reach * low;
    hi = entry.y + reach * up;
  }

  /// Donde entró el filo: en la corteza o en una raíz.
  final Vector3 entry;

  /// Hacia afuera de la mordida; a los costados, [across].
  final Vector3 side, across;

  /// El medio de la arista del fondo.
  final Vector3 apex;

  /// El radio del tronco, lo que entró y la media boca de lado a lado.
  final double radius, depth, halfWidth;

  /// Lo que pasa de la corteza, en radios.
  static const outer = 0.6;

  /// ≥ 0 adentro: la cara de arriba, la de abajo, los dos costados y el
  /// borde de afuera.
  late final List<_Plane> _faces;

  /// Entre qué alturas quita.
  late final double lo, hi;
  late final double _far;

  /// Dentro de la mordida (lo que se quitó), con [margin] de aire.
  bool removes(Vector3 p, [double margin = 1e-6]) =>
      _faces.every((f) => f.at(p) > margin);

  /// Qué tan lejos de la arista del fondo está [p] (u).
  double creaseDistance(Vector3 p) {
    final x = p.x - apex.x, y = p.y - apex.y, z = p.z - apex.z;
    final l = x * across.x + y * across.y + z * across.z;
    return math.sqrt(math.max(0, x * x + y * y + z * z - l * l));
  }

  /// La oclusión de la arista en [p] (§5.11.6): `1 − creaseDark·(1 − s)²`,
  /// con `s` la distancia a la arista sobre la del borde de la boca.
  double creaseShade(Vector3 p) {
    final s = (creaseDistance(p) / _far).clamp(0.0, 1.0);
    return 1 - TreeCutter.creaseDark * (1 - s) * (1 - s);
  }

  /// El tono de la madera de la cara [face] en [p].
  double tone(int face, Vector3 p) =>
      creaseShade(p) *
      switch (face) {
        0 => TreeCutter.upperTone,
        1 => 1.0,
        _ => TreeCutter.sideTone,
      };
}

/// Un plano con su normal unitaria: [at] ≥ 0 del lado de la normal.
class _Plane {
  _Plane(Vector3 normal, Vector3 point) : n = normal.normalized() {
    x = n.x;
    y = n.y;
    z = n.z;
    d = -(x * point.x + y * point.y + z * point.z);
  }

  final Vector3 n;
  late final double x, y, z, d;

  double at(Vector3 p) {
    final q = p.storage;
    return x * q[0] + y * q[1] + z * q[2] + d;
  }

  double atV(List<double> v) => x * v[0] + y * v[1] + z * v[2] + d;
}

/// Un tramo de corteza (del tronco, de una raíz o de una rama), con sus
/// triángulos y la superficie cerrada (con sus dos bocas) que lo encierra.
class _Piece {
  final tris = <List<List<double>>>[], lids = <List<List<double>>>[];
  final points = <Vector3>[];

  /// Los lados que usa un solo triángulo del tramo: sus dos bocas.
  final _rims = <(int, int), (List<double>, List<double>)>{};
  double lo = double.infinity, hi = -double.infinity;

  /// La superficie cerrada: ternas de [points], hacia afuera.
  final _shell = <int>[];
  final _index = <Vector3, int>{};

  /// Agrega el triángulo de vértices [i] con sus datos [v].
  void add(List<int> i, List<List<double>> v) {
    tris.add(v);
    for (var k = 0; k < 3; k++) {
      final j = (k + 1) % 3;
      if (_rims.remove((i[j], i[k])) == null) _rims[(i[k], i[j])] = (v[k], v[j]);
      final p = _at(v[k]);
      _index.putIfAbsent(p, () {
        points.add(p);
        lo = math.min(lo, p.y);
        hi = math.max(hi, p.y);
        return points.length - 1;
      });
    }
  }

  /// Las bocas, cada una como la recorre su tapa (mira hacia afuera), y si
  /// siguen en otro tramo ([joined]) o quedan abiertas.
  List<(List<List<double>>, bool)> _mouths(bool Function(int a, int b) joined) {
    final next = {
      for (final MapEntry(:key, :value) in _rims.entries)
        key.$2: (key.$1, value.$2, joined(key.$1, key.$2)),
    };
    final out = <(List<List<double>>, bool)>[];
    while (next.isNotEmpty) {
      final ring = <List<double>>[];
      var open = false;
      var at = next.keys.first;
      for (var e = next.remove(at); e != null; e = next.remove(at)) {
        ring.add(e.$2);
        open = open || !e.$3;
        at = e.$1;
      }
      if (ring.length >= 3) out.add((ring, open));
    }
    return out;
  }

  /// Cierra la superficie con las bocas.
  ///
  /// Una boca abierta va metida en otro tramo y no se ve, pero una mordida
  /// puede dejarla al aire: lleva su tapa, de su misma corteza ([lids]).
  void close(bool Function(int a, int b) joined) {
    void shell(List<double> a, List<double> b, List<double> c) => _shell
        .addAll([_index[_at(a)]!, _index[_at(b)]!, _index[_at(c)]!]);
    for (final t in tris) {
      shell(t[0], t[1], t[2]);
    }
    for (final (ring, open) in _mouths(joined)) {
      for (var k = 1; k + 1 < ring.length; k++) {
        shell(ring[0], ring[k], ring[k + 1]);
        if (!open) continue;
        final n = (_at(ring[k]) - _at(ring[0]))
            .cross(_at(ring[k + 1]) - _at(ring[0]));
        if (n.length2 < 1e-16) continue;
        n.normalize();
        lids.add([
          for (final v in [ring[0], ring[k], ring[k + 1]])
            [...v]..setRange(3, 6, [n.x, n.y, n.z]),
        ]);
      }
    }
  }

  static Vector3 _at(List<double> v) => Vector3(v[0], v[1], v[2]);

  /// Dónde lo corta [f], en polígonos convexos: la vuelta que da el plano
  /// por la superficie. Casi siempre es una sola y convexa; la de un tramo
  /// torcido (las aletas del roble), si no lo es, va en triángulos.
  List<List<Vector3>> section(_Plane f) {
    final d = Float64List(points.length);
    var lo = double.infinity, hi = -double.infinity;
    for (var i = 0; i < d.length; i++) {
      final v = d[i] = f.at(points[i]);
      if (v < lo) lo = v;
      if (v > hi) hi = v;
    }
    if (lo >= 0 || hi < 0) return const [];
    // De qué arista a cuál cruza cada triángulo; en la de al lado sigue el
    // vecino. Son pocas: se buscan de corrido.
    final froms = <int>[], tos = <int>[];
    int key(int a, int b) => a < b ? a << 16 | b : b << 16 | a;
    for (var t = 0; t < _shell.length; t += 3) {
      int? from, to;
      for (var k = 0; k < 3; k++) {
        final a = _shell[t + k], b = _shell[t + (k + 1) % 3];
        final ina = d[a] >= 0;
        if (ina == (d[b] >= 0)) continue;
        if (ina) {
          from = key(a, b);
        } else {
          to = key(a, b);
        }
      }
      if (from != null && to != null) {
        froms.add(from);
        tos.add(to);
      }
    }
    final out = <List<Vector3>>[];
    for (var left = froms.length; left > 0;) {
      final ring = <Vector3>[];
      var at = froms.indexWhere((e) => e >= 0);
      while (at >= 0) {
        final e = froms[at];
        final a = e >> 16, b = e & 0xffff;
        final p = points[a].storage, q = points[b].storage;
        final t = d[a] / (d[a] - d[b]);
        final v = Vector3(p[0] + (q[0] - p[0]) * t, p[1] + (q[1] - p[1]) * t,
            p[2] + (q[2] - p[2]) * t);
        if (ring.isEmpty || ring.last.distanceToSquared(v) > 1e-14) ring.add(v);
        froms[at] = -1;
        left--;
        at = froms.indexOf(tos[at]);
      }
      if (ring.length > 1 && ring.first.distanceToSquared(ring.last) <= 1e-14) {
        ring.removeLast();
      }
      _convex(ring, f, out);
    }
    return out;
  }

  /// Si [q] está adentro (un rayo hacia arriba cruza la superficie un
  /// número impar de veces).
  bool contains(Vector3 q) {
    if (q.y < lo || q.y > hi) return false;
    var odd = false;
    for (var t = 0; t < _shell.length; t += 3) {
      final a = points[_shell[t]],
          b = points[_shell[t + 1]],
          c = points[_shell[t + 2]];
      double side(Vector3 p, Vector3 r) =>
          (r.x - p.x) * (q.z - p.z) - (r.z - p.z) * (q.x - p.x);
      final u = side(b, c), v = side(c, a), w = side(a, b);
      if (!((u >= 0 && v >= 0 && w >= 0) || (u < 0 && v < 0 && w < 0))) {
        continue;
      }
      final all = u + v + w;
      if (all == 0) continue;
      if ((a.y * u + b.y * v + c.y * w) / all > q.y) odd = !odd;
    }
    return odd;
  }

  /// [ring] tal cual si es convexo; si no, sin orejas de a una hasta que lo
  /// que queda lo es.
  static void _convex(
      List<Vector3> ring, _Plane f, List<List<Vector3>> out) {
    double turn(Vector3 a, Vector3 b, Vector3 c) =>
        (b - a).cross(c - b).dot(f.n);
    if (ring.length < 3) return;
    var area = 0.0;
    for (var i = 1; i + 1 < ring.length; i++) {
      area += turn(ring[0], ring[i], ring[i + 1]);
    }
    if (area.abs() < 1e-9) return;
    final s = area.sign;
    // Sin los puntos de en medio de un lado recto.
    final left = [
      for (var i = 0; i < ring.length; i++)
        if (turn(ring[(i + ring.length - 1) % ring.length], ring[i],
                    ring[(i + 1) % ring.length])
                .abs() >
            1e-9)
          ring[i],
    ];
    if (left.length < 3) return;
    while (left.length > 3) {
      final n = left.length;
      var convex = true;
      for (var i = 0; i < n && convex; i++) {
        convex = turn(left[i], left[(i + 1) % n], left[(i + 2) % n]) * s >=
            -1e-9;
      }
      if (convex) break;
      var ear = -1;
      for (var i = 0; i < n && ear < 0; i++) {
        final a = left[(i + n - 1) % n], b = left[i], c = left[(i + 1) % n];
        if (turn(a, b, c) * s <= 0) continue;
        final free = left.every((p) =>
            identical(p, a) ||
            identical(p, b) ||
            identical(p, c) ||
            turn(a, b, p) * s < 0 ||
            turn(b, c, p) * s < 0 ||
            turn(c, a, p) * s < 0);
        if (free) ear = i;
      }
      if (ear < 0) break;
      out.add([left[(ear + n - 1) % n], left[ear], left[(ear + 1) % n]]);
      left.removeAt(ear);
    }
    out.add(left);
  }
}

/// Un pedazo de la superficie: de la corteza, o la pared [face] que dejó
/// [notch].
typedef _Face = ({
  List<List<double>> poly,
  int piece,
  int face,
  TreeNotch? notch
});

/// La madera de un árbol lista para cortarla (`golpes_reales.md` §2): la
/// malla suelta en sus tramos ([_Piece]). Quitar una mordida (convexa) de un
/// cuerpo convexo y tapar cada cara con el corte del cuerpo es exacto: no
/// quedan caras que falten ni láminas sueltas, tampoco en las raíces.
class TreeTrunk {
  TreeTrunk(this.mesh) {
    final twig = TreeCutter._twigs(mesh);
    final of = TreeCutter._pieces(mesh);
    final byId = <int, _Piece>{};
    // En cuántos tramos está cada arista.
    final uses = <(int, int), int>{};
    (int, int) key(int a, int b) => (math.min(a, b), math.max(a, b));
    for (var t = 0; t < of.length; t++) {
      if (twig[t] || !TreeCutter._all(mesh, t, TreeCutter._isBark)) {
        _rest.add((t, twig[t] || TreeCutter._all(mesh, t, TreeCutter._isLeaf)));
        continue;
      }
      final i = [for (var k = 0; k < 3; k++) mesh.indices[t * 3 + k]];
      (byId[of[t]] ??= _Piece())
          .add(i, [for (final v in i) TreeCutter._vertex(mesh, v)]);
    }
    for (final p in byId.values) {
      for (final (a, b) in p._rims.keys) {
        uses[key(a, b)] = (uses[key(a, b)] ?? 0) + 1;
      }
    }
    for (final p in byId.values) {
      p.close((a, b) => uses[key(a, b)]! > 1);
    }
    _bark = byId.values.toList();
  }

  final MeshArrays mesh;
  late final List<_Piece> _bark;

  /// Los demás triángulos y si son de la copa (hojas y ramitas).
  final _rest = <(int, bool)>[];

  /// Los cortes de la madera a la altura [y] de un tronco de [radius] y el
  /// centro del tronco ahí: el del tramo de corte más grande de los que
  /// están sobre el eje. Null si ahí no hay tronco.
  ///
  /// Se guardan por altura: cada golpe vuelve a pedir los de antes.
  (List<List<Vector3>>, Vector3)? _level(double y, double radius) =>
      _levels.putIfAbsent((y, radius), () => _cutAt(y, radius));

  final _levels = <(double, double), (List<List<Vector3>>, Vector3)?>{};

  (List<List<Vector3>>, Vector3)? _cutAt(double y, double radius) {
    final level = _Plane(Vector3(0, 1, 0), Vector3(0, y, 0));
    final cuts = <List<Vector3>>[];
    Vector3? center;
    var best = 0.0;
    for (final p in _bark) {
      if (p.lo >= y || p.hi <= y) continue;
      var total = 0.0;
      final m = Vector3.zero();
      for (final c in p.section(level)) {
        cuts.add(c);
        final a = _area(c);
        total += a;
        // El centro del corte, por área (no pesa cuántos vértices tiene
        // cada lado).
        for (var i = 1; i + 1 < c.length; i++) {
          final w = (c[i] - c[0]).cross(c[i + 1] - c[0]).length / 2;
          m.add((c[0] + c[i] + c[i + 1]) * (w / 3));
        }
      }
      if (total <= best) continue;
      m.scale(1 / total);
      if (math.sqrt(m.x * m.x + m.z * m.z) > radius * 1.8) continue;
      best = total;
      center = m;
    }
    if (center == null) return null;
    center.y = y;
    return (cuts, center);
  }

  /// El centro del tronco que se ve a la altura [y], o null.
  Vector3? centerAt(double y, double radius) => _level(y, radius)?.$2.clone();

  /// La mordida del filo que entró a la altura [y] por el lado [side]
  /// (horizontal, unitario, visto desde el eje del árbol) de un tronco de
  /// [radius], con [depth01] (0..1) de hondura. Null si ahí no hay tronco.
  ///
  /// El contacto es el punto del cilindro del tronco donde pegó el hacha;
  /// de ahí el filo va derecho al centro del tronco que se ve (algo
  /// inclinado) y entra en lo primero que encuentra: si hay una raíz, en
  /// la raíz. La boca se abre a los dos lados de ese punto, de frente a la
  /// corteza: contra el centro, en un tronco de caras planas, se llevaba la
  /// esquina de al lado y la grieta se veía hasta 22° corrida. Al ahondar
  /// gira hacia el centro.
  TreeNotch? bite(double y, double radius, Vector3 side, double depth01) {
    final level = _level(y, radius);
    if (level == null) return null;
    final (cuts, center) = level;
    final e = Vector3(side.x, 0, side.z)..normalize();
    var v = Vector3(e.x * radius, y, e.z * radius) - center;
    v = v.dot(e) > radius * 0.1 ? v.normalized() : e;
    // Lo más afuera que hay por esa línea (las raíces llegan a 3,2 radios).
    final limit = radius * 3.3;
    var surface = 0.0;
    for (final c in cuts) {
      final t = _ray(c, center, v);
      if (t != null && t.$1 <= limit) {
        surface = math.max(surface, math.min(t.$2, limit));
      }
    }
    final core = radius * coreLeft;
    if (surface <= core) return null;
    final k = depth01.clamp(0.0, 1.0);
    final halfWidth = radius * (0.28 + 1.02 * k * k * k);
    // Hacia dónde mira la corteza ahí: lo que sobresale a cada lado.
    final across = Vector3(0, 1, 0).cross(v)..normalize();
    double? beside(double l) {
      double? near;
      for (final c in cuts) {
        final t = _ray(c, center + across * l, v);
        if (t == null) continue;
        if (near == null || (t.$2 - surface).abs() < (near - surface).abs()) {
          near = t.$2;
        }
      }
      return near;
    }

    final w = math.min(halfWidth, radius * 0.4);
    final a = beside(-w), b = beside(w);
    var tilt = a == null || b == null ? 0.0 : math.atan2(a - b, 2 * w);
    tilt = tilt.clamp(-math.pi / 4, math.pi / 4) * (1 - k * k * k);
    return TreeNotch(
      entry: center + v * surface,
      side: v * math.cos(tilt) + across * math.sin(tilt),
      radius: radius,
      depth: math.max(k, 0.2) * (surface - core),
      halfWidth: halfWidth,
    );
  }

  /// Lo que nunca llega a cortar un lado, en radios desde el centro.
  static const coreLeft = 0.15;

  static double _area(List<Vector3> c) {
    var a = Vector3.zero();
    for (var i = 1; i + 1 < c.length; i++) {
      a += (c[i] - c[0]).cross(c[i + 1] - c[0]);
    }
    return a.length / 2;
  }

  /// Entre qué distancias de [o] hacia [v] (horizontales) está el corte
  /// convexo [c], o null.
  static (double, double)? _ray(List<Vector3> c, Vector3 o, Vector3 v) {
    final w = Vector3(-v.z, 0, v.x);
    double? lo, hi;
    for (var i = 0; i < c.length; i++) {
      final a = c[i] - o, b = c[(i + 1) % c.length] - o;
      final fa = a.dot(w), fb = b.dot(w);
      if ((fa >= 0) == (fb >= 0)) continue;
      final k = fa / (fa - fb);
      final t = a.dot(v) * (1 - k) + b.dot(v) * k;
      lo = lo == null ? t : math.min(lo, t);
      hi = hi == null ? t : math.max(hi, t);
    }
    return lo == null || hi! <= 0 ? null : (lo, hi);
  }

  /// La malla sin las mordidas [notches].
  MeshArrays carve(List<TreeNotch> notches) {
    final out = _Out();
    for (final (t, _) in _rest) {
      out.copy(mesh, t);
    }
    for (final f in _surface(notches)) {
      final n = f.notch;
      if (n == null) {
        out.polygon(f.poly);
      } else {
        out.cap([for (final v in f.poly) Vector3(v[0], v[1], v[2])],
            n._faces[f.face].n, TreeCutter.woodColor,
            tone: (q) => n.tone(f.face, q));
      }
    }
    return out.build();
  }

  /// Lo que queda a la vista de la madera sin las mordidas: su corteza y las
  /// paredes de cada una, sin las astillas sueltas.
  List<_Face> _surface(List<TreeNotch> notches) {
    final whole = <_Face>[], cut = <_Face>[];
    for (var i = 0; i < _bark.length; i++) {
      final near = _near(_bark[i], notches);
      final to = near.isEmpty ? whole : cut;
      for (final poly in _left(_bark[i], near)) {
        to.add((poly: poly, piece: i, face: 0, notch: null));
      }
      _walls(_bark[i], near, (poly, k, n) {
        to.add((poly: poly, piece: i, face: k, notch: n));
      });
    }
    return whole..addAll(notches.isEmpty ? cut : _withoutChips(cut, notches));
  }

  /// [faces] sin las astillas: entre dos mordidas puede quedar un pedacito
  /// en el aire. Solo se quita lo que es una superficie cerrada entera (sus
  /// áreas orientadas suman cero), así que nunca abre un hueco, y chica
  /// ([chipSize] radios), lejos del suelo y fuera de los demás tramos.
  List<_Face> _withoutChips(List<_Face> faces, List<TreeNotch> notches) {
    final up = List<int>.generate(faces.length, (i) => i);
    int root(int i) {
      while (up[i] != i) {
        i = up[i] = up[up[i]];
      }
      return i;
    }

    // Los puntos, a 0,05 mm, en un entero (21 bits por eje).
    int cell(double v) => (v * 2e4).round() & 0x1fffff;
    final at = <int, int>{};
    for (var i = 0; i < faces.length; i++) {
      for (final v in faces[i].poly) {
        final key = cell(v[0]) << 42 | cell(v[1]) << 21 | cell(v[2]);
        final j = at[key];
        if (j == null) {
          at[key] = i;
        } else if (j != i) {
          up[root(i)] = root(j);
        }
      }
    }
    final groups = <int, List<_Face>>{};
    for (var i = 0; i < faces.length; i++) {
      (groups[root(i)] ??= []).add(faces[i]);
    }
    if (groups.length < 2) return faces;
    final limit = notches.first.radius * chipSize;
    return [
      for (final g in groups.values)
        if (!_isChip(g, limit)) ...g,
    ];
  }

  /// Hasta qué tamaño es una astilla, en radios del tronco.
  static const chipSize = 0.8;

  bool _isChip(List<_Face> g, double limit) {
    if (g.length < 4) return false;
    final lo = Vector3.all(double.infinity), hi = -lo;
    final sum = Vector3.zero(), mid = Vector3.zero();
    var area = 0.0, count = 0;
    for (final f in g) {
      final pts = [for (final v in f.poly) Vector3(v[0], v[1], v[2])];
      final a = Vector3.zero();
      for (var i = 0; i < pts.length; i++) {
        Vector3.min(lo, pts[i], lo);
        Vector3.max(hi, pts[i], hi);
        mid.add(pts[i]);
        count++;
        if (i > 1) a.add((pts[i - 1] - pts[0]).cross(pts[i] - pts[0]));
      }
      // Las paredes miran hacia donde estaba la mordida.
      final n = f.notch;
      if (n != null && a.dot(n._faces[f.face].n) < 0) a.negate();
      sum.add(a);
      area += a.length;
    }
    if (lo.y < 0.02 || (hi - lo).length > limit) return false;
    if (sum.length > area * 1e-3) return false;
    mid.scale(1 / count);
    final own = {for (final f in g) f.piece};
    for (var i = 0; i < _bark.length; i++) {
      final p = _bark[i];
      if (own.contains(i) || p.lo > hi.y || p.hi < lo.y) continue;
      if (p.contains(mid)) return false;
      for (final f in g) {
        for (final v in f.poly) {
          if (p.contains(Vector3(v[0], v[1], v[2]))) return false;
        }
      }
    }
    return true;
  }

  /// El árbol con las mordidas [notches] partido a la altura [y]: tocón,
  /// madera de arriba y copa.
  ({MeshArrays stump, MeshArrays wood, MeshArrays leaves}) fell(
      List<TreeNotch> notches, double y) {
    final stump = _Out(), wood = _Out(), leaves = _Out();
    final up = _Plane(Vector3(0, 1, 0), Vector3(0, y, 0));
    final down = _Plane(Vector3(0, -1, 0), Vector3(0, y, 0));
    void halves(List<List<double>> poly, void Function(_Out, List<List<double>>) put) {
      final a = TreeCutter._clip(poly, up.atV);
      if (_solid(a)) put(wood, a);
      final b = TreeCutter._clip(poly, down.atV);
      if (_solid(b)) put(stump, b);
    }

    for (final (t, crown) in _rest) {
      // Las hojas se van enteras con la copa, aunque cuelguen debajo del
      // corte: el primer piso del pino quedaba flotando sobre el tocón.
      if (crown) {
        leaves.copy(mesh, t);
      } else {
        halves([
          for (var k = 0; k < 3; k++)
            TreeCutter._vertex(mesh, mesh.indices[t * 3 + k]),
        ], (o, q) => o.polygon(q));
      }
    }
    final tops = <List<Vector3>>[];
    for (final f in _surface(notches)) {
      final n = f.notch;
      halves(
          f.poly,
          (o, q) => n == null
              ? o.polygon(q)
              : o.cap([for (final v in q) Vector3(v[0], v[1], v[2])],
                  n._faces[f.face].n, TreeCutter.woodColor,
                  tone: (q) => n.tone(f.face, q)));
    }
    for (final p in _bark) {
      if (p.lo < y && p.hi > y) {
        tops.addAll(p.section(up));
      }
    }
    // La cara del corte. El anillo de madera más oscura, solo en el tramo
    // más grueso; los demás que cruzan esa altura (la punta del tramo de
    // abajo, las raíces), un pelo adentro para no pelear con él.
    tops.sort((a, b) => _area(b).compareTo(_area(a)));
    for (var i = 0; i < tops.length; i++) {
      final axis = tops[i].fold(Vector3.zero(), (s, p) => s + p) /
          tops[i].length.toDouble();
      final sink = Vector3(0, i == 0 ? 0 : 5e-4, 0);
      final whole = [
        for (final q in tops[i]) [q.x, q.y, q.z],
      ];
      for (final q in _minus(whole, notches)) {
        final face = [for (final v in q) Vector3(v[0], v[1], v[2])];
        stump.cap([for (final v in face) v - sink], up.n, TreeCutter.woodColor,
            ring: i == 0 ? TreeCutter.woodRing : null, center: axis);
        wood.cap([for (final v in face) v + sink], down.n,
            TreeCutter.woodColor);
      }
    }
    return (stump: stump.build(), wood: wood.build(), leaves: leaves.build());
  }

  /// Las mordidas que tocan el tramo [p] (las demás no le quitan nada).
  static List<TreeNotch> _near(_Piece p, List<TreeNotch> notches) => [
        for (final n in notches)
          if (n.lo < p.hi &&
              n.hi > p.lo &&
              n._faces.every((f) => p.points.any((q) => f.at(q) > _eps)))
            n,
      ];

  /// La corteza de [p] que queda fuera de las mordidas [near].
  static List<List<List<double>>> _left(_Piece p, List<TreeNotch> near) => [
        for (final tri in p.tris) ..._minus(tri, near),
        for (final tri in p.lids) ..._minus(tri, near),
      ];

  /// Las paredes que cada mordida de [near] deja en [p]: el corte del tubo
  /// por cada cara, dentro de la mordida y fuera de las demás.
  static void _walls(_Piece p, List<TreeNotch> near,
      void Function(List<List<double>> face, int k, TreeNotch n) put) {
    for (final n in near) {
      final others = [
        for (final o in near)
          if (!identical(o, n)) o,
      ];
      for (var k = 0; k < n._faces.length; k++) {
        for (final c in p.section(n._faces[k])) {
          var poly = [
            for (final q in c) [q.x, q.y, q.z],
          ];
          for (var j = 0; j < n._faces.length && poly.length >= 3; j++) {
            if (j != k) poly = TreeCutter._clip(poly, n._faces[j].atV);
          }
          if (!_solid(poly)) continue;
          for (final q in _minus(poly, others)) {
            put(q, k, n);
          }
        }
      }
    }
  }

  /// El polígono convexo [poly] menos las mordidas, en polígonos convexos.
  /// El que ninguna toca sale entero, sin partir.
  static List<List<List<double>>> _minus(
      List<List<double>> poly, List<TreeNotch> notches) {
    var left = [poly];
    for (final n in notches) {
      final next = <List<List<double>>>[];
      for (final q in left) {
        if (_apart(q, n)) {
          next.add(q);
          continue;
        }
        final parts = <List<List<double>>>[];
        var inside = q;
        for (final f in n._faces) {
          var lo = double.infinity, hi = -double.infinity;
          for (final v in inside) {
            final d = f.atV(v);
            lo = math.min(lo, d);
            hi = math.max(hi, d);
          }
          if (lo >= -_eps) continue;
          if (hi <= _eps) {
            inside = const [];
            break;
          }
          final (out, rest) = TreeCutter._split(inside, f);
          if (_solid(out)) parts.add(out);
          inside = rest;
        }
        if (_solid(inside)) {
          next.addAll(parts);
        } else {
          next.add(q);
        }
      }
      left = next;
    }
    return left;
  }

  /// Si alguna cara de la mordida deja todo [q] afuera.
  static bool _apart(List<List<double>> q, TreeNotch n) {
    for (final f in n._faces) {
      var out = true;
      for (final v in q) {
        if (f.atV(v) > _eps) {
          out = false;
          break;
        }
      }
      if (out) return true;
    }
    return false;
  }

  static const _eps = 1e-7;

  /// Un polígono con algo de área (no una línea).
  static bool _solid(List<List<double>> q) {
    if (q.length < 3) return false;
    var x = 0.0, y = 0.0, z = 0.0;
    final o = q[0];
    for (var i = 1; i + 1 < q.length; i++) {
      final a = q[i], b = q[i + 1];
      final ax = a[0] - o[0], ay = a[1] - o[1], az = a[2] - o[2];
      final bx = b[0] - o[0], by = b[1] - o[1], bz = b[2] - o[2];
      x += ay * bz - az * by;
      y += az * bx - ax * bz;
      z += ax * by - ay * bx;
    }
    return x * x + y * y + z * z > 1e-16;
  }
}

/// El árbol repartido por [TreeCutter.split].
class TreeSplit {
  TreeSplit({
    required this.y,
    required this.top,
    required this.half,
    required this.band,
    required this.below,
    required this.aboveWood,
    required this.leaves,
  });

  /// Entre qué alturas del filo sirve la franja, y su margen.
  final double y, top, half;
  final MeshArrays band, below, aboveWood, leaves;

  /// Si un golpe a la altura [h] cae en la franja (si no, se reparte de
  /// nuevo).
  bool covers(double h) => h >= y - 1e-6 && h <= top + 1e-6;
}

/// Junta polígonos (con atributos) y tapas en una malla.
class _Out {
  final pos = <double>[], nor = <double>[], col = <double>[], uv = <double>[];
  final idx = <int>[];
  final _from = <int, int>{};

  /// El triángulo [t] de [m] tal cual, compartiendo sus vértices (siempre
  /// de la misma malla).
  void copy(MeshArrays m, int t) {
    for (var k = 0; k < 3; k++) {
      final i = m.indices[t * 3 + k];
      idx.add(_from.putIfAbsent(i, () {
        final v = TreeCutter._vertex(m, i);
        pos.addAll(v.getRange(0, 3));
        nor.addAll(v.getRange(3, 6));
        col.addAll(v.getRange(6, 10));
        uv.addAll(v.getRange(10, 12));
        return pos.length ~/ 3 - 1;
      }));
    }
  }

  void polygon(List<List<double>> poly) {
    final base = pos.length ~/ 3;
    for (final v in poly) {
      final l2 = v[3] * v[3] + v[4] * v[4] + v[5] * v[5];
      final k = l2 > 1e-20 ? 1 / math.sqrt(l2) : 1.0;
      pos..add(v[0])..add(v[1])..add(v[2]);
      nor..add(v[3] * k)..add(v[4] * k)..add(v[5] * k);
      col..add(v[6])..add(v[7])..add(v[8])..add(v[9]);
      uv..add(v[10])..add(v[11]);
    }
    for (var i = 1; i + 1 < poly.length; i++) {
      idx..add(base)..add(base + i)..add(base + i + 1);
    }
  }

  /// Una tapa plana de madera (color liso) con normal [n]: el polígono
  /// [face] en el orden que tenga, girado para mirar hacia [n]. Con
  /// [ring], un anillo más oscuro a media distancia del centro.
  void cap(List<Vector3> face, Vector3 n, Vector3 color,
      {Vector3? ring, Vector3? center, double Function(Vector3)? tone}) {
    if (face.length < 3) return;
    var poly = face;
    // Antihoraria vista desde [n].
    var cx = 0.0, cy = 0.0, cz = 0.0;
    for (final p in poly) {
      cx += p.x;
      cy += p.y;
      cz += p.z;
    }
    final c = Vector3(cx, cy, cz)..scale(1 / poly.length);
    final o0 = poly[0];
    var turn = 0.0;
    for (var i = 1; i + 1 < poly.length; i++) {
      final a = poly[i], b = poly[i + 1];
      final ax = a.x - o0.x, ay = a.y - o0.y, az = a.z - o0.z;
      final bx = b.x - o0.x, by = b.y - o0.y, bz = b.z - o0.z;
      turn += (ay * bz - az * by) * n.x +
          (az * bx - ax * bz) * n.y +
          (ax * by - ay * bx) * n.z;
    }
    if (turn < 0) poly = poly.reversed.toList();
    final base = pos.length ~/ 3;
    void put(Vector3 p, Vector3 rgb) {
      final k = tone?.call(p) ?? 1.0;
      pos..add(p.x)..add(p.y)..add(p.z);
      nor..add(n.x)..add(n.y)..add(n.z);
      col
        ..add(rgb.x * k)
        ..add(rgb.y * k)
        ..add(rgb.z * k)
        ..add(SurfaceMark.cutWood);
      uv..add(0)..add(0);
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
    if (ring == null && tone != null && poly.length > 4) {
      // Con tono, en abanico desde el centro: el degradé hacia la arista
      // no depende de qué vértice abre el abanico.
      put(c, color);
      final k = poly.length;
      for (final p in poly) {
        put(p, color);
      }
      for (var i = 0; i < k; i++) {
        idx.addAll([base, base + 1 + i, base + 1 + (i + 1) % k]);
      }
      return;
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
