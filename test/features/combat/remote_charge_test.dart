import 'package:alas_del_reino/features/combat/domain/remote_charge.dart';
import 'package:flutter_test/flutter_test.dart';

/// `combate.md` §18.33: los demás ven la carga de tu hechizo.
void main() {
  test('quien carga manda al empezar, a 5 Hz y uno al soltar', () {
    final s = ChargeSender();
    expect(s.tick(0.016, null, 0), isNull);
    final first = s.tick(0.016, 'fuego', 0.1);
    expect(first, {'k': 'f7carga', 's': 'fuego', 'c': 0.1});
    var sent = 0;
    for (var i = 0; i < 60; i++) {
      if (s.tick(1 / 60, 'fuego', i / 60) != null) sent++;
    }
    expect(sent, inInclusiveRange(4, 6));
    expect(s.tick(0.016, null, 0), {'k': 'f7carga'});
    expect(s.tick(0.016, null, 0), isNull);
  });

  test('cambiar de hechizo se manda enseguida', () {
    final s = ChargeSender()..tick(0.016, 'fuego', 0.2);
    expect(s.tick(0.016, 'hielo', 0.2)?['s'], 'hielo');
  });

  test('los demás la ven, la sueltan y se apaga sola si se corta', () {
    final r = RemoteCharges();
    r.apply(2, RemoteCharges.message('rayo', 0.5), 10);
    expect(r.active(10.1).single,
        (from: 2, spell: 'rayo', charge: 0.5));
    r.apply(2, RemoteCharges.message(null, 0), 10.2);
    expect(r.active(10.2), isEmpty);
    r.apply(3, RemoteCharges.message('agua', 2), 11);
    expect(r.active(11).single.charge, 1);
    expect(r.active(11 + RemoteCharges.stale + 0.01), isEmpty);
  });

  test('el mensaje es chico', () {
    final m = RemoteCharges.message('fuego', 0.123456);
    expect(m['c'], 0.12);
    expect(m.toString().length, lessThan(40));
  });
}
