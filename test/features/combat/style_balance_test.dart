import 'package:alas_del_reino/features/combat/domain/style_balance.dart';
import 'package:flutter_test/flutter_test.dart';

void main() {
  test('ningún estilo pasa de ±15 % del daño por segundo medio (§17.8)', () {
    final dps = {for (final s in FightStyle.values) s: StyleBalance.dps(s)};
    final mean = dps.values.reduce((a, b) => a + b) / dps.length;
    // ignore: avoid_print
    print({for (final e in dps.entries) e.key.name: e.value.toStringAsFixed(2)}
      ..['media'] = mean.toStringAsFixed(2));
    for (final e in dps.entries) {
      expect((e.value - mean).abs() / mean, lessThanOrEqualTo(0.15),
          reason: '${e.key.name}: ${e.value.toStringAsFixed(2)} vs media ${mean.toStringAsFixed(2)}');
    }
  });
}
