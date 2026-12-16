import 'dart:io';
import 'dart:math' as math;
import 'dart:typed_data';

import 'package:vector_math/vector_math.dart';

import 'leaf_atlas.dart';
import 'mesh_arrays.dart';

/// Prototipo de vegetación estilo «Wind Waker HD» (`vegetacion_matematica.md`
/// §3.15): hojas en forma de cuchilla, sin pintar, por SDF analítico, con
/// tonos toon de corte duro. Todo sale de la fórmula.
///
/// Atlas de 4 × 4 casillas:
/// - 0–3: matas (abanico radial de cuchillas visto de arriba; las usan el
///   roble y el arbusto como matas que miran a la cámara, §3.10);
/// - 4–7: frondas (rama de cuchillas a lo largo de un tallo; las usa el
///   pino), con su [FrondFrame].

/// Interruptor del prototipo WW (§3.15): `ALAS_ESTILO_WW=1` en el
/// entorno. Se lee en cada isolate (los que arman la escenografía
/// también), así el mismo ejecutable saca las fotos de los dos estilos.
final bool wwStyle = () {
  try {
    return Platform.environment['ALAS_ESTILO_WW'] == '1';
  } catch (_) {
    return false;
  }
}();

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
  // Dos capas: abajo las largas y abiertas; encima, más cortas y
  // cerradas (llenan el medio y dan la sombra entre capas).
  for (final layer in [(n: 8, len: 0.42, spread: 50.0, x0: 0.05),
                       (n: 6, len: 0.3, spread: 28.0, x0: 0.12)]) {
    for (var i = 0; i < layer.n; i++) {
      final f = i / layer.n;
      final x = (layer.x0 + 0.72 * f) * cell;
      final len = layer.len * (1 - 0.5 * f) * cell *
          (0.9 + 0.2 * rng.nextDouble());
      final spread = layer.spread * (1 - 0.4 * f) * math.pi / 180;
      for (final side in [1.0, -1.0]) {
        out.add((
          b: Vector2(x, cell * 0.5),
          angle: side * (spread + (rng.nextDouble() - 0.5) * 0.15),
          length: len,
          width: len * 0.2,
          bend: side * 0.14,
        ));
      }
    }
  }
  out.add((
    b: Vector2(0.72 * cell, cell * 0.5),
    angle: 0,
    length: 0.25 * cell,
    width: 0.05 * cell,
    bend: 0,
  ));
  return out;
}

/// El atlas WW: 4 matas y 4 frondas. Las frondas van con su marco: x a lo
/// largo del tallo (0..1 de la casilla), z de costado (−½..½).
ClumpAtlas buildWwAtlas({int seed = 7, int size = 1024}) {
  const tiles = 4;
  final cell = size ~/ tiles;
  final rgba = Uint8List(size * size * 4);
  final rng = math.Random(seed);
  final outlines = <List<Vector2>>[];
  for (var v = 0; v < 4; v++) {
    final pts = paintWwBlades(rgba, size, (v % tiles) * cell,
        (v ~/ tiles) * cell, cell, wwClumpBlades(cell, rng));
    outlines.add(enclosingPolygon(pts, outlineSides,
        pad: (sdfOutside + 1) / cell));
  }
  final frames = <FrondFrame>[];
  for (var v = 0; v < 4; v++) {
    final t = 4 + v;
    final pts = paintWwBlades(rgba, size, (t % tiles) * cell,
        (t ~/ tiles) * cell, cell, wwFrondBlades(cell, rng),
        // Visto de arriba, el sol viene de la punta y del costado.
        light: Vector2(0.6, -0.8));
    final hull = enclosingPolygon(
        [for (final p in pts) Vector2(p.x, p.y - 0.5)], 8,
        pad: (sdfOutside + 1) / cell);
    frames.add((
      cx: 0.5,
      cz: 0.0,
      span: 1.0,
      halves: const [],
      coarseOutline: hull,
    ));
  }
  return ClumpAtlas(size, tiles, rgba, outlines,
      clumpVariants: 4, frondFrames: frames);
}

/// El atlas WW, armado una vez.
final wwAtlas = buildWwAtlas();

