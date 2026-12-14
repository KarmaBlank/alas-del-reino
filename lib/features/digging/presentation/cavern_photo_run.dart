part of 'dig_controller.dart';

/// `--foto-cueva <carpeta>` (`picar.md` §15.3): con `--prueba`, saca la
/// superficie de día y de noche (`superficie_dia_antes`,
/// `superficie_noche_antes`), busca la caverna con poza más cercana (si no
/// hay, viaja de a 150 u) y la mira desde el túnel, a ~7,5 u de la
/// cascada, con la cascada en un tercio y la poza en el cuadro
/// (`caverna`); vuelve arriba y repite las de la superficie (`_despues`,
/// comparando la luz); después cava
/// un pozo de 2 u de ancho hasta dar con una mena y lo mira desde arriba
/// (`picar_abajo`). Como las otras pruebas: escribe cada nombre en
/// `estado.txt` para que un script de afuera saque la foto, «fin» al
/// final, y lo medido en `foto_cueva.txt`.
class _CavernPhotoRun {
  _CavernPhotoRun(this.c);

  final DigController c;

  double _clock = 0, _at = 0;
  int _phase = 0, _trips = 0;
  bool _hooked = false;
  vm.Vector3? _eye, _look, _home;
  bool _plantsFramed = false, _plantsShot = false;
  CavernDecor? _decor;
  final List<String> _lines = [];

  /// Los cuadros al entrar a la caverna (mientras se mallan sus trozos),
  /// quieto en la superficie y al cavar el pozo (`picar.md` §5).
  final _entering = _Frames('al entrar a la caverna (12 s)'),
      _still = _Frames('quieto en la superficie (3 s)'),
      _digging = _Frames('al cavar el pozo (3 golpes por cuadro)');
  Iterator<int>? _steps;
  int _hits = 0;
  ({vm.Vector3 at, DigMaterial ore, double depth, double ring})? _site;

  /// Hora pendiente (`picar.md` §15.3): la captura de afuera llega
  /// ~0,2 s después de pedirla. Si la hora cambiaba en el mismo cuadro,
  /// la foto de día salía con el cielo de noche (el cielo cambia de golpe;
  /// la luz del suelo, suavizada, todavía de día).
  ({double at, double value})? _hour;
  static const shotHold = 1.2;

  void _hourLater(double value) =>
      _hour = (at: _clock + shotHold, value: value);

  String get _dir => DigController.cavePhotoDir ?? Directory.current.path;

  /// Los tiempos de Flutter de cada cuadro (build en el hilo de UI y
  /// raster en el de la GPU) del tramo en curso.
  final List<FrameTiming> _timings = [];

  /// El peor build y raster del tramo y cuántos pasan 33 ms; lo vacía.
  String _threads() {
    if (_timings.isEmpty) return '';
    double ms(Duration d) => d.inMicroseconds / 1000;
    final build = _timings.map((t) => ms(t.buildDuration)).reduce(math.max);
    final raster = _timings.map((t) => ms(t.rasterDuration)).reduce(math.max);
    final total = _timings.map((t) => ms(t.totalSpan)).reduce(math.max);
    final slowB = _timings.where((t) => ms(t.buildDuration) > 33).length;
    final slowR = _timings.where((t) => ms(t.rasterDuration) > 33).length;
    final n = _timings.length;
    _timings.clear();
    final cc = CreatureController.live;
    final spawn = cc == null ? 0.0 : cc.worstSpawnUs / 1000;
    final popMs = cc == null ? 0.0 : cc.worstPopulationUs / 1000;
    cc?.worstSpawnUs = 0;
    cc?.worstPopulationUs = 0;
    final fight = CombatController.live;
    final fightMs = fight == null ? 0.0 : fight.worstFrameUs / 1000;
    fight?.worstFrameUs = 0;
    return '       Hilos ($n cuadros): peor build '
        '${build.toStringAsFixed(1)} ms ($slowB sobre 33), peor raster '
        '${raster.toStringAsFixed(1)} ms ($slowR sobre 33), peor total '
        '${total.toStringAsFixed(1)} ms; la criatura más cara de armar, '
        '${spawn.toStringAsFixed(1)} ms; el repoblado más caro, '
        '${popMs.toStringAsFixed(1)} ms; el cuadro de combate más caro, '
        '${fightMs.toStringAsFixed(1)} ms';
  }

