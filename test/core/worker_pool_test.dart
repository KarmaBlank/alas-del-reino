import 'dart:isolate';

import 'package:alas_del_reino/core/workers/worker_pool.dart';
import 'package:flutter_test/flutter_test.dart';

int _square(int x) => x * x;

List<double> _range(int n) => [for (var i = 0; i < n; i++) i.toDouble()];

int _fail(int _) => throw StateError('falla a propósito');

Future<int> _later(int x) async {
  await Future<void>.delayed(const Duration(milliseconds: 5));
  return x + 1;
}

// Fuera de main: el cierre no debe capturar el pool.
List<int> Function(int) _scaler(List<int> base) =>
    (k) => [for (final b in base) b * k];

void main() {
  final pool = WorkerPool(2, 'prueba');

  test('corre el trabajo en otro isolate y devuelve el resultado', () async {
    expect(await pool.run(_square, 12), 144);
    expect(await pool.run(_range, 4), [0.0, 1.0, 2.0, 3.0]);
    expect(await pool.run(_later, 1), 2);
  });

  test('muchos trabajos a la vez no se mezclan', () async {
    final r = await Future.wait([for (var i = 0; i < 50; i++) pool.run(_square, i)]);
    expect(r, [for (var i = 0; i < 50; i++) i * i]);
  });

  test('un cierre que solo captura datos también viaja', () async {
    expect(await pool.run(_scaler([1, 2, 3]), 10), [10, 20, 30]);
  });

  test('cada isolate hace un trabajo a la vez y la cola se vacía', () async {
    final f = [for (var i = 0; i < 6; i++) pool.run(_later, i)];
    expect(pool.queued, greaterThan(0));
    expect(await Future.wait(f), [1, 2, 3, 4, 5, 6]);
    expect(pool.queued, 0);
  });

  test('lo urgente pasa delante de los que esperan', () async {
    final done = <String>[];
    final f = [
      for (var i = 0; i < 12; i++)
        pool.run(_later, i).then((_) => done.add('$i')),
      pool.run(_later, 99, first: true).then((_) => done.add('urgente')),
    ];
    await Future.wait(f);
    expect(done.indexOf('urgente'), lessThan(6));
  });

  test('lo que no se puede mandar falla sin trabar el pool', () async {
    final port = ReceivePort();
    await expectLater(pool.run((int x) => port.hashCode + x, 1), throwsA(anything));
    port.close();
    expect(await pool.run(_square, 4), 16);
  });

  test('el pool de trozos se adapta a los núcleos', () {
    expect({
      for (final c in [2, 4, 6, 8, 10, 12, 16, 32]) c: WorkerPool.sharedSizeFor(c),
    }, {2: 1, 4: 1, 6: 2, 8: 2, 10: 2, 12: 4, 16: 4, 32: 4});
  });

  test('un error vuelve como error y el pool sigue andando', () async {
    await expectLater(pool.run(_fail, 0), throwsA(contains('falla a propósito')));
    expect(await pool.run(_square, 3), 9);
  });
}
