import 'dart:math' as math;

import '../../building/domain/base_grid.dart';
import '../../building/domain/blueprints.dart';
import '../../building/domain/build_grid.dart';
import '../../building/domain/pieces.dart';
import 'temple_maze.dart';

/// Las salas del templo, de la entrada al fondo (`mazmorras.md` §2).
enum TempleRoom {
  atrio(8),
  galerias(14),
  foso(14),
  guardia(16),
  fuego(10),
  tesoro(6);

  const TempleRoom(this.depth);

  /// Fondo en celdas.
  final int depth;

  /// La fila de celdas donde empieza.
  int get start {
    var z = 0;
    for (final r in values) {
      if (r == this) return z;
      z += r.depth;
    }
    return z;
  }

  int get end => start + depth;
}

/// Un punto del templo: (x, z) desde la esquina del frente y alto sobre el
/// piso (u).
typedef TempleSpot = ({double x, double z, double h});

/// El plano del templo antiguo: piezas de construcción por sala. Puro: lo
/// mismo en todas las máquinas.
abstract final class TemplePlan {
  static const c = BaseRules.cell, l = BuildGrid.level;

  /// Ancho y fondo en celdas; alto de las salas, del podio y de la torre en
  /// niveles.
  static const width = 14, height = 4, podium = 3, tower = 28;
  static final depth = TempleRoom.values.last.end;

  static double get halfWidth => width * c / 2;
  static double get halfDepth => depth * c / 2;

  /// Las dos columnas de celdas del paso entre salas y su alto (niveles).
  static const gapFrom = 6, gapTo = 8, gapLevels = 2;

  /// La abertura del techo de la guardia: columnas y filas (desde la sala).
  static const skyFrom = 4, skyTo = 10;

  /// Las losas que cierran un paso: la fila de cada una.
  static final slabs = {
    TempleRoom.guardia: TempleRoom.guardia.end,
    TempleRoom.fuego: TempleRoom.fuego.end,
    TempleRoom.tesoro: TempleRoom.tesoro.end,
  };

  /// Los pilares del foso, (columna, fila desde la sala): saltos rectos de
  /// una celda de hueco; entre salto y salto se camina de costado.
  static const pillars = [
    (6, 2), (6, 3), (6, 5), (7, 5), (8, 5), (8, 7), (7, 7), (6, 7),
    (5, 7), (5, 9), (6, 9), (7, 9), (7, 11), (6, 11),
  ];

  /// El laberinto de la mazmorra [seed], y su cofre escondido.
  static TempleSpot nook(int seed) {
    final (a, b) = TempleMaze(seed).nook;
    return _at(2 * a + 1, TempleRoom.galerias.start + 2 * b + 1);
  }

  /// Las antorchas de pie, siempre encendidas: marcan el camino por las
  /// galerías y alumbran el foso y la guardia.
  static List<TempleSpot> torches(int seed) {
    const wall = 0.8;
    final g = TempleRoom.galerias.start;
    final f = TempleRoom.foso, w = TempleRoom.guardia.start;
    return [
      for (final (a, b, da, db) in TempleMaze(seed).torches)
        _at(2 * a + 1 + da * wall, g + 2 * b + 1 + db * wall),
      for (final x in const [4.4, 9.6]) ...[
        _at(x, f.start + 0.4),
        _at(x, f.end - 0.4),
      ],
      for (final x in const [0.4, 13.6])
        for (final j in const [3.5, 12.5]) _at(x, w + j),
    ];
  }

  /// Alto de la llama de una antorcha de pie (u).
  static const torchFlame = l + 0.04;

  /// Cuánto tapa la luz de afuera cada sala (0–1): adentro mandan las
  /// llamas. El atrio se oscurece hacia el fondo; la guardia tiene cielo.
  static double dark(double x, double z, double h) {
    final r = roomAt(x, z);
    if (r == null || h > height * l || h < -podium * l - 0.5) return 0;
    return switch (r) {
      TempleRoom.atrio => 0.55 * (z / (r.end * c)).clamp(0.0, 1.0),
      TempleRoom.guardia => 0.62,
      TempleRoom.tesoro => 0.85,
      _ => 1,
    };
  }

