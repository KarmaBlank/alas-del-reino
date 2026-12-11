import 'dart:io';
import 'dart:math' as math;

import 'package:vector_math/vector_math.dart' as vm;

import '../../camp/presentation/camp_controller.dart';
import '../../flight/domain/flight_state.dart';
import '../../flight/domain/flight_world.dart';
import '../../sky/presentation/cloud_renderer.dart';
import '../domain/body/creature_body.dart';
import '../domain/companion.dart';
import '../domain/creature_family.dart';
import '../domain/creature_genome.dart';
import '../domain/mount_pickup.dart';
import '../domain/mount_tuning.dart';
import 'creature_controller.dart';

/// `--foto-doma <carpeta> --jinete 40,42,87` (`criaturas.md` §7.3.7 y
/// §7.3.8): por cada especie, en tierra junto a un lago hondo, la pone en
/// el grupo, la saca, la monta y fotografía al jinete desde atrás, de lado
/// y en 3/4. Luego corre a toda carrera hacia el lago: la de tierra se
/// frena en la orilla, la anfibia entra a nadar y se mide que su columna
/// no se enrosque. Al final, nadando junto a la última acuática, mira si
/// sale «E Montar» y monta. Las vistas van a `estado.txt` y lo medido a
/// `medidas.txt`, como `DomaPhoto`.
class RiderPhoto {
  RiderPhoto(this.dir, this.species);

  final String dir;

  /// Las especies, por número del Códice. Las de agua (sin patas) van al
  /// final: se montan nadando.
  final List<int> species;

  /// `--foto-montura-quieta`: en vez del recorrido, montada y sin tocar
  /// nada estos segundos (0: apagado), con fotos cada 30 s.
  static double idleSeconds = 0;

  /// `--foto-salto` (§4.3.2): en vez del recorrido, montada salta quieta
  /// y luego corriendo; el mundo se congela un instante al despegar,
  /// subiendo, arriba, cayendo y al aterrizar, para la foto de lado.
  static bool jumpMode = false;

  double _clock = 0, _at = 0;
  int _phase = 0, _index = 0;
  vm.Vector3? _eye, _look;
  void Function(double dt)? _hook;

  /// Un punto de agua honda y la tierra más cercana a él.
  vm.Vector3? _deep, _land;
  double _maxDepth = 0, _maxBend = 0, _maxHeading = 0;
  bool _nan = false;

  SpeciesDef get _sp =>
      codexSpecies.firstWhere((s) => s.number == species[_index]);

