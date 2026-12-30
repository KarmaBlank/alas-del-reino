// Traducido de features/villages/domain/folk_history.dart.
#nullable disable
namespace Worldloom.Features.Villages.Domain;


/// <summary>
/// La historia de una raza, escrita por la semilla (`aldeas_y_liga.md`
/// §14.3, `mundo_vivo.md` §18.0). Cuatro capítulos: fundación, su época,
/// caída (o cómo viven hoy) y legado.
/// </summary>
public partial class FolkChronicle
{
    public static readonly DartList<string> _falls = DartList<string>.Unmodifiable(new string[]
    {
        "una plaga que secó sus huertos y sus pozos",
        "el despertar de un colosal que cruzó sus valles",
        "el mar, que subió y tapó sus puertos",
        "un invierno que duró cien años",
        "una llamada del cielo: se fueron en sus aves y nunca volvieron",
    });
    public static readonly DartMap<FolkHome, string> _places = new DartMap<FolkHome, string>
    {
        { FolkHome.Plains, "junto a un río ancho" },
        { FolkHome.Mountains, "dentro de la montaña" },
        { FolkHome.Forest, "en las copas del bosque viejo" },
        { FolkHome.Coast, "sobre los arrecifes" },
        { FolkHome.Peaks, "en la cumbre más alta" },
    };
    public static readonly DartList<(string, string)> _keep = DartList<(string, string)>.Unmodifiable(new (string, string)[]
    {
        ("canciones", "cantan"),
        ("recetas", "cocinan"),
        ("juegos", "juegan"),
        ("cuentos", "cuentan"),
    });
    public readonly global::Worldloom.Features.Villages.Domain.Folk Folk;
    /// <summary>Su ciudad más vieja (la ciudad muerta, si se extinguió).</summary>
    public readonly string City;
    /// <summary>Quién la fundó y quién estuvo al final (o guía hoy).</summary>
    public readonly string Founder;
    /// <summary>Quién la fundó y quién estuvo al final (o guía hoy).</summary>
    public readonly string Last;
    /// <summary>Hace cuántos años se fundó y, si se extinguió, hace cuántos cayó.</summary>
    public readonly long Founded;
    public readonly long? Fell;
    /// <summary>Fundación, su época, caída u hoy, y legado.</summary>
    public readonly DartList<string> Chapters;

    public FolkChronicle(global::Worldloom.Features.Villages.Domain.Folk folk, string city, string founder, string last, long founded, DartList<string> chapters, long? fell = default)
    {
        this.Folk = folk;
        this.City = city;
        this.Founder = founder;
        this.Last = last;
        this.Founded = founded;
        this.Chapters = chapters;
        this.Fell = fell;
    }

    /// <summary>Lo que dice cada una de las tres estelas de una ruina.</summary>
    public string Stele(long k)
    {
        return Chapters[D.Clamp(k, 0L, Chapters.Length - 1)];
    }

    /// <summary>
    /// La crónica de [folk] en el mundo [seed]. [roster] da los vecinos
    /// (para guerras y legados); [creature] es lo que domaban.
    /// </summary>
    public static FolkChronicle Of(global::Worldloom.Features.Villages.Domain.Folk folk, FolkRoster roster, long seed, string creature)
    {
        var rng = new DartRandom(seed * 6421 + folk.Id * 331 + 5);
        var city = folk.NameWith(rng, @long: true);
        var founder = folk.NameWith(rng);
        var last = folk.NameWith(rng);
        long founded = 300 + rng.NextInt(600L);
        var others = D.Build(new DartList<global::Worldloom.Features.Villages.Domain.Folk>(), l1_ =>
        {
            foreach (var f in roster.All)
            {
                if ((f.Id != folk.Id) && f.Alive)
                {
                    l1_.Add(f);
                }
            }
        });
        var rival = others[rng.NextInt(others.Length)];
        var heir = others[rng.NextInt(others.Length)];
        var place = _places[folk.Home];
        var chapters = DartList<string>.Of(new string[]
        {
            ($"Hace {founded} años, los {folk.Name} alzaron {city} {place}. " + $"Su primera guía fue {founder}."),
            ($"Eran {folk.Trait}. Su criatura de siempre: {creature}. " + $"Dicen que {folk.Custom}."),
        });
        long? fell = default;
        if (folk.Fate == FolkFate.Extinct)
        {
            fell = 40 + rng.NextInt(System.Math.Max(1L, founded - 80));
            string cause = (rng.NextDouble() < 0.25) ? $"la guerra con los {rival.Name}" : _falls[rng.NextInt(_falls.Length)];
            chapters.Add(($"Hace {fell.Value} años llegó {cause}. {last} selló las puertas de {city} " + "y nadie volvió a abrirlas."));
        }
        else if (folk.Fate == FolkFate.Rare)
        {
            chapters.Add(($"Hoy quedan pocos. Viven en caseríos escondidos y {last} cuida " + "que no se pierda su lengua."));
        }
        else
        {
            chapters.Add(($"Hoy siguen vivos y sus pueblos crecen. {last} guarda la memoria de " + $"{city}."));
        }
        (string, string) keep = _keep[rng.NextInt(_keep.Length)];
        chapters.Add(($"Sus {keep.Item1} todavía se {keep.Item2} entre los {heir.Name}, " + "aunque ya nadie recuerda de dónde vienen."));
        return new FolkChronicle(folk: folk, city: city, founder: founder, last: last, founded: founded, fell: fell, chapters: chapters);
    }
}
