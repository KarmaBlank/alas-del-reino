// Traducido de features/creatures/domain/mount_class.dart.
#nullable disable
namespace Worldloom.Features.Creatures.Domain;


/// <summary>
/// Las cuatro clases de montura de un mundo (`progreso_doma.md` §2), por
/// su puesto en tamaño: todos los mundos tienen la misma escalera.
/// </summary>
public sealed partial class MountClass : DartEnum
{
    public static readonly MountClass Small = new("small", 0, "Chica", 0.0, 1.0);
    public static readonly MountClass Medium = new("medium", 1, "Mediana", 150.0, 0.3);
    public static readonly MountClass Large = new("large", 2, "Grande", 700.0, 0.15);
    public static readonly MountClass Giant = new("giant", 3, "Gigante", 1500.0, 0.05);

    public static readonly DartList<MountClass> Values = DartList<MountClass>.Unmodifiable(new MountClass[] { Small, Medium, Large, Giant });
    /// <summary>Las que se montan del Códice activo, por número.</summary>
    [System.ThreadStatic] static DartMap<long, MountClass> _ofOwn; [System.ThreadStatic] static bool _ofHas;
    public static DartMap<long, MountClass> _of
    {
        get { if (!_ofHas) { _ofOwn = new DartMap<long, MountClass>(); _ofHas = true; } return _ofOwn; }
        set { _ofOwn = value; _ofHas = true; }
    }
    [System.ThreadStatic] static long _generationOwn; [System.ThreadStatic] static bool _generationHas;
    public static long _generation
    {
        get { if (!_generationHas) { _generationOwn = -1; _generationHas = true; } return _generationOwn; }
        set { _generationOwn = value; _generationHas = true; }
    }
    /// <summary>
    /// Hasta qué parte de la lista ordenada llega cada clase: con 32, 9
    /// chicas, 11 medianas, 8 grandes y 4 gigantes.
    /// </summary>
    public static readonly DartList<double> _until = DartList<double>.Unmodifiable(new double[] { 0.28, 0.625, 0.875 });
    public readonly string Label;
    /// <summary>A menos de esto del inicio (u) es rara: pesa × [nearWeight] (§5).</summary>
    public readonly double NearRadius;
    /// <summary>A menos de esto del inicio (u) es rara: pesa × [nearWeight] (§5).</summary>
    public readonly double NearWeight;

    public MountClass(string enumName, long enumIndex, string label, double nearRadius, double nearWeight) : base(enumName, enumIndex)
    {
        this.Label = label;
        this.NearRadius = nearRadius;
        this.NearWeight = nearWeight;
    }

    /// <summary>La clase de [s], o null si no se monta (o es un ave: §7).</summary>
    public static MountClass Of(SpeciesDef s)
    {
        if ((!s.Rideable) || (s.Mount == MountKind.Air))
        {
            return null;
        }
        if (_generation != PlanetCodex.Generation)
        {
            _of = Rank(PlanetCodex.Active.Species);
            _generation = PlanetCodex.Generation;
        }
        // Las legendarias no están en la lista: gigantes (§1).
        return _of[s.Number] ?? MountClass.Giant;
    }

    public static double _size(SpeciesDef s)
    {
        return s.MinSize + s.MaxSize;
    }

    /// <summary>
    /// Reparte las clases entre las que se montan de [species]. Las aves
    /// del jugador no cuentan: tienen su propia prueba. La que se monta por su
    /// cuerpo no ocupa puesto: va a la clase de las de su tamaño, así ninguna
    /// de las otras pasa a pedir más riendas.
    /// </summary>
    public static DartMap<long, MountClass> Rank(DartList<SpeciesDef> species)
    {
        var m = D.Build(new DartList<SpeciesDef>(), l1_ =>
        {
            foreach (var s in species)
            {
                if (s.Rideable && (!s.MountByBody) && s.Implemented && (s.Mount != MountKind.Air))
                {
                    l1_.Add(s);
                }
            }
        });
        m.Sort((SpeciesDef a, SpeciesDef b) =>
        {
            long c = D.Compare(_size(a), _size(b));
            return (c != 0) ? c : D.Compare(a.Number, b.Number);
        });
        var cut = D.Build(new DartList<long>(), l2_ =>
        {
            foreach (double u in _until)
            {
                l2_.Add(D.Round((m.Length * u)));
            }
        });
        MountClass at(long i) => (i < cut[0]) ? Small : (i < cut[1]) ? Medium : (i < cut[2]) ? Large : Giant;
        return D.Build(new DartMap<long, MountClass>(), l3_ =>
        {
            for (long i = 0; i < m.Length; i++)
            {
                l3_[m[i].Number] = at(i);
            }
            foreach (var s in species)
            {
                if (!s.MountByBody)
                {
                    continue;
                }
                long smaller = 0;
                while (smaller < m.Length && _size(m[smaller]) < _size(s))
                {
                    smaller++;
                }
                l3_[s.Number] = at(System.Math.Max(0L, smaller - 1));
            }
        });
    }

