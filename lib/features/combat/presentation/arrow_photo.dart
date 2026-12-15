import 'dart:io';

import 'photo_hold.dart';

/// Qué se hace al empezar un paso.
enum PhotoAct {
  none,

  /// Prende el árbol de la toma (`fuego.md` §5.1).
  igniteTree,

  /// Una flecha floja que cruza la vista de perfil, a 1,3 u.
  crossing,

  /// Lo mismo, encendida.
  crossingFire,
  shootUp,

  /// Al suelo, a 2 u delante.
  shootGround,

  /// Prende el pasto a 3 u delante.
  ignite,

  /// Una flecha encendida al suelo, a 5,5 u delante.
  shootFire,

  /// Lleva al viajero a 2,5 u del árbol más cercano y lo mira.
  goTree,

  /// Una flecha al tronco del árbol.
  shootTree,

  /// Lleva al viajero a un lugar cercano con poco pasto.
  goLowGrass,

  /// `ALAS_ALCANCE=1` (`combate.md` §5): mantiene el clic izquierdo de
  /// verdad hasta 0,2 / 0,6 / 1 de tensión y suelta.
  draw02,
  draw06,
  draw10,

  /// `--foto-flecha-tiers` (`combate.md` §5.0.2–5.0.3): tres flechas al
  /// tronco desde tres ángulos (izquierda, arriba, derecha).
  shootTree3,

  /// Rodea el árbol 80° (para ver las clavadas de costado).
  circleTree,

  /// Una salva por tier (rústico a la izquierda, compuesto a la
  /// derecha), horizontal, con tensión 0,2 / 0,4 / 0,6.
  tierVolley,
}

/// Un paso (`combate.md` §18.32): nombre de la captura, en 3.ª persona o
/// no, cuánto mira hacia abajo (rad, − arriba; el árbol, si lo hay, lo
/// mira derecho), qué se hace al empezar, a los cuántos s se captura y
/// cuánto dura. [close]: en 3.ª persona, lo más cerca posible.
typedef ArrowPhotoStep = ({
  String name,
  bool third,
  bool close,
  double pitch,
  PhotoAct act,
  double shotAt,
  double length,
});

ArrowPhotoStep _step(String name, double pitch, PhotoAct act, double shotAt,
        double length, {bool third = false, bool close = false}) =>
    (
      name: name,
      third: third || close,
      close: close,
      pitch: pitch,
      act: act,
      shotAt: shotAt,
      length: length,
    );

/// `--foto-flecha <carpeta>` (`combate.md` §18.30, §18.32, `fuego.md`): el
/// guion de la flecha con física y el fuego. Como `--foto-arco`, escribe
/// el nombre de cada captura en `estado.txt` y un script saca la pantalla.
///
/// Cada toma encuadra lo suyo: la flecha cruza de perfil cerca, el fuego
/// se ve desde atrás y arriba (3.ª persona, a ~3 u) y la flecha clavada,
/// de cerca en un árbol. Al escribir cada captura empieza la pausa de
/// las fotos ([PhotoHold]).
abstract final class ArrowPhoto {
  static String? dir;
  static bool get on => dir != null;

  /// Espera a que cargue el mundo (s).
  static const warmUp = 14.0;

  /// Con `ALAS_ALCANCE=1`, solo el alcance del arco (`combate.md` §5):
  /// tres tiros horizontales por el camino real del clic, y `notas.txt`
  /// anota la tensión de cada uno y a cuánto cayó.
  static final bool range = Platform.environment['ALAS_ALCANCE'] == '1';
  static final List<ArrowPhotoStep> steps =
      tiers ? _tiers : (range ? _range : _all);

  /// `--foto-flecha-tiers`: las flechas clavadas desde 3 ángulos y la
  /// trayectoria de 2 tiers de arco (dueño, 2026-12-15).
  static bool tiers = false;

  static final List<ArrowPhotoStep> _tiers = [
    _step('arbol', 0, PhotoAct.goTree, 2, 2.5),
    _step('clavadas_3_angulos', 0, PhotoAct.shootTree3, 1.6, 2.4),
    _step('clavadas_de_costado', 0, PhotoAct.circleTree, 2.2, 2.6),
    _step('pasto_bajo', 0.4, PhotoAct.goLowGrass, 2.5, 3),
    // En vuelo (la pausa de la foto lo congela) y ya en el suelo.
    // De costado (fija): la 2.ª salva vuela con la 1.ª ya en el suelo.
    _step('tiers_vuelo', 0.3, PhotoAct.tierVolley, 0.1, 1.5, third: true),
    _step('tiers_vuelo_2', 0.3, PhotoAct.tierVolley, 0.22, 1.5, third: true),
    _step('tiers_suelo', 0.3, PhotoAct.none, 1.0, 1.5, third: true),
  ];

