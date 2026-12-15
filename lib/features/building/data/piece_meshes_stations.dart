part of 'piece_meshes.dart';

// Las estaciones de crafteo (`estaciones.md` §1, §3): mesa de trabajo,
// telar y yunque, y lo que se suma al horno y a la mesa de cantero.
// Facetadas como el resto de la obra; unidades de modelo, +z al frente.

final _rope = Vector3(0.84, 0.74, 0.52);
final _wool = Vector3(0.9, 0.86, 0.78);
final _clothBlue = Vector3(0.32, 0.48, 0.62);
final _leather = Vector3(0.5, 0.32, 0.2);
final _coal = Vector3(0.16, 0.14, 0.13);
final _steel = Vector3(0.42, 0.44, 0.5);
final _edge = Vector3(0.78, 0.8, 0.84);

/// Un cilindro acostado a lo largo de x, de [x0] a [x1], con eje en
/// (y, z).
void _stLog(MeshBuilder b, double x0, double x1, double y, double z,
    double r, Vector3 color, double mark,
    {int sides = 6}) {
  final m = MeshBuilder();
  PieceMeshes._cylinder(m, r, r, x0, x1, sides, color, mark);
  // y del cilindro → x del mundo: giro de −90° en z, luego al eje.
  PieceMeshes._appendTransformed(
      b,
      m.build(),
      Matrix4.translationValues(0, y, z)
        ..multiply(Matrix4.rotationZ(-math.pi / 2)));
}

/// Una caja delgada entre dos puntos (un hilo o una vara).
void _stBar(MeshBuilder b, Vector3 a, Vector3 c, double w, Vector3 color,
    double mark) {
  final d = c - a;
  final len = d.length;
  if (len < 1e-6) return;
  final m = MeshBuilder();
  PieceMeshes.box(m, Vector3(-w, 0, -w), Vector3(w, len, w), color, mark);
  final y = d / len;
  final ref = y.x.abs() < 0.9 ? Vector3(1, 0, 0) : Vector3(0, 0, 1);
  final z = ref.cross(y)..normalize();
  final x = y.cross(z)..normalize();
  PieceMeshes._appendTransformed(
      b,
      m.build(),
      Matrix4.columns(
        Vector4(x.x, x.y, x.z, 0),
        Vector4(y.x, y.y, y.z, 0),
        Vector4(z.x, z.y, z.z, 0),
        Vector4(a.x, a.y, a.z, 1),
      ));
}

