import 'package:alas_del_reino/features/world/presentation/key_notice.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:material_ui/material_ui.dart';

// ui.md §13.9: el aviso de abajo al ocultar el HUD con F10.
void main() {
  testWidgets('el aviso se ve, se desvanece y desaparece', (tester) async {
    final c = KeyNoticeController();
    await tester.pumpWidget(Directionality(
        textDirection: TextDirection.ltr, child: KeyNotice(controller: c)));
    expect(find.text(hudHiddenNotice), findsNothing);

    c.show(hudHiddenNotice, const Duration(seconds: 3));
    await tester.pump();
    await tester.pump(const Duration(milliseconds: 1000));
    expect(find.text(hudHiddenNotice), findsOneWidget);
    double opacity() =>
        tester.widget<Opacity>(find.byType(Opacity)).opacity;
    expect(opacity(), 1.0);

    await tester.pump(const Duration(milliseconds: 1800));
    expect(opacity(), inExclusiveRange(0.0, 1.0));

    await tester.pump(const Duration(milliseconds: 300));
    expect(find.text(hudHiddenNotice), findsNothing);

    // Otra tecla lo vuelve a mostrar, con su propio texto y tiempo.
    c.show(devToolsOffNotice, const Duration(seconds: 2));
    await tester.pump();
    await tester.pump(const Duration(milliseconds: 500));
    expect(find.text(devToolsOffNotice), findsOneWidget);
    await tester.pump(const Duration(milliseconds: 1600));
    expect(find.text(devToolsOffNotice), findsNothing);
  });
}
