part of 'dig_controller.dart';

/// `--foto-cueva <carpeta>` con `ALAS_FOTO_HOYO=1` (`picar.md` §6): ¿la
/// cámara de 1.ª persona ve a través de la pared de un hoyo de picado?
/// Pica un pozo de unos 0,9 u bajo el viajero (golpes de pico de verdad),
/// lo deja en el fondo y, con la cámara de siempre (sin forzarla), saca
/// `hoyo_1p_pared` (de cara a la pared), `hoyo_1p_costado` (girado 90°) y
/// `hoyo_3p` (en 3.ª persona). Escribe cada nombre en `estado.txt` para que
/// un script de afuera saque la foto, y «fin» al final.
class _HolePhotoRun {
  _HolePhotoRun(this.c);
  final DigController c;

  /// Si se pidió esta prueba.
  static final wanted = Platform.environment['ALAS_FOTO_HOYO'] == '1';

  /// Golpes hacia abajo (0,3 u cada uno) y su corrimiento hacia el frente.
  static const _strikes = 3, _ahead = 0.25;

  double _clock = 0, _at = 0;
  int _phase = 0;
  late vm.Vector3 _center, _up, _ahead0;

  String get _dir => DigController.cavePhotoDir ?? Directory.current.path;

  void tick(double dt) {
    _clock += dt;
    final t = _clock - _at;
    final rider = c.game.localState.rider;
    switch (_phase) {
      case 0:
        if (_clock < 20 ||
            c.game.localState.mounted ||
            rider.mode != MotionMode.grounded ||
            c._field == null) {
          return;
        }
        c.game.setHour(11);
        c.game.firstPersonView = true;
        _up = rider.position.normalized();
        _center = _up * c._baseAtDir(_up);
        final f = rider.forward - _up * rider.forward.dot(_up);
        _ahead0 = f.length2 > 1e-8 ? f.normalized() : _up.cross(vm.Vector3(0, 1, 0)).normalized();
        for (var k = 0; k < _strikes; k++) {
          // Un pozo apenas alargado: el viajero cabe y la pared queda cerca.
          c._submit(DigOp.dig(_center - _up * (0.3 * k)));
          c._submit(DigOp.dig(_center - _up * (0.3 * k) + _ahead0 * _ahead));
        }
        _next();
      case 1:
        if (t < 3) return;
        // Al centro del pozo, un poco arriba: cae solo al fondo.
        c.game.carry(_center + _up * 0.1 - rider.position);
        _next();
      case 2:
        if (t < 3) return;
        rider.forward.setFrom(_ahead0);
        _next();
      case 3:
        if (t < 2) return;
        _write('estado.txt', 'hoyo_1p_pared');
        _next();
      case 4:
        if (t < 2) return;
        rider.forward.setFrom(_up.cross(_ahead0).normalized());
        _next();
      case 5:
        if (t < 2) return;
        _write('estado.txt', 'hoyo_1p_costado');
        _next();
      case 6:
        if (t < 2) return;
        c.game.firstPersonView = false;
        _next();
      case 7:
        if (t < 3) return;
        _write('estado.txt', 'hoyo_3p');
        _next();
      case 8:
        if (t < 2) return;
        _write('estado.txt', 'fin');
        _phase = 99;
    }
  }

  void _next() {
    _phase++;
    _at = _clock;
  }

  void _write(String name, String text) {
    try {
      Directory(_dir).createSync(recursive: true);
      File('$_dir${Platform.pathSeparator}$name').writeAsStringSync(text);
    } catch (_) {}
  }
}
