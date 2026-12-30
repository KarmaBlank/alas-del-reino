// Traducido de features/combat/domain/style_balance.dart.
#nullable disable
namespace Worldloom.Features.Combat.Domain;


/// <summary>Los cuatro estilos de pelea (`combate.md` §17.8).</summary>
public sealed partial class FightStyle : DartEnum
{
    public static readonly FightStyle SwordShield = new("swordShield", 0);
    public static readonly FightStyle Greatsword = new("greatsword", 1);
    public static readonly FightStyle Bow = new("bow", 2);
    public static readonly FightStyle Staff = new("staff", 3);

    public static readonly DartList<FightStyle> Values = DartList<FightStyle>.Unmodifiable(new FightStyle[] { SwordShield, Greatsword, Bow, Staff });

    private FightStyle(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>
/// Cuánto daño sostiene cada estilo (`combate.md` §17.8): se simula con
/// las clases de verdad ([Melee], [BowDraw], [SpellHand]) a paso fijo,
/// contra un blanco quieto al alcance, sin defensa ni afinidad, jugando
/// bien (el mejor de los ritmos de cada estilo). Lo usa el test que pide
/// que ningún estilo se aleje más de ±15 % de la media.
/// </summary>
public static partial class StyleBalance
{
    /// <summary>Segundos de la prueba: incluye agotarse y recuperar.</summary>
    public const double Seconds = 30.0;
    public const double Dt = 0.016666666666666666;

    /// <summary>Daño por segundo sostenido de [s] en [seconds].</summary>
    public static double Dps(FightStyle s)
    {
        return ((double)(s switch
        {
            var c1_ when c1_ == FightStyle.SwordShield => _melee(CombatItems.EspadaEscudo),
            var c2_ when c2_ == FightStyle.Greatsword => _melee(CombatItems.Mandoble),
            var c3_ when c3_ == FightStyle.Bow => _bow(),
            var c4_ when c4_ == FightStyle.Staff => _staff(),
        }));
    }

    /// <summary>Lo mejor de: débiles seguidos o fuertes cargados a tope.</summary>
    public static double _melee(string id)
    {
        return DartList<double>.Of(new double[] { _meleeLight(id), _meleeHeavy(id) }).Reduce((double a, double b) => (a > b) ? a : b);
    }

    public static double _meleeLight(string id)
    {
        var w = Weapons.Of(id);
        var m = new Melee(w);
        double dmg = 0.0;
        long n = D.Round((Seconds / Dt));
        for (long i = 0; i < n; i++)
        {
            // Toques cortos uno tras otro: el combo de débiles.
            var s = m.Step(Dt, attack: D.IsEven(i), block: false);
            if (s is not null)
            {
                dmg += w.Damage * s.DamageMult;
            }
        }
        return dmg / Seconds;
    }

    public static double _meleeHeavy(string id)
    {
        var w = Weapons.Of(id);
        var m = new Melee(w);
        double dmg = 0.0;
        double held = 0.0;
        long n = D.Round((Seconds / Dt));
        for (long i = 0; i < n; i++)
        {
            bool hold = ((m.Phase == MeleePhase.Idle) || (m.Phase == MeleePhase.Charging)) ? held < Melee.ChargeFull + Dt : false;
            held = hold ? held + Dt : 0.0;
            var s = m.Step(Dt, attack: hold, block: false);
            if (s is not null)
            {
                dmg += w.Damage * s.DamageMult;
            }
        }
        return dmg / Seconds;
    }

    /// <summary>
    /// Arco: tensa a tope y suelta; tensar gasta estamina (§4.1), así que
    /// cuando se agota espera a recuperarla.
    /// </summary>
    public static double _bow()
    {
        var b = new BowDraw();
        var st = new PlayerStamina();
        double dmg = 0.0;
        long n = D.Round((Seconds / Dt));
        double held = 0.0;
        for (long i = 0; i < n; i++)
        {
            st.Step(Dt);
            bool hold = (!st.Exhausted) && held < BowDraw.FullTime + Dt;
            held = hold ? held + Dt : 0.0;
            double? shot = b.Step(Dt, attack: hold, stamina: st);
            if (shot is not null)
            {
                dmg += ArrowFlight.DamageFor(shot.Value);
            }
        }
        return dmg / Seconds;
    }

    /// <summary>
    /// Bastón: lanza el mejor hechizo de daño activo a carga completa
    /// mientras alcance el maná; sin maná, pincha (y el golpe devuelve
    /// maná, §17.5).
    /// </summary>
    public static double _staff()
    {
        var w = Weapons.Of(CombatItems.Baston);
        var best = Spells.Active.Where((SpellDef s) => s.Kind == SpellKind.Damage).Reduce((SpellDef a, SpellDef b) => ((Spells.DamageOf(a, 1.0) / a.Mana) > (Spells.DamageOf(b, 1.0) / b.Mana)) ? a : b);
        var m = new Melee(w);
        var hand = new SpellHand();
        var mana = new Mana();
        double dmg = 0.0;
        double held = 0.0;
        long poking = 0;
        long n = D.Round((Seconds / Dt));
        for (long i = 0; i < n; i++)
        {
            bool can = mana.Value + 1e-9 >= best.Mana;
            bool cast = hand.Charging || (can && (m.Phase == MeleePhase.Idle));
            if (cast)
            {
                bool hold = held < 1L + Dt;
                held = hold ? held + Dt : 0.0;
                (double Charge, SpellDef Spell)? c = hand.Step(Dt, attack: hold, block: false, spell: best, mana: mana);
                m.Step(Dt, attack: false, block: false);
                if (c is not null)
                {
                    dmg += Spells.DamageOf(best, c.Value.Charge, power: w.SpellPower);
                }
            }
            else
            {
                held = 0.0;
                hand.Step(Dt, attack: false, block: false, spell: best, mana: mana);
                var s = m.Step(Dt, attack: D.IsEven((poking++)), block: false);
                if (s is not null)
                {
                    dmg += w.Damage * s.DamageMult;
                    mana.OnHit();
                }
            }
        }
        return dmg / Seconds;
    }
}
