part of 'piece_meshes.dart';

// La energía (`energia_y_maquinas.md` §8): molino, rueda, poste y taladro.
// Aquí lo quieto; lo que gira ([EnergyPart]) lo dibuja aparte la energía.
// Unidades de modelo (× 1,5 en el mundo), +z al frente.

/// Lo que se mueve, cada parte con su origen en el eje de giro.
enum EnergyPart {
  /// Las cuatro aspas: giran en z.
  sails,

  /// El capuchón del molino, con el eje hacia +z.
  cap,

  /// La rueda de agua: gira en z.
  wheel,

  /// El cabezal del taladro: apunta a +z.
  head,

  /// La barrena: gira en z y avanza hacia +z.
  bit,
}

/// Dónde va cada parte sobre el pie de su pieza (modelo).
abstract final class EnergyMounts {
  static const millAxle = 2.22, millNose = 0.36, wheelAxle = 0.42;
  static const drillHead = 0.62;

  /// La boca del fuego y la punta de la chimenea de la caldera (x, y, z).
  static const fireY = 0.15, fireZ = 0.25, smokeX = -0.14, smokeY = 1.0;

  /// Cuánto se aparta el carrete del eje, hacia el costado (modelo).
  static double tieSide(String type) => switch (type) {
        Pieces.caldera => 0.38,
        Pieces.molino => 0.25,
        _ => 0,
      };

  /// Dónde se ata el hilo (alto, modelo).
  static double tie(String type) => switch (type) {
        Pieces.corazonTorre => 0.72,
        Pieces.caldera => 0.5,
        Pieces.molino => 1.5,
        Pieces.ruedaAgua => 0.86,
        Pieces.posteHilo => 1.5,
        Pieces.posteHierro => 2.4,
        Pieces.taladro => 0.9,
        _ => (Pieces.of(type)?.modelHeight ?? 0.3) + 0.02,
      };
}

final _amber = Vector3(1.0, 0.74, 0.32);
final _canvas = Vector3(0.88, 0.82, 0.68);

/// Un tronco de cono con caras planas y vetas (tablas) entre dos alturas.
void _enTower(MeshBuilder b, double r0, double r1, double y0, double y1,
    int rows, Vector3 color, double mark) {
  for (var k = 0; k < rows; k++) {
    double r(double t) => r0 + (r1 - r0) * t;
    final a = k / rows, c = (k + 1) / rows;
    final h = y1 - y0;
    // Cada hilera monta un poco sobre la de abajo, como tejuelas.
    PieceMeshes._cylinder(b, r(a) + 0.012, r(c), y0 + h * a, y0 + h * c, 8,
        color * (0.9 + 0.14 * _v2Hash(k, 211)), mark);
  }
}

void _enMill(MeshBuilder b) {
  // Zócalo de piedra en dos hiladas.
  PieceMeshes._cylinder(b, 0.4, 0.38, -PieceMeshes.skirt * 2, 0.14, 8,
      PieceMeshes._stone * 0.82, SurfaceMark.stone);
  PieceMeshes._cylinder(b, 0.37, 0.35, 0.14, 0.28, 8,
      PieceMeshes._stone * 0.96, SurfaceMark.stone);
  _enTower(b, 0.32, 0.2, 0.28, 2.08, 9, PieceMeshes._woodLight,
      SurfaceMark.bark);
  // Aro de arriba, donde se apoya el capuchón.
  PieceMeshes._cylinder(b, 0.23, 0.23, 2.05, 2.1, 8, PieceMeshes._woodDark,
      SurfaceMark.plain);
  // Puerta y dos ventanitas.
  PieceMeshes.box(b, Vector3(-0.085, 0.0, 0.3), Vector3(0.085, 0.42, 0.385),
      PieceMeshes._woodDark, SurfaceMark.bark);
  PieceMeshes.box(b, Vector3(-0.065, 0.02, 0.38), Vector3(0.065, 0.39, 0.392),
      PieceMeshes._wood, SurfaceMark.bark);
  for (final (y, z) in const [(0.98, 0.262), (1.5, 0.228)]) {
    PieceMeshes.box(b, Vector3(-0.05, y, z - 0.05), Vector3(0.05, y + 0.12, z),
        PieceMeshes._woodDark, SurfaceMark.plain);
    PieceMeshes.box(b, Vector3(-0.034, y + 0.016, z - 0.04),
        Vector3(0.034, y + 0.104, z + 0.004), PieceMeshes._glow,
        SurfaceMark.plain);
  }
  _enBobbin(b, Vector3(0.25, 1.5, 0));
}

