part of 'piece_meshes.dart';

// Mallas de las piezas de v2 (`construccion.md` §5.3). Mismo marco que
// las de v1: x a lo largo, y arriba, z de frente; el origen es el pie bajo
// su centro. Facetadas, con las marcas de `scenery.fmat`.

final _ashlar = Vector3(0.8, 0.76, 0.67);

// La piedra del cimiento: gris tibio, más oscura que el sillar (a pleno
// sol se veía casi blanca, corrida 14).
final _footStone = Vector3(0.55, 0.52, 0.47);
final _brick = Vector3(0.72, 0.37, 0.25);
final _mortar = Vector3(0.78, 0.74, 0.66);
// Tierra cruda, ocre tirando a terracota: con el gris de la sombra y el
// cielo el tono de antes (0,83 0,67 0,47) se veía gris azulado, como
// pizarra (corrida 11 de `--prueba-obra`). Con marca de piedra: así la
// cara en sombra conserva su color como la piedra (con la marca lisa se
// veía casi negra, corrida 12).
final _adobe = Vector3(0.84, 0.6, 0.38);
final _tile = Vector3(0.68, 0.3, 0.2);
final _grass = Vector3(0.38, 0.56, 0.26);
final _earth = Vector3(0.45, 0.32, 0.2);
final _glass = Vector3(0.62, 0.8, 0.86);
final _gravel = Vector3(0.6, 0.58, 0.54);
final _concrete = Vector3(0.74, 0.73, 0.7);
final _path = Vector3(0.52, 0.4, 0.27);
final _hobbitGreen = Vector3(0.24, 0.46, 0.3);

const _c2 = BaseRules.modelCell, _h2 = BaseRules.modelLevel;
const _half = _c2 / 2;

/// Arma la pieza v2 [id] (false si no es de v2).
bool _buildV2(MeshBuilder b, String id, {int joints = 0}) {
  switch (id) {
    case Pieces.sueloSillar:
      _v2AshlarFloor(b);
    case Pieces.sueloLadrillo:
      _v2BrickFloor(b);
    case Pieces.bloquePiedra:
      _v2StoneBlock(b);
    case Pieces.bloqueSillar:
      _v2AshlarBlock(b, _h2);
    case Pieces.bloqueLadrillo:
      _v2BrickBlock(b);
    case Pieces.bloqueAdobe:
      _v2AdobeBlock(b);
    case Pieces.bloqueTierra:
      _v2SodBlock(b);
    case Pieces.medioMadera:
      _v2WoodHalf(b);
    case Pieces.medioSillar:
      _v2AshlarBlock(b, _h2 / 2);
    case Pieces.paredSillar:
      _v2AshlarWall(b, 0, _h2);
    case Pieces.paredLadrillo:
      _v2BrickWall(b, -_half, _half, 0, _h2);
    case Pieces.paredAdobe:
      _v2AdobeWall(b, -_half, _half, 0, _h2);
    case Pieces.mediaPared:
      PieceMeshes._planks(
        b,
        -_half + 0.02,
        _half - 0.02,
        0.0,
        _h2 / 2,
        seed: 9,
      );
      PieceMeshes._post(b, -_half, 0, _h2 / 2, bottom: 0);
      PieceMeshes._post(b, _half, 0, _h2 / 2, bottom: 0);
      // La viga, solo sin pared encima (§2.4 de v3).
      if (joints & WallJoints.above == 0) {
        PieceMeshes.box(
          b,
          Vector3(-_half - 0.01, _h2 / 2 - 0.02, -0.03),
          Vector3(_half + 0.01, _h2 / 2 + 0.01, 0.03),
          PieceMeshes._woodDark,
          SurfaceMark.bark,
        );
      }
    case Pieces.mediaParedSillar:
      _v2AshlarWall(b, 0, _h2 / 2);
    case Pieces.hastialLadrillo:
      _v2BrickWall(b, -_half, _half, 0, _h2);
      _v2Gable(b, _brick, SurfaceMark.stone);
    case Pieces.ventanaSillar:
      _v2GlassWindow(b, ashlar: true);
    case Pieces.ventanaLadrillo:
      _v2GlassWindow(b, ashlar: false);
    case Pieces.ventanaRedonda:
      _v2RoundOpening(b, door: false);
    case Pieces.puertaRedonda:
      _v2RoundOpening(b, door: true);
    case Pieces.arco:
      _v2Arch(b);
    case Pieces.techoTejas:
      _v2TileRoof(b);
    case Pieces.techoTablas:
      _v2BoardRoof(b);
    case Pieces.loma:
      _v3Mound(b, corner: false);
    case Pieces.lomaEsquina:
      _v3Mound(b, corner: true);
    case Pieces.escalera:
      _v2WoodStairs(b);
    case Pieces.escaleraSillar:
      _v2StoneStairs(b);
    case Pieces.escaleraMano:
      _v2Ladder(b);
    case Pieces.vallaTablas:
      _v2PicketFence(b);
    case Pieces.baranda:
      _v2Railing(b);
    case Pieces.muroBajo:
      _v2LowWall(b);
    case Pieces.poste:
      PieceMeshes._post(b, 0, 0, _h2, w: 0.026);
    case Pieces.columna:
      _v2Column(b);
    case Pieces.caminoTierra:
      _v2DirtPath(b);
    case Pieces.caminoGrava:
      _v2GravelPath(b);
    case Pieces.adoquines:
      _v2Cobbles(b);
    case Pieces.losas:
      _v2Flagstones(b);
    case Pieces.caminoLadrillo:
      _v2BrickPath(b);
    case Pieces.concreto:
      _v2Concrete(b);
    // La balsa (`balsa_y_viento.md` §4).
    case Pieces.balsaTroncos:
      _raftLogs(b);
    case Pieces.mastilVela:
      _raftMast(b);
    case Pieces.espadilla:
      _raftFork(b);
    case Pieces.horno:
      _v2Kiln(b);
      _stKilnExtras(b);
    case Pieces.mesaCantero:
      _v2MasonBench(b);
      _stMasonExtras(b);
    // Las estaciones nuevas (`estaciones.md` §1).
    case Pieces.telar:
      _stLoom(b);
    case Pieces.yunque:
      _stAnvil(b);
    case Pieces.lenera:
      _stWoodpile(b);
    // La energía (`energia_y_maquinas.md` §8).
    case Pieces.rodillo:
      _enRoller(b);
    case Pieces.corazonTorre:
      _enHeart(b);
    case Pieces.caldera:
      _enBoiler(b);
    case Pieces.molino:
      _enMill(b);
    case Pieces.ruedaAgua:
      _enWheelStand(b);
    case Pieces.posteHierro:
      _enIronPost(b);
    case Pieces.posteHilo:
      _enPost(b);
    case Pieces.taladro:
      _enDrillStand(b);
    case Pieces.banco:
      _v2Bench(b);
    case Pieces.mesaComer:
      _v2Table(b);
    case Pieces.pilarPiedra:
      _v3Pillar(b);
    case Pieces.piloteTronco:
      _v3LogPile(b);
    case Pieces.techoPasto:
      _v3SodRoof(b);
    case Pieces.cimientoPiedra:
      _v3Footing(b);
    case Pieces.zocaloPiedra:
      _v3Plinth(b);
    case Pieces.vigaMadera:
      _v3Beam(b);
    case Pieces.faldon45Tablas:
      _v3Boards(b, _v3Slope(v3Rise45));
    case Pieces.faldon45Tejas:
      _v3Tiles(b, _v3Slope(v3Rise45));
    case Pieces.faldon45Paja:
      _v3Thatch(b, _v3Slope(v3Rise45));
    case Pieces.cumbreraTablas:
      _v3Ridge(b, v3Rise26, tiles: false);
    case Pieces.cumbreraTejas:
      _v3Ridge(b, v3Rise26, tiles: true);
    case Pieces.cumbrera45Tablas:
      _v3Ridge(b, v3Rise45, tiles: false);
    case Pieces.cumbrera45Tejas:
      _v3Ridge(b, v3Rise45, tiles: true);
    case Pieces.hastial45:
      PieceMeshes._planks(b, -_half + 0.02, _half - 0.02, 0.0, _h2, seed: 13);
      PieceMeshes._post(b, -_half, 0, _h2, bottom: 0);
      PieceMeshes._post(b, _half, 0, _h2, bottom: 0);
      _v3GableTri(b, v3Rise45 - 0.05, PieceMeshes._wood, SurfaceMark.bark);
    case Pieces.hastialCumbrera45:
      // Tablas hasta el caballete de los faldones vecinos y un pico al
      // medio, bajo la cumbrera.
      const r = v3Rise45 - 0.05;
      PieceMeshes._planks(b, -_half + 0.02, _half - 0.02, 0.0, _h2 + r,
          seed: 19);
      PieceMeshes._post(b, -_half, 0, _h2 + r, bottom: 0);
      PieceMeshes._post(b, _half, 0, _h2 + r, bottom: 0);
      _v3PeakTri(b, _h2 + r, _half * v3Rise45 / (_c2 + _v3Over),
          PieceMeshes._wood, SurfaceMark.bark);
    case Pieces.paredDiagonal:
      // A lo largo de x, de esquina a esquina de la celda (√2 celdas).
      const l = _v3Diag / 2;
      PieceMeshes._planks(b, -l + 0.02, l - 0.02, 0.0, _h2, seed: 17);
      PieceMeshes._post(b, -l, 0, _h2, bottom: 0);
      PieceMeshes._post(b, l, 0, _h2, bottom: 0);
    case Pieces.paredDiagonalPiedra:
      _v3StoneRun(b, _v3Diag, _h2);
    case Pieces.hastial45Ladrillo:
      _v2BrickWall(b, -_half, _half, 0, _h2);
      _v3GableTri(b, v3Rise45 - 0.05, _brick, SurfaceMark.stone);
    // Etapa 2b (`construccion_v3.md` §2.1, §2.2).
    case _ when Pieces.roofCorners.containsKey(id):
      final k = Pieces.roofCorners[id]!;
      _v3RoofCorner(b, k.steep ? v3Rise45 : v3Rise26,
          outer: k.outer, tiles: k.tiles);
    case Pieces.vigaDiagonal:
      _v3Rafter(b, v3Rise26);
    case Pieces.vigaDiagonal45:
      _v3Rafter(b, v3Rise45);
    case Pieces.paredTroncos:
      _v3LogWall(b, 0, _h2);
    case Pieces.mediaParedTroncos:
      _v3LogWall(b, 0, _h2 / 2);
    case Pieces.hastialTroncos:
      _v3LogWall(b, 0, _h2);
      _v3LogGable(b);
    case Pieces.posteTroncos:
      PieceMeshes._post(b, 0, 0, _h2, w: 0.042, color: _v3LogColor(7));
    case Pieces.vigaTroncos:
      _v3RoundLog(b, -_half - 0.03, _half + 0.03, -0.032, 0, 0.032,
          _v3LogColor(3));
    case Pieces.hastialSillar:
      _v2AshlarWall(b, 0, _h2);
      _v2Gable(b, _ashlar, SurfaceMark.stone);
    case Pieces.mediaParedAdobe:
      _v2AdobeWall(b, -_half, _half, 0, _h2 / 2);
    case Pieces.hastialAdobe:
      _v2AdobeWall(b, -_half, _half, 0, _h2);
      _v2Gable(b, _adobe, SurfaceMark.stone);
    case _ when Pieces.frames.containsKey(id):
      PieceMeshes._appendTransformed(
          b, WallHoleMeshes.frameModel(id), Matrix4.identity());
    default:
      return false;
  }
  return true;
}

double _v2Hash(int k, int salt) => PieceMeshes._hash(k, salt);

// ── Muros por hileras ────────────────────────────────────────────────

// Las paredes no llevan faldón bajo el pie (`construccion_v3.md` §2.4):
// antes uno de 0,15 u de modelo tapaba el hueco en pendientes suaves y
// colgaba bajo los pisos de madera.

