import 'dart:async';
import 'dart:io';
import 'dart:math' as math;

import 'package:vector_math/vector_math.dart' as vm;

import '../../camp/presentation/camp_controller.dart';
import '../../creatures/domain/companion.dart';
import '../../creatures/domain/creature_family.dart';
import '../../creatures/domain/creature_genome.dart';
import '../../creatures/presentation/creature_controller.dart';
import '../../flight/domain/flight_state.dart';
import '../../flight/domain/flight_world.dart';
import '../../inventory/domain/item_catalog.dart';
import '../../resources/domain/world_changes.dart';
import '../../wildlife/presentation/wild_controller.dart';
import '../../world/presentation/world_game.dart';
import '../domain/cooking.dart';
import '../domain/skewer.dart';

/// `--foto-cocina <carpeta>` (`pesca_y_cocina.md` §6.7): con `--prueba`,
/// en un llano pone una fogata y cocina con las mismas entradas del
/// jugador (clic, E y rueda): una trucha en el palo, de cruda a en su
/// punto (y la saca fina), una carne que se deja quemar, la olla con la
/// sopa (echa de a uno, revuelve, vapor) y, montado, le da el plato fino a
/// la montura con el efecto en el HUD. Cada vista va a `estado.txt` (el
/// script de afuera saca la foto) y lo medido, con los FPS, a
/// `medidas.txt`.
class CocinaPhoto {
  CocinaPhoto._(this.dir);

  final String dir;

  /// Carpeta de las fotos (null: apagado). La pone `main.dart`.
  static String? on;

  static void start() {
    final d = on;
    if (d == null) return;
    final run = CocinaPhoto._(d);
    var last = DateTime.now();
    Timer.periodic(const Duration(milliseconds: 16), (t) {
      final now = DateTime.now();
      final dt = now.difference(last).inMicroseconds / 1e6;
      last = now;
      if (!run._tick(dt.clamp(0.0, 0.1))) t.cancel();
    });
  }

  double _clock = 0, _at = 0, _turnAt = 0, _wait = 0, _waitLog = 0;
  int _phase = 0;
  vm.Vector3? _eye, _look, _spot, _dir, _fireAt;
  PlacedRecord? _fire;
  void Function(double dt)? _hook;
  final List<double> _fps = [];
  final Set<String> _shots = {};
  int _drops = 0;

