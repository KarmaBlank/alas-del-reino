import 'dart:io';
import 'dart:math' as math;

import 'package:flutter/foundation.dart';
import 'package:flutter/gestures.dart';
import 'package:flutter/services.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../../../core/session/test_mode.dart';
import '../../audio/domain/sfx_rules.dart';
import '../../audio/presentation/game_sounds.dart';
import '../../camp/domain/local_lights.dart';
import '../../flight/presentation/follow_camera.dart';
import '../../camp/presentation/camp_controller.dart';
import '../../cooking/domain/cooking.dart';
import '../../coop/presentation/coop_controller.dart';
import '../../creatures/domain/mount_class.dart';
import '../../creatures/domain/body/creature_body.dart';
import '../../creatures/domain/codex_research.dart';
import '../../stations/domain/tool_tiers.dart';
import '../../creatures/domain/companion.dart';
import '../../creatures/domain/creature_family.dart';
import '../../creatures/domain/creature_flight.dart';
import '../../creatures/domain/creature_genome.dart';
import '../../creatures/presentation/creature_controller.dart';
import '../../villages/domain/duel.dart';
import '../../farm/domain/farm_items.dart';
import '../../creatures/domain/food_click.dart';
import '../../inventory/domain/item_catalog.dart';
import '../../planet/domain/biome.dart';
import '../../vegetation/data/grass_patch_builder.dart' show grassiness;
import '../../liquid/domain/liquid_items.dart';
import '../../mount/domain/ride.dart';
import '../../flight/domain/flight_state.dart';
import '../../world/presentation/world_game.dart';
import '../data/combat_store.dart';
import '../domain/real_blade.dart';
import '../domain/action_fight.dart';
import '../domain/bow.dart';
import '../../player/presentation/hand_view.dart';
import '../domain/blade_sweep.dart';
import '../domain/body_contact.dart';
import '../domain/mount_aim.dart';
import '../domain/mount_log.dart';
import '../domain/rhythm_log.dart';
import '../domain/combat_items.dart';
import '../domain/combat_net.dart';
import '../domain/weighty_view.dart';
import '../domain/combatant.dart';
import '../domain/elements.dart';
import '../domain/equipment.dart';
import '../domain/fight_zone.dart';
import '../domain/fixed_step.dart';
import '../domain/hit_parts.dart';
import '../domain/hit_feedback.dart';
import '../domain/melee.dart';
import '../domain/mount_controls.dart';
import '../domain/mount_guard.dart';
import '../domain/mount_moves.dart';
import '../../player/domain/traveler_body.dart';
import '../domain/gear_look.dart';
import '../domain/remote_charge.dart';
import '../domain/spell_look.dart';
import '../domain/spells.dart';
import '../domain/surrender.dart';
import '../domain/training_dummy.dart';
import '../domain/aerial_combo.dart';
import '../domain/arm_dummy.dart';
import '../../guide/domain/combat_course.dart';
import '../domain/techniques.dart';
import '../domain/weapon_pose.dart';
import '../domain/weapons.dart';
import '../domain/wild_strike.dart';
import '../domain/wild_moves.dart';
import 'arrow_photo.dart';
import 'photo_hold.dart';
import 'spell_photo.dart';
import 'bow_photo.dart';
import 'combat_hud.dart';
import 'fight_zone_view.dart';

/// Una pelea abierta en esta PC.
class _Fight {
  _Fight(this.zone, this.fight, this.wildKeys, {required this.host, this.onEnd});
  final FightZone zone;
  ActionFight fight;

  /// La lleva esta PC (anfitrión o solo): piensa a las salvajes.
  final bool host;

  /// Combatiente salvaje → criatura (la clave es la misma, salvo duelos).
  final Map<String, String> wildKeys;

  /// Eventos que el anfitrión todavía no mandó.
  final List<FightEvent> unsent = [];
  double sentAt = -1;

  /// Marcas de las preparaciones en curso: salvaje → (marca, radio,
  /// desde, dura).
  final Map<String, (vm.Vector3, double, double, double)> marks = {};

  /// Las técnicas cuyo proyectil ya salió (§18.8).
  final Set<String> bolted = {};

  /// Duelo (`aldeas_y_liga.md` §8): avisa al terminar.
  final void Function(bool won, Set<String> inside)? onEnd;
  bool finished = false;
  final Set<String> everInside = {};
}

/// Conecta el combate de acción al juego (`combate.md` v2): el arma en la
/// mano, el arco, el equipo, las peleas en tiempo real en su zona, la
/// criatura que pelea sola, la montura, las nocturnas y la sala. Se
/// engancha al cuadro de las criaturas.
class CombatController implements DuelHost {
  CombatController(this.game, this.coop, this.creatures, this.camp) {
    live = this;
    final previous = game.onCreatureFrame;
    game.onCreatureFrame = (dt) {
      previous?.call(dt);
      final sw = Stopwatch()..start();
      _frame(dt);
      final us = sw.elapsedMicroseconds;
      if (us > worstFrameUs) worstFrameUs = us;
    };
    final prevGame = coop.onGame;
    coop.onGame = (from, data) {
      if (!_onGame(from, data)) prevGame?.call(from, data);
    };
    creatures
      ..onWarn = _onWarn
      ..extraTags = _tags
      ..noFights = _peaceful;
    game.scene.add(view.root);
    camp.lightHooks.add(_spellLightsFor);
    // Las clavadas en madera se guardan con el mundo y viajan al que
    // entra (§18.30, `coop.md`).
    camp.worldExtra('flechas', save: _lodgedJson, load: _loadLodged);
    _load();
  }

  /// El cuadro de combate más caro desde que se puso en 0 (µs; la foto
  /// de la cueva lo anota, `picar.md` §5).
  int worstFrameUs = 0;

  final WorldGame game;
  final CoopController coop;
  final CreatureController creatures;
  final CampController camp;

  final FightZoneView view = FightZoneView();
  final FightZones zones = FightZones();
  final Map<int, _Fight> _fights = {};

  /// El HUD del combate (null si no hay nada que mostrar).
  final ValueNotifier<CombatView?> hud = ValueNotifier(null);

  /// Las 3 casillas (§6), para la esquina del HUD.
  final ValueNotifier<GearView> gear = ValueNotifier(const GearView());

  /// La pose de la mano del arma (§4.6), para la vista de mano de la fase 3
  /// y el brazo del viajero. Cambia cada cuadro (no reconstruye widgets).
  WeaponPose pose = WeaponPose.rest;

  /// Sacudida de la cámara al conectar (§4.6): (giro, cabeceo) en rad. La
  /// engancha la página cuando la cámara la tiene.
  void Function(double yaw, double pitch)? onCameraKick;

  /// Cada parry suma uno: el HUD hace el destello blanco (§4.4).
  final ValueNotifier<int> flash = ValueNotifier(0);

  /// Las barras grandes de abajo a la izquierda (§4.1.1).
  final ValueNotifier<PlayerBars> bars = ValueNotifier(const PlayerBars());

  /// La tensión del arco para la mira que se cierra (−1 sin arco en la
  /// mano, §17.3). Cambia cada cuadro, sin reconstruir el HUD entero.
  final ValueNotifier<double> aim = ValueNotifier(-1);

  /// Cada flecha que acierta suma uno: el hit-marker (§17.3).
  final ValueNotifier<int> hitMark = ValueNotifier(0);

  /// Los números de daño de tus golpes (§18.5): saltan junto a la mira y
  /// se van en 1 s.
  final ValueNotifier<List<DamagePop>> pops = ValueNotifier(const []);
  int _popId = 0;

  void _pop(int value, {bool strong = false}) {
    if (value <= 0) return;
    final now = _clock;
    pops.value = [
      for (final p in pops.value)
        if (now - p.at < DamagePop.life) p,
      DamagePop(++_popId, value, now, strong: strong),
    ];
  }

  /// Las piezas de práctica por clave: el muñeco de F7 (§18.5) y las
  /// del claro de práctica (`tutorial_combate.md` §2). No entran en
  /// ninguna pelea ni en la red.
  final Map<String, _Prop> _props = {};

  /// El circuito de combate (lo da la guía) y a quién avisar si avanzó.
  CombatCourse? Function()? course;
  VoidCallback? onCourse;

  /// Resaltar las barras (el último paso del circuito).
  bool Function()? highlightBars;

  vm.Vector3? _propCenter(String key) => _props[key]?.center;

  /// Le pasa algo al circuito y avisa si avanzó o si subió un contador
  /// (la tarjeta lo muestra).
  void _courseDid(bool Function(CombatCourse c) act) {
    final c = course?.call();
    if (c == null) return;
    final rev = c.revision;
    if (act(c) || c.revision != rev) onCourse?.call();
  }

  /// El último acierto fue a tope (el hit-marker sale dorado).
  bool hitMarkFull = false;

  /// Sacude la cámara del juego (y avisa a quien escuche).
  void _kick(double yaw, double pitch) {
    game.cameraKick(yaw, pitch);
    onCameraKick?.call(yaw, pitch);
  }

  /// Retroceso de las salvajes que golpeé (§4.6): hacia dónde, a qué
  /// rapidez y hasta cuándo.
  final Map<String, ({vm.Vector3 dir, double speed, double until})> _knock =
      {};

  /// El daño que les hice (id del luchador → daño y cuándo), para el
  /// número junto a su barra (§4.6).
  final Map<String, (int, double)> _dealt = {};

  bool _wasDodging = false;

  /// La salvaje de práctica que espera entrar en pelea (§4.8).
  String? _practice;
  double _practiceT = 0;

  /// La de práctica es la de ritmo (F8, §18.10).
  bool _practiceRhythm = false;

  /// Dónde se pidió la de práctica (el suelo a 3 u delante, F8): la de
  /// ritmo se queda ahí.
  vm.Vector3? _practiceSpot;

  // ── El jugador (§4, §5, §6) ──
  final Melee melee = Melee();
  final BowDraw bow = BowDraw();
  final ArrowFlight arrows = ArrowFlight();

  // La magia (§17.4–17.6).
  final Mana mana = Mana();
  final SpellHand spellHand = SpellHand();
  final SpellBolts bolts = SpellBolts();

  /// El hechizo elegido (R / Mayús+R).
  String? spell;

  /// El Aura escudo: lo que absorbe y cuánto le queda (s).
  double aura = 0, auraLeft = 0;

  /// La Caída lenta: cuánto le queda (s).
  double _slowFall = 0;
  Equipment equipment = Equipment();
  final CombatStep _step = CombatStep();
  final CombatStore _store = CombatStore();

  bool _attackHeld = false, _blockHeld = false, _cancelBow = false;

  /// Arco: clic derecho mantenido apunta (zoom y mira, §18.3).
  bool _aiming = false;

  /// El empujón del escudo al hacer parry (1 → 0).
  double _shove = 0;
  double _lastClock = 0;
  double _clock = 0, _hudAcc = 0, _netAcc = 0, _farAcc = 0;
  double _mountDodge = 0, _blockKick = 0;

  /// El arma rebota al conectar y la mano se desacomoda al recibir
  /// (§4.6.1): 1 → 0.
  double _bounce = 0, _knockHand = 0;

  /// Agotado, con fundido (0–1), y la próxima respiración (s).
  double _tired = 0, _pantT = 0;

  /// El tirón del arco al soltar (1 → 0, §4.6).
  double _bowRelease = 0;

  /// Un clic que ningún paso fijo vio todavía (§4.6): apretar y soltar en
  /// el mismo cuadro igual golpea.
  bool _attackTap = false;

  /// Los tiros de alcance de `--foto-flecha` (§5): cuánto falta para
  /// soltar el clic (< 0: nada) y desde dónde se tiró.
  double _rangeHold = -1;
  vm.Vector3? _rangeFrom;
  final List<String> _log = [];

  /// Flecha → salvaje que se miraba al soltarla (fuera de una pelea).
  final Map<int, String> _arrowAim = {};
  List<ArrowTarget> _arrowTargets = const [];

  /// Blancos de flecha de otros sistemas (la granja, `granja.md` §5.3)
  /// cerca de un punto, y quién atiende su golpe (true si era suyo).
  List<ArrowTarget> Function(vm.Vector3 near)? extraArrowTargets;
  bool Function(String key, vm.Vector3 at)? onExtraArrowHit;

  /// El fuego (`fuego.md` §5): lo que prende las flechas cerca de un
  /// punto, y prender el suelo donde cae una encendida (true si prendió).
  List<ArrowFire> Function(vm.Vector3 near, double r)? fireSources;
  bool Function(vm.Vector3 at)? igniteAt;

  /// Si hay agua de celdas (lagos, canales, `water.md` §12) en un punto:
  /// la flecha que entra se hunde (§18.30).
  bool Function(vm.Vector3 p)? cellWaterAt;

  /// Tajos en curso (territoriales y nocturnas, §2.1), con la meta que se
  /// reusa cada cuadro.
  final Map<String, (WildStrike, CombatDrive)> _strikes = {};

  /// Metas de los cuerpos en pelea (una por criatura, se reusan).
  final Map<String, CombatDrive> _drives = {};

  /// El de la partida (para las fotos con `--prueba`).
  static CombatController? live;

  /// `--medir`: sin peleas (§2), para medir siempre lo mismo.
  static bool get _peaceful => WorldGame.autopilot;

  /// Aguante de las criaturas del jugador fuera de pelea (por semilla).
  final Map<int, double> _hp = {};

  /// Invitado: ya pidió entrar a esta zona (espera al anfitrión).
  int? _askedJoin;

  /// Lo que estaba en la mano (para cambiar el perfil del arma).
  String? _lastHeld = '-';

  String get _me => '${coop.session?.localId ?? 0}';
  bool get _host => coop.session == null || coop.session!.isHost;
  vm.Vector3 get _myPos => game.localState.rider.position;

  /// Montado en algo (criatura o ave).
  bool get _riding => creatures.riding || game.localState.mounted;

  /// Montado con arco o bastón en la mano: el jinete dispara o lanza
  /// con las teclas de siempre (§17.10.4); la montura sigue con Q.
  bool get _riderRanged {
    if (!_riding) return false;
    final w = Weapons.of(_held);
    return w.isBow || w.isCaster;
  }

  /// Montado con un arma cuerpo a cuerpo (§17.10.4, parte 2): el clic es
  /// el tajo del jinete (de lado, desde la silla, con más alcance); el
  /// clic derecho y Q siguen siendo de la montura (no hay bloqueo
  /// montado).
  bool get _riderMelee => _riding && _pureWeapons.contains(_held);

  /// Montado sin arma: clic y clic derecho son de la montura.
  bool get _mountFights => _riding && !_riderRanged && !_riderMelee;

  /// Cuánto más llega el tajo desde la silla (u): la montura te sube y
  /// te aleja del suelo.
  double get _saddleReach => _riding ? 0.6 + 0.5 * _mountSize : 0;

  /// Los combos con tu montura (§17.10): la caída, el tiempo bala, el
  /// rescate del ave y el +25 %. Se serializa para el coop.
  final AerialCombo air = AerialCombo();

  /// Flechas soltadas cayendo (su acierto es un tiro en el aire).
  final Set<int> _airShots = {};

  /// El tajo de ahora es un golpe en caída (y aún no dio la recompensa).
  bool _cutPlunge = false;

  /// Embestidas: la última a cada salvaje y dónde iba la montura.
  final Map<String, double> _rammedAt = {};
  vm.Vector3? _ramFrom;

  /// Tensando o cargando en el paso anterior (para el tiempo bala).
  bool _wasCharging = false;

  /// Guardia rota (§4.1): no esquiva.
  bool get stunned => melee.guardBroken && melee.stagger > 0;

  /// Lo que camina mientras carga, bloquea o tensa (y la armadura).
  double get walkFactor =>
      math.min(melee.moveFactor, bow.moveFactor) *
      // Cargar un hechizo te deja lento y expuesto (§17.8).
      (spellHand.charging ? 0.5 : 1) *
      equipment.walkFactor;

  /// La pelea donde estoy dentro (null si ninguna).
  _Fight? get _mine {
    for (final f in _fights.values) {
      if (!f.finished && f.fight.players.containsKey(_me)) return f;
    }
    return null;
  }

  void dispose() {
    if (identical(live, this)) live = null;
    for (final f in _fights.values) {
      _release(f);
    }
    game.scene.remove(view.root);
  }

  /// Lo guardado (null hasta cargar o si no había archivo).
  CombatSave? saved;

  Future<void> _load() async {
    final s = await _store.load();
    final old = s == null && await _store.oldGame();
    saved = s ?? CombatSave();
    final bird = saved!.birdStatus(oldGame: old);
    game.setBirdStatus(bird);
    _birdSaved = bird;
    if (s == null) {
      saved!.bird = CombatSave.birdName(bird);
      _save();
    }
    equipment = saved!.equipment;
    _hp.addAll(saved!.hp);
    mana.value = saved!.mana ?? Mana.max;
    spell = saved!.spell;
    aura = saved!.aura;
    auraLeft = saved!.auraTime;
    onLoaded?.call(s);
    _syncGear();
  }

  /// Avisa al cargar (con null si era una partida sin `combate.json`).
  void Function(CombatSave? save)? onLoaded;

  BirdStatus? _birdSaved;

  /// El ave cambió (domada, a descansar o de vuelta): se guarda.
  void _watchBird() {
    final b = game.birdStatus;
    if (_birdSaved == null || b == _birdSaved || WorldGame.autopilot) return;
    _birdSaved = b;
    saved?.bird = CombatSave.birdName(b);
    _save();
  }

  /// E con el ave salvaje al lado: 3 bayas y es tuya (`mount.md` §16).
  /// El nivel de una salvaje según dónde está (`progreso_doma.md` §5).
  int _wildLevel(CreatureGenome g, vm.Vector3 at) => WildLevel.of(
    g.seed,
    g.species,
    game.startPoint?.distanceTo(at) ?? 0,
  );

  bool feedBird() {
    if (!game.canTameBird) return false;
    if (!camp.inventory.remove(Items.baya, Ride.tameBerries)) {
      creatures.say(
        'Tiene hambre',
        detail: 'Tráele ${Ride.tameBerries} bayas',
      );
      return true;
    }
    // Ahora hay que aguantar su primer vuelo (`doma_ganada.md` §5).
    creatures
      ..onBirdTamed = _watchBird
      // Sin riendas no fue culpa tuya: te quedas con las bayas.
      ..onBirdSlip = (() =>
          camp.inventory.add(Items.baya, Ride.tameBerries))
      ..wildRide.startBird();
    return true;
  }

  void _save() => _store.save(
    CombatSave(
      equipment: equipment,
      hp: Map.of(_hp),
      bird: saved?.bird,
      mana: mana.value,
      spell: spell,
      aura: aura,
      auraTime: auraLeft,
    ),
  );

  // ── Botones (los llama la página) ───────────────────────────────────

  String? get _held => camp.heldStack?.id;

  /// Lo que trabaja con el clic (llenar y echar el balde, regar, arar;
  /// `water.md` §12.4, `granja.md`): fuera de una pelea el clic es suyo,
  /// aunque haya salvajes o cosas cerca (`combate.md` §18.28).
  static const _workTools = {
    LiquidItems.balde,
    LiquidItems.baldeAgua,
    FarmItems.regadera,
    FarmItems.azada,
  };

  static const _pureWeapons = {
    CombatItems.espada,
    CombatItems.espadaEscudo,
    CombatItems.mandoble,
    CombatItems.lanza,
    CombatItems.maza,
  };

  /// Clic izquierdo (o RT): devuelve true si es del combate (si no, la
  /// página lo pasa a lo de la mano, `recursos.md`).
  bool use() {
    if (_peaceful) return false;
    final held = _held;
    // Armadura o complemento en la mano: se lo pone (§6).
    if (Equipment.isGear(held)) {
      if (_mine != null) {
        creatures.say('No en plena pelea', detail: 'Cámbiate al terminar');
        return true;
      }
      _wear(held!);
      return true;
    }
    if (held == null &&
        HardwareKeyboard.instance.isShiftPressed &&
        (equipment.armor != null || equipment.trinket != null) &&
        _mine == null) {
      _takeOff();
      return true;
    }
    // Bayas o pez en la mano y fuera de pelea: el clic se lo da a la
    // criatura de al lado (`criaturas.md` §17.10), nunca le pega. Antes
    // la pelea tomaba el clic si había una salvaje cerca (queja del
    // dueño 2026-12-12).
    if (FoodClick.feeds(held, inFight: _mine != null)) return false;
    if (_mountFights) {
      final reach = _basicReach + 1;
      if (_mine == null && _candidates(_mountPos, reach).isEmpty) {
        _mountClickLog(MountMove.basic, 0, 0, 'sin pelea ni salvaje cerca');
        return false;
      }
      _mountPress(MountMove.basic);
      return true;
    }
    if (_riding && TestMode.on) {
      _mountClickLog(MountMove.basic, 0, 0,
          'con ${_held ?? '?'} en la mano: pega el jinete, no la montura');
    }
    final w = Weapons.of(held);
    // Con hacha o pico mirando madera, fuera de una pelea: es talar
    // (`recursos.md` §5.11), sin tajo ni estela.
    if (w.choppingTool && _mine == null && camp.aimsAtWood) return false;
    if (_mine == null &&
        (_workTools.contains(held) ||
            ToolTiers.isKind(held, ToolKind.hoe) ||
            ToolTiers.isKind(held, ToolKind.can))) {
      return false;
    }
    if (w.isBow) {
      if (camp.inventory.count(CombatItems.flecha) <= 0) {
        creatures.say('No tienes flechas', detail: 'Palo y pedernal, a mano (×8)');
        return true;
      }
      _attackHeld = _attackTap = true;
      return true;
    }
    // Bastón o varita: el clic carga el hechizo (§17.4).
    if (w.isCaster) {
      _attackHeld = _attackTap = true;
      return true;
    }
    final takes =
        _mine != null ||
        _pureWeapons.contains(held) ||
        _candidates(_myPos, w.reach + _saddleReach + 1).isNotEmpty ||
        _strikes.isNotEmpty;
    if (takes) _attackHeld = _attackTap = true;
    return takes;
  }

  /// Clic derecho: bloquear (o, montado, la segunda técnica; con el arco
  /// tensado, cancelar). Devuelve true si es del combate.
  bool challenge() {
    if (_peaceful) return false;
    if (_mountFights || _riderMelee) {
      if (_mine == null &&
          _candidates(_mountPos, MountMoves.secondRange).isEmpty) {
        return false;
      }
      _mountPress(MountMove.second);
      return true;
    }
    final held = _held;
    // Arco: sin bloqueo ni parry; el clic derecho apunta (§18.3).
    if (Weapons.of(held).isBow) {
      _aiming = true;
      return true;
    }
    // Con bastón o varita, la Barrera (§17.4).
    if (Weapons.of(held).isCaster) {
      if (!_knowsBarrier) {
        creatures.say('No conoces la Barrera', detail: 'Su pergamino, en la mesa');
        return true;
      }
      _blockHeld = true;
      return true;
    }
    final takes =
        _mine != null ||
        _pureWeapons.contains(held) ||
        _strikes.isNotEmpty ||
        _candidates(_myPos, 4).isNotEmpty;
    if (takes) _blockHeld = true;
    return takes;
  }

  /// Se soltó un botón del mouse: [buttons] son los que siguen apretados.
  void release(int buttons) {
    if (buttons & kPrimaryMouseButton == 0) _attackHeld = false;
    if (buttons & kSecondaryMouseButton == 0) {
      _blockHeld = false;
      _aiming = false;
    }
  }

  /// Q: suelta la habilidad de tu criatura (o la cargada de la montura).
  /// Devuelve true si es del combate.
  bool ability() {
    final f = _mine;
    if (f == null) return false;
    if (_riding) {
      _mountPress(MountMove.charged);
      return true;
    }
    final c = f.fight.creatureOf(_me);
    if (c == null) {
      creatures.say('No tienes criatura afuera', detail: 'V la saca');
      return true;
    }
    if (c.charge < 1) {
      creatures.say('Todavía cargando', detail: 'Pelea a su lado: carga antes');
      return true;
    }
    final target = _aimedFighter(f);
    if (f.host) {
      f.fight.releaseAbility(_me, target);
    } else {
      coop.session?.sendGame(CombatNet.ability(f.zone.id, target));
    }
    return true;
  }

  /// Puede esquivar (§4.7): montado siempre (la de la montura); a pie,
  /// con estamina y sin la guardia rota.
  /// Con hambre no se esquiva a pie (`progresion_y_automatizacion.md`
  /// §3.1).
  bool get canDodge =>
      _riding || (!stunned && melee.canDodge && !game.hunger.starving);

  /// Para avisar una vez al quedarse con hambre.
  bool _wasStarving = false;

  // ── Voladoras que te persiguen (§17.10, §18.19) ────────────────────

  double _chaseAcc = 0;

  /// Las que ya salieron a perseguirte y cuándo (s del reloj): no
  /// vuelven a salir hasta [chaseRest] después.
  final Map<String, double> _chased = {};
  static const chaseRest = 45.0;

  /// Volando bajo (menos de [CreatureFlight.chaseCeiling] u) y sin
  /// pelea, una territorial con alas a menos de
  /// [CreatureFlight.chaseRange] u sale a perseguirte: se abre la pelea
  /// en el aire con ella. Cada 0,5 s.
  void _tickAirChase(double dt) {
    _chaseAcc += dt;
    if (_chaseAcc < 0.5) return;
    _chaseAcc = 0;
    if (_peaceful || _mine != null || !_airborne()) return;
    if (_myAltitude() > CreatureFlight.chaseCeiling) return;
    _chased.removeWhere((_, t) => _clock - t > chaseRest);
    final key = creatures.flierToChase(
      _myPos,
      CreatureFlight.chaseRange,
      skip: _chased.keys.toSet(),
    );
    if (key == null) return;
    _chased[key] = _clock;
    _say('¡Te persigue!', detail: '${creatures.genomeOf(key)?.species.name ?? 'Una salvaje'} sale volando');
    _ambush(key);
  }

  /// `--foto-arco` (§18.18): el guion de poses del arco.
  void _photoTick(double dt) {
    // Sin los paneles de depuración (F9) en las fotos (§18.24).
    if (camp.hudVisible.value) camp.hudVisible.value = false;
    // `--foto-mano`: mirando al suelo todo lo que deja la cámara (§18.27).
    if (BowPhoto.lookDown) game.look(0, 400);
    final pitch = BowPhoto.pitch;
    if (pitch != null) game.look(0, (pitch - game.lookPitch) * 150);
    BowPhoto.tick(
      dt,
      equip: debugEquip,
      thirdPerson: (third) {
        if (third) {
          // Cerca, detrás del hombro: el arco se distingue.
          game.zoom(1);
        } else {
          game
            ..zoom(-40)
            ..zoom(-1);
        }
      },
    );
  }

