import 'dart:math' as math;

/// La capa de irregularidad común de las cuevas v3 (`cuevas_v3.md` §4.3):
/// piezas exactas (o casi) que usan todas las galerías, el cañón y las
/// salas. Todo SDF: negativo en el aire, |∇| ≈ 1.

/// Un serpenteo: suma de senos de costado sobre un eje recto. Analítico, así
/// que el punto más cercano sale exacto por Newton (con estas curvaturas la
/// distancia de primer orden no alcanza).
class Meander {
  Meander(this.waves);

  /// (número de onda, amplitud, fase).
  final List<({double k, double amp, double phase})> waves;

  /// Corrimiento de costado y sus dos derivadas a [a] (más [shift] a lo
  /// largo, para la migración del cañón).
  (double, double, double) eval(double a, [double shift = 0]) {
    var f = 0.0, f1 = 0.0, f2 = 0.0;
    for (final w in waves) {
      final x = w.k * (a + shift) + w.phase;
      final sn = math.sin(x), cs = math.cos(x);
      f += w.amp * sn;
      f1 += w.amp * w.k * cs;
      f2 -= w.amp * w.k * w.k * sn;
    }
    return (f, f1, f2);
  }

  /// La curvatura más grande posible (1/u).
  double get maxCurvature =>
      waves.fold(0.0, (s, w) => s + w.amp * w.k * w.k);

  /// El punto de la curva más cercano a (a, b): su distancia de costado con
  /// signo (+ a la izquierda de la curva) y dónde cae a lo largo. [extra]
  /// suma otra curva (f, f′, f″) a la propia (el cañón sobre la galería).
  /// [start]: desde dónde arranca Newton (por defecto [a]); una curva
  /// parecida ya resuelta ahorra pasos.
  static ({double lateral, double along}) nearest(
      double a, double b, (double, double, double) Function(double) curve,
      [double? start]) {
    var x = start ?? a;
    for (var i = 0; i < 6; i++) {
      final (f, f1, f2) = curve(x);
      final g1 = (x - a) + (f - b) * f1;
      final g2 = 1 + f1 * f1 + (f - b) * f2;
      final step = g2 > 0.2 ? g1 / g2 : g1.sign * 0.5;
      x -= step.clamp(-1.5, 1.5);
      if (step.abs() < 1e-4) break;
    }
    final (f, f1, _) = curve(x);
    final dx = a - x, dy = b - f;
    final d = math.sqrt(dx * dx + dy * dy);
    final sign = (dy - f1 * dx) < 0 ? -1.0 : 1.0;
    return (lateral: sign * d, along: x);
  }
}

/// El SDF exacto de un rectángulo de esquinas redondas en el plano de la
/// sección: [s] de costado (≥ 0), [t] en vertical; semiancho [halfW], de
/// [bottom] a [top], radio [rTop] en las esquinas de arriba y [rBottom] en
/// las de abajo.
double roundRect(double s, double t, double halfW, double bottom, double top,
    double rTop, double rBottom) {
  final mid = 0.5 * (bottom + top), halfH = 0.5 * (top - bottom);
  final cap = 0.95 * math.min(halfW, halfH);
  final r = math.min(t > mid ? rTop : rBottom, cap);
  final qx = s - halfW + r, qy = (t - mid).abs() - halfH + r;
  final ox = math.max(qx, 0.0), oy = math.max(qy, 0.0);
  return math.min(math.max(qx, qy), 0.0) + math.sqrt(ox * ox + oy * oy) - r;
}

/// Extruir un SDF de sección [d] a lo largo, con tapas planas: [over] es
/// cuánto se pasa de la punta (negativo adentro).
double capEnds(double d, double over) {
  final ox = math.max(d, 0.0), oy = math.max(over, 0.0);
  return math.min(math.max(d, over), 0.0) + math.sqrt(ox * ox + oy * oy);
}

