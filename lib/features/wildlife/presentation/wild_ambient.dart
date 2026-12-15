import 'dart:math' as math;

import 'package:vector_math/vector_math.dart' as vm;

import '../../fishing/domain/fish_catalog.dart';
import '../domain/ambient_rig.dart';
import '../domain/ambient_spawner.dart';
import '../domain/animal_rig.dart';
import '../domain/game_animals.dart';
import '../domain/insects.dart';
import '../domain/pond_life.dart';
import '../domain/sparrow_flock.dart';
import '../domain/surface_cells.dart';
import 'wild_view.dart';

/// Lo que la fauna de ambiente pregunta del mundo y del jugador en cada
/// cuadro (lo arma `WildController`).
class AmbientFrame {
  vm.Vector3 player = vm.Vector3.zero();
  double playerSpeed = 0;
  vm.Vector3? bird;
  double birdSpeed = 0;
  bool mounted = false;
  double night = 0;
}

class _Ducks {
  _Ducks(this.ducks);
  final List<Duck> ducks;
  bool leaving = false;

  /// Tiempo sin pasar (lejos van a medio ritmo, §13.6).
  double pending = 0;
}

/// La fauna de ambiente (`pesca_y_cocina.md` §13.2): gorriones, patos,
/// peces que saltan, mariposas y luciérnagas. No se caza ni se guarda;
/// sale por semilla y celda y vive solo cerca del jugador.
class WildAmbient {
  WildAmbient({
    required this.seed,
    required this.grid,
    required this.ground,
    required this.seaRadius,
    required this.habitatAt,
  })  : jumps = FishJumps(seed ^ 0x1e),
        shadows = FishShadows(seed ^ 0x5ad),
        _rand = math.Random(seed ^ 0x7a1),
        insects = Insects(seed ^ 0x1f5) {
    live = this;
  }

  /// La de la partida que se ve (para `--foto-doma`).
  static WildAmbient? live;

  /// Los «plop» mandados al audio (hora, tamaño, ganancia), para las
  /// pruebas (`audio.md` §10.9.5). Guarda los últimos 64.
  final List<(DateTime, double, double)> plops = [];

  /// Dónde están los patos vivos (para `--foto-doma`).
  List<vm.Vector3> get duckSpots => [
        for (final g in _ducks.values)
          for (final d in g.ducks) d.position,
      ];

  /// Solo para `--foto-doma`: la celda con patos más cerca de [from], a
  /// < [reach] u (la misma regla que los hace nacer), o null.
  vm.Vector3? duckWaterNear(vm.Vector3 from, double reach) {
    vm.Vector3? best;
    var bd = double.infinity;
    for (final c in grid.cellsNear(from, reach)) {
      final probe = grid.direction(c, 0.5, 0.5);
      if (!ground.isWater(probe)) continue;
      final s = AmbientSpawner.ducksIn(seed, c, calm: _calm(probe));
      if (s == null) continue;
      final dir = grid.direction(c, s.fu, s.fv);
      if (!ground.isWater(dir) ||
          ground.surfaceRadius(dir) - ground.floorRadius(dir) < 0.3) {
        continue;
      }
      final p = dir * ground.surfaceRadius(dir);
      final d = p.distanceTo(from);
      if (d < bd) {
        bd = d;
        best = p;
      }
    }
    return best;
  }

  final int seed;
  final SurfaceGrid grid;
  final WaterGround ground;
  final double seaRadius;

  /// Hábitat del suelo en una dirección unitaria (null: agua o picos).
  final AnimalHabitat? Function(vm.Vector3 dir) habitatAt;

  final FishJumps jumps;
  final Insects insects;

  /// Los peces a la vista bajo el agua (§13.2.1).
  final FishShadows shadows;

  /// Los peces vivos de la población cerca (§4.2.15) y el corcho en el
  /// agua (null sin lance). Los pone `WildController`.
  List<ShadowSpec> fishSpecs = const [];
  vm.Vector3? fishFocus;

  /// Un pez sube a picar en este punto de la superficie (lo pone
  /// `WildController`: un anillo de verdad en el agua).
  void Function(vm.Vector3 at)? onRise;

  final math.Random _rand;
  double _huntT = 0;

