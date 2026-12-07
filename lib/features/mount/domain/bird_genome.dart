import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

import '../../flight/domain/flight_physics.dart';

/// Linajes de aves míticas, inspirados en mitos de Asia (`mount.md` §14).
/// Se toman las ideas de los mitos, no un dibujo en particular.
enum BirdLineage {
  /// Fenghuang y Hō-ō: esbelta, cuello largo, cintas largas en la cola.
  phoenix('fénix'),

  /// Garuda: rapaz grande con corona y alas en franjas de colores.
  garuda('garuda'),

  /// Hongsa: cisne de cuello en S, penacho y plumas que se enroscan.
  hamsa('hamsa'),

  /// Ibong Adarna: ave cantora de plumaje arcoíris y cola de llamas.
  adarna('adarna');

  const BirdLineage(this.label);
  final String label;
}

/// Cómo termina la cola.
enum TailStyle {
  /// Abanico de plumas (rapaz).
  fan,

  /// Abanico y cintas largas con un ojo en la punta, que ondean (fénix).
  ribbons,

  /// Abanico y plumas de llama largas, abiertas, que ondean (adarna).
  flames,

  /// Plumas que se enroscan hacia arriba, como volutas (hamsa).
  curls,
}

/// Adorno de la cabeza.
enum CrestStyle {
  none,
  plume,
  twin,

  /// Varillas finas abiertas en abanico, con un ojo en la punta (fénix).
  fan,

  /// Corona de puntas doradas (garuda).
  crown,

  /// Penacho que se enrosca hacia atrás (hamsa).
  curl,
}

/// Una paleta de ave mítica (`mount.md` §13.2 y §14.2).
class BirdPalette {
  const BirdPalette({
    required this.name,
    required this.lineage,
    required this.back,
    required this.coverts,
    required this.flight,
    required this.tip,
    required this.belly,
    required this.head,
    required this.beak,
    required this.eye,
    this.ornament,
    this.wingRows,
    this.ribbons,
    this.rainbow = false,
    this.glow = false,
  });

  final String name;
  final BirdLineage lineage;

  /// Lomo, coberteras (filas de arriba del ala), plumas de vuelo, puntas,
  /// pecho, cabeza, pico y ojo.
  final Vector3 back, coverts, flight, tip, belly, head, beak, eye;

  /// Oro de la corona, de los ojos de las cintas y de los adornos (si no,
  /// el del pico).
  final Vector3? ornament;

  /// Un color por fila del ala, de arriba hacia abajo: coberteras chicas,
  /// grandes y secundarias (franjas). Si no, coverts/flight.
  final List<Vector3>? wingRows;

  /// Colores de las cintas o llamas de la cola, uno por pluma (se repiten).
  final List<Vector3>? ribbons;

  /// Primarias en arcoíris (cada pluma de otro tono).
  final bool rainbow;

  /// Puntas encendidas (brillo propio).
  final bool glow;

  Vector3 get gold => ornament ?? beak;
}

Vector3 _c(int hex) => Vector3(
  ((hex >> 16) & 255) / 255,
  ((hex >> 8) & 255) / 255,
  (hex & 255) / 255,
);

/// Un color del arcoíris: [hue] en vueltas (0 rojo, 1/3 verde, 2/3 azul).
Vector3 rainbowColor(double hue, {double sat = 0.8, double val = 0.95}) {
  final h = (hue % 1) * 6;
  final i = h.floor();
  final f = h - i;
  final p = val * (1 - sat), q = val * (1 - sat * f);
  final t = val * (1 - sat * (1 - f));
  return switch (i) {
    0 => Vector3(val, t, p),
    1 => Vector3(q, val, p),
    2 => Vector3(p, val, t),
    3 => Vector3(p, q, val),
    4 => Vector3(t, p, val),
    _ => Vector3(val, p, q),
  };
}

