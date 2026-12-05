import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

import '../domain/bird_genome.dart';
import 'mesh_arrays.dart';

/// Una parte del ave que se mueve sola (gira en su pivote): su malla
/// normal y, si la paleta brilla, la de las plumas encendidas.
class BirdPart {
  BirdPart(this.pivot, [Quaternion? rest])
      : rest = rest ?? Quaternion.identity();

  /// Dónde va el pivote, en el cuerpo del ave (escala 1).
  final Vector3 pivot;

  /// Giro en reposo respecto de su padre (tramos de las cintas).
  final Quaternion rest;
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

  /// Cintas o llamas de la cola (§14.3): cada una es una cadena de
  /// [ribbonSegments] tramos; el primero cuelga de la cola y cada uno del
  /// anterior.
  final List<List<BirdPart>> ribbons = [];
  static const ribbonSegments = 4;

  /// Todas las partes (para contar triángulos).
  List<BirdPart> get allParts => [
    body, neck, head, tail, ...arms, ...hands, ...legs,
    for (final r in ribbons) ...r,
  ];

  BirdLineage get _lineage => genome.lineage;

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
    if (_lineage == BirdLineage.hamsa) {
      _swanNeck();
    } else {
      _straightNeck();
    }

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

  /// Cuello de cisne en S (hamsa): una curva de tramos que se afinan.
  void _swanNeck() {
    final k = 0.5 * genome.neckLength;
    final p0 = Vector3.zero(),
        p1 = Vector3(0, 0.32, 0.26) * k,
        p2 = Vector3(0, 0.62, -0.2) * k,
        p3 = Vector3(0, 0.78, 0.14) * k;
    Vector3 at(double t) {
      final u = 1 - t;
      return p0 * (u * u * u) +
          p1 * (3 * u * u * t) +
          p2 * (3 * u * t * t) +
          p3 * (t * t * t);
    }

    // Un tubo continuo (anillos compartidos): con tramos sueltos quedaban
    // escalones en la nuca. La curva va en el plano YZ, así que X siempre
    // es perpendicular.
    const steps = 10, sides = 8;
    final x = Vector3(1, 0, 0);
    List<Vector3> ring(double t) {
      final c = at(t);
      final tangent = (at(math.min(1, t + 0.01)) - at(math.max(0, t - 0.01)))
        ..normalize();
      final v = x.cross(tangent)..normalize();
      final r = 0.16 - 0.07 * t;
      return [
        for (var k = 0; k < sides; k++)
          c +
              x * (math.cos(k / sides * 2 * math.pi) * r) +
              v * (math.sin(k / sides * 2 * math.pi) * r),
      ];
    }

    var prev = ring(0);
    for (var s = 1; s <= steps; s++) {
      final t0 = (s - 1) / steps, t1 = s / steps;
      final next = ring(t1);
      final c0 = _mix(_t(_pal.back), _t(_pal.head), t0);
      final c1 = _mix(_t(_pal.back), _t(_pal.head), t1);
      final mid = at((t0 + t1) / 2);
      for (var k = 0; k < sides; k++) {
        final k2 = (k + 1) % sides;
        final out = (prev[k] + prev[k2] + next[k] + next[k2]) * 0.25 - mid;
        _triFacing(neck.main, prev[k], prev[k2], next[k2], c0, out,
            cb: c0, cc: c1);
        _triFacing(neck.main, prev[k], next[k2], next[k], c0, out,
            cb: c1, cc: c1);
      }
      prev = next;
    }
    headPivot = p3;
  }

