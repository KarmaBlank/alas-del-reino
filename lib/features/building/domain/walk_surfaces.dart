import 'dart:math' as math;

import 'base_grid.dart';

/// Cómo se pisa una pieza (`construccion.md` §7).
enum WalkShape {
  /// No se pisa (paredes, muebles, vallas: esas chocan de costado).
  none,

  /// Losa fina: suelos y techos planos. Tapa a 0,03 u.
  slab,

  /// Bloque de un nivel entero: tapa a 0,42 u.
  block,

  /// Medio bloque: tapa a 0,21 u.
  halfBlock,

  /// Escalera inclinada: sube un nivel a lo largo de su z local (de −z a
  /// +z), de lado a lado de su celda.
  stair,

  /// Faldón de techo: sube de −z (alero, sobre la pared) a +z (caballete).
  roof,

  /// Escalera de mano: se trepa (§7), no se pisa.
  ladder,

  /// Faldón de 45° (`construccion_v3.md` §2.1): como [roof], pero sube
  /// 0,47 (modelo) en vez de 0,24.
  roof45,

  /// Esquina exterior de techo (limatesa, 2b): alero en −z y en −x, sube
  /// hacia la esquina +x +z; el alto es el del faldón por el lado que
  /// menos sube.
  roofOut,

  /// Esquina interior (limahoya, 2b): baja solo en la esquina −x −z; el
  /// alto es el del faldón por el lado que más sube.
  roofIn,
  roofOut45,
  roofIn45;

  /// Faldones y esquinas de techo.
  bool get isRoof => index >= roof.index && this != ladder;

  /// Lo que sube (modelo): 0,24 a 26°, 0,47 a 45°.
  double get roofRise =>
      this == roof45 || this == roofOut45 || this == roofIn45 ? 0.47 : 0.24;
}

/// Una pieza que se pisa, en el plano de su base: punto (x, z), alto de
/// su pie [h] y giro [yaw] (como `PieceRecord`).
typedef WalkPiece = ({
  int id,
  double x,
  double z,
  double h,
  double yaw,
  WalkShape shape,
});

/// Una escalera de mano encontrada: su pie, su tapa y hacia dónde mira el
/// que la trepa (dirección en el plano, unitaria).
typedef LadderHit = ({int id, double bottom, double top, double fx, double fz});

/// Las superficies que se pisan de una base, en una tabla por celda
/// (`construccion.md` §7). Se arma cuando la base cambia; preguntar es
/// O(piezas de la celda). Dart puro.
class WalkSurfaces {
  WalkSurfaces(Iterable<WalkPiece> pieces) {
    for (final p in pieces) {
      if (p.shape == WalkShape.none) continue;
      // Caja que ocupa en el plano (girada): se anota en todas sus celdas.
      final r = p.shape.isRoof
          ? _c * 0.75
          : _c * 0.72;
      final i0 = ((p.x - r) / _c).floor(), i1 = ((p.x + r) / _c).floor();
      final j0 = ((p.z - r) / _c).floor(), j1 = ((p.z + r) / _c).floor();
      for (var i = i0; i <= i1; i++) {
        for (var j = j0; j <= j1; j++) {
          (_cells[_key(i, j)] ??= []).add(p);
        }
      }
      if (p.shape == WalkShape.ladder) _ladders.add(p);
    }
  }

  static const _c = BaseRules.cell, level = BaseRules.wallHeight;

  /// Medidas de las piezas en unidades de modelo × esto (§3.1).
  static const _k = BaseRules.scale;

  /// Lo que sube el viajero sin saltar (un escalón). Es de la física: no
  /// crece con la obra (§3.1).
  static const stepUp = 0.22;

  /// Grosor de la tapa de un suelo.
  static const slabTop = 0.03 * _k;

  /// Velocidad al trepar una escalera de mano (u/s).
  static const climbSpeed = 1.2;

  /// Qué tan cerca de la escalera de mano hay que estar para trepar.
  static const ladderReach = 0.16 * _k;

  final Map<int, List<WalkPiece>> _cells = {};
  final List<WalkPiece> _ladders = [];

  bool get isEmpty => _cells.isEmpty;

  static int _key(int i, int j) => (i + 32768) * 65536 + (j + 32768);

  /// El punto (x, z) en el marco de la pieza [p]: (a lo largo, de frente).
  static (double, double) local(WalkPiece p, double x, double z) {
    final dx = x - p.x, dz = z - p.z;
    final c = math.cos(p.yaw), s = math.sin(p.yaw);
    return (dx * c + dz * s, -dx * s + dz * c);
  }