  void tick(double dt) {
    _clock += dt;
    if (!_hooked) {
      _hooked = true;
      SchedulerBinding.instance.addTimingsCallback(_timings.addAll);
      if (Platform.environment['ALAS_ALCANCE_VIEJO'] == '1') {
        DigOps.legacyReach = true;
        _lines.add('ojo    Alcance viejo (ALAS_ALCANCE_VIEJO=1): para comparar');
      }
      final previous = c.game.onBuildFrame;
      c.game.onBuildFrame = (dt) {
        previous?.call(dt);
        final eye = _eye, look = _look;
        if (eye == null || look == null) return;
        if (c.game.firstPersonAmount > 0.5) c.game.zoom(1);
        c.game.followOverride(eye, (look - eye)..normalize(), 1);
      };
    }
    final hour = _hour;
    if (hour != null && _clock >= hour.at) {
      _hour = null;
      c.game.setHour(hour.value);
    }
    final t = _clock - _at;
    switch (_phase) {
      case 0:
        if (_clock < 20 ||
            c.game.localState.mounted ||
            c.game.localState.rider.mode != MotionMode.grounded) {
          return;
        }
        _home ??= c._me.clone();
        _surfaceView();
        _next();
      // La superficie de día y de noche, antes de bajar: la luz bajo roca
      // (`picar.md` §15.3) no debe cambiarla.
      case 1:
        if (t > 8) {
          _shot('dia_antes');
          _hourLater(23);
          _next();
        }
      case 2:
        if (t > 8) {
          _shot('noche_antes');
          _next();
        }
      case 3:
        if (t > 1.5) {
          c.game.setHour(11);
          _eye = _look = null;
          c.game.followOverride(null, null, 0);
          _next();
        }
      case 4:
        // Que las cuevas cercanas se armen (tardan ~1 s en otro hilo).
        if (t < 4) return;
        final d = _nearestPool();
        if (d == null) {
          if (++_trips > 24) {
            _lines.add('falla  Ninguna caverna con poza en $_trips viajes');
            _end();
            return;
          }
          _travel();
          _at = _clock;
          return;
        }
        _decor = d;
        _enter(d);
        _timings.clear();
        _next();
      case 5:
        // Que se mallen los trozos de la cueva (~70 alrededor de la sala)
        // y salgan las flores.
        _entering.add(dt);
        _slowIn(_entering, 'al entrar a la caverna', _enterLines);
        if (t > 12) {
          _lines.add(_entering.report());
          _lines.addAll(_enterLines);
          _lines.add(_threads());
          _lines.add(_meshed(_decor!.hall));
          _lines.add(
              '       Luces locales: ${CampController.live?.localLightsLine}');
          _write('estado.txt', 'caverna');
          _next();
        }
      case 6:
        // Las plantas de cueva y lo que alumbran (`lighting.md`, «Luz de
        // verdad»): de cerca, desde el lado de la cámara.
        if (t < 2) return;
        final glow = CampController.live?.nearestGlowLight;
        if (glow != null && !_plantsFramed) {
          _plantsFramed = true;
          final cam = c.game.cameraPosition;
          final up = glow.normalized();
          final away = cam - glow;
          away.sub(up * away.dot(up));
          final far = away.length;
          if (far > 1e-3) away.scale(math.min(2.6, far * 0.8) / far);
          _eye = glow + away + up * 0.8;
          _look = glow - up * 0.35;
        }
        if (_plantsFramed && !_plantsShot && t > 5) {
          _plantsShot = true;
          _write('estado.txt', 'caverna_plantas');
        }
        if (t > 6.5) {
          _put(_home!.normalized());
          _surfaceView();
          _next();
        }
      // Y de vuelta arriba (que se vaya la luz de la cueva): igual.
      case 7:
        if (t > 8) {
          _shot('dia_despues');
          _hourLater(23);
          _next();
        }
      case 8:
        if (t > 8) {
          _shot('noche_despues');
          _next();
        }
      case 9:
        if (t > 1.5) {
          c.game.setHour(11);
          _eye = _look = null;
          c.game.followOverride(null, null, 0);
          _lines.add(_sameSurface());
          _timings.clear();
          _next();
        }
      case 10:
        if (t < 3) {
          if (t > 0.5) {
            _still.add(dt);
            _slowIn(_still, 'quieto en la superficie', _stillLines);
          }
          return;
        }
        _lines.add(_still.report());
        _lines.addAll(_stillLines);
          _lines.add(_threads());
        if (!_shaft()) {
          _lines.add('falla  Ningún pozo de 4 u cerca dio con mena');
          _end();
          return;
        }
        _next();
      case 11:
        // De a 3 golpes por cuadro (un jugador da ~3 por segundo: esto es
        // 60 veces más), midiendo cada cuadro.
        _digging.add(dt);
        _slowFrame();
        final hitClock = Stopwatch()..start();
        for (var k = 0; k < 3; k++) {
          if (_steps!.moveNext()) {
            _hits = _steps!.current;
            continue;
          }
          _lines.add(_digging.report());
          _lines.addAll(_slow);
          _shaftDone();
          _next();
          break;
        }
        _hitUs = hitClock.elapsedMicroseconds;
      case 12:
        if (t > 6) {
          _write('estado.txt', 'picar_abajo');
          _next();
        }
      case 13:
        if (t > 2) {
          // El recorrido (`picar.md` §5): de la superficie, parejo, a
          // través de regiones nuevas con cuevas.
          final up = c._me.normalized();
          final (_, e2) = CavernDecor.axes(up);
          _walkFrom = c._me.clone();
          _walkDir = e2;
          _walkSets = c.setCavesCount;
          _walkGlows = c.camp.caveGlowCount;
          _timings.clear();
          _next();
        }
      case 14:
        _walking.add(dt);
        _walkSlow();
        if (t >= walkTime) {
          _lines.add(_walking.report());
          _lines.add(_threads());
          _lines.add('       Recorrido: cuevas puestas '
              '${c.setCavesCount - _walkSets} veces (peor '
              '${(_worstSet / 1000).toStringAsFixed(1)} ms), plantas de cueva '
              '${c.camp.caveGlowCount - _walkGlows} veces (peor '
              '${(_worstGlow / 1000).toStringAsFixed(1)} ms)');
          _lines.addAll(_walkLines);
          _end();
          return;
        }
        final up = _walkFrom!.normalized();
        final to = up * c._radius + _walkDir! * (walkSpeed * t);
        _put(to);
    }
  }

