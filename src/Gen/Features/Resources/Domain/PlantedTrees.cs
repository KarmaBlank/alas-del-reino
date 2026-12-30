// Traducido de features/resources/domain/planted_trees.dart.
#nullable disable
namespace Worldloom.Features.Resources.Domain;


/// <summary>
/// Árboles de semilla (`recursos.md` §5.16): qué semilla da cada árbol,
/// cómo crece lo plantado y con qué id. Dart puro.
///
/// Las especies son las de los árboles de la escenografía
/// (`PlantKind` de `plant_generator.dart`): 0 árbol alto, 1 roble, 2 pino,
/// 3 abedul, 4 sauce. Aquí van por número para no depender de los datos.
/// </summary>
public static partial class TreeSeeds
{
    public const string NuezBosque = "nuez_bosque";
    public const string Bellota = "bellota";
    public const string Pina = "pina";
    public const string SamaraAbedul = "samara_abedul";
    public const string AmentoSauce = "amento_sauce";
    /// <summary>Por especie (índice de `PlantKind`): objeto y nombre.</summary>
    public static readonly DartList<(string, string)> BySpecies = DartList<(string, string)>.Unmodifiable(new (string, string)[]
    {
        (NuezBosque, "Nuez del bosque"),
        (Bellota, "Bellota"),
        (Pina, "Piña"),
        (SamaraAbedul, "Sámara de abedul"),
        (AmentoSauce, "Amento de sauce"),
    });
    /// <summary>Los ids de todas las semillas de árbol.</summary>
    public static readonly DartList<string> Items = D.Build(new DartList<string>(), l1_ =>
    {
        foreach ((string, string) s in BySpecies)
        {
            l1_.Add(s.Item1);
        }
    });
    /// <summary>Hasta dónde cuenta «bajo la copa» (u, del tronco a la rama).</summary>
    public const double CrownReach = 3.0;

    /// <summary>La especie (índice de `PlantKind`) de la semilla [item], o null.</summary>
    public static long? SpeciesOf(string item)
    {
        if (item is null)
        {
            return null;
        }
        for (long i = 0; i < BySpecies.Length; i++)
        {
            if (BySpecies[i].Item1 == item)
            {
                return i;
            }
        }
        return null;
    }

    /// <summary>La semilla del árbol de especie [kind] (índice de `PlantKind`).</summary>
    public static string ItemOf(long kind)
    {
        return (kind >= 0 && kind < BySpecies.Length) ? (string)(BySpecies[kind].Item1) : (string)(null);
    }

    /// <summary>
    /// La especie de un nodo de árbol de los recursos
    /// (`ResourceNode.species`: el pino es 0, los demás `PlantKind.index +
    /// 1`).
    /// </summary>
    public static long KindOfNode(long nodeSpecies)
    {
        return (nodeSpecies == 0) ? 2L : D.Clamp((nodeSpecies - 1), 0L, BySpecies.Length - 1);
    }

    /// <summary>Al revés: la `ResourceNode.species` de un árbol de especie [kind].</summary>
    public static long NodeSpeciesOf(long kind)
    {
        return (kind == 2) ? 0L : kind + 1;
    }

    /// <summary>
    /// Semillas que suelta un árbol al caer (§5.16): la mitad de las veces,
    /// 1 o 2. [roll] en 0..1.
    /// </summary>
    public static long OnFell(double roll)
    {
        return (roll < 0.25) ? 2L : (roll < 0.5) ? 1L : 0L;
    }

    /// <summary>Al recoger una rama bajo la copa, 1 de cada 5 veces.</summary>
    public static bool UnderCrown(double roll)
    {
        return roll < 0.2;
    }
}

/// <summary>
/// Ids de los árboles plantados: fuera del rango de la escenografía
/// (`NodeIds` usa hasta el bit 61).
/// </summary>
public static partial class PlantedIds
{
    public const long Base = 4611686018427387904;

    public static long Of(long n)
    {
        return Base + n;
    }

    public static bool IsPlanted(long id)
    {
        return id >= Base;
    }
}

/// <summary>Las tres etapas (§5.16).</summary>
public sealed partial class TreeStage : DartEnum
{
    public static readonly TreeStage Sprout = new("sprout", 0);
    public static readonly TreeStage Sapling = new("sapling", 1);
    public static readonly TreeStage Adult = new("adult", 2);

    public static readonly DartList<TreeStage> Values = DartList<TreeStage>.Unmodifiable(new TreeStage[] { Sprout, Sapling, Adult });

