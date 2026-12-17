import 'package:alas_del_reino/core/gpu/buffer_pool.dart';
import 'package:flutter_test/flutter_test.dart';

/// El pool de buffers de GPU (`rendimiento.md` §7.2), sin GPU: el buffer
/// es un objeto con su tamaño.
void main() {
  BufferPool<List<int>> poolOf({int maxFree = 1 << 30}) => BufferPool(
      (bytes) => [bytes],
      minBytes: 1024,
      holdFrames: 4,
      maxFreeBytes: maxFree);

  test('capacidades por clases: ≥ lo pedido, ≤ 12,5 % de más', () {
    final p = poolOf();
    expect(p.capacityFor(1), 1024);
    expect(p.capacityFor(1024), 1024);
    for (final b in [1025, 3000, 300000, 6100000, 8388608]) {
      final c = p.capacityFor(b);
      expect(c, greaterThanOrEqualTo(b));
      expect(c, lessThanOrEqualTo(b * 1.125 + 1024));
    }
  });

  test('lo soltado no se vuelve a dar antes de 4 cuadros', () {
    final p = poolOf();
    final (a, cap) = p.acquire(1500);
    p.release(a, cap);
    for (var f = 0; f < 3; f++) {
      p.endFrame();
      final (b, c2) = p.acquire(1500);
      expect(identical(a, b), isFalse, reason: 'cuadro $f: la GPU lo lee');
      p.release(b, c2);
    }
    p.endFrame();
    final (c, _) = p.acquire(1500);
    expect(identical(a, c), isTrue);
  });

  test('rehacer la misma malla 1000 veces no crea más de 5 buffers', () {
    final p = poolOf();
    (List<int>, int)? live;
    for (var k = 0; k < 1000; k++) {
      final next = p.acquire(40000 + (k % 7) * 100);
      if (live != null) p.release(live.$1, live.$2);
      live = next;
      p.endFrame();
    }
    // ignore: avoid_print
    print('1000 rehechas: ${p.created} creados, ${p.reused} reusados');
    expect(p.created, lessThanOrEqualTo(5));
    expect(p.liveBytes, p.capacityFor(40600));
  });

  test('lo libre tiene tope: lo que sobra se deja al GC', () {
    final p = poolOf(maxFree: 4096);
    final bufs = [for (var k = 0; k < 4; k++) p.acquire(2000)];
    for (final b in bufs) {
      p.release(b.$1, b.$2);
    }
    for (var f = 0; f < 4; f++) {
      p.endFrame();
    }
    expect(p.freeBytes, 4096);
    expect(p.dropped, 2);
    expect(p.liveBytes, 0);
    expect(p.heldBytes, 0);
  });
}