/// Mesa de trabajo: tablero de tres tablones, patas con travesaños,
/// estante con una tabla, prensa en una punta y herramientas encima
/// (serrucho, mazo, formón) con virutas.
void _stWorkbench(MeshBuilder b) {
  const hx = 0.13, hz = 0.08, top = 0.14;
  // Tablero: tres tablones de tono distinto.
  for (var k = 0; k < 3; k++) {
    final z0 = -hz + k * (2 * hz / 3), z1 = z0 + 2 * hz / 3 - 0.002;
    PieceMeshes.box(
      b,
      Vector3(-hx, top - 0.024, z0),
      Vector3(hx, top - 0.001 * k, z1),
      PieceMeshes._woodLight * (0.94 + 0.05 * k),
      SurfaceMark.bark,
    );
  }
  // Patas y travesaños.
  for (final x in [-hx + 0.02, hx - 0.02]) {
    for (final z in [-hz + 0.018, hz - 0.018]) {
      PieceMeshes.box(
        b,
        Vector3(x - 0.012, -0.05, z - 0.012),
        Vector3(x + 0.012, top - 0.024, z + 0.012),
        PieceMeshes._woodDark,
        SurfaceMark.bark,
      );
    }
    PieceMeshes.box(
      b,
      Vector3(x - 0.008, 0.05, -hz + 0.02),
      Vector3(x + 0.008, 0.062, hz - 0.02),
      PieceMeshes._woodDark,
      SurfaceMark.bark,
    );
  }
  // Estante con una tabla de repuesto.
  PieceMeshes.box(
    b,
    Vector3(-hx + 0.02, 0.04, -hz + 0.02),
    Vector3(hx - 0.02, 0.05, hz - 0.02),
    PieceMeshes._wood,
    SurfaceMark.bark,
  );
  PieceMeshes.box(
    b,
    Vector3(-0.09, 0.05, -0.04),
    Vector3(0.07, 0.062, 0.0),
    PieceMeshes._woodLight * 1.05,
    SurfaceMark.bark,
  );
  // Prensa en la punta derecha: mordaza y husillo.
  PieceMeshes.box(
    b,
    Vector3(hx - 0.012, top - 0.05, hz - 0.03),
    Vector3(hx + 0.012, top, hz + 0.002),
    PieceMeshes._woodDark,
    SurfaceMark.bark,
  );
  _stLog(b, hx - 0.02, hx + 0.04, top - 0.03, hz - 0.014, 0.005,
      PieceMeshes._iron, SurfaceMark.plain);
  // Serrucho: hoja con dientes y mango.
  PieceMeshes.box(
    b,
    Vector3(-0.11, top, 0.012),
    Vector3(-0.03, top + 0.004, 0.05),
    _edge,
    SurfaceMark.plain,
  );
  for (var k = 0; k < 6; k++) {
    final x = -0.105 + k * 0.013;
    PieceMeshes._triOut(
      b,
      Vector3(x, top + 0.004, 0.05),
      Vector3(x + 0.012, top + 0.004, 0.05),
      Vector3(x + 0.006, top + 0.004, 0.056),
      Vector3(x + 0.006, top, 0.05),
      _edge * 0.9,
      SurfaceMark.plain,
    );
  }
  PieceMeshes.box(
    b,
    Vector3(-0.03, top, 0.016),
    Vector3(-0.006, top + 0.012, 0.046),
    PieceMeshes._woodDark,
    SurfaceMark.bark,
  );
  // Mazo: cabeza y mango.
  _stLog(b, 0.035, 0.075, top + 0.016, -0.035, 0.016, PieceMeshes._wood,
      SurfaceMark.bark,
      sides: 7);
  _stBar(b, Vector3(0.055, top + 0.006, -0.03), Vector3(0.11, top + 0.006, 0.02),
      0.005, PieceMeshes._woodDark, SurfaceMark.bark);
  // Formón.
  _stBar(b, Vector3(-0.01, top + 0.004, -0.06), Vector3(0.03, top + 0.004, -0.06),
      0.003, _steel, SurfaceMark.plain);
  _stBar(b, Vector3(-0.035, top + 0.005, -0.06),
      Vector3(-0.01, top + 0.005, -0.06), 0.005, PieceMeshes._woodDark,
      SurfaceMark.bark);
  // Virutas: rizos chicos sobre el tablero.
  for (var k = 0; k < 5; k++) {
    final x = 0.0 + PieceMeshes._hash(k, 41) * 0.09;
    final z = -0.06 + PieceMeshes._hash(k, 42) * 0.1;
    PieceMeshes._rough(
      b,
      Vector3(x, top, z),
      Vector3(x + 0.012, top + 0.006, z + 0.008),
      PieceMeshes._woodLight * 1.15,
      SurfaceMark.plain,
      900 + k,
      jitter: 0.35,
    );
  }
}