/// Roca quebrada por planos de Voronoi (`cuevas_v3.md` §4.3): en celdas de
/// [scales] u, cada celda cerca de una pared define un plano de fractura
/// (la normal de la pared ± 25°, con sesgo hacia los planos de [bias]: el
/// estrato y las diaclasas) y una losa convexa de roca que sobresale de la
/// pared (o, en las que se retraen, un hueco que se mete en ella).
///
/// Cada losa es un max de distancias a planos (1-Lipschitz, |∇| = 1), y
/// se compone con max (roca) y min (hueco): el SDF sigue sano y da caras
/// planas y aristas vivas, como roca partida. Cada punto mira solo las
/// 2 × 2 × 2 celdas cuyos centros lo rodean, por escala.
class FacetRock {
  FacetRock({
    required this.seed,
    required this.base,
    required this.kindOf,
    required this.bias,
    this.nearJoint,
    this.scales = const [2.5, 0.8],
    this.recessShare = const [0.45, 0.2],
  });

  final int seed;

  /// El SDF sin facetas (negativo en el aire).
  final double Function(double x, double y, double z) base;

  /// Qué superficie es el punto (en la superficie): pared, pared de cañón
  /// (solo la escala grande: con las dos quedaba demasiado quebrada),
  /// techo (facetas suaves) o nada (piso de sedimento, bloques).
  final FacetKind Function(double x, double y, double z) kindOf;

  /// Si hay una diaclasa cerca del punto: en el techo, ahí se desprende
  /// un bloque (un hueco) en vez de una faceta suave.
  final bool Function(double x, double y, double z)? nearJoint;

  /// Las normales preferidas de los planos de fractura (unitarias): el
  /// estrato y los polos de las familias de diaclasas.
  final List<(double, double, double)> bias;

  final List<double> scales, recessShare;

  /// Cuánto puede cambiar el SDF por las facetas: más lejos de la pared
  /// que esto no se miran las celdas.
  double get reach => scales.first * 1.2;

  final _cells = <int, _Facet?>{};
  late final _buffer = List<_Facet?>.filled(8 * scales.length, null);
  var _busy = false;

  /// Cuántas celdas se armaron (para medir).
  int get cellCount => _cells.length;

  /// El SDF facetado a partir del de base [d] en (x, y, z), y si ganó una
  /// faceta (entonces es pared).
  ({double distance, bool facet}) apply(double x, double y, double z, double d) {
    if (d.abs() > reach) return (distance: d, facet: false);
    // Las celdas en un búfer fijo (sin armar una lista por punto). Armar
    // una celda puede volver a entrar acá (una cerradura mira su galería
    // facetada): entonces, una lista propia, o pisaría la de afuera.
    final outer = _busy;
    final cells =
        outer ? List<_Facet?>.filled(8 * scales.length, null) : _buffer;
    _busy = true;
    var count = 0;
    for (var si = 0; si < scales.length; si++) {
      final sc = scales[si];
      // Una losa no llega más lejos que 1,2 veces su celda de la pared.
      if (d.abs() > sc * 1.2) continue;
      final u = x / sc - 0.5, v = y / sc - 0.5, w = z / sc - 0.5;
      final i0 = u.floor(), j0 = v.floor(), k0 = w.floor();
      for (var c = 0; c < 8; c++) {
        final f = _cell(si, i0 + (c & 1), j0 + ((c >> 1) & 1), k0 + (c >> 2));
        if (f != null) cells[count++] = f;
      }
    }
    // Primero los huecos; después las losas de roca, con el tope medido
    // sobre la pared de base. Al revés, un hueco cortaba una losa y le
    // dejaba astillas sueltas en el aire.
    var rock = d;
    for (var c = 0; c < count; c++) {
      final f = cells[c]!;
      if (!f.recess) continue;
      final e = f.distance(x, y, z);
      if (e < rock) rock = e;
    }
    for (var c = 0; c < count; c++) {
      final f = cells[c]!;
      if (f.recess) continue;
      // La losa solo pone roca hasta [_Facet.lim] u sobre la pared de base
      // (si no, una losa de un borde convexo, el labio, tapaba una ranura
      // entera) y sobre su propia pared: una losa girada y ancha cuelga
      // hasta 0,75 u en una punta, y esa punta, cerca de otra superficie
      // (el piso, un bloque), quedaba suelta en el aire. min de
      // 1-Lipschitz: sigue sano.
      final term = math.min(-f.distance(x, y, z),
          math.min(d, f.inWall(x, y, z)) + f.lim);
      if (term > rock) rock = term;
    }
    _busy = outer;
    final out = rock;
    return (distance: out, facet: out != d);
  }

