part of 'dig_controller.dart';

/// `--foto-cueva <carpeta>` con `ALAS_FOTO_V2=1` (`cuevas_v2.md` §12):
/// busca cerca la caverna «queso» más ancha, deja al viajero en su piso
/// (así se cargan las secciones como al jugar) y saca `caverna_queso`
/// (vista amplia), `caverna_techo` (mirando arriba), `tunel_espagueti`, `mena_pared` y `entrada` (una boca
/// con bajada, desde afuera). Después camina 10 s por la caverna y salta
/// de la superficie a la cueva, midiendo los cuadros. Escribe cada nombre
/// en `estado.txt` para que un script de afuera saque la foto, «fin» al
/// final, y lo medido en `foto_v2.txt`.
///
/// Con `ALAS_CUEVAS_V3=1` (`cuevas_v3.md` §6.1, paso 4) la misma prueba
/// sobre las cuevas v3: la caverna es la sala (o la galería) más ancha de
/// la red cerca, la boca es una de §5.2 y se suma el vuelo bajo tierra a
/// 25 u/s por una galería (las metas de §6). Escribe `foto_v3.txt`.
class _CaveV2PhotoRun {
  _CaveV2PhotoRun(this.c);

  final DigController c;

  /// Si se pidió esta prueba.
  static final wanted = Platform.environment['ALAS_FOTO_V2'] == '1';

  double _clock = 0, _at = 0;
  int _phase = 0, _shot = 0;
  bool _hooked = false;
  vm.Vector3? _eye, _look, _lamp;

  /// Dónde poner al ave (sin jinete) en cada foto, por número de foto.
  final Map<int, vm.Vector3> _birdAt = {};
  final List<String> _lines = [];
  final List<
      ({
        String name,
        vm.Vector3 eye,
        vm.Vector3 look,
        vm.Vector3? lamp,
        vm.Vector3 stand,
      })> _plan = [];
  final _frames = _Frames('durante las fotos');
  final _walkFrames = _Frames('caminando por la caverna');
  final _walkLow = _Frames('caminando a 0,7 de resolución (5 s)');
  final _walkNoHalo = _Frames('caminando sin la oclusión (5 s)');

  /// La espera de la foto de ahora: mallas vistas y desde cuándo quieto.
  int _shotBuilds = -1;
  bool _discarded = false;

  /// Las fotos con la cámara de 3.ª del juego (sin [_eye]).
  final _freeCam = <int>{};
  double _shotQuiet = 0, _shotWait = 0;

  /// Caminando: la suma de tick, render y draws de todos los cuadros y de
  /// los de más de 20 ms (¿qué los hace lentos?).
  final _lapSum = <String, double>{}, _lapSlow = <String, double>{};
  int _lapN = 0, _lapSlowN = 0;

  int _walkT0 = 0, _lastBuilds = 0, _arrivals = 0, _arrivalsSlow = 0;
  int _rebuilds0 = 0, _empty0 = 0;
  double? _walkStart;
  int _quietBuilds = -1;
  double _quietAt = 0;

  /// Los hilos del motor caminando: build (hilo del juego), raster y el
  /// total de cada cuadro, en medianas y p90.
  String _walkThreads(List<FrameTiming> ts) {
    if (ts.isEmpty) return '       Hilos caminando: sin datos';
    double ms(Duration d) => d.inMicroseconds / 1000;
    String q(List<double> v, double f) {
      v.sort();
      return v[((v.length - 1) * f).round()].toStringAsFixed(1);
    }

    final b = [for (final t in ts) ms(t.buildDuration)];
    final r = [for (final t in ts) ms(t.rasterDuration)];
    final tot = [for (final t in ts) ms(t.totalSpan)];
    final bs = b.where((x) => x > 14).length;
    return '       Hilos caminando (${ts.length}): build mediana ${q([...b], 0.5)}, '
        'p90 ${q([...b], 0.9)}, $bs sobre 14 ms; raster mediana '
        '${q([...r], 0.5)}, p90 ${q([...r], 0.9)}; total mediana '
        '${q([...tot], 0.5)}, p90 ${q([...tot], 0.9)} ms. Mallas llegadas: '
        '$_arrivals ($_arrivalsSlow en cuadros de más de 20 ms; '
        '${c.sectionRebuilds - _rebuilds0} re-malladas, '
        '${c.sectionEmpty - _empty0} vacías)';
  }

  /// El cuadro anterior, que espera el render que le toca (ver
  /// [_walkLaps]).
  (double, Map<String, double>)? _walkPend;

  /// Las partes finas de los sistemas ([SubLaps]) desde el último
  /// [_walkLaps]: sin `--medir` nadie las junta.
  final Map<String, double> _subLaps = {};

  void _walkLaps(double dt) {
    SubLaps.sink ??= (name, ms) => _subLaps[name] = (_subLaps[name] ?? 0) + ms;
    // [dt] es el hueco que llenó el cuadro anterior: su tick está en
    // `lastLaps`, pero el render de `lastLaps` es el de un cuadro antes (las
    // estadísticas del render llegan al cuadro siguiente). Así que cada
    // hueco se anota con su tick ahora y su render en la llamada que viene
    // (Criaturas, 2026-12-14: antes «los lentos» eran el cuadro liviano de
    // después).
    final g = c.game.lastLaps;
    final pend = _walkPend;
    if (pend != null) {
      pend.$2['render'] = g['render'] ?? 0;
      pend.$2['#draws'] = g['#draws'] ?? 0;
      _walkLapsOf(pend.$1, pend.$2);
    }
    // Lo del juego y lo que pasa fuera del tick: aplicar mallas del picado
    // y rehacer parches del terreno por los hundidos.
    final l = {...g, ...c.applyLaps, ..._subLaps}
      ..remove('render')
      ..remove('#draws');
    _subLaps.clear();
    // El costo de cada pase de render (CPU) y sus draws, como `--medir`.
    if (c.game.scene.renderStats.latest case final r?) {
      for (final v in r.views) {
        for (final pass in v.passes) {
          final k = 'pase ${pass.name}';
          l[k] = (l[k] ?? 0) + pass.cpuMicros / 1000;
          final d = '#d ${pass.name}';
          l[d] = (l[d] ?? 0) + pass.counters.draws;
        }
      }
    }
    l['terreno fuera'] = TerrainRenderer.rebuildApplyMs;
    l['#parches'] = TerrainRenderer.rebuiltPatches.toDouble();
    l['#hundidos'] = TerrainRenderer.sinkChanges.toDouble();
    c.applyLaps.clear();
    TerrainRenderer.rebuildApplyMs = 0;
    TerrainRenderer.rebuiltPatches = 0;
    TerrainRenderer.sinkChanges = 0;
    _walkPend = (dt, l);
  }

  void _walkLapsOf(double dt, Map<String, double> l) {
    final slow = dt > 0.020;
    final got = c.sectionBuilds - _lastBuilds;
    _lastBuilds = c.sectionBuilds;
    if (_lapN > 0) {
      _arrivals += got;
      if (slow) _arrivalsSlow += got;
    }
    _lapN++;
    if (slow) _lapSlowN++;
    for (final k in [
      'tick', 'render', '#draws', 'aplicar', 'aplicar fuera', '#mallas',
      '#vacias', '#KB', 'terreno fuera', '#parches', '#hundidos', '#lod',
    ]) {
      final v = l[k] ?? 0;
      _lapSum[k] = (_lapSum[k] ?? 0) + v;
      if (slow) _lapSlow[k] = (_lapSlow[k] ?? 0) + v;
    }
    for (final e in l.entries) {
      if (e.key.startsWith('#d ')) {
        _lapSum[e.key] = (_lapSum[e.key] ?? 0) + e.value;
        continue;
      }
      if (e.key.startsWith('#') || e.key == 'tick' || e.key == 'render') {
        continue;
      }
      if (slow) _lapSlow[e.key] = (_lapSlow[e.key] ?? 0) + e.value;
    }
  }

