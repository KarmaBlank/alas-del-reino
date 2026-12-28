import 'dart:math' as math;

import 'package:flutter/foundation.dart';
import 'package:flutter/gestures.dart';
import 'package:material_ui/material_ui.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../../../core/ui/ui_components.dart';
import '../../../core/ui/ui_tokens.dart';
import '../../coop/domain/radar.dart';
import '../../coop/presentation/coop_radar.dart';
import '../domain/map_marks.dart';
import '../domain/map_places.dart';
import '../domain/map_projection.dart';
import 'map_controller.dart';

/// Dibuja [img] con el centro del lienzo en [view] (su `up`), [k]
/// píxeles por u y girado para que [heading] quede arriba (null: el norte
/// del mapa).
void paintMapImage(
  Canvas canvas,
  MapImage img,
  MapProjection view,
  double k,
  double radius,
) {
  final own = MapProjection(img.center, radius, heading: img.north);
  final q = own.toPlane(view.up);
  // Rumbo del «arriba» de la vista en el marco de la imagen.
  final beta = own.bearingOf(view.north);
  canvas
    ..save()
    ..rotate(-beta)
    ..scale(k)
    ..translate(-q.x, q.y);
  final s = img.image.width.toDouble();
  canvas.drawImageRect(
    img.image,
    Rect.fromLTWH(0, 0, s, s),
    Rect.fromLTRB(-img.range, -img.range, img.range, img.range),
    Paint()..filterQuality = FilterQuality.medium,
  );
  canvas.restore();
}

/// Un ícono de marca (§5.1) en [c], de [s] px de radio: trazos simples
/// en tinta, rellenos con su color.
void paintMarkIcon(Canvas canvas, MarkIcon icon, Offset c, double s) {
  final fill = Paint()..color = Color(0xFF000000 | icon.rgb);
  final ink = Paint()
    ..style = PaintingStyle.stroke
    ..strokeWidth = math.max(1.0, s * 0.18)
    ..strokeJoin = StrokeJoin.round
    ..color = UiColors.ink;
  Path p;
  switch (icon) {
    case MarkIcon.estrella:
      p = Path();
      for (var k = 0; k < 10; k++) {
        final a = -math.pi / 2 + k * math.pi / 5;
        final r = k.isEven ? s : s * 0.45;
        final o = c + Offset(math.cos(a), math.sin(a)) * r;
        k == 0 ? p.moveTo(o.dx, o.dy) : p.lineTo(o.dx, o.dy);
      }
      p.close();
    case MarkIcon.bandera:
      p = Path()
        ..moveTo(c.dx - s * 0.5, c.dy + s)
        ..lineTo(c.dx - s * 0.5, c.dy - s)
        ..lineTo(c.dx + s * 0.8, c.dy - s * 0.55)
        ..lineTo(c.dx - s * 0.5, c.dy - s * 0.1);
      canvas.drawPath(p..close(), fill);
      canvas.drawPath(p, ink);
      return;
    case MarkIcon.casa:
      p = Path()
        ..moveTo(c.dx, c.dy - s)
        ..lineTo(c.dx + s * 0.9, c.dy - s * 0.1)
        ..lineTo(c.dx + s * 0.65, c.dy - s * 0.1)
        ..lineTo(c.dx + s * 0.65, c.dy + s * 0.8)
        ..lineTo(c.dx - s * 0.65, c.dy + s * 0.8)
        ..lineTo(c.dx - s * 0.65, c.dy - s * 0.1)
        ..lineTo(c.dx - s * 0.9, c.dy - s * 0.1)
        ..close();
    case MarkIcon.gema:
      p = Path()
        ..moveTo(c.dx, c.dy - s)
        ..lineTo(c.dx + s * 0.75, c.dy - s * 0.2)
        ..lineTo(c.dx, c.dy + s)
        ..lineTo(c.dx - s * 0.75, c.dy - s * 0.2)
        ..close();
    case MarkIcon.ojo:
      p = Path()
        ..moveTo(c.dx - s, c.dy)
        ..quadraticBezierTo(c.dx, c.dy - s * 1.1, c.dx + s, c.dy)
        ..quadraticBezierTo(c.dx, c.dy + s * 1.1, c.dx - s, c.dy)
        ..close();
      canvas
        ..drawPath(p, Paint()..color = UiColors.paperSolid)
        ..drawPath(p, ink)
        ..drawCircle(c, s * 0.38, fill)
        ..drawCircle(c, s * 0.38, ink);
      return;
    case MarkIcon.hoja:
      p = Path()
        ..moveTo(c.dx - s * 0.7, c.dy + s * 0.8)
        ..quadraticBezierTo(c.dx - s, c.dy - s * 0.9, c.dx + s * 0.8, c.dy - s)
        ..quadraticBezierTo(
          c.dx + s * 0.9,
          c.dy + s * 0.6,
          c.dx - s * 0.7,
          c.dy + s * 0.8,
        )
        ..close();
  }
  canvas
    ..drawPath(p, fill)
    ..drawPath(p, ink);
}

