import 'dart:math' as math;

import 'package:vector_math/vector_math.dart' show Vector3;

import 'cave_geology.dart';
import 'cave_ramp.dart';
import 'cave_shaft.dart';
import 'cave_shaping.dart';
import 'collapse_room.dart';
import 'phreatic_gallery.dart';
import 'vadose_canyon.dart';
import 'voxel_grid.dart';

/// Una pieza de la red: una galería sola, una cerradura o una galería con
/// su sala. [evaluate] es su SDF (negativo en el aire).
///
/// Su alcance: el eje con su serpenteo (un punto cada [boundStep] u, en
/// el techo), engordado [lateral] u de costado, [above] u hacia arriba y
/// [below] u hacia abajo; y, si tiene sala, una esfera. Fuera de eso su
/// aire no llega, así que la distancia al alcance es una cota de abajo
/// de la suya ([boundDistance]).
class CavePiece {
  CavePiece(this.kind, this.evaluate,
      {required this.base,
      required this.facets,
      required this.axis,
      required this.up,
      required this.probes,
      required this.lateral,
      required this.above,
      required this.below,
      this.gallery,
      this.level,
      this.sphere});

  /// Una galería (sola, cerradura o con sala): el eje sigue su serpenteo.
  factory CavePiece.ofGallery(
      CavePieceKind kind,
      PhreaticGallery g,
      ({double distance, GallerySurface surface}) Function(
              double x, double y, double z)
          evaluate,
      {required ({double distance, GallerySurface surface}) Function(
              double x, double y, double z)
          base,
      required FacetRock facets,
      required double lateral,
      required double above,
      required double below,
      ({(double, double, double) c, double r})? sphere}) {
    final n = math.max(1, (g.length / boundStep).ceil());
    // El serpenteo entre dos puntos se aparta de la cuerda: a lo sumo
    // amp·(k·h/2)²/2 por onda; con ondas de ≥ 18 u y h = 8, < 0,6 u.
    return CavePiece(kind, evaluate,
        base: base,
        facets: facets,
        axis: [
          for (var i = 0; i <= n; i++)
            () {
              final a = -g.length / 2 + i * g.length / n;
              return g.pointAt(a, g.meanderAt(a), 0);
            }(),
        ],
        up: g.up,
        probes: [
          for (var a = -g.length / 2; a <= g.length / 2; a += 1)
            g.pointAt(a, g.meanderAt(a), -1),
        ],
        lateral: lateral,
        above: above,
        below: below,
        gallery: g,
        level: g.ceilingLayer,
        sphere: sphere);
  }

  /// Cada cuánto un punto del eje del alcance (u), y lo que se suma de
  /// costado por la cuerda.
  static const boundStep = 8.0, chordSlack = 0.6;

  final CavePieceKind kind;

  /// La galería, si la pieza es una; su nivel (el estrato del techo).
  final PhreaticGallery? gallery;
  final int? level;

  /// La vertical del lugar y puntos en el aire de la pieza (para ver con
  /// quién se junta).
  final (double, double, double) up;
  final List<(double, double, double)> probes;
  final ({double distance, GallerySurface surface}) Function(
      double x, double y, double z) evaluate;

  /// Sin facetas, y las facetas propias (de ellas la red toma solo qué
  /// tipo de faceta va en cada superficie: las losas son de la red).
  final ({double distance, GallerySurface surface}) Function(
      double x, double y, double z) base;
  final FacetRock facets;
  final double lateral, above, below;
  final ({(double, double, double) c, double r})? sphere;
  final List<(double, double, double)> axis;
  (double, double, double) get a => axis.first;
  (double, double, double) get b => axis.last;

  /// La distancia de (x, y, z) al alcance (0 adentro), mirando solo los
  /// tramos del eje [from]..[to] (por defecto todos; la red los filtra por
  /// ladrillo con [segmentsNear]).
  double boundDistance(double x, double y, double z, [int from = 0, int? to]) {
    var best = double.infinity;
    final end = to ?? axis.length - 1;
    for (var i = from; i < end; i++) {
      final p = axis[i], q = axis[i + 1];
      final abx = q.$1 - p.$1, aby = q.$2 - p.$2, abz = q.$3 - p.$3;
      final apx = x - p.$1, apy = y - p.$2, apz = z - p.$3;
      final h = ((apx * abx + apy * aby + apz * abz) /
              (abx * abx + aby * aby + abz * abz))
          .clamp(0.0, 1.0);
      final dx = apx - abx * h, dy = apy - aby * h, dz = apz - abz * h;
      final v = dx * up.$1 + dy * up.$2 + dz * up.$3;
      final hx = dx - up.$1 * v, hy = dy - up.$2 * v, hz = dz - up.$3 * v;
      final lat = math.max(
          0.0, math.sqrt(hx * hx + hy * hy + hz * hz) - lateral - chordSlack);
      final ver = v > above ? v - above : (v < -below ? -below - v : 0.0);
      final d = math.sqrt(lat * lat + ver * ver);
      if (d < best) best = d;
    }
    final sp = sphere;
    if (sp != null && from <= 0) {
      final dx = x - sp.c.$1, dy = y - sp.c.$2, dz = z - sp.c.$3;
      final d = math.max(0.0, math.sqrt(dx * dx + dy * dy + dz * dz) - sp.r);
      if (d < best) best = d;
    }
    return best;
  }
}

/// Una pieza candidata para un ladrillo: los tramos de su eje que lo
/// tocan ([from]..[to]) y si su esfera de sala entra.
typedef CaveCandidate = ({CavePiece piece, int from, int to});

