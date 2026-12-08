import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

import 'weapons.dart';

/// Lo que hace un brazo: a dónde va la mano y, si lleva algo, hacia dónde
/// apunta (−Y del objeto, [along]) y su lado ancho (+X, [wide]). Todo en
/// el espacio del tronco del modelo del viajero (+Z adelante, +Y arriba,
/// +X a la izquierda; unidades del modelo, `TravelerModel`).
typedef ArmGoal = ({Vector3 hand, Vector3? along, Vector3? wide});

/// Los brazos del viajero en 3.ª persona con el arma (`combate.md` §17.9),
/// Dart puro: la derecha sigue la pose del golpe de la vista de 1.ª
/// persona; la izquierda, el escudo, el pomo del mandoble, el arco o la
/// mano de hechizos. El tronco gira con el golpe y de lado al tensar.
abstract final class BodyArms {
  /// Los hombros (derecho e izquierdo) en el tronco.
  static final Vector3 rightShoulder = Vector3(-0.04, 0.072, 0),
      leftShoulder = Vector3(0.04, 0.072, 0);

  /// La mano del arma en guardia: delante del pecho, a la derecha.
  static final Vector3 guard = Vector3(-0.034, 0.058, 0.06);

  /// Cuánto se mueve la mano del cuerpo por cada u que se mueve en la
  /// vista (la vista es más grande y está más cerca de la cámara).
  static const viewToBody = 0.35;

  /// Hacia dónde sale el codo (abajo, afuera y un poco atrás).
  static final Vector3 rightPole = Vector3(-1, -1, -0.5),
      leftPole = Vector3(1, -1, -0.5);

  /// La mejilla (a donde llega la cuerda a tope).
  static final Vector3 cheek = Vector3(-0.012, 0.118, 0.035);

  /// Pasa de los ejes de la cámara (x derecha) a los del modelo (+X
  /// izquierda).
  static Vector3 fromView(Vector3 v) => Vector3(-v.x, v.y, v.z);

  /// Giro del tronco (rad, en Y): con el tajo; tensando, de lado.
  static double twist(WeaponKind kind, {double yaw = 0, double off = 0}) =>
      switch (kind) {
        WeaponKind.bow => -0.45 * off.clamp(0.0, 1.0),
        WeaponKind.caster => 0,
        _ => (0.3 * yaw).clamp(-0.5, 0.5),
      };

  /// La mano derecha con el arma: [viewHand] es el corrimiento de la mano
  /// en la vista desde su guardia y [viewBlade], la dirección de la hoja
  /// (ejes de la cámara).
  static ArmGoal right(Vector3 viewHand, Vector3 viewBlade) {
    final along = fromView(viewBlade)..normalize();
    final hand = guard + fromView(viewHand) * viewToBody;
    return (hand: hand, along: along, wide: _wide(along));
  }

  /// El lado ancho de la hoja: horizontal, de canto al golpe.
  static Vector3 _wide(Vector3 along) {
    final w = Vector3(0, 1, 0).cross(along);
    return w.length2 > 1e-8 ? (w..normalize()) : Vector3(1, 0, 0);
  }

  /// La dirección de la mira en el tronco: al frente, bajando [pitch]
  /// (+ abajo) y sin el giro [twist] del tronco.
  static Vector3 aim(double pitch, double twist) {
    final p = pitch.clamp(-0.8, 0.8);
    final a = Vector3(0, -math.sin(p), math.cos(p));
    // El tronco giró [twist]: la mira, en su espacio, gira al revés.
    final c = math.cos(-twist), s = math.sin(-twist);
    return Vector3(a.x * c + a.z * s, a.y, -a.x * s + a.z * c)..normalize();
  }

  /// El arco (§17.3): la izquierda tendida hacia la mira con el arco de
  /// pie (la curva hacia afuera) y la derecha de la cuerda a la mejilla
  /// según la tensión [draw].
  static (ArmGoal, ArmGoal) bow(Vector3 aim, double draw) {
    final left = leftShoulder + aim * 0.086 + Vector3(-0.012, 0, 0);
    // La cuerda en reposo, detrás del agarre (§18.17).
    final nock = left - aim * bowBrace;
    final k = draw.clamp(0.0, 1.0);
    final right = nock + (cheek - nock) * k;
    // El arco casi vertical, un poco inclinado hacia la derecha.
    final down = Vector3(0.18, -1, 0)..normalize();
    return (
      (hand: right, along: null, wide: null),
      (hand: left, along: down, wide: aim.clone()),
    );
  }

  /// Cuánto queda la cuerda detrás del agarre (el hondo de la curva de la
  /// malla del arco, `ResourceMeshes.bowDepth`).
  static const bowBrace = 0.022;

  /// La izquierda según la clase del arma. [right]: la mano del arma (el
  /// mandoble se toma debajo de ella); [off]: el escudo arriba o la carga
  /// del hechizo (0–1). Null: la izquierda queda como la anima el paso.
  static ArmGoal? left(WeaponKind kind, ArmGoal right, double off) {
    final k = off.clamp(0.0, 1.0);
    switch (kind) {
      case WeaponKind.shield:
        // El escudo de frente, más alto y adelante al cubrirse.
        final hand = Vector3(0.03, 0.045, 0.05) +
            (Vector3(0.008, 0.095, 0.068) - Vector3(0.03, 0.045, 0.05)) * k;
        return (hand: hand, along: Vector3(0, -1, 0), wide: Vector3(1, 0, 0));
      case WeaponKind.twoHand:
        // Las dos manos en el mango: la izquierda, del lado del pomo.
        final along = right.along ?? Vector3(0, 1, 0);
        return (hand: right.hand - along * 0.022, along: null, wide: null);
      case WeaponKind.caster:
        // La palma al frente con la luz al cargar.
        final hand = Vector3(0.035, 0.03, 0.03) +
            (Vector3(0.012, 0.085, 0.075) - Vector3(0.035, 0.03, 0.03)) * k;
        return (hand: hand, along: null, wide: null);
      case WeaponKind.oneHand:
      case WeaponKind.bow:
        return null;
    }
  }
}
