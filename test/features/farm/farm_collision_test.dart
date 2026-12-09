import 'dart:math' as math;

import 'package:alas_del_reino/features/building/data/piece_records.dart';
import 'package:alas_del_reino/features/building/domain/base_grid.dart';
import 'package:alas_del_reino/features/building/domain/build_state.dart';
import 'package:alas_del_reino/features/building/domain/pieces.dart';
import 'package:alas_del_reino/features/farm/domain/farm_solids.dart';
import 'package:alas_del_reino/features/farm/domain/pens.dart';
import 'package:alas_del_reino/features/farm/domain/plots.dart';
import 'package:alas_del_reino/features/flight/domain/flight_input.dart';
import 'package:alas_del_reino/features/flight/domain/flight_physics.dart';
import 'package:alas_del_reino/features/flight/domain/flight_state.dart';
import 'package:alas_del_reino/features/flight/domain/flight_world.dart';
import 'package:alas_del_reino/features/mount/domain/bird.dart';
import 'package:alas_del_reino/features/scenery/domain/scenery_obstacles.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

const _r = 12500.0;

/// Suelo liso con una base, lo que choca como en el juego
/// (`PieceRecords.solids` y la gente de `FarmSolids`) y, si hay, el bancal
/// de la huerta como piso.
class FarmYard implements FlightWorld {
  FarmYard(List<PieceRecord> pieces,
      {List<({Vector3 at, double radius})> people = const [],
      this.bed = const {},
      bool border = false})
      : base = BuildBase(1, Vector3(0, _r, 0), Vector3(0, 1, 0), '') {
    obstacles.put('base', PieceRecords.solids(base, pieces));
    if (border) {
      obstacles.put(
          'borde',
          BedBorder.solids([for (final (i, j) in bed) PlotRules.key(i, j)],
              (e) {
            final (x, z) = BedBorder.mid(e);
            return (
              at: f.toWorld(x, z),
              along: e.dx != 0 ? f.north : f.east,
              up: f.up,
            );
          }));
    }
    if (people.isNotEmpty) obstacles.put('gente', FarmSolids.standing(people));
  }

  final BuildBase base;
  final obstacles = SceneryObstacles();

  /// Celdas aradas (i, j).
  final Set<(int, int)> bed;

  BaseFrame get f => base.frame;

  @override
  double get seaRadius => _r - 10;
  @override
  double surfaceRadius(Vector3 d) {
    final l = f.toLocal(d * _r);
    if (bed.contains(PlotRules.cellOf(l.x, l.z))) return _r + PlotRules.bedTop;
    return _r;
  }

  @override
  double floorRadius(Vector3 d) => _r;
  @override
  bool isWater(Vector3 d) => false;
  @override
  double updraft(Vector3 p) => 0;
  @override
  Vector3? obstaclePush(Vector3 p, double r) => obstacles.push(p, r);
}

/// Una criatura de tierra alta (como `MountTuning.forGenome`).
FlightTuning tallMount(double seat, double size) => FlightTuning(
      walkSpeed: 3.5,
      runSpeed: 8,
      groundOffset: seat,
      bodyRadius: 0.3 * size,
      jumpLift: 4.5,
      stepDownToFall: 0.5 * size,
      faceTurnRate: 3,
    );

PieceRecord piece(String type, {double x = 0, double z = 0, double yaw = 0}) =>
    PieceRecord(
        id: 1, base: 1, type: type, x: x, z: z, h: 0, yaw: yaw,
        author: '', born: 0);

/// Camina 3 s desde (x, z) de la base hacia (tx, tz) con la física del
/// juego; devuelve dónde quedó y lo más bajo que pisó.
({double x, double z, double feet}) walk(FarmYard w, double x, double z,
    double tx, double tz,
    {FlightTuning tuning = const FlightTuning(), double seconds = 3}) {
  final f = w.f;
  final s = FlightState(
      position: f.toWorld(x, z, tuning.groundOffset),
      forward: (f.east * (tx - x) + f.north * (tz - z))..normalize());
  final phys = FlightPhysics(
      world: w, abilities: walkerAbilities, canFly: false, tuning: tuning);
  final dir = s.forward.clone();
  var feet = double.infinity;
  const dt = 1 / 120;
  for (var k = 0; k < seconds / dt; k++) {
    phys.step(s, FlightInput(walk: dir, boost: true), dt);
    feet = math.min(feet, f.toLocal(s.position).h - tuning.groundOffset);
  }
  final l = f.toLocal(s.position);
  return (x: l.x, z: l.z, feet: feet);
}

