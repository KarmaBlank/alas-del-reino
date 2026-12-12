import 'dart:async';
import 'dart:io';
import 'dart:math' as math;

import 'package:vector_math/vector_math.dart' as vm;

import '../../camp/presentation/camp_controller.dart';
import '../../creatures/domain/creature_family.dart';
import '../../creatures/presentation/creature_controller.dart';
import '../../flight/domain/flight_state.dart';
import '../../flight/domain/flight_world.dart';
import '../../fishing/domain/fish_catalog.dart';
import '../../inventory/domain/inventory.dart';
import '../../inventory/domain/item_catalog.dart';
import 'combat_controller.dart';

/// `--foto-comida-clic <carpeta>` (`criaturas.md` §17.10.4): el clic con
/// comida en la mano y una salvaje al lado, por el camino de verdad de la
/// página (combate y, si no lo toma, lo de la mano). Primero bayas a una
/// de tierra en un llano; después un pez a una acuática, nadando a su
/// lado. Mide la confianza antes y después, que no empiece una pelea y
/// que se gaste una. Cada vista va a `estado.txt` y lo medido a
/// `medidas.txt`.
class ComidaClicPhoto {
  ComidaClicPhoto._(this.dir);

  final String dir;

  /// Carpeta de las fotos (null: apagado). La pone `main.dart`.
  static String? on;

  /// La de tierra: el Colafarol (#13), curiosa, le encantan las bayas.
  static const landSpecies = 13;

  /// El pez que se le da a la acuática (el objeto, `pez_trucha`).
  static final fish = FishCatalog.all.first.itemId;

  /// Arranca el recorrido con su propio reloj.
  static void start() {
    final d = on;
    if (d == null) return;
    final run = ComidaClicPhoto._(d);
    var last = DateTime.now();
    Timer.periodic(const Duration(milliseconds: 16), (t) {
      final now = DateTime.now();
      final dt = now.difference(last).inMicroseconds / 1e6;
      last = now;
      if (!run._tick(dt.clamp(0.0, 0.1))) t.cancel();
    });
  }

  double _clock = 0, _at = 0, _wait = 0, _waitLog = 0;
  int _phase = 0;
  vm.Vector3? _eye, _look, _spot, _dir;
  void Function(double dt)? _hook;
  String? _key;
  double _before = 0;
  int _countBefore = 0;
  int _ok = 0;