  /// `--foto-hechizos` (§18.31): cada hechizo en carga, disparo e
  /// impacto, con el bastón en la mano.
  void _spellPhotoTick(double dt) {
    if (camp.hudVisible.value) camp.hudVisible.value = false;
    SpellPhoto.tick(dt, start: (shot) {
      final inv = camp.inventory;
      if (inv.count(CombatItems.baston) == 0) inv.add(CombatItems.baston, 1);
      final slot = inv.bringToBar(CombatItems.baston,
          swapWith: () => camp.selected.value);
      if (slot != null) camp.select(slot);
      spell = shot.spell;
      spellHand.cooldowns.clear();
      mana.value = Mana.max;
      game.health.value = game.health.tuning.max;
      _spellHeading ??= _photoTargetHeading() ?? _photoClearHeading();
      if (shot.third) {
        game.zoom(1);
      } else {
        game
          ..zoom(-40)
          ..zoom(-1);
      }
    });
    // Cada cuadro (la cámara vuelve sola a su altura): de frente a campo
    // abierto, sin una roca delante que tape el impacto (§18.32), y a la
    // altura del paso.
    final shot = SpellPhoto.current;
    if (shot == null) return;
    if (_spellHeading case final h?) _yawToward(h);
    final flip = FollowCamera.invertY ? -1.0 : 1.0;
    game
      ..look(0, -1e5 * flip)
      ..look(0, (shot.pitch + 1.45) / FollowCamera.sensitivity * flip);
  }

  /// `--foto-flecha` (§18.30, §18.32, `fuego.md`): la flecha con física,
  /// lo que queda donde cae y el fuego, cada toma encuadrando lo suyo.
  void _arrowPhotoTick(double dt) {
    // Los tiros de alcance muestran el HUD (la barra de tensión, §5.0).
    if (camp.hudVisible.value != ArrowPhoto.range) {
      camp.hudVisible.value = ArrowPhoto.range;
    }
    // El clic de los tiros de alcance (§5): suelta al llegar a la tensión.
    if (_rangeHold >= 0) {
      _rangeHold -= dt;
      if (_rangeHold < 0) release(0);
    }
    vm.Vector3 groundAhead(double k) {
      final d = (_myPos + _lookDir() * k)..normalize();
      return d * game.flightWorld.surfaceRadius(d);
    }

    void shootAt(vm.Vector3 target, double draw,
        {bool fire = false, double side = 0, double rise = 0}) {
      var eye = game.cameraPosition;
      if (side != 0) {
        final up = eye.normalized();
        eye += _lookDir().cross(up).normalized() * side;
      }
      if (rise != 0) eye += eye.normalized() * rise;
      final dir = (target - eye)..normalize();
      final a = arrows.shoot(eye + dir * shotStart, dir, draw);
      a.burning = fire;
    }

    // Floja y de perfil: nace 0,45 u a la izquierda, 0,75 u delante, y
    // cruza hacia la derecha (10 u/s: a la captura va por el centro).
    void crossing({bool fire = false}) {
      final eye = game.cameraPosition;
      final up = eye.normalized();
      final f = _lookDir();
      final right = f.cross(up)..normalize();
      final from = eye + f * 0.75 - right * 0.45 - up * 0.03;
      final a = arrows.shoot(from, (right + up * 0.08)..normalize(), 0);
      a.burning = fire;
    }

    ArrowPhoto.tick(
      dt,
      ready: () {
        final inv = camp.inventory;
        if (inv.count(CombatItems.arco) == 0) inv.add(CombatItems.arco, 1);
        if (inv.count(CombatItems.flecha) < 20) {
          inv.add(CombatItems.flecha, 20);
        }
        final slot = inv.bringToBar(CombatItems.arco,
            swapWith: () => camp.selected.value);
        if (slot != null) camp.select(slot);
        // Lejos de la base de la prueba (radio de 16 a 64 u, más 2): ahí no
        // arde nada (`fuego.md` §4). Va 8 u más allá del árbol más
        // cercano fuera de ella, o 40 u por el rumbo libre.
        final spawn = _myPos.clone();
        final tree = camp.nearestTreeBase(spawn, 80, beyond: 40);
        final out = tree == null
            ? _photoClearHeading() * 40
            : (tree - spawn) * ((tree.distanceTo(spawn) + 8) /
                tree.distanceTo(spawn));
        final there = (spawn + out)..normalize();
        game.carry(there * (game.flightWorld.surfaceRadius(there) + 0.05) -
            spawn);
        ArrowPhoto.note('lejos de la base: ${out.length.toStringAsFixed(1)} u'
            '${tree == null ? ' (sin árbol)' : ''}');
        _photoHeading = _photoClearHeading();
        // Con armadura puesta: las tomas en 3.ª persona la muestran (§18.34).
        equipment
          ..armor = CombatItems.cotaEscamas
          ..trinket = CombatItems.trinkets.first;
      },
      look: (step, start) {
        // Los tiers (§5.0.2): de costado, fija, a 6 u del medio de las
        // salvas (sale a la izquierda de la foto y vuela a la derecha).
        if (ArrowPhoto.tiers && step.name.startsWith('tiers_')) {
          // En 3.ª persona (en 1.ª la cámara fija no se aplicaba).
          if (start) game.zoom(40);
          if (_tierF == null) {
            final up = _myPos.normalized();
            final f = _lookDir();
            _tierF = f;
            final right = f.cross(up)..normalize();
            final mid = _myPos + f * 4.5 + up * 0.15;
            _tierEye = mid - right * 6.5 + up * 1.2;
            _tierAt = mid;
            game
              ..photoCam = (_tierEye!, _tierAt!)
              ..followOverride(null, null, 0);
          }
          return;
        }
        if (start) {
          game
            ..zoom(-40)
            ..zoom(-1);
          // 3.ª persona, desde atrás y arriba, a ~3 u (o lo más cerca).
          if (step.third) {
            game.zoom(1);
            if (!step.close) game.zoom(8);
          }
        }
        // Cada cuadro, para que la cámara no vuelva sola detrás.
        final eye = game.cameraPosition;
        final up = eye.normalized();
        final at = _photoTree;
        var pitch = step.pitch;
        vm.Vector3? want = _photoHeading;
        if (at != null) {
          final to = at - eye;
          final rise = to.dot(up);
          final flat = to - up * rise;
          pitch = -math.atan2(rise, flat.length);
          want = flat;
        }
        if (want != null) _yawToward(want);
        final flip = FollowCamera.invertY ? -1.0 : 1.0;
        game
          ..look(0, -1e5 * flip)
          ..look(0, (pitch + 1.45) / FollowCamera.sensitivity * flip);
      },
      act: (a) {
        switch (a) {
          case PhotoAct.crossing:
            crossing();
          case PhotoAct.crossingFire:
            crossing(fire: true);
          case PhotoAct.shootUp:
            _shoot(1);
          case PhotoAct.shootGround:
            // La cámara mira justo donde cae (la flecha tirada).
            final g = groundAhead(1.6);
            _photoTree = g;
            shootAt(g, 0.5);
          case PhotoAct.ignite:
            // Tres puntos en abanico, lejos de piedras y troncos: el
            // pasto prende en cada uno y se nota desde atrás.
            var lit = 0;
            for (final (k, side) in const [
              (3.0, 0.0),
              (3.6, -0.9),
              (3.6, 0.9),
            ]) {
              final up = _myPos.normalized();
              final f = _lookDir();
              final right = f.cross(up)..normalize();
              final d = (_myPos + f * k + right * side)..normalize();
              final g = d * game.flightWorld.surfaceRadius(d);
              if (igniteAt?.call(g) ?? false) lit++;
            }
            ArrowPhoto.note('fuego prendido en $lit de 3');
          case PhotoAct.shootFire:
            shootAt(groundAhead(5.5), 0.3, fire: true);
          case PhotoAct.goTree:
            _photoTree = _photoGoTree();
          case PhotoAct.shootTree:
            // Desde el costado: clavada en diagonal se ve; de frente
            // quedaba de punta.
            if (_photoTree case final t?) shootAt(t, 0.6, side: -1.2);
          case PhotoAct.igniteTree:
            if (_photoTree case final t?) {
              final lit = igniteAt?.call(t) ?? false;
              ArrowPhoto.note('árbol prendido $lit');
            }
          case PhotoAct.draw02 || PhotoAct.draw06 || PhotoAct.draw10:
            // El clic de verdad (use → bow.step → _shoot), como el
            // jugador: aprieta y suelta al llegar a la tensión.
            final d = switch (a) {
              PhotoAct.draw02 => 0.2,
              PhotoAct.draw06 => 0.6,
              _ => 1.0,
            };
            _rangeFrom = _myPos.clone();
            _rangeHold = d * BowDraw.fullTime + 0.01;
            ArrowPhoto.note('aprieta para $d (${_rangeHold.toStringAsFixed(2)} s)');
            use();
          case PhotoAct.shootTree3:
            // Desde la izquierda, desde arriba y desde la derecha, a tres
            // alturas del tronco: cada una clavada como venía (§5.0.3).
            if (_photoTree case final t?) {
              final up = t.normalized();
              shootAt(t + up * 0.12, 0.9, side: -1.1);
              shootAt(t + up * 0.32, 0.9, rise: 0.9);
              shootAt(t - up * 0.1, 0.9, side: 1.1, rise: -0.15);
            }
          case PhotoAct.circleTree:
            if (_photoTree case final t?) {
              final up = t.normalized();
              final base = t - up * 0.45;
              var away = _myPos - base;
              away -= up * away.dot(up);
              final dist = away.length;
              away.normalize();
              final side = up.cross(away)..normalize();
              final dir = away * math.cos(1.4) + side * math.sin(1.4);
              final spotDir = (base + dir * dist)..normalize();
              final w = game.flightWorld;
              game.carry(spotDir * (w.surfaceRadius(spotDir) + 0.05) - _myPos);
            }
          case PhotoAct.tierVolley:
            // Las dos salvas salen de los ojos del viajero, a 0,5 u a cada
            // lado, horizontales (§5.0.2): rústico a la izquierda.
            final up = _myPos.normalized();
            final f = _tierF ?? _lookDir();
            final right = f.cross(up)..normalize();
            final eye = _myPos + up * TravelerBody.eyeAboveCenter();
            for (final (bow, side) in [
              (BowTiers.rustic, -0.5),
              (BowTiers.composite, 0.5),
            ]) {
              for (final d in const [0.2, 0.4, 0.6]) {
                arrows.shoot(eye + right * side + f * 0.3, f, d, bow: bow);
                // Horizontal, desde ~0,6 u: cae a los √(2h/g) s.
                final h = TravelerBody.eyeAboveCenter() +
                    TravelerBody.feetBelowCenter;
                final reach = BowTiers.speed(bow, d) *
                    math.sqrt(2 * h / ArrowFlight.gravity);
                ArrowPhoto.note('${bow.name} a $d: sale a '
                    '${BowTiers.speed(bow, d).toStringAsFixed(1)} u/s, cae a '
                    '~${reach.toStringAsFixed(1)} u');
              }
            }
          case PhotoAct.goLowGrass:
            _photoTree = null;
            final spot = _lowGrassSpot();
            if (spot != null) game.carry(spot - _myPos);
            if ((ArrowPhoto.range || ArrowPhoto.tiers) && spot != null) {
              _photoHeading = _flattestHeading(spot);
            }
          case PhotoAct.none:
            break;
        }
      },
    );
  }

  /// Para los tiros de alcance (§5.0): de 16 rumbos, el de suelo más
  /// parejo hasta 40 u (el mayor desnivel respecto de [at], el menor).
  vm.Vector3 _flattestHeading(vm.Vector3 at) {
    final up = at.normalized();
    final (a, b) = _basis(up);
    final h0 = game.flightWorld.surfaceRadius(up);
    var best = a;
    var bestRise = double.infinity;
    for (var i = 0; i < 16; i++) {
      final t = i * math.pi / 8;
      final dir = a * math.cos(t) + b * math.sin(t);
      var rise = 0.0;
      for (var k = 4.0; k <= 40; k += 4) {
        final d = (at + dir * k)..normalize();
        rise = math.max(rise, (game.flightWorld.surfaceRadius(d) - h0).abs());
      }
      if (rise < bestRise) {
        bestRise = rise;
        best = dir;
      }
    }
    ArrowPhoto.note('rumbo más parejo: ${bestRise.toStringAsFixed(1)} u de desnivel en 40 u');
    return best;
  }

  /// El rumbo de 16 con menos estorbo en los primeros 7 u (sin piedras ni
  /// troncos delante): ahí cruza la flecha y prende el pasto.
  vm.Vector3 _photoClearHeading() {
    final me = _myPos;
    final up = me.normalized();
    final (a, b) = _basis(up);
    vm.Vector3? best;
    var bestGap = -1.0;
    for (var i = 0; i < 16; i++) {
      final t = i * math.pi / 8;
      final dir = a * math.cos(t) + b * math.sin(t);
      var gap = 8.0;
      game.flightWorld.obstacles.forEachNear(me + dir * 4, 6, (o) {
        final to = o.center - me;
        final along = to.dot(dir);
        if (along < 0 || along > 8) return;
        final side = (to - dir * along - up * to.dot(up)).length;
        if (side - o.radius - o.halfLength > 1.6) return;
        gap = math.min(gap, along - o.radius);
      });
      if (gap > bestGap) {
        bestGap = gap;
        best = dir;
      }
    }
    ArrowPhoto.note('rumbo libre ${bestGap.toStringAsFixed(1)} u');
    return best ?? _lookDir();
  }

  /// Gira la cámara (solo el rumbo) hacia [want].
  void _yawToward(vm.Vector3 want) {
    final up = game.cameraPosition.normalized();
    final h = _lookDir();
    final w = want - up * want.dot(up);
    if (w.length2 < 1e-8) return;
    w.normalize();
    final yaw = math.atan2(up.dot(h.cross(w)), h.dot(w));
    if (yaw.abs() > 1e-3) game.look(yaw / FollowCamera.sensitivity, 0);
  }

  /// Hacia la piedra o el tronco más cercano a 3,5–8 u: el hechizo pega
  /// ahí, cerca y a la vista (en campo abierto se iba lejos).
  vm.Vector3? _photoTargetHeading() {
    final me = _myPos;
    final up = me.normalized();
    vm.Vector3? best;
    var bestD = double.infinity;
    game.flightWorld.obstacles.forEachNear(me, 8, (o) {
      final to = o.center - me;
      final flat = to - up * to.dot(up);
      final d = flat.length;
      if (d < 3.5 || d > 8 || d >= bestD) return;
      bestD = d;
      best = flat..normalize();
    });
    ArrowPhoto.note('blanco de hechizos: '
        '${best == null ? 'ninguno' : '${bestD.toStringAsFixed(1)} u'}');
    return best;
  }

  /// Hacia dónde miran las fotos de hechizos.
  vm.Vector3? _spellHeading;

  /// Hacia dónde mira el guion de `--foto-flecha` sin árbol.
  vm.Vector3? _photoHeading;

  /// El tronco que mira el guion de `--foto-flecha` (§18.32).
  vm.Vector3? _photoTree;

  /// Lleva al viajero a 2,5 u del tronco más cercano (a ≤ 80 u) y
  /// devuelve el punto del tronco a la altura de los ojos. null si no hay
  /// árbol.
  /// Un lugar a ≤ 64 u con poco pasto (§18.32): playa, roca o bosque
  /// ralo; en la pradera el pasto alto tapa la flecha tirada. Null si no
  /// hay nada más bajo que las colinas.
  vm.Vector3? _lowGrassSpot() {
    final me = _myPos;
    final (e1, e2) = _basis(me.normalized());
    final w = game.flightWorld;
    vm.Vector3? best;
    var bestScore = 0.36;
    Biome? bestBiome;
    for (var r = 8.0; r <= 64 && bestScore > 0; r += 8) {
      for (var k = 0; k < 12; k++) {
        final a = k * math.pi / 6;
        final d = (me + (e1 * math.cos(a) + e2 * math.sin(a)) * r)
          ..normalize();
        if (w.isWater(d) && w.seaRadius >= w.surfaceRadius(d)) continue;
        final b = w.sampler.sample(d.x, d.y, d.z).biome;
        if (b == Biome.deepSea || b == Biome.shallowSea) continue;
        final g = grassiness[b];
        final score = g == null ? 0.0 : g.density * g.height;
        if (score < bestScore) {
          bestScore = score;
          best = d;
          bestBiome = b;
        }
      }
    }
    ArrowPhoto.note('pasto bajo: ${bestBiome?.name ?? 'no hallado'}');
    final d = best;
    return d == null ? null : d * (w.surfaceRadius(d) + 0.05);
  }

  /// Los tiers de `--foto-flecha-tiers`: el rumbo de las salvas y la
  /// cámara de costado.
  vm.Vector3? _tierF, _tierEye, _tierAt;

  vm.Vector3? _photoGoTree() {
    final me = _myPos;
    // De hoja ancha si hay: las ramas bajas del pino tapan la flecha.
    final best = camp.nearestTreeBase(me, 80, broadleaf: true) ??
        camp.nearestTreeBase(me, 80);
    ArrowPhoto.note(
      'árbol ${best == null ? 'no hallado' : 'a ${best.distanceTo(me).toStringAsFixed(1)} u'}',
    );
    final trunk = best;
    if (trunk == null) return null;
    final w = game.flightWorld;
    final tu = trunk.normalized();
    final base = tu * w.surfaceRadius(tu);
    var away = me - base;
    away -= tu * away.dot(tu);
    if (away.length2 < 1e-6) away = _basis(tu).$1;
    away.normalize();
    // A 1,7 u: más cerca, la flecha clavada se lee (§18.32).
    final spotDir = (base + away * 1.7)..normalize();
    final spot = spotDir * (w.surfaceRadius(spotDir) + 0.05);
    game.carry(spot - me);
    return base + tu * 0.45;
  }

  /// F6 en `--prueba` (§4.8): una salvaje de tierra a 6 u delante que
  /// entra en pelea contigo. Devuelve true si la tecla es del combate.
  bool practice({bool rhythm = false}) {
    if (!TestMode.on || _peaceful) return false;
    final cur = _mine;
    final key = CreatureLink.practiceKey;
    if (cur != null && !cur.wildKeys.containsValue(key)) {
      _say('Ya estás peleando', detail: 'Termina esta pelea primero');
      return true;
    }
    // La de práctica se quita siempre (§18.15, §18.16): la misma tecla
    // la guarda (F6 la de práctica, F8 la de ritmo), en pelea o no; la
    // otra tecla la cambia por la suya.
    final there = _practice != null || creatures.present(key);
    if (there) {
      final wasRhythm = cur != null
          ? cur.fight.wild.any((w) => w.rhythm)
          : _practiceRhythm;
      if (cur != null) _finish(cur, FightResult.defeat);
      _practice = null;
      creatures.dismiss(key);
      if (rhythm == wasRhythm) {
        _say(
          rhythm ? 'Salvaje de ritmo guardada' : 'Salvaje de práctica guardada',
          detail: rhythm ? 'F8 la vuelve a poner' : 'F6 la vuelve a poner',
        );
        return true;
      }
    }
    final me = _myPos;
    final up = me.normalized();
    final look = _lookDir();
    var flat = look - up * look.dot(up);
    if (flat.length2 < 1e-6) flat = _basis(up).$1;
    flat.normalize();
    // Volando, F6 pone la voladora de práctica 10 u adelante, a tu altura
    // (§17.10, §18.19): te persigue y pelea en el aire.
    final flier = !rhythm && _airborne();
    // Montado, a 6 u del borde de la montura (no del jinete) y en suelo
    // libre: prueba al frente y luego a los costados (§9.2).
    final mount = creatures.ridden;
    final base = mount?.$1 ?? me;
    // En el ave (no es una criatura): desde la punta del ala.
    final gap = mount != null
        ? MountGuard.practiceGap(mount.$2)
        : game.localState.mounted
            ? MountGuard.birdGap(game.birdWingspan)
            : 6.0;
    final spot = flier
        ? me + flat * 10
        : rhythm
            ? me + flat * 3
            : _freeSpot(base, flat, up, gap);
    final spawned = creatures.spawnPractice(spot, flier: flier);
    if (spawned == null) {
      _say('No hay dónde', detail: 'Prueba en tierra firme');
      return true;
    }
    _practice = spawned;
    _practiceT = 0;
    _practiceRhythm = rhythm;
    final sd = spot.normalized();
    _practiceSpot = sd * game.flightWorld.surfaceRadius(sd);
    if (rhythm) {
      _say(
        'Salvaje de ritmo',
        detail: 'Muerde cada ${ActionFight.rhythmPeriod} s · ${RhythmLog.fileName}',
      );
    } else if (flier) {
      _say('Voladora de práctica',
          detail: 'Te persigue en el aire · arco, hechizos o embestir');
    } else {
      _say('Salvaje de práctica', detail: 'Pelea: clic, clic derecho, Ctrl');
    }
    return true;
  }

  /// El primer lugar sin rocas ni troncos a [gap] u de [base]: al frente
  /// ([flat]) y luego abriendo a los costados y un poco más lejos.
  vm.Vector3 _freeSpot(
      vm.Vector3 base, vm.Vector3 flat, vm.Vector3 up, double gap) {
    final world = game.flightWorld;
    for (final extra in const [0.0, 2.0, 4.0]) {
      for (final turn in const [0.0, 0.4, -0.4, 0.8, -0.8, 1.2, -1.2]) {
        final c = math.cos(turn), sn = math.sin(turn);
        final dir = flat * c + up.cross(flat) * sn;
        final p = base + dir * (gap + extra);
        final d = p.normalized();
        final ground = d * (world.surfaceRadius(d) + 0.6);
        if (!world.isWater(d) && world.obstaclePush(ground, 1.2) == null) {
          return p;
        }
      }
    }
    return base + flat * gap;
  }

  /// F8 en `--prueba` (§18.10): la salvaje de ritmo a 3 u delante.
  bool rhythmWild() => practice(rhythm: true);

  /// Anota una mordida de la de ritmo en el depurador y en
  /// Un clic montado en el registro de `--prueba` (§9.2): la salvaje más
  /// cerca de la montura, cuántas al alcance y en la mira, y qué pasó.
  void _mountClickLog(MountMove move, int inReach, int aimed, String result) {
    if (!TestMode.on) return;
    final me = _mountPos;
    var nearest = double.infinity;
    for (final c in _candidates(me, 60, tired: true)) {
      nearest = math.min(nearest, c.center.distanceTo(me) - c.radius);
    }
    _mountLogWrite(MountLog.click(
      t: _clock,
      move: move.name,
      nearest: nearest,
      reach: switch (move) {
        MountMove.basic => _basicReach,
        MountMove.second => MountMoves.secondRange,
        MountMove.charged => MountMoves.chargeDistance,
      },
      inReach: inReach,
      aimed: aimed,
      result: result,
    ));
  }

  /// `%APPDATA%/alas_del_reino/prueba_montura.log` (en `--prueba`).
  void _mountLogWrite(String line) {
    debugPrint('[montura] $line');
    final base = Platform.environment['APPDATA'];
    if (base == null) return;
    try {
      final sep = Platform.pathSeparator;
      File('$base${sep}alas_del_reino$sep${MountLog.fileName}')
        ..parent.createSync(recursive: true)
        ..writeAsStringSync('$line\n', mode: FileMode.append);
    } catch (_) {}
  }

  /// `%APPDATA%/alas_del_reino/prueba_ritmo.log` (en `--prueba`, la
  /// carpeta del sandbox).
  void _rhythmLog(
    Fighter w,
    RhythmResult r,
    double dmg,
    double before, {
    double? guard,
    bool armed = false,
  }) {
    final line = RhythmLog.line(
      t: w.rhythmT,
      result: r,
      damage: dmg,
      staminaBefore: before,
      staminaAfter: melee.stamina.value,
      guard: guard,
      armed: armed,
      withGuard: true,
    );
    debugPrint('[ritmo] $line');
    final base = Platform.environment['APPDATA'];
    if (base == null) return;
    try {
      final sep = Platform.pathSeparator;
      File('$base${sep}alas_del_reino$sep${RhythmLog.fileName}')
        ..parent.createSync(recursive: true)
        ..writeAsStringSync('$line\n', mode: FileMode.append);
    } catch (_) {}
  }

  /// F7 en `--prueba` (§18.5): pone el muñeco de práctica a 3 u delante,
  /// en el suelo; otra vez F7 lo quita. Devuelve true si la tecla es del
  /// combate.
  bool dummy() {
    if (!TestMode.on) return false;
    if (_props.remove(TrainingDummy.key) != null) {
      view.dummy(null);
      _say('Muñeco guardado');
      return true;
    }
    final me = _myPos;
    final up = me.normalized();
    final look = _lookDir();
    var flat = look - up * look.dot(up);
    if (flat.length2 < 1e-6) flat = _basis(up).$1;
    flat.normalize();
    final dir = (me + flat * 3).normalized();
    final g = game.flightWorld.surfaceRadius(dir);
    _props[TrainingDummy.key] = _Prop(PropKind.sack, dir * g, -flat);
    view.dummy(dir * g, facing: -flat);
    _say('Muñeco de práctica', detail: 'Cada golpe muestra su daño · F7 lo quita');
    return true;
  }

  /// Pone las piezas del claro de práctica (null las quita): los dos
  /// muñecos de paja y el de brazo (con la diana en el pecho), con los
  /// pies en el suelo y de cara a [facing]. El armero lo pone el mundo
  /// (no se golpea).
  void clearing(
    ({
      vm.Vector3 dummyA,
      vm.Vector3 dummyB,
      vm.Vector3 arm,
      vm.Vector3 facing,
    })?
    c,
  ) {
    for (final k in _clearingKeys) {
      if (_props.remove(k) != null) view.prop(k, null);
    }
    if (c == null) return;
    void put(String k, PropKind kind, vm.Vector3 at, vm.Vector3 facing) {
      _props[k] = _Prop(kind, at, facing);
      view.prop(k, kind, at: at, facing: facing);
    }

    put(_clearingKeys[0], PropKind.sack, c.dummyA, c.facing);
    put(_clearingKeys[1], PropKind.sack, c.dummyB, c.facing);
    // El de brazo mira al armero, con la diana de frente en el pecho
    // (dueño, 2026-12-15: antes la diana era otra pieza, al otro lado del
    // claro, y no se entendía dónde pegar).
    put(_clearingKeys[2], PropKind.arm, c.arm, -c.facing);
  }

  static const _clearingKeys = [
    'claro_muneco_a',
    'claro_muneco_b',
    'claro_brazo',
    'claro_diana',
  ];

  /// Un golpe a una pieza: su número, chispas, que se mece y el circuito.
  void _hitProp(String key, PlayerHit hit) {
    final p = _props[key];
    if (p == null) return;
    final dmg = p.dummy.hit(hit);
    _pop(dmg, strong: p.dummy.hits.last.reaction || hit.charge >= 0.99);
    if (key == TrainingDummy.key) {
      view.dummyHit(p.center - _myPos);
    } else {
      view.propHit(key, p.center - _myPos);
    }
    final dist = _myPos.distanceTo(p.center);
    _courseDid((c) => c.hit(CourseHit(
          // La diana: la del pecho del muñeco de brazo (§3).
          target: p.kind == PropKind.target || p.kind == PropKind.arm,
          heavy: hit.heavy,
          charge: hit.charge,
          arrow: hit.arrow,
          spell: hit.spell != null,
          distance: dist,
        )));
  }

