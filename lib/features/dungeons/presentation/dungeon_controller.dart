import 'dart:math' as math;

import 'package:flutter_scene/scene.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../../../app/render_layers.dart';
import '../../audio/domain/sfx_rules.dart';
import '../../audio/presentation/game_sounds.dart';
import '../../building/domain/pieces.dart';
import '../../camp/domain/local_lights.dart';
import '../../camp/presentation/camp_controller.dart';
import '../../combat/presentation/combat_controller.dart';
import '../../coop/presentation/coop_controller.dart';
import '../../creatures/domain/creature_family.dart';
import '../../creatures/domain/eggs.dart';
import '../../creatures/domain/mount_class.dart';
import '../../creatures/presentation/creature_controller.dart';
import '../../digging/presentation/dig_controller.dart';
import '../../fire/data/fire_meshes.dart';
import '../../fire/presentation/fire_controller.dart';
import '../../loop/data/home_shrine.dart';
import '../../loop/domain/shrine_field.dart';
import '../../scenery/domain/scenery_keepout.dart';
import '../../villages/data/folk_records.dart';
import '../../villages/domain/folk_house.dart';
import '../../villages/presentation/village_controller.dart';
import '../../world/presentation/world_game.dart';
import '../data/dungeon_store.dart';
import '../data/temple_site.dart';
import '../domain/dungeon_field.dart';
import '../domain/temple_plan.dart';
import '../domain/temple_state.dart';

/// Los templos del mundo (`mazmorras.md`): los pone y los saca al andar,
/// baja las losas, prende los braseros, abre la pelea de la guardia y
/// entrega el cofre.
class DungeonController {
  DungeonController({
    required this.game,
    required this.coop,
    required this.camp,
    required this.villages,
    required this.creatures,
    required this.combat,
    required this.fire,
    required DigController dig,
  }) {
    live = this;
    final frame = game.onVillageFrame;
    game.onVillageFrame = (dt) {
      frame?.call(dt);
      final sw = Stopwatch()..start();
      _frame(dt);
      worstFrameUs = math.max(worstFrameUs, sw.elapsedMicroseconds);
    };
    final tags = game.villageTags;
    game.villageTags = () => [...?tags?.call(), ..._tags()];
    final previous = coop.onGame;
    coop.onGame = (from, d) {
      if (!_onGame(d)) previous?.call(from, d);
    };
    camp.lightHooks.add(_lights);
    dig.guards.add(
      (c, r) => _open.values.any((o) => o.near(c, r + 0.5))
          ? 'Piedra antigua: el pico rebota'
          : null,
    );
    fire
      ..igniters.add(_flameAt)
      ..extraSources = _sources;
  }

  static DungeonController? live;

  final WorldGame game;
  final CoopController coop;
  final CampController camp;
  final VillageController villages;
  final CreatureController creatures;
  final CombatController combat;
  final FireController fire;
  final DungeonStore _store = DungeonStore();

  /// Desde dónde se ven y dónde se sacan (u).
  static const seeRange = 1500.0, dropRange = 1700.0;

  /// Segundos que tarda una losa en bajar.
  static const slabTime = 2.4;

  /// Lo más caro de un cuadro desde que se puso en 0 (µs).
  int worstFrameUs = 0;

  int? _seed;
  DungeonField? _field;
  ShrineField? _shrines;
  Set<int> _cleared = {};
  final Map<int, _Temple> _open = {};
  double _clock = 0, _scanAt = 0;
  InstancedMesh? _flames;
  Node? _flameNode;

  vm.Vector3 get _me => game.localState.active.position;

  /// El templo más cercano a [p] (para las fotos).
  DungeonSite? nearest(vm.Vector3 p, double radius) {
    DungeonSite? best;
    var bd = double.infinity;
    for (final s in _field?.near(p, radius) ?? const <DungeonSite>[]) {
      final d = (s.center * s.floor).distanceTo(p);
      if (d < bd) {
        bd = d;
        best = s;
      }
    }
    return best;
  }

