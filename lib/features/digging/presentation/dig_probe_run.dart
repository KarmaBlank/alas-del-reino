part of 'dig_controller.dart';

/// `--prueba-aplanar [carpeta]` (`picar.md` §12): con `--prueba`, al
/// cargar busca cerca una ladera de pasto, la nivela 4 × 4 u con tajos de
/// aplanar de verdad, funda una base y ara la huerta encima. Pasa por
/// tres vistas fijas (`antes`, `aplanado`, `huerta`): cuando cada una
/// está lista escribe su nombre en `estado.txt` para que un script de
/// afuera saque la foto; al final, «fin». Escribe `prueba_aplanar.txt`.
class _DigProbeRun {
  _DigProbeRun(this.c);

  final DigController c;

  /// Medio lado del cuadro que se nivela (u).
  static const half = 2.0;

  double _clock = 0, _at = 0;
  int _phase = 0;
  bool _hooked = false;
  late vm.Vector3 _center, _up, _down, _across;
  double _plane = 0, _slope = 0;
  vm.Vector3? _eye, _look;
  final List<String> _lines = [];
  int _good = 0, _bad = 0;

  String get _dir => DigController.probeDir ?? Directory.current.path;

  void tick(double dt) {
    _clock += dt;
    if (!_hooked) {
      // La cámara después de todo lo demás (construcción la suelta cada
      // cuadro).
      _hooked = true;
      final previous = c.game.onBuildFrame;
      c.game.onBuildFrame = (dt) {
        previous?.call(dt);
        _camera();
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
        if (!_findSlope()) {
          _lines.add('falla  No encontré una ladera de pasto de 8–20° cerca');
          _end();
          return;
        }
        _put(_center + _across * (half + 1.6));
        final hoe = c.levelTool;
        if (hoe != null) _hold(hoe);
        _view();
        _next();
      case 1:
        if (t > 5) {
          _write('estado.txt', 'antes');
          _next();
        }
      case 2:
        if (t > 2) {
          _flatten();
          // Parado en lo aplanado, de cara a la loma, con la azada.
          _put(_sq(half - 0.6, half - 0.6));
          _next();
        }
      case 3:
        // Que los trozos se re-mallen.
        if (t > 6) {
          _write('estado.txt', 'aplanado');
          _next();
        }
      case 4:
        if (t > 2) {
          _farm();
          _next();
        }
      case 5:
        if (t > 5) {
          _write('estado.txt', 'huerta');
          _next();
        }
      case 6:
        if (t > 2) {
          _hold(DigItems.pico);
          _mine();
          _next();
        }
      case 7:
        if (t > 1) {
          // Al borde de la zanja, del lado bajo, con el pico.
          _put(_at2(_mineAlong + 0.75, 1.3) * 1.0);
          _viewTrench();
          _next();
        }
      case 8:
        // Que los trozos se re-mallen.
        if (t > 6) {
          _write('estado.txt', 'zanja');
          _next();
        }
      case 9:
        if (t > 2) {
          _viewTunnel();
          _next();
        }
      case 10:
        if (t > 4) {
          _write('estado.txt', 'tunel');
          _next();
        }
      case 11:
        if (t > 2) {
          // La cámara de siempre: el viajero parado en el fondo de la
          // zanja (`picar.md` §6).
          _eye = _look = null;
          c.game.followOverride(null, null, 0);
          _put(_trenchAt(0.6) * 1.0);
          _next();
        }
      case 12:
        if (t < 3) return;
        if (t < 5) {
          _still.add((c._me.clone(), c.game.cameraPosition.clone()));
          return;
        }
        _checkStill();
        _write('estado.txt', 'hoyo_quieto');
        _next();
      case 13:
        if (t > 2) _end();
    }
  }

  void _next() {
    _phase++;
    _at = _clock;
  }

  void _camera() {
    final eye = _eye, look = _look;
    if (eye == null || look == null) return;
    // En 3.ª persona: se ve al viajero con la herramienta (en 1.ª la
    // mano tapa la foto).
    if (c.game.firstPersonAmount > 0.5 && _clock - _zoomedAt > 0.6) {
      _zoomedAt = _clock;
      c.game.zoom(1);
    }
    c.game.followOverride(eye, (look - eye)..normalize(), 1);
  }

  double _zoomedAt = -1;

  /// Pone [id] en la mano (lo trae a la barra; si no hay, lo da).
  void _hold(String id) {
    final inv = c.camp.inventory;
    if (inv.count(id) == 0) inv.add(id, 1);
    final slot = inv.bringToBar(id, swapWith: () => 7);
    if (slot != null) c.camp.select(slot);
  }

  /// De tres cuartos, del lado bajo: se ve la caída y lo nivelado.
  void _view() {
    _eye = _center + _across * -4.0 + _down * 3.2 + _up * 2.6;
    _look = _center + _up * 0.1;
  }

  /// Lleva al viajero a [to] (sobre el suelo).
  void _put(vm.Vector3 to) {
    final d = to.normalized();
    final want = d * (c.surfaceAt(d) + TravelerBody.feetBelowCenter + 0.02);
    c.game.carry(want - c.game.localState.rider.position);
  }

  /// Ejes del suelo en [up]: dos tangentes.
  (vm.Vector3, vm.Vector3) _axes(vm.Vector3 up) {
    final ref = up.y.abs() < 0.9 ? vm.Vector3(0, 1, 0) : vm.Vector3(1, 0, 0);
    final e1 = up.cross(ref)..normalize();
    final e2 = up.cross(e1)..normalize();
    return (e1, e2);
  }

  /// La dirección a (x, z) u de [up] sobre los ejes (e1, e2).
  vm.Vector3 _dirAt(
          vm.Vector3 up, vm.Vector3 e1, vm.Vector3 e2, double x, double z) =>
      (up * c._radius + e1 * x + e2 * z).normalized();

  static const _grassy = {
    Biome.meadow,
    Biome.hills,
    Biome.forest,
    Biome.dryGrass,
    Biome.tundra,
  };

  /// Una ladera de pasto de 8–20°, pareja y seca, en anillos de 10 u
  /// alrededor del viajero (hasta 400 u).
  bool _findSlope() {
    final up0 = c._me.normalized();
    final (a1, a2) = _axes(up0);
    for (var ring = 1; ring <= 40; ring++) {
      final r = ring * 10.0;
      final n = 8 + ring * 2;
      for (var k = 0; k < n; k++) {
        final ang = k * 2 * math.pi / n;
        final up = _dirAt(up0, a1, a2, r * math.cos(ang), r * math.sin(ang));
        if (_trySite(up)) return true;
      }
    }
    return false;
  }

  bool _trySite(vm.Vector3 up) {
    final (e1, e2) = _axes(up);
    double h(double x, double z) {
      final d = _dirAt(up, e1, e2, x, z);
      final f = VoxelGrid.faceUv(d);
      final g = c._b.at(f.face, f.u, f.v);
      if (g.wet ||
          !_grassy.contains(g.biome) ||
          DigRules.layer(g.biome, g.color, 0) != DigMaterial.sod) {
        return double.nan;
      }
      return g.radius;
    }

    const s = half + 1;
    final hs = [
      for (final z in [-s, 0.0, s])
        for (final x in [-s, 0.0, s]) h(x, z),
    ];
    if (hs.any((v) => v.isNaN)) return false;
    final gx = (hs[2] + hs[5] + hs[8] - hs[0] - hs[3] - hs[6]) / (6 * s);
    final gz = (hs[6] + hs[7] + hs[8] - hs[0] - hs[1] - hs[2]) / (6 * s);
    final slope = math.atan(math.sqrt(gx * gx + gz * gz));
    if (slope < 8 * math.pi / 180 || slope > 20 * math.pi / 180) return false;
    // Pareja: cada punto a ≤ 0,25 u del plano.
    for (var j = 0; j < 3; j++) {
      for (var i = 0; i < 3; i++) {
        final plane = hs[4] + gx * (i - 1) * s + gz * (j - 1) * s;
        if ((hs[j * 3 + i] - plane).abs() > 0.25) return false;
      }
    }
    _up = up;
    _center = up * hs[4];
    final g = math.sqrt(gx * gx + gz * gz);
    _down = (e1 * (-gx / g) + e2 * (-gz / g))..normalize();
    _across = up.cross(_down)..normalize();
    _slope = slope;
    return true;
  }

  /// La dirección a (x, z) u del centro en los ejes de la grilla de la
  /// base que se funda ahí (`BaseFrame`: x = arriba × (0,1,0)): el cuadro
  /// que se aplana coincide con las celdas de la huerta.
  vm.Vector3 _sq(double x, double z) {
    final (e1, e2) = _axes(_up);
    return (_center + e1 * x + e2 * z).normalized();
  }

  /// La dirección a (a lo largo de la caída, de costado) u del centro.
  vm.Vector3 _at2(double along, double side) =>
      (_center + _down * along + _across * side).normalized();

  /// Nivela el cuadro al nivel del centro como un jugador: tajos en una
  /// rejilla de 0,7 u sobre la superficie, primero lo alto (corta) y
  /// después lo bajo (rellena), pasadas hasta que queda plano.
  void _flatten() {
    final inv = c.camp.inventory;
    int count(String id) => inv.count(id);
    final before = {
      for (final id in [DigItems.tierra, Items.piedra, Items.pedernal])
        id: count(id),
    };
    _plane = c.surfaceAt(_center.normalized());
    var taps = 0, cutOnly = 0;
    var cut = 0.0, fill = 0.0, dev = 0.0;
    // Lo alto primero (corta y junta tierra), después lo bajo (rellena).
    double heightAt((double, double) q) => c.surfaceAt(_sq(q.$1, q.$2));
    final spots = <(double, double)>[
      for (var i = -3; i <= 3; i++)
        for (var j = -3; j <= 3; j++) (i * 0.7, j * 0.7),
    ]..sort((a, b) => heightAt(b).compareTo(heightAt(a)));
    for (var pass = 0; pass < 4; pass++) {
      for (final (x, z) in spots) {
        final d = _sq(x, z);
        final s = c.surfaceAt(d);
        if ((s - _plane).abs() < 0.02) continue;
        final r = c.flattenAt(d * s, _plane);
        if (r == null) continue;
        taps++;
        cut += r.cut;
        fill += r.fill;
        if (r.cutOnly) cutOnly++;
      }
      dev = _deviation();
      if (dev < 0.03) break;
    }
    final after = {for (final id in before.keys) id: count(id)};
    String delta(String id, String name) {
      final n = after[id]! - before[id]!;
      return '${n >= 0 ? '+' : ''}$n $name';
    }

    _check(_slope >= 8 * math.pi / 180,
        'Ladera de pasto: caída ${(_slope * 180 / math.pi).toStringAsFixed(1)}°');
    _lines.add('       $taps tajos de aplanar ($cutOnly solo cortaron), '
        'corta ${cut.toStringAsFixed(2)} u³, rellena ${fill.toStringAsFixed(2)} u³; '
        'mochila: ${delta(DigItems.tierra, 'tierra')}, '
        '${delta(Items.piedra, 'piedra')}, ${delta(Items.pedernal, 'pedernal')}');
    _check(dev <= 0.05,
        'Desnivel en ${2 * half} × ${2 * half} u: ${dev.toStringAsFixed(3)} u (≤ 0,05)');
    var soil = 0;
    final seen = <String>{};
    for (final a in [-1.5, 0.0, 1.5]) {
      for (final b in [-1.5, 0.0, 1.5]) {
        final m = c.topAt(_sq(a, b));
        if (m == DigMaterial.soil) soil++;
        seen.add(m.name);
      }
    }
    _check(soil == 9, 'Capa de arriba: tierra en $soil de 9 (${seen.join(', ')})');
  }

  /// La mayor diferencia con el nivel en el cuadro (rejilla de 0,25 u).
  double _deviation() {
    var dev = 0.0;
    for (var i = -8; i <= 8; i++) {
      for (var j = -8; j <= 8; j++) {
        final d = _sq(i * half / 8, j * half / 8);
        dev = math.max(dev, (c.surfaceAt(d) - _plane).abs());
      }
    }
    return dev;
  }

  void _farm() {
    final found = c.probeFoundBase?.call(_center);
    if (found == null) {
      _check(false, 'Base: no se pudo fundar en lo aplanado');
      return;
    }
    final r = c.probeTill?.call(_center, half);
    if (r == null) {
      _check(false, 'Huerta: sin granja');
      return;
    }
    _check(r.total > 0 && r.ok == r.total,
        'Huerta: ${r.ok} de ${r.total} celdas aradas en lo aplanado'
        '${r.why == null ? '' : ' (${r.why})'}');
  }

  // ── Minería (§3.1) ──────────────────────────────────────────────

  /// Dónde se mina: 2,2 u más arriba del cuadro aplanado.
  static const _mineAlong = -(half + 2.2);

  /// El fondo de la zanja (o lo que haya) a [side] u del medio.
  vm.Vector3 _trenchAt(double side) {
    final d = _at2(_mineAlong, side);
    return d * c.surfaceAt(d);
  }

  final List<(vm.Vector3, vm.Vector3)> _still = [];

  /// Pica la columna [d] hacia abajo hasta [depth] u bajo el suelo
  /// natural (o hasta la roca dura) como un jugador: golpe donde mira,
  /// 0,08 u adentro. Lo que salió (con la hondura) y si llegó a la roca
  /// dura y a qué hondura.
  ({List<(DigMaterial, double)> got, double? hard}) _digDown(
      vm.Vector3 d, double depth) {
    final got = <(DigMaterial, double)>[];
    final base = c._baseAtDir(d);
    for (var guard = 0; guard < 400; guard++) {
      final s = c.surfaceAt(d);
      if (base - s >= depth) break;
      final center = d * (s - 0.08);
      if (DigOps.carveAt(center, base) == null) {
        c.digAt(center, at: d * s); // el «tock» y el aviso
        return (got: got, hard: base - s);
      }
      final m = c.digAt(center, at: d * s);
      if (m != null) got.add((m, base - s));
    }
    return (got: got, hard: null);
  }

  void _mine() {
    final inv = c.camp.inventory;
    final flint0 = inv.count(Items.pedernal);
    // Primero el pozo en el medio, hasta la roca dura: se ven todas las
    // capas desde el pasto.
    final pit = _digDown(_at2(_mineAlong, 0), 99);
    // Zanja: 7 columnas de 0,25 u de costado, 1 u de hondo.
    var hits = 0;
    for (var k = -3; k <= 3; k++) {
      if (k == 0) continue;
      hits += _digDown(_at2(_mineAlong, k * 0.25), 1.0).got.length;
    }
    final trenchFloor = c._baseAtDir(_at2(_mineAlong, 0.6)) -
        c.surfaceAt(_at2(_mineAlong, 0.6));
    _check(trenchFloor > 0.8,
        'Zanja: $hits golpes que cavaron, fondo a ${trenchFloor.toStringAsFixed(2)} u');
    final runs = <String>[];
    DigMaterial? last;
    var n = 0;
    double from = 0, to = 0;
    void flush() {
      final l = last;
      if (l == null) return;
      runs.add('${DigRules.yieldOf(l) ?? l.name} ×$n '
          '(${from.toStringAsFixed(2)}–${to.toStringAsFixed(2)} u)');
    }

    for (final (m, depth) in pit.got) {
      final mm = m == DigMaterial.sod ? DigMaterial.soil : m;
      if (mm != last) {
        flush();
        last = mm;
        n = 0;
        from = depth;
      }
      n++;
      to = depth;
    }
    flush();
    final first = pit.got.isEmpty ? null : pit.got.first.$1;
    final layersOk = (first == DigMaterial.sod || first == DigMaterial.soil) &&
        pit.got.isNotEmpty &&
        pit.got.last.$1 == DigMaterial.stone;
    _check(layersOk, 'Pozo, capa por capa: ${runs.join(', ')}');
    final hard = pit.hard;
    _check(hard != null && (hard - DigController.maxDepth).abs() < 0.1,
        'Roca dura a ${hard?.toStringAsFixed(2) ?? '—'} u bajo el suelo natural (${DigController.maxDepth.toStringAsFixed(1)})');
    _lines.add('       pedernal: +${inv.count(Items.pedernal) - flint0}');
    _tunnel();
  }

  /// Túnel desde la pared alta de la zanja hacia adentro de la loma, a
  /// 0,7 u bajo el suelo natural, como un jugador: rayo desde el ojo,
  /// golpe, avanzar.
  vm.Vector3? _tunnelStart, _tunnelEnd;

  void _tunnel() {
    final d0 = _at2(_mineAlong, 0.5);
    var eye = d0 * (c._baseAtDir(d0) - 0.7);
    final look = -_down;
    final start = eye.clone();
    vm.Vector3? end;
    var swings = 0;
    while (swings < 60) {
      final hit = c.raycast(eye, look, 1.2);
      if (hit == null) {
        eye = eye + look * 0.3;
        // Re-ajustar la altura: 0,7 u bajo el suelo natural.
        final d = eye.normalized();
        eye = d * (c._baseAtDir(d) - 0.7);
        if (eye.distanceTo(start) > 2.6) break;
        continue;
      }
      swings++;
      c.digAt(hit.point + look * 0.08, at: hit.point);
      end = hit.point;
      if (hit.point.distanceTo(start) > 2.6) break;
      eye = hit.point - look * 0.45;
    }
    _tunnelStart = start;
    _tunnelEnd = end;
    final len = end == null ? 0.0 : end.distanceTo(start);
    final mid = start + look * (len * 0.5);
    final air = c._density(mid) < 0;
    final roof = c._density(mid + mid.normalized() * 0.55) > 0;
    _check(len > 1.8 && air && roof,
        'Túnel: ${len.toStringAsFixed(2)} u en $swings golpes, '
        '${air ? 'aire en el eje' : 'SIN aire en el eje'}, '
        '${roof ? 'techo sólido' : 'SIN techo'}');
  }

  void _viewTrench() {
    final m = _at2(_mineAlong, 0) * c._baseAtDir(_at2(_mineAlong, 0));
    _eye = m + _down * 2.2 + _across * 1.4 + _up * 2.0;
    _look = m - _up * 0.6;
  }

  void _viewTunnel() {
    final s = _tunnelStart, e = _tunnelEnd;
    if (s == null) return;
    final up = s.normalized();
    _eye = s + _down * 1.1 + _across * 0.35 + up * 0.55;
    _look = e == null ? s : s + (e - s) * 0.3;
  }

  void _checkStill() {
    var body = 0.0, cam = 0.0;
    for (var i = 1; i < _still.length; i++) {
      body = math.max(body, _still[i].$1.distanceTo(_still[i - 1].$1));
      cam = math.max(cam, _still[i].$2.distanceTo(_still[i - 1].$2));
    }
    final ok = _still.length > 10 && body <= 0.001 && cam <= 0.001;
    _check(ok,
        'Quieto en el fondo de la zanja (${_still.length} cuadros): viajero '
        '${(body * 1000).toStringAsFixed(2)} mm, cámara '
        '${(cam * 1000).toStringAsFixed(2)} mm por cuadro (≤ 1)');
  }

  void _check(bool ok, String text) {
    ok ? _good++ : _bad++;
    _lines.add('${ok ? 'bien ' : 'falla'}  $text');
  }

  void _end() {
    final head = 'Prueba de aplanar: $_good bien, $_bad fallas';
    _write('prueba_aplanar.txt', '$head\n${_lines.join('\n')}\n');
    c.camp.say(head);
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
