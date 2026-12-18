import 'dart:math' as math;

import 'package:alas_del_reino/features/building/data/piece_records.dart';
import 'package:alas_del_reino/features/building/domain/base_grid.dart';
import 'package:alas_del_reino/features/building/domain/build_state.dart';
import 'package:alas_del_reino/features/building/domain/pieces.dart';
import 'package:alas_del_reino/features/creatures/domain/body/creature_body.dart';
import 'package:alas_del_reino/features/creatures/domain/body/verlet_chain.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_family.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_genome.dart';
import 'package:alas_del_reino/features/creatures/domain/solid_path.dart';
import 'package:alas_del_reino/features/scenery/domain/scenery_obstacles.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// `criaturas.md` §4.7.5 y §7.2.3: las criaturas no atraviesan la obra
/// (paredes, pisos altos y techos) y la compañera la rodea para seguirte.
/// Piezas de verdad (`PieceRecords`), en una base sobre suelo liso.

const _r = 12500.0;
const c = BaseRules.cell, lv = BaseRules.wallHeight;

final base = BuildBase(1, Vector3(0, _r, 0), Vector3(0, 1, 0), '');
BaseFrame get f => base.frame;

PieceRecord pc(String t, double x, double z, {double h = 0, double yaw = 0}) =>
    PieceRecord(
      id: 0,
      base: 1,
      type: t,
      x: x,
      z: z,
      h: h,
      yaw: yaw,
      author: '',
      born: 0,
    );

/// Lo sólido para las criaturas, como en el juego: las formas de siempre
/// y las que solo chocan ellas (pisos altos y techos).
Vector3? Function(Vector3, double) solidsOf(
  List<PieceRecord> raw, {
  Set<int> open = const {},
}) {
  final ps = [
    for (final (i, p) in raw.indexed)
      PieceRecord(
        id: i + 1,
        base: 1,
        type: p.type,
        x: p.x,
        z: p.z,
        h: p.h,
        yaw: p.yaw,
        author: '',
        born: 0,
      ),
  ];
  final all = SceneryObstacles()
    ..put(
      'base',
      PieceRecords.solids(
        base,
        ps,
        open: {
          for (final p in ps)
            if (open.contains(p.id - 1)) p.id,
        },
        groundAt: (_, _) => 0,
      ),
    )
    ..put('bichos', PieceRecords.creatureSolids(base, ps));
  return all.push;
}

/// Una pared de [n] celdas a lo largo del este en z = [z], de [levels]
/// pisos.
List<PieceRecord> wallX(double z, int from, int to, {int levels = 2}) => [
  for (var i = from; i <= to; i++)
    for (var l = 0; l < levels; l++) pc(Pieces.pared, i * c, z, h: l * lv),
];

/// Lo mismo a lo largo del norte en x = [x].
List<PieceRecord> wallZ(double x, int from, int to, {int levels = 2}) => [
  for (var j = from; j <= to; j++)
    for (var l = 0; l < levels; l++)
      pc(Pieces.pared, x, j * c, h: l * lv, yaw: math.pi / 2),
];

/// Una casa de 3 × 3 celdas centrada en (0, [z]), de [levels] pisos;
/// [door]: una puerta en la pared de −z. (De un piso: una pared alta
/// sobre la puerta, sin piso al lado, baja su faldón hasta el suelo y
/// tapa el hueco, `PieceRecords._skirt`.)
List<PieceRecord> house(double z, {bool door = false, int levels = 2}) => [
  for (var i = -1; i <= 1; i++)
    for (var l = 0; l < levels; l++) ...[
      if (!(door && i == 0 && l == 0))
        pc(Pieces.pared, i * c, z - 1.5 * c, h: l * lv),
      pc(Pieces.pared, i * c, z + 1.5 * c, h: l * lv),
      pc(Pieces.pared, -1.5 * c, z + i * c, h: l * lv, yaw: math.pi / 2),
      pc(Pieces.pared, 1.5 * c, z + i * c, h: l * lv, yaw: math.pi / 2),
    ],
  if (door) pc(Pieces.puerta, 0, z - 1.5 * c),
  for (var i = -1; i <= 1; i++)
    for (var j = -1; j <= 1; j++) pc(Pieces.suelo, i * c, z + j * c),
];

Vector3 groundAt(Vector3 p) => p.normalized() * _r;

CreatureBody bodyOf(
  SpeciesDef s,
  Vector3 start,
  Vector3 heading,
  Vector3? Function(Vector3, double) solids,
) {
  final b = CreatureBody(
    CreatureGenome(s, 1),
    position: start + f.up * 0.6,
    heading: heading,
    ground: LocalGround.fit(start, groundAt, up: f.up, reach: 1.0),
  );
  b.groundSource = (probe, reach) =>
      LocalGround.fit(probe, groundAt, up: probe.normalized(), reach: reach);
  b.footQuery = groundAt;
  b.solids = solids;
  return b;
}

