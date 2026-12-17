import 'dart:math' as math;
import 'dart:typed_data';

import 'cave_network.dart';
import 'phreatic_gallery.dart';

/// El campo de las cuevas v3 muestreado (`cuevas_v3.md` §6.1, paso 2):
/// un trozo de [chunkSize] u de lado (cubo en ejes del mundo) partido en
/// ladrillos de [brick]³ nodos cada [cell] u.
///
/// - Solo los ladrillos que pueden tener pared guardan sus nodos (int8 en
///   1/[quant] u, recortado a ±[clampDistance] u) y la superficie de cada
///   uno. Los demás son «todo aire» o «todo roca».
/// - De grueso a fino: el campo en el centro de cada ladrillo dice si
///   puede tener pared. Con |∇| ≤ [lipschitz], un ladrillo cuyo centro
///   está a más de [lipschitz] × su semidiagonal de la pared no la tiene.
/// - [sample] interpola entre nodos (trilineal): lo usan el mallado y la
///   física (§7), así coinciden.
class CaveChunkField {
  CaveChunkField._(this.cx, this.cy, this.cz, this._state, this._coarse,
      this._values, this._kinds, this.evaluated);

  /// Arma el trozo (cx, cy, cz) con las piezas de [networks] (la región
  /// y sus vecinas: una galería puede pasar el borde).
  factory CaveChunkField.build(
      int cx, int cy, int cz, List<CaveNetwork> networks) {
    final ox = cx * chunkSize, oy = cy * chunkSize, oz = cz * chunkSize;
    const half = chunkSize / 2;
    final center = (ox + half, oy + half, oz + half);
    // Las piezas que pueden tocar el trozo.
    final chunkAmong = [
      for (final n in networks)
        for (final c in n.piecesNear(center, half)) (net: n, c: c),
    ];
    const per = bricksPerSide;
    final state = Uint8List(per * per * per);
    // La rejilla de 4 u: la distancia en el centro de cada ladrillo
    // (lejos de toda pieza, [CaveNetwork.far]).
    final coarse = Float32List(per * per * per)
      ..fillRange(0, per * per * per, CaveNetwork.far);
    final values = <int, Int8List>{};
    final kinds = <int, Uint8List>{};
    var evaluated = 0;
    if (chunkAmong.isEmpty) {
      state.fillRange(0, state.length, rock);
      return CaveChunkField._(cx, cy, cz, state, coarse, values, kinds, 0);
    }
    const span = brick * cell;
    const brickHalf = span / 2;
    final reach = lipschitz * brickHalf * math.sqrt(3);
    for (var bi = 0; bi < per; bi++) {
      for (var bj = 0; bj < per; bj++) {
        for (var bk = 0; bk < per; bk++) {
          final index = (bi * per + bj) * per + bk;
          // El ladrillo cubre de su primer nodo al primero del siguiente
          // (lo que interpola sample).
          final bx = ox + bi * span, by = oy + bj * span, bz = oz + bk * span;
          final c = (bx + brickHalf, by + brickHalf, bz + brickHalf);
          final among = <CaveCandidate>[
            for (final a in chunkAmong)
              if (a.c.piece.boundDistance(
                      c.$1, c.$2, c.$3, a.c.from, a.c.to) <
                  brickHalf * math.sqrt(3) + CaveNetwork.far)
                a.c,
          ];
          if (among.isEmpty) {
            state[index] = rock;
            continue;
          }
          final dc = _evaluate(networks, among, c.$1, c.$2, c.$3).distance;
          coarse[index] = dc;
          evaluated++;
          if (dc > reach) {
            state[index] = rock;
            continue;
          }
          if (dc < -reach) {
            state[index] = air;
            continue;
          }
          state[index] = mixed;
          final v = Int8List(brick * brick * brick);
          final k = Uint8List(brick * brick * brick);
          // Segundo nivel: 8 sububicaciones de 4³ nodos. Las que no
          // pueden tener pared (ni a un paso de ella) quedan en ±el tope;
          // solo se evalúan nodo a nodo las otras.
          var n = 0;
          const sub = brick ~/ 2;
          const subHalf = (sub - 1) * cell / 2;
          final subReach =
              lipschitz * subHalf * math.sqrt(3) + subMargin;
          for (var si = 0; si < 2; si++) {
            for (var sj = 0; sj < 2; sj++) {
              for (var sl = 0; sl < 2; sl++) {
                final sx = bx + si * sub * cell,
                    sy = by + sj * sub * cell,
                    sz = bz + sl * sub * cell;
                final sc = _evaluate(networks, among, sx + subHalf,
                    sy + subHalf, sz + subHalf);
                n++;
                final far = sc.distance.abs() > subReach;
                for (var i = 0; i < sub; i++) {
                  for (var j = 0; j < sub; j++) {
                    for (var l = 0; l < sub; l++) {
                      final o = ((si * sub + i) * brick + sj * sub + j) *
                              brick +
                          sl * sub +
                          l;
                      if (far) {
                        // Una cota segura sin evaluar: la del centro menos
                        // lo que puede cambiar hasta el nodo (|∇| ≤ 1,25).
                        // Queda del lado bueno y a ≥ [subMargin].
                        final ddx = i * cell - subHalf,
                            ddy = j * cell - subHalf,
                            ddz = l * cell - subHalf;
                        final r = lipschitz *
                            math.sqrt(ddx * ddx + ddy * ddy + ddz * ddz);
                        final dn = sc.distance > 0
                            ? sc.distance - r
                            : sc.distance + r;
                        v[o] = (dn.clamp(-clampDistance, clampDistance) * quant)
                            .round();
                        k[o] = sc.surface.index;
                        continue;
                      }
                      final e = _evaluate(networks, among, sx + i * cell,
                          sy + j * cell, sz + l * cell);
                      n++;
                      v[o] = (e.distance.clamp(-clampDistance, clampDistance) *
                              quant)
                          .round();
                      k[o] = e.surface.index;
                    }
                  }
                }
              }
            }
          }
          evaluated += n;
          values[index] = v;
          kinds[index] = k;
        }
      }
    }
    return CaveChunkField._(
        cx, cy, cz, state, coarse, values, kinds, evaluated);
  }

