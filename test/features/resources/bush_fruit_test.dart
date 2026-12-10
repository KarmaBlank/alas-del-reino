import 'package:alas_del_reino/features/resources/domain/chopping.dart';
import 'package:alas_del_reino/features/resources/domain/resource_nodes.dart';
import 'package:alas_del_reino/features/resources/domain/world_authority.dart';
import 'package:alas_del_reino/features/resources/domain/world_changes.dart';
import 'package:alas_del_reino/features/scenery/data/plant_generator.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// La fruta del arbusto se ve o no (`recursos.md` §5.7.1, 2026-12-09):
/// al sacudirlo se va con un fundido rápido y vuelve al día siguiente.

final _node = ResourceNode(
  id: 77,
  kind: NodeKind.bush,
  base: Vector3(0, 100, 0),
  up: Vector3(0, 1, 0),
  height: 0.4,
  species: PlantKind.berryBush.index + 1,
  hasBerries: true,
);

/// Sacude [_node] como el anfitrión en [t] y aplica en [worlds].
void _shake(WorldAuthority a, double t, List<WorldChanges> worlds) {
  for (final c in a.handle(
      {'k': 'tomar', 'n': _node.id, 'node': nodeJson(_node), 'j': 'yo'}, t)) {
    for (final w in worlds) {
      w.apply(c, me: 'yo');
    }
  }
}

void main() {
  const out = ChopTuning.berryFadeOut, back = ChopTuning.berryFadeIn;
  const day = ChopTuning.smallRegrow;

  test('sin sacudir, la fruta se ve entera', () {
    expect(WorldChanges().berriesShown(_node.id, 1234), 1);
  });

  test('al sacudir se va con un fundido rápido y queda sin fruta', () {
    final w = WorldChanges();
    _shake(WorldAuthority(w), 50, [w]);
    expect(w.berriesShown(_node.id, 50), 1);
    final mid = w.berriesShown(_node.id, 50 + out / 2);
    expect(mid, closeTo(0.5, 1e-9));
    expect(w.berriesFading(_node.id, 50 + out / 2), isTrue);
    expect(out, lessThanOrEqualTo(0.5), reason: 'el fundido es rápido');
    expect(w.berriesShown(_node.id, 50 + out), 0);
    expect(w.berriesShown(_node.id, 50 + day - 1), 0);
    expect(w.berriesFading(_node.id, 50 + day - 1), isFalse);
    // Sin fruta no se puede volver a sacudir (y no hay aviso que lo diga).
    expect(w.canShake(_node.id, 50 + day - 1), isFalse);
  });

  test('vuelve al día siguiente, también con fundido', () {
    final w = WorldChanges();
    _shake(WorldAuthority(w), 50, [w]);
    expect(w.berriesShown(_node.id, 50 + day), 0);
    expect(w.canShake(_node.id, 50 + day), isTrue);
    expect(w.berriesShown(_node.id, 50 + day + back / 2), closeTo(0.5, 1e-9));
    expect(w.berriesFading(_node.id, 50 + day + back / 2), isTrue);
    expect(w.berriesShown(_node.id, 50 + day + back), 1);
  });

  test('se guarda y el invitado ve lo mismo', () {
    final host = WorldChanges(), guest = WorldChanges();
    _shake(WorldAuthority(host), 50, [host, guest]);
    final saved = WorldChanges()..loadJson(host.toJson(60));
    for (final t in <double>[50, 50.1, 60, 50 + day + 0.3, 50 + day + 5]) {
      final k = host.berriesShown(_node.id, t);
      expect(guest.berriesShown(_node.id, t), k, reason: 'invitado en $t');
      expect(saved.berriesShown(_node.id, t), k, reason: 'guardado en $t');
    }
    // Con el reloj del invitado algo atrás, se ve entera hasta su hora.
    expect(guest.berriesShown(_node.id, 49), 1);
  });

  test('la mata de bayas trae su fruta aparte de la mata', () {
    for (var v = 0; v < plantVariantsOf(PlantKind.berryBush); v++) {
      final p = buildPlant(PlantKind.berryBush, 7, v);
      expect(p.berries, isTrue);
      expect(p.berryMesh, isNotNull);
      expect(p.berryMesh!.triangleCount, greaterThan(0));
    }
    expect(buildPlant(PlantKind.roundBush, 7, 0).berryMesh, isNull);
  });
}
