#nullable disable
using Worldloom.Features.Inventory.Domain;
using Worldloom.Features.Stations.Domain;
using M = System.Math;
namespace Worldloom.Features.Combat.Domain;

/// <summary>Las formas de escudo (`forja_y_hechizos.md` §2.6).</summary>
public enum ShieldShape { None, Buckler, Round, Kite, Tower }

/// <summary>
/// Una espada a la medida (`forja_y_hechizos.md` §2.5). La receta es el id del
/// objeto: «forja_» y ocho cifras. Se guarda, viaja y se dibuja solo con eso.
/// </summary>
public sealed record ForgedBlade(int Long, int Wide, int Curve, int Grip, int Guard, int Wrap, int Metal, ShieldShape Shield)
{
    public const string Prefix = "forja_";
    /// <summary>Cuántos pasos tiene cada cosa que se elige, en el orden del id.</summary>
    public static readonly int[] Steps = [9, 5, 5, 2, 3, 3, 4, 5];
    /// <summary>La espada de siempre: pesa 1.</summary>
    public static readonly ForgedBlade Plain = new(3, 2, 0, 0, 0, 0, 3, ShieldShape.None);
    /// <summary>Por debajo de este peso cambian los golpes (§2.5).</summary>
    public const double Nimble = 0.85;

    /// <summary>De qué es la hoja: el objeto que gasta, su peso y su filo. El filo cambia poco: no hay escalera de armas.</summary>
    static readonly (string Item, string Name, double Heavy, double Sharp)[] Metals =
    [
        ("madera", "madera", 0.9, 0.97), ("hueso", "hueso", 0.88, 0.98), (MetalItems.LingoteCobre, "cobre", 1.08, 1.0), (MetalItems.LingoteHierro, "hierro", 1, 1.02),
    ];
    static readonly string[] Wraps = ["cuero", "madera", "cuerda"];

    /// <summary>La hoja en unidades de la malla: del puño a la punta sin el mango, y medio ancho.</summary>
    public double BladeLength => 0.055 + 0.0145 * Long;
    public double HalfWidth => 0.0045 + 0.00185 * Wide;
    /// <summary>Cuánto se corre la punta hacia el lomo.</summary>
    public double Bend => BladeLength * 0.062 * Curve;
    public bool TwoHanded => Grip == 1;

    /// <summary>1 es la espada de siempre; de 0,45 a 2,2.</summary>
    public double Weight
    {
        get
        {
            double w = BladeLength / Plain.BladeLength * M.Pow(HalfWidth / Plain.HalfWidth, 1.5) * Metals[Metal].Heavy;
            return M.Clamp(w + (TwoHanded ? 0.04 : 0) - (Guard == 2 ? 0.03 : 0), 0.45, 2.2);
        }
    }

    public bool IsNimble => Weight < Nimble;

    /// <summary>De liviana a pesada pasando por 1, parejo en cada mitad.</summary>
    static double By(double w, double light, double mid, double heavy) =>
        w <= 1 ? light + (mid - light) * (M.Log(w / 0.45) / M.Log(1 / 0.45)) : mid + (heavy - mid) * (M.Log(w) / M.Log(2.2));

    /// <summary>Lo que cambia un escudo: lo que pasa, la estamina, el parry y la rapidez del arma (§2.6).</summary>
    public static (double Pass, double Stamina, double Parry, double Speed) ShieldStats(ShieldShape s) => s switch
    {
        ShieldShape.Buckler => (0.14, 0.75, 0.16, 1),
        ShieldShape.Round => (0.05, 0.5, 0.12, 0.97),
        ShieldShape.Kite => (0.04, 0.45, 0.10, 0.93),
        ShieldShape.Tower => (0.02, 0.35, 0.07, 0.86),
        _ => (1, 1, 0, 1),
    };

    public WeaponProfile Profile
    {
        get
        {
            double w = Weight, speed = By(w, 1.28, 1, 0.7);
            var (pass, stamina, parry) = (By(w, 0.5, 0.33, 0.2), By(w, 1.45, 1.1, 0.8), By(w, 0.26, 0.19, 0.10));
            if (Shield != ShieldShape.None)
            {
                var s = ShieldStats(Shield);
                (pass, stamina, parry) = (s.Pass, s.Stamina, s.Parry);
                speed *= s.Speed;
            }
            // El daño por segundo es parejo (lo cuida `ForjaTest`): la liviana cansa
            // menos y pega seguido, la pesada pega fuerte.
            double tired = By(w, 0.6, 1, 1.4), damage = By(w, 6.8, 7.2, 8.8) * Metals[Metal].Sharp;
            return new WeaponProfile(id: Id, damage: damage, speed: speed, reach: 0.31 + 15.7 * BladeLength, arcDeg: By(w, 95, 100, 130),
                poise: By(w, 0.8, 1.5, 3), blockPass: pass, kind: Shield != ShieldShape.None ? WeaponKind.Shield : TwoHanded ? WeaponKind.TwoHand : WeaponKind.OneHand,
                parryWindow: parry, blockStamina: stamina, staminaMult: tired, sweepScale: By(w, 1, 1, 1.3))
            { Nimble = IsNimble, ParryPoise = IsNimble && Shield == ShieldShape.None ? 35 : WildPosture.ParryPoise };
        }
    }

    /// <summary>Largo y ancho de vista, del puño a la punta (u): lo mismo que se dibuja en la mano (`RealBlade`).</summary>
    public double SeenLength => (0.018 + BladeLength) * 1.92;

