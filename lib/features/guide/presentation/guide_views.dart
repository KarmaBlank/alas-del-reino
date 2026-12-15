import 'dart:async';

import 'package:material_ui/material_ui.dart';

import '../../../core/ui/ui_components.dart';
import '../../../core/ui/ui_tokens.dart';
import '../domain/combat_course.dart';
import '../domain/controls.dart';
import 'guide_controller.dart';
import 'practice_controller.dart';
import '../../../core/session/paused_features.dart';

/// La tarjeta de «Primeros pasos» (`guia.md` §1), en papel del cuaderno
/// (`ui.md`). Cambia de paso en dos tiempos: el paso viejo se desvanece
/// del todo y recién entonces aparece el nuevo (nunca se superponen).
class GuideCard extends StatelessWidget {
  const GuideCard({super.key, required this.guide});
  final GuideController guide;

  /// Ancho a 1080 p (antes 340: tapaba el mundo, `ui.md` §13.5).
  static const double width = 280;

  /// Cuánto se ve el texto largo de un paso antes de plegarse.
  static const expandedFor = Duration(seconds: 10);

  @override
  Widget build(BuildContext context) {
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
            : GuideStepCard(
                key: ValueKey('${v.number}-${v.done}-${v.header}-${v.title}'),
                view: v,
              ),
      ),
    );
  }
}

/// La tarjeta en sí (`ui.md` §13.5): 280 de ancho y textos de detalle.
/// Al llegar un paso muestra todo; a los [GuideCard.expandedFor] se pliega a
/// rótulo, título y teclas para no tapar el mundo. F2 la oculta.
/// Un paso o subpaso nuevo (otro título) la vuelve a abrir.
class GuideStepCard extends StatefulWidget {
  const GuideStepCard({super.key, required this.view});
  final GuideView view;

  @override
  State<GuideStepCard> createState() => _GuideStepCardState();
}

class _GuideStepCardState extends State<GuideStepCard> {
  bool _folded = false;
  Timer? _timer;

  @override
  void initState() {
    super.initState();
    _timer = Timer(GuideCard.expandedFor, () {
      if (mounted) setState(() => _folded = true);
    });
  }

  @override
  void dispose() {
    _timer?.cancel();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    final k = UiScale.of(context);
    final v = widget.view;
    return UiCard(
      width: GuideCard.width,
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
          Text(
            v.header ??
                (v.done
                    ? 'Primeros pasos'
                    : 'Primeros pasos · ${v.number} de ${v.total}'),
            style: UiText.label(k),
          ),
          SizedBox(height: UiSpace.xs * k),
          Text(
            v.title,
            style: UiText.body(k).copyWith(fontWeight: FontWeight.w700),
          ),
          // El contador del paso, siempre a la vista (tutorial_combate §4).
          if (v.progress != null) ...[
            SizedBox(height: UiSpace.xs * k),
            Text(
              v.progress!,
              style: UiText.body(k).copyWith(
                fontWeight: FontWeight.w700,
                color: UiColors.sky,
              ),
            ),
          ],
          AnimatedSize(
            duration: UiMotion.change,
            curve: UiMotion.curveIn,
            alignment: Alignment.topLeft,
            child: _folded
                ? const SizedBox(width: double.infinity)
                : Padding(
                    padding: EdgeInsets.only(top: UiSpace.xs * k),
                    child: Text(
                      v.body,
                      style: UiText.detail(k, color: UiColors.ink),
                    ),
                  ),
          ),
          if (v.keys.isNotEmpty) ...[
            SizedBox(height: UiSpace.xs * k),
            Text(v.keys, style: UiText.detail(k, color: UiColors.sky)),
          ],
          SizedBox(height: UiSpace.xs * k),
          const _SmallKeyHint('F2', 'ocultar'),
        ],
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
                // Las carreras, en pausa (dueño 2026-12-11).
                if (!(Paused.races && title == 'Carreras'))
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
                                    style: UiText.detail(
                                      k,
                                      color: UiColors.ink,
                                    ),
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

/// La tira del armero (`tutorial_combate.md` §5): los 4 estilos con su
/// número y su línea; el que llevas, marcado.
class RackStrip extends StatelessWidget {
  const RackStrip({super.key, required this.practice});
  final PracticeController practice;

  @override
  Widget build(BuildContext context) {
    final k = UiScale.of(context);
    return ValueListenableBuilder<bool>(
      valueListenable: practice.choosing,
      builder: (_, open, _) {
        if (!open) return const SizedBox.shrink();
        final course = practice.guide.course;
        return Center(
          child: UiCard(
            padding: EdgeInsets.all(UiSpace.md * k),
            child: Column(
              mainAxisSize: MainAxisSize.min,
              children: [
                Text('Armero · elige tu estilo', style: UiText.label(k)),
                SizedBox(height: UiSpace.sm * k),
                Row(
                  mainAxisSize: MainAxisSize.min,
                  children: [
                    for (final (i, s) in CourseStyle.values.indexed)
                      Padding(
                        padding: EdgeInsets.symmetric(
                          horizontal: UiSpace.xs * k,
                        ),
                        child: SizedBox(
                          width: 132 * k,
                          child: Column(
                            mainAxisSize: MainAxisSize.min,
                            children: [
                              UiKey('${i + 1}'),
                              SizedBox(height: UiSpace.xs * k),
                              Text(
                                s.label,
                                style: UiText.subtitle(k),
                                textAlign: TextAlign.center,
                              ),
                              Text(
                                course.style == s ? 'lo llevas' : s.line,
                                style: UiText.detail(
                                  k,
                                  color: course.style == s
                                      ? UiColors.sky
                                      : UiColors.inkMuted,
                                ),
                                textAlign: TextAlign.center,
                              ),
                            ],
                          ),
                        ),
                      ),
                  ],
                ),
                SizedBox(height: UiSpace.sm * k),
                Text(
                  course.active
                      ? 'Durante el circuito puedes cambiar cuando quieras'
                      : course.style == null
                      ? 'Los otros estilos se fabrican después'
                      : course.swapUsed
                      ? 'Ya usaste tu cambio'
                      : 'Puedes cambiar una vez',
                  style: UiText.detail(k),
                ),
              ],
            ),
          ),
        );
      },
    );
  }
}
