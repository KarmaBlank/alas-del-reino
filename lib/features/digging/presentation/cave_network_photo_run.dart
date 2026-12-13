part of 'dig_controller.dart';

/// `--foto-cueva <carpeta>` con `ALAS_FOTO_RED=1` (`picar.md` §16): busca
/// la red de cuevas cercana más completa (boca, bifurcación y caverna
/// amplia; si no hay, viaja de a 150 u) y la fotografía:
/// `entrada_ladera` (desde afuera), `tunel`, `caverna_hongos` (solo con
/// la luz de los hongos y de la sala), `mena_pared`, `bifurcacion` y, si
/// tiene pozo, `pozo_rayo` (de día). En los túneles la cámara lleva la luz
/// de la antorcha, como el viajero. Como las otras pruebas: escribe cada
/// nombre en `estado.txt` para que un script de afuera saque la foto, «fin»
/// al final, y lo medido en `foto_red.txt`.
class _NetworkPhotoRun {
  _NetworkPhotoRun(this.c);

  final DigController c;

  /// Si se pidió esta prueba en vez de la de la caverna.
  static final wanted = Platform.environment['ALAS_FOTO_RED'] == '1';

  /// `ALAS_FOTO_LLUVIA=1` (con `WL_CLIMA=lluvia`, `clima.md` §10.11): solo
  /// la boca desde afuera y desde adentro del túnel, mirando la lluvia de
  /// afuera.
  static final rainShots = Platform.environment['ALAS_FOTO_LLUVIA'] == '1';

  double _clock = 0, _at = 0;
  int _phase = 0, _trips = 0, _shot = 0;
  bool _hooked = false;
  vm.Vector3? _eye, _look, _lamp;
  DigCave? _cave;
  final List<String> _lines = [];
  final List<({String name, vm.Vector3 eye, vm.Vector3 look, vm.Vector3? lamp, vm.Vector3 above, double hour})>
      _plan = [];
  final _frames = _Frames('durante las fotos');
  final List<FrameTiming> _timings = [];

  String get _dir => DigController.cavePhotoDir ?? Directory.current.path;

  void tick(double dt) {
    _clock += dt;
    if (!_hooked) {
      _hooked = true;
      SchedulerBinding.instance.addTimingsCallback(_timings.addAll);
      final previous = c.game.onBuildFrame;
      c.game.onBuildFrame = (dt) {
        previous?.call(dt);
        final eye = _eye, look = _look;
        if (eye == null || look == null) return;
        if (c.game.firstPersonAmount > 0.5) c.game.zoom(1);
        c.game.followOverride(eye, (look - eye)..normalize(), 1);
      };
      // La antorcha del viajero, en la cámara (en los túneles).
      c.camp.lightHooks.add((l) {
        final lamp = _lamp;
        if (lamp == null) return;
        l.ask(this)
          ..position.setFrom(lamp)
          ..range = 6
          ..color.setValues(1, 0.62, 0.3)
          ..intensity = 4.5;
      });
    }
    final t = _clock - _at;
    if (_phase >= 2) {
      _frames.add(dt);
      _slow();
    }
    switch (_phase) {
      case 0:
        if (_clock < 20 ||
            c.game.localState.mounted ||
            c.game.localState.rider.mode != MotionMode.grounded) {
          return;
        }
        c.game.setHour(11);
        _next();
      case 1:
        // Que las redes cercanas se armen (en otro hilo).
        if (t < 5) return;
        final cave = _pick();
        if (cave == null) {
          if (++_trips > 25) {
            _lines.add('falla  Ninguna red completa en $_trips viajes');
            _end();
            return;
          }
          _travel();
          _at = _clock;
          return;
        }
        _cave = cave;
        _describe(cave);
        _planShots(cave);
        _timings.clear();
        _next();
      case 2:
        // Cada foto: el viajero arriba (para que se armen los trozos), la
        // cámara en su lugar, 7 s para mallar y fundir, la foto y 1,5 s.
        if (_shot >= _plan.length) {
          _lines.add(_frames.report());
          _lines.add(_threads());
          _lines.addAll(_slowLines);
          _lines.add('       Cuevas puestas ${c.setCavesCount} veces (la '
              'última, ${(c.lastSetCavesUs / 1000).toStringAsFixed(1)} ms); '
              'plantas de cueva ${c.camp.caveGlowCount} veces (la última, '
              '${(c.camp.lastCaveGlowUs / 1000).toStringAsFixed(1)} ms)');
          _end();
          return;
        }
        final s = _plan[_shot];
        if (t < 0.05) {
          _put(s.above);
          c.game.setHour(s.hour);
          _eye = s.eye;
          _look = s.look;
          _lamp = s.lamp;
          return;
        }
        // La primera, más: la cámara pasa de 1.ª a 3.ª persona.
        final wait = _shot == 0 ? 14.0 : 7.0;
        if (t > wait && t - dt <= wait) {
          _lines.add('       Luces locales en ${s.name}: '
              '${CampController.live?.localLightsLine}');
          _lines.add('       ${s.name}: ${c.game.fps.value.toStringAsFixed(0)} '
              'FPS · techos de lluvia ${ShelterUniforms.takeCost()}');
          _write('estado.txt', s.name);
        }
        if (t > wait + 1.5) {
          _shot++;
          _at = _clock;
        }
    }
  }

