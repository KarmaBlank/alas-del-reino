import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

/// Una ola larga (marejada) que recorre el planeta.
class SeaWave {
  const SeaWave({
    required this.direction,
    required this.wavelength,
    required this.amplitude,
    required this.phase,
  });

  /// Hacia dónde viaja. Es un vector 3D: la ola es `sin(k · dot(dir, p))`,
  /// así que sobre la esfera sus crestas son círculos alrededor de [direction].
  final Vector3 direction;
  final double wavelength;
  final double amplitude;
  final double phase;

  double get k => 2 * math.pi / wavelength;

  /// Rapidez angular de una ola de agua honda (ω = √(g·k)), más lenta para
  /// que el mar se vea tranquilo.
  double get omega => math.sqrt(9.8 * k) * 0.55;
}

/// La marejada del mar. Es la misma fórmula en Dart (para flotar y
/// zambullirse) y en el shader del agua (para dibujarla), así lo que se ve y
/// lo que se siente coinciden. El shader recibe estas mismas ondas.
class SeaWaves {
  SeaWaves(this.waves);

  /// Cuántas ondas lleva el mar (el shader del agua espera exactamente
  /// estas).
  static const count = 8;

  /// El mar por defecto: ocho marejadas de largos distintos que viajan en
  /// direcciones cruzadas. Al no ser múltiplos entre sí, el dibujo casi no
  /// se repite.
  factory SeaWaves.calm() => SeaWaves([
    for (final (dir, wavelength, amplitude, phase) in _calm)
      SeaWave(
        direction: dir.normalized(),
        wavelength: wavelength,
        amplitude: amplitude,
        phase: phase,
      ),
  ]);

  static final _calm = <(Vector3, double, double, double)>[
    (Vector3(0.62, 0.3, 0.72), 61, 0.22, 0.0),
    (Vector3(-0.4, 0.8, 0.45), 43, 0.18, 1.7),
    (Vector3(0.25, -0.55, 0.8), 31, 0.16, 3.1),
    (Vector3(-0.8, -0.2, -0.55), 23.7, 0.135, 4.4),
    (Vector3(0.5, 0.75, -0.42), 17.3, 0.11, 0.9),
    (Vector3(-0.15, -0.9, -0.4), 12.9, 0.09, 2.6),
    (Vector3(0.85, -0.35, 0.4), 9.4, 0.07, 5.2),
    (Vector3(-0.55, 0.25, 0.8), 6.8, 0.05, 3.8),
  ];

  final List<SeaWave> waves;

  /// Cuánto sube (o baja) el agua en el punto [p] del mundo en el tiempo [t].
  double height(Vector3 p, double t) {
    var h = 0.0;
    for (final w in waves) {
      h +=
          w.amplitude *
          math.sin(w.k * w.direction.dot(p) - w.omega * t + w.phase);
    }
    return h;
  }

  /// La amplitud máxima posible (suma de todas).
  double get maxHeight => waves.fold(0.0, (s, w) => s + w.amplitude);
}
