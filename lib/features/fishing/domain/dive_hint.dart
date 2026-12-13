/// Que se entienda que se puede bucear montado (`pesca_y_cocina.md`
/// §5.6, TABLERO 3): bucear con una criatura de agua ya funcionaba
/// (`criaturas.md` §18.1, §18.6), pero nada en pantalla lo decía.
///
/// - Flotando montado en una de agua: «Mantén C  Bucear con tu criatura»,
///   hasta que bucees [learnedAfter] veces en la partida.
/// - Buceando montado, los primeros [reminderSeconds] s de esas primeras
///   veces: cómo subir y nadar.
/// - La primera vez que te hundes montado, un aviso: la criatura te da
///   aire.
///
/// Dart puro: lo prueba `dive_hint_test.dart`.
class DiveHint {
  /// Buceos montado tras los que ya no hace falta el aviso.
  static const learnedAfter = 3;

  /// Segundos que dura el recordatorio al empezar a bucear.
  static const reminderSeconds = 5.0;

  static const floatText = 'Mantén C  Bucear con tu criatura';
  static const diveText = 'Suelta C: sube sola  ·  Espacio  Brazada';
  static const airText =
      'Tu criatura te envuelve en una burbuja: respiras bajo el agua';

  int dives = 0;
  bool _wasDiving = false, _toldAir = false;
  double _diveT = 0;

  /// Avanza [dt] s. [swimMount]: montado en una de agua (que bucea);
  /// [inWater]: en el agua; [diving]: bajo la superficie. Devuelve el
  /// aviso de abajo (null: ninguno) y, una sola vez, el mensaje del aire.
  ({String? prompt, String? toast}) update(double dt,
      {required bool swimMount,
      required bool inWater,
      required bool diving}) {
    String? toast;
    final under = swimMount && diving;
    if (under && !_wasDiving) {
      dives++;
      _diveT = 0;
      if (!_toldAir) {
        _toldAir = true;
        toast = airText;
      }
    }
    _wasDiving = under;
    if (under) _diveT += dt;
    final learning = dives <= learnedAfter;
    String? prompt;
    if (swimMount && inWater && !diving && dives < learnedAfter) {
      prompt = floatText;
    } else if (under && learning && _diveT < reminderSeconds) {
      prompt = diveText;
    }
    return (prompt: prompt, toast: toast);
  }
}
