import 'dart:math' as math;

import 'package:flutter/widgets.dart';

import 'wild_controller.dart';

/// HUD de la fase 8 (`pesca_y_cocina.md` §4.2, §5.3, §6.1): barra de
/// pesca, carga del lance, arco de aliento y efectos de comida. Un solo
/// `CustomPainter` que se repinta con [WildController.hudTick]: no
/// reconstruye widgets por cuadro.
class WildHudView extends StatelessWidget {
  const WildHudView(this.controller, {super.key});
  final WildController controller;

  @override
  Widget build(BuildContext context) => IgnorePointer(
        child: CustomPaint(
          size: Size.infinite,
          painter: _HudPainter(controller.hud, controller.hudTick),
        ),
      );
}

class _HudPainter extends CustomPainter {
  _HudPainter(this.hud, Listenable tick) : super(repaint: tick);
  final WildHud hud;

  static const _ink = Color(0xFF3D2E1F);
  static const _paper = Color(0xF2F3EAD7);
  static final Paint _stroke = Paint()
    ..color = _ink
    ..style = PaintingStyle.stroke
    ..strokeWidth = 2;

  @override
  void paint(Canvas canvas, Size size) {
    final k = (size.shortestSide / 900).clamp(0.6, 1.6);
    final center = size.center(Offset.zero);

    // Carga del lance: barrita bajo la mira.
    if (hud.charge >= 0) {
      final r = Rect.fromCenter(
          center: center + Offset(0, 46 * k), width: 120 * k, height: 10 * k);
      final rr = RRect.fromRectAndRadius(r, Radius.circular(5 * k));
      canvas.drawRRect(rr, Paint()..color = _paper);
      canvas.drawRRect(
          RRect.fromRectAndRadius(
              Rect.fromLTWH(r.left, r.top, r.width * hud.charge, r.height),
              Radius.circular(5 * k)),
          Paint()..color = const Color(0xFF6FA0C8));
      canvas.drawRRect(rr, _stroke);
    }

    // Barra de pesca: vertical, a la derecha de la mira.
    if (hud.reel) {
      final h = 220 * k, w = 34 * k;
      final r = Rect.fromLTWH(center.dx + 120 * k, center.dy - h / 2, w, h);
      final rr = RRect.fromRectAndRadius(r, Radius.circular(8 * k));
      canvas.drawRRect(rr, Paint()..color = _paper);
      // Zona (0 abajo).
      final zt = r.bottom - (hud.zonePos + hud.zoneSize) * h;
      canvas.drawRRect(
          RRect.fromRectAndRadius(
              Rect.fromLTWH(r.left + 3 * k, zt, w - 6 * k, hud.zoneSize * h),
              Radius.circular(6 * k)),
          Paint()..color = const Color(0xAA7DAE55));
      // Pez.
      final fy = r.bottom - hud.fishPos * h;
      final fish = Path()
        ..moveTo(r.left + 8 * k, fy)
        ..quadraticBezierTo(r.center.dx, fy - 8 * k, r.right - 10 * k, fy)
        ..quadraticBezierTo(r.center.dx, fy + 8 * k, r.left + 8 * k, fy)
        ..moveTo(r.right - 10 * k, fy)
        ..lineTo(r.right - 4 * k, fy - 5 * k)
        ..lineTo(r.right - 4 * k, fy + 5 * k)
        ..close();
      canvas.drawPath(fish, Paint()..color = const Color(0xFF4F7F8F));
      canvas.drawPath(fish, _stroke..strokeWidth = 1.5);
      canvas.drawRRect(rr, _stroke..strokeWidth = 2);
      // Progreso: columna fina al lado.
      final pr = Rect.fromLTWH(r.right + 6 * k, r.top, 8 * k, h);
      canvas.drawRect(pr, Paint()..color = _paper);
      canvas.drawRect(
          Rect.fromLTWH(pr.left, pr.bottom - hud.progress * h, pr.width,
              hud.progress * h),
          Paint()..color = const Color(0xFFE79A2A));
      canvas.drawRect(pr, _stroke);
    }

    // Aliento: arco de burbujas junto a la mira (solo si no está lleno).
    if (hud.breath >= 0) {
      const n = 10;
      final full = (hud.breath * n).ceil();
      for (var i = 0; i < n; i++) {
        final a = -math.pi * 0.75 + i / (n - 1) * math.pi * 0.5;
        final p = center + Offset(math.cos(a), math.sin(a)) * 40 * k +
            Offset(-30 * k, 0);
        final on = i < full;
        canvas.drawCircle(
            p,
            4.5 * k,
            Paint()
              ..color = on
                  ? (hud.breath < 0.25
                      ? const Color(0xFFE76A4A)
                      : const Color(0xFFBFE3F2))
                  : const Color(0x33FFFFFF));
        if (on) canvas.drawCircle(p, 4.5 * k, _stroke..strokeWidth = 1.2);
      }
    }

    // Efectos de comida: abajo a la izquierda, sobre la barra.
    if (hud.meals.isNotEmpty) {
      var y = size.height - 120 * k;
      for (final t in hud.meals.reversed) {
        final tp = TextPainter(
          text: TextSpan(
              text: t,
              style: TextStyle(
                  color: _ink, fontSize: 14 * k, fontWeight: FontWeight.w600)),
          textDirection: TextDirection.ltr,
        )..layout();
        final box = Rect.fromLTWH(
            16 * k, y - tp.height - 6 * k, tp.width + 16 * k, tp.height + 8 * k);
        canvas.drawRRect(RRect.fromRectAndRadius(box, Radius.circular(6 * k)),
            Paint()..color = _paper);
        tp.paint(canvas, Offset(box.left + 8 * k, box.top + 4 * k));
        y = box.top - 4 * k;
      }
    }
  }

  @override
  bool shouldRepaint(_HudPainter old) => old.hud != hud;
}
