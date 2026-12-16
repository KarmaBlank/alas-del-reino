import 'dart:math' as math;

import 'package:flutter_scene/noise.dart';

import 'cave_geology.dart';
import 'cave_shaping.dart';

/// Una galería freática (`cuevas_v3.md` §4.1, etapa 2): el agua disolvió
/// el estrato blando justo debajo de uno duro, así que el **techo es el
/// plano del estrato** (plano, inclinado con el pliegue).
///
/// - **Eje:** sigue el rumbo de la familia principal de fracturas, con un
///   serpenteo suave, en el plano del estrato.
/// - **Sección:** paredes verticales en escalón por láminas (erosión
///   diferencial, [recessAt]), techo plano y piso de sedimento plano.
///   Ancho [minWidth]–[maxWidth] u, alto [minRatio]–[maxRatio] del ancho.
/// - **Bloques caídos** del techo donde lo cruza una fractura ([blocks]).
///
/// [distance] es un SDF: negativo en el aire, |∇| entre 0,9 y 1,1 cerca de
/// la pared (las piezas son SDF exactos o casi y se combinan con `max`).
class PhreaticGallery {
  PhreaticGallery(this.geology, double ox, double oy, double oz,
      {this.length = 90, int id = 0}) {
    final g = geology;
    var h = _mix(g.seed * 31 + id, 0x6A11);
    double next() {
      h = _mix(h, 0x9E37);
      return (h & 0xFFFFF) / 0x100000;
    }

    // El marco local: la normal del estrato (el gradiente de la altura
    // estratigráfica, casi «arriba» pero inclinada con el pliegue) y dos
    // direcciones en el plano del estrato. Medir lo lateral en ese plano
    // deja lo lateral ⟂ a lo vertical: el SDF sigue exacto con 12° de
    // inclinación.
    final l = math.sqrt(ox * ox + oy * oy + oz * oz);
    up = (ox / l, oy / l, oz / l);
    const fe = 1.0;
    var nx = g.strataHeight(ox + fe, oy, oz) - g.strataHeight(ox - fe, oy, oz);
    var ny = g.strataHeight(ox, oy + fe, oz) - g.strataHeight(ox, oy - fe, oz);
    var nz = g.strataHeight(ox, oy, oz + fe) - g.strataHeight(ox, oy, oz - fe);
    final nl = math.sqrt(nx * nx + ny * ny + nz * nz);
    nx /= nl;
    ny /= nl;
    nz /= nl;
    normal = (nx, ny, nz);
    var e1 = nz.abs() < 0.9 ? (-ny, nx, 0.0) : (0.0, -nz, ny);
    final m = math.sqrt(e1.$1 * e1.$1 + e1.$2 * e1.$2 + e1.$3 * e1.$3);
    e1 = (e1.$1 / m, e1.$2 / m, e1.$3 / m);
    this.e1 = e1;
    e2 = (
      ny * e1.$3 - nz * e1.$2,
      nz * e1.$1 - nx * e1.$3,
      nx * e1.$2 - ny * e1.$1,
    );
    origin = (ox, oy, oz);

    // El techo: el borde inferior del primer estrato duro (sobre uno
    // blando) por encima del origen.
    final h0 = g.strataHeight(ox, oy, oz);
    var k = g.stratumAt(ox, oy, oz).layer + 1;
    while (!(g.isHard(k) && !g.isHard(k - 1))) {
      k++;
    }
    ceilingLayer = k;
    ceiling = g.layerBottom(k);
    assert(ceiling > h0);

    // El rumbo: a lo largo de los planos de la familia principal (⟂ a la
    // dirección al polo), proyectado al horizonte local.
    final pole = g.families.first.pole;
    final along = (
      pole.$2 * up.$3 - pole.$3 * up.$2,
      pole.$3 * up.$1 - pole.$1 * up.$3,
      pole.$1 * up.$2 - pole.$2 * up.$1,
    );
    final heading = math.atan2(_dot(along, e2), _dot(along, e1));

    ratio = minRatio + next() * (maxRatio - minRatio);
    baseWidth = minWidth + next() * (maxWidth - minWidth);
    double between(double a, double b) => a + next() * (b - a);
    _width = FastNoiseLite(seed: g.seed * 131 + id * 7 + 1)
      ..noiseType = NoiseType.openSimplex2
      ..frequency = 1 / widthWave;
    _wall = FastNoiseLite(seed: g.seed * 131 + id * 7 + 2)
      ..noiseType = NoiseType.openSimplex2
      ..frequency = 1 / wallWave;
    _bed = FastNoiseLite(seed: g.seed * 131 + id * 7 + 4)
      ..noiseType = NoiseType.openSimplex2
      ..frequency = 1 / bedWave;
    // El serpenteo: una curva larga y otra corta (curvas de 15–40° cada
    // 8–15 u).
    meander = Meander([
      (
        k: 2 * math.pi / between(50, 65),
        amp: between(2.2, 3.0),
        phase: next() * 2 * math.pi,
      ),
      (
        k: 2 * math.pi / between(18, 26),
        amp: between(0.6, 1.0),
        phase: next() * 2 * math.pi,
      ),
    ]);
    roofRadius = between(0.4, 0.6);
    floorRadius = between(0.5, 0.8);
    dir = (math.cos(heading), math.sin(heading));

    // El eje para dibujar y probar: un punto cada [step] u.
    final n = (length / step).round();
    axis = [
      for (var i = 0; i <= n; i++)
        () {
          final a = -length / 2 + i * step, b = meanderAt(a);
          return (
            a * dir.$1 - b * dir.$2,
            a * dir.$2 + b * dir.$1,
          );
        }(),
    ];
    blocks = _fallenBlocks();
    _wallFeatures(next);
    // La media caña del techo: a lo largo de una diaclasa, en un tramo.
    channel = (
      lateral: between(-0.4, 0.4) * baseWidth / 2,
      radius: between(0.3, 0.55),
      from: between(-length / 2, 0),
      to: between(5, length / 2),
    );
  }

