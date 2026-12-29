import 'dart:math' as math;

import 'package:flutter/foundation.dart';
import 'package:flutter/services.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../../../core/perf/sub_laps.dart';
import '../../flight/domain/flight_state.dart';
import '../../interaction/domain/interact_target.dart';
import '../../planet/domain/water_ripples.dart';
import '../../threads/domain/hook_prey.dart';
import '../../mount/domain/ride.dart';
import '../../mount/domain/mount_stamina.dart';
import '../../mount/domain/bird_genome.dart';
import '../domain/mount_class.dart';
import '../domain/companion_boosts.dart';
import '../domain/gear.dart';
import '../../planet/domain/world_atlas.dart';
import '../../world/presentation/world_game.dart';
import '../domain/mount_camera.dart';
import '../domain/mount_pickup.dart';
import '../domain/mount_strike.dart';
import '../domain/creature_state_codec.dart';
import '../data/creature_store.dart';
import '../data/creature_world_adapter.dart';
import '../domain/body/creature_body.dart';
import '../domain/codex.dart';
import '../domain/codex_research.dart';
import '../domain/companion.dart';
import '../domain/companion_reach.dart';
import '../domain/companion_sheet.dart';
import '../domain/creature_upgrades.dart';
import '../domain/companion_wheel.dart';
import '../domain/creature_brain.dart';
import '../domain/air_bubble.dart';
import '../domain/creature_family.dart';
import '../domain/food_click.dart';
import '../domain/creature_flight.dart';
import '../domain/creature_genome.dart';
import '../../../core/session/test_mode.dart';
import '../../camp/domain/local_lights.dart';
import '../../camp/domain/test_kit.dart';
import '../domain/creature_lod.dart';
import '../domain/eggs.dart';
import '../data/summon_probe.dart';
import '../domain/follow_post.dart';
import '../domain/follow_unstuck.dart';
import '../domain/solid_path.dart';
import '../domain/spawn_table.dart';
import '../domain/mount_tuning.dart';
import '../domain/summon_spot.dart';
import '../../player/domain/traveler_body.dart';
import '../domain/sight_line.dart';
import '../domain/hostile_mark.dart';
import 'reins_view.dart';
import 'hostile_mark_view.dart';
import '../domain/tame_diet.dart';
import '../domain/trust.dart';
import '../../audio/domain/sfx_rules.dart' show SfxEvent, SfxKind;
import '../../audio/presentation/game_sounds.dart';
import 'air_bubble_view.dart';
import 'creature_crowd.dart';
import 'creature_model.dart';
import 'egg_nest_view.dart';
import '../../../core/input/held_keys.dart';
import '../../flight/domain/flight_input.dart';
import '../domain/hold_on.dart';
import '../domain/wild_run.dart';

part 'creature_link.dart';
part 'wild_ride.dart';

/// Lo que muestra el HUD de criaturas (abajo al centro, unos segundos).
typedef CreatureHud = ({String line, String? detail});

/// Una criatura viva en la escena: genoma, cuerpo, cerebro y dibujo.
class _Live {
  _Live({
    required this.key,
    required this.genome,
    required this.body,
    required this.brain,
    required this.reduced,
    this.planId,
  });

  /// «id:índice» del grupo (o «compañera»).
  final String key;
  final int? planId;
  final CreatureGenome genome;
  final CreatureBody body;
  final CreatureBrain brain;
  final bool reduced;
  CreatureModel? model;
  final TrustState trust = TrustState();
  double fade = 0;
  bool leaving = false;

  /// La cámara se le metió en el cuerpo: no se dibuja (§4.8.1).
  bool cameraInside = false;

  /// Saltitos que le quedan (s): la cría al salir del huevo (§16.5).
  double hop = 0;

  /// La compañera trabada contra algo sólido (§7.2).
  final FollowUnstuck unstuck = FollowUnstuck();

  /// Su camino alrededor de la obra (§7.2.3).
  final SolidRoute route = SolidRoute();

  /// El destello de un golpe (`combate.md` §4.6.1): lo que queda (s), lo
  /// que dura y su color.
  double flashLeft = 0, flashTime = 0.08;

  /// Cuánto está en el agua (0–1, suavizado): el relleno frío.
  double wet = 0;
  bool flashWarm = false;

  /// Ya se posó al menos una vez (las lejanas se posan solo al dar paso).
  bool posed = false;

  /// Los huesos del dibujo quedaron atrás (no se veía).
  bool stale = false;

  /// Solo fotos: quieta, de pie, mirando adelante (sin cerebro). Con
  /// [walk] > 0 camina derecho a esa rapidez (u/s).
  bool hold = false;
  double walk = 0;
  double brainAcc = 0, groundAcc = 0, seenFor = 0;

  /// Su estela y sus chapuzones en el agua (§18.4, `water.md` §11.2).
  final WakeEmitter wake = WakeEmitter();

  /// Paso fijo del cuerpo, desfasado por la semilla (§4.8).
  late final StepClock clock = StepClock(genome.seed);
  late final Float64List shown = Float64List(body.frames.length);

  /// Su lugar en el presupuesto de dibujo (`CreatureLod`).
  final LodCandidate lod = LodCandidate();
  double distance = 0;

  /// En una pelea: el combate la mueve (`combate.md`); sin cerebro.
  CombatDrive? drive;

  /// En la sala, como invitado: la manda el anfitrión (o es la compañera
  /// de otro jugador). Sin cerebro: sigue esta meta.
  _NetTarget? net;

  /// La doma que se entiende (§17.10): el salto de los corazones y hasta
  /// qué reloj te mira, se aparta, dice «¡Le encanta!» o se deja
  /// acariciar.
  final HeartPulse pulse = HeartPulse();
  double lookUntil = 0, backOffUntil = 0, lovedUntil = 0, petUntil = 0;

  /// Ventana de calma tras pelear (`criaturas.md` §6): hasta este reloj.
  /// Mientras dura está rendida y se puede absorber (§17.3).
  double calmUntil = 0;

  /// Cuánto se ve su marca de «te puede atacar» (0..1, §5.2.3).
  double hostile = 0;

  /// La alada que te acompaña (§17.13.1): cuándo toca el próximo vuelo
  /// corto y hasta cuándo dura el actual (reloj del controlador).
  double stretchAt = -1, stretchUntil = -1;
}

/// Criaturas en el mundo (`criaturas.md` §4.8, §5–§8): aparición alrededor
/// del jugador, LOD por frecuencia de simulación, cerebro a 10 Hz, cuerpo
/// procedural a paso fijo, confianza, Códice y la compañera que te sigue.
/// Se engancha al juego como las plumas y las carreras.
class CreatureController {
  CreatureController(this.game, {CreatureStore? store})
    : _store = store ?? CreatureStore() {
    live = this;
    // La burbuja carga su material ya (y se precalienta con lo demás).
    _bubbleView = AirBubbleView(game);
    game
      ..onCreatureFrame = _frame
      ..onDecksMoved = _decksMoved
      ..creatureTags = _tags
      ..heartTags = _heartTags
      ..companionAte = _ateDish;
  }

  /// Le diste un plato (`pesca_y_cocina.md` §6.5): lo come mirándote.
  void _ateDish() {
    final pal = _companion;
    if (pal == null || pal.leaving) return;
    pal.body
      ..gesture = BodyGesture.eat
      ..lookTarget = game.localState.rider.position.clone();
  }

  final WorldGame game;
  final CreatureStore _store;

  /// Avisos del HUD (null: nada).
  final ValueNotifier<CreatureHud?> hud = ValueNotifier(null);
  double _hudUntil = 0;

  /// El aviso grande de cómo se doma (§17.10.1): a la vista o no.
  final ValueNotifier<bool> tameIntro = ValueNotifier(false);
  double _introUntil = 0;

  /// Cuánto dura el aviso de cómo se doma (s), si no lo cierras antes.
  static const introTime = 10.0;

  /// Cierra el aviso de cómo se doma («Entendido», la X o Enter). True si
  /// estaba a la vista.
  bool closeTameIntro() {
    if (!tameIntro.value) return false;
    tameIntro.value = false;
    _introUntil = _clock;
    return true;
  }

  /// Ya le fue bien (subió un corazón, comió o la acariciaste): el aviso
  /// se va en 1,5 s y deja ver los corazones (§17.10.1).
  void _introDone() {
    if (tameIntro.value) _introUntil = math.min(_introUntil, _clock + 1.5);
  }

  /// Al acariciar: el gesto de la mano (lo conecta la página con la mano
  /// de 1.ª persona, §17.10.5).
  void Function()? onPet;

  /// Se cumplió una tarea del Códice (`codice_v2.md` §1): el mundo avisa
  /// y entrega los premios de los hitos (§2).
  void Function(TaskDone done)? onResearch;

  /// Se alcanzó un hito de investigación: el mundo entrega el premio
  /// (§2). Al cargar una partida, los que faltaban llegan a los 4 s.
  void Function(ResearchMilestone m)? onMilestone;
  List<ResearchMilestone> _dueOnLoad = const [];
  double _dueAt = 0;

  /// Sube con cada tarea cumplida (para las pistas y el Diario).
  final research = ValueNotifier<int>(0);

  /// Cumple la tarea [t] de la especie [number] (§1). Nada si ya estaba.
  void researchTask(int number, CodexTask t) {
    final d = codex.completeTask(number, t);
    if (d == null) return;
    research.value++;
    _saveNow();
    onResearch?.call(d);
    for (final m in d.milestones) {
      onMilestone?.call(m);
    }
  }

  /// La luz de ahora (0 día, 1 noche) para la tarea de verla (§1).
  double _nightNow = 0;

  /// El Códice abierto (tecla J) y su contenido.
  final ValueNotifier<bool> codexOpen = ValueNotifier(false);

  /// Rueda de compañeras (mantener V, §7.4) y quién está afuera (HUD).
  final CompanionWheel wheel = CompanionWheel();
  final ValueNotifier<WheelView?> wheelView = ValueNotifier(null);
  final ValueNotifier<WheelSlot?> outNow = ValueNotifier(null);
  Codex codex = Codex();
  CompanionParty party = CompanionParty();
  final Set<String> _tamed = {};

  WildPopulation? _population;
  FlightCreatureWorld? _world;

  /// Hábitat y continente en un punto (para las pistas, `codice_v2.md`
  /// §3); null antes del planeta.
  FlightCreatureWorld? get creatureWorld => _world;
  int? _seed;
  final Map<String, _Live> _live = {};
  _Live? _companion;
  final List<LodCandidate> _lodItems = [];
  double _clock = 0, _popAcc = 1e9;
  bool _bondHeld = false;

  // ── Huevos y crías (§16.5) ──────────────────────────────────────────

  /// Los huevos del jugador (los que lleva, los que se incuban).
  EggState eggs = EggState();
  final EggNestView _nestView = EggNestView();

  /// Las marcas de las que te pueden atacar (§5.2.3).
  final HostileMarkView _hostileView = HostileMarkView();
  List<EggNest> _nests = const [];
  final Map<int, (vm.Vector3, vm.Vector3)> _nestGround = {};
  double _growAcc = 0;

  /// Las fogatas puestas (id, punto): se incuba a < 3 u de una.
  Iterable<(int, vm.Vector3)> Function()? campfires;
  static const campfireReach = 3.0;

  // ── Enganches del combate y de la sala (`combate.md`, `creature_link`) ──

  /// Una territorial empezó a advertir al jugador (abre zona, §2).
  void Function(String key)? onWarn;

  /// Sin peleas (`--medir`, `combate.md` §2): la territorial no advierte.
  bool noFights = false;

  /// Marcas extra sobre la imagen (la línea de tiempo desde fuera).
  List<NameTag> Function()? extraTags;

  /// Invitado en una sala: las salvajes las manda el anfitrión.
  bool mirrorWilds = false;
  final Map<int, _Live> _remoteCompanions = {};

  /// Montado en la compañera (tierra o agua, §7.3).
  bool _riding = false;
  bool get riding => _riding;

  /// La montura montada: su centro y su tamaño (null a pie).
  (vm.Vector3, double)? get ridden {
    final c = _companion;
    if (!_riding || c == null) return null;
    return (c.body.center.clone(), c.genome.size);
  }

  /// La compañera de afuera (montada o no): su centro y su tamaño, para
  /// abrirle el equipo con G (`fauna_por_planeta.md` §5). null sin ella.
  (vm.Vector3, double)? get companionAt {
    final c = _companion;
    if (c == null || c.leaving) return null;
    return (c.body.center.clone(), c.genome.size);
  }

  /// Si el jugador tiene ave propia (puede no tenerla nunca).
  bool get hasBird => !_birdWild;

  /// Guarda ya (el equipo de una compañera cambió).
  void saveSoon() => _saveNow();

  double _bondTime = 0;

  /// La salvaje que estás aguantando encima (`doma_ganada.md`).
  late final WildRide wildRide = WildRide._(this);

  /// El ave del inicio pasó a ser tuya (lo guarda el combate).
  void Function()? onBirdTamed;

  /// Te soltó por falta de riendas (`progreso_doma.md` §3).
  void Function()? onBirdSlip;

  /// Cuántas hay de un objeto en tu mochila (la pone la página).
  int Function(String id)? carried;

  /// Dónde está tu mano (0 derecha, 1 izquierda) en la vista de ahora.
  vm.Vector3 Function(int hand)? handAt;

  /// Cuándo comió la compañera por última vez (§17.4).
  double _palFedAt = -1e9;

  /// Niveles de LOD (§4.8): distancias a la cámara.
  static const lodA = 45.0, lodB = 150.0, lodC = 400.0;

  /// A cuánto miran los ojos al jugador (u) y el punto (su cara).
  static const gazeReach = 10.0;
  final vm.Vector3 _gazeAt = vm.Vector3.zero();
  static const fadeTime = 0.5;

  /// Cuántas criaturas hay y en qué nivel (para la medición).
  ({int a, int b, int c}) get lodCounts {
    var a = 0, b = 0, c = 0;
    final cam = game.cameraPosition;
    for (final l in _live.values) {
      final d = l.body.center.distanceTo(cam);
      if (d < lodA) {
        a++;
      } else if (d < lodB) {
        b++;
      } else {
        c++;
      }
    }
    return (a: a, b: b, c: c);
  }

  void dispose() {
    if (live == this) live = null;
    _bubbleView.dispose();
    _saveNow();
    for (final l in _live.values) {
      l.model?.dispose();
    }
    _live.clear();
    _companion?.model?.dispose();
    _nestView.dispose();
    wildRide._reins?.hide();
    _hostileView.root.parent?.remove(_hostileView.root);
    game
      ..onCreatureFrame = null
      ..onDecksMoved = null
      ..creatureTags = null
      ..heartTags = null;
  }

  // ── Teclas ──────────────────────────────────────────────────────────

  /// J: abre o cierra el libro (`menu_criaturas.md` §1). La primera vez
  /// abre en «Tus criaturas» si ya tienes alguna; después, en la última
  /// página que miraste.
  void toggleCodex() {
    if (!codexOpen.value && !_pageChosen) {
      codexPage.value = party.party.isEmpty ? 1 : 0;
    }
    codexOpen.value = !codexOpen.value;
  }

  /// Página del libro: 0 Tus criaturas, 1 Códice, 2 Diario del planeta
  /// (`codice_v2.md` §4).
  final ValueNotifier<int> codexPage = ValueNotifier(0);
  bool _pageChosen = false;

  /// La criatura elegida en «Tus criaturas».
  final ValueNotifier<int> menuIndex = ValueNotifier(0);

  /// Q / E con el libro abierto: página anterior o siguiente.
  void turnPage(int delta) {
    _pageChosen = true;
    codexPage.value = (codexPage.value + delta).clamp(0, 2);
  }

