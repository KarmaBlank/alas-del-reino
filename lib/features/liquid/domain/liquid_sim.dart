import 'dart:math' as math;
import 'dart:typed_data';

import 'package:vector_math/vector_math.dart';

import '../../digging/domain/voxel_grid.dart';
import '../../flight/domain/fixed_step.dart';

/// Lo que la simulación del agua pregunta del terreno (`water.md` §12.1).
/// La implementa un adaptador con la semilla y los cubitos cambiados
/// (`PlanetLiquidTerrain`); las pruebas usan uno de juguete.
abstract interface class LiquidTerrain {
  /// Si ya se puede leer lo natural de la celda [cell] y de sus vecinas
  /// (en el juego se calcula de a poco; false: la celda espera).
  bool ready(int cell);

  /// Si la celda es sólida (roca, tierra, un cubito puesto).
  bool solid(int cell);

  /// La última capa bajo el agua natural (mar, río, lago) de la columna
  /// [column], o null si la columna es seca.
  int? sourceTop(int column);

  /// La primera capa del agua natural de [column] (la de su lecho, con el
  /// margen de un canal): más abajo es roca o una cueva, no lago
  /// (`water.md` §22).
  int sourceBottom(int column);

  /// Si el agua que descansa sobre la celda [cell] se escurre: es la capa
  /// natural de arriba de una columna sin picar y de tierra, pasto, arena,
  /// nieve o barro (la piedra no).
  bool soaks(int cell);
}

/// El agua líquida por celdas (`water.md` §12): cada cubito de
/// [VoxelGrid] guarda un nivel entero de 1 a [full]. Las reglas son las
/// de §12.2 (baja, se reparte a los lados, se seca la película, se
/// escurre en el suelo sin picar) y se aplican a paso fijo de [hz] solo a
/// las celdas despiertas, en orden fijo: el resultado es el mismo en todas
/// las PCs y no depende de los FPS. El mar, los ríos y los lagos de la
/// semilla son fuentes infinitas (no son celdas). Dart puro.
class LiquidSim {
  LiquidSim(this.terrain);

  final LiquidTerrain terrain;

  /// Nivel de una celda llena.
  static const full = 64;

  /// Pasos por segundo.
  static const hz = 10;

  /// Celdas por paso como mucho (las que sobran van primero al siguiente).
  static const maxPerTick = 1500;

  /// Celdas con agua como mucho en el mundo.
  static const maxCells = 60000;

  /// Desde cuánto se reparte a los lados.
  static const spreadFrom = 4;

  /// Un charco de esto o menos sobre suelo (sin agua encima y sin que lo
  /// llene el agua natural) se seca de a poco: 1 cada [dryEvery] pasos.
  /// Con niveles enteros el reparto se para en una loma de un nivel por
  /// celda; sin esto un balde en la piedra quedaría para siempre.
  static const film = 16;

  /// Pasos por nivel que se seca un charco (`water.md` §12.2).
  static const dryEvery = 10;

  /// Lo que se escurre en el suelo natural sin picar: [soak] cada
  /// [soakEvery] pasos (de a poco: un balde en el pasto se ve unos
  /// segundos, `water.md` §12.4).
  static const soak = 1, soakEvery = 8;

  /// Suavizado del flujo por paso y tope de la corriente (u/s).
  static const flowKeep = 0.7, maxCurrent = 1.6;

  final Map<int, int> _level = {};
  final Map<int, Set<int>> _byChunk = {};
  Set<int> _awake = {};
  List<int> _queue = const [];
  int _queuePos = 0;
  final FixedStep _clock = FixedStep(hz: hz, maxFrame: 0.5);
  final Stopwatch _watch = Stopwatch();
  int _ticksDue = 0;

  /// Flujo suavizado de cada celda: (i, j) de la cara, en niveles por paso.
  final Map<int, (double, double)> _flow = {};
  final Map<int, (double, double)> _flowNow = {};

  /// Celdas «con presión» (`water.md` §12.2): llenas y empujadas desde
  /// una fuente o con agua encima; empujan lo que sobra del reparto a las
  /// vecinas (si no, un canal largo quedaría en pendiente de un nivel por
  /// celda y el agua no llegaría lejos). Guarda de qué lados vino el
  /// empujón (bits 1 << k): hacia ahí no se empuja de vuelta.
  Map<int, int> _pressured = {}, _pressuredNext = {};

