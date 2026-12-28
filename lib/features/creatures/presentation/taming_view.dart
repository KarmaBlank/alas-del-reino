import 'dart:math' as math;

import 'package:flutter/widgets.dart';

import '../../../core/ui/ui_components.dart';
import '../../../core/ui/ui_tokens.dart';
import '../../world/presentation/world_game.dart';
import '../domain/trust.dart';

/// La doma que se entiende (`criaturas.md` §17.10): los corazones grandes
/// sobre una salvaje y el «¡Le encanta!».
class HeartRow extends StatelessWidget {
  const HeartRow({super.key, required this.tag});

  final HeartTag tag;

  /// Lado de un corazón a 1080p (px, × `UiScale`).
  static const side = 30.0;

  @override
  Widget build(BuildContext context) {
    final k = UiScale.of(context);
    final s = side * k;
    final gap = UiSpace.xs * k;
    return Opacity(
      opacity: 1 - 0.6 * tag.far,
      child: Column(
        mainAxisSize: MainAxisSize.min,
        children: [
          if (tag.loved > 0)
            Opacity(
              // Entra en 0,2 s y se apaga en los últimos 0,3 s (de 1,8).
              opacity: math
                  .min(1.0, math.min((1 - tag.loved) * 9, tag.loved * 6))
                  .clamp(0.0, 1.0),
              child: Padding(
                padding: EdgeInsets.only(bottom: UiSpace.xs * k),
                child: Text(
                  '¡Le encanta!',
                  style: UiText.title(
                    k,
                    color: UiColors.onWorld,
                  ).copyWith(shadows: UiShadows.text),
                ),
              ),
            ),
          if (tag.hint case final hint?)
            Padding(
              padding: EdgeInsets.only(bottom: UiSpace.xs * k),
              child: Text(
                hint,
                textAlign: TextAlign.center,
                style: UiText.body(
                  k,
                  color: UiColors.onWorld,
                ).copyWith(shadows: UiShadows.text),
              ),
            ),
          CustomPaint(
            size: Size(s * Hearts.max + gap * (Hearts.max - 1), s * 1.8),
            painter: _HeartsPainter(tag, s, gap),
          ),
          // Si se monta, chico y debajo (§19.4).
          if (tag.ride case final ride?)
            Text(
              ride,
              style: UiText.detail(
                k,
                color: UiColors.onWorld,
              ).copyWith(shadows: UiShadows.text),
            ),
        ],
      ),
    );
  }
}

class _HeartsPainter extends CustomPainter {
  _HeartsPainter(this.tag, this.side, this.gap);

  final HeartTag tag;
  final double side, gap;

  /// Un corazón de lado [s] con la punta abajo, centrado en el origen.
  static Path _heart(double s) {
    final h = s / 2;
    return Path()
      ..moveTo(0, h * 0.9)
      ..cubicTo(-h * 1.15, h * 0.05, -h * 0.95, -h * 0.95, 0, -h * 0.42)
      ..cubicTo(h * 0.95, -h * 0.95, h * 1.15, h * 0.05, 0, h * 0.9)
      ..close();
  }

  @override
  void paint(Canvas canvas, Size size) {
    final cy = size.height / 2;
    final fill = Paint()..color = UiColors.ember;
    final empty = Paint()..color = UiColors.paper.withValues(alpha: 0.55);
    final ink = Paint()
      ..style = PaintingStyle.stroke
      ..strokeWidth = math.max(1.5, side * 0.08)
      ..strokeJoin = StrokeJoin.round
      ..color = UiColors.ink;
    final heart = _heart(side);
    for (var i = 0; i < Hearts.max; i++) {
      final cx = side / 2 + i * (side + gap);
      final pulse = i == tag.which ? tag.pulse : 0.0;
      canvas
        ..save()
        ..translate(cx, cy);
      if (pulse > 0) {
        // Aro de brillo que se abre y se apaga.
        final glow = Paint()
          ..style = PaintingStyle.stroke
          ..strokeWidth = side * 0.12 * (1 - pulse)
          ..color = UiColors.gold.withValues(alpha: 0.9 * (1 - pulse));
        canvas.drawCircle(Offset.zero, side * (0.5 + 0.9 * pulse), glow);
        // Salta: 1 → 1,7 → 1.
        final scale = 1 + 0.7 * math.sin(math.pi * pulse);
        canvas.scale(scale);
      }
      canvas.drawPath(heart, empty);
      final full = i < tag.hearts;
      final part = i == tag.hearts ? tag.progress : 0.0;
      if (full || part > 0) {
        // El siguiente se llena desde abajo con lo que lleva.
        canvas.save();
        if (!full) {
          final top = side / 2 - side * part;
          canvas.clipRect(Rect.fromLTRB(-side, top, side, side));
        }
        canvas
          ..drawPath(heart, fill)
          ..restore();
      }
      canvas
        ..drawPath(heart, ink)
        ..restore();
    }
  }

