// Cocinar con las manos en la fogata (`pesca_y_cocina.md` §6.3, §6.4).

import 'dart:math' as math;

import 'package:flutter_scene/scene.dart' hide ParticleSystem;
import 'package:vector_math/vector_math.dart' as vm;

import '../../audio/domain/sfx_rules.dart';
import '../../audio/presentation/game_sounds.dart';
import '../../camp/presentation/camp_controller.dart';
import '../../fishing/domain/fish_catalog.dart';
import '../../inventory/domain/inventory.dart';
import '../../inventory/domain/item_catalog.dart';
import '../../resources/domain/world_changes.dart';
import '../../resources/presentation/particles.dart';
import '../../world/presentation/world_game.dart';
import '../domain/cooking.dart';
import '../domain/skewer.dart';
import '../domain/stew_pot.dart';
import 'cooking_view.dart';

/// Lo que hay sobre una fogata: la brocheta o la olla (una a la vez).
class _Station {
  _Station(this.fire) {
    root
      ..position = fire.position
      ..rotation = _orient(fire.up, fire.yaw);
  }

  final PlacedRecord fire;
  final Node root = Node(name: 'cocina');
  Skewer? skewer;
  SkewerView? skewerView;
  StewPot? pot;
  PotView? potView;
  double dripT = 0, smokeT = 0, steamT = 0, sparkAt = -1;
  final vm.Vector3 sparkPos = vm.Vector3.zero();

  bool get empty => skewer == null && pot == null;

  vm.Vector3 world(vm.Vector3 local) =>
      fire.position + root.rotation.rotated(local);
}

/// Algo que cae de la mano a la olla.
class _Fall {
  _Fall(this.node, this.item, this.from, this.station);
  final Node node;
  final String item;
  final vm.Vector3 from;
  final _Station station;
  double t = 0;
}

vm.Quaternion _orient(vm.Vector3 up, double yaw) {
  final y = vm.Vector3(0, 1, 0);
  final q = vm.Quaternion.fromTwoVectors(y, up.normalized());
  return q * vm.Quaternion.axisAngle(y, yaw);
}

/// La cocina de las fogatas: brocheta que se gira y olla donde se echa y
/// se revuelve. Todo local de cada jugador (no viaja en el coop).
class CookingController {
  CookingController(this.game, this.camp) {
    game.scene.add(root);
  }

  final WorldGame game;
  final CampController camp;
  final Node root = Node(name: 'cocinas');
  final Map<int, _Station> _stations = {};
  final List<_Fall> _falls = [];
  double _clock = 0;

  /// La fogata en la que estás cocinando (cerca y de frente), o null.
  _Station? _here;

  /// Hasta dónde se cocina (u del cuerpo a la fogata).
  static const reach = 0.42;

  /// Más lejos que esto no se emiten partículas.
  static const fxRange = 25.0;

  void dispose() {
    root.parent?.remove(root);
  }

  // ── Cuadro ─────────────────────────────────────────────────────────

  void frame(double dt) {
    _clock += dt;
    _here = _findHere();
    // Fogatas que ya no están: lo de arriba vuelve (la olla a la mochila).
    _stations.removeWhere((id, s) {
      if (camp.placedById(id) != null) return false;
      if (s.pot != null) camp.receive({Items.olla: 1});
      root.remove(s.root);
      return true;
    });
    final cam = game.cameraPosition;
    final particles = camp.campView?.particles;
    for (final s in _stations.values) {
      final near = s.fire.position.distanceTo(cam) < fxRange;
      final sk = s.skewer;
      if (sk != null) {
        sk.step(dt);
        s.skewerView!.update(sk);
        if (near && particles != null) _skewerFx(s, sk, dt, particles);
      }
      final pot = s.pot;
      if (pot != null) {
        pot.step(dt);
        s.potView!.update(pot, _clock);
        if (near && particles != null) _potFx(s, pot, dt, particles);
      }
    }
    _stepFalls(dt);
  }

  _Station? _findHere() {
    if (!camp.freeOnFoot) return null;
    final me = game.localState.rider.position;
    PlacedRecord? best;
    var bestD = reach;
    for (final p in camp.placed) {
      if (p.type != Items.fogata) continue;
      final d = p.position.distanceTo(me);
      if (d < bestD) {
        best = p;
        bestD = d;
      }
    }
    if (best == null) return null;
    return _stations[best.id] ?? _Station(best);
  }

