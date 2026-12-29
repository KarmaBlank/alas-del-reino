import 'dart:collection';
import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

import 'dig_materials.dart';
import 'cave_field.dart';
import 'rock_shape.dart';
import 'voxel_grid.dart';

/// Qué hace una operación (`picar.md` §2). El índice es el código que se
/// guarda: no reordenar. [flatCut] aplana sin rellenar (no alcanzó la
/// tierra, §1.1). [carve] es el golpe del pico desde 2026-12-09: saca una
/// esfera entera (`min`), así cada golpe ahonda lo mismo a cualquier
/// hondura; [dig] (resta suave) queda para los mundos guardados antes y
/// para el agua de celdas.
///
/// [window]: una entrada de las cuevas de ruido (`cuevas_v2.md` §13.7).
/// No cambia la densidad (el hueco lo abre `CaveField.topAt`): marca los
/// trozos que se mallan desde el suelo, con el terreno hundido.
enum DigOpKind { dig, add, flat, flatCut, carve, window }

/// Una operación sobre la densidad del suelo (`picar.md` §2): cavar o
/// sumar una esfera, o aplanar al plano [plane] (un radio). Dart puro; es
/// lo único que se guarda y se manda (nunca la malla).
class DigOp {
  const DigOp(this.kind, this.x, this.y, this.z, this.radius, this.amount,
      {this.material = DigMaterial.soil, this.plane = 0});

  /// Cavar con el pico donde miras.
  factory DigOp.dig(Vector3 c,
          {double radius = DigOps.pickRadius,
          double amount = DigOps.pickAmount}) =>
      DigOp(DigOpKind.dig, c.x, c.y, c.z, radius, amount,
          material: DigMaterial.air);

  /// Un golpe del pico (§2): saca la esfera de radio [radius]. Con
  /// [rise] (< [radius]) saca un elipsoide aplanado: [radius] a lo ancho
  /// y [rise] de alto (a lo largo del «arriba» de su centro); va en
  /// [plane] como la proporción rise / radius (las cavernas, §15.3; lo
  /// del jugador, 0: esfera).
  factory DigOp.carve(Vector3 c,
          {double radius = DigOps.carveRadius, double? rise}) =>
      DigOp(
        DigOpKind.carve,
        c.x,
        c.y,
        c.z,
        radius,
        0,
        material: DigMaterial.air,
        plane: rise == null || rise >= radius ? 0 : rise / radius,
      );

  /// Sumar [m] donde miras.
  factory DigOp.add(Vector3 c, DigMaterial m,
          {double radius = DigOps.pickRadius,
          double amount = DigOps.pickAmount}) =>
      DigOp(DigOpKind.add, c.x, c.y, c.z, radius, amount, material: m);

  /// Una entrada de las cuevas de ruido en [c] (sobre el suelo), de
  /// [radius] u en el plano.
  factory DigOp.window(Vector3 c, double radius) =>
      DigOp(DigOpKind.window, c.x, c.y, c.z, radius, 0,
          material: DigMaterial.air);

  /// Aplanar alrededor de [c] hasta el radio [plane] (el nivel). Con
  /// [fill] false solo corta (§1.1).
  factory DigOp.flat(Vector3 c, double plane,
          {double radius = DigOps.flatRadius, bool fill = true}) =>
      DigOp(fill ? DigOpKind.flat : DigOpKind.flatCut, c.x, c.y, c.z,
          radius, 1,
          plane: plane);

  /// Aplana (corta o rellena) hasta un plano.
  bool get flattens => kind == DigOpKind.flat || kind == DigOpKind.flatCut;

  final DigOpKind kind;
  final double x, y, z, radius, amount, plane;
  final DigMaterial material;

  Vector3 get center => Vector3(x, y, z);

  /// Si es un elipsoide aplanado (un [carve] con [plane] en (0, 1)).
  bool get flattened => kind == DigOpKind.carve && plane > 0 && plane < 1;

  /// Medio alto del hueco: [radius] o, aplanado, radius × plane.
  double get rise => flattened ? radius * plane : radius;

  /// Cuánto baja (o sube) la pared desde el centro a la distancia
  /// horizontal [rho] del eje: √(R² − ρ²) en la esfera.
  double drop(double rho) {
    final q = rho / radius;
    return rise * math.sqrt(math.max(0.0, 1 - q * q));
  }

  /// Distancia con signo al hueco de un [carve] (> 0 afuera). Aplanado,
  /// la aproximación de un elipsoide (k0 (k0 − 1) / k1): exacta en la
  /// pared, que es lo que mira la malla.
  double carveDistance(double px, double py, double pz) {
    final dx = px - x, dy = py - y, dz = pz - z;
    final d2 = dx * dx + dy * dy + dz * dz;
    if (!flattened) return math.sqrt(d2) - radius;
    final n = math.sqrt(x * x + y * y + z * z);
    final v = (dx * x + dy * y + dz * z) / n;
    final h2 = math.max(0.0, d2 - v * v);
    final a2 = radius * radius, b = radius * plane, b2 = b * b;
    final k0 = math.sqrt(h2 / a2 + v * v / b2);
    final k1 = math.sqrt(h2 / (a2 * a2) + v * v / (b2 * b2));
    if (k1 < 1e-12) return -b;
    return k0 * (k0 - 1) / k1;
  }

