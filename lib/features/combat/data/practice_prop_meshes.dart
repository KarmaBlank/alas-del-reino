import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

import '../../mount/data/mesh_arrays.dart';

/// Las piezas del claro de práctica en **una malla cada una**
/// (`tutorial_combate.md` §2, presupuesto de ≤ 12 draws): cada pieza era
/// de 4 a 9 nodos con su draw. Colores por vértice, facetado; el pie en
/// el origen, +Y arriba y +Z al frente. Las medidas son las de antes.
abstract final class PracticePropMeshes {
  static final Vector3 wood = Vector3(0.36, 0.23, 0.13),
      straw = Vector3(0.86, 0.72, 0.38),
      rope = Vector3(0.55, 0.42, 0.25),
      paint = Vector3(0.78, 0.16, 0.12),
      ring = Vector3(0.75, 0.18, 0.14),
      bull = Vector3(0.95, 0.85, 0.5),
      steel = Vector3(0.62, 0.66, 0.7),
      shield = Vector3(0.55, 0.35, 0.2),
      bowWood = Vector3(0.5, 0.32, 0.16),
      orb = Vector3(0.4, 0.65, 1.0);

  /// El muñeco de saco: tablas en cruz, poste, saco, cuerda y cabeza;
  /// [crossbar], el travesaño de los hombros (el muñeco de §18.5);
  /// [band], una banda roja; [diana], la diana de frente (+Z) en el
  /// centro del pecho (el muñeco de brazo, `tutorial_combate.md` §3).
  static MeshArrays sack({
    required double sackAt,
    bool crossbar = false,
    bool band = false,
    bool rope = false,
    bool cross = true,
    bool diana = false,
  }) {
    final m = MeshArrays();
    if (cross) {
      box(m, Vector3(0, 0.015, 0), Vector3(0.32, 0.03, 0.06), wood);
      box(m, Vector3(0, 0.015, 0), Vector3(0.06, 0.03, 0.32), wood);
    } else {
      box(m, Vector3(0, 0.015, 0), Vector3(0.32, 0.03, 0.32), wood);
    }
    cylinder(m, Vector3(0, 0.25, 0), Vector3(0, 1, 0), 0.5, 0.025, 0.022, 6,
        wood);
    cylinder(m, Vector3(0, sackAt, 0), Vector3(0, 1, 0), 0.26, 0.12, 0.14, 8,
        straw);
    if (rope) {
      cylinder(m, Vector3(0, sackAt + 0.06, 0), Vector3(0, 1, 0), 0.03, 0.145,
          0.145, 8, PracticePropMeshes.rope);
    }
    if (band) {
      cylinder(m, Vector3(0, sackAt + 0.04, 0), Vector3(0, 1, 0), 0.05, 0.15,
          0.15, 8, paint);
    }
    if (diana) {
      // Discos de frente, del más grande al centro, cada uno un poco más
      // afuera: crema, anillo rojo, crema y el centro rojo. Más ancha que
      // el saco: se ve de lejos y de frente.
      final z = Vector3(0, 0, 1);
      const face = 0.135;
      cylinder(m, Vector3(0, sackAt, face), z, 0.02, dianaRadius,
          dianaRadius, 16, bull);
      cylinder(m, Vector3(0, sackAt, face + 0.012), z, 0.02, 0.13, 0.13, 16,
          ring);
      cylinder(m, Vector3(0, sackAt, face + 0.024), z, 0.02, 0.08, 0.08, 14,
          bull);
      cylinder(m, Vector3(0, sackAt, face + 0.036), z, 0.02, 0.04, 0.04, 12,
          ring);
    }
    if (crossbar) {
      box(m, Vector3(0, 0.44, 0), Vector3(0.42, 0.035, 0.035), wood);
    }
    ball(m, Vector3(0, 0.55, 0), 0.08, straw);
    return m;
  }

  /// Radio de la diana del pecho (u).
  static const dianaRadius = 0.18;

  /// El brazo del muñeco de brazo: un listón rojo desde el hombro (el
  /// origen) hacia +Z, [length] u.
  static MeshArrays arm(double length) {
    final m = MeshArrays();
    box(m, Vector3(0, 0, length / 2 - 0.02), Vector3(0.05, 0.05, length),
        paint);
    return m;
  }