  /// Para medir en `--foto-nado`: patos cazando ahora, peces comidos,
  /// saltos y anillos desde el arranque.
  int eatenCount = 0, jumpCount = 0, riseCount = 0;
  int get huntingDucks => _ducks.values
      .fold(0, (n, g) => n + g.ducks.where((d) => d.prey != null).length);

  static const flockRange = 30.0, duckRange = 30.0, jumpMin = 6.0,
      jumpMax = 25.0;
  static const maxFlocks = 3, maxDucks = 12;

  /// Más allá, las aves no dibujan pico ni patas (con fundido de 1 u).
  static const detailRange = 18.0;

  final Map<int, SparrowFlock> _flocks = {};
  final Map<int, double> _flockPending = {};

  /// Más allá, bandadas posadas y patos van a medio ritmo (§13.6).
  static const halfRateRange = 15.0;
  int _frameNo = 0;
  final Set<int> _flockWanted = {};
  final Map<int, _Ducks> _ducks = {};
  vm.Vector3? _cellsAt;
  double _cellsT = 0, _clock = 0;

  final List<PartPose> _poses = List.generate(9, (_) => PartPose());
  final vm.Vector3 _r = vm.Vector3.zero(),
      _u = vm.Vector3.zero(),
      _f = vm.Vector3.zero(),
      _tmp = vm.Vector3.zero(),
      _tmp2 = vm.Vector3.zero();

  static const _sparrowColors = [0x8a6a4a, 0xd8c8b0, 0x3a3028, 0x6b5440];
  static const _drakeColors = [0x8f8a80, 0x7a4a36, 0x2f6b4a, 0xd8a43a];
  static const _henColors = [0x8a6a4e, 0xa88a6a, 0x7a5c42, 0xc08a3a];

  /// Cuántos hay vivos (para medir).
  int get birdCount =>
      _flocks.values.fold(0, (n, f) => n + f.birds.length) +
      _ducks.values.fold(0, (n, d) => n + d.ducks.length);

  // ── Simulación ─────────────────────────────────────────────────────

  void update(double dt, AmbientFrame fr) {
    _clock += dt;
    _cellsT -= dt;
    if (_cellsAt == null ||
        _cellsAt!.distanceTo(fr.player) > 4 ||
        _cellsT <= 0) {
      _cellsAt = fr.player.clone();
      _cellsT = 2;
      _refresh(fr.player);
    }

    _frameNo++;
    const far2 = halfRateRange * halfRateRange;
    List<int>? gone;
    _flocks.forEach((id, f) {
      final visible = _flockWanted.contains(id);
      var stepDt = (_flockPending[id] ?? 0) + dt;
      if (f.state == FlockState.feeding &&
          f.spot.distanceToSquared(fr.player) > far2 &&
          (fr.bird == null || f.spot.distanceToSquared(fr.bird!) > far2) &&
          ((_frameNo + id) & 1) == 1) {
        _flockPending[id] = stepDt;
        return;
      }
      _flockPending[id] = 0;
      f.step(stepDt, fr.player, fr.playerSpeed, fr.bird, fr.night, ground,
          visible: visible);
      if (!visible && f.fade <= 0) (gone ??= []).add(id);
    });
    for (final id in gone ?? const <int>[]) {
      _flocks.remove(id);
      _flockPending.remove(id);
    }

    gone = null;
    _ducks.forEach((id, g) {
      g.pending += dt;
      if (!g.leaving && ((_frameNo + id) & 1) == 1 && _calmFar(g, fr, far2)) {
        return;
      }
      final dt2 = g.pending;
      g.pending = 0;
      var all = true;
      for (final d in g.ducks) {
        if (g.leaving) {
          d.fade -= dt / 0.8;
          if (d.fade > 0) all = false;
          continue;
        }
        all = false;
        d.step(dt2, fr.player, fr.playerSpeed, fr.bird, fr.birdSpeed,
            fr.night, ground,
            mounted: fr.mounted);
      }
      if (g.leaving && all) (gone ??= []).add(id);
    });
    for (final id in gone ?? const <int>[]) {
      _ducks.remove(id);
    }

    // Más saltos al amanecer y al atardecer.
    final dusk = (1 - (fr.night - 0.5).abs() * 2).clamp(0.0, 1.0);
    _jumpAround.setFrom(fr.player);
    shadows.step(dt, fr.player, fishFocus, fishSpecs, ground, _rise);
    _hunt(dt);
    jumps.step(dt, _jumpAt, dusk);
    insects.step(dt, fr.player, fr.night, ground, _insectAt);
  }

