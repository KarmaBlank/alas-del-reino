import 'dart:math' as math;

import 'animal_rig.dart' show PartPose;

/// Las piezas y la animación de la fauna de ambiente (`pesca_y_cocina.md`
/// §13.5): gorrión, pato y mariposa. Mismo marco que [AnimalRig]: x
/// derecha, y arriba, z adelante, en u. Las piezas de detalle (patas,
/// pico) van al final para poder no dibujarlas lejos.
abstract final class AmbientRig {
  static const sparrowParts = 9, sparrowDetail = 3;
  static const duckParts = 9, duckDetail = 1;
  static const butterflyParts = 5;

  static void _set(PartPose o, double x, double y, double z,
      {double yaw = 0,
      double pitch = 0,
      double roll = 0,
      required double sx,
      required double sy,
      required double sz,
      int slot = 0}) {
    o
      ..x = x
      ..y = y
      ..z = z
      ..yaw = yaw
      ..pitch = pitch
      ..roll = roll
      ..sx = sx
      ..sy = sy
      ..sz = sz
      ..slot = slot;
  }

  /// Un ala: pivote en el hombro ([side] +1 derecha, −1 izquierda), gira
  /// en Z [angle] (+ sube la punta) y se pliega hacia atrás con [fold]
  /// (0 abierta, 1 pegada al cuerpo).
  static void _wing(PartPose o, double len, double side, double px, double py,
      double pz, double span, double angle, double fold,
      {required double rx, required double ry, required double rz,
      int slot = 0}) {
    final a = angle * side;
    final reach = span * (1 - 0.85 * fold);
    final c = math.cos(a), s = math.sin(a);
    // Plegada: corre hacia atrás a lo largo del cuerpo.
    final yaw = -side * fold * 1.25;
    final ox = reach * c * side, oy = reach * s * side;
    _set(o, (px * side + ox) * len, (py + oy) * len, (pz - fold * 0.12) * len,
        yaw: yaw,
        roll: a,
        sx: rx * len * (1 - 0.3 * fold),
        sy: ry * len,
        sz: rz * len,
        slot: slot);
  }

