import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

import '../../inventory/domain/inventory.dart';
import '../../storage/domain/chest_rules.dart';
import '../../storage/domain/chest_stacks.dart';
import '../../storage/domain/storage_category.dart';
import 'base_grid.dart';
import 'blueprints.dart';
import 'build_grid.dart';
import 'build_support.dart';
import 'piece_map.dart';
import 'pieces.dart';
import '../../raft/domain/raft_rules.dart';
import 'pillar_depth.dart';
import 'plants.dart';
import 'wall_holes.dart';

/// Una base (`construccion.md` §3).
class BuildBase {
  BuildBase(this.id, Vector3 center, Vector3 up, this.name,
      {this.campfire, this.carrier, Vector3? east})
      : frame = east == null
            ? BaseFrame(center, up)
            : BaseFrame.axes(center, up, east) {
    frame.afloat = RaftRules.isRaft(carrier);
  }

  final int id;
  final String name;
  final BaseFrame frame;

  /// La fogata que la fundó (puede ya no estar).
  final int? campfire;

  /// El titán que la lleva (la especie, `colosales.md` §11.3), o null si
  /// está quieta en el mundo. Su marco lo mueve quien conoce la pose.
  final String? carrier;

  Vector3 get center => frame.center;
  Vector3 get up => frame.up;
}

/// Una pieza construida, en la grilla de su base.
class PieceRecord {
  PieceRecord({
    required this.id,
    required this.base,
    required this.type,
    required this.x,
    required this.z,
    required this.h,
    required this.yaw,
    required this.author,
    required this.born,
    this.free = false,
    this.tilt,
    this.mask = 0,
  });

  final int id, base;

  /// Huecos y vidrios de una pared editable (`construccion_v3.md` §5,
  /// `WallHoles`); 0: sin huecos.
  final int mask;

  /// La misma pieza con otra máscara de huecos.
  PieceRecord withMask(int m) => PieceRecord(
        id: id,
        base: base,
        type: type,
        x: x,
        z: z,
        h: h,
        yaw: yaw,
        author: author,
        born: born,
        free: free,
        tilt: tilt,
        mask: m,
      );
  final String type;

  /// Punto en el plano de la base, alto sobre su centro y giro.
  final double x, z, h, yaw;
  final String author;

  /// Hora del mundo en que se colocó.
  final double born;

  /// Puesta sin grilla (`construccion.md` §3): no ocupa lugar.
  final bool free;

  /// Inclinación de un camino: (nx, nz) de la normal del terreno en el
  /// marco de la base (§6). null: derecha con la base.
  final (double, double)? tilt;

  PieceDef get def => Pieces.of(type)!;

  /// El nivel de la grilla 3D en que está (§3).
  int get level => BuildGrid.groundLevel(h + 0.06);

  /// El lugar de la grilla que ocupa (null: libres, establo, corral).
  late final String? slot =
      BuildGrid.slotOfPlaced(def, x, z, yaw, h, free: free);

  Map<String, Object?> toJson() => {
        'i': id,
        'b': base,
        'o': type,
        'x': x,
        'z': z,
        'h': h,
        'g': yaw,
        'j': author,
        't': born,
        if (free) 'l': true,
        if (tilt case final t?) 'n': [t.$1, t.$2],
        if (mask != 0) 'm': mask,
      };

  static PieceRecord? fromJson(Object? m) {
    if (m is! Map) return null;
    final type = m['o'];
    if (type is! String || Pieces.of(type) == null) return null;
    return PieceRecord(
      id: _int(m['i']),
      base: _int(m['b']),
      type: type,
      x: _d(m['x']),
      z: _d(m['z']),
      h: _d(m['h']),
      yaw: _d(m['g']),
      author: (m['j'] as String?) ?? '',
      born: _d(m['t']),
      free: m['l'] == true,
      tilt: _tilt(m['n']),
      mask: _int(m['m'] ?? 0),
    );
  }
}

(double, double)? _tilt(Object? v) =>
    v is List && v.length == 2 ? (_d(v[0]), _d(v[1])) : null;

/// Una acción que se puede deshacer (§6): colocar o desarmar.
class UndoEntry {
  UndoEntry(this.id, this.placed, this.piece);

  final int id;

  /// true: se colocó [piece] (deshacer la desarma); false: se desarmó
  /// (deshacer la vuelve a poner).
  final bool placed;
  final PieceRecord piece;

  Map<String, Object?> toJson() =>
      {'e': id, 'c': placed, 'p': piece.toJson()};

  static UndoEntry? fromJson(Object? m) {
    if (m is! Map) return null;
    final p = PieceRecord.fromJson(m['p']);
    if (p == null) return null;
    return UndoEntry(_int(m['e']), m['c'] == true, p);
  }
}

/// Cómo se paga algo: del inventario y de los cofres de la base.
typedef PayPlan = ({Map<String, int> inv, Map<int, Map<String, int>> chests});

/// Lo que un cambio hace en mi inventario.
class BuildEffect {
  final Map<String, int> gained = {}, spent = {};
  bool get isEmpty => gained.isEmpty && spent.isEmpty;
}

/// Todo lo construido de un mundo (`construccion.md` §12). Como
/// `WorldChanges` de la fase 3: todas las PCs tienen una copia, **solo el
/// anfitrión** decide (`BuildAuthority`) y todos aplican los cambios con
/// [apply] en el orden en que llegan. Dart puro.
class BuildState {
  final Map<int, BuildBase> bases = {};
  final PieceMap pieces = PieceMap();
  final Map<int, Inventory> chests = {};

  /// Nivel y tipo de cada cofre (`inventario.md` §6). Uno sin meta es
  /// nivel 1, Auto.
  final Map<int, ChestMeta> chestMeta = {};
  final Map<int, PotState> pots = {};

