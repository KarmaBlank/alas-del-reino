part of 'building_controller.dart';

/// `--prueba-obra [carpeta]` (`construccion.md` §7.2): con `--prueba`, al
/// cargar arma la obra de prueba delante del viajero, corre las
/// caminatas de [ObraProbe] sobre el terreno de verdad, escribe
/// `prueba_obra.txt` y pasa por cinco vistas fijas (la escalera de
/// costado, el viajero arriba, el viajero contra la pared y, con el
/// martillo y el bloque de piedra, el fantasma sobre el piso alto y contra
/// la pared: §7.4, que anota en `fantasma.txt`). Cuando cada
/// vista está lista escribe su nombre en `estado.txt` para que un script
/// de afuera saque la captura; al final, «fin». Después de la casa, las
/// vistas de v3 (`construccion_v3.md` §11): `v3_pilares` (una casa sobre
/// pilares), `v3_balcon` (un balcón de 3 celdas), `v3_techo45` (techo
/// de 45° con cumbrera y paredes diagonales) y `v3_ventanas` (una pared
/// de cada material con huecos abiertos) y `v3_copia` (esas paredes
/// elegidas con doble clic, copiadas y pegadas al lado), con lo medido en
/// `v3.txt`.
class _ObraProbeRun {
  _ObraProbeRun(this.c);

  final BuildingController c;

  static const _views = [
    'escalera_costado',
    'jugador_arriba',
    'contra_pared',
    'bloque_sobre_piso',
    'bloque_contra_pared',
  ];

  /// Lo que dijo el fantasma en cada vista con el martillo (§7.4).
  final List<String> _ghostLines = [];

  /// Qué pieza y qué lado debe tocar el fantasma de la vista actual.
  ({PieceRecord piece, double sx, double sz})? _expect;

  double _clock = 0, _at = 0;
  int _phase = 0;
  int _view = -1;

  /// `--prueba-casas`: lo suyo ([_TownProbe]).
  final _TownNotes _town = _TownNotes();
  bool _shot = false;
  int? _base;
  vm.Vector3? _eye, _look;

  String get _dir => BuildingController.probeDir ?? Directory.current.path;

  /// Dónde y cómo se armó la obra de prueba (va al final de
  /// `prueba_obra.txt`).
  String _yardNote = '';

  /// Un punto como latitud y longitud (grados) y su alto sobre el radio.
  String _where(vm.Vector3 p) {
    final d = p.normalized();
    final lat = math.asin(d.y.clamp(-1.0, 1.0)) * 180 / math.pi;
    final lon = math.atan2(d.z, d.x) * 180 / math.pi;
    return 'lat ${lat.toStringAsFixed(4)}°, lon ${lon.toStringAsFixed(4)}° '
        '(${p.x.toStringAsFixed(1)}, ${p.y.toStringAsFixed(1)}, '
        '${p.z.toStringAsFixed(1)})';
  }

  // ── El cuadro peor, por etapa (§10 «Sin tirones», corrida 17) ──────

  final Stopwatch _gapWatch = Stopwatch();

  /// Cuándo llegó la foto de esta vista (s de la vista) y la de la
  /// anterior (reloj de pared).
  double? _pngAt;
  DateTime? _lastPng;
  DateTime? _gapWhen;

  /// Memoria del proceso (RSS, MB) en el cuadro anterior y, del peor, la
  /// de antes y la de después: si baja de golpe, el GC soltó páginas.
  int _rssPrev = 0;
  int _gapRssBefore = 0, _gapRssAfter = 0;
  double _gapWorst = 0, _gapAt = 0;
  Map<String, double> _gapObras = const {}, _gapGame = const {};
  Map<String, double>? _gapNext;
  bool _gapWantNext = false;

  void _gapReset() {
    _gapWorst = 0;
    _gapObras = const {};
    _gapGame = const {};
    _gapNext = null;
    _gapWantNext = false;
  }

  /// Mide el hueco entre este tick y el anterior (lo llenan el resto de
  /// aquel tick, su render, lo de fuera y el principio de este) y guarda,
  /// del peor de la vista, lo de las obras desde el anterior y las partes
  /// del juego de aquel tick y del siguiente.
  void _gapSample() {
    final gap = _gapWatch.elapsedMicroseconds / 1000;
    _gapWatch
      ..reset()
      ..start();
    final obras = ObraLaps.take();
    final rss = ProcessInfo.currentRss;
    final rssBefore = _rssPrev;
    _rssPrev = rss;
    if (_gapWantNext) {
      _gapNext = Map.of(c.game.lastLaps);
      _gapWantNext = false;
    }
    // Desde 1 s después de armar: el peor cuadro del juego sale de
    // ventanas de 0,5 s y la prueba lo toma entre 1,5 y 3,5 s.
    if (_phase != 6 || _shot || _clock - _at < 1) return;
    if (gap > _gapWorst) {
      _gapWorst = gap;
      _gapAt = _clock - _at;
      _gapWhen = DateTime.now();
      _gapRssBefore = rssBefore;
      _gapRssAfter = rss;
      _gapObras = obras;
      _gapGame = Map.of(c.game.lastLaps);
      _gapNext = null;
      _gapWantNext = true;
    }
  }

