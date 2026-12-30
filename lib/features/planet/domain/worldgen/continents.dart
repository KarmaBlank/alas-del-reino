import 'dart:math' as math;
import 'dart:typed_data';

import 'package:flutter_scene/noise.dart';

/// El carácter de un continente (`worldgen.md` §11): empuja los ruidos
/// climáticos y tiñe la paleta, sin reemplazar el generador de la parte 1.
enum ContinentCharacter {
  /// Praderas y bosques suaves: donde se empieza.
  meadows,

  /// Cordillera alta, con picos-nido y niebla.
  highlands,

  /// Islas con arcos de roca, lagunas y arrecifes.
  archipelago,

  /// Tierras volcánicas suaves (fuego, sin peligro).
  volcanic,

  /// Mesetas secas y cañones de estratos rojos.
  mesas,

  /// Fiordos fríos, hacia un polo.
  fjords,

  /// Mar abierto, con islotes sueltos.
  openSea,
}

/// Cuánto empuja un carácter cada ruido (§11, tabla).
class ContinentPush {
  const ContinentPush({
    this.continentalness = 0,
    this.erosion = 0,
    this.erosionTarget,
    this.temperature = 0,
    this.humidity = 0,
    this.islands = 1,
    this.land = const [1, 1, 1],
    this.rock = const [1, 1, 1],
  });

  final double continentalness, erosion, temperature, humidity;

  /// Si no es null, la erosión se acerca a este valor (mesetas: 0,5).
  final double? erosionTarget;

  /// Multiplica la altura de las islas del mar medio.
  final double islands;

  /// Tinte del suelo y de la roca (multiplica el color lineal).
  final List<double> land, rock;

  static const of = <ContinentCharacter, ContinentPush>{
    ContinentCharacter.meadows: ContinentPush(
      continentalness: 0.25,
      erosion: 0.30,
      temperature: 0.10,
      humidity: 0.20,
    ),
    ContinentCharacter.highlands: ContinentPush(
      continentalness: 0.20,
      erosion: -0.55,
      temperature: -0.10,
      humidity: 0.10,
      land: [0.94, 1.0, 1.04],
      rock: [0.9, 0.97, 1.1],
    ),
    ContinentCharacter.archipelago: ContinentPush(
      continentalness: -0.45,
      erosion: 0.10,
      temperature: 0.20,
      humidity: 0.30,
      islands: 1.7,
      land: [1.04, 1.04, 0.96],
    ),
    ContinentCharacter.volcanic: ContinentPush(
      continentalness: 0.10,
      erosion: -0.20,
      temperature: 0.30,
      humidity: -0.30,
      land: [1.12, 1.0, 0.7],
      rock: [0.55, 0.52, 0.52],
    ),
    ContinentCharacter.mesas: ContinentPush(
      continentalness: 0.15,
      erosionTarget: 0.5,
      temperature: 0.20,
      humidity: -0.55,
      land: [1.15, 0.97, 0.75],
      rock: [1.35, 0.85, 0.62],
    ),
    ContinentCharacter.fjords: ContinentPush(
      continentalness: 0.05,
      erosion: -0.35,
      temperature: -0.35,
      humidity: 0.15,
      land: [0.88, 0.97, 0.95],
      rock: [0.92, 0.95, 1.02],
    ),
    ContinentCharacter.openSea: ContinentPush(
      continentalness: -0.80,
      islands: 0.4,
    ),
  };
}

/// Un continente: una placa de la esfera con su carácter.
class Continent {
  const Continent(this.id, this.cx, this.cy, this.cz, this.character);

  final int id;

  /// Centro de la placa (dirección unitaria).
  final double cx, cy, cz;
  final ContinentCharacter character;

  /// Nombre provisorio hasta el generador de nombres (`mundo_vivo.md` §4).
  String get name => '${_names[character]} ${id + 1}';

  static const _names = {
    ContinentCharacter.meadows: 'Praderas del Albor',
    ContinentCharacter.highlands: 'Cordillera',
    ContinentCharacter.archipelago: 'Archipiélago',
    ContinentCharacter.volcanic: 'Tierras de Brasa',
    ContinentCharacter.mesas: 'Mesetas',
    ContinentCharacter.fjords: 'Fiordos',
    ContinentCharacter.openSea: 'Mar Abierto',
  };
}

