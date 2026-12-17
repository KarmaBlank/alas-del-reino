import 'dart:io' show Platform;
import 'dart:math' as math;
import 'dart:typed_data';

import 'package:vector_math/vector_math.dart';

import 'leaf_atlas.dart';
import 'mesh_arrays.dart';

/// Vegetación estilo «Wind Waker HD» (`vegetacion_matematica.md` §3.15):
/// hojas en forma de cuchilla, sin pintar, por SDF analítico, con tonos
/// toon de corte duro. Todo sale de la fórmula. Las frondas del pino van
/// en las casillas de fronda del atlas del roble ([bakeWwFrondTile]).

/// El pino del juego es el de frondas §3.11 (elegido por el dueño el
/// 2026-12-17); el WW (§3.15) queda tras `ALAS_PINO_WW=1`.
final bool wwPineInGame = Platform.environment['ALAS_PINO_WW'] == '1';

/// Tonos de la cuchilla (sRGB: el shader los pasa a lineal al cuadrado).
/// Claro del lado del sol del nervio, medio del otro, y una sombra fría
/// (casi azul) que cada cuchilla tira sobre las de atrás.
final wwLit = Vector3(0.62, 0.8, 0.34),
    wwMid = Vector3(0.33, 0.56, 0.26),
    wwShadow = Vector3(0.11, 0.25, 0.28);

/// Una cuchilla en el plano de la casilla (píxeles): base [b], ángulo
/// [angle], largo [length], medio ancho máximo [width] y curva [bend]
/// (cuánto se desvía la punta hacia un costado, en fracción del largo).
typedef WwBlade = ({
  Vector2 b,
  double angle,
  double length,
  double width,
  double bend,
});

/// Distancia con signo (píxeles, negativa adentro) del punto [p] a la
/// cuchilla [k], y de qué lado del nervio cae (+1 / −1). El ancho sube
/// rápido desde la base (raíz) y baja lineal a la punta.
(double, double) wwBladeSdf(WwBlade k, double px, double py) {
  final c = math.cos(k.angle), s = math.sin(k.angle);
  final dx = px - k.b.x, dy = py - k.b.y;
  final a = dx * c + dy * s;
  final t = a / k.length;
  // El nervio se curva: x = bend · t² · largo a un costado.
  final across = -dx * s + dy * c - k.bend * t * t * k.length;
  final tc = t.clamp(0.0, 1.0);
  final shape = tc < 0.22
      ? 0.4 + 0.6 * math.sqrt(tc / 0.22)
      : math.pow((1 - tc) / 0.78, 0.85).toDouble();
  final h = k.width * shape;
  var d = across.abs() - h;
  d = math.max(d, -a);
  d = math.max(d, a - k.length);
  return (d, across >= 0 ? 1.0 : -1.0);
}

/// Pinta las cuchillas [blades] (en orden: las últimas encima) en la
/// casilla de lado [cell] que empieza en ([ox], [oy]) del atlas [rgba] de
/// lado [size]. Cada cuchilla tira primero su sombra fría corrida
/// [shadowOffset] píxeles. El alfa es el SDF (0,5 en el borde). [light]
/// es la dirección del sol en el plano de la casilla: el lado del nervio
/// que mira hacia ella va claro; el otro, medio. Devuelve los píxeles
/// adentro (para el contorno), en UV de la casilla.
List<Vector2> paintWwBlades(Uint8List rgba, int size, int ox, int oy,
    int cell, List<WwBlade> blades,
    {Vector2? light, Vector2? shadowOffset, double tone = 1}) {
  final l = (light ?? Vector2(-0.55, -0.83))..normalize();
  final so = shadowOffset ?? Vector2(cell * 0.012, cell * 0.018);
  final inside = <Vector2>[];
  for (var y = 0; y < cell; y++) {
    for (var x = 0; x < cell; x++) {
      final px = x + 0.5, py = y + 0.5;
      var best = double.infinity;
      Vector3? col;
      for (final k in blades) {
        // La sombra que esta cuchilla tira sobre lo de atrás.
        final (ds, _) = wwBladeSdf(k, px - so.x, py - so.y);
        if (ds < 0.5) col = wwShadow;
        best = math.min(best, ds);
        final (d, side) = wwBladeSdf(k, px, py);
        if (d < 0.5) {
          // El lado del nervio que mira al sol: la normal de ese costado.
          final n = Vector2(-math.sin(k.angle), math.cos(k.angle)) * side;
          col = n.dot(l) > 0 ? wwLit : wwMid;
        }
        best = math.min(best, d);
      }
      // Afuera: un tono medio (el mipmap no oscurece el borde).
      col ??= wwMid;
      final a = best < 0
          ? 0.5 + 0.5 * math.min(1.0, (-best + 0.5) / sdfInside)
          : 0.5 - 0.5 * math.min(1.0, best / sdfOutside);
      if (best < 0) inside.add(Vector2(px / cell, py / cell));
      final i = ((oy + y) * size + ox + x) * 4;
      rgba[i] = (col.x * tone * 255).round().clamp(0, 255);
      rgba[i + 1] = (col.y * tone * 255).round().clamp(0, 255);
      rgba[i + 2] = (col.z * tone * 255).round().clamp(0, 255);
      rgba[i + 3] = (a.clamp(0.0, 1.0) * 255).round();
    }
  }
  return inside;
}