  /// ← / → con el libro abierto: criatura anterior o siguiente.
  void pickCreature(int delta) {
    final n = party.party.length;
    if (n == 0 || codexPage.value != 0) return;
    menuIndex.value = (menuIndex.value + delta) % n;
  }

  /// La mejora elegida (↑ / ↓) en la ficha (`menu_criaturas.md` §4).
  final ValueNotifier<int> menuRow = ValueNotifier(0);

  /// Sube cuando cambia una ficha (una mejora subida): el libro se rearma.
  final ValueNotifier<int> menuTick = ValueNotifier(0);

  /// ↑ / ↓ con el libro abierto: mejora anterior o siguiente.
  void pickUpgrade(int delta) {
    if (codexPage.value != 0) return;
    final n = CreatureStat.values.length;
    menuRow.value = (menuRow.value + delta) % n;
  }

  /// Enter con el libro abierto: sube un rango la mejora elegida de la
  /// criatura elegida (`criaturas.md` §17.6). Devuelve si se pudo.
  bool raiseSelected() {
    if (codexPage.value != 0 || party.party.isEmpty) return false;
    final c = party.party[menuIndex.value.clamp(0, party.party.length - 1)];
    final ok = c.raise(CreatureStat.values[menuRow.value]);
    if (ok) {
      menuTick.value++;
      _saveNow();
    }
    return ok;
  }

  /// T con el libro abierto en «Tus criaturas»: pone o quita el pelaje
  /// raro a la elegida (premio del Códice, `codice_v2.md` §2). Devuelve
  /// si el libro usó la tecla.
  bool toggleCoat() {
    if (!codexOpen.value || codexPage.value != 0 || party.party.isEmpty) {
      return false;
    }
    final i = menuIndex.value.clamp(0, party.party.length - 1);
    final c = party.party[i];
    if (!codex.hasReward(ResearchReward.rareCoat)) {
      _say('El pelaje raro se gana en el Códice',
          detail: 'Investiga especies: hito de 45 puntos');
      return true;
    }
    if (c.genome.rare) {
      _say('${c.name} ya es de la variante rara');
      return true;
    }
    c.coat = !c.coat;
    final live = _companion;
    if (party.outIndex == i && live != null && !live.leaving && !_riding) {
      final pos = live.body.center.clone();
      _retireCompanion();
      _companion = _makeLive('compañera', c.genome, pos, reduced: false)
        ..brain.state = BrainState.follow;
    }
    menuTick.value++;
    _saveNow();
    _say(c.coat ? '${c.name} luce el pelaje raro' : '${c.name} vuelve a su pelaje');
    return true;
  }

  /// Las fichas del grupo para el menú (`criaturas.md` §17.9).
  List<CompanionSheet> sheets() => [
    for (final c in party.party) CompanionSheet.of(c),
  ];

  /// H (mantener): extiende la mano para vincularse (§6.3).
  void setBondHeld(bool held) {
    _bondHeld = held;
    if (!held) _bondTime = 0;
  }

  // ── Rueda de compañeras (§7.4) ──────────────────────────────────────

  /// V bajó: un toque saca o guarda; mantenida abre la rueda.
  void pressCompanionKey() {
    if (!wildRide.on) wheel.press();
  }

  /// V se soltó: sale la apuntada (o lo de siempre si fue un toque).
  void releaseCompanionKey() {
    final r = wheel.release();
    wheelView.value = null;
    switch (r) {
      case WheelTap():
        toggleCompanion();
      case WheelPick(:final slot):
        _choose(slot);
      case WheelCancel():
        break;
    }
  }

  /// Ratón con la rueda abierta: apunta (true: la cámara no gira).
  bool wheelAim(double dx, double dy) => wheel.aim(dx, dy);

  /// 1–5 con la rueda abierta.
  bool wheelNumber(int n) => wheel.pickNumber(n);

  void _wheelFrame(double dt) {
    // Sin el «soltar» (otra ventana al frente): se cierra sin elegir.
    if (wheel.held &&
        !HeldKeys.isPressed(
          LogicalKeyboardKey.keyV,
        )) {
      wheel.cancel();
    }
    wheel.step(dt, _wheelSlots);
    wheelView.value = wheel.open ? wheel.view : null;
    final out = _outSlot();
    if (outNow.value != out) outNow.value = out;
  }

  /// El ave arriba y luego el grupo, en orden (§7.4).
  List<WheelSlot> _wheelSlots() {
    final here = _terrainAt(game.localState.rider.position);
    final out = party.outIndex;
    return [
      WheelSlot(
        kind: WheelSlotKind.bird,
        name: _birdWild ? 'Ave salvaje' : 'Tu ave',
        color: _birdColor(),
        out: out == null && !_birdWild,
        available: !_birdWild,
        rideable: !_birdWild,
      ),
      for (var i = 0; i < party.party.length; i++)
        WheelSlot(
          kind: WheelSlotKind.companion,
          index: i,
          name: party.party[i].name,
          color: party.party[i].species.palette.base,
          available: CompanionParty.canBeAt(party.party[i].species, here),
          out: out == i,
          rideable:
              party.party[i].canRide &&
              party.party[i].species.mount != MountKind.air,
        ),
    ];
  }

  /// Quién está afuera, para la esquina del HUD (null: el inicio).
  WheelSlot? _outSlot() {
    final c = _companion;
    final i = party.outIndex;
    // La salvaje que aguantas encima (`doma_ganada.md`).
    if (wildRide._pal case final wild?) {
      return WheelSlot(
        kind: WheelSlotKind.companion,
        name: wild.genome.species.name,
        color: wild.genome.species.palette.base,
        out: true,
        rideable: true,
      );
    }
    if (c == null || c.leaving || i == null || i >= party.party.length) {
      return WheelSlot(
        kind: WheelSlotKind.bird,
        // Agnóstico (`fauna_por_planeta.md` §5): el nombre de tu ave,
        // como el de cualquier criatura; sin ella, «Sin criatura».
        name: _birdWild ? 'Sin criatura' : game.birdTitle,
        color: _birdColor(),
        out: true,
        available: !_birdWild,
        rideable: game.birdBusy,
      );
    }
    final p = party.party[i];
    return WheelSlot(
      kind: WheelSlotKind.companion,
      index: i,
      name: p.name,
      color: p.species.palette.base,
      out: true,
      rideable: _riding,
    );
  }

  /// El ave todavía no es tuya (`mount.md` §16).
  bool get _birdWild => game.birdStatus == BirdStatus.wild;

  /// El lomo del ave como 0xRRGGBB (icono de la rueda).
  int _birdColor() {
    final c = game.localState.bird.genome.palette.back;
    int ch(double v) => (v.clamp(0.0, 1.0) * 255).round();
    return ch(c.x) << 16 | ch(c.y) << 8 | ch(c.z);
  }

  /// Saca lo elegido en la rueda.
  void _choose(WheelSlot slot) {
    _pendingOut = null;
    if (slot.kind == WheelSlotKind.bird) {
      if (_birdWild) {
        _say('Esa ave todavía es salvaje', detail: 'Sube a su nido con 3 bayas y aguanta su vuelo');
        return;
      }
      if (_riding) _dismount();
      final cur = _companion;
      if (cur != null && !cur.leaving) {
        cur.leaving = true;
        party.outIndex = null;
      }
      // Lejos, la llama (como la X); cerca ya está ahí, así que no.
      final bird = game.localState.bird.body.position;
      if (game.birdStatus == BirdStatus.resting ||
          bird.distanceTo(game.localState.rider.position) > 8) {
        game.callBird(); // también vuelve de descansar
      }
      party.birdLast = true;
      _say('Va tu ave', detail: 'E la monta');
      return;
    }
    final i = slot.index;
    if (i < 0 || i >= party.party.length) return;
    if (party.outIndex == i && _companion != null && !_companion!.leaving) {
      return; // ya está afuera
    }
    final c = party.party[i];
    final here = _terrainAt(game.localState.rider.position);
    if (_riding) {
      final kind = c.species.mount;
      if (kind != MountKind.none &&
          kind != MountKind.air &&
          CompanionParty.canBeAt(c.species, here)) {
        _mountInstead(i);
        return;
      }
      _dismount();
    }
    _retireCompanion();
    if (!party.choose(i, here)) {
      party.outIndex = null;
      _say(
        '${c.species.name} no puede estar aquí',
        detail: c.species.aquatic ? 'Sácala en el agua' : 'Sácala en tierra',
      );
      return;
    }
    _spawnCompanion(c);
  }

  /// V (un toque): guarda la que está afuera (la compañera o el ave) o,
  /// sin ninguna afuera, invoca la última delante de ti (§7.1.1).
  void toggleCompanion() {
    _pendingOut = null;
    // Montado no se guarda la montura (§7.1.1): en una criatura, V cambia
    // a la siguiente montura como siempre; en el ave, primero bajas.
    if (_riding) {
      _swapMount();
      return;
    }
    if (game.birdBusy) {
      _say('Primero bájate', detail: 'E baja · mantén V para cambiar');
      return;
    }
    final c = _companion;
    if (c != null && !c.leaving) {
      _magicOf(c, absorb: true);
      c.leaving = true;
      party.outIndex = null;
      _say('Guardaste a ${c.genome.species.name}');
      _saveNow();
      return;
    }
    if (game.birdOut) {
      final bird = game.localState.bird;
      final at = bird.body.position.clone();
      if (game.storeBird()) {
        _magic(at, 0.6 * bird.genome.size, absorb: true, color: _birdColor());
        party.birdLast = true;
        _say('Guardaste a tu ave');
        _saveNow();
      }
      return;
    }
    _summonLast();
  }

  /// Invoca la última que estuvo afuera (§7.1.1).
  void _summonLast() {
    final birdOk = !_birdWild;
    if (party.party.isEmpty && !birdOk) {
      _say('Todavía no tienes criaturas', detail: 'Doma una para llamarla');
      return;
    }
    if (party.birdLast && birdOk || party.party.isEmpty) {
      _summonBird();
      return;
    }
    final i = party.last;
    final comp = party.party[i];
    // En el aire solo sale el ave, que te atrapa (§7.1.1).
    if (_medium() == SummonMedium.air) {
      _say(
        'Aquí no puede salir ${comp.species.name}',
        detail: 'En el aire solo sale tu ave',
      );
      return;
    }
    final need = SummonNeed.of(comp.genome);
    final place = _summonPlace(need, comp.species.name);
    if (place == null) return;
    // (En la orilla cualquiera puede estar: solo marca cuál y la última.)
    party.choose(i, Terrain.shallowWater);
    _summonCompanion(comp, place, need);
  }

  /// La medida del lugar donde está el jugador (§7.1.1).
  SummonMedium _medium() {
    final r = game.localState.rider;
    if (r.inWater) return SummonMedium.water;
    return r.isGrounded ? SummonMedium.ground : SummonMedium.air;
  }

  late final FlightSummonProbe _probe = FlightSummonProbe(game.flightWorld);

  /// Dónde sale [need] (o null, con su aviso).
  SummonPlace? _summonPlace(SummonNeed need, String name) {
    final a = game.localState.active;
    final (place, why) = SummonSpot.find(
      _probe,
      need,
      me: a.position,
      forward: game.cameraHeading,
      here: _medium(),
    );
    if (place != null) return place;
    _say(
      why == SummonRefusal.space
          ? 'No hay espacio para $name aquí'
          : 'Aquí no puede salir $name',
      detail: why == SummonRefusal.space ? 'Busca un lugar más abierto' : null,
    );
    return null;
  }

  void _summonBird() {
    final bird = game.localState.bird;
    final need = SummonNeed.bird(bird.genome.size);
    final here = _medium();
    final r = game.localState.rider;
    if (here == SummonMedium.air) {
      if (game.summonBird(r.position, r.forward, air: true)) {
        _magic(
          r.position,
          0.6 * bird.genome.size,
          absorb: false,
          color: _birdColor(),
        );
        party.birdLast = true;
        _saveNow();
      }
      return;
    }
    final place = _summonPlace(need, 'tu ave');
    if (place == null) return;
    if (!game.summonBird(place.point, place.forward)) return;
    _magic(
      game.localState.bird.body.position,
      0.6 * bird.genome.size,
      absorb: false,
      color: _birdColor(),
    );
    party.birdLast = true;
    _say('Sale tu ave', detail: 'E la monta · V la guarda');
    _saveNow();
  }

  /// Sale [c] en [place]: delante, apoyada en el suelo (o a media agua),
  /// con el fundido de luz y la magia al revés.
  void _summonCompanion(Companion c, SummonPlace place, SummonNeed need) {
    _retireCompanion();
    final up = place.point.normalized();
    final pos = place.medium == SummonMedium.water
        ? place.point - up * (0.5 * need.height)
        : place.point.clone();
    final l = _makeLive('compañera', c.genome, pos, reduced: false)
      ..brain.state = BrainState.follow;
    l.body.lookTarget = game.localState.rider.position.clone();
    _companion = l;
    _magicOf(l, absorb: false);
    _say('${c.name} sale', detail: 'Te sigue · V la guarda · X la llama');
    _saveNow();
  }

  /// El efecto de magia (`criaturas.md` §7.1.1), si el juego lo dibuja.
  void Function(
    vm.Vector3 body,
    double radius,
    vm.Vector3 hand, {
    required bool absorb,
    required int color,
  })?
  onMagic;

  void _magic(
    vm.Vector3 at,
    double radius, {
    required bool absorb,
    required int color,
  }) {
    final r = game.localState.rider;
    final hand = r.position + r.position.normalized() * 0.12;
    onMagic?.call(at, radius, hand, absorb: absorb, color: color);
  }

  void _magicOf(_Live l, {required bool absorb}) => _magic(
    l.body.center,
    0.5 * math.max(l.genome.spineLength, l.genome.size),
    absorb: absorb,
    color: l.genome.species.palette.glow ?? l.genome.species.palette.base,
  );

  /// Las criaturas que brillan (`palette.glow`) alumbran de verdad el
  /// suelo, las paredes y lo que tienen cerca (`lighting.md`, «Luz de
  /// verdad»): una luz en el centro del cuerpo, más fuerte cuanto más
  /// oscuro ([dark]: noche o cueva, 0..1) y más grande la criatura. Entran
  /// en el presupuesto de luces como las demás, con su fundido.
  void glowLights(LocalLightPicker lights, double dark) {
    final cam = game.cameraPosition;
    for (final l in _live.values) {
      final g = l.genome.palette.glow;
      if (g == null || l.model == null || l.fade <= 0.01) continue;
      if (l.body.center.distanceToSquared(cam) > glowLightRange2) continue;
      final size = l.genome.size.clamp(0.3, 2.0);
      final k = (0.3 + 2.4 * dark) * (0.7 + 0.5 * math.min(size, 1.5));
      lights.ask(l)
        ..position.setFrom(l.body.center)
        ..range = 2.5 + 3 * size
        ..color.setValues(
            ((g >> 16) & 255) / 255, ((g >> 8) & 255) / 255, (g & 255) / 255)
        ..intensity = k * l.fade;
    }
  }

  /// Más lejos que esto (u²), su luz no se pide.
  static const glowLightRange2 = 45.0 * 45.0;

  /// E cerca de la compañera montable: sube; montado, baja. Devuelve false
  /// si no hizo nada (entonces E es del ave).
  bool tryMount() {
    if (wildRide.letGo()) return true;
    if (_riding) {
      _dismount();
      return true;
    }
    final c = _companion;
    if (c == null || c.leaving || !c.genome.rideable) return false;
    if (c.genome.species.mount == MountKind.air || game.birdBusy) return false;
    final me = game.localState.rider.position;
    final (_, gap) = MountPickup.nearestLink(
      c.body.spine.pos,
      c.body.spine.radii,
      me,
    );
    // Del borde de cualquier parte (patas incluidas), según su tamaño
    // (§7.2.2): al lado de una alta el lomo queda lejos.
    if (gap > MountPickup.gapFor(c.genome.size) && _mountAim(c) == null) {
      return false;
    }
    _mount(c);
    return true;
  }