enum CavePieceKind { phreatic, keyhole, room, shaft, ramp }

/// La red de cuevas v3 de una región de v2 (`cuevas_v3.md` §4 y §6.1):
/// galerías por niveles con el rumbo de las fracturas, que se cruzan en el
/// mismo techo de estrato; algunas son cerraduras y algunas llevan sala de
/// colapso. Determinista por semilla y región.
///
/// [ground] da el radio del suelo natural en una dirección (unitaria).
class CaveNetwork {
  CaveNetwork(this.geology, this.region,
      double Function(double x, double y, double z) ground) {
    final g = geology;
    final (face, ra, rb) = region;
    var h = g.seed * 92821 + face * 7919 + ra * 389 + rb * 17 + 3;
    double next() {
      h = (h * 1103515245 + 12345) & 0x7FFFFFFF;
      return g.unit(h);
    }

    double cellUv(int i) => -1 + (i + 0.5) * 2 / regions;
    final c = VoxelGrid.direction(face, cellUv(ra), cellUv(rb));
    final up = (c.x, c.y, c.z);
    // Dos direcciones del horizonte: la de la familia principal y la de
    // otra (la cruzada).
    (double, double, double) strike(int f) {
      final p = g.families[f].pole;
      return _unit(_cross(p, up));
    }

    final main = strike(0);
    final side = _unit(_cross(up, main));
    // La cruzada: la familia más abierta respecto de la principal; si
    // ninguna abre ≥ [minCrossing]°, la principal girada 60–90° (una
    // diaclasa de alivio). Sin cruce, los niveles quedan en paralelo y
    // la red no se une.
    var cross = side;
    var best = 0.0;
    for (var f = 1; f < g.families.length; f++) {
      final s = strike(f);
      final sin = math.sqrt(math.max(0.0, 1 - math.pow(_dot(s, main), 2)));
      if (sin > best) {
        best = sin;
        cross = s;
      }
    }
    if (best < math.sin(minCrossing * math.pi / 180)) {
      final a = (60 + next() * 30) * math.pi / 180;
      cross = _add(_scale(main, math.cos(a)), _scale(side, math.sin(a)));
    }
    final groundC = ground(up.$1, up.$2, up.$3);
    var id = region.hashCode & 0xFFFF;

    // Un punto a (x, y) u del centro de la región en el horizonte y a
    // la altura estratigráfica [hs].
    (double, double, double) at(double x, double y, double hs) {
      var p = _add(_scale(up, groundC), _add(_scale(main, x), _scale(side, y)));
      // Bajar a la altura pedida (|∇h| ≈ 1 en la vertical).
      for (var i = 0; i < 4; i++) {
        final off = hs - g.strataHeight(p.$1, p.$2, p.$3);
        final l = math.sqrt(_dot(p, p));
        p = _add(p, _scale((p.$1 / l, p.$2 / l, p.$3 / l), off));
      }
      return p;
    }

    final levels = next() < 0.35 ? 3 : 2;
    for (var lv = 0; lv < levels; lv++) {
      final depth = levelDepths[lv] + (next() - 0.5) * 8;
      final centerP = _scale(up, groundC - depth);
      final hs = g.strataHeight(centerP.$1, centerP.$2, centerP.$3);
      // Galerías a lo largo de la familia principal, en paralelo.
      final mains = 2 + (next() * 2).floor();
      final offsets = <double>[];
      for (var i = 0; i < mains; i++) {
        offsets.add((i - (mains - 1) / 2) * (70 + next() * 50) +
            (next() - 0.5) * 30);
      }
      // 1–2 cruzadas por la otra familia. Primero ellas: cada paralela
      // se centra donde la cortan (la cruzada avanza cot θ a lo largo de
      // la principal por cada u de costado), así todas se tocan.
      // Cada cruzada gira hasta ±[crossJitter]° (las diaclasas no son
      // paralelas), y cada paralela sigue 8–58 u pasado el último cruce
      // de cada lado: a veces una T, a veces una cruz. Así no se lee una
      // cuadrícula de calles.
      final crosses = 1 + (next() * 2).floor();
      final yMid = (offsets.first + offsets.last) / 2;
      final xs = <double>[], dirs = <(double, double, double)>[];
      final cots = <double>[];
      for (var i = 0; i < crosses; i++) {
        xs.add((i - (crosses - 1) / 2) * 80 + (next() - 0.5) * 30);
        final j = (next() - 0.5) * 2 * crossJitter * math.pi / 180;
        final d = _unit(_add(_scale(cross, math.cos(j)),
            _scale(_cross(up, cross), math.sin(j))));
        dirs.add(d);
        final sinX = _dot(d, side);
        cots.add(_dot(d, main) / (sinX.abs() < 0.2 ? 0.2 * sinX.sign : sinX));
      }
      for (final y in offsets) {
        final hits = [
          for (var i = 0; i < crosses; i++) xs[i] + (y - yMid) * cots[i],
        ];
        final lo = hits.reduce(math.min), hi = hits.reduce(math.max);
        final before = 8 + next() * 50, after = 8 + next() * 50;
        final x = (lo - before + hi + after) / 2;
        final len = math.max(60.0, hi - lo + before + after);
        final kind = next();
        _addGallery(at(x, y, hs), len, id++, null,
            kind < 0.25
                ? CavePieceKind.room
                : kind < 0.5
                    ? CavePieceKind.keyhole
                    : CavePieceKind.phreatic,
            ground);
      }
      for (var i = 0; i < crosses; i++) {
        final sinX = _dot(dirs[i], side).abs();
        final span = (offsets.last - offsets.first).abs() / sinX + 40;
        _addGallery(at(xs[i], yMid, hs), math.max(100, span), id++, dirs[i],
            next() < 0.3 ? CavePieceKind.keyhole : CavePieceKind.phreatic,
            ground);
      }
    }
    _addShafts(up, id);
    _addMouths(id + 64, ground);
  }

