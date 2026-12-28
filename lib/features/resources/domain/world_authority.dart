import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

import '../../inventory/domain/item_catalog.dart';
import 'chopping.dart';
import 'planted_trees.dart';
import 'resource_nodes.dart';
import 'tree_chop.dart';
import 'world_changes.dart';

/// Dos ejes de lado fijos para un "arriba" (los mismos en todas las PCs):
/// los ángulos de los golpes y de la caída se miden en este marco.
(Vector3, Vector3) tangentFrame(Vector3 up) {
  final u = up.normalized();
  final t1 = u.cross(u.y.abs() < 0.9 ? Vector3(0, 1, 0) : Vector3(1, 0, 0))
    ..normalize();
  final t2 = u.cross(t1)..normalize();
  return (t1, t2);
}

/// Ángulo de [p] alrededor del eje que pasa por [base] con [up].
double angleAround(Vector3 base, Vector3 up, Vector3 p) {
  final (t1, t2) = tangentFrame(up);
  final d = p - base;
  return math.atan2(d.dot(t2), d.dot(t1));
}

Vector3 dirAt(Vector3 up, double angle) {
  final (t1, t2) = tangentFrame(up);
  return (t1 * math.cos(angle) + t2 * math.sin(angle))..normalize();
}

/// Describe un nodo dentro de un pedido (el anfitrión puede no tener ese
/// lugar cargado).
Map<String, Object> nodeJson(ResourceNode n) => {
      'k': n.kind.index,
      'b': vecJson(n.base),
      'u': vecJson(n.up),
      'h': n.height,
      'r': n.trunkRadius * n.scale,
      'sp': n.species,
      'be': n.hasBerries,
      if (n.kind == NodeKind.rock) 'w': n.scale,
      if (n.stemTop > 0) 'st': n.stemTop,
    };

/// Quien decide (§10.2): el anfitrión, o uno mismo jugando solo. Recibe
/// **pedidos** y devuelve los **cambios** que todos aplican. El primero que
/// llega gana: un pedido que ya no vale devuelve una lista vacía.
class WorldAuthority {
  WorldAuthority(this.world, {this.floor});

  final WorldChanges world;

  /// El radio del suelo real en una dirección (terreno picado incluido,
  /// `FlightWorld.floorRadius`): ningún suelto nace bajo él (§6.1). Null
  /// en las pruebas sin terreno.
  final double Function(Vector3 unitDirection)? floor;

  /// Cuánto sobre el suelo nace un suelto que quedaba enterrado (u).
  static const dropLift = 0.05;

  /// Arma los cambios de un pedido hecho a la hora [now]. Cada cambio sale
  /// con su número de orden `s` y su hora `t`, pero **no** se aplica aquí:
  /// lo aplica quien los recibe (incluido el anfitrión).
  List<Map<String, Object?>> handle(Map<String, Object?> req, double now) {
    final out = <Map<String, Object?>>[];
    var seq = world.seq;
    void emit(Map<String, Object?> c) {
      out.add({...c, 's': ++seq, 't': now});
    }

    final who = req['j'] as String? ?? '';
    switch (req['k']) {
      case 'golpe':
        _hitNode(req, now, who, emit);
      case 'tomar':
        _take(req, now, who, emit);
      case 'plantar':
        _plant(req, who, emit);
      case 'regarArbol':
        final t = world.planted[_int(req['i'])];
        if (t != null && !t.isAdult(now)) {
          emit({'k': 'arbolRegado', 'i': t.id});
        }
      case 'golpeTronco':
        _hitLog(req, now, emit);
      case 'quemar':
        _burnTree(req, now, emit);
      case 'socavado':
        _undermine(req, now, emit);
      case 'tronco':
        if (world.logs.containsKey(_int(req['l']))) {
          emit({'k': 'tronco', 'l': req['l'], 'c': req['c'], 'x': req['x']});
        }
      case 'recoger':
        if (world.drops.containsKey(_int(req['i']))) {
          emit({'k': 'recogido', 'i': req['i'], 'j': who});
        }
      case 'soltar':
        final n = _int(req['c']);
        if (n > 0) {
          emit({
            'k': 'suelto',
            'i': _newId(),
            'o': req['o'],
            'c': n,
            'p': req['p'],
          });
        }
      case 'colocar':
        _place(req, who, emit);
      case 'vencer':
        // Troncos y sueltos sin tocar (`rendimiento.md` §9.6): lo pide el
        // anfitrión cada tanto; se calcula aquí, no se cree al pedido.
        final l = world.expiredLogs(now), d = world.expiredDrops(now);
        if (l.isNotEmpty || d.isNotEmpty) {
          emit({'k': 'vencido', 'l': l, 'i': d});
        }
      case 'desarmar':
        final p = world.placed[_int(req['i'])];
        if (p != null) {
          emit({
            'k': 'desarmado',
            'i': p.id,
            'j': who,
            'o': {p.type: 1},
          });
        }
    }
    return out;
  }

