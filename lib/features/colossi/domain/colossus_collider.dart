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
    w.center - w.up * (w.scale * w.dims.hipHeight),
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
  void update(ColossusWalker w) {
    _pose = ColossusPose.of(w);
    _frames = w.frames;
  }

  Float64List? _frames;

  /// Lo sólido de encima del lomo (§12.6.2): cápsulas de [propStride]
  /// números (articulación, centro, eje, radio, medio largo) en el marco
  /// de reposo de su articulación, sin escalar. Las pone la malla.
  Float32List props = Float32List(0);
  static const propStride = 9;

  Float64List get _rest => ColossusWalker.restFrames(kind.dims);

  double get _s => kind.scale;

  /// Altura del lomo (marco del cuerpo, ya escalada) bajo (x, z), o null
  /// fuera de lo caminable.
  /// Si [p] (en el mundo) queda dentro del caparazón: bajo el lomo
  /// dibujado (más [skin]) y sobre el fondo del vientre (los elipsoides de
  /// [obstacles] bajan hasta 0,2 × el borde). Para la cámara: al bajarse
  /// del lomo no había nada sólido arriba del borde y la cámara se metía
  /// en el cuerpo (pedido del dueño, 2026-12-13).
  bool insideShell(Vector3 p) {
    final pose = _pose;
    if (pose == null) return false;
    final s = _s;
    final l = pose.toLocal(p);
    final top = kind.shellTop(l.x / s, l.z / s);
    if (top == null) return false;
    return l.y < top * s + skin && l.y > 0.2 * kind.rimY * s;
  }

  double? deckHeight(double x, double z) {
    final s = _s;
    if (kind.radial(x / s, z / s) > kind.form.walkable) return null;
    final top = kind.shellTop(x / s, z / s);
    return top == null ? null : top * s + skin;
  }

  /// Dónde dejar a quien camina en [p] para que no pase del borde
  /// ([edge]), o null si no hace falta moverlo.
  ///
  /// Tampoco se entra caminando al cuello ni a la cabeza donde asoman
  /// sobre el lomo (§12.6.2: en la duna el cuello sale por encima del
  /// borde de adelante; el choque solo empuja de costado y, parado
  /// encima, se caminaba adentro): se vuelve hacia el centro hasta
  /// quedar afuera.
  Vector3? keepIn(Vector3 p) {
    final pose = _pose;
    if (pose == null) return null;
    final l = pose.toLocal(p);
    final s = _s;
    final u = kind.radial(l.x / s, l.z / s);
    final edge = kind.form.edge;
    var f = u <= edge ? 1.0 : edge / u;
    if (f == 1 && !inHead(p)) return null;
    for (var k = 0; k < 60; k++) {
      final h = deckHeight(l.x * f, l.z * f);
      if (h == null) return null;
      final q = pose.toWorld(Vector3(l.x * f, math.max(h, l.y), l.z * f));
      if (!inHead(q) || f <= 0.05) return f == 1 ? null : q;
      f -= 0.01;
    }
    return null;
  }

  /// Si [p] (mundo) está dentro del cuello o la cabeza, con 0,6 u de
  /// margen (los radios del tubo de `colossus_mesh.dart`: 32 → 23 en el
  /// cuello, 22 → 6 la cabeza).
  bool inHead(Vector3 p) {
    final f = _frames;
    if (f == null) return false;
    final s = _s;
    Vector3 on(int j, double x, double y, double z) {
      final o = j * 12;
      return Vector3(
        f[o] + f[o + 3] * x + f[o + 6] * y + f[o + 9] * z,
        f[o + 1] + f[o + 4] * x + f[o + 7] * y + f[o + 10] * z,
        f[o + 2] + f[o + 5] * x + f[o + 8] * y + f[o + 11] * z,
      );
    }

    bool inside(Vector3 a, Vector3 b, double ra, double rb) {
      final d = b - a;
      final t = ((p - a).dot(d) / d.length2).clamp(0.0, 1.0);
      // × 1,08: los anillos «arrugados» del tubo salen 6 % más anchos.
      final r = (ra + (rb - ra) * t) * s * 1.08 + 0.8;
      return (a + d * t).distanceToSquared(p) < r * r;
    }

    const nj = ColossusShape.neckJ, hj = ColossusShape.headJ;
    // El primer anillo del tubo va pegado al cuerpo (no al cuello): al
    // levantar el cuello, ese tramo se estira desde ahí.
    final r = _rest, o = nj * 12;
    final root = _skin(
      f,
      ColossusShape.body,
      r[o] + r[o + 6] * -4 + r[o + 9] * -30,
      r[o + 1] + r[o + 7] * -4 + r[o + 10] * -30,
      r[o + 2] + r[o + 8] * -4 + r[o + 11] * -30,
      1,
    );
    final base = on(nj, 0, 0, 0);
    if (inside(root, base, 32, 31) ||
        inside(base, on(nj, 0, 0, kind.dims.neck), 31, 23)) {
      return true;
    }
    // La cabeza por tramos (anchos de `colossus_mesh.dart`).
    const at = [0.0, 0.25, 0.55, 0.8, 1.0];
    const wide = [22.0, 22.0, 18.0, 13.0, 6.0];
    for (var q = 0; q + 1 < at.length; q++) {
      if (inside(
        on(hj, 0, 2, at[q] * kind.dims.head),
        on(hj, 0, 2, at[q + 1] * kind.dims.head),
        wide[q],
        wide[q + 1],
      )) {
        return true;
      }
    }
    return false;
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
  /// Cuánto se movió en el último paso el punto del lomo bajo [p], si [p]
  /// estaba parado en él (en la pose [from]: hasta 0,5 u bajo el lomo y
  /// [above] u sobre él); null si no. Es el movimiento rígido del cuerpo
  /// (avance, giro y vaivén) en ESE punto: a una criatura lejos del
  /// viajero no le sirve el paso de él (al girar el titán resbalaba de a
  /// r·Δθ por paso; `colosales.md` §12.6.4).
  Vector3? deckMotion(Vector3 p, ColossusPose from, {double above = 3}) {
    final now = _pose;
    if (now == null) return null;
    final l = from.toLocal(p);
    final s = _s;
    final top = kind.shellTop(l.x / s, l.z / s);
    if (top == null) return null;
    final over = l.y - (top * s + skin);
    if (over < -0.5 || over > above) return null;
    return now.toWorld(l) - p;
  }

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
    // (Los sin patas usan esas articulaciones de vértebras: el cuerpo ya
    // es sólido por el lomo.)
    for (var k = 0; k < (kind.dims.legless ? 0 : 4); k++) {
      final th = ColossusShape.thigh(k), sh = th + 1;
      bone(at(th), at(sh), 26 * s);
      bone(at(sh), at(sh) + axis(sh, 1) * (kind.dims.lower * s), 28 * s);
    }
    // Cuello y cabeza (por su Z), cola.
    final nj = ColossusShape.neckJ, hj = ColossusShape.headJ;
    bone(at(nj), at(nj) + axis(nj, 2) * (kind.dims.neck * s), 26 * s);
    bone(at(hj), at(hj) + axis(hj, 2) * (kind.dims.head * s), 24 * s);
    final tj = ColossusShape.tailJ;
    bone(at(tj), at(tj) + axis(tj, 2) * (kind.dims.tail * s), 15 * s);
    // La piedra del lomo (`titan_stone_mesh.dart`: 3,5 u, radio 0,75).
    Obstacle(
      pose.toWorld(kind.stone) + pose.up * 1.75,
      pose.up,
      0.85,
      halfLength: 1.0,
    ).writeTo(out);
    // Lo de encima (§12.6.2), con su articulación: de reposo al mundo.
    final p = props;
    for (var i = 0; i + propStride <= p.length; i += propStride) {
      final j = p[i].toInt();
      final c = _skin(f, j, p[i + 1], p[i + 2], p[i + 3], 1);
      final a = _skin(f, j, p[i + 4], p[i + 5], p[i + 6], 0);
      final len = a.length;
      if (len < 1e-9) continue;
      // Los marcos ya llevan la escala: el largo del eje la dice.
      Obstacle(
        c,
        a / len,
        p[i + 7] * len,
        halfLength: p[i + 8] * len,
      ).writeTo(out);
    }
    return Float32List.fromList(out);
  }

  /// Un punto ([w] = 1) o una dirección ([w] = 0) del marco de reposo de
  /// la articulación [j] llevado al de ahora ([f], los marcos del cuerpo).
  Vector3 _skin(Float64List f, int j, double x, double y, double z,
      double w) {
    final o = j * 12;
    final r = _rest;
    // A lo local de la articulación (los ejes de reposo son ortonormales).
    final dx = x - r[o] * w, dy = y - r[o + 1] * w, dz = z - r[o + 2] * w;
    final lx = dx * r[o + 3] + dy * r[o + 4] + dz * r[o + 5];
    final ly = dx * r[o + 6] + dy * r[o + 7] + dz * r[o + 8];
    final lz = dx * r[o + 9] + dy * r[o + 10] + dz * r[o + 11];
    return Vector3(
      f[o] * w + f[o + 3] * lx + f[o + 6] * ly + f[o + 9] * lz,
      f[o + 1] * w + f[o + 4] * lx + f[o + 7] * ly + f[o + 10] * lz,
      f[o + 2] * w + f[o + 5] * lx + f[o + 8] * ly + f[o + 11] * lz,
    );
  }
}