  /// Dónde montar [c] con E (`criaturas.md` §7.2.2): la parte del cuerpo
  /// apuntada o, al lado y mirándola, el punto de la vista.
  (vm.Vector3, double, bool)? _mountAim(_Live c) {
    final m = game.cameraNode.globalTransform;
    final f = vm.Vector3(m[8], m[9], m[10]);
    if (f.length2 < 1e-12) return null;
    f.normalize();
    return MountPickup.aim(
      [for (final (_, p, r) in c.body.hitSpheres()) (p, r)],
      eye: game.cameraPosition,
      forward: f,
      traveler: game.localState.rider.position,
      size: c.genome.size,
    );
  }

  static double _mountReach(_Live c) => MountPickup.reach(c.genome.size);

  /// La compañera montable como objetivo único de la E (`recursos.md`
  /// §5.1): se monta solo si es el objetivo.
  Iterable<InteractOffer> interactOffers() sync* {
    final c = _companion;
    yield* _eggOffers();
    yield* wildRide._offers();
    yield* _petOffers();
    if (_riding || c == null || c.leaving || !c.genome.rideable) {
      return;
    }
    if (c.genome.species.mount == MountKind.air || game.birdBusy) return;
    // Cualquier parte de su cuerpo apuntada (la pata, el flanco, la
    // cabeza) o, a su lado, mirarla aunque el lomo vaya alto (§7.2.2,
    // dueño obra-v3: montar una alta era difícil). Tímida como el ave: lo
    // de enfrente le gana, salvo que la mires y estés al lado.
    final aim = _mountAim(c);
    if (aim == null) return;
    final (p, r, _) = aim;
    final me = game.localState.rider.position;
    final near = me.distanceTo(p) + 0.05;
    yield InteractOffer(
      key: 'compañera',
      point: p,
      radius: r,
      reach: near - r,
      shyNear: near,
      label: 'E  Montar',
      name: c.genome.species.name,
      act: tryMount,
    );
  }

  /// «E  Acariciar» a la salvaje con 1 ♥ o más a tu lado (§17.10.5),
  /// desde el punto de su cuerpo más cercano a ti.
  Iterable<InteractOffer> _petOffers() sync* {
    if (_riding || game.localState.mounted) return;
    final me = game.localState.rider.position;
    for (final l in _live.values) {
      if (l.leaving || l.fade < 0.5 || l.drive != null || l.net != null) {
        continue;
      }
      if (wildRide._wants(l)) continue; // con 3 corazones, súbete
      if (!l.trust.canPet || l.brain.state == BrainState.flee) continue;
      final sp = l.body.spine;
      final (i, gap) = MountPickup.nearestLink(sp.pos, sp.radii, me);
      if (gap > TrustRules.petReach + 1) continue;
      yield InteractOffer(
        key: 'acariciar:${l.key}',
        point: vm.Vector3(sp.pos[i * 3], sp.pos[i * 3 + 1], sp.pos[i * 3 + 2]),
        radius: sp.radii[i],
        reach: TrustRules.petReach,
        label: 'E  Acariciar',
        name: l.genome.species.name,
        act: () => _pet(l),
      );
    }
  }

  /// La acaricia (§17.10.5): suma un poco, tu mano se estira y ella
  /// entorna los ojos y acerca la cabeza.
  bool _pet(_Live l) {
    if (TrustRules.pet(l.trust) <= 0) return false;
    l.petUntil = _clock + 1.2;
    _introDone();
    l.body
      ..pleased = 1.2
      ..desiredVelocity.setZero();
    onPet?.call();
    final s = l.genome.species;
    if (codex.markKnown(s.number)) _saveNow();
    final h = l.trust.hearts;
    _say(
      '${s.name} se deja acariciar',
      detail: '${'♥' * h}${'♡' * (Hearts.max - h)}',
    );
    return true;
  }

  /// Lo que responde a la doma (§17.10.3): asustada se aparta; al ganar
  /// un corazón te mira; acariciada, quieta, con la cabeza hacia tu mano.
  void _respond(_Live l, vm.Vector3 me) {
    final up = me.normalized();
    if (_clock < l.backOffUntil) {
      final away = l.body.center - me;
      away.sub(up * away.dot(up));
      if (away.length2 > 1e-6) {
        l.body.desiredVelocity.setFrom(
          away.normalized() * (1.6 + 0.8 * l.genome.size),
        );
      }
      l.body.lookTarget = me + up * 1.4;
    } else if (_clock < l.petUntil) {
      l.body.desiredVelocity.setZero();
      l.body.lookTarget = me + up * 0.9;
    } else if (_clock < l.lookUntil) {
      // Levanta la cabeza y te mira a la cara.
      l.body.lookTarget = me + up * 1.9;
    }
  }

  void _mount(_Live c) {
    final tuning = MountTuning.forGenome(c.genome);
    if (tuning == null) return;
    // Las que vuelan con jinete despegan y aletean (§20.3).
    game.setCreatureMount(tuning, wings: MountTuning.abilities(c.genome));
    // 3.ª persona detrás de la grupa y la cola (§7.3.3).
    game.creatureCameraSize = MountCamera.sizeFor(c.body);
    _riding = true;
    c.body.accelScale = 6;
    c.brain.state = BrainState.follow;
    _say(
      'Vas en ${c.genome.species.name}',
      detail: MountTuning.flies(c.genome.species)
          ? 'Salta y Espacio: vuela · E baja · V cambia de criatura'
          : MountTuning.glides(c.genome.species)
          ? 'Salta desde lo alto: planea · E baja · V cambia de criatura'
          : 'E baja · V cambia de criatura',
    );
    researchTask(c.genome.species.number, CodexTask.ride);
  }

  void _dismount() {
    // Por el aire (§20.3, §4.3.4): te bajas en el aire y ella baja
    // planeando sola
    // (`_glideDown`); no se la salta al suelo.
    final flying = _companion?.body.airborne ?? false;
    game.setCreatureMount(null);
    game.creatureCameraSize = 0;
    game.creatureHeadTop = null;
    game.creatureBob = 0;
    game.creatureSeatShift.setZero();
    game.creatureSeatPitch = 0;
    game.creatureSeatBank = 0;
    _riding = false;
    final c = _companion;
    c?.body
      ?..accelScale = 1
      ..ridden = false
      ..gliding = false
      ..flapDrive = -1
      ..faceTarget = null;
    // Se aparta a tu costado (`combate.md` §9.2): si no, el jinete queda
    // dentro de su cuerpo y la cámara no ve nada.
    final world = _world;
    if (flying) {
      _say('Saltaste');
      return;
    }
    if (c != null && !c.leaving && world != null) {
      final me = game.localState.rider.position;
      final up = me.normalized();
      final f = game.localState.active.forward;
      var side = up.cross(f);
      if (side.length2 < 1e-6) side = up.cross(vm.Vector3(1, 0, 0));
      side.normalize();
      c.body.teleport(
        world.groundPoint(me + side * MountPickup.aside(c.genome.size)),
      );
    }
    _say('Bajaste');
  }

  /// Cambia de montura sin bajarse (§7.4): guarda la actual y saca la
  /// siguiente montable del grupo que pueda estar aquí, debajo del jugador.
  void _swapMount() {
    // Por el aire no se cambia (§20.3, §4.3.4): la otra caería.
    if (_companion?.body.airborne ?? false) return;
    final cur = _companion;
    final here = _terrainAt(game.localState.rider.position);
    final n = party.party.length;
    final start = party.outIndex ?? 0;
    for (var k = 1; k <= n; k++) {
      final i = (start + k) % n;
      final c = party.party[i];
      final kind = c.species.mount;
      if (kind == MountKind.none || kind == MountKind.air) continue;
      if (!c.canRide || identical(c.genome, cur?.genome)) continue;
      if (!CompanionParty.canBeAt(c.species, here)) continue;
      _mountInstead(i);
      return;
    }
    _say('No hay otra criatura que se monte aquí');
  }

  /// Montado: guarda la actual y monta la [i] del grupo, debajo del
  /// jugador (§7.4).
  void _mountInstead(int i) {
    final c = party.party[i];
    _retireCompanion();
    party.outIndex = i;
    final me = game.localState.rider.position;
    final spot = _world!.groundPoint(me);
    final g = _world!.localGround(spot);
    final pos = c.species.aquatic
        ? spot + g.normal * (g.waterHeight * 0.5)
        : spot;
    _companion = _makeLive('compañera', c.genome, pos, reduced: false)
      ..fade = 0.6;
    _mount(_companion!);
  }

  /// La compañera de ahora se va desvaneciendo (nada se quita de golpe)
  /// mientras otra ocupa su lugar: pasa a la lista de las que se van.
  void _retireCompanion() {
    final cur = _companion;
    _companion = null;
    if (cur == null) return;
    cur.leaving = true;
    _live['compañera-se-va-${_clock.toStringAsFixed(3)}'] = cur;
  }

  Terrain _terrainAt(vm.Vector3 p) {
    final g = _world!.localGround(p);
    return g.waterHeight <= 0
        ? Terrain.dry
        : (g.waterHeight < 1 ? Terrain.shallowWater : Terrain.deepWater);
  }

  /// Da comida a la salvaje más cercana (§6.1): en la mano a < 2 u o
  /// lanzada a < 8 u. Para que el inventario de la fase 3 la llame al usar
  /// una baya, una fruta o un pez. Devuelve si alguna la comió. Con
  /// [item] (el objeto de la mano) las raras piden el suyo (§17.12).
  /// Un plato va solo a la salvaje que miras: es para ella y no para ti.
  bool offerFood(Food? food, [String? item]) {
    final me = game.localState.rider.position;
    final wilds = [
      for (final l in _live.values)
        if (!l.leaving && (food != null || _lookingAt(l))) l,
    ];
    // La compañera de afuera, si está más cerca (§17.4); montado es la
    // montura y la salvaje va primero (§17.10.4).
    final pal = _companion;
    final mine = party.out;
    final palOut =
        food != null && pal != null && mine != null && !pal.leaving;
    final pick = FoodClick.target(
      [for (final l in wilds) _gapTo(l, me)],
      companionDistance: palOut ? pal.body.center.distanceTo(me) : null,
      riding: _riding,
    );
    final best = pick == null || pick < 0 ? null : wilds[pick];
    if (pick == -1 && palOut) {
      final gain = BondRules.feed(mine, food, sinceLast: _clock - _palFedAt);
      if (gain <= 0) return false;
      _palFedAt = _clock;
      // Montada, también es un bocado para su estamina (§4.2).
      if (_riding) game.mountStamina.eat();
      pal.body
        ..gesture = BodyGesture.eat
        ..lookTarget = me;
      _say(
        food == mine.species.favorite
            ? '¡A ${mine.name} le encanta!'
            : '${mine.name} lo come',
        detail: 'Vínculo ${mine.heartsLabel}',
      );
      _saveNow();
      if (food == mine.species.favorite) {
        researchTask(mine.species.number, CodexTask.favorite);
      }
      return true;
    }
    if (best == null) return false;
    final s = best.genome.species;
    final taste = item == null
        ? (food == s.favorite ? Taste.loved : Taste.liked)
        : TameDiet.taste(s, item, grown: best.genome.growth >= 1);
    if (taste == Taste.refused) {
      // La rara la huele y no la quiere: no suma ni gasta (§17.12).
      best.body.lookTarget = me;
      _say('${s.name} la huele y no la quiere', detail: TameDiet.hint(s));
      return false;
    }
    if (taste == Taste.small) {
      best.body.lookTarget = me;
      _say('A ${s.name} le queda chica', detail: 'Quiere un plato cocinado');
      return false;
    }
    final gain = TrustRules.feed(
      best.trust,
      food ?? s.favorite,
      s.favorite,
      calmWindow: best.brain.state == BrainState.calm,
      gives: switch (taste) {
        Taste.loved => TrustRules.favoriteGain,
        Taste.half => TrustRules.halfGain,
        _ => TrustRules.otherFoodGain,
      },
    );
    if (gain <= 0) return false;
    best.brain.state = BrainState.graze;
    best.body
      ..gesture = BodyGesture.eat
      ..lookTarget = me;
    final fav = item == null
        ? taste == Taste.loved
        : TameDiet.isFavorite(s, item);
    final happy = fav || taste == Taste.loved;
    // «¡Le encanta!» grande sobre ella (§17.10.4).
    if (happy) best.lovedUntil = _clock + 1.8;
    _introDone();
    if (codex.markKnown(s.number, sawEating: fav) || fav) _saveNow();
    final h = best.trust.hearts;
    _say(
      happy ? '¡A ${s.name} le encanta!' : '${s.name} lo come',
      detail: best.trust.ready
          ? '${'♥' * h} · ${wildRide._wants(best) ? 'E: súbete y aguanta' : 'Mantén H para domarla'}'
          : '${'♥' * h}${'♡' * (Hearts.max - h)} · '
                '${taste == Taste.half ? 'Un plato mejor la convence antes' : 'Te sigue'}',
    );
    if (fav) researchTask(s.number, CodexTask.favorite);
    return true;
  }

  bool _lookingAt(_Live l) {
    final d = l.body.center - game.cameraPosition;
    return d.length2 < 1e-9 || d.normalized().dot(game.cameraLook) > 0.7;
  }

  /// X: silbido, la compañera viene corriendo (§7.2) y el ave viene
  /// volando (`mount.md` §15).
  void whistle() {
    if (wildRide.on) return;
    final c = _companion;
    // Cayendo, siempre el ave: te atrapa en el aire (`combate.md` §17.10).
    if (c == null || c.leaving || game.localState.rider.isFalling) {
      // Sin compañera afuera viene el ave (si es tuya, §7.1).
      game.callBird();
      _say('¡Fiu!', detail: _birdWild ? 'Aún no tienes ave' : null);
      return;
    }
    final me = game.localState.rider.position;
    if (c.body.center.distanceTo(me) > 150) {
      c.body.teleport(_groundNear(me, 2));
      c.fade = 0;
    }
    c.brain.state = BrainState.follow;
    // A pie con una montura de tierra (o nadando con una de agua): viene
    // a recogerte y te monta al llegar (`combate.md` §17.10.5).
    final kind = c.genome.species.mount;
    final wet = game.localState.rider.inWater;
    if (!_riding &&
        c.genome.rideable &&
        !game.birdBusy &&
        ((kind == MountKind.land && !wet) ||
            (kind == MountKind.water && wet))) {
      _pickupUntil = _clock + pickupTime;
      c.body.accelScale = 6;
      _say('¡Fiu!', detail: 'Viene a recogerte');
      return;
    }
    _say('¡Fiu!');
  }

  /// El golpe montado en curso (`combate.md` §9.1).
  MountStrike? _strike;

  /// La montura que llevas pega: arranca su animación (§9.1).
  void mountStrike(MountStrikeKind kind) {
    if (_riding && !wildRide.on) _strike = MountStrike(kind);
  }

  /// Cuánto dura el «viene a recogerte» del silbido (s).
  static const pickupTime = 8.0;
  double _pickupUntil = -1;

  /// Si la compañera que viene a recogerte ya llegó, te monta.
  void _pickupTick(vm.Vector3 me) {
    if (_pickupUntil < 0) return;
    final c = _companion;
    if (_riding || c == null || c.leaving || _clock > _pickupUntil) {
      _pickupUntil = -1;
      if (!_riding) c?.body.accelScale = 1;
      return;
    }
    if (c.body.center.distanceTo(me) > _mountReach(c)) return;
    _pickupUntil = -1;
    _mount(c);
    _say('¡${c.genome.species.name} te recogió!', detail: 'E baja');
  }

