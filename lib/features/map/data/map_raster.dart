import 'dart:math' as math;
import 'dart:typed_data';

import '../domain/map_grid.dart';
import '../domain/map_projection.dart';
import 'map_painter.dart';

/// Dibuja lo cartografiado como píxeles RGBA (`mapa_y_marcas.md` §3.3–3.4,
/// §4): un cuadrado de [size]² centrado en la proyección [p], con
/// [range] u del centro al borde. Lo blanco es papel; el borde de lo
/// cartografiado se corre suave (≈1 celda), como acuarela.
abstract final class MapRaster {
  static Uint8List render(
    MapGrid grid,
    MapProjection p,
    int size,
    double range,
  ) {
    final n = size * size;
    final colors = Uint32List(n);
    final mask = Float32List(n);
    final half = size / 2;
    final perPx = range / half;
    // Cerca (≤ 0,1 rad) basta el plano tangente: p ≈ arriba + derecha·x/R
    // + norte·y/R (gnomónica, error < 0,1 %); más lejos, la exacta.
    final small = range / p.radius < 0.1;
    final up = p.up, e = p.east, no = p.north;
    final inv = 1 / p.radius;
    for (var py = 0; py < size; py++) {
      final y = (half - py - 0.5) * perPx;
      for (var px = 0; px < size; px++) {
        final x = (px + 0.5 - half) * perPx;
        double dx, dy, dz;
        if (small) {
          dx = up.x + (e.x * x + no.x * y) * inv;
          dy = up.y + (e.y * x + no.y * y) * inv;
          dz = up.z + (e.z * x + no.z * y) * inv;
        } else {
          final d = p.toSphere(x, y);
          dx = d.x;
          dy = d.y;
          dz = d.z;
        }
        // Mezcla de las 4 celdas más cercanas (como acuarela, sin
        // bloques): solo las pintadas, con su peso.
        final f = MapGrid.coordsOfXyz(dx, dy, dz);
        final gx = f.fi - 0.5, gy = f.fj - 0.5;
        final i0 = gx.floor(), j0 = gy.floor();
        final tx = gx - i0, ty = gy - j0;
        var r = 0.0, g = 0.0, b = 0.0, w = 0.0;
        for (var q = 0; q < 4; q++) {
          final ii = (i0 + (q & 1)).clamp(0, MapGrid.n - 1);
          final jj = (j0 + (q >> 1)).clamp(0, MapGrid.n - 1);
          final c = grid.colorOf((face: f.face, i: ii, j: jj));
          if (c == 0) continue;
          final wq =
              ((q & 1) == 1 ? tx : 1 - tx) * ((q >> 1) == 1 ? ty : 1 - ty);
          r += ((c >> 16) & 0xFF) * wq;
          g += ((c >> 8) & 0xFF) * wq;
          b += (c & 0xFF) * wq;
          w += wq;
        }
        final k = py * size + px;
        if (w > 1e-6) {
          colors[k] =
              0xFF000000 |
              (r / w).round() << 16 |
              (g / w).round() << 8 |
              (b / w).round();
        }
        mask[k] = w;
      }
    }
    // Borde suave: el bit desenfocado ~1 celda.
    final cellPx = (math.pi / 2 / MapGrid.n * p.radius) / perPx;
    final rad = cellPx.clamp(1.0, 4.0).round();
    final soft = _blur(_blur(mask, size, rad, true), size, rad, false);
    final out = Uint8List(n * 4);
    const pr = MapColors.paper;
    for (var k = 0; k < n; k++) {
      var c = colors[k];
      // Sin color en el píxel pero dentro del borde suave: el del vecino
      // más cercano no se busca; se queda en papel con un poco de tinta.
      final a = c == 0 ? 0.0 : soft[k].clamp(0.0, 1.0);
      if (c == 0) c = 0xFFD9CDB0;
      final r = (c >> 16) & 0xFF, g = (c >> 8) & 0xFF, b = c & 0xFF;
      out[k * 4] = (pr.r + (r - pr.r) * a).round();
      out[k * 4 + 1] = (pr.g + (g - pr.g) * a).round();
      out[k * 4 + 2] = (pr.b + (b - pr.b) * a).round();
      out[k * 4 + 3] = 255;
    }
    return out;
  }

  /// Caja de [r] píxeles en una dirección (suma corrida).
  static Float32List _blur(Float32List src, int size, int r, bool rows) {
    final out = Float32List(src.length);
    final w = 2 * r + 1;
    for (var a = 0; a < size; a++) {
      var sum = 0.0;
      int at(int b) => rows ? a * size + b : b * size + a;
      for (var b = -r; b <= r; b++) {
        sum += src[at(b.clamp(0, size - 1))];
      }
      for (var b = 0; b < size; b++) {
        out[at(b)] = sum / w;
        sum +=
            src[at((b + r + 1).clamp(0, size - 1))] -
            src[at((b - r).clamp(0, size - 1))];
      }
    }
    return out;
  }
}
