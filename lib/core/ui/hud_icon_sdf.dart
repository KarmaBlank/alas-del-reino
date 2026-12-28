import 'dart:math' as math;
import 'dart:typed_data';

/// Íconos del HUD por fórmulas (`docs/specs/iconografia.md`): cada uno
/// es un campo de distancia con signo (SDF) 2D armado con primitivas y
/// operaciones (unión, resta, intersección, redondeo). El contorno, el
/// halo y el brillo salen del mismo campo. Dart puro: se prueba y se
/// rasteriza sin motor.
///
/// Coordenadas: grilla de 24 × 24 con el origen en el centro, x a la
/// derecha e y **hacia arriba** (como en las fórmulas).
enum HudIcon { vida, estamina, hambre, armadura, complemento, mana }

/// Distancia con signo: < 0 adentro.
typedef Sdf = double Function(double x, double y);

/// Grosor del contorno y del halo (§2 I3), en unidades de la grilla.
const hudIconStroke = 1.7, hudIconHalo = 1.2;

/// Colores (ARGB) de la UI (`ui_tokens.dart`) y de los estados (§2 I5).
abstract final class HudIconPalette {
  static const ink = 0xFF3D2E1F;
  static const paper = 0xFFF5EBD1;
  static const vida = 0xFFD9473F;
  static const estamina = 0xFF7BC25A;
  static const hambre = 0xFFD9A441;
  static const armadura = 0xFF8FA3B5;
  static const complemento = 0xFFE0A63A;
  static const gema = 0xFF3FA39A;
  static const mana = 0xFF4A9BF0;
}

// --- Primitivas (Inigo Quilez, «2D distance functions») ---------------

double _len(double x, double y) => math.sqrt(x * x + y * y);

/// Círculo de radio [r] con centro en ([cx], [cy]).
double sdCircle(double x, double y, double cx, double cy, double r) =>
    _len(x - cx, y - cy) - r;

/// Elipse de semiejes [a] (a lo largo de [angle]) y [b], centro (cx, cy).
/// Aproximada: (|p/ab| − 1)·min(a, b); exacta en el borde.
double sdEllipse(double x, double y, double cx, double cy, double a, double b,
    double angle) {
  final c = math.cos(angle), s = math.sin(angle);
  final u = (x - cx) * c + (y - cy) * s, v = -(x - cx) * s + (y - cy) * c;
  return (_len(u / a, v / b) - 1) * math.min(a, b);
}

/// Cápsula de radios distintos: de (ax, ay) con radio [ra] a (bx, by)
/// con radio [rb] (`sdUnevenCapsule`, en cualquier dirección).
double sdTaperedSegment(double x, double y, double ax, double ay, double bx,
    double by, double ra, double rb) {
  final dx = bx - ax, dy = by - ay, h = _len(dx, dy);
  final ux = dx / h, uy = dy / h;
  // Al eje del tramo: q.x de costado, q.y a lo largo.
  final px = x - ax, py = y - ay;
  final qy = px * ux + py * uy, qx = (px * uy - py * ux).abs();
  final b = (ra - rb) / h, a = math.sqrt(1 - b * b);
  final k = qx * -b + qy * a; // cruz con (−b, a)
  if (k < 0) return _len(qx, qy) - ra;
  if (k > a * h) return _len(qx, qy - h) - rb;
  return qx * a + qy * b - ra;
}

/// Polígono cerrado (`sdPolygon`, exacto): distancia al borde más
/// cercano, con signo por la regla del número de vueltas.
double sdPolygon(double x, double y, List<(double, double)> v) {
  var d = double.infinity;
  var inside = false;
  for (var i = 0, j = v.length - 1; i < v.length; j = i, i++) {
    final (ax, ay) = v[j];
    final (bx, by) = v[i];
    final ex = bx - ax, ey = by - ay, wx = x - ax, wy = y - ay;
    final h = ((wx * ex + wy * ey) / (ex * ex + ey * ey)).clamp(0.0, 1.0);
    d = math.min(d, _len(wx - ex * h, wy - ey * h));
    if ((ay > y) != (by > y) && x < ax + (y - ay) * ex / ey) inside = !inside;
  }
  return inside ? -d : d;
}