  static String _laps(Map<String, double> m, {double min = 0.5}) {
    final e = m.entries
        .where((e) => e.key.startsWith('#') ? e.value > 0 : e.value >= min)
        .toList()
      ..sort((a, b) => b.value.compareTo(a.value));
    return e.isEmpty
        ? '—'
        : e
            .map((e) => '${e.key} ${e.value.toStringAsFixed(e.key.startsWith('#') ? 0 : 1)}')
            .join(', ');
  }

  static String _mb(int bytes) => (bytes / (1 << 20)).toStringAsFixed(1);

  String _gapLine() {
    final g = _gapGame;
    final tick = g['tick'] ?? 0, render = g['render'] ?? 0;
    final obras = _gapObras.entries
        .where((e) => !e.key.startsWith('#'))
        .fold(0.0, (n, e) => n + e.value);
    return '  cuadro peor medido aquí ${_gapWorst.toStringAsFixed(1)} ms a '
        'los ${_gapAt.toStringAsFixed(2)} s · obras y aldeas '
        '${obras.toStringAsFixed(1)} ms [${_laps(_gapObras, min: 0.2)}] · '
        'tick anterior ${tick.toStringAsFixed(1)} ms, render '
        '${render.toStringAsFixed(1)} ms, fuera de tick y render (GC, '
        'eventos, isolate) ~${math.max(0, _gapWorst - tick - render).toStringAsFixed(1)} ms'
        '${_lastPng != null && _gapWhen != null ? ' · ${(_gapWhen!.difference(_lastPng!).inMilliseconds / 1000).toStringAsFixed(1)} s después de llegar la foto anterior' : ''}'
        '\n    memoria del proceso (RSS): ${_mb(_gapRssBefore)} MB antes del '
        'hueco, ${_mb(_gapRssAfter)} MB después (${_gapRssAfter >= _gapRssBefore ? '+' : ''}${_mb(_gapRssAfter - _gapRssBefore)} MB)'
        '\n    juego en ese tick: [${_laps(g, min: 2)}]'
        '\n    juego en el siguiente: [${_laps(_gapNext ?? const {}, min: 2)}]';
  }

  void tick(double dt) {
    _clock += dt;
    if (BuildingController.townProbe) {
      _townTick();
      return;
    }
    _gapSample();
    switch (_phase) {
      case 0:
        // Espera a que el mundo cargue y el viajero esté parado.
        if (_clock < 20 ||
            c.game.localState.mounted ||
            c.game.localState.rider.mode != MotionMode.grounded) {
          return;
        }
        // Donde está el viajero; si no cabe en ningún rumbo, en lugares
        // de alrededor (a 8 y 16 u): el terreno de verdad (voxels, cuevas)
        // puede tener un barranco justo ahí.
        final log = <String>[];
        final here = c._pos.clone();
        String? why;
        vm.Vector3? used;
        final spots = <vm.Vector3?>[null];
        final hf = BaseFrame(here, here.normalized());
        for (final r in [8.0, 16.0]) {
          for (var k = 0; k < 8; k++) {
            final a = k * math.pi / 4;
            final d = hf
                .toWorld(math.cos(a) * r, math.sin(a) * r)
                .normalized();
            spots.add(d * c.game.flightWorld.floorRadius(d));
          }
        }
        for (final spot in spots) {
          why = c._hammer.buildPlanAhead(ObraProbe.blueprint,
              search: true, from: spot);
          log.add('${spot == null ? 'donde está el viajero' : _where(spot)}: '
              '${why ?? 'BIEN (rumbo +${c._hammer.lastHeading * 45}°)'}');
          if (why != null) {
            log.addAll(c._hammer.searchLog.map((l) => '  $l'));
          } else {
            used = spot;
            break;
          }
        }
        final head = 'semilla ${c.game.planetSeed}, viajero en ${_where(here)}';
        if (why != null) {
          _write(
              'prueba_obra.txt',
              'Prueba de obra: no se pudo armar · $why\n$head\n'
                  '${log.join('\n')}\n');
          _write('estado.txt', 'fin');
          _phase = 9;
          return;
        }
        if (used != null) _put(used);
        _yardNote = '$head\n${log.join('\n')}';
        _base = c._hammer.testBase;
        _phase = 1;
        _at = _clock;
      case 1:
        // Que las piezas y sus choques entren al mundo.
        if (_clock - _at < 2) return;
        final b = c._state.bases[_base];
        final pieces = b == null ? const <PieceRecord>[] : c._state.piecesOf(b.id).toList();
        final w = c.game.flightWorld;
        // Solo lo que choca de la obra (sobre el terreno de verdad): un
        // árbol o una piedra que quedó adentro no es falla de la obra.
        if (b != null) _door(b, pieces, false);
        final text = b == null
            ? 'Prueba de obra: no encontré la obra'
            : ObraProbe.report(b, pieces,
                ground: w.floorRadius,
                push: _solids.push,
                setDoor: (open) => _door(b, pieces, open));
        _write('prueba_obra.txt', '$text\n$_yardNote\n');
        c.camp.say(text.split('\n').first);
        _phase = 2;
        _next();
      case 2:
        final t = _clock - _at;
        if (!_shot && t > 3) {
          _shot = true;
          _noteGhost();
          _write('estado.txt', _views[_view]);
        } else if (t > 5) {
          _next();
        }
      case 3:
        // La casa: la cámara ya mira hacia afuera; se proyecta y se
        // construye entera (§16, pendiente 1).
        if (_clock - _at < 1.5) return;
        _houseBuild();
      case 4:
        final t = _clock - _at;
        // Mide los FPS mientras se mira la casa (los 2 s antes de la foto).
        if (t > 1.5 && t <= 3.5) {
          _fpsSum += c.game.fps.value;
          _fpsN++;
          _worst = math.max(_worst, c.game.worstFrameMs.value);
        }
        if (!_shot && t > 3.5) {
          _shot = true;
          _noteHouse();
          _write('estado.txt', _houseViews[_view]);
        } else if (t > 5.5) {
          _houseNext();
        }
      case 5:
        // v3: la cámara ya mira hacia afuera; se proyecta y se construye.
        if (_clock - _at < 1.5) return;
        // Una sola vez: si algo falla adentro se anota y se sigue (antes
        // una excepción dejaba la fase en 5 y se volvía a armar encima,
        // cuadro a cuadro, hasta chocar con su propio andamio).
        try {
          _v3Build();
        } catch (e) {
          _v3Lines.add('FALLA ${_v3Views[_v3]}: la prueba se cortó · $e');
          _write('v3.txt', '${_v3Lines.join('\n')}\n');
          _v3Clear();
          _v3 + 1 < _v3Views.length ? _v3Start(_v3 + 1) : _finish();
        }
      case 6:
        final t = _clock - _at;
        if (t > 1.5 && t <= 3.5) {
          _fpsSum += c.game.fps.value;
          _fpsN++;
          _worst = math.max(_worst, c.game.worstFrameMs.value);
        }
        if (!_shot && t > 3.5) {
          _shot = true;
          final avg = _fpsN == 0 ? 0.0 : _fpsSum / _fpsN;
          if (_v3 == 3) {
            _v3Lines.add('  variantes de pared con huecos en la vista: '
                '${c._view?.variantCount ?? 0} (tope '
                '${BuildingView.maxVariants})');
          }
          _v3Lines.add('${_v3Views[_v3]}: ${avg.toStringAsFixed(1)} FPS de '
              'media, peor cuadro ${_worst.toStringAsFixed(1)} ms; al '
              'anunciar la foto: ${c.game.fps.value.toStringAsFixed(0)} FPS, '
              'peor ${c.game.worstFrameMs.value.toStringAsFixed(0)} ms');
          // Dibujos (§10): cada malla en la escena es un dibujo por pase.
          final v = c._view;
          _v3Lines.add('  mallas: obras ${v?.liveMeshes ?? 0} (unidas '
              '${v?.fusedMeshes ?? 0} de ${v?.fusedBases.length ?? 0} '
              'obras, variantes ${v?.variantCount ?? 0}), aldeas '
              '${c.folkMeshes?.call() ?? 0}; ${c._state.bases.length} obras, '
              '${c._state.pieces.length} piezas; último horneado '
              '${c.lastBakePieces} piezas en '
              '${c.lastBakeMs.toStringAsFixed(0)} ms');
          _v3Lines.add(_gapLine());
          if (_v3 == 1) _v3NoteGhost();
          _write('v3.txt', '${_v3Lines.join('\n')}\n');
          final png = File('$_dir${Platform.pathSeparator}'
              '${_v3Views[_v3]}.png');
          _pngBefore = png.existsSync() ? png.lastModifiedSync() : null;
          _write('estado.txt', _v3Views[_v3]);
        } else if (_shot && _pngAt == null &&
            ((t > 5.5 && _pngReady(_v3Views[_v3])) || t > 25)) {
          // Espera la captura de afuera (hasta 20 s) antes de mover la
          // cámara: la de v3_pilares salió tarde, con la cámara suelta.
          _pngAt = t;
          _lastPng = DateTime.now();
        } else if (_pngAt case final at? when t > at + 1.5) {
          // Y 1,5 s más (corrida 18): lo que la captura hace en la ventana
          // del juego no cae en la medida de la vista siguiente.
          _pngAt = null;
          _v3 + 1 < _v3Views.length ? _v3Start(_v3 + 1) : _finish();
        }
      case 7:
        _fireTick();
    }
  }

  // ── v3: apoyo y cimientos (`construccion_v3.md` §11, etapa 1) ──────

  static const _v3Views = [
    'v3_pilares',
    'v3_balcon',
    'v3_techo45',
    'v3_ventanas',
    'v3_copia',
    'v3_kit_fila',
    'v3_kit_cabana',
    'v3_aldea',
    // Etapa 5b (§8): los planos del juego rehechos con el kit.
    'v3_plano_hobbit',
    'v3_plano_cabana',
    'v3_plano_ladrillo',
    'v3_plano_torre',
    // §2.4: paredes apiladas sobre un piso de madera, sin faldón.
    'v3_apiladas',
  ];
  static final _v3Plans = [
    ObraProbe.pillarHouse,
    ObraProbe.balcony,
    ObraProbe.steepHouse,
    ObraProbe.holedWalls,
    // v3_copia: lo que se copie de v3_ventanas (etapa 4, §7).
    ObraProbe.holedWalls,
    // v3_kit: la cabaña de troncos y una pared de cada material (2b).
    ObraProbe.kitCabin,
    // v3_kit_cabana: no arma nada; mira la cabaña de v3_kit_fila de 3/4.
    ObraProbe.kitCabin,
    // v3_aldea: no arma nada; mira una casa de aldea con cimiento.
    ObraProbe.holedWalls,
    Blueprints.of('hobbit')!,
    Blueprints.of('cabana')!,
    Blueprints.of('casa_ladrillo')!,
    Blueprints.of('torre')!,
    ObraProbe.stackedWalls,
  ];
  int _v3 = 0;

  /// Las piezas de v3_ventanas (para copiarlas en v3_copia).
  List<int> _holedIds = [];
  final List<String> _v3Lines = [];

  /// Lleva al viajero a 13 u de la obra de prueba (la casa de pilares del
  /// lado opuesto a la de ladrillo, el balcón de costado), mirando hacia
  /// afuera: ahí se levanta el plano [k].
  void _v3Start(int k) {
    _v3 = k;
    _gapReset();
    if (k == 6) {
      _v3KitCabin();
      return;
    }
    if (k == 7) {
      _v3Folk();
      return;
    }
    final b = c._state.bases[_base];
    final ahead = _houseAhead;
    if (b == null || ahead == null) {
      _finish();
      return;
    }
    final up = b.center.normalized();
    final left = up.cross(ahead)..normalize();
    // Cada vista en su lugar (antes techo45, ventanas y copia salían del
    // mismo y quedaban pegadas: el doble clic las tomaba como una).
    // Los planos del juego (k ≥ 8), en rumbos de 45° entre los de antes,
    // más lejos (son más grandes).
    final turn = (k - 8) * math.pi / 4 + math.pi / 8;
    final away = switch (k) {
      0 => -ahead,
      1 => left,
      2 => -left,
      3 => (-left - ahead)..normalize(),
      4 => (left - ahead)..normalize(),
      >= 8 => (ahead * math.cos(turn) + left * math.sin(turn))..normalize(),
      _ => (left + ahead)..normalize(),
    };
    final spot = b.center + away * (k >= 8 ? 24.0 : k >= 3 ? 16.0 : 13.0);
    final d = spot.normalized();
    final foot = d * c.game.flightWorld.floorRadius(d);
    _put(foot);
    _houseAhead2 = away;
    _eye = foot + d * 1.4;
    _look = foot + away * 6.0 + d * 0.2;
    c.game.zoom(0);
    // Sin el martillo: su fantasma tapaba la foto de v3_ventanas (el
    // balcón lo vuelve a tomar para su fantasma).
    _emptyHand();
    _before
      ..clear()
      ..addAll([for (final p in c._state.pieces.values) p.id]);
    _phase = 5;
    _at = _clock;
  }

  vm.Vector3? _houseAhead2;

  /// v3_aldea (§11): se para junto a la casa de aldea cercana cuyo
  /// cimiento de celda asoma más sobre el terreno y la mira de ese lado.
  /// Las casas de aldea no guardan lo que baja cada cimiento: se dibuja
  /// [_folkSink] bajo su pie, y nada debe quedar en el aire.
  void _v3Folk() {
    final houses = c.folkHousesNear?.call(c._pos) ?? const [];
    ({String name, BaseFrame frame, List<PlanPiece> pieces})? best;
    var bestOut = -double.infinity;
    PlanPiece? bestFoot;
    for (final hs in houses) {
      for (final p in hs.pieces) {
        // Cimiento de celda o, en loma alta, pilar (§8 de v3).
        if (!PillarDepth.applies(p.type)) continue;
        final out = p.h + BuildGrid.level - c._terrainH(hs.frame, p.x, p.z);
        if (out > bestOut) {
          bestOut = out;
          best = hs;
          bestFoot = p;
        }
      }
    }
    final hs = best, foot = bestFoot;
    if (hs == null || foot == null) {
      _v3Lines.add('FALLA v3_aldea: no hay casas de aldea con cimiento ni '
          'pilares cerca (${houses.length} casas miradas)');
      _write('v3.txt', '${_v3Lines.join('\n')}\n');
      _v3 + 1 < _v3Views.length ? _v3Start(_v3 + 1) : _finish();
      return;
    }
    final f = hs.frame;
    var cx = 0.0, cz = 0.0, n = 0;
    var feet = 0, posts = 0, steps = 0, worst = -double.infinity;
    for (final p in hs.pieces) {
      final d = Pieces.of(p.type);
      if (d == null || d.isPath) continue;
      cx += p.x;
      cz += p.z;
      n++;
      if (p.type == PlanSeat.stoneStep) steps++;
      if (!PillarDepth.applies(p.type)) continue;
      final post = PlanSeat.stiltTypes.contains(p.type);
      post ? posts++ : feet++;
      // Lo que queda entre el fondo dibujado y el terreno (> 0: flota).
      final sink = post ? PillarDepth.max : _folkSink;
      worst = math.max(worst, p.h - sink - c._terrainH(f, p.x, p.z));
    }
    cx /= n;
    cz /= n;
    final ok = worst <= 0.02;
    _v3Lines.add('${ok ? 'BIEN' : 'FALLA'} v3_aldea: ${hs.name}, casa con '
        '$feet cimientos, $posts pilares y $steps tramos de escalinata; '
        'el más alto asoma ${bestOut.toStringAsFixed(2)} u '
        'sobre el terreno; ${ok ? 'ninguno flota' : 'uno flota ${worst.toStringAsFixed(2)} u'}'
        ' (se dibujan ${_folkSink.toStringAsFixed(2)} u bajo su pie)');
    // Del lado del cimiento que más asoma, a 5 u.
    final prefer = math.atan2(foot.z - cz, foot.x - cx);
    final a = f.toWorld(cx + math.cos(prefer) * 3.2,
        cz + math.sin(prefer) * 3.2);
    final d = a.normalized();
    _put(d * c.game.flightWorld.floorRadius(d));
    c.game.zoom(0);
    _emptyHand();
    _v3Aim(f, cx, cz, foot.h + 0.2, 5.0, 1.0, prefer);
    _v3Center = f.toWorld(cx, cz, 0.3);
    _v3NoteFrame();
    _write('v3.txt', '${_v3Lines.join('\n')}\n');
    c.game.zoom(1);
    _phase = 6;
    // La aldea se carga de a poco cerca de la cámara: 4 s más.
    _at = _clock + 4;
    _shot = false;
    _fpsSum = 0;
    _fpsN = 0;
    _worst = 0;
  }

  /// Las piezas de v3_kit_fila (la cabaña se mira en la vista que sigue).
  List<int> _kitMade = [];

  /// v3_kit_cabana (2b): la cabaña de troncos de v3_kit_fila de 3/4, desde
  /// atrás a la izquierda y un poco arriba: la fachada de atrás (puerta y
  /// ventana), la del costado (otra ventana) y las cuatro esquinas del
  /// techo a cuatro aguas.
  void _v3KitCabin() {
    final pieces = [
      for (final id in _kitMade) ?c._state.pieces[id],
    ];
    final corners = [
      for (final p in pieces)
        if (Pieces.roofCorners.containsKey(p.type)) p,
    ];
    final b = pieces.isEmpty ? null : c._state.bases[pieces.first.base];
    if (b == null || corners.length != 4) {
      _v3Lines.add('FALLA v3_kit_cabana: no está la cabaña de v3_kit_fila '
          '(${corners.length} esquinas)');
      _write('v3.txt', '${_v3Lines.join('\n')}\n');
      _v3 + 1 < _v3Views.length ? _v3Start(_v3 + 1) : _finish();
      return;
    }
    final f = b.frame;
    final cx = corners.map((p) => p.x).reduce((a, b) => a + b) / 4;
    final cz = corners.map((p) => p.z).reduce((a, b) => a + b) / 4;
    final floor = corners.first.h;
    // Atrás (+z del plano) a la izquierda (−x), en el marco de la obra:
    // el plano se proyecta girado, así que se busca la dirección con la
    // puerta: del centro a la puerta, y de ahí hacia el costado con
    // ventana.
    final door = pieces.firstWhere((p) => Pieces.frames[p.type]?.door ?? false,
        orElse: () => corners.first);
    final side = pieces.firstWhere(
        (p) =>
            Pieces.frames[p.type] != null &&
            !(Pieces.frames[p.type]!.door) &&
            (p.yaw - door.yaw).abs() > 0.5 &&
            ((p.yaw - door.yaw).abs() - math.pi).abs() > 0.5,
        orElse: () => door);
    final toDoor = math.atan2(door.z - cz, door.x - cx);
    final toSide = math.atan2(side.z - cz, side.x - cx);
    // El rumbo entre los dos (la bisectriz de las dos fachadas).
    final prefer = math.atan2(math.sin(toDoor) + math.sin(toSide),
        math.cos(toDoor) + math.cos(toSide));
    final spot = f.toWorld(cx + math.cos(prefer) * 4.5,
        cz + math.sin(prefer) * 4.5);
    final d = spot.normalized();
    _put(d * c.game.flightWorld.floorRadius(d));
    c.game.zoom(0);
    _emptyHand();
    _v3Aim(f, cx, cz, floor + 0.5, 5.2, 2.4, prefer);
    _v3Center = f.toWorld(cx, cz, floor + 0.5);
    _v3NoteFrame();
    _write('v3.txt', '${_v3Lines.join('\n')}\n');
    c.game.zoom(1);
    _phase = 6;
    _at = _clock;
    _shot = false;
    _fpsSum = 0;
    _fpsN = 0;
    _worst = 0;
  }

  /// Lo que baja bajo su pie un cimiento sin máscara (el de las aldeas):
  /// el dibujo de siempre (2 niveles), no el máximo del choque.
  static const _folkSink = 2 * BuildGrid.level;

  /// El centro de la obra de la vista v3 (para validar el encuadre).
  vm.Vector3? _v3Center;

  /// Pone la cámara a [dist] u de (x, z) del marco, a [rise] u sobre el
  /// terreno de donde queda, mirando (x, z, [lookH]). Prueba vueltas de
  /// a 45° desde [prefer] y se queda con la primera que ve la obra sin
  /// terreno ni rocas en medio (`construccion_v3.md` §11: la foto de
  /// v3_pilares salió tapada).
  ///
  /// Con [also], tampoco nada entre el ojo y esos puntos (las esquinas de
  /// un plano grande: en la corrida 15 una roca tapaba media casa de
  /// ladrillo y el centro se veía).
  void _v3Aim(BaseFrame f, double x, double z, double lookH, double dist,
      double rise, double prefer,
      {List<vm.Vector3> also = const [],
      List<double>? turns,
      List<double> reach = const [1]}) {
    final target = f.toWorld(x, z, lookH);
    vm.Vector3? first;
    final tries = [
      for (final k in reach)
        for (final t in turns ??
            [for (final k in [0, 1, -1, 2, -2, 3, -3, 4]) k * math.pi / 4])
          (t, k),
    ];
    for (final (turn, k) in tries) {
      final a = prefer + turn;
      final ex = x + math.cos(a) * dist * k, ez = z + math.sin(a) * dist * k;
      final eh = math.max(c._terrainH(f, ex, ez) + rise, lookH + 0.3);
      final eye = f.toWorld(ex, ez, eh);
      first ??= eye;
      // Las esquinas del lado del ojo (a las de atrás las tapa la casa).
      final mid = eye.distanceTo(target);
      if (_clear(eye, target) &&
          also.every((p) =>
              eye.distanceTo(p) > mid ||
              _clear(eye, p, skip: 0.6, radius: 0.35))) {
        _eye = eye;
        _look = target;
        return;
      }
    }
    _eye = first;
    _look = target;
  }

  /// Si de [eye] se ve [target]: ni el terreno ni algo sólido (una roca,
  /// un árbol) en medio. Los últimos 2,6 u (la obra misma) no cuentan.
  bool _clear(vm.Vector3 eye, vm.Vector3 target,
      {double skip = 2.6, double radius = 0.15}) {
    final w = c.game.flightWorld;
    final span = target - eye;
    final len = span.length;
    const step = 0.25;
    for (var t = step; t < len - skip; t += step) {
      final p = eye + span * (t / len);
      final d = p.normalized();
      if (p.length < w.floorRadius(d) + 0.05) return false;
      if (w.obstaclePush(p, radius) != null) return false;
    }
    return true;
  }

  /// Anota si el centro de la obra queda en el encuadre: a menos de 15 u
  /// y a menos de 25° del centro de la vista, sin nada en medio.
  void _v3NoteFrame() {
    final eye = _eye, look = _look, center = _v3Center;
    if (eye == null || look == null || center == null) return;
    final to = center - eye;
    final dist = to.length;
    final view = (look - eye)..normalize();
    final ang = math.acos((to.normalized().dot(view)).clamp(-1.0, 1.0)) *
        180 /
        math.pi;
    final clear = _clear(eye, center);
    final ok = dist < 15 && ang < 25 && clear;
    _v3Lines.add('  ${ok ? 'BIEN' : 'FALLA'} encuadre: el centro de la obra '
        'a ${dist.toStringAsFixed(1)} u y ${ang.toStringAsFixed(0)}° del '
        'centro de la vista${clear ? '' : ', tapado (terreno o roca)'}');
  }

  /// La hora de la captura de la vista (para esperar a la nueva).
  DateTime? _pngBefore;

  /// La captura de [view] (la escribe el guion de afuera) ya está, más
  /// nueva que cuando se anunció la vista.
  bool _pngReady(String view) {
    final f = File('$_dir${Platform.pathSeparator}$view.png');
    if (!f.existsSync()) return false;
    final t = f.lastModifiedSync();
    final before = _pngBefore;
    return before == null || t.isAfter(before);
  }

  /// Dónde debe caer el fantasma del balcón (la 4.ª celda).
  ({double x, double z, double h})? _v3Cell;

  /// Qué dice el martillo mirando más allá del balcón: rojo «Sin apoyo»
  /// en la 4.ª celda es lo esperado.
  void _v3NoteGhost() {
    final a = c._hammer.aim, want = _v3Cell;
    if (a == null || want == null) {
      _v3Lines.add('FALLA fantasma: el martillo no mira nada');
      return;
    }
    final p = a.place;
    final there = (p.x - want.x).abs() < 0.1 &&
        (p.z - want.z).abs() < 0.1 &&
        (p.h - want.h).abs() < 0.01;
    final red = a.why == BuildState.noSupport;
    _v3Lines.add('${there && red ? 'BIEN' : 'FALLA'} fantasma: '
        '${there ? 'en la 4.ª celda' : 'en x ${p.x.toStringAsFixed(2)}, z '
            '${p.z.toStringAsFixed(2)}, alto ${p.h.toStringAsFixed(2)}'}, '
        '${a.why == null ? 'verde' : 'rojo: ${a.why}'}');
  }

