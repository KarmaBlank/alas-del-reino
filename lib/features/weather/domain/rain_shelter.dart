import 'dart:math' as math;
import 'dart:typed_data';

import 'package:vector_math/vector_math.dart';

/// El techo de cada columna alrededor de la cámara (`clima.md` §10.11):
/// un mapa de alturas chico ([cells] × [cells] columnas de [cell] u) con
/// el alto de lo sólido más alto que hay encima de cada columna (el suelo
/// natural sobre un túnel o una cueva, el techo de una casa, un saliente).
/// La lluvia y la nieve no se dibujan bajo ese alto, y las salpicaduras del
/// suelo tampoco. Es la «sombra de lluvia» de los juegos: barata (unas
/// cientos de preguntas cada ~0,1 s, repartidas en cuadros) y la GPU solo
/// lee una textura de [cells]² bytes.
///
/// Las alturas van relativas a [origin] (la cámara cuando se armó el
/// mapa), a lo largo de [up], en ±[range] u: un byte por columna.
class RainShelter {
  RainShelter({this.cells = 16, this.cell = 0.5})
      : map = Uint8List(cells * cells),
        _next = Uint8List(cells * cells);

  /// Columnas por lado y su ancho (u).
  final int cells;
  final double cell;

  /// Lado del mapa (u). Cubre la caja de gotas (±3,5 u) y el fundido.
  double get span => cells * cell;

  /// Alturas que caben en un byte: −[range]..+[range] u.
  static const range = 4.0;

  /// El mapa listo (el que ve la GPU): byte 0 = sin techo.
  final Uint8List map;
  final Uint8List _next;

  /// El marco del mapa listo.
  final Vector3 origin = Vector3.zero();
  final Vector3 up = Vector3(0, 1, 0);
  final Vector3 e1 = Vector3(1, 0, 0);
  final Vector3 e2 = Vector3(0, 0, 1);

  // El que se está armando.
  final Vector3 _nOrigin = Vector3.zero();
  final Vector3 _nUp = Vector3(0, 1, 0);
  final Vector3 _nE1 = Vector3(1, 0, 0);
  final Vector3 _nE2 = Vector3(0, 0, 1);
  int _row = -1;

  /// Cuántos mapas se terminaron (sube con cada uno; para subirlo a la GPU
  /// solo cuando cambia).
  int version = 0;

  /// Avanza [rows] filas del mapa que se arma con la cámara en [camera].
  /// [roofAt] da, para una dirección desde el centro del planeta, el radio
  /// de lo sólido más alto de esa columna (null: nada). Devuelve true al
  /// terminar un mapa (queda en [map]).
  bool step(Vector3 camera, double? Function(Vector3 dir) roofAt,
      {int rows = 3}) {
    if (_row < 0) _start(camera);
    final half = span / 2;
    final r0 = _nOrigin.length;
    final q = Vector3.zero();
    for (var n = 0; n < rows && _row < cells; n++, _row++) {
      final b = (_row + 0.5) * cell - half;
      for (var i = 0; i < cells; i++) {
        final a = (i + 0.5) * cell - half;
        q
          ..setFrom(_nOrigin)
          ..addScaled(_nE1, a)
          ..addScaled(_nE2, b);
        final roof = roofAt(q.normalized());
        final v = roof == null ? 0 : encode(roof - r0);
        _next[_row * cells + i] = v;
      }
    }
    if (_row < cells) return false;
    _widen();
    origin.setFrom(_nOrigin);
    up.setFrom(_nUp);
    e1.setFrom(_nE1);
    e2.setFrom(_nE2);
    _row = -1;
    version++;
    return true;
  }

  /// El byte desde el que un techo queda sobre el origen (alto > 0).
  static final int _overhead = encode(0);

