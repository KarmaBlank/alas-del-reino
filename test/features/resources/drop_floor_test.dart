import 'dart:math' as math;

import 'package:alas_del_reino/features/resources/domain/resource_nodes.dart';
import 'package:alas_del_reino/features/resources/domain/world_authority.dart';
import 'package:alas_del_reino/features/resources/domain/world_changes.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// Ningún suelto nace bajo el terreno (`recursos.md` §6.1): la copa de
/// un árbol que cae hacia la ladera apuntaba hasta 1,3 u bajo tierra.
void main() {
  const r0 = 12500.0;

  /// Un hoyo: el suelo sube 0,5 u por cada u que se aleja del árbol,
  /// hacia cualquier lado (caiga a donde caiga, cae ladera arriba).
  double slope(Vector3 d) =>
      r0 + 0.5 * math.sqrt(d.x * d.x + d.z * d.z) * r0;

  /// Tala con golpes a [cutY] un árbol de 5,4 u en la ladera y devuelve
  /// cuánto sobre el suelo quedó cada suelto.
  List<double> fell(double cutY, {required bool withFloor}) {
    final w = WorldChanges();
    final a = WorldAuthority(w, floor: withFloor ? slope : null);
    final dir = Vector3(0, 1, 0);
    final n = ResourceNode(
      id: 9,
      kind: NodeKind.tree,
      base: dir * slope(dir),
      up: dir,
      height: 5.4,
      trunkRadius: 0.16,
    );
    for (var k = 0; k < 30 && w.drops.isEmpty; k++) {
      for (final c in a.handle({
        'k': 'golpe',
        'n': n.id,
        'a': math.pi,
        'd': 1.0,
        'y': cutY,
        'node': nodeJson(n),
        'j': 'yo',
      }, k * 0.5)) {
        w.apply(c, me: 'yo');
      }
    }
    expect(w.drops, isNotEmpty, reason: 'el árbol no cayó');
    return [
      for (final d in w.drops.values)
        d.position.length - slope(d.position.normalized()),
    ];
  }

  test('la copa que cae ladera arriba nacía enterrada', () {
    // Sin suelo (como antes) algún suelto queda bajo la ladera.
    final above = fell(0.3, withFloor: false);
    expect(above.reduce(math.min), lessThan(-0.1));
  });

  for (final y in [0.05, 0.12, 0.25, 0.39, 0.5]) {
    test('talado a $y u: todo el botín nace sobre el suelo', () {
      for (final h in fell(y, withFloor: true)) {
        expect(h, greaterThanOrEqualTo(WorldAuthority.dropLift - 0.003));
      }
    });
  }

  test('lo que ya está sobre el suelo no se mueve', () {
    final a = WorldAuthority(WorldChanges(), floor: (_) => r0);
    final high = Vector3(0, r0 + 2, 0);
    expect(a.onFloor(high), high);
    final low = Vector3(0, r0 - 1, 0);
    expect(a.onFloor(low).length, closeTo(r0 + WorldAuthority.dropLift, 0.003));
  });

  test('la copa que cae ladera abajo no nace en el aire', () {
    // Un cerro: el suelo baja 0,5 u por cada u que se aleja del árbol.
    double hill(Vector3 d) =>
        r0 - 0.5 * math.sqrt(d.x * d.x + d.z * d.z) * r0;
    final w = WorldChanges();
    final a = WorldAuthority(w, floor: hill);
    final dir = Vector3(0, 1, 0);
    final n = ResourceNode(
      id: 9,
      kind: NodeKind.tree,
      base: dir * hill(dir),
      up: dir,
      height: 5.4,
      trunkRadius: 0.16,
    );
    for (var k = 0; k < 30 && w.drops.isEmpty; k++) {
      for (final c in a.handle({
        'k': 'golpe',
        'n': n.id,
        'a': math.pi,
        'd': 1.0,
        'y': 0.3,
        'node': nodeJson(n),
        'j': 'yo',
      }, k * 0.5)) {
        w.apply(c, me: 'yo');
      }
    }
    expect(w.drops, isNotEmpty);
    for (final d in w.drops.values) {
      final above = d.position.length - hill(d.position.normalized());
      // A radio 12 500 los floats dan ~0,3 mm de error.
      expect(above, closeTo(WorldAuthority.dropLift, 1e-3));
    }
  });
}
