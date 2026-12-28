part of 'creature_controller.dart';

/// Cómo mueve el combate a una criatura en la pelea (`combate.md` §6):
/// a dónde ir, a qué mirar y con qué gesto. Mientras hay una, no piensa.
class CombatDrive {
  CombatDrive({
    required this.goal,
    this.look,
    this.gesture = BodyGesture.stand,
    this.speed = 3,
  });
  final vm.Vector3 goal;
  vm.Vector3? look;

  /// A quién encara el cuerpo aunque camine de lado (`combate.md` §4.6.1).
  vm.Vector3? face;
  BodyGesture gesture;

  /// Rapidez máxima (u/s).
  double speed;

  /// Se lanza a golpear (`combate.md` §18.8): acelera fuerte y no frena
  /// al acercarse, así llega de verdad en el tiempo del golpe.
  bool dash = false;
}

/// La meta de una criatura que manda otra PC (la sala, `combate.md` §10).
class _NetTarget {
  final vm.Vector3 position = vm.Vector3.zero();
  double heading = 0, speed = 0, received = 0;
  int brainState = 0;
}

/// Una criatura que puede ser blanco de un desafío o una nocturna.
typedef WildRef = ({String key, vm.Vector3 position, CreatureGenome genome});

/// El enganche del combate y de la sala con las criaturas (`combate.md`
/// §2, §6, §9 y §10). Solo pide y mueve; las reglas viven en `combat/`.
extension CreatureLink on CreatureController {
  static const companionKey = 'compañera';

  _Live? _find(String key) {
    if (key == companionKey) return _companion;
    if (key.startsWith('r:')) {
      return _remoteCompanions[int.tryParse(key.substring(2)) ?? -1];
    }
    return _live[key];
  }

  /// El genoma, el centro y la cabeza de una criatura (null si no está).
  CreatureGenome? genomeOf(String key) => _find(key)?.genome;

  /// La clave de la salvaje de práctica (`combate.md` §4.8).
  static const practiceKey = 'practica:0';

  /// Hace aparecer la salvaje de práctica en el suelo bajo [at] (la de
  /// tierra que más sale ahí). Reemplaza a la anterior. Devuelve su clave
  /// o null si todavía no hay mundo.
  String? spawnPractice(vm.Vector3 at, {bool flier = false}) {
    final world = _world;
    if (world == null) return null;
    final ground = world.groundPoint(at);
    // Volando, la voladora de práctica (`combate.md` §18.19), en el aire.
    final species = flier
        ? SpawnTable.practiceFlier()
        : SpawnTable.practiceSpecies(
            world.habitatAt(ground),
            world.cultureAt(ground),
          );
    if (species == null) return null;
    _live.remove(practiceKey)?.model?.dispose();
    final seed = DateTime.now().microsecondsSinceEpoch & 0x7fffffff;
    // Tamaño mediano (`combate.md` §18.2): si sale grande, más joven.
    final natural = CreatureGenome(species, seed).size;
    final growth = natural > 1.3 ? 1.1 / natural : 1.0;
    _live[practiceKey] = _makeLive(
      practiceKey,
      CreatureGenome(species, seed, growth: growth),
      ground,
      reduced: false,
    );
    if (flier) {
      _live[practiceKey]!.body
        ..teleport(at)
        ..airborne = true;
    }
    return practiceKey;
  }
  vm.Vector3? centerOf(String key) => _find(key)?.body.center;
  vm.Vector3? headOf(String key) => _find(key)?.body.headPosition;

  /// Radio de la cabeza de [key] (para que no se atraviese, `combate.md`
  /// §18.10).
  double? headRadiusOf(String key) => _find(key)?.body.headRadius;

  /// Las esferas del cuerpo de [key] para el contacto (`combate.md`
  /// §18.12); null si no tiene cuerpo cargado.
  List<(JointKind, vm.Vector3, double)>? partsOf(String key) =>
      _find(key)?.body.hitSpheres();

  /// Si está viva en la escena y no se está yendo.
  bool present(String key) {
    final l = _find(key);
    return l != null && !l.leaving;
  }

  /// Rapidez al correr de una criatura (para las nocturnas).
  double runSpeedOf(String key) => _find(key)?.brain.runSpeed ?? 3;