/// El carrete de cobre donde se ata el hilo.
void _enBobbin(MeshBuilder b, Vector3 at) {
  final m = MeshBuilder();
  PieceMeshes._cylinder(m, 0.05, 0.05, -0.055, -0.04, 8, PieceMeshes._copper,
      SurfaceMark.plain);
  PieceMeshes._cylinder(m, 0.028, 0.028, -0.04, 0.04, 8, _amber,
      SurfaceMark.plain);
  PieceMeshes._cylinder(m, 0.05, 0.05, 0.04, 0.055, 8, PieceMeshes._copper,
      SurfaceMark.plain);
  PieceMeshes._appendTransformed(
      b, m.build(), Matrix4.translationValues(at.x, at.y, at.z));
}

/// La caldera: hogar de piedra con la boca al frente, olla de cobre con
/// zunchos, chimenea y el carrete donde nace el hilo.
void _enBoiler(MeshBuilder b) {
  const s = 0.29, m = 0.3;
  final stone = PieceMeshes._stone;
  void block(double x0, double x1, double y0, double y1, double z0, double z1,
          int k) =>
      PieceMeshes.box(b, Vector3(x0, y0, z0), Vector3(x1, y1, z1),
          stone * (0.8 + 0.2 * _v2Hash(k, 229)), SurfaceMark.stone);
  block(-s - 0.03, s + 0.03, -PieceMeshes.skirt * 2, 0.05, -s - 0.03, s + 0.03,
      0);
  // Dos lados y el fondo por hiladas trabadas; al frente, la boca.
  for (var row = 0; row < 3; row++) {
    final y = 0.05 + row * 0.09, cut = row.isEven ? 0.04 : -0.06;
    for (final side in const [-1.0, 1.0]) {
      final x0 = side < 0 ? -s : 0.15, x1 = side < 0 ? -0.15 : s;
      block(x0, x1, y, y + 0.086, cut, s, row * 7 + (side < 0 ? 1 : 2));
      block(x0, x1, y, y + 0.086, -s, cut - 0.004,
          row * 7 + (side < 0 ? 3 : 4));
    }
    block(-0.15, 0.15, y, y + 0.086, -s, -0.16, row * 7 + 5);
  }
  // El hueco, tiznado, y el dintel.
  PieceMeshes.box(b, Vector3(-0.15, 0.05, -0.16), Vector3(0.15, 0.06, 0.2),
      Vector3(0.05, 0.04, 0.04), SurfaceMark.plain);
  PieceMeshes.box(b, Vector3(-0.15, 0.06, -0.165), Vector3(0.15, 0.32, -0.155),
      Vector3(0.06, 0.045, 0.04), SurfaceMark.plain);
  block(-s - 0.015, s + 0.015, 0.32, 0.4, -s - 0.015, s + 0.015, 40);
  // La olla: cobre abombado con dos zunchos de hierro y su tapa.
  const pot = [(0.4, 0.2), (0.48, 0.25), (0.62, 0.26), (0.72, 0.22), (0.78, 0.1)];
  for (var i = 0; i + 1 < pot.length; i++) {
    PieceMeshes._cylinder(b, pot[i].$2, pot[i + 1].$2, pot[i].$1,
        pot[i + 1].$1, 10, PieceMeshes._copper * (0.94 + 0.05 * i),
        SurfaceMark.plain);
  }
  for (final y in const [0.47, 0.61]) {
    PieceMeshes._cylinder(b, 0.268, 0.268, y, y + 0.022, 10, PieceMeshes._iron,
        SurfaceMark.plain);
  }
  PieceMeshes._cylinder(b, 0.045, 0.03, 0.78, 0.84, 8, PieceMeshes._iron,
      SurfaceMark.plain);
  // La chimenea, atrás a un lado, y el brazo del carrete al otro.
  final flue = MeshBuilder();
  PieceMeshes._cylinder(flue, 0.05, 0.045, 0.38, 0.93, 8, PieceMeshes._iron,
      SurfaceMark.plain);
  PieceMeshes._cylinder(flue, 0.065, 0.065, 0.93, 0.98, 8,
      PieceMeshes._iron * 0.8, SurfaceMark.plain);
  PieceMeshes._appendTransformed(
      b, flue.build(), Matrix4.translationValues(EnergyMounts.smokeX, 0, -0.24));
  _stBar(b, Vector3(m - 0.06, 0.5, 0), Vector3(m + 0.08, 0.5, 0), 0.014,
      PieceMeshes._iron, SurfaceMark.plain);
  _enBobbin(b, Vector3(m + 0.08, 0.5, 0));
}

