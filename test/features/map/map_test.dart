import 'dart:math' as math;

import 'package:alas_del_reino/features/map/data/map_painter.dart';
import 'package:alas_del_reino/features/map/data/map_raster.dart';
import 'package:alas_del_reino/features/map/domain/map_grid.dart';
import 'package:alas_del_reino/features/map/domain/map_marks.dart';
import 'package:alas_del_reino/features/map/domain/map_projection.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

void main() {
  const r = 12500.0;

  group('grilla (mapa_y_marcas.md §3.1)', () {
    test('ida y vuelta dirección → celda → centro, a menos de ½ celda', () {
      final rnd = math.Random(3);
      for (var k = 0; k < 2000; k++) {
        final d = Vector3(rnd.nextDouble() * 2 - 1, rnd.nextDouble() * 2 - 1,
            rnd.nextDouble() * 2 - 1);
        if (d.length2 < 1e-6) continue;
        d.normalize();
        final c = MapGrid.cellOf(d);
        final back = MapGrid.centerOf(c);
        final ang = math.acos(back.dot(d).clamp(-1.0, 1.0));
        // Una celda es ≤ (π/2)/512 rad por lado: media diagonal ≤ 0,71.
        expect(ang * r, lessThan(0.75 * math.pi / 2 / MapGrid.n * r),
            reason: '$d → $c');
        expect(MapGrid.cellOf(back), c);
      }
    });

    test('las seis caras se tocan sin huecos en las aristas', () {
      // Un arco que cruza la arista entre +X y +Z: celdas vecinas cerca.
      MapCell? last;
      for (var t = 0.0; t <= 1.0; t += 0.0005) {
        final d = Vector3(math.cos(t * math.pi / 2), 0.1,
            math.sin(t * math.pi / 2))
          ..normalize();
        final c = MapGrid.cellOf(d);
        final p = MapGrid.centerOf(c);
        expect(p.dot(d), greaterThan(math.cos(1.5 * math.pi / 2 / MapGrid.n)));
        last = c;
      }
      expect(last!.face, 4);
    });
  });

  group('revelar (§3.2)', () {
    test('el radio crece con la altura hasta el tope', () {
      expect(Reveal.radius(0), Reveal.ground);
      expect(Reveal.radius(100), Reveal.ground + 120);
      expect(Reveal.radius(5000), Reveal.max);
      expect(Reveal.radius(-30), Reveal.ground);
    });

    test('revela el disco y nada fuera, también sobre una arista', () {
      for (final center in [
        Vector3(0.3, 0.2, 1)..normalize(),
        Vector3(1, 1, 0.999)..normalize(), // esquina del cubo
      ]) {
        final g = MapGrid();
        final cells = g.revealDisc(center, 600, r);
        expect(cells, isNotEmpty);
        // Las celdas nuevas no se repiten y ya quedan marcadas.
        expect(cells.toSet().length, cells.length);
        for (final c in cells) {
          expect(g.explored(c), isTrue);
          final ang = math.acos(MapGrid.centerOf(c).dot(center).clamp(-1, 1));
          // El centro de cada celda está dentro del disco (más ½ celda).
          expect(ang * r, lessThan(600 + 40));
        }
        // Un punto bien adentro está revelado; uno fuera, no.
        expect(g.explored(MapGrid.cellOf(center)), isTrue);
        final t = Vector3(0, 1, 0).cross(center)..normalize();
        final far = (center * math.cos(900 / r) + t * math.sin(900 / r));
        expect(g.explored(MapGrid.cellOf(far)), isFalse);
        final near = (center * math.cos(500 / r) + t * math.sin(500 / r));
        expect(g.explored(MapGrid.cellOf(near)), isTrue);
        // Revelar otra vez no da celdas nuevas.
        expect(g.revealDisc(center, 600, r), isEmpty);
      }
    });

    test('el área revelada es la del disco (±15 %)', () {
      final g = MapGrid();
      final c = Vector3(0.2, 0.9, 0.1)..normalize();
      g.revealDisc(c, 1000, r);
      // Área media de una celda: 4πr² / (6·512²).
      final cell = 4 * math.pi * r * r / (6 * MapGrid.n * MapGrid.n);
      final area = g.exploredCount * cell;
      expect(area / (math.pi * 1000 * 1000), closeTo(1, 0.15));
    });
  });

  group('guardado (§7)', () {
    test('ida y vuelta; los trozos vacíos no se guardan', () {
      final g = MapGrid();
      g.revealDisc(Vector3(1, 0.2, 0.1)..normalize(), 300, r);
      // Un trozo tocado sin celdas (setColor no crea nada).
      final json = g.toJson();
      expect(json, isNotEmpty);
      final h = MapGrid();
      final cells = h.load(json);
      expect(cells.length, g.exploredCount);
      expect(h.exploredCount, g.exploredCount);
      for (final c in cells) {
        expect(g.explored(c), isTrue);
      }
      expect(MapGrid().toJson(), isEmpty);
    });

    test('un guardado roto no rompe nada', () {
      final g = MapGrid();
      expect(g.load({'x': 'y', '9:0:0': 'AAAA', '0:0:0': 3}), isEmpty);
      expect(g.load(null), isEmpty);
    });

    test('empaquetar celdas', () {
      for (final c in [
        (face: 0, i: 0, j: 0),
        (face: 5, i: 511, j: 511),
        (face: 3, i: 17, j: 400),
      ]) {
        expect(unpackCell(packCell(c)), c);
      }
    });
  });

  group('marcas (§5)', () {
    test('poner, quitar, haz y tope', () {
      final m = MapMarks();
      final a = m.add(Vector3(0, 0, 1), MarkIcon.gema, beam: true)!;
      expect(a.beam, isTrue);
      expect(m.toggleBeam(a.id), isTrue);
      expect(a.beam, isFalse);
      for (var k = 1; k < MapMarks.limit; k++) {
        expect(m.add(Vector3(k.toDouble(), 1, 0), MarkIcon.hoja), isNotNull);
      }
      expect(m.full, isTrue);
      expect(m.add(Vector3(0, 1, 0), MarkIcon.ojo), isNull);
      expect(m.remove(a.id), isTrue);
      expect(m.remove(a.id), isFalse);
      expect(m.full, isFalse);
    });

    test('la más cercana dentro de un ángulo', () {
      final m = MapMarks();
      final a = m.add(Vector3(0, 0, 1), MarkIcon.casa)!;
      m.add(Vector3(0, 1, 0), MarkIcon.casa);
      expect(m.nearest(Vector3(0.01, 0, 1), 0.05)?.id, a.id);
      expect(m.nearest(Vector3(1, 0, 1), 0.05), isNull);
    });

    test('la que se apunta desde el ojo', () {
      final m = MapMarks();
      final a = m.add(Vector3(0, 0, 1), MarkIcon.casa)!;
      final eye = Vector3(0, 0, r + 50) + Vector3(0, 1, 0) * 500;
      final at = Vector3(0, 0, r) - eye;
      expect(m.aimed(eye, at, 0.02, (_) => r)?.id, a.id);
      expect(m.aimed(eye, -at, 0.02, (_) => r), isNull);
    });

    test('ida y vuelta en JSON', () {
      final m = MapMarks()
        ..add(Vector3(0, 0, 1), MarkIcon.gema, beam: true)
        ..add(Vector3(0, 1, 0), MarkIcon.bandera);
      final n = MapMarks()..load(m.toJson());
      expect(n.length, 2);
      expect(n.all.first.icon, MarkIcon.gema);
      expect(n.all.first.beam, isTrue);
      expect(n.all.last.beam, isFalse);
      // El id siguiente no choca.
      final c = n.add(Vector3(1, 0, 0), MarkIcon.ojo)!;
      expect(n.all.where((x) => x.id == c.id).length, 1);
      n.load('basura');
      expect(n.length, 0);
    });
  });

  group('proyección del mapa grande (§4)', () {
    test('ida y vuelta, norte arriba y distancias reales', () {
      final center = Vector3(0.4, 0.3, 0.8)..normalize();
      final p = MapProjection(center, r);
      for (final (x, y) in [(0.0, 0.0), (300.0, -200.0), (-4000.0, 6000.0)]) {
        final d = p.toSphere(x, y);
        final q = p.toPlane(d);
        expect(q.x, closeTo(x, 0.05));
        expect(q.y, closeTo(y, 0.05));
        final ang = math.acos(d.dot(center).clamp(-1, 1));
        expect(ang * r, closeTo(math.sqrt(x * x + y * y), 0.05));
      }
      // Un punto un poco más al norte (+Y del planeta) sale arriba.
      final north = (center + Vector3(0, 0.01, 0))..normalize();
      final q = p.toPlane(north);
      expect(q.y, greaterThan(0));
      expect(q.x.abs(), lessThan(q.y * 0.01));
    });

    test('derecha = arriba × adelante, como el radar', () {
      final p = MapProjection(Vector3(0, 0, 1), r, heading: Vector3(0, 1, 0));
      // Arriba (0,0,1) × adelante (0,1,0) = (−1,0,0).
      expect(p.east.x, closeTo(-1, 1e-9));
      final q = p.toPlane(Vector3(-0.01, 0, 1)..normalize());
      expect(q.x, greaterThan(0));
    });

    test('en el polo no se rompe', () {
      final p = MapProjection(Vector3(0, 1, 0), r);
      expect(p.north.length, closeTo(1, 1e-9));
      final d = p.toSphere(100, 50);
      final q = p.toPlane(d);
      expect(q.x, closeTo(100, 0.05));
    });
  });

  group('dibujo (§3.4, §8)', () {
    test('lo cartografiado en color, lo demás papel, borde suave', () {
      final g = MapGrid();
      final c = Vector3(0.2, 0.9, 0.1)..normalize();
      for (final cell in g.revealDisc(c, 300, r)) {
        g.setColor(cell, 0xFF208040);
      }
      final p = MapProjection(c, r);
      final sw = Stopwatch()..start();
      final px = MapRaster.render(g, p, 128, 600);
      final mini = sw.elapsedMicroseconds;
      int at(int x, int y, int ch) => px[(y * 128 + x) * 4 + ch];
      // El centro, verde; la esquina (fuera del disco), papel.
      expect(at(64, 64, 1), greaterThan(at(64, 64, 0) + 40));
      expect(at(2, 2, 0), MapColors.paper.r);
      expect(at(2, 2, 2), MapColors.paper.b);
      // Junto al borde del disco (300 u = 32 px), un tono intermedio.
      final edge = at(64 + 30, 64, 0);
      expect(edge, lessThan(MapColors.paper.r));
      expect(edge, greaterThan(0x20));
      sw.reset();
      MapRaster.render(g, p, 512, 4000);
      // ignore: avoid_print
      print('minimapa 128²: ${mini / 1000} ms; mapa 512²: '
          '${sw.elapsedMicroseconds / 1000} ms (isolate)');
    });
  });
}
