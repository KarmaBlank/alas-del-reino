import 'dart:math' as math;

import 'package:alas_del_reino/features/digging/data/dig_base.dart';
import 'package:alas_del_reino/features/digging/data/dig_chunk_mesher.dart';
import 'package:alas_del_reino/features/digging/domain/cave_field.dart';
import 'package:alas_del_reino/features/digging/domain/cavern_decor.dart';
import 'package:alas_del_reino/features/digging/domain/dig_caves.dart';
import 'package:alas_del_reino/features/digging/domain/dig_ops.dart';
import 'package:alas_del_reino/features/digging/domain/voxel_grid.dart';
import 'package:alas_del_reino/features/planet/domain/planet_config.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// Cuevas v2.1 (`cuevas_v2.md` §4 y §11): más queso y en pisos, espagueti
/// ancho y barrancos; las entradas de v3 (§13.7) en lugar de las bocas
/// grandes.
void main() {
  group('El campo (suelo parejo a 40 u sobre el mar)', () {
    const sea = 12500.0;
    const g = sea + 40;
    // Por semilla: la fracción hueca entre 20 y 70 u de hondura, qué
    // término manda en el hueco, los anchos de paso y las alturas.
    final stats = <int, _Stats>{
      for (final seed in [42, 7]) seed: _Stats.of(CaveField(seed, sea), g),
    };

    test('el hueco entre 20 y 70 u es ~20–30 %', () {
      for (final e in stats.entries) {
        // La roca quebrada (§14) se lleva cerca de un punto.
        expect(e.value.hollow, inInclusiveRange(0.19, 0.30),
            reason: 'semilla ${e.key}');
      }
    });

    test('los fideos son menos del 10 % del hueco', () {
      for (final s in stats.values) {
        expect(s.noodles, lessThan(0.10));
        // El queso manda: es lo que hace las cavernas.
        expect(s.cheese, greaterThan(0.5));
      }
    });

    test('la mediana del ancho de paso es de 3 u o más', () {
      for (final s in stats.values) {
        expect(_median(s.widths), greaterThanOrEqualTo(3));
      }
    });

    test('el espagueti mide de 3 a 6 u de ancho', () {
      for (final s in stats.values) {
        final m = _median(s.spaghetti);
        expect(m, inInclusiveRange(3, 6.5));
      }
    });

    test('hay cavernas de 25 u de alto o más (entra el ave)', () {
      for (final s in stats.values) {
        expect(s.tallest, greaterThanOrEqualTo(25));
      }
    });
  });

  group('Entradas y barrancos (semilla 42)', () {
    const config = PlanetConfig(seed: 42);
    final base = DigBase.of(config);
    final sea = config.radius;
    final field = CaveField(42, sea);
    double ground(Vector3 d) {
      final f = VoxelGrid.faceUv(d);
      final g = base.at(f.face, f.u, f.v);
      return g.wet ? sea : g.radius;
    }

    // Un bloque de 6 × 6 regiones en tierra.
    final bigs = [
      for (var a = 20; a < 26; a++)
        for (var b = 20; b < 26; b++)
          DigCaves.bigOf(42, (0, a, b), ground, sea, field: field),
    ];
    final openings = [for (final b in bigs) ...b.openings];
    final ravines = [for (final b in bigs) ...b.ravines];

    test('la entrada pasa por la lista que va al isolate', () {
      final w = [for (final b in bigs) ...b.ops]
          .firstWhere((o) => o.kind == DigOpKind.window);
      expect(DigOp.fromList(w.toList()), w);
    });

    test('es determinista', () {
      final again = DigCaves.bigOf(42, (0, 22, 23), ground, sea, field: field);
      final first = bigs[2 * 6 + 3];
      expect(again.ops, first.ops);
      expect(again.openings, first.openings);
    });

    // El hueco a [depth] u bajo el suelo en una rejilla de 1,5 u del disco
    // de la entrada [m]: cuántos puntos.
    int openIn(Vector3 m, double depth) {
      final u = m.normalized();
      final (e1, e2) = CavernDecor.axes(u);
      var n = 0;
      for (var x = -9.0; x <= 9; x += 1.5) {
        for (var y = -9.0; y <= 9; y += 1.5) {
          final q = (m + e1 * x + e2 * y).normalized();
          final gq = ground(q);
          final p = q * (gq - depth);
          if (field.air(p.x, p.y, p.z, gq) > 0) n++;
        }
      }
      return n;
    }

    test('la mayoría de las entradas abre el suelo y baja a las cuevas', () {
      expect(openings.length, greaterThan(10));
      var open = 0, down = 0;
      for (final m in openings) {
        if (openIn(m, 1) > 0) {
          open++;
          if (openIn(m, CaveField.topFull + 2) > 0) down++;
        }
      }
      expect(open / openings.length, greaterThan(0.6));
      expect(down / open, greaterThan(0.6));
    });

    test('la entrada no es un caño: el borde es irregular', () {
      var irregular = 0, n = 0;
      for (final m in openings) {
        final u = m.normalized();
        final (e1, e2) = CavernDecor.axes(u);
        // Hasta dónde llega el hueco a 1 u bajo el suelo en 16 rumbos,
        // desde el punto más abierto cerca del medio.
        final reach = <double>[];
        for (var k = 0; k < 16; k++) {
          final a = k * math.pi / 8;
          final dir = e1 * math.cos(a) + e2 * math.sin(a);
          var t = 0.0;
          while (t < CaveField.entranceRadius) {
            final q = (m + dir * t).normalized();
            final gq = ground(q);
            final p = q * (gq - 1);
            if (field.air(p.x, p.y, p.z, gq) <= 0) break;
            t += 0.25;
          }
          reach.add(t);
        }
        final hi = reach.reduce(math.max);
        if (hi < 1) continue;
        n++;
        if (hi - reach.reduce(math.min) > 0.4 * hi) irregular++;
      }
      expect(n, greaterThan(3));
      expect(irregular / n, greaterThan(0.7));
    });

    test('lejos de una entrada, nada de cueva sobre el techo de siempre', () {
      final rnd = math.Random(5);
      var checked = 0;
      for (var i = 0; i < 400; i++) {
        final u = -1 + (20 + 6 * rnd.nextDouble()) * 2 / 48;
        final v = -1 + (20 + 6 * rnd.nextDouble()) * 2 / 48;
        final d = VoxelGrid.direction(0, u, v);
        final g = ground(d);
        if (openings.any((o) => o.distanceTo(d * g) < 14)) continue;
        checked++;
        for (final depth in [1.0, 6.0, CaveField.top - 0.5]) {
          final p = d * (g - depth);
          expect(field.air(p.x, p.y, p.z, g), lessThanOrEqualTo(0));
        }
      }
      expect(checked, greaterThan(300));
    });

    test('la física ve el hueco de la entrada (con la operación que la '
        'marca)', () {
      var seen = 0;
      for (final b in bigs) {
        // Solo las entradas (el barranco cava aparte).
        final windows = [
          for (final o in b.ops)
            if (o.kind == DigOpKind.window) o,
        ];
        for (final m in b.openings) {
          final u = m.normalized();
          final (e1, e2) = CavernDecor.axes(u);
          for (var x = -6.0; x <= 6; x += 1.5) {
            for (var y = -6.0; y <= 6; y += 1.5) {
              final q = (m + e1 * x + e2 * y).normalized();
              final gq = ground(q);
              final p = q * (gq - 1);
              final want = field.density(p.x, p.y, p.z, gq);
              final got = DigOps.densityWith(gq, p.x, p.y, p.z, windows,
                  caves: field);
              expect(got, closeTo(want, 1e-9));
              if (got < 0) seen++;
            }
          }
        }
      }
      expect(seen, greaterThan(0));
    });

    test('una entrada abierta se malla desde el suelo con pared de roca', () {
      final m = openings.firstWhere((m) => openIn(m, 1) > 6);
      final b = bigs.firstWhere((b) => b.openings.contains(m));
      final u = m.normalized();
      final f = VoxelGrid.faceUv(u);
      final k = VoxelGrid.chunkAtUv(f.face, f.u, f.v);
      final g = ground(u);
      var rock = 0;
      for (final depth in [0.5, 4.0, 9.0]) {
        final s = VoxelGrid.sectionOfLayer(VoxelGrid.layerAt(sea, g - depth));
        final ops = [
          for (final o in b.ops)
            if (o.kind == DigOpKind.window && o.center.distanceTo(m) < 1) o,
        ];
        final mesh = buildDigSection(
            base, field, VoxelGrid.sectionKey(k, s), ops, 15,
            cave: true);
        for (var i = 3; i < mesh.colors.length; i += 4) {
          if (mesh.colors[i] > 0.45 && mesh.colors[i] < 0.8) rock++;
        }
      }
      expect(rock, greaterThan(0));
    });

    test('las esferas de paso no son salas (sin poza ni cascada)', () {
      for (final b in bigs) {
        for (final o in b.ops) {
          if (o.amount == DigCaves.passage) {
            expect(CavernDecor.isHall(o), isFalse);
          }
        }
        for (final h in b.halls) {
          expect(CavernDecor.isHall(h), isTrue);
        }
      }
    });

    test('ningún lugar de tierra queda a más de ~300 u de una entrada o un '
        'barranco', () {
      final spots = [
        ...openings,
        for (final r in ravines) ...[r.from, r.to, (r.from + r.to) * 0.5],
      ];
      final rnd = math.Random(3);
      var land = 0, near = 0;
      for (var i = 0; i < 400; i++) {
        final u = -1 + (21 + 4 * rnd.nextDouble()) * 2 / 48;
        final v = -1 + (21 + 4 * rnd.nextDouble()) * 2 / 48;
        final d = VoxelGrid.direction(0, u, v);
        final g = ground(d);
        if (g < sea + CaveField.entranceGround) continue;
        land++;
        final p = d * g;
        if (spots.any((s) => s.distanceTo(p) < 300)) near++;
      }
      expect(land, greaterThan(100));
      // Sin entradas bajo el mar + 14 u (`water.md` §16): 0,97 → 0,95.
      expect(near / land, greaterThan(0.95));
    });

    test('las paredes del barranco son roca a cielo abierto: gris tibia '
        'con estratos, no la roca azul de cueva', () {
      final r = ravines.first;
      final b = bigs.firstWhere((b) => b.ravines.contains(r));
      final mid = (r.from + r.to).normalized();
      final f = VoxelGrid.faceUv(mid);
      final k = VoxelGrid.chunkAtUv(f.face, f.u, f.v);
      final g = ground(mid);
      var open = 0, warm = 0, cave = 0;
      for (var depth = 4.0; depth < r.depth; depth += 9) {
        final s = VoxelGrid.sectionOfLayer(VoxelGrid.layerAt(sea, g - depth));
        final m = buildDigSection(base, field, VoxelGrid.sectionKey(k, s),
            b.ops, 15,
            cave: true);
        for (var i = 0; i < m.colors.length; i += 4) {
          // Solo lo del barranco (no las cuevas de ruido de al lado).
          final v = i ~/ 4;
          final p = Vector3(m.positions[v * 3], m.positions[v * 3 + 1],
                  m.positions[v * 3 + 2]) +
              m.origin;
          if (_toSegment(p.normalized() * sea, r.from.normalized() * sea,
                  r.to.normalized() * sea) >
              r.width / 2 + 2) {
            continue;
          }
          // Y sobre su fondo (debajo hay cuevas de ruido).
          if (p.length < g - r.depth - 1) continue;
          final a = m.colors[i + 3];
          if ((a - openRockAlpha).abs() < 1e-4) {
            open++;
            if (m.colors[i] > m.colors[i + 2]) warm++;
          } else if ((a - 0.55).abs() < 1e-4) {
            cave++;
          }
        }
      }
      expect(open, greaterThan(100));
      expect(warm / open, greaterThan(0.9));
      // A cielo abierto casi todo (lo de cueva, solo bajo una saliente).
      expect(cave, lessThan(open * 0.2));
    });

    test('de lejos el barranco va a media resolución: ~4 veces menos '
        'triángulos y la misma forma (rendimiento, 2026-12-14)', () {
      final r = ravines.first;
      final b = bigs.firstWhere((b) => b.ravines.contains(r));
      final mid = (r.from + r.to).normalized();
      final f = VoxelGrid.faceUv(mid);
      final k = VoxelGrid.chunkAtUv(f.face, f.u, f.v);
      final g = ground(mid);
      var full = 0, half = 0;
      for (var depth = 4.0; depth < r.depth; depth += 9.6) {
        final key = VoxelGrid.sectionKey(
            k, VoxelGrid.sectionOfLayer(VoxelGrid.layerAt(sea, g - depth)));
        final m1 = buildDigSection(base, field, key, b.ops, 15, cave: true);
        final m2 = buildDigSection(base, field, key, b.ops, 15,
            cave: true, stride: 2);
        full += m1.triangleCount;
        half += m2.triangleCount;
        // Cada vértice de la media, sobre la superficie (a menos de 0,3 u).
        for (var i = 0; i < m2.positions.length; i += 3 * 7) {
          final p = Vector3(m2.positions[i], m2.positions[i + 1],
                  m2.positions[i + 2]) +
              m2.origin;
          final d = DigOps.densityWith(
              base.radiusAt(VoxelGrid.faceUv(p.normalized()).face,
                  VoxelGrid.faceUv(p.normalized()).u,
                  VoxelGrid.faceUv(p.normalized()).v),
              p.x, p.y, p.z, b.ops, caves: field);
          expect(d.abs(), lessThan(0.45));
        }
      }
      expect(full, greaterThan(1000));
      expect(half / full, lessThan(0.4));
    });

    test('barrancos de 8–16 u de ancho y 22–40 u de hondo (el fondo se ve desde el aire), a cielo abierto',
        () {
      expect(ravines.length, greaterThan(3));
      var deep = 0;
      for (final r in ravines) {
        expect(r.width, inInclusiveRange(DigCaves.ravineMinWidth, DigCaves.ravineMaxWidth));
        expect(r.depth, lessThanOrEqualTo(DigCaves.ravineMaxDepth));
        if (r.depth >= DigCaves.ravineMinDepth) deep++;
        // Ninguno es una zanja: al menos 10 u de hondo.
        expect(r.depth, greaterThanOrEqualTo(10));
      }
      // La mayoría llega a su hondura; desde §13.10 también salen en lo
      // bajo (16 u sobre el mar), menos hondos.
      expect(deep / ravines.length, greaterThan(0.5));
      for (final b in bigs) {
        if (b.ravines.isEmpty) continue;
        // Arriba, abiertos: esferas de paso que cortan el suelo.
        final open = b.ops.where((o) =>
            o.amount == DigCaves.passage &&
            ground(o.center.normalized()) - o.center.length < 0);
        expect(open, isNotEmpty);
      }
    });
  });
}