/// Hileras de ladrillos traslapados entre [x0, x1] y [y0, y1], de grosor
/// 2·[t], sobre un mortero hundido.
void _v2BrickWall(
  MeshBuilder b,
  double x0,
  double x1,
  double y0,
  double y1, {
  double t = 0.032,
  int seed = 0,
}) {
  PieceMeshes.box(
    b,
    Vector3(x0, y0, -t + 0.005),
    Vector3(x1, y1, t - 0.005),
    _mortar * 0.85,
    SurfaceMark.stone,
  );
  final rows = math.max(1, ((y1 - y0) / 0.06).round());
  final dy = (y1 - y0) / rows;
  const len = 0.1;
  for (var k = 0; k < rows; k++) {
    final ya = y0 + k * dy + 0.003, yb = ya + dy - 0.006;
    var x = x0 + (k.isOdd ? -len / 2 : 0);
    var i = 0;
    while (x < x1 - 0.004) {
      final xa = math.max(x0, x) + 0.003, xb = math.min(x1, x + len) - 0.003;
      if (xb - xa > 0.01) {
        final sh = 0.86 + 0.2 * _v2Hash(seed * 97 + k * 13 + i, 41);
        PieceMeshes._rough(
          b,
          Vector3(xa, ya, -t),
          Vector3(xb, yb, t),
          _brick * sh,
          SurfaceMark.stone,
          seed * 97 + k * 13 + i,
          jitter: 0.06,
        );
      }
      x += len;
      i++;
    }
  }
}

/// Sillares: bloques casi parejos y biselados, dos o tres por hilera.
void _v2AshlarRows(
  MeshBuilder b,
  double x0,
  double x1,
  double y0,
  double y1,
  double z0,
  double z1, {
  int seed = 0,
}) {
  PieceMeshes.box(
    b,
    Vector3(x0, y0, z0 + 0.005),
    Vector3(x1, y1, z1 - 0.005),
    _ashlar * 0.62,
    SurfaceMark.stone,
  );
  final rows = math.max(1, ((y1 - y0) / 0.105).round());
  final dy = (y1 - y0) / rows;
  for (var k = 0; k < rows; k++) {
    final ya = y0 + k * dy + 0.004, yb = ya + dy - 0.008;
    final n = k.isEven ? 2 : 3;
    final w = (x1 - x0) / n;
    for (var i = 0; i < n; i++) {
      final sh = 0.9 + 0.12 * _v2Hash(seed * 31 + k * 7 + i, 43);
      PieceMeshes._rough(
        b,
        Vector3(x0 + i * w + 0.004, ya, z0),
        Vector3(x0 + (i + 1) * w - 0.004, yb, z1),
        _ashlar * sh,
        SurfaceMark.stone,
        seed * 31 + k * 7 + i + 200,
        jitter: 0.07,
      );
    }
  }
}

void _v2AshlarWall(MeshBuilder b, double y0, double y1) {
  _v2AshlarRows(b, -_half, _half, y0, y1, -0.036, 0.036, seed: 3);
}

/// Adobe: paños grandes y lisos con las esquinas redondeadas (poco
/// tallado), en dos tonos.
void _v2AdobeWall(
  MeshBuilder b,
  double x0,
  double x1,
  double y0,
  double y1, {
  double t = 0.04,
  int seed = 0,
}) {
  // El alma, de punta a punta: los paños tallados no llegan al borde y
  // entre dos paredes seguidas se veía para afuera.
  PieceMeshes.box(b, Vector3(x0, y0, -t * 0.7), Vector3(x1, y1, t * 0.7),
      _adobe * 0.8, SurfaceMark.stone);
  final rows = math.max(1, ((y1 - y0) / 0.14).round());
  final dy = (y1 - y0) / rows;
  for (var k = 0; k < rows; k++) {
    final sh = 0.93 + 0.1 * _v2Hash(seed + k, 47);
    // La junta: el cuerpo de la hilada, un poco más oscuro.
    PieceMeshes._rough(
      b,
      Vector3(x0, y0 + k * dy, -t),
      Vector3(x1, y0 + (k + 1) * dy + 0.004, t),
      _adobe * sh * 0.86,
      SurfaceMark.stone,
      seed * 11 + k + 300,
      jitter: 0.12,
    );
    // La hilada abombada: más angosta arriba y abajo, asoma de las dos
    // caras y tiene los cantos blandos (otro bisel encima).
    PieceMeshes._rough(
      b,
      Vector3(x0 + 0.004, y0 + k * dy + 0.012, -t - 0.006),
      Vector3(x1 - 0.004, y0 + (k + 1) * dy - 0.01, t + 0.006),
      _adobe * sh,
      SurfaceMark.stone,
      seed * 11 + k + 340,
      jitter: 0.1,
    );
    PieceMeshes._rough(
      b,
      Vector3(x0 + 0.008, y0 + k * dy + 0.03, -t - 0.01),
      Vector3(x1 - 0.008, y0 + (k + 1) * dy - 0.026, t + 0.01),
      _adobe * sh * 1.05,
      SurfaceMark.stone,
      seed * 11 + k + 380,
      jitter: 0.08,
    );
  }
}

/// Triángulo del hastial (sube de −x a +x, como el de v1) de [color].
void _v2Gable(MeshBuilder b, Vector3 color, double mark) {
  const rise = 0.22, t = 0.03;
  final f = [
    Vector3(-_half, _h2, -t),
    Vector3(_half, _h2, -t),
    Vector3(_half, _h2 + rise, -t),
  ];
  final bk = [for (final v in f) Vector3(v.x, v.y, t)];
  final center = Vector3(_half / 2, _h2 + rise / 3, 0);
  PieceMeshes._triOut(b, f[0], f[1], f[2], center, color, mark);
  PieceMeshes._triOut(b, bk[0], bk[1], bk[2], center, color * 0.95, mark);
  for (var i = 0; i < 3; i++) {
    final j = (i + 1) % 3;
    PieceMeshes._quadOut(
      b,
      [f[i], f[j], bk[j], bk[i]],
      center,
      color * 0.85,
      mark,
    );
  }
}

// ── Suelos y bloques ─────────────────────────────────────────────────

void _v2AshlarFloor(MeshBuilder b) {
  const top = 0.035;
  PieceMeshes.box(
    b,
    Vector3(-_half, -PieceMeshes.skirt, -_half),
    Vector3(_half, top - 0.012, _half),
    _ashlar * 0.6,
    SurfaceMark.stone,
  );
  for (var i = 0; i < 2; i++) {
    for (var j = 0; j < 2; j++) {
      PieceMeshes._rough(
        b,
        Vector3(-_half + i * _half + 0.005, 0, -_half + j * _half + 0.005),
        Vector3(
          -_half + (i + 1) * _half - 0.005,
          top,
          -_half + (j + 1) * _half - 0.005,
        ),
        _ashlar * (0.92 + 0.1 * _v2Hash(i * 2 + j, 51)),
        SurfaceMark.stone,
        400 + i * 2 + j,
        jitter: 0.06,
        keepBottom: true,
      );
    }
  }
}

void _v2BrickFloor(MeshBuilder b) {
  const top = 0.03;
  PieceMeshes.box(
    b,
    Vector3(-_half, -PieceMeshes.skirt, -_half),
    Vector3(_half, top - 0.01, _half),
    _mortar * 0.8,
    SurfaceMark.stone,
  );
  // Espiga sencilla: hileras a lo largo de x y de z, alternadas.
  const n = 4, w = _c2 / n;
  for (var k = 0; k < n; k++) {
    for (var i = 0; i < 2; i++) {
      final lo = k.isEven
          ? Vector3(-_half + i * _half + 0.004, 0, -_half + k * w + 0.004)
          : Vector3(-_half + k * w + 0.004, 0, -_half + i * _half + 0.004);
      final hi = k.isEven
          ? Vector3(
              -_half + (i + 1) * _half - 0.004,
              top,
              -_half + (k + 1) * w - 0.004,
            )
          : Vector3(
              -_half + (k + 1) * w - 0.004,
              top,
              -_half + (i + 1) * _half - 0.004,
            );
      PieceMeshes._rough(
        b,
        lo,
        hi,
        _brick * (0.88 + 0.16 * _v2Hash(k * 2 + i, 53)),
        SurfaceMark.stone,
        420 + k * 2 + i,
        jitter: 0.05,
        keepBottom: true,
      );
    }
  }
}

void _v2StoneBlock(MeshBuilder b) {
  PieceMeshes.box(
    b,
    Vector3(-_half + 0.01, -PieceMeshes.skirt, -_half + 0.01),
    Vector3(_half - 0.01, _h2 - 0.01, _half - 0.01),
    PieceMeshes._stone * 0.55,
    SurfaceMark.stone,
  );
  // 2 × 2 × 2 piedras irregulares.
  for (var k = 0; k < 8; k++) {
    final i = k & 1, j = (k >> 1) & 1, l = (k >> 2) & 1;
    PieceMeshes._rough(
      b,
      Vector3(
        -_half + i * _half + 0.003,
        l * _h2 / 2 + 0.003,
        -_half + j * _half + 0.003,
      ),
      Vector3(
        -_half + (i + 1) * _half - 0.003,
        (l + 1) * _h2 / 2 - 0.003,
        -_half + (j + 1) * _half - 0.003,
      ),
      PieceMeshes._stone * (0.85 + 0.16 * _v2Hash(k, 57)),
      SurfaceMark.stone,
      440 + k,
      jitter: 0.18,
    );
  }
}

void _v2AshlarBlock(MeshBuilder b, double height) {
  PieceMeshes.box(
    b,
    Vector3(-_half, -PieceMeshes.skirt, -_half),
    Vector3(_half, 0.01, _half),
    _ashlar * 0.6,
    SurfaceMark.stone,
  );
  final rows = math.max(1, (height / 0.21).round());
  final dy = height / rows;
  for (var k = 0; k < rows; k++) {
    for (var i = 0; i < 2; i++) {
      final along = k.isEven;
      final lo = along
          ? Vector3(-_half, k * dy, -_half + i * _half)
          : Vector3(-_half + i * _half, k * dy, -_half);
      final hi = along
          ? Vector3(_half, (k + 1) * dy, -_half + (i + 1) * _half)
          : Vector3(-_half + (i + 1) * _half, (k + 1) * dy, _half);
      PieceMeshes._rough(
        b,
        lo + Vector3(0.003, 0.003, 0.003),
        hi - Vector3(0.003, 0.003, 0.003),
        _ashlar * (0.9 + 0.12 * _v2Hash(k * 2 + i, 59)),
        SurfaceMark.stone,
        460 + k * 2 + i,
        jitter: 0.05,
      );
    }
  }
}

void _v2BrickBlock(MeshBuilder b) {
  PieceMeshes.box(
    b,
    Vector3(-_half + 0.008, -PieceMeshes.skirt, -_half + 0.008),
    Vector3(_half - 0.008, _h2 - 0.004, _half - 0.008),
    _mortar * 0.8,
    SurfaceMark.stone,
  );
  const rows = 6, dy = _h2 / rows;
  for (var k = 0; k < rows; k++) {
    for (var i = 0; i < 2; i++) {
      final along = k.isEven;
      final lo = along
          ? Vector3(-_half, k * dy, -_half + i * _half)
          : Vector3(-_half + i * _half, k * dy, -_half);
      final hi = along
          ? Vector3(_half, (k + 1) * dy, -_half + (i + 1) * _half)
          : Vector3(-_half + (i + 1) * _half, (k + 1) * dy, _half);
      PieceMeshes._rough(
        b,
        lo + Vector3(0.004, 0.004, 0.004),
        hi - Vector3(0.004, 0.004, 0.004),
        _brick * (0.86 + 0.18 * _v2Hash(k * 2 + i, 61)),
        SurfaceMark.stone,
        480 + k * 2 + i,
        jitter: 0.04,
      );
    }
  }
}

void _v2AdobeBlock(MeshBuilder b) {
  PieceMeshes._rough(
    b,
    Vector3(-_half, -PieceMeshes.skirt, -_half),
    Vector3(_half, _h2 * 0.55, _half),
    _adobe * 0.96,
    SurfaceMark.stone,
    500,
    jitter: 0.06,
    keepBottom: true,
  );
  PieceMeshes._rough(
    b,
    Vector3(-_half, _h2 * 0.55 - 0.01, -_half),
    Vector3(_half, _h2, _half),
    _adobe * 1.03,
    SurfaceMark.stone,
    501,
    jitter: 0.06,
  );
}

void _v2SodBlock(MeshBuilder b) {
  PieceMeshes._rough(
    b,
    Vector3(-_half, -PieceMeshes.skirt, -_half),
    Vector3(_half, _h2 - 0.04, _half),
    _earth,
    SurfaceMark.stone,
    510,
    jitter: 0.05,
    keepBottom: true,
  );
  // Tapa de pasto que cuelga un poco por los costados, con mechones.
  PieceMeshes.box(
    b,
    Vector3(-_half - 0.004, _h2 - 0.06, -_half - 0.004),
    Vector3(_half + 0.004, _h2, _half + 0.004),
    _grass,
    SurfaceMark.leaves,
  );
  _v2Tufts(b, _h2, 7, 520);
}

