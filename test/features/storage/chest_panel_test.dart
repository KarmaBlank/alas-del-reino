import 'package:alas_del_reino/features/building/domain/build_authority.dart';
import 'package:alas_del_reino/features/building/domain/build_state.dart';
import 'package:alas_del_reino/features/building/domain/pieces.dart';
import 'package:alas_del_reino/features/inventory/domain/inventory.dart';
import 'package:alas_del_reino/features/inventory/domain/item_catalog.dart';
import 'package:alas_del_reino/features/storage/domain/storage_category.dart';
import 'package:alas_del_reino/features/storage/presentation/chest_panel.dart';
import 'package:alas_del_reino/features/storage/presentation/chest_storage.dart';
import 'package:alas_del_reino/features/storage/presentation/storage_grid.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:material_ui/material_ui.dart';
import 'package:vector_math/vector_math.dart' as vm;

/// El panel del cofre (`inventario.md` §4, §11).
class _Host implements ChestHost {
  _Host() {
    state.bases[1] = BuildBase(
      1,
      vm.Vector3(0, 100, 0),
      vm.Vector3(0, 1, 0),
      'Prueba',
    );
  }

  @override
  final BuildState state = BuildState();
  @override
  final Inventory inventory = Inventory();
  final ValueNotifier<int> rev = ValueNotifier(0);
  final List<String> said = [];
  late final BuildAuthority authority = BuildAuthority(
    state,
    campfireAt: (_) => null,
  );

  @override
  vm.Vector3 playerPos = vm.Vector3(0, 100, 0);

  @override
  int? openChestId;

  @override
  void sendRequest(Map<String, Object?> req) {
    final out = authority.handle({...req, 'j': 'yo'}, 0);
    for (final c in out) {
      final fx = state.apply(c, me: 'yo');
      fx.spent.forEach(inventory.remove);
      fx.gained.forEach(inventory.add);
    }
    rev.value++;
  }

  int place(double x, double z) {
    final before = state.pieces.keys.toSet();
    sendRequest({
      'k': 'construir',
      'b': 1,
      'o': Pieces.cofre,
      'x': x,
      'z': z,
      'h': 0.0,
      'g': 0.0,
      'inv': Pieces.of(Pieces.cofre)!.cost,
    });
    return state.pieces.keys.firstWhere((k) => !before.contains(k));
  }

  @override
  void takeFromChest(int i) {
    final s = state.chests[openChestId]?.slots[i];
    if (s == null) return;
    sendRequest({'k': 'cofre', 'c': openChestId, 'o': s.id, 'n': -s.count});
  }

  @override
  void putInChest(int i) {
    final s = inventory.slots[i];
    if (s == null) return;
    sendRequest({'k': 'cofre', 'c': openChestId, 'o': s.id, 'n': s.count});
  }

  @override
  void say(String text) => said.add(text);

  @override
  void sortBag(StorageSort key) {
    StorageQuery.sort(inventory, key, from: Inventory.hotbarSize);
    rev.value++;
  }
}

Widget _app(ChestStorage s, _Host h) => MaterialApp(
  home: Scaffold(
    body: ChestPanel(storage: s, refresh: h.rev),
  ),
);