  /// Los lomos de los titanes avanzaron un paso (`colosales.md`
  /// §12.6.4): cada criatura parada en uno va con él, con el movimiento
  /// del lomo en SU punto. Antes la compañera recibía el paso del viajero,
  /// y solo si él iba encima: al girar el titán resbalaba, y sin él se
  /// quedaba atrás y temblaba. Montada ya va con el jinete.
  void _decksMoved(vm.Vector3? Function(vm.Vector3 p, double above) motion) {
    for (final l in _live.values) {
      if (l.leaving) continue;
      if (identical(l, _companion) && _riding) continue;
      final m = motion(l.body.center, l.genome.size * 2 + 1);
      if (m == null || m.length2 <= 1e-12) continue;
      // Cada punto con el movimiento del lomo en él: también gira.
      l.body.carryEach((p) => motion(p, 1e9) ?? m);
    }
  }

  /// La que estaba afuera en la partida guardada (sale al cargar).
  int? _pendingOut;

  /// Sale una sola vez, apenas carga (`criaturas.md` §7.1.1). Si ya hay
  /// una afuera (venía de otro mundo o de la partida anterior) o el
  /// jugador ya sacó o guardó algo, se olvida: antes esperaba y, al
  /// guardar la de afuera, la guardada «salía sola» (dueño, obra-v3).
  void _restoreOut() {
    final i = _pendingOut;
    if (i == null) return;
    _pendingOut = null;
    if (_companion != null) return;
    if (i >= party.party.length || _riding || game.birdBusy) return;
    final c = party.party[i];
    party.choose(i, Terrain.shallowWater);
    _spawnCompanion(c);
  }

  // ── Cuadro ──────────────────────────────────────────────────────────

  void _frame(double dt) {
    final seed = game.planetSeed;
    if (seed == null) return;
    if (_seed != seed) _load(seed);
    _clock += dt;
    if (_dueOnLoad.isNotEmpty && _clock >= _dueAt) {
      final due = _dueOnLoad;
      _dueOnLoad = const [];
      research.value++;
      _saveNow();
      for (final m in due) {
        onMilestone?.call(m);
      }
    }
    // Lo que la montada cambia de la estamina (§4.2): su vida y su silla.
    final ridden = party.out;
    if (ridden != null) {
      final b = CompanionBoosts.of(ridden);
      game.creatureStaminaGear =
          StaminaGear(max: b.stamina, cost: b.sprintCost, regen: b.staminaRegen);
      // El resto del equipo de la montada (`fauna_por_planeta.md` §5).
      game
        ..creatureGlideScale = b.glideSink
        ..creatureSwimScale = b.swimSpeed
        ..creatureFlies = GearBody.of(ridden.species).flies;
    }
    if (hud.value != null && _clock > _hudUntil) hud.value = null;
    if (tameIntro.value && _clock > _introUntil) tameIntro.value = false;
    _wheelFrame(dt);
    _restoreOut();
    // Una sola afuera (`combate.md` §7.1): con una compañera afuera el
    // ave se va a descansar.
    final out = _companion;
    if (out != null && !out.leaving) game.restBird();

    final me = game.localState.rider.position;
    final cam = game.cameraPosition;
    final night = _nightness(game.hour.value);
    _nightNow = night;
    final phase = night > 0.75
        ? DayPhase.night
        : (night > 0.25 ? DayPhase.dusk : DayPhase.day);

    // Población: se recalcula cada 2 s (no cada cuadro).
    SubLaps.start();
    _popAcc += dt;
    var repopulated = false;
    if (_popAcc > 2) {
      _popAcc = 0;
      if (mirrorWilds) {
        _dropStaleNet();
      } else {
        final sw = Stopwatch()..start();
        _updatePopulation(me, phase);
        worstPopulationUs = math.max(worstPopulationUs, sw.elapsedMicroseconds);
        repopulated = true;
      }
    }

    // En el cuadro del repoblado no se arma ninguna: sumadas daban
    // 12–21 ms en un cuadro tras un salto (`criaturas.md` §10).
    SubLaps.mark('criaturas:poblar');
    if (!repopulated) _drainSpawns(cam);
    SubLaps.mark('criaturas:armar');
    final sighting = _sighting();
    // La cara del jugador: lo que miran los ojos (una vez por cuadro).
    _gazeAt
      ..setFrom(me)
      ..normalize()
      ..scale(0.12)
      ..add(me);
    _selectDrawn(cam);
    SubLaps.mark('criaturas:elegir');
    for (final l in _live.values) {
      _tickLive(l, dt, cam, me, sighting, night);
    }
    SubLaps.mark('criaturas:salvajes');
    final comp = _companion;
    if (comp != null) _tickLive(comp, dt, cam, me, sighting, night);
    _pickupTick(me);
    for (final r in _remoteCompanions.values) {
      _tickLive(r, dt, cam, me, sighting, night);
    }
    _remoteCompanions.removeWhere((_, l) {
      if (l.leaving && l.fade <= 0) {
        l.model?.dispose();
        return true;
      }
      return false;
    });
    _live.removeWhere((_, l) {
      if (l.leaving && l.fade <= 0) {
        l.model?.dispose();
        return true;
      }
      return false;
    });
    if (_riding && (_companion == null || _companion!.leaving)) _dismount();
    wildRide._frame();
    if (_companion != null && _companion!.leaving && _companion!.fade <= 0) {
      _companion!.model?.dispose();
      _companion = null;
    }
    // Para darle un plato (`pesca_y_cocina.md` §6.5).
    final pal = _companion;
    final palOut = pal != null && !pal.leaving && !_riding;
    game.companionAt = palOut ? pal.body.center : null;
    game.companionName = party.out?.name;
    SubLaps.mark('criaturas:propias');
    _tickBond(dt, me);
    _eggFrame(dt, me);
    _bubbleFrame(dt);
    _hostileFrame(dt, me, night);
    SubLaps.mark('criaturas:resto');
  }

  // ── Marca de las que te pueden atacar (§5.2.3) ─────────────────────

  void _hostileFrame(double dt, vm.Vector3 me, double night) {
    if (_hostileView.root.parent == null) game.scene.add(_hostileView.root);
    final marks =
        <({vm.Vector3 head, vm.Vector3 up, double size, double alpha})>[];
    final order = <double>[];
    for (final l in _live.values) {
      final g = l.genome;
      final d = l.body.center.distanceTo(me);
      final can = !l.leaving &&
          l.drive == null &&
          l.fade >= 1 &&
          _clock >= l.calmUntil &&
          HostileMark.canAttack(
            territorial: g.temperament == Temperament.territorial,
            nocturnal: g.species.active == ActiveTime.night,
            night: night,
          );
      l.hostile = HostileMark.step(
        l.hostile,
        HostileMark.target(
          canAttack: can,
          distance: d,
          noticed: l.brain.state == BrainState.warn,
        ),
        dt,
      );
      if (l.hostile < 0.01 || l.model == null) continue;
      final head = l.body.headPosition;
      // Las más cercanas primero.
      var i = 0;
      while (i < order.length && order[i] < d) {
        i++;
      }
      order.insert(i, d);
      marks.insert(i, (
        head: head + head.normalized() * l.body.headRadius,
        up: head.normalized(),
        size: g.size,
        alpha: l.hostile,
      ));
    }
    _hostileView.update(dt, marks);
  }

  // ── Burbuja de aire al bucear montado (§18.6) ──────────────────────

  /// La burbuja de la montura que bucea (estado) y su dibujo.
  final AirBubble bubble = AirBubble();
  late final AirBubbleView _bubbleView;

  /// Montado en una criatura y bajo el agua: te envuelve la burbuja (el
  /// oxígeno no baja: lo decide Pesca con `onCreature`).
  void _bubbleFrame(double dt) {
    final c = _companion;
    final rider = game.localState.rider;
    final on = _riding && c != null && !c.leaving && rider.isDiving;
    if (!on && !bubble.visible) return;
    if (c != null) {
      final (at, r) = AirBubble.enclose(
        c.body.spine.pos,
        c.body.spine.radii,
        rider.position,
      );
      bubble.step(dt, on: on, wantCenter: at, wantRadius: r);
    } else {
      bubble.step(
        dt,
        on: false,
        wantCenter: bubble.center,
        wantRadius: bubble.radius,
      );
    }
    _bubbleView.update(dt, bubble);
  }

  /// Presupuesto de dibujo (§10): ≤ 30 draws, sombra solo cerca.
  void _selectDrawn(vm.Vector3 cam) {
    _lodItems.clear();
    void add(_Live l, bool priority) {
      l.distance = l.body.center.distanceTo(cam);
      final c = l.lod
        ..distance = l.distance
        ..priority = priority
        ..cost = l.model?.drawCost ?? (l.genome.palette.glow != null ? 2 : 1)
        ..shownNow = l.model != null && l.fade > 0;
      if (l.leaving) {
        // Se está yendo: cuenta si todavía se ve, pero no vuelve.
        c.priority = false;
        c.distance = double.infinity;
      }
      _lodItems.add(c);
    }

    for (final l in _live.values) {
      add(l, l.drive != null);
    }
    for (final l in _remoteCompanions.values) {
      add(l, false);
    }
    final comp = _companion;
    if (comp != null) add(comp, true);
    CreatureLod.select(_lodItems);
  }

  void _load(int seed) {
    for (final l in _live.values) {
      l.model?.dispose();
    }
    _live.clear();
    _spawnQueue.clear();
    // La de afuera era del mundo de antes: no pasa a este (§7.1.1).
    final old = _companion;
    wildRide._cancel();
    if (old != null) {
      if (_riding) _dismount();
      old.model?.dispose();
      _companion = null;
    }
    _seed = seed;
    _world = FlightCreatureWorld(game.flightWorld);
    _population = WildPopulation(SpawnTable(seed));
    _starter = null;
    _starterDone = false;
    final (c, p, t) = _store.load(seed);
    codex = c..backfill();
    // Lo que una partida de antes ya ganó (`codice_v2.md` §2).
    _dueOnLoad = codex.claimDue();
    _dueAt = _clock + 4;
    // La que estaba afuera al guardar vuelve a salir junto a ti (§7.1.1)
    // en cuanto haya dónde.
    _pendingOut = p.outIndex;
    party = p..outIndex = null;
    _tamed
      ..clear()
      ..addAll(t);
    // `--prueba` (`guia.md` §6): una criatura domada, en memoria.
    if (TestMode.on && party.party.isEmpty) {
      final sp = TestKit.companionSpecies();
      codex.markBonded(sp.number);
      party.add(
        Companion(
          genome: CreatureGenome(sp, TestKit.companionSeed),
          name: sp.name,
          bond: BondRules.absorbed,
        ),
      );
    }
    final e = _store.loadEggs(seed);
    try {
      eggs = e == null ? EggState() : EggState.fromJson(e);
    } catch (_) {
      eggs = EggState();
    }
    _nests = const [];
    _nestGround.clear();
    if (_nestView.root.parent == null) game.scene.add(_nestView.root);
  }

  void _saveNow() {
    if (TestMode.on) return; // `--prueba` no guarda.
    final s = _seed;
    if (s != null) _store.save(s, codex, party, _tamed, eggs: eggs.toJson());
  }

  /// La primera montura asegurada cerca del inicio (`combate.md` §14.3).
  SpawnPlan? _starter;
  bool _starterDone = false;

  void _updatePopulation(vm.Vector3 me, DayPhase phase) {
    final pop = _population!, world = _world!;
    if (!_starterDone) {
      final start = game.startPoint;
      if (start != null) {
        _starterDone = true;
        pop.table.start = start;
        _starter = pop.table.starterMount(
          start,
          world.habitatAt,
          cultureAt: world.cultureAt,
        );
      }
    }
    final (added, leaving) = pop.update(
      [me],
      game.worldTime,
      phase,
      world.habitatAt,
      cultureAt: world.cultureAt,
      starter: _starter,
    );
    for (final id in leaving) {
      for (final l in _live.values) {
        if (l.planId == id && l.drive == null) l.leaving = true;
      }
    }
    if (leaving.isNotEmpty) {
      final gone = leaving.toSet();
      _spawnQueue.removeWhere((q) => gone.contains(q.planId));
    }
    for (final plan in added) {
      final n = plan.species.plan == BodyPlan.fish
          ? math.min(plan.groupSize, 8)
          : math.min(plan.groupSize, 3);
      for (var i = 0; i < n; i++) {
        final key = '${plan.id}:$i';
        if (_tamed.contains(key) || _live.containsKey(key)) continue;
        if (_spawnQueue.any((q) => q.key == key)) continue;
        final genome = CreatureGenome(plan.species, plan.seed + i * 7919);
        final spot = _spawnSpot(plan, i, genome);
        if (spot == null) continue;
        _spawnQueue.add(
            (key: key, genome: genome, spot: spot, planId: plan.id));
      }
    }
  }

  /// Las criaturas por aparecer: se arman de a poco ([_drainSpawns]). Al
  /// llegar a un lugar nuevo se armaban todas en un cuadro (27–29 ms,
  /// medido con la foto de la cueva, `picar.md` §5).
  final List<({String key, CreatureGenome genome, vm.Vector3 spot, int planId})>
      _spawnQueue = [];

  /// Tiempo por cuadro para armar criaturas de [_spawnQueue] (ms): al
  /// menos una por cuadro.
  static const spawnBudgetMs = 3.0;

  void _drainSpawns(vm.Vector3 cam) {
    if (_spawnQueue.isEmpty) return;
    final sw = Stopwatch()..start();
    var made = 0;
    while (_spawnQueue.isNotEmpty &&
        (made == 0 || sw.elapsedMicroseconds < spawnBudgetMs * 1000)) {
      final q = _spawnQueue.removeAt(0);
      if (_tamed.contains(q.key) || _live.containsKey(q.key)) continue;
      final one = Stopwatch()..start();
      _live[q.key] = _makeLive(
        q.key,
        q.genome,
        q.spot,
        reduced: q.spot.distanceTo(cam) > lodB,
        planId: q.planId,
      );
      worstSpawnUs = math.max(worstSpawnUs, one.elapsedMicroseconds);
      made++;
    }
  }

  /// La criatura más cara de armar desde que se puso en 0 (µs; la foto
  /// de la cueva lo anota, `picar.md` §5).
  int worstSpawnUs = 0;

  /// El repoblado más caro (cada 2 s) desde que se puso en 0 (µs).
  int worstPopulationUs = 0;

  vm.Vector3? _spawnSpot(SpawnPlan plan, int i, CreatureGenome g) {
    final world = _world!;
    final r = math.Random(plan.seed + i);
    final base = world.groundPoint(plan.position);
    final up = base.normalized();
    var t = up.cross(vm.Vector3(0, 1, 0));
    if (t.length2 < 1e-6) t = up.cross(vm.Vector3(1, 0, 0));
    t.normalize();
    final b = up.cross(t)..normalize();
    final spread = 1.5 + g.size * 2;
    final p =
        base +
        t * ((r.nextDouble() * 2 - 1) * spread) +
        b * ((r.nextDouble() * 2 - 1) * spread);
    final ground = world.groundPoint(p);
    final lg = world.localGround(ground);
    final aquatic = g.species.aquatic;
    if (aquatic != (lg.waterHeight > 0) &&
        g.species.mount != MountKind.amphibious) {
      return null;
    }
    if (aquatic) {
      return ground + lg.normal * (lg.waterHeight * 0.5);
    }
    // Nunca frente a la cara del jugador (§5.1).
    if (ground.distanceTo(game.localState.rider.position) < 30) return null;
    return ground;
  }

