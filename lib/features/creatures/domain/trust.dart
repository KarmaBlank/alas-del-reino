import 'dart:math' as math;
import 'dart:typed_data';

import 'package:vector_math/vector_math.dart';

import 'creature_brain.dart';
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

/// Cómo reacciona a un susto: nada, huye (tímida), advierte
/// (territorial) o se aparta un poco (curiosa, §17.10.3).
enum TrustReaction { none, flee, warn, backOff }

/// Confianza de **un jugador** con **una criatura** (§6.1).
class TrustState {
  TrustState({this.value = 0, this.memory = 0});

  double value;

  /// Piso que recuerda (30 si alguna vez llegó a 70).
  double memory;
  double _foodCooldown = 0;
  double _petCooldown = 0;

  /// Segundos que aún te sigue tras darle de comer (`criaturas.md` §17.2).
  /// No se guarda: dura segundos.
  double follow = 0;

  /// Ya se puede domar: 3 corazones (§17.1).
  bool get ready => value >= TrustRules.tameAt;

  /// Corazones llenos (0–5) y lo que lleva del siguiente (0–1).
  int get hearts => Hearts.of(value);
  double get heartProgress => Hearts.progress(value);

  /// Te sigue ahora (le diste de comer hace poco).
  bool get following => follow > 0;

  /// Se deja acariciar ahora: 1 ♥ o más y pasó [TrustRules.petCooldown]
  /// desde la última vez (§17.10.5).
  bool get canPet => hearts >= 1 && _petCooldown <= 0;

  Map<String, Object> toJson() => {'v': value, 'm': memory};
  factory TrustState.fromJson(Map<String, Object?> j) => TrustState(
    value: (j['v'] as num?)?.toDouble() ?? 0,
    memory: (j['m'] as num?)?.toDouble() ?? 0,
  );
}

/// Confianza y vínculo se ven como 5 corazones de 20 (`criaturas.md`
/// §17.1).
abstract final class Hearts {
  static const max = 5, each = 20.0;

  /// Corazones llenos de un valor 0–100.
  static int of(double value) => (value / each).floor().clamp(0, max);

  /// Lo que lleva del siguiente corazón (1 si están todos).
  static double progress(double value) {
    if (value >= max * each) return 1;
    return ((value % each) / each).clamp(0.0, 1.0);
  }
}

/// Reglas de la doma (`criaturas.md` §6.1 y §17), con sus números.
abstract final class TrustRules {
  static const showRadius = 12.0;
  static const calmRadius = 8.0;
  static const shyMinDistance = 3.0;
  static const scareRadius = 10.0;
  static const forgetRadius = 30.0;
  static const songRadius = 20.0;
  static const handRadius = 2.0;

  /// La favorita: un corazón (§17.2; antes 25).
  static const favoriteGain = 20.0;
  static const otherFoodGain = 5.0, halfGain = 10.0;
  static const foodCooldown = 10.0;

  /// Si llegó a 2 corazones, la próxima vez empieza en 1 (§17.1).
  static const rememberAt = 40.0;
  static const remembered = 20.0;

  /// Se doma desde aquí: 3 corazones (§17.1; antes 100).
  static const tameAt = 60.0;

  /// Segundos que te sigue cada comida (§17.2).
  static const followTime = 45.0;

  /// Te sigue a esta distancia más su tamaño (u).
  static const followGap = 2.5;

  /// Mantén H: a esta distancia (u) del **borde de su cuerpo**, en 3D
  /// (§6.1.1). Antes eran 3 u al centro: la acuática grande, a media
  /// agua, nunca quedaba a tiro.
  static const bondReach = 2.5;

  /// Darle comida: a esta distancia de su cuerpo (§6.1.1).
  static const feedReach = 8.0;

  /// Acariciar (§17.10.5): cuánto suma, cada cuánto y a qué distancia
  /// del borde de su cuerpo (u).
  static const petGain = 4.0, petCooldown = 8.0, petReach = 1.5;

  /// Nadando en la superficie, hasta esta rapidez (u/s) es acercarse con
  /// calma (como agachado en tierra); buceando, hasta [calmDive]
  /// (§6.1.1). Más rápido es caminar: no suma pero no asusta.
  static const calmSwim = 1.6, calmDive = 1.8;