  /// La red cargada más cercana con boca, bifurcación y una caverna de
  /// 4 u o más (en los primeros 15 viajes, también con pozo).
  DigCave? _pick() {
    final me = c._me;
    DigCave? best;
    var bestD = double.infinity;
    for (final cave in c._caves.values) {
      if (cave == null) continue;
      if (cave.entrances.isEmpty || cave.junctions.isEmpty) continue;
      if (!cave.halls.any((h) => h.radius >= 4)) continue;
      if (_trips < 15 && cave.shafts.isEmpty) continue;
      final d = cave.chamber.distanceTo(me);
      if (d >= bestD) continue;
      best = cave;
      bestD = d;
    }
    return best;
  }

  void _describe(DigCave cave) {
    final tube = cave.ops.where((o) => o.kind == DigOpKind.carve && !o.flattened);
    _lines.add('bien   Red ${cave.region} tras $_trips viajes: '
        '${cave.ops.length} esferas (${tube.length} de túnel, ~'
        '${(tube.fold(0.0, (s, o) => s + o.radius * 0.75)).toStringAsFixed(0)} '
        'u), ${cave.entrances.length} bocas, ${cave.halls.length} cavernas '
        '(${cave.halls.map((h) => h.radius.toStringAsFixed(1)).join(', ')} u), '
        '${cave.junctions.length} bifurcaciones, ${cave.shafts.length} pozos, '
        '${cave.links.length} enlaces con las vecinas');
  }

