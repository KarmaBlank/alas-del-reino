part of 'dig_controller.dart';

/// `--foto-cueva <carpeta>` con `ALAS_FOTO_BOCAS=1` (`cuevas_v2.md` §13.10):
/// ¿se ven las bocas y los barrancos desde la superficie? Desde el
/// inicio, busca la boca de 90 u² o más más cercana a menos de 1,2 km (por el área abierta
/// a 1 u bajo el suelo) y el barranco más cercano, y saca cada uno desde
/// 200, 120, 60 y 30 u (la cámara alta, mirando abajo; el viajero en el
/// suelo bajo la cámara, así se cargan las cuevas como al jugar). Escribe
/// cada nombre en `estado.txt` para que un script de afuera saque la foto,
/// «fin» al final, y lo medido en `foto_bocas.txt`.
class _MouthsPhotoRun {
  _MouthsPhotoRun(this.c);
  final DigController c;

  /// Si se pidió esta prueba.
  static final wanted = Platform.environment['ALAS_FOTO_BOCAS'] == '1';

  /// Desde dónde se saca cada blanco (u).
  static const distances = [200.0, 120.0, 60.0, 30.0];

  double _clock = 0, _at = 0;
  int _phase = 0;
  bool _hooked = false, _discarded = false;
  vm.Vector3? _eye, _look;
  final List<String> _lines = [];
  final List<({String name, vm.Vector3 eye, vm.Vector3 look, vm.Vector3 stand})>
      _plan = [];
  int _shot = 0, _shotBuilds = -1;
  double _shotQuiet = 0, _shotWait = 0;

  String get _dir => DigController.cavePhotoDir ?? Directory.current.path;

  /// Para aislar qué se ve por el hueco de una boca: `ALAS_FOTO_SIN=trozos`
  /// esconde las mallas de picado; `ALAS_FOTO_SIN=hundir`, el suelo sin
  /// hundir bajo ellas.
  static final _without = Platform.environment['ALAS_FOTO_SIN'] ?? '';

