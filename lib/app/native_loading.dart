import 'dart:convert';
import 'dart:io';

import 'package:flutter/foundation.dart';
import 'package:flutter/scheduler.dart';
import 'package:flutter/services.dart';

/// La ventana de carga del runner de Windows (`rendimiento.md` §7.0.1).
///
/// Mientras el juego carga, el hilo de Flutter (que en Windows también
/// atiende la ventana) se traba segundos seguidos compilando shaders. La
/// animación de carga la dibuja el runner en otro hilo y la ventana del
/// juego queda oculta hasta que se llama a [ready]. En otras plataformas,
/// o con `--sin-ventana-carga`, no hace nada.
abstract final class NativeLoading {
  static const _channel = MethodChannel('worldloom/carga');
  static bool _ready = false;
  static String? _last;

  /// La carga la dibuja Flutter (`LoadingScreen`) y no el runner: el
  /// cambio de mundo dentro del proceso (`mundos.md` §8), con la ventana
  /// del juego ya a la vista.
  static bool _inFlutter = false;

  /// La etapa que muestra la carga de Flutter (null: no se ve).
  static final ValueNotifier<String?> overlay = ValueNotifier(null);

  /// Si la carga de ahora es la de Flutter.
  static bool get inFlutter => _inFlutter;

  /// Vuelve a cargar con la ventana del juego a la vista (cambio de
  /// mundo): la carga de Flutter tapa todo desde ya con [text], y [stage]
  /// y [ready] pasan a ella.
  static void again(String text) {
    _ready = false;
    _inFlutter = true;
    _last = text;
    overlay.value = text;
  }

  /// `--tiempos-carga <archivo>`: al avisar «listo» se anotan en
  /// `<archivo>.etapas.json` los ms de cada etapa de la carga, más la
  /// espera de cuadros tranquilos (`calma`) y el total desde que arrancó
  /// Dart (`total_dart`).
  static String? timesPath;
  static final Stopwatch _sinceStart = Stopwatch();

  /// Desde dónde cuenta `total_dart` (llamar al empezar `main`).
  static void markStart() => _sinceStart.start();

  /// El texto de la etapa que muestra la ventana de carga.
  static void stage(String text) {
    if (_ready || text == _last) return;
    _last = text;
    if (_inFlutter) {
      overlay.value = text;
      return;
    }
    _call('etapa', text);
  }

  /// Cargó: se muestra el juego y la ventana de carga se funde. Antes,
  /// con la ventana todavía oculta, espera [calm] cuadros seguidos de
  /// menos de [calmMs] ms (los primeros de la escena compilan lo que
  /// faltaba y traban segundos), hasta [maxWait] como mucho.
  static Future<void> ready({
    int calm = 10,
    int calmMs = 40,
    Duration maxWait = const Duration(seconds: 6),
    Map<String, int>? loadTimes,
  }) async {
    if (_ready) return;
    _ready = true;
    final total = Stopwatch()..start();
    final frame = Stopwatch()..start();
    var inARow = 0;
    while (inARow < calm && total.elapsed < maxWait) {
      SchedulerBinding.instance.scheduleFrame();
      await SchedulerBinding.instance.endOfFrame;
      inARow = frame.elapsedMilliseconds < calmMs ? inARow + 1 : 0;
      frame.reset();
    }
    final path = timesPath;
    if (path != null) {
      try {
        File('$path.etapas.json').writeAsStringSync(jsonEncode({
          ...?loadTimes,
          'calma': total.elapsedMilliseconds,
          'total_dart': _sinceStart.elapsedMilliseconds,
        }));
      } on FileSystemException {
        // Solo para medir.
      }
    }
    if (_inFlutter) {
      // La carga de Flutter se funde (lo mismo que la del runner).
      _inFlutter = false;
      overlay.value = null;
      return;
    }
    await _call('listo');
  }

  static Future<void> _call(String method, [Object? argument]) async {
    if (!Platform.isWindows) return;
    try {
      await _channel.invokeMethod<void>(method, argument);
    } on MissingPluginException {
      // Sin la ventana de carga (`--sin-ventana-carga`): nada que avisar.
    } on PlatformException {
      // Igual: el juego se muestra solo a los 5 min si algo falló.
    }
  }
}