  /// Peso de la esfera en (px, py, pz): `(1 − (d/R)²)²`, 0 afuera.
  /// Aplanar usa una meseta (1 en la mitad de adentro, `picar.md` §2).
  double weight(double px, double py, double pz) {
    if (kind == DigOpKind.window) return 0;
    final dx = px - x, dy = py - y, dz = pz - z;
    final q = (dx * dx + dy * dy + dz * dz) / (radius * radius);
    if (q >= 1) return 0;
    if (flattens) {
      final s = math.min(1.0, 2 * (1 - math.sqrt(q)));
      return s * s * (3 - 2 * s);
    }
    final s = 1 - q;
    return s * s;
  }

  /// Desde este radio un [carve] es de una cueva de la semilla (el pico
  /// saca 0,25 u).
  static const naturalRadius = 1.0;

  /// Aplica la operación a la densidad [f] en el punto (px, py, pz) a
  /// distancia [len] del centro del planeta.
  double apply(double f, double px, double py, double pz, double len) {
    if (kind == DigOpKind.carve) {
      // La distancia con signo a la esfera (> 0 afuera): el suelo queda
      // con la menor. Un poco más allá del radio también, para que la
      // malla corte el borde donde va.
      final dx = px - x, dy = py - y, dz = pz - z;
      final d2 = dx * dx + dy * dy + dz * dz;
      final reach = radius + VoxelGrid.layer;
      if (d2 >= reach * reach) return f;
      final d = flattened ? carveDistance(px, py, pz) : math.sqrt(d2) - radius;
      // Las cuevas (no un golpe de pico, ni los barrancos y las bocas a
      // cielo abierto, con fuerza) van con forma de roca.
      if (radius < naturalRadius || amount != 0 || !RockShape.on) {
        return math.min(f, d);
      }
      if (flattened) {
        return math.min(f, RockShape.hall(d, px, py, pz, len, x, y, z, rise));
      }
      return RockShape.carve(f, px, py, pz, x, y, z, radius);
    }
    final w = weight(px, py, pz);
    if (w == 0) return f;
    switch (kind) {
      case DigOpKind.dig:
        return f - amount * w;
      case DigOpKind.add:
        return f + amount * w;
      case DigOpKind.flat:
        return f + w * ((plane - len) - f);
      case DigOpKind.flatCut:
        return f + w * math.min(0.0, (plane - len) - f);
      case DigOpKind.carve:
      case DigOpKind.window:
        return f;
    }
  }

  /// `[tipo, x, y, z, R, h, material, plano]`.
  List<num> toList() =>
      [kind.index, x, y, z, radius, amount, material.index, plane];

  static DigOp? fromList(Object? o) {
    if (o is! List || o.length < 8) return null;
    final v = <double>[];
    for (final e in o) {
      if (e is! num) return null;
      v.add(e.toDouble());
    }
    final k = v[0].toInt(), m = v[6].toInt();
    if (k < 0 || k >= DigOpKind.values.length) return null;
    if (m < 0 || m >= DigMaterial.values.length) return null;
    // Las cavernas (`picar.md` §15.3) pasan por acá hacia el isolate y
    // miden hasta ~5,4 u; lo del jugador, mucho menos; una entrada
    // (`cuevas_v2.md` §13.7), 12 u.
    final most = k == DigOpKind.window.index ? 16 : 8;
    if (!(v[4] > 0 && v[4] < most)) return null;
    return DigOp(DigOpKind.values[k], v[1], v[2], v[3], v[4], v[5],
        material: DigMaterial.values[m], plane: v[7]);
  }

  @override
  bool operator ==(Object other) =>
      other is DigOp &&
      other.kind == kind &&
      other.x == x &&
      other.y == y &&
      other.z == z &&
      other.radius == radius &&
      other.amount == amount &&
      other.material == material &&
      other.plane == plane;

  @override
  int get hashCode => Object.hash(kind, x, y, z, radius, amount, material, plane);
}

/// Las operaciones de un mundo, en orden (`picar.md` §4): las numeradas
/// (el orden que puso el anfitrión, o el propio jugando solo) y, encima,
/// las propias pendientes de número (invitado en coop). Índice por trozo
/// de `VoxelGrid` para evaluar solo las que tocan. Dart puro.
class DigOps {
  DigOps(this.planetRadius);

  /// Radio del planeta (para el ancho de las columnas).
  final double planetRadius;

  /// El pico (§2): R y alto de la esfera.
  static const pickRadius = 0.35, pickAmount = 0.35;

  /// El golpe del pico desde 2026-12-09 (§2): la esfera que saca.
  static const carveRadius = 0.25;

  /// Cuánto avanza el punto (x, y, z) a lo largo de la dirección [d] y el
  /// cuadrado de su distancia al eje (§6). Con la resta de vectores y no
  /// con `|c|² − (c·d)²`: a radio 12 500 y con [Vector3] de 32 bits, esa
  /// resta erraba ±20 u² y el suelo picado o aplanado se perdía al azar
  /// (la granja veía la loma natural: «Muy empinado», 2026-12-09).
  static ({double along, double lat2}) offAxis(
      double x, double y, double z, Vector3 d) {
    final dx = d.x, dy = d.y, dz = d.z;
    final n = math.sqrt(dx * dx + dy * dy + dz * dz);
    final ux = dx / n, uy = dy / n, uz = dz / n;
    final along = x * ux + y * uy + z * uz;
    final lx = x - ux * along, ly = y - uy * along, lz = z - uz * along;
    return (along: along, lat2: lx * lx + ly * ly + lz * lz);
  }

  /// La roca dura (§3.1): hondura máxima bajo el suelo natural. 80 u con
  /// las cuevas v2 (`cuevas_v2.md` §2; antes 12 u).
  static const maxDepth = CaveField.bottom;

