import 'package:alas_del_reino/features/building/data/obra_probe.dart';
import 'package:alas_del_reino/features/building/data/piece_meshes.dart';
import 'package:alas_del_reino/features/building/data/piece_records.dart';
import 'package:alas_del_reino/features/building/data/wall_hole_meshes.dart';
import 'package:alas_del_reino/features/building/domain/base_grid.dart';
import 'package:alas_del_reino/features/building/domain/build_authority.dart';
import 'package:alas_del_reino/features/building/domain/build_state.dart';
import 'package:alas_del_reino/features/building/domain/pieces.dart';
import 'package:alas_del_reino/features/building/domain/wall_holes.dart';
import 'package:alas_del_reino/features/scenery/domain/scenery_obstacles.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// Paredes editables (`construccion_v3.md` §5).
void main() {
  int cells(List<(int, int)> rc) =>
      rc.fold(0, (m, c) => m | WallHoles.bit(c.$1, c.$2));

  // Una puerta: las columnas 1 y 2, filas 0 a 2.
  final door = cells([(0, 1), (0, 2), (1, 1), (1, 2), (2, 1), (2, 2)]);
  // Una ventana: el cuadro (2, 1) y (2, 2).
  final window = cells([(2, 1), (2, 2)]);

  group('la regla', () {
    test('una puerta y una ventana valen', () {
      expect(WallHoles.why(Pieces.paredPiedra, door), isNull);
      expect(WallHoles.why(Pieces.pared, window), isNull);
      expect(WallHoles.why(Pieces.paredLadrillo, door | window), isNull);
    });

    test('una fila o una columna entera abierta: «Así se cae la pared»', () {
      final row = cells([(1, 0), (1, 1), (1, 2), (1, 3)]);
      final col = cells([(0, 3), (1, 3), (2, 3), (3, 3)]);
      expect(WallHoles.why(Pieces.paredPiedra, row), 'Así se cae la pared');
      expect(WallHoles.why(Pieces.paredPiedra, col), 'Así se cae la pared');
    });

    test('un pedazo suelto tampoco', () {
      // El cuadro (2, 1) queda rodeado de huecos.
      final island = cells([(2, 0), (2, 2), (1, 1), (3, 1)]);
      expect(WallHoles.why(Pieces.paredPiedra, island), 'Así se cae la pared');
    });

    test('la media pared tiene 2 filas', () {
      expect(WallHoles.rowsOf(Pieces.mediaPared), 2);
      expect(WallHoles.rowsOf(Pieces.paredSillar), 4);
      expect(WallHoles.why(Pieces.mediaPared, cells([(1, 1)])), isNull);
      expect(WallHoles.why(Pieces.mediaPared, cells([(2, 1)])), isNotNull);
    });

    test('solo las paredes se abren', () {
      expect(WallHoles.why(Pieces.suelo, cells([(0, 0)])), isNotNull);
      expect(WallHoles.canHole(Pieces.paredAdobe), isTrue);
    });

    test('el cuadro de un punto de la pared', () {
      expect(WallHoles.cellAt(Pieces.pared, -0.19, 0.01), (0, 0));
      expect(WallHoles.cellAt(Pieces.pared, 0.19, 0.41), (3, 3));
      expect(WallHoles.cellAt(Pieces.pared, 0.05, 0.2), (1, 2));
      expect(WallHoles.cellAt(Pieces.pared, 0.25, 0.2), isNull);
    });

    test('abrir es gratis; cerrar, un cuarto del material; vidrio, 1', () {
      expect(WallHoles.cost(Pieces.paredPiedra, 0, door), isEmpty);
      expect(WallHoles.cost(Pieces.paredPiedra, door, 0), {'piedra': 6});
      expect(WallHoles.cost(Pieces.pared, window, 0), {'madera': 2});
      final glass = window | (WallHoles.bit(2, 1) << 16);
      expect(WallHoles.cost(Pieces.pared, window, glass), {'vidrio': 1});
      expect(WallHoles.glass(glass), WallHoles.bit(2, 1));
    });
  });

  test('los huecos de la prueba v3_ventanas valen y caen en sus paredes', () {
    final types = {for (final p in ObraProbe.holedWalls.pieces) p.type};
    for (final e in ObraProbe.holeMasks.entries) {
      expect(WallHoles.why(e.key, e.value), isNull, reason: e.key);
      expect(types, contains(e.key));
    }
  });

  test('la máscara se guarda como m y vuelve', () {
    final p = PieceRecord(id: 3, base: 1, type: Pieces.pared, x: 0.35, z: 0,
        h: 0, yaw: 0, author: 'a', born: 0, mask: window);
    expect(p.toJson()['m'], window);
    expect(PieceRecord.fromJson(p.toJson())!.mask, window);
    final plain = p.withMask(0);
    expect(plain.toJson().containsKey('m'), isFalse);
    expect(PieceRecord.fromJson(plain.toJson())!.mask, 0);
  });

  test('el anfitrión valida el pedido hueco y el cambio huecos lo aplica', () {
    final host = BuildState();
    final authority = BuildAuthority(host, campfireAt: (_) => null);
    final at = Vector3(4000, 11000, 5000).normalized() * 12500.0;
    var out = authority.handle({
      'k': 'construir',
      'fb': {'c': buildVecJson(at), 'u': buildVecJson(at.normalized())},
      'o': Pieces.paredPiedra,
      'x': 0.35,
      'z': 0.0,
      'h': 0.0,
      'g': 0.0,
      'inv': Pieces.of(Pieces.paredPiedra)!.cost,
      'cofres': const <String, Object>{},
      'j': '1',
    }, 100);
    for (final c in out) {
      host.apply(c, me: '1');
    }
    final wall = host.pieces.values.single;
    Map<String, Object?> ask(int m) => {
          'k': 'hueco',
          'p': wall.id,
          'm': m,
          'inv': WallHoles.cost(wall.type, host.pieces[wall.id]!.mask, m),
          'cofres': const <String, Object>{},
          'j': '1',
        };
    // Una fila entera: no.
    expect(authority.handle(ask(cells([(1, 0), (1, 1), (1, 2), (1, 3)])), 101),
        isEmpty);
    out = authority.handle(ask(door), 101);
    expect(out.single['k'], 'huecos');
    final fx = host.apply(out.single, me: '1');
    expect(host.pieces[wall.id]!.mask, door);
    expect(fx.spent, isEmpty);
    // Cerrar la puerta cuesta piedra.
    out = authority.handle(ask(0), 102);
    final fx2 = host.apply(out.single, me: '1');
    expect(host.pieces[wall.id]!.mask, 0);
    expect(fx2.spent, {'piedra': 6});
  });

  group('la malla', () {
    for (final type in WallHoles.holeable) {
      test('$type: sin nada dentro del hueco, salvo el marco', () {
        final rows = WallHoles.rowsOf(type);
        final mask = rows == 4 ? door | window : cells([(1, 1), (1, 2)]);
        final m = WallHoleMeshes.model(type, mask);
        final whole = PieceMeshes.model(type);
        expect(m.triangleCount, greaterThan(0));
        const half = BaseRules.modelCell / 2;
        const cw = WallHoles.cellW, ch = WallHoles.cellH;
        // El centro de cada cuadro abierto, con 0,02 de margen para el
        // marco: ningún triángulo lo cruza.
        for (var r = 0; r < rows; r++) {
          for (var c = 0; c < WallHoles.cols; c++) {
            if (mask & WallHoles.bit(r, c) == 0) continue;
            final x0 = -half + c * cw + 0.02, x1 = -half + (c + 1) * cw - 0.02;
            final y0 = r * ch + 0.025, y1 = (r + 1) * ch - 0.025;
            for (var t = 0; t < m.indices.length; t += 3) {
              final ps = [for (var k = 0; k < 3; k++) m.position(m.indices[t + k])];
              final cx = (ps[0].x + ps[1].x + ps[2].x) / 3;
              final cy = (ps[0].y + ps[1].y + ps[2].y) / 3;
              final inside = cx > x0 && cx < x1 && cy > y0 && cy < y1;
              expect(inside, isFalse,
                  reason: '$type: triángulo en el hueco ($r, $c)');
            }
          }
        }
        // No crece sin medida (el marco suma pocas cajas).
        expect(m.triangleCount, lessThan(whole.triangleCount * 4 + 400));
      });
    }

    test('el vidrio tapa el hueco con un panel', () {
      final glass = window | (window << 16);
      final a = WallHoleMeshes.model(Pieces.pared, window);
      final b = WallHoleMeshes.model(Pieces.pared, glass);
      expect(b.triangleCount, a.triangleCount + 2 * 12);
    });

    test('armar una variante tarda ≤ 2 ms', () {
      final masks = [door, window, door | window, cells([(3, 0)]),
          cells([(1, 1)]), cells([(0, 0), (1, 0)])];
      for (final m in masks) {
        WallHoleMeshes.build(Pieces.paredLadrillo, m); // calentar
      }
      final sw = Stopwatch()..start();
      var n = 0;
      for (final type in WallHoles.holeable) {
        for (final m in masks) {
          if (WallHoles.why(type, m) != null) continue;
          WallHoleMeshes.build(type, m);
          n++;
        }
      }
      final ms = sw.elapsedMicroseconds / 1000 / n;
      // ignore: avoid_print
      print('variante de pared con huecos: ${ms.toStringAsFixed(2)} ms');
      expect(ms, lessThan(2.0));
    });
  });

  test('por el hueco de la puerta se pasa: no hay cápsula ahí', () {
    final b = BuildBase(1, Vector3(0, 12500, 0), Vector3(0, 1, 0), 'x');
    final wall = PieceRecord(id: 1, base: 1, type: Pieces.paredPiedra,
        x: 0.35, z: 0, h: 0, yaw: 0, author: '', born: 0);
    List<Vector2> centers(PieceRecord p) {
      final r = PieceRecords.solids(b, [p]);
      return [
        for (var i = 0; i < r.length; i += Obstacle.stride)
          () {
            final l = b.frame.toLocal(Vector3(r[i], r[i + 1], r[i + 2]));
            return Vector2(l.x, l.h);
          }(),
      ];
    }

    final s = Pieces.of(Pieces.paredPiedra)!.scale;
    // Entera: algo choca al medio, abajo.
    bool blocksDoor(List<Vector2> cs, double half) => cs.any((c) =>
        (c.x - 0.35).abs() < half && c.y < 2 * WallHoles.cellH * s);
    expect(blocksDoor(centers(wall), 0.1), isTrue);
    final holed = centers(wall.withMask(door));
    // Con la puerta: las de abajo quedan a los costados (afuera de las
    // columnas 1 y 2) y arriba sigue el dintel.
    for (final c in holed) {
      if (c.y > 3 * WallHoles.cellH * s) continue;
      expect((c.x - 0.35).abs(), greaterThan(0.12 * s),
          reason: 'cápsula en el hueco: $c');
    }
    expect(holed.any((c) => c.y > 3 * WallHoles.cellH * s), isTrue);
  });
}
