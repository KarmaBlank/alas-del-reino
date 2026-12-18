/// Montar la compañera a pie y el «viene a recogerte» del silbido
/// (`combate.md` §17.10.5). Dart puro.
library;

import 'dart:math' as math;
import 'dart:typed_data';

import 'package:vector_math/vector_math.dart';

abstract final class MountPickup {
  /// Distancia (u, del centro del cuerpo al jugador) desde la que te
  /// monta sola al recogerte (el silbido).
  static double reach(double size) => 1.2 + 1.6 * size;

  /// Con E (`criaturas.md` §7.2.1, `mount.md` §15.7): del jugador al
  /// borde de su cuerpo (el eslabón más cercano, en planta), ~1,5 m. Y
  /// solo si es el objetivo bajo el punto de mira.
  static const bodyGap = 0.5;

  /// El eslabón de la columna ([pos] x, y, z por eslabón; [radii]) más
  /// cerca de [me] en planta (sin la altura: el lomo va alto) y cuánto
  /// queda de [me] a su borde.
  static (int, double) nearestLink(
    Float64List pos,
    Float64List radii,
    Vector3 me,
  ) {
    final ul = me.length;
    final ux = me.x / ul, uy = me.y / ul, uz = me.z / ul;
    var best = 0;
    var gap = double.infinity;
    for (var i = 0; i < radii.length; i++) {
      var dx = pos[i * 3] - me.x,
          dy = pos[i * 3 + 1] - me.y,
          dz = pos[i * 3 + 2] - me.z;
      final h = dx * ux + dy * uy + dz * uz;
      dx -= ux * h;
      dy -= uy * h;
      dz -= uz * h;
      final g = math.sqrt(dx * dx + dy * dy + dz * dz) - radii[i];
      if (g < gap) {
        gap = g;
        best = i;
      }
    }
    return (best, gap);
  }

  /// A qué distancia al costado del jugador corre cuando viene a
  /// recogerte (u, sobre el suelo). Bien dentro de [reach] aun sumando
  /// la altura del lomo: el punto de seguir de siempre (detrás y al
  /// costado, ~1,1 × (1,5 + 1,2 × tamaño)) queda fuera y nunca llegaba.
  static double gap(double size) => 0.3 * size;

  /// Rapidez (de la de correr) con que viene: a tope lejos, frena al
  /// final para no pasarse.
  static double pace(double d) => (d / 2).clamp(0.3, 1.0);

  /// A cuánto del jinete se aparta la montura al bajarse (u), según su
  /// tamaño [size]: fuera de su cuerpo, así la cámara no queda adentro.
  static double aside(double size) => 0.6 * size + 0.7;

  /// Cuánto del borde de su cuerpo vale para montar con E (u), según su
  /// tamaño [size] (`criaturas.md` §7.2.2): [bodyGap] más un poco por
  /// cada unidad de tamaño. Al lado de una alta, la cabeza y el lomo
  /// quedan lejos y arriba; su pata o su flanco, cerca.
  static double gapFor(double size) => bodyGap + 0.3 * size;

  /// Medio ángulo (rad) en planta de «mirándola»: estar a su lado y
  /// mirar hacia ella, a cualquier altura.
  static const facingHalf = 50 * math.pi / 180;

  /// Medio ángulo (rad) del cono de apuntar a una parte del cuerpo: el
  /// de la E (7,5°) más el tamaño de la parte, como cualquier objetivo.
  static const aimHalf = 7.5 * math.pi / 180;

  /// Dónde montar con E (`criaturas.md` §7.2.2, dueño obra-v3: «que sea
  /// fácil con cualquier tamaño»). [spheres]: las partes de su cuerpo
  /// (cabeza, columna, patas, colas; centro y radio). Vale:
  ///
  /// 1. **Apuntar a cualquier parte** (la pata, el flanco, el cuello, la
  ///    cabeza): la más centrada en la vista, si el jugador está a ≤
  ///    [gapFor] del borde de su cuerpo (en planta).
  /// 2. **Estar al lado y mirándola**: aunque la vista pase por encima o
  ///    por debajo (la alta: el lomo a 3 u), si en planta miras hacia
  ///    ella (≤ [facingHalf]); el punto es el de la vista a la
  ///    profundidad de su cuerpo, así la E la elige como de frente.
  ///
  /// null si estás lejos o le das la espalda. Devuelve el punto, su
  /// radio y si fue por apuntar (true) o por estar al lado.
  static (Vector3, double, bool)? aim(
    List<(Vector3, double)> spheres, {
    required Vector3 eye,
    required Vector3 forward,
    required Vector3 traveler,
    required double size,
  }) {
    if (spheres.isEmpty) return null;
    final up = traveler.normalized();
    Vector3 flat(Vector3 v) => v - up * v.dot(up);
    // Lo más cerca del borde, en planta.
    var gap = double.infinity;
    var near = spheres.first;
    for (final sp in spheres) {
      final g = flat(sp.$1 - traveler).length - sp.$2;
      if (g < gap) {
        gap = g;
        near = sp;
      }
    }
    if (gap > gapFor(size)) return null;
    // 1. Apuntando a una parte.
    (Vector3, double)? best;
    var bestOff = double.infinity;
    for (final sp in spheres) {
      final r = sp.$1 - eye;
      final d = r.length;
      if (d < 1e-6) return (sp.$1.clone(), sp.$2, true);
      final along = r.dot(forward) / d;
      if (along <= 0) continue;
      final off = math.max(
        0.0,
        math.acos(along.clamp(-1.0, 1.0)) -
            math.asin((sp.$2 / d).clamp(0.0, 1.0)),
      );
      if (off <= aimHalf && off < bestOff) {
        bestOff = off;
        best = sp;
      }
    }
    if (best != null) return (best.$1.clone(), best.$2, true);
    // 2. Al lado y mirándola (en planta).
    final to = flat(near.$1 - traveler);
    final look = flat(forward);
    if (look.length2 < 1e-8) return null;
    if (to.length2 > 1e-8) {
      final cos = to.normalized().dot(look.normalized());
      if (cos < math.cos(facingHalf)) return null;
    }
    final depth = math.max(0.2, (near.$1 - eye).dot(forward));
    return (eye + forward * depth, near.$2, false);
  }
}