  /// El golpe del pico apuntado a [center] (0,08 u adentro de lo que
  /// miras) con el suelo natural a [natural] (un radio). Cerca de la roca
  /// dura la esfera sube lo justo para que el fondo quede en [maxDepth];
  /// null si el fondo ya está ahí (§3.1).
  static DigOp? carveAt(Vector3 center, double natural) {
    final len = center.length;
    final depth = natural - len;
    if (depth >= maxDepth + 0.05) return null;
    if (depth + carveRadius <= maxDepth) return DigOp.carve(center);
    final up = center / len;
    return DigOp.carve(up * (natural - (maxDepth - carveRadius)));
  }

  /// Aplanar (§1.1): R (plano exacto en la mitad de adentro).
  static const flatRadius = 1.0;

  /// Lo aplanado queda con la capa de arriba del lugar hasta esta hondura
  /// bajo su superficie (§1.1).
  static const flatSoil = 0.3;

  /// Cuánto suelo vale un objeto al aplanar (§1.1): lo cortado da 1 y lo
  /// rellenado pide 1 por cada tanto (u³).
  static const flatUnit = 0.1;

  /// Columnas de margen alrededor de lo cambiado que se re-mallan (§5).
  static const margin = 12;

  final List<DigOp> _done = [];
  final List<(String, DigOp)> _pending = [];
  final Map<int, DigOp> _early = {};
  final Map<int, String> _earlyIds = {};

  /// Trozo → índices (en [_done]) de las operaciones que lo tocan.
  final Map<int, List<int>> _byChunk = {};

  /// Las cuevas cercanas (§13): esferas que salen de la semilla, se
  /// aplican antes que todas y no se guardan ni se mandan. [_open]: las
  /// de las bocas (las únicas que llegan a la hierba).
  final List<DigOp> _natural = [];
  // Por identidad: son siempre los mismos objetos (los de cada red de
  // cuevas), y el hash de 8 campos de [DigOp] hacía que armar el conjunto
  // de ~25 000 costara 8–12 ms cada vez que llegaba una región
  // (rendimiento, 2026-12-14).
  final Set<DigOp> _naturalSet = HashSet.identity(), _open = HashSet.identity();
  /// Trozo → índices de las cuevas que lo tocan, por partes (una por red,
  /// `picar.md` §16): (dónde empieza en [_natural], su índice). Las redes
  /// llegan indexadas del isolate y se usan tal cual.
  final List<({int start, Map<int, List<int>> chunks})> _naturalParts = [];

  /// Sube con cada cambio (para cachés).
  int get version => _version;
  int _version = 0;

  /// Qué trozos tocó cada una de las últimas [_logMax] versiones; null:
  /// todos.
  final List<Set<int>?> _log = [];
  static const _logMax = 64;

  void _bump(Set<int>? chunks) {
    _version++;
    _log.add(chunks);
    if (_log.length > _logMax) _log.removeAt(0);
  }

  /// Los trozos que cambiaron desde la versión [since]: así quien guarda
  /// algo por trozo rehace solo esos y no los demás (`rendimiento.md`
  /// §10.8). null: todos.
  Set<int>? changedSince(int since) {
    final n = _version - since;
    if (n < 0 || n > _log.length) return null;
    final out = <int>{};
    for (var i = _log.length - n; i < _log.length; i++) {
      final c = _log[i];
      if (c == null) return null;
      out.addAll(c);
    }
    return out;
  }

  /// Las numeradas, en orden.
  List<DigOp> get done => List.unmodifiable(_done);

  int get length => _done.length;
  int get pendingCount => _pending.length;
  bool get isEmpty => _done.isEmpty && _pending.isEmpty && _natural.isEmpty;

  /// Las de las cuevas (§13), en orden.
  List<DigOp> get natural => List.unmodifiable(_natural);

  /// Si [op] es de una cueva, y si es de una boca.
  bool isNatural(DigOp op) => _naturalSet.contains(op);
  bool isOpen(DigOp op) => _open.contains(op);

  /// Reemplaza las de las cuevas (§13): [ops] en orden y, de ellas, las
  /// que abren el suelo ([open]). [parts], si viene, es el índice por
  /// trozo de cada tramo de [ops] (una red de cuevas cada uno, armado fuera
  /// del hilo del juego, [indexByChunk]); si no, se arma aquí.
  ///
  /// Devuelve las bocas que entraron o salieron (para el pasto).
  List<DigOp> setNatural(Iterable<DigOp> ops,
      {Set<DigOp> open = const {},
      List<({int start, Map<int, List<int>> chunks})>? parts}) {
    _natural
      ..clear()
      ..addAll(ops);
    _naturalSet
      ..clear()
      ..addAll(_natural);
    final was = HashSet<DigOp>.identity()..addAll(_open);
    _open
      ..clear()
      ..addAll(open.where(_naturalSet.contains));
    // El índice de [bareAt], solo con las bocas que entran y salen
    // (rendimiento, 2026-12-14: rehacerlo entero eran tirones de 40–77 ms
    // al llegar cuevas volando).
    final changed = [
      for (final o in was)
        if (!_open.contains(o)) o,
      for (final o in _open)
        if (!was.contains(o)) o,
    ];
    if (_bareLive) {
      for (final o in changed) {
        if (_open.contains(o)) {
          _bareAdd(o);
        } else {
          _bareRemove(o);
        }
      }
    }
    _naturalParts.clear();
    if (parts != null) {
      _naturalParts.addAll(parts);
    } else if (_natural.isNotEmpty) {
      _naturalParts.add((start: 0, chunks: indexByChunk(_natural)));
    }
    _bump(null);
    return changed;
  }

