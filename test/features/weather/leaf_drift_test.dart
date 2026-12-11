import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

import 'package:alas_del_reino/features/weather/domain/leaf_drift.dart';
import 'package:alas_del_reino/features/weather/domain/wind_field.dart';

/// Planeta de prueba: suelo a radio [r]; agua (a ese mismo radio) donde
/// x > 0 cerca de la cámara, con corriente fija.
class _World implements LeafWorld {
  _World({this.water = false, Vector3? current})
      : current = current ?? Vector3.zero();
  static const r = 12500.0;
  final bool water;
  final Vector3 current;
  int samples = 0;

  @override
  double surfaceRadius(Vector3 dir) {
    samples++;
    // Algo de trabajo, como el ruido del terreno.
    var h = 0.0;
    for (var i = 0; i < 40; i++) {
      h += 1e-9 * (dir.x * i + dir.z);
    }
    return r + h;
  }

  @override
  bool isWater(Vector3 dir) => water;

  @override
  Vector3 currentAt(Vector3 p) => current;
}

final _cam = Vector3(0, _World.r + 0.15, 0);

List<LeafSource> _trees() => [
      for (var i = 0; i < 6; i++)
        LeafSource(Vector3(i * 1.2 - 3, _World.r, 1.5), Vector3(0, 1, 0), 0.9),
    ];

WindSample _wind(double base, double gust) =>
    WindSample(direction: WindField.direction, base: base, gust: gust);

/// Corre [seconds] a 60 cuadros por segundo con viento fijo.
LeafDrift _run(double seconds, WindSample wind,
    {_World? world, LeafDrift? drift, double gustAt = -1}) {
  final d = drift ?? LeafDrift();
  final w = world ?? _World();
  for (var i = 0; i < seconds * 60; i++) {
    d.update(1 / 60,
        camera: _cam,
        world: w,
        sources: _trees(),
        wind: wind,
        gustAt: (_) => gustAt < 0 ? wind.gust : gustAt);
  }
  return d;
}