/// Los lugares importantes donde ya entraste (§5.3): signo de tinta, sin
/// color para no confundirlo con tus marcas, y su nombre si cabe sin
/// tapar otro (primero los más importantes).
void paintPlaces(
  Canvas canvas,
  Size size,
  List<MapPlace> places,
  MapProjection view,
  double pxPerU,
  double k,
) {
  final c = size.center(Offset.zero);
  final taken = <Rect>[];
  final names = <(String, Offset)>[];
  for (final place in places) {
    final q = view.toPlane(place.dir);
    final p = c + Offset(q.x * pxPerU, -q.y * pxPerU);
    if (!(Offset.zero & size).inflate(20).contains(p)) continue;
    _paintPlace(canvas, place.kind, p, 7 * k);
    taken.add(Rect.fromCircle(center: p, radius: 8 * k));
    if (place.name.isNotEmpty) names.add((place.name, p));
  }
  for (final (name, p) in names) {
    final tp = TextPainter(
      text: TextSpan(
        text: name,
        style: TextStyle(
          color: UiColors.ink,
          fontSize: UiFontSize.tiny * k,
          fontWeight: FontWeight.w700,
          shadows: const [Shadow(blurRadius: 3, color: UiColors.paperSolid)],
        ),
      ),
      textDirection: TextDirection.ltr,
    )..layout();
    final at = p + Offset(-tp.width / 2, 9 * k);
    final box = at & tp.size;
    if (!taken.any(box.overlaps)) {
      tp.paint(canvas, at);
      taken.add(box);
    }
    tp.dispose();
  }
}

/// Ciudad: tres torres; pueblo: una casa; ruina: dos columnas rotas;
/// santuario: sus dos anillos.
void _paintPlace(Canvas canvas, MapPlaceKind kind, Offset c, double s) {
  final paper = Paint()..color = UiColors.paperSolid;
  final ink = Paint()
    ..style = PaintingStyle.stroke
    ..strokeWidth = math.max(1.0, s * 0.2)
    ..strokeJoin = StrokeJoin.round
    ..color = UiColors.ink;
  void shape(List<(double, double)> pts) {
    final p = Path()
      ..addPolygon([for (final (x, y) in pts) c + Offset(x * s, y * s)], true);
    canvas
      ..drawPath(p, paper)
      ..drawPath(p, ink);
  }

  void house(double x, double w, double top) => shape([
    (x - w, 0.8),
    (x - w, top + w),
    (x, top),
    (x + w, top + w),
    (x + w, 0.8),
  ]);
  switch (kind) {
    case MapPlaceKind.ciudad:
      house(-0.75, 0.35, -0.5);
      house(0.75, 0.35, -0.5);
      house(0, 0.42, -1.2);
    case MapPlaceKind.pueblo:
      house(0, 0.8, -0.9);
    case MapPlaceKind.ruina:
      shape([(-0.8, 0.8), (-0.8, -0.9), (-0.2, -0.4), (-0.2, 0.8)]);
      shape([(0.2, 0.8), (0.2, 0.2), (0.8, -0.2), (0.8, 0.8)]);
    case MapPlaceKind.santuario:
      canvas
        ..drawCircle(c, s, paper)
        ..drawCircle(c, s, ink)
        ..drawCircle(c, s * 0.5, ink);
  }
}

