// Traducido de features/guide/domain/combat_course.dart.
#nullable disable
namespace Worldloom.Features.Guide.Domain;


/// <summary>Los cuatro estilos del armero (`tutorial_combate.md` §5).</summary>
public sealed partial class CourseStyle : DartEnum
{
    public static readonly CourseStyle Shield = new("shield", 0, "espada_escudo", "Espada y escudo", "defensa firme");
    public static readonly CourseStyle TwoHand = new("twoHand", 1, "mandoble", "Mandoble", "golpes anchos y lentos");
    public static readonly CourseStyle Bow = new("bow", 2, "arco", "Arco", "de lejos, sin bloqueo");
    public static readonly CourseStyle Staff = new("staff", 3, "baston", "Bastón", "hechizos con maná");

    public static readonly DartList<CourseStyle> Values = DartList<CourseStyle>.Unmodifiable(new CourseStyle[] { Shield, TwoHand, Bow, Staff });
    /// <summary>El objeto que da el armero.</summary>
    public readonly string ItemId;
    public readonly string Label;
    public readonly string Line;

    public CourseStyle(string enumName, long enumIndex, string itemId, string label, string line) : base(enumName, enumIndex)
    {
        this.ItemId = itemId;
        this.Label = label;
        this.Line = line;
    }

    public bool Melee
    {
        get => (this == Shield) || (this == TwoHand);
    }

    public static CourseStyle ById(string id)
    {
        foreach (var s in Values)
        {
            if (s.EnumName == id)
            {
                return s;
            }
        }
        return null;
    }
}

/// <summary>Los subpasos del circuito (§4), en orden. Se guarda el id.</summary>
public sealed partial class CourseStep : DartEnum
{
    public static readonly CourseStep Pick = new("pick", 0, "t_elegir");
    public static readonly CourseStep Attack = new("attack", 1, "t_atacar");
    public static readonly CourseStep Heavy = new("heavy", 2, "t_fuerte");
    public static readonly CourseStep Dodge = new("dodge", 3, "t_esquivar");
    public static readonly CourseStep Defend = new("defend", 4, "t_defender");
    public static readonly CourseStep Bars = new("bars", 5, "t_barras");

    public static readonly DartList<CourseStep> Values = DartList<CourseStep>.Unmodifiable(new CourseStep[] { Pick, Attack, Heavy, Dodge, Defend, Bars });
    public readonly string Id;

    public CourseStep(string enumName, long enumIndex, string id) : base(enumName, enumIndex)
    {
        this.Id = id;
    }
}

/// <summary>Cómo le fue al jugador contra el muñeco de brazo (§3).</summary>
public sealed partial class ArmOutcome : DartEnum
{
    public static readonly ArmOutcome Blocked = new("blocked", 0);
    public static readonly ArmOutcome Parried = new("parried", 1);
    public static readonly ArmOutcome Barrier = new("barrier", 2);
    public static readonly ArmOutcome Dodged = new("dodged", 3);
    public static readonly ArmOutcome Hit = new("hit", 4);

    public static readonly DartList<ArmOutcome> Values = DartList<ArmOutcome>.Unmodifiable(new ArmOutcome[] { Blocked, Parried, Barrier, Dodged, Hit });