  /// Cada pieza se evalúa sola: la primera red solo presta el orden de
  /// [CaveNetwork.evaluate].
  static ({double distance, GallerySurface surface}) _evaluate(
          List<CaveNetwork> networks,
          List<CaveCandidate> among,
          double x,
          double y,
          double z) =>
      networks.first.evaluate(x, y, z, among: among);

  /// Lado del trozo (u), nodos por lado del ladrillo, paso (u).
  static const chunkSize = 32.0, brick = 8, cell = 0.5;
  static const bricksPerSide = 8; // chunkSize / (brick·cell)

  /// int8: 1/[quant] u, hasta ±[clampDistance] u.
  static const quant = 64.0, clampDistance = 127 / 64;

  /// Un subladrillo lejos de la pared lo está al menos esto (u): sus
  /// nodos guardan una cota segura desde el centro en vez de su distancia
  /// (el signo es el bueno y ningún paso con cambio de signo los toca).
  static const subMargin = 1.0;

  /// Cota de |∇| del campo (la medida da 0,9–1,1; con margen).
  static const lipschitz = 1.25;

  static const rock = 0, air = 1, mixed = 2;

  final int cx, cy, cz;
  final Uint8List _state;
  final Float32List _coarse;
  final Map<int, Int8List> _values;
  final Map<int, Uint8List> _kinds;

  /// Cuántos puntos del campo exacto costó armarlo.
  final int evaluated;

  /// Los ladrillos con nodos guardados.
  int get mixedBricks => _values.length;

