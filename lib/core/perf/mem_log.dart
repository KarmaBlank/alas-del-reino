import 'dart:developer' show NativeRuntime;
import 'dart:ffi';
import 'dart:math' as math;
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
  /// Encendido con la variable, o por una prueba que lo necesita
  /// (`--prueba-rendimiento`) antes de cargar el mundo.
  static bool enabled = Platform.environment['ALAS_MEMLOG'] == '1';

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

  /// El reparto de la privada por heaps de Windows y regiones (ver
  /// [_Windows]); vacío fuera de Windows.
  static List<String> windowsBreakdown() =>
      _Windows.instance?.report() ?? const <String>[];

  /// Anota la memoria privada al terminar la etapa [name] de la carga.
  static void stage(String name) {
    if (!enabled) return;
    _write('etapa=$name privada=${_mb(privateBytes())}MB '
        'rss=${_mb(ProcessInfo.currentRss)}MB ${_sizesLine()}');
  }

  /// Las cachés anotadas. En la carga, alguna todavía no existe (un
  /// campo `late`): esa sale con «?» en vez de cortar la carga.
  static String sizesLine() => _sizesLine();

  static String _sizesLine() => [
        for (final e in _sizes.entries)
          '${e.key}=${() {
            try {
              return '${e.value()}';
            } catch (_) {
              return '?';
            }
          }()}',
      ].join(' ');

  /// Síncrono: unas pocas líneas por minuto. Con un sink, escribir
  /// mientras corría el `flush` anterior tiraba «StreamSink is bound to a
  /// stream» y la carga no seguía.
  static void _write(String line) {
    _out.writeAsStringSync('$line\n', mode: FileMode.append, flush: true);
  }

  static double _early = 0;
  static final double? _snapAt =
      double.tryParse(Platform.environment['ALAS_HEAPSNAP'] ?? '');
  static bool _snapDone = false;

  /// Segundos entre líneas (`ALAS_MEMLOG_SEG`, 60 si no está).
  static final double period =
      double.tryParse(Platform.environment['ALAS_MEMLOG_SEG'] ?? '') ?? 60;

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
    // El heap de Dart con lo nativo de cada objeto (`ALAS_HEAPSNAP=<min>`),
    // junto a memlog.txt: para repartir la privada por tipo.
    final snapAt = _snapAt;
    if (!_snapDone && snapAt != null && _t >= snapAt * 60) {
      _snapDone = true;
      final path = '${_out.parent.path}${Platform.pathSeparator}heap.dartheap';
      try {
        NativeRuntime.writeHeapSnapshotToFile(path);
        _write('heapsnap=$path privada=${_mb(privateBytes())}MB');
        for (final l in windowsBreakdown()) {
          _write(l);
        }
      } catch (e) {
        _write('heapsnap fallo: $e');
      }
    }
    if (_t - _minuteAt < period) return;
    final span = _t - _minuteAt;
    _minuteAt = _t;
    String mb(int b) => (b / (1 << 20)).toStringAsFixed(1);
    final up = [
      for (final e in uploads.entries)
        '${e.key}=${e.value.$1}/${mb(e.value.$2)}MB',
    ].join(' ');
    final sizes = _sizesLine();
    final line = 'min=${(_t / 60).toStringAsFixed(1)} '
        'privada=${mb(privateBytes())}MB '
        'rss=${mb(ProcessInfo.currentRss)}MB '
        'maxRss=${mb(ProcessInfo.maxRss)}MB '
        'fps=${(_frames / span).toStringAsFixed(1)} '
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

/// El reparto de la memoria privada (`ALAS_HEAPSNAP`, junto al heap de
/// Dart): cada heap de Windows (malloc del motor, Impeller, ANGLE y lo
/// que el driver ponga en heaps) con lo reservado y lo ocupado, y lo
/// privado reservado fuera de los heaps (el heap de Dart, el VirtualAlloc
/// del driver, las pilas). Solo para medir.
final class _Windows {
  _Windows._(DynamicLibrary k)
      : _heaps = k.lookupFunction<Uint32 Function(Uint32, Pointer<IntPtr>),
            int Function(int, Pointer<IntPtr>)>('GetProcessHeaps'),
        _walk = k.lookupFunction<Int32 Function(IntPtr, Pointer<Uint8>),
            int Function(int, Pointer<Uint8>)>('HeapWalk'),
        _query = k.lookupFunction<
            IntPtr Function(IntPtr, Pointer<Uint8>, IntPtr),
            int Function(int, Pointer<Uint8>, int)>('VirtualQuery'),
        _alloc = k.lookupFunction<IntPtr Function(Uint32, IntPtr),
            int Function(int, int)>('GlobalAlloc');