  /// Las puertas abiertas (`construccion.md` §7.3); las demás, cerradas.
  late final Set<int> openDoors = DoorSet((id) {
    final p = pieces[id];
    if (p != null) _doorsRev = _doorRev[p.base] = ChangeStamp.next();
  });
  final Map<int, int> _doorRev = {};
  int _doorsRev = 0;

  /// Andamios de planos proyectados (`construccion.md` §9.2).
  final Map<int, Scaffold> scaffolds = {};

  /// Las últimas acciones de la sala, de la más vieja a la más nueva.
  final List<UndoEntry> undo = [];

  int nextId = 1;
  int seq = 0;

  /// Sube con cada cambio, también lo que entra o sale de un cofre (los
  /// paneles se rearman entonces). Lo construido mira [layoutRev].
  int revision = 0;

  int _basesRev = 0;

  /// La marca del último cambio en lo construido: obras, piezas y puertas.
  /// Un cofre que recibe algo no la mueve (`rendimiento.md` §10.12).
  int get layoutRev =>
      math.max(_basesRev, math.max(pieces.revision, _doorsRev));

  /// La marca de lo que choca en [base]: sus piezas y sus puertas.
  int solidRevOf(int base) =>
      math.max(pieces.revOf(base), _doorRev[base] ?? 0);

  /// Los cofres al lado de cada estación, con la marca de las piezas de su
  /// obra (los arma `PostRules.chestsFor`).
  final Map<int, (int, List<int>)> nearChests = {};

  static const undoKeep = 20;
  static const chestSlots = 24;

  static const names = [
    'Hogar del Viento',
    'Claro Dorado',
    'Nido de Musgo',
    'Loma Azul',
    'Rincón del Farol',
    'Vado de Juncos',
    'Cerro del Alba',
    'Huerto Viejo',
    'Puente de Piedra',
    'Pozo Claro',
    'Colina Tibia',
    'Rama Alta',
    'Prado Hondo',
    'Arco del Río',
    'Piedra Lunar',
    'Brezo Rojo',
    'Fuente Mansa',
    'Sendero Gris',
    'Molino Quieto',
    'Cumbre Suave',
    'Orilla Clara',
    'Roble Viejo',
    'Valle Sereno',
    'Faro del Norte',
  ];

  // ── Preguntas ──────────────────────────────────────────────────────

  Iterable<PieceRecord> piecesOf(int base) => pieces.of(base);

  /// Las piezas de [base] que caen en la caja de (x0, z0) a (x1, z1) vista
  /// desde arriba, todos los niveles (la caja arrastrada,
  /// `construccion_v3.md` §7).
  Set<int> piecesInBox(int base, double x0, double z0, double x1, double z1,
      {double pad = 0.05}) {
    final ax = math.min(x0, x1) - pad, bx = math.max(x0, x1) + pad;
    final az = math.min(z0, z1) - pad, bz = math.max(z0, z1) + pad;
    return {
      for (final p in piecesOf(base))
        if (p.x >= ax && p.x <= bx && p.z >= az && p.z <= bz) p.id,
    };
  }

  int countOf(int base) => pieces.countOf(base);

  /// ¿Es una obra grande (la fundó el mundo) y no una base de alguien?
  bool isWork(int base) =>
      piecesOf(base).any((p) => p.type == Pieces.corazonTorre);

  /// Hasta dónde llega [base] desde su centro (u): su pieza más lejana
  /// (0 sin piezas). Se guarda hasta que cambien sus piezas.
  double extentOf(int base) {
    final rev = pieces.revOf(base);
    final c = _extent[base];
    if (c != null && c.$1 == rev) return c.$2;
    final e = piecesOf(base).fold<double>(
        0, (m, p) => math.max(m, math.sqrt(p.x * p.x + p.z * p.z + p.h * p.h)));
    _extent[base] = (rev, e);
    return e;
  }

  final Map<int, (int, double)> _extent = {};

  /// Lo que abarca [base] (u desde su centro): sus piezas y
  /// [BaseRules.reach] alrededor (`construccion_v3.md` §6). Para lo que
  /// mira de lejos (veletas, rayos del martillo, zonas protegidas).
  double radiusOf(int base) => extentOf(base) + BaseRules.reach;

  /// La obra que tiene una pieza a menos de [BaseRules.reach] + [extra] de
  /// [p] (la de la pieza más cercana si hay dos), o null (§6: sin zonas).
  /// Una obra sin piezas (la de un lomo recién fundada) cuenta su centro.
  /// [where] deja afuera las que no cumplan.
  BuildBase? baseAt(Vector3 p,
      {double extra = 0, bool Function(BuildBase b)? where}) {
    final r = BaseRules.reach + extra;
    BuildBase? best;
    var bestD = r * r;
    for (final b in bases.values) {
      if (b.center.distanceTo(p) > extentOf(b.id) + r) continue;
      if (where != null && !where(b)) continue;
      final l = p - b.center;
      final x = l.dot(b.frame.east), z = l.dot(b.frame.north);
      final h = l.dot(b.frame.up);
      var any = false;
      for (final q in piecesOf(b.id)) {
        any = true;
        final dx = q.x - x, dz = q.z - z, dh = q.h - h;
        final d = dx * dx + dz * dz + dh * dh;
        if (d <= bestD) {
          bestD = d;
          best = b;
        }
      }
      if (!any) {
        final d = x * x + z * z + h * h;
        if (d <= bestD) {
          bestD = d;
          best = b;
        }
      }
    }
    return best;
  }

  /// Dentro de una base (para la fase 6: de noche no entran criaturas que
  /// atacan).
  bool inside(Vector3 p) => baseAt(p) != null;

