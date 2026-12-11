import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

import '../../liquid/domain/float_sim.dart';
import 'wind_field.dart';

/// Lo que las hojas preguntan al mundo (`clima.md` §11.6): el suelo, el
/// agua y su corriente. El juego lo implementa con el planeta; las
/// pruebas, con un suelo plano.
abstract interface class LeafWorld {
  /// Radio de lo primero sólido o del agua en la dirección [dir] (unitaria).
  double surfaceRadius(Vector3 dir);

  /// Si en [dir] lo de arriba es agua (mar, lago o charco).
  bool isWater(Vector3 dir);

  /// Corriente del agua en [p] (u/s, tangente); cero si no corre.
  Vector3 currentAt(Vector3 p);
}

/// Un árbol o arbusto del que se pueden soltar hojas.
class LeafSource {
  LeafSource(this.base, this.up, this.height, {this.bush = false});
  final Vector3 base, up;
  final double height;
  final bool bush;
}

enum LeafMode { off, air, ground, water }

/// Una hoja o brizna del pool.
class Leaf {
  final Vector3 pos = Vector3.zero();
  final Vector3 vel = Vector3.zero();
  LeafMode mode = LeafMode.off;

  /// Brizna de pasto (vive poco y no se queda en el suelo).
  bool grass = false;

  /// Edad en el modo actual (s), vida total que le toca en el suelo o el
  /// agua (s) y su fase propia (0..1).
  double age = 0, life = 0, seed = 0;

  /// Giro: ángulo (rad) y su eje (unitario).
  double spin = 0, spinRate = 0;
  final Vector3 axis = Vector3(0, 1, 0);

  /// Color: 0 verde, 1 amarillo, 2 naranja.
  int tint = 0;

  /// Se está yendo antes de tiempo (pasó el tope de quietas).
  bool leaving = false;

  /// Cuánto la lleva el viento y cuánto cae, propios de cada hoja
  /// (pesada o liviana): así se separan en el aire y nunca vuelan en
  /// bandada (§11.6.1).
  double drag = 1, sink = 1;

  /// Radio del suelo medido la última vez (para no muestrear cada cuadro).
  double ground = 0;
  int checkIn = 0;

  /// Opacidad (0..1): entra, se queda y se desvanece.
  double get alpha {
    switch (mode) {
      case LeafMode.off:
        return 0;
      case LeafMode.air:
        final enter = (age / 0.4).clamp(0.0, 1.0);
        if (!grass) return enter;
        return enter * (1 - (age - (life - 1)).clamp(0.0, 1.0));
      case LeafMode.ground:
      case LeafMode.water:
        return ((life - age) / (leaving ? 2 : 6)).clamp(0.0, 1.0);
    }
  }
}

/// Hojas que se sueltan de los árboles cercanos y vuelan con el viento del
/// clima, más briznas de pasto con las ráfagas (`clima.md` §11.6). Caen y
/// se quedan en el suelo unos minutos; en el agua flotan, se mecen y las
/// lleva la corriente. Un pool fijo: nada se crea ni se borra mientras se
/// juega. Es adorno: no se guarda ni viaja en el coop.
class LeafDrift {
  LeafDrift({this.capacity = 128, int seed = 7}) : _rng = math.Random(seed) {
    for (var i = 0; i < capacity; i++) {
      leaves.add(Leaf());
    }
  }

  /// Tamaño del pool.
  final int capacity;

  /// Cuántas pueden estar vivas (calidad Baja: menos).
  int maxActive = 128;

  /// Tope de hojas quietas (suelo o agua): de ahí, la más vieja se va.
  int maxResting = 56;

  /// Tope de hojas y de briznas en el aire a la vez: con tormenta vuelan
  /// unas cuantas sueltas, nunca una nube (§11.6.1).
  int maxAir = 28, maxBlades = 8;

  final List<Leaf> leaves = [];
  final math.Random _rng;

  // ── Números (u, s) ─────────────────────────────────────────────────

  /// Hojas por segundo entre todos los árboles cercanos: casi nada en
  /// calma, muchas con ráfaga y tormenta.
  /// Crece despacio y se satura: con tormenta, ~4,5 por segundo.
  static double leafRate(double base, double gust) =>
      0.25 + 1.2 * base * base + 3 * gust;