  void _straightNeck() {
    final neckDir = Vector3(0, 0.62, 0.78).normalized();
    final neckLen = 0.3 * genome.neckLength;
    final slim = _lineage == BirdLineage.phoenix ? 0.8 : 1.0;
    _frustum(
      neck.main,
      Vector3.zero(),
      neckDir * neckLen,
      0.17 * slim,
      0.12 * slim,
      _t(_pal.head) * 0.9,
      _t(_pal.head),
    );
    // Collar: en el fénix y la garuda, con las puntas de oro.
    final collarTip = _lineage == BirdLineage.adarna
        ? _mix(_t(_pal.head), _t(_pal.back), 0.6)
        : _mix(_t(_pal.head), _t(_pal.gold), 0.55);
    for (var k = 0; k < 10; k++) {
      final a = k / 10 * 2 * math.pi;
      final out = Vector3(math.sin(a), math.cos(a) * 0.8 + 0.2, 0);
      _feather(
        neck.main,
        base: neckDir * (neckLen * 0.45) + out * (0.13 * slim),
        dir: Vector3(out.x * 0.5, out.y * 0.3 - 0.2, -1),
        up: out,
        length: 0.24,
        width: 0.11,
        root: _t(_pal.head),
        tip: collarTip,
      );
    }
    headPivot = neckDir * neckLen;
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
    // Largo y alto del pico según el linaje: ganchudo de rapaz, corto de
    // ave cantora, o largo y chato de cisne.
    final (beakLen, beakH, beakW) = switch (_lineage) {
      BirdLineage.garuda => (0.2, 1.0, 1.0),
      BirdLineage.phoenix => (0.14, 0.9, 0.85),
      BirdLineage.adarna => (0.12, 0.85, 0.8),
      BirdLineage.hamsa => (0.2, 0.55, 1.05),
    };
    Vector3 center(double t) =>
        Vector3(0, 0.0 - 0.13 * t * t * hook, 0.17 + beakLen * t);
    List<Vector3> ring(double t) {
      final c = center(t);
      final w = beakW * 0.065 * math.pow(1 - t, 0.8).toDouble() + 0.004;
      final h = beakH * 0.06 * math.pow(1 - t, 0.8).toDouble() + 0.004;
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
    // Cisne: perilla en la base del pico.
    if (_lineage == BirdLineage.hamsa) {
      _octa(m, Vector3(0, 0.045, 0.2), 0.035, _t(_pal.gold));
    }
    // Ojos; la garuda con cejas marcadas (mirada de rapaz), las demás
    // con un anillo de color alrededor (mirada amable).
    for (final side in [-1.0, 1.0]) {
      final eye = Vector3(side * 0.112, 0.055, 0.1);
      _octa(m, eye, 0.03, _t(_pal.eye));
      if (_lineage != BirdLineage.garuda) {
        // Más adentro que el ojo: asoma alrededor sin taparlo.
        _octa(m, eye - Vector3(side * 0.012, 0, 0), 0.037, _t(_pal.gold));
        continue;
      }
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
      case CrestStyle.fan:
        // Varillas finas abiertas, cada una con una plumita de oro.
        const n = 7;
        for (var k = 0; k < n; k++) {
          final f = k / (n - 1) - 0.5;
          final from = Vector3(f * 0.06, 0.12, -0.01);
          final d = Vector3(math.sin(f * 1.6) * 0.75, 0.85, -0.45);
          final len = 0.2 + (0.5 - f.abs()) * 0.12;
          final to = from + d.normalized() * len;
          _frustum(m, from, to, 0.008, 0.005, _t(_pal.head), _t(_pal.gold));
          _feather(
            genome.palette.glow ? part.glow : m,
            base: to - d.normalized() * 0.01,
            dir: d,
            up: Vector3(0, 0, -1),
            length: 0.08,
            width: 0.06,
            root: _t(_pal.gold),
            tip: crestCol,
          );
        }
      case CrestStyle.crown:
        // Corona: un aro y cinco puntas de oro, la del centro más alta, y
        // una gema en la frente.
        final gold = _t(_pal.gold);
        _frustum(m, Vector3(0, 0.085, 0.03), Vector3(0, 0.125, 0.0), 0.128,
            0.112, gold * 0.8, gold);
        for (var k = -2; k <= 2; k++) {
          final from = Vector3(k * 0.045, 0.115 - k.abs() * 0.008,
              0.04 - k.abs() * 0.035);
          final to = from +
              Vector3(k * 0.035, 0.17 - k.abs() * 0.045, -0.03 - k.abs() * 0.01);
          _frustum(m, from, to, 0.026, 0.003, gold, _mix(gold, crestCol, 0.3));
        }
        _octa(m, Vector3(0, 0.11, 0.135), 0.022, _t(_pal.coverts));
      case CrestStyle.curl:
        // Penacho que sube, se va hacia atrás y se enrosca (voluta).
        for (final (x, len, w) in [(0.0, 0.55, 0.12), (-0.05, 0.36, 0.09),
            (0.05, 0.36, 0.09)]) {
          _curl(
            genome.palette.glow ? part.glow : m,
            base: Vector3(x, 0.11, 0.0),
            dir: Vector3(x * 2, 0.8, -0.6),
            length: len * (0.8 + 0.2 * genome.neckLength),
            width: w,
            curl: -4.2,
            root: _t(_pal.head),
            tip: _t(_pal.gold),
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
    // Con franjas (§14.2), cada fila de su color y la punta más clara.
    final rows = _pal.wingRows;
    if (rows != null) {
      final r0 = _t(rows[0]), r1 = _t(rows[1]), r2 = _t(rows[2]);
      row(9, -0.05, -0.012, 0.58, 0.13, r2, _mix(r2, _tipCol(), 0.6),
          grow: 0.1);
      row(8, -0.01, 0.008, 0.34, 0.12, r1, _mix(r1, _t(_pal.gold), 0.35));
      row(7, 0.04, 0.026, 0.2, 0.1, r0, _mix(r0, _t(_pal.gold), 0.3));
      return;
    }
    row(9, -0.05, -0.012, 0.58, 0.13, _t(_pal.flight), _tipCol(), grow: 0.1);
    row(8, -0.01, 0.008, 0.34, 0.12, _mix(_t(_pal.coverts), _t(_pal.flight), 0.5),
        _t(_pal.flight));
    row(7, 0.04, 0.026, 0.2, 0.1, _t(_pal.coverts), _t(_pal.coverts) * 1.1);
  }

  /// Color de la primaria [f] (0 adentro, 1 en la punta del ala).
  Vector3 _primaryRoot(double f) {
    if (_pal.rainbow) {
      // Arcoíris: el cálido de rojo a verde, el frío de turquesa a rosa.
      final start = _pal.back.x > _pal.back.z ? 0.0 : 0.45;
      return rainbowColor(start + genome.hueShift + f * 0.5, sat: 0.75);
    }
    final rows = _pal.wingRows;
    return rows != null ? _t(rows[2]) : _t(_pal.flight);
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
      final target = genome.palette.glow && f > 0.4 ? part.glow : m;
      final base =
          Vector3(side * (0.03 + f * (lh - 0.02)), -0.01 + f * 0.004, -0.03);
      final dir = Vector3(side * math.sin(a), -0.04, -math.cos(a));
      final root = _primaryRoot(f);
      if (_lineage == BirdLineage.hamsa) {
        // Puntas que se curvan hacia arriba (como las volutas del mito).
        _curl(
          target,
          base: base,
          dir: dir,
          length: (0.6 + 0.28 * f) * wl,
          width: 0.11 - 0.02 * f,
          curl: 0.5 + 0.9 * f,
          root: root,
          tip: _tipCol(),
        );
        continue;
      }
      _feather(
        target,
        base: base,
        dir: dir,
        up: Vector3(0, 1, 0),
        length: (0.6 + 0.28 * f) * wl,
        width: 0.11 - 0.02 * f,
        root: root,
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
    switch (genome.tail) {
      case TailStyle.fan:
        break;
      case TailStyle.ribbons:
        _tailChains(eyes: true);
      case TailStyle.flames:
        _tailChains(eyes: false);
      case TailStyle.curls:
        // Volutas que suben y se enroscan sobre la cola (hamsa).
        const n = 5;
        for (var k = 0; k < n; k++) {
          final f = k / (n - 1) - 0.5;
          final a = f * 0.9;
          _curl(
            genome.palette.glow ? part.glow : part.main,
            base: Vector3(f * 0.16, 0.06, 0.02),
            dir: Vector3(math.sin(a), 0.35, -math.cos(a)),
            length: 0.8 * tl * (1 - f.abs() * 0.4),
            width: 0.13,
            curl: 3.4 + f.abs() * 1.2,
            root: _t(_pal.back),
            tip: _t(_pal.gold),
          );
        }
    }
  }

  /// Cintas (fénix, con un ojo en la punta) o llamas (adarna): cadenas de
  /// [ribbonSegments] tramos que el modelo hace ondear (§14.3). Cada
  /// tramo se arma en su espacio: de su pivote hacia −Z.
  void _tailChains({required bool eyes}) {
    final count = genome.ribbonCount;
    final total = (eyes ? 2.3 : 1.5) * genome.tailLength;
    final seg = total / ribbonSegments;
    final colors = _pal.ribbons ?? [_pal.coverts, _pal.tip];
    // Ancho a lo largo: la cinta se ensancha en una paleta al final; la
    // llama se ensancha y termina en punta.
    final widths = eyes
        ? [0.13, 0.11, 0.1, 0.12, 0.22]
        : [0.1, 0.15, 0.14, 0.09, 0.0];
    final x = Vector3(1, 0, 0), y = Vector3(0, 1, 0), z = Vector3(0, 0, 1);
    for (var j = 0; j < count; j++) {
      final f = count == 1 ? 0.0 : j / (count - 1) - 0.5;
      final color = _t(colors[j % colors.length]);
      final chain = <BirdPart>[];
      for (var k = 0; k < ribbonSegments; k++) {
        final rest = k == 0
            ? Quaternion.axisAngle(y, f * (eyes ? 0.5 : 1.1)) *
                Quaternion.axisAngle(x, eyes ? -0.12 : 0.05)
            // Fénix: una S suave; llamas: se curvan hacia arriba.
            : Quaternion.axisAngle(x, eyes ? (k == 1 ? -0.08 : 0.1) : 0.2) *
                // Las cintas se tuercen a lo largo: se ven de cara desde
                // cualquier lado (de canto parecían hilos).
                Quaternion.axisAngle(z, eyes ? (j.isEven ? 0.5 : -0.5) : 0);
        final part = BirdPart(
          k == 0 ? Vector3(f * 0.12, eyes ? 0.02 : 0.05, 0.02) : Vector3(0, 0, -seg),
          rest,
        );
        final last = k == ribbonSegments - 1;
        Vector3 colorAt(double t) {
          final along = (k + t) / ribbonSegments;
          final base = _mix(_t(_pal.back), color, (along * 3).clamp(0.0, 1.0));
          // Llamas: la punta se aclara hacia el color de las puntas.
          return eyes
              ? base * (k.isEven ? 1.0 : 0.88)
              : _mix(base, _t(_pal.tip), math.pow(along, 2).toDouble());
        }

        final target = _pal.glow && last ? part.glow : part.main;
        final pts = [for (var s = 0; s <= 2; s++) Vector3(0, 0, -seg * s / 2)];
        final w0 = widths[k], w1 = widths[k + 1];
        _ribbon(
          target,
          pts,
          [w0, (w0 + w1) / 2, w1],
          [colorAt(0), colorAt(0.5), colorAt(1)],
          x,
          ridge: eyes && last ? 0.02 : 0.15,
        );
        if (eyes && last) {
          // Remate redondo y el ojo: oro, color y centro oscuro.
          final end = Vector3(0, 0, -seg);
          final tipEnd = Vector3(0, 0, -seg - 0.07);
          _triFacing(part.main, end + x * (w1 / 2), end - x * (w1 / 2), tipEnd,
              colorAt(1), y);
          _triFacing(part.main, end + x * (w1 / 2), end - x * (w1 / 2), tipEnd,
              colorAt(1) * 0.7, -y);
          final c = Vector3(0, 0, -seg * 0.88);
          _disc(target, c, w1 * 0.44, 0.085, _t(_pal.gold), 0.006);
          _disc(target, c, w1 * 0.3, 0.06, _t(colors[(j + 1) % colors.length]),
              0.009);
          _disc(target, c, w1 * 0.15, 0.03, _t(_pal.eye) * 0.35, 0.012);
        }
        chain.add(part);
      }
      ribbons.add(chain);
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

  /// Una tira facetada por los puntos [pts] (anchos [ws], colores [cs]),
  /// con un nervio alzado [ridge] × ancho. [side] marca hacia dónde va lo
  /// ancho; "arriba" de la tira es side × avance.
  void _ribbon(MeshArrays m, List<Vector3> pts, List<double> ws,
      List<Vector3> cs, Vector3 side,
      {double ridge = 0.15}) {
    for (var i = 0; i + 1 < pts.length; i++) {
      final t = pts[i + 1] - pts[i];
      if (t.length2 < 1e-12) continue;
      t.normalize();
      final s = (side - t * side.dot(t))..normalize();
      final n = s.cross(t)..normalize();
      Vector3 edge(int k, double sign) => pts[k] + s * (sign * ws[k] / 2);
      Vector3 top(int k) => pts[k] + n * (ws[k] * ridge);
      Vector3 under(int k) => pts[k] - n * (ws[k] * 0.03);
      final j = i + 1;
      final ci = cs[i], cj = cs[j];
      for (final sign in [1.0, -1.0]) {
        _triFacing(m, edge(i, sign), edge(j, sign), top(j), ci, n,
            cb: cj, cc: cj * 1.06);
        _triFacing(m, edge(i, sign), top(j), top(i), ci, n,
            cb: cj * 1.06, cc: ci * 1.06);
        _triFacing(m, edge(i, sign), edge(j, sign), under(j), ci * 0.7, -n,
            cb: cj * 0.7, cc: cj * 0.7);
        _triFacing(m, edge(i, sign), under(j), under(i), ci * 0.7, -n,
            cb: cj * 0.7, cc: ci * 0.7);
      }
    }
  }

  /// Una pluma que se curva [curl] radianes en total hacia su lado de
  /// arriba (negativo: hacia abajo), en forma de lanza: volutas, penachos
  /// y puntas que se enroscan.
  void _curl(
    MeshArrays m, {
    required Vector3 base,
    required Vector3 dir,
    required double length,
    required double width,
    required double curl,
    required Vector3 root,
    required Vector3 tip,
    int segments = 8,
  }) {
    var d = dir.normalized();
    var side = d.cross(Vector3(0, 1, 0));
    if (side.length2 < 1e-6) side = Vector3(1, 0, 0);
    side.normalize();
    final turn = Quaternion.axisAngle(side, curl / segments);
    final step = length / segments;
    final pts = <Vector3>[], ws = <double>[], cs = <Vector3>[];
    var p = base.clone();
    for (var i = 0; i <= segments; i++) {
      final f = i / segments;
      pts.add(p.clone());
      ws.add(width * math.sin(math.pi * (0.15 + 0.85 * f)).abs() + 0.002);
      cs.add(_mix(root, tip, math.pow(f, 1.2).toDouble()));
      p += d * step;
      d = turn.rotated(d);
    }
    _ribbon(m, pts, ws, cs, side);
  }

  /// Un óvalo plano (ojo de las cintas) sobre la tira de arriba hacia −Z,
  /// a [lift] de altura, por las dos caras.
  void _disc(MeshArrays m, Vector3 c, double rx, double rz, Vector3 col,
      double lift) {
    const n = 10;
    for (final face in [1.0, -1.0]) {
      final up = Vector3(0, face, 0);
      final center = c + up * lift;
      for (var k = 0; k < n; k++) {
        final a0 = k / n * 2 * math.pi, a1 = (k + 1) / n * 2 * math.pi;
        final p0 = center + Vector3(math.cos(a0) * rx, 0, math.sin(a0) * rz);
        final p1 = center + Vector3(math.cos(a1) * rx, 0, math.sin(a1) * rz);
        _triFacing(m, center, p0, p1, col, up, cb: col * 0.92, cc: col * 0.92);
      }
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