  int _ids = 0;
  int _newId() {
    // Ids nuevos sin repetir aunque varios cambios salgan del mismo pedido.
    final id = math.max(world.nextId, _ids);
    _ids = id + 1;
    return id;
  }

  void _hitNode(Map<String, Object?> req, double now, String who,
      void Function(Map<String, Object?>) emit) {
    final id = _int(req['n']);
    final node = (req['node'] as Map?)?.cast<String, Object?>() ?? const {};
    final kind =
        NodeKind.values[_int(node['k']).clamp(0, NodeKind.values.length - 1)];
    final angle = _d(req['a']);
    final dmg = _d(req['d']);
    final up = vecFromJson(node['u']);
    final height = _d(node['h']), radius = _d(node['r']);

    if (kind == NodeKind.bush) {
      if (world.presenceOf(id, now).show != NodeShow.present) return;
      final h = world.hits[id];
      final total = (h == null || h.healed(now) ? 0 : h.damage) + dmg;
      emit({'k': 'golpe', 'n': id, 'a': angle, 'd': dmg});
      // Un golpe que no lo corta lo sacude (§5.7).
      if (total < ChopTuning.bushHits && world.canShake(id, now)) {
        emit({'k': 'bayas', 'n': id, 'j': who, 'o': _shake(id, node, now)});
      }
      if (total >= ChopTuning.bushHits) {
        final y = Yields.bush(rollOf(id), dry: _int(node['sp']) == ResourceNode.drySpecies);
        final berries = node['be'] == true && world.hasBerries(id, now)
            ? Yields.berriesPerShake
            : 0;
        emit({
          'k': 'tomado',
          'n': id,
          'j': who,
          'o': {
            Items.palo: y.sticks,
            if (y.leaves > 0) Items.hoja: y.leaves,
            if (berries > 0) Items.baya: berries,
          },
        });
      }
      return;
    }
    if (kind == NodeKind.tallGrass) {
      _take(req, now, who, emit);
      return;
    }
    if (kind == NodeKind.rock) {
      _hitRock(id, node, req, angle, dmg, emit);
      return;
    }
    if (kind != NodeKind.tree) return;

    final f = world.felled[id];
    if (f != null && !world.treeStanding(id, now)) {
      // El tocón: 5 golpes más y ya no vuelve.
      if (f.stumpBroken) return;
      final total =
          (f.stumpHits.healed(now) ? 0 : f.stumpHits.damage) + dmg;
      emit({'k': 'tocon', 'n': id, 'a': angle, 'd': dmg});
      if (total >= ChopTuning.stumpHits) {
        final y = Yields.stump(rollOf(id, 3), f.pine);
        emit({
          'k': 'toconRoto',
          'n': id,
          'sueltos': [
            _drop(Items.madera, y.wood, f.base + f.up * 0.05),
            if (y.resin > 0) _drop(Items.resina, y.resin, f.base + f.up * 0.08),
          ],
        });
      }
      return;
    }
    if (!world.treeStanding(id, now)) return;
    // Donde pegó la hoja (§5.13), acotado.
    final hitY = req['y'] is num
        ? ChopTuning.cutAt(_d(req['y']), height)
        : null;
    emit({
      'k': 'golpe',
      'n': id,
      'a': angle,
      'd': dmg,
      'y': ?hitY,
    });
    // Cae cuando la madera que queda en la grieta golpeada no lo sostiene
    // (`golpes_reales.md` §2), hacia el lado más cortado. Lo decide el
    // anfitrión y viaja en la caída: la misma dirección en todas las PCs.
    final h = (world.hits[id]?.copy() ?? TreeHits())
      ..hit(angle, dmg, now, height: hitY);
    final cut = h.active!;
    if (cut.left(ChopTuning.hitsToFell(radius)) > 0) return;
    _fellTree(id, node, now, emit,
        fall: dirAt(up, fallAngle(cut.side, id)),
        cut: cut.height ?? hitY ?? ResourceNode.cutHeight(height));
  }