  bool hasUse(int base, PieceUse use) =>
      pieces.withUse(base, use).isNotEmpty;

  /// Los cofres de [base], del más viejo al más nuevo.
  List<(int, Inventory)> chestsOf(int base) => [
        for (final p in pieces.withUse(base, PieceUse.chest))
          if (chests[p.id] case final c?) (p.id, c),
      ];

  /// El nivel y el tipo del cofre [id].
  ChestMeta metaOf(int id) => chestMeta[id] ??= ChestMeta();

  /// Los cofres de [base] para apilar (`inventario.md` §7).
  List<PlacedChest> placedChestsOf(int base) => [
        for (final p in pieces.withUse(base, PieceUse.chest))
          (id: p.id, x: p.x, z: p.z, h: p.h, yaw: p.yaw),
      ];

  /// Dónde queda un cofre puesto en (x, z) de [base]: sobre la columna
  /// que tiene a mano, o null si va en el suelo (`inventario.md` §7).
  StackSnap? chestStackAt(int base, double x, double z) {
    final def = Pieces.of(Pieces.cofre)!;
    return ChestStacks.snap(placedChestsOf(base), x, z,
        radius: def.radius, height: def.height);
  }

  /// Si el cofre [id] tiene otro encima (no se desarma).
  bool chestHasAbove(int id) {
    final p = pieces[id];
    if (p == null || p.def.use != PieceUse.chest) return false;
    return ChestStacks.hasAbove(id, placedChestsOf(p.base),
        radius: p.def.radius);
  }

  /// Por qué no se puede poner [type] en (x, z, yaw) de [base] (null: se
  /// puede). Lo del terreno (agua, pendiente) lo mira quien construye.
  /// Reglas de otros sistemas sobre la base (la granja: no se pone un
  /// suelo sobre la huerta ni se desarma un corral con animales,
  /// `construccion.md` §16). No se guardan: las engancha quien las tiene.
  String? Function(int base, PieceDef def, double x, double z)? placeGuard;
  String? Function(PieceRecord piece)? get dismantleGuard => _whyKeep;
  set dismantleGuard(String? Function(PieceRecord piece)? f) => _keep = f;
  String? Function(PieceRecord piece)? _keep;
  String? _whyKeep(PieceRecord p) => p.type == Pieces.corazonTorre
      ? 'El corazón de la torre no se mueve'
      : _keep?.call(p);

  /// Quien firma las piezas de las obras grandes (`obras_grandes.md`).
  static const worksAuthor = 'obra';

  /// El terreno de cada obra, en su marco (`construccion_v3.md` §4). Sin
  /// él (pruebas viejas, obras sin terreno) no se mira el apoyo.
  SupportGround Function(int base)? supportGround;

  final Map<int, (int, BuildSupport)> _support = {};

  /// El apoyo de las piezas de [base], recalculado solo si algo cambió.
  BuildSupport? supportOf(int base) {
    final g = supportGround?.call(base);
    if (g == null) return null;
    final c = _support[base];
    final rev = pieces.revOf(base);
    if (c != null && c.$1 == rev) return c.$2;
    if (c == null) {
      final s = BuildSupport(piecesOf(base), g);
      _support[base] = (rev, s);
      return s;
    }
    // Al día con lo que cambió, sin recalcular todo (§4).
    final s = c.$2;
    final now = {for (final p in piecesOf(base)) p.id: p};
    for (final id in s.ids.toList()) {
      if (!now.containsKey(id)) s.remove(id);
    }
    for (final p in now.values) {
      s.add(p);
    }
    _support[base] = (rev, s);
    return s;
  }

  /// Por qué [type] no tiene apoyo en (x, z, h) de [base], o null
  /// (`construccion_v3.md` §4). Sin [base] (funda una obra nueva), basta
  /// con el terreno de [ground].
  String? supportProblem(int? base, String type, double x, double z,
      double yaw, double h,
      {bool free = false, SupportGround? ground, int mask = 0}) {
    final rec = PieceRecord(id: -1, base: base ?? -1, type: type, x: x, z: z,
        h: h, yaw: yaw, author: '', born: 0, free: free, mask: mask);
    final v = supportValue(base, rec, ground: ground);
    return v == null || v > BuildSupport.eps ? null : noSupport;
  }

  /// El apoyo que tendría [rec] en [base] (null: no se mira el apoyo).
  double? supportValue(int? base, PieceRecord rec, {SupportGround? ground}) {
    final s = base != null
        ? supportOf(base)
        : (ground == null ? null : BuildSupport(const [], ground));
    return s?.candidate(rec);
  }

  /// Al borde del voladizo (§3: el fantasma va ámbar): tiene apoyo, no
  /// está sobre nada firme y una celda más de costado ya no lo tendría.
  static bool weakSupport(String type, double support) {
    final d = Pieces.of(type);
    if (d == null || support <= BuildSupport.eps || support >= 0.9) {
      return false;
    }
    return support - 1 / BuildSupport.cantilever(d) <= BuildSupport.eps;
  }

  static const noSupport = 'Sin apoyo: pon un pilar o una pared debajo';

  /// Por qué no se puede quitar [id]: sostiene piezas que se caerían.
  String? removalProblem(int id) {
    final p = pieces[id];
    if (p == null) return null;
    if (RaftRules.isRaft(bases[p.base]?.carrier)) {
      final why = RaftRules.removeProblem(piecesOf(p.base), p);
      if (why != null) return why;
    }
    final n = supportOf(p.base)?.orphansWithout(id).length ?? 0;
    if (n == 0) return null;
    return n == 1 ? 'Sostiene 1 pieza' : 'Sostiene $n piezas';
  }

