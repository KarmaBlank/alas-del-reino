import 'dart:math' as math;
import 'dart:typed_data';

import 'village.dart';

/// Dónde está un aldeano a cierta hora (`aldeas_y_liga.md` §6). Se
/// reutiliza para no reservar memoria por cuadro.
class VillagerPose {
  double u = 0, v = 0, h = 0;

  /// Hacia dónde mira, en el plano de la aldea (radianes, 0 = +u).
  double heading = 0;
  bool moving = false;

  /// De noche está en su casa: no se dibuja.
  bool visible = true;
}

/// La rutina: 6–18 h en su trabajo, 18–21 h en la plaza, de noche en su
/// casa. Cada tramo empieza caminando por su camino a [speed] u/s.
/// Es función de la hora: en coop todos ven lo mismo.
class Routine {
  static const speed = 0.25;
  static const workAt = 6.0, plazaAt = 18.0, homeAt = 21.0;

  /// Escribe en [out] la pose de [p] a la hora local [hour] (0–24), con
  /// [secondsPerHour] segundos de juego por hora.
  static void pose(
    Villager p,
    double hour,
    double secondsPerHour,
    VillagerPose out,
  ) {
    final hh = ((hour - p.shift) % 24 + 24) % 24;
    final int leg;
    final double since;
    if (hh >= workAt && hh < plazaAt) {
      leg = 0;
      since = hh - workAt;
    } else if (hh >= plazaAt && hh < homeAt) {
      leg = 1;
      since = hh - plazaAt;
    } else {
      leg = 2;
      since = hh >= homeAt ? hh - homeAt : hh + 24 - homeAt;
    }
    final path = p.legs[leg];
    final walked = since * secondsPerHour * speed;
    final arrived = _along(path, walked, out);
    out.moving = !arrived;
    // Llegó a casa de noche: adentro.
    out.visible = !(leg == 2 && arrived);
  }

  /// Pone [out] a [dist] u del comienzo de [path] (u, v, h por punto);
  /// true si ya llegó al final.
  static bool _along(Float32List path, double dist, VillagerPose out) {
    final n = path.length ~/ 3;
    var left = dist;
    for (var i = 0; i < n - 1; i++) {
      final au = path[i * 3], av = path[i * 3 + 1], ah = path[i * 3 + 2];
      final bu = path[i * 3 + 3], bv = path[i * 3 + 4], bh = path[i * 3 + 5];
      final du = bu - au, dv = bv - av;
      final len = math.sqrt(du * du + dv * dv);
      if (len > 1e-6) out.heading = math.atan2(dv, du);
      if (left <= len) {
        final t = len < 1e-6 ? 1.0 : left / len;
        out
          ..u = au + du * t
          ..v = av + dv * t
          ..h = ah + (bh - ah) * t;
        return false;
      }
      left -= len;
    }
    out
      ..u = path[(n - 1) * 3]
      ..v = path[(n - 1) * 3 + 1]
      ..h = path[(n - 1) * 3 + 2];
    return true;
  }
}
