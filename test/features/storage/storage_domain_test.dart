import 'package:alas_del_reino/features/combat/domain/combat_items.dart';
import 'package:alas_del_reino/features/inventory/domain/inventory.dart';
import 'package:alas_del_reino/features/inventory/domain/item_catalog.dart';
import 'package:alas_del_reino/features/storage/domain/chest_rules.dart';
import 'package:alas_del_reino/features/storage/domain/chest_stacks.dart';
import 'package:alas_del_reino/features/storage/domain/quick_deposit.dart';
import 'package:alas_del_reino/features/storage/domain/storage_category.dart';
import 'package:flutter_test/flutter_test.dart';

/// Inventario y cofres (`inventario.md` §11).

Inventory _bag(Map<int, ItemStack> at) {
  final inv = Inventory();
  at.forEach((i, s) => inv.slots[i] = s);
  return inv;
}

int _total(Iterable<Inventory> invs, String id) =>
    invs.fold(0, (a, inv) => a + inv.count(id));

DepositChest _chest(int id, {StorageCategory? tag, Map<String, int>? has}) {
  final inv = Inventory(size: ChestRules.slotsAt(1));
  has?.forEach(inv.add);
  return (id: id, inv: inv, meta: ChestMeta(tag: tag));
}

void main() {
  group('categorías (§2)', () {
    test('cada objeto en una', () {
      expect(StorageCategory.of(Items.madera), StorageCategory.materials);
      expect(StorageCategory.of(Items.baya), StorageCategory.food);
      expect(StorageCategory.of(Items.hacha), StorageCategory.tools);
      expect(StorageCategory.of(Items.antorcha), StorageCategory.tools);
      expect(StorageCategory.of(CombatItems.espada), StorageCategory.gear);
      expect(StorageCategory.of(CombatItems.flecha), StorageCategory.gear);
      expect(StorageCategory.of(CombatItems.escama), StorageCategory.materials);
      expect(StorageCategory.of(Items.fogata), StorageCategory.building);
    });

    test('todos los objetos del juego tienen categoría', () {
      for (final d in Items.all) {
        expect(StorageCategory.values, contains(StorageCategory.of(d.id)));
      }
    });

    test('el depósito no lleva herramientas ni equipo', () {
      expect(StorageCategory.deposits(Items.madera), isTrue);
      expect(StorageCategory.deposits(Items.hacha), isFalse);
      expect(StorageCategory.deposits(CombatItems.arco), isFalse);
    });
  });

  group('buscador (§2)', () {
    test('sin mayúsculas ni tildes, todas las palabras', () {
      expect(StorageQuery.fold('Ñandú ÁRBOL'), 'nandu arbol');
      expect(StorageQuery.matches(Items.cana, query: 'cana'), isTrue);
      expect(StorageQuery.matches(Items.cana, query: 'CAÑA pesca'), isTrue);
      expect(StorageQuery.matches(Items.cana, query: 'caña madera'), isFalse);
      expect(StorageQuery.matches(Items.baya, query: 'comida'), isTrue);
    });

    test('filtro por categoría', () {
      expect(
        StorageQuery.matches(Items.baya, filter: StorageCategory.food),
        isTrue,
      );
      expect(
        StorageQuery.matches(Items.madera, filter: StorageCategory.food),
        isFalse,
      );
    });
  });

  group('orden (§3)', () {
    test('por tipo junta pilas y no toca la barra', () {
      final inv = _bag({
        0: const ItemStack(Items.hacha, 1),
        8: const ItemStack(Items.baya, 10),
        9: const ItemStack(Items.madera, 30),
        12: const ItemStack(Items.madera, 30),
        20: const ItemStack(Items.baya, 5),
      });
      StorageQuery.sort(inv, StorageSort.type, from: Inventory.hotbarSize);
      expect(inv.slots[0], const ItemStack(Items.hacha, 1));
      expect(inv.slots[8], const ItemStack(Items.madera, 50));
      expect(inv.slots[9], const ItemStack(Items.madera, 10));
      expect(inv.slots[10], const ItemStack(Items.baya, 15));
      expect(inv.slots[11], isNull);
    });

    test('por cantidad y por nombre', () {
      final inv = Inventory(size: 24)
        ..add(Items.piedra, 3)
        ..add(Items.baya, 20)
        ..add(Items.madera, 7);
      StorageQuery.sort(inv, StorageSort.count);
      expect(inv.slots.take(3).map((s) => s!.id), [
        Items.baya,
        Items.madera,
        Items.piedra,
      ]);
      StorageQuery.sort(inv, StorageSort.name);
      expect(inv.slots.take(3).map((s) => s!.id), [
        Items.baya, // «Bayas»
        Items.madera,
        Items.piedra,
      ]);
    });
  });

  group('niveles (§6)', () {
    test('casillas y costos', () {
      expect(ChestRules.slotsAt(1), 24);
      expect(ChestRules.slotsAt(2), 36);
      expect(ChestRules.slotsAt(3), 48);
      expect(ChestRules.costTo(2), isNotEmpty);
      expect(ChestRules.costTo(4), isEmpty);
      expect(ChestRules.needsWorkbench(3), isTrue);
      expect(ChestRules.needsWorkbench(2), isFalse);
    });

    test('subir conserva todo en sus casillas', () {
      final inv = Inventory(size: 24);
      inv.slots[5] = const ItemStack(Items.madera, 40);
      inv.slots[23] = const ItemStack(Items.baya, 3);
      final big = ChestRules.resize(inv, 36);
      expect(big.size, 36);
      expect(big.slots[5], const ItemStack(Items.madera, 40));
      expect(big.slots[23], const ItemStack(Items.baya, 3));
      expect(big.slots[30], isNull);
    });

    test('meta por JSON y partida vieja', () {
      final m = ChestMeta(level: 2, tag: StorageCategory.food);
      final back = ChestMeta.fromJson(m.toJson());
      expect(back.level, 2);
      expect(back.tag, StorageCategory.food);
      final old = ChestMeta.fromJson(null);
      expect(old.level, 1);
      expect(old.tag, isNull);
      expect(ChestRules.title(back), 'Cofre de comida');
    });

    test('categoría dominante', () {
      final inv = Inventory(size: 24)
        ..add(Items.baya, 5)
        ..add(Items.madera, 20);
      expect(ChestRules.dominant(inv), StorageCategory.materials);
      expect(ChestRules.dominant(Inventory(size: 24)), isNull);
    });
  });

  group('depósito rápido (§5)', () {
    test('al que ya lo tiene, después a su tipo, después Auto vacío', () {
      final bag = _bag({
        0: const ItemStack(Items.madera, 10), // barra: no se toca
        3: const ItemStack(Items.hacha, 1),
        8: const ItemStack(Items.madera, 20),
        9: const ItemStack(Items.baya, 12),
        10: const ItemStack(Items.piedra, 15),
        11: const ItemStack(Items.hacha, 1), // herramienta: no
      });
      final food = _chest(1, tag: StorageCategory.food);
      final wood = _chest(2, has: {Items.madera: 5});
      final empty = _chest(3);
      final plan = QuickDeposit.plan(bag, [food, wood, empty]);
      // La piedra es material como la madera: va al Auto de materiales.
      expect(plan.moves[2], {Items.madera: 20, Items.piedra: 15});
      expect(plan.moves[1], {Items.baya: 12});
      expect(plan.moves[3], isNull);
      expect(plan.left, isEmpty);
      expect(plan.total, 47);
    });

    test('Auto vacío toma la categoría y no mezcla', () {
      final bag = _bag({
        8: const ItemStack(Items.baya, 5),
        9: const ItemStack(Items.madera, 5),
      });
      final a = _chest(1), b = _chest(2);
      final plan = QuickDeposit.plan(bag, [a, b]);
      expect(plan.moves[1], {Items.baya: 5});
      expect(plan.moves[2], {Items.madera: 5});
    });

    test('sin cofre para su categoría se queda en la mochila', () {
      final bag = _bag({8: const ItemStack(Items.baya, 5)});
      final wood = _chest(1, tag: StorageCategory.materials);
      final plan = QuickDeposit.plan(bag, [wood]);
      expect(plan.isEmpty, isTrue);
      expect(plan.left, {Items.baya: 5});
      expect(plan.homeless, {StorageCategory.food});
      expect(QuickDeposit.notice(plan), contains('Comida'));
    });

    test('lleno pasa al siguiente y nada se duplica', () {
      final full = _chest(1, tag: StorageCategory.materials);
      for (var i = 0; i < full.inv.size - 1; i++) {
        full.inv.slots[i] = const ItemStack(Items.piedra, 50);
      }
      final next = _chest(2, tag: StorageCategory.materials);
      final bag = _bag({
        8: const ItemStack(Items.madera, 50),
        9: const ItemStack(Items.madera, 30),
      });
      final plan = QuickDeposit.plan(bag, [full, next]);
      expect(plan.moves[1], {Items.madera: 50});
      expect(plan.moves[2], {Items.madera: 30});
      // El plan no cambia los cofres de verdad.
      expect(full.inv.count(Items.madera), 0);
      expect(_total([bag], Items.madera), 80);
    });

    test('el JSON del pedido', () {
      final bag = _bag({8: const ItemStack(Items.baya, 2)});
      final plan = QuickDeposit.plan(bag, [_chest(7)]);
      expect(plan.toJson(), {
        '7': {Items.baya: 2},
      });
    });
  });

  group('pilas (§7)', () {
    const r = 0.1, h = 0.12;
    PlacedChest at(int id, double x, double hh) =>
        (id: id, x: x, z: 0, h: hh, yaw: 0.5);

    test('apuntar encima apila con su giro', () {
      final s = ChestStacks.snap(
        [at(1, 0, 0)],
        0.05,
        0.02,
        radius: r,
        height: h,
      )!;
      expect(s.x, 0);
      expect(s.h, closeTo(h, 1e-9));
      expect(s.yaw, 0.5);
      expect(s.below, 1);
      expect(
        ChestStacks.snap([at(1, 0, 0)], 1, 0, radius: r, height: h),
        isNull,
      );
    });

    test('hasta 4 de alto', () {
      final col = [for (var i = 0; i < 4; i++) at(i + 1, 0, i * h)];
      expect(ChestStacks.snap(col, 0, 0, radius: r, height: h), isNull);
      final three = col.take(3).toList();
      expect(ChestStacks.snap(three, 0, 0, radius: r, height: h)!.below, 3);
    });

    test('columnas de abajo arriba y quién tiene otro encima', () {
      final all = [at(3, 0, 2 * h), at(1, 0, 0), at(9, 1, 0), at(2, 0, h)];
      final cols = ChestStacks.columns(all, radius: r);
      expect(cols, hasLength(2));
      expect(cols.first.map((c) => c.id), [1, 2, 3]);
      expect(ChestStacks.hasAbove(1, all, radius: r), isTrue);
      expect(ChestStacks.hasAbove(3, all, radius: r), isFalse);
      expect(ChestStacks.hasAbove(9, all, radius: r), isFalse);
    });
  });
}
