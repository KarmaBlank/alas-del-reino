import 'dart:math' as math;
import 'dart:typed_data';

import 'package:vector_math/vector_math.dart';

import '../domain/body/creature_body.dart';
import '../domain/creature_family.dart';
import '../domain/creature_genome.dart';

/// Malla facetada con pesos de skinning, como arreglos planos
/// (`criaturas.md` §4.6). Cada vértice va pegado a **una** articulación:
/// los anillos de cada eslabón se mueven rígidos y los triángulos entre
/// dos anillos se estiran, así que el cuerpo se dobla sin costuras.
class SkinnedArrays {
  final List<double> _p = [], _n = [], _c = [];
  final List<int> _j = [];

  int get vertexCount => _j.length;
  int get triangleCount => _j.length ~/ 3;

  /// Un triángulo (antihorario visto desde afuera) con la articulación
  /// de cada vértice.
  void tri(
    Vector3 a,
    Vector3 b,
    Vector3 c,
    Vector3 ca,
    Vector3 cb,
    Vector3 cc,
    int ja,
    int jb,
    int jc,
  ) {
    final n = (b - a).cross(c - a);
    if (n.length2 < 1e-16) return;
    n.normalize();
    for (final (v, col, j) in [(a, ca, ja), (b, cb, jb), (c, cc, jc)]) {
      _p.addAll([v.x, v.y, v.z]);
      _n.addAll([n.x, n.y, n.z]);
      _c.addAll([col.x, col.y, col.z]);
      _j.add(j);
    }
  }

  /// Como [tri], pero lo da vuelta si su cara mira hacia [inside].
  void triOut(
    Vector3 inside,
    Vector3 a,
    Vector3 b,
    Vector3 c,
    Vector3 col,
    int j, {
    Vector3? colB,
  }) {
    final n = (b - a).cross(c - a);
    final mid = (a + b + c) / 3;
    final cb = colB ?? col;
    if (n.dot(mid - inside) >= 0) {
      tri(a, b, c, col, cb, cb, j, j, j);
    } else {
      tri(a, c, b, col, cb, cb, j, j, j);
    }
  }

  /// Por las dos caras (aletas, orejas, alas de manta).
  void tri2(Vector3 a, Vector3 b, Vector3 c, Vector3 col, int ja, int jb, int jc) {
    tri(a, b, c, col, col, col, ja, jb, jc);
    final back = col * 0.8;
    tri(a, c, b, back, back, back, ja, jc, jb);
  }

  /// Vértices intercalados como los quiere `SkinnedGeometry` de
  /// `flutter_scene`: posición 3, normal 3, uv 2, uv1 2, color 4,
  /// tangente 4, articulaciones 4, pesos 4 (26 floats).
  Float32List interleaved() {
    final out = Float32List(vertexCount * 26);
    for (var v = 0; v < vertexCount; v++) {
      final o = v * 26;
      out[o] = _p[v * 3];
      out[o + 1] = _p[v * 3 + 1];
      out[o + 2] = _p[v * 3 + 2];
      out[o + 3] = _n[v * 3];
      out[o + 4] = _n[v * 3 + 1];
      out[o + 5] = _n[v * 3 + 2];
      // uv y uv1 en 0.
      out[o + 10] = _c[v * 3];
      out[o + 11] = _c[v * 3 + 1];
      out[o + 12] = _c[v * 3 + 2];
      out[o + 13] = 1;
      out[o + 14] = 1; // tangente cualquiera (sin mapas de normales)
      out[o + 17] = 1;
      out[o + 18] = _j[v].toDouble();
      out[o + 22] = 1; // un solo peso
    }
    return out;
  }

  /// Índices 0..n−1 (cada triángulo tiene sus vértices: facetado).
  TypedData indices() => vertexCount < 65536
      ? Uint16List.fromList(List.generate(vertexCount, (i) => i))
      : Uint32List.fromList(List.generate(vertexCount, (i) => i));