  /// Un paso; false cuando terminó.
  bool tick(double dt) {
    _wait += dt;
    final cc = CreatureController.live;
    if (cc == null) return _waiting('sin CreatureController');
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
    switch (_phase) {
      case 0:
        if (_clock < 12) return true;
        if (game.localState.mounted) return _waiting('montado en el ave');
        if (game.firstPersonAmount > 0.01) {
          game.zoom(40);
          return true;
        }
        if (jumpMode) {
          // El salto, en el llano: 32 u sin agua y sin desnivel.
          final flat = _flatRun(w, r.position);
          if (flat == null) return _fail('Sin llano de 32 u a < 600 u.');
          _flat = flat.$1;
          _runDir = flat.$2;
          _log(
            'Llano a ${flat.$1.distanceTo(r.position).toStringAsFixed(0)} u '
            'del inicio; desnivel de ${flat.$3.toStringAsFixed(2)} u en '
            '32 u.',
          );
          _phase = 1;
          _at = _clock;
          return true;
        }
        final deep = _deepWater(w, r.position, 3);
        if (deep == null) return _fail('Sin agua honda a < 1500 u.');
        final land = _nearestLand(w, deep, 300);
        if (land == null) return _fail('Sin orilla junto al agua honda.');
        _deep = deep;
        _land = land;
        _log(
          'Lago hondo a ${deep.distanceTo(r.position).toStringAsFixed(0)} u '
          'del inicio; orilla a ${land.distanceTo(deep).toStringAsFixed(0)} '
          'u del punto hondo.',
        );
        _phase = 1;
        _at = _clock;
      case 1:
        // La siguiente especie: en tierra a 5 u de la orilla, mirando al
        // agua (las de agua: flotando en lo hondo).
        if (_clock - _at < 0.5) return true;
        final sp = _sp;
        final water = sp.mount == MountKind.water;
        if (jumpMode) {
          final up = _flat!.normalized();
          r
            ..position = up * (w.surfaceRadius(up) + 0.3)
            ..forward = _runDir!.clone()
            ..speed = 0
            ..mode = MotionMode.grounded
            ..inWater = false;
          _summon(cc, sp);
          _phase = 2;
          _at = _clock;
          return true;
        }
        final up = _land!.normalized();
        var toWater = _deep! - _land!;
        toWater -= up * toWater.dot(up);
        toWater.normalize();
        final spot = water
            ? _deep!.normalized()
            : (_land! - toWater * 5).normalized();
        r
          ..position = spot * (w.surfaceRadius(spot) + (water ? 0.12 : 0.3))
          ..forward = toWater
          ..speed = 0
          ..mode = MotionMode.grounded
          // V la saca según el medio del jinete: ya en el agua.
          ..inWater = water;
        _summon(cc, sp);
        _log(
          '— ${sp.name} (#${sp.number}, ${sp.mount.name}): '
          '${water ? 'nadando' : 'en tierra'}, la saco con V.',
        );
        _phase = water ? 20 : 2;
        _at = _clock;
      case 2:
        // Montada (como E a su lado).
        if (_clock - _at < 3) return true;
        cc.debugMount();
        if (!cc.riding) return _fail('No se pudo montar a ${_sp.name}.');
        // La de verdad: antes salía la guardada de antes (el Nuevefaroles).
        final got = cc.debugRidden?.genome.species;
        if (got?.number != _sp.number) {
          return _fail('Montó a ${got?.name} en vez de ${_sp.name}.');
        }
        _log('Montado en ${got!.name} (#${got.number}).');
        _phase = jumpMode ? 40 : (idleSeconds > 0 ? 30 : 3);
        _at = _clock;
      case 3:
        // Quieta: atrás, de lado y en 3/4.
        final b = cc.debugRidden;
        final size = b?.genome.size ?? 1;
        final up = r.position.normalized();
        final f = (r.forward - up * r.forward.dot(up))..normalize();
        final side = up.cross(f)..normalize();
        final at = r.position - up * 0.1;
        final d = 1.6 + 1.2 * size;
        final t = _clock - _at;
        final name = _slug(_sp.name);
        if (t > 2 && t < 4) {
          _eye = at - f * d + up * (0.5 + 0.3 * size);
          _look = at;
          if (t > 3.4) _shot('${name}_atras');
        } else if (t >= 4 && t < 6) {
          _eye = at + side * d + up * 0.3;
          _look = at;
          if (t > 5.4) _shot('${name}_lado');
        } else if (t >= 6 && t < 8) {
          _eye = at + (side * 0.7 - f * 0.7) * d + up * (0.6 + 0.3 * size);
          _look = at;
          if (t > 7.4) _shot('${name}_3cuartos');
        } else if (t >= 8) {
          _eye = _look = null;
          game.followOverride(null, null, 0);
          _maxDepth = 0;
          _maxBend = 0;
          _maxHeading = 0;
          _nan = false;
          _phase = 4;
          _at = _clock;
        }
      case 4:
        // A toda carrera hacia el lago, 9 s.
        final up = r.position.normalized();
        var to = _deep! - r.position;
        to -= up * to.dot(up);
        game
          ..debugBoost = true
          ..debugWalk = to.normalized();
        if (w.isWater(up)) {
          _maxDepth = math.max(
            _maxDepth,
            w.surfaceRadius(up) - w.floorRadius(up),
          );
        }
        _measure(cc, r);
        final t = _clock - _at;
        final name = _slug(_sp.name);
        if (t > 6 && t < 7.5) {
          final f = (r.forward - up * r.forward.dot(up))..normalize();
          _eye = r.position - f * 3.5 + up * 1.6;
          _look = r.position + f * 2;
          if (t > 7) _shot('${name}_hacia_el_agua');
        } else if (t >= 7.5 && t < 9) {
          final f = (r.forward - up * r.forward.dot(up))..normalize();
          final side = up.cross(f)..normalize();
          _eye = r.position + side * 4.5 + up * 1.2;
          _look = r.position + f * 1;
          if (t > 8.5) _shot('${name}_orilla_de_lado');
        } else if (t >= 9) {
          _eye = _look = null;
          game
            ..followOverride(null, null, 0)
            ..debugWalk = null
            ..debugBoost = false;
          final g = CreatureGenome(_sp, 1);
          final wade = MountTuning.forGenome(g)?.wadeDepth ?? 0;
          _log(
            'Hacia el lago 9 s: agua más honda bajo la silla '
            '${_maxDepth.toStringAsFixed(2)} u (vadea hasta '
            '${wade.toStringAsFixed(2)}), rapidez al final '
            '${r.speed.abs().toStringAsFixed(2)} u/s; columna dobla hasta '
            '${(_maxBend * 180 / math.pi).toStringAsFixed(0)}°, rumbo '
            'del cuerpo hasta ${(_maxHeading * 180 / math.pi).toStringAsFixed(0)}° '
            'del jinete${_nan ? ', ¡NaN!' : ''}.',
          );
          // La sombra oscura sobre el agua que vio el dueño (§7.3.8):
          // ¿cae aquí la del titán del cielo?
          final ts = CloudRenderer.titanShadow;
          if (ts == null) {
            _log('Sombra del titán del cielo: ninguna cerca.');
          } else {
            final c = vm.Vector3(ts.x, ts.y, ts.z);
            final flat = c.normalized() * r.position.length - r.position;
            _log(
              'Sombra del titán del cielo: su centro a '
              '${flat.length.toStringAsFixed(0)} u del jinete (medio ancho '
              '${ts.w.toStringAsFixed(0)} u, titán a '
              '${(c.length - r.position.length).toStringAsFixed(0)} u de alto).',
            );
          }
          cc.tryMount(); // baja
          _phase = 5;
          _at = _clock;
        }
      case 5:
        if (_clock - _at < 2) return true;
        cc.toggleCompanion(); // la guarda
        return _next();
      case 20:
        // Nadando junto a la acuática: ¿sale «E Montar»?
        final b = cc.debugCompanion;
        if (b == null) {
          if (_clock - _at > 6) return _fail('No salió la acuática.');
          return true;
        }
        final up = r.position.normalized();
        // Quieto flotando, mirando su cuello (como el jugador).
        var to = b.saddleSpine - r.position;
        to -= up * to.dot(up);
        final gap = to.length;
        to.normalize();
        // Se le acerca nadando hasta que la E alcanza (lo que mide
        // `tryMount`: el borde del eslabón más cercano, en 3D). Con la
        // distancia en planta a la silla, a la Manta (ancha y plana) no
        // llegaba y no montaba.
        final (_, edge) = MountPickup.nearestLink(
          b.spine.pos,
          b.spine.radii,
          r.position,
        );
        final near = edge <= MountPickup.bodyGap * 0.7 || gap < 0.3;
        final step = near ? 0.0 : 1.2 * dt;
        final pos = (r.position + to * step).normalized();
        r
          ..position = pos * (w.surfaceRadius(pos) + 0.12)
          ..forward = to
          ..speed = 0
          ..mode = MotionMode.grounded;
        final side = up.cross(to)..normalize();
        _eye = r.position - to * 2.4 + side * 0.9 + up * 1.1;
        _look = b.saddleSpine;
        final camp = CampController.live;
        final aim = camp?.aimOnAction ?? false;
        if (_clock - _at > 5 && near) {
          if (_clock - _at > 6) _shot('${_slug(_sp.name)}_nadando_e_montar');
          if (_clock - _at > 7) {
            _log(
              'Nadando a ${gap.toStringAsFixed(2)} u de su silla y '
              '${edge.toStringAsFixed(2)} u de su borde: '
              '${aim ? 'sale «E Montar»' : 'NO sale el aviso'}.',
            );
            final ok = cc.tryMount();
            _log(ok && cc.riding ? 'E: montado.' : 'E: NO montó.');
            _phase = 21;
            _at = _clock;
          }
        }
        if (_clock - _at > 30) return _fail('No llegó junto a la acuática.');
      case 21:
        if (_clock - _at > 2) {
          _eye = r.position + r.position.normalized() * 2 - r.forward * 4;
          _look = r.position;
          if (_clock - _at > 3) {
            _shot('${_slug(_sp.name)}_montado_desde_el_agua');
          }
        }
        if (_clock - _at > 4) {
          _eye = _look = null;
          game.followOverride(null, null, 0);
          if (idleSeconds > 0 && cc.riding) {
            _phase = 30;
            _at = _clock;
            return true;
          }
          if (cc.riding) cc.tryMount();
          return _next();
        }
      case 30:
        return _idle(cc, r, w);
      case 40:
        return _jump(cc, r, w);
    }
    return true;
  }