  static final _Windows? instance = () {
    if (!Platform.isWindows) return null;
    try {
      return _Windows._(DynamicLibrary.open('kernel32.dll'));
    } catch (_) {
      return null;
    }
  }();

  final int Function(int, Pointer<IntPtr>) _heaps;
  final int Function(int, Pointer<Uint8>) _walk;
  final int Function(int, Pointer<Uint8>, int) _query;
  final int Function(int, int) _alloc;

  List<String> report() {
    String mb(int b) => (b / (1 << 20)).toStringAsFixed(0);
    final out = <String>[];
    final ids = Pointer<IntPtr>.fromAddress(_alloc(0, 8 * 256));
    final n = math.min(_heaps(256, ids), 256);
    final entry = Pointer<Uint8>.fromAddress(_alloc(0x40 /* ZEROINIT */, 40));
    // Los segmentos de los heaps: para restarlos de lo privado.
    final segments = <(int, int)>[];
    var heapCommit = 0, heapBusy = 0;
    final rows = <(int, String)>[];
    for (var h = 0; h < n; h++) {
      final heap = ids[h];
      var commit = 0, busy = 0, blocks = 0, big = 0;
      // Sin HeapLock: con el heap bloqueado, un hilo del VM que pide
      // memoria deja al nuestro esperándolo en un safepoint. Sin bloquear,
      // lo que cambie mientras se recorre puede contarse mal.
      {
        for (var i = 0; i < 40; i++) {
          entry[i] = 0;
        }
        while (_walk(heap, entry) != 0) {
          final data = entry.cast<IntPtr>().value;
          final size = (entry + 8).cast<Uint32>().value;
          final flags = (entry + 14).cast<Uint16>().value;
          if (flags & 0x1 != 0) {
            // Región: lo reservado del segmento.
            final c = (entry + 16).cast<Uint32>().value;
            commit += c;
            segments.add((data, size));
          } else if (flags & 0x4 != 0) {
            busy += size;
            blocks++;
            // Un bloque grande va fuera de los segmentos (VirtualAlloc
            // del heap): cuenta como reservado también.
            if (size >= 1 << 19) big += size;
          }
        }
      }
      commit += big;
      heapCommit += commit;
      heapBusy += busy;
      rows.add((
        commit,
        'heap $h: reservado ${mb(commit)} MB, ocupado ${mb(busy)} MB en '
            '$blocks bloques (grandes ${mb(big)} MB)'
      ));
    }
    rows.sort((a, b) => b.$1.compareTo(a.$1));
    out.add('heaps de Windows: $n, reservado ${mb(heapCommit)} MB, ocupado '
        '${mb(heapBusy)} MB');
    out.addAll(rows.take(8).map((r) => '  ${r.$2}'));
    // Lo privado reservado, por tamaño de región.
    final mbi = Pointer<Uint8>.fromAddress(_alloc(0x40, 48));
    var addr = 0, priv = 0;
    final bySize = <String, int>{};
    while (_query(addr, mbi, 48) != 0) {
      final region = (mbi + 24).cast<IntPtr>().value;
      final state = (mbi + 32).cast<Uint32>().value;
      final type = (mbi + 40).cast<Uint32>().value;
      if (state == 0x1000 && type == 0x20000) {
        priv += region;
        final k = region >= 64 << 20
            ? '≥64MB'
            : region >= 4 << 20
                ? '4–64MB'
                : region >= 256 << 10
                    ? '256KB–4MB'
                    : '<256KB';
        bySize[k] = (bySize[k] ?? 0) + region;
      }
      final next = addr + region;
      if (region <= 0 || next <= addr) break;
      addr = next;
    }
    out.add('privado reservado (VirtualQuery): ${mb(priv)} MB; por tamaño '
        'de región: ${bySize.entries.map((e) => '${e.key} ${mb(e.value)}').join(', ')}');
    return out;
  }
}