  void _v3Build() {
    var bp = _v3Plans[_v3];
    String? copyNote;
    if (_v3 == 4) {
      // Etapa 4 (§7): doble clic en una pared de v3_ventanas (la obra
      // entera por apoyo), Ctrl+C y pegar delante con Enter.
      final first = _holedIds.where(c._state.pieces.containsKey).firstOrNull;
      final p = first == null ? null : c._state.pieces[first];
      final sup = p == null ? null : c._state.supportOf(p.base);
      final clicked = p == null ? <int>{} : (sup?.connected(p.id) ?? {p.id});
      // El doble clic elige la obra de v3_ventanas y nada más (antes se
      // traía la casa del techo de 45° por los cimientos).
      final mine = {
        for (final id in _holedIds)
          if (c._state.pieces.containsKey(id)) id,
      };
      final only = clicked.length == mine.length && clicked.containsAll(mine);
      _v3Lines.add('  ${only ? 'BIEN' : 'FALLA'} doble clic: '
          '${clicked.length} piezas (la obra tiene ${mine.length})');
      // Se copia la obra de la prueba aunque el doble clic falle.
      final whole = mine;
      // La caja arrastrada desde arriba sobre la misma huella elige lo
      // mismo.
      if (p != null && whole.isNotEmpty) {
        var x0 = double.infinity, z0 = double.infinity;
        var x1 = -double.infinity, z1 = -double.infinity;
        for (final id in whole) {
          final q = c._state.pieces[id]!;
          x0 = math.min(x0, q.x);
          z0 = math.min(z0, q.z);
          x1 = math.max(x1, q.x);
          z1 = math.max(z1, q.z);
        }
        final box = c._state.piecesInBox(p.base, x0, z0, x1, z1);
        final same = box.length == whole.length && box.containsAll(whole);
        _v3Lines.add('  ${same ? 'BIEN' : 'FALLA'} caja arrastrada sobre la '
            'huella: ${box.length} piezas (doble clic: ${whole.length})');
      }
      c._hammer._setSelection(whole);
      final ok = c._hammer.copySelection();
      final copied = c._hammer.clipboard;
      copyNote = '  ${ok && copied != null ? 'BIEN' : 'FALLA'} copiar: '
          '${whole.length} piezas elegidas (de ${_holedIds.length}), '
          '${copied?.pieces.length ?? 0} en el plano, '
          '${copied?.masks.length ?? 0} con huecos';
      c._hammer.clearSelection();
      c._hammer.plan = null;
      if (copied != null) bp = copied;
    }
    _v3Stock(bp);
    _v3Scaffold = null;
    final why = c._hammer.buildPlanAhead(bp, search: true);
    if (why == null) _v3Scaffold = c._hammer.testScaffold;
    if (copyNote != null) _v3Lines.add(copyNote);
    final base = c._hammer.testBase;
    final b = base == null ? null : c._state.bases[base];
    final made = [
      for (final p in c._state.pieces.values)
        if (!_before.contains(p.id) && p.base == base) p,
    ];
    final name = _v3Views[_v3];
    if (why != null || b == null || made.isEmpty) {
      _v3Lines.add('FALLA $name: no se pudo poner «${bp.name}» · '
          '${why ?? 'sin piezas'} (semilla ${c.game.planetSeed}, viajero en '
          '${_where(c._pos)})');
      _v3Lines.addAll(c._hammer.searchLog.map((l) => '  $l'));
      _write('v3.txt', '${_v3Lines.join('\n')}\n');
      _v3Clear();
      _v3 + 1 < _v3Views.length ? _v3Start(_v3 + 1) : _finish();
      return;
    }
    final f = b.frame;
    final sup = c._state.supportOf(b.id);
    final loose = made.where((p) => !(sup?.supported(p.id) ?? true)).length;
    final left = c._state.scaffolds[_v3Scaffold]?.pending.length ?? 0;
    _v3Lines.add('${loose == 0 && left == 0 ? 'BIEN' : 'FALLA'} $name: '
        '${made.length} piezas, $loose sin apoyo, $left sin construir '
        '(rumbo +${c._hammer.lastHeading * 45}°)');
    double gapOf(PieceRecord p) => p.h - c._terrainH(f, p.x, p.z);
    if (_v3 == 4) {
      // La copia trae los huecos de cada pared.
      var same = 0;
      for (final p in made) {
        final m = ObraProbe.holeMasks[p.type];
        if (m != null && p.mask == m) same++;
      }
      final want = ObraProbe.holeMasks.length;
      _v3Lines.add('  ${same == want ? 'BIEN' : 'FALLA'} pegar: $same de '
          '$want paredes con los mismos huecos que el original');
    }
    if (_v3 == 3) {
      // Etapa 3 (§5): abre los huecos de cada pared por el pedido `hueco`.
      var done = 0;
      final asked = <String>[];
      for (final p in made) {
        final m = ObraProbe.holeMasks[p.type];
        if (m == null) continue;
        c._request({
          'k': 'hueco',
          'p': p.id,
          'm': m,
          'inv': const <String, int>{},
          'cofres': const <String, Object>{},
        });
        final now = c._state.pieces[p.id]?.mask ?? 0;
        if (now == m) done++;
        asked.add('${Pieces.of(p.type)!.name.toLowerCase()} '
            '${WallHoles.holes(m).toRadixString(2).padLeft(16, '0')}'
            '${WallHoles.glass(m) != 0 ? ' con vidrio' : ''}');
      }
      _holedIds = [for (final p in made) p.id];
      final want = ObraProbe.holeMasks.length;
      _v3Lines.add('  ${done == want ? 'BIEN' : 'FALLA'} huecos: $done de '
          '$want paredes abiertas (${asked.join('; ')})');
      // Una fila entera: el anfitrión lo rechaza.
      final stone = made.firstWhere((p) => p.type == Pieces.paredPiedra);
      final before = c._state.pieces[stone.id]!.mask;
      c._request({
        'k': 'hueco',
        'p': stone.id,
        'm': before | 0xF0,
        'inv': const <String, int>{},
        'cofres': const <String, Object>{},
      });
      final kept = c._state.pieces[stone.id]!.mask == before;
      _v3Lines.add('  ${kept ? 'BIEN' : 'FALLA'} una fila entera abierta: '
          '${WallHoles.why(stone.type, before | 0xF0)}'
          '${kept ? ', el anfitrión no la abre' : ', ¡se abrió!'}');
    }
    if (_v3 == 5) {
      // El kit de 2b: lo que se armó de cada pieza nueva.
      int count(bool Function(String t) f) =>
          made.where((p) => f(p.type)).length;
      final corners = count(Pieces.roofCorners.containsKey);
      final doors = count((t) => Pieces.frames[t]?.door ?? false);
      final windows = count((t) => !(Pieces.frames[t]?.door ?? true));
      const kinds = {
        Pieces.pared,
        Pieces.paredTroncos,
        Pieces.paredPiedra,
        Pieces.paredSillar,
        Pieces.paredLadrillo,
        Pieces.paredAdobe,
      };
      final walls = {
        for (final p in made)
          if (kinds.contains(p.type)) p.type,
      }.length;
      final ok = corners == 4 && doors == 1 && windows == 2 && walls == 6;
      _v3Lines.add('  ${ok ? 'BIEN' : 'FALLA'} kit 2b: $corners esquinas de '
          'techo, $doors marco de puerta, $windows de ventana; $walls '
          'materiales en la fila');
    }
    if (_v3 == 0) {
      // Cuánto baja cada pilar hasta el terreno (en la ladera, distinto).
      final gaps = [
        for (final p in made)
          if (p.type == Pieces.pilarPiedra) gapOf(p),
      ]..sort();
      if (gaps.isNotEmpty) {
        _v3Lines.add('  pilares: ${gaps.length}, del pie al terreno de '
            '${gaps.first.toStringAsFixed(2)} a ${gaps.last.toStringAsFixed(2)} '
            'u (se hunden hasta ${(2 * BuildGrid.level + 0.2).toStringAsFixed(2)})');
        // Cada pilar es una pieza que baja justo hasta el terreno (§2.1):
        // lo que baja contra el hueco de verdad.
        var worst = 0.0;
        for (final p in made) {
          if (p.type != Pieces.pilarPiedra) continue;
          final off = (PillarDepth.depthOf(p.mask) - gapOf(p)).abs();
          worst = math.max(worst, p.mask == 0 ? double.infinity : off);
        }
        _v3Lines.add('  ${worst < 0.05 ? 'BIEN' : 'FALLA'} pilares de una '
            'pieza hasta el suelo: el que más erra, por '
            '${worst.isFinite ? worst.toStringAsFixed(3) : 'sin medir'} u');
      }
    } else if (_v3 == 1) {
      // La 4.ª celda del balcón: un piso más allá del último, hacia
      // afuera de la pared (§4: la madera sale 3).
      final wall = made.firstWhere((p) => p.type == Pieces.zocaloPiedra);
      var nx = -math.sin(wall.yaw), nz = math.cos(wall.yaw);
      final floors = made.where((p) => p.type == Pieces.suelo).toList();
      double out(PieceRecord p) =>
          (p.x - wall.x) * nx + (p.z - wall.z) * nz;
      if (floors.map(out).reduce(math.max) <
          -floors.map(out).reduce(math.min)) {
        nx = -nx;
        nz = -nz;
      }
      final last = floors.reduce((a, b) => out(a) >= out(b) ? a : b);
      const cell = BuildGrid.cell;
      final x4 = last.x + nx * cell, z4 = last.z + nz * cell;
      final w4 = c._state.supportProblem(b.id, Pieces.suelo, x4, z4, 0, last.h);
      final s3 = sup?.of(last.id) ?? 1;
      _v3Lines.add('  3.ª celda: apoyo ${s3.toStringAsFixed(2)}; '
          '4.ª celda: ${w4 ?? 'con apoyo (FALLA)'}');
      // El martillo con el suelo, mirando la cara de afuera de la 3.ª
      // celda: el fantasma cae en la 4.ª y va rojo.
      _holdPiece(Pieces.suelo);
      const half = cell / 2;
      final fx = last.x + nx * half, fz = last.z + nz * half;
      final sx = nz, sz = -nx;
      _eye = f.toWorld(fx + nx * 2.4 + sx * 1.2, fz + nz * 2.4 + sz * 1.2,
          last.h + 0.3);
      _look = f.toWorld(fx, fz, last.h + 0.035);
      _v3Cell = (x: x4, z: z4, h: last.h);
    }
    _write('v3.txt', '${_v3Lines.join('\n')}\n');
    _write('v3.txt', '${_v3Lines.join('\n')}\n');
    // El centro de la obra y su piso.
    var cx = 0.0, cz = 0.0, top = -double.infinity, floor = double.infinity;
    for (final p in made) {
      cx += p.x;
      cz += p.z;
      top = math.max(top, p.h);
      floor = math.min(floor, p.h);
    }
    cx /= made.length;
    cz /= made.length;
    final away = _houseAhead2!;
    final ox = away.dot(f.east), oz = away.dot(f.north);
    // Del lado del viajero y de costado (como antes), o la vuelta que
    // primero vea la obra sin terreno ni rocas en medio.
    final prefer = math.atan2(-oz + ox, -ox - oz);
    if (_v3 == 0) {
      // Bajo: se ven los pilares bajo el piso.
      final g = c._terrainH(f, cx, cz);
      _v3Aim(f, cx, cz, g + 0.6, 5.0, 0.9, prefer);
    } else if (_v3 == 2) {
      // Arriba: el techo de 45°, la cumbrera, un hastial y las diagonales.
      _v3Aim(f, cx, cz, floor + 1.0, 5.4, 2.4, prefer);
    } else if (_v3 == 5) {
      // De frente a la fila de materiales (la cabaña, en la vista que
      // sigue): el centro de la fila, no el de todo el plano.
      const row = {
        Pieces.pared,
        Pieces.paredPiedra,
        Pieces.paredSillar,
        Pieces.paredLadrillo,
        Pieces.paredAdobe,
      };
      final walls = made.where((p) => row.contains(p.type)).toList();
      if (walls.isNotEmpty) {
        cx = walls.map((p) => p.x).reduce((a, b) => a + b) / walls.length;
        cz = walls.map((p) => p.z).reduce((a, b) => a + b) / walls.length;
        // Las 6 en fila: de la madera (x 0,5c) a la de adobe (5,5c).
        cx -= 0.3 * BuildGrid.cell;
      }
      _kitMade = [for (final p in made) p.id];
      _v3Aim(f, cx, cz, floor + 0.4, 4.4, 0.9, -math.pi / 2);
    } else if (_v3 >= 8) {
      _v3PlanView(f, made, cx, cz, floor, top);
    } else if (_v3 >= 3) {
      // De frente a las paredes (del lado de los pisos), un poco arriba.
      _v3Aim(f, cx, cz, floor + 0.45, 4.2, 0.8, -math.pi / 2);
    }
    _v3Center = f.toWorld(cx, cz, floor + 0.5);
    _v3NoteFrame();
    c.game.zoom(1);
    _phase = 6;
    _at = _clock;
    _shot = false;
    _fpsSum = 0;
    _fpsN = 0;
    _worst = 0;
  }