  /// Dónde se puede construir en una obra que viaja (`colosales.md`
  /// §11.3): la plaza del titán [carrier], fuera del pueblo y de la
  /// piedra; (x, z) en el marco de la obra. Lo engancha quien conoce los
  /// titanes, una vez (vale para todos los estados).
  static String? Function(String carrier, double x, double z)? carrierGuard;

  String? placementProblem(int base, String type, double x, double z,
      double yaw, {double h = 0, bool free = false, int? replacing}) {
    final b = bases[base];
    final def = Pieces.of(type);
    if (b == null || def == null) return 'No hay base aquí';
    if (countOf(base) >= BaseRules.maxPieces) return 'La base está llena';
    if (math.sqrt(x * x + z * z) > BaseRules.maxSpan) {
      return '${b.name} no llega tan lejos';
    }
    if (RaftRules.isRaft(b.carrier)) {
      final why = RaftRules.placeProblem(piecesOf(base), def, x, z);
      if (why != null) return why;
    } else if (def.category == PieceCategory.raft) {
      return RaftRules.needsWater;
    } else if (b.carrier case final c?) {
      final why = carrierGuard?.call(c, x, z);
      if (why != null) return why;
    }
    // Sin grilla (§3): solo no dos iguales en el mismo punto.
    if (free) {
      for (final p in piecesOf(base)) {
        if (p.type != type) continue;
        final dx = p.x - x, dz = p.z - z, dh = p.h - h;
        if (dx * dx + dz * dz + dh * dh < 0.03 * 0.03) {
          return 'Ya hay una igual aquí';
        }
      }
      return placeGuard?.call(base, def, x, z);
    }
    final slot = BuildGrid.slotOf(def, x, z, yaw, BuildGrid.groundLevel(h + 0.06));
    // La escalera y el bloque van sobre un suelo (otras capas de la celda),
    // pero no juntos (§7.1, §7.4): la clave del bloque de su celda, y al
    // revés.
    final cross = slot == null ? null : _crossSlot(def, slot);
    final r = _footprint(def);
    for (final p in piecesOf(base)) {
      if (p.id == replacing) continue;
      if (slot != null) {
        if (p.slot == slot) return 'Ya hay algo aquí';
        if (cross != null && p.slot == cross && _solidCell(p.def) != null) {
          return 'Ya hay algo aquí';
        }
        continue;
      }
      // Muebles, establo y corral: chocan entre ellos en su nivel.
      if (p.free || (p.h - h).abs() > 0.3) continue;
      if (p.def.snap != Snap.free && p.slot != null) continue;
      if (p.def.snap != Snap.free && p.def.snap != Snap.vertex) continue;
      // Un cofre sobre otro se apila (`inventario.md` §7).
      if (def.use == PieceUse.chest &&
          p.def.use == PieceUse.chest &&
          chestStackAt(base, x, z) != null) {
        continue;
      }
      final dx = p.x - x, dz = p.z - z;
      if (math.sqrt(dx * dx + dz * dz) <
          r + _footprint(p.def) + BaseRules.freeGap) {
        return 'Muy cerca: ${p.def.name.toLowerCase()}';
      }
    }
    return placeGuard?.call(base, def, x, z);
  }

  /// Ocupado → arriba (`construccion.md` §3): si el lugar de [place] ya
  /// tiene una pieza, una de borde o un bloque prueba hasta dos niveles más
  /// arriba (mirar una pared con otra la apila). Un bloque sobre un suelo
  /// no sube: va en su capa (§7.4).
  Placement freeAbove(int base, PieceDef def, Placement place) {
    var p = place;
    for (var k = 0; k < 2; k++) {
      final slot = p.slot;
      if (slot == null) break;
      // A mano, la viga que mira una pared sigue yendo encima de ella,
      // aunque su lugar sea otro.
      final wall = BuildGrid.isBeam(def)
          ? slot.substring(0, slot.length - 2)
          : null;
      if (!piecesOf(base).any((q) => q.slot == slot || q.slot == wall)) break;
      if (def.snap == Snap.edge ||
          def.walk == WalkShape.block ||
          def.walk == WalkShape.halfBlock) {
        p = BuildGrid.up(def, p);
      } else {
        break;
      }
    }
    return p;
  }

  /// Si [d] llena su celda: bloque o medio bloque (false) o escalera (true).
  static bool? _solidCell(PieceDef d) => switch (d.walk) {
        WalkShape.block || WalkShape.halfBlock => false,
        WalkShape.stair => true,
        _ => null,
      };

  /// La clave de la otra capa que choca con [def] en su celda: la de la
  /// escalera para un bloque y la de los bloques para una escalera.
  static String? _crossSlot(PieceDef def, String slot) {
    final kind = _solidCell(def);
    if (kind == null) return null;
    final parts = slot.split(':');
    if (parts.length != 5 || parts[0] != 'c') return null;
    parts[3] = '${(kind ? CellLayer.block : CellLayer.stair).index}';
    return parts.join(':');
  }

