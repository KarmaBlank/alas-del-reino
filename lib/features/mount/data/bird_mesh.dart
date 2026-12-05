import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

import '../domain/bird_genome.dart';
import 'mesh_arrays.dart';

/// Una parte del ave que se mueve sola (gira en su pivote): su malla
/// normal y, si la paleta brilla, la de las plumas encendidas.
class BirdPart {
  BirdPart(this.pivot);

  /// Dónde va el pivote, en el cuerpo del ave (escala 1).
  final Vector3 pivot;
  final MeshArrays main = MeshArrays();
  final MeshArrays glow = MeshArrays();
}

/// Las mallas del ave, armadas desde su genoma (`mount.md` §13.2), a
/// escala 1 (el modelo escala todo por [BirdGenome.size]).
///
/// Convención: +Z adelante, +Y arriba, +X derecha. Lados: índice 0
/// izquierda, 1 derecha.
class BirdMesh {
  BirdMesh(this.genome) {
    _build();
  }

  final BirdGenome genome;

  late final BirdPart body, neck, head, tail;
  final List<BirdPart> arms = [], hands = [], legs = [];

  /// Largo del brazo y de la mano del ala (escala 1).
  double get armLength => 0.7 * genome.wingLength;
  double get handLength => 0.45 * genome.wingLength;

  /// Dónde termina el cuello (pivote de la cabeza, relativo al cuello).
  late final Vector3 headPivot;

  Vector3 _t(Vector3 c) => genome.tint(c);
  BirdPalette get _pal => genome.palette;

  void _build() {
    final p = genome.plumpness;
    body = BirdPart(Vector3.zero());
    _ellipsoid(
      body.main,
      Vector3.zero(),
      Vector3(0.36 * p, 0.33 * p, 0.56),
      (n) => _mix(
        _t(_pal.back),
        _t(_pal.belly),
        (0.5 - n.y * 0.8 + math.max(0, n.z) * 0.4).clamp(0.0, 1.0),
      ),
    );
    // Plumas del lomo en escamas, hacia atrás (como la referencia).
    for (var row = 0; row < 4; row++) {
      final z = 0.34 - row * 0.17;
      final count = 5 - (row == 3 ? 1 : 0);
      for (var k = 0; k < count; k++) {
        final x = (k - (count - 1) / 2) * 0.1 + (row.isOdd ? 0.05 : 0);
        final y = 0.33 * p * math.sqrt(
              math.max(0.05, 1 - _sq(x / (0.36 * p)) - _sq(z / 0.56)),
            ) +
            0.01;
        _feather(
          body.main,
          base: Vector3(x, y, z),
          dir: Vector3(x * 0.6, -0.35, -1),
          up: Vector3(x, 1, 0),
          length: 0.26,
          width: 0.12,
          root: _mix(_t(_pal.coverts), _t(_pal.back), 0.4),
          tip: _t(_pal.back) * 0.85,
        );
      }
    }

    // Cuello con collar de plumas.
    neck = BirdPart(Vector3(0, 0.15, 0.4));
    final neckDir = Vector3(0, 0.62, 0.78).normalized();
    final neckLen = 0.3 * genome.neckLength;
    _frustum(
      neck.main,
      Vector3.zero(),
      neckDir * neckLen,
      0.17,
      0.12,
      _t(_pal.head) * 0.9,
      _t(_pal.head),
    );
    for (var k = 0; k < 10; k++) {
      final a = k / 10 * 2 * math.pi;
      final out = Vector3(math.sin(a), math.cos(a) * 0.8 + 0.2, 0);
      _feather(
        neck.main,
        base: neckDir * (neckLen * 0.45) + out * 0.13,
        dir: Vector3(out.x * 0.5, out.y * 0.3 - 0.2, -1),
        up: out,
        length: 0.24,
        width: 0.11,
        root: _t(_pal.head),
        tip: _mix(_t(_pal.head), _t(_pal.back), 0.6),
      );
    }
    headPivot = neckDir * neckLen;

    head = BirdPart(Vector3.zero());
    _buildHead(head);

    // Alas.
    for (final side in [-1.0, 1.0]) {
      final arm = BirdPart(Vector3(side * 0.27, 0.14, 0.12));
      final hand = BirdPart(Vector3(side * armLength, 0, 0));
      _buildArm(arm.main, side);
      _buildHand(hand, side);
      arms.add(arm);
      hands.add(hand);
    }

    tail = BirdPart(Vector3(0, 0.06, -0.5));
    _buildTail(tail);

    for (final side in [-1.0, 1.0]) {
      final leg = BirdPart(Vector3(side * 0.15, -0.22, 0.04));
      _buildLeg(leg.main);
      legs.add(leg);
    }
  }