/// La flecha del viajero (arriba = hacia donde miras).
void _paintArrow(Canvas canvas, Offset c, double k, double angle) {
  canvas
    ..save()
    ..translate(c.dx, c.dy)
    ..rotate(angle);
  final me = Path()
    ..moveTo(0, -8 * k)
    ..lineTo(6 * k, 6 * k)
    ..lineTo(0, 2.5 * k)
    ..lineTo(-6 * k, 6 * k)
    ..close();
  canvas
    ..drawPath(me, Paint()..color = UiColors.paperSolid)
    ..drawPath(
      me,
      Paint()
        ..style = PaintingStyle.stroke
        ..strokeWidth = 2.4 * k
        ..strokeJoin = StrokeJoin.round
        ..color = UiColors.ink,
    )
    ..drawPath(me, Paint()..color = UiColors.ink.withValues(alpha: 0.85))
    ..restore();
}

// ── Minimapa (§2) ──────────────────────────────────────────────────────

/// El minimapa de abajo a la derecha (`mapa_y_marcas.md` §2): lo
/// cartografiado, tu flecha, la N, tus marcas y (en el coop) los demás,
/// sin nombres ni distancias.
class MiniMap extends StatelessWidget {
  const MiniMap({
    super.key,
    required this.map,
    required this.others,
    this.size = 150,
  });

  final MapController map;

  /// Los demás jugadores y la meta del tutorial (id −2) del radar.
  final ValueListenable<List<RadarBlip>> others;
  final double size;

  @override
  Widget build(BuildContext context) {
    final k = UiScale.of(context);
    return IgnorePointer(
      child: SizedBox(
        width: size * k,
        height: size * k,
        child: CustomPaint(painter: _MiniPainter(map, others, k)),
      ),
    );
  }
}

class _MiniPainter extends CustomPainter {
  _MiniPainter(this.map, this.others, this.k)
    : super(repaint: Listenable.merge([map, others]));
  final MapController map;
  final ValueListenable<List<RadarBlip>> others;
  final double k;

  @override
  void paint(Canvas canvas, Size size) {
    final c = size.center(Offset.zero);
    final r = size.shortestSide / 2;
    final circle = Path()..addOval(Rect.fromCircle(center: c, radius: r - 1));
    canvas.drawCircle(
      c + Offset(0, 3 * k),
      r - 1,
      Paint()
        ..color = UiColors.shadow
        ..maskFilter = MaskFilter.blur(BlurStyle.normal, 5 * k),
    );
    canvas.drawCircle(c, r - 1, Paint()..color = UiColors.paperSolid);
    final range = MapController.miniRange;
    final pxPerU = (r - 1) / range;
    final view = MapProjection(map.me, map.planetRadius, heading: map.heading);
    final img = map.mini.value;
    canvas
      ..save()
      ..clipPath(circle)
      ..translate(c.dx, c.dy);
    if (img != null) {
      paintMapImage(canvas, img, view, pxPerU, map.planetRadius);
    }
    canvas.restore();
    canvas.drawCircle(
      c,
      r - 1,
      Paint()
        ..style = PaintingStyle.stroke
        ..strokeWidth = 1.6 * k
        ..color = UiColors.inkSoft,
    );

    // La N, en el borde, hacia el norte.
    final nb = -view.bearingOf(vm.Vector3(0, 1, 0));
    final npos = c + Offset(math.sin(-nb), -math.cos(-nb)) * (r - 9 * k);
    final tp = TextPainter(
      text: TextSpan(
        text: 'N',
        style: TextStyle(
          color: UiColors.ink,
          fontSize: UiFontSize.tiny * k,
          fontWeight: FontWeight.w800,
          shadows: const [Shadow(blurRadius: 3, color: UiColors.paperSolid)],
        ),
      ),
      textDirection: TextDirection.ltr,
    )..layout();
    tp.paint(canvas, npos - Offset(tp.width / 2, tp.height / 2));

    // Tus marcas: el ícono; fuera de alcance, más chico en el borde.
    final inner = r - 9 * k;
    for (final m in map.marks.all) {
      final q = view.toPlane(m.dir);
      var v = Offset(q.x * pxPerU, -q.y * pxPerU);
      var s = 6.0 * k;
      if (v.distance > inner) {
        v = v / v.distance * inner;
        s = 4.0 * k;
      }
      paintMarkIcon(canvas, m.icon, c + v, s);
    }

    // Los demás (coop): un punto, sin texto.
    final stroke = Paint()
      ..style = PaintingStyle.stroke
      ..strokeWidth = 1.2
      ..color = UiColors.ink;
    for (final b in others.value) {
      final p = c + Offset(b.x * inner, -b.y * inner);
      final color = CoopRadar.colorOf(b.id);
      if (b.id >= 0) {
        canvas
          ..drawCircle(p, (b.edge ? 3.5 : 4.5) * k, Paint()..color = color)
          ..drawCircle(p, (b.edge ? 3.5 : 4.5) * k, stroke);
      }
    }
    _paintArrow(canvas, c, k, 0);
  }