  /// Los braseros del atrio (encendidos) y los de la sala del fuego.
  static List<TempleSpot> get lit => [
    for (final x in const [2.5, 11.5]) _at(x, 4.5),
  ];
  static List<TempleSpot> get braziers {
    final z = TempleRoom.fuego.start.toDouble();
    return [
      _at(2.5, z + 2.5),
      _at(11.5, z + 2.5),
      _at(2.5, z + 7.5),
      _at(11.5, z + 7.5),
    ];
  }

  /// Alto de la llama sobre el piso (u).
  static const flame = 0.5;

  /// Dónde esperan las de la guardia, el cofre y el medio de cada sala.
  static List<TempleSpot> get guards {
    final z = TempleRoom.guardia.start.toDouble();
    return [_at(4, z + 9), _at(10, z + 9), _at(7, z + 12)];
  }

  static TempleSpot get chest => _at(7, TempleRoom.tesoro.start + 3.5);
  static TempleSpot middle(TempleRoom r) =>
      _at(width / 2, r.start + r.depth / 2);

  static TempleSpot _at(double i, double j) => (x: i * c, z: j * c, h: 0.04);

  /// En qué sala está (x, z), o null afuera.
  static TempleRoom? roomAt(double x, double z) {
    if (x < 0 || x > width * c || z < 0) return null;
    for (final r in TempleRoom.values) {
      if (z < r.end * c) return r;
    }
    return null;
  }

