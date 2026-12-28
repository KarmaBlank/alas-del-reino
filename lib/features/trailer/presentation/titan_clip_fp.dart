part of 'titan_clip.dart';

/// Las tomas en primera persona, las de otros titanes y las de obra
/// (`trailer.md` §6.2.1). La vista la lleva el mouse de verdad
/// ([WorldGame.look]) y el paso, el control de siempre: las manos, el
/// balanceo y la herramienta son los del juego.
extension _FirstPersonShots on TitanClip {
  static const onFoot = {'mirar', 'tala', 'obra'};

  /// Prepara la toma [name]. False: todavía no.
  bool _setupNew() {
    switch (name) {
      case 'mirar':
        if (!_stillTitan()) return false;
        if (!_groundSpot(
          // En vertical, casi de frente: entra entero y con la cabeza.
          TitanClip._tall ? const [530, 560, 590, 620] : const [250, 270, 290],
          TitanClip._tall ? const [-0.6, -0.45, -0.3, 0.3, 0.45, 0.6] : const [0.55, 0.75, 0.95],
          null,
        )) {
          return false;
        }
        _stand(_spot, _to);
        _hour(
          _goldenHour(
            _spot.normalized(),
            _to,
            eye: _spot,
            cloudWeight: 1,
            high: 0.6,
          ),
        );
        _emptyHand();
      case 'tala':
        // Los parches de árboles se arman de a poco: cada vez más lejos.
        final from = game.startPoint ?? _r.position;
        final near = (_trees ??= SceneryTreeSource(game.flightWorld.sampler))
            .near(from, 150 + 60 * _wait)
            .where((n) {
              if (n.kind != NodeKind.tree || n.species != 0) return false;
              final up = n.base.normalized();
              return n.height > 2.5 && !game.flightWorld.isWater(up);
            })
            .toList();
        if (near.length < 6 && _wait < 25) return false;
        if (near.isEmpty) throw StateError('tala: sin pinos cerca.');
        // El de suelo más parejo alrededor.
        double tilt(ResourceNode n) {
          final up = n.base.normalized(), any = _any(up);
          final side = up.cross(any);
          return [
            for (final q in [any * 3, any * -3, side * 3, side * -3])
              (_ground((n.base + q).normalized()) - _ground(up)).abs(),
          ].reduce(math.max);
        }
        near.sort((a, b) => tilt(a).compareTo(tilt(b)));
        final n = _tree = near.first, up = n.base.normalized();
        // Con el sol a la espalda: se ve la muesca.
        final h = _hourAt(up, 20, 6, 11);
        final sun = TitanClip._flat(
          up,
          TitanClip._cycle.sunDirection(
            TitanClip._cycle.secondsForLocalHour(up, game.worldTime, h),
          ),
        );
        _to = TitanClip._flat(up, -sun);
        _spot = n.base - _to * (n.trunkRadius * n.scale + 0.42);
        _stand(_spot, _to);
        _hour(h);
        camp.select(0);
        note('tala: pino de ${n.height.toStringAsFixed(1)} u.');
      case 'obra':
        final (at, dir) = _flatPlace();
        _spot = at;
        _to = dir;
        _stand(at, dir);
        _hour(_goldenHour(at.normalized(), dir, high: 0.7));
        final bp = Blueprints.of('cabana')!;
        final inv = camp.inventory;
        for (var i = Inventory.hotbarSize; i < inv.slots.length; i++) {
          inv.slots[i] = null;
        }
        Blueprint.costOf(bp.pieces).forEach((k, v) => inv.add(k, v + 4));
        inv.add(BuildMaterials.martillo, 1);
        final slot = inv.bringToBar(
          BuildMaterials.martillo,
          swapWith: () => camp.selected.value,
        );
        if (slot != null) camp.select(slot);
        final b = BuildingController.live!;
        // Con el titán del cielo de fondo, si pasa a la vista.
        final up = at.normalized();
        for (final t in ColossusController.live!.titans) {
          if (t.kind.realm != TitanRealm.cielo) continue;
          final v = t.walker.center - at;
          final rise = math.asin(v.normalized().dot(up).clamp(-1.0, 1.0));
          note('obra: titán del cielo a ${v.length.round()} u, alto $rise.');
          if (v.length < 2500 && rise > 0.05 && rise < 0.9) {
            _to = TitanClip._flat(up, v);
          }
        }
        final why = b.shotPlan(bp, at, _to, build: false, front: true);
        if (why != null) throw StateError('obra: $why.');
        final all = b.shotPending();
        // El piso ya está puesto: la toma empieza por las paredes.
        for (final p in all.where((p) => p.type == Pieces.suelo)) {
          b.shotBuild(p.index);
        }
        final mid =
            all.fold(vm.Vector3.zero(), (s, p) => s + p.at) /
            all.length.toDouble();
        // De frente a la puerta, girado hasta 0,5 rad hacia el titán.
        final door = all.firstWhere((p) => p.type == Pieces.marcoPuertaTroncos);
        final front = _square(up, mid - door.at, b);
        final want = math.atan2(front.cross(_to).dot(up), front.dot(_to));
        final a = want.abs() < 0.15 ? 0.35 : want.clamp(-0.5, 0.5);
        note('obra: giro ${want.toStringAsFixed(2)}.');
        _to = front * math.cos(a) + up.cross(front) * math.sin(a);
        _spot = mid - _to * 2.5;
        _spot = _spot.normalized() * _ground(_spot.normalized());
        _to = TitanClip._flat(up, mid - _spot);
        _stand(_spot, _to);
        _aim = mid;
        note('obra: ${all.length} piezas.');
      case 'casa':
        if (!_stillTitan()) return false;
        if (!_groundSpot(
          TitanClip._tall ? const [800, 850, 900] : const [420, 480, 540],
          TitanClip._tall
              ? const [-0.6, -0.45, -0.3, 0.3, 0.45, 0.6]
              : const [0.8, 1.0, 1.15, 1.3],
          null,
        )) {
          return false;
        }
        _stand(_spot, _to);
        _hour(
          _goldenHour(
            _spot.normalized(),
            _to,
            eye: _spot,
            high: 0.2,
            cloudWeight: 3,
          ),
        );
        final bp = Blueprints.of('cabana')!;
        Blueprint.costOf(bp.pieces)
            .forEach((k, v) => camp.inventory.add(k, v + 4));
        final b = BuildingController.live!;
        final why = b.shotPlan(bp, _spot, _to, build: true, front: true);
        if (why != null) throw StateError('casa: $why.');
        _aim = b.shotCenter() ?? _spot;
      case 'aldea':
        final world = VillageController.live?.world;
        if (world == null) return false;
        final r = game.config!.radius;
        final from = (game.startPoint ?? _r.position).normalized();
        final near =
            [
              for (final v in world.villages)
                if (v.inhabited &&
                    v.plans.where((p) => p.house != null).length >= 4)
                  v,
            ]..sort(
              (a, b) => b.direction.dot(from).compareTo(a.direction.dot(from)),
            );
        if (near.isEmpty) throw StateError('aldea: sin pueblo.');
        // El pueblo con más gente de los diez más cercanos.
        final v = near
            .take(10)
            .reduce((a, b) => b.people.length > a.people.length ? b : a);
        final up = v.direction;
        _aim = up * (r + v.ground);
        // Llega volando, con el sol de la tarde al costado.
        _hour(_hourAt(up, 20, 13, 19));
        final sun = TitanClip._flat(
          up,
          TitanClip._cycle.sunDirection(
            TitanClip._cycle.secondsForLocalHour(
              up,
              game.worldTime,
              _hourAt(up, 20, 13, 19),
            ),
          ),
        );
        // Por el lado con el suelo más bajo, que deja ver la ciudad.
        var best = double.infinity;
        for (final turn in const [-1.9, -1.5, 1.5, 1.9]) {
          final to = sun * math.cos(turn) + up.cross(sun) * math.sin(turn);
          var high = 0.0;
          for (var d = 10.0; d <= 70; d += 10) {
            high = math.max(high, _ground((_aim! - to * d).normalized()));
          }
          if (high < best) {
            best = high;
            _to = to;
          }
        }
        _spot = _aim! - _to * 58;
        note('aldea: ${v.kindLabel} ${v.name}, ${v.people.length} personas.');
      case 'mar':
        _pickTitan(TitanRealm.mar);
        final w = _titan!, up = w.center.normalized();
        // De costado, por donde hay mar abierto, con el sol a la espalda.
        final h = _hourAt(up, 14, 6, 11);
        final sun = TitanClip._flat(
          up,
          TitanClip._cycle.sunDirection(
            TitanClip._cycle.secondsForLocalHour(up, game.worldTime, h),
          ),
        );
        final far = _seaSpan() * 0.4 + 90;
        final fwd = TitanClip._flat(up, w.forward);
        var best = -1e9;
        for (var a = 0.0; a < 6.28; a += 0.1) {
          final to = fwd * math.cos(a) + up.cross(fwd) * math.sin(a);
          var land = 0;
          for (var u = 0.0; u <= far; u += 20) {
            if (!game.flightWorld.isWater((w.center - to * u).normalized())) {
              land += u > 60 ? 3 : 1;
            }
          }
          final score =
              -land * 0.5 - 1.5 * to.dot(fwd).abs() - 0.8 * to.dot(sun);
          if (score > best) {
            best = score;
            _to = to;
          }
        }
        _spot = w.center - _to * far;
        _hour(h);
      case 'vuelo':
        _pickTitan(TitanRealm.cielo);
        _hour(_hourAt(_titan!.center.normalized(), 22, 6, 11));
        game.weather?.force(0.1, game.worldTime - 60);
    }
    final fp = onFoot.contains(name) || name == 'vuelo';
    game
      ..footFirstPerson = fp
      ..firstPersonView = fp;
    if (fp) camp.hideHands = () => false;
    return true;
  }

