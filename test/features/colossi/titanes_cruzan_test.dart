import 'dart:math' as math;

import 'package:alas_del_reino/features/colossi/domain/colossus_kinds.dart';
import 'package:alas_del_reino/features/colossi/domain/colossus_pathfinder.dart';
import 'package:alas_del_reino/features/colossi/domain/colossus_plan.dart';
import 'package:alas_del_reino/features/colossi/domain/colossus_walker.dart';
import 'package:alas_del_reino/features/colossi/domain/protected_zones.dart';
import 'package:alas_del_reino/features/colossi/domain/terrain_cost_map.dart';
import 'package:alas_del_reino/features/colossi/domain/titan_bond.dart';
import 'package:alas_del_reino/features/planet/domain/planet_config.dart';
import 'package:alas_del_reino/features/planet/domain/terrain_sampler.dart';
import 'package:alas_del_reino/features/planet/domain/worldgen/atlas_builder.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// Los domados cruzan el planeta; los salvajes, en su continente
/// (`colosales.md` §11.4, §12.3).
void main() {
  late TerrainCostMap map;
  late int home;
  late Vector3 from;
  const seed = 42;
  final h = ColossusKind.tortuga.height;

  setUpAll(() {
    var config = const PlanetConfig(seed: seed);
    final atlas = AtlasBuilder.build(config);
    config = config.withAtlas(atlas);
    map = TerrainCostMap.build(config, zones: ProtectedZones.fromAtlas(atlas));
    final s = TerrainSampler.startDirection.normalized();
    home = map.continents[map.cellOf(s.x, s.y, s.z)];
    final c = map.corridors[home]!;
    from = map.direction(c.cells[c.cells.length ~/ 2]);
  });

  int cellOf(Vector3 d) => map.cellOf(d.x, d.y, d.z);

  /// Puntos cada ~1/4 de celda a lo largo de [r].
  Iterable<int> cellsAlong(ColossusRoute r) sync* {
    final step = map.cellSize * 0.25;
    for (var s = 0.0; s <= r.length; s += step) {
      yield cellOf(r.at(s));
    }
  }

  test('un domado de tierra llega a otro continente cruzando el mar', () {
    final others = [
      for (final c in map.corridors.values)
        if (c.continent != home) c,
    ];
    expect(others, isNotEmpty);
    var crossed = 0;
    for (final o in others) {
      final target = map.direction(o.cells[o.cells.length ~/ 2]);
      final route = ColossusPlan.toward(
        map,
        from,
        target,
        seed,
        ColossusGait.tamed(h),
      );
      expect(route, isNotNull, reason: 'al continente ${o.continent}');
      // Llega junto al destino (a veces la celda de llegada es de la
      // placa vecina pegada: la misma tierra).
      final end = cellOf(route!.points.last);
      expect(map.continents[end], isNot(home));
      expect(
        map.distanceTo(end, target.x, target.y, target.z),
        lessThanOrEqualTo(TitanCourse.aimSlack),
      );
      if (cellsAlong(route).any((c) => map.kinds[c] == CellKind.deep.index)) {
        crossed++;
      }
    }
    // Al menos una ruta pasa por agua honda (otro continente, otro mar).
    expect(crossed, greaterThan(0));
  });

  test('nadar es caro: si hay camino por tierra, va por tierra', () {
    final c = map.corridors[home]!;
    final to = map.direction(c.cells[c.cells.length ~/ 5]);
    final wild = ColossusPathfinder(
      map,
      seed: seed,
    ).findPath(from, to, ColossusGait.land(h));
    final tamed = ColossusPathfinder(
      map,
      seed: seed,
    ).findPath(from, to, ColossusGait.tamed(h));
    expect(wild, isNotNull);
    expect(tamed, isNotNull);
    expect(
      cellsAlong(tamed!).where((c) => map.kinds[c] == CellKind.deep.index),
      isEmpty,
    );
  });

  test('un salvaje pasea en su continente y nunca entra al mar hondo', () {
    final g = ColossusGait.land(h);
    // Paseando (lo único que hace un salvaje), sus rutas quedan en su
    // continente y nunca por agua honda.
    var at = from;
    for (var leg = 0; leg < 12; leg++) {
      final r = ColossusPlan.next(map, at, seed, leg, gait: g);
      if (r == null) continue;
      // (Puede pisar tierra de una placa vecina pegada: la misma masa de
      // tierra; el destino es siempre de la suya.)
      for (final c in cellsAlong(r)) {
        expect(map.kinds[c], isNot(CellKind.deep.index));
      }
      // El destino: de su continente o de su corredor (que puede montar
      // un poco la placa vecina).
      final k = map.continents[cellOf(at)];
      final end = cellOf(r.points.last);
      expect(
        map.continents[end] == k ||
            (map.corridors[k]?.cells.contains(end) ?? false),
        isTrue,
      );
      at = r.points.last;
    }
  });

  test('los de mar llegan con «ir» a cualquier costa', () {
    // Empieza en lo más hondo (mar abierto) y marca su océano.
    var start = 0;
    for (var c = 1; c < map.cellCount; c++) {
      if (map.heights[c] < map.heights[start]) start = c;
    }
    final ocean = {start};
    final queue = [start];
    for (var i = 0; i < queue.length; i++) {
      for (var m = 0; m < 8; m++) {
        final o = map.neighbors[queue[i] * 8 + m];
        if (o >= 0 && map.standable(o, ColossusGait.ocean) && ocean.add(o)) {
          queue.add(o);
        }
      }
    }
    // Costas que dan a ese océano (agua de mar al lado y su agua honda a
    // menos de 4 holguras), una por continente.
    final coast = <int, int>{};
    for (var c = 0; c < map.cellCount; c++) {
      if (map.kinds[c] != CellKind.land.index) continue;
      final k = map.continents[c];
      if (coast.containsKey(k)) continue;
      var shore = false;
      for (var m = 0; m < 8 && !shore; m++) {
        final o = map.neighbors[c * 8 + m];
        shore = o >= 0 && map.isSea(o);
      }
      if (!shore) continue;
      final d = map.direction(c);
      for (final o in ocean) {
        if (map.distanceTo(o, d.x, d.y, d.z) < TitanCourse.aimSlack * 3.5) {
          coast[k] = c;
          break;
        }
      }
    }
    expect(coast.length, greaterThan(1));
    for (final c in coast.values) {
      final t = map.direction(c);
      final r = ColossusPlan.toward(
        map,
        map.direction(start),
        t,
        seed,
        ColossusGait.ocean,
      );
      expect(r, isNotNull, reason: 'a la costa de ${map.continents[c]}');
      expect(
        map.distanceTo(cellOf(r!.points.last), t.x, t.y, t.z),
        lessThanOrEqualTo(TitanCourse.aimSlack * 4),
      );
    }
  });

  test('nadando: medio hundido, el lomo afuera, a la mitad y sin pisadas', () {
    const r = 12500.0;
    final k = ColossusKind.tortuga;
    final route = ColossusPlan.skyLine(
      Vector3(0, 1, 0),
      Vector3(math.sin(4000 / r), math.cos(4000 / r), 0),
      r,
    );
    // Fondo hondo (mar) y el de tierra que nada, como en el juego.
    final sink = k.rimY * k.scale * 0.85;
    ColossusWalker make() => ColossusWalker(
          route,
          (_) => r - 300,
          speed: 3,
          scale: k.scale,
          dims: k.dims,
        );
    final swim = make()
      ..swimWater = r
      ..swimFloor = r - sink;
    final dry = ColossusWalker(
      route,
      (_) => r,
      speed: 3,
      scale: k.scale,
      dims: k.dims,
    );
    for (var i = 0; i < 1800; i++) {
      swim.update(1 / 30);
      dry.update(1 / 30);
      if (i > 300) {
        // El borde del lomo, siempre sobre el agua.
        final b = ColossusShape.body * 12;
        final o =
            Vector3(swim.frames[b], swim.frames[b + 1], swim.frames[b + 2]);
        final rim = o.length - k.dims.hipHeight * k.scale + k.rimY * k.scale;
        expect(rim, greaterThan(r + 5));
      }
    }
    expect(swim.swimming, isTrue);
    expect(swim.footfalls, isEmpty);
    expect(swim.currentSpeed / dry.currentSpeed, closeTo(0.5, 0.05));
  });
}
