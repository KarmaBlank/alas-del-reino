import 'package:flutter/foundation.dart';
import 'package:material_ui/material_ui.dart';

import '../../../core/ui/ui_components.dart';
import '../../../core/ui/ui_tokens.dart';
import 'loop_controller.dart';

/// Plumas, faroles y avisos de nivel (`coop_loop.md` §2), en la columna de
/// arriba al centro (zona B, `ui.md` §6). Tarjeta de papel que aparece
/// unos segundos y se va con fundido; al subir de nivel, borde de oro.
class LoopHudView extends StatelessWidget {
  const LoopHudView({super.key, required this.hud});

  final ValueListenable<LoopHud?> hud;

  @override
  Widget build(BuildContext context) {
    final k = UiScale.of(context);
    return ValueListenableBuilder<LoopHud?>(
      valueListenable: hud,
      builder: (context, h, _) => AnimatedSwitcher(
        duration: UiMotion.change,
        child: h == null
            ? const SizedBox.shrink()
            : UiCard(
                key: ValueKey(h.levelUp),
                highlight: h.levelUp ? 1 : 0,
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  mainAxisSize: MainAxisSize.min,
                  children: [
                    Row(
                      mainAxisSize: MainAxisSize.min,
                      children: [
                        Icon(Icons.auto_awesome,
                            size: 22 * k, color: UiColors.gold),
                        SizedBox(width: UiSpace.sm * k),
                        Text(
                          h.line,
                          style: h.levelUp
                              ? UiText.subtitle(k, color: UiColors.goldInk)
                              : UiText.body(k)
                                  .copyWith(fontWeight: FontWeight.w700),
                        ),
                      ],
                    ),
                    if (h.detail != null)
                      Text(h.detail!, style: UiText.detail(k)),
                  ],
                ),
              ),
      ),
    );
  }
}
