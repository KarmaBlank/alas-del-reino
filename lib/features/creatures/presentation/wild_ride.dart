part of 'creature_controller.dart';

/// La doma ganada (`doma_ganada.md`): la salvaje te lleva a donde quiere y
/// tú aguantas encima. La criatura pasa a ser «la montada» mientras dura:
/// la misma silla, física y cámara que cualquier montura.
class WildRide {
  WildRide._(this._c);

  final CreatureController _c;
  WildRun? _run;
  _Live? _pal;
  bool _bird = false;
  vm.Vector3? _was;
  BuckPhase _phase = BuckPhase.rest;
  Object? _guest;

  /// Los tirones que ya se explicaron.
  final Set<Buck> _taught = {};

  /// Aguantando ahora (o subiendo al ave).
  bool get on => _pal != null || _bird;

  /// La clave de la salvaje montada (null: ninguna, o el ave).
  String? get key => _pal?.key;

  /// Para las fotos: cómo va.
  HoldOn? get hold => _run?.hold;
  WildRun? get run => _run;

  /// Solo fotos viejas: con 3 corazones y H ya es tuya, sin prueba.
  static bool off = false;

  /// Cómo vuela cada linaje en su prueba (`progreso_doma.md` §7).
  static ({double difficulty, BuckStyle style, double top}) flightOf(
    BirdLineage l,
  ) => switch (l) {
    BirdLineage.hamsa => (
      difficulty: 0.2,
      style: const BuckStyle(stops: 0.12),
      top: 7,
    ),
    BirdLineage.phoenix => (
      difficulty: 0.35,
      style: const BuckStyle(pull: 1.4, rest: 1.3),
      top: 25,
    ),
    BirdLineage.adarna => (
      difficulty: 0.45,
      style: const BuckStyle(pull: 0.65, rest: 0.6),
      top: 20,
    ),
    BirdLineage.garuda => (
      difficulty: 0.6,
      style: const BuckStyle(stops: 0.5),
      top: 35,
    ),
  };

  /// Las riendas que llevas (0–3) y las que pide la de ahora.
  int _have = 0;

  /// Lo más alto que sube esta (u), sin contar las nubes.
  double _top = 25;
  ReinsView? _reins;

  int _missing(int need) {
    _have = Reins.best(_c.carried ?? (_) => 0);
    return Reins.missing(_have, need);
  }

  /// Se gana montándola: con 3 corazones, adulta y montable. La vencida
  /// no: ya te la ganaste (§1).
  bool _wants(_Live l) =>
      !off &&
      l.trust.ready &&
      !_c._subdued(l) &&
      !on &&
      !_c._riding &&
      !_c.game.birdBusy &&
      l.drive == null &&
      l.genome.rideable &&
      l.genome.species.mount != MountKind.air &&
      MountTuning.forGenome(l.genome) != null;

  Iterable<InteractOffer> _offers() sync* {
    if (on || _c._riding || _c.game.localState.mounted) return;
    final me = _c.game.localState.rider.position;
    for (final l in _c._live.values) {
      if (l.leaving || l.fade < 0.5 || !_wants(l)) continue;
      final sp = l.body.spine;
      final (i, gap) = MountPickup.nearestLink(sp.pos, sp.radii, me);
      if (gap > TrustRules.bondReach) continue;
      yield InteractOffer(
        key: 'súbete:${l.key}',
        point: vm.Vector3(sp.pos[i * 3], sp.pos[i * 3 + 1], sp.pos[i * 3 + 2]),
        radius: sp.radii[i],
        reach: TrustRules.bondReach,
        label: 'E  Súbete',
        name: l.genome.species.name,
        act: () {
          _start(l);
          return true;
        },
      );
    }
  }