  _Station _keep(_Station s) {
    if (!_stations.containsKey(s.fire.id)) {
      _stations[s.fire.id] = s;
      root.add(s.root);
    }
    return s;
  }

  // ── Partículas y sonido ───────────────────────────────────────────

  void _skewerFx(_Station s, Skewer sk, double dt, ParticleSystem particles) {
    final up = s.fire.up;
    final sizzle = sk.sizzle;
    // Gotas de grasa: más cuanto más se dora la cara de abajo.
    s.dripT += dt * (0.4 + 2.6 * sizzle.clamp(0.0, 1.2));
    if (s.dripT >= 1) {
      s.dripT = 0;
      final local = s.skewerView!.dripPoint(math.sin(_clock * 7.3));
      particles.drip(s.world(local), up);
      // Cae en las brasas y salta en chispas.
      s.sparkAt = _clock + 0.18;
      s.sparkPos.setFrom(s.world(vm.Vector3(local.x, 0.02, local.z)));
    }
    if (s.sparkAt > 0 && _clock >= s.sparkAt) {
      s.sparkAt = -1;
      for (var k = 0; k < 3; k++) {
        particles.spark(s.sparkPos, up, 0.8);
      }
      // El chisporroteo de la grasa en las brasas (`audio.md` §10).
      if (s.fire.position.distanceTo(game.cameraPosition) < 3) {
        GameSounds.play(SfxEvent(SfxKind.spellFire,
            gain: 0.08 + 0.06 * sizzle.clamp(0.0, 1.0),
            pitch: 1.6 + 0.3 * math.sin(_clock * 13)));
      }
    }
    // Humo: blanco al dorarse, oscuro si se quema.
    final burnt = ((sk.most - Skewer.perfectHi) /
            (Skewer.burntAt - Skewer.perfectHi))
        .clamp(0.0, 1.0);
    s.smokeT += dt * (0.8 + 3 * sizzle.clamp(0.0, 1.0) + 4 * burnt);
    if (s.smokeT >= 1) {
      s.smokeT = 0;
      particles.vapor(s.world(vm.Vector3(0, SkewerView.height + 0.012, 0)), up,
          strength: 0.5 + 0.5 * burnt, dark: burnt);
    }
  }

  void _potFx(_Station s, StewPot pot, double dt, ParticleSystem particles) {
    if (pot.isEmpty) return;
    final up = s.fire.up;
    s.steamT += dt * (2 + 14 * pot.steam);
    if (s.steamT >= 1) {
      s.steamT = 0;
      final a = _clock * 2.1;
      final off = vm.Vector3(math.cos(a), 0, math.sin(a)) *
          (PotView.potRadius * 0.5);
      final stuck = (pot.stuck / StewPot.burntStuck).clamp(0.0, 1.0);
      particles.vapor(s.world(PotView.surface + off), up,
          strength: 0.4 + 0.6 * pot.steam, dark: stuck * 0.7);
    }
  }

  // ── Entradas ──────────────────────────────────────────────────────

  /// Clic (`pesca_y_cocina.md` §6.3, §6.4). true si lo usó.
  bool use(ItemStack? hand) {
    final s = _here;
    if (s == null) return false;
    final id = hand?.id;
    final sk = s.skewer;
    if (sk != null) return _takeSkewer(s, sk);
    final pot = s.pot;
    if (pot != null) {
      if (id != null && _potIngredient(id)) return _drop(s, pot, id);
      // Con un plato en la mano y la olla vacía, se come (no se sirve).
      if (id != null && pot.isEmpty && Dishes.ofItem(id) != null) return false;
      return _serve(s, pot);
    }
    if (id == Items.olla) return _hangPot(s);
    if (id != null && _skewerFood(id)) return _skewerOn(s, id);
    return false;
  }

  /// E: un cuarto de vuelta a la brocheta o una revuelta a la olla.
  bool interact() {
    final s = _here;
    if (s == null) return false;
    if (s.skewer != null) {
      s.skewer!.quarterTurn();
      return true;
    }
    if (s.pot != null && !s.pot!.isEmpty) {
      s.pot!.stir();
      return true;
    }
    return false;
  }

