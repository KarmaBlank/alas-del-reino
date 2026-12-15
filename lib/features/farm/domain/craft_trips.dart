import 'helper_jobs.dart';

/// Una estación de la base con trabajo (`granja.md` §9.7), como la da la
/// cola de Recursos (`estaciones.md` §4.1, `StationState.openJobs`).
class StationJob {
  const StationJob({
    required this.station,
    required this.kind,
    required this.label,
    this.attending = const {},
    this.missing = false,
    this.keep,
    this.have,
  });

  /// La pieza de la estación (id de construcción).
  final int station;
  final CraftStation kind;

  /// El producto del pedido actual («Lingote de hierro»).
  final String label;

  /// Quién la atiende ya (`c:<semilla>`, `h:<id>`, o un jugador).
  final Set<String> attending;

  /// Al pedido actual le faltan materiales: no vale la pena ir.
  final bool missing;

  /// Pedido permanente: cuánto mantener y cuánto hay en los cofres.
  final int? keep, have;
}

/// En qué tramo va un viaje (§9.7): al cofre por los materiales, a la
/// estación a trabajar y al cofre a dejar el producto.
enum CraftLeg { fetch, work, deliver }

/// El viaje de una ayudante a una estación. Solo es lo que se ve: los
/// materiales y el producto los mueve la estación (`estaciones.md` §4).
class CraftTrip {
  CraftTrip({
    required this.helper,
    required this.base,
    required this.station,
    required this.kind,
    required this.label,
    this.chest,
  });

  /// Quién lo hace (`c:<semilla>` criatura, `h:<id>` gente).
  final String helper;
  final int base;
  final int station;
  final CraftStation kind;

  /// Lo que se está haciendo (para el cartelito).
  String label;

  /// El cofre al que va: por los materiales y, al final, donde quedó el
  /// producto. null: va directo a la estación.
  int? chest;

  CraftLeg leg = CraftLeg.fetch;

  /// Segundos atendiendo la estación en este viaje.
  double worked = 0;

  /// Lleva un bulto: de camino a la estación y con el producto. En la
  /// leñera no hay materiales: solo con la madera, de camino al cofre.
  bool get carrying =>
      kind == CraftStation.woodpile || kind == CraftStation.haul
      ? leg == CraftLeg.deliver
      : leg != CraftLeg.fetch || chest == null;

  /// Atiende la estación (manda `est_atender on`).
  bool get attending => leg == CraftLeg.work;

  Map<String, Object?> toJson() => {
        'a': helper,
        'b': base,
        'e': station,
        'k': kind.name,
        'n': label,
        if (chest != null) 'c': chest,
        'l': leg.name,
        't': worked,
      };

  static CraftTrip? fromJson(Object? m) {
    if (m is! Map) return null;
    final kind = CraftStation.values.asNameMap()[m['k']];
    final station = (m['e'] as num?)?.toInt();
    if (kind == null || station == null) return null;
    return CraftTrip(
      helper: '${m['a'] ?? ''}',
      base: (m['b'] as num?)?.toInt() ?? 0,
      station: station,
      kind: kind,
      label: m['n'] as String? ?? '',
      chest: (m['c'] as num?)?.toInt(),
    )
      ..leg = CraftLeg.values.asNameMap()[m['l']] ?? CraftLeg.fetch
      ..worked = (m['t'] as num?)?.toDouble() ?? 0;
  }
}

/// Las reglas de los viajes de fabricar (Dart puro).
abstract final class CraftTrips {
  /// Ayudantes por estación (cada una vale ×0,75; la estación suma hasta
  /// ×2, `estaciones.md` §4).
  static const perStation = 2;

  /// Agacharse en el cofre al sacar o dejar (s).
  static const pickTime = 1.0;

  /// Cada cuánto vuelve a mirar la cola una ayudante sin trabajo (s).
  static const rethink = 2.0;

  /// Lo que trabaja seguido antes de estirarse y volver (s): así el
  /// paseo se renueva y se ve que va y viene.
  static const shift = 40.0;

  /// Cartelito sobre la cabeza a ≤ esto de la cámara (u), y cuántos.
  static const labelReach = 10.0, maxLabels = 6;

  /// Qué estación toma [helper] entre [jobs], si sabe usar [knows]: las
  /// que no esperan materiales, con lugar (menos de [perStation] ayudantes
  /// además de ella), primero la que nadie atiende; a igualdad, la que
  /// toca por su [seed] (así no van todas a la misma).
  static StationJob? pick(Iterable<StationJob> jobs, Set<CraftStation> knows,
      String helper, int seed) {
    StationJob? best;
    var bestKey = 1 << 30;
    var i = 0;
    final list = jobs.toList();
    for (final j in list) {
      final k = i++;
      if (!knows.contains(j.kind) || j.missing) continue;
      if (j.attending.contains(helper)) return j;
      final others = j.attending.where(_isHelper).length;
      if (others >= perStation) continue;
      final key = j.attending.length * 1000 + (k - seed) % list.length;
      if (key < bestKey) {
        bestKey = key;
        best = j;
      }
    }
    return best;
  }

  static bool _isHelper(String who) =>
      who.startsWith('c:') || who.startsWith('h:');

  /// Llegó a la meta del tramo: al cofre → a la estación. En la estación
  /// suma [dt]; devuelve true si termina el turno ([shift]) y se va.
  /// Al cofre de salida: el viaje termina (true).
  static bool arrive(CraftTrip t, {double dt = 0}) {
    switch (t.leg) {
      case CraftLeg.fetch:
        t.leg = CraftLeg.work;
        return false;
      case CraftLeg.work:
        t.worked += dt;
        return t.worked >= shift;
      case CraftLeg.deliver:
        return true;
    }
  }

  /// La estación terminó una unidad y la dejó en [chest]: la ayudante que
  /// la atendía lleva el bulto ahí (si no hay cofre, sigue trabajando).
  static void done(CraftTrip t, int? chest) {
    if (t.leg != CraftLeg.work || chest == null) return;
    t
      ..chest = chest
      ..leg = CraftLeg.deliver;
  }

  /// El pedido para atender o soltar la estación (`estaciones.md` §4.1).
  /// [fire]: una criatura de fuego, cuya llama calienta el horno
  /// (`progresion_y_automatizacion.md` §4.1).
  static Map<String, Object?> attend(int station, String helper, bool on,
          {bool fire = false}) =>
      {
        'k': 'est_atender',
        'i': station,
        'w': helper,
        'on': on,
        if (fire && on) 'fuego': true,
      };

  /// El cartelito: «Lila · Lingote de hierro» y, si es permanente,
  /// «· 12/20».
  static String label(String name, String what, {int? keep, int? have}) =>
      keep == null || have == null
          ? '$name · $what'
          : '$name · $what · ${have.clamp(0, keep)}/$keep';
}