  /// El templo [id] ya puesto, y lo que lleva resuelto (para las fotos).
  (TempleSite, TempleState)? debugOpen(int id) =>
      _open[id] == null ? null : (_open[id]!.site, _open[id]!.state);

  void _frame(double dt) {
    final config = game.config, towns = villages.world;
    if (config == null || towns == null) return;
    if (config.seed != _seed) _load(config.seed);
    _clock += dt;
    if (_searching != null) {
      _search();
    } else if (_clock >= _scanAt) {
      _scanAt = _clock + 0.5;
      _scan(config.radius);
    }
    var dark = 0.0;
    final cam = game.cameraPosition;
    for (final t in _open.values) {
      if (!t.near(cam, 0)) continue;
      final l = t.site.local(cam);
      dark = math.max(dark, TemplePlan.dark(l.x, l.z, l.h));
    }
    game.dungeonDark = dark;
    if (_open.isEmpty) return;
    for (final t in _open.values) {
      _step(t, dt);
    }
    _drawFlames();
  }

  void _load(int seed) {
    for (final id in _open.keys.toList()) {
      _close(id);
    }
    _seed = seed;
    _searching = null;
    _cleared = _store.load(seed);
    final sampler = game.flightWorld.sampler;
    final towns = villages.world!, r = game.config!.radius;
    final shrines = _shrines = shrineFieldOf(sampler);
    final start = game.startPoint?.normalized();
    double gap(vm.Vector3 a, vm.Vector3 b) => a.distanceTo(b) * r;
    _field = DungeonField(
      seed: seed,
      seaRadius: r,
      ground: dungeonGround(sampler),
      avoid: (d) =>
          (start != null && gap(d, start) < 400) ||
          towns.villages.any((v) => gap(d, v.direction) < v.clearRadius + 60) ||
          shrines.near(d * r, 80).isNotEmpty,
    );
  }

  /// La celda que se está buscando ([DungeonField.search]).
  Iterator<void>? _searching;

  /// Lo que gasta por cuadro la búsqueda (µs).
  static const searchBudgetUs = 500;

  void _search() {
    final sw = Stopwatch()..start();
    while (_searching!.moveNext()) {
      if (sw.elapsedMicroseconds > searchBudgetUs) return;
    }
    _searching = null;
    _scanAt = _clock;
  }

  /// De a una celda por vuelta, y repartida en cuadros.
  void _scan(double radius) {
    final me = _me, field = _field!;
    for (final (x, y, z) in field.cellsNear(me, seeRange)) {
      if (!field.known(x, y, z)) {
        _searching = field.search(x, y, z).iterator;
        return;
      }
    }
    for (final id in _open.keys.toList()) {
      if (_open[id]!.origin.distanceTo(me) > dropRange) _close(id);
    }
    for (final s in field.near(me, seeRange)) {
      if (_open.containsKey(s.id)) continue;
      final t = _Temple(
        TempleSite(s, radius),
        TempleState(cleared: _cleared.contains(s.id)),
        radius,
      );
      _open[s.id] = t;
      villages.folk.load(t.site.village, seeRange);
      _putClearings();
      return; // de a uno por vuelta
    }
  }

  void _close(int id) {
    final t = _open.remove(id);
    if (t == null) return;
    villages.folk.drop(t.site.village.id);
    for (final s in t.slabs) {
      villages.folk.removeLoose(s.key);
    }
    _putClearings();
    if (_open.isEmpty) _flameNode?.visible = false;
  }

  void _putClearings() => SceneryClearings.put('mazmorras', [
    for (final t in _open.values)
      SceneryKeepout(
        t.site.world((x: TemplePlan.halfWidth, z: -4, h: 0)),
        t.site.world((
          x: TemplePlan.halfWidth,
          z: TemplePlan.halfDepth * 2,
          h: 0,
        )),
        TemplePlan.halfWidth + 3,
      ),
  ]);