  static final List<ArrowPhotoStep> _range = [
    _step('pasto_bajo', 0.4, PhotoAct.goLowGrass, 2.5, 3),
    for (final (name, act) in const [
      ('alcance_02', PhotoAct.draw02),
      ('alcance_06', PhotoAct.draw06),
      ('alcance_10', PhotoAct.draw10),
    ])
      // Un poco hacia arriba (−0,1 rad): la mira no toca la loma de
      // delante y se mide el alcance libre.
      _step(name, -0.1, act, 2.4, 4.5, third: true),
    // A media tensión, con el HUD (la barra) y el arco tenso: la captura
    // cae a los 0,45 s del clic, todavía apretado.
    _step('tensando_3p', 0, PhotoAct.draw10, 0.45, 3.5, third: true),
    _step('tensando_1p', 0, PhotoAct.draw10, 0.45, 3.5),
    // A tope: a los 0,78 s, justo antes de soltar.
    _step('tenso_tope_1p', 0, PhotoAct.draw10, 0.78, 3.5),
  ];

  static final List<ArrowPhotoStep> _all = [
    _step('inicio', 0, PhotoAct.none, 1.6, 3),
    // La flecha en vuelo, de perfil y cerca: se ve la flecha, no una raya.
    // La armadura puesta, de cerca y desde atrás (§18.34).
    _step('armadura', 0.2, PhotoAct.none, 1.2, 1.6, close: true),
    _step('tiro_frente', 0.03, PhotoAct.crossing, 0.05, 1.5),
    _step('flecha_fuego', 0.03, PhotoAct.crossingFire, 0.05, 1.5),
    // Hacia arriba: sube…
    _step('tiro_arriba', -1.2, PhotoAct.shootUp, 0.6, 2),
    // …y vuelve a caer cerca (la cámara sigue mirando arriba).
    _step('tiro_arriba_cae', -1.2, PhotoAct.none, 13.6, 15),
    // El fuego, desde atrás y arriba: se prende el pasto delante…
    _step('fuego_prende', 0.35, PhotoAct.ignite, 1.2, 2, third: true),
    _step('fuego_crece', 0.35, PhotoAct.none, 2.5, 3, third: true),
    // …una flecha encendida cae y prende más allá…
    _step('fuego_lejos', 0.3, PhotoAct.shootFire, 2.5, 3.5, third: true),
    // …y queda lo quemado.
    _step('quemado', 0.4, PhotoAct.none, 10, 11, third: true),
    // La flecha clavada en la madera, de cerca.
    _step('arbol', 0, PhotoAct.goTree, 2, 2.5),
    _step('flecha_clavada', 0, PhotoAct.shootTree, 1.2, 2),
    _step('arbol_arde', 0, PhotoAct.igniteTree, 3, 3.5),
    // En la pradera el pasto alto tapaba la flecha tirada: se va a un
    // lugar con poco pasto (playa, roca, bosque ralo) y tira ahí.
    _step('pasto_bajo', 0.4, PhotoAct.goLowGrass, 2.5, 3),
    _step('flecha_tirada', 0.55, PhotoAct.shootGround, 1.6, 3),
  ];

  static double _t = 0, _stepT = 0;
  static int _i = -1;
  static bool _shot = false;

  /// El nombre de la captura de ahora (null fuera del guion).
  static String? get current => _i >= 0 && _i < steps.length ? steps[_i].name : null;

  /// Avanza. [look] pone la cámara (cada cuadro; `start` al empezar el
  /// paso); [act] hace lo del paso (una vez).
  static void tick(
    double dt, {
    required void Function(ArrowPhotoStep step, bool start) look,
    required void Function(PhotoAct act) act,
    required void Function() ready,
  }) {
    if (!on) return;
    _t += dt;
    if (_t < warmUp) return;
    if (_i < 0) {
      _guard('ready', ready);
      _next();
    }
    if (_i >= steps.length) return;
    final step = steps[_i];
    final (:name, act: what, :shotAt, :length, third: _, close: _, pitch: _) = step;
    final start = _stepT == 0;
    _guard('look', () => look(step, start));
    _stepT += dt;
    // Lo del paso, cuando la cámara ya llegó.
    if (!_shot && _stepT >= 0.4) {
      _shot = true;
      _guard(name, () => act(what));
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

  /// Corre [f]; si falla, lo anota en `errores.txt` y el guion sigue
  /// (antes un fallo en `ready` lo dejaba quieto sin ninguna foto).
  static final Set<String> _failed = {};

  /// Anota [s] en `notas.txt` (qué prendió, qué árbol halló).
  static void note(String s) {
    if (dir == null) return;
    try {
      File('$dir${Platform.pathSeparator}notas.txt')
          .writeAsStringSync('$s\n', mode: FileMode.append);
    } catch (_) {}
  }

  static void _guard(String where, void Function() f) {
    try {
      f();
    } catch (e, st) {
      if (!_failed.add(where)) return;
      try {
        File('$dir${Platform.pathSeparator}errores.txt').writeAsStringSync(
            '$where: $e\n$st\n',
            mode: FileMode.append);
      } catch (_) {}
    }
  }

  static void _write(String s) {
    if (s != 'fin') PhotoHold.start();
    try {
      File('$dir${Platform.pathSeparator}estado.txt').writeAsStringSync(s);
    } catch (_) {}
  }
}
