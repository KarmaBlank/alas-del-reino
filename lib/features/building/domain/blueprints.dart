import 'dart:math' as math;

import 'base_grid.dart';
import 'build_grid.dart';
import 'build_state.dart';
import 'build_support.dart';
import 'pieces.dart';
import 'pillar_depth.dart';

/// Una pieza de un plano: tipo y dónde va, en el marco de la base y
/// relativa a la esquina del plano (`construccion.md` §9).
typedef PlanPiece = ({String type, double x, double z, double h, double yaw});

/// Un plano: piezas que se proyectan como andamio (§9). Los del juego los
/// arma [Blueprints]; los del jugador salen de una caja de su obra
/// ([Blueprint.capture]). Dart puro.
class Blueprint {
  const Blueprint(this.id, this.name, this.width, this.depth, this.pieces,
      {this.masks = const {}, this.exact = false});

  /// Un plano del jugador (copiado o guardado): se pone igual que el
  /// original, sin cimiento ni nada que no tuviera
  /// (`construccion_v3.md` §7, [PlanSeat.exact]).
  final bool exact;

  /// Los huecos de las paredes editables (`construccion_v3.md` §5): índice
  /// en [pieces] → máscara. [placed] y el asiento conservan el orden.
  final Map<int, int> masks;

  final String id, name;

  /// Celdas que ocupa en x y en z (sin girar).
  final int width, depth;
  final List<PlanPiece> pieces;

  static const maxPieces = 500;

  /// Las piezas giradas [quarter] cuartos de vuelta y llevadas a la
  /// esquina (ox, oz) y al alto [oh]. El giro es alrededor de la esquina
  /// y luego se corre de a celdas enteras: todo queda en la grilla.
  List<PlanPiece> placed(double ox, double oz, double oh, int quarter) {
    final q = quarter % 4;
    const c = BaseRules.cell;
    final (dx, dz) = switch (q) {
      1 => (depth * c, 0.0),
      2 => (width * c, depth * c),
      3 => (0.0, width * c),
      _ => (0.0, 0.0),
    };
    final cs = [1, 0, -1, 0][q], sn = [0, 1, 0, -1][q];
    return [
      for (final p in pieces)
        (
          type: p.type,
          x: ox + dx + p.x * cs - p.z * sn,
          z: oz + dz + p.x * sn + p.z * cs,
          h: oh + p.h,
          yaw: _wrap(p.yaw + q * math.pi / 2),
        ),
    ];
  }

  /// Ancho y fondo girado [quarter] cuartos.
  (int, int) sizeTurned(int quarter) =>
      quarter.isOdd ? (depth, width) : (width, depth);

  Map<String, Object?> toJson() => {
        'v': 3,
        'id': id,
        'nombre': name,
        'w': width,
        'd': depth,
        'p': [
          for (final (i, p) in pieces.indexed) Scaffold.row(p, masks[i] ?? 0),
        ],
      };

  static Blueprint? fromJson(Object? m) {
    if (m is! Map) return null;
    final list = m['p'];
    if (list is! List) return null;
    // Uno guardado antes de la escala ×1,75 (§3.1) crece al leerlo.
    final k = _d(m['v']) >= 2 ? 1.0 : BaseRules.scale;
    final out = <PlanPiece>[];
    final masks = <int, int>{};
    for (final e in list.take(maxPieces)) {
      if (e is! List || e.length < 5) continue;
      final t = e[0];
      if (t is! String || Pieces.of(t) == null) continue;
      final mask = Scaffold.maskOf(t, e);
      if (mask != 0) masks[out.length] = mask;
      out.add((
        type: t,
        x: _d(e[1]) * k,
        z: _d(e[2]) * k,
        h: _d(e[3]) * k,
        yaw: _d(e[4]),
      ));
    }
    if (out.isEmpty) return null;
    return Blueprint(
      '${m['id'] ?? 'propio'}',
      '${m['nombre'] ?? 'Plano'}',
      ((m['w'] as num?) ?? 1).toInt(),
      ((m['d'] as num?) ?? 1).toInt(),
      out,
      masks: masks,
      exact: true,
    );
  }

  /// Un plano propio (§9.3) con las piezas de la caja de celdas entre
  /// (i0, j0) y (i1, j1), todos los niveles de [lo] a [hi] (alto del
  /// pie). [pieces]: (tipo, x, z, h, yaw) de la obra. Va relativo a la
  /// esquina de la caja y al nivel de [lo]. null si queda vacío.
  static Blueprint? capture(
    String id,
    String name,
    Iterable<PlanPiece> pieces, {
    required int i0,
    required int j0,
    required int i1,
    required int j1,
    required double lo,
    required double hi,
    List<int> masks = const [],
  }) {
    const c = BaseRules.cell;
    final ia = math.min(i0, i1), ib = math.max(i0, i1);
    final ja = math.min(j0, j1), jb = math.max(j0, j1);
    final x0 = ia * c, z0 = ja * c;
    // Lo de la caja, entero: la copia es igual al original (§7 v3).
    final all = pieces.toList();
    final keep = [
      for (final (k, p) in all.indexed)
        if (_inBox(p, i0, j0, i1, j1) && p.h >= lo - 0.3 && p.h <= hi + 0.3)
          k,
    ];
    if (keep.isEmpty) return null;
    final bottom = keep.map((k) => all[k].h).reduce(math.min);
    final level0 = BuildGrid.groundLevel(bottom + 0.06) * BuildGrid.level;
    final out = <PlanPiece>[];
    final kept = <int, int>{};
    for (final k in keep) {
      final p = all[k];
      if (k < masks.length && masks[k] != 0) kept[out.length] = masks[k];
      // Las de borde de la orilla de afuera entran (cierran la caja).
      out.add((
        type: p.type,
        x: p.x - x0,
        z: p.z - z0,
        h: p.h - level0,
        yaw: p.yaw,
      ));
      if (out.length >= maxPieces) break;
    }
    if (out.isEmpty) return null;
    return Blueprint(id, name, ib - ia + 1, jb - ja + 1, out,
        masks: kept, exact: true);
  }

  /// Un plano con las piezas elegidas [picked] (pieza y máscara de
  /// huecos; `construccion_v3.md` §7): relativo a la esquina de la celda
  /// más baja y al nivel de la más baja. null si no hay piezas.
  static Blueprint? fromPieces(
      String id, String name, List<(PlanPiece, int)> picked) {
    if (picked.isEmpty) return null;
    const c = BaseRules.cell, e = 1e-4;
    var minX = double.infinity, minZ = double.infinity;
    var maxX = -double.infinity, maxZ = -double.infinity;
    var lo = double.infinity;
    for (final (p, _) in picked) {
      minX = math.min(minX, p.x);
      minZ = math.min(minZ, p.z);
      maxX = math.max(maxX, p.x);
      maxZ = math.max(maxZ, p.z);
      lo = math.min(lo, p.h);
    }
    final i0 = (minX / c + e).floor(), j0 = (minZ / c + e).floor();
    final w = math.max(1, (maxX / c - e).ceil() - i0);
    final d = math.max(1, (maxZ / c - e).ceil() - j0);
    final level0 = BuildGrid.groundLevel(lo + 0.06) * BuildGrid.level;
    final out = <PlanPiece>[];
    final masks = <int, int>{};
    for (final (p, m) in picked.take(maxPieces)) {
      if (m != 0) masks[out.length] = m;
      out.add((
        type: p.type,
        x: p.x - i0 * c,
        z: p.z - j0 * c,
        h: p.h - level0,
        yaw: p.yaw,
      ));
    }
    return Blueprint(id, name, w, d, out, masks: masks, exact: true);
  }