/// Abanico radial de cuchillas visto de arriba (casilla de mata): tres
/// anillos (9–10, 6–7 y 4), cada uno más corto y girado; los de afuera
/// se pintan primero (quedan abajo, con la sombra de los de adentro).
List<WwBlade> wwClumpBlades(int cell, math.Random rng) {
  final c = Vector2(cell / 2, cell / 2);
  final out = <WwBlade>[];
  final rings = [
    (n: 9 + rng.nextInt(2), len: 0.44, w: 0.075),
    (n: 6 + rng.nextInt(2), len: 0.33, w: 0.07),
    (n: 4, len: 0.2, w: 0.06),
  ];
  var turn = rng.nextDouble() * 2 * math.pi;
  for (final r in rings) {
    for (var i = 0; i < r.n; i++) {
      final ang = turn + 2 * math.pi * i / r.n + (rng.nextDouble() - 0.5) * 0.25;
      final len = r.len * cell * (0.88 + 0.2 * rng.nextDouble());
      out.add((
        b: c + Vector2(math.cos(ang), math.sin(ang)) * (cell * 0.03),
        angle: ang,
        length: len,
        width: r.w * cell,
        bend: (rng.nextDouble() - 0.5) * 0.3,
      ));
    }
    turn += 2.39996; // ángulo áureo
  }
  return out;
}

/// Rama de cuchillas (casilla de fronda): tallo a lo largo de x, de
/// 0,05 a 0,95 de la casilla, en v = 0,5; pares de cuchillas que salen a
/// 55° → 30° hacia la punta, más cortas cuanto más afuera, y una cuchilla
/// en la punta. De la base a la punta: las de la punta quedan encima.
List<WwBlade> wwFrondBlades(int cell, math.Random rng) {
  final out = <WwBlade>[];
  // Dos capas, todas barridas hacia la punta (nada sale para atrás ni de
  // costado): abajo las largas; encima, más cortas y cerradas (llenan el
  // medio y dan la sombra entre capas).
  for (final layer in [(n: 8, len: 0.44, spread: 38.0, x0: 0.04),
                       (n: 6, len: 0.32, spread: 20.0, x0: 0.12)]) {
    for (var i = 0; i < layer.n; i++) {
      final f = i / layer.n;
      final x = (layer.x0 + 0.7 * f) * cell;
      final len = layer.len * (1 - 0.45 * f) * cell *
          (0.95 + 0.1 * rng.nextDouble());
      final spread = layer.spread * (1 - 0.35 * f) * math.pi / 180;
      for (final side in [1.0, -1.0]) {
        out.add((
          b: Vector2(x, cell * 0.5),
          angle: side * (spread + (rng.nextDouble() - 0.5) * 0.06),
          length: len,
          width: len * 0.2,
          // Curva hacia el tallo: la punta sigue la rama.
          bend: -side * 0.1,
        ));
      }
    }
  }
  out.add((
    b: Vector2(0.7 * cell, cell * 0.5),
    angle: 0,
    length: 0.27 * cell,
    width: 0.055 * cell,
    bend: 0,
  ));
  return out;
}

