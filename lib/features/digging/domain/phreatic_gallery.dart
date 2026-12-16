import 'dart:math' as math;

import 'package:flutter_scene/noise.dart';

import 'cave_geology.dart';

/// Una galería freática (`cuevas_v3.md` §4, etapa 2): el agua disolvió el
/// estrato blando justo debajo de uno duro, así que el **techo es el plano
/// del estrato** (plano, inclinado con el pliegue) y la sección es ancha y
/// baja, con el piso redondeado.
///
/// - **Eje:** sigue el rumbo de la familia principal de fracturas, con un
///   serpenteo suave; horizontal en el plano y a la altura del estrato.
/// - **Sección** (lateral `s`, vertical `t` desde el techo): un estadio de
///   ancho [minWidth]–[maxWidth] u y alto [minRatio]–[maxRatio] del ancho,
///   cortado arriba por el plano del estrato (`t ≤ 0`).
/// - **Paredes** con una irregularidad de hasta [wallIrregularity] del
///   semiancho (onda [wallWave] u); el techo queda liso (es el plano de estratificación).
///
/// [distance] es un SDF: negativo en el aire, |∇| ≈ 1 cerca de la pared
/// (las piezas son SDF exactos y se combinan con `max`).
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
    baseWidth = minWidth + widthSwing + next() * (maxWidth - minWidth - 2 * widthSwing);
    _width = FastNoiseLite(seed: g.seed * 131 + id * 7 + 1)
      ..noiseType = NoiseType.openSimplex2
      ..frequency = 1 / widthWave;
    _wall = FastNoiseLite(seed: g.seed * 131 + id * 7 + 2)
      ..noiseType = NoiseType.openSimplex2
      ..frequency = 1 / wallWave;
    _meander = FastNoiseLite(seed: g.seed * 131 + id * 7 + 3)
      ..noiseType = NoiseType.openSimplex2
      ..frequency = 1 / meanderWave;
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
  }

  // Constantes del spec (§4).
  static const minWidth = 3.0, maxWidth = 6.0;
  static const minRatio = 0.4, maxRatio = 0.7;
  static const step = 1.5;

  /// El serpenteo: el eje se corre de costado hasta [meanderAmp] u (onda
  /// [meanderWave] u). Suave a propósito: la distancia lateral es la de
  /// primer orden, (b − f(a)) / √(1 + f′²), y su error crece con f″.
  static const meanderWave = 50.0, meanderAmp = 1.5;
  static const widthWave = 60.0, widthSwing = 0.6;
  static const wallWave = 9.0, wallIrregularity = 0.15;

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

  late final FastNoiseLite _width, _wall, _meander;

  /// El corrimiento lateral del eje a [a] u del medio.
  double meanderAt(double a) => meanderAmp * _meander.getNoise2(a, 0);

  /// El ancho en el punto del eje a [v] u del principio.
  /// Varía ±[widthSwing] u alrededor de [baseWidth], despacio: un ancho
  /// que cambia rápido rompe el SDF (|∇| > 1,1).
  double widthAt(double v) => baseWidth + widthSwing * _width.getNoise2(v, 0);

  /// La distancia con signo a la pared (negativa en el aire).
  double distance(double px, double py, double pz) {
    final dx = px - origin.$1, dy = py - origin.$2, dz = pz - origin.$3;
    final lx = dx * e1.$1 + dy * e1.$2 + dz * e1.$3;
    final ly = dx * e2.$1 + dy * e2.$2 + dz * e2.$3;
    // A lo largo (a) y de costado (b) respecto del rumbo.
    final a = lx * dir.$1 + ly * dir.$2;
    final b = -lx * dir.$2 + ly * dir.$1;
    final f = meanderAt(a);
    final slope = (meanderAt(a + 0.5) - meanderAt(a - 0.5));
    final lateral = (b - f) / math.sqrt(1 + slope * slope);
    final side = lateral < 0 ? -1.0 : 1.0;
    // Las puntas: tapa redonda.
    final over = math.max(0.0, a.abs() - length / 2);
    final s = math.sqrt(lateral * lateral + over * over);
    final bestV = a.clamp(-length / 2, length / 2) + length / 2;
    // Vertical: desde el techo (el plano del estrato), positivo arriba.
    final t = geology.strataHeight(px, py, pz) - ceiling;

    // El estadio: semiancho w, alto H; un segmento horizontal de radio
    // r = 0,65 H con su centro a −0,35 H (el techo lo corta): piso ancho y
    // casi plano, paredes que suben empinadas hasta el techo plano. El
    // círculo pasa 0,3 H sobre el techo (≥ 0,24 w), más que la irregularidad
    // (0,15 w): el techo nunca baja del plano del estrato.
    final w = 0.5 * widthAt(bestV);
    final hh = ratio * 2 * w;
    final r = 0.65 * hh;
    final half = math.max(0.0, w - 0.548 * hh);
    final ex = math.max(0.0, s - half);
    final ey = t + 0.35 * hh;
    var body = math.sqrt(ex * ex + ey * ey) - r;
    // Irregularidad de las paredes (no del techo), sobre la pared misma: el
    // ruido depende de dónde cae el punto en la pared (a lo largo del eje y
    // el arco desde el medio del piso), que no cambia al alejarse por la
    // normal. Así su gradiente queda ⟂ al de la pared y |∇| sigue cerca de 1.
    final around = side *
        (ex > 0 ? half + r * math.atan2(ex, -ey) : math.min(s, half));
    body -= wallIrregularity * w * _wall.getNoise2(bestV, around);
    // El techo: el plano del estrato.
    return math.max(body, t);
  }

  static double _dot((double, double, double) a, (double, double, double) b) =>
      a.$1 * b.$1 + a.$2 * b.$2 + a.$3 * b.$3;

  static int _mix(int a, int b) {
    var h = (a * 0x27D4EB2D) ^ (b * 0x165667B1);
    h = ((h ^ (h >> 15)) * 0x2C1B3C6D) & 0x7FFFFFFF;
    return h ^ (h >> 13);
  }
}