  vm.Vector3? _idleFwd, _idleBody, _idlePos;
  bool _ashore = false;
  double _logAt = 0, _shotAt = 0, _worstTurn = 0, _worstBody = 0;
  double _worstGap = 0, _worstAbove = 0;

  /// Montada y quieta [idleSeconds] s (§7.3.8): cada 1 s el giro del
  /// jinete y del cuerpo desde el principio, la distancia de la silla y
  /// lo que asoma del agua; una foto cada 30 s desde atrás y arriba.
  bool _idle(CreatureController cc, FlightState r, FlightWorld w) {
    final b = cc.debugRidden;
    if (b == null) return _fail('Se bajó de ${_sp.name}.');
    final game = cc.game;
    final up = r.position.normalized();
    vm.Vector3 flat(vm.Vector3 v) {
      final f = v - up * v.dot(up);
      return f.length2 > 1e-10 ? f.normalized() : vm.Vector3(0, 0, 0);
    }

    double signed(vm.Vector3 a, vm.Vector3 b) =>
        math.atan2(a.cross(b).dot(up), a.dot(b));
    // Las de agua, primero nadan hasta la orilla (como el dueño: llegó
    // junto a la orilla y se quedó quieto) y ahí empieza la cuenta.
    if (_idleFwd == null && w.isWater(up) && !_ashore) {
      var to = _land! - r.position;
      to -= up * to.dot(up);
      final near = to.length < 3 + 2 * b.genome.size;
      if (!near && _clock - _at < 40) {
        game.debugWalk = to.normalized();
        return true;
      }
      game.debugWalk = null;
      _ashore = true;
      _at = _clock;
      _log('Nadó hasta ${to.length.toStringAsFixed(1)} u de la orilla.');
    }
    if (_clock - _at < 1.5 && _idleFwd == null) return true;
    final t = _clock - _at;
    if (_idleFwd == null) {
      _idleFwd = flat(r.forward);
      _idleBody = flat(b.forward);
      _idlePos = r.position.clone();
      _logAt = _shotAt = 0;
      _worstTurn = _worstBody = _worstGap = _worstAbove = 0;
      _log(
        'Quieta ${idleSeconds.toStringAsFixed(0)} s, montada en '
        '${_sp.name}, ${w.isWater(up) ? 'en el agua' : 'en tierra'}.',
      );
    }
    final turn = signed(_idleFwd!, flat(r.forward));
    final body = signed(_idleBody!, flat(b.forward));
    final seat = MountTuning.saddleHeight(b.genome);
    final gap = (r.position - up * seat).distanceTo(b.saddleSpine);
    var above = 0.0;
    if (w.isWater(up)) {
      final sea = w.surfaceRadius(up);
      for (var k = 0; k < b.spine.count; k++) {
        final q = b.spine.point(k);
        above = math.max(above, (q.length - sea) / b.spine.radii[k]);
      }
    }
    _worstTurn = math.max(_worstTurn, turn.abs());
    _worstBody = math.max(_worstBody, body.abs());
    _worstGap = math.max(_worstGap, gap);
    _worstAbove = math.max(_worstAbove, above);
    _measure(cc, r);
    if (t - _logAt >= 1) {
      _logAt = t;
      String deg(double a) => (a * 180 / math.pi).toStringAsFixed(1);
      _log(
        't=${t.toStringAsFixed(0)} jinete ${deg(turn)}° cuerpo '
        '${deg(body)}° silla ${gap.toStringAsFixed(2)} u asoma '
        '${above.toStringAsFixed(2)} r se movió '
        '${r.position.distanceTo(_idlePos!).toStringAsFixed(2)} u '
        'v=${r.speed.toStringAsFixed(2)} agua=${r.inWater}',
      );
    }
    // La foto: desde atrás y arriba del jinete de hace 30 s.
    final f = _idleFwd!;
    _eye = r.position - f * (3 + 2 * b.genome.size) + up * (2 + b.genome.size);
    _look = r.position;
    if (t - _shotAt >= 30) {
      _shotAt = t;
      _shot('${_slug(_sp.name)}_quieta_${t.round()}s');
    }
    if (t < idleSeconds) return true;
    String deg(double a) => (a * 180 / math.pi).toStringAsFixed(1);
    _log(
      'Resumen ${_sp.name}: el jinete giró hasta ${deg(_worstTurn)}°, el '
      'cuerpo ${deg(_worstBody)}°; silla hasta '
      '${_worstGap.toStringAsFixed(2)} u; asoma hasta '
      '${_worstAbove.toStringAsFixed(2)} radios; columna dobla hasta '
      '${deg(_maxBend)}°${_nan ? ', ¡NaN!' : ''}.',
    );
    _idleFwd = null;
    _ashore = false;
    _eye = _look = null;
    game.followOverride(null, null, 0);
    cc.tryMount();
    _phase = 5;
    _at = _clock;
    return true;
  }

