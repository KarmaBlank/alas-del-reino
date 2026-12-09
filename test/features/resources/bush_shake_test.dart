import 'package:alas_del_reino/features/inventory/domain/item_catalog.dart';
import 'package:alas_del_reino/features/resources/domain/chopping.dart';
import 'package:alas_del_reino/features/resources/domain/resource_nodes.dart';
import 'package:alas_del_reino/features/resources/domain/world_authority.dart';
import 'package:alas_del_reino/features/resources/domain/world_changes.dart';
import 'package:alas_del_reino/features/scenery/data/plant_generator.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// Sacudir arbustos da ramas (`recursos.md` §5.7, 2026-12-09).

ResourceNode _bush({int id = 41, bool berries = false, bool dry = false}) =>
    ResourceNode(
      id: id,
      kind: NodeKind.bush,
      base: Vector3(0, 100, 0),
      up: Vector3(0, 1, 0),
      height: 0.4,
      species: dry ? ResourceNode.drySpecies : PlantKind.roundBush.index + 1,
      hasBerries: berries,
    );

Map<String, Object?> _shake(ResourceNode n) =>
    {'k': 'tomar', 'n': n.id, 'node': nodeJson(n)};

Map<String, Object?> _hit(ResourceNode n) =>
    {'k': 'golpe', 'n': n.id, 'a': 0.0, 'd': 1.0, 'node': nodeJson(n)};

/// Juega un pedido como el anfitrión: decide y aplica a [worlds].
Map<String, int> _play(WorldAuthority a, Map<String, Object?> req, double t,
    {String me = 'yo', List<WorldChanges> also = const []}) {
  final gained = <String, int>{};
  for (final c in a.handle({...req, 'j': me}, t)) {
    a.world.apply(c, me: me).forEach((k, v) => gained[k] = (gained[k] ?? 0) + v);
    for (final w in also) {
      w.apply(c, me: 'otro');
    }
  }
  return gained;
}

void main() {
  test('el de rama seca es la especie que marca la escenografía', () {
    expect(ResourceNode.drySpecies, PlantKind.dryBush.index + 1);
    expect(_bush(dry: true).isDryBush, isTrue);
    expect(_bush().isDryBush, isFalse);
  });

  test('un arbusto sin bayas da 1–2 palos y nada más hasta el otro día', () {
    final w = WorldChanges();
    final a = WorldAuthority(w);
    final n = _bush();
    final got = _play(a, _shake(n), 10);
    expect(got.keys, [Items.palo]);
    expect(got[Items.palo], inInclusiveRange(1, 2));
    // Ya sacudido: no da nada, ni a otro jugador.
    expect(_play(a, _shake(n), 20), isEmpty);
    expect(_play(a, _shake(n), 20, me: 'ana'), isEmpty);
    expect(w.canShake(n.id, 10 + ChopTuning.day - 1), isFalse);
    // Al día vuelve a dar, y el arbusto nunca desaparece.
    expect(w.presenceOf(n.id, 30).show, NodeShow.present);
    expect(_play(a, _shake(n), 10 + ChopTuning.day)[Items.palo],
        inInclusiveRange(1, 2));
  });

  test('con bayas da bayas y palos', () {
    final a = WorldAuthority(WorldChanges());
    final got = _play(a, _shake(_bush(berries: true)), 0);
    expect(got[Items.baya], Yields.berriesPerShake);
    expect(got[Items.palo], inInclusiveRange(1, 2));
  });

  test('el de rama seca da más palos', () {
    for (var id = 1; id < 60; id++) {
      final a = WorldAuthority(WorldChanges());
      final got = _play(a, _shake(_bush(id: id, dry: true)), 0);
      expect(got[Items.palo], inInclusiveRange(2, 3));
    }
    var dry = 0, round = 0;
    for (var id = 1; id < 200; id++) {
      dry += Yields.shakeSticks(rollOf(id, 5), dry: true);
      round += Yields.shakeSticks(rollOf(id, 5));
    }
    expect(dry, round + 199);
  });

  test('un golpe lo sacude; el segundo lo corta (y arranca el seco)', () {
    final w = WorldChanges();
    final a = WorldAuthority(w);
    final n = _bush(berries: true);
    final first = _play(a, _hit(n), 0);
    expect(first[Items.baya], Yields.berriesPerShake);
    expect(first[Items.palo], inInclusiveRange(1, 2));
    // El corte ya no repite las bayas que soltó la sacudida.
    final cut = _play(a, _hit(n), 1);
    expect(cut[Items.baya], isNull);
    expect(cut[Items.palo], inInclusiveRange(1, 2));
    expect(cut[Items.hoja], inInclusiveRange(2, 3));
    expect(w.presenceOf(n.id, 2).show, NodeShow.gone);
    expect(w.presenceOf(n.id, 1 + ChopTuning.day).show, NodeShow.present);

    final w2 = WorldChanges();
    final a2 = WorldAuthority(w2);
    final dry = _bush(id: 42, dry: true);
    _play(a2, _hit(dry), 0);
    final pulled = _play(a2, _hit(dry), 1);
    expect(pulled[Items.palo], inInclusiveRange(3, 4));
    expect(pulled[Items.hoja] ?? 0, inInclusiveRange(0, 1));
  });

  test('la sacudida se guarda y le llega igual a un invitado', () {
    final w = WorldChanges();
    final guest = WorldChanges();
    final a = WorldAuthority(w);
    final n = _bush();
    _play(a, _shake(n), 5, also: [guest]);
    final back = WorldChanges()..loadJson(w.toJson(6));
    for (final x in [w, guest, back]) {
      expect(x.canShake(n.id, 6), isFalse);
      expect(x.canShake(n.id, 5 + ChopTuning.day), isTrue);
    }
  });
}