  /// Las piezas de [r]. [steps]: niveles de la escalinata del frente.
  /// [skirt]: niveles de muro bajo el piso, hasta pasar el suelo.
  /// [seed]: la mazmorra (su laberinto y dónde está gastada la piedra).
  static List<PlanPiece> room(
    TempleRoom r, {
    int steps = 3,
    int skirt = 6,
    int seed = 0,
  }) {
    final p = _Grid(seed);
    final z0 = r.start, z1 = r.end;
    final pit = r == TempleRoom.foso;
    // Piso: en el foso, el fondo del podio y una banda en cada punta.
    for (var i = 0; i < width; i++) {
      for (var j = z0; j < z1; j++) {
        final ledge = j < z0 + 1 || j >= z1 - 1;
        p.cell(p.worn(i, j) ? Pieces.sueloPiedra : Pieces.sueloSillar, i, j,
            level: pit && !ledge ? -podium : 0);
      }
    }
    if (pit) {
      for (final (i, j) in pillars) {
        for (var k = -podium; k < 0; k++) {
          p.cell(Pieces.bloqueSillar, i, z0 + j, level: k);
        }
      }
      // El borde de cada banda y la escalera para volver a la entrada.
      for (var i = 0; i < width; i++) {
        for (var k = -podium; k < 0; k++) {
          p.edgeX(Pieces.paredSillar, i, z0 + 1, level: k);
          p.edgeX(Pieces.paredSillar, i, z1 - 1, level: k);
        }
      }
      for (var k = -podium; k < 0; k++) {
        p.edgeX(Pieces.escaleraMano, 2, z0 + 1, level: k);
      }
    }
    // Muros de los lados, con ventanas altas, y el zócalo hasta el suelo.
    final top = r == TempleRoom.tesoro ? tower : height;
    for (var j = z0; j < z1; j++) {
      for (var k = -podium - skirt; k < top; k++) {
        // Sin ventanas en las salas: solo la torre tiene.
        final slit = k > height && k % 4 == 2 && j.isOdd;
        final t = slit ? Pieces.marcoVentanaSillar : p.wall(k);
        p.edgeZ(t, 0, j, level: k);
        p.edgeZ(t, width, j, level: k);
      }
    }
    // El frente y el muro del fondo de cada sala, con su paso.
    if (r == TempleRoom.atrio) _front(p, steps, skirt);
    for (var i = 0; i < width; i++) {
      final gap = i >= gapFrom && i < gapTo;
      final last = r == TempleRoom.tesoro;
      for (var k = last ? -podium - skirt : 0; k < (last ? tower : height); k++) {
        if (gap && k >= 0 && k < gapLevels) continue;
        p.edgeX(p.wall(k), i, z1, level: k);
      }
      // El frente de la torre asoma sobre el techo de la sala de antes.
      if (last) {
        for (var k = height; k < tower; k++) {
          final window = k == tower - 3 && i >= 5 && i < 9;
          p.edgeX(window ? Pieces.arco : Pieces.paredSillar, i, z0, level: k);
        }
      }
    }
    // Techo plano; la guardia, con su abertura.
    for (var i = 0; i < width; i++) {
      for (var j = z0; j < z1; j++) {
        final sky =
            r == TempleRoom.guardia &&
            i >= skyFrom &&
            i < skyTo &&
            j - z0 >= skyFrom + 1 &&
            j - z0 < skyTo + 1;
        if (sky) continue;
        p.cell(Pieces.sueloSillar, i, j, level: height);
        if (r == TempleRoom.tesoro) {
          p.cell(Pieces.sueloSillar, i, j, level: tower);
        }
      }
    }
    // Columnas de piso a techo.
    for (final (i, j) in _columns(r)) {
      for (var k = 0; k < height; k++) {
        p.vertex(Pieces.columna, i, z0 + j, level: k);
      }
    }
    if (r == TempleRoom.galerias) _galleries(p, z0);
    // Las antorchas de pie de esta sala.
    for (final t in torches(seed)) {
      if (t.z < z0 * c || t.z >= z1 * c) continue;
      p.add(Pieces.poste, t.x, t.z, 0, 0);
    }
    _rubble(p, r);
    // Los braseros: cuatro muros bajos con la llama en el medio.
    for (final b in [
      if (r == TempleRoom.atrio) ...lit,
      if (r == TempleRoom.fuego) ...braziers,
    ]) {
      final i = (b.x / c).floor(), j = (b.z / c).floor();
      p
        ..edgeX(Pieces.muroBajo, i, j)
        ..edgeX(Pieces.muroBajo, i, j + 1)
        ..edgeZ(Pieces.muroBajo, i, j)
        ..edgeZ(Pieces.muroBajo, i + 1, j);
    }
    if (r == TempleRoom.tesoro) {
      p.add(Pieces.cofre, chest.x, chest.z, chest.h, math.pi);
    }
    return p.out;
  }

  /// Los pasillos: muros de tres niveles y su techo bajo.
  static const _low = 3;
  static void _galleries(_Grid p, int z0) {
    final m = TempleMaze(p.seed);
    const n = TempleMaze.size;
    for (var a = 0; a < n; a++) {
      for (var b = 0; b < n; b++) {
        for (var k = 0; k < _low; k++) {
          for (var s = 0; s < 2; s++) {
            if (a + 1 < n && !m.open(a, b, a + 1, b)) {
              final j = z0 + 2 * b + s;
              p.edgeZ(p.wall(k), 2 * a + 2, j, level: k);
            }
            if (b + 1 < n && !m.open(a, b, a, b + 1)) {
              final i = 2 * a + s;
              p.edgeX(p.wall(k), i, z0 + 2 * b + 2, level: k);
            }
          }
        }
      }
    }
    for (var i = 0; i < width; i++) {
      for (var j = z0; j < z0 + 2 * n; j++) {
        p.cell(Pieces.sueloSillar, i, j, level: _low);
      }
    }
    final at = nook(p.seed);
    p.add(Pieces.cofre, at.x, at.z, at.h, math.pi);
  }

