import 'dart:math' as math;

import 'package:vector_math/vector_math.dart' as vm;

import '../../building/domain/blueprints.dart';
import '../../building/domain/build_materials.dart';
import '../../building/domain/pieces.dart';
import '../../building/presentation/building_controller.dart';
import '../../camp/presentation/camp_controller.dart';
import '../../camp/presentation/camp_view.dart';
import '../../colossi/domain/colossus_collider.dart';
import '../../colossi/domain/colossus_kinds.dart';
import '../../colossi/domain/colossus_pathfinder.dart';
import '../../colossi/domain/colossus_walker.dart';
import '../../colossi/presentation/colossus_controller.dart';
import '../../creatures/domain/creature_family.dart';
import '../../creatures/domain/planet_codex.dart';
import '../../creatures/presentation/creature_controller.dart';
import '../../flight/domain/flight_input.dart';
import '../../flight/domain/flight_state.dart';
import '../../flight/presentation/follow_camera.dart';
import '../../interaction/presentation/target_outline.dart';
import '../../inventory/domain/item_catalog.dart';
import '../../mount/domain/ride.dart';
import '../../inventory/domain/inventory.dart';
import '../../player/presentation/hand_view.dart';
import '../../planet/domain/biome.dart';
import '../../planet/domain/world_atlas.dart';
import '../../resources/data/scenery_tree_source.dart';
import '../../resources/domain/resource_nodes.dart';
import '../../scenery/data/scenery_placement.dart' show canopyCover;
import '../../scenery/presentation/scenery_renderer.dart';
import '../../sky/domain/day_cycle.dart';
import '../../villages/presentation/village_controller.dart';
import '../../weather/presentation/weather_rig.dart';
import '../../wildlife/domain/game_animals.dart';
import '../../wildlife/presentation/fauna_photo.dart';
import '../../wildlife/presentation/wild_controller.dart';
import '../../world/presentation/world_game.dart';
import '../domain/lake_view.dart';
import 'trailer_capture.dart';

part 'titan_clip_fp.dart';

/// `--toma <nombre>` y `--tomas-fotos` (`trailer.md` §6.2): las tomas
/// sueltas de los titanes y de los momentos tranquilos, para las redes.
/// Cada una busca su lugar, espera el terreno completo y corre su cámara.
class TitanClip {
  TitanClip(this.game, this.camp, this.view, this.note);

  /// Las tomas, con sus segundos, en el orden en que se fotografían (las
  /// montadas al final: el ave no se baja).
  static const all = {
    'suelo': 8.0,
    'lomo': 8.0,
    'cielo': 7.0,
    'amanecer': 7.0,
    'caricia': 5.0,
    'pesca': 5.0,
    'prado': 5.0,
    'mirar': 7.5,
    'casa': 5.0,
    'tala': 7.0,
    'obra': 6.5,
    'aldea': 7.0,
    'cabeza': 10.0,
    'cierre': 7.0,
    'mar': 6.0,
    'vuelo': 6.0,
  };

  /// Las pedidas (`--toma a,b`; sin nada, todas) y si solo van las fotos.
  static List<String> wanted = const [];
  static bool on = false, stills = false;

  final WorldGame game;
  final CampController camp;
  final LakeView view;
  final void Function(String) note;

  static const _cycle = DayCycle();

  int _index = 0;
  bool _ready = false, _rolling = false;
  double _wait = 0, _t = 0, _after = 0;
  bool _did = false, _moved = false;
  int _snaps = 0;

  // El lugar de la toma: de pie, hacia dónde, el suelo del titán.
  vm.Vector3 _spot = vm.Vector3.zero(), _to = vm.Vector3.zero();
  vm.Vector3 _sun = vm.Vector3.zero();
  double _h0 = 7, _h1 = 7, _hourNow = 7;
  ColossusWalker? _titan;
  ColossusKind? _kind;
  String? _wild;
  vm.Vector3? _last;

  // De las tomas nuevas (`titan_clip_fp.dart`).
  vm.Vector3? _walk, _aim, _aimAtPiece;
  ResourceNode? _tree;
  SceneryTreeSource? _trees;
  double _camSide = 1.7;
  double _fellAt = 0;
  int _built = 0;

  static bool get _tall => TrailerCapture.vertical;
  List<String> get _list => wanted.isEmpty ? all.keys.toList() : wanted;
  String get name => _list[_index];
  double get seconds => (_tall ? _tallSeconds[name] : null) ?? all[name]!;

  /// En vertical, con un segundo de más a cada lado de lo que se usa.
  static const _tallSeconds = {
    'mirar': 8.0,
    'vuelo': 8.0,
    'casa': 7.0,
    'aldea': 8.5,
    'mar': 7.5,
    'cielo': 6.0,
    'amanecer': 8.0,
    'cierre': 9.0,
  };
  FlightState get _r => game.localState.rider;
  double get _sea => game.flightWorld.seaRadius;