final List<BirdPalette> birdPalettes = [
  // ── Fénix (Fenghuang, Hō-ō) ───────────────────────────────────────────
  BirdPalette(
    name: 'fénix carmesí',
    lineage: BirdLineage.phoenix,
    back: _c(0x8a1a12),
    coverts: _c(0xd2401a),
    flight: _c(0xf08a24),
    tip: _c(0xffd35a),
    belly: _c(0xe8742a),
    head: _c(0xd8401c),
    beak: _c(0xf3d27a),
    eye: _c(0xfff0a0),
    ornament: _c(0xffc93a),
    wingRows: [_c(0xd2401a), _c(0xf0a020), _c(0x1f8a63)],
    ribbons: [_c(0xd8401c), _c(0xf0a020), _c(0x1f8a63), _c(0x3f63a8)],
    glow: true,
  ),
  BirdPalette(
    name: 'fénix bermellón y turquesa',
    lineage: BirdLineage.phoenix,
    back: _c(0x1d6f7a),
    coverts: _c(0x2aa3a0),
    flight: _c(0xc8362a),
    tip: _c(0xf2c14a),
    belly: _c(0xf2d39a),
    head: _c(0xd94a2c),
    beak: _c(0xf2c14a),
    eye: _c(0x2a1410),
    ornament: _c(0xf2c14a),
    wingRows: [_c(0x2aa3a0), _c(0xf2c14a), _c(0xc8362a)],
    ribbons: [_c(0xc8362a), _c(0x2aa3a0), _c(0x6c3f8f), _c(0xf2c14a)],
  ),
  BirdPalette(
    name: 'fénix de jade',
    lineage: BirdLineage.phoenix,
    back: _c(0x0f5a45),
    coverts: _c(0x1f8a63),
    flight: _c(0x2a5fa0),
    tip: _c(0xe2b84a),
    belly: _c(0xe8d6a0),
    head: _c(0x16735a),
    beak: _c(0xe8c86a),
    eye: _c(0xffd84a),
    ornament: _c(0xe2b84a),
    wingRows: [_c(0x1f8a63), _c(0xe2b84a), _c(0x2a5fa0)],
    ribbons: [_c(0x1f8a63), _c(0x2a5fa0), _c(0xd2401a), _c(0xe2b84a)],
  ),
  BirdPalette(
    name: 'obsidiana y brasa',
    lineage: BirdLineage.phoenix,
    back: _c(0x17141c),
    coverts: _c(0x2c2530),
    flight: _c(0x201b24),
    tip: _c(0xff7a1a),
    belly: _c(0x3a2e33),
    head: _c(0x241f29),
    beak: _c(0xd8b070),
    eye: _c(0xff6a20),
    ornament: _c(0xff9a2a),
    ribbons: [_c(0x2c2530), _c(0x8a1a12), _c(0xff7a1a)],
    glow: true,
  ),
  // ── Garuda ────────────────────────────────────────────────────────────
  BirdPalette(
    name: 'garuda de oro y carmín',
    lineage: BirdLineage.garuda,
    back: _c(0x8a2a18),
    coverts: _c(0xc8361f),
    flight: _c(0x1f6a4a),
    tip: _c(0xf2c14a),
    belly: _c(0xe8b04a),
    head: _c(0xc8913f),
    beak: _c(0xf0c75a),
    eye: _c(0xffd23a),
    ornament: _c(0xf6c845),
    wingRows: [_c(0xc8361f), _c(0xf2c14a), _c(0x1f6a4a)],
  ),
  BirdPalette(
    name: 'garuda de oro y zafiro',
    lineage: BirdLineage.garuda,
    back: _c(0x23306a),
    coverts: _c(0x2f55b0),
    flight: _c(0x8a1f2a),
    tip: _c(0xf2c14a),
    belly: _c(0xe8c070),
    head: _c(0xd09a3c),
    beak: _c(0xf0c75a),
    eye: _c(0xffe070),
    ornament: _c(0xf6c845),
    wingRows: [_c(0x2f55b0), _c(0xf2c14a), _c(0x8a1f2a)],
  ),
  BirdPalette(
    name: 'bronce dorado',
    lineage: BirdLineage.garuda,
    back: _c(0x6b3a1f),
    coverts: _c(0xa0522d),
    flight: _c(0x4a4250),
    tip: _c(0x2b2833),
    belly: _c(0xc98a4b),
    head: _c(0xc8913f),
    beak: _c(0xf0c75a),
    eye: _c(0xffc23a),
    ornament: _c(0xe8b84a),
  ),
  BirdPalette(
    name: 'tormenta',
    lineage: BirdLineage.garuda,
    back: _c(0x4a525e),
    coverts: _c(0x6c7886),
    flight: _c(0x2c3442),
    tip: _c(0x161c28),
    belly: _c(0xb8c2cc),
    head: _c(0x5c6672),
    beak: _c(0xd8d0b8),
    eye: _c(0xa8f0ff),
    ornament: _c(0xc8d8e8),
  ),
  // ── Hamsa (Hongsa) ────────────────────────────────────────────────────
  BirdPalette(
    name: 'hamsa violeta y turquesa',
    lineage: BirdLineage.hamsa,
    back: _c(0x4a2a7a),
    coverts: _c(0x2a9ab0),
    flight: _c(0x6c3f8f),
    tip: _c(0xf2b84a),
    belly: _c(0xd8c8f0),
    head: _c(0x5a3a9a),
    beak: _c(0xf29a3a),
    eye: _c(0xffe07a),
    ornament: _c(0xf2c14a),
    wingRows: [_c(0x2a9ab0), _c(0x6c3f8f), _c(0x2f55b0)],
  ),
  BirdPalette(
    name: 'hamsa de nieve y oro',
    lineage: BirdLineage.hamsa,
    back: _c(0xf1ece2),
    coverts: _c(0xe6dccb),
    flight: _c(0xd8c49a),
    tip: _c(0xc99a3a),
    belly: _c(0xfbf8f2),
    head: _c(0xf6f2ea),
    beak: _c(0xe8a040),
    eye: _c(0x3a2a20),
    ornament: _c(0xe0b040),
  ),
  BirdPalette(
    name: 'escarcha',
    lineage: BirdLineage.hamsa,
    back: _c(0xc7d8ee),
    coverts: _c(0x7fa3d8),
    flight: _c(0x3f63a8),
    tip: _c(0x1f2f66),
    belly: _c(0xeef3fb),
    head: _c(0xe4eefa),
    beak: _c(0xb9c7d8),
    eye: _c(0x8fe8ff),
    ornament: _c(0x9fe0ff),
  ),
  BirdPalette(
    name: 'crepúsculo violeta',
    lineage: BirdLineage.hamsa,
    back: _c(0x3c2459),
    coverts: _c(0x6c3f8f),
    flight: _c(0x2a1f4a),
    tip: _c(0xf28a5a),
    belly: _c(0xc58fb8),
    head: _c(0x5a3880),
    beak: _c(0xf2c27a),
    eye: _c(0xffb0e0),
    ornament: _c(0xf2a07a),
  ),
  // ── Adarna ────────────────────────────────────────────────────────────
  BirdPalette(
    name: 'adarna arcoíris cálido',
    lineage: BirdLineage.adarna,
    back: _c(0xc8401c),
    coverts: _c(0xf08a24),
    flight: _c(0x2a8a5a),
    tip: _c(0xffe070),
    belly: _c(0xf2c14a),
    head: _c(0xe0502a),
    beak: _c(0x3a2a20),
    eye: _c(0x1a1010),
    ornament: _c(0xffd84a),
    wingRows: [_c(0xf08a24), _c(0xf2d04a), _c(0x2a9a5a)],
    ribbons: [_c(0xd8401c), _c(0xf08a24), _c(0xf2d04a), _c(0x2a9a5a)],
    rainbow: true,
    glow: true,
  ),
  BirdPalette(
    name: 'adarna arcoíris frío',
    lineage: BirdLineage.adarna,
    back: _c(0x2a5fa0),
    coverts: _c(0x2aa3a0),
    flight: _c(0x6c3f8f),
    tip: _c(0xf0e0ff),
    belly: _c(0x9bd08a),
    head: _c(0x2a8ab0),
    beak: _c(0x3a2a20),
    eye: _c(0x1a1010),
    ornament: _c(0xf2c14a),
    wingRows: [_c(0x2aa3a0), _c(0x9bd08a), _c(0x6c3f8f)],
    ribbons: [_c(0x2a5fa0), _c(0x2aa3a0), _c(0x6c3f8f), _c(0xd84a8a)],
    rainbow: true,
  ),
];

