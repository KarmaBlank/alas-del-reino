import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

import 'night_glow.dart';

/// Una planta de luz que quiere alumbrar (su id, dónde está, hacia dónde
/// es arriba, su especie y su tamaño).
typedef GlowPlantAt = ({
  int id,
  Vector3 base,
  Vector3 up,
  GlowSpecies species,
  double scale,
});

/// Un grupo de plantas de luz cercanas que alumbra como **una** luz de
/// verdad (`lighting.md`, «Luz de verdad»): un racimo de hongos o las
/// flores de una poza no gastan una luz cada una.
class GlowCluster {
  GlowCluster(this.key, this.alwaysOn);

  /// Clave estable para el elector de luces (el menor id del grupo).
  int key;

  /// De cueva (brilla también de día) o de la superficie (solo de noche).
  final bool alwaysOn;

  /// Dónde va la luz: el centro del grupo, apenas sobre las plantas.
  final Vector3 position = Vector3.zero();

  /// Color (promedio, pesado por tamaño) y fuerza (suma de tamaños).
  final Vector3 color = Vector3.zero();
  double weight = 0;
  int count = 0;

  /// Para promediar mientras se arma.
  final Vector3 _sum = Vector3.zero(), _up = Vector3.zero();

  /// Alcance (u): más plantas, más lejos llega (3,5..6; las de cueva
  /// 6..10, así alumbran la roca de alrededor y no solo el piso,
  /// `cuevas_v2.md` §7).
  double get range => alwaysOn
      ? math.min(10.0, 6 + 1.0 * (count - 1))
      : math.min(6.0, 3.5 + 0.8 * (count - 1));

  /// Intensidad a pleno (el brillo de la planta ya aparte): crece con la
  /// raíz de cuántas son (un racimo no es tres veces una).
  double get intensity =>
      (alwaysOn ? GlowLights.caveIntensity : GlowLights.nightIntensity) *
      math.sqrt(weight).clamp(0.6, 2.2);
}

/// Agrupa las plantas de luz en luces (Dart puro, `lighting.md`, «Luz de
/// verdad»).
abstract final class GlowLights {
  /// Plantas a menos de esto del centro de un grupo se suman a él.
  static const radius = 2.2;

  /// Intensidad de una planta sola: de la superficie (de noche) y de
  /// cueva (siempre). La antorcha de noche es 5 con alcance 6. La de cueva
  /// bajó de 3,5 a 1,6: en una caverna llena de hongos, 12 grupos de hasta
  /// 7,7 lavaban todo el piso de celeste pálido (`cuevas_v2.md` §7).
  static const nightIntensity = 3.0, caveIntensity = 1.6;

  /// Altura de la luz sobre el suelo (u): alumbra el piso alrededor sin
  /// quemar la planta.
  static const lift = 0.3;

  /// Los grupos de [plants] (en el orden de sus ids, así sale igual
  /// siempre). Junta solo plantas del mismo tipo (cueva o superficie).
  static List<GlowCluster> cluster(Iterable<GlowPlantAt> plants) {
    final sorted = plants.toList()..sort((a, b) => a.id.compareTo(b.id));
    final out = <GlowCluster>[];
    final r2 = radius * radius;
    for (final p in sorted) {
      final on = p.species.alwaysOn;
      GlowCluster? into;
      var best = r2;
      for (final c in out) {
        if (c.alwaysOn != on) continue;
        final d = c.position.distanceToSquared(p.base);
        if (d <= best) {
          best = d;
          into = c;
        }
      }
      into ??= (out..add(GlowCluster(p.id, on))).last;
      final w = p.scale * p.species.bright;
      into
        ..count += 1
        ..weight += w
        ..key = math.min(into.key, p.id);
      into._sum.addScaled(p.base, w);
      into._up.add(p.up);
      into.color.addScaled(p.species.glow, w);
      // El centro de lo sumado hasta ahora (para juntar las que siguen).
      into.position
        ..setFrom(into._sum)
        ..scale(1 / into.weight);
    }
    for (final c in out) {
      c.color.scale(1 / c.weight);
      final up = c._up.normalized();
      c.position.addScaled(up, lift);
    }
    return out;
  }
}