  late final void Function(vm.Vector3) _rise = _onRise;
  void _onRise(vm.Vector3 at) {
    riseCount++;
    onRise?.call(at);
  }

  /// Los patos cazan (§13.2.1): cada segundo, uno que nada tranquilo y
  /// ve una sombra a < 3 u va por ella (40 %); al zambullirse encima, el
  /// pez se va con una salpicadura.
  void _hunt(double dt) {
    _huntT -= dt;
    final look = _huntT <= 0;
    if (look) _huntT = 1;
    for (final g in _ducks.values) {
      if (g.leaving) continue;
      for (final d in g.ducks) {
        if (d.caught) {
          d.caught = false;
          final f = shadows.nearest(d.position, 0.6);
          if (f != null) {
            f.eaten = true;
            eatenCount++;
            _tmp
              ..setFrom(d.position)
              ..normalize();
            jumps.splash(d.position, _tmp, 0.7);
          }
          continue;
        }
        final p = d.prey;
        if (p != null) {
          // El pez se fue (comido o lejos): deja de cazar.
          if (!shadows.fish.any((f) =>
              identical(f.position, p) && f.active && !f.eaten)) {
            d.prey = null;
          }
          continue;
        }
        if (!look || d.state != DuckState.paddle || d.fade < 1) continue;
        final f = shadows.nearest(d.position, 3);
        if (f != null && _rand.nextDouble() < 0.4) d.prey = f.position;
      }
    }
  }

  /// El grupo está lejos del jugador y del ave y ninguno vuela.
  static bool _calmFar(_Ducks g, AmbientFrame fr, double far2) {
    for (final d in g.ducks) {
      if (d.state == DuckState.fly ||
          d.position.distanceToSquared(fr.player) <= far2) {
        return false;
      }
      final b = fr.bird;
      if (b != null && d.position.distanceToSquared(b) <= far2) return false;
    }
    return true;
  }

  void _refresh(vm.Vector3 player) {
    // Bandadas: las 3 celdas más cercanas que tengan.
    final cands = <(double, int, AmbientGroupSpawn, SurfaceCell)>[];
    for (final c in grid.cellsNear(player, flockRange)) {
      final center = grid.direction(c, 0.5, 0.5, _tmp);
      final s = AmbientSpawner.flockIn(seed, c, habitatAt(center));
      if (s == null) continue;
      final d = grid.direction(c, s.fu, s.fv, _tmp2);
      if (ground.isWater(d)) continue;
      final dist = d.scaled(seaRadius).distanceTo(player);
      if (dist > flockRange) continue;
      cands.add((dist, s.id, s, c));
    }
    cands.sort((a, b) => a.$1.compareTo(b.$1));
    _flockWanted
      ..clear()
      ..addAll(cands.take(maxFlocks).map((e) => e.$2));
    for (final (_, id, s, c) in cands.take(maxFlocks)) {
      if (_flocks.containsKey(id)) continue;
      final dir = grid.direction(c, s.fu, s.fv);
      final home = dir * ground.floorRadius(dir);
      _flocks[id] = SparrowFlock(
          id: id, home: home, count: s.count, seed: s.seed);
    }

    // Patos: celdas de agua dulce o bahía, hasta 12.
    final want = <int>{};
    var total = 0;
    for (final g in _ducks.values) {
      if (!g.leaving) total += g.ducks.length;
    }
    final cells = grid.cellsNear(player, duckRange)
      ..sort((a, b) => grid
          .direction(a, 0.5, 0.5)
          .distanceTo(player.normalized())
          .compareTo(grid.direction(b, 0.5, 0.5).distanceTo(
              player.normalized())));
    for (final c in cells) {
      final probe = grid.direction(c, 0.5, 0.5, _tmp);
      if (!ground.isWater(probe)) continue;
      final s = AmbientSpawner.ducksIn(seed, c, calm: _calm(probe));
      if (s == null) continue;
      final dir = grid.direction(c, s.fu, s.fv);
      if (!ground.isWater(dir) ||
          ground.surfaceRadius(dir) - ground.floorRadius(dir) < 0.3) {
        continue;
      }
      if (dir.scaled(seaRadius).distanceTo(player) > duckRange) continue;
      want.add(s.id);
      if (_ducks.containsKey(s.id)) {
        _ducks[s.id]!.leaving = false;
        continue;
      }
      if (total + s.count > maxDucks) continue;
      final rand = math.Random(s.seed);
      final list = <Duck>[];
      final up = dir.normalized();
      _anyTangent(up, _r);
      up.crossInto(_r, _f);
      for (var k = 0; k < s.count; k++) {
        final p = dir.clone()
          ..scale(seaRadius)
          ..addScaled(_r, (rand.nextDouble() * 2 - 1) * 1.2)
          ..addScaled(_f, (rand.nextDouble() * 2 - 1) * 1.2);
        final pd = p.normalized();
        if (!ground.isWater(pd)) continue;
        list.add(Duck(
            id: s.id + k,
            home: pd * ground.surfaceRadius(pd),
            seed: rand.nextInt(1 << 30)));
      }
      if (list.isEmpty) continue;
      total += list.length;
      _ducks[s.id] = _Ducks(list);
    }
    _ducks.forEach((id, g) {
      if (!want.contains(id)) g.leaving = true;
    });
  }

