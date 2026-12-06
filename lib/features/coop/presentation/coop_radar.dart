import 'package:flutter/foundation.dart';
import 'package:material_ui/material_ui.dart';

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
      // Negativos: lugares (santuarios), dorados.
      id < 0 ? const Color(0xFFFFC94D) : palette[id % palette.length];

  @override
  Widget build(BuildContext context) {
    return ValueListenableBuilder<List<RadarBlip>>(
      valueListenable: blips,
      builder: (context, list, _) {
        if (list.isEmpty) return const SizedBox.shrink();
        return IgnorePointer(
          child: SizedBox(
            width: size,
            height: size,
            child: CustomPaint(painter: _RadarPainter(list)),
          ),
        );
      },
    );
  }
}

class _RadarPainter extends CustomPainter {
  _RadarPainter(this.blips);
  final List<RadarBlip> blips;

  @override
  void paint(Canvas canvas, Size size) {
    final c = size.center(Offset.zero);
    final r = size.shortestSide / 2;
    // Fondo y anillos.
    canvas.drawCircle(c, r, Paint()..color = const Color(0x8C000000));
    final ring = Paint()
      ..style = PaintingStyle.stroke
      ..strokeWidth = 1
      ..color = const Color(0x40FFFFFF);
    canvas.drawCircle(c, r - 0.5, ring);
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
    canvas.drawPath(me, Paint()..color = Colors.white);

    final inner = r - 8;
    for (final b in blips) {
      final color = CoopRadar.colorOf(b.id);
      var v = Offset(b.x * inner, -b.y * inner);
      // Muy cerca: se separa un poco del centro para no tapar tu flecha.
      if (v.distance < 14 && b.distance > 0.5) {
        v = v.distance < 1e-6 ? const Offset(0, -14) : v / v.distance * 14;
      }
      final p = c + v;
      canvas.drawCircle(p, b.edge ? 4 : 5, Paint()..color = color);
      canvas.drawCircle(
          p,
          b.edge ? 4 : 5,
          Paint()
            ..style = PaintingStyle.stroke
            ..strokeWidth = 1
            ..color = Colors.black54);
      final arrow = switch (b.height) { 1 => ' ▲', -1 => ' ▼', _ => '' };
      final label = b.edge
          ? '${b.name}$arrow\n${Radar.formatDistance(b.distance)}'
          : '${b.name}$arrow';
      final tp = TextPainter(
        text: TextSpan(
          text: label,
          style: TextStyle(
            color: color,
            fontSize: 10,
            height: 1.1,
            shadows: const [Shadow(blurRadius: 2, color: Colors.black)],
          ),
        ),
        textAlign: TextAlign.center,
        textDirection: TextDirection.ltr,
      )..layout(maxWidth: 90);
      // Debajo del punto, o arriba si queda en la parte de abajo.
      final below = p.dy < c.dy + r * 0.45;
      var x = p.dx - tp.width / 2;
      x = x.clamp(-20.0, size.width + 20 - tp.width);
      final y = below ? p.dy + 6 : p.dy - 6 - tp.height;
      tp.paint(canvas, Offset(x, y));
    }
  }

  @override
  bool shouldRepaint(_RadarPainter old) => !identical(old.blips, blips);
}