  /// Antes de grabar una toma: true cuando ya está todo en su lugar.
  bool prepare(double dt) {
    _wait += dt;
    if (!_ready) {
      if (!_setup(dt)) {
        if (_wait > 60) throw StateError('$name: no se pudo preparar.');
        return false;
      }
      _ready = true;
      _wait = 0;
      return false;
    }
    _apply(0, dt);
    if (_wait > 180) throw StateError('$name: el terreno no terminó.');
    // El reloj usa el lugar del cuadro anterior: otra vez, ya parado aquí.
    if (_wait < 2 && name != 'amanecer') game.setHour(_hourNow);
    const need = 6.0;
    if (_wait < need || !game.terrainSettled) return false;
    // La caña se lanza un poco antes; la hora, otra vez exacta.
    if (_after == 0) {
      _beforeRoll();
      note('$name: lista a los ${_wait.toStringAsFixed(0)} s.');
    }
    _after += dt;
    // El titán quieto tarda unos segundos en volver a su paso.
    return _after >
        switch (name) {
          'pesca' => 4,
          'suelo' || 'amanecer' || 'mirar' || 'casa' => 7,
          _ => 1,
        };
  }

  /// Un cuadro de la toma. True: terminó.
  bool frame(double dt, double t) {
    _apply(t, dt);
    if (t < seconds) return false;
    game.followOverride(null, null, 0);
    return true;
  }

  /// Las fotos de todas: dos o tres cuadros de cada una.
  bool photos(double dt) {
    if (!_rolling) {
      if (!prepare(dt)) return false;
      _rolling = true;
      _t = 0;
      _snaps = 0;
    }
    _t += dt;
    _apply(_t, dt);
    const at = [0.12, 0.5, 0.92];
    if (_snaps < at.length && _t >= at[_snaps] * seconds) {
      _snaps++;
      TrailerCapture.grab(name: '${name}_$_snaps');
    }
    if (_t < seconds) return false;
    _reset();
    return ++_index >= _list.length;
  }

  void _reset() {
    final w = _wild;
    if (w != null) CreatureController.live?.debugRemoveWild(w);
    for (var i = 0; i < 9; i++) {
      WildController.live?.debugRemove(992000 + i);
    }
    _wild = null;
    _ready = _rolling = _did = false;
    _wait = _after = 0;
    _last = _walk = _aim = _aimAtPiece = null;
  }

  // ── Preparar cada toma ─────────────────────────────────────────────