  /// Gorrión: [wing] valor del resorte del ala (0–1, con rebote), [flyK]
  /// 0 posado – 1 en el aire, [peck] picoteo (0–1), [hop] salto (0–1,
  /// −1 quieto), [t] reloj. Colores: 0 lomo, 1 pecho, 2 pico y patas,
  /// 3 cabeza.
  static void sparrowPose(double len, double wing, double flyK, double peck,
      double hop, double t, List<PartPose> out) {
    final breath = 1 + 0.03 * math.sin(t * 6);
    // Al saltar se agacha antes y estira al caer.
    final squash = hop >= 0 ? 1 - 0.12 * math.sin(hop * math.pi * 2) : 1.0;
    final look = (1 - flyK) * 0.6 * math.sin(t * 1.3) *
        (math.sin(t * 0.47) > 0 ? 1 : 0);
    _set(out[0], 0, 0.28 * len * squash, 0,
        pitch: -0.15 * (1 - flyK),
        sx: 0.18 * len * breath,
        sy: 0.17 * len * breath * squash,
        sz: 0.3 * len);
    _set(out[1], 0, 0.24 * len * squash, 0.04 * len,
        sx: 0.14 * len * breath, sy: 0.13 * len, sz: 0.22 * len, slot: 1);
    // Cabeza: pivote en el cuello; picotea y mira a los lados.
    final hp = peck * 1.1 - flyK * 0.25;
    final hc = math.cos(hp), hs = math.sin(hp);
    final cy = math.cos(look), sy = math.sin(look);
    double hx(double ox, double oz) => ox * cy + oz * sy;
    double hz(double ox, double oz) => -ox * sy + oz * cy;
    // Desplazamientos de la cabeza y el pico desde el cuello.
    final headY = 0.04 * hc - 0.08 * hs, headZ = 0.04 * hs + 0.08 * hc;
    final beakY = 0.02 * hc - 0.22 * hs, beakZ = 0.02 * hs + 0.22 * hc;
    const ny = 0.38, nz = 0.18;
    _set(out[2], hx(0, headZ) * len, (ny * squash + headY) * len,
        (nz + hz(0, headZ)) * len,
        yaw: look,
        pitch: hp,
        sx: 0.13 * len,
        sy: 0.13 * len,
        sz: 0.14 * len,
        slot: 3);
    // Cola: se mueve sola y se abre al frenar.
    final tp = -0.35 + 0.15 * math.sin(t * 2.3) - flyK * 0.25;
    _set(out[3], 0, (0.3 + 0.15 * math.sin(-tp)) * len,
        (-0.25 - 0.15 * math.cos(tp)) * len,
        pitch: tp,
        sx: 0.07 * len * (1 + flyK * 0.6),
        sy: 0.02 * len,
        sz: 0.18 * len);
    final angle = (wing - 0.55) * 1.9;
    final fold = 1 - flyK;
    final wa = angle * flyK + (-1.2) * fold;
    for (var i = 0; i < 2; i++) {
      final side = i == 0 ? 1.0 : -1.0;
      _wing(out[4 + i], len, side, 0.1, 0.34, 0.02, 0.2, wa, fold,
          rx: 0.22, ry: 0.025, rz: 0.13);
    }
    // Detalle: pico y patas (recogidas al volar).
    _set(out[6], hx(0, beakZ) * len, (ny * squash + beakY) * len,
        (nz + hz(0, beakZ)) * len,
        yaw: look,
        pitch: hp,
        sx: 0.03 * len,
        sy: 0.03 * len,
        sz: 0.07 * len,
        slot: 2);
    for (var i = 0; i < 2; i++) {
      final side = i == 0 ? 1.0 : -1.0;
      final tuck = flyK;
      _set(out[7 + i], side * 0.05 * len,
          (0.14 * squash - 0.07 * (1 - 0.5 * tuck)) * len,
          -0.03 * tuck * len,
          pitch: 1.2 * tuck,
          sx: 0.015 * len,
          sy: 0.08 * len * (1 - 0.4 * tuck),
          sz: 0.015 * len,
          slot: 2);
    }
  }

