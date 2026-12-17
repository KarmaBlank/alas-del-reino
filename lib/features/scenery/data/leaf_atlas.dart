import 'dart:math' as math;
import 'dart:typed_data';

import 'package:vector_math/vector_math.dart';

import 'cluster_geometry.dart';
import 'conifer_geometry.dart';
import 'leaf_geometry.dart';
import 'mesh_arrays.dart';
import 'ww_flora.dart';

/// Atlas de matas de hojitas (`scenery_v2.md` §26.5): cada casilla es una
/// mata de 15–20 hojas paramétricas (§26.1) en filotaxis (§26.2),
/// rasterizada en código. Nada se dibuja a mano: sale todo de la fórmula.
/// Dónde quedó una fronda en su casilla y su contorno (§3.11, etapa 2).
typedef FrondFrame = ({
  double cx,
  double cz,
  double span,

  /// El contorno de cada mitad (z > 0 y z < 0, en valor absoluto), en el
  /// plano de la fronda: un polígono convexo que la abraza, del tallo
  /// (z = 0, en la punta) por el borde hasta el tallo otra vez (en la
  /// base). La tarjeta se recorta a él y pinta poco hueco.
  List<List<({double x, double z})>> halves,

  /// El nivel simple (LOD1): la fronda entera, plana, en un hexágono
  /// que la abraza (4 triángulos por cara en vez de 12).
  List<Vector2> coarseOutline,
});

class ClumpAtlas {
  ClumpAtlas(this.size, this.tiles, this.rgba, this.outlines,
      {this.clumpVariants = 4, this.leafVariants = 0,
      this.frondFrames = const []});

  /// Casillas de matas (las primeras) y de hojas sueltas (las que siguen,
  /// `vegetacion_matematica.md` §3.9).
  final int clumpVariants, leafVariants;

  /// La casilla de la hoja suelta [i] (0..[leafVariants]).
  int leafTile(int i) => clumpVariants + i;

  /// Frondas de pino (§3.11, etapa 2): van después de las hojas sueltas.
  /// Por cada una, cómo se pasa de su plano (x a lo largo del tallo, z
  /// de costado, en u de fronda) a la UV de su casilla:
  /// `((x − cx) / span + ½, (z − cz) / span + ½)`.
  final List<FrondFrame> frondFrames;

  int get frondVariants => frondFrames.length;

  /// La casilla de la fronda [i].
  int frondTile(int i) => clumpVariants + leafVariants + i;

  /// UV del atlas del punto (x, z) del plano de la fronda [i].
  Vector2 frondUv(int i, double x, double z) {
    final f = frondFrames[i];
    return atlasUv(frondTile(i),
        Vector2((x - f.cx) / f.span + 0.5, (z - f.cz) / f.span + 0.5));
  }

  /// Lado del atlas en píxeles y casillas por lado.
  final int size, tiles;

  /// Píxeles RGBA (alfa 0 o 255: alpha-test, sin mezcla).
  final Uint8List rgba;

  /// El contorno de cada mata, en UV de su casilla (0..1): un polígono
  /// convexo de [outlineSides] vértices que abraza las hojas (el plano se
  /// recorta a él para pintar menos hueco).
  final List<List<Vector2>> outlines;

  int get variants => clumpVariants;

  /// UV del atlas de un punto (u, v) de la casilla [variant].
  Vector2 atlasUv(int variant, Vector2 uv) {
    final tx = variant % tiles, ty = variant ~/ tiles;
    return Vector2((tx + uv.x) / tiles, (ty + uv.y) / tiles);
  }
}

/// Normal del plano guardada en la parte entera de la UV (§26.5): el
/// atributo `normal` lleva la de la envolvente (la luz) y el shader no
/// puede sacar la del plano de las derivadas (en este motor `dFdx` da 0 en
/// el material). Octaédrica, [cardNormalSteps] pasos por eje; la parte
/// fraccionaria es la UV del atlas. Todos los vértices de un plano tienen
/// la misma parte entera: interpolar (shader, horneado, tala) no la toca.
const cardNormalSteps = 64;

/// [atlas] (0–1) con la normal [n] del plano en la parte entera.
Vector2 packCardUv(Vector2 atlas, Vector3 n) {
  final m = n.normalized();
  final s = m.x.abs() + m.y.abs() + m.z.abs();
  var ox = m.x / s, oy = m.z / s;
  if (m.y < 0) {
    final tx = (1 - oy.abs()) * (ox >= 0 ? 1 : -1);
    final ty = (1 - ox.abs()) * (oy >= 0 ? 1 : -1);
    ox = tx;
    oy = ty;
  }
  int q(double o) => ((o * 0.5 + 0.5) * (cardNormalSteps - 1)).round();
  const top = 1 - 1 / 4096;
  return Vector2(q(ox) + atlas.x.clamp(0.0, top), q(oy) + atlas.y.clamp(0.0, top));
}

/// La UV del atlas (parte fraccionaria).
double cardAtlasCoord(double c) => c - c.floorToDouble();