  /// Los índices de [pieces] que son cimiento de lo de arriba: los
  /// cimientos de celda y los bloques de relleno ([BuildSupport.isFill])
  /// con una pieza de celda que no es relleno encima, en su columna, y el
  /// escalón de entrada (una escalera bajo el piso más bajo) y los
  /// pilares de piedra bajo el piso más bajo. Los pone el asiento de cada
  /// plano del juego. Lo usa el paso de los mundos con bloques
  /// (`BuildState`); una copia sí los lleva.
  static Set<int> footingsOf(List<PlanPiece> pieces) {
    const c = BaseRules.cell;
    (int, int) col(PlanPiece p) => ((p.x / c).floor(), (p.z / c).floor());
    // Lo más bajo que no es relleno, por columna, y el piso más bajo.
    final low = <(int, int), double>{};
    var floor = double.infinity;
    for (final p in pieces) {
      final d = Pieces.of(p.type);
      if (d == null || d.snap != Snap.cell || d.isPath) continue;
      if (BuildSupport.isFill(p.type)) continue;
      final k = col(p);
      low[k] = math.min(low[k] ?? double.infinity, p.h);
      if (!_stairs.contains(p.type) && !PlanSeat.stiltTypes.contains(p.type)) {
        floor = math.min(floor, p.h);
      }
    }
    // El escalón de entrada: una escalera que arranca bajo el piso más
    // bajo (las de adentro arrancan en un piso).
    bool step(PlanPiece p) =>
        (_stairs.contains(p.type) || PlanSeat.stiltTypes.contains(p.type)) &&
        p.h < floor - 1e-3;
    // Sobre pilares bajo el piso (§8), las vigas del piso más bajo son
    // parte de ese cimiento: tampoco viajan.
    final stilts =
        pieces.any((p) => PlanSeat.stiltTypes.contains(p.type) && step(p));
    bool beam(PlanPiece p) =>
        stilts &&
        BuildSupport.beam(p.type) &&
        (p.h - floor).abs() < 1e-3;
    return {
      for (final (i, p) in pieces.indexed)
        if (p.type == Pieces.cimientoPiedra ||
            step(p) ||
            beam(p) ||
            (BuildSupport.isFill(p.type) &&
                p.h < (low[col(p)] ?? -double.infinity) - 1e-3))
          i,
    };
  }

  static const _stairs = {Pieces.escalera, Pieces.escaleraSillar};

  /// ¿Cae [p] en la huella de celdas entre (i0, j0) y (i1, j1)? Las de
  /// borde de la orilla de afuera entran (cierran la caja).
  static bool _inBox(PlanPiece p, int i0, int j0, int i1, int j1) {
    const c = BaseRules.cell, e = 1e-6;
    final x0 = math.min(i0, i1) * c, x1 = (math.max(i0, i1) + 1) * c;
    final z0 = math.min(j0, j1) * c, z1 = (math.max(j0, j1) + 1) * c;
    return p.x >= x0 - e && p.x <= x1 + e && p.z >= z0 - e && p.z <= z1 + e;
  }

  /// El pie más bajo, el pie más alto y el tope más alto de las piezas
  /// dentro de la huella (§9.3: la caja de Ctrl + C va de [lo] a [top] y
  /// se guarda todo entre [lo] y [hi]). null si no hay ninguna.
  static ({double lo, double hi, double top})? heightsIn(
      Iterable<PlanPiece> pieces, int i0, int j0, int i1, int j1) {
    double? lo, hi, top;
    for (final p in pieces) {
      if (!_inBox(p, i0, j0, i1, j1)) continue;
      final t = p.h + Pieces.of(p.type)!.height;
      lo = lo == null ? p.h : math.min(lo, p.h);
      hi = hi == null ? p.h : math.max(hi, p.h);
      top = top == null ? t : math.max(top, t);
    }
    if (lo == null) return null;
    return (lo: lo, hi: hi!, top: top!);
  }

  /// Todo el costo de [pieces] (§9.2).
  static Map<String, int> costOf(Iterable<PlanPiece> pieces) {
    final out = <String, int>{};
    for (final p in pieces) {
      for (final e in Pieces.of(p.type)!.cost.entries) {
        out[e.key] = (out[e.key] ?? 0) + e.value;
      }
    }
    return out;
  }

  /// El costo del plano entero, sin cimiento.
  Map<String, int> get cost => costOf(pieces);

  /// «construida» o «construido», según el género de [name] (§9.2): lo
  /// dice su primera palabra («Casa del Hobbit», «Torre de vigía»:
  /// femenino; «Corral con establo», «Plano 3»: masculino).
  static String builtWord(String name) {
    final first = name.trim().split(' ').first.toLowerCase();
    const feminine = {'torre', 'base', 'fuente', 'calle', 'nave'};
    const masculine = {'día', 'mapa', 'sistema', 'tema', 'planeta'};
    final fem = feminine.contains(first) ||
        (first.endsWith('a') && !masculine.contains(first)) ||
        first.endsWith('ión') ||
        first.endsWith('dad');
    return fem ? 'construida' : 'construido';
  }

  /// Casa de tierra (§9.2): lleva lomas de pasto. Su cimiento es de
  /// tierra y se rodea de un terraplén en pendiente.
  bool get earthy => pieces.any(
      (p) => p.type == Pieces.loma || p.type == Pieces.lomaEsquina);
}

/// Un plano asentado en el terreno (`construccion.md` §9.2): el nivel de
/// grilla del piso, las piezas (los caminos pegados al suelo y, al final,
/// los bloques de cimiento) y por qué no va, si no va. Dart puro.
class PlanSeat {
  const PlanSeat(this.level, this.pieces, this.foundations, this.why,
      {this.masks = const {}});

  final int level;
  final List<PlanPiece> pieces;

  /// Máscaras por índice de [pieces] que pone el asiento: lo que baja cada
  /// pilar hasta el terreno ([PillarDepth]).
  final Map<int, int> masks;

  /// Cuántas de [pieces], al final, agrega el asiento (cimiento y
  /// escalones de entrada).
  final int foundations;
  final String? why;

  /// El piso queda a lo sumo [sink] bajo el punto más alto de la huella.
  static const sink = 0.10;