  /// Pato sobre el agua (origen en la línea del agua): [wing] resorte del
  /// ala, [flyK] 0 nadando – 1 volando, [sleepK] cabeza bajo el ala,
  /// [paddle] fase del paleo, [t] reloj. Colores: 0 cuerpo, 1 pecho,
  /// 2 cabeza y cuello, 3 pico.
  static void duckPose(double len, double wing, double flyK, double sleepK,
      double paddle, double t, List<PartPose> out) {
    final breath = 1 + 0.02 * math.sin(t * (sleepK > 0.5 ? 1.5 : 2.5));
    final sway = math.sin(paddle) * 0.04 * (1 - flyK);
    _set(out[0], 0, 0.12 * len, 0,
        roll: sway,
        sx: 0.2 * len * breath,
        sy: 0.15 * len * breath,
        sz: 0.36 * len);
    _set(out[1], 0, 0.14 * len, 0.2 * len,
        sx: 0.15 * len, sy: 0.14 * len, sz: 0.15 * len, slot: 1);
    // Cola arriba, que se menea.
    final wag = math.sin(t * 3.1) * 0.25 *
        (math.sin(t * 0.37) > 0.6 ? 1 : 0) *
        (1 - sleepK);
    _set(out[2], 0, 0.18 * len, -0.36 * len,
        yaw: wag,
        pitch: -0.35,
        sx: 0.08 * len,
        sy: 0.035 * len,
        sz: 0.12 * len);
    // Cuello y cabeza: cabecean al nadar, miran alrededor, y al dormir la
    // cabeza se va atrás, sobre el lomo, bajo el ala.
    final nod = math.sin(paddle * 0.5) * 0.08 * (1 - flyK) * (1 - sleepK);
    final look = 0.5 * math.sin(t * 0.6 + 1.3) * (1 - sleepK) * (1 - flyK) +
        sleepK * 2.6;
    final stretch = flyK * 0.6; // volando, cuello estirado adelante
    final hp = nod + stretch + sleepK * 0.5;
    final cy = math.cos(look), sy = math.sin(look);
    final hc = math.cos(hp), hs = math.sin(hp);
    const px = 0.0, py = 0.2, pz = 0.25;
    void neckPart(PartPose o, double oy, double oz, double rx, double ry,
        double rz, int slot) {
      final y = oy * hc - oz * hs, z = oy * hs + oz * hc;
      final scaleY = 1 - 0.45 * sleepK;
      o
        ..x = (px + z * sy) * len
        ..y = (py + y * scaleY - sleepK * 0.03) * len
        ..z = (pz + z * cy - sleepK * 0.12) * len
        ..yaw = look
        ..pitch = hp
        ..roll = 0
        ..sx = rx * len
        ..sy = ry * len
        ..sz = rz * len
        ..slot = slot;
    }

    neckPart(out[3], 0.1, 0.02, 0.06, 0.12, 0.06, 2);
    neckPart(out[4], 0.24, 0.06, 0.09, 0.085, 0.11, 2);
    final angle = (wing - 0.55) * 1.8;
    final fold = 1 - flyK;
    final wa = angle * flyK + 0.25 * fold;
    for (var i = 0; i < 2; i++) {
      final side = i == 0 ? 1.0 : -1.0;
      // Dormido, un ala se abre un poco para tapar la cabeza.
      final cover = sleepK * (side > 0 ? 0.15 : 0);
      _wing(out[5 + i], len, side, 0.12, 0.2 + cover, 0.0, 0.24, wa, fold,
          rx: 0.26, ry: 0.025, rz: 0.15);
    }
    // Patas: solo se ven al volar, recogidas atrás.
    _set(out[7], 0, (0.06 - 0.2 * (1 - flyK)) * len, -0.15 * len,
        pitch: 1.3,
        sx: 0.05 * len * flyK,
        sy: 0.1 * len * flyK,
        sz: 0.02 * len * flyK,
        slot: 3);
    // Detalle: el pico.
    neckPart(out[8], 0.22, 0.2, 0.05, 0.02, 0.08, 3);
  }

  /// Mariposa: [flap] fase del aleteo, [resting] posada (abre y cierra
  /// despacio). Colores: 0 alas, 1 cuerpo.
  static void butterflyPose(
      double len, double flap, bool resting, List<PartPose> out) {
    final a = resting
        ? 0.75 + 0.65 * math.sin(flap * 2 * math.pi)
        : 0.3 + 1.1 * math.sin(flap * 2 * math.pi);
    // Al batir, el cuerpo sube cuando bajan las alas.
    final lift = resting ? 0.0 : -math.sin(flap * 2 * math.pi) * 0.08;
    _set(out[0], 0, lift * len, 0,
        sx: 0.03 * len, sy: 0.03 * len, sz: 0.25 * len, slot: 1);
    for (var i = 0; i < 2; i++) {
      final side = i == 0 ? 1.0 : -1.0;
      final r = a * side;
      final c = math.cos(r), s = math.sin(r);
      // Ala de delante (grande) y de atrás (chica), del mismo color.
      for (var k = 0; k < 2; k++) {
        final reach = k == 0 ? 0.24 : 0.17;
        _set(out[1 + i * 2 + k], reach * c * side * len,
            (lift + reach * s * side) * len, (k == 0 ? 0.06 : -0.12) * len,
            roll: r,
            yaw: side * (k == 0 ? -0.25 : 0.35),
            sx: reach * len,
            sy: 0.008 * len,
            sz: (k == 0 ? 0.2 : 0.14) * len);
      }
    }
  }
}
