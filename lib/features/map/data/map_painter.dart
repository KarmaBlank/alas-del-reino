import 'dart:async';
import 'dart:isolate';
import 'dart:math' as math;
import 'dart:typed_data';

import 'package:vector_math/vector_math.dart';

import '../../planet/domain/planet_config.dart';
import '../../planet/domain/terrain_sampler.dart';
import '../domain/map_grid.dart';
import '../domain/map_projection.dart';
import 'map_raster.dart';

/// El color de mapa de cada celda (`mapa_y_marcas.md` §3.3): el del
/// bioma, con relieve (luz del noroeste), el agua en azul de mapa y un
/// 20 % de papel. 0xAARRGGBB.
class MapColors {
  MapColors(this.sampler);

  final TerrainSampler sampler;

  /// Papel del cuaderno (`UiColors.paperSolid`).
  static const paper = (r: 0xF5, g: 0xEB, b: 0xD1);

  /// El azul del agua en el mapa (bajita / honda).
  static const _shallow = (r: 0.55, g: 0.76, b: 0.82);
  static const _deep = (r: 0.30, g: 0.52, b: 0.68);

  int colorOf(MapCell c) {
    final d = MapGrid.centerOf(c);
    final r = sampler.config.radius;
    final s = sampler.sample(d.x, d.y, d.z);
    // Relieve: dos muestras a ~20 u al este y al norte.
    final up = d;
    var n = Vector3(0, 1, 0) - up * up.y;
    if (n.length2 < 1e-8) n = Vector3(1, 0, 0) - up * up.x;
    n.normalize();
    final e = up.cross(n);
    const step = 20.0;
    final a = step / r;
    final pe = (up + e * a)..normalize();
    final pn = (up + n * a)..normalize();
    final h0 = s.elevation;
    final he = sampler.sample(pe.x, pe.y, pe.z).elevation;
    final hn = sampler.sample(pn.x, pn.y, pn.z).elevation;
    double cr, cg, cb;
    final water = h0 < 0 || s.biome.name.contains('Sea');
    if (water) {
      final t = (-h0 / 11).clamp(0.0, 1.0);
      cr = _shallow.r + (_deep.r - _shallow.r) * t;
      cg = _shallow.g + (_deep.g - _shallow.g) * t;
      cb = _shallow.b + (_deep.b - _shallow.b) * t;
    } else {
      cr = _toSrgb(s.color.r);
      cg = _toSrgb(s.color.g);
      cb = _toSrgb(s.color.b);
      // Pendiente exagerada ×3 para que el relieve se lea.
      final dx = (he - h0) / step * 3, dy = (hn - h0) / step * 3;
      // n = (−dx, −dy, 1); luz desde el noroeste y arriba.
      const lx = -0.5, ly = 0.5, lz = 0.707;
      final len = math.sqrt(dx * dx + dy * dy + 1);
      final shade = ((-dx * lx - dy * ly + lz) / len / lz).clamp(0.55, 1.25);
      cr *= shade;
      cg *= shade;
      cb *= shade;
    }
    int ch(double v, int p) =>
        ((v.clamp(0.0, 1.0) * 255) * 0.8 + p * 0.2).round().clamp(0, 255);
    return 0xFF000000 |
        ch(cr, paper.r) << 16 |
        ch(cg, paper.g) << 8 |
        ch(cb, paper.b);
  }

  static double _toSrgb(double l) {
    final v = l.clamp(0.0, 1.0);
    return v <= 0.0031308 ? v * 12.92 : 1.055 * math.pow(v, 1 / 2.4) - 0.055;
  }
}

/// Una celda en un entero: cara · n² + j · n + i.
int packCell(MapCell c) => (c.face * MapGrid.n + c.j) * MapGrid.n + c.i;

MapCell unpackCell(int p) => (
  face: p ~/ (MapGrid.n * MapGrid.n),
  j: (p ~/ MapGrid.n) % MapGrid.n,
  i: p % MapGrid.n,
);

/// Una imagen pedida al isolate: centro, «arriba» (tangente), alcance
/// (u del centro al borde) y lado en píxeles.
typedef RasterAsk = ({Vector3 center, Vector3 north, double range, int size});