  /// Si hay una pieza de práctica a menos de [range] (las barras se ven
  /// como en pelea, §4.1.1).
  bool _nearProp(double range) {
    final me = _myPos;
    for (final p in _props.values) {
      if (p.at.distanceTo(me) <= range) return true;
    }
    return false;
  }

  /// Cuánto va del aviso del muñeco de brazo (0–1; para las fotos).
  double get practiceArmWarning {
    var w = 0.0;
    for (final p in _props.values) {
      w = math.max(w, p.arm?.warning ?? 0);
    }
    return w;
  }

  /// El muñeco de brazo (`tutorial_combate.md` §3): barre con su ritmo
  /// si estás cerca y de frente; te pega como una salvaje de nivel 1,
  /// pero solo quita estamina.
  void _tickArms(double dt) {
    for (final e in _props.entries) {
      final p = e.value, a = p.arm;
      if (a == null) continue;
      final me = _myPos;
      final to = me - p.at;
      final up = p.at.normalized();
      final flat = to - up * to.dot(up);
      final d = flat.length;
      final awake = !_riding &&
          d < ArmDummy.wakeRange &&
          d > 1e-6 &&
          flat.dot(p.facing) / d > math.cos(math.pi / 3);
      if (game.dodging && !_riding) a.noteDodge();
      if (a.step(dt, awake: awake)) {
        _armSweep(p, flat, d, dodged: a.dodgeSeen || game.dodging);
        a.dodgeSeen = false;
      }
      view.armPose(e.key, a.raise, a.swing, warning: a.warning);
    }
  }

  /// El barrido llegó al frente. [dodged]: esquivaste durante el aviso
  /// o ahora (hacia cualquier lado, aunque te hayas salido del alcance).
  void _armSweep(_Prop p, vm.Vector3 flat, double d, {required bool dodged}) {
    if (dodged) {
      _logLine('Esquivado');
      _say('¡Esquivado!');
      _courseDid((c) => c.arm(ArmOutcome.dodged));
      return;
    }
    if (d > ArmDummy.reach + _myRadius()) return;
    final c = flat.dot(p.facing) / d;
    if (c < math.cos(ArmDummy.arcDeg / 2 * math.pi / 180)) return;
    final me = _myPos;
    final from = p.center;
    final toW = (from - me)..normalize();
    final look = _lookDir();
    final front = _frontal(look, toW);
    final ArmOutcome out;
    if (spellHand.barrier && front) {
      out = ArmOutcome.barrier;
      _blockKick = 1;
      view.burst(me + look * 0.7 + me.normalized() * 0.3,
          vm.Vector3(0.9, 1.6, 2.4));
      GameSounds.combat(SfxKind.clang, gain: 0.8, pitch: 1.5);
      _kick(0.01, 0.012);
    } else {
      final r = melee.receive(
        frontal: front,
        weight: ArmDummy.weight,
        relief: equipment.postureRelief,
      );
      // Nunca baja la vida: un golpe limpio cuesta estamina (§3).
      if (r == GuardResult.hit) melee.stamina.spend(ArmDummy.hitStamina);
      if (r != GuardResult.parried) {
        // Un empujón suave: si te pega no pasa nada grave (§3).
        final k = r == GuardResult.hit || r == GuardResult.guardBroken
            ? 0.12
            : 0.08;
        _shoveMe(me - from, k * ArmDummy.weight);
      }
      _guardEffects(r, me + look * 0.6 + me.normalized() * 0.3);
      if (r == GuardResult.hit) {
        GameSounds.combat(SfxKind.hitFlesh, gain: 0.6, pitch: 0.8);
        _kick(-0.02, 0.025);
      }
      out = switch (r) {
        GuardResult.parried => ArmOutcome.parried,
        GuardResult.blocked => ArmOutcome.blocked,
        GuardResult.guardBroken || GuardResult.hit => ArmOutcome.hit,
      };
    }
    _courseDid((c) => c.arm(out));
  }

  /// La de práctica entra en pelea en cuanto su cuerpo está (§4.8).
  void _tickPractice(double dt) {
    final key = _practice;
    if (key == null) return;
    _practiceT += dt;
    if (_inAnyFight(key) || _practiceT > 3) {
      _practice = null;
      return;
    }
    if (creatures.centerOf(key) == null) return;
    _openByHit(key);
    final f = _mine;
    if (!_practiceRhythm || f == null) return;
    for (final w in f.fight.wild) {
      if (f.wildKeys[w.id] != key) continue;
      w.rhythm = true;
      // Su sitio: a 3 u justo delante, a la altura del suelo (aunque se
      // haya movido antes de que se abra la pelea).
      final spot = _practiceSpot;
      w.home.setFrom(spot == null
          ? w.pos
          : spot + spot.normalized() * (w.pos.length - _groundUnder(w.pos)));
    }
  }

  /// La de ritmo no te sigue lejos (§18.15): si te alejas más de
  /// [rhythmLeash] u de donde apareció, se guarda sola.
  static const rhythmLeash = 15.0;

  void _leashRhythm() {
    final spot = _practiceSpot;
    final f = _mine;
    if (spot == null || f == null) return;
    final key = CreatureLink.practiceKey;
    if (!f.wildKeys.containsValue(key)) return;
    if (!f.fight.wild.any((w) => w.rhythm)) return;
    if (_flat(_myPos, spot) <= rhythmLeash) return;
    _finish(f, FightResult.defeat);
    creatures.dismiss(key);
    _practiceSpot = null;
    _say('Salvaje de ritmo guardada', detail: 'Te alejaste · F8 la vuelve a poner');
  }

  /// Ctrl: montado, la esquiva es de la montura.
  void dodge() {
    if (_riding) _mountDodge = 0.35;
  }

  bool get _mountDodging => _mountDodge > 0.1;

  /// Una esquiva a pie que empieza (§4.7): gasta estamina, suena el
  /// roce y la cámara se inclina hacia el lado del paso.
  void _watchDodge() {
    final dodging = !_riding && game.dodging;
    if (dodging && !_wasDodging) {
      melee.dodged();
      if (bow.drawing) _cancelBow = true; // la esquiva suelta la cuerda
      spellHand.interrupt(); // la esquiva corta la carga (§17.8)
      GameSounds.combat(SfxKind.cloth);
      final rider = game.localState.rider;
      final cam = game.cameraNode.globalTransform;
      final up = vm.Vector3(cam[4], cam[5], cam[6]);
      final fwd = vm.Vector3(cam[8], cam[9], cam[10]);
      final right = up.cross(fwd);
      final side = right.length2 < 1e-9
          ? 0.0
          : rider.forward.dot(right.normalized()) * rider.speed.sign;
      _kick(0.03 * side, 0.025);
    }
    _wasDodging = dodging;
  }

  // ── Equipo (§6) ──────────────────────────────────────────────────────

  /// Ponerse [id] desde la pantalla de personaje (`ui.md` §13.7). En
  /// plena pelea no (lo dice) y devuelve false.
  bool wear(String id) {
    if (!Equipment.isGear(id) || camp.inventory.count(id) == 0) return false;
    if (_mine != null) {
      creatures.say('No en plena pelea', detail: 'Cámbiate al terminar');
      return false;
    }
    _wear(id);
    return true;
  }

  /// Quitarse solo la armadura ([armor]) o solo el complemento; vuelve a
  /// la mochila (`ui.md` §13.7). En plena pelea no.
  bool takeOffSlot({required bool armor}) {
    if (_mine != null) {
      creatures.say('No en plena pelea', detail: 'Cámbiate al terminar');
      return false;
    }
    final old = equipment.takeOffSlot(armor: armor);
    if (old == null) return false;
    camp.inventory.add(old, 1);
    creatures.say('Te quitaste: ${_name(old)}');
    _save();
    _syncGear();
    return true;
  }

  void _wear(String id) {
    if (!camp.inventory.remove(id, 1)) return;
    final old = equipment.wear(id);
    if (old != null) camp.inventory.add(old, 1);
    creatures.say('Te pusiste: ${_name(id)}');
    _save();
    _syncGear();
  }

  void _takeOff() {
    final old = equipment.takeOff();
    if (old == null) return;
    camp.inventory.add(old, 1);
    creatures.say('Te quitaste: ${_name(old)}');
    _save();
    _syncGear();
  }

  static String _name(String id) {
    for (final d in CombatItems.all) {
      if (d.id == id) return d.name;
    }
    return id;
  }

  void _syncGear() {
    final g = GearView(
      armor: equipment.armor,
      hand: _held,
      trinket: equipment.trinket,
    );
    if (gear.value != g) gear.value = g;
  }

  // ── Dónde está cada uno ──────────────────────────────────────────────

  /// Si un golpe desde [toW] (del viajero hacia quien pega) entra en el
  /// cono del bloqueo mirando a [look], medido sobre el suelo: la
  /// inclinación de la cámara y la altura de la salvaje no cuentan
  /// (combate.md §4.4).
  bool _frontal(vm.Vector3 look, vm.Vector3 toW) {
    final up = _myPos.normalized();
    final l = look - up * look.dot(up), t = toW - up * toW.dot(up);
    if (l.length2 < 1e-8 || t.length2 < 1e-8) return true;
    l.normalize();
    t.normalize();
    return Melee.frontal(l.x, l.y, l.z, t.x, t.y, t.z);
  }

  vm.Vector3 _lookDir() {
    final h = game.cameraHeading.clone();
    return h.length2 < 1e-8 ? vm.Vector3(0, 0, 1) : (h..normalize());
  }

  /// Desde dónde golpeas: los ojos en 1.ª persona, el pecho en 3.ª.
  vm.Vector3 get _eye => game.firstPersonAmount > 0.5
      ? game.cameraPosition
      : _myPos + _myPos.normalized() * 0.35;

  vm.Vector3 get _mountPos {
    if (creatures.riding) {
      return creatures.centerOf(CreatureLink.companionKey) ?? _myPos;
    }
    return game.localState.bird.body.position;
  }

  double get _mountSize {
    if (creatures.riding) {
      return creatures.genomeOf(CreatureLink.companionKey)?.size ?? 1;
    }
    return 1;
  }

  /// Medio cuerpo de la montura (u): en el ave, medio ala.
  double get _mountHalf =>
      creatures.riding ? 0.4 * _mountSize : game.birdWingspan / 2;

  /// Alcance del golpe básico montado desde el centro de la montura: en
  /// el ave llega a [MountAim.close] u de la punta del ala (§9.2).
  double get _basicReach => creatures.riding
      ? MountMoves.basicReach(_mountSize)
      : math.max(MountMoves.basicReach(1), _mountHalf + MountAim.close);

  bool _airborne() {
    final a = game.localState.active;
    final alt = a.position.length - game.flightWorld.surfaceRadius(a.up);
    return !a.isGrounded && alt > 6;
  }

  double _myAltitude() {
    final a = game.localState.active;
    return math.max(0, a.position.length - game.flightWorld.surfaceRadius(a.up));
  }

  /// Radio de lo que un golpe puede tocar de ti (§2.1).
  double _myRadius() {
    if (creatures.riding) return 0.5 * _mountSize;
    return game.localState.mounted ? 0.6 : 0.3;
  }

  /// Las salvajes que un golpe tuyo puede tocar cerca de [p]: las de tu
  /// pelea; fuera de una, las que andan sueltas (no en otra pelea).
  /// Devuelve (clave de criatura, centro, radio).
  List<({String key, vm.Vector3 center, double radius})> _candidates(
    vm.Vector3 p,
    double range, {
    bool tired = false,
  }) {
    final out = <({String key, vm.Vector3 center, double radius})>[];
    for (final e in _props.entries) {
      final c = e.value.center, r = e.value.radius;
      if (c.distanceTo(p) <= range + r) {
        out.add((key: e.key, center: c, radius: r));
      }
    }
    final f = _mine;
    if (f != null) {
      for (final w in f.fight.wild) {
        // Cansada no se le pega, pero su cuerpo sigue ahí (el choque).
        if (w.tired && !tired) continue;
        final k = f.wildKeys[w.id];
        final c = k == null ? null : creatures.centerOf(k);
        if (c == null || c.distanceTo(p) > range + w.radius) continue;
        out.add((key: k!, center: c, radius: w.radius));
      }
      return out;
    }
    for (final w in creatures.wildsNear(p, range)) {
      if (_inAnyFight(w.key)) continue;
      out.add((
        key: w.key,
        center: w.position,
        radius: ArrowFlight.targetRadius(w.genome.size),
      ));
    }
    return out;
  }

  bool _inAnyFight(String key) => _fights.values.any(
    (f) => !f.finished && f.wildKeys.containsValue(key),
  );

  // ── Mi criatura para la pelea ───────────────────────────────────────

  /// Mi criatura para la pelea: la de afuera (o montada) o el ave montada.
  /// Null si no tengo ninguna (peleo solo).
  Fighter? _myFighter() {
    final c = creatures.companionOut;
    if (c != null && creatures.hasFighter) {
      return Fighter(_combatantOf(c), size: c.genome.size, owner: _me)
        ..chargeRate = equipment.abilityFactor
        ..runSpeed = creatures.runSpeedOf(CreatureLink.companionKey);
    }
    if (game.localState.mounted) {
      const lv = 5;
      final comb = Combatant(
        id: 'p:$_me:ave',
        side: Side.party,
        species: 0,
        seed: game.birdSeed,
        level: lv,
        elements: const [CreatureElement.wind],
        maxHp: 30 + 6 * lv,
        atk: 8.0 + 2 * lv,
        def: 2 + 0.8 * lv,
        spd: 6 + 0.5 * lv,
        techniques: [
          for (final t in Techniques.loadout(const [CreatureElement.wind], 10))
            t.id,
        ],
        owner: _me,
        name: 'Tu ave',
      );
      final hp = _hp[game.birdSeed];
      if (hp != null) comb.hp = math.min(hp, comb.maxHp.toDouble());
      return Fighter(comb, owner: _me)..chargeRate = equipment.abilityFactor;
    }
    return null;
  }

  Combatant _combatantOf(Companion c) {
    final k = Combatant.fromGenome(
      'p:$_me:${c.genome.seed}',
      Side.party,
      c.genome,
      level: c.level,
      owner: _me,
      name: c.name,
    );
    final hp = _hp[c.genome.seed];
    if (hp != null) k.hp = math.min(hp, k.maxHp.toDouble());
    return k;
  }

  // ── Abrir, entrar, salir y terminar ──────────────────────────────────

  /// Una territorial empezó a advertir: advierte, carga y lanza un tajo;
  /// la zona se abre solo si conecta (§2.1). Ahora con o sin criatura.
  void _onWarn(String key) {
    if (_peaceful || _mine != null || !_host) return;
    _startStrike(key, hunting: false);
  }

  void _startStrike(String key, {required bool hunting}) {
    if (_strikes.containsKey(key) ||
        _strikes.length >= WildStrike.maxAtOnce) {
      return;
    }
    final g = creatures.genomeOf(key);
    final p = creatures.centerOf(key);
    if (g == null || p == null) return;
    final s = WildStrike(key, size: g.size, hunting: hunting);
    _strikes[key] = (s, CombatDrive(goal: p.clone(), look: _myPos.clone()));
  }

  void _tickStrikes(double dt) {
    if (_strikes.isEmpty) return;
    final me = _myPos;
    final up = me.normalized();
    final alt = _myAltitude();
    final night = _nightness(game.hour.value);
    final lights = camp.creatureLights;
    for (final (s, drive) in _strikes.values.toList()) {
      final p = creatures.centerOf(s.key);
      if (p == null || _mine != null || _peaceful) {
        s.cancel();
      } else if (s.hunting && (night < 0.5 || _litBy(lights, me))) {
        s.cancel();
      } else {
        final struck = s.step(dt, p, me, alt, up, creatures.runSpeedOf(s.key));
        drive.goal.setFrom(s.goal);
        drive
          ..look = me
          ..speed = math.max(0.5, s.speed)
          ..gesture = s.crouched ? BodyGesture.sit : BodyGesture.stand;
        creatures.drive(s.key, drive);
        // Sin disco en el suelo: el cuerpo-a-cuerpo se lee en el cuerpo
        // (§18.8); el disco era el velo naranja bajo los pies.
        if (struck) {
          var hit = s.hits(
            me,
            alt,
            up,
            dodging: game.dodging || _mountDodging,
            targetRadius: _myRadius(),
          );
          // Bloquear también cuenta (§2.1); con parry la abres tú.
          var parried = false;
          var dmg = 0.0;
          if (hit && !_riding) {
            final g = creatures.genomeOf(s.key);
            final toW = (p - me)..normalize();
            final look = _lookDir();
            final r = melee.receive(
              frontal: _frontal(look, toW),
              weight: 1,
              relief: equipment.postureRelief,
            );
            parried = r == GuardResult.parried;
            final lv = g == null ? 3 : _wildLevel(g, p);
            dmg = melee.damageThrough(
              r,
              ActionFight.playerDamage(lv, 1) * (1 - equipment.damageReduction),
            );
            _guardEffects(r, s.mark, attacker: s.key);
          }
          s.resolve(hit: hit && !parried);
          view.burst(s.mark, vm.Vector3(1.2, 0.5, 1.6), big: hit);
          if (hit) {
            final key = s.key;
            _dropStrike(key);
            if (parried) {
              _openByHit(key);
            } else {
              _ambush(key);
              if (dmg > 0) _hurt(dmg);
            }
            continue;
          }
        }
      }
      if (s.finished) _dropStrike(s.key);
    }
  }

  static bool _litBy(List<(vm.Vector3, double)> lights, vm.Vector3 me) =>
      lights.any((l) => l.$1.distanceTo(me) < l.$2);

  void _dropStrike(String key) {
    if (_strikes.remove(key) == null) return;
    if (!_inAnyFight(key)) creatures.drive(key, null);
  }

  /// Su tajo conectó: la zona se abre en emboscada (§2).
  void _ambush(String key) {
    final mine = _myFighter();
    final mounted = _riding && mine != null;
    if (_host) {
      _open(key, ambush: true, opener: _me, openerFighter: mine, mounted: mounted);
    } else {
      coop.session?.sendGame(
        CombatNet.challenge(key, mine?.toJson(), ambush: true, mounted: mounted),
      );
    }
  }

  /// Tu golpe conectó con [key] fuera de una pelea: la abres (primer
  /// golpe, §2) y el golpe cuenta.
  void _openByHit(
    String key, {
    PlayerHit? hit,
    MountMove? move,
    List<String> targets = const [],
  }) {
    if (_inAnyFight(key)) return;
    final c = creatures.centerOf(key);
    if (c == null || zones.at(c) != null) return;
    _dropStrike(key);
    final mine = _myFighter();
    final mounted = _riding && mine != null;
    if (_host) {
      if (!_open(key, ambush: false, opener: _me, openerFighter: mine, mounted: mounted)) {
        return;
      }
      final f = _mine;
      if (f == null) return;
      if (hit != null) f.fight.playerHit(_me, key, hit);
      if (move != null) f.fight.mountMove(_me, move, targets);
    } else {
      coop.session?.sendGame(
        CombatNet.challenge(
          key,
          mine?.toJson(),
          ambush: false,
          mounted: mounted,
          air: _airborne(),
          hit: hit,
          move: move,
          targets: targets,
        ),
      );
    }
  }

  /// Anfitrión: abre una zona alrededor de [key] (y su manada).
  bool _open(
    String key, {
    required bool ambush,
    required String opener,
    required Fighter? openerFighter,
    bool mounted = false,
    bool? air,
    List<(String, CreatureGenome, int)>? team,
    void Function(bool, Set<String>)? onEnd,
    vm.Vector3? at,
  }) {
    final center0 = at ?? creatures.centerOf(key);
    if (center0 == null) return false;
    final wildKeys = team != null
        ? [for (final t in team) t.$1]
        : [key, ...creatures.packOf(key, 15).where((k) => !_inAnyFight(k)).take(3)];
    final r = FightZone.radiusFor(wildKeys.length + 1);
    final depth = creatures.waterDepthAt(center0);
    final flying = air ?? (opener == _me && _airborne());
    final shape = flying
        ? ZoneShape.air
        : (depth > 1 ? ZoneShape.water : ZoneShape.ground);
    final center = switch (shape) {
      ZoneShape.air => opener == _me ? _myPos.clone() : center0.clone(),
      ZoneShape.water =>
        center0.normalized() *
            (game.flightWorld.surfaceRadius(center0.normalized()) + depth),
      ZoneShape.ground =>
        center0.normalized() *
            game.flightWorld.surfaceRadius(center0.normalized()),
    };
    if (!zones.canOpen(center, r)) return false;
    final z = zones.open(center, shape, r, waterDepth: depth)!;
    final wild = <Fighter>[];
    for (var i = 0; i < wildKeys.length; i++) {
      final k = wildKeys[i];
      final g = team?[i].$2 ?? creatures.genomeOf(k);
      if (g == null) continue;
      final lv =
          team?[i].$3 ?? _wildLevel(g, creatures.centerOf(k) ?? center);
      final c = Combatant.fromGenome(k, Side.wild, g, level: lv);
      _prepare(c, z);
      // En el aire, las de alas vuelan a su rapidez (§18.19).
      final f = Fighter(c, size: g.size)
        ..runSpeed = shape == ZoneShape.air
            ? creatures.flySpeedOf(k)
            : creatures.runSpeedOf(k);
      final p = creatures.centerOf(k);
      if (p != null) {
        f.pos.setFrom(p);
        f.goal.setFrom(p);
      }
      wild.add(f);
    }
    final fight = ActionFight(
      zoneId: z.id,
      wild: wild,
      ambush: ambush,
      waterZone: shape == ZoneShape.water,
      seed: z.id * 977 + wildKeys.length,
    );
    if (openerFighter != null) _prepare(openerFighter.c, z);
    fight.join(opener, creature: openerFighter, mounted: mounted);
    final f = _fights[z.id] = _Fight(
      z,
      fight,
      {for (final k in wildKeys) k: k},
      host: true,
      onEnd: onEnd,
    );
    f.everInside.add(opener);
    _addWall(z);
    _log.clear();
    // Sin cartel (§18.1): la pelea empieza en el cuerpo de la salvaje.
    coop.session?.sendGame(CombatNet.zone(z, fight, f.wildKeys));
    return true;
  }

  /// Ajusta a una criatura a la zona (agua: lenta y hundida, §7.4).
  void _prepare(Combatant c, FightZone z) {
    if (z.shape != ZoneShape.water || c.aquatic) return;
    c.slowInWater = true;
    final g = speciesByNumber(c.species);
    final size = g == null ? 1.0 : (g.minSize + g.maxSize) / 2;
    c.sunk = z.waterDepth > size * 0.6;
  }

  void _addWall(FightZone z) {
    List<double>? ground;
    if (z.shape == ZoneShape.ground) {
      final (t, b) = _basis(z.up);
      final base = z.center.length;
      ground = [
        for (var i = 0; i < 32; i++)
          () {
            final a = i * 2 * math.pi / 32;
            final p =
                z.center +
                t * (math.cos(a) * z.radius) +
                b * (math.sin(a) * z.radius);
            return game.flightWorld.surfaceRadius(p.normalized()) - base;
          }(),
      ];
    }
    view.addZone(z, ground: ground);
  }

  /// La salvaje de mi pelea que miro (o null: la primera en pie).
  String? _aimedFighter(_Fight f) {
    final cam = game.cameraPosition;
    final dir = _lookDir();
    String? best;
    var bestDot = -2.0;
    for (final w in f.fight.wild) {
      if (w.tired) continue;
      final k = f.wildKeys[w.id];
      final p = k == null ? null : creatures.centerOf(k);
      if (p == null) continue;
      final to = (p - cam)..normalize();
      final d = to.dot(dir);
      if (d > bestDot) {
        bestDot = d;
        best = w.id;
      }
    }
    return best;
  }

  /// Entrar y salir de las zonas (§3): cruzar la pared.
  void _membership() {
    final me = _myPos;
    for (final f in _fights.values) {
      if (f.finished) continue;
      final inside = f.zone.contains(me);
      final joined = f.fight.players.containsKey(_me);
      if (inside && !joined) {
        if (_askedJoin == f.zone.id || _mine != null) continue;
        final c = _myFighter();
        if (c != null) _prepare(c.c, f.zone);
        final mounted = _riding && c != null;
        if (f.host) {
          f.fight.join(_me, creature: c, mounted: mounted);
          f.everInside.add(_me);
        } else {
          _askedJoin = f.zone.id;
          coop.session?.sendGame(
            CombatNet.enter(f.zone.id, c?.toJson(), mounted: mounted),
          );
        }
      } else if (!inside && joined) {
        _leave(f);
      }
    }
  }

  void _leave(_Fight f, {bool quiet = false}) {
    final c = f.fight.creatureOf(_me);
    if (c != null) _hp[c.c.seed] = c.c.hp;
    creatures.drive(CreatureLink.companionKey, null);
    f.fight.leave(_me);
    if (!f.host) coop.session?.sendGame(CombatNet.leave(f.zone.id));
  }

  /// Termina una pelea en esta PC (§3.1, §8.5).
  void _finish(_Fight f, FightResult r) {
    if (f.finished) return;
    f.finished = true;
    f.zone.opening = false;
    final b = f.fight;
    final mine = b.creatureOf(_me);
    final wasIn = b.players.containsKey(_me) || f.everInside.contains(_me);
    if (wasIn && r == FightResult.victory) {
      final comp = creatures.companionOut;
      if (comp != null && mine != null && mine.c.species != 0) {
        for (final lv in comp.gainXp(10 * b.wildLevels)) {
          final learns = lv == 5 || lv == 10;
          _say(
            '${comp.name} sube a nivel $lv',
            detail: learns ? 'Aprende una técnica nueva' : null,
          );
        }
        creatures.saveParty();
        // Ganar con ella a tu lado (`codice_v2.md` §1, tarea 6).
        creatures.researchTask(comp.species.number, CodexTask.fight);
      }
      // A veces un material (1 de cada 3).
      if ((b.seed + b.time.round()) % 3 == 0) {
        final bird = b.wild.any(
          (w) => speciesByNumber(w.c.species)?.plan == BodyPlan.bird,
        );
        camp.inventory.add(bird ? CombatItems.pluma : CombatItems.escama, 1);
      }
    }
    if (mine != null) {
      _hp[mine.c.seed] = mine.tired ? mine.c.maxHp * 0.5 : mine.c.hp;
      _save();
    }
    _release(f);
    if (f.host) {
      for (final w in b.wild) {
        final k = f.wildKeys[w.id];
        if (k == null) continue;
        if (w.tired && r == FightResult.victory) creatures.calm(k, 30);
        if (k.startsWith('duelo:')) creatures.dismiss(k);
      }
      coop.session?.sendGame(CombatNet.end(f.zone.id, r));
    }
    f.onEnd?.call(r == FightResult.victory, f.everInside);
    if (_askedJoin == f.zone.id) _askedJoin = null;
  }