  /// Un plano del juego (etapa 5b, §8): lo que tiene del kit y del
  /// cimiento en `v3.txt`, y la foto de 3/4 desde el frente de la puerta
  /// (la bisectriz entre el frente y un costado) y un poco arriba.
  void _v3PlanView(BaseFrame f, List<PieceRecord> made, double cx, double cz,
      double floor, double top) {
    int count(bool Function(String t) ok) =>
        made.where((p) => ok(p.type)).length;
    final blocks = count((t) =>
        Pieces.of(t)?.category == PieceCategory.blocks);
    final frames = count(Pieces.frames.containsKey);
    final logs = count((t) => t.contains('troncos'));
    final sod = count((t) => t == Pieces.techoPasto);
    final feet = count((t) => t == Pieces.cimientoPiedra);
    final posts = count(PlanSeat.stiltTypes.contains);
    final steps = count((t) => t == PlanSeat.stoneStep);
    _v3Lines.add('  ${blocks == 0 ? 'BIEN' : 'FALLA'} kit: $frames marcos, '
        '$logs de troncos, $sod de techo de pasto, $blocks bloques; '
        '$feet cimientos, $posts pilares, $steps tramos de escalinata');
    final door = made.where((p) => Pieces.of(p.type)?.use == PieceUse.door);
    var prefer = -math.pi / 2;
    if (door.isNotEmpty) {
      final d = door.first;
      final toDoor = math.atan2(d.z - cz, d.x - cx);
      // 3/4 suave: 20° del frente hacia un costado (corrida 16: con 40° y
      // vueltas de 45° la de ladrillo salió de costado, del hastial).
      prefer = toDoor + 0.35;
    }
    var span = 0.0;
    for (final p in made) {
      span = math.max(span, math.sqrt(
          (p.x - cx) * (p.x - cx) + (p.z - cz) * (p.z - cz)));
    }
    final tall = top - floor;
    // Las cuatro esquinas de la huella, a media altura: que ninguna quede
    // tapada (corrida 15).
    var x0 = double.infinity, z0 = double.infinity;
    var x1 = -double.infinity, z1 = -double.infinity;
    for (final p in made) {
      x0 = math.min(x0, p.x);
      z0 = math.min(z0, p.z);
      x1 = math.max(x1, p.x);
      z1 = math.max(z1, p.z);
    }
    final midH = floor + math.min(0.8, tall / 2);
    _v3Aim(f, cx, cz, floor + math.min(1.0, tall / 2 + 0.3),
        3.2 + span * 1.3, 1.6 + tall * 0.25, prefer,
        // Siempre del lado de la puerta: se corre o se acerca antes que
        // mirar otra cara.
        turns: const [0, 0.3, -0.3, -0.6, 0.6],
        reach: const [1, 0.75, 1.3],
        also: [
      f.toWorld(x0, z0, midH),
      f.toWorld(x1, z0, midH),
      f.toWorld(x0, z1, midH),
      f.toWorld(x1, z1, midH),
    ]);
  }