  /// El recorrido: [walkTime] s a [walkSpeed] u/s (corriendo rápido o
  /// planeando bajo), cada cuadro anotado.
  static const walkTime = 40.0, walkSpeed = 12.0;
  final _walking = _Frames('al recorrer 480 u a 12 u/s (40 s)');
  vm.Vector3? _walkFrom, _walkDir;
  int _walkSets = 0, _walkGlows = 0, _seenSets = 0, _seenGlows = 0;
  int _worstSet = 0, _worstGlow = 0;
  final List<String> _walkLines = [];

  /// Si el cuadro que acaba de terminar en [f] pasó 33 ms, anota cuánto
  /// fue de cada parte (hasta 12 por tramo): las de picar, las cuevas
  /// puestas, las plantas de cueva y los trozos mostrados en ese cuadro.
  void _slowIn(_Frames f, String what, List<String> out) {
    final sets = c.setCavesCount, glows = c.camp.caveGlowCount;
    final setNow = sets != _seenSets, glowNow = glows != _seenGlows;
    final shows = c.showCount - _seenShows, showMs = (c.showUs - _seenShowUs) / 1000;
    _seenSets = sets;
    _seenGlows = glows;
    _seenShows = c.showCount;
    _seenShowUs = c.showUs;
    if (setNow) _worstSet = math.max(_worstSet, c.lastSetCavesUs);
    if (glowNow) _worstGlow = math.max(_worstGlow, c.camp.lastCaveGlowUs);
    final ms = f.lastMs;
    if (ms < 33 || out.length >= 12) return;
    final laps = c.lastLaps.entries
        .where((e) => e.value > 1000)
        .map((e) => '${e.key} ${(e.value / 1000).toStringAsFixed(0)}')
        .join(', ');
    final dig = c.lastLaps.values.fold<int>(0, (a, b) => a + b) / 1000;
    final extra = (setNow ? c.lastSetCavesUs / 1000 : 0) +
        (glowNow ? c.camp.lastCaveGlowUs / 1000 : 0) +
        showMs;
    out.add('ojo    Cuadro de ${ms.toStringAsFixed(0)} ms $what '
        '(${_clock.toStringAsFixed(1)} s)'
        '${laps.isEmpty ? '' : ': $laps ms'}'
        '${setNow ? '; cuevas puestas ${(c.lastSetCavesUs / 1000).toStringAsFixed(0)} ms' : ''}'
        '${glowNow ? '; plantas de cueva ${(c.camp.lastCaveGlowUs / 1000).toStringAsFixed(0)} ms' : ''}'
        '${shows > 0 ? '; $shows trozos mostrados ${showMs.toStringAsFixed(0)} ms' : ''}'
        '; fuera de picar ${(ms - dig - extra).toStringAsFixed(0)} ms'
        ' [juego: ${_gameLaps()}]');
  }

  int _seenShows = 0, _seenShowUs = 0;

  /// Las partes del cuadro del juego de más de 2 ms, el tick, el render y
  /// las compilaciones de pipeline.
  String _gameLaps() {
    final l = c.game.lastLaps;
    final parts = [
      for (final e in l.entries)
        if (e.key == '#builds'
            ? e.value > 0
            : (!e.key.startsWith('#') && (e.value > 2 || e.key == 'tick')))
          '${e.key} ${e.value.toStringAsFixed(e.key.startsWith('#') ? 0 : 1)}',
    ];
    return parts.join(', ');
  }
  final List<String> _enterLines = [], _stillLines = [];

  void _walkSlow() => _slowIn(_walking, 'al recorrer', _walkLines);

  /// La luz de la superficie en cada foto (exposición y cielo).
  final Map<String, (double, double)> _surfaceLight = {};

  /// La cámara en la superficie, de costado sobre el lugar de partida,
  /// mirando el prado (a las 11; las de noche, a las 23).
  void _surfaceView() {
    final home = _home!.normalized();
    final (e1, e2) = CavernDecor.axes(home);
    final eye = (home * c._radius + e1 * 2.5 + e2 * 0.5).normalized();
    _eye = eye * (c.surfaceAt(eye) + 1.2);
    _look = home * (c.surfaceAt(home) + 0.6) - e1 * 3.0;
    c.game.setHour(11);
  }

  void _shot(String when) {
    final sc = c.game.scene;
    _surfaceLight[when] = (sc.exposure, sc.environmentIntensity);
    _lines.add('       Superficie $when: hora '
        '${c.game.hour.value.toStringAsFixed(1)}');
    _write('estado.txt', 'superficie_$when');
  }