  void _buildHead(BirdPart part) {
    final m = part.main;
    _ellipsoid(
      m,
      Vector3(0, 0.03, 0.04),
      Vector3(0.13, 0.13, 0.18),
      (n) => _mix(_t(_pal.head), _t(_pal.belly), (-n.y * 0.6).clamp(0.0, 0.5)),
    );
    // Pico ganchudo: anillos que avanzan y se curvan hacia abajo.
    final beak = _t(_pal.beak);
    const steps = 6;
    final hook = genome.beakHook;
    Vector3 center(double t) =>
        Vector3(0, 0.0 - 0.13 * t * t * hook, 0.17 + 0.2 * t);
    List<Vector3> ring(double t) {
      final c = center(t);
      final w = 0.065 * math.pow(1 - t, 0.8).toDouble() + 0.004;
      final h = 0.06 * math.pow(1 - t, 0.8).toDouble() + 0.004;
      return [
        for (var k = 0; k < 6; k++)
          c +
              Vector3(
                math.cos(k / 6 * 2 * math.pi) * w,
                math.sin(k / 6 * 2 * math.pi) * h,
                0,
              ),
      ];
    }

    var prev = ring(0);
    for (var s = 1; s <= steps; s++) {
      final next = ring(s / steps);
      final col = _mix(beak, beak * 0.55, s / steps);
      final axis = (center((s - 0.5) / steps));
      for (var k = 0; k < 6; k++) {
        final k2 = (k + 1) % 6;
        final out = (prev[k] + prev[k2] + next[k] + next[k2]) * 0.25 - axis;
        _triFacing(m, prev[k], prev[k2], next[k2], col, out);
        _triFacing(m, prev[k], next[k2], next[k], col, out);
      }
      prev = next;
    }
    // Punta cerrada.
    final end = center(1.0) + Vector3(0, -0.012, 0.01);
    for (var k = 0; k < 6; k++) {
      _triFacing(m, prev[k], prev[(k + 1) % 6], end, beak * 0.5,
          prev[k] - center(1.0) + Vector3(0, 0, 0.01));
    }
    // Cejas marcadas (mirada de rapaz) y ojos.
    for (final side in [-1.0, 1.0]) {
      final eye = Vector3(side * 0.112, 0.055, 0.1);
      _octa(m, eye, 0.03, _t(_pal.eye));
      final brow = _t(_pal.head) * 0.55;
      final a = eye + Vector3(side * 0.02, 0.045, -0.06);
      final b = eye + Vector3(side * 0.025, 0.035, 0.05);
      final c = eye + Vector3(side * -0.04, 0.07, 0.0);
      _triFacing(m, a, b, c, brow, Vector3(side * 0.6, 1, 0));
      _triFacing(m, a, c, b, brow * 0.8, Vector3(-side * 0.6, -1, 0));
    }
    // Penacho.
    final crestCol = _t(_pal.tip);
    switch (genome.crest) {
      case CrestStyle.none:
        break;
      case CrestStyle.plume:
        for (var k = 0; k < 5; k++) {
          final x = (k - 2) * 0.03;
          _feather(
            genome.palette.glow ? part.glow : m,
            base: Vector3(x, 0.13, -0.02),
            dir: Vector3(x * 1.5, 0.55 - (k - 2).abs() * 0.1, -1),
            up: Vector3(0, 1, 0.3),
            length: 0.26 + (2 - (k - 2).abs()) * 0.07,
            width: 0.06,
            root: _t(_pal.head),
            tip: crestCol,
          );
        }
      case CrestStyle.twin:
        for (final side in [-1.0, 1.0]) {
          _feather(
            genome.palette.glow ? part.glow : m,
            base: Vector3(side * 0.05, 0.1, -0.06),
            dir: Vector3(side * 0.25, 0.2, -1),
            up: Vector3(0, 1, 0),
            length: 0.38,
            width: 0.055,
            root: _t(_pal.head),
            tip: crestCol,
          );
        }
    }
  }