  /// Las criaturas vuelven a su vida.
  void _release(_Fight f) {
    for (final k in f.wildKeys.values) {
      creatures.drive(k, null);
      _drives.remove(k);
    }
    if (f.fight.players.containsKey(_me) || f.everInside.contains(_me)) {
      creatures.drive(CreatureLink.companionKey, null);
    }
  }

  // ── Duelos (`aldeas_y_liga.md` §8) ───────────────────────────────────

  /// Hay una pelea en curso para mí.
  @override
  bool get busy => _mine != null;

  @override
  void requestDuel(DuelRequest request, void Function(DuelOutcome) onEnd) {
    final ok = openDuel(
      id: request.id,
      center: request.center,
      team: [
        for (final c in request.team)
          (species: c.species, level: c.level, seed: c.seed),
      ],
      onEnd: (won, inside) =>
          onEnd(DuelOutcome(won: won, playersInside: inside)),
    );
    if (!ok) creatures.say(request.title, detail: 'Ahora no se puede: vuelve a intentarlo');
  }

  /// Solo fotos: [id] en la mano (y flechas).
  void debugEquip(String id) {
    final inv = camp.inventory;
    if (inv.count(id) == 0) inv.add(id, 1);
    if (inv.count(CombatItems.flecha) == 0) inv.add(CombatItems.flecha, 20);
    final slot = inv.bringToBar(id, swapWith: () => camp.selected.value);
    if (slot != null) camp.select(slot);
  }

  /// Solo fotos: gana ya la pelea en la que estoy.
  void debugWin() {
    final f = _mine;
    if (f != null) _finish(f, FightResult.victory);
  }

  /// Abre un duelo con un equipo (§14, pregunta 8: tú también peleas).
  /// [spots]: dónde aparece cada una (si no, a un costado del centro).
  bool openDuel({
    required String id,
    required vm.Vector3 center,
    required List<({int species, int level, int seed})> team,
    required void Function(bool won, Set<String> inside) onEnd,
    List<vm.Vector3> spots = const [],
  }) {
    if (!_host || busy) return false;
    final (t, b) = _basis(center.normalized());
    final list = <(String, CreatureGenome, int)>[];
    for (var i = 0; i < team.length && i < 4; i++) {
      final s = speciesByNumber(team[i].species);
      if (s == null) continue;
      final g = CreatureGenome(s, team[i].seed);
      final at = i < spots.length
          ? spots[i]
          : center + t * (4.0 + i * 1.5) + b * (i * 1.5);
      final key = creatures.spawnTemporary('duelo:$id:$i', g, at);
      list.add((key, g, team[i].level));
    }
    if (list.isEmpty) return false;
    final mine = _myFighter();
    return _open(
      list.first.$1,
      ambush: false,
      opener: _me,
      openerFighter: mine,
      mounted: _riding && mine != null,
      team: list,
      onEnd: onEnd,
      at: center,
      air: false,
    );
  }

  // ── Cuadro ───────────────────────────────────────────────────────────

  /// Lo que comieron las criaturas de cada jugador (`pesca_y_cocina.md`
  /// §6.5); lo leen todas las peleas.
  final Map<String, FightMeal> _meals = {};
  FightMeal _mealSent = FightMeal.none;
  double _mealSentAt = -100;

  /// Pone lo mío en todas las peleas; el invitado se lo manda al
  /// anfitrión cuando cambia (y cada 10 s mientras dure).
  void _shareMeals() {
    final mine = FightMeal.of(game.creatureMeals);
    if (mine.isNone) {
      _meals.remove(_me);
    } else {
      _meals[_me] = mine;
    }
    for (final f in _fights.values) {
      f.fight.meals = _meals;
    }
    final s = coop.session;
    if (s == null || s.isHost) return;
    final changed = mine != _mealSent;
    if (changed || (!mine.isNone && _clock - _mealSentAt > 10)) {
      _mealSent = mine;
      _mealSentAt = _clock;
      s.sendGame({'k': 'f6comida', 'm': mine.toJson()});
    }
  }

  void _frame(double dt) {
    if (game.planetSeed == null) return;
    _lastClock = _clock;
    _clock += dt;
    _glowMarks();
    if (BowPhoto.on) _photoTick(dt);
    // Las fotos de flecha y hechizos (§18.32): en la pausa de cada
    // captura ni el guion ni el combate avanzan.
    if (!PhotoHold.on) {
      if (ArrowPhoto.on) _arrowPhotoTick(dt);
      if (SpellPhoto.on) _spellPhotoTick(dt);
    }
    dt = PhotoHold.pass(dt);
    _shareMeals();
    _windWake(dt);
    game
      ..walkScale = _riding ? 1 : walkFactor
      ..fallScale = equipment.fallFactor;
    _mountDodge = math.max(0, _mountDodge - dt);
    _blockKick = math.max(0, _blockKick - dt * 6);
    _bounce = math.max(0, _bounce - dt / HitFeedback.bounceTime);
    // Agotado (§4.1): la mano baja con fundido y se oye la respiración.
    final out = melee.stamina.exhausted && !_riding;
    _tired += ((out ? 1.0 : 0.0) - _tired) * (1 - math.exp(-6 * dt));
    if (out) {
      _pantT -= dt;
      if (_pantT <= 0) {
        _pantT = 0.8;
        GameSounds.combat(SfxKind.pant, gain: 0.8);
      }
    } else {
      _pantT = 0;
    }
    _knockHand = math.max(0, _knockHand - dt / HitFeedback.knockTime);
    _shove = math.max(0, _shove - dt * 4);
    _bowRelease = math.max(0, _bowRelease - dt / WeaponPose.bowReleaseTime);
    _tickSpells(dt);
    final s = coop.session;
    if (s != null && !s.isHost && !creatures.mirrorWilds) {
      creatures.mirrorWilds = true;
    } else if ((s == null || s.isHost) && creatures.mirrorWilds) {
      creatures.endMirror();
    }
    final held = _held;
    if (held != _lastHeld) {
      _lastHeld = held;
      melee.weapon = Weapons.of(held);
      bow
        ..drawing = false
        ..draw = 0;
      _syncGear();
    }
    // Sin vida: sales de la pelea (§4.7).
    if (game.health.isDead) {
      final f = _mine;
      if (f != null) _leave(f, quiet: true);
      _attackHeld = _blockHeld = _attackTap = false;
    }

    _watchBird();
    _watchDodge();
    _tickPractice(dt);
    _leashRhythm();
    if (_knock.isNotEmpty) _knock.removeWhere((_, k) => _clock >= k.until);
    zones.step(dt);
    _membership();
    _swapCheck();
    _arrowTargets = arrows.arrows.isEmpty && bolts.bolts.isEmpty
        ? const []
        : _targetsForArrows();
    for (var i = _step.take(dt); i > 0; i--) {
      _fixed(CombatStep.dt);
    }
    for (final f in _fights.values.toList()) {
      if (!f.finished) _afterSteps(f);
    }
    _fights.removeWhere((id, f) {
      if (f.finished && zones.byId(id) == null) {
        view.removeZone(id);
        return true;
      }
      return false;
    });
    _tickNight(dt);
    _tickStrikes(dt);
    _recover(dt);
    _brote(dt);
    _net(dt);
    _netCharge(dt);
    _gear(dt);
    final w = Weapons.of(held);
    camp
      ..spellColor = spellColor(_chosen)
      ..spellBarrier = spellHand.barrier;
    if (w.isBow) {
      pose = BowPhoto.pose ??
          WeaponPose.bow(bow.draw, release: _bowRelease);
    } else if (w.isCaster) {
      // La izquierda carga (§17.4): la derecha en guardia o pinchando.
      pose = WeaponPose.of(
        melee,
        time: _clock,
        blockKick: _blockKick,
      ).withOff(spellHand.shown, sweep: 1);
    } else if (w.kind == WeaponKind.shield && melee.blocking) {
      // Con escudo bloquea la izquierda: la espada queda en guardia
      // (§17.2); el golpe bloqueado empuja el escudo.
      // El parry empuja con el escudo (§18.3).
      final push = math.sin(math.pi * _shove);
      pose = WeaponPose(z: -0.04 * _blockKick + 0.07 * push, off: 1);
    } else {
      pose = WeaponPose.of(
        melee,
        time: _clock,
        blockKick: _blockKick,
      ).withOff(0, sweep: w.sweepScale);
    }
    // Con `--foto-armas` manda la pose del guion (§18.23).
    if (BowPhoto.pose case final p?) pose = p;
    // La mano de la vista la dibuja (§4.6, `HandView.weapon`).
    // Rebote al conectar y desacomodo al recibir (§4.6.1), con fundido;
    // agotado, la mano baja y tiembla (§4.1).
    final bounce = _bounce * _bounce, knock = _knockHand * _knockHand;
    final tired = _tired;
    final shake = tired * 0.004 * math.sin(_clock * 47);
    pose = pose.nudged(
      dy: -0.04 * knock - 0.03 * tired + shake,
      dz: -0.03 * bounce - 0.05 * knock,
      dPitch: 0.1 * bounce + 0.12 * tired,
    );
    camp.weaponPose = _mountFights ? WeaponPose.rest : pose;
    // Las clavadas siguen a su criatura; la mira y el zoom del arco.
    if (arrows.arrows.isNotEmpty) {
      arrows.follow(
        (k) => _propCenter(k) ?? creatures.centerOf(k),
      );
    }
    view.arrows(arrows.arrows);
    for (final b in bolts.bolts) {
      view.trail(b.position, spellColor(b.spell),
          size: 0.09 + 0.05 * b.charge, core: spellCore(b.spell));
      _boltTrail(b.position, b.spell);
    }
    final aiming = w.isBow && !_mountFights;
    if (!aiming) _aiming = false;
    // Con `--foto-arco` manda la pose del guion (también sobre el hombro
    // en 3.ª persona, como al tensar de verdad).
    final drawn = BowPhoto.pose?.off ?? bow.draw;
    final zoom = math.max(drawn, _aiming ? 0.7 : 0.0);
    game.aimZoom = aiming ? zoom : 0;
    // La vista con peso (§18.11): el golpe inclina y empuja la cámara (y
    // con ella los brazos).
    final lean = _riding || aiming
        ? CombatLean.none
        : WeightyView.of(
            kind: w.kind,
            phase: melee.phase,
            swing: melee.swing,
            progress: melee.progress,
            charge: melee.phase == MeleePhase.charging
                ? melee.chargeNow
                : melee.charge,
          );
    game.cameraLean(lean.roll, lean.pitch, lean.push);
    // Apuntar en 3.ª persona (§17.9): sobre el hombro al tensar el arco o
    // cargar un hechizo.
    game.shoulderAim = _riding
        ? 0
        : aiming
            ? math.min(1.0, zoom * 1.5)
            : (w.isCaster && spellHand.charging ? 1.0 : 0.0);
    // La mira no toca el suelo por el encuadre: la vista sube al tensar,
    // también montado o en el aire (§5.0).
    game.aimLift = aiming ? math.min(1.0, zoom * 1.5) : 0;
    final a = aiming ? zoom : -1.0;
    if ((a - aim.value).abs() > 0.01 || (a == -1) != (aim.value == -1)) {
      aim.value = a;
    }
    view.update(dt, game.cameraPosition);
    _hudAcc += dt;
    if (_hudAcc >= 0.1) {
      _hudAcc = 0;
      _updateHud();
    }
  }

  // ── Combos con la montura (§17.10) ──────────────────────────────────

  /// La caída, el rescate del ave y la embestida, a paso fijo.
  void _tickAir(double dt) {
    final rider = game.localState.rider;
    final r = air.step(dt, airborne: rider.isFalling, mounted: _riding);
    if (r == Rescue.just) {
      // El rescate justo: destello, campanada y el +25 % (§17.10.3).
      flash.value++;
      view.burst(_myPos, vm.Vector3(2.4, 2.1, 1.2), big: true);
      GameSounds.combat(SfxKind.parry, pitch: 1.3);
      game.slowTime(0.3, 0.3);
      _say('¡Rescate justo!', detail: '+25 % al siguiente golpe');
    }
    _ram(dt);
  }

  /// Cuánto falta (s) para tocar el suelo cayendo.
  double _fallLeft() {
    final rider = game.localState.rider;
    final p = rider.position;
    final up = p.normalized();
    final h = p.length - game.flightWorld.surfaceRadius(up);
    return AerialCombo.fallTime(h, -rider.velocity.dot(up));
  }

  /// Rapidez hacia abajo del viajero (u/s).
  double _downSpeed() {
    final rider = game.localState.rider;
    return -rider.velocity.dot(rider.position.normalized());
  }

  /// Un combo bien hecho: el +25 % al siguiente golpe (§17.10.6).
  void _airReward(String what) {
    air.reward();
    _say(what, detail: '+25 % al siguiente golpe');
    GameSounds.combat(SfxKind.clang, gain: 0.5, pitch: 1.6);
  }

  /// X cayendo (§17.10.3): se anota cómo silbaste (el ave la llama
  /// `Ride`). Llamar antes de que el ave salga.
  void whistled() {
    final r = air.whistled(_fallLeft(), overEnemy: _enemyBelow());
    if (r == Rescue.late) _logLine('Silbaste tarde');
  }

  /// Hay una salvaje debajo de ti (a menos de 4 u de lado).
  bool _enemyBelow() {
    final me = _myPos;
    final up = me.normalized();
    for (final c in _candidates(me, 40)) {
      if (_props.containsKey(c.key)) continue;
      final to = c.center - me;
      final down = -to.dot(up);
      if (down > 0 && (to + up * down).length < 4) return true;
    }
    return false;
  }

  /// Embestir con la montura a más de 8 u/s (§17.10.4): daño por peso ×
  /// rapidez a lo que toque, solo dentro de una pelea tuya.
  void _ram(double dt) {
    if (!_riding || _mine == null) {
      _ramFrom = null;
      return;
    }
    final at = _mountPos;
    final from = _ramFrom;
    _ramFrom = at.clone();
    if (from == null || dt <= 0) return;
    final v = (at - from) / dt;
    final speed = v.length;
    final dmg = AerialCombo.ramDamage(_mountSize, speed);
    if (dmg <= 0) return;
    for (final c in _candidates(at, _mountSize + 1)) {
      if (_props.containsKey(c.key)) continue;
      if (c.center.distanceTo(at) > _mountSize * 0.6 + c.radius) continue;
      final last = _rammedAt[c.key];
      if (last != null && _clock - last < AerialCombo.ramEvery) continue;
      _rammedAt[c.key] = _clock;
      _myHit(c.key, PlayerHit(base: dmg, poise: 2 + speed * 0.2, heavy: true));
      creatures.hitReaction(c.key, v, HitFeedback.recoil(SwingKind.heavy));
      view.burst(c.center, vm.Vector3(2.0, 1.5, 0.9), big: true);
      GameSounds.combat(SfxKind.thump, gain: 0.9, pitch: 0.8);
      _kick(0.0, 0.03);
    }
  }

  /// Un paso fijo: el arma, el arco, las flechas y las peleas.
  void _fixed(double dt) {
    _tickAir(dt);
    _tickAirChase(dt);
    for (final p in _props.values) {
      p.dummy.step(dt);
    }
    _tickArms(dt);
    // Correr a pie no gasta estamina (§4.1, dueño 2026-12-09).
    for (final f in _fights.values) {
      if (!f.finished) _syncPositions(f);
    }
    final w = melee.weapon;
    final attack = SpellPhoto.attack ?? (_attackHeld || _attackTap);
    _attackTap = false;
    if (_mountFights || !w.isCaster) {
      mana.step(dt);
      spellHand
        ..charging = false
        ..barrier = false;
    }
    if (_mountFights) {
      melee.step(dt, attack: false, block: false);
    } else if (w.isCaster) {
      // Carga y suelta (§17.4); sin maná para nada, el bastón pincha.
      final sp = _chosen;
      final canCast = sp != null && mana.value + 1e-9 >= sp.mana;
      final poke = !spellHand.charging && !canCast;
      final s = melee.step(dt, attack: poke && attack, block: false);
      if (s != null) {
        _swing(s);
      } else {
        _sweepBlade();
      }
      final cast = spellHand.step(
        dt,
        attack: attack && !poke,
        block: _blockHeld,
        spell: sp,
        mana: mana,
        knowsBarrier: _knowsBarrier,
        speed: w.castSpeed,
      );
      if (cast != null) _cast(cast);
      // Cargar un hechizo no deja recuperar estamina (§4.1).
      if (spellHand.charging) melee.stamina.hold();
    } else if (w.isBow) {
      melee.step(dt, attack: false, block: false);
      final shot = bow.step(
        dt,
        attack: attack,
        cancel: _cancelBow,
        hasArrows: camp.inventory.count(CombatItems.flecha) > 0,
        quick: equipment.hawkEye,
        stamina: melee.stamina,
      );
      _cancelBow = false;
      if (shot != null) {
        _shoot(shot);
        _bowRelease = 1;
      }
    } else {
      // Clavada, el arma casi no avanza; lo demás sigue.
      final stuck = _clock < _stuckUntil;
      final s = melee.step(
        stuck ? dt * 0.06 : dt,
        attack: attack,
        block: _blockHeld && !_riding,
      );
      if (s != null) {
        _swing(s);
      } else {
        _sweepBlade();
      }
      _tickStep(dt);
    }
    // Tiempo bala al empezar a tensar o cargar cayendo (§17.10.2).
    final charging = bow.draw > 0 || spellHand.charging;
    if (charging && !_wasCharging && air.falling &&
        air.tryBulletTime(
          stamina: melee.stamina.value,
          timeLeft: _fallLeft(),
        )) {
      melee.stamina.spend(AerialCombo.bulletCost);
      game.slowTime(AerialCombo.bulletTime, AerialCombo.bulletScale);
      GameSounds.combat(SfxKind.cloth, gain: 0.7, pitch: 0.6);
    }
    _wasCharging = charging;
    if (arrows.arrows.isNotEmpty) {
      for (final h in arrows.step(
        dt,
        ground: _arrowGround,
        groundKind: _arrowGroundKind,
        solid: _arrowSolid,
        targets: _arrowTargets,
        fires: _arrowFires(),
      )) {
        if (h.arrow.owner.isNotEmpty) {
          _remoteArrowHit(h);
        } else {
          _arrowHit(h);
          _sendArrowEnd(h.arrow);
        }
      }
      _pickArrows();
    }
    if (bolts.bolts.isNotEmpty) {
      for (final h in bolts.step(
        dt,
        ground: game.flightWorld.surfaceRadius,
        targets: _arrowTargets,
      )) {
        _boltHit(h);
      }
    }
    for (final f in _fights.values) {
      if (f.finished || !f.host) continue;
      f.fight.step(dt);
    }
    _separate(dt);
  }

  /// El empujón que me dio un golpe (§18.10): velocidad y hasta cuándo.
  vm.Vector3 _shoveVel = vm.Vector3.zero();
  double _shoveUntil = 0;

  /// Me empuja [dist] u hacia [dir] en 0,15 s.
  void _shoveMe(vm.Vector3 dir, double dist) {
    final up = _myPos.normalized();
    final flat = dir - up * dir.dot(up);
    if (flat.length2 < 1e-8) return;
    _shoveVel = flat.normalized() * (dist / 0.15);
    _shoveUntil = _clock + 0.15;
  }

  /// Los cuerpos no se atraviesan (§18.10): a paso fijo, me saca de cada
  /// criatura cercana (cuerpo y cabeza, con margen para la cámara) y
  /// aplica el empujón de un golpe.
  void _separate(double dt) {
    if (_riding || game.planetSeed == null) return;
    final me = _myPos;
    final up = me.normalized();
    final move = vm.Vector3.zero();
    if (_clock < _shoveUntil) move.addScaled(_shoveVel, dt);
    if (_stepLeft > 0) {
      final d = math.min(_stepLeft, _stepSpeed * dt);
      _stepLeft -= d;
      _stepped += d;
      move.addScaled(_stepDir, d);
    }
    final spheres = <(vm.Vector3, double)>[];
    for (final c in _candidates(me + move, 4, tired: true)) {
      final body = _props.containsKey(c.key) ? null : creatures.partsOf(c.key);
      if (body == null || body.isEmpty) {
        spheres.add((c.center, c.radius));
        continue;
      }
      // Todo el cuerpo que se ve: cabeza, columna, patas y cola. La esfera
      // gorda del centro no: dejaba 0,5 u de aire (`golpes_reales.md` §3).
      for (final (_, at, r) in body) {
        spheres.add((at, r * BodyContact.visibleScale));
      }
    }
    if (spheres.isNotEmpty) {
      // De los pies a los ojos: tampoco te pasa por encima de la cámara.
      move.add(BodyContact.pushAll(
        me + move,
        BodyContact.playerRadius + BodyContact.cameraMargin,
        spheres,
        up,
        fallback: -_lookDir(),
        down: BodyContact.below,
        rise: BodyContact.above,
      ));
      // En 3.ª persona la cámara va detrás: si entra en un cuerpo, el
      // viajero se aparta lo mismo (la cámara lo sigue) (§18.15).
      if (game.firstPersonAmount < 0.5) {
        final cam = game.cameraPosition;
        final camUp = cam.normalized();
        final out = BodyContact.pushAll(
          cam + move,
          BodyContact.cameraMargin,
          spheres,
          camUp,
          fallback: _lookDir(),
        );
        if (out.length2 > 1e-12) move.add(out);
      }
    }
    if (move.length2 > 1e-12) game.carry(move);
  }

  /// Escribe dónde está cada uno (los cuerpos los mueve su controlador).
  void _syncPositions(_Fight f) {
    final b = f.fight;
    for (final x in b.fighters.values) {
      vm.Vector3? p;
      if (x.wild) {
        final k = f.wildKeys[x.id];
        p = k == null ? null : creatures.centerOf(k);
      } else if (x.owner == _me) {
        p = x.c.species == 0
            ? game.localState.bird.body.position
            : creatures.centerOf(CreatureLink.companionKey);
      } else {
        p = x.c.species == 0
            ? _remotePos(x.owner)
            : creatures.centerOf('r:${x.owner}');
      }
      if (p != null) x.pos.setFrom(p);
    }
    for (final p in b.players.values) {
      final pos = p.id == _me ? _myPos : _remotePos(p.id);
      if (pos != null) p.pos.setFrom(pos);
    }
  }

  vm.Vector3? _remotePos(String id) =>
      coop.session?.players[int.tryParse(id)]?.view.rider.position;

  /// V en la pelea (§7.1): la criatura de afuera cambió.
  void _swapCheck() {
    final f = _mine;
    if (f == null) return;
    final cur = f.fight.creatureOf(_me);
    final out = creatures.companionOut;
    final outSeed = (out != null && creatures.hasFighter) ? out.genome.seed : null;
    final bird = game.localState.mounted;
    final curSeed = cur?.c.seed;
    final want = outSeed ?? (bird ? game.birdSeed : null);
    if (want == curSeed) return;
    final p = f.fight.players[_me]!;
    if (p.swapLock > 0) return; // la nueva entra al terminar la espera
    if (cur != null) _hp[cur.c.seed] = cur.c.hp;
    final next = _myFighter();
    if (next != null) _prepare(next.c, f.zone);
    final mounted = _riding && next != null;
    if (f.host) {
      f.fight.swapCreature(_me, next, mounted: mounted);
    } else {
      coop.session?.sendGame(
        CombatNet.swap(f.zone.id, next?.toJson(), mounted: mounted),
      );
    }
  }

  // ── El arma (§4) ─────────────────────────────────────────────────────

  /// El tajo en curso (§18.8): se resuelve por contacto mientras dura la
  /// fase activa.
  MeleeStrike? _cut;
  PlayerHit? _cutHit;
  final Set<String> _cutTouched = {};
  vm.Vector3? _cutHand, _cutTip;

  /// La hoja visible del paso anterior (para la estela, §18.16).
  vm.Vector3? _edgeGrip, _edgeTip;

  void _swing(MeleeStrike s) {
    final w = melee.weapon;
    _cut = s;
    _cutHit = PlayerHit(
      base: w.damage * equipment.meleeFactor,
      mult: s.damageMult,
      poise: w.poise * s.poiseMult,
      heavy: s.heavy,
      charge: s.charge,
      burn: w.burns,
      twoHand: w.kind == WeaponKind.twoHand,
    );
    // Golpe en caída (§17.10.5): bajando rápido, hacia abajo ×1,5.
    _cutPlunge = air.plunging(_downSpeed());
    if (_cutPlunge) {
      _cutHit = _cutHit!.scaled(AerialCombo.plungeMult, 1.3);
    }
    _cutTouched.clear();
    final (h, t) = _bladeWorld(WeaponPose.of(melee));
    _cutHand = h;
    _cutTip = t;
    final (g, p) = _realBlade(WeaponPose.of(melee));
    _realGrip = g;
    _realTip = p;
    _edgeGrip = _edgeTip = null;
    // El silbido siempre; el choque se suma si toca (§18.8).
    final sw = ImpactLayers.swish(s.kind, melee.weapon.kind);
    GameSounds.combat(SfxKind.swish, gain: sw.gain, pitch: sw.pitch);
    _sweepBlade();
  }

  // ── La hoja de verdad y el paso corto (`golpes_reales.md` §3) ───────

  /// La hoja de verdad del paso anterior (mundo).
  vm.Vector3? _realGrip, _realTip;
  MeleePhase _phaseWas = MeleePhase.idle;
  double _stepLeft = 0, _stepSpeed = 0;
  vm.Vector3 _stepDir = vm.Vector3.zero();

  /// Hasta cuándo la hoja está clavada (§3.3).
  double _stuckUntil = 0;

  /// Solo medidas: cada golpe mío y cada uno que recibo.
  static List<String>? hitLog;
  static void Function()? onHit;

  /// Lo último que tocó la hoja (para las medidas): cuánto le faltaba o
  /// sobraba hasta el cuerpo (u) y cuánto anduvo el paso corto.
  ({double gap, double step})? debugContact;
  double _stepped = 0;

  /// El puño y la punta que se ven con la pose [p], en el mundo.
  (vm.Vector3, vm.Vector3) _realBlade(WeaponPose p) {
    final (h, t) =
        HandView.bladeInEye(p, RealBlade.length(melee.weapon.id));
    final eye = _eye, fwd = _lookDir();
    final up = eye.normalized();
    up
      ..sub(fwd * up.dot(fwd))
      ..normalize();
    final right = up.cross(fwd);
    vm.Vector3 world(vm.Vector3 v) =>
        eye + right * v.x + up * v.y + fwd * v.z;
    return (world(h), world(t));
  }

  /// Al levantar el arma mira qué hay delante y avanza lo que falta; lo
  /// vuelve a mirar hasta tocar, porque la criatura se mueve.
  void _tickStep(double dt) {
    final phase = melee.phase;
    final swinging =
        phase == MeleePhase.windup ||
        phase == MeleePhase.active && _cutTouched.isEmpty;
    if (phase == MeleePhase.windup && _phaseWas != MeleePhase.windup) {
      _stepped = 0;
      _stepLook = 0;
    }
    _phaseWas = phase;
    if (!swinging || _riding || melee.weapon.isBow) {
      _stepLeft = 0;
      return;
    }
    if (_stepLook-- <= 0) {
      _stepLook = 3;
      _aimStep();
    }
  }

