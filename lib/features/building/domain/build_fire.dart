import 'package:vector_math/vector_math.dart';

/// El modo obra completo solo cerca de una fogata (`construccion_v3.md`
/// §7.1): la cámara libre (B), seleccionar (V), mover (M), copiar y
/// pegar (Ctrl+C / Ctrl+V) y guardar planos (Ctrl+S) piden una fogata a
/// menos de [reach] u. Poner y quitar piezas a mano, no.
abstract final class BuildFire {
  /// El radio de la esfera alrededor del centro de la fogata.
  static const reach = 40.0;

  /// El aviso de las teclas del modo obra fuera del radio.
  static const warning = 'Necesitas una fogata cerca para el modo obra';

  /// La fogata más cercana a [at] dentro de [reach] (null si no hay).
  static Vector3? nearest(Iterable<Vector3> fires, Vector3 at) {
    Vector3? best;
    var bestD = reach * reach;
    for (final f in fires) {
      final d = f.distanceToSquared(at);
      if (d <= bestD) {
        bestD = d;
        best = f;
      }
    }
    return best;
  }

  /// [p] llevado a la esfera de la fogata [fire] (si ya está adentro,
  /// igual). La cámara libre no sale de ahí.
  static Vector3 clampToSphere(Vector3 fire, Vector3 p) {
    final off = p - fire;
    final d = off.length;
    if (d <= reach) return p.clone();
    return fire + off * (reach / d);
  }
}
