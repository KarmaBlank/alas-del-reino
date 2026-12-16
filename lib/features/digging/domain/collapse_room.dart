import 'dart:math' as math;

import 'cave_shaping.dart';
import 'phreatic_gallery.dart';

/// La sala de colapso (`cuevas_v3.md` §4.4, etapa 4): donde una familia de
/// diaclasas que no es la principal cruza la galería, el techo se cayó por
/// losas hasta los estratos de arriba.
///
/// - Planta: un paralelogramo entre dos pares de planos de fractura (los
///   de la galería y los de la familia que cruza), verticales.
/// - Techo escalonado: 1–2 escalones, cada uno en un borde de estrato
///   (plano) y más angosto que el de abajo.
/// - Piso: un cono de derrubios sobre el piso del tubo (pendiente ≤ 0,45)
///   con bloques de colapso encima: poliedros angulosos de 1–5 u.
///
/// Todo son planos: el SDF es max y min de distancias a planos.
class CollapseRoom {
  CollapseRoom(this.gallery, {int id = 0}) {
    final g = gallery.geology;
    var h = g.seed * 7349 + id * 211 + 17;
    double next() {
      h = (h * 1103515245 + 12345) & 0x7FFFFFFF;
      return g.unit(h);
    }

    // Dónde: el primer cruce (desde un punto por semilla) de una diaclasa
    // de otra familia con el techo, con un ángulo de ≥ 25° con el rumbo.
    final half = gallery.length / 2 - margin;
    final start = -half + next() * 2 * half;
    var a0 = double.nan;
    var n2 = (0.0, 0.0);
    for (var k = 0.0; k < 2 * half; k += 0.5) {
      final a = -half + (start + half + k) % (2 * half);
      final p = gallery.onCurve(a, 0, -0.1).p;
      final f = g.fractureAt(p.$1, p.$2, p.$3);
      if (f.family == 0 || f.distance > 0.6) continue;
      final n = _inPlane(g.families[f.family].pole);
      final (_, f1, _) = gallery.meander.eval(a);
      final tl = math.sqrt(1 + f1 * f1);
      // Ángulo entre la diaclasa y el rumbo de la galería.
      final along = (n.$1 + n.$2 * f1).abs() / tl;
      if (along < math.sin(25 * math.pi / 180)) continue;
      a0 = a;
      n2 = n;
      break;
    }
    if (a0.isNaN) {
      // Sin cruce: una diagonal a 50° (no pasa con las familias de hoy).
      a0 = start;
      n2 = (math.cos(0.87), math.sin(0.87));
    }
    final (f0, f1, _) = gallery.meander.eval(a0);
    final tl = math.sqrt(1 + f1 * f1);
    n1 = (-f1 / tl, 1 / tl);
    this.n2 = n2;
    along = a0;
    center = (a0, f0);

    // Planta: el ancho del tubo más 2,5–5 u de cada lado, y 4–7 u de cada
    // lado a través de la diaclasa.
    final w0 = 0.5 * gallery.widthAt(a0 + gallery.length / 2);
    final c1 = _dot2(center, n1), c2 = _dot2(center, n2);
    final w1 = w0 + 2.5 + 2.5 * next(), w2 = 4 + 3 * next();
    final steps = next() < 0.6 ? 2 : 1;
    var lo1 = c1 - w1 * (0.8 + 0.4 * next()),
        hi1 = c1 + w1 * (0.8 + 0.4 * next());
    var lo2 = c2 - w2 * (0.8 + 0.4 * next()),
        hi2 = c2 + w2 * (0.8 + 0.4 * next());
    for (var k = 0; k < steps; k++) {
      if (k > 0) {
        // Cada escalón, 1,2–2,5 u más adentro por lado.
        double inset() => 1.2 + 1.3 * next();
        lo1 += inset();
        hi1 -= inset();
        lo2 += inset();
        hi2 -= inset();
      }
      // El techo: el borde inferior de un estrato más arriba (plano).
      final roof = g.layerBottom(gallery.ceilingLayer + 1 + k) - gallery.ceiling;
      this.steps.add((lo1: lo1, hi1: hi1, lo2: lo2, hi2: hi2, roof: roof));
    }

    // El piso: el del tubo, con el cono de derrubios debajo de donde cayó
    // el techo (el escalón más alto).
    floor = gallery.floorAt(a0);
    final top = this.steps.last;
    final m1 = 0.5 * (top.lo1 + top.hi1) + (next() - 0.5) * 0.3 * (top.hi1 - top.lo1);
    final m2 = 0.5 * (top.lo2 + top.hi2) + (next() - 0.5) * 0.3 * (top.hi2 - top.lo2);
    coneCenter = _fromSlabs(m1, m2);
    coneRadius = 0.85 * math.min(hi1 - lo1, hi2 - lo2) / 2 + 1.5;
    coneHeight = math.min(maxConeSlope * coneRadius, 1 + 1.5 * next());
    _coneNorm = math.sqrt(1 + math.pow(coneHeight / coneRadius, 2));

    _breakdown(next);
  }