  bool _setup(double dt) {
    if (_wait <= dt * 1.5) {
      game
        ..footFirstPerson = false
        ..firstPersonView = false;
      camp.hideHands = () => true;
      TargetOutline.hidden = true;
      HandView.shotShift = !_tall
          ? 0
          : name == 'tala'
          ? 0.5
          : 0.4;
      game.weather?.force(0, game.worldTime - 60);
      // El amanecer aclara parejo: sin luciérnagas (su luz late sobre el
      // pasto pegado a la cámara) y sin nubes (con las horas corriendo en
      // 8 s, sus sombras lo barrerían).
      CampView.noFlies = name == 'amanecer';
      WeatherRig.photoCoverage = name == 'amanecer' ? 0 : null;
    }
    final flies = const {
      'cabeza',
      'cierre',
      'mar',
      'vuelo',
      'aldea',
    }.contains(name);
    WorldGame.hideBird = !flies;
    if (flies && !_mountBird()) return false;
    switch (name) {
      case 'suelo':
        if (!_stillTitan()) return false;
        final d = _tall ? [500.0, 540.0] : [460.0, 500.0, 540.0];
        if (!_groundSpot(d, const [0.8, 1.0, 1.15, 1.3], null)) {
          return false;
        }
        _stand(_spot, _to);
        _hour(_goldenHour(_spot.normalized(), _to, eye: _spot));
      case 'amanecer':
        if (!_stillTitan()) return false;
        final up = _titan!.center.normalized();
        final dawn = _flat(
          up,
          _cycle.sunDirection(
            _cycle.secondsForLocalHour(up, game.worldTime, 6),
          ),
        );
        final d = _tall
            ? [600.0, 660.0, 720.0]
            : [400.0, 480.0, 560.0];
        final turn = [for (var a = 0.0; a < 6.2; a += 0.35) a];
        if (!_groundSpot(d, turn, dawn, clearAt: _hourAt(up, -15, 2, 9))) {
          return false;
        }
        _stand(_spot, _to);
        final here = _spot.normalized();
        _h0 = _hourAt(here, -15, 2, 9);
        _h1 = _hourAt(here, -1.5, 2, 9);
        _hour(_h0);
      case 'lomo':
        _pickTitan(TitanRealm.tierra);
        final k = _kind!, w = _titan!;
        final at = vm.Vector3(6 * k.scale, 0, k.shellL * 0.74 * k.scale);
        if (!ColossusController.live!.standOnDeck(w, at.x, at.z)) return false;
        // Sol de frente y a un costado: con él detrás, el lomo quedaba negro.
        _hour(_goldenHour(w.center.normalized(), _flat(w.up, -w.forward)));
      case 'cielo':
        _pickTitan(TitanRealm.cielo);
        final w = _titan!;
        if (!ColossusController.live!.standOnDeck(w, 0, 0)) return false;
        _hour(_hourAt(w.center.normalized(), 5, 15, 21, falling: true));
        game.weather?.force(0.22, game.worldTime - 60);
        _sun = _flat(
          w.center.normalized(),
          _cycle.sunDirection(game.worldTime),
        );
      case 'caricia':
        final (at, dir) = _flatPlace();
        _spot = at;
        _to = dir;
        _stand(at, dir);
        _hour(_goldenHour(at.normalized(), _across(at, dir), high: 0.16));
        final cc = CreatureController.live!;
        final sp = _friend();
        final up = at.normalized();
        final near = (at + dir * (0.14 + sp.bodyLength * sp.maxSize * 0.5))
            .normalized();
        _wild = cc.debugSpawnWild(
          sp,
          near * game.flightWorld.surfaceRadius(near),
          seed: 1313,
          heading: up.cross(dir) * 0.6 - dir,
        );
        cc
          ..debugSetTrust(_wild!, 45)
          ..debugHold(_wild!);
        // Con la mano vacía.
        for (var i = 0; i < Inventory.hotbarSize; i++) {
          if (camp.inventory.slots[i] == null) {
            camp.select(i);
            break;
          }
        }
        note('caricia: ${sp.name}, largo ${sp.bodyLength}.');
      case 'pesca':
        _spot = view.stand;
        _to = view.look.clone();
        _stand(_spot, _to);
        _hour(_goldenHour(_spot.normalized(), _to));
        final inv = camp.inventory;
        if (inv.count(Items.cana) == 0) inv.add(Items.cana, 1);
        final slot = inv.bringToBar(
          Items.cana,
          swapWith: () => camp.selected.value,
        );
        if (slot != null) camp.select(slot);
        WildController.live?.debugNoBite = true;
      case 'prado':
        final (at, dir) = _flatPlace();
        _spot = at;
        _to = dir;
        // El viajero, detrás de la cámara.
        _stand(at - dir * 2.5, dir);
        _hour(_goldenHour(at.normalized(), _across(at, dir), high: 0.16));
        final up = at.normalized(), side = up.cross(dir)..normalize();
        final rnd = math.Random(5);
        const herd = [
          Animals.deer, Animals.deer, Animals.sheep, //
          Animals.deer, Animals.sheep, Animals.deer,
          Animals.deer, Animals.sheep, Animals.sheep,
        ];
        for (var i = 0; i < herd.length; i++) {
          final a = rnd.nextDouble() * 2 * math.pi;
          WildController.live?.debugPlace(
            herd[i],
            at +
                dir * (3.2 + i * 0.7) +
                side * ((rnd.nextDouble() * 2 - 1) * (2.0 + i * 0.35)),
            dir * math.cos(a) + side * math.sin(a),
            id: 992000 + i,
            frozen: false,
          );
        }
      case 'cabeza':
        _pickTitan(TitanRealm.tierra);
        _hour(
          _goldenHour(
            _titan!.center.normalized(),
            _flat(_titan!.up, -_titan!.right),
            clouds: _cloudyAhead,
          ),
        );
      case 'cierre':
        _pickTitan(TitanRealm.tierra);
        final c = _titan!.center, up = c.normalized();
        _h0 = _hourAt(up, 9, 15, 21, falling: true);
        final sun = _flat(
          up,
          _cycle.sunDirection(
            _cycle.secondsForLocalHour(up, game.worldTime, _h0),
          ),
        );
        // Con el sol a un costado: de frente, la bruma borraba al titán.
        final fwd = _flat(up, _titan!.forward);
        var best = -1e9;
        for (var a = 0.0; a < 6.28; a += 0.1) {
          final to = sun * math.cos(a) + up.cross(sun) * math.sin(a);
          final off = math.acos(to.dot(sun).clamp(-1.0, 1.0));
          final score = -(off - 1.35).abs() - 1.6 * to.dot(fwd).abs();
          if (score > best) {
            best = score;
            _to = _flat(up, to);
          }
        }
        _spot = c + fwd * (_tall ? 235.0 : 0.0) - _to * (_tall ? 760.0 : 620.0);
        _hour(_h0);
      default:
        if (!_setupNew()) return false;
    }
    _apply(0, dt);
    return true;
  }

  void _beforeRoll() {
    ColossusController.shotHold = false;
    if (name == 'casa') _pickHouseSide();
    if (name == 'pesca') WildController.live?.debugCast(0.7);
  }

  // ── Cada cuadro ────────────────────────────────────────────────────

