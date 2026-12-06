import 'creature_family.dart';

/// Lo que la criatura percibe de un jugador para la confianza (§6.1).
class TrustContext {
  const TrustContext({
    required this.distance,
    this.crouched = false,
    this.behind = false,
    this.abrupt = false,
    this.calmWindow = false,
    this.song = false,
    this.asleep = false,
  });

  final double distance;
  final bool crouched;

  /// A sus espaldas (fuera del cono de 220°): la asusta, no suma.
  final bool behind;

  /// Corre, vuela o salta cerca.
  final bool abrupt;

  /// Ventana de calma tras perder una pelea (fase 6): todo ×4.
  final bool calmWindow;

  /// Canto de la adarna o una melodía que calma, a < 20 u.
  final bool song;
  final bool asleep;
}

/// Cómo reacciona a un susto.
enum TrustReaction { none, flee, warn }

/// Confianza de **un jugador** con **una criatura** (§6.1).
class TrustState {
  TrustState({this.value = 0, this.memory = 0});

  double value;

  /// Piso que recuerda (30 si alguna vez llegó a 70).
  double memory;
  double _foodCooldown = 0;

  bool get ready => value >= 100;

  Map<String, Object> toJson() => {'v': value, 'm': memory};
  factory TrustState.fromJson(Map<String, Object?> j) => TrustState(
    value: (j['v'] as num?)?.toDouble() ?? 0,
    memory: (j['m'] as num?)?.toDouble() ?? 0,
  );
}

/// Reglas de la doma por vínculo (`criaturas.md` §6.1), con sus números.
abstract final class TrustRules {
  static const showRadius = 12.0;
  static const calmRadius = 8.0;
  static const shyMinDistance = 3.0;
  static const scareRadius = 10.0;
  static const forgetRadius = 30.0;
  static const songRadius = 20.0;
  static const handRadius = 2.0;
  static const favoriteGain = 25.0;
  static const otherFoodGain = 5.0;
  static const foodCooldown = 10.0;
  static const rememberAt = 70.0;
  static const remembered = 30.0;

  /// Cuánto suma por segundo acercarse con calma según el temperamento.
  static double calmRate(Temperament t, {bool asleep = false}) =>
      switch (t) {
        Temperament.curious => 3,
        Temperament.shy => 1.5,
        Temperament.territorial => 2,
        Temperament.sleepy => asleep ? 4 : 2,
      };

  /// Un tick de confianza de [dt] segundos. Devuelve si se asusta.
  static TrustReaction tick(
    TrustState s,
    Temperament t,
    TrustContext c,
    double dt,
  ) {
    s._foodCooldown = (s._foodCooldown - dt).clamp(0, foodCooldown);
    final mult = c.calmWindow ? 4.0 : 1.0;
    var reaction = TrustReaction.none;

    if (c.abrupt && c.distance < scareRadius && !c.calmWindow) {
      switch (t) {
        case Temperament.shy:
          _add(s, -15);
          reaction = TrustReaction.flee;
        case Temperament.curious:
          _add(s, -5);
        case Temperament.territorial:
          reaction = TrustReaction.warn;
        case Temperament.sleepy:
          break;
      }
    } else if (c.crouched && c.distance < calmRadius && !c.behind) {
      final tooClose = t == Temperament.shy && c.distance < shyMinDistance;
      if (!tooClose) {
        _add(s, calmRate(t, asleep: c.asleep) * mult * dt);
      }
    }
    if (c.song && c.distance < songRadius) _add(s, 1 * mult * dt);
    if (c.distance > forgetRadius) {
      s.value = (s.value - 0.5 * dt).clamp(s.memory, 100);
    }
    return reaction;
  }

  /// Le da o le lanza comida. Devuelve lo que sumó (0 si aún no tiene
  /// hambre de nuevo: la favorita vale una vez cada 10 s).
  static double feed(
    TrustState s,
    Food given,
    Food favorite, {
    bool calmWindow = false,
  }) {
    if (s._foodCooldown > 0) return 0;
    final gain =
        (given == favorite ? favoriteGain : otherFoodGain) *
        (calmWindow ? 4 : 1);
    _add(s, gain);
    s._foodCooldown = foodCooldown;
    return gain;
  }

  static void _add(TrustState s, double d) {
    s.value = (s.value + d).clamp(s.memory, 100);
    if (s.value >= rememberAt && s.memory < remembered) s.memory = remembered;
  }
}