  /// Las piezas de un plano que chocan al proyectarlo en [base] (§9.2):
  /// con lo construido, con las pendientes de otros andamios o con las
  /// reglas de poner una pieza. Índice en [ps] y por qué.
  List<({int index, String why})> planClashes(int base, List<PlanPiece> ps) {
    final b = bases[base];
    if (b == null) return [(index: 0, why: 'No hay base aquí')];
    if (countOf(base) + ps.length > BaseRules.maxPieces) {
      return [(index: 0, why: 'La base está llena')];
    }
    final built = <String, PieceRecord>{
      for (final p in piecesOf(base))
        if (p.slot != null) p.slot!: p,
    };
    final others = <String>{
      for (final sc in scaffolds.values)
        if (sc.base == base)
          for (final q in sc.pending.values)
            ?BuildGrid.slotOfPlaced(Pieces.of(q.type)!, q.x, q.z, q.yaw, q.h),
    };
    const radius = BaseRules.maxSpan;
    final out = <({int index, String why})>[];
    for (var i = 0; i < ps.length; i++) {
      final p = ps[i];
      final def = Pieces.of(p.type);
      if (def == null) {
        out.add((index: i, why: 'Pieza desconocida'));
        continue;
      }
      final slot = BuildGrid.slotOfPlaced(def, p.x, p.z, p.yaw, p.h);
      String? why;
      if (slot == null) {
        why = placementProblem(base, p.type, p.x, p.z, p.yaw, h: p.h);
      } else if (built[slot] case final hit?) {
        why = 'Choca con ${hit.def.name.toLowerCase()}';
      } else if (built[_crossSlot(def, slot)] case final hit?
          when _solidCell(hit.def) != null) {
        why = 'Choca con ${hit.def.name.toLowerCase()}';
      } else if (others.contains(slot)) {
        why = 'Choca con otro andamio';
      } else if (math.sqrt(p.x * p.x + p.z * p.z) > radius) {
        why = 'No entra en ${b.name}';
      } else {
        why = placeGuard?.call(base, def, p.x, p.z);
      }
      if (why != null) out.add((index: i, why: why));
    }
    return out;
  }

  /// Por qué no se puede fundar una base nueva en [at] (§4), o null.
  /// Sin zonas (`construccion_v3.md` §6): solo el tope de memoria.
  String? foundProblem(Vector3 at) {
    if (bases.length >= BaseRules.maxBases) {
      return 'Ya hay ${BaseRules.maxBases} obras en este mundo';
    }
    return null;
  }

  static double _footprint(PieceDef d) =>
      d.snap == Snap.free || d.snap == Snap.vertex ? d.radius : 0;

  /// El tope de la lista de deshacer que todavía vale y cuántas entradas
  /// (las que ya no valen, más esa) salen al deshacerla.
  ({UndoEntry entry, int pop})? undoTarget() {
    for (var i = undo.length - 1; i >= 0; i--) {
      final e = undo[i];
      if (_undoValid(e)) return (entry: e, pop: undo.length - i);
    }
    return null;
  }

  bool _undoValid(UndoEntry e) {
    final p = e.piece;
    if (e.placed) {
      final live = pieces[p.id];
      if (live == null) return false;
      if (dismantleGuard?.call(live) != null) return false;
      return chests[p.id]?.isEmpty ?? true;
    }
    if (!bases.containsKey(p.base)) return false;
    return placementProblem(p.base, p.type, p.x, p.z, p.yaw,
            h: p.h, free: p.free) ==
        null;
  }

  // ── Pagar ──────────────────────────────────────────────────────────

  /// Cómo pagar [cost]: primero del inventario, lo que falte de los
  /// [chests] (en orden). null si no alcanza.
  static PayPlan? planPayment(Map<String, int> cost, Inventory inv,
      Iterable<(int, Inventory)> chests) {
    final fromInv = <String, int>{};
    final fromChests = <int, Map<String, int>>{};
    for (final e in cost.entries) {
      var left = e.value;
      final mine = math.min(left, inv.count(e.key));
      if (mine > 0) fromInv[e.key] = mine;
      left -= mine;
      for (final (id, c) in chests) {
        if (left <= 0) break;
        final take = math.min(left, c.count(e.key));
        if (take <= 0) continue;
        (fromChests[id] ??= {})[e.key] = take;
        left -= take;
      }
      if (left > 0) return null;
    }
    return (inv: fromInv, chests: fromChests);
  }

  /// Cuánto hay de [item] en el inventario y los cofres de [base].
  int available(String item, Inventory inv, int? base) {
    var n = inv.count(item);
    if (base != null) {
      for (final (_, c) in chestsOf(base)) {
        n += c.count(item);
      }
    }
    return n;
  }

  /// Lo que falta de [cost] con el inventario y los cofres de [base]
  /// (§9.2): ítem → cuántos. Vacío si alcanza.
  Map<String, int> missing(Map<String, int> cost, Inventory inv, int? base) {
    final out = <String, int>{};
    for (final e in cost.entries) {
      final have = available(e.key, inv, base);
      if (have < e.value) out[e.key] = e.value - have;
    }
    return out;
  }

  // ── Aplicar ────────────────────────────────────────────────────────

