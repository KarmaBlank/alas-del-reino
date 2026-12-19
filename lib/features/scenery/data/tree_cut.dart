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

  /// La cara de arriba de la muesca mira hacia abajo, al suelo: más
  /// oscura que la de abajo, que mira al cielo (§5.11.6). Así la V se lee
  /// por sus dos tonos aun en la sombra, donde no hay sol que las separe.
  static const upperTone = 0.74;

  /// Lo que se oscurece la madera en la arista del fondo de la V
  /// (oclusión: le llega menos cielo), hasta nada en el borde de afuera.
  static const creaseDark = 0.42;

  /// La cuña [n] quitada de [m]. Solo se corta el **fuste**: las piezas
  /// de la malla que rodean el eje a la altura del corte (los tramos del
  /// tronco). Las raíces abiertas son aletas aparte que entran al tronco;
  /// de ellas solo se quita lo que queda dentro del tronco y de la cuña
  /// (no se ve de afuera), sin tapas: nada asoma del contorno.
  static MeshArrays notch(MeshArrays m, TreeNotch n) {
    final out = _Out();
    final role = _roles(m, n);
    final section = <List<Vector3>>[];
    for (var t = 0; t < m.indices.length; t += 3) {
      final poly = [
        for (var k = 0; k < 3; k++) _vertex(m, m.indices[t + k]),
      ];
      final r = role[t ~/ 3];
      if (r == _Role.none) {
        out.polygon(poly);
        continue;
      }
      if (r == _Role.trunk) {
        section.add([for (var k = 0; k < 3; k++) m.position(m.indices[t + k])]);
      }
      // El triángulo menos la cuña (convexa): la parte de afuera de cada
      // plano, dentro de los anteriores.
      var inside = poly;
      for (final g in r == _Role.trunk ? n.planes : n.innerPlanes) {
        final outside = _clip(inside, (p) => -g(p));
        if (outside.length >= 3) out.polygon(outside);
        inside = _clip(inside, g);
        if (inside.length < 3) break;
      }
    }
    // Las dos caras de la cuña (lo que queda a la vista adentro): el corte
    // del fuste, que es convexo, así que no sale de su contorno.
    // Cada cara con su tono (§5.11.6): la de arriba, que mira hacia
    // abajo, más oscura; las dos se oscurecen hacia la arista del fondo.
    for (final face in _caps([section], n.upper, [n.lower, ...n.bounds])) {
      out.cap(face, n.upperNormal, woodColor,
          tone: (p) => upperTone * n.creaseShade(p, face));
    }
    for (final face in _caps([section], n.lower, [n.upper, ...n.bounds])) {
      out.cap(face, n.lowerNormal, woodColor,
          tone: (p) => n.creaseShade(p, face));
    }
    return out.build();
  }

  /// El fuste a la altura [y] y por dónde morderlo: su centro y su radio
  /// de verdad (el del tramo del tronco, no el de las raíces abiertas que
  /// lo engordan), y el lado más cercano a [side] que cae **entre dos
  /// raíces**, donde la V se ve entera (de frente a una aleta quedaba
  /// tapada y solo asomaban astillas). Null si no hay fuste ahí.
  static ({Vector3 center, double radius, Vector3 side})? bite(
      MeshArrays m, double y, double nominalRadius, Vector3 side) {
    final rough = trunkAt(m, y, nominalRadius);
    // Si el fuste hallado no da corte (la corteza de una rama baja le
    // corrió el centro: pino, roble), se prueba en el eje del árbol con el
    // radio nominal. Sin corte, la tala caía al tronco genérico: tramo del
    // medio perdido, copa flotando y tocón negro (dueño, 2026-12-18).
    return (rough == null ? null : _biteAround(m, y, rough, side)) ??
        _biteAround(
            m, y, (center: Vector3(0, y, 0), radius: nominalRadius), side);
  }

  static ({Vector3 center, double radius, Vector3 side})? _biteAround(
      MeshArrays m,
      double y,
      ({Vector3 center, double radius}) rough,
      Vector3 side) {
    final probe = TreeNotch(
        center: rough.center, side: side, radius: rough.radius, depth: 0);
    final role = _roles(m, probe);
    // El corte del fuste a la altura y.
    final pts = <Vector3>[];
    final rootSum = <int, Vector3>{};
    for (var t = 0; t < role.length; t++) {
      if (role[t] == _Role.none) continue;
      final p = [for (var k = 0; k < 3; k++) m.position(m.indices[t * 3 + k])];
      if (role[t] == _Role.trunk) {
        for (var k = 0; k < 3; k++) {
          final a = p[k], b = p[(k + 1) % 3];
          if ((a.y >= y) == (b.y >= y)) continue;
          pts.add(a + (b - a) * ((y - a.y) / (b.y - a.y)));
        }
      }
      // Cada triángulo: hacia dónde sale (las raíces, y las cortas que
      // quedaron soldadas al fuste y lo abultan).
      final mid = (p[0] + p[1] + p[2]) / 3.0;
      // Solo lo que llega cerca de la altura del corte: una raíz que se
      // abre más abajo no tapa la V (2026-12-13).
      if ((mid.y - y).abs() > rough.radius) continue;
      final key = (mid.x * 50).round() * 100000 + (mid.z * 50).round();
      rootSum[key] = mid;
    }
    if (pts.length < 3) return null;
    final c = pts.fold(Vector3.zero(), (s, q) => s + q) / pts.length.toDouble();
    c.y = y;
    // La mediana: una raíz soldada no engorda el fuste.
    final rs = [for (final q in pts) Vector3(q.x - c.x, 0, q.z - c.z).length]
      ..sort();
    final r = rs[rs.length ~/ 2];
    // Las direcciones de las raíces (lo de afuera del fuste).
    final dirs = <double>[];
    for (final q in rootSum.values) {
      final d = Vector3(q.x - c.x, 0, q.z - c.z);
      if (d.length < r * 1.1) continue;
      dirs.add(math.atan2(d.z, d.x));
    }
    var want = Vector3(side.x, 0, side.z)..normalize();
    if (dirs.length >= 2) {
      dirs.sort();
      final a0 = math.atan2(want.z, want.x);
      // Lo más cerca posible de donde entró el filo, en un hueco entre
      // raíces con 25° de aire a cada lado, o en medio de uno de 45° o más
      // (antes: el hueco más ancho a menos de 90°, y la muesca se iba casi
      // detrás del tronco; dueño, 2026-12-13). Sin hueco así, el más ancho
      // del lado de los golpes.
      const margin = 25 * math.pi / 180;
      const minGap = 45 * math.pi / 180;
      double wrap(double a) {
        var o = a % (2 * math.pi);
        if (o > math.pi) o -= 2 * math.pi;
        return o;
      }

      double? best;
      var bestOff = double.infinity;
      var wide = a0, wideScore = -double.infinity;
      for (var i = 0; i < dirs.length; i++) {
        final from = dirs[i];
        var to = dirs[(i + 1) % dirs.length];
        if (to <= from) to += 2 * math.pi;
        final mid = (from + to) / 2;
        final score =
            (to - from) - (wrap(mid - a0).abs() > math.pi / 2 ? 10 : 0);
        if (score > wideScore) {
          wideScore = score;
          wide = mid;
        }
        final lo = from + margin, hi = to - margin;
        // Un hueco angosto (pero donde la V entra) sirve por su medio.
        if (hi < lo && to - from < minGap) continue;
        // a0 llevado a la vuelta del hueco y recortado a sus bordes.
        final a = from + ((a0 - from) % (2 * math.pi));
        final c = hi < lo ? mid : a.clamp(lo, hi);
        final off = wrap(c - a0).abs();
        if (off < bestOff) {
          bestOff = off;
          best = c;
        }
      }
      final pick = best != null && bestOff <= math.pi / 2 ? best : wide;
      want = Vector3(math.cos(pick), 0, math.sin(pick));
    }
    return (center: c, radius: r, side: want);
  }

  /// Qué es cada triángulo para la cuña: fuste (se corta con tapas),
  /// otra corteza cerca (raíz: solo se le quita lo de adentro del tronco)
  /// o nada (no se toca: hojas, ramas, lo lejano).
  static List<_Role> _roles(MeshArrays m, TreeNotch n) {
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

    bool bark(int t) {
      for (var k = 0; k < 3; k++) {
        if (!_isBark(m.colors[m.indices[t * 3 + k] * 4 + 3])) return false;
      }
      return true;
    }

    for (var t = 0; t < count; t++) {
      if (!bark(t)) continue;
      final a = find(key[m.indices[t * 3]]);
      parent[find(key[m.indices[t * 3 + 1]])] = a;
      parent[find(key[m.indices[t * 3 + 2]])] = a;
    }
    // Por pieza, en la franja de la cuña: qué tan cerca y lejos del eje.
    final band = n.radius * 1.2;
    final lo = <int, double>{}, hi = <int, double>{};
    // Hacia dónde (ángulo alrededor del eje) tiene vértices cada pieza.
    final around = <int, List<double>>{};
    // Lo mismo, solo con los vértices en el anillo del fuste (0,3–1,8
    // radios), y qué triángulos caen enteros en ese anillo.
    final ringAround = <int, List<double>>{};
    final inRing = List<bool>.filled(count, false);
    final near = List<bool>.filled(count, false);
    for (var t = 0; t < count; t++) {
      if (!bark(t)) continue;
      var y0 = double.infinity, y1 = -double.infinity;
      for (var k = 0; k < 3; k++) {
        final y = m.positions[m.indices[t * 3 + k] * 3 + 1];
        y0 = math.min(y0, y);
        y1 = math.max(y1, y);
      }
      if (y1 < n.apex.y - band || y0 > n.apex.y + band) continue;
      near[t] = true;
      final c = find(key[m.indices[t * 3]]);
      var ring = true;
      for (var k = 0; k < 3; k++) {
        final i = m.indices[t * 3 + k];
        final dx = m.positions[i * 3] - n.center.x;
        final dz = m.positions[i * 3 + 2] - n.center.z;
        final r = math.sqrt(dx * dx + dz * dz);
        lo[c] = math.min(lo[c] ?? double.infinity, r);
        hi[c] = math.max(hi[c] ?? 0, r);
        final a = math.atan2(dz, dx);
        (around[c] ??= []).add(a);
        if (r >= n.radius * 0.3 && r <= n.radius * 1.8) {
          (ringAround[c] ??= []).add(a);
        } else {
          ring = false;
        }
      }
      inRing[t] = ring;
    }
    // Fuste: rodea el eje (sin huecos de más de 140° alrededor) sin llegar
    // a él ni abrirse lejos. Una raíz corta cabe en los radios pero se
    // queda de un lado: no es fuste.
    bool surrounds(List<double> a) {
      a.sort();
      var gap = a.first + 2 * math.pi - a.last;
      for (var i = 1; i < a.length; i++) {
        gap = math.max(gap, a[i] - a[i - 1]);
      }
      // 140°: un fuste de 4 lados algo inclinado deja huecos de ~110°
      // alrededor del centro del corte (tallForest, abedul); una raíz
      // de un lado deja más de 180° (2026-12-18).
      return gap <= math.pi * 140 / 180;
    }

    bool trunk(int c) =>
        lo[c]! >= n.radius * 0.3 &&
        hi[c]! <= n.radius * 1.8 &&
        surrounds(around[c]!);
    // Un tramo del fuste soldado a sus raíces (tallForest, roble, sauce,
    // abedul): la pieza se abre lejos, pero lo que está en el anillo del
    // fuste y lo rodea es fuste. Antes la pieza entera era «raíz», el
    // corte no tenía fuste y la tala caía a los cubitos (2026-12-18).
    final ringTrunk = <int, bool>{};
    bool trunkTri(int t) {
      final c = find(key[m.indices[t * 3]]);
      if (trunk(c)) return true;
      if (!inRing[t]) return false;
      return ringTrunk[c] ??=
          ringAround[c] != null && surrounds(ringAround[c]!);
    }
    return [
      for (var t = 0; t < count; t++)
        !near[t]
            ? _Role.none
            : trunkTri(t)
                ? _Role.trunk
                : _Role.root,
    ];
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
      // Las hojas se van enteras con la copa, aunque cuelguen debajo del
      // corte: el primer piso del pino quedaba flotando sobre el tocón.
      if (leaf) {
        leaves.polygon(poly);
        continue;
      }
      final top = wood;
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

  /// Reparte [m] una sola vez, al primer golpe a la altura [y] de un tronco
  /// de radio [radius] (`recursos.md` §5.11.2):
  /// - [TreeSplit.band]: lo que no es hoja ni ramita y cruza la franja
  ///   [y] ± [cutBandRadii]·[radius]. Es lo único que tocan [bite],
  ///   [notch] y [fell]: los golpes rehacen esto (decenas de triángulos)
  ///   y no el árbol entero.
  /// - [TreeSplit.below] / [TreeSplit.aboveWood]: el resto de la madera,
  ///   abajo y arriba de la franja (el tocón y lo que cae).
  /// - [TreeSplit.leaves]: hojas y ramitas sueltas, que se van con la
  ///   copa (como en [fell]).
  /// Con la franja, [notch] y [fell] dan los mismos triángulos que con la
  /// malla entera (test).
  static TreeSplit split(MeshArrays m, double y, double radius) {
    final half = cutBandRadii * radius + 0.05;
    final band = _Out(), below = _Out(), above = _Out(), leaves = _Out();
    final twig = _twigs(m);
    for (var t = 0; t < m.indices.length; t += 3) {
      final poly = [
        for (var k = 0; k < 3; k++) _vertex(m, m.indices[t + k]),
      ];
      if (twig[t ~/ 3] || poly.every((v) => _isLeaf(v[9]))) {
        leaves.polygon(poly);
        continue;
      }
      var lo = poly[0][1], hi = lo;
      for (final v in poly) {
        lo = math.min(lo, v[1]);
        hi = math.max(hi, v[1]);
      }
      if (hi < y - half) {
        below.polygon(poly);
      } else if (lo > y + half) {
        above.polygon(poly);
      } else {
        band.polygon(poly);
      }
    }
    return TreeSplit(
      y: y,
      half: half,
      band: band.build(),
      below: below.build(),
      aboveWood: above.build(),
      leaves: leaves.build(),
    );
  }

  /// Media franja de [split], en radios del tronco: cubre lo que miran
  /// [notch] (1,2 r), [bite] y la cara del corte de [fell] (3 r + la
  /// hondura, ≤ 3,85 r).
  static const cutBandRadii = 4.0;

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

  /// Dónde está el eje del tronco y qué tan grueso es a la altura [y] del
  /// marco derecho (de la corteza cercana): para que la cuña muerda el
  /// tronco que se ve y no el que dice la ficha.
  static ({Vector3 center, double radius})? trunkAt(
      MeshArrays m, double y, double nominalRadius) {
    final band = math.max(nominalRadius * 1.2, 0.02);
    var sx = 0.0, sz = 0.0, k = 0;
    final pts = <Vector3>[];
    // Las ramitas sueltas (corteza que se va con la copa) no son fuste:
    // la ramita baja del pino torcido corría el centro, y la franja de
    // [split] ya no las lleva (2026-12-17).
    final twig = _twigs(m);
    final trunkVertex = Uint8List(m.vertexCount);
    for (var t = 0; t < twig.length; t++) {
      if (twig[t]) continue;
      for (var e = 0; e < 3; e++) {
        trunkVertex[m.indices[t * 3 + e]] = 1;
      }
    }
    for (var i = 0; i < m.vertexCount; i++) {
      if (!_isBark(m.colors[i * 4 + 3]) || trunkVertex[i] == 0) continue;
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
    // Entre dos anillos de un tronco largo (anillos cada 0,65 u en el pino
    // a escala 1,3) no hay vértices en la banda: se usan los bordes de la
    // corteza que cruzan la altura del corte (2026-12-16).
    if (k < 3) {
      final lim = math.pow(nominalRadius * 1.6 + 0.02, 2);
      for (var t = 0; t < m.indices.length; t += 3) {
        if (twig[t ~/ 3]) continue;
        for (var e = 0; e < 3; e++) {
          final a = m.indices[t + e], b = m.indices[t + (e + 1) % 3];
          if (!_isBark(m.colors[a * 4 + 3]) || !_isBark(m.colors[b * 4 + 3])) continue;
          final ay = m.positions[a * 3 + 1], by = m.positions[b * 3 + 1];
          if ((ay >= y) == (by >= y)) continue;
          final f = (y - ay) / (by - ay);
          final px = m.positions[a * 3] + (m.positions[b * 3] - m.positions[a * 3]) * f;
          final pz = m.positions[a * 3 + 2] +
              (m.positions[b * 3 + 2] - m.positions[a * 3 + 2]) * f;
          if (px * px + pz * pz > lim) continue;
          sx += px;
          sz += pz;
          k++;
          pts.add(Vector3(px, y, pz));
        }
      }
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

  double Function(Vector3) _bound(double a) => _boundAt(a, reach);

  double Function(Vector3) _boundAt(double a, double k) {
    final d = Vector3(math.cos(a), 0, math.sin(a));
    final lim = radius * k;
    return (p) => lim - (p - center).dot(d);
  }

  /// Los planos de la cuña (≥ 0 adentro): sus dos caras y el octógono.
  late final List<double Function(Vector3)> planes = [upper, lower, ...bounds];

  /// La cuña para lo que no es fuste (las raíces que entran al tronco):
  /// solo hasta el borde del tronco (1,1 radios: el tronco es un prisma y
  /// sus esquinas pasan el radio medio), sin tapas.
  late final List<double Function(Vector3)> innerPlanes = [
    upper,
    lower,
    for (var k = 0; k < 8; k++) _boundAt(k * math.pi / 4, 1.1),
  ];

  /// ≥ 0 debajo de la cara de arriba (lado de la cuña).
  double upper(Vector3 p) => (p - apex).dot(upperNormal);

  /// ≥ 0 encima de la cara de abajo (lado de la cuña).
  double lower(Vector3 p) => (p - apex).dot(lowerNormal);

  /// Dentro de la cuña (lo que se quitó).
  bool removes(Vector3 p) => planes.every((g) => g(p) > 1e-6);

  /// La arista del fondo de la V: horizontal, por [apex], de costado.
  late final Vector3 crease = Vector3(0, 1, 0).cross(side)..normalize();

  /// Qué tan lejos de la arista está [p] (u).
  double creaseDistance(Vector3 p) {
    final d = p - apex;
    return (d - crease * d.dot(crease)).length;
  }

  /// La oclusión de la arista en [p] de la cara [face] (§5.11.6):
  /// `1 − creaseDark·(1 − s)²`, con `s` la distancia a la arista sobre la
  /// más lejana de la cara. Oscuro en el fondo y nada en el borde.
  double creaseShade(Vector3 p, List<Vector3> face) {
    var far = 0.0;
    for (final q in face) {
      far = math.max(far, creaseDistance(q));
    }
    if (far < 1e-9) return 1;
    final s = (creaseDistance(p) / far).clamp(0.0, 1.0);
    return 1 - TreeCutter.creaseDark * (1 - s) * (1 - s);
  }
}

enum _Role { none, trunk, root }

/// Junta polígonos (con atributos) y tapas en una malla.
/// El árbol repartido por [TreeCutter.split].
class TreeSplit {
  TreeSplit({
    required this.y,
    required this.half,
    required this.band,
    required this.below,
    required this.aboveWood,
    required this.leaves,
  });

  /// Altura del corte con que se repartió y media franja.
  final double y, half;
  final MeshArrays band, below, aboveWood, leaves;

  /// Si un golpe a la altura [h] cae en la franja (si no, se reparte de
  /// nuevo): la cara del corte mira hasta 3,85 r de la arista, que está a
  /// la altura del golpe.
  bool covers(double h, double radius) =>
      (h - y).abs() + 3.85 * radius <= half;
}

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
      {Vector3? ring, Vector3? center, double Function(Vector3)? tone}) {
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
      final k = tone?.call(p) ?? 1.0;
      pos.addAll([p.x, p.y, p.z]);
      nor.addAll([n.x, n.y, n.z]);
      col.addAll([rgb.x * k, rgb.y * k, rgb.z * k, SurfaceMark.cutWood]);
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
    if (ring == null && tone != null) {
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