  void _planShots(DigCave cave) {
    final ops = cave.ops;
    vm.Vector3 flat(vm.Vector3 v, vm.Vector3 up) {
      final u = up.normalized();
      return v - u * v.dot(u);
    }

    int nearest(vm.Vector3 p) {
      var k = 0;
      var best = double.infinity;
      for (var i = 0; i < ops.length; i++) {
        final d = ops[i].center.distanceToSquared(p);
        if (d < best) {
          best = d;
          k = i;
        }
      }
      return k;
    }

    vm.Vector3 surface(vm.Vector3 p) {
      final d = p.normalized();
      return d * c.surfaceAt(d);
    }

    // 1. La boca, desde afuera: 9 u ladera abajo, un poco de costado.
    {
      final e = cave.entrances.first;
      final i = nearest(e);
      final up = e.normalized();
      final inward = flat(ops[math.min(i + 6, ops.length - 1)].center - e, up)
        ..normalize();
      final side = up.cross(inward)..normalize();
      final eyeAt = surface(e - inward * 7 + side * 1.5);
      final eye = eyeAt + eyeAt.normalized() * 2.6;
      final g = c.surfaceAt(up);
      _lines.add('       Boca: la primera esfera asoma '
          '${(e.length + ops[i].radius - g).toStringAsFixed(2)} u sobre el '
          'suelo (radio ${ops[i].radius.toStringAsFixed(2)}); la cámara a '
          '${eye.distanceTo(e).toStringAsFixed(1)} u, '
          '${(eye.length - e.length).toStringAsFixed(1)} u más arriba');
      _plan.add((
        name: 'entrada_ladera',
        eye: eye,
        look: e - up * 0.3,
        lamp: null,
        above: e - inward * 6 - side * 2,
        hour: 11,
      ));
    }

    // Lluvia (§10.11): desde adentro del túnel, a ~2 u de la boca, con
    // roca encima, mirando afuera.
    if (rainShots) {
      final e = cave.entrances.first;
      final i = nearest(e);
      final up = e.normalized();
      for (var k = i + 1; k < ops.length; k++) {
        final o = ops[k];
        final eye = o.center - up * (o.radius * 0.25);
        final roof = c.surfaceAt(eye.normalized()) - eye.length;
        // Cerca de la boca: la caja de gotas mide 3,5 u de radio y se
        // apaga desde 2,5 u; más lejos no se vería la cortina de afuera.
        if (eye.distanceTo(e) < 1.0 || roof < 0.7) continue;
        final out = flat(e - eye, up)..normalize();
        _lines.add('       Lluvia: la cámara a '
            '${eye.distanceTo(e).toStringAsFixed(1)} u de la boca, con '
            '${roof.toStringAsFixed(1)} u de roca encima');
        _plan.add((
          name: 'lluvia_tunel_boca',
          eye: eye,
          look: e + out * 2.0 - up * 0.1,
          lamp: eye + up * 0.25,
          above: surface(o.center),
          hour: 11,
        ));
        break;
      }
      return;
    }

    bool farFromHalls(DigOp o, double gap) => cave.halls
        .every((h) => h.center.distanceTo(o.center) > h.radius + o.radius + gap);
    bool tube(int i) {
      final o = ops[i];
      return o.kind == DigOpKind.carve &&
          !o.flattened &&
          o.radius > 1.0 &&
          !cave.open.contains(o);
    }

    // 2. Un túnel: un tramo de 12 esferas seguidas lejos de las cavernas
    // y de las bocas, mirando adelante con la vista despejada.
    var tunnelDone = false;
    for (var i = 4; i < ops.length - 10 && !tunnelDone; i++) {
      var ok = true;
      for (var k = i - 4; k <= i + 8 && ok; k++) {
        ok = tube(k) &&
            farFromHalls(ops[k], 4) &&
            ops[k].center.distanceTo(ops[k - 1].center) < ops[k].radius * 1.1;
      }
      if (!ok) continue;
      final o = ops[i];
      final up = o.center.normalized();
      final eye = o.center - up * (o.radius * 0.2);
      final look = ops[i + 5].center - up * (o.radius * 0.3);
      if (c.surfaceAt(up) - o.center.length < 3) continue;
      if (!_clear(eye, ops[i + 8].center - up * (o.radius * 0.3))) continue;
      tunnelDone = true;
      _plan.add((
        name: 'tunel',
        eye: eye,
        look: look,
        lamp: eye + up * 0.25,
        above: surface(o.center),
        hour: 11,
      ));
    }
    if (!tunnelDone) _lines.add('ojo    Sin un tramo de túnel despejado para la foto');

    // 3. La caverna más amplia, mirando sus hongos desde el otro lado,
    // con su luz y la de la sala (sin antorcha).
    {
      final hall = cave.halls.reduce((a, b) => a.radius >= b.radius ? a : b);
      final up = hall.center.normalized();
      final glow = [
        for (final p in CaveGlow.plants(c.ops.natural))
          if (p.species == GlowSpecies.caveMushroom.index &&
              p.base.distanceTo(hall.center) < hall.radius + 0.5)
            p.base,
      ];
      var toward = CavernDecor.axes(up).$1;
      if (glow.isNotEmpty) {
        final mid = glow.fold(vm.Vector3.zero(), (s, p) => s..add(p))
          ..scale(1 / glow.length);
        final f = flat(mid - hall.center, up);
        if (f.length2 > 1e-4) toward = f..normalize();
      }
      const k = 0.6;
      final floorAt = hall.center - toward * (k * hall.radius) -
          up * hall.drop(k * hall.radius);
      if (!_clear(floorAt + up * 1.8, hall.center)) {
        _lines.add('ojo    La caverna no se ve despejada desde el borde');
      }
      _plan.add((
        name: 'caverna_hongos',
        eye: floorAt + up * 1.8,
        look: hall.center + toward * (0.45 * hall.radius) -
            up * (hall.rise * 0.7),
        lamp: null,
        above: surface(hall.center),
        hour: 11,
      ));
      _lines.add('       Caverna de la foto: ${hall.radius.toStringAsFixed(2)} '
          'u de ancho y ${hall.rise.toStringAsFixed(2)} de alto, '
          '${glow.length} hongos');
    }

    // 4. Una mena en la pared de un túnel: la pared con más puntos de mena
    // a la vista en 0,6 u alrededor.
    {
      ({vm.Vector3 at, vm.Vector3 from, int n, DigMaterial m})? best;
      // En las cavernas y junto a ellas: piedra gris con la luz de la sala,
      // donde la mena contrasta (con la antorcha naranja, el cobre y el
      // hierro se pierden en la pared).
      for (var i = 0; i < ops.length; i++) {
        final o = ops[i];
        if (o.kind != DigOpKind.carve || cave.open.contains(o)) continue;
        if (farFromHalls(o, 3)) continue;
        final up = o.center.normalized();
        final (e1, e2) = CavernDecor.axes(up);
        for (var a = 0; a < 12; a++) {
          final dir = e1 * math.cos(a * math.pi / 6) + e2 * math.sin(a * math.pi / 6);
          final wall = _wall(o.center, dir, o.radius * 2);
          if (wall == null) continue;
          var n = 0, count = 0;
          DigMaterial? m;
          final sum = vm.Vector3.zero();
          final (s1, s2) = (up.cross(dir)..normalize(), up);
          for (var x = -3; x <= 3; x++) {
            for (var y = -3; y <= 3; y++) {
              // Solo los puntos de mena que la malla pinta (§15.3).
              final q = wall + s1 * (x * 0.2) + s2 * (y * 0.2) + dir * 0.03;
              if (!DigOres.wallSpeck(q.x, q.y, q.z)) continue;
              final mm = c._materialAtPoint(q);
              // El hierro (pardo oscuro) casi no se distingue con la
              // antorcha: vale menos.
              final w = switch (mm) {
                DigMaterial.crystal => 5,
                DigMaterial.copper => 2,
                DigMaterial.iron => 1,
                _ => 0,
              };
              if (w == 0) continue;
              n += w;
              m = mm;
              sum.add(q);
              count++;
            }
          }
          if (n == 0 || (best != null && n <= best.n)) continue;
          final at = sum / count.toDouble();
          final eye = at + (o.center - at).normalized() * 0.9 + up * 0.15;
          if (!_clear(eye, at + (o.center - at).normalized() * 0.08)) continue;
          best = (at: at, from: o.center, n: n, m: m!);
        }
      }
      if (best != null) {
        final up = best.at.normalized();
        final back = (best.from - best.at)..normalize();
        final eye = best.at + back * 0.9 + up * 0.15;
        _plan.add((
          name: 'mena_pared',
          eye: eye,
          look: best.at,
          lamp: eye + up * 0.3,
          above: surface(best.at),
          hour: 11,
        ));
        _lines.add('bien   Mena en la pared: ${best.m.name} (puntaje '
            '${best.n} en 1,2 × 1,2 u: cristal 5, cobre 2, hierro 1 por punto '
            'pintado)');
      } else {
        _lines.add('falla  Ninguna mena a la vista en las paredes de la red');
      }
    }

    // 5. Una bifurcación, desde atrás por el túnel: las dos salidas a la
    // vista (despejadas).
    var forkDone = false;
    // Por las esferas mismas (los túneles suben y bajan: el rumbo plano de
    // [j.main] se mete en la roca): la que sigue en el principal y la
    // primera del ramal (la que empieza en la bifurcación, más adelante en
    // la lista).
    for (final j in cave.junctions) {
      final up = j.at.normalized();
      final i = nearest(j.at);
      var b = -1;
      for (var k = i + 10; k < ops.length; k++) {
        if (ops[k].center.distanceTo(j.at) < 0.5) {
          b = k;
          break;
        }
      }
      if (b < 0 || i < 6 || i + 4 >= ops.length || b + 4 >= ops.length) {
        continue;
      }
      final r = ops[i].radius;
      final aWay = ops[i + 3].center - up * (r * 0.2);
      // El ramal dobla fuerte: se busca el más lejano de los dos a la vista.
      for (var n = 0; n < 16 && !forkDone; n++) {
        final back = 5 - n ~/ 4, ahead = 4 - n % 4;
        final bWay = ops[b + ahead].center - up * (r * 0.2);
        final e = ops[i - back].center - up * (r * 0.1);
        if (!_seen(e, aWay) || !_seen(e, bWay)) continue;
        forkDone = true;
        _plan.add((
          name: 'bifurcacion',
          eye: e,
          look: (aWay + bWay) * 0.5,
          lamp: e + up * 0.25,
          above: surface(e),
          hour: 11,
        ));
      }
      if (forkDone) break;
    }
    if (!forkDone) _lines.add('ojo    Ninguna bifurcación con las dos salidas a la vista');

    // 6. El rayo de sol de un pozo: desde la sala, junto al pie del rayo,
    // mirando hacia arriba por el pozo hasta el hueco con cielo. Se prueban
    // varios lados y distancias y se queda la primera vista despejada.
    if (cave.shafts.isNotEmpty) {
      final s = cave.shafts.first;
      final up = s.foot.normalized();
      final (e1, e2) = CavernDecor.axes(up);
      final hall = cave.halls.reduce((a, b) =>
          a.center.distanceTo(s.foot) <= b.center.distanceTo(s.foot) ? a : b);
      var done = false;
      for (final back in [2.6, 2.0, 1.5, 3.2]) {
        for (var k = 0; k < 8 && !done; k++) {
          final ang = k * math.pi / 4;
          final dir = e1 * math.cos(ang) + e2 * math.sin(ang);
          final eye = s.foot + up * 1.4 + dir * back;
          final look = s.foot + (s.top - s.foot) * 0.55;
          if (!_clear(eye, look)) continue;
          done = true;
          _plan.add((
            name: 'pozo_rayo',
            eye: eye,
            look: look,
            lamp: null,
            above: surface(hall.center + dir * (hall.radius + 6)),
            hour: 11,
          ));
        }
        if (done) break;
      }
      if (!done) _lines.add('ojo    El pozo no se ve despejado desde la sala');
    }
  }