  // Constantes del spec (§4).
  static const minWidth = 3.0, maxWidth = 6.0;
  static const minRatio = 0.4, maxRatio = 0.7;
  static const step = 1.5;

  /// Erosión diferencial: las paredes se arman en láminas de
  /// [bedSpacing] ± [bedJitter] u (dentro de cada estrato). Las láminas
  /// blandas se retraen [softRecessMin]–[softRecessMax] u y las duras hasta
  /// [hardRecessMax], así que las duras quedan de repisa. Entre lámina y
  /// lámina el retroceso cambia con pendiente [recessSlope]: sumada a la de
  /// la irregularidad (~0,1 en vertical) queda ≤ 0,45, así |∇| ≤ 1,1 en
  /// cuadratura. Solo en la parte vertical de la
  /// pared: en el piso y el techo el cambio iría a lo largo de la normal.
  static const bedSpacing = 1.4, bedJitter = 0.1;
  static const softRecessMin = 0.3, softRecessMax = 0.45, hardRecessMax = 0.06;
  static const recessSlope = 0.36, firmShare = 0.45;

  /// El piso de sedimento: plano, a [floorDepth] del alto bajo el techo.
  static const floorDepth = 0.75;

  /// Bloques caídos del techo: se miran cada [blockStep] u a lo largo; donde
  /// una fractura pasa a menos de [blockFracture] u del techo caen 1–3
  /// bloques de [blockMin]–[blockMax] u de semilado, apoyados en el piso.
  static const blockStep = 4.0, blockFracture = 1.2;
  static const blockMin = 0.15, blockMax = 0.45;

  /// El ancho cambia ±[widthShare] despacio (onda [widthWave] u); los
  /// cambios cortos (3–5 u) los dan los nichos y contrafuertes. Juntos, ±35 %.
  static const widthWave = 16.0, widthShare = 0.2;
  static const wallWave = 9.0, wallIrregularity = 0.1, wallStretch = 5.0;