  /// Pasos fijos hasta volver a mirar.
  int _stepLook = 0;

  void _aimStep() {
    _stepLeft = 0;
    if (_airborne()) return;
    final w = melee.weapon;
    final most = SwingStep.most(w) - _stepped;
    if (most <= 0) return;
    final look = _lookDir(), up = _myPos.normalized();
    final flat = look - up * look.dot(up);
    if (flat.length2 < 1e-4) return;
    flat.normalize();
    // Lo que le queda por barrer a la hoja.
    final windup = melee.phase == MeleePhase.windup;
    final pose = Melee(w)
      ..swing = melee.swing
      ..charge = melee.charge
      ..phase = MeleePhase.active;
    final whole = pose.phaseDuration;
    final t0 = windup ? 0.0 : melee.t;
    final blade = [
      for (var i = 0; i <= 6; i++)
        _realBlade(WeaponPose.of(pose..t = t0 + (whole - t0) * i / 6)),
    ];
    double? need;
    for (final c in _candidates(_eye, w.reach + 1.5)) {
      final n = SwingStep.need(
        blade: blade,
        dir: flat,
        parts: _partsOf(c.key, c.center, c.radius),
        most: most,
      );
      if (n != null && (need == null || n < need)) need = n;
    }
    if (need == null || need < 0.02) return;
    // No se tira por un borde: el piso de llegada, cerca del de ahora.
    final here = game.flightWorld.surfaceRadius(up);
    final there = game.flightWorld.surfaceRadius(
      (_myPos + flat * need).normalized(),
    );
    if (here - there > 0.6) return;
    _stepDir = flat;
    _stepLeft = need;
    // Llega con el arma ya en camino: al primer tercio del tajo.
    final left = windup
        ? melee.phaseDuration - melee.t + whole / 3
        : (whole - melee.t) / 2;
    _stepSpeed = math.min(12, need / math.max(0.03, left));
  }

  /// La hoja de la vista con la pose [p], en direcciones del mundo desde
  /// el ojo.
  (vm.Vector3, vm.Vector3) _bladeWorld(WeaponPose p) {
    final (h, t) = HandView.bladeInView(p);
    final fwd = _lookDir();
    final up = _eye.normalized();
    up
      ..sub(fwd * up.dot(fwd))
      ..normalize();
    final right = up.cross(fwd);
    vm.Vector3 world(vm.Vector3 v) =>
        (right * v.x + up * v.y + fwd * v.z)..normalize();
    return (world(h), world(t));
  }

  /// Un paso del barrido: de la hoja anterior a la de ahora, contra cada
  /// blanco a la mano (§18.8). Termina al salir de la fase activa.
  void _sweepBlade() {
    final s = _cut;
    final hit = _cutHit;
    if (s == null || hit == null) return;
    final ending = melee.phase != MeleePhase.active;
    // Al terminar, la hoja llega al final del arco.
    final pose = ending
        ? WeaponPose.of(
            Melee(melee.weapon)
              ..swing = s.kind
              ..phase = MeleePhase.active
              ..t = 1e9,
          )
        : WeaponPose.of(melee);
    final (h1, t1) = _bladeWorld(pose);
    final eye = _eye;
    final reach = melee.weapon.reach + _saddleReach;
    // La estela del filo (§18.10): la mitad de afuera de la hoja, en 3
    // posiciones entre el paso anterior y este.
    final edgeColor = s.heavy ? vm.Vector3(1.6, 1.3, 0.9) : vm.Vector3(1.4, 1.45, 1.6);
    // En 1.ª persona, pegada a la hoja que se ve (§18.16): el segmento
    // del golpe llega al alcance del arma y su estela salía lejos, en el
    // cielo. En 3.ª, el segmento (el arco del cuerpo).
    final seen = game.firstPersonAmount > 0.5 ? camp.visibleBlade : null;
    if (seen != null) {
      final (g1, p1) = seen;
      final g0 = _edgeGrip ?? g1, p0 = _edgeTip ?? p1;
      for (var i = 1; i <= 3; i++) {
        final k = i / 3;
        final a = g0 + (g1 - g0) * k, b = p0 + (p1 - p0) * k;
        for (final f in const [0.55, 0.78, 1.0]) {
          view.edge(a + (b - a) * f, edgeColor,
              size: 0.009, near: FightZoneView.bladeNear);
        }
      }
      _edgeGrip = g1;
      _edgeTip = p1;
    } else {
      _edgeGrip = _edgeTip = null;
      for (var i = 1; i <= 3; i++) {
        final k = i / 3;
        final h = (_cutHand! + (h1 - _cutHand!) * k)..normalize();
        final t = (_cutTip! + (t1 - _cutTip!) * k)..normalize();
        final (a, b) = BladeSweep.segment(eye, h, t, reach);
        for (final f in const [0.55, 0.78, 1.0]) {
          view.edge(a + (b - a) * f, edgeColor);
        }
      }
    }
    final (g1, p1) = _realBlade(pose);
    for (final c in _candidates(eye, reach + 1.5)) {
      if (_cutTouched.contains(c.key)) continue;
      // Contra las esferas de su cuerpo: cabeza, torso, patas, cola
      // (§18.12). A pie pega la hoja que se ve (`golpes_reales.md` §3);
      // desde la silla, la alargada de antes: la criatura queda abajo y no
      // hay paso que dar.
      final parts = _partsOf(c.key, c.center, c.radius);
      final got = _riding
          ? HitParts.sweep(
              eye: eye,
              hand0: _cutHand!,
              tip0: _cutTip!,
              hand1: h1,
              tip1: t1,
              reach: reach,
              parts: parts,
            )
          : RealBlade.sweep(
              a0: _realGrip!,
              b0: _realTip!,
              a1: g1,
              b1: p1,
              parts: parts,
            );
      if (got == null) continue;
      if (!_riding) {
        var gap = double.infinity;
        for (final q in parts) {
          gap = math.min(gap, got.at.distanceTo(q.center) - q.radius);
        }
        debugContact = (gap: gap, step: _stepped);
        hitLog?.add('${melee.swing.name}: hoja a ${gap.toStringAsFixed(3)} u, '
            'paso ${_stepped.toStringAsFixed(2)} u, ${got.part.name}');
        _stepLeft = 0;
        onHit?.call();
      }
      _contact(
        s,
        hit.scaled(got.part.damage, got.part.poise),
        c.key,
        c.center,
        got.at,
        first: _cutTouched.isEmpty,
        part: got.part,
      );
      if (_cutPlunge) {
        _cutPlunge = false;
        _airReward('Golpe en caída');
      }
      _cutTouched.add(c.key);
    }
    _cutHand = h1;
    _cutTip = t1;
    _realGrip = g1;
    _realTip = p1;
    if (ending) _cut = null;
  }

  /// Las esferas del cuerpo de [key] (§18.12); sin cuerpo cargado (o el
  /// muñeco), una sola: [center] y [radius].
  List<PartSphere> _partsOf(String key, vm.Vector3 center, double radius) {
    final raw = _props.containsKey(key) ? null : creatures.partsOf(key);
    if (raw == null || raw.isEmpty) {
      return [(part: BodyPart.torso, center: center, radius: radius)];
    }
    return [
      for (final (j, c, r) in raw)
        (
          part: switch (j) {
            JointKind.head => BodyPart.head,
            JointKind.thigh || JointKind.shin || JointKind.cannon =>
              BodyPart.leg,
            JointKind.tail => BodyPart.tail,
            _ => BodyPart.torso,
          },
          center: c,
          radius: r,
        ),
    ];
  }

  /// Las marcas de luz donde entró la hoja (`golpes_reales.md` §3.5): van
  /// pegadas a la parte tocada y se apagan solas. Sin sangre.
  final List<({String key, int part, vm.Vector3 off, double until, double big})>
  _marks = [];
  static const markTime = 2.5;

  void _mark(String key, vm.Vector3 at, bool heavy) {
    final parts = creatures.partsOf(key);
    if (parts == null || parts.isEmpty) return;
    var best = 0;
    for (var i = 1; i < parts.length; i++) {
      final a = parts[i], b = parts[best];
      if (at.distanceTo(a.$2) - a.$3 < at.distanceTo(b.$2) - b.$3) best = i;
    }
    // En la piel, no adentro.
    final p = parts[best];
    final out = at - p.$2;
    if (out.length2 > 1e-8) out.normalize();
    if (_marks.length >= 8) _marks.removeAt(0);
    _marks.add((
      key: key,
      part: best,
      off: out * p.$3,
      until: _clock + markTime,
      big: heavy ? 1.5 : 1,
    ));
  }

  void _glowMarks() {
    if (_marks.isEmpty) return;
    _marks.removeWhere((m) => _clock > m.until);
    for (final m in _marks) {
      final parts = creatures.partsOf(m.key);
      if (parts == null || m.part >= parts.length) continue;
      final k = (m.until - _clock) / markTime;
      view.glow(
        parts[m.part].$2 + m.off,
        vm.Vector3(1.3, 1.05, 0.55) * k,
        0.035 * m.big,
      );
    }
  }

  /// El próximo número de daño mío sale grande: tocó la cabeza (§18.12).
  double _headPopUntil = -1;

  /// La hoja tocó a [key] en [at] (§4.6.1, §18.8), en [part] (§18.12).
  void _contact(
    MeleeStrike s,
    PlayerHit hit,
    String key,
    vm.Vector3 center,
    vm.Vector3 at, {
    required bool first,
    BodyPart part = BodyPart.torso,
  }) {
    final w = melee.weapon;
    final eye = _eye;
    final up = eye.normalized();
    if (part == BodyPart.head) _headPopUntil = _clock + 0.5;
    _myHit(key, hit);
    // El cuerpo reacciona: la cabeza atrás y el destello (§4.6.1).
    creatures.hitReaction(
      key,
      center - eye,
      HitFeedback.recoil(s.kind),
      warm: s.heavy,
      at: at,
    );
    final mat = _materialOf(key);
    _mark(key, at, s.heavy);
    view.burst(at, _sparkColor(mat, s.heavy),
        big: s.heavy || part == BodyPart.head,
        scale: FightZoneView.hitScale,
        life: FightZoneView.hitLife);
    // Retrocede alejándose de mí (§4.6), en 0,2 s.
    final away = center - eye;
    away.sub(up * away.dot(up));
    if (away.length2 > 1e-6) {
      _knock[key] = (
        dir: away.normalized(),
        speed: HitFeedback.knockback(s.kind) / 0.2,
        until: _clock + 0.2,
      );
    }
    if (!first) return;
    // El bastón o la varita que conecta devuelve maná (§17.8).
    if (w.isCaster) mana.onHit();
    // Parón, temblor y sonido según el material (§4.6).
    // La hoja se frena donde toca (`golpes_reales.md` §3.3) en vez de
    // congelar el mundo; montado, como antes.
    final stop = HitFeedback.hitStop(s.kind, charge: s.charge);
    if (_riding) {
      game.slowTime(stop, 0.05);
    } else {
      _stuckUntil = _clock + stop;
    }
    _bounce = 1;
    final (yaw, pitch) = HitFeedback.kick(s.kind);
    _kick(yaw, pitch);
    // En capas (§18.11): el choque del material y la capa grave del peso.
    final wk = melee.weapon.kind;
    final hm = ImpactLayers.material(s.kind, wk);
    GameSounds.combat(
      switch (mat) {
        HitMaterial.flesh => SfxKind.hitFlesh,
        HitMaterial.hard => SfxKind.hitHard,
        HitMaterial.wet => SfxKind.hitWet,
      },
      gain: hm.gain,
      pitch: hm.pitch,
    );
    final th = ImpactLayers.thump(s.kind, wk, charge: s.charge);
    GameSounds.combat(SfxKind.thump, gain: th.gain, pitch: th.pitch);
  }

  HitMaterial _materialOf(String key) {
    final g = creatures.genomeOf(key);
    return g == null
        ? HitMaterial.flesh
        : HitFeedback.materialOf(g.species.plan, g.species.elements);
  }

  static vm.Vector3 _sparkColor(HitMaterial m, bool heavy) => switch (m) {
    HitMaterial.flesh =>
      heavy ? vm.Vector3(2.0, 1.4, 0.9) : vm.Vector3(1.5, 1.2, 1.0),
    HitMaterial.hard =>
      heavy ? vm.Vector3(2.4, 2.0, 1.2) : vm.Vector3(1.9, 1.7, 1.2),
    HitMaterial.wet =>
      heavy ? vm.Vector3(1.0, 1.7, 2.4) : vm.Vector3(0.9, 1.4, 1.9),
  };

  /// Mi golpe a la salvaje [key] (criatura): en mi pelea cuenta; fuera,
  /// la abre (§2).
  void _myHit(String key, PlayerHit hit) {
    // El +25 % de un combo bien hecho (§17.10.6), al siguiente golpe.
    final bonus = air.takeBonus();
    if (bonus != 1) hit = hit.scaled(bonus, 1);
    if (_props.containsKey(key)) {
      _hitProp(key, hit);
      return;
    }
    final f = _mine;
    if (f == null) {
      _openByHit(key, hit: hit);
      return;
    }
    final id = _combatantIdOf(f, key);
    if (id == null) return;
    if (f.host) {
      f.fight.playerHit(_me, id, hit);
    } else {
      coop.session?.sendGame(CombatNet.damage(f.zone.id, id, hit));
    }
  }

  String? _combatantIdOf(_Fight f, String key) {
    for (final e in f.wildKeys.entries) {
      if (e.value == key) return e.key;
    }
    return null;
  }

  // ── El arco (§5) ─────────────────────────────────────────────────────

  void _shoot(double draw) {
    if (!camp.inventory.remove(CombatItems.flecha, 1)) return;
    final eye = game.cameraPosition;
    // Por donde mira la cámara, con su inclinación: hacia arriba sale
    // hacia arriba (§18.30; el rumbo de [_lookDir] es horizontal).
    final look = _aimDir();
    // Agotado, la flecha sale torcida (§4.1).
    if (melee.stamina.exhausted) {
      final up = eye.normalized();
      final side = up.cross(look)..normalize();
      final a = (_clock * 13.7) % 1 * 2 - 1, b = (_clock * 7.9) % 1 * 2 - 1;
      look
        ..addScaled(side, a * BowDraw.tiredSpread)
        ..addScaled(up, b * BowDraw.tiredSpread)
        ..normalize();
    }
    // Sale de la flecha que se ve en el arco (no del centro de la
    // cámara, donde tapaba la pantalla un cuadro) y va a lo que marca la
    // mira: el primer blanco o suelo del rayo de la vista (§18.17, §5.0).
    // A tope cae en la mira; floja, antes y por el mismo rumbo.
    final aimAt =
        ArrowFlight.aimPoint(eye: eye, look: look, reach: _aimReach(eye, look));
    var from = camp.visibleArrowTip;
    if (from == null) {
      from = eye + look * 0.3;
    } else if (game.firstPersonAmount > 0.5) {
      // La de la vista está achicada a < 0,6 u del ojo y la que vuela es
      // de tamaño real: por el mismo rayo, más lejos (mismo punto de la
      // pantalla).
      final ray = (from - eye)..normalize();
      from = eye + ray * (shotStart / math.max(0.3, ray.dot(look)));
    }
    // A tope compensa la caída y llega a la mira; floja cae antes (§5).
    final gravityScale = equipment.hawkEye ? 0.5 : 1.0;
    // El tier del arco en la mano (§5.0.2): cuánto sale y cuánto pega.
    final bow = BowTiers.of(_held) ?? BowTiers.rustic;
    final a = arrows.shoot(
      from,
      ArrowFlight.aimFor(from, aimAt, draw,
          gravityScale: gravityScale, bow: bow),
      draw,
      gravityScale: gravityScale,
      bow: bow,
    );
    // Cayendo, la flecha hereda tu caída (§17.10.2) y su acierto es un
    // tiro en el aire.
    if (air.falling) {
      a.velocity.add(game.localState.rider.velocity);
      _airShots.add(a.id);
    }
    final target = creatures.aimedWild(eye, look, 80);
    if (target != null) _arrowAim[a.id] = target;
    _sendArrow(a);
    if (ArrowPhoto.on) {
      final sr = game.flightWorld.surfaceRadius;
      double over(vm.Vector3 p) => p.length - sr(p.normalized());
      ArrowPhoto.note('suelta: tensión ${draw.toStringAsFixed(2)}, '
          '${a.velocity.length.toStringAsFixed(1)} u/s; mira a '
          '${eye.distanceTo(aimAt).toStringAsFixed(1)} u; ojo '
          '${over(eye).toStringAsFixed(2)}, pies ${over(_myPos).toStringAsFixed(2)}, '
          'salida ${over(from).toStringAsFixed(2)} u sobre el suelo; '
          'ojo→salida ${eye.distanceTo(from).toStringAsFixed(2)} u; '
          'mira ${(math.asin(look.dot(eye.normalized())) * 180 / math.pi).toStringAsFixed(1)}° '
          'sobre la horizontal; rayo sobre el suelo a 1/2/4/8 u: '
          '${[1.0, 2.0, 4.0, 8.0].map((k) => over(eye + look * k).toStringAsFixed(2)).join(' / ')}; '
          'blancos ${_targetsForArrows().length}');
    }
    GameSounds.combat(SfxKind.bowString, pitch: 0.85 + 0.3 * draw);
    _arrowTargets = _targetsForArrows();
  }

  /// A cuánto (u, por la mirada) nace la flecha en 1.ª persona.
  static const shotStart = 0.6;

  /// Hacia dónde mira la cámara de verdad (con la inclinación).
  vm.Vector3 _aimDir() {
    final m = game.cameraNode.globalTransform;
    final f = vm.Vector3(m[8], m[9], m[10]);
    return f.length2 < 1e-8 ? _lookDir() : (f..normalize());
  }

  // ── La flecha en el mundo (§18.30) ──────────────────────────────────

  /// El suelo para la flecha: el del terreno o, sobre el mar, el agua.
  double _arrowGround(vm.Vector3 dir) {
    final w = game.flightWorld;
    final g = w.surfaceRadius(dir);
    return w.isWater(dir) ? math.max(g, w.seaRadius) : g;
  }

  /// De qué es el suelo donde cae: agua, roca o tierra.
  ArrowSurface _arrowGroundKind(vm.Vector3 dir) {
    final w = game.flightWorld;
    if (w.isWater(dir) && w.seaRadius >= w.surfaceRadius(dir)) {
      return ArrowSurface.water;
    }
    // El muestreador pide la dirección unitaria, no el punto.
    final d = dir.normalized();
    return switch (w.sampler.sample(d.x, d.y, d.z).biome) {
      Biome.rock || Biome.cliffs => ArrowSurface.stone,
      _ => ArrowSurface.soil,
    };
  }

  /// Lo sólido del mundo en el tramo: piedras (se rompe), árboles y
  /// construcciones (se clava). Los titanes no: son criaturas.
  ArrowSolid? _arrowSolid(vm.Vector3 from, vm.Vector3 to) {
    final water = _arrowCellWater(from, to);
    final hit = game.flightWorld.obstacles.firstAlong(from, to, 0.01);
    final k = hit?.key;
    if (hit == null || (k is (String, Object) && k.$1 == 'coloso')) {
      return water;
    }
    if (water != null && water.t < hit.t) return water;
    return (
      t: hit.t,
      surface: hit.rock ? ArrowSurface.stone : ArrowSurface.wood,
    );
  }

  /// El agua de celdas en el tramo (§18.30): el primero de
  /// [ArrowWater.samples] puntos con agua, si el comienzo no la tenía.
  ArrowSolid? _arrowCellWater(vm.Vector3 from, vm.Vector3 to) {
    final wet = cellWaterAt;
    if (wet == null) return null;
    final t = ArrowWater.firstWet(from, to, wet);
    return t == null ? null : (t: t, surface: ArrowSurface.water);
  }

  List<ArrowFire> _arrowFires() =>
      fireSources?.call(_myPos, 120) ?? const <ArrowFire>[];

  /// Las puntas de las flechas encendidas en vuelo (para sus llamas).
  Iterable<vm.Vector3> get burningArrowTips sync* {
    for (final a in arrows.arrows) {
      if (a.burning && !a.stuck) yield a.position;
    }
  }

  /// Recoge las clavadas en madera al pasar a su lado (§18.30).
  void _pickArrows() {
    final up = _myPos.normalized();
    final got = arrows.pickedNear(_myPos + up * 0.25, pickReach);
    final n = got.length;
    if (n == 0) return;
    camp.markWorldDirty();
    coop.session?.sendGame({
      'k': 'f7recoge',
      'l': [
        for (final (o, i) in got) [_ownerOut(o), i],
      ],
    });
    camp.inventory.add(CombatItems.flecha, n);
    creatures.say(n == 1 ? '+1 flecha' : '+$n flechas');
  }

  /// A cuánto (u) del cuerpo se recoge una flecha clavada.
  static const pickReach = 0.9;

  // ── Flechas por el coop (§18.30) ──
  //
  // Quien dispara manda la flecha (`f7flecha`: posición, velocidad,
  // tensión, gravedad, encendida); los demás la simulan con la misma
  // física, que es determinista, y la ven volar. Cómo termina lo decide
  // quien la disparó (`f7flechafin`): clavada en madera (igual para
  // todos), en una criatura o se acabó. Recoger una la saca para todos
  // (`f7recoge`). Las tiradas en tierra son objetos sueltos del mundo
  // (`soltar`) y ya viajan.

  /// El dueño de una flecha para el mensaje ('' es la mía).
  String _ownerOut(String o) => o.isEmpty ? _me : o;

  /// El dueño de una flecha que llega (la mía vuelve a ser '').
  String _ownerIn(Object? o) => o == _me ? '' : '$o';

  void _sendArrow(Arrow a) {
    coop.session?.sendGame({
      'k': 'f7flecha',
      'a': {...a.toJson(), 'o': _me},
    });
  }

  void _sendArrowEnd(Arrow a) {
    if (a.lodged) camp.markWorldDirty();
    coop.session?.sendGame({
      'k': 'f7flechafin',
      'i': a.id,
      if (a.lodged) 'a': {...a.toJson(), 'o': _me},
      if (a.stuckTo != null) 'c': true,
    });
  }

  /// La flecha de otro tocó algo aquí: solo lo que se ve y se oye (el daño
  /// y lo que queda lo pone quien la disparó).
  void _remoteArrowHit(ArrowHit h) {
    if (h.key != null) {
      view.burst(h.at, _sparkColor(_materialOf(h.key!), false));
      return;
    }
    switch (h.surface) {
      case ArrowSurface.stone:
        view.burst(h.at, vm.Vector3(0.7, 0.68, 0.62));
      case ArrowSurface.water:
        view.burst(h.at, vm.Vector3(0.75, 0.88, 1));
      default:
    }
  }

  /// Una flecha de otro jugador [from] (`f7flecha`, `f7flechafin`,
  /// `f7recoge`).
  void _arrowMessage(int from, String k, Map<String, Object?> d) {
    final who = '$from';
    switch (k) {
      case 'f7flecha':
        final j = (d['a'] as Map?)?.cast<String, Object?>();
        if (j == null) return;
        arrows.adopt(Arrow.fromJson({...j, 'o': who}));
      case 'f7flechafin':
        final id = (d['i'] as num?)?.toInt();
        if (id == null) return;
        final j = (d['a'] as Map?)?.cast<String, Object?>();
        if (j != null) {
          arrows.adopt(Arrow.fromJson({...j, 'o': who}));
          camp.markWorldDirty();
        } else if (d['c'] != true ||
            (arrows.find(who, id)?.lodged ?? false)) {
          // Se acabó (o allá dio en una criatura y aquí en madera: no
          // queda clavada para recogerla dos veces).
          arrows.removeAll([(who, id)]);
        }
      case 'f7recoge':
        final l = (d['l'] as List?) ?? const [];
        if (arrows.removeAll([
              for (final e in l.cast<List>())
                (_ownerIn(e[0]), (e[1] as num).toInt()),
            ]) >
            0) {
          camp.markWorldDirty();
        }
    }
  }

  /// Las clavadas en madera para guardar (con su dueño de verdad).
  Object? _lodgedJson() => [
        for (final j in arrows.toJson()) {...j, 'o': _ownerOut(j['o'] as String)},
      ];

  void _loadLodged(Object? json) {
    final l = (json as List?) ?? const [];
    arrows.loadJson([
      for (final j in l.cast<Map>())
        {...j.cast<String, Object?>(), 'o': _ownerIn(j['o'])},
    ]);
  }

  /// Hasta dónde llega la mira (u): el primer blanco de flecha o el suelo
  /// que cruza el rayo de [eye] por [look]; si nada, [aimReachMax].
  double _aimReach(vm.Vector3 eye, vm.Vector3 look) =>
      _aimHit(eye, look).reach;

  /// Como [_aimReach], y si lo que toca es un blanco (no el suelo).
  ({double reach, bool target}) _aimHit(vm.Vector3 eye, vm.Vector3 look) {
    var best = aimReachMax;
    var target = false;
    for (final t in _targetsForArrows()) {
      final k = (t.center - eye).dot(look);
      if (k <= 0.5 || k - t.radius >= best) continue;
      final miss = (eye + look * k).distanceTo(t.center);
      if (miss > t.radius) continue;
      final near = k - math.sqrt(t.radius * t.radius - miss * miss);
      if (near < best) {
        best = near;
        target = true;
      }
    }
    final ground = game.flightWorld.surfaceRadius;
    bool under(double k) {
      final p = eye + look * k;
      return p.length <= ground(p.normalized());
    }

    for (var k = 1.0; k < best; k += 0.5) {
      if (!under(k)) continue;
      // Afinado: el paso de 0,5 u dejaba la mira hasta 0,5 u pasada.
      var lo = k - 0.5, hi = k;
      for (var i = 0; i < 8; i++) {
        final mid = (lo + hi) / 2;
        if (under(mid)) {
          hi = mid;
        } else {
          lo = mid;
        }
      }
      return (reach: math.max(hi, 0.5), target: false);
    }
    return (reach: math.max(best, 1.0), target: target);
  }

  static const aimReachMax = 60.0;

  List<ArrowTarget> _targetsForArrows() {
    final out = <ArrowTarget>[];
    for (final c in _candidates(_myPos, 70)) {
      out.add((key: c.key, center: c.center, radius: c.radius));
    }
    final extra = extraArrowTargets?.call(_myPos);
    if (extra != null) out.addAll(extra);
    return out;
  }

