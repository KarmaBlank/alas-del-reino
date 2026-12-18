import 'package:flutter/foundation.dart';

import 'package:flutter_scene/scene.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../../planet/domain/planet_config.dart';
import '../../planet/domain/terrain_lod.dart';
import '../../planet/domain/terrain_sampler.dart';
import '../../sky/domain/cloud_field.dart';
import '../../sky/presentation/cloud_shadow_params.dart';
import '../data/grass_patch_builder.dart';
import '../data/grass_workers.dart';
import '../../sky/presentation/cel_style.dart';

/// La hierba alrededor del viajero (`grass.md`), por parches finos del
/// terreno (~24 u), en dos versiones:
/// - **cerca** (< [_nearReach]): todas las matas;
/// - **lejos** (< [_farReach]): solo las de rango bajo, las mismas que la
///   cercana deja ver de lejos, así el cambio no se nota.
///
/// Carga suave ("Carga suave" en `grass.md`): hilos fijos arman de a un
/// parche, siempre el más cercano que falta (también donde vas a estar en
/// ~1 s); se sube a la GPU como mucho uno por cuadro, y cada parche nuevo
/// crece desde el suelo en vez de aparecer de golpe.
class GrassRenderer {
  GrassRenderer._(this.config, this._material, this._workers, this._growing)
    : _lod = TerrainLod(
        radius: config.radius,
        maxLevel: config.maxLevel,
        // Parches finos hasta ~115 u del punto pedido.
        splitFactor: 8,
      ),
      _sampler = TerrainSampler(config),
      _freeGrowing = [..._growing];

  static Future<GrassRenderer> create(PlanetConfig config) async {
    Future<PreprocessedMaterial> material() async {
      final m = await loadFmatMaterial('assets/materials/grass.fmat');
      m.parameters
        ..setVec3('wind', CloudField.wind)
        ..setFloat('ground_radius', config.radius)
        ..setFloat('fade_near', 12)
        // Bien antes del borde de cada versión: un parche (~24 u) tiene
        // matas hasta ~15 u más cerca que su centro, y esas tienen que
        // estar ya desvanecidas cuando el parche cambia de versión o se
        // quita.
        ..setFloat('fade_mid', 34)
        ..setFloat('fade_far', 80)
        ..setFloat('far_rank', _farRank);
      return m;
    }

    final workers = await GrassWorkers.start(config);
    return GrassRenderer._(
      config,
      await material(),
      workers,
      // Materiales para los parches que están creciendo (cada uno lleva
      // su propio `appear`); al terminar vuelven al material común.
      [for (var i = 0; i < _growSlots; i++) await material()],
    );
  }

  final PlanetConfig config;
  final PreprocessedMaterial _material;
  final GrassWorkers _workers;

  /// Suelta sus dos hilos (cada carga de planeta arma otro pasto; antes
  /// quedaban vivos con la semilla vieja, `mundos.md` §8.5).
  void dispose() => _workers.dispose();
  final List<PreprocessedMaterial> _growing;
  final List<PreprocessedMaterial> _freeGrowing;
  final TerrainLod _lod;
  final TerrainSampler _sampler;
  final Node root = Node(name: 'grass');

  /// Trozos hechos (null: el parche no tiene hierba).
  final Map<_Piece, Node?> _cache = {};
  Set<_Piece> _shown = {};
  Set<_Piece> _wanted = {};
  final Set<_Piece> _inFlight = {};

  /// Recién hechos, todavía sin mostrar (estos crecen al aparecer).
  final Set<_Piece> _fresh = {};

  /// Llegaron de los hilos y esperan su turno para subir a la GPU.
  final List<_Arrival> _arrived = [];

  /// Parches creciendo: su material y desde cuándo.
  final Map<_Piece, ({PreprocessedMaterial material, double start})> _grow =
      {};
  double _sinceCheck = 0;
  double _clock = 0;
  vm.Vector3 _camera = vm.Vector3.zero();

  /// Hasta dónde (del centro del parche a la cámara) va cada versión.
  static const _nearReach = 46.0;
  static const _farReach = 96.0;

  /// La versión lejana guarda las matas con rango menor a esto.
  static const _farRank = grassFarRank;
  static const _maxNear = 72;
  static const _maxFar = 190;

  /// Pedidos a la vez por hilo (uno armándose y otro esperando).
  static const _perWorker = 2;

  /// Parches que pueden estar creciendo a la vez.
  static const _growSlots = 12;
  static const _boundsPad = 0.3;

  /// Cuánto tarda un parche en crecer (s).
  static const _growTime = 0.7;