    private ArmOutcome(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>
/// Un golpe tuyo a una pieza del claro: a un muñeco de paja o a la diana
/// (la del pecho del muñeco de brazo, §3).
/// </summary>
public partial class CourseHit
{
    /// <summary>Le diste a la diana (si no, a un muñeco).</summary>
    public readonly bool Target;
    public readonly bool Heavy;
    public readonly bool Arrow;
    public readonly bool Spell;
    /// <summary>La carga del fuerte, la tensión del arco o la carga del hechizo.</summary>
    public readonly double Charge;
    /// <summary>Desde cuántas u.</summary>
    public readonly double Distance;

    public CourseHit(bool target, bool heavy = false, double charge = 0.0, bool arrow = false, bool spell = false, double distance = 0.0)
    {
        this.Target = target;
        this.Heavy = heavy;
        this.Charge = charge;
        this.Arrow = arrow;
        this.Spell = spell;
        this.Distance = distance;
    }
}

/// <summary>
/// El circuito de combate (`tutorial_combate.md`), Dart puro y
/// serializable: el subpaso, el estilo elegido y el cambio usado. Avanza
/// con lo que haces en el claro.
/// </summary>
public partial class CombatCourse
{
    /// <summary>Cuánto se miran las barras para el último paso (s).</summary>
    public const double BarsTime = 4.0;
    /// <summary>
    /// Lo que pide cada paso (§4). El de esquivar: 3 golpes a la diana y
    /// esquivar el brazo una vez (dueño, 2026-12-15: «pego a la diana en el
    /// centro y esquivo. Y ya está»).
    /// </summary>
    public const long AttackHits = 3;
    /// <summary>
    /// Lo que pide cada paso (§4). El de esquivar: 3 golpes a la diana y
    /// esquivar el brazo una vez (dueño, 2026-12-15: «pego a la diana en el
    /// centro y esquivo. Y ya está»).
    /// </summary>
    public const long DianaHits = 3;
    /// <summary>
    /// Lo que pide cada paso (§4). El de esquivar: 3 golpes a la diana y
    /// esquivar el brazo una vez (dueño, 2026-12-15: «pego a la diana en el
    /// centro y esquivo. Y ya está»).
    /// </summary>
    public const long ArmDodges = 1;
    public const long Blocks = 2;
    public const long Parries = 1;
    public const long BowShots = 3;
    public const double BowFrom = 8.0;
    public const long SpellShots = 2;
    public const double HeavyCharge = 0.5;
    public const double FullDraw = 0.95;
    public CourseStep Step;
    /// <summary>Terminado o saltado (F2).</summary>
    public bool Done;
    /// <summary>Terminado o saltado (F2).</summary>
    public bool Skipped;
    public CourseStyle Style;
    public bool SwapUsed;
    /// <summary>Guardado de antes del circuito: el armero da uno y un cambio (§5).</summary>
    public bool Legacy;
    // Contadores del paso actual.
    public long _hits = 0;
    // Contadores del paso actual.
    public long _blocks = 0;
    // Contadores del paso actual.
    public long _parries = 0;
    // Contadores del paso actual.
    public long _shots = 0;
    public long _armDodged = 0;
    public long _barrier = 0;
    public double _bars = 0.0;
    /// <summary>
    /// Sube con cada cosa que cuenta (para refrescar el contador de la
    /// tarjeta aunque el paso no avance).
    /// </summary>
    public long Revision = 0;

    public CombatCourse(CourseStep step = null, bool done = false, bool skipped = false, CourseStyle style = null, bool swapUsed = false, bool legacy = false)
    {
        step ??= CourseStep.Pick;
        this.Step = step;
        this.Done = done;
        this.Skipped = skipped;
        this.Style = style;
        this.SwapUsed = swapUsed;
        this.Legacy = legacy;
    }

    public bool Over
    {
        get => Done || Skipped;
    }

    /// <summary>Sigue el circuito (no terminado, no saltado, no de un guardado viejo).</summary>
    public bool Active
    {
        get => (!Over) && (!Legacy);
    }

    /// <summary>
    /// ¿El armero da algo ahora? Durante el circuito, cambiar es libre;
    /// después (o en un guardado viejo), uno y un cambio.
    /// </summary>
    public bool CanPick(CourseStyle s)
    {
        if (Style == s)
        {
            return false;
        }
        if (Style is null)
        {
            return true;
        }
        return Active || (!SwapUsed);
    }

    /// <summary>
    /// Toma [s] del armero. Devuelve lo que hay que quitar (el estilo de
    /// antes, si cambió) o null si no se pudo.
    /// </summary>
    public (CourseStyle Give, CourseStyle Take)? Pick(CourseStyle s)
    {
        if (!CanPick(s))
        {
            return null;
        }
        var before = Style;
        if ((before is not null) && (!Active))
        {
            SwapUsed = true;
        }
        Style = s;
        if (Active && (Step == CourseStep.Pick))
        {
            _next();
        }
        return (Give: s, Take: before);
    }

    /// <summary>F2 durante el circuito: lo da por saltado.</summary>
    public void Skip()
    {
        if (Over)
        {
            return;
        }
        Skipped = true;
    }

    public void _next()
    {
        _hits = _blocks = _parries = _shots = 0L;
        _armDodged = _barrier = 0L;
        _bars = 0.0;
        long i = Step.Index + 1;
        if (i >= CourseStep.Values.Length)
        {
            Done = true;
        }
        else
        {
            Step = CourseStep.Values[i];
        }
    }

    /// <summary>Un golpe tuyo a un muñeco o a la diana. true si avanzó.</summary>
    public bool Hit(CourseHit h)
    {
        var s = Style;
        if ((!Active) || (s is null))
        {
            return false;
        }
        switch (Step)
        {
            case var c1_ when c1_ == CourseStep.Attack:
                bool counts = s.Melee ? !h.Target : h.Target;
                if (counts)
                {
                    _count(() => { _hits++; });
                }
                if (_hits >= AttackHits)
                {
                    return _advance();
                }
                break;
            case var c2_ when c2_ == CourseStep.Dodge:
                // Cualquier golpe a la diana: de espada, flecha o hechizo.
                if (h.Target && _hits < DianaHits)
                {
                    _count(() => { _hits++; });
                }
                return _checkDodge();
            case var c3_ when c3_ == CourseStep.Heavy:
                bool ok = ((bool)(s switch
                {
                    var c4_ when (c4_ == CourseStyle.Shield || c4_ == CourseStyle.TwoHand) => h.Heavy && h.Charge >= HeavyCharge,
                    var c5_ when c5_ == CourseStyle.Bow => h.Arrow && h.Charge >= FullDraw,
                    var c6_ when c6_ == CourseStyle.Staff => h.Spell && h.Charge >= HeavyCharge,
                }));
                if (ok)
                {
                    return _advance();
                }
                break;
            case var c7_ when c7_ == CourseStep.Defend:
                if ((s == CourseStyle.Bow) && h.Target && h.Arrow && h.Distance >= BowFrom)
                {
                    _count(() => { _shots++; });
                }
                if ((s == CourseStyle.Staff) && h.Target && h.Spell && h.Charge >= HeavyCharge)
                {
                    _count(() => { _shots++; });
                }
                return _checkDefend();
            case var c8_ when c8_ == CourseStep.Pick:
            case var c9_ when c9_ == CourseStep.Bars:
                break;
            default: throw new DartStateError("switch");
        }
        return false;
    }

    public void _count(System.Action f)
    {
        f();
        Revision++;
    }

    public bool _checkDodge()
    {
        return (_hits >= DianaHits && _armDodged >= ArmDodges) ? _advance() : false;
    }

    /// <summary>El muñeco de brazo te barrió y le fue [o]. true si avanzó.</summary>
    public bool Arm(ArmOutcome o)
    {
        var s = Style;
        if ((!Active) || (s is null))
        {
            return false;
        }
        if (Step == CourseStep.Dodge)
        {
            // Si te pega no pasa nada: se repite.
            if ((o == ArmOutcome.Dodged) && _armDodged < ArmDodges)
            {
                _count(() => { _armDodged++; });
            }
            return _checkDodge();
        }
        if (Step != CourseStep.Defend)
        {
            return false;
        }
        switch (o)
        {
            case var c10_ when c10_ == ArmOutcome.Blocked:
                _count(() => { _blocks++; });
                break;
            case var c11_ when c11_ == ArmOutcome.Parried:
                _count(() => { _parries++; });
                break;
            case var c12_ when c12_ == ArmOutcome.Barrier:
                _count(() => { _barrier++; });
                break;
            case var c13_ when c13_ == ArmOutcome.Dodged:
            case var c14_ when c14_ == ArmOutcome.Hit:
                break;
            default: throw new DartStateError("switch");
        }
        return _checkDefend();
    }

    public bool _checkDefend()
    {
        bool ok = ((bool)(Style switch
        {
            var c15_ when (c15_ == CourseStyle.Shield || c15_ == CourseStyle.TwoHand) => _blocks >= Blocks && _parries >= Parries,
            var c16_ when c16_ == CourseStyle.Bow => _shots >= BowShots,
            var c17_ when c17_ == CourseStyle.Staff => _shots >= SpellShots && _barrier >= 1,
            null => false,
        }));
        return ok ? _advance() : false;
    }

    /// <summary>El tiempo pasa: el último paso se cumple mirando las barras.</summary>
    public bool Tick(double dt)
    {
        if ((!Active) || (Step != CourseStep.Bars))
        {
            return false;
        }
        _bars += dt;
        return (_bars >= BarsTime) ? _advance() : false;
    }

    public bool _advance()
    {
        _next();
        return true;
    }

    /// <summary>
    /// El contador del paso actual, siempre a la vista en la tarjeta (null
    /// si el paso no cuenta nada).
    /// </summary>
    public string Progress()
    {
        var s = Style;
        string n(string what, long have, long need)
        {
            return $"{what} {System.Math.Min(have, need)}/{need}";
        }
        return ((string)(Step switch
        {
            var c18_ when c18_ == CourseStep.Attack => ((s is not null) && (!s.Melee)) ? n("Diana", _hits, AttackHits) : n("Golpes", _hits, AttackHits),
            var c19_ when c19_ == CourseStep.Dodge => ($"{n("Diana", _hits, DianaHits)}  ·  " + $"{n("Esquiva", _armDodged, ArmDodges)}"),
            var c20_ when c20_ == CourseStep.Defend => ((string)(s switch
            {
                var c21_ when c21_ == CourseStyle.Bow => n("Aciertos desde 8 u", _shots, BowShots),
                var c22_ when c22_ == CourseStyle.Staff => ($"{n("Hechizos", _shots, SpellShots)}  ·  " + $"{n("Barrera", _barrier, 1L)}"),
                _ => ($"{n("Bloqueos", _blocks, Blocks)}  ·  " + $"{n("Parry", _parries, Parries)}"),
            })),
            var c24_ when ((c24_ == CourseStep.Pick || c24_ == CourseStep.Heavy) || c24_ == CourseStep.Bars) => null,
        }));
    }

    /// <summary>La tarjeta del paso actual (§4): se entiende sin leer la spec.</summary>
    public (string Body, string Keys, string Title) Card()
    {
        var s = Style;
        string shoot = ((string)(s switch
        {
            var c25_ when c25_ == CourseStyle.Bow => "Clic disparar",
            var c26_ when c26_ == CourseStyle.Staff => "Clic lanzar",
            _ => "Clic pegar",
        }));
        return (((string Body, string Keys, string Title))(Step switch
        {
            var c28_ when c28_ == CourseStep.Pick => (Body: ("Este es el claro de práctica. En el armero hay cuatro " + "estilos: toma uno, los otros se fabrican después."), Keys: "E en el armero · 1–4 elegir", Title: "Elige tu estilo"),
            var c29_ when c29_ == CourseStep.Attack => ((s is not null) && (!s.Melee)) ? (Body: ("La diana está en el pecho del muñeco del brazo rojo. " + "Acierta tres veces."), Keys: (s == CourseStyle.Bow) ? "Mantén clic tensar · suelta disparar" : "Clic lanzar · R cambiar hechizo", Title: "Acierta a la diana") : (Body: ("Tres golpes a un muñeco de paja: clic, clic, clic es " + "el combo."), Keys: "Clic atacar", Title: "Pégale al muñeco"),
            var c30_ when c30_ == CourseStep.Heavy => (((string Body, string Keys, string Title))(s switch
            {
                var c31_ when c31_ == CourseStyle.Bow => (Body: "Tensa del todo antes de soltar y acierta a la diana.", Keys: "Mantén clic hasta que la mira se cierre", Title: "Tiro a tope"),
                var c32_ when c32_ == CourseStyle.Staff => (Body: ("Carga el hechizo antes de soltarlo y acierta a la " + "diana."), Keys: "Mantén clic cargar · suelta lanzar", Title: "Hechizo cargado"),
                _ => (Body: ("Mantén el clic para cargar, suéltalo y dale a un " + "muñeco de paja."), Keys: "Mantén clic · suelta", Title: "Golpe fuerte"),
            })),
            var c34_ when c34_ == CourseStep.Dodge => (Body: ("La diana está en el pecho del muñeco del brazo rojo. " + "Cuando el brazo se alza y brilla, esquiva hacia cualquier " + "lado. Si te pega, no pasa nada: vuelve a intentarlo."), Keys: $"{shoot} · Ctrl esquivar", Title: "Pega 3 veces a la diana · esquiva el brazo cuando brille"),
            var c35_ when c35_ == CourseStep.Defend => (((string Body, string Keys, string Title))(s switch
            {
                var c36_ when c36_ == CourseStyle.Bow => (Body: ("El arco no bloquea: aléjate al menos 8 u del muñeco " + "del brazo rojo y acierta tres veces a su diana."), Keys: "Mantén clic tensar · suelta disparar", Title: "Dispara de lejos"),
                var c37_ when c37_ == CourseStyle.Staff => (Body: ("Dos hechizos cargados a la diana. Cuando el brazo " + "brille, levanta la Barrera con clic derecho."), Keys: "Mantén clic cargar · clic derecho Barrera", Title: "Defiéndete con la Barrera"),
                _ => (Body: ("Frente al muñeco del brazo rojo: cuando brille, " + "mantén clic derecho para bloquear (2 veces). Un parry: " + "clic derecho justo cuando el brazo baja."), Keys: "Clic derecho bloquear · justo a tiempo: parry", Title: "Bloquea el brazo"),
            })),
            var c39_ when c39_ == CourseStep.Bars => (Body: ("Abajo: tu vida, tu estamina (atacar, correr y bloquear la " + $"gastan){((s == CourseStyle.Staff) ? " y tu maná" : "")}. Se " + "recuperan solas."), Keys: "F2 ocultar la guía", Title: "Mira tus barras"),
        }));
    }

    public DartMap<string, object> ToJson()
    {
        return D.Build(new DartMap<string, object>(), l40_ =>
        {
            l40_["paso"] = Step.Id;
            if (Done)
            {
                l40_["hecho"] = true;
            }
            if (Skipped)
            {
                l40_["saltado"] = true;
            }
            if (Style is not null)
            {
                l40_["arma"] = Style.EnumName;
            }
            if (SwapUsed)
            {
                l40_["cambio"] = true;
            }
            if (Legacy)
            {
                l40_["viejo"] = true;
            }
        });
    }

    /// <summary>
    /// Sin `combate` en el guardado: un guardado viejo (§5), salvo que la
    /// guía esté en sus primeros pasos ([fresh]).
    /// </summary>
    public static CombatCourse FromJson(DartMap<string, object> j, bool fresh = false)
    {
        if (j is null)
        {
            return new CombatCourse(legacy: !fresh);
        }
        var id = j["paso"];
        return new CombatCourse(step: CourseStep.Values.FirstWhere((CourseStep s) => D.Eq(s.Id, id), orElse: () => CourseStep.Pick), done: D.Eq(j["hecho"], true), skipped: D.Eq(j["saltado"], true), style: CourseStyle.ById((string)j["arma"]), swapUsed: D.Eq(j["cambio"], true), legacy: D.Eq(j["viejo"], true));
    }
}