  void _arrowHit(ArrowHit h) {
    _arrowAim.remove(h.arrow.id);
    final key = h.key;
    if (_rangeFrom case final from? when h.arrow.owner.isEmpty) {
      final up = from.normalized();
      final to = h.at - from;
      final flat = (to - up * to.dot(up)).length;
      ArrowPhoto.note('cae a ${flat.toStringAsFixed(1)} u, '
          '${to.dot(up).toStringAsFixed(1)} u de desnivel '
          '(tensión ${h.arrow.draw.toStringAsFixed(2)}, ${key ?? h.surface?.name})');
    }
    if (key == null) {
      _airShots.remove(h.arrow.id);
      _arrowWorld(h);
      return;
    }
    // Acierto (§17.3): chispas y sonido del material y el hit-marker.
    final mat = _materialOf(key);
    view.burst(h.at, _sparkColor(mat, h.arrow.draw >= 0.95));
    GameSounds.combat(
      switch (mat) {
        HitMaterial.flesh => SfxKind.hitFlesh,
        HitMaterial.hard => SfxKind.hitHard,
        HitMaterial.wet => SfxKind.hitWet,
      },
      gain: 0.8,
      pitch: 1.15,
    );
    hitMarkFull = h.arrow.draw >= 0.95;
    hitMark.value++;
    if (onExtraArrowHit?.call(key, h.at) ?? false) {
      if (h.arrow.id.isEven) camp.inventory.add(CombatItems.flecha, 1);
      return;
    }
    // La parte más cercana a donde se clavó (§18.12).
    final part = HitParts.nearest(
      _partsOf(key, creatures.centerOf(key) ?? h.at, 0.5),
      h.at,
    );
    if (part == BodyPart.head) _headPopUntil = _clock + 0.5;
    final hit = PlayerHit(
      base: ArrowFlight.damageFor(h.arrow.draw) * h.arrow.power,
      poise: 1.5,
      charge: h.arrow.draw,
      arrow: true,
    ).scaled(part.damage, part.poise);
    _myHit(key, hit);
    if (_airShots.remove(h.arrow.id)) _airReward('Tiro en el aire');
    creatures.hitReaction(
      key,
      h.arrow.velocity,
      HitFeedback.recoilRanged(h.arrow.draw),
    );
    // 1 de cada 2 se recupera (§5.1).
    if (h.arrow.id.isEven) camp.inventory.add(CombatItems.flecha, 1);
  }

  /// La flecha cayó en el mundo (§18.30): según dónde, se clava, se
  /// rompe, queda tirada o se hunde. Encendida, prende lo que arde y se
  /// consume (`fuego.md` §1).
  void _arrowWorld(ArrowHit h) {
    final a = h.arrow;
    if (h.burning &&
        h.surface != ArrowSurface.water &&
        (igniteAt?.call(h.at) ?? false)) {
      a.done = true;
      view.burst(h.at, vm.Vector3(1, 0.55, 0.15));
      return;
    }
    a.burning = false;
    switch (h.surface) {
      case ArrowSurface.stone:
        // Astillas grises y el golpe duro.
        view.burst(h.at, vm.Vector3(0.7, 0.68, 0.62));
        GameSounds.combat(SfxKind.hitHard, gain: 0.6, pitch: 1.3);
      case ArrowSurface.water:
        view.burst(h.at, vm.Vector3(0.75, 0.88, 1));
        GameSounds.combat(SfxKind.hitWet, gain: 0.5, pitch: 1.2);
      case ArrowSurface.wood:
        GameSounds.combat(SfxKind.hitHard, gain: 0.5, pitch: 0.8);
      case ArrowSurface.soil || null:
        // Queda tirada: un objeto suelto del mundo (se recoge al pasar).
        camp.dropAt(CombatItems.flecha, 1, h.at);
    }
  }

  // ── La magia (§17.4–17.6) ────────────────────────────────────────────

  /// En `--prueba` se conocen los activos (§17.7: no cabían los
  /// pergaminos).
  bool get _knowsBarrier =>
      TestMode.on ||
      camp.inventory.count(Spells.byId(Spells.barrera)!.scroll) > 0;

  /// Los hechizos que conoces (tienes su pergamino), sin la Barrera.
  List<SpellDef> get knownSpells => [
    for (final s in Spells.all)
      if (s.kind != SpellKind.defense &&
          (SpellPhoto.on || Spells.activeIds.contains(s.id)) &&
          (TestMode.on || camp.inventory.count(s.scroll) > 0))
        s,
  ];

  /// El elegido (si ya no lo conoces, el primero que conozcas).
  SpellDef? get _chosen {
    final known = knownSpells;
    if (known.isEmpty) return null;
    return known.firstWhere((s) => s.id == spell, orElse: () => known.first);
  }

  /// R (+1) o Mayús+R (−1): el siguiente hechizo conocido (§17.5).
  /// Devuelve true si es del combate.
  bool cycleSpell(int dir) {
    if (_peaceful || !Weapons.of(_held).isCaster || _mountFights) return false;
    final known = knownSpells;
    if (known.isEmpty) {
      creatures.say('No conoces hechizos', detail: 'Los pergaminos se hacen en la mesa');
      return true;
    }
    final at = known.indexWhere((s) => s.id == _chosen?.id);
    final next = known[(at + dir) % known.length];
    spell = next.id;
    creatures.say(
      next.name,
      detail: '${next.mana.round()} de maná · R cambia',
    );
    GameSounds.combat(SfxKind.cloth, gain: 0.5, pitch: 1.4);
    _save();
    return true;
  }

  /// El color de [s] (chispas, luz de la mano, estela).
  /// El color de cada hechizo (§17.6.2): saturado y con el canal más
  /// fuerte ≤ 1,4 (pasar de ahí lava el color a blanco).
  static vm.Vector3 spellColor(SpellDef? s) => switch (s?.id) {
    Spells.fuego => vm.Vector3(1.4, 0.32, 0.04),
    Spells.hielo => vm.Vector3(0.4, 0.85, 1.35),
    Spells.rayo => vm.Vector3(0.95, 0.55, 1.4),
    Spells.tierra => vm.Vector3(0.7, 0.45, 0.2),
    Spells.agua => vm.Vector3(0.1, 0.42, 1.35),
    Spells.curar || Spells.sanar => vm.Vector3(0.3, 1.25, 0.4),
    Spells.aura || Spells.vigor => vm.Vector3(1.35, 0.9, 0.2),
    _ => vm.Vector3(0.55, 0.9, 1.35),
  };

  /// El núcleo caliente de cada uno: el centro del proyectil y del
  /// estallido (fuego amarillo dentro del rojo, rayo blanco en el violeta,
  /// tierra con polvo claro).
  static vm.Vector3 spellCore(SpellDef? s) => switch (s?.id) {
    Spells.fuego => vm.Vector3(1.4, 0.85, 0.2),
    Spells.hielo => vm.Vector3(0.9, 1.2, 1.4),
    Spells.rayo => vm.Vector3(1.3, 1.25, 1.4),
    Spells.tierra => vm.Vector3(0.75, 0.68, 0.58),
    Spells.agua => vm.Vector3(0.55, 0.9, 1.4),
    _ => spellColor(s),
  };

  /// El estallido de un hechizo en [at]: chispas de su color y un centro
  /// de su núcleo (la tierra levanta polvo).
  void _spellBurst(vm.Vector3 at, SpellDef? s, {bool big = false}) {
    view
      ..burst(at, spellColor(s), big: big)
      ..burst(at, spellCore(s));
    if (s?.id == Spells.tierra) view.burst(at, vm.Vector3(0.62, 0.58, 0.5), big: true);
    if (s != null) _spellImpact(at, s);
  }

  static SfxKind _spellSound(SpellDef s) => switch (s.id) {
    Spells.fuego => SfxKind.spellFire,
    Spells.hielo => SfxKind.spellIce,
    Spells.rayo => SfxKind.spellZap,
    Spells.tierra => SfxKind.spellEarth,
    Spells.agua => SfxKind.spellWater,
    _ when s.kind == SpellKind.movement => SfxKind.spellWind,
    _ => SfxKind.spellHeal,
  };

  /// Cada cuadro: el aura, la caída lenta y las chispas de la carga.
  void _tickSpells(double dt) {
    _tickSpellLights(dt);
    _gatherCharge(dt);
    if (auraLeft > 0) {
      auraLeft = math.max(0, auraLeft - dt);
      if (auraLeft <= 0 || aura <= 0) {
        auraLeft = 0;
        aura = 0;
      }
    }
    if (_slowFall > 0) {
      _slowFall = math.max(0, _slowFall - dt);
      final r = game.localState.rider;
      if (r.mode == MotionMode.falling && r.climb < -Spells.slowFallSpeed) {
        r.climb = -Spells.slowFallSpeed;
      }
      game.fallScale = 0;
      if (_every(0.15)) {
        view.trail(r.position, vm.Vector3(1.4, 1.7, 2.0), size: 0.06);
      }
    }
  }

  /// Daño que me llega: primero lo absorbe el Aura (§17.6).
  /// De dónde vino el último golpe (para la marca de dirección, §18.4).
  vm.Vector3? _hurtFrom;

  /// Cada golpe recibido: la viñeta roja del borde y su dirección (0 =
  /// de frente, + a la derecha, en radianes).
  final ValueNotifier<int> hurt = ValueNotifier(0);
  double hurtAngle = 0;

  void _hurt(double dmg, {vm.Vector3? from}) {
    from ??= _hurtFrom;
    _hurtFrom = null;
    if (from != null) {
      final cam = game.cameraNode.globalTransform;
      final up = vm.Vector3(cam[4], cam[5], cam[6]);
      final fwd = vm.Vector3(cam[8], cam[9], cam[10]);
      final right = up.cross(fwd);
      final to = from - _myPos;
      hurtAngle = math.atan2(to.dot(right), to.dot(fwd));
    } else {
      hurtAngle = double.nan;
    }
    hurt.value++;
    // Pausa corta, sacudida según el daño, la mano desacomodada y el
    // golpe sordo con resoplido (§4.6.1).
    final kick = HitFeedback.hurtKick(dmg);
    _kick(kick * 0.7 * (hurtAngle.isNaN ? 0 : -hurtAngle.sign), kick);
    game.slowTime(HitFeedback.hurtStop, 0.05);
    _knockHand = 1;
    GameSounds.combat(SfxKind.hurt, pitch: 0.95 + 0.1 * ((_clock * 7.3) % 1));
    // Te pegaron cargando: se pierde la carga (§17.8).
    if (spellHand.interrupt()) {
      view.fizzle(_myPos + _myPos.normalized() * 0.2);
      _logLine('Hechizo cortado');
    }
    if (aura > 0 && auraLeft > 0) {
      final a = math.min(aura, dmg);
      aura -= a;
      dmg -= a;
      view.burst(_myPos + _myPos.normalized() * 0.15, vm.Vector3(2.2, 1.8, 0.7));
    }
    if (dmg > 0) game.hurtPlayer(dmg);
  }

  /// El Soplo (`balsa_y_viento.md` §5): de dónde y hacia dónde. Lo
  /// engancha quien mueve las balsas y lo que flota.
  void Function(vm.Vector3 from, vm.Vector3 dir)? onBlow;

  /// Salió un hechizo (§17.6).
  void _cast(SpellCast c) {
    final s = c.spell;
    final eye = _eye;
    final look = _lookDir();
    final up = _myPos.normalized();
    final color = spellColor(s);
    // Nace a 1 u y abajo: el destello no tapa el centro de la vista y el
    // proyectil se ve salir y viajar (§17.6.2).
    final hand = eye + look * 1.0 + up * -0.14;
    var ok = true;
    switch (s.id) {
      case Spells.impulso:
        final r = game.localState.rider;
        r
          ..forward = _flatLook(up, r.forward)
          ..mode = MotionMode.falling
          ..climb = Spells.launchUp
          ..speed = Spells.launchAhead;
        view.burst(_myPos, color, big: true);
        _windLeft = windWakeTime;
        _windEvery = 0;
      case Spells.soplo:
        final to = _aimDir();
        onBlow?.call(eye, to);
        // Vetas de aire que corren por el cono.
        for (var i = 0; i < 14; i++) {
          final a = i * 2.4, r = 0.5 * math.sqrt((i + 1) / 14);
          final side = up.cross(to)..normalize();
          final off = side * (math.cos(a) * r) + up * (math.sin(a) * r);
          final d = (to + off * 0.6)..normalize();
          view.rise(hand + off * 0.3 + d * (i % 4) * 0.8, d, color,
              n: 1, spread: 0.05, speed: 10, life: 0.9, size: 0.045);
        }
      case Spells.pasoFugaz:
        ok = _blink(up);
      case Spells.caidaLenta:
        _slowFall = Spells.slowFallTime;
        view.burst(_myPos + up * 0.2, color);
      case Spells.curar:
        _healMe(Spells.healPlayers);
        _sendSpell(s, c.charge);
      case Spells.aura:
        aura = Spells.auraAbsorb;
        auraLeft = Spells.auraTime;
        view.burst(_myPos + up * 0.2, color, big: true);
        _sendSpell(s, c.charge);
      case Spells.sanar || Spells.vigor:
        ok = _supportCreature(s, c.charge);
      case Spells.fuego || Spells.hielo || Spells.agua:
        bolts.shoot(s, c.charge, hand, look,
            extraReach: melee.weapon.spellReach);
        _arrowTargets = _targetsForArrows();
      case Spells.rayo:
        // Instantáneo: a lo que miras, hasta 18 u.
        final key = _aimedProp(eye, look, Spells.boltRange) ??
            creatures.aimedWild(eye, look, Spells.boltRange);
        // Sin blanco, al suelo que marca la mira (§18.32), no al aire.
        final aim = _aimDir();
        final at =
            (key == null
                ? null
                : _propCenter(key) ?? creatures.centerOf(key)) ??
            eye + aim * math.min(Spells.boltRange, _aimReach(eye, aim));
        view.bolt(hand, at, color, time: 0.06);
        view.bolt(hand, at, spellCore(s), time: 0.05);
        if (key != null) {
          _spellHit(key, s, c.charge, at);
        } else {
          _spellImpact(at, s);
        }
      case Spells.tierra:
        // Cono de 60° y 5 u: empuja y quiebra.
        for (final t in _candidates(eye, Spells.quakeRange + 1)) {
          final to = t.center - eye;
          final d = to.length;
          if (d - t.radius > Spells.quakeRange) continue;
          if (d > 1e-6 && to.dot(look) / d < Spells.quakeCosHalf) continue;
          _spellHit(t.key, s, c.charge, t.center);
          final away = to..sub(up * to.dot(up));
          if (away.length2 > 1e-6) {
            _knock[t.key] = (
              dir: away.normalized(),
              speed: Spells.pushDistance / 0.25,
              until: _clock + 0.25,
            );
          }
        }
        _spellBurst(_myPos + _flatLook(up, look) * 1.5, s, big: true);
    }
    if (!ok) {
      // No tenía a quién: el maná vuelve.
      mana.value = math.min(Mana.max, mana.value + s.mana);
      return;
    }
    GameSounds.combat(_spellSound(s), pitch: 0.9 + 0.2 * c.charge);
    // El destello del disparo (§18.31): núcleo grande y breve, unas
    // chispas, la luz de la mano que se infla y un retroceso que crece
    // con la carga.
    final (side, lift) = SpellLook.kick(c.charge);
    _kick(side, lift);
    view
      ..flash(hand, spellCore(s), size: 0.22 + 0.14 * c.charge)
      ..burst(hand, color, scale: 0.45, life: 0.5, count: SpellLook.flashSparks)
      ..trail(hand, color, size: 0.05)
      // Un círculo del color que se abre delante de la mano, de frente a
      // la vista (§18.32): se lee «estoy lanzando».
      ..ring(
        hand + _aimDir() * 0.15,
        _aimDir(),
        color,
        radius: SpellLook.castRing * (1 + 0.6 * c.charge),
        time: SpellLook.castRingTime,
      );
    camp.castFlash();
    // Los que no viajan muestran su efecto donde caen (§18.31).
    switch (s.id) {
      case Spells.impulso || Spells.caidaLenta || Spells.pasoFugaz ||
            Spells.curar || Spells.aura:
        _spellImpact(_myPos, s);
      default:
    }
  }

  /// La estela propia del elemento (§18.31), una mota por cuadro y
  /// proyectil: brasas que suben, escarcha, gotas.
  void _boltTrail(vm.Vector3 at, SpellDef s) {
    final look = SpellLook.of(s.id);
    if (look == null) return;
    final up = at.normalized();
    switch (look.shape) {
      case SpellShape.fire:
        view.rise(at, up, vm.Vector3(1.4, 0.55, 0.08),
            n: 1, spread: 0.08, speed: 0.7, life: 0.5, size: 0.035);
      case SpellShape.ice:
        view.rise(at, up, vm.Vector3(0.85, 1.15, 1.4),
            n: 1, spread: 0.05, speed: 0, life: 0.45, size: 0.03);
      case SpellShape.water:
        view.rise(at, up, spellCore(s),
            n: 1, spread: 0.15, speed: 0.3, fall: 5, life: 0.5, size: 0.035);
      default:
    }
  }

  /// La carga en 3.ª persona (§18.31): motas del color que caen hacia la
  /// luz de la mano del cuerpo, más seguido cuanto más cargada.
  double _gatherDue = 0;

  void _gatherCharge(double dt) {
    if (!spellHand.charging || game.firstPersonAmount > 0.5) {
      _gatherDue = 0;
      return;
    }
    final orb = camp.campView?.bodyOrb;
    if (orb == null || orb.parent == null) return;
    _gatherDue += dt * SpellLook.chargeRate(spellHand.charge);
    if (_gatherDue < 1) return;
    final n = _gatherDue.floor();
    _gatherDue -= n;
    final at = orb.globalTransform.getTranslation();
    view.gather(at, spellColor(_chosen), n: n);
  }

  /// La estela del impulso (§18.32): mientras sale disparado, cada
  /// 0,09 s un anillo de aire claro alrededor del cuerpo, de frente a
  /// donde va. La onda del suelo quedaba atrás y no se veía.
  void _windWake(double dt) {
    if (_windLeft <= 0) return;
    _windLeft -= dt;
    _windEvery -= dt;
    if (_windEvery > 0) return;
    _windEvery = 0.09;
    final up = _myPos.normalized();
    view.ring(_myPos + up * 0.45, _flatLook(up, _lookDir()),
        vm.Vector3(1.9, 2.1, 2.3),
        radius: 0.55, time: 0.4);
  }

  double _windLeft = 0, _windEvery = 0;

  /// Cuánto dura la estela del impulso (s).
  static const windWakeTime = 0.45;

  /// El impacto de [s] en [at] (§18.31, §18.32): el anillo, la cúpula
  /// del color, la forma de su elemento y una luz breve.
  void _spellImpact(vm.Vector3 at, SpellDef s) {
    SpellPhoto.impact();
    final look = SpellLook.of(s.id);
    if (look == null) return;
    final up = at.normalized();
    final color = spellColor(s), core = spellCore(s);
    view
      ..ring(at, up, color, radius: look.ring, time: look.ringTime)
      ..flash(at + up * 0.1, core, size: 0.18 + 0.12 * look.dome);
    // La cúpula, solo lejos de uno: curar y guardar caen sobre ti y la
    // cúpula tapaba toda la vista.
    if (look.shape != SpellShape.heal && look.shape != SpellShape.ward) {
      view.dome(at, up, color, radius: look.dome, time: look.domeTime);
    }
    final n = look.motes;
    switch (look.shape) {
      case SpellShape.fire:
        // Brasas que saltan y suben, alargadas.
        view.streaks(
          at,
          up,
          vm.Vector3(1.6, 0.7, 0.15),
          n: n,
          speed: 3,
          lift: 0.9,
          fall: -0.6,
          life: 0.8,
          size: 0.03,
          stretch: 3.5,
        );
      case SpellShape.ice:
        // Astillas que brotan del suelo y un polvo de escarcha.
        view
          ..spikes(
            at,
            up,
            vm.Vector3(1.1, 1.5, 1.9),
            n: look.extra,
            length: 0.8,
            life: 1.1,
            size: 0.065,
          )
          ..streaks(
            at,
            up,
            vm.Vector3(1.5, 1.75, 2.0),
            n: n,
            speed: 2.4,
            lift: 0.5,
            fall: 3,
            life: 0.7,
            size: 0.035,
            stretch: 2.5,
          );
      case SpellShape.water:
        // Una columna que salpica y cae en gotas, clara y brillante.
        view.streaks(
          at,
          up,
          vm.Vector3(0.95, 1.5, 2.1),
          n: n,
          speed: 3.8,
          lift: 2.2,
          fall: 8,
          life: 0.9,
          size: 0.05,
          stretch: 2.5,
        );
      case SpellShape.zap:
        // Cae del cielo sobre el blanco y chisporrotea.
        view
          ..lightning(
            at + up * 5 + _jitterOn(up, 0.8),
            at,
            vm.Vector3(1.6, 1.7, 2.0),
          )
          ..flash(at + up * 0.15, vm.Vector3(1.8, 1.8, 2.0), size: 0.25)
          ..streaks(
            at,
            up,
            core,
            n: n,
            speed: 3.5,
            lift: 0.3,
            life: 0.3,
            size: 0.02,
            stretch: 4,
          );
      case SpellShape.earth:
        view.rise(at, up, vm.Vector3(0.62, 0.58, 0.5),
            n: n, spread: 1.0, speed: 0.9, fall: 1.5, life: 1.0, size: 0.08);
      case SpellShape.heal || SpellShape.ward:
        view.rise(at, up, color,
            n: n, spread: 0.3, speed: 1.3, life: 1.2, size: 0.04);
      case SpellShape.wind:
        // Una onda de aire clara: dos anillos blancos que se abren (uno
        // achatado, alzado), otro de pie alrededor del cuerpo hacia donde
        // empuja y rachas que suben girando.
        view
          ..ring(
            at + up * 0.9,
            _aimDir(),
            vm.Vector3(1.6, 1.75, 1.9),
            radius: look.ring * 0.5,
            time: look.ringTime,
          )
          ..ring(
            at,
            up,
            vm.Vector3(2.0, 2.2, 2.4),
            radius: look.ring * 0.6,
            time: look.ringTime * 0.7,
          )
          ..ring(
            at + up * 0.25,
            up,
            vm.Vector3(1.7, 1.9, 2.1),
            radius: look.ring * 1.2,
            time: look.ringTime * 1.1,
          )
          ..streaks(
            at,
            up,
            vm.Vector3(1.8, 2.0, 2.2),
            n: n,
            speed: 2.8,
            lift: 1.4,
            life: 0.6,
            size: 0.035,
            stretch: 4,
          );
    }
    if (look.light > 0) {
      if (_spellLights.length >= 2) _spellLights.removeAt(0);
      _spellLights.add(_SpellLight(at.clone(), color, look.light, look.lightTime));
    }
  }

  /// Un desvío al azar de hasta [r] u en el plano de [up].
  vm.Vector3 _jitterOn(vm.Vector3 up, double r) {
    final (t, b) = _basis(up);
    final a = (_clock * 7.31) % 1 * 2 * math.pi;
    return (t * math.cos(a) + b * math.sin(a)) * r;
  }

  /// Las luces breves de los impactos (≤ 2, §18.31).
  final List<_SpellLight> _spellLights = [];

  void _tickSpellLights(double dt) {
    for (final l in _spellLights) {
      l.age += dt;
    }
    _spellLights.removeWhere((l) => l.age >= l.life);
  }

  void _spellLightsFor(LocalLightPicker lights) {
    for (final l in _spellLights) {
      final k = 1 - l.age / l.life;
      final m = math.max(1e-3, math.max(l.color.x, math.max(l.color.y, l.color.z)));
      lights.ask(l)
        ..position.setFrom(l.at + l.at.normalized() * 0.3)
        ..range = l.range
        ..color.setValues(l.color.x / m, l.color.y / m, l.color.z / m)
        ..intensity = 10 * k;
    }
  }

  /// La pieza de práctica en la mira a menos de [range] (la más cerca).
  String? _aimedProp(vm.Vector3 eye, vm.Vector3 look, double range) {
    String? best;
    var bestAlong = range;
    for (final e in _props.entries) {
      final to = e.value.center - eye;
      final along = to.dot(look);
      if (along < 0 || along > bestAlong) continue;
      if ((to - look * along).length <= e.value.radius + 0.1) {
        best = e.key;
        bestAlong = along;
      }
    }
    return best;
  }

  vm.Vector3 _flatLook(vm.Vector3 up, vm.Vector3 fallback) {
    final look = _lookDir();
    final flat = look - up * look.dot(up);
    if (flat.length2 < 1e-6) return fallback.normalized();
    return flat..normalize();
  }

  /// Paso fugaz: hasta 6 u adelante, sin atravesar lomas ni cosas.
  bool _blink(vm.Vector3 up) {
    final r = game.localState.rider;
    final flat = _flatLook(up, r.forward);
    final from = r.position.clone();
    vm.Vector3? best;
    for (var d = 0.5; d <= Spells.blinkDistance + 1e-9; d += 0.5) {
      final p = from + flat * d;
      final dir = p.normalized();
      final g = game.flightWorld.surfaceRadius(dir);
      if (g > p.length + 0.6) break; // una loma o una pared
      if (game.flightWorld.obstaclePush(p, 0.2) != null) break;
      best = r.isGrounded || p.length < g + 0.05 ? dir * (g + 0.02) : p;
    }
    if (best == null) {
      creatures.say('No hay lugar', detail: 'Algo te tapa');
      return false;
    }
    view.burst(from + up * 0.15, vm.Vector3(1.5, 1.8, 2.2));
    r.position = best;
    view.burst(best + up * 0.15, vm.Vector3(1.5, 1.8, 2.2), big: true);
    return true;
  }

  void _healMe(double amount) {
    final h = game.health;
    if (h.isDead) return;
    h.value = math.min(h.tuning.max, h.value + amount);
    view.burst(_myPos + _myPos.normalized() * 0.2, vm.Vector3(0.8, 2.1, 0.9), big: true);
  }

  void _sendSpell(SpellDef s, double charge, {int? zoneId}) {
    final p = _myPos;
    coop.session?.sendGame(
      CombatNet.spell(s.id, [p.x, p.y, p.z], charge, zoneId: zoneId),
    );
  }

  /// Sanar o Vigor a tu criatura (a < 20 u). Devuelve si había a quién.
  bool _supportCreature(SpellDef s, double charge) {
    final f = _mine;
    final heal = s.id == Spells.sanar;
    if (f != null) {
      final c = f.fight.creatureOf(_me);
      if (c == null || c.tired) {
        creatures.say('Tu criatura no está', detail: 'V la saca');
        return false;
      }
      final at = creatures.centerOf(CreatureLink.companionKey) ?? c.pos;
      if (at.distanceTo(_myPos) > Spells.creatureRange) {
        creatures.say('Está muy lejos', detail: 'Llega a 20 u');
        return false;
      }
      if (f.host) {
        heal
            ? f.fight.healCreature(_me, Spells.healCreature)
            : f.fight.invigorate(_me);
      } else {
        _sendSpell(s, charge, zoneId: f.zone.id);
      }
      view.burst(at, spellColor(s), big: true);
      _spellImpact(at, s);
      return true;
    }
    // Fuera de pelea: Sanar repone su aguante guardado; Vigor no sirve.
    final c = creatures.companionOut;
    final at = creatures.centerOf(CreatureLink.companionKey);
    if (c == null || at == null || at.distanceTo(_myPos) > Spells.creatureRange) {
      creatures.say('Tu criatura no está cerca', detail: 'V la saca');
      return false;
    }
    if (!heal) {
      creatures.say('Vigor es para pelear', detail: 'Úsalo en una zona de pelea');
      return false;
    }
    final hp = _hp[c.genome.seed];
    if (hp == null) {
      creatures.say('Ya está entera');
      return false;
    }
    final max = _combatantOf(c).maxHp.toDouble();
    final now = math.min(max, hp + max * Spells.healCreature);
    if (now >= max) {
      _hp.remove(c.genome.seed);
    } else {
      _hp[c.genome.seed] = now;
    }
    _save();
    view.burst(at, spellColor(s), big: true);
    _spellImpact(at, s);
    return true;
  }