  final PhreaticGallery gallery;

  /// Margen desde las puntas de la galería (u).
  static const margin = 14.0;

  /// La pendiente máxima del cono de derrubios (para |∇| ≤ 1,1).
  static const maxConeSlope = 0.45;

  /// Los bloques de colapso: semilado de 0,5 a 2,5 u (1–5 u de lado).
  static const blockMin = 0.5, blockMax = 2.5;

  /// Dónde cae a lo largo de la galería y su centro en el plano local (a, b).
  late final double along;
  late final (double, double) center;

  /// Las normales (en el plano local a, b) de los dos pares de planos de
  /// fractura: los de la galería y los de la familia que cruza.
  late final (double, double) n1, n2;

  /// Los escalones: la planta (entre lo y hi sobre n1 y n2) y el techo
  /// (desde el techo del tubo, en altura estratigráfica).
  final steps =
      <({double lo1, double hi1, double lo2, double hi2, double roof})>[];

  /// El piso (desde el techo del tubo) y el cono de derrubios.
  late final double floor, coneRadius, coneHeight;
  late final (double, double) coneCenter;
  late final double _coneNorm;

  /// Los bloques de colapso.
  final blocks = <CollapseBlock>[];

  /// El radio en el plano que encierra la sala (para descartar rápido).
  double get reach {
    final s = steps.first;
    final a = (s.hi1 - s.lo1) / 2, b = (s.hi2 - s.lo2) / 2;
    // Paralelogramo: la diagonal sobre el seno del ángulo entre normales.
    final sin = (n1.$1 * n2.$2 - n1.$2 * n2.$1).abs();
    return (a + b) / sin + 1;
  }

  /// La altura del piso de derrubios a [r] u del centro del cono.
  double floorAt(double r) =>
      floor + coneHeight * math.max(0.0, 1 - r / coneRadius);

  /// El SDF de la sala vacía (negativo en el aire) en coordenadas locales
  /// de la galería, y qué superficie es.
  ({double distance, GallerySurface surface}) evaluateLocal(
      double a, double b, double t) {
    final s1 = a * n1.$1 + b * n1.$2, s2 = a * n2.$1 + b * n2.$2;
    // El piso: el plano del tubo y el cono (max: continuo en el borde).
    final ca = a - coneCenter.$1, cb = b - coneCenter.$2;
    final r = math.sqrt(ca * ca + cb * cb);
    final cone = (floor + coneHeight * (1 - r / coneRadius) - t) / _coneNorm;
    final fl = math.max(floor - t, cone);
    var best = double.infinity;
    var kind = GallerySurface.wall;
    for (final st in steps) {
      final wall = math.max(
          math.max(st.lo1 - s1, s1 - st.hi1), math.max(st.lo2 - s2, s2 - st.hi2));
      final roof = t - st.roof;
      final d = math.max(math.max(wall, roof), fl);
      if (d < best) {
        best = d;
        // Derrubios solo en la superficie del piso (más abajo es roca).
        kind = d == fl
            ? (t > floor - 0.5 ? GallerySurface.sediment : GallerySurface.wall)
            : d == roof
                ? GallerySurface.roof
                : GallerySurface.wall;
      }
    }
    return (distance: best, surface: kind);
  }