/// Pinta la fronda de cuchillas [variant] en la casilla [tile] del atlas
/// [rgba] (lado [size], [tiles] por lado) y devuelve su marco: x a lo
/// largo del tallo (0..1 de la casilla), z de costado (−½..½); el
/// contorno (8 lados) recorta la tarjeta.
FrondFrame bakeWwFrondTile(
    Uint8List rgba, int size, int tiles, int tile, int seed) {
  final cell = size ~/ tiles;
  final pts = paintWwBlades(rgba, size, (tile % tiles) * cell,
      (tile ~/ tiles) * cell, cell, wwFrondBlades(cell, math.Random(seed)),
      // Visto de arriba, el sol viene de la punta y del costado.
      light: Vector2(0.6, -0.8));
  final hull = enclosingPolygon(
      [for (final p in pts) Vector2(p.x, p.y - 0.5)], 8,
      pad: (sdfOutside + 1) / cell);
  return (cx: 0.5, cz: 0.0, span: 1.0, halves: const [], coarseOutline: hull);
}

/// Pino WW (§3.15): [tiers] pisos de faldas caídas, cada una de frondas de
/// cuchillas (las de fronda de [atlas]) que salen del tronco y caen hacia
/// afuera y abajo; la cara de abajo, en sombra fría. Tronco: cono de 6
/// caras, castaño. El LOD1 lleva la mitad de frondas, más anchas.
({MeshArrays lod0, MeshArrays lod1}) buildWwPine(int seed, ClumpAtlas atlas,
    {required double height,
    ({MeshArrays lod0, MeshArrays lod1})? trunk,
    int tiers = 7, int frondsBase = 8, double frondWidth = 1.25}) {
  MeshArrays build(bool coarse) {
    final rng = math.Random(seed * 977 + (coarse ? 1 : 0));
    final b = MeshBuilder();
    final up = Vector3(0, 1, 0);
    // El tronco con sus raíces (el del pino de §3.11: la tala lo corta);
    // sin él, un cono de 6 caras.
    final t = trunk == null ? null : (coarse ? trunk.lod1 : trunk.lod0);
    if (t != null) {
      _append(b, t);
    } else {
      _cone(b, Vector3.zero(), 0.06 * height, 0.95 * height, 6,
          Vector3(0.5, 0.33, 0.2));
    }
    var turn = rng.nextDouble() * 2 * math.pi;
    for (var i = 0; i < tiers; i++) {
      final f = i / (tiers - 1);
      final y = height * (0.4 + 0.5 * math.pow(f, 1.2));
      final r = height * (0.33 * math.pow(1 - f * 0.85, 0.9) + 0.07);
      var k = (frondsBase - 3 * f).round();
      if (coarse) k = (k / 2).ceil();
      for (var j = 0; j < k; j++) {
        // Repartidas parejo (casi sin azar): la falda se lee ordenada.
        final a = turn + 2 * math.pi * j / k + (rng.nextDouble() - 0.5) * 0.1;
        final dir = Vector3(math.cos(a), 0, math.sin(a));
        final len = r * (0.96 + 0.08 * rng.nextDouble()) * (coarse ? 1.1 : 1);
        // Las de arriba caen más (cono empinado): de canto se recortan,
        // así que ninguna queda horizontal a la altura de la cámara.
        final droop = 1 + 0.9 * math.pow(f, 1.5);
        final tone = 0.8 + 0.2 * f + 0.06 * rng.nextDouble();
        _frondCard(b, atlas, Vector3(0, y, 0) + dir * (0.02 * height), dir,
            up, len, len * frondWidth * (coarse ? 1.7 / 1.4 : 1), droop,
            rng.nextInt(atlas.frondVariants), tone);
      }
      turn += 2.39996;
    }
    // La punta: un cono chico y cerrado de frondas caídas.
    final tipN = coarse ? 3 : 4;
    for (var j = 0; j < tipN; j++) {
      final a = turn + 2 * math.pi * j / tipN;
      final dir = Vector3(math.cos(a), 0, math.sin(a));
      _frondCard(b, atlas, Vector3(0, height, 0), dir, up, 0.1 * height,
          0.13 * height, 2.4, rng.nextInt(atlas.frondVariants), 1.05);
    }
    return b.build();
  }

  return (lod0: build(false), lod1: build(true));
}