  /// Articulación de cada vértice (para los tests).
  List<int> get jointOfVertex => _j;
  List<double> get positions => _p;
}

/// La malla de una criatura, armada desde su genoma y la pose de reposo de
/// su cuerpo (`criaturas.md` §4.6). Sin motor gráfico: corre en un
/// isolate y se prueba con `flutter test`.
class CreatureMesh {
  CreatureMesh(this.genome, {this.reduced = false})
    : body = CreatureBody(genome, reduced: reduced) {
    _sides = reduced ? 5 : 7;
    _build();
  }

  final CreatureGenome genome;
  final bool reduced;

  /// El cuerpo en reposo (en el origen, mirando a +Z): de él salen los
  /// marcos de reposo (las matrices de bind).
  final CreatureBody body;

  final SkinnedArrays main = SkinnedArrays();

  /// Partes que brillan (faroles de las colas, marcas, ojos).
  final SkinnedArrays glow = SkinnedArrays();

  late final int _sides;

  /// Marcos de reposo (12 floats por articulación).
  Float64List get restFrames => body.frames;

  // ── Colores ─────────────────────────────────────────────────────────

  Vector3 _col(int hex) => _tint(
    Vector3(
      ((hex >> 16) & 255) / 255,
      ((hex >> 8) & 255) / 255,
      (hex & 255) / 255,
    ),
  );

  Vector3 _tint(Vector3 c) {
    // Rotación de tono alrededor del eje gris (como las aves).
    final a = genome.hueShift * 2 * math.pi;
    final k = Vector3.all(1 / math.sqrt(3));
    final cos = math.cos(a), sin = math.sin(a);
    final out = c * cos + k.cross(c) * sin + k * (k.dot(c) * (1 - cos));
    return Vector3(
      out.x.clamp(0.0, 1.0),
      out.y.clamp(0.0, 1.0),
      out.z.clamp(0.0, 1.0),
    );
  }

  late final Vector3 _base = _col(genome.palette.base);
  late final Vector3 _belly = _col(genome.palette.belly);
  late final Vector3 _marks = _col(genome.palette.marks);
  late final Vector3 _eye = _col(genome.palette.eye);
  late final Vector3 _glowCol = _col(
    genome.palette.glow ?? genome.palette.marks,
  );

  /// Color de piel en un punto: degradé lomo-vientre y patrón (§2.3).
  /// [s] va de 0 (cabeza) a 1 (cola); [up] de −1 (vientre) a 1 (lomo).
  Vector3 _skin(double s, double up, double around) {
    final belly = ((0.2 - up) * 2).clamp(0.0, 1.0);
    var c = _base * (1 - belly) + _belly * belly;
    final ph = genome.patternPhase;
    final mark = switch (genome.species.pattern) {
      SkinPattern.gradient => false,
      SkinPattern.stripes => up > -0.2 && ((s * 9 + ph) % 1) < 0.35,
      SkinPattern.spots =>
        up > 0 &&
            math.sin(s * 23 + ph * 6) * math.sin(around * 3 + ph * 4) > 0.55,
      SkinPattern.rings => ((s * 5 + ph) % 1) < 0.22 && s > 0.6,
      // Marcas rojas de santuario: en la cara y en los hombros.
      SkinPattern.shrineMarks => up > 0.3 && (s < 0.12 || (s > 0.3 && s < 0.38)),
      // Bandas en zigzag (motivo del arrecife).
      SkinPattern.zigzagBands =>
        up > 0.1 && (((s * 6 + (around.abs() * 0.3)) + ph) % 1) < 0.25,
    };
    if (mark) c = _marks.clone();
    // Un poco de luz propia por cara (como las aves) la da el material.
    return c;
  }

  // ── Armado ──────────────────────────────────────────────────────────

  Vector3 _framePos(int j) {
    final f = restFrames;
    return Vector3(f[j * 12], f[j * 12 + 1], f[j * 12 + 2]);
  }

