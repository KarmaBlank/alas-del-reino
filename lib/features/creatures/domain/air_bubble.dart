import 'dart:math' as math;
import 'dart:typed_data';

import 'package:vector_math/vector_math.dart';

/// La burbuja de aire de la montura que bucea (`criaturas.md` §18.6):
/// montado en una criatura de agua, al sumergirte te envuelve una burbuja
/// muy transparente a ti y a ella. Mientras vas montado respiras (el
/// oxígeno lo lleva Pesca: montado no baja, `pesca_y_cocina.md` §5.5).
///
/// Solo el estado que se dibuja: cuánto se ve (fundido), dónde va y de
/// qué tamaño. Dart puro, para probarlo y para el coop (se deriva de
/// «montado y bajo el agua», no hace falta mandarlo).
class AirBubble {
  /// Segundos del fundido al entrar y al salir.
  static const fadeTime = 0.6;

  /// Holgura alrededor de lo que envuelve (u).
  static const margin = 0.25;

  /// Lo que ocupa el jinete alrededor de su centro (u): el viajero mide
  /// ~0,49 u (dibujado ×1,8).
  static const riderReach = 0.35;

  /// Cuánto se ve (0–1, suave).
  double fade = 0;

  /// Radio actual (u); sigue al pedido sin saltos.
  double radius = 0;

  /// Centro actual.
  final Vector3 center = Vector3.zero();

  bool get visible => fade > 0.001;

  /// Un paso: [on] si vas montado bajo el agua; [wantCenter] y
  /// [wantRadius], lo que envuelve ahora.
  void step(
    double dt, {
    required bool on,
    required Vector3 wantCenter,
    required double wantRadius,
  }) {
    final wasHidden = fade <= 0.001;
    final d = dt / fadeTime;
    fade = (fade + (on ? d : -d)).clamp(0.0, 1.0);
    // Recién aparece: ya del tamaño justo (crece solo con el fundido).
    if (radius <= 0 || wasHidden) {
      radius = wantRadius;
      center.setFrom(wantCenter);
      return;
    }
    // El centro va pegado (la montura nada rápido); el radio se acomoda
    // en ~0,3 s cuando la criatura se estira o encoge.
    center.setFrom(wantCenter);
    final k = 1 - math.exp(-10 * dt);
    radius += (wantRadius - radius) * k;
  }

  /// Opacidad del dibujo (0–1), con la curva suave del fundido.
  double get shown => fade * fade * (3 - 2 * fade);

  /// La esfera que envuelve la columna de la criatura ([pos] x, y, z por
  /// eslabón; [radii]) y al jinete en [rider]: centro entre los dos
  /// extremos y radio hasta el borde más lejano, más [margin].
  static (Vector3, double) enclose(
    Float64List pos,
    Float64List radii,
    Vector3 rider,
  ) {
    // Centro: el medio de la caja que contiene todo (barato y estable).
    final lo = rider - Vector3.all(riderReach);
    final hi = rider + Vector3.all(riderReach);
    for (var i = 0; i < radii.length; i++) {
      final r = radii[i];
      for (var a = 0; a < 3; a++) {
        final v = pos[i * 3 + a];
        lo[a] = math.min(lo[a], v - r);
        hi[a] = math.max(hi[a], v + r);
      }
    }
    final c = (lo + hi)..scale(0.5);
    var reach = rider.distanceTo(c) + riderReach;
    for (var i = 0; i < radii.length; i++) {
      final dx = pos[i * 3] - c.x,
          dy = pos[i * 3 + 1] - c.y,
          dz = pos[i * 3 + 2] - c.z;
      reach = math.max(
        reach,
        math.sqrt(dx * dx + dy * dy + dz * dz) + radii[i],
      );
    }
    return (c, reach + margin);
  }
}
