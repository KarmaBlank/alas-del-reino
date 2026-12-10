import 'dart:convert';

import 'package:alas_del_reino/features/fire/domain/fire_field.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// `fuego.md` §6: en el coop manda el anfitrión. Él simula y manda lo que
/// prende y se apaga; los invitados lo aplican y quedan iguales.
void main() {
  const r = 1000.0;
  Vector3 toGround(Vector3 p) => p.normalized()..scale(r);
  final origin = Vector3(0, r, 0);

  FireField field({bool follower = false}) => FireField(
      seed: 3, fuelAt: (_) => FireFuel.dryGrass, toGround: toGround)
    ..follower = follower;

  /// El mensaje `f8fuego` por la red (JSON de ida y vuelta).
  Map<String, Object?> wire(FireField host) =>
      (jsonDecode(jsonEncode({'s': host.step, 'e': host.takeEvents()}))
              as Map)
          .cast<String, Object?>();

  Set<int> keys(Map<int, Object?> m) => m.keys.toSet();

  test('dos invitados con los mismos mensajes terminan como el anfitrión',
      () {
    final host = field();
    final a = field(follower: true), b = field(follower: true);
    expect(host.ignite(origin), isTrue);
    for (var t = 0; t < 400; t++) {
      host.update(0.1);
      a.update(0.1);
      b.update(0.1);
      final m = wire(host);
      if ((m['e'] as List).isEmpty) continue;
      for (final g in [a, b]) {
        g.applyEvents(m['e'] as List, (m['s'] as num).toInt());
      }
      expect(keys(a.burning), keys(host.burning));
      expect(keys(b.burning), keys(a.burning));
    }
    expect(keys(host.burned), isNotEmpty);
    expect(keys(a.burned), keys(host.burned));
    expect(keys(b.burned), keys(host.burned));
  });

  test('el invitado no propaga ni apaga por su cuenta', () {
    final g = field(follower: true);
    g.applyEvents([
      [0, FireField.keyOf(origin), origin.x, origin.y, origin.z,
        FireFuel.dryGrass.index, 6.0, 0],
    ], 1);
    for (var t = 0; t < 200; t++) {
      g.update(0.1);
    }
    expect(g.burning, hasLength(1));
    expect(g.burned, isEmpty);
    // 20 s a pasos de 0,25 s.
    expect(g.step, greaterThanOrEqualTo(80));
  });

  test('el fuego se guarda con el mundo y vuelve igual', () {
    final host = field();
    host.ignite(origin);
    for (var t = 0; t < 60; t++) {
      host.update(0.1);
    }
    final saved =
        (jsonDecode(jsonEncode(host.toJson())) as Map).cast<String, Object?>();
    final back = field()..loadJson(saved);
    expect(back.step, host.step);
    expect(keys(back.burning), keys(host.burning));
    expect(keys(back.burned), keys(host.burned));
    back.reset();
    expect(back.burning.isEmpty && back.burned.isEmpty, isTrue);
  });
}
