/// La brisa de las plumas (`coop_loop.md` §5; `fauna_por_planeta.md` §5):
/// cada nivel da **más impulso** (Shift) y una **estela** de color a
/// cualquier montura voladora, no solo al ave. Sin voladora, se guarda.
class FlightProgress {
  const FlightProgress(this.feathers);

  /// Plumas juntadas (más las de premio de los santuarios).
  final int feathers;

  /// Plumas para llegar a cada nivel (1 a 5).
  static const thresholds = [0, 10, 30, 60, 100];

  static const maxLevel = 5;

  int get level {
    var l = 1;
    for (var i = 1; i < thresholds.length; i++) {
      if (feathers >= thresholds[i]) l = i + 1;
    }
    return l;
  }

  /// Cuántas faltan para el siguiente nivel (0 al máximo).
  int get toNext => level >= maxLevel ? 0 : thresholds[level] - feathers;

  /// Cuánto rinde el impulso: +20 % de aceleración por nivel.
  double get boostScale => 1 + 0.2 * (level - 1);

  /// Rapidez máxima con impulso: +4 % por nivel.
  double get topSpeedScale => 1 + 0.04 * (level - 1);

  /// La estela del ave (desde el nivel 2): 0 sin estela; 1 celeste,
  /// 2 verde, 3 dorada, 4 arcoíris.
  int get trail => level - 1;
}