  bool _tick(double dt) {
    _wait += dt;
    final cc = CreatureController.live;
    final camp = CampController.live;
    final combat = CombatController.live;
    if (cc == null || camp == null || combat == null) {
      return _waiting('sin controladores');
    }
    final game = cc.game;
    if (!game.loadTimes.containsKey('shaders')) {
      return _waiting('sombreadores sin cargar');
    }
    _clock += dt;
    if (_hook == null || !identical(game.onBuildFrame, _hook)) {
      final previous = game.onBuildFrame;
      _hook = (dt) {
        previous?.call(dt);
        if (_eye != null) {
          game.followOverride(_eye, (_look! - _eye!)..normalize(), 1);
        }
      };
      game.onBuildFrame = _hook;
    }
    final w = game.flightWorld;
    final r = game.localState.rider;
    final key = _key;
    final wild = key == null ? null : cc.debugWild(key);
    if (key != null && wild == null) return _fail('La salvaje se fue.');
    if (wild != null) _frame(r, wild.center, water: _phase >= 10);
    switch (_phase) {
      case 0:
        if (_clock < 12) return true;
        if (game.localState.mounted) return _waiting('montado en el ave');
        if (game.firstPersonAmount > 0.01) {
          game.zoom(40);
          return true;
        }
        final flat = _flatSpot(w, r.position);
        if (flat == null) return _fail('Sin llano a < 600 u.');
        _spot = flat.$1;
        _dir = flat.$2;
        _stand(w, r, _spot!, _dir!);
        _phase = 1;
        _at = _clock;
      case 1:
        _stand(w, r, _spot!, _dir!);
        if (_clock - _at < 2) return true;
        // Ya vio el aviso: que no tape los corazones.
        cc.codex.tameIntroSeen = true;
        final sp = codexSpecies.firstWhere((s) => s.number == landSpecies);
        final at = (_spot! + _dir! * 2.2).normalized();
        _key = cc.debugSpawnWild(sp, at * w.surfaceRadius(at), seed: 1414);
        cc.debugSetTrust(_key!, 0);
        _hold(camp, Items.baya);
        _log(
          'Tierra: ${sp.name} (#${sp.number}, le encantan las '
          '${sp.favorite.name}) delante; bayas en la mano, a pie.',
        );
        _phase = 2;
        _at = _clock;
      case 2:
        _stand(w, r, _spot!, _dir!);
        if (_clock - _at > 2.5) _shot('01_bayas_antes');
        if (_clock - _at < 3.5) return true;
        _click(cc, camp, combat, key!, Items.baya, 'Bayas a pie');
        _phase = 3;
        _at = _clock;
      case 3:
        _stand(w, r, _spot!, _dir!);
        if (_clock - _at > 0.6) _shot('02_bayas_le_encanta');
        if (_clock - _at < 2.5) return true;
        _after(cc, combat, key!);
        _shot('03_bayas_corazon');
        // La de tierra se queda en el llano; el pez va a la acuática,
        // la más cercana.
        _key = null;
        _phase = 9;
        _at = _clock;
      case 9:
        // Agua honda cerca: la acuática a media agua, el viajero nadando.
        if (_clock - _at < 1.5) return true;
        final deep = _deepWater(w, r.position, 3);
        if (deep == null) return _fail('Sin agua honda a < 1500 u.');
        final sp = codexSpecies.firstWhere(
          (s) => s.aquatic && s.favorite == Food.fish,
        );
        final up = deep.normalized();
        _dir = _tangent(up);
        _spot = up * (w.surfaceRadius(up) + 0.12);
        _float(r, w);
        final away = (deep + _dir! * 3.2).normalized();
        final floor = w.floorRadius(away), surf = w.surfaceRadius(away);
        final depth = math.min(1.2, 0.5 * (surf - floor));
        _key = cc.debugSpawnWild(sp, away * (surf - depth), seed: 1515);
        cc.debugSetTrust(_key!, 0);
        _hold(camp, fish);
        _log(
          'Agua: ${sp.name} (#${sp.number}, acuática, le encantan los '
          '${sp.favorite.name}) a ${depth.toStringAsFixed(1)} u bajo el '
          'agua; un pez en la mano, nadando.',
        );
        _phase = 10;
        _at = _clock;
      case 10:
        _float(r, w);
        if (_clock - _at > 3) _shot('04_pez_antes');
        if (_clock - _at < 4) return true;
        _log(
          'Nadando: afloat ${r.afloat}, en el agua ${r.inWater}, '
          'a ${wild!.gap.toStringAsFixed(1)} u de ella.',
        );
        _click(cc, camp, combat, key!, fish, 'Pez nadando');
        _phase = 11;
        _at = _clock;
      case 11:
        _float(r, w);
        if (_clock - _at > 0.6) _shot('05_pez_le_encanta');
        if (_clock - _at < 2.5) return true;
        _after(cc, combat, key!);
        _shot('06_pez_corazon');
        _phase = 12;
        _at = _clock;
      case 12:
        _float(r, w);
        if (_clock - _at < 1.5) return true;
        _log(_ok == 2 ? 'Fin: las dos subieron.' : 'Fin: subieron $_ok de 2.');
        _write('estado.txt', 'fin');
        return false;
    }
    return true;
  }

  /// El clic de la página: el combate primero y, si no lo toma, la mano.
  void _click(
    CreatureController cc,
    CampController camp,
    CombatController combat,
    String key,
    String item,
    String what,
  ) {
    _before = cc.debugWild(key)!.trust;
    _countBefore = camp.inventory.count(item);
    final fight = combat.use();
    if (!fight) camp.use();
    _log(
      '$what: el combate ${fight ? 'TOMÓ el clic (mal)' : 'lo soltó'}; '
      'confianza ${_before.toStringAsFixed(1)} → '
      '${cc.debugWild(key)!.trust.toStringAsFixed(1)}; '
      '${item == Items.baya ? 'bayas' : 'peces'} '
      '$_countBefore → ${camp.inventory.count(item)}.',
    );
  }

  void _after(CreatureController cc, CombatController combat, String key) {
    final l = cc.debugWild(key)!;
    final up = l.trust > _before;
    if (up && !combat.busy) _ok++;
    _log(
      '  2,5 s después: confianza ${l.trust.toStringAsFixed(1)} '
      '(${(l.trust / 20).floor()} ♥), pelea ${combat.busy ? 'SÍ' : 'no'}.',
    );
  }

  /// [item] en la última casilla de la barra, elegida.
  void _hold(CampController camp, String item) {
    const slot = Inventory.hotbarSize - 1;
    camp.inventory.slots[slot] = ItemStack(item, 6);
    camp.select(slot);
  }

  /// Cámara de lado: el viajero y la salvaje, los dos en el cuadro.
  void _frame(FlightState r, vm.Vector3 wild, {bool water = false}) {
    final mid = (r.position + wild) * 0.5;
    final up = mid.normalized();
    var along = wild - r.position;
    along -= up * along.dot(up);
    final span = math.max(2.5, along.length);
    final dir = along.normalized();
    final side = up.cross(dir)..normalize();
    if (water) {
      // Por detrás del hombro: la acuática y sus corazones al centro.
      _eye = r.position - dir * 2.6 + side * 1.2 + up * 1.5;
      _look = wild + up * 0.6;
      return;
    }
    _eye = mid + side * (1.8 + 0.9 * span) + up * 1.4;
    _look = mid + up * 0.5;
  }

