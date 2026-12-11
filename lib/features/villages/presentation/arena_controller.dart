import 'dart:isolate';
import 'dart:math' as math;

import 'package:flutter_scene/scene.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../../../app/render_layers.dart';
import '../../creatures/domain/creature_family.dart';
import '../../planet/domain/terrain_sampler.dart';
import '../../race/data/gate_meshes.dart';
import '../../world/presentation/world_game.dart';
import '../domain/arenas.dart';
import '../domain/culture.dart';
import 'village_controller.dart';
import '../../../core/session/paused_features.dart';

/// Las arenas de duelos junto a las aldeas (`carreras_tierra_agua.md`
/// §6): el círculo de piedras, la E en el borde para retar al guardián
/// (un duelo de zona del combate) y el premio, una vez por día. Se
/// engancha al cuadro y a los nombres de [VillageController].
class ArenaController {
  ArenaController(this.game, this.villages, {required this.say}) {
    final frame = game.onVillageFrame;
    game.onVillageFrame = (dt) {
      frame?.call(dt);
      _frame(dt);
    };
    final tags = game.villageTags;
    game.villageTags = () => [...?tags?.call(), ..._tags()];
  }

  final WorldGame game;
  final VillageController villages;
  final void Function(String text) say;

  /// Se ve a ≤ esto (u), como la aldea.
  static const seeRange = 1500.0;

  /// La E vale en el borde: a ± esto del círculo (u).
  static const edge = 4.0;

  int? _seed;
  bool _loading = false;
  List<Arena> _arenas = const [];
  final Map<int, Node> _nodes = {};
  final Map<Node, ({double start, bool grow})> _fades = {};
  double _clock = 0, _scanAt = 0;
  Arena? _near;
  final math.Random _random = math.Random();

  static final _mat = PhysicallyBasedMaterial()
    ..baseColorFactor = vm.Vector4(1, 1, 1, 1)
    ..vertexColorWeight = 1
    ..emissiveFactor = vm.Vector4(0.04, 0.035, 0.03, 1)
    ..roughnessFactor = 0.9;

  vm.Vector3 get _me => game.localState.active.position;

  void _frame(double dt) {
    // En pausa con las carreras (dueño 2026-12-11).
    if (Paused.races) return;
    final config = game.config;
    final world = villages.world;
    if (config == null || world == null) return;
    if (config.seed != _seed && !_loading) _load();
    _clock += dt;
    _stepFades();
    if (_clock < _scanAt) return;
    _scanAt = _clock + 0.5;
    _scan(config.radius);
  }

  Future<void> _load() async {
    final config = game.config!;
    final world = villages.world!;
    _loading = true;
    for (final n in _nodes.values) {
      game.scene.remove(n);
    }
    _nodes.clear();
    _fades.clear();
    _seed = config.seed;
    _arenas = const [];
    try {
      final arenas = await Isolate.run(
        () => Arenas.plan(world, TerrainSampler(config)),
      );
      if (_seed == config.seed) _arenas = arenas;
    } catch (_) {
      // Sin arenas: el resto sigue igual.
    } finally {
      _loading = false;
    }
  }

  void _scan(double radius) {
    final me = _me;
    final up = me.normalized();
    final seen = <int>{};
    Arena? near;
    for (final a in _arenas) {
      final d = math.acos(up.dot(a.direction).clamp(-1.0, 1.0)) * radius;
      if (d > seeRange) continue;
      seen.add(a.villageId);
      _nodes[a.villageId] ??= _addNode(a, radius);
      if ((d - Arena.radius).abs() < edge) near = a;
    }
    for (final id in _nodes.keys.toList()) {
      if (!seen.contains(id)) {
        _fades[_nodes.remove(id)!] = (start: _clock, grow: false);
      }
    }
    _near = near;
  }