  /// Aplica un cambio del anfitrión. Devuelve lo que gana o gasta [me].
  BuildEffect apply(Map<String, Object?> c, {String? me}) {
    final s = (c['s'] as num?)?.toInt();
    if (s != null) seq = math.max(seq, s);
    final fx = BuildEffect();
    final mine = c['j'] == me && me != null;
    void gain(Object? m) {
      if (!mine || m is! Map) return;
      for (final e in m.entries) {
        final n = _int(e.value);
        if (n > 0) fx.gained[e.key as String] = (fx.gained[e.key] ?? 0) + n;
      }
    }

    void spend(Object? m) {
      if (!mine || m is! Map) return;
      for (final e in m.entries) {
        final n = _int(e.value);
        if (n > 0) fx.spent[e.key as String] = (fx.spent[e.key] ?? 0) + n;
      }
    }

    final now = _d(c['t']);
    switch (c['k']) {
      case 'fundada':
        final id = _int(c['b']);
        bases[id] = BuildBase(id, _v(c['c']), _v(c['u']),
            (c['nombre'] as String?) ?? names[id % names.length],
            campfire: (c['f'] as num?)?.toInt(),
            carrier: c['lomo'] as String?,
            east: c['e'] == null ? null : _v(c['e']));
        _basesRev = ChangeStamp.next();
        _bump(id);
        gain(c['o']);
      case 'construida':
        final p = PieceRecord(
          id: _int(c['i']),
          base: _int(c['b']),
          type: c['o'] as String,
          x: _d(c['x']),
          z: _d(c['z']),
          h: _d(c['h']),
          yaw: _d(c['g']),
          author: (c['j'] as String?) ?? '',
          born: now,
          free: c['l'] == true,
          tilt: _tilt(c['n']),
          mask: PieceMasks.valid(c['o'] as String, _int(c['m'] ?? 0))
              ? _int(c['m'] ?? 0)
              : 0,
        );
        pieces[p.id] = p;
        _bump(p.id);
        if (p.def.use == PieceUse.chest) {
          chests[p.id] = Inventory(size: chestSlots);
        }
        if (p.def.use == PieceUse.pot) pots[p.id] = PotState();
        _takeFromChests(c['cofres']);
        spend(c['inv']);
        // Lo que sube solo en una obra grande no lo deshace nadie.
        if (c['j'] != worksAuthor) {
          _log(c, () => UndoEntry(_int(c['e']), true, p));
        }
        // Una pendiente de un andamio que se construyó sale de él.
        final a = c['a'];
        if (a is List && a.length == 2) {
          final sc = scaffolds[_int(a[0])];
          sc?.pending.remove(_int(a[1]));
          if (sc != null && sc.pending.isEmpty) scaffolds.remove(sc.id);
        }
      case 'proyectado':
        final id = _int(c['i']);
        final pending = Scaffold.parse(c['p']);
        if (bases.containsKey(_int(c['b'])) && pending.isNotEmpty) {
          scaffolds[id] = Scaffold(id, _int(c['b']),
              (c['nombre'] as String?) ?? 'Plano', pending,
              masks: Scaffold.parseMasks(c['p']));
        }
        _bump(id);
      case 'andamio':
        scaffolds.remove(_int(c['i']));
      case 'pendiente_quitada':
        // Una sola pendiente fuera (clic derecho, §9.2).
        final sc = scaffolds[_int(c['i'])];
        sc?.pending.remove(_int(c['x']));
        if (sc != null && sc.pending.isEmpty) scaffolds.remove(sc.id);
      case 'desarmada':
        final p = pieces.remove(_int(c['i']));
        chests.remove(_int(c['i']));
        chestMeta.remove(_int(c['i']));
        pots.remove(_int(c['i']));
        openDoors.remove(_int(c['i']));
        gain(c['o']);
        if (p != null) _log(c, () => UndoEntry(_int(c['e']), false, p));
      case 'borrada':
        final id = _int(c['b']);
        bases.remove(id);
        _basesRev = ChangeStamp.next();
        scaffolds.removeWhere((_, sc) => sc.base == id);
        final gone = [for (final p in piecesOf(id)) p.id];
        for (final g in gone) {
          pieces.remove(g);
          chests.remove(g);
          chestMeta.remove(g);
          pots.remove(g);
          openDoors.remove(g);
        }
      case 'cofre':
        final chest = chests[_int(c['c'])];
        final item = c['o'] as String? ?? '';
        final n = _int(c['n']);
        if (chest != null && n > 0) {
          chest.add(item, n);
          spend({item: n});
        } else if (chest != null && n < 0) {
          chest.remove(item, -n);
          gain({item: -n});
        }
      // Inventario y cofres (`inventario.md` §8).
      case 'cofre_nivel':
        final id = _int(c['c']);
        final chest = chests[id];
        final n = _int(c['n']);
        if (chest != null && n > metaOf(id).level) {
          chests[id] = ChestRules.resize(chest, ChestRules.slotsAt(n));
          metaOf(id).level = n;
          _takeFromChests(c['cofres']);
          spend(c['inv']);
        }
      case 'cofre_tipo':
        if (chests.containsKey(_int(c['c']))) {
          metaOf(_int(c['c'])).tag =
              StorageCategory.byName(c['tipo'] as String?);
        }
      case 'cofre_orden':
        final chest = chests[_int(c['c'])];
        if (chest != null) {
          StorageQuery.sort(chest, StorageSort.byName(c['o'] as String?));
        }
      case 'deposito':
        final moves = c['d'];
        if (moves is Map) {
          for (final e in moves.entries) {
            final id = int.tryParse('${e.key}') ?? -1;
            final chest = chests[id];
            final items = e.value;
            if (chest == null || items is! Map) continue;
            for (final i in items.entries) {
              chest.add(i.key as String, _int(i.value));
              spend({i.key: _int(i.value)});
            }
            // Cada cofre tocado se ordena solo (§5).
            StorageQuery.sort(chest, StorageSort.type);
          }
        }
      case 'plantada':
        final pot = pots[_int(c['m'])];
        final plant = Plants.of(c['p'] as String? ?? '');
        if (pot != null && plant != null) {
          pot.plantNow(plant.id, now);
          spend({plant.seed: 1});
        }
      case 'regada':
        for (final m in (c['m'] as List?) ?? const []) {
          pots[_int(m)]?.water(now);
        }
      case 'cosechada':
        pots[_int(c['m'])]?.clear();
        gain(c['o']);
      case 'huecos':
        // Paredes editables (`construccion_v3.md` §5).
        final id = _int(c['p']);
        final p = pieces[id];
        if (p != null && WallHoles.canHole(p.type)) {
          pieces[id] = p.withMask(_int(c['m']));
          spend(c['inv']);
          _takeFromChests(c['cofres']);
        }
      case 'puerta':
        final id = _int(c['p']);
        if (pieces[id]?.def.use == PieceUse.door) {
          c['a'] == true ? openDoors.add(id) : openDoors.remove(id);
        }
      case 'ayuda':
        final chest = chests[_int(c['c'])];
        final items = c['o'];
        if (chest != null && items is Map) {
          for (final e in items.entries) {
            chest.add(e.key as String, _int(e.value));
          }
        }
        for (final m in (c['m'] as List?) ?? const []) {
          pots[_int(m)]?.water(now);
        }
    }
    revision++;
    return fx;
  }

