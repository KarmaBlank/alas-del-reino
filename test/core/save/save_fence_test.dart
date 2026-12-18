import 'dart:async';

import 'package:alas_del_reino/core/save/save_fence.dart';
import 'package:flutter_test/flutter_test.dart';

/// La barrera de guardados del cambio de mundo (`mundos.md` §8.3).
void main() {
  test('drain espera al guardado que sigue escribiendo', () async {
    final write = Completer<void>();
    var written = false;
    unawaited(SaveFence.track(write.future.then((_) => written = true)));
    expect(SaveFence.pending, 1);
    Timer(const Duration(milliseconds: 30), write.complete);
    await SaveFence.drain();
    expect(written, isTrue);
    expect(SaveFence.pending, 0);
  });

  test('un guardado que falla no traba el cambio', () async {
    unawaited(SaveFence.track(Future<void>.error('disco lleno')).catchError((_) {}));
    await SaveFence.drain();
    expect(SaveFence.pending, 0);
  });

  test('uno que no termina se espera hasta el límite', () async {
    unawaited(SaveFence.track(Completer<void>().future));
    final w = Stopwatch()..start();
    await SaveFence.drain(limit: const Duration(milliseconds: 80));
    expect(w.elapsedMilliseconds, lessThan(1000));
  });
}
