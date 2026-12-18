import 'dart:math' as math;
import 'dart:ui' as ui;

import 'package:flutter/foundation.dart';
import 'package:flutter/scheduler.dart';
import 'package:flutter/widgets.dart';

import 'loom_animation.dart';
import 'native_loading.dart';

/// La pantalla de carga dibujada por Flutter (`mundos.md` §8): la del
/// cambio de mundo dentro del proceso, igual a la ventana de carga del
/// runner (cielo de noche, resplandor, «Worldloom», el telar a todo el
/// ancho y la etapa). Se ve mientras [NativeLoading.overlay] tiene texto y
/// se funde en [fade] al quedar en null.
class LoadingScreen extends StatefulWidget {
  const LoadingScreen({super.key});

  /// Lo mismo que tarda en fundirse la del runner (`kFadeSeconds`).
  static const fade = Duration(milliseconds: 350);

  @override
  State<LoadingScreen> createState() => _LoadingScreenState();
}

class _LoadingScreenState extends State<LoadingScreen>
    with SingleTickerProviderStateMixin {
  late final Ticker _ticker = createTicker(_tick);
  final ValueNotifier<double> _t = ValueNotifier(0);
  String _stage = '';
  bool _shown = false;

  /// 1 = opaca; baja a 0 al fundirse.
  double _opacity = 0;
  Duration _fadeFrom = Duration.zero;
  bool _fading = false;

  @override
  void initState() {
    super.initState();
    NativeLoading.overlay.addListener(_changed);
    _changed();
  }

  @override
  void dispose() {
    NativeLoading.overlay.removeListener(_changed);
    _ticker.dispose();
    _t.dispose();
    super.dispose();
  }

  void _changed() {
    final text = NativeLoading.overlay.value;
    if (text != null) {
      setState(() {
        _stage = text;
        _shown = true;
        _fading = false;
        _opacity = 1;
      });
      if (!_ticker.isActive) _ticker.start();
    } else if (_shown && !_fading) {
      _fading = true;
      _fadeFrom = _lastElapsed;
    }
  }

  Duration _lastElapsed = Duration.zero;

  void _tick(Duration elapsed) {
    _lastElapsed = elapsed;
    _t.value = elapsed.inMicroseconds / 1e6;
    if (!_fading) return;
    final k = (elapsed - _fadeFrom).inMicroseconds /
        LoadingScreen.fade.inMicroseconds;
    if (k >= 1) {
      _ticker.stop();
      setState(() {
        _shown = false;
        _fading = false;
        _opacity = 0;
      });
    } else {
      setState(() => _opacity = 1 - k);
    }
  }

  @override
  Widget build(BuildContext context) {
    if (!_shown) return const SizedBox.shrink();
    return Positioned.fill(
      child: Opacity(
        opacity: _opacity.clamp(0.0, 1.0),
        // Tapa todo y no deja pasar clics ni teclas al mundo que carga.
        child: AbsorbPointer(
          child: RepaintBoundary(
            child: CustomPaint(
              painter: LoomPainter(_t, _stage),
              size: Size.infinite,
            ),
          ),
        ),
      ),
    );
  }
}

/// Lo que pinta [LoadingScreen]: los mismos colores, letras y medidas que
/// `BuildBase`, `BuildStage` y `Paint` del runner.
class LoomPainter extends CustomPainter {
  LoomPainter(this.time, this.stage) : super(repaint: time);

  final ValueListenable<double> time;
  final String stage;

  @override
  void paint(Canvas canvas, Size size) {
    final w = size.width, h = size.height;
    if (w <= 0 || h <= 0) return;
    final all = Offset.zero & size;
    // Cielo de noche.
    canvas.drawRect(
      all,
      Paint()
        ..shader = ui.Gradient.linear(
          Offset.zero,
          Offset(0, h),
          const [Color.fromARGB(255, 13, 24, 40), Color.fromARGB(255, 34, 50, 72)],
        ),
    );
    // El resplandor tibio detrás del título (elipse de 0,7 × 0,5).
    final glow = Rect.fromCenter(
        center: Offset(w * 0.5, h * 0.42), width: w * 0.7, height: h * 0.5);
    canvas.save();
    canvas.translate(glow.center.dx, glow.center.dy);
    canvas.scale(glow.width / 2, glow.height / 2);
    canvas.drawCircle(
      Offset.zero,
      1,
      Paint()
        ..shader = ui.Gradient.radial(Offset.zero, 1, const [
          Color.fromARGB(46, 240, 200, 140),
          Color.fromARGB(0, 240, 200, 140),
        ]),
    );
    canvas.restore();
    // «Worldloom».
    _text(
      canvas,
      'Worldloom',
      TextStyle(
        fontFamily: 'Georgia',
        fontSize: math.max(18, h * 0.085),
        color: const Color.fromARGB(255, 243, 230, 196),
      ),
      Rect.fromLTWH(0, h * 0.27, w, h * 0.16),
      middle: true,
    );
    // La etapa.
    _text(
      canvas,
      stage,
      TextStyle(
        fontFamily: 'Segoe UI',
        fontSize: math.max(11, h * 0.026),
        color: const Color.fromARGB(255, 175, 194, 214),
      ),
      Rect.fromLTWH(0, h * 0.72, w, h * 0.2),
      middle: false,
    );
    // El telar, de borde a borde.
    final t = time.value;
    final steps = math.max(24, w ~/ 10);
    final stroke = math.max(1.5, h * 0.0028);
    for (var i = 0; i < LoomAnimation.threads; i++) {
      final path = Path();
      for (var k = 0; k <= steps; k++) {
        final u = k / steps;
        final x = w * LoomAnimation.x(u), y = h * LoomAnimation.y(i, u, t);
        k == 0 ? path.moveTo(x, y) : path.lineTo(x, y);
      }
      canvas.drawPath(
        path,
        Paint()
          ..style = PaintingStyle.stroke
          ..strokeWidth = stroke
          ..isAntiAlias = true
          ..color = Color.fromARGB(LoomAnimation.alpha(i), 238, 205, 140),
      );
    }
    // La lanzadera, sobre el hilo del medio.
    final u = LoomAnimation.shuttleU(t);
    final sx = w * LoomAnimation.x(u);
    final sy = h * LoomAnimation.y(LoomAnimation.threads ~/ 2, u, t);
    final r = math.max(3.0, h * 0.009);
    canvas.drawCircle(Offset(sx, sy), r * 2.5,
        Paint()..color = const Color.fromARGB(60, 255, 236, 190));
    canvas.drawCircle(Offset(sx, sy), r,
        Paint()..color = const Color.fromARGB(255, 255, 240, 205));
  }

  static void _text(Canvas canvas, String text, TextStyle style, Rect box,
      {required bool middle}) {
    final p = TextPainter(
      text: TextSpan(text: text, style: style),
      textAlign: TextAlign.center,
      textDirection: TextDirection.ltr,
    )..layout(minWidth: box.width, maxWidth: box.width);
    final dy = middle ? (box.height - p.height) / 2 : 0.0;
    p.paint(canvas, Offset(box.left, box.top + dy));
    p.dispose();
  }

  @override
  bool shouldRepaint(LoomPainter old) => old.stage != stage;
}
