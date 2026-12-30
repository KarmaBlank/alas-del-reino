import 'dart:math' as math;

/// La forma de roca de las paredes de cueva (`cuevas_v2.md` §14): bloques
/// con repisas en lugar de un tubo liso. Cada capa de ~1 u entra o sale
/// un poco según un ruido suave en el plano; el cambio de una capa a la
/// otra es corto, así que se lee el canto. Solo **agrega** roca (nunca
/// abre): lo que una esfera no toca sigue sin tocarse, y los diques y los
/// lechos de los lagos quedan enteros. Pura: la misma en la malla, la
/// física y todas las máquinas. Dart puro.
abstract final class RockShape {
  /// Prendida. `ALAS_ROCA=0` la apaga para comparar (`caveFieldOf`).
  static bool on = true;

  /// El ancho y el alto de un bloque (u), la junta entre dos (en bloques)
  /// y lo inclinado de sus caras.
  static const block = 2.3, layer = 1.3, joint = 0.14, tilt = 0.9;

  /// Cuánta roca agrega como mucho: en los túneles, esta parte del radio;
  /// en las cuevas de ruido, estas u.
  static const tunnel = 0.42, cavern = 0.75;

  static double _x = double.nan, _y = 0, _z = 0, _v = 0;

  /// Cuánto sobresale la roca, de 0 a 1, en (x, y, z).
  ///
  /// La piedra se parte en bloques: puntos al azar, uno por casilla
  /// (Voronoi), más anchos que altos. Cada bloque sale o se mete lo suyo y
  /// tiene la cara un poco inclinada; en la junta se pasa de uno al otro
  /// en [joint] casillas, así que se lee el canto. [fine]: cuántas veces
  /// más chicos.
  static double at(double x, double y, double z, [double fine = 1]) {
    if (x == _x && y == _y && z == _z && fine == _fine) return _v;
    _fine = fine;
    _x = x;
    _y = y;
    _z = z;
    // Aplastado en lo vertical: sobre la esfera de 12 500 u, la altura
    // escalada.
    final len = math.sqrt(x * x + y * y + z * z);
    final k = (_radius + (len - _radius) * (block / layer)) / len / block * fine;
    final px = x * k, py = y * k, pz = z * k;
    // Con el punto a menos de 0,25 del centro de su casilla, los 8 más
    // cercanos alcanzan.
    final i = (px - 0.5).floor(), j = (py - 0.5).floor(), l = (pz - 0.5).floor();
    var d1 = 1e9, d2 = 1e9, v1 = 0.0, v2 = 0.0;
    for (var c = 0; c < 8; c++) {
      final a = i + (c & 1), b = j + ((c >> 1) & 1), e = l + (c >> 2);
      final h = _bits(a, b, e, 7);
      final dx = px - a - 0.25 - 0.5 * ((h & 255) / 255);
      final dy = py - b - 0.25 - 0.5 * (((h >> 8) & 255) / 255);
      final dz = pz - e - 0.25 - 0.5 * (((h >> 16) & 255) / 255);
      final d = dx * dx + dy * dy + dz * dz;
      if (d >= d2) continue;
      final q = _bits(a, b, e, 8);
      final v = (q & 255) / 255 +
          tilt *
              (dx * (((q >> 8) & 255) / 127.5 - 1) +
                  dy * (((q >> 16) & 255) / 127.5 - 1) +
                  dz * (((q >> 4) & 255) / 127.5 - 1));
      if (d < d1) {
        d2 = d1;
        v2 = v1;
        d1 = d;
        v1 = v;
      } else {
        d2 = d;
        v2 = v;
      }
    }
    final s = _unit((math.sqrt(d2) - math.sqrt(d1)) / joint);
    return _v = _unit(v1 * (0.5 + 0.5 * s) + v2 * (0.5 - 0.5 * s));
  }

  /// Entre 0 y 1, sin `clamp` (deja basura, `rendimiento.md` §10.21).
  static double _unit(double x) => x <= 0 ? 0.0 : (x > 1 ? 1.0 : x);

  static double _fine = 1;
  static const _radius = 12500.0;

  /// Cuánto queda de [cavern] en un punto de una cueva de ruido con [air]
  /// de hueco si 0,6 u más arriba hay [up]: entero en paredes y techo, casi
  /// nada en el piso (se camina).
  static double wall(double air, double up) {
    final f = ((up - air) / 0.6 - 0.25) / 0.45;
    return 1 - 0.9 * _unit(f);
  }

  /// Lo que se funden dos esferas seguidas de un túnel (sin sus anillos) y
  /// cuántas veces más chicos son sus bloques.
  static const blend = 0.45, tunnelFine = 1.9;

  /// La densidad [f] con un túnel de centro (cx, cy, cz) y esfera
  /// [radius] en (x, y, z). El piso queda como lo dejó la esfera (las
  /// bajadas se suben caminando, `salida_caminable_test`): los bloques
  /// empiezan a media pared y van enteros arriba.
  static double carve(double f, double x, double y, double z, double cx,
      double cy, double cz, double radius) {
    final dx = x - cx, dy = y - cy, dz = z - cz;
    var d = math.sqrt(dx * dx + dy * dy + dz * dz) - radius;
    if (d >= f + blend) return f;
    final v = (dx * cx + dy * cy + dz * cz) /
        math.sqrt(cx * cx + cy * cy + cz * cz);
    final w = _unit((v / radius + 0.4) / 0.5);
    // El piso, ni fundido: no se adelgaza sobre una caverna de abajo.
    if (w <= 0.01) return math.min(f, d);
    if (d > -tunnel * radius) {
      d += tunnel * radius * w * at(x, y, z, tunnelFine);
    }
    return -_smax(-f, -d, blend * w);
  }

  /// La distancia [d] a la pared de una sala aplanada con bloques en las
  /// paredes altas y el techo: de un cuarto de su alto [rise] para abajo
  /// queda como está (ahí van el piso, las flores y la poza).
  static double hall(double d, double x, double y, double z, double len,
      double cx, double cy, double cz, double rise) {
    if (d >= 0 || d < -cavern) return d;
    final v = (x * cx + y * cy + z * cz) / math.sqrt(cx * cx + cy * cy + cz * cz) -
        math.sqrt(cx * cx + cy * cy + cz * cz);
    final w = _unit(v / rise * 2.5);
    return w == 0 ? d : d + cavern * 0.8 * w * at(x, y, z);
  }

  static double _smax(double a, double b, double k) {
    final h = math.max(k - (a - b).abs(), 0.0) / k;
    return math.max(a, b) + h * h * k * 0.25;
  }

  static int _bits(int a, int b, int c, int d) {
    var h = (a * 0x1F1F1F1F) ^
        (b * 0x27D4EB2D) ^
        (c * 0x165667B1) ^
        (d * 0x1E3779B1);
    h &= 0x7FFFFFFF;
    h = ((h ^ (h >> 15)) * 0x2C1B3C6D) & 0x7FFFFFFF;
    h = ((h ^ (h >> 12)) * 0x297A2D39) & 0x7FFFFFFF;
    return h ^ (h >> 15);
  }
}