/// El corazón de una torre: pedestal hondo de sillar, cuatro costillas de
/// piedra que se abren y sostienen la luz, y el aro de cobre del hilo.
void _enHeart(MeshBuilder b) {
  final stone = PieceMeshes._stone;
  void drum(double r0, double r1, double y0, double y1, double shade) =>
      PieceMeshes._cylinder(
          b, r0, r1, y0, y1, 8, stone * shade, SurfaceMark.stone);
  drum(0.3, 0.3, -PieceMeshes.skirt * 4, 0.04, 0.72);
  drum(0.3, 0.24, 0.04, 0.12, 0.86);
  drum(0.17, 0.13, 0.12, 0.5, 0.94);
  drum(0.13, 0.21, 0.5, 0.62, 0.86);
  PieceMeshes._cylinder(
      b, 0.215, 0.215, 0.62, 0.66, 12, PieceMeshes._copper, SurfaceMark.plain);
  for (var i = 0; i < 4; i++) {
    final a = i * math.pi / 2 + math.pi / 4;
    final d = Vector3(math.cos(a), 0, math.sin(a));
    var p = d * 0.17 + Vector3(0, 0.64, 0);
    // Un arco que sale y vuelve: cinco tramos de un seno.
    for (var k = 1; k <= 5; k++) {
      final t = k / 5;
      final q = d * (0.17 + 0.09 * math.sin(math.pi * t) - 0.05 * t) +
          Vector3(0, 0.64 + 0.36 * t, 0);
      _stBar(b, p, q, 0.032 - 0.014 * t, stone * (0.9 + 0.1 * t),
          SurfaceMark.stone);
      p = q;
    }
  }
}

/// El rodillo de las cintas (`cintas.md` §4): un disco de madera que asoma
/// apenas sobre la banda, su eje de cobre y tres patas abiertas.
void _enRoller(MeshBuilder b) {
  final wood = Vector3(0.5, 0.31, 0.16);
  PieceMeshes._cylinder(b, 0.17, 0.17, 0.31, 0.365, 14, wood, SurfaceMark.bark);
  PieceMeshes._cylinder(
      b, 0.05, 0.05, 0.365, 0.43, 10, PieceMeshes._copper, SurfaceMark.plain);
  for (var i = 0; i < 3; i++) {
    final a = i * 2 * math.pi / 3 + math.pi / 6;
    final d = Vector3(math.cos(a), 0, math.sin(a));
    _stBar(b, d * 0.09 + Vector3(0, 0.32, 0),
        d * 0.18 + Vector3(0, -PieceMeshes.skirt, 0), 0.02, wood * 0.8,
        SurfaceMark.bark);
  }
}

void _enPost(MeshBuilder b) {
  PieceMeshes._cylinder(b, 0.07, 0.055, -PieceMeshes.skirt, 0.07, 6,
      PieceMeshes._stone * 0.9, SurfaceMark.stone);
  PieceMeshes._cylinder(b, 0.034, 0.024, 0.05, 1.44, 6, PieceMeshes._wood,
      SurfaceMark.bark);
  // Dos riostras y la cruz de arriba.
  PieceMeshes.box(b, Vector3(-0.13, 1.3, -0.014), Vector3(0.13, 1.33, 0.014),
      PieceMeshes._woodDark, SurfaceMark.bark);
  for (final s in const [-1.0, 1.0]) {
    _stBar(b, Vector3(0, 1.17, 0), Vector3(0.1 * s, 1.31, 0), 0.008,
        PieceMeshes._woodDark, SurfaceMark.plain);
  }
  _enBobbin(b, Vector3(0, 1.5, 0));
}

