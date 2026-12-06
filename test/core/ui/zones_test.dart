import 'package:alas_del_reino/core/ui/ui_components.dart';
import 'package:alas_del_reino/core/ui/ui_tokens.dart';
import 'package:alas_del_reino/features/combat/presentation/combat_hud.dart';
import 'package:alas_del_reino/features/coop/domain/radar.dart';
import 'package:alas_del_reino/features/coop/presentation/coop_radar.dart';
import 'package:alas_del_reino/features/creatures/domain/companion_wheel.dart';
import 'package:alas_del_reino/features/creatures/presentation/codex_view.dart';
import 'package:alas_del_reino/features/creatures/presentation/companion_wheel_view.dart';
import 'package:alas_del_reino/features/creatures/presentation/creature_controller.dart';
import 'package:alas_del_reino/features/loop/presentation/loop_controller.dart';
import 'package:alas_del_reino/features/loop/presentation/loop_hud.dart';
import 'package:alas_del_reino/features/race/presentation/race_controller.dart';
import 'package:alas_del_reino/features/race/presentation/race_hud.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:material_ui/material_ui.dart';

/// Zonas de la pantalla (`ui.md` R6, `sistema_ui.md` §6): arma el HUD con
/// las mismas posiciones que `world_page.dart` y el peor contenido de cada
/// situación, y revisa que ninguna zona pise a otra a 1280×720 y a
/// 1920×1080. Donde una pieza necesita un controlador entero (guía, sala,
/// aldeas, botín, barra) va una tarjeta del mismo tamaño.
///
/// Si cambia una posición en `world_page.dart`, cambia aquí también.

const _keys = [
  'fps', 'C', 'B', 'D', 'E', 'barra', 'G', 'F', 'registro', //
];

Widget _lines(int n, {double width = 320}) => UiCard(
      width: width,
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        mainAxisSize: MainAxisSize.min,
        children: [
          for (var i = 0; i < n; i++)
            Builder(
              builder: (c) => Text('Línea de prueba $i',
                  style: UiText.body(UiScale.of(c))),
            ),
        ],
      ),
    );

CombatUnit _unit(String n) => CombatUnit(
    name: n, hp: 0.6, breakFill: 0.4, level: 7, fissured: true,
    statuses: 'Mojada');

final _combat = ValueNotifier<CombatView?>(CombatView(
  phase: 'Tu turno',
  round: 3,
  seconds: 12,
  wild: [_unit('Lumbrecola'), _unit('Brasa'), _unit('Musguillo')],
  mine: _unit('Bruma'),
  pulse: 3,
  buttons: const [
    CombatButton('1', 'Embestida', '1 P'),
    CombatButton('2', 'Ráfaga', '2 P'),
    CombatButton('3', 'Escudo', ''),
    CombatButton('4', 'Cambiar', ''),
    CombatButton('Q', 'Huir', '', enabled: false),
  ],
  log: const ['Brasa usa Chispa', 'Bruma esquiva', 'Lumbrecola se fisura'],
  myTurn: true,
  hint: 'Elige una técnica',
));

const RaceHud _race = (
  countdown: null,
  time: '01:23.4',
  ring: 4,
  rings: 12,
  place: 2,
  racers: 4,
  arrow: 0.4,
  distance: '120 m',
  climb: 1,
  power: 'Ráfaga',
  shield: true,
  slapReady: true,
  notice: '¡Ráfaga de Ana!',
  fogged: false,
  podium: null,
  best: null,
);

