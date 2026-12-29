import 'dart:math' as math;

import 'base_grid.dart';
import 'build_grid.dart';
import 'pieces.dart';

/// Seguir construyendo con el clic mantenido (`construccion_v3.md` §12):
/// la pieza recién puesta marca una línea o un plano, y arrastrar la
/// mirada pone la siguiente al lado, una tras otra y sin saltos.
///
/// - Un poste o pilar sigue en su **vertical** (hacia abajo por un
///   acantilado o hacia arriba).
/// - Una pared sigue en su **plano**: a lo largo y en alto. Una viga o una
///   cerca, solo a lo largo.
/// - Un piso o un techo sigue en su **nivel**, también sobre el vacío.
///
/// Cuenta lo que se movió la mirada desde el clic, no dónde pega: un clic
/// corto nunca pone de más. Dart puro.
class BuildDrag {
  BuildDrag._(this.def, this._kind, this.at, this._a0, this._b0);

  final PieceDef def;
  final _Sheet _kind;

  /// El último lugar por el que pasó.
  Placement at;
  final double _a0, _b0;
  int _a = 0, _b = 0;

  /// Empieza en [place] mirando desde [eye] hacia [dir] (x, alto, z del
  /// marco de la obra). null: esa pieza no se arrastra.
  static BuildDrag? start(PieceDef def, Placement place, (double, double, double) eye,
      (double, double, double) dir) {
    final kind = _kindOf(def, place);
    if (kind == null) return null;
    final p = _look(kind, place, eye, dir);
    return p == null ? null : BuildDrag._(def, kind, place, p.$1, p.$2);
  }

  /// Si [d] se arrastra: lo que arma una obra. Las vallas y los caminos
  /// no (siguen el terreno), ni las puertas, muebles y máquinas.
  static bool works(PieceDef d) => switch (d.category) {
        PieceCategory.floors ||
        PieceCategory.blocks ||
        PieceCategory.walls ||
        PieceCategory.roofs ||
        PieceCategory.foundations =>
          !d.isPath && d.walk != WalkShape.stair && d.snap != Snap.free,
        _ => false,
      };

  /// Un poste, pilar o pilote: algo alto en una esquina de la grilla.
  static bool isPost(PieceDef d) =>
      works(d) &&
      d.snap == Snap.vertex &&
      d.modelRadius <= 0.3 &&
      d.modelHeight / BaseRules.modelLevel > 0.75;

  static _Sheet? _kindOf(PieceDef d, Placement place) {
    if (place.free || place.slot == null || !works(d)) return null;
    final tall = d.modelHeight / BaseRules.modelLevel > 0.75;
    return switch (d.snap) {
      Snap.vertex => isPost(d) ? _Sheet.column : null,
      Snap.edge => tall && !BuildGrid.isBeam(d) ? _Sheet.wall : _Sheet.rail,
      Snap.cell => _Sheet.floor,
      Snap.free => null,
    };
  }

  /// Adónde apunta la mirada en la línea o el plano, en casillas.
  static (double, double)? _look(_Sheet kind, Placement p,
      (double, double, double) eye, (double, double, double) dir) {
    const c = BuildGrid.cell, l = BuildGrid.level;
    final (ex, eh, ez) = eye;
    final (dx, dh, dz) = dir;
    switch (kind) {
      case _Sheet.column:
        // El punto de la vertical más cerca de la mirada (en el plano).
        final flat = dx * dx + dz * dz;
        if (flat < 1e-3) return null;
        final t = ((p.x - ex) * dx + (p.z - ez) * dz) / flat;
        if (t <= 0) return null;
        return (0, (eh + dh * t) / l);
      case _Sheet.wall || _Sheet.rail:
        final ax = math.cos(p.yaw), az = math.sin(p.yaw);
        // La normal de la pared, en el plano.
        final along = dx * -az + dz * ax;
        if (along.abs() < 0.03) return null;
        final t = ((p.x - ex) * -az + (p.z - ez) * ax) / along;
        if (t <= 0) return null;
        final u = ((ex + dx * t) * ax + (ez + dz * t) * az) / c;
        return (u, kind == _Sheet.rail ? 0 : (eh + dh * t) / l);
      case _Sheet.floor:
        if (dh.abs() < 0.03) return null;
        final t = (p.h - eh) / dh;
        if (t <= 0) return null;
        return ((ex + dx * t) / c, (ez + dz * t) / c);
    }
  }

  /// La casilla que sigue hacia donde se mira ahora, o null si ya está
  /// ahí. No avanza: eso lo hace [advance] cuando se puso (o ya había una).
  Placement? next((double, double, double) eye, (double, double, double) dir) {
    final p = _look(_kind, at, eye, dir);
    if (p == null) return null;
    final da = (p.$1 - _a0).round().clamp(-most, most) - _a;
    final db = (p.$2 - _b0).round().clamp(-most, most) - _b;
    if (da == 0 && db == 0) return null;
    return da.abs() > db.abs() ? _step(da.sign, 0) : _step(0, db.sign);
  }

  /// Lo más lejos que llega un arrastre (casillas).
  static const most = 40;

  Placement _step(int a, int b) {
    const c = BuildGrid.cell, l = BuildGrid.level;
    var x = at.x, z = at.z;
    var level = at.level;
    if (_kind == _Sheet.floor) {
      x += a * c;
      z += b * c;
    } else {
      x += a * c * math.cos(at.yaw);
      z += a * c * math.sin(at.yaw);
      level += b;
    }
    return (
      x: x,
      z: z,
      h: at.h + (level - at.level) * l,
      yaw: at.yaw,
      level: level,
      slot: BuildGrid.slotOf(def, x, z, at.yaw, level),
      free: false,
    );
  }

  /// Pasa a [place] (el que dio [next]).
  void advance(Placement place) {
    const c = BuildGrid.cell;
    if (_kind == _Sheet.floor) {
      _a += ((place.x - at.x) / c).round();
      _b += ((place.z - at.z) / c).round();
    } else {
      final d = (place.x - at.x) * math.cos(at.yaw) +
          (place.z - at.z) * math.sin(at.yaw);
      _a += (d / c).round();
      _b += place.level - at.level;
    }
    at = place;
  }

  /// Si la pieza quedaría enterrada con el suelo a [ground]: ahí se corta
  /// el arrastre. Bajando un poste, si su pie ya queda bajo el suelo: el
  /// tramo de arriba se ajustó y ya lo toca.
  bool buried(Placement p, double ground) =>
      (_kind == _Sheet.column && p.level < at.level && ground >= p.h) ||
      ground >
      p.h +
          (_kind == _Sheet.column || _kind == _Sheet.wall
              ? BuildGrid.level - 0.05
              : 0.35);
}

enum _Sheet { column, wall, rail, floor }