/// Copa del roble WW (§3.15): en cada masa (centro, radio y hacia dónde
/// mira), un «pino redondo» en el lenguaje del pino WW. Son 3 pisos de
/// frondas de cuchillas que salen del eje de la masa y caen hacia afuera
/// (7, 6 y 4; radio 1,05, 0,9 y 0,6 del de la masa), más una tapa de 3
/// muy caídas. Cada piso se corre 0,12·R hacia afuera de la masa: el
/// lóbulo se lee. [wood]: la madera del roble (LOD0 y LOD1). El LOD1
/// lleva la mitad de frondas, más anchas (como el pino).
({MeshArrays lod0, MeshArrays lod1}) buildWwOakCrown(int seed, ClumpAtlas atlas,
    {required List<({Vector3 center, double radius, Vector3 out})> masses,
    required ({MeshArrays lod0, MeshArrays lod1}) wood,
    double frondWidth = 1.3, double massScale = 1.15, double lift = 0.25,
    int coarseLobes = 99}) {
  MeshArrays build(bool coarse) {
    final rng = math.Random(seed * 977 + (coarse ? 1 : 0));
    final b = MeshBuilder();
    final up = Vector3(0, 1, 0);
    _append(b, coarse ? wood.lod1 : wood.lod0);
    // Pisos del lóbulo (altura en R desde el centro, radio, frondas,
    // caída): el de abajo casi plano y ancho (el borde de la copa), el del
    // medio, el más ancho; arriba, más cortos y caídos (la coronilla).
    final tiers = coarse
        ? const [
            (y: -0.15, r: 1.15, n: 4, droop: 0.8),
            (y: 0.4, r: 0.8, n: 2, droop: 1.6),
          ]
        : const [
            (y: -0.3, r: 1.1, n: 8, droop: 0.55),
            (y: 0.05, r: 1.15, n: 8, droop: 0.85),
            (y: 0.38, r: 0.8, n: 6, droop: 1.3),
          ];
    for (final m in coarse && coarseLobes < masses.length
        ? mergeMasses(masses, coarseLobes)
        : masses) {
      final r0 = m.radius * massScale;
      final lean = Vector3(m.out.x, 0, m.out.z);
      if (lean.length2 > 1e-8) lean.normalize();
      // El lóbulo, algo arriba y afuera de su masa: tapa las puntas de
      // las ramas (que no asome madera pelada sobre la copa).
      final c = m.center + up * (lift * r0) + lean * (0.1 * r0);
      var turn = rng.nextDouble() * 2 * math.pi;
      for (final (i, t) in tiers.indexed) {
        final f = tiers.length == 1 ? 0.5 : i / (tiers.length - 1);
        for (var j = 0; j < t.n; j++) {
          final a = turn + 2 * math.pi * j / t.n + (rng.nextDouble() - 0.5) * 0.15;
          final dir = Vector3(math.cos(a), 0, math.sin(a));
          final len = r0 * t.r * (0.94 + 0.12 * rng.nextDouble());
          final tone = 0.82 + 0.18 * f + 0.06 * rng.nextDouble();
          _frondCard(b, atlas, c + up * (t.y * r0) + dir * (0.05 * r0), dir, up,
              len, len * frondWidth * (coarse ? 1.35 : 1), t.droop,
              rng.nextInt(atlas.frondVariants), tone);
        }
        turn += 2.39996;
      }
      // La tapa: frondas cortas muy caídas, cierran la coronilla.
      final capN = coarse ? 0 : 4;
      final cap = c + up * ((coarse ? 0.45 : 0.62) * r0);
      for (var j = 0; j < capN; j++) {
        final a = turn + 2 * math.pi * j / capN;
        final dir = Vector3(math.cos(a), 0, math.sin(a));
        _frondCard(b, atlas, cap, dir, up, 0.5 * r0, 0.6 * r0, 2.0,
            rng.nextInt(atlas.frondVariants), 1.05);
      }
    }
    return b.build();
  }

  return (lod0: build(false), lod1: build(true));
}