  void _buildArm(MeshArrays m, double side) {
    final la = armLength;
    // Borde de ataque (hueso cubierto de plumas cortas).
    _bar(m, side, 0, la, 0.12, 0.07, _t(_pal.coverts));
    void row(int n, double z, double y, double len, double width,
        Vector3 root, Vector3 tip, {double grow = 0}) {
      for (var k = 0; k < n; k++) {
        final f = (k + 0.5) / n;
        final x = side * (0.04 + f * (la - 0.04));
        _feather(
          m,
          base: Vector3(x, y, z),
          dir: Vector3(side * (0.08 + 0.15 * f), -0.03, -1),
          up: Vector3(0, 1, 0),
          length: len * (1 + grow * f),
          width: width,
          root: root,
          tip: tip,
        );
      }
    }

    // De abajo hacia arriba: secundarias, coberteras grandes, chicas.
    row(9, -0.05, -0.012, 0.58, 0.13, _t(_pal.flight), _tipCol(), grow: 0.1);
    row(8, -0.01, 0.008, 0.34, 0.12, _mix(_t(_pal.coverts), _t(_pal.flight), 0.5),
        _t(_pal.flight));
    row(7, 0.04, 0.026, 0.2, 0.1, _t(_pal.coverts), _t(_pal.coverts) * 1.1);
  }

  void _buildHand(BirdPart part, double side) {
    final m = part.main;
    final lh = handLength;
    final wl = genome.wingLength;
    _bar(m, side, 0, lh, 0.1, 0.055, _t(_pal.coverts));
    // Primarias: dedos que se abren hacia la punta.
    const n = 8;
    for (var k = 0; k < n; k++) {
      final f = k / (n - 1);
      final a = 0.2 + 1.05 * math.pow(f, 1.3).toDouble();
      _feather(
        genome.palette.glow && f > 0.4 ? part.glow : m,
        base: Vector3(side * (0.03 + f * (lh - 0.02)), -0.01 + f * 0.004, -0.03),
        dir: Vector3(side * math.sin(a), -0.04, -math.cos(a)),
        up: Vector3(0, 1, 0),
        length: (0.6 + 0.28 * f) * wl,
        width: 0.11 - 0.02 * f,
        root: _t(_pal.flight),
        tip: _tipCol(),
      );
    }
    for (var k = 0; k < 5; k++) {
      final f = (k + 0.5) / 5;
      _feather(
        m,
        base: Vector3(side * f * lh, 0.02, 0.03),
        dir: Vector3(side * (0.25 + 0.4 * f), -0.03, -1),
        up: Vector3(0, 1, 0),
        length: 0.24,
        width: 0.1,
        root: _t(_pal.coverts),
        tip: _mix(_t(_pal.coverts), _t(_pal.flight), 0.5),
      );
    }
  }

  void _buildTail(BirdPart part) {
    final tl = genome.tailLength;
    const n = 9;
    for (var k = 0; k < n; k++) {
      final f = k / (n - 1) - 0.5;
      _feather(
        part.main,
        base: Vector3(f * 0.2, 0.01 - f.abs() * 0.02, 0.05),
        dir: Vector3(math.sin(f * 1.0), 0, -math.cos(f * 1.0)),
        up: Vector3(0, 1, 0),
        length: 0.6 * tl * (1 - f.abs() * 0.3),
        width: 0.14,
        root: _t(_pal.back),
        tip: _tipCol(),
      );
    }
    // Coberteras de la cola.
    for (var k = 0; k < 5; k++) {
      final f = k / 4 - 0.5;
      _feather(
        part.main,
        base: Vector3(f * 0.18, 0.04, 0.14),
        dir: Vector3(f * 0.4, -0.05, -1),
        up: Vector3(0, 1, 0),
        length: 0.3,
        width: 0.12,
        root: _t(_pal.back),
        tip: _t(_pal.coverts),
      );
    }
    if (genome.tail == TailStyle.streamers) {
      for (final side in [-1.0, 1.0]) {
        _feather(
          genome.palette.glow ? part.glow : part.main,
          base: Vector3(side * 0.04, 0.0, 0.05),
          dir: Vector3(side * 0.12, -0.08, -1),
          up: Vector3(0, 1, 0),
          length: 0.95 * tl,
          width: 0.09,
          root: _t(_pal.coverts),
          tip: _t(_pal.tip),
        );
      }
    }
  }