  /// El cono de derrubios como roca (positivo adentro), solo dentro de la
  /// planta: rellena también el tubo que pasa por debajo (con la unión
  /// sola, el tubo dejaba el cono hueco y los bloques quedaban flotando).
  double coneRock(double a, double b, double t) {
    final s1 = a * n1.$1 + b * n1.$2, s2 = a * n2.$1 + b * n2.$2;
    final st = steps.first;
    final inside = math.max(
        math.max(st.lo1 - s1, s1 - st.hi1), math.max(st.lo2 - s2, s2 - st.hi2));
    final ca = a - coneCenter.$1, cb = b - coneCenter.$2;
    final r = math.sqrt(ca * ca + cb * cb);
    final cone = (floor + coneHeight * (1 - r / coneRadius) - t) / _coneNorm;
    return math.min(cone, -inside);
  }

  /// El punto del plano local en (s1, s2) sobre las dos normales.
  (double, double) _fromSlabs(double s1, double s2) {
    final det = n1.$1 * n2.$2 - n1.$2 * n2.$1;
    return (
      (s1 * n2.$2 - s2 * n1.$2) / det,
      (n1.$1 * s2 - n2.$1 * s1) / det,
    );
  }

  /// Los bloques de colapso: losas del techo caídas (más anchas que altas,
  /// como el estrato del que salieron), apoyadas y medio hundidas en el
  /// cono, giradas y tumbadas, con tres esquinas cortadas
  /// ([CollapseBlock.tumbled]).
  void _breakdown(double Function() next) {
    final top = steps.last, base = steps.first;
    final area = (base.hi1 - base.lo1) * (base.hi2 - base.lo2);
    final count = (area / 9).round().clamp(8, 28);
    final (ex, ey, ez) = gallery.e1;
    final (fx, fy, fz) = gallery.e2;
    final (dx, dy) = gallery.dir;
    final A = (ex * dx + fx * dy, ey * dx + fy * dy, ez * dx + fz * dy);
    final B = (-ex * dy + fx * dx, -ey * dy + fy * dx, -ez * dy + fz * dx);
    final N = gallery.normal;
    var tries = 0;
    while (blocks.length < count && tries++ < count * 8) {
      final u = next();
      final size = blockMin + (blockMax - blockMin) * u * u * u;
      final hx = size, hz = size * (0.6 + 0.4 * next());
      final hy = size * (0.35 + 0.35 * next());
      // Más bloques bajo el escalón alto (de ahí cayeron).
      final st = next() < 0.6 ? top : base;
      final pad = math.min(hx, 1.0);
      final s1 = st.lo1 + pad + next() * math.max(0.1, st.hi1 - st.lo1 - 2 * pad);
      final s2 = st.lo2 + pad + next() * math.max(0.1, st.hi2 - st.lo2 - 2 * pad);
      final (a, b) = _fromSlabs(s1, s2);
      final r = math.sqrt(math.pow(a - coneCenter.$1, 2) + math.pow(b - coneCenter.$2, 2));
      // Apoyado y hundido un 40 % en los derrubios.
      final c = gallery.pointAt(a, b, floorAt(r.toDouble()) + hy * 0.6);
      // No encima de otro (se apoyarían de canto): uno por lugar.
      var clash = false;
      for (final o in blocks) {
        final dd = math.sqrt(math.pow(o.c.$1 - c.$1, 2) +
            math.pow(o.c.$2 - c.$2, 2) +
            math.pow(o.c.$3 - c.$3, 2));
        if (dd < 0.7 * (o.reach + math.sqrt(hx * hx + hy * hy + hz * hz))) {
          clash = true;
          break;
        }
      }
      if (clash) continue;
      blocks.add(CollapseBlock.tumbled(c, (hx, hy, hz), next, A, B, N));
    }
  }