  /// Si de [a] a [b] todo es aire (cada 0,1 u), sin mirar alrededor de [a].
  bool _seen(vm.Vector3 a, vm.Vector3 b) {
    final n = math.max(2, (a.distanceTo(b) / 0.1).ceil());
    for (var k = 0; k <= n; k++) {
      if (c._density(a + (b - a) * (k / n)) >= 0) return false;
    }
    return true;
  }

  /// Si de [a] a [b] todo es aire (cada 0,1 u) y [a] está a 0,3 u de la
  /// roca.
  bool _clear(vm.Vector3 a, vm.Vector3 b) {
    final d = a.distanceTo(b);
    final n = math.max(2, (d / 0.1).ceil());
    for (var k = 0; k <= n; k++) {
      if (c._density(a + (b - a) * (k / n)) >= 0) return false;
    }
    final (e1, e2) = CavernDecor.axes(a.normalized());
    for (final o in [e1, -e1, e2, -e2, a.normalized(), -a.normalized()]) {
      if (c._density(a + o * 0.3) >= 0) return false;
    }
    return true;
  }

  /// La pared desde [from] hacia [dir]: donde la densidad pasa a roca, a
  /// menos de [reach] u.
  vm.Vector3? _wall(vm.Vector3 from, vm.Vector3 dir, double reach) {
    if (c._density(from) >= 0) return null;
    for (var s = 0.1; s <= reach; s += 0.1) {
      final p = from + dir * s;
      if (c._density(p) >= 0) return from + dir * (s - 0.05);
    }
    return null;
  }