/// Techo plano de pasto (etapa 5b): tablas abajo (se ven desde adentro),
/// una capa de tierra y la tapa de pasto con mechones, como el bloque de
/// tierra pero de un palmo de alto.
void _v3SodRoof(MeshBuilder b) {
  PieceMeshes.box(
    b,
    Vector3(-_half, -0.03, -_half),
    Vector3(_half, -0.005, _half),
    PieceMeshes._plankTint(77),
    SurfaceMark.bark,
  );
  // La tierra, hasta la tapa (0,28: la cumbre de la loma de al lado).
  PieceMeshes.box(
    b,
    Vector3(-_half, -0.005, -_half),
    Vector3(_half, 0.27, _half),
    _earth,
    SurfaceMark.stone,
  );
  // Tapa facetada: 0,28 en los bordes (se une a la loma) y un poco de
  // domo con relieve adentro (corrida 15).
  const n = 6, e = _half + 0.004;
  double top(double x, double z) {
    final env = math.sin(math.pi * (x + e) / (2 * e)) *
        math.sin(math.pi * (z + e) / (2 * e));
    final lump = math.sin(23 * x + 0.4) * math.cos(19 * z + 2.2) +
        0.5 * math.sin(41 * x + 37 * z + 1.1);
    return 0.28 + env * (0.03 + 0.025 * lump);
  }

  var tri = 0;
  Vector3 p(int i, int k) {
    final x = -e + 2 * e * i / n, z = -e + 2 * e * k / n;
    return Vector3(x, top(x, z), z);
  }

  for (var i = 0; i < n; i++) {
    for (var k = 0; k < n; k++) {
      for (final t in [
        [p(i, k), p(i + 1, k), p(i + 1, k + 1)],
        [p(i, k), p(i + 1, k + 1), p(i, k + 1)],
      ]) {
        final hh = _v2Hash(tri++, 533);
        var col = _grass * (0.88 + 0.2 * hh);
        if (hh > 0.88) col = col * 0.75 + _earth * 0.25;
        final mid = (t[0] + t[1] + t[2]) / 3;
        PieceMeshes._triOut(
            b, t[0], t[1], t[2], mid - Vector3(0, 1, 0), col, SurfaceMark.stone);
      }
    }
  }
  _v3Tufts(b, 9, 530, (u, v) {
    final x = -e + 2 * e * (0.1 + 0.8 * u), z = -e + 2 * e * (0.1 + 0.8 * v);
    return Vector3(x, top(x, z), z);
  });
}

/// Mechones de pasto facetados sobre una tapa a la altura [y].
void _v2Tufts(MeshBuilder b, double y, int n, int seed) {
  for (var k = 0; k < n; k++) {
    final x = -_half + 0.04 + (_c2 - 0.08) * _v2Hash(seed + k, 1);
    final z = -_half + 0.04 + (_c2 - 0.08) * _v2Hash(seed + k, 2);
    final h = 0.03 + 0.025 * _v2Hash(seed + k, 3);
    final a = Vector3(x - 0.014, y, z), c = Vector3(x + 0.014, y, z + 0.006);
    final tip = Vector3(x + 0.004, y + h, z + 0.002);
    final back = Vector3(x, y - 0.01, z - 0.01);
    PieceMeshes._triOut(b, a, c, tip, back, _grass * 1.1, SurfaceMark.leaves);
  }
}

void _v2WoodHalf(MeshBuilder b) {
  const h = _h2 / 2;
  PieceMeshes.box(
    b,
    Vector3(-_half + 0.02, -PieceMeshes.skirt, -_half + 0.02),
    Vector3(_half - 0.02, h - 0.03, _half - 0.02),
    PieceMeshes._woodDark,
    SurfaceMark.bark,
  );
  for (final (x, z) in [(-1.0, -1.0), (1.0, -1.0), (-1.0, 1.0), (1.0, 1.0)]) {
    PieceMeshes._post(b, x * (_half - 0.025), z * (_half - 0.025), h, w: 0.022);
  }
  // Tapa de tablas a lo largo de x.
  const n = 5;
  for (var k = 0; k < n; k++) {
    final z0 = -_half + k * _c2 / n + 0.003, z1 = z0 + _c2 / n - 0.006;
    PieceMeshes._rough(
      b,
      Vector3(-_half, h - 0.03, z0),
      Vector3(_half, h, z1),
      PieceMeshes._plankTint(90 + k),
      SurfaceMark.bark,
      530 + k,
      jitter: 0.08,
    );
  }
}

// ── Aberturas ────────────────────────────────────────────────────────

void _v2GlassWindow(MeshBuilder b, {required bool ashlar}) {
  const lo = 0.15, hi = 0.33, side = 0.085;
  if (ashlar) {
    _v2AshlarRows(b, -_half, _half, 0, lo, -0.036, 0.036, seed: 5);
    _v2AshlarRows(b, -_half, -side, lo, hi, -0.036, 0.036, seed: 6);
    _v2AshlarRows(b, side, _half, lo, hi, -0.036, 0.036, seed: 7);
    _v2AshlarRows(b, -_half, _half, hi, _h2, -0.036, 0.036, seed: 8);
  } else {
    _v2BrickWall(b, -_half, _half, 0, lo, seed: 1);
    _v2BrickWall(b, -_half, -side, lo, hi, seed: 2);
    _v2BrickWall(b, side, _half, lo, hi, seed: 3);
    _v2BrickWall(b, -_half, _half, hi, _h2, seed: 4);
  }
  // Alféizar, dintel, marco y vidrio con su cruz.
  final frame = ashlar ? PieceMeshes._woodDark : PieceMeshes._woodLight;
  PieceMeshes.box(
    b,
    Vector3(-side - 0.015, lo - 0.014, -0.04),
    Vector3(side + 0.015, lo, 0.05),
    ashlar ? _ashlar : _ashlar * 0.95,
    SurfaceMark.stone,
  );
  PieceMeshes.box(
    b,
    Vector3(-side, lo, -0.006),
    Vector3(side, hi, 0.006),
    _glass,
    SurfaceMark.plain,
  );
  PieceMeshes.box(
    b,
    Vector3(-0.007, lo, -0.01),
    Vector3(0.007, hi, 0.01),
    frame,
    SurfaceMark.bark,
  );
  PieceMeshes.box(
    b,
    Vector3(-side, (lo + hi) / 2 - 0.007, -0.01),
    Vector3(side, (lo + hi) / 2 + 0.007, 0.01),
    frame,
    SurfaceMark.bark,
  );
  for (final s in [-1.0, 1.0]) {
    PieceMeshes.box(
      b,
      Vector3(s > 0 ? side - 0.012 : -side, lo, -0.012),
      Vector3(s > 0 ? side : -side + 0.012, hi, 0.012),
      frame,
      SurfaceMark.bark,
    );
  }
}

/// Puntos de un octágono de radio [r] centrado en (0, [cy]) en el plano
/// z = [z].
List<Vector3> _v2Octagon(double r, double cy, double z) => [
  for (var k = 0; k < 8; k++)
    Vector3(
      math.cos(k * math.pi / 4 + math.pi / 8) * r,
      cy + math.sin(k * math.pi / 4 + math.pi / 8) * r,
      z,
    ),
];

/// Ventana o puerta redondas (casa del Hobbit) en una pared de adobe.
/// Radio del hueco de la puerta redonda y alto de su centro (modelo).
const v2RoundDoorRadius = 0.16, v2RoundDoorCenter = 0.19;

void _v2RoundOpening(MeshBuilder b, {required bool door}) {
  // La puerta: 0,32 de modelo de hueco (0,56 u en el mundo, §3.1).
  final r = door ? v2RoundDoorRadius : 0.07;
  final cy = door ? v2RoundDoorCenter : 0.24;
  // Paños de adobe alrededor del hueco (cuadrado del lado del octágono).
  final hx = r * 0.95;
  _v2AdobeWall(b, -_half, -hx, 0, _h2, seed: 1);
  _v2AdobeWall(b, hx, _half, 0, _h2, seed: 2);
  _v2AdobeWall(b, -hx, hx, cy + r * 0.92, _h2, seed: 3);
  if (!door) _v2AdobeWall(b, -hx, hx, 0, cy - r * 0.92, seed: 4);
  // Marco de madera: ocho tablitas en anillo.
  final outer = _v2Octagon(r + 0.022, cy, 0);
  final inner = _v2Octagon(r, cy, 0);
  final center = Vector3(0, cy, 0);
  for (var k = 0; k < 8; k++) {
    if (door && (k == 5 || k == 6)) continue; // abajo, el umbral
    final j = (k + 1) % 8;
    final f = [outer[k], outer[j], inner[j], inner[k]];
    final front = [for (final v in f) v + Vector3(0, 0, 0.048)];
    final back = [for (final v in f) v - Vector3(0, 0, 0.048)];
    PieceMeshes._quadOut(
      b,
      front,
      center - Vector3(0, 0, 1),
      PieceMeshes._woodDark,
      SurfaceMark.bark,
    );
    PieceMeshes._quadOut(
      b,
      back,
      center + Vector3(0, 0, 1),
      PieceMeshes._woodDark,
      SurfaceMark.bark,
    );
    PieceMeshes._quadOut(
      b,
      [
        outer[k] + Vector3(0, 0, 0.048),
        outer[j] + Vector3(0, 0, 0.048),
        outer[j] - Vector3(0, 0, 0.048),
        outer[k] - Vector3(0, 0, 0.048),
      ],
      center,
      PieceMeshes._woodDark * 0.9,
      SurfaceMark.bark,
    );
  }
  if (door) {
    // Umbral de piedra.
    PieceMeshes.box(
      b,
      Vector3(-r - 0.02, -0.01, -0.05),
      Vector3(r + 0.02, 0.012, 0.06),
      _ashlar * 0.9,
      SurfaceMark.stone,
    );
  }
  // La hoja de la puerta va aparte (`PieceMeshes.doorLeaf`, §7.3); la
  // ventana lleva su vidrio.
  if (door) return;
  PieceMeshes._appendTransformed(
    b,
    _v2RoundDisk(r, door: false).build(),
    Matrix4.translationValues(0, cy, 0),
  );
}

/// La hoja de la puerta redonda: el disco verde con su pomo, centrado en
/// el origen.
MeshBuilder v2RoundDoorLeaf() => _v2RoundDisk(v2RoundDoorRadius, door: true);

MeshBuilder _v2RoundDisk(double r, {required bool door}) {
  // Un disco verde (la puerta) o el vidrio.
  final disk = MeshBuilder();
  final rim = _v2Octagon(r - 0.004, 0, 0);
  final col = door ? _hobbitGreen : _glass;
  const mark = SurfaceMark.plain;
  final t = door ? 0.012 : 0.004;
  for (var k = 0; k < 8; k++) {
    final j = (k + 1) % 8;
    for (final s in [1.0, -1.0]) {
      final a = rim[k] + Vector3(0, 0, s * t),
          c = rim[j] + Vector3(0, 0, s * t);
      PieceMeshes._triOut(
        disk,
        a,
        c,
        Vector3(0, 0, s * t),
        Vector3(0, 0, -s),
        col,
        mark,
      );
    }
    PieceMeshes._quadOut(
      disk,
      [
        rim[k] + Vector3(0, 0, t),
        rim[j] + Vector3(0, 0, t),
        rim[j] - Vector3(0, 0, t),
        rim[k] - Vector3(0, 0, t),
      ],
      Vector3.zero(),
      col * 0.85,
      mark,
    );
  }
  if (door) {
    // Pomo dorado al medio.
    PieceMeshes._gem(disk, Vector3(0, 0, 0.02), 0.012, Vector3(0.9, 0.72, 0.3));
  }
  return disk;
}

