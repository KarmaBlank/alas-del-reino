import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

import '../../flight/domain/flight_physics.dart';

/// Cómo termina la cola.
enum TailStyle {
  /// Abanico de plumas (águila).
  fan,

  /// Abanico más dos plumas largas que ondean (fénix).
  streamers,
}

/// Penacho en la cabeza.
enum CrestStyle { none, plume, twin }

/// Una paleta de ave mítica (`mount.md` §13.2).
class BirdPalette {
  const BirdPalette({
    required this.name,
    required this.back,
    required this.coverts,
    required this.flight,
    required this.tip,
    required this.belly,
    required this.head,
    required this.beak,
    required this.eye,
    this.glow = false,
  });

  final String name;

  /// Lomo, coberteras (filas de arriba del ala), plumas de vuelo, puntas,
  /// pecho, cabeza, pico y ojo.
  final Vector3 back, coverts, flight, tip, belly, head, beak, eye;

  /// Puntas encendidas (brillo propio).
  final bool glow;
}

Vector3 _c(int hex) => Vector3(
  ((hex >> 16) & 255) / 255,
  ((hex >> 8) & 255) / 255,
  (hex & 255) / 255,
);

final List<BirdPalette> birdPalettes = [
  BirdPalette(
    name: 'bronce dorado',
    back: _c(0x6b3a1f),
    coverts: _c(0xa0522d),
    flight: _c(0x4a4250),
    tip: _c(0x2b2833),
    belly: _c(0xc98a4b),
    head: _c(0xc8913f),
    beak: _c(0xf0c75a),
    eye: _c(0xffc23a),
  ),
  BirdPalette(
    name: 'fénix carmesí',
    back: _c(0x8a1a12),
    coverts: _c(0xd2401a),
    flight: _c(0xf08a24),
    tip: _c(0xffd35a),
    belly: _c(0xe8742a),
    head: _c(0xd8401c),
    beak: _c(0xf3d27a),
    eye: _c(0xfff0a0),
    glow: true,
  ),
  BirdPalette(
    name: 'escarcha',
    back: _c(0xc7d8ee),
    coverts: _c(0x7fa3d8),
    flight: _c(0x3f63a8),
    tip: _c(0x1f2f66),
    belly: _c(0xeef3fb),
    head: _c(0xe4eefa),
    beak: _c(0xb9c7d8),
    eye: _c(0x8fe8ff),
  ),
  BirdPalette(
    name: 'esmeralda',
    back: _c(0x0f5a45),
    coverts: _c(0x1f8a63),
    flight: _c(0x0d3d4a),
    tip: _c(0xe2b84a),
    belly: _c(0x9bd08a),
    head: _c(0x16735a),
    beak: _c(0xe8c86a),
    eye: _c(0xffd84a),
  ),
  BirdPalette(
    name: 'crepúsculo violeta',
    back: _c(0x3c2459),
    coverts: _c(0x6c3f8f),
    flight: _c(0x2a1f4a),
    tip: _c(0xf28a5a),
    belly: _c(0xc58fb8),
    head: _c(0x5a3880),
    beak: _c(0xf2c27a),
    eye: _c(0xffb0e0),
  ),
  BirdPalette(
    name: 'obsidiana y brasa',
    back: _c(0x17141c),
    coverts: _c(0x2c2530),
    flight: _c(0x201b24),
    tip: _c(0xff7a1a),
    belly: _c(0x3a2e33),
    head: _c(0x241f29),
    beak: _c(0xd8b070),
    eye: _c(0xff6a20),
    glow: true,
  ),
  BirdPalette(
    name: 'nieve y oro',
    back: _c(0xf1ece2),
    coverts: _c(0xe6dccb),
    flight: _c(0xd8c49a),
    tip: _c(0xc99a3a),
    belly: _c(0xfbf8f2),
    head: _c(0xf6f2ea),
    beak: _c(0xe8b84a),
    eye: _c(0x6ac8ff),
  ),
  BirdPalette(
    name: 'tormenta',
    back: _c(0x4a525e),
    coverts: _c(0x6c7886),
    flight: _c(0x2c3442),
    tip: _c(0x161c28),
    belly: _c(0xb8c2cc),
    head: _c(0x5c6672),
    beak: _c(0xd8d0b8),
    eye: _c(0xa8f0ff),
  ),
];