  /// El andamio de la vista v3 en curso (para limpiarlo si falla).
  int? _v3Scaffold;

  /// Le da al viajero lo que pide el plano [bp] (y su cimiento) de sobra:
  /// la prueba mide la obra, no el inventario (con lo justo, el balcón no
  /// tenía piedra y el techo armaba 2 piezas).
  void _v3Stock(Blueprint bp) {
    final inv = c.inventory;
    final need = Blueprint.costOf(bp.pieces);
    for (final e in Pieces.of(PlanSeat.stoneFooting)!.cost.entries) {
      need[e.key] = (need[e.key] ?? 0) + e.value * 24;
    }
    final short = <String>[];
    for (final e in need.entries) {
      final want = e.value * 2 + 10;
      final have = inv.count(e.key);
      if (have >= want) continue;
      final lost = inv.add(e.key, want - have);
      if (lost > 0) short.add('$lost ${e.key}');
    }
    if (short.isNotEmpty) {
      _v3Lines.add('  (la mochila no tuvo lugar para ${short.join(', ')})');
    }
  }

  /// Lo que dejó una vista v3 que falló: su andamio y sus piezas (de
  /// arriba abajo), para que no estorben a la siguiente («Choca con otro
  /// andamio»).
  void _v3Clear() {
    final sc = _v3Scaffold;
    if (sc != null && c._state.scaffolds.containsKey(sc)) {
      c._request({'k': 'quitar_andamio', 'i': sc});
    }
    for (var pass = 0; pass < 6; pass++) {
      final left = [
        for (final p in c._state.pieces.values)
          if (!_before.contains(p.id)) p,
      ]..sort((a, b) => b.h.compareTo(a.h));
      if (left.isEmpty) break;
      for (final p in left) {
        c._request({'k': 'desarmar', 'i': p.id});
      }
    }
  }

