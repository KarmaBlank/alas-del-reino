import 'dart:math' as math;

import 'package:vector_math/vector_math.dart' as vm;

/// Los tiempos y las curvas del tráiler (`trailer.md` §3). Dart puro.
abstract final class TrailerPlan {
  /// Imagen quieta antes de la acción (s).
  static const stillSec = 2.5;

  /// El día en 1.ª persona (s) y cuánto gira la vista (rad) y sube. La
  /// toma quieta mira [dayYaw] a la izquierda de la montaña; el giro la
  /// centra.
  static const daySec = 3.5;
  static const dayYaw = 14 * math.pi / 180, dayPitch = -0.03;

  /// El timelapse (s) y las horas por defecto (v1: de la tarde dorada a
  /// la mañana; la v2 elige la hora por el sol del lugar).
  static const nightSec = 4.6;
  static const startHour = 16.85, endHour = 7.4;

  /// La noche del timelapse: del anochecer al alba se le da casi la mitad
  /// del tiempo (que se note: estrellas), el día pasa rápido.
  static const duskHour = 19.6, dawnHour = 5.3;
  static const duskAt = 0.3, dawnAt = 0.74;

  /// El ave se llama a los [callAt] s del timelapse (llega cuando
  /// amanece) y la toma la espera hasta [mountWait] s.
  static const callAt = 3.0, mountWait = 6.0;

  /// La subida (s) y la altura sobre el mar a la que se suelta: encima de
  /// la capa alta de nubes (360–510 u, `clouds.md` §12).
  static const climbSec = 11.0, releaseAboveSea = 720.0;

  /// Lo que avanza el ave hacia el titán mientras sube (u).
  static const climbReach = 170.0;

  /// La caída: cuándo se llama al ave (s desde que te sueltas), el tope
  /// para que te atrape, y de qué a qué distancia se aleja la cámara.
  static const fallCallAt = 2.4, catchWait = 8.0;

  /// En picada (W) los primeros segundos: cruza la nube alta de abajo. La
  /// picada del juego llega a 30 u/s (cruzar 300 u tomaba 10 s): en
  /// [plungeSec] s el guion baja [plungeDrop] u con easing y después
  /// sigue la física, ya abierto (S, ~8 u/s), y el ave lo atrapa.
  static const fallDiveSec = 3.4, plungeSec = 3.6, plungeDrop = 280.0;

  /// Desde cuándo frena la caída abriéndose (S, la de verdad): en picada
  /// cae casi tan rápido como vuela el ave y no lo alcanza.
  static const fallBrakeAt = 3.4;
  static const fallCamFrom = 1.5, fallCamTo = 7.0, fallCamSec = 2.2;

  /// La bajada al lago (s) y a qué altura sobre el suelo la suelta el
  /// guion (el resto lo hace el ave).
  static const descendSec = 7.0, handOffAbove = 2.0;

  /// La cámara fija del final de la bajada: a esta altura sobre la orilla
  /// (u), bajo las copas de los árboles.
  static const shoreEye = 2.0;

  /// La pesca: carga (s) y lo que dura el plano del lago al final.
  static const chargeSec = 0.9, endShotSec = 2.6;

  /// El cielo de la segunda mitad: más nubes, sin lluvia (la lluvia
  /// empieza en 0,42, `clima`).
  static const cloudyIntensity = 0.32;

  /// El clima de la foto «con viento» de `--espejo` (`water.md` §14).
  static const windyIntensity = 0.8;

  /// Cuánto espera el terreno a cargar en el lugar antes de grabar (s).
  static const settleSec = 6.0;

  /// Ease in-out cúbico: 0 → 1 sin tirones al empezar ni al terminar.
  static double ease(double t) {
    final k = t.clamp(0.0, 1.0);
    return k < 0.5 ? 4 * k * k * k : 1 - math.pow(-2 * k + 2, 3) / 2;
  }

  /// Ease in-out suave (smoothstep).
  static double smooth(double t) {
    final k = t.clamp(0.0, 1.0);
    return k * k * (3 - 2 * k);
  }

  /// La hora del timelapse con [k] 0..1: de [startHour] a [endHour] del
  /// día siguiente, siempre hacia adelante (0–24).
  static double nightHour(double k) => timelapseHour(k, startHour, endHour);