  /// Rueda: gira la brocheta o revuelve.
  bool wheel(double steps) {
    final s = _here;
    if (s == null) return false;
    if (s.skewer != null) {
      s.skewer!.turn(steps * math.pi / 4);
      return true;
    }
    if (s.pot != null && !s.pot!.isEmpty) {
      s.pot!.stir(steps.abs() * math.pi / 3);
      return true;
    }
    return false;
  }

  /// Clic derecho: saca la brocheta aunque esté cruda, o descuelga la
  /// olla vacía.
  bool cancel() {
    final s = _here;
    if (s == null) return false;
    final sk = s.skewer;
    if (sk != null) {
      if (sk.grade == DishGrade.raw) {
        camp.receive({sk.food: 1});
        _clearSkewer(s);
        camp.say('Lo sacas crudo');
        return true;
      }
      return _takeSkewer(s, sk);
    }
    final pot = s.pot;
    if (pot != null) {
      if (!pot.isEmpty) {
        camp.say('Sirve la olla antes de descolgarla');
        return true;
      }
      s.root.remove(s.potView!.root);
      s.pot = null;
      s.potView = null;
      camp.receive({Items.olla: 1});
      return true;
    }
    return false;
  }

  // ── Brocheta ──────────────────────────────────────────────────────

  static bool _skewerFood(String id) =>
      id == Items.carne ||
      FishCatalog.isFish(id) ||
      Dishes.forSkewer(id, isFish: false) != null;

  bool _skewerOn(_Station s, String food) {
    if (camp.inventory.count(Items.palo) <= 0) {
      camp.say('Necesitas un palo para ensartarlo');
      return true;
    }
    final dish = Dishes.forSkewer(food, isFish: FishCatalog.isFish(food));
    if (dish == null) return false;
    camp.spend({food: 1, Items.palo: 1});
    _keep(s);
    final sk = Skewer(food, dish);
    final v = SkewerView(
        fish: FishCatalog.isFish(food), rawColor: Dishes.rawColorOf(food));
    s
      ..skewer = sk
      ..skewerView = v;
    s.root.add(v.root);
    v.update(sk);
    camp.say('Gíralo con la rueda o E para que se dore parejo');
    return true;
  }

  bool _takeSkewer(_Station s, Skewer sk) {
    final g = sk.grade;
    if (g == DishGrade.raw) {
      camp.say('Todavía está crudo de un lado');
      return true;
    }
    final item = sk.dish.idFor(g);
    camp.receive({item: 1});
    camp.say(switch (g) {
      DishGrade.fine => '¡En su punto! ${Items.of(item).name}',
      DishGrade.burnt => 'Se quemó un poco: ${Items.of(item).name}',
      _ => Items.of(item).name,
    });
    _clearSkewer(s);
    return true;
  }

  void _clearSkewer(_Station s) {
    if (s.skewerView != null) s.root.remove(s.skewerView!.root);
    s
      ..skewer = null
      ..skewerView = null;
  }

  // ── Olla ──────────────────────────────────────────────────────────

  static bool _potIngredient(String id) =>
      FishCatalog.isFish(id) || Dishes.potIngredient(id);

  bool _hangPot(_Station s) {
    camp.spend({Items.olla: 1});
    _keep(s);
    final v = PotView();
    s
      ..pot = StewPot(isFish: FishCatalog.isFish)
      ..potView = v;
    s.root.add(v.root);
    v.update(s.pot!, _clock);
    camp.say('Echa los ingredientes de a uno con clic');
    return true;
  }

  bool _drop(_Station s, StewPot pot, String id) {
    if (pot.full) {
      camp.say('La olla está llena');
      return true;
    }
    camp.spend({id: 1});
    // Cae de la mano a la olla: entra al tocar el caldo.
    final c = PotView.colorOf(id);
    final node = Node(
        name: 'cae',
        mesh: Mesh(SphereGeometry(radius: 0.004, segments: 6, rings: 4),
            PhysicallyBasedMaterial()
              ..baseColorFactor = vm.Vector4(c.x, c.y, c.z, 1)))
      ..shadowCastingMode = ShadowCastingMode.off;
    final from = game.cameraPosition +
        game.cameraLook * 0.09 -
        s.fire.up * 0.025;
    root.add(node);
    _falls.add(_Fall(node, id, from, s));
    return true;
  }

  static const _fallTime = 0.45;