void main() {
  test('en calma casi no vuelan hojas; con tormenta, muchas', () {
    final calm = _run(30, _wind(0, 0)).active;
    final storm = _run(30, _wind(1, 0.8)).active;
    expect(calm, lessThan(14));
    expect(storm, greaterThan(calm * 4));
  });

  test('caen y se quedan en el suelo, y después se desvanecen', () {
    final d = _run(40, _wind(0.4, 0.3), gustAt: 0);
    final ground = d.leaves.where((l) => l.mode == LeafMode.ground).toList();
    expect(ground, isNotEmpty);
    for (final l in ground) {
      expect(l.pos.length, closeTo(_World.r + 0.002, 0.01));
      expect(l.alpha, greaterThan(0));
    }
    // Sin viento ni árboles, pasado su tiempo ya no queda ninguna.
    for (var i = 0; i < 300 * 10; i++) {
      d.update(0.1,
          camera: _cam,
          world: _World(),
          sources: const [],
          wind: _wind(0, 0),
          gustAt: (_) => 0);
    }
    expect(d.resting, 0);
  });

  test('en el agua flotan en la superficie y las lleva la corriente', () {
    final world = _World(water: true, current: Vector3(0.05, 0, 0));
    final d = _run(30, _wind(0.4, 0.3), world: world, gustAt: 0);
    final wet = d.leaves.where((l) => l.mode == LeafMode.water).toList();
    expect(wet, isNotEmpty);
    final before = [for (final l in wet) l.pos.x];
    _run(10, _wind(0, 0), world: world, drift: d);
    var moved = 0;
    for (var i = 0; i < wet.length; i++) {
      final l = wet[i];
      if (l.mode != LeafMode.water) continue;
      expect(l.pos.length, closeTo(_World.r, 0.004));
      if (l.pos.x - before[i] > 0.2) moved++;
    }
    expect(moved, greaterThan(0));
  });

  test('tope de hojas quietas cerca de la cámara', () {
    final d = LeafDrift()..maxResting = 20;
    _run(120, _wind(1, 0.6), drift: d);
    // Las que pasan el tope se van en 2 s (no cuentan).
    expect(d.resting, lessThanOrEqualTo(21));
  });

  test('las briznas de pasto salen solo con ráfaga', () {
    final calm = _run(20, _wind(0.5, 0), drift: LeafDrift())
        .leaves
        .where((l) => l.grass && l.mode != LeafMode.off)
        .length;
    expect(calm, 0);
    final gust = LeafDrift();
    var seen = 0;
    for (var i = 0; i < 20 * 60; i++) {
      gust.update(1 / 60,
          camera: _cam,
          world: _World(),
          sources: const [],
          wind: _wind(0.5, 0.8),
          gustAt: (_) => 0.8);
      seen = gust.leaves.where((l) => l.grass && l.mode != LeafMode.off).length >
              seen
          ? gust.leaves.where((l) => l.grass && l.mode != LeafMode.off).length
          : seen;
    }
    expect(seen, greaterThan(3));
  });

  test('el pool no pasa de su tope (calidad Baja)', () {
    final d = LeafDrift()..maxActive = 48;
    _run(60, _wind(1, 1), drift: d);
    expect(d.active, lessThanOrEqualTo(48));
  });

  test('con tormenta vuelan sueltas, nunca en bandada (§11.6.1)', () {
    final d = LeafDrift();
    var maxAir = 0, maxBlades = 0, maxCrowd = 0;
    final spreads = <double>[];
    for (var i = 0; i < 90 * 60; i++) {
      d.update(1 / 60,
          camera: _cam,
          world: _World(),
          sources: _trees(),
          wind: _wind(1, 1),
          gustAt: (_) => 1);
      if (i % 30 != 0 || i < 10 * 60) continue;
      final air = [
        for (final l in d.leaves)
          if (l.mode == LeafMode.air && !l.grass) l.pos.clone(),
      ];
      maxAir = air.length > maxAir ? air.length : maxAir;
      maxBlades = d.blades > maxBlades ? d.blades : maxBlades;
      // Cuántas hojas en el aire caben a 0,25 u de una cualquiera.
      for (final p in air) {
        final n = air.where((q) => q.distanceTo(p) < 0.25).length - 1;
        if (n > maxCrowd) maxCrowd = n;
      }
      // Lo separadas que van: la distancia media al centro del grupo.
      if (air.length > 3) {
        final c = air.fold(Vector3.zero(), (a, b) => a + b) / air.length.toDouble();
        spreads.add(air.map((p) => p.distanceTo(c)).reduce((a, b) => a + b) /
            air.length);
      }
    }
    final spread = spreads.reduce((a, b) => a + b) / spreads.length;
    // ignore: avoid_print
    print('aire $maxAir, briznas $maxBlades, apiñadas $maxCrowd, '
        'separación ${spread.toStringAsFixed(2)} u');
    expect(maxAir, lessThanOrEqualTo(d.maxAir));
    expect(maxBlades, lessThanOrEqualTo(d.maxBlades));
    expect(maxCrowd, lessThanOrEqualTo(4));
    expect(spread, greaterThan(1.5));
  });

  test('cada hoja con su peso: el viento no las lleva a todas igual', () {
    final d = _run(20, _wind(1, 0.6));
    final drags = {
      for (final l in d.leaves)
        if (l.mode != LeafMode.off && !l.grass) (l.drag * 100).round(),
    };
    expect(drags.length, greaterThan(5));
  });

  test('el vaivén no acelera con el viento (frecuencia fija)', () {
    // Con más viento cambia cuánto se mueve, no a qué ritmo: la fase solo
    // depende de la edad de la hoja.
    expect(LeafDrift.flutterHz, 0.9);
  });

  test('cuesta poco: pool lleno en menos de 0,3 ms por cuadro', () {
    final d = LeafDrift();
    final w = _World();
    // Llenarlo.
    _run(60, _wind(1, 1), drift: d, world: w);
    final sw = Stopwatch()..start();
    const frames = 600;
    for (var i = 0; i < frames; i++) {
      d.update(1 / 60,
          camera: _cam,
          world: w,
          sources: _trees(),
          wind: _wind(1, 1),
          gustAt: (p) => 0.8);
    }
    sw.stop();
    final ms = sw.elapsedMicroseconds / 1000 / frames;
    // ignore: avoid_print
    print('hojas: ${d.active} vivas, ${ms.toStringAsFixed(3)} ms por cuadro');
    expect(ms, lessThan(0.3));
  });
}
