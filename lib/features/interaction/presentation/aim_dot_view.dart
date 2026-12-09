import 'package:flutter/scheduler.dart';
import 'package:material_ui/material_ui.dart';

import '../../../core/ui/ui_tokens.dart';
import '../domain/aim_dot.dart';

/// El punto de mira en el centro exacto (`recursos.md` §5.1.1): blanco
/// con borde oscuro; dorado suave y un poco más grande si lo que está
/// bajo él tiene acción a tu alcance. Pregunta cada cuadro y se rearma
/// solo cuando algo cambia.
class AimDotView extends StatefulWidget {
  const AimDotView({super.key, required this.visible, required this.action});

  /// Si se ve ([AimDot.visible]).
  final bool Function() visible;

  /// Si lo que está bajo el punto tiene acción a tu alcance.
  final bool Function() action;

  @override
  State<AimDotView> createState() => _AimDotViewState();
}

class _AimDotViewState extends State<AimDotView>
    with SingleTickerProviderStateMixin {
  late final Ticker _ticker;
  bool _visible = false;
  bool _action = false;

  @override
  void initState() {
    super.initState();
    _visible = widget.visible();
    _action = widget.action();
    _ticker = createTicker((_) {
      final v = widget.visible();
      final a = v && widget.action();
      if (v != _visible || a != _action) {
        setState(() {
          _visible = v;
          _action = a;
        });
      }
    })..start();
  }

  @override
  void dispose() {
    _ticker.dispose();
    super.dispose();
  }

  static const _dur = Duration(milliseconds: 120);

  @override
  Widget build(BuildContext context) {
    final k = UiScale.of(context);
    final side = AimDot.sizeFor(_action) * k;
    final b = AimDot.border * k;
    return RepaintBoundary(
      child: Center(
        child: AnimatedOpacity(
          opacity: _visible ? 1 : 0,
          duration: _dur,
          child: AnimatedContainer(
            duration: _dur,
            curve: Curves.easeOut,
            width: side + 2 * b,
            height: side + 2 * b,
            decoration: BoxDecoration(
              shape: BoxShape.circle,
              color: _action ? _gold : Colors.white,
              border: Border.all(
                color: Colors.black.withValues(alpha: 0.45),
                width: b,
              ),
            ),
          ),
        ),
      ),
    );
  }

  /// Dorado suave (como el oro del cuaderno, más claro para leerse).
  static const _gold = Color(0xFFFFD873);
}