  void _stepFalls(double dt) {
    _falls.removeWhere((f) {
      f.t += dt;
      final s = f.station;
      final to = s.world(PotView.surface);
      final k = (f.t / _fallTime).clamp(0.0, 1.0);
      final p = f.from + (to - f.from) * k + s.fire.up * (0.04 * k * (1 - k));
      f.node.position = p;
      if (k < 1) return false;
      root.remove(f.node);
      final pot = s.pot;
      if (pot != null && pot.add(f.item)) {
        GameSounds.play(const SfxEvent(SfxKind.fishPlop, gain: 0.35, bright: 0.4));
        camp.campView?.particles
            .chips(to, s.fire.up, s.fire.up, color: vm.Vector3(0.7, 0.8, 0.85), count: 5, speed: 0.25, size: 0.5);
      } else {
        camp.receive({f.item: 1});
      }
      return true;
    });
  }

  bool _serve(_Station s, StewPot pot) {
    if (pot.isEmpty) {
      camp.say('Echa algo a la olla');
      return true;
    }
    final dish = pot.recipe;
    if (dish == null) {
      final need = pot.missing;
      camp.say(need.isEmpty
          ? 'Eso no da ningún plato'
          : 'Falta: ${need.entries.map((e) => '${e.value} ${_name(e.key)}').join(', ')}');
      return true;
    }
    final g = pot.grade;
    if (g == DishGrade.raw) {
      camp.say('Todavía no está listo: revuelve y espera el vapor');
      return true;
    }
    final item = dish.idFor(g);
    camp.receive({item: 1});
    camp.say(switch (g) {
      DishGrade.fine => '¡En su punto! ${Items.of(item).name}',
      DishGrade.burnt => 'Se pegó: ${Items.of(item).name}',
      _ => Items.of(item).name,
    });
    pot.clear();
    return true;
  }

  static String _name(String key) => key == Dishes.fishTag
      ? 'pez'
      : Items.of(key).name.toLowerCase();

  // ── Aviso ─────────────────────────────────────────────────────────

  /// El aviso junto a la fogata (lo pide `CampController.promptFirst`
  /// antes de armar el suyo, así no se pisan).
  String? prompt() {
    final s = _here;
    if (s == null) return null;
    final hand = camp.inHand?.id;
    final sk = s.skewer;
    final pot = s.pot;
    String? text;
    if (sk != null) {
      final d = donenessLabel(sk.doneness);
      text = 'Rueda o E  Girar  ·  Clic  Sacar  ($d)';
    } else if (pot != null) {
      if (hand != null && _potIngredient(hand)) {
        text = 'Clic  Echar ${Items.of(hand).name.toLowerCase()}';
      } else if (pot.isEmpty) {
        text = 'Ten un ingrediente en la mano  ·  Clic derecho  Descolgar';
      } else {
        final ready = pot.recipe != null && pot.cook >= StewPot.readyAt;
        text = 'Rueda o E  Revolver  ·  Clic  ${ready ? 'Servir' : 'Probar'}';
      }
    } else if (hand == Items.olla) {
      text = 'Clic  Colgar la olla';
    } else if (hand != null && _skewerFood(hand)) {
      text = 'Clic  Ensartar y poner al fuego';
    }
    return text;
  }

  // ── Fotos ─────────────────────────────────────────────────────────

  /// Solo fotos: la brocheta o la olla de la fogata [id].
  Skewer? skewerAt(int id) => _stations[id]?.skewer;
  StewPot? potAt(int id) => _stations[id]?.pot;

  /// Solo fotos: pone [food] al fuego sin gastar nada.
  void debugSkewer(PlacedRecord fire, String food) {
    final s = _keep(_stations[fire.id] ?? _Station(fire));
    _clearSkewer(s);
    final dish = Dishes.forSkewer(food, isFish: FishCatalog.isFish(food))!;
    final v = SkewerView(
        fish: FishCatalog.isFish(food), rawColor: Dishes.rawColorOf(food));
    s
      ..skewer = Skewer(food, dish)
      ..skewerView = v;
    s.root.add(v.root);
    v.update(s.skewer!);
  }

  /// Solo fotos: cuelga una olla con [items].
  void debugPot(PlacedRecord fire, List<String> items) {
    final s = _keep(_stations[fire.id] ?? _Station(fire));
    if (s.pot == null) {
      final v = PotView();
      s
        ..pot = StewPot(isFish: FishCatalog.isFish)
        ..potView = v;
      s.root.add(v.root);
    }
    for (final i in items) {
      s.pot!.add(i);
    }
  }
}