  bool _tick(double dt) {
    _wait += dt;
    final camp = CampController.live;
    final wild = WildController.live;
    if (camp == null || wild == null) return _waiting('sin campamento');
    final game = camp.game;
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
        } else {
          game.followOverride(null, null, 0);
        }
      };
      game.onBuildFrame = _hook;
    }
    _fps.add(game.fps.value);
    if (_fps.length > 90) _fps.removeAt(0);
    final w = game.flightWorld;
    final r = game.localState.rider;
    final cook = wild.cooking;
    final t = _clock - _at;
    switch (_phase) {
      case 0:
        if (_clock < 12) return true;
        if (game.localState.mounted) return _waiting('montado en el ave');
        final flat = _flatSpot(w, r.position);
        if (flat == null) return _fail('Sin llano a < 600 u.');
        _spot = flat.$1;
        _dir = flat.$2;
        final up = _spot!.normalized();
        final f = (_spot! + _tangentTo(up, _dir!) * 0.3).normalized();
        _fireAt = f * w.surfaceRadius(f);
        camp.placeForProbe(Items.fogata, _fireAt!);
        final inv = camp.inventory;
        for (final (id, n) in [
          ('pez_trucha', 3), ('pez_sardina', 2), (Items.carne, 2),
          (Items.palo, 4), (Items.hoja, 3), (Items.olla, 1),
        ]) {
          inv.add(id, n);
        }
        _next(1);
      case 1:
        _stand(w, r, _spot!);
        if (_fire == null) {
          for (final p in camp.placed) {
            if (p.type == Items.fogata &&
                p.position.distanceTo(_fireAt!) < 0.05) {
              _fire = p;
            }
          }
          if (_fire == null) {
            if (t > 5) return _fail('No apareció la fogata.');
            return true;
          }
        }
        _frameSkewer(r);
        if (t < 2) return true;
        _hold(camp, 'pez_trucha');
        camp.use();
        final sk = cook.skewerAt(_fire!.id);
        if (sk == null) {
          return _fail('El clic con la trucha no la puso al fuego '
              '(aviso «${camp.prompt.value}»).');
        }
        _log('Ensartada: ${sk.dish.name}; aviso «${camp.prompt.value}».');
        _next(2);
      case 2:
        // Sin girar: el lado de abajo se dora, el de arriba sigue crudo.
        _stand(w, r, _spot!);
        _frameSkewer(r);
        final sk = cook.skewerAt(_fire!.id)!;
        if (t > 0.8) _shot('brocheta_0_cruda', sk);
        if (t < 3.0) return true;
        // Media vuelta: el lado que se doró mira a la cámara.
        cook.interact();
        cook.interact();
        _next(3);
      case 3:
        _stand(w, r, _spot!);
        _frameSkewer(r);
        final sk = cook.skewerAt(_fire!.id)!;
        if (t > 1.2 && !_shots.contains('brocheta_1_un_lado')) {
          _shot('brocheta_1_un_lado', sk);
          _turnAt = _clock;
        }
        if (t < 1.5) return true;
        // Ahora la gira parejo con la rueda (como el jugador).
        if (_clock - _turnAt > 1.2) {
          _turnAt = _clock;
          // Dos pasos de rueda: un cuarto de vuelta.
          camp.wheel(2);
        }
        if (sk.doneness == Doneness.golden) _shot('brocheta_2_dorandose', sk);
        if (sk.grade == DishGrade.fine) {
          _shot('brocheta_3_en_su_punto', sk);
          _next(4);
        }
        if (t > 60) return _fail('No llegó al punto en 60 s.');
      case 4:
        _stand(w, r, _spot!);
        _frameSkewer(r);
        if (t < 0.7) return true;
        final before = camp.inventory.count('pescado_asado_fino');
        camp.use();
        final got = camp.inventory.count('pescado_asado_fino') - before;
        _log('Sacada con clic: pescado asado fino +$got.');
        if (got != 1) return _fail('No salió fina.');
        _hold(camp, Items.carne);
        camp.use();
        _next(5);
      case 5:
        // La carne: se gira pero se deja de más hasta quemarse.
        _stand(w, r, _spot!);
        _frameSkewer(r);
        final sk = cook.skewerAt(_fire!.id);
        if (sk == null) return _fail('No se ensartó la carne.');
        if (_clock - _turnAt > 1.2) {
          _turnAt = _clock;
          cook.interact();
        }
        if (sk.least >= Skewer.burntAt + 0.1) {
          _shot('brocheta_4_quemada', sk);
          _next(6);
        }
        if (t > 90) return _fail('No se quemó en 90 s.');
      case 6:
        _stand(w, r, _spot!);
        _frameSkewer(r);
        if (t < 1.2) return true;
        camp.use();
        _log('Sacada: brocheta quemada '
            '${camp.inventory.count('brocheta_quemado')}.');
        _hold(camp, Items.olla);
        camp.use();
        if (cook.potAt(_fire!.id) == null) {
          return _fail('No se colgó la olla (aviso «${camp.prompt.value}»).');
        }
        _drops = 0;
        _turnAt = _clock;
        _next(7);
      case 7:
        // Echa de a uno: trucha, sardina, hoja, hoja.
        _stand(w, r, _spot!);
        _framePot(r);
        const items = ['pez_trucha', 'pez_sardina', Items.hoja, Items.hoja];
        if (_drops < items.length && _clock - _turnAt > 1.4) {
          _turnAt = _clock;
          _hold(camp, items[_drops]);
          camp.use();
          _drops++;
          if (_drops == 2) _at = _clock;
        }
        if (_drops == 2 && t > 0.22 && t < 0.4) _shot('olla_0_echando');
        final pot = cook.potAt(_fire!.id)!;
        if (_drops == items.length && pot.added.length == items.length) {
          _log('En la olla: ${pot.added.join(', ')} → ${pot.recipe?.name}.');
          _hold(camp, Items.palo);
          _next(8);
        }
        if (t > 20 && _drops < 2) return _fail('No echó a la olla.');
      case 8:
        _stand(w, r, _spot!);
        _framePot(r);
        final pot = cook.potAt(_fire!.id)!;
        if (_clock - _turnAt > 2) {
          _turnAt = _clock;
          camp.wheel(1);
        }
        if (pot.cook > 0.3) _shot('olla_1_calentando');
        if (pot.cook > 1.05) {
          _shot('olla_2_vapor');
          _log('Olla: cocción ${pot.cook.toStringAsFixed(2)}, pegado '
              '${pot.stuck.toStringAsFixed(2)}, vapor '
              '${pot.steam.toStringAsFixed(2)}, punto ${pot.grade.name}.');
          _next(9);
        }
        if (t > 60) return _fail('La olla no hirvió en 60 s.');
      case 9:
        _stand(w, r, _spot!);
        _framePot(r);
        if (t < 1.2) return true;
        _hold(camp, Items.palo);
        camp.use();
        _log('Servida: sopa fina ${camp.inventory.count('sopa_pescador_fino')}, '
            'normal ${camp.inventory.count('sopa_pescador')}.');
        _eye = null;
        _next(10);
      default:
        return _mount(camp, wild, game, w, r);
    }
    return true;
  }

  // ── El plato a la montura (§6.5) ──
  double _summonAt = 0;

  bool _mount(CampController camp, WildController wild, WorldGame game,
      FlightWorld w, FlightState r) {
    final cc = CreatureController.live;
    if (cc == null) return _fail('Sin criaturas.');
    final t = _clock - _at;
    switch (_phase) {
      case 10:
        if (t < 1) return true;
        final sp = codexSpecies.firstWhere((s) =>
            s.mount == MountKind.land && s.plan == BodyPlan.quadruped &&
            s.maxSize > 0.8);
        _log('Montura: #${sp.number} ${sp.name}.');
        cc.party.add(Companion(genome: CreatureGenome(sp, 1), name: sp.name));
        cc.debugSummon(cc.party.party.length - 1);
        _summonAt = t;
        _next(11);
      case 11:
        if (cc.debugCompanion == null) {
          if (t > 12) return _fail('No salió la montura.');
          if (t - _summonAt > 3) {
            _summonAt = t;
            cc.debugSummon(cc.party.party.length - 1);
          }
          return true;
        }
        if (t < 3) return true;
        cc.debugMount();
        if (!cc.riding) return _fail('No se pudo montar.');
        _next(12);
      case 12:
        if (t < 2.5) return true;
        final fine = Dishes.byId('guiso_cazador')!.fineId;
        // La mochila de prueba viene llena: se hace lugar con lo que
        // sobró de cocinar.
        final inv = camp.inventory;
        for (final id in [Items.palo, Items.hoja, 'brocheta_quemado']) {
          if (inv.roomFor(fine) > 0) break;
          inv.remove(id, inv.count(id));
        }
        inv.add(fine, 1);
        _hold(camp, fine);
        final before = game.creatureMeals.mount.active.length;
        _log('Antes de dar: mano ${camp.inHand?.id}, montado ave '
            '${game.localState.mounted}, criatura ${game.onCreature}, '
            'campo ocupado ${camp.busy}.');
        camp.use();
        _log('Avisos: ${camp.toasts.value.join(' | ')}.');
        final m = game.creatureMeals;
        _log('Plato a la montura: ${m.mount.active.length - before} efectos; '
            'estamina +${(m.mountStaminaBonus * 100).round()} %, aguante '
            '+${(m.mount.endurance * 100).round()} %, rapidez ×'
            '${m.mountSpeedScale.toStringAsFixed(2)}.');
        if (m.mountStaminaBonus <= 0) return _fail('La montura no lo comió.');
        _next(13);
      case 13:
        if (t > 0.6) _shot('montura_plato_y_buff');
        if (t < 2.5) return true;
        // Que se vea la carrera con el buff: sale al trote con boost.
        game.debugWalk = r.forward.clone();
        game.debugBoost = true;
        _next(14);
      case 14:
        if (t > 3) {
          _shot('montura_corre_con_buff');
          _log('Corre montada con el buff: ${r.speed.abs().toStringAsFixed(2)} u/s.');
          game.debugWalk = null;
          game.debugBoost = false;
          _write('estado.txt', 'fin');
          _log('Fin.');
          return false;
        }
    }
    return true;
  }

  // ── Cámara ──

  /// Como en 1.ª persona, un poco de lado: se ve la pieza y el fuego.
  void _frameSkewer(FlightState r) {
    final up = _fireAt!.normalized();
    final fw = _tangentTo(up, _dir!);
    final side = up.cross(fw)..normalize();
    _look = _fireAt! + up * 0.065;
    _eye = _fireAt! - fw * 0.16 + side * 0.09 + up * 0.12;
  }

  void _framePot(FlightState r) {
    final up = _fireAt!.normalized();
    final fw = _tangentTo(up, _dir!);
    final side = up.cross(fw)..normalize();
    _look = _fireAt! + up * 0.06;
    _eye = _fireAt! - fw * 0.2 + side * 0.06 + up * 0.17;
  }

  void _hold(CampController camp, String id) {
    final slot = camp.inventory
        .bringToBar(id, swapWith: () => camp.selected.value);
    if (slot != null) camp.select(slot);
  }

  void _stand(FlightWorld w, FlightState r, vm.Vector3 at) {
    final up = at.normalized();
    r
      ..position = up * (w.surfaceRadius(up) + 0.12)
      ..forward = _tangentTo(up, _dir!)
      ..speed = 0
      ..mode = MotionMode.grounded
      ..inWater = false;
  }

  static vm.Vector3 _tangentTo(vm.Vector3 up, vm.Vector3 dir) =>
      (dir - up * dir.dot(up))..normalize();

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
        if (w.obstaclePush(up * (h0 + 0.12), 1.5) != null) continue;
        final t = _tangent(up), b = up.cross(t)..normalize();
        for (var j = 0; j < 8; j++) {
          final c = 2 * math.pi * j / 8;
          final dir = t * math.cos(c) + b * math.sin(c);
          final side = up.cross(dir)..normalize();
          var worst = 0.0;
          for (var x = -8.0; x <= 8 && worst <= 0.3; x += 2) {
            for (final y in [-4.0, 0.0, 4.0]) {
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

  static vm.Vector3 _tangent(vm.Vector3 up) =>
      up.cross(up.y.abs() < 0.9 ? vm.Vector3(0, 1, 0) : vm.Vector3(1, 0, 0))
        ..normalize();

  void _next(int phase) {
    _phase = phase;
    _at = _clock;
  }

  double get _meanFps =>
      _fps.isEmpty ? 0 : _fps.reduce((a, b) => a + b) / _fps.length;

  void _shot(String name, [Skewer? sk]) {
    if (!_shots.add(name)) return;
    _write('estado.txt', name);
    final cam = CampController.live?.game;
    final extra = sk == null
        ? ''
        : ' · caras ${[for (final c in sk.cook) c.toStringAsFixed(2)].join(' ')}'
            ' · ${donenessLabel(sk.doneness)} · ${sk.grade.name}';
    _log('$name · ${_meanFps.toStringAsFixed(0)} FPS (ahora '
        '${cam?.fps.value.toStringAsFixed(0)})$extra · aviso '
        '«${CampController.live?.prompt.value}»');
  }

  bool _waiting(String why) {
    if (_wait - _waitLog >= 10) {
      _waitLog = _wait;
      _log('Esperando (${_wait.toStringAsFixed(0)} s): $why.');
    }
    if (_wait > 240) return _fail('Esperó 240 s: $why.');
    return true;
  }

  bool _fail(String why) {
    _log(why);
    _write('estado.txt', 'fin');
    CampController.live?.game.followOverride(null, null, 0);
    return false;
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