  /// Todas en el orden en que se aplican: las cuevas, las numeradas y
  /// las pendientes.
  /// Las del jugador (numeradas y pendientes), sin las de las cuevas.
  Iterable<DigOp> get placed sync* {
    yield* _done;
    for (final p in _pending) {
      yield p.$2;
    }
  }

  Iterable<DigOp> get all sync* {
    yield* _natural;
    yield* _done;
    for (final p in _pending) {
      yield p.$2;
    }
  }

  // ── Trozos ────────────────────────────────────────────────────────

  /// Columnas que alcanza la esfera de [op] desde su columna (con
  /// holgura de 2).
  int _reach(DigOp op) {
    final c = op.center;
    final col = VoxelGrid.columnAt(c / c.length);
    // Solo para comparar en la foto de la cueva (`picar.md` §5): el
    // alcance de antes, con el ancho nominal.
    if (legacyReach) {
      return (op.radius / VoxelGrid.columnWidth(planetRadius)).ceil() + 2;
    }
    // El ancho de ahí, un 10 % menos (la esfera cruza columnas algo más
    // angostas hacia la esquina de la cara).
    final w = VoxelGrid.localColumnWidth(col, planetRadius) * 0.9;
    return (op.radius / w).ceil() + 2;
  }

  /// El alcance de antes de 2026-12-11 (ancho de columna nominal, que
  /// deja trozos de las salas sin mallar). Solo para medir y comparar.
  static bool legacyReach = false;

  /// Los trozos (misma cara) con alguna columna a ≤ [m] columnas de la
  /// columna [c]: el círculo que toca la esfera, no el cuadrado entero
  /// (en una sala de 4 u, ~1/5 menos trozos que mallar).
  static Set<int> chunksNear(int c, int m) {
    final face = VoxelGrid.faceOfColumn(c);
    final i = VoxelGrid.iOf(c), j = VoxelGrid.jOf(c);
    const n = VoxelGrid.chunk, last = VoxelGrid.cells - 1;
    final ci0 = (i - m).clamp(0, last) ~/ n, ci1 = (i + m).clamp(0, last) ~/ n;
    final cj0 = (j - m).clamp(0, last) ~/ n, cj1 = (j + m).clamp(0, last) ~/ n;
    int gap(int x, int a) => x < a * n ? a * n - x : math.max(0, x - (a * n + n - 1));
    return {
      for (var a = ci0; a <= ci1; a++)
        for (var b = cj0; b <= cj1; b++)
          if (gap(i, a) * gap(i, a) + gap(j, b) * gap(j, b) <= m * m)
            VoxelGrid.chunkKey(face, a, b),
    };
  }

  /// Los trozos cuya densidad cambia con [op].
  Set<int> touched(DigOp op) {
    final c = op.center;
    final len = c.length;
    if (len < 1e-9) return const {};
    return chunksNear(VoxelGrid.columnAt(c / len), _reach(op));
  }

  /// Los trozos que se re-mallan por [op] (los que toca y los vecinos a
  /// [margin] columnas, `picar.md` §5).
  Set<int> shownFor(DigOp op) {
    final c = op.center;
    final len = c.length;
    if (len < 1e-9) return const {};
    return chunksNear(VoxelGrid.columnAt(c / len), _reach(op) + margin);
  }

  /// Trozo → índices (en [ops]) de las que lo tocan.
  Map<int, List<int>> indexByChunk(List<DigOp> ops) {
    final out = <int, List<int>>{};
    for (var i = 0; i < ops.length; i++) {
      for (final k in touched(ops[i])) {
        (out[k] ??= []).add(i);
      }
    }
    return out;
  }

  /// Las operaciones (en orden) que cambian la densidad en el trozo
  /// [chunk].
  List<DigOp> opsFor(int chunk) {
    final idx = _byChunk[chunk];
    return [
      for (final p in _naturalParts)
        if (p.chunks[chunk] case final nat?)
          for (final i in nat) _natural[p.start + i],
      if (idx != null)
        for (final i in idx) _done[i],
      for (final p in _pending)
        if (touched(p.$2).contains(chunk)) p.$2,
    ];
  }

  /// Si el trozo [chunk] tiene alguna operación (numerada o pendiente),
  /// sin armar el conjunto entero ([chunks]: ~6 ms tras cada golpe).
  bool hasOps(int chunk) =>
      _byChunk.containsKey(chunk) ||
      _naturalParts.any((p) => p.chunks.containsKey(chunk)) ||
      _pending.any((p) => touched(p.$2).contains(chunk));

  /// Trozos con alguna operación (numerada o pendiente).
  ///
  /// Se arma una vez por [version] (eran 2–4 ms por llamada).
  Set<int> get chunks {
    if (_chunksVersion != version) {
      _chunksVersion = version;
      _chunksCache = {
        for (final p in _naturalParts) ...p.chunks.keys,
        ..._byChunk.keys,
        for (final p in _pending) ...touched(p.$2),
      };
    }
    return _chunksCache;
  }

  int _chunksVersion = -1;
  Set<int> _chunksCache = const {};

  // ── Agregar ───────────────────────────────────────────────────────

  Set<int> _append(DigOp op) {
    final i = _done.length;
    _done.add(op);
    if (_bareLive) _bareAdd(op);
    final at = touched(op);
    for (final k in at) {
      (_byChunk[k] ??= []).add(i);
    }
    return at;
  }

  /// Jugando solo o siendo el anfitrión: la agrega numerada y devuelve su
  /// índice.
  int push(DigOp op) {
    _bump(_append(op));
    return _done.length - 1;
  }

  /// Invitado: la aplica ya, pendiente de que el anfitrión le dé número.
  void pushPending(String id, DigOp op) {
    _pending.add((id, op));
    if (_bareLive) _bareAdd(op);
    _bump(touched(op));
  }

