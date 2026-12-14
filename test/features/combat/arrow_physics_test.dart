import 'dart:math' as math;

import 'package:alas_del_reino/features/combat/domain/bow.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// `combate.md` §18.30: la flecha con física y lo que le pasa según dónde
/// cae. Planeta de prueba de radio 1000, suelo liso.
void main() {
  const r = 1000.0, dt = 1 / 60;
  double ground(Vector3 _) => r;

  /// Vuela hasta tocar algo (o 20 s); devuelve el primer golpe.
  ArrowHit? fly(
    ArrowFlight f, {
    ArrowSurface Function(Vector3 dir)? kind,
    ArrowSolid? Function(Vector3 a, Vector3 b)? solid,
    List<ArrowTarget> targets = const [],
    List<ArrowFire> fires = const [],
    void Function(Arrow a)? watch,
  }) {
    for (var i = 0; i < 20 * 60; i++) {
      if (watch != null && f.arrows.isNotEmpty) watch(f.arrows.first);
      final hits = f.step(
        dt,
        ground: ground,
        groundKind: kind,
        solid: solid,
        targets: targets,
        fires: fires,
      );
      if (hits.isNotEmpty) return hits.first;
    }
    return null;
  }

  test('hacia arriba sube, se frena y vuelve a caer', () {
    final f = ArrowFlight();
    final from = Vector3(0, r + 1, 0);
    f.shoot(from, Vector3(0, 1, 0), 1);
    var top = 0.0;
    final hit = fly(
      f,
      watch: (a) {
        top = a.position.y > top ? a.position.y : top;
      },
    );
    expect(hit, isNotNull, reason: 'vuelve al suelo antes de 16 s');
    // v² / 2g = 50² / 14 ≈ 179 u de alto.
    expect(top - from.y, closeTo(178.6, 3));
    // Cae casi donde salió.
    expect(Vector2(hit!.at.x, hit.at.z).length, lessThan(1));
  });

  test('más tensión, más lejos', () {
    double range(double draw) {
      final f = ArrowFlight()
        ..shoot(Vector3(0, r + 1, 0), Vector3(0, 1, 1)..normalize(), draw);
      return fly(f)!.at.z;
    }

    final weak = range(0.2), mid = range(0.6), full = range(1);
    expect(weak, lessThan(mid));
    expect(mid, lessThan(full));
    // A 45° con 50 u/s: ~ v²/g = 357 u.
    expect(full, closeTo(357, 10));
  });

  // El dueño (2026-12-12): «la flecha siempre sale a la misma fuerza». Salía
  // derecho a la mira: a la altura de la mano todas caían en ~0,7 s, y ni
  // a tope llegaba a lo apuntado (§5).
  test('a tope llega a la mira y recta; floja cae corta', () {
    final from = Vector3(0, r + 1.5, 0);
    // En el suelo (el planeta de prueba es curvo).
    final mark = Vector3(0, r, 40).normalized() * r;
    double land(double draw, {bool aimed = true}) {
      final dir = aimed
          ? ArrowFlight.aimFor(from, mark, draw)
          : ((mark - from)..normalize());
      final f = ArrowFlight()..shoot(from, dir, draw);
      return fly(f)!.at.z;
    }

    final weak = land(0.2), mid = land(0.6), full = land(1);
    expect(full, closeTo(40, 2));
    expect(mid, inInclusiveRange(15, 32));
    expect(weak, lessThan(mid / 2));
    // Antes: sin compensar la caída, ni a tope llegaba.
    expect(land(1, aimed: false), lessThan(32));
    // A tope casi no sube: se lee recta (< 4° sobre la línea a la mira).
    final dir = ArrowFlight.aimFor(from, mark, 1);
    final line = (mark - from)..normalize();
    expect(dir.angleTo(line), lessThan(0.07));
  });

  // Dueño, v0.5.2: «la flecha sigue saliendo recta, no respeta a dónde
  // estoy apuntando». El parche de 7b201f2 la aplanaba cuando la mira
  // tocaba suelo cerca. Ahora siempre va a lo que cruza la mira desde el
  // ojo y sale de la mano (paralaje). A tope cae en la mira; floja, antes
  // y por el mismo rumbo (§5.0).
  group('la flecha va a la mira (§5.0)', () {
    // El viajero de pie en (0, r, 0) mirando +z; ojo de 1.ª persona a
    // 0,44 u y la flecha sale de la mano, abajo y a la derecha.
    final eye = Vector3(0, r + 0.44, 0);
    final hand = Vector3(-0.12, r + 0.3, 0.25);

    Vector3 lookAt(double pitchDeg, {double yawDeg = 0}) {
      final p = pitchDeg * math.pi / 180, y = yawDeg * math.pi / 180;
      return Vector3(
          math.sin(y) * math.cos(p), math.sin(p), math.cos(y) * math.cos(p));
    }

    /// Donde el rayo de la vista cruza el suelo liso (o null si no).
    double? groundReach(Vector3 look) {
      for (var k = 0.5; k < 200; k += 0.01) {
        if ((eye + look * k).length <= r) return k;
      }
      return null;
    }

    /// Vuela; devuelve el punto de impacto (suelo o blanco) y lo más
    /// cerca que pasó de [aim].
    (Vector3, double) shot(Vector3 aim, double draw,
        {List<ArrowTarget> targets = const []}) {
      final f = ArrowFlight()
        ..shoot(hand, ArrowFlight.aimFor(hand, aim, draw), draw);
      var closest = double.infinity;
      final h = fly(f,
          targets: targets,
          watch: (a) =>
              closest = math.min(closest, a.position.distanceTo(aim)))!;
      return (h.at, math.min(closest, h.at.distanceTo(aim)));
    }

    /// El rumbo horizontal (en grados) de [p] visto desde el viajero.
    double heading(Vector3 p) => math.atan2(p.x, p.z) * 180 / math.pi;

    test('mirando al suelo cerca (~3 u) no sale recta: cae en la mira', () {
      final look = lookAt(-8.4);
      final reach = groundReach(look)!;
      expect(reach, inInclusiveRange(2.5, 3.5));
      final aim = ArrowFlight.aimPoint(eye: eye, look: look, reach: reach);
      final (at, miss) = shot(aim, 1);
      expect(at.distanceTo(aim), lessThanOrEqualTo(0.5));
      expect(miss, lessThanOrEqualTo(0.5));
      // Antes salía horizontal y se iba lejos.
      expect(at.z, lessThan(4));
    });

    test('a un blanco a 20 u y a uno a 60 u: a tope en la mira', () {
      for (final dist in [20.0, 60.0]) {
        final c = Vector3(3, r + 0.4, dist);
        final look = (c - eye).normalized();
        final t = (key: 'b', center: c, radius: 0.5);
        final reach = (c - eye).dot(look) - 0.5;
        final aim = ArrowFlight.aimPoint(eye: eye, look: look, reach: reach);
        final (at, miss) = shot(aim, 1, targets: [t]);
        expect(miss, lessThanOrEqualTo(0.5), reason: 'a $dist u');
        expect(at.distanceTo(c), lessThanOrEqualTo(0.5 + 0.5),
            reason: 'pega al blanco a $dist u');
      }
    });

    test('hacia arriba (30°) pasa por la mira, no sale recta', () {
      final look = lookAt(30, yawDeg: 10);
      final aim = ArrowFlight.aimPoint(eye: eye, look: look, reach: 60);
      final (_, miss) = shot(aim, 1);
      expect(miss, lessThanOrEqualTo(0.5));
    });

    test('a media tensión cae corto, pero por el mismo rumbo (±3°)', () {
      final cases = [
        (lookAt(-8.4, yawDeg: -20), null),
        (lookAt(-4, yawDeg: 15), null),
        (lookAt(-2.2, yawDeg: 5), null),
        (lookAt(30, yawDeg: 10), 60.0),
      ];
      for (final (look, fixed) in cases) {
        final reach = fixed ?? groundReach(look)!;
        final aim = ArrowFlight.aimPoint(eye: eye, look: look, reach: reach);
        final (full, _) = shot(aim, 1);
        final (half, _) = shot(aim, 0.5);
        final flatAim = Vector3(aim.x, 0, aim.z).length;
        final flatHalf = Vector3(half.x, 0, half.z).length;
        if (fixed == null) {
          expect(flatHalf, lessThan(flatAim + 0.1), reason: 'corta');
          expect(full.distanceTo(aim), lessThanOrEqualTo(0.5));
        }
        expect((heading(half) - heading(aim)).abs(), lessThanOrEqualTo(3),
            reason: 'rumbo a ${heading(aim).toStringAsFixed(0)}°');
      }
    });
  });

  test('en madera se clava, se queda y se recoge', () {
    final f = ArrowFlight()..shoot(Vector3(0, r + 1, 0), Vector3(0, 0, 1), 1);
    // Un tronco a 10 u.
    ArrowSolid? trunk(Vector3 a, Vector3 b) => a.z < 10 && b.z >= 10
        ? (t: (10 - a.z) / (b.z - a.z), surface: ArrowSurface.wood)
        : null;
    final hit = fly(f, solid: trunk)!;
    expect(hit.surface, ArrowSurface.wood);
    final a = f.arrows.single;
    expect(a.lodged, isTrue);
    expect(a.position.z, closeTo(10 + ArrowFlight.woodBite, 0.01));
    // Pasan 5 minutos: sigue ahí.
    for (var i = 0; i < 300; i++) {
      f.step(1, ground: ground, solid: trunk);
    }
    expect(f.arrows, hasLength(1));
    // Lejos no se recoge; al pasar al lado, sí.
    expect(f.pickNear(Vector3(0, r + 1, 5), 0.9), 0);
    expect(f.pickNear(Vector3(0, r + 1, 9.5), 0.9), 1);
    expect(f.arrows, isEmpty);
  });

  test('en piedra se rompe; en tierra cae; en agua se hunde', () {
    for (final s in [
      ArrowSurface.stone,
      ArrowSurface.soil,
      ArrowSurface.water,
    ]) {
      final f = ArrowFlight()
        ..shoot(Vector3(0, r + 1, 0), Vector3(0, 0, 1), 0.5);
      final hit = fly(f, kind: (_) => s)!;
      expect(hit.surface, s);
      expect(hit.key, isNull);
      expect(f.arrows, isEmpty, reason: '$s');
    }
    // Una piedra de por medio también la rompe.
    final f = ArrowFlight()..shoot(Vector3(0, r + 1, 0), Vector3(0, 0, 1), 1);
    final hit = fly(
      f,
      solid: (a, b) => a.z < 5 && b.z >= 5
          ? (t: (5 - a.z) / (b.z - a.z), surface: ArrowSurface.stone)
          : null,
    )!;
    expect(hit.surface, ArrowSurface.stone);
    expect(hit.at.z, closeTo(5, 0.01));
    expect(f.arrows, isEmpty);
  });

  test('la criatura de delante del árbol se lleva la flecha', () {
    final f = ArrowFlight()..shoot(Vector3(0, r + 1, 0), Vector3(0, 0, 1), 1);
    final hit = fly(
      f,
      targets: [(key: 'w', center: Vector3(0, r + 1, 6), radius: 0.5)],
      solid: (a, b) => a.z < 10 && b.z >= 10
          ? (t: (10 - a.z) / (b.z - a.z), surface: ArrowSurface.wood)
          : null,
    )!;
    expect(hit.key, 'w');
    expect(hit.surface, isNull);
  });

  test('al pasar por fuego se prende y llega encendida', () {
    final f = ArrowFlight()..shoot(Vector3(0, r + 1, 0), Vector3(0, 0, 1), 1);
    final hit = fly(f, fires: [(center: Vector3(0, r + 1, 3), radius: 0.35)])!;
    expect(hit.burning, isTrue);
    final g = ArrowFlight()..shoot(Vector3(0, r + 1, 0), Vector3(0, 0, 1), 1);
    final miss = fly(g, fires: [(center: Vector3(2, r + 1, 3), radius: 0.35)])!;
    expect(miss.burning, isFalse);
  });

  test('las clavadas en madera se guardan y vuelven igual', () {
    final f = ArrowFlight()..shoot(Vector3(0, r + 1, 0), Vector3(0, 0, 1), 1);
    fly(
      f,
      solid: (a, b) => a.z < 4 && b.z >= 4
          ? (t: (4 - a.z) / (b.z - a.z), surface: ArrowSurface.wood)
          : null,
    );
    final json = f.toJson();
    expect(json, hasLength(1));
    final g = ArrowFlight()..loadJson(json);
    final a = f.arrows.single, b = g.arrows.single;
    expect(b.lodged, isTrue);
    expect(b.position.distanceTo(a.position), lessThan(1e-6));
    expect(
      b.velocity.normalized().dot(a.velocity.normalized()),
      closeTo(1, 1e-6),
    );
    // Una nueva no repite el id.
    expect(
      g.shoot(Vector3(0, r + 1, 0), Vector3(0, 0, 1), 1).id,
      greaterThan(b.id),
    );
  });

  // Los lagos y canales de celdas (`water.md` §12) paran la flecha.
  test('un lago de celdas la para: se hunde donde entra', () {
    // Agua de celdas a partir de z = 6, hasta 0,5 u sobre el suelo.
    bool wet(Vector3 p) => p.z >= 6 && p.length < r + 0.5;
    final f = ArrowFlight()
      ..shoot(Vector3(0, r + 0.45, 0), Vector3(0, 0, 1), 0.5);
    final hit = fly(
      f,
      solid: (a, b) {
        final t = ArrowWater.firstWet(a, b, wet);
        return t == null ? null : (t: t, surface: ArrowSurface.water);
      },
    )!;
    expect(hit.surface, ArrowSurface.water);
    expect(hit.at.z, inInclusiveRange(6, 6.8));
    expect(f.arrows, isEmpty);
  });

  test('si ya iba dentro del agua no la para el tramo', () {
    expect(
      ArrowWater.firstWet(Vector3.zero(), Vector3(0, 0, 1), (_) => true),
      isNull,
    );
    expect(
      ArrowWater.firstWet(Vector3.zero(), Vector3(0, 0, 1), (p) => p.z > 0.6),
      closeTo(4 / ArrowWater.samples, 1e-9),
    );
  });
}
