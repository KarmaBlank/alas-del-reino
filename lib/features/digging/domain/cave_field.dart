import 'dart:math' as math;
import 'dart:typed_data';

import 'package:flutter_scene/noise.dart';
import 'package:vector_math/vector_math.dart';

import '../../planet/domain/terrain_lod.dart' show cubeFaces;
import 'cave_world_v3.dart';
import 'rock_shape.dart';
import 'voxel_grid.dart';

/// Lo que mide una vuelta de uv del agua de las cuevas (u): la de un lago
/// de 30 u de radio (`lake.fmat` lleva los rizos por el disco entero).
const caveWaterSpan = 60.0;

/// Las cuevas v2 (`cuevas_v2.md` §3): queso, espagueti y fideos como un
/// campo 3D que sale solo de la semilla. Dart puro: lo mismo en el hilo
/// del juego y en los isolates.
///
/// [air] > 0 es hueco (en u, aproximadamente la distancia a la roca); la
/// densidad del suelo queda `min(suelo − |p|, −air)` y después se aplican
/// las operaciones del jugador.
///
/// El ruido se evalúa en los vértices de una rejilla cartesiana global de
/// [step] u y se mezcla con un B-spline cuadrático: la mezcla *es* la
/// definición (la malla, la física y las pruebas leen el mismo campo).
class CaveField {
  CaveField(this.seed, this.sea) {
    FastNoiseLite n(int k, double wavelength, {int octaves = 1}) =>
        FastNoiseLite(seed: seed * 131 + 7919 * k)
          ..noiseType = NoiseType.openSimplex2
          ..fractalType = octaves > 1 ? FractalType.fbm : FractalType.none
          ..octaves = octaves
          ..frequency = 1 / wavelength;
    _cheese = n(1, cheeseWave, octaves: 2);
    _region = n(2, regionWave);
    _spA = n(3, spaghettiWave);
    _spB = n(4, spaghettiWave);
    _spW = n(5, 60);
    _noA = n(6, noodleWave);
    _noB = n(7, noodleWave);
    _noGate = n(8, 90);
    _rough = n(9, roughWave);
    _layer = n(10, layerWave);
    _pillar = n(11, pillarWave);
    _pillarGate = n(12, 110);
    _warpX = n(13, warpWave);
    _warpY = n(14, warpWave);
    _warpZ = n(15, warpWave);
    _entrance = n(16, entranceWave);
  }

  /// El de esta semilla y este mar (uno por isolate).
  static CaveField of(int seed, double sea) {
    final c = _last;
    if (c != null && c.seed == seed && c.sea == sea) return c;
    return _last = CaveField(seed, sea);
  }

  static CaveField? _last;

  final int seed;

  /// Las cuevas v3 (`cuevas_v3.md` §6.1, paso 3, `ALAS_CUEVAS_V3=1`): si
  /// está, reemplaza al ruido de v2 en todo lo que lee el campo ([air],
  /// [airCoarse], [density], el techo y las entradas). Los acuíferos
  /// siguen (§9), sin los diques de v2 (cortaban las galerías con
  /// paredes planas).
  CaveWorldV3? v3;

  /// El techo de las cuevas (u bajo el suelo natural) para decidir dónde
  /// mirar: [top] en v2, [CaveWorldV3.top] en v3.
  double get ceiling => v3 != null ? CaveWorldV3.top : top;

  /// El fondo de las cuevas (u bajo el suelo natural).
  double get floorDepth => v3 != null ? CaveWorldV3.bottom : bottom;

  /// [inLayer] con el techo de este campo.
  bool inCaveLayer(double depth) => depth > ceiling - 2;

  /// Hasta dónde (u, en la esfera del mar) abre el suelo una boca: el
  /// disco de [entrancesNear] y de las ventanas del picado.
  double get mouthRadius =>
      v3 != null ? CaveWorldV3.mouthRadius : entranceRadius;

  /// Radio del nivel del mar (u).
  final double sea;

  // ── Forma (§2, §3) ─────────────────────────────────────────────────

  /// La rejilla de muestras (u).
  static const step = 0.6;

  /// Las cuevas empiezan a [top] u bajo el suelo natural (fundido hasta
  /// [topFull]) y se cierran antes de la roca dura ([bottomFull] a
  /// [bottom]).
  static const top = 14.0, topFull = 20.0, bottomFull = 74.0, bottom = 80.0;

  /// Ondas (u) del queso, de la zona que cambia su umbral, del espagueti y
  /// de los fideos.
  static const cheeseWave = 56.0, regionWave = 300.0;
  static const spaghettiWave = 40.0, noodleWave = 14.0;

  /// Aplastado vertical: la frecuencia radial se multiplica por esto. El
  /// queso, parejo (v2.1: cavernas de hasta 25–30 u de alto; lo de «más
  /// anchas que altas» lo dan las capas); el espagueti, más ancho que alto.
  static const cheeseSquash = 1.0, spaghettiSquash = 1.3;