  void tick(double dt) {
    _clock += dt;
    if (_without == 'trozos') c.root.visible = false;
    if (_without == 'hundir') c.game.terrain?.setSinks(const {});
    if (!_hooked) {
      _hooked = true;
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
            c.game.localState.rider.mode != MotionMode.grounded ||
            c._field == null ||
            c._seed == null) {
          return;
        }
        c.game.setHour(11);
        c.game.firstPersonView = false;
        _next();
      case 1:
        if (t < 2) return;
        _planShots();
        if (_plan.isEmpty) {
          _end();
          return;
        }
        _next();
        c._holeWatch = null;
      case 2 when _dig:
        _stepDig(t);
      case 2 when _HoleWatch.wanted:
        // 4 idas y vueltas bajas frente a la boca, hasta más allá de donde
        // se suelta (`cuevas_v2.md` §13.12).
        const far = 320.0, speed = 45.0;
        final s = t * speed, leg = s % (2 * far);
        if (s > 8 * far) {
          _lines.add('       ${c.sectionBuilds} secciones malladas');
          _end();
          return;
        }
        final a = _plan.first.stand, look = _plan.first.look;
        final up = look.normalized();
        final out = a - look;
        final dir = (out - up * out.dot(up))..normalize();
        final d = leg < far ? far - leg : leg - far;
        _put(look + dir * (d + 8));
      case 2:
        if (_shot >= _plan.length) {
          _end();
          return;
        }
        final s = _plan[_shot];
        _put(s.stand);
        // Sin lluvia ni nubes bajas que tapen la pared.
        c.game.weather?.force(0, c.game.worldTime - 60);
        if (t < 0.05) {
          _eye = s.eye;
          _look = s.look;
          return;
        }
        // Hasta que se dejen de mallar secciones 2 s (a lo sumo 40 s).
        if (c.sectionBuilds != _shotBuilds) {
          _shotBuilds = c.sectionBuilds;
          _shotQuiet = t;
        }
        final far = _shot == 0 ||
            _plan[_shot - 1].stand.distanceTo(s.stand) > 150;
        final minWait = far ? 14.0 : 6.0;
        if (t < 40 && (t < minWait || t - _shotQuiet < 2)) {
          _shotWait = t + 1e-3;
        }
        final wait = _shotWait;
        if (t > wait && t - dt <= wait && _shot == 0 && !_discarded) {
          // La primera captura de la ventana sale vieja: una de descarte.
          _discarded = true;
          _write('estado.txt', 'descarte');
          _shotWait = t + 8;
          return;
        }
        if (t > wait && t - dt <= wait) {
          final shown = c._chunks.values.where(c._chunkReady).length;
          _lines.add('       ${s.name}: ${t.toStringAsFixed(1)} s, '
              '$shown trozos con malla, '
              'cueva honda ${c.game.deepCave.toStringAsFixed(2)}');
          _write('estado.txt', s.name);
        }
        if (t > wait + 1.5) {
          _shot++;
          _at = _clock;
          _shotWait = 0;
          _shotQuiet = 0;
        }
    }
  }

  /// `ALAS_FOTO_PICAR=1`: pica el suelo del inicio en ángulo, un golpe cada
  /// 0,45 s, y saca el hoyo de cerca (`picar.md` §5.2).
  static final _dig = Platform.environment['ALAS_FOTO_PICAR'] == '1';
  static const _blows = 16, _views = 4;
  vm.Vector3? _digAt;
  int _hit = 0, _view = -1;
  bool _said = false;

  void _stepDig(double t) {
    final up = (_digAt ?? c._me).normalized();
    final (e1, e2) = CavernDecor.axes(up);
    final at = _digAt ??= () {
      // Al lado del viajero, para que no caiga adentro.
      final d = (c._me + e1 * 2.2).normalized();
      return d * c._baseAtDir(d);
    }();
    vm.Vector3 eyeAt(double a, double high) =>
        at + (e1 * math.cos(a) + e2 * math.sin(a)) * 0.8 + up * high;
    c.game.weather?.force(0, c.game.worldTime - 60);
    if (_view < 0) {
      _eye = eyeAt(0.6, 1.3);
      _look = at;
      if (_hit < _blows && t > 3 + _hit * 0.45) {
        final a = _hit * 2.4, r = 0.09 * math.sqrt(_hit.toDouble());
        final aim = at + (e1 * math.cos(a) + e2 * math.sin(a)) * r * 1.6;
        final look = (aim - up * 0.2 - _eye!)..normalize();
        for (var s = 0.0; s < 4; s += 0.03) {
          final p = _eye! + look * s;
          if (c._density(p) <= 0) continue;
          c.carveAt(p + look * 0.08);
          break;
        }
        _hit++;
      }
      if (t > 3 + _blows * 0.45 + 2) {
        _view = 0;
        _at = _clock;
      }
      return;
    }
    if (_view >= _views) {
      _lines.add('       $_hit golpes; un golpe se ve en '
          '${c.dugMs.toStringAsFixed(0)} ms, el peor '
          '${c.dugWorstMs.toStringAsFixed(0)} ms');
      _end();
      return;
    }
    _eye = eyeAt(_view * math.pi / 2 + 0.6, _view.isEven ? 1.1 : 0.7);
    _look = at - up * 0.15;
    if (!_said && t > 2) {
      _said = true;
      _write('estado.txt', 'hoyo_${_view + 1}');
    }
    if (t > 5) {
      _view++;
      _said = false;
      _at = _clock;
    }
  }

  void _planShots() {
    final seed = c._seed!, field = c._field!;
    final sea = c.game.config!.radius;
    double ground(vm.Vector3 d) {
      final g = c._baseAtDir(d);
      return g < sea ? sea : g;
    }

    final start = c._me.clone();
    final regions = <(int, int, int)>{};
    for (var r = 0.0; r <= 3000; r += 150) {
      regions.addAll(DigCaves.regionsNear(start, r));
    }
    // La boca: la más cercana de 90 u² o más (si no hay, la más grande).
    vm.Vector3? mouth, biggest;
    var bestArea = 0, mouthArea = 0;
    var mouths = 0;
    ({vm.Vector3 from, vm.Vector3 to, double depth})? ravine;
    var ravines = 0;
    for (final r in regions) {
      final b = DigCaves.bigOf(seed, r, ground, sea, field: field);
      for (final m in b.openings) {
        if (m.distanceTo(start) > 1200) continue;
        final a = _area(field, ground, m);
        if (a > 0) mouths++;
        if (a > bestArea) {
          bestArea = a;
          biggest = m;
        }
        if (a >= 90 &&
            (mouth == null || m.distanceTo(start) < mouth.distanceTo(start))) {
          mouth = m;
          mouthArea = a;
        }
      }
      for (final rv in b.ravines) {
        ravines++;
        if (ravine == null ||
            rv.from.distanceTo(start) < ravine.from.distanceTo(start)) {
          ravine = (from: rv.from, to: rv.to, depth: rv.depth);
        }
      }
    }
    _lines.add('       Semilla $seed, ${regions.length} regiones a 3 km: '
        '$mouths bocas abiertas a 1,2 km, $ravines barrancos');
    if (mouth == null && biggest != null) {
      mouth = biggest;
      mouthArea = bestArea;
    }
    if (Platform.environment['ALAS_FOTO_PARED'] == '1') {
      _planCliff(regions, start, ground, sea, seed);
      return;
    }
    if (mouth != null) {
      _lines.add('       Boca: a ${mouth.distanceTo(start).toStringAsFixed(0)} u '
          'del inicio, $mouthArea u² abiertos');
      // Más baja que la del barranco: como se la ve caminando o volando
      // bajo (y bajo las nubes de lluvia).
      _shots('boca', mouth, mouth - mouth.normalized() * 3, start, lift: 0.22);
      // Y desde arriba (40 u), para ver la forma del hueco.
      final up = mouth.normalized();
      final side = CavernDecor.axes(up).$1;
      _plan.add((
        name: 'boca_arriba',
        eye: mouth + up * 40 + side * 12,
        look: mouth - up * 4,
        stand: _plan.last.stand,
      ));
    }
    final rv = ravine;
    if (rv != null) {
      final mid = ((rv.from + rv.to) * 0.5);
      final d = mid.normalized();
      final at = d * ground(d);
      _lines.add('       Barranco: a ${at.distanceTo(start).toStringAsFixed(0)} u '
          'del inicio, ${rv.depth.toStringAsFixed(0)} u de hondo, '
          '${rv.from.distanceTo(rv.to).toStringAsFixed(0)} u de largo');
      // Mirando de costado al barranco (30° del perpendicular).
      final up = d;
      final along = (rv.to - rv.from)..normalize();
      final side = up.cross(along)..normalize();
      final from = (side * math.cos(0.5) + along * math.sin(0.5))
        ..normalize();
      _shots('barranco', at, at - up * (rv.depth * 0.4), start,
          from: from);
    }
  }

  /// `ALAS_FOTO_PARED=1`: la entrada con más desnivel a 1,2 km del inicio,
  /// vista desde lo bajo (`cuevas_v2.md` §13.11). La elige con el campo sin
  /// franja de altura, para que antes y después sea la misma.
  void _planCliff(Set<(int, int, int)> regions, vm.Vector3 start,
      double Function(vm.Vector3) ground, double sea, int seed) {
    final raw = CaveField(seed, sea);
    vm.Vector3? best, down;
    var most = 0.0;
    for (final r in regions) {
      for (final m
          in DigCaves.bigOf(seed, r, ground, sea, field: raw).openings) {
        if (m.distanceTo(start) > 1200) continue;
        final (e1, e2) = CavernDecor.axes(m.normalized());
        var lo = double.infinity, hi = 0.0;
        vm.Vector3? low;
        for (var i = 0; i < 16; i++) {
          final a = i * math.pi / 8;
          final dir = e1 * math.cos(a) + e2 * math.sin(a);
          final g = ground((m + dir * 10).normalized());
          if (g < lo) {
            lo = g;
            low = dir;
          }
          hi = math.max(hi, g);
        }
        if (hi - lo <= most || _area(raw, ground, m) < 40) continue;
        most = hi - lo;
        best = m;
        down = low;
      }
    }
    _planSteepRavine(regions, start, ground, sea, raw, seed);
    if (best == null) return;
    _lines.add('       Pared: a ${best.distanceTo(start).toStringAsFixed(0)} u, '
        '${most.toStringAsFixed(0)} u de desnivel, '
        '${_area(raw, ground, best)} u² sin franja, '
        '${_area(c._field!, ground, best)} u² ahora');
    _shots('pared', best, best, start,
        from: down, lift: 0.1, dists: const [60, 30]);
  }

  /// El tramo de barranco más empinado a 2 km del inicio, desde lo bajo.
  void _planSteepRavine(Set<(int, int, int)> regions, vm.Vector3 start,
      double Function(vm.Vector3) ground, double sea, CaveField raw, int seed) {
    vm.Vector3? best, down;
    var most = 0.0;
    for (final r in regions) {
      for (final rv
          in DigCaves.bigOf(seed, r, ground, sea, field: raw).ravines) {
        final n = (rv.from.distanceTo(rv.to) / 2).ceil();
        for (var i = 0; i <= n; i++) {
          final d = (rv.from + (rv.to - rv.from) * (i / n)).normalized();
          final p = d * ground(d);
          if (p.distanceTo(start) > 2000) continue;
          final (e1, e2) = CavernDecor.axes(d);
          for (var k = 0; k < 8; k++) {
            final a = k * math.pi / 4;
            final dir = e1 * math.cos(a) + e2 * math.sin(a);
            final drop = p.length - ground((p + dir * 8).normalized());
            if (drop <= most) continue;
            most = drop;
            best = p;
            down = dir;
          }
        }
      }
    }
    if (best == null) return;
    _lines.add('       Barranco en pared: a '
        '${best.distanceTo(start).toStringAsFixed(0)} u, baja '
        '${most.toStringAsFixed(0)} u en 8');
    _shots('raja', best, best, start, from: down, lift: 0.1, dists: const [90, 45]);
  }

  /// Las fotos de [name] desde [distances], mirando a [look]. [from]: de
  /// qué lado (en el plano); si no, del lado del inicio. [lift]: la altura
  /// de la cámara sobre el suelo, por la distancia.
  void _shots(String name, vm.Vector3 at, vm.Vector3 look, vm.Vector3 start,
      {vm.Vector3? from, double lift = 0.45, List<double> dists = distances}) {
    final up = at.normalized();
    var dir = from ?? (start - at);
    dir = (dir - up * dir.dot(up));
    if (dir.length2 < 1e-6) dir = CavernDecor.axes(up).$1;
    dir.normalize();
    for (final dist in dists) {
      final q = (at + dir * dist).normalized();
      final g = c._baseAtDir(q);
      final standG = math.max(g, c.game.config!.radius);
      final stand = q * standG;
      final eye = q * (math.max(standG, at.length) + math.max(6, lift * dist));
      _plan.add((
        name: '${name}_${dist.toStringAsFixed(0)}u',
        eye: eye,
        look: look,
        stand: stand,
      ));
    }
  }

  /// El área abierta (u²) a 1 u bajo el suelo en el disco de 12 u de [m].
  static int _area(
      CaveField field, double Function(vm.Vector3) ground, vm.Vector3 m) {
    final (e1, e2) = CavernDecor.axes(m.normalized());
    var n = 0;
    for (var x = -12.0; x <= 12; x += 1) {
      for (var y = -12.0; y <= 12; y += 1) {
        final q = (m + e1 * x + e2 * y).normalized();
        final gq = ground(q);
        final p = q * (gq - 1);
        if (field.air(p.x, p.y, p.z, gq) > 0) n++;
      }
    }
    return n;
  }

  void _next() {
    _phase++;
    _at = _clock;
  }

  /// Lleva al viajero al suelo natural en [to] (con `surfaceAt` podía
  /// quedar dentro de una cueva: se prendía la cáscara y se cortaba la
  /// superficie, §13.9).
  void _put(vm.Vector3 to) {
    final d = to.normalized();
    final g = math.max(c._baseAtDir(d), c.game.config!.radius);
    final want = d * (g + TravelerBody.feetBelowCenter + 0.05);
    c.game.carry(want - c.game.localState.rider.position);
  }

  void _end() {
    _lines.add(c._holeWatch?.report ?? '');
    _write('foto_bocas.txt', 'Foto de las bocas y barrancos\n${_lines.join('\n')}\n');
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