  /// Si [key] puede volar (`combate.md` §18.19).
  bool fliesOf(String key) {
    final l = _find(key);
    return l != null && CreatureFlight.canFly(l.genome.species);
  }

  /// Rapidez en el aire de [key] (u/s; la de correr si no vuela).
  double flySpeedOf(String key) {
    final l = _find(key);
    if (l == null) return 3;
    return CreatureFlight.canFly(l.genome.species)
        ? CreatureFlight.speed(l.genome.size)
        : l.brain.runSpeed;
  }

  /// Si [key] va volando ahora.
  bool airborneOf(String key) => _find(key)?.body.airborne ?? false;

  /// La territorial con alas más cercana a [me], a menos de [range] u,
  /// que puede salir a perseguirte en el aire (`combate.md` §18.19): ni
  /// la compañera, ni una que ya mueve una pelea, ni una que se va;
  /// [skip], las que ya pelearon hace poco.
  String? flierToChase(vm.Vector3 me, double range, {Set<String>? skip}) {
    String? best;
    var bestD = range;
    for (final l in _live.values) {
      if (identical(l, _companion) || l.leaving || l.drive != null) continue;
      if (l.fade < 1 || skip?.contains(l.key) == true) continue;
      if (l.genome.temperament != Temperament.territorial) continue;
      if (!CreatureFlight.canFly(l.genome.species)) continue;
      final d = l.body.center.distanceTo(me);
      if (d < bestD) {
        bestD = d;
        best = l.key;
      }
    }
    return best;
  }

  /// La salvaje que el jugador mira a menos de [range] (desafío, §2).
  String? aimedWild(vm.Vector3 eye, vm.Vector3 dir, double range) {
    String? best;
    var bestAlong = range;
    for (final l in _live.values) {
      if (l.leaving || l.fade < 0.5 || l.drive != null) continue;
      if (_clock < l.calmUntil || l.brain.state == BrainState.sleep) continue;
      final to = l.body.center - eye;
      final along = to.dot(dir);
      if (along <= 0 || along > bestAlong) continue;
      final off = (to - dir * along).length;
      if (off > l.genome.size * 0.8 + 1.0) continue;
      best = l.key;
      bestAlong = along;
    }
    return best;
  }

  /// Salvajes despiertas y sin calma a menos de [radius] de [p], que un
  /// golpe puede tocar (`combate.md` §2: dormida o en calma no abre pelea).
  List<WildRef> wildsNear(vm.Vector3 p, double radius) => [
    for (final l in _live.values)
      if (!l.leaving &&
          l.fade >= 0.5 &&
          _clock >= l.calmUntil &&
          l.brain.state != BrainState.sleep &&
          l.body.center.distanceTo(p) < radius + l.genome.size)
        (key: l.key, position: l.body.center, genome: l.genome),
  ];

  /// Las de su manada a menos de [radius] (entran con ella, §2).
  List<String> packOf(String key, double radius) {
    final l = _live[key];
    if (l == null || l.planId == null) return const [];
    return [
      for (final o in _live.values)
        if (!identical(o, l) &&
            o.planId == l.planId &&
            !o.leaving &&
            o.drive == null &&
            _clock >= o.calmUntil &&
            o.body.center.distanceTo(l.body.center) < radius)
          o.key,
    ];
  }

  /// La mueve el combate (null: vuelve a su vida).
  void drive(String key, CombatDrive? d) {
    final l = _find(key);
    if (l == null) return;
    l.drive = d;
    l.brainAcc = 0;
    if (d == null) {
      l.body
        ..desiredVelocity.setZero()
        ..faceTarget = null;
      if (key == companionKey) l.brain.state = BrainState.follow;
    }
  }

  /// Ventana de calma tras pelear (`criaturas.md` §6).
  void calm(String key, double seconds) {
    final l = _find(key);
    if (l == null) return;
    l.calmUntil = _clock + seconds;
    l.brain.state = BrainState.calm;
  }

  /// Tiene con qué pelear: compañera fuera o montado en una.
  bool get hasFighter =>
      _riding || (_companion != null && !_companion!.leaving);

  /// La compañera que está fuera (o montada).
  Companion? get companionOut => party.out;

