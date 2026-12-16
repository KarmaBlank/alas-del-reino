import 'package:flutter/widgets.dart';

import 'ui_tokens.dart';

/// Íconos del HUD (`docs/specs/iconografia.md`): propios, hechos con
/// `Path` en una grilla de 24 × 24 y escalados a la caja donde van.
enum HudIcon { vida, estamina, hambre, armadura, complemento }

/// Colores de estado (§2 I5): los de las barras del HUD.
abstract final class HudIconColors {
  static const vida = Color(0xFFD9473F);
  static const estamina = Color(0xFF7BC25A);
  static const hambre = Color(0xFFD9A441);
  static const armadura = Color(0xFF8FA3B5);
  static const complemento = Color(0xFFE0A63A);
  static const gema = Color(0xFF3FA39A);
}

/// Grosor del contorno y del halo, en unidades de la grilla (§2 I3).
const hudIconStroke = 1.7, hudIconHalo = 1.2;

/// Un ícono del HUD como widget, de [size] px de lado.
class HudIconView extends StatelessWidget {
  const HudIconView(this.icon, {super.key, this.size = 24, this.mono = false});

  final HudIcon icon;
  final double size;

  /// Variante papel (§2 I4).
  final bool mono;

  @override
  Widget build(BuildContext context) => CustomPaint(
        size: Size.square(size),
        painter: HudIconPainter(icon, mono: mono),
      );
}

class HudIconPainter extends CustomPainter {
  HudIconPainter(this.icon, {this.mono = false});

  final HudIcon icon;
  final bool mono;

  @override
  void paint(Canvas canvas, Size size) =>
      paintHudIcon(canvas, icon, Offset.zero & size, mono: mono);

  @override
  bool shouldRepaint(HudIconPainter old) => old.icon != icon || old.mono != mono;
}

/// Una pieza del ícono: su forma, su relleno y si lleva contorno.
typedef _Part = ({Path path, Color fill, bool outline});

/// Pinta [icon] en [box] (cuadrada): halo de papel, rellenos, brillos y
/// contorno de tinta.
void paintHudIcon(Canvas canvas, HudIcon icon, Rect box, {bool mono = false}) {
  final s = box.shortestSide / 24;
  canvas.save();
  canvas.translate(box.left + (box.width - 24 * s) / 2, box.top + (box.height - 24 * s) / 2);
  canvas.scale(s);
  final (parts, shine) = _build(icon, mono);
  final halo = Paint()
    ..color = UiColors.paperSolid
    ..style = PaintingStyle.stroke
    ..strokeWidth = hudIconStroke + 2 * hudIconHalo
    ..strokeJoin = StrokeJoin.round
    ..strokeCap = StrokeCap.round;
  final line = Paint()
    ..color = UiColors.ink
    ..style = PaintingStyle.stroke
    ..strokeWidth = hudIconStroke
    ..strokeJoin = StrokeJoin.round
    ..strokeCap = StrokeCap.round;
  // El halo de todas las piezas va primero: une la silueta entera.
  for (final p in parts) {
    if (p.outline) canvas.drawPath(p.path, halo);
  }
  for (final p in parts) {
    canvas.drawPath(p.path, Paint()..color = p.fill);
    if (p.outline) canvas.drawPath(p.path, line);
  }
  for (final (path, color) in shine) {
    canvas.drawPath(path, Paint()..color = color);
  }
  canvas.restore();
}

Color _shade(Color c, double k) => Color.from(
    alpha: c.a, red: c.r * k, green: c.g * k, blue: c.b * k);

