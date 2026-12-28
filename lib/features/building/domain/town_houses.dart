import 'dart:math' as math;

import 'base_grid.dart';
import 'blueprints.dart';
import 'build_grid.dart';
import 'build_support.dart';
import 'pieces.dart';

/// Casas con carácter para las aldeas (`aldeas_y_liga.md` §17), hechas solo
/// con piezas que el jugador también tiene: se pueden copiar como plano.
/// Dart puro.
abstract final class TownHouses {
  static final List<Blueprint> all = [
    farm(),
    inn(),
    sage(),
    forge(),
    titanCamp(),
  ];

  // Giros (como `Blueprints`): un techo con yaw 0 sube hacia +z; una pieza
  // de borde con yaw 0 corre en x y con π/2 en z.
  static const _n = 0.0, _s = math.pi, _e = -math.pi / 2, _w = math.pi / 2;

  /// Casa de granja en L: planta baja de piedra, cuerpo de 5 × 4 con techo
  /// de paja a 45° y un ala al frente con su propio hastial.
  static Blueprint farm() {
    final p = _Town();
    // El ala (2 × 2) al frente y el cuerpo detrás.
    p.floor(Pieces.sueloPiedra, 0, 0, 2, 2);
    p.floor(Pieces.sueloPiedra, 0, 2, 5, 4);
    p.ex(Pieces.marcoVentanaPiedra, 0, 0);
    p.ex(Pieces.marcoVentanaPiedra, 1, 0);
    p.ez(Pieces.paredPiedra, 0, 0);
    p.ez(Pieces.paredPiedra, 0, 1);
    p.ez(Pieces.marcoVentanaPiedra, 2, 0);
    p.ez(Pieces.paredPiedra, 2, 1);
    p.ex(Pieces.marcoPuertaPiedra, 2, 2, yaw: _s);
    p.ex(Pieces.marcoVentanaPiedra, 3, 2);
    p.ex(Pieces.paredPiedra, 4, 2);
    for (var i = 0; i < 5; i++) {
      p.ex(i.isOdd ? Pieces.marcoVentanaPiedra : Pieces.paredPiedra, i, 6);
    }
    p.steepEnd(0, 2, 4, 0, Pieces.paredPiedra, Pieces.marcoVentanaPiedra,
        skipFirst: true);
    p.ez(Pieces.paredPiedra, 0, 2);
    p.steepEnd(5, 2, 4, 0, Pieces.paredPiedra, Pieces.marcoVentanaPiedra);
    // El ala tiene un piso más, de tablas: su techo llega al caballete.
    p.steepFront(0, 0, 1);
    p.floor(Pieces.suelo, 0, 0, 2, 2, level: 1);
    p.steepRoof(Pieces.faldon45Tablas, 0, 2, 5, 4, 0,
        skip: {(0, 2), (1, 2), (0, 3), (1, 3)});
    for (var j = 0; j < 2; j++) {
      p.cell(Pieces.faldon45Tablas, 0, j, level: 1, yaw: _e);
      p.cell(Pieces.faldon45Tablas, 1, j, level: 1, yaw: _w);
    }
    p.crossRoof(0, 2, 1, Pieces.faldon45Tablas, Pieces.esquinaInt45Tablas);
    for (var j = 0; j < 3; j++) {
      p.ez(j == 1 ? Pieces.ventana : Pieces.pared, 0, j, level: 1);
      p.ez(j == 1 ? Pieces.ventana : Pieces.pared, 2, j, level: 1);
    }
    p.band(0, 0, 2, 2, 1);
    p.corners(const [(0, 0), (2, 0), (5, 2), (5, 6), (0, 6)], 0);
    p.chimney(5, 4, 3);
    // La entrada: farol, banco y la leña bajo el alero del costado.
    p.free(Pieces.banco, 3.5, 1.7);
    p.free(Pieces.farol, 4.6, 1.6);
    p.free(Pieces.maceta, 4.1, 0.6);
    p.free(Pieces.lenera, 5.5, 3.2, yaw: _w);
    // El huerto cercado, junto a la chimenea.
    for (var i = 5; i < 8; i++) {
      p.ex(Pieces.vallaTablas, i, 6);
      if (i > 5) p.ex(Pieces.vallaTablas, i, 3);
    }
    for (var j = 3; j < 6; j++) {
      p.ez(Pieces.vallaTablas, 8, j);
      p.free(Pieces.maceta, 6.5, j + 0.6);
      p.free(Pieces.maceta, 7.4, j + 0.6);
    }
    p.free(Pieces.mesaComer, 2.5, 4.4);
    p.free(Pieces.cofre, 0.5, 5.5);
    for (var i = 2; i < 5; i++) {
      p.cell(Pieces.adoquines, i, 1);
    }
    p.cell(Pieces.adoquines, 2, 0);
    return p.done('casa_granja', 'Casa de granja', 8, 6);
  }