  /// Si no hay ninguna fuera, saca la primera del grupo que pueda estar
  /// aquí (§3.3). Devuelve si hay una fuera.
  bool ensureCompanion() {
    if (hasFighter) return true;
    final here = _terrainAt(game.localState.rider.position);
    for (var i = 0; i < party.party.length; i++) {
      final c = party.party[i];
      if (!CompanionParty.canBeAt(c.species, here)) continue;
      party.outIndex = i;
      _spawnCompanion(c);
      return _companion != null;
    }
    return false;
  }

  /// Cambiar de compañera en la pelea (§4.3): guarda la de fuera y saca la
  /// siguiente del grupo que pueda estar aquí. Null si no hay otra.
  Companion? switchCompanion() {
    final n = party.party.length;
    if (n < 2) return null;
    final here = _terrainAt(game.localState.rider.position);
    final start = party.outIndex ?? 0;
    for (var k = 1; k < n; k++) {
      final i = (start + k) % n;
      final c = party.party[i];
      if (!CompanionParty.canBeAt(c.species, here)) continue;
      if (_riding) _dismount();
      final cur = _companion;
      if (cur != null) {
        cur.drive = null;
        cur.leaving = true;
      }
      _companion = null;
      party.outIndex = i;
      _spawnCompanion(c);
      return _companion == null ? null : c;
    }
    return null;
  }

  /// Nocturnas territoriales despiertas a menos de [radius] (§9) que te
  /// perciben (vista u oído, sin nada que tape: `criaturas.md` §5.2.1) y
  /// te tienen dentro de su territorio.
  List<WildRef> nightHunters(vm.Vector3 me, double radius) {
    final night = CreatureController._nightness(game.hour.value);
    final s = _sighting();
    return [
      for (final l in _live.values)
        if (!l.leaving &&
            l.drive == null &&
            _clock >= l.calmUntil &&
            l.genome.species.active == ActiveTime.night &&
            l.genome.temperament == Temperament.territorial &&
            l.body.center.distanceTo(me) < radius &&
            l.brain.inTerritory(me) &&
            CreatureBrain.perceives(
              _seenBy(l, s, night),
              l.body.center,
              l.body.forward,
              nightness: night,
            ))
          (key: l.key, position: l.body.center, genome: l.genome),
    ];
  }

  /// Si [p] está dentro del territorio de la criatura [key] (§5.2.1):
  /// fuera, una salvaje deja de seguirte. Sin esa criatura, false.
  bool inTerritory(String key, vm.Vector3 p) =>
      _find(key)?.brain.inTerritory(p) ?? false;

  /// Criaturas de un duelo (entrenadores, `aldeas_y_liga.md` §8).
  String spawnTemporary(String key, CreatureGenome g, vm.Vector3 at) {
    _live[key]?.model?.dispose();
    _live[key] = _makeLive(key, g, at, reduced: false);
    return key;
  }

  /// Se va con fundido.
  void dismiss(String key) => _find(key)?.leaving = true;

  /// Hondura del agua en [p] (0 en seco).
  double waterDepthAt(vm.Vector3 p) =>
      _world == null ? 0 : _world!.localGround(p).waterHeight;

  /// Guarda el grupo (tras subir de nivel).
  void saveParty() => _saveNow();

  /// Muestra un aviso en el HUD de criaturas.
  void say(String line, {String? detail}) => _say(line, detail: detail);

  // ── Mover desde fuera (combate y sala) ───────────────────────────────

  void _applyDrive(_Live l) {
    final d = l.drive!;
    final b = l.body;
    l.brainAcc = 0;
    final to = d.goal - b.center;
    final up = b.center.normalized();
    // Las de alas despegan si la meta está en el aire y aterrizan al
    // volver al suelo (`combate.md` §18.19); volando no se aplana.
    if (CreatureFlight.canFly(l.genome.species)) {
      final w = _world;
      if (w != null) {
        double alt(vm.Vector3 p) => p.length - w.groundPoint(p).length;
        b.airborne = CreatureFlight.airborne(
          goalAlt: alt(d.goal),
          bodyAlt: alt(b.center),
          was: b.airborne,
        );
      }
    }
    if (!l.genome.species.aquatic && !b.airborne) to.sub(up * to.dot(up));
    final dist = to.length;
    // Lanzada: arranca de golpe (la salvaje no la monta nadie).
    if (d.dash) {
      b.accelScale = CreatureBody.dashAccel;
    } else if (b.accelScale == CreatureBody.dashAccel) {
      b.accelScale = 1;
    }
    final speed = math.min(d.speed, dist * (d.dash ? 12 : 3));
    if (dist < 0.15) {
      b.desiredVelocity.setZero();
    } else {
      b.desiredVelocity
        ..setFrom(to)
        ..scale(speed / dist);
    }
    b.lookTarget = d.look;
    b.faceTarget = d.face;
    b.gesture = d.gesture;
  }