  /// Punto local (x, y, z) del marco [j] a coordenadas de reposo.
  Vector3 _local(int j, double x, double y, double z) {
    final f = restFrames;
    final o = j * 12;
    return Vector3(
      f[o] + f[o + 3] * x + f[o + 6] * y + f[o + 9] * z,
      f[o + 1] + f[o + 4] * x + f[o + 7] * y + f[o + 10] * z,
      f[o + 2] + f[o + 5] * x + f[o + 8] * y + f[o + 11] * z,
    );
  }

  void _build() {
    final joints = body.joints;
    final n = body.spine.count;
    final sp = genome.species;
    final headJ = joints.indexWhere((j) => j.kind == JointKind.head);

    // Columna: un anillo por eslabón, tubos entre anillos.
    final rings = <List<Vector3>>[];
    for (var i = 0; i < n; i++) {
      final r = body.spine.radii[i];
      final flat = sp.plan == BodyPlan.manta ? 0.45 : 0.92;
      rings.add([
        for (var k = 0; k < _sides; k++)
          () {
            final a = k / _sides * 2 * math.pi;
            return _local(i, math.sin(a) * r, math.cos(a) * r * flat, 0);
          }(),
      ]);
    }
    for (var i = 0; i + 1 < n; i++) {
      _tube(rings[i], rings[i + 1], i, i + 1, i / (n - 1), (i + 1) / (n - 1));
    }
    _cap(rings[n - 1], n - 1, _framePos(n - 1), back: true);

    _head(headJ);

    // Colas.
    for (var t = 0; t < sp.tailCount; t++) {
      final ids = [
        for (var k = 0; k < joints.length; k++)
          if (joints[k].kind == JointKind.tail && joints[k].chain == t) k,
      ];
      var prevRing = _ring(n - 1, body.spine.radii[n - 1] * 0.55, 5);
      var prevJ = n - 1;
      for (var k = 0; k < ids.length; k++) {
        final j = ids[k];
        final f = 1 - (k + 1) / (ids.length + 1);
        var r = body.tails[t].radii[k + 1];
        if (sp.tailTip == TailTip.tuft && k == ids.length - 1) r *= 2.2;
        if (sp.tailTip == TailTip.lantern) r *= 1 + 0.9 * (1 - f); // se abre
        final ring = _ring(j, r, 5);
        _tube(prevRing, ring, prevJ, j, 1.0, 1.0, tail: true);
        prevRing = ring;
        prevJ = j;
      }
      final tip = _framePos(prevJ);
      if (sp.tailTip == TailTip.lantern) {
        // Farol de fuego frío: brilla.
        _octa(glow, tip, body.tails[t].radii.first * 0.6, _glowCol, prevJ);
        _cap(prevRing, prevJ, tip, back: true, into: glow, color: _glowCol);
      } else {
        _cap(prevRing, prevJ, tip, back: true);
      }
    }

    // Patas.
    for (var l = 0; l < body.feet.length; l++) {
      final thigh = joints.indexWhere(
        (j) => j.kind == JointKind.thigh && j.chain == l,
      );
      final shin = thigh + 1;
      final hip = _framePos(thigh), knee = _framePos(shin);
      final foot = body.feet[l].planted;
      final w = genome.legLength * genome.species.legThickness / 0.8 * 1.2;
      _limb(hip, knee, w, w * 0.8, thigh, thigh);
      _limb(knee, foot, w * 0.8, w * 0.6, shin, shin);
      // Pie: una cuña chata hacia adelante.
      final fwd = Vector3(0, 0, 1);
      final toe = foot + fwd * (w * 1.6);
      final l0 = foot + Vector3(-w * 0.7, 0.002, 0);
      final r0 = foot + Vector3(w * 0.7, 0.002, 0);
      final top = foot + Vector3(0, w * 0.9, -w * 0.2);
      final c = _base * 0.8;
      main.tri(l0, toe, top, c, c, c, shin, shin, shin);
      main.tri(toe, r0, top, c, c, c, shin, shin, shin);
      main.tri(r0, l0, top, c, c, c, shin, shin, shin);
    }

    // Alas de manta: una hoja de la columna a cada articulación del ala.
    if (sp.plan == BodyPlan.manta) {
      for (final side in [-1, 1]) {
        final ids = [
          for (var k = 0; k < joints.length; k++)
            if (joints[k].kind == JointKind.wing && joints[k].side == side) k,
        ];
        final front = _framePos(0), mid = _framePos(1), back = _framePos(2);
        final roots = [front, mid, mid, back];
        final rootJ = [0, 1, 1, 2];
        var prevInner = mid, prevJ = 1;
        for (var k = 0; k < ids.length; k++) {
          final p = _framePos(ids[k]);
          final shade = k.isEven ? _base : _base * 0.9;
          // Frente y atrás del ala hacia la punta.
          main.tri2(roots[0], prevInner, p, shade, rootJ[0], prevJ, ids[k]);
          main.tri2(prevInner, roots[3], p, shade * 0.95, prevJ, rootJ[3], ids[k]);
          prevInner = p;
          prevJ = ids[k];
        }
      }
    }

    // Aletas (peces y guardián): triángulos sobre el lomo.
    if (sp.finCount > 0) {
      for (var f = 0; f < sp.finCount; f++) {
        final i = sp.plan == BodyPlan.fish
            ? (f == 0 ? n ~/ 2 : n - 1)
            : 1 + (f * (n - 2) ~/ sp.finCount);
        final r = body.spine.radii[i];
        final a = _local(i, 0, r * 0.8, r * 0.6);
        final b = _local(i, 0, r * 0.8, -r * 1.2);
        final c = _local(math.min(n - 1, i + 1), 0, r * 2.4, -r * 0.4);
        main.tri2(a, b, c, _marks, i, i, math.min(n - 1, i + 1));
      }
      if (sp.plan == BodyPlan.fish) {
        // Cola de pez: una aleta vertical al final.
        final last = n - 1;
        final r = body.spine.radii[last] * 3;
        main.tri2(
          _local(last, 0, 0, 0),
          _local(last, 0, r, -r * 1.2),
          _local(last, 0, -r, -r * 1.2),
          _marks,
          last,
          last,
          last,
        );
      }
    }
  }

