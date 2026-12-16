import 'dart:ui' as ui;

import 'package:flutter/widgets.dart';

import 'hud_icon_sdf.dart';

export 'hud_icon_sdf.dart' show HudIcon;

/// Los íconos del HUD ya rasterizados (`docs/specs/iconografia.md` §4):
/// cada (ícono, tamaño en px físicos, variante) se rasteriza una sola vez
/// y se guarda como imagen. Nada se calcula por cuadro.
abstract final class HudIconImages {
  static final _cache = <(HudIcon, int, bool), ui.Image>{};
  static final _pending = <(HudIcon, int, bool)>{};

  /// Sube cada vez que una imagen nueva queda lista (para repintar).
  static final ready = ValueNotifier<int>(0);

  /// La imagen de [icon] a [px] × [px] px físicos, o null si se está
  /// preparando (llega en el próximo cuadro y avisa con [ready]).
  static ui.Image? get(HudIcon icon, int px, {bool mono = false}) {
    final key = (icon, px.clamp(8, 256), mono);
    final hit = _cache[key];
    if (hit != null || _pending.contains(key)) return hit;
    _pending.add(key);
    final pixels = rasterHudIcon(icon, key.$2, mono: mono);
    // Los píxeles van premultiplicados, como los toma el motor.
    ui.decodeImageFromPixels(pixels, key.$2, key.$2, ui.PixelFormat.rgba8888,
        (img) {
      _pending.remove(key);
      _cache[key] = img;
      ready.value++;
    });
    return null;
  }

  /// Pinta [icon] en [dst] con opacidad [alpha]; [dpr]: píxeles físicos
  /// por lógico, para rasterizar al tamaño real.
  static void paint(Canvas canvas, HudIcon icon, Rect dst,
      {double alpha = 1, double dpr = 1, bool mono = false}) {
    if (alpha < 0.01) return;
    final img = get(icon, (dst.shortestSide * dpr).round(), mono: mono);
    if (img == null) return;
    canvas.drawImageRect(
      img,
      Rect.fromLTWH(0, 0, img.width.toDouble(), img.height.toDouble()),
      dst,
      Paint()
        ..color = Color.fromRGBO(0, 0, 0, alpha.clamp(0.0, 1.0))
        ..filterQuality = FilterQuality.medium,
    );
  }
}

/// Un ícono del HUD como widget, de [size] px lógicos.
class HudIconView extends StatelessWidget {
  const HudIconView(this.icon, {super.key, this.size = 24, this.mono = false});

  final HudIcon icon;
  final double size;

  /// Variante papel (§2 I5).
  final bool mono;

  @override
  Widget build(BuildContext context) {
    final dpr = MediaQuery.maybeDevicePixelRatioOf(context) ?? 1;
    return ValueListenableBuilder<int>(
      valueListenable: HudIconImages.ready,
      builder: (_, _, _) => CustomPaint(
        size: Size.square(size),
        painter: _HudIconPainter(icon, mono, dpr, HudIconImages.ready.value),
      ),
    );
  }
}

class _HudIconPainter extends CustomPainter {
  _HudIconPainter(this.icon, this.mono, this.dpr, this.version);

  final HudIcon icon;
  final bool mono;
  final double dpr;
  final int version;

  @override
  void paint(Canvas canvas, Size size) => HudIconImages.paint(
      canvas, icon, Offset.zero & size, dpr: dpr, mono: mono);

  @override
  bool shouldRepaint(_HudIconPainter old) =>
      old.icon != icon || old.mono != mono || old.dpr != dpr || old.version != version;
}
