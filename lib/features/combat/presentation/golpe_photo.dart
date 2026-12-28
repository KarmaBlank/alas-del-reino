import 'dart:async';
import 'dart:io';
import 'dart:math' as math;

import 'package:vector_math/vector_math.dart' as vm;

import '../../camp/presentation/camp_controller.dart';
import '../../creatures/presentation/creature_controller.dart';
import '../../flight/domain/flight_state.dart';
import '../../flight/presentation/follow_camera.dart';
import '../../world/presentation/world_game.dart';
import '../domain/combat_items.dart';
import 'combat_controller.dart';
import 'spell_photo.dart';

/// `--foto-golpe <carpeta>` (`golpes_reales.md` §4) con `--prueba`: pelea
/// con una criatura con cada arma, para el juego en el contacto y anota
/// cuánto le faltaba a la hoja que se ve para tocarla.
class GolpePhoto {
  GolpePhoto._();

  static String? dir;
  static GolpePhoto? _run;

  static void start() {
    if (dir == null || _run != null) return;
    unawaited((_run = GolpePhoto._())._go());
  }

  late WorldGame game;
  double _clock = 0;
  String? _foe;

  FlightState get _me => game.localState.rider;
  CombatController get _combat => CombatController.live!;

  Future<void> _go() async {
    while (CampController.live?.game.loadTimes.containsKey('shaders') != true) {
      await _wait(200);
    }
    game = CampController.live!.game;
    final previous = game.onBuildFrame;
    game.onBuildFrame = (dt) {
      previous?.call(dt);
      _clock += dt * game.debugTimeScale;
      if (game.health.fraction < 0.5) {
        game.health.value = game.health.tuning.max;
      }
      final at = _foe == null ? null : CreatureController.live?.centerOf(_foe!);
      if (at != null) _aimAt(at);
    };
    await _wait(12000);
    try {
      await _all();
    } catch (e, s) {
      _log('FALLÓ: $e\n$s');
    }
    SpellPhoto.attack = null;
    game
      ..debugWalk = null
      ..debugTimeScale = 1;
    _write('estado.txt', 'fin');
  }

  Future<void> _all() async {
    if (game.localState.mounted) {
      game.restBird();
      await _game(1);
    }
    if (game.birdOut) game.storeBird();
    final cc = CreatureController.live!;
    if (cc.debugCompanion != null) cc.toggleCompanion();
    await _game(1);
    CombatController.hitLog = [];
    // Corrida corta: la maza contra una alta y la espada contra la raya.
    if (Platform.environment['GOLPE_SOLO'] == 'maza') {
      await _duel(CombatItems.maza, false, 3);
      await _duel(CombatItems.maza, true, 17);
      return _duel(CombatItems.espada, false, 24);
    }
    for (final (i, id) in const [
      CombatItems.espada,
      CombatItems.lanza,
      CombatItems.mandoble,
      CombatItems.maza,
    ].indexed) {
      for (final third in const [false, true]) {
        await _duel(id, third, 3 + i * 7);
      }
    }
  }

  Future<void> _duel(String weapon, bool third, int species) async {
    game.firstPersonView = !third;
    if (third) game.zoom(1);
    _combat.debugEquip(weapon);
    final up = _me.position.normalized();
    final front = _me.forward.normalized();
    final spot = (_me.position + front * 4).normalized();
    final at = spot * game.flightWorld.surfaceRadius(spot);
    final name = '${weapon}_${third ? '3p' : '1p'}';
    final id = 'golpe:$name';
    final ok = _combat.openDuel(
      id: id,
      center: at,
      team: [(species: species, level: 12, seed: 5)],
      spots: [at + up * 0.1],
      onEnd: (_, _) {},
    );
    if (!ok) return _log('$name: no abrió.');
    _foe = 'duelo:$id:0';
    await _game(1.2);
    _combat.debugContact = null;
    final log = CombatController.hitLog!..clear();
    var shots = 0;
    CombatController.onHit = () => game.debugTimeScale = 0;
    final t0 = _clock;
    while (_clock - t0 < 7) {
      final foe = CreatureController.live!.centerOf(_foe!);
      if (foe == null) break;
      final to = foe - _me.position;
      final d = to.length;
      game.debugWalk = d > 1.5 ? (to - up * to.dot(up)).normalized() : null;
      // Toques cortos: mantenerlo carga el golpe fuerte.
      SpellPhoto.attack = d < 2.4 && _clock % 0.35 < 0.08;
      if (_combat.debugContact != null) {
        _combat.debugContact = null;
        shots++;
        if (game.debugTimeScale == 0) {
          await _shot('golpe_$name');
          CombatController.onHit = null;
        }
      }
      await _wait(4);
    }
    SpellPhoto.attack = null;
    CombatController.onHit = null;
    game.debugWalk = null;
    _log('$name: $shots contactos\n  ${log.join('\n  ')}');
    _foe = null;
    _combat.debugWin();
    await _game(1.8);
  }

  void _aimAt(vm.Vector3 target) {
    final eye = game.cameraPosition;
    final up = eye.normalized();
    final to = target - eye;
    final flat = to - up * to.dot(up);
    final h = game.cameraHeading;
    if (flat.length2 < 1e-8 || h.length2 < 1e-8) return;
    final want = flat.normalized();
    final yaw = math.atan2(h.cross(want).dot(up), h.dot(want));
    final pitch = -math.atan2(to.dot(up), flat.length);
    game.look(
      yaw / FollowCamera.sensitivity,
      (pitch - game.lookPitch) / FollowCamera.sensitivity,
    );
  }

  Future<void> _wait(int ms) => Future.delayed(Duration(milliseconds: ms));

  Future<void> _game(double s) async {
    final to = _clock + s;
    while (_clock < to) {
      await _wait(4);
    }
  }

  Future<void> _shot(String name) async {
    game.debugTimeScale = 0;
    await _wait(60);
    _write('estado.txt', name);
    await _wait(1000);
    game.debugTimeScale = 1;
  }

  void _write(String file, String text) =>
      File('$dir/$file').writeAsStringSync(text);
  void _log(String s) =>
      File('$dir/medidas.txt').writeAsStringSync('$s\n', mode: FileMode.append);
}