void _v2Arch(MeshBuilder b) {
  const pier = 0.08, top = 0.27;
  _v2AshlarRows(b, -_half, -_half + pier, 0, top, -0.04, 0.04, seed: 9);
  _v2AshlarRows(b, _half - pier, _half, 0, top, -0.04, 0.04, seed: 10);
  // Dovelas en medio círculo y la pared de encima.
  const r0 = _half - pier, r1 = _half - 0.005, n = 7;
  for (var k = 0; k < n; k++) {
    final a0 = math.pi * k / n, a1 = math.pi * (k + 1) / n;
    final p = [
      Vector3(math.cos(a0) * r0, top + math.sin(a0) * r0 * 0.55, -0.042),
      Vector3(math.cos(a1) * r0, top + math.sin(a1) * r0 * 0.55, -0.042),
      Vector3(math.cos(a1) * r1, top + math.sin(a1) * r1 * 0.55, -0.042),
      Vector3(math.cos(a0) * r1, top + math.sin(a0) * r1 * 0.55, -0.042),
    ];
    final back = [for (final v in p) v + Vector3(0, 0, 0.084)];
    final c = (p[0] + p[2]) * 0.5 + Vector3(0, 0, 0.042);
    final col = _ashlar * (0.92 + 0.1 * _v2Hash(k, 63));
    PieceMeshes._quadOut(b, p, c, col, SurfaceMark.stone);
    PieceMeshes._quadOut(b, back, c, col, SurfaceMark.stone);
    for (var i = 0; i < 4; i++) {
      final j = (i + 1) % 4;
      PieceMeshes._quadOut(
        b,
        [p[i], p[j], back[j], back[i]],
        c,
        col * 0.85,
        SurfaceMark.stone,
      );
    }
  }
  _v2AshlarRows(b, -_half, -r1 * 0.75, top, _h2, -0.04, 0.04, seed: 11);
  _v2AshlarRows(b, r1 * 0.75, _half, top, _h2, -0.04, 0.04, seed: 12);
  PieceMeshes.box(
    b,
    Vector3(-r1 * 0.75, top + r1 * 0.55, -0.04),
    Vector3(r1 * 0.75, _h2, 0.04),
    _ashlar * 0.95,
    SurfaceMark.stone,
  );
}

// ── Techos ───────────────────────────────────────────────────────────

/// Alto del faldón (como el de v1) en z.
double _v2RoofY(double z) {
  const over = 0.07, rise = 0.24;
  const z0 = -_half - over;
  return _h2 - 0.02 + rise * (z - z0) / (_half - z0);
}

void _v2TileRoof(MeshBuilder b) {
  const over = 0.07, rows = 5;
  const z0 = -_half - over, z1 = _half;
  _v3Lining(b, _v2RoofY, z0, z1, _tile * 0.6);
  for (var l = 0; l < rows; l++) {
    final za = z0 + (z1 - z0) * l / rows - 0.015,
        zb = z0 + (z1 - z0) * (l + 1) / rows;
    // Canales: tejas de a pares en cada hilera, con su lomo.
    const n = 4;
    for (var i = 0; i < n; i++) {
      final xa = -_half - 0.02 + (_c2 + 0.04) * i / n,
          xb = xa + (_c2 + 0.04) / n - 0.004;
      final col = _tile * (0.88 + 0.16 * _v2Hash(l * n + i, 65));
      final lift = 0.014 * (rows - l) / rows + 0.008;
      PieceMeshes._slab(
        b,
        [
          Vector3(xa, _v2RoofY(za) + lift, za),
          Vector3(xb, _v2RoofY(za) + lift, za),
          Vector3(xb, _v2RoofY(zb), zb),
          Vector3(xa, _v2RoofY(zb), zb),
        ],
        0.018,
        col,
      );
    }
  }
  // Cumbrera de tejas.
  PieceMeshes.box(
    b,
    Vector3(-_half - 0.02, _v2RoofY(z1) - 0.01, z1 - 0.03),
    Vector3(_half + 0.02, _v2RoofY(z1) + 0.03, z1 + 0.004),
    _tile * 0.8,
    SurfaceMark.stone,
  );
}

void _v2BoardRoof(MeshBuilder b) {
  const over = 0.07, n = 6;
  const z0 = -_half - over, z1 = _half;
  _v3Lining(b, _v2RoofY, z0, z1, PieceMeshes._woodDark);
  for (var k = 0; k < n; k++) {
    final xa = -_half - 0.02 + (_c2 + 0.04) * k / n,
        xb = xa + (_c2 + 0.04) / n - 0.005;
    final lift = k.isEven ? 0.006 : 0.0;
    PieceMeshes._slab(
      b,
      [
        Vector3(xa, _v2RoofY(z0) + lift, z0),
        Vector3(xb, _v2RoofY(z0) + lift, z0),
        Vector3(xb, _v2RoofY(z1) + lift, z1),
        Vector3(xa, _v2RoofY(z1) + lift, z1),
      ],
      0.022,
      PieceMeshes._plankTint(110 + k),
    );
  }
  PieceMeshes.box(
    b,
    Vector3(-_half - 0.02, _v2RoofY(z1) - 0.01, z1 - 0.025),
    Vector3(_half + 0.02, _v2RoofY(z1) + 0.035, z1 + 0.005),
    PieceMeshes._woodDark,
    SurfaceMark.bark,
  );
}

/// La loma de pasto (corrida 15): un montículo de tierra con pasto, no
/// una bóveda lisa. Tapa facetada con relieve (cero en las uniones con la
/// loma vecina y con el techo de pasto de adentro), el alero caído e
/// irregular con la tierra asomando, tablas por debajo y mechones grandes.
/// Sube de −z (el alero, afuera) a +z (adentro, a 0,28 sobre la pared);
/// la esquina ([corner]) baja también hacia −x.
void _v3Mound(MeshBuilder b, {required bool corner}) {
  const over = 0.06, n = 7;
  const low = _h2 - 0.03, high = _h2 + 0.28;
  const x0 = -_half - over, z0 = -_half - over, x1 = _half, z1 = _half;
  final xa = corner ? x0 : -_half - 0.005;
  const xb = _half + 0.005;
  double tOf(double x, double z) {
    final tz = ((z - z0) / (z1 - z0)).clamp(0.0, 1.0);
    if (!corner) return tz;
    return math.min(tz, ((x - x0) / (x1 - x0)).clamp(0.0, 1.0));
  }

  double top(double x, double z) {
    final t = tOf(x, z);
    final seam = corner
        ? math.min(1.0, (x1 - x) / 0.12).clamp(0.0, 1.0) *
            math.min(1.0, (z1 - z) / 0.12).clamp(0.0, 1.0)
        : math.sin(math.pi * ((x - xa) / (xb - xa)).clamp(0.0, 1.0));
    final lump = math.sin(23 * x + 1.3) * math.cos(19 * z + 0.7) +
        0.5 * math.sin(41 * x - 37 * z + 2.1);
    return low +
        (high - low) * math.sin(t * math.pi / 2) +
        0.03 * lump * math.sin(math.pi * t) * seam;
  }

  // La grilla de la tapa; en el borde de afuera, caída y corrida.
  final pts = List.generate(n + 1, (i) => List.filled(n + 1, Vector3.zero()));
  for (var i = 0; i <= n; i++) {
    for (var k = 0; k <= n; k++) {
      var x = xa + (xb - xa) * i / n, z = z0 + (z1 - z0) * k / n;
      var y = top(x, z);
      final rim = k == 0 || (corner && i == 0);
      if (rim) {
        // Las puntas que tocan a la vecina caen lo mismo de los dos lados.
        final seamPt = (!corner && (i == 0 || i == n)) || i == n || k == n;
        final h = seamPt ? 0.5 : _v2Hash(i * 13 + k, 541);
        y -= 0.012 + 0.024 * h;
        final push = seamPt ? 0.0 : 0.022 * _v2Hash(i * 7 + k, 543);
        if (k == 0) z -= push;
        if (corner && i == 0) x -= push;
      }
      pts[i][k] = Vector3(x, y, z);
    }
  }
  // Tapa: cada triángulo con su tono, facetado como el terreno.
  var tri = 0;
  void face(Vector3 a, Vector3 c, Vector3 d) {
    final hh = _v2Hash(tri++, 547);
    var col = _grass * (0.88 + 0.2 * hh);
    if (hh > 0.88) col = col * 0.75 + _earth * 0.25;
    final mid = (a + c + d) / 3;
    PieceMeshes._triOut(
        b, a, c, d, mid - Vector3(0, 1, 0), col, SurfaceMark.stone);
  }

  for (var i = 0; i < n; i++) {
    for (var k = 0; k < n; k++) {
      face(pts[i][k], pts[i + 1][k], pts[i + 1][k + 1]);
      face(pts[i][k], pts[i + 1][k + 1], pts[i][k + 1]);
    }
  }
  // Abajo, tablas (se ven desde adentro).
  for (var i = 0; i < n; i++) {
    for (var k = 0; k < n; k++) {
      Vector3 d(Vector3 p) => p - Vector3(0, 0.075, 0);
      final a = d(pts[i][k]), c = d(pts[i + 1][k]);
      final e = d(pts[i + 1][k + 1]), f = d(pts[i][k + 1]);
      final col = PieceMeshes._plankTint(560 + k);
      PieceMeshes._triOut(b, a, c, e, (a + e) / 2 + Vector3(0, 1, 0), col,
          SurfaceMark.bark);
      PieceMeshes._triOut(b, a, e, f, (a + e) / 2 + Vector3(0, 1, 0), col,
          SurfaceMark.bark);
    }
  }
  // La tierra que asoma bajo el pasto en el alero, de alto irregular.
  final mid = Vector3(corner ? 0.1 : 0, high, 0.1);
  void skirt(Vector3 a, Vector3 c, int k) {
    final da = 0.07 + 0.04 * _v2Hash(k, 549), dc = 0.07 + 0.04 * _v2Hash(k + 1, 549);
    final a2 = a - Vector3(0, da, 0), c2 = c - Vector3(0, dc, 0);
    final col = _earth * (0.9 + 0.15 * _v2Hash(k, 551));
    PieceMeshes._triOut(b, a, c, c2, mid, col, SurfaceMark.stone);
    PieceMeshes._triOut(b, a, c2, a2, mid, col, SurfaceMark.stone);
  }

  for (var i = 0; i < n; i++) {
    skirt(pts[i][0], pts[i + 1][0], i);
  }
  if (corner) {
    for (var k = 0; k < n; k++) {
      skirt(pts[0][k], pts[0][k + 1], 40 + k);
    }
  }
  _v3Tufts(b, 12, 570, (u, v) {
    final x = xa + (xb - xa) * (0.08 + 0.84 * u);
    final z = z0 + (z1 - z0) * (0.12 + 0.8 * v);
    return Vector3(x, top(x, z), z);
  });
}

/// Mechones de pasto grandes, de tres hojas, donde dice [at] (u, v en
/// 0..1).
void _v3Tufts(
    MeshBuilder b, int n, int seed, Vector3 Function(double u, double v) at) {
  final tuft = _grass * 1.15 + Vector3(0.03, 0.02, 0);
  for (var k = 0; k < n; k++) {
    final p = at(_v2Hash(seed + k, 1), _v2Hash(seed + k, 2));
    final h = 0.05 + 0.04 * _v2Hash(seed + k, 3);
    for (var j = 0; j < 3; j++) {
      final a = (j + _v2Hash(seed + k, 4)) * math.pi * 2 / 3;
      final dx = math.cos(a), dz = math.sin(a);
      final base0 = p + Vector3(-dz * 0.012, -0.01, dx * 0.012);
      final base1 = p + Vector3(dz * 0.012, -0.01, -dx * 0.012);
      final tip = p + Vector3(dx * h * 0.45, h, dz * h * 0.45);
      PieceMeshes._triOut(b, base0, base1, tip, p - Vector3(dx, 0, dz),
          tuft * (0.92 + 0.12 * j / 2), SurfaceMark.leaves);
    }
  }
}

// ── Escaleras ────────────────────────────────────────────────────────

/// Escalera de madera: cuatro peldaños que suben de −z a +z un nivel
/// entero (como `WalkSurfaces`), con los costados cerrados escalonados
/// (de cada peldaño hasta el suelo de la pieza) y contrahuellas. Antes los
/// costados eran dos largueros finos en diagonal, y de lado se veía uno
/// suelto cruzando en el aire (corrida 12 de `--prueba-obra`).
void _v2WoodStairs(MeshBuilder b) {
  const steps = 4, run = _c2 / steps, rise = _h2 / steps;
  for (var k = 0; k < steps; k++) {
    final z0 = -_half + k * run, y = (k + 1) * rise;
    for (final s in [-1.0, 1.0]) {
      final x = s * (_half - 0.022);
      PieceMeshes.box(
        b,
        Vector3(x - 0.014, -0.02, z0),
        Vector3(x + 0.014, y - 0.012, z0 + run + (k == steps - 1 ? 0 : 0.002)),
        PieceMeshes._woodDark * (0.92 + 0.06 * (k & 1)),
        SurfaceMark.bark,
      );
    }
    // La contrahuella, un poco metida.
    PieceMeshes.box(
      b,
      Vector3(-_half + 0.036, y - rise - 0.01, z0 + 0.004),
      Vector3(_half - 0.036, y - 0.03, z0 + 0.016),
      PieceMeshes._woodDark * 1.08,
      SurfaceMark.bark,
    );
    PieceMeshes._rough(
      b,
      Vector3(-_half + 0.006, y - 0.03, z0 - 0.012),
      Vector3(_half - 0.006, y, z0 + run),
      PieceMeshes._plankTint(120 + k),
      SurfaceMark.bark,
      560 + k,
      jitter: 0.08,
    );
  }
}

