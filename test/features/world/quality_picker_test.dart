import 'package:alas_del_reino/features/world/domain/render_quality.dart';
import 'package:alas_del_reino/features/world/presentation/quality_picker.dart';
import 'package:flutter/gestures.dart';
import 'package:material_ui/material_ui.dart';
import 'package:flutter_test/flutter_test.dart';

/// Los botones de calidad de los ajustes eligen al apretar y no dejan
/// pasar el clic al mundo (prueba del build: «no respondían»).
void main() {
  Future<(List<QualityMode>, List<int>)> pump(WidgetTester t) async {
    final picked = <QualityMode>[];
    final world = <int>[];
    var selected = QualityMode.auto;
    await t.pumpWidget(MaterialApp(
      home: Stack(children: [
        // El mundo: un clic aquí captura el mouse.
        Positioned.fill(
          child: Listener(
            behavior: HitTestBehavior.opaque,
            onPointerDown: (_) => world.add(1),
          ),
        ),
        // El panel desplazable de los ajustes, como en `world_page`.
        Positioned(
          left: 16,
          top: 16,
          bottom: 16,
          child: SingleChildScrollView(
            child: StatefulBuilder(
              builder: (context, setState) => QualityPicker(
                selected: selected,
                onPick: (m) => setState(() {
                  selected = m;
                  picked.add(m);
                }),
              ),
            ),
          ),
        ),
      ]),
    ));
    return (picked, world);
  }

  testWidgets('elige al apretar, sin esperar a soltar', (t) async {
    final (picked, world) = await pump(t);
    final g = await t.startGesture(t.getCenter(find.text('Alta')),
        kind: PointerDeviceKind.mouse);
    await t.pump();
    expect(picked, [QualityMode.high]);
    await g.up();
    await t.pump();
    expect(find.text('✓ Alta'), findsOneWidget);
    expect(world, isEmpty, reason: 'el clic no llega al mundo');
  });

  testWidgets('cada botón elige el suyo; el elegido no se repite', (t) async {
    final (picked, world) = await pump(t);
    for (final m in [QualityMode.low, QualityMode.medium, QualityMode.medium]) {
      await t.tap(find.textContaining(m.label));
      await t.pump();
    }
    expect(picked, [QualityMode.low, QualityMode.medium]);
    expect(world, isEmpty);
  });

  testWidgets('arrastrar encima no lo cancela (el panel se desplaza)',
      (t) async {
    final (picked, _) = await pump(t);
    final g = await t.startGesture(t.getCenter(find.text('Baja')),
        kind: PointerDeviceKind.mouse);
    await g.moveBy(const Offset(0, 30));
    await g.up();
    await t.pump();
    expect(picked, [QualityMode.low]);
  });
}
