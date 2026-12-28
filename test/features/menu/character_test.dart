import 'package:alas_del_reino/core/ui/ui_tokens.dart';
import 'package:alas_del_reino/features/combat/domain/combat_items.dart';
import 'package:alas_del_reino/features/combat/domain/equipment.dart';
import 'package:alas_del_reino/features/combat/domain/weapons.dart';
import 'package:alas_del_reino/features/inventory/domain/inventory.dart';
import 'package:alas_del_reino/features/menu/domain/character_sheet.dart';
import 'package:alas_del_reino/features/menu/presentation/character_view.dart';
import 'package:alas_del_reino/features/stations/domain/tool_tiers.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:material_ui/material_ui.dart';

void main() {
  group('Hoja de personaje (ui.md §13.7)', () {
    test('cada objeto va a su ranura; lo demás a ninguna', () {
      for (final a in CombatItems.armors) {
        expect(CharacterSheet.slotOf(a), GearSlot.armor);
      }
      for (final t in CombatItems.trinkets) {
        expect(CharacterSheet.slotOf(t), GearSlot.trinket);
      }
      expect(CharacterSheet.slotOf(CombatItems.espada), isNull);
      expect(CharacterSheet.slotOf(null), isNull);
    });

    test('los efectos salen de los números de combate.md §6', () {
      expect(CharacterSheet.effects(GearSlot.armor, CombatItems.cotaEscamas), [
        'Resta 35 % del daño',
        'Caminas 8 % más lento',
      ]);
      expect(CharacterSheet.effects(GearSlot.armor, CombatItems.mantoPlumas), [
        'Resta 10 % del daño',
        'Las caídas hacen 50 % menos',
      ]);
      expect(CharacterSheet.effects(GearSlot.trinket, CombatItems.colmillo), [
        '+15 % de daño cuerpo a cuerpo',
      ]);
      expect(CharacterSheet.effects(GearSlot.trinket, CombatItems.brote), [
        'La vida vuelve tras 2 s sin daño (no 5)',
      ]);
      expect(CharacterSheet.effects(GearSlot.armor, null), [
        'Ropa de viaje: no resta daño',
      ]);
      // Todo objeto de equipo dice al menos una cosa.
      for (final id in [...CombatItems.armors, ...CombatItems.trinkets]) {
        expect(
          CharacterSheet.effects(CharacterSheet.slotOf(id)!, id),
          isNotEmpty,
          reason: id,
        );
      }
    });

    test('la mochila: solo lo que tienes, armaduras primero', () {
      final bag = {CombatItems.lazo: 1, CombatItems.cotaCuero: 2};
      expect(CharacterSheet.wearables((id) => bag[id] ?? 0), [
        CombatItems.cotaCuero,
        CombatItems.lazo,
      ]);
    });

    test('quitar una ranura deja la otra', () {
      final e = Equipment(
        armor: CombatItems.cotaCuero,
        trinket: CombatItems.colmillo,
      );
      expect(e.takeOffSlot(armor: false), CombatItems.colmillo);
      expect(e.armor, CombatItems.cotaCuero);
      expect(e.trinket, isNull);
      expect(e.takeOffSlot(armor: false), isNull);
      expect(e.takeOffSlot(armor: true), CombatItems.cotaCuero);
      expect(e.toJson(), isEmpty);
    });
  });

  group('La mano (combate.md §6)', () {
    test('un arma dice cómo pega; lo demás, como los puños', () {
      final sword = CharacterSheet.handLines(CombatItems.espada);
      final w = Weapons.of(CombatItems.espada);
      expect(sword.first, startsWith(CharacterSheet.kindLabel(w.kind)));
      expect(sword.join(' '), contains('Alcance'));
      expect(CharacterSheet.handLines(null).single, startsWith('Daño 3'));
      expect(
        CharacterSheet.handLines(CombatItems.colmillo).first,
        'No es un arma: pegas con los puños',
      );
    });
  });

  group('Para qué sirve (inventario.md §1)', () {
    test('toda herramienta y arma con perfil dice algo con números', () {
      for (final id in [
        for (final t in ToolTiers.all) t.id,
        for (final w in Weapons.all) w.id,
      ]) {
        final lines = CharacterSheet.itemLines(id);
        expect(lines, isNotEmpty, reason: id);
        expect(lines.join(' '), isNot(contains('Daño 0')), reason: id);
      }
      expect(CharacterSheet.itemLines('madera'), isEmpty);
    });

    test('compara con lo que llevas puesto', () {
      final l = CharacterSheet.itemLines(
        CombatItems.cotaCuero,
        armor: CombatItems.petoCorteza,
      );
      expect(l.first, 'Resta 25 % del daño');
      expect(l.last, contains('15 %'));
    });

    test('hachas y picos de metal pegan más que la mano, menos que la '
        'espada', () {
      final sword = Weapons.of(CombatItems.espada);
      for (final t in ToolTiers.all) {
        if (t.kind != ToolKind.axe && t.kind != ToolKind.pick) continue;
        final w = Weapons.of(t.id);
        expect(w.choppingTool, isTrue, reason: t.id);
        expect(w.damage, greaterThan(Weapons.fists.damage), reason: t.id);
        expect(w.damage * w.speed, lessThan(sword.damage * sword.speed));
      }
    });
  });

  group('Pantalla de personaje', () {
    late Equipment eq;
    late Map<String, int> bag;
    late ValueNotifier<int> changed;

    HandHooks? hand;

    CharacterHooks hooks() => CharacterHooks(
      hand: hand,
      armor: () => eq.armor,
      trinket: () => eq.trinket,
      changed: changed,
      count: (id) => bag[id] ?? 0,
      wear: (id) {
        if ((bag[id] ?? 0) == 0) return false;
        bag[id] = bag[id]! - 1;
        final old = eq.wear(id);
        if (old != null) bag[old] = (bag[old] ?? 0) + 1;
        changed.value++;
        return true;
      },
      takeOff: (s) {
        final old = eq.takeOffSlot(armor: s == GearSlot.armor);
        if (old == null) return false;
        bag[old] = (bag[old] ?? 0) + 1;
        changed.value++;
        return true;
      },
    );

    Widget app() => MaterialApp(
      home: Scaffold(
        body: MediaQuery(
          data: const MediaQueryData(size: Size(1920, 1080)),
          child: SizedBox(width: 800, child: CharacterView(hooks: hooks())),
        ),
      ),
    );

    setUp(() {
      eq = Equipment();
      bag = {CombatItems.cotaCuero: 1, CombatItems.colmillo: 1};
      changed = ValueNotifier(0);
      hand = null;
      UiScale.user = 1;
    });

    testWidgets('la mano es la barra: muestra lo elegido y clic elige otra', (
      t,
    ) async {
      await t.binding.setSurfaceSize(const Size(1920, 1080));
      final bar = <ItemStack?>[
        const ItemStack('hacha_piedra', 1),
        ItemStack(CombatItems.espada, 1),
        ...List.filled(6, null),
      ];
      final sel = ValueNotifier(0);
      hand = HandHooks(
        bar: () => bar,
        selected: () => sel.value,
        select: (i) => sel.value = i,
        changed: sel,
      );
      await t.pumpWidget(app());
      expect(find.text('Mano · casilla 1 de la barra'), findsOneWidget);
      expect(
        find.text(const ItemStack('hacha_piedra', 1).def.name),
        findsOneWidget,
      );
      await t.tap(find.bySemanticsLabel(RegExp('Casilla 2,')));
      await t.pump();
      expect(sel.value, 1);
      expect(find.text('Mano · casilla 2 de la barra'), findsOneWidget);
      expect(
        find.text(ItemStack(CombatItems.espada, 1).def.name),
        findsOneWidget,
      );
      await t.tap(find.bySemanticsLabel('Casilla 5, vacía'));
      await t.pump();
      expect(find.text('Nada: los puños'), findsOneWidget);
    });

    testWidgets('dos ranuras vacías y lo de la mochila', (t) async {
      await t.binding.setSurfaceSize(const Size(1920, 1080));
      await t.pumpWidget(app());
      expect(find.text('Armadura'), findsWidgets);
      expect(find.text('Complemento'), findsWidgets);
      expect(find.text('Nada puesto'), findsNWidgets(2));
      expect(find.text('Cota de cuero'), findsOneWidget);
      expect(find.byType(TravelerFigure), findsOneWidget);
    });

    testWidgets('clic se lo pone y Quitar lo devuelve', (t) async {
      await t.binding.setSurfaceSize(const Size(1920, 1080));
      await t.pumpWidget(app());
      await t.tap(find.text('Cota de cuero'));
      await t.pump();
      expect(eq.armor, CombatItems.cotaCuero);
      expect(find.text('Resta 25 % del daño'), findsOneWidget);
      // Ya no está en la mochila.
      expect(find.text('Nada puesto'), findsOneWidget);
      await t.tap(find.text('Quitar'));
      await t.pump();
      expect(eq.armor, isNull);
      expect(bag[CombatItems.cotaCuero], 1);
    });

    testWidgets('arrastrar a la ranura equivocada no hace nada', (t) async {
      await t.binding.setSurfaceSize(const Size(1920, 1080));
      await t.pumpWidget(app());
      final from = t.getCenter(find.text('Colmillo'));
      // La ranura de armadura es la primera tarjeta con «Nada puesto».
      final armorSlot = t.getCenter(find.text('Nada puesto').first);
      final trinketSlot = t.getCenter(find.text('Nada puesto').last);
      var g = await t.startGesture(from);
      await g.moveTo(armorSlot, timeStamp: const Duration(milliseconds: 300));
      await t.pump();
      await g.up();
      await t.pump();
      expect(eq.trinket, isNull);
      g = await t.startGesture(t.getCenter(find.text('Colmillo')));
      await g.moveTo(trinketSlot);
      await t.pump();
      await g.up();
      await t.pump();
      expect(eq.trinket, CombatItems.colmillo);
    });
  });
}