  /// Un golpe le llega (`combate.md` §4.6.1): la cabeza retrocede [peak]
  /// × su tamaño hacia [dir] (resorte) y la malla destella ([warm]: rojo
  /// cálido, el fuerte).
  void hitReaction(
    String key,
    vm.Vector3 dir,
    double peak, {
    bool warm = false,
    vm.Vector3? at,
  }) {
    final l = _find(key);
    if (l == null) return;
    l.body.recoil(dir, peak * l.genome.size, at: at);
    l
      ..flashTime = warm ? 0.1 : 0.08
      ..flashLeft = l.flashTime
      ..flashWarm = warm;
  }

  void _applyNet(_Live l) {
    final n = l.net!;
    final b = l.body;
    l.brainAcc = 0;
    final up = b.center.normalized();
    final (t, bi) = _basis(up);
    final dir = t * math.cos(n.heading) + bi * math.sin(n.heading);
    final ahead = math.min(0.5, math.max(0.0, _clock - n.received));
    final goal = n.position + dir * (n.speed * ahead);
    final to = goal - b.center;
    if (!l.genome.species.aquatic) to.sub(up * to.dot(up));
    final dist = to.length;
    if (dist > 6) {
      b.teleport(goal);
      return;
    }
    final v = dir * n.speed + to * 2;
    b.desiredVelocity.setFrom(v);
    b.lookTarget = b.headPosition + dir * 4;
    b.gesture = n.brainState == BrainState.sleep.index
        ? BodyGesture.sleep
        : BodyGesture.stand;
  }

  static (vm.Vector3, vm.Vector3) _basis(vm.Vector3 up) {
    var t = up.cross(vm.Vector3(0, 1, 0));
    if (t.length2 < 1e-6) t = up.cross(vm.Vector3(1, 0, 0));
    t.normalize();
    return (t, up.cross(t)..normalize());
  }

  static double _headingOf(vm.Vector3 up, vm.Vector3 fwd) {
    final (t, b) = _basis(up);
    return math.atan2(fwd.dot(b), fwd.dot(t));
  }

  // ── Sala: las salvajes del anfitrión (§10.1) ─────────────────────────

  /// Anfitrión: el estado de las salvajes cerca de algún jugador.
  /// [far]: también las de 150–400 u (se mandan a 1 Hz).
  List<WildEntry> exportWilds(
    vm.Vector3 origin,
    List<vm.Vector3> players, {
    required bool far,
  }) {
    final out = <WildEntry>[];
    for (final l in _live.values) {
      if (l.leaving) continue;
      var d = double.infinity;
      for (final p in players) {
        d = math.min(d, l.body.center.distanceTo(p));
      }
      if (d > 400 || (d > 150 && !far)) continue;
      final rel = l.body.center - origin;
      if (rel.x.abs() > 500 || rel.y.abs() > 500 || rel.z.abs() > 500) continue;
      final up = l.body.center.normalized();
      final v = l.body.velocity;
      out.add((
        key: l.key,
        species: l.genome.species.number,
        seed: l.genome.seed,
        state: WildCreatureState(
          id: l.key.hashCode,
          x: rel.x,
          y: rel.y,
          z: rel.z,
          heading: _headingOf(up, l.body.forward),
          speed: (v - up * v.dot(up)).length,
          brainState: l.brain.state.index,
          lookTarget: 0,
          topTrust: l.trust.value.round(),
          flags:
              (_clock < l.calmUntil ? WildFlags.calm : 0) |
              (l.brain.state == BrainState.sleep ? WildFlags.asleep : 0) |
              (l.genome.rare ? WildFlags.rare : 0),
        ),
      ));
    }
    return out;
  }

