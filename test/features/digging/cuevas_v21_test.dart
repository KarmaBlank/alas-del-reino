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
/// ancho, bocas grandes y barrancos.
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
        expect(e.value.hollow, inInclusiveRange(0.20, 0.30),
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

  group('Bocas grandes y barrancos (semilla 42)', () {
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
    final mouths = [for (final b in bigs) ...b.mouths];
    final ravines = [for (final b in bigs) ...b.ravines];

    test('es determinista', () {
      final again = DigCaves.bigOf(42, (0, 22, 23), ground, sea, field: field);
      final first = bigs[2 * 6 + 3];
      expect(again.ops, first.ops);
      expect(again.mouths.length, first.mouths.length);
    });

    test('desde cada boca, una caverna de más de 20 u a menos de 40 u', () {
      expect(mouths.length, greaterThan(20));
      for (final m in mouths) {
        expect(m.path, lessThan(40));
        // El ancho del hueco a media altura de la sala (con todo: las
        // esferas y el ruido).
        final all = [for (final b in bigs) ...b.ops];
        final hall = m.hall;
        final up = hall.center.normalized();
        final at = hall.center;
        final g = ground(up);
        double dens(Vector3 p) => DigOps.densityWith(
            ground(p.normalized()), p.x, p.y, p.z, all,
            caves: field);
        expect(dens(at), lessThan(0));
        expect(_widest(at, dens), greaterThan(20),
            reason: 'sala en ${hall.center}');
        // Con techo: la sala no abre un cráter.
        expect(g - (hall.center.length + hall.rise),
            greaterThanOrEqualTo(DigCaves.bigRoof - 0.01));
      }
    });

    test('la boca: en ladera de más de 25°, un arco de 6–8 u de alto con '
        'roca encima y piso parejo', () {
      for (final b in bigs) {
        for (final m in b.mouths) {
          expect(m.slope, greaterThanOrEqualTo(DigCaves.bigSlope));
          expect(2 * m.arch, inInclusiveRange(6, 8));
          final up = m.mouth.normalized();
          double dens(Vector3 p) => DigOps.densityWith(
              ground(p.normalized()), p.x, p.y, p.z, b.ops,
              caves: field);
          // Bajo el arco: hueco hasta casi su alto; encima, roca.
          for (final s in [2.0, 4.0]) {
            final p = m.mouth + m.inward * s;
            final pu = p.normalized();
            expect(dens(p + pu * 0.6), lessThan(0), reason: 'piso libre');
            expect(dens(p + pu * (1.6 * m.arch)), lessThan(0),
                reason: 'alto del arco');
            expect(dens(p + pu * (2 * m.arch + 1.2)), greaterThan(0),
                reason: 'techo de roca');
          }
          // El piso, parejo: a 1 u de cada lado del medio, casi a la misma
          // altura (±0,5 u).
          final side = up.cross(m.inward)..normalize();
          double floorAt(Vector3 p) {
            final u = p.normalized();
            for (var z = 2.0; z > -3; z -= 0.05) {
              if (dens(p + u * z) > 0) return z;
            }
            return -3;
          }

          final mid = m.mouth + m.inward * 3;
          final f0 = floorAt(mid);
          expect(floorAt(mid + side * 1.2), closeTo(f0, 0.5));
          expect(floorAt(mid - side * 1.2), closeTo(f0, 0.5));
        }
      }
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

    test('ningún lugar de tierra queda a más de ~300 u de una boca grande',
        () {
      final spots = [
        for (final m in mouths) m.mouth,
        for (final r in ravines) ...[r.from, r.to, (r.from + r.to) * 0.5],
      ];
      final rnd = math.Random(3);
      var land = 0, near = 0;
      for (var i = 0; i < 400; i++) {
        final u = -1 + (21 + 4 * rnd.nextDouble()) * 2 / 48;
        final v = -1 + (21 + 4 * rnd.nextDouble()) * 2 / 48;
        final d = VoxelGrid.direction(0, u, v);
        final g = ground(d);
        if (g < sea + 6) continue;
        land++;
        final p = d * g;
        if (spots.any((s) => s.distanceTo(p) < 300)) near++;
      }
      expect(land, greaterThan(100));
      expect(near / land, greaterThan(0.97));
    });

    test('la boca no es un caño: el ancho cambia a lo largo y no es igual '
        'de los dos lados (revisión v2.1)', () {
      var asym = 0, varied = 0, n = 0;
      for (final b in bigs) {
        for (final m in b.mouths) {
          n++;
          final up = m.mouth.normalized();
          final side = up.cross(m.inward)..normalize();
          double dens(Vector3 p) => DigOps.densityWith(
              ground(p.normalized()), p.x, p.y, p.z, b.ops,
              caves: field);
          double reach(Vector3 from, Vector3 dir) {
            var t = 0.0;
            while (t < 12 && dens(from + dir * t) < 0) {
              t += 0.1;
            }
            return t;
          }

          final widths = <double>[];
          var worst = 0.0;
          for (var s = 0.0; s <= 6; s += 1.5) {
            final c = m.mouth + m.inward * s + up * (m.arch * 0.9);
            final l = reach(c, -side), r = reach(c, side);
            widths.add(l + r);
            worst = math.max(worst, (l - r).abs());
          }
          if (worst > 0.4) asym++;
          final lo = widths.reduce(math.min), hi = widths.reduce(math.max);
          if (hi - lo > 0.4) varied++;
        }
      }
      expect(asym / n, greaterThan(0.7), reason: 'simetría de caño');
      expect(varied / n, greaterThan(0.7), reason: 'ancho constante');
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
      }
      // Casi todos llegan a su hondura (en tierra baja, menos).
      expect(deep / ravines.length, greaterThan(0.6));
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

/// El ancho mayor del hueco en [p] (u): la cuerda horizontal más larga de
/// 8 rumbos.
double _widest(Vector3 p, double Function(Vector3) dens) {
  final up = p.normalized();
  final e = up.cross(Vector3(0, 0, 1))..normalize();
  final n = up.cross(e)..normalize();
  var best = 0.0;
  for (var k = 0; k < 8; k++) {
    final a = k * math.pi / 8;
    final dir = e * math.cos(a) + n * math.sin(a);
    var chord = 0.0;
    for (final s in const [1.0, -1.0]) {
      var t = 0.0;
      while (t < 40 && dens(p + dir * (s * t)) < 0) {
        t += 0.5;
      }
      chord += t;
    }
    best = math.max(best, chord);
  }
  return best;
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