  void _takeFromChests(Object? m) {
    if (m is! Map) return;
    for (final e in m.entries) {
      final chest = chests[int.tryParse('${e.key}') ?? -1];
      final items = e.value;
      if (chest == null || items is! Map) continue;
      for (final i in items.entries) {
        chest.remove(i.key as String, _int(i.value));
      }
    }
  }

  /// Anota en la lista de deshacer; si el cambio es un deshacer (`u`),
  /// saca las entradas que dice `pop`.
  void _log(Map<String, Object?> c, UndoEntry Function() entry) {
    if (c['u'] == true) {
      final n = math.min(_int(c['pop']), undo.length);
      undo.removeRange(undo.length - n, undo.length);
      return;
    }
    undo.add(entry());
    _bump(_int(c['e']));
    while (undo.length > undoKeep) {
      undo.removeAt(0);
    }
  }

  void _bump(int id) {
    if (id >= nextId) nextId = id + 1;
  }

  // ── Guardado ───────────────────────────────────────────────────────

  /// Versión del formato: 2 desde la escala ×1,75 (`construccion.md`
  /// §3.1, §10); 3 sin bloques (`construccion_v3.md` §9: los de antes se
  /// devuelven en un cofre al cargar, [_returnBlocks]).
  static const formatVersion = 3;

  /// Desde esta versión las medidas ya están en la escala ×1,75.
  static const _scaledVersion = 2;

  /// Un guardado viejo (sin `v` o con `v` < 2) con x, z y h de piezas,
  /// pendientes de andamio y deshacer × [BaseRules.scale] (en el marco de
  /// su base: crece alrededor del centro). Uno nuevo vuelve igual: no se
  /// aplica dos veces.
  static Map<String, Object?> migrate(Map<String, Object?> m) {
    if (_int(m['v']) >= _scaledVersion) return m;
    const k = BaseRules.scale;
    Object? piece(Object? p) {
      if (p is! Map) return p;
      return {
        ...p,
        'x': _d(p['x']) * k,
        'z': _d(p['z']) * k,
        'h': _d(p['h']) * k,
      };
    }

    Object? row(Object? r) {
      if (r is! List || r.length < 5) return r;
      return [r[0], _d(r[1]) * k, _d(r[2]) * k, _d(r[3]) * k, ...r.skip(4)];
    }

    return {
      ...m,
      'v': formatVersion,
      'piezas': [for (final p in (m['piezas'] as List?) ?? const []) piece(p)],
      'deshacer': [
        for (final u in (m['deshacer'] as List?) ?? const [])
          u is Map ? {...u, 'p': piece(u['p'])} : u,
      ],
      'andamios': [
        for (final a in (m['andamios'] as List?) ?? const [])
          if (a is Map && a['p'] is Map)
            {
              ...a,
              'p': {
                for (final e in (a['p'] as Map).entries) e.key: row(e.value),
              },
            }
          else
            a,
      ],
    };
  }

  Map<String, Object?> toJson() => {
        'v': formatVersion,
        'seq': seq,
        'next': nextId,
        'bases': [
          for (final b in bases.values)
            {
              'b': b.id,
              'c': _j(b.center),
              'u': _j(b.up),
              'f': b.campfire,
              'nombre': b.name,
              if (b.carrier != null) 'lomo': b.carrier,
              if (b.carrier != null) 'e': _j(b.frame.east),
            },
        ],
        'piezas': [for (final p in pieces.values) p.toJson()],
        'cofres': {
          for (final e in chests.entries) '${e.key}': e.value.toJson(),
        },
        'cofres_meta': {
          for (final e in chestMeta.entries)
            if (chests.containsKey(e.key)) '${e.key}': e.value.toJson(),
        },
        'macetas': {
          for (final e in pots.entries) '${e.key}': e.value.toJson(),
        },
        'puertas': [
          for (final id in openDoors)
            if (pieces.containsKey(id)) id,
        ],
        'deshacer': [for (final u in undo) u.toJson()],
        'andamios': [for (final sc in scaffolds.values) sc.toJson()],
      };