  /// Briznas por segundo con la ráfaga (ninguna sin ráfaga).
  static double grassRate(double gust) =>
      gust < 0.25 ? 0 : 4 * (gust - 0.25);

  /// Rapidez del viento que lleva a una hoja (u/s).
  static double windSpeed(double base, double gust) =>
      0.06 + 0.3 * base + 0.55 * gust;

  /// Caída en el aire quieto (u/s) y el vaivén de lado (frecuencia fija:
  /// con viento crece la amplitud, nunca la frecuencia; §11.3.1).
  static const fall = 0.085, flutterHz = 0.9, flutterAmp = 0.035;

  /// Lo que duran quietas en el suelo y flotando (s).
  static const groundLife = (150.0, 260.0), waterLife = (120.0, 200.0);

  /// Brizna: vida en el aire (s).
  static const grassLife = (2.5, 4.5);

  /// Cada cuántos cuadros una hoja en el aire mide el suelo.
  static const checkEvery = 6;

  /// Con ráfaga fuerte una hoja del suelo puede volver a volar.
  static const liftGust = 0.55;

  double _leafDebt = 0, _grassDebt = 0;
  int _next = 0;

  int get active => leaves.where((l) => l.mode != LeafMode.off).length;

  /// Hojas (no briznas) en el aire.
  int get airborne =>
      leaves.where((l) => l.mode == LeafMode.air && !l.grass).length;

  /// Briznas en el aire.
  int get blades =>
      leaves.where((l) => l.mode == LeafMode.air && l.grass).length;

  int _inAir = 0, _bladesInAir = 0;
  /// Quietas en el suelo o el agua que no se están yendo por el tope.
  int get resting => leaves
      .where((l) =>
          (l.mode == LeafMode.ground || l.mode == LeafMode.water) &&
          !l.leaving)
      .length;

  /// Avanza [dt]. [camera]: dónde mirar; [sources] árboles cercanos;
  /// [wind] el viento donde está la cámara y [gustAt] la ráfaga en un
  /// punto; [seed] la del mundo.
  void update(
    double dt, {
    required Vector3 camera,
    required LeafWorld world,
    required List<LeafSource> sources,
    required WindSample wind,
    required double Function(Vector3 p) gustAt,
    double range = 9,
  }) {
    if (dt <= 0) return;
    dt = math.min(dt, 0.1);
    _spawn(dt, camera, world, sources, wind);
    final dir = WindField.direction;
    var restingNow = 0;
    var air = 0, blades = 0;
    Leaf? oldestRest;
    for (final l in leaves) {
      if (l.mode == LeafMode.off) continue;
      l.age += dt;
      if (l.pos.distanceToSquared(camera) > range * range * 2.25) {
        l.mode = LeafMode.off;
        continue;
      }
      switch (l.mode) {
        case LeafMode.air:
          _air(l, dt, world, dir, wind, gustAt);
        case LeafMode.ground:
          _ground(l, dt, wind, gustAt);
        case LeafMode.water:
          _water(l, dt, world, dir, wind);
        case LeafMode.off:
          break;
      }
      if (l.mode == LeafMode.air) {
        l.grass ? blades++ : air++;
      }
      if ((l.mode == LeafMode.ground || l.mode == LeafMode.water) &&
          !l.leaving) {
        restingNow++;
        if (oldestRest == null || l.age > oldestRest.age) oldestRest = l;
      }
    }
    _inAir = air;
    _bladesInAir = blades;
    // Tope de quietas: la más vieja se va en 2 s (una por cuadro alcanza:
    // caen pocas por segundo).
    if (restingNow > maxResting && oldestRest != null) {
      oldestRest
        ..leaving = true
        ..life = math.min(oldestRest.life, oldestRest.age + 2);
    }
  }