  /// El hechizo de apoyo de otro jugador [who] (`CombatNet.spell`).
  void _remoteSpell(String who, Map<String, Object?> d, _Fight? f) {
    final s = Spells.byId(d['s'] as String?);
    final p = (d['p'] as List?)?.cast<num>();
    if (s == null || p == null || p.length < 3) return;
    final at = vm.Vector3(p[0].toDouble(), p[1].toDouble(), p[2].toDouble());
    final near = at.distanceTo(_myPos) <= Spells.healRadius;
    switch (s.id) {
      case Spells.curar when near:
        _healMe(Spells.healPlayers);
        GameSounds.combat(SfxKind.spellHeal, gain: 0.7);
      case Spells.aura when near:
        aura = Spells.auraAbsorb;
        auraLeft = Spells.auraTime;
        view.burst(_myPos, spellColor(s));
      case Spells.sanar when f != null && f.host:
        f.fight.healCreature(who, Spells.healCreature);
      case Spells.vigor when f != null && f.host:
        f.fight.invigorate(who);
    }
  }

  /// Un proyectil llegó (a una criatura o al suelo).
  void _boltHit(BoltHit h) {
    final s = h.bolt.spell;
    final key = h.key;
    if (key == null) {
      _spellBurst(h.at, s);
      GameSounds.combat(_spellSound(s), gain: 0.5, pitch: 1.2);
      if (s.id == Spells.fuego) igniteAt?.call(h.at);
      return;
    }
    if (onExtraArrowHit?.call(key, h.at) ?? false) return;
    _spellHit(key, s, h.bolt.charge, h.at);
  }

  /// Un hechizo de daño tocó a la criatura [key].
  void _spellHit(String key, SpellDef s, double charge, vm.Vector3 at) {
    final hit = PlayerHit(
      base: Spells.damageOf(s, charge, power: melee.weapon.spellPower),
      poise: s.id == Spells.tierra ? 3 : 1,
      charge: charge,
      spell: s.id,
    );
    _myHit(key, hit);
    creatures.hitReaction(key, at - _eye, HitFeedback.recoilRanged(charge));
    _spellBurst(at, s, big: charge >= 0.99);
    GameSounds.combat(_spellSound(s), gain: 0.9, pitch: 1.1);
    hitMarkFull = charge >= 0.99;
    hitMark.value++;
  }

  // ── Montado (§9) ─────────────────────────────────────────────────────

  void _mountPress(MountMove move) {
    if (creatures.wildRide.on) return; // solo te agarras
    final me = _mountPos;
    final look = _lookDir();
    final keys = <String>[];
    switch (move) {
      case MountMove.basic:
        // Desde la montura y no desde la cámara: lo pegado al costado
        // recibe y, si no hay nadie al frente, apunta solo (§9.2).
        final cs = _candidates(me, _basicReach);
        for (final i in MountAim.pick(
            me, look, [for (final c in cs) (c.center, c.radius)], _basicReach,
            mountRadius: _mountHalf)) {
          keys.add(cs[i].key);
        }
      case MountMove.second:
        // La de área toca alrededor; la de golpe, la que miras.
        final f = _mine;
        final m = f?.fight.creatureOf(_me);
        final t = m == null
            ? null
            : MountMoves.techniqueFor(MountMove.second, m.c.loadout);
        if (t != null && MountMoves.isArea(t)) {
          for (final c in _candidates(me, MountMoves.areaRadius)) {
            keys.add(c.key);
          }
        } else {
          final k = creatures.aimedWild(game.cameraPosition, look, MountMoves.secondRange);
          final cs = _candidates(me, MountMoves.secondRange);
          if (k != null && cs.any((c) => c.key == k)) {
            keys.add(k);
          } else if (f != null) {
            final a = _aimedFighter(f);
            final ak = a == null ? null : f.wildKeys[a];
            if (ak != null) keys.add(ak);
          }
        }
      case MountMove.charged:
        final cs = _candidates(me, MountMoves.chargeDistance);
        for (final i in MountAim.pick(me, look,
            [for (final c in cs) (c.center, c.radius)], MountMoves.chargeDistance,
            mountRadius: _mountHalf, cone: math.pi / 6)) {
          keys.add(cs[i].key);
        }
    }
    final f = _mine;
    final inReach = _candidates(
            me,
            switch (move) {
              MountMove.basic => _basicReach,
              MountMove.second => MountMoves.secondRange,
              MountMove.charged => MountMoves.chargeDistance,
            })
        .length;
    if (f == null) {
      _mountClickLog(move, inReach, keys.length,
          keys.isEmpty ? 'sin pelea y nadie en la mira' : 'abre la pelea');
      if (keys.isEmpty) return;
      _openByHit(keys.first, move: move, targets: keys);
      return;
    }
    // En pelea y sin nadie al alcance: que se sepa por qué no pega (§9.2).
    if (keys.isEmpty && move == MountMove.basic) {
      // Solo si de verdad no hay nadie al alcance: dice quién está más
      // cerca y a cuánto de tu montura.
      String? who;
      var gap = double.infinity;
      for (final c in _candidates(me, 60)) {
        final g = c.center.distanceTo(me) - c.radius - _mountHalf;
        if (g < gap) {
          gap = g;
          final id = _combatantIdOf(f, c.key);
          who = id == null ? null : f.fight.fighters[id]?.c.name;
        }
      }
      // Sin «acércate» (`ui.md` §12): la distancia ya lo dice.
      _say('Fuera de alcance',
          detail: who == null
              ? 'Tu criatura pega a '
                  '${(_basicReach - _mountHalf).toStringAsFixed(1)} u'
              : '$who está a ${gap.toStringAsFixed(1)} u');
    }
    final ids = [for (final k in keys) ?_combatantIdOf(f, k)];
    final used = f.host
        ? f.fight.mountMove(_me, move, ids)
        : _send(CombatNet.mountMove(f.zone.id, move, ids));
    if (TestMode.on) {
      final m = f.fight.creatureOf(_me);
      _mountClickLog(
        move,
        inReach,
        keys.length,
        used
            ? 'usado (${ids.length} en la pelea)'
            : m == null
                ? 'no salió: no traes montura en la pelea'
                : !m.ridden
                    ? 'no salió: la montura no cuenta como montada'
                    : m.tired
                        ? 'no salió: la montura está cansada'
                        : 'no salió: recargando',
      );
    }
    if (!used) {
      if (move == MountMove.charged) {
        creatures.say('Todavía cargando');
      }
      return;
    }
    final m = f.fight.creatureOf(_me);
    // Se ve y se siente quién pega (§9.1): la montura se lanza, baja la
    // cabeza o pisa, y la cámara acusa el golpe.
    final tech = m == null ? null : MountMoves.techniqueFor(move, m.c.loadout);
    final strike = MountControls.strikeFor(move, tech?.kind);
    creatures.mountStrike(strike);
    final (yaw, pitch) = MountControls.kickFor(strike);
    _kick(yaw, pitch);
    final el = m?.c.elements.firstOrNull ?? CreatureElement.wind;
    for (final k in keys) {
      final p = creatures.centerOf(k);
      if (p != null) {
        view.bolt(me + me.normalized() * 0.5, p, FightZoneView.elementColor(el));
      }
    }
  }

  // ── Las peleas después de los pasos ─────────────────────────────────

  void _afterSteps(_Fight f) {
    final b = f.fight;
    if (f.host) {
      // Jugadores que se fueron de la sala: salen de la pelea.
      final s = coop.session;
      if (s != null) {
        for (final p in b.players.keys.toList()) {
          if (p != _me && !s.players.containsKey(int.tryParse(p))) b.leave(p);
        }
      }
    }
    if (b.events.isNotEmpty) {
      // Se sacan antes de jugarlos: jugar uno puede sumar otros (el parry
      // tambalea a la salvaje). Antes se agregaban a la lista que se
      // recorría, la vuelta se cortaba sin limpiarla y el mismo golpe se
      // jugaba otra vez al cuadro siguiente (§18.15).
      final evs = List.of(b.events);
      b.events.clear();
      if (f.host) f.unsent.addAll(evs);
      for (final e in evs) {
        _play(f, e);
      }
    }
    // Anfitrión: el estado a 10 Hz mientras dura.
    if (f.host && coop.session != null && _clock - f.sentAt >= 0.1) {
      f.sentAt = _clock;
      coop.session?.sendGame(CombatNet.battle(b, List.of(f.unsent)));
      f.unsent.clear();
    }
    _drawMarks(f);
    _driveBodies(f);
    if (b.result != null && f.host) _finish(f, b.result!);
  }

  /// Cuánto antes del impacto sale el proyectil de la técnica (s).
  static const boltLead = 0.35;

  void _drawMarks(_Fight f) {
    if (f.marks.isEmpty) return;
    f.marks.removeWhere((id, m) {
      final (at, radius, from, dur) = m;
      final k = ((_clock - from) / dur).clamp(0.0, 1.0);
      final w = f.fight.fighters[id];
      if (w == null || w.state != BrainState.windup || k >= 1) {
        f.bolted.remove(id);
        return true;
      }
      view.mark(at, radius, k);
      // El proyectil se ve venir: sale de la cabeza y llega con el daño.
      final left = dur - (_clock - from);
      if (left <= boltLead && f.bolted.add(id)) {
        final key = f.wildKeys[id];
        final head = key == null ? null : creatures.headOf(key);
        if (head != null) {
          view.bolt(
            head,
            at + at.normalized() * 0.3,
            FightZoneView.elementColor(w.c.elements.first),
            time: math.max(0.1, left),
          );
        }
      }
      return false;
    });
  }

  bool _onMe(Fighter w) =>
      w.target == 'j:$_me' ||
      (w.target != null && w.target == _mine?.fight.creatureOf(_me)?.id);

  /// Cuándo se cansó cada cuerpo, cuáles ya golpearon el suelo y cuándo
  /// resopla la próxima vez la gastada (§18.13).
  final Map<String, double> _downAt = {}, _breathAt = {};
  final Set<String> _downThud = {};

  /// La cansada cae en tres tiempos y la gastada se nota (§18.13).
  void _wearDown(Fighter x, String key, CombatDrive d) {
    if (x.tired) {
      final t = _clock - (_downAt[key] ??= _clock);
      final stage = Surrender.stageAt(t);
      d
        ..gesture = switch (stage) {
          SurrenderStage.reel => BodyGesture.stand,
          SurrenderStage.sink => BodyGesture.sit,
          SurrenderStage.down => BodyGesture.sleep,
        }
        ..speed = stage == SurrenderStage.reel ? 1.5 : 1;
      if (stage == SurrenderStage.down && _downThud.add(key)) {
        // Golpea el suelo: polvo y el grave, más hondo cuanto más grande.
        final c = creatures.centerOf(key) ?? x.pos;
        view.soft(c - c.normalized() * (x.radius * 0.6), vm.Vector3(0.72, 0.64, 0.5));
        if (c.distanceTo(_myPos) < 25) {
          GameSounds.combat(
            SfxKind.thump,
            gain: 0.5 + 0.3 * x.size,
            pitch: 1.15 - 0.25 * x.size,
          );
        }
      }
      return;
    }
    _downAt.remove(key);
    _downThud.remove(key);
    final worn = Surrender.worn(x.c.hp / math.max(1, x.c.maxHp));
    if (worn <= 0) {
      _breathAt.remove(key);
      return;
    }
    // Gastada: más lenta, la cabeza baja y resopla.
    d.speed *= Surrender.speedScale(worn);
    final look = d.look;
    if (look != null) {
      d.look = look - look.normalized() * (Surrender.headDrop(worn) * 1.5);
    }
    final next = _breathAt[key] ??= _clock + Surrender.breathEvery(worn);
    if (_clock < next) return;
    _breathAt[key] = _clock + Surrender.breathEvery(worn);
    final head = creatures.headOf(key);
    if (head == null) return;
    view.soft(head, vm.Vector3(0.85, 0.88, 0.95));
    if (head.distanceTo(_myPos) < 8) {
      GameSounds.combat(SfxKind.pant, gain: 0.35, pitch: 1.3 - 0.4 * x.size);
    }
  }

  void _driveBodies(_Fight f) {
    final b = f.fight;
    void drive(Fighter x, String key) {
      final d = _drives[key] ??= CombatDrive(goal: vm.Vector3.zero());
      final goal = x.goal.length2 > 1 ? x.goal : x.pos;
      d.goal.setFrom(goal);
      // Retroceso de mi golpe (§4.6): unos cuadros hacia atrás.
      final k = x.wild ? _knock[key] : null;
      if (k != null && _clock < k.until) {
        d.goal
          ..setFrom(x.pos)
          ..addScaled(k.dir, 2);
      }
      _keepInside(f.zone, d.goal);
      // Nunca encima del jugador (§18.2) salvo al lanzarse a golpear,
      // que llega hasta tocar (§18.8).
      // Con el largo de su cuerpo real: una salvaje larga frena antes,
      // y su salto no cae encima.
      if (x.wild) {
        final extra = _longer(key, x);
        _keepOff(
          d.goal,
          x.lunging && !x.rhythm
              ? _reachToMe(key, x) + BodyContact.playerRadius + 0.05
              : (x.lunging ? x.touchGap : x.minGap) + extra,
          from: x.pos,
        );
      }
      d.dash = x.lunging;
      d
        ..look = x.look.length2 > 1 ? x.look : null
        // Encara a su blanco aunque rodee o retroceda (§4.6.1).
        ..face = x.tired || x.look.length2 <= 1 ? null : x.look.clone()
        ..gesture = x.tired
            ? BodyGesture.sleep
            : (x.crouch ? BodyGesture.sit : BodyGesture.stand)
        ..speed = x.tired ? 1 : math.max(0.5, x.speed);
      _wearDown(x, key, d);
      if (k != null && _clock < k.until) d.speed = k.speed;
      if (x.wild && x.state == BrainState.windup) _tell(f, x, key, d);
      creatures.drive(key, d);
    }

    if (f.host) {
      for (final w in b.wild) {
        final k = f.wildKeys[w.id];
        if (k != null && creatures.present(k)) drive(w, k);
      }
    }
    final mine = b.creatureOf(_me);
    if (mine != null && mine.c.species != 0 && !mine.ridden && !creatures.riding) {
      drive(mine, CreatureLink.companionKey);
    }
  }

  /// Saca [goal] a [gap] de mí (en el plano del suelo).
  /// Cuánto pasa el cuerpo real de la salvaje [key] de su radio nominal
  /// (u, ≥ 0): la cabeza de una larga está más lejos del centro.
  double _longer(String key, Fighter x) {
    final c = creatures.centerOf(key);
    final parts = creatures.partsOf(key);
    if (c == null || parts == null) return 0;
    final e = BodyContact.extent(
      c,
      [for (final (_, at, r) in parts) (at, r)],
      c.normalized(),
    );
    return math.max(0.0, e - x.radius);
  }

  /// Cuánto sale su cuerpo real hacia mí desde su centro (u): al lanzarse
  /// frena cuando la parte que se ve me toca (`golpes_reales.md` §3.6).
  double _reachToMe(String key, Fighter x) {
    final c = creatures.centerOf(key);
    final parts = creatures.partsOf(key);
    if (c == null || parts == null) return x.radius;
    final up = _myPos.normalized();
    final to = _myPos - c;
    to.sub(up * to.dot(up));
    if (to.length2 < 1e-6) return x.radius;
    to.normalize();
    var far = 0.0;
    for (final (_, at, r) in parts) {
      far = math.max(far, (at - c).dot(to) + r);
    }
    return far;
  }

  /// Hasta dónde llega una garra o un hocico fuera de sus esferas (u).
  static const clawReach = 0.4;

  /// Lo que hay entre mi cuerpo y lo más cercano de [key] que se ve (u).
  double _gapToMe(String key, vm.Vector3 center, double radius) {
    var gap = double.infinity;
    // Contra mi cuerpo parado, de los pies a los ojos.
    final feet = _myPos, up = feet.normalized();
    for (final q in _partsOf(key, center, radius)) {
      final k = (q.center - feet).dot(up).clamp(
        -BodyContact.below,
        BodyContact.above,
      );
      final d = q.center.distanceTo(feet + up * k.toDouble());
      gap = math.min(gap, d - q.radius);
    }
    return gap - BodyContact.playerRadius;
  }

  /// Corre [goal] para que quede a ≥ [gap] de mí sobre el suelo. Con
  /// [from] (donde está la salvaje), tampoco deja que el camino de ahí
  /// a la meta me cruce: el salto o el tirón frena de su lado y no pasa
  /// por encima (§18.15).
  void _keepOff(vm.Vector3 goal, double gap, {vm.Vector3? from}) {
    final me = _myPos;
    final up = me.normalized();
    vm.Vector3 flat(vm.Vector3 v) => v - up * v.dot(up);
    if (from != null) {
      final a = flat(from - me), b = flat(goal - me);
      final ab = b - a;
      final len2 = ab.length2;
      if (len2 > 1e-8) {
        final t = (-a.dot(ab) / len2).clamp(0.0, 1.0);
        final near = a + ab * t;
        if (near.length < gap && t > 0 && t < 1 && a.length > 1e-4) {
          // Me cruzaría: la meta, a [gap] de mí, del lado de donde viene.
          final h = goal.dot(up) - me.dot(up);
          goal
            ..setFrom(me)
            ..addScaled(a.normalized(), gap)
            ..addScaled(up, h);
          return;
        }
      }
    }
    final away = flat(goal - me);
    final d = away.length;
    if (d >= gap) return;
    final dir = d > 1e-4 ? away / d : _flatLook(up, game.localState.rider.forward);
    goal
      ..setFrom(me)
      ..addScaled(dir, gap)
      ..addScaled(up, goal.dot(up) - me.dot(up));
  }

  /// La preparación se lee en el cuerpo (§18.2): la pose y un brillo en
  /// la cabeza que crece hasta el golpe.
  void _tell(_Fight f, Fighter w, String key, CombatDrive d) {
    final dur = f.fight.windupOf(w);
    final p = (w.timer / math.max(0.05, dur)).clamp(0.0, 1.0);
    final head = creatures.headOf(key);
    final up = w.pos.normalized();
    final vm.Vector3 color;
    if (w.technique) {
      color = FightZoneView.elementColor(w.c.elements.first);
    } else {
      final m = w.move;
      color = _moveColor(m.kind);
      switch (m.tell) {
        case WildTell.rearBack:
          // Echa la cabeza atrás: mira alto.
          if (head != null) d.look = head + up * (1.5 + 2 * p);
          d.gesture = BodyGesture.stand;
        case WildTell.crouch || WildTell.coil:
          d.gesture = BodyGesture.sit;
        case WildTell.lowerHead:
          d.gesture = BodyGesture.eat;
          // Raspa el suelo: polvo a los pies.
          if (_every(0.18)) {
            view.burst(w.pos + up * 0.1, vm.Vector3(0.55, 0.42, 0.3));
          }
      }
    }
    // El brillo en la cabeza: crece y pulsa a 6 Hz (§18.6).
    if (head != null && _every(0.05)) {
      final pulse = 0.85 + 0.15 * math.sin(_clock * 2 * math.pi * 6);
      // Chico (§18.8): antes llegaba a 0,26 u y se amontonaba en nubes.
      view.trail(head, color * (0.6 + 0.5 * p), size: (0.05 + 0.08 * p) * pulse);
    }
    // Embestida y salto: destellos en el suelo hacia donde va a caer.
    if (!w.technique && w.move.dash > 0 && _every(0.05)) {
      final to = w.aim - w.pos;
      to.sub(up * to.dot(up));
      final len = math.min(to.length, w.move.dash);
      if (len > 0.3) {
        to.normalize();
        final n = 1 + (4 * p).floor();
        for (var i = 1; i <= n; i++) {
          final at = w.pos + to * (len * i / 5) + up * 0.05;
          view.trail(at, color * 0.7, size: 0.05);
        }
      }
    }
  }

  /// Una vez cada [period] s, igual a 30 que a 144 FPS: si en este cuadro
  /// el reloj cruzó un múltiplo.
  bool _every(double period) =>
      (_clock / period).floor() != (_lastClock / period).floor();

  static vm.Vector3 _moveColor(WildMoveKind k) => switch (k) {
    // Ámbar: el blanco casi puro se leía como nubes blancas (§18.8).
    WildMoveKind.bite => vm.Vector3(1.4, 0.8, 0.15),
    WildMoveKind.sweep => vm.Vector3(1.4, 0.55, 0.1),
    WildMoveKind.lunge => vm.Vector3(1.4, 0.15, 0.1),
    WildMoveKind.leap => vm.Vector3(0.9, 0.3, 1.4),
  };

  /// Las salvajes no salen (§3): a 1 u de la pared vuelven hacia dentro.
  void _keepInside(FightZone z, vm.Vector3 goal) {
    if (z.shape == ZoneShape.air) return;
    final d = z.flatDistance(goal);
    final max = z.radius - 1;
    if (d <= max) return;
    final up = z.up;
    final off = goal - z.center;
    final flat = off - up * off.dot(up);
    if (flat.length2 < 1e-6) return;
    goal.setFrom(z.center + flat.normalized() * max + up * off.dot(up));
  }

  /// Efectos, registro y los golpes que me caen (§8, §11).
  void _play(_Fight f, FightEvent e) {
    final b = f.fight;
    String name(String id) => b.fighters[id]?.c.name ?? '?';
    switch (e.kind) {
      case FightEventKind.windup:
        final w = b.fighters[e.actor];
        // Solo la técnica marca el suelo; los ataques propios se leen en
        // el cuerpo (§18.2).
        if (w != null && w.wild && e.at != null && e.text.isNotEmpty) {
          f.marks[w.id] = (
            e.at!.clone(),
            ActionFight.markRadius,
            _clock,
            math.max(0.2, e.value),
          );
        }
      case FightEventKind.impact:
        f.marks.remove(e.actor);
        if (e.target == 'j:$_me') _impactOnMe(f, e);
        final w = b.fighters[e.actor];
        if (w != null && e.at != null && e.text.isNotEmpty) {
          // La técnica: chica y suave (§18.6), no un estallido en la cara.
          view.soft(e.at!, FightZoneView.elementColor(w.c.elements.first));
        } else if (w != null && w.wild) {
          // El golpe: destello en la cabeza (§18.2).
          final k = f.wildKeys[w.id];
          final head = k == null ? null : creatures.headOf(k);
          if (head != null) view.burst(head, _moveColor(w.lastMove.kind));
        }
      case FightEventKind.interrupt:
        f.marks.remove(e.actor);
      case FightEventKind.hit:
        if (TestMode.on) {
          final mine = b.players[_me]?.creature;
          if (mine != null && (e.actor == mine || e.target == mine)) {
            final to = b.fighters[e.target];
            _mountLogWrite(MountLog.hit(
              t: _clock,
              from: name(e.actor),
              to: name(e.target),
              damage: e.value,
              hpAfter: to?.c.hp ?? 0,
              maxHp: (to?.c.maxHp ?? 0).toDouble(),
            ));
          }
        }
        if (e.actor == 'j:$_me' && e.value > 0) {
          _dealt[e.target] = (e.value.round(), _clock);
          _pop(e.value.round(), strong: _clock < _headPopUntil);
          _headPopUntil = -1;
        }
        // Montado, los golpes de tu montura también se notan (§9.2): el
        // número, el destello grande y el retroceso en la salvaje.
        final mount = b.players[_me]?.creature;
        if (mount != null &&
            e.actor == mount &&
            e.value > 0 &&
            (b.fighters[mount]?.ridden ?? false)) {
          _dealt[e.target] = (e.value.round(), _clock);
          _pop(e.value.round(), strong: true);
          final key = f.wildKeys[e.target];
          final at = key == null ? null : creatures.centerOf(key);
          if (key != null && at != null) {
            creatures.hitReaction(
                key, at - _mountPos, HitFeedback.recoil(SwingKind.heavy));
            view.burst(at, vm.Vector3(2.4, 2.0, 1.4), big: true);
          }
          GameSounds.combat(SfxKind.thump, gain: 0.7, pitch: 1.1);
        }
        // Las chispas de mis golpes ya salieron al darlos.
        if (e.actor != 'j:$_me' && e.at != null) {
          final from = b.fighters[e.actor];
          view.burst(
            e.at! + e.at!.normalized() * 0.3,
            from == null
                ? vm.Vector3(1.4, 1.2, 1.0)
                : FightZoneView.elementColor(from.c.elements.first),
          );
        }
      case FightEventKind.reaction:
        if (e.at != null) view.burst(e.at!, vm.Vector3(2.2, 1.8, 1.4), big: true);
        _logLine('¡${e.text}!');
      case FightEventKind.broken:
        if (e.at != null) view.burst(e.at!, vm.Vector3(2.4, 1.1, 0.4), big: true);
        _logLine('¡${name(e.target)} quebrada!');
      case FightEventKind.tired:
        final tw = b.fighters[e.target];
        if (tw != null && tw.wild) {
          // El golpe que la cansa se siente (§18.13): el tiempo se
          // frena, la cabeza destella y suena hondo.
          _logLine('${name(e.target)} se rinde');
          final k = f.wildKeys[tw.id];
          final head = k == null ? null : creatures.headOf(k);
          final near = head != null && head.distanceTo(_myPos) < 30;
          if (near) {
            game.slowTime(Surrender.finalSlow, Surrender.finalSlowScale);
            view.burst(head, vm.Vector3(2.2, 1.9, 1.3), big: true);
            GameSounds.combat(SfxKind.thump, gain: 1.2, pitch: 0.7);
            _kick(0.0, 0.03);
          }
        } else {
          _logLine('${name(e.target)} está cansada');
        }
      case FightEventKind.ability:
        final t = Techniques.byId(e.text);
        if (e.at != null && t != null) {
          view.soft(e.at!, FightZoneView.elementColor(t.element));
        }
        _logLine(
          '${name(e.actor)}: ${t?.name ?? 'habilidad'}${e.value == 1 ? ' · ¡Combo!' : ''}',
        );
        if (e.value == 1 && b.fighters[e.actor]?.owner == _me) {
        }
      case FightEventKind.parry:
        if (e.actor != _me && e.at != null) {
          view.burst(e.at!, vm.Vector3(2.4, 2.0, 0.8), big: true);
        }
      case FightEventKind.dismount:
        if (e.actor == _me) {
          if (creatures.riding) creatures.tryMount(); // baja
          _say('Tu criatura está cansada', detail: 'Sigues a pie');
        }
      case FightEventKind.staggered:
      case FightEventKind.joined:
      case FightEventKind.left:
      case FightEventKind.end:
        break;
    }
  }

