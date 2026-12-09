// Dónde puede aparecer una criatura al invocarla (`criaturas.md` §7.1.1).
// Dart puro: el mundo se pregunta por [SummonProbe].

import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

import 'creature_family.dart';
import 'creature_genome.dart';

/// Lo que la invocación pregunta al mundo.
abstract interface class SummonProbe {
  /// Radio del piso en [dir] (unitaria): el terreno, o lo que haya encima
  /// y se pise (el lomo de un titán, el piso de una obra).
  double floor(Vector3 dir);

  /// Radio de la superficie del agua sobre ese piso (el mar, un lago o
  /// agua puesta por el jugador), o null si ahí no hay agua.
  double? water(Vector3 dir);

  /// Si una esfera de radio [r] en [p] toca algo sólido.
  bool blocked(Vector3 p, double r);
}

/// Dónde está el jugador al invocar.
enum SummonMedium { ground, water, air }

/// Qué cabe: el cuerpo de una criatura como caja (u).
class SummonNeed {
  const SummonNeed({
    required this.length,
    required this.width,
    required this.height,
    required this.swims,
    required this.walks,
    required this.flies,
  });

  /// De una del Códice: largo de la columna, ancho del lomo y alto de
  /// pie.
  factory SummonNeed.of(CreatureGenome g) {
    final s = g.species;
    final radii = g.spineRadii();
    var r = 0.0;
    for (final x in radii) {
      r = math.max(r, x);
    }
    final swims = s.aquatic || s.mount == MountKind.water;
    final flies = s.mount == MountKind.air || s.wings;
    return SummonNeed(
      length: math.max(g.spineLength, 2 * r),
      width: 2 * r,
      height: (s.legCount > 0 ? g.legLength : 0) + 2 * r,
      swims: swims || s.mount == MountKind.amphibious,
      walks: !swims,
      flies: flies,
    );
  }

  /// El ave (posada, alas plegadas): cola–pecho y ancho del cuerpo
  /// (`mount.md` §15.7). Se posa en tierra y flota posada sobre el agua.
  factory SummonNeed.bird(double size) => SummonNeed(
    length: 0.9 * size + 0.72 * size,
    width: 0.72 * size,
    height: 1.1 * size,
    swims: true,
    walks: true,
    flies: true,
  );

  final double length, width, height;

  /// Puede salir en el agua, en el suelo, en el aire.
  final bool swims, walks, flies;

  /// Hondura mínima del agua para la que nada: media altura.
  double get depth => 0.5 * height;
}

/// El lugar elegido.
class SummonPlace {
  const SummonPlace(this.point, this.forward, this.medium);

  /// Pies (en el suelo) o superficie del agua bajo su centro.
  final Vector3 point;

  /// Hacia dónde mira al salir (unitaria, tangente).
  final Vector3 forward;

  /// En qué sale: suelo o agua (en el aire sale volando junto a ti).
  final SummonMedium medium;
}

/// Por qué no salió.
enum SummonRefusal {
  /// El medio no es el suyo («Aquí no puede salir»).
  medium,

  /// Es su medio pero no cabe («No hay espacio para X aquí»).
  space,
}

/// La regla (§7.1.1).
abstract final class SummonSpot {
  /// Del jugador al borde de su cuerpo al salir: ~3 m.
  static const gap = 0.9;

  /// Y el centro, a tu nivel: a ≤ max(1,5 u, alto + 0,5 u) de ti.
  ///
  /// Desnivel aceptado entre el centro y la huella: el 35 % del largo
  /// (lomas suaves sí, un escalón o un acantilado no), al menos 0,3 u.
  static const slope = 0.35;

  /// Agua más baja que esto sobre el piso cuenta como suelo (un charco
  /// no tapa la huella de una terrestre).
  static const puddle = 0.3;

  /// Giros alrededor del jugador que prueba si delante no cabe (rad).
  static const turns = [0.0, 0.6, -0.6, 1.2, -1.2, 1.9, -1.9, math.pi];

  /// Si [need] puede salir con el jugador en [here] (sin mirar el lugar).
  static bool allowedIn(SummonNeed need, SummonMedium here) => switch (here) {
    SummonMedium.air => need.flies,
    SummonMedium.water => need.swims,
    SummonMedium.ground => need.walks || need.flies,
  };