/// Corazón (`sdHeart`): dos círculos de radio √2/4 en (±¼, ¾) y la cuña
/// hasta la punta (0, 0); alto ≈ 1,1.
double sdHeart(double x, double y) {
  x = x.abs();
  double dot2(double a, double b) => a * a + b * b;
  if (y + x > 1) return math.sqrt(dot2(x - 0.25, y - 0.75)) - math.sqrt2 / 4;
  final m = 0.5 * math.max(x + y, 0.0);
  return math.sqrt(math.min(dot2(x, y - 1), dot2(x - m, y - m))) *
      (x - y).sign;
}

/// Arco de circunferencia de (ax, ay) a (bx, by) que se comba [bulge]
/// hacia la derecha del avance; grosor 0 (el contorno le da el ancho).
double sdArc(double x, double y, double ax, double ay, double bx, double by,
    double bulge) {
  final mx = (ax + bx) / 2, my = (ay + by) / 2;
  final dx = bx - ax, dy = by - ay, l = _len(dx, dy);
  // La comba va a la derecha del avance; el centro, del otro lado.
  final ux = dy / l, uy = -dx / l;
  final half = l / 2;
  final r = (half * half + bulge * bulge) / (2 * bulge);
  final cx = mx - ux * (r - bulge), cy = my - uy * (r - bulge);
  // Del lado de la comba (más allá de la cuerda), la circunferencia; del
  // otro, la punta más cercana.
  if ((x - mx) * ux + (y - my) * uy >= 0) return (_len(x - cx, y - cy) - r).abs();
  return math.min(_len(x - ax, y - ay), _len(x - bx, y - by));
}

// --- Operaciones ------------------------------------------------------

double opUnion(double a, double b) => math.min(a, b);
double opSubtract(double a, double b) => math.max(a, -b);
double opIntersect(double a, double b) => math.max(a, b);
double opRound(double d, double r) => d - r;

// --- Los íconos -------------------------------------------------------

/// Una capa: su campo, su relleno (y el de la mitad x > 0, si es de dos
/// tonos) y si lleva brillo.
class HudIconLayer {
  const HudIconLayer(this.sdf, this.fill, {this.fillRight, this.glint = false});

  final Sdf sdf;
  final int fill;
  final int? fillRight;
  final bool glint;
}