  /// Cada cuadro de la toma [name]; en t = 0 se queda quieta esperando.
  void _applyNew(double t, double dt) {
    final hold = t <= 0;
    switch (name) {
      case 'mirar':
        if (hold) _hold(_spot, _to);
        // Camina mirando el pasto y levanta la vista hasta el titán.
        _walk = hold || t > seconds - 1.2 ? null : _to * 0.42;
        final me = _r.position, up = me.normalized(), w = _titan!;
        final k = TitanClip._smooth((t - 1.2) / 2.8);
        final low = _to - up * (TitanClip._tall ? 0.55 : 0.28);
        final high =
            (w.center +
                    w.forward *
                        (_kind!.shellL *
                            _kind!.scale *
                            (TitanClip._tall ? 0.5 : 0.9)) +
                    up * (_kind!.height * (TitanClip._tall ? 0.36 : 0.24)) -
                    me)
                .normalized();
        final sway = up.cross(_to) * (0.03 * math.sin(t * 0.9));
        _see(low.normalized() * (1 - k) + high * k + sway, hold ? 1 : 0.12);
      case 'tala':
        final n = _tree!;
        final fell = SceneryRenderer.current?.cuts.hasTop(n.id) ?? false;
        if (hold) _hold(_spot, _to);
        final up = _spot.normalized();
        if (!fell) {
          if (t < 0.05) {
            final eye = game.cameraPosition;
            _see((n.base + up * n.hitHeight - eye).normalized(), 1);
          }
          if (t > 0.35) camp.use();
          _fellAt = t;
        } else {
          // Sigue la copa que cae.
          final k = TitanClip._smooth((t - _fellAt - 0.1) / 0.9);
          final top = SceneryRenderer.current?.cuts.crown(n.id);
          final to = _to + up * (0.42 * k * (top == null ? 0.1 : 1));
          _see(to.normalized(), 0.08);
        }
      case 'obra':
        if (hold) _hold(_spot, _to);
        final b = BuildingController.live!;
        if (hold) {
          _see((_aim! + _spot.normalized() * 0.2 - game.cameraPosition), 1);
          _built = 0;
          return;
        }
        // Una pieza cada 0,24 s, con ritmo.
        final left = b.shotPending();
        if (left.isNotEmpty && t > 0.5 + _built * 0.24) {
          final me = _r.position;
          // Las paredes, de lejos a cerca; el techo, al final.
          double order(({vm.Vector3 at, double h, int index, String type}) p) =>
              (p.type.startsWith('techo') ? 100 : 0) - p.at.distanceTo(me);
          left.sort((x, y) => order(x).compareTo(order(y)));
          b.shotBuild(left.first.index);
          _aimAtPiece = left.first.at;
          _built++;
        }
        final at = _aimAtPiece ?? _aim!;
        // Mira hacia la pieza, sin perder la casa entera.
        final look = at * 0.45 + _aim! * 0.55;
        _see(look + _spot.normalized() * 0.25 - game.cameraPosition, 0.07);
      case 'aldea':
        final city = _aim!.length;
        final p = _spot + _to * ((TitanClip._tall ? 5 : 6.5) * t);
        final up = p.normalized();
        final at = up * (city + 15 - 0.7 * t + 0.4 * math.sin(t * 0.9));
        _fly(at, TitanClip._flat(up, _to), dt, t);
        final side = up.cross(_to)..normalize();
        final eye = TitanClip._tall
            ? at - _to * 8.5 + up * 3 + side * 0.2
            : at - _to * 5.2 + up * 1.9 + side * 1.6;
        game.followOverride(eye, (_aim! + up * 1.5 + _to * (TitanClip._tall ? 24 : 0) - eye)
            ..normalize(), 1);
      case 'casa':
        _hold(_spot, _to);
        final up = _spot.normalized(), side = up.cross(_to)..normalize();
        if (TitanClip._tall) {
          // En altura: el viajero, la cabaña y el titán detrás del techo.
          final eye = _dry(
            _spot - _to * (5.4 - 0.12 * t) + side * _camSide + up * 0.95,
          );
          final to = TitanClip._flat(up, _aim! + _to * 3 - eye);
          game.followOverride(eye, (to + up * 0.2)..normalize(), 1);
          return;
        }
        final eye = _dry(
          _aim! -
              _to * (4.6 - 0.12 * t) +
              side * (_camSide * (1 - 0.09 * t)) +
              up * 0.35,
        );
        game.followOverride(
          eye,
          (_aim! + _to * 3 + up * (TitanClip._tall ? 1.1 : 0.95) - eye)
            ..normalize(),
          1,
        );
      case 'mar':
        final up0 = _spot.normalized();
        final along = TitanClip._flat(up0, _titan!.forward);
        // Vuela bajo sobre el agua, en diagonal hacia el titán.
        final go = TitanClip._flat(up0, _to * 0.8 + along * 0.6);
        final p = _spot + go * (12 * t);
        final up = p.normalized();
        final at = up * (_sea + 9 + 1.2 * math.sin(t * 0.8));
        _fly(at, TitanClip._flat(up, go), dt, t);
        final to = TitanClip._flat(up, _titan!.center - at);
        final side = up.cross(to)..normalize(), tall = TitanClip._tall;
        final eye =
            at - to * (tall ? 12 : 8.5) + up * (tall ? 2.2 : 1.6) +
            side * (tall ? -0.4 : 2.2);
        final top = math.atan2(_top() * (tall ? 0.18 : 0.24), (_titan!.center - at).length);
        game.followOverride(eye, (to + up * math.tan(top) + side * (tall ? 0.08 : 0))..normalize(),
          1,
        );
      case 'vuelo':
        final w = _titan!, k = _kind!, s = k.scale;
        final pose = ColossusPose.of(w);
        final u = t / seconds;
        // Del costado de atrás a la par de la cabeza, un poco más abajo.
        final at = pose.toWorld(
          vm.Vector3(
            k.shellW * s * (0.55 - 0.4 * TitanClip._smooth(u)),
            k.topY * s + 42 - 14 * TitanClip._smooth(u) + 2 * math.sin(t * 0.7),
            // En vertical, de más lejos (que se lea la forma) hasta el lomo.
            TitanClip._tall
                ? -k.shellL * s * (1 - 0.8 * u) - 300 * (1 - u)
                : -k.shellL * s - 120 + 28 * t,
          ),
        );
        final up = at.normalized();
        _fly(at, TitanClip._flat(up, pose.forward), dt, t);
        final look =
            w.center +
            pose.forward * (k.shellL * s * 1.1) +
            up * (k.topY * s * 0.5) -
            at;
        _see(
          look.normalized() + TitanClip._flat(up, pose.forward) * 0.15,
          hold ? 1 : 0.1,
        );
    }
  }

