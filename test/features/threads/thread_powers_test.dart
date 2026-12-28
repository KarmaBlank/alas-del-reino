import 'package:alas_del_reino/features/threads/domain/hook_prey.dart';
import 'package:vector_math/vector_math.dart';
import 'package:alas_del_reino/features/threads/domain/thread_powers.dart';
import 'package:flutter_test/flutter_test.dart';

/// Los poderes salen de los santuarios despiertos (§3).
void main() {
  test('el primero da el planeo y el segundo el gancho', () {
    expect(const ThreadPowers(0).glideLevel, isNull);
    expect(const ThreadPowers(0).hookLevel, isNull);
    expect(const ThreadPowers(1).glide, 1);
    expect(const ThreadPowers(1).hookLevel, isNull);
    expect(const ThreadPowers(2).hook, 1);
  });

  test('con 12 ya está todo: los demás son puntos de viaje', () {
    expect(ThreadPowers.needed, 12);
    expect(const ThreadPowers(12).bonusLife, 50);
    expect(const ThreadPowers(850).bonusLife, 50);
    expect(const ThreadPowers(850).hook, const ThreadPowers(12).hook);
    expect(ThreadPowers.gainOf(12), ThreadGain.life);
    expect(ThreadPowers.gainOf(13), ThreadGain.travel);
    expect(ThreadPowers.wordsOf(12).title, 'Alcanzaste tu máximo poder');
    expect(ThreadPowers.wordsOf(13).title, 'Nuevo punto de viaje rápido');
  });

  test('cada uno de los 12 da algo y nada baja', () {
    for (var n = 1; n <= ThreadPowers.needed; n++) {
      final a = ThreadPowers(n - 1), b = ThreadPowers(n);
      final more =
          (b.glide - a.glide) +
          (b.hook - a.hook) +
          (b.bonusLife > a.bonusLife ? 1 : 0);
      expect(more, 1, reason: 'santuario $n');
      if (b.glide > a.glide && a.glide > 0) {
        expect(b.glideLevel!.sink, lessThan(a.glideLevel!.sink));
      }
      if (b.hook > a.hook && a.hook > 0) {
        expect(b.hookLevel!.range, greaterThan(a.hookLevel!.range));
      }
    }
    expect(ThreadPowers.full.bonusLife, 0);
    expect(const ThreadPowers(9).bonusLife, 20);
  });

  test('a la criatura basta con que le asome una parte', () {
    final prey = HookPrey(
      spheres: [(Vector3(16, 0, 0), 0.6), (Vector3(15, 1, 0), 0.3)],
      at: Vector3.zero,
      arrive: 1,
      valid: () => true,
      mount: () {},
    );
    final dir = Vector3(1, 0, 0);
    double? hit(bool Function(Vector3, double) seen) =>
        prey.along(Vector3(0, 0.3, 0), dir, 40, seen: seen);
    expect(hit((c, r) => c.y > 0.5), closeTo(15, 1e-9));
    expect(hit((c, r) => c.y < 0.5), closeTo(16, 1e-9));
    expect(hit((c, r) => false), isNull);
  });
}
