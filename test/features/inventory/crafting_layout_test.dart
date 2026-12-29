import 'dart:ui' show PointerDeviceKind;

import 'package:alas_del_reino/core/ui/ui_tokens.dart';
import 'package:alas_del_reino/features/inventory/domain/item_catalog.dart';
import 'package:alas_del_reino/features/inventory/domain/inventory.dart';
import 'package:alas_del_reino/features/inventory/domain/recipes.dart';
import 'package:alas_del_reino/features/inventory/presentation/inventory_ui.dart';
import 'package:alas_del_reino/features/inventory/presentation/recipe_list.dart';
import 'package:alas_del_reino/features/storage/domain/storage_category.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:material_ui/material_ui.dart';

/// La mochila con todas las recetas conocidas, sin juego.
class _Model implements InventoryUiModel {
  @override
  final Inventory inventory = Inventory()
    ..add('palo', 30)
    ..add('piedra', 20)
    ..add('pedernal', 10);
  @override
  final ValueNotifier<int> revision = ValueNotifier(0);
  @override
  final ValueNotifier<int> selected = ValueNotifier(0);
  @override
  final ValueNotifier<bool> open = ValueNotifier(true);
  @override
  final ValueNotifier<String?> prompt = ValueNotifier(null);
  @override
  final ValueNotifier<List<String>> toasts = ValueNotifier(const []);
  @override
  final ValueNotifier<String?> slotHint = ValueNotifier(null);
  @override
  final ValueNotifier<bool> hudVisible = ValueNotifier(true);
  @override
  final ValueNotifier<bool> barDimmed = ValueNotifier(false);
  @override
  List<Recipe> get knownRecipes => Recipes.all;
  @override
  bool nearCampfire() => false;
  @override
  bool nearWorkbench() => false;
  @override
  ({String? armor, String? trinket}) get worn => (armor: null, trinket: null);
  @override
  void craft(Recipe r) {}
  @override
  void select(int slot) {}
  @override
  void moveSlot(int from, int to) {}
  @override
  void splitSlot(int i) {}
  @override
  void quickMoveSlot(int i) {}
  @override
  void dropSlot(int i) {}
  @override
  void sortBag([StorageSort key = StorageSort.type]) {}
  @override
  void closeInventory() {}
}

/// La lista de crafteo llega al fondo del panel, alineada con la grilla
/// de la mochila, y escala con la pantalla (`inventario.md` §2.1).
void main() {
  setUp(() => UiScale.user = 1);

  for (final (name, size) in const [
    ('720p', Size(1280, 720)),
    ('1080p', Size(1920, 1080)),
    ('1440p', Size(2560, 1440)),
  ]) {
    testWidgets('$name: la lista llega al fondo de la mochila', (t) async {
      t.view.physicalSize = size;
      t.view.devicePixelRatio = 1;
      addTearDown(t.view.reset);
      await t.pumpWidget(
        MaterialApp(
          home: Scaffold(
            body: InventoryPanel(
              model: _Model(),
              commands: const Stream.empty(),
            ),
          ),
        ),
      );
      await t.pump(const Duration(seconds: 1));
      expect(t.takeException(), isNull); // sin desbordes

      final k = (size.height / 1080).clamp(0.7, 1.6);
      final crafting = t.getRect(find.byKey(const ValueKey('crafteo')));
      final list = t.getRect(find.byKey(const ValueKey('lista-recetas')));
      final legend = t.getRect(find.text('tomar / soltar'));
      // La columna de crafteo mide lo que la mochila: su fondo queda por
      // debajo de la leyenda de la grilla.
      expect(crafting.bottom, greaterThanOrEqualTo(legend.bottom));
      // Sin receta elegida, la lista llega al fondo de la columna.
      expect(list.bottom, closeTo(crafting.bottom, 1));
      // Escala con la pantalla.
      expect(crafting.width, closeTo(330 * k, 1));
      // 10–12 recetas a la vista.
      final row = t.getRect(find.byKey(const ValueKey('receta-0'))).height;
      final rows = list.height / row;
      expect(rows, inInclusiveRange(9.5, 13), reason: 'filas: $rows (fila $row, lista ${list.height}, k $k)');
      expect(find.byType(HintedScrollList), findsOneWidget);
    });
  }

  // La ficha con un texto largo ensanchaba el panel: se corría la casilla
  // de debajo del mouse, la ficha cambiaba y el panel parpadeaba.
  for (final height in const [720.0, 1080.0]) {
    testWidgets('$height: el panel no se mueve al pasar por los objetos',
        (t) async {
      t.view.physicalSize = Size(height * 16 / 9, height);
      t.view.devicePixelRatio = 1;
      addTearDown(t.view.reset);
      final model = _Model();
      final inv = model.inventory;
      await t.pumpWidget(
        MaterialApp(
          home: Scaffold(
            body: InventoryPanel(model: model, commands: const Stream.empty()),
          ),
        ),
      );
      await t.pump(const Duration(seconds: 1));
      Rect panel() => t.getRect(find.byKey(const ValueKey('crafteo')));
      final mouse = await t.createGesture(kind: PointerDeviceKind.mouse);
      await mouse.addPointer(location: Offset.zero);
      addTearDown(mouse.removePointer);
      final before = panel();
      final title = t.getRect(find.text('Mochila'));
      final at = title.bottomLeft + Offset(20 * height / 1080, 0);
      // Todos los objetos del juego, de a uno, en la casilla tocada.
      for (final id in Items.all.map((i) => i.id)) {
        inv.slots[0] = ItemStack(id, 1);
        model.revision.value++;
        await mouse.moveTo(at);
        await t.pump();
        expect(panel(), before, reason: id);
      }
      expect(t.takeException(), isNull);
    });
  }
}