  /// Arma la hierba cercana antes de mostrar el mundo (si no, al aparecer
  /// se veía el suelo pelado unos segundos y bajaban los FPS).
  Future<void> load(vm.Vector3 camera) async {
    final above = _above(camera);
    _farOn = above < _farOff;
    _nearOn = above < _nearOff;
    _camera = camera;
    _wanted = _around(camera, camera);
    // Solo las cercanas: las lejanas llegan en los primeros segundos.
    final near = _wanted.where((p) => !p.far).toList();
    final built = await Future.wait([
      for (final p in near) _workers.build(p.key, far: false),
    ]);
    for (var i = 0; i < near.length; i++) {
      _cache[near[i]] = built[i].isEmpty
          ? null
          : (Node(name: 'grass-patch')
              ..addAll([for (final m in built[i]) _part(m)]));
    }
    _show(grow: false);
  }

  /// Ajustes del cel shading (panel de ajustes).
  void applyCel() {
    CelStyle.applyTo(_material);
    for (final m in _growing) {
      CelStyle.applyTo(m);
    }
  }

  /// Las sombras de las nubes también caen sobre la hierba.
  void setClouds(CloudField field) {
    setCloudShadowParams(_material, field);
    for (final m in _growing) {
      setCloudShadowParams(m, field);
    }
  }

  /// [velocity]: hacia dónde y qué tan rápido va el viajero (para tener
  /// lista la hierba donde va a llegar). [wing]: 0..1, el aire de las alas.
  void update({
    required vm.Vector3 camera,
    required vm.Vector3 player,
    required vm.Vector3 velocity,
    required double time,
    required double wing,
    required vm.Vector3 fillColor,
    required vm.Vector3 sunDirection,
    vm.Vector3? sunColor,
    required vm.Vector3 bounceColor,
    required List<vm.Vector4> trail,
    required double dt,
  }) {
    _clock += dt;
    _camera = camera;
    final above = _above(camera);
    // Altura de la cámara sobre el suelo: primero se desvanece (shader) y
    // solo después, con margen, se quitan los parches. Al bajar, se ponen
    // antes de que se empiecen a ver. Sin margen, volando cerca de la
    // altura límite la hierba lejana se prendía y apagaba sin parar.
    if (above > _farOff) _farOn = false;
    if (above < _farOnBelow) _farOn = true;
    if (above > _nearOff) _nearOn = false;
    if (above < _nearOnBelow) _nearOn = true;

    // Dónde alguien toca la hierba: el viajero (empujón 0,4 u, aire de las
    // alas 1,8 u) y su rastro. Fuera de ahí el shader no calcula nada de
    // eso. Con más jugadores se ampliará a una zona por cada uno.
    var reach = wing > 0 ? 1.9 : 0.5;
    for (final t in trail) {
      if (t.w <= 0) continue;
      final d = vm.Vector3(t.x, t.y, t.z).distanceTo(player) + 0.5;
      if (d > reach) reach = d;
    }
    final zone = vm.Vector4(player.x, player.y, player.z, reach);

    void apply(PreprocessedMaterial m) {
      m.parameters
        ..setFloat('time', time)
        ..setVec3('camera', camera)
        ..setVec3('player', player)
        ..setFloat('wing', wing)
        ..setVec3('fill_color', fillColor)
        ..setVec3('sun_dir', sunDirection)
        ..setVec3('sun_color', sunColor ?? vm.Vector3(1, 0.9, 0.72))
        ..setVec3('bounce_color', bounceColor)
        ..setFloat('far_fade', 1 - _smooth(10, 15, above))
        ..setFloat('near_fade', 1 - _smooth(28, 36, above));
      for (var i = 0; i < trail.length && i < 8; i++) {
        m.parameters.setVec4('trail$i', trail[i]);
      }
      m.parameters.setVec4('interact', zone);
    }

    apply(_material);
    for (final g in _grow.values) {
      apply(g.material);
    }
    _growStep();

    // Uno por cuadro a la GPU (subir varios juntos daba tirones).
    if (_arrived.isNotEmpty) {
      final a = _arrived.first;
      // Un pedazo por cuadro; el parche se muestra cuando están todos.
      if (a.parts.isNotEmpty) a.done.add(_part(a.parts.removeAt(0)));
      if (a.parts.isEmpty) {
        _arrived.removeAt(0);
        _cache[a.piece] = a.done.isEmpty
            ? null
            : (Node(name: 'grass-patch')..addAll(a.done));
        _fresh.add(a.piece);
        _show(grow: true);
      }
    }

    _sinceCheck += dt;
    if (_sinceCheck < 0.1) {
      _dispatch();
      return;
    }
    _sinceCheck = 0;
    final wanted = <_Piece>{
      ..._around(camera, camera),
      // Si vas a llegar al suelo pronto, la de allá también (completa).
      if (_nearOn) ...[
        ..._around(player + velocity * 0.6, camera, predicted: true),
        ..._around(player + velocity * 1.2, camera, predicted: true),
      ],
    };
    // Si un parche quedó pedido cerca y lejos a la vez, va el cercano (los
    // dos juntos se ven dobles y titilan al alternar).
    wanted.removeWhere(
      (p) => p.far && wanted.contains(_Piece(p.key, far: false)),
    );
    _wanted = wanted;
    _dispatch();
    _show(grow: true);
  }