  void _finish() {
    // Antes de cerrar, el modo obra cerca de una fogata (§7.1).
    if (_fireView < 0) {
      _fireStart(0);
      return;
    }
    _eye = _look = null;
    c.game.followOverride(null, null, 0);
    _write('estado.txt', 'fin');
    _phase = 9;
  }

  // ── El modo obra cerca de una fogata (`construccion_v3.md` §7.1) ───

  static const _fireViews = ['fogata_fuera', 'fogata_dentro'];

  /// La vista de la fogata (-1: sin empezar).
  int _fireView = -1;
  final List<String> _fireLines = [];
  vm.Vector3? _fireSpot, _fireAhead;

  /// fogata_fuera: el viajero lejos (a más de 40 u) de toda fogata.
  /// fogata_dentro: ahí mismo, con una fogata a 3 u.
  void _fireStart(int k) {
    _fireView = k;
    _at = _clock;
    _shot = false;
    _pngAt = null;
    _eye = _look = null;
    if (c.active.value) c.toggleBuild();
    _holdBlock();
    final up = c._pos.normalized();
    final hf = BaseFrame(c._pos.clone(), up);
    if (k == 0) {
      // Un lugar sin fogatas a 40 u: donde está o más lejos, en 8 rumbos.
      vm.Vector3? spot;
      final fires = c._fires.toList();
      for (final r in [0.0, 60.0, 120.0, 240.0, 480.0]) {
        for (var i = 0; i < (r == 0 ? 1 : 8); i++) {
          final a = i * math.pi / 4;
          final d = hf.toWorld(math.cos(a) * r, math.sin(a) * r).normalized();
          final at = d * c.game.flightWorld.floorRadius(d);
          if (BuildFire.nearest(fires, at) == null) {
            spot = at;
            break;
          }
        }
        if (spot != null) break;
      }
      if (spot == null) {
        _fireLines.add('FALLA fogata_fuera: no hay lugar sin fogata a 40 u');
        _write('fogata.txt', '${_fireLines.join('\n')}\n');
        _finish();
        return;
      }
      _put(spot);
      _fireSpot = spot;
      final f = BaseFrame(spot, spot.normalized());
      _fireAhead = (f.toWorld(1, 0) - spot)..normalize();
    } else {
      // La fogata a 3 u, delante.
      final spot = _fireSpot!, ahead = _fireAhead!;
      final d = (spot + ahead * 3.0).normalized();
      c.camp.placeForProbe(Items.fogata, d * c.game.flightWorld.floorRadius(d));
    }
    _phase = 7;
  }

