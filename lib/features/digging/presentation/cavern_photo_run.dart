part of 'dig_controller.dart';

/// `--foto-cueva <carpeta>` (`picar.md` §15.3): con `--prueba`, busca la
/// caverna con poza más cercana (si no hay, viaja de a 150 u) y la mira
/// desde la entrada del túnel, a la altura de los ojos, con la cascada y
/// la poza en el cuadro (`caverna`); después, en la superficie, cava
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

  String get _dir => DigController.cavePhotoDir ?? Directory.current.path;

  void tick(double dt) {
    _clock += dt;
    if (!_hooked) {
      _hooked = true;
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
    final t = _clock - _at;
    switch (_phase) {
      case 0:
        if (_clock < 20 ||
            c.game.localState.mounted ||
            c.game.localState.rider.mode != MotionMode.grounded) {
          return;
        }
        _home ??= c._me.clone();
        _next();
      case 1:
        // Que las cuevas cercanas se armen (tardan ~1 s en otro hilo).
        if (t < 4) return;
        final d = _nearestPool();
        if (d == null) {
          if (++_trips > 14) {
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
        _next();
      case 2:
        // Que se mallen los trozos de la cueva (~70 alrededor de la sala)
        // y salgan las flores.
        _entering.add(dt);
        if (t > 12) {
          _lines.add(_entering.report());
          _lines.add(_meshed(_decor!.hall));
          _write('estado.txt', 'caverna');
          _next();
        }
      case 3:
        if (t > 2) {
          _eye = _look = null;
          c.game.followOverride(null, null, 0);
          _put(_home!.normalized());
          _next();
        }
      case 4:
        if (t < 3) {
          if (t > 0.5) _still.add(dt);
          return;
        }
        _lines.add(_still.report());
        if (!_shaft()) {
          _lines.add('falla  Ningún pozo de 4 u cerca dio con mena');
          _end();
          return;
        }
        _next();
      case 5:
        // De a 3 golpes por cuadro (un jugador da ~3 por segundo: esto es
        // 60 veces más), midiendo cada cuadro.
        _digging.add(dt);
        for (var k = 0; k < 3; k++) {
          if (_steps!.moveNext()) {
            _hits = _steps!.current;
            continue;
          }
          _lines.add(_digging.report());
          _shaftDone();
          _next();
          break;
        }
      case 6:
        if (t > 6) {
          _write('estado.txt', 'picar_abajo');
          _next();
        }
      case 7:
        if (t > 2) _end();
    }
  }

  void _next() {
    _phase++;
    _at = _clock;
  }

  /// La sala con poza más cercana entre las cuevas cargadas.
  CavernDecor? _nearestPool() {
    final me = c._me;
    CavernDecor? best;
    var bestD = double.infinity;
    for (final op in c._ops?.natural ?? const <DigOp>[]) {
      if (!CavernDecor.isHall(op)) continue;
      final d = op.center.distanceTo(me);
      if (d >= bestD) continue;
      final decor = CavernDecor.of(op,
          entrance: CavernDecor.entranceOf(c._ops!.natural, op));
      if (decor.pool == null) continue;
      best = decor;
      bestD = d;
    }
    if (best != null) {
      _lines.add(
        'bien   Caverna con poza a ${bestD.toStringAsFixed(0)} u '
        '(sala de radio ${best.hall.radius.toStringAsFixed(2)} u, '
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
    final look = foot + (top - foot) * 0.16;
    vm.Vector3? eye;
    var how = '';
    final tunnel =
        CavernDecor.entranceOf(c._ops?.natural ?? const <DigOp>[], d.hall);
    if (tunnel != null) {
      for (var s = 1.2; s >= 0.35 && eye == null; s -= 0.05) {
        final q = hall.center + tunnel * (big * s);
        if (!_air(q)) continue;
        final dir = q.normalized();
        final floor = _floorBelow(dir, q.length);
        final e = dir * (floor + _eyeHeight);
        if (_clear(e, 0.35)) {
          eye = e;
          how = 'entrada del túnel, a ${(s * big).toStringAsFixed(1)} u del '
              'eje y ${_eyeHeight.toStringAsFixed(2)} u sobre el piso';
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
    _look = look;
    _lines.add(
      '${how.startsWith('entrada') ? 'bien ' : 'ojo  '}  Cámara: $how; '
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

  /// La cámara sobre el piso (u): la de tercera persona del juego, un
  /// poco arriba y detrás del viajero (a 0,3 u, la de sus ojos, el borde
  /// de la poza tapaba el pie de la cascada y no se veía el techo).
  static const _eyeHeight = 1.3;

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
    final done = ks.where((k) => c._chunks[k]?.node != null).length;
    return '${done == ks.length ? 'bien ' : 'ojo  '}  Trozos de la sala '
        'mallados: $done de ${ks.length}';
  }

  static const _clearance = 0.9;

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

  String report() {
    if (_dts.isEmpty) return 'ojo    Cuadros $name: ninguno';
    final total = _dts.reduce((a, b) => a + b);
    final worst = _dts.reduce(math.max) * 1000;
    final slow = _dts.where((d) => d > 1 / 58).length;
    final fps = _dts.length / total;
    return '${fps >= 58 && worst < 34 ? 'bien ' : 'ojo  '}  Cuadros $name: '
        '${_dts.length}, ${fps.toStringAsFixed(1)} FPS de media, peor '
        '${worst.toStringAsFixed(1)} ms, $slow sobre 17,2 ms';
  }
}