  // TEMPORAL: para el registro del vuelo de prueba.
  String get debugStats =>
      'cache=${_cache.length} shown=${_shown.length} wanted=${_wanted.length} '
      'arr=${_arrived.length} fly=${_inFlight.length} grow=${_grow.length} '
      'centers=${_centers.length}';

  /// Mantiene los hilos ocupados con lo más cercano que falta.
  void _dispatch() {
    final room = _workers.workers * _perWorker - _inFlight.length;
    if (room <= 0) return;
    final missing = _wanted
        .where((p) =>
            !_cache.containsKey(p) &&
            !_inFlight.contains(p) &&
            !_arrived.any((a) => a.piece == p))
        .toList();
    if (missing.isEmpty) return;
    // Primero las cercanas (y las completas antes que las lejanas).
    final order = {
      for (final p in missing)
        p: _distance(p.key, _camera) + (p.far ? 40 : 0),
    };
    missing.sort((a, b) => order[a]!.compareTo(order[b]!));
    for (final p in missing.take(room)) {
      _inFlight.add(p);
      _workers.build(p.key, far: p.far).then((parts) {
        _inFlight.remove(p);
        _arrived.add(_Arrival(p, parts));
        // Lo más cercano sube primero (sin cortar uno a medio subir).
        final first = _arrived.first;
        _arrived.sort(
          (a, b) => identical(a, first)
              ? -1
              : identical(b, first)
              ? 1
              : _distance(a.piece.key, _camera)
                    .compareTo(_distance(b.piece.key, _camera)),
        );
        _dispatch();
      });
    }
  }

  Node _part(GrassMesh m) => Node(
          name: 'grass-part',
          // Sin copia en memoria (retainCpuData) y con la caja ya hecha:
          // subir un parche tardaba 8–12 ms del hilo principal.
          mesh: Mesh(
            MeshGeometry.fromArrays(
              positions: m.positions,
              normals: m.normals,
              texCoords: m.uvs,
              colors: m.colors,
              indices: m.indices,
              bounds: m.bounds == null
                  ? null
                  // Con margen: el shader mueve las briznas (viento,
                  // empujón, alas) fuera de la caja medida, y al girar la
                  // cámara se recortaban parches enteros en el borde de la
                  // vista (el pasto "aparecía y desaparecía").
                  : vm.Aabb3.minMax(
                      vm.Vector3(m.bounds![0], m.bounds![1], m.bounds![2]) -
                          vm.Vector3.all(_boundsPad),
                      vm.Vector3(m.bounds![3], m.bounds![4], m.bounds![5]) +
                          vm.Vector3.all(_boundsPad),
                    ),
              retainCpuData: false,
            ),
            _material,
          ),
        )..shadowCastingMode = ShadowCastingMode.off;

  static void _paint(Node? patch, Material m) {
    if (patch == null) return;
    for (final c in patch.children) {
      c.mesh?.primitives.first.material = m;
    }
  }

  /// Avanza el crecimiento; los que terminaron vuelven al material común.
  void _growStep() {
    final done = <_Piece>[];
    _grow.forEach((p, g) {
      final t = ((_clock - g.start) / _growTime).clamp(0.0, 1.0);
      // De −0,25 a 1,25 en rango: primero salen las matas de rango bajo.
      g.material.parameters.setFloat('appear', -0.25 + 1.5 * t);
      if (t >= 1) done.add(p);
    });
    for (final p in done) {
      _release(p);
    }
  }

  void _release(_Piece p) {
    final g = _grow.remove(p);
    if (g == null) return;
    _paint(_cache[p], _material);
    _freeGrowing.add(g.material);
  }