  /// Agua dulce o bahía (no mar abierto).
  bool _calm(vm.Vector3 dir) =>
      _calmAt(ground.surfaceRadius(dir), ground.floorRadius(dir));

  bool _calmAt(double surf, double floor) {
    final w = FishCatalog.waterOf(
        surfaceAboveSea: surf - seaRadius, depth: surf - floor);
    return w == FishWater.fresh || w == FishWater.bay;
  }

  // Funciones guardadas: sin cierres nuevos en cada cuadro.
  final vm.Vector3 _jumpAround = vm.Vector3.zero();
  late final vm.Vector3? Function(math.Random) _jumpAt = _jumpNearPlayer;
  // La mitad de los saltos sale de una sombra que se ve (§13.2.1).
  vm.Vector3? _jumpNearPlayer(math.Random r) {
    final p = _jumpFrom(r);
    if (p != null) jumpCount++;
    return p;
  }

  vm.Vector3? _jumpFrom(math.Random r) {
    if (r.nextDouble() < 0.5) {
      final live = shadows.fish.where((f) => f.active && !f.eaten && f.fade >= 1);
      if (live.isNotEmpty) {
        final f = live.elementAt(r.nextInt(live.length));
        final up = f.position.normalized();
        return up..scale(ground.surfaceRadius(up));
      }
    }
    return _jumpPoint(_jumpAround, r);
  }

  late final vm.Vector3? Function(vm.Vector3, double, double, bool)
      _insectAt = _insectPoint;

  vm.Vector3? _jumpPoint(vm.Vector3 player, math.Random r,
      {double min = jumpMin, double max = jumpMax}) {
    final up = player.normalized();
    _anyTangent(up, _r);
    up.crossInto(_r, _f);
    for (var tries = 0; tries < 4; tries++) {
      final a = r.nextDouble() * 2 * math.pi;
      final d = min + (max - min) * r.nextDouble();
      final p = player.clone()
        ..addScaled(_r, math.cos(a) * d)
        ..addScaled(_f, math.sin(a) * d)
        ..normalize();
      if (!ground.isWater(p)) continue;
      final surf = ground.surfaceRadius(p), floor = ground.floorRadius(p);
      if (surf - floor < 0.5 || !_calmAt(surf, floor)) continue;
      return p..scale(surf);
    }
    return null;
  }

  vm.Vector3? _insectPoint(
      vm.Vector3 around, double dist, double angle, bool butterfly) {
    final up = around.normalized();
    _anyTangent(up, _r);
    up.crossInto(_r, _f);
    final p = around.clone()
      ..addScaled(_r, math.cos(angle) * dist)
      ..addScaled(_f, math.sin(angle) * dist)
      ..normalize();
    if (ground.isWater(p)) return null;
    final h = habitatAt(p);
    final ok = butterfly
        ? h == AnimalHabitat.meadow || h == AnimalHabitat.edge
        : h == AnimalHabitat.meadow ||
            h == AnimalHabitat.edge ||
            h == AnimalHabitat.forest;
    if (!ok) return null;
    return p..scale(ground.floorRadius(p));
  }

  // ── Dibujo ─────────────────────────────────────────────────────────

