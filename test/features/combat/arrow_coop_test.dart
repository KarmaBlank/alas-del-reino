import 'dart:convert';

import 'package:alas_del_reino/features/combat/domain/bow.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// `combate.md` §18.30 y `coop.md`: las flechas por el coop. Quien dispara
/// manda la flecha; los demás la simulan con la misma física. Planeta de
/// prueba de radio 1000.
void main() {
  const r = 1000.0, dt = 1 / 60;
  double ground(Vector3 _) => r;

  /// El mensaje por la red: JSON de ida y vuelta.
  Map<String, Object?> wire(Map<String, Object?> m) =>
      (jsonDecode(jsonEncode(m)) as Map).cast<String, Object?>();

  /// Un tronco en x ∈ [9,5; 10] (madera).
  ArrowSolid? trunk(Vector3 a, Vector3 b) {
    if (a.x < 9.5 && b.x >= 9.5) {
      return (t: (9.5 - a.x) / (b.x - a.x), surface: ArrowSurface.wood);
    }
    return null;
  }

  List<ArrowHit> run(ArrowFlight f, double secs) {
    final hits = <ArrowHit>[];
    for (var t = 0.0; t < secs; t += dt) {
      hits.addAll(f.step(dt, ground: ground, solid: trunk));
    }
    return hits;
  }

  test('la flecha va y vuelve por la red sin cambiar', () {
    final f = ArrowFlight();
    final a = f.shoot(Vector3(0, r + 1, 0), Vector3(1, 0.2, 0.1), 0.7)
      ..burning = true;
    final b = Arrow.fromJson(wire({...a.toJson(), 'o': '5'}));
    expect(b.id, a.id);
    expect(b.owner, '5');
    expect(b.draw, a.draw);
    expect(b.gravity, a.gravity);
    expect(b.burning, isTrue);
    expect(b.position.distanceTo(a.position), lessThan(1e-9));
    expect(b.velocity.distanceTo(a.velocity), lessThan(1e-9));
  });

  test('dos jugadores con el mismo mensaje ven el mismo vuelo y el mismo final',
      () {
    final shooter = ArrowFlight();
    final other = ArrowFlight();
    final a = shooter.shoot(Vector3(0, r + 0.2, 0), Vector3(1, 0.05, 0), 1);
    other.adopt(Arrow.fromJson(wire({...a.toJson(), 'o': '1'})));
    for (var i = 0; i < 20; i++) {
      shooter.step(dt, ground: ground, solid: trunk);
      other.step(dt, ground: ground, solid: trunk);
      if (shooter.arrows.isEmpty) break;
      expect(other.arrows.single.position.distanceTo(a.position),
          lessThan(1e-9));
    }
    final h1 = run(shooter, 2), h2 = run(other, 2);
    expect(h1.single.surface, ArrowSurface.wood);
    expect(h2.single.surface, ArrowSurface.wood);
    expect(h2.single.at.distanceTo(h1.single.at), lessThan(1e-9));
    // Clavada en el tronco para los dos.
    expect(shooter.arrows.single.lodged, isTrue);
    expect(other.arrows.single.lodged, isTrue);
  });

  test('el final de quien disparó manda: clavada o se acabó', () {
    final other = ArrowFlight();
    final a = Arrow(3, '1', Vector3(0, r + 1, 0), Vector3(5, 0, 0), 0.5, 7);
    other.adopt(a);
    // Allá quedó clavada en madera: aquí también, en el mismo lugar.
    final lodged = Arrow(3, '1', Vector3(9.5, r + 1, 0), Vector3(5, 0, 0),
        0.5, 7)
      ..stuck = true;
    other.adopt(Arrow.fromJson(wire({...lodged.toJson(), 'o': '1'})));
    expect(other.arrows, hasLength(1));
    expect(other.arrows.single.lodged, isTrue);
    expect(other.arrows.single.position.x, 9.5);
    // Se acabó (se rompió, se hundió, cayó en tierra): se va.
    expect(other.removeAll([('1', 3)]), 1);
    expect(other.arrows, isEmpty);
  });

  test('recogerla la saca para todos', () {
    final mine = ArrowFlight(), theirs = ArrowFlight();
    for (final f in [mine, theirs]) {
      f.adopt(Arrow(1, '2', Vector3(0, r + 0.3, 0), Vector3(1, 0, 0), 1, 7)
        ..stuck = true);
      f.adopt(Arrow(1, '', Vector3(5, r + 0.3, 0), Vector3(1, 0, 0), 1, 7)
        ..stuck = true);
    }
    final got = mine.pickedNear(Vector3(0, r + 0.3, 0), 0.9);
    expect(got, [('2', 1)]);
    // El mensaje `f7recoge` lleva dueño e id; el otro la saca.
    expect(theirs.removeAll(got), 1);
    expect(theirs.arrows.single.owner, '');
    expect(mine.arrows.single.owner, '');
  });

  test('las clavadas se guardan con el mundo y vuelven', () {
    final f = ArrowFlight();
    f.adopt(Arrow(4, '7', Vector3(1, r, 0), Vector3(1, 0, 0), 0.8, 7)
      ..stuck = true
      ..stuckAge = 30);
    f.shoot(Vector3(0, r + 1, 0), Vector3(1, 0, 0), 1); // en vuelo: no
    final saved = jsonDecode(jsonEncode(f.toJson())) as List;
    expect(saved, hasLength(1));
    final g = ArrowFlight()..loadJson(saved);
    final a = g.arrows.single;
    expect((a.owner, a.id, a.lodged, a.stuckAge), ('7', 4, true, 30.0));
    // Las nuevas no chocan con las cargadas.
    expect(g.shoot(Vector3(0, r + 1, 0), Vector3(1, 0, 0), 1).id,
        greaterThan(4));
  });
}