  /// Lo que evita al pasear (§18.2): el agua las de tierra, la tierra
  /// las acuáticas; las anfibias, nada.
  bool Function(vm.Vector3 p)? _avoidFor(SpeciesDef s) {
    final w = _world!.world;
    if (s.mount == MountKind.amphibious) return null;
    final swims = s.aquatic || s.mount == MountKind.water;
    return swims
        ? (p) => !w.isWater(p.normalized())
        : (p) => w.isWater(p.normalized());
  }

  _Live _makeLive(
    String key,
    CreatureGenome genome,
    vm.Vector3 spot, {
    required bool reduced,
    int? planId,
    vm.Vector3? heading,
  }) {
    final world = _world!;
    final ground = world.localGround(spot);
    final up = ground.normal;
    heading ??= up.cross(vm.Vector3(0, 1, 0));
    if (heading.length2 < 1e-6) heading = up.cross(vm.Vector3(1, 0, 0));
    final body =
        CreatureBody(
            genome,
            position: spot,
            heading: heading,
            ground: ground,
            reduced: reduced,
          )
          ..footQuery = world.groundPoint
          // El cuerpo refresca su suelo solo, adelantado y más seguido si
          // corre (§4.7.1).
          ..groundSource = (p, reach) => world.localGround(p, reach: reach);
    final brain = CreatureBrain(
      temperament: genome.temperament,
      active: genome.species.active,
      home: spot.clone(),
      size: genome.size,
      seed: genome.seed,
      up: spot.normalized(),
    )..avoid = _avoidFor(genome.species);
    // La compañera nadadora sube a tu altura (§18.1).
    body.surfaceSwim = key == CreatureLink.companionKey;
    final live = _Live(
      key: key,
      genome: genome,
      body: body,
      brain: brain,
      reduced: reduced,
      planId: planId,
    );
    // Cada una piensa y mira el suelo en un cuadro distinto (sin picos).
    final phase = (genome.seed & 1023) / 1024;
    live
      ..brainAcc = phase * 0.1
      ..groundAcc = phase * 0.1;
    final glow = genome.palette.glow ?? genome.palette.marks;
    // Del genoma, no del número: las especies por planeta
    // (`fauna_por_planeta.md` §6) no están en el Códice fijo.
    CreatureMeshData.ofAsync(genome, reduced).then((data) {
      if (live.leaving && live.fade <= 0) return;
      final model = CreatureModel(
        crowd: CreatureCrowd.of(game.scene),
        data,
        glowColor: vm.Vector3(
          ((glow >> 16) & 255) / 255,
          ((glow >> 8) & 255) / 255,
          (glow & 255) / 255,
        ),
      );
      live.model = model;
      game.scene.add(model.root);
    });
    return live;
  }

  PlayerSighting _sighting() {
    final s = game.localState;
    final a = s.active;
    final speed = a.speed.abs();
    final PlayerMotion motion;
    if (s.mounted && !a.isGrounded) {
      final alt = a.position.length - game.flightWorld.surfaceRadius(a.up);
      motion = alt < 20 ? PlayerMotion.flyingLow : PlayerMotion.still;
    } else if (!s.mounted && (a.isDiving || a.isGrounded && a.inWater)) {
      // Nadando (§6.1.1): en el agua no hay agacharse (la C bucea), así
      // que nadar despacio es acercarse con calma; rápido, caminar (no
      // suma ni asusta). Bucear ya no cuenta como saltar.
      motion = TrustRules.swimMotion(speed, diving: a.isDiving);
    } else if (!a.isGrounded) {
      motion = PlayerMotion.running; // saltando o cayendo: brusco
    } else if (speed < 0.3) {
      motion = PlayerMotion.still;
    } else if (game.crouch.crouched) {
      // Agachado con la C (`primera_persona.md` §10).
      motion = PlayerMotion.crouched;
    } else if (speed < 3.5) {
      motion = PlayerMotion.walking;
    } else {
      motion = PlayerMotion.running;
    }
    // Agachado en el pasto alto o un arbusto: no te ven (§5.2.1).
    return PlayerSighting(
      position: s.rider.position.clone(),
      motion: motion,
      hidden: !s.mounted && game.hiddenInCover,
    );
  }

  void _tickLive(
    _Live l,
    double dt,
    vm.Vector3 cam,
    vm.Vector3 me,
    PlayerSighting sighting,
    double night,
  ) {
    final world = _world!;
    final center = l.body.center;
    final dist = l.distance;
    final isCompanion = identical(l, _companion);
    final hz = l.lod.hz;
    // Choca con lo sólido solo cerca (§4.7.2), y no saltando trabada.
    l.body.solids = hz >= 30 && !l.unstuck.hopping ? _solidPush : null;

    // Fundido de aparición, salida y presupuesto (§4.8): nada aparece ni
    // se va de golpe.
    final target = l.leaving || l.model == null || !l.lod.draw ? 0.0 : 1.0;
    l.fade = (l.fade + (target > l.fade ? dt : -dt) / fadeTime).clamp(0.0, 1.0);

    // El suelo lo refresca el cuerpo al dar el paso (§4.7.1); congelada
    // (sin pasos), cada 2 s. Pies y estela, a 10 Hz.
    l.groundAcc += dt;
    if (l.groundAcc >= (hz > 0 ? 0.1 : 2.0)) {
      l.groundAcc = 0;
      if (hz <= 0 || l.body.groundSource == null) {
        l.body.ground.setFrom(
          world.localGround(center, reach: l.body.groundReach),
        );
      }
      // Quieta, sus patas no dan pasos: que sigan pegadas al suelo real.
      if (l.distance < lodA && l.body.speed < 0.2) l.body.settleFeet();
      _waterTouch(l, dist);
    }

    // Los ojos siguen al jugador si está cerca y no huye de él (§4.5.3).
    l.body.gazeTarget = dist < gazeReach && l.brain.state != BrainState.flee
        ? _gazeAt
        : null;

    // Cerebro a 10 Hz (lejos, a 1 Hz).
    final brainHz = isCompanion ? 10.0 : CreatureLod.brainHz(dist);
    l.brainAcc += dt;
    if (l.hold) {
      l.body
        ..gazeTarget = null
        ..gesture = BodyGesture.stand
        ..desiredVelocity.setFrom(l.body.forward * l.walk);
    } else if (l.drive != null) {
      _applyDrive(l);
    } else if (l.body.airborne &&
        !(isCompanion &&
            (_riding || CompanionFlight.flies(l.genome.species)))) {
      // La tuya que vuela sola sigue con su cerebro (§17.13.1): si no,
      // bajaba planeando apenas despegaba. Montada la lleva el jinete; si
      // te bajaste en el aire (volando o planeando), baja planeando
      // (§20.3, §4.3.4).
      _glideDown(l);
    } else if (l.net != null) {
      _applyNet(l);
    } else if (l.brainAcc >= 1 / brainHz) {
      final bdt = l.brainAcc;
      l.brainAcc = 0;
      if (isCompanion) {
        _companionBrain(l, me, bdt);
      } else {
        final ctx = _trustContext(l, sighting, me);
        final reaction = TrustRules.tick(
          l.trust,
          l.genome.temperament,
          ctx,
          bdt,
        );
        if (reaction == TrustReaction.flee) l.brain.state = BrainState.flee;
        // La curiosa asustada se aparta un poco (§17.10.3).
        if (reaction == TrustReaction.backOff) l.backOffUntil = _clock + 1.2;
        // Subió un corazón: salta con brillo, suena y te mira (§17.10.2–3).
        if (l.pulse.update(l.trust.hearts, _clock) &&
            dist < TrustRules.showRadius) {
          l.lookUntil = _clock + 2.5;
          GameSounds.play(const SfxEvent(SfxKind.heartUp));
          _introDone();
        }
        // Le diste de comer: te sigue (§17.2).
        l.brain.trail = l.trust.following ? me : null;
        // La acuática que confía sube cerca de la superficie, a tu
        // alcance (§6.1.1); si no, sigue a media agua.
        l.body.surfaceSwim = l.trust.following || l.trust.ready;
        final wasWarn = l.brain.state == BrainState.warn;
        l.brain.decide(
          bdt,
          center,
          l.body.forward,
          [_seenBy(l, sighting, night)],
          nightness: night,
          calmWindow: _clock < l.calmUntil,
          peaceful: noFights,
        );
        if (!wasWarn && l.brain.state == BrainState.warn) onWarn?.call(l.key);
        l.body.desiredVelocity.setFrom(l.brain.desiredVelocity);
        l.body.lookTarget = l.brain.lookAt;
        _respond(l, me);
        l.body.gesture = switch (l.brain.state) {
          BrainState.sleep => BodyGesture.sleep,
          BrainState.warn => BodyGesture.stand,
          _ => l.brain.eating ? BodyGesture.eat : BodyGesture.stand,
        };
        _codexTick(l, cam, me, bdt);
      }
    }

    // Montada: sigue al jinete en cada cuadro (no a 10 Hz).
    if (isCompanion && _riding && l.drive == null) {
      _strike?.step(dt);
      if (_strike?.done ?? false) _strike = null;
      _carry(l);
    }

    // Cuerpo a paso fijo: 60 Hz cerca, 30 y 15 Hz más lejos; fuera de lo
    // que se dibuja, quieto (§4.8 y §10).
    final model = l.model;
    // (StepClock: las lejanas dan el paso en cuadros distintos.)
    final steps = l.clock.advance(dt, hz);
    final step = hz > 0 ? 1 / hz : 0.0;
    for (var i = 0; i < steps; i++) {
      l.body.step(step);
    }
    var alpha = l.clock.alpha;

    if (model != null) {
      // Solo en 3.ª persona: en 1.ª la cámara es los ojos del viajero y
      // la criatura de al lado tiene que verse siempre (para montarla).
      // Montada, la cámara va sobre ella a propósito: nunca se oculta.
      l.cameraInside =
          game.firstPersonAmount < 0.5 &&
          !(isCompanion && _riding) &&
          _cameraInside(l, game.cameraPosition);
      final visible = l.fade > 0 && !l.cameraInside;
      model.root.visible = visible;
      // Relleno frío del agua (`fauna_por_planeta.md` §6.2), suave.
      // Sin muestrear el suelo: las acuáticas viven en el agua y las de
      // patas dicen si nadan.
      final wetNow = l.body.genome.species.aquatic || l.body.swimming;
      l.wet += ((wetNow ? 1.0 : 0.0) - l.wet) * math.min(1, dt * 2);
      if (visible) model.wetFill(l.wet);
      // El destello de un golpe se apaga con fundido (§4.6.1).
      if (l.flashLeft > 0) {
        l.flashLeft = math.max(0, l.flashLeft - dt);
        final k = l.flashLeft / l.flashTime;
        // Un tinte (§18.10), no un recorte blanco: ~30 % hacia blanco
        // cálido; el fuerte, ~35 % hacia rojo. El golpe lo venden el
        // retroceso y las chispas.
        if (l.flashWarm) {
          model.flash(k * k, 0.35, 0.1, 0.06);
        } else {
          model.flash(k * k, 0.3, 0.26, 0.2);
        }
      }
      // Las de 30 Hz o menos (> 30 u) se posan solo en el cuadro en que
      // dan su paso, sin interpolar: la mitad o la cuarta parte del costo
      // de mover sus articulaciones (§10). Las que aparecen o se van, la
      // compañera y la que da saltitos, en cada cuadro.
      // Las que corren también (si no, huyendo saltaban, §5.2.4).
      final everyFrame = hz > 30 ||
          l.fade < 1 ||
          l.hop > 0 ||
          isCompanion ||
          !l.posed ||
          l.stale ||
          l.body.velocity.length2 > 4;
      if (visible && (everyFrame || steps > 0)) {
        if (!everyFrame) alpha = 1;
        l.posed = true;
        model.castShadow = l.lod.shadow;
        l.body.interpolatedFrames(alpha, l.shown);
        if (l.hop > 0) _hopOffset(l, dt);
        if (isCompanion && _riding) _seatRider(l, dt);
        final ease = l.fade * l.fade * (3 - 2 * l.fade);
        // Fuera de la vista y sin sombra que asome, los huesos esperan
        // (`rendimiento.md` §10.15); el cuerpo y sus golpes siguen.
        l.stale = !isCompanion &&
            !l.lod.shadow &&
            (game.viewCone?.hides(center, l.body.genome.size * 3) ?? false);
        if (!l.stale) model.pose(l.shown, ease, center);
      }
    }
  }

  /// Sin pelea que la mueva, la que volaba baja planeando hacia
  /// adelante y aterriza (`combate.md` §18.19): ~3 u/s hacia abajo.
  void _glideDown(_Live l) {
    final b = l.body, w = _world;
    final up = b.center.normalized();
    final fwd = b.forward - up * b.forward.dot(up);
    if (fwd.length2 > 1e-6) fwd.normalize();
    b.desiredVelocity
      ..setFrom(fwd * 3)
      ..addScaled(up, -3);
    b.lookTarget = null;
    b.faceTarget = null;
    if (w == null) {
      b.airborne = false;
      return;
    }
    final alt = b.center.length - w.groundPoint(b.center).length;
    if (alt < CreatureFlight.landBody) b.airborne = false;
  }

  /// Si la cámara está dentro del cuerpo de [l] o de sus púas
  /// (`criaturas.md` §4.8.1): a menos de [cameraClip] × su tamaño + 0,3 u
  /// de alguna articulación (para volver a verse, un 30 % más lejos).
  /// Barato: solo mira las articulaciones si el centro está cerca.
  bool _cameraInside(_Live l, vm.Vector3 cam) {
    final r = (cameraClip * l.genome.size + 0.3) * (l.cameraInside ? 1.3 : 1);
    if (l.body.center.distanceTo(cam) > r + 2 * l.genome.size + 1) {
      return false;
    }
    // Los marcos del cuerpo (no los mostrados: oculta no se posa).
    final f = l.body.frames, r2 = r * r;
    for (var o = 0; o + 2 < f.length; o += 12) {
      final dx = f[o] - cam.x, dy = f[o + 1] - cam.y, dz = f[o + 2] - cam.z;
      if (dx * dx + dy * dy + dz * dz < r2) return true;
    }
    return false;
  }

  /// Cuánto del tamaño de la criatura cuenta como «dentro» para la
  /// cámara (§4.8.1): sus púas y cola llegan a ~0,35 × tamaño de una
  /// articulación.
  static const cameraClip = 0.35;

  /// [s] para [l], con la línea de vista (§5.2.1): solo se calcula si
  /// estás donde te vería; si no, da igual.
  PlayerSighting _seenBy(_Live l, PlayerSighting s, double night) {
    final eye = l.body.headPosition;
    final d = eye.distanceTo(s.position);
    if (d >= CreatureBrain.viewRange(night: night > 0.5) || d < 1.5) return s;
    if (!_hiddenFrom(eye, s.position)) return s;
    return PlayerSighting(
      position: s.position,
      motion: s.motion,
      id: s.id,
      hidden: true,
    );
  }

  /// Lo sólido del mundo para el cuerpo (§4.7.2): escenario, obra,
  /// granja, santuarios y colosos; y lo que solo chocan ellas (§4.7.5):
  /// los pisos altos y los techos de la obra.
  vm.Vector3? _solidAt(vm.Vector3 p, double r) {
    final w = game.flightWorld;
    final a = w.obstaclePush(p, r);
    final b = w.creatureObstacles.push(p, r);
    if (b == null) return a;
    return a == null ? b : (a..add(b));
  }

  // (Un solo cierre: sin basura por cuadro.)
  late final SolidPush _solidPush = _solidAt;

