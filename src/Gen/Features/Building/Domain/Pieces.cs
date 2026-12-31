// Traducido de features/building/domain/pieces.dart.
#nullable disable
namespace Worldloom.Features.Building.Domain;


/// <summary>Cómo encaja una pieza en la grilla de la base (`construccion.md` §3).</summary>
public sealed partial class Snap : DartEnum
{
    /// <summary>El centro de una celda.</summary>
    public static readonly Snap Cell = new("cell", 0);
    /// <summary>El lado de una celda, a 0° o 90°.</summary>
    public static readonly Snap Edge = new("edge", 1);
    /// <summary>Una esquina de la grilla (piezas de 2×2 celdas), de a 90°.</summary>
    public static readonly Snap Vertex = new("vertex", 2);
    /// <summary>Cualquier punto (a 0,1 u), girando de a 15°.</summary>
    public static readonly Snap Free = new("free", 3);

    public static readonly DartList<Snap> Values = DartList<Snap>.Unmodifiable(new Snap[] { Cell, Edge, Vertex, Free });

    private Snap(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>
/// En qué capa de una celda va (un suelo, un techo y un camino pueden
/// compartir celda). El índice va en la clave del lugar: se agrega al final.
/// </summary>
public sealed partial class CellLayer : DartEnum
{
    public static readonly CellLayer Floor = new("floor", 0);
    public static readonly CellLayer Roof = new("roof", 1);
    /// <summary>Caminos y pavimento: pegados al terreno, sin nivel (§6).</summary>
    public static readonly CellLayer Path = new("path", 2);
    /// <summary>
    /// Escaleras: van encima de un suelo de su celda (§7.1), no con un
    /// bloque ni con otra escalera.
    /// </summary>
    public static readonly CellLayer Stair = new("stair", 3);
    /// <summary>
    /// Bloques y medio bloques: van encima de un suelo de su celda (lo
    /// tapan, §7.4), no con otro bloque ni con una escalera.
    /// </summary>
    public static readonly CellLayer Block = new("block", 4);
    /// <summary>
    /// Pared diagonal (`construccion_v3.md` §2.1): de una esquina a la
    /// opuesta de su celda, girada 45° (una por celda y nivel).
    /// </summary>
    public static readonly CellLayer Diagonal = new("diagonal", 5);

    public static readonly DartList<CellLayer> Values = DartList<CellLayer>.Unmodifiable(new CellLayer[] { Floor, Roof, Path, Stair, Block, Diagonal });

    private CellLayer(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>Pestaña del catálogo (`construccion.md` §5.2).</summary>
public sealed partial class PieceCategory : DartEnum
{
    public static readonly PieceCategory Floors = new("floors", 0, "Suelos");
    public static readonly PieceCategory Blocks = new("blocks", 1, "Bloques");
    public static readonly PieceCategory Walls = new("walls", 2, "Paredes");
    public static readonly PieceCategory Openings = new("openings", 3, "Puertas y ventanas");
    public static readonly PieceCategory Roofs = new("roofs", 4, "Techos");
    public static readonly PieceCategory Stairs = new("stairs", 5, "Escaleras");
    public static readonly PieceCategory Fences = new("fences", 6, "Vallas");
    public static readonly PieceCategory Paths = new("paths", 7, "Caminos");
    public static readonly PieceCategory Furniture = new("furniture", 8, "Muebles");
    /// <summary>Pilares, zócalos y vigas (`construccion_v3.md` §2.1).</summary>
    public static readonly PieceCategory Foundations = new("foundations", 9, "Cimientos y vigas");
    /// <summary>Lo que flota (`balsa_y_viento.md` §2).</summary>
    public static readonly PieceCategory Raft = new("raft", 10, "Balsa");
    /// <summary>Fuentes, hilo y máquinas (`energia_y_maquinas.md`).</summary>
    public static readonly PieceCategory Energy = new("energy", 11, "Energía");

    /// <summary>Donde se fabrica, se guarda y se trabaja (`construccion.md` §5.2.1): va primero.</summary>
    public static readonly PieceCategory Stations = new("stations", 12, "Estaciones");

    public static readonly DartList<PieceCategory> Values = DartList<PieceCategory>.Unmodifiable(new PieceCategory[] { Stations, Floors, Blocks, Walls, Openings, Roofs, Stairs, Fences, Paths, Furniture, Foundations, Raft, Energy });
    public readonly string Label;

    public PieceCategory(string enumName, long enumIndex, string label) : base(enumName, enumIndex)
    {
        this.Label = label;
    }

    /// <summary>
    /// Se ve en el catálogo. Los bloques ya no (`construccion_v3.md` §1):
    /// quedan solo para leer lo guardado.
    /// </summary>
    public bool InCatalog
    {
        get => this != PieceCategory.Blocks;
    }
}

/// <summary>Qué hace una pieza además de estar (para los avisos y la E).</summary>
public sealed partial class PieceUse : DartEnum
{
    public static readonly PieceUse None = new("none", 0);
    public static readonly PieceUse Chest = new("chest", 1);
    public static readonly PieceUse Pot = new("pot", 2);
    public static readonly PieceUse Stable = new("stable", 3);
    public static readonly PieceUse Workbench = new("workbench", 4);
    public static readonly PieceUse Lantern = new("lantern", 5);
    public static readonly PieceUse Nest = new("nest", 6);
    public static readonly PieceUse Altar = new("altar", 7);
    /// <summary>Corral de la granja (`granja.md` §6).</summary>
    public static readonly PieceUse Pen = new("pen", 8);
    /// <summary>Horno: ladrillo, teja, vidrio y cemento (`construccion.md` §5.1).</summary>
    public static readonly PieceUse Kiln = new("kiln", 9);
    /// <summary>Mesa de cantero: sillar y grava.</summary>
    public static readonly PieceUse Mason = new("mason", 10);
    /// <summary>Telar: lana y tela (`estaciones.md` §1).</summary>
    public static readonly PieceUse Loom = new("loom", 11);
    /// <summary>Yunque y forja: herramientas de hierro (`estaciones.md` §1).</summary>
    public static readonly PieceUse Anvil = new("anvil", 12);
    /// <summary>
    /// Leñera: un puesto de trabajo que da madera
    /// (`progresion_y_automatizacion.md` §4, fase B).
    /// </summary>
    public static readonly PieceUse Woodpile = new("woodpile", 13);
    /// <summary>
    /// Puerta con hoja: E la abre y la cierra; cerrada no deja pasar
    /// (`construccion.md` §7.3).
    /// </summary>
    public static readonly PieceUse Door = new("door", 14);
    /// <summary>La espadilla de una balsa: E la toma (`balsa_y_viento.md` §4).</summary>
    public static readonly PieceUse Oar = new("oar", 15);

    public static readonly DartList<PieceUse> Values = DartList<PieceUse>.Unmodifiable(new PieceUse[] { None, Chest, Pot, Stable, Workbench, Lantern, Nest, Altar, Pen, Kiln, Mason, Loom, Anvil, Woodpile, Door, Oar });

    private PieceUse(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>
/// Una pieza que se construye. Datos puros: la malla sale de
/// `piece_meshes.dart` y el costo, del inventario de la fase 3.
/// </summary>
public partial class PieceDef
{
    public const double _deg15 = 0.2617993877991494;
    public const double _deg90 = 1.5707963267948966;
    public const double _deg180 = 3.141592653589793;
    public readonly string Id;
    public readonly string Name;
    public readonly global::Worldloom.Features.Building.Domain.Snap Snap;
    public readonly DartMap<string, long> Cost;
    /// <summary>Solo para [Snap.cell].</summary>
    public readonly CellLayer Layer;
    /// <summary>De piedra: pide una mesa de trabajo en la base.</summary>
    public readonly bool Stone;
    /// <summary>Radio y alto en unidades de modelo (§3.1).</summary>
    public readonly double ModelRadius;
    /// <summary>Radio y alto en unidades de modelo (§3.1).</summary>
    public readonly double ModelHeight;
    public readonly PieceUse Use;
    /// <summary>Choca con el viajero.</summary>
    public readonly bool Solid;
    /// <summary>Lo propio de cada pieza de v2; las de v1 lo deducen (abajo).</summary>
    public readonly PieceCategory CategoryOverride;
    public readonly WalkShape WalkOverride;
    public readonly bool? WatertightOverride;

    public PieceDef(string id, string name, global::Worldloom.Features.Building.Domain.Snap snap, DartMap<string, long> cost, CellLayer layer = null, bool stone = false, double radius = 0.0, double height = 0.42, PieceUse use = null, bool solid = true, PieceCategory categoryOverride = null, WalkShape walkOverride = null, bool? watertightOverride = default)
    {
        layer ??= CellLayer.Floor;
        use ??= PieceUse.None;
        this.Id = id;
        this.Name = name;
        this.Snap = snap;
        this.Cost = cost;
        this.Layer = layer;
        this.Stone = stone;
        this.Use = use;
        this.Solid = solid;
        this.CategoryOverride = categoryOverride;
        this.WalkOverride = walkOverride;
        this.WatertightOverride = watertightOverride;
        this.ModelRadius = radius;
        this.ModelHeight = height;
    }

    /// <summary>
    /// Cuánto se agranda del modelo al mundo (§3.1): los muebles ×1,5, lo
    /// demás ×1,75.
    /// </summary>
    public double Scale
    {
        get => (Snap == global::Worldloom.Features.Building.Domain.Snap.Free) ? BaseRules.FurnitureScale : BaseRules.Scale;
    }

    /// <summary>Radio que ocupa en el mundo (piezas libres y de esquina).</summary>
    public double Radius
    {
        get => ModelRadius * Scale;
    }

    /// <summary>Alto en el mundo (para apuntar y chocar).</summary>
    public double Height
    {
        get => ModelHeight * Scale;
    }

    /// <summary>Pestaña del catálogo (las de v1 la deducen de su encaje).</summary>
    public PieceCategory Category
    {
        get => PieceGuide.IsStation(Id) ? PieceCategory.Stations : CategoryOverride ?? ((PieceCategory)(Id switch
        {
            var c1_ when (c1_ == Pieces.Suelo || c1_ == Pieces.SueloPiedra) => PieceCategory.Floors,
            var c2_ when (c2_ == Pieces.Ventana || c2_ == Pieces.Puerta) => PieceCategory.Openings,
            var c3_ when c3_ == Pieces.Techo => PieceCategory.Roofs,
            var c4_ when c4_ == Pieces.Cerca => PieceCategory.Fences,
            _ => (Snap == global::Worldloom.Features.Building.Domain.Snap.Edge) ? PieceCategory.Walls : PieceCategory.Furniture,
        }));
    }

    /// <summary>Cómo se pisa (§7).</summary>
    public WalkShape Walk
    {
        get => WalkOverride ?? ((WalkShape)(Id switch
        {
            var c11_ when c11_ == Pieces.Techo => WalkShape.Roof,
            var c12_ when (Category == PieceCategory.Floors) => WalkShape.Slab,
            _ => WalkShape.None,
        }));
    }

    /// <summary>Retiene agua (§8): el agua líquida no pasa.</summary>
    public bool Watertight
    {
        get => WatertightOverride ?? ((bool)(Category switch
        {
            var c17_ when ((c17_ == PieceCategory.Floors || c17_ == PieceCategory.Blocks) || c17_ == PieceCategory.Walls) => true,
            _ => false,
        }));
    }

    /// <summary>Camino o pavimento: pegado al terreno (§6).</summary>
    public bool IsPath
    {
        get => Layer == CellLayer.Path;
    }

    /// <summary>Ángulo de cada giro con R. Las de borde se dan vuelta (180°, §15).</summary>
    public double YawStep
    {
        get => ((double)(Snap switch
        {
            var c21_ when c21_ == global::Worldloom.Features.Building.Domain.Snap.Free => _deg15,
            var c22_ when c22_ == global::Worldloom.Features.Building.Domain.Snap.Edge => _deg180,
            _ => _deg90,
        }));
    }
}

/// <summary>
/// Las piezas de la fase 9, en el orden de la barra (`construccion.md` §4).
/// Los ids son estables: los usa el guardado y la sala.
/// </summary>
public static partial class Pieces
{
    public const string Suelo = "suelo";
    public const string SueloPiedra = "suelo_piedra";
    public const string Pared = "pared";
    public const string ParedPiedra = "pared_piedra";
    public const string Ventana = "ventana";
    public const string Puerta = "puerta";
    public const string Techo = "techo";
    public const string Cerca = "cerca";
    public const string Establo = "establo";
    public const string Nido = "nido";
    public const string Mesa = "mesa_trabajo";
    public const string Cofre = "cofre";
    public const string Maceta = "maceta";
    public const string Farol = "farol";
    public const string Altar = "altar_carreras";
    public const string Hastial = "hastial";
    public const string Corral = "corral";
    // ── v2 (`construccion.md` §5.2): al final, en este orden ──────────
    public const string SueloSillar = "suelo_sillar";
    public const string SueloLadrillo = "suelo_ladrillo";
    public const string BloquePiedra = "bloque_piedra";
    public const string BloqueSillar = "bloque_sillar";
    public const string BloqueLadrillo = "bloque_ladrillo";
    public const string BloqueAdobe = "bloque_adobe";
    public const string BloqueTierra = "bloque_tierra";
    public const string MedioMadera = "medio_madera";
    public const string MedioSillar = "medio_sillar";
    public const string ParedSillar = "pared_sillar";
    public const string ParedLadrillo = "pared_ladrillo";
    public const string ParedAdobe = "pared_adobe";
    public const string MediaPared = "media_pared";
    public const string MediaParedSillar = "media_pared_sillar";
    public const string HastialLadrillo = "hastial_ladrillo";
    public const string VentanaSillar = "ventana_sillar";
    public const string VentanaLadrillo = "ventana_ladrillo";
    public const string VentanaRedonda = "ventana_redonda";
    public const string PuertaRedonda = "puerta_redonda";
    public const string Arco = "arco";
    public const string TechoTejas = "techo_tejas";
    public const string TechoTablas = "techo_tablas";
    public const string Loma = "loma_pasto";
    public const string Escalera = "escalera";
    public const string EscaleraSillar = "escalera_sillar";
    public const string EscaleraMano = "escalera_mano";
    public const string VallaTablas = "valla_tablas";
    public const string Baranda = "baranda";
    public const string MuroBajo = "muro_bajo";
    public const string Poste = "poste";
    public const string Columna = "columna";
    public const string CaminoTierra = "camino_tierra";
    public const string CaminoGrava = "camino_grava";
    public const string Adoquines = "adoquines";
    public const string Losas = "losas";
    public const string CaminoLadrillo = "camino_ladrillo";
    public const string Concreto = "concreto";
    public const string Horno = "horno";
    public const string MesaCantero = "mesa_cantero";
    public const string Banco = "banco";
    public const string MesaComer = "mesa";
    /// <summary>Estaciones nuevas (`estaciones.md` §1).</summary>
    public const string Telar = "telar";
    public const string Yunque = "yunque";
    /// <summary>El puesto de la leñera (`progresion_y_automatizacion.md` §4).</summary>
    public const string Lenera = "lenera";
    /// <summary>Las piezas de cobre (`estaciones.md` §2.2, `construccion.md` §5.4).</summary>
    public const string FarolCobre = "farol_cobre";
    public const string VeletaCobre = "veleta_cobre";
    /// <summary>La energía (`energia_y_maquinas.md`).</summary>
    public const string Caldera = "caldera";
    public const string Molino = "molino";
    public const string RuedaAgua = "rueda_agua";
    public const string PosteHilo = "poste_hilo";
    /// <summary>Aguanta más hilos y llega más lejos (§5.2).</summary>
    public const string PosteHierro = "poste_hierro";
    public const string Taladro = "taladro";
    /// <summary>Dobla, junta y reparte cintas (`cintas.md` §4).</summary>
    public const string Rodillo = "rodillo";
    /// <summary>
    /// El corazón de una torre del hilo (`obras_grandes.md`): lo pone el
    /// mundo, no está en el martillo.
    /// </summary>
    public const string CorazonTorre = "corazon_torre";
    // Construcción v3 (`construccion_v3.md` §2.1): cimientos que se hunden
    // en el terreno y la viga de madera.
    public const string PilarPiedra = "pilar_piedra";
    /// <summary>
    /// El cimiento de una celda: una plataforma de sillar bajo el piso que
    /// baja justo hasta el terreno (lo pone el asiento de un plano).
    /// </summary>
    public const string CimientoPiedra = "cimiento_piedra";
    public const string ZocaloPiedra = "zocalo_piedra";
    public const string VigaMadera = "viga_madera";
    // Etapa 2b (`construccion_v3.md` §2.1, §2.2): esquinas de techo, vigas
    // diagonales, marcos de puerta y ventana como piezas, y el kit de
    // troncos, sillar y adobe.
    public const string EsquinaExtTablas = "esquina_ext_tablas";
    public const string EsquinaExtTejas = "esquina_ext_tejas";
    public const string EsquinaIntTablas = "esquina_int_tablas";
    public const string EsquinaIntTejas = "esquina_int_tejas";
    public const string EsquinaExt45Tablas = "esquina_ext45_tablas";
    public const string EsquinaExt45Tejas = "esquina_ext45_tejas";
    public const string EsquinaInt45Tablas = "esquina_int45_tablas";
    public const string EsquinaInt45Tejas = "esquina_int45_tejas";
    public const string VigaDiagonal = "viga_diagonal";
    public const string VigaDiagonal45 = "viga_diagonal45";
    public const string ParedTroncos = "pared_troncos";
    public const string MediaParedTroncos = "media_pared_troncos";
    public const string HastialTroncos = "hastial_troncos";
    public const string PosteTroncos = "poste_troncos";
    public const string VigaTroncos = "viga_troncos";
    /// <summary>La balsa (`balsa_y_viento.md` §2).</summary>
    public const string BalsaTroncos = "balsa_troncos";
    public const string MastilVela = "mastil_vela";
    public const string Espadilla = "espadilla";
    /// <summary>
    /// Pilote de tronco (etapa 5a): el pilar de una casa de madera sobre
    /// una loma; baja hasta el terreno como el de piedra ([PillarDepth]).
    /// </summary>
    public const string PiloteTronco = "pilote_tronco";
    /// <summary>
    /// Techo plano de tablas con tierra y pasto encima (etapa 5b): el
    /// medio del domo de la casa del Hobbit, en vez de bloques de tierra.
    /// </summary>
    public const string TechoPasto = "techo_pasto";
    /// <summary>
    /// La esquina de la loma (corrida 15): baja hacia los dos lados de
    /// afuera (−z y −x), así el domo no termina en el corte de un cañón.
    /// </summary>
    public const string LomaEsquina = "loma_esquina";
    public const string HastialSillar = "hastial_sillar";
    public const string MediaParedAdobe = "media_pared_adobe";
    public const string HastialAdobe = "hastial_adobe";
    public const string MarcoPuertaPiedra = "marco_puerta_piedra";
    public const string MarcoPuertaLadrillo = "marco_puerta_ladrillo";
    public const string MarcoPuertaAdobe = "marco_puerta_adobe";
    public const string MarcoPuertaSillar = "marco_puerta_sillar";
    public const string MarcoPuertaTroncos = "marco_puerta_troncos";
    public const string MarcoVentanaPiedra = "marco_ventana_piedra";
    public const string MarcoVentanaLadrillo = "marco_ventana_ladrillo";
    public const string MarcoVentanaAdobe = "marco_ventana_adobe";
    public const string MarcoVentanaSillar = "marco_ventana_sillar";
    public const string MarcoVentanaTroncos = "marco_ventana_troncos";
    /// <summary>
    /// Los marcos (2b): la pared de su material con el hueco de una puerta
    /// (cols 1–2, filas 0–2) o de una ventana con vidrio (cols 1–2, filas
    /// 1–2), por tipo.
    /// </summary>
    public static readonly DartMap<string, (bool Door, string Wall)> Frames = new DartMap<string, (bool Door, string Wall)>
    {
        { MarcoPuertaPiedra, (Door: true, Wall: ParedPiedra) },
        { MarcoPuertaLadrillo, (Door: true, Wall: ParedLadrillo) },
        { MarcoPuertaAdobe, (Door: true, Wall: ParedAdobe) },
        { MarcoPuertaSillar, (Door: true, Wall: ParedSillar) },
        { MarcoPuertaTroncos, (Door: true, Wall: ParedTroncos) },
        { MarcoVentanaPiedra, (Door: false, Wall: ParedPiedra) },
        { MarcoVentanaLadrillo, (Door: false, Wall: ParedLadrillo) },
        { MarcoVentanaAdobe, (Door: false, Wall: ParedAdobe) },
        { MarcoVentanaSillar, (Door: false, Wall: ParedSillar) },
        { MarcoVentanaTroncos, (Door: false, Wall: ParedTroncos) },
    };
    /// <summary>
    /// Las esquinas de techo (2b): exterior (limatesa) o interior
    /// (limahoya), de 45° o de 26°, de tejas o de tablas.
    /// </summary>
    public static readonly DartMap<string, (bool Outer, bool Steep, bool Tiles)> RoofCorners = new DartMap<string, (bool Outer, bool Steep, bool Tiles)>
    {
        { EsquinaExtTablas, (Outer: true, Steep: false, Tiles: false) },
        { EsquinaExtTejas, (Outer: true, Steep: false, Tiles: true) },
        { EsquinaIntTablas, (Outer: false, Steep: false, Tiles: false) },
        { EsquinaIntTejas, (Outer: false, Steep: false, Tiles: true) },
        { EsquinaExt45Tablas, (Outer: true, Steep: true, Tiles: false) },
        { EsquinaExt45Tejas, (Outer: true, Steep: true, Tiles: true) },
        { EsquinaInt45Tablas, (Outer: false, Steep: true, Tiles: false) },
        { EsquinaInt45Tejas, (Outer: false, Steep: true, Tiles: true) },
    };
    // Etapa 2 (`construccion_v3.md` §2.1): faldones de 45°, cumbreras (la
    // celda del medio de un techo de fondo impar) y el hastial de 45°.
    public const string Faldon45Tablas = "faldon45_tablas";
    public const string Faldon45Tejas = "faldon45_tejas";
    public const string Faldon45Paja = "faldon45_paja";
    public const string CumbreraTablas = "cumbrera_tablas";
    public const string CumbreraTejas = "cumbrera_tejas";
    public const string Cumbrera45Tablas = "cumbrera45_tablas";
    public const string Cumbrera45Tejas = "cumbrera45_tejas";
    public const string Hastial45 = "hastial45_madera";
    public const string Hastial45Ladrillo = "hastial45_ladrillo";
    /// <summary>El hastial de la celda de la cumbrera: pared con un pico al medio.</summary>
    public const string HastialCumbrera45 = "hastial_cumbrera45";
    public const string ParedDiagonal = "pared_diagonal";
    public const string ParedDiagonalPiedra = "pared_diagonal_piedra";
    /// <summary>Los faldones de 45° (suben un nivel por celda, más el alero).</summary>
    public static readonly DartSet<string> SteepRoofs = DartSet<string>.Of(new string[] { Faldon45Tablas, Faldon45Tejas, Faldon45Paja });
    public static readonly DartList<PieceDef> All = DartList<PieceDef>.Unmodifiable(new PieceDef[]
    {
        new PieceDef(Suelo, "Suelo de madera", Snap.Cell, new DartMap<string, long> { { "madera", 2L } }, height: 0.04, solid: false),
        new PieceDef(Pared, "Pared de madera", Snap.Edge, new DartMap<string, long> { { "madera", 2L }, { "palo", 1L } }),
        new PieceDef(Ventana, "Ventana", Snap.Edge, new DartMap<string, long> { { "madera", 2L }, { "palo", 2L } }),
        new PieceDef(Puerta, "Puerta", Snap.Edge, new DartMap<string, long> { { "madera", 3L }, { "cuerda", 1L } }, use: PieceUse.Door),
        new PieceDef(Techo, "Techo de paja", Snap.Cell, new DartMap<string, long> { { "fibra", 3L }, { "palo", 2L } }, layer: CellLayer.Roof, height: 0.3, solid: false),
        new PieceDef(Cerca, "Cerca", Snap.Edge, new DartMap<string, long> { { "palo", 3L }, { "fibra", 1L } }, height: 0.2),
        new PieceDef(Mesa, "Mesa de trabajo", Snap.Free, new DartMap<string, long> { { "madera", 6L }, { "piedra", 2L }, { "cuerda", 2L } }, radius: 0.14, height: 0.16, use: PieceUse.Workbench),
        new PieceDef(Cofre, "Cofre", Snap.Free, new DartMap<string, long> { { "madera", 5L }, { "cuerda", 1L } }, radius: 0.1, height: 0.12, use: PieceUse.Chest),
        new PieceDef(Maceta, "Maceta", Snap.Free, new DartMap<string, long> { { "piedra", 2L }, { "fibra", 1L } }, radius: 0.06, height: 0.08, use: PieceUse.Pot, solid: false),
        new PieceDef(Farol, "Farol", Snap.Free, new DartMap<string, long> { { "palo", 2L }, { "resina", 1L }, { "fibra", 1L } }, radius: 0.05, height: 0.32, use: PieceUse.Lantern, solid: false),
        new PieceDef(Establo, "Establo", Snap.Vertex, new DartMap<string, long> { { "madera", 12L }, { "fibra", 8L }, { "cuerda", 3L } }, radius: 0.9, height: 0.85, use: PieceUse.Stable),
        new PieceDef(Nido, "Nido incubador", Snap.Free, new DartMap<string, long> { { "hoja", 6L }, { "fibra", 4L }, { "palo", 2L } }, radius: 0.1, height: 0.08, use: PieceUse.Nest, solid: false),
        new PieceDef(Altar, "Altar de carreras", Snap.Free, new DartMap<string, long> { { "piedra", 6L }, { "madera", 2L } }, radius: 0.15, height: 0.36, use: PieceUse.Altar),
        new PieceDef(SueloPiedra, "Suelo de piedra", Snap.Cell, new DartMap<string, long> { { "piedra", 3L } }, stone: true, height: 0.04, solid: false),
        new PieceDef(ParedPiedra, "Pared de piedra", Snap.Edge, new DartMap<string, long> { { "piedra", 4L } }, stone: true),
        new PieceDef(Hastial, "Hastial de madera", Snap.Edge, new DartMap<string, long> { { "madera", 2L }, { "palo", 2L } }, height: 0.64),
        new PieceDef(Corral, "Corral", Snap.Vertex, new DartMap<string, long> { { "madera", 4L }, { "palo", 12L }, { "fibra", 4L } }, radius: 0.9, height: 0.22, use: PieceUse.Pen),
        new PieceDef(SueloSillar, "Suelo de sillar", Snap.Cell, new DartMap<string, long> { { "sillar", 2L } }, height: 0.04, solid: false, categoryOverride: PieceCategory.Floors),
        new PieceDef(SueloLadrillo, "Suelo de ladrillo", Snap.Cell, new DartMap<string, long> { { "ladrillo", 3L } }, height: 0.04, solid: false, categoryOverride: PieceCategory.Floors),
        new PieceDef(BloquePiedra, "Bloque de piedra", Snap.Cell, new DartMap<string, long> { { "piedra", 3L } }, categoryOverride: PieceCategory.Blocks, walkOverride: WalkShape.Block, layer: CellLayer.Block),
        new PieceDef(BloqueSillar, "Bloque de sillar", Snap.Cell, new DartMap<string, long> { { "sillar", 2L } }, categoryOverride: PieceCategory.Blocks, walkOverride: WalkShape.Block, layer: CellLayer.Block),
        new PieceDef(BloqueLadrillo, "Bloque de ladrillo", Snap.Cell, new DartMap<string, long> { { "ladrillo", 4L } }, categoryOverride: PieceCategory.Blocks, walkOverride: WalkShape.Block, layer: CellLayer.Block),
        new PieceDef(BloqueAdobe, "Bloque de adobe", Snap.Cell, new DartMap<string, long> { { "adobe", 2L } }, categoryOverride: PieceCategory.Blocks, walkOverride: WalkShape.Block, layer: CellLayer.Block),
        new PieceDef(BloqueTierra, "Bloque de tierra con pasto", Snap.Cell, new DartMap<string, long> { { "tierra", 3L } }, categoryOverride: PieceCategory.Blocks, walkOverride: WalkShape.Block, layer: CellLayer.Block),
        new PieceDef(MedioMadera, "Medio bloque de madera", Snap.Cell, new DartMap<string, long> { { "madera", 2L } }, height: 0.21, categoryOverride: PieceCategory.Blocks, walkOverride: WalkShape.HalfBlock, layer: CellLayer.Block),
        new PieceDef(MedioSillar, "Medio bloque de sillar", Snap.Cell, new DartMap<string, long> { { "sillar", 1L } }, height: 0.21, categoryOverride: PieceCategory.Blocks, walkOverride: WalkShape.HalfBlock, layer: CellLayer.Block),
        new PieceDef(ParedSillar, "Pared de sillar", Snap.Edge, new DartMap<string, long> { { "sillar", 3L } }, categoryOverride: PieceCategory.Walls),
        new PieceDef(ParedLadrillo, "Pared de ladrillo", Snap.Edge, new DartMap<string, long> { { "ladrillo", 4L } }, categoryOverride: PieceCategory.Walls),
        new PieceDef(ParedAdobe, "Pared de adobe", Snap.Edge, new DartMap<string, long> { { "adobe", 3L } }, categoryOverride: PieceCategory.Walls),
        new PieceDef(MediaPared, "Media pared de madera", Snap.Edge, new DartMap<string, long> { { "madera", 1L }, { "palo", 1L } }, height: 0.21, categoryOverride: PieceCategory.Walls),
        new PieceDef(MediaParedSillar, "Media pared de sillar", Snap.Edge, new DartMap<string, long> { { "sillar", 2L } }, height: 0.21, categoryOverride: PieceCategory.Walls),
        new PieceDef(HastialLadrillo, "Hastial de ladrillo", Snap.Edge, new DartMap<string, long> { { "ladrillo", 3L } }, height: 0.64, categoryOverride: PieceCategory.Walls),
        new PieceDef(VentanaSillar, "Ventana de sillar con vidrio", Snap.Edge, new DartMap<string, long> { { "sillar", 2L }, { "vidrio", 1L } }, categoryOverride: PieceCategory.Openings),
        new PieceDef(VentanaLadrillo, "Ventana de ladrillo con vidrio", Snap.Edge, new DartMap<string, long> { { "ladrillo", 3L }, { "vidrio", 1L } }, categoryOverride: PieceCategory.Openings),
        new PieceDef(VentanaRedonda, "Ventana redonda", Snap.Edge, new DartMap<string, long> { { "adobe", 2L }, { "madera", 1L } }, categoryOverride: PieceCategory.Openings),
        new PieceDef(PuertaRedonda, "Puerta redonda", Snap.Edge, new DartMap<string, long> { { "madera", 4L }, { "palo", 2L } }, categoryOverride: PieceCategory.Openings, use: PieceUse.Door),
        new PieceDef(Arco, "Arco de sillar", Snap.Edge, new DartMap<string, long> { { "sillar", 3L } }, categoryOverride: PieceCategory.Openings),
        new PieceDef(TechoTejas, "Techo de tejas", Snap.Cell, new DartMap<string, long> { { "teja", 3L }, { "palo", 2L } }, layer: CellLayer.Roof, height: 0.3, solid: false, categoryOverride: PieceCategory.Roofs, walkOverride: WalkShape.Roof),
        new PieceDef(TechoTablas, "Techo de tablas", Snap.Cell, new DartMap<string, long> { { "madera", 2L }, { "palo", 1L } }, layer: CellLayer.Roof, height: 0.3, solid: false, categoryOverride: PieceCategory.Roofs, walkOverride: WalkShape.Roof),
        new PieceDef(Loma, "Loma de pasto", Snap.Cell, new DartMap<string, long> { { "tierra", 3L }, { "adobe", 1L } }, layer: CellLayer.Roof, height: 0.3, solid: false, categoryOverride: PieceCategory.Roofs, walkOverride: WalkShape.Roof),
        new PieceDef(Escalera, "Escalera de madera", Snap.Cell, new DartMap<string, long> { { "madera", 3L } }, layer: CellLayer.Stair, solid: false, categoryOverride: PieceCategory.Stairs, walkOverride: WalkShape.Stair, watertightOverride: false),
        new PieceDef(EscaleraSillar, "Escalera de sillar", Snap.Cell, new DartMap<string, long> { { "sillar", 3L } }, layer: CellLayer.Stair, solid: false, categoryOverride: PieceCategory.Stairs, walkOverride: WalkShape.Stair, watertightOverride: false),
        new PieceDef(EscaleraMano, "Escalera de mano", Snap.Edge, new DartMap<string, long> { { "palo", 4L }, { "cuerda", 1L } }, categoryOverride: PieceCategory.Stairs, walkOverride: WalkShape.Ladder, watertightOverride: false),
        new PieceDef(VallaTablas, "Valla de tablas", Snap.Edge, new DartMap<string, long> { { "madera", 2L } }, height: 0.24, categoryOverride: PieceCategory.Fences),
        new PieceDef(Baranda, "Baranda", Snap.Edge, new DartMap<string, long> { { "palo", 3L } }, height: 0.2, categoryOverride: PieceCategory.Fences),
        new PieceDef(MuroBajo, "Muro bajo de piedra", Snap.Edge, new DartMap<string, long> { { "piedra", 3L } }, height: 0.18, categoryOverride: PieceCategory.Fences, watertightOverride: true),
        new PieceDef(Poste, "Poste de madera", Snap.Vertex, new DartMap<string, long> { { "palo", 2L } }, radius: 0.03, categoryOverride: PieceCategory.Fences),
        new PieceDef(Columna, "Columna de sillar", Snap.Vertex, new DartMap<string, long> { { "sillar", 2L } }, radius: 0.06, categoryOverride: PieceCategory.Fences),
        new PieceDef(CaminoTierra, "Camino de tierra", Snap.Cell, new DartMap<string, long> { { "tierra", 1L } }, layer: CellLayer.Path, height: 0.03, solid: false, categoryOverride: PieceCategory.Paths),
        new PieceDef(CaminoGrava, "Camino de grava", Snap.Cell, new DartMap<string, long> { { "grava", 1L } }, layer: CellLayer.Path, height: 0.03, solid: false, categoryOverride: PieceCategory.Paths),
        new PieceDef(Adoquines, "Adoquines", Snap.Cell, new DartMap<string, long> { { "piedra", 1L } }, layer: CellLayer.Path, height: 0.03, solid: false, categoryOverride: PieceCategory.Paths),
        new PieceDef(Losas, "Losas de sillar", Snap.Cell, new DartMap<string, long> { { "sillar", 1L } }, layer: CellLayer.Path, height: 0.03, solid: false, categoryOverride: PieceCategory.Paths),
        new PieceDef(CaminoLadrillo, "Camino de ladrillo", Snap.Cell, new DartMap<string, long> { { "ladrillo", 1L } }, layer: CellLayer.Path, height: 0.03, solid: false, categoryOverride: PieceCategory.Paths),
        new PieceDef(Concreto, "Concreto", Snap.Cell, new DartMap<string, long> { { "cemento", 1L } }, layer: CellLayer.Path, height: 0.03, solid: false, categoryOverride: PieceCategory.Paths),
        new PieceDef(Horno, "Horno", Snap.Free, new DartMap<string, long> { { "piedra", 8L }, { "arcilla", 4L } }, radius: 0.12, height: 0.3, use: PieceUse.Kiln, categoryOverride: PieceCategory.Furniture),
        new PieceDef(MesaCantero, "Mesa de cantero", Snap.Free, new DartMap<string, long> { { "piedra", 6L }, { "madera", 2L } }, radius: 0.13, height: 0.16, use: PieceUse.Mason, categoryOverride: PieceCategory.Furniture),
        new PieceDef(Banco, "Banco", Snap.Free, new DartMap<string, long> { { "madera", 2L }, { "palo", 1L } }, radius: 0.1, height: 0.08, categoryOverride: PieceCategory.Furniture),
        new PieceDef(MesaComer, "Mesa", Snap.Free, new DartMap<string, long> { { "madera", 3L } }, radius: 0.1, height: 0.12, categoryOverride: PieceCategory.Furniture),
        new PieceDef(Telar, "Telar", Snap.Free, new DartMap<string, long> { { "madera", 6L }, { "palo", 4L }, { "cuerda", 3L } }, radius: 0.12, height: 0.22, use: PieceUse.Loom, categoryOverride: PieceCategory.Furniture),
        new PieceDef(Yunque, "Yunque", Snap.Free, new DartMap<string, long> { { "piedra", 6L }, { "lingote_cobre", 2L }, { "madera", 2L } }, radius: 0.1, height: 0.12, use: PieceUse.Anvil, categoryOverride: PieceCategory.Furniture),
        new PieceDef(Lenera, "Leñera", Snap.Free, new DartMap<string, long> { { "madera", 4L }, { "palo", 4L }, { "piedra", 2L } }, radius: 0.12, height: 0.1, use: PieceUse.Woodpile, categoryOverride: PieceCategory.Furniture),
        new PieceDef(FarolCobre, "Farol de cobre", Snap.Free, new DartMap<string, long> { { "lingote_cobre", 1L }, { "vidrio", 1L }, { "resina", 1L } }, radius: 0.05, height: 0.34, use: PieceUse.Lantern, solid: false, categoryOverride: PieceCategory.Furniture),
        new PieceDef(VeletaCobre, "Veleta de cobre", Snap.Free, new DartMap<string, long> { { "lingote_cobre", 2L }, { "palo", 2L } }, radius: 0.05, height: 0.46, solid: false, categoryOverride: PieceCategory.Furniture),
        new PieceDef(PilarPiedra, "Pilar de piedra", Snap.Vertex, new DartMap<string, long> { { "piedra", 3L } }, radius: 0.06, categoryOverride: PieceCategory.Foundations),
        new PieceDef(CimientoPiedra, "Cimiento de piedra", Snap.Cell, new DartMap<string, long> { { "piedra", 3L } }, categoryOverride: PieceCategory.Foundations, walkOverride: WalkShape.Block, layer: CellLayer.Block),
        new PieceDef(ZocaloPiedra, "Zócalo de piedra", Snap.Edge, new DartMap<string, long> { { "piedra", 4L } }, categoryOverride: PieceCategory.Foundations, watertightOverride: true),
        new PieceDef(VigaMadera, "Viga de madera", Snap.Edge, new DartMap<string, long> { { "madera", 1L } }, height: 0.05, solid: false, categoryOverride: PieceCategory.Foundations),
        new PieceDef(Faldon45Tablas, "Faldón de tablas a 45°", Snap.Cell, new DartMap<string, long> { { "madera", 2L }, { "palo", 1L } }, layer: CellLayer.Roof, height: 0.5, solid: false, categoryOverride: PieceCategory.Roofs, walkOverride: WalkShape.Roof45),
        new PieceDef(Faldon45Tejas, "Faldón de tejas a 45°", Snap.Cell, new DartMap<string, long> { { "teja", 3L }, { "palo", 2L } }, layer: CellLayer.Roof, height: 0.5, solid: false, categoryOverride: PieceCategory.Roofs, walkOverride: WalkShape.Roof45),
        new PieceDef(Faldon45Paja, "Faldón de paja a 45°", Snap.Cell, new DartMap<string, long> { { "fibra", 3L }, { "palo", 2L } }, layer: CellLayer.Roof, height: 0.5, solid: false, categoryOverride: PieceCategory.Roofs, walkOverride: WalkShape.Roof45),
        new PieceDef(CumbreraTablas, "Cumbrera de tablas", Snap.Cell, new DartMap<string, long> { { "madera", 2L }, { "palo", 1L } }, layer: CellLayer.Roof, height: 0.4, solid: false, categoryOverride: PieceCategory.Roofs, walkOverride: WalkShape.None),
        new PieceDef(CumbreraTejas, "Cumbrera de tejas", Snap.Cell, new DartMap<string, long> { { "teja", 3L }, { "palo", 1L } }, layer: CellLayer.Roof, height: 0.4, solid: false, categoryOverride: PieceCategory.Roofs, walkOverride: WalkShape.None),
        new PieceDef(Cumbrera45Tablas, "Cumbrera de tablas a 45°", Snap.Cell, new DartMap<string, long> { { "madera", 2L }, { "palo", 1L } }, layer: CellLayer.Roof, height: 0.7, solid: false, categoryOverride: PieceCategory.Roofs, walkOverride: WalkShape.None),
        new PieceDef(Cumbrera45Tejas, "Cumbrera de tejas a 45°", Snap.Cell, new DartMap<string, long> { { "teja", 3L }, { "palo", 1L } }, layer: CellLayer.Roof, height: 0.7, solid: false, categoryOverride: PieceCategory.Roofs, walkOverride: WalkShape.None),
        new PieceDef(Hastial45, "Hastial de madera a 45°", Snap.Edge, new DartMap<string, long> { { "madera", 3L }, { "palo", 2L } }, height: 0.84, categoryOverride: PieceCategory.Walls),
        new PieceDef(Hastial45Ladrillo, "Hastial de ladrillo a 45°", Snap.Edge, new DartMap<string, long> { { "ladrillo", 5L } }, height: 0.84, categoryOverride: PieceCategory.Walls),
        new PieceDef(HastialCumbrera45, "Hastial de cumbrera a 45°", Snap.Edge, new DartMap<string, long> { { "madera", 4L }, { "palo", 2L } }, height: 1.04, categoryOverride: PieceCategory.Walls),
        new PieceDef(ParedDiagonal, "Pared diagonal de madera", Snap.Cell, new DartMap<string, long> { { "madera", 3L }, { "palo", 1L } }, layer: CellLayer.Diagonal, categoryOverride: PieceCategory.Walls),
        new PieceDef(ParedDiagonalPiedra, "Pared diagonal de piedra", Snap.Cell, new DartMap<string, long> { { "piedra", 6L } }, layer: CellLayer.Diagonal, categoryOverride: PieceCategory.Walls),
        new PieceDef(EsquinaExtTablas, "Esquina exterior de tablas", Snap.Cell, new DartMap<string, long> { { "madera", 2L }, { "palo", 1L } }, layer: CellLayer.Roof, height: 0.3, solid: false, categoryOverride: PieceCategory.Roofs, walkOverride: WalkShape.RoofOut),
        new PieceDef(EsquinaExtTejas, "Esquina exterior de tejas", Snap.Cell, new DartMap<string, long> { { "teja", 3L }, { "palo", 2L } }, layer: CellLayer.Roof, height: 0.3, solid: false, categoryOverride: PieceCategory.Roofs, walkOverride: WalkShape.RoofOut),
        new PieceDef(EsquinaIntTablas, "Esquina interior de tablas", Snap.Cell, new DartMap<string, long> { { "madera", 2L }, { "palo", 1L } }, layer: CellLayer.Roof, height: 0.3, solid: false, categoryOverride: PieceCategory.Roofs, walkOverride: WalkShape.RoofIn),
        new PieceDef(EsquinaIntTejas, "Esquina interior de tejas", Snap.Cell, new DartMap<string, long> { { "teja", 3L }, { "palo", 2L } }, layer: CellLayer.Roof, height: 0.3, solid: false, categoryOverride: PieceCategory.Roofs, walkOverride: WalkShape.RoofIn),
        new PieceDef(EsquinaExt45Tablas, "Esquina exterior de tablas a 45°", Snap.Cell, new DartMap<string, long> { { "madera", 2L }, { "palo", 1L } }, layer: CellLayer.Roof, height: 0.5, solid: false, categoryOverride: PieceCategory.Roofs, walkOverride: WalkShape.RoofOut45),
        new PieceDef(EsquinaExt45Tejas, "Esquina exterior de tejas a 45°", Snap.Cell, new DartMap<string, long> { { "teja", 3L }, { "palo", 2L } }, layer: CellLayer.Roof, height: 0.5, solid: false, categoryOverride: PieceCategory.Roofs, walkOverride: WalkShape.RoofOut45),
        new PieceDef(EsquinaInt45Tablas, "Esquina interior de tablas a 45°", Snap.Cell, new DartMap<string, long> { { "madera", 2L }, { "palo", 1L } }, layer: CellLayer.Roof, height: 0.5, solid: false, categoryOverride: PieceCategory.Roofs, walkOverride: WalkShape.RoofIn45),
        new PieceDef(EsquinaInt45Tejas, "Esquina interior de tejas a 45°", Snap.Cell, new DartMap<string, long> { { "teja", 3L }, { "palo", 2L } }, layer: CellLayer.Roof, height: 0.5, solid: false, categoryOverride: PieceCategory.Roofs, walkOverride: WalkShape.RoofIn45),
        new PieceDef(VigaDiagonal, "Viga diagonal", Snap.Edge, new DartMap<string, long> { { "madera", 1L } }, height: 0.24, solid: false, categoryOverride: PieceCategory.Foundations),
        new PieceDef(VigaDiagonal45, "Viga diagonal a 45°", Snap.Edge, new DartMap<string, long> { { "madera", 1L } }, height: 0.47, solid: false, categoryOverride: PieceCategory.Foundations),
        new PieceDef(ParedTroncos, "Pared de troncos", Snap.Edge, new DartMap<string, long> { { "madera", 4L } }, categoryOverride: PieceCategory.Walls),
        new PieceDef(MediaParedTroncos, "Media pared de troncos", Snap.Edge, new DartMap<string, long> { { "madera", 2L } }, height: 0.21, categoryOverride: PieceCategory.Walls),
        new PieceDef(HastialTroncos, "Hastial de troncos", Snap.Edge, new DartMap<string, long> { { "madera", 5L } }, height: 0.64, categoryOverride: PieceCategory.Walls),
        new PieceDef(PosteTroncos, "Poste de tronco", Snap.Vertex, new DartMap<string, long> { { "madera", 2L } }, radius: 0.045, categoryOverride: PieceCategory.Foundations),
        new PieceDef(TechoPasto, "Techo de pasto", Snap.Cell, new DartMap<string, long> { { "madera", 1L }, { "tierra", 2L } }, height: 0.07, solid: false, categoryOverride: PieceCategory.Roofs),
        new PieceDef(LomaEsquina, "Esquina de loma", Snap.Cell, new DartMap<string, long> { { "tierra", 3L }, { "adobe", 1L } }, layer: CellLayer.Roof, height: 0.3, solid: false, categoryOverride: PieceCategory.Roofs, walkOverride: WalkShape.Roof),
        new PieceDef(PiloteTronco, "Pilote de tronco", Snap.Vertex, new DartMap<string, long> { { "madera", 2L } }, radius: 0.066, categoryOverride: PieceCategory.Foundations),
        new PieceDef(VigaTroncos, "Viga de tronco", Snap.Edge, new DartMap<string, long> { { "madera", 2L } }, height: 0.06, solid: false, categoryOverride: PieceCategory.Foundations),
        new PieceDef(HastialSillar, "Hastial de sillar", Snap.Edge, new DartMap<string, long> { { "sillar", 3L } }, height: 0.64, categoryOverride: PieceCategory.Walls),
        new PieceDef(MediaParedAdobe, "Media pared de adobe", Snap.Edge, new DartMap<string, long> { { "adobe", 1L } }, height: 0.21, categoryOverride: PieceCategory.Walls),
        new PieceDef(HastialAdobe, "Hastial de adobe", Snap.Edge, new DartMap<string, long> { { "adobe", 3L } }, height: 0.64, categoryOverride: PieceCategory.Walls),
        new PieceDef(MarcoPuertaPiedra, "Marco de puerta de piedra", Snap.Edge, new DartMap<string, long> { { "piedra", 3L }, { "madera", 3L }, { "cuerda", 1L } }, categoryOverride: PieceCategory.Openings, use: PieceUse.Door),
        new PieceDef(MarcoPuertaLadrillo, "Marco de puerta de ladrillo", Snap.Edge, new DartMap<string, long> { { "ladrillo", 3L }, { "madera", 3L }, { "cuerda", 1L } }, categoryOverride: PieceCategory.Openings, use: PieceUse.Door),
        new PieceDef(MarcoPuertaAdobe, "Marco de puerta de adobe", Snap.Edge, new DartMap<string, long> { { "adobe", 2L }, { "madera", 3L }, { "cuerda", 1L } }, categoryOverride: PieceCategory.Openings, use: PieceUse.Door),
        new PieceDef(MarcoPuertaSillar, "Marco de puerta de sillar", Snap.Edge, new DartMap<string, long> { { "sillar", 2L }, { "madera", 3L }, { "cuerda", 1L } }, categoryOverride: PieceCategory.Openings, use: PieceUse.Door),
        new PieceDef(MarcoPuertaTroncos, "Marco de puerta de troncos", Snap.Edge, new DartMap<string, long> { { "madera", 6L }, { "cuerda", 1L } }, categoryOverride: PieceCategory.Openings, use: PieceUse.Door),
        new PieceDef(MarcoVentanaPiedra, "Marco de ventana de piedra", Snap.Edge, new DartMap<string, long> { { "piedra", 3L }, { "vidrio", 1L } }, categoryOverride: PieceCategory.Openings),
        new PieceDef(MarcoVentanaLadrillo, "Marco de ventana de ladrillo", Snap.Edge, new DartMap<string, long> { { "ladrillo", 3L }, { "vidrio", 1L } }, categoryOverride: PieceCategory.Openings),
        new PieceDef(MarcoVentanaAdobe, "Marco de ventana de adobe", Snap.Edge, new DartMap<string, long> { { "adobe", 2L }, { "vidrio", 1L } }, categoryOverride: PieceCategory.Openings),
        new PieceDef(MarcoVentanaSillar, "Marco de ventana de sillar", Snap.Edge, new DartMap<string, long> { { "sillar", 2L }, { "vidrio", 1L } }, categoryOverride: PieceCategory.Openings),
        new PieceDef(MarcoVentanaTroncos, "Marco de ventana de troncos", Snap.Edge, new DartMap<string, long> { { "madera", 3L }, { "vidrio", 1L } }, categoryOverride: PieceCategory.Openings),
        new PieceDef(BalsaTroncos, "Troncos de balsa", Snap.Cell, new DartMap<string, long> { { "madera", 2L }, { "fibra", 2L } }, height: 0.03, categoryOverride: PieceCategory.Raft, walkOverride: WalkShape.Slab, watertightOverride: false),
        new PieceDef(MastilVela, "Mástil con vela", Snap.Free, new DartMap<string, long> { { "madera", 4L }, { "cuerda", 2L }, { "fibra", 10L } }, radius: 0.05, height: 1.4, categoryOverride: PieceCategory.Raft),
        new PieceDef(Espadilla, "Espadilla", Snap.Free, new DartMap<string, long> { { "madera", 2L }, { "palo", 2L } }, radius: 0.05, height: 0.18, use: PieceUse.Oar, solid: false, categoryOverride: PieceCategory.Raft),
        new PieceDef(Caldera, "Caldera", Snap.Free, new DartMap<string, long> { { "piedra", 12L }, { "lingote_cobre", 2L } }, radius: 0.3, height: 0.98, categoryOverride: PieceCategory.Energy),
        new PieceDef(Molino, "Molino de viento", Snap.Free, new DartMap<string, long> { { "madera", 14L }, { "piedra", 8L }, { "tela", 4L }, { "lingote_cobre", 2L } }, radius: 0.34, height: 2.3, categoryOverride: PieceCategory.Energy),
        new PieceDef(RuedaAgua, "Rueda de agua", Snap.Free, new DartMap<string, long> { { "madera", 14L }, { "cuerda", 2L }, { "lingote_cobre", 2L } }, radius: 0.3, height: 0.86, categoryOverride: PieceCategory.Energy),
        new PieceDef(PosteHilo, "Poste de hilo", Snap.Free, new DartMap<string, long> { { "madera", 2L }, { "lingote_cobre", 1L } }, radius: 0.05, height: 1.52, categoryOverride: PieceCategory.Energy),
        new PieceDef(PosteHierro, "Poste de hierro", Snap.Free, new DartMap<string, long> { { "lingote_hierro", 3L }, { "lingote_cobre", 1L } }, radius: 0.07, height: 2.42, categoryOverride: PieceCategory.Energy),
        new PieceDef(Taladro, "Taladro", Snap.Free, new DartMap<string, long> { { "madera", 6L }, { "lingote_hierro", 3L }, { "lingote_cobre", 2L } }, radius: 0.26, height: 0.92, categoryOverride: PieceCategory.Energy),
        new PieceDef(Rodillo, "Rodillo", Snap.Free, new DartMap<string, long> { { "madera", 2L } }, radius: 0.17, height: 0.43, categoryOverride: PieceCategory.Energy),
        new PieceDef(CorazonTorre, "Corazón de la torre", Snap.Free, new DartMap<string, long>(), radius: 0.3, height: 1.0, categoryOverride: PieceCategory.Energy),
    });
    public static readonly DartMap<string, PieceDef> _byId = D.Build(new DartMap<string, PieceDef>(), l24_ =>
    {
        foreach (var p in All)
        {
            l24_[p.Id] = p;
        }
    });

    /// <summary>Las cumbreras: [steep] si son de 45°.</summary>
    public static bool IsRidge(string id)
    {
        return (id == CumbreraTablas) || (id == CumbreraTejas) || (id == Cumbrera45Tablas) || (id == Cumbrera45Tejas);
    }

    public static PieceDef Of(string id)
    {
        return _byId[id];
    }

    /// <summary>¿La puede poner el jugador? Los corazones los pone el mundo.</summary>
    public static bool Placeable(string id)
    {
        return id != CorazonTorre;
    }

    /// <summary>Las piezas de una pestaña del catálogo, en orden.</summary>
    public static DartList<PieceDef> InCategory(PieceCategory c)
    {
        return D.Build(new DartList<PieceDef>(), l25_ =>
        {
            foreach (var p in All)
            {
                if ((p.Category == c) && Placeable(p.Id))
                {
                    l25_.Add(p);
                }
            }
            if (c == PieceCategory.Stations) l25_.Sort((a, b) => PieceGuide.Rank(a.Id).CompareTo(PieceGuide.Rank(b.Id)));
        });
    }

    /// <summary>Índice estable del tipo (su malla en la capa instanciada).</summary>
    public static long IndexOf(string id)
    {
        return All.IndexWhere((PieceDef p) => p.Id == id);
    }
}
