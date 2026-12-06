import 'package:material_ui/material_ui.dart';

import '../domain/controls.dart';
import 'guide_controller.dart';

/// La tarjeta de «Primeros pasos» (`guia.md` §1). Cambia de paso con un
/// fundido corto.
class GuideCard extends StatelessWidget {
  const GuideCard({super.key, required this.guide});
  final GuideController guide;

  @override
  Widget build(BuildContext context) {
    final small = Theme.of(context).textTheme.bodySmall;
    return ValueListenableBuilder<GuideView?>(
      valueListenable: guide.view,
      builder: (_, v, _) => AnimatedSwitcher(
        duration: const Duration(milliseconds: 400),
        child: v == null
            ? const SizedBox.shrink()
            : Container(
                key: ValueKey('${v.number}-${v.done}'),
                width: 320,
                padding: const EdgeInsets.fromLTRB(14, 10, 14, 12),
                decoration: BoxDecoration(
                  color: const Color(0xC0141A24),
                  borderRadius: BorderRadius.circular(10),
                  border: Border.all(color: const Color(0x66FFD27A)),
                ),
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  mainAxisSize: MainAxisSize.min,
                  children: [
                    Text(
                      v.done
                          ? 'Primeros pasos'
                          : 'Primeros pasos · ${v.number} de ${v.total}',
                      style: small?.copyWith(color: const Color(0xFFFFD27A)),
                    ),
                    const SizedBox(height: 4),
                    Text(v.title,
                        style: Theme.of(context).textTheme.titleSmall
                            ?.copyWith(color: Colors.white)),
                    const SizedBox(height: 4),
                    Text(v.body,
                        style: small?.copyWith(
                            color: Colors.white70, height: 1.35)),
                    if (v.keys.isNotEmpty) ...[
                      const SizedBox(height: 6),
                      Text(v.keys,
                          style: small?.copyWith(
                              color: const Color(0xFFB8E0FF), height: 1.35)),
                    ],
                    const SizedBox(height: 6),
                    Text('F1 controles · F2 ocultar',
                        style: small?.copyWith(
                            color: Colors.white38, fontSize: 10)),
                  ],
                ),
              ),
      ),
    );
  }
}

/// El panel de controles (F1), con todas las teclas por secciones.
class ControlsPanel extends StatelessWidget {
  const ControlsPanel({super.key, required this.guide});
  final GuideController guide;

  @override
  Widget build(BuildContext context) {
    final small = Theme.of(context).textTheme.bodySmall;
    return ValueListenableBuilder<bool>(
      valueListenable: guide.controlsOpen,
      builder: (_, open, _) => AnimatedOpacity(
        opacity: open ? 1 : 0,
        duration: const Duration(milliseconds: 200),
        child: IgnorePointer(
          ignoring: !open,
          child: GestureDetector(
            onTap: guide.closeControls,
            child: Container(
              color: const Color(0x99000000),
              alignment: Alignment.center,
              child: Container(
                constraints:
                    const BoxConstraints(maxWidth: 980, maxHeight: 640),
                margin: const EdgeInsets.all(24),
                padding: const EdgeInsets.all(20),
                decoration: BoxDecoration(
                  color: const Color(0xEE141A24),
                  borderRadius: BorderRadius.circular(12),
                ),
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  mainAxisSize: MainAxisSize.min,
                  children: [
                    Text('Controles',
                        style: Theme.of(context).textTheme.titleLarge
                            ?.copyWith(color: Colors.white)),
                    Text('F1 o Esc para cerrar',
                        style: small?.copyWith(color: Colors.white54)),
                    const SizedBox(height: 12),
                    Flexible(
                      child: SingleChildScrollView(
                        child: Wrap(
                          spacing: 28,
                          runSpacing: 16,
                          children: [
                            for (final (title, rows) in controlSections)
                              SizedBox(
                                width: 290,
                                child: Column(
                                  crossAxisAlignment:
                                      CrossAxisAlignment.start,
                                  children: [
                                    Text(title,
                                        style: small?.copyWith(
                                            color: const Color(0xFFFFD27A),
                                            fontWeight: FontWeight.bold)),
                                    const SizedBox(height: 4),
                                    for (final (k, what) in rows)
                                      Padding(
                                        padding: const EdgeInsets.only(
                                            bottom: 2),
                                        child: Row(
                                          crossAxisAlignment:
                                              CrossAxisAlignment.start,
                                          children: [
                                            SizedBox(
                                              width: 110,
                                              child: Text(k,
                                                  style: small?.copyWith(
                                                      color: const Color(
                                                          0xFFB8E0FF))),
                                            ),
                                            Expanded(
                                              child: Text(what,
                                                  style: small?.copyWith(
                                                      color:
                                                          Colors.white70)),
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
                  ],
                ),
              ),
            ),
          ),
        ),
      ),
    );
  }
}