  /// La diana: caballete con el disco de paja, anillo rojo y centro, de
  /// cara a +Z, a [y] del suelo.
  static MeshArrays target({required double radius, required double y}) {
    final m = MeshArrays();
    box(m, Vector3(-0.22, 0.31, -0.05), Vector3(0.04, 0.62, 0.04), wood);
    box(m, Vector3(0.22, 0.31, -0.05), Vector3(0.04, 0.62, 0.04), wood);
    final z = Vector3(0, 0, 1);
    cylinder(m, Vector3(0, y, 0), z, 0.05, radius, radius, 14, straw);
    cylinder(m, Vector3(0, y, 0), z, 0.055, 0.16, 0.16, 12, ring);
    cylinder(m, Vector3(0, y, 0), z, 0.06, 0.06, 0.06, 10, bull);
    return m;
  }

  /// El armero (`tutorial_combate.md` §2.1): un puesto con toldo a
  /// rayas rojas y crema (se ve de lejos y desde arriba), un estante a la
  /// altura del pecho del viajero (~0,35 u) con paño azul y los 4 estilos
  /// de pie contra el respaldo: espada y escudo, mandoble, arco y bastón,
  /// de izquierda a derecha vistos de frente (+Z).
  static MeshArrays rack() {
    final m = MeshArrays();
    // Los 4 postes y el respaldo.
    for (final x in [-0.66, 0.66]) {
      box(m, Vector3(x, 0.5, -0.18), Vector3(0.06, 1.0, 0.06), wood);
      box(m, Vector3(x, 0.47, 0.2), Vector3(0.06, 0.94, 0.06), wood);
    }
    box(m, Vector3(0, 0.62, -0.18), Vector3(1.32, 0.05, 0.04), wood);
    box(m, Vector3(0, 0.1, -0.18), Vector3(1.32, 0.05, 0.04), wood);
    // El estante con su paño (el borde azul cuelga al frente).
    box(m, Vector3(0, 0.33, 0.0), Vector3(1.36, 0.04, 0.42), wood);
    box(m, Vector3(0, 0.29, 0.215), Vector3(1.36, 0.1, 0.012), cloth);
    // El toldo: 7 rayas sobre los postes, más un faldón al frente.
    const stripes = 7, span = 1.56;
    for (var i = 0; i < stripes; i++) {
      final x = -span / 2 + span * (i + 0.5) / stripes;
      final c = i.isEven ? awning : awningLight;
      box(m, Vector3(x, 1.0, 0.0), Vector3(span / stripes, 0.04, 0.62), c);
      box(m, Vector3(x, 0.93, 0.31), Vector3(span / stripes, 0.12, 0.012), c);
    }
    // Espada y escudo (a la izquierda vista de frente: −X).
    _sword(m, Vector3(-0.5, 0.35, -0.08), 0.42, 0.035);
    cylinder(m, Vector3(-0.38, 0.47, -0.1), Vector3(0, 0, 1), 0.03, 0.12,
        0.12, 12, shield);
    cylinder(m, Vector3(-0.38, 0.47, -0.08), Vector3(0, 0, 1), 0.02, 0.035,
        0.035, 8, steel);
    // El mandoble, largo y ancho.
    _sword(m, Vector3(-0.14, 0.35, -0.08), 0.6, 0.05);
    // El arco: duela curva de 5 tramos y su cuerda.
    final bowPts = [
      for (var k = 0; k <= 6; k++)
        () {
          final t = k / 6 * 2 - 1;
          return Vector3(0.18 + 0.07 * (1 - t * t), 0.62 + 0.27 * t, -0.08);
        }(),
    ];
    for (var k = 0; k < 6; k++) {
      _rod(m, bowPts[k], bowPts[k + 1], 0.016, bowWood);
    }
    _rod(m, bowPts.first, bowPts.last, 0.004, rope);
    // El bastón con su orbe.
    _rod(m, Vector3(0.46, 0.35, -0.08), Vector3(0.46, 0.92, -0.1), 0.018,
        wood);
    ball(m, Vector3(0.46, 0.96, -0.1), 0.06, orb);
    return m;
  }

  static final Vector3 cloth = Vector3(0.12, 0.28, 0.75),
      awning = Vector3(0.85, 0.12, 0.08),
      awningLight = Vector3(0.95, 0.88, 0.7);

  /// Una espada de pie con la punta arriba: hoja de [length] y ancho
  /// [width], guarda y empuñadura, apoyada en [base].
  static void _sword(MeshArrays m, Vector3 base, double length, double width) {
    box(m, base + Vector3(0, 0.06, 0), Vector3(0.025, 0.12, 0.025), shield);
    box(m, base + Vector3(0, 0.13, 0), Vector3(width * 3, 0.025, 0.03), steel);
    box(m, base + Vector3(0, 0.14 + length / 2, 0),
        Vector3(width, length, 0.012), steel);
  }