  /// Cómo se ve al que nada a [speed] u/s (§6.1.1): quieto, con calma
  /// (cuenta como agachado) o caminando. Nunca brusco.
  static PlayerMotion swimMotion(double speed, {bool diving = false}) {
    if (speed < 0.3) return PlayerMotion.still;
    return speed < (diving ? calmDive : calmSwim)
        ? PlayerMotion.crouched
        : PlayerMotion.walking;
  }

  /// Lo que queda de [me] al borde del eslabón más cercano de la columna
  /// ([pos] x, y, z por eslabón; [radii]), en 3D (§6.1.1).
  static double bodyGap(Float64List pos, Float64List radii, Vector3 me) {
    var gap = double.infinity;
    for (var i = 0; i < radii.length; i++) {
      final dx = pos[i * 3] - me.x,
          dy = pos[i * 3 + 1] - me.y,
          dz = pos[i * 3 + 2] - me.z;
      final g = math.sqrt(dx * dx + dy * dy + dz * dz) - radii[i];
      if (g < gap) gap = g;
    }
    return gap;
  }

  /// Cuánto suma por segundo acercarse con calma según el temperamento.
  static double calmRate(Temperament t, {bool asleep = false}) => switch (t) {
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
    s._petCooldown = (s._petCooldown - dt).clamp(0, petCooldown);
    s.follow = c.distance > forgetRadius ? 0 : math.max(0.0, s.follow - dt);
    final mult = c.calmWindow ? 4.0 : 1.0;
    var reaction = TrustReaction.none;

    if (c.abrupt && c.distance < scareRadius && !c.calmWindow) {
      switch (t) {
        case Temperament.shy:
          _add(s, -15);
          s.follow = 0;
          reaction = TrustReaction.flee;
        case Temperament.curious:
          _add(s, -5);
          s.follow = 0;
          reaction = TrustReaction.backOff;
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
    bool? loved,
    double? gives,
  }) {
    if (s._foodCooldown > 0) return 0;
    // [loved]: la comida que pide (`TameDiet.taste`, §17.12); si no, la
    // del tipo favorito.
    final gain =
        (gives ??
            ((loved ?? given == favorite) ? favoriteGain : otherFoodGain)) *
        (calmWindow ? 4 : 1);
    _add(s, gain);
    s._foodCooldown = foodCooldown;
    s.follow = followTime;
    return gain;
  }

  /// La acaricia (§17.10.5). Devuelve lo que sumó: 0 sin corazones o si
  /// aún no pasaron [petCooldown] s.
  static double pet(TrustState s) {
    if (!s.canPet) return 0;
    _add(s, petGain);
    s._petCooldown = petCooldown;
    return petGain;
  }

  static void _add(TrustState s, double d) {
    s.value = (s.value + d).clamp(s.memory, 100);
    if (s.value >= rememberAt && s.memory < remembered) s.memory = remembered;
  }
}

/// Lo que se ve al subir un corazón (§17.10.2): el salto con brillo dura
/// [time] s desde que subió; al bajar no salta. La primera lectura no
/// salta (la que ya tenía corazones de antes).
class HeartPulse {
  static const time = 0.6;

  int _last = -1;

  /// Reloj (s) de cuando subió el último, o null si nunca.
  double? at;

  /// Cuál subió (0–4), o -1.
  int which = -1;

  /// Mira los corazones de ahora ([now]: el reloj, en s); true si acaba de
  /// subir uno.
  bool update(int hearts, double now) {
    final up = _last >= 0 && hearts > _last;
    if (up) {
      at = now;
      which = hearts - 1;
    }
    _last = hearts;
    return up;
  }

  /// 0–1 del salto en [now] (0 si no salta).
  double t(double now) {
    final a = at;
    if (a == null) return 0;
    final d = now - a;
    return d >= 0 && d < time ? d / time : 0;
  }

  /// La escala del corazón que subió: 1 → 1,7 → 1.
  double scale(double now) {
    final x = t(now);
    return x > 0 ? 1 + 0.7 * math.sin(math.pi * x) : 1;
  }
}
