import 'dart:math' as math;
import 'dart:typed_data';

import 'package:vector_math/vector_math.dart';

import '../../flight/domain/flight_input.dart';
import '../../flight/domain/flight_physics.dart';
import '../../flight/domain/flight_state.dart';
import '../../flight/domain/flight_world.dart';
import '../../mount/domain/bird.dart';
import '../../scenery/domain/scenery_obstacles.dart';
import '../domain/colossus_collider.dart';
import '../domain/colossus_kinds.dart';
import '../domain/colossus_plan.dart';
import '../domain/colossus_walker.dart';
import 'colossus_mesh.dart';

/// La prueba del lomo (`colosales.md` §12.6.2): en una especie, con el
/// titán andando, el viajero sale del centro del lomo y camina en 8
/// rumbos hasta el borde (y sigue empujando contra él). En cada paso se
/// anota si hay lomo debajo, la altura sobre él y si cruzó alguna malla
/// sólida. Dart puro: la corre `flutter test` y `--prueba-lomo`.
class DeckProbe {
  DeckProbe._();

  static const _r = 12500.0;

  /// Las partes de la malla que no se deben cruzar caminando.
  static const solid = {
    'caparazón',
    'plaza',
    'cuerpo',
    'cabeza',
    'cola',
    'pata',
    'aleta',
    'borde',
    'cresta',
    'aguja',
    'roca',
    'pino',
  };

  static const directions = [
    ('adelante', 0.0, 1.0),
    ('atrás', 0.0, -1.0),
    ('derecha', 1.0, 0.0),
    ('izquierda', -1.0, 0.0),
    ('adelante-derecha', 0.7071, 0.7071),
    ('adelante-izquierda', -0.7071, 0.7071),
    ('atrás-derecha', 0.7071, -0.7071),
    ('atrás-izquierda', -0.7071, -0.7071),
  ];

  /// Corre los 8 rumbos en [kind]. [seconds]: tope por rumbo.
  static DeckReport run(
    ColossusKind kind, {
    double seconds = 240,
    bool props = true,
  }) {
    final mesh = ColossusMesh(kind: kind);
    final tris = _SolidTris(mesh);
    final runs = <DeckRun>[];
    for (final (name, ax, az) in directions) {
      runs.add(_walk(kind, mesh, tris, name, ax, az, seconds, props));
    }
    return DeckReport(kind, runs);
  }

  static ColossusWalker _titan(ColossusKind kind) {
    final from = Vector3(0, 1, 0);
    final to = Vector3(math.sin(3000 / _r), math.cos(3000 / _r), 0);
    final route = ColossusPlan.skyLine(from, to, _r);
    // Como en el juego (`ColossusController._spawn`).
    return kind.realm == TitanRealm.tierra
        ? ColossusWalker(
            route,
            (_) => _r,
            speed: ColossusPlan.speed * kind.form.speedScale,
            scale: kind.scale,
            dims: kind.dims,
          )
        : ColossusFloater(
            route,
            (_) => _r - 300,
            flies: kind.realm == TitanRealm.cielo,
            seaRadius: _r - 10,
            waterY: kind.waterY,
            speed: ColossusPlan.speed * kind.form.speedScale,
            scale: kind.scale,
            dims: kind.dims,
            flyHeight: kind.form.flyHeight ?? ColossusFloater.skyHeight,
          );
  }