  /// Busca dónde sale [need] delante de [me] (mirando a [forward], con la
  /// vertical [up]). Devuelve el lugar, o por qué no.
  static (SummonPlace?, SummonRefusal?) find(
    SummonProbe probe,
    SummonNeed need, {
    required Vector3 me,
    required Vector3 forward,
    required SummonMedium here,
  }) {
    if (!allowedIn(need, here)) return (null, SummonRefusal.medium);
    final up = me.normalized();
    final f = forward - up * forward.dot(up);
    if (f.length2 < 1e-8) {
      f.setFrom(up.cross(Vector3(0, 0, 1)));
      if (f.length2 < 1e-8) f.setFrom(up.cross(Vector3(1, 0, 0)));
    }
    f.normalize();
    final reach = gap + 0.5 * need.length;
    var sawMedium = false;
    for (final a in turns) {
      final dir = (Quaternion.axisAngle(up, a)..normalize()).rotated(f);
      for (final k in const [1.0, 1.6]) {
        final c = me + dir * (reach * k);
        final (place, mediumOk) = _fits(probe, need, c, dir, me.length);
        sawMedium = sawMedium || mediumOk;
        if (place != null) return (place, null);
      }
    }
    return (null, sawMedium ? SummonRefusal.space : SummonRefusal.medium);
  }

  /// Si cabe con su centro sobre [c], largo a lo largo de [dir].
  /// Devuelve el lugar (o null) y si al menos el medio era el suyo.
  static (SummonPlace?, bool) _fits(
    SummonProbe probe,
    SummonNeed need,
    Vector3 c,
    Vector3 dir,
    double meR,
  ) {
    final d0 = c.normalized();
    final floor0 = probe.floor(d0);
    final water0 = probe.water(d0);
    final deep0 = water0 == null ? 0.0 : water0 - floor0;
    final inWater = deep0 > puddle;
    // El agua manda para las que nadan; el suelo para las que caminan.
    final SummonMedium medium;
    if (inWater && need.swims) {
      medium = SummonMedium.water;
    } else if (!inWater && (need.walks || need.flies)) {
      medium = SummonMedium.ground;
    } else {
      return (null, false);
    }
    // A tu nivel: no abajo de un acantilado ni del lomo de un titán.
    final base0 = medium == SummonMedium.water ? water0! : floor0;
    if ((base0 - meR).abs() > math.max(1.5, need.height + 0.5)) {
      return (null, true);
    }
    final up = d0;
    final fw = (dir - up * dir.dot(up))..normalize();
    final side = up.cross(fw)..normalize();
    final hl = 0.5 * need.length, hw = 0.5 * need.width;
    final tol = math.max(0.3, slope * need.length);
    // La huella: 5 × 3 puntos, del morro a la cola y de lado a lado.
    for (var i = 0; i < 5; i++) {
      final along = -hl + 2 * hl * i / 4;
      for (var j = 0; j < 3; j++) {
        final across = -hw + hw * j;
        final p = c + fw * along + side * across;
        final d = p.normalized();
        final fl = probe.floor(d);
        final w = probe.water(d);
        final deep = w == null ? 0.0 : w - fl;
        if (medium == SummonMedium.water) {
          // Agua conectada y honda en toda la huella: un charco no basta.
          if (deep < need.depth) return (null, true);
        } else {
          if (deep > puddle) return (null, true);
          if ((fl - floor0).abs() > tol) return (null, true);
        }
      }
    }
    // Altura libre: esferas a lo largo del cuerpo, a media altura.
    final base = base0;
    final r = math.max(0.05, math.min(hw, 0.5 * need.height));
    final mid = medium == SummonMedium.water
        ? 0.0
        : math.max(r, 0.5 * need.height) + 0.02;
    final top = need.height - r;
    final n = math.max(2, (need.length / math.max(r, 0.1)).ceil());
    for (var i = 0; i <= n; i++) {
      final along = -hl + r + (2 * hl - 2 * r).clamp(0.0, 1e9) * i / n;
      for (final h in {mid, if (top > mid) top}) {
        final p = up * (base + h) + fw * along;
        if (probe.blocked(p, r)) return (null, true);
      }
    }
    return (SummonPlace(up * base, fw, medium), true);
  }
}
