import 'dart:async';
import 'dart:collection';
import 'dart:io';
import 'dart:isolate';
import 'dart:math' as math;

/// Isolates trabajadores que viven toda la partida (`rendimiento.md`
/// §9.6.2).
///
/// Por qué existe: crear un isolate (`compute`, `Isolate.run`) mientras
/// la UI asigna memoria la frena ~80–110 ms en Windows, porque la VM
/// detiene a todo el grupo de isolates para armar el nuevo. Pedir una
/// tanda de trozos al saltar a otra zona creaba decenas a la vez y
/// congelaba el juego hasta 1,5 s. Mandarle el trabajo a un isolate que
/// ya existe no frena a nadie.
///
/// Uso: `WorkerPool.shared.run(fn, arg)`, igual que `compute(fn, arg)`.
/// [fn] y [arg] deben poder mandarse por un `SendPort` (una función de
/// nivel superior, o un cierre que solo capture datos), igual que con
/// `Isolate.run`. El resultado se copia al volver.
///
/// Cada isolate hace un trabajo a la vez; los demás esperan en una cola
/// del pool, por orden de llegada. Lo lento va a [heavy] para que no
/// demore la carga de los trozos cercanos, que van a [shared].
final class WorkerPool {
  WorkerPool(this.size, this.name) : assert(size > 0);

  /// Trozos del mundo alrededor del jugador (recursos, nenúfares,
  /// parches del terreno): trabajos cortos y urgentes. Tamaño según
  /// [sharedSizeFor].
  static final shared =
      WorkerPool(sharedSizeFor(Platform.numberOfProcessors), 'trozos');

  /// 4 isolates con 12 núcleos o más; si no, un cuarto de los núcleos,
  /// entre 2 y 3. Nunca más que núcleos − 4 (la UI, el raster y los
  /// workers propios de cada sistema), y al menos 1.
  static int sharedSizeFor(int cores) {
    final want = cores >= 12 ? 4 : math.max(2, math.min(3, cores ~/ 4));
    return math.max(1, math.min(want, cores - 4));
  }

  /// Trabajos lentos que pueden esperar (mallas de aldeas, hitos,
  /// criaturas, el mar): no le quitan lugar a [shared].
  static final heavy =
      WorkerPool(Platform.numberOfProcessors >= 8 ? 2 : 1, 'lento');

  final int size;
  final String name;
  final _workers = <_Worker>[];
  final _queue = Queue<_Pending>();
  Future<void>? _starting;

  /// Espera más larga de un trabajo en la cola, en ms, y cuántos
  /// esperaron más de 250 ms (la prueba de rendimiento los anota).
  int get maxWaitMs => _maxWait;
  int get waitsOver250 => _over250;

  int _maxWait = 0;
  int _over250 = 0;

  /// Trabajos en cola, sin contar los que corren.
  int get queued => _queue.length;

  /// Crea los isolates ya (p. ej. en la pantalla de carga), para que no
  /// se creen en pleno juego. Si no se llama, se crean con el primer
  /// trabajo.
  Future<void> start() => _starting ??= _spawnAll();

  Future<void> _spawnAll() async {
    for (var i = 0; i < size; i++) {
      _workers.add(await _Worker.spawn('$name $i'));
    }
    _pump();
  }

  /// Corre `fn(arg)` en un isolate del pool. [first]: pasa delante de los
  /// que esperan (el suelo que se pisa, tras un salto lejos).
  Future<R> run<Q, R>(FutureOr<R> Function(Q) fn, Q arg, {bool first = false}) {
    final p = _Pending(_Job<Q, R>(fn, arg));
    first ? _queue.addFirst(p) : _queue.add(p);
    unawaited(start());
    _pump();
    return p.done.future.then((v) => v as R);
  }

  void _pump() {
    for (final w in _workers) {
      if (_queue.isEmpty) return;
      if (w.busy) continue;
      final p = _queue.removeFirst();
      final wait = p.since.elapsedMilliseconds;
      if (wait > _maxWait) _maxWait = wait;
      if (wait > 250) _over250++;
      w.run(p.job).then(p.done.complete, onError: p.done.completeError)
          .whenComplete(_pump);
    }
  }
}

final class _Pending {
  _Pending(this.job);
  final _Job job;
  final done = Completer<Object?>();
  final since = Stopwatch()..start();
}

final class _Worker {
  _Worker._(this._out);

  final SendPort _out;
  Completer<Object?>? _current;

  bool get busy => _current != null;

  static Future<_Worker> spawn(String name) async {
    final replies = ReceivePort();
    final first = Completer<SendPort>();
    late final _Worker w;
    replies.listen((m) {
      if (m is SendPort) {
        first.complete(m);
        return;
      }
      final (ok, value) = m as (bool, Object?);
      final c = w._current;
      w._current = null;
      if (c == null) return;
      if (ok) {
        c.complete(value);
      } else {
        final (error, stack) = value as (String, String);
        c.completeError(error, StackTrace.fromString(stack));
      }
    });
    await Isolate.spawn(_main, replies.sendPort, debugName: name);
    w = _Worker._(await first.future);
    return w;
  }

  Future<Object?> run(_Job job) {
    final c = _current = Completer<Object?>();
    try {
      _out.send(job);
    } catch (e, s) {
      // No se puede mandar (p. ej. el cierre captura algo que no viaja):
      // falla ese trabajo y el isolate queda libre.
      _current = null;
      return Future.error(e, s);
    }
    return c.future;
  }

  static void _main(SendPort reply) {
    final inbox = ReceivePort();
    reply.send(inbox.sendPort);
    inbox.listen((m) async {
      try {
        reply.send((true, await (m as _Job).call()));
      } catch (e, s) {
        reply.send((false, ('$e', '$s')));
      }
    });
  }
}

/// Trabajo con sus tipos, para llamar a [fn] sin perderlos en el otro
/// isolate.
final class _Job<Q, R> {
  _Job(this.fn, this.arg);
  final FutureOr<R> Function(Q) fn;
  final Q arg;
  FutureOr<R> call() => fn(arg);
}