  /// Pasa [_next] a [map] ensanchando una columna los techos que quedan
  /// sobre la cámara: el fundido de las cuatro muestras (y el de la
  /// textura) cae afuera del alero o de la boca del túnel, no adentro. El
  /// suelo (bajo la cámara) no se ensancha: en una ladera taparía gotas.
  void _widen() {
    final n = cells;
    for (var j = 0; j < n; j++) {
      for (var i = 0; i < n; i++) {
        var v = _next[j * n + i];
        for (var dj = -1; dj <= 1; dj++) {
          final y = j + dj;
          if (y < 0 || y >= n) continue;
          for (var di = -1; di <= 1; di++) {
            final x = i + di;
            if (x < 0 || x >= n) continue;
            final w = _next[y * n + x];
            if (w > v && w > _overhead) v = w;
          }
        }
        map[j * n + i] = v;
      }
    }
  }

  /// Arma el mapa entero de una vez (pruebas y saltos de cámara).
  void build(Vector3 camera, double? Function(Vector3 dir) roofAt) {
    _row = -1;
    step(camera, roofAt, rows: cells);
  }

  /// Olvida el mapa (sin techos en ninguna parte).
  void clear() {
    map.fillRange(0, map.length, 0);
    _row = -1;
    version++;
  }

  void _start(Vector3 camera) {
    _nOrigin.setFrom(camera);
    _nUp
      ..setFrom(camera)
      ..normalize();
    // Un marco tangente cualquiera, estable mientras la cámara no cruce
    // los polos del eje de referencia.
    final ref = _nUp.y.abs() < 0.9 ? Vector3(0, 1, 0) : Vector3(1, 0, 0);
    _nUp.crossInto(ref, _nE1);
    _nE1.normalize();
    _nUp.crossInto(_nE1, _nE2);
    _nE2.normalize();
    _row = 0;
  }

  /// El byte de un techo a [h] u sobre el origen (1..255; 0 es «nada»).
  static int encode(double h) =>
      math.max(1, (((h + range) / (2 * range)).clamp(0.0, 1.0) * 255).round());

  static double decode(int v) => v / 255 * 2 * range - range;

  /// El alto del techo en [p] (relativo a [origin]), interpolado entre
  /// columnas como lo lee la GPU; −[range] fuera del mapa o sin techo.
  double roofAt(Vector3 p) {
    final d = p - origin;
    final u = (d.dot(e1) + span / 2) / cell - 0.5;
    final v = (d.dot(e2) + span / 2) / cell - 0.5;
    if (u < -0.5 || v < -0.5 || u > cells - 0.5 || v > cells - 0.5) {
      return -range;
    }
    final i0 = u.floor().clamp(0, cells - 1), j0 = v.floor().clamp(0, cells - 1);
    final i1 = (i0 + 1).clamp(0, cells - 1), j1 = (j0 + 1).clamp(0, cells - 1);
    final fu = (u - u.floor()).clamp(0.0, 1.0), fv = (v - v.floor()).clamp(0.0, 1.0);
    double at(int i, int j) => decode(map[j * cells + i]);
    final top = at(i0, j0) + (at(i1, j0) - at(i0, j0)) * fu;
    final bottom = at(i0, j1) + (at(i1, j1) - at(i0, j1)) * fu;
    return top + (bottom - top) * fv;
  }

  /// Medio ancho del fundido en el borde de un techo (u): la lluvia se
  /// mira en cuatro puntos a esta distancia de la gota (como el shader).
  static const soft = 0.3;

  /// Cuánto se ve una gota en [p] (0 tapada, 1 al aire), igual que
  /// `rain.fmat`: cuatro muestras alrededor, cada una con un fundido
  /// vertical corto.
  double openAt(Vector3 p) {
    final h = (p - origin).dot(up);
    var s = 0.0;
    for (final (a, b) in const [(1, 1), (-1, 1), (1, -1), (-1, -1)]) {
      final q = p + e1 * (soft * a) + e2 * (soft * b);
      s += _smooth(-0.05, 0.25, h - roofAt(q));
    }
    return s / 4;
  }

  static double _smooth(double a, double b, double x) {
    final t = ((x - a) / (b - a)).clamp(0.0, 1.0);
    return t * t * (3 - 2 * t);
  }
}