  /// La hora del timelapse con [k] 0..1, de [from] a [to] (del día
  /// siguiente si hace falta: siempre pasa una noche), siempre hacia
  /// adelante: rápido de día, despacio de noche ([duskAt]..[dawnAt]), con
  /// arranque y final suaves (curva cúbica monótona).
  static double timelapseHour(double k, double from, double to) {
    var span = (to - from) % 24;
    if (span < 6) span += 24;
    final eDusk = (duskHour - from) % 24;
    final eDawn = eDusk + (dawnHour - duskHour) % 24;
    final double e;
    if (eDusk <= 0.5 || eDawn >= span - 0.5) {
      e = span * ease(k);
    } else {
      e = monotone(const [0, duskAt, dawnAt, 1], [0, eDusk, eDawn, span],
          k.clamp(0.0, 1.0));
    }
    return (from + e) % 24;
  }

  /// Curva cúbica monótona (Fritsch–Carlson) por los puntos ([xs], [ys]),
  /// con pendiente cero en las puntas.
  static double monotone(List<double> xs, List<double> ys, double x) {
    final n = xs.length;
    final d = [
      for (var i = 0; i < n - 1; i++)
        (ys[i + 1] - ys[i]) / (xs[i + 1] - xs[i]),
    ];
    final m = List<double>.filled(n, 0);
    for (var i = 1; i < n - 1; i++) {
      m[i] = d[i - 1] * d[i] <= 0 ? 0 : (d[i - 1] + d[i]) / 2;
    }
    for (var i = 0; i < n - 1; i++) {
      if (d[i] == 0) {
        m[i] = m[i + 1] = 0;
        continue;
      }
      final a = m[i] / d[i], b = m[i + 1] / d[i];
      final h = a * a + b * b;
      if (h > 9) {
        final t = 3 / math.sqrt(h);
        m[i] = t * a * d[i];
        m[i + 1] = t * b * d[i];
      }
    }
    var i = 0;
    while (i < n - 2 && x > xs[i + 1]) {
      i++;
    }
    final w = xs[i + 1] - xs[i];
    final t = ((x - xs[i]) / w).clamp(0.0, 1.0);
    final t2 = t * t, t3 = t2 * t;
    return (2 * t3 - 3 * t2 + 1) * ys[i] +
        (t3 - 2 * t2 + t) * w * m[i] +
        (-2 * t3 + 3 * t2) * ys[i + 1] +
        (t3 - t2) * w * m[i + 1];
  }

  /// La altura (sobre el mar) de la subida con [k] 0..1, de [from] a
  /// [releaseAboveSea]: arranca suave, va rápido en medio y llega suave
  /// (smoothstep: la punta es 1,5 × la media, ~100 u/s; con el cúbico
  /// pasaba de 200).
  static double climbAltitude(double from, double k) =>
      from + (releaseAboveSea - from) * smooth(k);

  /// La altura de la bajada con [k] 0..1, de [from] a [to]: empieza a
  /// caer de a poco y termina planeando (sin frenazo al final).
  static double descendAltitude(double from, double to, double k) {
    final e = 1 - math.pow(1 - k.clamp(0.0, 1.0), 2.2).toDouble();
    return from + (to - from) * (0.35 * ease(k) + 0.65 * e);
  }

  /// Cuánto bajó la picada del guion a [t] s de soltarse (u).
  static double plunge(double t) => plungeDrop * smooth(t / plungeSec);

  /// La distancia de la cámara en la caída a [t] s de soltarse.
  static double fallCamDistance(double t) =>
      fallCamFrom + (fallCamTo - fallCamFrom) * smooth(t / fallCamSec);
}

/// Una orilla para el tráiler (`trailer.md` §2): dónde se para el
/// viajero, el punto del lago al que mira y su puntaje.
typedef ShoreSpot = ({
  vm.Vector3 stand,
  vm.Vector3 lake,
  double score,
  double lakeShare,
  double slope,
});

/// Busca la orilla de un lago cerca de [from] (una dirección unitaria del
/// planeta). No conoce el mundo: pregunta con [isLake] (agua de lago, no
/// mar), [isWater] y [ground] (radio del suelo o de la superficie del
/// agua) por direcciones unitarias. [radius] es el del planeta.
class ShoreFinder {
  ShoreFinder({
    required this.isLake,
    required this.isWater,
    required this.ground,
    required this.radius,
    this.titans = const [],
  });

  final bool Function(vm.Vector3 dir) isLake;
  final bool Function(vm.Vector3 dir) isWater;
  final double Function(vm.Vector3 dir) ground;
  final double radius;

