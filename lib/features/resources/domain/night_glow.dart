import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

import '../../planet/domain/biome.dart';

/// Las plantas que brillan de noche (`scenery_v2.md` §21): tres especies
/// chicas del suelo, repartidas por semilla en la rejilla de los nodos
/// chicos (`SmallNodeField`). Su especie va en `ResourceNode.species`.
enum GlowSpecies {
  /// Hongo de luz: sombrerito cian, en racimos de 3.
  mushroom,

  /// Flor de luna: corola verde agua, en las orillas y el pantano.
  flower,

  /// Helecho de luz: puntas de las hojas verdes.
  fern,

  /// Hongo de cueva (§21.4): como el de luz pero azul y siempre encendido
  /// (en la cueva siempre es de noche).
  caveMushroom,

  /// Flor de cueva (`picar.md` §15.3): corola violeta, alrededor de la
  /// poza de las cavernas; siempre encendida.
  caveFlower;

  /// Brilla también de día.
  bool get alwaysOn =>
      this == GlowSpecies.caveMushroom || this == GlowSpecies.caveFlower;

  /// El color del brillo (lineal), a pleno de noche.
  Vector3 get glow => switch (this) {
        GlowSpecies.mushroom => Vector3(0.25, 0.85, 1.0),
        GlowSpecies.flower => Vector3(0.35, 1.0, 0.8),
        GlowSpecies.fern => Vector3(0.45, 1.0, 0.45),
        GlowSpecies.caveMushroom => Vector3(0.3, 0.6, 1.0),
        GlowSpecies.caveFlower => Vector3(0.78, 0.42, 1.0),
      };

  /// Tamaño del halo y del charco de luz (× el de siempre). La flor de
  /// cueva brilla ella misma y su halo es apenas un resplandor (§15.3).
  /// El hongo de cueva, a la mitad: decenas de halos juntos hacían un velo
  /// lechoso sobre la caverna (`cuevas_v2.md` §7).
  double get halo => switch (this) {
        GlowSpecies.caveFlower => 0.3,
        GlowSpecies.caveMushroom => 0.5,
        _ => 1.0,
      };

  /// Cuánto brilla la planta misma (× el de siempre).
  double get bright => this == GlowSpecies.caveFlower ? 1.6 : 1.0;

  String get label => switch (this) {
        GlowSpecies.mushroom => 'Hongo de luz',
        GlowSpecies.flower => 'Flor de luna',
        GlowSpecies.fern => 'Helecho de luz',
        GlowSpecies.caveMushroom => 'Hongo de cueva',
        GlowSpecies.caveFlower => 'Flor de cueva',
      };

  static GlowSpecies of(int species) =>
      values[species.clamp(0, values.length - 1)];
}

/// Dónde y cuánto brillan.
abstract final class GlowPlants {
  /// Probabilidad por celda de la rejilla chica (~3,2 u) de cada bioma,
  /// en las celdas donde no salió otra cosa.
  static const odds = <Biome, double>{
    Biome.forest: 0.035,
    Biome.coldForest: 0.02,
    Biome.swamp: 0.07,
  };

  /// En la orilla (tierra a menos de ~0,4 % del relieve sobre el agua):
  /// flores de luna.
  static const shoreOdds = 0.03;

  /// Qué especie sale en [biome] con la tirada [roll] (0..1); [shore]:
  /// en la orilla.
  static GlowSpecies speciesFor(Biome biome, double roll, {bool shore = false}) {
    if (shore) return GlowSpecies.flower;
    return switch (biome) {
      Biome.swamp => const [
          GlowSpecies.mushroom,
          GlowSpecies.flower,
          GlowSpecies.fern,
        ][(roll * 3).floor().clamp(0, 2)],
      Biome.coldForest => GlowSpecies.fern,
      _ => roll < 0.6 ? GlowSpecies.mushroom : GlowSpecies.fern,
    };
  }

  /// Cuánto brillan con la noche [night] (0 día, 1 noche; ya viene con
  /// el fundido del atardecer): nada de día, suave al caer el sol, a
  /// pleno de noche.
  static double strength(double night) {
    final k = ((night - 0.15) / 0.7).clamp(0.0, 1.0);
    return k * k * (3 - 2 * k);
  }

  /// Un poco de pulso (lento, distinto en cada especie) para que se vean
  /// vivas: 0,85..1.
  static double pulse(GlowSpecies s, double time) =>
      0.925 + 0.075 * math.sin(time * (0.6 + 0.17 * s.index) + s.index * 2.1);
}

