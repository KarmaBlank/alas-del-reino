import 'dart:math' as math;
import 'dart:typed_data';

import 'package:vector_math/vector_math.dart';

/// Una malla en arreglos planos (posición, normal, color rgba, uv,
/// índices), para armarse en un isolate y probarse sin motor gráfico.
///
/// El alfa del color le dice a `scenery.fmat` qué es cada vértice:
/// 1 color liso (bayas), 0,9 hojas (tarjetas de la copa), 0,85 hojas de
/// plano con atlas (§26.5), 0,6 piedra,
/// 0,3 corteza. En las hojas, el uv dice qué recortar ([leafKeeps]).
class MeshArrays {
  MeshArrays(this.positions, this.normals, this.colors, this.uvs, this.indices);
  final Float32List positions, normals, colors, uvs;
  final Uint32List indices;
  int get vertexCount => positions.length ~/ 3;
  int get triangleCount => indices.length ~/ 3;
  bool get isEmpty => indices.isEmpty;

  Vector3 position(int i) =>
      Vector3(positions[i * 3], positions[i * 3 + 1], positions[i * 3 + 2]);
  Vector3 normal(int i) =>
      Vector3(normals[i * 3], normals[i * 3 + 1], normals[i * 3 + 2]);
}

/// Marcas del alfa del color (ver [MeshArrays]).
abstract final class SurfaceMark {
  static const plain = 1.0;
  static const leaves = 0.9;

  /// Hojas de plano con atlas (roble, §26.5): el uv es del atlas de
  /// matas y el recorte es su alfa (SDF), no [leafKeeps].
  static const cardLeaves = 0.85;

  /// Hoja suelta de cerca (`vegetacion_matematica.md` §3.9): un quad con
  /// una hoja del atlas; mismo camino del shader que [cardLeaves].
  static const singleLeaf = 0.83;

  /// Mata de fondo (§3.9): la parte de las matas que se queda detrás de
  /// las hojas sueltas de cerca, para que la copa no se vea rala.
  static const cardBacking = 0.86;

  /// Fronda de pino de plano (`vegetacion_matematica.md` §3.11): plano
  /// fijo con atlas, como la hoja suelta, pero sin el fundido de cerca
  /// (≥ 0,84) ni el giro hacia la cámara (< 0,845).
  static const frondCard = 0.842;

  /// Si la marca [a] es de un plano de atlas (mata, mata de fondo u hoja
  /// suelta): el mismo corte del shader (0,8–0,875).
  static bool isCard(double a) => a > 0.8 && a < 0.875;
  static const stone = 0.6;
  static const bark = 0.3;

  /// Pieza facetada de copa (`vegetacion_matematica.md` §3.16): hoja sin
  /// recorte ni atlas. El uv lleva la fase (u) y el peso (v) del vaivén
  /// de la pieza entera.
  static const facetLeaves = 0.92;

  /// Madera recién cortada (la muesca, el tocón y las puntas de los
  /// troncos, `recursos.md` §5.11.6): color liso como [plain] (> 0,97 en
  /// el shader), pero en la sombra guarda su tibieza (la savia clara no
  /// se lava de gris azulado).
  static const cutWood = 0.985;
}

/// Formas de recorte de una tarjeta de hojas (`scenery_v2.md` §12).
abstract final class LeafShape {
  /// Racimo de hoja ancha: borde festoneado de hojas.
  static const cluster = 0;

  /// Rama de pino: larga, aserrada y en punta.
  static const needles = 1;

  /// Fronda de helecho: larga, con folíolos.
  static const frond = 2;

  /// Piso de pino en abanico o pluma (§17): angosto en la base, ancho
  /// afuera, con dientes de sierra que apuntan a la punta.
  static const fan = 3;

  /// Rama de pino (§25): nervio central y muchas agujas sueltas con
  /// huecos entre ellas.
  static const sprig = 4;

  /// Roseta (§25): 6–10 hojas en punta desde el centro, con huecos.
  static const rosette = 5;
}

/// Variantes de recorte por forma (se guardan en el uv).
const leafSeeds = 16;

/// uv de la esquina ([x], [y] en −1..1) de una tarjeta de forma [shape]
/// con variante [seed] (0..[leafSeeds) − 1): la parte entera lleva la
/// forma y la variante, la fracción la esquina. Igual en `scenery.fmat`.
(double, double) leafUv(double x, double y, int shape, int seed) =>
    (x + 4.0 * seed, y + 4.0 * shape);