  @override
  bool shouldRepaint(_MiniPainter old) =>
      old.map != map || old.others != others || old.k != k;
}

// ── Mapa grande (§4) ───────────────────────────────────────────────────

/// El mapa a pantalla completa (M): papel del cuaderno, norte arriba,
/// rueda para acercar, arrastrar para mover, clic para marcar o quitar,
/// clic derecho para el haz.
class MapScreen extends StatefulWidget {
  const MapScreen({super.key, required this.map, required this.onClose});

  final MapController map;
  final VoidCallback onClose;

  @override
  State<MapScreen> createState() => _MapScreenState();
}

class _MapScreenState extends State<MapScreen> {
  Offset? _down;
  double _moved = 0;

  MapController get map => widget.map;

  @override
  Widget build(BuildContext context) {
    final k = UiScale.of(context);
    return LayoutBuilder(
      builder: (context, box) {
        final side = math.min(box.maxWidth, box.maxHeight - 150 * k) * 0.92;
        return Container(
          color: UiColors.scrim,
          alignment: Alignment.center,
          child: Column(
            mainAxisSize: MainAxisSize.min,
            children: [
              _title(k),
              SizedBox(height: 8 * k),
              Container(
                width: side,
                height: side,
                decoration: BoxDecoration(
                  color: UiColors.paperSolid,
                  borderRadius: BorderRadius.circular(10 * k),
                  border: Border.all(color: UiColors.inkSoft, width: 2 * k),
                  boxShadow: [
                    BoxShadow(
                      color: UiColors.shadow,
                      blurRadius: 18 * k,
                      offset: Offset(0, 6 * k),
                    ),
                  ],
                ),
                clipBehavior: Clip.antiAlias,
                child: Listener(
                  onPointerDown: (e) => _pointerDown(e, side),
                  onPointerMove: (e) => _pointerMove(e, side),
                  onPointerUp: (e) => _pointerUp(e, side),
                  onPointerSignal: (e) {
                    if (e is PointerScrollEvent) {
                      map.zoomBig(e.scrollDelta.dy / 100);
                    }
                  },
                  child: CustomPaint(
                    size: Size(side, side),
                    painter: _BigPainter(map, k),
                  ),
                ),
              ),
              SizedBox(height: 10 * k),
              _palette(k),
            ],
          ),
        );
      },
    );
  }

  Widget _title(double k) => Text(
    'Mapa',
    style: UiText.title(k, color: UiColors.onWorld)
        .copyWith(shadows: UiShadows.text),
  );

