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

  // Medido en el juego (2026-12-12, `--foto-flecha` con ALAS_ALCANCE=1):
  // el viajero mide ~0,5 u, la flecha sale a ~0,3 u del suelo y la cámara
  // de 3.ª persona mira 6–12° abajo; la mira toca el piso a ~2 u delante
  // del viajero. La flecha iba ahí: 0,2 / 0,6 / 1 caían a 1,1 / 1,6 /
  // 1,7 u. Esa era la causa de «siempre la misma fuerza».
  group('la mira toca el piso cerca (§5.0)', () {
    final player = Vector3(0, r + 0.12, 0);
    final eye = Vector3(0, r + 1.1, -3);
    const pitch = -0.14; // ~8° abajo
    final look = Vector3(0, math.sin(pitch), math.cos(pitch));
    final reach = 1.1 / math.sin(-pitch); // donde el rayo toca el piso
    final from = Vector3(0.1, r + 0.3, 0.3);
    double land(double draw, {bool old = false}) {
      final at = old
          ? eye + look * reach
          : ArrowFlight.aimPoint(
              eye: eye,
              look: look,
              player: player,
              reach: reach,
              target: false,
              maxReach: 60,
            );
      final f = ArrowFlight()
        ..shoot(from, ArrowFlight.aimFor(from, at, draw), draw);
      return fly(f)!.at.z;
    }

    test('antes: las tres tensiones caían juntas', () {
      final before = [
        for (final d in [0.2, 0.6, 1.0]) land(d, old: true),
      ];
      expect(before.reduce(math.max), lessThan(6));
    });

    test('ahora la tensión decide: floja corta, a tope lejos', () {
      final weak = land(0.2), mid = land(0.6), full = land(1);
      expect(weak, lessThan(5));
      expect(mid, greaterThan(weak * 3));
      expect(full, greaterThan(mid * 1.5));
      expect(full, greaterThan(40));
    });

    test('un blanco o el suelo lejano siguen siendo la mira', () {
      final t = ArrowFlight.aimPoint(
        eye: eye,
        look: look,
        player: player,
        reach: 4,
        target: true,
        maxReach: 60,
      );
      expect(t.distanceTo(eye + look * 4), lessThan(1e-4));
      final far = ArrowFlight.aimPoint(
        eye: eye,
        look: look,
        player: player,
        reach: 30,
        target: false,
        maxReach: 60,
      );
      expect(far.distanceTo(eye + look * 30), lessThan(1e-4));
      // Cerca y sin blanco: hacia adelante, horizontal, a 60 u.
      final flat = ArrowFlight.aimPoint(
        eye: eye,
        look: look,
        player: player,
        reach: reach,
        target: false,
        maxReach: 60,
      );
      expect((flat - eye).normalized().dot(eye.normalized()), closeTo(0, 1e-5));
      expect(flat.distanceTo(eye), closeTo(60, 1e-4));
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
