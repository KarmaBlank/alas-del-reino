import 'dart:math' as math;

import 'package:material_ui/material_ui.dart';
import 'package:flutter/scheduler.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../../world/presentation/world_game.dart';

/// Una meta del claro de práctica en pantalla (`tutorial_combate.md`
/// §2.1): dónde flota, qué dice y a cuántos metros está.
typedef PracticeGoal = ({vm.Vector3 at, String name, double meters});

/// Las marcas ◇ del claro (`tutorial_combate.md` §2.1): un rombo grande
/// y dorado sobre la pieza del subpaso, siempre a la vista (sin límite
/// de distancia), con su nombre y los metros que faltan. Fuera de
/// cuadro (o detrás) queda en el borde, del lado donde está, con una
/// flecha. Se repinta cada cuadro solo mientras hay metas.
class PracticeMarks extends StatefulWidget {
  const PracticeMarks({super.key, required this.game, required this.goals});

  final WorldGame game;
  final List<PracticeGoal> Function() goals;

  @override
  State<PracticeMarks> createState() => _PracticeMarksState();
}

class _PracticeMarksState extends State<PracticeMarks>
    with SingleTickerProviderStateMixin {
  late final Ticker _ticker;
  List<PracticeGoal> _goals = const [];

  @override
  void initState() {
    super.initState();
    _ticker = createTicker((_) {
      final g = widget.goals();
      if (g.isEmpty && _goals.isEmpty) return;
      setState(() => _goals = g);
    })..start();
  }

  @override
  void dispose() {
    _ticker.dispose();
    super.dispose();
  }

  /// Margen del borde de la pantalla para las marcas fuera de cuadro.
  static const margin = 56.0;

  static const gold = Color(0xFFFFC94A);

  @override
  Widget build(BuildContext context) {
    if (_goals.isEmpty) return const SizedBox.shrink();
    return LayoutBuilder(builder: (context, box) {
      final w = box.maxWidth, h = box.maxHeight;
      final children = <Widget>[];
      for (final g in _goals) {
        final p = widget.game.project(g.at, w, h);
        var x = p.x, y = p.y;
        final inside = !p.behind &&
            x > margin &&
            x < w - margin &&
            y > margin &&
            y < h - margin;
        double? arrow;
        if (!inside) {
          // En el borde, en la dirección donde está (detrás: al revés).
          var dx = x - w / 2, dy = y - h / 2;
          if (p.behind) {
            dx = -dx;
            dy = -dy;
          }
          final len = math.sqrt(dx * dx + dy * dy);
          final ux = len > 0 ? dx / len : 0.0,
              uy = len > 0 ? dy / len : 1.0;
          final k = math.min(
            (w / 2 - margin) / math.max(ux.abs(), 1e-6),
            (h / 2 - margin) / math.max(uy.abs(), 1e-6),
          );
          x = w / 2 + ux * k;
          y = h / 2 + uy * k;
          arrow = math.atan2(uy, ux);
        }
        final m = g.meters;
        final dist = m < 100
            ? '${m.round()} m'
            : '${(m / 10).round() * 10} m';
        children.add(Positioned(
          left: x - 110,
          top: y - 24,
          width: 220,
          child: Column(
            mainAxisSize: MainAxisSize.min,
            children: [
              SizedBox(
                width: 48,
                height: 48,
                child: CustomPaint(painter: _DiamondPainter(arrow)),
              ),
              _label(g.name, 13, FontWeight.w600),
              _label(dist, 15, FontWeight.w700),
            ],
          ),
        ));
      }
      return Stack(children: children);
    });
  }

  static Widget _label(String text, double size, FontWeight weight) => Text(
        text,
        textAlign: TextAlign.center,
        style: TextStyle(
          color: Colors.white,
          fontSize: size,
          fontWeight: weight,
          shadows: const [
            Shadow(blurRadius: 4, color: Colors.black87),
            Shadow(blurRadius: 1, color: Colors.black),
          ],
        ),
      );
}

/// El rombo dorado con borde oscuro (se lee sobre pasto y cielo); con
/// [arrow] (radianes en la pantalla), una flecha hacia la meta.
class _DiamondPainter extends CustomPainter {
  _DiamondPainter(this.arrow);

  final double? arrow;

  @override
  void paint(Canvas canvas, Size size) {
    final c = size.center(Offset.zero);
    const r = 15.0;
    final diamond = Path()
      ..moveTo(c.dx, c.dy - r)
      ..lineTo(c.dx + r * 0.75, c.dy)
      ..lineTo(c.dx, c.dy + r)
      ..lineTo(c.dx - r * 0.75, c.dy)
      ..close();
    canvas
      ..drawPath(
          diamond,
          Paint()
            ..color = Colors.black54
            ..style = PaintingStyle.stroke
            ..strokeWidth = 5)
      ..drawPath(diamond, Paint()..color = _PracticeMarksState.gold)
      ..drawPath(
          diamond,
          Paint()
            ..color = Colors.white
            ..style = PaintingStyle.stroke
            ..strokeWidth = 1.5);
    final a = arrow;
    if (a == null) return;
    // La flecha, fuera del rombo, hacia donde está la meta.
    final u = Offset(math.cos(a), math.sin(a)), n = Offset(-u.dy, u.dx);
    final tip = c + u * (r + 9), base = c + u * (r + 2);
    final head = Path()
      ..moveTo(tip.dx, tip.dy)
      ..lineTo((base + n * 6).dx, (base + n * 6).dy)
      ..lineTo((base - n * 6).dx, (base - n * 6).dy)
      ..close();
    canvas.drawPath(head, Paint()..color = _PracticeMarksState.gold);
  }

  @override
  bool shouldRepaint(_DiamondPainter old) => old.arrow != arrow;
}
