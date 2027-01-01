// Traducido de features/combat/domain/combat_items.dart.
#nullable disable
namespace Worldloom.Features.Combat.Domain;


/// <summary>
/// Objetos y recetas del combate (`combate.md` §5.1 y §6): armas, flechas,
/// armaduras y complementos. Los catálogos de la fase 3 los suman
/// (`Items.all`, `Recipes.all`). Armaduras y complementos son de casilla
/// única (`ItemKind.tool`): se seleccionan en la barra y el clic se los
/// pone (§6).
/// </summary>
public static partial class CombatItems
{
    // Armas (§6.3).
    public const string Espada = "espada";
    /// <summary>Espada y escudo, y mandoble (§17.2).</summary>
    public const string EspadaEscudo = "espada_escudo";
    public const string Mandoble = "mandoble";
    public const string Lanza = "lanza";
    public const string Maza = "maza";
    public const string Arco = "arco";
    /// <summary>Los arcos de tier (§5.0.2, `BowTiers`): el rústico es [arco].</summary>
    public const string ArcoCobre = "arco_cobre";
    public const string ArcoHierro = "arco_hierro";
    public const string Flecha = "flecha";
    /// <summary>Bastón y varita: la mano de hechizos (§17.4).</summary>
    public const string Baston = "baston";
    public const string Varita = "varita";
    /// <summary>Los pergaminos de §17.5 (`pergamino_&lt;id del hechizo&gt;`).</summary>
    public static readonly DartList<string> Scrolls = DartList<string>.Unmodifiable(new string[]
    {
        "pergamino_impulso",
        "pergamino_paso_fugaz",
        "pergamino_caida_lenta",
        "pergamino_curar",
        "pergamino_aura",
        "pergamino_sanar",
        "pergamino_vigor",
        "pergamino_fuego",
        "pergamino_hielo",
        "pergamino_rayo",
        "pergamino_tierra",
        "pergamino_agua",
        "pergamino_barrera",
        "pergamino_soplo",
    });
    /// <summary>Lo que deja a veces una victoria (§8.5); la pluma es de la fase 8.</summary>
    public const string Escama = "escama";
    public const string Pluma = "pluma";
    // Armaduras (§6.1).
    public const string PetoCorteza = "peto_corteza";
    public const string CotaCuero = "cota_cuero";
    public const string CotaEscamas = "cota_escamas";
    public const string MantoPlumas = "manto_plumas";
    // Complementos (§6.2).
    public const string Colmillo = "colmillo";
    public const string PlumaLigera = "pluma_ligera";
    public const string Brote = "brote";
    public const string Lazo = "lazo";
    public const string OjoHalcon = "ojo_halcon";
    public static readonly DartList<string> Armors = DartList<string>.Unmodifiable(new string[] { PetoCorteza, CotaCuero, CotaEscamas, MantoPlumas });
    public static readonly DartList<string> Trinkets = DartList<string>.Unmodifiable(new string[] { Colmillo, PlumaLigera, Brote, Lazo, OjoHalcon });
    public static readonly DartList<ItemDef> All = DartList<ItemDef>.Unmodifiable(new ItemDef[]
    {
        new ItemDef(Espada, "Espada de madera dura", ItemKind.Tool),
        new ItemDef(EspadaEscudo, "Espada y escudo", ItemKind.Tool),
        new ItemDef(Mandoble, "Mandoble", ItemKind.Tool),
        new ItemDef(Lanza, "Lanza de hueso", ItemKind.Tool),
        new ItemDef(Maza, "Maza de piedra", ItemKind.Tool),
        new ItemDef(Arco, "Arco rústico", ItemKind.Tool),
        new ItemDef(ArcoCobre, "Arco reforzado (cobre)", ItemKind.Tool),
        new ItemDef(ArcoHierro, "Arco compuesto (hierro)", ItemKind.Tool),
        new ItemDef(BowForm.Short, "Arco corto", ItemKind.Tool),
        new ItemDef(BowForm.ShortCopper, "Arco corto de cobre", ItemKind.Tool),
        new ItemDef(BowForm.ShortIron, "Arco corto de hierro", ItemKind.Tool),
        new ItemDef(Flecha, "Flecha", ItemKind.Material),
        new ItemDef(ArrowKind.HeavyId, "Flecha pesada", ItemKind.Material),
        new ItemDef(ArrowKind.FireId, "Flecha de fuego", ItemKind.Material),
        new ItemDef(ArrowKind.WhistleId, "Flecha silbadora", ItemKind.Material),
        new ItemDef(Baston, "Bastón", ItemKind.Tool),
        new ItemDef(Varita, "Varita", ItemKind.Tool),
        new ItemDef("pergamino_impulso", "Pergamino: Impulso", ItemKind.Material, stack: 1L),
        new ItemDef("pergamino_paso_fugaz", "Pergamino: Paso fugaz", ItemKind.Material, stack: 1L),
        new ItemDef("pergamino_caida_lenta", "Pergamino: Caída lenta", ItemKind.Material, stack: 1L),
        new ItemDef("pergamino_curar", "Pergamino: Curar", ItemKind.Material, stack: 1L),
        new ItemDef("pergamino_aura", "Pergamino: Aura escudo", ItemKind.Material, stack: 1L),
        new ItemDef("pergamino_sanar", "Pergamino: Sanar criatura", ItemKind.Material, stack: 1L),
        new ItemDef("pergamino_soplo", "Pergamino: Soplo", ItemKind.Material, stack: 1L),
        new ItemDef("pergamino_vigor", "Pergamino: Vigor", ItemKind.Material, stack: 1L),
        new ItemDef("pergamino_fuego", "Pergamino: Bola de fuego", ItemKind.Material, stack: 1L),
        new ItemDef("pergamino_hielo", "Pergamino: Lanza de hielo", ItemKind.Material, stack: 1L),
        new ItemDef("pergamino_rayo", "Pergamino: Rayo", ItemKind.Material, stack: 1L),
        new ItemDef("pergamino_tierra", "Pergamino: Puño de tierra", ItemKind.Material, stack: 1L),
        new ItemDef("pergamino_agua", "Pergamino: Ola", ItemKind.Material, stack: 1L),
        new ItemDef("pergamino_barrera", "Pergamino: Barrera", ItemKind.Material, stack: 1L),
        new ItemDef(Escama, "Escama", ItemKind.Material),
        new ItemDef(PetoCorteza, "Peto de corteza", ItemKind.Tool),
        new ItemDef(CotaCuero, "Cota de cuero", ItemKind.Tool),
        new ItemDef(CotaEscamas, "Cota de escamas", ItemKind.Tool),
        new ItemDef(MantoPlumas, "Manto de plumas", ItemKind.Tool),
        new ItemDef(Colmillo, "Colmillo", ItemKind.Tool),
        new ItemDef(PlumaLigera, "Pluma ligera", ItemKind.Tool),
        new ItemDef(Brote, "Brote", ItemKind.Tool),
        new ItemDef(Lazo, "Lazo de vínculo", ItemKind.Tool),
        new ItemDef(OjoHalcon, "Ojo de halcón", ItemKind.Tool),
    });
    public static readonly DartList<Recipe> Recipes = DartList<Recipe>.Unmodifiable(new Recipe[]
    {
        new Recipe(result: Espada, ingredients: new DartMap<string, long> { { Items.Madera, 3L }, { Items.Pedernal, 2L }, { Items.Cuerda, 1L } }, learnedBy: DartSet<string>.Of(new string[] { Items.Cuerda }), group: RecipeGroup.Tools, station: StationOfRecipes.Workbench),
        new Recipe(result: EspadaEscudo, ingredients: new DartMap<string, long> { { Espada, 1L }, { Items.Madera, 4L }, { Items.Cuero, 2L } }, learnedBy: DartSet<string>.Of(new string[] { Espada }), group: RecipeGroup.Tools, station: StationOfRecipes.Workbench),
        new Recipe(result: Mandoble, ingredients: new DartMap<string, long> { { Items.Madera, 5L }, { Items.Pedernal, 4L }, { Items.Cuerda, 2L } }, learnedBy: DartSet<string>.Of(new string[] { Items.Cuerda }), group: RecipeGroup.Tools, station: StationOfRecipes.Workbench),
        new Recipe(result: Lanza, ingredients: new DartMap<string, long> { { Items.Palo, 2L }, { Items.Hueso, 2L }, { Items.Cuerda, 1L } }, learnedBy: DartSet<string>.Of(new string[] { Items.Hueso }), group: RecipeGroup.Tools, station: StationOfRecipes.Workbench),
        new Recipe(result: Maza, ingredients: new DartMap<string, long> { { Items.Madera, 2L }, { Items.Piedra, 4L }, { Items.Cuerda, 1L } }, learnedBy: DartSet<string>.Of(new string[] { Items.Cuerda }), group: RecipeGroup.Tools, station: StationOfRecipes.Workbench),
        new Recipe(result: Arco, ingredients: new DartMap<string, long> { { Items.Palo, 3L }, { Items.Cuerda, 3L }, { Items.Resina, 1L } }, learnedBy: DartSet<string>.Of(new string[] { Items.Cuerda }), group: RecipeGroup.Tools, station: StationOfRecipes.Workbench),
        new Recipe(result: ArcoCobre, ingredients: new DartMap<string, long> { { Arco, 1L }, { "lingote_cobre", 2L }, { Items.Cuerda, 1L } }, learnedBy: DartSet<string>.Of(new string[] { "lingote_cobre" }), group: RecipeGroup.Tools, station: StationOfRecipes.Workbench),
        new Recipe(result: ArcoHierro, ingredients: new DartMap<string, long>
        {
            { ArcoCobre, 1L },
            { "lingote_hierro", 2L },
            { Items.Cuerda, 1L },
            { Items.Resina, 1L },
        }, learnedBy: DartSet<string>.Of(new string[] { "lingote_hierro" }), group: RecipeGroup.Tools, station: StationOfRecipes.Workbench),
        new Recipe(result: Baston, ingredients: new DartMap<string, long> { { Items.Palo, 3L }, { Items.Resina, 2L }, { Items.Pedernal, 1L } }, learnedBy: DartSet<string>.Of(new string[] { Items.Resina }), group: RecipeGroup.Tools, station: StationOfRecipes.Workbench),
        new Recipe(result: Varita, ingredients: new DartMap<string, long> { { Items.Palo, 1L }, { Items.Resina, 2L }, { Items.Pluma, 1L } }, learnedBy: DartSet<string>.Of(new string[] { Items.Resina }), group: RecipeGroup.Tools, station: StationOfRecipes.Workbench),
        new Recipe(result: "pergamino_impulso", ingredients: new DartMap<string, long> { { Items.Hoja, 4L }, { Items.Resina, 1L }, { Items.Pluma, 1L } }, learnedBy: DartSet<string>.Of(new string[] { Items.Resina }), group: RecipeGroup.Tools, station: StationOfRecipes.Workbench),
        new Recipe(result: "pergamino_soplo", ingredients: new DartMap<string, long> { { Items.Hoja, 4L }, { Items.Resina, 1L }, { Items.Fibra, 4L } }, learnedBy: DartSet<string>.Of(new string[] { Items.Resina }), group: RecipeGroup.Tools, station: StationOfRecipes.Workbench),
        new Recipe(result: "pergamino_curar", ingredients: new DartMap<string, long> { { Items.Hoja, 4L }, { Items.Resina, 1L }, { Items.Baya, 4L } }, learnedBy: DartSet<string>.Of(new string[] { Items.Resina }), group: RecipeGroup.Tools, station: StationOfRecipes.Workbench),
        new Recipe(result: "pergamino_vigor", ingredients: new DartMap<string, long> { { Items.Hoja, 4L }, { Items.Resina, 1L }, { Items.Baya, 4L } }, learnedBy: DartSet<string>.Of(new string[] { Items.Resina }), group: RecipeGroup.Tools, station: StationOfRecipes.Workbench),
        new Recipe(result: "pergamino_rayo", ingredients: new DartMap<string, long> { { Items.Hoja, 4L }, { Items.Resina, 1L }, { Items.Pluma, 2L } }, learnedBy: DartSet<string>.Of(new string[] { Items.Resina }), group: RecipeGroup.Tools, station: StationOfRecipes.Workbench),
        new Recipe(result: "pergamino_agua", ingredients: new DartMap<string, long> { { Items.Hoja, 4L }, { Items.Resina, 1L }, { Items.Fibra, 2L } }, learnedBy: DartSet<string>.Of(new string[] { Items.Resina }), group: RecipeGroup.Tools, station: StationOfRecipes.Workbench),
        new Recipe(result: Flecha, count: 8L, ingredients: new DartMap<string, long> { { Items.Palo, 1L }, { Items.Pedernal, 1L } }, learnedBy: DartSet<string>.Of(new string[] { Arco, ArcoCobre, ArcoHierro, BowForm.Short, BowForm.ShortCopper, BowForm.ShortIron }), group: RecipeGroup.Tools),
        new Recipe(result: ArrowKind.FireId, count: 4L, ingredients: new DartMap<string, long> { { Flecha, 4L }, { Items.Resina, 1L }, { Items.Fibra, 1L } }, learnedBy: DartSet<string>.Of(new string[] { Flecha }), group: RecipeGroup.Tools),
        new Recipe(result: ArrowKind.WhistleId, count: 4L, ingredients: new DartMap<string, long> { { Items.Palo, 1L }, { Items.Hueso, 1L } }, learnedBy: DartSet<string>.Of(new string[] { Flecha }), group: RecipeGroup.Tools),
        new Recipe(result: ArrowKind.HeavyId, count: 8L, ingredients: new DartMap<string, long> { { Items.Palo, 1L }, { "lingote_hierro", 1L } }, learnedBy: DartSet<string>.Of(new string[] { "lingote_hierro" }), group: RecipeGroup.Tools, station: StationOfRecipes.Workbench),
        new Recipe(result: BowForm.Short, ingredients: new DartMap<string, long> { { Items.Palo, 2L }, { Items.Cuerda, 2L }, { Items.Cuero, 1L } }, learnedBy: DartSet<string>.Of(new string[] { Items.Cuerda }), group: RecipeGroup.Tools, station: StationOfRecipes.Workbench),
        new Recipe(result: BowForm.ShortCopper, ingredients: new DartMap<string, long> { { BowForm.Short, 1L }, { "lingote_cobre", 1L }, { Items.Cuerda, 1L } }, learnedBy: DartSet<string>.Of(new string[] { "lingote_cobre" }), group: RecipeGroup.Tools, station: StationOfRecipes.Workbench),
        new Recipe(result: BowForm.ShortIron, ingredients: new DartMap<string, long> { { BowForm.ShortCopper, 1L }, { "lingote_hierro", 1L }, { Items.Cuerda, 1L } }, learnedBy: DartSet<string>.Of(new string[] { "lingote_hierro" }), group: RecipeGroup.Tools, station: StationOfRecipes.Workbench),
        new Recipe(result: PetoCorteza, ingredients: new DartMap<string, long> { { Items.Madera, 4L }, { Items.Fibra, 4L } }, learnedBy: DartSet<string>.Of(new string[] { Items.Madera }), group: RecipeGroup.Tools),
        new Recipe(result: CotaCuero, ingredients: new DartMap<string, long> { { Items.Cuero, 4L }, { Items.Cuerda, 2L } }, learnedBy: DartSet<string>.Of(new string[] { Items.Cuero }), group: RecipeGroup.Tools, station: StationOfRecipes.Workbench),
        new Recipe(result: CotaEscamas, ingredients: new DartMap<string, long> { { Escama, 6L }, { Items.Cuero, 2L }, { Items.Cuerda, 2L } }, learnedBy: DartSet<string>.Of(new string[] { Escama }), group: RecipeGroup.Tools, station: StationOfRecipes.Workbench),
        new Recipe(result: MantoPlumas, ingredients: new DartMap<string, long> { { Items.Pluma, 8L }, { Items.Fibra, 4L } }, learnedBy: DartSet<string>.Of(new string[] { Items.Pluma }), group: RecipeGroup.Tools, station: StationOfRecipes.Loom),
        new Recipe(result: Colmillo, ingredients: new DartMap<string, long> { { Items.Hueso, 2L }, { Items.Cuerda, 1L } }, learnedBy: DartSet<string>.Of(new string[] { Items.Hueso }), group: RecipeGroup.Tools),
        new Recipe(result: PlumaLigera, ingredients: new DartMap<string, long> { { Items.Pluma, 3L }, { Items.Cuerda, 1L } }, learnedBy: DartSet<string>.Of(new string[] { Items.Pluma }), group: RecipeGroup.Tools),
        new Recipe(result: Brote, ingredients: new DartMap<string, long> { { Items.Hoja, 6L }, { Items.Resina, 1L } }, learnedBy: DartSet<string>.Of(new string[] { Items.Resina }), group: RecipeGroup.Tools),
        new Recipe(result: Lazo, ingredients: new DartMap<string, long> { { Items.Fibra, 4L }, { Escama, 1L } }, learnedBy: DartSet<string>.Of(new string[] { Escama }), group: RecipeGroup.Tools, station: StationOfRecipes.Workbench),
        new Recipe(result: OjoHalcon, ingredients: new DartMap<string, long> { { Items.Pluma, 2L }, { Items.Pedernal, 2L }, { Items.Resina, 1L } }, learnedBy: DartSet<string>.Of(new string[] { Items.Pluma }), group: RecipeGroup.Tools, station: StationOfRecipes.Workbench),
    });
}