  /// Las bocas sobre el terreno real (§5.2): de una galería del nivel de
  /// arriba, una bajada de [CaveRamp.slopeDeg]° hasta el suelo. Se prueba
  /// desde las dos puntas (siguiendo la galería) y desde [mouthSides]
  /// puntos de su largo hacia cada costado; gana la más corta de cada
  /// galería. A lo sumo [maxMouths] por región, separadas ≥
  /// [mouthSpacing] u, con el suelo ≥ [mouthGround] u sobre el mar (ni
  /// costa ni agua) y a ≥ [mouthInset] u del borde de la región (así
  /// quien mira las bocas cerca de un punto mira solo su región).
  void _addMouths(int id, double Function(double x, double y, double z) ground) {
    final galleries = [for (final p in pieces) if (p.gallery != null) p];
    if (galleries.isEmpty) return;
    final top = galleries.map((p) => p.level!).reduce(math.max);
    for (final p in galleries) {
      if (mouths.length >= maxMouths) return;
      if (p.level != top) continue;
      final g = p.gallery!;
      ({(double, double, double) start, (double, double, double) up,
          (double, double, double) heading, double length,
          (double, double, double) site})? best;
      void consider(double a, double side, double sign) {
        final c = g.onCurve(a, 0, g.floorAt(a) + CaveRamp.floorBelow);
        final upv = _unit(c.p);
        var h = side == 0 ? _scale(c.tangent, sign) : _scale(c.side, side);
        h = _unit(_add(h, _scale(upv, -_dot(h, upv))));
        // Empieza a subir en la pared de la galería, no en su medio: si
        // no, a la pared llega 1,5–3 u más alta que el piso (un escalón;
        // visto con el caminante de §7). Se busca a 0,3 u sobre el piso,
        // solo si desde el medio ya sirve (lo barato descarta casi todo).
        if (_mouthFrom(c.p, h, upv, ground) == null) return;
        // Solo las piezas cerca del camino (12 u desde el medio).
        final among = piecesNear(_add(c.p, _scale(h, 6)), 7);
        var w = 0.0;
        while (w < 12) {
          final q = _add(_add(c.p, _scale(h, w + 0.25)),
              _scale(upv, 0.3 - CaveRamp.floorBelow));
          if (evaluate(q.$1, q.$2, q.$3, among: among).distance > 0) break;
          w += 0.25;
        }
        final start = _add(c.p, _scale(h, math.max(0.0, w - 0.5)));
        final m = _mouthFrom(start, h, upv, ground);
        if (m == null) return;
        if (best == null || m.length < best!.length) {
          best = (start: start, up: upv, heading: h, length: m.length, site: m.site);
        }
      }

      consider(g.length / 2 - 3, 0, 1);
      consider(-(g.length / 2 - 3), 0, -1);
      for (var k = 1; k <= mouthSides; k++) {
        final a = -g.length / 2 + g.length * k / (mouthSides + 1);
        consider(a, 1, 0);
        consider(a, -1, 0);
      }
      final b = best;
      if (b == null) continue;
      if (mouths.any((o) => _dist(o, b.site) < mouthSpacing)) {
        mouthMiss['cerca'] = (mouthMiss['cerca'] ?? 0) + 1;
        continue;
      }
      // El piso de verdad bajo el arranque (el cañón de una cerradura, una
      // galería que cruza más abajo): la bajada empieza atrás y abajo
      // hasta él, así no queda un escalón (2–4 u, visto con el
      // caminante de §7).
      final floor0 = _add(b.start, _scale(b.up, -CaveRamp.floorBelow));
      final under = piecesNear(_add(floor0, _scale(b.up, -maxRampDrop / 2)),
          maxRampDrop / 2 + 1);
      var drop = 0.0;
      while (drop < maxRampDrop) {
        final q = _add(floor0, _scale(b.up, -(drop + 0.25)));
        if (evaluate(q.$1, q.$2, q.$3, among: under).distance > 0) break;
        drop += 0.25;
      }
      const sl = CaveRamp.slopeDeg * math.pi / 180;
      final back = drop / math.sin(sl) + (drop > 0 ? 0.5 : 0);
      final dir = _add(_scale(b.heading, math.cos(sl)), _scale(b.up, math.sin(sl)));
      final start = _add(b.start, _scale(dir, -back));
      final len = b.length + back;
      // Una bajada que pasa sobre un pozo tiene un hoyo en el piso: quien
      // baja cae al pozo (visto con el caminante de §7). Esa no va.
      var overShaft = false;
      for (var t = 0.0; t <= len && !overShaft; t += 1) {
        final q = _add(start, _scale(dir, t));
        for (final c in piecesNear(q, 1, 0)) {
          if (c.piece.kind != CavePieceKind.shaft) continue;
          if (c.piece.evaluate(q.$1, q.$2, q.$3).distance <
              CaveRamp.radius + 1.5) {
            overShaft = true;
            break;
          }
        }
      }
      if (overShaft) {
        mouthMiss['pozo'] = (mouthMiss['pozo'] ?? 0) + 1;
        continue;
      }
      final ramp = CaveRamp(geology, start, b.heading, b.up, len, id: id++);
      final n = math.max(1, (len / CavePiece.boundStep).ceil());
      const reach = CaveRamp.radius + facetMargin;
      pieces.add(CavePiece(CavePieceKind.ramp, ramp.evaluate,
          base: ramp.evaluateBase,
          facets: ramp.facets,
          axis: [for (var i = 0; i <= n; i++) _add(start, _scale(ramp.dir, len * i / n))],
          up: b.up,
          probes: [for (var t = 0.0; t <= len; t += 1) _add(start, _scale(ramp.dir, t))],
          lateral: reach,
          above: reach,
          below: reach));
      mouths.add(b.site);
    }
  }