    // ── Id ─────────────────────────────────────────────────────────────

    int[] Digits => [Long, Wide, Curve, Grip, Guard, Wrap, Metal, (int)Shield];
    public string Id => Prefix + string.Concat(Digits);

    /// <summary>La hoja de [id]; null si no es de la forja o tiene una cifra que no existe.</summary>
    public static ForgedBlade Parse(string id)
    {
        if (id is null || id.Length != Prefix.Length + 8 || !id.StartsWith(Prefix, System.StringComparison.Ordinal)) return null;
        var d = new int[8];
        for (var i = 0; i < 8; i++)
        {
            d[i] = id[Prefix.Length + i] - '0';
            if (d[i] < 0 || d[i] >= Steps[i]) return null;
        }
        // Las dos manos en el mango: no queda una para el escudo.
        if (d[3] == 1 && d[7] != 0) return null;
        return new(d[0], d[1], d[2], d[3], d[4], d[5], d[6], (ShieldShape)d[7]);
    }

    /// <summary>La misma hoja con [step] en lo que se elige en el lugar [what]; lo que choca se acomoda solo.</summary>
    public ForgedBlade With(int what, int step)
    {
        var d = Digits;
        d[what] = M.Clamp(step, 0, Steps[what] - 1);
        if (d[3] == 1 && d[7] != 0) d[what == 3 ? 7 : 3] = 0;
        return new(d[0], d[1], d[2], d[3], d[4], d[5], d[6], (ShieldShape)d[7]);
    }

    public int this[int what] => Digits[what];

    // ── Objeto y receta ────────────────────────────────────────────────

    /// <summary>El nombre sale de la forma, no de un botón.</summary>
    public string Name
    {
        get
        {
            var kind = Long <= 1 ? "Daga"
                : Curve >= 2 && Wide <= 1 && Long >= 4 && TwoHanded ? "Katana"
                : Curve >= 2 ? "Sable"
                : Weight >= 1.6 ? "Mandoble"
                : Wide >= 3 ? "Espadón"
                : Wide == 0 ? "Estoque"
                : "Espada";
            return $"{kind} de {Metals[Metal].Name}{ShieldName(Shield)}";
        }
    }

    /// <summary>Cómo se siente, en una línea.</summary>
    public string Feel => (Weight < Nimble ? "Ligera: ataca rápido y hace mejor parry, pero bloquea poco"
        : Weight < 1.3 ? "Equilibrada"
        : "Pesada: ataca lento, hace más daño y bloquea bien")
        + Shield switch
        {
            ShieldShape.None => ".",
            ShieldShape.Buckler => ". El broquel es el mejor escudo para hacer parry.",
            ShieldShape.Tower => ". El escudo torre bloquea casi todo, pero te hace más lento.",
            _ => ". El escudo bloquea casi todo el daño.",
        };

    static string ShieldName(ShieldShape s) => s switch
    {
        ShieldShape.Buckler => " y broquel",
        ShieldShape.Round => " y escudo redondo",
        ShieldShape.Kite => " y escudo cometa",
        ShieldShape.Tower => " y escudo torre",
        _ => "",
    };

    static readonly System.Collections.Concurrent.ConcurrentDictionary<string, (ForgedBlade Blade, ItemDef Item, WeaponProfile Weapon, Recipe Recipe)> _known = new();
    static (ForgedBlade Blade, ItemDef Item, WeaponProfile Weapon, Recipe Recipe)? Known(string id)
    {
        if (id is null || !id.StartsWith(Prefix, System.StringComparison.Ordinal)) return null;
        if (_known.TryGetValue(id, out var k)) return k;
        if (Parse(id) is not { } b) return null;
        return _known[id] = (b, new ItemDef(id, b.Name, ItemKind.Tool), b.Profile, b.Recipe);
    }

    public static ForgedBlade Of(string id) => Known(id)?.Blade;
    public static ItemDef ItemOf(string id) => Known(id)?.Item;
    public static WeaponProfile WeaponOf(string id) => Known(id)?.Weapon;
    public static Recipe RecipeOf(string id) => Known(id)?.Recipe;

    /// <summary>El escudo que se ve con el arma [id]: el de siempre es el redondo.</summary>
    public static ShieldShape ShieldOf(string id) => Of(id)?.Shield ?? (id == CombatItems.EspadaEscudo ? ShieldShape.Round : ShieldShape.None);

    /// <summary>Más grande, más material; el escudo se suma.</summary>
    Recipe Recipe
    {
        get
        {
            var need = new DartMap<string, long>();
            void Add(string item, long n) => need[item] = (need.Get(item) ?? 0) + n;
            var bars = M.Clamp((long)M.Round(0.6 + 1.9 * Weight), 2, 5);
            Add(Metals[Metal].Item, Metal <= 1 ? bars + 1 : bars);
            Add(Wraps[Wrap], TwoHanded ? 2 : 1);
            var (wood, hide) = Shield switch
            {
                ShieldShape.Buckler => (2, 1), ShieldShape.Round => (4, 2), ShieldShape.Kite => (5, 2), ShieldShape.Tower => (7, 3), _ => (0, 0),
            };
            if (wood > 0) { Add("madera", wood); Add("cuero", hide); }
            return new Recipe(result: Id, ingredients: need, learnedBy: new DartSet<string>(), group: RecipeGroup.Tools, station: StationOfRecipes.Anvil);
        }
    }
}