  void _buildLeg(MeshArrays m) {
    final yellow = _t(_pal.beak);
    // "Pantalón" de plumas.
    _frustum(m, Vector3.zero(), Vector3(0, -0.17, 0.01), 0.085, 0.055,
        _t(_pal.belly), _t(_pal.belly) * 0.9);
    // Tarso escamoso.
    _frustum(m, Vector3(0, -0.16, 0.01), Vector3(0, -0.31, 0.02), 0.032,
        0.028, yellow, yellow * 0.85);
    // Dedos con garras.
    final talon = Vector3(0.12, 0.1, 0.1);
    for (final a in [-0.45, 0.0, 0.45, math.pi]) {
      final d = Vector3(math.sin(a), 0, math.cos(a));
      final from = Vector3(0, -0.32, 0.02);
      final to = from + d * 0.11 + Vector3(0, -0.01, 0);
      _frustum(m, from, to, 0.02, 0.012, yellow, yellow * 0.8);
      _frustum(m, to, to + d * 0.03 + Vector3(0, -0.02, 0), 0.012, 0.002,
          talon, talon);
    }
  }

  Vector3 _tipCol() {
    final tip = _t(_pal.tip);
    return genome.bands == 0 ? tip : tip * (1 - 0.2 * genome.bands);
  }

  // ── Primitivas ────────────────────────────────────────────────────────

  /// Una pluma facetada: contorno de lanza con un nervio central alzado.
  void _feather(
    MeshArrays m, {
    required Vector3 base,
    required Vector3 dir,
    required Vector3 up,
    required double length,
    required double width,
    required Vector3 root,
    required Vector3 tip,
  }) {
    final d = dir.normalized();
    var side = d.cross(up);
    if (side.length2 < 1e-8) side = d.cross(Vector3(1, 0, 0));
    side.normalize();
    final n = side.cross(d)..normalize(); // "arriba" de la pluma
    final w = width / 2;
    Vector3 at(double along, double across, [double lift = 0]) =>
        base + d * (length * along) + side * (w * across) + n * lift;
    Vector3 col(double f) => _mix(root, tip, math.pow(f, 1.2).toDouble());
    final pts = [
      (at(0, 0), 0.0),
      (at(0.3, 1), 0.3),
      (at(0.75, 0.85), 0.75),
      (at(1, 0), 1.0),
      (at(0.75, -0.85), 0.75),
      (at(0.3, -1), 0.3),
    ];
    final ridge = at(0.45, 0, width * 0.16);
    final under = at(0.45, 0, -width * 0.04);
    for (var k = 0; k < pts.length; k++) {
      final (a, fa) = pts[k];
      final (b, fb) = pts[(k + 1) % pts.length];
      _triFacing(m, a, b, ridge, col(fa), n, cb: col(fb), cc: col(0.45) * 1.08);
      _triFacing(m, a, b, under, col(fa) * 0.7, -n,
          cb: col(fb) * 0.7, cc: col(0.45) * 0.7);
    }
  }

  void _triFacing(MeshArrays m, Vector3 a, Vector3 b, Vector3 c, Vector3 ca,
      Vector3 want, {Vector3? cb, Vector3? cc}) {
    final n = (b - a).cross(c - a);
    if (n.dot(want) >= 0) {
      m.tri(a, b, c, ca, cb ?? ca, cc ?? ca);
    } else {
      m.tri(a, c, b, ca, cc ?? ca, cb ?? ca);
    }
  }