void main() {
  const half = PenRules.half;
  final mounts = <String, FlightTuning>{
    'a pie': const FlightTuning(),
    'montado (asiento 0,7, tamaño 1)': tallMount(0.7, 1),
    'montado (asiento 1,1, tamaño 1,6)': tallMount(1.1, 1.6),
    // El ave en el suelo (`BirdGenome`: 0,55 y 0,45 de su tamaño).
    'ave en el suelo': const FlightTuning(
        walkSpeed: 2, runSpeed: 5, groundOffset: 0.55, bodyRadius: 0.45),
  };

  for (final m in mounts.entries) {
    group('Corral, ${m.key} (granja.md §6.1)', () {
      final w = FarmYard([piece(Pieces.corral)]);
      test('la cerca de atrás y la de los lados no se cruzan', () {
        expect(walk(w, 0, -half - 1.2, 0, 0, tuning: m.value).z,
            lessThan(-half));
        expect(walk(w, -half - 1.2, 0, 0, 0, tuning: m.value).x,
            lessThan(-half));
        expect(walk(w, half + 1.2, 0.3, 0, 0.3, tuning: m.value).x,
            greaterThan(half));
      });
      test('la del frente tampoco, salvo la tranquera', () {
        expect(walk(w, 1, half + 1.2, 1, 0, tuning: m.value).z,
            greaterThan(half));
        if (m.value.bodyRadius < 0.2) {
          expect(walk(w, 0, half + 1.2, 0, 0, tuning: m.value).z,
              lessThan(half - 0.5));
        }
      });
    });
  }

  group('Comedero y bebedero (§6.1)', () {
    final w = FarmYard([piece(Pieces.corral)]);
    for (final t in FarmSolids.troughs) {
      final cx = (t.x0 + t.x1) / 2, cz = (t.z0 + t.z1) / 2;
      test('a pie no se entra al de x ${cx.toStringAsFixed(2)}', () {
        final end = walk(w, cx, cz + 1.0, cx, cz - 1);
        expect(end.z, greaterThan(t.z1));
      });
    }
    test('el ganado los rodea', () {
      for (final t in FarmSolids.troughs) {
        final (x, z) = FarmSolids.outOfTroughs(
            (t.x0 + t.x1) / 2, (t.z0 + t.z1) / 2 + 0.01, 0.08);
        final inside = x > t.x0 - 0.079 &&
            x < t.x1 + 0.079 &&
            z > t.z0 - 0.079 &&
            z < t.z1 + 0.079;
        expect(inside, isFalse);
      }
      final walker = PenWalker(3, walkSpeed: 0.6);
      for (var k = 0; k < 30 * 600; k++) {
        walker.advance(0);
        for (final t in FarmSolids.troughs) {
          final inside = walker.x > t.x0 &&
              walker.x < t.x1 &&
              walker.z > t.z0 &&
              walker.z < t.z1;
          expect(inside, isFalse, reason: 'paso $k');
        }
      }
    });
  });

  group('Establo (§6.1)', () {
    final w = FarmYard([piece(Pieces.establo)]);
    const s = 2 * BaseRules.modelCell * BaseRules.scale;
    for (final m in mounts.entries) {
      test('${m.key}: no se cruza la pared de atrás', () {
        expect(walk(w, 0, -s - 1.2, 0, 0, tuning: m.value).z,
            lessThan(-s + 0.05));
      });
    }
    test('se entra por delante y el comedero no se atraviesa', () {
      final end = walk(w, 0, s + 1.2, 0, -s);
      expect(end.z, greaterThan((s / 2) * 0.8));
      expect(end.z, lessThan(s));
      // Por el costado del comedero sí se pasa al fondo.
      expect(walk(w, 0.9, s + 1.2, 0.9, 0).z, lessThan(0.2));
    });
  });

  group('Ayudantes (§6.1)', () {
    final f = BuildBase(1, Vector3(0, _r, 0), Vector3(0, 1, 0), '').frame;
    for (final (name, radius) in [
      ('persona contratada', FarmSolids.personRadius),
      ('criatura chica', FarmSolids.creatureRadius(0.7)),
      ('criatura grande', FarmSolids.creatureRadius(1.8)),
    ]) {
      for (final m in mounts.entries) {
        test('$name, ${m.key}: no se atraviesa', () {
          final w = FarmYard([],
              people: [(at: f.toWorld(0, 0), radius: radius)]);
          final end = walk(w, 0, -2, 0, 2, tuning: m.value);
          expect(end.z, lessThan(0));
        });
      }
    }
  });

  group('Huerta (§6.1)', () {
    test('se pisa el bancal (los pies no se hunden) y las plantas no '
        'frenan', () {
      final cells = {for (var i = -2; i <= 2; i++) for (var j = -2; j <= 2; j++) (i, j)};
      final w = FarmYard([], bed: cells);
      const c = BaseRules.cell;
      final end = walk(w, 0, -1.6, 0, 1.6, seconds: 0.8);
      // Cruzó la huerta sin chocar con nada.
      expect(end.z, greaterThan(0));
      final at = walk(w, 0, -0.1, 0, 0.1, seconds: 0.4);
      expect(at.feet, closeTo(PlotRules.bedTop, 0.01));
      expect(2.5 * c, greaterThan(1.6));
    });
  });

  group('Borde de la huerta (§4.7)', () {
    test('una celda: tres lados con tabla y la entrada', () {
      final b = BedBorder.of([PlotRules.key(3, 3)]);
      expect(b.fence, hasLength(3));
      expect(b.door, hasLength(1));
      // La entrada mira a la casa (el centro de la base, abajo a la
      // izquierda).
      final d = b.door.single;
      expect(d.dx + d.dz, -1);
    });
    test('un bancal de 3 × 2: entrada de dos lados seguidos hacia la casa',
        () {
      final cells = [
        for (var i = 2; i <= 4; i++)
          for (var j = 2; j <= 3; j++) PlotRules.key(i, j),
      ];
      final b = BedBorder.of(cells);
      expect(b.fence.length + b.door.length, 10);
      expect(b.door, hasLength(2));
      final (d0, d1) = (b.door[0], b.door[1]);
      expect((d0.dx, d0.dz), (d1.dx, d1.dz));
      expect(d0.dx + d0.dz, -1);
      // Lo mismo con las celdas en otro orden (igual en todas las PC).
      final again = BedBorder.of(cells.reversed);
      expect(again.door.toSet(), b.door.toSet());
    });
    test('dos bancales separados: una entrada cada uno', () {
      final b = BedBorder.of([
        PlotRules.key(2, 2), PlotRules.key(3, 2),
        PlotRules.key(8, 8), PlotRules.key(8, 9),
      ]);
      expect(b.door, hasLength(4));
      expect(b.fence.length + b.door.length, 12);
    });

    const c = BaseRules.cell;
    final bed = {
      for (var i = 2; i <= 4; i++)
        for (var j = 2; j <= 4; j++) (i, j),
    };
    final w = FarmYard([], bed: bed, border: true);
    final door = BedBorder.of([for (final (i, j) in bed) PlotRules.key(i, j)])
        .door;
    for (final m in mounts.entries) {
      test('${m.key}: no se cruza por los lados', () {
        // Desde el lado de lejos de la casa (+x) y de arriba (+z).
        expect(walk(w, 5 * c + 1.2, 3.5 * c, 0, 3.5 * c, tuning: m.value).x,
            greaterThan(5 * c));
        expect(walk(w, 3.5 * c, 5 * c + 1.2, 3.5 * c, 0, tuning: m.value).z,
            greaterThan(5 * c));
      });
    }
    for (final m in mounts.entries) {
      test('${m.key}: se entra por la entrada', () {
      final (x0, z0) = BedBorder.mid(door[0]);
      final (x1, z1) = BedBorder.mid(door[1]);
      final mx = (x0 + x1) / 2, mz = (z0 + z1) / 2;
      final nx = door[0].dx.toDouble(), nz = door[0].dz.toDouble();
      final end = walk(w, mx + nx * 1.2, mz + nz * 1.2, mx - nx * 3,
          mz - nz * 3, seconds: 0.9, tuning: m.value);
      expect(end.x, inInclusiveRange(2 * c, 5 * c));
      expect(end.z, inInclusiveRange(2 * c, 5 * c));
      });
    }
    test('los animales chicos tampoco pasan', () {
      // Una gallina (R ≈ 0,05) contra el medio del lado de +x.
      final p = w.f.toWorld(5 * c + 0.02, 3.5 * c) + w.f.up * 0.05;
      expect(w.obstacles.push(p, 0.05), isNotNull);
    });
  });
}
