import 'dart:math' as math;

import '../../building/domain/base_grid.dart';
import '../../building/domain/build_state.dart';
import '../../building/domain/build_support.dart';
import '../../building/domain/pieces.dart';

/// Lo que la balsa es para la física: su forma, su carga y hacia dónde va
/// la proa, en el marco de su obra. Sale de las piezas; no se guarda.
class RaftLayout {
  const RaftLayout({
    required this.cx,
    required this.cz,
    required this.bowX,
    required this.bowZ,
    required this.halfLength,
    required this.halfWidth,
    required this.load,
    required this.sails,
    required this.oar,
  });

  /// El centro de los troncos y la proa (unitaria).
  final double cx, cz, bowX, bowZ;
  final double halfLength, halfWidth;

  /// Lo cargada que va: 0 vacía, 1 en el tope.
  final double load;
  final int sails;

  /// La espadilla (id de la pieza), o null.
  final int? oar;
}

/// Las reglas de armar una balsa (`balsa_y_viento.md` §2).
abstract final class RaftRules {
  static const carrierPrefix = 'balsa:';
  static bool isRaft(String? carrier) =>
      carrier != null && carrier.startsWith(carrierPrefix);

  /// Lo que aguanta cada tronco y la hondura mínima donde nace (u).
  static const perLog = 6.0, minDepth = 0.6;

  /// Hasta dónde llega desde su centro (u).
  static const maxSpan = 9.0;

  static const needsWater = 'La balsa va en el agua, donde haya hondura';
  static const tooHeavy = 'La balsa no aguanta más peso';
  static const offDeck = 'Va sobre los troncos';
  static const apart = 'Los troncos van pegados a la balsa';
  static const splits = 'La balsa se partiría';
  static const holds = 'Tiene algo encima';

  static (int, int) cellOf(double x, double z) =>
      ((x / BaseRules.cell).floor(), (z / BaseRules.cell).floor());

  static double weightOf(PieceDef d) {
    if (d.id == Pieces.balsaTroncos) return 0;
    if (d.stone || d.cost.keys.any(BuildSupport.heavy.contains)) return 3;
    return 1;
  }

  static Set<(int, int)> logsOf(Iterable<PieceRecord> pieces) => {
    for (final p in pieces)
      if (p.type == Pieces.balsaTroncos) cellOf(p.x, p.z),
  };

  static double _weight(Iterable<PieceRecord> pieces) =>
      pieces.fold(0, (s, p) => s + weightOf(p.def));

  /// Por qué no se puede poner [def] en (x, z), o null.
  static String? placeProblem(
      Iterable<PieceRecord> pieces, PieceDef def, double x, double z) {
    final logs = logsOf(pieces);
    final (i, j) = cellOf(x, z);
    if (math.sqrt(x * x + z * z) > maxSpan) return 'La balsa ya es muy grande';
    if (def.id == Pieces.balsaTroncos) {
      if (logs.isEmpty) return null;
      return _around(i, j).any(logs.contains) ? null : apart;
    }
    // Un borde o una esquina toca varias celdas: basta una con troncos.
    const e = 0.05;
    final on = [
      for (final dx in const [-e, e])
        for (final dz in const [-e, e]) cellOf(x + dx, z + dz),
    ].any(logs.contains);
    if (!on) return offDeck;
    if (_weight(pieces) + weightOf(def) > logs.length * perLog) {
      return tooHeavy;
    }
    return null;
  }

  /// Por qué no se puede quitar [gone], o null.
  static String? removeProblem(Iterable<PieceRecord> pieces, PieceRecord gone) {
    if (gone.type != Pieces.balsaTroncos) return null;
    final rest = [
      for (final p in pieces)
        if (p.id != gone.id) p,
    ];
    if (rest.isEmpty) return null;
    final logs = logsOf(rest);
    if (logs.isEmpty) return holds;
    final others = rest.where((p) => p.type != Pieces.balsaTroncos);
    if (_weight(rest) > logs.length * perLog) return tooHeavy;
    for (final p in others) {
      if (placeProblem(
              rest.where((q) => q.type == Pieces.balsaTroncos), p.def, p.x,
              p.z) ==
          offDeck) {
        return holds;
      }
    }
    final seen = <(int, int)>{logs.first};
    final todo = [logs.first];
    while (todo.isNotEmpty) {
      final (i, j) = todo.removeLast();
      for (final n in _around(i, j)) {
        if (logs.contains(n) && seen.add(n)) todo.add(n);
      }
    }
    return seen.length == logs.length ? null : splits;
  }

  static List<(int, int)> _around(int i, int j) =>
      [(i + 1, j), (i - 1, j), (i, j + 1), (i, j - 1)];

  /// La forma de la balsa. La proa queda del lado contrario a la
  /// espadilla; sin ella, hacia el norte de la obra.
  static RaftLayout? layout(Iterable<PieceRecord> pieces) {
    final logs = logsOf(pieces);
    if (logs.isEmpty) return null;
    const c = BaseRules.cell;
    var sx = 0.0, sz = 0.0;
    for (final (i, j) in logs) {
      sx += (i + 0.5) * c;
      sz += (j + 0.5) * c;
    }
    final cx = sx / logs.length, cz = sz / logs.length;
    PieceRecord? oar;
    var sails = 0;
    for (final p in pieces) {
      if (p.type == Pieces.espadilla && (oar == null || p.id < oar.id)) oar = p;
      if (p.type == Pieces.mastilVela) sails++;
    }
    var bx = 0.0, bz = 1.0;
    if (oar != null) {
      final dx = cx - oar.x, dz = cz - oar.z;
      if (dx.abs() > dz.abs()) {
        bx = dx.sign;
        bz = 0;
      } else if (dz != 0) {
        bz = dz.sign;
      }
    }
    var length = 0.0, width = 0.0;
    for (final (i, j) in logs) {
      final x = (i + 0.5) * c - cx, z = (j + 0.5) * c - cz;
      length = math.max(length, (x * bx + z * bz).abs() + c / 2);
      width = math.max(width, (x * bz - z * bx).abs() + c / 2);
    }
    return RaftLayout(
      cx: cx,
      cz: cz,
      bowX: bx,
      bowZ: bz,
      halfLength: length,
      halfWidth: width,
      load: (_weight(pieces) / (logs.length * perLog)).clamp(0.0, 1.0),
      sails: sails,
      oar: oar?.id,
    );
  }
}