  Widget _palette(double k) => ValueListenableBuilder<MarkIcon>(
    valueListenable: map.icon,
    builder: (context, chosen, _) => Container(
      padding: EdgeInsets.symmetric(horizontal: 14 * k, vertical: 8 * k),
      decoration: BoxDecoration(
        color: UiColors.paperSolid,
        borderRadius: BorderRadius.circular(10 * k),
        border: Border.all(color: UiColors.inkSoft, width: 1.5 * k),
      ),
      child: Column(
        mainAxisSize: MainAxisSize.min,
        children: [
          Row(
            mainAxisSize: MainAxisSize.min,
            children: [
              for (final (i, icon) in MarkIcon.values.indexed)
                GestureDetector(
                  onTap: () => map.icon.value = icon,
                  child: Container(
                    margin: EdgeInsets.symmetric(horizontal: 4 * k),
                    width: 44 * k,
                    height: 44 * k,
                    decoration: BoxDecoration(
                      color: icon == chosen
                          ? UiColors.ink.withValues(alpha: 0.12)
                          : null,
                      borderRadius: BorderRadius.circular(8 * k),
                      border: Border.all(
                        color: icon == chosen
                            ? UiColors.ink
                            : UiColors.inkFaint,
                        width: (icon == chosen ? 2 : 1) * k,
                      ),
                    ),
                    child: CustomPaint(
                      painter: _IconPainter(icon, '${i + 1}', k),
                    ),
                  ),
                ),
            ],
          ),
          SizedBox(height: UiSpace.sm * k),
          const UiKeyLegend([
            ('Clic', 'Marcar o quitar'),
            ('Clic der.', 'Haz de luz'),
            ('Arrastra', 'Mover'),
            ('Rueda', 'Acercar'),
            ('C', 'Centrar'),
            ('M', 'Cerrar'),
          ]),
        ],
      ),
    ),
  );

  double _pxPerU(double side) => side / 2 / map.bigRange;

  vm.Vector3 _dirAt(Offset local, double side) {
    final k = _pxPerU(side);
    final x = (local.dx - side / 2) / k, y = (side / 2 - local.dy) / k;
    return map.bigProjection.toSphere(x, y);
  }

  double _pickAngle(double side) =>
      12 * UiScale.of(context) / _pxPerU(side) / map.planetRadius;

  void _pointerDown(PointerDownEvent e, double side) {
    if (e.buttons & kSecondaryMouseButton != 0) {
      map.toggleBeamAt(_dirAt(e.localPosition, side), _pickAngle(side));
      return;
    }
    _down = e.localPosition;
    _moved = 0;
  }

  void _pointerMove(PointerMoveEvent e, double side) {
    if (_down == null || e.buttons & kPrimaryMouseButton == 0) return;
    _moved += e.delta.distance;
    final k = _pxPerU(side);
    map.pan(e.delta.dx / k, -e.delta.dy / k);
  }

  void _pointerUp(PointerUpEvent e, double side) {
    final d = _down;
    _down = null;
    if (d == null || _moved > 5) return;
    map.clickAt(_dirAt(e.localPosition, side), _pickAngle(side));
  }
}

class _IconPainter extends CustomPainter {
  _IconPainter(this.icon, this.key, this.k);
  final MarkIcon icon;
  final String key;
  final double k;

  @override
  void paint(Canvas canvas, Size size) {
    paintMarkIcon(canvas, icon, size.center(Offset.zero), 12 * k);
    final tp = TextPainter(
      text: TextSpan(
        text: key,
        style: TextStyle(
          color: UiColors.inkMuted,
          fontSize: UiFontSize.tiny * k,
          fontWeight: FontWeight.w700,
        ),
      ),
      textDirection: TextDirection.ltr,
    )..layout();
    tp.paint(canvas, Offset(3 * k, 1 * k));
  }

  @override
  bool shouldRepaint(_IconPainter old) => old.icon != icon || old.k != k;
}

class _BigPainter extends CustomPainter {
  _BigPainter(this.map, this.k)
    : super(repaint: Listenable.merge([map, map.big, map.marksVersion]));
  final MapController map;
  final double k;