  /// Posada de dos pisos y altillo: abajo piedra, arriba entramado que
  /// vuela sobre una galería de postes, y dos hastiales cruzados al frente.
  static Blueprint inn() {
    final p = _Town();
    const w = 7;
    p.floor(Pieces.sueloPiedra, 0, 1, w, 4);
    for (var i = 0; i < w; i++) {
      p.cell(Pieces.losas, i, 0);
      p.ex(
          switch (i) {
            3 => Pieces.marcoPuertaPiedra,
            1 || 5 => Pieces.marcoVentanaPiedra,
            _ => Pieces.paredPiedra,
          },
          i,
          1,
          yaw: i == 3 ? _s : 0);
      p.ex(i.isOdd ? Pieces.marcoVentanaPiedra : Pieces.paredPiedra, i, 5);
    }
    for (var j = 1; j < 5; j++) {
      p.ez(j == 2 ? Pieces.marcoVentanaPiedra : Pieces.paredPiedra, 0, j);
      p.ez(j == 3 ? Pieces.marcoVentanaPiedra : Pieces.paredPiedra, w, j);
    }
    // La galería: postes que cargan el piso de arriba, con sus tornapuntas.
    for (final i in [0, 2, 3, 4, 5, 7]) {
      if (i == 3 || i == 4) continue;
      p.vert(Pieces.posteTroncos, i, 0);
    }
    // El piso de arriba tapa la galería: una celda más hondo que abajo.
    p.floor(Pieces.suelo, 0, 0, w, 5, level: 1, except: {(6, 4)});
    p.cell(Pieces.escalera, 6, 4, yaw: _w);
    p.band(0, 0, w, 5, 1);
    const l = 1;
    for (var i = 0; i < w; i++) {
      p.ex(i == 2 || i == 4 ? Pieces.paredSillar : Pieces.marcoVentanaSillar, i,
          0,
          level: l);
      p.ex(i.isOdd ? Pieces.marcoVentanaSillar : Pieces.paredSillar, i, 5,
          level: l);
    }
    // Dos frentes altos: su techo sale un nivel arriba y muere en el
    // caballete grande; a los lados, la pared que queda entre los dos.
    final fronts = <(int, int)>{};
    for (final a in [0, 5]) {
      p.steepFront(a, 0, l + 1);
      fronts.addAll([(a, 0), (a + 1, 0), (a, 1), (a + 1, 1)]);
      p.crossRoof(a, 0, l + 1, Pieces.faldon45Tejas, Pieces.esquinaInt45Tejas);
      for (final x in [a, a + 2]) {
        if (x == 0 || x == w) p.ez(Pieces.paredSillar, x, 0, level: l);
        p.ez(Pieces.paredSillar, x, 0, level: l + 1);
      }
    }
    p.steepEndRidge(0, 0, 5, l, skipFirst: true);
    p.steepEndRidge(w, 0, 5, l, skipFirst: true);
    p.steepRoof(Pieces.faldon45Tejas, 0, 0, w, 5, l,
        skip: fronts, ridge: Pieces.cumbrera45Tejas);
    for (var i = 0; i <= w; i++) {
      p.vert(Pieces.posteTroncos, i, 0, level: l);
      p.vert(Pieces.posteTroncos, i, 5, level: l);
    }
    p.chimney(7, 3, 5);
    // Dos pies derechos adentro, hasta el altillo: cargan el techo.
    for (final i in [3, 4]) {
      p.vert(Pieces.posteTroncos, i, 3, level: l);
      p.vert(Pieces.posteTroncos, i, 3, level: l + 1);
    }
    p.free(Pieces.banco, 1.5, 0.6);
    p.free(Pieces.banco, 5.5, 0.6);
    p.free(Pieces.mesaComer, 1.4, 3.4);
    p.free(Pieces.mesaComer, 4.4, 3.4);
    p.free(Pieces.farolCobre, 2.4, 0.35);
    p.free(Pieces.farolCobre, 4.6, 0.35);
    p.free(Pieces.maceta, 2.25, 0.8);
    p.free(Pieces.maceta, 4.75, 0.8);
    return p.done('posada', 'Posada', w + 1, 5);
  }

