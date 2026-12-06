import 'dart:isolate';

import 'package:vector_math/vector_math.dart' as vm;

import '../../planet/domain/planet_config.dart';
import '../../villages/domain/village_planner.dart';
import '../../world/presentation/world_game.dart';
import '../data/colossus_mesh.dart';
import '../domain/colossus_pathfinder.dart';
import '../domain/colossus_plan.dart';
import '../domain/colossus_walker.dart';
import '../domain/protected_zones.dart';
import '../domain/terrain_cost_map.dart';
import 'colossus_view.dart';

/// La tortuga colosal del continente de inicio (`colosales.md` §7): arma
/// su mapa y su primera ruta en un isolate (a la vista de donde está el
/// jugador al cargar), la hace caminar, la dibuja y, a cada pisada,
/// levanta polvo y espanta a la fauna cercana.
class ColossusController {
  ColossusController(this.game, {required this.villages, this.scare}) {
    game.onColossusFrame = _frame;
  }

  final WorldGame game;

  /// Las aldeas (sus zonas protegidas); null mientras se planean.
  final VillageWorld? Function() villages;

  /// Asusta a la fauna a [radius] u de [at] (la fase 8).
  final void Function(vm.Vector3 at, double radius)? scare;

  /// Radio del susto de una pisada (§7.3).
  static const scareRadius = 160.0;

  /// Cuánto espera a las aldeas antes de armar el mapa sin ellas (s).
  static const _villageWait = 20.0;

  int? _seed;
  bool _loading = false, _planning = false;
  double _waited = 0, _clock = 0, _retryAt = 0;
  int _leg = 0;
  TerrainCostMap? _map;
  ColossusWalker? _walker;
  ColossusView? _view;

  /// La pose del colosal (null si todavía no camina): para el coop y las
  /// pruebas en vivo.
  ColossusWalker? get walker => _walker;

  void dispose() {
    _view?.dispose();
    game.onColossusFrame = null;
  }

  void _frame(double dt) {
    final config = game.config;
    if (config?.atlas == null) return;
    if (config!.seed != _seed) {
      _reset(config.seed);
    }
    if (_walker == null) {
      if (!_loading) {
        _waited += dt;
        final v = villages();
        if (v != null || _waited > _villageWait) _load(config, v);
      }
      return;
    }
    final w = _walker!;
    _clock += dt;
    w.update(dt);
    if (w.atEnd && !_planning && _clock >= _retryAt) _planNext();
    final view = _view;
    if (view == null) {
      w.footfalls.clear();
      return;
    }
    final camera = game.cameraPosition;
    for (final f in w.footfalls) {
      if (f.distanceTo(camera) < ColossusView.dustReach) view.footfall(f);
      scare?.call(f, scareRadius);
    }
    w.footfalls.clear();
    view.update(dt, w.frames, w.center, camera);
  }

  void _reset(int seed) {
    _seed = seed;
    _view?.dispose();
    _view = null;
    _walker = null;
    _map = null;
    _loading = false;
    _planning = false;
    _waited = 0;
    _leg = 0;
  }

  Future<void> _load(PlanetConfig config, VillageWorld? v) async {
    _loading = true;
    final seed = config.seed;
    final zones = [
      ...ProtectedZones.fromAtlas(config.atlas!),
      if (v != null) ...ProtectedZones.fromVillages(v),
    ];
    final viewer = game.localState.active.position.normalized();
    final (map, route) = await _first(config, zones, viewer);
    if (_seed != seed) return;
    if (route == null) {
      // Sin lugar a la vista (un continente chico): no hay colosal aquí.
      return;
    }
    final mesh = await _meshAsync();
    if (_seed != seed) return;
    _map = map;
    final world = game.flightWorld;
    _walker = ColossusWalker(
      route,
      world.floorRadius,
      speed: ColossusPlan.speed,
    );
    _view = ColossusView(mesh);
    game.scene.add(_view!.root);
  }

  Future<void> _planNext() async {
    final map = _map, w = _walker, seed = _seed;
    if (map == null || w == null || seed == null) return;
    _planning = true;
    final from = w.direction.clone();
    final leg = ++_leg;
    final next = await _next(map, from, seed, leg);
    _planning = false;
    if (_seed != seed || _walker != w) return;
    // Si no encontró, espera y vuelve a probar (otro destino).
    if (next != null) {
      w.follow(next);
    } else {
      _retryAt = _clock + 30;
    }
  }
}

// Fuera de la clase: los cierres no deben capturar el controlador.
Future<(TerrainCostMap, ColossusRoute?)> _first(
  PlanetConfig config,
  List<ProtectedZone> zones,
  vm.Vector3 viewer,
) => Isolate.run(() => ColossusPlan.first(config, zones, viewer));

Future<ColossusRoute?> _next(
  TerrainCostMap map,
  vm.Vector3 from,
  int seed,
  int leg,
) => Isolate.run(() => ColossusPlan.next(map, from, seed, leg));

Future<ColossusMeshData> _meshAsync() => Isolate.run(ColossusMeshData.build);