  /// La bajada desde [start] con rumbo [h]: su largo (ya con
  /// [CaveRamp.overshoot]) y el sitio de la boca (en la esfera del mar, en
  /// medio del tramo que pasa el techo de las cuevas), o null si no sirve.
  ({double length, (double, double, double) site})? _mouthFrom(
      (double, double, double) start,
      (double, double, double) h,
      (double, double, double) upv,
      double Function(double x, double y, double z) ground) {
    const sl = CaveRamp.slopeDeg * math.pi / 180;
    final d = _add(_scale(h, math.cos(sl)), _scale(upv, math.sin(sl)));
    double? exit, shallow;
    for (var t = 0.0; t <= CaveRamp.maxLength; t += 1) {
      final q = _add(start, _scale(d, t));
      final r = math.sqrt(_dot(q, q));
      final gr = ground(q.$1 / r, q.$2 / r, q.$3 / r);
      // Bajo el agua no sale (se corta antes de seguir; el suelo bajo
      // seco puede pasar por encima hasta subir).
      if (gr <= geology.sea + 0.5) {
        mouthMiss['bajo'] = (mouthMiss['bajo'] ?? 0) + 1;
        return null;
      }
      final depth = gr - r;
      // Desde acá el campo se lee solo junto a la boca (el techo v3).
      if (shallow == null && depth < mouthCeiling) shallow = t;
      if (depth < -0.3) {
        exit = t;
        break;
      }
    }
    if (exit == null || shallow == null) {
      mouthMiss['largo'] = (mouthMiss['largo'] ?? 0) + 1;
      return null;
    }
    // Ese tramo cabe en el disco de la boca.
    final a = _add(start, _scale(d, shallow)), e = _add(start, _scale(d, exit));
    if (_dist(a, e) > 2 * mouthSpan) {
      mouthMiss['tendida'] = (mouthMiss['tendida'] ?? 0) + 1;
      return null;
    }
    final m = _unit(_scale(_add(a, e), 0.5));
    final ua = _unit(a), ue = _unit(e);
    final sea = geology.sea;
    if (ground(m.$1, m.$2, m.$3) < sea + mouthGround ||
        ground(ua.$1, ua.$2, ua.$3) < sea + mouthGround ||
        ground(ue.$1, ue.$2, ue.$3) < sea + mouthGround) {
      mouthMiss['bajo'] = (mouthMiss['bajo'] ?? 0) + 1;
      return null;
    }
    if (!_inside(m, upv)) {
      mouthMiss['borde'] = (mouthMiss['borde'] ?? 0) + 1;
      return null;
    }
    return (length: exit + CaveRamp.overshoot, site: _scale(m, sea));
  }

  /// Si el sitio de dirección [m] queda a ≥ [mouthInset] u del borde de
  /// esta región.
  bool _inside((double, double, double) m, (double, double, double) up) {
    final ref = up.$3.abs() < 0.9 ? (0.0, 0.0, 1.0) : (1.0, 0.0, 0.0);
    final e1 = _unit(_cross(up, ref));
    final e2 = _cross(up, e1);
    final k = mouthInset / geology.sea;
    for (final o in [e1, e2, _scale(e1, -1), _scale(e2, -1)]) {
      final q = _add(m, _scale(o, k));
      final f = VoxelGrid.faceUv(Vector3(q.$1, q.$2, q.$3).normalized());
      int cell(double u) =>
          ((u + 1) / 2 * regions).floor().clamp(0, regions - 1);
      if (f.face != region.$1 || cell(f.u) != region.$2 || cell(f.v) != region.$3) {
        return false;
      }
    }
    return true;
  }

  /// Los sitios de las bocas (en la esfera del mar, como las entradas de
  /// v2: `CaveField.entrancesNear`).
  final mouths = <(double, double, double)>[];

  /// Por qué no salió cada boca probada (para medir).
  static final mouthMiss = <String, int>{};

  static const maxMouths = 2, mouthSpacing = 60.0;

  /// Hasta dónde baja el arranque de una bajada a buscar el piso (u).
  static const maxRampDrop = 6.0;
  static const mouthGround = 8.0, mouthInset = 14.0, mouthSides = 4;

  /// El techo de las cuevas v3 (`CaveWorldV3.top`) y la mitad del tramo
  /// que puede pasarlo (u): con el radio del pasillo y 1 u de margen
  /// queda en el disco de la boca (`CaveWorldV3.mouthRadius`, 18 u).
  static const mouthCeiling = 9.0, mouthSpan = 15.0;