  /// Gorriones y patos a [land] (con sombra); mariposas, peces que saltan
  /// y salpicaduras a [water]; luciérnagas a [glow].
  /// Salpicadura de la pesca (`pesca_y_cocina.md` §4.2.3), en la misma
  /// tanda que las de los peces que saltan.
  void splash(vm.Vector3 at, vm.Vector3 up, double size) =>
      jumps.splash(at, up, size);

  void draw(PartBatch land, PartBatch water, PartBatch glow, vm.Vector3 eye) {
    for (final f in _flocks.values) {
      if (f.fade <= 0.001) continue;
      final k = _smooth(f.fade);
      for (final b in f.birds) {
        final dist = b.position.distanceTo(eye);
        final flyK = b.onGround ? 0.0 : 1.0;
        AmbientRig.sparrowPose(f.length, b.wing.value, flyK, b.peck, b.hop,
            _clock + b.seed, _poses);
        _u
          ..setFrom(b.position)
          ..normalize();
        if (b.onGround || b.velocity.length2 < 1e-6) {
          _f.setFrom(b.heading);
        } else {
          _f
            ..setFrom(b.velocity)
            ..normalize();
          // Arriba perpendicular al vuelo (cabecea al subir y bajar).
          _u.addScaled(_f, -_u.dot(_f));
          if (_u.length2 < 1e-8) _u.setFrom(b.position.normalized());
          _u.normalize();
        }
        _basis();
        if (!b.onGround) _bank(b.turnRate * 0.12);
        _drawParts(land, AmbientRig.sparrowParts, AmbientRig.sparrowDetail,
            b.position, k, dist, _sparrowColors, 1);
      }
    }
    for (final g in _ducks.values) {
      for (final d in g.ducks) {
        if (d.fade <= 0.001) continue;
        final dist = d.position.distanceTo(eye);
        final flyK = d.state == DuckState.fly ? math.min(1.0, d.height * 4) : 0.0;
        AmbientRig.duckPose(d.length, d.wing.value, flyK, d.sleepK, d.paddle,
            _clock + d.id % 53, _poses);
        _u
          ..setFrom(d.position)
          ..normalize();
        _f.setFrom(d.heading);
        _basis();
        // Zambullida: la nariz abajo y la cola arriba; vuelo: un poco
        // inclinado en las curvas.
        _pitch(d.dabbleK * 1.25);
        _bank(d.turnRate * 0.1 * flyK);
        _drawParts(land, AmbientRig.duckParts, AmbientRig.duckDetail,
            d.position, _smooth(d.fade), dist,
            d.drake ? _drakeColors : _henColors, d.shade);
      }
    }

    for (final b in insects.butterflies) {
      if (!b.alive || b.fade <= 0.001) continue;
      AmbientRig.butterflyPose(0.05, b.flap, b.restFor >= 0, _poses);
      _u
        ..setFrom(b.position)
        ..normalize();
      _f.setFrom(b.heading);
      _basis();
      final k = _smooth(b.fade);
      for (var i = 0; i < AmbientRig.butterflyParts; i++) {
        final p = _poses[i];
        water.part(p, b.position, _r, _u, _f, k,
            p.slot == 0 ? b.color : 0x2e2620, 1);
      }
    }

    // Las sombras: el mismo pez del cardumen, oscuro, bajo el agua; el
    // agua las tiñe y las tuerce como al fondo.
    for (final sh in shadows.fish) {
      if (!sh.active || sh.held || sh.fade <= 0.001) continue;
      _u
        ..setFrom(sh.position)
        ..normalize();
      _f.setFrom(sh.heading);
      _f.crossInto(_u, _r);
      _r.negate();
      AnimalRig.fishPose(sh.length, sh.phase, 0.5, _poses);
      final k = _smooth(sh.fade);
      for (var i = 0; i < 3; i++) {
        water.part(_poses[i], sh.position, _r, _u, _f, k, sh.color, 1);
      }
    }

    for (final j in jumps.jumps) {
      if (!j.active) continue;
      j.at(j.u, _tmp, _f);
      _u.setFrom(j.up);
      _u.addScaled(_f, -_u.dot(_f));
      if (_u.length2 < 1e-8) continue;
      _u.normalize();
      _f.crossInto(_u, _r);
      _r.negate();
      AnimalRig.fishPose(j.length, j.t * 3, 1, _poses);
      for (var i = 0; i < 3; i++) {
        final p = _poses[i];
        water.part(p, _tmp, _r, _u, _f, 1, p.slot == 0 ? j.color : 0xd8dde0,
            1);
      }
    }
    for (final s in jumps.splashes) {
      if (!s.active) continue;
      _drawSplash(water, s);
    }

    for (final f in insects.fireflies) {
      if (!f.alive || f.fade <= 0.001) continue;
      final g = f.glow * _smooth(f.fade);
      if (g < 0.02) continue;
      final p = _poses[0]
        ..x = 0
        ..y = 0
        ..z = 0
        ..yaw = 0
        ..pitch = 0
        ..roll = 0
        ..sx = 0.008 + 0.004 * g
        ..sy = 0.008 + 0.004 * g
        ..sz = 0.008 + 0.004 * g;
      _u
        ..setFrom(f.position)
        ..normalize();
      _anyTangent(_u, _f);
      _basis();
      // Brillo sobre 1 para que el bloom lo haga resplandecer.
      glow.part(p, f.position, _r, _u, _f, 1, 0xd8f070, 0.3 + 5 * g);
    }
  }