  /// Las capas (`cuevas_v2.md` §3, v2.1): un ruido de onda [layerWave] en
  /// el plano y [layerWave] / [layerSquash] en la vertical; el queso pierde
  /// `layerAmp · capa²` u de hueco. Donde la capa pasa por 0 (hojas casi
  /// horizontales) el queso queda entero: salones anchos, con piso y techo,
  /// en vez de burbujas.
  static const layerWave = 70.0, layerSquash = 4.0, layerAmp = 28.0;

  /// Pilares: un ruido fino en el plano ([pillarWave]) y largo en la
  /// vertical (× [pillarSquash] de frecuencia) vuelve a poner roca en el
  /// queso donde pasa [pillarCut], solo en las zonas de un ruido lento.
  static const pillarWave = 9.0, pillarSquash = 0.22, pillarCut = 0.42;

  /// Deformación del dominio (domain warp) del queso y del espagueti: las
  /// coordenadas se corren hasta [warpAmp] u con un ruido de onda
  /// [warpWave]; así no se lee «ruido».
  static const warpWave = 34.0, warpAmp = 4.5;

  /// Gradiente medio del ruido de una octava (y de dos) a frecuencia 1:
  /// para pasar el valor a «u de distancia» (medido, `cave_field_test`).
  static const _grad1 = 2.87, _grad2 = 2.7;

  /// Umbral del queso: hueco donde el ruido pasa `cheeseCut − 0,10·zona`.
  static const cheeseCut = 0.12, regionShift = 0.10;

  /// Grosor del espagueti y de los fideos (en valor de ruido): el
  /// espagueti, de 3 a 6 u de ancho (v2.1).
  static const spaghettiWidth = 0.165, noodleWidth = 0.11;

  /// Lo más hueco que cuenta [air] (u): más adentro no importa.
  static const maxAir = 6.0;

  /// Aspereza de la roca: un ruido corto que corre la pared hasta
  /// [roughAmp] u. Sin él un espagueti era un tubo perfecto y, con las
  /// caras planas de la malla, se leía con anillos (`cuevas_v2.md` §7).
  static const roughWave = 3.5, roughAmp = 0.4;

  late final FastNoiseLite _cheese, _region, _spA, _spB, _spW;
  late final FastNoiseLite _noA, _noB, _noGate, _rough;
  late final FastNoiseLite _layer, _pillar, _pillarGate;
  late final FastNoiseLite _warpX, _warpY, _warpZ, _entrance;

  /// Valores crudos por vértice de la rejilla.
  static const raw = 12;

  /// Los [raw] valores crudos en el punto (x, y, z) (un vértice de la
  /// rejilla), en [out] desde [o].
  void sample(double x, double y, double z, Float64List out, int o) {
    final len = math.sqrt(x * x + y * y + z * z);
    final ux = x / len, uy = y / len, uz = z / len;
    final h = len - sea;
    // Coordenadas aplastadas en lo radial: el punto sobre la esfera del mar
    // más la altura escalada (tangencialmente casi igual que el real).
    final rl = sea + h * layerSquash, rp = sea + h * pillarSquash;
    // El queso y el espagueti, en el punto corrido (domain warp).
    final wx = x + warpAmp * _warpX.getNoise3(x, y, z);
    final wy = y + warpAmp * _warpY.getNoise3(x, y, z);
    final wz = z + warpAmp * _warpZ.getNoise3(x, y, z);
    final wl = math.sqrt(wx * wx + wy * wy + wz * wz);
    final vx = wx / wl, vy = wy / wl, vz = wz / wl;
    final wh = wl - sea;
    final rc = sea + wh * cheeseSquash, rs = sea + wh * spaghettiSquash;
    out[o] = _cheese.getNoise3(vx * rc, vy * rc, vz * rc);
    out[o + 1] = _region.getNoise3(x, y, z);
    out[o + 2] = _spA.getNoise3(vx * rs, vy * rs, vz * rs);
    out[o + 3] = _spB.getNoise3(vx * rs, vy * rs, vz * rs);
    out[o + 4] = _spW.getNoise3(x, y, z);
    out[o + 5] = _noA.getNoise3(x, y, z);
    out[o + 6] = _noB.getNoise3(x, y, z);
    out[o + 7] = _noGate.getNoise3(x, y, z);
    out[o + 8] = _rough.getNoise3(x, y, z);
    out[o + 9] = _layer.getNoise3(ux * rl, uy * rl, uz * rl);
    out[o + 10] = _pillar.getNoise3(ux * rp, uy * rp, uz * rp);
    out[o + 11] = _pillarGate.getNoise3(x, y, z);
  }