  /// Lo que se cayó con los siglos: columnas rotas y bloques sueltos,
  /// pegados a los muros para no estorbar.
  static void _rubble(_Grid p, TempleRoom r) {
    if (r == TempleRoom.galerias || r == TempleRoom.foso) return;
    for (var j = r.start + 1; j < r.end - 1; j++) {
      for (final i in const [0, width - 1]) {
        final h = p.hash(i, j);
        // Las esquinas de los braseros y antorchas, libres.
        final busy = [...torches(p.seed), ...lit, ...braziers].any(
          (t) =>
              (t.x / c - i - 0.5).abs() < 1.3 && (t.z / c - j - 0.5).abs() < 1.3,
        );
        if (busy) continue;
        if (h < 0.16) {
          p.cell(Pieces.medioSillar, i, j, yaw: (h * 40).floor() * math.pi / 2);
        } else if (h > 0.9) {
          p.vertex(Pieces.pilarPiedra, i == 0 ? 1 : width - 1, j);
        }
      }
    }
  }

  static void _front(_Grid p, int steps, int skirt) {
    for (var i = 0; i < width; i++) {
      final door = i >= 5 && i < 9;
      // El frontón sube en escalones hacia el medio.
      final crest = height + math.max(0, 4 - ((i + 0.5) - width / 2).abs().floor());
      for (var k = -podium - skirt; k < crest; k++) {
        if (door && k >= 0 && k < height - 1) continue;
        p.edgeX(p.wall(k), i, 0, level: k);
      }
      // La escalinata: un nivel por celda, del ancho del portal y dos más.
      if (i >= 3 && i < 11) {
        for (var s = 0; s < steps; s++) {
          p.cell(Pieces.escaleraSillar, i, -1 - s, level: -1 - s);
          for (var k = -podium - skirt; k < -1 - s; k++) {
            // Lleno por los bordes y al frente, y justo debajo de cada
            // peldaño: que no se vea el suelo por las juntas.
            if (i == 3 || i == 10 || s == steps - 1 || k == -2 - s) {
              p.cell(Pieces.bloqueSillar, i, -1 - s, level: k);
            }
          }
        }
      }
    }
  }

  static List<(int, int)> _columns(TempleRoom r) => switch (r) {
    TempleRoom.atrio => const [(4, 2), (10, 2), (4, 6), (10, 6)],
    TempleRoom.guardia => const [
      (3, 4), (11, 4), (3, 8), (11, 8), (3, 12), (11, 12),
    ],
    TempleRoom.fuego => const [(5, 5), (9, 5)],
    _ => const [],
  };
}

class _Grid {
  _Grid(this.seed);
  final int seed;

  /// Azar fijo por lugar (0–1).
  double hash(int a, int b) {
    var h = (a * 374761393 + b * 668265263 + seed * 1274126177) & 0x7fffffff;
    h = ((h ^ (h >> 13)) * 1103515245) & 0x7fffffff;
    return ((h ^ (h >> 16)) & 0xffff) / 65536;
  }

  /// La piedra gastada sale en manchas, no salteada.
  bool worn(int a, int b) =>
      hash(a >> 1, b >> 1) * 0.7 + hash(a + 91, b) * 0.3 > 0.6;

  /// Los muros: una hilada de piedra tosca al pie y sillar encima. Bajo el
  /// piso, sillar: la tosca asoma y trababa el umbral.
  String wall(int k) => k == 0 ? Pieces.paredPiedra : Pieces.paredSillar;

  final List<PlanPiece> out = [];
  static const c = BaseRules.cell, l = BuildGrid.level;

  void add(String t, double x, double z, double h, double yaw) =>
      out.add((type: t, x: x, z: z, h: h, yaw: yaw));

  void cell(String t, int i, int j, {int level = 0, double yaw = 0}) =>
      add(t, (i + 0.5) * c, (j + 0.5) * c, level * l, yaw);

  void edgeX(String t, int i, int j, {int level = 0, double yaw = 0}) =>
      add(t, (i + 0.5) * c, j * c, level * l, yaw);

  void edgeZ(String t, int i, int j, {int level = 0}) =>
      add(t, i * c, (j + 0.5) * c, level * l, math.pi / 2);

  void vertex(String t, int i, int j, {int level = 0}) =>
      add(t, i * c, j * c, level * l, 0);
}