/// Un enjambre de luciérnagas (`scenery_v2.md` §21.3): vagan alrededor
/// de su [anchor] a 0,08–0,6 u del suelo, se prenden y se apagan cada
/// una a su ritmo y se apartan del viajero. Puro Dart, paso fijo.
class FireflySwarm {
  FireflySwarm(this.anchor, this.up, int seed, {this.count = 6})
      : _rng = math.Random(seed) {
    up.normalize();
    final helper =
        up.y.abs() < 0.9 ? Vector3(0, 1, 0) : Vector3(1, 0, 0);
    _e1 = up.cross(helper)..normalize();
    _e2 = up.cross(_e1)..normalize();
    for (var i = 0; i < count; i++) {
      final a = _rng.nextDouble() * 2 * math.pi;
      final r = radius * math.sqrt(_rng.nextDouble());
      flies.add(Firefly(
        anchor +
            _e1 * (math.cos(a) * r) +
            _e2 * (math.sin(a) * r) +
            up * (low + 0.1 + (high - low - 0.2) * _rng.nextDouble()),
        phase: _rng.nextDouble() * 10,
        period: 2.2 + 2.4 * _rng.nextDouble(),
        seed: _rng.nextInt(1 << 30),
      ));
    }
  }

  final Vector3 anchor, up;
  final int count;
  final math.Random _rng;
  late final Vector3 _e1, _e2;
  final List<Firefly> flies = [];

  /// Radio del enjambre en el suelo y su franja de alto. Pocas y por un
  /// área amplia (pedido del dueño, 2026-12-13: «menos luciérnagas, que
  /// se muevan por un área más amplia»; antes 1,3 u y 6–15 por enjambre).
  static const radius = 3.6, low = 0.1, high = 0.9;

  /// Cuántas tiene un enjambre según la tirada [roll] (0..1): 3 a 6.
  static int countFor(double roll) => 3 + (roll * 4).floor().clamp(0, 3);

  /// El centro de lo que alumbra ahora y cuánto (suma de los brillos):
  /// para su luz de verdad (`lighting.md`, «Luz de verdad»).
  double glowCenter(Vector3 out) {
    out.setZero();
    var sum = 0.0;
    for (final f in flies) {
      final b = brightness(f);
      out.addScaled(f.position, b);
      sum += b;
    }
    if (sum > 1e-6) {
      out.scale(1 / sum);
    } else {
      out.setFrom(anchor);
    }
    return sum;
  }

  /// A menos de esto del viajero, se apartan.
  static const shy = 0.5;

  static const step = 1 / 60;
  double _acc = 0, _time = 0;

  /// Avanza [dt] s con el viajero en [traveler].
  void advance(double dt, Vector3 traveler) {
    _acc = math.min(_acc + dt, 0.25);
    while (_acc >= step) {
      _acc -= step;
      _time += step;
      for (final f in flies) {
        _move(f, traveler);
      }
    }
  }

  final Vector3 _d = Vector3.zero();

  void _move(Firefly f, Vector3 traveler) {
    // Deriva suave: un rumbo que gira despacio (ruido de dos senos).
    final t = _time * 0.7 + f.phase;
    final wx = math.sin(t * 1.3 + f.seed % 7) + 0.5 * math.sin(t * 2.9);
    final wz = math.cos(t * 1.1 + f.seed % 5) + 0.5 * math.cos(t * 2.3);
    final wy = math.sin(t * 0.9 + f.seed % 3) * 0.5;
    f.velocity
      ..addScaled(_e1, wx * 0.45 * step)
      ..addScaled(_e2, wz * 0.45 * step)
      ..addScaled(up, wy * 0.25 * step);
    // Vuelve hacia el enjambre si se aleja.
    _d
      ..setFrom(f.position)
      ..sub(anchor);
    final h = _d.dot(up);
    final flat = _d - up * h;
    final out = flat.length;
    if (out > radius) f.velocity.addScaled(flat, -(out - radius) * 1.2 * step / out);
    if (h < low) f.velocity.addScaled(up, (low - h) * 5 * step);
    if (h > high) f.velocity.addScaled(up, -(h - high) * 5 * step);
    // Se apartan del viajero.
    _d
      ..setFrom(f.position)
      ..sub(traveler);
    final dt = _d.length;
    if (dt < shy && dt > 1e-6) {
      f.velocity.addScaled(_d, (shy - dt) * 6 * step / dt);
    }
    // Tranquilas: hasta 0,8 u/s, para recorrer el área (más, solo al
    // huir).
    f.velocity.scale(0.99);
    final sp = f.velocity.length;
    final top = dt < shy ? 1.4 : 0.8;
    if (sp > top) f.velocity.scale(top / sp);
    f.position.addScaled(f.velocity, step);
  }

  /// Cuánto alumbra la luciérnaga [f] ahora (0 apagada..1): destellos de
  /// ~0,7 s cada 2–5 s.
  double brightness(Firefly f) {
    final x = ((_time + f.phase) % f.period) / f.period;
    final on = 0.7 / f.period;
    if (x > on) return 0.08;
    final k = math.sin(x / on * math.pi);
    return 0.08 + 0.92 * k * k;
  }
}

class Firefly {
  Firefly(this.position, {required this.phase, required this.period, required this.seed});
  final Vector3 position;
  final Vector3 velocity = Vector3.zero();
  final double phase, period;
  final int seed;
}