/// Todo lo que define a un ave (`mount.md` §13.2 y §14). Sale entero de
/// [seed]: la misma semilla da la misma ave en cualquier máquina.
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
    required this.ribbonCount,
  });

  factory BirdGenome.fromSeed(int seed) {
    final r = math.Random(seed * 7919 + 17);
    double between(double a, double b) => a + (b - a) * r.nextDouble();
    final lineage = BirdLineage.values[r.nextInt(BirdLineage.values.length)];
    final options = [
      for (final p in birdPalettes)
        if (p.lineage == lineage) p,
    ];
    final palette = options[r.nextInt(options.length)];
    final size = between(minSize, maxSize);
    final hueShift = between(-0.04, 0.04);
    final bands = r.nextInt(3);
    return switch (lineage) {
      BirdLineage.phoenix => BirdGenome._(
        seed: seed,
        size: size,
        palette: palette,
        hueShift: hueShift,
        wingLength: between(1.05, 1.3),
        tailLength: between(1.1, 1.4),
        tail: TailStyle.ribbons,
        crest: CrestStyle.fan,
        neckLength: between(1.25, 1.5),
        beakHook: between(0.15, 0.35),
        bands: bands,
        plumpness: between(0.85, 0.95),
        ribbonCount: 3 + r.nextInt(2),
      ),
      BirdLineage.garuda => BirdGenome._(
        seed: seed,
        size: size,
        palette: palette,
        hueShift: hueShift,
        wingLength: between(1.1, 1.3),
        tailLength: between(0.8, 1.1),
        tail: TailStyle.fan,
        crest: CrestStyle.crown,
        neckLength: between(0.85, 1.05),
        beakHook: between(0.8, 1.0),
        bands: bands,
        plumpness: between(1.0, 1.15),
        ribbonCount: 0,
      ),
      BirdLineage.hamsa => BirdGenome._(
        seed: seed,
        size: size,
        palette: palette,
        hueShift: hueShift,
        wingLength: between(0.95, 1.15),
        tailLength: between(0.9, 1.2),
        tail: TailStyle.curls,
        crest: CrestStyle.curl,
        neckLength: between(1.3, 1.6),
        beakHook: 0,
        bands: 0,
        plumpness: between(1.05, 1.15),
        ribbonCount: 0,
      ),
      BirdLineage.adarna => BirdGenome._(
        seed: seed,
        size: size,
        palette: palette,
        hueShift: hueShift,
        wingLength: between(0.95, 1.2),
        tailLength: between(1.0, 1.3),
        tail: TailStyle.flames,
        crest: r.nextBool() ? CrestStyle.plume : CrestStyle.twin,
        neckLength: between(0.9, 1.1),
        beakHook: between(0.2, 0.4),
        bands: 0,
        plumpness: between(0.95, 1.05),
        ribbonCount: 4,
      ),
    };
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

  BirdLineage get lineage => palette.lineage;

  /// Corrimiento pequeño del tono de la paleta (cada ave algo distinta).
  final double hueShift;
  final double wingLength, tailLength, neckLength, beakHook, plumpness;
  final TailStyle tail;
  final CrestStyle crest;

  /// Bandas oscuras en las plumas de vuelo (0–2).
  final int bands;

  /// Cintas o llamas de la cola que ondean (cadenas de tramos, §14.3).
  final int ribbonCount;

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
    // El ave no se zambulle ni se posa en el agua: la roza planeando
    // (`mount.md` §18.2).
    diveMinSink: 1e9,
    hoverOverWater: true,
    faceTurnRate: 4 / size,
  );

  /// Un color de la paleta con el corrimiento de tono de esta ave, más
  /// saturado: la luz del cielo y el rebote del pasto lavaban los rojos y
  /// los oros hacia el oliva (medido en el juego, §14.2).
  Vector3 tint(Vector3 color) => _saturate(_hueRotate(color, hueShift), 1.4);

  static Vector3 _saturate(Vector3 c, double amount) {
    final gray = c.x * 0.299 + c.y * 0.587 + c.z * 0.114;
    final out = Vector3.all(gray) + (c - Vector3.all(gray)) * amount;
    return Vector3(
      out.x.clamp(0.0, 1.0),
      out.y.clamp(0.0, 1.0),
      out.z.clamp(0.0, 1.0),
    );
  }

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

/// El primer ave de [lineage] desde la semilla [from] (galería de prueba).
int firstSeedOf(BirdLineage lineage, {int from = 0}) {
  var s = from;
  while (BirdGenome.fromSeed(s).lineage != lineage) {
    s++;
  }
  return s;
}