  /// El hueco (u, > 0 hueco) con los valores crudos [v] (desde [o]) ya
  /// interpolados, a [depth] u bajo el suelo natural que está a [ground]
  /// (un radio).
  double airFrom(Float64List v, int o, double depth, double ground,
      [double t = top]) {
    final mask = _mask(depth, ground, t);
    if (mask <= 0) return -maxAir * 2;
    // Queso, partido en capas y con pilares.
    final cut = cheeseCut - regionShift * v[o + 1];
    final l = v[o + 9];
    var cheese = (v[o] - cut) * (cheeseWave / _grad2) - layerAmp * l * l;
    final pg = v[o + 11];
    if (pg > 0) {
      final pc = pillarCut + 0.35 * (1 - _smooth(0, 0.4, pg));
      cheese = math.min(cheese, (pc - v[o + 10]) * (pillarWave / _grad1));
    }
    // Espagueti.
    final sw = spaghettiWidth * (1 + 0.3 * v[o + 4]);
    final sa = v[o + 2], sb = v[o + 3];
    final spaghetti =
        (sw - math.sqrt(sa * sa + sb * sb)) * (spaghettiWave / _grad1);
    var a = math.max(cheese, spaghetti);
    // Fideos, solo en algunas zonas.
    var noodle = -maxAir * 2;
    final g = v[o + 7];
    if (g > 0.05) {
      final nw = noodleWidth * _smooth(0.05, 0.35, g);
      final na = v[o + 5], nb = v[o + 6];
      noodle = (nw - math.sqrt(na * na + nb * nb)) * (noodleWave / _grad1);
      a = math.max(a, noodle);
    }
    lastTerm = a <= 0
        ? 0
        : a == cheese
            ? 1
            : a == spaghetti
                ? 2
                : 3;
    a = math.min(a + roughAmp * v[o + 8], maxAir);
    return a - (1 - mask) * maxAir * 2;
  }

  /// Qué término mandó en el último [airFrom] (para medir, `cuevas_v2.md`
  /// §11): 0 roca, 1 queso, 2 espagueti, 3 fideos.
  int lastTerm = 0;

  /// 1 donde puede haber cuevas, 0 donde no (la hondura y la costa). [t]:
  /// el techo de las cuevas ahí ([topAt]: más arriba en una entrada).
  double _mask(double depth, double ground, [double t = top]) {
    if (depth <= t || depth >= bottom) return 0;
    final coast = _smooth(sea + 2, sea + 6, ground);
    if (coast <= 0) return 0;
    return coast *
        _smooth(t, t + (topFull - top), depth) *
        (1 - _smooth(bottomFull, bottom, depth));
  }

  static double _smooth(double e0, double e1, double x) {
    // Sin `clamp`: devuelve un `num` y cada llamada dejaba basura
    // (`rendimiento.md` §10.21).
    var t = (x - e0) / (e1 - e0);
    if (t <= 0) {
      t = 0;
    } else if (t > 1) {
      t = 1;
    }
    return t * t * (3 - 2 * t);
  }

  /// Si a [depth] u bajo el suelo natural se está en la capa de las cuevas
  /// de ruido (desde 2 u antes de [top]): ahí el suelo de quien esté (el
  /// viajero o una criatura) se busca en la densidad con las cuevas, haya
  /// o no operaciones en el trozo.
  static bool inLayer(double depth) => depth > top - 2;

  /// Si a [depth] u bajo el suelo (que está a [ground]) puede haber cueva
  /// (con el techo [t], `topAt`).
  bool possible(double depth, double ground, [double t = top]) => v3 != null
      ? depth > CaveWorldV3.top && depth < CaveWorldV3.bottom
      : _mask(depth, ground, t) > 0;

  // ── Entradas (`cuevas_v2.md` §13.7, como Minecraft 1.18) ────────────

  /// Celdas de [entranceCell] u (en la esfera del mar), a lo sumo una
  /// entrada cada una: un punto al azar de la celda donde el ruido de
  /// entradas pasa [entranceCut]. Ahí el techo de las cuevas sube de
  /// [top] a [entranceTop] (sobre el suelo) en un disco de
  /// [entranceRadius] u: el queso o el espagueti que pasa por debajo
  /// rompe la superficie con su propia forma. Sin tubo ni sala.
  static const entranceCell = 90.0, entranceRadius = 11.0;
  static const entranceTop = -6.0, entranceWave = 420.0, entranceCut = 0.2;

  /// Hasta dónde llega el techo bajo de una entrada (de 1 en el medio a 0
  /// en [entranceRadius]): pleno hasta esta parte del radio.
  static const entranceCore = 0.45;

  final Map<int, Vector3?> _sites = {};