  // ── Un cuadro de un templo ─────────────────────────────────────────

  void _step(_Temple t, double dt) {
    final d = t.origin.distanceTo(_me);
    for (final s in t.slabs) {
      _slab(t, s, dt, d);
    }
    if (d > 60) {
      t.room = null;
      return;
    }
    final p = t.site.local(_me);
    final inside =
        p.h > -TemplePlan.podium * TemplePlan.l - 0.5 &&
        p.h < TemplePlan.height * TemplePlan.l;
    t.room = inside ? TemplePlan.roomAt(p.x, p.z) : null;
    if (t.state.cleared) return;
    if (t.room == TempleRoom.guardia) _guard(t);
    if (t.room == TempleRoom.fuego) {
      final torch = fire.torchFlame;
      if (torch != null) _flameAt(torch);
      for (final a in combat.burningArrowTips) {
        _flameAt(a);
      }
    }
  }

  void _slab(_Temple t, _Slab s, double dt, double distance) {
    final want = t.state.open(s.room) ? 1.0 : 0.0;
    final far = distance > 120;
    if (far) {
      if (s.shown) {
        villages.folk.removeLoose(s.key);
        s.shown = false;
      }
      s.down = want;
      return;
    }
    if (s.shown && s.down == want) return;
    if (s.shown && s.down == 0 && want == 1) {
      GameSounds.combat(SfxKind.spellEarth, gain: 0.9, pitch: 0.7);
    }
    s.down = s.shown ? math.min(want, s.down + dt / slabTime) : want;
    s.shown = true;
    // Arranca y frena suave; al final queda bajo el piso.
    final k = s.down * s.down * (3 - 2 * s.down);
    s.built.base.frame.center.setFrom(
      s.home - s.built.base.frame.up * (k * (_Slab.tall + 0.06)),
    );
    villages.folk.putLoose(s.key, s.built, solid: s.down < 0.7);
  }

  // ── La guardia ─────────────────────────────────────────────────────

  void _guard(_Temple t) {
    if (t.state.guardsDown || combat.busy || _clock < t.askAt) return;
    final s = coop.session;
    if (s != null && !s.isHost) {
      // La pelea la lleva el anfitrión. Si no contesta es que no está
      // aquí: la guardia no despierta y se pasa (§5).
      if (t.asked >= 2) {
        _done(t, 'guardia');
        camp.say('La guardia duerme');
        return;
      }
      t
        ..asked += 1
        ..askAt = _clock + 3;
      s.sendGame({'k': 'maz', 'id': t.id, 'a': 'pide'});
      return;
    }
    t.askAt = _clock + 4;
    _wake(t);
  }

  void _wake(_Temple t) {
    if (combat.busy) return;
    final team = _team(t);
    if (team.isEmpty) return _done(t, 'guardia');
    final ok = combat.openDuel(
      id: 'templo:${t.id}',
      center: t.site.world(TemplePlan.middle(TempleRoom.guardia)),
      team: team,
      spots: [for (final g in TemplePlan.guards) t.site.world(g, 0.1)],
      onEnd: (won, _) {
        t.askAt = _clock + 6;
        if (won) _done(t, 'guardia');
      },
    );
    if (ok) {
      coop.session?.sendGame({'k': 'maz', 'id': t.id, 'a': 'va'});
      GameSounds.combat(SfxKind.spellEarth, gain: 0.7, pitch: 1.1);
    }
  }