  /// La casa del sabio: una torre que se abre arriba en un balcón bajo una
  /// aguja grande, y a su pie una casa de tierra con el techo de pasto.
  static Blueprint sage() {
    final p = _Town();
    // La torre ocupa (1..2, 1..2); el balcón la rodea.
    p.floor(Pieces.sueloSillar, 1, 1, 2, 2);
    for (var lv = 0; lv < 4; lv++) {
      final top = lv == 3;
      for (var k = 1; k < 3; k++) {
        final door = lv == 0 && k == 1 || top && k == 2;
        p.ex(
            door
                ? Pieces.marcoPuertaSillar
                : top || lv == k - 1 || lv == 2 && k == 1
                    ? Pieces.marcoVentanaSillar
                    : Pieces.paredSillar,
            k,
            1,
            level: lv,
            yaw: door ? _s : 0);
        p.ex(top ? Pieces.marcoVentanaSillar : Pieces.paredSillar, k, 3,
            level: lv);
        p.ez(
            top || lv == 2 && k == 1 || lv == 1 && k == 2
                ? Pieces.marcoVentanaSillar
                : Pieces.paredSillar,
            1,
            k,
            level: lv);
        p.ez(
            lv == 0 && k == 2
                ? Pieces.arco
                : top
                    ? Pieces.marcoVentanaSillar
                    : Pieces.paredSillar,
            3,
            k,
            level: lv);
      }
      if (lv > 0) {
        p.floor(Pieces.suelo, 1, 1, 2, 2, level: lv, except: {(2, 2)});
        if (!top) p.band(1, 1, 2, 2, lv);
      }
      if (!top) p.ex(Pieces.escaleraMano, 2, 2, level: lv);
    }
    // El balcón: un anillo de una celda con baranda, postes y tornapuntas.
    for (var i = 0; i < 4; i++) {
      for (var j = 0; j < 4; j++) {
        if (i == 0 || i == 3 || j == 0 || j == 3) {
          p.cell(Pieces.suelo, i, j, level: 3);
        }
      }
    }
    p.rails(0, 0, 4, 4, 3);
    p.band(0, 0, 4, 4, 3);
    for (final k in [1, 3]) {
      p.ez(Pieces.vigaDiagonal45, k, 0, level: 2, yaw: _e);
      p.ez(Pieces.vigaDiagonal45, k, 3, level: 2, yaw: _w);
      p.ex(Pieces.vigaDiagonal45, 0, k, level: 2, yaw: _s);
      p.ex(Pieces.vigaDiagonal45, 3, k, level: 2, yaw: _n);
    }
    for (final i in [0, 2, 4]) {
      for (final j in [0, 2, 4]) {
        if (i != 2 || j != 2) p.vert(Pieces.posteTroncos, i, j, level: 3);
      }
    }
    // La aguja: 4 × 4 celdas en dos vueltas.
    p.hipRoof(Pieces.faldon45Tejas, Pieces.esquinaExt45Tejas, 0, 0, 4, 3);
    // El pie derecho del medio la sostiene.
    p.vert(Pieces.posteTroncos, 2, 2, level: 3);
    p.vert(Pieces.posteTroncos, 2, 2, level: 4);
    p.free(Pieces.veletaCobre, 2, 2, h: 4.43);
    // La casa de tierra (4 × 4) al pie.
    p.floor(Pieces.suelo, 3, 0, 4, 4);
    for (var k = 0; k < 4; k++) {
      p.ex(k == 2 ? Pieces.puertaRedonda : Pieces.ventanaRedonda, k + 3, 0,
          yaw: k == 2 ? _s : 0);
      p.ex(k.isOdd ? Pieces.ventanaRedonda : Pieces.paredAdobe, k + 3, 4);
      p.ez(k == 1 || k == 2 ? Pieces.ventanaRedonda : Pieces.paredAdobe, 7, k);
      if (k == 0 || k == 3) p.ez(Pieces.paredAdobe, 3, k);
    }
    for (var k = 1; k < 3; k++) {
      p.cell(Pieces.loma, k + 3, 0, yaw: _n);
      p.cell(Pieces.loma, k + 3, 3, yaw: _s);
      p.cell(Pieces.loma, 3, k, yaw: _e);
      p.cell(Pieces.loma, 6, k, yaw: _w);
      p.cell(Pieces.techoPasto, 4, k, level: 1);
      p.cell(Pieces.techoPasto, 5, k, level: 1);
    }
    p.cell(Pieces.lomaEsquina, 3, 0, yaw: _n);
    p.cell(Pieces.lomaEsquina, 6, 0, yaw: _w);
    p.cell(Pieces.lomaEsquina, 6, 3, yaw: _s);
    p.cell(Pieces.lomaEsquina, 3, 3, yaw: _e);
    p.free(Pieces.farolCobre, 0.4, 0.4, level: 3);
    p.free(Pieces.farolCobre, 3.6, 3.6, level: 3);
    p.free(Pieces.mesaComer, 3.5, 1.4, level: 3);
    p.free(Pieces.telar, 6.3, 3.2);
    p.free(Pieces.mesaComer, 4.6, 2.5);
    p.free(Pieces.cofre, 1.5, 2.5);
    // El sendero y las macetas de la entrada.
    p.cell(Pieces.losas, 1, 0);
    p.cell(Pieces.losas, 2, 0);
    for (var i = 1; i < 6; i++) {
      p.cell(Pieces.losas, i, -1);
    }
    p.free(Pieces.farol, 0.6, -0.4);
    p.free(Pieces.maceta, 4.3, -0.2);
    p.free(Pieces.maceta, 6.4, -0.3);
    p.free(Pieces.banco, 3.2, -0.75);
    return p.done('casa_sabio', 'Casa del sabio', 7, 4);
  }