/// Copa del roble WW en cúpulas (§3.15, segunda versión, 2026-12-17): el
/// roble de WW es una copa ancha y redonda de pocas nubes gordas,
/// apretadas, con el borde en dientes y la panza oscura y fresca.
/// - **Lóbulos:** las masas juntadas a [lobes] ([mergeMasses]), [grow]
///   veces más grandes (se pisan: sin cielo en el medio).
/// - **Cada lóbulo:** un núcleo oscuro (octaedro partido una vez, 32
///   triángulos, abajo achatado). Encima, frondas cortas de cuchillas
///   como tejas. Salen de puntos de Fibonacci de la cúpula (no de la
///   panza), echadas sobre ella, con la punta hacia abajo por la
///   superficie: el borde queda en dientes y la luz sigue la normal de la
///   cúpula.
/// - **Madera:** la del roble, menos lo que queda adentro de las cúpulas.
///   Se ve el tronco y alguna rama que asoma.
/// - **LOD1:** las mismas cúpulas (núcleo sin partir) con 9 tejas más
///   grandes.
({MeshArrays lod0, MeshArrays lod1}) buildWwOakDomes(int seed, ClumpAtlas atlas,
    {required List<({Vector3 center, double radius, Vector3 out})> masses,
    required ({MeshArrays lod0, MeshArrays lod1}) wood,
    int lobes = 4, double grow = 1.3, int tiles = 66, int tiles1 = 13}) {
  final up = Vector3(0, 1, 0);
  final domes = [
    for (final m in mergeMasses(masses, lobes))
      (
        center: m.center + up * (0.12 * m.radius * grow),
        radius: m.radius * grow,
      ),
  ];
  MeshArrays build(bool coarse) {
    final rng = math.Random(seed * 977 + (coarse ? 1 : 0));
    final b = MeshBuilder();
    _appendOutside(b, coarse ? wood.lod1 : wood.lod0, domes);
    final n = coarse ? tiles1 : tiles;
    for (final d in domes) {
      final r = d.radius;
      // La panza: oscura y fría; arriba, algo más clara (se ve entre tejas).
      _domeCore(b, d.center, r * 0.85, 1);
      final spin = rng.nextDouble() * 2 * math.pi;
      for (var i = 0; i < n; i++) {
        // Fibonacci en la parte de arriba (y de −0,2 a 1): la panza queda
        // a la vista, en la banda fría.
        final fy = 1 - (i + 0.5) / n * 1.2;
        final ring = math.sqrt(math.max(0, 1 - fy * fy));
        final a = spin + i * 2.39996;
        final nrm = Vector3(ring * math.cos(a), fy, ring * math.sin(a));
        // La punta hacia abajo por la cúpula (cerca de la coronilla, hacia
        // afuera del eje con un giro al azar).
        var dir = -up + nrm * nrm.y;
        if (dir.length2 < 0.04) dir = Vector3(math.cos(a), 0, math.sin(a));
        dir.normalize();
        final twist = (rng.nextDouble() - 0.5) * 0.7;
        final side = nrm.cross(dir)..normalize();
        dir = (dir * math.cos(twist) + side * math.sin(twist))..normalize();
        // Casi echada sobre la cúpula (~12° hacia afuera): la masa se lee
        // como hojas y el borde sale en dientes.
        final out = (dir * 0.99 + nrm * 0.12)..normalize();
        final face = (nrm - out * nrm.dot(out))..normalize();
        final len = r * (coarse ? 0.55 : 0.36) * (0.9 + 0.2 * rng.nextDouble());
        final at = d.center + nrm * (r * 0.88) - out * (0.25 * len);
        // Más claras arriba (al sol) y frías hacia la panza.
        final tone = 0.78 + 0.3 * (fy * 0.5 + 0.5) + 0.05 * rng.nextDouble();
        _frondCard(b, atlas, at, out, face, len, len * 1.35, 0.15, oneSided: true,
            rng.nextInt(atlas.frondVariants), tone);
      }
    }
    return b.build();
  }

  return (lod0: build(false), lod1: build(true));
}

/// Copia de [m] sin los triángulos que quedan enteros dentro de alguna
/// cúpula (95 % del radio): la madera escondida no se paga.
void _appendOutside(MeshBuilder b, MeshArrays m,
    List<({Vector3 center, double radius})> domes) {
  bool inside(Vector3 p) {
    for (final d in domes) {
      if (p.distanceTo(d.center) < d.radius * 0.95) return true;
    }
    return false;
  }

  final map = <int, int>{};
  int at(int i) => map.putIfAbsent(
      i,
      () => b.vertex(m.position(i), Vector3(m.normals[i * 3],
              m.normals[i * 3 + 1], m.normals[i * 3 + 2]),
          Vector3(m.colors[i * 4], m.colors[i * 4 + 1], m.colors[i * 4 + 2]),
          m.colors[i * 4 + 3],
          u: m.uvs[i * 2], v: m.uvs[i * 2 + 1]));
  for (var k = 0; k < m.indices.length; k += 3) {
    final a = m.indices[k], c = m.indices[k + 1], d = m.indices[k + 2];
    if (inside(m.position(a)) && inside(m.position(c)) && inside(m.position(d))) {
      continue;
    }
    b.triangle(at(a), at(c), at(d));
  }
}