  /// Los cuadros de más de 33 ms (hasta 24) con en qué se fue el tiempo:
  /// las partes de picar, las cuevas puestas, las plantas de cueva, los
  /// trozos mostrados y las partes del juego.
  final List<String> _slowLines = [];
  int _seenSets = 0, _seenGlows = 0, _seenShows = 0, _seenShowUs = 0;

  void _slow() {
    final sets = c.setCavesCount, glows = c.camp.caveGlowCount;
    final setNow = sets != _seenSets, glowNow = glows != _seenGlows;
    final shows = c.showCount - _seenShows;
    final showMs = (c.showUs - _seenShowUs) / 1000;
    _seenSets = sets;
    _seenGlows = glows;
    _seenShows = c.showCount;
    _seenShowUs = c.showUs;
    final ms = _frames.lastMs;
    if (ms < 33 || _slowLines.length >= 24) return;
    final laps = c.lastLaps.entries
        .where((e) => e.value > 1000)
        .map((e) => '${e.key} ${(e.value / 1000).toStringAsFixed(0)}')
        .join(', ');
    final game = [
      for (final e in c.game.lastLaps.entries)
        if (e.key == '#builds'
            ? e.value > 0
            : (!e.key.startsWith('#') && (e.value > 2 || e.key == 'tick')))
          '${e.key} ${e.value.toStringAsFixed(e.key.startsWith('#') ? 0 : 1)}',
    ].join(', ');
    final shot = _shot < _plan.length ? _plan[_shot].name : '-';
    _slowLines.add('ojo    Cuadro de ${ms.toStringAsFixed(0)} ms ($shot, '
        '${(_clock - _at).toStringAsFixed(1)} s)'
        '${laps.isEmpty ? '' : ': picar $laps ms'}'
        '${setNow ? '; cuevas puestas ${(c.lastSetCavesUs / 1000).toStringAsFixed(0)} ms' : ''}'
        '${glowNow ? '; plantas de cueva ${(c.camp.lastCaveGlowUs / 1000).toStringAsFixed(0)} ms' : ''}'
        '${shows > 0 ? '; $shows trozos mostrados ${showMs.toStringAsFixed(0)} ms' : ''}'
        ' [juego: $game]');
  }

