// Traducido de features/combat/domain/equipment.dart.
#nullable disable
namespace Worldloom.Features.Combat.Domain;


/// <summary>
/// Las tres casillas de equipo (`combate.md` §6): armadura, mano (la
/// barra: no se guarda aquí) y complemento. Dart puro y serializable.
/// </summary>
public partial class Equipment
{
    /// <summary>Id de la armadura puesta (null: ropa de viaje).</summary>
    public string Armor;
    /// <summary>Id del complemento puesto (null: ninguno).</summary>
    public string Trinket;

    public Equipment(string armor = null, string trinket = null)
    {
        this.Armor = armor;
        this.Trinket = trinket;
    }

    public static Equipment FromJson(DartMap<string, object> j)
    {
        var a = (string)j["armadura"];
        var t = (string)j["complemento"];
        return new Equipment(armor: IsArmor(a) ? (string)(a) : (string)(null), trinket: IsTrinket(t) ? (string)(t) : (string)(null));
    }

    public static bool IsArmor(string id)
    {
        return CombatItems.Armors.Contains(id);
    }

    public static bool IsTrinket(string id)
    {
        return CombatItems.Trinkets.Contains(id);
    }

    public static bool IsGear(string id)
    {
        return IsArmor(id) || IsTrinket(id);
    }

    /// <summary>
    /// Se pone [id]. Devuelve lo que se quitó (vuelve al inventario), o null.
    /// Si [id] no es equipo, no hace nada y devuelve null.
    /// </summary>
    public string Wear(string id)
    {
        if (IsArmor(id))
        {
            var old = Armor;
            Armor = id;
            return old;
        }
        if (IsTrinket(id))
        {
            var old = Trinket;
            Trinket = id;
            return old;
        }
        return null;
    }

    /// <summary>Se quita la armadura (o, si no hay, el complemento). Devuelve el id.</summary>
    public string TakeOff()
    {
        var a = Armor;
        if (a is not null)
        {
            Armor = null;
            return a;
        }
        var t = Trinket;
        Trinket = null;
        return t;
    }

    /// <summary>
    /// Se quita solo la armadura ([armor]) o solo el complemento (la
    /// pantalla de personaje, `ui.md` §13.7). Devuelve el id, o null.
    /// </summary>
    public string TakeOffSlot(bool armor)
    {
        string old = armor ? this.Armor : Trinket;
        if (armor)
        {
            this.Armor = null;
        }
        else
        {
            Trinket = null;
        }
        return old;
    }

    /// <summary>Fracción del daño que la armadura resta.</summary>
    public double DamageReduction
    {
        get => ((double)(Armor switch
        {
            var c1_ when c1_ == CombatItems.PetoCorteza => 0.15,
            var c2_ when c2_ == CombatItems.CotaCuero => 0.25,
            var c3_ when c3_ == CombatItems.CotaEscamas => 0.35,
            var c4_ when c4_ == CombatItems.MantoPlumas => 0.10,
            _ => 0.0,
        }));
    }

    /// <summary>Multiplica la rapidez al caminar (la cota de escamas pesa).</summary>
    public double WalkFactor
    {
        get => (Armor == CombatItems.CotaEscamas) ? 0.92 : 1.0;
    }

    /// <summary>Multiplica el daño de las caídas (manto de plumas: la mitad).</summary>
    public double FallFactor
    {
        get => (Armor == CombatItems.MantoPlumas) ? 0.5 : 1.0;
    }

    /// <summary>Multiplica el daño cuerpo a cuerpo (Colmillo).</summary>
    public double MeleeFactor
    {
        get => (Trinket == CombatItems.Colmillo) ? 1.15 : 1.0;
    }

    /// <summary>Cuánto menos sube la postura al bloquear (Pluma ligera).</summary>
    public double PostureRelief
    {
        get => (Trinket == CombatItems.PlumaLigera) ? 0.3 : 0.0;
    }

    /// <summary>Segundos sin daño antes de recuperar vida (Brote: 2; si no, 5).</summary>
    public double? RegenDelay
    {
        get => (Trinket == CombatItems.Brote) ? (double?)(2.0) : (double?)(null);
    }

    /// <summary>Multiplica la carga de la habilidad de la criatura (Lazo).</summary>
    public double AbilityFactor
    {
        get => (Trinket == CombatItems.Lazo) ? 1.3 : 1.0;
    }

    /// <summary>Ojo de halcón: el arco tensa más rápido y la flecha cae la mitad.</summary>
    public bool HawkEye
    {
        get => Trinket == CombatItems.OjoHalcon;
    }

    public DartMap<string, object> ToJson()
    {
        return D.Build(new DartMap<string, object>(), l6_ =>
        {
            if (Armor is { } t7_) l6_["armadura"] = t7_;
            if (Trinket is { } t8_) l6_["complemento"] = t8_;
        });
    }
}
