import 'dart:io';

import 'photo_hold.dart';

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

  /// Los proyectiles miran al suelo cercano (los ojos van a 0,44 u): caen
  /// a ~3–4 u y el impacto se ve grande (§18.32; antes, mirando casi al
  /// horizonte, caían lejos, contra la roca).
  static const List<SpellPhotoShot> shots = [
    (spell: Spells.fuego, pitch: 0.22, third: false),
    (spell: Spells.hielo, pitch: 0.22, third: false),
    (spell: Spells.agua, pitch: 0.22, third: false),
    (spell: Spells.rayo, pitch: 0.22, third: false),
    (spell: Spells.tierra, pitch: 0.15, third: false),
    (spell: Spells.curar, pitch: 0.6, third: false),
    // En 1.ª persona el empujón se llevaba la cámara lejos de la onda.
    (spell: Spells.impulso, pitch: 0.35, third: true),
    (spell: Spells.fuego, pitch: 0.05, third: true),
    (spell: Spells.soplo, pitch: 0.05, third: false),
  ];

  /// Tiempos de cada hechizo (s desde que empieza; el guion se detiene
  /// en la pausa de cada captura, [PhotoHold]): se elige y se acomoda la
  /// cámara; se aprieta; la foto de la carga; se suelta; la del disparo;
  /// la del impacto (a [impactDelay] s de que pega, o a [impactShot] si
  /// no pegó); y el siguiente.
  static const press = 1.2, chargeShot = 2.1, release = 2.3,
      castShot = 2.34, impactShot = 3.6, length = 4.2;

  /// Cuánto después de pegar se saca el impacto (s): el anillo y la
  /// cúpula ya se abrieron.
  static const impactDelay = 0.2;

  /// Las capturas de un hechizo: nombre y a los cuántos s.
  static List<(String, double)> captures(SpellPhotoShot s) {
    final id = s.third ? '${s.spell}_3p' : s.spell;
    return [
      ('${id}_carga', chargeShot),
      ('${id}_disparo', castShot),
      // El soplo no pega: se mira a medio camino.
      ('${id}_impacto', s.spell == Spells.soplo ? 2.7 : impactShot),
    ];
  }

  /// Cuándo pegó el hechizo de ahora (s del paso; null: todavía no).
  /// La toma de ahora (null antes de empezar o al terminar).
  static SpellPhotoShot? get current =>
      on && !_done && _i >= 0 && _i < shots.length ? shots[_i] : null;

  static double? _hitAt;

  /// El hechizo del guion pegó (lo avisa el combate en el impacto).
  static void impact() {
    if (!on || _i < 0 || _hitAt != null || _shotT < release) return;
    _hitAt = _shotT;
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
      _hitAt = null;
      start(shots[i]);
    }
    _shotT = _t - warmUp - i * length;
    attack = _shotT >= press && _shotT < release;
    final caps = captures(shots[i]);
    final hit = _hitAt;
    for (var k = 0; k < caps.length; k++) {
      final due = k == 2 && hit != null && _written == 1
          ? hit + impactDelay
          : caps[k].$2;
      if (k > _written && _shotT >= due) {
        _written = k;
        _write(caps[k].$1);
      }
    }
  }

  static void _write(String s) {
    if (s != 'fin') PhotoHold.start();
    try {
      File('$dir${Platform.pathSeparator}estado.txt').writeAsStringSync(s);
    } catch (_) {}
  }
}
