/// Qué efecto suena y cuánto (`audio.md` §10): suelo de los pasos,
/// zancada, roce de hierbas y el ¡pum! de los colosos. Dart puro: lo
/// prueba `flutter test`.
library;

import 'dart:math' as math;

import '../../player/domain/gait.dart';

import '../../planet/domain/biome.dart';

/// Suelo que se pisa (§10.2).
enum Surface { dirt, grass, rock, sand, water, snow }

/// Tipos de efecto que sabe sintetizar el isolate.
enum SfxKind {
  step,
  brush,
  whoosh,
  pickup,
  colossus,
  // Combate (§10.8.1): al final, los números viejos no cambian.
  swish,
  hitFlesh,
  hitHard,
  hitWet,
  clang,
  parry,
  cloth,
  bowString,
  // Hechizos (§10.8.1, `combate.md` §17.6).
  spellFire,
  spellIce,
  spellZap,
  spellEarth,
  spellWater,
  spellHeal,
  spellWind,
  // Recibir un golpe (`combate.md` §4.6.1): golpe sordo y resoplido.
  hurt,
  // Agotado (`combate.md` §4.1): respiración agitada.
  pant,
  // La capa grave de cada impacto (`combate.md` §18.11): el peso.
  thump,
  // El ave (§10.9): un golpe de ala al bajar, el viento en las plumas al
  // planear ([SfxEvent.length] s) y el grito cuando la llamas.
  flap,
  glide,
  birdCall,
  // El agua (§10.9): chapuzón; [SfxEvent.bright] es el tamaño (1 caer
  // de alto, ~0,5 entrar nadando, ~0,2 salir a la orilla).
  splash,
  // La pesca (§10.9): el sedal que zumba al lanzar y el «plop» del
  // corcho.
  lineCast,
  bobberPlop,
  // Los peces a la vista (§10.9.5): un «plop» chico de agua cuando un
  // pez salta o vuelve a caer, o una sombra sube (más finito). [bright]
  // es el tamaño (0,3 la sombra que sube, 1 el pez que cae).
  fishPlop,
  // La doma (`criaturas.md` §17.10.2): sube un corazón, dos notas suaves.
  heartUp,
  // Nadar (§10.11): una brazada, un murmullo grave y lento. El tono
  // baja con el tamaño (una montura grande, más grave; no más fuerte).
  swim,
}

/// Un efecto para el isolate (se manda como lista).
class SfxEvent {
  const SfxEvent(
    this.kind, {
    this.surface = Surface.dirt,
    this.gain = 1,
    this.pan = 0.5,
    this.pitch = 1,
    this.length = 0,
    this.bright = 1,
    this.delay = 0,
  });

  final SfxKind kind;
  final Surface surface;

  /// Fuerza 0..~1,5.
  final double gain;

  /// 0 izquierda, 0,5 centro, 1 derecha.
  final double pan;

  /// Tono relativo (más bajo = más pesado).
  final double pitch;

  /// Duración (s) del soplo de un hilo.
  final double length;

  /// Brillo 0..1 (el coloso lejano se oye apagado).
  final double bright;

  /// Segundos hasta que suena.
  final double delay;

  List<num> toList() =>
      [kind.index, surface.index, gain, pan, pitch, length, bright, delay];

  /// Lee un mensaje; null si no es un efecto.
  static SfxEvent? fromList(List<Object?> v) {
    if (v.length < 8 || v.any((x) => x is! num)) return null;
    final n = v.cast<num>();
    final k = n[0].toInt(), s = n[1].toInt();
    if (k < 0 || k >= SfxKind.values.length) return null;
    if (s < 0 || s >= Surface.values.length) return null;
    double c(num x, double lo, double hi) =>
        x.isFinite ? x.toDouble().clamp(lo, hi) : lo;
    return SfxEvent(
      SfxKind.values[k],
      surface: Surface.values[s],
      gain: c(n[2], 0, 2),
      pan: c(n[3], 0, 1),
      pitch: c(n[4], 0.25, 3),
      length: c(n[5], 0, 10),
      bright: c(n[6], 0, 1),
      delay: c(n[7], 0, 5),
    );
  }
}

/// Reglas de los efectos (`audio.md` §10).
abstract final class SfxRules {
  /// Rapidez mínima para dar pasos (u/s).
  static const minStepSpeed = 0.2;

  /// Ciclos de zancada por segundo del viajero a [speed] u/s: la misma
  /// cadencia que lo anima ([Gait.cycles]). Dos pasos por ciclo.
  static double travelerCycles(double speed) => Gait.cycles(speed);

  /// Ciclos por segundo del ave en el suelo (`bird_model.dart`: 8 rad/s).
  static const birdCycles = 8 / (2 * math.pi);

  /// Radio en el que la hierba alta o un arbusto rozan (u).
  static const brushRadius = 0.8;

  /// Suelo bajo los pies (§10.2). [color] es el del terreno (lineal) y
  /// [underSea], si los pies quedan bajo el nivel del mar.
  static Surface surface(Biome biome,
      {double r = 0, double g = 0, double b = 0, bool underSea = false}) {
    if (underSea || biome == Biome.deepSea || biome == Biome.shallowSea) {
      return Surface.water;
    }
    // La nieve tiñe el color hacia (0,87; 0,91; 0,95).
    if (r > 0.72 && g > 0.76 && b > 0.8) return Surface.snow;
    return switch (biome) {
      Biome.beach => Surface.sand,
      Biome.rock || Biome.cliffs || Biome.hills || Biome.snow => Surface.rock,
      Biome.meadow || Biome.dryGrass || Biome.tundra => Surface.grass,
      _ => Surface.dirt,
    };
  }

  /// Fuerza del roce de hierbas por paso (§10.3): con hierba alta o
  /// arbustos cerca, fuerte; solo en pradera, suave.
  static double brush({required bool tallPlants, required Surface surface}) =>
      tallPlants ? 0.9 : (surface == Surface.grass ? 0.35 : 0);

  /// El ¡pum! de una pisada de coloso a [distance] u, de tamaño relativo
  /// [size] (§10.6); null si está tan lejos que no se oye.
  static SfxEvent? colossusStep(double distance, double size) {
    final s = size <= 0 ? 1.0 : size;
    final d = distance.abs();
    if (d > 600 * s) return null;
    final k = d / (40 * s);
    final gain = math.min(1.5, s / (1 + k * k));
    if (gain < 0.003) return null;
    return SfxEvent(
      SfxKind.colossus,
      gain: gain,
      pitch: 1 / math.pow(s, 0.3).toDouble(),
      bright: (1 - d / (300 * s)).clamp(0.0, 1.0),
      delay: d / 340,
    );
  }
}

/// Cuenta pasos con una fase de zancada (§10.2): cada medio ciclo, un
/// pie toca el suelo.
class StepClock {
  double _phase = 0;
  int _foot = 0;

  /// Pie del último paso (0 izquierdo, 1 derecho).
  int get foot => _foot;

  /// Avanza [dt] s a [cycles] ciclos/s; devuelve cuántos pasos cayeron.
  /// Si [moving] es falso no cuenta y deja el pie arriba a medio paso,
  /// para que al arrancar el primero llegue pronto.
  int advance(double dt, double cycles, {required bool moving}) {
    if (!moving) {
      _phase = 0.35;
      return 0;
    }
    _phase += dt * cycles * 2;
    var steps = 0;
    while (_phase >= 1) {
      _phase -= 1;
      _foot ^= 1;
      steps++;
    }
    return steps;
  }
}