  /// Dos o tres de tierra, las más fieras que caben por el paso.
  List<({int species, int level, int seed})> _team(_Temple t) {
    final all = [
      for (final s in codexSpecies)
        if (s.implemented &&
            !s.aquatic &&
            s.plan != BodyPlan.bird &&
            s.maxSize < 1.3)
          s,
    ];
    final fierce = [
      for (final s in all)
        if (s.temperament == Temperament.territorial) s,
    ];
    final from = fierce.length >= 3 ? fierce : all;
    if (from.isEmpty) return const [];
    final r = math.Random(t.id * 7919 ^ _seed!);
    final pick = from[r.nextInt(from.length)];
    final far = game.startPoint?.distanceTo(t.origin) ?? 0;
    return [
      for (var i = 0; i < (far > 4000 ? 3 : 2); i++)
        () {
          final seed = r.nextInt(1 << 30);
          return (
            species: pick.number,
            level: WildLevel.of(seed, pick, far),
            seed: seed,
          );
        }(),
    ];
  }

  // ── El fuego ───────────────────────────────────────────────────────

  /// Hasta dónde prende un brasero (u desde su llama).
  static const catchReach = 0.75;

  /// Una llama en [p]: prende el brasero que toque. True si había uno.
  bool _flameAt(vm.Vector3 p) {
    for (final t in _open.values) {
      if (t.state.cleared || !t.near(p, 0)) continue;
      for (final (i, b) in t.braziers.indexed) {
        if (b.distanceToSquared(p) > catchReach * catchReach) continue;
        if (!t.state.fires.contains(i)) _done(t, 'fuego', i);
        return true;
      }
    }
    return false;
  }

  /// Los braseros prendidos también prenden flechas.
  Iterable<vm.Vector3> _sources() sync* {
    for (final t in _open.values) {
      yield* t.burning;
    }
  }

  // ── El cofre ───────────────────────────────────────────────────────

  static const chestReach = 1.2;

  _Temple? get _atChest {
    for (final t in _open.values) {
      if (t.room == TempleRoom.tesoro &&
          !_cleared.contains(t.id) &&
          t.chest.distanceTo(_me) < chestReach) {
        return t;
      }
    }
    return null;
  }

  /// El cofre escondido de las galerías (§2.1): se guarda como −(id + 1).
  _Temple? get _atNook {
    for (final t in _open.values) {
      if (t.room == TempleRoom.galerias &&
          !_cleared.contains(-t.id - 1) &&
          t.nook.distanceTo(_me) < chestReach) {
        return t;
      }
    }
    return null;
  }

  /// La E es del cofre.
  bool get wantsE => _atChest != null || _atNook != null;

  void interact() {
    final t = _atChest;
    if (t == null) {
      final n = _atNook;
      if (n == null) return;
      _cleared.add(-n.id - 1);
      _store.save(_seed!, _cleared);
      GameSounds.combat(SfxKind.spellHeal, gain: 0.6, pitch: 1.4);
      final r = math.Random(n.id * 7907 ^ _seed!);
      camp.receive({'cristal': 1 + r.nextInt(2), 'carbon': 4 + r.nextInt(5)});
      return;
    }
    _done(t, 'cofre');
    _cleared.add(t.id);
    _store.save(_seed!, _cleared);
    GameSounds.combat(SfxKind.spellHeal, gain: 0.8, pitch: 1.2);
    // Un huevo de cualquier parte del mundo y piedras de taller: nada que
    // haga falta para seguir (§4).
    final r = math.Random(t.id * 104729 ^ _seed!);
    final kinds = EggNests.hatchable;
    if (kinds.isNotEmpty) {
      final egg = CreatureEgg(
        kinds[r.nextInt(kinds.length)].number,
        r.nextInt(1 << 31),
      );
      creatures.giveEgg(egg);
      camp.say('Un huevo de ${egg.def.name}');
    }
    final far = game.startPoint?.distanceTo(t.origin) ?? 0;
    camp.receive({
      'cristal': 4 + r.nextInt(3),
      far > 4000 ? 'lingote_hierro' : 'lingote_cobre': 3 + r.nextInt(3),
    });
  }

  // ── Lo que pasó, aquí y en la sala (§5) ────────────────────────────

  void _done(_Temple t, String what, [int i = 0]) {
    if (!_apply(t, what, i)) return;
    coop.session?.sendGame({'k': 'maz', 'id': t.id, 'a': what, 'i': i});
  }

