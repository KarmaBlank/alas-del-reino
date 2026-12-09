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
}