  void _stand(FlightWorld w, FlightState r, vm.Vector3 at, vm.Vector3 dir) {
    final up = at.normalized();
    final f = dir - up * dir.dot(up);
    r
      ..position = up * (w.surfaceRadius(up) + 0.3)
      ..forward = f.normalized()
      ..speed = 0
      ..mode = MotionMode.grounded
      ..inWater = false;
  }

  /// Flota quieto sobre el agua en [_spot], mirando a [_dir].
  void _float(FlightState r, FlightWorld w) {
    final up = _spot!.normalized();
    r.position.setFrom(up * (w.surfaceRadius(up) + 0.12));
    final f = _dir! - up * _dir!.dot(up);
    if (f.length2 > 1e-8) r.forward = f.normalized();
    r
      ..speed = 0
      ..mode = MotionMode.grounded;
  }

  /// Un llano cerca de [from]: 14 u sin agua y con la tierra a ±0,3 u.
  (vm.Vector3, vm.Vector3)? _flatSpot(FlightWorld w, vm.Vector3 from) {
    final up0 = from.normalized();
    final t0 = _tangent(up0), b0 = up0.cross(t0)..normalize();
    for (var rad = 0.0; rad < 600; rad += 8) {
      final n = math.max(1, (2 * math.pi * rad / 8).ceil());
      for (var k = 0; k < n; k++) {
        final a = 2 * math.pi * k / n;
        final p = from + t0 * (rad * math.cos(a)) + b0 * (rad * math.sin(a));
        final up = p.normalized();
        if (w.isWater(up)) continue;
        final h0 = w.surfaceRadius(up);
        final t = _tangent(up), b = up.cross(t)..normalize();
        for (var j = 0; j < 8; j++) {
          final c = 2 * math.pi * j / 8;
          final dir = t * math.cos(c) + b * math.sin(c);
          final side = up.cross(dir)..normalize();
          var worst = 0.0;
          for (var x = -8.0; x <= 14 && worst <= 0.3; x += 2) {
            for (final y in [-6.0, 0.0, 6.0]) {
              final q = (up * h0 + dir * x + side * y).normalized();
              worst = w.isWater(q)
                  ? 99
                  : math.max(worst, (w.surfaceRadius(q) - h0).abs());
            }
          }
          if (worst <= 0.3) return (up * h0, dir);
        }
      }
    }
    return null;
  }

  /// El punto de agua con ≥ [depth] u de hondo más cerca de [from].
  vm.Vector3? _deepWater(FlightWorld w, vm.Vector3 from, double depth) {
    final up = from.normalized();
    final t = _tangent(up), b = up.cross(t)..normalize();
    for (var r = 0.0; r < 1500; r += 12) {
      final n = math.max(1, (2 * math.pi * r / 12).ceil());
      for (var k = 0; k < n; k++) {
        final a = 2 * math.pi * k / n;
        final p = (from + t * (r * math.cos(a)) + b * (r * math.sin(a)))
            .normalized();
        if (!w.isWater(p)) continue;
        if (w.surfaceRadius(p) - w.floorRadius(p) < depth) continue;
        var open = true;
        for (final o in [t, -t, b, -b]) {
          final p2 = (p * w.surfaceRadius(p) + o * 8).normalized();
          if (!w.isWater(p2) ||
              w.surfaceRadius(p2) - w.floorRadius(p2) < depth * 0.7) {
            open = false;
            break;
          }
        }
        if (open) return p * w.surfaceRadius(p);
      }
    }
    return null;
  }

  static vm.Vector3 _tangent(vm.Vector3 up) =>
      up.cross(up.y.abs() < 0.9 ? vm.Vector3(0, 1, 0) : vm.Vector3(1, 0, 0))
        ..normalize();

  bool _waiting(String why) {
    if (_wait - _waitLog >= 10) {
      _waitLog = _wait;
      _log('Esperando (${_wait.toStringAsFixed(0)} s): $why.');
    }
    return true;
  }

  bool _fail(String why) {
    _log(why);
    _write('estado.txt', 'fin');
    return false;
  }

  String? _lastShot;

  void _shot(String name) {
    if (_lastShot == name) return;
    _lastShot = name;
    _write('estado.txt', name);
  }

  void _log(String text) => _write('medidas.txt', '$text\n', append: true);

  void _write(String file, String text, {bool append = false}) {
    try {
      File('$dir${Platform.pathSeparator}$file').writeAsStringSync(
        text,
        mode: append ? FileMode.append : FileMode.write,
      );
    } on FileSystemException {
      // Sin carpeta.
    }
  }
}
