import 'dart:io';

/// Qué hace la cámara en un paso de [ArrowPhoto].
enum PhotoLook { level, up, down }

/// Qué se hace al empezar un paso.
enum PhotoAct { none, shoot, shootUp, ignite, shootFire, shootGround }

/// Un paso: nombre de la captura, cámara, qué se hace al empezar, a los
/// cuántos s se captura y cuánto dura.
typedef ArrowPhotoStep = (String, PhotoLook, PhotoAct, double, double);

/// `--foto-flecha <carpeta>` (`combate.md` §18.30, `fuego.md`): el guion
/// de la flecha con física y el fuego. Como `--foto-arco`, escribe el
/// nombre de cada captura en `estado.txt` y un script saca la pantalla.
abstract final class ArrowPhoto {
  static String? dir;
  static bool get on => dir != null;

  /// Espera a que cargue el mundo (s).
  static const warmUp = 14.0;

  static final List<ArrowPhotoStep> steps = [
    ('inicio', PhotoLook.level, PhotoAct.none, 1.6, 3),
    // La flecha recién salida, de frente: se ve la flecha, no una raya.
    ('tiro_frente', PhotoLook.level, PhotoAct.shoot, 0.12, 3),
    // Hacia arriba: sube…
    ('tiro_arriba', PhotoLook.up, PhotoAct.shootUp, 0.6, 2),
    // …y vuelve a caer cerca (la cámara sigue mirando arriba).
    ('tiro_arriba_cae', PhotoLook.up, PhotoAct.none, 8.5, 10),
    // Mirando al suelo: una flecha cae en la tierra y queda tirada.
    ('flecha_tirada', PhotoLook.down, PhotoAct.shootGround, 1.6, 3),
    // Se prende el pasto de delante.
    ('fuego_prende', PhotoLook.down, PhotoAct.ignite, 1.2, 2),
    ('fuego_crece', PhotoLook.down, PhotoAct.none, 3, 4),
    // Una flecha encendida que cae y prende más allá.
    ('flecha_fuego', PhotoLook.down, PhotoAct.shootFire, 0.15, 3),
    ('fuego_lejos', PhotoLook.down, PhotoAct.none, 3, 4),
    // Lo quemado que queda.
    ('quemado', PhotoLook.down, PhotoAct.none, 12, 14),
  ];

  static double _t = 0, _stepT = 0;
  static int _i = -1;
  static bool _shot = false;

  /// El nombre de la captura de ahora (null fuera del guion).
  static String? get current => _i >= 0 && _i < steps.length ? steps[_i].$1 : null;

  /// Avanza. [look] mueve la cámara; [act] hace lo del paso (una vez).
  static void tick(
    double dt, {
    required void Function(PhotoLook look) look,
    required void Function(PhotoAct act) act,
    required void Function() ready,
  }) {
    if (!on) return;
    _t += dt;
    if (_t < warmUp) return;
    if (_i < 0) {
      ready();
      _next();
    }
    if (_i >= steps.length) return;
    final (name, cam, what, shotAt, length) = steps[_i];
    look(cam);
    _stepT += dt;
    // Lo del paso, cuando la cámara ya llegó.
    if (!_shot && _stepT >= 0.4) {
      _shot = true;
      act(what);
    }
    if (_shot && _stepT - 0.4 >= shotAt && _written != _i) {
      _written = _i;
      _write(name);
    }
    if (_stepT >= length + 0.4) _next();
  }

  static int _written = -1;

  static void _next() {
    _i++;
    _stepT = 0;
    _shot = false;
    if (_i >= steps.length) {
      _write('fin');
      Future<void>.delayed(const Duration(seconds: 2), () => exit(0));
    }
  }

  static void _write(String s) {
    try {
      File('$dir${Platform.pathSeparator}estado.txt').writeAsStringSync(s);
    } catch (_) {}
  }
}