  List<Vector3> _ring(int j, double r, int sides) => [
    for (var k = 0; k < sides; k++)
      () {
        final a = k / sides * 2 * math.pi;
        return _local(j, math.sin(a) * r, math.cos(a) * r, 0);
      }(),
  ];

  /// Tubo entre dos anillos (pueden tener distinta cantidad de lados).
  void _tube(
    List<Vector3> a,
    List<Vector3> b,
    int ja,
    int jb,
    double sa,
    double sb, {
    bool tail = false,
  }) {
    final na = a.length, nb = b.length;
    final steps = math.max(na, nb);
    for (var k = 0; k < steps; k++) {
      final a0 = a[k * na ~/ steps], a1 = a[((k + 1) * na ~/ steps) % na];
      final b0 = b[k * nb ~/ steps], b1 = b[((k + 1) * nb ~/ steps) % nb];
      final ang = (k + 0.5) / steps * 2 * math.pi;
      final up = math.cos(ang);
      final ca = tail ? _base : _skin(sa, up, ang);
      final cb = tail ? _base : _skin(sb, up, ang);
      // Orden para que la normal apunte afuera (el anillo b va atrás).
      main.tri(a0, a1, b0, ca, ca, cb, ja, ja, jb);
      main.tri(a1, b1, b0, ca, cb, cb, ja, jb, jb);
    }
  }

  void _cap(
    List<Vector3> ring,
    int j,
    Vector3 center, {
    bool back = false,
    SkinnedArrays? into,
    Vector3? color,
  }) {
    final m = into ?? main;
    final c = color ?? _base;
    final tip = center + (_local(j, 0, 0, back ? -1 : 1) - center) *
        (body.spine.radii.last * 0.3);
    // Centro un poco hacia adentro para orientar las caras.
    center = center + (center - tip);
    for (var k = 0; k < ring.length; k++) {
      final a = ring[k], b = ring[(k + 1) % ring.length];
      m.triOut(center, a, b, tip, c, j);
    }
  }

