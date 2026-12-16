import 'package:vector_math/vector_math.dart';

/// Si se puede empezar a volver a la fogata (`volver_a_la_fogata.md` §3).
enum RecallStart { ok, cooling, notGrounded, mounted, already }

/// Lo que pasó en un paso de [FireRecall.step].
enum RecallEvent { none, movedAway, hurt, arrive }

/// Volver a la fogata (`volver_a_la_fogata.md`): canalizar
/// [channelSeconds] quieto y llegar; un golpe o moverse lo cortan; espera
/// de [cooldownSeconds] desde que llegas. Dart puro, uno por jugador.
class FireRecall {
  /// Lo que dura la canalización (s).
  static const channelSeconds = 3.0;

  /// La espera desde que llegas (s).
  static const cooldownSeconds = 240.0;

  /// Cuánto puedes correrte del punto de inicio (u) sin cortarla.
  static const moveTolerance = 0.3;

  /// El velo blanco al final de la canalización (0..1).
  static const glowPeak = 0.55;

  double _channel = -1;
  double _cool = 0;
  final Vector3 _from = Vector3.zero();
  double _health = 0;

  bool get channeling => _channel >= 0;

  /// Lo que falta de espera (s); 0 si está lista.
  double get cooldownLeft => _cool;

  bool get ready => !channeling && _cool <= 0;

  /// Lo que falta de canalización (s).
  double get channelLeft =>
      channeling ? (channelSeconds - _channel).clamp(0.0, channelSeconds) : 0;

  /// El velo de luz mientras canaliza (0 → [glowPeak], suave).
  double get glow {
    if (!channeling) return 0;
    final t = (_channel / channelSeconds).clamp(0.0, 1.0);
    return glowPeak * t * t * (3 - 2 * t);
  }

  /// Empieza a canalizar en [at] con [health] de vida, si se puede.
  RecallStart start({
    required Vector3 at,
    required double health,
    required bool grounded,
    required bool mounted,
  }) {
    if (channeling) return RecallStart.already;
    if (_cool > 0) return RecallStart.cooling;
    if (mounted) return RecallStart.mounted;
    if (!grounded) return RecallStart.notGrounded;
    _channel = 0;
    _from.setFrom(at);
    _health = health;
    return RecallStart.ok;
  }

  /// Un paso de [dt] s, con el jugador en [at] y [health] de vida.
  RecallEvent step(double dt, {required Vector3 at, required double health}) {
    if (!channeling) {
      if (_cool > 0) _cool = (_cool - dt).clamp(0.0, cooldownSeconds);
      return RecallEvent.none;
    }
    if (health < _health) {
      _channel = -1;
      return RecallEvent.hurt;
    }
    // La vida que sube (se recupera sola) no corta; la que baja, sí.
    _health = health;
    if (at.distanceTo(_from) > moveTolerance) {
      _channel = -1;
      return RecallEvent.movedAway;
    }
    _channel += dt;
    if (_channel < channelSeconds) return RecallEvent.none;
    _channel = -1;
    _cool = cooldownSeconds;
    return RecallEvent.arrive;
  }

  /// Corta sin gastar la espera (al morir, al montar…).
  void cancel() => _channel = -1;
}

/// Los textos de la habilidad, en español (la fuente) e inglés. Cuando
/// entre slang (i18n), pasan a sus archivos.
class FireRecallText {
  const FireRecallText(this.lang);

  /// `es` o `en`.
  final String lang;

  bool get _en => lang == 'en';

  String get key => 'P';

  String get name => _en ? 'Return to the campfire' : 'Volver a la fogata';

  /// El cartel del HUD con la tecla.
  String get prompt => '$key  $name';

  /// Mientras canaliza, con lo que falta.
  String channeling(double left) {
    final s = left.toStringAsFixed(1);
    return _en
        ? 'Returning to the campfire… $s s'
        : 'Volviendo a la fogata… ${s.replaceAll('.', ',')} s';
  }

  String cooling(double left) {
    final total = left.ceil();
    final m = total ~/ 60, s = (total % 60).toString().padLeft(2, '0');
    return _en
        ? 'Return to the campfire: ready in $m:$s'
        : 'Volver a la fogata: lista en $m:$s';
  }

  String get mounted =>
      _en ? 'Get down first to return to the campfire' : 'Bájate primero para volver a la fogata';

  String get notGrounded => _en
      ? 'Stand on the ground to return to the campfire'
      : 'Párate en el suelo para volver a la fogata';

  String get movedAway =>
      _en ? 'You moved: the return was cut short' : 'Te moviste: se cortó la vuelta';

  String get hurt =>
      _en ? 'A hit cut the return short' : 'Un golpe cortó la vuelta';

  String get arrivedFire =>
      _en ? 'Back at your campfire' : 'De vuelta en tu fogata';

  String get arrivedStart => _en
      ? 'No campfire used yet: back at the start'
      : 'Aún no usaste una fogata: de vuelta al inicio';
}