  /// Trozos cuya agua cambió desde la última vez que se leyó
  /// [takeChanged] (para rehacer mallas y mandarlos en coop).
  final Set<int> _changed = {};

  /// Pasos completos hechos.
  int ticks = 0;

  /// Si una celda debe simularse ahora (cerca de algún jugador); las que
  /// no, duermen hasta que [wakeSleeping] las despierte.
  bool Function(int cell)? isNear;
  final Set<int> _sleeping = {};

  // ── Lectura ────────────────────────────────────────────────────────

  /// Celdas con agua.
  int get length => _level.length;

  /// Celdas despiertas (por revisar).
  int get pending => _awake.length + _queue.length - _queuePos;

  /// Pasos que tocan y todavía no empezaron.
  int get ticksDue => _ticksDue;

  /// Si hay un paso a medio hacer (repartido en varios cuadros).
  bool get busy => _queuePos < _queue.length;

  /// Si no hay nada que simular.
  bool get settled => pending == 0;

  /// Trozos que tienen agua.
  Iterable<int> get chunks => _byChunk.keys;

  /// Las celdas con agua del trozo [chunk].
  Iterable<int> cellsIn(int chunk) => _byChunk[chunk] ?? const <int>{};

  /// El nivel guardado de la celda (sin contar fuentes).
  int storedAt(int cell) => _level[cell] ?? 0;

  /// El nivel de la celda: 0..[full] ([full] en una fuente natural).
  int levelAt(int cell) => isSource(cell) ? full : (_level[cell] ?? 0);

  /// Si la celda está bajo el agua natural (mar, río, lago).
  bool isSource(int cell) {
    final st = terrain.sourceTop(VoxelGrid.columnOf(cell));
    if (st == null) return false;
    final l = VoxelGrid.layerOf(cell);
    return l <= st && l >= terrain.sourceBottom(VoxelGrid.columnOf(cell));
  }

  /// Si el agua de la celda está cayendo (aire o agua sin llenar abajo).
  bool falling(int cell) {
    if ((_level[cell] ?? 0) == 0) return false;
    final d = below(cell);
    if (d == null || terrain.solid(d) || isSource(d)) return false;
    return (_level[d] ?? 0) < full;
  }

  /// El flujo suavizado (i, j de la cara; niveles por paso).
  (double, double) flowAt(int cell) => _flow[cell] ?? (0.0, 0.0);

  /// Los trozos que cambiaron desde la última vez (y los olvida).
  Set<int> takeChanged() {
    final out = Set<int>.of(_changed);
    _changed.clear();
    return out;
  }

  // ── Vecinas ────────────────────────────────────────────────────────

  /// La vecina de la misma capa hacia [k] (0: −i, 1: +i, 2: −j, 3: +j), o
  /// null al borde de la cara (cuenta como pared, `water.md` §12.2).
  static int? sideOf(int cell, int k) {
    final col = VoxelGrid.columnOf(cell);
    final li = cell & (VoxelGrid.layerCount - 1);
    final face = VoxelGrid.faceOfColumn(col);
    var i = VoxelGrid.iOf(col), j = VoxelGrid.jOf(col);
    switch (k) {
      case 0:
        i--;
      case 1:
        i++;
      case 2:
        j--;
      default:
        j++;
    }
    if (i < 0 || j < 0 || i >= VoxelGrid.cells || j >= VoxelGrid.cells) {
      return null;
    }
    return (VoxelGrid.columnKey(face, i, j) << 12) | li;
  }

  static int? above(int cell) =>
      (cell & (VoxelGrid.layerCount - 1)) < VoxelGrid.layerCount - 1
          ? cell + 1
          : null;

  static int? below(int cell) =>
      (cell & (VoxelGrid.layerCount - 1)) > 0 ? cell - 1 : null;

  static int chunkOf(int cell) =>
      VoxelGrid.chunkOfColumn(VoxelGrid.columnOf(cell));

  // ── Cambiar ────────────────────────────────────────────────────────