  /// Salto en curso (§4.3.2): 0 quieta, 1 corriendo.
  int _jumpRun = 0;
  double _jumpAt = -1, _leapAt = -1, _peakAir = 0, _lastAir = 0;
  double _restBack = 0, _lowBack = double.infinity, _freezeUntil = 0;
  vm.Vector3? _runDir;
  final Set<String> _jumpShots = {};

  /// Montada: 2 s quieta, salta; luego corre 2,5 s y salta corriendo. En
  /// cada instante del salto el mundo se para 1,2 s (como el parón de un
  /// golpe) y sale la foto de lado; anota el alto del salto, lo que baja
  /// el lomo al aterrizar y si hubo NaN.
  bool _jump(CreatureController cc, FlightState r, FlightWorld w) {
    final b = cc.debugRidden;
    if (b == null) return _fail('Se bajó de ${_sp.name}.');
    final game = cc.game;
    final up = r.position.normalized();
    final seat = MountTuning.saddleHeight(b.genome);
    final air = r.position.length - (w.surfaceRadius(up) + seat);
    final t = _clock - _at;
    final run = _jumpRun == 1;
    final name = '${_slug(_sp.name)}_${run ? 'corriendo' : 'quieta'}';
    _measure(cc, r);
    // Por el llano, en el rumbo que se midió.
    var f = _runDir! - up * _runDir!.dot(up);
    f = f.normalized();
    // La cámara de lado y lejos: entra entera, con el salto (~2 u) y la
    // cola. Mira a media altura del salto, sobre el suelo bajo el jinete.
    final side = up.cross(f)..normalize();
    final ground = r.position - up * (air + seat);
    final size = b.genome.size;
    final d = 6 + 3.5 * size;
    _eye = ground + side * d + up * (1.2 + 0.6 * size) - f * 0.6;
    _look = ground + up * (1.0 + 0.5 * size);
    if (_clock < _freezeUntil) return true;
    // Quieta, un paso casi nulo: [debugJump] solo cuenta con [debugWalk].
    game.debugWalk = run ? f : f * 0.001;
    void freeze(String what) {
      if (!_jumpShots.add(what)) return;
      game.slowTime(1.2, 0);
      _freezeUntil = _clock + 1.2;
      // El reloj del salto no cuenta lo congelado.
      _jumpAt += 1.2;
      if (_leapAt >= 0) _leapAt += 1.2;
      if (_landAt != null) _landAt = _landAt! + 1.2;
      _shot('${name}_$what');
      _log(
        '  $what: jinete a ${air.toStringAsFixed(2)} u del suelo, '
        'cuerpo.lift ${b.lift.toStringAsFixed(2)} u, '
        'v=${r.speed.toStringAsFixed(2)}.',
      );
    }

    if (_jumpAt < 0) {
      if (t > 1 && t < 1.6) _restBack = _back(b);
      if (t < (run ? 2.5 : 2)) return true;
      _jumpAt = t;
      _peakAir = _lastAir = 0;
      _leapAt = -1;
      _lowBack = double.infinity;
      _jumpShots.clear();
      game.debugJump = true;
      _log('— ${_sp.name}: salta ${run ? 'corriendo' : 'quieta'}.');
      return true;
    }
    if (t > _jumpAt + 0.15) game.debugJump = false;
    if (b.leaping && _leapAt < 0) _leapAt = t;
    if (_leapAt >= 0) {
      final lt = t - _leapAt;
      _peakAir = math.max(_peakAir, air);
      if (b.leaping) {
        if (lt >= 0.05) freeze('1_despegue');
        if (lt >= 0.18 && air > _lastAir) freeze('2_subiendo');
        if (air < _lastAir - 1e-4 && _peakAir > 0.05) freeze('3_arriba');
        if (air < _lastAir && air < 0.6 * _peakAir) freeze('4_cayendo');
      } else {
        _lowBack = math.min(_lowBack, _back(b));
        if (!_jumpShots.contains('5_aterriza') && lt > 0) {
          _landAt ??= t;
          if (t - _landAt! >= 0.08) freeze('5_aterriza');
        }
      }
    }
    _lastAir = air;
    if (t < _jumpAt + 3.5) return true;
    game.debugWalk = null;
    _log(
      '  Resumen: salto de ${_peakAir.toStringAsFixed(2)} u '
      '(${(_peakAir / b.genome.legLength).toStringAsFixed(2)} patas); el '
      'lomo bajó ${(_restBack - _lowBack).toStringAsFixed(2)} u al '
      'aterrizar (de pie a ${_restBack.toStringAsFixed(2)} u); '
      'fotos ${_jumpShots.length}/5${_leapAt < 0 ? ', ¡no saltó!' : ''}'
      '${_nan ? ', ¡NaN!' : ''}.',
    );
    _jumpAt = -1;
    _landAt = null;
    _at = _clock;
    if (!run) {
      _jumpRun = 1;
      return true;
    }
    _jumpRun = 0;
    _eye = _look = null;
    game.followOverride(null, null, 0);
    cc.tryMount();
    _phase = 5;
    return true;
  }