/// Telar: dos montantes, plegadores de atrás (urdimbre) y de adelante
/// (tela enrollada), los hilos de la urdimbre, el lizo, la tela a medio
/// tejer, la lanzadera y un ovillo en el piso.
void _stLoom(MeshBuilder b) {
  const hx = 0.1, top = 0.22;
  for (final x in [-hx, hx]) {
    // Montante con pie en cruz.
    PieceMeshes.box(
      b,
      Vector3(x - 0.012, -0.05, -0.01),
      Vector3(x + 0.012, top, 0.01),
      PieceMeshes._woodDark,
      SurfaceMark.bark,
    );
    PieceMeshes.box(
      b,
      Vector3(x - 0.014, 0.0, -0.09),
      Vector3(x + 0.014, 0.02, 0.09),
      PieceMeshes._woodDark,
      SurfaceMark.bark,
    );
    // Brazos que llevan los plegadores.
    PieceMeshes.box(
      b,
      Vector3(x - 0.008, 0.09, -0.08),
      Vector3(x + 0.008, 0.102, 0.08),
      PieceMeshes._wood,
      SurfaceMark.bark,
    );
  }
  // Viga de arriba (lleva el lizo).
  _stLog(b, -hx - 0.015, hx + 0.015, top - 0.008, 0, 0.011,
      PieceMeshes._wood, SurfaceMark.bark);
  // Plegador de urdimbre atrás, con hilo enrollado.
  _stLog(b, -hx, hx, 0.11, -0.072, 0.012, PieceMeshes._woodDark,
      SurfaceMark.bark);
  _stLog(b, -hx + 0.012, hx - 0.012, 0.11, -0.072, 0.017, _wool,
      SurfaceMark.plain,
      sides: 8);
  // Plegador de tela adelante, con la tela enrollada.
  _stLog(b, -hx, hx, 0.11, 0.072, 0.012, PieceMeshes._woodDark,
      SurfaceMark.bark);
  _stLog(b, -hx + 0.012, hx - 0.012, 0.11, 0.072, 0.02, _clothBlue,
      SurfaceMark.plain,
      sides: 8);
  // Urdimbre: hilos de atrás al lizo y del lizo a la tela.
  const threads = 9;
  for (var k = 0; k < threads; k++) {
    final x = -hx + 0.02 + k * (2 * hx - 0.04) / (threads - 1);
    final up = k.isEven ? 0.012 : -0.012;
    _stBar(b, Vector3(x, 0.128, -0.072), Vector3(x, 0.13 + up, -0.005),
        0.0016, _wool, SurfaceMark.plain);
    _stBar(b, Vector3(x, 0.13 + up, -0.005), Vector3(x, 0.122, 0.03),
        0.0016, _wool, SurfaceMark.plain);
  }
  // Lizo: un marco colgado de la viga.
  PieceMeshes.box(
    b,
    Vector3(-hx + 0.01, 0.15, -0.012),
    Vector3(hx - 0.01, 0.158, 0.0),
    PieceMeshes._woodLight,
    SurfaceMark.bark,
  );
  for (final x in [-hx + 0.015, hx - 0.015]) {
    _stBar(b, Vector3(x, 0.158, -0.006), Vector3(x, top - 0.012, -0.006),
        0.002, _rope, SurfaceMark.plain);
  }
  // La tela a medio tejer, a rayas, hasta el plegador.
  for (var k = 0; k < 4; k++) {
    final z0 = 0.03 + k * 0.01;
    PieceMeshes.box(
      b,
      Vector3(-hx + 0.016, 0.118 - k * 0.002, z0),
      Vector3(hx - 0.016, 0.124 - k * 0.002, z0 + 0.0105),
      k.isEven ? _clothBlue : _wool,
      SurfaceMark.plain,
    );
  }
  // Lanzadera sobre la tela.
  PieceMeshes._rough(
    b,
    Vector3(-0.03, 0.124, 0.035),
    Vector3(0.03, 0.134, 0.047),
    PieceMeshes._woodLight,
    SurfaceMark.bark,
    911,
    jitter: 0.1,
  );
  // Ovillo y un cesto de lana al pie.
  PieceMeshes._gem(b, Vector3(0.07, 0.02, 0.1), 0.02, _wool);
  PieceMeshes._gem(b, Vector3(0.095, 0.016, 0.085), 0.015, _clothBlue);
  PieceMeshes._cylinder(b, 0.03, 0.035, -0.01, 0.03, 8,
      PieceMeshes._straw * 0.9, SurfaceMark.bark);
}