/// Escalinata de piedra: cuatro escalones macizos de la piedra del
/// cimiento (gris tibio con su tono cada uno, no yeso; corrida 13), algo
/// más angostos que la celda, sobre un mortero oscuro.
void _v2StoneStairs(MeshBuilder b) {
  const steps = 4, run = _c2 / steps, rise = _h2 / steps;
  const side = _half - 0.035;
  for (var k = 0; k < steps; k++) {
    final z0 = -_half + k * run;
    final bottom = k == 0 ? -PieceMeshes.skirt : 0.0;
    PieceMeshes.box(
      b,
      Vector3(-side + 0.004, bottom, z0 + 0.004),
      Vector3(side - 0.004, (k + 1) * rise - 0.004, _half),
      _footStone * 0.55,
      SurfaceMark.stone,
    );
    PieceMeshes._rough(
      b,
      Vector3(-side, k * rise + 0.003, z0),
      Vector3(side, (k + 1) * rise, z0 + run + 0.002),
      _footStone * (0.82 + 0.18 * _v2Hash(k, 73)),
      SurfaceMark.stone,
      570 + k,
      jitter: 0.04,
      keepBottom: true,
    );
  }
}

/// Escalera de mano: va delante del borde (+z), apoyada en la pared.
void _v2Ladder(MeshBuilder b) {
  const z = 0.05, w = 0.09;
  for (final s in [-1.0, 1.0]) {
    PieceMeshes._rough(
      b,
      Vector3(s * w - 0.012, 0, z - 0.012),
      Vector3(s * w + 0.012, _h2 + 0.04, z + 0.012),
      PieceMeshes._woodDark,
      SurfaceMark.bark,
      580 + s.toInt(),
      jitter: 0.12,
    );
  }
  const rungs = 6;
  for (var k = 0; k < rungs; k++) {
    final y = 0.05 + k * (_h2 - 0.04) / rungs;
    PieceMeshes.box(
      b,
      Vector3(-w, y - 0.008, z - 0.008),
      Vector3(w, y + 0.008, z + 0.008),
      PieceMeshes._woodLight,
      SurfaceMark.bark,
    );
  }
}

// ── Vallas ───────────────────────────────────────────────────────────

void _v2PicketFence(MeshBuilder b) {
  PieceMeshes._post(b, -_half + 0.015, 0, 0.24, w: 0.018);
  PieceMeshes._post(b, _half - 0.015, 0, 0.24, w: 0.018);
  for (final y in [0.07, 0.17]) {
    PieceMeshes.box(
      b,
      Vector3(-_half, y - 0.01, -0.016),
      Vector3(_half, y + 0.01, -0.004),
      PieceMeshes._woodDark,
      SurfaceMark.bark,
    );
  }
  const n = 7;
  for (var k = 0; k < n; k++) {
    final x = -_half + 0.04 + k * (_c2 - 0.08) / (n - 1);
    final top = 0.22 + 0.015 * (k.isEven ? 1 : 0);
    PieceMeshes._rough(
      b,
      Vector3(x - 0.02, 0, -0.004),
      Vector3(x + 0.02, top, 0.008),
      PieceMeshes._plankTint(130 + k),
      SurfaceMark.bark,
      590 + k,
      jitter: 0.1,
    );
  }
}

void _v2Railing(MeshBuilder b) {
  PieceMeshes._post(b, -_half + 0.015, 0, 0.2, w: 0.016);
  PieceMeshes._post(b, _half - 0.015, 0, 0.2, w: 0.016);
  PieceMeshes._rough(
    b,
    Vector3(-_half, 0.18, -0.014),
    Vector3(_half, 0.205, 0.014),
    PieceMeshes._woodLight,
    SurfaceMark.bark,
    600,
    jitter: 0.1,
  );
  for (var k = 1; k < 6; k++) {
    final x = -_half + k * _c2 / 6;
    PieceMeshes.box(
      b,
      Vector3(x - 0.006, 0.0, -0.006),
      Vector3(x + 0.006, 0.18, 0.006),
      PieceMeshes._wood,
      SurfaceMark.bark,
    );
  }
}

void _v2LowWall(MeshBuilder b) {
  PieceMeshes.box(
    b,
    Vector3(-_half, -PieceMeshes.skirt, -0.045),
    Vector3(_half, 0.16, 0.045),
    PieceMeshes._stone * 0.55,
    SurfaceMark.stone,
  );
  for (var k = 0; k < 2; k++) {
    final n = 3 + k;
    for (var i = 0; i < n; i++) {
      final xa = -_half + _c2 * i / n, xb = -_half + _c2 * (i + 1) / n;
      PieceMeshes._rough(
        b,
        Vector3(xa + 0.004, k * 0.09, -0.05),
        Vector3(xb - 0.004, k * 0.09 + 0.09, 0.05),
        PieceMeshes._stone * (0.84 + 0.18 * _v2Hash(k * 7 + i, 75)),
        SurfaceMark.stone,
        610 + k * 7 + i,
        jitter: 0.2,
      );
    }
  }
}

void _v2Column(MeshBuilder b) {
  PieceMeshes.box(
    b,
    Vector3(-0.07, -PieceMeshes.skirt, -0.07),
    Vector3(0.07, 0.04, 0.07),
    _ashlar * 0.92,
    SurfaceMark.stone,
  );
  PieceMeshes._cylinder(
    b,
    0.055,
    0.05,
    0.04,
    _h2 - 0.04,
    8,
    _ashlar,
    SurfaceMark.stone,
  );
  PieceMeshes.box(
    b,
    Vector3(-0.072, _h2 - 0.045, -0.072),
    Vector3(0.072, _h2, 0.072),
    _ashlar * 0.95,
    SurfaceMark.stone,
  );
}

// ── Cimientos y vigas de v3 (`construccion_v3.md` §2.1) ───────────

/// Lo que se hunde un cimiento bajo su pie (2 niveles, §2.1).
const v3Sink = 2 * _h2;

/// Pilar de piedra: piedras apiladas con un capitel tallado; baja hasta
/// 2 niveles bajo su pie (lo que queda bajo el terreno no se ve).
/// El pilar de piedra con [depth] (unidades de modelo) bajo su pie hasta
/// el terreno: una sola pieza (`construccion_v3.md` §2.1). Basa ancha
/// hundida en el suelo, fuste de sillar continuo (sin rendijas: no es una
/// pila de bloques) y capitel bajo el piso.
MeshArrays v3PillarModel(double depth) {
  final b = MeshBuilder();
  _v3Pillar(b, depth);
  return b.build();
}

void _v3Pillar(MeshBuilder b, [double depth = v3Sink]) {
  const w = 0.058;
  // La basa: piedra tosca medio hundida (0,04) en el terreno.
  // Un tramo que no toca el suelo (sobre otro o colgado) no la lleva.
  final stands = depth > 0;
  final foot = stands ? -depth : -0.04;
  if (stands) {
    PieceMeshes._rough(
      b,
      Vector3(-w - 0.03, foot - 0.04, -w - 0.03),
      Vector3(w + 0.03, foot + 0.04, w + 0.03),
      _footStone * 0.8,
      SurfaceMark.stone,
      901,
      jitter: 0.08,
    );
  }
  // El fuste: sillares de la piedra del cimiento (gris tibio, no yeso;
  // corrida 13), cada uno con su tono, sobre el mortero oscuro.
  PieceMeshes.box(
    b,
    Vector3(-w + 0.004, foot + 0.04, -w + 0.004),
    Vector3(w - 0.004, _h2 - 0.02, w - 0.004),
    _footStone * 0.55,
    SurfaceMark.stone,
  );
  const course = 0.07;
  var top = _h2 - 0.02;
  for (var k = 0; top > foot + 0.04; k++) {
    final lo = math.max(top - course, foot + 0.04);
    PieceMeshes.box(
      b,
      Vector3(-w, lo + 0.003, -w),
      Vector3(w, top - 0.003, w),
      _footStone * (0.8 + 0.22 * _v2Hash(k, 905)),
      SurfaceMark.stone,
    );
    top = lo;
  }
  // Una losa simple a ras del piso (sin capitel de columna).
  PieceMeshes.box(
    b,
    Vector3(-w - 0.016, _h2 - 0.02, -w - 0.016),
    Vector3(w + 0.016, _h2, w + 0.016),
    _footStone * 0.9,
    SurfaceMark.stone,
  );
}

/// Pilote de tronco (etapa 5a) que baja [depth] bajo su pie, en
/// unidades de modelo.
MeshArrays v3LogPileModel(double depth) {
  final b = MeshBuilder();
  _v3LogPile(b, depth);
  return b.build();
}

/// Un tronco redondo parado sobre una piedra tosca medio hundida, del
/// terreno al piso: el pilar de una casa de madera en la loma.
void _v3LogPile(MeshBuilder b, [double depth = v3Sink]) {
  // Un tramo sobre otro o colgado: el tronco solo, de tope a tope.
  final stands = depth > 0;
  final foot = stands ? -depth : -0.05;
  if (stands) {
    PieceMeshes._rough(
      b,
      Vector3(-0.1, foot - 0.04, -0.1),
      Vector3(0.1, foot + 0.05, 0.1),
      _footStone * 0.78,
      SurfaceMark.stone,
      931,
      jitter: 0.14,
    );
  }
  // El tronco: el de la pared, parado (de y a lo largo de su eje).
  // Grueso y de 10 caras: con 0,048 y 8 se leía como un listón cuadrado
  // (corrida 14).
  const sides = 10, r = 0.066;
  final col = _v3LogColor(5);
  for (var k = 0; k < sides; k++) {
    final a0 = (k + 0.5) * 2 * math.pi / sides,
        a1 = (k + 1.5) * 2 * math.pi / sides;
    Vector3 at(double y, double a) =>
        Vector3(math.cos(a) * r, y, math.sin(a) * r);
    final shade = 0.84 + 0.16 * (0.5 + 0.5 * math.cos((a0 + a1) / 2 - 0.8));
    PieceMeshes._quadOut(
      b,
      [at(foot + 0.05, a0), at(_h2, a0), at(_h2, a1), at(foot + 0.05, a1)],
      Vector3(0, (foot + _h2) / 2, 0),
      col * shade,
      SurfaceMark.bark,
    );
  }
  // La cabeza del tronco bajo el piso: un corte claro.
  final cut = PieceMeshes._woodLight;
  for (var k = 0; k < sides; k++) {
    final a0 = (k + 0.5) * 2 * math.pi / sides,
        a1 = (k + 1.5) * 2 * math.pi / sides;
    PieceMeshes._triOut(
      b,
      Vector3(0, _h2, 0),
      Vector3(math.cos(a0) * r, _h2, math.sin(a0) * r),
      Vector3(math.cos(a1) * r, _h2, math.sin(a1) * r),
      Vector3(0, _h2 - r, 0),
      cut,
      SurfaceMark.plain,
    );
    // Y el corte de abajo, que se ve cuando cuelga.
    if (!stands) {
      PieceMeshes._triOut(
        b,
        Vector3(0, 0, 0),
        Vector3(math.cos(a0) * r, 0, math.sin(a0) * r),
        Vector3(math.cos(a1) * r, 0, math.sin(a1) * r),
        Vector3(0, r, 0),
        cut * 0.8,
        SurfaceMark.plain,
      );
    }
  }
}

/// Cimiento de celda (§2.1 v3): [depth] bajo su pie, en unidades de modelo.
MeshArrays v3FootingModel(double depth) {
  final b = MeshBuilder();
  _v3Footing(b, depth);
  return b.build();
}