  /// Los trozos que hacen falta alrededor del suelo bajo [point], vistos
  /// desde [camera]. Si [point] está muy alto, ninguno.
  Set<_Piece> _around(
    vm.Vector3 point,
    vm.Vector3 camera, {
    bool predicted = false,
  }) {
    final height = point.length - config.radius;
    if (height - config.maxElevation > _farReach) return {};
    final ground = point.normalized() * config.radius;
    // Qué tan alto sobre el suelo está la cámara: desde arriba la hierba
    // lejana es solo un granulado que cuesta mucho (bajaba a 48 FPS en
    // picada); se deja la cercana y, más arriba, nada.
    final allowFar = _farOn;
    if (!predicted && !_nearOn) return {};
    final out = <_Piece>{};
    for (final k in _lod.leaves(ground)) {
      if (k.level != config.maxLevel) continue;
      if (predicted) {
        // Alrededor de donde vas a llegar, la versión completa.
        final d = (k.centerDirection * config.radius).distanceTo(ground);
        if (d < 24) out.add(_Piece(k, far: false));
        continue;
      }
      final d = _distance(k, camera);
      if (d < _nearReach) {
        out.add(_Piece(k, far: false));
      } else if (d < _farReach && allowFar) {
        out.add(_Piece(k, far: true));
      }
    }
    return out;
  }

  /// Del centro del parche (a la altura del suelo) a la cámara.
  double _distance(PatchKey k, vm.Vector3 camera) =>
      _centers.putIfAbsent(k, () {
        if (_centers.length > 4000) _centers.clear();
        final dir = k.centerDirection;
        return dir *
            (config.radius +
                _sampler.elevation(dir.x, dir.y, dir.z) * config.maxElevation);
      }).distanceTo(camera);

  /// Centro de cada parche a la altura del suelo. Se guarda: calcular la
  /// altura pasa por todos los ruidos del mundo y, hecho cientos de veces
  /// cada 0,1 s en el hilo principal, daba tirones al volar.
  final Map<PatchKey, vm.Vector3> _centers = {};

  double _above(vm.Vector3 camera) {
    final dir = camera.normalized();
    return camera.length -
        (config.radius +
            _sampler.elevation(dir.x, dir.y, dir.z) * config.maxElevation);
  }

  // Con margen (histéresis) para no alternar en el borde.
  bool _farOn = true, _nearOn = true;
  static const _farOnBelow = 15.0, _farOff = 18.0;
  static const _nearOnBelow = 36.0, _nearOff = 40.0;

  static double _smooth(double e0, double e1, double x) {
    final t = ((x - e0) / (e1 - e0)).clamp(0.0, 1.0);
    return t * t * (3 - 2 * t);
  }

  void _show({required bool grow}) {
    // Mientras la versión que toca no está hecha, se deja la otra: nunca un
    // hueco.
    final shown = <_Piece>{};
    for (final p in _wanted) {
      final other = _Piece(p.key, far: !p.far);
      if (_cache.containsKey(p)) {
        shown.add(p);
      } else if (_cache.containsKey(other)) {
        shown.add(other);
      }
    }
    for (final p in _shown.difference(shown)) {
      _release(p);
      final n = _cache[p];
      if (n != null) root.remove(n);
    }
    for (final p in shown.difference(_shown)) {
      final n = _cache[p];
      if (n == null) continue;
      root.add(n);
      // Crece desde el suelo. Si antes estaba la versión lejana, solo
      // crecen las matas que esa no tenía.
      // Solo la primera vez: si ya se vio y vuelve a entrar al alcance, no
      // vuelve a crecer (se veía pasto "cargando" todo el tiempo al volar).
      if (grow && _fresh.remove(p) && _freeGrowing.isNotEmpty) {
        final m = _freeGrowing.removeLast();
        final fromFar = !p.far && _shown.contains(_Piece(p.key, far: true));
        _paint(n, m);
        _grow[p] = (
          material: m,
          start: _clock - (fromFar ? _farRank * _growTime / 1.5 : 0),
        );
        m.parameters.setFloat('appear', -0.25);
      }
    }
    _shown = shown;
    _trim(far: false, max: _maxNear);
    _trim(far: true, max: _maxFar);
  }

  void _trim({required bool far, required int max}) {
    final mine = _cache.keys.where((p) => p.far == far).toList();
    if (mine.length <= max) return;
    final spare = mine.where((p) => !_shown.contains(p)).toList();
    for (final p in spare.take(mine.length - max)) {
      _cache.remove(p);
      _fresh.remove(p);
    }
  }
}

/// Un parche que llegó de los hilos y se va subiendo a la GPU.
class _Arrival {
  _Arrival(this.piece, this.parts);
  final _Piece piece;
  final List<GrassMesh> parts;
  final List<Node> done = [];
}

/// Un parche en su versión cercana o lejana.
@immutable
class _Piece {
  const _Piece(this.key, {required this.far});
  final PatchKey key;
  final bool far;

  @override
  bool operator ==(Object other) =>
      other is _Piece && other.key == key && other.far == far;

  @override
  int get hashCode => Object.hash(key, far);
}