  void _apply(double t, double dt) {
    switch (name) {
      case 'suelo':
        _behindTraveler(t, _tall ? 3.6 : 3.0, 0.42);
      case 'amanecer':
        final k = _smooth(t / seconds);
        game.setHour(_h0 + (_h1 - _h0) * k);
        _behindTraveler(t, _tall ? 4.6 : 4.0, 0.36);
      case 'lomo':
        final pose = ColossusPose.of(_titan!);
        final p = _r.position, up = _titan!.up;
        // Empieza a la espalda del viajero y se aleja subiendo, hasta que
        // se ven el lomo, el cuello y la cabeza (de cerca, el cuello solo
        // parecía una roca).
        final k = _kind!, d = k.dims, u = _smooth(t / seconds);
        final far = 3.0 * math.pow(_tall ? 60 : 45, u);
        final high = 1.1 * math.pow(_tall ? 85 : 62, u);
        final fwd = pose.forward, side = pose.right;
        final l = pose.toLocal(
          p - fwd * far + side * (0.35 * far * u + 0.5) + up * high,
        ); // Nunca bajo el lomo (se cortaba por dentro).
        final deck = k.shellTop(l.x / k.scale, l.z / k.scale) ?? 0;
        l.y = math.max(l.y, deck * k.scale + 0.8);
        final eye = pose.toWorld(l);
        final head = pose.toWorld(
          vm.Vector3(
            0,
            (d.neckBaseY + d.neck * math.sin(d.neckPitch)) * k.scale,
            (d.neckBaseZ + d.neck * math.cos(d.neckPitch)) * k.scale,
          ),
        );
        final near = (p + fwd * 3 + up * 0.3 - eye).normalized();
        final wide = (p * 0.55 + head * 0.45 - eye).normalized();
        game.followOverride(eye, (near * (1 - u) + wide * u)..normalize(), 1);
      case 'cielo':
        final w = _titan!, k = _kind!, up = w.center.normalized();
        final span =
            math.max(
              k.shellL * 2 + k.dims.neck + k.dims.tail,
              k.shellW * 2 * 1.6,
            ) *
            k.scale;
        final a = 0.7 + 0.035 * t;
        final back = _sun * math.cos(a) + up.cross(_sun) * math.sin(a);
        final eye = w.center - back * (span * (_tall ? 2.0 : 1.05)) + up * 45;
        game.followOverride(eye, (w.center + up * 15 - eye)..normalize(), 1);
      case 'caricia':
        _hold(_spot, _to);
        if (t > 0.7 && !_did) {
          _did = true;
          final offers = CreatureController.live!.interactOffers().where(
            (o) => '${o.key}'.startsWith('acariciar:'),
          );
          note('caricia: ${offers.isEmpty ? 'no salió' : 'sí'}.');
          if (offers.isNotEmpty) offers.first.act();
        }
        final up = _spot.normalized(), side = _across(_spot, _to);
        final mid = _spot + _to * (_tall ? 0.07 : 0.42) + up * 0.3;
        final eye = _dry(
          mid -
              side * ((_tall ? 3.0 : 1.75) - 0.05 * t) -
              _to * ((_tall ? 0.15 : 0.5) - 0.06 * t) +
              up * 0.22,
        );
        game.followOverride(eye, (mid - eye)..normalize(), 1);
      case 'pesca':
        final up = _spot.normalized(), side = up.cross(_to)..normalize();
        final eye = _dry(
          _r.position -
              _to * ((_tall ? 3.0 : 2.6) - 0.06 * t) -
              side * (_tall ? 0.45 : 1.0) +
              up * 0.55,
        );
        game.followOverride(
          eye,
          (_r.position + _to * 1.5 + up * 0.42 - eye)..normalize(),
          1,
        );
      case 'prado':
        final up = _spot.normalized(), side = up.cross(_to)..normalize();
        final eye = _dry(_spot + side * (0.12 * t - 0.3) + up * 0.75);
        game.followOverride(eye, (_to - up * 0.07)..normalize(), 1);
      case 'cabeza':
        _besideHead(t, dt);
      case 'cierre':
        final up0 = _spot.normalized();
        final p = _spot + _flat(up0, _to) * (15 * t);
        final up = p.normalized();
        final titan = _titan!.center;
        final high = math.max(
          _ground(up) + (_tall ? 55 : 32),
          titan.length + _kind!.height * (_tall ? 0.2 : 0.08),
        );
        // En horizontal, más bajo (desde arriba, la explanada del lomo se
        // veía como un corte) y con el ave cruzando en una curva.
        final sweep = _tall ? 0.0 : 0.22 * math.sin(t * 0.55 + 0.5);
        final at =
            up * (high + 1.2 * math.sin(t * 0.7)) +
            up.cross(_flat(up, _to)) * (_tall ? 0 : 5 * math.sin(t * 0.55));
        final to = _flat(up, _to + up.cross(_flat(up, _to)) * sweep);
        _fly(at, to, dt, t);
        final ahead = _flat(up, _to), side = up.cross(ahead)..normalize();
        final eye = at - ahead * (_tall ? 13 : 9) + up * (_tall ? 3.4 : 2.2) + side * 1.2;
        game.followOverride(
          eye,
          (ahead + up * (_tall ? 0.03 : 0.06))..normalize(),
          1,
        );
      default:
        _applyNew(t, dt);
    }
  }

