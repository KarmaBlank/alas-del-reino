import 'dart:math' as math;

import 'creature_family.dart';

/// Proporciones creíbles (`criaturas.md` §19.2): patas que levantan el
/// cuerpo, grosor alométrico según la masa que cargan y un torso que las
/// patas aguantan. Lo usa el genoma: la malla, la física y el paso ven
/// los valores ya corregidos.
class BodyFit {
  const BodyFit({
    required this.legFactor,
    required this.girthFactor,
    required this.legRadius,
  });

  /// Sin corrección (sin patas): la pata vieja.
  static const none = BodyFit(legFactor: 1, girthFactor: 1, legRadius: 0);

  /// Por cuánto se multiplica el largo de la pata.
  final double legFactor;

  /// Por cuánto se multiplica el radio de cada eslabón del torso.
  final double girthFactor;

  /// Radio de la pata (u), ya corregido.
  final double legRadius;

  /// Largo de pata mínimo, en radios del torso (de pie, ≥ 0,1 R de aire
  /// bajo el vientre); con caparazón, más bajo.
  static const minLegToTorso = 1.3, minLegToTorsoShell = 1.1;

  /// Los de pezuña (`fauna_por_planeta.md` §6): patas largas y torso
  /// hondo pero no de barril; la corrección va sobre todo al torso
  /// ([hoofLegShare] de la razón a la pata, el resto al torso).
  static const minLegToTorsoHoof = 4.0, hoofLegShare = 0.3;

  /// Cuánta sección hace falta por volumen cargado: r² ≥ k·V/(patas·π).
  static const support = 0.16;

  /// Topes del grosor: en radios del torso y en largos de pata.
  static const maxToTorso = 0.45, maxToLeg = 0.28;

  /// Cuán pesado es un animal de pezuña (0–1): cuello corto, cuerpo de
  /// toro. Da torso más hondo, giba y papada (`fauna_por_planeta.md` §6).
  static double heaviness(SpeciesDef s) =>
      ((0.32 - s.neckLength) / 0.2).clamp(0.0, 1.0);

  /// Radio de la pata sin corregir (la fórmula de siempre).
  static double rawLegRadius(double legLength, double thickness) =>
      legLength * thickness / 0.8 * 1.2;

  /// Volumen del torso (u³): cilindros entre eslabones.
  static double volume(List<double> radii, double spineLength) {
    if (radii.isEmpty) return 0;
    final seg = spineLength / math.max(1, radii.length - 1);
    var v = 0.0;
    for (final r in radii) {
      v += math.pi * r * r * seg;
    }
    return v;
  }

  /// Radio de pata que sostiene [volume] repartido en [legs] patas.
  static double needed(double volume, int legs) =>
      legs <= 0 ? 0 : math.sqrt(support * volume / (legs * math.pi));

  /// La corrección para una especie con estos valores crudos: radios del
  /// torso [radii] (u), largo de columna y de pata (u).
  static BodyFit of(
    SpeciesDef s, {
    required List<double> radii,
    required double spineLength,
    required double legLength,
  }) {
    final legs = s.legCount;
    if (legs == 0 || s.plan == BodyPlan.bird || radii.isEmpty) {
      return BodyFit(
        legFactor: 1,
        girthFactor: 1,
        legRadius: rawLegRadius(legLength, s.legThickness),
      );
    }
    var torso = 0.0;
    for (final r in radii) {
      torso = math.max(torso, r);
    }
    final v0 = volume(radii, spineLength);
    // 1. Que las patas levanten el cuerpo: mitad patas, mitad torso.
    final hoof = s.foot == FootStyle.hoof;
    final k = hoof
        // Los sin cuello (cerdo, jabalí: pesadez > 0,7) son un barril sobre
        // patas muy cortas: pata ~ radio del torso (`fauna_por_planeta.md`
        // §6). El toro (≤ 0,7) no cambia.
        ? minLegToTorsoHoof -
              2.2 * heaviness(s) -
              ((heaviness(s) - 0.7) / 0.3).clamp(0.0, 1.0) * 0.8
        : (s.shell ? minLegToTorsoShell : minLegToTorso);
    // El pesado (toro) conserva las patas cortas: se afina más el torso.
    final share = hoof ? hoofLegShare * (1 - 0.7 * heaviness(s)) : 0.5;
    var legF = 1.0, girthF = 1.0;
    if (legLength < k * torso && legLength > 0) {
      final f = k * torso / legLength;
      legF = math.pow(f, share).toDouble();
      girthF = 1 / math.pow(f, 1 - share).toDouble();
    }
    final leg = legLength * legF;
    final raw = rawLegRadius(leg, s.legThickness);
    // 2 y 3. Grosor que sostiene; si el tope por largo de pata no alcanza,
    // se afina el torso (lo necesario crece con el grosor del torso).
    var need = needed(v0 * girthF * girthF, legs);
    final legCap = maxToLeg * leg;
    if (need > legCap && need > 0) {
      girthF *= legCap / need;
      need = legCap;
    }
    final cap = math.min(maxToTorso * torso * girthF, legCap);
    final r = math.max(raw, math.min(need, cap));
    return BodyFit(legFactor: legF, girthFactor: girthF, legRadius: r);
  }

  /// Centro de masa del torso como índice de la columna (con decimales):
  /// cada eslabón pesa según r².
  static double massCenter(List<double> radii) {
    var w = 0.0, m = 0.0;
    for (var i = 0; i < radii.length; i++) {
      final r2 = radii[i] * radii[i];
      w += r2;
      m += r2 * i;
    }
    return w <= 0 ? (radii.length - 1) / 2 : m / w;
  }

  /// Margen del centro de masa a cada par de patas (fracción del tramo
  /// entre hombros y caderas).
  static const massMargin = 0.1;

  /// Los hombros [front] (índice), adelantados si hace falta para que el
  /// centro de masa [com] quede a [massMargin] del tramo detrás de ellos
  /// (con las caderas en [hind]). Nunca antes de [minFront] (detrás de
  /// la cabeza, §4.3.1) ni del 20 % de la columna.
  static double shouldersFor(
    double front,
    double com,
    double hind, {
    double minFront = 0,
  }) {
    final want = (com - massMargin * hind) / (1 - massMargin);
    return math.max(math.min(front, want), math.max(0.2 * hind, minFront));
  }

  /// Dónde cuelga la cadera de una bípeda: bajo el centro de masa (nunca
  /// antes de la mitad de la columna).
  static double bipedHips(List<double> radii) {
    final n = radii.length;
    if (n < 2) return 0;
    return massCenter(radii).clamp((n - 1) * 0.5, (n - 1).toDouble());
  }
}
