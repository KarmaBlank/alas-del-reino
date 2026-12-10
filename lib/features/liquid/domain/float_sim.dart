import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

/// Lo que un objeto que flota pregunta del agua (`water.md` §12.11). La
/// implementa el controlador del agua con las celdas y el agua natural;
/// las pruebas usan una de juguete.
abstract interface class FloatWater {
  /// El radio de la superficie del agua en la dirección [unitDirection]
  /// (celdas o natural), o null si ahí no hay agua.
  double? surface(Vector3 unitDirection);

  /// El radio del fondo (donde se apoya lo que se hunde).
  double floor(Vector3 unitDirection);

  /// La velocidad del agua en [position] (u/s, tangente al planeta).
  Vector3 current(Vector3 position);
}

/// Un objeto en el agua: flota en la superficie y lo arrastra la
/// corriente, o se hunde despacio hasta el fondo (`water.md` §12.11).
class FloatBody {
  FloatBody(this.id, Vector3 position, {required this.floats})
      : position = position.clone();

  /// La clave del objeto (el id del suelto): fija la fase del mecerse.
  final int id;

  /// Si flota (madera, hojas, comida) o se hunde (piedra, metal).
  final bool floats;

  Vector3 position;
  Vector3 velocity = Vector3.zero();

  /// Ya llegó al fondo (se hunde y queda quieto ahí).
  bool resting = false;

  Map<String, Object?> toJson() => {
        'i': id,
        'f': floats,
        'p': [position.x, position.y, position.z],
        'v': [velocity.x, velocity.y, velocity.z],
        'r': resting,
      };

  static FloatBody? fromJson(Map<String, Object?> j) {
    final i = j['i'], p = j['p'], v = j['v'];
    if (i is! num || p is! List || p.length < 3) return null;
    double at(List l, int k) => (l[k] as num).toDouble();
    final b = FloatBody(i.toInt(), Vector3(at(p, 0), at(p, 1), at(p, 2)),
        floats: j['f'] != false);
    if (v is List && v.length >= 3) {
      b.velocity = Vector3(at(v, 0), at(v, 1), at(v, 2));
    }
    b.resting = j['r'] == true;
    return b;
  }
}

/// Las reglas de flotar (`water.md` §12.11). Dart puro, a paso fijo
/// ([hz], el mismo de `LiquidSim`): con el mismo agua da lo mismo en
/// todas las PCs.
abstract final class FloatRules {
  /// Pasos por segundo.
  static const hz = 10;

  /// Cuánto se acerca la velocidad a la del agua por paso (0..1).
  static const follow = 0.3;

  /// En agua quieta se frena (por paso).
  static const drag = 0.75;

  /// Tope de velocidad (u/s).
  static const maxSpeed = 1.6;

  /// Lo que se hunde baja a esto (u/s).
  static const sinkSpeed = 0.35;

  /// Mecerse (solo se dibuja): alto (u), vueltas por segundo.
  static const bobHeight = 0.012, bobHz = 0.55;

  /// Lo que cuelga bajo la superficie lo que flota (u).
  static const draft = 0.01;

  /// Lo que se hunde: piedra, metal, conchas y cristal.
  static const sinkers = {
    'piedra',
    'pedernal',
    'cristal',
    'concha',
    'hacha_piedra',
    'espada',
    'espada_escudo',
    'mandoble',
    'maza',
    'catalejo',
  };

  /// Si el objeto [item] flota.
  static bool floats(String item) =>
      !sinkers.contains(item) && !item.contains('piedra');

  /// Un paso de 1/[hz] s. false: salió del agua (quedó en la orilla o el
  /// agua se secó) y vuelve a ser un objeto suelto que cae.
  static bool step(FloatBody b, FloatWater water) {
    const dt = 1 / hz;
    final dir = b.position.normalized();
    final top = water.surface(dir);
    if (top == null) return false;
    if (!b.floats) {
      // Se hunde: baja despacio, sin corriente, hasta el fondo.
      final bottom = water.floor(dir);
      final r = b.position.length;
      if (r <= bottom + 1e-4) {
        b.resting = true;
        b.velocity.setZero();
        return true;
      }
      b.velocity.setZero();
      b.position.setFrom(dir * math.max(bottom, r - sinkSpeed * dt));
      return true;
    }
    final want = water.current(b.position);
    if (want.length2 < 1e-6) {
      b.velocity.scale(drag);
    } else {
      b.velocity += (want - b.velocity) * follow;
    }
    // Siempre tangente al planeta y con tope.
    b.velocity.addScaled(dir, -b.velocity.dot(dir));
    final s = b.velocity.length;
    if (s > maxSpeed) b.velocity.scale(maxSpeed / s);
    if (s < 1e-4) b.velocity.setZero();
    final next = b.position + b.velocity * dt;
    final nd = next.normalized();
    final nextTop = water.surface(nd);
    if (nextTop == null) {
      // La orilla lo frena: se queda donde está (y se mece).
      b.velocity.setZero();
      b.position.setFrom(dir * (top - draft));
      return true;
    }
    b.position.setFrom(nd * (nextTop - draft));
    return true;
  }

  /// Cuánto sube y baja al mecerse a la hora [time] (solo se dibuja; no
  /// cambia la posición que se guarda ni se comparte).
  static double bob(int id, double time) {
    final phase = ((id * 2654435761) & 0xffff) / 0xffff;
    return bobHeight * math.sin(2 * math.pi * (bobHz * time + phase));
  }
}