  void _start(_Live l) {
    if (!_wants(l)) return;
    // Una sola afuera: la que tenías se guarda.
    _c._retireCompanion();
    _c.party.outIndex = null;
    _c._live.remove(l.key);
    _pal = l;
    _guest = l.net;
    l
      ..net = null
      ..petUntil = 0
      ..backOffUntil = 0
      ..body.surfaceSwim = true;
    _c._companion = l;
    _c._mount(l);
    _begin(
      HoldOn(
        seed: l.genome.seed,
        difficulty: HoldOn.difficultyOf(
          size: l.genome.size,
          picky: TameDiet.isRare(l.genome.species),
          flies: MountTuning.flies(l.genome.species),
        ),
        missing: _missing(Reins.needed(l.genome.species)),
      ),
      swims: l.genome.species.mount == MountKind.water,
      takeOffAt: MountTuning.flies(l.genome.species) ? 0.4 : null,
      seed: l.genome.seed,
    );
  }

  /// El ave del inicio, ya con sus bayas (§5).
  void startBird() {
    if (on || _c._riding || !_c.game.tryWildBird()) return;
    if (_c._companion != null) {
      _c._retireCompanion();
      _c.party.outIndex = null;
    }
    _bird = true;
    final genome = _c.game.localState.bird.genome, seed = genome.seed;
    final f = flightOf(genome.lineage);
    _begin(
      HoldOn(
        seed: seed,
        difficulty: f.difficulty,
        style: f.style,
        missing: _missing(Reins.forBird),
      ),
      top: f.top,
      takeOffAt: 0,
      seed: seed,
    );
  }

  void _begin(
    HoldOn hold, {
    bool swims = false,
    double? takeOffAt,
    double top = 25,
    required int seed,
  }) {
    final r = _c.game.localState.rider;
    final up = r.position.normalized();
    final f = r.forward - up * r.forward.dot(up);
    _run = WildRun(
      hold: hold,
      position: r.position,
      forward: f.length2 < 1e-8 ? r.forward : (f..normalize()),
      swims: swims,
      takeOffAt: takeOffAt,
      top: top,
      seed: seed,
    );
    _top = top;
    _was = null;
    _phase = BuckPhase.rest;
    _c.game
      ..wildHelm = _helm
      ..wildGrip = 1;
    _c._say(
      '¡Aguanta!',
      detail: 'Mira hacia dónde tira e inclínate con ella · E te suelta',
    );
  }

  FlightInput _helm(FlightInput input, double dt) {
    final run = _run, game = _c.game;
    if (run == null) return input;
    final s = game.localState;
    // Subiendo al lomo todavía.
    if (_bird && !s.mounted) return FlightInput(walk: vm.Vector3.zero());
    final a = s.active, w = game.flightWorld;
    final up = a.position.normalized();
    final now = a.forward - up * a.forward.dot(up);
    if (now.length2 > 1e-8) {
      now.normalize();
      // La vista gira con ella (§3): la izquierda siempre es la izquierda.
      final was = _was;
      if (was != null) {
        game.turnView(math.atan2(up.cross(was).dot(now), was.dot(now)));
      }
      _was = now;
    }
    final kind = _pal?.genome.species.mount;
    final r0 = w.surfaceRadius(up);
    bool free(vm.Vector3 h) {
      final d = (a.position + h * WildRun.ahead).normalized();
      final wet = w.isWater(d);
      if (kind == MountKind.water) return wet;
      if (kind == MountKind.amphibious && wet) return true;
      return !wet && (w.surfaceRadius(d) - r0).abs() < WildRun.ahead;
    }

    // Bajo las nubes siempre que el suelo lo deje.
    final clouds = game.cloudField;
    if (clouds != null) {
      run.top = math.min(_top, math.max(5, clouds.innerRadius - 8 - r0));
    }
    final out = run.step(
      dt,
      input,
      position: a.position,
      forward: a.forward,
      free: free,
      altitude: a.position.length - r0,
      airborne: a.mode == MotionMode.airborne,
      aloft: a.isFalling,
    );
    game
      ..wildGrip = run.hold.grip
      ..wildSlipping = run.hold.slipping;
    return out;
  }