  /// Un palo de [a] a [b] de radio [r].
  static void _rod(MeshArrays m, Vector3 a, Vector3 b, double r, Vector3 col) {
    final d = b - a;
    cylinder(m, (a + b)..scale(0.5), d.normalized(), d.length, r, r, 6, col);
  }

  /// El poste del estandarte (la tela y la luz van aparte: se mueven y
  /// laten).
  static MeshArrays bannerPole(double height) {
    final m = MeshArrays();
    cylinder(m, Vector3(0, height / 2, 0), Vector3(0, 1, 0), height, 0.045,
        0.035, 6, wood);
    return m;
  }

  // ── Primitivas ─────────────────────────────────────────────────────

  /// Caja alineada a los ejes, centro [c] y tamaño [s]; las caras de
  /// arriba un poco más claras que los lados.
  static void box(MeshArrays m, Vector3 c, Vector3 s, Vector3 col) {
    final h = s * 0.5;
    Vector3 p(double x, double y, double z) =>
        Vector3(c.x + x * h.x, c.y + y * h.y, c.z + z * h.z);
    void quad(Vector3 a, Vector3 b, Vector3 cc, Vector3 d, Vector3 k) {
      m.tri(a, b, cc, k, k, k);
      m.tri(a, cc, d, k, k, k);
    }

    final side = col * 0.9, under = col * 0.75;
    quad(p(-1, 1, -1), p(-1, 1, 1), p(1, 1, 1), p(1, 1, -1), col);
    quad(p(-1, -1, -1), p(1, -1, -1), p(1, -1, 1), p(-1, -1, 1), under);
    quad(p(-1, -1, 1), p(1, -1, 1), p(1, 1, 1), p(-1, 1, 1), side);
    quad(p(1, -1, -1), p(-1, -1, -1), p(-1, 1, -1), p(1, 1, -1), side);
    quad(p(1, -1, 1), p(1, -1, -1), p(1, 1, -1), p(1, 1, 1), side);
    quad(p(-1, -1, -1), p(-1, -1, 1), p(-1, 1, 1), p(-1, 1, -1), side);
  }

  /// Cilindro (o tronco de cono) de centro [c] a lo largo de [axis]
  /// (unitario), alto [h], radio [r0] abajo y [r1] arriba, con tapas.
  static void cylinder(MeshArrays m, Vector3 c, Vector3 axis, double h,
      double r0, double r1, int sides, Vector3 col) {
    final helper =
        axis.y.abs() < 0.9 ? Vector3(0, 1, 0) : Vector3(1, 0, 0);
    final e1 = axis.cross(helper)..normalize();
    final e2 = axis.cross(e1)..normalize();
    final b = c - axis * (h / 2), t = c + axis * (h / 2);
    Vector3 at(Vector3 o, double r, int k) {
      final a = k * 2 * math.pi / sides;
      return o + e1 * (math.cos(a) * r) + e2 * (math.sin(a) * r);
    }

    final dark = col * 0.85;
    for (var k = 0; k < sides; k++) {
      final b0 = at(b, r0, k), b1 = at(b, r0, k + 1);
      final t0 = at(t, r1, k), t1 = at(t, r1, k + 1);
      final s = k.isEven ? col : dark;
      // e1 × e2 = axis: k crece en sentido antihorario alrededor del
      // eje, y este orden mira hacia afuera.
      m.tri(b0, b1, t1, s, s, s);
      m.tri(b0, t1, t0, s, s, s);
      m.tri(t, t0, t1, col, col, col);
      m.tri(b, b1, b0, dark, dark, dark);
    }
  }

  /// Esfera chica facetada (8 × 6) de centro [c] y radio [r].
  static void ball(MeshArrays m, Vector3 c, double r, Vector3 col) {
    const seg = 8, rings = 6;
    Vector3 at(int i, int j) {
      final th = math.pi * i / rings, ph = 2 * math.pi * j / seg;
      return c +
          Vector3(math.sin(th) * math.cos(ph), math.cos(th),
                  math.sin(th) * math.sin(ph)) *
              r;
    }

    final dark = col * 0.88;
    for (var i = 0; i < rings; i++) {
      for (var j = 0; j < seg; j++) {
        final a = at(i, j), b = at(i + 1, j), cc = at(i + 1, j + 1),
            d = at(i, j + 1);
        final s = (i + j).isEven ? col : dark;
        m.tri(a, d, cc, s, s, s);
        m.tri(a, cc, b, s, s, s);
      }
    }
  }
}