/// El núcleo de una cúpula, que es la masa de hojas (en WW la nube es
/// sólida, con el borde en dientes): icosaedro partido [levels] veces y
/// llevado a la esfera (20·4^levels triángulos: 80 en el LOD0, 20 en el
/// LOD1), con la panza achatada. Las 3 bandas toon duras del pino, por
/// cara y sin degradé: lima al sol arriba, verde al medio y la panza fría
/// casi azul.
void _domeCore(MeshBuilder b, Vector3 c, double r, int levels) {
  final g = (1 + math.sqrt(5)) / 2;
  final v = [
    for (final (x, y, z) in [
      (-1.0, g, 0.0), (1.0, g, 0.0), (-1.0, -g, 0.0), (1.0, -g, 0.0),
      (0.0, -1.0, g), (0.0, 1.0, g), (0.0, -1.0, -g), (0.0, 1.0, -g),
      (g, 0.0, -1.0), (g, 0.0, 1.0), (-g, 0.0, -1.0), (-g, 0.0, 1.0),
    ])
      Vector3(x, y, z).normalized(),
  ];
  const f = [
    [0, 11, 5], [0, 5, 1], [0, 1, 7], [0, 7, 10], [0, 10, 11],
    [1, 5, 9], [5, 11, 4], [11, 10, 2], [10, 7, 6], [7, 1, 8],
    [3, 9, 4], [3, 4, 2], [3, 2, 6], [3, 6, 8], [3, 8, 9],
    [4, 9, 5], [2, 4, 11], [6, 2, 10], [8, 6, 7], [9, 8, 1],
  ];
  var tris = [for (final q in f) (v[q[0]], v[q[1]], v[q[2]])];
  for (var l = 0; l < levels; l++) {
    tris = [
      for (final (a, bb, cc) in tris)
        ...() {
          final ab = (a + bb).normalized(), bc = (bb + cc).normalized(),
              ca = (cc + a).normalized();
          return [(a, ab, ca), (ab, bb, bc), (ca, bc, cc), (ab, bc, ca)];
        }(),
    ];
  }
  final cool = Vector3(0.2, 0.3, 0.44);
  Vector3 at(Vector3 n) =>
      c + Vector3(n.x * r, n.y * r * (n.y < 0 ? 0.6 : 1), n.z * r);
  for (final (a, bb, cc) in tris) {
    final y = (a.y + bb.y + cc.y) / 3;
    final color = y > 0.3 ? wwLit * 0.95 : (y > -0.3 ? wwMid : cool);
    // Color de banda por cara (borde duro) y normal suave por vértice: la
    // cúpula se ve redonda, sin facetas de gema.
    b.triangle(b.vertex(at(a), a, color, SurfaceMark.plain),
        b.vertex(at(bb), bb, color, SurfaceMark.plain),
        b.vertex(at(cc), cc, color, SurfaceMark.plain));
  }
}

/// Junta las masas de a pares (las de centros más cercanos) hasta dejar
/// [target]: la esfera que abraza a las dos, un 10 % más chica (las
/// masas se pisan), mirando hacia el promedio. Para el LOD1 del roble WW:
/// menos lóbulos, más grandes, la misma silueta.
List<({Vector3 center, double radius, Vector3 out})> mergeMasses(
    List<({Vector3 center, double radius, Vector3 out})> masses, int target) {
  final list = [...masses];
  while (list.length > target && list.length > 1) {
    var bi = 0, bj = 1;
    var best = double.infinity;
    for (var i = 0; i < list.length; i++) {
      for (var j = i + 1; j < list.length; j++) {
        final d = list[i].center.distanceTo(list[j].center);
        if (d < best) {
          best = d;
          bi = i;
          bj = j;
        }
      }
    }
    final a = list[bi], c = list[bj];
    final r = math.max(math.max(a.radius, c.radius), (best + a.radius + c.radius) / 2);
    final w = a.radius / (a.radius + c.radius);
    final center = a.center * w + c.center * (1 - w);
    final out = (a.out + c.out);
    if (out.length2 > 1e-8) out.normalize();
    list
      ..removeAt(bj)
      ..[bi] = (center: center, radius: 0.9 * r, out: out);
  }
  return list;
}