  bool _apply(_Temple t, String what, int i) {
    switch (what) {
      case 'guardia':
        if (t.state.guardsDown) return false;
        t.state.guardsDown = true;
      case 'fuego':
        if (!t.state.light(i)) return false;
        GameSounds.combat(SfxKind.spellFire, gain: 0.7);
      case 'cofre':
        if (t.state.opened) return false;
        t.state.opened = true;
      default:
        return false;
    }
    return true;
  }

  bool _onGame(Map<String, Object?> d) {
    if (d['k'] != 'maz') return false;
    final id = d['id'], what = d['a'], i = d['i'];
    final t = id is num ? _open[id.toInt()] : null;
    if (t == null || what is! String) return true;
    switch (what) {
      case 'pide':
        if ((coop.session?.isHost ?? false) && t.near(_me, 0)) _wake(t);
      case 'va':
        t.asked = 0;
      default:
        _apply(t, what, i is num ? i.toInt() : 0);
    }
    return true;
  }

  // ── Lo que se ve ───────────────────────────────────────────────────

  static const _maxFlames = 64;
  static final _zero = vm.Matrix4.zero();
  static final _up = vm.Vector3(0, 1, 0);
  static final _white = vm.Vector4(1, 0.92, 0.8, 1);

  void _drawFlames() {
    final m = _flames ??= _makeFlames();
    var i = 0;
    for (final t in _open.values) {
      if (t.origin.distanceToSquared(game.cameraPosition) > 200 * 200) continue;
      for (final p in t.burning) {
        if (i >= _maxFlames) break;
        final flick = 0.85 + 0.15 * math.sin(_clock * 11 + i * 1.9);
        // Las de las antorchas, más chicas que las de los braseros.
        final s = t.isTorch(p) ? 0.42 : 1.0;
        m
          ..setInstanceTransform(
            i,
            vm.Matrix4.compose(
              p - t.site.frame.up * (0.12 * s),
              vm.Quaternion.fromTwoVectors(_up, t.site.frame.up),
              vm.Vector3(0.4 * s, 0.55 * flick * s, 0.4 * s),
            ),
          )
          ..setInstanceColor(i, _white);
        i++;
      }
    }
    _flameNode!.visible = i > 0;
    if (i == 0) return;
    for (; i < _maxFlames; i++) {
      m.setInstanceTransform(i, _zero);
    }
  }

  InstancedMesh _makeFlames() {
    final a = FireMeshes.flame();
    final m = InstancedMesh(
      geometry: MeshGeometry.fromArrays(
        positions: a.positions,
        normals: a.normals,
        colors: a.colors,
        indices: a.indices,
        retainCpuData: false,
      ),
      material: UnlitMaterial()
        ..alphaMode = AlphaMode.blend
        ..baseColorFactor = vm.Vector4(1, 1, 1, 1),
    );
    for (var i = 0; i < _maxFlames; i++) {
      m.addInstance(_zero, color: _white);
    }
    game.scene.add(
      _flameNode = Node(name: 'mazmorra-llamas')
        ..addComponent(InstancedMeshComponent(m))
        ..shadowCastingMode = ShadowCastingMode.off
        ..layers = RenderLayers.clouds,
    );
    return m;
  }

  void _lights(LocalLightPicker lights) {
    final cam = game.cameraPosition;
    for (final t in _open.values) {
      if (t.origin.distanceToSquared(cam) > 60 * 60) continue;
      for (final (i, p) in t.burning.indexed) {
        final flick = 0.92 + 0.08 * math.sin(_clock * 5.3 + i * 1.7);
        lights.ask(('brasero', t.id, i))
          ..position.setFrom(p + t.site.frame.up * 0.15)
          ..range = t.isTorch(p) ? 8 : 9
          ..color.setValues(1, 0.62, 0.3)
          ..intensity = (t.isTorch(p) ? 1.7 : 3.2) * flick
          ..weight = 3.2;
      }
    }
  }

