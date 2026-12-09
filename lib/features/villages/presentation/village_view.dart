import 'package:material_ui/material_ui.dart';

import '../../../core/ui/ui_components.dart';
import '../../../core/ui/ui_tokens.dart';
import 'village_controller.dart';

/// Avisos e invitaciones de las aldeas (`aldeas_y_liga.md` §11): van en
/// la columna de arriba al centro (zona B, `ui.md` §6).
class VillageNoticeView extends StatelessWidget {
  const VillageNoticeView({super.key, required this.controller});

  final VillageController controller;

  @override
  Widget build(BuildContext context) {
    final k = UiScale.of(context);
    return ValueListenableBuilder<VillageHud?>(
      valueListenable: controller.hud,
      builder: (context, h, _) => AnimatedSwitcher(
        duration: UiMotion.change,
        child: h == null
            ? const SizedBox.shrink()
            : UiCard(
                key: ValueKey(h.line),
                child: Column(
                  mainAxisSize: MainAxisSize.min,
                  children: [
                    Text(h.line,
                        style: UiText.body(k, color: UiColors.goldInk)
                            .copyWith(fontWeight: FontWeight.w700)),
                    if (h.detail != null)
                      Text(h.detail!, style: UiText.detail(k)),
                  ],
                ),
              ),
      ),
    );
  }
}

/// El panel de un aldeano: va en la columna de abajo al centro (zona E,
/// `ui.md` §6), sobre la barra. Las opciones se eligen con 1–6.
class VillagePanelView extends StatelessWidget {
  const VillagePanelView({super.key, required this.controller});

  final VillageController controller;

  @override
  Widget build(BuildContext context) => ListenableBuilder(
        listenable: Listenable.merge([controller.panel, controller.speech]),
        builder: (context, _) {
          final p = controller.panel.value, say = controller.speech.value;
          return AnimatedSwitcher(
            duration: UiMotion.change,
            child: p != null
                ? _Panel(p, key: ValueKey(p.title))
                : say != null
                    ? _Speech(say.who, say.line, key: ValueKey(say.line))
                    : const SizedBox.shrink(),
          );
        },
      );
}

/// El globo de lo que dice un vecino al pasar (§14.4): uno a la vez,
/// con fondo y letra de cuerpo, para que se lea sin acercarse.
class _Speech extends StatelessWidget {
  const _Speech(this.who, this.line, {super.key});
  final String who, line;

  @override
  Widget build(BuildContext context) {
    final k = UiScale.of(context);
    return UiCard(
      width: 520,
      padding: EdgeInsets.fromLTRB(
          UiSpace.lg * k, UiSpace.sm * k, UiSpace.lg * k, UiSpace.sm * k),
      child: Column(
        mainAxisSize: MainAxisSize.min,
        children: [
          Text(who, style: UiText.detail(k)),
          SizedBox(height: UiSpace.xs * k),
          Text('«$line»',
              textAlign: TextAlign.center,
              style: UiText.body(k).copyWith(fontStyle: FontStyle.italic)),
        ],
      ),
    );
  }
}

/// Las dos piezas juntas (avisos arriba, panel abajo), para quien quiera
/// la vista entera en una capa. `world_page` las pone por separado, cada
/// una en su zona.
class VillageView extends StatelessWidget {
  const VillageView({super.key, required this.controller});

  final VillageController controller;

  @override
  Widget build(BuildContext context) => IgnorePointer(
        child: Stack(children: [
          Positioned(
            top: 150,
            left: 0,
            right: 0,
            child: Center(child: VillageNoticeView(controller: controller)),
          ),
          Positioned(
            left: 0,
            right: 0,
            bottom: 120,
            child: Center(child: VillagePanelView(controller: controller)),
          ),
        ]),
      );
}

class _Panel extends StatelessWidget {
  const _Panel(this.p, {super.key});
  final VillagePanel p;

  @override
  Widget build(BuildContext context) {
    final k = UiScale.of(context);
    return UiCard(
      width: 540,
      padding: EdgeInsets.fromLTRB(
          UiSpace.lg * k, UiSpace.md * k, UiSpace.lg * k, UiSpace.md * k),
      child: Column(
        mainAxisSize: MainAxisSize.min,
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Text(p.title, style: UiText.subtitle(k)),
          Text(p.subtitle, style: UiText.detail(k)),
          SizedBox(height: UiSpace.sm * k),
          Text('«${p.talk}»',
              style: UiText.body(k).copyWith(fontStyle: FontStyle.italic)),
          if (p.message != null) ...[
            SizedBox(height: UiSpace.xs * k),
            Text(p.message!, style: UiText.body(k, color: UiColors.moss)),
          ],
          SizedBox(height: UiSpace.sm * k),
          for (var i = 0; i < p.options.length && i < 6; i++)
            Padding(
              padding: EdgeInsets.symmetric(vertical: 2 * k),
              child: UiKeyHint(keyLabel: '${i + 1}', action: p.options[i]),
            ),
          SizedBox(height: UiSpace.sm * k),
          const UiKeyLegend([('Esc / E', 'cerrar')]),
        ],
      ),
    );
  }
}
