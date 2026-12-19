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

    final out = File(path);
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
        try {
          out.writeAsStringSync(
              't=${(clock.elapsedMilliseconds / 60000).toStringAsFixed(2)}min '
              'parado=${wall}ms uiNucleo=${(t1.$1 - t0.$1).round()}ms '
              'uiUsuario=${(t1.$2 - t0.$2).round()}ms '
              'procesoCpu=${(p1 - p0).round()}ms '
              '(=${((p1 - p0) / wall).toStringAsFixed(1)} núcleos)\n',
              mode: FileMode.append);
        } catch (_) {}
      }
      sentAt = -1;
    });
    Timer.periodic(const Duration(milliseconds: 50), (_) {
      if (sentAt >= 0) return;
      t0 = thread();
      p0 = process();
      sentAt = clock.elapsedMilliseconds;
      ping.send(replies.sendPort);
    });
  }
}