  String _threads() {
    if (_timings.isEmpty) return '';
    double ms(Duration d) => d.inMicroseconds / 1000;
    final build = _timings.map((t) => ms(t.buildDuration)).reduce(math.max);
    final raster = _timings.map((t) => ms(t.rasterDuration)).reduce(math.max);
    final slow = _timings.where((t) => ms(t.buildDuration) > 33).length;
    final n = _timings.length;
    _timings.clear();
    return '       Hilos ($n cuadros): peor build ${build.toStringAsFixed(1)} '
        'ms ($slow sobre 33), peor raster ${raster.toStringAsFixed(1)} ms';
  }

  void _next() {
    _phase++;
    _at = _clock;
  }

  void _travel() {
    final up = c._me.normalized();
    final (e1, _) = CavernDecor.axes(up);
    _put((up * c._radius + e1 * 150.0).normalized());
  }

  void _put(vm.Vector3 to) {
    final d = to.normalized();
    final want = d * (c.surfaceAt(d) + TravelerBody.feetBelowCenter + 0.02);
    c.game.carry(want - c.game.localState.rider.position);
  }

  void _end() {
    final head = 'Foto de la red de cuevas: ${_cave == null ? 'sin red' : 'red ${_cave!.region}'}';
    _write('foto_red.txt', '$head\n${_lines.join('\n')}\n');
    _eye = _look = _lamp = null;
    c.game.followOverride(null, null, 0);
    _write('estado.txt', 'fin');
    _phase = 99;
  }

  void _write(String name, String text) {
    try {
      Directory(_dir).createSync(recursive: true);
      File('$_dir${Platform.pathSeparator}$name').writeAsStringSync(text);
    } catch (_) {}
  }
}
