import 'dart:math' as math;

/// Un arco con su tier (`combate.md` §5.0.2; `progresion_y_automatizacion.md`
/// §2.1). La velocidad de salida es [minSpeed] + ([maxSpeed] − [minSpeed]) ×
/// tensión^[curve]; la gravedad actúa siempre igual. [damage] multiplica el
/// daño de la flecha. [tint]: el color de los refuerzos (RGB 0–1; null:
/// madera sola).
typedef BowTier = ({
  String id,
  String name,
  int tier,
  double minSpeed,
  double maxSpeed,
  double curve,
  double damage,
  List<double>? tint,
});

/// Los arcos por tier (dueño, 2026-12-15: «hoy no hay tiers: se hace con
/// madera y cuerda y siempre rinde como uno bueno»):
///
/// | Tier | Arco | Salida floja → a tope | Daño |
/// |---|---|---|---|
/// | 0 madera | rústico (`arco`, el de siempre) | 3 → 30 u/s | ×0,8 |
/// | 2 cobre | reforzado (`arco_cobre`) | 6 → 40 u/s | ×1 |
/// | 3 hierro | compuesto (`arco_hierro`) | 12 → 52 u/s | ×1,25 |
///
/// El rústico con poca tensión cae casi al frente y a tope llega lejos,
/// pero no tanto; el compuesto (como el de antes, 8 → 50) ya sale
/// disparado con poca tensión y a tope llega muy lejos. Más adelante, uno
/// de material raro (ámbar de albor, tier 4).
abstract final class BowTiers {
  static const rustico = 'arco';
  static const reforzado = 'arco_cobre';
  static const compuesto = 'arco_hierro';

  static const BowTier rustic = (
    id: rustico,
    name: 'Arco rústico',
    tier: 0,
    minSpeed: 3.0,
    maxSpeed: 30.0,
    curve: 2.0,
    damage: 0.8,
    tint: null,
  );
  static const BowTier reinforced = (
    id: reforzado,
    name: 'Arco reforzado',
    tier: 2,
    minSpeed: 6.0,
    maxSpeed: 40.0,
    curve: 1.7,
    damage: 1.0,
    tint: [0.78, 0.45, 0.22],
  );
  static const BowTier composite = (
    id: compuesto,
    name: 'Arco compuesto',
    tier: 3,
    minSpeed: 12.0,
    maxSpeed: 52.0,
    curve: 1.4,
    damage: 1.25,
    tint: [0.55, 0.58, 0.64],
  );

  static const List<BowTier> all = [rustic, reinforced, composite];

  static final Map<String, BowTier> _byId = {for (final b in all) b.id: b};

  static BowTier? of(String? id) => id == null ? null : _byId[id];

  static bool isBow(String? id) => of(id) != null;

  /// Velocidad de salida (u/s) de [b] con tensión [draw] (0–1).
  static double speed(BowTier b, double draw) {
    final d = draw.clamp(0.0, 1.0);
    return b.minSpeed + (b.maxSpeed - b.minSpeed) * math.pow(d, b.curve);
  }
}