/// Lo que dejó una caminata: lo más que la columna y la cabeza quedaron
/// adentro, lo más que una pata apoyada quedó adentro, cuánto tiempo
/// alguna parte pasó más de 0,1 u adentro y dónde terminó.
typedef Run = ({
  double spine,
  double planted,
  double over,
  double dist,
  Vector3 end,
});

/// Camina [seconds] s hacia [goal] (derecho, o por [route]).
Run walk(
  SpeciesDef s,
  Vector3? Function(Vector3, double) solids,
  Vector3 start,
  Vector3 goal, {
  SolidRoute? route,
  double seconds = 10,
}) {
  final b = bodyOf(s, start, (goal - start).normalized(), solids);
  final w = b.halfWidth;
  // Como `CreatureController._bodyBlocked` para el camino
  // ([SolidRoute.widthShare] del ancho).
  bool blocked(Vector3 g) {
    final up = g.normalized();
    final r = SolidRoute.widthShare * w;
    final back = math.max(w + 0.05, b.genome.legLength * 0.85);
    return solids(g + up * (r + 0.02), r) != null ||
        solids(g + up * back, r) != null;
  }

  var spine = 0.0, planted = 0.0, over = 0.0;
  final legStart = b.spine.count;
  final sp = 1.5 * math.max(0.6, s.maxSize);
  for (var i = 0; i < seconds * 60; i++) {
    final to = goal - b.center;
    to.sub(f.up * to.dot(f.up));
    Vector3? dir = to.length < 0.4 ? null : to.normalized();
    if (route != null && dir != null) {
      dir = route.steer(
        1 / 60,
        from: b.center,
        goal: goal,
        up: f.up,
        cell: w.clamp(0.25, 0.6),
        blocked: blocked,
        ground: groundAt,
      );
    }
    b.desiredVelocity.setFrom(dir == null ? Vector3.zero() : dir * sp);
    b.step(1 / 60);
    final hs = b.hitSpheres();
    var worst = 0.0;
    for (var j = 0; j < hs.length; j++) {
      final (_, p, r) = hs[j];
      final push = solids(p, r);
      if (push == null) continue;
      final d = push.length;
      worst = math.max(worst, d);
      if (j < legStart) {
        spine = math.max(spine, d);
      } else {
        final leg = (j - legStart) ~/ 2;
        if (leg < b.feet.length && !b.feet[leg].swinging) {
          planted = math.max(planted, d);
        }
      }
    }
    if (worst > 0.1) over += 1 / 60;
  }
  final end = b.center;
  final g = goal - end;
  g.sub(f.up * g.dot(f.up));
  return (spine: spine, planted: planted, over: over, dist: g.length, end: end);
}

