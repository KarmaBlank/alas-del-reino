import 'package:alas_del_reino/core/ui/ui_tokens.dart';
import 'package:alas_del_reino/features/guide/presentation/guide_controller.dart';
import 'package:alas_del_reino/features/guide/presentation/guide_views.dart';
import 'package:alas_del_reino/features/menu/domain/pause_menu.dart';
import 'package:alas_del_reino/features/menu/presentation/pause_menu_controller.dart';
import 'package:alas_del_reino/features/menu/presentation/pause_menu_view.dart';
import 'package:alas_del_reino/features/world/domain/render_quality.dart';
import 'package:material_ui/material_ui.dart';
import 'package:flutter_test/flutter_test.dart';

void main() {
  late PauseMenuController menu;
  late List<PauseEntry> chosen;
  var inRoom = false;

  Widget app() => MaterialApp(
    home: Scaffold(
      body: MediaQuery(
        data: const MediaQueryData(size: Size(1920, 1080)),
        child: PauseMenuView(
          menu: menu,
          onChoose: chosen.add,
          inRoom: () => inRoom,
          graphics: GraphicsHooks(
            quality: ValueNotifier(QualityMode.auto),
            renderScale: ValueNotifier(1),
            setQuality: (_) {},
          ),
          guideHidden: () => false,
          onToggleGuide: () {},
          onShowControls: () {},
        ),
      ),
    ),
  );

  setUp(() {
    menu = PauseMenuController();
    chosen = [];
    inRoom = false;
    UiScale.user = 1;
  });

  Future<void> settle(WidgetTester t) async {
    for (var i = 0; i < 10; i++) {
      await t.pump(const Duration(milliseconds: 100));
    }
  }

  testWidgets('cerrado no dibuja entradas que se puedan tocar', (t) async {
    await t.binding.setSurfaceSize(const Size(1920, 1080));
    await t.pumpWidget(app());
    await settle(t);
    expect(find.text('En pausa'), findsOneWidget);
    // El panel está, transparente e ignorando clics.
    await t.tap(find.text('Continuar'), warnIfMissed: false);
    await settle(t);
    expect(chosen, isEmpty);
    expect(menu.open, isFalse);
  });

  testWidgets('Esc abre la principal con todas las entradas', (t) async {
    await t.binding.setSurfaceSize(const Size(1920, 1080));
    await t.pumpWidget(app());
    menu.escape();
    await settle(t);
    for (final e in PauseEntry.values) {
      expect(find.text(e.label), findsOneWidget, reason: e.label);
    }
    expect(find.text('Esc continuar'), findsOneWidget);
    await t.tap(find.text('Continuar'));
    await settle(t);
    expect(chosen, [PauseEntry.resume]);
    expect(menu.open, isFalse);
  });

  testWidgets('en una sala dice que el mundo sigue', (t) async {
    await t.binding.setSurfaceSize(const Size(1920, 1080));
    inRoom = true;
    await t.pumpWidget(app());
    menu.escape();
    await settle(t);
    expect(find.text('Menú'), findsOneWidget);
    expect(find.textContaining('el mundo sigue'), findsOneWidget);
  });

  testWidgets('Opciones trae calidad, sonido, sensibilidad y tamaño', (
    t,
  ) async {
    await t.binding.setSurfaceSize(const Size(1920, 1080));
    await t.pumpWidget(app());
    menu.escape();
    await settle(t);
    await t.tap(find.text('Opciones'));
    await settle(t);
    expect(find.text('Esc volver'), findsOneWidget);
    expect(find.textContaining('Calidad ·'), findsOneWidget);
    expect(find.textContaining('Campo de visión'), findsOneWidget);
    menu.pickTab(OptionsTab.sound);
    await settle(t);
    expect(find.textContaining('Música ·'), findsOneWidget);
    expect(find.textContaining('Ambiente ·'), findsOneWidget);
    menu.pickTab(OptionsTab.controls);
    await settle(t);
    expect(find.textContaining('Sensibilidad de la cámara'), findsOneWidget);
    expect(find.textContaining('Invertir cámara'), findsOneWidget);
    menu.pickTab(OptionsTab.accessibility);
    await settle(t);
    expect(find.textContaining('Tamaño de la interfaz'), findsOneWidget);
    menu.pickTab(OptionsTab.language);
    await settle(t);
    expect(find.text('Español'), findsOneWidget);
    // Esc vuelve a la principal, con Opciones marcada.
    menu.escape();
    await settle(t);
    expect(find.text('Jugar con amigos'), findsOneWidget);
    expect(menu.state.current, PauseEntry.options);
  });

  testWidgets('la tarjeta de primeros pasos se pliega y mide 280', (t) async {
    await t.binding.setSurfaceSize(const Size(1920, 1080));
    const GuideView v = (
      number: 2,
      total: 6,
      title: 'Monta el ave',
      body: 'Acércate al ave y aprieta E para subirte.',
      keys: 'E montar',
      done: false,
      header: null,
      progress: null,
    );
    await t.pumpWidget(
      const MaterialApp(
        home: Scaffold(
          body: MediaQuery(
            data: MediaQueryData(size: Size(1920, 1080)),
            child: Align(
              alignment: Alignment.topRight,
              child: GuideStepCard(view: v),
            ),
          ),
        ),
      ),
    );
    expect(find.text(v.body), findsOneWidget);
    expect(t.getSize(find.byType(GuideStepCard)).width, 280);
    final tall = t.getSize(find.byType(GuideStepCard)).height;
    await t.pump(GuideCard.expandedFor + const Duration(milliseconds: 10));
    await settle(t);
    expect(find.text(v.body), findsNothing);
    expect(find.text('Monta el ave'), findsOneWidget);
    expect(t.getSize(find.byType(GuideStepCard)).height, lessThan(tall));
  });
}