  /// El suelo picado bajo el tronco del árbol de pie (`recursos.md`
  /// §5.11.4): cae como talado, del lado [req]['fd'] si viene, y el tocón
  /// (que quedaría colgado sobre el hoyo) se rompe con lo suyo.
  void _undermine(Map<String, Object?> req, double now,
      void Function(Map<String, Object?>) emit) {
    final id = _int(req['n']);
    final node = (req['node'] as Map?)?.cast<String, Object?>() ?? const {};
    if (_int(node['k']) != NodeKind.tree.index) return;
    if (!world.treeStanding(id, now)) return;
    final base = vecFromJson(node['b']), up = vecFromJson(node['u']);
    final height = _d(node['h']);
    var fall = req['fd'] == null
        ? dirAt(up, fallAngle(0, id))
        : vecFromJson(req['fd']);
    fall = fall - up * fall.dot(up);
    if (fall.length2 < 1e-8) fall = dirAt(up, fallAngle(0, id));
    fall.normalize();
    _fellTree(id, node, now, emit,
        fall: fall, cut: ResourceNode.cutHeight(height));
    final y = Yields.stump(rollOf(id, 3), _int(node['sp']) == 0);
    emit({
      'k': 'toconRoto',
      'n': id,
      'sueltos': [
        _drop(Items.madera, y.wood, base + up * 0.05),
        if (y.resin > 0) _drop(Items.resina, y.resin, base + up * 0.08),
      ],
    });
  }

  /// Emite la caída del árbol [id] hacia [fall], cortado a [cut] sobre su
  /// pie: el tronco del fuste y lo que suelta la copa (§5.11).
  void _fellTree(int id, Map<String, Object?> node, double now,
      void Function(Map<String, Object?>) emit,
      {required Vector3 fall, required double cut}) {
    final base = vecFromJson(node['b']), up = vecFromJson(node['u']);
    final height = _d(node['h']), radius = _d(node['r']);
    final pine = _int(node['sp']) == 0;
    // El fuste, del corte a donde empezaba la copa (§5.11.2), no el árbol
    // entero.
    final length = ChopTuning.fallenLength(height, _d(node['st']), cut);
    final center = base + up * (cut + length / 2);
    final crown = base + fall * (height * 0.7) + up * 0.1;
    final y = Yields.crown(rollOf(id, 1), pine);
    // Semillas de su especie, a veces (§5.16); cambia con cada caída.
    final seed = TreeSeeds.itemOf(TreeSeeds.kindOfNode(_int(node['sp'])));
    final seeds = seed == null
        ? 0
        : TreeSeeds.onFell(rollOf(id, 11 + (now * 10).round()));
    emit({
      'k': 'caida',
      'n': id,
      'b': vecJson(base),
      'u': vecJson(up),
      'h': height,
      'r': radius,
      'p': pine,
      'ch': cut,
      'l': _newId(),
      'lc': vecJson(center),
      'la': vecJson(up),
      'll': length,
      'fd': vecJson(fall),
      // Apoyado en el suelo de donde cae la copa, arriba o abajo: en una
      // ladera que baja (o con el abedul, que daba 2,1–2,3 u) nacía en el
      // aire y caía (§6.1).
      'sueltos': [
        _drop(Items.hoja, y.leaves, crown, snap: true),
        _drop(Items.palo, y.sticks, crown + fall * 0.4, snap: true),
        if (y.resin > 0)
          _drop(Items.resina, y.resin, crown - fall * 0.4, snap: true),
        if (seeds > 0) _drop(seed!, seeds, crown + fall * 0.2, snap: true),
      ],
    });
  }

