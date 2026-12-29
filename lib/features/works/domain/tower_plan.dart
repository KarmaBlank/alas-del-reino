import 'dart:math' as math;

import '../../building/domain/base_grid.dart';
import '../../building/domain/blueprints.dart';
import '../../building/domain/build_grid.dart';
import '../../building/domain/pieces.dart';

/// La torre del hilo (`obras_grandes.md` §4): cuatro tramos de piezas de
/// siempre, en una huella de [size] × [size] celdas con el corazón en el
/// medio. Los niveles son absolutos: el tramo 2 arranca donde termina el 1.
abstract final class TowerPlan {
  static const size = 8, stages = 4;

  /// Niveles del pie y del fuste, y dónde queda la cámara.
  static const footLevels = 3, shaftLevels = 9;
  static const chamber = footLevels + shaftLevels;

  /// La punta de la aguja (u sobre el piso): de ahí sale el hilo.
  static const tip = (chamber + 5) * BuildGrid.level;

  static const _n = 0.0, _s = math.pi, _e = -math.pi / 2, _w = math.pi / 2;

  static final List<Blueprint> all = [_foot(), _shaft(), _chamber(), _crown()];

  static Blueprint _foot() {
    final p = _Draft();
    p.floor(Pieces.sueloPiedra, 0, size, 0);
    for (var lv = 0; lv < footLevels; lv++) {
      // La vuelta de afuera: un arco ancho al medio de cada lado.
      p.ring(0, size, lv, (k) {
        if (k == 3 || k == 4) {
          return lv == 0 ? Pieces.arco : Pieces.marcoVentanaPiedra;
        }
        return lv == 1 && (k == 1 || k == 6)
            ? Pieces.marcoVentanaPiedra
            : Pieces.paredPiedra;
      });
      p.ring(2, 6, lv, (k) {
        if (lv == 0) return k == 1 || k == 2 ? Pieces.arco : Pieces.paredPiedra;
        return Pieces.paredPiedra;
      });
      p.ladder(lv);
    }
    // La terraza del pie.
    for (var i = 0; i < size; i++) {
      for (var j = 0; j < size; j++) {
        if (i >= 2 && i < 6 && j >= 2 && j < 6) continue;
        p.cell(Pieces.sueloPiedra, i, j, footLevels);
      }
    }
    p.ring(0, size, footLevels, (_) => Pieces.muroBajo);
    return p.done('torre_pie', 'Pie de la torre');
  }

  static Blueprint _shaft() {
    final p = _Draft();
    for (var k = 0; k < shaftLevels; k++) {
      final lv = footLevels + k;
      // Una ventana que sube girando con el fuste; abajo, la puerta a la
      // terraza.
      p.ringSides(2, 6, lv, (side, i) {
        if (k == 0 && side == 0 && i == 1) return Pieces.marcoPuertaSillar;
        return (side * 4 + i) % 16 == (k * 3 + 6) % 16 ||
                (side * 4 + i) % 16 == (k * 3 + 14) % 16
            ? Pieces.marcoVentanaSillar
            : Pieces.paredSillar;
      });
      if (k % 3 == 0) p.landing(lv);
      p.ladder(lv);
    }
    return p.done('torre_fuste', 'Fuste de la torre');
  }

  static Blueprint _chamber() {
    final p = _Draft();
    const lv = chamber;
    p.landing(lv);
    // La galería, una celda afuera del fuste, con sus tornapuntas.
    for (var i = 1; i < 7; i++) {
      for (var j = 1; j < 7; j++) {
        if (i == 1 || i == 6 || j == 1 || j == 6) {
          p.cell(Pieces.sueloSillar, i, j, lv);
        }
      }
    }
    for (var k = 2; k <= 6; k++) {
      p
        ..ez(Pieces.vigaDiagonal45, k, 1, lv - 1, _e)
        ..ez(Pieces.vigaDiagonal45, k, 6, lv - 1, _w)
        ..ex(Pieces.vigaDiagonal45, 1, k, lv - 1, _s)
        ..ex(Pieces.vigaDiagonal45, 6, k, lv - 1, _n);
    }
    p.ring(1, 7, lv, (_) => Pieces.baranda);
    for (var h = 0; h < 2; h++) {
      p.ringSides(2, 6, lv + h, (side, i) {
        if (h == 0 && i == 1) return Pieces.marcoPuertaSillar;
        return i == 0 || i == 3 ? Pieces.paredSillar : Pieces.marcoVentanaSillar;
      });
      for (final i in const [1, 3, 5, 7]) {
        for (final j in const [1, 3, 5, 7]) {
          if (i == 1 || i == 7 || j == 1 || j == 7) {
            p.vert(Pieces.columna, i, j, lv + h);
          }
        }
      }
    }
    return p.done('torre_camara', 'Cámara de la torre');
  }