  /// La normal de una familia ([pole]) en el plano local (a, b).
  (double, double) _inPlane((double, double, double) pole) {
    final lx = _dot3(pole, gallery.e1), ly = _dot3(pole, gallery.e2);
    final (dx, dy) = gallery.dir;
    final pa = lx * dx + ly * dy, pb = -lx * dy + ly * dx;
    final l = math.sqrt(pa * pa + pb * pb);
    return (pa / l, pb / l);
  }
}

/// Un bloque de colapso: una caja ([half] sobre [axes]) con tres esquinas
/// cortadas por planos. Max de planos: exacto adentro, 1-Lipschitz afuera.
class CollapseBlock {
  CollapseBlock(this.c, this.axes, this.half, this.cuts)
      : reach = math.sqrt(
            half.$1 * half.$1 + half.$2 * half.$2 + half.$3 * half.$3);

  /// Un bloque caído en [c] con semilados [half] (x, alto, z): girado al
  /// azar alrededor de [up], tumbado hasta ±17° y con tres esquinas de
  /// arriba cortadas por planos al 55–80 % del semidiagonal. Nunca una de
  /// abajo: le sacaba la parte hundida y quedaba flotando. [a] y [b]: dos
  /// direcciones ⟂ a [up] y entre sí.
  factory CollapseBlock.tumbled(
      (double, double, double) c,
      (double, double, double) half,
      double Function() next,
      (double, double, double) a,
      (double, double, double) b,
      (double, double, double) up) {
    final (hx, hy, hz) = half;
    final yaw = next() * math.pi, tilt = (next() - 0.5) * 0.6;
    final cy = math.cos(yaw), sy = math.sin(yaw);
    final ax = _add(_scale(a, cy), _scale(b, sy));
    final bx0 = _add(_scale(a, -sy), _scale(b, cy));
    final ct = math.cos(tilt), st = math.sin(tilt);
    final bx = _add(_scale(bx0, ct), _scale(up, st));
    final u = _add(_scale(bx0, -st), _scale(up, ct));
    final cuts = <((double, double, double), double)>[];
    for (var i = 0; i < 3; i++) {
      final v = _unit((
        (next() < 0.5 ? -1 : 1) * (0.3 + next()),
        // (el sorteo de signo se gasta igual: mismos bloques que antes)
        (i == 0 ? 1 : (next() < 0.5 ? 1 : 1)) * (0.3 + next()),
        (next() < 0.5 ? -1 : 1) * (0.3 + next()),
      ));
      final reachOf = v.$1.abs() * hx + v.$2.abs() * hy + v.$3.abs() * hz;
      cuts.add((v, reachOf * (0.55 + 0.25 * next())));
    }
    return CollapseBlock(c, [ax, u, bx], half, cuts);
  }

  final (double, double, double) c;
  final List<(double, double, double)> axes;
  final (double, double, double) half;
  final List<((double, double, double), double)> cuts;
  final double reach;

  /// La distancia (positiva afuera).
  double distance(double px, double py, double pz) {
    final q = (px - c.$1, py - c.$2, pz - c.$3);
    final x = _dot3(q, axes[0]), y = _dot3(q, axes[1]), z = _dot3(q, axes[2]);
    var d = math.max(
        math.max(x.abs() - half.$1, y.abs() - half.$2), z.abs() - half.$3);
    for (final (n, off) in cuts) {
      d = math.max(d, x * n.$1 + y * n.$2 + z * n.$3 - off);
    }
    return d;
  }
}

