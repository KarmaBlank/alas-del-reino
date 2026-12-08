import 'dart:math' as math;

import 'package:alas_del_reino/features/building/domain/build_grid.dart';
import 'package:alas_del_reino/features/building/domain/build_materials.dart';
import 'package:alas_del_reino/features/building/domain/pieces.dart';
import 'package:alas_del_reino/features/building/domain/walk_surfaces.dart';
import 'package:alas_del_reino/features/digging/domain/dig_materials.dart';
import 'package:alas_del_reino/features/inventory/domain/inventory.dart';
import 'package:alas_del_reino/features/inventory/domain/item_catalog.dart';
import 'package:alas_del_reino/features/inventory/domain/recipes.dart';
import 'package:alas_del_reino/features/planet/domain/biome.dart';
import 'package:flutter_test/flutter_test.dart';

const L = BuildGrid.level, C = BuildGrid.cell;

BuildAim ground(double x, double z, [double h = 0]) =>
    (x: x, h: h, z: z, nx: 0, ny: 1, nz: 0, ground: true);

BuildAim face(double x, double h, double z, double nx, double ny,
        double nz) =>
    (x: x, h: h, z: z, nx: nx, ny: ny, nz: nz, ground: false);

double flat(double x, double z) => 0;

void main() {
  final wall = Pieces.of(Pieces.pared)!;
  final floor = Pieces.of(Pieces.suelo)!;
  final block = Pieces.of(Pieces.bloquePiedra)!;
  final path = Pieces.of(Pieces.caminoTierra)!;

  group('Catálogo v2', () {
    test('ids únicos y las de v1 no cambian de índice', () {
      final ids = Pieces.all.map((p) => p.id).toSet();
      expect(ids.length, Pieces.all.length);
      expect(Pieces.indexOf(Pieces.suelo), 0);
      expect(Pieces.indexOf(Pieces.corral), 16);
      expect(Pieces.all.length, greaterThan(50));
    });

    test('cada pestaña tiene piezas y todo costo es un objeto', () {
      for (final c in PieceCategory.values) {
        expect(Pieces.inCategory(c), isNotEmpty, reason: c.label);
      }
      for (final p in Pieces.all) {
        for (final k in p.cost.keys) {
          expect(Items.of(k), isNotNull, reason: '${p.id}: $k');
        }
      }
    });

    test('forma de pisar y estanqueidad', () {
      expect(floor.walk, WalkShape.slab);
      expect(block.walk, WalkShape.block);
      expect(Pieces.of(Pieces.escalera)!.walk, WalkShape.stair);
      expect(Pieces.of(Pieces.escaleraMano)!.walk, WalkShape.ladder);
      expect(block.watertight, isTrue);
      expect(Pieces.of(Pieces.ventana)!.watertight, isFalse);
      expect(path.isPath, isTrue);
    });
  });

  group('Grilla 3D (§3)', () {
    test('en el terreno: celda del nivel más cercano', () {
      final p = BuildGrid.place(floor, ground(0.1, 0.3, 0.05), 0,
          grid: true, groundAt: flat);
      expect(p.level, 0);
      expect(p.x, closeTo(C / 2, 1e-9));
      expect(p.z, closeTo(C / 2, 1e-9));
      expect(p.slot, 'c:0:0:0:0');
      final high = BuildGrid.place(floor, ground(0.1, 0.3, 0.5), 0,
          grid: true, groundAt: flat);
      expect(high.level, 1);
      expect(high.h, closeTo(L, 1e-9));
    });

    test('mirando la tapa de una pared: la pared de encima', () {
      // Tapa de una pared del nivel 0 en el borde z = 0.
      final p = BuildGrid.place(wall, face(0.2, L, 0.0, 0, 1, 0), 0,
          grid: true, groundAt: flat);
      expect(p.level, 1);
      expect(p.slot, 'e:0:0:0:1');
    });

    test('mirando el canto de un suelo: el suelo vecino', () {
      final p = BuildGrid.place(floor, face(C, 0.01, 0.2, 1, 0, 0), 0,
          grid: true, groundAt: flat);
      expect(p.level, 0);
      expect(p.x, closeTo(1.5 * C, 1e-9));
    });

    test('mirando la tapa de un bloque: el de encima', () {
      final p = BuildGrid.place(block, face(0.2, L, 0.2, 0, 1, 0), 0,
          grid: true, groundAt: flat);
      expect(p.level, 1);
    });

    test('desde abajo de un piso alto: el nivel de abajo', () {
      final p = BuildGrid.place(wall, face(0.2, L, 0.05, 0, -1, 0), 0,
          grid: true, groundAt: flat);
      expect(p.level, 0);
    });

    test('ocupado: prueba un nivel más arriba', () {
      final p = BuildGrid.place(wall, ground(0.2, 0.01), 0,
          grid: true, groundAt: flat);
      final up = BuildGrid.up(wall, p);
      expect(up.level, p.level + 1);
      expect(up.slot, isNot(p.slot));
    });

    test('con grilla, la escalera gira de a 90°', () {
      final stair = Pieces.of(Pieces.escalera)!;
      final p = BuildGrid.place(stair, ground(0.1, 0.1), math.pi / 2 + 0.1,
          grid: true, groundAt: flat);
      expect(p.yaw, closeTo(math.pi / 2, 1e-9));
    });

    test('sin grilla: punto exacto y giro de a 15°', () {
      final p = BuildGrid.place(floor, ground(0.123, 0.456, 0.07), 0.3,
          grid: false, groundAt: flat);
      expect(p.free, isTrue);
      expect(p.slot, isNull);
      expect(p.x, closeTo(0.123, 1e-9));
      expect(p.h, closeTo(0.07, 1e-9));
      expect(p.yaw, closeTo(BuildGrid.freeYawStep, 1e-9));
    });

    test('caminos: pegados al terreno, con grilla o sin ella', () {
      double hill(double x, double z) => 0.1 * x;
      final p = BuildGrid.place(path, ground(2.5 * C - 0.1, 0.1, 0.11), 0,
          grid: true, groundAt: hill);
      expect(p.slot, 'p:2:0');
      expect(p.h, closeTo(0.1 * 2.5 * C, 1e-9));
      final q = BuildGrid.place(path, ground(1.13, 0.1, 0.113), 0,
          grid: false, groundAt: hill);
      expect(q.h, closeTo(0.113, 1e-9));
      expect(q.slot, isNull);
    });

    test('las piezas de v1 (a ras del suelo) quedan en el nivel 0', () {
      expect(BuildGrid.slotOfPlaced(wall, 0.2, 0, 0, 0.13), 'e:0:0:0:0');
      expect(BuildGrid.slotOfPlaced(wall, 0.2, 0, 0, -0.1), 'e:0:0:0:0');
      expect(BuildGrid.slotOfPlaced(wall, 0.2, 0, 0, L), 'e:0:0:0:1');
      expect(BuildGrid.slotOfPlaced(wall, 0.2, 0, 0, 0, free: true), isNull);
    });
  });

  group('Pisar lo construido (§7)', () {
    WalkPiece wp(int id, double x, double z, double h, WalkShape s,
            [double yaw = 0]) =>
        (id: id, x: x, z: z, h: h, yaw: yaw, shape: s);

    test('la más alta bajo los pies + un escalón', () {
      final w = WalkSurfaces([
        wp(1, 0.2, 0.2, 0, WalkShape.slab),
        wp(2, 0.2, 0.2, L, WalkShape.slab),
      ]);
      // Abajo: el suelo de abajo (el de arriba es techo).
      const top = WalkSurfaces.slabTop;
      expect(w.floorAt(0.2, 0.2, top), closeTo(top, 1e-9));
      // Arriba: el piso alto.
      expect(w.floorAt(0.2, 0.2, L + top), closeTo(L + top, 1e-9));
      // Fuera: manda el terreno.
      expect(w.floorAt(1.5, 1.5, 0), isNull);
    });

    test('un bloque se sube solo si es un escalón', () {
      // Desde la escala ×1,75 (§3.1) un medio bloque (0,37) ya no lo es:
      // se sube por escalera; parado arriba, se pisa.
      final w = WalkSurfaces([wp(1, 0.2, 0.2, 0, WalkShape.halfBlock)]);
      expect(w.floorAt(0.2, 0.2, 0.1), isNull);
      expect(w.floorAt(0.2, 0.2, L / 2), closeTo(L / 2, 1e-9));
      final b = WalkSurfaces([wp(1, 0.2, 0.2, 0, WalkShape.block)]);
      expect(b.floorAt(0.2, 0.2, 0.0), isNull);
    });

    test('la escalera sube un nivel a lo largo de su celda', () {
      final w = WalkSurfaces([wp(1, C / 2, C / 2, 0, WalkShape.stair)]);
      var feet = 0.0;
      for (var z = 0.01; z < C; z += 0.02) {
        final f = w.floorAt(C / 2, z, feet);
        expect(f, isNotNull, reason: 'z=$z');
        expect(f! - feet, lessThan(WalkSurfaces.stepUp));
        feet = f;
      }
      expect(feet, closeTo(L, 0.05));
    });

    test('girada 90° sube a lo largo de x', () {
      final w = WalkSurfaces([wp(1, 0.2, 0.2, 0, WalkShape.stair, math.pi / 2)]);
      final a = w.floorAt(0.38, 0.2, 0.5)!;
      final b = w.floorAt(0.02, 0.2, 0.5)!;
      expect(a, lessThan(b));
    });

    test('la escalera de mano sube, baja y sostiene', () {
      // Borde en z = 0, de frente hacia +z.
      final w = WalkSurfaces([wp(1, 0.2, 0, 0, WalkShape.ladder)]);
      final l = w.ladderAt(0.2, 0.08, 0)!;
      expect(l.top, closeTo(L, 1e-9));
      expect(l.fz, closeTo(-1, 1e-9));
      const dt = 1 / 120;
      var feet = 0.0;
      for (var k = 0; k < 120; k++) {
        feet = WalkSurfaces.climb(l, feet, 1, dt);
      }
      expect(feet, closeTo(L + 0.02, 1e-9));
      expect(WalkSurfaces.climb(l, 0.2, 0, dt), 0.2);
      expect(WalkSurfaces.climb(l, 0.2, -1, dt), lessThan(0.2));
      expect(w.ladderAt(0.2, -0.1, 0), isNull, reason: 'por detrás no');
    });
  });

  group('Materiales (§5.1)', () {
    test('la arcilla sale bajo la arena y el barro', () {
      expect(DigRules.natural(Biome.beach, 6), DigMaterial.clay);
      expect(DigRules.natural(Biome.swamp, 4), DigMaterial.clay);
      expect(DigRules.yieldOf(DigMaterial.clay), BuildMaterials.arcilla);
    });

    test('el horno cuece la arcilla en ladrillos', () {
      final r = Recipes.all.firstWhere((r) => r.result == BuildMaterials.ladrillo);
      expect(r.station, Station.kiln);
      final inv = Inventory(size: 10)..add(BuildMaterials.arcilla, 2);
      Crafting.nearStation = null;
      expect(Crafting.canCraft(r, inv, nearCampfire: false), isFalse);
      Crafting.nearStation = (s) => s == Station.kiln;
      expect(Crafting.craft(r, inv, nearCampfire: false), 0);
      expect(inv.count(BuildMaterials.ladrillo), 2);
      Crafting.nearStation = null;
    });

    test('todos los objetos nuevos existen', () {
      for (final i in BuildMaterials.all) {
        expect(Items.of(i.id), isNotNull);
      }
    });
  });
}