/// Plataforma de cimiento de una celda: basa de piedra tosca medio
/// hundida, hiladas de sillar de todo el ancho (con las vecinas se leen
/// como una plataforma continua, no como cubos) y una cornisa que asoma
/// bajo el piso. Las hiladas se cuentan desde arriba y su tono depende
/// solo de la hilada: celdas vecinas a distinta profundidad coinciden.
void _v3Footing(MeshBuilder b, [double depth = v3Sink]) {
  const h = _c2 / 2;
  final foot = -depth;
  // La basa, más ancha y medio hundida.
  PieceMeshes._rough(
    b,
    Vector3(-h - 0.02, foot - 0.05, -h - 0.02),
    Vector3(h + 0.02, foot + 0.03, h + 0.02),
    PieceMeshes._stone * 0.8,
    SurfaceMark.stone,
    911,
    jitter: 0.05,
  );
  // El mortero, apenas metido: se ve en las juntas entre sillares.
  PieceMeshes.box(
    b,
    Vector3(-h + 0.006, foot + 0.03, -h + 0.006),
    Vector3(h - 0.006, _h2 - 0.028, h - 0.006),
    _footStone * 0.55,
    SurfaceMark.stone,
  );
  // Las hiladas, de la cornisa hacia abajo, de sillares de piedra gris
  // tibia (no de yeso: el tono de antes se leía blanco y liso contra el
  // pasto, corrida 12), traba corrida (la junta cae al medio del de
  // abajo) y cada sillar con su tono.
  const course = 0.07, lip = 0.028;
  var top = _h2 - lip;
  for (var k = 0; top > foot + 0.03; k++) {
    final lo = math.max(top - course, foot + 0.03);
    // Dos sillares por hilada; la junta se corre medio sillar cada vez.
    final cut = k.isEven ? 0.0 : h / 2 * (k % 4 == 1 ? 1 : -1);
    final xs = [-h, cut - 0.0025, cut + 0.0025, h];
    for (var m = 0; m < 2; m++) {
      final shade = 0.8 + 0.22 * _v2Hash(k * 3 + m, 917);
      PieceMeshes.box(
        b,
        Vector3(xs[2 * m], lo + 0.003, -h),
        Vector3(xs[2 * m + 1], top - 0.003, h),
        _footStone * shade,
        SurfaceMark.stone,
      );
    }
    top = lo;
  }
  // La cornisa bajo el piso: asoma un poco de todo el borde.
  PieceMeshes.box(
    b,
    Vector3(-h - 0.012, _h2 - lip, -h - 0.012),
    Vector3(h + 0.012, _h2, h + 0.012),
    _footStone * 0.9,
    SurfaceMark.stone,
  );
}

/// Zócalo de piedra: un muro de piedras irregulares con mortero, del
/// largo de un borde, que baja 2 niveles bajo su pie.
void _v3Plinth(MeshBuilder b) {
  PieceMeshes.box(
    b,
    Vector3(-_half, -v3Sink, -0.04),
    Vector3(_half, _h2 - 0.01, 0.04),
    _mortar * 0.62,
    SurfaceMark.stone,
  );
  const rows = 7;
  const dy = (_h2 + v3Sink) / rows;
  for (var k = 0; k < rows; k++) {
    final n = 3 + (k & 1);
    final off = k.isEven ? 0.0 : _c2 / n / 2;
    for (var i = 0; i < n; i++) {
      final xa = math.max(-_half, -_half + _c2 * i / n - off);
      final xb = math.min(_half, -_half + _c2 * (i + 1) / n - off);
      if (xb - xa < 0.03) continue;
      PieceMeshes._rough(
        b,
        Vector3(xa + 0.003, -v3Sink + k * dy + 0.003, -0.05),
        Vector3(xb - 0.003, -v3Sink + (k + 1) * dy - 0.003, 0.05),
        PieceMeshes._stone * (0.82 + 0.18 * _v2Hash(k * 5 + i, 93)),
        SurfaceMark.stone,
        920 + k * 5 + i,
        jitter: 0.16,
      );
    }
  }
}

/// Viga de madera: un tablón labrado del largo del borde, colgado bajo su
/// pie, con cuatro caras biseladas por el ruido de `_rough`.
void _v3Beam(MeshBuilder b) {
  const t = 0.032, d = 0.05;
  PieceMeshes._rough(
    b,
    Vector3(-_half - 0.012, -d, -t),
    Vector3(_half + 0.012, 0, t),
    PieceMeshes._woodDark * 1.08,
    SurfaceMark.bark,
    960,
    jitter: 0.06,
  );
  // Clavijas en las puntas.
  for (final x in [-_half + 0.03, _half - 0.03]) {
    PieceMeshes.box(
      b,
      Vector3(x - 0.008, -d * 0.62, -t - 0.006),
      Vector3(x + 0.008, -d * 0.38, t + 0.006),
      PieceMeshes._woodDark * 0.7,
      SurfaceMark.bark,
    );
  }
}

/// El largo de la pared diagonal (modelo): la diagonal de una celda.
const _v3Diag = _c2 * 1.4142135623730951;

/// Un muro de piedras irregulares de largo [len] y alto [top], centrado
/// en x, con su zócalo bajo tierra como las paredes.
void _v3StoneRun(MeshBuilder b, double len, double top) {
  final h = len / 2;
  PieceMeshes.box(
    b,
    Vector3(-h, -PieceMeshes.skirt, -0.04),
    Vector3(h, top - 0.01, 0.04),
    _mortar * 0.62,
    SurfaceMark.stone,
  );
  const rows = 4;
  for (var k = 0; k < rows; k++) {
    final n = 4 + (k & 1);
    final off = k.isEven ? 0.0 : len / n / 2;
    for (var i = 0; i < n; i++) {
      final xa = math.max(-h, -h + len * i / n - off);
      final xb = math.min(h, -h + len * (i + 1) / n - off);
      if (xb - xa < 0.03) continue;
      PieceMeshes._rough(
        b,
        Vector3(xa + 0.003, top * k / rows + 0.003, -0.05),
        Vector3(xb - 0.003, top * (k + 1) / rows - 0.003, 0.05),
        PieceMeshes._stone * (0.82 + 0.18 * _v2Hash(k * 7 + i, 97)),
        SurfaceMark.stone,
        980 + k * 7 + i,
        jitter: 0.16,
      );
    }
  }
}

// ── Techos de v3: 45° y cumbreras (`construccion_v3.md` §2.1) ──────

/// Lo que sube un faldón (modelo): 26° (el de v1 y v2) y 45°.
const v3Rise26 = 0.24, v3Rise45 = 0.47;
const _v3Over = 0.07;

/// El alto de un faldón que sube [rise] de −z (alero) a +z (caballete).
double Function(double z) _v3Slope(double rise) {
  const z0 = -_half - _v3Over;
  return (z) => _h2 - 0.02 + rise * (z - z0) / (_half - z0);
}

/// El forro de un techo, de borde a borde bajo sus tejas o tablas: por
/// las juntas entraban rayas de cielo.
void _v3Lining(MeshBuilder b, double Function(double z) y, double z0,
    double z1, Vector3 color) {
  PieceMeshes._slab(
    b,
    [
      Vector3(-_half, y(z0) - 0.01, z0),
      Vector3(_half, y(z0) - 0.01, z0),
      Vector3(_half, y(z1) - 0.01, z1),
      Vector3(-_half, y(z1) - 0.01, z1),
    ],
    0.006,
    color,
  );
}

/// Hileras de tejas con canales sobre la superficie [y] (de −z a +z).
void _v3Tiles(MeshBuilder b, double Function(double z) y,
    {double z0 = -_half - _v3Over, double z1 = _half, int seed = 0}) {
  const rows = 5, n = 4;
  _v3Lining(b, y, z0, z1, _tile * 0.6);
  for (var l = 0; l < rows; l++) {
    final za = z0 + (z1 - z0) * l / rows - 0.015,
        zb = z0 + (z1 - z0) * (l + 1) / rows;
    for (var i = 0; i < n; i++) {
      final xa = -_half - 0.02 + (_c2 + 0.04) * i / n,
          xb = xa + (_c2 + 0.04) / n - 0.004;
      final col = _tile * (0.88 + 0.16 * _v2Hash(seed + l * n + i, 65));
      final lift = 0.014 * (rows - l) / rows + 0.008;
      PieceMeshes._slab(
        b,
        [
          Vector3(xa, y(za) + lift, za),
          Vector3(xb, y(za) + lift, za),
          Vector3(xb, y(zb), zb),
          Vector3(xa, y(zb), zb),
        ],
        0.018,
        col,
      );
    }
  }
}

/// Tablas a lo largo de la pendiente, sobre la superficie [y].
void _v3Boards(MeshBuilder b, double Function(double z) y,
    {double z0 = -_half - _v3Over, double z1 = _half, int seed = 0}) {
  const n = 6;
  _v3Lining(b, y, z0, z1, PieceMeshes._woodDark);
  for (var k = 0; k < n; k++) {
    final xa = -_half - 0.02 + (_c2 + 0.04) * k / n,
        xb = xa + (_c2 + 0.04) / n - 0.005;
    final lift = k.isEven ? 0.006 : 0.0;
    PieceMeshes._slab(
      b,
      [
        Vector3(xa, y(z0) + lift, z0),
        Vector3(xb, y(z0) + lift, z0),
        Vector3(xb, y(z1) + lift, z1),
        Vector3(xa, y(z1) + lift, z1),
      ],
      0.022,
      PieceMeshes._plankTint(110 + seed + k),
    );
  }
}

/// Tres capas de paja escalonadas sobre la superficie [y].
void _v3Thatch(MeshBuilder b, double Function(double z) y) {
  const z0 = -_half - _v3Over, z1 = _half, layers = 3;
  for (var l = 0; l < layers; l++) {
    final za = z0 + (z1 - z0) * l / layers - 0.02,
        zb = z0 + (z1 - z0) * (l + 1) / layers;
    final col = l.isEven
        ? PieceMeshes._straw
        : PieceMeshes._straw * 0.93 + PieceMeshes._strawDark * 0.07;
    final d = 0.012 * (layers - l);
    PieceMeshes._slab(
      b,
      [
        Vector3(-_half - 0.02, y(za) + d, za),
        Vector3(_half + 0.02, y(za) + d, za),
        Vector3(_half + 0.02, y(zb), zb),
        Vector3(-_half - 0.02, y(zb), zb),
      ],
      0.05,
      col,
    );
  }
  PieceMeshes.box(
    b,
    Vector3(-_half - 0.02, y(z1) - 0.01, z1 - 0.025),
    Vector3(_half + 0.02, y(z1) + 0.035, z1 + 0.005),
    PieceMeshes._woodDark,
    SurfaceMark.bark,
  );
}

/// Cumbrera: la celda del medio de un techo de fondo impar. Arranca en
/// sus dos bordes a la altura del caballete de un faldón de [rise] (así
/// sigue al faldón vecino) y sube con la misma pendiente hasta el centro.
void _v3Ridge(MeshBuilder b, double rise, {required bool tiles}) {
  final slope = rise / (_c2 + _v3Over);
  final edge = _h2 - 0.02 + rise;
  double up(double z) => edge + slope * (z + _half); // de −z al centro
  double down(double z) => edge + slope * (_half - z); // del centro a +z
  if (tiles) {
    _v3Tiles(b, up, z0: -_half, z1: 0, seed: 40);
    // La otra mitad, dada vuelta: la misma función que baja.
    final m = MeshBuilder();
    _v3Tiles(m, up, z0: -_half, z1: 0, seed: 80);
    PieceMeshes._appendTransformed(
        b, m.build(), Matrix4.rotationY(math.pi));
  } else {
    _v3Boards(b, up, z0: -_half, z1: 0, seed: 20);
    _v3Boards(b, down, z0: 0, z1: _half, seed: 30);
  }
  final top = edge + slope * _half;
  PieceMeshes.box(
    b,
    Vector3(-_half - 0.02, top - 0.012, -0.03),
    Vector3(_half + 0.02, top + 0.035, 0.03),
    tiles ? _tile * 0.8 : PieceMeshes._woodDark,
    tiles ? SurfaceMark.stone : SurfaceMark.bark,
  );
}

/// El triángulo de un hastial que sube [rise] sobre la pared, de −x a +x
/// (como `_v2Gable`), de [color].
void _v3GableTri(MeshBuilder b, double rise, Vector3 color, double mark) {
  const t = 0.03;
  final f = [
    Vector3(-_half, _h2, -t),
    Vector3(_half, _h2, -t),
    Vector3(_half, _h2 + rise, -t),
  ];
  final bk = [for (final v in f) Vector3(v.x, v.y, t)];
  final center = Vector3(_half / 2, _h2 + rise / 3, 0);
  PieceMeshes._triOut(b, f[0], f[1], f[2], center, color, mark);
  PieceMeshes._triOut(b, bk[0], bk[1], bk[2], center, color * 0.95, mark);
  for (var i = 0; i < 3; i++) {
    final j = (i + 1) % 3;
    PieceMeshes._quadOut(
        b, [f[i], f[j], bk[j], bk[i]], center, color * 0.85, mark);
  }
}