  /// Los pozos (§4): entre cada par de niveles, en los cruces en planta
  /// de una galería de abajo con una de arriba (a ≤ [shaftReach] u en el
  /// horizonte), hasta [shaftsPerPair], separados ≥ [shaftSpacing] u.
  void _addShafts((double, double, double) up, int id) {
    final levels = {for (final p in pieces) ?p.level}.toList()..sort();
    final galleries = [for (final p in pieces) if (p.gallery != null) p];
    for (var i = 0; i + 1 < levels.length; i++) {
      final lower = [for (final p in galleries) if (p.level == levels[i]) p];
      final upper = [
        for (final p in galleries) if (p.level == levels[i + 1]) p,
      ];
      final found = <({(double, double, double) at, double gap, PhreaticGallery lo, PhreaticGallery hi, double aLo, double aHi})>[];
      for (final l in lower) {
        final gl = l.gallery!;
        for (final u in upper) {
          final gu = u.gallery!;
          var best = (gap: double.infinity, at: (0.0, 0.0, 0.0), a: 0.0, b: 0.0);
          // Pasos de 2 u por la de abajo contra pasos de 2 u por la de
          // arriba, en el horizonte.
          for (var a = -gl.length / 2 + 6; a <= gl.length / 2 - 6; a += 2) {
            final p = gl.pointAt(a, gl.meanderAt(a), 0);
            for (var b = -gu.length / 2 + 6; b <= gu.length / 2 - 6; b += 2) {
              final q = gu.pointAt(b, gu.meanderAt(b), 0);
              final d = (q.$1 - p.$1, q.$2 - p.$2, q.$3 - p.$3);
              final v = _dot(d, up);
              final hx = d.$1 - up.$1 * v,
                  hy = d.$2 - up.$2 * v,
                  hz = d.$3 - up.$3 * v;
              final gap = math.sqrt(hx * hx + hy * hy + hz * hz);
              if (gap < best.gap) best = (gap: gap, at: p, a: a, b: b);
            }
          }
          if (best.gap <= shaftReach) {
            found.add((at: best.at, gap: best.gap, lo: gl, hi: gu, aLo: best.a, aHi: best.b));
          }
        }
      }
      found.sort((x, y) => x.gap.compareTo(y.gap));
      final placed = <(double, double, double)>[];
      final shafts = <CavePiece>[], links = <CavePiece>[];
      for (final f in found) {
        if (placed.length >= shaftsPerPair) break;
        if (placed.any((p) => _dist(p, f.at) < shaftSpacing)) continue;
        placed.add(f.at);
        // Del techo de abajo (un poco adentro del aire) al aire de arriba
        // (1 u bajo su techo).
        final s = CaveShaft(geology, f.at, _unit(f.at), f.lo.ceiling - 0.5,
            f.hi.ceiling - 1, id: id++);
        final upAt = _unit(f.at);
        final rise = (f.hi.ceiling - f.lo.ceiling) + 1;
        shafts.add(CavePiece(CavePieceKind.shaft, s.evaluate,
            base: s.evaluateBase,
            facets: s.facets,
            axis: [f.at, _add(f.at, _scale(upAt, rise))],
            up: upAt,
            probes: [
              for (var t = 0.0; t <= rise; t += 1) _add(f.at, _scale(upAt, t - 0.6)),
            ],
            lateral: s.reach + facetMargin,
            above: facetMargin,
            below: facetMargin));
        // Junto al pozo, la bajada entre los dos niveles: quien cae por el
        // pozo vuelve a subir caminando (§7).
        final link = _levelRamp(f.lo, f.hi, f.aLo, id + 32);
        if (link != null) links.add(link);
      }
      // Si ningún pozo de este par la tuvo, otra galería de abajo hacia
      // otra de arriba: entre dos niveles con pozo siempre hay por dónde
      // volver a subir.
      if (shafts.isNotEmpty && links.isEmpty) {
        search:
        for (final l in lower) {
          for (final u in upper) {
            final link = _levelRamp(l.gallery!, u.gallery!, 0, id + 48);
            if (link != null) {
              links.add(link);
              break search;
            }
          }
        }
      }
      // Un pozo sin bajada entre sus niveles es una trampa (no se sube
      // caminando): no va.
      if (links.isEmpty) {
        shaftsDropped += shafts.length;
        continue;
      }
      pieces
        ..addAll(shafts)
        ..addAll(links);
      levelRamps += links.length;
    }
  }

  /// Bajadas entre niveles armadas (una por pozo, si cabe) y pozos que
  /// no fueron por no tener ninguna.
  int levelRamps = 0, shaftsDropped = 0;

