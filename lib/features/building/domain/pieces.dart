/// Cómo encaja una pieza en la grilla de la base (`construccion.md` §4).
enum Snap {
  /// El centro de una celda.
  cell,

  /// El lado de una celda, a 0° o 90°.
  edge,

  /// Una esquina de la grilla (piezas de 2×2 celdas), de a 90°.
  vertex,

  /// Cualquier punto (a 0,1 u), girando de a 15°.
  free,
}

/// En qué capa de una celda va (un suelo y un techo pueden compartir celda).
enum CellLayer { floor, roof }

/// Qué hace una pieza además de estar (para los avisos y la E).
enum PieceUse {
  none,
  chest,
  pot,
  stable,
  workbench,
  lantern,
  nest,
  altar,

  /// Corral de la granja (`granja.md` §6).
  pen,
}

/// Una pieza que se construye. Datos puros: la malla sale de
/// `piece_meshes.dart` y el costo, del inventario de la fase 3.
class PieceDef {
  const PieceDef(
    this.id,
    this.name,
    this.snap,
    this.cost, {
    this.layer = CellLayer.floor,
    this.stone = false,
    this.radius = 0,
    this.height = 0.42,
    this.use = PieceUse.none,
    this.solid = true,
  });

  final String id;
  final String name;
  final Snap snap;
  final Map<String, int> cost;

  /// Solo para [Snap.cell].
  final CellLayer layer;

  /// De piedra: pide una mesa de trabajo en la base.
  final bool stone;

  /// Radio que ocupa (piezas libres y de esquina).
  final double radius;

  /// Alto (para apuntar y chocar).
  final double height;
  final PieceUse use;

  /// Choca con el viajero.
  final bool solid;

  /// Ángulo de cada giro con R. Las de borde se dan vuelta (180°, §15).
  double get yawStep => switch (snap) {
    Snap.free => _deg15,
    Snap.edge => _deg180,
    _ => _deg90,
  };

  static const _deg15 = 0.2617993877991494,
      _deg90 = 1.5707963267948966,
      _deg180 = 3.141592653589793;
}

/// Las piezas de la fase 9, en el orden de la barra (`construccion.md` §4).
/// Los ids son estables: los usa el guardado y la sala.
abstract final class Pieces {
  static const suelo = 'suelo';
  static const sueloPiedra = 'suelo_piedra';
  static const pared = 'pared';
  static const paredPiedra = 'pared_piedra';
  static const ventana = 'ventana';
  static const puerta = 'puerta';
  static const techo = 'techo';
  static const cerca = 'cerca';
  static const establo = 'establo';
  static const nido = 'nido';
  static const mesa = 'mesa_trabajo';
  static const cofre = 'cofre';
  static const maceta = 'maceta';
  static const farol = 'farol';
  static const altar = 'altar_carreras';
  static const hastial = 'hastial';
  static const corral = 'corral';

  static const List<PieceDef> all = [
    PieceDef(
      suelo,
      'Suelo de madera',
      Snap.cell,
      {'madera': 2},
      height: 0.04,
      solid: false,
    ),
    PieceDef(pared, 'Pared de madera', Snap.edge, {'madera': 2, 'palo': 1}),
    PieceDef(ventana, 'Ventana', Snap.edge, {'madera': 2, 'palo': 2}),
    PieceDef(puerta, 'Puerta', Snap.edge, {'madera': 3, 'cuerda': 1}),
    PieceDef(
      techo,
      'Techo de paja',
      Snap.cell,
      {'fibra': 3, 'palo': 2},
      layer: CellLayer.roof,
      height: 0.3,
      solid: false,
    ),
    PieceDef(cerca, 'Cerca', Snap.edge, {'palo': 3, 'fibra': 1}, height: 0.2),
    PieceDef(
      mesa,
      'Mesa de trabajo',
      Snap.free,
      {'madera': 6, 'piedra': 2, 'cuerda': 2},
      radius: 0.14,
      height: 0.16,
      use: PieceUse.workbench,
    ),
    PieceDef(
      cofre,
      'Cofre',
      Snap.free,
      {'madera': 5, 'cuerda': 1},
      radius: 0.1,
      height: 0.12,
      use: PieceUse.chest,
    ),
    PieceDef(
      maceta,
      'Maceta',
      Snap.free,
      {'piedra': 2, 'fibra': 1},
      radius: 0.06,
      height: 0.08,
      use: PieceUse.pot,
      solid: false,
    ),
    PieceDef(
      farol,
      'Farol',
      Snap.free,
      {'palo': 2, 'resina': 1, 'fibra': 1},
      radius: 0.05,
      height: 0.32,
      use: PieceUse.lantern,
      solid: false,
    ),
    PieceDef(
      establo,
      'Establo',
      Snap.vertex,
      {'madera': 12, 'fibra': 8, 'cuerda': 3},
      radius: 0.9,
      height: 0.85,
      use: PieceUse.stable,
    ),
    PieceDef(
      nido,
      'Nido incubador',
      Snap.free,
      {'hoja': 6, 'fibra': 4, 'palo': 2},
      radius: 0.1,
      height: 0.08,
      use: PieceUse.nest,
      solid: false,
    ),
    PieceDef(
      altar,
      'Altar de carreras',
      Snap.free,
      {'piedra': 6, 'madera': 2},
      radius: 0.15,
      height: 0.36,
      use: PieceUse.altar,
    ),
    PieceDef(
      sueloPiedra,
      'Suelo de piedra',
      Snap.cell,
      {'piedra': 3},
      stone: true,
      height: 0.04,
      solid: false,
    ),
    PieceDef(paredPiedra, 'Pared de piedra', Snap.edge, {
      'piedra': 4,
    }, stone: true),
    // Al final: los índices de las demás (su malla) no cambian.
    PieceDef(hastial, 'Hastial de madera', Snap.edge, {
      'madera': 2,
      'palo': 2,
    }, height: 0.64),
    // Granja (`granja.md` §6, `construccion.md` §16): 4×4 celdas como el
    // establo, con tranquera al frente.
    PieceDef(
      corral,
      'Corral',
      Snap.vertex,
      {'madera': 4, 'palo': 12, 'fibra': 4},
      radius: 0.9,
      height: 0.22,
      use: PieceUse.pen,
    ),
  ];

  static final Map<String, PieceDef> _byId = {for (final p in all) p.id: p};

  static PieceDef? of(String id) => _byId[id];

  /// Índice estable del tipo (su malla en la capa instanciada).
  static int indexOf(String id) => all.indexWhere((p) => p.id == id);
}
