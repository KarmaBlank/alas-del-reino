import 'package:vector_math/vector_math.dart' as vm;

import '../../camp/presentation/camp_controller.dart';
import '../../inventory/domain/inventory.dart';
import '../../inventory/domain/item_catalog.dart';
import '../../planet/domain/biome.dart';
import '../../world/presentation/world_game.dart';
import '../domain/fire_field.dart';
import 'fire_view.dart';

/// El fuego en el mundo (`fuego.md`): el campo de celdas, lo que arde en
/// cada punto (bioma, árboles, agua y bases) y su vista. Avanza con el
/// cuadro del campamento.
///
/// Coop (`fuego.md` §6): manda el anfitrión. Él simula y manda lo que
/// prende y se apaga (`f8fuego`); el invitado solo lo aplica y le pide
/// prender (`f8prende`). Se guarda con el mundo y viaja en `f3mundo`.
class FireController {
  /// El de la partida que se ve (para las fotos).
  static FireController? live;

  FireController(this.game, this.camp) {
    live = this;
    game.scene.add(view.root);
    camp.frameHooks.add(_frame);
    final prev = camp.coop.onGame;
    camp.coop.onGame = (from, data) {
      if (!_onGame(from, data)) prev?.call(from, data);
    };
    camp.worldExtra('fuego', save: () => _field?.toJson(), load: _load);
    // Clic con la antorcha prendida mirando al pasto cercano: lo prende
    // (§5).
    final prevUse = camp.onUse;
    camp.onUse = (hand) => _torchUse(hand) || (prevUse?.call(hand) ?? false);
  }

  /// Dónde va la llama de la antorcha prendida en el mundo (null: no
  /// hay). Se estima desde el cuerpo: la de la vista en 1.ª persona está
  /// achicada cerca de la cámara (`combate.md` §18.27).
  vm.Vector3? get torchFlame {
    if (!camp.torchLit) return null;
    final r = game.localState.rider;
    final up = r.position.normalized();
    var f = r.forward - up * r.forward.dot(up);
    if (f.length2 < 1e-8) return null;
    f = f.normalized();
    return r.position + up * torchHeight + f * torchReach;
  }

  /// La llama sobre el centro del cuerpo y adelante (u).
  static const torchHeight = 0.3, torchReach = 0.2;

  /// Cuánto lleva la antorcha tocando un árbol (s) y cuánto hace falta.
  double _torchTouch = 0;
  static const torchCatch = 0.6;

  /// Hasta dónde llega la antorcha al pasto con el clic (u desde el
  /// cuerpo) y cuánto hay que mirar hacia abajo (rad).
  static const torchGround = 0.6, torchLookDown = 0.45;

  bool _torchUse(ItemStack? hand) {
    if (hand?.id != Items.antorcha || !camp.torchLit) return false;
    if (game.lookPitch < torchLookDown) return false;
    final r = game.localState.rider;
    final up = r.position.normalized();
    var f = game.cameraHeading - up * game.cameraHeading.dot(up);
    if (f.length2 < 1e-8) return false;
    f = f.normalized();
    return ignite(r.position + f * torchGround);
  }

  /// La antorcha que toca un árbol lo prende al rato (§5).
  void _torchTrees(double dt) {
    final t = torchFlame;
    final hit = t == null
        ? null
        : game.flightWorld.obstacles.touching(t, FireField.torchRadius);
    if (hit == null || hit.rock || hit.key is Record) {
      _torchTouch = 0;
      return;
    }
    _torchTouch += dt;
    if (_torchTouch < torchCatch) return;
    _torchTouch = -3;
    ignite(t!);
  }

  final WorldGame game;
  final CampController camp;
  final FireView view = FireView();

  /// El suelo protegido (bases y su margen, `fuego.md` §4): no arde.
  bool Function(vm.Vector3 p)? protectedAt;

  /// La lluvia (0–1) en un punto del mundo (`clima.md`).
  double Function(vm.Vector3 p)? rainAt;

  /// Las puntas de las flechas encendidas en vuelo (las pone el combate).
  Iterable<vm.Vector3> Function()? burningArrows;

  FireField? _field;
  int? _seed;
  double _time = 0;

  /// El campo (null hasta que hay planeta).
  FireField? get field => _field;

  static const _fogata = 0.35;

  /// Cuánto más allá del radio de una base no entra el fuego (u, §4).
  static const baseMargin = 2.0;

  /// Lo guardado que llegó antes que el planeta.
  Map<String, Object?>? _pending;

  void _load(Object? json) {
    final j = (json as Map?)?.cast<String, Object?>();
    final f = _field;
    if (f == null) {
      _pending = j;
      return;
    }
    if (j == null) {
      f.reset();
    } else {
      f.loadJson(j);
    }
  }

  bool get _guest {
    final s = camp.coop.session;
    return s != null && !s.isHost;
  }

  void _frame(double dt) {
    _time += dt;
    final seed = game.planetSeed;
    if (seed == null) return;
    if (_seed != seed) {
      _seed = seed;
      _field = FireField(seed: seed, fuelAt: _fuelAt, toGround: _toGround);
      final p = _pending;
      _pending = null;
      if (p != null) _field!.loadJson(p);
    }
    final f = _field!;
    f.follower = _guest;
    _torchTrees(dt);
    _send(f);
    final arrows = burningArrows?.call() ?? const <vm.Vector3>[];
    if (!f.active && f.burned.isEmpty && arrows.isEmpty) {
      f.update(dt);
      if (view.draws > 0) view.update(f, arrows, _time);
      return;
    }
    final at = f.burning.isEmpty
        ? game.cameraPosition
        : f.burning.values.first.center;
    f.update(dt, rain: rainAt?.call(at) ?? 0);
    view.update(f, arrows, _time);
  }

