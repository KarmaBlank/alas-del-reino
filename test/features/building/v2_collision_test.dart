import 'dart:math' as math;

import 'package:alas_del_reino/features/building/data/piece_records.dart';
import 'package:alas_del_reino/features/building/domain/base_grid.dart';
import 'package:alas_del_reino/features/building/domain/build_grid.dart';
import 'package:alas_del_reino/features/building/domain/build_state.dart';
import 'package:alas_del_reino/features/building/domain/pieces.dart';
import 'package:alas_del_reino/features/building/domain/walk_surfaces.dart';
import 'package:alas_del_reino/features/flight/domain/flight_input.dart';
import 'package:alas_del_reino/features/flight/domain/flight_physics.dart';
import 'package:alas_del_reino/features/flight/domain/flight_state.dart';
import 'package:alas_del_reino/features/flight/domain/flight_world.dart';
import 'package:alas_del_reino/features/mount/domain/bird.dart';
import 'package:alas_del_reino/features/scenery/domain/scenery_obstacles.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

const _r = 12500.0;
const c = BaseRules.cell, L = BuildGrid.level;

/// Suelo liso con una base encima: sus pisos (como `_updateFloors`) y lo
/// que choca (como `_syncView`), igual que en el juego.
class Yard implements FlightWorld {
  Yard(List<PieceRecord> pieces, {this.mounted = false})
      : base = BuildBase(1, Vector3(0, _r, 0), Vector3(0, 1, 0), '') {
    this.pieces.addAll(pieces);
    obstacles.put('base', PieceRecords.solids(base, pieces));
    walk = WalkSurfaces([
      for (final p in pieces)
        if (p.def.walk != WalkShape.none && !p.def.isPath)
          (id: p.id, x: p.x, z: p.z, h: p.h, yaw: p.yaw, shape: p.def.walk),
    ]);
  }

  final BuildBase base;
  final pieces = <PieceRecord>[];
  final obstacles = SceneryObstacles();
  final bool mounted;
  late final WalkSurfaces walk;

  /// Pies del que camina (lo actualiza [run] cada paso, como el juego
  /// cada cuadro).
  double feet = 0;
  double radius = _r;

  BaseFrame get f => base.frame;

  double? _floor(Vector3 d) {
    if (mounted) return null; // montado no se pisa la obra (§7)
    final l = f.toLocal(d * radius);
    final top = walk.floorAt(l.x, l.z, feet);
    if (top == null) return null;
    return f.toWorld(l.x, l.z, top).length;
  }

  @override
  double get seaRadius => _r - 10;
  @override
  double surfaceRadius(Vector3 d) => math.max(_floor(d) ?? 0, _r);
  @override
  double floorRadius(Vector3 d) => _r;
  @override
  bool isWater(Vector3 d) => false;
  @override
  double updraft(Vector3 p) => 0;
  @override
  Vector3? obstaclePush(Vector3 p, double r) => obstacles.push(p, r);
}

/// Una montura de tierra (`mount_tuning.dart`): asiento alto, cuerpo
/// grande y rápida.
FlightTuning landMount(double seat, double size) => FlightTuning(
      walkSpeed: 3.5,
      runSpeed: 8,
      groundOffset: seat,
      bodyRadius: 0.3 * size,
      jumpLift: 4.5,
      stepDownToFall: 0.5 * size,
      faceTurnRate: 3,
    );

PieceRecord piece(String type, double x, double z,
        {double h = 0, double yaw = 0, int id = 0}) =>
    PieceRecord(
        id: id,
        base: 1,
        type: type,
        x: x,
        z: z,
        h: h,
        yaw: yaw,
        author: '',
        born: 0);

List<PieceRecord> numbered(List<PieceRecord> ps) => [
      for (final (i, p) in ps.indexed)
        PieceRecord(
            id: i + 1,
            base: 1,
            type: p.type,
            x: p.x,
            z: p.z,
            h: p.h,
            yaw: p.yaw,
            author: '',
            born: 0),
    ];

/// Lo que hizo una caminata: dónde quedó (x, z, pies), cuánto anduvo y
/// lo más lejos que llegó en z.
typedef Walk = ({double x, double z, double feet, double maxZ, double path,
    double minFeet, double maxFeet, bool fell,
    List<(double, double, double)> track});