  /// La bajada recta de [CaveRamp.slopeDeg]° del piso de [lo] al piso de
  /// [hi], cerca de donde se cruzan en planta ([aLo] en la de abajo).
  ///
  /// Sale **de costado**, desde la pared de [lo] (de frente o girada
  /// hasta 60°, [rampTurns]): así su piso es roca desde el arranque. Una que
  /// siguiera a lo largo de [lo] tendría aire bajo su piso (el de la
  /// galería) y quedaba como una ranura en el techo, 4 u sobre los pies.
  /// Arriba llega al piso de [hi], a ≤ 30 % del ancho de su eje. Se
  /// busca por toda [lo], desde el pozo hacia las puntas; de las que
  /// entran, la que arranca más cerca del pozo. Null si ninguna.
  CavePiece? _levelRamp(
      PhreaticGallery lo, PhreaticGallery hi, double aLo, int id) {
    const sl = CaveRamp.slopeDeg * math.pi / 180;
    ({(double, double, double) start, (double, double, double) heading,
      (double, double, double) up, double len, double score})? best;
    // Las salidas: de costado (desde la pared, a lo largo de [lo]) y por
    // las dos puntas (a lo largo, hacia afuera, como las bajadas de las
    // bocas).
    final tipA = lo.length / 2 - tipInset;
    final exits = <({double a, double sgn, bool tip})>[
      for (var da = 0.0; da <= lo.length; da += 2)
        for (final a in {aLo + da, aLo - da})
          if (a.abs() <= lo.length / 2 - rampMargin)
            for (final sgn in const [1.0, -1.0]) (a: a, sgn: sgn, tip: false),
      (a: tipA, sgn: 1.0, tip: true),
      (a: -tipA, sgn: -1.0, tip: true),
    ];
    for (final x in exits) {
      final a = x.a, sgn = x.sgn, da = (a - aLo).abs();
      // Ya hay una más cerca del pozo que todo lo que queda (las de
      // costado van de cerca a lejos).
      if (best != null && !x.tip && best.score < da) continue;
      {
        final w = 0.5 * lo.widthAt(a + lo.length / 2);
        {
          final c = lo.onCurve(a, 0, lo.floorAt(a));
          final floor = lo.pointAt(a, lo.meanderAt(a), lo.floorAt(a));
          final upB = _unit(floor);
          // La dirección de salida, horizontal: de costado, o la tangente
          // hacia afuera en una punta.
          var side = _scale(x.tip ? c.tangent : c.side, sgn);
          side = _unit(_sub(side, _scale(upB, _dot(side, upB))));
          final fwd = _unit(_cross(upB, side));
          final wall = x.tip ? floor : _add(floor, _scale(side, 0.8 * w));
          for (final turn in rampTurns) {
            final heading = _add(_scale(side, math.cos(turn)), _scale(fwd, math.sin(turn)));
            // La subida: hasta el piso de [hi] sobre la punta (3 vueltas).
            var rise = (hi.ceiling - lo.ceiling).abs();
            (double, double, double)? top;
            for (var it = 0; it < 3; it++) {
              final run = rise / math.tan(sl);
              final e = _add(_add(wall, _scale(heading, run)), _scale(upB, rise));
              // Descarte barato (sin el Newton): lejos del eje de [hi] en
              // planta o pasada su punta.
              final l0 = hi.plan(e.$1, e.$2, e.$3);
              if (l0.a.abs() > hi.length / 2 ||
                  (l0.b - hi.meanderAt(l0.a)).abs() > hi.baseWidth * 1.5) {
                top = null;
                break;
              }
              final at = hi.coords(e.$1, e.$2, e.$3);
              final x = at.nearest.along;
              if (x.abs() > hi.length / 2 - rampMargin ||
                  at.nearest.lateral.abs() > 0.3 * hi.widthAt(x + hi.length / 2)) {
                top = null;
                break;
              }
              // Cuánto le falta (o sobra) para el piso de [hi].
              rise += hi.floorAt(x) - at.t;
              top = e;
            }
            if (top == null || rise < 4) continue;
            final score = da + 0.5 * turn.abs();
            if (best != null && best.score <= score) continue;
            best = (
              start: _add(wall, _scale(upB, CaveRamp.floorBelow)),
              heading: heading,
              up: upB,
              len: rise / math.sin(sl) + levelOvershoot,
              score: score,
            );
          }
        }
      }
    }
    if (best == null) return null;
    final end = _add(best.start, _scale(best.heading, best.len));
    if (!_inside(_unit(best.start), best.up) || !_inside(_unit(end), best.up)) {
      return null;
    }
    final ramp = CaveRamp(geology, best.start, best.heading, best.up, best.len, id: id);
    final n = math.max(1, (best.len / CavePiece.boundStep).ceil());
    const reach = CaveRamp.radius + facetMargin;
    return CavePiece(CavePieceKind.ramp, ramp.evaluate,
        base: ramp.evaluateBase,
        facets: ramp.facets,
        axis: [
          for (var i = 0; i <= n; i++)
            _add(best.start, _scale(ramp.dir, best.len * i / n)),
        ],
        up: best.up,
        probes: [
          for (var t = 0.0; t <= best.len; t += 1)
            _add(best.start, _scale(ramp.dir, t)),
        ],
        lateral: reach,
        above: reach,
        below: reach);
  }

  /// Los giros respecto del costado de la galería de abajo (rad, hasta
  /// 60°: más, el piso sale de la pared muy arriba).
  static const rampTurns = [0.0, 0.26, -0.26, 0.52, -0.52, 0.79, -0.79, 1.05, -1.05];

  /// Cuánto lejos de la punta de la galería de abajo arranca la bajada
  /// entre niveles, y cuánto sigue pasado el piso de arriba (u).
  static const rampMargin = 4.0, levelOvershoot = 1.5;

  /// Cuánto adentro de la punta de la galería de abajo arranca una
  /// bajada por la punta (u).
  static const tipInset = 1.5;

  /// Hasta dónde se busca el cruce en planta, cuántos pozos por par de
  /// niveles y cuánto se separan (u).
  static const shaftReach = 3.0, shaftsPerPair = 2, shaftSpacing = 40.0;

  static double _dist((double, double, double) a, (double, double, double) b) {
    final dx = a.$1 - b.$1, dy = a.$2 - b.$2, dz = a.$3 - b.$3;
    return math.sqrt(dx * dx + dy * dy + dz * dz);
  }

  /// Regiones por lado de cada cara (las de v2).
  static const regions = 48;

  /// Cuánto gira cada cruzada (°, a cada lado).
  static const crossJitter = 12.0;

  /// El ángulo mínimo entre la cruzada y la principal (°).
  static const minCrossing = 55.0;

  /// Hondura de cada nivel bajo el suelo del centro (u).
  static const levelDepths = [24.0, 42.0, 60.0];

