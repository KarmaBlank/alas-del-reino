// Traducido de features/combat/domain/weapons.dart.
#nullable disable
namespace Worldloom.Features.Combat.Domain;


/// <summary>
/// Qué juego de armas es (`combate.md` §17.1): cuántas manos usa en la
/// vista y cómo se defiende.
/// </summary>
public sealed partial class WeaponKind : DartEnum
{
    /// <summary>Una mano (o nada): la izquierda libre (la antorcha puede ir).</summary>
    public static readonly WeaponKind OneHand = new("oneHand", 0);
    /// <summary>Espada y escudo: el escudo en la izquierda.</summary>
    public static readonly WeaponKind Shield = new("shield", 1);
    /// <summary>A dos manos: la izquierda sobre el pomo.</summary>
    public static readonly WeaponKind TwoHand = new("twoHand", 2);
    /// <summary>Arco: el arco en la izquierda, la cuerda en la derecha.</summary>
    public static readonly WeaponKind Bow = new("bow", 3);
    /// <summary>Bastón o varita: la izquierda es la mano de hechizos.</summary>
    public static readonly WeaponKind Caster = new("caster", 4);

    public static readonly DartList<WeaponKind> Values = DartList<WeaponKind>.Unmodifiable(new WeaponKind[] { OneHand, Shield, TwoHand, Bow, Caster });

    private WeaponKind(string enumName, long enumIndex) : base(enumName, enumIndex) { }

    /// <summary>Ocupa la mano izquierda (no se lleva la antorcha).</summary>
    public bool UsesLeftHand
    {
        get => this != OneHand;
    }
}

/// <summary>Cómo pega lo que llevas en la mano (`combate.md` §4.5). Datos fijos.</summary>
public partial class WeaponProfile
{
    /// <summary>Id del objeto ('' para la mano vacía o algo que no es arma).</summary>
    public readonly string Id;
    /// <summary>Daño base de un golpe débil.</summary>
    public readonly double Damage;
    /// <summary>Velocidad: &gt; 1 es más rápido (divide los tiempos del golpe).</summary>
    public readonly double Speed;
    /// <summary>Alcance desde los ojos o el pecho (u).</summary>
    public readonly double Reach;
    /// <summary>Ancho del arco del golpe (grados).</summary>
    public readonly double ArcDeg;
    /// <summary>Quiebre (postura) que suma un golpe débil.</summary>
    public readonly double Poise;
    /// <summary>Fracción del daño que pasa al bloquear (0,2 = deja pasar el 20 %).</summary>
    public readonly double BlockPass;
    /// <summary>La antorcha deja una pila de Quemadura.</summary>
    public readonly bool Burns;
    /// <summary>El arco: no golpea, se tensa (§5).</summary>
    public readonly bool IsBow;
    /// <summary>Hacha y pico: sin criatura delante, el clic tala o pica (§4.5).</summary>
    public readonly bool ChoppingTool;
    /// <summary>El juego de armas (§17.1).</summary>
    public readonly WeaponKind Kind;
    /// <summary>La ventana de parry (s; 0 = sin parry, el bastón, §17.4).</summary>
    public readonly double ParryWindow;
    /// <summary>Cuánta estamina gasta un golpe bloqueado (× la de §4.1).</summary>
    public readonly double BlockStamina;
    /// <summary>Cuánta estamina gastan sus golpes (× la de §4.1).</summary>
    public readonly double StaminaMult;
    /// <summary>Cuánto más ancho barre la pose (el mandoble, ×1,3).</summary>
    public readonly double SweepScale;
    /// <summary>Hoja liviana: otro juego de golpes, y el parry se encadena (`forja_y_hechizos.md` §2.5).</summary>
    public bool Nimble { get; init; }
    /// <summary>Cuánta postura quiebra un parry.</summary>
    public double ParryPoise { get; init; } = WildPosture.ParryPoise;

