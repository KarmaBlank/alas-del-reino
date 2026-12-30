// Traducido de features/cooking/domain/cooking.dart.
#nullable disable
namespace Worldloom.Features.Cooking.Domain;


/// <summary>Qué hace un plato.</summary>
public sealed partial class MealEffectKind : DartEnum
{
    /// <summary>Vida 2× más rápido (jugador).</summary>
    public static readonly MealEffectKind Regen = new("regen", 0);
    /// <summary>Oxígeno ×2 bajo el agua (jugador).</summary>
    public static readonly MealEffectKind Breath = new("breath", 1);
    /// <summary>Halo de luz de noche (jugador).</summary>
    public static readonly MealEffectKind NightSight = new("nightSight", 2);
    /// <summary>
    /// Estamina del boost de Shift (criatura): dura más y recarga más
    /// rápido, en fracción (0,25 = +25 %). La estamina de las monturas la
    /// hace Criaturas; hoy se lee en `WorldGame.creatureMeals`.
    /// </summary>
    public static readonly MealEffectKind Stamina = new("stamina", 3);
    /// <summary>Rapidez montada (criatura), en fracción: el boost y la carrera.</summary>
    public static readonly MealEffectKind Speed = new("speed", 4);
    /// <summary>Ataque en pelea (criatura), en fracción del daño.</summary>
    public static readonly MealEffectKind Strength = new("strength", 5);
    /// <summary>Aguante en pelea (criatura): fracción del daño que no le entra.</summary>
    public static readonly MealEffectKind Endurance = new("endurance", 6);

    public static readonly DartList<MealEffectKind> Values = DartList<MealEffectKind>.Unmodifiable(new MealEffectKind[] { Regen, Breath, NightSight, Stamina, Speed, Strength, Endurance });