/// La normal del plano guardada por [packCardUv].
/// Mata que mira a la cámara (`vegetacion_matematica.md` §3.10): la
/// parte entera de la UV lleva el ancho ([billboardWidthSteps] pasos por
/// unidad) y el giro propio en pantalla (64 pasos en ±[billboardRollMax]);
/// la fraccionaria, el atlas.
const billboardWidthSteps = 16;
const billboardRollMax = 0.45;

Vector2 packBillboardUv(Vector2 atlas, double width, double roll) {
  final qx = (width * billboardWidthSteps).round().clamp(1, 63);
  final qy = ((roll / billboardRollMax * 0.5 + 0.5) * 63).round().clamp(0, 63);
  const top = 1 - 1 / 4096;
  return Vector2(qx + atlas.x.clamp(0.0, top), qy + atlas.y.clamp(0.0, top));
}

/// Ancho y giro de una mata desde su UV.
(double, double) unpackBillboard(double u, double v) => (
      u.floorToDouble() / billboardWidthSteps,
      (v.floorToDouble() / 63 * 2 - 1) * billboardRollMax,
    );

/// La esquina de una mata vista desde [toViewer] (hacia quien mira,
/// unitario) con [up] el eje del árbol: lo mismo que el vértice de
/// `scenery.fmat` (§3.10). [tileUv] es el punto en la casilla (0..1).
Vector3 billboardCorner(Vector3 center, Vector2 tileUv, double width,
    double roll, Vector3 toViewer, Vector3 up) {
  var right = up.cross(toViewer);
  if (right.length2 < 1e-8) right = Vector3(1, 0, 0).cross(toViewer);
  right.normalize();
  final top = toViewer.cross(right)..normalize();
  final x = (tileUv.x - 0.5) * width, y = (0.5 - tileUv.y) * width;
  final c = math.cos(roll), s = math.sin(roll);
  return center + right * (x * c - y * s) + top * (x * s + y * c);
}

/// Si la marca [a] es de una mata que mira a la cámara (0,845–0,875).
bool isBillboardMark(double a) => a > 0.845 && a < 0.875;

/// Copia de [m] con cada mata (§3.10) abierta hacia [toViewer]: para el
/// impostor y el render aislado, que no tienen el vértice del shader.
MeshArrays expandBillboards(MeshArrays m, Vector3 toViewer, int tiles,
    {Vector3? up}) {
  final v = toViewer.normalized();
  final u = up ?? Vector3(0, 1, 0);
  final pos = Float32List.fromList(m.positions);
  final nor = Float32List.fromList(m.normals);
  for (var i = 0; i < m.vertexCount; i++) {
    if (!isBillboardMark(m.colors[i * 4 + 3])) continue;
    final uu = m.uvs[i * 2], vv = m.uvs[i * 2 + 1];
    final (w, roll) = unpackBillboard(uu, vv);
    final ax = (uu - uu.floorToDouble()) * tiles, ay = (vv - vv.floorToDouble()) * tiles;
    final tile = Vector2(ax - ax.floorToDouble(), ay - ay.floorToDouble());
    final c = m.position(i);
    final p = billboardCorner(c, tile, w, roll, v, u);
    pos[i * 3] = p.x;
    pos[i * 3 + 1] = p.y;
    pos[i * 3 + 2] = p.z;
    // El abombado de pelota del shader.
    final n = (m.normal(i).normalized() + (p - c) * (0.7 / math.max(0.5 * w, 1e-3)) + v * 0.4)
      ..normalize();
    nor[i * 3] = n.x;
    nor[i * 3 + 1] = n.y;
    nor[i * 3 + 2] = n.z;
  }
  return MeshArrays(pos, nor, m.colors, m.uvs, m.indices);
}

Vector3 unpackCardNormal(double u, double v) {
  var ox = u.floorToDouble() / (cardNormalSteps - 1) * 2 - 1;
  var oy = v.floorToDouble() / (cardNormalSteps - 1) * 2 - 1;
  final y = 1 - ox.abs() - oy.abs();
  if (y < 0) {
    final tx = (1 - oy.abs()) * (ox >= 0 ? 1 : -1);
    final ty = (1 - ox.abs()) * (oy >= 0 ? 1 : -1);
    ox = tx;
    oy = ty;
  }
  return Vector3(ox, y, oy)..normalize();
}

/// Píxeles (de la casilla) hasta donde sube y baja el SDF del alfa.
const sdfInside = 7.0, sdfOutside = 3.0;

/// Distancia (chamfer 3-4, en píxeles) de cada píxel al semillero más
/// cercano ([seed] true): dos pasadas, ida y vuelta.
Float64List _chamfer(int n, bool Function(int) seed) {
  final d = Float64List(n * n);
  for (var i = 0; i < n * n; i++) {
    d[i] = seed(i) ? 0 : 1e9;
  }
  void relax(int i, int x, int y, int dx, int dy, double w) {
    final xx = x + dx, yy = y + dy;
    if (xx < 0 || yy < 0 || xx >= n || yy >= n) return;
    final c = d[yy * n + xx] + w;
    if (c < d[i]) d[i] = c;
  }

  for (var y = 0; y < n; y++) {
    for (var x = 0; x < n; x++) {
      final i = y * n + x;
      relax(i, x, y, -1, 0, 1);
      relax(i, x, y, 0, -1, 1);
      relax(i, x, y, -1, -1, 1.4142);
      relax(i, x, y, 1, -1, 1.4142);
    }
  }
  for (var y = n - 1; y >= 0; y--) {
    for (var x = n - 1; x >= 0; x--) {
      final i = y * n + x;
      relax(i, x, y, 1, 0, 1);
      relax(i, x, y, 0, 1, 1);
      relax(i, x, y, 1, 1, 1.4142);
      relax(i, x, y, -1, 1, 1.4142);
    }
  }
  return d;
}

