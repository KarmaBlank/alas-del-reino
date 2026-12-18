import 'package:alas_del_reino/app/app.dart';
import 'package:alas_del_reino/app/native_loading.dart';
import 'package:alas_del_reino/features/worlds/presentation/worlds.dart';
import 'package:flutter/widgets.dart';
import 'package:flutter_test/flutter_test.dart';

/// La página del juego ocupa toda la ventana, con o sin la carga de
/// Flutter encima (`mundos.md` §8; 43c9f3a la dejaba en 0×0).
void main() {
  Widget shell() => Directionality(
        textDirection: TextDirection.ltr,
        child: GameShell(
          page: (n) => SizedBox.expand(key: ValueKey('mundo$n')),
        ),
      );

  testWidgets('el juego llena la ventana con la carga oculta', (t) async {
    await t.binding.setSurfaceSize(const Size(1280, 720));
    NativeLoading.overlay.value = null;
    Worlds.page.value = 0;
    await t.pumpWidget(shell());
    expect(t.getSize(find.byKey(const ValueKey('mundo0'))),
        const Size(1280, 720));
  });

  testWidgets('la carga tapa toda la ventana y la página nueva también la llena',
      (t) async {
    await t.binding.setSurfaceSize(const Size(1280, 720));
    Worlds.page.value = 0;
    await t.pumpWidget(shell());
    NativeLoading.overlay.value = 'Despertando Prueba A…';
    Worlds.page.value = 1;
    await t.pump();
    expect(t.getSize(find.byKey(const ValueKey('mundo1'))),
        const Size(1280, 720));
    expect(t.getSize(find.byType(CustomPaint).last), const Size(1280, 720));
    NativeLoading.overlay.value = null;
    await t.pump(const Duration(milliseconds: 400));
    await t.pump(const Duration(milliseconds: 400));
  });
}