  _Facet? _cell(int si, int i, int j, int k) {
    // 1 + 3 × 20 bits: entra en un entero chico de la VM (con 21 bits
    // por eje pasaba de 63 y cada clave era un entero en caja, lento). Las
    // celdas van de −16 000 a 16 000 por eje (radio 12 500 / 0,8 u).
    final key = ((((si << 20) | (i & 0xFFFFF)) << 20 | (j & 0xFFFFF)) << 20) |
        (k & 0xFFFFF);
    final hit = _cells[key];
    if (hit != null || _cells.containsKey(key)) return hit;
    final f = _build(si, i, j, k);
    _cells[key] = f;
    return f;
  }

  _Facet? _build(int si, int i, int j, int k) {
    final sc = scales[si];
    var h = _mix(_mix(_mix(_mix(seed, si + 1), i), j), k);
    double next() {
      h = _mix(h, 0x9E37);
      return (h & 0xFFFFF) / 0x100000;
    }

    // El centro, corrido dentro de la celda.
    final cx = (i + 0.5 + (next() - 0.5) * 0.3) * sc;
    final cy = (j + 0.5 + (next() - 0.5) * 0.3) * sc;
    final cz = (k + 0.5 + (next() - 0.5) * 0.3) * sc;
    final d0 = base(cx, cy, cz);
    if (d0.abs() > 0.3 * sc) return null;
    // La normal de la pared (hacia la roca) y el punto de la superficie.
    const e = 0.05;
    var gx = base(cx + e, cy, cz) - base(cx - e, cy, cz);
    var gy = base(cx, cy + e, cz) - base(cx, cy - e, cz);
    var gz = base(cx, cy, cz + e) - base(cx, cy, cz - e);
    final gl = math.sqrt(gx * gx + gy * gy + gz * gz);
    if (gl < 1e-6) return null;
    gx /= gl;
    gy /= gl;
    gz /= gl;
    final px = cx - gx * d0, py = cy - gy * d0, pz = cz - gz * d0;
    final kind = kindOf(px, py, pz);
    if (kind == FacetKind.none) return null;
    // El cañón y lo de afuera, solo la escala grande.
    if ((kind == FacetKind.canyon || kind == FacetKind.outdoor) && si > 0) {
      return null;
    }
    final roof = kind == FacetKind.roof;
    // En el techo, solo la escala grande y con giro chico: sigue plano.
    if (roof && si > 0) return null;
    final canyon = kind == FacetKind.canyon;
    final maxTilt = roof
        ? _roofTilt
        : canyon
            ? _canyonTilt
            : _maxTilt;
    // La normal de la faceta (hacia el aire): la de la pared girada hasta
    // 25°, primero hacia un plano preferido y después un poco al azar.
    var m = (-gx, -gy, -gz);
    var b = bias[(next() * bias.length).floor() % bias.length];
    if (_dot(b, m) < 0) b = (-b.$1, -b.$2, -b.$3);
    m = _towards(m, b, (0.25 + 0.75 * next()) * maxTilt);
    final r = _unit((next() - 0.5, next() - 0.5, next() - 0.5));
    final tilt = maxTilt - _angle(m, (-gx, -gy, -gz));
    if (tilt > 0) m = _towards(m, r, next() * math.min(tilt, 0.2));
    // Dos direcciones de costado, giradas al azar alrededor de m.
    final ref = m.$3.abs() < 0.9 ? (0.0, 0.0, 1.0) : (1.0, 0.0, 0.0);
    final t1 = _unit(_cross(m, ref));
    final t2 = _cross(m, t1);
    // En el techo se desprende un bloque solo junto a una diaclasa.
    var recess = roof
        ? (nearJoint?.call(px, py, pz) ?? false) && next() < 0.6
        : next() <
            (canyon
                ? 0.6
                : kind == FacetKind.outdoor
                    ? outdoorRecess
                    : recessShare[si]);
    // Semilados de 0,5–0,65 celdas: las losas vecinas se pisan y sus
    // planos se cortan en aristas (como la roca partida), en vez de quedar
    // como baldosas sueltas pegadas a la pared.
    final half1 = sc * (0.5 + 0.15 * next());
    final half2 = sc * (0.5 + 0.15 * next());
    final backDepth = sc * 0.5;
    // Un hueco solo donde detrás hay roca maciza en toda su cara de atrás
    // (las 4 esquinas y el medio): si no, atravesaba una aleta delgada (el
    // encuentro de la sala con el tubo) y le dejaba un pedazo suelto.
    if (recess) {
      // En la escala chica (huecos ≤ 0,36 u) alcanza con el medio.
      for (final (k1, k2) in si == 0 ? _backProbe : _backCenter) {
        final bx = px - m.$1 * backDepth + (t1.$1 * k1 * half1 + t2.$1 * k2 * half2);
        final by = py - m.$2 * backDepth + (t1.$2 * k1 * half1 + t2.$2 * k2 * half2);
        final bz = pz - m.$3 * backDepth + (t1.$3 * k1 * half1 + t2.$3 * k2 * half2);
        if (base(bx, by, bz) < 0.15) {
          recess = false;
          break;
        }
      }
    }
    // Losa de roca: el frente sobresale 0,05–0,18 de la celda (en el
    // techo, 0–0,06); hueco: el fondo se mete 0,15–0,45 (en el techo, el
    // bloque que se cayó: 0,15–0,3).
    // En el cañón (angosto: 0,8–2 u) la losa queda un poco atrás de la
    // pared y con giro ≤ 12°: sobresale ≤ 0,1 u y no cierra la ranura.
    final front = recess
        ? -math.min(sc * (roof ? 0.15 + 0.15 * next() : 0.15 + 0.3 * next()),
            backDepth - 0.1)
        : canyon
            ? -sc * 0.1
            : sc * (roof ? 0.06 * next() : 0.05 + 0.13 * next());
    // Lo más que sobresale: el frente más el giro por el semilado.
    final lean = math.tan(_angle(m, (-gx, -gy, -gz)));
    final lim = math.max(front, 0.0) + math.max(half1, half2) * lean + 0.05;
    // Lo hondo de una losa de roca: hasta tocar la pared de base debajo de
    // sus 4 esquinas. Donde la pared se aleja del plano (un pozo en el
    // piso, un borde), una losa de 0,3 celdas quedaba como una lámina
    // suelta en el aire sobre el hueco. Hasta una celda.
    var depth = sc * 0.3;
    if (!recess) {
      for (final (k1, k2) in _corners) {
        final dc = base(px + t1.$1 * k1 * half1 + t2.$1 * k2 * half2,
            py + t1.$2 * k1 * half1 + t2.$2 * k2 * half2,
            pz + t1.$3 * k1 * half1 + t2.$3 * k2 * half2);
        if (dc < 0) depth = math.max(depth, -1.5 * dc + 0.15);
      }
      depth = math.min(depth, sc);
    }
    // Una losa chica cuyo centro cae adentro de un hueco grande no va: se
    // apoyaba en la pared que el hueco se comió y quedaba como una aleta
    // suelta en el aire. Entera o nada (cortarla en el borde del hueco
    // dejaba astillas).
    if (si > 0 && !recess) {
      final big = scales.first;
      final u = px / big - 0.5, v = py / big - 0.5, w = pz / big - 0.5;
      final i0 = u.floor(), j0 = v.floor(), k0 = w.floor();
      for (var c = 0; c < 8; c++) {
        final f = _cell(0, i0 + (c & 1), j0 + ((c >> 1) & 1), k0 + (c >> 2));
        if (f != null && f.recess && f.distance(px, py, pz) < 0) return null;
      }
    }
    return _Facet((px, py, pz), m, t1, t2, half1, half2, front, depth,
        recess, canyon ? math.min(lim, 0.12) : math.min(lim, 0.6),
        (gx, gy, gz));
  }