  @override
  void paint(Canvas canvas, Size size) {
    final side = size.width;
    final c = Offset(side / 2, side / 2);
    final pxPerU = side / 2 / map.bigRange;
    final view = map.bigProjection;
    final img = map.big.value;
    canvas
      ..save()
      ..clipRect(Offset.zero & size)
      ..translate(c.dx, c.dy);
    if (img != null) paintMapImage(canvas, img, view, pxPerU, map.planetRadius);
    canvas.restore();

    // Donde ya entraste, en tinta y debajo de tus marcas (§5.3).
    paintPlaces(canvas, size, map.places, view, pxPerU, k);

    // Las marcas.
    for (final m in map.marks.all) {
      final q = view.toPlane(m.dir);
      final p = c + Offset(q.x * pxPerU, -q.y * pxPerU);
      if (!(Offset.zero & size).inflate(20).contains(p)) continue;
      if (m.beam) {
        // El haz: una raya de luz bajo el ícono.
        canvas.drawLine(
          p,
          p + Offset(0, -26 * k),
          Paint()
            ..strokeWidth = 3 * k
            ..strokeCap = StrokeCap.round
            ..color = Color(0xFF000000 | m.icon.rgb).withValues(alpha: 0.6),
        );
      }
      paintMarkIcon(canvas, m.icon, p, 9 * k);
    }

    // Tú.
    final me = view.toPlane(map.me);
    final mp = c + Offset(me.x * pxPerU, -me.y * pxPerU);
    if ((Offset.zero & size).contains(mp)) {
      _paintArrow(canvas, mp, k * 1.2, view.bearingOf(map.heading));
    }

    // La N y la escala.
    final tp = TextPainter(
      text: TextSpan(
        text: 'N ↑',
        style: TextStyle(
          color: UiColors.ink,
          fontSize: UiFontSize.body * k,
          fontWeight: FontWeight.w800,
        ),
      ),
      textDirection: TextDirection.ltr,
    )..layout();
    tp.paint(canvas, Offset(side - tp.width - 12 * k, 10 * k));
    _scaleBar(canvas, size, pxPerU);
  }

  void _scaleBar(Canvas canvas, Size size, double pxPerU) {
    // La más larga de 1-2-5 × 10^n m que quepa en ~22 % del ancho.
    final maxU = size.width * 0.22 / pxPerU;
    final maxM = maxU * Radar.metersPerUnit;
    var step = math.pow(10, (math.log(maxM) / math.ln10).floor()).toDouble();
    for (final f in const [5.0, 2.0, 1.0]) {
      if (step * f <= maxM) {
        step *= f;
        break;
      }
    }
    final px = step / Radar.metersPerUnit * pxPerU;
    final y = size.height - 18 * k, x = 16 * k;
    final ink = Paint()
      ..strokeWidth = 2 * k
      ..color = UiColors.ink;
    canvas
      ..drawLine(Offset(x, y), Offset(x + px, y), ink)
      ..drawLine(Offset(x, y - 5 * k), Offset(x, y + 1), ink)
      ..drawLine(Offset(x + px, y - 5 * k), Offset(x + px, y + 1), ink);
    final label = step >= 1000
        ? '${(step / 1000).toStringAsFixed(0)} km'
        : '${step.toStringAsFixed(0)} m';
    final tp = TextPainter(
      text: TextSpan(
        text: label,
        style: TextStyle(
          color: UiColors.ink,
          fontSize: UiFontSize.tiny * k,
          fontWeight: FontWeight.w700,
        ),
      ),
      textDirection: TextDirection.ltr,
    )..layout();
    tp.paint(canvas, Offset(x + px + 6 * k, y - tp.height / 2 - 2 * k));
  }

  @override
  bool shouldRepaint(_BigPainter old) => old.map != map || old.k != k;
}

// ── Catalejo (§6.2) ────────────────────────────────────────────────────

/// Lo que se ve por el catalejo: el aro de latón, la cruz, la distancia
/// y las teclas. Entra y se va con fundido (`ui.md` R7); al irse sigue
/// mostrando la última vista.
class SpyglassView extends StatefulWidget {
  const SpyglassView({super.key, required this.map});
  final MapController map;

  @override
  State<SpyglassView> createState() => _SpyglassViewState();
}

class _SpyglassViewState extends State<SpyglassView> {
  SpyView? _last;

  @override
  Widget build(BuildContext context) {
    final k = UiScale.of(context);
    return IgnorePointer(
      child: ValueListenableBuilder<SpyView?>(
        valueListenable: widget.map.spy,
        builder: (context, s, _) {
          if (s != null) _last = s;
          final v = s ?? _last;
          return AnimatedOpacity(
            opacity: s == null ? 0 : 1,
            duration: s == null ? UiMotion.exit : UiMotion.enter,
            curve: s == null ? UiMotion.curveOut : UiMotion.curveIn,
            child: v == null
                ? const SizedBox.expand()
                : Stack(
                    children: [
                      Positioned.fill(
                        child: CustomPaint(painter: _SpyPainter(v, k)),
                      ),
                      Positioned(
                        left: 0,
                        right: 0,
                        bottom: UiSpace.lg * k,
                        child: _readout(v, k),
                      ),
                    ],
                  ),
          );
        },
      ),
    );
  }