  /// Llegó la operación numerada [n] (con el [id] de quien la pidió, si
  /// era pendiente). Se aplican en orden de [n]: una que llega antes de
  /// tiempo espera a las que faltan; una repetida se ignora. Devuelve las
  /// que entraron (para re-mallar).
  List<DigOp> confirm(int n, DigOp op, {String? id}) {
    if (n < _done.length || _early.containsKey(n)) return const [];
    _early[n] = op;
    if (id != null) _earlyIds[n] = id;
    final added = <DigOp>[];
    final at = <int>{};
    while (_early.containsKey(_done.length)) {
      final k = _done.length;
      final o = _early.remove(k)!;
      final pid = _earlyIds.remove(k);
      if (pid != null) {
        _pending.removeWhere((p) {
          if (p.$1 != pid) return false;
          if (_bareLive) _bareRemove(p.$2);
          at.addAll(touched(p.$2));
          return true;
        });
      }
      at.addAll(_append(o));
      added.add(o);
    }
    if (added.isNotEmpty) _bump(at);
    return added;
  }

  void clear() {
    _bareLive = false;
    _done.clear();
    _pending.clear();
    _early.clear();
    _earlyIds.clear();
    _byChunk.clear();
    _natural.clear();
    _naturalSet.clear();
    _open.clear();
    _naturalParts.clear();
    _bump(null);
  }

  // ── Densidad ──────────────────────────────────────────────────────

  /// Cuánto más allá de la esfera se quita la hierba: media diagonal de
  /// una tesela de hierba (2×2 cuadros de ~0,6 u), así ninguna brizna de
  /// una tesela que quede cae dentro de lo tocado (`picar.md` §1).
  static const bareMargin = 0.9;

  /// Lado de las celdas del índice de [bareAt].
  static const _bareCell = 3.0;

  final Map<(int, int, int), List<DigOp>> _bare = {};

  /// Si [_bare] está armado: entonces cada operación que entra o sale lo
  /// toca solo en sus celdas ([_bareAdd], [_bareRemove]); se arma entero
  /// una sola vez, al primer [bareAt] después de cargar o vaciar.
  bool _bareLive = false;

  void _bareCells(DigOp op, void Function((int, int, int) k) f) {
    final m = op.radius + bareMargin;
    final (x0, y0, z0) = _bareKey(op.x - m, op.y - m, op.z - m);
    final (x1, y1, z1) = _bareKey(op.x + m, op.y + m, op.z + m);
    for (var x = x0; x <= x1; x++) {
      for (var y = y0; y <= y1; y++) {
        for (var z = z0; z <= z1; z++) {
          f((x, y, z));
        }
      }
    }
  }

  void _bareAdd(DigOp op) => _bareCells(op, (k) => (_bare[k] ??= []).add(op));

  void _bareRemove(DigOp op) => _bareCells(op, (k) {
        final l = _bare[k];
        if (l == null) return;
        l.remove(op);
        if (l.isEmpty) _bare.remove(k);
      });

  /// Para las pruebas: [bareAt] con el índice armado de cero.
  void rebuildBare() => _bareLive = false;

  static (int, int, int) _bareKey(double x, double y, double z) => (
        (x / _bareCell).floor(),
        (y / _bareCell).floor(),
        (z / _bareCell).floor(),
      );

  /// Si en [p] (el centro de una tesela de hierba) no crece hierba: cerca
  /// de un hoyo, de lo aplanado o de lo sumado (`picar.md` §1). Las de
  /// [except] no cuentan (esas las recorta el shader brizna a brizna).
  /// [margin] (≤ [bareMargin]): cuánto más allá de la esfera cuenta.
  bool bareAt(Vector3 p, {Set<DigOp>? except, double margin = bareMargin}) {
    assert(margin <= bareMargin);
    if (_done.isEmpty && _pending.isEmpty && _open.isEmpty) return false;
    if (!_bareLive) {
      _bareLive = true;
      _bare.clear();
      // De las cuevas, solo las bocas: las enterradas no llegan.
      for (final op in _open) {
        _bareAdd(op);
      }
      for (final op in _done) {
        _bareAdd(op);
      }
      for (final p in _pending) {
        _bareAdd(p.$2);
      }
    }
    final list = _bare[_bareKey(p.x, p.y, p.z)];
    if (list == null) return false;
    for (final op in list) {
      if (except != null && except.contains(op)) continue;
      final m = op.radius + margin;
      final dx = p.x - op.x, dy = p.y - op.y, dz = p.z - op.z;
      if (dx * dx + dy * dy + dz * dz < m * m) return true;
    }
    return false;
  }

  /// Brizna a brizna (en el shader de la hierba): sin hierba a menos de
  /// R + esto del centro, y crece entera 0,15 u más allá (`picar.md` §1).
  static const bladeMargin = 0.12;

  /// Cuántas operaciones recorta el shader y a qué distancia del viajero
  /// como mucho; las demás esconden la tesela entera ([bareAt]).
  static const shaderSlots = 16;
  static const shaderRange = 20.0;

  /// Las [n] operaciones más cercanas a [p] a menos de [within] u.
  List<DigOp> nearest(Vector3 p,
      {int n = shaderSlots, double within = shaderRange}) {
    final near = <(double, DigOp)>[
      for (final op in all)
        if ((!_naturalSet.contains(op) || _open.contains(op)) &&
            op.center.distanceTo(p) < within)
          (op.center.distanceTo(p), op),
    ]..sort((a, b) => a.$1.compareTo(b.$1));
    return [for (final e in near.take(n)) e.$2];
  }