  void _limb(Vector3 from, Vector3 to, double r0, double r1, int j0, int j1) {
    final axis = to - from;
    if (axis.length2 < 1e-10) return;
    final dir = axis.normalized();
    var side = dir.cross(Vector3(0, 0, 1));
    if (side.length2 < 1e-6) side = dir.cross(Vector3(1, 0, 0));
    side.normalize();
    final other = dir.cross(side)..normalize();
    const sides = 5;
    final ra = [
      for (var k = 0; k < sides; k++)
        from +
            side * (math.cos(k / sides * 2 * math.pi) * r0) +
            other * (math.sin(k / sides * 2 * math.pi) * r0),
    ];
    final rb = [
      for (var k = 0; k < sides; k++)
        to +
            side * (math.cos(k / sides * 2 * math.pi) * r1) +
            other * (math.sin(k / sides * 2 * math.pi) * r1),
    ];
    for (var k = 0; k < sides; k++) {
      final a0 = ra[k], a1 = ra[(k + 1) % sides];
      final b0 = rb[k], b1 = rb[(k + 1) % sides];
      final c = k.isEven ? _base : _base * 0.9;
      main.tri(a0, a1, b0, c, c, c, j0, j0, j1);
      main.tri(a1, b1, b0, c, c, c, j0, j1, j1);
    }
  }

  void _octa(SkinnedArrays m, Vector3 c, double r, Vector3 col, int j) {
    final px = c + Vector3(r, 0, 0), nx = c - Vector3(r, 0, 0);
    final py = c + Vector3(0, r * 1.4, 0), ny = c - Vector3(0, r, 0);
    final pz = c + Vector3(0, 0, r), nz = c - Vector3(0, 0, r);
    for (final (a, b) in [(px, pz), (pz, nx), (nx, nz), (nz, px)]) {
      m.triOut(c, a, b, py, col, j);
      m.triOut(c, b, a, ny, col * 0.8, j);
    }
  }

