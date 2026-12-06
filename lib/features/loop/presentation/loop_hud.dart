import 'package:flutter/foundation.dart';
import 'package:material_ui/material_ui.dart';

import 'loop_controller.dart';

/// Arriba al centro, bajo la carrera: contador de plumas, faroles y avisos de nivel
/// (`coop_loop.md` §2). Aparece unos segundos y se va.
class LoopHudView extends StatelessWidget {
  const LoopHudView({super.key, required this.hud});

  final ValueListenable<LoopHud?> hud;

  @override
  Widget build(BuildContext context) {
    return ValueListenableBuilder<LoopHud?>(
      valueListenable: hud,
      builder: (context, h, _) {
        const shadow = [Shadow(blurRadius: 8, color: Colors.black54)];
        return AnimatedOpacity(
          opacity: h == null ? 0 : 1,
          duration: const Duration(milliseconds: 300),
          child: h == null
              ? const SizedBox.shrink()
              : Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  mainAxisSize: MainAxisSize.min,
                  children: [
                    Row(
                      mainAxisSize: MainAxisSize.min,
                      children: [
                        const Icon(Icons.auto_awesome,
                            size: 22, color: Color(0xFFFFD36B), shadows: shadow),
                        const SizedBox(width: 6),
                        Text(
                          h.line,
                          style: TextStyle(
                            fontSize: h.levelUp ? 24 : 17,
                            fontWeight: FontWeight.w600,
                            color: h.levelUp
                                ? const Color(0xFFFFE29A)
                                : Colors.white,
                            shadows: shadow,
                          ),
                        ),
                      ],
                    ),
                    if (h.detail != null)
                      Text(
                        h.detail!,
                        style: const TextStyle(
                            fontSize: 14, color: Colors.white, shadows: shadow),
                      ),
                  ],
                ),
        );
      },
    );
  }
}
