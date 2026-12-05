import 'package:vector_math/vector_math.dart';

/// Por dónde pasó el viajero sobre la hierba (`grass.md` §3): detrás de él
/// queda doblada y se levanta sola en [recover] segundos.
class GrassTrail {
  GrassTrail({this.capacity = 8, this.spacing = 0.12, this.recover = 1.2});

  final int capacity;

  /// Distancia mínima entre dos puntos guardados.
  final double spacing;

  /// Cuánto tarda en levantarse.
  final double recover;

  final List<({Vector3 position, double time})> _points = [];

  /// Anota la posición si el viajero está sobre la hierba ([touching]) y se
  /// movió lo bastante.
  void record(Vector3 position, double time, {required bool touching}) {
    if (!touching) return;
    if (_points.isNotEmpty &&
        _points.last.position.distanceTo(position) < spacing) {
      return;
    }
    _points.add((position: position.clone(), time: time));
    if (_points.length > capacity) _points.removeAt(0);
  }

  /// Los puntos con su fuerza (1 recién pisado, 0 ya levantada), siempre
  /// [capacity] elementos (los vacíos con fuerza 0). La hierba se levanta
  /// como un resorte: rápido al principio, suave al final.
  List<Vector4> active(double time) {
    final out = <Vector4>[];
    for (final p in _points) {
      final age = ((time - p.time) / recover).clamp(0.0, 1.0);
      final strength = (1 - age) * (1 - age);
      out.add(Vector4(p.position.x, p.position.y, p.position.z, strength));
    }
    while (out.length < capacity) {
      out.insert(0, Vector4.zero());
    }
    return out;
  }
}