  /// Herrería: taller abierto bajo un techo grande, con la fragua contra la
  /// pared de piedra y la vivienda al fondo.
  static Blueprint forge() {
    final p = _Town();
    const w = 6;
    // El taller (0..2) queda abierto; la vivienda (3..5), cerrada.
    for (var i = 0; i < 3; i++) {
      for (var j = 0; j < 4; j++) {
        p.cell(Pieces.sueloPiedra, i, j);
      }
    }
    p.floor(Pieces.sueloPiedra, 3, 0, 3, 4);
    for (var i = 0; i < 3; i++) {
      p.ex(Pieces.paredPiedra, i, 4);
      p.ex(i == 0 ? Pieces.marcoPuertaLadrillo : Pieces.marcoVentanaLadrillo,
          i + 3, 0,
          yaw: i == 0 ? _s : 0);
      p.ex(i == 1 ? Pieces.marcoVentanaLadrillo : Pieces.paredLadrillo, i + 3,
          4);
    }
    for (var j = 0; j < 4; j++) {
      p.ez(j == 1 ? Pieces.arco : Pieces.paredPiedra, 3, j);
    }
    p.steepEnd(w, 0, 4, 0, Pieces.paredLadrillo, Pieces.marcoVentanaLadrillo,
        gable: Pieces.hastial45Ladrillo);
    // El lado abierto: postes, una viga y el triángulo de tablas arriba.
    for (final (i, j) in [(0, 0), (3, 0), (0, 2), (0, 4)]) {
      p.vert(Pieces.posteTroncos, i, j);
    }
    for (var i = 0; i < 3; i++) {
      p.ex(Pieces.vigaTroncos, i, 0, level: 1);
    }
    p.ez(Pieces.vigaTroncos, 0, 1, level: 1);
    p.ez(Pieces.vigaTroncos, 0, 2, level: 1);
    p.ez(Pieces.hastial45, 0, 1, level: 1, yaw: _w);
    p.ez(Pieces.hastial45, 0, 2, level: 1, yaw: _e);
    p.ez(Pieces.vigaDiagonal45, 0, 0, level: 1, yaw: _w);
    p.ez(Pieces.vigaDiagonal45, 0, 3, level: 1, yaw: _e);
    // Un hastial cruzado sobre la puerta de la vivienda.
    p.steepRoof(Pieces.faldon45Tejas, 0, 0, w, 4, 0,
        skip: {(3, 0), (4, 0), (3, 1), (4, 1)});
    p.steepFront(3, 0, 1, gable: Pieces.hastial45Ladrillo);
    p.crossRoof(3, 0, 1, Pieces.faldon45Tejas, Pieces.esquinaInt45Tejas);
    p.ez(Pieces.paredLadrillo, 3, 0, level: 1);
    p.ez(Pieces.paredLadrillo, 5, 0, level: 1);
    // La fragua: la chimenea grande contra la pared del fondo.
    p.chimney(1, 4, 4);
    for (final (i, j) in [(3, -1), (3, -2), (2, -1), (1, -1), (0, -1)]) {
      p.cell(Pieces.adoquines, i, j);
    }
    p.free(Pieces.horno, 1.5, 3.5);
    p.free(Pieces.yunque, 1.2, 2.1);
    p.free(Pieces.mesa, 0.6, 3.4);
    p.free(Pieces.lenera, 2.4, 0.9, yaw: _w);
    p.free(Pieces.cofre, 0.5, 1.1);
    p.free(Pieces.farol, 4.75, -0.35);
    p.free(Pieces.banco, 5.55, -0.35);
    return p.done('herreria', 'Herrería', w, 5);
  }

