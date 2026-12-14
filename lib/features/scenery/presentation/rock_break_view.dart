import 'dart:math' as math;
import 'dart:typed_data';

import 'package:flutter_scene/scene.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../../resources/domain/rock_shard.dart';
import '../data/rock_break.dart';
import '../data/scenery_records.dart';
import 'scenery_piece.dart';

/// Las piedras que se pican, dibujadas con **su propia forma** lascada
/// (`recursos.md` §5.12): mientras una tiene lascas o se parte, la
/// escenografía no la dibuja ([hides]) y aquí va una copia con el mismo
/// registro (variante, giro, inclinación, ancho, tono y musgo), así el
/// cambio no se nota.
///
/// - picada: la misma piedra con una lasca por etapa ([chip]);
/// - partida: 4 pedazos que saltan con física ([shatter], [RockShard]),
///   se duermen, se hunden y se achican en 1 s.
class RockBreakView {
  RockBreakView(this.material, this.seed, this._recordOf);

  final PreprocessedMaterial material;
  final int seed;
  final Node root = Node(name: 'rock-breaks');

  /// El registro de la piedra [id] si está cargada.
  final Float32List? Function(int id) _recordOf;

  final Map<int, _Rock> _rocks = {};

  /// Donde se anotan los cortes de cada piedra para el choque (los planos
  /// del pico, o vacío si se partió): `SceneryObstacles.rockCuts`.
  Map<int, Float32List>? solidCuts;

  /// Sube cuando cambia [hides] (la escenografía vuelve a filtrar).
  int revision = 0;

  bool hides(int id) => _rocks.containsKey(id);
  Iterable<int> get ids => _rocks.keys;

  /// Está partiéndose (los pedazos siguen a la vista).
  bool breaking(int id) => _rocks[id]?.shards != null;

  /// El color de piedra de [id] (para las lascas), o null.
  vm.Vector3? stoneColor(int id) {
    final r = _rocks[id]?.record ?? _recordOf(id);
    if (r == null) return null;
    return vm.Vector3(r[20], r[21], r[22]);
  }

  /// La piedra [id] con una lasca por cada lado de [sidesWorld] (en el
  /// mundo, en orden). False si no está cargada.
  bool chip(int id, List<vm.Vector3> sidesWorld) {
    final c = _rocks[id] ?? _open(id);
    if (c == null) return false;
    if (c.shards != null) return true;
    if (c.chips == sidesWorld.length && c.whole != null) return true;
    final local = [for (final s in sidesWorld) c.toLocal(s)];
    final cut = RockBreaker.chip(c.full, local);
    c
      ..solid = cut.solid
      ..chips = sidesWorld.length;
    solidCuts?[id] = cut.planes;
    c.whole?.dispose(root);
    c.whole = SceneryPiece(material, c.solid.mesh, c.record, root, 'piedra',
        shadowLods: const {});
    return true;
  }

  /// La piedra [id] se parte (con sus lascas de [sidesWorld]): 4 pedazos
  /// que saltan. Devuelve dónde estaba su centro (para el polvo), o null
  /// si no está cargada.
  vm.Vector3? shatter(int id, List<vm.Vector3> sidesWorld) {
    final c = _rocks[id] ?? _open(id);
    if (c == null) return null;
    if (c.shards != null) return c.world(c.solid.center);
    if (c.whole == null || c.chips != sidesWorld.length) {
      c.solid = RockBreaker.chipped(
          c.full, [for (final s in sidesWorld) c.toLocal(s)]);
    }
    c.whole?.dispose(root);
    c.whole = null;
    // Partida: los pedazos no chocan, la piedra ya no está.
    solidCuts?[id] = Float32List(0);
    // El giro de los cortes sale del id (el mismo en todas las PCs).
    final angle = ((id * 2654435761) & 0xFFFF) / 0xFFFF * math.pi;
    final parts = RockBreaker.shatter(c.solid, angle);
    final rockCenter = c.world(c.solid.center);
    c.shards = [];
    for (var i = 0; i < parts.length; i++) {
      final p = parts[i];
      final local = p.center;
      final center = c.world(local);
      final corners = [for (final v in p.vertices) c.world(v) - center];
      var size = 0.0;
      for (final k in corners) {
        size = math.max(size, k.length);
      }
      final shard = RockShard.burst(
          center, corners, rockCenter, c.up, size, id * 31 + i);
      c.shards!.add(_Shard(
        shard,
        center.clone(),
        SceneryPiece(material, p.mesh, c.record, root, 'pedazo',
            shadowLods: const {}),
      ));
    }
    return rockCenter;
  }

