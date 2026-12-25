import 'dart:io';
import 'dart:ui' as ui;

import 'package:flutter/rendering.dart';
import 'package:flutter/scheduler.dart';
import 'package:flutter/widgets.dart';

/// `--video-cuadros <carpeta>` (`trailer.md` §6): el tráiler a paso fijo
/// de 1/60 s, aunque cada cuadro tarde más en dibujarse, guardando cada
/// uno como PNG numerado (00001.png…) a 1920×1080. La escena se dibuja a
/// ese tamaño en una capa aparte (en la ventana se ve achicada), así no
/// depende del tamaño de la ventana.
abstract final class TrailerCapture {
  /// La carpeta de los cuadros; null: tiempo real (sin capturar).
  static String? dir;

  static bool get on => dir != null;

  /// `--vertical`: 1080×1920, para los videos cortos.
  static bool vertical = false;
  static int get width => vertical ? 1080 : 1920;
  static int get height => vertical ? 1920 : 1080;

  /// Un cuadro de simulación por cuadro de video.
  static const frameDt = 1 / 60;

  /// Cuántos PNG pueden estar codificándose a la vez antes de frenar el
  /// mundo (cada uno es una imagen de 8 MB en memoria).
  static const maxInFlight = 3;

  static final GlobalKey _key = GlobalKey(debugLabel: 'cuadros');
  static int _inFlight = 0, _next = 1;
  static double _dpr = 1;

  /// Cuadros guardados y el primer error (si hubo).
  static int written = 0;
  static String? error;

  /// Hay que esperar a que se guarden cuadros antes de avanzar el mundo.
  static bool get holding => on && _inFlight >= maxInFlight;

  /// Todo lo pedido ya está en disco.
  static bool get idle => _inFlight == 0;

  /// El paso del mundo: fijo con la captura, el real sin ella.
  static double step(double dt) => on ? frameDt : dt;

  /// La resolución de la escena: con la captura, la que da 1920×1080.
  static double? pixelRatio(BuildContext context) =>
      on ? View.of(context).devicePixelRatio : null;

  /// Envuelve la escena: a 1920×1080 píxeles en su propia capa, achicada
  /// para caber en la ventana.
  static Widget frame(BuildContext context, Widget scene) {
    if (!on) return scene;
    _dpr = View.of(context).devicePixelRatio;
    return ColoredBox(
      color: const Color(0xFF000000),
      child: FittedBox(
        child: SizedBox(
          width: width / _dpr,
          height: height / _dpr,
          child: RepaintBoundary(key: _key, child: scene),
        ),
      ),
    );
  }

  /// Guarda el cuadro que se está armando (llamar durante el paso del
  /// mundo: se toma después de dibujarlo).
  /// Con [name], va a ese archivo y no cuenta en la numeración.
  static void grab({String? name}) {
    if (!on) return;
    final file = name ?? (_next++).toString().padLeft(5, '0');
    _inFlight++;
    SchedulerBinding.instance.addPostFrameCallback((_) => _save(file));
  }

  static Future<void> _save(String name) async {
    ui.Image? image;
    try {
      final box = _key.currentContext?.findRenderObject();
      if (box is! RenderRepaintBoundary) throw StateError('sin escena');
      image = box.toImageSync(pixelRatio: _dpr);
      final png = await image.toByteData(format: ui.ImageByteFormat.png);
      if (png == null) throw StateError('PNG vacío');
      await File('$dir${Platform.pathSeparator}$name.png')
          .writeAsBytes(png.buffer.asUint8List(), flush: false);
      written++;
    } catch (e) {
      error ??= 'Cuadro $name: $e';
    } finally {
      image?.dispose();
      _inFlight--;
    }
  }
}