  /// Lo que se le pasa al shader de la hierba: un hoyo por operación
  /// (centro, radio sin hierba) y una esfera que los contiene a todos con
  /// el fundido (radio 0 si no hay ninguno).
  static ({Vector4 bound, List<Vector4> holes}) shaderHoles(
      List<DigOp> ops) {
    if (ops.isEmpty) return (bound: Vector4.zero(), holes: const []);
    final holes = [
      for (final o in ops) Vector4(o.x, o.y, o.z, o.radius + bladeMargin),
    ];
    final c = Vector3.zero();
    for (final o in ops) {
      c.add(o.center);
    }
    c.scale(1 / ops.length);
    var r = 0.0;
    for (final h in holes) {
      r = math.max(r, c.distanceTo(Vector3(h.x, h.y, h.z)) + h.w + 0.15);
    }
    return (bound: Vector4(c.x, c.y, c.z, r), holes: holes);
  }

  /// La densidad en (px, py, pz) con la superficie natural a [base] (un
  /// radio) y las operaciones [ops] en orden: > 0 sólido.
  ///
  /// [caves]: las cuevas de ruido (`cuevas_v2.md` §3), debajo de las
  /// operaciones.
  static double densityWith(
      double base, double px, double py, double pz, Iterable<DigOp> ops,
      {CaveField? caves}) {
    final len = math.sqrt(px * px + py * py + pz * pz);
    var f = base - len;
    // Bajo el techo de las cuevas (más arriba en una entrada, §13.7).
    if (caves != null &&
        f > CaveField.entranceTop &&
        (f > CaveField.top || f > caves.topAt(px, py, pz, base))) {
      f = math.min(f, -caves.air(px, py, pz, base));
    }
    for (final o in ops) {
      f = o.apply(f, px, py, pz, len);
    }
    return f;
  }

  /// Las operaciones [ops] sobre la densidad [f] en (px, py, pz), que está
  /// a [len] del centro.
  static double applyAll(double f, double px, double py, double pz,
      double len, Iterable<DigOp> ops) {
    for (final o in ops) {
      f = o.apply(f, px, py, pz, len);
    }
    return f;
  }

  /// El radio de la primera superficie bajo [from] por la recta radial,
  /// con [density] (> 0 sólido) en función del radio: marcha de 0,05 u
  /// hacia abajo hasta [floor] y bisección. Si [from] ya está en sólido,
  /// sube hasta salir (máx. 1 u). null si no hay suelo (`picar.md` §6).
  /// El suelo para el viajero bajo tierra (`picar.md` §6), en una
  /// dirección a menos de 1 u de él: la primera superficie bajo sus pies
  /// + 0,35 u (un escalón). Si ahí ya hay roca es una pared del túnel: el
  /// suelo se queda en [feet] (antes se subía por ella hasta 1 u por
  /// cuadro y, al salir del alcance del túnel, aparecía arriba en la
  /// superficie). Solo si su propio centro quedó en la roca ([inRock]) se
  /// lo saca hacia arriba como antes.
  static double? tunnelGround(double Function(double r) density, double feet,
      double floor, {required bool inRock}) {
    final from = feet + 0.35;
    if (!inRock && density(from) > 0) return feet;
    return surfaceBelow(density, from, floor);
  }

  /// Las paredes de un túnel (`picar.md` §6): cuánto mover una esfera de
  /// radio [radius] en [center] para que no entre en la roca, o null.
  /// La esfera se mide un radio más arriba: así el piso (hasta ~56°) no
  /// empuja y quien está quieto en una cuesta del túnel no resbala; solo
  /// la pared y el techo. La física quita lo vertical: queda la pared.
  ///
  /// La densidad no es una distancia (las cuevas de ruido llegan a
  /// ~5 × más empinadas, las esferas cavadas cerca de 1 ×): la distancia
  /// a la pared se estima como densidad / |gradiente|, y se empuja hasta
  /// [wallIterations] veces, cada una con la normal del punto nuevo. Así
  /// en un rincón irregular (dos caras) sale por la bisectriz en vez de
  /// rebotar de una cara a la otra, y no se pasa de largo (2026-12-16:
  /// «en paredes muy irregulares el personaje se queda medio trabado»).
  /// En total, hasta [wallMaxPush] u por paso.
  ///
  /// Hacia abajo empuja solo un techo: roca justo sobre el cuerpo. Un
  /// saliente al costado (una esfera picada más honda que su radio deja
  /// una tapa) empujaba al que saltaba junto a la pared de vuelta al
  /// fondo en el mismo paso, y de una zanja de 0,4 u no se salía nunca
  /// (`picar.md` §6, 2026-12-17). Ahí empuja solo de lado.
  static Vector3? wallPush(
      double Function(Vector3 p) density, Vector3 center, double radius) {
    final p = center + center.normalized() * radius;
    // Lejos de todo: una muestra. Con pendiente de hasta [wallSteepest]
    // la pared no puede estar a menos de un radio.
    if (density(p) < -radius * wallSteepest) return null;
    const e = 0.05;
    final ex = Vector3(e, 0, 0), ey = Vector3(0, e, 0), ez = Vector3(0, 0, e);
    final total = Vector3.zero();
    for (var it = 0; it < wallIterations; it++) {
      final d0 = density(p);
      final g = Vector3(
        density(p + ex) - density(p - ex),
        density(p + ey) - density(p - ey),
        density(p + ez) - density(p - ez),
      )..scale(1 / (2 * e));
      final gl = g.length;
      if (gl < 1e-6) break;
      // Distancia con signo (negativa en el aire).
      final dist = d0 / gl;
      final want = radius + dist;
      if (want <= 1e-4) break;
      final room = wallMaxPush - total.length;
      if (room <= 1e-4) break;
      final move = g..scale(-math.min(want, room) / gl);
      p.add(move);
      total.add(move);
    }
    final up = center.normalized();
    final down = total.dot(up);
    if (down < 0 && density(center + up * (2 * radius)) <= 0) {
      total.addScaled(up, -down);
    }
    return total.length2 < 1e-12 ? null : total;
  }