    private MealEffectKind(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>Un efecto con su fuerza y duración.</summary>
public partial class MealEffect
{
    public readonly MealEffectKind Kind;
    public readonly double Seconds;
    /// <summary>Fracción (0,2 = +20 %) para las de criatura.</summary>
    public readonly double Amount;

    public MealEffect(MealEffectKind kind, double seconds = 0.0, double amount = 0.0)
    {
        this.Kind = kind;
        this.Seconds = seconds;
        this.Amount = amount;
    }
}

/// <summary>Dónde se cocina (§6.1).</summary>
public sealed partial class CookMethod : DartEnum
{
    /// <summary>En un palo sobre la fogata, girándolo (§6.3).</summary>
    public static readonly CookMethod Skewer = new("skewer", 0);
    /// <summary>En la olla, echando y revolviendo (§6.4).</summary>
    public static readonly CookMethod Pot = new("pot", 1);

    public static readonly DartList<CookMethod> Values = DartList<CookMethod>.Unmodifiable(new CookMethod[] { Skewer, Pot });

    private CookMethod(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>Cómo salió un plato (§6.2).</summary>
public sealed partial class DishGrade : DartEnum
{
    /// <summary>Todavía crudo: no sale plato (vuelve el ingrediente).</summary>
    public static readonly DishGrade Raw = new("raw", 0);
    /// <summary>Quemado o pegado: se come igual, rinde la mitad.</summary>
    public static readonly DishGrade Burnt = new("burnt", 1);
    /// <summary>Bien hecho.</summary>
    public static readonly DishGrade Normal = new("normal", 2);
    /// <summary>En su punto justo: dura y rinde 1,5×.</summary>
    public static readonly DishGrade Fine = new("fine", 3);

    public static readonly DartList<DishGrade> Values = DartList<DishGrade>.Unmodifiable(new DishGrade[] { Raw, Burnt, Normal, Fine });

    private DishGrade(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>
/// Un plato (§6.1). [ingredients] usa ids de objetos o la etiqueta `#pez`
/// (cualquier pez).
/// </summary>
public partial class DishDef
{
    public readonly string Id;
    public readonly string Name;
    public readonly DartMap<string, long> Ingredients;
    public readonly CookMethod Method;
    /// <summary>Lo que le hace al jugador si lo come.</summary>
    public readonly DartList<MealEffect> Player;
    /// <summary>Lo que le hace a la montura o a la compañera si se lo das.</summary>
    public readonly DartList<MealEffect> Creature;
    /// <summary>Color del plato (ícono y olla).</summary>
    public readonly long Color;

    public DishDef(string id, string name, DartMap<string, long> ingredients, CookMethod method, DartList<MealEffect> player, DartList<MealEffect> creature, long color = 4291398478)
    {
        this.Id = id;
        this.Name = name;
        this.Ingredients = ingredients;
        this.Method = method;
        this.Player = player;
        this.Creature = creature;
        this.Color = color;
    }

    public string FineId
    {
        get => $"{Id}_fino";
    }

    public string BurntId
    {
        get => $"{Id}_quemado";
    }

    public string IdFor(DishGrade g)
    {
        return ((string)(g switch
        {
            var c1_ when c1_ == DishGrade.Fine => FineId,
            var c2_ when c2_ == DishGrade.Burnt => BurntId,
            _ => Id,
        }));
    }
}

public static partial class Dishes
{
    public const string FishTag = "#pez";
    public static readonly DartList<DishDef> All = DartList<DishDef>.Unmodifiable(new DishDef[]
    {
        new DishDef("pescado_asado", "Pescado asado", new DartMap<string, long> { { FishTag, 1L } }, method: CookMethod.Skewer, player: DartList<MealEffect>.Unmodifiable(new MealEffect[] { new MealEffect(MealEffectKind.Regen, seconds: 180.0) }), creature: DartList<MealEffect>.Unmodifiable(new MealEffect[]
        {
            new MealEffect(MealEffectKind.Stamina, seconds: 180.0, amount: 0.25),
        }), color: 0xFFC98B4EL),
        new DishDef("brocheta", "Brocheta de caza", new DartMap<string, long> { { "carne", 1L } }, method: CookMethod.Skewer, player: DartList<MealEffect>.Unmodifiable(new MealEffect[] { new MealEffect(MealEffectKind.Regen, seconds: 180.0) }), creature: DartList<MealEffect>.Unmodifiable(new MealEffect[]
        {
            new MealEffect(MealEffectKind.Strength, seconds: 180.0, amount: 0.15),
        }), color: 0xFF8E4A32L),
        new DishDef("sopa_pescador", "Sopa del pescador", new DartMap<string, long> { { FishTag, 2L }, { "hoja", 2L } }, method: CookMethod.Pot, player: DartList<MealEffect>.Unmodifiable(new MealEffect[] { new MealEffect(MealEffectKind.Breath, seconds: 300.0) }), creature: DartList<MealEffect>.Unmodifiable(new MealEffect[]
        {
            new MealEffect(MealEffectKind.Speed, seconds: 300.0, amount: 0.1),
            new MealEffect(MealEffectKind.Stamina, seconds: 300.0, amount: 0.15),
        }), color: 0xFFB7C99AL),
        new DishDef("guiso_cazador", "Guiso del cazador", new DartMap<string, long> { { "carne", 2L }, { "baya", 3L } }, method: CookMethod.Pot, player: DartList<MealEffect>.Unmodifiable(new MealEffect[] { new MealEffect(MealEffectKind.Regen, seconds: 300.0) }), creature: DartList<MealEffect>.Unmodifiable(new MealEffect[]
        {
            new MealEffect(MealEffectKind.Stamina, seconds: 300.0, amount: 0.25),
            new MealEffect(MealEffectKind.Endurance, seconds: 300.0, amount: 0.15),
        }), color: 0xFF9C4F3AL),
        new DishDef("caldo_hueso", "Caldo de hueso", new DartMap<string, long> { { "hueso", 2L }, { "hoja", 2L } }, method: CookMethod.Pot, player: new DartList<MealEffect>(), creature: DartList<MealEffect>.Unmodifiable(new MealEffect[]
        {
            new MealEffect(MealEffectKind.Strength, seconds: 300.0, amount: 0.15),
            new MealEffect(MealEffectKind.Endurance, seconds: 300.0, amount: 0.1),
        }), color: 0xFFE2C98EL),
        new DishDef("tortilla", "Tortilla silvestre", new DartMap<string, long> { { "huevo", 2L }, { "baya", 1L } }, method: CookMethod.Pot, player: DartList<MealEffect>.Unmodifiable(new MealEffect[]
        {
            new MealEffect(MealEffectKind.NightSight, seconds: 300.0),
        }), creature: DartList<MealEffect>.Unmodifiable(new MealEffect[]
        {
            new MealEffect(MealEffectKind.Speed, seconds: 300.0, amount: 0.15),
        }), color: 0xFFF2CF5AL),
        new DishDef("pan", "Pan de palo", new DartMap<string, long> { { "harina", 1L } }, method: CookMethod.Skewer, player: DartList<MealEffect>.Unmodifiable(new MealEffect[] { new MealEffect(MealEffectKind.Regen, seconds: 150.0) }), creature: DartList<MealEffect>.Unmodifiable(new MealEffect[]
        {
            new MealEffect(MealEffectKind.Stamina, seconds: 150.0, amount: 0.15),
        }), color: 0xFFD9A55EL),
        new DishDef("papa_asada", "Papa asada", new DartMap<string, long> { { "papa_piedra", 1L } }, method: CookMethod.Skewer, player: DartList<MealEffect>.Unmodifiable(new MealEffect[] { new MealEffect(MealEffectKind.Regen, seconds: 150.0) }), creature: DartList<MealEffect>.Unmodifiable(new MealEffect[]
        {
            new MealEffect(MealEffectKind.Endurance, seconds: 150.0, amount: 0.1),
        }), color: 0xFFB0763CL),
        new DishDef("calabaza_asada", "Calabaza asada", new DartMap<string, long> { { "calabaza_sendero", 1L } }, method: CookMethod.Skewer, player: DartList<MealEffect>.Unmodifiable(new MealEffect[]
        {
            new MealEffect(MealEffectKind.NightSight, seconds: 200.0),
        }), creature: DartList<MealEffect>.Unmodifiable(new MealEffect[]
        {
            new MealEffect(MealEffectKind.Stamina, seconds: 150.0, amount: 0.2),
        }), color: 0xFFD97A2AL),
        new DishDef("guiso_verduras", "Guiso de verduras", new DartMap<string, long> { { "papa_piedra", 1L }, { "nabo_claro", 1L }, { "cebolla_cobre", 1L } }, method: CookMethod.Pot, player: DartList<MealEffect>.Unmodifiable(new MealEffect[] { new MealEffect(MealEffectKind.Regen, seconds: 360.0) }), creature: DartList<MealEffect>.Unmodifiable(new MealEffect[]
        {
            new MealEffect(MealEffectKind.Stamina, seconds: 360.0, amount: 0.25),
        }), color: 0xFFA9B86AL),
        new DishDef("estofado", "Estofado", new DartMap<string, long> { { "carne", 1L }, { "papa_piedra", 1L }, { "nabo_claro", 1L } }, method: CookMethod.Pot, player: DartList<MealEffect>.Unmodifiable(new MealEffect[] { new MealEffect(MealEffectKind.Regen, seconds: 420.0) }), creature: DartList<MealEffect>.Unmodifiable(new MealEffect[]
        {
            new MealEffect(MealEffectKind.Strength, seconds: 360.0, amount: 0.2),
            new MealEffect(MealEffectKind.Endurance, seconds: 360.0, amount: 0.15),
        }), color: 0xFF8A4B2EL),
        new DishDef("sopa_calabaza", "Sopa de calabaza", new DartMap<string, long> { { "calabaza_sendero", 2L } }, method: CookMethod.Pot, player: DartList<MealEffect>.Unmodifiable(new MealEffect[] { new MealEffect(MealEffectKind.Breath, seconds: 360.0) }), creature: DartList<MealEffect>.Unmodifiable(new MealEffect[]
        {
            new MealEffect(MealEffectKind.Speed, seconds: 300.0, amount: 0.15),
        }), color: 0xFFE89A3AL),
        new DishDef("pastel_frutilla", "Pastel de frutilla", new DartMap<string, long> { { "harina", 1L }, { "huevo", 1L }, { "leche", 1L }, { "frutilla_rocio", 2L } }, method: CookMethod.Pot, player: DartList<MealEffect>.Unmodifiable(new MealEffect[]
        {
            new MealEffect(MealEffectKind.Regen, seconds: 480.0),
            new MealEffect(MealEffectKind.NightSight, seconds: 480.0),
        }), creature: DartList<MealEffect>.Unmodifiable(new MealEffect[]
        {
            new MealEffect(MealEffectKind.Speed, seconds: 480.0, amount: 0.2),
            new MealEffect(MealEffectKind.Stamina, seconds: 480.0, amount: 0.3),
        }), color: 0xFFE8838EL),
    });
    /// <summary>
    /// La harina (`fauna_por_planeta.md` §4): trigo molido en la mesa.
    /// Cuenta como cultivo.
    /// </summary>
    public const string Harina = "harina";
    /// <summary>Cuánto más llena un plato con cultivos (`fauna_por_planeta.md` §4).</summary>
    public const double CropFill = 1.5;

    /// <summary>Cuánto rinde (tiempo y fuerza) cada punto.</summary>
    public static double Factor(DishGrade g)
    {
        return ((double)(g switch
        {
            var c4_ when c4_ == DishGrade.Fine => 1.5,
            var c5_ when c5_ == DishGrade.Burnt => 0.5,
            var c6_ when c6_ == DishGrade.Normal => 1.0,
            var c7_ when c7_ == DishGrade.Raw => 0.0,
        }));
    }

    /// <summary>Si [d] lleva algún cultivo de la huerta.</summary>
    public static bool HasCrop(DishDef d)
    {
        return d.Ingredients.Keys.Any((string k) => (k == Harina) || (Plants.Of(k) is not null));
    }

    /// <summary>Cuánto llena [d] hecho así, en platos (× `PlayerHunger.dish`).</summary>
    public static double Fill(DishDef d, DishGrade g)
    {
        return Factor(g) * (HasCrop(d) ? (double)(CropFill) : (double)(1L));
    }

    /// <summary>
    /// Lo que se puede echar a la olla: lo que pide alguna receta de olla
    /// (los peces los mira quien llama, con el catálogo).
    /// </summary>
    public static bool PotIngredient(string id)
    {
        return All.Any((DishDef d) => (d.Method == CookMethod.Pot) && d.Ingredients.ContainsKey(id));
    }

    /// <summary>Color crudo en el palo de un cultivo (null si no es uno).</summary>
    public static long? RawColorOf(string food)
    {
        return ((long?)(food switch
        {
            "papa_piedra" => 0xC9B48AL,
            "calabaza_sendero" => 0xF0A040L,
            var c8_ when c8_ == Harina => 0xEFE3C8L,
            _ => null,
        }));
    }

    public static DishDef ById(string id)
    {
        foreach (var d in All)
        {
            if (d.Id == id)
            {
                return d;
            }
        }
        return null;
    }

    /// <summary>El plato de un objeto y cómo salió.</summary>
    public static (DishDef, DishGrade)? OfItem(string itemId)
    {
        foreach (var d in All)
        {
            if (d.Id == itemId)
            {
                return (d, DishGrade.Normal);
            }
            if (d.FineId == itemId)
            {
                return (d, DishGrade.Fine);
            }
            if (d.BurntId == itemId)
            {
                return (d, DishGrade.Burnt);
            }
        }
        return null;
    }

    /// <summary>El plato del palo para [food] (un pez o carne), o null.</summary>
    public static DishDef ForSkewer(string food, bool isFish)
    {
        if (isFish)
        {
            return ById("pescado_asado");
        }
        foreach (var d in All)
        {
            if ((d.Method == CookMethod.Skewer) && (d.Ingredients.Length == 1) && (((string)(object)d.Ingredients.Keys.Single) == food))
            {
                return d;
            }
        }
        return null;
    }
}

/// <summary>Un efecto activo: cuánto le queda y su fuerza.</summary>
public partial class ActiveMeal
{
    public readonly MealEffectKind Kind;
    public double Left;
    public double Amount;
    /// <summary>Para saber cuál es el más viejo.</summary>
    public long Order;

    public ActiveMeal(MealEffectKind kind, double left, double amount, long order)
    {
        this.Kind = kind;
        this.Left = left;
        this.Amount = amount;
        this.Order = order;
    }
}

/// <summary>
/// Efectos activos de quien come (§6.5): el jugador, la montura o la
/// compañera, cada uno con los suyos. El mismo efecto no se suma: se
/// renueva al mayor tiempo y fuerza. Hasta [maxActive] a la vez; uno nuevo
/// reemplaza al más viejo.
/// </summary>
public partial class MealBuffs
{
    public const long MaxActive = 4;
    public readonly DartList<ActiveMeal> Active = new DartList<ActiveMeal>();
    public long _order = 0;
    /// <summary>Sube con cada cambio (para la UI y el coop).</summary>
    public long Revision = 0;

    /// <summary>
    /// Lo de [dish] para el jugador ([creature] false) o para una criatura,
    /// con el rinde de [grade]. Devuelve los efectos que tomó.
    /// </summary>
    public DartList<MealEffect> Eat(DishDef dish, DishGrade grade = null, bool creature = false)
    {
        grade ??= DishGrade.Normal;
        double k = Dishes.Factor(grade);
        DartList<MealEffect> list = creature ? dish.Creature : dish.Player;
        foreach (var e in list)
        {
            _apply(e.Kind, e.Seconds * k, e.Amount * k);
        }
        Revision++;
        return list;
    }

    public void _apply(MealEffectKind kind, double seconds, double amount)
    {
        foreach (var a in Active)
        {
            if (a.Kind == kind)
            {
                a.Left = System.Math.Max(a.Left, seconds);
                a.Amount = System.Math.Max(a.Amount, amount);
                a.Order = _order++;
                return;
            }
        }
        if (Active.Length >= MaxActive)
        {
            Active.Sort((ActiveMeal a, ActiveMeal b) => D.Compare(a.Order, b.Order));
            Active.RemoveAt(0L);
        }
        Active.Add(new ActiveMeal(kind, seconds, amount, _order++));
    }

    public void Step(double dt)
    {
        if (Active.IsEmpty)
        {
            return;
        }
        long before = Active.Length;
        foreach (var a in Active)
        {
            a.Left -= dt;
        }
        Active.RemoveWhere((ActiveMeal a) => a.Left <= 0L);
        if (Active.Length != before)
        {
            Revision++;
        }
    }

    public bool Has(MealEffectKind k)
    {
        return Active.Any((ActiveMeal a) => a.Kind == k);
    }

    public double AmountOf(MealEffectKind k)
    {
        foreach (var a in Active)
        {
            if (a.Kind == k)
            {
                return a.Amount;
            }
        }
        return 0.0;
    }

    /// <summary>× de la recuperación de vida (2 con el efecto).</summary>
    public double RegenMultiplier
    {
        get => Has(MealEffectKind.Regen) ? 2.0 : 1.0;
    }

    /// <summary>× del oxígeno (2 con la sopa).</summary>
    public double BreathMultiplier
    {
        get => Has(MealEffectKind.Breath) ? 2.0 : 1.0;
    }

    public bool NightSight
    {
        get => Has(MealEffectKind.NightSight);
    }

    /// <summary>Criatura (§6.5): fracciones que leen la montura y la pelea.</summary>
    public double Stamina
    {
        get => AmountOf(MealEffectKind.Stamina);
    }

    public double Speed
    {
        get => AmountOf(MealEffectKind.Speed);
    }

    public double Strength
    {
        get => AmountOf(MealEffectKind.Strength);
    }

    public double Endurance
    {
        get => AmountOf(MealEffectKind.Endurance);
    }

    public DartList<object> ToJson()
    {
        return D.Build(new DartList<object>(), l10_ =>
        {
            foreach (var a in Active)
            {
                l10_.Add(D.Build(new DartMap<string, object>(), l11_ =>
                {
                    l11_["k"] = a.Kind.EnumName;
                    l11_["t"] = a.Left;
                    if (a.Amount > 0L)
                    {
                        l11_["a"] = a.Amount;
                    }
                }));
            }
        });
    }

    public void LoadJson(object data)
    {
        Active.Clear();
        if (!(D.IsList(data)))
        {
            return;
        }
        foreach (var e in D.AsList<object>(data))
        {
            if (!(D.IsMap(e)))
            {
                continue;
            }
            var k = MealEffectKind.Values.Where((MealEffectKind v) => D.Eq(v.EnumName, D.AsMap<object, object>(e)["k"]));
            var t = D.AsMap<object, object>(e)["t"];
            if (k.IsEmpty || (!(D.IsNum(t))) || (!double.IsFinite(D.Num(t))) || D.Num(t) <= 0L)
            {
                continue;
            }
            var a = D.AsMap<object, object>(e)["a"];
            Active.Add(new ActiveMeal(((MealEffectKind)(object)k.First), D.Num(t), ((D.IsNum(a)) && double.IsFinite(D.Num(a))) ? D.Num(a) : 0.0, _order++));
            if (Active.Length >= MaxActive)
            {
                break;
            }
        }
        Revision++;
    }
}

/// <summary>
/// Lo que comieron las criaturas del jugador (§6.5): la montura (lo que
/// montes: ave o criatura) y la compañera que anda afuera. Vive en
/// `WorldGame.creatureMeals` para que lo lean la física montada, la pelea
/// y, cuando exista, la estamina de las monturas.
/// </summary>
public partial class CreatureMeals
{
    public readonly MealBuffs Mount = new MealBuffs();
    public readonly MealBuffs Companion = new MealBuffs();

    public void Step(double dt)
    {
        Mount.Step(dt);
        Companion.Step(dt);
    }

    public long Revision
    {
        get => Mount.Revision + Companion.Revision;
    }

    /// <summary>× del boost y la carrera montado (1 sin efecto).</summary>
    public double MountSpeedScale
    {
        get => 1L + Mount.Speed;
    }

    /// <summary>
    /// Para la estamina de las monturas: el boost dura más y recarga más
    /// rápido (× 1 + esto).
    /// </summary>
    public double MountStaminaBonus
    {
        get => Mount.Stamina;
    }

    public DartMap<string, object> ToJson()
    {
        return new DartMap<string, object> { { "montura", Mount.ToJson() }, { "compania", Companion.ToJson() } };
    }

    public void LoadJson(object data)
    {
        if (!(D.IsMap(data)))
        {
            return;
        }
        Mount.LoadJson(D.AsMap<object, object>(data)["montura"]);
        Companion.LoadJson(D.AsMap<object, object>(data)["compania"]);
    }
}

/// <summary>
/// Ataque y aguante de comida de las criaturas de un jugador en una pelea
/// (§6.5): la montada lee los de la montura; la que pelea a pie, los de la
/// compañera. Lo pone el dueño; en coop viaja al anfitrión (`f6comida`).
/// </summary>
public partial class FightMeal
{
    public static readonly FightMeal None = new FightMeal();
    public readonly double MountStrength;
    public readonly double MountEndurance;
    public readonly double CompanionStrength;
    public readonly double CompanionEndurance;

    public FightMeal(double mountStrength = 0.0, double mountEndurance = 0.0, double companionStrength = 0.0, double companionEndurance = 0.0)
    {
        this.MountStrength = mountStrength;
        this.MountEndurance = mountEndurance;
        this.CompanionStrength = companionStrength;
        this.CompanionEndurance = companionEndurance;
    }

    public static FightMeal Of(CreatureMeals m)
    {
        return new FightMeal(mountStrength: m.Mount.Strength, mountEndurance: m.Mount.Endurance, companionStrength: m.Companion.Strength, companionEndurance: m.Companion.Endurance);
    }

    /// <summary>× del daño que hace una criatura ([ridden]: la montada).</summary>
    public double DamageScale(bool ridden)
    {
        return 1L + (ridden ? MountStrength : CompanionStrength);
    }

    /// <summary>× del daño que le entra (el aguante nunca pasa de la mitad).</summary>
    public double TakenScale(bool ridden)
    {
        return 1L - System.Math.Min(0.5, ridden ? MountEndurance : CompanionEndurance);
    }

    public bool IsNone
    {
        get => (MountStrength == 0) && (MountEndurance == 0) && (CompanionStrength == 0) && (CompanionEndurance == 0);
    }

    public DartList<double> ToJson()
    {
        return DartList<double>.Of(new double[] { MountStrength, MountEndurance, CompanionStrength, CompanionEndurance });
    }

    public static FightMeal FromJson(object j)
    {
        if ((!(D.IsList(j))) || D.AsList<object>(j).Length < 4)
        {
            return None;
        }
        double at(long i)
        {
            var v = D.AsList<object>(j)[i];
            return ((D.IsNum(v)) && double.IsFinite(D.Num(v))) ? D.Clamp((double)D.Num(v), 0.0, 1.0) : 0.0;
        }
        return new FightMeal(mountStrength: at(0L), mountEndurance: at(1L), companionStrength: at(2L), companionEndurance: at(3L));
    }

    public override bool Equals(object other)
    {
        return (other is FightMeal) && System.Math.Abs((((FightMeal)other).MountStrength - MountStrength)) < 1e-6 && System.Math.Abs((((FightMeal)other).MountEndurance - MountEndurance)) < 1e-6 && System.Math.Abs((((FightMeal)other).CompanionStrength - CompanionStrength)) < 1e-6 && System.Math.Abs((((FightMeal)other).CompanionEndurance - CompanionEndurance)) < 1e-6;
    }

    public override int GetHashCode()
    {
        return D.Hc(DartObject.Hash(D.Round((MountStrength * 1000L)), D.Round((MountEndurance * 1000L)), D.Round((CompanionStrength * 1000L)), D.Round((CompanionEndurance * 1000L))));
    }

    public static bool operator ==(FightMeal a, FightMeal b) => D.Eq(a, b);
    public static bool operator !=(FightMeal a, FightMeal b) => !D.Eq(a, b);
}