  /// Un hueco de más de [gap] bajo una celda lleva cimiento.
  static const gap = 0.12;

  /// Bloques de cimiento como mucho (más: «muy desnivelado»).
  static const maxFoundation = 2;
  static const foundation = Pieces.bloquePiedra;

  /// El cimiento de piedra de una celda: una pieza que baja hasta el
  /// terreno ([PillarDepth]); el de las casas de tierra sigue en bloques.
  static const stoneFooting = Pieces.cimientoPiedra;

  /// El cimiento y el terraplén de una casa de tierra (§9.2).
  static const earthFoundation = Pieces.bloqueTierra;

  /// Una puerta más alta que esto sobre el suelo de afuera lleva escalón.
  static const doorStep = 0.15;

  /// Si el cimiento de alguna celda quedaría más de esto a la vista (u
  /// del mundo), el plano va sobre pilares con vigas en vez de cimiento
  /// (`construccion_v3.md` §8: un cimiento alto se ve como pedestal). El
  /// piso va en la grilla de niveles (0,735), así que en cualquier loma
  /// asoma hasta un nivel: los pilares, desde algo más de uno.
  static const tallFooting = 1.0;

  /// La escalinata de entrada baja a lo sumo tantos tramos hacia afuera.
  static const maxSteps = 3;

  /// El escalón de entrada: de madera en las casas de tierra, de sillar
  /// (macizo hasta el suelo, como el cimiento) en las demás.
  static const woodStep = Pieces.escalera, stoneStep = Pieces.escaleraSillar;

  static const _doors = {
    Pieces.puerta,
    Pieces.puertaRedonda,
    Pieces.arco,
    Pieces.marcoPuertaPiedra,
    Pieces.marcoPuertaLadrillo,
    Pieces.marcoPuertaAdobe,
    Pieces.marcoPuertaSillar,
    Pieces.marcoPuertaTroncos,
  };

  /// El terreno como lo ve el apoyo de un plano asentado en el nivel
  /// [level] (`construccion_v3.md` §4): donde el asiento podría poner
  /// cimiento (el terreno hasta [maxFoundation] bloques y [gap] bajo el
  /// piso), el piso del plano cuenta como suelo. Así lo que el asiento de
  /// v2 deja suelto a ras del plano (la pared y la cerca de la obra de
  /// prueba en una loma) apoya, y lo que sale en voladizo más arriba no.
  static double Function(double x, double z) seatGround(
      double Function(double x, double z) groundAt, int level) {
    const l = BuildGrid.level;
    final floor = level * l;
    return (x, z) {
      final g = groundAt(x, z);
      return g >= floor - maxFoundation * l - gap ? math.max(g, floor) : g;
    };
  }

  /// Lo que del asiento [seat] quedaría en el aire (`construccion_v3.md`
  /// §4), con lo que ya hay en la obra [existing]: lo que mira el martillo
  /// antes de proyectar (y el test del terreno real).
  static List<PieceRecord> looseOf(
      PlanSeat seat, double Function(double x, double z) groundAt,
      {int base = -1, Iterable<PieceRecord> existing = const []}) {
    var id = -1;
    final recs = [
      for (final p in seat.pieces)
        PieceRecord(id: id--, base: base, type: p.type, x: p.x, z: p.z,
            h: p.h, yaw: p.yaw, author: '', born: 0),
    ];
    final sup = BuildSupport(
        [...existing, ...recs], seatGround(groundAt, seat.level));
    return [
      for (final r in recs)
        if (!sup.supported(r.id)) r,
    ];
  }

  /// Una copia o un plano propio ([Blueprint.exact]) en el nivel [level]:
  /// las piezas del original y nada más (`construccion_v3.md` §7). Solo
  /// los pilares, pilotes y cimientos que ya traía bajan hasta el terreno,
  /// como puestos a mano; uno parado sobre otro no baja (se encimarían).
  static PlanSeat exact(Blueprint bp, int quarter, double ox, double oz,
      int level, double Function(double x, double z) groundAt) {
    final out = [
      for (final p in bp.placed(ox, oz, level * BuildGrid.level, quarter))
        Pieces.of(p.type)!.isPath
            ? (type: p.type, x: p.x, z: p.z, h: groundAt(p.x, p.z), yaw: p.yaw)
            : p,
    ];
    (int, int, int) spot(double x, double z, double h) => (
          (x * 100).round(),
          (z * 100).round(),
          (h / BuildGrid.level).round()
        );
    final deep = {
      for (final p in out)
        if (PillarDepth.applies(p.type)) spot(p.x, p.z, p.h),
    };
    return PlanSeat(level, out, 0, null, masks: {
      for (final (i, p) in out.indexed)
        if (PillarDepth.applies(p.type))
          i: deep.contains(spot(p.x, p.z, p.h - BuildGrid.level))
              ? PillarDepth.maskFor(0)
              : PillarDepth.maskCopy(
                  p.h - groundAt(p.x, p.z), bp.masks[i] ?? 0),
    });
  }

  /// El nivel para poner la copia [bp] en el terreno: el mismo que tomaría
  /// su pieza más baja puesta a mano en el punto más alto que pisa.
  static int exactLevel(Blueprint bp, int quarter, double ox, double oz,
      double Function(double x, double z) groundAt) {
    var top = -double.infinity;
    for (final p in bp.placed(ox, oz, 0, quarter)) {
      if (p.h > 0.3 || Pieces.of(p.type)!.isPath) continue;
      top = math.max(top, groundAt(p.x, p.z));
    }
    return BuildGrid.groundLevel(top.isFinite ? top : 0);
  }

  /// Si la copia puesta en [seat] se apoya en algo: una pieza suya toca el
  /// terreno o lo que ya hay ([existing]). Con eso basta.
  static bool holds(
      PlanSeat seat, double Function(double x, double z) groundAt,
      {Iterable<PieceRecord> existing = const []}) {
    var id = -1;
    final recs = [
      for (final (i, p) in seat.pieces.indexed)
        PieceRecord(id: id--, base: -1, type: p.type, x: p.x, z: p.z,
            h: p.h, yaw: p.yaw, author: '', born: 0, mask: seat.masks[i] ?? 0),
    ];
    final sup = BuildSupport([...existing, ...recs], groundAt);
    return recs.any((r) => sup.supported(r.id));
  }