    /// <summary>Cuánto pesa en el reparto a [distance] u del inicio (§5).</summary>
    public static double WeightAt(SpeciesDef s, double distance)
    {
        var c = s.MountByBody ? null : Of(s);
        return ((c is null) || distance >= c.NearRadius) ? 1.0 : c.NearWeight;
    }
}

/// <summary>
/// El nivel de una salvaje (`progreso_doma.md` §5): sube con lo lejos que
/// está del inicio y con su clase.
/// </summary>
public static partial class WildLevel
{
    public const long Max = 20;

    public static long Of(long seed, SpeciesDef s, double distance)
    {
        long far = D.Clamp(D.Floor((distance / 400L)), 0L, 12L);
        long c = (s is null) ? 0L : (MountClass.Of(s) is { } t4_ ? ((long?)t4_.Index) : default(long?)) ?? 0;
        return D.Clamp((2 + (D.Mod(System.Math.Abs(seed), 3)) + far + 2 * c), 2L, Max);
    }
}

/// <summary>
/// Las riendas (`progreso_doma.md` §3): van en la mochila, no se gastan y
/// al subirte se usa la mejor.
/// </summary>
public static partial class Reins
{
    public const string Fibra = "riendas_fibra";
    public const string Cobre = "riendas_cobre";
    public const string Hierro = "riendas_hierro";
    /// <summary>
    /// De la peor a la mejor: la que está en el puesto i sirve hasta la
    /// clase i + 1.
    /// </summary>
    public static readonly DartList<string> Ids = DartList<string>.Unmodifiable(new string[] { Fibra, Cobre, Hierro });
    public static readonly DartList<ItemDef> Items = DartList<ItemDef>.Unmodifiable(new ItemDef[]
    {
        new ItemDef(Fibra, "Riendas de fibra", ItemKind.Material, stack: 1L),
        new ItemDef(Cobre, "Riendas de cobre", ItemKind.Material, stack: 1L),
        new ItemDef(Hierro, "Riendas de hierro", ItemKind.Material, stack: 1L),
    });
    public static readonly DartList<Recipe> Recipes = DartList<Recipe>.Unmodifiable(new Recipe[]
    {
        new Recipe(result: Fibra, ingredients: new DartMap<string, long> { { "fibra", 6L }, { "cuerda", 2L } }, learnedBy: DartSet<string>.Of(new string[] { "cuerda" }), group: RecipeGroup.Mounts),
        new Recipe(result: Cobre, ingredients: new DartMap<string, long> { { "lingote_cobre", 2L }, { "cuero", 2L }, { "cuerda", 2L } }, learnedBy: DartSet<string>.Of(new string[] { "lingote_cobre" }), group: RecipeGroup.Mounts, station: StationOfRecipes.Anvil, seconds: 12.0),
        new Recipe(result: Hierro, ingredients: new DartMap<string, long> { { "lingote_hierro", 3L }, { "cuero", 3L }, { Cobre, 1L } }, learnedBy: DartSet<string>.Of(new string[] { "lingote_hierro" }), group: RecipeGroup.Mounts, station: StationOfRecipes.Anvil, seconds: 14.0),
    });
    /// <summary>Las del ave del inicio (§1).</summary>
    public const long ForBird = 2;

    /// <summary>
    /// La mejor que llevas, 0–3 (0: ninguna). [count]: cuántas hay de un
    /// objeto en la mochila.
    /// </summary>
    public static long Best(System.Func<string, long> count)
    {
        for (long i = Ids.Length; i > 0; i--)
        {
            if (count(Ids[i - 1]) > 0)
            {
                return i;
            }
        }
        return 0;
    }

    /// <summary>Las que pide [s]: su clase, y una más si vuela (tope hierro).</summary>
    public static long Needed(SpeciesDef s)
    {
        var c = MountClass.Of(s);
        if (c is null)
        {
            return 0;
        }
        return D.Clamp((c.Index + ((s.AirStyle == AirStyle.Fly) ? 1L : 0L)), 0L, Ids.Length);
    }

    /// <summary>Cuántas clases te faltan.</summary>
    public static long Missing(long have, long need)
    {
        return (have >= need) ? 0L : need - have;
    }

    public static string NameOf(long level)
    {
        return ((string)(level switch
        {
            0 => "sin riendas",
            1 => "riendas de fibra",
            2 => "riendas de cobre",
            _ => "riendas de hierro",
        }));
    }
}