  void _spawn(double dt, Vector3 camera, LeafWorld world,
      List<LeafSource> sources, WindSample wind) {
    if (sources.isNotEmpty) {
      _leafDebt += dt * leafRate(wind.base, wind.gust);
      while (_leafDebt >= 1) {
        _leafDebt -= 1;
        if (_inAir >= maxAir) continue;
        final s = sources[_rng.nextInt(sources.length)];
        // Los arbustos sueltan menos.
        if (s.bush && _rng.nextDouble() < 0.6) continue;
        if (_leaf(s)) _inAir++;
      }
    } else {
      _leafDebt = 0;
    }
    _grassDebt += dt * grassRate(wind.gust);
    while (_grassDebt >= 1) {
      _grassDebt -= 1;
      if (_bladesInAir >= maxBlades) continue;
      if (_blade(camera, world)) _bladesInAir++;
    }
  }

  Leaf? _take() {
    final alive = active;
    if (alive >= maxActive) return null;
    for (var k = 0; k < capacity; k++) {
      final l = leaves[_next];
      _next = (_next + 1) % capacity;
      if (l.mode == LeafMode.off) return l;
    }
    return null;
  }

  bool _leaf(LeafSource s) {
    final l = _take();
    if (l == null) return false;
    final t1 = _tangent(s.up), t2 = s.up.cross(t1)..normalize();
    final a = _rng.nextDouble() * 2 * math.pi;
    final r = s.height * (s.bush ? 0.35 : 0.28) * math.sqrt(_rng.nextDouble());
    l.pos
      ..setFrom(s.base)
      ..addScaled(s.up, s.height * (s.bush ? 0.5 : 0.55 + 0.4 * _rng.nextDouble()))
      ..addScaled(t1, math.cos(a) * r)
      ..addScaled(t2, math.sin(a) * r);
    l.vel.setZero();
    _start(l, grass: false);
    return true;
  }

  bool _blade(Vector3 camera, LeafWorld world) {
    final l = _take();
    if (l == null) return false;
    final up = camera.normalized();
    final dir = WindField.direction - up * WindField.direction.dot(up);
    if (dir.length2 < 1e-8) return false;
    dir.normalize();
    final side = up.cross(dir)..normalize();
    // Del lado de donde viene el viento: pasan por delante.
    final p = camera +
        dir * (-1.5 - 2.5 * _rng.nextDouble()) +
        side * ((_rng.nextDouble() - 0.5) * 5);
    final d = p.normalized();
    if (world.isWater(d)) return false;
    l.pos.setFrom(d * (world.surfaceRadius(d) + 0.01));
    l.vel
      ..setFrom(up)
      ..scale(0.08 + 0.08 * _rng.nextDouble());
    _start(l, grass: true);
    l.life = grassLife.$1 + (grassLife.$2 - grassLife.$1) * _rng.nextDouble();
    return true;
  }

  void _start(Leaf l, {required bool grass}) {
    l
      ..mode = LeafMode.air
      ..grass = grass
      ..age = 0
      ..life = 0
      ..seed = _rng.nextDouble()
      ..spin = _rng.nextDouble() * 2 * math.pi
      ..spinRate = (grass ? 5 : 2.5) * (0.5 + _rng.nextDouble()) *
          (_rng.nextBool() ? 1 : -1)
      ..tint = grass
          ? 0
          : (_rng.nextDouble() < 0.72 ? 0 : (_rng.nextBool() ? 1 : 2))
      ..ground = 0
      ..leaving = false
      ..checkIn = _rng.nextInt(checkEvery)
      ..drag = 0.5 + 0.7 * _rng.nextDouble()
      ..sink = 0.7 + 0.7 * _rng.nextDouble();
    l.axis
      ..setValues(_rng.nextDouble() - 0.5, _rng.nextDouble() - 0.5,
          _rng.nextDouble() - 0.5)
      ..normalize();
  }