  /// Asienta [bp] girado [quarter] con la esquina en (ox, oz). [groundAt]
  /// da el alto del terreno en el marco de la base.
  static PlanSeat seat(Blueprint bp, int quarter, double ox, double oz,
      double Function(double x, double z) groundAt) {
    const c = BaseRules.cell, l = BuildGrid.level;
    final (w, d) = bp.sizeTurned(quarter);
    final corners = [
      for (var j = 0; j <= d; j++)
        for (var i = 0; i <= w; i++) groundAt(ox + i * c, oz + j * c),
    ];
    final low = List.filled(w * d, 0.0);
    var top = -double.infinity;
    for (var j = 0; j < d; j++) {
      for (var i = 0; i < w; i++) {
        final g = [
          groundAt(ox + (i + 0.5) * c, oz + (j + 0.5) * c),
          corners[j * (w + 1) + i],
          corners[j * (w + 1) + i + 1],
          corners[(j + 1) * (w + 1) + i],
          corners[(j + 1) * (w + 1) + i + 1],
        ];
        final lo = g.reduce(math.min), hi = g.reduce(math.max);
        low[j * w + i] = lo;
        top = math.max(top, hi);
      }
    }
    final level = ((top - sink) / l).ceil();
    final floor = level * l;
    int blocksFor(double ground) {
      final h = floor - ground;
      return h <= gap ? 0 : ((h - gap) / l).ceil();
    }

    final out = <PlanPiece>[];
    final cells = <int>{};
    for (final p in bp.placed(ox, oz, floor, quarter)) {
      final def = Pieces.of(p.type)!;
      if (def.isPath) {
        out.add((type: p.type, x: p.x, z: p.z, h: groundAt(p.x, p.z), yaw: p.yaw));
        continue;
      }
      out.add(p);
      if (def.snap == Snap.cell && (p.h - floor).abs() < 0.06) {
        final i = ((p.x - ox) / c).floor().clamp(0, w - 1);
        final j = ((p.z - oz) / c).floor().clamp(0, d - 1);
        cells.add(j * w + i);
      }
    }
    final base = out.length;
    // Por celda (`construccion_v3.md` §8): cimiento donde asoma hasta
    // [tallFooting]; las que asoman más van sobre pilares con vigas (en
    // una loma: muro de cimiento del lado alto, pocos pilares del bajo).
    final tall = {
      if (!bp.earthy)
        for (final k in cells)
          if (floor - low[k] > tallFooting) k,
    };
    final stilts = tall.isNotEmpty;
    if (stilts) {
      _stilts(out, cells, tall, w, ox, oz, level, _woody(out));
    }
    for (final k in cells.toList()..sort()) {
      if (tall.contains(k)) continue;
      final n = blocksFor(low[k]);
      final x = ox + (k % w + 0.5) * c, z = oz + (k ~/ w + 0.5) * c;
      if (n == 0) continue;
      // Una pieza hasta el terreno (§2.1 v3), no una pila de bloques
      // (tampoco en las casas de tierra, etapa 5b).
      out.add((type: stoneFooting, x: x, z: z, h: (level - 1) * l, yaw: 0));
    }
    // Muy desnivelado: solo si alguna celda con piso a ras pide más
    // cimiento del que hay. Un plano sin piso a ras (sobre pilares,
    // `construccion_v3.md` §4) no: ahí decide el apoyo.
    // Sobre pilares decide lo que bajan los pilares (más abajo).
    var steep = cells.any(
        (k) => !tall.contains(k) && blocksFor(low[k]) > maxFoundation);
    // Escalinata de entrada: afuera de cada puerta que quede alta sobre el
    // suelo de afuera (el paso del viajero es 0,22), tramos de un nivel
    // que bajan derecho hacia afuera hasta el suelo (a lo sumo
    // [maxSteps]), cada uno con su cimiento si le queda hueco debajo.
    final step = bp.earthy ? woodStep : stoneStep;
    for (final e in doorsOf(out.sublist(0, base), w, d, ox, oz, floor)) {
      // En ladera, el suelo al pie de la hoja puede quedar más abajo que el
      // del medio de la celda de afuera.
      final low = math.min(groundAt(e.cx, e.cz),
          groundAt(e.cx - e.nx * c * 0.4, e.cz - e.nz * c * 0.4));
      if (floor - low <= doorStep) continue;
      // La escalera sube hacia la puerta (−n): +x 3π/2, −x π/2, +z 0, −z π.
      final yaw = e.nx < -0.5
          ? 3 * math.pi / 2
          : e.nx > 0.5
          ? math.pi / 2
          : e.nz < -0.5
          ? 0.0
          : math.pi;
      for (var k = 0; k < maxSteps; k++) {
        final x = e.cx + e.nx * k * c, z = e.cz + e.nz * k * c;
        final h = (level - 1 - k) * l;
        final g = groundAt(x, z);
        out.add((type: step, x: x, z: z, h: h, yaw: yaw));
        // El tramo que sigue, si este queda más de medio nivel sobre el
        // suelo de afuera (y hay suelo más abajo para llegar).
        final next = groundAt(x + e.nx * c, z + e.nz * c);
        final more = h - g > l / 2 && h - next > l / 2 && k + 1 < maxSteps;
        final under = h - g;
        final n = under <= gap ? 0 : ((under - gap) / l).ceil();
        if (!more && n + 1 + k > maxFoundation + 1) steep = true;
        if (n > 0) {
          out.add((type: stoneFooting, x: x, z: z, h: h - l, yaw: 0));
        }
        if (!more) break;
      }
    }
    if (stilts) {
      // Los pilares que no llegan: muy desnivelado.
      for (final p in out.skip(base)) {
        if (stiltTypes.contains(p.type) &&
            p.h - groundAt(p.x, p.z) > PillarDepth.max) {
          steep = true;
        }
      }
    }
    if (bp.earthy) {
      _berm(out, out.sublist(0, base), w, d, ox, oz, level, groundAt);
    }
    final why = steep ? 'Muy desnivelado: busca un lugar más plano' : null;
    // Cada pilar y cada cimiento baja justo hasta el terreno (§2.1 v3).
    final masks = <int, int>{
      for (final (i, p) in out.indexed)
        if (PillarDepth.applies(p.type))
          i: PillarDepth.maskFor(p.h - groundAt(p.x, p.z)),
    };
    return PlanSeat(level, out, out.length - base, why, masks: masks);
  }

  /// Los pilares que pone el asiento (§8): de piedra o pilote de tronco.
  static const stiltTypes = {Pieces.pilarPiedra, Pieces.piloteTronco};

  /// Si las paredes del piso de abajo de [pieces] son bastante más de
  /// madera o troncos que de piedra, sillar, ladrillo o adobe: los pilares del
  /// asiento son pilotes de tronco con vigas de tronco.
  static bool _woody(List<PlanPiece> pieces) {
    if (pieces.isEmpty) return false;
    final lo = pieces.map((p) => p.h).reduce(math.min);
    var wood = 0, stone = 0;
    for (final p in pieces) {
      final d = Pieces.of(p.type);
      if (d == null || d.snap != Snap.edge || p.h > lo + 0.06) continue;
      if (d.cost.keys.any(BuildSupport.heavy.contains)) {
        stone++;
      } else if (d.cost.containsKey('madera')) {
        wood++;
      }
    }
    // Las ventanas, puertas y hastiales de madera de una casa de piedra
    // no la vuelven de madera: hace falta el doble.
    return wood > 2 * stone;
  }