(List<_Part>, List<(Path, Color)>) _build(HudIcon icon, bool mono) {
  const paper = UiColors.paperSolid;
  // El brillo de papel, algo transparente sobre el color.
  final glint = paper.withValues(alpha: 0.85);
  Color fill(Color c) => mono ? paper : c;
  switch (icon) {
    case HudIcon.vida:
      final heart = Path()
        ..moveTo(12, 20.6)
        ..cubicTo(7.5, 17.2, 2.8, 13.6, 2.8, 8.9)
        ..cubicTo(2.8, 5.9, 5.0, 3.8, 7.7, 3.8)
        ..cubicTo(9.6, 3.8, 11.1, 4.9, 12, 6.5)
        ..cubicTo(12.9, 4.9, 14.4, 3.8, 16.3, 3.8)
        ..cubicTo(19.0, 3.8, 21.2, 5.9, 21.2, 8.9)
        ..cubicTo(21.2, 13.6, 16.5, 17.2, 12, 20.6)
        ..close();
      final shine = Path()
        ..addOval(Rect.fromCenter(center: const Offset(7.4, 8.0), width: 3.0, height: 2.2));
      return (
        [(path: heart, fill: fill(HudIconColors.vida), outline: true)],
        [(shine, mono ? UiColors.inkFaint : glint)],
      );
    case HudIcon.estamina:
      final bolt = Path()
        ..addPolygon(const [
          Offset(14.8, 2.4),
          Offset(4.8, 13.8),
          Offset(10.8, 13.8),
          Offset(9.0, 21.6),
          Offset(19.2, 9.8),
          Offset(13.0, 9.8),
        ], true);
      final shine = Path()
        ..addPolygon(const [Offset(12.8, 5.4), Offset(8.0, 12.0), Offset(9.6, 12.0)], true);
      return (
        [(path: bolt, fill: fill(HudIconColors.estamina), outline: true)],
        [(shine, mono ? UiColors.inkFaint : glint)],
      );
    case HudIcon.hambre:
      // Hueso: una barra redondeada y dos nudos en la punta.
      // Hueso: una barra gruesa y dos nudos. La carne, una gota que se
      // afina hacia el hueso (redonda sola se leía como una lupa).
      final bar = (Path()
            ..addRRect(RRect.fromRectAndRadius(
                Rect.fromCenter(center: Offset.zero, width: 6.4, height: 3.6),
                const Radius.circular(1.8))))
          .transform((Matrix4.identity()
                ..translateByDouble(16.2, 16.2, 0, 1)
                ..rotateZ(0.785398))
              .storage);
      final bone = Path()
        ..addPath(bar, Offset.zero)
        ..addOval(Rect.fromCircle(center: const Offset(20.0, 17.6), radius: 2.2))
        ..addOval(Rect.fromCircle(center: const Offset(17.6, 20.0), radius: 2.2));
      // En su propio eje (u hacia el hueso, a 45°): lomo redondo atrás y
      // cuello angosto adelante.
      final meat = (Path()
            ..moveTo(6.4, 1.7)
            ..cubicTo(3.2, 2.6, 1.2, 5.6, -2.4, 5.6)
            ..cubicTo(-6.2, 5.6, -8.4, 3.0, -8.4, 0)
            ..cubicTo(-8.4, -3.0, -6.2, -5.6, -2.4, -5.6)
            ..cubicTo(1.2, -5.6, 3.2, -2.6, 6.4, -1.7)
            ..close())
          .transform((Matrix4.identity()
                ..translateByDouble(9.8, 9.8, 0, 1)
                ..rotateZ(0.785398))
              .storage);
      final shine = Path()
        ..addOval(Rect.fromCenter(center: const Offset(7.0, 8.4), width: 2.6, height: 4.2));
      return (
        [
          (path: bone, fill: paper, outline: true),
          (path: meat, fill: fill(HudIconColors.hambre), outline: true),
        ],
        [(shine, mono ? UiColors.inkFaint : glint)],
      );
    case HudIcon.armadura:
      final shield = Path()
        ..moveTo(12, 2.8)
        ..cubicTo(9.5, 4.2, 6.5, 4.8, 4.2, 4.6)
        ..lineTo(4.2, 11)
        ..cubicTo(4.2, 16, 7.6, 19.4, 12, 21.4)
        ..cubicTo(16.4, 19.4, 19.8, 16, 19.8, 11)
        ..lineTo(19.8, 4.6)
        ..cubicTo(17.5, 4.8, 14.5, 4.2, 12, 2.8)
        ..close();
      // La mitad derecha a la sombra (la luz viene de arriba a la izq.).
      final right = Path()
        ..moveTo(12, 2.8)
        ..cubicTo(14.5, 4.2, 17.5, 4.8, 19.8, 4.6)
        ..lineTo(19.8, 11)
        ..cubicTo(19.8, 16, 16.4, 19.4, 12, 21.4)
        ..close();
      final ridge = Path()
        ..addRRect(RRect.fromRectAndRadius(
            const Rect.fromLTRB(11.35, 4.2, 12.65, 19.6), const Radius.circular(0.65)));
      final shine = Path()
        ..addRRect(RRect.fromRectAndRadius(
            const Rect.fromLTRB(6.4, 6.6, 8.0, 12.0), const Radius.circular(0.8)));
      return (
        [(path: shield, fill: fill(HudIconColors.armadura), outline: true)],
        [
          (right, mono ? UiColors.inkFaint : _shade(HudIconColors.armadura, 0.78)),
          (ridge, UiColors.ink),
          (shine, mono ? UiColors.inkFaint : glint),
        ],
      );
    case HudIcon.complemento:
      final cord = Path()
        ..moveTo(6.0, 2.6)
        ..quadraticBezierTo(7.8, 7.6, 12, 8.8)
        ..quadraticBezierTo(16.2, 7.6, 18.0, 2.6);
      final medal = Path()
        ..addOval(Rect.fromCircle(center: const Offset(12, 14.8), radius: 6.6));
      final gem = Path()
        ..addOval(Rect.fromCircle(center: const Offset(12, 14.8), radius: 2.8));
      final shine = Path()
        ..addOval(Rect.fromCenter(center: const Offset(10.9, 13.8), width: 1.5, height: 1.1));
      return (
        [
          (path: cord, fill: const Color(0x00000000), outline: true),
          (path: medal, fill: fill(HudIconColors.complemento), outline: true),
          (path: gem, fill: mono ? UiColors.ink : HudIconColors.gema, outline: true),
        ],
        [(shine, glint)],
      );
  }
}