/// Todo lo que define a un ave (`mount.md` §13.2). Sale entero de [seed]:
/// la misma semilla da la misma ave en cualquier máquina.
class BirdGenome {
  BirdGenome._({
    required this.seed,
    required this.size,
    required this.palette,
    required this.hueShift,
    required this.wingLength,
    required this.tailLength,
    required this.tail,
    required this.crest,
    required this.neckLength,
    required this.beakHook,
    required this.bands,
    required this.plumpness,
  });

  factory BirdGenome.fromSeed(int seed) {
    final r = math.Random(seed * 7919 + 17);
    double between(double a, double b) => a + (b - a) * r.nextDouble();
    final palette = birdPalettes[r.nextInt(birdPalettes.length)];
    return BirdGenome._(
      seed: seed,
      size: between(minSize, maxSize),
      palette: palette,
      hueShift: between(-0.06, 0.06),
      wingLength: between(0.9, 1.3),
      tailLength: between(0.8, 1.5),
      tail: palette.glow || r.nextDouble() < 0.3
          ? TailStyle.streamers
          : TailStyle.fan,
      crest: CrestStyle.values[r.nextInt(CrestStyle.values.length)],
      neckLength: between(0.85, 1.25),
      beakHook: between(0.6, 1.0),
      bands: r.nextInt(3),
      plumpness: between(0.9, 1.15),
    );
  }

  /// Escala del ave. Con la mínima el cuerpo ya mide [bodyLength] ×
  /// [minSize] ≈ 0,69 u: 2,5 veces el viajero, lo justo para ir agachado
  /// en el lomo; la máxima, ~4,5 veces (la referencia del dueño).
  static const minSize = 0.65;
  static const maxSize = 1.15;

  /// Largo del cuerpo a escala 1 (pecho a cola, sin cola).
  static const bodyLength = 1.06;

  final int seed;
  final double size;
  final BirdPalette palette;

  /// Corrimiento pequeño del tono de la paleta (cada ave algo distinta).
  final double hueShift;
  final double wingLength, tailLength, neckLength, beakHook, plumpness;
  final TailStyle tail;
  final CrestStyle crest;

  /// Bandas oscuras en las plumas de vuelo (0–2).
  final int bands;

  /// De punta a punta de ala (u), aproximado.
  double get wingspan => size * (0.72 + 2 * 1.45 * wingLength);

  /// Altura del centro del cuerpo sobre los pies.
  double get groundOffset => 0.55 * size;

  /// Radio para chocar con rocas y árboles.
  double get bodyRadius => 0.45 * size;

  /// Cuánto arriba del centro va sentado el viajero.
  double get saddleHeight => 0.36 * size;

  /// Física del ave montada: la de siempre, escalada a su tamaño. Las más
  /// grandes son algo más rápidas y pesadas al girar.
  FlightTuning get tuning => FlightTuning(
    walkSpeed: 2.4 * size,
    runSpeed: 6 * size,
    groundTurnRate: 2 / size,
    groundOffset: groundOffset,
    bodyRadius: bodyRadius,
    jumpLift: 4.5,
    stepDownToFall: 0.6 * size,
    cruiseSpeed: 6 + size,
    minAirSpeed: 2.5,
    maxSpeed: 22 + 3 * size,
    boostAccel: 6,
    airTurnRate: 1.5 / math.sqrt(size),
    // El ave no se zambulle: al tocar el agua se posa y flota.
    diveMinSink: 1e9,
    faceTurnRate: 4 / size,
  );

  /// Un color de la paleta con el corrimiento de tono de esta ave.
  Vector3 tint(Vector3 color) => _hueRotate(color, hueShift);

  static Vector3 _hueRotate(Vector3 c, double turns) {
    // Rotación de tono alrededor del eje gris (Rodrigues en RGB).
    final a = turns * 2 * math.pi;
    final k = Vector3.all(1 / math.sqrt(3));
    final cos = math.cos(a), sin = math.sin(a);
    final out = c * cos + k.cross(c) * sin + k * (k.dot(c) * (1 - cos));
    return Vector3(
      out.x.clamp(0.0, 1.0),
      out.y.clamp(0.0, 1.0),
      out.z.clamp(0.0, 1.0),
    );
  }
}
