import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

/// Una cara del cubo: su normal y dos ejes con `a × b = normal`, para que
/// los triángulos queden en sentido antihorario mirados desde afuera.
typedef CubeFace = ({Vector3 n, Vector3 a, Vector3 b});

final List<CubeFace> cubeFaces = [
  (n: Vector3(1, 0, 0), a: Vector3(0, 1, 0), b: Vector3(0, 0, 1)),
  (n: Vector3(-1, 0, 0), a: Vector3(0, 0, 1), b: Vector3(0, 1, 0)),
  (n: Vector3(0, 1, 0), a: Vector3(0, 0, 1), b: Vector3(1, 0, 0)),
  (n: Vector3(0, -1, 0), a: Vector3(1, 0, 0), b: Vector3(0, 0, 1)),
  (n: Vector3(0, 0, 1), a: Vector3(1, 0, 0), b: Vector3(0, 1, 0)),
  (n: Vector3(0, 0, -1), a: Vector3(0, 1, 0), b: Vector3(1, 0, 0)),
];

/// Del cubo [-1, 1]³ a la esfera unitaria (proyección "spherify", más
/// uniforme que normalizar sin más).
Vector3 cubeToSphere(double x, double y, double z) {
  final x2 = x * x, y2 = y * y, z2 = z * z;
  return Vector3(
    x * math.sqrt(1 - y2 / 2 - z2 / 2 + y2 * z2 / 3),
    y * math.sqrt(1 - z2 / 2 - x2 / 2 + z2 * x2 / 3),
    z * math.sqrt(1 - x2 / 2 - y2 / 2 + x2 * y2 / 3),
  );
}

/// Un trozo cuadrado de una cara del cubo, en un nivel del árbol.
///
/// El nivel 0 es la cara entera; cada nivel parte el trozo en 4. En
/// coordenadas de la cara (de -1 a 1) ocupa `[u0, u0 + size]` en el eje `a`
/// y `[v0, v0 + size]` en el eje `b`.
class PatchKey {
  const PatchKey(this.face, this.level, this.x, this.y);

  final int face;
  final int level;
  final int x;
  final int y;

  double get size => 2 / (1 << level);
  double get u0 => -1 + x * size;
  double get v0 => -1 + y * size;

  List<PatchKey> get children => [
    for (var j = 0; j < 2; j++)
      for (var i = 0; i < 2; i++)
        PatchKey(face, level + 1, x * 2 + i, y * 2 + j),
  ];

  /// Dirección unitaria del punto (u, v) de esta cara.
  Vector3 direction(double u, double v) {
    final f = cubeFaces[face];
    return cubeToSphere(
      f.n.x + u * f.a.x + v * f.b.x,
      f.n.y + u * f.a.y + v * f.b.y,
      f.n.z + u * f.a.z + v * f.b.z,
    );
  }

  Vector3 get centerDirection => direction(u0 + size / 2, v0 + size / 2);

  @override
  bool operator ==(Object other) =>
      other is PatchKey &&
      other.face == face &&
      other.level == level &&
      other.x == x &&
      other.y == y;

  @override
  int get hashCode => Object.hash(face, level, x, y);

  @override
  String toString() => 'PatchKey($face, L$level, $x, $y)';
}

/// Decide qué parches mostrar: finos cerca de la cámara, toscos lejos.
///
/// Es lógica pura (sin motor gráfico) para poder probarla. Un parche se
/// parte en 4 cuando la cámara está más cerca que [splitFactor] veces su
/// tamaño. El resultado siempre cubre la esfera entera, sin huecos ni
/// parches encimados.
class TerrainLod {
  const TerrainLod({
    required this.radius,
    required this.maxLevel,
    this.splitFactor = 2.2,
    this.maxElevation = 0,
  });

  final double radius;
  final int maxLevel;
  final double splitFactor;

  /// Altura máxima del terreno: una montaña más allá del horizonte del mar
  /// todavía puede asomarse, así que el horizonte se alarga con esto.
  final double maxElevation;

  /// Tamaño aproximado en el mundo de un parche de ese nivel.
  double worldSize(int level) => radius * (math.pi / 2) / (1 << level);

  /// Las hojas del árbol vistas desde [camera]. [detail] multiplica el
  /// [splitFactor] (más de 1 = más detalle lejos, más parches).
  Set<PatchKey> leaves(Vector3 camera, {double detail = 1}) {
    final factor = splitFactor * detail;
    final out = <PatchKey>{};
    // Ángulo (desde el centro del planeta) hasta donde se puede ver algo:
    // el horizonte del mar más lo que asoma una montaña detrás de él.
    final camDist = camera.length;
    final camDir = camera / camDist;
    final top = radius + maxElevation;
    final horizon =
        (camDist > radius ? math.acos(radius / camDist) : 0.0) +
        math.acos(radius / top);
    void visit(PatchKey k) {
      final center = k.centerDirection * radius;
      final near = camera.distanceTo(center) < factor * worldSize(k.level);
      // Un parche que queda entero detrás del horizonte no se ve: no vale
      // la pena darle más detalle.
      final reach = worldSize(k.level) / radius * 0.8;
      final angle = math.acos(k.centerDirection.dot(camDir).clamp(-1.0, 1.0));
      final hidden = angle - reach > horizon;
      if (k.level < maxLevel && near && !hidden) {
        k.children.forEach(visit);
      } else {
        out.add(k);
      }
    }

    for (var f = 0; f < cubeFaces.length; f++) {
      visit(PatchKey(f, 0, 0, 0));
    }
    return out;
  }
}