  /// La galería no puede pasar a menos de esto bajo el suelo (u) ni más
  /// hondo que [maxDepth]: la sacan las bocas (§5), no el azar.
  static const minCover = 12.0, maxDepth = 80.0;

  final CaveGeology geology;
  final (int, int, int) region;
  final pieces = <CavePiece>[];

  /// Las galerías que no entraron y las acortadas (por la hondura), para
  /// el informe.
  int dropped = 0, shortened = 0;

  /// Más corta que esto, una galería no vale (u).
  static const minLength = 40.0;

  void _addGallery(
      (double, double, double) o,
      double length,
      int id,
      (double, double, double)? heading,
      CavePieceKind kind,
      double Function(double x, double y, double z) ground) {
    // La hondura del techo en todo el eje: donde se sale de
    // [minCover]–[maxDepth], se acorta desde ese lado (queda el tramo del
    // medio que entra), o se saca si queda menos de [minLength].
    var gal = PhreaticGallery(geology, o.$1, o.$2, o.$3,
        length: length, id: id, direction: heading);
    bool ok(double a) {
      final p = gal.pointAt(a, gal.meanderAt(a), 0);
      final r = math.sqrt(_dot(p, p));
      final gr = ground(p.$1 / r, p.$2 / r, p.$3 / r);
      return gr - r >= minCover && gr - r <= maxDepth;
    }

    if (!ok(0)) {
      dropped++;
      return;
    }
    var lo = 0.0, hi = 0.0;
    while (hi < length / 2 && ok(hi + 3)) {
      hi += 3;
    }
    while (lo > -length / 2 && ok(lo - 3)) {
      lo -= 3;
    }
    if (hi - lo < length - 6) {
      if (hi - lo < minLength) {
        dropped++;
        return;
      }
      // El medio del tramo que entra, corrido sobre el eje.
      final m = gal.pointAt((lo + hi) / 2, gal.meanderAt((lo + hi) / 2), 0);
      final c = gal.pointAt(0, 0, 0);
      final shifted = (o.$1 + m.$1 - c.$1, o.$2 + m.$2 - c.$2, o.$3 + m.$3 - c.$3);
      gal = PhreaticGallery(geology, shifted.$1, shifted.$2, shifted.$3,
          length: hi - lo, id: id, direction: heading);
      shortened++;
    }
    // El alcance: medio ancho (con el 25 % que cambia y la erosión de
    // las láminas), el alto del tubo y el margen de las facetas.
    final lat = 0.5 * gal.baseWidth * 1.25 + facetMargin;
    final below = 0.75 * gal.ratio * gal.baseWidth * 1.25 + facetMargin;
    switch (kind) {
      case CavePieceKind.phreatic:
        pieces.add(CavePiece.ofGallery(kind, gal, gal.evaluate,
            base: gal.evaluateBase,
            facets: gal.facets,
            lateral: lat,
            above: facetMargin,
            below: below));
      case CavePieceKind.keyhole:
        final canyon = VadoseCanyon(gal, id: id);
        final k = KeyholeCave(gal, canyon);
        pieces.add(CavePiece.ofGallery(kind, gal, k.evaluate,
            base: k.evaluateBase,
            facets: k.facets,
            lateral: lat + canyon.amplitude + canyon.halfWidth,
            above: facetMargin,
            below: below + canyon.depth + 1));
      case CavePieceKind.room:
        final room = CollapseRoom(gal, id: id);
        final c = CollapseCave(gal, room);
        final rc = gal.pointAt(room.center.$1, room.center.$2, 0);
        pieces.add(CavePiece.ofGallery(kind, gal, c.evaluate,
            base: c.evaluateBase,
            facets: c.facets,
            lateral: lat,
            above: facetMargin,
            below: below,
            sphere: (c: rc, r: roomReach)));
      case CavePieceKind.shaft || CavePieceKind.ramp:
        throw ArgumentError('un pozo o una bajada no es una galería');
    }
  }

  /// Lo que las facetas y los bloques pueden correr la pared (u).
  static const facetMargin = 2.5;

  /// El radio de la esfera que cubre una sala (techo escalonado, planta
  /// de hasta ~16 u de lado y el cono).
  static const roomReach = 18.0;

  /// Los pares de piezas cuyo aire se junta (un punto del eje de una, a
  /// 1 u bajo el techo, en el aire de la otra), cuántas piezas quedan
  /// unidas en el grupo más grande, los grupos sueltos y los niveles
  /// (techos distintos).
  ({int junctions, int joined, int groups, int levels}) connectivity() {
    final n = pieces.length;
    final parent = List<int>.generate(n, (i) => i);
    int root(int i) => parent[i] == i ? i : parent[i] = root(parent[i]);
    var junctions = 0;
    for (var i = 0; i < n; i++) {
      for (var j = i + 1; j < n; j++) {
        var met = false;
        for (final (x, y) in [(i, j), (j, i)]) {
          for (final p in pieces[x].probes) {
            if (met) break;
            if (pieces[y].boundDistance(p.$1, p.$2, p.$3) > 0) continue;
            met = pieces[y].base(p.$1, p.$2, p.$3).distance < 0;
          }
        }
        if (met) {
          junctions++;
          parent[root(i)] = root(j);
        }
      }
    }
    final size = <int, int>{};
    for (var i = 0; i < n; i++) {
      size[root(i)] = (size[root(i)] ?? 0) + 1;
    }
    return (
      junctions: junctions,
      joined: size.values.fold(0, math.max),
      groups: size.length,
      levels: {for (final p in pieces) ?p.level}.length,
    );
  }