  /// Cada lámina se corre además por su cuenta a lo largo del eje, hasta
  /// [bedSwing] u (onda [bedWave] u): la pared no queda a plomo.
  static const bedSwing = 0.12, bedWave = 7.0;

  /// Nichos (aire) y contrafuertes (roca) en las paredes, uno cada
  /// [featureMin]–[featureMax] u, alternando lados al azar.
  static const featureMin = 2.5, featureMax = 5.0, nicheShare = 0.55;

  final CaveGeology geology;
  final double length;
  /// [up]: la vertical del lugar; [normal]: la del estrato; [e1], [e2]:
  /// el plano del estrato.
  late final (double, double, double) origin, up, normal, e1, e2;

  /// El estrato duro que hace de techo y su borde inferior (altura
  /// estratigráfica).
  late final int ceilingLayer;
  late final double ceiling;

  /// Alto / ancho de esta galería, y su ancho medio (u).
  late final double ratio, baseWidth;

  /// El eje en el plano local (x sobre e1, y sobre e2), desde el origen,
  /// un punto cada [step] u: para dibujar y probar.
  late final List<(double, double)> axis;

  /// El rumbo en el plano local (sobre e1, e2).
  late final (double, double) dir;

  late final FastNoiseLite _width, _wall, _bed;

  /// El serpenteo del eje (exacto).
  late final Meander meander;

  /// Radios de las esquinas techo-pared y piso-pared.
  late final double roofRadius, floorRadius;

  /// Nichos y contrafuertes.
  final List<RoundedBox> niches = [], buttresses = [];

  /// La media caña del techo: dónde (de costado), su radio y el tramo.
  late final ({double lateral, double radius, double from, double to})
      channel;

  /// Los bloques caídos: centro, ejes (en el mundo), semilados y su
  /// posición a lo largo del rumbo (para descartar rápido).
  late final List<FallenBlock> blocks;

  /// El corrimiento lateral del eje a [a] u del medio.
  double meanderAt(double a) => meander.eval(a).$1;

  /// El ancho en el punto del eje a [v] u del principio: ±[widthShare]
  /// alrededor de [baseWidth], despacio (un ancho que cambia rápido rompe el
  /// SDF; lo corto lo hacen los nichos).
  double widthAt(double v) =>
      baseWidth * (1 + widthShare * _width.getNoise2(v, 0));

  /// Un punto del mundo a [x] a lo largo de la curva, [lat] de costado de
  /// ella (en su normal) y [t] desde el techo. También la tangente y la
  /// normal de costado en el mundo.
  ({
    (double, double, double) p,
    (double, double, double) tangent,
    (double, double, double) side,
  }) onCurve(double x, double lat, double t) {
    final (f, f1, _) = meander.eval(x);
    final inv = 1 / math.sqrt(1 + f1 * f1);
    final ta = inv, tb = f1 * inv; // tangente en (a, b)
    final na = -tb, nb = ta; // normal de costado
    final p = _at(x + na * lat, f + nb * lat, t);
    (double, double, double) world(double a, double b) {
      final lx = a * dir.$1 - b * dir.$2, ly = a * dir.$2 + b * dir.$1;
      return (
        e1.$1 * lx + e2.$1 * ly,
        e1.$2 * lx + e2.$2 * ly,
        e1.$3 * lx + e2.$3 * ly,
      );
    }

    return (p: p, tangent: world(ta, tb), side: world(na, nb));
  }