  /// Invitado: aplica lo que manda el anfitrión (crea las que faltan).
  void applyWilds(List<double> origin, List<WildEntry> list) {
    if (_world == null) return;
    final o = vm.Vector3(origin[0], origin[1], origin[2]);
    for (final w in list) {
      final s = w.state;
      final pos = o + vm.Vector3(s.x, s.y, s.z);
      var l = _live[w.key];
      if (l == null) {
        final sp = speciesByNumber(w.species);
        if (sp == null || _tamed.contains(w.key)) continue;
        if (wildRide.key == w.key) continue; // la estás montando
        l = _live[w.key] = _makeLive(
          w.key,
          CreatureGenome(sp, w.seed),
          pos,
          reduced: false,
        );
      }
      final n = l.net ??= _NetTarget();
      n.position.setFrom(pos);
      n
        ..heading = s.heading
        ..speed = s.speed
        ..brainState = s.brainState
        ..received = _clock;
      l.leaving = false;
      if (s.flags & WildFlags.calm != 0 && _clock >= l.calmUntil) {
        l.calmUntil = _clock + 30;
      }
    }
  }

  /// Las que el anfitrión ya no manda (3 s) se van con fundido.
  void _dropStaleNet() {
    for (final l in _live.values) {
      if (l.net != null && _clock - l.net!.received > 3 && l.drive == null) {
        l.leaving = true;
      }
    }
  }

  /// Al dejar de ser invitado: las salvajes vuelven a su cerebro (o se
  /// van, si eran del anfitrión).
  void endMirror() {
    mirrorWilds = false;
    for (final l in _live.values) {
      if (l.net != null) l.leaving = true;
    }
  }

  // ── Sala: compañeras de los demás (§10.1) ────────────────────────────

  /// Mi compañera para la sala (12 bytes).
  CompanionSnapshot companionSnapshot() {
    final c = _companion;
    final me = game.localState.rider.position;
    if (c == null || c.leaving) {
      return CompanionSnapshot(
        species: 0,
        seed: 0,
        mode: 0,
        dx: 0,
        dy: 0,
        dz: 0,
        heading: 0,
      );
    }
    final rel = c.body.center - me;
    return CompanionSnapshot(
      species: c.genome.species.number,
      seed: c.genome.seed,
      mode: _riding ? 2 : 1,
      dx: rel.x.clamp(-7.9, 7.9),
      dy: rel.y.clamp(-7.9, 7.9),
      dz: rel.z.clamp(-7.9, 7.9),
      heading: _headingOf(c.body.center.normalized(), c.body.forward),
      growth: c.genome.growth,
      hatched: c.genome.rareOdds != rareChance,
    );
  }

  /// La compañera del jugador [id] (en [playerPos]).
  void applyRemoteCompanion(int id, CompanionSnapshot s, vm.Vector3 playerPos) {
    var l = _remoteCompanions[id];
    if (s.species == 0) {
      l?.leaving = true;
      return;
    }
    final sp = speciesByNumber(s.species);
    if (sp == null) return;
    final pos = playerPos + vm.Vector3(s.dx, s.dy, s.dz);
    if (l == null ||
        l.genome.seed != s.seed ||
        l.genome.species != sp ||
        l.genome.growth != s.growth) {
      l?.leaving = true;
      if (l != null) {
        l.model?.dispose();
        l.model = null;
      }
      l = _remoteCompanions[id] = _makeLive(
        'r:$id',
        CreatureGenome(
          sp,
          s.seed,
          growth: s.growth,
          rareOdds: s.hatched ? Growth.rareChance : rareChance,
        ),
        pos,
        reduced: false,
      );
    }
    final n = l.net ??= _NetTarget();
    n.position.setFrom(pos);
    n
      ..heading = s.heading
      ..speed = 0
      ..brainState = BrainState.follow.index
      ..received = _clock;
    l.leaving = false;
  }

  /// El jugador [id] se fue: su compañera también.
  void dropRemote(int id) => _remoteCompanions[id]?.leaving = true;
}