  /// La cámara baja detrás del viajero, con el titán alzándose enfrente:
  /// se corre muy despacio de costado. [rise]: a qué fracción de la altura
  /// a la que se ve su cima apunta.
  void _behindTraveler(double t, double back, double rise) {
    _hold(_spot, _to);
    final up = _spot.normalized();
    // En vertical no cabe entero: del hombro a la cabeza.
    final ahead = !_tall ? 0.0 : name == 'suelo' ? 165.0 : 30.0;
    final c = _titan!.center + _titan!.forward * ahead;
    final to = _flat(up, c - _spot);
    final side = to.cross(up)..normalize();
    var eye = _spot - to * back + side * ((_tall ? 0.35 : 0.95) - 0.05 * t);
    final e = eye.normalized();
    eye = e * (math.max(_ground(e), _spot.length - 0.4) + 0.5);
    final top = math.atan2(
      _kind!.height * 0.9 - (_spot.length - _foot(c)),
      (c - _spot).length,
    );
    game.followOverride(eye, (to + up * math.tan(top * rise))..normalize(), 1);
  }

  /// El ave a la par del titán, del hombro a pasarle la cabeza.
  void _besideHead(double t, double dt) {
    final w = _titan!, k = _kind!, d = k.dims, s = k.scale;
    final pose = ColossusPose.of(w);
    final headZ =
        (d.neckBaseZ + d.neck * math.cos(d.neckPitch) + d.head * 0.5) * s;
    final headY = (d.neckBaseY + d.neck * math.sin(d.neckPitch)) * s;
    vm.Vector3 at(double t) {
      final u = t / seconds;
      final x =
          k.shellW * s * 0.95 +
          26 +
          (62 * s - k.shellW * s * 0.95) * _smooth(u * 1.15);
      final p = pose.toWorld(
        vm.Vector3(
          x,
          headY + 26 - 10 * _smooth(u) + 1.5 * math.sin(t * 0.8),
          headZ - 105 + 16 * t,
        ),
      );
      final up = p.normalized();
      return up * math.max(p.length, _ground(up) + 14);
    }

    final p = at(t), up = p.normalized();
    final to = _flat(up, at(t + 0.2) - p);
    _fly(p, to, dt, t);
    final out = _flat(up, pose.right);
    final head = pose.toWorld(vm.Vector3(0, headY, headZ));
    final eye = p + out * (_tall ? 9 : 7) - to * (_tall ? 11 : 8) + up * 2;
    // Entre los dos; al dejar atrás la cabeza, sigue al ave.
    final k2 = 0.4 * (1 - _smooth((t / seconds - 0.45) / 0.5));
    final look =
        (p + to * 5 - eye).normalized() * (1 - k2) +
        (head - eye).normalized() * k2;
    game.followOverride(eye, look..normalize(), 1);
  }

  /// Lleva el ave montada a [at], hacia [to].
  void _fly(vm.Vector3 at, vm.Vector3 to, double dt, double t) {
    final b = game.localState.bird.body;
    final last = _last;
    b.position.setFrom(at);
    b
      ..forward = to.clone()
      ..mode = MotionMode.airborne
      ..climb = 0
      ..speed = last == null || dt <= 0
          ? 14
          : ((at - last).length / dt).clamp(8.0, 24.0);
    _last = at.clone();
  }

  /// Los controles del ave: aletea a ratos y planea.
  FlightInput input() => FlightInput(
    walk: _walk?.clone(),
    action:
        _ready && game.localState.mounted && (_wait + _t + _after) % 2.6 < 0.7,
  );

  // ── Ayudas ─────────────────────────────────────────────────────────

  bool _mountBird() {
    final ride = game.localState;
    if (ride.mounted) return true;
    if (!_did) {
      _did = true;
      final (at, dir) = _flatPlace();
      _spot = at;
      _to = dir;
      _stand(at, dir);
      if (ride.status == BirdStatus.wild) ride.status = BirdStatus.tame;
      final side = (at + _across(at, dir) * 1.5).normalized();
      if (!game.summonBird(
        side * game.flightWorld.surfaceRadius(side),
        dir.clone(),
      )) {
        note('$name: no se pudo invocar el ave.');
      }
      _t = _wait;
    }
    if (_wait - _t > 1.5 && !ride.mounting) game.interact(aimed: true);
    return false;
  }