  /// Si la superficie quedó igual antes y después de la cueva.
  String _sameSurface() {
    final out = <String>[];
    var same = true;
    for (final when in ['dia', 'noche']) {
      final a = _surfaceLight['${when}_antes'], b = _surfaceLight['${when}_despues'];
      if (a == null || b == null) return 'falla  Faltan fotos de la superficie';
      same &= (a.$1 - b.$1).abs() < 0.005 && (a.$2 - b.$2).abs() < 0.005;
      out.add('$when: exposición ${a.$1.toStringAsFixed(3)} → '
          '${b.$1.toStringAsFixed(3)}, cielo ${a.$2.toStringAsFixed(3)} → '
          '${b.$2.toStringAsFixed(3)}');
    }
    return '${same ? 'bien ' : 'falla'}  Superficie antes y después de la '
        'cueva: ${out.join('; ')}';
  }

  /// Los cuadros lentos al cavar, con en qué se fue el tiempo.
  final List<String> _slow = [];
  int _hitUs = 0;

  /// Si el cuadro que acaba de terminar pasó 50 ms, anota cuánto fue de
  /// los golpes y de cada parte de picar; lo que falta es del resto del
  /// juego (dibujo, otras partes).
  void _slowFrame() {
    final ms = _digging.lastMs;
    if (ms < 50 || _slow.length >= 8) return;
    final laps = c.lastLaps.entries
        .where((e) => e.value > 1000)
        .map((e) => '${e.key} ${(e.value / 1000).toStringAsFixed(0)}')
        .join(', ');
    final dig = (_hitUs + c.lastLaps.values.fold(0, (a, b) => a + b)) / 1000;
    _slow.add('ojo    Cuadro de ${ms.toStringAsFixed(0)} ms al cavar (golpe '
        '$_hits): golpes ${(_hitUs / 1000).toStringAsFixed(0)} ms'
        '${laps.isEmpty ? '' : ', $laps ms'}; fuera de picar '
        '${(ms - dig).toStringAsFixed(0)} ms');
  }

  void _next() {
    _phase++;
    _at = _clock;
  }

  /// La sala con poza más cercana entre las cuevas cargadas; en los
  /// primeros 18 viajes, solo las de radio ≥ 5 u (las grandes, `picar.md`
  /// §15.3), para que la foto muestre una de esas si las hay.
  CavernDecor? _nearestPool() {
    final minR = _trips < 18 ? 5.0 : 0.0;
    final me = c._me;
    CavernDecor? best;
    var bestD = double.infinity;
    for (final op in c._ops?.natural ?? const <DigOp>[]) {
      if (!CavernDecor.isHall(op) || op.radius < minR) continue;
      final d = op.center.distanceTo(me);
      if (d >= bestD) continue;
      final decor = CavernDecor.of(op,
          entrance: CavernDecor.entranceOf(c._ops!.natural, op),
          shape: CavernDecor.shapeOf(c._ops!.natural, op));
      if (decor.pool == null) continue;
      best = decor;
      bestD = d;
    }
    if (best != null) {
      _lines.add(
        'bien   Caverna con poza a ${bestD.toStringAsFixed(0)} u '
        '(sala de ${best.hall.radius.toStringAsFixed(2)} u de ancho y '
        '${best.hall.rise.toStringAsFixed(2)} de alto, '
        '${best.flowers.length} flores, cascada de '
        '${best.fallWidth.toStringAsFixed(2)} u) tras $_trips viajes',
      );
    }
    return best;
  }

  void _travel() {
    final up = c._me.normalized();
    final (e1, _) = CavernDecor.axes(up);
    final to = (up * c._radius + e1 * 150.0).normalized();
    _put(to);
  }