  void _set(int cell, int level) {
    final had = _level[cell] ?? 0;
    if (had == level) return;
    final chunk = chunkOf(cell);
    if (level <= 0) {
      _level.remove(cell);
      final s = _byChunk[chunk];
      if (s != null) {
        s.remove(cell);
        if (s.isEmpty) _byChunk.remove(chunk);
      }
    } else {
      _level[cell] = math.min(level, full);
      if (had == 0) (_byChunk[chunk] ??= {}).add(cell);
    }
    _changed.add(chunk);
  }

  /// Despierta la celda [cell] y sus 6 vecinas (alguien picó, puso o
  /// echó agua ahí).
  void wake(int cell) {
    _awake.add(cell);
    final u = above(cell), d = below(cell);
    if (u != null) _awake.add(u);
    if (d != null) _awake.add(d);
    for (var k = 0; k < 4; k++) {
      final s = sideOf(cell, k);
      if (s != null) _awake.add(s);
    }
  }

  /// Vuelve a despertar las celdas que dormían lejos (cada tanto, por si
  /// alguien se acercó).
  void wakeSleeping() {
    _awake.addAll(_sleeping);
    _sleeping.clear();
  }

  /// Echa [amount] de agua en la celda de aire [cell]: llena primero su
  /// capa (hasta 9 celdas a la redonda) y luego hacia arriba (hasta 8
  /// capas). Devuelve lo que cupo (`water.md` §12.4).
  int pour(int cell, int amount) {
    var left = amount;
    var start = cell;
    // Si la celda quedó dentro de algo sólido, sube hasta el aire.
    for (var k = 0; k < 8 && terrain.solid(start); k++) {
      final up = above(start);
      if (up == null) break;
      start = up;
    }
    for (var layer = 0; layer < 8 && left > 0; layer++) {
      if (terrain.solid(start)) break;
      final seen = <int>{start};
      final queue = <int>[start];
      // Solo por celdas de aire (las sólidas no cuentan para las 9).
      for (var q = 0; q < queue.length && left > 0 && q < 9; q++) {
        final c = queue[q];
        if (isSource(c)) {
          // Echar agua en el mar: se la traga.
          left = 0;
          break;
        }
        final have = _level[c] ?? 0;
        final put = have == 0 && _level.length >= maxCells
            ? 0
            : math.min(left, full - have);
        if (put > 0) {
          _set(c, have + put);
          left -= put;
          wake(c);
        }
        for (var k = 0; k < 4; k++) {
          final s = sideOf(c, k);
          if (s != null && seen.add(s) && !terrain.solid(s)) queue.add(s);
        }
      }
      final up = above(start);
      if (up == null) break;
      start = up;
    }
    return amount - left;
  }

  /// Lo que [take] sacaría de [cell] (hasta [amount]) sin sacarlo: el
  /// aviso del balde dice antes si alcanza (`water.md` §12.4).
  int reachable(int cell, int amount) {
    final connected = _connected(cell);
    if (connected == null) return amount;
    var got = 0;
    for (final c in connected) {
      got += _level[c] ?? 0;
      if (got >= amount) return amount;
    }
    return got;
  }

  /// Saca hasta [amount] de la celda [cell] y de las celdas con agua
  /// conectadas (las de más arriba primero). De una fuente natural saca
  /// todo. Devuelve lo que sacó.
  int take(int cell, int amount) {
    final queue = _connected(cell);
    if (queue == null) return amount;
    var got = 0;
    for (final c in queue) {
      if (got >= amount) break;
      final have = _level[c] ?? 0;
      final t = math.min(have, amount - got);
      _set(c, have - t);
      got += t;
      wake(c);
    }
    return got;
  }

  /// Las celdas con agua conectadas a [cell] (hasta 64), de arriba abajo;
  /// null si es una fuente natural (no se acaba).
  List<int>? _connected(int cell) {
    if (isSource(cell)) return null;
    for (var k = 0; k < 4; k++) {
      final s = sideOf(cell, k);
      if ((_level[cell] ?? 0) == 0 && s != null && isSource(s)) return null;
    }
    if ((_level[cell] ?? 0) == 0) return const [];
    // Las conectadas (hasta 64), y se vacían de arriba abajo.
    final seen = <int>{cell};
    final queue = <int>[cell];
    for (var q = 0; q < queue.length && queue.length < 64; q++) {
      final c = queue[q];
      for (final n in [
        above(c),
        below(c),
        for (var k = 0; k < 4; k++) sideOf(c, k),
      ]) {
        if (n == null || (_level[n] ?? 0) == 0 || !seen.add(n)) continue;
        queue.add(n);
      }
    }
    queue.sort((a, b) {
      final la = a & (VoxelGrid.layerCount - 1);
      final lb = b & (VoxelGrid.layerCount - 1);
      return la != lb ? lb.compareTo(la) : a.compareTo(b);
    });
    return queue;
  }

