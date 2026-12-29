import 'base_grid.dart';
import 'walk_surfaces.dart';

export 'walk_surfaces.dart' show WalkShape;

/// Cómo encaja una pieza en la grilla de la base (`construccion.md` §3).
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

/// En qué capa de una celda va (un suelo, un techo y un camino pueden
/// compartir celda). El índice va en la clave del lugar: se agrega al final.
enum CellLayer {
  floor,
  roof,

  /// Caminos y pavimento: pegados al terreno, sin nivel (§6).
  path,

  /// Escaleras: van encima de un suelo de su celda (§7.1), no con un
  /// bloque ni con otra escalera.
  stair,

  /// Bloques y medio bloques: van encima de un suelo de su celda (lo
  /// tapan, §7.4), no con otro bloque ni con una escalera.
  block,

  /// Pared diagonal (`construccion_v3.md` §2.1): de una esquina a la
  /// opuesta de su celda, girada 45° (una por celda y nivel).
  diagonal,
}

/// Pestaña del catálogo (`construccion.md` §5.2).
enum PieceCategory {
  floors('Suelos'),
  blocks('Bloques'),
  walls('Paredes'),
  openings('Puertas y ventanas'),
  roofs('Techos'),
  stairs('Escaleras'),
  fences('Vallas'),
  paths('Caminos'),
  furniture('Muebles'),

  /// Pilares, zócalos y vigas (`construccion_v3.md` §2.1).
  foundations('Cimientos y vigas'),

  /// Lo que flota (`balsa_y_viento.md` §2).
  raft('Balsa'),

  /// Fuentes, hilo y máquinas (`energia_y_maquinas.md`).
  energy('Energía');

  const PieceCategory(this.label);
  final String label;