/// Pino WW (§3.15): [tiers] pisos de faldas caídas, cada una de frondas de
/// cuchillas (casillas 4–7) que salen del tronco y caen hacia la punta;
/// abajo de cada fronda, su cara de abajo en sombra fría. Tronco: cono de
/// 6 caras, castaño oscuro. El LOD1 lleva una fronda de cada dos, más
/// anchas.
({MeshArrays lod0, MeshArrays lod1}) buildWwPine(int seed,
    {required double height, int tiers = 8}) {
  MeshArrays build(bool coarse) {
    final rng = math.Random(seed * 977 + (coarse ? 1 : 0));
    final b = MeshBuilder();
    final up = Vector3(0, 1, 0);
    _cone(b, Vector3.zero(), 0.06 * height, 0.93 * height, 6,
        Vector3(0.5, 0.33, 0.2));
    var turn = rng.nextDouble() * 2 * math.pi;
    for (var i = 0; i < tiers; i++) {
      final f = i / (tiers - 1);
      final y = height * (0.4 + 0.52 * math.pow(f, 1.2));
      final r = height * (0.33 * math.pow(1 - f * 0.85, 0.9) + 0.08);
      var k = (11 - 4 * f).round();
      if (coarse) k = (k / 2).ceil();
      for (var j = 0; j < k; j++) {
        final a = turn + 2 * math.pi * j / k + (rng.nextDouble() - 0.5) * 0.3;
        final dir = Vector3(math.cos(a), 0, math.sin(a));
        final len = r * (0.92 + 0.16 * rng.nextDouble()) * (coarse ? 1.12 : 1);
        // Las de arriba caen más (cono empinado): de canto se recortan,
        // así que ninguna queda horizontal a la altura de la cámara.
        final lift = -0.9 * math.pow(f, 1.5);
        final tone = 0.8 + 0.2 * f + 0.08 * rng.nextDouble();
        _frondCard(b, Vector3(0, y, 0) + dir * (0.02 * height), dir, up, len,
            len * (coarse ? 1.6 : 1.25), lift, rng.nextInt(4), tone);
      }
      turn += 2.39996;
    }
    // La punta: un manojo de frondas paradas.
    for (var j = 0; j < (coarse ? 3 : 5); j++) {
      final a = turn + 2 * math.pi * j / 5;
      final dir = Vector3(math.cos(a), 0, math.sin(a));
      _frondCard(b, Vector3(0, 0.9 * height, 0), dir, up, 0.13 * height,
          0.16 * height, 0.95, rng.nextInt(4), 1.05);
    }
    return b.build();
  }

  return (lod0: build(false), lod1: build(true));
}