/// Umbral del alpha-test según el ángulo entre el plano y la vista
/// (§26.5): de frente, 0,5 (el borde de la hoja); de canto, 1 (no queda
/// nada). El shader hace la misma cuenta.
double erosionThreshold(double cosView) {
  final c = cosView.abs();
  final s = ((c - 0.08) / (0.45 - 0.08)).clamp(0.0, 1.0);
  final k = s * s * (3 - 2 * s);
  // Pasa de 1 (1,02) del todo de canto: el corazón de cada hoja tiene
  // alpha 1 y con el tope justo en 1 sobrevivía como una tira estirada
  // (la «tira diagonal» arriba de la copa, 2026-12-15).
  return 0.5 + 0.52 * (1 - k);
}

/// Lados del contorno de cada mata.
// 6 (antes 8): 4 triángulos por plano en vez de 6, para poner más planos
// más chicos dentro del mismo tope (§26.5, 2026-12-15).
const outlineSides = 6;

/// Una mata en 3D, con la mata mirando a +y (hacia quien la ve):
/// filotaxis de Vogel (radio ∝ √i, ángulo áureo). Las del centro, más
/// arriba y paradas; las del borde, más bajas, acostadas y más grandes:
/// un montoncito como las matas de la referencia.
List<LeafPlacement> clumpLeaves(int count, math.Random rng) {
  final out = <LeafPlacement>[];
  final phase = rng.nextDouble() * 2 * math.pi;
  for (var i = count - 1; i >= 0; i--) {
    final f = math.sqrt((i + 0.5) / count); // 0 centro, 1 borde
    final a = phase + i * goldenAngle + (rng.nextDouble() - 0.5) * 0.25;
    final radial = Vector3(math.cos(a), 0, math.sin(a));
    final elev = 0.6 - 0.5 * f + (rng.nextDouble() - 0.5) * 0.15;
    final axis = (radial * math.cos(elev) + Vector3(0, 1, 0) * math.sin(elev))
      ..normalize();
    final size = 0.42 + 0.2 * f + 0.05 * rng.nextDouble();
    // Las del centro nacen del otro lado y lo cruzan: sin hueco.
    final base = radial * (0.34 * f - 0.16 * (1 - f)) +
        Vector3(0, 0.22 * (1 - f * f), 0);
    out.add(LeafPlacement(base, axis, skyward(axis, Vector3(0, 1, 0)), size));
  }
  return out;
}

