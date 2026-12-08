import 'package:flutter/foundation.dart';
import 'package:material_ui/material_ui.dart';

import '../../../core/ui/ui_components.dart';
import '../../../core/ui/ui_tokens.dart';

/// Una de las tres carreras del altar: su nombre, una línea de detalle y
/// si se puede largar ahora (§5.1).
typedef AltarOption = ({String label, String detail, bool ready});

/// Lo que muestra el panel del altar de carreras
/// (`carreras_tierra_agua.md` §5.1).
class AltarPanel {
  const AltarPanel({required this.options, required this.tracks, this.message});

  /// Aérea, de tierra y de agua (1–3).
  final List<AltarOption> options;

  /// Las pistas abiertas más cercanas: «Pista de agua · 820 u, adelante ✓».
  final List<String> tracks;

  /// Un aviso de la última elección (o null).
  final String? message;
}

/// El panel del altar: va en la columna de abajo al centro (zona E,
/// `ui.md` §6), sobre la barra, como el de un aldeano. 1–3 eligen y Esc o
/// E cierran.
class AltarPanelView extends StatelessWidget {
  const AltarPanelView({super.key, required this.panel});

  final ValueListenable<AltarPanel?> panel;

  @override
  Widget build(BuildContext context) => ValueListenableBuilder<AltarPanel?>(
    valueListenable: panel,
    builder: (context, p, _) => AnimatedSwitcher(
      duration: UiMotion.change,
      child: p == null
          ? const SizedBox.shrink()
          : _Card(p, key: const ValueKey('altar')),
    ),
  );
}

class _Card extends StatelessWidget {
  const _Card(this.p, {super.key});
  final AltarPanel p;

  @override
  Widget build(BuildContext context) {
    final k = UiScale.of(context);
    return UiCard(
      width: 540,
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
          Text('Altar de carreras', style: UiText.subtitle(k)),
          Text(
            'Corre desde tu base, solo o con la sala',
            style: UiText.detail(k),
          ),
          SizedBox(height: UiSpace.sm * k),
          for (var i = 0; i < p.options.length; i++)
            Padding(
              padding: EdgeInsets.symmetric(vertical: 3 * k),
              child: _option(k, i, p.options[i]),
            ),
          if (p.message != null) ...[
            SizedBox(height: UiSpace.xs * k),
            Text(p.message!, style: UiText.body(k, color: UiColors.moss)),
          ],
          SizedBox(height: UiSpace.sm * k),
          Text('Pistas abiertas', style: UiText.label(k)),
          if (p.tracks.isEmpty)
            Text('Ninguna cerca todavía', style: UiText.detail(k))
          else
            for (final t in p.tracks) Text(t, style: UiText.detail(k)),
          SizedBox(height: UiSpace.sm * k),
          const UiKeyLegend([('1–3', 'elegir'), ('Esc / E', 'cerrar')]),
        ],
      ),
    );
  }

  Widget _option(double k, int i, AltarOption o) => Row(
    crossAxisAlignment: CrossAxisAlignment.start,
    children: [
      Opacity(opacity: o.ready ? 1 : 0.45, child: UiKey('${i + 1}')),
      SizedBox(width: UiSpace.sm * k),
      Expanded(
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Text(
              o.label,
              style: UiText.body(
                k,
                color: o.ready ? UiColors.ink : UiColors.inkMuted,
              ),
            ),
            Text(o.detail, style: UiText.detail(k)),
          ],
        ),
      ),
    ],
  );
}