/// Una fronda WW: una tarjeta en carpa (el tallo arriba, los costados más
/// abajo) que cae hacia la punta, 3 × 3 vértices; arriba con la fronda
/// [variant] del atlas y abajo con la misma en sombra fría.
void _frondCard(MeshBuilder b, Vector3 at, Vector3 dir, Vector3 up,
    double len, double width, double lift, int variant, double tone) {
  final side = up.cross(dir)..normalize();
  Vector3 p(double x, double z) {
    final droop = len * ((0.15 + 0.38 * x) * x) * (1 - lift) - len * lift * x;
    return at + dir * (x * len * (1 - 0.25 * lift)) + side * (z * width) -
        up * (droop + 0.18 * z.abs() * width);
  }
  final env = (dir * 0.6 + up * 0.8)..normalize();
  const xs = [0.0, 0.5, 1.0], zs = [-0.5, 0.0, 0.5];
  // Cerca del tronco, a la sombra del piso de arriba (fría); la punta, al
  // sol: así cada piso se lee aparte.
  Vector3 top(double x) =>
      Vector3(0.5, 0.6, 0.72) * tone * (1 - x) + Vector3(1, 1, 0.95) * tone * x;
  final under = Vector3(0.36, 0.46, 0.66) * tone;
  for (final face in [true, false]) {
    final ids = <int>[];
    for (final x in xs) {
      for (final z in zs) {
        // Normal del plano por el triángulo vecino (para el recorte de canto).
        final pn = (p(math.min(x + 0.5, 1) , z) - p(math.max(x - 0.5, 0), z))
            .cross(p(x, math.min(z + 0.5, 0.5)) - p(x, math.max(z - 0.5, -0.5)))
          ..normalize();
        final uv = wwAtlas.frondUv(variant, x, z);
        final packed = packCardUv(uv, face ? -pn : pn);
        final pos = face ? p(x, z) : p(x, z) - up * (0.004 * len);
        ids.add(b.vertex(pos, face ? env : -env, face ? top(x) : under,
            SurfaceMark.frondCard,
            u: packed.x, v: packed.y));
      }
    }
    for (var xi = 0; xi < 2; xi++) {
      for (var zi = 0; zi < 2; zi++) {
        final a = ids[xi * 3 + zi], bb = ids[xi * 3 + zi + 1];
        final c = ids[(xi + 1) * 3 + zi], d = ids[(xi + 1) * 3 + zi + 1];
        if (face) {
          b.triangle(a, bb, d);
          b.triangle(a, d, c);
        } else {
          b.triangle(a, d, bb);
          b.triangle(a, c, d);
        }
      }
    }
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

/// Una masa WW (§3.15): un núcleo sólido (octaedro achatado, verde hondo)
/// y [count] matas de cuchillas que miran a la cámara (§3.10, casillas
/// 0–3) sobre su cáscara; el festón de la silueta lo dan las cuchillas
/// del borde. La normal es la de la cáscara (la luz toon la corta).
void _wwMass(MeshBuilder b, Vector3 center, Vector3 radii, int count,
    double width, math.Random rng, double tone) {
  final sun = Vector3(-0.45, 0.8, 0.4)..normalize();
  _octa(b, center, radii * 0.62, Vector3(0.3, 0.5, 0.16) * tone);
  final turn = rng.nextDouble() * 2 * math.pi;
  final dirs = [
    for (final d in _fibonacci((count * 1.3).round()))
      if (d.y > -0.45) d,
  ];
  final faces = <(int, int, int)>[];
  for (final d0 in dirs.take(count)) {
    final d = (Matrix3.rotationY(turn) * d0)..normalize();
    final at = center +
        Vector3(d.x * radii.x, d.y * radii.y, d.z * radii.z) *
            (0.85 + 0.1 * rng.nextDouble());
    final lit = (d.dot(sun) * 0.5 + 0.5).clamp(0.0, 1.0);
    final c = Vector3(1, 1, 1) * (tone * (0.72 + 0.3 * lit + 0.08 * d.y));
    final variant = rng.nextInt(4);
    final roll = (rng.nextDouble() * 2 - 1) * billboardRollMax;
    final ww = width * (0.85 + 0.3 * rng.nextDouble());
    final ids = [
      for (final uv in wwAtlas.outlines[variant])
        () {
          final p = packBillboardUv(wwAtlas.atlasUv(variant, uv), ww, roll);
          return b.vertex(at, d, c, SurfaceMark.cardLeaves, u: p.x, v: p.y);
        }(),
    ];
    for (var j = 1; j + 1 < ids.length; j++) {
      b.triangle(ids[0], ids[j], ids[j + 1]);
      faces.add((ids[0], ids[j + 1], ids[j]));
    }
  }
  for (final (i0, i1, i2) in faces) {
    b.triangle(i0, i1, i2);
  }
}

/// Direcciones repartidas parejo sobre la esfera (espiral de Fibonacci).
List<Vector3> _fibonacci(int n) => [
      for (var i = 0; i < n; i++)
        () {
          final y = 1 - 2 * (i + 0.5) / n;
          final r = math.sqrt(math.max(0, 1 - y * y));
          final a = i * 2.39996;
          return Vector3(math.cos(a) * r, y, math.sin(a) * r);
        }(),
    ];

/// Octaedro achatado de radios [r] (núcleo de una masa).
void _octa(MeshBuilder b, Vector3 c, Vector3 r, Vector3 color) {
  final axes = [
    Vector3(1, 0, 0), Vector3(-1, 0, 0), Vector3(0, 1, 0),
    Vector3(0, -1, 0), Vector3(0, 0, 1), Vector3(0, 0, -1),
  ];
  final ids = [
    for (final a in axes)
      b.vertex(c + Vector3(a.x * r.x, a.y * r.y, a.z * r.z), a, color,
          SurfaceMark.plain),
  ];
  const faces = [
    [0, 2, 4], [4, 2, 1], [1, 2, 5], [5, 2, 0],
    [4, 3, 0], [1, 3, 4], [5, 3, 1], [0, 3, 5],
  ];
  for (final f in faces) {
    b.triangle(ids[f[0]], ids[f[1]], ids[f[2]]);
  }
}

/// Cilindro de 6 caras de [a] (radio [ra]) a [z] (radio [rz]): tronco y
/// ramas del roble WW.
void _limb(MeshBuilder b, Vector3 a, Vector3 z, double ra, double rz,
    Vector3 color) {
  final axis = (z - a)..normalize();
  final ref = axis.y.abs() > 0.9 ? Vector3(1, 0, 0) : Vector3(0, 1, 0);
  final u = axis.cross(ref)..normalize();
  final v = axis.cross(u)..normalize();
  final lo = <int>[], hi = <int>[];
  for (var i = 0; i < 6; i++) {
    final t = 2 * math.pi * i / 6;
    final n = u * math.cos(t) + v * math.sin(t);
    lo.add(b.vertex(a + n * ra, n, color, SurfaceMark.bark));
    hi.add(b.vertex(z + n * rz, n, color, SurfaceMark.bark));
  }
  for (var i = 0; i < 6; i++) {
    final j = (i + 1) % 6;
    b.triangle(lo[i], hi[i], hi[j]);
    b.triangle(lo[i], hi[j], lo[j]);
  }
}

/// Roble WW (§3.15): tronco corto que se abre en 2–3 ramas gruesas y
/// [masses] masas gordas de cuchillas (la del medio, más alta y grande).
/// LOD1: las mismas masas con la mitad de matas, más anchas.
({MeshArrays lod0, MeshArrays lod1}) buildWwOak(int seed,
    {required double height, int masses = 5}) {
  MeshArrays build(bool coarse) {
    final rng = math.Random(seed * 613 + 5);
    final b = MeshBuilder();
    final bark = Vector3(0.52, 0.36, 0.22);
    final fork = Vector3(0, 0.38 * height, 0);
    _limb(b, Vector3.zero(), fork, 0.075 * height, 0.06 * height, bark);
    final crown = 0.66 * height;
    final r = 0.2 * height;
    final spots = <(Vector3, double)>[(Vector3(0, crown + 0.1 * height, 0), 1.15)];
    final turn = rng.nextDouble() * 2 * math.pi;
    for (var i = 0; i < masses - 1; i++) {
      final a = turn + 2 * math.pi * i / (masses - 1) +
          (rng.nextDouble() - 0.5) * 0.5;
      final out = 0.26 * height * (0.85 + 0.3 * rng.nextDouble());
      spots.add((
        Vector3(math.cos(a) * out, crown - 0.04 * height +
            0.08 * height * rng.nextDouble(), math.sin(a) * out),
        0.85 + 0.2 * rng.nextDouble()
      ));
    }
    // 2–3 ramas del tenedor a las masas de afuera.
    for (var i = 1; i < math.min(spots.length, 4); i++) {
      _limb(b, fork, spots[i].$1 * 0.7 + fork * 0.3, 0.045 * height,
          0.025 * height, bark);
    }
    _limb(b, fork, spots[0].$1 * 0.8, 0.045 * height, 0.025 * height, bark);
    for (final (c, s) in spots) {
      final rr = Vector3(r, 0.8 * r, r) * s;
      final count = ((coarse ? 9 : 20) * s).round();
      final w = (coarse ? 1.45 : 1.05) * r * s;
      _wwMass(b, c, rr, count, w, rng, 0.95 + 0.1 * (c.y / height));
    }
    return b.build();
  }

  return (lod0: build(false), lod1: build(true));
}

/// Arbusto WW (§3.15): una o dos masas bajas de cuchillas.
({MeshArrays lod0, MeshArrays lod1}) buildWwBush(int seed,
    {required double height}) {
  MeshArrays build(bool coarse) {
    final rng = math.Random(seed * 271 + 3);
    final b = MeshBuilder();
    final two = rng.nextBool();
    final r = 0.72 * height;
    final spots = two
        ? [(Vector3(-0.3 * height, 0.62 * height, 0), 1.0),
           (Vector3(0.4 * height, 0.5 * height, 0.12 * height), 0.8)]
        : [(Vector3(0, 0.65 * height, 0), 1.0)];
    for (final (c, s) in spots) {
      _wwMass(b, c, Vector3(r, 0.8 * r, r) * s,
          ((coarse ? 10 : 22) * s).round(),
          (coarse ? 1.3 : 0.95) * r * s, rng, 1.0);
    }
    return b.build();
  }

  return (lod0: build(false), lod1: build(true));
}