  /// La entrada de la celda (ci, cj, ck), o null: su punto sobre la esfera
  /// del mar.
  Vector3? entranceSite(int ci, int cj, int ck) {
    // En v3 las bocas son otras (§5).
    if (v3 != null) return null;
    final key = ((ci + 512) << 20) | ((cj + 512) << 10) | (ck + 512);
    if (_sites.containsKey(key)) return _sites[key];
    Vector3? site;
    var h = (seed * 0x27D4EB2D) ^
        (ci * 0x165667B1) ^
        (cj * 0x61C88647) ^
        (ck * 0x1E3779B1);
    double next() {
      h = ((h ^ (h >> 15)) * 0x2C1B3C6D) & 0x7FFFFFFF;
      h = ((h ^ (h >> 12)) * 0x297A2D39) & 0x7FFFFFFF;
      return (h & 0xFFFFF) / 0x100000;
    }

    final p = Vector3((ci + 0.15 + 0.7 * next()) * entranceCell,
        (cj + 0.15 + 0.7 * next()) * entranceCell,
        (ck + 0.15 + 0.7 * next()) * entranceCell);
    final len = p.length;
    if (len > 1e-6) {
      final q = p * (sea / len);
      // Que el punto sobre la esfera siga en la celda (si no, otra lo
      // tendría también).
      if ((q.x / entranceCell).floor() == ci &&
          (q.y / entranceCell).floor() == cj &&
          (q.z / entranceCell).floor() == ck &&
          _entrance.getNoise3(q.x, q.y, q.z) > entranceCut) {
        site = q;
      }
    }
    if (_sites.length > 4096) _sites.clear();
    return _sites[key] = site;
  }

  /// Las entradas a menos de [range] u (en la esfera del mar) de la
  /// dirección de (x, y, z).
  List<Vector3> entrancesNear(double x, double y, double z,
      [double? range]) {
    // En v3, las bocas de la red de la región del punto (§5.2).
    final w = v3;
    if (w != null) return w.mouthsNear(x, y, z, range ?? mouthRadius);
    range ??= entranceRadius;
    final out = <Vector3>[];
    final len = math.sqrt(x * x + y * y + z * z);
    final k = sea / len;
    final px = x * k, py = y * k, pz = z * k;
    final fx = px / entranceCell, fy = py / entranceCell,
        fz = pz / entranceCell;
    final ci = fx.floor(), cj = fy.floor(), ck = fz.floor();
    final m = range / entranceCell;
    final ax = fx - ci, ay = fy - cj, az = fz - ck;
    final i1 = ax > 1 - m ? 1 : 0, j1 = ay > 1 - m ? 1 : 0;
    final k1 = az > 1 - m ? 1 : 0;
    for (var di = ax < m ? -1 : 0; di <= i1; di++) {
      for (var dj = ay < m ? -1 : 0; dj <= j1; dj++) {
        for (var dk = az < m ? -1 : 0; dk <= k1; dk++) {
          final s = entranceSite(ci + di, cj + dj, ck + dk);
          if (s == null) continue;
          final dx = s.x - px, dy = s.y - py, dz = s.z - pz;
          if (dx * dx + dy * dy + dz * dz < range * range) out.add(s);
        }
      }
    }
    return out;
  }

  /// Las entradas solo abren donde el suelo natural está a esto o más
  /// sobre el mar (u): más abajo, el mar no se descarta bajo tierra
  /// (`water.md` §16) y se veía en el fondo del pozo.
  static const entranceGround = 14.0;

  /// El techo de las cuevas (u bajo el suelo) en la dirección de (x, y, z)
  /// con el suelo natural a [ground]: [top], o más arriba cerca de una
  /// entrada (si el suelo está a [entranceGround] o más sobre el mar).
  double topAt(double x, double y, double z, double ground) {
    final w = v3;
    if (w != null) {
      // Junto a una boca (§5.2) el campo se lee hasta sobre el suelo.
      return w.mouthsNear(x, y, z, CaveWorldV3.mouthRadius).isEmpty
          ? CaveWorldV3.top
          : entranceTop;
    }
    var t = top;
    if (ground < sea + entranceGround) return t;
    final len = math.sqrt(x * x + y * y + z * z);
    final k = sea / len;
    final px = x * k, py = y * k, pz = z * k;
    for (final s in entrancesNear(x, y, z)) {
      final dx = s.x - px, dy = s.y - py, dz = s.z - pz;
      final d = math.sqrt(dx * dx + dy * dy + dz * dz);
      final w =
          1 - _smooth(entranceRadius * entranceCore, entranceRadius, d);
      t = math.min(t, top + (entranceTop - top) * (w * _band(s, ground)));
    }
    return t;
  }

  /// El suelo natural (un radio) en una dirección, para saber a qué altura
  /// está el sitio de cada entrada (lo pone `caveFieldOf`). Sin él, las
  /// entradas abren en toda su columna.
  double Function(double x, double y, double z)? groundAt;

  final Map<Vector3, double> _siteGround = {};

  /// Cuánto (1 a 0) abre la entrada [s] una columna con el suelo a
  /// [ground]: entera a menos de [entranceBand] u de alto de su sitio, nada
  /// a [entranceBandOut] (`cuevas_v2.md` §13.11). En un acantilado, el
  /// disco de [entranceRadius] u abarca toda la pared, y sin esto la boca
  /// la rajaba de arriba abajo.
  double _band(Vector3 s, double ground) {
    final at = groundAt;
    if (at == null) return 1;
    if (_siteGround.length > 4096) _siteGround.clear();
    final g = _siteGround[s] ??= at(s.x, s.y, s.z);
    return 1 - _smooth(entranceBand, entranceBandOut, (ground - g).abs());
  }