  /// Campamento del lomo de un titán: plataformas sobre pilotes a tres
  /// alturas, unidas por escaleras y un puente, con un refugio, una casa de
  /// troncos y una vigía con techo de paja.
  static Blueprint titanCamp() {
    final p = _Town();
    // La plataforma baja, con el refugio atrás.
    p.deck(0, 1, 4, 3, 1);
    p.hut(0, 2, 1, Pieces.marcoPuertaTroncos);
    p.rails(0, 1, 4, 3, 1, open: {(1, 1, true), (4, 2, false)});
    p.cell(Pieces.escalera, 1, 0, yaw: _n);
    // El puente: dos tramos y la escalera que llega a la alta.
    for (var i = 4; i < 7; i++) {
      p.cell(i < 6 ? Pieces.suelo : Pieces.escalera, i, 2,
          level: 1, yaw: i < 6 ? 0 : _e);
      if (i == 6) continue;
      for (final j in [2, 3]) {
        p.ex(Pieces.baranda, i, j, level: 1);
        p.ex(Pieces.vigaTroncos, i, j, level: 1);
      }
    }
    p.vert(Pieces.piloteTronco, 6, 2);
    p.vert(Pieces.piloteTronco, 6, 3);
    // La plataforma alta y su casa de troncos.
    p.deck(7, 1, 4, 4, 2);
    p.ex(Pieces.marcoPuertaTroncos, 8, 3, level: 2, yaw: _s);
    p.ex(Pieces.marcoVentanaTroncos, 9, 3, level: 2);
    p.ex(Pieces.marcoVentanaTroncos, 10, 3, level: 2);
    for (var i = 8; i < 11; i++) {
      p.ex(i == 9 ? Pieces.marcoVentanaTroncos : Pieces.paredTroncos, i, 5,
          level: 2);
    }
    for (var j = 3; j < 5; j++) {
      p.ez(Pieces.paredTroncos, 8, j, level: 2);
      p.ez(j == 3 ? Pieces.marcoVentanaTroncos : Pieces.paredTroncos, 11, j,
          level: 2);
    }
    p.rails(7, 1, 4, 4, 2, open: {(7, 2, false)});
    // La vigía, encima de la casa.
    p.cell(Pieces.escalera, 7, 4, level: 2, yaw: _e);
    p.floor(Pieces.suelo, 8, 3, 3, 2, level: 3);
    p.band(8, 3, 3, 2, 3);
    p.rails(8, 3, 3, 2, 3, open: {(8, 4, false)});
    p.tent(9, 3, 3);
    p.free(Pieces.farol, 3.6, 1.4, level: 1);
    p.free(Pieces.lenera, 3.4, 3.4, level: 1);
    p.free(Pieces.farolCobre, 7.4, 1.4, level: 2);
    p.free(Pieces.banco, 8.3, 1.4, level: 2);
    p.free(Pieces.mesaComer, 9.4, 2.1, level: 2);
    p.free(Pieces.maceta, 10.6, 1.4, level: 2);
    p.free(Pieces.maceta, 10.6, 2.6, level: 2);
    p.free(Pieces.farolCobre, 8.4, 3.35, level: 3);
    return p.done('campamento_lomo', 'Campamento del lomo', 11, 5);
  }
}