  void _fireTick() {
    final t = _clock - _at;
    final name = _fireViews[_fireView];
    if (!_shot && t > 2) {
      _shot = true;
      _fireCheck(name);
      final spot = _fireSpot!, ahead = _fireAhead!;
      final up = spot.normalized();
      final side = up.cross(ahead)..normalize();
      _eye = spot - ahead * 3.0 + side * 2.0 + up * 2.2;
      _look = spot + ahead * 1.5 + up * 0.3;
      final png = File('$_dir${Platform.pathSeparator}$name.png');
      _pngBefore = png.existsSync() ? png.lastModifiedSync() : null;
      _write('estado.txt', name);
    } else if (_shot &&
        _pngAt == null &&
        ((t > 4.5 && _pngReady(name)) || t > 25)) {
      _pngAt = t;
      _lastPng = DateTime.now();
    } else if (_pngAt case final at? when t > at + 1.5) {
      _pngAt = null;
      _fireView + 1 < _fireViews.length
          ? _fireStart(_fireView + 1)
          : _finish();
    }
  }

  /// Aprieta B y V como el jugador y anota si el modo obra se abrió.
  void _fireCheck(String name) {
    final near = c.fireNear;
    final dist = near?.distanceTo(c._pos);
    final live = c._hammer.live;
    c.toggleBuild();
    final inB = c.active.value;
    var cam = '';
    if (inB) {
      // La cámara llevada a 80 u de la fogata vuelve a su esfera.
      final fire = c._fireAt!;
      final away = (c._camEye - fire)..normalize();
      c._camEye.setFrom(fire + (away.length2 > 0 ? away : fire.normalized()) * 80);
      c._clampCam();
      final r = c._camEye.distanceTo(fire);
      cam = ', cámara llevada a 80 u queda a ${r.toStringAsFixed(1)} u';
      if (r > BuildFire.reach + 0.05) cam += ' (FALLA: sale de la esfera)';
      c.toggleBuild();
    }
    c.hammerKey(LogicalKeyboardKey.keyV, shift: false, ctrl: false);
    final sel = c._hammer.selecting;
    if (sel) c.hammerKey(LogicalKeyboardKey.keyV, shift: false, ctrl: false);
    final want = _fireView == 1;
    final ok = live &&
        inB == want &&
        sel == want &&
        !cam.contains('FALLA');
    _fireLines.add('${ok ? 'BIEN' : 'FALLA'} $name: fogata más cercana '
        '${dist == null ? 'a más de 40 u' : 'a ${dist.toStringAsFixed(1)} u'}'
        '; martillo ${live ? 'en la mano' : 'NO en la mano'}; B '
        '${inB ? 'abre la cámara libre' : 'no abre (aviso)'}; V '
        '${sel ? 'selecciona' : 'no selecciona (aviso)'}$cam');
    _write('fogata.txt', '${_fireLines.join('\n')}\n');
  }

  // ── La casa de un plano (§16, pendiente 1) ─────────────────────────

  static const _houseViews = ['casa_frente', 'casa_lado', 'casa_adentro'];
  static const _housePlan = 'casa_ladrillo';

  /// Hacia dónde se levanta la casa (lejos de la obra) y su base.
  vm.Vector3? _houseAhead;
  int? _houseBase;
  final Set<int> _before = {};
  final List<String> _houseLines = [];
  double _fpsSum = 0, _worst = 0;
  int _fpsN = 0;

  /// El viajero a 9 u de la obra, del lado opuesto a la cerca, mirando
  /// hacia afuera: ahí va la casa.
  void _houseStart(BuildBase b, PieceRecord wall) {
    final f = b.frame;
    final w = f.toWorld(wall.x, wall.z, wall.h);
    var away = w - b.center;
    away.sub(f.up * away.dot(f.up));
    if (away.length2 < 1e-6) away = f.east.clone();
    away.normalize();
    final spot = b.center + away * 9.0;
    final d = spot.normalized();
    final foot = d * c.game.flightWorld.floorRadius(d);
    _put(foot);
    _houseAhead = away;
    _eye = foot + d * 1.4;
    _look = foot + away * 6.0 + d * 0.2;
    _before
      ..clear()
      ..addAll([for (final p in c._state.pieces.values) p.id]);
    _phase = 3;
    _at = _clock;
  }

  void _houseBuild() {
    final bp = Blueprints.of(_housePlan);
    final why = bp == null ? 'no está el plano' : c._hammer.buildPlanAhead(bp);
    final base = c._hammer.testBase;
    final made = [
      for (final p in c._state.pieces.values)
        if (!_before.contains(p.id)) p,
    ];
    final sc = c._state.scaffolds[c._hammer.testScaffold];
    final left = sc == null ? 0 : sc.pending.length;
    _houseLines.add(why != null
        ? 'FALLA casa: no se pudo poner el plano «$_housePlan» · $why'
        : '${left == 0 ? 'BIEN' : 'FALLA'} casa: ${made.length} piezas '
            'construidas${left == 0 ? '' : ', $left sin construir'}');
    _write('casa.txt', '${_houseLines.join('\n')}\n');
    if (why != null || made.isEmpty || base == null) {
      _finish();
      return;
    }
    _houseBase = base;
    c.game.zoom(1); // 3.ª persona: el viajero se ve junto a la casa.
    // Sin el martillo: su fantasma taparía la vista de adentro.
    c.camp.select(0);
    _phase = 4;
    _view = -1;
    _houseNext();
  }

  void _houseNext() {
    _view++;
    _at = _clock;
    _shot = false;
    _fpsSum = 0;
    _fpsN = 0;
    _worst = 0;
    final b = c._state.bases[_houseBase];
    final ahead = _houseAhead;
    final made = [
      for (final p in c._state.pieces.values)
        if (!_before.contains(p.id) && p.base == _houseBase) p,
    ];
    if (_view >= _houseViews.length && ahead != null) {
      _v3Start(0);
      return;
    }
    if (_view >= _houseViews.length || b == null || ahead == null ||
        made.isEmpty) {
      _finish();
      return;
    }
    // El centro y el alto de la casa, en el marco de su base; la puerta
    // dice dónde está el frente y a qué alto está el piso.
    var x = 0.0, z = 0.0, top = 0.0;
    for (final p in made) {
      x += p.x;
      z += p.z;
      top = math.max(top, p.h);
    }
    x /= made.length;
    z /= made.length;
    final door = made.where((p) => p.def.use == PieceUse.door).firstOrNull;
    final f = b.frame;
    var ox = ahead.dot(f.east), oz = ahead.dot(f.north);
    var floor = made.map((p) => p.h).reduce(math.min);
    var dx = x, dz = z;
    if (door != null) {
      floor = door.h;
      dx = door.x;
      dz = door.z;
      // Hacia afuera: la normal de la puerta, del lado contrario al centro.
      var nx = -math.sin(door.yaw), nz = math.cos(door.yaw);
      if ((door.x - x) * nx + (door.z - z) * nz < 0) {
        nx = -nx;
        nz = -nz;
      }
      ox = nx;
      oz = nz;
    }
    final sx = -oz, sz = ox;
    final mid = floor + (top - floor) * 0.5;
    vm.Vector3 at(double px, double pz, double h) => f.toWorld(px, pz, h);
    switch (_houseViews[_view]) {
      case 'casa_frente':
        // Delante de la puerta, un poco en diagonal y arriba.
        _put(at(dx + ox * 2.2 + sx * 1.2, dz + oz * 2.2 + sz * 1.2,
            floor + 0.05));
        _eye = at(x + ox * 7.5 + sx * 3.0, z + oz * 7.5 + sz * 3.0, top + 1.8);
        _look = at(x, z, mid);
      case 'casa_lado':
        // Desde la esquina de atrás, para ver el costado y el techo.
        _eye = at(x - ox * 5.5 + sx * 6.5, z - oz * 5.5 + sz * 6.5, top + 1.2);
        _look = at(x, z, mid);
      case 'casa_adentro':
        // Recién entrando por la puerta, mirando hacia adentro.
        _put(at(dx - ox * 0.5, dz - oz * 0.5, floor + 0.05));
        _eye = at(dx - ox * 0.25 + sx * 0.25, dz - oz * 0.25 + sz * 0.25,
            floor + 0.95);
        _look = at(x - ox * 0.9 - sx * 0.4, z - oz * 0.9 - sz * 0.4,
            floor + 0.55);
    }
  }

  /// Anota los FPS de la vista de la casa (60 firmes, §16).
  void _noteHouse() {
    final avg = _fpsN == 0 ? 0.0 : _fpsSum / _fpsN;
    final ok = avg >= 58 && _worst < 25;
    _houseLines.add('${ok ? 'BIEN' : 'FALLA'} ${_houseViews[_view]}: '
        '${avg.toStringAsFixed(1)} FPS de media, peor cuadro '
        '${_worst.toStringAsFixed(1)} ms');
    _write('casa.txt', '${_houseLines.join('\n')}\n');
  }