  static Blueprint _crown() {
    final p = _Draft();
    // El remate del fuste, que carga las vueltas de adentro.
    p.ring(2, 6, chamber + 2, (k) => Pieces.paredSillar);
    p.vert(Pieces.columna, 4, 4, chamber);
    for (var h = 1; h < 4; h++) {
      p.vert(Pieces.columna, 4, 4, chamber + h);
    }
    // La aguja: seis celdas en tres vueltas. Un techo del nivel n va encima
    // de las paredes del nivel n.
    const lv = chamber + 1;
    for (var r = 0; r < 3; r++) {
      final a = 1 + r, b = 6 - r, y = lv + r;
      p
        ..cell(Pieces.esquinaExt45Tejas, a, a, y, _n)
        ..cell(Pieces.esquinaExt45Tejas, b, a, y, _w)
        ..cell(Pieces.esquinaExt45Tejas, b, b, y, _s)
        ..cell(Pieces.esquinaExt45Tejas, a, b, y, _e);
      for (var k = a + 1; k < b; k++) {
        p
          ..cell(Pieces.faldon45Tejas, k, a, y, _n)
          ..cell(Pieces.faldon45Tejas, k, b, y, _s)
          ..cell(Pieces.faldon45Tejas, a, k, y, _e)
          ..cell(Pieces.faldon45Tejas, b, k, y, _w);
      }
    }
    for (final (x, z) in const [(1.4, 1.4), (6.6, 1.4), (6.6, 6.6), (1.4, 6.6)]) {
      p.free(Pieces.farolCobre, x, z, chamber);
    }
    return p.done('torre_corona', 'Corona de la torre');
  }
}

class _Draft {
  final List<PlanPiece> pieces = [];
  static const c = BaseRules.cell, l = BuildGrid.level;

  void _add(String t, double x, double z, double h, double yaw) =>
      pieces.add((type: t, x: x, z: z, h: h, yaw: yaw % (2 * math.pi)));

  void cell(String t, int i, int j, int lv, [double yaw = 0]) =>
      _add(t, (i + 0.5) * c, (j + 0.5) * c, lv * l, yaw);
  void ex(String t, int i, int j, int lv, [double yaw = 0]) =>
      _add(t, (i + 0.5) * c, j * c, lv * l, yaw);
  void ez(String t, int i, int j, int lv, [double yaw = math.pi / 2]) =>
      _add(t, i * c, (j + 0.5) * c, lv * l, yaw);
  void vert(String t, int i, int j, int lv) =>
      _add(t, i * c, j * c, lv * l, 0);
  void free(String t, double x, double z, int lv) =>
      _add(t, x * c, z * c, lv * l, 0);

  void floor(String t, int a, int b, int lv) {
    for (var i = a; i < b; i++) {
      for (var j = a; j < b; j++) {
        cell(t, i, j, lv);
      }
    }
  }

  /// Los cuatro lados del cuadrado de [a] a [b]; [pick] elige por celda.
  void ring(int a, int b, int lv, String Function(int k) pick) =>
      ringSides(a, b, lv, (_, k) => pick(k));

  void ringSides(int a, int b, int lv, String Function(int side, int k) pick) {
    for (var k = 0; k < b - a; k++) {
      ex(pick(0, k), a + k, a, lv, math.pi);
      ez(pick(1, k), b, a + k, lv);
      ex(pick(2, k), a + k, b, lv);
      ez(pick(3, k), a, a + k, lv);
    }
  }

  /// La escala de mano y el rellano con su hueco, dentro del fuste.
  void ladder(int lv) => ex(Pieces.escaleraMano, 5, 3, lv);
  void landing(int lv) {
    for (var i = 2; i < 6; i++) {
      for (var j = 2; j < 6; j++) {
        if (i == 5 && j == 3) continue;
        cell(Pieces.suelo, i, j, lv);
      }
    }
  }

  Blueprint done(String id, String name) =>
      Blueprint(id, name, TowerPlan.size, TowerPlan.size, pieces);
}
