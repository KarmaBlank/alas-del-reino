import 'dart:math' as math;
import 'dart:typed_data';

import 'package:vector_math/vector_math.dart';

import '../../scenery/domain/scenery_obstacles.dart';
import 'colossus_kinds.dart';
import 'colossus_walker.dart';

/// Un marco rígido del cuerpo de un colosal: [origin] en el suelo bajo las
/// caderas, ejes unitarios [right], [up] y [forward] (`colosales.md`
/// §9.1).
class ColossusPose {
  ColossusPose(this.origin, this.right, this.up, this.forward);

  /// La pose de [w] ahora (copia: no cambia cuando [w] camina).
  factory ColossusPose.of(ColossusWalker w) => ColossusPose(
    w.center - w.up * (w.scale * ColossusShape.hipHeight),
    w.right.clone(),
    w.up.clone(),
    w.forward.clone(),
  );

  final Vector3 origin, right, up, forward;

  /// (x, y, z) de [p] en este marco.
  Vector3 toLocal(Vector3 p) {
    final d = p - origin;
    return Vector3(d.dot(right), d.dot(up), d.dot(forward));
  }

  Vector3 toWorld(Vector3 l) => origin + right * l.x + up * l.y + forward * l.z;
}

/// Lo sólido y lo caminable de un colosal en su pose (§9.1): cápsulas y
/// elipsoides para chocar (las de `SceneryObstacles`) y el lomo como
/// suelo, con la plaza plana arriba. Dart puro.
class ColossusCollider {
  ColossusCollider(this.kind);

  final ColossusKind kind;
  ColossusPose? _pose;
  ColossusPose? get pose => _pose;

  /// Sobre el lomo, el suelo va apenas encima del caparazón dibujado.
  static const skin = 0.3;

  /// El lomo es suelo hasta esta fracción del radio: más afuera es pared.
  static const walkable = 0.92;

  /// Caminando no se pasa de esta fracción (el borde de piedras del lomo,
  /// §12.6.1): de un titán solo te baja el salto.
  static const edge = 0.85;

  /// Toma la pose de [w] (cada paso fijo, o cada cuadro).
  void update(ColossusWalker w) => _pose = ColossusPose.of(w);

  double get _s => kind.scale;

  /// Altura del lomo (marco del cuerpo, ya escalada) bajo (x, z), o null
  /// fuera de lo caminable.
  double? deckHeight(double x, double z) {
    final s = _s;
    if (kind.radial(x / s, z / s) > walkable) return null;
    final top = kind.shellTop(x / s, z / s);
    return top == null ? null : top * s + skin;
  }

  /// Dónde dejar a quien camina en [p] para que no pase del borde
  /// ([edge]), o null si no hace falta moverlo.
  Vector3? keepIn(Vector3 p) {
    final pose = _pose;
    if (pose == null) return null;
    final l = pose.toLocal(p);
    final s = _s;
    final u = kind.radial(l.x / s, l.z / s);
    if (u <= edge) return null;
    final f = edge / u;
    final x = l.x * f, z = l.z * f;
    final h = deckHeight(x, z);
    if (h == null) return null;
    return pose.toWorld(Vector3(x, math.max(h, l.y), z));
  }

  /// Si [p] (en el mundo) está sobre el lomo: dentro de lo caminable y no
  /// más de [below] u por debajo de él, o dentro del caparazón por encima
  /// del borde (así quien quede adentro sube al lomo y no cae: pedido
  /// 2026-12-08).
  bool above(Vector3 p, {double below = 4}) {
    final pose = _pose;
    if (pose == null) return false;
    final l = pose.toLocal(p);
    final h = deckHeight(l.x, l.z);
    return h != null &&
        (l.y >= h - below || l.y >= kind.rimY * _s);
  }

  /// Radio (desde el centro del planeta) del lomo en la dirección
  /// unitaria [dir], o null si esa dirección no pasa por él.
  double? deckRadius(Vector3 dir) {
    final pose = _pose;
    if (pose == null) return null;
    // Dónde corta la recta del centro al lomo: se busca por el punto de la
    // dirección a la altura del cuerpo y se corrige una vez.
    final base = pose.origin.length;
    var p = dir * base;
    for (var k = 0; k < 2; k++) {
      final l = pose.toLocal(p);
      final h = deckHeight(l.x, l.z);
      if (h == null) return null;
      final r = pose.toWorld(Vector3(l.x, h, l.z)).length;
      p = dir * r;
    }
    return p.length;
  }

  /// Dónde queda [p] si va parado en el lomo y el colosal pasó de [from] a
  /// la pose de ahora (se mueve con él, sin resbalar).
  Vector3 carry(Vector3 p, ColossusPose from) {
    final now = _pose;
    if (now == null) return p.clone();
    return now.toWorld(from.toLocal(p));
  }

  /// Las formas sólidas en el mundo (`Obstacle.stride` números cada una):
  /// el vientre del caparazón (tres elipsoides bajo el borde, así nunca
  /// empujan a quien va en el lomo), cuello, cabeza, cola y patas.
  Float32List obstacles(ColossusWalker w) {
    final pose = _pose ?? ColossusPose.of(w);
    final s = _s;
    final out = <double>[];
    // Caparazón: solo lo que queda bajo el borde (el vientre). Por encima
    // del borde manda el lomo ([above]): antes los elipsoides llegaban
    // más arriba y a quien quedaba adentro lo sacaban de costado, fuera
    // del lomo, y caía (pedido 2026-12-08).
    final h = 0.4 * kind.rimY * s;
    final rad = kind.shellW * 0.97 * s;
    final shift = (kind.shellL - kind.shellW) * s;
    // Tres: el del medio da el ancho, los de las puntas el largo.
    for (final z in [-shift, 0.0, shift]) {
      Obstacle(
        pose.toWorld(Vector3(0, kind.rimY * s - h, z)),
        pose.up,
        rad,
        squash: h / rad,
      ).writeTo(out);
    }
    final f = w.frames;
    Vector3 at(int j) => Vector3(f[j * 12], f[j * 12 + 1], f[j * 12 + 2]);
    Vector3 axis(int j, int a) => Vector3(
      f[j * 12 + 3 + a * 3],
      f[j * 12 + 4 + a * 3],
      f[j * 12 + 5 + a * 3],
    )..normalize();
    void bone(Vector3 a, Vector3 b, double r) {
      final d = b - a;
      final len = d.length;
      if (len < 1e-6) return;
      Obstacle(
        (a + b) * 0.5,
        d / len,
        r,
        halfLength: math.max(0, len / 2 - r * 0.5),
      ).writeTo(out);
    }

    // Patas: muslo y pierna (el hueso va por su Y).
    for (var k = 0; k < 4; k++) {
      final th = ColossusShape.thigh(k), sh = th + 1;
      bone(at(th), at(sh), 26 * s);
      bone(at(sh), at(sh) + axis(sh, 1) * (ColossusShape.lower * s), 28 * s);
    }
    // Cuello y cabeza (por su Z), cola.
    final nj = ColossusShape.neckJ, hj = ColossusShape.headJ;
    bone(at(nj), at(nj) + axis(nj, 2) * (ColossusShape.neck * s), 26 * s);
    bone(at(hj), at(hj) + axis(hj, 2) * (ColossusShape.head * s), 24 * s);
    final tj = ColossusShape.tailJ;
    bone(at(tj), at(tj) + axis(tj, 2) * (ColossusShape.tail * s), 15 * s);
    return Float32List.fromList(out);
  }
}