  /// Cuántas veces se corrige el empuje de pared en un paso.
  static const wallIterations = 3;

  /// Lo más que la pared mueve en un paso (u).
  static const wallMaxPush = 0.3;

  /// Lo más empinada que llega la densidad de la roca (las cuevas de
  /// ruido, ~5): para descartar con una muestra lo que está lejos.
  static const wallSteepest = 6.0;

  static double? surfaceBelow(
      double Function(double r) density, double from, double floor) {
    const step = 0.05;
    var r = from;
    if (density(r) > 0) {
      // Enterrado: el techo de este sólido.
      var top = r;
      while (density(top) > 0 && top < from + 1) {
        top += step;
      }
      return _bisect(density, r, top);
    }
    // En el aire la densidad es casi la distancia a lo sólido (una esfera
    // picada lo es; la resta suave crece hasta ~2,5× más rápido): se baja
    // de a 0,4 de esa distancia. El primer metro, nunca menos de [step]
    // (escalones finos bajo los pies); más abajo, nunca menos de una capa
    // (0,15 u, lo que dibuja la malla). Un pozo de 12 u son ~100
    // consultas, no 240.
    var d = density(r);
    while (r > floor) {
      final min = r > from - 1 ? step : VoxelGrid.layer;
      final next = r - math.max(min, -d * 0.4);
      final dn = density(next);
      if (dn > 0) return _bisect(density, next, r);
      r = next;
      d = dn;
    }
    return null;
  }

  /// El cruce entre [solid] (sólido) y [air] (aire).
  static double _bisect(
      double Function(double r) density, double solid, double air) {
    for (var k = 0; k < 12; k++) {
      final m = (solid + air) / 2;
      if (density(m) > 0) {
        solid = m;
      } else {
        air = m;
      }
    }
    return (solid + air) / 2;
  }

  /// Desde cuánto bajo el suelo natural empieza a oscurecer, y en cuánto
  /// más llega a oscuro (§13).
  static const coverStart = 0.3, coverRamp = 2.5;

  /// Cuánto techo de roca hay a radio [r] (0..1, §13), con el suelo
  /// natural a [natural] y la superficie de más arriba a [top]: 0 al aire
  /// o en un pozo abierto (lo de arriba está bajo [r]); con roca encima,
  /// sube suave de 0 a 1 entre [coverStart] y [coverStart] + [coverRamp]
  /// bajo el suelo natural.
  static double roofCover(double natural, double top, double r) {
    final below = natural - r;
    if (below < coverStart || top < r + 0.2) return 0;
    final t = ((below - coverStart) / coverRamp).clamp(0.0, 1.0);
    return t * t * (3 - 2 * t);
  }

  /// El material sumado que cubre (px, py, pz): el de la última suma
  /// cuya esfera lo toca, o null.
  static DigMaterial? addedAt(
      double px, double py, double pz, Iterable<DigOp> ops) {
    DigMaterial? m;
    for (final o in ops) {
      if (o.kind == DigOpKind.add && o.weight(px, py, pz) > 0) {
        m = o.material;
      }
    }
    return m;
  }

  /// Qué hay en (px, py, pz) con el suelo natural a [base] (un radio) y
  /// las operaciones [ops] en orden (`picar.md` §3): lo cubierto (la
  /// última suma sobre el suelo natural, o la capa [flatTop] de un
  /// aplanado hasta [flatSoil] bajo su superficie) o, si no, el perfil
  /// [natural] a esa hondura (desde la capa 1 si alguna operación lo cavó:
  /// la pared de un hoyo no es la capa con pasto). [added]: lo cubrió una
  /// suma; [dug]: el mayor peso de lo que cavó o aplanó.
  static ({DigMaterial m, bool added, double dug}) materialWith(
      double px,
      double py,
      double pz,
      double base,
      Iterable<DigOp> ops,
      DigMaterial Function(int depth) natural,
      DigMaterial flatTop) {
    final len = math.sqrt(px * px + py * py + pz * pz);
    final above = len - base;
    DigMaterial? cover;
    var added = false;
    var dug = 0.0;
    for (final o in ops) {
      if (o.kind == DigOpKind.carve) {
        // La pared del golpe (en el borde el peso ya es 0) es cavada.
        final dx = px - o.x, dy = py - o.y, dz = pz - o.z;
        final r = o.radius + 0.1;
        if (dx * dx + dy * dy + dz * dz <= r * r &&
            (!o.flattened || o.carveDistance(px, py, pz) <= 0.1)) {
          dug = 1;
        }
        continue;
      }
      final w = o.weight(px, py, pz);
      if (w == 0) continue;
      switch (o.kind) {
        case DigOpKind.add:
          if (above > 0.03) {
            cover = o.material;
            added = true;
          }
        case DigOpKind.dig:
        case DigOpKind.carve:
          if (w > dug) dug = w;
        case DigOpKind.flat:
        case DigOpKind.flatCut:
          if (w > dug) dug = w;
          // La superficie que deja (sin otras operaciones): entre el suelo
          // natural y el plano según el peso.
          final top = base + w * (o.plane - base);
          if (len <= top + 0.03 && top - len < flatSoil) {
            cover = flatTop;
            added = false;
          }
        case DigOpKind.window:
          break;
      }
    }
    if (cover != null) return (m: cover, added: added, dug: dug);
    final depth = math.max(0, (-above / VoxelGrid.layer).floor());
    return (
      m: natural(dug > 0 ? math.max(1, depth) : depth),
      added: false,
      dug: dug,
    );
  }