  /// La cámara en el borde de la sala, por donde entra el túnel, a la
  /// altura de los ojos del viajero, mirando la cascada con la poza en
  /// el cuadro; el viajero al lado (da la escala). Si no se halla la
  /// entrada, del otro lado de la cascada, lo más atrás que deje la
  /// piedra. Anota qué hay en el primer metro delante de la cámara.
  void _enter(CavernDecor d) {
    final hall = d.hall;
    final big = hall.radius;
    final up = hall.center.normalized();
    final top = d.fall.first, foot = d.fall.last;
    final toFall = (foot - hall.center)..sub(up * (foot - hall.center).dot(up));
    toFall.normalize();
    var look = foot + (top - foot) * 0.45;
    vm.Vector3? eye;
    var how = '';
    // Primero desde un borde de la sala, alto, mirando en diagonal hacia
    // abajo a la poza: entera abajo, la cascada a un costado y el techo
    // o un lóbulo arriba (pedido del orquestador tras cueva_v21).
    final edge = _edgeEye(d, toFall);
    if (edge != null) {
      eye = edge.$1;
      look = edge.$2;
      how = edge.$3;
    }
    final tunnel =
        CavernDecor.entranceOf(c._ops?.natural ?? const <DigOp>[], d.hall);
    // Primero, la esfera del túnel desde la que se ve la cascada sin
    // piedra por medio más cerca de [_photoReach] u (con 50° de alto y la
    // sala de ~8 u, de más cerca la cascada llena el cuadro; de más lejos
    // el túnel la enmarca chiquita).
    final natural = c._ops?.natural ?? const <DigOp>[];
    final at = natural.indexOf(hall);
    var miss = double.infinity;
    for (var k = at - 1; eye == null && k >= 0 && k >= at - 40; k--) {
      final o = natural[k];
      if (CavernDecor.isHall(o)) break;
      final ou = o.center.normalized();
      for (final f in const [0.45, 0.25, 0.05]) {
        final e = o.center + ou * (o.radius * f);
        final off = (e.distanceTo(look) - _photoReach).abs();
        if (off >= miss || !_clear(e, 0.25) || !_seen(e, look)) continue;
        miss = off;
        eye = e;
        how = 'entrada del túnel, a ${e.distanceTo(hall.center).toStringAsFixed(1)} '
            'u del centro de la sala, ${(at - k)} esferas atrás';
        break;
      }
    }
    if (tunnel != null && eye == null) {
      // Lo más atrás que se pueda, ya adentro del túnel (con 50° de alto
      // y la sala de ~8 u, de más cerca la cascada llena el cuadro), y lo
      // más alto que deje su techo.
      for (var s = 2.4; s >= 0.35 && eye == null; s -= 0.05) {
        final q = hall.center + tunnel * (big * s);
        if (!_air(q)) continue;
        final dir = q.normalized();
        final floor = _floorBelow(dir, q.length);
        for (final lift in _eyeHeights) {
          final e = dir * (floor + lift);
          if (!_clear(e, 0.25)) continue;
          eye = e;
          how = 'entrada del túnel, a ${(s * big).toStringAsFixed(1)} u del '
              'eje y ${lift.toStringAsFixed(2)} u sobre el piso';
          break;
        }
      }
    }
    if (eye == null) {
      for (var s = 0.85; s >= 0.2 && eye == null; s -= 0.05) {
        final e = hall.center - toFall * (big * s) - up * (big * 0.05);
        if (_clear(e, _clearance)) {
          eye = e;
          how = 'sin entrada: del otro lado, a ${(s * big).toStringAsFixed(1)} '
              'u del eje';
        }
      }
    }
    eye ??= hall.center - toFall * (big * 0.3);
    if (how.isEmpty) how = 'de respaldo, sin aire libre alrededor';
    _eye = eye;
    // La cascada en un tercio del cuadro (16° al costado), mirando a la
    // mitad de su caída: la poza abajo y el techo arriba. Desde el borde
    // ya mira a la poza, con la cascada a un costado: sin giro.
    final eyeUp = eye.normalized();
    final toLook = look - eye;
    final rise = toLook.dot(eyeUp);
    final h = toLook - eyeUp * rise;
    final reach = h.length;
    h.normalize();
    final across = eyeUp.cross(h)..normalize();
    final yaw = edge != null ? 0.0 : 16 * math.pi / 180;
    _look = eye +
        (h * math.cos(yaw) + across * math.sin(yaw)) * reach +
        eyeUp * rise;
    if (edge != null) {
      // Dónde cae la cascada en el cuadro (grados al costado del centro;
      // el borde está a ±40°) y cuánto baja la mirada.
      final f = (foot - eye)..sub(eyeUp * (foot - eye).dot(eyeUp));
      final side = math.atan2(f.dot(across), f.dot(h)) * 180 / math.pi;
      final down = math.atan2(-rise, reach) * 180 / math.pi;
      _lines.add(
        '${side.abs() > 8 && side.abs() < 36 ? 'bien ' : 'ojo  '}  '
        'Desde el borde: la cascada a ${side.toStringAsFixed(0)}° del '
        'centro, mirando ${down.toStringAsFixed(0)}° hacia abajo',
      );
    }
    final wide = d.fallWidth * CavernMeshes.fallFootWidth;
    final share = wide / (2 * reach * math.tan(_hFov / 2));
    _lines.add(
      '${share <= 0.26 ? 'bien ' : 'ojo  '}  La cascada ocupa '
      '${(share * 100).toStringAsFixed(0)} % del ancho del cuadro '
      '(${wide.toStringAsFixed(1)} u abajo, a ${reach.toStringAsFixed(1)} u)',
    );
    _lines.add(
      '${how.startsWith('entrada') || how.startsWith('borde') || how.startsWith('boca') ? 'bien ' : 'ojo  '}  Cámara: $how; '
      'cascada de ${top.distanceTo(foot).toStringAsFixed(1)} u, poza de '
      'radio ${d.pool!.radius.toStringAsFixed(1)} u',
    );
    _lines.add(_ahead(eye, look));
    // El viajero adelante y apenas al costado: en el tercio de abajo del
    // cuadro, da la escala de la sala.
    final fwd = (look - eye)..sub(up * (look - eye).dot(up));
    fwd.normalize();
    final side = up.cross(fwd)..normalize();
    final stand = (eye + fwd * 1.8 + side * 0.35).normalized();
    final floor = _floorBelow(stand, eye.length);
    final want = stand * (floor + TravelerBody.feetBelowCenter + 0.02);
    c.game.carry(want - c.game.localState.rider.position);
  }