/// Ayuda para armar casas en celdas y niveles: además de poner piezas,
/// sabe de techos empinados, hastiales, plataformas y chimeneas.
class _Town {
  final List<PlanPiece> pieces = [];
  static const c = BaseRules.cell, l = BuildGrid.level;
  static const _n = 0.0, _s = math.pi, _e = -math.pi / 2, _w = math.pi / 2;

  void _add(String t, double x, double z, double h, double yaw) =>
      pieces.add((type: t, x: x, z: z, h: h, yaw: yaw % (2 * math.pi)));

  void cell(String t, int i, int j, {int level = 0, double yaw = 0}) =>
      _add(t, (i + 0.5) * c, (j + 0.5) * c, level * l, yaw);

  void ex(String t, int i, int j,
          {int level = 0, double yaw = 0, double dh = 0, double dz = 0}) =>
      _add(t, (i + 0.5) * c, j * c + dz, level * l + dh, yaw);

  void ez(String t, int i, int j,
          {int level = 0, double yaw = math.pi / 2, double dh = 0}) =>
      _add(t, i * c, (j + 0.5) * c, level * l + dh, yaw);

  void vert(String t, int i, int j, {int level = 0}) =>
      _add(t, i * c, j * c, level * l, 0);

  /// Mueble en (x, z) en celdas, a [h] sobre el nivel.
  void free(String t, double x, double z,
          {int level = 0, double yaw = 0, double h = 0}) =>
      _add(t, x * c, z * c, level * l + h, yaw);

  void floor(String t, int i0, int j0, int w, int d,
      {int level = 0, Set<(int, int)> except = const {}}) {
    for (var i = i0; i < i0 + w; i++) {
      for (var j = j0; j < j0 + d; j++) {
        if (!except.contains((i, j))) cell(t, i, j, level: level);
      }
    }
  }

  /// Postes de tronco en las esquinas.
  void corners(List<(int, int)> at, int level) {
    for (final (i, j) in at) {
      vert(Pieces.posteTroncos, i, j, level: level);
    }
  }

  /// La faja de vigas que separa un piso del otro.
  void band(int i0, int j0, int w, int d, int level) {
    for (var i = i0; i < i0 + w; i++) {
      ex(Pieces.vigaTroncos, i, j0, level: level);
      ex(Pieces.vigaTroncos, i, j0 + d, level: level);
    }
    for (var j = j0; j < j0 + d; j++) {
      ez(Pieces.vigaTroncos, i0, j, level: level);
      ez(Pieces.vigaTroncos, i0 + w, j, level: level);
    }
  }

  /// Techo a 45° con el caballete en x sobre las paredes de [level]: cada
  /// fila sube un nivel. Con fondo impar, la del medio es [ridge].
  void steepRoof(String t, int i0, int j0, int w, int d, int level,
      {Set<(int, int)> skip = const {}, String? ridge}) {
    for (var i = i0; i < i0 + w; i++) {
      for (var r = 0; r < d ~/ 2; r++) {
        if (!skip.contains((i, j0 + r))) {
          cell(t, i, j0 + r, level: level + r, yaw: _n);
        }
        cell(t, i, j0 + d - 1 - r, level: level + r, yaw: _s);
      }
      if (d.isOdd) cell(ridge!, i, j0 + d ~/ 2, level: level + d ~/ 2 - 1);
    }
  }