  @override
  bool shouldRepaint(_HeartsPainter old) =>
      old.tag != tag || old.side != side || old.gap != gap;
}

/// El aviso grande de la primera vez (`criaturas.md` §17.10.1): los tres
/// caminos, cada uno con su tecla; se cierra solo, con «Entendido»
/// (Enter) o con la X.
class TameIntroCard extends StatelessWidget {
  const TameIntroCard({super.key, required this.show, this.onClose});

  final ValueNotifier<bool> show;

  /// Lo cierra (el botón y la X; la tecla la atiende la página).
  final VoidCallback? onClose;

  /// La tecla que lo cierra, como se escribe en el botón.
  static const closeKey = 'Enter';

  @override
  Widget build(BuildContext context) {
    final k = UiScale.of(context);
    return ValueListenableBuilder<bool>(
      valueListenable: show,
      builder: (context, visible, _) => Align(
        alignment: const Alignment(0, -0.38),
        child: IgnorePointer(
          // Oculto no tapa clics; fuera de la tarjeta, nunca (Align solo
          // prueba a su hijo).
          ignoring: !visible,
          child: UiFade(
            visible: visible,
            child: UiCard(
              highlight: 1,
              padding: EdgeInsets.all(UiSpace.xl * k),
              child: Stack(
                clipBehavior: Clip.none,
                children: [
                  _body(k),
                  Positioned(
                    top: -UiSpace.md * k,
                    right: -UiSpace.md * k,
                    child: _CloseX(k: k, onTap: onClose),
                  ),
                ],
              ),
            ),
          ),
        ),
      ),
    );
  }

  Widget _body(double k) => Column(
    mainAxisSize: MainAxisSize.min,
    crossAxisAlignment: CrossAxisAlignment.start,
    children: [
      Text('Así se gana a una criatura', style: UiText.title(k)),
      SizedBox(height: UiSpace.lg * k),
      const UiKeyHint(
        keyLabel: 'C',
        action: 'Agáchate cerca y quédate tranquilo',
      ),
      SizedBox(height: UiSpace.sm * k),
      const UiKeyHint(
        keyLabel: 'Clic',
        action: 'Con bayas o un pez en la mano, cerca, se lo das (lo que le encanta sale en el Códice, J)',
      ),
      SizedBox(height: UiSpace.sm * k),
      const UiKeyHint(keyLabel: 'Arma', action: 'Si te ataca, véncela'),
      SizedBox(height: UiSpace.lg * k),
      Text('Con 3 ♥: súbete y aguanta · si no se monta, mantén H', style: UiText.subtitle(k)),
      SizedBox(height: UiSpace.lg * k),
      Row(
        mainAxisSize: MainAxisSize.min,
        children: [
          UiButton(label: 'Entendido', primary: true, onTap: onClose),
          SizedBox(width: UiSpace.sm * k),
          const UiKey(closeKey),
        ],
      ),
    ],
  );
}

/// La X de arriba a la derecha del aviso: un círculo de papel con la
/// cruz de tinta.
class _CloseX extends StatelessWidget {
  const _CloseX({required this.k, this.onTap});

  final double k;
  final VoidCallback? onTap;

  @override
  Widget build(BuildContext context) {
    final s = 26 * k;
    return MouseRegion(
      cursor: SystemMouseCursors.click,
      child: GestureDetector(
        onTap: onTap,
        child: Container(
          width: s,
          height: s,
          decoration: BoxDecoration(
            color: UiColors.paperSolid,
            shape: BoxShape.circle,
            border: Border.all(color: UiColors.ink, width: 1.4 * k),
          ),
          child: CustomPaint(painter: _CrossPainter(1.6 * k)),
        ),
      ),
    );
  }
}

/// La cruz de la X: dos trazos de tinta.
class _CrossPainter extends CustomPainter {
  _CrossPainter(this.width);

  final double width;

  @override
  void paint(Canvas canvas, Size size) {
    final p = Paint()
      ..color = UiColors.ink
      ..strokeWidth = width
      ..strokeCap = StrokeCap.round;
    final a = size.shortestSide * 0.32, c = size.center(Offset.zero);
    canvas
      ..drawLine(c + Offset(-a, -a), c + Offset(a, a), p)
      ..drawLine(c + Offset(a, -a), c + Offset(-a, a), p);
  }

  @override
  bool shouldRepaint(_CrossPainter old) => old.width != width;
}