double _toSegment(Vector3 p, Vector3 a, Vector3 b) {
  final ab = b - a;
  final t = ((p - a).dot(ab) / ab.length2).clamp(0.0, 1.0);
  return (a + ab * t).distanceTo(p);
}

double _median(List<double> l) {
  final s = [...l]..sort();
  return s[s.length ~/ 2];
}

class _Stats {
  _Stats(this.hollow, this.cheese, this.noodles, this.widths, this.spaghetti,
      this.tallest);

  /// Fracción hueca, del hueco: cuánto es queso y cuánto fideos.
  final double hollow, cheese, noodles;

  /// Anchos de paso (la cuerda horizontal más corta de 4 rumbos) en
  /// puntos huecos al azar, y los de los que son espagueti.
  final List<double> widths, spaghetti;

  /// La corrida vertical de hueco más alta (u).
  final double tallest;

  static _Stats of(CaveField f, double g) {
    final rnd = math.Random(1);
    Vector3 at(double a, double b, double depth) =>
        (Vector3(1, a, b)..normalize()) * (g - depth);
    bool hollow(Vector3 p) => f.air(p.x, p.y, p.z, g) > 0;
    var n = 0, h = 0;
    final terms = [0, 0, 0, 0];
    final widths = <double>[], spaghetti = <double>[];
    for (var i = 0; i < 5000; i++) {
      final a = (rnd.nextDouble() - 0.5) * 0.16;
      final b = (rnd.nextDouble() - 0.5) * 0.16;
      final p = at(a, b, 20 + 50 * rnd.nextDouble());
      n++;
      if (!hollow(p)) continue;
      h++;
      final term = f.lastTerm;
      terms[term]++;
      if (widths.length >= 300 && (term != 2 || spaghetti.length >= 80)) {
        continue;
      }
      final up = p.normalized();
      final e = up.cross(Vector3(0, 1, 0))..normalize();
      final nn = up.cross(e)..normalize();
      var w = double.infinity;
      for (var k = 0; k < 4; k++) {
        final ang = k * math.pi / 4;
        final dir = e * math.cos(ang) + nn * math.sin(ang);
        var chord = 0.0;
        for (final s in const [1.0, -1.0]) {
          var t = 0.0;
          while (t < 40 && hollow(p + dir * (s * t))) {
            t += 0.25;
          }
          chord += t;
        }
        w = math.min(w, chord);
      }
      if (widths.length < 300) widths.add(w);
      if (term == 2 && spaghetti.length < 80) spaghetti.add(w);
    }
    var tallest = 0.0;
    for (var i = 0; i < 200; i++) {
      final a = (rnd.nextDouble() - 0.5) * 0.16;
      final b = (rnd.nextDouble() - 0.5) * 0.16;
      var run = 0.0;
      for (var d = 14.0; d < 80; d += 0.3) {
        if (hollow(at(a, b, d))) {
          run += 0.3;
          tallest = math.max(tallest, run);
        } else {
          run = 0;
        }
      }
    }
    return _Stats(h / n, terms[1] / h, terms[3] / h, widths, spaghetti,
        tallest);
  }
}