  /// La cámara de `casa`, ya con las rocas de alrededor cargadas.
  void _pickHouseSide() {
    // Por el lado sin rocas ni árboles entre la cámara y la casa.
    final up = _spot.normalized(), side = up.cross(_to)..normalize();
    var best = 1 << 20;
    final tall = TitanClip._tall;
    for (final s in tall
        ? const [0.6, -0.6, 0.9, -0.9]
        : const [1.7, -1.7, 0.9, -0.9, 2.6, -2.6, 3.6, -3.6]) {
      var hits = 0;
      for (var i = 6; i <= 16; i++) {
        final p = tall
            ? _spot + _to * (-5.4 * i / 16) + side * s + up * 0.95
            : _aim! + (_to * -4.6 + side * s) * (i / 16) + up * 0.35;
        if (game.flightWorld.obstaclePush(p, 0.45) != null) hits++;
      }
      if (hits < best) {
        best = hits;
        _camSide = s;
      }
    }
    note('casa: cámara a $_camSide, $best tapados.');
  }

  /// Gira la vista hacia [dir] como el mouse; [k]: cuánto de lo que falta
  /// en este cuadro (1: de golpe).
  void _see(vm.Vector3 dir, double k) {
    final up = _r.position.normalized();
    final now = game.cameraLook, want = dir.normalized();
    final a = TitanClip._flat(up, now), b = TitanClip._flat(up, want);
    final yaw = math.atan2(a.cross(b).dot(up), a.dot(b));
    double rise(vm.Vector3 v) => math.asin(v.dot(up).clamp(-1.0, 1.0));
    game.look(
      yaw * k / FollowCamera.sensitivity,
      (rise(now) - rise(want)) * k / FollowCamera.sensitivity,
    );
  }

