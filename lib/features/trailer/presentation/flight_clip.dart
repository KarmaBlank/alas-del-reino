import 'dart:math' as math;

import 'package:vector_math/vector_math.dart' as vm;

import '../../creatures/domain/companion.dart';
import '../../creatures/domain/creature_genome.dart';
import '../../creatures/domain/mount_tuning.dart';
import '../../creatures/domain/planet_codex.dart';
import '../../creatures/domain/creature_family.dart';
import '../../creatures/presentation/creature_controller.dart';
import '../../flight/domain/flight_input.dart';
import '../../flight/domain/flight_state.dart';
import '../../world/presentation/world_game.dart';
import '../domain/lake_view.dart';
import 'trailer_capture.dart';

/// `--clip-vuelo` (`trailer.md` §6.1): en vez del tráiler, un vuelo montado
/// en una criatura con alas, para las redes. Baja hasta rozar el lago, sube
/// por encima del bosque y bordea la montaña. Vuela con la física de
/// siempre: el guion solo da las teclas y la cámara.
class FlightClip {
  FlightClip(this.game, this.view, this.note);

  /// Qué montura: la primera de la lista del Códice con ese nombre.
  static String species = 'León alado';

  /// Cuánto dura la toma (s) y cuánto vuela antes de grabar, para que
  /// empiece ya en marcha.
  static const seconds = 25.0, _warmUp = 3.0;

  final WorldGame game;
  final LakeView view;
  final void Function(String) note;

  double _t = 0, _air = 0, _turn = 0, _pitch = 0, _size = 1;
  double _side = 0, _climbTo = 0;
  bool _summoned = false;
  final _heading = vm.Vector3.zero();

  /// El rumbo con el que sale del giro.
  final _exit = vm.Vector3.zero();
  double _low = double.infinity, _top = 0, _fast = 0;

  FlightState get _r => game.localState.rider;

  /// Antes de grabar: llama a la montura, se sube y sale volando. True
  /// cuando ya lleva [_warmUp] s en el aire.
  bool prepare(double dt) {
    _t += dt;
    final cc = CreatureController.live;
    if (cc == null) return false;
    if (!_summoned) {
      WorldGame.hideBird = true;
      _stand();
      final all = [
        ...PlanetCodex.active.species,
        ...PlanetCodex.active.legends.map((l) => l.species),
        ...classicSpecies,
      ].where(MountTuning.flies);
      final sp = all.firstWhere((s) => s.name == species,
          orElse: () => all.first);
      final g = CreatureGenome(sp, 3);
      _size = g.size;
      final party = cc.party.party;
      if (party.length >= CompanionParty.size) party.removeLast();
      cc.party.add(Companion(genome: g, name: sp.name));
      cc.debugSummon(party.length - 1);
      _summoned = true;
      note('Montura: ${sp.name}, tamaño ${g.size.toStringAsFixed(2)}.');
      return false;
    }
    if (!cc.riding) {
      if (_t > 2) cc.debugMount();
      if (_t > 20) throw StateError('No se pudo montar.');
      return false;
    }
    if (_air == 0) {
      // Tras saltar 3 km hasta el lago, el terreno tarda en llegar con todo
      // su detalle; si no se espera, cambia de golpe en plena toma.
      if (!game.terrainSettled) {
        if (_t > 180) throw StateError('El terreno no terminó de cargar.');
        return false;
      }
      note('Terreno completo a los ${_t.toStringAsFixed(0)} s.');
      final up = _r.position.normalized();
      _r
        ..position = up * (game.flightWorld.surfaceRadius(up) + 30)
        ..mode = MotionMode.airborne
        ..climb = 0
        ..speed = 9;
      _heading.setFrom(_r.forward);
    }
    _fly(dt);
    _camera(dt, 0);
    return _air >= _warmUp;
  }

  /// De pie tierra adentro, de cara al lago: de ahí sale volando.
  void _stand() {
    final up = (view.stand - view.look * 85).normalized();
    _r
      ..position = up * (game.flightWorld.surfaceRadius(up) + 0.3)
      ..forward = _flat(up, view.look)
      ..mode = MotionMode.grounded
      ..climb = 0
      ..speed = 0;
  }

  /// Un cuadro de la toma, a [t] s de empezar. True: terminó.
  bool frame(double dt, double t) {
    _fly(dt);
    _camera(dt, t);
    final h = _height(_r.position);
    _low = math.min(_low, h);
    _top = math.max(_top, h);
    _fast = math.max(_fast, _r.speed);
    if (t >= 8 && t - dt < 8) note('A los 8 s: ${_r.position}, rumbo $_heading.');
    if (t < seconds) return false;
    game
      ..debugAir = null
      ..followOverride(null, null, 0);
    note('Vuelo: entre ${_low.toStringAsFixed(1)} y '
        '${_top.toStringAsFixed(1)} u sobre el suelo, hasta '
        '${_fast.toStringAsFixed(1)} u/s.');
    return true;
  }

