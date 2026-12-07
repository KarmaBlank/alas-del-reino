import 'package:flutter/foundation.dart';
import 'package:material_ui/material_ui.dart';

import '../../../core/ui/ui_tokens.dart';
import '../domain/radar.dart';

/// Radar de los demás jugadores (`coop.md` §6.1): arriba es hacia donde
/// miras; los que están lejos quedan en el borde con su distancia.
class CoopRadar extends StatelessWidget {
  const CoopRadar({super.key, required this.blips, this.size = 150});

  final ValueListenable<List<RadarBlip>> blips;
  final double size;

  /// Un color fijo por jugador (por su id en la sala).
  static const palette = [
    Color(0xFFFFC857),
    Color(0xFF7FD8FF),
    Color(0xFFFF8FAB),
    Color(0xFFB8F28C),
    Color(0xFFD7A6FF),
  ];

  static Color colorOf(int id) =>
      // Negativos: lugares; el claro de práctica (−2) en naranja como su
      // banderín, los santuarios dorados.
      id == -2
          ? const Color(0xFFFF9E38)
          : id < 0
              ? const Color(0xFFFFC94D)
              : palette[id % palette.length];

  @override
  Widget build(BuildContext context) {
    // Crece con la ventana (`ui.md` R3); `size` es a 1080 p.
    final k = UiScale.of(context);
    return ValueListenableBuilder<List<RadarBlip>>(
      valueListenable: blips,
      builder: (context, list, _) => AnimatedSwitcher(
        duration: UiMotion.change,
        child: list.isEmpty
            ? const SizedBox.shrink()
            : IgnorePointer(
                child: SizedBox(
                  width: size * k,
                  height: size * k,
                  child: CustomPaint(painter: _RadarPainter(list, k)),
                ),
              ),
      ),
    );
  }
}

class _RadarPainter extends CustomPainter {
  _RadarPainter(this.blips, this.k);
  final List<RadarBlip> blips;
  final double k;

  @override
  void paint(Canvas canvas, Size size) {
    final c = size.center(Offset.zero);
    final r = size.shortestSide / 2;
    // Papel del cuaderno (`ui.md`): fondo, borde de tinta y anillos tenues.
    canvas.drawCircle(c + Offset(0, 3 * k), r - 1, Paint()
      ..color = UiColors.shadow
      ..maskFilter = MaskFilter.blur(BlurStyle.normal, 5 * k));
    canvas.drawCircle(c, r - 1, Paint()..color = UiColors.paper);
    canvas.drawCircle(
        c,
        r - 1,
        Paint()
          ..style = PaintingStyle.stroke
          ..strokeWidth = 1.6 * k
          ..color = UiColors.inkSoft);
    final ring = Paint()
      ..style = PaintingStyle.stroke
      ..strokeWidth = 1
      ..color = UiColors.inkFaint;
    canvas.drawCircle(c, r * 0.5, ring);
    canvas.drawLine(c - Offset(0, r - 6), c + Offset(0, r - 6), ring);
    canvas.drawLine(c - Offset(r - 6, 0), c + Offset(r - 6, 0), ring);

    // Tú: triángulo hacia arriba.
    final me = Path()
      ..moveTo(c.dx, c.dy - 7)
      ..lineTo(c.dx + 5, c.dy + 5)
      ..lineTo(c.dx, c.dy + 2)
      ..lineTo(c.dx - 5, c.dy + 5)
      ..close();
    canvas.drawPath(me, Paint()..color = UiColors.ink);

    final inner = r - 8;
    for (final b in blips) {
      final color = CoopRadar.colorOf(b.id);
      var v = Offset(b.x * inner, -b.y * inner);
      // Muy cerca: se separa un poco del centro para no tapar tu flecha.
      if (v.distance < 14 && b.distance > 0.5) {
        v = v.distance < 1e-6 ? const Offset(0, -14) : v / v.distance * 14;
      }
      final p = c + v;
      final stroke = Paint()
        ..style = PaintingStyle.stroke
        ..strokeWidth = 1.2
        ..color = UiColors.ink;
      if (b.id == -2) {
        // El claro de práctica: un rombo ⟡, como en la tarjeta de la guía.
        final s = (b.edge ? 6 : 7) * k;
        final d = Path()
          ..moveTo(p.dx, p.dy - s)
          ..lineTo(p.dx + s * 0.75, p.dy)
          ..lineTo(p.dx, p.dy + s)
          ..lineTo(p.dx - s * 0.75, p.dy)
          ..close();
        canvas
          ..drawPath(d, Paint()..color = color)
          ..drawPath(d, stroke);
      } else {
        canvas
          ..drawCircle(p, b.edge ? 4 : 5, Paint()..color = color)
          ..drawCircle(p, b.edge ? 4 : 5, stroke);
      }
      final arrow = switch (b.height) { 1 => ' ▲', -1 => ' ▼', _ => '' };
      final label = b.edge
          ? '${b.name}$arrow\n${Radar.formatDistance(b.distance)}'
          : '${b.name}$arrow';
      final tp = TextPainter(
        text: TextSpan(
          text: label,
          // Tinta sobre papel; el color del jugador va en el punto.
          style: TextStyle(
            color: UiColors.ink,
            fontSize: UiFontSize.tiny * k,
            fontWeight: FontWeight.w700,
            height: 1.1,
            shadows: const [Shadow(blurRadius: 3, color: UiColors.paperSolid)],
          ),
        ),
        textAlign: TextAlign.center,
        textDirection: TextDirection.ltr,
      )..layout(maxWidth: 90 * k);
      // Debajo del punto, o arriba si queda en la parte de abajo.
      final below = p.dy < c.dy + r * 0.45;
      var x = p.dx - tp.width / 2;
      x = x.clamp(-20.0, size.width + 20 - tp.width);
      final y = below ? p.dy + 6 : p.dy - 6 - tp.height;
      tp.paint(canvas, Offset(x, y));
    }
  }

  @override
  bool shouldRepaint(_RadarPainter old) =>
      !identical(old.blips, blips) || old.k != k;
}
