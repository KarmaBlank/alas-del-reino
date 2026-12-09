import 'package:flutter/widgets.dart';

import '../../../core/ui/ui_components.dart';
import '../../../core/ui/ui_tokens.dart';
import 'dig_controller.dart';

/// La pista del pico (`picar.md` §1): cómo picar y aplanar.
class DigHintView extends StatelessWidget {
  const DigHintView({super.key, required this.controller});
  final DigController controller;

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
