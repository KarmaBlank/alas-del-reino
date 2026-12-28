import 'package:alas_del_reino/features/guide/domain/first_tips.dart';
import 'package:alas_del_reino/features/inventory/domain/item_catalog.dart';
import 'package:flutter_test/flutter_test.dart';

TipFacts facts(Set<String> bag, {String? held, bool fighting = false}) =>
    TipFacts(has: bag.contains, held: held, fighting: fighting);

/// Los avisos de primera vez (`guia.md` §2.1).
void main() {
  test('los objetos existen, los ids no se repiten y el texto es corto', () {
    expect({for (final t in firstTips) t.id}.length, firstTips.length);
    final known = {for (final d in Items.all) d.id};
    for (final t in firstTips) {
      expect(known.containsAll(t.items), isTrue, reason: '${t.id} ${t.items}');
      expect(t.items.isNotEmpty || t.when != null, isTrue, reason: t.id);
      expect(t.body.length, lessThanOrEqualTo(170), reason: t.id);
      expect(t.keys, isNotEmpty, reason: t.id);
    }
  });

  test('al tomar el hacha en la mano, avisa enseguida y una sola vez', () {
    final q = FirstTips();
    final f = facts({'hacha_piedra'}, held: 'hacha_piedra');
    expect(q.update(f, 0.25), isTrue);
    expect(q.current!.id, 'hacha');
    for (var t = 0.0; t < 60; t += 0.25) {
      q.update(f, 0.25);
    }
    expect(q.current, isNull);
    // La de hierro no lo repite.
    q.update(facts({'hacha_hierro'}, held: 'hacha_hierro'), 0.25);
    expect(q.current, isNull);
  });

  test('en la mochila avisa a los 5 s, de a uno y con pausa', () {
    final q = FirstTips();
    final f = facts({'pico_piedra', 'espada'});
    q.update(f, 4);
    expect(q.current, isNull);
    q.update(f, 1);
    expect(q.current!.id, 'espada');
    q.update(f, FirstTips.showFor);
    expect(q.current, isNull);
    q.update(f, FirstTips.pause - 0.5);
    expect(q.current, isNull);
    q.update(f, 0.5);
    expect(q.current!.id, 'pico');
  });

  test('en una pelea solo salen los de pelear', () {
    final q = FirstTips();
    q.update(facts({'hacha_piedra'}, held: 'hacha_piedra'), 0.25);
    expect(q.current!.id, 'hacha');
    final f = facts({'pico_piedra'}, held: 'pico_piedra', fighting: true);
    q.update(f, 0.25);
    expect(q.current, isNull);
    q.update(f, 0.25);
    expect(q.current!.id, 'pelea');
    q
      ..update(f, FirstTips.showFor)
      ..update(f, 30);
    expect(q.current, isNull);
  });

  test('oculta o de una partida vieja: lo que hay cuenta como visto', () {
    final old = FirstTips(prime: true);
    expect(old.update(facts({'espada'}), 0.25), isTrue);
    expect(old.seen, {'espada'});
    expect(old.current, isNull);
    // Lo nuevo de después sí avisa.
    old.update(facts({'espada', 'cana'}, held: 'cana'), 0.25);
    expect(old.current!.id, 'cana');
    final hidden = FirstTips()..update(facts({'cana'}), 1, silent: true);
    expect(hidden.seen, {'cana'});
  });

  test('con otra tarjeta en su lugar, espera', () {
    final q = FirstTips();
    final f = facts({'cana'}, held: 'cana');
    expect(q.update(f, 10, blocked: true), isFalse);
    q.update(f, 0.25);
    expect(q.current!.id, 'cana');
  });
}
