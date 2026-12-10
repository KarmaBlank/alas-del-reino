import 'spells.dart';

/// La forma de los efectos de un hechizo (`combate.md` §18.31).
enum SpellShape { fire, ice, water, zap, earth, heal, ward, wind }

/// Cómo se ve un hechizo en sus cinco momentos (§18.31): la carga, el
/// disparo, la estela y el impacto. Dart puro: los números y los topes;
/// el color lo pone la vista.
class SpellLook {
  const SpellLook(
    this.shape, {
    required this.ring,
    required this.ringTime,
    this.light = 0,
    this.lightTime = 0,
    this.motes = 14,
  });

  final SpellShape shape;

  /// Radio al que se abre el anillo del impacto (u) y cuánto tarda (s).
  final double ring, ringTime;

  /// Alcance de la luz del impacto (u; 0 sin luz) y cuánto dura (s).
  final double light, lightTime;

  /// Motas propias del elemento en el impacto.
  final int motes;

  /// Chispas de la carga por segundo con la carga [c] (0–1).
  static double chargeRate(double c) => 12 + 18 * c.clamp(0.0, 1.0);

  /// Lo más que suman las chispas de un impacto: el estallido grande (40)
  /// y su centro (18) no cuentan; las motas del elemento sí.
  static const maxMotes = 24;

  /// Tope de chispas que suma un hechizo entero (carga de 1 s, disparo e
  /// impacto) sin contar el estallido de siempre (§18.31: ≤ 60).
  static int budget(SpellLook l) =>
      (chargeRate(1)).ceil() + flashSparks + l.motes;

  /// Chispas del destello al soltar.
  static const flashSparks = 6;

  /// El retroceso de la cámara al soltar con la carga [c]: (lado, alto).
  static (double, double) kick(double c) {
    final k = c.clamp(0.0, 1.0);
    return (0.012 + 0.006 * k, 0.02 + 0.025 * k);
  }

  /// Cuánto se infla la luz de la mano al soltar, a los [t] s (0,2 s).
  static double flashScale(double t) {
    if (t < 0 || t >= flashTime) return 0;
    final u = t / flashTime;
    return u < 0.25 ? u / 0.25 : 1 - (u - 0.25) / 0.75;
  }

  static const flashTime = 0.2;

  /// El de cada hechizo (null: no tiene efectos propios, la Barrera).
  static SpellLook? of(String id) => _all[id];

  static const Map<String, SpellLook> _all = {
    Spells.fuego: SpellLook(SpellShape.fire,
        ring: 1.3, ringTime: 0.45, light: 6, lightTime: 0.4, motes: 18),
    Spells.hielo: SpellLook(SpellShape.ice,
        ring: 1.0, ringTime: 0.4, light: 5, lightTime: 0.3, motes: 16),
    Spells.agua: SpellLook(SpellShape.water,
        ring: 1.6, ringTime: 0.55, light: 4, lightTime: 0.3, motes: 20),
    Spells.rayo: SpellLook(SpellShape.zap,
        ring: 0.9, ringTime: 0.25, light: 7, lightTime: 0.15, motes: 10),
    Spells.tierra: SpellLook(SpellShape.earth,
        ring: 2.0, ringTime: 0.6, motes: 20),
    Spells.curar: SpellLook(SpellShape.heal,
        ring: 1.1, ringTime: 0.7, light: 4, lightTime: 0.5, motes: 18),
    Spells.sanar: SpellLook(SpellShape.heal,
        ring: 1.1, ringTime: 0.7, light: 4, lightTime: 0.5, motes: 18),
    Spells.vigor: SpellLook(SpellShape.ward,
        ring: 1.1, ringTime: 0.7, light: 4, lightTime: 0.5, motes: 18),
    Spells.aura: SpellLook(SpellShape.ward,
        ring: 1.1, ringTime: 0.7, light: 4, lightTime: 0.5, motes: 18),
    Spells.impulso: SpellLook(SpellShape.wind, ring: 0.9, ringTime: 0.35,
        motes: 10),
    Spells.pasoFugaz: SpellLook(SpellShape.wind, ring: 0.9, ringTime: 0.35,
        motes: 10),
    Spells.caidaLenta: SpellLook(SpellShape.wind, ring: 0.9, ringTime: 0.35,
        motes: 10),
  };
}
