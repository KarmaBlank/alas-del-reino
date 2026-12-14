import 'package:alas_del_reino/core/ui/typing_guard.dart';
import 'package:alas_del_reino/core/ui/ui_tokens.dart';
import 'package:alas_del_reino/features/inventory/domain/item_catalog.dart';
import 'package:alas_del_reino/features/inventory/domain/recipe_search.dart';
import 'package:alas_del_reino/features/inventory/domain/recipes.dart';
import 'package:alas_del_reino/features/inventory/presentation/recipe_list.dart';
import 'package:flutter/gestures.dart';
import 'package:flutter/services.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:material_ui/material_ui.dart';

/// El buscador y la lista de recetas (`inventario.md` §2.1).
void main() {
  final all = Recipes.all;

  group('Filtro', () {
    test('vacío: todas, en su orden', () {
      expect(RecipeSearch.filter(all, ''), same(all));
      expect(RecipeSearch.filter(all, '   '), same(all));
    });

    test('sin mayúsculas ni tildes', () {
      final a = RecipeSearch.filter(all, 'pedernal');
      expect(a, isNotEmpty);
      expect(RecipeSearch.filter(all, 'PEDERNAL'), a);
      expect(RecipeSearch.filter(all, 'Pédernal'), a);
    });

    test('por ingrediente: «palo» trae todo lo que usa palos', () {
      final usesStick = [
        for (final r in all)
          if (r.ingredients.containsKey(Items.palo)) r,
      ];
      expect(usesStick, isNotEmpty);
      final found = RecipeSearch.filter(all, 'palo');
      for (final r in usesStick) {
        expect(found, contains(r), reason: Items.of(r.result).name);
      }
    });

    test('por nombre de lo que se fabrica', () {
      final r = all.first;
      final name = Items.of(r.result).name;
      expect(RecipeSearch.filter(all, name.toLowerCase()), contains(r));
    });

    test('todas las palabras tienen que estar', () {
      expect(RecipeSearch.filter(all, 'palo zzzz'), isEmpty);
    });
  });

  group('Campo y teclado', () {
    late TextEditingController query;
    late List<LogicalKeyboardKey> reachedGame;

    // Como `world_page`: un Focus del juego arriba que, si se está
    // escribiendo (TypingGuard), deja pasar todo sin actuar.
    Widget app() {
      final game = FocusNode(debugLabel: 'juego');
      return MaterialApp(
        home: Focus(
          focusNode: game,
          autofocus: true,
          onKeyEvent: (node, e) {
            if (TypingGuard.typingIn(except: game) != null) {
              return KeyEventResult.ignored;
            }
            if (e is KeyDownEvent) reachedGame.add(e.logicalKey);
            return KeyEventResult.handled;
          },
          child: Scaffold(
            body: SizedBox(
              width: 320,
              child: Column(
                children: [
                  RecipeSearchField(controller: query),
                  Expanded(
                    child: HintedScrollList(
                      itemCount: 40,
                      itemBuilder: (_, i) =>
                          SizedBox(height: 30, child: Text('Receta $i')),
                    ),
                  ),
                ],
              ),
            ),
          ),
        ),
      );
    }

    setUp(() {
      query = TextEditingController();
      reachedGame = [];
      UiScale.user = 1;
    });

    testWidgets('escribiendo, las teclas no llegan al juego', (t) async {
      await t.pumpWidget(app());
      await t.sendKeyEvent(LogicalKeyboardKey.keyW);
      expect(reachedGame, [LogicalKeyboardKey.keyW]); // sin escribir, sí
      reachedGame.clear();
      await t.tap(find.byType(TextField));
      await t.enterText(find.byType(TextField), 'palo');
      for (final key in [
        LogicalKeyboardKey.keyW,
        LogicalKeyboardKey.keyE,
        LogicalKeyboardKey.tab,
        LogicalKeyboardKey.space,
        LogicalKeyboardKey.keyQ,
      ]) {
        await t.sendKeyEvent(key);
      }
      expect(reachedGame, isEmpty);
      expect(query.text, 'palo');
    });

    testWidgets('Esc limpia; otro Esc suelta el campo', (t) async {
      await t.pumpWidget(app());
      await t.tap(find.byType(TextField));
      await t.enterText(find.byType(TextField), 'palo');
      await t.sendKeyEvent(LogicalKeyboardKey.escape);
      expect(query.text, isEmpty);
      expect(TypingGuard.typingIn(), isNotNull); // sigue escribiendo
      expect(reachedGame, isEmpty);
      await t.sendKeyEvent(LogicalKeyboardKey.escape);
      expect(TypingGuard.typingIn(), isNull);
    });

    testWidgets('la X limpia', (t) async {
      await t.pumpWidget(app());
      await t.enterText(find.byType(TextField), 'pedernal');
      await t.pump();
      await t.tap(find.byTooltip('Limpiar (Esc)'));
      await t.pump();
      expect(query.text, isEmpty);
      expect(find.byTooltip('Limpiar (Esc)'), findsNothing);
    });

    testWidgets('barra siempre a la vista y se baja con la rueda', (t) async {
      await t.pumpWidget(app());
      final bar = t.widget<RawScrollbar>(find.byType(RawScrollbar));
      expect(bar.thumbVisibility, isTrue);
      expect(bar.trackVisibility, isTrue);
      expect(find.text('Receta 0'), findsOneWidget);
      final list = t.getCenter(find.byType(ListView));
      final mouse = await t.createGesture(kind: PointerDeviceKind.mouse);
      await mouse.addPointer(location: list);
      await t.sendEventToBinding(
        PointerScrollEvent(position: list, scrollDelta: const Offset(0, 600)),
      );
      await t.pumpAndSettle();
      expect(find.text('Receta 0'), findsNothing);
    });

    testWidgets('arrastrando con el mouse también baja', (t) async {
      await t.pumpWidget(app());
      final list = t.getCenter(find.byType(ListView));
      await t.dragFrom(
        list,
        const Offset(0, -300),
        kind: PointerDeviceKind.mouse,
      );
      await t.pumpAndSettle();
      expect(find.text('Receta 0'), findsNothing);
    });
  });
}