    private TreeStage(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>Números del crecimiento (§5.16).</summary>
public static partial class PlantTuning
{
    /// <summary>Segundos «de crecer» hasta el árbol entero.</summary>
    public const double GrowSec = 1200.0;
    /// <summary>Ritmo regado y seco.</summary>
    public const double WetRate = 1.0;
    /// <summary>Ritmo regado y seco.</summary>
    public const double DryRate = 0.4;
    /// <summary>Cuánto queda mojado tras regar (como la huerta, `granja.md` §4.4).</summary>
    public const double WetSec = 240.0;
    /// <summary>Donde termina el brote (fracción del crecimiento).</summary>
    public const double SproutEnd = 0.25;
    /// <summary>
    /// Tramo del paso entre etapas (fracción del crecimiento): el brote se
    /// achica en [sproutEnd] ± [blend] y el arbolito sube al árbol entero en
    /// el último [adultBlend].
    /// </summary>
    public const double Blend = 0.03;
    /// <summary>
    /// Tramo del paso entre etapas (fracción del crecimiento): el brote se
    /// achica en [sproutEnd] ± [blend] y el arbolito sube al árbol entero en
    /// el último [adultBlend].
    /// </summary>
    public const double AdultBlend = 0.06;
    /// <summary>
    /// Tamaño del arbolito al nacer y al final de su etapa (del árbol
    /// entero).
    /// </summary>
    public const double SaplingFrom = 0.25;
    /// <summary>
    /// Tamaño del arbolito al nacer y al final de su etapa (del árbol
    /// entero).
    /// </summary>
    public const double SaplingTo = 0.55;
    /// <summary>Separación mínima entre plantados y otras cosas (u).</summary>
    public const double MinGap = 1.5;
    /// <summary>Tope por mundo.</summary>
    public const long MaxPerWorld = 200;
}

/// <summary>
/// Un árbol plantado (§5.16). Su crecimiento sale de [plantedAt] y de los
/// ratos regados ([wet]): nada avanza cuadro a cuadro, así que crece
/// aunque nadie esté cerca y todas las PCs ven lo mismo.
/// </summary>
public partial class PlantedTree
{
    public readonly long Id;
    /// <summary>Especie (índice de `PlantKind`).</summary>
    public readonly long Kind;
    public readonly Vector3 Position;
    public readonly Vector3 Up;
    public readonly double Yaw;
    public readonly double PlantedAt;
    public readonly string Author;
    /// <summary>Ratos mojado (desde, hasta), en hora del mundo.</summary>
    public readonly DartList<(double, double)> Wet;

    public PlantedTree(long id, long kind, Vector3 position, Vector3 up, double yaw, double plantedAt, string author = "", DartList<(double, double)> wet = null)
    {
        this.Id = id;
        this.Kind = kind;
        this.Position = position;
        this.Up = up;
        this.Yaw = yaw;
        this.PlantedAt = plantedAt;
        this.Author = author;
        this.Wet = wet ?? new DartList<(double, double)>();
    }

    /// <summary>Segundos «de crecer» a la hora [now].</summary>
    public double Grown(double now)
    {
        double span = now - PlantedAt;
        if (span <= 0L)
        {
            return 0.0;
        }
        double wetTime = 0.0;
        foreach (var it2_ in Wet)
        {
            double a = it2_.Item1;
            double b = it2_.Item2;
            double lo = System.Math.Max(a, PlantedAt);
            double hi = System.Math.Min(b, now);
            if (hi > lo)
            {
                wetTime += hi - lo;
            }
        }
        wetTime = System.Math.Min(wetTime, span);
        return wetTime * PlantTuning.WetRate + (span - wetTime) * PlantTuning.DryRate;
    }

    /// <summary>0..1 hasta el árbol entero.</summary>
    public double Growth(double now)
    {
        return D.Clamp((double)(Grown(now) / PlantTuning.GrowSec), 0.0, 1.0);
    }

    public TreeStage Stage(double now)
    {
        double g = Growth(now);
        if (g >= 1L)
        {
            return TreeStage.Adult;
        }
        return (g < PlantTuning.SproutEnd) ? TreeStage.Sprout : TreeStage.Sapling;
    }

    public bool IsAdult(double now)
    {
        return Stage(now) == TreeStage.Adult;
    }

    public bool WetAt(double now)
    {
        return Wet.Any(((double, double) w) => now >= w.Item1 && now < w.Item2);
    }

    /// <summary>
    /// Moja desde [now] por [PlantTuning.wetSec] (junta con el rato que
    /// corre).
    /// </summary>
    public void Water(double now)
    {
        double end = now + PlantTuning.WetSec;
        if (Wet.IsNotEmpty && (((double, double))(object)Wet.Last).Item2 >= now)
        {
            (double, double) last = Wet.RemoveLast();
            Wet.Add((last.Item1, System.Math.Max(last.Item2, end)));
        }
        else
        {
            Wet.Add((now, end));
        }
        // Solo los últimos 32 ratos (el resto ya está contado en el pasado
        // lejano: se junta en uno).
        if (Wet.Length > 32)
        {
            (double, double) a = Wet.RemoveAt(0L);
            (double, double) b = Wet.RemoveAt(0L);
            Wet.Insert(0L, (a.Item1, a.Item1 + (a.Item2 - a.Item1) + (b.Item2 - b.Item1)));
        }
    }

    /// <summary>
    /// Cómo se ve a [now]: el tamaño del brote (1 entero, 0 nada) y el del
    /// árbol (fracción del árbol entero; 0 nada). Sin cortes: entre etapa y
    /// etapa cambia en un tramo corto con suavizado (§5.16).
    /// </summary>
    public (double Sprout, double Tree) Look(double now)
    {
        return LookAt(Growth(now));
    }

    public static (double Sprout, double Tree) LookAt(double g)
    {
        const double e = 0.25;
        const double b = 0.03;
        // El brote: nace con fundido (los primeros 5 %) y se va al pasar a
        // arbolito.
        double born = _smooth(g / 0.05);
        double sprout = born * (1L - _smooth((g - (e - b)) / (2L * b)));
        // El arbolito: nace en el mismo tramo, crece despacio y al final sube
        // al árbol entero.
        double enter = _smooth((g - (e - b)) / (2L * b));
        const double a0 = 0.94;
        double k = D.Clamp((double)((g - e) / (a0 - e)), 0.0, 1.0);
        double tree = PlantTuning.SaplingFrom + (PlantTuning.SaplingTo - PlantTuning.SaplingFrom) * k;
        tree += (1L - PlantTuning.SaplingTo) * _smooth((g - a0) / (1L - a0));
        return (Sprout: sprout, Tree: enter * tree);
    }

    public static double _smooth(double x)
    {
        double t = D.Clamp((double)x, 0.0, 1.0);
        return t * t * (3L - 2L * t);
    }

    public DartMap<string, object> ToJson()
    {
        return new DartMap<string, object>
        {
            { "i", Id },
            { "e", Kind },
            { "p", DartList<double>.Of(new double[] { Position.X, Position.Y, Position.Z }) },
            { "u", DartList<double>.Of(new double[] { Up.X, Up.Y, Up.Z }) },
            { "g", Yaw },
            { "t", PlantedAt },
            { "j", Author },
            { "w", D.Build(new DartList<DartList<double>>(), l3_ =>
            {
                foreach (var it4_ in Wet)
                {
                    double a = it4_.Item1;
                    double b = it4_.Item2;
                    l3_.Add(DartList<double>.Of(new double[] { a, b }));
                }
            }) },
        };
    }

    public static PlantedTree FromJson(DartMap<string, object> j)
    {
        Vector3 v(object o)
        {
            var l = (D.AsList<object>(o)) ?? DartList<object>.Unmodifiable(new object[] { 0L, 0L, 0L });
            return Vector3.Create((D.Num(l[0])), (D.Num(l[1])), (D.Num(l[2])));
        }
        return new PlantedTree(id: D.ToInt((D.Num(j["i"]))), kind: ((D.NumOrNull(j["e"])) is { } t5_ ? D.ToInt(t5_) : default(long?)) ?? 1, position: v(j["p"]), up: v(j["u"]), yaw: ((D.NumOrNull(j["g"])) is { } t6_ ? t6_ : default(double?)) ?? 0.0, plantedAt: ((D.NumOrNull(j["t"])) is { } t7_ ? t7_ : default(double?)) ?? 0.0, author: ((string)j["j"]) ?? "", wet: D.Build(new DartList<(double, double)>(), l8_ =>
        {
            foreach (var w in (D.AsList<object>(j["w"])) ?? new DartList<object>())
            {
                l8_.Add(((D.Num((D.AsList<object>(w))[0])), (D.Num(D.AsList<object>(w)[1]))));
            }
        }));
    }
}
