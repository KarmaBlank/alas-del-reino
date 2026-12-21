import 'dart:async';
import 'dart:io';

/// `ALAS_LENTOS=<archivo>` (`rendimiento.md` §9.6.1): corre el juego en
/// una zona que mide cada tarea del hilo de Dart (timers, futuros,
/// mensajes de isolates, cuadros). La que pase de [limitMs] se anota con
/// la pila de donde se pidió. Sirve para cazar la espera fuera del cuadro.
/// Cuesta (una pila por cada tarea pedida): solo para medir.
abstract final class SlowZone {
  static const limitMs = 150;

  static R run<R>(R Function() body) {
    final path = Platform.environment['ALAS_LENTOS'];
    if (path == null || path.isEmpty) return body();
    final out = File(path);
    final clock = Stopwatch()..start();
    void note(int ms, StackTrace where) {
      final lines = where
          .toString()
          .split('\n')
          .where((l) => l.trim().isNotEmpty && !l.contains('slow_zone.dart'))
          .take(14)
          .join('\n    ');
      try {
        out.writeAsStringSync(
            't=${(clock.elapsedMilliseconds / 60000).toStringAsFixed(2)}min '
            'tarea=${ms}ms\n    $lines\n',
            mode: FileMode.append);
      } catch (_) {}
    }

    return runZoned(body,
        zoneSpecification: ZoneSpecification(
          registerCallback: <T>(self, parent, zone, f) {
            final where = StackTrace.current;
            return parent.registerCallback(zone, () {
              final w = Stopwatch()..start();
              final r = f();
              final ms = w.elapsedMilliseconds;
              if (ms > limitMs) note(ms, where);
              return r;
            });
          },
          registerUnaryCallback: <T, A>(self, parent, zone, f) {
            final where = StackTrace.current;
            return parent.registerUnaryCallback(zone, (A a) {
              final w = Stopwatch()..start();
              final r = f(a);
              final ms = w.elapsedMilliseconds;
              if (ms > limitMs) note(ms, where);
              return r;
            });
          },
          registerBinaryCallback: <T, A, B>(self, parent, zone, f) {
            final where = StackTrace.current;
            return parent.registerBinaryCallback(zone, (A a, B b) {
              final w = Stopwatch()..start();
              final r = f(a, b);
              final ms = w.elapsedMilliseconds;
              if (ms > limitMs) note(ms, where);
              return r;
            });
          },
        ));
  }
}