  /// Si algo tapa la vista de [eye] al pecho del jugador en [me].
  bool _hiddenFrom(vm.Vector3 eye, vm.Vector3 me) {
    final w = game.flightWorld;
    final chest = me + me.normalized() * 0.12;
    return SightLine.hidden(
      eye,
      chest,
      surfaceRadius: w.surfaceRadius,
      blocked: (p) => w.obstaclePush(p, SightLine.probe) != null,
    );
  }

  TrustContext _trustContext(_Live l, PlayerSighting s, vm.Vector3 me) {
    final to = me - l.body.center;
    final d = to.length;
    final behind =
        d > 0.01 &&
        (to / d).dot(l.body.forward) < math.cos(CreatureBrain.viewAngle / 2);
    return TrustContext(
      distance: d,
      crouched:
          s.motion == PlayerMotion.crouched || s.motion == PlayerMotion.still,
      behind: behind,
      abrupt:
          s.motion == PlayerMotion.running ||
          s.motion == PlayerMotion.flyingLow,
      asleep: l.brain.state == BrainState.sleep,
    );
  }

  void _codexTick(_Live l, vm.Vector3 cam, vm.Vector3 me, double dt) {
    final n = l.genome.species.number;
    final d = l.body.center.distanceTo(cam);
    final toC = (l.body.center - cam)..normalize();
    final inFront = toC.dot(game.cameraHeading) > 0.3;
    if (d < Codex.seenRadius && inFront) {
      l.seenFor += dt;
      if (l.seenFor >= 1 &&
          codex.markSeen(
            n,
            at: [l.body.center.x, l.body.center.y, l.body.center.z],
            rare: l.genome.rare,
          )) {
        // Aguantando a una salvaje, no tapa hacia dónde tira.
        if (!wildRide.on) _say('Códice: viste ${l.genome.species.name}', detail: '#${_num(n)}');
        _saveNow();
      }
      // Tareas de verla (§1): una vez por segundo de mirarla, no por cuadro.
      if (l.seenFor >= 1 && (l.seenFor - dt).floor() != l.seenFor.floor()) {
        _sightTasks(l);
      }
    }
    // La primera salvaje a la vista y cerca: el aviso grande de cómo se
    // doma, una vez por jugador (§17.10.1).
    if (!codex.tameIntroSeen &&
        l.seenFor >= 1 &&
        inFront &&
        l.drive == null &&
        !game.localState.mounted &&
        l.body.center.distanceTo(me) < TrustRules.showRadius) {
      codex.tameIntroSeen = true;
      tameIntro.value = true;
      _introUntil = _clock + introTime;
      _saveNow();
    }
    if (l.body.center.distanceTo(me) < Codex.knownRadius &&
        codex.markKnown(n, sawEating: l.brain.eating)) {
      // Conocerla ya dice qué le encanta (§17.10.4).
      _say(
        'Códice: conoces ${l.genome.species.name}',
        detail:
            'Le encanta: ${TameDiet.favoriteLabel(l.genome.species)} · '
            '${l.genome.species.rideable ? 'Se monta' : 'No se monta'}',
      );
      _saveNow();
    }
  }

  void _sightTasks(_Live l) {
    final s = l.genome.species;
    final e = codex.entry(s.number);
    if (!e.done(CodexTask.sight) &&
        CodexResearch.sightCounts(
          s,
          habitat: _world?.habitatAt(l.body.center),
          nightness: _nightNow,
        )) {
      researchTask(s.number, CodexTask.sight);
    }
    // Una cría salvaje (una etapa que crece hacia otra).
    if (s.adult != null && !e.done(CodexTask.egg)) {
      researchTask(s.number, CodexTask.egg);
    }
  }

  // ── Prueba (`--foto-doma`, §6.1.1) ─────────────────────────────────

  /// El de la partida que se ve (para `--foto-doma`).
  static CreatureController? live;

  /// Solo con `--prueba`: una salvaje de [s] en [spot] (la acuática, a
  /// media agua). Devuelve su clave.
  String debugSpawnWild(
    SpeciesDef s,
    vm.Vector3 spot, {
    int seed = 4242,
    vm.Vector3? heading,
  }) {
    final key = 'prueba:$seed';
    _live[key] = _makeLive(
      key,
      CreatureGenome(s, seed),
      spot,
      reduced: false,
      heading: heading,
    );
    return key;
  }

  /// Herramientas de desarrollo (`herramientas_dev.md` §3): una salvaje
  /// de [s] en [spot]. Cada una con su semilla (no pisa a la anterior).
  String devSpawnWild(SpeciesDef s, vm.Vector3 spot, vm.Vector3 heading) =>
      debugSpawnWild(s, spot, seed: 70000 + _devSpawns++, heading: heading);
  int _devSpawns = 0;

  /// Herramientas de desarrollo: [s] domada, al grupo y afuera junto a ti
  /// (si no hay otra afuera). Queda guardada como cualquier domada.
  void devTame(SpeciesDef s) {
    codex.markBonded(s.number);
    party.add(
      Companion(
        genome: CreatureGenome(s, 80000 + _devSpawns++),
        name: s.name,
        bond: BondRules.absorbed,
      ),
    );
    _pendingOut = party.party.length - 1;
    _saveNow();
    _say('${s.name} es tu criatura');
  }

  /// Solo fotos: el cuerpo de la salvaje [key] (null si ya no está).
  CreatureBody? debugBody(String key) => _live[key]?.body;

  /// Solo fotos: la salvaje [key] quieta y de pie, o caminando derecho a
  /// [walk] u/s (sin cerebro).
  void debugHold(String key, {double walk = 0}) {
    final l = _live[key];
    if (l == null) return;
    l
      ..hold = true
      ..walk = walk;
  }

  /// Solo fotos: quita ya la salvaje [key], sin fundido.
  void debugRemoveWild(String key) {
    final l = _live[key];
    if (l == null) return;
    l
      ..leaving = true
      ..fade = 0;
  }

  /// Solo fotos: la confianza de la salvaje [key] (0–100).
  void debugSetTrust(String key, double value) {
    final l = _live[key];
    if (l == null) return;
    l.trust.value = value;
  }

  /// Lo que la prueba mira de la salvaje [key] (null si ya no está).
  ({vm.Vector3 center, double trust, bool tamed, double gap})? debugWild(
    String key,
  ) {
    final l = _live[key];
    final me = game.localState.rider.position;
    if (l == null) return null;
    return (
      center: l.body.center.clone(),
      trust: l.trust.value,
      tamed: _tamed.contains(key),
      gap: _gapTo(l, me),
    );
  }

  /// Solo con `--prueba`: guarda la que está afuera y saca con V la
  /// compañera [i] (la recién domada), como el jugador.
  void debugSummon(int i) {
    final c = _companion;
    if (c != null && !c.leaving) toggleCompanion();
    if (game.birdOut) game.storeBird();
    // En la orilla cualquiera puede estar. Con agua honda, una de tierra
    // no se elegía y V sacaba la última de antes (salía el Nuevefaroles
    // guardado en vez de la pedida, `criaturas.md` §4.3.2).
    party.choose(i, Terrain.shallowWater);
    party
      ..outIndex = null
      ..birdLast = false;
    toggleCompanion();
  }

  /// Solo `--foto-doma`: el cuerpo de la montura de ahora.
  CreatureBody? get debugRidden => _riding ? _companion?.body : null;

  /// Solo `--foto-doma`: el cuerpo de la compañera de afuera.
  CreatureBody? get debugCompanion =>
      _companion?.leaving == false ? _companion?.body : null;

  /// Tu criatura como blanco del gancho (`santuarios_y_mazmorras.md`
  /// §3.2), si se monta: dónde está su cuerpo, a cuánto se llega y qué
  /// pasa al llegar.
  HookPrey? hookPrey() {
    final c = _companion;
    if (c == null || _riding || c.leaving || !c.genome.rideable) return null;
    if (c.genome.species.mount == MountKind.air || game.birdBusy) return null;
    final widest = [for (final r in c.body.spine.radii) r].reduce(math.max);
    return HookPrey(
      spheres: [for (final (_, p, r) in c.body.hitSpheres()) (p, r)],
      at: () => c.body.center,
      arrive: widest + 0.7,
      valid: () => identical(c, _companion) && !c.leaving && !_riding,
      mount: () => _mount(c),
    );
  }

  /// Solo con `--prueba`: monta a la compañera de afuera (como E a su
  /// lado).
  void debugMount() {
    final c = _companion;
    if (c != null && !c.leaving && !_riding) _mount(c);
  }

  /// Solo con `--prueba` (`--foto-vuelo`): te bajas, como con E montado
  /// (en el aire, ella baja sola, §20.3).
  void debugDismount() {
    if (_riding) _dismount();
  }

  /// De [me] al borde del cuerpo de [l], en 3D (§6.1.1).
  double _gapTo(_Live l, vm.Vector3 me) =>
      TrustRules.bodyGap(l.body.spine.pos, l.body.spine.radii, me);

  /// Rendida tras perder la pelea: se puede absorber (§17.3).
  bool _subdued(_Live l) => _clock < l.calmUntil;

  /// La más cercana domable (3 corazones o rendida), a < 3 u, recibe la
  /// mano (§6.3, §17.2, §17.3). También suma vínculo a la que está
  /// afuera (§17.4).
  void _tickBond(double dt, vm.Vector3 me) {
    final mine = party.out;
    if (mine != null && _companion != null && !_companion!.leaving) {
      BondRules.timeOut(mine, dt);
    }
    if (!_bondHeld) return;
    _Live? best;
    // Al borde de su cuerpo, en 3D (§6.1.1): la acuática grande también.
    var bd = TrustRules.bondReach;
    for (final l in _live.values) {
      if (l.leaving || !(l.trust.ready || _subdued(l))) continue;
      final d = _gapTo(l, me);
      if (d < bd) {
        bd = d;
        best = l;
      }
    }
    if (best == null) {
      _bondTime = 0;
      return;
    }
    // La criatura se acerca y baja la cabeza hacia la mano.
    best.body
      ..lookTarget = me
      ..gesture = BodyGesture.eat;
    best.brain.state = BrainState.calm;
    // La que se monta se gana aguantándola encima (`doma_ganada.md` §2).
    if (wildRide._wants(best)) {
      _bondHeld = false;
      _bondTime = 0;
      wildRide._start(best);
      return;
    }
    _bondTime += dt;
    if (_bondTime < 1.5) return;
    _bondTime = 0;
    _bondHeld = false;
    final s = best.genome.species;
    final milestone = codex.markBonded(s.number);
    // Absorbida tras pelear: 2 corazones; por comida, lo que tenía.
    final absorbed = _subdued(best) && !best.trust.ready;
    party.add(
      Companion(
        genome: best.genome,
        name: s.name,
        bond: absorbed
            ? BondRules.absorbed
            : math.max(BondRules.start, best.trust.value),
      ),
    );
    _tamed.add(best.key);
    // Se la absorbe con magia hacia tu pecho (§7.1.1).
    _magicOf(best, absorb: true);
    best.leaving = true;
    _saveNow();
    _say(
      absorbed ? 'Absorbiste a ${s.name}' : '${s.name} es tu criatura',
      detail: milestone != null
          ? '¡$milestone especies vinculadas en el Códice!'
          : 'V la saca o la guarda · X la llama · ${_rideNote(best)}',
    );
    researchTask(s.number, CodexTask.bond);
  }

  /// Si se monta la recién domada (§19.4).
  static String _rideNote(_Live l) {
    if (!l.genome.species.rideable) return 'No se monta';
    return l.genome.rideable
        ? 'Se monta: acércate y E'
        : 'Se podrá montar de adulta';
  }

  // ── Huevos y crías (§16.5) ──────────────────────────────────────────

  static const _nestKinds = {
    SiteKind.sanctuary,
    SiteKind.nest,
    SiteKind.giantTree,
    SiteKind.ruin,
  };
  double _nestAcc = 1e9;

  /// Alto del huevo de [s] (u): crece con la especie.
  static double _eggHeight(SpeciesDef s) =>
      (s.minSize * 0.25).clamp(0.06, 0.25);

  void _eggFrame(double dt, vm.Vector3 me) {
    final now = game.worldTime;
    eggs.enterCycle(EggNests.cycleAt(now));
    _nestAcc += dt;
    if (_nestAcc > 2) {
      _nestAcc = 0;
      _refreshNests(me);
    }
    // Nacer y crecer: una vez por segundo, no en cada cuadro.
    _growAcc += dt;
    if (_growAcc >= 1) {
      final step = _growAcc;
      _growAcc = 0;
      if (eggs.incubating.isNotEmpty) {
        for (final e in eggs.hatch(now)) {
          _hatch(e, me);
        }
      }
      _grow(step);
    }
    // Sin nidos ni huevos cerca, la vista no hace nada.
    if (_nests.isNotEmpty || eggs.incubating.isNotEmpty || _nestView.busy) {
      _nestView.update(dt, _nestDraws());
    }
  }

  void _refreshNests(vm.Vector3 me) {
    final atlas = game.config?.atlas;
    final world = _world, seed = _seed;
    if (atlas == null || world == null || seed == null) {
      _nests = const [];
      return;
    }
    final sites = atlas.sitesNear(me, EggNests.reach + 200, kinds: _nestKinds);
    final found = EggNests.near(
      planetSeed: seed,
      sites: [
        for (final s in sites)
          (index: s.id, direction: s.direction.normalized(), radius: s.radius),
      ],
      me: me,
      planetRadius: atlas.radius,
      cycle: eggs.cycle,
      habitatAt: world.habitatAt,
      cultureAt: world.cultureAt,
      taken: eggs.taken,
    );
    _nests = [
      for (final n in found)
        if (_groundFor(n, atlas.radius) != null) n,
    ];
    final keep = {for (final n in _nests) n.id};
    _nestGround.removeWhere((id, _) => !keep.contains(id));
    // Ver un huevo en su nido (`codice_v2.md` §1, tarea 5).
    for (final n in _nests) {
      final at = _nestGround[n.id]?.$1 ?? n.direction * atlas.radius;
      if (at.distanceTo(me) < 20) {
        researchTask(n.egg.def.number, CodexTask.egg);
      }
    }
  }

  /// El suelo del nido (punto y normal), o null si cae al agua.
  (vm.Vector3, vm.Vector3)? _groundFor(EggNest n, double radius) {
    final have = _nestGround[n.id];
    if (have != null) return have;
    final w = _world!;
    final p = w.groundPoint(n.direction * radius);
    final g = w.localGround(p);
    if (g.waterHeight > 0) return null;
    return _nestGround[n.id] = (p, g.normal.clone());
  }

  Iterable<NestDraw> _nestDraws() sync* {
    for (final n in _nests) {
      final g = _nestGround[n.id];
      if (g == null) continue;
      final sp = n.egg.def;
      yield (
        id: n.id,
        position: g.$1,
        up: g.$2,
        eggHeight: _eggHeight(sp),
        eggColor: sp.palette.base,
      );
    }
    for (final e in eggs.incubating) {
      final at = e.at;
      if (at == null) continue;
      yield (
        id: -1 - (e.place.hashCode & 0x3fffffff),
        position: at,
        up: at.normalized(),
        eggHeight: _eggHeight(e.egg.def),
        eggColor: e.egg.def.palette.base,
      );
    }
  }