/// El poste de hierro (§5.2): zócalo de piedra, cuatro montantes que se
/// cierran hacia arriba, aros de cobre y dos crucetas cruzadas.
void _enIronPost(MeshBuilder b) {
  // Hierro negro de forja: el gris azulado de las herramientas, a este
  // tamaño, se veía azul.
  final iron = Vector3(0.17, 0.165, 0.165), copper = PieceMeshes._copper;
  PieceMeshes._cylinder(b, 0.17, 0.14, -PieceMeshes.skirt, 0.1, 8,
      PieceMeshes._stone * 0.9, SurfaceMark.stone);
  // Medio ancho a una altura: se cierra de 0,1 a 0,022.
  double half(double y) => 0.1 - 0.078 * (y / 2.2);
  Vector3 leg(int k, double y) {
    final a = math.pi / 4 + k * math.pi / 2, r = half(y) * math.sqrt2;
    return Vector3(math.cos(a) * r, y, math.sin(a) * r);
  }

  const rows = 5;
  for (var k = 0; k < 4; k++) {
    _stBar(b, leg(k, 0.06), leg(k, 2.2), 0.016, iron, SurfaceMark.plain);
    // Las riostras suben en zigzag, cada cara a contramano de la de al lado.
    for (var i = 0; i < rows; i++) {
      final y0 = 0.1 + i * 0.4, y1 = y0 + 0.4;
      final flip = (i + k).isEven;
      _stBar(b, leg(flip ? k : k + 1, y0), leg(flip ? k + 1 : k, y1), 0.007,
          iron * 0.85, SurfaceMark.plain);
    }
  }
  for (final y in const [0.72, 1.5, 2.16]) {
    final r = half(y) * math.sqrt2 + 0.012;
    PieceMeshes._cylinder(b, r, r, y, y + 0.035, 8, copper, SurfaceMark.plain);
  }
  PieceMeshes.box(b, Vector3(-0.24, 2.04, -0.014), Vector3(0.24, 2.07, 0.014),
      iron, SurfaceMark.plain);
  PieceMeshes.box(b, Vector3(-0.014, 2.0, -0.24), Vector3(0.014, 2.03, 0.24),
      iron, SurfaceMark.plain);
  PieceMeshes._cylinder(b, 0.02, 0.016, 2.19, 2.36, 6, iron, SurfaceMark.plain);
  _enBobbin(b, Vector3(0, 2.4, 0));
}

/// Las patas de la rueda de agua: bajan hasta el fondo.
void _enWheelStand(MeshBuilder b) {
  const deep = -1.3;
  for (final z in const [-0.2, 0.2]) {
    for (final s in const [-1.0, 1.0]) {
      _stBar(b, Vector3(s * 0.72, deep, z * 1.25), Vector3(s * 0.02, 0.5, z),
          0.028, PieceMeshes._woodDark, SurfaceMark.bark);
    }
    PieceMeshes.box(b, Vector3(-0.09, 0.36, z - 0.035),
        Vector3(0.09, 0.5, z + 0.035), PieceMeshes._wood, SurfaceMark.bark);
    PieceMeshes.box(b, Vector3(-0.02, 0.5, z - 0.018),
        Vector3(0.02, 0.8, z + 0.018), PieceMeshes._woodDark,
        SurfaceMark.bark);
  }
  PieceMeshes.box(b, Vector3(-0.022, 0.78, -0.24), Vector3(0.022, 0.82, 0.24),
      PieceMeshes._woodDark, SurfaceMark.bark);
  _enBobbin(b, Vector3(0, 0.86, 0));
}