  /// Hacia qué lado (−1 o 1, de [up] × adelante) hay menos cerros a la
  /// vista: ahí gira.
  double _openSide() {
    final p = _r.position, up = p.normalized();
    final fwd = _flat(up, _r.forward);
    final right = up.cross(fwd)..normalize();
    double hills(double s) {
      var sum = 0.0;
      for (var a = 0.4; a <= 2.4; a += 0.25) {
        final d = fwd * math.cos(a) + right * (math.sin(a) * s);
        for (final u in const [60.0, 120.0, 200.0, 320.0]) {
          sum += math.max(
                  0, _ground((p + d * u).normalized()) - p.length) /
              u;
        }
      }
      return sum;
    }

    final s = hills(1) <= hills(-1) ? 1.0 : -1.0;
    note('Gira hacia ${s > 0 ? 'un lado' : 'el otro'}: cerros '
        '${hills(1).toStringAsFixed(1)} y ${hills(-1).toStringAsFixed(1)}.');
    return s;
  }

  double _height(vm.Vector3 p) =>
      p.length - _ground(p.normalized());

  /// El suelo o el agua, lo que esté más alto.
  double _ground(vm.Vector3 up) =>
      math.max(game.flightWorld.surfaceRadius(up), game.flightWorld.seaRadius);

  void _fly(double dt) {
    _air += dt;
    final w = game.flightWorld;
    final p = _r.position, up = p.normalized();
    final fwd = _flat(up, _r.forward);
    // Cuánto lleva recorrido por el eje del lago, desde la orilla.
    final along = (p - view.stand).dot(view.look);
    final over = along > -4 && along < view.open - 25;
    // De frente al lago; pasada la mitad, sube girando hacia el lado
    // abierto, con el lago y la montaña alrededor.
    if (along > view.open * 0.55 && _side == 0) {
      _side = _openSide();
      const a = 115 * math.pi / 180;
      final right = up.cross(fwd)..normalize();
      _exit.setFrom(fwd * math.cos(a) + right * (math.sin(a) * _side));
    }
    final goal = _side == 0
        ? view.stand + view.look * (view.open + 60)
        : p + _exit * 100;
    final high = _side != 0;
    final to = _flat(up, goal - p);
    final angle = math.atan2(to.dot(up.cross(fwd)), to.dot(fwd));
    // Rozando el agua; sobre tierra, por encima de las copas y de lo más
    // alto que venga.
    if (high) _climbTo += 2.6 * dt;
    var want = _ground(up) + (over && !high ? 3.2 : 17) + _climbTo;
    for (var d = 8.0; d <= 64; d += 8) {
      final q = (p + fwd * d).normalized();
      final land = !w.isWater(q);
      want = math.max(want, _ground(q) + (land ? 15 : 3.2) - d * 0.12 + _climbTo);
    }
    final gap = want - p.length;
    final aim = (gap * 0.14 - _r.climb * 0.16).clamp(-0.8, 0.8);
    final k = 1 - math.exp(-3 * dt);
    _turn += ((angle * 1.6).clamp(-0.7, 0.7) - _turn) * k;
    _pitch += (aim - _pitch) * k;
    // Aletea para subir; bajando o parejo, planea y da un aletazo de vez
    // en cuando.
    final beat = gap > 1.5 ? 0.62 : 2.4;
    game.debugAir = FlightInput(
      turn: _turn,
      boost: true,
      pitch: _pitch,
      action: gap > -3 && _air % beat < 0.1,
    );
  }

  /// Empieza por delante, a un costado (se le ve la cara), pasa detrás al
  /// llegar al agua y termina de costado. Con un vaivén mínimo, como
  /// llevada a mano.
  void _camera(double dt, double t) {
    final p = _r.position, up = p.normalized();
    _heading
      ..add((_flat(up, _r.forward) - _heading)..scale(1 - math.exp(-1.8 * dt)))
      ..setFrom(_flat(up, _heading));
    final swing = 2.3 * (1 - _smooth((t - 1) / 8)) +
        1.5 * _side * _smooth((t - 14) / 10);
    final right = _heading.cross(up)..normalize();
    final back = _heading * -math.cos(swing) + right * math.sin(swing);
    // En vertical, más lejos (que entren las alas) y centrada en ella.
    final tall = TrailerCapture.vertical;
    final far = (4.2 + 2.4 * _size) * (tall ? 1.5 : 1);
    final sway = 0.06 * math.sin(t * 1.1) + 0.04 * math.sin(t * 1.9 + 1);
    final eye = p +
        back * far +
        up * ((0.9 + 0.7 * _size) * (tall ? 1.4 : 1) + sway) +
        right * (0.08 * math.sin(t * 0.8 + 2));
    final e = eye.normalized();
    final floor = _ground(e) + 1.1;
    if (eye.length < floor) eye.setFrom(e * floor);
    final look = (p + _heading * (tall ? 0 : 3.5) + up * (tall ? 1.2 : 0.5) - eye)
      ..normalize();
    game.followOverride(eye, look, 1);
  }

  static double _smooth(double k) {
    final x = k.clamp(0.0, 1.0);
    return x * x * (3 - 2 * x);
  }

  static vm.Vector3 _flat(vm.Vector3 up, vm.Vector3 v) =>
      (v - up * v.dot(up))..normalize();
}