  /// Pilares con vigas bajo las celdas altas [tall] de las celdas con piso
  /// a ras [cells] (`construccion_v3.md` §8). Una viga bajo cada borde de
  /// esas celdas que no tenga ya una pieza (la pared, la puerta) en el
  /// nivel del piso, y pilares solo donde hacen falta: en las esquinas
  /// de la orilla del piso y uno cada 2 celdas a lo largo de ella (y cada
  /// 2 × 2 adentro); ninguno junto a una celda con cimiento, que ya
  /// carga. De piedra, o pilotes de tronco con vigas de tronco si la casa
  /// es de madera ([wood]).
  static void _stilts(
    List<PlanPiece> out,
    Set<int> cells,
    Set<int> tall,
    int w,
    double ox,
    double oz,
    int level,
    bool wood,
  ) {
    const c = BaseRules.cell, l = BuildGrid.level;
    final floor = level * l;
    String key(double x, double z) =>
        '${(x / c * 2).round()}:${(z / c * 2).round()}';
    // Lo que ya ocupa un borde en el nivel del piso (la pared, la puerta)
    // o una esquina en el de abajo (un poste o pilar del plano).
    final taken = <String>{
      for (final p in out)
        if (Pieces.of(p.type) case final d?
            when d.snap == Snap.edge && (p.h - floor).abs() < 0.06 ||
                d.snap == Snap.vertex && (p.h - (floor - l)).abs() < 0.06)
          key(p.x, p.z),
    };
    bool floored(int i, int j) =>
        i >= 0 && i < w && j >= 0 && cells.contains(j * w + i);
    bool high(int i, int j) => floored(i, j) && tall.contains(j * w + i);
    final verts = <(int, int)>{};
    final edges = <(int, int, bool)>{};
    for (final k in tall) {
      final i = k % w, j = k ~/ w;
      verts.addAll([(i, j), (i + 1, j), (i, j + 1), (i + 1, j + 1)]);
      edges.addAll([
        (i, j, true),
        (i, j + 1, true),
        (i, j, false),
        (i + 1, j, false),
      ]);
    }
    final post = wood ? Pieces.piloteTronco : Pieces.pilarPiedra;
    for (final (i, j)
        in verts.toList()
          ..sort((a, b) => a.$2 != b.$2 ? a.$2 - b.$2 : a.$1 - b.$1)) {
      // Las 4 celdas alrededor de la esquina: (i−1, j−1) (i, j−1)
      // (i−1, j) (i, j).
      final around = [(i - 1, j - 1), (i, j - 1), (i - 1, j), (i, j)];
      // Junto a una celda con cimiento: ya carga.
      if (around.any((q) => floored(q.$1, q.$2) && !high(q.$1, q.$2))) {
        continue;
      }
      final inside = [for (final q in around) floored(q.$1, q.$2)];
      final n = inside.where((b) => b).length;
      bool keep;
      if (n == 4) {
        keep = i.isEven && j.isEven; // adentro
      } else if (n == 2 && inside[0] == inside[3]) {
        keep = true; // dos en diagonal: una esquina
      } else if (n == 2) {
        // Orilla derecha: a lo largo de x (arriba o abajo) o de z.
        keep = inside[0] == inside[1] ? i.isEven : j.isEven;
      } else {
        keep = true; // esquina (1 o 3 celdas)
      }
      if (!keep) continue;
      final x = ox + i * c, z = oz + j * c;
      if (taken.contains(key(x, z))) continue;
      out.add((type: post, x: x, z: z, h: floor - l, yaw: 0.0));
    }
    for (final (i, j, alongX)
        in edges.toList()..sort(
          (a, b) => a.$2 != b.$2
              ? a.$2 - b.$2
              : a.$1 != b.$1
              ? a.$1 - b.$1
              : (a.$3 ? 0 : 1) - (b.$3 ? 0 : 1),
        )) {
      final x = ox + (alongX ? i + 0.5 : i.toDouble()) * c;
      final z = oz + (alongX ? j.toDouble() : j + 0.5) * c;
      if (taken.contains(key(x, z))) continue;
      out.add((
        type: wood ? Pieces.vigaTroncos : Pieces.vigaMadera,
        x: x,
        z: z,
        h: floor,
        yaw: alongX ? 0.0 : math.pi / 2,
      ));
    }
  }

  /// El terraplén de una casa de tierra (§9.2): en cada celda de afuera
  /// del borde (menos en el frente de las puertas, que queda a la vista
  /// con sus ventanas) donde el suelo queda más de
  /// [gap] bajo el piso, bloques de tierra hasta el suelo (a lo sumo
  /// [maxFoundation]) y una loma encima que sube hacia la casa.
  static void _berm(List<PlanPiece> out, List<PlanPiece> house, int w, int d,
      double ox, double oz, int level, double Function(double, double) groundAt) {
    const c = BaseRules.cell, l = BuildGrid.level;
    final floor = level * l;
    // Los lados con puerta, por su normal hacia afuera.
    final fronts = {
      for (final e in doorsOf(house, w, d, ox, oz, floor))
        (e.nx.round(), e.nz.round()),
    };
    // Celda de afuera, su lado y el giro de la loma (sube hacia la casa,
    // como las del domo: 0 hacia +z, π hacia −z, −π/2 hacia +x, π/2
    // hacia −x).
    final ring = <(int, int, (int, int), double)>[
      for (var i = 0; i < w; i++) ...[
        (i, -1, (0, -1), 0.0),
        (i, d, (0, 1), math.pi),
      ],
      for (var j = 0; j < d; j++) ...[
        (-1, j, (-1, 0), -math.pi / 2),
        (w, j, (1, 0), math.pi / 2),
      ],
    ];
    for (final (i, j, side, yaw) in ring) {
      if (fronts.contains(side)) continue;
      final x = ox + (i + 0.5) * c, z = oz + (j + 0.5) * c;
      final g = [
        groundAt(x, z),
        groundAt(x - c / 2, z - c / 2),
        groundAt(x + c / 2, z - c / 2),
        groundAt(x - c / 2, z + c / 2),
        groundAt(x + c / 2, z + c / 2),
      ].reduce(math.min);
      final h = floor - g;
      if (h <= gap) continue;
      // Un cimiento hasta el suelo (etapa 5b, no bloques de tierra) y la
      // loma encima.
      out.add((type: stoneFooting, x: x, z: z, h: (level - 1) * l, yaw: 0));
      out.add((type: Pieces.loma, x: x, z: z, h: (level - 1) * l, yaw: yaw));
    }
  }