/// Un pico de [rise] sobre [y0], de −x a +x con la punta al medio.
void _v3PeakTri(MeshBuilder b, double y0, double rise, Vector3 color,
    double mark) {
  const t = 0.03;
  final f = [
    Vector3(-_half, y0, -t),
    Vector3(_half, y0, -t),
    Vector3(0, y0 + rise, -t),
  ];
  final bk = [for (final v in f) Vector3(v.x, v.y, t)];
  final center = Vector3(0, y0 + rise / 3, 0);
  PieceMeshes._triOut(b, f[0], f[1], f[2], center, color, mark);
  PieceMeshes._triOut(b, bk[0], bk[1], bk[2], center, color * 0.95, mark);
  for (var i = 0; i < 3; i++) {
    final j = (i + 1) % 3;
    PieceMeshes._quadOut(
        b, [f[i], f[j], bk[j], bk[i]], center, color * 0.85, mark);
  }
}

// ── Caminos (losetas de una celda pegadas al terreno, §6) ───────────

const _pathSkirt = 0.08, _pathTop = 0.03;

void _v2PathBase(MeshBuilder b, Vector3 color, double mark) => PieceMeshes.box(
  b,
  Vector3(-_half, -_pathSkirt, -_half),
  Vector3(_half, _pathTop - 0.012, _half),
  color,
  mark,
);

void _v2DirtPath(MeshBuilder b) {
  PieceMeshes._rough(
    b,
    Vector3(-_half, -_pathSkirt, -_half),
    Vector3(_half, _pathTop - 0.01, _half),
    _path,
    SurfaceMark.stone,
    620,
    jitter: 0.04,
    keepBottom: true,
  );
  for (var k = 0; k < 5; k++) {
    final x = -_half + 0.05 + (_c2 - 0.1) * _v2Hash(k, 77);
    final z = -_half + 0.05 + (_c2 - 0.1) * _v2Hash(k, 79);
    PieceMeshes._gem(
      b,
      Vector3(x, _pathTop - 0.012, z),
      0.012,
      _path * (0.8 + 0.3 * _v2Hash(k, 81)),
    );
  }
}

void _v2GravelPath(MeshBuilder b) {
  _v2PathBase(b, _gravel * 0.7, SurfaceMark.stone);
  for (var k = 0; k < 14; k++) {
    final x = -_half + 0.03 + (_c2 - 0.06) * _v2Hash(k, 83);
    final z = -_half + 0.03 + (_c2 - 0.06) * _v2Hash(k, 85);
    PieceMeshes._gem(
      b,
      Vector3(x, _pathTop - 0.014, z),
      0.01 + 0.008 * _v2Hash(k, 87),
      _gravel * (0.85 + 0.3 * _v2Hash(k, 89)),
    );
  }
}

void _v2Cobbles(MeshBuilder b) {
  _v2PathBase(b, PieceMeshes._stone * 0.5, SurfaceMark.stone);
  const n = 3, w = _c2 / n;
  for (var i = 0; i < n; i++) {
    for (var j = 0; j < n; j++) {
      final off = j.isOdd ? w * 0.25 : 0.0;
      final xa = math.max(-_half, -_half + i * w + off) + 0.008;
      final xb = math.min(_half, -_half + (i + 1) * w + off) - 0.008;
      PieceMeshes._rough(
        b,
        Vector3(xa, 0, -_half + j * w + 0.008),
        Vector3(xb, _pathTop, -_half + (j + 1) * w - 0.008),
        PieceMeshes._stone * (0.85 + 0.2 * _v2Hash(i * n + j, 91)),
        SurfaceMark.stone,
        630 + i * n + j,
        jitter: 0.25,
        keepBottom: true,
      );
    }
  }
}

void _v2Flagstones(MeshBuilder b) {
  _v2PathBase(b, _ashlar * 0.55, SurfaceMark.stone);
  const cuts = [
    [-0.2, -0.2, 0.03, 0.05],
    [0.03, -0.2, 0.2, 0.05],
    [-0.2, 0.05, -0.04, 0.2],
    [-0.04, 0.05, 0.2, 0.2],
  ];
  for (var k = 0; k < cuts.length; k++) {
    final q = cuts[k];
    PieceMeshes._rough(
      b,
      Vector3(q[0] + 0.006, 0, q[1] + 0.006),
      Vector3(q[2] - 0.006, _pathTop, q[3] - 0.006),
      _ashlar * (0.88 + 0.12 * _v2Hash(k, 93)),
      SurfaceMark.stone,
      650 + k,
      jitter: 0.1,
      keepBottom: true,
    );
  }
}

void _v2BrickPath(MeshBuilder b) {
  _v2PathBase(b, _mortar * 0.75, SurfaceMark.stone);
  const n = 5, w = _c2 / n;
  for (var k = 0; k < n; k++) {
    final off = k.isOdd ? 0.05 : 0.0;
    var x = -_half - off;
    var i = 0;
    while (x < _half - 0.005) {
      final xa = math.max(-_half, x) + 0.004,
          xb = math.min(_half, x + 0.1) - 0.004;
      if (xb - xa > 0.01) {
        PieceMeshes._rough(
          b,
          Vector3(xa, 0, -_half + k * w + 0.004),
          Vector3(xb, _pathTop, -_half + (k + 1) * w - 0.004),
          _brick * (0.86 + 0.18 * _v2Hash(k * 7 + i, 95)),
          SurfaceMark.stone,
          660 + k * 7 + i,
          jitter: 0.05,
          keepBottom: true,
        );
      }
      x += 0.1;
      i++;
    }
  }
}

void _v2Concrete(MeshBuilder b) {
  PieceMeshes.box(
    b,
    Vector3(-_half, -_pathSkirt, -_half),
    Vector3(_half, _pathTop, _half),
    _concrete,
    SurfaceMark.plain,
  );
  // Juntas de dilatación: una cruz apenas más oscura.
  PieceMeshes.box(
    b,
    Vector3(-_half, _pathTop, -0.003),
    Vector3(_half, _pathTop + 0.001, 0.003),
    _concrete * 0.8,
    SurfaceMark.plain,
  );
  PieceMeshes.box(
    b,
    Vector3(-0.003, _pathTop, -_half),
    Vector3(0.003, _pathTop + 0.001, _half),
    _concrete * 0.8,
    SurfaceMark.plain,
  );
}

// ── Muebles ──────────────────────────────────────────────────────────

/// Horno de ladrillos: base de piedra, cúpula de arcilla, boca y chimenea.
void _v2Kiln(MeshBuilder b) {
  PieceMeshes.box(
    b,
    Vector3(-0.12, -0.05, -0.12),
    Vector3(0.12, 0.07, 0.12),
    PieceMeshes._stone * 0.85,
    SurfaceMark.stone,
  );
  const rings = 4;
  for (var k = 0; k < rings; k++) {
    final y0 = 0.07 + k * 0.045, y1 = y0 + 0.045;
    final r0 = 0.11 * math.cos(k / rings * math.pi / 2.4),
        r1 = 0.11 * math.cos((k + 1) / rings * math.pi / 2.4);
    PieceMeshes._cylinder(
      b,
      r0,
      r1,
      y0,
      y1,
      8,
      _brick * (0.95 + 0.06 * (k % 2)),
      SurfaceMark.stone,
    );
  }
  // Boca encendida al frente (+z) y chimenea.
  PieceMeshes.box(
    b,
    Vector3(-0.045, 0.075, 0.07),
    Vector3(0.045, 0.15, 0.115),
    PieceMeshes._glow,
    SurfaceMark.plain,
  );
  PieceMeshes.box(
    b,
    Vector3(-0.06, 0.15, 0.07),
    Vector3(0.06, 0.17, 0.12),
    _brick * 0.8,
    SurfaceMark.stone,
  );
  PieceMeshes._cylinder(
    b,
    0.025,
    0.022,
    0.2,
    0.3,
    6,
    _brick * 0.85,
    SurfaceMark.stone,
  );
}

void _v2MasonBench(MeshBuilder b) {
  for (final (x, z) in [(-1.0, -1.0), (1.0, -1.0), (-1.0, 1.0), (1.0, 1.0)]) {
    PieceMeshes._post(b, x * 0.1, z * 0.07, 0.13, w: 0.014);
  }
  PieceMeshes._rough(
    b,
    Vector3(-0.13, 0.12, -0.09),
    Vector3(0.13, 0.15, 0.09),
    PieceMeshes._wood,
    SurfaceMark.bark,
    680,
    jitter: 0.06,
  );
  // Un sillar a medio tallar y un cincel.
  PieceMeshes._rough(
    b,
    Vector3(-0.08, 0.15, -0.05),
    Vector3(0.03, 0.21, 0.05),
    _ashlar,
    SurfaceMark.stone,
    681,
    jitter: 0.12,
  );
  PieceMeshes.box(
    b,
    Vector3(0.05, 0.15, 0.0),
    Vector3(0.1, 0.158, 0.01),
    PieceMeshes._iron,
    SurfaceMark.plain,
  );
}

void _v2Bench(MeshBuilder b) {
  for (final x in [-0.08, 0.08]) {
    PieceMeshes.box(
      b,
      Vector3(x - 0.01, 0, -0.035),
      Vector3(x + 0.01, 0.06, 0.035),
      PieceMeshes._woodDark,
      SurfaceMark.bark,
    );
  }
  PieceMeshes._rough(
    b,
    Vector3(-0.11, 0.06, -0.04),
    Vector3(0.11, 0.08, 0.04),
    PieceMeshes._woodLight,
    SurfaceMark.bark,
    690,
    jitter: 0.08,
  );
}

void _v2Table(MeshBuilder b) {
  for (final (x, z) in [(-1.0, -1.0), (1.0, -1.0), (-1.0, 1.0), (1.0, 1.0)]) {
    PieceMeshes._post(b, x * 0.075, z * 0.075, 0.1, w: 0.012);
  }
  PieceMeshes._rough(
    b,
    Vector3(-0.1, 0.1, -0.1),
    Vector3(0.1, 0.122, 0.1),
    PieceMeshes._wood,
    SurfaceMark.bark,
    700,
    jitter: 0.05,
  );
}

// ── LOD lejano (§13) ─────────────────────────────────────────────────

/// La malla simple de lejos de [full]: su caja (o su cuña, en techos y
/// escaleras) facetada, con el color medio. ≤ 12 triángulos.
MeshArrays _lodOf(MeshArrays full, WalkShape walk) {
  final lo = Vector3.all(1e9), hi = Vector3.all(-1e9);
  final col = Vector3.zero();
  var mark = 0.0;
  final n = full.vertexCount;
  for (var i = 0; i < n; i++) {
    final p = full.position(i);
    // El zócalo bajo tierra no se ve de lejos.
    if (p.y < -0.02) p.y = -0.02;
    Vector3.min(lo, p, lo);
    Vector3.max(hi, p, hi);
    col.add(
      Vector3(
        full.colors[i * 4],
        full.colors[i * 4 + 1],
        full.colors[i * 4 + 2],
      ),
    );
    mark += full.colors[i * 4 + 3];
  }
  final b = MeshBuilder();
  if (n == 0) return b.build();
  col.scale(1 / n);
  mark /= n;
  // La marca más cercana de las conocidas (piedra, corteza o liso).
  final m = [
    SurfaceMark.plain,
    SurfaceMark.stone,
    SurfaceMark.bark,
  ].reduce((a, c) => (c - mark).abs() < (a - mark).abs() ? c : a);
  if (walk == WalkShape.roof || walk == WalkShape.stair) {
    // Cuña: baja en −z, alta en +z.
    final low = walk == WalkShape.roof ? _h2 - 0.02 : lo.y;
    final pts = [
      Vector3(lo.x, low, lo.z),
      Vector3(hi.x, low, lo.z),
      Vector3(hi.x, hi.y, hi.z),
      Vector3(lo.x, hi.y, hi.z),
      Vector3(lo.x, low, hi.z),
      Vector3(hi.x, low, hi.z),
    ];
    final c = (lo + hi) * 0.5;
    c.y = (low + hi.y) / 2;
    PieceMeshes._quadOut(b, [pts[0], pts[1], pts[2], pts[3]], c, col * 1.04, m);
    PieceMeshes._quadOut(b, [pts[0], pts[1], pts[5], pts[4]], c, col * 0.8, m);
    PieceMeshes._quadOut(b, [pts[4], pts[5], pts[2], pts[3]], c, col, m);
    PieceMeshes._triOut(b, pts[0], pts[3], pts[4], c, col * 0.9, m);
    PieceMeshes._triOut(b, pts[1], pts[2], pts[5], c, col * 0.9, m);
  } else {
    PieceMeshes.box(b, lo, hi, col, m);
  }
  return b.build();
}