  static const entranceBand = 4.0, entranceBandOut = 7.0;

  // ── Un punto (física) ──────────────────────────────────────────────

  final Map<int, Float64List> _cache = {};
  final Float64List _tmp = Float64List(raw);

  static int _key(int i, int j, int k) =>
      ((i + (1 << 16)) << 34) | ((j + (1 << 16)) << 17) | (k + (1 << 16));

  Float64List _corner(int i, int j, int k) {
    final key = _key(i, j, k);
    final hit = _cache[key];
    if (hit != null) return hit;
    if (_cache.length > 50000) _cache.clear();
    final out = Float64List(raw);
    sample(i * step, j * step, k * step, out, 0);
    return _cache[key] = out;
  }

  /// El hueco en (x, y, z) con el suelo natural a [ground] (un radio).
  /// Los valores de la rejilla se mezclan con un B-spline cuadrático (27
  /// vértices): sin los quiebres de la mezcla lineal en cada plano de la
  /// rejilla, que en un túnel se leían como anillos (`cuevas_v2.md` §3).
  double air(double x, double y, double z, double ground) {
    final w = v3;
    if (w != null) return -w.distance(x, y, z);
    final len = math.sqrt(x * x + y * y + z * z);
    final depth = ground - len;
    final tp = depth < topFull ? topAt(x, y, z, ground) : top;
    if (_mask(depth, ground, tp) <= 0) return -maxAir * 2;
    final ws = _w;
    final i = spline(x / step, ws, 0);
    final j = spline(y / step, ws, 3);
    final k = spline(z / step, ws, 6);
    final t = _tmp..fillRange(0, raw, 0);
    for (var c = 0; c < 27; c++) {
      final di = c % 3, dj = (c ~/ 3) % 3, dk = c ~/ 9;
      final w = ws[di] * ws[3 + dj] * ws[6 + dk];
      if (w == 0) continue;
      final v = _corner(i + di - 1, j + dj - 1, k + dk - 1);
      for (var r = 0; r < raw; r++) {
        t[r] += v[r] * w;
      }
    }
    var a = airFrom(t, 0, depth, ground, tp);
    if (RockShape.on && a > 0 && a < RockShape.cavern) {
      // Lo mismo que [CaveLattice.air], bit a bit.
      slope(ws, x / step - i, y / step - j, z / step - k, x / len, y / len,
          z / len);
      for (var c = 0; c < 27; c++) {
        final v = _corner(i + c % 3 - 1, j + (c ~/ 3) % 3 - 1, k + c ~/ 9 - 1);
        final w = _up[c];
        for (var r = 0; r < raw; r++) {
          t[r] += v[r] * w;
        }
      }
      a = rocky(a, airFrom(t, 0, depth, ground, tp), x, y, z);
    }
    return dammed(a, x, y, z, len);
  }

  /// Lo que se suma a cada vértice de la mezcla de [spline] para tener los
  /// valores un paso (0,6 u) más arriba, a primer orden.
  final Float64List _up = Float64List(27);
  Float64List get up => _up;
  final Float64List _dw = Float64List(9);

  void slope(Float64List ws, double fx, double fy, double fz, double ux,
      double uy, double uz) {
    void axis(double f, int o) {
      final t = f + 0.5;
      _dw[o] = t - 1;
      _dw[o + 1] = 1 - 2 * t;
      _dw[o + 2] = t;
    }

    axis(fx, 0);
    axis(fy, 3);
    axis(fz, 6);
    for (var c = 0; c < 27; c++) {
      final a = c % 3, b = 3 + (c ~/ 3) % 3, e = 6 + c ~/ 9;
      _up[c] = ux * _dw[a] * ws[b] * ws[e] +
          uy * ws[a] * _dw[b] * ws[e] +
          uz * ws[a] * ws[b] * _dw[e];
    }
  }

  /// [air] con la roca quebrada ([RockShape]); [above], el hueco 0,6 u más
  /// arriba.
  static double rocky(double air, double above, double x, double y, double z) =>
      air -
      RockShape.cavern * RockShape.wall(air, above) * RockShape.at(x, y, z);

  /// El hueco aproximado en (x, y, z), con el vértice de la rejilla más
  /// cercano (sin el suavizado de 27 ni el caché): para la rejilla de luz
  /// de 2 u (`cuevas_v2.md` §13.1), donde [air] recalculaba 27 vértices
  /// por celda y vaciaba el caché del mallado. Determinista por punto.
  double airCoarse(double x, double y, double z, double ground) {
    final w = v3;
    if (w != null) return -w.distance(x, y, z);
    final len = math.sqrt(x * x + y * y + z * z);
    final depth = ground - len;
    final tp = depth < topFull ? topAt(x, y, z, ground) : top;
    if (_mask(depth, ground, tp) <= 0) return -maxAir * 2;
    final t = _coarse;
    sample((x / step).round() * step, (y / step).round() * step,
        (z / step).round() * step, t, 0);
    return dammed(airFrom(t, 0, depth, ground, tp), x, y, z, len);
  }