  /// Se ve en el catálogo. Los bloques ya no (`construccion_v3.md` §1):
  /// quedan solo para leer lo guardado.
  bool get inCatalog => this != PieceCategory.blocks;
}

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

  /// Horno: ladrillo, teja, vidrio y cemento (`construccion.md` §5.1).
  kiln,

  /// Mesa de cantero: sillar y grava.
  mason,

  /// Telar: lana y tela (`estaciones.md` §1).
  loom,

  /// Yunque y forja: herramientas de hierro (`estaciones.md` §1).
  anvil,

  /// Leñera: un puesto de trabajo que da madera
  /// (`progresion_y_automatizacion.md` §4, fase B).
  woodpile,

  /// Puerta con hoja: E la abre y la cierra; cerrada no deja pasar
  /// (`construccion.md` §7.3).
  door,

  /// La espadilla de una balsa: E la toma (`balsa_y_viento.md` §4).
  oar,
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
    double radius = 0,
    double height = 0.42,
    this.use = PieceUse.none,
    this.solid = true,
    this.categoryOverride,
    this.walkOverride,
    this.watertightOverride,
  }) : modelRadius = radius,
       modelHeight = height;

  final String id;
  final String name;
  final Snap snap;
  final Map<String, int> cost;

  /// Solo para [Snap.cell].
  final CellLayer layer;

  /// De piedra: pide una mesa de trabajo en la base.
  final bool stone;

  /// Radio y alto en unidades de modelo (§3.1).
  final double modelRadius, modelHeight;

  /// Cuánto se agranda del modelo al mundo (§3.1): los muebles ×1,5, lo
  /// demás ×1,75.
  double get scale =>
      snap == Snap.free ? BaseRules.furnitureScale : BaseRules.scale;

  /// Radio que ocupa en el mundo (piezas libres y de esquina).
  double get radius => modelRadius * scale;

  /// Alto en el mundo (para apuntar y chocar).
  double get height => modelHeight * scale;
  final PieceUse use;

  /// Choca con el viajero.
  final bool solid;

  /// Lo propio de cada pieza de v2; las de v1 lo deducen (abajo).
  final PieceCategory? categoryOverride;
  final WalkShape? walkOverride;
  final bool? watertightOverride;

  /// Pestaña del catálogo (las de v1 la deducen de su encaje).
  PieceCategory get category =>
      categoryOverride ??
      switch (id) {
        Pieces.suelo || Pieces.sueloPiedra => PieceCategory.floors,
        Pieces.ventana || Pieces.puerta => PieceCategory.openings,
        Pieces.techo => PieceCategory.roofs,
        Pieces.cerca => PieceCategory.fences,
        _ => snap == Snap.edge ? PieceCategory.walls : PieceCategory.furniture,
      };

  /// Cómo se pisa (§7).
  WalkShape get walk =>
      walkOverride ??
      switch (id) {
        Pieces.techo => WalkShape.roof,
        // Todo suelo se pisa (los de sillar y ladrillo también).
        _ when category == PieceCategory.floors => WalkShape.slab,
        _ => WalkShape.none,
      };

  /// Retiene agua (§8): el agua líquida no pasa.
  bool get watertight =>
      watertightOverride ??
      switch (category) {
        PieceCategory.floors ||
        PieceCategory.blocks ||
        PieceCategory.walls => true,
        _ => false,
      };

  /// Camino o pavimento: pegado al terreno (§6).
  bool get isPath => layer == CellLayer.path;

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

  // ── v2 (`construccion.md` §5.2): al final, en este orden ──────────
  static const sueloSillar = 'suelo_sillar';
  static const sueloLadrillo = 'suelo_ladrillo';
  static const bloquePiedra = 'bloque_piedra';
  static const bloqueSillar = 'bloque_sillar';
  static const bloqueLadrillo = 'bloque_ladrillo';
  static const bloqueAdobe = 'bloque_adobe';
  static const bloqueTierra = 'bloque_tierra';
  static const medioMadera = 'medio_madera';
  static const medioSillar = 'medio_sillar';
  static const paredSillar = 'pared_sillar';
  static const paredLadrillo = 'pared_ladrillo';
  static const paredAdobe = 'pared_adobe';
  static const mediaPared = 'media_pared';
  static const mediaParedSillar = 'media_pared_sillar';
  static const hastialLadrillo = 'hastial_ladrillo';
  static const ventanaSillar = 'ventana_sillar';
  static const ventanaLadrillo = 'ventana_ladrillo';
  static const ventanaRedonda = 'ventana_redonda';
  static const puertaRedonda = 'puerta_redonda';
  static const arco = 'arco';
  static const techoTejas = 'techo_tejas';
  static const techoTablas = 'techo_tablas';
  static const loma = 'loma_pasto';
  static const escalera = 'escalera';
  static const escaleraSillar = 'escalera_sillar';
  static const escaleraMano = 'escalera_mano';
  static const vallaTablas = 'valla_tablas';
  static const baranda = 'baranda';
  static const muroBajo = 'muro_bajo';
  static const poste = 'poste';
  static const columna = 'columna';
  static const caminoTierra = 'camino_tierra';
  static const caminoGrava = 'camino_grava';
  static const adoquines = 'adoquines';
  static const losas = 'losas';
  static const caminoLadrillo = 'camino_ladrillo';
  static const concreto = 'concreto';
  static const horno = 'horno';
  static const mesaCantero = 'mesa_cantero';
  static const banco = 'banco';
  static const mesaComer = 'mesa';

  /// Estaciones nuevas (`estaciones.md` §1).
  static const telar = 'telar';
  static const yunque = 'yunque';

  /// El puesto de la leñera (`progresion_y_automatizacion.md` §4).
  static const lenera = 'lenera';

  /// Las piezas de cobre (`estaciones.md` §2.2, `construccion.md` §5.4).
  static const farolCobre = 'farol_cobre';
  static const veletaCobre = 'veleta_cobre';

  /// La energía (`energia_y_maquinas.md`).
  static const caldera = 'caldera';
  static const molino = 'molino';
  static const ruedaAgua = 'rueda_agua';
  static const posteHilo = 'poste_hilo';

  /// Aguanta más hilos y llega más lejos (§5.2).
  static const posteHierro = 'poste_hierro';
  static const taladro = 'taladro';

  /// Dobla, junta y reparte cintas (`cintas.md` §4).
  static const rodillo = 'rodillo';

  /// El corazón de una torre del hilo (`obras_grandes.md`): lo pone el
  /// mundo, no está en el martillo.
  static const corazonTorre = 'corazon_torre';

  // Construcción v3 (`construccion_v3.md` §2.1): cimientos que se hunden
  // en el terreno y la viga de madera.
  static const pilarPiedra = 'pilar_piedra';

  /// El cimiento de una celda: una plataforma de sillar bajo el piso que
  /// baja justo hasta el terreno (lo pone el asiento de un plano).
  static const cimientoPiedra = 'cimiento_piedra';
  static const zocaloPiedra = 'zocalo_piedra';
  static const vigaMadera = 'viga_madera';

  // Etapa 2b (`construccion_v3.md` §2.1, §2.2): esquinas de techo, vigas
  // diagonales, marcos de puerta y ventana como piezas, y el kit de
  // troncos, sillar y adobe.
  static const esquinaExtTablas = 'esquina_ext_tablas';
  static const esquinaExtTejas = 'esquina_ext_tejas';
  static const esquinaIntTablas = 'esquina_int_tablas';
  static const esquinaIntTejas = 'esquina_int_tejas';
  static const esquinaExt45Tablas = 'esquina_ext45_tablas';
  static const esquinaExt45Tejas = 'esquina_ext45_tejas';
  static const esquinaInt45Tablas = 'esquina_int45_tablas';
  static const esquinaInt45Tejas = 'esquina_int45_tejas';
  static const vigaDiagonal = 'viga_diagonal';
  static const vigaDiagonal45 = 'viga_diagonal45';
  static const paredTroncos = 'pared_troncos';
  static const mediaParedTroncos = 'media_pared_troncos';
  static const hastialTroncos = 'hastial_troncos';
  static const posteTroncos = 'poste_troncos';
  static const vigaTroncos = 'viga_troncos';

  /// La balsa (`balsa_y_viento.md` §2).
  static const balsaTroncos = 'balsa_troncos';
  static const mastilVela = 'mastil_vela';
  static const espadilla = 'espadilla';

  /// Pilote de tronco (etapa 5a): el pilar de una casa de madera sobre
  /// una loma; baja hasta el terreno como el de piedra ([PillarDepth]).
  static const piloteTronco = 'pilote_tronco';

  /// Techo plano de tablas con tierra y pasto encima (etapa 5b): el
  /// medio del domo de la casa del Hobbit, en vez de bloques de tierra.
  static const techoPasto = 'techo_pasto';

  /// La esquina de la loma (corrida 15): baja hacia los dos lados de
  /// afuera (−z y −x), así el domo no termina en el corte de un cañón.
  static const lomaEsquina = 'loma_esquina';
  static const hastialSillar = 'hastial_sillar';
  static const mediaParedAdobe = 'media_pared_adobe';
  static const hastialAdobe = 'hastial_adobe';
  static const marcoPuertaPiedra = 'marco_puerta_piedra';
  static const marcoPuertaLadrillo = 'marco_puerta_ladrillo';
  static const marcoPuertaAdobe = 'marco_puerta_adobe';
  static const marcoPuertaSillar = 'marco_puerta_sillar';
  static const marcoPuertaTroncos = 'marco_puerta_troncos';
  static const marcoVentanaPiedra = 'marco_ventana_piedra';
  static const marcoVentanaLadrillo = 'marco_ventana_ladrillo';
  static const marcoVentanaAdobe = 'marco_ventana_adobe';
  static const marcoVentanaSillar = 'marco_ventana_sillar';
  static const marcoVentanaTroncos = 'marco_ventana_troncos';

  /// Los marcos (2b): la pared de su material con el hueco de una puerta
  /// (cols 1–2, filas 0–2) o de una ventana con vidrio (cols 1–2, filas
  /// 1–2), por tipo.
  static const frames = {
    marcoPuertaPiedra: (wall: paredPiedra, door: true),
    marcoPuertaLadrillo: (wall: paredLadrillo, door: true),
    marcoPuertaAdobe: (wall: paredAdobe, door: true),
    marcoPuertaSillar: (wall: paredSillar, door: true),
    marcoPuertaTroncos: (wall: paredTroncos, door: true),
    marcoVentanaPiedra: (wall: paredPiedra, door: false),
    marcoVentanaLadrillo: (wall: paredLadrillo, door: false),
    marcoVentanaAdobe: (wall: paredAdobe, door: false),
    marcoVentanaSillar: (wall: paredSillar, door: false),
    marcoVentanaTroncos: (wall: paredTroncos, door: false),
  };

  /// Las esquinas de techo (2b): exterior (limatesa) o interior
  /// (limahoya), de 45° o de 26°, de tejas o de tablas.
  static const roofCorners = {
    esquinaExtTablas: (outer: true, steep: false, tiles: false),
    esquinaExtTejas: (outer: true, steep: false, tiles: true),
    esquinaIntTablas: (outer: false, steep: false, tiles: false),
    esquinaIntTejas: (outer: false, steep: false, tiles: true),
    esquinaExt45Tablas: (outer: true, steep: true, tiles: false),
    esquinaExt45Tejas: (outer: true, steep: true, tiles: true),
    esquinaInt45Tablas: (outer: false, steep: true, tiles: false),
    esquinaInt45Tejas: (outer: false, steep: true, tiles: true),
  };

  // Etapa 2 (`construccion_v3.md` §2.1): faldones de 45°, cumbreras (la
  // celda del medio de un techo de fondo impar) y el hastial de 45°.
  static const faldon45Tablas = 'faldon45_tablas';
  static const faldon45Tejas = 'faldon45_tejas';
  static const faldon45Paja = 'faldon45_paja';
  static const cumbreraTablas = 'cumbrera_tablas';
  static const cumbreraTejas = 'cumbrera_tejas';
  static const cumbrera45Tablas = 'cumbrera45_tablas';
  static const cumbrera45Tejas = 'cumbrera45_tejas';
  static const hastial45 = 'hastial45_madera';
  static const hastial45Ladrillo = 'hastial45_ladrillo';
  /// El hastial de la celda de la cumbrera: pared con un pico al medio.
  static const hastialCumbrera45 = 'hastial_cumbrera45';
  static const paredDiagonal = 'pared_diagonal';
  static const paredDiagonalPiedra = 'pared_diagonal_piedra';

  /// Los faldones de 45° (suben un nivel por celda, más el alero).
  static const steepRoofs = {faldon45Tablas, faldon45Tejas, faldon45Paja};

  /// Las cumbreras: [steep] si son de 45°.
  static bool isRidge(String id) =>
      id == cumbreraTablas ||
      id == cumbreraTejas ||
      id == cumbrera45Tablas ||
      id == cumbrera45Tejas;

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
    PieceDef(puerta, 'Puerta', Snap.edge, {'madera': 3, 'cuerda': 1},
        use: PieceUse.door),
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
    // ── v2 (`construccion.md` §5.2): siempre al final ──────────────
    PieceDef(
      sueloSillar,
      'Suelo de sillar',
      Snap.cell,
      {'sillar': 2},
      height: 0.04,
      solid: false,
      categoryOverride: PieceCategory.floors,
    ),
    PieceDef(
      sueloLadrillo,
      'Suelo de ladrillo',
      Snap.cell,
      {'ladrillo': 3},
      height: 0.04,
      solid: false,
      categoryOverride: PieceCategory.floors,
    ),
    PieceDef(
      bloquePiedra,
      'Bloque de piedra',
      Snap.cell,
      {'piedra': 3},
      categoryOverride: PieceCategory.blocks,
      walkOverride: WalkShape.block,
      layer: CellLayer.block,
    ),
    PieceDef(
      bloqueSillar,
      'Bloque de sillar',
      Snap.cell,
      {'sillar': 2},
      categoryOverride: PieceCategory.blocks,
      walkOverride: WalkShape.block,
      layer: CellLayer.block,
    ),
    PieceDef(
      bloqueLadrillo,
      'Bloque de ladrillo',
      Snap.cell,
      {'ladrillo': 4},
      categoryOverride: PieceCategory.blocks,
      walkOverride: WalkShape.block,
      layer: CellLayer.block,
    ),
    PieceDef(
      bloqueAdobe,
      'Bloque de adobe',
      Snap.cell,
      {'adobe': 2},
      categoryOverride: PieceCategory.blocks,
      walkOverride: WalkShape.block,
      layer: CellLayer.block,
    ),
    PieceDef(
      bloqueTierra,
      'Bloque de tierra con pasto',
      Snap.cell,
      {'tierra': 3},
      categoryOverride: PieceCategory.blocks,
      walkOverride: WalkShape.block,
      layer: CellLayer.block,
    ),
    PieceDef(
      medioMadera,
      'Medio bloque de madera',
      Snap.cell,
      {'madera': 2},
      height: 0.21,
      categoryOverride: PieceCategory.blocks,
      walkOverride: WalkShape.halfBlock,
      layer: CellLayer.block,
    ),
    PieceDef(
      medioSillar,
      'Medio bloque de sillar',
      Snap.cell,
      {'sillar': 1},
      height: 0.21,
      categoryOverride: PieceCategory.blocks,
      walkOverride: WalkShape.halfBlock,
      layer: CellLayer.block,
    ),
    PieceDef(paredSillar, 'Pared de sillar', Snap.edge, {
      'sillar': 3,
    }, categoryOverride: PieceCategory.walls),
    PieceDef(paredLadrillo, 'Pared de ladrillo', Snap.edge, {
      'ladrillo': 4,
    }, categoryOverride: PieceCategory.walls),
    PieceDef(paredAdobe, 'Pared de adobe', Snap.edge, {
      'adobe': 3,
    }, categoryOverride: PieceCategory.walls),
    PieceDef(
      mediaPared,
      'Media pared de madera',
      Snap.edge,
      {'madera': 1, 'palo': 1},
      height: 0.21,
      categoryOverride: PieceCategory.walls,
    ),
    PieceDef(
      mediaParedSillar,
      'Media pared de sillar',
      Snap.edge,
      {'sillar': 2},
      height: 0.21,
      categoryOverride: PieceCategory.walls,
    ),
    PieceDef(
      hastialLadrillo,
      'Hastial de ladrillo',
      Snap.edge,
      {'ladrillo': 3},
      height: 0.64,
      categoryOverride: PieceCategory.walls,
    ),
    PieceDef(ventanaSillar, 'Ventana de sillar con vidrio', Snap.edge, {
      'sillar': 2,
      'vidrio': 1,
    }, categoryOverride: PieceCategory.openings),
    PieceDef(ventanaLadrillo, 'Ventana de ladrillo con vidrio', Snap.edge, {
      'ladrillo': 3,
      'vidrio': 1,
    }, categoryOverride: PieceCategory.openings),
    PieceDef(ventanaRedonda, 'Ventana redonda', Snap.edge, {
      'adobe': 2,
      'madera': 1,
    }, categoryOverride: PieceCategory.openings),
    PieceDef(puertaRedonda, 'Puerta redonda', Snap.edge, {
      'madera': 4,
      'palo': 2,
    }, categoryOverride: PieceCategory.openings, use: PieceUse.door),
    PieceDef(arco, 'Arco de sillar', Snap.edge, {
      'sillar': 3,
    }, categoryOverride: PieceCategory.openings),
    PieceDef(
      techoTejas,
      'Techo de tejas',
      Snap.cell,
      {'teja': 3, 'palo': 2},
      layer: CellLayer.roof,
      height: 0.3,
      solid: false,
      categoryOverride: PieceCategory.roofs,
      walkOverride: WalkShape.roof,
    ),
    PieceDef(
      techoTablas,
      'Techo de tablas',
      Snap.cell,
      {'madera': 2, 'palo': 1},
      layer: CellLayer.roof,
      height: 0.3,
      solid: false,
      categoryOverride: PieceCategory.roofs,
      walkOverride: WalkShape.roof,
    ),
    PieceDef(
      loma,
      'Loma de pasto',
      Snap.cell,
      {'tierra': 3, 'adobe': 1},
      layer: CellLayer.roof,
      height: 0.3,
      solid: false,
      categoryOverride: PieceCategory.roofs,
      walkOverride: WalkShape.roof,
    ),
    PieceDef(
      escalera,
      'Escalera de madera',
      Snap.cell,
      {'madera': 3},
      layer: CellLayer.stair,
      solid: false,
      categoryOverride: PieceCategory.stairs,
      walkOverride: WalkShape.stair,
      watertightOverride: false,
    ),
    PieceDef(
      escaleraSillar,
      'Escalera de sillar',
      Snap.cell,
      {'sillar': 3},
      layer: CellLayer.stair,
      solid: false,
      categoryOverride: PieceCategory.stairs,
      walkOverride: WalkShape.stair,
      watertightOverride: false,
    ),
    PieceDef(
      escaleraMano,
      'Escalera de mano',
      Snap.edge,
      {'palo': 4, 'cuerda': 1},
      categoryOverride: PieceCategory.stairs,
      walkOverride: WalkShape.ladder,
      watertightOverride: false,
    ),
    PieceDef(
      vallaTablas,
      'Valla de tablas',
      Snap.edge,
      {'madera': 2},
      height: 0.24,
      categoryOverride: PieceCategory.fences,
    ),
    PieceDef(
      baranda,
      'Baranda',
      Snap.edge,
      {'palo': 3},
      height: 0.2,
      categoryOverride: PieceCategory.fences,
    ),
    PieceDef(
      muroBajo,
      'Muro bajo de piedra',
      Snap.edge,
      {'piedra': 3},
      height: 0.18,
      categoryOverride: PieceCategory.fences,
      watertightOverride: true,
    ),
    PieceDef(
      poste,
      'Poste de madera',
      Snap.vertex,
      {'palo': 2},
      radius: 0.03,
      categoryOverride: PieceCategory.fences,
    ),
    PieceDef(
      columna,
      'Columna de sillar',
      Snap.vertex,
      {'sillar': 2},
      radius: 0.06,
      categoryOverride: PieceCategory.fences,
    ),
    PieceDef(
      caminoTierra,
      'Camino de tierra',
      Snap.cell,
      {'tierra': 1},
      layer: CellLayer.path,
      height: 0.03,
      solid: false,
      categoryOverride: PieceCategory.paths,
    ),
    PieceDef(
      caminoGrava,
      'Camino de grava',
      Snap.cell,
      {'grava': 1},
      layer: CellLayer.path,
      height: 0.03,
      solid: false,
      categoryOverride: PieceCategory.paths,
    ),
    PieceDef(
      adoquines,
      'Adoquines',
      Snap.cell,
      {'piedra': 1},
      layer: CellLayer.path,
      height: 0.03,
      solid: false,
      categoryOverride: PieceCategory.paths,
    ),
    PieceDef(
      losas,
      'Losas de sillar',
      Snap.cell,
      {'sillar': 1},
      layer: CellLayer.path,
      height: 0.03,
      solid: false,
      categoryOverride: PieceCategory.paths,
    ),
    PieceDef(
      caminoLadrillo,
      'Camino de ladrillo',
      Snap.cell,
      {'ladrillo': 1},
      layer: CellLayer.path,
      height: 0.03,
      solid: false,
      categoryOverride: PieceCategory.paths,
    ),
    PieceDef(
      concreto,
      'Concreto',
      Snap.cell,
      {'cemento': 1},
      layer: CellLayer.path,
      height: 0.03,
      solid: false,
      categoryOverride: PieceCategory.paths,
    ),
    PieceDef(
      horno,
      'Horno',
      Snap.free,
      {'piedra': 8, 'arcilla': 4},
      radius: 0.12,
      height: 0.3,
      use: PieceUse.kiln,
      categoryOverride: PieceCategory.furniture,
    ),
    PieceDef(
      mesaCantero,
      'Mesa de cantero',
      Snap.free,
      {'piedra': 6, 'madera': 2},
      radius: 0.13,
      height: 0.16,
      use: PieceUse.mason,
      categoryOverride: PieceCategory.furniture,
    ),
    PieceDef(
      banco,
      'Banco',
      Snap.free,
      {'madera': 2, 'palo': 1},
      radius: 0.1,
      height: 0.08,
      categoryOverride: PieceCategory.furniture,
    ),
    PieceDef(
      mesaComer,
      'Mesa',
      Snap.free,
      {'madera': 3},
      radius: 0.1,
      height: 0.12,
      categoryOverride: PieceCategory.furniture,
    ),
    PieceDef(
      telar,
      'Telar',
      Snap.free,
      {'madera': 6, 'palo': 4, 'cuerda': 3},
      radius: 0.12,
      height: 0.22,
      use: PieceUse.loom,
      categoryOverride: PieceCategory.furniture,
    ),
    PieceDef(
      yunque,
      'Yunque',
      Snap.free,
      {'piedra': 6, 'lingote_cobre': 2, 'madera': 2},
      radius: 0.1,
      height: 0.12,
      use: PieceUse.anvil,
      categoryOverride: PieceCategory.furniture,
    ),
    // Tajo con hacha y leña apilada: ahí trabajan las que leñan.
    PieceDef(
      lenera,
      'Leñera',
      Snap.free,
      {'madera': 4, 'palo': 4, 'piedra': 2},
      radius: 0.12,
      height: 0.1,
      use: PieceUse.woodpile,
      categoryOverride: PieceCategory.furniture,
    ),
    // De cobre (`construccion.md` §5.4): el farol alumbra como el de
    // madera; la veleta apunta a donde va el viento y se mece.
    PieceDef(
      farolCobre,
      'Farol de cobre',
      Snap.free,
      {'lingote_cobre': 1, 'vidrio': 1, 'resina': 1},
      radius: 0.05,
      height: 0.34,
      use: PieceUse.lantern,
      solid: false,
      categoryOverride: PieceCategory.furniture,
    ),
    PieceDef(
      veletaCobre,
      'Veleta de cobre',
      Snap.free,
      {'lingote_cobre': 2, 'palo': 2},
      radius: 0.05,
      height: 0.46,
      solid: false,
      categoryOverride: PieceCategory.furniture,
    ),
    // v3 (`construccion_v3.md` §2.1). El pilar y el zócalo se hunden en
    // el terreno hasta 2 niveles: son lo que apoya una casa en la ladera.
    PieceDef(
      pilarPiedra,
      'Pilar de piedra',
      Snap.vertex,
      {'piedra': 3},
      radius: 0.06,
      categoryOverride: PieceCategory.foundations,
    ),
    // El cimiento de una celda (§2.1 v3): un nivel bajo el piso y lo que
    // falte hasta el terreno (en su máscara, como el pilar). Se pisa como
    // un bloque y va en la capa de los bloques.
    PieceDef(
      cimientoPiedra,
      'Cimiento de piedra',
      Snap.cell,
      {'piedra': 3},
      categoryOverride: PieceCategory.foundations,
      walkOverride: WalkShape.block,
      layer: CellLayer.block,
    ),
    PieceDef(
      zocaloPiedra,
      'Zócalo de piedra',
      Snap.edge,
      {'piedra': 4},
      categoryOverride: PieceCategory.foundations,
      watertightOverride: true,
    ),
    // La viga cuelga bajo su pie: puesta sobre una pared, queda en su
    // tope y sostiene un piso (§4).
    PieceDef(
      vigaMadera,
      'Viga de madera',
      Snap.edge,
      {'madera': 1},
      height: 0.05,
      solid: false,
      categoryOverride: PieceCategory.foundations,
    ),
    // Etapa 2 de v3: techos de 45° y cumbreras.
    PieceDef(
      faldon45Tablas,
      'Faldón de tablas a 45°',
      Snap.cell,
      {'madera': 2, 'palo': 1},
      layer: CellLayer.roof,
      height: 0.5,
      solid: false,
      categoryOverride: PieceCategory.roofs,
      walkOverride: WalkShape.roof45,
    ),
    PieceDef(
      faldon45Tejas,
      'Faldón de tejas a 45°',
      Snap.cell,
      {'teja': 3, 'palo': 2},
      layer: CellLayer.roof,
      height: 0.5,
      solid: false,
      categoryOverride: PieceCategory.roofs,
      walkOverride: WalkShape.roof45,
    ),
    PieceDef(
      faldon45Paja,
      'Faldón de paja a 45°',
      Snap.cell,
      {'fibra': 3, 'palo': 2},
      layer: CellLayer.roof,
      height: 0.5,
      solid: false,
      categoryOverride: PieceCategory.roofs,
      walkOverride: WalkShape.roof45,
    ),
    PieceDef(
      cumbreraTablas,
      'Cumbrera de tablas',
      Snap.cell,
      {'madera': 2, 'palo': 1},
      layer: CellLayer.roof,
      height: 0.4,
      solid: false,
      categoryOverride: PieceCategory.roofs,
      walkOverride: WalkShape.none,
    ),
    PieceDef(
      cumbreraTejas,
      'Cumbrera de tejas',
      Snap.cell,
      {'teja': 3, 'palo': 1},
      layer: CellLayer.roof,
      height: 0.4,
      solid: false,
      categoryOverride: PieceCategory.roofs,
      walkOverride: WalkShape.none,
    ),
    PieceDef(
      cumbrera45Tablas,
      'Cumbrera de tablas a 45°',
      Snap.cell,
      {'madera': 2, 'palo': 1},
      layer: CellLayer.roof,
      height: 0.7,
      solid: false,
      categoryOverride: PieceCategory.roofs,
      walkOverride: WalkShape.none,
    ),
    PieceDef(
      cumbrera45Tejas,
      'Cumbrera de tejas a 45°',
      Snap.cell,
      {'teja': 3, 'palo': 1},
      layer: CellLayer.roof,
      height: 0.7,
      solid: false,
      categoryOverride: PieceCategory.roofs,
      walkOverride: WalkShape.none,
    ),
    PieceDef(hastial45, 'Hastial de madera a 45°', Snap.edge, {
      'madera': 3,
      'palo': 2,
    }, height: 0.84, categoryOverride: PieceCategory.walls),
    PieceDef(hastial45Ladrillo, 'Hastial de ladrillo a 45°', Snap.edge, {
      'ladrillo': 5,
    }, height: 0.84, categoryOverride: PieceCategory.walls),
    PieceDef(hastialCumbrera45, 'Hastial de cumbrera a 45°', Snap.edge, {
      'madera': 4,
      'palo': 2,
    }, height: 1.04, categoryOverride: PieceCategory.walls),
    PieceDef(
      paredDiagonal,
      'Pared diagonal de madera',
      Snap.cell,
      {'madera': 3, 'palo': 1},
      layer: CellLayer.diagonal,
      categoryOverride: PieceCategory.walls,
    ),
    PieceDef(
      paredDiagonalPiedra,
      'Pared diagonal de piedra',
      Snap.cell,
      {'piedra': 6},
      layer: CellLayer.diagonal,
      categoryOverride: PieceCategory.walls,
    ),
    // Etapa 2b de v3.
    PieceDef(
      esquinaExtTablas,
      'Esquina exterior de tablas',
      Snap.cell,
      {'madera': 2, 'palo': 1},
      layer: CellLayer.roof,
      height: 0.3,
      solid: false,
      categoryOverride: PieceCategory.roofs,
      walkOverride: WalkShape.roofOut,
    ),
    PieceDef(
      esquinaExtTejas,
      'Esquina exterior de tejas',
      Snap.cell,
      {'teja': 3, 'palo': 2},
      layer: CellLayer.roof,
      height: 0.3,
      solid: false,
      categoryOverride: PieceCategory.roofs,
      walkOverride: WalkShape.roofOut,
    ),
    PieceDef(
      esquinaIntTablas,
      'Esquina interior de tablas',
      Snap.cell,
      {'madera': 2, 'palo': 1},
      layer: CellLayer.roof,
      height: 0.3,
      solid: false,
      categoryOverride: PieceCategory.roofs,
      walkOverride: WalkShape.roofIn,
    ),
    PieceDef(
      esquinaIntTejas,
      'Esquina interior de tejas',
      Snap.cell,
      {'teja': 3, 'palo': 2},
      layer: CellLayer.roof,
      height: 0.3,
      solid: false,
      categoryOverride: PieceCategory.roofs,
      walkOverride: WalkShape.roofIn,
    ),
    PieceDef(
      esquinaExt45Tablas,
      'Esquina exterior de tablas a 45°',
      Snap.cell,
      {'madera': 2, 'palo': 1},
      layer: CellLayer.roof,
      height: 0.5,
      solid: false,
      categoryOverride: PieceCategory.roofs,
      walkOverride: WalkShape.roofOut45,
    ),
    PieceDef(
      esquinaExt45Tejas,
      'Esquina exterior de tejas a 45°',
      Snap.cell,
      {'teja': 3, 'palo': 2},
      layer: CellLayer.roof,
      height: 0.5,
      solid: false,
      categoryOverride: PieceCategory.roofs,
      walkOverride: WalkShape.roofOut45,
    ),
    PieceDef(
      esquinaInt45Tablas,
      'Esquina interior de tablas a 45°',
      Snap.cell,
      {'madera': 2, 'palo': 1},
      layer: CellLayer.roof,
      height: 0.5,
      solid: false,
      categoryOverride: PieceCategory.roofs,
      walkOverride: WalkShape.roofIn45,
    ),
    PieceDef(
      esquinaInt45Tejas,
      'Esquina interior de tejas a 45°',
      Snap.cell,
      {'teja': 3, 'palo': 2},
      layer: CellLayer.roof,
      height: 0.5,
      solid: false,
      categoryOverride: PieceCategory.roofs,
      walkOverride: WalkShape.roofIn45,
    ),
    // La viga diagonal va en el borde, un nivel arriba de la pared: sube
    // con el faldón de su celda, bajo las tablas (no choca: va arriba).
    PieceDef(
      vigaDiagonal,
      'Viga diagonal',
      Snap.edge,
      {'madera': 1},
      height: 0.24,
      solid: false,
      categoryOverride: PieceCategory.foundations,
    ),
    PieceDef(
      vigaDiagonal45,
      'Viga diagonal a 45°',
      Snap.edge,
      {'madera': 1},
      height: 0.47,
      solid: false,
      categoryOverride: PieceCategory.foundations,
    ),
    PieceDef(paredTroncos, 'Pared de troncos', Snap.edge, {'madera': 4},
        categoryOverride: PieceCategory.walls),
    PieceDef(mediaParedTroncos, 'Media pared de troncos', Snap.edge,
        {'madera': 2}, height: 0.21, categoryOverride: PieceCategory.walls),
    PieceDef(hastialTroncos, 'Hastial de troncos', Snap.edge, {'madera': 5},
        height: 0.64, categoryOverride: PieceCategory.walls),
    PieceDef(
      posteTroncos,
      'Poste de tronco',
      Snap.vertex,
      {'madera': 2},
      radius: 0.045,
      categoryOverride: PieceCategory.foundations,
    ),
    PieceDef(
      techoPasto,
      'Techo de pasto',
      Snap.cell,
      {'madera': 1, 'tierra': 2},
      height: 0.07,
      solid: false,
      categoryOverride: PieceCategory.roofs,
    ),
    PieceDef(
      lomaEsquina,
      'Esquina de loma',
      Snap.cell,
      {'tierra': 3, 'adobe': 1},
      layer: CellLayer.roof,
      height: 0.3,
      solid: false,
      categoryOverride: PieceCategory.roofs,
      walkOverride: WalkShape.roof,
    ),
    PieceDef(
      piloteTronco,
      'Pilote de tronco',
      Snap.vertex,
      {'madera': 2},
      radius: 0.066,
      categoryOverride: PieceCategory.foundations,
    ),
    PieceDef(
      vigaTroncos,
      'Viga de tronco',
      Snap.edge,
      {'madera': 2},
      height: 0.06,
      solid: false,
      categoryOverride: PieceCategory.foundations,
    ),
    PieceDef(hastialSillar, 'Hastial de sillar', Snap.edge, {'sillar': 3},
        height: 0.64, categoryOverride: PieceCategory.walls),
    PieceDef(mediaParedAdobe, 'Media pared de adobe', Snap.edge,
        {'adobe': 1}, height: 0.21, categoryOverride: PieceCategory.walls),
    PieceDef(hastialAdobe, 'Hastial de adobe', Snap.edge, {'adobe': 3},
        height: 0.64, categoryOverride: PieceCategory.walls),
    PieceDef(marcoPuertaPiedra, 'Marco de puerta de piedra', Snap.edge, {
      'piedra': 3,
      'madera': 3,
      'cuerda': 1,
    }, categoryOverride: PieceCategory.openings, use: PieceUse.door),
    PieceDef(marcoPuertaLadrillo, 'Marco de puerta de ladrillo', Snap.edge, {
      'ladrillo': 3,
      'madera': 3,
      'cuerda': 1,
    }, categoryOverride: PieceCategory.openings, use: PieceUse.door),
    PieceDef(marcoPuertaAdobe, 'Marco de puerta de adobe', Snap.edge, {
      'adobe': 2,
      'madera': 3,
      'cuerda': 1,
    }, categoryOverride: PieceCategory.openings, use: PieceUse.door),
    PieceDef(marcoPuertaSillar, 'Marco de puerta de sillar', Snap.edge, {
      'sillar': 2,
      'madera': 3,
      'cuerda': 1,
    }, categoryOverride: PieceCategory.openings, use: PieceUse.door),
    PieceDef(marcoPuertaTroncos, 'Marco de puerta de troncos', Snap.edge, {
      'madera': 6,
      'cuerda': 1,
    }, categoryOverride: PieceCategory.openings, use: PieceUse.door),
    PieceDef(marcoVentanaPiedra, 'Marco de ventana de piedra', Snap.edge, {
      'piedra': 3,
      'vidrio': 1,
    }, categoryOverride: PieceCategory.openings),
    PieceDef(marcoVentanaLadrillo, 'Marco de ventana de ladrillo', Snap.edge, {
      'ladrillo': 3,
      'vidrio': 1,
    }, categoryOverride: PieceCategory.openings),
    PieceDef(marcoVentanaAdobe, 'Marco de ventana de adobe', Snap.edge, {
      'adobe': 2,
      'vidrio': 1,
    }, categoryOverride: PieceCategory.openings),
    PieceDef(marcoVentanaSillar, 'Marco de ventana de sillar', Snap.edge, {
      'sillar': 2,
      'vidrio': 1,
    }, categoryOverride: PieceCategory.openings),
    PieceDef(marcoVentanaTroncos, 'Marco de ventana de troncos', Snap.edge, {
      'madera': 3,
      'vidrio': 1,
    }, categoryOverride: PieceCategory.openings),
    // La balsa (`balsa_y_viento.md` §2).
    PieceDef(
      balsaTroncos,
      'Troncos de balsa',
      Snap.cell,
      {'madera': 2, 'fibra': 2},
      height: 0.03,
      categoryOverride: PieceCategory.raft,
      walkOverride: WalkShape.slab,
      watertightOverride: false,
    ),
    PieceDef(
      mastilVela,
      'Mástil con vela',
      Snap.free,
      {'madera': 4, 'cuerda': 2, 'fibra': 10},
      radius: 0.05,
      height: 1.4,
      categoryOverride: PieceCategory.raft,
    ),
    PieceDef(
      espadilla,
      'Espadilla',
      Snap.free,
      {'madera': 2, 'palo': 2},
      radius: 0.05,
      height: 0.18,
      use: PieceUse.oar,
      solid: false,
      categoryOverride: PieceCategory.raft,
    ),
    // La energía (`energia_y_maquinas.md` §3–§7).
    PieceDef(
      caldera,
      'Caldera',
      Snap.free,
      {'piedra': 12, 'lingote_cobre': 2},
      radius: 0.3,
      height: 0.98,
      categoryOverride: PieceCategory.energy,
    ),
    PieceDef(
      molino,
      'Molino de viento',
      Snap.free,
      {'madera': 14, 'piedra': 8, 'tela': 4, 'lingote_cobre': 2},
      radius: 0.34,
      height: 2.3,
      categoryOverride: PieceCategory.energy,
    ),
    PieceDef(
      ruedaAgua,
      'Rueda de agua',
      Snap.free,
      {'madera': 14, 'cuerda': 2, 'lingote_cobre': 2},
      radius: 0.3,
      height: 0.86,
      categoryOverride: PieceCategory.energy,
    ),
    PieceDef(
      posteHilo,
      'Poste de hilo',
      Snap.free,
      {'madera': 2, 'lingote_cobre': 1},
      radius: 0.05,
      height: 1.52,
      categoryOverride: PieceCategory.energy,
    ),
    PieceDef(
      posteHierro,
      'Poste de hierro',
      Snap.free,
      {'lingote_hierro': 3, 'lingote_cobre': 1},
      radius: 0.07,
      height: 2.42,
      categoryOverride: PieceCategory.energy,
    ),
    PieceDef(
      taladro,
      'Taladro',
      Snap.free,
      {'madera': 6, 'lingote_hierro': 3, 'lingote_cobre': 2},
      radius: 0.26,
      height: 0.92,
      categoryOverride: PieceCategory.energy,
    ),
    PieceDef(
      rodillo,
      'Rodillo',
      Snap.free,
      {'madera': 2},
      radius: 0.17,
      height: 0.43,
      categoryOverride: PieceCategory.energy,
    ),
    PieceDef(
      corazonTorre,
      'Corazón de la torre',
      Snap.free,
      {},
      radius: 0.3,
      height: 1,
      categoryOverride: PieceCategory.energy,
    ),
  ];

  static final Map<String, PieceDef> _byId = {for (final p in all) p.id: p};

  static PieceDef? of(String id) => _byId[id];

  /// ¿La puede poner el jugador? Los corazones los pone el mundo.
  static bool placeable(String id) => id != corazonTorre;

  /// Las piezas de una pestaña del catálogo, en orden.
  static List<PieceDef> inCategory(PieceCategory c) => [
    for (final p in all)
      if (p.category == c && placeable(p.id)) p,
  ];

  /// Índice estable del tipo (su malla en la capa instanciada).
  static int indexOf(String id) => all.indexWhere((p) => p.id == id);
}