  /// Un costado con techo a 45° de cuatro celdas de fondo.
  void steepEnd(int i, int j0, int d, int level, String wall, String window,
      {String gable = Pieces.hastial45, bool skipFirst = false}) {
    for (var r = 0; r < d ~/ 2; r++) {
      for (final (j, yaw) in [(j0 + r, _w), (j0 + d - 1 - r, _e)]) {
        if (skipFirst && j == j0) continue;
        for (var k = 0; k < r; k++) {
          ez(k == 0 ? window : wall, i, j, level: level + k);
        }
        ez(gable, i, j, level: level + r, yaw: yaw);
      }
    }
  }

  /// Lo mismo con fondo impar: la celda del medio termina en pico.
  void steepEndRidge(int i, int j0, int d, int level,
      {bool skipFirst = false}) {
    final m = d ~/ 2;
    for (var r = 0; r < m; r++) {
      for (final (j, yaw) in [(j0 + r, _w), (j0 + d - 1 - r, _e)]) {
        if (skipFirst && j == j0) continue;
        for (var k = 0; k < r; k++) {
          ez(Pieces.marcoVentanaSillar, i, j, level: level + k);
        }
        ez(Pieces.hastial45, i, j, level: level + r, yaw: yaw);
      }
    }
    for (var k = 0; k < m - 1; k++) {
      ez(k == 0 ? Pieces.marcoVentanaSillar : Pieces.paredSillar, i, j0 + m, level: level + k);
    }
    ez(Pieces.hastialCumbrera45, i, j0 + m, level: level + m - 1);
  }

  /// El hastial de un techo cruzado de dos celdas en el frente.
  void steepFront(int i, int j, int level, {String gable = Pieces.hastial45}) {
    ex(gable, i, j, level: level, yaw: 0);
    ex(gable, i + 1, j, level: level, yaw: _s);
  }

  /// El techo cruzado de dos celdas que nace en el frente (fila [j]) y se
  /// encuentra con el grande en la fila siguiente.
  void crossRoof(int i, int j, int level, String roof, String valley) {
    cell(roof, i, j, level: level, yaw: _e);
    cell(roof, i + 1, j, level: level, yaw: _w);
    cell(valley, i, j + 1, level: level, yaw: _n);
    cell(valley, i + 1, j + 1, level: level, yaw: _w);
  }

  /// Techo a cuatro aguas de [n] × [n] celdas (n par): cada vuelta sube un
  /// nivel.
  void hipRoof(String roof, String corner, int i0, int j0, int n, int level) {
    for (var r = 0; r < n ~/ 2; r++) {
      final a = r, b = n - 1 - r;
      cell(corner, i0 + a, j0 + a, level: level + r, yaw: _n);
      cell(corner, i0 + b, j0 + a, level: level + r, yaw: _w);
      cell(corner, i0 + b, j0 + b, level: level + r, yaw: _s);
      cell(corner, i0 + a, j0 + b, level: level + r, yaw: _e);
      for (var k = a + 1; k < b; k++) {
        cell(roof, i0 + k, j0 + a, level: level + r, yaw: _n);
        cell(roof, i0 + k, j0 + b, level: level + r, yaw: _s);
        cell(roof, i0 + a, j0 + k, level: level + r, yaw: _e);
        cell(roof, i0 + b, j0 + k, level: level + r, yaw: _w);
      }
    }
  }

  /// Una chimenea en la celda (i, j), por fuera de la pared: [levels] pisos
  /// de ladrillo y encima el tiro.
  void chimney(int i, int j, int levels) {
    for (var k = 0; k < levels; k++) {
      cell(Pieces.bloqueLadrillo, i, j, level: k);
    }
    free(Pieces.maceta, i + 0.5, j + 0.5, level: levels);
  }