/// Yunque y forja: el yunque de hierro (cintura, mesa y cuerno) sobre un
/// tocón, con martillo y tenazas; a un lado, el fuelle de cuero.
void _stAnvil(MeshBuilder b) {
  // Tocón.
  PieceMeshes._cylinder(b, 0.05, 0.045, -0.05, 0.055, 8,
      PieceMeshes._woodDark, SurfaceMark.bark);
  PieceMeshes._cylinder(b, 0.045, 0.045, 0.055, 0.058, 8,
      PieceMeshes._woodLight, SurfaceMark.bark);
  // Pie, cintura y mesa del yunque.
  PieceMeshes.box(b, Vector3(-0.035, 0.058, -0.025),
      Vector3(0.035, 0.07, 0.025), PieceMeshes._iron, SurfaceMark.plain);
  PieceMeshes.box(b, Vector3(-0.02, 0.07, -0.015), Vector3(0.02, 0.09, 0.015),
      PieceMeshes._iron * 0.9, SurfaceMark.plain);
  PieceMeshes.box(b, Vector3(-0.045, 0.09, -0.022),
      Vector3(0.04, 0.11, 0.022), PieceMeshes._iron * 1.15, SurfaceMark.plain);
  // La cara de arriba, gastada y clara.
  PieceMeshes.box(b, Vector3(-0.043, 0.11, -0.02), Vector3(0.038, 0.112, 0.02),
      _steel, SurfaceMark.plain);
  // Cuerno: cono acostado hacia +x.
  final horn = MeshBuilder();
  PieceMeshes._cylinder(
      horn, 0.018, 0.003, 0, 0.05, 6, PieceMeshes._iron * 1.15, SurfaceMark.plain);
  PieceMeshes._appendTransformed(
      b,
      horn.build(),
      Matrix4.translationValues(0.04, 0.101, 0)
        ..multiply(Matrix4.rotationZ(-math.pi / 2)));
  // Martillo sobre la mesa.
  PieceMeshes.box(b, Vector3(-0.03, 0.112, -0.012),
      Vector3(-0.012, 0.124, 0.004), _steel * 0.8, SurfaceMark.plain);
  _stBar(b, Vector3(-0.021, 0.118, -0.004), Vector3(-0.021, 0.118, 0.045),
      0.004, PieceMeshes._wood, SurfaceMark.bark);
  // Tenazas apoyadas en el tocón.
  for (final s in [-1.0, 1.0]) {
    _stBar(b, Vector3(0.05 + s * 0.004, -0.01, 0.03),
        Vector3(0.035 + s * 0.002, 0.085, 0.02), 0.0025, PieceMeshes._iron,
        SurfaceMark.plain);
  }
  // Fuelle de cuero con tapas de madera y boquilla, a la izquierda.
  PieceMeshes.box(b, Vector3(-0.1, 0.0, -0.035), Vector3(-0.055, 0.008, 0.035),
      PieceMeshes._wood, SurfaceMark.bark);
  PieceMeshes._rough(
    b,
    Vector3(-0.098, 0.008, -0.03),
    Vector3(-0.058, 0.03, 0.03),
    _leather,
    SurfaceMark.plain,
    920,
    jitter: 0.18,
  );
  PieceMeshes.box(b, Vector3(-0.1, 0.03, -0.035), Vector3(-0.055, 0.037, 0.035),
      PieceMeshes._wood, SurfaceMark.bark);
  _stBar(b, Vector3(-0.055, 0.018, 0), Vector3(-0.035, 0.03, 0), 0.005,
      PieceMeshes._iron, SurfaceMark.plain);
  // Carbón al pie.
  for (var k = 0; k < 4; k++) {
    final x = 0.02 + PieceMeshes._hash(k, 51) * 0.05;
    final z = 0.045 + PieceMeshes._hash(k, 52) * 0.03;
    PieceMeshes._rough(b, Vector3(x, -0.002, z),
        Vector3(x + 0.016, 0.012, z + 0.014), _coal, SurfaceMark.stone, 930 + k,
        jitter: 0.3, keepBottom: true);
  }
}