  /// Cabeza: cráneo, hocico, orejas, ojos y bigotes, en el marco de la
  /// articulación de la cabeza (+Z adelante).
  void _head(int j) {
    final sp = genome.species;
    final r = body.spine.radii[0] * 1.15;
    final s = genome.size;
    // Cráneo: un octaedro estirado y facetado de 8 caras más 4 de mejilla.
    final top = _local(j, 0, r * 1.0, 0);
    final chin = _local(j, 0, -r * 0.8, r * 0.1);
    final back = _local(j, 0, r * 0.1, -r * 1.0);
    final left = _local(j, -r * 0.95, 0, 0);
    final right = _local(j, r * 0.95, 0, 0);
    final snoutLen = math.max(r * 0.6, sp.snout * s * 0.5);
    final nose = _local(j, 0, -r * 0.1, r + snoutLen);
    final cheekL = _local(j, -r * 0.55, -r * 0.3, r * 0.7);
    final cheekR = _local(j, r * 0.55, -r * 0.3, r * 0.7);
    final brow = _local(j, 0, r * 0.55, r * 0.8);
    final skull = _skin(0.02, 0.8, 0), jaw = _skin(0.02, -0.8, 0);
    final face = sp.pattern == SkinPattern.shrineMarks ? _marks : skull;
    final inside = _local(j, 0, 0, r * 0.3);
    void t(Vector3 a, Vector3 b, Vector3 c, Vector3 col) =>
        main.triOut(inside, a, b, c, col, j);
    t(top, brow, left, skull);
    t(top, right, brow, skull);
    t(top, left, back, skull);
    t(top, back, right, skull);
    t(chin, left, back, jaw);
    t(chin, back, right, jaw);
    t(brow, nose, cheekL, face);
    t(brow, cheekR, nose, face);
    t(brow, cheekL, left, skull);
    t(brow, right, cheekR, skull);
    t(cheekL, nose, chin, jaw);
    t(nose, cheekR, chin, jaw);
    t(cheekL, chin, left, jaw);
    t(cheekR, right, chin, jaw);

    // Ojos: dos rombos chicos a los lados del ceño.
    final er = r * 0.22 * (sp.plan == BodyPlan.biped ? 1.8 : 1.0);
    for (final side in [-1.0, 1.0]) {
      final c = _local(j, side * r * 0.62, r * 0.28, r * 0.62);
      final out = _local(j, side * 1, 0, 0) - _framePos(j);
      _diamond(c + out * (er * 0.4), er, _eye, j);
    }

    // Orejas.
    if (sp.ears != EarStyle.none) {
      for (final side in [-1.0, 1.0]) {
        final base0 = _local(j, side * r * 0.25, r * 0.85, -r * 0.1);
        final base1 = _local(j, side * r * 0.8, r * 0.55, -r * 0.3);
        final h = switch (sp.ears) {
          EarStyle.pointed => r * 1.5,
          EarStyle.round => r * 0.7,
          EarStyle.droopy => r * 0.9,
          EarStyle.none => 0.0,
        };
        final tipY = sp.ears == EarStyle.droopy ? r * 0.2 : r * 0.85 + h;
        final tipX = sp.ears == EarStyle.droopy ? r * 1.3 : r * 0.6;
        final tip = _local(j, side * tipX, tipY, -r * 0.35);
        final inner = sp.pattern == SkinPattern.shrineMarks ? _marks : _belly;
        main.tri2(base0, base1, tip, side < 0 ? _base : _base * 0.95, j, j, j);
        final mid0 = base0 * 0.7 + tip * 0.3, mid1 = base1 * 0.7 + tip * 0.3;
        final fwd = _local(j, 0, 0, r * 0.02) - _framePos(j);
        main.tri(mid0 + fwd, mid1 + fwd, tip + fwd, inner, inner, inner, j, j, j);
      }
    }

    // Bigotes: hilos finos (triángulos delgados) desde el hocico.
    for (var w = 0; w < sp.whiskers; w++) {
      final side = w.isEven ? -1.0 : 1.0;
      final row = (w ~/ 2) * 0.15;
      final a = _local(j, side * r * 0.3, -r * 0.05 - row * r, r + snoutLen * 0.7);
      final b = _local(j, side * r * 0.3, -r * 0.0 - row * r, r + snoutLen * 0.75);
      final c = _local(j, side * r * 1.6, -r * 0.3 - row * r, r + snoutLen * 0.2);
      main.tri2(a, b, c, _belly, j, j, j);
    }

    // Marcas que brillan (zorros de farol, guardián): una gota en la frente.
    if (genome.palette.glow != null && sp.plan != BodyPlan.biped) {
      _diamond(_local(j, 0, r * 0.75, r * 0.55), r * 0.18, _glowCol, j, into: glow);
    } else if (sp.plan == BodyPlan.biped) {
      // Brote: la cabeza entera brilla un poco al atardecer.
      _diamond(_local(j, 0, r * 1.0, 0), r * 0.25, _glowCol, j, into: glow);
    }
  }

  void _diamond(
    Vector3 c,
    double r,
    Vector3 col,
    int j, {
    SkinnedArrays? into,
  }) {
    final m = into ?? main;
    final pts = [
      c + Vector3(r, 0, 0),
      c + Vector3(0, r, 0),
      c + Vector3(-r, 0, 0),
      c + Vector3(0, -r, 0),
    ];
    final f = c + Vector3(0, 0, r * 0.8), b = c - Vector3(0, 0, r * 0.8);
    for (var k = 0; k < 4; k++) {
      final a = pts[k], d = pts[(k + 1) % 4];
      m.triOut(c, a, d, f, col, j);
      m.triOut(c, d, a, b, col * 0.7, j);
    }
  }
}