  /// La cámara desde un borde de la sala [d] (o la boca del túnel que
  /// entra a ella): lo más alta y lejos de la poza que deje la pared,
  /// corrida de quedar enfrente de la cascada para que caiga a un costado
  /// del cuadro. Mira hacia la poza con la inclinación justa para que su
  /// orilla cercana quede al pie del cuadro (25° de medio alto), entre 12°
  /// y 36° hacia abajo: el techo o la pared de enfrente entra arriba. Con
  /// aire alrededor y vista libre a la poza y a la cascada. Anota en
  /// [_lines] cuántos puntos probó y por qué los descartó.
  (vm.Vector3, vm.Vector3, String)? _edgeEye(CavernDecor d, vm.Vector3 toFall) {
    final hall = d.hall, pool = d.pool;
    if (pool == null) return null;
    final hc = hall.center, up = hc.normalized();
    final big = hall.radius, tall = hall.rise;
    final across = up.cross(toFall)..normalize();
    final foot = d.fall.last, top = d.fall.first;
    final mid = foot + (top - foot) * 0.3;
    final aim = pool.center + (mid - pool.center) * 0.3;
    // Los puntos: anillos de la sala (hasta dentro de los lóbulos) y las
    // esferas del túnel de la entrada.
    final spots = <(vm.Vector3, String)>[];
    for (var deg = 20.0; deg <= 160.0; deg += 15) {
      for (final sign in const [1.0, -1.0]) {
        final a = math.pi + sign * (180 - deg) * math.pi / 180;
        final dir = toFall * math.cos(a) + across * math.sin(a);
        for (final f in const [1.2, 1.1, 1.0, 0.9, 0.8, 0.7, 0.6]) {
          for (final hf in const [0.6, 0.45, 0.3, 0.15, 0.0, -0.15, -0.3]) {
            spots.add((
              hc + dir * (f * big) + up * (hf * tall),
              'borde de la sala, a ${(f * big).toStringAsFixed(1)} u del eje '
                  'y ${(hf * tall).toStringAsFixed(1)} u sobre el centro, '
                  '${(180 - deg).toStringAsFixed(0)}° de la cascada',
            ));
          }
        }
      }
    }
    final natural = c._ops?.natural ?? const <DigOp>[];
    final at = natural.indexOf(hall);
    for (var k = at - 1; k >= 0 && k >= at - 16; k--) {
      final o = natural[k];
      if (CavernDecor.isHall(o)) break;
      final ou = o.center.normalized();
      for (final f in const [0.6, 0.4, 0.2, 0.0]) {
        spots.add((
          o.center + ou * (o.radius * f),
          'boca del túnel, ${at - k} esferas atrás',
        ));
      }
    }
    (vm.Vector3, vm.Vector3, String)? best;
    var bestScore = -double.infinity;
    var rock = 0, blind = 0, steep = 0, side = 0, edgeOn = 0;
    for (final (e, how) in spots) {
      if (!_clear(e, 0.3)) {
        rock++;
        continue;
      }
      if (!_seen(e, aim) || !_seen(e, mid)) {
        blind++;
        continue;
      }
      final toAim = aim - e;
      final hz = (toAim - up * toAim.dot(up))..normalize();
      // La orilla cercana de la poza, al pie del cuadro.
      final near = pool.center - hz * (pool.radius * 0.95);
      final dn = near - e;
      final nearDown =
          math.atan2(-dn.dot(up), (dn - up * dn.dot(up)).length) * 180 / math.pi;
      final pitch = math.max(12.0, nearDown - 23);
      if (pitch > 36) {
        steep++;
        continue;
      }
      // La cascada a un costado del cuadro (no al medio ni afuera).
      final sd = up.cross(hz)..normalize();
      final fv = (foot - e)..sub(up * (foot - e).dot(up));
      final yaw = math.atan2(fv.dot(sd), fv.dot(hz)).abs() * 180 / math.pi;
      if (yaw < 6 || yaw > 36) {
        side++;
        continue;
      }
      // La cascada de frente (su lámina mira al centro de la sala): de
      // canto se veía como una hoja fina.
      final toEye = (e - foot)..sub(up * (e - foot).dot(up));
      final face = (hc - foot)..sub(up * (hc - foot).dot(up));
      if (toEye.normalized().dot(face.normalized()) < math.cos(math.pi * 50 / 180)) {
        edgeOn++;
        continue;
      }
      final fits = pool.radius < e.distanceTo(pool.center) * 0.75;
      // Menos inclinación: el techo o la pared de enfrente entra arriba.
      final score = (fits ? 10.0 : 0.0) +
          e.distanceTo(aim) * 0.5 +
          (e - hc).dot(up) * 0.3 -
          (pitch - 14).abs() / 5 -
          (yaw - 20).abs() / 15;
      if (score <= bestScore) continue;
      bestScore = score;
      final p = pitch * math.pi / 180;
      best = (
        e,
        e + (hz * math.cos(p) - up * math.sin(p)) * 6,
        '$how${fits ? '' : ' (la poza no cabe entera)'}',
      );
    }
    _lines.add('       Borde: ${spots.length} puntos; en piedra $rock, sin '
        'vista $blind, muy empinados $steep, cascada fuera de lado $side, '
        'cascada de canto $edgeOn');
    return best;
  }