/// Una fronda WW: una tarjeta recortada al contorno de sus cuchillas (un
/// abanico desde el tallo), en carpa (el tallo arriba, los costados más
/// abajo) y que cae hacia la punta ([droop] × la caída base). Arriba con
/// la fronda [variant] del atlas, y abajo con la misma en sombra fría.
void _frondCard(MeshBuilder b, ClumpAtlas atlas, Vector3 at, Vector3 dir,
    Vector3 up, double len, double width, double droop, int variant,
    double tone, {bool oneSided = false}) {
  final side = up.cross(dir)..normalize();
  Vector3 p(double x, double z) {
    final fall = len * (0.15 + 0.38 * x) * x * droop;
    final pull = 1 - 0.12 * (droop - 1);
    return at + dir * (x * len * pull) + side * (z * width) -
        up * (fall + 0.18 * z.abs() * width);
  }
  final env = (dir * 0.6 + up * 0.8)..normalize();
  // Cerca del tronco, a la sombra del piso de arriba (fría); la punta, al
  // sol: así cada piso se lee aparte.
  Vector3 top(double x) =>
      Vector3(0.5, 0.6, 0.72) * tone * (1 - x) + Vector3(1, 1, 0.95) * tone * x;
  final under = Vector3(0.36, 0.46, 0.66) * tone;
  final hull = atlas.frondFrames[variant].coarseOutline;
  final pts = [Vector2(0.45, 0), ...hull];
  // Una teja echada sobre una cúpula no muestra el revés (da al núcleo):
  // [oneSided] la arma de una cara y cuesta la mitad.
  for (final face in oneSided ? [true] : [true, false]) {
    final ids = <int>[];
    final ps = <Vector3>[];
    for (final q in pts) {
      final x = q.x.clamp(0.0, 1.0), z = q.y.clamp(-0.5, 0.5);
      // Normal del plano por las diferencias vecinas (recorte de canto).
      const e = 0.05;
      final pn = (p(x + e, z) - p(x - e, z)).cross(p(x, z + e) - p(x, z - e))
        ..normalize();
      final packed = packCardUv(atlas.frondUv(variant, x, z), face ? -pn : pn);
      final pos = face ? p(x, z) : p(x, z) - up * (0.004 * len);
      ps.add(pos);
      ids.add(b.vertex(pos, face ? env : -env, face ? top(x) : under,
          SurfaceMark.frondCard,
          u: packed.x, v: packed.y));
    }
    for (var k = 1; k < pts.length; k++) {
      final k2 = k == pts.length - 1 ? 1 : k + 1;
      final i1 = ids[k], i2 = ids[k2];
      // Igual que antes: la cara de arriba con la normal geométrica
      // (regla de la mano derecha) hacia abajo.
      final n = (ps[k] - ps[0]).cross(ps[k2] - ps[0]);
      final downward = n.dot(up) < 0;
      if (downward == face) {
        b.triangle(ids[0], i1, i2);
      } else {
        b.triangle(ids[0], i2, i1);
      }
    }
  }
}

/// Copia [m] entera en [b].
void _append(MeshBuilder b, MeshArrays m) {
  final base = b.vertexCount;
  for (var i = 0; i < m.vertexCount; i++) {
    b.vertex(m.position(i), m.normal(i),
        Vector3(m.colors[i * 4], m.colors[i * 4 + 1], m.colors[i * 4 + 2]),
        m.colors[i * 4 + 3],
        u: m.uvs[i * 2], v: m.uvs[i * 2 + 1]);
  }
  for (var k = 0; k < m.indices.length; k += 3) {
    b.triangle(base + m.indices[k], base + m.indices[k + 1],
        base + m.indices[k + 2]);
  }
}

/// Cono de [sides] caras de radio [r] y alto [h] (tronco del pino WW).
void _cone(MeshBuilder b, Vector3 base, double r, double h, int sides,
    Vector3 color) {
  final tip = b.vertex(base + Vector3(0, h, 0), Vector3(0, 1, 0), color,
      SurfaceMark.bark);
  final ring = [
    for (var i = 0; i < sides; i++)
      () {
        final a = 2 * math.pi * i / sides;
        final n = Vector3(math.cos(a), 0.05, math.sin(a))..normalize();
        return b.vertex(base + Vector3(math.cos(a) * r, 0, math.sin(a) * r), n,
            color, SurfaceMark.bark);
      }(),
  ];
  for (var i = 0; i < sides; i++) {
    b.triangle(ring[i], tip, ring[(i + 1) % sides]);
  }
}