  /// Un golpe de pico a una piedra del mundo (§5.12): suma (no se cura);
  /// cada etapa nueva suelta 1 piedra donde pegó; al tope se parte y
  /// suelta el resto.
  void _hitRock(int id, Map<String, Object?> node, Map<String, Object?> req,
      double angle, double dmg, void Function(Map<String, Object?>) emit) {
    if (world.broken.containsKey(id)) return;
    final width = _d(node['w']);
    final base = vecFromJson(node['b']), up = vecFromJson(node['u']);
    final at = req['p'] == null ? base + up * 0.1 : vecFromJson(req['p']);
    final need = RockTuning.hitsToBreak(width);
    final prev = world.chipped[id]?.damage ?? 0.0;
    final now = prev + dmg;
    if (now < need) {
      final chip = RockTuning.stageOf(now, need) > RockTuning.stageOf(prev, need);
      emit({
        'k': 'picar',
        'n': id,
        'a': angle,
        'd': dmg,
        if (chip) 'sueltos': [_drop(Items.piedra, 1, at + up * 0.05)],
      });
      return;
    }
    // Las lascas que ya soltaron su piedra.
    final chips = RockTuning.stageOf(prev, need);
    final y = Yields.rock(width, rollOf(id, 6));
    final top = base + up * (_d(node['h']) * 0.5);
    emit({
      'k': 'roca',
      'n': id,
      'sueltos': [
        _drop(Items.piedra, math.max(1, y.stone - chips), top),
        if (y.flint > 0) _drop(Items.pedernal, y.flint, top + up * 0.05),
      ],
    });
  }

  void _take(Map<String, Object?> req, double now, String who,
      void Function(Map<String, Object?>) emit) {
    final id = _int(req['n']);
    final node = (req['node'] as Map?)?.cast<String, Object?>() ?? const {};
    final kind =
        NodeKind.values[_int(node['k']).clamp(0, NodeKind.values.length - 1)];
    if (kind == NodeKind.bush) {
      // Sacudir (§5.7): ramas siempre, bayas si tiene; una vez al día.
      if (!world.canShake(id, now)) return;
      if (world.presenceOf(id, now).show != NodeShow.present) return;
      emit({'k': 'bayas', 'n': id, 'j': who, 'o': _shake(id, node, now)});
      return;
    }
    if (world.presenceOf(id, now).show != NodeShow.present) return;
    final roll = rollOf(id, 2);
    final Map<String, int> items = switch (kind) {
      NodeKind.branch => {Items.palo: 1},
      NodeKind.pebble =>
        Yields.isFlint(roll) ? {Items.pedernal: 1} : {Items.piedra: 1},
      NodeKind.flint => {Items.pedernal: 1},
      NodeKind.tallGrass => {Items.fibra: Yields.fiber(roll)},
      NodeKind.glowPlant => {Items.broteLuz: 1},
      _ => const {},
    };
    if (items.isEmpty) return;
    // Una rama bajo la copa de un árbol: a veces, también su semilla
    // (§5.16). `bajo`: la especie del árbol (la de `ResourceNode`).
    final under = req['bajo'];
    if (kind == NodeKind.branch && under is num) {
      final seed = TreeSeeds.itemOf(TreeSeeds.kindOfNode(under.toInt()));
      if (seed != null &&
          TreeSeeds.underCrown(rollOf(id, 13 + (now / ChopTuning.day).floor()))) {
        items[seed] = 1;
      }
    }
    emit({'k': 'tomado', 'n': id, 'j': who, 'o': items});
  }

  /// Plantar una semilla de árbol (§5.16).
  void _plant(Map<String, Object?> req, String who,
      void Function(Map<String, Object?>) emit) {
    final kind = TreeSeeds.speciesOf(req['o'] as String?);
    if (kind == null) return;
    if (world.planted.length >= PlantTuning.maxPerWorld) return;
    final p = vecFromJson(req['p']);
    for (final t in world.planted.values) {
      if (t.position.distanceTo(p) < PlantTuning.minGap) return;
    }
    for (final o in world.placed.values) {
      if (o.position.distanceTo(p) < PlantTuning.minGap) return;
    }
    emit({
      'k': 'plantado',
      'i': PlantedIds.of(_newId()),
      'e': kind,
      'o': req['o'],
      'p': req['p'],
      'u': req['u'],
      'g': req['g'],
      'j': who,
    });
  }

  /// Lo que suelta un arbusto al sacudirlo (§5.7): 1–2 palos (2–3 el de
  /// rama seca, que cambian cada día) y sus bayas si las tiene.
  Map<String, int> _shake(int id, Map<String, Object?> node, double now) => {
        Items.palo: Yields.shakeSticks(
          rollOf(id, 5 + (now / ChopTuning.day).floor()),
          dry: _int(node['sp']) == ResourceNode.drySpecies,
        ),
        if (node['be'] == true) Items.baya: Yields.berriesPerShake,
      };

