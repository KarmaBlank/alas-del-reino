import 'dart:ffi';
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
  static void upload(String site, int vertices, int indices,
      {int vertexBytes = 72}) {
    if (!enabled) return;
    final o = uploads[site] ?? (0, 0);
    uploads[site] =
        (o.$1 + 1, o.$2 + vertices * vertexBytes + indices * 4);
  }

  /// Una caché que se cuenta en cada línea.
  static void size(String name, int Function() count) {
    if (!enabled) return;
    _sizes[name] = count;
  }

  /// La memoria privada del proceso (la que muestra el Administrador de
  /// tareas, bytes), o la residente si no se puede leer.
  static int privateBytes() {
    final p = _Psapi.instance;
    return p == null ? ProcessInfo.currentRss : p.privateUsage();
  }

  static String _mb(int b) => (b / (1 << 20)).toStringAsFixed(0);

  /// Anota la memoria privada al terminar la etapa [name] de la carga.
  static void stage(String name) {
    if (!enabled) return;
    _write('etapa=$name privada=${_mb(privateBytes())}MB '
        'rss=${_mb(ProcessInfo.currentRss)}MB');
  }

  /// Síncrono: unas pocas líneas por minuto. Con un sink, escribir
  /// mientras corría el `flush` anterior tiraba «StreamSink is bound to a
  /// stream» y la carga no seguía.
  static void _write(String line) {
    _out.writeAsStringSync('$line\n', mode: FileMode.append, flush: true);
  }

  static double _early = 0;

  static double _t = 0, _minuteAt = 0, _worst = 0;
  static int _frames = 0, _slow = 0;
  static final File _out =
      File(Platform.environment['ALAS_MEMLOG_FILE'] ?? 'memlog.txt');

  /// Cada cuadro, con su duración [dt] (s).
  static void frame(double dt) {
    if (!enabled) return;
    _t += dt;
    _frames++;
    if (dt > 0.05) _slow++;
    if (dt > _worst) _worst = dt;
    // Los primeros 2 min, la privada cada 5 s (lo que sube al empezar).
    if (_t < 120 && _t - _early >= 5) {
      _early = _t;
      _write('t=${_t.toStringAsFixed(0)}s privada=${_mb(privateBytes())}MB');
    }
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
        'privada=${mb(privateBytes())}MB '
        'rss=${mb(ProcessInfo.currentRss)}MB '
        'maxRss=${mb(ProcessInfo.maxRss)}MB '
        'cuadros=$_frames >50ms=$_slow peor=${(_worst * 1000).toStringAsFixed(0)}ms '
        '| subidas $up | cachés $sizes';
    _write(line);
    _frames = 0;
    _slow = 0;
    _worst = 0;
  }
}

/// `K32GetProcessMemoryInfo` de Windows: `PrivateUsage` de
/// `PROCESS_MEMORY_COUNTERS_EX` (80 bytes, en el byte 72).
final class _Psapi {
  _Psapi._(DynamicLibrary k)
      : _process = k.lookupFunction<IntPtr Function(), int Function()>(
            'GetCurrentProcess')(),
        _info = k.lookupFunction<Int32 Function(IntPtr, Pointer<Uint8>, Uint32),
            int Function(int, Pointer<Uint8>, int)>('K32GetProcessMemoryInfo'),
        _buf = Pointer<Uint8>.fromAddress(k.lookupFunction<
                IntPtr Function(Uint32, IntPtr),
                int Function(int, int)>('GlobalAlloc')(0 /* GMEM_FIXED */, 80));

  static final _Psapi? instance = () {
    if (!Platform.isWindows) return null;
    try {
      return _Psapi._(DynamicLibrary.open('kernel32.dll'));
    } catch (_) {
      return null;
    }
  }();

  final int _process;
  final int Function(int, Pointer<Uint8>, int) _info;
  final Pointer<Uint8> _buf;

  int privateUsage() {
    _buf.cast<Uint32>().value = 80;
    if (_info(_process, _buf, 80) == 0) return ProcessInfo.currentRss;
    return (_buf + 72).cast<Uint64>().value;
  }
}
