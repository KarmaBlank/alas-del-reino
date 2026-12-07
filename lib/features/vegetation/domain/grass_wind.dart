import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

/// La mecida del pasto (`assets/materials/grass_tiles.fmat`, «Viento»)
/// en Dart, para que lo que se recoge (matas de pasto alto) se mezca con
/// el prado: mismas ondas, mismo viento y mismo reloj. Da el corrimiento
/// de la punta de una brizna en [wp] (u); la base no se mueve.
/// Dart puro y sin reservar.
abstract final class GrassWind {
  static final Vector3 _w = Vector3.zero(),
      _side = Vector3.zero(),
      _k = Vector3(0.11, 0.09, 0.13),
      _k2 = Vector3(0.05, 0.04, 0.06),
      _k3 = Vector3(13.1, 11.7, 9.3);

  /// Escribe en [out] el corrimiento de la punta. [up]: arriba del suelo
  /// (unitario); [wind]: el del cielo (`CloudField.wind`); [time]: el del
  /// pasto (`WorldGame.worldTime`); [breeze] 0,8 a ras del suelo (como el
  /// shader) y más alto, más.
  static void tipOffset(
    Vector3 wp,
    Vector3 up,
    Vector3 wind,
    double time,
    Vector3 out, {
    double breeze = 0.8,
  }) {
    _w
      ..setFrom(wind)
      ..addScaled(up, -wind.dot(up))
      ..add(_tiny);
    _w.normalize();
    final along = wp.dot(_w);
    final wave =
        0.5 + 0.5 * math.sin(along * 0.35 - time * 1.4 + math.sin(wp.dot(_k)) * 1.2);
    final swell = 0.5 + 0.5 * math.sin(along * 0.07 + wp.dot(_k2) - time * 0.45);
    final gust = wave * (0.55 + 0.45 * swell);
    final flutter = math.sin(time * 5.0 + wp.dot(_k3));
    up.crossInto(_w, _side);
    _side.normalize();
    out
      ..setFrom(_w)
      ..scale(0.018 + 0.03 * gust)
      ..addScaled(_side, 0.006 * flutter)
      ..scale(breeze);
  }

  static final Vector3 _tiny = Vector3.all(1e-5);
}
