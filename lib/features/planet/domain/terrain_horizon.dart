import 'dart:math' as math;
import 'dart:typed_data';

import 'package:vector_math/vector_math.dart';

/// Lo que el terreno tapa alrededor de la cámara (`rendimiento.md` §10.11):
/// por dirección y distancia, un número: la pendiente más alta del terreno
/// hasta ahí. Una cosa que queda entera por debajo de su número no se ve.
///
/// Vale para cualquier ojo a menos de [slack] de [eye]: cada número ya lleva
/// descontado lo que el ojo puede moverse. En duda, no tapa. Dart puro.
class TerrainHorizon {
  TerrainHorizon._(this.eye, this.slack, this._up, this._east, this._north,
      this._slopes);

  /// Direcciones (1,4° cada una) y distancias, cada una 12 % más lejos.
  static const bins = 256, rings = 37;
  static const _grow = 1.12;

  /// El terreno de verdad se dibuja con triángulos: lejos, sus cimas quedan
  /// más bajas que la fórmula (medido en `terrain_horizon_test.dart`). Los
  /// anillos llegan a ~470 u: más allá, junto a un acantilado, baja 20 u o
  /// más y ese terreno ya no sirve para tapar.
  static double margin(double s) => s < 300 ? 1.2 + 0.004 * s : 8;

  final Vector3 eye;
  final double slack;
  final Vector3 _up, _east, _north;

  /// La pendiente que tapa, por dirección × distancia.
  final Float32List _slopes;

  static double _first(double slack) => math.max(8.0, slack * 6);
  static final double _logGrow = math.log(_grow);

  /// [ground]: el radio del suelo opaco en una dirección unitaria.
  /// [holes]: centros de lo cavado y las cuevas (x, y, z seguidos): ahí el
  /// terreno de la fórmula no está y no tapa.
  static TerrainHorizon build({
    required Vector3 eye,
    required double slack,
    required double radius,
    required double Function(double x, double y, double z) ground,
    Float64List? holes,
  }) {
    final up = eye.normalized();
    final east = (up.y.abs() < 0.9 ? Vector3(0, 1, 0) : Vector3(1, 0, 0))
        .cross(up)
      ..normalize();
    final north = up.cross(east);
    final r0 = eye.length;
    final first = _first(slack);
    final height = Float64List(bins * rings);
    final dist = Float64List(bins * rings);
    for (var a = 0; a < bins; a++) {
      final t = a * 2 * math.pi / bins, ca = math.cos(t), sa = math.sin(t);
      final tx = east.x * ca + north.x * sa,
          ty = east.y * ca + north.y * sa,
          tz = east.z * ca + north.z * sa;
      var s = first;
      for (var k = 0; k < rings; k++, s *= _grow) {
        final o = s / radius, c = math.cos(o), n = math.sin(o);
        final g = ground(
            up.x * c + tx * n, up.y * c + ty * n, up.z * c + tz * n);
        dist[a * rings + k] = g * n;
        height[a * rings + k] = g * c - r0;
      }
    }
    if (holes != null) {
      for (var i = 0; i + 2 < holes.length; i += 3) {
        final x = holes[i] - eye.x, y = holes[i + 1] - eye.y;
        final z = holes[i + 2] - eye.z;
        final e = x * east.x + y * east.y + z * east.z;
        final n = x * north.x + y * north.y + z * north.z;
        final s = math.sqrt(e * e + n * n);
        final k = s < first ? 0 : (math.log(s / first) / _logGrow).floor();
        final a = (math.atan2(n, e) * bins / (2 * math.pi)).round();
        for (var j = math.max(0, k - 1); j <= k + 2 && j < rings; j++) {
          // Un trozo cavado mide ~2,4 u.
          final w = 1 + (3 * bins / (2 * math.pi * math.max(s, 1))).ceil();
          for (var b = a - w; b <= a + w; b++) {
            height[(b & (bins - 1)) * rings + j] = double.negativeInfinity;
          }
        }
      }
    }
    final slopes = Float32List(bins * rings)
      ..fillRange(0, bins * rings, double.negativeInfinity);
    for (var k = 0; k < rings; k++) {
      final s = first * math.pow(_grow, k);
      // Cuántas direcciones se corre este punto si el ojo se mueve.
      final turn = math.asin(math.min(1, slack / s)) * bins / (2 * math.pi);
      final w = turn.ceil() + 1;
      for (var a = 0; a < bins; a++) {
        var h = double.infinity, near = double.infinity, far = 0.0;
        for (var b = a - w; b <= a + w; b++) {
          final o = (b & (bins - 1)) * rings + k;
          h = math.min(h, height[o]);
          near = math.min(near, dist[o]);
          far = math.max(far, dist[o]);
        }
        h -= margin(s) + slack;
        final o = a * rings + k;
        final here = h >= 0 ? h / (far + slack) : h / (near - slack);
        slopes[o] = k == 0 ? here : math.max(here, slopes[o - 1]);
      }
    }
    return TerrainHorizon._(eye.clone(), slack, up, east, north, slopes);
  }

  bool accepts(Vector3 from) => from.distanceToSquared(eye) <= slack * slack;

  /// Si la caja del mundo queda entera tapada para todo ojo aceptado.
  bool hides(double x0, double y0, double z0, double x1, double y1, double z1) {
    final hx = (x1 - x0) / 2, hy = (y1 - y0) / 2, hz = (z1 - z0) / 2;
    final x = x0 + hx - eye.x, y = y0 + hy - eye.y, z = z0 + hz - eye.z;
    final e = x * _east.x + y * _east.y + z * _east.z;
    final n = x * _north.x + y * _north.y + z * _north.z;
    // La caja como un cilindro parado: su radio y su tapa.
    final wide = slack +
        math.sqrt(math.min(
            hx * hx + hy * hy + hz * hz,
            _reach(_east, hx, hy, hz, 2) + _reach(_north, hx, hy, hz, 2)));
    final s = math.sqrt(e * e + n * n);
    final near = s - wide;
    final first = _first(slack);
    // Tiene que caber al menos un punto del terreno delante.
    if (near <= first + 3) return false;
    final top = x * _up.x + y * _up.y + z * _up.z +
        _reach(_up, hx, hy, hz, 1) + slack + 1;
    final slope = top >= 0 ? top / near : top / (s + wide);
    // El último punto del terreno que queda antes de la caja.
    var k = (math.log((near - 3) / first) / _logGrow).floor();
    if (k >= rings) k = rings - 1;
    final half = math.asin(math.min(1, wide / s)) * bins / (2 * math.pi);
    if (half > bins / 6) return false;
    final mid = math.atan2(n, e) * bins / (2 * math.pi);
    final to = (mid + half).ceil();
    for (var a = (mid - half).floor(); a <= to; a++) {
      if (_slopes[(a & (bins - 1)) * rings + k] <= slope) return false;
    }
    return true;
  }

  static double _reach(Vector3 d, double x, double y, double z, int power) {
    final r = d.x.abs() * x + d.y.abs() * y + d.z.abs() * z;
    return power == 1 ? r : r * r;
  }
}
