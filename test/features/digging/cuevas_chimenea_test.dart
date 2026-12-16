import 'dart:math' as math;

import 'package:alas_del_reino/features/digging/data/dig_base.dart';
import 'package:alas_del_reino/features/digging/data/dig_chunk_mesher.dart';
import 'package:alas_del_reino/features/digging/domain/cave_field.dart';
import 'package:alas_del_reino/features/digging/domain/cavern_decor.dart';
import 'package:alas_del_reino/features/digging/domain/dig_caves.dart';
import 'package:alas_del_reino/features/digging/domain/dig_ops.dart';
import 'package:alas_del_reino/features/digging/domain/voxel_grid.dart';
import 'package:alas_del_reino/features/guide/data/practice_site.dart';
import 'package:alas_del_reino/features/planet/domain/planet_config.dart';
import 'package:alas_del_reino/features/planet/domain/terrain_sampler.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// Las bocas en un acantilado (`cuevas_v2.md` §13.11): el techo sube
/// hasta el suelo del sitio, no el de cada columna; sin chimenea por la
/// pared hasta el cielo. Con la peor de la semilla 42 a 2 km del inicio.
void main() {
  const config = PlanetConfig(seed: 42);
  final s = TerrainSampler(config);
  final start = PracticeSite.startOf(s);
  final base = DigBase.of(config);
  final sea = config.radius;
  double ground(Vector3 d) {
    final f = VoxelGrid.faceUv(d);
    final g = base.at(f.face, f.u, f.v);
    return g.wet ? sea : g.radius;
  }

  CaveField fieldOf({required bool site}) {
    final f = CaveField(42, sea);
    if (site) f.siteGround = base.groundAtDir;
    return f;
  }

  // Aire en la pared sobre la boca: en las columnas del disco más altas
  // que el sitio + 8 u, entre el techo de siempre ([CaveField.top] bajo su
  // suelo) y su suelo; cada 1,5 u y 0,75 u.
  int wallAirAt(CaveField f, Vector3 c) {
    final up = c.normalized();
    final sg = base.groundAtDir(up);
    final (e1, e2) = CavernDecor.axes(up);
    var air = 0;
    for (var a = -11.0; a <= 11; a += 1.5) {
      for (var b = -11.0; b <= 11; b += 1.5) {
        if (a * a + b * b > 121) continue;
        final d = (c + e1 * a + e2 * b).normalized();
        final g = ground(d);
        // Lo más alto de la columna (menos hondo que el techo de siempre):
        // aire ahí es la chimenea hasta el cielo; más hondo, la cueva.
        if (g < sg + 8.5) continue;
        for (var r = math.max(g - CaveField.top, sg + 8);
            r < g - 0.5;
            r += 0.75) {
          final p = d * r;
          if (f.density(p.x, p.y, p.z, g) <= 0) air++;
        }
      }
    }
    return air;
  }

  // La entrada con la peor chimenea a 2 km del inicio (sin el suelo del
  // sitio).
  Vector3? cliff;
  {
    final old = fieldOf(site: false);
    final up0 = start.normalized();
    final (a1, a2) = CavernDecor.axes(up0);
    final sites = <Vector3>{};
    for (var a = -2000.0; a <= 2000; a += 40) {
      for (var b = -2000.0; b <= 2000; b += 40) {
        final p = up0 * sea + a1 * a + a2 * b;
        sites.addAll(old.entrancesNear(p.x, p.y, p.z, 30));
      }
    }
    var worst = 0;
    for (final site in sites) {
      if (base.groundAtDir(site.normalized()) < sea + CaveField.entranceGround) {
        continue;
      }
      final n = wallAirAt(old, site);
      if (n > worst) {
        worst = n;
        cliff = site;
      }
    }
  }

  final site = cliff!;

  test('el sitio está al pie de un acantilado', () {
        final up = site.normalized();
    final (e1, _) = CavernDecor.axes(up);
    var rise = 0.0;
    for (var a = -11.0; a <= 11; a += 1) {
      rise = [rise, ground((site + e1 * a).normalized()) - ground(up)]
          .reduce((x, y) => x > y ? x : y);
    }
    // ignore: avoid_print
    print('el suelo sube ${rise.toStringAsFixed(1)} u en el disco '
        '(sitio a ${site.distanceTo(start).toStringAsFixed(0)} u del inicio)');
    expect(rise, greaterThan(12));
  });

  test('sin chimenea: la pared sobre la boca es roca', () {
    final before = wallAirAt(fieldOf(site: false), site);
    final after = wallAirAt(fieldOf(site: true), site);
    // ignore: avoid_print
    print('aire en la pared: antes $before puntos, ahora $after');
    expect(before, greaterThan(50));
    expect(after, 0);
  });

  test('la boca sigue abierta al pie', () {
    final f = fieldOf(site: true);
    final c = site;
    final up = c.normalized();
    final (e1, e2) = CavernDecor.axes(up);
    var open = 0;
    for (var a = -5.0; a <= 5; a += 1) {
      for (var b = -5.0; b <= 5; b += 1) {
        final d = (c + e1 * a + e2 * b).normalized();
        final g = ground(d);
        // Al pie: solo las columnas no más altas que el sitio + 4 u.
        if (g > base.groundAtDir(up) + 4) continue;
        final p = d * (g - 0.6);
        if (f.density(p.x, p.y, p.z, g) <= 0) open++;
      }
    }
    // ignore: avoid_print
    print('columnas abiertas al pie: $open de 121');
    expect(open, greaterThan(3));
  });

  test('solo quita aire: ningún hueco nuevo, y al pie todo igual', () {
    // Caminar por la boca y adentro: el choque y la malla usan la misma
    // densidad; con el suelo del sitio el aire nuevo es parte del de antes
    // (no se abre nada por donde caerse) y en las columnas no más altas
    // que el sitio no cambia nada.
    final old = fieldOf(site: false), neu = fieldOf(site: true);
    final up = site.normalized();
    final sg = base.groundAtDir(up);
    final (e1, e2) = CavernDecor.axes(up);
    var n = 0, removed = 0;
    for (var a = -14.0; a <= 14; a += 1) {
      for (var b = -14.0; b <= 14; b += 1) {
        final d = (site + e1 * a + e2 * b).normalized();
        final g = ground(d);
        for (var z = 0.2; z < 40; z += 0.4) {
          final p = d * (g - z);
          final was = old.density(p.x, p.y, p.z, g) <= 0;
          final now = neu.density(p.x, p.y, p.z, g) <= 0;
          n++;
          if (now) expect(was, isTrue);
          if (g <= sg) expect(now, was);
          if (was && !now) removed++;
        }
      }
    }
    // ignore: avoid_print
    print('$n puntos: $removed de aire pasan a roca (la pared de arriba)');
    expect(removed, greaterThan(0));
  });

  test('con el viajero arriba, la boca se malla cerrada a 32 u', () {
    // La boca de las fotos (a 628 u del inicio): su cueva baja más de 32 u.
    final f = fieldOf(site: true);
    Vector3? mouth;
    var ops = <DigOp>[];
    for (var r = 0.0; r <= 800 && mouth == null; r += 150) {
      for (final region in DigCaves.regionsNear(start, r)) {
        final big = DigCaves.bigOf(42, region, ground, sea, field: f);
        for (final o in big.ops) {
          if (o.kind == DigOpKind.window &&
              (o.center.distanceTo(start) - 628.4).abs() < 1) {
            mouth = o.center;
            ops = [
              for (final p in big.ops)
                if (p.center.distanceTo(o.center) < p.radius + 20) p,
            ];
          }
        }
      }
    }
    final site = mouth!;
    double deepest(bool plug) {
      var deep = 0.0;
      final up = site.normalized();
      final (e1, e2) = CavernDecor.axes(up);
      final chunks = <int>{};
      for (var a = -10.0; a <= 10; a += 2) {
        for (var b = -10.0; b <= 10; b += 2) {
          final fu = VoxelGrid.faceUv((site + e1 * a + e2 * b).normalized());
          chunks.add(VoxelGrid.chunkAtUv(fu.face, fu.u, fu.v));
        }
      }
      for (final k in chunks) {
        final range = digRangeOf(base, k, ops);
        for (final sct in sectionsBetween(sea, range.lo, range.hi)) {
          final m = buildDigSection(
              base, f, VoxelGrid.sectionKey(k, sct), ops, 15,
              plug: plug);
          for (var v = 0; v < m.positions.length ~/ 3; v++) {
            final p = Vector3(m.positions[v * 3], m.positions[v * 3 + 1],
                    m.positions[v * 3 + 2]) +
                m.origin;
            final d = base.groundAtDir(p.normalized()) - p.length;
            if (d > deep) deep = d;
          }
        }
      }
      return deep;
    }

    final open = deepest(false), closed = deepest(true);
    // ignore: avoid_print
    print('lo más hondo mallado: abierta $open u, cerrada $closed u');
    expect(closed, lessThan(mouthPlugDepth + 1.5));
    expect(open, greaterThan(closed));
  });

  test('la malla de la boca queda sobre la superficie del choque', () {
    // Lo que el mallado y el choque ven igual: con el suelo del sitio no
    // hay más vértices lejos de la superficie que sin él (los que ya había
    // son del borde, §5).
    int off(CaveField f) {
      final c = site;
      final fu = VoxelGrid.faceUv(c.normalized());
      final k = VoxelGrid.chunkAtUv(fu.face, fu.u, fu.v);
      final ops = [
        for (final r in DigCaves.regionsNear(c, 0))
          for (final o in DigCaves.bigOf(42, r, ground, sea, field: f).ops)
            if (o.center.distanceTo(c) < o.radius + 20) o,
      ];
      final range = digRangeOf(base, k, ops);
      var bad = 0, n = 0;
      for (final sct in sectionsBetween(sea, range.lo, range.hi)) {
        final m =
            buildDigSection(base, f, VoxelGrid.sectionKey(k, sct), ops, 15);
        for (var v = 0; v < m.positions.length ~/ 3; v++) {
          final p = Vector3(m.positions[v * 3], m.positions[v * 3 + 1],
                  m.positions[v * 3 + 2]) +
              m.origin;
          final g = ground(p.normalized());
          n++;
          if (DigOps.densityWith(g, p.x, p.y, p.z, ops, caves: f).abs() >
              0.7) {
            bad++;
          }
        }
      }
      expect(n, greaterThan(50));
      return bad;
    }

    final before = off(fieldOf(site: false));
    final after = off(fieldOf(site: true));
    // ignore: avoid_print
    print('vértices lejos de la superficie: antes $before, ahora $after');
    expect(after, lessThanOrEqualTo(before));
  });
}
