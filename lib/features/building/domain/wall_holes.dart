import 'base_grid.dart';
import 'pieces.dart';

/// Paredes editables (`construccion_v3.md` §5): la rejilla de huecos de
/// una pared. Dart puro.
///
/// La máscara `m` de la pieza guarda, en sus 16 bits bajos, qué cuadros
/// están abiertos (bit `fila * 4 + columna`; la fila 0 abajo, la columna
/// 0 a la −x de la pieza) y, en los 16 siguientes, cuáles de esos huecos
/// llevan vidrio.
abstract final class WallHoles {
  static const cols = 4;

  /// Las paredes que se pueden abrir.
  static const holeable = {
    Pieces.pared,
    Pieces.paredPiedra,
    Pieces.paredSillar,
    Pieces.paredLadrillo,
    Pieces.paredAdobe,
    Pieces.mediaPared,
    Pieces.mediaParedSillar,
    // 2b: troncos y media pared de adobe.
    Pieces.paredTroncos,
    Pieces.mediaParedTroncos,
    Pieces.mediaParedAdobe,
  };

  static bool canHole(String type) => holeable.contains(type);

  /// Filas de la rejilla: 4 en una pared entera, 2 en una media.
  static int rowsOf(String type) =>
      (Pieces.of(type)?.modelHeight ?? BaseRules.modelLevel) >
              BaseRules.modelLevel * 0.75
          ? 4
          : 2;

  /// Ancho y alto de un cuadro, en unidades de modelo.
  static const cellW = BaseRules.modelCell / cols;
  static const cellH = BaseRules.modelLevel / 4;

  static int holes(int mask) => mask & 0xFFFF;
  static int glass(int mask) => (mask >> 16) & 0xFFFF & holes(mask);

  static int bit(int row, int col) => 1 << (row * cols + col);

  /// El cuadro (fila, columna) de un punto de la pared en unidades de
  /// modelo ([along] a lo largo, de −0,2 a 0,2; [y] desde el pie), o null
  /// si cae afuera.
  static (int, int)? cellAt(String type, double along, double y) {
    final rows = rowsOf(type);
    final col = ((along + BaseRules.modelCell / 2) / cellW).floor();
    final row = (y / cellH).floor();
    if (col < 0 || col >= cols || row < 0 || row >= rows) return null;
    return (row, col);
  }

  /// Por qué no vale la máscara [mask] en una pared [type], o null.
  ///
  /// No se puede dejar una fila o una columna entera sin material (la
  /// pared se partiría), ni un pedazo suelto (cuadros con material que
  /// no se tocan de lado con el resto).
  static String? why(String type, int mask) {
    if (!canHole(type)) return 'Esa pieza no se abre';
    final rows = rowsOf(type);
    final h = holes(mask);
    if (h >> (rows * cols) != 0) return 'Fuera de la pared';
    const fall = 'Así se cae la pared';
    for (var r = 0; r < rows; r++) {
      var all = true;
      for (var c = 0; c < cols && all; c++) {
        all = h & bit(r, c) != 0;
      }
      if (all) return fall;
    }
    for (var c = 0; c < cols; c++) {
      var all = true;
      for (var r = 0; r < rows && all; r++) {
        all = h & bit(r, c) != 0;
      }
      if (all) return fall;
    }
    // Lo que queda con material, de una pieza.
    final solid = <int>{
      for (var r = 0; r < rows; r++)
        for (var c = 0; c < cols; c++)
          if (h & bit(r, c) == 0) r * cols + c,
    };
    final seen = <int>{solid.first};
    final todo = [solid.first];
    while (todo.isNotEmpty) {
      final k = todo.removeLast();
      final r = k ~/ cols, c = k % cols;
      for (final (dr, dc) in const [(1, 0), (-1, 0), (0, 1), (0, -1)]) {
        final rr = r + dr, cc = c + dc;
        if (rr < 0 || rr >= rows || cc < 0 || cc >= cols) continue;
        final n = rr * cols + cc;
        if (solid.contains(n) && seen.add(n)) todo.add(n);
      }
    }
    if (seen.length != solid.length) return fall;
    return null;
  }

  /// Lo que cuesta pasar de [from] a [to] en una pared [type]: abrir es
  /// gratis; cerrar un cuadro, un cuarto del material principal de la
  /// pared (redondeado arriba); vidrio, 1 por cuadro nuevo.
  static Map<String, int> cost(String type, int from, int to) {
    final def = Pieces.of(type);
    if (def == null || def.cost.isEmpty) return const {};
    final closed = holes(from) & ~holes(to);
    final newGlass = glass(to) & ~glass(from);
    final out = <String, int>{};
    final n = _count(closed);
    if (n > 0) {
      final main = def.cost.entries.first;
      out[main.key] = n * ((main.value + 3) ~/ 4);
    }
    final g = _count(newGlass);
    if (g > 0) out['vidrio'] = g;
    return out;
  }

  static int _count(int bits) {
    var n = 0;
    for (var b = bits; b != 0; b &= b - 1) {
      n++;
    }
    return n;
  }
}