  String _walkLapsLine() {
    String avg(Map<String, double> m, int n, String k) =>
        n == 0 ? '-' : ((m[k] ?? 0) / n).toStringAsFixed(1);
    final parts = (_lapSlow.entries
            .where((e) =>
                !e.key.startsWith('#') && !{'tick', 'render'}.contains(e.key))
            .toList()
          ..sort((a, b) => b.value.compareTo(a.value)))
        .take(12)
        .map((e) => '${e.key} ${(e.value / math.max(_lapSlowN, 1)).toStringAsFixed(1)}')
        .join(', ');
    final passDraws = (_lapSum.entries.where((e) => e.key.startsWith('#d ')).toList()
          ..sort((a, b) => b.value.compareTo(a.value)))
        .map((e) => '${e.key.substring(3)} ${(e.value / math.max(_lapN, 1)).toStringAsFixed(0)}')
        .join(', ');
    return '       Caminando, media por cuadro: tick ${avg(_lapSum, _lapN, 'tick')}'
        ' ms, render ${avg(_lapSum, _lapN, 'render')} ms, '
        '${avg(_lapSum, _lapN, '#draws')} draws; en los de más de 20 ms '
        '($_lapSlowN): tick ${avg(_lapSlow, _lapSlowN, 'tick')}, render '
        '${avg(_lapSlow, _lapSlowN, 'render')}, '
        '${avg(_lapSlow, _lapSlowN, '#draws')} draws ($parts); draws por pase: $passDraws\n'
        '       Aplicar mallas, media por cuadro (en los lentos): dentro '
        '${avg(_lapSum, _lapN, 'aplicar')} (${avg(_lapSlow, _lapSlowN, 'aplicar')}) ms, '
        'fuera ${avg(_lapSum, _lapN, 'aplicar fuera')} (${avg(_lapSlow, _lapSlowN, 'aplicar fuera')}) ms; '
        'en total ${(_lapSum['#mallas'] ?? 0).round()} mallas, '
        '${(_lapSum['#vacias'] ?? 0).round()} vacías, '
        '${(_lapSum['#lod'] ?? 0).round()} cambios de resolución, '
        '${((_lapSum['#KB'] ?? 0) / 1024).toStringAsFixed(1)} MB. Terreno por '
        'los hundidos: ${(_lapSum['#hundidos'] ?? 0).round()} cambios, '
        '${(_lapSum['#parches'] ?? 0).round()} parches, '
        '${avg(_lapSum, _lapN, 'terreno fuera')} (${avg(_lapSlow, _lapSlowN, 'terreno fuera')}) ms por cuadro';
  }
  final _jumpFrames = _Frames('al saltar de la superficie a la cueva');

  /// Caminando por la superficie delante de la boca grande y por el borde
  /// del barranco (rendimiento, 2026-12-14): la cámara del juego.
  final _surfFrames = _Frames('por la superficie, boca y barranco');
  final _surfWalks = <(vm.Vector3, vm.Vector3)>[];
  int _surfT0 = 0;
  final List<FrameTiming> _timings = [];
  vm.Vector3? _center, _floor, _across;
  double _width = 0;

  String get _dir => DigController.cavePhotoDir ?? Directory.current.path;

  CaveField get _f => c._field!;

  /// Las cuevas v3, si están.
  CaveWorldV3? get _v3 => c._field?.v3;

