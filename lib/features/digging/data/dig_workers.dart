import 'dart:async';
import 'dart:isolate';

/// Hilos fijos para los trabajos del picado y las cuevas (`cuevas_v3.md`
/// §6.1): mallar secciones, la ocupación, las cuevas y las redes v3.
///
/// Antes cada trabajo abría un isolate nuevo con `compute`, que volvía a
/// armar desde cero el suelo natural ([DigBase]) y, con v3, las redes de
/// cuevas de las regiones que pisaba (20–60 ms cada una): una sección
/// costaba 40–240 ms y, volando bajo tierra a 25 u/s, el mallado no
/// alcanzaba. Aquí cada hilo vive todo el juego y guarda lo que arma
/// (los cachés por isolate de `caveFieldOf`, [DigBase.shared], las
/// redes), así que solo el primer trabajo de cada región paga.
///
/// La función y su argumento viajan al hilo como con `compute` (mismo
/// grupo de isolates: las funciones de nivel superior se pueden mandar).
class DigWorkers {
  DigWorkers._();

  static final DigWorkers instance = DigWorkers._();

  /// Cuántos hilos: dos, como los trabajos a la vez de antes.
  static const count = 2;

  final List<SendPort?> _ports = List.filled(count, null);
  final List<List<_Job>> _queued = List.generate(count, (_) => []);
  final List<int> _busy = List.filled(count, 0);
  final Map<int, (Completer<Object?>, int)> _waiting = {};
  ReceivePort? _replies;
  int _next = 0;

  /// Corre `fn(arg)` en el hilo menos ocupado. Los hilos arrancan con el
  /// primer pedido; hasta tener su puerto, los pedidos esperan en cola.
  Future<R> run<A, R>(R Function(A) fn, A arg) {
    _start();
    var best = 0;
    for (var i = 1; i < count; i++) {
      if (_busy[i] < _busy[best]) best = i;
    }
    final id = _next++;
    final done = Completer<Object?>();
    _waiting[id] = (done, best);
    _busy[best]++;
    final job = _Job(id, _wrap(fn), arg);
    final port = _ports[best];
    if (port == null) {
      _queued[best].add(job);
    } else {
      port.send(job);
    }
    return done.future.then((r) => r as R);
  }

  /// Fuera de [run] para que el cierre no arrastre nada más (lo que no se
  /// puede mandar a otro isolate, como un [ReceivePort]).
  static Object? Function(Object?) _wrap<A, R>(R Function(A) fn) =>
      (Object? a) => fn(a as A);

  void _start() {
    if (_replies != null) return;
    final rx = _replies = ReceivePort();
    rx.listen((m) {
      if (m case (int i, SendPort p)) {
        _ports[i] = p;
        for (final j in _queued[i]) {
          p.send(j);
        }
        _queued[i].clear();
        return;
      }
      final (id, ok, value) = m as (int, bool, Object?);
      final w = _waiting.remove(id);
      if (w == null) return;
      _busy[w.$2]--;
      if (ok) {
        w.$1.complete(value);
      } else {
        w.$1.completeError(value ?? 'error en un hilo del picado');
      }
    });
    for (var i = 0; i < count; i++) {
      Isolate.spawn(_main, (i, rx.sendPort), debugName: 'picado $i');
    }
  }

  static void _main((int, SendPort) args) {
    final (i, reply) = args;
    final inbox = ReceivePort();
    reply.send((i, inbox.sendPort));
    inbox.listen((m) {
      final job = m as _Job;
      try {
        reply.send((job.id, true, job.fn(job.arg)));
      } catch (e, s) {
        reply.send((job.id, false, '$e\n$s'));
      }
    });
  }
}

class _Job {
  _Job(this.id, this.fn, this.arg);
  final int id;
  final Object? Function(Object?) fn;
  final Object? arg;
}
