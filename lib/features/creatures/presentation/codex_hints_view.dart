import 'package:material_ui/material_ui.dart';

import '../../../core/ui/ui_components.dart';
import '../../../core/ui/ui_tokens.dart';
import '../domain/codex_hints.dart';
import 'codex_hints_controller.dart';

/// La tarjeta «Pistas» (`codice_v2.md` §3): el mismo papel y ancho que la
/// guía, en su lugar, cuando la guía terminó. Solo se rearma cuando
/// cambia el texto de las pistas.
class CodexHintsCard extends StatelessWidget {
  const CodexHintsCard({super.key, required this.hints});
  final CodexHintsController hints;

  static const double width = 280;

  @override
  Widget build(BuildContext context) =>
      ValueListenableBuilder<List<CodexHint>?>(
        valueListenable: hints.view,
        builder: (context, v, _) => AnimatedSwitcher(
          duration: UiMotion.change * 2,
          switchInCurve: const Interval(0.5, 1, curve: Curves.easeOut),
          switchOutCurve: const Interval(0.5, 1, curve: Curves.easeIn),
          layoutBuilder: (current, previous) => Stack(
            alignment: Alignment.topRight,
            children: [...previous, ?current],
          ),
          child: v == null || v.isEmpty
              ? const SizedBox.shrink()
              : _card(context, v),
        ),
      );

  Widget _card(BuildContext context, List<CodexHint> v) {
    final k = UiScale.of(context);
    return UiCard(
      key: ValueKey(v.map((h) => h.text).join('|')),
      width: width,
      padding: EdgeInsets.fromLTRB(
        UiSpace.md * k,
        UiSpace.sm * k,
        UiSpace.md * k,
        UiSpace.sm * k,
      ),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        mainAxisSize: MainAxisSize.min,
        children: [
          Text('Pistas del Códice', style: UiText.label(k)),
          for (final h in v) ...[
            SizedBox(height: UiSpace.xs * k),
            Row(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Text(
                  _icon(h.kind),
                  style: UiText.detail(k, color: UiColors.moss),
                ),
                SizedBox(width: UiSpace.xs * k),
                Expanded(
                  child: Text(
                    h.text,
                    style: UiText.detail(k, color: UiColors.ink),
                  ),
                ),
              ],
            ),
          ],
          SizedBox(height: UiSpace.xs * k),
          Text(
            'F2 ocultar · J el Códice',
            style: UiText.detail(k, color: UiColors.sky),
          ),
        ],
      ),
    );
  }

  /// Forma además del color (`ui.md` R5).
  static String _icon(HintKind k) => switch (k) {
    HintKind.species => '?',
    HintKind.task => '○',
    HintKind.place => '◇',
    HintKind.legend => '✦',
  };
}