  /// Cada cuadro: avisa los tirones y termina la prueba.
  void _frame() {
    final run = _run;
    if (!on || run == null) return;
    final s = _c.game.localState;
    // Algo te bajó (te quedaste sin vida, cambió el mundo).
    if (_bird ? !(s.mounted || s.mounting) : !_c._riding) {
      _finish(tamed: false, quiet: true);
      return;
    }
    final h = run.hold;
    _pal?.trust.value = TrustRules.tameAt + (100 - TrustRules.tameAt) * h.calm;
    final pal = _pal;
    if (pal != null && pal.pulse.update(pal.trust.hearts, _c._clock)) {
      GameSounds.play(const SfxEvent(SfxKind.heartUp));
    }
    if (h.phase != _phase) {
      _phase = h.phase;
      final b = h.buck;
      if (_phase == BuckPhase.tell &&
          b != null &&
          (_taught.add(b) || _c.game.cloudInside > 0.05)) {
        _c._say(switch (b) {
          Buck.left => 'Dobla a la izquierda: inclínate con A',
          Buck.right => 'Dobla a la derecha: inclínate con D',
          Buck.stop when run.swims => 'Se hunde: échate atrás con S',
          Buck.stop when s.active.mode == MotionMode.airborne =>
            'Pica: échate atrás con S',
          Buck.stop => 'Frena y corcovea: échate atrás con S',
        });
      }
      if (_phase == BuckPhase.pull) GameSounds.combat(SfxKind.whoosh, gain: 1);
    }
    if (h.result == HoldResult.tamed) {
      _finish(tamed: true);
    } else if (run.thrown) {
      _finish(tamed: false, thrown: !_letGo);
    }
  }

  /// La mano [i] (0 izquierda, 1 derecha). En primera persona no se ven
  /// montado: las riendas entran por abajo de la vista, por encima del
  /// cuello, como si las sostuvieras.
  vm.Vector3 _reinHand(int i) {
    final game = _c.game;
    if (game.firstPersonAmount > 0.5) {
      final m = game.cameraNode.globalTransform;
      vm.Vector3 axis(int c) =>
          vm.Vector3(m[c], m[c + 1], m[c + 2])..normalize();
      final up = game.localState.rider.position.normalized();
      final look = axis(8);
      final right = up.cross(look)..normalize();
      return game.cameraPosition +
          look * 0.42 -
          axis(4) * 0.27 +
          right * (i == 0 ? -0.13 : 0.13);
    }
    return _c.handAt?.call(1 - i) ?? game.localState.rider.position;
  }

  /// Las riendas en tus manos, ya dibujado el cuadro.
  void drawReins(double dt) {
    final h = _run?.hold;
    if (!on || h == null || _have == 0) {
      _reins?.hide();
      return;
    }
    final game = _c.game, l = _pal;
    final up = game.localState.rider.position.normalized();
    final vm.Vector3 head, fwd;
    double wide;
    if (l != null) {
      final f = l.shown;
      head = vm.Vector3(f[0], f[1], f[2]);
      fwd = l.body.forward;
      wide = l.body.headRadius * 0.9;
    } else {
      final b = game.localState.bird.body;
      fwd = b.forward;
      head = game.birdHeadTop(up) - up * 0.12;
      wide = 0.07;
    }
    final side = up.cross(fwd);
    if (side.length2 < 1e-9) return;
    side
      ..normalize()
      ..scale(wide);
    (_reins ??= ReinsView(game.scene)).show(
      level: _have,
      hand: _reinHand,
      eye: game.cameraPosition,
      head: head,
      side: side,
      up: up,
      taut: h.phase == BuckPhase.pull ? 1 : 0.35,
    );
  }

  bool _letGo = false;

  /// E: soltarte a propósito. En el aire baja primero (§2). False si no
  /// aguantas a ninguna.
  bool letGo() {
    final h = _run?.hold;
    if (!on || h == null) return false;
    _letGo = true;
    h.grip = 0;
    return true;
  }

  void _cancel() {
    if (on) _finish(tamed: false, quiet: true);
  }