  /// El vuelo bajo tierra a [flySpeed] u/s (§6): el camino (puntos en el
  /// aire de una galería, o la recta por la caverna en v2), cuadros con
  /// el viajero en el aire de una cueva y cuántos sin la malla de su
  /// sección.
  static const flySpeed = 25.0;
  List<vm.Vector3> _flyPath = const [];
  int _flyAir = 0, _flyMissing = 0;
  double? _flyStartGap;
  int _flyT0 = 0;
  double _flySettle = 0, _flyMissFrom = 0, _flyMissTo = 0;
  final _flyFrames = _Frames('volando bajo tierra a 25 u/s');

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
      // La antorcha del viajero, en la cámara.
      c.camp.lightHooks.add((l) {
        final lamp = _lamp;
        if (lamp == null) return;
        l.ask(this)
          ..position.setFrom(lamp)
          ..range = 8
          ..color.setValues(1, 0.62, 0.3)
          ..intensity = 4.5;
      });
    }
    final t = _clock - _at;
    _slow(dt);
    switch (_phase) {
      case 0:
        if (_clock < 20 ||
            c.game.localState.mounted ||
            c.game.localState.rider.mode != MotionMode.grounded ||
            c._field == null) {
          return;
        }
        c.game.setHour(11);
        // En 3.ª persona desde ya: la primera foto salía en 1.ª.
        c.game.firstPersonView = false;
        _next();
      case 1:
        if (t < 3) return;
        final sw = Stopwatch()..start();
        if (!_findCavern()) {
          _lines.add('falla  Ninguna caverna grande a 150 u');
          _end();
          return;
        }
        _lines.add('       Búsqueda de la caverna: ${sw.elapsedMilliseconds} ms');
        _planShots();
        _timings.clear();
        // Lo que tardó la búsqueda no es un cuadro del juego.
        _all.restart();
        _frames.restart();
        _next();
      case 2:
        _frames.add(dt);
        if (_shot >= _plan.length) {
          _lines.add(_frames.report());
          if (_onlyExits) {
            _end();
            return;
          }
          _next();
          return;
        }
        final s = _plan[_shot];
        // El viajero se queda ahí toda la foto: hasta que llegan las
        // secciones de cueva el suelo de la superficie lo subiría.
        _carry(s.stand);
        // El ave, a su lado (cada cuadro: su física la sacaría).
        final bird = _birdAt[_shot];
        if (bird != null) {
          // Guardada o descansando no se ve: se la invoca ahí (como con V;
          // llamarla la traía volando desde lejos y no llegaba a la foto).
          final st = c.game.localState;
          if (st.status != BirdStatus.tame && !st.mounted) {
            final fwd = (s.look - bird)..normalize();
            c.game.summonBird(bird, fwd);
          }
          if (!st.mounted) {
            final delta = bird - st.bird.body.position;
            c.game.carryBird(delta);
            c.game.carryBirdAnchor(delta);
          }
        }
        if (t < 0.05) {
          final free = _freeCam.contains(_shot);
          final wasFree = _shot > 0 && _freeCam.contains(_shot - 1);
          if (wasFree) c.game.look(-260, 320);
          _eye = free ? null : s.eye;
          _look = free ? null : s.look;
          _lamp = s.lamp;
          if (free) {
            c.game.followOverride(null, null, 0);
            // Mouse a un costado y arriba: la cámara baja y mira al techo.
            c.game.look(260, -320);
          }
          return;
        }
        // Lejos de la foto anterior (otra región): más tiempo para armar
        // las cuevas de allá.
        final far = _shot > 0 &&
            _plan[_shot - 1].stand.distanceTo(s.stand) > 60;
        // Y hasta que se dejen de mallar secciones 2 s (a lo sumo 40 s).
        if (c.sectionBuilds != _shotBuilds) {
          _shotBuilds = c.sectionBuilds;
          _shotQuiet = t;
        }
        final minWait = _shot == 0 || far ? 16.0 : 8.0;
        if (t < 40 && (t < minWait || t - _shotQuiet < 2)) {
          _shotWait = t + 1e-3;
        }
        final wait = _shotWait;
        if (t > wait && t - dt <= wait && _shot == 0 && !_discarded) {
          // La primera captura de la ventana sale vieja: una de descarte
          // y la de verdad 8 s después (la ventana tarda en refrescarse).
          _discarded = true;
          _write('estado.txt', 'descarte');
          _shotWait = t + 8;
          return;
        }
        if (t > wait && t - dt <= wait) {
          _lines.add('       ${s.name}: ${_sectionsLine()}');
          _lines.add('       ${s.name}, draws: ${_drawsLine()}');
          _write('estado.txt', s.name);
        }
        if (t > wait + 1.5) {
          _shot++;
          _at = _clock;
          _shotWait = 0;
          _shotQuiet = 0;
        }
      case 3:
        // Caminar 10 s por el piso de la caverna, ida y vuelta, con la
        // cámara detrás del viajero: corriendo (hasta 6,4 u/s), después de
        // que se cargó todo (la última foto fue a 760 u: recargar la
        // caverna es el salto, que se mide aparte en la fase 4).
        final floor = _floor!, across = _across!;
        final up = floor.normalized();
        if (_walkStart == null) {
          if (c.sectionBuilds != _quietBuilds) {
            _quietBuilds = c.sectionBuilds;
            _quietAt = t;
          }
          if ((t > 2 && t - _quietAt > 1) || t > 20) {
            _walkStart = t;
            _lines.add('       Antes de caminar, ${t.toStringAsFixed(1)} s '
                'cargando la caverna');
          }
        }
        final w = _walkStart == null ? 0.0 : t - _walkStart!;
        final s = math.sin(w * 0.3) * _width * 0.35;
        final at = _floorAt(floor + across * s) ?? floor;
        _carry(at);
        _eye = at + up * 1.6 - across * 3;
        _look = at + across * 4 + up * 0.8;
        _lamp = at + up * 1.2;
        if (_walkStart != null && w > 1 && w <= 11) {
          _walkFrames.add(dt);
          _walkLaps(dt);
        }
        // Después, el mismo paseo a 0,7 de resolución (¿es el relleno de
        // la GPU?) y sin la oclusión por conectividad.
        if (_walkStart != null && w > 1 && w - dt <= 1) {
          _walkT0 = _timings.length;
          _rebuilds0 = c.sectionRebuilds;
          _empty0 = c.sectionEmpty;
        }
        if (_walkStart != null && w > 11 && w - dt <= 11) {
          _lines.add(_walkFrames.report());
          _lines.add('       Al terminar de caminar: ${_sectionsLine()}');
          _lines.add(_walkLapsLine());
          _lines.add(_walkThreads(_timings.sublist(
              math.min(_walkT0, _timings.length))));
          c.game.renderScale.value = 0.7;
        }
        if (_walkStart != null && w > 12 && w <= 17) _walkLow.add(dt);
        if (_walkStart != null && w > 17 && w - dt <= 17) {
          _lines.add(_walkLow.report());
          c.game.renderScale.value = 1;
          _lines.add('       Con la oclusión: ${_sectionsLine()}');
          DigController.occlusion = false;
        }
        if (_walkStart != null && w > 20 && w - dt <= 20) {
          _lines.add('       Sin la oclusión: ${_sectionsLine()}');
        }
        if (_walkStart != null && w > 18 && w <= 23) _walkNoHalo.add(dt);
        if (_walkStart != null && w > 23) {
          DigController.occlusion = true;
          _lines.add(_walkNoHalo.report());
          _next();
        }
      case 4:
        // Salto: a la superficie 5 s, y de golpe a la caverna.
        final up = _floor!.normalized();
        if (t < 0.05) {
          _eye = null;
          _look = null;
          _lamp = null;
          c.game.followOverride(null, null, 0);
          _put(up);
          return;
        }
        if (t > 5 && t - dt <= 5) _carry(_floor!);
        if (t > 5) _jumpFrames.add(dt);
        if (t > 12) {
          _lines.add(_jumpFrames.report());
          _lines.add(_threads());
          _lines.add('       Secciones: ${c.sectionBuilds} malladas (la última '
              '${(c.lastSectionUs / 1000).toStringAsFixed(1)} ms en el isolate)');
          _next();
        }
      case 5:
        // Vuelo bajo tierra a 25 u/s por el camino (ida), sin esperar a
        // nada: ¿la sección bajo los pies tiene malla?
        final path = _flyPath;
        if (path.length < 2) {
          _lines.add('ojo    Sin camino para volar bajo tierra');
          _next();
          return;
        }
        // v3: el camino es la galería más larga de la región, que puede
        // quedar lejos de la caverna. Llegar ahí es un salto (como
        // reaparecer): 3 s quieto en la punta antes de volar, como en v2,
        // donde el vuelo arranca en la caverna donde ya estaba.
        if (_flyStartGap == null) {
          _flyStartGap = c._me.distanceTo(path.first);
          _flySettle = _flyStartGap! > 20 ? 3.0 : 0.0;
        }
        if (t < _flySettle) {
          final up0 = path.first.normalized();
          _carry(path.first - up0 * TravelerBody.feetBelowCenter);
          _eye = path.first - (path[1] - path.first).normalized() * 2 + up0 * 0.4;
          _look = path[1];
          _lamp = path.first;
          return;
        }
        final s = (t - _flySettle) * flySpeed;
        final i = s.floor();
        if (i >= path.length - 1) {
          _lines.add(_flyFrames.report());
          _lines.add(_walkLapsLine().replaceFirst('Caminando', 'Volando'));
          _lines.add(_walkThreads(_timings.sublist(
                  math.min(_flyT0, _timings.length)))
              .replaceFirst('caminando', 'volando'));
          _lines.add('       Al terminar de volar: ${_sectionsLine()}');
          _lines.add('${_flyMissing == 0 ? 'bien ' : 'falla'}  Volando a 25 u/s: '
              '${path.length - 1} u, $_flyAir cuadros en el aire de la cueva, '
              '$_flyMissing con la sección bajo los pies sin malla'
              '${_flyMissing == 0 ? '' : ' (entre los metros ${_flyMissFrom.toStringAsFixed(0)} y ${_flyMissTo.toStringAsFixed(0)})'}; '
              'el camino arrancaba a ${_flyStartGap!.toStringAsFixed(0)} u '
              '(${_flySettle.toStringAsFixed(0)} s quieto en la punta)');
          _next();
          return;
        }
        final p = path[i] + (path[i + 1] - path[i]) * (s - i);
        final up = p.normalized();
        final ahead = (path[i + 1] - path[i])..normalize();
        _carry(p - up * TravelerBody.feetBelowCenter);
        _eye = p - ahead * 2 + up * 0.4;
        _look = p + ahead * 4;
        _lamp = p;
        if (t - _flySettle > 0.1 && t - _flySettle - dt <= 0.1) {
          // Lo del vuelo, aparte de lo de antes.
          _lapSum.clear();
          _walkPend = null;
          _lapSlow.clear();
          _lapN = 0;
          _lapSlowN = 0;
          _flyT0 = _timings.length;
          _rebuilds0 = c.sectionRebuilds;
          _empty0 = c.sectionEmpty;
          _arrivals = 0;
          _arrivalsSlow = 0;
        }
        if (t - _flySettle > 0.1) {
          _flyFrames.add(dt);
          _walkLaps(dt);
          // A mitad del vuelo, qué se dibuja.
          if (s >= 70 && s - dt * flySpeed < 70) {
            _lines.add('       A mitad del vuelo: ${_sectionsLine()}');
            _lines.add('       A mitad del vuelo, draws: ${_drawsLine()}');
          }
          if (c._density(p) < 0) {
            _flyAir++;
            if (_meshMissing(p - up * 0.6)) {
              if (_flyMissing == 0) _flyMissFrom = s;
              _flyMissTo = s;
              _flyMissing++;
            }
          }
        }
      case 6:
        // Por la superficie: ida y vuelta delante de la boca y por el
        // borde del barranco; se miden los últimos 12 s de cada uno.
        // (18 s cada uno; los primeros 6, cargando el lugar, no cuentan.)
        final k = t ~/ 18;
        if (k >= _surfWalks.length) {
          _lines.add(_surfFrames.report());
          _lines.add(_walkLapsLine().replaceFirst('Caminando', 'Por la superficie'));
          _lines.add(_walkThreads(_timings.sublist(
                  math.min(_surfT0, _timings.length)))
              .replaceFirst('caminando', 'por la superficie'));
          _end();
          return;
        }
        if (t < 0.05) {
          // Lo de la superficie, aparte de lo de la caverna.
          _lapSum.clear();
          _walkPend = null;
          _lapSlow.clear();
          _lapN = 0;
          _lapSlowN = 0;
        }
        final (from, along) = _surfWalks[k];
        final w = t - k * 18;
        if (k == 0 && w > 6 && w - dt <= 6) _surfT0 = _timings.length;
        final at = (from + along * (math.sin(w * 0.35) * 14)).normalized();
        _put(at);
        // Los cuadros de los primeros 6 s (el salto de lugar y la carga)
        // no cuentan: [_Frames] mide el tiempo real entre cuadros, y sin
        // `restart` el hueco del primer paseo al segundo (6 s) contaba como
        // un cuadro (el «congelón de 6 s» de m27 era eso).
        if (w > 6) {
          _surfFrames.add(dt);
          _walkLaps(dt);
        } else {
          _surfFrames.restart();
        }
    }
  }

  String _sectionsLine() {
    var cave = 0, ops = 0, meshed = 0, tris = 0, shown = 0, shownTris = 0;
    for (final s in c._secs.values) {
      if (s.byCave) cave++;
      if (s.byOps) ops++;
      final node = s.node;
      if (node != null) {
        meshed++;
        tris += s.tris;
        if (node.visible && node.parent != null) {
          shown++;
          shownTris += s.tris;
        }
      }
    }
    return '$cave secciones de cueva, $ops de picado, $meshed con malla '
        '(${(tris / 1000).toStringAsFixed(0)} mil triángulos); a la vista '
        '$shown sueltas (${(shownTris / 1000).toStringAsFixed(0)} mil); '
        'lotes ${c.batchesShown} de ${c.batchCount}; alcanzadas '
        '${c.lastReached}; con lago ${c.waterCount}; viajero a '
        '${(_ground(c._me) - c._me.length).toStringAsFixed(1)} u bajo el '
        'suelo, cámara a '
        '${(_ground(c.game.cameraPosition) - c.game.cameraPosition.length).toStringAsFixed(1)} u '
        '(${c.game.cameraPosition.distanceTo(c._me).toStringAsFixed(1)} u del viajero), '
        '${c.game.localState.rider.mode.name}, ocupación '
        '${c._occ.length}${c._occBusy ? ' (pidiendo)' : ''}';
  }

  /// Lo que se manda a dibujar, por raíz de la escena (cuevas-cull):
  /// mallas visibles y cuántas quedan enteras fuera de la cáscara de
  /// [DigController.shellRadius] (las que se podrían no mandar).
  String _drawsLine() {
    final cam = c.game.cameraPosition;
    final out = <String, (int, int)>{};
    void walk(Node n, String root) {
      if (!n.visible) return;
      final draws = (n.mesh?.primitives.length ?? 0) +
          n.getComponents<InstancedMeshComponent>().length;
      if (draws > 0) {
        final b = n.combinedWorldBounds;
        var outside = false;
        if (b != null) {
          final q = vm.Vector3.copy(cam)..clamp(b.min, b.max);
          outside = q.distanceTo(cam) > DigController.shellRadius;
        }
        final (all, far) = out[root] ?? (0, 0);
        out[root] = (all + draws, far + (outside ? draws : 0));
      }
      for (final ch in n.children) {
        walk(ch, root);
      }
    }

    for (final top in c.game.scene.root.children) {
      // Lo del picado, por hijo (secciones sueltas, lotes, adornos...).
      if (top.name == 'picar') {
        for (final ch in top.children) {
          walk(ch, 'picar:${ch.name.isEmpty ? '?' : ch.name.split(RegExp(r'[ _(0-9]')).first}');
        }
        continue;
      }
      walk(top, top.name);
    }
    final list = out.entries.toList()
      ..sort((a, b) => b.value.$1.compareTo(a.value.$1));
    final total = list.fold(0, (t, e) => t + e.value.$1);
    final far = list.fold(0, (t, e) => t + e.value.$2);
    final top = list
        .take(10)
        .map((e) => '${e.key} ${e.value.$1}/${e.value.$2}')
        .join(', ');
    return '$total ($far fuera de la cáscara): $top';
  }

  // ── Dónde ──────────────────────────────────────────────────────────

  double _ground(vm.Vector3 d) => c._baseAtDir(d.normalized());

  double _air(vm.Vector3 p) => _f.air(p.x, p.y, p.z, _ground(p));

  bool _solid(vm.Vector3 p) => c._density(p) > 0;

  /// El piso bajo [p] (de la densidad), o null.
  vm.Vector3? _floorAt(vm.Vector3 p) {
    final up = p.normalized();
    if (_solid(p)) return null;
    for (var s = 0.0; s < 30; s += 0.1) {
      final q = p - up * s;
      if (_solid(q)) return q + up * 0.05;
    }
    return null;
  }

  /// Lo que se camina en el plano desde [p] hacia [dir] hasta la roca.
  double _run(vm.Vector3 p, vm.Vector3 dir, double most) {
    for (var s = 0.0; s < most; s += 0.5) {
      if (_solid(p + dir * s)) return s;
    }
    return most;
  }

  /// Si la sección del punto [p] debería tener malla y no la tiene.
  bool _meshMissing(vm.Vector3 p) {
    final len = p.length;
    final f = VoxelGrid.faceUv(p / len);
    final chunk = VoxelGrid.chunkAtUv(f.face, f.u, f.v);
    final sec = VoxelGrid.sectionKey(
        chunk,
        VoxelGrid.sectionOfLayer(
            ((len - c._radius) / VoxelGrid.layer).floor()));
    return !(c._secs[sec]?.built ?? false);
  }

  /// v3: la sala más ancha de la red entre las 6 más cercanas (o, sin
  /// salas, el medio de las galerías), y el camino del vuelo por la
  /// galería más larga de esa región.
  bool _findCavernV3(CaveWorldV3 w) {
    final me = c._me;
    final r = CaveWorldV3.regionOf(me.x, me.y, me.z);
    final cand = <(vm.Vector3, CaveNetwork)>[];
    for (var da = -1; da <= 1; da++) {
      for (var db = -1; db <= 1; db++) {
        final a = r.$2 + da, b = r.$3 + db;
        if (a < 0 || b < 0 || a >= CaveNetwork.regions || b >= CaveNetwork.regions) {
          continue;
        }
        final net = w.network(r.$1, a, b);
        final rooms = net.pieces.where((p) => p.kind == CavePieceKind.room);
        for (final p in rooms.isEmpty
            ? net.pieces.where((p) => p.gallery != null)
            : rooms) {
          final g = p.gallery!;
          final sp = p.sphere;
          var q = sp != null
              ? vm.Vector3(sp.c.$1, sp.c.$2, sp.c.$3)
              : () {
                  final m = g.pointAt(0, g.meanderAt(0), -1);
                  return vm.Vector3(m.$1, m.$2, m.$3);
                }();
          // Del techo hacia abajo hasta el aire.
          final up = q.normalized();
          for (var s = 0.0; s < 20 && _solid(q); s += 0.5) {
            q = q - up * 0.5;
          }
          if (!_solid(q)) cand.add((q, net));
        }
      }
    }
    if (cand.isEmpty) return false;
    cand.sort((x, y) =>
        x.$1.distanceToSquared(me).compareTo(y.$1.distanceToSquared(me)));
    var best = -1.0;
    CaveNetwork? net;
    for (final (p, n) in cand.take(6)) {
      final (a1, a2) = CavernDecor.axes(p.normalized());
      for (var k = 0; k < 4; k++) {
        final ang = k * math.pi / 4;
        final dir = a1 * math.cos(ang) + a2 * math.sin(ang);
        final w = _run(p, dir, 40) + _run(p, -dir, 40);
        if (w <= best) continue;
        best = w;
        final shift = (_run(p, dir, 40) - _run(p, -dir, 40)) / 2;
        _center = p + dir * shift;
        _across = dir;
        net = n;
      }
    }
    _width = best;
    _floor = _floorAt(_center!);
    if (_floor == null) return false;
    // El vuelo: por los puntos en el aire de la galería más larga.
    CavePiece? longest;
    for (final p in net!.pieces) {
      if (p.gallery == null) continue;
      if (longest == null || p.probes.length > longest.probes.length) {
        longest = p;
      }
    }
    _flyPath = [
      for (final q in longest?.probes ?? const <(double, double, double)>[])
        vm.Vector3(q.$1, q.$2, q.$3),
    ];
    var roof = 0.0;
    for (var s = 0.0; s < 30; s += 0.2) {
      if (_solid(_center! + _center!.normalized() * s)) {
        roof = s;
        break;
      }
    }
    final height = _center!.length - _floor!.length;
    _lines.add('bien   Caverna v3: ${best.toStringAsFixed(0)} u de ancho, '
        '${(height + roof).toStringAsFixed(0)} u de alto, a '
        '${(_ground(_center!) - _floor!.length).toStringAsFixed(0)} u bajo el '
        'suelo, a ${_center!.distanceTo(me).toStringAsFixed(0)} u');
    return true;
  }

  bool _findCavern() {
    final w = _v3;
    if (w != null) return _findCavernV3(w);
    final me = c._me;
    final up = me.normalized();
    final (e1, e2) = CavernDecor.axes(up);
    final cand = <vm.Vector3>[];
    for (var a = -24; a <= 24; a++) {
      for (var b = -24; b <= 24; b++) {
        final d = (up * c._radius + e1 * (a * 5.0) + e2 * (b * 5.0))
            .normalized();
        final g = _ground(d);
        for (var depth = 24.0; depth <= 66; depth += 4) {
          final p = d * (g - depth);
          if (_air(p) >= 5.9) cand.add(p);
        }
      }
    }
    if (cand.isEmpty) return false;
    // La más ancha de las 60 más cercanas.
    cand.sort((x, y) =>
        x.distanceToSquared(me).compareTo(y.distanceToSquared(me)));
    var best = -1.0;
    for (final p in cand.take(60)) {
      final u = p.normalized();
      final (a1, a2) = CavernDecor.axes(u);
      for (var k = 0; k < 4; k++) {
        final ang = k * math.pi / 4;
        final dir = a1 * math.cos(ang) + a2 * math.sin(ang);
        final w = _run(p, dir, 40) + _run(p, -dir, 40);
        if (w <= best) continue;
        best = w;
        // El medio de la corrida.
        final shift = (_run(p, dir, 40) - _run(p, -dir, 40)) / 2;
        _center = p + dir * shift;
        _across = dir;
      }
    }
    _width = best;
    _floor = _floorAt(_center!);
    if (_floor == null) return false;
    // El vuelo en v2: 200 u en recta por la caverna, 1 u sobre el piso.
    final mid = _floor! + _floor!.normalized() * 1.0;
    _flyPath = [for (var s = -100; s <= 100; s++) mid + _across! * s.toDouble()];
    final height = _center!.length - _floor!.length;
    var roof = 0.0;
    for (var s = 0.0; s < 30; s += 0.2) {
      if (_solid(_center! + _center!.normalized() * s)) {
        roof = s;
        break;
      }
    }
    _lines.add('bien   Caverna: ${best.toStringAsFixed(0)} u de ancho, '
        '${(height + roof).toStringAsFixed(0)} u de alto, a '
        '${(_ground(_center!) - _floor!.length).toStringAsFixed(0)} u bajo el '
        'suelo, a ${_center!.distanceTo(me).toStringAsFixed(0)} u');
    return true;
  }

  void _planShots() {
    final center = _center!, floor = _floor!, across = _across!;
    final up = center.normalized();
    // 1. La caverna a lo largo: el viajero a 12 u del medio (se ve la
    // escala) y la cámara 5 u detrás y 3,5 u arriba, mirando hacia el
    // medio (la neblina de la cueva cierra a ~20 u, `cuevas_v2.md` §5).
    final standA = _floorAt(center - across * 12) ?? floor;
    _plan.add((
      name: 'caverna_queso',
      eye: standA - across * 5 + up * 3.5,
      look: standA + across * 10 + up * 0.5,
      lamp: standA + up * 1.3,
      stand: standA,
    ));
    // 1b. El techo y los pilares: desde el piso, mirando hacia arriba y
    // a lo ancho (revisión del 2026-12-13: que se lean).
    final standB = _floorAt(center) ?? floor;
    _plan.add((
      name: 'caverna_techo',
      eye: standB - across * 6 + up * 1.8,
      look: standB + across * 6 + up * 9,
      lamp: standB + up * 1.3,
      stand: standB,
    ));
    // 2. Un túnel espagueti: hueco del espagueti, macizo el queso, a menos
    // de 80 u; mirando a lo largo del túnel.
    final (e1, e2) = CavernDecor.axes(up);
    vm.Vector3? tube, axis;
    var bestD = double.infinity;
    final raw = Float64List(CaveField.raw);
    for (var a = -16; a <= 16 && tube == null; a++) {
      for (var b = -16; b <= 16; b++) {
        final d = (center + e1 * (a * 5.0) + e2 * (b * 5.0)).normalized();
        final g = _ground(d);
        for (var depth = 22.0; depth <= 60; depth += 2) {
          final p = d * (g - depth);
          _f.sample(p.x, p.y, p.z, raw, 0);
          final sa = raw[2], sb = raw[3];
          final spag =
              (CaveField.spaghettiWidth - math.sqrt(sa * sa + sb * sb)) * 14;
          final cheese = (raw[0] - CaveField.cheeseCut) * 20;
          if (spag < 1.2 || cheese > -3) continue;
          if (_solid(p)) continue;
          // Que no sea un túnel de una red de gusanos (`picar.md` §16):
          // esos tienen sus anillos.
          if (_inNetwork(p)) continue;
          final dist = p.distanceTo(center);
          if (dist >= bestD) continue;
          // El eje: perpendicular a los gradientes de los dos ruidos.
          vm.Vector3 grad(int k) {
            const e = 0.3;
            final o = Float64List(CaveField.raw);
            double at(vm.Vector3 q) {
              _f.sample(q.x, q.y, q.z, o, 0);
              return o[k];
            }

            return vm.Vector3(
              at(p + vm.Vector3(e, 0, 0)) - at(p - vm.Vector3(e, 0, 0)),
              at(p + vm.Vector3(0, e, 0)) - at(p - vm.Vector3(0, e, 0)),
              at(p + vm.Vector3(0, 0, e)) - at(p - vm.Vector3(0, 0, e)),
            );
          }

          final ax = grad(2).cross(grad(3));
          if (ax.length2 < 1e-12) continue;
          ax.normalize();
          if (_run(p, ax, 10) < 8 || _run(p, -ax, 4) < 3) continue;
          bestD = dist;
          tube = p;
          axis = ax;
        }
      }
    }
    if (tube != null) {
      final standB = _floorAt(tube) ?? tube;
      _plan.add((
        name: 'espagueti_ancho',
        eye: tube - axis! * 2.5,
        look: tube + axis * 8.0,
        lamp: tube - axis * 1.5,
        stand: standB,
      ));
      _lines.add('bien   Túnel espagueti a ${bestD.toStringAsFixed(0)} u de la caverna');
      // La cámara de 3.ª de verdad (sin la fija de las fotos), mirando
      // arriba y de costado: no se tiene que ver el cielo ni el afuera a
      // través del techo (`cuevas_v2.md` §7).
      _plan.add((
        name: 'tunel_3a_arriba',
        eye: tube,
        look: tube + axis * 8.0,
        lamp: tube + up * 0.5,
        stand: standB,
      ));
      _freeCam.add(_plan.length - 1);
    } else {
      _lines.add('ojo    Sin túnel espagueti despejado cerca');
    }
    // 3. Una mena en la pared de la caverna, a la altura del viajero:
    // rayos desde 1,2 u sobre el piso hasta la roca; la pared con más
    // vértices de mena (cristal 5, cobre 2, hierro 1) en 1,2 × 1,2 u.
    final low = floor + up * 1.2;
    ({vm.Vector3 at, vm.Vector3 dir, int n, DigMaterial m})? ore;
    for (var k = 0; k < 96; k++) {
      final ang = k * math.pi * 2 / 96;
      for (final tilt in [-0.15, 0.0, 0.15]) {
        final dir = (e1 * math.cos(ang) + e2 * math.sin(ang) + up * tilt)
          ..normalize();
        final s = _run(low, dir, 40);
        if (s < 3.5) continue;
        final wall = low + dir * (s - 0.05);
        final (w1, w2) = CavernDecor.axes(dir);
        var n = 0;
        DigMaterial? m;
        for (var i = -4; i <= 4; i++) {
          for (var j = -4; j <= 4; j++) {
            final q = wall + w1 * (i * 0.15) + w2 * (j * 0.15);
            final mm = c._materialAtPoint(q + dir * 0.1);
            if (!DigOres.wallSpeck(q.x, q.y, q.z)) continue;
            final w = switch (mm) {
              DigMaterial.crystal => 5,
              DigMaterial.copper => 2,
              DigMaterial.iron => 1,
              _ => 0,
            };
            if (w == 0) continue;
            n += w;
            m = mm;
          }
        }
        if (n == 0 || (ore != null && n <= ore.n)) continue;
        ore = (at: wall, dir: dir, n: n, m: m!);
      }
    }
    if (ore != null) {
      // El viajero a 1,2 u de la pared (la cámara enfoca en él) y la
      // cámara detrás, un poco más alta.
      final flat = (ore.dir - up * ore.dir.dot(up))..normalize();
      final stand = _floorAt(ore.at - flat * 1.2) ?? floor;
      final eye = ore.at - flat * 3.4 + up * 0.5;
      _plan.add((
        name: 'mena_pared',
        eye: eye,
        look: ore.at,
        lamp: stand + up * 1.3 - flat * 0.3,
        stand: stand,
      ));
      _lines.add('bien   Mena en la pared: ${ore.m.name} (puntaje ${ore.n})');
    } else {
      _lines.add('ojo    Ninguna mena a la vista en la pared de la caverna');
    }
    // 4. Una boca con bajada, desde afuera: de las redes cargadas o, si no
    // hay, de las regiones de alrededor (es la misma cuenta que hace el
    // isolate).
    DigCave? best;
    var bd = double.infinity;
    final f = VoxelGrid.faceUv(c._me.normalized());
    final ra = ((f.u + 1) / 2 * DigCaves.regions).floor();
    final rb = ((f.v + 1) / 2 * DigCaves.regions).floor();
    final sea = c._radius;
    double wet(vm.Vector3 d) {
      final q = VoxelGrid.faceUv(d);
      final g = c._b.at(q.face, q.u, q.v);
      return g.wet ? sea : g.radius;
    }

    final around = <DigCave?>[
      ...c._caves.values,
      for (var da = -2; da <= 2; da++)
        for (var db = -2; db <= 2; db++)
          DigCaves.caveOf(c._seed ?? 0, (f.face, ra + da, rb + db), wet, sea,
              field: _f),
    ];
    for (final cave in around) {
      if (cave == null || cave.descents.isEmpty || cave.entrances.isEmpty) {
        continue;
      }
      final d = cave.entrances.first.distanceTo(c._me);
      if (d < bd) {
        bd = d;
        best = cave;
      }
    }
    if (best != null) {
      final e = best.entrances.first;
      final u = e.normalized();
      final inward = (best.chamber - e)..sub(u * (best.chamber - e).dot(u));
      inward.normalize();
      final sideDir = u.cross(inward)..normalize();
      final spot = (e - inward * 7 + sideDir * 1.5).normalized();
      final eye = spot * (c.surfaceAt(spot) + 2.6);
      _plan.add((
        name: 'entrada',
        eye: eye,
        look: e - u * 0.3,
        lamp: null,
        stand: spot * c.surfaceAt(spot),
      ));
      _lines.add('bien   Boca con bajada a ${bd.toStringAsFixed(0)} u '
          '(la bajada llega a ${(_ground(best.descents.first) - best.descents.first.length).toStringAsFixed(0)} u)');
    } else {
      _lines.add('ojo    Ninguna boca con bajada cargada');
    }
    final w = _v3;
    if (w != null) {
      _planMouthV3(w);
      return;
    }
    _planV21(around);
    _planExits(around);
  }

  /// v3: la boca más cercana (§5.2) desde afuera y su bajada desde
  /// adentro, mirando a la salida.
  void _planMouthV3(CaveWorldV3 w) {
    final me = c._me;
    final m = w.nearestMouth(me.x, me.y, me.z);
    if (m == null) {
      _lines.add('ojo    Ninguna boca v3 en las 9 regiones de alrededor');
      return;
    }
    final u = m.normalized();
    // La bajada: la pieza cuyo eje pasa más cerca del sitio.
    final r = CaveWorldV3.regionOf(m.x, m.y, m.z);
    CavePiece? ramp;
    var bd = double.infinity;
    for (final p in w.network(r.$1, r.$2, r.$3).pieces) {
      if (p.kind != CavePieceKind.ramp) continue;
      final d = p.boundDistance(m.x, m.y, m.z);
      final e = vm.Vector3(p.b.$1, p.b.$2, p.b.$3).distanceTo(m);
      if (d + e < bd) {
        bd = d + e;
        ramp = p;
      }
    }
    if (ramp == null) return;
    final a = vm.Vector3(ramp.a.$1, ramp.a.$2, ramp.a.$3);
    final b = vm.Vector3(ramp.b.$1, ramp.b.$2, ramp.b.$3);
    final dir = (b - a)..normalize();
    final flat = (dir - u * dir.dot(u))..normalize();
    // Afuera: 9 u delante de la salida, 2,6 u sobre el suelo, mirando a
    // la boca.
    final exit = b - dir * CaveRamp.overshoot;
    final spot = (exit + flat * 9).normalized();
    _plan.add((
      name: 'boca_v3',
      eye: spot * (c.surfaceAt(spot) + 2.6),
      look: exit - u * 1.5,
      lamp: null,
      stand: spot * c.surfaceAt(spot),
    ));
    // Por la superficie, ida y vuelta delante de la boca (la meta de
    // §6: p99 ≤ 27 ms).
    _surfWalks.add((spot * c.surfaceAt(spot), u.cross(flat)..normalize()));
    // Adentro: a media bajada, mirando hacia la luz.
    final midP = a + (b - a) * 0.45;
    final stand = _floorAt(midP) ?? midP;
    _plan.add((
      name: 'bajada_v3',
      eye: stand - dir * 3 + u * 1.6,
      look: stand + dir * 8,
      lamp: stand + u * 1.3,
      stand: stand,
    ));
    _lines.add('bien   Boca v3 a ${m.distanceTo(me * (c._radius / me.length)).toStringAsFixed(0)} u, '
        'bajada de ${(b - a).length.toStringAsFixed(0)} u');
  }

  /// Las salidas caminables (`cuevas_v2.md` §4.1): un puente de roca en
  /// arco desde un costado, la rampa en hélice de un pozo desde abajo y
  /// la rampa de una entrada de ruido desde arriba (sin pasto sobre el
  /// hoyo).
  /// `ALAS_FOTO_SALIDAS=1`: solo las vistas de las salidas, sin el resto
  /// de la prueba.
  static final _onlyExits = Platform.environment['ALAS_FOTO_SALIDAS'] == '1';

  void _planExits(List<DigCave?> around) {
    if (_onlyExits) {
      _plan.clear();
      _birdAt.clear();
      _freeCam.clear();
    }
    final me = c._me;
    // Si de [a] a [b] hay aire (salvo el último metro).
    bool clear(vm.Vector3 a, vm.Vector3 b, [double skip = 1]) {
      final d = b.distanceTo(a);
      for (var s = 0.5; s < d - skip; s += 0.5) {
        if (_solid(a + (b - a) * (s / d))) return false;
      }
      return true;
    }
    // Un punto en el aire cerca de [at] (a [from]–[to] u, a los lados y
    // un poco abajo), para mirar algo desde la cueva.
    vm.Vector3? airNear(vm.Vector3 at, double from, double to) {
      final up = at.normalized();
      final (e1, e2) = CavernDecor.axes(up);
      for (var d = from; d <= to; d += 1) {
        for (var k = 0; k < 12; k++) {
          final a = k * math.pi / 6;
          for (final h in const [-1.5, 0.0, -3.0, 1.5]) {
            final p = at + (e1 * math.cos(a) + e2 * math.sin(a)) * d + up * h;
            if (!_solid(p) && !_solid(p - up * 0.5) && !_solid(p + up * 0.5)) {
              return p;
            }
          }
        }
      }
      return null;
    }

    // 1. El arco: de los puentes más cercanos, el primero que se ve de
    // costado desde 15–20 u por aire (dentro de la caverna que cruza).
    final bridges = <DigOp>[
      for (final cave in around)
        for (final o in cave?.ops ?? const <DigOp>[])
          if (o.kind == DigOpKind.add && o.amount == DigCaves.bridgeAmount) o
    ]..sort((x, y) => x.center.distanceTo(me).compareTo(y.center.distanceTo(me)));
    DigOp? b;
    vm.Vector3? eyeB;
    var bd = 0.0;
    search:
    for (final cand in bridges.take(40)) {
      final up = cand.center.normalized();
      final (e1, e2) = CavernDecor.axes(up);
      final target = cand.center + up * (cand.radius * 0.3);
      for (final d in const [18.0, 16.0, 20.0, 15.0]) {
        for (var k = 0; k < 16; k++) {
          final a = k * math.pi / 8;
          for (final h in const [-1.0, -3.0, 1.0]) {
            final p =
                cand.center + (e1 * math.cos(a) + e2 * math.sin(a)) * d + up * h;
            if (_solid(p) || _solid(p - up * 0.6) || _solid(p + up * 0.6)) {
              continue;
            }
            if (clear(p, target, cand.radius + 1)) {
              b = cand;
              eyeB = p;
              bd = cand.center.distanceTo(me);
              break search;
            }
          }
        }
      }
    }
    if (b != null && eyeB != null) {
      final up = b.center.normalized();
      _plan.add((
        name: 'salida_arco_de_roca',
        eye: eyeB,
        look: b.center + up * (b.radius * 0.3),
        lamp: b.center + up * (b.radius + 1.5),
        stand: _floorAt(eyeB) ?? eyeB,
      ));
      _lines.add('bien   Puente de roca a ${bd.toStringAsFixed(0)} u');
    } else {
      _lines.add('ojo    Ningún puente de roca con aire al lado');
    }

    // 2. La rampa de un pozo (red sin boca), desde el piso del pozo.
    DigCave? shaftCave;
    var sd = double.infinity;
    for (final cave in around) {
      if (cave == null || cave.entrances.isNotEmpty || cave.shafts.isEmpty) {
        continue;
      }
      final d = cave.shafts.first.foot.distanceTo(me);
      if (d < sd) {
        sd = d;
        shaftCave = cave;
      }
    }
    if (shaftCave != null) {
      final s = shaftCave.shafts.first;
      final up = s.top.normalized();
      final foot = _floorAt(s.foot + up * 1.5) ?? s.foot;
      // Una esfera de la rampa a media altura, vista desde el eje del pozo
      // un poco más arriba: la cornisa que da vueltas.
      final ramp = [
        for (final o in shaftCave.ops)
          if (o.kind == DigOpKind.carve && o.radius == DigCaves.rampRadius) o
      ];
      if (ramp.isNotEmpty) {
        final m = ramp[ramp.length ~/ 2].center;
        final axis = up * m.dot(up);
        final toward = (m - axis)..normalize();
        final eye = axis - toward * (s.radius * 0.5) + up * 2;
        _plan.add((
          name: 'salida_rampa_del_pozo',
          eye: eye,
          look: m - up * 0.6,
          lamp: (eye + m) * 0.5,
          stand: foot,
        ));
      }
      _plan.add((
        name: 'salida_rampa_del_pozo_arriba',
        eye: foot + up * 1.2,
        look: s.top - up * 2,
        lamp: foot + up * 3,
        stand: foot,
      ));
      _lines.add('bien   Pozo con rampa a ${sd.toStringAsFixed(0)} u');
    } else {
      _lines.add('ojo    Ninguna red sin boca cerca');
    }

    // 3. La rampa de una entrada de ruido, desde arriba del hoyo.
    DigOp? rim;
    var rd = double.infinity;
    for (final cave in around) {
      for (final o in cave?.ops ?? const <DigOp>[]) {
        if (o.kind != DigOpKind.carve ||
            o.radius != DigCaves.rampRadius ||
            o.amount != DigCaves.passage) {
          continue;
        }
        final d = o.center.distanceTo(me);
        if (d < rd) {
          rd = d;
          rim = o;
        }
      }
    }
    if (rim != null) {
      final up = rim.center.normalized();
      // La boca de la entrada más cercana a la rampa.
      var hole = rim.center;
      var hd = double.infinity;
      for (final cave in around) {
        for (final o in cave?.openings ?? const <vm.Vector3>[]) {
          final d = o.distanceTo(rim.center);
          if (d < hd) {
            hd = d;
            hole = o;
          }
        }
      }
      final hu = hole.normalized();
      final (e1, _) = CavernDecor.axes(hu);
      final top = hu * _ground(hu);
      final side = (up - hu * up.dot(hu))..normalize();
      final away = side.length2 > 0.5 ? side : e1;
      // El viajero de pie en el suelo (no en el hoyo ni en la rampa): a
      // 16 u y, para ver si la boca aparece de golpe, a 60, 85, 90, 95 y
      // 100 u (los trozos de la entrada se arman a menos de 90 u; más
      // lejos la pinta el terreno, §13.7.1).
      vm.Vector3 onGround(double dist) {
        var best = top - away * dist;
        for (var k = 0; k < 8; k++) {
          final a = k * math.pi / 4;
          final (f1, f2) = CavernDecor.axes(hu);
          final dir = f1 * math.cos(a) + f2 * math.sin(a);
          final q = top + dir * dist;
          final g = q.normalized() * _ground(q);
          if (!_solid(g - g.normalized() * 0.6)) continue;
          if (_solid(g + g.normalized() * 1.0)) continue;
          return g;
        }
        return best.normalized() * _ground(best);
      }

      // La ladera de la entrada desde lejos y de arriba: la foto de la
      // etapa 1 de `cuevas_v3.md` (con ALAS_GEOLOGIA=1, los estratos).
      for (final (name, up, back) in const [
        ('geologia_ladera_cerca', 14.0, 30.0),
        ('geologia_ladera_lejos', 40.0, 80.0),
      ]) {
        final st = onGround(back);
        _plan.add((
          name: name,
          eye: st + st.normalized() * up,
          look: top,
          lamp: null,
          stand: st,
        ));
      }
      for (final dist in const [16.0, 60.0, 85.0, 90.0, 95.0, 100.0]) {
        final st = onGround(dist);
        final su = st.normalized();
        final toward = (top - st)..normalize();
        _plan.add((
          name: dist == 16
              ? 'salida_rampa_entrada_arriba'
              : 'salida_boca_desde_${dist.round()}',
          eye: st + su * (dist == 16 ? 6 : 18) - toward * 3,
          look: top - hu * 3,
          lamp: null,
          stand: st,
        ));
      }
      final eyeR = airNear(rim.center, 2, 6);
      if (eyeR != null) {
        _plan.add((
          name: 'salida_rampa_entrada_adentro',
          eye: eyeR,
          look: rim.center + up * 1,
          lamp: eyeR,
          stand: _floorAt(eyeR) ?? eyeR,
        ));
      }
      _lines.add('bien   Rampa de entrada a ${rd.toStringAsFixed(0)} u');
    } else {
      _lines.add('ojo    Ninguna rampa de entrada cerca');
    }
  }

  /// Las fotos de v2.1 (`cuevas_v2.md` §12): la caverna en primera y en
  /// tercera persona con el ave, una vista amplia del queso, una boca
  /// grande desde afuera y un barranco desde el aire.
  void _planV21(List<DigCave?> around) {
    final center = _center!, floor = _floor!, across = _across!;
    final up = center.normalized();
    final side = up.cross(across)..normalize();
    // Primera persona: a la altura de los ojos (0,8 u: con 0,42 la cámara
    // quedaba dentro de la malla del piso, de celdas de 0,3 u), mirando a
    // lo ancho y un poco arriba; el viajero, medio paso detrás.
    final standP = _floorAt(center - across * (_width * 0.3)) ?? floor;
    _plan.add((
      name: 'caverna_pilares_1a',
      eye: standP + up * 0.8,
      look: standP + across * 12 + up * 3.5,
      lamp: standP + up * 0.5 + across * 0.3,
      stand: _floorAt(standP - across * 0.7) ?? standP,
    ));
    // Tercera persona con el ave al lado.
    final standM = _floorAt(center - across * (_width * 0.2)) ?? floor;
    final bird = _floorAt(standM + up * 0.6 + side * 1.4 + across * 0.8) ??
        _floorAt(standM + up * 0.6 + side * 1.0) ??
        standM + side * 1.0;
    _plan.add((
      name: 'caverna_montura_3a',
      // Mirando al viajero (el ave a su lado), de atrás y un poco arriba:
      // un bulto del piso no lo tapa.
      eye: standM - across * 5 - side * 1.5 + up * 3.2,
      look: standM + side * 0.5 + up * 0.9,
      lamp: standM + up * 1.3,
      stand: standM,
    ));
    _birdAt[_plan.length - 1] = bird + up * 0.05;
    // El queso de lejos (como la foto 01 de Minecraft): de lo alto de la
    // caverna, cerca de una pared, mirando a lo ancho y abajo.
    var roof = 0.0;
    for (var s = 0.0; s < 30; s += 0.2) {
      if (_solid(center + up * s)) break;
      roof = s;
    }
    final high = center - across * (_width * 0.42) + up * (roof * 0.7);
    _plan.add((
      name: 'queso_amplio',
      eye: high,
      look: center + across * (_width * 0.3) - up * 4,
      lamp: high,
      stand: _floorAt(center) ?? floor,
    ));
    // La entrada (`cuevas_v2.md` §13.7) más abierta y el barranco más
    // cercano.
    final me = c._me;
    vm.Vector3? mouth;
    var mouthOpen = 0;
    Ravine? ravine;
    for (final cave in around) {
      if (cave == null) continue;
      // La más abierta a menos de 500 u: cuántos puntos de una rejilla de
      // 1,5 u en su disco tienen hueco a 1 u bajo el suelo.
      for (final m in cave.openings) {
        if (m.distanceTo(me) > 500) continue;
        final u = m.normalized();
        final (e1, e2) = CavernDecor.axes(u);
        var open = 0;
        for (var x = -9.0; x <= 9; x += 1.5) {
          for (var y = -9.0; y <= 9; y += 1.5) {
            final q = (m + e1 * x + e2 * y).normalized();
            if (_air(q * (c._baseAtDir(q) - 1)) > 0) open++;
          }
        }
        if (open > mouthOpen) {
          mouth = m;
          mouthOpen = open;
        }
      }
      for (final r in cave.ravines) {
        if (ravine == null ||
            r.from.distanceTo(me) < ravine.from.distanceTo(me)) {
          ravine = r;
        }
      }
    }
    if (mouth != null) {
      final e = mouth;
      final u = e.normalized();
      final (e1, _) = CavernDecor.axes(u);
      // Casi encima, un poco de costado y alto (las copas no lo tapan),
      // mirando el hueco y hacia abajo.
      final spot = (e + e1 * 12).normalized();
      final eye = e + u * 24 + e1 * 9;
      _surfWalks.add((spot * c.surfaceAt(spot), u.cross(e1)..normalize()));
      _plan.add((
        name: 'boca_grande',
        eye: eye,
        look: e - u * 5,
        lamp: null,
        stand: spot * c.surfaceAt(spot),
      ));
      _lines.add('bien   Entrada a ${e.distanceTo(me).toStringAsFixed(0)} u: '
          '$mouthOpen de 169 puntos abiertos (≈ '
          '${(mouthOpen * 2.25).toStringAsFixed(0)} u²)');
    } else {
      _lines.add('ojo    Ninguna entrada abierta cerca');
    }
    if (ravine != null) {
      final mid = ((ravine.from + ravine.to) * 0.5).normalized();
      // El suelo de arriba (surfaceAt en el medio da el fondo).
      final g = c._baseAtDir(mid);
      final along = (ravine.to - ravine.from)..normalize();
      final across2 = mid.cross(along)..normalize();
      // El viajero en el borde (así se arma lo de alrededor); la cámara
      // alta, de costado, mirando hacia el medio y abajo.
      final lip = (mid * g + across2 * (ravine.width * 0.5 + 3)).normalized();
      _surfWalks.add((lip * g, along.clone()));
      // Casi encima, un poco de costado: el fondo tiene que verse.
      final eye = mid * (g + 42) + across2 * 14 - along * 18;
      _plan.add((
        name: 'barranco_aire',
        eye: eye,
        look: mid * (g - ravine.depth * 0.8),
        lamp: null,
        stand: lip * c.surfaceAt(lip),
      ));
      _lines.add('bien   Barranco a ${ravine.from.distanceTo(me).toStringAsFixed(0)} u: '
          '${ravine.width.toStringAsFixed(1)} u de ancho, '
          '${ravine.depth.toStringAsFixed(0)} u de hondo, '
          '${ravine.from.distanceTo(ravine.to).toStringAsFixed(0)} u de largo');
    } else {
      _lines.add('ojo    Ningún barranco cerca');
    }
    _planLake(center);
  }

  /// La foto del lago (parte 2, `cuevas_v2.md` §8): el punto de agua con
  /// más hueco encima a menos de 80 u de la caverna, mirado desde 2,5 u
  /// sobre el agua y 6 u atrás.
  void _planLake(vm.Vector3 center) {
    final up = center.normalized();
    final (e1, e2) = CavernDecor.axes(up);
    vm.Vector3? best;
    var bestRoom = 0.0;
    for (var a = -40; a <= 40; a++) {
      for (var b = -40; b <= 40; b++) {
        final d = (center + e1 * (a * 2.0) + e2 * (b * 2.0)).normalized();
        final g = _ground(d);
        final l = _f.waterLevel(d.x * g, d.y * g, d.z * g);
        if (!l.isFinite || l > g - CaveField.aquiferDry) continue;
        final p = d * l;
        if (_solid(p)) continue;
        var room = 0.0;
        for (var s = 0.5; s < 12; s += 0.5) {
          if (_solid(p + d * s)) break;
          room = s;
        }
        if (room > bestRoom) {
          bestRoom = room;
          best = p;
        }
      }
    }
    if (best == null || bestRoom < 3) {
      _lines.add('ojo    Ningún lago cerca de la caverna');
      return;
    }
    final u = best.normalized();
    final (f1, _) = CavernDecor.axes(u);
    // Atrás, donde haya hueco a 2,5 u sobre el agua.
    var eye = best + u * 2.5;
    for (var k = 0; k < 8; k++) {
      final dir = f1 * math.cos(k * math.pi / 4) +
          u.cross(f1) * math.sin(k * math.pi / 4);
      final e = best + u * 2.5 - dir * 6;
      if (!_solid(e)) {
        eye = e;
        break;
      }
    }
    _plan.add((
      name: 'lago',
      eye: eye,
      look: best,
      lamp: eye,
      stand: _floorAt(eye) ?? best,
    ));
    _lines.add('bien   Lago a ${best.distanceTo(c._me).toStringAsFixed(0)} u '
        'de la caverna, ${bestRoom.toStringAsFixed(1)} u de hueco encima');
  }

  // ── Herramientas ───────────────────────────────────────────────────

  /// Si [p] está en lo picado por una red de cuevas.
  bool _inNetwork(vm.Vector3 p) {
    final f = VoxelGrid.faceUv(p.normalized());
    for (final o in c._opsOf(VoxelGrid.chunkAtUv(f.face, f.u, f.v))) {
      if (o.kind != DigOpKind.carve) continue;
      if (o.center.distanceTo(p) < o.radius + 1.0) return true;
    }
    return false;
  }

  final List<String> _slowLines = [];
  final _all = _Frames('todos');
  int _slowPhase = -1, _slowInPhase = 0;
  int _seenShows = 0, _seenShowUs = 0;

  /// Cada cuadro lento (> 33 ms), con lo que tardó cada parte.
  void _slow(double dt) {
    _all.add(dt);
    final shows = c.showCount - _seenShows;
    final showMs = (c.showUs - _seenShowUs) / 1000;
    _seenShows = c.showCount;
    _seenShowUs = c.showUs;
    final ms = _all.lastMs;
    if (_phase != _slowPhase) {
      _slowPhase = _phase;
      _slowInPhase = 0;
    }
    if (ms < 33 || _slowInPhase >= 15 || _phase < 2) return;
    _slowInPhase++;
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
    _slowLines.add('ojo    Cuadro de ${ms.toStringAsFixed(0)} ms (fase $_phase, '
        '${(_clock - _at).toStringAsFixed(1)} s)'
        '${laps.isEmpty ? '' : ': picar $laps ms'}'
        '${shows > 0 ? '; $shows secciones mostradas ${showMs.toStringAsFixed(0)} ms' : ''}'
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

  /// Lleva al viajero a [to] (con los pies ahí).
  void _carry(vm.Vector3 to) {
    final want = to + to.normalized() * (TravelerBody.feetBelowCenter + 0.05);
    c.game.carry(want - c.game.localState.rider.position);
  }

  void _put(vm.Vector3 to) {
    final d = to.normalized();
    final want = d * (c.surfaceAt(d) + TravelerBody.feetBelowCenter + 0.02);
    c.game.carry(want - c.game.localState.rider.position);
  }

  void _end() {
    final v = _v3 != null ? 'v3' : 'v2';
    _write('foto_$v.txt',
        'Foto de las cuevas $v\n${_lines.join('\n')}\n${_slowLines.join('\n')}\n');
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
