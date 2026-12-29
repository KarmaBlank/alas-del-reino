import 'dart:math' as math;

import '../../building/domain/pieces.dart';
import '../../inventory/domain/recipes.dart';
import '../../stations/domain/station_state.dart';

/// Qué papel juega una pieza en la red (`energia_y_maquinas.md` §3–§5).
enum EnergyRole { boiler, mill, wheel, post, drill, station, tower }

/// Los números de la energía (`energia_y_maquinas.md`). Dart puro.
abstract final class EnergyRules {
  /// Lo más que dan un molino y una rueda (pulsos).
  static const millMax = 6.0, wheelMax = 5.0, boilerOutput = 4.0;

  /// Segundos de fuego de cada combustible con la caldera a tope, cuánto
  /// le cabe y cuántos se echan de una vez.
  static const fuel = <String, double>{
    'carbon_mineral': 30,
    'carbon': 25,
    'madera': 20,
    'resina': 10,
    'palo': 5,
  };
  static const fireMax = 300.0, handful = 5;

  /// Lo que toma sola de los cofres: la madera es de quien construye.
  static const autoFuel = ['carbon_mineral', 'carbon'];

  /// Un tramo de hilo: lo más largo (u), cuántas u rinde un hilo y a cuánto
  /// se suelta la punta que llevas.
  static const maxSpan = 18.0, perThread = 6.0, dropSpan = 36.0;

  /// El tramo más largo si una punta va a un poste de hierro (§5.2).
  static const ironSpan = 30.0;

  /// Una máquina forzada (§5.1): cuánto más rápido va y cuánto más pide.
  static const forcedSpeed = 2.0, forcedDemand = 3.0;
  static const forceItem = 'cristal';

  static bool canForce(EnergyRole? r) =>
      r == EnergyRole.drill || r == EnergyRole.station;

  /// Hasta dónde se ata con la mano (u).
  static const tieReach = 3.0;

  /// Dos molinos más cerca que esto se tapan (u).
  static const millGap = 6.0;

  /// Segundos por unidad de mena con toda la fuerza, y taladros por veta y
  /// por obra.
  static const drillSeconds = 12.0, drillsPerVein = 3, drillsPerBase = 24;

  /// Del borde de la veta al taladro (u).
  static const drillReach = 1.6;

  /// Cada cuánto se revisa la fuerza (s).
  static const checkEvery = 0.25;

  static EnergyRole? roleOf(String type) => switch (type) {
        Pieces.caldera => EnergyRole.boiler,
        Pieces.corazonTorre => EnergyRole.tower,
        Pieces.molino => EnergyRole.mill,
        Pieces.ruedaAgua => EnergyRole.wheel,
        Pieces.posteHilo || Pieces.posteHierro => EnergyRole.post,
        Pieces.taladro => EnergyRole.drill,
        _ => switch (StationRules.ofPiece(type)) {
            null || Station.woodpile => null,
            _ => EnergyRole.station,
          },
      };

  static bool isSource(EnergyRole? r) =>
      r == EnergyRole.boiler || r == EnergyRole.mill || r == EnergyRole.wheel;

  /// Cuántos hilos aguanta una pieza.
  static int maxTies(String type) => type == Pieces.posteHierro
      ? 10
      : roleOf(type) == EnergyRole.post
          ? 6
          : 4;

  /// Lo más que mide un tramo entre dos piezas.
  static double spanOf(String a, String b) =>
      a == Pieces.posteHierro || b == Pieces.posteHierro ? ironSpan : maxSpan;

  /// Lo que pide trabajando (pulsos).
  static double demandOf(EnergyRole r) => switch (r) {
        EnergyRole.drill => 2,
        EnergyRole.station => 1,
        // Mientras sube (`obras_grandes.md` §3).
        EnergyRole.tower => 6,
        _ => 0,
      };

  /// Hilos que cuesta un tramo de [length] u.
  static int costOf(double length) =>
      math.max(1, (length / perThread - 1e-9).ceil());

  static double _half(double v) => (v * 2).round() / 2;

  /// Lo que da un molino en un sitio que está [above] u sobre el promedio
  /// de su alrededor, en la costa o no, con [neighbours] molinos pegados.
  /// No depende del clima.
  static double millOutput(double above,
      {bool coast = false, int neighbours = 0}) {
    final v = 3 + (above > 0 ? above / 5 : above / 7.5) + (coast ? 1.5 : 0);
    return _half(v.clamp(1.0, millMax) * _crowd(neighbours));
  }

  /// Sobre algo que viaja: el lomo de un titán o una balsa.
  static double movingMill({required bool raft, int neighbours = 0}) =>
      _half((raft ? 4.0 : millMax) * _crowd(neighbours));

  static double _crowd(int n) => math.max(0.4, 1 - 0.25 * n);

  /// Lo que da una rueda en una corriente de [speed] u/s.
  static double wheelOutput(double speed) =>
      _half(wheelMax * (speed / 0.9).clamp(0.0, 1.0));

  /// Cuánto cuelga en el medio un tramo de [length] u; [tight]: de un
  /// poste de hierro.
  static double sagOf(double length, {bool tight = false}) =>
      0.05 * length + (tight ? 0 : 0.0035 * length * length);
}
