import 'dart:math' as math;

import 'package:alas_del_reino/core/ui/ui_components.dart';
import 'package:alas_del_reino/core/ui/ui_tokens.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:material_ui/material_ui.dart';

/// Contraste WCAG 2.x entre dos colores opacos.
double _contrast(Color a, Color b) {
  double lum(Color c) {
    double ch(double v) => v <= 0.03928
        ? v / 12.92
        : math.pow((v + 0.055) / 1.055, 2.4).toDouble();
    return 0.2126 * ch(c.r) + 0.7152 * ch(c.g) + 0.0722 * ch(c.b);
  }

  final la = lum(a), lb = lum(b);
  return (math.max(la, lb) + 0.05) / (math.min(la, lb) + 0.05);
}

void main() {
  group('parseKeyHints (ui.md R8)', () {
    test('tecla y acción', () {
      final p = parseKeyHints('E  Recoger piedra');
      expect(p, hasLength(1));
      expect(p[0].key, 'E');
      expect(p[0].text, 'Recoger piedra');
    });

    test('dos acciones separadas por  ·  ', () {
      final p = parseKeyHints('E  Sacudir (bayas)  ·  Clic  Cortar');
      expect(p.map((e) => e.key), ['E', 'Clic']);
      expect(p.map((e) => e.text), ['Sacudir (bayas)', 'Cortar']);
    });

    test('texto sin tecla queda suelto', () {
      final p = parseKeyHints('Espera la picada  ·  Clic derecho  Recoger');
      expect(p[0].key, isNull);
      expect(p[0].text, 'Espera la picada');
      expect(p[1].key, 'Clic derecho');
      expect(p[1].text, 'Recoger');
      expect(parseKeyHints('¡Clic!').single.key, isNull);
    });

    test('una «tecla» muy larga no es tecla', () {
      final p = parseKeyHints('Mantén clic para subir  la zona');
      expect(p.single.key, isNull);
    });
  });

  test('contraste del texto sobre el papel (ui.md R4)', () {
    const paper = UiColors.paperSolid;
    for (final c in [
      UiColors.ink,
      UiColors.inkMuted,
      UiColors.goldInk,
      UiColors.sky,
      UiColors.moss,
      UiColors.ember,
    ]) {
      expect(_contrast(c, paper), greaterThanOrEqualTo(4.5),
          reason: 'color $c');
    }
    expect(_contrast(UiColors.missing, paper), greaterThanOrEqualTo(3));
  });

  for (final size in const [Size(1280, 720), Size(1920, 1080), Size(2560, 1440)]) {
    testWidgets('componentes sin desbordes a ${size.height.round()}p',
        (tester) async {
      tester.view.physicalSize = size;
      tester.view.devicePixelRatio = 1;
      addTearDown(tester.view.reset);
      await tester.pumpWidget(MaterialApp(
        home: Scaffold(
          body: Stack(children: [
            const Align(
              alignment: Alignment.topCenter,
              child: Column(mainAxisSize: MainAxisSize.min, children: [
                UiToast('Receta nueva: hacha de piedra'),
                UiPrompt('E  Recoger piedra  ·  Clic  Cortar'),
                UiCard(child: UiKeyHint(keyLabel: 'Tab', action: 'Mochila')),
                UiSectionTitle('A pie'),
              ]),
            ),
            UiPanel(
              open: true,
              title: 'Controles',
              child: SingleChildScrollView(
                child: Wrap(children: [
                  for (var i = 0; i < 40; i++)
                    const UiKeyHint(keyLabel: 'Mayús + rueda', action: 'zoom'),
                ]),
              ),
            ),
          ]),
        ),
      ));
      await tester.pumpAndSettle();
      expect(tester.takeException(), isNull);
      expect(find.text('Recoger piedra'), findsOneWidget);
      expect(find.text('Controles'), findsOneWidget);
    });
  }

  testWidgets('UiKey mide al menos 26 px a 1080p', (tester) async {
    tester.view.physicalSize = const Size(1920, 1080);
    tester.view.devicePixelRatio = 1;
    addTearDown(tester.view.reset);
    await tester.pumpWidget(const MaterialApp(
        home: Scaffold(body: Center(child: UiKey('E')))));
    final s = tester.getSize(find.byType(UiKey));
    expect(s.width, greaterThanOrEqualTo(26));
    expect(s.height, greaterThanOrEqualTo(26));
  });

  testWidgets('UiKey no se estira dentro de una fila alta', (tester) async {
    tester.view.physicalSize = const Size(1920, 1080);
    tester.view.devicePixelRatio = 1;
    addTearDown(tester.view.reset);
    await tester.pumpWidget(const MaterialApp(
        home: Scaffold(
            body: Align(child: UiPrompt('E  Recoger piedra')))));
    expect(tester.getSize(find.byType(UiKey)).height, lessThan(40));
    expect(tester.getSize(find.byType(UiPrompt)).height, lessThan(60));
  });
}