  /// La cámara de la vista (después de la de construcción, que la suelta
  /// cada cuadro).
  void camera() {
    final eye = _eye, look = _look;
    if (eye == null || look == null) return;
    c.game.followOverride(eye, (look - eye)..normalize(), 1);
  }

  void _next() {
    _view++;
    _at = _clock;
    _shot = false;
    final b = c._state.bases[_base];
    final found =
        b == null ? null : ObraProbe.find(c._state.piecesOf(b.id).toList());
    if (_view >= _views.length && b != null && found != null) {
      _houseStart(b, found.wall);
      return;
    }
    if (_view >= _views.length || b == null || found == null) {
      _finish();
      return;
    }
    final f = b.frame;
    final (:stair, :upper, :wall, :door, :fence) = found;
    final ux = -math.sin(stair.yaw), uz = math.cos(stair.yaw);
    final px = uz, pz = -ux;
    final nx = -math.sin(wall.yaw), nz = math.cos(wall.yaw);
    final ax = math.cos(wall.yaw), az = math.sin(wall.yaw);
    vm.Vector3 at(double x, double z, double h) => f.toWorld(x, z, h);
    // Del lado de la cerca (sin piso encima).
    final side = ((fence.x - wall.x) * nx + (fence.z - wall.z) * nz).sign;
    final sx = nx * side, sz = nz * side;
    _expect = null;
    switch (_views[_view]) {
      case 'escalera_costado':
        // El viajero a un lado; la cámara de costado a la escalera.
        _put(at(stair.x - ux * 2.2 * ObraProbe.c, stair.z - uz * 2.2 * ObraProbe.c,
            stair.h + 0.1));
        _eye = at(stair.x - px * 2.6 + ux * 0.2, stair.z - pz * 2.6 + uz * 0.2,
            stair.h + 1.1);
        _look = at(stair.x, stair.z, stair.h + 0.4);
      case 'jugador_arriba':
        final top = upper.h + WalkSurfaces.slabTop;
        _put(at(upper.x, upper.z, top + 0.05));
        _eye = at(upper.x - px * 2.4 - ux * 2.4, upper.z - pz * 2.4 - uz * 2.4,
            top + 1.6);
        _look = at(upper.x, upper.z, top + 0.3);
      case 'contra_pared':
        // Del lado de la cerca, pegado a la pared.
        _put(at(wall.x + sx * 0.26, wall.z + sz * 0.26, wall.h + 0.05));
        _eye = at(wall.x + sx * 2.4 + ax * 1.6, wall.z + sz * 2.4 + az * 1.6,
            wall.h + 1.2);
        _look = at(wall.x + sx * 0.2, wall.z + sz * 0.2, wall.h + 0.35);
      case 'bloque_sobre_piso':
        // Con el martillo y el bloque, mirando desde arriba la tapa del
        // piso alto: el fantasma va apoyado en él (§7.4). El viajero, abajo
        // al lado de la escalera (fuera del lugar).
        _holdBlock();
        _put(at(stair.x - ux * 2.2 * ObraProbe.c, stair.z - uz * 2.2 * ObraProbe.c,
            stair.h + 0.1));
        final top = upper.h + WalkSurfaces.slabTop;
        _eye = at(upper.x - px * 1.3 - ux * 1.3, upper.z - pz * 1.3 - uz * 1.3,
            top + 1.5);
        _look = at(upper.x, upper.z, top);
        _expect = (piece: upper, sx: 0, sz: 0);
      case 'bloque_contra_pared':
        // Mirando la cara de la pared del lado de la cerca, a media altura:
        // el bloque en la celda de este lado.
        _holdBlock();
        _put(at(wall.x + sx * 2.0 + ax * 1.2, wall.z + sz * 2.0 + az * 1.2,
            wall.h + 0.05));
        _eye = at(wall.x + sx * 1.6 + ax * 0.5, wall.z + sz * 1.6 + az * 0.5,
            wall.h + 0.9);
        _look = at(wall.x + sx * 0.03, wall.z + sz * 0.03, wall.h + 0.3);
        _expect = (piece: wall, sx: sx, sz: sz);
    }
  }

  /// La mano vacía: un lugar libre de la barra (si no hay, se pasa a la
  /// mochila lo de uno que no sea el martillo).
  void _emptyHand() {
    final inv = c.inventory;
    for (var i = 0; i < Inventory.hotbarSize; i++) {
      if (inv.slots[i] == null) {
        c.camp.select(i);
        return;
      }
    }
    int? free;
    for (var i = Inventory.hotbarSize; i < inv.slots.length; i++) {
      if (inv.slots[i] == null) {
        free = i;
        break;
      }
    }
    if (free == null) return;
    for (var i = Inventory.hotbarSize - 1; i >= 0; i--) {
      if (inv.slots[i]?.id == BuildMaterials.martillo) continue;
      c.camp.moveSlot(i, free);
      c.camp.select(i);
      return;
    }
  }

  /// El martillo en la mano y el bloque de piedra elegido.
  void _holdBlock() => _holdPiece(Pieces.bloquePiedra);

  /// El martillo en la mano y la pieza [type] elegida.
  void _holdPiece(String type) {
    final inv = c.inventory;
    const id = BuildMaterials.martillo;
    if (inv.count(id) == 0) inv.add(id, 1);
    final slot = inv.bringToBar(id, swapWith: () => 7);
    if (slot != null) c.camp.select(slot);
    final k = Pieces.all.indexWhere((d) => d.id == type);
    if (k >= 0 && c.selectedPiece.id != type) c.select(k);
  }

  /// Anota en `fantasma.txt` qué mira el martillo en esta vista y dónde
  /// cae el bloque (BIEN si toca la pieza esperada y va de su lado).
  void _noteGhost() {
    final want = _expect;
    if (want == null) return;
    final a = c._hammer.aim;
    final name = _views[_view];
    final String line;
    if (a == null) {
      line = 'FALLA $name: sin fantasma (el martillo no mira nada)';
    } else {
      final p = a.place, w = want.piece;
      final hit = a.piece?.id == w.id;
      final bool ok;
      if (want.sx == 0 && want.sz == 0) {
        // Sobre el piso: su celda y su nivel, apoyado.
        ok = hit &&
            (p.x - w.x).abs() < 0.36 &&
            (p.z - w.z).abs() < 0.36 &&
            (p.h - w.h).abs() < 0.01;
      } else {
        // Contra la pared: su nivel, del lado que se mira.
        ok = hit &&
            (p.h - w.h).abs() < 0.01 &&
            (p.x - w.x) * want.sx + (p.z - w.z) * want.sz > 0.2;
      }
      line = '${ok ? 'BIEN' : 'FALLA'} $name: mira '
          '${a.piece?.def.name.toLowerCase() ?? 'el terreno'}; el bloque va en '
          'x ${p.x.toStringAsFixed(2)}, z ${p.z.toStringAsFixed(2)}, '
          'alto ${p.h.toStringAsFixed(3)} (nivel ${p.level}; la pieza '
          'mirada: x ${w.x.toStringAsFixed(2)}, z ${w.z.toStringAsFixed(2)}, '
          'alto ${w.h.toStringAsFixed(3)})'
          '${a.why == null ? ', verde' : ', rojo: ${a.why}'}';
    }
    _ghostLines.add(line);
    _write('fantasma.txt', '${_ghostLines.join('\n')}\n');
  }

  /// Lleva al viajero a [to] (a sus pies, más el alto del cuerpo).
  void _put(vm.Vector3 to) {
    final want = to + to.normalized() * TravelerBody.feetBelowCenter;
    c.game.carry(want - c.game.localState.rider.position);
  }

  /// Abre o cierra la puerta de la obra ya mismo (la prueba no espera al
  /// pedido): el estado, lo que choca y la hoja.
  void _door(BuildBase b, List<PieceRecord> pieces, bool open) {
    for (final p in pieces) {
      if (p.def.use != PieceUse.door) continue;
      open ? c._state.openDoors.add(p.id) : c._state.openDoors.remove(p.id);
    }
    c._state.revision++;
    final solids = PieceRecords.solids(b, c._state.piecesOf(b.id),
        open: c._state.openDoors,
        groundAt: (x, z) => c._terrainH(b.frame, x, z));
    c.game.flightWorld.obstacles.put(('base', b.id), solids);
    _solids.put('obra', solids);
  }

  /// Lo que choca de la obra sola, para la prueba.
  final _solids = SceneryObstacles();

  void _write(String name, String text) {
    try {
      File('$_dir${Platform.pathSeparator}$name').writeAsStringSync(text);
    } on FileSystemException {
      // Sin carpeta: no hay registro.
    }
  }
}