  void _hitLog(Map<String, Object?> req, double now,
      void Function(Map<String, Object?>) emit) {
    final log = world.logs[_int(req['l'])];
    if (log == null) return;
    final dmg = _d(req['d']);
    final prev = log.hits.healed(now) ? 0.0 : log.hits.damage;
    emit({'k': 'golpeTronco', 'l': log.id, 'a': req['a'], 'd': dmg});
    final need = log.short ? ChopTuning.logHits : ChopTuning.splitHits;
    if (prev + dmg < need) return;
    if (log.short) {
      emit({
        'k': 'deshecho',
        'l': log.id,
        'sueltos': [
          _drop(Items.madera, Yields.woodPerLog(rollOf(log.id, 4)),
              log.center + log.center.normalized() * log.radius),
        ],
      });
      return;
    }
    // Se parte en troncos cortos a lo largo del eje, en la pose que ve
    // quien lo parte (`c`, `x`) si la manda: la del registro puede ser
    // todavía la del árbol de pie (la física no la fijó al dormirse).
    final n = math.max(2, (log.length / ChopTuning.logLength).round());
    final piece = log.length / n;
    final seen = req['c'] != null && req['x'] != null;
    final center = seen ? vecFromJson(req['c']) : log.center;
    final axis = (seen ? vecFromJson(req['x']) : log.axis).normalized();
    emit({
      'k': 'partir',
      'l': log.id,
      'nuevos': [
        for (var i = 0; i < n; i++)
          {
            'l': _newId(),
            'c': vecJson(center + axis * ((i + 0.5) * piece - log.length / 2)),
            'x': vecJson(axis),
            'll': piece * 0.96,
            'r': log.radius,
          },
      ],
    });
  }

  void _place(Map<String, Object?> req, String who,
      void Function(Map<String, Object?>) emit) {
    final type = req['o'] as String?;
    // Fogata, lecho y trampa (fase 8, `pesca_y_cocina.md` §3.5).
    if (type == null || WorldChanges.capOf(type) == 0) return;
    if (world.count(type) >= WorldChanges.capOf(type)) return;
    final p = vecFromJson(req['p']);
    for (final o in world.placed.values) {
      if (o.position.distanceTo(p) < PlaceRules.minGap) return;
    }
    emit({
      'k': 'colocado',
      'i': _newId(),
      'o': type,
      'p': req['p'],
      'u': req['u'],
      'g': req['g'],
      'j': who,
    });
  }

  /// Un árbol de pie que el fuego terminó de quemar (`fuego.md` §7.1):
  /// queda el fuste chamuscado y suelta carbón al pie. Rebrota como uno
  /// talado.
  void _burnTree(Map<String, Object?> req, double now,
      void Function(Map<String, Object?>) emit) {
    final id = _int(req['n']);
    final node = (req['node'] as Map?)?.cast<String, Object?>() ?? const {};
    if (_int(node['k']) != NodeKind.tree.index) return;
    if (!world.treeStanding(id, now)) return;
    final base = vecFromJson(node['b']), up = vecFromJson(node['u']);
    final height = _d(node['h']), radius = _d(node['r']);
    final side = dirAt(up, rollOf(id, 6) * 2 * math.pi);
    emit({
      'k': 'quemado',
      'n': id,
      'b': vecJson(base),
      'u': vecJson(up),
      'h': height,
      'r': radius,
      'p': _int(node['sp']) == 0,
      'ch': height * Yields.burntStump,
      'sueltos': [
        _drop(Items.carbon, Yields.charcoal(rollOf(id, 5), height),
            base + side * (radius + 0.15) + up * 0.05),
      ],
    });
  }

  Map<String, Object> _drop(String item, int count, Vector3 at,
          {bool snap = false}) =>
      {'i': _newId(), 'o': item, 'c': count, 'p': vecJson(onFloor(at, snap: snap))};

  /// [at] subido sobre el suelo real si quedaba debajo (§6.1): la copa
  /// de un árbol que cae hacia la ladera apunta bajo el terreno. Con
  /// [snap], también bajado si quedaba en el aire.
  Vector3 onFloor(Vector3 at, {bool snap = false}) {
    final f = floor;
    if (f == null || at.length2 < 1e-12) return at;
    final dir = at.normalized();
    final min = f(dir) + dropLift;
    return at.length < min || snap ? dir * min : at;
  }
}

/// Reglas de colocar (§7.4), a la escala del viajero (mide 0,2).
abstract final class PlaceRules {
  static const minGap = 0.5;
  static const minReach = 0.3, maxReach = 1.2;
  static const maxSlope = 0.45;
}

int _int(Object? v) => (v as num?)?.toInt() ?? 0;
double _d(Object? v) => (v as num?)?.toDouble() ?? 0;