  final Float64List _coarse = Float64List(raw);

  // ── Acuíferos (§8) ─────────────────────────────────────────────────

  /// El lado de una celda de acuífero en el plano (u): cada una tiene su
  /// nivel de agua, o ninguno.
  static const aquiferCell = 64.0;

  /// Qué parte de las celdas tiene agua.
  static const aquiferOdds = 0.55;

  /// El nivel, entre [aquiferLow] y [aquiferHigh] u del mar.
  static const aquiferLow = -40.0, aquiferHigh = 25.0;

  /// Sin agua a menos de [aquiferDry] u bajo el suelo (ni en las bocas).
  static const aquiferDry = 16.0;

  /// El dique entre dos celdas de nivel distinto: roca hasta el nivel más
  /// alto en [damWidth] u de cada lado del borde (si no, el agua de la
  /// alta quedaría colgando sobre el hueco de la baja).
  static const damWidth = 1.5;

  /// El lecho de un lago (2026-12-29, «hay agua en el techo»): bajo el
  /// nivel, [lakeDepth] u de agua y [lakeBed] u de roca. El agua se vadea
  /// y nunca queda sobre un túnel; más abajo la cueva sigue, seca.
  static const lakeDepth = 0.35, lakeBed = 2.0;

  /// Hasta dónde, fuera del dique, el aire se recorta a la distancia a él
  /// (u): más allá el hueco del ruido casi nunca pasa de esto.
  static const damReach = 6.0;

  late final int _aquifers = (math.pi / 2 * sea / aquiferCell).round();

  /// El nivel de la celda (i, j) de la cara [face] (un radio), o −∞.
  double _levelOf(int face, int i, int j) {
    if (i < 0 || j < 0 || i >= _aquifers || j >= _aquifers) {
      return double.negativeInfinity;
    }
    var h = (seed * 0x2545F491 ^ face * 0x6C8E9CF5 ^ i * 0x45D9F3B ^
            j * 0x119DE1F3) &
        0x7FFFFFFF;
    h = ((h >> 16) ^ h) * 0x45D9F3B & 0x7FFFFFFF;
    h = ((h >> 16) ^ h) * 0x45D9F3B & 0x7FFFFFFF;
    h = (h >> 16) ^ h;
    final a = (h & 0x7FFF) / 0x7FFF, b = ((h >> 15) & 0x7FFF) / 0x7FFF;
    if (a >= aquiferOdds) return double.negativeInfinity;
    return sea + aquiferLow + (aquiferHigh - aquiferLow) * b;
  }

  double _qx = double.nan, _qy = 0, _qz = 0;
  double _qLevel = 0, _qDam = 0, _qEdge = 0;

  /// El nivel y el dique de la dirección de (x, y, z) (el último se
  /// recuerda: al mallar se pregunta capa por capa en la misma columna).
  void _aquifer(double x, double y, double z, double len) {
    final dx = x / len, dy = y / len, dz = z / len;
    // Con tolerancia: x / |p| cambia en el último bit de capa a capa (dos
    // columnas vecinas difieren en ~1e-5).
    if ((dx - _qx).abs() < 1e-9 &&
        (dy - _qy).abs() < 1e-9 &&
        (dz - _qz).abs() < 1e-9) {
      return;
    }
    _qx = dx;
    _qy = dy;
    _qz = dz;
    final face = VoxelGrid.faceUvInto(_qDir..setValues(dx, dy, dz), _qUv);
    final u = _qUv[0], v = _qUv[1];
    final cu = (u + 1) / 2 * _aquifers, cv = (v + 1) / 2 * _aquifers;
    final i = cu.floor(), j = cv.floor();
    final level = _levelOf(face, i, j);
    _qLevel = level;
    _qDam = double.negativeInfinity;
    // El borde de la celda, en u (aproximado: la celda mide ~aquiferCell).
    final du = (cu - i) * aquiferCell, dv = (cv - j) * aquiferCell;
    // La celda vecina, por la dirección 3D a una celda de distancia: en la
    // arista del cubo cae en la otra cara (antes se pedía un índice fuera
    // de la cara, un nivel inventado, y el dique quedaba de un solo lado:
    // una pared de grosor cero que la cámara y el mallado no veían).
    // Lo que falta para salir de la franja del dique (u): la roca crece
    // desde 0 en su orilla, sin saltos (una pared que aparecía de golpe la
    // cámara la cruzaba al pasar paralela, `cuevas_v2.md` §7).
    _qEdge = double.negativeInfinity;
    _side(damWidth - du, -1, 0, face, u, v, i, j);
    _side(damWidth - (aquiferCell - du), 1, 0, face, u, v, i, j);
    _side(damWidth - dv, 0, -1, face, u, v, i, j);
    _side(damWidth - (aquiferCell - dv), 0, 1, face, u, v, i, j);
  }