  /// Una plataforma sobre pilotes, con tornapuntas.
  void deck(int i0, int j0, int w, int d, int level) {
    floor(Pieces.suelo, i0, j0, w, d, level: level);
    band(i0, j0, w, d, level);
    for (final i in {i0, i0 + w}) {
      for (final j in {j0, j0 + d}) {
        for (var k = 0; k < level; k++) {
          vert(Pieces.piloteTronco, i, j, level: k);
        }
      }
    }
    for (final j in [j0, j0 + d]) {
      ex(Pieces.vigaDiagonal45, i0, j, level: level - 1, yaw: _n);
      ex(Pieces.vigaDiagonal45, i0 + w - 1, j, level: level - 1, yaw: _s);
    }
    for (final i in [i0, i0 + w]) {
      ez(Pieces.vigaDiagonal45, i, j0, level: level - 1, yaw: _w);
      ez(Pieces.vigaDiagonal45, i, j0 + d - 1, level: level - 1, yaw: _e);
    }
  }

  /// La baranda alrededor de un piso, donde no haya ya una pared. [open]:
  /// los bordes que quedan libres (celda y si corren en x).
  void rails(int i0, int j0, int w, int d, int level,
      {Set<(int, int, bool)> open = const {}}) {
    for (var i = i0; i < i0 + w; i++) {
      for (final j in [j0, j0 + d]) {
        if (!open.contains((i, j, true)) &&
            !_walled((i + 0.5) * c, j * c, level * l)) {
          ex(Pieces.baranda, i, j, level: level);
        }
      }
    }
    for (var j = j0; j < j0 + d; j++) {
      for (final i in [i0, i0 + w]) {
        if (!open.contains((i, j, false)) &&
            !_walled(i * c, (j + 0.5) * c, level * l)) {
          ez(Pieces.baranda, i, j, level: level);
        }
      }
    }
  }

  /// Un refugio de 2 × 2 de troncos con techo de paja empinado.
  void hut(int i, int j, int level, String door) {
    ex(door, i, j, level: level, yaw: _s);
    ex(Pieces.marcoVentanaTroncos, i + 1, j, level: level);
    ex(Pieces.paredTroncos, i, j + 2, level: level);
    ex(Pieces.paredTroncos, i + 1, j + 2, level: level);
    for (final x in [i, i + 2]) {
      ez(Pieces.hastial45, x, j, level: level, yaw: _w);
      ez(Pieces.hastial45, x, j + 1, level: level, yaw: _e);
    }
    steepRoof(Pieces.faldon45Paja, i, j, 2, 2, level);
  }

  /// Un techo de paja sobre cuatro postes.
  void tent(int i, int j, int level) {
    for (final a in [i, i + 2]) {
      for (final b in [j, j + 2]) {
        vert(Pieces.posteTroncos, a, b, level: level);
      }
      ez(Pieces.vigaDiagonal45, a, j, level: level + 1, yaw: _w);
      ez(Pieces.vigaDiagonal45, a, j + 1, level: level + 1, yaw: _e);
    }
    steepRoof(Pieces.faldon45Paja, i, j, 2, 2, level);
  }

  /// ¿Hay ya una pieza de borde que no es viga en (x, z) a la altura [h]?
  bool _walled(double x, double z, double h) => pieces.any((p) =>
      (p.x - x).abs() < 1e-6 &&
      (p.z - z).abs() < 1e-6 &&
      (p.h - h).abs() < 1e-6 &&
      Pieces.of(p.type)!.snap == Snap.edge &&
      !BuildSupport.beam(p.type));

  /// El plano de [w] × [d] celdas. Lo que sale por delante (z negativo: el
  /// sendero, un farol) entra en la huella: se corre todo hacia atrás.
  Blueprint done(String id, String name, int w, int d) {
    final front =
        pieces.map((p) => (p.z / c + 1e-6).floor()).reduce(math.min);
    final k = math.max(0, -front);
    return Blueprint(id, name, w, d + k, [
      for (final p in pieces)
        (type: p.type, x: p.x, z: p.z + k * c, h: p.h, yaw: p.yaw),
    ]);
  }
}
