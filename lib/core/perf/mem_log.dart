import 'dart:io';

/// Registro de memoria y cuadros, uno por minuto (`ALAS_MEMLOG=1`; pedido
/// del orquestador, 2026-12-17: la memoria privada llegaba a 5,2 GB y los
/// cuadros caían al picar, talar y cargar cuevas).
///
/// - Cada línea va a `memlog.txt` (o `ALAS_MEMLOG_FILE`) y trae:
///   - la memoria residente;
///   - los cuadros del minuto, cuántos pasaron de 50 ms y el peor;
///   - las mallas subidas a la GPU por sitio, con su total en MB. Un
///     `DeviceBuffer` no se suelta hasta que el GC de Dart finaliza su
///     objeto, y en Windows flutter_scene no lo puede soltar antes;
///   - el tamaño de cada caché anotada con [size].
/// - Sin la variable no hace nada: una comparación por llamada.
abstract final class MemLog {
  static final bool enabled = Platform.environment['ALAS_MEMLOG'] == '1';

  /// Mallas subidas por sitio: cuántas y bytes aproximados (72 B por
  /// vértice, el formato de `UnskinnedGeometry`, más 4 B por índice).
  static final Map<String, (int, int)> uploads = {};

  static final Map<String, int Function()> _sizes = {};

  /// Anota una malla subida en [site] con [vertices] vértices e
  /// [indices] índices.
  static void upload(String site, int vertices, int indices) {
    if (!enabled) return;
    final o = uploads[site] ?? (0, 0);
    uploads[site] = (o.$1 + 1, o.$2 + vertices * 72 + indices * 4);
  }

  /// Una caché que se cuenta en cada línea.
  static void size(String name, int Function() count) {
    if (!enabled) return;
    _sizes[name] = count;
  }

  static double _t = 0, _minuteAt = 0, _worst = 0;
  static int _frames = 0, _slow = 0;
  static IOSink? _out;

  /// Cada cuadro, con su duración [dt] (s).
  static void frame(double dt) {
    if (!enabled) return;
    _t += dt;
    _frames++;
    if (dt > 0.05) _slow++;
    if (dt > _worst) _worst = dt;
    if (_t - _minuteAt < 60) return;
    _minuteAt = _t;
    String mb(int b) => (b / (1 << 20)).toStringAsFixed(1);
    final up = [
      for (final e in uploads.entries)
        '${e.key}=${e.value.$1}/${mb(e.value.$2)}MB',
    ].join(' ');
    final sizes = [
      for (final e in _sizes.entries) '${e.key}=${e.value()}',
    ].join(' ');
    final line = 'min=${(_t / 60).toStringAsFixed(1)} '
        'rss=${mb(ProcessInfo.currentRss)}MB '
        'maxRss=${mb(ProcessInfo.maxRss)}MB '
        'cuadros=$_frames >50ms=$_slow peor=${(_worst * 1000).toStringAsFixed(0)}ms '
        '| subidas $up | cachés $sizes';
    _out ??= File(Platform.environment['ALAS_MEMLOG_FILE'] ?? 'memlog.txt')
        .openWrite(mode: FileMode.append);
    _out!.writeln(line);
    _out!.flush();
    _frames = 0;
    _slow = 0;
    _worst = 0;
  }
}