void main() {
  for (final size in const [Size(1280, 720), Size(1920, 1080)]) {
    testWidgets('el panel se arma sin desbordes a ${size.height.round()}p', (
      tester,
    ) async {
      tester.view.physicalSize = size;
      tester.view.devicePixelRatio = 1;
      addTearDown(tester.view.reset);
      final h = _Host();
      final a = h.place(0, 0);
      h.place(0.01, 0.01); // apilado encima
      h.openChestId = a;
      h.state.chests[a]!.add(Items.madera, 40);
      h.inventory.add(Items.baya, 12);
      final s = ChestStorage(h)..opened();
      await tester.pumpWidget(_app(s, h));
      await tester.pumpAndSettle();
      expect(tester.takeException(), isNull);
      expect(find.text('Cofre'), findsWidgets);
      expect(find.text('Abajo'), findsOneWidget);
      expect(find.text('Arriba'), findsOneWidget);
      expect(find.textContaining('Nivel 1'), findsOneWidget);
    });
  }

  testWidgets('filtrar junta lo que coincide y esconde lo demás', (
    tester,
  ) async {
    tester.view.physicalSize = const Size(1920, 1080);
    tester.view.devicePixelRatio = 1;
    addTearDown(tester.view.reset);
    final h = _Host();
    final a = h.place(0, 0);
    h.openChestId = a;
    final c = h.state.chests[a]!;
    c.slots[3] = const ItemStack(Items.madera, 10);
    c.slots[17] = const ItemStack(Items.baya, 5);
    c.slots[20] = const ItemStack(Items.madera, 4);
    final s = ChestStorage(h)..opened();
    await tester.pumpWidget(_app(s, h));
    s.chestFilter.search.text = 'MADÉRA';
    await tester.pumpAndSettle();
    final chestCells = find.descendant(
      of: find.byType(StorageGrid).first,
      matching: find.byType(StorageCell),
    );
    final cells = tester.widgetList<StorageCell>(chestCells).toList();
    // Las dos maderas primero, juntas; las bayas no se dibujan.
    final full = cells.where((x) => x.stack != null).toList();
    expect(full.map((x) => x.stack!.id), [Items.madera, Items.madera]);
    expect(cells.indexOf(full[0]), lessThan(cells.indexOf(full[1])));
    expect(cells.take(2).every((x) => x.stack != null), isTrue);
    // La grilla no cambia de tamaño.
    expect(cells.length, c.size);
    // Las flechas van por lo que se ve.
    s.focus = 3;
    s.move(1, 0);
    expect(s.focus, 20);
    // Sin filtro todo vuelve.
    s.chestFilter.clear();
    await tester.pumpAndSettle();
    expect(
      tester
          .widgetList<StorageCell>(chestCells)
          .where((x) => x.stack != null)
          .length,
      3,
    );
  });

  test('sin filtro se ven todas las casillas en su orden', () {
    final inv = Inventory();
    expect(StorageFilter().order(inv, from: 8), [
      for (var i = 8; i < inv.size; i++) i,
    ]);
  });

  testWidgets('la ficha cambia sin encimar la anterior', (tester) async {
    final inv = Inventory();
    inv.slots[8] = const ItemStack(Items.madera, 3);
    inv.slots[9] = const ItemStack(Items.baya, 2);
    Widget tip(int i) => MaterialApp(
      home: Scaffold(
        body: StorageTip(inv: inv, index: i),
      ),
    );
    await tester.pumpWidget(tip(8));
    await tester.pumpWidget(tip(9));
    await tester.pump(const Duration(milliseconds: 16));
    expect(find.textContaining(Items.of(Items.madera).name), findsNothing);
    expect(find.textContaining(Items.of(Items.baya).name), findsOneWidget);
  });

  test('clic pasa de un lado al otro y el teclado se mueve', () {
    final h = _Host();
    final a = h.place(0, 0);
    h.openChestId = a;
    h.inventory.slots[8] = const ItemStack(Items.madera, 20);
    final s = ChestStorage(h)..opened();
    s.tapBag(8);
    expect(h.state.chests[a]!.count(Items.madera), 20);
    expect(h.inventory.count(Items.madera), 0);
    final at = h.state.chests[a]!.slots.indexWhere((x) => x != null);
    s.tapChest(at);
    expect(h.inventory.count(Items.madera), 20);
    s.move(1, 0);
    expect(s.focus, at + 1);
    s.switchSide();
    expect(s.side, 1);
    expect(s.focus, Inventory.hotbarSize);
  });

  test('K deposita en los cofres cercanos y avisa', () {
    final h = _Host();
    final a = h.place(0, 0);
    h.state.chests[a]!.add(Items.madera, 1);
    h.inventory.slots[8] = const ItemStack(Items.madera, 20);
    h.inventory.slots[9] = const ItemStack(Items.baya, 4);
    h.inventory.slots[0] = const ItemStack(Items.hacha, 1);
    final s = ChestStorage(h);
    final plan = s.deposit();
    expect(plan.moves[a], {Items.madera: 20});
    expect(h.state.chests[a]!.count(Items.madera), 21);
    expect(h.inventory.count(Items.madera), 0);
    // Sin otro cofre, las bayas se quedan (el único es de materiales).
    expect(h.inventory.count(Items.baya), 4);
    expect(h.inventory.count(Items.hacha), 1);
    expect(h.said.last, contains('Comida'));
  });

  test('mejorar con los materiales sube a 36 casillas', () {
    final h = _Host();
    final a = h.place(0, 0);
    h.openChestId = a;
    final s = ChestStorage(h);
    expect(s.upgradeMissing, isNotEmpty);
    h.inventory
      ..add(Items.madera, 8)
      ..add(Items.cuerda, 3)
      ..add(Items.resina, 2);
    expect(s.upgradeMissing, isEmpty);
    s.upgrade();
    expect(h.state.chests[a]!.size, 36);
    expect(h.inventory.count(Items.madera), 0);
    // El 3 pide mesa de trabajo.
    expect(s.needsWorkbench, isTrue);
  });
}