  /// La cámara sobre el piso (u), la más alta que quepa: atrás, en el
  /// túnel, para ver la sala (a 0,3 u, la de los ojos, el borde de la
  /// poza tapaba el pie de la cascada; a 1,3 u la poza llenaba la mitad
  /// de abajo y no se veía el techo).
  static const _eyeHeights = [2.0, 1.6, 1.2, 0.9, 0.6];

  /// Si de [from] a [to] es todo aire (cada 0,1 u).
  bool _seen(vm.Vector3 from, vm.Vector3 to) {
    final d = to - from;
    final n = (d.length / 0.1).ceil();
    for (var k = 1; k < n; k++) {
      if (!_air(from + d * (k / n))) return false;
    }
    return true;
  }

  /// Qué hay en el primer metro delante de la cámara y si algo tapa la
  /// vista hasta la cascada.
  String _ahead(vm.Vector3 eye, vm.Vector3 look) {
    final d = (look - eye)..normalize();
    final reach = eye.distanceTo(look);
    for (var t = 0.05; t < reach; t += 0.05) {
      final p = eye + d * t;
      if (_air(p)) continue;
      final m = c._materialAtPoint(p).name;
      return t <= 1
          ? 'ojo    En el primer metro: $m a ${t.toStringAsFixed(2)} u '
                '(tapa la vista)'
          : 'ojo    El primer metro libre, pero $m a ${t.toStringAsFixed(1)} '
                'u tapa la cascada (a ${reach.toStringAsFixed(1)} u)';
    }
    return 'bien   El primer metro y la vista hasta la cascada '
        '(${reach.toStringAsFixed(1)} u): aire';
  }

  /// Cuántos trozos de la sala ya tienen su malla.
  String _meshed(DigOp hall) {
    final ks = c.ops.touched(hall);
    final done = ks.where(c.chunkMeshed).length;
    return '${done == ks.length ? 'bien ' : 'ojo  '}  Trozos de la sala '
        'mallados: $done de ${ks.length}';
  }

  static const _clearance = 0.9;

  /// La distancia buscada de la cámara a la cascada (u).
  static const _photoReach = 7.5;

  /// El campo de visión horizontal de la cámara (50° de alto, 16:9 menos
  /// la barra: ~81°).
  static const _hFov = 81 * math.pi / 180;

  /// Si [p] es aire y también a [gap] u en las 6 direcciones.
  bool _clear(vm.Vector3 p, double gap) {
    if (!_air(p)) return false;
    final up = p.normalized();
    final (e1, e2) = CavernDecor.axes(up);
    for (final o in [up, -up, e1, -e1, e2, -e2]) {
      if (!_air(p + o * gap)) return false;
    }
    return true;
  }

  /// Aire de verdad en [p]: la densidad (el material no lo dice: en lo
  /// picado sigue dando el de la capa).
  bool _air(vm.Vector3 p) {
    final f = VoxelGrid.faceUv(p.normalized());
    final base = c._b.radiusAt(f.face, f.u, f.v);
    final list = c._opsOf(VoxelGrid.chunkAtUv(f.face, f.u, f.v));
    return DigOps.densityWith(base, p.x, p.y, p.z, list) < 0;
  }

  /// El piso bajo [from] (radio) en la dirección [d]: la primera
  /// superficie de abajo (no la del suelo de encima de la cueva).
  double _floorBelow(vm.Vector3 d, double from) {
    final f = VoxelGrid.faceUv(d);
    final base = c._b.radiusAt(f.face, f.u, f.v);
    final list = c._opsOf(VoxelGrid.chunkAtUv(f.face, f.u, f.v));
    double dens(double r) =>
        DigOps.densityWith(base, d.x * r, d.y * r, d.z * r, list);
    return DigOps.surfaceBelow(dens, from, base - DigOps.maxDepth - 0.6) ??
        from;
  }

  /// Busca cerca un lugar donde un pozo de 2 u de ancho y ≤ 4 u de hondo
  /// da con mena, lo cava hasta tocarla y mira desde arriba.
  bool _shaft() {
    final up0 = _home!.normalized();
    final (e1, e2) = CavernDecor.axes(up0);
    final offsets = <(double, double)>[
      for (var i = -3; i <= 3; i++)
        for (var j = -3; j <= 3; j++)
          if (i * i + j * j <= 9) (i * 0.33, j * 0.33),
    ];
    for (var ring = 0; ring < 12; ring++) {
      for (var k = 0; k < (ring == 0 ? 1 : 8); k++) {
        final a = k * math.pi / 4;
        final at =
            (up0 * c._radius +
                    e1 * (ring * 3.0 * math.cos(a)) +
                    e2 * (ring * 3.0 * math.sin(a)))
                .normalized();
        final hit = _oreUnder(at, e1, e2, offsets);
        if (hit == null) continue;
        final (ore, depth) = hit;
        _put(at);
        _site = (at: at, ore: ore, depth: depth, ring: ring * 3.0);
        _steps = _digSteps(at, e1, e2, offsets, depth).iterator;
        return true;
      }
    }
    return false;
  }