  /// El titán de tierra, ya quieto (para elegir el lugar con él a la
  /// vista). Primero el viajero va a su lomo: de lejos avanza sin pasos.
  bool _stillTitan() {
    if (!_did) {
      _pickTitan(TitanRealm.tierra);
      if (!ColossusController.live!.standOnDeck(_titan!, 0, 0)) return false;
      ColossusController.shotHold = true;
      _did = true;
    }
    return _titan!.stopped;
  }

  void _pickTitan(TitanRealm realm) {
    final me = _r.position;
    final all =
        ColossusController.live!.titans
            .where((t) => t.kind.realm == realm)
            .toList()
          ..sort(
            (a, b) => a.walker.center
                .distanceTo(me)
                .compareTo(b.walker.center.distanceTo(me)),
          );
    if (all.isEmpty) throw StateError('$name: sin titán de ${realm.name}.');
    // Uno solo para todas las de tierra (la tortuga del inicio si está).
    // Del mar, la caracola: del cangrejo solo asomaban las patas.
    final t = all.firstWhere(
      (t) => t.kind == ColossusKind.tortuga || t.kind == ColossusKind.caracola,
      orElse: () => all.first,
    );
    _titan = t.walker;
    _kind = t.kind;
    if (realm == TitanRealm.tierra) _toMeadow();
    note(
      '$name: ${t.kind.label}, alto ${t.kind.height.toStringAsFixed(0)} u, '
      'a ${t.walker.center.distanceTo(me).toStringAsFixed(0)} u.',
    );
  }

  /// Adelanta al titán por su propia ruta hasta el tramo más abierto (un
  /// prado sin picos alrededor): camina por todo el continente.
  void _toMeadow() {
    if (_moved) return;
    _moved = true;
    final w = _titan!, world = game.flightWorld, route = w.route;
    var best = double.infinity, at = w.distance;
    for (var d = w.distance; d < route.length - 700; d += 60) {
      final dir = route.at(d);
      final h0 = _ground(dir);
      final head = _flat(dir, route.at(d + 30) - dir);
      final side = dir.cross(head)..normalize();
      var rough = 0.0, cover = 0.0, wet = 0;
      for (final ring in const [120.0, 260.0, 420.0]) {
        for (var i = 0; i < 12; i++) {
          final a = i * math.pi / 6;
          final q =
              (dir * h0 + (head * math.cos(a) + side * math.sin(a)) * ring)
                  .normalized();
          final g = _ground(q);
          rough += (g - h0).abs() / ring;
          if (world.isWater(q)) {
            wet++;
          } else {
            cover += canopyCover(
              q * g,
              world.sampler.sample(q.x, q.y, q.z).biome,
              g - _sea,
            ).cover;
          }
        }
      }
      final score = rough / 36 * 6 + cover / 36 * 1.2 + (wet > 14 ? 1 : 0);
      if (score < best) {
        best = score;
        at = d;
      }
    }
    if (at - w.distance < 60) return;
    note(
      'Titán: ${(at - w.distance).toStringAsFixed(0)} u más adelante en su '
      'ruta de ${route.length.toStringAsFixed(0)} (abierto ${best.toStringAsFixed(2)}).',
    );
    w.place(
      ColossusRoute([
        for (var d = at; d <= route.length; d += 20) route.at(d),
      ], route.planetRadius),
    );
    // Que su centro ya sea el nuevo (`cierre` apuntaba al lugar viejo).
    w.update(0);
  }

