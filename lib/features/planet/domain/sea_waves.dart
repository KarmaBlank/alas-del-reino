import 'dart:math' as math;
import 'dart:typed_data';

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
  SeaWaves._(this._crossed, this._rolling);

  /// Cuántas ondas lleva el mar (el shader del agua espera exactamente
  /// estas).
  static const count = 8;

  /// El mar por defecto: ocho marejadas de largos distintos que viajan en
  /// dos familias de direcciones (`water.md` §19). Al no ser múltiplos entre
  /// sí, el dibujo casi no se repite.
  factory SeaWaves.calm() => SeaWaves._(_build(false), _build(true));

  static List<SeaWave> _build(bool rolling) => [
    for (final (i, (dir, wavelength, amplitude, phase)) in _calm.indexed)
      SeaWave(
        direction: rolling
            ? ((i.isEven ? _familyA : _familyB).normalized() + _spread[i])
                .normalized()
            : dir.normalized(),
        wavelength: wavelength,
        amplitude: amplitude,
        phase: phase,
      ),
  ];

  /// Hasta qué etapa de `water.md` §19 va el mar (`--olas N`, para
  /// comparar en el mismo lugar): 0 el de antes, con el corrimiento al
  /// revés; 1 crestas al derecho; 2 olas de mar abierto; 3 con espuma.
  static int stage = 3;

  // Las dos direcciones del mar abierto, casi cruzadas: sobre la esfera una
  // sola se apaga donde apunta hacia arriba. Cada onda se aparta un poco de
  // la suya, así los frentes no son infinitos.
  static final _familyA = Vector3(0.62, 0.3, 0.72);
  static final _familyB = Vector3(-0.55, 0.8, 0.15);
  static final _spread = <Vector3>[
    Vector3.zero(),
    Vector3.zero(),
    Vector3(0.25, -0.3, 0.1),
    Vector3(0.25, 0.1, -0.3),
    Vector3(-0.2, 0.35, 0.2),
    Vector3(-0.2, -0.3, 0.35),
    Vector3(0.4, 0.3, -0.3),
    Vector3(0.1, 0.4, 0.45),
  ];

  /// Altura de cada onda en mar abierto (`water.md` §19.2), en calma. El
  /// peso va en las de 13–31 u: en las de 43–61 u la misma altura se lee
  /// como una loma suave.
  static const _open = <double>[
    0.15, 0.25, 0.55, 0.60, 0.46, 0.32, 0.19, 0.11, //
  ];

  /// Cuánto crece cada una con tormenta plena.
  static const _openStorm = <double>[
    3.2, 2.8, 2.0, 1.6, 1.45, 1.35, 1.25, 1.2, //
  ];

  /// Cuánto se corre el agua hacia la cresta: la suma de todas las ondas,
  /// en pendiente. Pasa de 1, pero como van en direcciones distintas la ola
  /// no llega a doblarse (el agua se junta hasta 0,23; 0 sería doblarse).
  static const _openPinch = 1.3;

  /// Lo mismo en la costa, por onda (× 8 ondas = 0,6).
  static const _coastPinch = 0.075;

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

  /// Cuánto es mar abierto sobre [depth] u de agua: 0 hasta 5 u, 1 desde
  /// 14 u (casi la mitad del mar). Igual que `water.fmat` (`open`).
  static double openAt(double depth) {
    if (stage < 2) return 0;
    final t = ((depth - 5) / 9).clamp(0.0, 1.0);
    return t * t * (3 - 2 * t);
  }

  final List<SeaWave> _crossed, _rolling;

  /// Las ondas de ahora.
  List<SeaWave> get waves => stage < 2 ? _crossed : _rolling;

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

  /// La amplitud de la ola [i] en mar abierto con el [storm] de ahora.
  double openAmplitudeOf(int i) =>
      _open[i] * (1 + storm * (_openStorm[i] - 1));

  /// Corrimiento por altura en mar abierto: reparte [_openPinch] entre las
  /// ondas según lo que inclina cada una.
  double get openSlide {
    var sum = 0.0;
    for (var i = 0; i < count; i++) {
      sum += openAmplitudeOf(i) * waves[i].k;
    }
    return _openPinch / sum;
  }

  /// Corrimiento de cada onda en la costa, por su largo.
  double get coastSlide => stage < 1 ? -_coastPinch : _coastPinch;

  final _along = Float64List(count * 3);
  final _amp = Float64List(count), _slide = Float64List(count);

  /// Cuánto sube el agua en el punto [p] (al nivel del mar) en el tiempo
  /// [t], con [calm] 0..1 de oleaje y [open] 0..1 de mar abierto
  /// ([openAt]).
  ///
  /// Las olas también corren el agua de costado, así que la que está en
  /// [p] salió de otro lado: se busca de dónde, en cinco vueltas (error
  /// < 0,02 u, `water.md` §19.2). Es lo que dibuja `water.fmat`.
  double surface(Vector3 p, double t, {double calm = 1, double open = 0}) {
    if (calm <= 0) return 0;
    final list = waves;
    final inv = 1 / p.length;
    final ux = p.x * inv, uy = p.y * inv, uz = p.z * inv;
    final wide = openSlide, coast = coastSlide;
    for (var i = 0; i < count; i++) {
      final w = list[i], d = w.direction;
      final dot = d.x * ux + d.y * uy + d.z * uz;
      _along[i * 3] = d.x - ux * dot;
      _along[i * 3 + 1] = d.y - uy * dot;
      _along[i * 3 + 2] = d.z - uz * dot;
      final big = openAmplitudeOf(i);
      _amp[i] = calm * (amplitudeOf(i) * (1 - open) + big * open);
      _slide[i] = calm * (coast / w.k * (1 - open) + big * wide * open);
    }
    var x = p.x, y = p.y, z = p.z;
    for (var turn = 0; turn < 5; turn++) {
      var sx = 0.0, sy = 0.0, sz = 0.0;
      for (var i = 0; i < count; i++) {
        final w = list[i], d = w.direction;
        final s = _slide[i] *
            math.cos(w.k * (d.x * x + d.y * y + d.z * z) -
                w.omega * t +
                w.phase);
        sx += _along[i * 3] * s;
        sy += _along[i * 3 + 1] * s;
        sz += _along[i * 3 + 2] * s;
      }
      x = p.x - sx;
      y = p.y - sy;
      z = p.z - sz;
    }
    var h = 0.0;
    for (var i = 0; i < count; i++) {
      final w = list[i], d = w.direction;
      h += _amp[i] *
          math.sin(
              w.k * (d.x * x + d.y * y + d.z * z) - w.omega * t + w.phase);
    }
    return h;
  }

  /// Cuánto sube (o baja) la marejada de la costa en el punto [p] del mundo
  /// en el tiempo [t], sin contar el corrimiento ([surface] sí lo cuenta).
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
