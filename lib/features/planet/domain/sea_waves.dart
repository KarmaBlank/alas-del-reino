import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

import 'water_ripples.dart';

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

  // Las cuatro largas, algo más altas (`water.md` §15, oleaje que rueda;
  // antes 0,22 / 0,18 / 0,16 / 0,135): la tormenta sigue bajo 2,5 u.
  static final _calm = <(Vector3, double, double, double)>[
    (Vector3(0.62, 0.3, 0.72), 61, 0.28, 0.0),
    (Vector3(-0.4, 0.8, 0.45), 43, 0.23, 1.7),
    (Vector3(0.25, -0.55, 0.8), 31, 0.19, 3.1),
    (Vector3(-0.8, -0.2, -0.55), 23.7, 0.15, 4.4),
    (Vector3(0.5, 0.75, -0.42), 17.3, 0.11, 0.9),
    (Vector3(-0.15, -0.9, -0.4), 12.9, 0.09, 2.6),
    (Vector3(0.85, -0.35, 0.4), 9.4, 0.07, 5.2),
    (Vector3(-0.55, 0.25, 0.8), 6.8, 0.05, 3.8),
  ];

  /// Cuánto queda de la marejada sobre [depth] u de agua (`water.md` §17):
  /// 0 en la orilla, ~0,03 a 0,3 u, 0,5 a 1,5 u, 1 desde 3 u. Igual que
  /// `water.fmat` (`shore`): así lo que se ve y lo que flota coinciden y
  /// el agua nunca sube sobre una playa a ras del mar.
  static double shore(double depth) {
    final t = (depth / 3).clamp(0.0, 1.0);
    return t * t * (3 - 2 * t);
  }

  /// Lo más que sube el mar sobre [depth] u de agua: la mitad. En calma
  /// [shore] ya lo cumple; con tormenta recorta la cresta en lo bajo.
  static double shoreCap(double depth) => 0.5 * math.max(depth, 0.0);

  final List<SeaWave> waves;

  /// Las ondas de lo que toca el agua (estelas, chapuzones; `water.md`
  /// §11). No entran en [height]: el mundo las suma también en lagos.
  final WaterRipples ripples = WaterRipples();

  /// Oleaje del clima (`clima.md` §10.5): 0 la calma de siempre, 1 mar de
  /// tormenta. Lo pone el clima; el shader del agua recibe las mismas
  /// amplitudes ([amplitudeOf]), así lo que se ve y lo que flota coinciden.
  double storm = 0;

  /// Cuánto crece la ola [i] con tormenta plena: las largas (las primeras)
  /// mucho más que las cortas, como en un mar de verdad.
  static double stormGain(int i, int count) =>
      2.6 - 1.6 * i / math.max(1, count - 1);

  /// La amplitud de la ola [i] con el [storm] de ahora.
  double amplitudeOf(int i) =>
      waves[i].amplitude * (1 + storm * (stormGain(i, waves.length) - 1));

  /// Cuánto sube (o baja) el agua en el punto [p] del mundo en el tiempo [t].
  double height(Vector3 p, double t) {
    var h = 0.0;
    for (var i = 0; i < waves.length; i++) {
      final w = waves[i];
      h += amplitudeOf(i) *
          math.sin(w.k * w.direction.dot(p) - w.omega * t + w.phase);
    }
    return h;
  }

  /// La amplitud máxima posible (suma de todas).
  double get maxHeight {
    var sum = 0.0;
    for (var i = 0; i < waves.length; i++) {
      sum += amplitudeOf(i);
    }
    return sum;
  }
}
