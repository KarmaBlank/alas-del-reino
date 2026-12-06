import 'package:material_ui/material_ui.dart';

import 'village_controller.dart';

/// Avisos e invitaciones de las aldeas (arriba al centro) y el panel de
/// un aldeano (abajo al centro) (`aldeas_y_liga.md` §11).
class VillageView extends StatelessWidget {
  const VillageView({super.key, required this.controller});

  final VillageController controller;

  static const _shadow = [Shadow(blurRadius: 8, color: Colors.black54)];

  @override
  Widget build(BuildContext context) {
    return Stack(
      children: [
        Positioned(
          top: 150,
          left: 0,
          right: 0,
          child: IgnorePointer(
            child: Center(
              child: ValueListenableBuilder<VillageHud?>(
                valueListenable: controller.hud,
                builder: (context, h, _) => AnimatedOpacity(
                  opacity: h == null ? 0 : 1,
                  duration: const Duration(milliseconds: 300),
                  child: h == null
                      ? const SizedBox.shrink()
                      : Column(
                          mainAxisSize: MainAxisSize.min,
                          children: [
                            Text(
                              h.line,
                              style: const TextStyle(
                                fontSize: 18,
                                fontWeight: FontWeight.w600,
                                color: Color(0xFFFFE6B0),
                                shadows: _shadow,
                              ),
                            ),
                            if (h.detail != null)
                              Text(
                                h.detail!,
                                style: const TextStyle(
                                  fontSize: 14,
                                  color: Colors.white,
                                  shadows: _shadow,
                                ),
                              ),
                          ],
                        ),
                ),
              ),
            ),
          ),
        ),
        Positioned(
          left: 0,
          right: 0,
          bottom: 120,
          child: IgnorePointer(
            child: Center(
              child: ValueListenableBuilder<VillagePanel?>(
                valueListenable: controller.panel,
                builder: (context, p, _) =>
                    p == null ? const SizedBox.shrink() : _Panel(p),
              ),
            ),
          ),
        ),
      ],
    );
  }
}

class _Panel extends StatelessWidget {
  const _Panel(this.p);
  final VillagePanel p;

  @override
  Widget build(BuildContext context) {
    const dim = TextStyle(fontSize: 13, color: Color(0xFFCFC6B4));
    return Container(
      constraints: const BoxConstraints(maxWidth: 520),
      padding: const EdgeInsets.fromLTRB(18, 14, 18, 14),
      decoration: BoxDecoration(
        color: const Color(0xE0201A14),
        borderRadius: BorderRadius.circular(10),
        border: Border.all(color: const Color(0x66E8C890)),
      ),
      child: Column(
        mainAxisSize: MainAxisSize.min,
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Text(
            p.title,
            style: const TextStyle(
              fontSize: 19,
              fontWeight: FontWeight.w700,
              color: Color(0xFFFFE6B0),
            ),
          ),
          Text(p.subtitle, style: dim),
          const SizedBox(height: 8),
          Text(
            '«${p.talk}»',
            style: const TextStyle(
              fontSize: 15,
              fontStyle: FontStyle.italic,
              color: Colors.white,
            ),
          ),
          if (p.message != null) ...[
            const SizedBox(height: 6),
            Text(
              p.message!,
              style: const TextStyle(fontSize: 14, color: Color(0xFF9FE0A8)),
            ),
          ],
          const SizedBox(height: 10),
          for (var i = 0; i < p.options.length && i < 6; i++)
            Padding(
              padding: const EdgeInsets.symmetric(vertical: 2),
              child: Text(
                '${i + 1}  ${p.options[i]}',
                style: const TextStyle(fontSize: 15, color: Colors.white),
              ),
            ),
          const SizedBox(height: 8),
          const Text('Esc o E: cerrar', style: dim),
        ],
      ),
    );
  }
}