  var _order = <int>[];
  var _bound = <double>[];

  /// Lejos de toda pieza: roca a esta distancia o más.
  static const far = 8.0;

  /// El SDF de la red en (x, y, z) entre [among] (por defecto todas), con
  /// las piezas cuya cápsula queda más lejos que la mejor descartadas.
  ({double distance, GallerySurface surface}) evaluate(
      double x, double y, double z,
      {List<CaveCandidate>? among}) {
    // De la cápsula más cercana a la más lejana: la pieza en cuyo aire
    // está el punto va primero, y su distancia descarta a las demás.
    final list = among ??
        [for (final p in pieces) (piece: p, from: 0, to: p.axis.length - 1)];
    final n = list.length;
    if (_order.length < n) {
      _order = List.filled(n * 2, 0);
      _bound = List.filled(n * 2, 0.0);
    }
    var m = 0;
    for (var i = 0; i < n; i++) {
      final c = list[i];
      final b = c.piece.boundDistance(x, y, z, c.from, c.to);
      if (b >= far) continue;
      var k = m++;
      while (k > 0 && _bound[k - 1] > b) {
        _bound[k] = _bound[k - 1];
        _order[k] = _order[k - 1];
        k--;
      }
      _bound[k] = b;
      _order[k] = i;
    }
    var best = (distance: far, surface: GallerySurface.wall);
    for (var k = 0; k < m; k++) {
      // La cota (0 adentro del alcance) solo descarta lo que no puede
      // ganar: con el punto en el aire de otra pieza, una cuyo alcance lo
      // toca puede dar más aire (en un cruce el mínimo es la unión).
      if (_bound[k] > 0 && _bound[k] >= best.distance) break;
      final e = list[_order[k]].piece.evaluate(x, y, z);
      if (e.distance < best.distance) best = e;
    }
    return best;
  }

  /// Las piezas cuyo alcance queda a menos de [margin] de la caja de
  /// centro [c] y semilado [half], con los tramos del eje que la tocan.
  /// Con [margin] ≥ [far] la cota sigue segura: un tramo que no entra
  /// queda a más de [far] de todo punto de la caja, donde no cuenta.
  /// [c] recortada a los tramos que llegan a menos de [half]·√3 +
  /// [margin] de (x, y, z) (null si ninguno): la cota de cada punto de un
  /// ladrillo mira 2–3 tramos en vez de los del trozo entero.
  static CaveCandidate? narrow(CaveCandidate c, double x, double y, double z,
      double half,
      [double margin = far]) {
    final r = half * math.sqrt(3) + margin;
    final p = c.piece;
    var from = -1, to = -1;
    for (var i = c.from; i < c.to; i++) {
      if (p.boundDistance(x, y, z, i, i + 1) < r) {
        if (from < 0) from = i;
        to = i + 1;
      }
    }
    final sp = p.sphere;
    final inSphere = sp != null &&
        c.from <= 0 &&
        math.sqrt((x - sp.c.$1) * (x - sp.c.$1) +
                    (y - sp.c.$2) * (y - sp.c.$2) +
                    (z - sp.c.$3) * (z - sp.c.$3)) -
                sp.r <
            r;
    if (from < 0 && !inSphere) return null;
    return (piece: p, from: inSphere ? 0 : from, to: from < 0 ? 1 : to);
  }

  List<CaveCandidate> piecesNear((double, double, double) c, double half,
      [double margin = far]) {
    final r = half * math.sqrt(3) + margin;
    final out = <CaveCandidate>[];
    for (final p in pieces) {
      var from = -1, to = -1;
      for (var i = 0; i + 1 < p.axis.length; i++) {
        if (p.boundDistance(c.$1, c.$2, c.$3, i, i + 1) < r) {
          if (from < 0) from = i;
          to = i + 1;
        }
      }
      final sp = p.sphere;
      final inSphere = sp != null &&
          math.sqrt(math.pow(c.$1 - sp.c.$1, 2) +
                      math.pow(c.$2 - sp.c.$2, 2) +
                      math.pow(c.$3 - sp.c.$3, 2)) -
                  sp.r <
              r;
      if (from < 0 && !inSphere) continue;
      // Con la esfera, from = 0 la incluye en boundDistance (un tramo de
      // más no cambia la cota: es un mínimo).
      out.add((
        piece: p,
        from: inSphere ? 0 : from,
        to: from < 0 ? 1 : to,
      ));
    }
    return out;
  }

  static double _dot((double, double, double) a, (double, double, double) b) =>
      a.$1 * b.$1 + a.$2 * b.$2 + a.$3 * b.$3;
  static (double, double, double) _sub((double, double, double) a, (double, double, double) b) =>
      (a.$1 - b.$1, a.$2 - b.$2, a.$3 - b.$3);
  static (double, double, double) _add(
          (double, double, double) a, (double, double, double) b) =>
      (a.$1 + b.$1, a.$2 + b.$2, a.$3 + b.$3);
  static (double, double, double) _scale((double, double, double) a, double k) =>
      (a.$1 * k, a.$2 * k, a.$3 * k);
  static (double, double, double) _cross(
          (double, double, double) a, (double, double, double) b) =>
      (
        a.$2 * b.$3 - a.$3 * b.$2,
        a.$3 * b.$1 - a.$1 * b.$3,
        a.$1 * b.$2 - a.$2 * b.$1,
      );
  static (double, double, double) _unit((double, double, double) a) {
    final l = math.sqrt(_dot(a, a));
    return (a.$1 / l, a.$2 / l, a.$3 / l);
  }
}