  static DeckRun _walk(
    ColossusKind kind,
    ColossusMesh mesh,
    _SolidTris tris,
    String name,
    double ax,
    double az,
    double seconds,
    bool props,
  ) {
    // El suelo de abajo: la tierra para los de tierra; mar hondo para los
    // otros (si no, el lomo del de mar quedaba bajo este suelo).
    final world = _DeckWorld(
      kind.realm == TitanRealm.tierra ? _r : _r - 300,
    );
    final w = _titan(kind);
    final col = ColossusCollider(kind)
      ..props = props ? Float32List.fromList(mesh.props) : Float32List(0);
    for (var t = 0; t < 30 * 20; t++) {
      w.update(1 / 30);
    }
    col.update(w);
    world.obstacles.put('c', col.obstacles(w));
    final s = kind.scale;
    final pose = col.pose!;
    // El centro del lomo, 3 u a la derecha (la piedra está adelante, en
    // la línea del medio: así «adelante» pasa a su lado).
    final h0 = col.deckHeight(3, 0)!;
    final state = FlightState(
      position: pose.toWorld(Vector3(3, h0 + 0.12, 0)),
      forward: pose.forward,
    );
    final walker = FlightPhysics(
      world: world,
      abilities: walkerAbilities,
      canFly: false,
    );
    final run = DeckRun(name);
    var atEdgeFor = 0.0;
    final steps = (seconds * 60).round();
    for (var t = 0; t < steps; t++) {
      if (t.isEven) {
        final before = col.pose!;
        w.update(1 / 30);
        col.update(w);
        world.obstacles.put('c', col.obstacles(w));
        if (col.above(state.position)) {
          world.deck = col.deckRadius;
          final local = col.pose!.toLocal(state.position);
          final dh = col.deckHeight(local.x, local.z);
          if (dh != null && local.y - dh <= 3) {
            state.position = col.carry(state.position, before);
          }
        } else {
          world.deck = null;
        }
        if (state.isGrounded) {
          final keep = col.keepIn(state.position);
          if (keep != null) state.position = keep;
        }
      }
      final p = col.pose!;
      final prev = p.toLocal(state.position);
      final dir = p.right * ax + p.forward * az;
      walker.step(state, FlightInput(walk: dir.normalized()), 1 / 60);
      // Como `ColossusController._keepOnDeck`, cada cuadro.
      if (state.isGrounded) {
        final keep = col.keepIn(state.position);
        if (keep != null) state.position = keep;
      }
      final now = p.toLocal(state.position);
      final dh = col.deckHeight(now.x, now.z);
      run.steps++;
      if (dh == null || now.y < dh - 1.0) {
        run.offDeck++;
      } else {
        run.minAbove = math.min(run.minAbove, now.y - dh);
        run.maxAbove = math.max(run.maxAbove, now.y - dh);
      }
      final u = kind.radial(now.x / s, now.z / s);
      run.maxRadial = math.max(run.maxRadial, u);
      // ¿Cruzó una malla? El tramo del paso, a los pies y a la cabeza.
      for (final lift in const [0.02, 0.18]) {
        final a = p.toWorld(prev + Vector3(0, lift, 0));
        final b = p.toWorld(now + Vector3(0, lift, 0));
        final hit = tris.cross(a, b, w.frames);
        if (hit != null) {
          run.crossed[hit] = (run.crossed[hit] ?? 0) + 1;
          if (run.firstCross == null) {
            run.firstCross = now / s;
            final t = tris.last!;
            run.firstTri = 'articulaciones ${t.js.join('/')}, reposo '
                '${((t.a + t.b + t.c) / 3).storage.map((v) => v.toStringAsFixed(0)).join(' ')}';
          }
          break;
        }
      }
      if (u >= kind.form.edge - 0.02) {
        run.reachedEdge = true;
        atEdgeFor += 1 / 60;
        if (atEdgeFor > 3) break;
      }
    }
    final end = col.pose!.toLocal(state.position);
    run.endRadial = kind.radial(end.x / s, end.z / s);
    if (!run.reachedEdge) {
      final ahead = state.position + (col.pose!.right * ax + col.pose!.forward * az) * 0.5;
      run.blockedBy = col.inHead(ahead)
          ? 'el cuello o la cabeza'
          : _blocker(col.obstacles(w), state.position, kind);
    }
    return run;
  }

