import 'package:alas_del_reino/features/combat/domain/mount_controls.dart';
import 'package:alas_del_reino/features/combat/domain/mount_guard.dart';
import 'package:alas_del_reino/features/creatures/domain/mount_pickup.dart';
import 'package:flutter_test/flutter_test.dart';

/// `combate.md` §9.2: la pelea montada dura y se lee.
void main() {
  test('montada aguanta: hacen falta 17 golpes o más para cansarla', () {
    // Nv 1 (~36 de aguante) contra golpes de una salvaje más fuerte.
    const maxHp = 36.0;
    for (final hit in [8.0, 20.0, 40.0, 90.0]) {
      var hp = maxHp, hits = 0;
      while (hp > 0) {
        hp -= MountGuard.taken(hit, maxHp);
        hits++;
      }
      expect(hits, greaterThanOrEqualTo(17), reason: 'golpe $hit');
    }
    // Un golpe chico pega menos que entero (el jinete la cubre).
    expect(MountGuard.taken(4, maxHp), lessThan(4));
  });

  test('a ~2 s por golpe, la pelea montada pasa de 30 s', () {
    expect(2 / MountGuard.cap, greaterThan(30));
  });

  test('avisa una vez al bajar del 30 % y se rearma al reponerse', () {
    expect(MountGuard.warn(0.5, warned: false), isFalse);
    expect(MountGuard.warn(0.3, warned: false), isTrue);
    expect(MountGuard.warn(0.2, warned: true), isFalse);
    expect(MountGuard.rearmAt, greaterThan(MountGuard.warnAt));
  });

  test('F6 montado: del borde de la montura, a 6 u o más', () {
    for (final size in [0.8, 1.5, 3.0]) {
      // El borde: ~0,5 × tamaño del centro.
      expect(MountGuard.practiceGap(size) - 0.5 * size,
          greaterThanOrEqualTo(6));
    }
  });

  test('F6 en el ave: fuera de la punta del ala, a 6 u o más', () {
    for (final span in [2.0, 3.7, 6.0]) {
      expect(MountGuard.birdGap(span) - span / 2, greaterThanOrEqualTo(6));
    }
  });

  test('al bajarse la montura queda fuera de su cuerpo', () {
    for (final size in [0.8, 1.5, 3.0]) {
      expect(MountPickup.aside(size), greaterThan(0.5 * size + 0.5));
    }
  });

  test('cada tecla montado sale una vez, con el nombre entero', () {
    final s = MountControls.slots(
      basic: 'Mordisco',
      second: 'Rayo de luna creciente',
      charged: 'Rayo de luna llena',
    );
    final keys = [for (final x in s) x.key];
    expect(keys.toSet().length, keys.length);
    expect(keys.where((k) => k == 'Q').length, 1);
    expect(s.firstWhere((x) => x.key == 'Q').label, 'Rayo de luna llena');
  });
}
