import 'package:alas_del_reino/features/building/data/piece_meshes.dart';
import 'package:alas_del_reino/features/building/data/piece_records.dart';
import 'package:alas_del_reino/features/building/domain/base_grid.dart';
import 'package:alas_del_reino/features/building/domain/blueprints.dart';
import 'package:alas_del_reino/features/building/domain/build_grid.dart';
import 'package:alas_del_reino/features/building/domain/build_state.dart';
import 'package:alas_del_reino/features/building/domain/pieces.dart';
import 'package:alas_del_reino/features/building/domain/walk_surfaces.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// Escala de la obra para el viajero de 0,49 u (`construccion.md` §3.1).
void main() {
  const traveler = 0.49;
  const c = BaseRules.cell, l = BuildGrid.level;

  group('Escala ×1,75 (§3.1)', () {
    test('celda, nivel y piezas del tamaño del viajero', () {
      expect(c, closeTo(0.4 * BaseRules.scale, 1e-9));
      expect(l, closeTo(0.42 * BaseRules.scale, 1e-9));
      // Una pared es 1,5× el viajero.
      expect(Pieces.of(Pieces.pared)!.height, greaterThan(1.4 * traveler));
      // La malla de la pared llega al nivel y ocupa la celda.
      final m = PieceMeshes.build(Pieces.pared);
      var top = 0.0, wide = 0.0;
      for (var i = 0; i < m.vertexCount; i++) {
        final p = m.position(i);
        if (p.y > top) top = p.y;
        if (p.x.abs() > wide) wide = p.x.abs();
      }
      expect(top, closeTo(l, 0.02));
      // Llega al borde de la celda (los postes asoman un poco).
      expect(wide, inInclusiveRange(c / 2 - 0.01, c / 2 + 0.1 * BaseRules.scale));
    });

    test('por las puertas pasa el viajero (sus postes, afuera del hueco)',
        () {
      for (final door in [Pieces.puerta, Pieces.puertaRedonda]) {
        final b = BuildBase(1, Vector3(0, 12500, 0), Vector3(0, 1, 0), '');
        final rec = PieceRecord(
            id: 1,
            base: 1,
            type: door,
            x: 0,
            z: 0,
            h: 0,
            yaw: 0,
            author: '',
            born: 0);
        // Abierta (cerrada, la hoja tapa el hueco, §7.3).
        final s = PieceRecords.solids(b, [rec], open: {1});
        // Obstacle: centro (3), eje (3), radio, medio largo, achate.
        var gap = double.infinity;
        for (var k = 0; k + 9 <= s.length; k += 9) {
          final along = (s[k] - b.frame.center.x) * b.frame.east.x +
              (s[k + 1] - b.frame.center.y) * b.frame.east.y +
              (s[k + 2] - b.frame.center.z) * b.frame.east.z;
          // El dintel queda arriba del viajero (más de 0,6 u).
          final up = (s[k] - b.frame.center.x) * b.frame.up.x +
              (s[k + 1] - b.frame.center.y) * b.frame.up.y +
              (s[k + 2] - b.frame.center.z) * b.frame.up.z;
          if (up > 0.6) continue;
          final free = along.abs() - s[k + 6] - s[k + 7];
          if (free < gap) gap = free;
        }
        // Medio hueco libre: más que el radio del cuerpo (0,1).
        expect(gap, greaterThan(0.15), reason: door);
      }
    });

    test('los muebles crecen ×1,5', () {
      final d = Pieces.of(Pieces.cofre)!;
      expect(d.radius, closeTo(d.modelRadius * 1.5, 1e-9));
      expect(Pieces.of(Pieces.pared)!.scale, BaseRules.scale);
    });
  });

  group('Se sube con el paso del viajero (§7)', () {
    WalkPiece wp(String type, {double yaw = 0}) => (
          id: 1,
          x: c / 2,
          z: c / 2,
          h: 0,
          yaw: yaw,
          shape: Pieces.of(type)!.walk,
        );

    test('suelo, camino y escalera sí; medio bloque y bloque no', () {
      expect(WalkSurfaces.topOf(wp(Pieces.suelo), c / 2, c / 2),
          lessThan(WalkSurfaces.stepUp));
      expect(Pieces.of(Pieces.caminoTierra)!.height,
          lessThan(WalkSurfaces.stepUp));
      expect(WalkSurfaces.topOf(wp(Pieces.medioMadera), c / 2, c / 2),
          greaterThan(WalkSurfaces.stepUp));
      // La escalera arranca a ras y sube pareja hasta un nivel.
      final st = wp(Pieces.escalera);
      final low = WalkSurfaces.topOf(st, c / 2, 0.001)!;
      expect(low, lessThan(WalkSurfaces.stepUp));
      var prev = low;
      for (var z = 0.05; z < c; z += 0.05) {
        final t = WalkSurfaces.topOf(st, c / 2, z)!;
        expect(t - prev, lessThan(WalkSurfaces.stepUp));
        prev = t;
      }
      expect(prev, closeTo(l, 0.08));
    });

    test('cada escalera de los planos se pisa: la sube un paso', () {
      final surf = WalkSurfaces([
        for (final (i, p) in Blueprints.of('casa_ladrillo')!.pieces.indexed)
          (
            id: i,
            x: p.x,
            z: p.z,
            h: p.h,
            yaw: p.yaw,
            shape: Pieces.of(p.type)!.walk,
          ),
      ]);
      // Escalera en (3, 0), sube al este: del suelo al piso alto.
      final y = 0.5 * c;
      var feet = 0.0;
      for (var x = 3 * c - 0.1; x < 4 * c - 0.02; x += 0.02) {
        final f = surf.floorAt(x, y, feet);
        if (f != null) feet = f;
      }
      expect(feet, closeTo(l, 0.08));
    });
  });

  group('Planos que sirven de casa (§9.1)', () {
    // Celdas del piso 0 que tapa algo (muebles, escaleras, bloques).
    Set<(int, int)> busy(Blueprint b) {
      final out = <(int, int)>{};
      for (final p in b.pieces) {
        final d = Pieces.of(p.type)!;
        if (p.h > 0.06) continue;
        final i = (p.x / c).floor(), j = (p.z / c).floor();
        if (d.snap == Snap.free) {
          // El mueble y su radio.
          for (final (dx, dz) in [(-1, -1), (-1, 1), (1, -1), (1, 1)]) {
            out.add((
              ((p.x + dx * d.radius) / c).floor(),
              ((p.z + dz * d.radius) / c).floor(),
            ));
          }
        } else if (d.snap == Snap.cell &&
            (d.walk == WalkShape.block ||
                d.walk == WalkShape.halfBlock ||
                d.walk == WalkShape.stair)) {
          out.add((i, j));
        }
      }
      return out;
    }

    for (final id in ['hobbit', 'cabana', 'casa_ladrillo']) {
      test('$id: puerta despejada, cofre y lugar para lecho y fogata', () {
        final b = Blueprints.of(id)!;
        final taken = busy(b);
        // Puerta en la orilla, con su celda de adentro libre.
        final doors = b.pieces.where((p) =>
            (p.type == Pieces.puerta || p.type == Pieces.puertaRedonda) &&
            p.h < 0.06);
        expect(doors, isNotEmpty);
        for (final p in doors) {
          final i = (p.x / c).floor(), j = (p.z / c).round();
          final inside = j <= 0 ? (i, 0) : (i, j - 1);
          expect(taken.contains(inside), isFalse, reason: '$id: entrada');
        }
        expect(b.pieces.any((p) => p.type == Pieces.cofre), isTrue);
        // Nada sólido de piso en el nivel 0 que no sea mueble o escalera:
        // el techo queda a un nivel entero.
        var free = 0;
        for (var i = 0; i < b.width; i++) {
          for (var j = 0; j < b.depth; j++) {
            if (!taken.contains((i, j))) free++;
          }
        }
        expect(free, greaterThanOrEqualTo(3), reason: id);
      });
    }

    test('el Hobbit mide 5 × 5 y su domo va encima de las paredes', () {
      final b = Blueprints.of('hobbit')!;
      expect((b.width, b.depth), (5, 5));
      for (final p in b.pieces.where((p) => p.type == Pieces.loma)) {
        expect(Pieces.of(p.type)!.layer, CellLayer.roof);
      }
      for (final p in b.pieces.where((p) => p.type == Pieces.bloqueTierra)) {
        expect(p.h, closeTo(l, 1e-9));
      }
    });

    test('una puerta alta lleva escalón de entrada que sube hacia ella', () {
      final b = Blueprints.of('cabana')!;
      // Afuera del frente (z < 0) el suelo está 0,4 abajo.
      double g(double x, double z) => z < 0 ? -0.4 : 0;
      final s = PlanSeat.seat(b, 0, 0, 0, g);
      expect(s.why, isNull);
      final st = s.pieces.where((p) => p.type == PlanSeat.stoneStep).single;
      expect(st.z, lessThan(0));
      expect(st.h, closeTo((s.level - 1) * l, 1e-9));
      final w = (
        id: 1,
        x: st.x,
        z: st.z,
        h: st.h,
        yaw: st.yaw,
        shape: WalkShape.stair,
      );
      final far = WalkSurfaces.topOf(w, st.x, st.z - c / 2 + 0.01)!;
      final near = WalkSurfaces.topOf(w, st.x, st.z + c / 2 - 0.01)!;
      expect(near, greaterThan(far));
      expect(near, closeTo(s.level * l, 0.05));
      // Al costado (puerta al oeste) también sube hacia la casa.
      final turned = PlanSeat.seat(b, 1, 0, 0, (x, z) => x > 1.4 ? -0.4 : 0);
      for (final p
          in turned.pieces.where((p) => p.type == PlanSeat.stoneStep)) {
        final w2 = (
          id: 2,
          x: p.x,
          z: p.z,
          h: p.h,
          yaw: p.yaw,
          shape: WalkShape.stair,
        );
        final a = WalkSurfaces.topOf(w2, p.x - c / 2 + 0.01, p.z)!;
        final z = WalkSurfaces.topOf(w2, p.x + c / 2 - 0.01, p.z)!;
        expect(a, greaterThan(z), reason: 'sube hacia −x, la casa');
      }
    });
  });

  group('Migración de guardados (§10)', () {
    Map<String, Object?> old() => {
          'v': 1,
          'seq': 3,
          'next': 10,
          'bases': [
            {
              'b': 1,
              'c': [0.0, 12500.0, 0.0],
              'u': [0.0, 1.0, 0.0],
              'nombre': 'Vieja',
            },
          ],
          'piezas': [
            {
              'i': 2,
              'b': 1,
              'o': Pieces.pared,
              'x': 0.2,
              'z': 0.4,
              'h': 0.42,
              'g': 0.0,
              'j': '1',
              't': 0.0,
            },
          ],
          'deshacer': [
            {
              'e': 3,
              'c': true,
              'p': {
                'i': 2,
                'b': 1,
                'o': Pieces.pared,
                'x': 0.2,
                'z': 0.4,
                'h': 0.42,
                'g': 0.0,
              },
            },
          ],
          'andamios': [
            {
              'i': 4,
              'b': 1,
              'nombre': 'Cabaña',
              'p': {
                '0': [Pieces.suelo, 0.6, 0.2, 0.0, 0.0],
              },
            },
          ],
        };

    test('un guardado viejo crece ×1,75 alrededor del centro de su base',
        () {
      final s = BuildState()..loadJson(old());
      final p = s.pieces[2]!;
      expect(p.x, closeTo(0.35, 1e-9));
      expect(p.z, closeTo(0.7, 1e-9));
      expect(p.h, closeTo(l, 1e-9));
      // La misma celda y el mismo nivel que antes.
      expect(p.slot, BuildGrid.slotOfPlaced(p.def, 0.35, 0.7, 0, l));
      expect(s.undo.single.piece.x, closeTo(0.35, 1e-9));
      expect(s.scaffolds[4]!.pending[0]!.x, closeTo(1.05, 1e-9));
    });

    test('no se aplica dos veces', () {
      final once = BuildState()..loadJson(old());
      final json = once.toJson();
      expect(json['v'], BuildState.formatVersion);
      final twice = BuildState()..loadJson(json);
      expect(twice.pieces[2]!.x, closeTo(0.35, 1e-9));
      expect(BuildState.migrate(json), same(json));
    });

    test('un plano propio sin versión crece; uno nuevo no', () {
      final rows = [
        [Pieces.pared, 0.2, 0.4, 0.42, 0.0],
      ];
      final oldPlan =
          Blueprint.fromJson({'id': 'p', 'nombre': 'P', 'w': 1, 'd': 1, 'p': rows})!;
      expect(oldPlan.pieces.single.x, closeTo(0.35, 1e-9));
      final again = Blueprint.fromJson(oldPlan.toJson())!;
      expect(again.pieces.single.x, closeTo(0.35, 1e-9));
    });
  });
}