  /// La tapa de [p] en (x, z) (alto sobre el centro de la base), o null
  /// si (x, z) cae fuera de ella.
  static double? topOf(WalkPiece p, double x, double z) {
    final (lx, lz) = local(p, x, z);
    const half = _c / 2;
    switch (p.shape) {
      case WalkShape.none || WalkShape.ladder:
        return null;
      case WalkShape.slab:
        if (lx.abs() > half || lz.abs() > half) return null;
        return p.h + slabTop;
      case WalkShape.block:
        if (lx.abs() > half || lz.abs() > half) return null;
        return p.h + level;
      case WalkShape.halfBlock:
        if (lx.abs() > half || lz.abs() > half) return null;
        return p.h + level / 2;
      case WalkShape.stair:
        if (lx.abs() > half || lz.abs() > half) return null;
        // La rampa se camina lisa (los escalones son del dibujo).
        final t = ((lz + half) / _c).clamp(0.0, 1.0);
        return p.h + level * t + 0.01;
      case WalkShape.roof || WalkShape.roof45:
        // Como el faldón de `PieceMeshes._roof`: alero en −z con 0,07 u de
        // vuelo, caballete en +z.
        const over = 0.07 * _k;
        final rise = p.shape.roofRise * _k;
        if (lx.abs() > half + 0.02 * _k || lz > half || lz < -half - over) {
          return null;
        }
        final k = (lz + half + over) / (_c + over);
        return p.h + level + (-0.02 + 0.03) * _k + rise * k;
      case WalkShape.roofOut ||
            WalkShape.roofOut45 ||
            WalkShape.roofIn ||
            WalkShape.roofIn45:
        // Dos faldones que se cruzan en la diagonal (`_v3RoofCorner`).
        const over = 0.07 * _k;
        final outer =
            p.shape == WalkShape.roofOut || p.shape == WalkShape.roofOut45;
        final lo = outer ? -half - over : -half;
        if (lx > half || lz > half || lx < lo || lz < lo) return null;
        final kx = (lx + half + over) / (_c + over);
        final kz = (lz + half + over) / (_c + over);
        final k = outer ? math.min(kx, kz) : math.max(kx, kz);
        return p.h + level + (-0.02 + 0.03) * _k + p.shape.roofRise * _k * k;
    }
  }

  /// La superficie más alta en (x, z) que no pase de [feet] + [stepUp]
  /// (§7), o null si no hay ninguna (manda el terreno).
  double? floorAt(double x, double z, double feet) {
    final list = _cells[_key((x / _c).floor(), (z / _c).floor())];
    if (list == null) return null;
    double? best;
    for (final p in list) {
      final t = topOf(p, x, z);
      if (t == null || t > feet + stepUp) continue;
      if (best == null || t > best) best = t;
    }
    return best;
  }

  /// El techo sobre (x, z): de la cara de abajo del faldón más bajo a lo
  /// más alto de la columna, o null si ahí no hay techo.
  ({double under, double top})? roofSpan(double x, double z) {
    final list = _cells[_key((x / _c).floor(), (z / _c).floor())];
    if (list == null) return null;
    double? under;
    var top = 0.0;
    for (final p in list) {
      if (!p.shape.isRoof) continue;
      final t = topOf(p, x, z);
      if (t == null) continue;
      if (under == null || t - 0.09 * _k < under) under = t - 0.09 * _k;
      top = math.max(top, t);
    }
    return under == null ? null : (under: under, top: top);
  }

  /// Lo que mide el cuerpo del viajero de los pies a la cabeza, para
  /// golpearse con un piso de arriba (§7.1).
  static const head = 0.45;

  /// Hasta dónde pueden subir los pies en (x, z) sin meter la cabeza en
  /// una pieza de arriba (§7.1): un piso alto, un bloque, una escalera o
  /// un techo cuya cara de abajo quede sobre [feet]. null si no hay nada
  /// encima. Saltando, el cuerpo da contra eso y vuelve a caer.
  double? headroom(double x, double z, double feet) {
    final list = _cells[_key((x / _c).floor(), (z / _c).floor())];
    if (list == null) return null;
    double? best;
    for (final p in list) {
      final t = topOf(p, x, z);
      if (t == null) continue;
      // La cara de abajo: el pie de la pieza; la del techo, bajo el faldón.
      final under =
          p.shape.isRoof
              ? t - 0.09 * _k
              : p.h;
      if (under <= feet + 0.05) continue;
      final most = under - head;
      if (best == null || most < best) best = most;
    }
    return best;
  }

  /// La escalera de mano que se puede trepar desde (x, z) con los pies en
  /// [feet], o null. Se trepa desde su frente (+z local), a menos de
  /// [ladderReach], entre su pie y su tapa.
  LadderHit? ladderAt(double x, double z, double feet) {
    for (final p in _ladders) {
      final (lx, lz) = local(p, x, z);
      if (lx.abs() > _c / 2 - 0.04 * _k) continue;
      if (lz < -0.02 || lz > ladderReach) continue;
      final top = p.h + level;
      if (feet < p.h - 0.05 || feet > top + 0.02) continue;
      // Mirando hacia la escalera: −z local en el plano de la base.
      final c = math.cos(p.yaw), s = math.sin(p.yaw);
      return (id: p.id, bottom: p.h, top: top, fx: s, fz: -c);
    }
    return null;
  }

  /// El piso de quien está en una escalera de mano [l] con los pies en
  /// [feet] y empuja [push] (−1 atrás, 0 nada, 1 adelante) durante [dt]
  /// (un paso fijo): sube, baja o se queda colgado. Arriba, se pasa al
  /// tope + un escalón para salir caminando al piso de encima.
  static double climb(LadderHit l, double feet, double push, double dt) {
    if (push > 0.2) {
      return math.min(l.top + 0.02, feet + climbSpeed * dt * push);
    }
    if (push < -0.2) {
      return math.max(l.bottom, feet + climbSpeed * dt * push);
    }
    return feet;
  }
}