  /// Bytes guardados (nodos, superficies y el estado de cada ladrillo).
  int get bytes =>
      _state.length * 5 + _values.length * brick * brick * brick * 2;

  /// La distancia guardada en el nodo (i, j, l) del trozo (0..255 por
  /// lado); fuera de un ladrillo con nodos, ±[clampDistance].
  double node(int i, int j, int l) {
    const per = bricksPerSide;
    final bi = i ~/ brick, bj = j ~/ brick, bk = l ~/ brick;
    if (bi >= per || bj >= per || bk >= per) return double.nan;
    final index = (bi * per + bj) * per + bk;
    final s = _state[index];
    if (s == rock) return clampDistance;
    if (s == air) return -clampDistance;
    final v = _values[index]!;
    return v[((i % brick) * brick + j % brick) * brick + l % brick] / quant;
  }

  /// La superficie en el nodo más cercano (pared si no hay ladrillo).
  GallerySurface surfaceAt(double x, double y, double z) {
    final i = ((x - cx * chunkSize) / cell).round(),
        j = ((y - cy * chunkSize) / cell).round(),
        l = ((z - cz * chunkSize) / cell).round();
    const per = bricksPerSide;
    final bi = i ~/ brick, bj = j ~/ brick, bk = l ~/ brick;
    if (bi < 0 || bj < 0 || bk < 0 || bi >= per || bj >= per || bk >= per) {
      return GallerySurface.wall;
    }
    final k = _kinds[(bi * per + bj) * per + bk];
    if (k == null) return GallerySurface.wall;
    return GallerySurface
        .values[k[((i % brick) * brick + j % brick) * brick + l % brick]];
  }

  /// La distancia para la física (§7), siempre con dato:
  /// - en un ladrillo con pared, [sample];
  /// - en uno todo roca o todo aire, una cota segura desde la rejilla de
  ///   4 u: la distancia del centro menos (o más) lo que puede cambiar
  ///   en medio ladrillo (sigue del lado bueno). «Roca lejos» o «aire
  ///   lejos», nunca «sin dato» (lo que congelaba los pies en v2).
  double distanceAt(double x, double y, double z) {
    const span = brick * cell, per = bricksPerSide;
    final bi = ((x - cx * chunkSize) / span).floor().clamp(0, per - 1),
        bj = ((y - cy * chunkSize) / span).floor().clamp(0, per - 1),
        bk = ((z - cz * chunkSize) / span).floor().clamp(0, per - 1);
    final index = (bi * per + bj) * per + bk;
    final s = _state[index];
    if (s == mixed) return sample(x, y, z);
    const slack = lipschitz * span / 2 * 1.7320508;
    final dc = _coarse[index];
    return s == rock ? dc - slack : dc + slack;
  }

  /// La distancia interpolada en (x, y, z), que debe caer en el trozo
  /// antes de su último nodo (el paso que comparte con el trozo vecino lo
  /// resuelve quien junta los trozos).
  double sample(double x, double y, double z) {
    final fx = (x - cx * chunkSize) / cell,
        fy = (y - cy * chunkSize) / cell,
        fz = (z - cz * chunkSize) / cell;
    final i = fx.floor(), j = fy.floor(), l = fz.floor();
    final tx = fx - i, ty = fy - j, tz = fz - l;
    double at(int a, int b, int c) => node(i + a, j + b, l + c);
    final c00 = at(0, 0, 0) * (1 - tx) + at(1, 0, 0) * tx;
    final c10 = at(0, 1, 0) * (1 - tx) + at(1, 1, 0) * tx;
    final c01 = at(0, 0, 1) * (1 - tx) + at(1, 0, 1) * tx;
    final c11 = at(0, 1, 1) * (1 - tx) + at(1, 1, 1) * tx;
    return (c00 * (1 - ty) + c10 * ty) * (1 - tz) +
        (c01 * (1 - ty) + c11 * ty) * tz;
  }
}