  /// El pozo ya cavado: lo anota y mira desde arriba.
  void _shaftDone() {
    final s = _site!;
    final at = s.at;
    final (e1, e2) = CavernDecor.axes(at);
    final base = c._baseAtDir(at);
    final floor = c.surfaceAt(at);
    _lines.add(
      'bien   Pozo a ${s.ring.toStringAsFixed(0)} u: '
      '$_hits golpes, fondo a ${(base - floor).toStringAsFixed(2)} u, '
      'mena ${s.ore.name} a ${s.depth.toStringAsFixed(2)} u',
    );
    // Parado en el fondo, la cámara arriba al borde mirando adentro.
    final want = at * (floor + TravelerBody.feetBelowCenter + 0.02);
    c.game.carry(want - c.game.localState.rider.position);
    _eye = at * (base + 1.6) + e1 * 1.5 + e2 * 0.4;
    _look = at * (floor + 0.15);
  }

  /// La primera mena bajo [at] en el pozo (≤ 4 u), con su hondura.
  (DigMaterial, double)? _oreUnder(
    vm.Vector3 at,
    vm.Vector3 e1,
    vm.Vector3 e2,
    List<(double, double)> offsets,
  ) {
    final base = c._baseAtDir(at);
    for (var dep = 0.9; dep <= 4; dep += 0.15) {
      for (final (x, z) in offsets) {
        if (x * x + z * z > 0.45) continue;
        final p = at * (base - dep) + e1 * x + e2 * z;
        final m = c._materialAtPoint(p);
        if (m == DigMaterial.copper ||
            m == DigMaterial.iron ||
            m == DigMaterial.crystal) {
          return (m, dep);
        }
      }
    }
    return null;
  }

  /// Los golpes del pozo, de a uno: cada columna hasta [depth] u o hasta
  /// asomar una mena, de a 0,15 u, saltando lo ya abierto (cuenta los
  /// golpes dados).
  Iterable<int> _digSteps(vm.Vector3 at, vm.Vector3 e1, vm.Vector3 e2,
      List<(double, double)> offsets, double depth) sync* {
    var n = 0;
    for (final (x, z) in offsets) {
      final d = (at * c._radius + e1 * x + e2 * z).normalized();
      final base = c._baseAtDir(d);
      for (var dep = 0.1; dep <= depth - 0.1; dep += 0.15) {
        final center = d * (base - dep);
        if (_air(center)) continue;
        final m = c._materialAtPoint(center);
        if (m == DigMaterial.copper ||
            m == DigMaterial.iron ||
            m == DigMaterial.crystal) {
          break;
        }
        if (c.digAt(center,
                power: 20, at: center + d * 0.1, toInventory: false) !=
            null) {
          yield ++n;
        }
      }
    }
  }

  void _put(vm.Vector3 to) {
    final d = to.normalized();
    final want = d * (c.surfaceAt(d) + TravelerBody.feetBelowCenter + 0.02);
    c.game.carry(want - c.game.localState.rider.position);
  }

  void _end() {
    final head = 'Foto de cueva: ${_decor == null ? 'sin caverna' : 'caverna'}';
    _write('foto_cueva.txt', '$head\n${_lines.join('\n')}\n');
    _eye = _look = null;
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

/// Los cuadros de un tramo de la prueba (reloj real): media y peor.
class _Frames {
  _Frames(this.name);

  final String name;
  final List<double> _dts = [];
  final Stopwatch _sw = Stopwatch();

  /// Un cuadro más: el tiempo real desde el anterior (no el dt del juego,
  /// que puede venir recortado).
  void add(double _) {
    if (_sw.isRunning) _dts.add(_sw.elapsedMicroseconds / 1e6);
    _sw
      ..reset()
      ..start();
  }

  /// Vuelve a medir desde ahora (sin contar lo que pasó desde el último
  /// cuadro, p. ej. una búsqueda de la prueba).
  void restart() {
    _sw
      ..reset()
      ..start();
  }

  /// El último cuadro (ms).
  double get lastMs => _dts.isEmpty ? 0 : _dts.last * 1000;

  String report() {
    if (_dts.isEmpty) return 'ojo    Cuadros $name: ninguno';
    final total = _dts.reduce((a, b) => a + b);
    final worst = _dts.reduce(math.max) * 1000;
    final slow = _dts.where((d) => d > 1 / 58).length;
    final fps = _dts.length / total;
    // El reparto: si pasan de 17,2 ms por poco (el reloj del juego
    // baila alrededor de 16,7) o son tirones de verdad.
    final sorted = [..._dts]..sort();
    String pct(double q) =>
        (sorted[((sorted.length - 1) * q).round()] * 1000).toStringAsFixed(1);
    final over20 = _dts.where((d) => d > 0.020).length;
    final over25 = _dts.where((d) => d > 0.025).length;
    return '${fps >= 58 && worst < 34 ? 'bien ' : 'ojo  '}  Cuadros $name: '
        '${_dts.length}, ${fps.toStringAsFixed(1)} FPS de media, peor '
        '${worst.toStringAsFixed(1)} ms, $slow sobre 17,2 ms '
        '($over20 sobre 20, $over25 sobre 25; mediana ${pct(0.5)}, '
        'p90 ${pct(0.9)}, p95 ${pct(0.95)}, p98 ${pct(0.98)}, p99 ${pct(0.99)} ms)';
  }
}
