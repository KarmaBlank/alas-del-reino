part of 'building_controller.dart';

/// Lo que lleva `--prueba-casas` de una casa a la otra.
class _TownNotes {
  int plan = -1, shot = 0, rounds = 0;
  double fps = 0, worst = 0;
  int n = 0;
  vm.Vector3? home;
  final List<String> lines = [];
}

/// `--prueba-casas <carpeta>` (`aldeas_y_liga.md` §17.6): arma cada casa de
/// [TownHouses] en el terreno de verdad, con las reglas y los materiales
/// del jugador, y la mira de 3/4 por los dos lados. Cada vista se anuncia
/// en `estado.txt`; lo que se construyó y los FPS van a `casas.txt`.
extension _TownProbe on _ObraProbeRun {
  void _townTick() {
    final t = _clock - _at;
    switch (_phase) {
      case 0:
        if (_clock < 20 ||
            c.game.localState.mounted ||
            c.game.localState.rider.mode != MotionMode.grounded) {
          return;
        }
        _town.home = c._pos.clone();
        c.game.zoom(0);
        _townNext();
      case 1:
        // El suelo de alrededor ya cargó: a proyectar.
        if (t < 2) return;
        _townPlace();
      case 2:
        // Por tandas: la mochila no lleva todo lo de una posada.
        if (t < 0.2) return;
        _townBuild();
      case 3:
        if (t > 1.5 && t <= 3.5) {
          _town.fps += c.game.fps.value;
          _town.n++;
          _town.worst = math.max(_town.worst, c.game.worstFrameMs.value);
        }
        final name = '${TownHouses.all[_town.plan].id}_${_town.shot}';
        if (!_shot && t > 3.5) {
          _shot = true;
          _townSay('  $name: ${(_town.fps / math.max(1, _town.n)).toStringAsFixed(0)}'
              ' FPS, peor cuadro ${_town.worst.toStringAsFixed(1)} ms');
          _write('estado.txt', name);
        } else if (t > 5) {
          _town.shot < 1 ? _townLook(1) : _townNext();
        }
    }
  }

  void _townNext() {
    _town.plan++;
    if (_town.plan >= TownHouses.all.length) {
      _eye = _look = null;
      c.game.followOverride(null, null, 0);
      _write('estado.txt', 'fin');
      _phase = 9;
      return;
    }
    _emptyHand();
    _put(_townSpot(0));
    _phase = 1;
    _at = _clock;
  }

  /// Un lugar en el suelo para la casa actual: cada una en su rumbo, a
  /// 26 u del inicio, y [k] prueba los de alrededor.
  vm.Vector3 _townSpot(int k) {
    final home = _town.home!;
    final f = BaseFrame(home, home.normalized());
    final a = _town.plan * 2 * math.pi / TownHouses.all.length;
    final x = math.cos(a) * 26, z = math.sin(a) * 26;
    final b = k * math.pi / 4;
    final r = k == 0 ? 0.0 : (k <= 8 ? 9.0 : 18.0);
    final d =
        f.toWorld(x + math.cos(b) * r, z + math.sin(b) * r, 0).normalized();
    return d * c.game.flightWorld.floorRadius(d);
  }

  void _townPlace() {
    final bp = TownHouses.all[_town.plan];
    _before
      ..clear()
      ..addAll([for (final p in c._state.pieces.values) p.id]);
    String? why;
    for (var k = 0; k <= 16; k++) {
      why = c._hammer
          .buildPlanAhead(bp, search: true, from: _townSpot(k), build: false);
      if (why == null) break;
    }
    if (why != null) {
      _townSay('FALLA ${bp.name}: $why');
      _townNext();
      return;
    }
    _town.rounds = 0;
    _phase = 2;
    _at = _clock;
  }

  void _townBuild() {
    final bp = TownHouses.all[_town.plan];
    final sc = c._state.scaffolds[c._hammer.testScaffold];
    if (sc != null && sc.pending.isNotEmpty && _town.rounds < 30) {
      _town.rounds++;
      _townStock(sc);
      c._hammer.buildAll(only: sc);
      _at = _clock;
      return;
    }
    final base = c._hammer.testBase;
    final made = [
      for (final p in c._state.pieces.values)
        if (!_before.contains(p.id) && p.base == base) p,
    ];
    final sup = base == null ? null : c._state.supportOf(base);
    final loose = made.where((p) => !(sup?.supported(p.id) ?? true)).length;
    final left = sc?.pending.values.map((p) => p.type).toList() ?? const [];
    _townSay('${loose == 0 && left.isEmpty ? 'BIEN' : 'FALLA'} ${bp.name}: '
        '${made.length} piezas (${bp.pieces.length} del plano), $loose sin '
        'apoyo, ${left.length} sin construir ${left.take(8).join(', ')}');
    if (made.isEmpty) {
      _townNext();
      return;
    }
    _kitMade = [for (final p in made) p.id];
    _townLook(0);
  }

  /// Materiales para lo que falta de [sc]: vacía la mochila y pone, de
  /// cada cosa, lo que entre.
  void _townStock(Scaffold sc) {
    final inv = c.inventory;
    for (var i = 0; i < inv.slots.length; i++) {
      inv.slots[i] = null;
    }
    final need = <String, int>{};
    final order = sc.pending.values.toList()
      ..sort((a, b) => a.h.compareTo(b.h));
    for (final p in order.take(40)) {
      for (final e in Pieces.of(p.type)!.cost.entries) {
        need[e.key] = (need[e.key] ?? 0) + e.value;
      }
    }
    need.forEach(inv.add);
  }

  /// De 3/4 desde el frente (−z del plano), a un lado y al otro.
  void _townLook(int shot) {
    final made = [
      for (final id in _kitMade)
        ?c._state.pieces[id],
    ];
    final f = c._state.bases[made.first.base]!.frame;
    var x0 = double.infinity, z0 = double.infinity, lo = double.infinity;
    var x1 = -double.infinity, z1 = -double.infinity, hi = -double.infinity;
    for (final p in made) {
      x0 = math.min(x0, p.x);
      x1 = math.max(x1, p.x);
      z0 = math.min(z0, p.z);
      z1 = math.max(z1, p.z);
      if (p.def.isPath || p.type == Pieces.cimientoPiedra) continue;
      lo = math.min(lo, p.h);
      hi = math.max(hi, p.h + p.def.height);
    }
    final cx = (x0 + x1) / 2, cz = (z0 + z1) / 2, tall = hi - lo;
    // Hacia dónde mira el frente: el de una puerta, según hacia dónde abre
    // (el yaw π del plano da al −z).
    final door =
        made.where((p) => p.def.use == PieceUse.door).firstOrNull;
    final yaw = door?.yaw ?? math.pi;
    final front = math.atan2(math.cos(yaw), -math.sin(yaw));
    final span = math.max(math.sqrt((x1 - x0) * (x1 - x0) +
        (z1 - z0) * (z1 - z0)), tall);
    _v3Aim(f, cx, cz, lo + tall * 0.42, span * 0.62 + 1.4, tall * 0.7,
        front + (shot == 0 ? 0.62 : -0.62),
        turns: const [0, 0.2, -0.2, 0.4, -0.4]);
    _town
      ..shot = shot
      ..fps = 0
      ..worst = 0
      ..n = 0;
    _shot = false;
    _phase = 3;
    _at = _clock;
  }

  void _townSay(String line) {
    _town.lines.add(line);
    _write('casas.txt', '${_town.lines.join('\n')}\n');
  }
}