  /// Qué forma de choque toca a quien quedó en [p] (en el orden de
  /// [ColossusCollider.obstacles]: vientre, huesos, piedra, lo de encima).
  static String _blocker(Float32List o, Vector3 p, ColossusKind kind) {
    const st = Obstacle.stride;
    final n = o.length ~/ st;
    final props = n - 15;
    for (var i = 0; i < n; i++) {
      final ob = Obstacle(
        Vector3(o[i * st], o[i * st + 1], o[i * st + 2]),
        Vector3(o[i * st + 3], o[i * st + 4], o[i * st + 5]),
        o[i * st + 6],
        halfLength: o[i * st + 7],
        squash: o[i * st + 8],
      );
      if (ob.push(p, 0.25) == null) continue;
      if (i < 3) return 'vientre';
      if (i < 14) return 'hueso ${i - 3}';
      if (i == 14) return 'piedra';
      return 'encima ${i - 15}/$props';
    }
    return 'nada';
  }

  /// Corre todas las especies y arma el texto de `prueba_lomo.txt`.
  static String reportAll({double seconds = 240}) {
    final out = StringBuffer();
    // Las del planeta (`fauna_por_planeta.md` §7).
    for (final k in [
      for (final r in TitanRealm.values) ...ColossusKind.of(r),
    ]) {
      out.writeln(run(k, seconds: seconds).summary);
    }
    return out.toString();
  }
}

/// Un rumbo de la prueba.
class DeckRun {
  DeckRun(this.direction);
  final String direction;
  int steps = 0, offDeck = 0;
  double minAbove = double.infinity, maxAbove = -double.infinity;
  double maxRadial = 0, endRadial = 0;
  bool reachedEdge = false;
  String? blockedBy;

  /// Dónde cruzó la primera vez (marco del cuerpo, sin escalar).
  Vector3? firstCross;
  String? firstTri;

  /// Cuántos pasos cruzaron cada parte sólida.
  final Map<String, int> crossed = {};

  bool get fell => offDeck > 0;
}

/// Lo que dio una especie.
class DeckReport {
  DeckReport(this.kind, this.runs);
  final ColossusKind kind;
  final List<DeckRun> runs;

  int get safe => runs.where((r) => !r.fell).length;
  int get crossings =>
      runs.fold(0, (n, r) => n + r.crossed.values.fold(0, (a, b) => a + b));

  String get summary {
    final reached = runs.where((r) => r.reachedEdge).length;
    final parts = <String, int>{};
    for (final r in runs) {
      r.crossed.forEach((k, v) => parts[k] = (parts[k] ?? 0) + v);
    }
    final low = runs
        .map((r) => r.minAbove)
        .where((v) => v.isFinite)
        .fold(double.infinity, math.min);
    final b = StringBuffer(
      '${kind.name}: $safe/${runs.length} rumbos sin caer, '
      '$crossings atravesadas'
      '${parts.isEmpty ? '' : ' (${parts.entries.map((e) => '${e.key} ${e.value}').join(', ')})'}'
      ', $reached/${runs.length} llegan al borde, '
      'lo más bajo ${low.isFinite ? low.toStringAsFixed(2) : '-'} u sobre el lomo',
    );
    for (final r in runs) {
      b.write('\n  ${r.direction}: ');
      b.write(r.fell ? 'CAE (${r.offDeck} pasos sin lomo)' : 'sin caer');
      b.write(', borde ${r.maxRadial.toStringAsFixed(2)}');
      if (!r.reachedEdge) b.write(' (se detuvo antes: ${r.blockedBy})');
      if (r.crossed.isNotEmpty) {
        b.write(', atraviesa ${r.crossed.entries.map((e) => '${e.key} ${e.value}').join(', ')}');
        final c = r.firstCross;
        if (c != null) {
          b.write(' (la 1.ª en x ${c.x.toStringAsFixed(1)}, '
              'y ${c.y.toStringAsFixed(1)}, z ${c.z.toStringAsFixed(1)}; '
              '${r.firstTri})');
        }
      }
    }
    return b.toString();
  }
}

