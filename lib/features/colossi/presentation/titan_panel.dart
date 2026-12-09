import 'package:flutter/foundation.dart';
import 'package:material_ui/material_ui.dart';

import '../../../core/ui/ui_components.dart';
import '../../../core/ui/ui_tokens.dart';

/// Lo que muestra el panel del titán domado (`colosales.md` §11.4).
class TitanPanel {
  const TitanPanel({
    required this.title,
    required this.state,
    required this.options,
    this.message,
  });

  /// «Tortuga de montaña».
  final String title;

  /// «Parada», «Va a su destino · 2,1 km», «Pasea a su aire».
  final String state;

  /// Ir, Parar/Seguir y Pasear (1–3): nombre y detalle.
  final List<({String label, String detail})> options;

  /// Un aviso de la última orden (o null).
  final String? message;
}

/// El panel del titán: abajo al centro (zona E, `ui.md` §6), como el del
/// altar. 1–3 eligen y Esc o E cierran.
class TitanPanelView extends StatelessWidget {
  const TitanPanelView({super.key, required this.panel});

  final ValueListenable<TitanPanel?> panel;

  @override
  Widget build(BuildContext context) => ValueListenableBuilder<TitanPanel?>(
    valueListenable: panel,
    builder: (context, p, _) => AnimatedSwitcher(
      duration: UiMotion.change,
      child: p == null
          ? const SizedBox.shrink()
          : _Card(p, key: const ValueKey('titan')),
    ),
  );
}

class _Card extends StatelessWidget {
  const _Card(this.p, {super.key});
  final TitanPanel p;

  @override
  Widget build(BuildContext context) {
    final k = UiScale.of(context);
    return UiCard(
      width: 480,
      padding: EdgeInsets.fromLTRB(
        UiSpace.lg * k,
        UiSpace.md * k,
        UiSpace.lg * k,
        UiSpace.md * k,
      ),
      child: Column(
        mainAxisSize: MainAxisSize.min,
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Text(p.title, style: UiText.subtitle(k)),
          Text(p.state, style: UiText.detail(k)),
          SizedBox(height: UiSpace.sm * k),
          for (var i = 0; i < p.options.length; i++)
            Padding(
              padding: EdgeInsets.symmetric(vertical: 3 * k),
              child: Row(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  UiKey('${i + 1}'),
                  SizedBox(width: UiSpace.sm * k),
                  Expanded(
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        Text(p.options[i].label, style: UiText.body(k)),
                        Text(p.options[i].detail, style: UiText.detail(k)),
                      ],
                    ),
                  ),
                ],
              ),
            ),
          if (p.message != null) ...[
            SizedBox(height: UiSpace.xs * k),
            Text(p.message!, style: UiText.body(k, color: UiColors.moss)),
          ],
          SizedBox(height: UiSpace.sm * k),
          const UiKeyLegend([('1–3', 'elegir'), ('Esc / E', 'cerrar')]),
        ],
      ),
    );
  }
}