  void _finish({required bool tamed, bool thrown = false, bool quiet = false}) {
    final game = _c.game, l = _pal, bird = _bird;
    // Se te resbalaron por falta de riendas: no fue culpa tuya (§3).
    final slipped = thrown && (_run?.hold.missing ?? 0) > 0;
    _run = null;
    _pal = null;
    _bird = false;
    _letGo = false;
    game
      ..wildHelm = null
      ..wildGrip = null
      ..wildSlipping = false;
    if (bird) {
      if (!quiet) game.endWildBird(tamed: tamed, thrown: thrown);
      if (tamed) {
        _c._say('¡El ave es tuya!', detail: 'Ya vuelas tú · X la llama');
        _c.onBirdTamed?.call();
      } else if (!quiet) {
        _c._say(
          thrown ? 'Te tiró' : 'Te soltaste',
          detail: slipped
              ? _slipped
              : 'Vuelve a su nido: llévale otras ${Ride.tameBerries} bayas',
        );
        if (slipped) _c.onBirdSlip?.call();
      }
      return;
    }
    if (l == null) return;
    if (tamed) {
      _keep(l);
      return;
    }
    if (_c._riding) _c._dismount();
    if (identical(_c._companion, l)) _c._companion = null;
    l
      ..net = _guest as _NetTarget?
      ..trust.value = TrustRules.tameAt - (slipped ? 0 : Hearts.each)
      ..trust.follow = 0
      ..brain.state = BrainState.flee;
    if (_c._live.containsKey(l.key)) {
      l.leaving = true;
      _c._live['${l.key}-se-va'] = l;
    } else {
      _c._live[l.key] = l;
    }
    if (quiet) return;
    if (thrown) {
      game.tumble();
      GameSounds.combat(SfxKind.thump, gain: 1);
    }
    _c._say(
      thrown ? '${l.genome.species.name} te tiró' : 'Te soltaste',
      detail: slipped ? _slipped : 'Dale de comer y prueba otra vez',
    );
  }

  static const _slipped =
      'Se te resbalan las manos: con mejores riendas la aguantas';

  /// La aguantaste: es tuya y sigues montado.
  void _keep(_Live l) {
    final c = _c, s = l.genome.species;
    final milestone = c.codex.markBonded(s.number);
    final mine = Companion(genome: l.genome, name: s.name, bond: BondRules.start);
    c.party.add(mine);
    c._tamed.add(l.key);
    l.trust.follow = 0;
    final i = c.party.party.indexOf(mine);
    if (i >= 0) {
      if (!c.party.choose(i, c._terrainAt(l.body.center))) c.party.outIndex = i;
    } else {
      // Sin lugar en el grupo: se va al establo.
      c._dismount();
      c._magicOf(l, absorb: true);
      c._retireCompanion();
    }
    c._saveNow();
    c._say(
      '¡${s.name} es tuya!',
      detail: milestone != null
          ? '¡$milestone especies vinculadas en el Códice!'
          : i >= 0
          ? 'Ahora la llevas tú · E baja · V la guarda'
          : 'Tu grupo está lleno: te espera en el establo',
    );
    c.researchTask(s.number, CodexTask.bond);
  }

  /// Hacia dónde gira la cabeza al avisar y al tirar (§2).
  vm.Vector3 _gaze(vm.Vector3 fwd, vm.Vector3 up) => switch (_run?.hold.buck) {
    Buck.left => up.cross(fwd) * -6,
    Buck.right => up.cross(fwd) * 6,
    Buck.stop => up * -4,
    null => vm.Vector3.zero(),
  };

  /// Cuánto se inclina el viajero con tus teclas (rad).
  double get _lean => 0.4 * (_run?.lean ?? 0);

  /// Los corazones del ave del inicio mientras se calma.
  HeartTag? _birdHearts() {
    final h = _run?.hold;
    if (!_bird || h == null) return null;
    final b = _c.game.localState.bird.body;
    final v = TrustRules.tameAt + (100 - TrustRules.tameAt) * h.calm;
    return (
      at: b.position + b.up * 1.1 + b.forward * 0.8,
      hearts: Hearts.of(v),
      progress: Hearts.progress(v),
      pulse: 0,
      which: -1,
      far: 0,
      loved: 0,
      hint: null,
      ride: null,
    );
  }
}