  /// Las puertas (y arcos) al nivel [floor] en el borde de la huella
  /// [w] × [d] con esquina en (ox, oz): dónde están, hacia dónde da
  /// afuera (nx, nz) y el centro de la celda de afuera (cx, cz). También
  /// las que dan a un patio del plano: con piso de un lado y nada (o un
  /// camino) del otro.
  static List<PlanDoor> doorsOf(List<PlanPiece> pieces, int w, int d,
      double ox, double oz, double floor) {
    const c = BaseRules.cell;
    final out = <PlanDoor>[];
    // Las celdas ocupadas a ras del piso (los caminos no cuentan).
    final floored = <(int, int)>{
      for (final p in pieces)
        if (Pieces.of(p.type) case final d?
            when d.snap == Snap.cell &&
                !d.isPath &&
                d.layer != CellLayer.roof &&
                (p.h - floor).abs() < 0.06)
          (((p.x - ox) / c).floor(), ((p.z - oz) / c).floor()),
    };
    for (final p in pieces) {
      if (!_doors.contains(p.type) || (p.h - floor).abs() > 0.06) continue;
      final fx = (p.x - ox) / c, fz = (p.z - oz) / c;
      if ((fx - fx.round()).abs() < 1e-6) {
        final i = fx.round(), j = fz.floor();
        final before = floored.contains((i - 1, j));
        if (i > 0 && i < w && before == floored.contains((i, j))) continue;
        final low = i <= 0 || i < w && !before;
        final nx = low ? -1.0 : 1.0;
        out.add((
          x: p.x,
          z: p.z,
          nx: nx,
          nz: 0.0,
          cx: ox + (low ? i - 0.5 : i + 0.5) * c,
          cz: oz + (j + 0.5) * c,
        ));
      } else {
        final i = fx.floor(), j = fz.round();
        final before = floored.contains((i, j - 1));
        if (j > 0 && j < d && before == floored.contains((i, j))) continue;
        final low = j <= 0 || j < d && !before;
        final nz = low ? -1.0 : 1.0;
        out.add((
          x: p.x,
          z: p.z,
          nx: 0.0,
          nz: nz,
          cx: ox + (i + 0.5) * c,
          cz: oz + (low ? j - 0.5 : j + 0.5) * c,
        ));
      }
    }
    return out;
  }
}

/// Una puerta del plano: dónde está, hacia dónde da afuera y el centro de
/// la celda de afuera (`construccion.md` §9.2).
typedef PlanDoor = ({
  double x,
  double z,
  double nx,
  double nz,
  double cx,
  double cz,
});

/// Dónde va un plano llevado a pie (`construccion.md` §9.2): delante del
/// viajero, con su borde cercano a [gap] de los pies, encajado a la celda.
/// Dart puro.
abstract final class PlanAnchor {
  /// Del viajero al borde cercano del plano.
  static const gap = 1.5;

  /// La esquina (ox, oz) de un plano de [w] × [d] celdas para el viajero
  /// en (px, pz) mirando hacia (fx, fz) (horizontal, en el marco).
  static (double, double) corner(
      int w, int d, double px, double pz, double fx, double fz) {
    const c = BaseRules.cell;
    final (cx, cz) = center(w, d, px, pz, fx, fz);
    return (
      ((cx / c) - w / 2).round() * c,
      ((cz / c) - d / 2).round() * c,
    );
  }

  /// El centro del plano sin encajar.
  static (double, double) center(
      int w, int d, double px, double pz, double fx, double fz) {
    const c = BaseRules.cell;
    var len = math.sqrt(fx * fx + fz * fz);
    if (len < 1e-6) (fx, fz, len) = (0.0, 1.0, 1.0);
    final ux = fx / len, uz = fz / len;
    // Media huella a lo largo de la mirada.
    final half = (ux.abs() * w + uz.abs() * d) * c / 2;
    final t = gap + half;
    return (px + ux * t, pz + uz * t);
  }
}

/// Un andamio (§9.2): las piezas pendientes de un plano proyectado en una
/// obra. Se guarda con el mundo; cada pendiente se construye sola (y sale
/// de aquí) o se quita el andamio entero.
class Scaffold {
  Scaffold(this.id, this.base, this.name, this.pending,
      {Map<int, int>? masks})
      : masks = masks ?? {};

  /// Los huecos de las pendientes que son paredes editables (§5 v3).
  final Map<int, int> masks;

  final int id, base;
  final String name;

  /// Índice en el plano → pieza (en el marco de la base).
  final Map<int, PlanPiece> pending;

  /// Las piezas de un cambio `proyectado` (`p`: [tipo, x, z, h, giro]).
  static Map<int, PlanPiece> parse(Object? list) {
    final out = <int, PlanPiece>{};
    if (list is! List) return out;
    var k = 0;
    for (final e in list.take(Blueprint.maxPieces)) {
      final i = k++;
      if (e is! List || e.length < 5) continue;
      final t = e[0];
      if (t is! String || Pieces.of(t) == null) continue;
      out[i] = (type: t, x: _d(e[1]), z: _d(e[2]), h: _d(e[3]), yaw: _d(e[4]));
    }
    return out;
  }

  /// Una pieza como lista para los mensajes y el guardado; con huecos,
  /// la máscara de 6.º (`construccion_v3.md` §5).
  static List<Object> row(PlanPiece p, [int mask = 0]) =>
      [p.type, _r(p.x), _r(p.z), _r(p.h), _r(p.yaw), if (mask != 0) mask];

  /// La máscara de huecos de una fila (0 si no tiene o no vale).
  static int maskOf(String type, List e) {
    if (e.length < 6 || e[5] is! num) return 0;
    final m = (e[5] as num).toInt();
    return PieceMasks.valid(type, m) ? m : 0;
  }

  /// Las máscaras de una lista de filas, por índice.
  static Map<int, int> parseMasks(Object? list) {
    final out = <int, int>{};
    if (list is! List) return out;
    var k = 0;
    for (final e in list.take(Blueprint.maxPieces)) {
      final i = k++;
      if (e is! List || e.isEmpty || e[0] is! String) continue;
      final m = maskOf(e[0] as String, e);
      if (m != 0) out[i] = m;
    }
    return out;
  }

  Map<String, Object?> toJson() => {
        'i': id,
        'b': base,
        'nombre': name,
        'p': {
          for (final e in pending.entries)
            '${e.key}': row(e.value, masks[e.key] ?? 0),
        },
      };

  static Scaffold? fromJson(Object? m) {
    if (m is! Map) return null;
    final rows = m['p'];
    if (rows is! Map) return null;
    final pending = <int, PlanPiece>{};
    final masks = <int, int>{};
    for (final e in rows.entries) {
      final i = int.tryParse('${e.key}');
      final one = parse([e.value]);
      if (i != null && one.isNotEmpty) {
        pending[i] = one.values.first;
        final mk = parseMasks([e.value]);
        if (mk.isNotEmpty) masks[i] = mk.values.first;
      }
    }
    if (pending.isEmpty) return null;
    return Scaffold(((m['i'] as num?) ?? 0).toInt(),
        ((m['b'] as num?) ?? 0).toInt(), '${m['nombre'] ?? 'Plano'}', pending,
        masks: masks);
  }
}

