import 'dart:math' as math;
import 'dart:typed_data';

import 'cave_network.dart';
import 'cave_shaping.dart';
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
  /// El trozo (cx, cy, cz) con las piezas de [networks] (la región y sus
  /// vecinas: una galería puede pasar el borde), sin armar: cada ladrillo
  /// se arma la primera vez que se lo pide ([node], [sample],
  /// [distanceAt]). El mallado y la física piden solo los que tocan.
  CaveChunkField.lazy(this.cx, this.cy, this.cz, this.networks)
      : _chunkAmong = [
          for (final n in networks)
            for (final c in n.piecesNear(
                ((cx + 0.5) * chunkSize, (cy + 0.5) * chunkSize,
                    (cz + 0.5) * chunkSize),
                chunkSize / 2))
              c,
        ] {
    _state.fillRange(0, _state.length, _chunkAmong.isEmpty ? rock : unknown);
    _coarse.fillRange(0, _coarse.length, CaveNetwork.far);
  }

  /// Si alguna pieza puede tener aire a menos de [radius] de (x, y, z)
  /// (sus cotas, sin evaluar el campo): para saber qué secciones mallar.
  bool reaches(double x, double y, double z, double radius) {
    for (final c in _chunkAmong) {
      if (c.piece.boundDistance(x, y, z, c.from, c.to) < radius) return true;
    }
    return false;
  }

  /// El trozo entero, armado.
  factory CaveChunkField.build(
      int cx, int cy, int cz, List<CaveNetwork> networks) {
    final f = CaveChunkField.lazy(cx, cy, cz, networks);
    for (var i = 0; i < bricksPerSide * bricksPerSide * bricksPerSide; i++) {
      f._ensure(i);
    }
    return f;
  }

  /// Arma el ladrillo [index] si falta: de grueso a fino (§6.1).
  void _ensure(int index) {
    if (_state[index] != unknown) return;
    const per = bricksPerSide;
    final bi = index ~/ (per * per), bj = (index ~/ per) % per, bk = index % per;
    final ox = cx * chunkSize, oy = cy * chunkSize, oz = cz * chunkSize;
    const span = brick * cell;
    const brickHalf = span / 2;
    final reach = lipschitz * brickHalf * math.sqrt(3);
    final chunkAmong = _chunkAmong;
    // El ladrillo cubre de su primer nodo al primero del siguiente
    // (lo que interpola sample).
    final bx = ox + bi * span, by = oy + bj * span, bz = oz + bk * span;
    final c = (bx + brickHalf, by + brickHalf, bz + brickHalf);
    // Las del trozo, con los tramos del eje que tocan el ladrillo.
    final among = <CaveCandidate>[
      for (final a in chunkAmong)
        ?CaveNetwork.narrow(a, c.$1, c.$2, c.$3, brickHalf),
    ];
    if (among.isEmpty) {
      _state[index] = rock;
      return;
    }
    final dc = _evaluate(networks, among, c.$1, c.$2, c.$3).distance;
    _coarse[index] = dc;
    evaluated++;
    if (dc > reach + rockSlack + subMargin) {
      _state[index] = rock;
      return;
    }
    if (dc < -reach - airSlack - subMargin) {
      _state[index] = air;
      return;
    }
    _state[index] = mixed;
    final v = Int8List(brick * brick * brick);
    final k = Uint8List(brick * brick * brick);
    // Segundo y tercer nivel: 8 subladrillos de 4³ nodos y, en cada
    // uno, 8 grupos de 2³. Los que no pueden tener pared (ni a un
    // paso de ella) guardan una cota segura sin evaluar; solo se
    // evalúan nodo a nodo los grupos cerca de la pared.
    var n = 0;
    // La cota segura en el nodo o desde un centro (dc, su superficie)
    // a (ddx, ddy, ddz): lo que puede cambiar con |∇| ≤ 1,25. Queda
    // del lado bueno y a ≥ [subMargin] de la pared.
    void bound(int o, ({double distance, GallerySurface surface}) e,
        double ddx, double ddy, double ddz) {
      final r = lipschitz * math.sqrt(ddx * ddx + ddy * ddy + ddz * ddz);
      final dn = e.distance > 0
          ? e.distance - r - rockSlack
          : e.distance + r + airSlack;
      v[o] = (dn.clamp(-clampDistance, clampDistance) * quant).round();
      k[o] = e.surface.index;
    }

    const sub = brick ~/ 2, group = sub ~/ 2;
    const subHalf = (sub - 1) * cell / 2;
    const groupHalf = (group - 1) * cell / 2;
    final subReach = lipschitz * subHalf * math.sqrt(3) + subMargin;
    final groupReach =
        lipschitz * groupHalf * math.sqrt(3) + subMargin;
    for (var s = 0; s < 8; s++) {
      final si = s & 1, sj = (s >> 1) & 1, sl = s >> 2;
      final sx = bx + si * sub * cell,
          sy = by + sj * sub * cell,
          sz = bz + sl * sub * cell;
      final sc = _evaluate(
          networks, among, sx + subHalf, sy + subHalf, sz + subHalf);
      n++;
      final subFar = _far(sc.distance, subReach);
      for (var g = 0; g < 8; g++) {
        final gi = (g & 1) * group,
            gj = ((g >> 1) & 1) * group,
            gl = (g >> 2) * group;
        ({double distance, GallerySurface surface})? gc;
        if (!subFar) {
          gc = _evaluate(networks, among, sx + gi * cell + groupHalf,
              sy + gj * cell + groupHalf, sz + gl * cell + groupHalf);
          n++;
        }
        final groupFar = gc != null && _far(gc.distance, groupReach);
        for (var i = gi; i < gi + group; i++) {
          for (var j = gj; j < gj + group; j++) {
            for (var l = gl; l < gl + group; l++) {
              final o = ((si * sub + i) * brick + sj * sub + j) * brick +
                  sl * sub +
                  l;
              if (subFar) {
                bound(o, sc, i * cell - subHalf, j * cell - subHalf,
                    l * cell - subHalf);
                continue;
              }
              if (groupFar) {
                bound(o, gc, (i - gi) * cell - groupHalf,
                    (j - gj) * cell - groupHalf,
                    (l - gl) * cell - groupHalf);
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
    evaluated += n;
    _values[index] = v;
    _kinds[index] = k;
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
  static const subMargin = 0.65;

  /// Cota de |∇| del campo (la medida da 0,9–1,1; con margen).
  static const lipschitz = 1.25;

  /// Lo que las facetas (§4.3) pueden cambiar sin que se vea desde un
  /// punto lejos de la pared: cada punto mira solo las 2 × 2 × 2 celdas
  /// que lo rodean, así que en la roca detrás de un hueco de faceta (hasta
  /// [FacetRock.maxRecessDrop] u de hondo) el campo exacto puede dar más
  /// que la verdad, y en el aire una losa sobresale hasta
  /// [FacetRock.maxSlabRise] u. Toda cota desde un centro suma esto del
  /// lado que toca (con un centro a 3,3 u y un nodo a 0,83 u en 1,19 u se
  /// vio el salto).
  static const rockSlack = FacetRock.maxRecessDrop,
      airSlack = FacetRock.maxSlabRise;

  static const rock = 0, air = 1, mixed = 2, unknown = 3;

  final int cx, cy, cz;
  final List<CaveNetwork> networks;
  final List<CaveCandidate> _chunkAmong;
  final _state = Uint8List(bricksPerSide * bricksPerSide * bricksPerSide);
  final _coarse = Float32List(bricksPerSide * bricksPerSide * bricksPerSide);
  final _values = <int, Int8List>{};
  final _kinds = <int, Uint8List>{};

  /// Cuántos puntos del campo exacto costó armarlo (hasta ahora).
  int evaluated = 0;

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
    _ensure(index);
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
    final index = (bi * per + bj) * per + bk;
    _ensure(index);
    final k = _kinds[index];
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
    _ensure(index);
    final s = _state[index];
    if (s == mixed) return sample(x, y, z);
    const slack = lipschitz * span / 2 * 1.7320508;
    final dc = _coarse[index];
    return s == rock ? dc - slack - rockSlack : dc + slack + airSlack;
  }

  /// Si un punto a [d] de la pared (con su margen del lado que toca) está
  /// a más de [reach].
  static bool _far(double d, double reach) =>
      d > reach + rockSlack || d < -reach - airSlack;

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