  /// Un lugar despejado cerca del titán, lejos de ruinas y santuarios:
  /// a alguna de [dists] y girado [angles] de su rumbo. Con [toward], que
  /// el titán quede en esa dirección.
  bool _groundSpot(
    List<double> dists,
    List<double> angles,
    vm.Vector3? toward, {
    double? clearAt,
  }) {
    final w = _titan!, world = game.flightWorld;
    final dir = w.center.normalized();
    final base = dir * _ground(dir);
    final head = _flat(dir, w.forward);
    final marks = world.sampler.atlas?.landmarks ?? const <Landmark>[];
    final side = dir.cross(head)..normalize();
    var best = double.infinity;
    var info = '';
    for (final d in dists) {
      for (final a in angles) {
        final out = head * math.cos(a) + side * math.sin(a);
        for (final shift in const [-60.0, -30.0, 0.0, 30.0, 60.0]) {
          final p = base + out * d + dir.cross(out) * shift;
          final up = p.normalized();
          if (world.isWater(up)) continue;
          final s = up * _ground(up);
          final to = _flat(up, base - s);
          var cover = 0.0, block = 0.0;
          for (final (u, k) in const [
            (-4.0, 3.0), (0.0, 3.0), (8.0, 3.0), (20.0, 2.0), //
            (45.0, 1.5), (80.0, 1.0), (130.0, 0.6),
          ]) {
            final q = (s + to * u).normalized();
            final h = _ground(q) - _sea;
            if (h < 1) {
              // Caminando hacia él, que haya pasto delante y no un lago.
              if (name == 'mirar' && u > 0 && u < 50) cover += 4;
              continue;
            }
            cover +=
                k *
                canopyCover(
                  q * _ground(q),
                  world.sampler.sample(q.x, q.y, q.z).biome,
                  h,
                ).cover;
          }
          // Lo que tapa del titán: el cerro más alto en el camino.
          // (Bajo el cuerpo el suelo del mundo es su lomo: no cuenta.)
          for (var f = 8 / d; f * d < d - 260; f += 0.03) {
            final q = s + (base - s) * f;
            final g = _ground(q.normalized()) - s.length;
            block = math.max(block, g / (d * f));
          }
          final rough =
              (_ground((s + to * 3).normalized()) - s.length).abs() +
              (_ground((s - to * 3).normalized()) - s.length).abs();
          // Una ladera de lado o suelo pelado llenaban el cuadro de oscuro.
          final across = up.cross(to);
          final tilt = [
            for (final q in [across * 9, across * -9, to * 14, to * -6])
              (_ground((s + q).normalized()) - s.length).abs(),
          ].reduce((a, b) => a + b);
          final grass = switch (world.sampler.sample(up.x, up.y, up.z).biome) {
            Biome.meadow || Biome.dryGrass || Biome.forest => 0,
            _ => _tall ? 15 : 3,
          };
          final near = marks.any(
            (l) =>
                (vm.Vector3(l.x, l.y, l.z).normalized() * s.length).distanceTo(
                  s,
                ) <
                l.radius + 90,
          );
          final score =
              cover +
              (near ? 8 : 0) +
              30 * math.max(0, block - 0.02) +
              1.5 * rough +
              (name == 'casa' ? 2.5 : 0.35) * tilt +
              grass +
              (clearAt == null
                  ? 0
                  : 5 * _cloudy(s, clearAt) + 2 * _cloudy(s, clearAt + 1)) +
              (toward == null ? 0 : _tall
                  // Nunca hacia la luna (opuesta al alba): su halo lo cruzaba.
                  ? 12 * math.max(0, -to.dot(toward))
                  : 6 * (1 - to.dot(toward))) +
              (!_tall
                  ? 0
                  : 2 * cover +
                        (name == 'amanecer' ? 2.5 * (1 - math.cos(a)) : 0));
          if (score < best) {
            best = score;
            _spot = s;
            _to = to;
            info =
                'a $d u, giro ${a.toStringAsFixed(2)}, copas '
                '${cover.toStringAsFixed(2)}, cerro ${block.toStringAsFixed(2)}';
          }
        }
      }
    }
    note('$name: lugar $info.');
    return best < double.infinity;
  }

  (vm.Vector3, vm.Vector3) _flatPlace() {
    final from = game.startPoint ?? _r.position;
    final f = FaunaPhoto.flatSpot(game.flightWorld, from);
    if (f == null) throw StateError('$name: sin llano cerca.');
    return f;
  }

  /// Una criatura de tierra, chica y curiosa.
  SpeciesDef _friend() {
    final s = [
      for (final s in PlanetCodex.active.species)
        if (s.implemented && s.plan == BodyPlan.quadruped && !s.shell) s,
    ];
    double score(SpeciesDef s) =>
        (s.temperament == Temperament.curious ? 0 : 1) +
        (s.coat == CoatStyle.short ? 0.4 : 0) +
        2 * (s.bodyLength * s.maxSize - 0.5).abs();
    s.sort((a, b) => score(a).compareTo(score(b)));
    note('caricia: opciones ${s.take(6).map((s) => s.name).join(', ')}.');
    return s.first;
  }

  void _stand(vm.Vector3 at, vm.Vector3 dir) {
    final up = at.normalized();
    _r
      ..position = up * (game.flightWorld.surfaceRadius(up) + 0.3)
      ..forward = _flat(up, dir)
      ..mode = MotionMode.grounded
      ..inWater = false
      ..climb = 0
      ..speed = 0;
  }

  /// Quieto en su lugar (la caída del aparecer la hace la física).
  void _hold(vm.Vector3 at, vm.Vector3 dir) {
    if (_r.position.distanceTo(at) > 1.5) _stand(at, dir);
    _r.forward = _flat(at.normalized(), dir);
  }

  void _hour(double h) => game.setHour(_hourNow = h);

  double _elevation(vm.Vector3 up, double h) => math.asin(
    _cycle
        .sunDirection(_cycle.secondsForLocalHour(up, game.worldTime, h))
        .dot(up)
        .clamp(-1.0, 1.0),
  );

  /// La hora entre [from] y [to] en que el sol está a [deg]°.
  double _hourAt(
    vm.Vector3 up,
    double deg,
    double from,
    double to, {
    bool falling = false,
  }) {
    final want = deg * math.pi / 180;
    var best = double.infinity, at = from;
    for (var h = from; h <= to; h += 0.05) {
      final e = _elevation(up, h);
      final rising = _elevation(up, h + 0.05) > e;
      final gap = (e - want).abs() + (rising == falling ? 1 : 0);
      if (gap < best) {
        best = gap;
        at = h;
      }
    }
    return at;
  }