  List<NameTag> _tags() {
    final t = _atChest, n = _atNook;
    if (n != null) {
      return [
        (at: n.nook + n.site.frame.up * 0.45, name: 'E  Abrir el cofre', far: 0),
      ];
    }
    if (t == null) return const [];
    return [
      (at: t.chest + t.site.frame.up * 0.45, name: 'E  Abrir el cofre', far: 0),
    ];
  }

  void dispose() {
    for (final id in _open.keys.toList()) {
      _close(id);
    }
    SceneryClearings.put('mazmorras', const []);
    game.dungeonDark = 0;
    final n = _flameNode;
    if (n != null) game.scene.remove(n);
    if (identical(live, this)) live = null;
  }

  /// Los santuarios que se esquivan (para las pruebas).
  ShrineField? get debugShrines => _shrines;
}

class _Temple {
  _Temple(this.site, this.state, double planetRadius)
    : origin = site.frame.center,
      chest = site.world(TemplePlan.chest),
      nook = site.world(TemplePlan.nook(site.site.id)),
      torches = {
        for (final b in TemplePlan.torches(site.site.id))
          site.world(b, TemplePlan.torchFlame),
      },
      braziers = [
        for (final b in TemplePlan.braziers) site.world(b, TemplePlan.flame),
      ],
      lit = [for (final b in TemplePlan.lit) site.world(b, TemplePlan.flame)] {
    slabs = [
      for (final e in TemplePlan.slabs.entries)
        _Slab(this, e.key, e.value, planetRadius),
    ];
  }

  final TempleSite site;
  final TempleState state;
  final vm.Vector3 origin, chest, nook;

  /// Las antorchas de pie (por identidad: las mismas de [burning]).
  final Set<vm.Vector3> torches;
  bool isTorch(vm.Vector3 p) => torches.contains(p);
  final List<vm.Vector3> braziers, lit;
  late final List<_Slab> slabs;
  TempleRoom? room;
  double askAt = 0;
  int asked = 0;

  int get id => site.site.id;

  /// Las llamas encendidas: las del atrio y las que ya prendieron.
  Iterable<vm.Vector3> get burning => lit.followedBy(torches).followedBy([
    for (final (i, b) in braziers.indexed)
      if (state.cleared || state.fires.contains(i)) b,
  ]);

  /// Si [p] cae en la huella (con [margin]).
  bool near(vm.Vector3 p, double margin) {
    if (origin.distanceToSquared(p) > 60 * 60) return false;
    final l = site.local(p);
    return l.x > -margin &&
        l.x < TemplePlan.halfWidth * 2 + margin &&
        l.z > -margin &&
        l.z < TemplePlan.halfDepth * 2 + margin;
  }
}

class _Slab {
  _Slab(_Temple t, this.room, int row, double planetRadius)
    : key = ('losa', t.id, room.index),
      built = FolkBuilt(
        t.site.village,
        100 + room.index,
        FolkPlan(
          u: 0,
          v: 0,
          yaw: t.site.site.yaw,
          h0: t.site.site.floor - planetRadius,
          pieces: [
            for (var i = TemplePlan.gapFrom; i < TemplePlan.gapTo; i++)
              for (var k = 0; k < TemplePlan.gapLevels; k++)
                (
                  type: Pieces.paredPiedra,
                  x: (i + 0.5) * TemplePlan.c - TemplePlan.halfWidth,
                  z: row * TemplePlan.c - TemplePlan.halfDepth,
                  h: k * TemplePlan.l,
                  yaw: 0.0,
                ),
          ],
        ),
        planetRadius,
      ) {
    home = built.base.frame.center.clone();
  }

  static const tall = TemplePlan.gapLevels * TemplePlan.l;
  final TempleRoom room;
  final Object key;
  final FolkBuilt built;
  late final vm.Vector3 home;
  double down = 0;
  bool shown = false;
}