  void _drawSplash(PartBatch water, Splash s) {
    final t = s.t / Splash.duration;
    _u.setFrom(s.up);
    _anyTangent(_u, _f);
    _basis();
    // Espuma: un disco que crece y se hunde (el agua lo va tapando).
    final p = _poses[0]
      ..x = 0
      ..y = -0.03 * t
      ..z = 0
      ..yaw = 0
      ..pitch = 0
      ..roll = 0
      ..sx = (0.03 + 0.15 * t) * s.size
      ..sy = 0.006
      ..sz = (0.03 + 0.15 * t) * s.size
      ..slot = 0;
    water.part(p, s.at, _r, _u, _f, 1, 0xeef4f4, 1);
    // Gotas que saltan y caen.
    if (t > 0.7) return;
    final tt = s.t;
    for (var k = 0; k < 4; k++) {
      final a = k * math.pi / 2 + s.size;
      final h = 1.2 * tt - 4.9 * tt * tt;
      if (h < -0.02) continue;
      p
        ..x = math.cos(a) * 0.25 * tt * s.size
        ..y = h * s.size
        ..z = math.sin(a) * 0.25 * tt * s.size
        ..sx = 0.008
        ..sy = 0.008
        ..sz = 0.008;
      water.part(p, s.at, _r, _u, _f, 1, 0xf4f8f8, 1);
    }
  }

  void _drawParts(PartBatch b, int count, int detail, vm.Vector3 at, double k,
      double dist, List<int> colors, double shade) {
    final detailK = (detailRange + 1 - dist).clamp(0.0, 1.0);
    for (var i = 0; i < count; i++) {
      var kk = k;
      if (i >= count - detail) {
        if (detailK <= 0) continue;
        kk *= detailK;
      }
      final p = _poses[i];
      b.part(p, at, _r, _u, _f, kk, colors[p.slot], shade);
    }
  }

  /// Derecha a partir de arriba y adelante; adelante queda perpendicular.
  void _basis() {
    _f.addScaled(_u, -_f.dot(_u));
    if (_f.length2 < 1e-10) _anyTangent(_u, _f);
    _f.normalize();
    _u.crossInto(_f, _r);
  }

  /// Gira la base alrededor de adelante (+ baja el lado derecho).
  void _bank(double roll) {
    if (roll == 0) return;
    final c = math.cos(roll), s = math.sin(roll);
    _tmp2
      ..setFrom(_u)
      ..scale(c)
      ..addScaled(_r, s);
    _r
      ..scale(c)
      ..addScaled(_u, -s);
    _u.setFrom(_tmp2);
  }

  /// Gira la base alrededor de la derecha (+ baja la nariz).
  void _pitch(double a) {
    if (a == 0) return;
    final c = math.cos(a), s = math.sin(a);
    _tmp2
      ..setFrom(_u)
      ..scale(c)
      ..addScaled(_f, s);
    _f
      ..scale(c)
      ..addScaled(_u, -s);
    _u.setFrom(_tmp2);
  }

  static final vm.Vector3 _xAxis = vm.Vector3(1, 0, 0),
      _zAxis = vm.Vector3(0, 0, 1);
  static void _anyTangent(vm.Vector3 up, vm.Vector3 out) {
    up.crossInto(up.x.abs() < 0.9 ? _xAxis : _zAxis, out);
    out.normalize();
  }

  static double _smooth(double k) => k * k * (3 - 2 * k);
}
