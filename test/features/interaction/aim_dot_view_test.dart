import 'package:alas_del_reino/features/interaction/presentation/aim_dot_view.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:material_ui/material_ui.dart';

/// El punto pregunta cada cuadro (su ticker no para): se avanza a mano
/// más que el fundido.
Future<void> _settle(WidgetTester t) async {
  await t.pump();
  await t.pump(const Duration(milliseconds: 300));
}

/// La vista del punto de mira (`recursos.md` §5.1.1).
void main() {
  testWidgets('blanco, dorado con acción y se esconde', (tester) async {
    tester.view.physicalSize = const Size(1920, 1080);
    tester.view.devicePixelRatio = 1;
    addTearDown(tester.view.reset);
    var visible = true, action = false;
    await tester.pumpWidget(
      MaterialApp(
        home: Scaffold(
          body: AimDotView(visible: () => visible, action: () => action),
        ),
      ),
    );
    await _settle(tester);

    BoxDecoration deco() =>
        tester.widget<AnimatedContainer>(find.byType(AnimatedContainer))
                .decoration!
            as BoxDecoration;
    double opacity() =>
        tester.widget<AnimatedOpacity>(find.byType(AnimatedOpacity)).opacity;
    Size size() => tester.getSize(find.byType(AnimatedContainer));

    // Blanco y chico, en el centro exacto.
    expect(opacity(), 1);
    expect(deco().color, Colors.white);
    expect(tester.getCenter(find.byType(AnimatedContainer)),
        const Offset(960, 540));
    final small = size().width;

    // Con acción: crece y pasa a dorado.
    action = true;
    await _settle(tester);
    expect(deco().color, isNot(Colors.white));
    expect(size().width, greaterThan(small));

    // Se esconde (con un menú abierto, p. ej.).
    visible = false;
    await _settle(tester);
    expect(opacity(), 0);
  });
}
