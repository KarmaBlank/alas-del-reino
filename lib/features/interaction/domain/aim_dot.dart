import 'package:vector_math/vector_math.dart';

/// El punto de mira (`recursos.md` §5.1.1). Dart puro: cuándo se ve, cómo
/// se ve y dónde cae el golpe sobre su rayo.
abstract final class AimDot {
  /// Lado del punto (px a 1080p) y su borde oscuro.
  static const size = 4.0;
  static const border = 1.0;

  /// Con acción a tu alcance: crece a esto y pasa a dorado.
  static const actionSize = 6.0;

  /// Si el punto se ve. Todo lo que lo esconde va aquí (§5.1.1).
  static bool visible({
    required bool inWorld,
    required bool captured,
    required bool menuOpen,
    required bool bowAiming,
    required bool frontView,
  }) => inWorld && captured && !menuOpen && !bowAiming && !frontView;

  /// Lado del punto según haya acción bajo él.
  static double sizeFor(bool action) => action ? actionSize : size;

  /// Dónde cae un golpe sin objetivo: sobre el rayo de la cámara
  /// ([eye], [look] unitario) por el centro de la pantalla, [ahead] u
  /// más allá del punto del rayo que queda junto al pecho del viajero
  /// ([chest]). En 1.ª persona es casi `eye + look * ahead`; en 3.ª, el
  /// rayo pasa por encima del hombro y el golpe cae delante del viajero,
  /// donde apunta el punto.
  static Vector3 strikePoint(
    Vector3 eye,
    Vector3 look,
    Vector3 chest, {
    double ahead = 0.22,
  }) {
    final t = (chest - eye).dot(look);
    return eye + look * (t < 0 ? ahead : t + ahead);
  }
}
