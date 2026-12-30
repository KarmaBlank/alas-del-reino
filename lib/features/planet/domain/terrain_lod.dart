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

  PatchKey? get parent =>
      level == 0 ? null : PatchKey(face, level - 1, x >> 1, y >> 1);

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

  /// [direction] en un vector que ya existe (`rendimiento.md` §10.21).
  void directionInto(double u, double v, Vector3 out) {
    final f = cubeFaces[face];
    final x = f.n.x + u * f.a.x + v * f.b.x;
    final y = f.n.y + u * f.a.y + v * f.b.y;
    final z = f.n.z + u * f.a.z + v * f.b.z;
    final x2 = x * x, y2 = y * y, z2 = z * z;
    out.setValues(
      x * math.sqrt(1 - y2 / 2 - z2 / 2 + y2 * z2 / 3),
      y * math.sqrt(1 - z2 / 2 - x2 / 2 + z2 * x2 / 3),
      z * math.sqrt(1 - x2 / 2 - y2 / 2 + x2 * y2 / 3),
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

/// Lo que ya se puede mostrar de [wanted] sin esperar a que estén todos
/// (`rendimiento.md` §10.15): cada zona cambia cuando sus parches están
/// [ready]; las demás siguen con lo de ahora ([shown]). Cubre siempre todo,
/// sin huecos ni parches encimados, si [shown] también lo hace.
Set<PatchKey> readyCover(
  Set<PatchKey> wanted,
  Set<PatchKey> shown,
  bool Function(PatchKey) ready,
) {
  Set<PatchKey> above(Set<PatchKey> leaves) {
    final out = <PatchKey>{};
    for (final k in leaves) {
      for (var p = k.parent; p != null && out.add(p); p = p.parent) {}
    }
    return out;
  }

  final split = above(shown);
  void keep(PatchKey k, List<PatchKey> out) {
    if (shown.contains(k)) {
      out.add(k);
    } else {
      for (final c in k.children) {
        keep(c, out);
      }
    }
  }

  List<PatchKey>? visit(PatchKey k) {
    if (wanted.contains(k)) {
      if (ready(k)) return [k];
      if (!shown.contains(k) && !split.contains(k)) return null;
      final out = <PatchKey>[];
      keep(k, out);
      return out;
    }
    final out = <PatchKey>[];
    for (final c in k.children) {
      final part = visit(c);
      if (part == null) return shown.contains(k) ? [k] : null;
      out.addAll(part);
    }
    return out;
  }

  return {
    for (var face = 0; face < cubeFaces.length; face++)
      ...?visit(PatchKey(face, 0, 0, 0)),
  };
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
    this.merge = 0,
  });

  final double radius;
  final int maxLevel;
  final double splitFactor;

  /// Altura máxima del terreno: una montaña más allá del horizonte del mar
  /// todavía puede asomarse, así que el horizonte se alarga con esto.
  final double maxElevation;

  /// Cuántos niveles del árbol junta cada parche (`rendimiento.md` §4.5):
  /// un parche de nivel L hace de los 4^[merge] de nivel L + [merge]. Se
  /// parte si la cámara está cerca de CUALQUIERA de ellos, como hacía el
  /// árbol sin juntar. Antes se medía al centro del parche grande: con
  /// [merge] = 3 la cámara quedaba «lejos» del centro aunque estuviera
  /// encima y el terreno se quedaba en ~12 parches de nivel 1–2, con
  /// vértices cada ~38 u (sin hundirse bajo lo picado: tapaba barrancos
  /// y bocas; §4.8).
  final int merge;

  /// Tamaño aproximado en el mundo de un parche de ese nivel.
  double worldSize(int level) => radius * (math.pi / 2) / (1 << level);

  /// Celdas por lado de un parche de nivel [level] si los más finos
  /// llevan [full] (`rendimiento.md` §7.3, 2026-12-17): los dos niveles
  /// más finos (hasta ~300 u de la cámara al ras), enteros; el siguiente,
  /// la mitad, y los demás, un cuarto. Lo de cerca no cambia, y la
  /// geometría del terreno, que con las copias de GLES era ~1,7 GB de la
  /// memoria, baja a ~40 %. La falda del borde crece con la celda, así
  /// que tapa también la rendija entre parches de distinta resolución.
  /// Con [rings] en false, todos enteros (para comparar).
  int resolution(int level, int full, {bool rings = true}) {
    if (!rings) return full;
    final rank = maxLevel - level;
    if (rank <= 1) return full;
    if (rank == 2) return math.max(8, full ~/ 2);
    return math.max(8, full ~/ 4);
  }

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
      final near = _near(k, center, camera, factor * worldSize(k.level));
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

  /// La cámara está a menos de [reach] del centro de alguno de los
  /// 4^[merge] trozos que junta [k] ([center] es el de [k]).
  bool _near(PatchKey k, Vector3 center, Vector3 camera, double reach) {
    final d = camera.distanceTo(center);
    if (merge == 0 || d < reach) return d < reach;
    // Ni la esquina más lejana llega: la mitad de la diagonal, con el
    // estiramiento del cubo a la esfera (hasta ~1,3 veces en el centro
    // de una cara), queda por debajo del tamaño entero.
    if (d - worldSize(k.level) > reach) return false;
    final n = 1 << merge;
    final step = k.size / n;
    for (var j = 0; j < n; j++) {
      for (var i = 0; i < n; i++) {
        final c =
            k.direction(k.u0 + (i + 0.5) * step, k.v0 + (j + 0.5) * step);
        if (camera.distanceTo(c * radius) < reach) return true;
      }
    }
    return false;
  }
}