  /// Los nichos y contrafuertes de las paredes (`cuevas_v3.md` §4.3).
  void _wallFeatures(double Function() next) {
    var x = -length / 2 + 2 + next() * featureMax;
    while (x < length / 2 - 2) {
      final sideSign = next() < 0.5 ? -1.0 : 1.0;
      final w = 0.5 * widthAt(x + length / 2);
      final hh = ratio * 2 * w;
      final floorT = -floorDepth * hh;
      if (next() < nicheShare) {
        // Nicho: se mete 0,5–1,8 u en la roca, en un tramo de 1,6–4,4 u.
        final hd = 0.5 + next() * 0.7;
        final hl = 0.8 + next() * 1.4;
        final hv = math.min((0.3 + next() * 0.15) * -floorT, -floorT / 2 - 0.15);
        final tm = floorT / 2 + (next() - 0.5) * (-floorT / 2 - hv) * 2 * 0.8;
        final at = onCurve(x, sideSign * (w + hd * 0.6), tm);
        niches.add(RoundedBox(at.p, [at.tangent, at.side, normal],
            (hl, hd, hv), math.min(0.25, 0.9 * math.min(hd, hv)), x));
      } else {
        // Contrafuerte: una costilla de roca que sale 0,3–0,8 u (≤ 30 % del
        // semiancho) de la pared, de piso a techo, angosta y de aristas
        // casi vivas (las anchas y redondas se leían como almohadones).
        final out = math.min(0.3 + next() * 0.5, 0.3 * w);
        const hd = 1.0;
        final hl = 0.3 + next() * 0.45;
        final hv = -floorT / 2 + 0.6;
        final at = onCurve(x, sideSign * (w + hd - out), floorT / 2);
        buttresses.add(RoundedBox(at.p, [at.tangent, at.side, normal],
            (hl, hd, hv), 0.12, x));
      }
      x += featureMin + next() * (featureMax - featureMin);
    }
  }

  /// Un punto del mundo a [a] a lo largo, [b] de costado y [t] desde el
  /// techo (en la normal del estrato).
  (double, double, double) _at(double a, double b, double t) {
    final lx = a * dir.$1 - b * dir.$2, ly = a * dir.$2 + b * dir.$1;
    var x = origin.$1 + e1.$1 * lx + e2.$1 * ly;
    var y = origin.$2 + e1.$2 * lx + e2.$2 * ly;
    var z = origin.$3 + e1.$3 * lx + e2.$3 * ly;
    // Corregir por la normal hasta la altura estratigráfica pedida (dos
    // pasos: |∇h| ≈ 1).
    for (var i = 0; i < 2; i++) {
      final off = ceiling + t - geology.strataHeight(x, y, z);
      x += normal.$1 * off;
      y += normal.$2 * off;
      z += normal.$3 * off;
    }
    return (x, y, z);
  }

