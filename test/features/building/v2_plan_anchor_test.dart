import 'dart:math' as math;

import 'package:alas_del_reino/features/building/data/plan_meshes.dart';
import 'package:alas_del_reino/features/building/domain/base_grid.dart';
import 'package:alas_del_reino/features/building/domain/blueprints.dart';
import 'package:alas_del_reino/features/building/domain/build_grid.dart';
import 'package:alas_del_reino/features/building/domain/pieces.dart';
import 'package:flutter_test/flutter_test.dart';

/// Distancia del punto (px, pz) a la huella [w] × [d] con esquina (ox, oz).
double _gapTo(double px, double pz, double ox, double oz, int w, int d) {
  const c = BaseRules.cell;
  final dx = math.max(0.0, math.max(ox - px, px - (ox + w * c)));
  final dz = math.max(0.0, math.max(oz - pz, pz - (oz + d * c)));
  return math.sqrt(dx * dx + dz * dz);
}

void main() {
  group('Plano anclado delante (construccion.md §9.2)', () {
    test('el borde cercano queda a ~1,5 u y nunca estás dentro', () {
      const c = BaseRules.cell;
      for (final (w, d) in [(5, 5), (4, 2), (2, 4), (3, 3), (1, 1)]) {
        for (var k = 0; k < 16; k++) {
          final a = k * math.pi / 8;
          final fx = math.cos(a), fz = math.sin(a);
          for (final (px, pz) in [(0.0, 0.0), (1.23, -0.4), (-3.3, 2.71)]) {
            final (ox, oz) = PlanAnchor.corner(w, d, px, pz, fx, fz);
            // En la grilla.
            expect((ox / c - (ox / c).round()).abs(), lessThan(1e-9));
            expect((oz / c - (oz / c).round()).abs(), lessThan(1e-9));
            final g = _gapTo(px, pz, ox, oz, w, d);
            expect(g, greaterThan(1.0), reason: '$w×$d a=$a ($px, $pz)');
            expect(g, lessThan(2.3), reason: '$w×$d a=$a ($px, $pz)');
            // Delante: el centro va hacia donde miras.
            final cx = ox + w * c / 2 - px, cz = oz + d * c / 2 - pz;
            expect(cx * fx + cz * fz, greaterThan(1.5));
          }
        }
      }
    });

    test('mirando de frente, el borde cercano a 1,5 u', () {
      final (_, oz) = PlanAnchor.corner(5, 5, 0, 0, 0, 1);
      expect(oz, closeTo(1.4, 1e-9)); // 1,5 encajado a 0,7
      final (cx, cz) = PlanAnchor.center(5, 5, 0, 0, 0, 1);
      expect(cx, 0);
      expect(cz - 5 * BaseRules.cell / 2, closeTo(PlanAnchor.gap, 1e-9));
    });

    test('sin dirección, mira hacia +z', () {
      final (_, cz) = PlanAnchor.center(2, 2, 0, 0, 0, 0);
      expect(cz, greaterThan(PlanAnchor.gap));
    });
  });

  group('Puertas y contorno (construccion.md §9.2)', () {
    test('la puerta del Hobbit da afuera en cada giro', () {
      final bp = Blueprints.of('hobbit')!;
      for (var q = 0; q < 4; q++) {
        final (w, d) = bp.sizeTurned(q);
        final ps = bp.placed(0, 0, 0, q);
        final doors = PlanSeat.doorsOf(ps, w, d, 0, 0, 0);
        expect(doors, hasLength(1), reason: 'giro $q');
        final e = doors.single;
        // La celda de afuera queda fuera de la huella, del lado de n.
        const c = BaseRules.cell;
        final inX = e.cx > 0 && e.cx < w * c, inZ = e.cz > 0 && e.cz < d * c;
        expect(inX && inZ, isFalse);
        expect((e.cx - e.x) * e.nx + (e.cz - e.z) * e.nz, greaterThan(0));
      }
    });

    test('la escalera de entrada sigue igual con doorsOf', () {
      final bp = Blueprints.of('casa_ladrillo')!;
      // Terreno que baja hacia afuera de todas partes: puerta alta.
      double ground(double x, double z) =>
          (x < 0 || z < 0 || x > 2.8 || z > 2.8) ? -0.4 : 0.0;
      for (var q = 0; q < 4; q++) {
        final seat = PlanSeat.seat(bp, q, 0, 0, ground);
        final stairs = seat.pieces.where((p) => p.type == 'escalera');
        expect(stairs, isNotEmpty, reason: 'giro $q');
      }
    });

    test('contorno y flecha: malla no vacía, pegada al suelo', () {
      final bp = Blueprints.of('hobbit')!;
      final (w, d) = bp.sizeTurned(0);
      final doors =
          PlanSeat.doorsOf(bp.placed(0, 0, 0, 0), w, d, 0, 0, 0);
      double ground(double x, double z) => 0.1 * x;
      final m = PlanMeshes.outline(w, d, 0, 0, doors, ground);
      expect(m.vertexCount, greaterThan(40));
      expect(m.indices.length % 3, 0);
      for (var k = 0; k < m.vertexCount; k++) {
        final x = m.positions[k * 3], y = m.positions[k * 3 + 1];
        final z = m.positions[k * 3 + 2];
        // Sobre el suelo y a menos de un palmo (la flecha toma el más alto
        // de sus puntos).
        expect(y, greaterThanOrEqualTo(ground(x, z) - 0.2));
        expect(y, lessThan(ground(x, z) + 0.3));
        expect(z.isFinite, isTrue);
      }
      // Sin puertas: solo la cinta.
      final bare = PlanMeshes.outline(w, d, 0, 0, const [], ground);
      expect(bare.vertexCount, lessThan(m.vertexCount));
      expect(BuildGrid.cell, BaseRules.cell);
    });
  });

  group('Casas de tierra (construccion.md §9.2)', () {
    test('el Hobbit en pendiente: cimiento de piedra y terraplén', () {
      final bp = Blueprints.of('hobbit')!;
      expect(bp.earthy, isTrue);
      expect(Blueprints.of('casa_ladrillo')!.earthy, isFalse);
      // Baja hacia el norte (+z): atrás, el suelo queda bajo el piso.
      double ground(double x, double z) => -0.12 * z;
      final seat = PlanSeat.seat(bp, 0, 0, 0, ground);
      expect(seat.why, isNull);
      final added = seat.pieces.sublist(seat.pieces.length - seat.foundations);
      expect(added.where((p) => p.type == Pieces.bloquePiedra), isEmpty);
      // Etapa 5b de v3: cimiento de pieza, no bloques de tierra.
      expect(added.where((p) => p.type == Pieces.bloqueTierra), isEmpty);
      expect(added.where((p) => p.type == Pieces.cimientoPiedra), isNotEmpty);
      final berm = added.where((p) => p.type == Pieces.loma).toList();
      expect(berm, isNotEmpty);
      const c = BaseRules.cell;
      for (final p in berm) {
        // Afuera de la huella y nunca en el frente (la puerta da a −z).
        final out = p.x < 0 || p.x > 5 * c || p.z < 0 || p.z > 5 * c;
        expect(out, isTrue);
        expect(p.z, greaterThan(0), reason: 'el frente queda a la vista');
        expect(p.h, (seat.level - 1) * BuildGrid.level);
      }
      // Lo de afuera al norte sube hacia la casa (−z: giro π).
      final north = berm.where((p) => p.z > 5 * c);
      expect(north, isNotEmpty);
      for (final p in north) {
        expect(p.yaw, closeTo(math.pi, 1e-9));
      }
    });

    test('en llano no hay terraplén', () {
      final seat =
          PlanSeat.seat(Blueprints.of('hobbit')!, 0, 0, 0, (x, z) => 0);
      expect(seat.foundations, 0);
    });

    test('la casa de ladrillo sigue con cimiento de piedra', () {
      final seat = PlanSeat.seat(
          Blueprints.of('casa_ladrillo')!, 0, 0, 0, (x, z) => -0.12 * z);
      final added = seat.pieces.sublist(seat.pieces.length - seat.foundations);
      expect(added.where((p) => p.type == Pieces.bloqueTierra), isEmpty);
      expect(added.where((p) => p.type == Pieces.loma), isEmpty);
    });
  });

  test('el aviso de terminado concuerda con el género (§9.2)', () {
    final want = {
      'hobbit': 'construida',
      'cabana': 'construida',
      'casa_ladrillo': 'construida',
      'torre': 'construida',
      'plaza_pozo': 'construida',
      'corral_establo': 'construido',
    };
    for (final e in want.entries) {
      expect(Blueprint.builtWord(Blueprints.of(e.key)!.name), e.value,
          reason: e.key);
    }
    expect(Blueprint.builtWord('Pozo de piedra'), 'construido');
    expect(Blueprint.builtWord('Plano 3'), 'construido');
  });
}