  /// [v] al eje más cercano de la obra (sus lados van en su grilla).
  vm.Vector3 _square(vm.Vector3 up, vm.Vector3 v, BuildingController b) {
    final axes = b.shotAxes()!, f = TitanClip._flat(up, v);
    return [
      axes.$1,
      -axes.$1,
      axes.$2,
      -axes.$2,
    ].reduce((a, c) => a.dot(f) >= c.dot(f) ? a : c);
  }

  void _emptyHand() {
    const last = Inventory.hotbarSize - 1;
    final held = camp.inventory.slots[last];
    if (held != null) {
      camp.inventory.remove(held.id, camp.inventory.count(held.id));
    }
    camp.select(last);
  }

  /// Cuánto ocupa el titán, de punta a punta, y su cima sobre el mar.
  double _seaSpan() {
    final k = _kind!;
    return math.max(k.shellL * 2 + k.dims.neck + k.dims.tail, k.shellW * 2) *
        k.scale;
  }

  double _top() => _titan!.center.length + _kind!.topY * _kind!.scale - _sea;

  vm.Vector3 _any(vm.Vector3 up) => TitanClip._flat(
    up,
    up.y.abs() < 0.9 ? vm.Vector3(0, 1, 0) : vm.Vector3(1, 0, 0),
  );
}