/// Suelo liso, el lomo como suelo y el choque del titán (como
/// `PlanetFlightWorld`).
class _DeckWorld implements FlightWorld {
  _DeckWorld(this.ground);
  final double ground;
  final obstacles = SceneryObstacles();
  double? Function(Vector3)? deck;

  @override
  double get seaRadius => ground - 10;
  @override
  double surfaceRadius(Vector3 d) => math.max(deck?.call(d) ?? 0, ground);
  @override
  double floorRadius(Vector3 d) => ground;
  @override
  bool isWater(Vector3 d) => false;
  @override
  double updraft(Vector3 p) => 0;
  @override
  Vector3? obstaclePush(Vector3 p, double r) => obstacles.push(p, r);
}

/// Los triángulos sólidos de la malla, por articulación, en su marco de
/// reposo y en una grilla. Para ver si un tramo los cruza se lleva el
/// tramo al reposo de cada articulación (barato: no se mueve la malla).
class _SolidTris {
  _SolidTris(ColossusMesh mesh) : _rest = mesh.rest {
    final v = mesh.arrays.interleaved();
    const stride = 26;
    for (var p = 0; p < mesh.partNames.length; p++) {
      final name = mesh.partNames[p];
      if (!DeckProbe.solid.contains(name)) continue;
      final from = mesh.partRanges[2 * p], to = mesh.partRanges[2 * p + 1];
      for (var t = from; t < to; t++) {
        final o = t * 3 * stride;
        final j = v[o + 18].round();
        final js = [for (var k = 0; k < 3; k++) v[o + k * stride + 18].round()];
        final pts = [
          for (var k = 0; k < 3; k++)
            Vector3(
              v[o + k * stride],
              v[o + k * stride + 1],
              v[o + k * stride + 2],
            ),
        ];
        final tri = _Tri(pts[0], pts[1], pts[2], js, name);
        final grid = _grids.putIfAbsent(j, () => {});
        final lo = Vector3.copy(pts[0])
          ..[0] = math.min(pts[0].x, math.min(pts[1].x, pts[2].x))
          ..[1] = math.min(pts[0].y, math.min(pts[1].y, pts[2].y))
          ..[2] = math.min(pts[0].z, math.min(pts[1].z, pts[2].z));
        final hi = Vector3.zero()
          ..[0] = math.max(pts[0].x, math.max(pts[1].x, pts[2].x))
          ..[1] = math.max(pts[0].y, math.max(pts[1].y, pts[2].y))
          ..[2] = math.max(pts[0].z, math.max(pts[1].z, pts[2].z));
        for (var x = _c(lo.x); x <= _c(hi.x); x++) {
          for (var y = _c(lo.y); y <= _c(hi.y); y++) {
            for (var z = _c(lo.z); z <= _c(hi.z); z++) {
              grid.putIfAbsent(_key(x, y, z), () => []).add(tri);
            }
          }
        }
      }
    }
  }

  final Float64List _rest;
  final Map<int, Map<int, List<_Tri>>> _grids = {};

  /// El último triángulo cruzado (para el informe).
  _Tri? last;
  static const _cell = 8.0;

  static int _c(double v) => (v / _cell).floor();
  static int _key(int x, int y, int z) =>
      ((x + 4096) * 8192 + (y + 4096)) * 8192 + (z + 4096);

