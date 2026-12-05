import 'dart:math' as math;

import 'flight_state.dart';

/// Decide si el viajero que cae va como paracaidista o en una caída
/// normal (`loop_criaturas.md` §14): la pose de paracaídas solo aparece
/// cuando ya cayó más de [skydiveDrop] desde lo más alto de la caída. Un
/// salto o bajar de una loma es una caída normal.
///
/// Solo mira la posición, así sirve igual para el jugador local y para
/// los demás en coop (no hace falta mandar nada nuevo por la red).
class FallPose {
  FallPose({this.skydiveDrop = 3});

  /// Metros (u) de caída desde el punto más alto para pasar a paracaídas.
  final double skydiveDrop;

  /// Radio (distancia al centro del planeta) más alto de esta caída.
  double _peak = 0;
  bool _wasFalling = false;

  /// Cuánto lleva cayendo desde lo más alto (u).
  double drop = 0;

  /// Si va como paracaidista. Una vez que entra, sigue hasta tocar suelo
  /// o agua (no parpadea si sube un poco con una ráfaga).
  bool skydiving = false;

  /// Lo llama la vista cada cuadro con el estado del viajero. [riding]:
  /// va montado (no cae).
  void update(FlightState s, {bool riding = false}) {
    final falling = s.isFalling && !riding;
    final r = s.position.length;
    if (!falling) {
      _wasFalling = false;
      drop = 0;
      skydiving = false;
      return;
    }
    if (!_wasFalling) {
      _wasFalling = true;
      _peak = r;
    }
    _peak = math.max(_peak, r);
    drop = _peak - r;
    if (drop > skydiveDrop) skydiving = true;
  }
}