/// El empuje mezclado en un punto (resultado de [Continents.at]).
class ContinentMix {
  double continentalness = 0, erosion = 0, temperature = 0, humidity = 0;
  double erosionPull = 0, erosionTarget = 0, islands = 1;
  double landR = 1, landG = 1, landB = 1, rockR = 1, rockG = 1, rockB = 1;

  /// La placa con más peso.
  int dominant = 0;
}

/// Las placas del planeta (`worldgen.md` §11). Deterministas por semilla;
/// [start] es la dirección donde se prefiere aparecer: su placa es la de
/// inicio.
class Continents {
  Continents(int seed, {double startX = 0, double startY = 0, double startZ = 1})
    : _warp = FastNoiseLite(seed: seed * 31 + 40)
        ..domainWarpType = DomainWarpType.openSimplex2
        ..domainWarpAmp = 0.07
        ..frequency = 2.2 {
    final rng = math.Random(seed * 7919 + 17);
    final n = 10 + (seed & 1);
    // Fibonacci sobre la esfera, girado y sacudido por la semilla.
    final turn = rng.nextDouble() * math.pi * 2;
    final pts = <List<double>>[];
    for (var i = 0; i < n; i++) {
      final y = 1 - (i + 0.5) / n * 2;
      final r = math.sqrt(1 - y * y);
      final a = i * math.pi * (3 - math.sqrt(5)) + turn;
      var x = math.cos(a) * r + (rng.nextDouble() - 0.5) * 0.25;
      var yy = y + (rng.nextDouble() - 0.5) * 0.25;
      var z = math.sin(a) * r + (rng.nextDouble() - 0.5) * 0.25;
      final l = math.sqrt(x * x + yy * yy + z * z);
      x /= l;
      yy /= l;
      z /= l;
      pts.add([x, yy, z]);
    }
    // Vecinas: más cerca que 1,35 veces el espaciado medio.
    final spacing = math.sqrt(4 * math.pi / n);
    bool near(int a, int b) {
      final d = pts[a][0] * pts[b][0] + pts[a][1] * pts[b][1] +
          pts[a][2] * pts[b][2];
      return math.acos(d.clamp(-1.0, 1.0)) < spacing * 1.35;
    }

    final chars = List<ContinentCharacter?>.filled(n, null);
    // Inicio: la placa más cercana a [start].
    var start = 0;
    var best = -2.0;
    for (var i = 0; i < n; i++) {
      final d = pts[i][0] * startX + pts[i][1] * startY + pts[i][2] * startZ;
      if (d > best) {
        best = d;
        start = i;
      }
    }
    chars[start] = ContinentCharacter.meadows;
    // Fiordos: hacia los polos (uno por polo si son dos).
    final fjords = n == 11 ? 2 : 1;
    for (var f = 0; f < fjords; f++) {
      final sign = f == 0 ? (rng.nextBool() ? 1.0 : -1.0) : 0.0;
      var pick = -1;
      var top = -2.0;
      for (var i = 0; i < n; i++) {
        if (chars[i] != null) continue;
        final v = f == 0 ? pts[i][1] * sign : pts[i][1].abs();
        if (v > top) {
          top = v;
          pick = i;
        }
      }
      chars[pick] = ContinentCharacter.fjords;
    }
    // Mar abierto: dos placas que no tocan el inicio.
    final free = [
      for (var i = 0; i < n; i++)
        if (chars[i] == null && !near(i, start)) i,
    ]..shuffle(rng);
    for (final i in free.take(2)) {
      chars[i] = ContinentCharacter.openSea;
    }
    // El resto, barajado.
    final rest = [
      ContinentCharacter.highlands,
      ContinentCharacter.highlands,
      ContinentCharacter.archipelago,
      ContinentCharacter.archipelago,
      ContinentCharacter.volcanic,
      ContinentCharacter.mesas,
      ContinentCharacter.openSea,
    ]..shuffle(rng);
    // Si no hubo dos placas de mar lejos del inicio, falta una de mar:
    // queda al final de la lista y se usa solo si sobra lugar.
    final seaPlaced = chars.where((c) => c == ContinentCharacter.openSea).length;
    if (seaPlaced >= 2) rest.remove(ContinentCharacter.openSea);
    var k = 0;
    for (var i = 0; i < n; i++) {
      if (chars[i] != null) continue;
      var c = rest[k++ % rest.length];
      // El inicio nunca tiene mar abierto al lado.
      if (c == ContinentCharacter.openSea && near(i, start)) {
        c = ContinentCharacter.archipelago;
      }
      chars[i] = c;
    }
    plates = [
      for (var i = 0; i < n; i++)
        Continent(i, pts[i][0], pts[i][1], pts[i][2], chars[i]!),
    ];
    startId = start;
    _pushes = [for (final p in plates) ContinentPush.of[p.character]!];
    _weights = Float64List(n);
  }

