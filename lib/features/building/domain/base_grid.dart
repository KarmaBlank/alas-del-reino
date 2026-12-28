import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

import 'pieces.dart';

/// Números de la grilla y de las bases (`construccion.md` §2).
abstract final class BaseRules {
  /// Cuánto se agrandó la obra para el viajero de 0,49 u (§3.1): las
  /// mallas y medidas de las piezas están en unidades de modelo y se
  /// multiplican por esto (los muebles, por [furnitureScale]).
  static const scale = 1.75, furnitureScale = 1.5;

  /// Celda y nivel en unidades de modelo (las de antes de §3.1).
  static const modelCell = 0.4, modelLevel = 0.42;

  /// Lado de una celda (u): 0,4 × 1,75.
  static const cell = 0.7;

  /// Alto de una pared (u): los techos van encima. 0,42 × 1,75.
  static const wallHeight = 0.735;

  /// Sin zonas (`construccion_v3.md` §6): una pieza va a la obra que
  /// tiene una pieza a menos de [reach] (u); si no, funda una nueva ahí.
  static const reach = 8.0;

  /// Hasta dónde llega la grilla de una obra desde su centro (u): más
  /// allá el plano se aparta del planeta y empieza otra obra.
  static const maxSpan = 64.0;

  /// Tope por memoria, no por zona (§6).
  static const maxBases = 256;
  static const maxPieces = 2000;

  /// Pendiente máxima bajo una pieza (25°).
  static const maxSlope = 0.4363323129985824;

  /// Distancia mínima entre piezas libres (además de sus radios).
  static const freeGap = 0.15;
}

/// El marco de una base: centro en el suelo, «arriba» y dos ejes del
/// plano (x este, z norte, de mano derecha con y arriba). Pasa del mundo
/// a la grilla y de vuelta.
class BaseFrame {
  BaseFrame(Vector3 center, Vector3 up)
    : this.axes(center, up, _eastFor(up.normalized()));

  /// Con su eje x pedido ([east], se endereza al plano de [up]): el de
  /// una obra que viaja sobre un titán (`colosales.md` §11.3).
  BaseFrame.axes(this.center, Vector3 up, Vector3 east)
    : up = up.normalized(),
      east = Vector3.zero(),
      north = Vector3.zero() {
    _orient(east);
  }

  static Vector3 _eastFor(Vector3 up) {
    final ref = up.y.abs() < 0.9 ? Vector3(0, 1, 0) : Vector3(1, 0, 0);
    return up.cross(ref)..normalize();
  }

  /// Los vectores no cambian de identidad: una obra que viaja los mueve
  /// en su lugar ([moveTo]) y quien los tenga ve el marco nuevo.
  final Vector3 center, up, east, north;

  /// El de una balsa (`balsa_y_viento.md` §2): el suelo de la obra es la
  /// cubierta, no el terreno ni el agua.
  bool afloat = false;

  void _orient(Vector3 x) {
    east
      ..setFrom(x)
      ..addScaled(up, -x.dot(up))
      ..normalize();
    // z = x × y: (x, y, z) de mano derecha.
    north
      ..setFrom(east.cross(up))
      ..normalize();
  }

  /// Mueve el marco (la obra del lomo, cada cuadro con la pose del titán).
  void moveTo(Vector3 center, Vector3 up, Vector3 east) {
    this.center.setFrom(center);
    this.up
      ..setFrom(up)
      ..normalize();
    _orient(east);
  }

  /// (x, z, h) del punto [p]: sobre el plano y alto sobre el centro.
  ({double x, double z, double h}) toLocal(Vector3 p) {
    final d = p - center;
    return (x: d.dot(east), z: d.dot(north), h: d.dot(up));
  }

  Vector3 toWorld(double x, double z, [double h = 0]) =>
      center + east * x + north * z + up * h;

  /// El giro [yaw] (radianes, desde el este hacia el norte) como dirección.
  Vector3 direction(double yaw) => east * math.cos(yaw) + north * math.sin(yaw);
}

/// Dónde cae una pieza en la grilla: su punto (x, z), su giro y la clave
/// del lugar que ocupa (dos piezas no comparten clave).
typedef SnapResult = ({double x, double z, double yaw, String? slot});

/// El encaje de §4 (Dart puro).
abstract final class GridSnap {
  static const c = BaseRules.cell;

  static int _f(double v) => (v / c).floor();

  /// Encaja una pieza [def] apuntando a (x, z) con el giro pedido [yaw].
  static SnapResult snap(PieceDef def, double x, double z, double yaw) {
    switch (def.snap) {
      case Snap.cell:
        final i = _f(x), j = _f(z);
        final q = quarter(yaw);
        return (
          x: (i + 0.5) * c,
          z: (j + 0.5) * c,
          // El techo gira (dos enfrentados hacen el caballete); el suelo no.
          yaw: def.layer == CellLayer.roof ? q * math.pi / 2 : 0,
          slot: 'c:$i:$j:${def.layer.index}',
        );
      case Snap.edge:
        final (i, j, o) = nearestEdge(x, z);
        // R la da vuelta (§15): media vuelta más, el mismo lugar.
        final flip = quarter(yaw) >= 2 ? math.pi : 0.0;
        return (
          x: o == 0 ? (i + 0.5) * c : i * c,
          z: o == 0 ? j * c : (j + 0.5) * c,
          yaw: (o == 0 ? 0 : math.pi / 2) + flip,
          slot: 'e:$i:$j:$o',
        );
      case Snap.vertex:
        final i = (x / c).round(), j = (z / c).round();
        return (
          x: i * c,
          z: j * c,
          yaw: quarter(yaw) * math.pi / 2,
          slot: null,
        );
      case Snap.free:
        final step = def.yawStep;
        return (
          x: (x / 0.1).round() * 0.1,
          z: (z / 0.1).round() * 0.1,
          yaw: (yaw / step).round() * step,
          slot: null,
        );
    }
  }

  /// El lado de celda más cercano a (x, z): (i, j, o). o = 0 es el lado
  /// horizontal (corre en x) en z = j·c; o = 1 el vertical en x = i·c.
  static (int, int, int) nearestEdge(double x, double z) {
    final i = _f(x), j = _f(z);
    final fx = x / c - i, fz = z / c - j;
    var best = (i, j, 1);
    var d = fx;
    if (1 - fx < d) {
      d = 1 - fx;
      best = (i + 1, j, 1);
    }
    if (fz < d) {
      d = fz;
      best = (i, j, 0);
    }
    if (1 - fz < d) {
      best = (i, j + 1, 0);
    }
    return best;
  }

  /// Cuartos de vuelta (0..3) de [yaw].
  static int quarter(double yaw) => ((yaw / (math.pi / 2)).round() % 4 + 4) % 4;
}