  // ── Simular ────────────────────────────────────────────────────────

  /// Avanza [dt] s reales: suma los pasos que tocan y revisa como mucho
  /// [budget] celdas en este cuadro, y deja de revisar al pasar
  /// [maxMicros] µs (un paso grande se reparte en varios cuadros; el
  /// resultado es el mismo, solo se ve más lento).
  void update(double dt, {int budget = 300, int maxMicros = 600}) {
    _ticksDue = math.min(_ticksDue + _clock.advance(dt), 3);
    var left = budget;
    _watch
      ..reset()
      ..start();
    while (left > 0) {
      if ((left & 31) == 0 && _watch.elapsedMicroseconds > maxMicros) break;
      if (_queuePos >= _queue.length) {
        if (_ticksDue == 0) break;
        if (_queue.isNotEmpty) _endTick();
        _ticksDue--;
        _beginTick();
        if (_queue.isEmpty) {
          _endTick();
          continue;
        }
      }
      final cell = _queue[_queuePos++];
      left--;
      _process(cell);
      if (_queuePos >= _queue.length) _endTick();
    }
  }

  /// Corre [n] pasos completos de una vez (pruebas, cargar un mundo).
  void runTicks(int n) {
    for (var t = 0; t < n; t++) {
      if (_queuePos < _queue.length) {
        while (_queuePos < _queue.length) {
          _process(_queue[_queuePos++]);
        }
        _endTick();
        continue;
      }
      _beginTick();
      while (_queuePos < _queue.length) {
        _process(_queue[_queuePos++]);
      }
      _endTick();
    }
  }

  void _beginTick() {
    // El flujo se suaviza: lo de antes pesa [flowKeep].
    _flowNow.clear();
    _pressured = _pressuredNext;
    _pressuredNext = {};
    // Orden fijo: capa de abajo primero y luego por columna. Se ordena
    // una clave entera (capa << 37 | columna): sin comparador, rápido.
    final keys = Int64List(_awake.length);
    var n = 0;
    for (final c in _awake) {
      keys[n++] = ((c & (VoxelGrid.layerCount - 1)) << 37) | (c >> 12);
    }
    _awake = {};
    keys.sort();
    final cells = [
      for (final k in keys) ((k & ((1 << 37) - 1)) << 12) | (k >> 37),
    ];
    final near = isNear;
    final take = <int>[];
    for (final c in cells) {
      if (take.length >= maxPerTick) {
        _awake.add(c);
        continue;
      }
      if (near != null && !near(c)) {
        _sleeping.add(c);
        continue;
      }
      take.add(c);
    }
    _queue = take;
    _queuePos = 0;
  }

  void _endTick() {
    _queue = const [];
    _queuePos = 0;
    ticks++;
    // Lo viejo se apaga y lo de este paso se suma (sin armar conjuntos).
    _flow.updateAll((c, f) => (f.$1 * flowKeep, f.$2 * flowKeep));
    _flowNow.forEach((c, n) {
      final f = _flow[c] ?? (0.0, 0.0);
      _flow[c] = (f.$1 + n.$1 * (1 - flowKeep), f.$2 + n.$2 * (1 - flowKeep));
    });
    _flow.removeWhere(
        (c, f) => f.$1.abs() + f.$2.abs() < 0.05 || (_level[c] ?? 0) == 0);
    // Lo que sigue corriendo vuelve a mirarse aunque no cambie de nivel
    // (para que el flujo se apague solo).
    for (final c in _flowNow.keys) {
      if ((_level[c] ?? 0) > 0) _awake.add(c);
    }
  }

  void _addFlow(int cell, int k, int amount) {
    final f = _flowNow[cell] ?? (0.0, 0.0);
    final a = amount.toDouble();
    _flowNow[cell] = switch (k) {
      0 => (f.$1 - a, f.$2),
      1 => (f.$1 + a, f.$2),
      2 => (f.$1, f.$2 - a),
      _ => (f.$1, f.$2 + a),
    };
  }