  /// E sobre un nido salvaje o junto a una fogata con huevos.
  Iterable<InteractOffer> _eggOffers() sync* {
    if (_riding) return;
    final me = game.localState.rider.position;
    for (final n in _nests) {
      final g = _nestGround[n.id];
      if (g == null || g.$1.distanceTo(me) > InteractPicker.maxRange) {
        continue;
      }
      final sp = n.egg.def;
      final h = _eggHeight(sp);
      yield InteractOffer(
        key: ('nido-huevo', n.id),
        point: g.$1 + g.$2 * (h * 0.6),
        radius: h * 1.2,
        reach: 0.8,
        label: 'E  Tomar el huevo',
        name: 'Huevo de ${sp.name}',
        act: () => _takeEgg(n),
      );
    }
    final fires = campfires?.call();
    if (fires == null || (eggs.carried.isEmpty && eggs.incubating.isEmpty)) {
      return;
    }
    for (final (id, at) in fires) {
      if (at.distanceTo(me) > campfireReach) continue;
      final place = 'fogata:$id';
      final label = incubatorPrompt(place);
      if (!label.startsWith('E  ')) continue;
      final up = at.normalized();
      yield InteractOffer(
        key: ('fogata-huevo', id),
        point: at + up * 0.3,
        radius: 0.3,
        reach: campfireReach,
        label: label,
        name: 'Fogata',
        act: () => incubateAt(place, at + up * 0.05),
      );
    }
  }

  /// Un huevo de regalo (el cofre de un templo, `mazmorras.md` §4): va
  /// encima aunque ya lleves el máximo.
  void giveEgg(CreatureEgg egg) {
    eggs.carried.add(egg);
    codex.markSeen(egg.species);
    _saveNow();
  }

  bool _takeEgg(EggNest n) {
    final sp = n.egg.def;
    if (!eggs.take(n)) {
      _say(
        'Ya llevas ${EggState.maxCarried} huevos',
        detail: 'Incúbalos en un nido incubador o junto a una fogata',
      );
      return true;
    }
    _nests = [
      for (final o in _nests)
        if (o.id != n.id) o,
    ];
    codex.markSeen(sp.number);
    _saveNow();
    researchTask(sp.number, CodexTask.egg);
    _say(
      'Llevas un huevo de ${sp.name}',
      detail: 'Incúbalo en un nido incubador o junto a una fogata',
    );
    return true;
  }

  /// Lo que dice la E en un lugar de incubar ([place]: `nido:<id>` o
  /// `fogata:<id>`). Empieza con «E  » si se puede hacer algo.
  String incubatorPrompt(String place) {
    final e = eggs.at(place);
    if (e != null) {
      final pct = (e.progress(game.worldTime) * 100).round();
      return 'Huevo de ${e.egg.def.name}  $pct %';
    }
    if (eggs.carried.isNotEmpty) {
      return 'E  Incubar el huevo de ${eggs.carried.first.def.name}';
    }
    return place.startsWith('nido:')
        ? 'Nido incubador: trae un huevo de un nido salvaje'
        : '';
  }

  /// E en un lugar de incubar: deja ahí el primer huevo que lleva.
  bool incubateAt(String place, vm.Vector3 at) {
    final e = eggs.incubate(place, game.worldTime, at);
    if (e == null) {
      if (eggs.carried.isEmpty) return false;
      _say('Ya hay un huevo aquí');
      return true;
    }
    _saveNow();
    _say(
      'El huevo de ${e.egg.def.name} se incuba',
      detail: 'Nace en ${(IncubatingEgg.hatchSeconds / 60).round()} min',
    );
    return true;
  }

  void _hatch(IncubatingEgg e, vm.Vector3 me) {
    final c = Companion.hatch(e.egg);
    final milestone = codex.markBonded(c.species.number);
    party.add(c);
    // Si estás cerca y no hay otra afuera, sale del huevo con un saltito.
    final at = e.at, i = party.party.indexOf(c);
    if (at != null &&
        at.distanceTo(me) < 60 &&
        i >= 0 &&
        _companion == null &&
        !_riding &&
        _world != null) {
      party.outIndex = i;
      _companion = _makeLive('compañera', c.genome, at, reduced: false)
        ..brain.state = BrainState.follow
        ..hop = hopTime;
    }
    _saveNow();
    _say(
      '¡Nació una cría de ${c.species.name}!',
      detail: milestone != null
          ? '¡$milestone especies vinculadas en el Códice!'
          : c.genome.rare
          ? '¡Es de la variante rara!'
          : 'Ya está en tu grupo · crece contigo',
    );
    researchTask(c.species.number, CodexTask.bond);
    researchTask(c.species.number, CodexTask.egg);
  }

  /// Dos saltitos en [hopTime] s: sube todo el cuerpo y cae.
  static const hopTime = 0.9;

  void _hopOffset(_Live l, double dt) {
    l.hop = math.max(0.0, l.hop - dt);
    final t = 1 - l.hop / hopTime;
    // Dos arcos: el primero más alto.
    final arc = t < 0.55
        ? math.sin(t / 0.55 * math.pi)
        : 0.6 * math.sin((t - 0.55) / 0.45 * math.pi);
    final h = arc * 0.5 * l.genome.size;
    // Con las patas del salto (§4.3.2); al terminar, aterriza.
    l.body.lift = l.hop > 0 ? h : 0;
    final up = l.body.center.normalized();
    final f = l.shown;
    for (var o = 0; o + 2 < f.length; o += 12) {
      f[o] += up.x * h;
      f[o + 1] += up.y * h;
      f[o + 2] += up.z * h;
    }
  }

  /// Las crías crecen con el tiempo que pasan contigo: en el grupo y en
  /// el establo de tu base. Como mucho **un** rearmado de malla por
  /// segundo: si a otra también le toca, espera al siguiente (no caen
  /// todas en el mismo cuadro).
  void _grow(double dt) {
    var changed = false;
    var rebuilt = 0;
    bool turn(Companion c) {
      if (!c.wouldChange(dt)) return true;
      return rebuilt++ == 0;
    }

    for (final c in party.stable) {
      if (!c.isYoung || !turn(c)) continue;
      final before = c.species.number;
      if (!c.grow(dt)) continue;
      changed = true;
      if (c.species.number != before) {
        codex.markBonded(c.species.number);
        researchTask(c.species.number, CodexTask.bond);
      }
    }
    for (var i = 0; i < party.party.length; i++) {
      final c = party.party[i];
      if (!c.isYoung || !turn(c)) continue;
      final before = c.species.number;
      if (!c.grow(dt)) continue;
      changed = true;
      if (c.species.number != before) {
        codex.markBonded(c.species.number);
        researchTask(c.species.number, CodexTask.bond);
        _say(
          '${c.name} creció: ahora es ${c.species.name}',
          detail: c.canRide ? 'Ya se puede montar' : null,
        );
      } else if (!c.isYoung) {
        _say('${c.name} ya es adulta');
      }
      // La que está afuera se rearma con el tamaño nuevo, con fundido.
      final live = _companion;
      if (party.outIndex == i && live != null && !live.leaving && !_riding) {
        final pos = live.body.center.clone();
        _retireCompanion();
        _companion = _makeLive('compañera', c.genome, pos, reduced: false)
          ..brain.state = BrainState.follow;
      }
    }
    if (changed) _saveNow();
  }

  void _spawnCompanion(Companion c) {
    final me = game.localState.rider.position;
    final spot = _groundNear(me, 2);
    final g = _world!.localGround(spot);
    final here = g.waterHeight <= 0
        ? Terrain.dry
        : (g.waterHeight < 1 ? Terrain.shallowWater : Terrain.deepWater);
    if (!CompanionParty.canBeAt(c.species, here)) {
      party.outIndex = null;
      _say(
        '${c.species.name} no puede estar aquí',
        detail: c.species.aquatic ? 'Sácala en el agua' : 'Sácala en tierra',
      );
      return;
    }
    final pos = c.species.aquatic
        ? spot + g.normal * (g.waterHeight * 0.5)
        : spot;
    _companion = _makeLive('compañera', c.genome, pos, reduced: false);
    _companion!.brain.state = BrainState.follow;
    _say('${c.name} sale', detail: 'Te sigue · X la llama');
  }

  /// La compañera va a un punto detrás y al costado del jugador (§7.2).
  void _companionBrain(_Live l, vm.Vector3 me, double dt) {
    final b = l.body;
    if (_riding) {
      l.unstuck.reset();
      _carry(l);
      return;
    }
    final up = me.normalized();
    // Te fuiste por donde no puede seguirte (§7.3.9): vuelve a descansar.
    if (!l.leaving &&
        _pickupUntil < 0 &&
        CompanionReach.rests(
          l.genome.species,
          overWater: game.flightWorld.isWater(up),
          dist: b.center.distanceTo(me),
        )) {
      _magicOf(l, absorb: true);
      l.leaving = true;
      party.outIndex = null;
      _say('${l.genome.species.name} volvió a descansar');
      _saveNow();
      return;
    }
    final a = game.localState.active;
    // Viniendo a recogerte (silbido, `combate.md` §17.10.5) corre hasta
    // tu costado, dentro del alcance de montar; si no, a su puesto (§7.2.1):
    // detrás de hacia donde caminas, y quieto no te rodea ni se te pega.
    final pickup = _pickupUntil >= 0;
    final vm.Vector3 goal;
    if (pickup) {
      final back = -a.forward + up * -a.forward.dot(up);
      if (back.length2 < 1e-6) back.setValues(0, 0, -1);
      back.normalize();
      final side = up.cross(back)..normalize();
      goal = me + side * MountPickup.gap(l.genome.size);
    } else {
      final (_, gap) = MountPickup.nearestLink(b.spine.pos, b.spine.radii, me);
      goal =
          FollowPost.goal(
            me: me,
            up: up,
            velocity: a.velocity,
            center: b.center,
            gap: gap,
            dist: FollowPost.distance(l.genome.size, 0.5 * b.spine.restLength),
          ) ??
          b.center.clone();
    }
    // La alada vuela cuando hace falta o de vez en cuando (§17.13.1).
    if (!pickup && CompanionFlight.flies(l.genome.species)) {
      if (_flyCompanion(l, me, goal, a.velocity.length)) return;
    }
    // La nadadora te sigue también en altura, un poco más abajo que tú
    // (§18.1); las demás, por el suelo.
    final swims = l.genome.species.aquatic;
    if (swims) goal.addScaled(up, -0.5 * l.genome.size);
    final to = goal - b.center;
    if (!swims) to.sub(up * to.dot(up));
    final d = to.length;
    if (b.center.distanceTo(me) > 150) {
      b.teleport(_groundNear(me, 2));
      l.fade = 0;
      return;
    }
    final run = l.brain.state == BrainState.follow && d > 6;
    final speed = pickup
        ? l.brain.runSpeed * MountPickup.pace(d)
        : d < 0.4
        ? 0.0
        : (run ? l.brain.runSpeed : l.brain.walkSpeed * math.min(2, d / 2));
    // Algo sólido en el camino (la obra, §7.2.3): lo rodea por un camino;
    // sin camino (la meta encerrada), se frena afuera.
    final routeDir = swims || d < 0.4 ? null : _routeStep(l, goal, up, dt);
    final stopped = !swims && d >= 0.4 && l.route.noPath;
    // Trabada contra algo sólido (§7.2): rodea, salta o aparece a tu lado.
    // Cerca de lo sólido no salta (el salto no choca: caía dentro).
    switch (l.unstuck.step(dt, d, moving: !swims && speed > 0.05 && !stopped)) {
      case UnstuckAction.hop when !b.solidNear:
        l.hop = hopTime;
      case UnstuckAction.hop || UnstuckAction.reappear:
        b.teleport(_freeNear(l, me));
        l.route.reset();
        l.fade = 0;
        return;
      case UnstuckAction.detour || UnstuckAction.none:
        break;
    }
    if (swims) {
      b.desiredVelocity.setFrom(d > 1e-6 ? to / d * speed : vm.Vector3.zero());
    } else if (stopped) {
      b.desiredVelocity.setZero();
    } else if (routeDir != null && l.route.detouring) {
      b.desiredVelocity.setFrom(routeDir * speed);
    } else {
      b.desiredVelocity.setFrom(l.unstuck.steer(to, up) * speed);
    }
    b.lookTarget = d < 3 ? me : null;
    b.gesture = BodyGesture.stand;
  }

  /// La alada que te acompaña en el aire (§17.13.1). Devuelve si se
  /// encargó del paso (vuela, despega o baja a aterrizar).
  bool _flyCompanion(
    _Live l,
    vm.Vector3 me,
    vm.Vector3 post,
    double playerSpeed,
  ) {
    final b = l.body;
    final w = game.flightWorld;
    double alt(vm.Vector3 p) => p.length - w.surfaceRadius(p.normalized());
    // Parado sobre algo (una casa, un árbol) no cuenta como volar.
    final playerAlt = game.localState.active.isGrounded ? 0.0 : alt(me);
    final toPost = post.distanceTo(b.center);
    // Los vuelos cortos: cerca y tranquila, de vez en cuando.
    if (l.stretchAt < 0) {
      l.stretchAt = _clock +
          CompanionFlight.nextStretch(
            math.Random(l.genome.seed ^ _clock.floor()).nextDouble(),
          );
    }
    if (_clock >= l.stretchAt && toPost < 6 && playerSpeed < 1) {
      l.stretchUntil = _clock + CompanionFlight.stretchTime;
      l.stretchAt = -1;
    }
    final why = CompanionFlight.why(
      dist: toPost,
      playerAlt: playerAlt,
      goalOverWater: w.isWater(post.normalized()),
      heightGap: w.surfaceRadius(post.normalized()) -
          w.surfaceRadius(b.center.normalized()),
      stretching: _clock < l.stretchUntil,
      flying: b.airborne,
    );
    // La meta en el aire: su puesto a la altura que toca; contigo volando,
    // a tu costado y un poco atrás.
    final upP = post.normalized();
    final goal = upP *
        (w.surfaceRadius(upP) + CompanionFlight.goalHeight(why, playerAlt));
    if (why == CompanionLift.withYou) {
      final up = me.normalized();
      final fwd = game.localState.active.forward;
      final side = up.cross(fwd)..normalize();
      goal
        ..setFrom(me)
        ..addScaled(side, 1.6 + l.genome.size)
        ..addScaled(fwd, -1.2)
        ..addScaled(up, -0.5);
    } else if (why == CompanionLift.stretch) {
      // Un círculo corto sobre su puesto.
      final t = (l.stretchUntil - _clock) / CompanionFlight.stretchTime;
      final up = upP;
      final e = up.cross(vm.Vector3(0, 0, 1))..normalize();
      final f = up.cross(e)..normalize();
      final a = t * 2 * math.pi;
      goal.addScaled(e, math.cos(a) * 2.5);
      goal.addScaled(f, math.sin(a) * 2.5);
    }
    b.airborne = CreatureFlight.airborne(
      goalAlt: alt(goal),
      bodyAlt: alt(b.center),
      was: b.airborne,
    );
    if (!b.airborne) return false;
    l.unstuck.reset();
    final to = goal - b.center;
    final d = to.length;
    final speed = CompanionFlight.speed(l.genome.size, playerSpeed, d);
    b.desiredVelocity.setFrom(d > 1e-6 ? to / d * speed : vm.Vector3.zero());
    b.lookTarget = d < 3 ? me : null;
    b.gesture = BodyGesture.stand;
    return true;
  }

  /// Distancia hasta la que dejan estela en el agua (§18.4).
  static const touchRange = 40.0;

  /// Chapuzón al entrar al agua y estela al moverse en ella (§18.4), con
  /// su `WakeEmitter` (`water.md` §11.2). Corre con el suelo local
  /// (10 Hz), sin consultas nuevas al mundo.
  void _waterTouch(_Live l, double dist) {
    final b = l.body;
    final g = b.ground;
    if (dist > touchRange || g.waterHeight <= 0.02) {
      l.wake.reset();
      return;
    }
    final c = b.center;
    final above = g.heightOf(c.x, c.y, c.z) - g.waterHeight;
    final r = l.genome.size * 0.5;
    // Toca la superficie: el cuerpo cruza el plano del agua (las patas
    // de una que vadea cuentan; una nadadora honda, no).
    final touching = above < r + 0.3 && above > -(r + 0.3);
    vm.Vector3 surface(vm.Vector3 p) =>
        p - g.normal * (g.heightOf(p.x, p.y, p.z) - g.waterHeight);
    l.wake.step(
      0.1,
      c,
      touching ? 0 : above,
      touching,
      game.waterRipples,
      size: (l.genome.size * 1.2).clamp(0.3, 3.0),
      surface: surface,
    );
  }