  final Vector3 _qDir = Vector3.zero();
  final Float64List _qUv = Float64List(2);

  /// Suma a [_qDam] y [_qEdge] el borde de la celda (i, j) hacia (si, sj),
  /// a [into] u adentro de la franja del dique. Un método y no una función
  /// dentro de [_aquifer]: lo que esa capturaba se guardaba en la memoria
  /// en cada punto (`rendimiento.md` §10.21).
  void _side(double into, int si, int sj, int face, double u, double v, int i,
      int j) {
    // Hasta [damReach] afuera de la franja: ahí el aire se recorta a la
    // distancia a la pared (unión continua, sin escalón en la orilla).
    if (into <= -damReach) return;
    final ni = i + si, nj = j + sj;
    final double other;
    if (ni >= 0 && nj >= 0 && ni < _aquifers && nj < _aquifers) {
      other = _levelOf(face, ni, nj);
    } else {
      final step = 2.0 / _aquifers;
      final c = cubeFaces[face];
      final su = si.toDouble(), sv = sj.toDouble();
      final n = Vector3(
        c.n.x + (u + su * step) * c.a.x + (v + sv * step) * c.b.x,
        c.n.y + (u + su * step) * c.a.y + (v + sv * step) * c.b.y,
        c.n.z + (u + su * step) * c.a.z + (v + sv * step) * c.b.z,
      )..normalize();
      final g = VoxelGrid.faceUv(n);
      other = _levelOf(g.face, ((g.u + 1) / 2 * _aquifers).floor(),
          ((g.v + 1) / 2 * _aquifers).floor());
    }
    if (other != _qLevel) {
      _qDam = math.max(_qDam, math.max(other, _qLevel));
      _qEdge = math.max(_qEdge, into);
    }
  }

  /// El nivel del agua en la dirección de (x, y, z) (un radio; −∞ sin
  /// agua). Hay agua donde hay hueco bajo ese nivel y a más de
  /// [aquiferDry] u bajo el suelo.
  double waterLevel(double x, double y, double z) {
    final len = math.sqrt(x * x + y * y + z * z);
    _aquifer(x, y, z, len);
    return _qLevel;
  }

  /// [air] con el lecho del lago ([lakeDepth]) y el dique del acuífero:
  /// roca bajo su tope (con 0,5 u de
  /// margen) cerca del borde entre dos celdas de nivel distinto.
  double dammed(double air, double x, double y, double z, double len) {
    if (air <= 0) return air;
    _aquifer(x, y, z, len);
    if (_qLevel.isFinite) {
      // El lecho, como distancia con signo (negativa adentro).
      final top = _qLevel - lakeDepth;
      air = math.min(air, math.max(len - top, top - lakeBed - len));
    }
    if (_qEdge == double.negativeInfinity) return air;
    final top = _qDam + 0.5;
    if (len - top >= damReach) return air;
    // La pared como distancia con signo (> 0 adentro): por arriba o por el
    // costado, lo que más cerca quede de salir. El aire nunca pasa de lo
    // que falta para llegar a ella.
    return math.min(air, -math.min(top - len, _qEdge));
  }

  /// El vértice del medio y los 3 pesos del B-spline cuadrático en [f] (en
  /// pasos de la rejilla): vértices medio − 1, medio y medio + 1.
  /// Los pesos quedan en [w] desde [o]: una lista nueva por eje y por punto
  /// era basura que frenaba a todos los hilos (`rendimiento.md` §10.13).
  static int spline(double f, Float64List w, int o) {
    final i = f.round();
    final t = f - i + 0.5;
    final u = 1 - t;
    w[o] = 0.5 * u * u;
    w[o + 1] = 0.5 + t * u;
    w[o + 2] = 0.5 * t * t;
    return i;
  }

  final Float64List _w = Float64List(9);

  /// Si la cueva abrió la superficie en la columna de (x, y, z): hay aire
  /// entre el suelo natural ([ground], un radio) y 1 u por debajo (una
  /// boca de v3, §5.2, o una entrada de ruido de v2, §13.7). Para no
  /// dejar pasto, flores, matas, rocas ni árboles flotando sobre el hoyo.
  ///
  /// Pura y determinista por semilla: no mira lo picado (eso lo lleva la
  /// física aparte). Lejos de toda boca (casi siempre) sale enseguida;
  /// junto a una, tres muestras del campo. En v3, la primera consulta de
  /// una región arma su red (20–60 ms, una vez por isolate).
  bool openAt(double x, double y, double z, double ground) {
    if (entrancesNear(x, y, z).isEmpty) return false;
    final len = math.sqrt(x * x + y * y + z * z);
    for (final s in openDepths) {
      final k = (ground - s) / len;
      if (density(x * k, y * k, z * k, ground) < 0) return true;
    }
    return false;
  }