  double? _landAt;

  /// `--foto-salto`: el llano donde salta.
  vm.Vector3? _flat;

  /// Saca con V a [sp], nueva en el grupo.
  void _summon(CreatureController cc, SpeciesDef sp) {
    // Con el grupo lleno (el guardado), la nueva iría al establo y V
    // sacaría otra (`--prueba` no guarda).
    if (cc.party.party.length >= CompanionParty.size) {
      cc.party.party.removeLast();
    }
    cc.party.add(Companion(genome: CreatureGenome(sp, 1), name: sp.name));
    cc.debugSummon(cc.party.party.length - 1);
  }

  /// Un llano cerca de [from] (anillos de 8 u hasta 600 u): 32 u en línea
  /// recta sin agua, con la tierra a ±0,4 u de la del principio, 3 u a
  /// cada lado. Devuelve el principio, el rumbo y el desnivel.
  (vm.Vector3, vm.Vector3, double)? _flatRun(FlightWorld w, vm.Vector3 from) {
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
          for (var x = 0.0; x <= 32 && worst <= 0.4; x += 2) {
            for (final y in [-3.0, 0.0, 3.0]) {
              final q = (up * h0 + dir * x + side * y).normalized();
              worst = w.isWater(q)
                  ? 99
                  : math.max(worst, (w.surfaceRadius(q) - h0).abs());
            }
          }
          if (worst <= 0.4) return (up * h0, dir, worst);
        }
      }
    }
    return null;
  }

  /// Alto del lomo (eslabón del medio) sobre el suelo.
  static double _back(CreatureBody b) {
    final m = b.spine.point(b.spine.count ~/ 2);
    return b.ground.heightOf(m.x, m.y, m.z);
  }

  double _wait = 0, _waitLog = 0;

  /// Lo que se espera al empezar, al registro cada 10 s (para saber por
  /// qué no arranca).
  bool _waiting(String why) {
    if (_wait - _waitLog >= 10) {
      _waitLog = _wait;
      _log('Esperando (${_wait.toStringAsFixed(0)} s): $why.');
    }
    return true;
  }

  bool _next() {
    _index++;
    if (_index >= species.length) {
      _log('Fin.');
      _write('estado.txt', 'fin');
      return false;
    }
    _phase = 1;
    _at = _clock;
    return true;
  }

  /// Lo que se mide del cuerpo montado: doblez de la columna (el tramo
  /// más torcido respecto del primero), rumbo y NaN.
  void _measure(CreatureController cc, FlightState r) {
    final b = cc.debugRidden;
    if (b == null) return;
    for (final v in b.frames) {
      if (!v.isFinite) _nan = true;
    }
    final p = b.spine.pos;
    vm.Vector3 seg(int i) => vm.Vector3(
      p[i * 3 + 3] - p[i * 3],
      p[i * 3 + 4] - p[i * 3 + 1],
      p[i * 3 + 5] - p[i * 3 + 2],
    )..normalize();
    final first = seg(0);
    for (var i = 1; i + 1 < b.spine.count; i++) {
      _maxBend = math.max(
        _maxBend,
        math.acos(seg(i).dot(first).clamp(-1.0, 1.0)),
      );
    }
    final up = r.position.normalized();
    final bf = b.forward - up * b.forward.dot(up);
    final rf = r.forward - up * r.forward.dot(up);
    if (bf.length2 > 1e-8 && rf.length2 > 1e-8) {
      _maxHeading = math.max(
        _maxHeading,
        math.acos(bf.normalized().dot(rf.normalized()).clamp(-1.0, 1.0)),
      );
    }
  }

  static String _slug(String name) => name
      .toLowerCase()
      .replaceAll(RegExp('[áà]'), 'a')
      .replaceAll(RegExp('[éè]'), 'e')
      .replaceAll(RegExp('[íì]'), 'i')
      .replaceAll(RegExp('[óò]'), 'o')
      .replaceAll(RegExp('[úù]'), 'u')
      .replaceAll('ñ', 'n')
      .replaceAll(RegExp('[^a-z0-9]+'), '_');

  /// La tierra más cerca de [from] (anillos de 2 u).
  vm.Vector3? _nearestLand(FlightWorld w, vm.Vector3 from, double most) {
    final up = from.normalized();
    final t = _tangent(up), b = up.cross(t)..normalize();
    for (var r = 2.0; r < most; r += 2) {
      final n = math.max(8, (2 * math.pi * r / 2).ceil());
      for (var k = 0; k < n; k++) {
        final a = 2 * math.pi * k / n;
        final p = (from + t * (r * math.cos(a)) + b * (r * math.sin(a)))
            .normalized();
        if (!w.isWater(p)) return p * w.surfaceRadius(p);
      }
    }
    return null;
  }

  /// Agua de ≥ [depth] u de hondo, con lo mismo a 10 u a los lados.
  vm.Vector3? _deepWater(FlightWorld w, vm.Vector3 from, double depth) {
    final up = from.normalized();
    final t = _tangent(up), b = up.cross(t)..normalize();
    for (var r = 0.0; r < 1500; r += 12) {
      final n = math.max(1, (2 * math.pi * r / 12).ceil());
      for (var k = 0; k < n; k++) {
        final a = 2 * math.pi * k / n;
        final p = (from + t * (r * math.cos(a)) + b * (r * math.sin(a)))
            .normalized();
        if (!w.isWater(p) || w.surfaceRadius(p) - w.floorRadius(p) < depth) {
          continue;
        }
        var open = true;
        for (final o in [t, -t, b, -b]) {
          final p2 = (p * w.surfaceRadius(p) + o * 10).normalized();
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