void _enDrillStand(MeshBuilder b) {
  // Tres patas abiertas, un aro y la torre corta.
  for (var k = 0; k < 3; k++) {
    final a = math.pi / 2 + k * 2 * math.pi / 3;
    final foot = Vector3(math.cos(a) * 0.3, -0.08, math.sin(a) * 0.3);
    _stBar(b, foot, Vector3(foot.x * 0.25, 0.52, foot.z * 0.25), 0.024,
        PieceMeshes._woodDark, SurfaceMark.bark);
    PieceMeshes.box(
        b,
        Vector3(foot.x - 0.05, -PieceMeshes.skirt, foot.z - 0.05),
        Vector3(foot.x + 0.05, 0.03, foot.z + 0.05),
        PieceMeshes._stone * 0.85,
        SurfaceMark.stone);
  }
  PieceMeshes._cylinder(b, 0.12, 0.12, 0.42, 0.47, 8, PieceMeshes._iron,
      SurfaceMark.plain);
  PieceMeshes._cylinder(b, 0.06, 0.05, 0.47, 0.86, 8, PieceMeshes._copper,
      SurfaceMark.plain);
  _enBobbin(b, Vector3(0, 0.9, 0));
}

/// Una vara redonda de [a] a [c].
void _enRod(MeshBuilder b, Vector3 a, Vector3 c, double r, Vector3 color,
        [double mark = SurfaceMark.plain]) =>
    _stBar(b, a, c, r, color, mark);

MeshBuilder _enSails() {
  final b = MeshBuilder();
  const long = 1.02;
  for (var k = 0; k < 4; k++) {
    final a = k * math.pi / 2;
    final u = Vector3(math.cos(a), math.sin(a), 0);
    final v = Vector3(-math.sin(a), math.cos(a), 0);
    _enRod(b, u * 0.02, u * long, 0.016, PieceMeshes._woodDark);
    // El paño: tres franjas alabeadas (más inclinadas cerca del eje) sobre
    // un enrejado, como un molino de verdad.
    const n = 5;
    Vector3 at(int i, double w) {
      final t = i / n;
      final twist = 0.42 - 0.3 * t;
      return u * (0.2 + (long - 0.24) * t) +
          v * (w * math.cos(twist)) +
          Vector3(0, 0, 0.018 - w * math.sin(twist));
    }

    for (var i = 0; i < n; i++) {
      final p = [at(i, 0.012), at(i + 1, 0.012), at(i + 1, 0.2), at(i, 0.2)];
      final col = _canvas * (i.isEven ? 1.0 : 0.93);
      PieceMeshes._tri(b, p[0], p[1], p[2], col);
      PieceMeshes._tri(b, p[0], p[2], p[3], col);
      PieceMeshes._tri(b, p[2], p[1], p[0], col * 0.9);
      PieceMeshes._tri(b, p[3], p[2], p[0], col * 0.9);
      _enRod(b, at(i, 0), at(i, 0.21), 0.006, PieceMeshes._wood);
    }
    _enRod(b, at(n, 0), at(n, 0.21), 0.006, PieceMeshes._wood);
    _enRod(b, at(0, 0.205), at(n, 0.205), 0.006, PieceMeshes._wood);
  }
  // El cubo de cobre.
  final hub = MeshBuilder();
  PieceMeshes._cylinder(hub, 0.075, 0.05, -0.03, 0.06, 8, PieceMeshes._copper,
      SurfaceMark.plain);
  PieceMeshes._appendTransformed(
      b, hub.build(), Matrix4.rotationX(math.pi / 2));
  return b;
}

MeshBuilder _enCap() {
  final b = MeshBuilder();
  PieceMeshes._cylinder(b, 0.25, 0.23, -0.12, 0.06, 8, PieceMeshes._wood,
      SurfaceMark.plain);
  PieceMeshes._cylinder(b, 0.28, 0.0, 0.06, 0.36, 8, PieceMeshes._cloth * 0.9,
      SurfaceMark.plain);
  _enRod(b, Vector3(0, 0, 0.1), Vector3(0, 0, 0.36), 0.026,
      PieceMeshes._iron);
  // La cola que lo pone de cara al viento.
  _enRod(b, Vector3(0, 0.02, -0.2), Vector3(0, 0.02, -0.5), 0.012,
      PieceMeshes._woodDark);
  PieceMeshes.box(b, Vector3(-0.008, -0.06, -0.62), Vector3(0.008, 0.12, -0.44),
      PieceMeshes._cloth, SurfaceMark.plain);
  return b;
}