/// Arma el atlas de [kind]: [tiles]² matas, cada una de 15–20 hojas.
///
/// El alfa no es 0/255 sino la distancia al borde de cada hoja (SDF:
/// 0,5 en el borde, ver [sdfInside]); el alpha-test corta en 0,5 de
/// frente y sube con el ángulo ([erosionThreshold]).
///
/// Rasterizado con z-buffer (sobremuestreo 2× para el borde), vista
/// ortográfica desde arriba de la mata con un leve giro por variante. El
/// color de cada hoja es su tono por Lambert con la normal real de la
/// hoja: el pliegue del nervio deja una mitad clara y otra oscura, y así
/// cada hojita se lee aunque esté en un plano. Abajo, más oscuro (AO por
/// altura dentro de la mata).
///
/// Casillas 0–3: matas. Casillas 4–11: hojas sueltas (§3.9), una hoja por
/// casilla, acostada y vista de arriba, con su contorno (un rectángulo
/// ajustado a la hoja) para que el quad pinte poco hueco.
ClumpAtlas buildClumpAtlas(LeafKind kind,
    {int seed = 1, int size = 1024, int tiles = 4, int clumps = 4,
    int leaves = 8, int fronds = 4, Vector3? color, bool rosettes = false}) {
  assert(clumps + leaves + fronds <= tiles * tiles);
  final base = color ?? Vector3(0.3, 0.56, 0.22);
  // Lóbulos más marcados que la hoja suelta: se leen de lejos.
  final lp = LeafParams.of(kind);
  final params = lp.lobes > 0
      ? LeafParams(width: lp.width, a: lp.a, b: lp.b, lobes: lp.lobes,
          lobeDepth: math.min(0.6, lp.lobeDepth * 1.6), fold: lp.fold,
          curl: lp.curl, samples: lp.samples, lobePoints: lp.lobePoints)
      : rosettes
          // §3.14: hojas de roseta más anchas y menos afiladas (en el juego
          // las finas se leían como un cactus).
          ? LeafParams(width: lp.width * 1.45, a: lp.a, b: lp.b * 0.75,
              fold: lp.fold, curl: lp.curl, samples: lp.samples)
          : lp;
  final leafMesh = buildLeaf(params, color: base, petiole: 0.08);
  // Borde: q = distancia al nervio (0) o al borde (1), de la forma local.
  final edge = [
    for (var k = 0; k < leafMesh.vertexCount; k++)
      () {
        final p = leafMesh.position(k);
        final w = params.halfWidth(p.x.clamp(0.0, 1.0)) * math.cos(params.fold);
        return w < 1e-6 ? 0.0 : (p.z.abs() / w).clamp(0.0, 1.0);
      }(),
  ];
  // Del verde azulado al lima amarillento (la referencia).
  // La roseta (§3.14 de vegetacion_matematica.md), del verde hondo al lima vivo de su referencia.
  final blueGreen = rosettes ? Vector3(0.3, 0.58, 0.3) : Vector3(0.17, 0.46, 0.33),
      lime = rosettes ? Vector3(0.86, 0.97, 0.44) : Vector3(0.58, 0.72, 0.2);
  final cell = size ~/ tiles;
  const ss = 2;
  final big = cell * ss;
  final rgba = Uint8List(size * size * 4);
  final outlines = <List<Vector2>>[];
  final light = Vector3(-0.45, 0.8, 0.4)..normalize();
  for (var v = 0; v < clumps + leaves; v++) {
    final rng = math.Random(seed * 1013 + v * 7 + kind.index * 101);
    final single = v >= clumps;
    final count = 15 + rng.nextInt(6);
    // Leve giro: la mata vista un poco de costado (la hoja suelta, casi de
    // frente: se ve el pliegue del nervio).
    final tilt = single
        ? Matrix3.rotationX(0.12 + 0.1 * rng.nextDouble())
        : Matrix3.rotationX(0.25 + 0.15 * rng.nextDouble()) *
            Matrix3.rotationY(rng.nextDouble() * 2 * math.pi);
    final b = MeshBuilder();
    final tints = <Vector3>[];
    if (single) {
      // Una hoja: el ancho y la hondura de los lóbulos varían por casilla;
      // el tono va del verde azulado al lima a lo largo de las variantes.
      final i = v - clumps;
      final vp = LeafParams(width: params.width * (0.9 + 0.2 * rng.nextDouble()),
          a: params.a, b: params.b, lobes: params.lobes,
          lobeDepth: params.lobeDepth * (0.85 + 0.3 * rng.nextDouble()),
          fold: params.fold, curl: params.curl, samples: params.samples,
          lobePoints: params.lobePoints);
      final one = buildLeaf(vp, color: base, petiole: 0.08);
      appendLeaf(b, one, LeafPlacement(Vector3(-0.5, 0, 0), Vector3(1, 0, 0),
          Vector3(0, 1, 0), 1));
      final s = (0.15 + 0.75 * i / math.max(1, leaves - 1) +
              (rng.nextDouble() - 0.5) * 0.1)
          .clamp(0.0, 1.0);
      final tint = blueGreen + (lime - blueGreen) * s;
      for (var k = 0; k < one.vertexCount; k++) {
        final p = one.position(k);
        final w = vp.halfWidth(p.x.clamp(0.0, 1.0)) * math.cos(vp.fold);
        final q = w < 1e-6 ? 0.0 : (p.z.abs() / w).clamp(0.0, 1.0);
        // Borde más claro y el nervio más oscuro.
        tints.add(tint * (0.92 + 0.3 * q * q) * (q < 0.08 ? 0.8 : 1.0));
      }
    }
    // Arbusto de rosetas (§3.14 de vegetacion_matematica.md): la casilla es una roseta (§3.2: verticilos
    // de hojas en punta girados por el ángulo áureo) vista desde arriba,
    // con el anillo de afuera más verde azulado y el centro lima.
    final placements = single
        ? const <LeafPlacement>[]
        : rosettes
            ? rosetteLeaves(center: Vector3.zero(),
                rings: [7 + rng.nextInt(3), 6 + rng.nextInt(2), 4 + rng.nextInt(2)],
                leafSize: 0.5)
            : clumpLeaves(count, rng);
    for (final p in placements) {
      appendLeaf(b, leafMesh, p);
      // Tinte por hoja: al azar en todo el rango, y las de arriba de la
      // mata (más altas) hacia el lima; en la roseta, los anillos de
      // adentro (más parados).
      final s = (rosettes
              ? 0.1 + 0.25 * rng.nextDouble() + 0.9 * p.axis.y
              : 0.15 + 0.6 * rng.nextDouble() + 1.4 * p.base.y)
          .clamp(0.0, 1.0);
      final tint = blueGreen + (lime - blueGreen) * s;
      for (var k = 0; k < leafMesh.vertexCount; k++) {
        // El borde de la hoja, más claro que el centro.
        tints.add(tint * (0.92 + 0.3 * edge[k] * edge[k]));
      }
    }
    final m = b.build();
    // Proyección: x, z → pantalla; y (hacia quien mira) → profundidad.
    final n = m.vertexCount;
    final sx = Float64List(n), sy = Float64List(n), sz = Float64List(n);
    final col = List<Vector3>.filled(n, Vector3.zero());
    var lo = double.infinity, hi = -double.infinity;
    for (var i = 0; i < n; i++) {
      final p = tilt * m.position(i);
      sx[i] = p.x;
      sy[i] = p.z;
      sz[i] = p.y;
      lo = math.min(lo, p.y);
      hi = math.max(hi, p.y);
    }
    for (var i = 0; i < n; i++) {
      final nn = tilt * m.normal(i);
      if (nn.y < 0) nn.negate(); // dos caras: se ve la de arriba
      final lambert = math.max(0.0, nn.dot(light));
      final ao = 0.62 + 0.38 * ((sz[i] - lo) / (hi - lo + 1e-9));
      // Contraste fuerte: el pliegue parte cada hoja en clara y oscura.
      final k = (0.3 + 0.95 * lambert * lambert + 0.1 * lambert) * ao;
      col[i] = tints[i] * k;
    }
    // Encuadre: la mata ocupa la casilla con un margen.
    var minX = double.infinity, maxX = -double.infinity;
    var minY = double.infinity, maxY = -double.infinity;
    for (var i = 0; i < n; i++) {
      minX = math.min(minX, sx[i]);
      maxX = math.max(maxX, sx[i]);
      minY = math.min(minY, sy[i]);
      maxY = math.max(maxY, sy[i]);
    }
    // Margen 1,18: el hexágono que abraza la mata sobresale hasta 1/cos 30°
    // (15 %) del círculo; con 1,06 (bastaba para el octágono) asomaba de
    // la casilla y leía la vecina.
    final span = math.max(maxX - minX, maxY - minY) * (single ? 1.06 : 1.18);
    final cx = (minX + maxX) / 2, cy = (minY + maxY) / 2;
    double px(double x) => ((x - cx) / span + 0.5) * big;
    double py(double y) => ((y - cy) / span + 0.5) * big;
    final zbuf = Float64List(big * big)..fillRange(0, big * big, -double.infinity);
    final cbuf = List<Vector3?>.filled(big * big, null);
    // Qué hoja cubre cada punto (para la distancia al borde de cada una).
    final lbuf = Int32List(big * big)..fillRange(0, big * big, -1);
    final perLeaf = leafMesh.triangleCount * 3;
    final idx = m.indices;
    for (var t = 0; t < idx.length; t += 3) {
      final a = idx[t], bb = idx[t + 1], c = idx[t + 2];
      final x0 = px(sx[a]), y0 = py(sy[a]), x1 = px(sx[bb]), y1 = py(sy[bb]);
      final x2 = px(sx[c]), y2 = py(sy[c]);
      final area = (x1 - x0) * (y2 - y0) - (x2 - x0) * (y1 - y0);
      if (area.abs() < 1e-9) continue;
      final ix0 = math.max(0, math.min(x0, math.min(x1, x2)).floor());
      final ix1 = math.min(big - 1, math.max(x0, math.max(x1, x2)).ceil());
      final iy0 = math.max(0, math.min(y0, math.min(y1, y2)).floor());
      final iy1 = math.min(big - 1, math.max(y0, math.max(y1, y2)).ceil());
      for (var y = iy0; y <= iy1; y++) {
        for (var x = ix0; x <= ix1; x++) {
          final qx = x + 0.5, qy = y + 0.5;
          final w0 = ((x1 - qx) * (y2 - qy) - (x2 - qx) * (y1 - qy)) / area;
          final w1 = ((x2 - qx) * (y0 - qy) - (x0 - qx) * (y2 - qy)) / area;
          final w2 = 1 - w0 - w1;
          if (w0 < 0 || w1 < 0 || w2 < 0) continue;
          final z = w0 * sz[a] + w1 * sz[bb] + w2 * sz[c];
          final o = y * big + x;
          if (z <= zbuf[o]) continue;
          zbuf[o] = z;
          cbuf[o] = col[a] * w0 + col[bb] * w1 + col[c] * w2;
          lbuf[o] = single ? 0 : t ~/ perLeaf;
        }
      }
    }
    // Sombra de contacto: si lo que hay hacia la luz (en pantalla) está
    // bastante más arriba, este punto queda a la sombra de esa hoja.
    final lx = (-light.x * big * 0.035).round(), ly = (-light.z * big * 0.035).round();
    final shaded = List<bool>.filled(big * big, false);
    for (var y = 0; y < big; y++) {
      for (var x = 0; x < big; x++) {
        final o = y * big + x;
        if (cbuf[o] == null) continue;
        final xx = x - lx, yy = y - ly;
        if (xx < 0 || yy < 0 || xx >= big || yy >= big) continue;
        if (zbuf[yy * big + xx] > zbuf[o] + 0.04) shaded[o] = true;
      }
    }
    for (var o = 0; o < big * big; o++) {
      if (shaded[o]) cbuf[o] = cbuf[o]! * 0.68;
    }
    // Bajar a la casilla: color promedio de lo cubierto; qué hoja (la de
    // la mayoría de las muestras); cubierta si la mayoría tiene hoja.
    final tx = v % tiles, ty = v ~/ tiles;
    final pts = <Vector2>[];
    final leafOf = Int32List(cell * cell)..fillRange(0, cell * cell, -1);
    for (var y = 0; y < cell; y++) {
      for (var x = 0; x < cell; x++) {
        var r = 0.0, g = 0.0, bl = 0.0;
        var hits = 0;
        for (var dy = 0; dy < ss; dy++) {
          for (var dx = 0; dx < ss; dx++) {
            final c = cbuf[(y * ss + dy) * big + x * ss + dx];
            if (c == null) continue;
            leafOf[y * cell + x] = lbuf[(y * ss + dy) * big + x * ss + dx];
            r += c.x;
            g += c.y;
            bl += c.z;
            hits++;
          }
        }
        final o = ((ty * cell + y) * size + tx * cell + x) * 4;
        if (hits == 0) continue;
        rgba[o] = (r / hits * 255).round().clamp(0, 255);
        rgba[o + 1] = (g / hits * 255).round().clamp(0, 255);
        rgba[o + 2] = (bl / hits * 255).round().clamp(0, 255);
        if (hits * 2 >= ss * ss) {
          pts.add(Vector2((x + 0.5) / cell, (y + 0.5) / cell));
        } else {
          leafOf[y * cell + x] = -1;
        }
      }
    }
    // Alfa = distancia al borde de CADA hoja (SDF chico, §26.5): 0,5 en
    // el borde, sube hacia el centro de la hoja (1 a [sdfInside] píxeles)
    // y baja afuera (0 a [sdfOutside]). Un borde con otra hoja también es
    // borde: al subir el umbral (plano de canto) cada hoja se achica desde
    // su contorno hasta desaparecer, sin tramas.
    final din = _chamfer(cell, (i) {
      final id = leafOf[i];
      if (id < 0) return true;
      final x = i % cell, y = i ~/ cell;
      for (final (dx, dy) in const [(1, 0), (-1, 0), (0, 1), (0, -1)]) {
        final xx = x + dx, yy = y + dy;
        if (xx < 0 || yy < 0 || xx >= cell || yy >= cell) return true;
        if (leafOf[yy * cell + xx] != id) return true;
      }
      return false;
    });
    final dout = _chamfer(cell, (i) => leafOf[i] >= 0);
    for (var i = 0; i < cell * cell; i++) {
      final x = i % cell, y = i ~/ cell;
      final o = ((ty * cell + y) * size + tx * cell + x) * 4;
      final a = leafOf[i] >= 0
          ? 0.5 + 0.5 * math.min(1.0, (din[i] + 0.5) / sdfInside)
          : 0.5 - 0.5 * math.min(1.0, dout[i] / sdfOutside);
      rgba[o + 3] = (a * 255).round().clamp(0, 255);
    }
    if (single) {
      // Hexágono ajustado a la hoja (§3.9), con el borde del SDF de
      // afuera: pinta ~30 % menos hueco que el rectángulo (4 triángulos
      // en vez de 2; manda el sobredibujo).
      outlines.add(enclosingPolygon(pts, outlineSides, pad: (sdfOutside + 1) / cell));
    } else {
      outlines.add(enclosingPolygon(pts, outlineSides, pad: 1.5 / cell));
    }
  }
  final frames = [
    for (var i = 0; i < fronds; i++)
      // Fronda de cuchillas del pino WW (§3.15 de vegetacion_matematica.md),
      // con `ALAS_PINO_WW=1`; si no, la de agujas del pino del juego (§3.11).
      wwPineInGame
          ? bakeWwFrondTile(rgba, size, tiles, clumps + leaves + i, seed * 389 + i * 17)
          : _bakeFrondTile(rgba, size, tiles, clumps + leaves + i, seed * 389 + i * 17),
  ];
  return ClumpAtlas(size, tiles, rgba, outlines,
      clumpVariants: clumps, leafVariants: leaves, frondFrames: frames);
}

