import '../../cooking/domain/cooking.dart';
import 'creature_family.dart';
import 'tame_diet.dart';
import 'trust.dart';

/// Dar de comer con el clic (`criaturas.md` §17.10.4): con bayas o pez en
/// la mano y fuera de una pelea, el clic se lo da a la criatura de al
/// lado, a pie, nadando o montado; nunca le pega.
abstract final class FoodClick {
  /// La compañera recibe la comida a pie solo si está a menos de esto (u)
  /// y más cerca que la salvaje (§17.4).
  static const companionReach = 3.0;

  /// La comida que se le puede dar a una criatura con [held] en la mano
  /// (bayas, peces, cosecha: `TameDiet.foodOf`, §17.12).
  static Food? of(String? held) => TameDiet.foodOf(held);

  /// Si el clic es para dar de comer y no de la pelea: comida en la mano
  /// y sin pelea en curso ([inFight]). Montado o nadando da igual.
  static bool feeds(String? held, {required bool inFight}) =>
      !inFight && (of(held) != null || isDish(held));

  /// Un plato (`progreso_doma.md` §4).
  static bool isDish(String? held) =>
      held != null && Dishes.ofItem(held) != null;

  /// A quién va la comida: el índice en [wildGaps] (distancia de cada
  /// salvaje a ti, del borde del cuerpo) de la más cercana a menos de
  /// [TrustRules.feedReach]; -1 para la compañera de afuera (a
  /// [companionDistance] de ti); null si nadie.
  ///
  /// Montado ([riding]) la compañera es la montura que llevas debajo: la
  /// comida va a la salvaje si hay alguna a tiro (antes se la comía la
  /// montura, que siempre está a menos de 3 u).
  static int? target(
    List<double> wildGaps, {
    double? companionDistance,
    bool riding = false,
  }) {
    int? best;
    var bd = TrustRules.feedReach;
    for (var i = 0; i < wildGaps.length; i++) {
      if (wildGaps[i] < bd) {
        bd = wildGaps[i];
        best = i;
      }
    }
    final c = companionDistance;
    if (c == null) return best;
    if (riding) return best ?? (c < companionReach ? -1 : null);
    return c < (bd < companionReach ? bd : companionReach) ? -1 : best;
  }
}