  /// Lo que cambia [op] en el suelo, muestreado cada [step] u dentro de su
  /// esfera (`picar.md` §1.1): u³ que corta (por material, el de antes)
  /// y que rellena. [density] es la densidad de antes (> 0 sólido).
  static ({double cut, double fill, Map<DigMaterial, double> cutBy})
      exchange(DigOp op, double Function(Vector3 p) density,
          DigMaterial Function(Vector3 p) material,
          {double step = 0.15}) {
    final cutBy = <DigMaterial, double>{};
    var cut = 0.0, fill = 0.0;
    final vol = step * step * step;
    final n = (op.radius / step).ceil();
    final p = Vector3.zero();
    for (var a = -n; a <= n; a++) {
      for (var b = -n; b <= n; b++) {
        for (var c = -n; c <= n; c++) {
          p.setValues(op.x + a * step, op.y + b * step, op.z + c * step);
          if (op.weight(p.x, p.y, p.z) == 0) continue;
          final f0 = density(p);
          final f1 = op.apply(f0, p.x, p.y, p.z, p.length);
          if (f0 > 0 && f1 <= 0) {
            cut += vol;
            final m = material(p);
            cutBy[m] = (cutBy[m] ?? 0) + vol;
          } else if (f0 <= 0 && f1 > 0) {
            fill += vol;
          }
        }
      }
    }
    return (cut: cut, fill: fill, cutBy: cutBy);
  }

  /// Qué hay en un punto (§3): si está [above] u por encima del suelo
  /// natural (más de 0,03), lo sumado; si no, el perfil de [biome] a esa
  /// hondura.
  static DigMaterial materialAt(
      double above, DigMaterial? added, DigMaterial Function(int depth) natural) {
    if (above > 0.03 && added != null) return added;
    final depth = math.max(0, (-above / VoxelGrid.layer).floor());
    return natural(depth);
  }

  // ── Guardado, coop y migración ─────────────────────────────────────

  /// `{"v":2,"ops":[[…], …]}` (las numeradas; las pendientes no).
  Map<String, Object?> toJson() => {
        'v': 2,
        'ops': [for (final o in _done) o.toList()],
      };

  /// Carga lo guardado (reemplaza las numeradas; las pendientes siguen).
  void loadJson(Map<String, Object?> j) {
    _bareLive = false;
    _done.clear();
    _byChunk.clear();
    _early.clear();
    _earlyIds.clear();
    final ops = j['ops'];
    if (ops is List) {
      for (final o in ops) {
        final op = DigOp.fromList(o);
        if (op != null) _append(op);
      }
    }
    _bump(null);
  }

  /// La v1 de cubitos (`{"v":1,"c":[clave, material, …]}`) como
  /// operaciones (§4): cada cubito picado, una resta en su centro; cada
  /// puesto, una suma con su material. [baseAt] da el radio del suelo
  /// natural en una dirección (sin él, el radio del planeta).
  static List<DigOp> migrateV1(Map<String, Object?> j, double radius,
      {double Function(Vector3 dir)? baseAt}) {
    final c = j['c'];
    if (c is! List) return const [];
    final out = <DigOp>[];
    for (var k = 0; k + 1 < c.length; k += 2) {
      final key = c[k], mat = c[k + 1];
      if (key is! num || mat is! num) continue;
      final m = mat.toInt();
      if (m < 0 || m >= DigMaterial.values.length) continue;
      final op = fromCell(key.toInt(), DigMaterial.values[m], radius,
          baseAt: baseAt);
      out.add(op);
    }
    return out;
  }

  /// Un cubito de la v1 ([cell] con [m]: aire = picado) como operación.
  /// La fuerza es la hondura (o la altura) del centro respecto del suelo
  /// natural más una capa: el centro queda en aire (o sólido) aunque esté
  /// enterrado (o en el aire), y los vecinos se unen.
  static DigOp fromCell(int cell, DigMaterial m, double radius,
      {double Function(Vector3 dir)? baseAt}) {
    final col = VoxelGrid.columnOf(cell);
    final d = VoxelGrid.columnDirection(col);
    final r = VoxelGrid.layerBottom(radius, VoxelGrid.layerOf(cell)) +
        VoxelGrid.layer / 2;
    final c = d * r;
    final base = baseAt?.call(d) ?? radius;
    if (m == DigMaterial.air) {
      final h = math.max(0.0, base - r) + VoxelGrid.layer;
      return DigOp.dig(c, radius: cellRadius, amount: h);
    }
    final h = math.max(0.0, r - base) + VoxelGrid.layer;
    return DigOp.add(c, m, radius: cellRadius, amount: h);
  }

  /// R de la esfera equivalente a un cubito de la v1 (> 0,15: los
  /// vecinos se tocan).
  static const cellRadius = 0.16;

  /// Mensaje de coop de una operación numerada (§4).
  static Map<String, Object?> message(int n, DigOp op, {String? id}) =>
      {'k': 'cavar', 'n': n, 'op': op.toList(), 'id': ?id};

  /// Lo que pide un invitado al anfitrión (§4).
  static Map<String, Object?> request(String id, DigOp op) =>
      {'k': 'cavarPide', 'id': id, 'op': op.toList()};
}