/// Las capas de [icon], de abajo arriba (§3 de la spec: las fórmulas).
List<HudIconLayer> hudIconLayers(HudIcon icon, {bool mono = false}) {
  const p = HudIconPalette.paper;
  int fill(int c) => mono ? p : c;
  switch (icon) {
    case HudIcon.vida:
      // Corazón de 15,3 de escala con la punta en y = −8,6.
      const k = 15.3, tip = -8.6;
      return [
        HudIconLayer((x, y) => sdHeart(x / k, (y - tip) / k) * k,
            fill(HudIconPalette.vida),
            glint: true),
      ];
    case HudIcon.estamina:
      // Rayo clásico de bordes rectos: polígono de 7 vértices que salen
      // de 8 parámetros (§3.3). Corte recto arriba (como el escudo),
      // flancos con pendiente k, escalón y punta aguda abajo.
      final verts = hudBoltVertices();
      return [
        HudIconLayer((x, y) => opRound(sdPolygon(x, y, verts), hudBoltRound),
            fill(HudIconPalette.estamina),
            glint: true),
      ];
    case HudIcon.hambre:
      // Hueso: cápsula de (1,2; −1,2) a (5,2; −5,2), radio 1,8, y dos
      // cóndilos de radio 2,1 en su punta, a 1,7 de costado (⊥ al hueso).
      const ex = 5.2, ey = -5.2, off = 1.7 / math.sqrt2;
      double bone(double x, double y) => opUnion(
          sdTaperedSegment(x, y, 1.2, -1.2, ex, ey, 1.8, 1.8),
          opUnion(sdCircle(x, y, ex + off, ey + off, 2.1),
              sdCircle(x, y, ex - off, ey - off, 2.1)));
      // Carne: elipse de semiejes 7 × 5,2 a −45° (hacia el hueso), con
      // centro en (−2,8; 2,8); deja ver 3 unidades de hueso.
      double meat(double x, double y) =>
          sdEllipse(x, y, -2.8, 2.8, 7.0, 5.2, -math.pi / 4);
      return [
        HudIconLayer(bone, p),
        HudIconLayer(meat, fill(HudIconPalette.hambre), glint: true),
      ];
    case HudIcon.armadura:
      // Ojiva: dos círculos de radio R = 22,43 con centro en (±14,63;
      // 8,4) (lados verticales arriba en x = ±7,8 y punta en (0; −8,6)),
      // cortados por el semiplano y < 8,4; redondeo 1 (la intersección
      // deja una punta y el halo saldría en cuña).
      const r = 22.43, c = 14.63, top = 8.4, round = 1.0;
      return [
        HudIconLayer(
          (x, y) => opRound(
              opIntersect(
                  opIntersect(sdCircle(x, y, c, top, r - round),
                      sdCircle(x, y, -c, top, r - round)),
                  y - (top - round)),
              round),
          fill(HudIconPalette.armadura),
          fillRight: mono ? 0xFFC9BFAE : _shade(HudIconPalette.armadura, 0.78),
          glint: true,
        ),
      ];
    case HudIcon.complemento:
      // Medallón: anillo = círculo(6,6) − círculo(3,4) en (0; −2,8);
      // gema: círculo(2,6); cordón: dos arcos de (∓6; 9,4) a (0; 3,4)
      // que se comban 1,2 hacia afuera y abajo, como un cordón que cuelga.
      const cy = -2.8;
      return [
        HudIconLayer(
            (x, y) => sdArc(-x.abs(), y, -6, 9.4, 0, 3.4, 1.2),
            HudIconPalette.ink),
        HudIconLayer(
            (x, y) => opSubtract(
                sdCircle(x, y, 0, cy, 6.6), sdCircle(x, y, 0, cy, 3.4)),
            fill(HudIconPalette.complemento),
            glint: true),
        HudIconLayer((x, y) => sdCircle(x, y, 0, cy, 2.6),
            mono ? HudIconPalette.ink : HudIconPalette.gema,
            glint: true),
      ];
    case HudIcon.mana:
      // Gota: círculo ∪ cuña tangente hasta la punta (§3.3).
      final drop = hudDropShape();
      return [
        HudIconLayer(
            (x, y) => opRound(
                opUnion(sdCircle(x, y, 0, drop.cy, drop.r),
                    sdPolygon(x, y, drop.wedge)),
                hudDropRound),
            fill(HudIconPalette.mana),
            glint: true),
      ];
  }
}

/// Redondeo de la punta de la gota.
const hudDropRound = 0.4;

/// La gota (§3.3): círculo de radio [r] con centro en (0, [cy]) y la cuña
/// desde la punta (0, [tipY]) hasta los dos puntos de tangencia, que
/// salen de sen α = r / (tipY − cy). La cuña cierra en el centro.
({double cy, double r, List<(double, double)> wedge}) hudDropShape({
  double cy = -2.6,
  double r = 6.4,
  double tipY = 8.6,
}) {
  final l = tipY - cy, sinA = r / l, cosA = math.sqrt(1 - sinA * sinA);
  // Tangencia: a distancia l·cos α de la punta, girada α del eje.
  final tl = l * cosA;
  final px = tl * sinA, py = tipY - tl * cosA;
  return (
    cy: cy,
    r: r,
    wedge: [(0.0, tipY), (px, py), (0.0, cy), (-px, py)],
  );
}

int _shade(int argb, double k) {
  int ch(int s) => (((argb >> s) & 0xFF) * k).round().clamp(0, 255);
  return 0xFF000000 | ch(16) << 16 | ch(8) << 8 | ch(0);
}