/// Leñera (`progresion_y_automatizacion.md` §4): un tajo con el hacha
/// clavada, leña partida al pie y una pila de troncos atrás.
void _stWoodpile(MeshBuilder b) {
  // El tajo.
  PieceMeshes._cylinder(b, 0.04, 0.036, -0.04, 0.05, 8,
      PieceMeshes._woodDark, SurfaceMark.bark);
  PieceMeshes._cylinder(b, 0.036, 0.036, 0.05, 0.052, 8,
      PieceMeshes._woodLight, SurfaceMark.bark);
  // El hacha clavada: mango inclinado y cabeza de piedra.
  _stBar(b, Vector3(0.004, 0.05, 0), Vector3(0.03, 0.12, 0.012), 0.004,
      PieceMeshes._wood, SurfaceMark.bark);
  PieceMeshes.box(b, Vector3(-0.012, 0.046, -0.004),
      Vector3(0.012, 0.064, 0.004), _steel * 0.75, SurfaceMark.plain);
  // La pila de troncos acostados, en dos camadas.
  for (var row = 0; row < 2; row++) {
    for (var k = 0; k < 4 - row; k++) {
      final log = MeshBuilder();
      final r = 0.018 + PieceMeshes._hash(k + row * 7, 71) * 0.004;
      PieceMeshes._cylinder(log, r, r, -0.06, 0.06, 7,
          k.isEven ? PieceMeshes._wood : PieceMeshes._woodDark,
          SurfaceMark.bark);
      PieceMeshes._appendTransformed(
          b,
          log.build(),
          Matrix4.translationValues(
              -0.055 + (k + row * 0.5) * 0.038, 0.018 + row * 0.032, -0.075)
            ..multiply(Matrix4.rotationZ(math.pi / 2)));
    }
  }
  // Leña partida al pie del tajo.
  for (var k = 0; k < 4; k++) {
    final x = 0.045 + PieceMeshes._hash(k, 73) * 0.04;
    final z = 0.02 + PieceMeshes._hash(k, 74) * 0.05;
    PieceMeshes.box(b, Vector3(x, -0.002, z), Vector3(x + 0.03, 0.012, z + 0.012),
        PieceMeshes._woodLight, SurfaceMark.bark);
  }
}

/// Lo que se suma al horno: carbón y leña junto a la boca.
void _stKilnExtras(MeshBuilder b) {
  for (var k = 0; k < 5; k++) {
    final x = -0.05 + PieceMeshes._hash(k, 61) * 0.1;
    final z = 0.125 + PieceMeshes._hash(k, 62) * 0.02;
    PieceMeshes._rough(b, Vector3(x, -0.002, z),
        Vector3(x + 0.018, 0.014, z + 0.016), _coal, SurfaceMark.stone, 940 + k,
        jitter: 0.3, keepBottom: true);
  }
  for (var k = 0; k < 3; k++) {
    _stLog(b, 0.13, 0.2, 0.012 + k * 0.02 - (k == 2 ? 0.01 : 0),
        -0.05 + (k == 2 ? 0.0 : k * 0.024), 0.011, PieceMeshes._wood,
        SurfaceMark.bark);
  }
}

/// Lo que se suma a la mesa de cantero: mazo de cantero y lascas.
void _stMasonExtras(MeshBuilder b) {
  _stLog(b, 0.06, 0.09, 0.168, 0.045, 0.014, PieceMeshes._woodDark,
      SurfaceMark.bark,
      sides: 7);
  _stBar(b, Vector3(0.075, 0.158, 0.045), Vector3(0.11, 0.158, -0.01), 0.004,
      PieceMeshes._wood, SurfaceMark.bark);
  for (var k = 0; k < 4; k++) {
    final x = -0.11 + PieceMeshes._hash(k, 71) * 0.06;
    final z = -0.07 + PieceMeshes._hash(k, 72) * 0.12;
    PieceMeshes._rough(b, Vector3(x, 0.15, z), Vector3(x + 0.012, 0.156, z + 0.01),
        _ashlar * 0.95, SurfaceMark.stone, 950 + k,
        jitter: 0.3);
  }
}
