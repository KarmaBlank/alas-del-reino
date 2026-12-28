import 'package:vector_math/vector_math.dart';

/// Una criatura tuya a la que se puede tirar el gancho para montarla de
/// una (`santuarios_y_mazmorras.md` §3.2).
class HookPrey {
  const HookPrey({
    required this.spheres,
    required this.at,
    required this.arrive,
    required this.valid,
    required this.mount,
  });

  /// Las esferas de su cuerpo ahora (centro y radio).
  final List<(Vector3, double)> spheres;

  /// Dónde está su cuerpo en cada momento (se mueve).
  final Vector3 Function() at;

  /// A qué distancia ya se monta (u).
  final double arrive;
  final bool Function() valid;
  final void Function() mount;

  /// La distancia del rayo a la que pasa junto a ella, con un poco de
  /// ayuda para apuntarle (más, cuanto más lejos), o null. [seen] dice si
  /// se ve esa parte de su cuerpo: basta con que asome una.
  double? along(
    Vector3 from,
    Vector3 dir,
    double reach, {
    bool Function(Vector3 center, double radius)? seen,
  }) {
    double? best;
    for (final (c, r) in spheres) {
      final to = c - from;
      final t = to.dot(dir);
      if (t <= 0 || t > reach) continue;
      final off = (to - dir * t).length;
      if (off > r + 0.15 + 0.03 * t) continue;
      if (best != null && t >= best) continue;
      if (seen == null || seen(c, r)) best = t;
    }
    return best;
  }
}