/// Si la trayectoria cruzó la línea z = 0 entre [x0] y [x1].
bool crosses(Walk w, double x0, double x1) {
  for (var i = 1; i < w.track.length; i++) {
    final (ax, az, _) = w.track[i - 1];
    final (bx, bz, _) = w.track[i];
    if (az.sign == bz.sign || az == 0) continue;
    final t = az / (az - bz);
    final x = ax + (bx - ax) * t;
    if (x > x0 && x < x1) return true;
  }
  return false;
}

/// Lo más cerca que pasó el centro del cuerpo de (cx, cz), en el plano.
double closest(Walk w, double cx, double cz) {
  var best = double.infinity;
  for (final (x, z, _) in w.track) {
    best = math.min(best, math.sqrt((x - cx) * (x - cx) + (z - cz) * (z - cz)));
  }
  return best;
}

/// Camina (o corre) desde (x, z) hacia [dir] (en el plano de la base)
/// durante [seconds], a 120 Hz como `FixedStep`. [jumpAt]: salta en ese
/// segundo.
Walk run(
  Yard yard,
  double x,
  double z,
  double dirX,
  double dirZ, {
  double seconds = 3,
  bool boost = true,
  double h = 0,
  FlightTuning tuning = const FlightTuning(),
  double? jumpAt,
  double? reach,
}) {
  final f = yard.f;
  final start = f.toWorld(x, z, h + tuning.groundOffset);
  final dir = (f.east * dirX + f.north * dirZ)..normalize();
  final s = FlightState(position: start, forward: dir.clone());
  final phys = FlightPhysics(
    world: yard,
    abilities: walkerAbilities,
    canFly: false,
    tuning: tuning,
  );
  var maxZ = -double.infinity, minFeet = double.infinity;
  var maxFeet = -double.infinity, path = 0.0;
  var fell = false;
  var last = f.toLocal(s.position);
  final track = <(double, double, double)>[(x, z, h)];
  final dx = dirX / math.sqrt(dirX * dirX + dirZ * dirZ),
      dz = dirZ / math.sqrt(dirX * dirX + dirZ * dirZ);
  const dt = 1 / 120;
  final steps = (seconds / dt).round();
  for (var k = 0; k < steps; k++) {
    final me = f.toLocal(s.position);
    yard
      ..feet = me.h - tuning.groundOffset
      ..radius = s.position.length;
    final jump = jumpAt != null && k == (jumpAt / dt).round();
    phys.step(s, FlightInput(walk: dir, boost: boost, action: jump), dt);
    final now = f.toLocal(s.position);
    if (s.mode == MotionMode.falling && jumpAt == null) fell = true;
    path += math.sqrt(math.pow(now.x - last.x, 2) + math.pow(now.z - last.z, 2));
    last = now;
    maxZ = math.max(maxZ, now.z);
    final feet = now.h - tuning.groundOffset;
    minFeet = math.min(minFeet, feet);
    maxFeet = math.max(maxFeet, feet);
    track.add((now.x, now.z, feet));
    if (reach != null && (now.x - x) * dx + (now.z - z) * dz >= reach) break;
  }
  final end = f.toLocal(s.position);
  return (
    x: end.x,
    z: end.z,
    feet: end.h - tuning.groundOffset,
    maxZ: maxZ,
    path: path,
    minFeet: minFeet,
    maxFeet: maxFeet,
    fell: fell,
    track: track,
  );
}