  void _process(int c) {
    if (!terrain.ready(c)) {
      _awake.add(c);
      return;
    }
    final start = _level[c] ?? 0;
    var a = start;
    if (terrain.solid(c)) {
      // Le pusieron algo encima: el agua sube (o se pierde si está tapada).
      if (a > 0) {
        _set(c, 0);
        final u = above(c);
        if (u != null && !terrain.solid(u) && !isSource(u)) {
          _set(u, (_level[u] ?? 0) + a);
          wake(u);
        }
        wake(c);
      }
      return;
    }
    if (isSource(c)) {
      if (a > 0) _set(c, 0);
      return;
    }
    // Al lado del agua natural (y a su altura): se llena sola.
    final layer = VoxelGrid.layerOf(c);
    var fed = false, moved = false;
    for (var k = 0; k < 4; k++) {
      final s = sideOf(c, k);
      if (s == null) continue;
      final st = terrain.sourceTop(VoxelGrid.columnOf(s));
      if (st != null &&
          layer <= st &&
          layer >= terrain.sourceBottom(VoxelGrid.columnOf(s))) {
        if (a == 0 && _level.length >= maxCells) break;
        fed = true;
        if (a < full) {
          _addFlow(c, k ^ 1, full - a);
          moved = true;
        }
        a = full;
        break;
      }
    }
    if (a == 0) {
      if (start != 0) _set(c, 0);
      return;
    }
    // 1. Abajo.
    final d = below(c);
    final floor = d == null || terrain.solid(d);
    if (!floor) {
      if (isSource(d)) {
        a = 0; // cae al mar o al lago: se va
      } else {
        final bd = _level[d] ?? 0;
        final f = math.min(a, full - bd);
        if (f > 0) {
          _set(d, bd + f);
          a -= f;
          moved = true;
          wake(d);
        }
      }
    }
    // 2. A los lados: se reparte con las más bajas. Con presión (llena y
    // empujada), lo que no se divide exacto va a las vecinas.
    final up = above(c);
    final back = _pressured[c] ?? 0;
    final push = a == full &&
        (fed ||
            _pressured.containsKey(c) ||
            (up != null && (_level[up] ?? 0) > 0));
    if (a >= spreadFrom) {
      var total = a;
      final open = <(int, int, int)>[];
      for (var k = 0; k < 4; k++) {
        final s = sideOf(c, k);
        if (s == null || terrain.solid(s) || isSource(s)) continue;
        final wn = _level[s] ?? 0;
        if (push && (back >> k) & 1 == 1) {
          // No se empuja de vuelta hacia de donde vino la presión.
          if (wn >= a - 1) continue;
        } else if (wn >= (push ? a : a - 1)) {
          continue;
        }
        if (wn == 0 && _level.length >= maxCells) continue;
        open.add((s, k, wn));
        total += wn;
      }
      if (open.isNotEmpty) {
        final share = total ~/ (open.length + 1);
        var rest = push ? total % (open.length + 1) : 0;
        var given = 0;
        for (final (s, k, wn) in open) {
          var to = share;
          if (rest > 0 && (back >> k) & 1 == 0) {
            to++;
            rest--;
          }
          if (to <= wn) continue;
          _set(s, to);
          given += to - wn;
          _addFlow(c, k, to - wn);
          if (push && to == full) {
            _pressuredNext[s] = (_pressuredNext[s] ?? 0) | (1 << (k ^ 1));
          }
          wake(s);
        }
        a -= given;
        if (given > 0) moved = true;
      }
    }
    // 3. Charco: se seca de a poco (y se sigue mirando hasta que se
    // acaba, aunque no cambie en este paso).
    var drying = false;
    if (a > 0 &&
        floor &&
        !fed &&
        a <= film &&
        (up == null || (_level[up] ?? 0) == 0)) {
      drying = true;
      if (_due(c, dryEvery)) a--;
    }
    // 4. Se escurre en el suelo natural sin picar.
    if (a > 0 && floor && d != null && terrain.soaks(d)) {
      drying = true;
      if (_due(c, soakEvery)) a = math.max(0, a - soak);
    }
    if (a != start) _set(c, a);
    // Lo que pasó agua (aunque quede igual, como la de al lado del lago
    // que da y se vuelve a llenar) se mira de nuevo el paso siguiente.
    if (moved || a != start || (drying && a > 0)) wake(c);
  }

