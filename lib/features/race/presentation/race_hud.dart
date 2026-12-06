import 'package:flutter/foundation.dart';
import 'package:material_ui/material_ui.dart';

import '../../../core/ui/ui_components.dart';
import '../../../core/ui/ui_tokens.dart';
import 'race_controller.dart';

/// Lo de la carrera que va en la columna de arriba al centro (zona B,
/// `ui.md` §6): tiempo, aro y lugar, flecha al próximo aro, poderes y
/// avisos. Tarjeta de papel; aparece y se va con fundido.
class RaceTopView extends StatelessWidget {
  const RaceTopView({super.key, required this.hud});

  final ValueListenable<RaceHud?> hud;

  @override
  Widget build(BuildContext context) {
    return ValueListenableBuilder<RaceHud?>(
      valueListenable: hud,
      builder: (context, h, _) => AnimatedSwitcher(
        duration: UiMotion.change,
        child: h == null ? const SizedBox.shrink() : _card(context, h),
      ),
    );
  }

  Widget _card(BuildContext context, RaceHud h) {
    final k = UiScale.of(context);
    return UiCard(
      key: const ValueKey('carrera'),
      padding: EdgeInsets.symmetric(
          horizontal: UiSpace.lg * k, vertical: UiSpace.sm * k),
      child: Column(
        mainAxisSize: MainAxisSize.min,
        children: [
          Text(
            h.time,
            style: UiText.title(k).copyWith(
              fontFeatures: const [FontFeature.tabularFigures()],
            ),
          ),
          Text(
            h.racers > 1
                ? 'Aro ${h.ring}/${h.rings} · ${h.place}.º de ${h.racers}'
                : 'Aro ${h.ring}/${h.rings}',
            style: UiText.body(k),
          ),
          // Flecha al próximo aro: siempre sabes hacia dónde ir.
          if (h.arrow != null)
            Padding(
              padding: EdgeInsets.only(top: UiSpace.xs * k),
              child: Row(
                mainAxisSize: MainAxisSize.min,
                children: [
                  Transform.rotate(
                    angle: h.arrow!,
                    child: Icon(Icons.navigation,
                        size: 30 * k, color: UiColors.goldInk),
                  ),
                  SizedBox(width: UiSpace.xs * k),
                  Text(
                    '${h.distance ?? ''}'
                    '${h.climb > 0 ? ' ▲ sube' : h.climb < 0 ? ' ▼ baja' : ''}',
                    style: UiText.detail(k),
                  ),
                ],
              ),
            ),
          // Poder (Q), escudo y aletazo (F).
          if (h.power != null || h.shield || h.slapReady)
            Padding(
              padding: EdgeInsets.only(top: UiSpace.xs * k),
              child: Wrap(
                spacing: UiSpace.md * k,
                runSpacing: UiSpace.xs * k,
                children: [
                  if (h.power != null)
                    UiKeyHint(keyLabel: 'Q', action: h.power!),
                  if (h.shield)
                    Text('Escudo activo',
                        style: UiText.body(k, color: UiColors.sky)),
                  if (h.slapReady)
                    const UiKeyHint(keyLabel: 'F', action: 'aletazo'),
                ],
              ),
            ),
          if (h.notice != null)
            Padding(
              padding: EdgeInsets.only(top: UiSpace.xs * k),
              child: Text(h.notice!,
                  style: UiText.subtitle(k, color: UiColors.goldInk)),
            ),
        ],
      ),
    );
  }
}

/// Lo de la carrera que va en el centro: la neblina, la cuenta regresiva
/// grande y, al terminar, el podio de la sala.
class RaceHudView extends StatelessWidget {
  const RaceHudView({super.key, required this.hud});

  final ValueListenable<RaceHud?> hud;

  @override
  Widget build(BuildContext context) {
    final k = UiScale.of(context);
    return ValueListenableBuilder<RaceHud?>(
      valueListenable: hud,
      builder: (context, h, _) {
        final podium = h?.podium;
        return Stack(
          children: [
            // Neblina: la pantalla se nubla un momento.
            Positioned.fill(
              child: AnimatedOpacity(
                opacity: h != null && h.fogged ? 0.55 : 0,
                duration: UiMotion.enter,
                child: const ColoredBox(color: Color(0xFFE8EDF4)),
              ),
            ),
            // Cuenta regresiva: grande, clara y con sombra azulada.
            Align(
              alignment: const Alignment(0, -0.35),
              child: AnimatedSwitcher(
                duration: UiMotion.quick,
                child: h?.countdown == null
                    ? const SizedBox.shrink()
                    : Text(
                        h!.countdown!,
                        key: ValueKey(h.countdown),
                        style: TextStyle(
                          fontSize: 96 * k,
                          fontWeight: FontWeight.w800,
                          color: UiColors.onWorld,
                          shadows: UiShadows.text,
                        ),
                      ),
              ),
            ),
            Align(
              alignment: const Alignment(0, -0.1),
              child: AnimatedSwitcher(
                duration: UiMotion.change,
                child: podium == null
                    ? const SizedBox.shrink()
                    : UiEnter(child: _podium(k, h!, podium)),
              ),
            ),
          ],
        );
      },
    );
  }

  Widget _podium(
          double k, RaceHud h, List<({String name, String time})> podium) =>
      UiCard(
        radius: UiRadius.lg,
        padding: EdgeInsets.all(UiSpace.xl * k),
        child: Column(
          mainAxisSize: MainAxisSize.min,
          children: [
            Text('Llegada', style: UiText.title(k)),
            SizedBox(height: UiSpace.sm * k),
            for (var i = 0; i < podium.length; i++)
              Text(
                '${i + 1}.  ${podium[i].name}  ·  ${podium[i].time}',
                style: UiText.body(k,
                        color: i == 0 ? UiColors.goldInk : UiColors.ink)
                    .copyWith(
                        fontWeight:
                            i == 0 ? FontWeight.w700 : FontWeight.w500),
              ),
            if (h.best != null)
              Padding(
                padding: EdgeInsets.only(top: UiSpace.xs * k),
                child: Text('Tu récord aquí: ${h.best}',
                    style: UiText.detail(k)),
              ),
            SizedBox(height: UiSpace.md * k),
            const UiKeyLegend([
              ('C', 'revancha'),
              ('N', 'otra vez desde el santuario'),
            ]),
          ],
        ),
      );
}