  late final List<Continent> plates;
  late final int startId;
  late final List<ContinentPush> _pushes;
  late final Float64List _weights;
  final _bent = Float64List(3);
  final FastNoiseLite _warp;

  /// Qué tan suave es el borde: más alto, más angosto (~1500 u).
  static const _sharpness = 34.0;

  /// Mezcla los empujes de las placas en la dirección (x, y, z) (unitaria)
  /// y los deja en [out]. ~0,4 µs.
  void at(double x, double y, double z, ContinentMix out) {
    // Bordes ondulados: se tuerce la dirección antes de buscar la placa.
    _warp.domainWarp3Into(x, y, z, _bent);
    final wx = _bent[0], wy = _bent[1], wz = _bent[2];
    var maxDot = -2.0;
    for (var i = 0; i < plates.length; i++) {
      final p = plates[i];
      final d = p.cx * wx + p.cy * wy + p.cz * wz;
      _weights[i] = d;
      if (d > maxDot) {
        maxDot = d;
        out.dominant = i;
      }
    }
    var sum = 0.0;
    for (var i = 0; i < plates.length; i++) {
      final e = _weights[i] - maxDot;
      final v = e < -0.25 ? 0.0 : math.exp(e * _sharpness);
      _weights[i] = v;
      sum += v;
    }
    out
      ..continentalness = 0
      ..erosion = 0
      ..temperature = 0
      ..humidity = 0
      ..erosionPull = 0
      ..erosionTarget = 0
      ..islands = 0
      ..landR = 0
      ..landG = 0
      ..landB = 0
      ..rockR = 0
      ..rockG = 0
      ..rockB = 0;
    for (var i = 0; i < plates.length; i++) {
      final v = _weights[i] / sum;
      if (v == 0) continue;
      final p = _pushes[i];
      out
        ..continentalness += p.continentalness * v
        ..erosion += p.erosion * v
        ..temperature += p.temperature * v
        ..humidity += p.humidity * v
        ..islands += p.islands * v
        ..landR += p.land[0] * v
        ..landG += p.land[1] * v
        ..landB += p.land[2] * v
        ..rockR += p.rock[0] * v
        ..rockG += p.rock[1] * v
        ..rockB += p.rock[2] * v;
      final t = p.erosionTarget;
      if (t != null) {
        out
          ..erosionPull += 0.7 * v
          ..erosionTarget += t * v;
      }
    }
    if (out.erosionPull > 0) {
      out.erosionTarget /= out.erosionPull / 0.7;
    }
  }

  /// El continente en esa dirección (la placa con más peso).
  Continent continentAt(double x, double y, double z) {
    final mix = ContinentMix();
    at(x, y, z, mix);
    return plates[mix.dominant];
  }

  /// Si dos placas son vecinas (para las reglas del reparto y los tests).
  bool neighbors(int a, int b) {
    final pa = plates[a], pb = plates[b];
    final d = pa.cx * pb.cx + pa.cy * pb.cy + pa.cz * pb.cz;
    return math.acos(d.clamp(-1.0, 1.0)) <
        math.sqrt(4 * math.pi / plates.length) * 1.35;
  }
}
