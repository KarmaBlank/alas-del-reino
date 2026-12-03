import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

/// La capa de nubes del planeta (`clouds.md`).
///
/// Es la **misma** función que dibuja `assets/materials/clouds.fmat`: aquí
/// se usa para saber si la cámara está dentro de una nube (niebla blanca,
/// sonido amortiguado) y para los tests. Si cambias una, cambia la otra.
///
/// Determinista: depende solo de la posición y del tiempo del mundo (el
/// mismo reloj para todos en multijugador). El viento corre el dibujo.
class CloudField {
  const CloudField({
    required this.seaRadius,
    this.bottom = 50,
    this.top = 170,
    this.coverage = 0.45,
    this.coverageScale = 220,
    this.shapeScale = 28,
    this.seed = 0,
  });

  final double seaRadius;

  /// Alturas de la capa sobre el mar. Es gruesa para que los cúmulos
  /// crezcan como torres y las cimas de las montañas las atraviesen.
  final double bottom, top;

  /// Qué tanto del cielo cubren, de 0 a 1 (0,5 = medio cubierto).
  final double coverage;

  /// Tamaño de las manchas de nubes y de sus "bolitas", en unidades.
  final double coverageScale, shapeScale;

  /// Corre el ruido para que cada semilla tenga sus propias nubes.
  final int seed;

  /// Hacia dónde y qué tan rápido corre el viento (unidades por segundo).
  static final Vector3 wind = Vector3(1.0, 0.0, 0.35);

  double get innerRadius => seaRadius + bottom;
  double get outerRadius => seaRadius + top;

  /// Desplazamiento del ruido según la semilla.
  Vector3 get seedOffset =>
      Vector3((seed % 997) * 13.37, (seed % 787) * 7.71, (seed % 563) * 11.13);

  /// Densidad de nube en [p] (coordenadas del mundo) al tiempo [time]:
  /// 0 aire limpio, 1 nube espesa.
  double density(Vector3 p, double time) {
    final h = p.length - seaRadius;
    if (h <= bottom || h >= top) return 0;
    final q = p + wind * time + seedOffset;
    final c = patch(q);
    if (c <= 0.01) return 0;
    final t = (h - bottom) / (top - bottom);
    final d = cumulus(c, t, fbm3(q / shapeScale));
    if (d <= 0) return 0;
    // Coliflor: bolitas chiquitas talladas en las orillas (el shader las
    // apaga de lejos; aquí siempre es "de cerca").
    final e = noise(q / 7.0 + Vector3.all(3.1));
    return (d - (1 - e) * 0.45 * (1 - 0.5 * d)).clamp(0.0, 1.0);
  }

  /// Qué tan adentro de una mancha de nubes está [q] (0 en el borde o
  /// fuera, 1 en el centro). Manda en qué tan alto crece el cúmulo.
  double patch(Vector3 q) =>
      _smoothstep(1 - coverage, 1 - coverage + 0.2, fbm2(q / coverageScale));

  /// La forma de un cúmulo: un domo que sube más en el centro de la
  /// mancha ([c]) que en la orilla, con la base y la cima abultadas por las
  /// bolitas ([shape]) y huecos por dentro (un racimo de nubecitas). [t] es la altura dentro de la capa (0 base, 1 cima).
  static double cumulus(double c, double t, double shape) {
    // La cima no llega al tope de la capa (si no, se ve cortada plana).
    final topEdge = c * 0.82 - t + (shape - 0.5) * 0.5;
    // Panza curva: baja en el centro de la mancha y sube hacia la orilla.
    // Así las nubes no comparten una base plana, que de lejos y a su
    // altura se ve como una línea recta.
    final baseEdge = t - 0.06 - (1 - c) * 0.4 - (0.5 - shape) * 0.3;
    // Huecos adentro: la nube es un racimo de nubecitas, no un bloque.
    final gaps = _smoothstep(0.42, 0.54, shape);
    return (math.min(topEdge, baseEdge) * 6).clamp(0.0, 1.0) *
        _smoothstep(1, 0.9, t) *
        (c * 5).clamp(0.0, 1.0) *
        gaps;
  }