  /// Sol bajo y detrás o de costado de quien mira hacia [look].
  double _goldenHour(
    vm.Vector3 up,
    vm.Vector3 look, {
    double high = 0.3,
    vm.Vector3? eye,
    double Function(double h)? clouds,
    double cloudWeight = 9,
  }) {
    var best = -1e9, at = 8.0;
    for (var h = 6.0; h <= 19; h += 0.25) {
      final sun = _cycle.sunDirection(
        _cycle.secondsForLocalHour(up, game.worldTime, h),
      );
      final e = math.asin(sun.dot(up).clamp(-1.0, 1.0));
      if (e < 0.1) continue;
      final behind = -_flat(up, sun).dot(look);
      var s = -(e - high).abs() / 0.25 + 0.9 * math.min(behind, 0.7);
      if (eye != null) s -= cloudWeight * _cloudy(eye, h);
      if (clouds != null) s -= 4 * clouds(h);
      if (s > best) {
        best = s;
        at = h;
      }
    }
    return at;
  }

  /// [eye], como mínimo 0,45 u sobre el suelo.
  vm.Vector3 _dry(vm.Vector3 eye) {
    final up = eye.normalized();
    return up * math.max(eye.length, _ground(up) + 0.45);
  }

  /// Cuánta nube baja hay a las [h] entre [eye] y el titán (0–1): las
  /// nubes van a la altura de su lomo y lo tapaban.
  double _cloudy(vm.Vector3 eye, double h) {
    final f = game.cloudField;
    if (f == null) return 0;
    final time = _cycle.secondsForLocalHour(
      eye.normalized(),
      game.worldTime,
      h,
    );
    final w = _titan!, k = _kind!, tall = k.height;
    var hit = 0, n = 0;
    for (final z in [-0.8, 0.0, 0.8, 1.6]) {
      for (final y in [0.0, 0.3, 0.6, 0.9]) {
        final to =
            w.center + w.forward * (z * k.shellL * k.scale) + w.up * (y * tall);
        n++;
        for (var u = 0.1; u < 0.95; u += 0.04) {
          if (f.density(eye + (to - eye) * u, time) > 0.08) {
            hit++;
            break;
          }
        }
      }
    }
    // La cabeza, tapada, arruina la toma: cuenta aparte.
    final d = k.dims;
    final head = ColossusPose.of(w).toWorld(
      vm.Vector3(
            0,
            d.neckBaseY + d.neck * math.sin(d.neckPitch),
            d.neckBaseZ + d.neck * math.cos(d.neckPitch) + d.head * 0.5,
          ) *
          k.scale,
    );
    var hidden = 0.0;
    for (final side in const [-30.0, 0.0, 30.0]) {
      final to = head + w.up * (side * 0.6) + w.forward * side;
      for (var u = 0.1; u < 1.02; u += 0.03) {
        if (f.density(eye + (to - eye) * u, time) > 0.05) {
          hidden += 0.34;
          break;
        }
      }
    }
    return hit / n + hidden;
  }

  /// Cuánta nube hay a las [h] por donde pasa el ave junto a la cabeza y en
  /// los 260 u que la cámara ve delante (0–1).
  double _cloudyAhead(double h) {
    final f = game.cloudField;
    if (f == null) return 0;
    final w = _titan!, k = _kind!, d = k.dims, s = k.scale;
    final time = _cycle.secondsForLocalHour(
      w.center.normalized(),
      game.worldTime,
      h,
    );
    final pose = ColossusPose.of(w);
    final headZ =
        (d.neckBaseZ + d.neck * math.cos(d.neckPitch) + d.head * 0.5) * s;
    final headY = (d.neckBaseY + d.neck * math.sin(d.neckPitch)) * s;
    var hit = 0, n = 0;
    for (var z = -100.0; z <= 320; z += 30) {
      for (var x = 0.0; x <= 160; x += 32) {
        for (final y in const [-50.0, -25.0, 0.0, 25.0]) {
          n++;
          final p = pose.toWorld(vm.Vector3(x, headY + y, headZ + z));
          if (f.density(p, time) > 0.08) hit++;
        }
      }
    }
    return hit / n;
  }

  double _foot(vm.Vector3 c) => _ground(c.normalized());

  /// El suelo o el agua, lo que esté más alto.
  double _ground(vm.Vector3 up) =>
      math.max(game.flightWorld.surfaceRadius(up), _sea);

  static vm.Vector3 _across(vm.Vector3 at, vm.Vector3 dir) =>
      at.normalized().cross(dir)..normalize();

  static double _smooth(double k) {
    final x = k.clamp(0.0, 1.0);
    return x * x * (3 - 2 * x);
  }

  static vm.Vector3 _flat(vm.Vector3 up, vm.Vector3 v) =>
      (v - up * v.dot(up))..normalize();
}
