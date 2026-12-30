// Traducido de features/villages/domain/culture.dart.
#nullable disable
namespace Worldloom.Features.Villages.Domain;


/// <summary>Forma del techo de las casas de una cultura (`aldeas_y_liga.md` §3).</summary>
public sealed partial class RoofStyle : DartEnum
{
    public static readonly RoofStyle Gable = new("gable", 0);
    public static readonly RoofStyle Hip = new("hip", 1);
    public static readonly RoofStyle Flat = new("flat", 2);
    public static readonly RoofStyle Dome = new("dome", 3);
    public static readonly RoofStyle Pagoda = new("pagoda", 4);
    public static readonly RoofStyle Cone = new("cone", 5);
    public static readonly RoofStyle Stilts = new("stilts", 6);

    public static readonly DartList<RoofStyle> Values = DartList<RoofStyle>.Unmodifiable(new RoofStyle[] { Gable, Hip, Flat, Dome, Pagoda, Cone, Stilts });

    private RoofStyle(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>Pieza del centro de la plaza.</summary>
public sealed partial class PlazaPiece : DartEnum
{
    public static readonly PlazaPiece Well = new("well", 0);
    public static readonly PlazaPiece Totem = new("totem", 1);
    public static readonly PlazaPiece Obelisk = new("obelisk", 2);
    public static readonly PlazaPiece Menhir = new("menhir", 3);
    public static readonly PlazaPiece Fountain = new("fountain", 4);

    public static readonly DartList<PlazaPiece> Values = DartList<PlazaPiece>.Unmodifiable(new PlazaPiece[] { Well, Totem, Obelisk, Menhir, Fountain });

    private PlazaPiece(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>
/// Las 13 inspiraciones de `mundo_vivo.md` §6.0. Los ids son internos:
/// en el juego solo se ven los nombres inventados que salen de [Culture].
/// </summary>
public sealed partial class CultureId : DartEnum
{
    public static readonly CultureId WestEurope = new("westEurope", 0);
    public static readonly CultureId China = new("china", 1);
    public static readonly CultureId Japan = new("japan", 2);
    public static readonly CultureId Norse = new("norse", 3);
    public static readonly CultureId Celtic = new("celtic", 4);
    public static readonly CultureId Greek = new("greek", 5);
    public static readonly CultureId Egypt = new("egypt", 6);
    public static readonly CultureId Persia = new("persia", 7);
    public static readonly CultureId India = new("india", 8);
    public static readonly CultureId Mesoamerica = new("mesoamerica", 9);
    public static readonly CultureId Andes = new("andes", 10);
    public static readonly CultureId WestAfrica = new("westAfrica", 11);
    public static readonly CultureId Polynesia = new("polynesia", 12);

    public static readonly DartList<CultureId> Values = DartList<CultureId>.Unmodifiable(new CultureId[] { WestEurope, China, Japan, Norse, Celtic, Greek, Egypt, Persia, India, Mesoamerica, Andes, WestAfrica, Polynesia });

    private CultureId(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>
/// Datos de una cultura: todo lo procedural de una aldea sale de aquí.
/// Agregar una cultura es agregar una fila.
/// </summary>
public partial class Culture
{
    /// <summary>Culturas posibles por carácter del continente (§3).</summary>
    public static readonly DartMap<ContinentCharacter, DartList<CultureId>> ByCharacter = new DartMap<ContinentCharacter, DartList<CultureId>>
    {
        { ContinentCharacter.Meadows, DartList<CultureId>.Unmodifiable(new CultureId[] { CultureId.WestEurope, CultureId.Celtic }) },
        { ContinentCharacter.Highlands, DartList<CultureId>.Unmodifiable(new CultureId[] { CultureId.Andes, CultureId.China, CultureId.Norse }) },
        { ContinentCharacter.Archipelago, DartList<CultureId>.Unmodifiable(new CultureId[] { CultureId.Polynesia, CultureId.Japan, CultureId.Greek }) },
        { ContinentCharacter.Volcanic, DartList<CultureId>.Unmodifiable(new CultureId[] { CultureId.Japan, CultureId.Mesoamerica }) },
        { ContinentCharacter.Mesas, DartList<CultureId>.Unmodifiable(new CultureId[] { CultureId.Egypt, CultureId.Persia, CultureId.WestAfrica }) },
        { ContinentCharacter.Fjords, DartList<CultureId>.Unmodifiable(new CultureId[] { CultureId.Norse, CultureId.Celtic }) },
        { ContinentCharacter.OpenSea, DartList<CultureId>.Unmodifiable(new CultureId[] { CultureId.Polynesia }) },
    };
    public readonly CultureId Id;
    /// <summary>Sílabas del generador de nombres (inventadas).</summary>
    public readonly DartList<string> Starts;
    /// <summary>Sílabas del generador de nombres (inventadas).</summary>
    public readonly DartList<string> Middles;
    /// <summary>Sílabas del generador de nombres (inventadas).</summary>
    public readonly DartList<string> Ends;
    /// <summary>Colores (0xRRGGBB): paredes, techos, adornos y ropa.</summary>
    public readonly long Wall;
    /// <summary>Colores (0xRRGGBB): paredes, techos, adornos y ropa.</summary>
    public readonly long Roof;
    /// <summary>Colores (0xRRGGBB): paredes, techos, adornos y ropa.</summary>
    public readonly long Trim;
    public readonly DartList<long> Cloth;
    public readonly global::Worldloom.Features.Villages.Domain.RoofStyle RoofStyle;
    public readonly PlazaPiece Plaza;
    /// <summary>Trueques típicos: (das, cuántos, recibes, cuántos).</summary>
    public readonly DartList<(string, long, string, long)> Trades;
    /// <summary>
    /// Lo que enseñan sus sabios (ids de piezas y recetas; los lee la
    /// fase 9).
    /// </summary>
    public readonly DartList<string> Teachings;

    public Culture(CultureId id, DartList<string> starts, DartList<string> middles, DartList<string> ends, long wall, long roof, long trim, DartList<long> cloth, global::Worldloom.Features.Villages.Domain.RoofStyle roofStyle, PlazaPiece plaza, DartList<(string, long, string, long)> trades, DartList<string> teachings)
    {
        this.Id = id;
        this.Starts = starts;
        this.Middles = middles;
        this.Ends = ends;
        this.Wall = wall;
        this.Roof = roof;
        this.Trim = trim;
        this.Cloth = cloth;
        this.RoofStyle = roofStyle;
        this.Plaza = plaza;
        this.Trades = trades;
        this.Teachings = teachings;
    }

    public static Culture Of(CultureId id)
    {
        return CultureLib.Cultures[id.Index];
    }

    /// <summary>La cultura de un continente (determinista por semilla).</summary>
    public static CultureId ForContinent(Continent c, long seed)
    {
        var options = ByCharacter[c.Character];
        long h = (seed * 92821 + c.Id * 6151) & 0x7fffffff;
        return options[D.Mod(h, options.Length)];
    }

    /// <summary>La de la ciudad de la liga: mezcla, india o persa.</summary>
    public static CultureId ForCity(long seed)
    {
        return D.IsEven(seed) ? CultureId.India : CultureId.Persia;
    }
}

/// <summary>Nombres inventados con las sílabas de una cultura.</summary>
public partial class NameGen
{
    public readonly global::Worldloom.Features.Villages.Domain.Culture Culture;
    public readonly DartRandom _rng;

    public NameGen(global::Worldloom.Features.Villages.Domain.Culture culture, long seed)
    {
        this.Culture = culture;
        this._rng = new DartRandom(seed);
    }

    public string _pick(DartList<string> l)
    {
        return l[_rng.NextInt(l.Length)];
    }

    /// <summary>Un nombre de 2 o 3 sílabas, con mayúscula.</summary>
    public string Name(bool @long = false)
    {
        var b = new DartStringBuffer(_pick(Culture.Starts));
        if (@long || _rng.NextDouble() < 0.45)
        {
            b.Write(_pick(Culture.Middles));
        }
        b.Write(_pick(Culture.Ends));
        var s = D.S(b);
        return DartString.ToUpperCase(DartString.At(s, 0L)) + DartString.Substring(s, 1L);
    }
}
public static partial class CultureLib
{
    public const string _wood = "madera";
    public const string _leaf = "hoja";
    public const string _fiber = "fibra";
    public const string _stone = "piedra";
    public const string _flint = "pedernal";
    public const string _resin = "resina";
    public const string _rope = "cuerda";
    public const string _berry = "baya";
    public const string _feather = "pluma";
    public const string _scale = "escama";
    public const string _shell = "concha";
    public const string _crystal = "cristal";
    /// <summary>Una fila por [CultureId], en el mismo orden.</summary>
    public static readonly DartList<Culture> Cultures = DartList<Culture>.Unmodifiable(new Culture[]
    {
        new Culture(id: CultureId.WestEurope, starts: DartList<string>.Unmodifiable(new string[] { "val", "bel", "ros", "mar", "and", "cor", "lis", "ber" }), middles: DartList<string>.Unmodifiable(new string[] { "en", "a", "el", "or" }), ends: DartList<string>.Unmodifiable(new string[] { "dor", "mont", "ville", "ric", "ane", "old", "ette", "wyn" }), wall: 0xe8dcc4L, roof: 0x8a4a32L, trim: 0x5a3a24L, cloth: DartList<long>.Unmodifiable(new long[] { 0x3a5a9aL, 0x9a3a3aL, 0x5a7a3aL, 0xc8a040L }), roofStyle: RoofStyle.Gable, plaza: PlazaPiece.Well, trades: DartList<(string, long, string, long)>.Unmodifiable(new (string, long, string, long)[]
        {
            (CultureLib._wood, 6L, CultureLib._rope, 2L),
            (CultureLib._berry, 5L, CultureLib._resin, 2L),
            (CultureLib._stone, 4L, CultureLib._crystal, 1L),
        }), teachings: DartList<string>.Unmodifiable(new string[] { "pieza_entramado", "receta_pan_de_bayas" })),
        new Culture(id: CultureId.China, starts: DartList<string>.Unmodifiable(new string[] { "lian", "shu", "mei", "tao", "han", "qin", "yue", "zhao" }), middles: DartList<string>.Unmodifiable(new string[] { "he", "lo", "an", "yi" }), ends: DartList<string>.Unmodifiable(new string[] { "lan", "shan", "ming", "feng", "ting", "hua", "jun", "wei" }), wall: 0xe0d4b8L, roof: 0x2f5a4aL, trim: 0xa8322aL, cloth: DartList<long>.Unmodifiable(new long[] { 0xa8322aL, 0x2f5a8aL, 0xd8b040L, 0x4a7a5aL }), roofStyle: RoofStyle.Pagoda, plaza: PlazaPiece.Fountain, trades: DartList<(string, long, string, long)>.Unmodifiable(new (string, long, string, long)[]
        {
            (CultureLib._leaf, 8L, CultureLib._fiber, 4L),
            (CultureLib._stone, 5L, CultureLib._crystal, 1L),
            (CultureLib._wood, 6L, CultureLib._feather, 2L),
        }), teachings: DartList<string>.Unmodifiable(new string[] { "pieza_techo_curvo", "receta_te_de_hojas" })),
        new Culture(id: CultureId.Japan, starts: DartList<string>.Unmodifiable(new string[] { "hoshi", "aki", "mi", "tsu", "ka", "yo", "sora", "ren" }), middles: DartList<string>.Unmodifiable(new string[] { "ka", "no", "ri", "shi" }), ends: DartList<string>.Unmodifiable(new string[] { "kawa", "mura", "ko", "ta", "ne", "ru", "hana", "ji" }), wall: 0xf0e6d4L, roof: 0x3a3a44L, trim: 0x8a2a24L, cloth: DartList<long>.Unmodifiable(new long[] { 0x2a3a6aL, 0x8a2a24L, 0xe0d0b0L, 0x4a6a4aL }), roofStyle: RoofStyle.Hip, plaza: PlazaPiece.Totem, trades: DartList<(string, long, string, long)>.Unmodifiable(new (string, long, string, long)[]
        {
            (CultureLib._wood, 5L, CultureLib._resin, 2L),
            (CultureLib._berry, 6L, CultureLib._shell, 2L),
            (CultureLib._fiber, 6L, CultureLib._rope, 2L),
        }), teachings: DartList<string>.Unmodifiable(new string[] { "pieza_portico_rojo", "receta_arroz_de_bayas" })),
        new Culture(id: CultureId.Norse, starts: DartList<string>.Unmodifiable(new string[] { "skar", "thor", "hal", "sig", "rag", "ulf", "bjor", "eir" }), middles: DartList<string>.Unmodifiable(new string[] { "n", "gr", "a", "ul" }), ends: DartList<string>.Unmodifiable(new string[] { "heim", "vik", "dal", "rik", "gard", "stad", "run", "fjell" }), wall: 0x7a5a3aL, roof: 0x5a6a3aL, trim: 0x3a2a1aL, cloth: DartList<long>.Unmodifiable(new long[] { 0x6a7a8aL, 0x8a4a2aL, 0xd0c8b0L, 0x3a4a5aL }), roofStyle: RoofStyle.Gable, plaza: PlazaPiece.Menhir, trades: DartList<(string, long, string, long)>.Unmodifiable(new (string, long, string, long)[]
        {
            (CultureLib._wood, 8L, CultureLib._rope, 3L),
            (CultureLib._flint, 3L, CultureLib._scale, 2L),
            (CultureLib._stone, 6L, CultureLib._crystal, 1L),
        }), teachings: DartList<string>.Unmodifiable(new string[] { "pieza_casa_larga", "receta_caldo_de_pescado" })),
        new Culture(id: CultureId.Celtic, starts: DartList<string>.Unmodifiable(new string[] { "bru", "gle", "mor", "aer", "cai", "fen", "dun", "tal" }), middles: DartList<string>.Unmodifiable(new string[] { "ma", "an", "eg", "ol" }), ends: DartList<string>.Unmodifiable(new string[] { "glen", "wen", "dha", "mor", "rach", "lin", "bryn", "ach" }), wall: 0xc8c0a8L, roof: 0xb8a060L, trim: 0x4a5a3aL, cloth: DartList<long>.Unmodifiable(new long[] { 0x3a6a3aL, 0x8a5a2aL, 0x5a4a7aL, 0xc8b890L }), roofStyle: RoofStyle.Cone, plaza: PlazaPiece.Menhir, trades: DartList<(string, long, string, long)>.Unmodifiable(new (string, long, string, long)[]
        {
            (CultureLib._leaf, 10L, CultureLib._berry, 4L),
            (CultureLib._fiber, 5L, CultureLib._rope, 2L),
            (CultureLib._stone, 4L, CultureLib._shell, 2L),
        }), teachings: DartList<string>.Unmodifiable(new string[] { "pieza_casa_redonda", "receta_guiso_de_hongos" })),
        new Culture(id: CultureId.Greek, starts: DartList<string>.Unmodifiable(new string[] { "thal", "ker", "del", "ari", "nik", "pyr", "mel", "theo" }), middles: DartList<string>.Unmodifiable(new string[] { "as", "o", "i", "an" }), ends: DartList<string>.Unmodifiable(new string[] { "sos", "ia", "ene", "os", "ope", "ikos", "ion", "ara" }), wall: 0xf4f0e8L, roof: 0xc86a40L, trim: 0x3a6aa8L, cloth: DartList<long>.Unmodifiable(new long[] { 0xf0ece0L, 0x3a6aa8L, 0xc86a40L, 0x8a8a5aL }), roofStyle: RoofStyle.Flat, plaza: PlazaPiece.Fountain, trades: DartList<(string, long, string, long)>.Unmodifiable(new (string, long, string, long)[]
        {
            (CultureLib._berry, 6L, CultureLib._shell, 2L),
            (CultureLib._stone, 5L, CultureLib._crystal, 1L),
            (CultureLib._wood, 5L, CultureLib._rope, 2L),
        }), teachings: DartList<string>.Unmodifiable(new string[] { "pieza_columna", "receta_aceitunas_de_bayas" })),
        new Culture(id: CultureId.Egypt, starts: DartList<string>.Unmodifiable(new string[] { "kem", "ne", "ra", "sut", "ta", "hor", "mer", "akh" }), middles: DartList<string>.Unmodifiable(new string[] { "et", "a", "en", "u" }), ends: DartList<string>.Unmodifiable(new string[] { "eth", "ra", "mose", "ten", "hep", "ka", "nefer", "tari" }), wall: 0xe0c898L, roof: 0xd8bc88L, trim: 0x2a6a8aL, cloth: DartList<long>.Unmodifiable(new long[] { 0xf0e8d0L, 0x2a6a8aL, 0xc89a30L, 0x8a3a2aL }), roofStyle: RoofStyle.Flat, plaza: PlazaPiece.Obelisk, trades: DartList<(string, long, string, long)>.Unmodifiable(new (string, long, string, long)[]
        {
            (CultureLib._stone, 6L, CultureLib._crystal, 2L),
            (CultureLib._fiber, 6L, CultureLib._rope, 2L),
            (CultureLib._resin, 3L, CultureLib._scale, 2L),
        }), teachings: DartList<string>.Unmodifiable(new string[] { "pieza_obelisco", "receta_pan_de_semillas" })),
        new Culture(id: CultureId.Persia, starts: DartList<string>.Unmodifiable(new string[] { "zar", "dar", "shir", "par", "nav", "kav", "ros", "mah" }), middles: DartList<string>.Unmodifiable(new string[] { "a", "an", "i", "ar" }), ends: DartList<string>.Unmodifiable(new string[] { "vand", "zad", "iya", "dokht", "ran", "ush", "esh", "naz" }), wall: 0xe8d8b8L, roof: 0x3a8a9aL, trim: 0xc8a040L, cloth: DartList<long>.Unmodifiable(new long[] { 0x3a8a9aL, 0xa83a5aL, 0xe0c060L, 0x4a4a8aL }), roofStyle: RoofStyle.Dome, plaza: PlazaPiece.Fountain, trades: DartList<(string, long, string, long)>.Unmodifiable(new (string, long, string, long)[]
        {
            (CultureLib._berry, 6L, CultureLib._feather, 2L),
            (CultureLib._stone, 5L, CultureLib._crystal, 1L),
            (CultureLib._fiber, 6L, CultureLib._rope, 3L),
        }), teachings: DartList<string>.Unmodifiable(new string[] { "pieza_cupula", "receta_jardin_de_bayas" })),
        new Culture(id: CultureId.India, starts: DartList<string>.Unmodifiable(new string[] { "var", "dev", "ran", "sha", "ind", "kam", "pad", "vi" }), middles: DartList<string>.Unmodifiable(new string[] { "u", "a", "an", "i" }), ends: DartList<string>.Unmodifiable(new string[] { "nesh", "ra", "ani", "pur", "esh", "mala", "ita", "deva" }), wall: 0xe8c8a0L, roof: 0xa84a3aL, trim: 0xd8a030L, cloth: DartList<long>.Unmodifiable(new long[] { 0xd8a030L, 0xa83a6aL, 0x3a8a6aL, 0xe86a30L }), roofStyle: RoofStyle.Dome, plaza: PlazaPiece.Fountain, trades: DartList<(string, long, string, long)>.Unmodifiable(new (string, long, string, long)[]
        {
            (CultureLib._leaf, 8L, CultureLib._berry, 4L),
            (CultureLib._wood, 5L, CultureLib._feather, 2L),
            (CultureLib._stone, 5L, CultureLib._crystal, 1L),
        }), teachings: DartList<string>.Unmodifiable(new string[] { "pieza_arco_tallado", "receta_curry_de_bayas" })),
        new Culture(id: CultureId.Mesoamerica, starts: DartList<string>.Unmodifiable(new string[] { "itz", "xo", "tla", "que", "ix", "cha", "toh", "yax" }), middles: DartList<string>.Unmodifiable(new string[] { "al", "a", "ch", "tl" }), ends: DartList<string>.Unmodifiable(new string[] { "lan", "tl", "kin", "coatl", "ek", "mal", "chi", "uk" }), wall: 0xd8c8a0L, roof: 0x5a7a3aL, trim: 0x2a8a7aL, cloth: DartList<long>.Unmodifiable(new long[] { 0x2a8a7aL, 0xd84a2aL, 0xe8c040L, 0xf0e8d8L }), roofStyle: RoofStyle.Flat, plaza: PlazaPiece.Totem, trades: DartList<(string, long, string, long)>.Unmodifiable(new (string, long, string, long)[]
        {
            (CultureLib._berry, 5L, CultureLib._feather, 2L),
            (CultureLib._stone, 6L, CultureLib._crystal, 2L),
            (CultureLib._leaf, 8L, CultureLib._fiber, 4L),
        }), teachings: DartList<string>.Unmodifiable(new string[] { "pieza_escalon_de_piedra", "receta_tortilla_de_semillas" })),
        new Culture(id: CultureId.Andes, starts: DartList<string>.Unmodifiable(new string[] { "wan", "ka", "inti", "qo", "pa", "su", "ya", "mach" }), middles: DartList<string>.Unmodifiable(new string[] { "a", "ri", "ch", "ma" }), ends: DartList<string>.Unmodifiable(new string[] { "kara", "pa", "chu", "yaq", "nay", "wasi", "cha", "ta" }), wall: 0x9a8a78L, roof: 0xc8b070L, trim: 0xc83a3aL, cloth: DartList<long>.Unmodifiable(new long[] { 0xc83a3aL, 0xe8a030L, 0x3a5a9aL, 0x2a7a5aL }), roofStyle: RoofStyle.Cone, plaza: PlazaPiece.Well, trades: DartList<(string, long, string, long)>.Unmodifiable(new (string, long, string, long)[]
        {
            (CultureLib._stone, 5L, CultureLib._crystal, 1L),
            (CultureLib._fiber, 5L, CultureLib._rope, 2L),
            (CultureLib._berry, 6L, CultureLib._scale, 2L),
        }), teachings: DartList<string>.Unmodifiable(new string[] { "pieza_muro_encajado", "receta_papas_al_rescoldo" })),
        new Culture(id: CultureId.WestAfrica, starts: DartList<string>.Unmodifiable(new string[] { "mal", "ko", "ba", "sun", "ade", "fa", "ny", "oba" }), middles: DartList<string>.Unmodifiable(new string[] { "in", "a", "om", "e" }), ends: DartList<string>.Unmodifiable(new string[] { "de", "ra", "ko", "ba", "ni", "ye", "tou", "mba" }), wall: 0xc89a68L, roof: 0x8a6a3aL, trim: 0xe8d8b0L, cloth: DartList<long>.Unmodifiable(new long[] { 0xe86a2aL, 0x2a6a3aL, 0xe8c040L, 0x3a3a8aL }), roofStyle: RoofStyle.Cone, plaza: PlazaPiece.Totem, trades: DartList<(string, long, string, long)>.Unmodifiable(new (string, long, string, long)[]
        {
            (CultureLib._wood, 6L, CultureLib._rope, 2L),
            (CultureLib._leaf, 8L, CultureLib._berry, 4L),
            (CultureLib._resin, 3L, CultureLib._scale, 2L),
        }), teachings: DartList<string>.Unmodifiable(new string[] { "pieza_muro_de_barro", "receta_guiso_de_mani" })),
        new Culture(id: CultureId.Polynesia, starts: DartList<string>.Unmodifiable(new string[] { "moa", "ta", "ke", "hiti", "ma", "rua", "nui", "awa" }), middles: DartList<string>.Unmodifiable(new string[] { "na", "i", "ka", "o" }), ends: DartList<string>.Unmodifiable(new string[] { "iti", "roa", "lani", "moe", "hau", "tai", "ana", "nui" }), wall: 0xc8a878L, roof: 0xb89a58L, trim: 0x2a6a7aL, cloth: DartList<long>.Unmodifiable(new long[] { 0xe8e0c8L, 0x2a8aa8L, 0xd8603aL, 0x4a8a3aL }), roofStyle: RoofStyle.Stilts, plaza: PlazaPiece.Totem, trades: DartList<(string, long, string, long)>.Unmodifiable(new (string, long, string, long)[]
        {
            (CultureLib._fiber, 6L, CultureLib._shell, 3L),
            (CultureLib._wood, 5L, CultureLib._scale, 2L),
            (CultureLib._berry, 6L, CultureLib._feather, 2L),
        }), teachings: DartList<string>.Unmodifiable(new string[] { "pieza_palafito", "receta_pescado_en_hoja" })),
    });
}