/// La galería con su sala de colapso, facetada (§4.3 y §4.4).
class CollapseCave {
  CollapseCave(this.gallery, this.room) {
    // Los bloques caídos del tubo que quedarían dentro de la sala se
    // sacan: los tapa el cono.
    _tubeBlocks = [
      for (final b in gallery.blocks)
        if (_roomDistance(b.c.$1, b.c.$2, b.c.$3) > 0) b,
    ];
    final g = gallery.geology;
    facets = FacetRock(
      seed: g.seed * 977 + 53,
      base: (x, y, z) => evaluateBase(x, y, z).distance,
      kindOf: (x, y, z) =>
          PhreaticGallery.facetKindOf(evaluateBase(x, y, z).surface),
      bias: [gallery.normal, for (final f in g.families) f.pole],
      nearJoint: (x, y, z) =>
          g.fractureAt(x, y, z).distance < PhreaticGallery.blockFracture,
    );
  }

  final PhreaticGallery gallery;
  final CollapseRoom room;
  late final List<FallenBlock> _tubeBlocks;
  late final FacetRock facets;

  double _roomDistance(double x, double y, double z) {
    final l = gallery.local(x, y, z);
    return room.evaluateLocal(l.a, l.b, l.t).distance;
  }

  double distance(double px, double py, double pz) =>
      evaluate(px, py, pz).distance;

  GallerySurface surfaceAt(double px, double py, double pz) =>
      evaluate(px, py, pz).surface;

  ({double distance, GallerySurface surface}) evaluate(
      double px, double py, double pz) {
    final b = evaluateBase(px, py, pz);
    if (b.surface == GallerySurface.block) return b;
    final f = facets.apply(px, py, pz, b.distance);
    return f.facet ? (distance: f.distance, surface: GallerySurface.wall) : b;
  }

  /// Sin facetas: el tubo, la sala (unión exacta) y los bloques de colapso.
  ({double distance, GallerySurface surface}) evaluateBase(
      double px, double py, double pz) {
    final at = gallery.coords(px, py, pz);
    final t = gallery.evaluateBase(px, py, pz, only: _tubeBlocks, at: at);
    var d = t.distance;
    var kind = t.surface;
    final da = at.a - room.center.$1, db = at.b - room.center.$2;
    // Lejos de la sala no hace falta mirarla.
    final far = math.sqrt(da * da + db * db) - room.reach;
    if (far < d.abs() + 1) {
      final r = room.evaluateLocal(at.a, at.b, at.t);
      if (r.distance < d) {
        d = r.distance;
        kind = r.surface;
      }
      // El cono es roca también donde pasa el tubo.
      final cone = room.coneRock(at.a, at.b, at.t);
      if (cone > d) {
        d = cone;
        // Debajo del piso es roca común, no derrubio.
        kind = at.t > room.floor - 0.5
            ? GallerySurface.sediment
            : GallerySurface.wall;
      }
      // Los bloques de colapso son roca dentro del aire.
      for (final bl in room.blocks) {
        final dx = px - bl.c.$1, dy = py - bl.c.$2, dz = pz - bl.c.$3;
        final out = math.sqrt(dx * dx + dy * dy + dz * dz) - bl.reach;
        if (out > -d) continue;
        final e = -bl.distance(px, py, pz);
        if (e > d) {
          d = e;
          kind = GallerySurface.block;
        }
      }
    }
    return (distance: d, surface: kind);
  }
}

double _dot2((double, double) a, (double, double) b) => a.$1 * b.$1 + a.$2 * b.$2;

double _dot3((double, double, double) a, (double, double, double) b) =>
    a.$1 * b.$1 + a.$2 * b.$2 + a.$3 * b.$3;

(double, double, double) _add(
        (double, double, double) a, (double, double, double) b) =>
    (a.$1 + b.$1, a.$2 + b.$2, a.$3 + b.$3);

(double, double, double) _scale((double, double, double) a, double k) =>
    (a.$1 * k, a.$2 * k, a.$3 * k);

(double, double, double) _unit((double, double, double) a) {
  final l = math.sqrt(_dot3(a, a));
  return (a.$1 / l, a.$2 / l, a.$3 / l);
}