  /// La parte cruzada por el tramo [a]→[b] (mundo), o null. Los
  /// candidatos se buscan en el reposo de cada articulación (con una
  /// celda de margen) y se prueban ya movidos, cada vértice con la suya.
  String? cross(Vector3 a, Vector3 b, Float64List frames) {
    final seen = <_Tri>{};
    for (final MapEntry(key: j, value: grid) in _grids.entries) {
      final ra = _toRest(frames, j, a), rb = _toRest(frames, j, b);
      for (var x = _c(math.min(ra.x, rb.x)) - 1; x <= _c(math.max(ra.x, rb.x)) + 1; x++) {
        for (var y = _c(math.min(ra.y, rb.y)) - 1; y <= _c(math.max(ra.y, rb.y)) + 1; y++) {
          for (var z = _c(math.min(ra.z, rb.z)) - 1; z <= _c(math.max(ra.z, rb.z)) + 1; z++) {
            final list = grid[_key(x, y, z)];
            if (list == null) continue;
            for (final t in list) {
              if (!seen.add(t)) continue;
              final wa = _toWorld(frames, t.js[0], t.a);
              final wb = _toWorld(frames, t.js[1], t.b);
              final wc = _toWorld(frames, t.js[2], t.c);
              if (_Tri.segmentHits(a, b, wa, wb, wc)) {
                last = t;
                return t.part;
              }
            }
          }
        }
      }
    }
    return null;
  }

  /// [p] del reposo de la articulación [j] al mundo.
  Vector3 _toWorld(Float64List f, int j, Vector3 p) {
    final o = j * 12;
    final r = _rest;
    final dx = p.x - r[o], dy = p.y - r[o + 1], dz = p.z - r[o + 2];
    final lx = dx * r[o + 3] + dy * r[o + 4] + dz * r[o + 5];
    final ly = dx * r[o + 6] + dy * r[o + 7] + dz * r[o + 8];
    final lz = dx * r[o + 9] + dy * r[o + 10] + dz * r[o + 11];
    return Vector3(
      f[o] + f[o + 3] * lx + f[o + 6] * ly + f[o + 9] * lz,
      f[o + 1] + f[o + 4] * lx + f[o + 7] * ly + f[o + 10] * lz,
      f[o + 2] + f[o + 5] * lx + f[o + 8] * ly + f[o + 11] * lz,
    );
  }

  /// [p] del mundo al marco de reposo de la articulación [j].
  Vector3 _toRest(Float64List f, int j, Vector3 p) {
    final o = j * 12;
    final dx = p.x - f[o], dy = p.y - f[o + 1], dz = p.z - f[o + 2];
    double dot(int a) {
      final i = o + 3 + a * 3;
      final l2 = f[i] * f[i] + f[i + 1] * f[i + 1] + f[i + 2] * f[i + 2];
      return (dx * f[i] + dy * f[i + 1] + dz * f[i + 2]) / l2;
    }

    final lx = dot(0), ly = dot(1), lz = dot(2);
    final r = _rest;
    return Vector3(
      r[o] + r[o + 3] * lx + r[o + 6] * ly + r[o + 9] * lz,
      r[o + 1] + r[o + 4] * lx + r[o + 7] * ly + r[o + 10] * lz,
      r[o + 2] + r[o + 5] * lx + r[o + 8] * ly + r[o + 11] * lz,
    );
  }
}

class _Tri {
  _Tri(this.a, this.b, this.c, this.js, this.part);
  final Vector3 a, b, c;
  final List<int> js;
  final String part;

  /// Si el tramo [p]→[q] corta el triángulo [a] [b] [c] (Möller–Trumbore).
  static bool segmentHits(Vector3 p, Vector3 q, Vector3 a, Vector3 b,
      Vector3 c) {
    final d = q - p;
    final len = d.length;
    if (len < 1e-6) return false;
    final e1 = b - a, e2 = c - a;
    final h = d.cross(e2);
    final det = e1.dot(h);
    if (det.abs() < 1e-9) return false;
    final inv = 1 / det;
    final s = p - a;
    final u = s.dot(h) * inv;
    if (u < 0 || u > 1) return false;
    final qv = s.cross(e1);
    final v = d.dot(qv) * inv;
    if (v < 0 || u + v > 1) return false;
    final t = e2.dot(qv) * inv;
    return t >= 0 && t <= 1;
  }
}