  void _air(Leaf l, double dt, LeafWorld world, Vector3 dir, WindSample wind,
      double Function(Vector3) gustAt) {
    final up = l.pos.normalized();
    final g = gustAt(l.pos);
    final w = dir - up * dir.dot(up);
    if (w.length2 > 1e-8) w.normalize();
    final speed = windSpeed(wind.base, g) * l.drag;
    final side = up.cross(w);
    // Vaivén de hoja: de lado y un poco arriba-abajo, a frecuencia fija.
    final ph = 2 * math.pi * (flutterHz * l.age + l.seed);
    final amp = flutterAmp * (1 + 1.5 * g + wind.base);
    final target = w * speed +
        side * (math.sin(ph) * amp) +
        up * (-(l.grass ? fall * 0.6 : fall) *
                l.sink *
                (0.75 + 0.5 * math.cos(ph)) +
            0.035 * g / l.sink);
    // Se acerca a lo que pide el aire (las briznas, más rápido).
    final k = 1 - math.exp(-dt * (l.grass ? 3.0 : 1.6));
    l.vel.addScaled(target - l.vel, k);
    l.pos.addScaled(l.vel, dt);
    l.spin += l.spinRate * (1 + g) * dt;
    if (l.grass && l.age > l.life) {
      l.mode = LeafMode.off;
      return;
    }
    // El suelo se mide cada pocos cuadros (es lo caro).
    if (--l.checkIn <= 0 || l.ground == 0) {
      l.checkIn = checkEvery;
      l.ground = world.surfaceRadius(up);
    }
    if (l.pos.length > l.ground + 0.004) return;
    // Tocó: agua o suelo.
    final d = l.pos.normalized();
    final surface = world.surfaceRadius(d);
    if (world.isWater(d)) {
      l.pos.setFrom(d * surface);
      l
        ..mode = LeafMode.water
        ..age = 0
        ..life = _between(waterLife);
      l.vel.setZero();
    } else if (l.grass) {
      l.mode = LeafMode.off;
    } else {
      l.pos.setFrom(d * (surface + 0.002));
      l
        ..mode = LeafMode.ground
        ..age = 0
        ..life = _between(groundLife);
      l.vel.setZero();
    }
  }

  void _ground(Leaf l, double dt, WindSample wind,
      double Function(Vector3) gustAt) {
    if (l.age > l.life) {
      l.mode = LeafMode.off;
      return;
    }
    // Una ráfaga fuerte la vuelve a levantar (pocas veces).
    if (wind.gust > liftGust * 0.8) {
      final g = gustAt(l.pos);
      if (g > liftGust &&
          _inAir < maxAir &&
          _rng.nextDouble() < dt * 0.15 * g) {
        _inAir++;
        l.vel
          ..setFrom(l.pos.normalized())
          ..scale(0.1 + 0.1 * g);
        l
          ..mode = LeafMode.air
          ..age = 0.5
          ..ground = 0;
      }
    }
  }

  void _water(Leaf l, double dt, LeafWorld world, Vector3 dir,
      WindSample wind) {
    if (l.age > l.life) {
      l.mode = LeafMode.off;
      return;
    }
    final up = l.pos.normalized();
    // La lleva la corriente y un poco el viento; se mece a ritmo fijo.
    final cur = world.currentAt(l.pos);
    final w = dir - up * dir.dot(up);
    final drift = cur + w * (0.012 * (0.3 + wind.base + wind.gust));
    l.vel.addScaled(drift - l.vel, 1 - math.exp(-dt * 0.8));
    l.pos.addScaled(l.vel, dt);
    l.spin += 0.25 * (l.spinRate > 0 ? 1 : -1) * dt;
    // Pegada a la superficie (se mide de a ratos: el agua es casi plana).
    if (--l.checkIn <= 0 || l.ground == 0) {
      l.checkIn = checkEvery * 2;
      final d = l.pos.normalized();
      // Si la corriente la sacó a la orilla, queda en el suelo.
      if (!world.isWater(d)) {
        l
          ..mode = LeafMode.ground
          ..age = 0
          ..life = _between(groundLife);
        l.pos.setFrom(d * (world.surfaceRadius(d) + 0.002));
        return;
      }
      l.ground = world.surfaceRadius(d);
    }
    // El mismo ritmo que todo lo que flota (`FloatRules.bobHz`), más
    // bajito: una hoja casi no tiene calado.
    final bob = 0.15 * FloatRules.bobHeight *
        math.sin(2 * math.pi * (FloatRules.bobHz * l.age + l.seed));
    l.pos
      ..normalize()
      ..scale(l.ground + 0.001 + bob);
  }

  double _between((double, double) r) =>
      r.$1 + (r.$2 - r.$1) * _rng.nextDouble();

  static Vector3 _tangent(Vector3 up) =>
      up.cross(up.y.abs() < 0.9 ? Vector3(0, 1, 0) : Vector3(1, 0, 0))
        ..normalize();
}
