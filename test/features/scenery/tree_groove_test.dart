import 'dart:math' as math;

import 'package:alas_del_reino/features/resources/domain/tree_chop.dart';
import 'package:alas_del_reino/features/scenery/data/mesh_arrays.dart';
import 'package:alas_del_reino/features/scenery/data/plant_generator.dart';
import 'package:alas_del_reino/features/scenery/data/tree_cut.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

import 'tree_cut_probe.dart';

/// La grieta tallada donde entró el filo (`golpes_reales.md` §2), en las 5
/// especies que se talan.
void main() {
  Vector3 dir(double a) => Vector3(math.cos(a), 0, math.sin(a));

  /// La franja que se talla de un árbol, como en el juego.
  ({TreeTrunk trunk, double r}) treeOf(PlantKind k, int seed, double scale,
      [int variant = 0]) {
    final p = buildPlant(k, seed, variant);
    final r = p.trunkRadius * scale;
    final m = TreeCutter.uprightTree(p.lod0,
        Matrix3.rotationY(seed * 0.37)..scale(scale), Matrix3.identity());
    return (
      trunk: TreeTrunk(TreeCutter.split(m, 0.05, r, top: 0.5).band),
      r: r
    );
  }

  List<TreeNotch> notchesOf(TreeTrunk t, double r, TreeHits h, int need) => [
        for (final b in h.bites(need, 0.2))
          t.bite(b.height, r, dir(b.angle), b.depth)!,
      ];

  double deg(double a) => ChopAround.wrap(a).abs() * 180 / math.pi;
  double around(Vector3 p, Vector3 c) => math.atan2(p.z - c.z, p.x - c.x);

  for (final k in PlantKind.values.where((k) => k.isTree)) {
    group(k.name, () {
      test('la grieta queda en el ángulo y la altura del contacto', () {
        final mouth = <double>[];
        var roots = 0, through = 0;
        for (var seed = 1; seed < 7; seed++) {
          for (final scale in [0.6, 1.3]) {
            final (:trunk, :r) = treeOf(k, seed, scale);
            final whole = trunk.carve(const []);
            for (var a = 0; a < 16; a++) {
              final angle = a * 0.41, y = 0.06 + 0.43 * (a * 7 % 16) / 15;
              final contact = dir(angle) * r + Vector3(0, y, 0);
              final n =
                  trunk.bite(y, r, dir(angle), ChopAround.depthOf(1 / 6))!;
              final c = trunk.centerAt(y, r)!;
              if ((n.entry - c).length > 1.3 * r) roots++;
              final cut = trunk.carve([n]);
              // Por la línea del golpe, la corteza que había ya no está:
              // se ve madera más adentro.
              final v = (n.entry - c).normalized();
              final o = c + v * (r * 9);
              // Un pelo arriba de la arista del fondo, para no caer justo en
              // ella.
              final up = Vector3(0, r * 0.01, 0);
              final t0 = firstHit(whole, o + up, -v)!.t;
              final t1 = firstHit(cut, o + up, -v)!.t;
              expect(t1 - t0, greaterThan(n.depth * 0.5));
              // Entró por el ángulo y a la altura del contacto.
              expect(deg(around(o - v * t0, c) - around(contact, c)),
                  lessThan(5));
              expect((n.apex.y - y).abs(), lessThan(0.02));
              // Y lo más hondo de la madera tallada está a esa altura,
              // medido en la malla.
              bool wood(int t) =>
                  (cut.colors[cut.indices[t * 3] * 4 + 3] -
                          SurfaceMark.cutWood)
                      .abs() <
                  1e-4;
              // Se mira por el eje de la mordida (se abre de frente a la
              // corteza, no siempre al centro). Si el filo cruzó la raíz
              // entera, el fondo queda en el aire entre ella y el tronco:
              // no hay arista que medir.
              final q = n.entry + n.side * (r * 8);
              ({double t, bool front})? woodAt(double dy) {
                final p = q + Vector3(0, dy, 0);
                final h = firstHit(cut, p, -n.side, where: wood);
                return h == null || h.t > firstHit(cut, p, -n.side)!.t + 1e-6
                    ? null
                    : h;
              }

              if (woodAt(3e-4) == null) {
                through++;
              } else {
                var deep = -1.0, at = 0.0;
                for (var i = -20; i <= 20; i++) {
                  final dy = i * 0.005 + 0.0003;
                  final h = woodAt(dy);
                  if (h != null && h.t > deep) {
                    deep = h.t;
                    at = dy;
                  }
                }
                expect(at.abs(), lessThan(0.02), reason: 'semilla $seed a $a');
              }
              final m = mouthAt(whole, cut, n.entry, v, r)!;
              mouth.add(deg(around((m.a + m.b) * 0.5, c) - around(contact, c)));
            }
          }
        }
        mouth.sort();
        // ignore: avoid_print
        print('${k.name}: medio de la boca a '
            '${mouth[mouth.length ~/ 2].toStringAsFixed(1)}° del contacto '
            '(p95 ${mouth[mouth.length * 95 ~/ 100].toStringAsFixed(1)}°), '
            '$roots de ${mouth.length} en una raíz, $through la cruzan');
        // El medio de la boca a la vista (la corteza de al lado no es
        // pareja): la mayoría a menos de 5°.
        expect(mouth[mouth.length ~/ 2], lessThan(5));
        expect(through, lessThan(mouth.length ~/ 5));
        if (k != PlantKind.pine) expect(roots, greaterThan(0));
      });

      test('dos grietas opuestas y dos alturas: quedan todas', () {
        final (:trunk, :r) = treeOf(k, 3, 1.0);
        final whole = trunk.carve(const []);
        final h = TreeHits()
          ..hit(0.5, 1, 0, height: 0.12)
          ..hit(0.5 + math.pi, 1, 1, height: 0.12)
          ..hit(0.5, 1, 2, height: 0.42);
        final ns = notchesOf(trunk, r, h, 6);
        expect(ns, hasLength(3));
        final cut = trunk.carve(ns);
        for (final n in ns) {
          final v = Vector3(n.entry.x, 0, n.entry.z) -
              (trunk.centerAt(n.entry.y, r)!..y = 0);
          v.normalize();
          final o = n.entry + v * (r * 6) + Vector3(0, r * 0.01, 0);
          expect(firstHit(cut, o, -v)!.t - firstHit(whole, o, -v)!.t,
              greaterThan(n.depth * 0.5));
        }
      });

      test('sin huecos ni astillas flotando', () {
        var rays = 0, bad = 0;
        var loose = 0;
        for (var seed = 1; seed < 7; seed++) {
          final (:trunk, :r) = treeOf(k, seed, seed.isEven ? 0.6 : 1.3);
          final whole = trunk.carve(const []);
          for (var c = 0; c < 4; c++) {
            final rng = math.Random(c);
            final h = TreeHits();
            for (var i = 0; i < 7; i++) {
              h.hit(c == 0 ? 0.1 * i : i * 2.4 + c, 1, 0,
                  height: c < 2 ? 0.15 : 0.06 + 0.4 * rng.nextDouble());
            }
            final ns = notchesOf(trunk, r, h, 8);
            final cut = trunk.carve(ns);
            for (final n in ns) {
              final l =
                  leaks(whole, cut, n.apex, n.side, r, count: 60, seed: c);
              rays += l.rays;
              bad += l.leaks;
            }
            if (floating(cut, r, 0.1) > 0) {
              loose = math.max(loose, floating(cut, r, 0.04));
            }
          }
        }
        // ignore: avoid_print
        print('${k.name}: $bad de $rays rayos por un hueco; lo suelto más '
            'grande, $loose cubitos de 0,04 radios');
        expect(rays, greaterThan(5000));
        expect(bad, lessThanOrEqualTo(rays ~/ 5000));
        // Un pedacito de menos de 0,1 radios de lado (1–2 cm).
        expect(loose, lessThanOrEqualTo(15));
      });

      test('tallar cuesta ≤ 2 ms por golpe', () {
        final (:trunk, :r) = treeOf(k, 3, 1.0);
        final med = <int>[], best = <int>[];
        // Dando la vuelta (lo más caro), de 1 a 7 golpes: con el 8.º cae.
        for (var hits = 1; hits <= 7; hits++) {
          final h = TreeHits();
          for (var i = 0; i < hits; i++) {
            h.hit(i * 2.4, 1, 0, height: 0.2 + 0.03 * (i % 3 - 1));
          }
          final us = <int>[];
          for (var i = 0; i < 300; i++) {
            final w = Stopwatch()..start();
            trunk.carve(notchesOf(trunk, r, h, 8));
            us.add(w.elapsedMicroseconds);
          }
          us.sort();
          med.add(us[us.length ~/ 2]);
          best.add(us.first);
        }
        // ignore: avoid_print
        print('${k.name}: µs por golpe (1 a 7), mediana $med, mejor $best');
        // El mejor de 300: con la PC ocupada la mediana sube 1,7 veces.
        expect(best.reduce(math.max), lessThanOrEqualTo(2000));
      });
    });
  }
}