  /// Montada: el cuerpo va debajo del jinete (§7.3). La física manda al
  /// jinete; el cuerpo procedural lo sigue con su propio andar.
  void _carry(_Live l) {
    final b = l.body;
    game
      ..creatureTouchdowns = b.planner?.touchdowns ?? 0
      ..creatureSize = l.genome.size;
    final a = game.localState.rider;
    final up = a.position.normalized();
    final seat = MountTuning.saddleHeight(l.genome);
    var target = a.position - up * seat;
    final fwd = a.forward - up * a.forward.dot(up);
    if (fwd.length2 > 1e-8) fwd.normalize();
    // Lo que va bajo el jinete es la silla, no el centro (§7.3.6): en la
    // serpiente, el cuello; así no queda muy atrás de la cabeza.
    final want = b.saddleSpine;
    // Nadando: la de agua va por la cabeza y con el cabeceo del jinete.
    // En tierra, como una de tierra: antes la serpiente de agua montada
    // en la orilla quedaba de nariz al suelo (el resorte la empujaba
    // abajo sin parar) y levantaba el lomo y la cola, que temblaban
    // (`criaturas.md` §7.3.8, dueño 0.5.4).
    final aquatic = l.genome.species.aquatic && b.rideInWater;
    // Por el aire (§4.3.4): volando con el jinete (§20.3) o planeando de
    // verdad (§17.13, §20.4; no en un salto), el cuerpo va en 3D con el
    // jinete y las patas quietas. Antes seguía por el suelo y se dibujaba
    // subido: se sacudía con cada loma de abajo.
    final flying =
        MountTuning.flies(l.genome.species) && a.mode == MotionMode.airborne;
    final gliding =
        MountTuning.glides(l.genome.species) && a.isFalling && !a.hop;
    final inAir = flying || gliding;
    if (inAir && !b.airborne) {
      b.liftOff(up * _riderAir(l));
    } else if (!inAir && b.airborne) {
      b.airborne = false;
    }
    final free = aquatic || inAir;
    // Por el aire se sigue también la altura: el lomo va justo bajo el
    // jinete (con la altura de montado, que mide hasta los pies, colgaba
    // una pata más abajo y el jinete flotaba).
    if (inAir) target = a.position - up * b.saddleRise(TravelerBody.saddleGap);
    // Las nadadoras, por la cabeza (§7.3.8, `CreatureBody.rideError`).
    final err = b.rideError(
      target,
      aquatic && a.forward.length2 > 1e-8 ? a.forward.normalized() : fwd,
    );
    if (!free) err.sub(up * err.dot(up));
    // Lejos (más de 3 u), se la salta bajo el jinete. Las de patas, solo
    // en planta: en un salto el cuerpo sigue en el suelo y se dibuja
    // subido en `_seatRider`; saltarla al aire la dibujaba el doble de
    // alto. Planeando va en el aire de verdad (§4.3.4).
    final gap = target - want;
    if (!free) gap.sub(up * gap.dot(up));
    if (gap.length > 3) {
      b.teleport(b.center + gap);
      return;
    }
    // Pegando montada (`combate.md` §9.1): el cuerpo se adelanta y la
    // cabeza baja al golpe; el jinete va con el lomo.
    final hit = _strike?.pose(l.genome.size);
    if (hit != null) err.addScaled(fwd, hit.surge);
    final v = a.velocity.clone();
    if (!free) v.sub(up * v.dot(up));
    b.desiredVelocity.setFrom(v + err * 6);
    // Mira hacia donde mira el jinete, no hacia donde la lleva el resorte
    // (§7.3.8): si se pasa al frenar, corrige de lado o hacia atrás sin
    // dar media vuelta («empieza a girar de la nada»).
    // Las de agua, con el cabeceo del jinete (bucean); las demás, en
    // planta. Sin esto, quieta, la nadadora giraba hacia el resorte y,
    // con la silla en el cuello, daba vueltas en el lugar.
    b
      ..ridden = true
      ..faceTarget = b.center + (aquatic ? a.forward : fwd) * 10;
    b.lookTarget = b.headPosition + fwd * 5 + wildRide._gaze(fwd, up);
    if (hit != null) b.lookTarget!.addScaled(up, -hit.dip * 5);
    b.gesture = BodyGesture.stand;
    // Planeando, alas (o membrana, o vela) abiertas (§17.13, §20.4); con
    // Espacio se cierran. Volando, baten con el aletazo y planean
    // abiertas entre uno y otro (§20.3); la fuerza del batido sigue al
    // empuje del aletazo (§17.13.1).
    final wings = MountTuning.abilities(l.genome);
    b.flapDrive = flying ? (a.lift / wings!.flapLift).clamp(0.0, 1.0) : -1;
    b.gliding = flying
        ? a.lift < 0.3 * wings!.flapLift
        : gliding && !a.wingsShut;
    // El rebote de los pasos ya va en la silla (§7.3.1).
    game.creatureBob = 0;
  }

  // Sin basura por cuadro.
  final vm.Vector3 _seatP = vm.Vector3.zero(),
      _seatUp = vm.Vector3.zero(),
      _seatFwd = vm.Vector3.zero();

  /// Cuánto se endereza el jinete planeando (rad).
  static const glideSitUp = 0.65;

  /// Cuánto va el jinete sobre su altura de montado en el suelo (u).
  double _riderAir(_Live l) {
    final p = game.localState.rider.position;
    return math.max(
      0.0,
      p.length -
          (game.flightWorld.surfaceRadius(p.normalized()) +
              MountTuning.saddleHeight(l.genome)),
    );
  }

  /// El jinete en la silla real (§7.3.1). Si el jinete va por el aire
  /// (saltó, §7.3.2), primero sube a la montura con él. Luego se mide el
  /// lomo en los marcos dibujados y se le pasa al juego cuánto correr al
  /// jinete, con el cabeceo y el alabeo del lomo.
  void _seatRider(_Live l, double dt) {
    final b = l.body;
    final f = l.shown;
    final rider = game.localState.rider;
    final up = rider.position.normalized();
    final air = _riderAir(l);
    // El cuerpo acomoda las patas del salto (§4.3.2) el próximo paso.
    // Planeando ya va en el aire (§4.3.4): no se sube otra vez.
    final drawn = l.genome.species.aquatic || b.airborne;
    b.lift = drawn ? 0 : air;
    if (air > 0.005 && !drawn) {
      for (var o = 0; o + 2 < f.length; o += 12) {
        f[o] += up.x * air;
        f[o + 1] += up.y * air;
        f[o + 2] += up.z * air;
      }
    }
    // Por el aire, el cuerpo dibujado va justo bajo el jinete dibujado
    // (§20.9.6, `seatFramesAt`): picando a 25 FPS la silla quedaba a más de
    // 0,6 × tamaño y el jinete flotaba.
    if (b.airborne && !l.genome.species.aquatic) {
      b.seatFramesAt(
        f,
        game.riderDrawBase,
        gap: TravelerBody.saddleGap,
        most: 1.5 * l.genome.size,
      );
    } else {
      b.fadeSeatFrames(f, dt);
    }
    b.saddleFrom(f, _seatP, _seatUp, _seatFwd, gap: TravelerBody.saddleGap);
    final shift = _seatP - game.riderDrawBase;
    final most = 0.6 * l.genome.size;
    if (shift.length > most) shift.scale(most / shift.length);
    game.creatureSeatShift.setFrom(shift);
    // Cabeceo del lomo (+ nariz arriba) y alabeo, respecto del suelo.
    final fwdFlat = _seatFwd - up * _seatFwd.dot(up);
    game.creatureSeatPitch = math.atan2(
      _seatFwd.dot(up),
      math.max(1e-6, fwdFlat.length),
    );
    // Por el aire, el lomo va a nivel y el cuello queda delante: agachado
    // como en el ave, el jinete se le metía adentro. Se sienta más
    // derecho a medida que sale al aire (§4.3.4).
    // Volando, aleteando o no, igual (§4.3.4, `airAmount`).
    game.creatureSeatPitch += glideSitUp * b.airAmount;
    final right = up.cross(_seatFwd)..normalize();
    game.creatureSeatBank = math.asin(_seatUp.dot(right).clamp(-1.0, 1.0));
    game.creatureSeatBank += wildRide._lean;
    // El golpe montado se siente en la silla (§9.1).
    if (_strike?.pose(l.genome.size) case final hit?) {
      game.creatureSeatPitch -= hit.pitch;
      game.creatureBob = hit.bob;
    }
    game.creatureGirth = b.saddleGirth;
    game.creatureSection = b.rideSection;
    // Lo alto de la cabeza: en 1.ª la vista pasa por encima (§7.3.3).
    (game.creatureHeadTop ??= vm.Vector3.zero())
      ..setFrom(b.headPosition)
      ..addScaled(up, b.headRadius);
  }

  /// El medio ancho de [l] para el camino (§7.2.3), caderas incluidas.
  static double _halfWidth(_Live l) => l.body.halfWidth;

  /// Si [l], de pie en el suelo [g], tocaría algo sólido: a la altura de
  /// las patas y a la del lomo, con [share] de su medio ancho (§7.2.3:
  /// el camino prueba 0,6; dónde aparecer, el entero).
  bool _bodyBlocked(_Live l, vm.Vector3 g, {double share = 1}) {
    final up = g.normalized();
    final w = _halfWidth(l);
    final r = w * share;
    final back = math.max(w + 0.05, l.genome.legLength * 0.85);
    return _solidAt(g + up * (r + 0.02), r) != null ||
        _solidAt(g + up * back, r) != null;
  }

  /// Un paso del camino de [l] a [goal] (§7.2.3): la dirección, o null
  /// (sin camino o derecho).
  vm.Vector3? _routeStep(_Live l, vm.Vector3 goal, vm.Vector3 up, double dt) {
    final w = _halfWidth(l);
    final world = _world!;
    return l.route.steer(
      dt,
      from: l.body.center,
      goal: goal,
      up: up,
      cell: w.clamp(0.25, 0.6),
      blocked: (g) => _bodyBlocked(l, g, share: SolidRoute.widthShare),
      ground: world.groundPoint,
    );
  }

  /// Dónde aparece [l] a tu lado (§7.2.3): el primer lugar libre a 2 u
  /// de [me] (8 direcciones); si no hay, el de siempre.
  vm.Vector3 _freeNear(_Live l, vm.Vector3 me) {
    final up = me.normalized();
    var t = up.cross(vm.Vector3(0, 1, 0));
    if (t.length2 < 1e-6) t = up.cross(vm.Vector3(1, 0, 0));
    t.normalize();
    final s = up.cross(t)..normalize();
    for (var k = 0; k < 8; k++) {
      final a = k * math.pi / 4;
      final g = _world!.groundPoint(
        me + (t * math.cos(a) + s * math.sin(a)) * 2,
      );
      if (!_bodyBlocked(l, g)) return g;
    }
    return _groundNear(me, 2);
  }

  vm.Vector3 _groundNear(vm.Vector3 me, double off) {
    final up = me.normalized();
    var t = up.cross(vm.Vector3(0, 1, 0));
    if (t.length2 < 1e-6) t = up.cross(vm.Vector3(1, 0, 0));
    t.normalize();
    return _world!.groundPoint(me + t * off);
  }

  // ── HUD ─────────────────────────────────────────────────────────────

  /// Círculo de confianza (§6.1): sobre las cercanas mientras vas con
  /// calma, con «Mantén H» al llegar a 100.
  List<NameTag> _tags() {
    final me = game.localState.rider.position;
    final out = <NameTag>[...?extraTags?.call()];
    _hearts.clear();
    // «E Montar» ya no flota sobre la compañera: va en el aviso del
    // objetivo único, bajo la mira (`recursos.md` §5.1).
    if (wildRide._birdHearts() case final h?) _hearts.add(h);
    final held = wildRide._pal;
    for (final l in [..._live.values, ?held]) {
      if (l.leaving || l.fade < 0.5) continue;
      // Las de un duelo no se doman: sin pista encima.
      if (l.key.startsWith('duelo:')) continue;
      final d = l.body.center.distanceTo(me);
      final subdued = _subdued(l);
      // Cerca y en calma, aunque aún no confíe: la pista (§6.1.1).
      final near =
          _gapTo(l, me) < TrustRules.calmRadius &&
          l.brain.state != BrainState.flee &&
          l.brain.state != BrainState.warn;
      if (d > TrustRules.showRadius ||
          (l.trust.value <= 0 && !subdued && !near)) {
        continue;
      }
      final up = l.body.center.normalized();
      final top = l.body.headPosition + up * (l.genome.size * 0.6 + 0.2);
      // 0 cerca – 1 a 12 u (se apaga hasta 40 %). Antes iba la distancia
      // en u: a > 1,7 u no se veía (§6.1.1).
      final far = (d / TrustRules.showRadius).clamp(0.0, 1.0);
      // Corazones dibujados y grandes (§17.10.2), con lo que puedes hacer
      // en grande encima; rendida, «absorber» (§17.3).
      final label = identical(l, held)
          ? null
          : subdued && !l.trust.ready
          ? '✦ Mantén H: absorber'
          : (l.trust.ready
              ? (wildRide._wants(l) ? 'E: súbete y aguanta' : 'Mantén H')
              : (near ? _tameHint(l) : null));
      _hearts.add((
        at: top,
        hearts: l.trust.hearts,
        progress: l.trust.heartProgress,
        pulse: l.pulse.t(_clock),
        which: l.pulse.which,
        far: far,
        loved: _clock < l.lovedUntil ? (l.lovedUntil - _clock) / 1.8 : 0,
        hint: label,
        // Si se monta, debajo de los corazones (§19.4).
        ride: identical(l, held) ? null : Codex.rideLabel(l.genome.species),
      ));
    }
    return out;
  }

  /// Los corazones grandes del último [_tags] (`criaturas.md` §17.10.2).
  final List<HeartTag> _hearts = [];
  List<HeartTag> _heartTags() => List.of(_hearts);

  /// Cómo se gana su confianza (§6.1.1): en el agua no hay agacharse.
  /// La comida: la que le gusta si ya la sabes; la rara, «su comida» (la
  /// pista está en el Códice, §17.12).
  String _tameHint(_Live l) {
    final s = l.genome.species;
    final wet = s.aquatic || game.localState.rider.inWater;
    final known = codex.entry(s.number).favoriteKnown;
    final food = known && TameDiet.mealFor(s) != null
        ? TameDiet.mealFor(s)!
        : known
        ? TameDiet.favoriteLabel(s).toLowerCase()
        : TameDiet.isRare(s)
            ? 'su comida (pista en el Códice)'
            : (wet ? 'pez' : 'bayas o pez');
    return wet
        ? 'Nada despacio a su lado · $food en la mano y clic'
        : 'Agáchate (C) cerca · $food en la mano y clic';
  }

  void _say(String line, {String? detail}) {
    hud.value = (line: line, detail: detail);
    _hudUntil = _clock + 3.5;
  }

  static String _num(int n) => n.toString().padLeft(3, '0');

  /// 0 de día, 1 de noche (con el crepúsculo en el medio).
  static double _nightness(double hour) {
    // Sale el sol ~6, se pone ~19.
    if (hour >= 7 && hour <= 18) return 0;
    if (hour >= 20 || hour <= 5) return 1;
    if (hour < 7) return (7 - hour) / 2;
    return (hour - 18) / 2;
  }
}
