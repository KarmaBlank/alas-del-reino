import 'package:alas_del_reino/features/combat/domain/mount_log.dart';
import 'package:flutter_test/flutter_test.dart';

/// `combate.md` §9.2: el registro de la pelea montada en `--prueba`.
void main() {
  test('el clic dice a qué distancia estaba y por qué no salió', () {
    final l = MountLog.click(
      t: 3.25,
      move: 'básico',
      nearest: 4.04,
      reach: 2.4,
      inReach: 0,
      aimed: 0,
      result: 'fuera de alcance',
    );
    expect(l, contains('3.25 s'));
    expect(l, contains('4.0 u'));
    expect(l, contains('(2.4 u)'));
    expect(l, endsWith('→ fuera de alcance'));
    expect(MountLog.click(t: 0, move: 'básico', nearest: double.infinity,
        reach: 2.4, inReach: 0, aimed: 0, result: 'sin pelea'), contains('—'));
  });

  test('el golpe dice quién, cuánto y el aguante antes y después', () {
    final l = MountLog.hit(
        t: 1, from: 'Tu ave', to: 'Lobo', damage: 7.2, hpAfter: 45, maxHp: 60);
    expect(l, contains('Tu ave → Lobo'));
    expect(l, contains('daño 7.2'));
    expect(l, contains('aguante 52 → 45 de 60'));
  });
}
