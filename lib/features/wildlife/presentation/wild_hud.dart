import 'dart:math' as math;

import 'package:flutter/widgets.dart';

import 'wild_controller.dart';

/// HUD de la fase 8 (`pesca_y_cocina.md` §4.2.3, §5.3, §6.1): guía de
/// la pelea de pesca, carga del lance, barra de oxígeno y efectos de
/// comida. Un solo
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

    // Dónde caerá el corcho (§4.2.7): el anillo proyectado, encima de
    // todo.
    if (hud.aimOn) _paintAim(canvas, size, center, k);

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

    // Pelea de pesca (§4.2.3): flechas al lado al que jalar, tensión,
    // distancia del pez y «¡Recoge!» con el pez cansado.
    if (hud.fight) _paintFight(canvas, size, center, k);

    // Picada (§4.2.5): «¡Pica!» grande que parpadea sobre la mira.
    if (hud.bite) {
      final on = math.sin(hud.time * 2 * math.pi * 4) > -0.3;
      _bubble(canvas, center + Offset(0, -70 * k), k * (on ? 1.15 : 1.0),
          '¡Pica!  ¡Clic!', on ? const Color(0xF2FFE3A0) : _paper);
    }

    // Final del lance (§4.2.6): «Cayó en tierra: apunta al agua» (rojo),
    // «Se escapó… prueba otra vez», etc., grande sobre la mira.
    final notice = hud.notice;
    if (notice != null && hud.noticeAlpha > 0.01) {
      canvas.saveLayer(
          null,
          Paint()
            ..color = Color.fromRGBO(0, 0, 0, hud.noticeAlpha.clamp(0.0, 1.0)));
      _bubble(canvas, center + Offset(0, -70 * k), k, notice,
          hud.noticeRed ? const Color(0xF2F4B3A6) : _paper);
      canvas.restore();
    }

    // El pez sacado: su nombre bajo la mira mientras se ve.
    final caught = hud.caught;
    if (caught != null && hud.caughtAlpha > 0.01) {
      canvas.saveLayer(
          null,
          Paint()
            ..color = Color.fromRGBO(0, 0, 0, hud.caughtAlpha.clamp(0.0, 1.0)));
      _bubble(canvas, center + Offset(0, 120 * k), k, caught, _paper);
      canvas.restore();
    }

    // Oxígeno (§5.3): barra como las de vida, sobre la mira.
    if (hud.breathAlpha > 0.01) _paintBreath(canvas, center, k);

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

  static const _green = Color(0xFF7DAE55),
      _yellow = Color(0xFFE7C23A),
      _orange = Color(0xFFE79A2A),
      _red = Color(0xFFD8503A);

  static final TextPainter _reelText = TextPainter(
    text: const TextSpan(
        text: '¡Recoge!',
        style: TextStyle(
            color: _ink, fontSize: 22, fontWeight: FontWeight.w800)),
    textDirection: TextDirection.ltr,
  )..layout();

  void _paintFight(Canvas canvas, Size size, Offset center, double k) {
    // El aviso de abajo (`PromptView`) va a 0,08 del alto bajo el centro
    // (0,15 con la caña, §4.2.9): la barra y el riel van debajo de él, sin
    // encimarse (§4.2.8).
    final below = size.height * (hud.lowPrompt ? 0.15 : 0.08) + 44 * k;
    final t = hud.time;
    final fill = Paint();
    final ink = Paint()
      ..color = _ink
      ..style = PaintingStyle.stroke
      ..strokeWidth = 2 * k
      ..strokeJoin = StrokeJoin.round;

    if (!hud.tired) {
      // Flechas («« o »») al lado al que hay que jalar: verdes si ya
      // contrarresta; si no, naranjas que laten. En el aviso parpadean.
      final side = hud.pullHint.toDouble();
      final ok = hud.countering && !hud.warning;
      final pulse = hud.warning
          ? (math.sin(t * 2 * math.pi * 5) > 0 ? 1.0 : 0.35)
          : (ok ? 1.0 : 0.6 + 0.4 * math.sin(t * 2 * math.pi * 3).abs());
      final base = ok ? _green : _orange;
      fill.color = base.withValues(alpha: pulse);
      for (var i = 0; i < 2; i++) {
        final x = center.dx + side * (70 + 26 * i) * k;
        final h = 22 * k, w = 16 * k;
        final arrow = Path()
          ..moveTo(x + side * w, center.dy)
          ..lineTo(x, center.dy - h)
          ..lineTo(x + side * 0.35 * w, center.dy)
          ..lineTo(x, center.dy + h)
          ..close();
        canvas.drawPath(arrow, fill);
        canvas.drawPath(arrow, ink);
      }
      // La tecla que toca (A o D) junto a las flechas.
      _keyCap(canvas, center + Offset(side * 150 * k, 0), k,
          side < 0 ? 'A' : 'D', base.withValues(alpha: 0.35 + 0.65 * pulse));
      // Del otro lado, el pez chiquito que tira hacia allá.
      final fishSide = -side;
      _fishGlyph(canvas, center + Offset(fishSide * 80 * k, 0), fishSide, k);
      _label(canvas, center + Offset(fishSide * 80 * k, 18 * k), k, 'tira');
    } else {
      // Cansado: «¡Recoge!» latiendo, con el clic izquierdo.
      final s = hud.reeling ? 1.0 : 1 + 0.08 * math.sin(t * 2 * math.pi * 2.5);
      canvas.save();
      canvas.translate(center.dx, center.dy - 64 * k);
      canvas.scale(s * k);
      final w = _reelText.width;
      final box = Rect.fromLTWH(-w / 2 - 34, -16, w + 46, 32);
      canvas.drawRRect(RRect.fromRectAndRadius(box, const Radius.circular(8)),
          Paint()..color = hud.reeling ? const Color(0xF2D9ECC8) : _paper);
      // Ratón con el botón izquierdo pintado.
      final m = Rect.fromLTWH(box.left + 8, -11, 16, 22);
      final mr = RRect.fromRectAndRadius(m, const Radius.circular(7));
      canvas.drawRRect(mr, Paint()..color = const Color(0xFFFFFFFF));
      canvas.save();
      canvas.clipRRect(mr);
      canvas.drawRect(Rect.fromLTWH(m.left, m.top, m.width / 2, m.height * 0.45),
          Paint()..color = _green);
      canvas.restore();
      canvas.drawRRect(mr, _stroke..strokeWidth = 1.5);
      _reelText.paint(canvas, Offset(m.right + 6, -_reelText.height / 2));
      canvas.drawRRect(RRect.fromRectAndRadius(box, const Radius.circular(8)),
          _stroke..strokeWidth = 2);
      canvas.restore();
    }

    // Tensión: barra bajo la mira; en rojo tiembla.
    final tn = hud.tension;
    final color = tn < 0.6 ? _green : (tn < 0.85 ? _yellow : _red);
    final shake = tn >= 0.85 ? math.sin(t * 70) * 2.5 * k : 0.0;
    final bar = Rect.fromCenter(
        center: center + Offset(shake, below), width: 170 * k, height: 12 * k);
    final rr = RRect.fromRectAndRadius(bar, Radius.circular(6 * k));
    canvas.drawRRect(rr, Paint()..color = _paper);
    canvas.drawRRect(
        RRect.fromRectAndRadius(
            Rect.fromLTWH(bar.left, bar.top, bar.width * tn, bar.height),
            Radius.circular(6 * k)),
        Paint()..color = color);
    // Marcas de 0,6 y 0,85.
    for (final m in const [0.6, 0.85]) {
      final x = bar.left + bar.width * m;
      canvas.drawLine(Offset(x, bar.top), Offset(x, bar.bottom),
          _stroke..strokeWidth = 1);
    }
    canvas.drawRRect(rr, _stroke..strokeWidth = 2);

    // Distancia: línea fina del jugador (izquierda) al tope del sedal.
    final ly = center.dy + below + 22 * k;
    final l0 = center.dx - 85 * k, l1 = center.dx + 85 * k;
    canvas.drawLine(Offset(l0, ly), Offset(l1, ly),
        _stroke..strokeWidth = 1.5);
    canvas.drawCircle(Offset(l0, ly), 4 * k, Paint()..color = _ink);
    canvas.drawLine(Offset(l1, ly - 5 * k), Offset(l1, ly + 5 * k),
        Paint()
          ..color = hud.line > 0.8 ? _red : _ink
          ..strokeWidth = 2 * k);
    _fishGlyph(canvas, Offset(l0 + (l1 - l0) * hud.line, ly), 1, k * 0.8);
  }

  void _paintAim(Canvas canvas, Size size, Offset center, double k) {
    final focal = size.height / 2 / math.tan(hud.fovY / 2);
    Offset? at(List<double> p, int i) {
      final z = p[i + 2];
      if (z < 0.05) return null;
      return center + Offset(p[i] / z * focal, -p[i + 1] / z * focal);
    }

    final path = Path();
    var open = true;
    for (var i = 0; i < hud.aimRing.length; i += 3) {
      final o = at(hud.aimRing, i);
      if (o == null) {
        open = true;
        continue;
      }
      if (open) {
        path.moveTo(o.dx, o.dy);
        open = false;
      } else {
        path.lineTo(o.dx, o.dy);
      }
    }
    final color =
        hud.aimWater ? const Color(0xFFCFEEFC) : const Color(0xFFE04A3A);
    canvas.drawPath(
        path,
        Paint()
          ..color = const Color(0xCC1B2630)
          ..style = PaintingStyle.stroke
          ..strokeWidth = 7 * k);
    canvas.drawPath(
        path,
        Paint()
          ..color = color
          ..style = PaintingStyle.stroke
          ..strokeWidth = 4 * k);
    final c = at(hud.aimCenter, 0);
    if (c != null) {
      canvas.drawCircle(c, 5 * k, Paint()..color = const Color(0xCC1B2630));
      canvas.drawCircle(c, 3.5 * k, Paint()..color = color);
    }
    // Por qué no llega al agua, mientras cargas (§4.2.9): sobre la mira.
    final hint = hud.aimHint;
    if (hint != null) {
      _bubble(canvas, center + Offset(0, -70 * k), k * 0.85, hint,
          const Color(0xF2F4B3A6));
    }
  }

  /// Un cartel de papel con [text] centrado en [at].
  void _bubble(Canvas canvas, Offset at, double k, String text, Color bg) {
    final tp = TextPainter(
      text: TextSpan(
          text: text,
          style: TextStyle(
              color: _ink, fontSize: 24 * k, fontWeight: FontWeight.w800)),
      textDirection: TextDirection.ltr,
    )..layout();
    final box = Rect.fromCenter(
        center: at, width: tp.width + 28 * k, height: tp.height + 12 * k);
    final rr = RRect.fromRectAndRadius(box, Radius.circular(9 * k));
    canvas.drawRRect(rr, Paint()..color = bg);
    canvas.drawRRect(rr, _stroke..strokeWidth = 2 * k);
    tp.paint(canvas, Offset(box.left + 14 * k, box.top + 6 * k));
  }

  /// Texto chico centrado (sin fondo).
  void _label(Canvas canvas, Offset at, double k, String text) {
    final tp = TextPainter(
      text: TextSpan(
          text: text,
          style: TextStyle(
              color: const Color(0xFFF3EAD7),
              fontSize: 13 * k,
              fontWeight: FontWeight.w700,
              shadows: const [Shadow(color: _ink, blurRadius: 3)])),
      textDirection: TextDirection.ltr,
    )..layout();
    tp.paint(canvas, at - Offset(tp.width / 2, 0));
  }

  /// Una tecla dibujada con su letra.
  void _keyCap(Canvas canvas, Offset at, double k, String key, Color fill) {
    final box = Rect.fromCenter(center: at, width: 34 * k, height: 34 * k);
    final rr = RRect.fromRectAndRadius(box, Radius.circular(6 * k));
    canvas.drawRRect(rr.shift(Offset(0, 3 * k)), Paint()..color = _ink);
    canvas.drawRRect(rr, Paint()..color = const Color(0xFFFFFFFF));
    canvas.drawRRect(rr, Paint()..color = fill);
    canvas.drawRRect(rr, _stroke..strokeWidth = 2 * k);
    final tp = TextPainter(
      text: TextSpan(
          text: key,
          style: TextStyle(
              color: _ink, fontSize: 20 * k, fontWeight: FontWeight.w900)),
      textDirection: TextDirection.ltr,
    )..layout();
    tp.paint(canvas, at - Offset(tp.width / 2, tp.height / 2));
  }

  /// Un pez de perfil mirando a [dir] (−1 izquierda, +1 derecha).
  void _fishGlyph(Canvas canvas, Offset at, double dir, double k) {
    final d = dir == 0 ? 1.0 : dir;
    final p = Path()
      ..moveTo(at.dx + d * 10 * k, at.dy)
      ..quadraticBezierTo(at.dx, at.dy - 7 * k, at.dx - d * 8 * k, at.dy)
      ..quadraticBezierTo(at.dx, at.dy + 7 * k, at.dx + d * 10 * k, at.dy)
      ..moveTo(at.dx - d * 8 * k, at.dy)
      ..lineTo(at.dx - d * 14 * k, at.dy - 5 * k)
      ..lineTo(at.dx - d * 14 * k, at.dy + 5 * k)
      ..close();
    canvas.drawPath(p, Paint()..color = const Color(0xFF4F7F8F));
    canvas.drawPath(p, _stroke..strokeWidth = 1.5);
  }

  /// Barra de oxígeno (`pesca_y_cocina.md` §5.3): 160 × 8, 46 px sobre
  /// la mira, con el estilo de las barras de vida (`combate.md` §4.1.1)
  /// y una burbujita a la izquierda. Bajo 25 % late a teja.
  void _paintBreath(Canvas canvas, Offset center, double k) {
    final a = hud.breathAlpha.clamp(0.0, 1.0);
    final w = 160 * k, h = 8 * k;
    final rect = Rect.fromCenter(
        center: center + Offset(0, -46 * k), width: w, height: h);
    final r = RRect.fromRectAndRadius(rect, Radius.circular(h / 2));
    var c = const Color(0xFF7FD3F0);
    if (hud.breath < 0.25) {
      final t = 0.5 + 0.5 * math.sin(hud.time * 2 * math.pi * 1.5);
      c = Color.lerp(const Color(0xFFE07A3A), c, t)!;
    }
    canvas.drawRRect(r, Paint()..color = Color.fromRGBO(10, 8, 6, 0.45 * a));
    canvas.save();
    canvas.clipRRect(r);
    canvas.drawRect(
      Rect.fromLTWH(rect.left, rect.top, w * hud.breath.clamp(0.0, 1.0), h),
      Paint()..color = c.withValues(alpha: a),
    );
    canvas.restore();
    canvas.drawRRect(
      r,
      Paint()
        ..style = PaintingStyle.stroke
        ..strokeWidth = 1.2 * k
        ..color = Color.fromRGBO(26, 20, 16, 0.85 * a),
    );
    // La burbujita: círculo celeste con borde y un brillo.
    final b = Offset(rect.left - 12 * k, rect.center.dy);
    canvas.drawCircle(
        b, 6 * k, Paint()..color = c.withValues(alpha: 0.9 * a));
    canvas.drawCircle(
        b,
        6 * k,
        Paint()
          ..style = PaintingStyle.stroke
          ..strokeWidth = 1.2 * k
          ..color = Color.fromRGBO(26, 20, 16, 0.85 * a));
    canvas.drawCircle(b + Offset(-2 * k, -2 * k), 1.6 * k,
        Paint()..color = Color.fromRGBO(255, 255, 255, 0.9 * a));
  }

  @override
  bool shouldRepaint(_HudPainter old) => old.hud != hud;
}
