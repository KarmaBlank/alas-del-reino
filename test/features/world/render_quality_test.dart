import 'package:alas_del_reino/features/world/domain/render_quality.dart';
import 'package:flutter_test/flutter_test.dart';

void main() {
  /// [seconds] de muestras de medio segundo a [fps].
  bool run(AutoQuality q, double fps, double seconds, {bool loading = false}) {
    var changed = false;
    for (var t = 0.0; t < seconds; t += 0.5) {
      changed = q.sample(fps, 0.5, loading: loading) || changed;
    }
    return changed;
  }

  test('al abrir y mientras carga no cambia nada', () {
    final q = AutoQuality();
    expect(run(q, 10, 5.5), isFalse);
    expect(run(q, 10, 20, loading: true), isFalse);
    expect(q.scale, 1.0);
  });

  /// Una PC: los ms de procesador y los de tarjeta a resolución nativa
  /// (25 % fijo, `rendimiento.md` §5). La escala más baja que tocó.
  double play(AutoQuality q, double cpu, double gpu, double seconds) {
    var least = q.scale;
    for (var t = 0.0; t < seconds; t += 0.5) {
      final s = q.scale;
      final ms = [cpu, gpu * (0.75 * s * s + 0.25), 16.67]
          .reduce((a, b) => a > b ? a : b);
      q.sample(1000 / ms, 0.5);
      if (q.scale < least) least = q.scale;
    }
    return least;
  }

  test('si el límite es la tarjeta, baja escalón por escalón', () {
    final q = AutoQuality();
    run(q, 60, 6);
    play(q, 8, 70, 60);
    expect(q.scale, QualityLevels.scales.last);
  });

  test('si el límite es el procesador, no se queda borroso', () {
    final q = AutoQuality();
    run(q, 60, 6);
    // 45 FPS en el bosque, con la tarjeta de sobra.
    expect(play(q, 22, 6, 120), 0.85, reason: 'nunca más de un escalón');
    var blurry = 0.0;
    for (var t = 0.0; t < 300; t += 0.5) {
      q.sample(45, 0.5);
      if (q.scale < 1) blurry += 0.5;
    }
    expect(blurry / 300, lessThan(0.06));
  });

  test('un bajón corto no cambia la calidad', () {
    final q = AutoQuality();
    run(q, 60, 8);
    run(q, 30, 1);
    run(q, 60, 2);
    expect(q.scale, 1.0);
  });

  test('si sobra, sube; si al subir cae, no vuelve a probar en un rato', () {
    final q = AutoQuality();
    run(q, 60, 6);
    run(q, 40, 2); // baja a 0.85
    expect(q.level, 1);
    run(q, 60, 15); // sobra: sube a 1.0
    expect(q.level, 0);
    run(q, 40, 2); // no aguantó: baja otra vez
    expect(q.level, 1);
    run(q, 60, 60); // y se queda ahí
    expect(q.level, 1);
  });

  test('modos fijos y pasos de las nubes', () {
    expect(QualityLevels.scaleFor(QualityMode.low), 0.5);
    expect(QualityLevels.cloudStepFor(1.0), 1.0);
    expect(QualityLevels.cloudStepFor(0.5), 2.0);
    expect(QualityMode.parse('medium'), QualityMode.medium);
    expect(QualityMode.parse(null), QualityMode.auto);
  });
}
