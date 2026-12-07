import 'package:material_ui/material_ui.dart';

import '../../../core/ui/ui_components.dart';
import '../../../core/ui/ui_tokens.dart';
import '../domain/controls.dart';
import 'guide_controller.dart';

/// La tarjeta de «Primeros pasos» (`guia.md` §1), en papel del cuaderno
/// (`ui.md`). Cambia de paso en dos tiempos: el paso viejo se desvanece
/// del todo y recién entonces aparece el nuevo (nunca se superponen).
class GuideCard extends StatelessWidget {
  const GuideCard({super.key, required this.guide});
  final GuideController guide;

  @override
  Widget build(BuildContext context) {
    final k = UiScale.of(context);
    return ValueListenableBuilder<GuideView?>(
      valueListenable: guide.view,
      builder: (_, v, _) => AnimatedSwitcher(
        // La mitad del tiempo para irse y la otra mitad para entrar.
        duration: UiMotion.change * 2,
        switchInCurve: const Interval(0.5, 1, curve: Curves.easeOut),
        switchOutCurve: const Interval(0.5, 1, curve: Curves.easeIn),
        // Arriba a la derecha, como la columna donde va (sin saltar al
        // cambiar de alto).
        layoutBuilder: (current, previous) => Stack(
          alignment: Alignment.topRight,
          children: [...previous, ?current],
        ),
        child: v == null
            ? const SizedBox.shrink()
            : UiCard(
                key: ValueKey('${v.number}-${v.done}'),
                width: 340,
                padding: EdgeInsets.fromLTRB(
                  UiSpace.lg * k,
                  UiSpace.md * k,
                  UiSpace.lg * k,
                  UiSpace.md * k,
                ),
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  mainAxisSize: MainAxisSize.min,
                  children: [
                    Text(
                      v.done
                          ? 'Primeros pasos'
                          : 'Primeros pasos · ${v.number} de ${v.total}',
                      style: UiText.label(k),
                    ),
                    SizedBox(height: UiSpace.xs * k),
                    Text(v.title, style: UiText.subtitle(k)),
                    SizedBox(height: UiSpace.xs * k),
                    Text(v.body, style: UiText.body(k)),
                    if (v.keys.isNotEmpty) ...[
                      SizedBox(height: UiSpace.sm * k),
                      Text(
                        v.keys,
                        style: UiText.detail(k, color: UiColors.sky),
                      ),
                    ],
                    SizedBox(height: UiSpace.sm * k),
                    Wrap(
                      spacing: UiSpace.md * k,
                      runSpacing: UiSpace.xs * k,
                      children: const [
                        _SmallKeyHint('F1', 'controles'),
                        _SmallKeyHint('F2', 'ocultar'),
                      ],
                    ),
                  ],
                ),
              ),
      ),
    );
  }
}

/// Pista de tecla al pie de una tarjeta: píldora y texto en detalle.
class _SmallKeyHint extends StatelessWidget {
  const _SmallKeyHint(this.keyLabel, this.action);
  final String keyLabel, action;

  @override
  Widget build(BuildContext context) {
    final k = UiScale.of(context);
    return Row(
      mainAxisSize: MainAxisSize.min,
      children: [
        UiKey(keyLabel),
        SizedBox(width: UiSpace.xs * k),
        Text(action, style: UiText.detail(k)),
      ],
    );
  }
}

/// El panel de controles (F1), con todas las teclas por secciones: cada
/// tecla en su píldora y la acción al lado (`ui.md` §7, panel modal).
class ControlsPanel extends StatelessWidget {
  const ControlsPanel({super.key, required this.guide});
  final GuideController guide;

  @override
  Widget build(BuildContext context) {
    final k = UiScale.of(context);
    return ValueListenableBuilder<bool>(
      valueListenable: guide.controlsOpen,
      builder: (_, open, _) => UiPanel(
        open: open,
        title: 'Controles',
        closeHint: 'F1 o Esc cerrar',
        onClose: guide.closeControls,
        maxWidth: 1100,
        maxHeight: 760,
        child: SingleChildScrollView(
          child: Wrap(
            spacing: UiSpace.xl * k,
            runSpacing: UiSpace.lg * k,
            children: [
              for (final (title, rows) in controlSections)
                SizedBox(
                  width: 320 * k,
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      UiSectionTitle(title),
                      for (final (key, what) in rows)
                        Padding(
                          padding: EdgeInsets.only(bottom: UiSpace.xs * k),
                          child: Row(
                            crossAxisAlignment: CrossAxisAlignment.center,
                            children: [
                              SizedBox(
                                width: 128 * k,
                                child: Align(
                                  alignment: Alignment.centerLeft,
                                  child: UiKey(key),
                                ),
                              ),
                              SizedBox(width: UiSpace.sm * k),
                              Expanded(
                                child: Text(
                                  what,
                                  style: UiText.detail(k, color: UiColors.ink),
                                ),
                              ),
                            ],
                          ),
                        ),
                    ],
                  ),
                ),
            ],
          ),
        ),
      ),
    );
  }
}