  List<FallenBlock> _fallenBlocks() {
    final out = <FallenBlock>[];
    final g = geology;
    // El rumbo y el costado en el mundo.
    final tx = e1.$1 * dir.$1 + e2.$1 * dir.$2,
        ty = e1.$2 * dir.$1 + e2.$2 * dir.$2,
        tz = e1.$3 * dir.$1 + e2.$3 * dir.$2;
    final sx = -e1.$1 * dir.$2 + e2.$1 * dir.$1,
        sy = -e1.$2 * dir.$2 + e2.$2 * dir.$1,
        sz = -e1.$3 * dir.$2 + e2.$3 * dir.$1;
    final (nx, ny, nz) = normal;
    for (var a = -length / 2 + 3; a < length / 2 - 3; a += blockStep) {
      final roof = onCurve(a, 0, -0.1).p;
      if (g.fractureAt(roof.$1, roof.$2, roof.$3).distance > blockFracture) {
        continue;
      }
      final w = 0.5 * widthAt(a + length / 2);
      final floorT = -floorDepth * ratio * 2 * w;
      final n = 1 + (g.unit(seedOf(a, 0)) * 2).floor();
      for (var i = 0; i < n; i++) {
        double u(int k) => g.unit(seedOf(a, i * 7 + k));
        final hx = blockMin + u(1) * (blockMax - blockMin);
        final hy = blockMin + u(2) * (blockMax - blockMin) * 0.5;
        final hz = blockMin + u(3) * (blockMax - blockMin);
        final da = (u(4) - 0.5) * blockStep * 0.8;
        final db = (u(5) - 0.5) * 1.2 * w;
        // Medio enterrado en el sedimento.
        final c = onCurve(a + da, db, floorT + hy * 0.1).p;
        final yaw = u(6) * math.pi, tilt = (u(7) - 0.5) * 0.5;
        final cy = math.cos(yaw), sy2 = math.sin(yaw);
        // Ejes: girar el rumbo por yaw en el plano y tumbar por tilt.
        final ax = (tx * cy + sx * sy2, ty * cy + sy * sy2, tz * cy + sz * sy2);
        final bx0 = (-tx * sy2 + sx * cy, -ty * sy2 + sy * cy, -tz * sy2 + sz * cy);
        final ct = math.cos(tilt), st = math.sin(tilt);
        final bx = (bx0.$1 * ct + nx * st, bx0.$2 * ct + ny * st, bx0.$3 * ct + nz * st);
        final up = (-bx0.$1 * st + nx * ct, -bx0.$2 * st + ny * ct, -bx0.$3 * st + nz * ct);
        // Un plano que corta una esquina (en coordenadas del bloque, sobre
        // el octante de arriba): se ve partido, no una caja.
        final cx = u(8) < 0.5 ? 1.0 : -1.0, cz = u(9) < 0.5 ? 1.0 : -1.0;
        final cl = math.sqrt(cx * cx + 1 + cz * cz);
        out.add((
          c: c,
          axes: [ax, up, bx],
          half: (hx, hy, hz),
          cut: (cx / cl, 1 / cl, cz / cl),
          along: a + da,
        ));
      }
    }
    return out;
  }

  int seedOf(double a, int k) => ((a * 10).round() * 7919 + k * 131 + 977);

  /// El retroceso de la pared por erosión diferencial a la altura
  /// estratigráfica [h] (ver [bedSpacing]).
  double recessAt(double h, [double along = 0]) {
    double bed(int j) => j * bedSpacing + (geology.unit(j * 3 + 11) - 0.5) * 2 * bedJitter;
    var j = (h / bedSpacing).floor();
    if (bed(j) > h) j--;
    if (bed(j + 1) <= h) j++;
    double value(int j) {
      final mid = 0.5 * (bed(j) + bed(j + 1));
      final hard = geology.isHard(geology.layerAtHeight(mid));
      final u = geology.unit(j * 5 + 29);
      // Cada lámina se corre por su cuenta a lo largo del eje.
      final swing = bedSwing * _bed.getNoise2(along, j * 13.7);
      if (hard) return hardRecessMax * u + swing.abs() * 0.5;
      // En los estratos blandos alternan láminas más firmes (margas
      // calcáreas, casi no se retraen) y más blandas: de ahí las repisas.
      if (geology.unit(j * 13 + 3) < firmShare) {
        return hardRecessMax * u + swing.abs() * 0.5;
      }
      return softRecessMin + (softRecessMax - softRecessMin) * u + swing;
    }

    final r = value(j);
    // El borde más cercano y la lámina del otro lado.
    final lo = h - bed(j), hi = bed(j + 1) - h;
    final other = lo < hi ? value(j - 1) : value(j + 1);
    final dist = math.min(lo, hi);
    final diff = other - r;
    if (diff == 0) return r;
    // Rampa centrada en el borde, de pendiente [recessSlope].
    final halfWidth = diff.abs() / (2 * recessSlope);
    if (dist >= halfWidth) return r;
    final k = 0.5 * (1 - dist / halfWidth);
    return r + diff * k;
  }

  /// Las coordenadas locales de (px, py, pz): a lo largo del rumbo (a), de
  /// costado (b) y desde el techo en la normal del estrato (t).
  ({double a, double b, double t}) local(double px, double py, double pz) {
    final dx = px - origin.$1, dy = py - origin.$2, dz = pz - origin.$3;
    final lx = dx * e1.$1 + dy * e1.$2 + dz * e1.$3;
    final ly = dx * e2.$1 + dy * e2.$2 + dz * e2.$3;
    return (
      a: lx * dir.$1 + ly * dir.$2,
      b: -lx * dir.$2 + ly * dir.$1,
      t: geology.strataHeight(px, py, pz) - ceiling,
    );
  }

