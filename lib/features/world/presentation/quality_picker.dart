import 'package:material_ui/material_ui.dart';

import '../../../core/ui/ui_tokens.dart';
import '../domain/render_quality.dart';

/// Los botones de calidad de los ajustes (`render_quality.md`, `ui.md`).
///
/// Eligen **al apretar** el botón del mouse (`onPointerDown`), no al
/// soltar: un tap común esperaba el pointer-up y competía en la arena de
/// gestos con el desplazamiento del panel y con la captura del mouse del
/// mundo, y en la prueba del build «no respondían». Además se tragan el
/// clic (opaco): nunca llega al mundo ni lo captura.
class QualityPicker extends StatelessWidget {
  const QualityPicker({
    super.key,
    required this.selected,
    required this.onPick,
  });

  final QualityMode selected;
  final ValueChanged<QualityMode> onPick;

  @override
  Widget build(BuildContext context) => Wrap(
        spacing: 4,
        runSpacing: 4,
        children: [
          for (final m in QualityMode.values)
            _QualityButton(
              mode: m,
              selected: m == selected,
              onPick: onPick,
            ),
        ],
      );
}

class _QualityButton extends StatefulWidget {
  const _QualityButton({
    required this.mode,
    required this.selected,
    required this.onPick,
  });

  final QualityMode mode;
  final bool selected;
  final ValueChanged<QualityMode> onPick;

  @override
  State<_QualityButton> createState() => _QualityButtonState();
}

class _QualityButtonState extends State<_QualityButton> {
  bool _hover = false;

  @override
  Widget build(BuildContext context) {
    final on = widget.selected;
    return MouseRegion(
      cursor: SystemMouseCursors.click,
      onEnter: (_) => setState(() => _hover = true),
      onExit: (_) => setState(() => _hover = false),
      child: Listener(
        behavior: HitTestBehavior.opaque,
        onPointerDown: (_) {
          if (!on) widget.onPick(widget.mode);
        },
        child: Semantics(
          button: true,
          selected: on,
          label: 'Calidad ${widget.mode.label}',
          child: AnimatedContainer(
            duration: UiMotion.quick,
            padding: const EdgeInsets.symmetric(horizontal: 10, vertical: 4),
            decoration: BoxDecoration(
              color: on
                  ? UiColors.gold.withValues(alpha: 0.28)
                  : _hover
                      ? UiColors.ink.withValues(alpha: 0.08)
                      : Colors.transparent,
              borderRadius: BorderRadius.circular(12),
              border: Border.all(
                color: on ? UiColors.gold : UiColors.inkMuted,
                width: on ? 1.5 : 1,
              ),
            ),
            child: Text(
              on ? '✓ ${widget.mode.label}' : widget.mode.label,
              style: const TextStyle(
                fontSize: UiFontSize.tiny,
                color: UiColors.ink,
              ),
            ),
          ),
        ),
      ),
    );
  }
}
