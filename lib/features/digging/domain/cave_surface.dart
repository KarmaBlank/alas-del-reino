import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

import 'cave_field.dart';
import 'dig_caves.dart';
import 'dig_ops.dart';

/// Dónde las cuevas abrieron la superficie (`cuevas_v3.md` §5.2): para no
/// dejar pasto, flores, matas, rocas ni árboles flotando sobre el hoyo.
///
/// Mira lo mismo que el mallador, sin lo picado por el jugador: el campo
/// de cuevas ([CaveField], las bocas de v3 o las entradas de v2) y las
/// operaciones de las cuevas de picar (`picar.md` §16, [DigCaves]: los
/// barrancos, las bocas grandes, las bajadas y sus puentes).
///
/// Las operaciones de cada región se arman la primera vez que se pregunta
/// cerca (con las 8 de alrededor: un barranco cruza el borde) y quedan en
/// un índice de celdas de [cell] u con las que tocan la superficie. Una
/// consulta lejos de todo: una búsqueda en el índice y la de las bocas.
class CaveSurface {
  CaveSurface(this.seed, this.field, this.ground);

  final int seed;
  final CaveField field;

  /// El radio del suelo natural en una dirección unitaria (el agua cuenta
  /// como el mar), el mismo que usa `buildDigCaves`.
  final double Function(Vector3 dir) ground;

  /// Lado de las celdas del índice (u).
  static const cell = 4.0;

  /// Regiones cuyo vecindario (3 × 3) ya está en el índice, y regiones
  /// armadas.
  final _covered = <int>{};
  final _built = <int>{};

  /// Las operaciones que tocan la superficie, en el orden en que las
  /// aplica el mallador, y por celda los índices de las que la tocan.
  final _ops = <DigOp>[];
  final _cells = <int, List<int>>{};

  /// Si la cueva abrió la superficie en la columna de (x, y, z): aire a
  /// [CaveField.openDepths] u bajo el suelo natural ([groundRadius]).
  /// Pura por semilla: no mira lo picado por el jugador.
  bool openAt(double x, double y, double z, double groundRadius) {
    final len = math.sqrt(x * x + y * y + z * z);
    final ux = x / len, uy = y / len, uz = z / len;
    // El índice de la región del punto (y sus vecinas), una vez.
    final dir = Vector3(ux, uy, uz);
    final r = DigCaves.regionOf(dir);
    final rk = _regionKey(r);
    if (!_covered.contains(rk)) _cover(r, rk);
    // La celda del punto a media hondura.
    final m = groundRadius - 0.5;
    final ids = _cells[_cellKey(ux * m, uy * m, uz * m)];
    if (ids == null) return field.openAt(x, y, z, groundRadius);
    final ops = [for (final i in ids) _ops[i]];
    for (final s in CaveField.openDepths) {
      final k = groundRadius - s;
      if (DigOps.densityWith(groundRadius, ux * k, uy * k, uz * k, ops,
              caves: field) <
          0) {
        return true;
      }
    }
    return false;
  }

  /// Si hay algo abierto por las cuevas a menos de [reach] u de (x, y, z)
  /// (un punto en la superficie): una boca del campo o una operación de
  /// las cuevas de picar. false: ningún punto a menos de [reach] u puede
  /// dar [openAt] (para descartar una tesela o un objeto entero con una
  /// sola pregunta).
  bool anyNear(double x, double y, double z, double reach) {
    final len = math.sqrt(x * x + y * y + z * z);
    final r = DigCaves.regionOf(Vector3(x / len, y / len, z / len));
    final rk = _regionKey(r);
    if (!_covered.contains(rk)) _cover(r, rk);
    if (field.entrancesNear(x, y, z, field.mouthRadius + reach).isNotEmpty) {
      return true;
    }
    final i0 = ((x - reach) / cell).floor(), i1 = ((x + reach) / cell).floor();
    final j0 = ((y - reach) / cell).floor(), j1 = ((y + reach) / cell).floor();
    final k0 = ((z - reach) / cell).floor(), k1 = ((z + reach) / cell).floor();
    for (var i = i0; i <= i1; i++) {
      for (var j = j0; j <= j1; j++) {
        for (var k = k0; k <= k1; k++) {
          if (_cells.containsKey(_pack(i, j, k))) return true;
        }
      }
    }
    return false;
  }

  void _cover((int, int, int) r, int rk) {
    final (face, a, b) = r;
    for (var da = -1; da <= 1; da++) {
      for (var db = -1; db <= 1; db++) {
        final na = a + da, nb = b + db;
        if (na < 0 || nb < 0 || na >= DigCaves.regions || nb >= DigCaves.regions) {
          continue;
        }
        final n = (face, na, nb);
        final nk = _regionKey(n);
        if (!_built.add(nk)) continue;
        final cave = DigCaves.caveOf(seed, n, ground, field.sea, field: field);
        if (cave != null) _index(cave.ops);
      }
    }
    _covered.add(rk);
  }

  /// Las operaciones que llegan a la franja de la superficie (de
  /// [CaveField.openDepths].last + margen bajo el suelo hasta un poco
  /// encima), en las celdas que toca su caja.
  void _index(List<DigOp> ops) {
    const band = 1.5;
    for (final o in ops) {
      if (o.kind == DigOpKind.window) continue;
      final c = o.center;
      final len = c.length;
      final g = ground(c / len);
      final reach = o.radius + 0.2;
      // Del todo arriba del suelo o del todo debajo de la franja: no.
      if (len - reach > g + 0.5 || len + reach < g - band) continue;
      final i = _ops.length;
      _ops.add(o);
      final e = reach + band;
      final x0 = ((c.x - e) / cell).floor(), x1 = ((c.x + e) / cell).floor();
      final y0 = ((c.y - e) / cell).floor(), y1 = ((c.y + e) / cell).floor();
      final z0 = ((c.z - e) / cell).floor(), z1 = ((c.z + e) / cell).floor();
      for (var ix = x0; ix <= x1; ix++) {
        for (var iy = y0; iy <= y1; iy++) {
          for (var iz = z0; iz <= z1; iz++) {
            (_cells[_pack(ix, iy, iz)] ??= <int>[]).add(i);
          }
        }
      }
    }
  }

  static int _regionKey((int, int, int) r) => (r.$1 * 64 + r.$2) * 64 + r.$3;

  static int _cellKey(double x, double y, double z) => _pack(
      (x / cell).floor(), (y / cell).floor(), (z / cell).floor());

  static int _pack(int i, int j, int k) =>
      ((i + 8192) << 28) | ((j + 8192) << 14) | (k + 8192);

  /// Cuántas operaciones y celdas hay en el índice (para medir).
  int get opCount => _ops.length;
  int get cellCount => _cells.length;
}
