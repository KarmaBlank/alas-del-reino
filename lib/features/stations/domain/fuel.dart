import '../../inventory/domain/recipes.dart';

/// El combustible del horno, agnóstico (`progresion_y_automatizacion.md`
/// §2): sirve cualquier objeto con valor de combustible. Una unidad del
/// horno cuesta [needOf] de calor; lo que sobra de un objeto queda como
/// calor en la estación para la unidad siguiente (nada se pierde).
abstract final class Fuel {
  /// Calor de cada objeto, en «maderas». El orden es el de pago: primero
  /// lo que solo sirve para quemar, la madera y lo chico al final.
  static const values = <String, double>{
    'carbon_mineral': 4,
    'carbon': 2,
    'madera': 1,
    'resina': 0.5,
    'palo': 0.25,
  };

  static double valueOf(String id) => values[id] ?? 0;
  static bool isFuel(String id) => values.containsKey(id);

  /// El calor que pide una unidad de [r]: 1 en el horno si la receta no
  /// dice (el carbón vegetal pide 0: la madera se quema a sí misma).
  static double needOf(Recipe r) =>
      r.fuel ?? (r.station == Station.kiln ? 1 : 0);

  /// Los objetos de [have] que cubren [need] de calor, en el orden de
  /// [values], de a uno: lo que se toma y el calor que da. null si no
  /// alcanza.
  static ({Map<String, int> take, double heat})? cover(
    double need,
    Map<String, int> have,
  ) {
    final take = <String, int>{};
    var heat = 0.0;
    for (final e in values.entries) {
      var n = have[e.key] ?? 0;
      while (heat < need - 1e-9 && n > 0) {
        heat += e.value;
        n--;
        take[e.key] = (take[e.key] ?? 0) + 1;
      }
    }
    return heat < need - 1e-9 ? null : (take: take, heat: heat);
  }

  /// Lo que se adelanta de la mochila [inv] para [units] unidades de [r]
  /// (además de los ingredientes): el combustible justo, en el orden.
  static Map<String, int> advance(Recipe r, int units, Map<String, int> inv) {
    final need = needOf(r) * units;
    if (need <= 0) return const {};
    final free = <String, int>{
      for (final e in inv.entries)
        if (isFuel(e.key)) e.key: e.value - (r.ingredients[e.key] ?? 0) * units,
    };
    final take = <String, int>{};
    var heat = 0.0;
    for (final e in values.entries) {
      var n = free[e.key] ?? 0;
      while (heat < need - 1e-9 && n > 0) {
        heat += e.value;
        n--;
        take[e.key] = (take[e.key] ?? 0) + 1;
      }
    }
    return take;
  }
}