  /// Centros de los titanes (para el puntaje: uno cerca, mejor).
  final List<vm.Vector3> titans;

  static const maxReach = 2000.0, ringStep = 40.0, rays = 32;
  static const minShare = 0.6, maxSlope = 0.3, maxAbove = 2.5;

  /// La dirección a [u] unidades sobre el suelo de [from] hacia [t].
  vm.Vector3 _walk(vm.Vector3 from, vm.Vector3 t, double u) =>
      (from * radius + t * u).normalized();

  /// La mejor orilla alrededor de [from] (mejor, el centro de un lago)
  /// hasta [reach] u, o null si no hay.
  ShoreSpot? find(vm.Vector3 from, {double reach = maxReach}) {
    final up = from.normalized();
    final e1 = _anyTangent(up), e2 = up.cross(e1)..normalize();
    ShoreSpot? best;
    for (var rho = ringStep * 0.5; rho <= reach; rho += ringStep) {
      for (var i = 0; i < rays; i++) {
        final a = i / rays * 2 * math.pi;
        final t = e1 * math.cos(a) + e2 * math.sin(a);
        final d = _walk(up, t, rho);
        if (!isLake(d)) continue;
        final spot = _shoreOf(d, distance: rho);
        if (spot != null && (best == null || spot.score > best.score)) {
          best = spot;
        }
      }
      // Una buena cerca basta: no seguir lejos (la carga del lugar).
      if (best != null && best.score > 1.2 && rho > 200) break;
    }
    return best;
  }

  /// Desde un punto del lago, la orilla más plana con el lago delante.
  ShoreSpot? _shoreOf(vm.Vector3 lake, {required double distance}) {
    final up = lake;
    final e1 = _anyTangent(up), e2 = up.cross(e1)..normalize();
    final water = ground(lake);
    ShoreSpot? best;
    for (var i = 0; i < 16; i++) {
      final a = i / 16 * 2 * math.pi;
      final t = e1 * math.cos(a) + e2 * math.sin(a);
      // Camina hasta la tierra.
      double? shore;
      for (var u = 2.0; u <= 90; u += 2) {
        if (!isWater(_walk(up, t, u))) {
          shore = u;
          break;
        }
      }
      if (shore == null || shore < 14) continue;
      final standDir = _walk(up, t, shore + 3);
      final aheadDir = _walk(up, t, shore + 5);
      if (isWater(standDir) || isWater(aheadDir)) continue;
      final h = ground(standDir);
      final slope = (ground(aheadDir) - h).abs() / 2;
      final above = h - water;
      if (slope > maxSlope || above > maxAbove || above < 0) continue;
      // Lo que se ve del lago: un círculo de 25 u alrededor de un punto
      // a 12 u de la orilla, hacia adentro.
      final look = _walk(up, t, shore - 12);
      final share = _share(look);
      if (share < minShare) continue;
      final titan = _nearestTitan(standDir * h);
      final score = share +
          (1 - slope / maxSlope) * 0.4 -
          distance / maxReach * 0.6 +
          (titan < 3000 ? 0.4 * (1 - titan / 3000) : 0);
      if (best == null || score > best.score) {
        best = (
          stand: standDir * h,
          lake: look * ground(look),
          score: score,
          lakeShare: share,
          slope: slope,
        );
      }
    }
    return best;
  }

  double _share(vm.Vector3 at) {
    final e1 = _anyTangent(at), e2 = at.cross(e1)..normalize();
    var wet = 0, all = 0;
    for (final u in const [8.0, 16.0, 25.0]) {
      for (var i = 0; i < 12; i++) {
        final a = i / 12 * 2 * math.pi;
        all++;
        if (isLake(_walk(at, e1 * math.cos(a) + e2 * math.sin(a), u))) {
          wet++;
        }
      }
    }
    return wet / all;
  }

  double _nearestTitan(vm.Vector3 p) {
    var best = double.infinity;
    for (final c in titans) {
      final flat = c.normalized() * p.length;
      best = math.min(best, flat.distanceTo(p));
    }
    return best;
  }

  static vm.Vector3 _anyTangent(vm.Vector3 up) {
    final a = up.x.abs() < 0.9 ? vm.Vector3(1, 0, 0) : vm.Vector3(0, 1, 0);
    return (a - up * a.dot(up))..normalize();
  }
}