  /// Lo más hondo que un hueco baja la pared de base (u): el frente
  /// (≤ 0,45 de la celda grande) más el giro de 25° por el semilado
  /// (≤ 0,65 celdas), con la celda de 2,5 u.
  static const maxRecessDrop = 1.9;

  /// Lo más que una losa de roca sale de la pared (su tope, [_Facet.lim]).
  static const maxSlabRise = 0.6;

  static const _maxTilt = 25 * math.pi / 180,
      _roofTilt = 8 * math.pi / 180,
      _canyonTilt = 12 * math.pi / 180;
}

/// Qué faceta lleva una superficie ([FacetRock.kindOf]).
const _backProbe = [(0, 0), (1, 1), (1, -1), (-1, 1), (-1, -1)];
const _backCenter = [(0, 0)];
const _corners = [(1, 1), (1, -1), (-1, 1), (-1, -1)];

/// Las facetas de cada superficie. [outdoor]: las caras de afuera (el
/// acantilado, el resalte de la grieta, el pozo de la dolina): solo la
/// escala grande y pocos huecos, para que se lean las capas y las losas
/// grandes y no un granulado de astillas oscuras (estilo Wind Waker).
enum FacetKind { none, wall, canyon, roof, outdoor }

/// La parte de huecos en las caras de afuera.
const outdoorRecess = 0.15;