  /// El golpe de una salvaje cae sobre mí: mi PC decide (§4.4, §11).
  /// Cuándo me resolví el último golpe de cada salvaje (por su id): cada
  /// golpe se resuelve una sola vez (§18.15).
  final Map<String, double> _impactAt = {};

  void _impactOnMe(_Fight f, FightEvent e) {
    final w = f.fight.fighters[e.actor];
    if (w == null || e.at == null) return;
    final last = _impactAt[w.id];
    if (last != null && _clock - last < 0.3) return;
    _impactAt[w.id] = _clock;
    final k = f.wildKeys[w.id];
    final wpos = (k == null ? null : creatures.centerOf(k)) ?? w.pos;
    final technique = e.text.isNotEmpty;
    final weight = e.value == 0 ? 1.0 : e.value;
    if (_riding) {
      final mp = _mountPos;
      final r = _myRadius();
      final hit =
          !_mountDodging &&
          (technique
              ? mp.distanceTo(e.at!) <= ActionFight.markRadius + r
              : mp.distanceTo(wpos) <= w.contactReach + r);
      if (!hit) return;
      if (f.host) {
        f.fight.mountHit(_me, w.id, weight);
      } else {
        coop.session?.sendGame(CombatNet.mountHit(f.zone.id, w.id, weight));
      }
      view.burst(mp, vm.Vector3(1.6, 0.6, 0.5));
      return;
    }
    final me = _myPos;
    final st0 = melee.stamina.value;
    // La guardia antes de resolver (al contacto, en tiempo de juego).
    final guard0 = melee.guardFor, armed0 = melee.parryArmed;
    void logR(RhythmResult r, [double dmg = 0]) {
      if (w.rhythm) _rhythmLog(w, r, dmg, st0, guard: guard0, armed: armed0);
    }
    if (game.dodging) {
      _logLine('Esquivado');
      logR(RhythmResult.dodged);
      return;
    }
    // Una que vuela te alcanza a cualquier altura (§18.19).
    final flying = k != null && creatures.airborneOf(k);
    if (!flying && _myAltitude() > WildStrike.heightFor(w.size)) {
      logR(RhythmResult.missed);
      return;
    }
    // Contra el ataque que soltó (§18.2) y por contacto (§18.8): su
    // cuerpo real en este cuadro tiene que llegar hasta mí.
    final m = w.lastMove;
    var hit = technique
        ? _flat(me, e.at!) <= ActionFight.markRadius
        : me.distanceTo(wpos) <=
              (w.rhythm ? ActionFight.rhythmReach : w.contactReach) +
                  _myRadius() +
                  (k == null ? 0 : _longer(k, w));
    if (hit && !technique && m.arcDeg < 360) {
      final fwd = w.aim - wpos;
      final to = me - wpos;
      if (fwd.length2 > 1e-6 && to.length2 > 1e-6) {
        final c = fwd.normalized().dot(to.normalized());
        hit = c >= math.cos(m.arcDeg / 2 * math.pi / 180);
      }
    }
    // Pega la parte que se ve: si no llegó a mi cuerpo, falló.
    if (k != null && !technique && !w.rhythm) {
      final gap = _gapToMe(k, wpos, w.radius);
      final near = hit;
      hit = hit && gap <= clawReach;
      hitLog?.add('me ataca: a ${gap.toStringAsFixed(2)} u de mi cuerpo, '
          'antes $near, ahora $hit');
    }
    if (!hit) {
      logR(RhythmResult.missed);
      return;
    }
    _hurtFrom = wpos;
    final toW = (wpos - me)..normalize();
    final look = _lookDir();
    // La Barrera para todo lo frontal; gasta maná, no estamina (§17.4).
    if (spellHand.barrier &&
        _frontal(look, toW)) {
      _blockKick = 1;
      view.burst(me + look * 0.7 + me.normalized() * 0.3, vm.Vector3(0.9, 1.6, 2.4));
      GameSounds.combat(SfxKind.clang, gain: 0.8, pitch: 1.5);
      _kick(0.01, 0.012);
      logR(RhythmResult.blocked);
      if (f.host) {
        f.fight.guardOutcome(_me, w.id, GuardResult.blocked);
      } else {
        coop.session?.sendGame(CombatNet.guard(f.zone.id, w.id, GuardResult.blocked));
      }
      return;
    }
    final r = melee.receive(
      frontal: _frontal(look, toW),
      weight: weight,
      relief: equipment.postureRelief,
    );
    final dmg =
        ActionFight.playerDamage(w.c.level, weight) *
        (1 - equipment.damageReduction);
    final through = melee.damageThrough(r, dmg);
    if (through > 0) _hurt(through, from: wpos);
    logR(
      switch (r) {
        GuardResult.parried => RhythmResult.parried,
        GuardResult.blocked => RhythmResult.blocked,
        GuardResult.guardBroken || GuardResult.hit => RhythmResult.hit,
      },
      through,
    );
    // El golpe me empuja hacia atrás según su peso (§18.10); bloqueado,
    // menos; con parry, nada.
    if (r != GuardResult.parried) {
      final k = r == GuardResult.hit || r == GuardResult.guardBroken ? 0.22 : 0.1;
      _shoveMe(me - wpos, k * weight);
    }
    _guardEffects(r, me + look * 0.6 + me.normalized() * 0.3, attacker: k);
    final low = ImpactLayers.received(r, weight);
    if (low != null) {
      GameSounds.combat(SfxKind.thump, gain: low.gain, pitch: low.pitch);
    }
    if (f.host) {
      f.fight.guardOutcome(_me, w.id, r);
    } else {
      coop.session?.sendGame(CombatNet.guard(f.zone.id, w.id, r));
    }
  }

  void _guardEffects(GuardResult r, vm.Vector3 at, {String? attacker}) {
    switch (r) {
      case GuardResult.parried:
        if (melee.weapon.kind == WeaponKind.shield) _shove = 1;
        // La salvaje se tambalea a la vista: el retroceso del fuerte.
        if (attacker != null) {
          final c = creatures.centerOf(attacker);
          if (c != null) {
            creatures.hitReaction(
              attacker,
              c - _myPos,
              HitFeedback.recoil(SwingKind.heavy),
              warm: true,
            );
          }
        }
        // Destello, cámara lenta, campanada (§4.4).
        view.burst(at, vm.Vector3(2.6, 2.3, 1.2), big: true);
        view.burst(at, vm.Vector3(2.4, 2.0, 0.8), big: true);
        final (secs, scale) = HitFeedback.parrySlow;
        game.slowTime(secs, scale);
        flash.value++;
        GameSounds.combat(SfxKind.parry);
        _kick(0.03, 0.02);
      case GuardResult.blocked:
        // Chispazo y metal (§4.4); con escudo, madera (§17.2).
        _blockKick = 1;
        final shield = melee.weapon.kind == WeaponKind.shield;
        view.burst(at, shield ? vm.Vector3(1.6, 1.2, 0.7) : vm.Vector3(2.2, 1.8, 1.0));
        GameSounds.combat(SfxKind.clang, pitch: shield ? 0.55 : 1);
        _kick(0.012, 0.015);
        game.slowTime(HitFeedback.blockStop, 0.05);
      case GuardResult.guardBroken:
        _blockKick = 1;
        view.burst(at, vm.Vector3(1.8, 0.7, 0.4), big: true);
        GameSounds.combat(SfxKind.clang, gain: 1.3, pitch: 0.8);
        _kick(-0.03, 0.04);
      case GuardResult.hit:
        _kick(-0.03, 0.04);
    }
  }

  /// El radio del suelo bajo [p].
  double _groundUnder(vm.Vector3 p) =>
      game.flightWorld.surfaceRadius(p.normalized());

  static double _flat(vm.Vector3 a, vm.Vector3 b) {
    final up = a.normalized();
    final d = b - a;
    return (d - up * d.dot(up)).length;
  }

  // ── Nocturnas (§10) ─────────────────────────────────────────────────

  double _nightAcc = 0;

  void _tickNight(double dt) {
    if (_peaceful) return;
    _nightAcc += dt;
    if (_nightAcc < 0.5) return;
    _nightAcc = 0;
    final night = _nightness(game.hour.value);
    if (night <= 0.75 || _mine != null) return;
    final me = _myPos;
    if (_litBy(camp.creatureLights, me)) return;
    for (final h in creatures.nightHunters(me, 30)) {
      _startStrike(h.key, hunting: true);
    }
  }

  static double _nightness(double hour) {
    if (hour >= 7 && hour <= 18) return 0;
    if (hour >= 20 || hour <= 5) return 1;
    if (hour < 7) return (7 - hour) / 2;
    return (hour - 18) / 2;
  }

  /// Fuera de pelea, las criaturas recuperan 1 de aguante por segundo.
  void _recover(double dt) {
    if (_hp.isEmpty || _mine != null) return;
    _hp.updateAll((_, v) => v + dt);
    final before = _hp.length;
    _hp.removeWhere((_, v) => v > 200);
    if (_hp.length != before) _save();
  }

  /// Brote (§6.2): la vida empieza a volver tras 2 s (no 5).
  void _brote(double dt) {
    final delay = equipment.regenDelay;
    final h = game.health;
    if (delay == null || h.isDead || h.isFull) return;
    if (h.sinceHurt >= delay && h.sinceHurt < h.tuning.regenDelay) {
      h.value = math.min(h.tuning.max, h.value + h.tuning.regenRate * dt);
    }
  }

  // ── Sala (§11) ───────────────────────────────────────────────────────

  void _net(double dt) {
    final s = coop.session;
    if (s == null || s.players.isEmpty) return;
    _netAcc += dt;
    if (_netAcc < 0.2) return;
    _netAcc = 0;
    // Mi compañera, a 5 Hz.
    s.sendGame(CombatNet.companion(creatures.companionSnapshot()));
    if (!s.isHost) return;
    // Las salvajes, a 5 Hz (y las lejanas a 1 Hz).
    _farAcc += 0.2;
    final far = _farAcc >= 1;
    if (far) _farAcc = 0;
    final me = _myPos;
    final players = [me, for (final p in s.players.values) p.view.rider.position];
    final list = creatures.exportWilds(me, players, far: far);
    if (list.isNotEmpty) s.sendGame(CombatNet.wilds([me.x, me.y, me.z], list));
  }

  // Lo puesto sobre el viajero y en el coop (§18.34).
  (String?, String?)? _gearSent;
  double _gearAcc = 0;

  /// Lo puesto se ve sobre mi viajero y viaja a los demás: al cambiar y,
  /// por si alguien entró después, cada [gearResend] s.
  void _gear(double dt) {
    final now = (equipment.armor, equipment.trinket);
    game.traveler.setGear(GearLook.of(now.$1, now.$2));
    final s = coop.session;
    if (s == null || s.players.isEmpty) {
      _gearSent = null;
      return;
    }
    _gearAcc += dt;
    if (_gearSent == now && _gearAcc < gearResend) return;
    _gearSent = now;
    _gearAcc = 0;
    s.sendGame(GearLook.message(now.$1, now.$2));
  }

  static const gearResend = 4.0;

  // La carga de hechizo en el coop (§18.33).
  final ChargeSender _chargeSender = ChargeSender();
  final RemoteCharges remoteCharges = RemoteCharges();
  final Map<int, double> _remoteGather = {}, _remoteOrb = {};

  /// Manda mi carga y muestra la de los demás: motas que se juntan en su
  /// mano y la luz que late, como la tuya en 3.ª persona.
  void _netCharge(double dt) {
    final s = coop.session;
    if (s == null || s.players.isEmpty) return;
    final m = _chargeSender.tick(
      dt,
      spellHand.charging ? _chosen?.id : null,
      spellHand.charge,
    );
    if (m != null) s.sendGame(m);
    final seen = <int>{};
    for (final c in remoteCharges.active(_clock)) {
      final p = s.players[c.from];
      final spell = Spells.byId(c.spell);
      if (p == null || spell == null) continue;
      seen.add(c.from);
      final r = p.view.rider;
      final up = r.position.normalized();
      final hand =
          r.position +
          up * TravelerBody.chestAboveCenter +
          _flatLook(up, r.forward) * 0.16;
      final color = spellColor(spell);
      var due =
          (_remoteGather[c.from] ?? 0) + dt * SpellLook.chargeRate(c.charge);
      if (due >= 1) {
        final n = due.floor();
        due -= n;
        view.gather(hand, color, n: n);
      }
      _remoteGather[c.from] = due;
      var orb = (_remoteOrb[c.from] ?? 0) - dt;
      if (orb <= 0) {
        orb = 0.1;
        view.flash(hand, spellCore(spell), size: 0.07 + 0.09 * c.charge);
      }
      _remoteOrb[c.from] = orb;
    }
    _remoteGather.removeWhere((k, _) => !seen.contains(k));
    _remoteOrb.removeWhere((k, _) => !seen.contains(k));
  }

  bool _onGame(int from, Map<String, Object?> d) {
    final k = d['k'];
    if (k is! String || !(k.startsWith('f6') || k.startsWith('f7'))) {
      return false;
    }
    final s = coop.session;
    if (s == null) return true;
    final who = '$from';
    _Fight? zoneFight() => _fights[(d['z'] as num?)?.toInt() ?? -1];
    Map<String, Object?>? map(String key) =>
        (d[key] as Map?)?.cast<String, Object?>();
    switch (k) {
      case 'f6comida':
        if (!s.isHost) return true;
        final m = FightMeal.fromJson(d['m']);
        if (m.isNone) {
          _meals.remove(who);
        } else {
          _meals[who] = m;
        }
      case 'f7carga':
        remoteCharges.apply(from, d, _clock);
      case 'f7equipo':
        final p = s.players[from];
        if (p != null) {
          final (armor, trinket) = GearLook.read(d);
          p
            ..armor = armor
            ..trinket = trinket;
        }
      case 'f7flecha' || 'f7flechafin' || 'f7recoge':
        _arrowMessage(from, k, d);
      case 'f7salv':
        if (s.isHost) return true;
        final (origin, list) = CombatNet.readWilds(d);
        creatures.applyWilds(origin, list);
      case 'f7comp':
        final p = s.players[from];
        if (p == null) return true;
        creatures.applyRemoteCompanion(
          from,
          CombatNet.readCompanion(d),
          p.view.rider.position,
        );
      case 'f6zona':
        if (s.isHost) return true;
        final z = FightZone.fromJson(map('z')!);
        zones.adopt(z);
        _fights[z.id] = _Fight(
          z,
          ActionFight.fromJson(map('b')!),
          ((d['wk'] as Map?) ?? const {}).cast<String, String>(),
          host: false,
        );
        _addWall(z);
      case 'f6bat':
        if (s.isHost) return true;
        final b = ActionFight.fromJson(map('b')!);
        final f = _fights[b.zoneId];
        if (f == null || f.finished) return true;
        f.fight = b;
        for (final e in (d['ev'] as List? ?? const [])) {
          _play(f, FightEvent.fromJson((e as Map).cast<String, Object?>()));
        }
        if (b.players.containsKey(_me) && _askedJoin == b.zoneId) {
          _askedJoin = null;
        }
        if (b.result != null) _finish(f, b.result!);
      case 'f6fin':
        if (s.isHost) return true;
        final f = zoneFight();
        if (f != null) _finish(f, FightResult.values[(d['r']! as num).toInt()]);
      case 'f6dano':
        if (!s.isHost) return true;
        zoneFight()?.fight.playerHit(
          who,
          d['w']! as String,
          PlayerHit.fromJson(map('h')!),
        );
      case 'f6golpe':
        if (!s.isHost) return true;
        zoneFight()?.fight.guardOutcome(
          who,
          d['w']! as String,
          GuardResult.values[(d['r']! as num).toInt()],
        );
      case 'f6mont':
        if (!s.isHost) return true;
        zoneFight()?.fight.mountHit(
          who,
          d['w']! as String,
          (d['p'] as num?)?.toDouble() ?? 1,
        );
      case 'f6hech':
        _remoteSpell(who, d, zoneFight());
      case 'f6hab':
        if (!s.isHost) return true;
        zoneFight()?.fight.releaseAbility(who, d['w'] as String?);
      case 'f6mov':
        if (!s.isHost) return true;
        zoneFight()?.fight.mountMove(
          who,
          MountMove.values[(d['m']! as num).toInt()],
          (d['t'] as List? ?? const []).cast<String>(),
        );
      case 'f6cria':
        if (!s.isHost) return true;
        final c = map('c');
        zoneFight()?.fight.swapCreature(
          who,
          c == null ? null : Fighter.fromJson(c),
          mounted: d['m'] == true,
        );
      case 'f6entra':
        if (!s.isHost) return true;
        final f = zoneFight();
        if (f == null || f.finished) return true;
        final c = map('c');
        final fighter = c == null ? null : Fighter.fromJson(c);
        if (fighter != null) _prepare(fighter.c, f.zone);
        if (f.fight.join(who, creature: fighter, mounted: d['m'] == true)) {
          f.everInside.add(who);
        }
      case 'f6sale':
        if (!s.isHost) return true;
        zoneFight()?.fight.leave(who);
      case 'f6reto':
        if (!s.isHost) return true;
        final key = d['w'] as String?;
        if (key == null || !creatures.present(key) || _inAnyFight(key)) {
          return true;
        }
        final c = map('c');
        final ok = _open(
          key,
          ambush: d['em'] == true,
          opener: who,
          openerFighter: c == null ? null : Fighter.fromJson(c),
          mounted: d['m'] == true,
          air: d['ai'] == true,
        );
        if (!ok) return true;
        final f = _fights.values.lastWhere((f) => f.wildKeys.containsKey(key));
        final h = map('h');
        if (h != null) f.fight.playerHit(who, key, PlayerHit.fromJson(h));
        final mv = d['mv'] as num?;
        if (mv != null) {
          f.fight.mountMove(
            who,
            MountMove.values[mv.toInt()],
            (d['mt'] as List? ?? const []).cast<String>(),
          );
        }
    }
    return true;
  }

  // ── HUD ──────────────────────────────────────────────────────────────

  bool _send(Map<String, Object?> m) {
    coop.session?.sendGame(m);
    return true;
  }

  void _say(String line, {String? detail}) => creatures.say(line, detail: detail);

  void _logLine(String l) {
    _log.add(l);
    if (_log.length > 4) _log.removeAt(0);
  }

  static String _statusText(Combatant c) => [
    for (final e in c.statuses.entries)
      if (e.key != Status.stun)
        '${switch (e.key) {
          Status.burn => 'Quemadura',
          Status.wet => 'Mojado',
          Status.charged => 'Cargado',
          Status.spores => 'Esporas',
          Status.mud => 'Enlodado',
          Status.light => 'Luz',
          Status.stun => '',
        }}${Elements.timed(e.key) ? '' : ' ${e.value}'}',
  ].join(', ');

  static double _q(double v, [int steps = 50]) =>
      (v.clamp(0.0, 1.0) * steps).roundToDouble() / steps;

  CombatUnit _unit(Fighter f) => CombatUnit(
    name: f.c.name,
    hp: _q(f.c.hp / f.c.maxHp),
    posture: f.wild ? _q(f.posture.fraction, 20) : 0,
    level: f.c.level,
    broken: f.broken > 0,
    staggered: f.stagger > 0,
    tired: f.tired,
    hit: switch (_dealt[f.id]) {
      (final d, final at) when _clock - at < 1 => d,
      _ => 0,
    },
    onMe: f.wild && _onMe(f) && f.state == BrainState.windup,
    statuses: _statusText(f.c),
  );

  /// Ya avisó que la montura se cansa (§9.2).
  bool _mountWarned = false;

  void _updateHud() {
    _syncGear();
    if (_dealt.isNotEmpty) _dealt.removeWhere((_, d) => _clock - d.$2 > 2);
    final f = _mine;
    final draw = _q(bow.draw, 20);
    final heavy = _q(melee.chargeNow, 20);
    final stamina = _q(melee.stamina.fraction, 40);
    final tiredOut = melee.stamina.exhausted;
    // Flechas a la vista con el arco en la mano (§17.3).
    final quiver = Weapons.of(_held).isBow && !_mountFights
        ? camp.inventory.count(CombatItems.flecha)
        : -1;
    // Maná y hechizo con bastón o varita, o si no está lleno (§17.5).
    final caster = Weapons.of(_held).isCaster && !_mountFights;
    final manaShown = caster || mana.value < Mana.max ? _q(mana.fraction, 40) : -1.0;
    final chosen = caster ? _chosen : null;
    final spellText = !caster
        ? ''
        : chosen == null
        ? 'Sin hechizos'
        : spellHand.cooldownOf(chosen.id) > 0
        ? '${chosen.name} · ${spellHand.cooldownOf(chosen.id).ceil()} s'
        : '${chosen.name} · ${chosen.mana.round()}';
    final ready = chosen != null &&
        mana.value + 1e-9 >= chosen.mana &&
        spellHand.cooldownOf(chosen.id) <= 0;
    final glow = highlightBars?.call() ?? false;
    final nextBars = PlayerBars(
      hp: _q(game.health.fraction, 100),
      stamina: _q(melee.stamina.fraction, 100),
      mana: manaShown < 0 ? -1 : _q(mana.fraction, 100),
      exhausted: tiredOut,
      // El muñeco de práctica cuenta como pelea para las barras (§4.1.1).
      inFight: f != null || _nearProp(10) || glow,
      highlight: glow,
      satiety: _q(game.hunger.fraction, 100),
    );
    if (bars.value != nextBars) bars.value = nextBars;
    // El hambre baja más peleando; al llegar a 0, un aviso (§3.1).
    game.fighting = f != null;
    final starving = game.hunger.starving;
    if (starving && !_wasStarving) {
      camp.say('Tienes hambre: sin impulso, esquiva ni recuperar vida');
    }
    _wasStarving = starving;
    if (f == null) {
      final idle = game.health.fraction >= 1 &&
          draw == 0 &&
          heavy == 0 &&
          stamina >= 1 &&
          quiver < 0 &&
          manaShown < 0 &&
          spellText.isEmpty;
      final next = idle
          ? null
          : CombatView(
              stamina: stamina,
              exhausted: tiredOut,
              draw: draw,
              heavy: heavy,
              arrows: quiver,
              mana: manaShown,
              spell: spellText,
              spellReady: ready,
              hp: _q(game.health.fraction, 40),
            );
      if (hud.value != next) hud.value = next;
      return;
    }
    final b = f.fight;
    final mine = b.creatureOf(_me);
    // Sin pistas de estado (§18.1): se lee en el cuerpo y en las barras.
    const hint = '';
    // Montado: qué hace cada tecla y cuánto falta (§9.1).
    final ridden = _riding && mine != null && mine.ridden;
    // Avisa una vez cuando la montura se cansa (§9.2).
    if (ridden) {
      final frac = mine.c.hp / mine.c.maxHp;
      if (MountGuard.warn(frac, warned: _mountWarned)) {
        _mountWarned = true;
        _say('Tu criatura se cansa', detail: 'Bájate con E o aléjate un rato');
      } else if (frac > MountGuard.rearmAt) {
        _mountWarned = false;
      }
    }
    final loadout = ridden ? mine.c.loadout : const <Technique>[];
    final mountSlots = !ridden
        ? const <MountSlot>[]
        : MountControls.slots(
            rider: _riderRanged
                ? (Weapons.of(_held).isBow ? 'arco' : 'hechizo')
                : (_riderMelee ? 'tajo' : null),
            basic: MountMoves.techniqueFor(MountMove.basic, loadout)?.name,
            second: MountMoves.techniqueFor(MountMove.second, loadout)?.name,
            charged: MountMoves.techniqueFor(MountMove.charged, loadout)?.name,
            basicLeft: (mine.basicCd * 10).ceilToDouble() / 10,
            basicFull: MountMoves.basicCooldown / mine.rel,
            secondLeft: (mine.secondCd * 10).ceilToDouble() / 10,
            secondFull: MountMoves.secondCooldown,
            charge: _q(mine.charge, 20),
          );
    final next = CombatView(
      inFight: true,
      wild: [for (final w in b.wild) _unit(w)],
      mine: mine == null ? null : _unit(mine),
      charge: mine == null ? 0 : _q(mine.charge, 20),
      stamina: stamina,
      exhausted: tiredOut,
      draw: draw,
      heavy: heavy,
      arrows: quiver,
      hint: hint,
      log: const [],
      mana: manaShown,
      spell: spellText,
      spellReady: ready,
      hp: _q(game.health.fraction, 40),
      mount: mountSlots,
    );
    if (hud.value != next) hud.value = next;
  }

  /// Desde fuera, un cartel sobre la zona (< 40 u).
  List<NameTag> _tags() {
    final me = _myPos;
    final out = <NameTag>[];
    for (final f in _fights.values) {
      if (f.finished || f.fight.players.containsKey(_me)) continue;
      final d = f.zone.center.distanceTo(me);
      if (d > f.zone.radius + 40) continue;
      final left = f.fight.wild.where((w) => !w.tired).length;
      out.add((
        at: f.zone.center + f.zone.up * (FightZone.wallHeight + 2),
        name: 'Pelea · quedan $left',
        far: d,
      ));
    }
    return out;
  }

  static (vm.Vector3, vm.Vector3) _basis(vm.Vector3 up) {
    var t = up.cross(vm.Vector3(0, 1, 0));
    if (t.length2 < 1e-6) t = up.cross(vm.Vector3(1, 0, 0));
    t.normalize();
    return (t, up.cross(t)..normalize());
  }
}

/// Una pieza de práctica (`tutorial_combate.md` §2): los pies en [at],
/// de cara a [facing]; su saco cuenta los golpes como el muñeco (§18.5).
class _Prop {
  _Prop(this.kind, this.at, vm.Vector3 facing)
    : facing = _flat(at, facing),
      arm = kind == PropKind.arm ? ArmDummy() : null;

  final PropKind kind;
  final vm.Vector3 at, facing;
  final TrainingDummy dummy = TrainingDummy();
  final ArmDummy? arm;

  static vm.Vector3 _flat(vm.Vector3 at, vm.Vector3 f) {
    final up = at.normalized();
    final v = f - up * f.dot(up);
    return v.length2 < 1e-8 ? vm.Vector3(0, 0, 0) : v.normalized();
  }

  /// Centro y radio para los golpes: el saco, o el disco de la diana.
  vm.Vector3 get center => at + at.normalized() *
      (kind == PropKind.target ? PropLook.targetY : TrainingDummy.center);
  double get radius =>
      kind == PropKind.target ? PropLook.targetRadius : TrainingDummy.radius;
}

/// Una luz breve del impacto de un hechizo (§18.31).
class _SpellLight {
  _SpellLight(this.at, this.color, this.range, this.life);
  final vm.Vector3 at, color;
  final double range, life;
  double age = 0;
}