  /// Cuánta nube hay en [q] (ya corrido por el viento) a la altura [h],
  /// sin las bolitas: lo barato, para sombras.
  double coverageAt(Vector3 q, double h) {
    final t = (h - bottom) / (top - bottom);
    final c = patch(q);
    return c * _smoothstep(c + 0.12, c - 0.08, t);
  }

  // --- Ruido idéntico al del shader -------------------------------------

  /// Hash 3D → [0, 1) sin senos (estable en GPU con números grandes).
  static double hash(double x, double y, double z) {
    var px = _fract(x * 0.1031), py = _fract(y * 0.1031);
    var pz = _fract(z * 0.1031);
    final d = px * (pz + 31.32) + py * (py + 31.32) + pz * (px + 31.32);
    px += d;
    py += d;
    pz += d;
    return _fract((px + py) * pz);
  }

  /// Ruido de valor 3D suave en [0, 1].
  static double noise(Vector3 p) {
    final ix = p.x.floorToDouble(), iy = p.y.floorToDouble();
    final iz = p.z.floorToDouble();
    var fx = p.x - ix, fy = p.y - iy, fz = p.z - iz;
    fx = fx * fx * (3 - 2 * fx);
    fy = fy * fy * (3 - 2 * fy);
    fz = fz * fz * (3 - 2 * fz);
    double h(double a, double b, double c) => hash(ix + a, iy + b, iz + c);
    final x00 = _mix(h(0, 0, 0), h(1, 0, 0), fx);
    final x10 = _mix(h(0, 1, 0), h(1, 1, 0), fx);
    final x01 = _mix(h(0, 0, 1), h(1, 0, 1), fx);
    final x11 = _mix(h(0, 1, 1), h(1, 1, 1), fx);
    return _mix(_mix(x00, x10, fy), _mix(x01, x11, fy), fz);
  }

  /// Dos octavas (la cobertura).
  static double fbm2(Vector3 p) =>
      (noise(p) * 0.65 + noise(p * 2.03 + Vector3.all(17.1)) * 0.35);

  /// Tres octavas (la forma de las bolitas).
  static double fbm3(Vector3 p) =>
      noise(p) * 0.55 +
      noise(p * 2.07 + Vector3.all(5.3)) * 0.3 +
      noise(p * 4.11 + Vector3.all(11.7)) * 0.15;

  static double _fract(double x) => x - x.floorToDouble();
  static double _mix(double a, double b, double t) => a + (b - a) * t;

  static double _smoothstep(double e0, double e1, double x) {
    final t = ((x - e0) / (e1 - e0)).clamp(0.0, 1.0);
    return t * t * (3 - 2 * t);
  }
}

/// El rastro del viajero por las nubes: las últimas posiciones por donde
/// pasó dentro de la capa. Cerca de ellas la nube se abre y el hueco se
/// cierra solo en [heal] segundos (`clouds.md` §4).
class CloudTrail {
  CloudTrail({this.capacity = 8, this.spacing = 2.5, this.heal = 8});

  final int capacity;

  /// Distancia mínima entre dos puntos guardados.
  final double spacing;

  /// Cuánto tarda en cerrarse el hueco.
  final double heal;

  final List<({Vector3 position, double time})> _points = [];

  /// Anota la posición si está en la capa y se movió lo bastante.
  void record(Vector3 position, double time, CloudField field) {
    final h = position.length - field.seaRadius;
    if (h < field.bottom - 4 || h > field.top + 4) return;
    if (_points.isNotEmpty &&
        _points.last.position.distanceTo(position) < spacing) {
      return;
    }
    _points.add((position: position.clone(), time: time));
    if (_points.length > capacity) _points.removeAt(0);
  }

  /// Los puntos con su fuerza (1 recién pasado, 0 ya cerrado), del más
  /// viejo al más nuevo. Siempre [capacity] elementos (los vacíos con
  /// fuerza 0).
  List<Vector4> active(double time) {
    final out = <Vector4>[];
    for (final p in _points) {
      final strength = 1 - ((time - p.time) / heal).clamp(0.0, 1.0);
      out.add(Vector4(p.position.x, p.position.y, p.position.z, strength));
    }
    while (out.length < capacity) {
      out.insert(0, Vector4.zero());
    }
    return out;
  }

  /// Radio del hueco que abre el viajero, según la fuerza.
  static double radius(double strength) => 6.5 * math.sqrt(strength);
}