class _Facet {
  _Facet(this.c, this.m, this.t1, this.t2, this.half1, this.half2, this.front,
      this.depth, this.recess, this.lim, this.wall);

  /// [wall]: la normal de la pared de base donde se apoya (hacia la roca).
  final (double, double, double) c, m, t1, t2, wall;

  /// Cuánto adentro de su propia pared (el plano de base por [c]) está el
  /// punto: positivo en la roca.
  double inWall(double x, double y, double z) =>
      (x - c.$1) * wall.$1 + (y - c.$2) * wall.$2 + (z - c.$3) * wall.$3;
  final double half1, half2, front, depth;

  /// Lo más que la losa de roca puede subir el SDF sobre la pared de base.
  final double lim;
  final bool recess;

  /// La distancia (positiva afuera) a la losa: roca detrás del plano del
  /// frente; hueco delante del plano del fondo. Max de planos.
  double distance(double x, double y, double z) {
    final dx = x - c.$1, dy = y - c.$2, dz = z - c.$3;
    final a = dx * m.$1 + dy * m.$2 + dz * m.$3;
    final s1 = (dx * t1.$1 + dy * t1.$2 + dz * t1.$3).abs() - half1;
    final s2 = (dx * t2.$1 + dy * t2.$2 + dz * t2.$3).abs() - half2;
    final along = recess
        // Hueco: del fondo (front < 0) hasta [depth] afuera de la pared.
        ? math.max(front - a, a - depth)
        // Roca: del frente hasta [depth] adentro de la pared.
        : math.max(a - front, -a - depth);
    return math.max(along, math.max(s1, s2));
  }
}

int _mix(int a, int b) {
  var h = (a * 0x2C1B3C6D + b * 0x297A2D39) & 0x7FFFFFFF;
  h ^= h >> 15;
  h = (h * 0x2C1B3C6D) & 0x7FFFFFFF;
  h ^= h >> 13;
  return h;
}

double _dot((double, double, double) a, (double, double, double) b) =>
    a.$1 * b.$1 + a.$2 * b.$2 + a.$3 * b.$3;

(double, double, double) _cross(
        (double, double, double) a, (double, double, double) b) =>
    (
      a.$2 * b.$3 - a.$3 * b.$2,
      a.$3 * b.$1 - a.$1 * b.$3,
      a.$1 * b.$2 - a.$2 * b.$1,
    );

(double, double, double) _unit((double, double, double) a) {
  final l = math.sqrt(_dot(a, a));
  return l < 1e-9 ? (0.0, 0.0, 1.0) : (a.$1 / l, a.$2 / l, a.$3 / l);
}

double _angle((double, double, double) a, (double, double, double) b) =>
    math.acos(_dot(a, b).clamp(-1.0, 1.0));

/// Gira [a] hacia [b] hasta [max] radianes (sin pasarse de [b]).
(double, double, double) _towards(
    (double, double, double) a, (double, double, double) b, double max) {
  final ang = _angle(a, b);
  if (ang < 1e-6) return a;
  final t = math.min(max, ang);
  // Componente de b ⟂ a.
  final k = _dot(a, b);
  final p = _unit((b.$1 - a.$1 * k, b.$2 - a.$2 * k, b.$3 - a.$3 * k));
  final c = math.cos(t), s = math.sin(t);
  return _unit((a.$1 * c + p.$1 * s, a.$2 * c + p.$2 * s, a.$3 * c + p.$3 * s));
}