  void loadJson(Map<String, Object?> json) {
    final blocksBack = _int(json['v']) < 3;
    final m = migrate(json);
    bases.clear();
    _basesRev = ChangeStamp.next();
    pieces.clear();
    chests.clear();
    chestMeta.clear();
    pots.clear();
    openDoors.clear();
    undo.clear();
    scaffolds.clear();
    seq = _int(m['seq']);
    nextId = math.max(1, _int(m['next']));
    for (final b in (m['bases'] as List?) ?? const []) {
      if (b is! Map) continue;
      final id = _int(b['b']);
      bases[id] = BuildBase(id, _v(b['c']), _v(b['u']),
          (b['nombre'] as String?) ?? names[id % names.length],
          campfire: (b['f'] as num?)?.toInt(),
          carrier: b['lomo'] as String?,
          east: b['e'] == null ? null : _v(b['e']));
      _bump(id);
    }
    for (final p in (m['piezas'] as List?) ?? const []) {
      final r = PieceRecord.fromJson(p);
      if (r == null || !bases.containsKey(r.base)) continue;
      pieces[r.id] = r;
      _bump(r.id);
      if (r.def.use == PieceUse.chest) {
        chests[r.id] = Inventory(size: chestSlots);
      }
      if (r.def.use == PieceUse.pot) pots[r.id] = PotState();
    }
    // El nivel antes que lo de adentro: un cofre de nivel 2 tiene 36
    // casillas (`inventario.md` §8).
    for (final e in ((m['cofres_meta'] as Map?) ?? const {}).entries) {
      final id = int.tryParse('${e.key}') ?? -1;
      final chest = chests[id];
      if (chest == null) continue;
      final meta = chestMeta[id] = ChestMeta.fromJson(e.value);
      chests[id] = Inventory(size: ChestRules.slotsAt(meta.level));
    }
    for (final e in ((m['cofres'] as Map?) ?? const {}).entries) {
      chests[int.tryParse('${e.key}') ?? -1]?.loadJson(e.value);
    }
    for (final e in ((m['macetas'] as Map?) ?? const {}).entries) {
      final id = int.tryParse('${e.key}') ?? -1;
      if (pots.containsKey(id)) pots[id] = PotState.fromJson(e.value);
    }
    for (final d in (m['puertas'] as List?) ?? const []) {
      final id = _int(d);
      if (pieces[id]?.def.use == PieceUse.door) openDoors.add(id);
    }
    for (final a in (m['andamios'] as List?) ?? const []) {
      final sc = Scaffold.fromJson(a);
      if (sc == null || !bases.containsKey(sc.base)) continue;
      scaffolds[sc.id] = sc;
      _bump(sc.id);
    }
    for (final u in (m['deshacer'] as List?) ?? const []) {
      final e = UndoEntry.fromJson(u);
      if (e != null) {
        undo.add(e);
        _bump(e.id);
      }
    }
    if (blocksBack) _returnBlocks();
    revision++;
  }

  /// Un mundo de antes de v3 (`construccion_v3.md` §9): los bloques
  /// (`bloque_*`, `medio_*`) se quitan y lo que costaron va a un **cofre
  /// de devolución** en el centro de su obra (más cofres al lado si no
  /// entra). Donde una columna de bloques sostenía una pieza que no es
  /// bloque (un piso sobre su cimiento), queda un cimiento de piedra en el
  /// lugar del de más arriba, que baja hasta el terreno. Lo que queda en
  /// deshacer se olvida (podía nombrar bloques) y los andamios pierden sus
  /// bloques pendientes.
  void _returnBlocks() {
    bool block(String t) =>
        Pieces.of(t)?.category == PieceCategory.blocks;
    final byBase = <int, List<PieceRecord>>{};
    for (final p in pieces.values) {
      if (block(p.type)) byBase.putIfAbsent(p.base, () => []).add(p);
    }
    for (final sc in scaffolds.values) {
      sc.pending.removeWhere((_, p) => block(p.type));
    }
    if (byBase.isEmpty) return;
    undo.clear();
    for (final MapEntry(key: base, value: blocks) in byBase.entries) {
      final all = piecesOf(base).toList();
      final plan = [
        for (final p in all)
          (type: p.type, x: p.x, z: p.z, h: p.h, yaw: p.yaw),
      ];
      final under = Blueprint.footingsOf(plan);
      // La de más arriba de cada columna que era cimiento.
      final tops = <String, PieceRecord>{};
      for (final (i, p) in all.indexed) {
        if (!under.contains(i) || !block(p.type)) continue;
        final k = '${(p.x * 100).round()}:${(p.z * 100).round()}';
        if ((tops[k]?.h ?? -double.infinity) < p.h) tops[k] = p;
      }
      final back = <String, int>{};
      for (final b in blocks) {
        pieces.remove(b.id);
        for (final e in b.def.cost.entries) {
          back[e.key] = (back[e.key] ?? 0) + e.value;
        }
      }
      for (final t in tops.values) {
        final id = nextId++;
        pieces[id] = PieceRecord(
            id: id,
            base: base,
            type: Pieces.cimientoPiedra,
            x: t.x,
            z: t.z,
            h: t.h,
            yaw: 0,
            author: t.author,
            born: t.born);
      }
      // Los cofres de devolución, en el centro de la obra.
      var n = 0;
      Inventory? chest;
      for (final e in back.entries.toList()
        ..sort((a, b) => a.key.compareTo(b.key))) {
        var left = e.value;
        while (left > 0) {
          if (chest == null) {
            final id = nextId++;
            pieces[id] = PieceRecord(
                id: id,
                base: base,
                type: Pieces.cofre,
                x: 0.3 * n,
                z: 0,
                h: 0,
                yaw: 0,
                author: '',
                born: 0,
                free: true);
            chest = chests[id] = Inventory(size: chestSlots);
            n++;
          }
          final rest = chest.add(e.key, left);
          if (rest == left) {
            // Lleno: otro al lado (si ni uno vacío lo toma, no es cosa).
            if (chest.slots.every((s) => s == null)) break;
            chest = null;
          }
          left = rest;
        }
      }
    }
  }
}

// ── Ayudas de JSON ───────────────────────────────────────────────────

int _int(Object? v) => (v as num?)?.toInt() ?? 0;
double _d(Object? v) => (v as num?)?.toDouble() ?? 0;
Vector3 _v(Object? v) {
  if (v is List && v.length == 3) {
    return Vector3(_d(v[0]), _d(v[1]), _d(v[2]));
  }
  return Vector3(0, 1, 0);
}

List<double> _j(Vector3 v) => [v.x, v.y, v.z];

/// Para armar pedidos fuera de este archivo.
List<double> buildVecJson(Vector3 v) => _j(v);
Vector3 buildVecFromJson(Object? v) => _v(v);