void main() {
  // Una pieza de borde sobre z = 0 (corre en x, de 0 a c).
  const edgeX = c / 2;

  /// Las de borde que cierran el paso, por su alto.
  const closed = [
    Pieces.pared,
    Pieces.paredPiedra,
    Pieces.paredSillar,
    Pieces.paredLadrillo,
    Pieces.paredAdobe,
    Pieces.mediaPared,
    Pieces.mediaParedSillar,
    Pieces.hastial,
    Pieces.hastialLadrillo,
    Pieces.ventana,
    Pieces.ventanaSillar,
    Pieces.ventanaLadrillo,
    Pieces.ventanaRedonda,
    Pieces.cerca,
    Pieces.vallaTablas,
    Pieces.baranda,
    Pieces.muroBajo,
  ];

  group('No se atraviesa (§7.1)', () {
    for (final type in closed) {
      for (final (who, tuning) in [
        ('a pie', const FlightTuning()),
        ('montado bajo', landMount(0.55, 0.8)),
        ('montado alto', landMount(1.3, 1.6)),
      ]) {
        test('$type, $who: de frente, de lado y en diagonal', () {
          final mounted = tuning.groundOffset > 0.2;
          // Una hilera larga: de lado se resbala, pero no da la vuelta.
          final yard = Yard(numbered([
            for (var i = -12; i <= 12; i++) piece(type, edgeX + i * c, 0),
          ]), mounted: mounted);
          for (final off in [-0.25, 0.0, 0.25]) {
            for (final (dx, dz) in [(0.0, 1.0), (0.6, 0.8), (-0.6, 0.8)]) {
              for (final side in [-1.0, 1.0]) {
                final w = run(yard, edgeX + off - dx * 1.2,
                    -side * 1.5 * dz, dx, side * dz,
                    seconds: 1.2, tuning: tuning);
                expect(crosses(w, -12 * c, 13 * c), isFalse,
                    reason: '$type $who desde ${side > 0 ? 'adelante' : 'atrás'} '
                        'off $off dir ($dx, $dz)');
              }
            }
          }
        });
      }
    }

    for (final type in [
      Pieces.poste,
      Pieces.columna,
      Pieces.mesa,
      Pieces.cofre,
      Pieces.horno,
      Pieces.mesaCantero,
      Pieces.banco,
      Pieces.mesaComer,
      Pieces.altar,
    ]) {
      test('$type: no se camina a través', () {
        final def = Pieces.of(type)!;
        final x = def.snap == Snap.vertex ? c : 0.5;
        final yard = Yard([piece(type, x, 0)]);
        for (final boost in [false, true]) {
          final w = run(yard, x, -1.2, 0, 1, seconds: 1.5, boost: boost);
          // El cuerpo (0,15) no se mete en el mueble: se frena o lo rodea.
          expect(closest(w, x, 0), greaterThan(def.radius + 0.1),
              reason: type);
        }
      });
    }

    for (final type in [
      Pieces.bloquePiedra,
      Pieces.bloqueTierra,
      Pieces.medioMadera,
      Pieces.medioSillar,
    ]) {
      for (final mounted in [false, true]) {
        test('$type${mounted ? ', montado' : ''}: ni se cruza ni se sube '
            'caminando', () {
          // Una hilera: de frente no se rodea.
          final yard = Yard(numbered([
            for (var i = -4; i <= 4; i++) piece(type, (i + 0.5) * c, c / 2),
          ]), mounted: mounted);
          final tuning = mounted ? landMount(1.0, 1.2) : const FlightTuning();
          for (final off in [-0.2, 0.0, 0.2]) {
            final w = run(yard, c / 2 + off, -1.2, 0, 1,
                seconds: 1.5, tuning: tuning);
            expect(w.maxZ, lessThan(c / 2), reason: '$type off $off');
            expect(w.maxFeet, lessThan(0.1), reason: '$type off $off');
          }
        });
      }
    }

    test('puertas y arco: se pasa por el medio, no por el marco', () {
      for (final type in [Pieces.puerta, Pieces.puertaRedonda, Pieces.arco]) {
        final yard = Yard(numbered([
          for (var i = -5; i <= 5; i++)
            piece(i == 0 ? type : Pieces.pared, edgeX + i * c, 0),
        ]));
        for (final side in [-1.0, 1.0]) {
          for (final boost in [false, true]) {
            final w = run(yard, edgeX, -side * 1.2, 0, side,
                seconds: 1.5, boost: boost);
            expect(w.z * side, greaterThan(0.6), reason: '$type pasa');
            // Por el marco o la unión con la pared: no.
            for (final off in [0.3, 0.37, 0.45, -0.37]) {
              final m = run(yard, edgeX + off, -side * 1.2, 0, side,
                  seconds: 1.2, boost: boost);
              // Puede resbalar hacia el hueco y pasar por él (el cuerpo,
              // a < 0,2 del medio); fuera del hueco, no.
              final o = off.sign;
              expect(
                  crosses(m, math.min(edgeX + o * 0.2, edgeX + o * 0.8),
                      math.max(edgeX + o * 0.2, edgeX + o * 0.8)),
                  isFalse,
                  reason: '$type marco $off');
            }
          }
        }
      }
    });

    test('pisos y techos: saltando desde abajo no se pasa', () {
      for (final type in [
        Pieces.suelo,
        Pieces.sueloPiedra,
        Pieces.sueloSillar,
        Pieces.sueloLadrillo,
        Pieces.bloquePiedra,
        Pieces.techo,
        Pieces.techoTablas,
        Pieces.techoTejas,
        Pieces.loma,
      ]) {
        final ps = <PieceRecord>[];
        for (var i = -1; i <= 1; i++) {
          for (var j = -1; j <= 1; j++) {
            // Los techos van del nivel de las paredes (se dibujan desde
            // h + un nivel); los pisos, en el nivel 1.
            final roof = Pieces.of(type)!.walk == WalkShape.roof;
            ps.add(piece(type, (i + 0.5) * c, (j + 0.5) * c, h: roof ? 0 : L));
          }
        }
        final yard = Yard(numbered(ps));
        for (final (x, z) in [(c / 2, c / 2), (0.0, 0.0), (c * 0.9, c / 2)]) {
          final w = run(yard, x, z, 0, 1,
              seconds: 1.5, boost: false, jumpAt: 0.05);
          // Da la cabeza y vuelve a caer (sin subirse encima).
          expect(w.maxFeet, lessThan(L - 0.05), reason: '$type en ($x, $z)');
          expect(w.feet, lessThan(0.05), reason: '$type: vuelve al suelo');
        }
      }
    });
  });

  test('todo suelo se pisa: un piso alto de cada material sostiene', () {
    for (final def in Pieces.all) {
      if (def.category != PieceCategory.floors) continue;
      final yard = Yard(numbered([
        for (var i = 0; i < 4; i++) piece(def.id, (i + 0.5) * c, c / 2, h: L),
      ]));
      final w = run(yard, 0.2, c / 2, 1, 0,
          seconds: 2, reach: 2 * c, boost: false, h: L + WalkSurfaces.slabTop);
      expect(w.minFeet, greaterThan(L - 0.01), reason: def.id);
    }
  });

  group('Escaleras (§7)', () {
    // Escalera en la celda (0, 0) que sube hacia [yaw] (0: +z).
    List<PieceRecord> flight(double yaw, {bool walls = false, bool floor = false}) {
      // El piso de arriba en la celda a la que sube la escalera, y el de
      // abajo antes de su pie.
      final (ux, uz) = switch (GridSnap.quarter(yaw)) {
        0 => (0, 1),
        1 => (-1, 0),
        2 => (0, -1),
        _ => (1, 0),
      };
      final ps = [
        piece(Pieces.escalera, c / 2, c / 2, yaw: yaw),
        for (var k = 1; k <= 3; k++)
          piece(Pieces.suelo, (0.5 + ux * k) * c, (0.5 + uz * k) * c, h: L),
        if (floor) ...[
          piece(Pieces.suelo, c / 2, c / 2),
          piece(Pieces.suelo, (0.5 - ux) * c, (0.5 - uz) * c),
        ],
        if (walls)
          for (final h in [0.0, L])
            // Contra una pared a cada lado de la escalera.
            if (ux == 0) ...[
              piece(Pieces.pared, 0, c / 2, h: h, yaw: math.pi / 2),
              piece(Pieces.pared, c, c / 2, h: h, yaw: math.pi / 2),
            ] else ...[
              piece(Pieces.pared, c / 2, 0, h: h),
              piece(Pieces.pared, c / 2, c, h: h),
            ],
      ];
      return numbered(ps);
    }

    for (final q in [0, 1, 2, 3]) {
      for (final (name, walls, floor) in [
        ('en el suelo', false, false),
        ('entre paredes', true, false),
        ('sobre un piso', false, true),
      ]) {
        test('giro $q, $name: se sube y se baja caminando', () {
          final yaw = q * math.pi / 2;
          final yard = Yard(flight(yaw, walls: walls, floor: floor));
          final (ux, uz) = switch (q) {
            0 => (0.0, 1.0),
            1 => (-1.0, 0.0),
            2 => (0.0, -1.0),
            _ => (1.0, 0.0),
          };
          for (final boost in [false, true]) {
            // Desde 1 celda antes del pie, hacia arriba.
            final x0 = c / 2 - ux * c * 1.4, z0 = c / 2 - uz * c * 1.4;
            final up = run(yard, x0, z0, ux, uz,
                seconds: 4, reach: 3.2 * c, boost: boost, h: floor ? 0.06 : 0);
            expect(up.feet, closeTo(L + WalkSurfaces.slabTop, 0.03),
                reason: 'arriba (corre: $boost)');
            expect(up.fell, isFalse, reason: 'sin caerse al subir');
            // Y de vuelta, desde el piso de arriba.
            final sx = c / 2 + ux * c * 2.2, sz = c / 2 + uz * c * 2.2;
            final down = run(yard, sx, sz, -ux, -uz,
                seconds: 4,
                reach: 3.4 * c,
                boost: boost,
                h: L + WalkSurfaces.slabTop);
            expect(down.feet, lessThan(floor ? 0.08 : 0.02),
                reason: 'abajo (corre: $boost)');
            expect(down.fell, isFalse, reason: 'sin caerse al bajar');
            expect(down.path, greaterThan(2.2 * c), reason: 'no se traba');
          }
        });
      }
    }

    test('de costado no se atraviesa la parte alta', () {
      final yard = Yard([piece(Pieces.escalera, c / 2, c / 2)]);
      final w = run(yard, -1, c * 0.8, 1, 0, seconds: 1.5);
      expect(w.x, lessThan(c / 2), reason: 'no sale del otro lado');
    });

    test('a un bloque desde la escalera, sin trabarse', () {
      final yard = Yard(numbered([
        piece(Pieces.escalera, c / 2, c / 2),
        piece(Pieces.bloquePiedra, c / 2, c * 1.5),
        piece(Pieces.bloquePiedra, c / 2, c * 2.5),
      ]));
      final w = run(yard, c / 2, -c, 0, 1,
          seconds: 4, reach: 3.3 * c, boost: false);
      expect(w.feet, closeTo(L, 0.03));
      expect(w.z, greaterThan(c * 2));
    });
  });

  group('Uniones: no se traba (§7.1)', () {
    test('a lo largo de una pared de 5 tramos, rozándola', () {
      final yard = Yard(numbered([
        for (var i = 0; i < 5; i++) piece(Pieces.paredPiedra, (i + 0.5) * c, 0),
      ]));
      // En diagonal contra la pared: se resbala a lo largo.
      final w = run(yard, -0.4, -0.3, 1, 0.5, seconds: 2, boost: false);
      expect(w.z, lessThan(0));
      expect(w.x, greaterThan(4 * c), reason: 'se resbala hasta el final');
    });

    test('por un pasillo de piso alto de 4 celdas, sin caer', () {
      final yard = Yard(numbered([
        for (var i = 0; i < 4; i++)
          for (var j = 0; j < 2; j++)
            piece(Pieces.suelo, (i + 0.5) * c, (j + 0.5) * c, h: L),
        for (var i = 0; i < 4; i++)
          piece(Pieces.bloquePiedra, (i + 0.5) * c, -0.5 * c),
      ]));
      for (final (dx, dz) in [(1.0, 0.0), (1.0, 0.3)]) {
        final w = run(yard, 0.2, 0.3, dx, dz,
            seconds: 0.6, boost: false, h: L + WalkSurfaces.slabTop);
        expect(w.fell, isFalse);
        expect(w.minFeet, greaterThan(L - 0.01));
      }
    });

    test('en una esquina interior no se cuela', () {
      final yard = Yard(numbered([
        piece(Pieces.pared, c / 2, 0),
        piece(Pieces.pared, 0, c / 2, yaw: math.pi / 2),
      ]));
      final w = run(yard, c, c, -1, -1);
      expect(w.x, greaterThan(0));
      expect(w.z, greaterThan(0));
    });

    test('dentro de una casa: entra por la puerta y recorre sin trabarse',
        () {
      final ps = <PieceRecord>[];
      for (var i = 0; i < 3; i++) {
        for (var j = 0; j < 3; j++) {
          ps.add(piece(Pieces.suelo, (i + 0.5) * c, (j + 0.5) * c));
        }
        ps.add(piece(i == 1 ? Pieces.puerta : Pieces.pared, (i + 0.5) * c, 0));
        ps.add(piece(Pieces.pared, (i + 0.5) * c, 3 * c));
        ps.add(piece(Pieces.pared, 0, (i + 0.5) * c, yaw: math.pi / 2));
        ps.add(piece(Pieces.pared, 3 * c, (i + 0.5) * c, yaw: math.pi / 2));
      }
      final yard = Yard(numbered(ps));
      final w = run(yard, 1.5 * c, -1, 0, 1, seconds: 3, boost: false);
      expect(w.z, greaterThan(2 * c));
      expect(w.z, lessThan(3 * c));
    });
  });
}
