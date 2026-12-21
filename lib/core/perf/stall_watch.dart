import 'dart:async';
import 'dart:ffi';
import 'dart:io';
import 'dart:isolate';

/// Vigía del hilo de la UI (`rendimiento.md` §9.6.1). Un isolate aparte
/// le manda un ping cada 50 ms. Si la respuesta tarda más de 300 ms,
/// anota en [path] cuánta CPU gastó el hilo de la UI en ese rato
/// (usuario y núcleo de Windows) y cuánta todo el proceso. Si la gastó,
/// el hilo estuvo trabajando; si no, esperaba (un lock, otro hilo o el
/// disco). Solo Windows y solo para medir.
abstract final class StallWatch {
  static ReceivePort? _pings;

  static Future<void> start(String path) async {
    if (!Platform.isWindows || _pings != null) return;
    try {
      final k = DynamicLibrary.open('kernel32.dll');
      final tid = k.lookupFunction<Uint32 Function(), int Function()>(
          'GetCurrentThreadId')();
      final pings = _pings = ReceivePort();
      pings.listen((m) => (m as SendPort).send(null));
      await Isolate.spawn(_watch, (tid, pings.sendPort, path),
          debugName: 'vigía de la UI');
    } catch (_) {}
  }

  static void _watch((int, SendPort, String) a) {
    final (tid, ping, path) = a;
    final k = DynamicLibrary.open('kernel32.dll');
    final openThread = k.lookupFunction<IntPtr Function(Uint32, Int32, Uint32),
        int Function(int, int, int)>('OpenThread');
    final threadTimes = k.lookupFunction<
        Int32 Function(IntPtr, Pointer<Uint64>, Pointer<Uint64>,
            Pointer<Uint64>, Pointer<Uint64>),
        int Function(int, Pointer<Uint64>, Pointer<Uint64>, Pointer<Uint64>,
            Pointer<Uint64>)>('GetThreadTimes');
    final processTimes = k.lookupFunction<
        Int32 Function(IntPtr, Pointer<Uint64>, Pointer<Uint64>,
            Pointer<Uint64>, Pointer<Uint64>),
        int Function(int, Pointer<Uint64>, Pointer<Uint64>, Pointer<Uint64>,
            Pointer<Uint64>)>('GetProcessTimes');
    final self = k.lookupFunction<IntPtr Function(), int Function()>(
        'GetCurrentProcess')();
    final buf = Pointer<Uint64>.fromAddress(k.lookupFunction<
        IntPtr Function(Uint32, IntPtr),
        int Function(int, int)>('GlobalAlloc')(0, 32));
    final h = openThread(0x0800 /* THREAD_QUERY_LIMITED_INFORMATION */, 0, tid);
    if (h == 0) return;
    // (núcleo, usuario) en ms.
    (double, double) thread() {
      threadTimes(h, buf, buf + 1, buf + 2, buf + 3);
      return (buf[2] / 1e4, buf[3] / 1e4);
    }

    double process() {
      processTimes(self, buf, buf + 1, buf + 2, buf + 3);
      return (buf[2] + buf[3]) / 1e4;
    }

    // Todos los hilos del proceso: id → (nombre, CPU en ms). Sirve para
    // ver quién trabaja mientras la UI espera.
    final snapshot = k.lookupFunction<IntPtr Function(Uint32, Uint32),
        int Function(int, int)>('CreateToolhelp32Snapshot');
    final first = k.lookupFunction<Int32 Function(IntPtr, Pointer<Uint32>),
        int Function(int, Pointer<Uint32>)>('Thread32First');
    final next = k.lookupFunction<Int32 Function(IntPtr, Pointer<Uint32>),
        int Function(int, Pointer<Uint32>)>('Thread32Next');
    final close = k.lookupFunction<Int32 Function(IntPtr), int Function(int)>(
        'CloseHandle');
    final pid = k.lookupFunction<Uint32 Function(), int Function()>(
        'GetCurrentProcessId')();
    final describe = k.lookupFunction<
        Int32 Function(IntPtr, Pointer<Pointer<Uint16>>),
        int Function(int, Pointer<Pointer<Uint16>>)>('GetThreadDescription');
    final localFree = k.lookupFunction<IntPtr Function(IntPtr),
        int Function(int)>('LocalFree');
    final entry = Pointer<Uint32>.fromAddress(k.lookupFunction<
        IntPtr Function(Uint32, IntPtr),
        int Function(int, int)>('GlobalAlloc')(0x40, 64));
    final namePtr = Pointer<Pointer<Uint16>>.fromAddress(k.lookupFunction<
        IntPtr Function(Uint32, IntPtr),
        int Function(int, int)>('GlobalAlloc')(0x40, 16));
    // Los hilos no tienen nombre: se identifican por el módulo y el
    // desplazamiento donde arrancan (flutter_windows.dll trae el motor y
    // la VM de Dart; libGLESv2 es ANGLE; nvwgf2umx, el driver).
    final ntdll = DynamicLibrary.open('ntdll.dll');
    final queryThread = ntdll.lookupFunction<
        Int32 Function(IntPtr, Int32, Pointer<IntPtr>, Uint32, Pointer<Uint32>),
        int Function(int, int, Pointer<IntPtr>, int, Pointer<Uint32>)>(
        'NtQueryInformationThread');
    final moduleFrom = k.lookupFunction<
        Int32 Function(Uint32, IntPtr, Pointer<IntPtr>),
        int Function(int, int, Pointer<IntPtr>)>('GetModuleHandleExW');
    final moduleName = k.lookupFunction<
        Uint32 Function(IntPtr, Pointer<Uint16>, Uint32),
        int Function(int, Pointer<Uint16>, int)>('GetModuleFileNameW');
    final scratch = Pointer<IntPtr>.fromAddress(k.lookupFunction<
        IntPtr Function(Uint32, IntPtr),
        int Function(int, int)>('GlobalAlloc')(0x40, 1100));
    String origin(int th) {
      if (queryThread(th, 9, scratch, 8, nullptr) != 0) return '?';
      final start = scratch.value;
      if (moduleFrom(6, start, scratch) == 0) {
        return '0x${start.toRadixString(16)}';
      }
      final mod = scratch.value;
      final w = Pointer<Uint16>.fromAddress(scratch.address + 16);
      final n = moduleName(mod, w, 500);
      final full = String.fromCharCodes([for (var i = 0; i < n; i++) w[i]]);
      final base = full.split(RegExp(r'[\\/]')).last;
      return '$base+0x${(start - mod).toRadixString(16)}';
    }

    final handles = <int, int>{};
    final names = <int, String>{};
    Map<int, double> allThreads() {
      final r = <int, double>{};
      final snap = snapshot(4 /* TH32CS_SNAPTHREAD */, 0);
      if (snap == -1 || snap == 0) return r;
      entry[0] = 28;
      var ok = first(snap, entry);
      while (ok != 0) {
        if (entry[3] == pid) {
          final id = entry[2];
          final th = handles[id] ??= openThread(0x0840, 0, id);
          if (th != 0 && threadTimes(th, buf, buf + 1, buf + 2, buf + 3) != 0) {
            r[id] = (buf[2] + buf[3]) / 1e4;
            names[id] ??= () {
              final from = id == tid ? 'UI' : origin(th);
              if (describe(th, namePtr) < 0) return from;
              final w = namePtr.value;
              final c = <int>[];
              for (var i = 0; i < 64 && w[i] != 0; i++) {
                c.add(w[i]);
              }
              localFree(w.address);
              return c.isEmpty ? from : '${String.fromCharCodes(c)}@$from';
            }();
          }
        }
        entry[0] = 28;
        ok = next(snap, entry);
      }
      close(snap);
      return r;
    }

    String top(Map<int, double> a, Map<int, double> b) {
      final d = [
        for (final e in b.entries)
          (e.key, e.value - (a[e.key] ?? 0)),
      ]..sort((x, y) => y.$2.compareTo(x.$2));
      return d
          .take(10)
          .where((e) => e.$2 >= 1)
          .map((e) => '${names[e.$1]}#${e.$1}=${e.$2.round()}')
          .join(' ');
    }

    final out = File(path);
    Map<int, double>? mid;
    var before = <int, double>{};
    var midAt = 0;
    var lastTick = 0;
    var maxGap = 0;
    final clock = Stopwatch()..start();
    final replies = ReceivePort();
    var sentAt = -1;
    var t0 = (0.0, 0.0);
    var p0 = 0.0;
    replies.listen((_) {
      final wall = clock.elapsedMilliseconds - sentAt;
      if (wall > 300) {
        final t1 = thread();
        final p1 = process();
        final end = allThreads();
        final hilos = 'hilos en todo el parón: ${top(before, end)}'
            '${mid == null ? '' : ' || desde +${midAt - sentAt}ms: ${top(mid!, end)}'}';
        try {
          out.writeAsStringSync(
              't=${(clock.elapsedMilliseconds / 60000).toStringAsFixed(2)}min '
              'parado=${wall}ms uiNucleo=${(t1.$1 - t0.$1).round()}ms '
              'uiUsuario=${(t1.$2 - t0.$2).round()}ms '
              'procesoCpu=${(p1 - p0).round()}ms '
              '(=${((p1 - p0) / wall).toStringAsFixed(1)} núcleos) '
              'vigíaHuecoMax=${maxGap}ms | $hilos\n',
              mode: FileMode.append);
        } catch (_) {}
      }
      sentAt = -1;
      mid = null;
      maxGap = 0;
    });
    Timer.periodic(const Duration(milliseconds: 50), (_) {
      final now = clock.elapsedMilliseconds;
      if (lastTick > 0 && sentAt >= 0) {
        maxGap = now - lastTick > maxGap ? now - lastTick : maxGap;
      }
      lastTick = now;
      if (sentAt >= 0) {
        // La UI lleva 250 ms sin responder: foto de todos los hilos.
        if (mid == null && now - sentAt > 250) {
          midAt = now;
          mid = allThreads();
        }
        return;
      }
      t0 = thread();
      p0 = process();
      before = allThreads();
      sentAt = clock.elapsedMilliseconds;
      ping.send(replies.sendPort);
    });
  }
}