  Node _addNode(Arena a, double radius) {
    final c = Culture.of(a.culture).roof;
    final banner = vm.Vector3(
      ((c >> 16) & 0xff) / 255,
      ((c >> 8) & 0xff) / 255,
      (c & 0xff) / 255,
    );
    final m = GateMeshes.arena(
      radius: Arena.radius,
      banner: banner,
      seed: a.villageId,
    );
    final up = a.direction.normalized();
    final helper = up.y.abs() < 0.9 ? vm.Vector3(0, 1, 0) : vm.Vector3(1, 0, 0);
    final x = up.cross(helper)..normalize();
    final z = x.cross(up)..normalize();
    final node =
        Node(
            name: 'arena-${a.villageId}',
            mesh: Mesh(
              MeshGeometry.fromMeshData(
                MeshData.build(
                  positions: m.positions,
                  normals: m.normals,
                  colors: m.colors,
                  texCoords: m.uvs,
                  indices: m.indices,
                ),
              ),
              _mat,
            ),
          )
          ..position = up * (radius + a.ground)
          ..rotation = vm.Quaternion.fromRotation(vm.Matrix3.columns(x, up, z))
          ..shadowCastingMode = ShadowCastingMode.off
          ..layers = RenderLayers.clouds
          ..scale = vm.Vector3.all(0.001);
    game.scene.add(node);
    _fades[node] = (start: _clock, grow: true);
    return node;
  }

  static const _fadeTime = 0.8;

  void _stepFades() {
    final done = <Node>[];
    _fades.forEach((n, f) {
      final t = ((_clock - f.start) / _fadeTime).clamp(0.0, 1.0);
      final k = t * t * (3 - 2 * t);
      n.scale = vm.Vector3.all(math.max(f.grow ? k : 1 - k, 0.001));
      if (t >= 1) done.add(n);
    });
    for (final n in done) {
      if (!_fades.remove(n)!.grow) game.scene.remove(n);
    }
  }

  // ── E y duelo ──────────────────────────────────────────────────────

  /// En el borde de una arena y sin otra pelea: la E es suya.
  bool get wantsE => _near != null && !villages.duels.busy;

  /// E en el borde: «Retar al guardián» (§6).
  void interact() {
    final a = _near;
    final config = game.config;
    if (a == null || config == null) return;
    final why = Arenas.blocked(a, villages.progress, villages.day);
    if (why != null) {
      say(why);
      return;
    }
    final name = speciesByNumber(a.guardian.species)?.name ?? 'El guardián';
    villages.duels.requestDuel(Arenas.request(a, config.radius), (out) {
      if (!out.won) {
        say('$name sigue invicto. Vuelve cuando quieras');
        return;
      }
      final prize = Arenas.win(
        a,
        villages.progress,
        villages.day,
        _random.nextDouble(),
      );
      villages.markChanged();
      final inv = villages.inventory();
      prize.forEach(inv.add);
      say(
        'Venciste a $name: escama ×${prize['escama']}, '
        'cristal ×${prize['cristal']}',
      );
    });
  }

  List<NameTag> _tags() {
    final config = game.config;
    if (config == null || Paused.races) return const [];
    final me = _me;
    final out = <NameTag>[];
    for (final a in _arenas) {
      if (!_nodes.containsKey(a.villageId)) continue;
      final at = a.direction.normalized() * (config.radius + a.ground);
      final d = at.distanceTo(me);
      if (d > 80) continue;
      final s = speciesByNumber(a.guardian.species);
      final close = (d - Arena.radius).abs() < edge;
      out.add((
        at: at + at.normalized() * 6,
        name: close
            ? 'E  Retar al guardián · ${s?.name ?? '?'} nv ${a.guardian.level}'
            : 'Arena · ${s?.name ?? 'guardián'} nv ${a.guardian.level}',
        far: 0.0,
      ));
    }
    return out;
  }

  void dispose() {
    for (final n in _nodes.values) {
      game.scene.remove(n);
    }
    _nodes.clear();
  }
}