  /// Distancia y aumento sobre el mundo; debajo, las teclas en papel.
  Widget _readout(SpyView s, double k) {
    final dist = s.distance;
    final text = [
      if (dist != null) formatMeters(dist * Radar.metersPerUnit) else '—',
      '×${s.zoom.toStringAsFixed(s.zoom % 1 == 0 ? 0 : 1)}',
    ].join('   ');
    return Column(
      mainAxisSize: MainAxisSize.min,
      children: [
        Text(
          text,
          style: UiText.body(k, color: UiColors.onWorld)
              .copyWith(shadows: UiShadows.text),
        ),
        SizedBox(height: UiSpace.sm * k),
        Container(
          padding: EdgeInsets.symmetric(
            horizontal: UiSpace.md * k,
            vertical: UiSpace.xs * k,
          ),
          decoration: BoxDecoration(
            color: UiColors.paper,
            borderRadius: BorderRadius.circular(UiRadius.md * k),
          ),
          child: UiKeyLegend([
            ('Clic', s.onMark ? 'Quitar la marca' : 'Marcar aquí'),
            ('Clic der.', 'Salir'),
            ('Rueda', 'Aumento'),
          ]),
        ),
      ],
    );
  }
}

class _SpyPainter extends CustomPainter {
  _SpyPainter(this.s, this.k);
  final SpyView s;
  final double k;

  @override
  void paint(Canvas canvas, Size size) {
    // Deja abajo sitio para la distancia y las teclas.
    final r = size.shortestSide * 0.40;
    final c = size.center(Offset.zero) - Offset(0, size.shortestSide * 0.04);
    final outside = Path()
      ..fillType = PathFillType.evenOdd
      ..addRect(Offset.zero & size)
      ..addOval(Rect.fromCircle(center: c, radius: r));
    canvas.drawPath(outside, Paint()..color = const Color(0xF0140F0A));
    // Viñeta suave adentro.
    canvas.drawCircle(
      c,
      r,
      Paint()
        ..shader = RadialGradient(
          colors: const [
            Color(0x00000000),
            Color(0x00000000),
            Color(0x66000000),
          ],
          stops: const [0, 0.78, 1],
        ).createShader(Rect.fromCircle(center: c, radius: r)),
    );
    // El aro de latón.
    canvas.drawCircle(
      c,
      r,
      Paint()
        ..style = PaintingStyle.stroke
        ..strokeWidth = 9 * k
        ..color = const Color(0xFF9C7A3A),
    );
    canvas.drawCircle(
      c,
      r - 5 * k,
      Paint()
        ..style = PaintingStyle.stroke
        ..strokeWidth = 1.5 * k
        ..color = const Color(0xFFE2C27A),
    );
    // La cruz fina.
    final cross = Paint()
      ..strokeWidth = 1.2 * k
      ..color = (s.onMark ? const Color(0xFFFFD36B) : const Color(0xFFF5EBD1))
          .withValues(alpha: 0.85);
    final g = 6 * k, l = 22 * k;
    canvas
      ..drawLine(c + Offset(g, 0), c + Offset(l, 0), cross)
      ..drawLine(c - Offset(g, 0), c - Offset(l, 0), cross)
      ..drawLine(c + Offset(0, g), c + Offset(0, l), cross)
      ..drawLine(c - Offset(0, g), c - Offset(0, l), cross);
  }

  @override
  bool shouldRepaint(_SpyPainter old) => old.s != s || old.k != k;
}

/// «340 m», «1,2 km».
String formatMeters(double m) {
  if (m < 1000) return '${(m / 10).round() * 10} m';
  final km = m / 1000;
  return '${(km < 10 ? km.toStringAsFixed(1) : km.toStringAsFixed(0)).replaceAll('.', ',')} km';
}