  /// Las honduras (u bajo el suelo) que mira [openAt].
  static const openDepths = [0.15, 0.5, 1.0];

  /// La densidad del suelo con cuevas en (x, y, z) (> 0 sólido), antes de
  /// las operaciones del jugador.
  double density(double x, double y, double z, double ground) {
    final len = math.sqrt(x * x + y * y + z * z);
    final f = ground - len;
    final w = v3;
    if (w != null) {
      if (f > CaveWorldV3.bottom || f < entranceTop) return f;
      if (f < CaveWorldV3.top && f <= topAt(x, y, z, ground)) return f;
      return math.min(f, w.distance(x, y, z));
    }
    if (f < entranceTop || (f < top && f <= topAt(x, y, z, ground))) {
      return f;
    }
    return math.min(f, -air(x, y, z, ground));
  }
}

/// La rejilla de [CaveField] precalculada en una caja (para mallar en el
/// isolate): los vértices de (i0, j0, k0) a (i0 + ni, …), [CaveField.raw]
/// valores cada uno.
class CaveLattice {
  CaveLattice(this.field, double minX, double minY, double minZ, double maxX,
      double maxY, double maxZ,
      {Float64List Function(int size)? room})
      : i0 = (minX / CaveField.step).round() - 1,
        j0 = (minY / CaveField.step).round() - 1,
        k0 = (minZ / CaveField.step).round() - 1,
        ni = (maxX / CaveField.step).round() - (minX / CaveField.step).round() + 3,
        nj = (maxY / CaveField.step).round() - (minY / CaveField.step).round() + 3,
        nk = (maxZ / CaveField.step).round() - (minZ / CaveField.step).round() + 3 {
    // En v3 no hay rejilla de ruido que precalcular: [air] lee el campo.
    if (field.v3 != null) {
      values = Float64List(0);
      return;
    }
    // [room]: la memoria ya reservada por quien arma muchas seguidas.
    final size = ni * nj * nk * CaveField.raw;
    values = room == null ? Float64List(size) : room(size);
    for (var k = 0; k < nk; k++) {
      for (var j = 0; j < nj; j++) {
        for (var i = 0; i < ni; i++) {
          field.sample((i0 + i) * CaveField.step, (j0 + j) * CaveField.step,
              (k0 + k) * CaveField.step, values, _at(i, j, k));
        }
      }
    }
  }

  final CaveField field;
  final int i0, j0, k0, ni, nj, nk;
  late final Float64List values;
  final Float64List _t = Float64List(CaveField.raw);
  final Float64List _w = Float64List(9);

  int _at(int i, int j, int k) => ((k * nj + j) * ni + i) * CaveField.raw;

  static int _in(int i, int most) => i < 0 ? 0 : (i > most ? most : i);

  /// El hueco en (x, y, z) (dentro de la caja) con el suelo a [ground].
  double air(double x, double y, double z, double ground) {
    final w = field.v3;
    if (w != null) return -w.distance(x, y, z);
    final len = math.sqrt(x * x + y * y + z * z);
    final depth = ground - len;
    final tp =
        depth < CaveField.topFull ? field.topAt(x, y, z, ground) : CaveField.top;
    if (!field.possible(depth, ground, tp)) return -CaveField.maxAir * 2;
    final ws = _w;
    final i = CaveField.spline(x / CaveField.step, ws, 0);
    final j = CaveField.spline(y / CaveField.step, ws, 3);
    final k = CaveField.spline(z / CaveField.step, ws, 6);
    final a = _in(i - 1 - i0, ni - 3),
        b = _in(j - 1 - j0, nj - 3),
        c0 = _in(k - 1 - k0, nk - 3);
    final t = _t..fillRange(0, CaveField.raw, 0);
    final v = values;
    for (var c = 0; c < 27; c++) {
      final di = c % 3, dj = (c ~/ 3) % 3, dk = c ~/ 9;
      final w = ws[di] * ws[3 + dj] * ws[6 + dk];
      if (w == 0) continue;
      final o = _at(a + di, b + dj, c0 + dk);
      for (var r = 0; r < CaveField.raw; r++) {
        t[r] += v[o + r] * w;
      }
    }
    var air = field.airFrom(t, 0, depth, ground, tp);
    if (RockShape.on && air > 0 && air < RockShape.cavern) {
      field.slope(ws, x / CaveField.step - i, y / CaveField.step - j,
          z / CaveField.step - k, x / len, y / len, z / len);
      final up = field.up;
      for (var c = 0; c < 27; c++) {
        final o = _at(a + c % 3, b + (c ~/ 3) % 3, c0 + c ~/ 9);
        final w = up[c];
        for (var r = 0; r < CaveField.raw; r++) {
          t[r] += v[o + r] * w;
        }
      }
      air = CaveField.rocky(
          air, field.airFrom(t, 0, depth, ground, tp), x, y, z);
    }
    return field.dammed(air, x, y, z, len);
  }
}