/// El isolate de la cartografía (§3.3): dueño de la grilla con sus
/// colores y de un `TerrainSampler` propio. Revela discos, pinta las
/// celdas nuevas, dibuja el minimapa y el mapa grande ([raster]) y da el
/// guardado ([save]). No cuesta cuadros.
class MapPainterWorker {
  MapPainterWorker._(this._isolate, this._inbox);

  final Isolate _isolate;
  final ReceivePort _inbox;
  SendPort? _out;
  final Map<int, Completer<Object?>> _pending = {};
  int _id = 0;

  /// Cuántas celdas cartografiadas tiene (cambia al pintar).
  void Function(int explored)? onPainted;

  static Future<MapPainterWorker> start(PlanetConfig config) async {
    final inbox = ReceivePort();
    final ready = Completer<SendPort>();
    late final MapPainterWorker w;
    inbox.listen((m) {
      if (m is SendPort) {
        ready.complete(m);
      } else if (m is (String, int)) {
        w.onPainted?.call(m.$2);
      } else if (m is (int, Object?)) {
        w._pending.remove(m.$1)?.complete(m.$2);
      }
    });
    final iso = await Isolate.spawn(_main, (
      inbox.sendPort,
      config,
    ), debugName: 'mapa');
    w = MapPainterWorker._(iso, inbox);
    w._out = await ready.future;
    return w;
  }

  /// Revela el disco de [radius] u alrededor de [dir].
  void reveal(Vector3 dir, double radius) =>
      _out?.send(('revelar', dir.x, dir.y, dir.z, radius));

  /// Carga los trozos del guardado (y pinta todo lo cartografiado).
  void load(Map<String, String> chunks) => _out?.send(('cargar', chunks));

  /// Píxeles RGBA de [a] ([MapRaster.render]).
  Future<Uint8List?> raster(RasterAsk a) async {
    final r = await _ask((
      a.center.x,
      a.center.y,
      a.center.z,
      a.north.x,
      a.north.y,
      a.north.z,
      a.range,
      a.size,
    ));
    return r is TransferableTypedData ? r.materialize().asUint8List() : null;
  }

  /// Los trozos para el guardado ([MapGrid.toJson]).
  Future<Map<String, String>?> save() async {
    final r = await _ask('guardar');
    return r is Map<String, String> ? r : null;
  }

  Future<Object?> _ask(Object q) {
    final out = _out;
    if (out == null) return Future.value();
    final id = _id++;
    final c = Completer<Object?>();
    _pending[id] = c;
    out.send((id, q));
    return c.future;
  }

  void dispose() {
    for (final c in _pending.values) {
      c.complete(null);
    }
    _pending.clear();
    _isolate.kill(priority: Isolate.immediate);
    _inbox.close();
  }

  static void _main((SendPort, PlanetConfig) args) {
    final (out, config) = args;
    final inbox = ReceivePort();
    out.send(inbox.sendPort);
    final colors = MapColors(TerrainSampler(config));
    final grid = MapGrid();
    void paint(List<MapCell> cells) {
      for (var k = 0; k < cells.length; k++) {
        grid.setColor(cells[k], colors.colorOf(cells[k]));
        if (k % 256 == 255) out.send(('pintadas', grid.exploredCount));
      }
      out.send(('pintadas', grid.exploredCount));
    }

    inbox.listen((m) {
      if (m is (String, double, double, double, double)) {
        final c = Vector3(m.$2, m.$3, m.$4)..normalize();
        final cells = grid.revealDisc(c, m.$5, config.radius);
        // Del centro hacia afuera: lo cercano se pinta primero.
        final near = [for (final x in cells) (x, MapGrid.centerOf(x).dot(c))]
          ..sort((a, b) => b.$2.compareTo(a.$2));
        paint([for (final x in near) x.$1]);
      } else if (m is (String, Map<String, String>)) {
        paint(grid.load(m.$2));
      } else if (m is (int, Object?)) {
        final q = m.$2;
        if (q == 'guardar') {
          out.send((m.$1, grid.toJson()));
        } else if (q
            is (double, double, double, double, double, double, double, int)) {
          final center = Vector3(q.$1, q.$2, q.$3);
          final p = MapProjection(
            center,
            config.radius,
            heading: Vector3(q.$4, q.$5, q.$6),
          );
          final px = MapRaster.render(grid, p, q.$8, q.$7);
          out.send((m.$1, TransferableTypedData.fromList([px])));
        } else {
          out.send((m.$1, null));
        }
      }
    });
  }
}