/// Los planos del juego (§9.1): fijos, generados por código.
abstract final class Blueprints {
  static final List<Blueprint> all = [
    _hobbit(),
    _cabin(),
    _brickHouse(),
    _tower(),
    _wellPlaza(),
    _stableYard(),
  ];

  static Blueprint? of(String id) {
    for (final b in all) {
      if (b.id == id) return b;
    }
    return null;
  }

  // Giros de las piezas de borde y de los techos (§3): un techo con
  // yaw 0 sube hacia +z; un hastial con yaw π/2 sube hacia +z.
  static const _n = 0.0, _s = math.pi, _e = -math.pi / 2, _w = math.pi / 2;

  /// Casa del Hobbit (5 × 5): frente de adobe con la puerta redonda al
  /// medio; el domo (lomas sobre las paredes y tierra con pasto en el
  /// medio) va encima: adentro todo es piso libre (§9.1).
  static Blueprint _hobbit() {
    final p = _Plan();
    const n = 5;
    p.fill(Pieces.suelo, n, n);
    // Frente (sur): ventana, puerta al medio, ventana.
    for (var i = 0; i < n; i++) {
      p.edgeX(
          switch (i) {
            2 => Pieces.puertaRedonda,
            1 || 3 => Pieces.ventanaRedonda,
            _ => Pieces.paredAdobe,
          },
          i,
          0);
    }
    for (var k = 0; k < n; k++) {
      p.edgeX(Pieces.paredAdobe, k, n);
      p.edgeZ(Pieces.paredAdobe, 0, k);
      p.edgeZ(Pieces.paredAdobe, n, k);
    }
    // El domo: lomas sobre las paredes (capa de techo) que suben hacia
    // adentro, y tierra con pasto en el medio, un nivel más arriba.
    // Las esquinas bajan a los dos lados (corrida 15: el domo terminaba
    // en el corte de un cañón). La esquina baja hacia su −z y su −x.
    for (var i = 1; i < n - 1; i++) {
      p.cell(Pieces.loma, i, 0, yaw: _n);
      p.cell(Pieces.loma, i, n - 1, yaw: _s);
    }
    p.cell(Pieces.lomaEsquina, 0, 0, yaw: _n);
    p.cell(Pieces.lomaEsquina, n - 1, 0, yaw: _w);
    p.cell(Pieces.lomaEsquina, n - 1, n - 1, yaw: _s);
    p.cell(Pieces.lomaEsquina, 0, n - 1, yaw: _e);
    for (var j = 1; j < n - 1; j++) {
      p.cell(Pieces.loma, 0, j, yaw: _e);
      p.cell(Pieces.loma, n - 1, j, yaw: _w);
      // El medio: techo plano con tierra y pasto (v3 §8, sin bloques).
      for (var i = 1; i < n - 1; i++) {
        p.cell(Pieces.techoPasto, i, j, level: 1);
      }
    }
    // Muebles contra los costados: el medio y la entrada quedan libres
    // para el lecho, la fogata y moverse.
    p.free(Pieces.farol, 0.4, 4.6);
    p.free(Pieces.mesaComer, 4.4, 3.4);
    p.free(Pieces.banco, 4.4, 2.5);
    p.free(Pieces.cofre, 0.45, 0.5);
    return p.done('hobbit', 'Casa del Hobbit', n, n);
  }

  /// Cabaña de troncos a dos aguas (4 × 2), con el kit (v3 §8): paredes,
  /// marcos y hastiales de troncos.
  static Blueprint _cabin() {
    final p = _Plan();
    p.fill(Pieces.suelo, 4, 2);
    p.edgeX(Pieces.paredTroncos, 0, 0);
    p.edgeX(Pieces.marcoPuertaTroncos, 1, 0);
    p.edgeX(Pieces.marcoVentanaTroncos, 2, 0);
    p.edgeX(Pieces.paredTroncos, 3, 0);
    p.edgeX(Pieces.marcoVentanaTroncos, 0, 2);
    p.edgeX(Pieces.paredTroncos, 1, 2);
    p.edgeX(Pieces.paredTroncos, 2, 2);
    p.edgeX(Pieces.marcoVentanaTroncos, 3, 2);
    // Los costados son hastiales: suben hacia el caballete (z = 1 celda).
    p.edgeZ(Pieces.hastialTroncos, 0, 0, yaw: _w);
    p.edgeZ(Pieces.hastialTroncos, 0, 1, yaw: _w + math.pi);
    p.edgeZ(Pieces.hastialTroncos, 4, 0, yaw: _w);
    p.edgeZ(Pieces.hastialTroncos, 4, 1, yaw: _w + math.pi);
    // De tablas: la paja de v1 se veía como una plancha verde pálida
    // (corrida 15).
    for (var i = 0; i < 4; i++) {
      p.cell(Pieces.techoTablas, i, 0, yaw: _n);
      p.cell(Pieces.techoTablas, i, 1, yaw: _s);
    }
    p.free(Pieces.mesa, 0.5, 1.5);
    p.free(Pieces.cofre, 3.5, 1.6);
    return p.done('cabana', 'Cabaña de troncos', 4, 2);
  }

  /// Casa de ladrillo de dos pisos con escalera adentro.
  static Blueprint _brickHouse() {
    final p = _Plan();
    // Suelo de ladrillo menos la celda de la escalera (va sobre el
    // terreno, ocupa la capa del suelo).
    for (var i = 0; i < 4; i++) {
      for (var j = 0; j < 2; j++) {
        if (i != 3 || j != 0) p.cell(Pieces.sueloLadrillo, i, j);
      }
    }
    for (var lvl = 0; lvl < 2; lvl++) {
      for (var i = 0; i < 4; i++) {
        final front = lvl == 0 && i == 1
            ? Pieces.marcoPuertaLadrillo
            : (i == 2 ? Pieces.marcoVentanaLadrillo : Pieces.paredLadrillo);
        p.edgeX(front, i, 0, level: lvl);
        p.edgeX(i.isOdd ? Pieces.marcoVentanaLadrillo : Pieces.paredLadrillo,
            i, 2, level: lvl);
      }
      // Arriba, los costados son hastiales que suben al caballete.
      for (var j = 0; j < 2; j++) {
        final side = lvl == 1 ? Pieces.hastialLadrillo : Pieces.paredLadrillo;
        final yaw = lvl == 1 ? _w + j * math.pi : _w;
        p.edgeZ(side, 0, j, level: lvl, yaw: yaw);
        p.edgeZ(side, 4, j, level: lvl, yaw: yaw);
      }
    }
    // Escalera en la esquina (3, 0): sube hacia el este, se entra desde
    // la celda (2, 0) y arriba se sale a la (3, 1).
    p.cell(Pieces.escalera, 3, 0, yaw: _e);
    for (var i = 0; i < 4; i++) {
      for (var j = 0; j < 2; j++) {
        if (i == 3 && j == 0) continue; // el hueco de la escalera
        p.cell(Pieces.suelo, i, j, level: 1);
      }
    }
    // Techo de tejas a dos aguas sobre el piso alto.
    for (var i = 0; i < 4; i++) {
      p.cell(Pieces.techoTejas, i, 0, level: 1, yaw: _n);
      p.cell(Pieces.techoTejas, i, 1, level: 1, yaw: _s);
    }
    p.free(Pieces.mesaComer, 1.5, 1.5);
    p.free(Pieces.cofre, 0.5, 1.6);
    p.free(Pieces.farol, 0.4, 1.6, level: 1);
    return p.done('casa_ladrillo', 'Casa de ladrillo', 4, 2);
  }

