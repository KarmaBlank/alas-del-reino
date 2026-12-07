import 'package:flutter/widgets.dart';

import '../../../core/ui/ui_components.dart';
import '../../../core/ui/ui_tokens.dart';
import 'farm_controller.dart';

/// El aviso de la granja (`granja.md` §4): qué hace el clic con la azada,
/// la semilla, la regadera o lo que llevas.
class FarmHintView extends StatelessWidget {
  const FarmHintView({super.key, required this.controller});
  final FarmController controller;

  @override
  Widget build(BuildContext context) => ValueListenableBuilder<String?>(
        valueListenable: controller.hint,
        builder: (context, text, _) => AnimatedSwitcher(
          duration: UiMotion.quick,
          child: text == null
              ? const SizedBox.shrink()
              : UiPrompt(text, key: ValueKey(text)),
        ),
      );
}