  /// El piso de sedimento a [a] u del medio (desde el techo, negativo).
  double floorAt(double a) =>
      -floorDepth * ratio * widthAt(a.clamp(-length / 2, length / 2) + length / 2);

  /// Las coordenadas de (px, py, pz) respecto de la galería, con el punto
  /// más cercano de la curva del eje (exacto, por Newton). Calcularlas una
  /// vez y pasarlas ([evaluate] `at:`) ahorra los Newton repetidos.
  GalleryCoords coords(double px, double py, double pz) {
    final l = local(px, py, pz);
    return (
      a: l.a,
      b: l.b,
      t: l.t,
      nearest: Meander.nearest(l.a, l.b, meander.eval),
    );
  }

  /// Dónde cae (a, b) a lo largo de la curva del eje.
  double alongOf(double a, double b) =>
      Meander.nearest(a, b, meander.eval).along;

  /// La distancia con signo a la pared (negativa en el aire).
  double distance(double px, double py, double pz) =>
      evaluate(px, py, pz).distance;

  /// Qué superficie es la más cercana en (px, py, pz), para pintar:
  /// la pared, el techo, el piso de sedimento o un bloque caído.
  GallerySurface surfaceAt(double px, double py, double pz) =>
      evaluate(px, py, pz).surface;