MeshBuilder _enWheel() {
  final b = MeshBuilder();
  const n = 12, r = 0.62, half = 0.13;
  Vector3 p(double a, double k, double z) =>
      Vector3(math.cos(a) * k, math.sin(a) * k, z);
  for (var i = 0; i < n; i++) {
    final a = i * 2 * math.pi / n, c = (i + 1) * 2 * math.pi / n;
    for (final z in const [-half, half]) {
      _enRod(b, p(a, r, z), p(c, r, z), 0.018, PieceMeshes._woodDark);
      _enRod(b, p(a, r * 0.76, z), p(c, r * 0.76, z), 0.012,
          PieceMeshes._wood);
      if (i.isEven) {
        _enRod(b, p(a, 0.03, z), p(a, r, z), 0.014, PieceMeshes._wood);
      }
    }
    // Las paletas, un poco echadas: así se ve hacia dónde gira.
    final q = [
      p(a, r * 0.74, -half),
      p(a, r * 0.74, half),
      p(a + 0.14, r * 1.06, half),
      p(a + 0.14, r * 1.06, -half),
    ];
    final col = PieceMeshes._woodLight * (0.86 + 0.16 * _v2Hash(i, 223));
    PieceMeshes._tri(b, q[0], q[1], q[2], col);
    PieceMeshes._tri(b, q[0], q[2], q[3], col);
    PieceMeshes._tri(b, q[2], q[1], q[0], col * 0.88);
    PieceMeshes._tri(b, q[3], q[2], q[0], col * 0.88);
  }
  _enRod(b, Vector3(0, 0, -0.27), Vector3(0, 0, 0.27), 0.028,
      PieceMeshes._iron);
  return b;
}

MeshBuilder _enHead() {
  final b = MeshBuilder();
  PieceMeshes.box(b, Vector3(-0.085, -0.085, -0.2), Vector3(0.085, 0.085, 0.12),
      PieceMeshes._copper, SurfaceMark.plain);
  for (final z in const [-0.15, -0.04, 0.07]) {
    PieceMeshes.box(b, Vector3(-0.094, -0.094, z - 0.014),
        Vector3(0.094, 0.094, z + 0.014), PieceMeshes._iron,
        SurfaceMark.plain);
  }
  PieceMeshes.box(b, Vector3(-0.055, -0.055, 0.12), Vector3(0.055, 0.055, 0.2),
      PieceMeshes._iron, SurfaceMark.plain);
  return b;
}

MeshBuilder _enBit() {
  final b = MeshBuilder();
  // El eje y una hélice que se afina hacia la punta, en z de −0,5 a 0.
  _enRod(b, Vector3(0, 0, -0.95), Vector3(0, 0, -0.02), 0.02, _steel);
  const turns = 3.5, n = 28;
  Vector3 at(int i, double k) {
    final t = i / n, a = t * turns * 2 * math.pi;
    final r = 0.085 * (1 - 0.8 * t * t) * k;
    return Vector3(math.cos(a) * r, math.sin(a) * r, -0.5 + 0.5 * t);
  }

  for (var i = 0; i < n; i++) {
    final p = [at(i, 0.1), at(i, 1), at(i + 1, 1), at(i + 1, 0.1)];
    final col = i % 4 < 2 ? _edge : _steel;
    PieceMeshes._tri(b, p[0], p[1], p[2], col);
    PieceMeshes._tri(b, p[0], p[2], p[3], col);
    PieceMeshes._tri(b, p[2], p[1], p[0], col * 0.8);
    PieceMeshes._tri(b, p[3], p[2], p[0], col * 0.8);
  }
  return b;
}

final Map<EnergyPart, MeshArrays> _enParts = {};

/// La malla de una parte móvil, en unidades de modelo.
MeshArrays energyPart(EnergyPart p) => _enParts[p] ??= switch (p) {
      EnergyPart.sails => _enSails(),
      EnergyPart.cap => _enCap(),
      EnergyPart.wheel => _enWheel(),
      EnergyPart.head => _enHead(),
      EnergyPart.bit => _enBit(),
    }
        .build();