/// Color de un punto (ARGB; alfa 0 si no hay nada), en la grilla con y
/// hacia arriba.
int hudIconSample(List<HudIconLayer> layers, double x, double y,
    {double halo = hudIconHalo}) {
  const half = hudIconStroke / 2;
  var d = double.infinity;
  for (final l in layers) {
    d = math.min(d, l.sdf(x, y));
  }
  if (d >= half + halo) return 0;
  var color = HudIconPalette.paper; // el halo
  for (final l in layers) {
    final ld = l.sdf(x, y);
    if (ld >= half) continue;
    if (ld > -half) {
      color = HudIconPalette.ink;
      continue;
    }
    color = l.fillRight != null && x > 0 ? l.fillRight! : l.fill;
    if (l.glint) {
      // Brillo: una franja adentro del borde (−3,6 < d < −1,4) donde el
      // gradiente mira a la luz (arriba a la izquierda).
      const e = 0.05;
      final gx = l.sdf(x + e, y) - l.sdf(x - e, y);
      final gy = l.sdf(x, y + e) - l.sdf(x, y - e);
      final g = _len(gx, gy);
      if (g > 1e-9 && ld > -3.6 && ld < -1.4) {
        final facing = (-gx * 0.7071 + gy * 0.7071) / g;
        if (facing > 0.75) color = _mix(color, HudIconPalette.paper, 0.85);
      }
    }
  }
  return color;
}

int _mix(int a, int b, double t) {
  int ch(int s) =>
      ((((a >> s) & 0xFF) * (1 - t)) + (((b >> s) & 0xFF) * t)).round();
  return 0xFF000000 | ch(16) << 16 | ch(8) << 8 | ch(0);
}

/// Rasteriza [icon] a [size] × [size] px, RGBA con alfa **premultiplicado**
/// (el formato de `decodeImageFromPixels`), con [ss] × [ss] muestras por
/// píxel para el borde.
Uint8List rasterHudIcon(HudIcon icon, int size,
        {bool mono = false, int ss = 4}) =>
    rasterIconLayers(hudIconLayers(icon, mono: mono), size, ss: ss);

/// Lo mismo para cualquier lista de capas (los íconos de equipo).
Uint8List rasterIconLayers(List<HudIconLayer> layers, int size,
    {int ss = 4, double halo = hudIconHalo}) {
  final out = Uint8List(size * size * 4);
  final k = 24 / size;
  for (var py = 0; py < size; py++) {
    for (var px = 0; px < size; px++) {
      var r = 0.0, g = 0.0, b = 0.0, a = 0.0;
      for (var j = 0; j < ss; j++) {
        for (var i = 0; i < ss; i++) {
          final gx = (px + (i + 0.5) / ss) * k - 12;
          final gy = 12 - (py + (j + 0.5) / ss) * k;
          final c = hudIconSample(layers, gx, gy, halo: halo);
          if (c == 0) continue;
          r += (c >> 16) & 0xFF;
          g += (c >> 8) & 0xFF;
          b += c & 0xFF;
          a += 255;
        }
      }
      final n = (ss * ss).toDouble();
      final o = (py * size + px) * 4;
      out[o] = (r / n).round();
      out[o + 1] = (g / n).round();
      out[o + 2] = (b / n).round();
      out[o + 3] = (a / n).round();
    }
  }
  return out;
}

/// Redondeo de las esquinas del rayo: apenas (0,5).
const hudBoltRound = 0.5;

/// Vértices del rayo (§3.3), en orden horario desde arriba a la izquierda:
/// - arriba, un corte horizontal en y = [top] de ancho [width] desde
///   x = [left];
/// - los flancos del bloque de arriba bajan con pendiente [k] (x que se
///   corre a la izquierda por unidad que baja: cot 63°);
/// - el escalón: a la derecha en y = [stepRight] sale [jog] hacia afuera;
///   a la izquierda en y = [stepLeft] entra [jog];
/// - la punta en ([tipX], [tipY]).
List<(double, double)> hudBoltVertices({
  double top = 9.0,
  double width = 8.0,
  double left = -2.2,
  double k = 0.51,
  double stepRight = 1.2,
  double stepLeft = -0.6,
  double jog = 5.2,
  double tipX = -4.0,
  double tipY = -8.8,
}) {
  final p1 = (left, top);
  final p2 = (left + width, top);
  final p3 = (left + width - k * (top - stepRight), stepRight);
  final p4 = (p3.$1 + jog, stepRight);
  final p5 = (tipX, tipY);
  final p7 = (left - k * (top - stepLeft), stepLeft);
  final p6 = (p7.$1 + jog, stepLeft);
  return [p1, p2, p3, p4, p5, p6, p7];
}