/// Si el punto (u, v) de una tarjeta de hojas queda dentro del recorte.
/// La misma cuenta que `LeafKeeps` en `scenery.fmat` (el impostor la usa
/// para pintarse igual).
bool leafKeeps(double u, double v) {
  final si = ((u + 2) / 4).floorToDouble();
  final shape = ((v + 2) / 4).floorToDouble();
  final x = u - 4 * si, y = v - 4 * shape;
  final s = si / leafSeeds;
  if (shape < 0.5) {
    // Racimo (§17): 7–10 hojas en punta alrededor, con dientes chicos.
    final r = math.sqrt(x * x + y * y);
    final a = math.atan2(y, x);
    final lobes = 7 + (s * 4).floorToDouble();
    final tip = math.pow(math.cos(0.5 * lobes * a + 6.283 * s).abs(), 2.5);
    final edge = 0.6 + 0.32 * tip + 0.04 * math.sin(17 * a + 29.3 * s);
    return r < edge;
  }
  // A lo largo de x: de la base (−1) a la punta (1).
  final t = x * 0.5 + 0.5;
  double hash(double id) {
    final h = math.sin(id * 12.9898 + s * 78.233) * 43758.5453;
    return h - h.floorToDouble();
  }

  if (shape > 4.5) {
    final r = math.sqrt(x * x + y * y);
    if (r < 0.14) return true;
    final k = 6 + (s * 5).floorToDouble();
    final seg = 2 * math.pi / k;
    final a = (math.atan2(y, x) + s * 2 * math.pi) % (2 * math.pi);
    var id = (a / seg + 0.5).floorToDouble();
    final d = a - id * seg;
    id = id % k;
    final l = 0.78 + 0.22 * hash(id);
    final q = r / l;
    if (q > 1 || math.cos(d) < 0) return false;
    final hw = 0.34 * l * math.pow(math.sin(math.pi * q), 0.75);
    return (r * math.sin(d)).abs() < hw;
  }
  if (shape > 3.5) {
    final ay = y.abs();
    final env = 0.95 *
        math.pow(math.sin(math.pi * (t * 0.92 + 0.04).clamp(0.0, 1.0)), 0.55) *
        (1 - 0.35 * t * t);
    if (ay > env) return false;
    if (ay < 0.07) return true;
    final u2 = t * 3.6 - ay * 3.0 + s * 3;
    final id = u2.floorToDouble();
    final len = 0.7 + 0.3 * hash(id);
    if (ay > env * len) return false;
    return u2 - id < 0.78 + 0.12 * (1 - ay);
  }
  if (shape < 1.5) {
    final w = 0.75 * (1 - math.pow(t, 2.2)) *
        (0.7 + 0.3 * math.sin(x * 14 + s * 6.283).abs());
    return y.abs() < w;
  }
  if (shape < 2.5) {
    final w = 0.58 * (1 - t * t) * (0.55 + 0.45 * math.sin(x * 9 + s * 6.283).abs());
    return y.abs() < w;
  }
  final saw = t * 6 + s * 3 - (t * 6 + s * 3).floorToDouble();
  final w = 0.95 * math.pow(t, 0.45) * (1 - math.pow(t, 5)) * (0.62 + 0.38 * saw);
  return y.abs() < w;
}

/// Arma una [MeshArrays] de a vértices y triángulos.
class MeshBuilder {
  final _pos = <double>[], _nor = <double>[], _col = <double>[], _uv = <double>[];
  final _idx = <int>[];

  int get vertexCount => _pos.length ~/ 3;
  int get triangleCount => _idx.length ~/ 3;

  int vertex(Vector3 p, Vector3 n, Vector3 c, double mark,
      {double u = 0, double v = 0}) {
    _pos.addAll([p.x, p.y, p.z]);
    _nor.addAll([n.x, n.y, n.z]);
    _col.addAll([c.x, c.y, c.z, mark]);
    _uv.addAll([u, v]);
    return vertexCount - 1;
  }

  void triangle(int a, int b, int c) => _idx.addAll([a, b, c]);

  Vector3 positionOf(int i) => Vector3(_pos[i * 3], _pos[i * 3 + 1], _pos[i * 3 + 2]);

  /// Agrega otra malla entera.
  void append(MeshArrays m) {
    final first = vertexCount;
    _pos.addAll(m.positions);
    _nor.addAll(m.normals);
    _col.addAll(m.colors);
    _uv.addAll(m.uvs);
    _idx.addAll(m.indices.map((i) => i + first));
  }

  MeshArrays build() => MeshArrays(
    Float32List.fromList(_pos),
    Float32List.fromList(_nor),
    Float32List.fromList(_col),
    Float32List.fromList(_uv),
    Uint32List.fromList(_idx),
  );
}

/// La malla que da sombra por una pieza de la tala (`recursos.md` §5.11):
/// la misma, con la corteza y la madera (marca < 0,45) metidas [by] hacia
/// adentro por su normal. Si la sombra la da la misma superficie que se
/// ve, el mapa de sombras la tapa a sí misma (rayas negras por el tronco
/// y las raíces al hachar, 2026-12-17). Los árboles de pie ya la daban con
/// el sustituto simple, que queda adentro del tronco.
MeshArrays shadowInset(MeshArrays m, {double by = 0.025}) {
  final pos = Float32List.fromList(m.positions);
  for (var i = 0; i < m.vertexCount; i++) {
    if (m.colors[i * 4 + 3] >= 0.45) continue;
    final n = m.normal(i);
    final l = n.length;
    if (l < 1e-9) continue;
    for (var k = 0; k < 3; k++) {
      pos[i * 3 + k] -= m.normals[i * 3 + k] / l * by;
    }
  }
  return MeshArrays(pos, m.normals, m.colors, m.uvs, m.indices);
}
