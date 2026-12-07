import 'package:alas_del_reino/features/creatures/domain/companion.dart';
import 'package:alas_del_reino/features/creatures/domain/companion_sheet.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_family.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_genome.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_upgrades.dart';
import 'package:alas_del_reino/features/creatures/presentation/creature_menu_view.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:material_ui/material_ui.dart';

/// El menú de criaturas (`menu_criaturas.md` §8).

Companion _make(SpeciesDef s, {int level = 1, String? name}) => Companion(
  genome: CreatureGenome(s, 1234 + s.number),
  name: name ?? s.name,
  level: level,
);

SpeciesDef _first(bool Function(SpeciesDef) test) =>
    codexSpecies.firstWhere((s) => s.implemented && test(s));

Widget _page(List<Companion> party, {int selected = 0, int row = 0}) =>
    MaterialApp(
      home: Scaffold(
        body: Center(
          // Lo que deja el panel del libro (maxWidth 1180, maxHeight 820).
          child: ConstrainedBox(
            constraints: const BoxConstraints(maxWidth: 1180, maxHeight: 820),
            child: Column(
              mainAxisSize: MainAxisSize.min,
              children: [
                Flexible(
                  child: CreatureMenuPage(
                    sheets: [for (final c in party) CompanionSheet.of(c)],
                    selected: selected,
                    out: party.isEmpty ? null : 0,
                    row: row,
                  ),
                ),
              ],
            ),
          ),
        ),
      ),
    );

void main() {
  final land = _first((s) => s.mount == MountKind.land);
  final water = _first((s) => s.mount == MountKind.water);
  final walker = _first((s) => s.mount == MountKind.none);

  for (final size in const [Size(1280, 720), Size(1920, 1080)]) {
    for (final n in const [0, 1, 4]) {
      testWidgets('sin desbordes con $n a ${size.height.round()}p', (
        tester,
      ) async {
        tester.view.physicalSize = size;
        tester.view.devicePixelRatio = 1;
        addTearDown(tester.view.reset);
        final all = [
          _make(land, level: 12),
          _make(water, level: 6),
          _make(walker, level: 3),
          _make(land, level: 1, name: 'Copito'),
        ];
        await tester.pumpWidget(_page(all.take(n).toList()));
        await tester.pumpAndSettle();
        expect(tester.takeException(), isNull);
        if (n == 0) {
          expect(find.textContaining('Todavía no tienes'), findsOneWidget);
        } else {
          expect(find.text('Mejoras'), findsOneWidget);
          expect(find.text('Habilidades en la pelea'), findsOneWidget);
        }
      });
    }
  }

  testWidgets('habilidades a pie y montada de una montura', (tester) async {
    tester.view.physicalSize = const Size(1920, 1080);
    tester.view.devicePixelRatio = 1;
    addTearDown(tester.view.reset);
    await tester.pumpWidget(_page([_make(land, level: 12)]));
    await tester.pumpAndSettle();
    expect(find.textContaining('A pie: ', findRichText: true), findsWidgets);
    expect(find.textContaining('Montado: ', findRichText: true), findsWidgets);
    expect(find.textContaining('Te ayuda: ', findRichText: true), findsWidgets);
    expect(find.text('Fuera de la pelea'), findsOneWidget);
  });

  testWidgets('una que no se monta no dice «Montado»', (tester) async {
    tester.view.physicalSize = const Size(1920, 1080);
    tester.view.devicePixelRatio = 1;
    addTearDown(tester.view.reset);
    await tester.pumpWidget(_page([_make(walker, level: 12)]));
    await tester.pumpAndSettle();
    expect(find.textContaining('Montado: ', findRichText: true), findsNothing);
    expect(find.textContaining('no se monta'), findsOneWidget);
  });

  testWidgets('elegir otra criatura cambia la ficha', (tester) async {
    tester.view.physicalSize = const Size(1920, 1080);
    tester.view.devicePixelRatio = 1;
    addTearDown(tester.view.reset);
    final party = [_make(land, name: 'Bruma'), _make(water, name: 'Ola')];
    await tester.pumpWidget(_page(party));
    await tester.pumpAndSettle();
    expect(find.textContaining('Bruma · '), findsOneWidget);
    await tester.pumpWidget(_page(party, selected: 1));
    await tester.pumpAndSettle();
    expect(find.textContaining('Ola · '), findsOneWidget);
    expect(find.textContaining('Bruma · '), findsNothing);
  });

  testWidgets('la mejora elegida muestra Enter y sube con un punto', (
    tester,
  ) async {
    tester.view.physicalSize = const Size(1920, 1080);
    tester.view.devicePixelRatio = 1;
    addTearDown(tester.view.reset);
    final c = _make(land, level: 4);
    expect(c.upgradePoints, greaterThan(0));
    await tester.pumpWidget(_page([c]));
    await tester.pumpAndSettle();
    expect(find.text('Enter'), findsOneWidget);
    // Lo que hace Enter (`CreatureController.raiseSelected`).
    expect(c.raise(CreatureStat.values.first), isTrue);
    await tester.pumpWidget(_page([c], row: 1));
    await tester.pumpAndSettle();
    expect(find.textContaining('+5 %'), findsOneWidget);
  });
}
