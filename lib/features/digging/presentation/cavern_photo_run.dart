part of 'dig_controller.dart';

/// `--foto-cueva <carpeta>` (`picar.md` §15.3): con `--prueba`, busca la
/// caverna con poza más cercana (si no hay, viaja de a 150 u), se para en
/// su piso y mira la cascada (`caverna`); después, en la superficie, cava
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

  String get _dir => DigController.cavePhotoDir ?? Directory.current.path;

  void tick(double dt) {
    _clock += dt;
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
        // Que se mallen los trozos de la cueva y salgan las flores.
        if (t > 8) {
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
        if (t < 3) return;
        if (!_shaft()) {
          _lines.add('falla  Ningún pozo de 4 u cerca dio con mena');
          _end();
          return;
        }
        _next();
      case 5:
        if (t > 6) {
          _write('estado.txt', 'picar_abajo');
          _next();
        }
      case 6:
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
      final decor = CavernDecor.of(op);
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

  /// El viajero al piso de la sala, a un costado de la poza; la cámara
  /// del otro lado de la cascada, lo más atrás que deje el aire de verdad
  /// (la piedra a más de [_clearance] u), mirando la caída entera.
  void _enter(CavernDecor d) {
    final hall = d.hall;
    final big = hall.radius;
    final up = hall.center.normalized();
    final top = d.fall.first, foot = d.fall.last;
    final toFall = (foot - hall.center)..sub(up * (foot - hall.center).dot(up));
    toFall.normalize();
    final side = up.cross(toFall)..normalize();
    vm.Vector3? eye;
    var back = 0.0;
    for (var s = 0.85; s >= 0.2; s -= 0.05) {
      final e = hall.center - toFall * (big * s) - up * (big * 0.05);
      if (_clear(e)) {
        eye = e;
        back = s;
        break;
      }
    }
    eye ??= hall.center - toFall * (big * 0.3);
    _eye = eye;
    // Un poco bajo la mitad de la caída: entran la poza y la grieta.
    _look = foot + (top - foot) * 0.32;
    _lines.add(
      '${back > 0 ? 'bien ' : 'ojo  '}  Cámara a ${(back * big).toStringAsFixed(1)} u '
      'del eje (piedra a más de $_clearance u), cascada de '
      '${top.distanceTo(foot).toStringAsFixed(1)} u, poza de radio '
      '${d.pool!.radius.toStringAsFixed(1)} u',
    );
    // El viajero, en el piso fuera de la poza, a un costado (da la escala).
    final a = 1.2;
    final out = (toFall * -math.cos(a) + side * math.sin(a))..normalize();
    final stand = (hall.center + out * (big * 0.74)).normalized();
    final floor = _floorBelow(stand, hall.center.length);
    final want = stand * (floor + TravelerBody.feetBelowCenter + 0.02);
    c.game.carry(want - c.game.localState.rider.position);
  }

  static const _clearance = 0.9;

  /// Si [p] es aire y también a [_clearance] u en las 6 direcciones.
  bool _clear(vm.Vector3 p) {
    if (!_air(p)) return false;
    final up = p.normalized();
    final (e1, e2) = CavernDecor.axes(up);
    for (final o in [up, -up, e1, -e1, e2, -e2]) {
      if (!_air(p + o * _clearance)) return false;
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
        var hits = 0;
        for (final (x, z) in offsets) {
          final d = (at * c._radius + e1 * x + e2 * z).normalized();
          hits += _digTo(d, depth);
        }
        final base = c._baseAtDir(at);
        final floor = c.surfaceAt(at);
        _lines.add(
          'bien   Pozo a ${(ring * 3.0).toStringAsFixed(0)} u: '
          '$hits golpes, fondo a ${(base - floor).toStringAsFixed(2)} u, '
          'mena ${ore.name} a ${depth.toStringAsFixed(2)} u',
        );
        // Parado en el fondo, la cámara arriba al borde mirando adentro.
        final want = at * (floor + TravelerBody.feetBelowCenter + 0.02);
        c.game.carry(want - c.game.localState.rider.position);
        _eye = at * (base + 1.6) + e1 * 1.5 + e2 * 0.4;
        _look = at * (floor + 0.15);
        return true;
      }
    }
    return false;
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

  /// Cava la columna [d] hasta [depth] u o hasta asomar una mena: de a
  /// 0,15 u, saltando lo que ya abrió la columna de al lado.
  int _digTo(vm.Vector3 d, double depth) {
    final base = c._baseAtDir(d);
    var n = 0;
    for (var dep = 0.1; dep <= depth - 0.1; dep += 0.15) {
      final center = d * (base - dep);
      final m = c._materialAtPoint(center);
      if (m == DigMaterial.copper ||
          m == DigMaterial.iron ||
          m == DigMaterial.crystal) {
        break;
      }
      if (m == DigMaterial.air) continue;
      if (c.digAt(center,
              power: 20, at: center + d * 0.1, toInventory: false) != null) {
        n++;
      }
    }
    return n;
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
