import 'dart:io';

import '../domain/spells.dart';

/// Un hechizo del guion: cuál, a qué altura mira la cámara (rad; + hacia
/// abajo) y si va en 3.ª persona.
typedef SpellPhotoShot = ({String spell, double pitch, bool third});

/// `--foto-hechizos <carpeta>` (`combate.md` §18.31): cada hechizo en sus
/// tres momentos (carga, disparo e impacto). Como `--foto-flecha`,
/// escribe el nombre de cada captura en `estado.txt` y un script saca la
/// pantalla.
abstract final class SpellPhoto {
  static String? dir;
  static bool get on => dir != null;

  /// Espera a que cargue el mundo (s).
  static const warmUp = 14.0;

  /// Los proyectiles miran apenas al suelo (el viajero mide 0,2 u): caen
  /// a unos metros y se ve el impacto.
  static const List<SpellPhotoShot> shots = [
    (spell: Spells.fuego, pitch: 0.05, third: false),
    (spell: Spells.hielo, pitch: 0.05, third: false),
    (spell: Spells.agua, pitch: 0.05, third: false),
    (spell: Spells.rayo, pitch: 0.04, third: false),
    (spell: Spells.tierra, pitch: 0.15, third: false),
    (spell: Spells.curar, pitch: 0.6, third: false),
    (spell: Spells.impulso, pitch: 0.6, third: false),
    (spell: Spells.fuego, pitch: 0.05, third: true),
  ];

  /// Tiempos de cada hechizo (s desde que empieza): se elige y se
  /// acomoda la cámara; se aprieta; la foto de la carga; se suelta; la
  /// del disparo; la del impacto; y el siguiente.
  static const press = 1.2, chargeShot = 2.1, release = 2.3,
      castShot = 2.34, impactShot = 2.5, length = 4.2;

  /// Las capturas de un hechizo: nombre y a los cuántos s.
  static List<(String, double)> captures(SpellPhotoShot s) {
    final id = s.third ? '${s.spell}_3p' : s.spell;
    return [
      ('${id}_carga', chargeShot),
      ('${id}_disparo', castShot),
      ('${id}_impacto', impactShot),
    ];
  }

  static double _t = 0;
  static int _i = -1, _written = -1;
  static double _shotT = 0;
  static bool _done = false;

  /// Si el guion aprieta el botón ahora (null fuera del guion).
  static bool? attack;

  /// Avanza. [start] prepara el hechizo [s] (elegirlo, maná lleno, la
  /// cámara); se llama una vez por hechizo.
  static void tick(double dt,
      {required void Function(SpellPhotoShot s) start}) {
    if (!on || _done) return;
    _t += dt;
    if (_t < warmUp) return;
    final i = ((_t - warmUp) / length).floor();
    if (i >= shots.length) {
      _done = true;
      attack = null;
      _write('fin');
      Future<void>.delayed(const Duration(seconds: 2), () => exit(0));
      return;
    }
    if (i != _i) {
      _i = i;
      _written = -1;
      start(shots[i]);
    }
    _shotT = _t - warmUp - i * length;
    attack = _shotT >= press && _shotT < release;
    final caps = captures(shots[i]);
    for (var k = 0; k < caps.length; k++) {
      if (k > _written && _shotT >= caps[k].$2) {
        _written = k;
        _write(caps[k].$1);
      }
    }
  }

  static void _write(String s) {
    try {
      File('$dir${Platform.pathSeparator}estado.txt').writeAsStringSync(s);
    } catch (_) {}
  }
}