  void _frustum(MeshArrays m, Vector3 from, Vector3 to, double r0, double r1,
      Vector3 c0, Vector3 c1) {
    const sides = 7;
    final axis = (to - from).normalized();
    var u = axis.cross(Vector3(1, 0, 0));
    if (u.length2 < 1e-6) u = axis.cross(Vector3(0, 0, 1));
    u.normalize();
    final v = axis.cross(u)..normalize();
    Vector3 ring(Vector3 c, double r, int k) {
      final a = k / sides * 2 * math.pi;
      return c + u * (math.cos(a) * r) + v * (math.sin(a) * r);
    }

    for (var k = 0; k < sides; k++) {
      final a0 = ring(from, r0, k), a1 = ring(from, r0, k + 1);
      final b0 = ring(to, r1, k), b1 = ring(to, r1, k + 1);
      final mid = (a0 + a1 + b0 + b1) * 0.25;
      final t = (mid - from).dot(axis);
      final out = mid - (from + axis * t);
      _triFacing(m, a0, a1, b1, c0, out, cb: c0, cc: c1);
      _triFacing(m, a0, b1, b0, c0, out, cb: c1, cc: c1);
    }
    // Tapa del extremo.
    for (var k = 0; k < sides; k++) {
      _triFacing(m, ring(to, r1, k), ring(to, r1, k + 1), to, c1, axis);
    }
  }

  void _ellipsoid(MeshArrays m, Vector3 center, Vector3 radii,
      Vector3 Function(Vector3 normal) color) {
    const segs = 10, rings = 7;
    Vector3 at(int s, int r) {
      final th = r / rings * math.pi;
      final ph = s / segs * 2 * math.pi;
      return Vector3(
        math.sin(th) * math.cos(ph),
        math.cos(th),
        math.sin(th) * math.sin(ph),
      );
    }

    Vector3 pos(Vector3 n) =>
        center + Vector3(n.x * radii.x, n.y * radii.y, n.z * radii.z);
    for (var r = 0; r < rings; r++) {
      for (var s = 0; s < segs; s++) {
        final n00 = at(s, r), n10 = at(s + 1, r);
        final n01 = at(s, r + 1), n11 = at(s + 1, r + 1);
        final out = (n00 + n10 + n01 + n11).normalized();
        final col = color(out);
        _triFacing(m, pos(n00), pos(n10), pos(n11), col, out);
        _triFacing(m, pos(n00), pos(n11), pos(n01), col * 0.97, out);
      }
    }
  }

  void _octa(MeshArrays m, Vector3 c, double r, Vector3 col) {
    final pts = [
      Vector3(r, 0, 0),
      Vector3(0, r, 0),
      Vector3(-r, 0, 0),
      Vector3(0, -r, 0),
    ];
    for (final z in [r, -r]) {
      for (var k = 0; k < 4; k++) {
        final a = c + pts[k], b = c + pts[(k + 1) % 4], t = c + Vector3(0, 0, z);
        _triFacing(m, a, b, t, col, (a + b + t) / 3 - c);
      }
    }
  }

  /// El hueso del ala: un prisma que se afina hacia la punta.
  void _bar(MeshArrays m, double side, double x0, double x1, double depth,
      double thick, Vector3 col) {
    Vector3 p(double x, double z, double y) => Vector3(side * x, y, z);
    final a = [
      p(x0, depth * 0.5, 0), p(x0, -depth * 0.3, thick * 0.5),
      p(x0, -depth * 0.5, 0), p(x0, -depth * 0.2, -thick * 0.5),
    ];
    final b = [
      p(x1, depth * 0.3, 0), p(x1, -depth * 0.2, thick * 0.3),
      p(x1, -depth * 0.35, 0), p(x1, -depth * 0.15, -thick * 0.3),
    ];
    final mid = (a[0] + a[2] + b[0] + b[2]) * 0.25;
    for (var k = 0; k < 4; k++) {
      final k2 = (k + 1) % 4;
      final face = (a[k] + a[k2] + b[k] + b[k2]) * 0.25;
      final out = face - Vector3(face.x, mid.y, mid.z);
      _triFacing(m, a[k], a[k2], b[k2], col, out);
      _triFacing(m, a[k], b[k2], b[k], col * 0.95, out);
    }
  }

  static Vector3 _mix(Vector3 a, Vector3 b, double t) => a + (b - a) * t;
  static double _sq(double x) => x * x;
}