/// Una fronda de pino (§3.11) vista de arriba, plana (sin caída ni «V»:
/// las pone la tarjeta), en la casilla [v]. Su color es el de sus agujas
/// (la placa clara arriba) con un relieve suave: con la luz fuerte las
/// ramillas se marcaban como costillas. El alfa es el SDF del contorno
/// entero (el de la hoja suelta): de canto se achica desde los dientes.
FrondFrame _bakeFrondTile(
    Uint8List rgba, int size, int tiles, int v, int seed) {
  final rng = math.Random(seed);
  final m = buildFrond(
      FrondParams(droop: 0, fold: 0, underColor: Vector3(0.2, 0.44, 0.28),
          sideTwigs: 9 + rng.nextInt(3),
          needleLength: 0.11 + 0.02 * rng.nextDouble(),
          sideShare: 0.66 + 0.08 * rng.nextDouble()),
      seed: seed);
  final cell = size ~/ tiles;
  const ss = 2;
  final big = cell * ss;
  final n = m.vertexCount;
  var minX = double.infinity, maxX = -double.infinity;
  var minZ = double.infinity, maxZ = -double.infinity;
  for (var i = 0; i < n; i++) {
    final p = m.position(i);
    minX = math.min(minX, p.x);
    maxX = math.max(maxX, p.x);
    minZ = math.min(minZ, p.z);
    maxZ = math.max(maxZ, p.z);
  }
  // Margen para el SDF de afuera.
  final span = math.max(maxX - minX, maxZ - minZ) * 1.06;
  final cx = (minX + maxX) / 2, cz = (minZ + maxZ) / 2;
  final light = Vector3(-0.45, 0.8, 0.4)..normalize();
  final sx = Float64List(n), sy = Float64List(n), sz = Float64List(n);
  final col = List<Vector3>.filled(n, Vector3.zero());
  for (var i = 0; i < n; i++) {
    final p = m.position(i);
    sx[i] = ((p.x - cx) / span + 0.5) * big;
    sy[i] = ((p.z - cz) / span + 0.5) * big;
    sz[i] = p.y;
    final nn = m.normal(i);
    if (nn.y < 0) nn.negate();
    final c = m.colors;
    // Algo más hondo y frío que la fronda suelta: en el árbol entero el
    // lima la volvía amarilla (la referencia es verde hondo con las
    // puntas claras).
    col[i] = Vector3(c[i * 4] * 0.82, c[i * 4 + 1] * 0.9, c[i * 4 + 2]) *
        (0.66 + 0.26 * math.max(0.0, nn.dot(light)));
  }
  final zbuf = Float64List(big * big)..fillRange(0, big * big, -double.infinity);
  final cbuf = List<Vector3?>.filled(big * big, null);
  final idx = m.indices;
  for (var t = 0; t < idx.length; t += 3) {
    final a = idx[t], bb = idx[t + 1], c = idx[t + 2];
    final x0 = sx[a], y0 = sy[a], x1 = sx[bb], y1 = sy[bb], x2 = sx[c], y2 = sy[c];
    final area = (x1 - x0) * (y2 - y0) - (x2 - x0) * (y1 - y0);
    if (area.abs() < 1e-9) continue;
    final ix0 = math.max(0, math.min(x0, math.min(x1, x2)).floor());
    final ix1 = math.min(big - 1, math.max(x0, math.max(x1, x2)).ceil());
    final iy0 = math.max(0, math.min(y0, math.min(y1, y2)).floor());
    final iy1 = math.min(big - 1, math.max(y0, math.max(y1, y2)).ceil());
    for (var y = iy0; y <= iy1; y++) {
      for (var x = ix0; x <= ix1; x++) {
        final qx = x + 0.5, qy = y + 0.5;
        final w0 = ((x1 - qx) * (y2 - qy) - (x2 - qx) * (y1 - qy)) / area;
        final w1 = ((x2 - qx) * (y0 - qy) - (x0 - qx) * (y2 - qy)) / area;
        final w2 = 1 - w0 - w1;
        if (w0 < 0 || w1 < 0 || w2 < 0) continue;
        final z = w0 * sz[a] + w1 * sz[bb] + w2 * sz[c];
        final o = y * big + x;
        if (z <= zbuf[o]) continue;
        zbuf[o] = z;
        cbuf[o] = col[a] * w0 + col[bb] * w1 + col[c] * w2;
      }
    }
  }
  final tx = v % tiles, ty = v ~/ tiles;
  final cover = List<bool>.filled(cell * cell, false);
  for (var y = 0; y < cell; y++) {
    for (var x = 0; x < cell; x++) {
      var r = 0.0, g = 0.0, bl = 0.0;
      var hits = 0;
      for (var dy = 0; dy < ss; dy++) {
        for (var dx = 0; dx < ss; dx++) {
          final c = cbuf[(y * ss + dy) * big + x * ss + dx];
          if (c == null) continue;
          r += c.x;
          g += c.y;
          bl += c.z;
          hits++;
        }
      }
      if (hits == 0) continue;
      final o = ((ty * cell + y) * size + tx * cell + x) * 4;
      rgba[o] = (r / hits * 255).round().clamp(0, 255);
      rgba[o + 1] = (g / hits * 255).round().clamp(0, 255);
      rgba[o + 2] = (bl / hits * 255).round().clamp(0, 255);
      cover[y * cell + x] = hits * 2 >= ss * ss;
    }
  }
  // El contorno de cada mitad: el polígono de [sides] rectas de apoyo
  // en direcciones parejas de 0° (hacia la punta) a 180° (hacia la
  // base), cerrado por el tallo; cada vértice es el cruce de dos rectas
  // vecinas (abraza siempre, nunca corta la fronda). Más el SDF de afuera.
  double lx(int x) => cx + ((x + 0.5) / cell - 0.5) * span;
  double lz(int y) => cz + ((y + 0.5) / cell - 0.5) * span;
  final pad = (sdfOutside + 1) / cell * span;
  final pos = <Vector2>[], neg = <Vector2>[];
  for (var i = 0; i < cell * cell; i++) {
    if (!cover[i]) continue;
    final x = lx(i % cell), z = lz(i ~/ cell);
    (z >= 0 ? pos : neg).add(Vector2(x, z.abs()));
    // El tallo es de las dos mitades.
    if (z.abs() < span / cell) (z >= 0 ? neg : pos).add(Vector2(x, 0));
  }
  List<({double x, double z})> half(List<Vector2> pts, int sides) {
    final h = [
      for (var k = 0; k < sides; k++)
        () {
          final a = k * math.pi / (sides - 1);
          final u = Vector2(math.cos(a), math.sin(a));
          return pts.map((p) => p.dot(u)).reduce(math.max) + pad;
        }(),
    ];
    final out = <({double x, double z})>[(x: h[0], z: 0)];
    for (var k = 0; k + 1 < sides; k++) {
      final a0 = k * math.pi / (sides - 1), a1 = (k + 1) * math.pi / (sides - 1);
      final c0 = math.cos(a0), s0 = math.sin(a0);
      final c1 = math.cos(a1), s1 = math.sin(a1);
      final det = c0 * s1 - s0 * c1;
      out.add((
        x: (h[k] * s1 - h[k + 1] * s0) / det,
        z: (c0 * h[k + 1] - c1 * h[k]) / det,
      ));
    }
    // La última recta (180°) es x = −h: cierra en el tallo.
    out.add((x: -h[sides - 1], z: 0));
    return out;
  }

  final din = _chamfer(cell, (i) => !cover[i]);
  final dout = _chamfer(cell, (i) => cover[i]);
  // Color de la referencia (revisión del 2026-12-17): verde azulado
  // hondo y frío, y menta solo en el borde de afuera de la placa (los
  // dientes de la mitad de la punta). El relieve de cada aguja queda como
  // un ×0,75–1,15 sobre el tono.
  final teal = Vector3(0.14, 0.34, 0.26), mint = Vector3(0.4, 0.66, 0.46);
  var meanG = 0.0, nG = 0;
  for (var i = 0; i < cell * cell; i++) {
    if (!cover[i]) continue;
    final x = i % cell, y = i ~/ cell;
    meanG += rgba[((ty * cell + y) * size + tx * cell + x) * 4 + 1];
    nG++;
  }
  meanG /= math.max(1, nG);
  for (var i = 0; i < cell * cell; i++) {
    final x = i % cell, y = i ~/ cell;
    final o = ((ty * cell + y) * size + tx * cell + x) * 4;
    if (rgba[o + 1] == 0 && rgba[o] == 0) continue;
    final relief = (rgba[o + 1] / meanG).clamp(0.75, 1.15);
    // Borde ancho y suave (~18 px de la casilla): fino se leía como un
    // trazo de neón.
    final rim = 1 - ((din[i] - 1) / 18).clamp(0.0, 1.0);
    final outward = ((lx(x) - 0.2) / 0.5).clamp(0.0, 1.0);
    final m = rim * rim * outward * 0.7;
    final c = (teal + (mint - teal) * m) * relief;
    rgba[o] = (c.x * 255).round().clamp(0, 255);
    rgba[o + 1] = (c.y * 255).round().clamp(0, 255);
    rgba[o + 2] = (c.z * 255).round().clamp(0, 255);
  }
  for (var i = 0; i < cell * cell; i++) {
    final x = i % cell, y = i ~/ cell;
    final o = ((ty * cell + y) * size + tx * cell + x) * 4;
    final a = cover[i]
        ? 0.5 + 0.5 * math.min(1.0, (din[i] + 0.5) / sdfInside)
        : 0.5 - 0.5 * math.min(1.0, dout[i] / sdfOutside);
    rgba[o + 3] = (a * 255).round().clamp(0, 255);
  }
  return (
    cx: cx,
    cz: cz,
    span: span,
    halves: [half(pos, 4), half(neg, 4)],
    coarseOutline: enclosingPolygon(
        [...pos, for (final q in neg) Vector2(q.x, -q.y)], outlineSides,
        pad: pad),
  );
}

/// Polígono convexo de [sides] lados que encierra todos los [pts]: la
/// intersección de los semiplanos de apoyo en [sides] direcciones
/// parejas (siempre abraza, nunca corta una hoja).
List<Vector2> enclosingPolygon(List<Vector2> pts, int sides, {double pad = 0}) {
  final h = [
    for (var k = 0; k < sides; k++)
      () {
        final a = k * 2 * math.pi / sides;
        final u = Vector2(math.cos(a), math.sin(a));
        return pts.map((p) => p.dot(u)).reduce(math.max) + pad;
      }(),
  ];
  return [
    for (var k = 0; k < sides; k++)
      () {
        // Cruce de las rectas k y k+1: u_k·p = h_k.
        final a0 = k * 2 * math.pi / sides, a1 = (k + 1) * 2 * math.pi / sides;
        final c0 = math.cos(a0), s0 = math.sin(a0);
        final c1 = math.cos(a1), s1 = math.sin(a1);
        final det = c0 * s1 - s0 * c1;
        final h0 = h[k], h1 = h[(k + 1) % sides];
        return Vector2((h0 * s1 - h1 * s0) / det, (c0 * h1 - c1 * h0) / det);
      }(),
  ];
}
