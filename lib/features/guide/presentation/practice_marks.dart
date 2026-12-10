import 'dart:math' as math;

import 'package:material_ui/material_ui.dart';
import 'package:flutter/scheduler.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../../world/presentation/world_game.dart';

/// Una meta del claro de práctica en pantalla (`tutorial_combate.md`
/// §2.1): dónde flota, qué dice y a cuántos metros está.
typedef PracticeGoal = ({vm.Vector3 at, String name, double meters});

/// La distancia como se lee: «8 m», «340 m», «1,6 km», «162 km».
String formatDistance(double m) {
  if (m < 100) return '${m.round()} m';
  if (m < 1000) {
    final r = (m / 10).round() * 10;
    return r >= 1000 ? '1 km' : '$r m';
  }
  final km = m / 1000;
  if (km < 10) {
    final t = (km * 10).round();
    if (t % 10 == 0) return '${t ~/ 10} km';
    return '${t ~/ 10},${t % 10} km';
  }
  return '${km.round()} km';
}

/// Dónde va una marca proyectada en (x, y) de una pantalla w×h: dentro
/// de cuadro, donde está; fuera (o detrás), en el borde del lado donde
/// está y con [arrow]. Nunca baja a la reserva de abajo (barra y equipo).
({double x, double y, double? arrow}) markSpot({
  required double x,
  required double y,
  required bool behind,
  required double w,
  required double h,
  double bottomReserve = 0,
}) {
  const margin = _PracticeMarksState.margin;
  // Lo más bajo que puede quedar una marca: arriba de la barra.
  final floor = math.max(margin, h - bottomReserve - _PracticeMarksState.below);
  final inside = !behind &&
      x > margin &&
      x < w - margin &&
      y > margin &&
      y < math.min(h - margin, floor);
  if (inside) return (x: x, y: y, arrow: null);
  // En el borde, en la dirección donde está (detrás: al revés).
  var dx = x - w / 2, dy = y - h / 2;
  if (behind) {
    dx = -dx;
    dy = -dy;
  }
  final len = math.sqrt(dx * dx + dy * dy);
  final ux = len > 0 ? dx / len : 0.0, uy = len > 0 ? dy / len : 1.0;
  final k = math.min(
    (w / 2 - margin) / math.max(ux.abs(), 1e-6),
    (h / 2 - margin) / math.max(uy.abs(), 1e-6),
  );
  return (
    x: w / 2 + ux * k,
    y: math.min(h / 2 + uy * k, floor),
    arrow: math.atan2(uy, ux),
  );
}

/// Cuánto se ve una marca (`ui.md` §12, punto 5): cerca del centro de
/// la pantalla (donde van la mira y su aviso) y a menos de 4 m se atenúa
/// hasta [markDimmest]; en el borde (con flecha), entera.
double markOpacity({
  required double x,
  required double y,
  required double w,
  required double h,
  required double meters,
  required bool edge,
}) {
  if (edge) return 1;
  const clearPx = 220.0, nearMeters = 4.0, farMeters = 8.0;
  final dx = x - w / 2, dy = y - h / 2;
  final byCenter = (math.sqrt(dx * dx + dy * dy) / clearPx).clamp(0.0, 1.0);
  final byNear =
      ((meters - nearMeters) / (farMeters - nearMeters)).clamp(0.0, 1.0);
  return markDimmest + (1 - markDimmest) * math.max(byCenter, byNear);
}

/// Lo menos que se ve una marca atenuada.
const markDimmest = 0.25;

/// Las marcas ◇ del claro (`tutorial_combate.md` §2.1): un rombo grande
/// y dorado sobre la pieza del subpaso, siempre a la vista (sin límite
/// de distancia), con su nombre y los metros que faltan. Fuera de
/// cuadro (o detrás) queda en el borde, del lado donde está, con una
/// flecha. Se repinta cada cuadro solo mientras hay metas.
class PracticeMarks extends StatefulWidget {
  const PracticeMarks({
    super.key,
    required this.game,
    required this.goals,
    this.bottomReserve = 0,
  });

  final WorldGame game;
  final List<PracticeGoal> Function() goals;

  /// Lo que ocupan abajo la barra y el equipo (px): ninguna marca baja
  /// hasta ahí, para no tapar los números de la barra (`ui.md`, zonas).
  final double bottomReserve;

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

  /// Del punto de la marca al pie de su texto (rombo y dos líneas).
  static const below = 66.0;

  @override
  Widget build(BuildContext context) {
    if (_goals.isEmpty) return const SizedBox.shrink();
    return LayoutBuilder(builder: (context, box) {
      final w = box.maxWidth, h = box.maxHeight;
      final children = <Widget>[];
      for (final g in _goals) {
        final p = widget.game.project(g.at, w, h);
        final (:x, :y, :arrow) = markSpot(
          x: p.x,
          y: p.y,
          behind: p.behind,
          w: w,
          h: h,
          bottomReserve: widget.bottomReserve,
        );
        final dist = formatDistance(g.meters);
        // Cerca y al centro se atenúa: manda el aviso de la E (`ui.md`
        // §12, punto 5).
        final alpha = markOpacity(
            x: x, y: y, w: w, h: h, meters: g.meters, edge: arrow != null);
        // Discreta (`mapa_y_marcas.md` §2): a la vista, solo un ◇ chico
        // sin texto (más chico aún en el tercio central, para no tapar
        // el centro); el nombre y los metros, solo pegada a un borde.
        final edge = arrow != null;
        final central =
            !edge && (x - w / 2).abs() < w / 6 && (y - h / 2).abs() < h / 6;
        final scale = edge ? 1.0 : (central ? 0.5 : 0.7);
        children.add(Positioned(
          left: x - 110,
          top: y - 24 * scale,
          width: 220,
          child: Opacity(
            opacity: alpha,
            child: Column(
              mainAxisSize: MainAxisSize.min,
              children: [
                SizedBox(
                  width: 48 * scale,
                  height: 48 * scale,
                  child: Transform.scale(
                    scale: scale,
                    child: CustomPaint(painter: _DiamondPainter(arrow)),
                  ),
                ),
                if (edge) _label(g.name, 13, FontWeight.w600),
                if (edge) _label(dist, 15, FontWeight.w700),
              ],
            ),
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