// ── Etapa 2b: esquinas de techo, vigas diagonales y troncos ──────────

/// Esquina de techo de [rise] (`construccion_v3.md` §2.1): dos faldones
/// que se cruzan en la diagonal de la celda. Exterior ([outer], limatesa):
/// alero en −z y en −x, sube hacia la esquina +x +z, y cada faldón ocupa
/// su triángulo. Interior (limahoya): baja solo en la esquina −x −z. Los
/// dos con la pendiente de `_v3Slope`, así empalman con los faldones
/// vecinos.
void _v3RoofCorner(MeshBuilder b, double rise,
    {required bool outer, required bool tiles}) {
  final y = _v3Slope(rise);
  const c0 = -_half - _v3Over;
  final lo = outer ? c0 : -_half;
  const rows = 5, n = 4, gap = 0.004;
  for (final alongZ in [true, false]) {
    // El forro de su triángulo.
    Vector3 u(double s, double w) => alongZ
        ? Vector3(w, y(s) - 0.01, s)
        : Vector3(s, y(s) - 0.01, w);
    PieceMeshes._slab(
        b,
        outer
            ? [u(lo, lo), u(lo, _half), u(_half, _half), u(_half, _half - gap)]
            : [u(lo, lo), u(lo, lo + gap), u(_half, _half), u(_half, lo)],
        0.006,
        tiles ? _tile * 0.6 : PieceMeshes._woodDark);
    for (var l = 0; l < rows; l++) {
      final sa = lo + (_half - lo) * l / rows - (l == 0 ? 0 : 0.012);
      final sb = lo + (_half - lo) * (l + 1) / rows;
      // Lo que cubre de través en cada borde de la hilera: el exterior,
      // de la diagonal al fondo; el interior, del borde a la diagonal.
      double w0(double s) => outer ? math.min(s, _half - gap) : lo;
      double w1(double s) => outer ? _half : math.max(s, lo + gap);
      for (var k = 0; k < n; k++) {
        double at(double s, double t) => w0(s) + (w1(s) - w0(s)) * t;
        final ta = k / n, tb = (k + 1) / n - 0.01;
        final lift = tiles ? 0.014 * (rows - l) / rows + 0.008 : 0.0;
        Vector3 v(double s, double w, double up) =>
            alongZ ? Vector3(w, y(s) + up, s) : Vector3(s, y(s) + up, w);
        final q = [
          v(sa, at(sa, ta), lift),
          v(sa, at(sa, tb), lift),
          v(sb, at(sb, tb), 0),
          v(sb, at(sb, ta), 0),
        ];
        final col = tiles
            ? _tile * (0.88 + 0.16 * _v2Hash(l * n + k + (alongZ ? 0 : 50), 65))
            : PieceMeshes._plankTint(130 + l * n + k + (alongZ ? 0 : 40));
        PieceMeshes._slab(b, q, tiles ? 0.018 : 0.022, col);
      }
    }
  }
  // La lima: una tira a lo largo de la diagonal.
  const w = 0.02;
  final a = Vector3(lo, y(lo) + 0.03, lo), z = Vector3(_half, y(_half) + 0.03, _half);
  final side = Vector3(w, 0, -w);
  PieceMeshes._slab(
    b,
    [a - side, a + side, z + side, z - side],
    0.03,
    tiles ? _tile * 0.78 : PieceMeshes._woodDark,
  );
}

/// Viga diagonal: va en el borde un nivel arriba de la pared y sube como
/// el faldón de [rise] a lo largo de su x (de −x, el alero, a +x), justo
/// bajo sus tablas.
void _v3Rafter(MeshBuilder b, double rise) {
  const t = 0.022, x0 = -_half - _v3Over, x1 = _half;
  final slope = _v3Slope(rise);
  // El faldón está un nivel abajo (sobre la pared): aquí, −_h2.
  double y(double x) => slope(x) - _h2 - 0.022;
  PieceMeshes._slab(
    b,
    [
      Vector3(x0, y(x0), -t),
      Vector3(x1, y(x1), -t),
      Vector3(x1, y(x1), t),
      Vector3(x0, y(x0), t),
    ],
    0.048,
    PieceMeshes._woodDark * 1.05,
  );
}

/// El color de un tronco (madera con corteza, un poco distinto cada uno).
Vector3 _v3LogColor(int k) =>
    (PieceMeshes._wood * 0.7 + PieceMeshes._woodDark * 0.3) *
    (0.88 + 0.16 * _v2Hash(k, 91));

/// Un tronco redondo (prisma de 8 caras) a lo largo de x, de [x0] a [x1],
/// con su eje en (y, z) y radio [r]; las puntas, cortes claros. Con
/// [alongZ] va a lo largo de z (la cabeza cruzada de una esquina).
void _v3RoundLog(MeshBuilder b, double x0, double x1, double y, double z,
    double r, Vector3 col, {bool alongZ = false, int sides = 8}) {
  Vector3 at(double s, double a) {
    final dy = math.cos(a) * r, dz = math.sin(a) * r;
    return alongZ ? Vector3(z + dz, y + dy, s) : Vector3(s, y + dy, z + dz);
  }

  for (var k = 0; k < sides; k++) {
    final a0 = (k + 0.5) * 2 * math.pi / sides,
        a1 = (k + 1.5) * 2 * math.pi / sides;
    final mid = (x0 + x1) / 2;
    final center = alongZ ? Vector3(z, y, mid) : Vector3(mid, y, z);
    // Abajo más oscuro: la sombra de la panza del tronco.
    final shade = 0.8 + 0.2 * (0.5 + 0.5 * math.cos((a0 + a1) / 2));
    PieceMeshes._quadOut(b, [at(x0, a0), at(x1, a0), at(x1, a1), at(x0, a1)],
        center, col * shade, SurfaceMark.bark);
  }
  final cut = PieceMeshes._woodLight * 1.05;
  for (final (e, inward) in [(x0, 1.0), (x1, -1.0)]) {
    final c = alongZ ? Vector3(z, y, e) : Vector3(e, y, z);
    final inside = alongZ
        ? Vector3(z, y, e + inward * r)
        : Vector3(e + inward * r, y, z);
    for (var k = 0; k < sides; k++) {
      final a0 = (k + 0.5) * 2 * math.pi / sides,
          a1 = (k + 1.5) * 2 * math.pi / sides;
      PieceMeshes._triOut(b, c, at(e, a0), at(e, a1), inside,
          k.isEven ? cut : cut * 0.92, SurfaceMark.plain);
    }
  }
}

/// Pared de troncos apilados de [y0] a [y1]: troncos redondos de grosor
/// algo distinto, con las puntas asomando y, entre hilada e hilada, la
/// cabeza cruzada de la pared de al lado en cada esquina (así se trenzan
/// dos paredes de troncos que se juntan), y barro claro entre ellos. La
/// primera hilada baja hasta el cimiento (en vez del zócalo liso de las
/// otras paredes, que se leía como una caja marrón, corrida 12).
void _v3LogWall(MeshBuilder b, double top0, double y1) {
  // Desde el pie: sin faldón (§2.4 de v3).
  final y0 = top0;
  PieceMeshes.box(
    b,
    Vector3(-_half, y0, -0.016),
    Vector3(_half, y1, 0.016),
    Vector3(0.72, 0.66, 0.56),
    SurfaceMark.stone,
  );
  final rows = math.max(1, ((y1 - y0) / 0.07).round());
  final dy = (y1 - y0) / rows;
  for (var k = 0; k < rows; k++) {
    final r = dy * 0.5 + 0.004 + 0.006 * _v2Hash(k, 93);
    final y = y0 + (k + 0.5) * dy;
    // Las puntas asoman distinto de cada lado.
    final l = 0.04 + 0.02 * _v2Hash(k, 94), rr = 0.04 + 0.02 * _v2Hash(k, 95);
    _v3RoundLog(b, -_half - l, _half + rr, y, 0, r, _v3LogColor(k));
    // Las cabezas cruzadas, entre esta hilada y la de arriba.
    if (k < rows - 1) {
      final yc = y + dy / 2;
      for (final x in [-_half, _half]) {
        // Seis caras: son cortas y se ven de punta (menos triángulos
        // para recortar huecos, §5).
        _v3RoundLog(b, -0.085, 0.085, yc, x, dy * 0.5,
            _v3LogColor(k + 20 + (x > 0 ? 7 : 0)),
            alongZ: true, sides: 6);
      }
    }
  }
}

/// El triángulo de un hastial de troncos (sube 0,22 de −x a +x, como
/// `_v2Gable`): troncos cada vez más cortos.
void _v3LogGable(MeshBuilder b) {
  const rise = 0.22, rows = 4, r = 0.03;
  const dy = rise / rows;
  for (var k = 0; k < rows; k++) {
    final ya = _h2 + k * dy, yb = ya + dy;
    // Donde el borde del triángulo corta la hilera (por arriba).
    final x = -_half + (k + 0.6) * dy / rise * _c2;
    _v3RoundLog(b, x, _half + 0.04, (ya + yb) / 2, 0, r, _v3LogColor(10 + k));
  }
}

// ── La balsa (`balsa_y_viento.md` §4) ────────────────────────────────

final Vector3 _raftRope = Vector3(0.74, 0.62, 0.4);

/// Una celda de balsa: dos flotadores gruesos a lo largo de z y, encima,
/// cuatro troncos a lo largo de x atados con dos vueltas de cuerda.
void _raftLogs(MeshBuilder b) {
  for (final (k, x) in const [-0.1, 0.1].indexed) {
    _v3RoundLog(b, -_half, _half, -0.095, x, 0.045, _v3LogColor(k + 2) * 0.85,
        alongZ: true);
  }
  for (var k = 0; k < 4; k++) {
    final r = 0.046 + 0.004 * _v2Hash(k, 17);
    _v3RoundLog(b, -_half - 0.006 * _v2Hash(k, 5),
        _half + 0.006 * _v2Hash(k, 9), 0.03 - r, -0.15 + 0.1 * k, r,
        _v3LogColor(k + 11));
  }
  for (final x in const [-0.1, 0.1]) {
    for (final d in const [-0.012, 0.012]) {
      PieceMeshes.box(b, Vector3(x + d - 0.008, 0.022, -_half),
          Vector3(x + d + 0.008, 0.036, _half), _raftRope, SurfaceMark.plain);
    }
  }
}

/// El mástil: base de cruz, palo y pomo. La verga y la vela se mueven y
/// van aparte (`RaftView`).
void _raftMast(MeshBuilder b) {
  PieceMeshes.box(b, Vector3(-0.13, 0, -0.022), Vector3(0.13, 0.04, 0.022),
      PieceMeshes._woodDark, SurfaceMark.plain);
  PieceMeshes.box(b, Vector3(-0.022, 0, -0.13), Vector3(0.022, 0.038, 0.13),
      PieceMeshes._woodDark, SurfaceMark.plain);
  PieceMeshes._cylinder(
      b, 0.032, 0.022, 0, 1.38, 8, _v3LogColor(4), SurfaceMark.bark);
  PieceMeshes._cylinder(
      b, 0.034, 0.0, 1.38, 1.42, 8, _raftRope, SurfaceMark.plain);
  for (final y in const [0.1, 0.13, 1.27, 1.3]) {
    PieceMeshes._cylinder(
        b, 0.036, 0.036, y, y + 0.02, 8, _raftRope, SurfaceMark.plain);
  }
}

/// La horquilla de la espadilla: poste con dos dientes. El remo va aparte.
void _raftFork(MeshBuilder b) {
  PieceMeshes._cylinder(
      b, 0.032, 0.026, 0, 0.115, 8, _v3LogColor(6), SurfaceMark.bark);
  for (final x in const [-0.028, 0.028]) {
    PieceMeshes.box(b, Vector3(x - 0.01, 0.105, -0.014),
        Vector3(x + 0.01, 0.19, 0.014), PieceMeshes._woodDark,
        SurfaceMark.plain);
  }
  PieceMeshes._cylinder(
      b, 0.036, 0.036, 0.08, 0.105, 8, _raftRope, SurfaceMark.plain);
}