    public WeaponProfile(string id, double damage, double speed, double reach, double arcDeg, double poise, double blockPass, bool burns = false, bool isBow = false, bool choppingTool = false, WeaponKind kind = null, double parryWindow = 0.15, double blockStamina = 1.0, double staminaMult = 1.0, double sweepScale = 1.0)
    {
        kind ??= WeaponKind.OneHand;
        this.Id = id;
        this.Damage = damage;
        this.Speed = speed;
        this.Reach = reach;
        this.ArcDeg = arcDeg;
        this.Poise = poise;
        this.BlockPass = blockPass;
        this.Burns = burns;
        this.IsBow = isBow;
        this.ChoppingTool = choppingTool;
        this.Kind = kind;
        this.ParryWindow = parryWindow;
        this.BlockStamina = blockStamina;
        this.StaminaMult = staminaMult;
        this.SweepScale = sweepScale;
    }

    /// <summary>Lanza hechizos (bastón o varita).</summary>
    public bool IsCaster
    {
        get => Kind == WeaponKind.Caster;
    }

    /// <summary>La varita carga ×1,3 y hace ×0,8 (§17.4).</summary>
    public double CastSpeed
    {
        get => (Id == CombatItems.Varita) ? 1.3 : 1.0;
    }

    public double SpellPower
    {
        get => (Id == CombatItems.Varita) ? 0.8 : 1.0;
    }

    /// <summary>El bastón suma 10 u de alcance a los proyectiles (§17.4).</summary>
    public double SpellReach
    {
        get => (Id == CombatItems.Baston) ? 10.0 : 0.0;
    }

    /// <summary>Coseno de la mitad del arco (para medir si un blanco cae dentro).</summary>
    public double HalfArcCos
    {
        get => System.Math.Cos(((ArcDeg / 2L) * System.Math.PI) / 180L);
    }
}