  /// Avanza los pedazos (paso fijo) con el suelo [floor].
  void update(double dt, double Function(vm.Vector3 unitDirection) floor) {
    for (final id in _rocks.keys.toList()) {
      final c = _rocks[id]!;
      final shards = c.shards;
      if (shards == null) continue;
      c.acc += dt;
      while (c.acc >= RockShard.step) {
        c.acc -= RockShard.step;
        for (final s in shards) {
          s.body.advance(RockShard.step, floor);
        }
      }
      var alive = false;
      for (final s in shards) {
        if (s.body.asleep) s.fade += dt;
        final k = 1 - (s.fade / _fadeTime).clamp(0.0, 1.0);
        if (k > 0) alive = true;
        _place(c, s, k);
      }
      if (!alive) forget(id);
    }
  }

  /// Dormido, el pedazo se hunde y se achica en esto (s).
  static const _fadeTime = 1.0;

  void _place(_Rock c, _Shard s, double k) {
    final b = s.body;
    final up = b.center.normalized();
    final at = b.center - up * ((1 - k) * 0.05);
    final m = vm.Matrix4.translation(at)
      ..multiply(vm.Matrix4.compose(
          vm.Vector3.zero(), b.orientation, vm.Vector3.all(math.max(k, 1e-3))))
      ..translateByVector3(-s.center0)
      ..multiply(c.frame);
    s.piece.place(m);
  }

  /// Deja de dibujar la piedra [id] (vuelve a la escenografía si sigue
  /// entera, o ya no está).
  void forget(int id) {
    final c = _rocks.remove(id);
    solidCuts?.remove(id);
    if (c == null) return;
    c.whole?.dispose(root);
    for (final s in c.shards ?? const <_Shard>[]) {
      s.piece.dispose(root);
    }
    revision++;
  }

  _Rock? _open(int id) {
    final r = _recordOf(id);
    if (r == null) return null;
    final c = _Rock(r, RockSolid.variant(seed, prototypeOf(r, 0)));
    _rocks[id] = c;
    revision++;
    return c;
  }
}

/// Una piedra que se pica: su registro, su marco y su forma.
class _Rock {
  _Rock(Float32List source, this.full)
      : record = Float32List.fromList(source.sublist(0, recordStride)),
        frame = vm.Matrix4.fromList(source.sublist(0, 16)) {
    // Una sola forma por capa: el prototipo 0.
    record[28] = 0;
    final lin = frame.getRotation();
    x = lin.getColumn(0)..normalize();
    up = lin.getColumn(1)..normalize();
    z = lin.getColumn(2)..normalize();
    solid = full;
  }

  final Float32List record;
  final vm.Matrix4 frame;
  final RockSolid full;
  late final vm.Vector3 x, up, z;
  late RockSolid solid;
  int chips = -1;
  SceneryPiece? whole;
  List<_Shard>? shards;
  double acc = 0;

  /// Una dirección del mundo en el marco de la variante.
  vm.Vector3 toLocal(vm.Vector3 d) => vm.Vector3(d.dot(x), d.dot(up), d.dot(z));

  /// Un punto de la variante en el mundo.
  vm.Vector3 world(vm.Vector3 p) => frame.transformed3(p);
}

class _Shard {
  _Shard(this.body, this.center0, this.piece);
  final RockShard body;
  final vm.Vector3 center0;
  final SceneryPiece piece;
  double fade = 0;
}