  /// Si en este paso le toca a la celda [c] lo que pasa cada [every]
  /// pasos (desfasado por columna: los charcos no bajan todos a la vez;
  /// igual en todas las PCs).
  bool _due(int c, int every) => (ticks + (c >> 12)) % every == 0;

  // ── Corriente ──────────────────────────────────────────────────────

  /// La velocidad del agua en la celda [cell] (u/s, en el mundo; tangente
  /// al planeta) con el planeta de radio [radius]. Cero sin agua o quieta.
  Vector3 currentOf(int cell, double radius) {
    final f = _flow[cell];
    if (f == null || (_level[cell] ?? 0) == 0) return Vector3.zero();
    final col = VoxelGrid.columnOf(cell);
    final face = VoxelGrid.faceOfColumn(col);
    final u = VoxelGrid.edge(VoxelGrid.iOf(col)) + VoxelGrid.cellSize / 2;
    final v = VoxelGrid.edge(VoxelGrid.jOf(col)) + VoxelGrid.cellSize / 2;
    const h = VoxelGrid.cellSize / 2;
    final di = VoxelGrid.direction(face, u + h, v) -
        VoxelGrid.direction(face, u - h, v);
    final dj = VoxelGrid.direction(face, u, v + h) -
        VoxelGrid.direction(face, u, v - h);
    di.normalize();
    dj.normalize();
    final w = VoxelGrid.columnWidth(radius);
    final out = (di * f.$1 + dj * f.$2) * (w * hz / full);
    final s = out.length;
    if (s > maxCurrent) out.scale(maxCurrent / s);
    return out;
  }

  // ── Guardado y coop (`water.md` §12.7) ─────────────────────────────

  /// `{"v":1,"c":[clave, nivel, …]}`, por clave (igual en todas las PCs).
  Map<String, Object?> toJson() {
    final keys = _level.keys.toList()..sort();
    return {
      'v': 1,
      'c': [
        for (final k in keys) ...[k, _level[k]],
      ],
    };
  }

  /// Carga lo guardado (reemplaza todo) y despierta cada celda.
  void loadJson(Map<String, Object?> j) {
    clear();
    _readCells(j['c']);
  }

  void _readCells(Object? c, [int? onlyChunk]) {
    if (c is! List) return;
    for (var k = 0; k + 1 < c.length; k += 2) {
      final key = c[k], lv = c[k + 1];
      if (key is! num || lv is! num) continue;
      final cell = key.toInt();
      if (onlyChunk != null && chunkOf(cell) != onlyChunk) continue;
      _set(cell, lv.toInt().clamp(0, full));
      wake(cell);
    }
  }

  /// Todas las celdas con agua del trozo [chunk]: `[clave, nivel, …]`.
  List<int> chunkCells(int chunk) {
    final keys = cellsIn(chunk).toList()..sort();
    return [
      for (final k in keys) ...[k, _level[k]!],
    ];
  }

  /// Reemplaza el agua del trozo [chunk] con [cells] (lo que mandó el
  /// anfitrión).
  void applyChunk(int chunk, List<Object?> cells) {
    for (final c in cellsIn(chunk).toList()) {
      _set(c, 0);
      wake(c);
    }
    _readCells(cells, chunk);
  }

  void clear() {
    _level.clear();
    _byChunk.clear();
    _awake.clear();
    _sleeping.clear();
    _queue = const [];
    _queuePos = 0;
    _flow.clear();
    _flowNow.clear();
    _pressured.clear();
    _pressuredNext.clear();
    _changed.clear();
    _ticksDue = 0;
    _clock.reset();
  }

  /// Mensaje de un trozo (`{"k":"aguatrozo","t":trozo,"w":[…]}`).
  Map<String, Object?> chunkMessage(int chunk) =>
      {'k': 'aguatrozo', 't': chunk, 'w': chunkCells(chunk)};

  /// Mensaje del balde (`{"k":"balde","c":clave,"n":±cantidad}`).
  static Map<String, Object?> bucketMessage(int cell, int amount) =>
      {'k': 'balde', 'c': cell, 'n': amount};
}