/// <summary>El catálogo de §4.5: cualquier cosa en la mano tiene un perfil.</summary>
public static partial class Weapons
{
    public static readonly WeaponProfile Fists = new WeaponProfile(id: "", damage: 3.0, speed: 1.15, reach: 1.1, arcDeg: 70.0, poise: 1.0, blockPass: 0.35);
    public static readonly DartList<WeaponProfile> All = DartList<WeaponProfile>.Unmodifiable(new WeaponProfile[]
    {
        new WeaponProfile(id: "antorcha", damage: 4.0, speed: 1.05, reach: 1.4, arcDeg: 80.0, poise: 1.0, blockPass: 0.3, burns: true),
        new WeaponProfile(id: "cana", damage: 3.0, speed: 1.0, reach: 1.6, arcDeg: 90.0, poise: 1.0, blockPass: 0.25),
        new WeaponProfile(id: "hacha_piedra", damage: 7.0, speed: 0.9, reach: 1.5, arcDeg: 90.0, poise: 2.0, blockPass: 0.25, choppingTool: true),
        new WeaponProfile(id: "pico_piedra", damage: 7.0, speed: 0.85, reach: 1.5, arcDeg: 70.0, poise: 2.5, blockPass: 0.25, choppingTool: true),
        new WeaponProfile(id: "hacha_roca", damage: 7.5, speed: 0.9, reach: 1.5, arcDeg: 90.0, poise: 2.0, blockPass: 0.25, choppingTool: true),
        new WeaponProfile(id: "hacha_cobre", damage: 8.0, speed: 0.9, reach: 1.5, arcDeg: 90.0, poise: 2.0, blockPass: 0.25, choppingTool: true),
        new WeaponProfile(id: "hacha_hierro", damage: 8.5, speed: 0.9, reach: 1.5, arcDeg: 90.0, poise: 2.0, blockPass: 0.25, choppingTool: true),
        new WeaponProfile(id: "pico_cobre", damage: 7.5, speed: 0.85, reach: 1.5, arcDeg: 70.0, poise: 2.5, blockPass: 0.25, choppingTool: true),
        new WeaponProfile(id: "pico_hierro", damage: 8.0, speed: 0.85, reach: 1.5, arcDeg: 70.0, poise: 2.5, blockPass: 0.25, choppingTool: true),
        new WeaponProfile(id: CombatItems.Espada, damage: 8.0, speed: 1.0, reach: 1.8, arcDeg: 100.0, poise: 1.5, blockPass: 0.3, parryWindow: 0.22),
        new WeaponProfile(id: CombatItems.EspadaEscudo, damage: 7.0, speed: 1.15, reach: 1.7, arcDeg: 100.0, poise: 1.3, blockPass: 0.05, kind: WeaponKind.Shield, parryWindow: 0.12, blockStamina: 0.5, staminaMult: 0.9),
        new WeaponProfile(id: CombatItems.Mandoble, damage: 9.0, speed: 0.7, reach: 2.6, arcDeg: 130.0, poise: 3.0, blockPass: 0.3, kind: WeaponKind.TwoHand, parryWindow: 0.10, blockStamina: 1.2, staminaMult: 1.4, sweepScale: 1.3),
        new WeaponProfile(id: CombatItems.Lanza, damage: 9.0, speed: 0.9, reach: 2.4, arcDeg: 40.0, poise: 1.5, blockPass: 0.25, parryWindow: 0.18),
        new WeaponProfile(id: CombatItems.Maza, damage: 11.0, speed: 0.75, reach: 1.6, arcDeg: 90.0, poise: 3.0, blockPass: 0.2, parryWindow: 0.12),
        new WeaponProfile(id: CombatItems.Baston, damage: 5.0, speed: 1.0, reach: 1.8, arcDeg: 80.0, poise: 1.0, blockPass: 0.35, kind: WeaponKind.Caster, parryWindow: 0.0),
        new WeaponProfile(id: CombatItems.Varita, damage: 2.0, speed: 1.1, reach: 1.2, arcDeg: 70.0, poise: 0.5, blockPass: 0.35, kind: WeaponKind.Caster, parryWindow: 0.0),
        new WeaponProfile(id: CombatItems.Arco, damage: 0.0, speed: 1.0, reach: 0.0, arcDeg: 0.0, poise: 0.0, blockPass: 1.0, isBow: true, kind: WeaponKind.Bow),
        new WeaponProfile(id: CombatItems.ArcoCobre, damage: 0.0, speed: 1.0, reach: 0.0, arcDeg: 0.0, poise: 0.0, blockPass: 1.0, isBow: true, kind: WeaponKind.Bow),
        new WeaponProfile(id: BowForm.Short, damage: 0.0, speed: 1.0, reach: 0.0, arcDeg: 0.0, poise: 0.0, blockPass: 1.0, isBow: true, kind: WeaponKind.Bow),
        new WeaponProfile(id: BowForm.ShortCopper, damage: 0.0, speed: 1.0, reach: 0.0, arcDeg: 0.0, poise: 0.0, blockPass: 1.0, isBow: true, kind: WeaponKind.Bow),
        new WeaponProfile(id: BowForm.ShortIron, damage: 0.0, speed: 1.0, reach: 0.0, arcDeg: 0.0, poise: 0.0, blockPass: 1.0, isBow: true, kind: WeaponKind.Bow),
        new WeaponProfile(id: CombatItems.ArcoHierro, damage: 0.0, speed: 1.0, reach: 0.0, arcDeg: 0.0, poise: 0.0, blockPass: 1.0, isBow: true, kind: WeaponKind.Bow),
    });
    public static readonly DartMap<string, WeaponProfile> _byId = D.Build(new DartMap<string, WeaponProfile>(), l1_ =>
    {
        foreach (var w in All)
        {
            l1_[w.Id] = w;
        }
    });

    /// <summary>El perfil de [itemId] (null o desconocido: la mano, como un puño).</summary>
    public static WeaponProfile Of(string itemId)
    {
        return _byId[itemId] ?? ForgedBlade.WeaponOf(itemId) ?? Fists;
    }

    /// <summary>
    /// Si [target] (centro, con [targetRadius]) cae en el golpe de
    /// [weapon] dado desde [eye] mirando a [look] (normalizado). El alcance
    /// se mide hasta el borde del blanco.
    /// </summary>
    public static bool InArc(WeaponProfile weapon, Vector3 eye, Vector3 look, Vector3 target, double targetRadius)
    {
        var to = target - eye;
        double d = to.Length;
        if (d - targetRadius > weapon.Reach)
        {
            return false;
        }
        if (d < 1e-6 || d <= targetRadius)
        {
            return true;
        }
        // El cono se abre un poco con el tamaño del blanco.
        double c = to.Dot(look) / d;
        double widen = System.Math.Asin(D.Clamp((double)(targetRadius / d), 0.0, 1.0));
        double half = System.Math.Acos(weapon.HalfArcCos) + widen;
        return c >= System.Math.Cos(System.Math.Min(System.Math.PI, half));
    }
}