void main() {
  final legged =
      codexSpecies
          .where(
            (s) =>
                s.implemented &&
                (s.plan == BodyPlan.quadruped || s.plan == BodyPlan.biped),
          )
          .toList()
        ..sort((a, b) => a.maxSize.compareTo(b.maxSize));
  // Una chica, una del medio, la más grande y los ciervos (el de la foto
  // del dueño era un ciervo grande).
  final some = {
    legged[legged.length ~/ 4],
    legged[legged.length ~/ 2],
    legged.last,
    ...legged.where((s) => s.name.startsWith('Ciervo')),
  }.toList();

  void expectOut(Run r, String why) {
    expect(r.spine, lessThan(0.1), reason: '$why: columna o cabeza');
    expect(r.planted, lessThan(0.1), reason: '$why: pata apoyada');
    // Una pata en el aire puede rozar la punta de una pared un instante.
    expect(r.over, lessThan(0.4), reason: '$why: tiempo adentro');
  }

  group('No atraviesa la obra (§4.7.5)', () {
    final wall = solidsOf(wallX(3, -5, 5));
    for (final s in some) {
      test(
        '${s.name}: una pared de dos pisos de frente, a 45° y de costado',
        () {
          expectOut(
            walk(s, wall, f.toWorld(0.3, 0), f.toWorld(0.3, 8)),
            'de frente',
          );
          expectOut(walk(s, wall, f.toWorld(-2, 0), f.toWorld(6, 8)), 'a 45°');
          expectOut(
            walk(s, wall, f.toWorld(-3, 2.2), f.toWorld(8, 4)),
            'de costado',
          );
        },
      );

      test('${s.name}: una casa cerrada con la meta adentro', () {
        final r = walk(
          s,
          solidsOf(house(3)),
          f.toWorld(-3, -1),
          f.toWorld(0, 3),
        );
        expectOut(r, 'casa');
        // Quedó afuera.
        expect(r.dist, greaterThan(1.5 * c), reason: s.name);
      });

      // Las chicas (< 1) pasan rozando bajo el borde: lo que las empuja
      // es de arriba y solo se corrigen de lado (§4.7.5).
      if (s.maxSize >= 1) {
        test(
          '${s.name}: un piso alto a la altura del lomo no se atraviesa',
          () {
            // Una fila de pisos con la tapa a la altura del centro de su
            // columna, cruzando el camino (un balcón, un entrepiso).
            final probe = bodyOf(s, f.toWorld(0, 0), f.north, (_, _) => null);
            for (var i = 0; i < 60; i++) {
              probe.step(1 / 60);
            }
            final mid = probe.spine.count ~/ 2;
            final h =
                probe.spine.heightAt(probe.ground, mid) -
                0.03 * BaseRules.scale;
            final deck = [
              for (var i = -4; i <= 4; i++)
                for (var j = 0; j <= 2; j++)
                  pc(Pieces.suelo, i * c, 3 + j * c, h: h),
            ];
            final r = walk(s, solidsOf(deck), f.toWorld(0, 0), f.toWorld(0, 8));
            expect(r.spine, lessThan(0.15), reason: s.name);
            // No pasa: queda antes del borde (la cabeza puede asomar).
            expect(
              (r.end - f.center).dot(f.north),
              lessThan(3),
              reason: s.name,
            );
          },
        );
      }
    }

    test('las formas solo de criaturas: pisos altos y techos, no al ras', () {
      final low = PieceRecords.creatureSolids(base, [
        PieceRecord(
          id: 1,
          base: 1,
          type: Pieces.suelo,
          x: 0,
          z: 0,
          h: 0,
          yaw: 0,
          author: '',
          born: 0,
        ),
      ]);
      expect(low, isEmpty);
      final high = PieceRecords.creatureSolids(base, [
        PieceRecord(
          id: 1,
          base: 1,
          type: Pieces.suelo,
          x: 0,
          z: 0,
          h: lv,
          yaw: 0,
          author: '',
          born: 0,
        ),
        PieceRecord(
          id: 2,
          base: 1,
          type: Pieces.techo,
          x: 0,
          z: 2 * c,
          h: lv,
          yaw: 0,
          author: '',
          born: 0,
        ),
      ]);
      expect(high.length, 6 * Obstacle.stride);
      // La tapa del piso: la cara de arriba de la losa.
      final top = high[1] + 0.1 - _r;
      expect(top, closeTo(lv + 0.03 * BaseRules.scale, 0.02));
    });
  });

  group('La compañera rodea la obra (§7.2.3)', () {
    final s = legged.firstWhere((s) => s.name == 'Ciervo de cedro');
    final small = legged[legged.length ~/ 4];

    test('una pared larga entre ella y su meta: da la vuelta', () {
      final w = solidsOf(wallX(3, -4, 4));
      final straight = walk(s, w, f.toWorld(0, 0), f.toWorld(0, 6));
      // Derecho queda contra la pared.
      expect(straight.dist, greaterThan(2.5));
      final route = SolidRoute();
      final r = walk(
        s,
        w,
        f.toWorld(0, 0),
        f.toWorld(0, 6),
        route: route,
        seconds: 14,
      );
      expect(r.dist, lessThan(1.0));
      expectOut(r, 'rodeo');
    });

    test('una pared en L: sale del rincón y llega', () {
      final w = solidsOf([...wallX(3, -4, 2), ...wallZ(2.5 * c, -2, 3)]);
      final r = walk(
        s,
        w,
        f.toWorld(0.5, 0),
        f.toWorld(0.5, 6),
        route: SolidRoute(),
        seconds: 16,
      );
      expect(r.dist, lessThan(1.0));
      expectOut(r, 'L');
    });

    test('una casa con la puerta abierta: entra por la puerta', () {
      final ps = house(3, door: true, levels: 1);
      final doorIndex = ps.indexWhere((p) => p.type == Pieces.puerta);
      final w = solidsOf(ps, open: {doorIndex});
      final route = SolidRoute();
      final r = walk(
        small,
        w,
        f.toWorld(2, -2),
        f.toWorld(0, 3),
        route: route,
        seconds: 14,
      );
      expect(r.dist, lessThan(0.8), reason: small.name);
      expectOut(r, 'puerta');
    });

    test('la casa cerrada: no hay camino y se frena afuera', () {
      final w = solidsOf(house(3));
      final route = SolidRoute();
      final r = walk(
        s,
        w,
        f.toWorld(0, -1.5),
        f.toWorld(0, 3),
        route: route,
        seconds: 6,
      );
      expect(route.noPath, isTrue);
      expect(r.dist, greaterThan(1.5 * c));
      expectOut(r, 'cerrada');
    });

    test('sin nada en el medio va derecho y no arma camino', () {
      final route = SolidRoute();
      final r = walk(
        s,
        solidsOf(wallX(20, 0, 1)),
        f.toWorld(0, 0),
        f.toWorld(0, 5),
        route: route,
        seconds: 6,
      );
      expect(route.path, isNull);
      expect(r.dist, lessThan(0.8));
    });
  });
}
