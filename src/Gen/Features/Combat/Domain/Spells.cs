// Traducido de features/combat/domain/spells.dart.
#nullable disable
namespace Worldloom.Features.Combat.Domain;


/// <summary>Para qué sirve un hechizo (`combate.md` §17.6).</summary>
public sealed partial class SpellKind : DartEnum
{
    public static readonly SpellKind Movement = new("movement", 0);
    public static readonly SpellKind SupportPlayers = new("supportPlayers", 1);
    public static readonly SpellKind SupportCreature = new("supportCreature", 2);
    public static readonly SpellKind Damage = new("damage", 3);
    public static readonly SpellKind Defense = new("defense", 4);

    public static readonly DartList<SpellKind> Values = DartList<SpellKind>.Unmodifiable(new SpellKind[] { Movement, SupportPlayers, SupportCreature, Damage, Defense });

    private SpellKind(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>Un hechizo del catálogo (§17.6). Datos fijos.</summary>
public partial class SpellDef
{
    public readonly string Id;
    public readonly string Name;
    public readonly SpellKind Kind;
    /// <summary>Maná que cuesta (la Barrera: por segundo).</summary>
    public readonly double Mana;
    /// <summary>Cuánto hay que mantener antes de soltar (s).</summary>
    public readonly double MinCharge;
    /// <summary>El elemento de los de daño.</summary>
    public readonly CreatureElement Element;
    /// <summary>Daño base de los de daño (×1 sin carga, ×2 con 1 s).</summary>
    public readonly double Damage;
    /// <summary>Espera tras lanzarlo (s): los de apoyo y movimiento (§17.8).</summary>
    public readonly double Cooldown;

    public SpellDef(string id, string name, SpellKind kind, double mana, double minCharge, CreatureElement element = null, double damage = 0.0, double cooldown = 0.0)
    {
        this.Id = id;
        this.Name = name;
        this.Kind = kind;
        this.Mana = mana;
        this.MinCharge = minCharge;
        this.Element = element;
        this.Damage = damage;
        this.Cooldown = cooldown;
    }

    /// <summary>El pergamino que lo enseña (tenerlo = conocerlo, §17.5).</summary>
    public string Scroll
    {
        get => $"pergamino_{Id}";
    }
}

/// <summary>El catálogo de §17.6 y sus números.</summary>
public static partial class Spells
{
    public const string Impulso = "impulso";
    public const string PasoFugaz = "paso_fugaz";
    public const string CaidaLenta = "caida_lenta";
    public const string Curar = "curar";
    public const string Aura = "aura";
    public const string Sanar = "sanar";
    public const string Vigor = "vigor";
    public const string Fuego = "fuego";
    public const string Hielo = "hielo";
    public const string Rayo = "rayo";
    public const string Tierra = "tierra";
    public const string Agua = "agua";
    public const string Barrera = "barrera";
    public const string Soplo = "soplo";
    public static readonly DartList<SpellDef> All = DartList<SpellDef>.Unmodifiable(new SpellDef[]
    {
        new SpellDef(Impulso, "Impulso", SpellKind.Movement, 25.0, 0.2, cooldown: 3.0),
        new SpellDef(PasoFugaz, "Paso fugaz", SpellKind.Movement, 20.0, 0.1, cooldown: 2.0),
        new SpellDef(CaidaLenta, "Caída lenta", SpellKind.Movement, 15.0, 0.2),
        new SpellDef(Curar, "Curar", SpellKind.SupportPlayers, 35.0, 0.8, cooldown: 12.0),
        new SpellDef(Aura, "Aura escudo", SpellKind.SupportPlayers, 40.0, 0.8, cooldown: 20.0),
        new SpellDef(Sanar, "Sanar criatura", SpellKind.SupportCreature, 30.0, 0.6, cooldown: 10.0),
        new SpellDef(Vigor, "Vigor", SpellKind.SupportCreature, 30.0, 0.6, cooldown: 15.0),
        new SpellDef(Fuego, "Bola de fuego", SpellKind.Damage, 20.0, 0.3, element: CreatureElement.Fire, damage: 10.0),
        new SpellDef(Hielo, "Lanza de hielo", SpellKind.Damage, 20.0, 0.3, element: CreatureElement.Water, damage: 8.0),
        new SpellDef(Rayo, "Rayo", SpellKind.Damage, 25.0, 0.4, element: CreatureElement.Wind, damage: 11.0),
        new SpellDef(Tierra, "Puño de tierra", SpellKind.Damage, 25.0, 0.5, element: CreatureElement.Earth, damage: 8.0),
        new SpellDef(Agua, "Ola", SpellKind.Damage, 15.0, 0.3, element: CreatureElement.Water, damage: 8.0),
        new SpellDef(Barrera, "Barrera", SpellKind.Defense, 12.0, 0.0),
        new SpellDef(Soplo, "Soplo", SpellKind.Movement, 15.0, 0.1, cooldown: 0.8),
    });
    public static readonly DartMap<string, SpellDef> _byId = D.Build(new DartMap<string, SpellDef>(), l1_ =>
    {
        foreach (var s in All)
        {
            l1_[s.Id] = s;
        }
    });
    /// <summary>
    /// Los que se pueden aprender hoy (§17.8: pocos y bien hechos, uno o
    /// dos por tipo). El resto queda en el catálogo para más adelante.
    /// </summary>
    public static readonly DartSet<string> ActiveIds = DartSet<string>.Of(new string[] { Impulso, Curar, Vigor, Agua, Rayo, Barrera, Soplo });
    public static readonly DartList<SpellDef> Active = D.Build(new DartList<SpellDef>(), l2_ =>
    {
        foreach (var s in All)
        {
            if (ActiveIds.Contains(s.Id))
            {
                l2_.Add(s);
            }
        }
    });
    // ── Números de §17.6 ──
    public const double HealPlayers = 20.0;
    // ── Números de §17.6 ──
    public const double HealRadius = 6.0;
    public const double AuraAbsorb = 15.0;
    public const double AuraTime = 8.0;
    public const double HealCreature = 0.35;
    public const double CreatureRange = 20.0;
    public const double VigorTime = 8.0;
    public const double VigorDamage = 1.2;
    public const double VigorAbility = 1.5;
    public const double SlowTime = 3.0;
    public const double SlowFactor = 0.6;
    /// <summary>
    /// El rayo hace encoger [stunTime] s y deja cargada; sobre mojada es
    /// Tormenta (×1,5 y tambalea 1,5 s, §17.8).
    /// </summary>
    public const double StunTime = 0.4;
    /// <summary>
    /// El rayo hace encoger [stunTime] s y deja cargada; sobre mojada es
    /// Tormenta (×1,5 y tambalea 1,5 s, §17.8).
    /// </summary>
    public const double PushDistance = 3.0;
    public const double BoltRange = 18.0;
    public const double QuakeRange = 5.0;
    public const double QuakeCosHalf = 0.866;
    public const double ProjectileSpeed = 22.0;
    public const double ProjectileLife = 1.4;
    public const double BlinkDistance = 6.0;
    public const double SlowFallTime = 6.0;
    public const double SlowFallSpeed = 2.0;
    public const double LaunchUp = 9.0;
    public const double LaunchAhead = 8.0;

    public static SpellDef ById(string id)
    {
        return _byId[id];
    }

    /// <summary>El hechizo que enseña el pergamino [itemId] (null si no es uno).</summary>
    public static SpellDef OfScroll(string itemId)
    {
        return DartString.StartsWith(itemId, "pergamino_") ? (SpellDef)(_byId[DartString.Substring(itemId, DartString.Length("pergamino_"))]) : (SpellDef)(null);
    }

    /// <summary>Daño de [s] con [charge] (s, hasta 1) y [power] (varita 0,8).</summary>
    public static double DamageOf(SpellDef s, double charge, double power = 1.0)
    {
        return s.Damage * (1L + D.Clamp((double)charge, 0.0, 1.0)) * power;
    }
}

/// <summary>El maná (§17.5): 0–100, vuelve 8/s tras 1 s sin gastar.</summary>
public partial class Mana
{
    public const double Max = 100.0;
    public const double Regen = 6.0;
    public const double RegenDelay = 1.5;
    public const double HitRefund = 8.0;
    public double Value = Max;
    public double _quiet = RegenDelay;

    public double Fraction
    {
        get => D.Clamp((double)(Value / Max), 0.0, 1.0);
    }

    /// <summary>Gasta [cost] si alcanza. Devuelve si alcanzó.</summary>
    public bool Spend(double cost)
    {
        if (Value + 1e-9 < cost)
        {
            return false;
        }
        Value = System.Math.Max(0.0, Value - cost);
        _quiet = 0.0;
        return true;
    }

    /// <summary>Gasta lo que haya (la Barrera, por segundo).</summary>
    public void Drain(double amount)
    {
        Value = System.Math.Max(0.0, Value - amount);
        _quiet = 0.0;
    }

    public void Step(double dt)
    {
        _quiet += dt;
        if (_quiet >= RegenDelay)
        {
            Value = System.Math.Min(Max, Value + Regen * dt);
        }
    }

    /// <summary>Un golpe del bastón o la varita que conecta devuelve maná (§17.8).</summary>
    public void OnHit()
    {
        Value = System.Math.Min(Max, Value + HitRefund);
    }

    public DartMap<string, object> ToJson()
    {
        return new DartMap<string, object> { { "v", Value } };
    }

    public void ReadJson(DartMap<string, object> j)
    {
        Value = ((D.NumOrNull(j["v"])) is { } t3_ ? t3_ : default(double?)) ?? Max;
    }
}

/// <summary>
/// La mano de hechizos (§17.4): mantener carga el hechizo elegido,
/// soltar lo lanza si llegó a su carga mínima y alcanza el maná. El clic
/// derecho mantiene la Barrera. Dart puro, a paso fijo.
/// </summary>
public partial class SpellHand
{
    /// <summary>Carga en curso (s, hasta 1).</summary>
    /// <summary>Desde esta carga, un golpe ya no la corta.</summary>
    public const double Held = 0.5;
    public double Charge = 0.0;
    public bool Charging = false;
    /// <summary>La Barrera está arriba.</summary>
    public bool Barrier = false;
    /// <summary>Lo que le falta a cada hechizo para volver a estar listo (s).</summary>
    public readonly DartMap<string, double> Cooldowns = new DartMap<string, double>();
    public bool _was = false;

    public double CooldownOf(string id)
    {
        return Cooldowns.Get(id) ?? 0.0;
    }

    /// <summary>
    /// Te pegaron cargando (§17.8): se pierde la carga (no el maná).
    /// También la cancela la esquiva. Un golpe no corta la que ya va por la
    /// mitad: ellas atacan más seguido (`combate_v3.md` §7.3).
    /// </summary>
    public bool Interrupt(bool hurt = false)
    {
        bool was = Charging;
        if (was && hurt && Charge >= Held)
        {
            return false;
        }
        Charging = false;
        Charge = 0.0;
        return was;
    }

    /// <summary>Lo que se ve de la carga en la mano (0–1).</summary>
    public double Shown
    {
        get => Charging ? D.Clamp((double)Charge, 0.0, 1.0) : 0.0;
    }

    /// <summary>
    /// Avanza [dt]. [spell]: el elegido; [knowsBarrier]: tiene el
    /// pergamino de la Barrera; [speed]: la varita carga ×1,3. Devuelve el
    /// hechizo si se lanzó en este paso.
    /// </summary>
    public (double Charge, SpellDef Spell)? Step(double dt, bool attack, bool block, SpellDef spell, Mana mana, bool knowsBarrier = false, double speed = 1.0)
    {
        bool pressed = attack && (!_was);
        bool released = (!attack) && _was;
        _was = attack;
        if (Cooldowns.IsNotEmpty)
        {
            Cooldowns.UpdateAll((string _1, double v) => v - dt);
            Cooldowns.RemoveWhere((string _1, double v) => v <= 0L);
        }
        // La Barrera: mientras se mantiene y haya maná (no hay parry).
        var b = Spells.ById(Spells.Barrera);
        Barrier = block && knowsBarrier && mana.Value > 0L;
        if (Barrier)
        {
            mana.Drain(b.Mana * dt);
            Charging = false;
        }
        else
        {
            mana.Step(dt);
        }
        if ((spell is null) || (spell.Kind == SpellKind.Defense))
        {
            Charging = false;
            return null;
        }
        if (pressed && (!Barrier))
        {
            Charging = mana.Value + 1e-9 >= spell.Mana && CooldownOf(spell.Id) <= 0L;
            Charge = 0.0;
        }
        if (Charging && attack)
        {
            Charge = System.Math.Min(1.0, Charge + dt * speed);
        }
        if (released && Charging)
        {
            Charging = false;
            double c = Charge;
            Charge = 0.0;
            if (c + 1e-9 >= spell.MinCharge && mana.Spend(spell.Mana))
            {
                if (spell.Cooldown > 0L)
                {
                    Cooldowns[spell.Id] = spell.Cooldown;
                }
                return (Charge: c, Spell: spell);
            }
        }
        return null;
    }
}

/// <summary>
/// Un proyectil de hechizo en vuelo (fuego, hielo, agua; §17.6): recto,
/// sin gravedad, hasta que toca algo o se le acaba el alcance.
/// </summary>
public partial class SpellBolt
{
    public readonly SpellDef Spell;
    public readonly double Charge;
    public readonly Vector3 Position;
    public readonly Vector3 Velocity;
    public double Life;

    public SpellBolt(SpellDef spell, double charge, Vector3 position, Vector3 velocity, double life)
    {
        this.Spell = spell;
        this.Charge = charge;
        this.Position = position;
        this.Velocity = velocity;
        this.Life = life;
    }
}

/// <summary>Los proyectiles de hechizo de un jugador. Dart puro, a paso fijo.</summary>
public partial class SpellBolts
{
    public const long MaxBolts = 12;
    public readonly DartList<SpellBolt> Bolts = new DartList<SpellBolt>();

    /// <summary>
    /// Lanza [s] desde [from] hacia [dir] (normalizado). [extraReach]: el
    /// bastón suma 10 u (§17.4).
    /// </summary>
    public SpellBolt Shoot(SpellDef s, double charge, Vector3 from, Vector3 dir, double extraReach = 0.0)
    {
        if (Bolts.Length >= MaxBolts)
        {
            Bolts.RemoveAt(0L);
        }
        double life = Spells.ProjectileLife + (extraReach / Spells.ProjectileSpeed);
        var b = new SpellBolt(s, charge, from.Clone(), dir.Normalized() * Spells.ProjectileSpeed, life);
        Bolts.Add(b);
        return b;
    }

    /// <summary>
    /// Avanza [dt]. [ground]: radio del suelo bajo una dirección.
    /// [targets]: lo que puede tocar (como las flechas).
    /// </summary>
    public DartList<(Vector3 At, SpellBolt Bolt, string Key)> Step(double dt, System.Func<Vector3, double> ground, DartList<(Vector3 Center, string Key, double Radius)> targets = null)
    {
        targets ??= new DartList<(Vector3 Center, string Key, double Radius)>();
        DartList<(Vector3 At, SpellBolt Bolt, string Key)> hits = new DartList<(Vector3 At, SpellBolt Bolt, string Key)>();
        Bolts.RemoveWhere((SpellBolt b) =>
        {
            var from = b.Position.Clone();
            b.Position.Add(b.Velocity * dt);
            b.Life -= dt;
            // ¿Cruzó a alguien en este paso? (segmento contra esfera)
            var seg = b.Position - from;
            double len = seg.Length;
            foreach ((Vector3 Center, string Key, double Radius) t in targets)
            {
                var to = t.Center - from;
                double along = (len < 1e-9) ? 0.0 : D.Clamp((double)(to.Dot(seg) / len), 0.0, len);
                var closest = from + (((len < 1e-9) ? seg : seg / len) * along);
                if (closest.DistanceTo(t.Center) <= t.Radius + 0.2)
                {
                    hits.Add((At: closest, Bolt: b, Key: t.Key));
                    return true;
                }
            }
            double g = ground(b.Position.Normalized());
            if (b.Position.Length <= g || b.Life <= 0L)
            {
                hits.Add((At: b.Position.Clone(), Bolt: b, Key: (string)(null)));
                return true;
            }
            return false;
        });
        return hits;
    }
}