  /// La distancia y la superficie. [only]: los bloques a usar (por defecto
  /// todos; una cerradura saca los que caerían sobre el cañón).
  ({double distance, GallerySurface surface}) evaluate(
      double px, double py, double pz,
      {List<FallenBlock>? only, GalleryCoords? at}) {
    final c0 = at ?? coords(px, py, pz);
    final t = c0.t;
    final n = c0.nearest;
    final x = n.along, lat = n.lateral;
    final side = lat < 0 ? -1.0 : 1.0;
    final s = lat.abs();
    final v = x.clamp(-length / 2, length / 2) + length / 2;

    // La sección: un rectángulo de esquinas redondas (techo-pared
    // [roofRadius], piso-pared [floorRadius]) con el techo en el plano del
    // estrato y el piso de sedimento a −0,75 H. El semiancho W suma la
    // erosión de cada lámina (que también se corre a lo largo) y la
    // irregularidad, evaluadas a la altura recortada entre piso y techo:
    // adentro solo corren la pared de costado (|∇| = √(1 + W′²)) y afuera
    // no cambian.
    final w = 0.5 * widthAt(v);
    final hh = ratio * 2 * w;
    final floorT = -floorDepth * hh;
    final tc = t.clamp(floorT, 0.0);
    final wall = w +
        recessAt(tc + ceiling, x) +
        wallIrregularity *
            w *
            _wall.getNoise2(x, side * (w + tc) / wallStretch);
    final section =
        roundRect(s, t, wall, floorT, 0, roofRadius, floorRadius);
    var d = capEnds(section, x.abs() - length / 2);
    var kind = GallerySurface.wall;
    // Qué es: techo o piso si está más cerca de ellos que de la pared.
    final toWall = (s - wall).abs();
    if (t > floorT / 2 && t.abs() < toWall) kind = GallerySurface.roof;
    if (t < floorT / 2 && (t - floorT).abs() < toWall) {
      kind = t > floorT - 0.3 * hh && s < wall
          ? GallerySurface.sediment
          : GallerySurface.wall;
    }

    // La media caña del techo: un caño a lo largo de la curva, corrido de
    // costado, con el centro en el plano del techo.
    final ch = channel;
    final cx = lat - ch.lateral;
    var dc = math.sqrt(cx * cx + t * t) - ch.radius;
    dc = capEnds(dc, (x - 0.5 * (ch.from + ch.to)).abs() - 0.5 * (ch.to - ch.from));
    if (dc < d) {
      d = dc;
      kind = GallerySurface.roof;
    }

    // Nichos (aire): unión.
    for (final b in niches) {
      if ((b.along - x).abs() - b.reach > d) continue;
      final e = b.distance(px, py, pz);
      if (e < d) {
        d = e;
        kind = GallerySurface.wall;
      }
    }
    // Contrafuertes (roca).
    for (final b in buttresses) {
      if ((b.along - x).abs() - b.reach > -d) continue;
      final e = -b.distance(px, py, pz);
      if (e > d) {
        d = e;
        kind = GallerySurface.wall;
      }
    }

    // Bloques caídos.
    for (final bl in only ?? blocks) {
      // Un bloque es roca dentro del aire: d = max(d, −caja). Está a
      // ≥ |Δa| − 1,2 (su semidiagonal): si −caja no puede ganarle a d, no se
      // mira.
      if ((bl.along - x).abs() - 1.2 > -d) continue;
      final qx = px - bl.c.$1, qy = py - bl.c.$2, qz = pz - bl.c.$3;
      final (u1, u2, u3) = (bl.axes[0], bl.axes[1], bl.axes[2]);
      final kx = (qx * u1.$1 + qy * u1.$2 + qz * u1.$3).abs() - bl.half.$1;
      final ky = (qx * u2.$1 + qy * u2.$2 + qz * u2.$3).abs() - bl.half.$2;
      final kz = (qx * u3.$1 + qy * u3.$2 + qz * u3.$3).abs() - bl.half.$3;
      final ox = math.max(kx, 0.0), oy = math.max(ky, 0.0), oz = math.max(kz, 0.0);
      var box = math.sqrt(ox * ox + oy * oy + oz * oz) +
          math.min(math.max(kx, math.max(ky, kz)), 0.0);
      // La esquina cortada: un semiespacio a 0,3 de la suma de semilados
      // (se lleva casi un tercio del bloque).
      final lx2 = qx * u1.$1 + qy * u1.$2 + qz * u1.$3;
      final ly2 = qx * u2.$1 + qy * u2.$2 + qz * u2.$3;
      final lz2 = qx * u3.$1 + qy * u3.$2 + qz * u3.$3;
      final plane = lx2 * bl.cut.$1 + ly2 * bl.cut.$2 + lz2 * bl.cut.$3 -
          0.3 * (bl.half.$1 + bl.half.$2 + bl.half.$3);
      box = math.max(box, plane);
      if (-box > d) {
        d = -box;
        kind = GallerySurface.block;
      }
    }
    return (distance: d, surface: kind);
  }

  static double _dot((double, double, double) a, (double, double, double) b) =>
      a.$1 * b.$1 + a.$2 * b.$2 + a.$3 * b.$3;

  static int _mix(int a, int b) {
    var h = (a * 0x27D4EB2D) ^ (b * 0x165667B1);
    h = ((h ^ (h >> 15)) * 0x2C1B3C6D) & 0x7FFFFFFF;
    return h ^ (h >> 13);
  }
}

/// Las superficies de una galería (para pintarlas).
enum GallerySurface { wall, roof, sediment, block }

/// Un bloque caído: centro, ejes (en el mundo), semilados, la normal (en
/// sus ejes) del plano que le corta una esquina y su posición a lo largo
/// del rumbo de la galería (para descartar rápido).
typedef FallenBlock = ({
  (double, double, double) c,
  List<(double, double, double)> axes,
  (double, double, double) half,
  (double, double, double) cut,
  double along,
});

/// Coordenadas respecto de una galería: a lo largo del rumbo (a), de
/// costado (b), desde el techo (t) y el punto más cercano de la curva.
typedef GalleryCoords = ({
  double a,
  double b,
  double t,
  ({double lateral, double along}) nearest,
});
