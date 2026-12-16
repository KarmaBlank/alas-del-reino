import 'dart:math' as math;

/// La capa de irregularidad común de las cuevas v3 (`cuevas_v3.md` §4.3):
/// piezas exactas (o casi) que usan todas las galerías, el cañón y las
/// salas. Todo SDF: negativo en el aire, |∇| ≈ 1.

/// Un serpenteo: suma de senos de costado sobre un eje recto. Analítico, así
/// que el punto más cercano sale exacto por Newton (con estas curvaturas la
/// distancia de primer orden no alcanza).
class Meander {
  Meander(this.waves);

  /// (número de onda, amplitud, fase).
  final List<({double k, double amp, double phase})> waves;

  /// Corrimiento de costado y sus dos derivadas a [a] (más [shift] a lo
  /// largo, para la migración del cañón).
  (double, double, double) eval(double a, [double shift = 0]) {
    var f = 0.0, f1 = 0.0, f2 = 0.0;
    for (final w in waves) {
      final x = w.k * (a + shift) + w.phase;
      final sn = math.sin(x), cs = math.cos(x);
      f += w.amp * sn;
      f1 += w.amp * w.k * cs;
      f2 -= w.amp * w.k * w.k * sn;
    }
    return (f, f1, f2);
  }

  /// La curvatura más grande posible (1/u).
  double get maxCurvature =>
      waves.fold(0.0, (s, w) => s + w.amp * w.k * w.k);

  /// El punto de la curva más cercano a (a, b): su distancia de costado con
  /// signo (+ a la izquierda de la curva) y dónde cae a lo largo. [extra]
  /// suma otra curva (f, f′, f″) a la propia (el cañón sobre la galería).
  static ({double lateral, double along}) nearest(
      double a, double b, (double, double, double) Function(double) curve) {
    var x = a;
    for (var i = 0; i < 6; i++) {
      final (f, f1, f2) = curve(x);
      final g1 = (x - a) + (f - b) * f1;
      final g2 = 1 + f1 * f1 + (f - b) * f2;
      final step = g2 > 0.2 ? g1 / g2 : g1.sign * 0.5;
      x -= step.clamp(-1.5, 1.5);
      if (step.abs() < 1e-4) break;
    }
    final (f, f1, _) = curve(x);
    final dx = a - x, dy = b - f;
    final d = math.sqrt(dx * dx + dy * dy);
    final sign = (dy - f1 * dx) < 0 ? -1.0 : 1.0;
    return (lateral: sign * d, along: x);
  }
}

/// El SDF exacto de un rectángulo de esquinas redondas en el plano de la
/// sección: [s] de costado (≥ 0), [t] en vertical; semiancho [halfW], de
/// [bottom] a [top], radio [rTop] en las esquinas de arriba y [rBottom] en
/// las de abajo.
double roundRect(double s, double t, double halfW, double bottom, double top,
    double rTop, double rBottom) {
  final mid = 0.5 * (bottom + top), halfH = 0.5 * (top - bottom);
  final cap = 0.95 * math.min(halfW, halfH);
  final r = math.min(t > mid ? rTop : rBottom, cap);
  final qx = s - halfW + r, qy = (t - mid).abs() - halfH + r;
  final ox = math.max(qx, 0.0), oy = math.max(qy, 0.0);
  return math.min(math.max(qx, qy), 0.0) + math.sqrt(ox * ox + oy * oy) - r;
}

/// Extruir un SDF de sección [d] a lo largo, con tapas planas: [over] es
/// cuánto se pasa de la punta (negativo adentro).
double capEnds(double d, double over) {
  final ox = math.max(d, 0.0), oy = math.max(over, 0.0);
  return math.min(math.max(d, over), 0.0) + math.sqrt(ox * ox + oy * oy);
}

/// Una caja de esquinas redondas en el mundo: un nicho (aire) o un
/// contrafuerte (roca) en la pared. Exacta.
class RoundedBox {
  RoundedBox(this.c, this.axes, this.half, this.radius, this.along);

  final (double, double, double) c;
  final List<(double, double, double)> axes;
  final (double, double, double) half;
  final double radius;

  /// Dónde cae a lo largo del pasillo (para descartar rápido) y su
  /// semidiagonal.
  final double along;
  double get reach =>
      math.sqrt(half.$1 * half.$1 + half.$2 * half.$2 + half.$3 * half.$3);

  double distance(double px, double py, double pz) {
    final qx = px - c.$1, qy = py - c.$2, qz = pz - c.$3;
    final (u1, u2, u3) = (axes[0], axes[1], axes[2]);
    final x = (qx * u1.$1 + qy * u1.$2 + qz * u1.$3).abs() - half.$1 + radius;
    final y = (qx * u2.$1 + qy * u2.$2 + qz * u2.$3).abs() - half.$2 + radius;
    final z = (qx * u3.$1 + qy * u3.$2 + qz * u3.$3).abs() - half.$3 + radius;
    final ox = math.max(x, 0.0), oy = math.max(y, 0.0), oz = math.max(z, 0.0);
    return math.sqrt(ox * ox + oy * oy + oz * oz) +
        math.min(math.max(x, math.max(y, z)), 0.0) -
        radius;
  }
}