  /// Torre de vigía de sillar con escalera de mano y baranda.
  static Blueprint _tower() {
    final p = _Plan();
    p.fill(Pieces.sueloSillar, 2, 2);
    for (var lvl = 0; lvl < 3; lvl++) {
      for (var k = 0; k < 2; k++) {
        final door = lvl == 0 && k == 0;
        p.edgeX(door ? Pieces.arco : Pieces.paredSillar, k, 0, level: lvl);
        p.edgeX(lvl == 2 ? Pieces.marcoVentanaSillar : Pieces.paredSillar, k,
            2, level: lvl);
        p.edgeZ(lvl == 1 ? Pieces.marcoVentanaSillar : Pieces.paredSillar, 0,
            k, level: lvl);
        p.edgeZ(Pieces.paredSillar, 2, k, level: lvl);
      }
      // Escalera de mano en el medio, de frente al norte.
      p.edgeX(Pieces.escaleraMano, 1, 1, level: lvl);
      for (var i = 0; i < 2; i++) {
        for (var j = 0; j < 2; j++) {
          if (i == 1 && j == 1) continue; // el hueco de la escalera
          p.cell(Pieces.sueloSillar, i, j, level: lvl + 1);
        }
      }
    }
    for (var k = 0; k < 2; k++) {
      p.edgeX(Pieces.baranda, k, 0, level: 3);
      p.edgeX(Pieces.baranda, k, 2, level: 3);
      p.edgeZ(Pieces.baranda, 0, k, level: 3);
      p.edgeZ(Pieces.baranda, 2, k, level: 3);
    }
    p.free(Pieces.farol, 0.4, 0.4, level: 3);
    return p.done('torre', 'Torre de vigía', 2, 2);
  }

  /// Plaza del pozo: losas, un pozo de muro bajo, faroles y bancos.
  static Blueprint _wellPlaza() {
    final p = _Plan();
    for (var i = 0; i < 5; i++) {
      for (var j = 0; j < 5; j++) {
        if (i == 2 && j == 2) continue; // el pozo
        p.cell(Pieces.losas, i, j);
      }
    }
    p.edgeX(Pieces.muroBajo, 2, 2);
    p.edgeX(Pieces.muroBajo, 2, 3);
    p.edgeZ(Pieces.muroBajo, 2, 2);
    p.edgeZ(Pieces.muroBajo, 3, 2);
    for (final (i, j) in [(0, 0), (5, 0), (0, 5), (5, 5)]) {
      p.vert(Pieces.columna, i, j);
    }
    for (final (x, z) in [(0.4, 0.4), (4.6, 0.4), (0.4, 4.6), (4.6, 4.6)]) {
      p.free(Pieces.farol, x, z);
    }
    p.free(Pieces.banco, 2.5, 0.8);
    p.free(Pieces.banco, 2.5, 4.2, yaw: math.pi);
    p.free(Pieces.banco, 0.8, 2.5, yaw: math.pi / 2);
    p.free(Pieces.banco, 4.2, 2.5, yaw: -math.pi / 2);
    return p.done('plaza_pozo', 'Plaza del pozo', 5, 5);
  }

  /// Corral con establo: valla de tablas, portón y camino de grava.
  static Blueprint _stableYard() {
    final p = _Plan();
    for (var k = 0; k < 6; k++) {
      if (k != 2 && k != 3) p.edgeX(Pieces.vallaTablas, k, 0);
      p.edgeX(Pieces.vallaTablas, k, 8);
    }
    for (var k = 0; k < 8; k++) {
      p.edgeZ(Pieces.vallaTablas, 0, k);
      p.edgeZ(Pieces.vallaTablas, 6, k);
    }
    for (final (i, j) in [(0, 0), (6, 0), (0, 8), (6, 8), (2, 0), (4, 0)]) {
      p.vert(Pieces.poste, i, j);
    }
    for (var j = 0; j < 2; j++) {
      p.cell(Pieces.caminoGrava, 2, j);
      p.cell(Pieces.caminoGrava, 3, j);
    }
    // El establo (radio 0,9 u) entra entero detrás del camino.
    p.vert(Pieces.establo, 3, 5);
    p.free(Pieces.nido, 0.6, 0.6);
    return p.done('corral_establo', 'Corral con establo', 6, 8);
  }
}

/// Ayuda para armar planos en celdas (i, j) y niveles.
class _Plan {
  final List<PlanPiece> pieces = [];
  static const c = BaseRules.cell, l = BuildGrid.level;

  void _add(String t, double x, double z, int level, double yaw) =>
      pieces.add((type: t, x: x, z: z, h: level * l, yaw: _wrap(yaw)));

  /// Pieza de celda.
  void cell(String t, int i, int j, {int level = 0, double yaw = 0}) =>
      _add(t, (i + 0.5) * c, (j + 0.5) * c, level, yaw);

  /// Todas las celdas de w × d.
  void fill(String t, int w, int d, {int level = 0}) {
    for (var i = 0; i < w; i++) {
      for (var j = 0; j < d; j++) {
        cell(t, i, j, level: level);
      }
    }
  }

  /// Lado horizontal (corre en x) en z = j·c.
  void edgeX(String t, int i, int j, {int level = 0, double yaw = 0}) =>
      _add(t, (i + 0.5) * c, j * c, level, yaw);

  /// Lado vertical (corre en z) en x = i·c.
  void edgeZ(String t, int i, int j,
          {int level = 0, double yaw = math.pi / 2}) =>
      _add(t, i * c, (j + 0.5) * c, level, yaw);

  /// Esquina (postes, columnas, establo).
  void vert(String t, int i, int j, {int level = 0}) =>
      _add(t, i * c, j * c, level, 0);

  /// Mueble en (x, z) medidos en celdas.
  void free(String t, double x, double z, {int level = 0, double yaw = 0}) =>
      _add(t, x * c, z * c, level, yaw);

  Blueprint done(String id, String name, int w, int d) =>
      Blueprint(id, name, w, d, List.unmodifiable(pieces));
}

double _wrap(double a) {
  const tau = 2 * math.pi;
  var r = a % tau;
  if (r < 0) r += tau;
  if ((r - tau).abs() < 1e-9) r = 0;
  return r;
}

double _r(double v) => (v * 10000).roundToDouble() / 10000;
double _d(Object? v) => (v as num?)?.toDouble() ?? 0;
