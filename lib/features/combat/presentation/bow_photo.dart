import 'dart:io';

import '../domain/combat_items.dart';
import '../domain/weapon_pose.dart';

/// `--foto-arco <carpeta>` (herramienta de desarrollo, `combate.md`
/// §18.18): con `--prueba`, pone el arco en la mano y pasa solo por sus
/// poses (reposo, encajando la flecha, a medias, a tope, recién suelto) en 1.ª y 3.ª persona,
/// 3 s cada una, y escribe el nombre de cada una en `estado.txt` de la
/// carpeta; un script de afuera saca la captura al cambiar. Al final
/// escribe «fin» y cierra el juego. No toca el guardado (`--prueba`).
abstract final class BowPhoto {
  /// La carpeta de `estado.txt` (null: apagado).
  static String? dir;

  static bool get on => dir != null;

  /// Las poses, en orden: nombre, tensión, tirón de soltar y si va en
  /// 3.ª persona. La primera, sin arco: el inicio mirando al claro.
  static const steps = [
    ('inicio', -1.0, 0.0, false),
    ('reposo', 0.0, 0.0, false),
    ('encaja', 0.12, 0.0, false),
    ('medio', 0.5, 0.0, false),
    ('tenso', 1.0, 0.0, false),
    ('suelta', 0.0, 0.85, false),
    ('vuelve', 0.0, 0.15, false),
    ('reposo_3p', 0.0, 0.0, true),
    ('tenso_3p', 1.0, 0.0, true),
  ];

  /// Espera a que cargue el mundo antes de empezar (s).
  static const warmUp = 14.0, hold = 3.0;

  static double _t = 0;
  static int _shown = -2;

  /// La pose del arco que manda (null: la del juego).
  static WeaponPose? pose;

  /// Avanza el guion. [equip] pone el arco en la mano; [thirdPerson]
  /// cambia la cámara. Devuelve si hay que dibujar sin arco (el inicio).
  static void tick(
    double dt, {
    required void Function(String itemId) equip,
    required void Function(bool third) thirdPerson,
  }) {
    if (!on) return;
    _t += dt;
    if (_t < warmUp) return;
    final i = ((_t - warmUp) / hold).floor();
    if (i >= steps.length) {
      if (_shown != steps.length) {
        _shown = steps.length;
        _write('fin');
        Future<void>.delayed(const Duration(seconds: 2), () => exit(0));
      }
      return;
    }
    final (name, draw, release, third) = steps[i];
    if (draw >= 0) {
      pose = WeaponPose.bow(draw, release: release);
    } else {
      pose = null;
    }
    if (i != _shown) {
      _shown = i;
      if (draw >= 0) equip(CombatItems.arco);
      thirdPerson(third);
      // La captura se saca a la mitad del paso (el cambio de cámara y
      // el fundido ya terminaron).
      Future<void>.delayed(const Duration(milliseconds: 1600), () {
        _write(name);
      });
    }
  }

  static void _write(String s) {
    try {
      File('$dir${Platform.pathSeparator}estado.txt').writeAsStringSync(s);
    } catch (_) {}
  }
}