/// La pantalla con lo que muestra cada situación.
Widget _hud({
  required bool racing,
  required bool fighting,
  required bool villager,
}) {
  return MaterialApp(
    home: Scaffold(
      body: Builder(builder: (context) {
        final k = UiScale.of(context);
        return Stack(children: [
          Positioned(
            right: 16,
            top: 16,
            child: SizedBox(key: const ValueKey('fps'), width: 150, height: 28),
          ),
          // Zona C: guía y sala.
          Positioned(
            right: 16,
            top: 56,
            child: Column(
              key: const ValueKey('C'),
              crossAxisAlignment: CrossAxisAlignment.end,
              children: [
                _lines(6, width: 340),
                const SizedBox(height: 8),
                _lines(4, width: 260),
              ],
            ),
          ),
          // Zona B.
          Positioned(
            left: 0,
            right: 0,
            top: 16,
            child: Center(
              child: Column(
                key: const ValueKey('B'),
                mainAxisSize: MainAxisSize.min,
                children: [
                  RaceTopView(hud: ValueNotifier(racing ? _race : null)),
                  CombatTimelineView(
                      view: fighting ? _combat : ValueNotifier(null)),
                  const SizedBox(height: 8),
                  for (var i = 0; i < 4; i++)
                    const Padding(
                      padding: EdgeInsets.only(bottom: 4),
                      child: UiToast('Receta nueva: hacha de piedra'),
                    ),
                  LoopHudView(
                      hud: ValueNotifier<LoopHud?>(
                          (line: 'Pluma 7 / 10', detail: 'Nivel 2', levelUp: false))),
                  const SizedBox(height: 8),
                  const UiToast('La aldea del río te invita'),
                ],
              ),
            ),
          ),
          // Zona D: aviso de interacción (se aparta con un panel en la E).
          if (!villager && !fighting)
            const Align(
              alignment: Alignment(0, 0.16),
              child: UiPrompt('E  Sacudir (bayas)  ·  Clic  Cortar',
                  key: ValueKey('D')),
            ),
          // Zona E.
          Positioned(
            left: 0,
            right: 0,
            bottom: 24 + 80 * k,
            child: Center(
              child: Column(
                key: const ValueKey('E'),
                mainAxisSize: MainAxisSize.min,
                children: [
                  CombatBottomView(
                      view: fighting ? _combat : ValueNotifier(null)),
                  const SizedBox(height: 8),
                  if (villager) _lines(8, width: 540),
                  const SizedBox(height: 8),
                  CreatureHudView(
                      hud: ValueNotifier<CreatureHud?>(
                          (line: 'Códice: viste Lumbrecola', detail: '#017'))),
                  const SizedBox(height: 8),
                  const UiPrompt('B  Fundar una base aquí'),
                ],
              ),
            ),
          ),
          // La barra: 8 casillas de 52 + 6 y su número.
          Positioned(
            left: 0,
            right: 0,
            bottom: 18,
            child: Center(
              child: SizedBox(
                  key: const ValueKey('barra'),
                  width: 8 * 58 * k,
                  height: 74 * k),
            ),
          ),
          // Zona G: botín (máx. 5).
          Positioned(
            left: 16,
            bottom: 24,
            child: Column(
              key: const ValueKey('G'),
              mainAxisSize: MainAxisSize.min,
              children: [
                for (var i = 0; i < 5; i++)
                  Padding(
                    padding: const EdgeInsets.only(top: 4),
                    child: _lines(1, width: 240),
                  ),
              ],
            ),
          ),
          // Zona F: compañera y radar.
          Positioned(
            right: 16,
            bottom: 16,
            child: Column(
              key: const ValueKey('F'),
              crossAxisAlignment: CrossAxisAlignment.end,
              children: [
                CompanionOutView(
                    out: ValueNotifier(const WheelSlot(
                        kind: WheelSlotKind.companion,
                        name: 'Bruma',
                        color: 0x6FA7C9))),
                const SizedBox(height: 8),
                CoopRadar(
                    blips: ValueNotifier<List<RadarBlip>>([
                  (id: 1, name: 'Ana', x: 0.3, y: 0.4, edge: false,
                      distance: 120, height: 0),
                ])),
              ],
            ),
          ),
          // Registro de la pelea.
          Positioned(
            left: 16,
            top: 0,
            bottom: 0,
            child: Center(
              child: KeyedSubtree(
                key: const ValueKey('registro'),
                child: CombatLogView(
                    view: fighting ? _combat : ValueNotifier(null)),
              ),
            ),
          ),
        ]);
      }),
    ),
  );
}

void main() {
  for (final size in const [Size(1280, 720), Size(1920, 1080)]) {
    for (final (name, racing, fighting, villager) in const [
      ('explorando', false, false, false),
      ('en carrera', true, false, false),
      ('peleando', false, true, false),
      ('con un aldeano', false, false, true),
    ]) {
      testWidgets('zonas sin pisarse $name a ${size.height.round()}p',
          (tester) async {
        tester.view.physicalSize = size;
        tester.view.devicePixelRatio = 1;
        addTearDown(tester.view.reset);
        await tester.pumpWidget(
            _hud(racing: racing, fighting: fighting, villager: villager));
        await tester.pumpAndSettle();
        expect(tester.takeException(), isNull);

        final rects = <String, Rect>{};
        for (final key in _keys) {
          final f = find.byKey(ValueKey(key));
          if (f.evaluate().isEmpty) continue;
          final r = tester.getRect(f);
          if (r.isEmpty) continue;
          // Todo dentro de la pantalla.
          expect(Offset.zero & size, _Contains(r), reason: '$key fuera');
          rects[key] = r;
        }
        final names = rects.keys.toList();
        for (var i = 0; i < names.length; i++) {
          for (var j = i + 1; j < names.length; j++) {
            final a = rects[names[i]]!, b = rects[names[j]]!;
            expect(a.overlaps(b), isFalse,
                reason: '${names[i]} $a pisa a ${names[j]} $b');
          }
        }
      });
    }
  }
}

class _Contains extends Matcher {
  const _Contains(this.inner);
  final Rect inner;

  @override
  bool matches(Object? item, Map<dynamic, dynamic> matchState) {
    final r = item as Rect;
    return inner.left >= r.left - 0.5 &&
        inner.top >= r.top - 0.5 &&
        inner.right <= r.right + 0.5 &&
        inner.bottom <= r.bottom + 0.5;
  }

  @override
  Description describe(Description d) => d.add('contiene $inner');
}