  /// La lluvia donde cae algo.
  double rainNear(vm.Vector3 p) => rainAt?.call(p) ?? 0;

  /// Quien se prende antes que el suelo (los braseros de un templo,
  /// `mazmorras.md` §2) y las llamas fijas que prenden flechas.
  final List<bool Function(vm.Vector3 p)> igniters = [];
  Iterable<vm.Vector3> Function()? extraSources;

  /// Prende el suelo en [p] (una flecha encendida que cae). true si
  /// prendió algo. El invitado se lo pide al anfitrión y dice que sí si
  /// aquí hay qué arda.
  bool ignite(vm.Vector3 p) {
    for (final f in igniters) {
      if (f(p)) return true;
    }
    final f = _field;
    if (f == null) return false;
    final s = camp.coop.session;
    if (s != null && !s.isHost) {
      final rain = rainNear(p);
      if (rain >= FireField.rainDouses) return false;
      final g = _toGround(p.clone());
      if (_fuelAt(g) == FireFuel.none) return false;
      s.sendGame({'k': 'f8prende', 'p': [p.x, p.y, p.z]});
      return true;
    }
    final lit = f.ignite(p, rain: rainNear(p));
    if (lit) _send(f);
    return lit;
  }

  /// Las celdas de árbol que arden (clave → centro): al apagarse, el
  /// árbol se quema (§7.1).
  final Map<int, vm.Vector3> _treeCells = {};

  /// El anfitrión manda lo que cambió (y marca el mundo para guardar).
  void _send(FireField f) {
    if (f.follower) return;
    final e = f.takeEvents();
    if (e.isEmpty) return;
    for (final burnt in FireField.treesBurnt(e, _treeCells)) {
      camp.burnTreeNear(burnt);
    }
    camp.markWorldDirty();
    camp.coop.session?.sendGame({'k': 'f8fuego', 's': f.step, 'e': e});
  }

  bool _onGame(int from, Map<String, Object?> d) {
    final k = d['k'];
    if (k is! String || !k.startsWith('f8')) return false;
    final s = camp.coop.session;
    final f = _field;
    if (s == null || f == null) return true;
    switch (k) {
      case 'f8prende':
        if (!s.isHost) return true;
        final p = (d['p'] as List?)?.cast<num>();
        if (p == null || p.length < 3) return true;
        ignite(vm.Vector3(
            p[0].toDouble(), p[1].toDouble(), p[2].toDouble()));
      case 'f8fuego':
        if (s.isHost) return true;
        f.applyEvents((d['e'] as List?) ?? const [],
            (d['s'] as num?)?.toInt() ?? f.step);
    }
    return true;
  }

  /// Lo que prende las flechas a ≤ [r] de [p]: las fogatas colocadas,
  /// la antorcha prendida y las celdas que arden (`fuego.md` §5).
  List<({vm.Vector3 center, double radius})> sourcesNear(
      vm.Vector3 p, double r) {
    final out = <({vm.Vector3 center, double radius})>[];
    final t = torchFlame;
    if (t != null && t.distanceToSquared(p) <= r * r) {
      out.add((center: t, radius: FireField.torchRadius));
    }
    for (final c in camp.placed) {
      if (c.type != Items.fogata) continue;
      if (c.position.distanceToSquared(p) > r * r) continue;
      out.add((center: c.position + c.up * 0.1, radius: _fogata));
    }
    for (final s in extraSources?.call() ?? const <vm.Vector3>[]) {
      if (s.distanceToSquared(p) <= r * r) {
        out.add((center: s, radius: _fogata));
      }
    }
    final f = _field;
    if (f != null) {
      for (final s in f.sources) {
        if (s.center.distanceToSquared(p) <= r * r) out.add(s);
      }
    }
    return out;
  }

  vm.Vector3 _toGround(vm.Vector3 p) {
    final d = p.normalized();
    return d..scale(game.flightWorld.surfaceRadius(d));
  }

  /// Qué arde en el punto del suelo [g] (`fuego.md` §1 y §4).
  FireFuel _fuelAt(vm.Vector3 g) {
    if (protectedAt?.call(g) ?? false) return FireFuel.none;
    final w = game.flightWorld;
    final up = g.normalized();
    // Bajo el mar no arde (el fuego no cruza el agua).
    if (w.isWater(up) && w.seaRadius > g.length - 0.05) return FireFuel.none;
    // Un árbol en la celda: madera y hojas. Lo construido no arde.
    final hit = w.obstacles.touching(g + up * 0.3, FireField.cell * 0.55);
    if (hit != null) {
      if (hit.key is Record || hit.rock) return FireFuel.none;
      return FireFuel.tree;
    }
    // El muestreador pide la dirección (unitaria), no el punto: con el
    // punto el bioma salía cualquiera y el pasto no prendía nunca.
    return fuelOfBiome(w.sampler.sample(up.x, up.y, up.z).biome);
  }

  /// Lo que arde en cada bioma, sin árboles (`fuego.md` §1).
  static FireFuel fuelOfBiome(Biome b) => switch (b) {
        Biome.meadow ||
        Biome.forest ||
        Biome.coldForest ||
        Biome.tundra ||
        Biome.hills =>
          FireFuel.grass,
        Biome.dryGrass || Biome.plateau => FireFuel.dryGrass,
        _ => FireFuel.none,
      };
}
