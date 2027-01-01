// Traducido de features/combat/domain/action_fight.dart.
#nullable disable
namespace Worldloom.Features.Combat.Domain;


/// <summary>
/// En qué anda el cerebro de una criatura en la pelea (`combate.md` §8.2,
/// §7.2).
/// </summary>
public sealed partial class BrainState : DartEnum
{
    public static readonly BrainState Approach = new("approach", 0);
    public static readonly BrainState Windup = new("windup", 1);
    public static readonly BrainState Strike = new("strike", 2);
    public static readonly BrainState Recover = new("recover", 3);
    public static readonly BrainState Circle = new("circle", 4);
    public static readonly BrainState Staggered = new("staggered", 5);
    public static readonly BrainState Tired = new("tired", 6);
    public static readonly BrainState Ability = new("ability", 7);
    public static readonly BrainState Evade = new("evade", 8);

    public static readonly DartList<BrainState> Values = DartList<BrainState>.Unmodifiable(new BrainState[] { Approach, Windup, Strike, Recover, Circle, Staggered, Tired, Ability, Evade });

    private BrainState(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>Cómo terminó.</summary>
public sealed partial class FightResult : DartEnum
{
    public static readonly FightResult Victory = new("victory", 0);
    public static readonly FightResult Defeat = new("defeat", 1);

    public static readonly DartList<FightResult> Values = DartList<FightResult>.Unmodifiable(new FightResult[] { Victory, Defeat });

    private FightResult(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>Lo que pasó en un paso (efectos, HUD y la sala).</summary>
public sealed partial class FightEventKind : DartEnum
{
    /// <summary>Una criatura prepara un golpe ([target], [at] = la marca).</summary>
    public static readonly FightEventKind Windup = new("windup", 0);
    /// <summary>El golpe cae ([value] = peso; [text] = técnica o '').</summary>
    public static readonly FightEventKind Impact = new("impact", 1);
    /// <summary>La preparación se cortó (tambaleada).</summary>
    public static readonly FightEventKind Interrupt = new("interrupt", 2);
    /// <summary>Alguien recibió daño ([value]).</summary>
    public static readonly FightEventKind Hit = new("hit", 3);
    /// <summary>Una reacción de elementos ([text] = su nombre).</summary>
    public static readonly FightEventKind Reaction = new("reaction", 4);
    /// <summary>Postura llena: quebrada.</summary>
    public static readonly FightEventKind Broken = new("broken", 5);
    /// <summary>Tambaleada [value] s.</summary>
    public static readonly FightEventKind Staggered = new("staggered", 6);
    /// <summary>Aguante 0: cansada.</summary>
    public static readonly FightEventKind Tired = new("tired", 7);
    /// <summary>Una habilidad soltada ([text] = técnica; [value] 1 si fue combo).</summary>
    public static readonly FightEventKind Ability = new("ability", 8);
    /// <summary>Un parry del jugador [actor] contra [target].</summary>
    public static readonly FightEventKind Parry = new("parry", 9);
    /// <summary>La montura de [actor] se cansó: el jugador se baja.</summary>
    public static readonly FightEventKind Dismount = new("dismount", 10);
    public static readonly FightEventKind Joined = new("joined", 11);
    public static readonly FightEventKind Left = new("left", 12);
    public static readonly FightEventKind End = new("end", 13);
    /// <summary>El rayo que corrió por el agua (`combate_v3.md` §6.1).</summary>
    public static readonly FightEventKind Shock = new("shock", 14);

    /// <summary>La Barrera de [actor] paró el golpe a [target] (`forja_y_hechizos.md` §2.7).</summary>
    public static readonly FightEventKind Warded = new("warded", 15);

    public static readonly DartList<FightEventKind> Values = DartList<FightEventKind>.Unmodifiable(new FightEventKind[] { Windup, Impact, Interrupt, Hit, Reaction, Broken, Staggered, Tired, Ability, Parry, Dismount, Joined, Left, End, Shock, Warded });

    private FightEventKind(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

public partial class FightEvent
{
    public readonly FightEventKind Kind;
    public readonly string Actor;
    public readonly string Target;
    public readonly string Text;
    public readonly Vector3 At;
    public readonly double Value;

    public FightEvent(FightEventKind kind, string actor = "", string target = "", Vector3 at = null, double value = 0.0, string text = "")
    {
        this.Kind = kind;
        this.Actor = actor;
        this.Target = target;
        this.At = at;
        this.Value = value;
        this.Text = text;
    }

    public static FightEvent FromJson(DartMap<string, object> j)
    {
        var p = D.AsList<object>(j["p"]);
        return new FightEvent(FightEventKind.Values[D.Whole(j["k"])], actor: ((string)j["a"]) ?? "", target: ((string)j["t"]) ?? "", at: (p is null) ? (Vector3)(null) : (Vector3)(Vector3.Create((D.Num(p[0])), (D.Num(p[1])), (D.Num(p[2])))), value: ((D.NumOrNull(j["v"])) is { } t1_ ? t1_ : default(double?)) ?? 0.0, text: ((string)j["x"]) ?? "");
    }

    public DartMap<string, object> ToJson()
    {
        return D.Build(new DartMap<string, object>(), l2_ =>
        {
            l2_["k"] = Kind.Index;
            if (DartString.IsNotEmpty(Actor))
            {
                l2_["a"] = Actor;
            }
            if (DartString.IsNotEmpty(Target))
            {
                l2_["t"] = Target;
            }
            if (At is not null)
            {
                l2_["p"] = DartList<double>.Of(new double[] { At.X, At.Y, At.Z });
            }
            if (Value != 0)
            {
                l2_["v"] = Value;
            }
            if (DartString.IsNotEmpty(Text))
            {
                l2_["x"] = Text;
            }
        });
    }
}

/// <summary>
/// Una criatura en la pelea: sus stats ([c]), dónde está (la escribe el
/// controlador cada cuadro) y lo que su cerebro pide ([goal], [look],
/// [speed], [crouch]).
/// </summary>
public partial class Fighter
{
    public readonly Combatant C;
    public readonly double Size;
    /// <summary>Dueño (compañeras): id del jugador.</summary>
    public readonly string Owner;
    public readonly WildPosture Posture;
    // Lo que escribe el controlador.
    public readonly Vector3 Pos = new Vector3(default(Vector3.CtorZero));
    public double RunSpeed = 4.0;
    /// <summary>La monta su dueño: el cerebro no corre, pelea con sus clics (§9).</summary>
    public bool Ridden = false;
    // Lo que pide el cerebro.
    public readonly Vector3 Goal = new Vector3(default(Vector3.CtorZero));
    public readonly Vector3 Look = new Vector3(default(Vector3.CtorZero));
    public double Speed = 3.0;
    public bool Crouch = false;
    // El cerebro.
    public BrainState State = BrainState.Approach;
    public double Timer = 0.0;
    public string Target;
    /// <summary>Punto del golpe (zarpazo) o la marca (técnica).</summary>
    public readonly Vector3 Aim = new Vector3(default(Vector3.CtorZero));
    /// <summary>
    /// Este ataque es una técnica de su elemento (cierra cada vuelta del
    /// patrón, §18.2).
    /// </summary>
    public bool Technique = false;
    public long Attacks = 0;
    /// <summary>Sus ataques propios, en orden (§18.2).</summary>
    private DartList<WildMove> PatternLate;
    private bool PatternLateSet;
    public DartList<WildMove> Pattern
    {
        get
        {
            if (!PatternLateSet) { PatternLate = WildMoves.PatternOf(C.Species, Size); PatternLateSet = true; }
            return PatternLate;
        }
        set { PatternLate = value; PatternLateSet = true; }
    }
    /// <summary>Va en plena embestida o salto: el golpe se resuelve al llegar.</summary>
    public bool Lunging = false;
    /// <summary>
    /// La salvaje de ritmo de `--prueba` (F8, §18.10): no se mueve de
    /// [home] y muerde de frente con ritmo fijo, contado en [rhythmT]
    /// desde que aparece.
    /// </summary>
    public bool Rhythm = false;
    public double RhythmT = 0.0;
    public readonly Vector3 Home = new Vector3(default(Vector3.CtorZero));
    /// <summary>
    /// Atención por blanco (§8.1): `j:id` del jugador o el id de una
    /// compañera.
    /// </summary>
    public readonly DartMap<string, double> Attention = new DartMap<string, double>();
    public double Stagger = 0.0;
    /// <summary>
    /// Se encoge tras un débil (§4.2): para como tambaleada pero no cuenta
    /// para el ×1,5 ni para los combos.
    /// </summary>
    public double Flinch = 0.0;
    /// <summary>Quebrada (§4.1): ×1,5 y el fuerte es golpe decisivo.</summary>
    public double Broken = 0.0;
    /// <summary>Expuesta tras una habilidad (§7.3): ×1,3 a los golpes del jugador.</summary>
    public double Exposed = 0.0;
    /// <summary>La tambaleó un jugador (parry, fuerte o flecha a tope): combo.</summary>
    public bool OpenByPlayer = false;
    /// <summary>Lenta por la Lanza de hielo (s, §17.6): corre ×0,6.</summary>
    public double Slow = 0.0;
    /// <summary>Vigor (s, §17.6): +20 % de daño; [boostNext] ×1,5 a su próxima Q.</summary>
    public double Vigor = 0.0;
    public bool BoostNext = false;
    // Compañeras.
    public double Charge = 0.0;
    public double ChargeRate = 1.0;
    public double BasicCd = 0.0;
    public double SecondCd = 0.0;
    public double DodgeCd = 0.0;
    /// <summary>Reloj de los estados por pilas (cada 2 s).</summary>
    public double DotClock = 0.0;
    /// <summary>Tiempos de los estados que duran segundos.</summary>
    public readonly DartMap<Status, double> Timed = new DartMap<Status, double>();

    public Fighter(Combatant c, double size = 1.0, string owner = "")
    {
        this.C = c;
        this.Size = size;
        this.Owner = owner;
        this.Posture = new WildPosture(c.Level);
    }

    public static Fighter FromJson(DartMap<string, object> j)
    {
        var f = new Fighter(Combatant.FromJson((D.AsMap<object, object>(j["c"])).Cast<string, object>()), size: ((D.NumOrNull(j["sz"])) is { } t3_ ? t3_ : default(double?)) ?? 1.0, owner: ((string)j["o"]) ?? "");
        f.Posture.ReadJson(((D.AsMap<object, object>(j["po"])) is { } t4_ ? t4_.Cast<string, object>() : default(DartMap<string, object>)) ?? new DartMap<string, object>());
        var am = (D.AsList<object>(j["am"])) ?? DartList<object>.Unmodifiable(new object[] { 0L, 0L, 0L });
        f.Ridden = D.Eq(j["r"], true);
        f.State = BrainState.Values[D.WholeOrNull(j["st"]) ?? 0];
        f.Timer = ((D.NumOrNull(j["ti"])) is { } t6_ ? t6_ : default(double?)) ?? 0.0;
        f.Target = (string)j["tg"];
        f.Technique = D.Eq(j["te"], true);
        f.Attacks = D.WholeOrNull(j["at"]) ?? 0;
        f.Lunging = j["lg"] is not null;
        f.Rhythm = j["rh"] is not null;
        f.RhythmT = ((D.NumOrNull(j["rh"])) is { } t8_ ? t8_ : default(double?)) ?? 0.0;
        f.Stagger = ((D.NumOrNull(j["sg"])) is { } t9_ ? t9_ : default(double?)) ?? 0.0;
        f.Broken = ((D.NumOrNull(j["br"])) is { } t10_ ? t10_ : default(double?)) ?? 0.0;
        f.Exposed = ((D.NumOrNull(j["ex"])) is { } t11_ ? t11_ : default(double?)) ?? 0.0;
        f.OpenByPlayer = D.Eq(j["op"], true);
        f.Slow = ((D.NumOrNull(j["sl"])) is { } t12_ ? t12_ : default(double?)) ?? 0.0;
        f.Vigor = ((D.NumOrNull(j["vg"])) is { } t13_ ? t13_ : default(double?)) ?? 0.0;
        f.BoostNext = j["bn"] is not null;
        f.Charge = ((D.NumOrNull(j["ch"])) is { } t14_ ? t14_ : default(double?)) ?? 0.0;
        f.ReadOrders(j);
        f.ReadRhythm(j);
        f.ChargeRate = ((D.NumOrNull(j["cr"])) is { } t15_ ? t15_ : default(double?)) ?? 1.0;
        f.Aim.SetValues((D.Num(am[0])), (D.Num(am[1])), (D.Num(am[2])));
        var hm = D.AsList<object>(j["hm"]);
        if (hm is not null)
        {
            f.Home.SetValues((D.Num(hm[0])), (D.Num(hm[1])), (D.Num(hm[2])));
        }
        var gl = (D.AsList<object>(j["gl"])) ?? am;
        f.Goal.SetValues((D.Num(gl[0])), (D.Num(gl[1])), (D.Num(gl[2])));
        var lk = (D.AsList<object>(j["lk"])) ?? am;
        f.Look.SetValues((D.Num(lk[0])), (D.Num(lk[1])), (D.Num(lk[2])));
        f.Speed = ((D.NumOrNull(j["sp"])) is { } t16_ ? t16_ : default(double?)) ?? 3.0;
        f.Crouch = D.Eq(j["cu"], true);
        var tm = (D.AsMap<object, object>(j["tm"])) ?? new DartMap<object, object>();
        foreach (var e in tm.Entries)
        {
            f.Timed[Status.Values[DartInt.Parse((string)e.Key)]] = (D.Num(e.Value));
        }
        return f;
    }

    /// <summary>El ataque que viene (o el que prepara).</summary>
    public WildMove Move
    {
        get => (Pounce && FarMove is { } far) ? far : Pattern[D.Mod((D.Mod(Attacks, (Pattern.Length + 1))), Pattern.Length)];
    }

    /// <summary>Le toca la técnica de su elemento: después de cada vuelta.</summary>
    public bool TechniqueNext
    {
        get => C.Elements.IsNotEmpty && ((D.Mod(Attacks, (Pattern.Length + 1))) == Pattern.Length);
    }

    /// <summary>
    /// El último ataque que soltó (para resolverlo contra el jugador). Sale
    /// de [attacks]: igual en todas las PCs.
    /// </summary>
    public WildMove LastMove
    {
        get
        {
            if (LastPounce && FarMove is { } far)
            {
                return far;
            }
            long i = D.Mod((Attacks - 1), (Pattern.Length + 1));
            return Pattern[(i < Pattern.Length) ? i : 0L];
        }
    }

    /// <summary>Hasta dónde llega el ataque que viene.</summary>
    public double MoveRange
    {
        get => Move.RangeFor(Reach);
    }

    /// <summary>
    /// Cuánto tarda en llegar al golpear (§18.8): la mordida y el zarpazo
    /// son un tirón corto; la embestida y el salto, una carrera.
    /// </summary>
    public double LungeTime
    {
        get => (LastMove.Dash > 0L) ? ActionFight.DashTime : ActionFight.BiteTime;
    }

    /// <summary>Lo más cerca que se pone de su blanco (§18.2: no se pega).</summary>
    public double MinGap
    {
        get => Radius + 0.6;
    }

    /// <summary>
    /// Dónde frena al dar su golpe (§18.6): a su alcance, no encima, para
    /// que el jugador le siga viendo la cabeza.
    /// </summary>
    public double StrikeGap
    {
        get => System.Math.Max(MoveRange * 0.85, MinGap);
    }

    /// <summary>
    /// Hasta dónde se lanza al golpear (§18.8, §18.10): se frena en el
    /// contacto, a su radio + el del jugador (no lo atraviesa); su cabeza o
    /// garra llega igual y lo empuja.
    /// </summary>
    public double TouchGap
    {
        get => Radius + BodyContact.PlayerRadius + 0.05;
    }

    /// <summary>
    /// Lo mismo contra el jugador, que tiene su cuerpo real: la meta va más
    /// cerca y la pantalla frena cuando lo que se ve lo toca
    /// (`golpes_reales.md` §3.6).
    /// </summary>
    public double PlayerTouchGap
    {
        get => Radius * 0.4 + BodyContact.PlayerRadius + 0.05;
    }

    /// <summary>Lo que alcanza su parte que golpea, desde su centro (§18.8).</summary>
    public double ContactReach
    {
        get => Radius + 0.45 * Reach * LastMove.Reach;
    }

    public bool Tired
    {
        get => C.Tired;
    }

    public bool Wild
    {
        get => C.Side == Side.Wild;
    }

    public string Id
    {
        get => C.Id;
    }

    /// <summary>Radio del cuerpo (para golpes y flechas).</summary>
    public double Radius
    {
        get => 0.4 + 0.5 * Size;
    }

    /// <summary>Rapidez relativa (§8.4): escala los tiempos del cerebro.</summary>
    public double Rel
    {
        get => D.Clamp((double)(C.Speed / 8L), 0.75, 1.3);
    }

    /// <summary>Alcance del zarpazo.</summary>
    public double Reach
    {
        get => 1.4 + 0.6 * Size;
    }

    public DartMap<string, object> ToJson()
    {
        return D.Build(new DartMap<string, object>(), l17_ =>
        {
            l17_["c"] = C.ToJson();
            l17_["sz"] = Size;
            l17_["o"] = Owner;
            l17_["po"] = Posture.ToJson();
            l17_["r"] = Ridden;
            l17_["st"] = State.Index;
            l17_["ti"] = Timer;
            l17_["tg"] = Target;
            l17_["am"] = DartList<double>.Of(new double[] { Aim.X, Aim.Y, Aim.Z });
            l17_["gl"] = DartList<double>.Of(new double[] { Goal.X, Goal.Y, Goal.Z });
            l17_["lk"] = DartList<double>.Of(new double[] { Look.X, Look.Y, Look.Z });
            l17_["sp"] = Speed;
            l17_["cu"] = Crouch;
            l17_["te"] = Technique;
            l17_["at"] = Attacks;
            if (Lunging)
            {
                l17_["lg"] = 1L;
            }
            if (Rhythm)
            {
                l17_["rh"] = RhythmT;
            }
            if (Rhythm)
            {
                l17_["hm"] = DartList<double>.Of(new double[] { Home.X, Home.Y, Home.Z });
            }
            l17_["sg"] = Stagger;
            l17_["br"] = Broken;
            l17_["ex"] = Exposed;
            l17_["op"] = OpenByPlayer;
            if (Slow > 0L)
            {
                l17_["sl"] = Slow;
            }
            if (Vigor > 0L)
            {
                l17_["vg"] = Vigor;
            }
            if (BoostNext)
            {
                l17_["bn"] = 1L;
            }
            l17_["ch"] = Charge;
            l17_["cr"] = ChargeRate;
            WriteOrders(l17_);
            WriteRhythm(l17_);
            l17_["tm"] = D.Build(new DartMap<string, double>(), l18_ =>
            {
                foreach (var e in Timed.Entries)
                {
                    l18_[$"{((Status)(object)e.Key).Index}"] = D.R(e.Value);
                }
            });
        });
    }
}

/// <summary>Un jugador dentro de la pelea.</summary>
public partial class FightPlayer
{
    public readonly string Id;
    public readonly Vector3 Pos = new Vector3(default(Vector3.CtorZero));
    /// <summary>Su criatura de la pelea (id del combatiente) o null.</summary>
    public string Creature;
    public bool Mounted = false;
    /// <summary>Segundos sin poder cambiar de criatura (§7.1).</summary>
    public double SwapLock = 0.0;
    /// <summary>La última salvaje que golpeó y hace cuánto (§7.2).</summary>
    public string LastHit;
    public double SinceHit = 99.0;
    /// <summary>Hacia dónde tiene alzada la Barrera (unitario); en cero, abajo.</summary>
    public readonly Vector3 Ward = new Vector3(default(Vector3.CtorZero));

    public FightPlayer(string id)
    {
        this.Id = id;
    }

    public static FightPlayer FromJson(DartMap<string, object> j)
    {
        var p = (D.AsList<object>(j["p"])) ?? DartList<object>.Unmodifiable(new object[] { 0L, 0L, 0L });
        var o19_ = new FightPlayer((string)j["id"]);
        o19_.Pos.SetValues((D.Num(p[0])), (D.Num(p[1])), (D.Num(p[2])));
        o19_.Creature = (string)j["c"];
        o19_.Mounted = D.Eq(j["m"], true);
        if (D.AsList<object>(j["w"]) is { } ward) o19_.Ward.SetValues(D.Num(ward[0]), D.Num(ward[1]), D.Num(ward[2]));
        o19_.SwapLock = ((D.NumOrNull(j["sl"])) is { } t20_ ? t20_ : default(double?)) ?? 0.0;
        return o19_;
    }

    public string Key
    {
        get => $"j:{Id}";
    }

    public DartMap<string, object> ToJson()
    {
        return new DartMap<string, object>
        {
            { "id", Id },
            { "p", DartList<double>.Of(new double[] { Pos.X, Pos.Y, Pos.Z }) },
            { "c", Creature },
            { "m", Mounted },
            { "sl", SwapLock },
            { "w", Ward.Length2 > 0.5 ? DartList<double>.Of(new double[] { Ward.X, Ward.Y, Ward.Z }) : null },
        };
    }
}

/// <summary>
/// Un golpe del jugador a una salvaje (arma, flecha), ya con el arco del
/// arma resuelto por quien lo dio (`combate.md` §11: cada PC decide lo
/// suyo).
/// </summary>
public partial class PlayerHit
{
    /// <summary>Daño base (arma × complemento).</summary>
    public readonly double Base;
    /// <summary>Multiplicador del golpe (combo, fuerte).</summary>
    public readonly double Mult;
    public readonly double Poise;
    public readonly bool Heavy;
    public readonly double Charge;
    public readonly bool Burn;
    public readonly bool Arrow;
    /// <summary>Del mandoble: su fuerte tambalea más (§17.2).</summary>
    public readonly bool TwoHand;
    /// <summary>Un hechizo de daño (§17.6): su id; trae su efecto.</summary>
    public readonly string Spell;

    public PlayerHit(double @base, double mult = 1.0, double poise = 1.0, bool heavy = false, double charge = 0.0, bool burn = false, bool arrow = false, bool twoHand = false, string spell = null)
    {
        this.Base = @base;
        this.Mult = mult;
        this.Poise = poise;
        this.Heavy = heavy;
        this.Charge = charge;
        this.Burn = burn;
        this.Arrow = arrow;
        this.TwoHand = twoHand;
        this.Spell = spell;
    }

    public static PlayerHit FromJson(DartMap<string, object> j)
    {
        return new PlayerHit(@base: ((D.NumOrNull(j["b"])) is { } t21_ ? t21_ : default(double?)) ?? 0.0, mult: ((D.NumOrNull(j["m"])) is { } t22_ ? t22_ : default(double?)) ?? 1.0, poise: ((D.NumOrNull(j["p"])) is { } t23_ ? t23_ : default(double?)) ?? 1.0, heavy: j["h"] is not null, charge: ((D.NumOrNull(j["c"])) is { } t24_ ? t24_ : default(double?)) ?? 0.0, burn: j["f"] is not null, arrow: j["a"] is not null, twoHand: j["d"] is not null, spell: (string)j["s"]);
    }

    public DartMap<string, object> ToJson()
    {
        return D.Build(new DartMap<string, object>(), l25_ =>
        {
            l25_["b"] = Base;
            l25_["m"] = Mult;
            l25_["p"] = Poise;
            if (Heavy)
            {
                l25_["h"] = 1L;
            }
            if (Charge != 0)
            {
                l25_["c"] = Charge;
            }
            if (Burn)
            {
                l25_["f"] = 1L;
            }
            if (Arrow)
            {
                l25_["a"] = 1L;
            }
            if (TwoHand)
            {
                l25_["d"] = 1L;
            }
            if (Spell is { } t26_) l25_["s"] = t26_;
        });
    }

    /// <summary>
    /// El mismo golpe con el daño ×[damage] y el desequilibrio ×[poise]
    /// (la parte del cuerpo que tocó, `combate.md` §18.12).
    /// </summary>
    public PlayerHit Scaled(double damage, double poise)
    {
        return new PlayerHit(@base: Base, mult: Mult * damage, poise: this.Poise * poise, heavy: Heavy, charge: Charge, burn: Burn, arrow: Arrow, twoHand: TwoHand, spell: Spell);
    }
}

/// <summary>
/// La pelea en tiempo real de una zona (`combate.md` §7–§9). Dart puro,
/// a paso fijo y serializable. El controlador escribe posiciones, lee
/// [Fighter.goal] para mover los cuerpos, resuelve lo del jugador (su
/// arma, su guardia) y avisa con [playerHit] y [guardOutcome].
/// </summary>
public partial class ActionFight
{
    // ── Números (§7, §8) ──
    public const double AbilityFillTime = 14.0;
    public const double ChargeOwnHit = 0.08;
    public const double ChargePlayerHit = 0.05;
    public const double ChargeParry = 0.15;
    public const double ChargeReaction = 0.1;
    public const double ComboMult = 1.5;
    public const double ExposedMult = 1.3;
    public const double ExposedTime = 3.0;
    public const double ComboStagger = 2.5;
    public const double AbilityStagger = 1.0;
    public const double AbilityDelay = 0.5;
    public const double ParryStagger = 1.2;
    public const double FirstStrikeStagger = 0.6;
    /// <summary>
    /// Un débil cuerpo a cuerpo que conecta la hace encogerse (§4.2):
    /// interrumpe su preparación.
    /// </summary>
    public const double LightFlinch = 0.15;
    public const long MaxWindingOnTarget = 2;
    public const double SwitchMargin = 1.3;
    public const double AttentionDecay = 0.9;
    public const double EvadeChance = 0.25;
    public const double TechniqueRange = 10.0;
    public const double MarkRadius = 2.0;
    public const double SwapLockTime = 8.0;
    public const double StrikeTime = 0.2;
    /// <summary>Lo que dura el lanzarse de la embestida o el salto (§18.2).</summary>
    public const double DashTime = 0.35;
    /// <summary>Lo que dura el lanzarse de la embestida o el salto (§18.2).</summary>
    public const double BiteTime = 0.18;
    /// <summary>
    /// La salvaje de ritmo (F8, §18.10): un golpe cada [rhythmPeriod] s
    /// exactos desde que aparece, con [rhythmWindup] s de preparación.
    /// </summary>
    public const double RhythmPeriod = 2.5;
    /// <summary>
    /// La salvaje de ritmo (F8, §18.10): un golpe cada [rhythmPeriod] s
    /// exactos desde que aparece, con [rhythmWindup] s de preparación.
    /// </summary>
    public const double RhythmWindup = 0.8;
    /// <summary>
    /// Alcance de la mordida de la de ritmo desde su centro (u): llega a
    /// quien está a 3 u delante sin moverse de su sitio (§18.10).
    /// Cuánto se corre de lado al rondarte (u): poco, para no rodearte.
    /// </summary>
    public const double CircleSide = 0.3;
    /// <summary>
    /// La de ritmo se queda a esto de ti (u) y se reacomoda si la
    /// distancia cambia más de [rhythmSlack] (§18.15).
    /// </summary>
    public const double RhythmGap = 3.0;
    /// <summary>
    /// La de ritmo se queda a esto de ti (u) y se reacomoda si la
    /// distancia cambia más de [rhythmSlack] (§18.15).
    /// </summary>
    public const double RhythmSlack = 0.75;
    public const double RhythmReach = 3.6;
    /// <summary>Rapidez con la que vuelve a su sitio si la sacaron (u/s).</summary>
    public const double RhythmReturn = 6.0;
    public readonly long ZoneId;
    public readonly bool Ambush;
    public readonly bool WaterZone;
    public readonly long Seed;
    public long _rng;
    public readonly DartMap<string, Fighter> Fighters = new DartMap<string, Fighter>();
    public readonly DartMap<string, FightPlayer> Players = new DartMap<string, FightPlayer>();
    /// <summary>
    /// Lo que comieron las criaturas de cada jugador (`pesca_y_cocina.md`
    /// §6.5): ataque y aguante, por dueño. Vale en cualquier pelea que
    /// surja mientras dure; lo pone el controlador (y el coop, `f6comida`).
    /// </summary>
    public DartMap<string, FightMeal> Meals = new DartMap<string, FightMeal>();
    public readonly DartList<FightEvent> Events = new DartList<FightEvent>();
    public FightResult Result;
    public double Time = 0.0;
    /// <summary>El primer golpe del jugador aún no cayó (primer golpe, §2).</summary>
    public bool FirstStrikePending = true;

    public ActionFight(long zoneId, DartList<Fighter> wild, bool ambush = false, bool waterZone = false, long seed = 1)
    {
        this.ZoneId = zoneId;
        this.Ambush = ambush;
        this.WaterZone = waterZone;
        this.Seed = seed;
        this._rng = (seed == 0) ? 1L : System.Math.Abs(seed);
        foreach (var f in wild)
        {
            Fighters[f.Id] = f;
        }
    }

    public static ActionFight FromJson(DartMap<string, object> j)
    {
        var fs = D.Build(new DartList<Fighter>(), l27_ =>
        {
            foreach (var f in ((D.AsList<object>(j["f"])) ?? new DartList<object>()))
            {
                l27_.Add(Fighter.FromJson((D.AsMap<object, object>(f)).Cast<string, object>()));
            }
        });
        var fight = new ActionFight(zoneId: D.Whole(j["z"]), wild: D.Build(new DartList<Fighter>(), l28_ =>
        {
            foreach (var f in fs)
            {
                if (f.Wild)
                {
                    l28_.Add(f);
                }
            }
        }), ambush: D.Eq(j["em"], true), waterZone: D.Eq(j["ag"], true), seed: D.WholeOrNull(j["s"]) ?? 1);
        foreach (var f in fs)
        {
            if (!f.Wild)
            {
                fight.Fighters[f.Id] = f;
            }
        }
        foreach (var p in ((D.AsList<object>(j["j"])) ?? new DartList<object>()))
        {
            var fp = FightPlayer.FromJson((D.AsMap<object, object>(p)).Cast<string, object>());
            fight.Players[fp.Id] = fp;
        }
        fight._rng = D.WholeOrNull(j["rng"]) ?? fight._rng;
        fight.Time = ((D.NumOrNull(j["t"])) is { } t31_ ? t31_ : default(double?)) ?? 0.0;
        fight.FirstStrikePending = !D.Eq(j["fs"], false);
        fight.Result = (j["r"] is null) ? (FightResult)(null) : (FightResult)(FightResult.Values[D.Whole(j["r"])]);
        return fight;
    }

    public FightMeal _mealOf(Fighter f)
    {
        return f.Wild ? FightMeal.None : (Meals[f.Owner] ?? FightMeal.None);
    }

    public IEnumerable<Fighter> Wild
    {
        get => Fighters.Values.Where((Fighter f) => f.Wild);
    }

    public IEnumerable<Fighter> Party
    {
        get => Fighters.Values.Where((Fighter f) => !f.Wild);
    }

    public long WildLevels
    {
        get => Wild.Fold(0L, (long s, Fighter f) => s + f.C.Level);
    }

    public double _rand()
    {
        _rng = (_rng * 1103515245 + 12345) & 0x7fffffff;
        return (double)_rng / 0x7fffffff;
    }

    /// <summary>Daño de una salvaje al jugador (§8.3), sin armadura ni bloqueo.</summary>
    public static double PlayerDamage(long level, double weight)
    {
        return (5L + 1.8 * level) * weight;
    }

    /// <summary>
    /// [player] entra (con su criatura si la trae). Devuelve false si ya
    /// estaba o la pelea terminó.
    /// </summary>
    public bool Join(string player, Fighter creature = null, bool mounted = false)
    {
        if ((Result is not null) || Players.ContainsKey(player))
        {
            return false;
        }
        var p = Players[player] = new FightPlayer(player);
        if (creature is not null)
        {
            Fighters[creature.Id] = creature;
            creature.Ridden = mounted;
            p.Creature = creature.Id;
            p.Mounted = mounted;
        }
        Events.Add(new FightEvent(FightEventKind.Joined, actor: player));
        return true;
    }

    /// <summary>[player] sale (con su criatura).</summary>
    public void Leave(string player)
    {
        var p = Players.Remove(player);
        if (p is null)
        {
            return;
        }
        if (p.Creature is not null)
        {
            Fighters.Remove(p.Creature);
        }
        foreach (var w in Wild)
        {
            w.Attention.RemoveOrNull(p.Key);
            if (p.Creature is not null)
            {
                w.Attention.RemoveOrNull(p.Creature);
            }
            if ((w.Target == p.Key) || (w.Target == p.Creature))
            {
                _retarget(w);
            }
        }
        Events.Add(new FightEvent(FightEventKind.Left, actor: player));
        if (Players.IsEmpty)
        {
            _end(FightResult.Defeat);
        }
    }

    /// <summary>
    /// V en la pelea (§7.1): cambia la criatura de [player] por [next]
    /// (null: la guarda). Devuelve false si está bloqueado.
    /// </summary>
    public bool SwapCreature(string player, Fighter next, bool mounted = false)
    {
        var p = Players[player];
        if ((p is null) || p.SwapLock > 0L)
        {
            return false;
        }
        if (p.Creature is not null)
        {
            Fighters.Remove(p.Creature);
        }
        p.Creature = null;
        p.Mounted = false;
        if (next is not null)
        {
            next.Charge = 0.0;
            next.Ridden = mounted;
            Fighters[next.Id] = next;
            p.Creature = next.Id;
            p.Mounted = mounted;
            p.SwapLock = SwapLockTime;
        }
        return true;
    }

    /// <summary>Fighter de la criatura de [player] (null si no trae).</summary>
    public Fighter CreatureOf(string player)
    {
        var id = (Players[player] is { } t32_ ? t32_.Creature : default(string));
        return (id is null) ? (Fighter)(null) : (Fighter)(Fighters[id]);
    }

    /// <summary>
    /// Avanza un paso fijo [dt]. [simulateWild]: el anfitrión (o solo)
    /// piensa a las salvajes. [localOwner]: el jugador cuyas criaturas
    /// piensa esta PC (cada PC piensa la suya, §11).
    /// </summary>
    public void Step(double dt, bool simulateWild = true, string localOwner = null)
    {
        if (Result is not null)
        {
            return;
        }
        Time += dt;
        foreach (var p in Players.Values)
        {
            p.SwapLock = System.Math.Max(0.0, p.SwapLock - dt);
            p.SinceHit += dt;
            p.Track(dt);
        }
        foreach (var f in Fighters.Values.ToList())
        {
            if (f.Tired)
            {
                if (f.State != BrainState.Tired)
                {
                    _tire(f);
                }
                _restGoal(f);
                continue;
            }
            f.Stagger = System.Math.Max(0.0, f.Stagger - dt);
            f.Flinch = System.Math.Max(0.0, f.Flinch - dt);
            f.Braced = System.Math.Max(0.0, f.Braced - dt);
            f.SinceFlinch += dt;
            f.Broken = System.Math.Max(0.0, f.Broken - dt);
            f.Exposed = System.Math.Max(0.0, f.Exposed - dt);
            f.Slow = System.Math.Max(0.0, f.Slow - dt);
            f.Vigor = System.Math.Max(0.0, f.Vigor - dt);
            if (f.Stagger <= 0L)
            {
                f.OpenByPlayer = false;
            }
            _statuses(f, dt);
            Soak(f, dt);
            if (f.Wild)
            {
                f.Posture.Step(dt);
                double decay = D.Pow(AttentionDecay, dt);
                f.Attention.UpdateAll((string _1, double v) => v * decay);
                if (simulateWild)
                {
                    _wildBrain(f, dt);
                }
                if (f.Slow > 0L)
                {
                    f.Speed *= Spells.SlowFactor;
                }
            }
            else
            {
                f.BasicCd = System.Math.Max(0.0, f.BasicCd - dt);
                f.SecondCd = System.Math.Max(0.0, f.SecondCd - dt);
                f.DodgeCd = System.Math.Max(0.0, f.DodgeCd - dt);
                if (f.Charge < 1L)
                {
                    f.Charge = System.Math.Min(1.0, f.Charge + (dt / AbilityFillTime) * f.ChargeRate);
                }
                if ((!f.Ridden) && ((localOwner is null) || (f.Owner == localOwner)))
                {
                    _partyBrain(f, dt);
                }
            }
        }
        if (simulateWild && Wild.IsNotEmpty && Wild.Every((Fighter w) => w.Tired))
        {
            _end(FightResult.Victory);
        }
    }

    public void _end(FightResult r)
    {
        if (Result is not null)
        {
            return;
        }
        Result = r;
        Events.Add(new FightEvent(FightEventKind.End, value: (double)r.Index));
    }

    public void _tire(Fighter f)
    {
        var o33_ = f;
        o33_.State = BrainState.Tired;
        o33_.Stagger = 0.0;
        o33_.Target = null;
        Events.Add(new FightEvent(FightEventKind.Tired, target: f.Id, at: f.Pos.Clone()));
        if ((!f.Wild) && f.Ridden)
        {
            Events.Add(new FightEvent(FightEventKind.Dismount, actor: f.Owner));
            f.Ridden = false;
            var p = Players[f.Owner];
            if (p is not null)
            {
                p.Mounted = false;
            }
        }
    }

    public void _restGoal(Fighter f)
    {
        f.Goal.SetFrom(f.Pos);
        var o34_ = f;
        o34_.Speed = 1.0;
        o34_.Crouch = false;
    }

    // ── Estados por segundos (§7.4) ──
    public void _statuses(Fighter f, double dt)
    {
        if (f.Timed.IsNotEmpty)
        {
            f.Timed.UpdateAll((Status _1, double v) => v - dt);
            f.Timed.RemoveWhere((Status s, double v) =>
            {
                if (v > 0L)
                {
                    return false;
                }
                f.C.Statuses.RemoveOrNull(s);
                return true;
            });
        }
        f.DotClock += dt;
        if (f.DotClock < 2L)
        {
            return;
        }
        f.DotClock -= 2L;
        var st = f.C.Statuses;
        foreach (var s in DartList<Status>.Of(new Status[] { Status.Burn, Status.Spores }))
        {
            long n = st.Get(s) ?? 0;
            if (n <= 0)
            {
                continue;
            }
            _damage(f, (double)n, source: "");
            if (n <= 1)
            {
                st.RemoveOrNull(s);
            }
            else
            {
                st[s] = n - 1;
            }
        }
        long light = st.Get(Status.Light) ?? 0;
        if (light > 0 && (!f.Wild))
        {
            f.C.Hp = System.Math.Min((double)f.C.MaxHp, f.C.Hp + light);
        }
    }

    public void _addStatus(Fighter f, Status s, long n = 1)
    {
        var st = f.C.Statuses;
        switch (s)
        {
            case var c35_ when c35_ == Status.Wet:
                st[s] = 1L;
                f.Timed[s] = 6.0;
                break;
            case var c36_ when c36_ == Status.Charged:
                st[s] = 1L;
                f.Timed[s] = 3.0;
                break;
            case var c37_ when c37_ == Status.Stun:
                _stagger(f, 1.5);
                break;
            case var c38_ when c38_ == Status.Mud:
                long v = (st.Get(s) ?? 0) + n;
                if (v >= 5)
                {
                    st.RemoveOrNull(s);
                    _stagger(f, 2.0);
                }
                else
                {
                    st[s] = v;
                }
                break;
            case var c39_ when ((c39_ == Status.Burn || c39_ == Status.Spores) || c39_ == Status.Light):
                st[s] = System.Math.Min(Elements.Cap(s), (st.Get(s) ?? 0) + n);
                break;
            default: throw new DartStateError("switch");
        }
    }

    /// <summary>Quita [amount] de aguante a [f]; suma atención a [source].</summary>
    public void _damage(Fighter f, double amount, string source)
    {
        if (f.Tired || amount <= 0L)
        {
            return;
        }
        // La comida le da aguante (`pesca_y_cocina.md` §6.5).
        amount *= _mealOf(f).TakenScale(ridden: f.Ridden);
        // Montada, el jinete la cubre (§9.2): una parte, con tope por golpe.
        if ((!f.Wild) && f.Ridden)
        {
            amount = MountGuard.Taken(amount, (double)f.C.MaxHp);
        }
        f.C.Hp = System.Math.Max(0.0, f.C.Hp - amount);
        // La de ritmo es para medir: nunca se cansa, se repone (§18.15).
        if (f.Rhythm && f.C.Hp < f.C.MaxHp * 0.2)
        {
            f.C.Hp = (double)f.C.MaxHp;
        }
        if (f.Wild && DartString.IsNotEmpty(source))
        {
            bool first = !f.Attention.ContainsKey(source);
            f.Attention[source] = (f.Attention.Get(source) ?? 0.0) + amount + (first ? 5L : 0L);
        }
        Events.Add(new FightEvent(FightEventKind.Hit, actor: source, target: f.Id, at: f.Pos.Clone(), value: amount, text: HitTag()));
        if (f.Tired)
        {
            _tire(f);
        }
    }

    public void _stagger(Fighter f, double seconds, bool byPlayer = false)
    {
        if (f.Tired || seconds <= 0L)
        {
            return;
        }
        bool interrupted = (f.State == BrainState.Windup) || (f.State == BrainState.Strike);
        f.Stagger = System.Math.Max(f.Stagger, seconds);
        if (byPlayer)
        {
            f.OpenByPlayer = true;
        }
        if (f.Wild || (!f.Ridden))
        {
            var o40_ = f;
            o40_.State = BrainState.Staggered;
            o40_.Timer = 0.0;
        }
        if (interrupted)
        {
            Events.Add(new FightEvent(FightEventKind.Interrupt, actor: f.Id));
        }
        Events.Add(new FightEvent(FightEventKind.Staggered, target: f.Id, value: seconds));
    }

    /// <summary>Se encoge (§4.2): interrumpe su preparación sin abrirla.</summary>
    public void _flinch(Fighter f, bool force = false)
    {
        if (f.Tired || (!f.Wild) || f.Stagger > 0L || ((!force) && Shrugs(f)))
        {
            return;
        }
        bool interrupted = (f.State == BrainState.Windup) || (f.State == BrainState.Strike);
        var o41_ = f;
        o41_.Flinch = LightFlinch;
        o41_.State = BrainState.Staggered;
        o41_.Timer = 0.0;
        if (interrupted)
        {
            Events.Add(new FightEvent(FightEventKind.Interrupt, actor: f.Id));
        }
    }

    public void _poise(Fighter f, double poise, bool byPlayer = false)
    {
        if ((!f.Wild) || f.Tired)
        {
            return;
        }
        if (f.Posture.Add(poise))
        {
            f.Broken = WildPosture.BrokenTime;
            _stagger(f, WildPosture.BrokenTime, byPlayer: byPlayer);
            Events.Add(new FightEvent(FightEventKind.Broken, target: f.Id, at: f.Pos.Clone()));
        }
    }

    /// <summary>
    /// Un golpe del jugador [player] a la salvaje [wildId] (§4, §5). Devuelve
    /// el daño hecho (0 si no aplica).
    /// </summary>
    public double PlayerHit(string player, string wildId, global::Worldloom.Features.Combat.Domain.PlayerHit h)
    {
        var f = Fighters[wildId];
        var p = Players[player];
        if ((f is null) || (!f.Wild) || f.Tired || (Result is not null))
        {
            return 0.0;
        }
        double mult = h.Mult;
        if (f.Broken > 0L)
        {
            mult *= h.Heavy ? 2.0 : 1.5;
        }
        else if (f.Stagger > 0L)
        {
            mult *= 1.5;
        }
        if (f.Exposed > 0L)
        {
            mult *= ExposedMult;
        }
        var spell = Spells.ById(h.Spell);
        var element = (spell is { } t42_ ? t42_.Element : default(CreatureElement));
        Reaction reaction = default;
        if (element is not null)
        {
            mult *= Elements.Affinity(element, f.C.Elements);
            if (WaterZone && (element == CreatureElement.Fire))
            {
                mult *= 0.75;
            }
            // Combinar elementos (§17.8): mojar y luego el rayo es Tormenta.
            reaction = Elements.Reaction(element, f.C.Statuses);
            if ((reaction == Reaction.Storm) || (reaction == Reaction.Bake))
            {
                mult *= 1.5;
            }
        }
        double dmg = (double)System.Math.Max(1L, D.Round((h.Base * mult * (1L - f.C.DefensePercent))));
        var source = $"j:{player}";
        _hitElement = element;
        _hitAffinity = (element is null) ? 1.0 : Elements.Affinity(element, f.C.Elements);
        _damage(f, dmg, source: source);
        _hitElement = null;
        if (h.Burn)
        {
            _addStatus(f, Status.Burn);
        }
        if (reaction is not null)
        {
            _react(CreatureOf(player), f, reaction, dmg, source: source);
        }
        else if (spell is not null)
        {
            _spellEffect(f, spell, h.Charge);
        }
        // Después de la reacción: su nombre va con el número de este.
        if (element == CreatureElement.Wind)
        {
            Conduct(f, dmg, source);
        }
        _poise(f, h.Poise * ((f.Exposed > 0L) ? 2L : 1L), byPlayer: true);
        if (FirstStrikePending)
        {
            FirstStrikePending = false;
            if (!Ambush)
            {
                _stagger(f, FirstStrikeStagger, byPlayer: true);
            }
        }
        if (h.Heavy)
        {
            bool full = h.Charge >= 0.99;
            _stagger(f, h.TwoHand ? (full ? 1.4 : 0.8) : (full ? 1.0 : 0.5), byPlayer: true);
        }
        else if (h.Arrow && h.Charge >= 0.95)
        {
            _stagger(f, 0.3, byPlayer: true);
        }
        else if (reaction is not null)
        {
            // La reacción ya hizo lo suyo (la Tormenta tambalea).
        }
        else
        {
            _flinch(f, force: h.Spell == Spells.Rayo);
            // también las flechas (§17.3)
            // El rayo encoge más (§17.8).
            if ((h.Spell == Spells.Rayo) && f.Flinch > 0L)
            {
                f.Flinch = Spells.StunTime;
            }
        }
        if (p is not null)
        {
            p.LastHit = wildId;
            p.SinceHit = 0.0;
            var mine = CreatureOf(player);
            if (mine is not null)
            {
                _gainCharge(mine, ChargePlayerHit);
            }
        }
        return dmg;
    }

    /// <summary>
    /// El efecto de un hechizo de daño (§17.6). El empuje de la tierra lo
    /// hace el controlador (mueve el cuerpo); aquí su quiebre ya viene ×3.
    /// </summary>
    public void _spellEffect(Fighter f, SpellDef s, double charge)
    {
        switch (s.Id)
        {
            case var c43_ when c43_ == Spells.Fuego:
                _addStatus(f, Status.Burn, n: (charge >= 0.99) ? 2L : 1L);
                break;
            case var c44_ when c44_ == Spells.Hielo:
                f.Slow = Spells.SlowTime;
                break;
            case var c45_ when c45_ == Spells.Agua:
                f.C.Statuses.RemoveOrNull(Status.Burn);
                _addStatus(f, Status.Wet);
                break;
            case var c46_ when c46_ == Spells.Rayo:
                _addStatus(f, Status.Charged);
                break;
        }
    }

    /// <summary>
    /// El jugador [player] sanó a su compañera ([fraction] de su aguante,
    /// §17.6). Devuelve lo curado.
    /// </summary>
    public double HealCreature(string player, double fraction)
    {
        var m = CreatureOf(player);
        if ((m is null) || m.Tired)
        {
            return 0.0;
        }
        double before = m.C.Hp;
        m.C.Hp = System.Math.Min((double)m.C.MaxHp, m.C.Hp + m.C.MaxHp * fraction);
        return m.C.Hp - before;
    }

    /// <summary>Vigor a la compañera de [player] (§17.6).</summary>
    public bool Invigorate(string player)
    {
        var m = CreatureOf(player);
        if ((m is null) || m.Tired)
        {
            return false;
        }
        m.Vigor = Spells.VigorTime;
        m.BoostNext = true;
        return true;
    }

    /// <summary>
    /// El PC del jugador decidió cómo le fue contra el golpe de [wildId]
    /// (§4.4): con parry la salvaje queda tambaleada y abierta.
    /// </summary>
    public void GuardOutcome(string player, string wildId, GuardResult r, double poise = WildPosture.ParryPoise)
    {
        var f = Fighters[wildId];
        if ((f is null) || f.Tired)
        {
            return;
        }
        if (r == GuardResult.Parried)
        {
            _stagger(f, ParryStagger, byPlayer: true);
            _poise(f, poise, byPlayer: true);
            Events.Add(new FightEvent(FightEventKind.Parry, actor: player, target: wildId, at: f.Pos.Clone()));
            var mine = CreatureOf(player);
            if (mine is not null)
            {
                _gainCharge(mine, ChargeParry);
            }
        }
    }

    /// <summary>
    /// El golpe de [wildId] alcanzó a la montura de [player] (que no
    /// esquivó): el daño va al aguante de la montura (§9).
    /// </summary>
    public void MountHit(string player, string wildId, double weight)
    {
        var w = Fighters[wildId];
        var m = CreatureOf(player);
        if ((w is null) || (m is null) || m.Tired)
        {
            return;
        }
        Technique t = w.Technique ? (Technique)(Techniques.AtPlayer(((CreatureElement)(object)w.C.Elements.First))) : (Technique)(null);
        _creatureStrike(w, m, t, power: weight);
    }

    public void _gainCharge(Fighter f, double amount)
    {
        if (f.Tired)
        {
            return;
        }
        f.Charge = System.Math.Min(1.0, f.Charge + amount * f.ChargeRate);
    }

    /// <summary>Hasta dónde cubre la Barrera (u).</summary>
    public const double WardRadius = 2.5;

    /// <summary>
    /// Quién cubre con su Barrera a lo que está en [at] de un golpe que viene
    /// de [from]; null: nadie. Cubre a su lado y detrás, no lo que le llega
    /// al mago por la espalda.
    /// </summary>
    public string WardOver(Vector3 at, Vector3 from, string except = null)
    {
        foreach (var p in Players.Values)
        {
            if (p.Id == except || p.Ward.Length2 < 0.5 || p.Pos.DistanceTo(at) > WardRadius) continue;
            var to = from - p.Pos;
            if (to.Length2 < 1e-9 || to.Normalized().Dot(p.Ward) > -0.2) return p.Id;
        }
        return null;
    }

    /// <summary>
    /// Golpe entre criaturas (§8.4) con elementos (§7.4). [t] null: zarpazo
    /// físico de poder [power].
    /// </summary>
    public void _creatureStrike(Fighter from, Fighter to, Technique t, double power = 1.0, double extra = 1.0)
    {
        if (to.Tired)
        {
            return;
        }
        // La Barrera de un jugador cubre a los suyos (`forja_y_hechizos.md` §2.7).
        if (from.Wild && (!to.Wild) && WardOver(to.Pos, from.Pos) is { } mage)
        {
            Events.Add(new FightEvent(FightEventKind.Warded, actor: mage, target: to.Id, at: to.Pos.Clone()));
            return;
        }
        var element = (t is { } t47_ ? t47_.Element : default(CreatureElement));
        double mult = extra;
        Reaction reaction = default;
        if (element is not null)
        {
            mult *= Elements.Affinity(element, to.C.Elements);
            reaction = Elements.Reaction(element, to.C.Statuses);
            if (WaterZone)
            {
                if (element == CreatureElement.Water)
                {
                    mult *= 1.25;
                }
                if (element == CreatureElement.Fire)
                {
                    mult *= 0.75;
                }
            }
        }
        if (to.Broken > 0L || to.Stagger > 0L)
        {
            mult *= 1.5;
        }
        if (from.Vigor > 0L)
        {
            mult *= Spells.VigorDamage;
        }
        mult *= _mealOf(from).DamageScale(ridden: from.Ridden);
        if ((reaction == Reaction.Storm) || (reaction == Reaction.Bake))
        {
            mult *= 1.5;
        }
        double p = ((t is { } t48_ ? ((double?)t48_.Power) : default(double?)) ?? 1.0) * power;
        double dmg = (double)System.Math.Max(1L, D.Round((from.C.Atk * p * mult * (1L - to.C.DefensePercent))));
        _hitElement = element;
        _hitAffinity = (element is null) ? 1.0 : Elements.Affinity(element, to.C.Elements);
        _damage(to, dmg, source: from.Id);
        _hitElement = null;
        if (reaction is not null)
        {
            _react(from, to, reaction, dmg);
        }
        // Después de la reacción: su nombre va con el número de este.
        if (element == CreatureElement.Wind)
        {
            Conduct(to, dmg, from.Id);
        }
        if ((element is not null) && (reaction is null))
        {
            var s = Elements.StatusOf(element);
            if (s is not null)
            {
                _addStatus(to, s);
            }
        }
        if (to.Wild)
        {
            _poise(to, ((t is { } t49_ ? ((double?)t49_.BreakPoints) : default(double?)) ?? 6.0) * power);
        }
        if (!from.Wild)
        {
            _gainCharge(from, ChargeOwnHit);
        }
    }

    public void _react(Fighter from, Fighter to, Reaction r, double dmg, string source = null)
    {
        var src = source ?? from.Id;
        Events.Add(new FightEvent(FightEventKind.Reaction, target: to.Id, at: to.Pos.Clone(), text: r.Label));
        if ((from is not null) && (!from.Wild))
        {
            _gainCharge(from, ChargeReaction);
        }
        var st = to.C.Statuses;
        switch (r)
        {
            case var c50_ when c50_ == Reaction.Storm:
                st.RemoveOrNull(Status.Wet);
                to.Timed.RemoveOrNull(Status.Wet);
                _stagger(to, 1.5);
                break;
            case var c51_ when c51_ == Reaction.Mudlock:
                st.RemoveOrNull(Status.Wet);
                to.Timed.RemoveOrNull(Status.Wet);
                _stagger(to, 2.0);
                break;
            case var c52_ when c52_ == Reaction.Bake:
                st.RemoveOrNull(Status.Mud);
                break;
            case var c53_ when (c53_ == Reaction.Blast || c53_ == Reaction.Combustion):
                Status s = (r == Reaction.Blast) ? Status.Spores : Status.Burn;
                long n = st.RemoveOrNull(s) ?? 0;
                double conv = System.Math.Min(to.C.MaxHp * 0.7, to.C.MaxHp * 0.025 * n);
                _damage(to, D.RoundToDouble(conv), source: src);
                foreach (var o in Fighters.Values)
                {
                    if ((o == to) || (o.Wild != to.Wild) || o.Tired)
                    {
                        continue;
                    }
                    _damage(o, D.RoundToDouble((conv * 0.3)), source: src);
                }
                break;
            case var c54_ when c54_ == Reaction.ShortCircuit:
                Fighter near = default;
                double bd = DartDouble.Infinity;
                foreach (var o in Fighters.Values)
                {
                    if ((o == to) || (o.Wild != to.Wild) || o.Tired)
                    {
                        continue;
                    }
                    double d = o.Pos.DistanceTo(to.Pos);
                    if (d < bd)
                    {
                        bd = d;
                        near = o;
                    }
                }
                if (near is not null)
                {
                    _damage(near, D.RoundToDouble((dmg * 0.5)), source: src);
                }
                break;
            default: throw new DartStateError("switch");
        }
    }

    // ── Blancos ──────────────────────────────────────────────────────────
    public Vector3 _posOfTarget(string key)
    {
        if (DartString.StartsWith(key, "j:"))
        {
            var p = Players[DartString.Substring(key, 2L)];
            if (p is null)
            {
                return null;
            }
            // Montado, el blanco es la montura.
            if (p.Mounted)
            {
                var m = CreatureOf(p.Id);
                if (m is not null)
                {
                    return m.Pos;
                }
            }
            return p.Pos;
        }
        var f = Fighters[key];
        if ((f is null) || f.Tired)
        {
            return null;
        }
        return f.Pos;
    }

    public bool _validTarget(string key)
    {
        return (key is not null) && (_posOfTarget(key) is not null);
    }

    /// <summary>
    /// Elige el blanco de una salvaje (§8.1): la mayor atención; cambia
    /// solo si otra la supera en 30 %. Sin atención, el más cercano.
    /// </summary>
    public void _retarget(Fighter w)
    {
        string best = default;
        double bestA = -1.0;
        foreach (var e in w.Attention.Entries)
        {
            if (!_validTarget(((string)(object)e.Key)))
            {
                continue;
            }
            if (D.R(e.Value) > bestA)
            {
                bestA = D.R(e.Value);
                best = ((string)(object)e.Key);
            }
        }
        var cur = w.Target;
        if ((best is not null) && (cur is not null) && (cur != best) && _validTarget(cur))
        {
            double curA = w.Attention.Get(cur) ?? 0.0;
            if (bestA < curA * SwitchMargin)
            {
                best = cur;
            }
        }
        if (best is null)
        {
            double bd = DartDouble.Infinity;
            foreach (var p in Players.Values)
            {
                double d = (_posOfTarget(p.Key) ?? p.Pos).DistanceTo(w.Pos);
                if (d < bd)
                {
                    bd = d;
                    best = p.Key;
                }
            }
            foreach (var f in Party)
            {
                if (f.Tired || f.Ridden)
                {
                    continue;
                }
                double d = f.Pos.DistanceTo(w.Pos);
                if (d < bd)
                {
                    bd = d;
                    best = f.Id;
                }
            }
        }
        w.Target = best;
    }

    public long _windingOn(string target)
    {
        return Wild.Where((Fighter w) => (w.Target == target) && ((w.State == BrainState.Windup) || (w.State == BrainState.Strike))).Length;
    }

    // ── Cerebro de las salvajes (§8.2) ──────────────────────────────────
    public double _windupTime(Fighter w)
    {
        double k = D.Clamp((double)((w.Rel - 0.75) / 0.55), 0.0, 1.0);
        double chained = (w.ChainDone > 0) ? ChainWindup : 1.0;
        if (w.Rhythm)
        {
            return RhythmWindup;
        }
        if (w.Technique)
        {
            return 1.0;
        }
        // La preparación de su ataque (§18.2), más corta si es rápida.
        return System.Math.Max(MinWindup, w.Move.Windup * (1.1 - 0.25 * k) * chained);
    }

    /// <summary>Lo que dura la preparación de [w] (para la pose, §18.2).</summary>
    public double WindupOf(Fighter w)
    {
        return _windupTime(w);
    }

    public void _wildBrain(Fighter w, double dt)
    {
        if (w.Rhythm)
        {
            _rhythmBrain(w, dt);
            return;
        }
        w.Timer += dt;
        if (w.State == BrainState.Staggered)
        {
            _restGoal(w);
            w.Crouch = true;
            if (w.Stagger <= 0L && w.Flinch <= 0L)
            {
                var o55_ = w;
                // Se repone y vuelve a lo suyo, sin rondar (`combate_v3.md` §7.3).
                o55_.State = BrainState.Approach;
                o55_.Timer = 0.0;
                o55_.ChainDone = 0;
                o55_.Crouch = false;
            }
            return;
        }
        if ((w.Target is null) || (!_validTarget(w.Target)) || w.Timer > 0.5 && (w.State == BrainState.Approach))
        {
            if (w.State == BrainState.Approach)
            {
                w.Timer = 0.0;
            }
            _retarget(w);
        }
        var key = w.Target;
        Vector3 tp = (key is null) ? (Vector3)(null) : (Vector3)(_posOfTarget(key));
        if (tp is null)
        {
            _restGoal(w);
            return;
        }
        w.Look.SetFrom(tp);
        double dist = tp.DistanceTo(w.Pos);
        switch (w.State)
        {
            case var c56_ when c56_ == BrainState.Approach:
                w.ChainDone = 0;
                w.Pounce = false;
                w.Technique = w.TechniqueNext;
                ChooseMove(w, key, tp, dist);
                double range = w.Technique ? TechniqueRange : w.MoveRange;
                if (dist <= System.Math.Max(StartRange(w, key, tp, range), w.HeldAt))
                {
                    if (_windingOn(key) >= MaxWindingOnTarget)
                    {
                        var o57_ = w;
                        o57_.State = BrainState.Circle;
                        o57_.Timer = 0.0;
                    }
                    else
                    {
                        w.ChainLeft = ChainOf(w);
                        _beginWindup(w, key, tp);
                    }
                }
                else
                {
                    // Hasta su alcance, de frente; nunca más cerca que [minGap].
                    var dir = (w.Pos - tp);
                    double len = dir.Length;
                    double keep2 = System.Math.Max(range * 0.8, w.MinGap);
                    w.Goal.SetFrom((len > 1e-6) ? tp + ((dir / len) * keep2) : tp);
                    var o58_ = w;
                    o58_.Speed = w.RunSpeed;
                    o58_.Crouch = false;
                }
                break;
            case var c59_ when c59_ == BrainState.Windup:
                double dur = _windupTime(w);
                // Sigue al blanco parte de la preparación (60 %; la embestida y
                // el salto, 70 %); la técnica marca donde estaba al empezar.
                double follow = (w.Move.Dash > 0L) ? 0.7 : 0.6;
                if ((!w.Technique) && w.Timer < dur * follow)
                {
                    w.Aim.SetFrom(AimAt(w, key, tp));
                }
                // De cara (§18.2); si el blanco se le metió encima, se aparta. Los
                // golpes cortos se preparan corriendo; los largos y la técnica,
                // plantada (`combate_v3.md` §7.3).
                bool runs = (!w.Technique) && (w.Move.Dash <= 0L || w.Pounce) && dist > w.StrikeGap;
                if (runs)
                {
                    var dir = (w.Pos - tp);
                    w.Goal.SetFrom(tp + (dir.Normalized() * w.StrikeGap));
                }
                else
                {
                    _holdGap(w, tp);
                }
                var o60_ = w;
                o60_.Speed = runs ? w.RunSpeed * RunningWindup : 0.5;
                o60_.Crouch = !runs;
                if (w.Timer >= dur)
                {
                    if (!w.Technique)
                    {
                        // Se lanza y el golpe se resuelve al llegar (§18.8).
                        var o61_ = w;
                        o61_.State = BrainState.Strike;
                        o61_.Timer = 0.0;
                        o61_.Lunging = true;
                        o61_.LastPounce = w.Pounce;
                        // Si te fuiste, muerde al aire donde llega: no vuela hasta ti.
                        var to = w.Aim - w.Pos;
                        double most = w.MoveRange * 1.5 + w.Radius;
                        if (to.Length > most)
                        {
                            w.Aim.SetFrom(w.Pos + (to.Normalized() * most));
                        }
                    }
                    else
                    {
                        w.LastPounce = false;
                        _impact(w, key);
                    }
                }
                break;
            case var c62_ when c62_ == BrainState.Strike:
                if (!w.Technique)
                {
                    // Va hacia la marca y frena a su alcance (§18.2, §18.6).
                    var dir = w.Aim - w.Pos;
                    double len = dir.Length;
                    double gap = (!w.Lunging) ? w.StrikeGap : (DartString.StartsWith(key, "j:") ? w.PlayerTouchGap : w.TouchGap);
                    w.Goal.SetFrom((len > gap) ? w.Aim - ((dir / len) * gap) : w.Pos);
                    w.Speed = w.Lunging ? System.Math.Max(8.0, ((len - gap) / w.LungeTime) * 1.3) : 8.0;
                }
                w.Crouch = false;
                if (w.Lunging)
                {
                    if (w.Timer >= w.LungeTime)
                    {
                        w.Lunging = false;
                        _impact(w, key);
                    }
                }
                else if (w.Timer >= StrikeTime)
                {
                    AfterStrike(w, key, tp, dist);
                }
                break;
            case var c64_ when c64_ == BrainState.Recover:
                // La ventana para castigar (§18.2).
                _restGoal(w);
                if (w.Timer >= RecoverOf(w))
                {
                    var o65_ = w;
                    o65_.State = BrainState.Circle;
                    o65_.Timer = 0.0;
                }
                break;
            case var c66_ when c66_ == BrainState.Circle:
                // Un paso de lado corto y lento, de cara y a la distancia de su
                // próximo ataque (§18.2): no te rodea (si te rodea, el bloqueo
                // no sirve).
                var away = w.Pos - tp;
                var up = w.Pos.Normalized();
                var side = up.Cross(away);
                side.Normalize();
                double want = WaitOf(w, key);
                double sign = D.IsEven((w.Attacks + w.C.Seed)) ? 1.0 : -1.0;
                double keep = System.Math.Max(w.MoveRange * 0.85, w.MinGap);
                var flat = away - (up * away.Dot(up));
                Vector3 @out = (flat.Length2 > 1e-9) ? flat.Normalized() : side;
                w.Goal.SetFrom(tp + (@out * keep) + (side * (CircleSide * sign)));
                var o67_ = w;
                o67_.Speed = w.RunSpeed * 0.3;
                o67_.Crouch = false;
                if (w.Timer >= want)
                {
                    var o68_ = w;
                    o68_.State = BrainState.Approach;
                    o68_.Timer = 0.0;
                }
                break;
            case var c69_ when c69_ == BrainState.Tired:
            case var c70_ when c70_ == BrainState.Staggered:
            case var c71_ when c71_ == BrainState.Ability:
            case var c72_ when c72_ == BrainState.Evade:
                w.State = BrainState.Approach;
                break;
            default: throw new DartStateError("switch");
        }
    }

    public void _beginWindup(Fighter w, string key, Vector3 tp)
    {
        var o73_ = w;
        o73_.State = BrainState.Windup;
        o73_.Timer = 0.0;
        w.Aim.SetFrom(tp);
        Events.Add(new FightEvent(FightEventKind.Windup, actor: w.Id, target: key, at: w.Aim.Clone(), value: _windupTime(w), text: w.Technique ? Techniques.AtPlayer(((CreatureElement)(object)w.C.Elements.First)).Id : ""));
        // Una compañera blanco a veces se aparta (§7.2).
        var t = Fighters[key];
        if ((t is not null) && (!t.Wild) && (!t.Ridden) && t.DodgeCd <= 0L)
        {
            double low = 1L - (t.C.Hp / t.C.MaxHp);
            if (_rand() < EvadeChance + 0.3 * low)
            {
                t.State = BrainState.Evade;
                t.Timer = 0.0;
                t.DodgeCd = 3.0;
                var up = t.Pos.Normalized();
                var away = t.Pos - w.Pos;
                var side = up.Cross(away);
                side.Normalize();
                t.Goal.SetFrom(t.Pos + (side * 2.2) + (away.Normalized() * 0.8));
                t.Speed = t.RunSpeed;
            }
        }
    }

    /// <summary>
    /// La salvaje de ritmo (F8, §18.10): no persigue ni se cansa de
    /// ritmo. Cada [rhythmPeriod] s exactos desde que aparece suelta una
    /// mordida de frente: [rhythmWindup] s de preparación, el tirón corto
    /// de [biteTime] s y el impacto justo en el múltiplo; después vuelve a
    /// su sitio. Ni el parry ni el aturdido le cambian el compás.
    /// </summary>
    public void _rhythmBrain(Fighter w, double dt)
    {
        if ((w.RhythmT == 0) && (w.Home.Length2 == 0))
        {
            w.Home.SetFrom(w.Pos);
        }
        double before = w.RhythmT;
        w.RhythmT += dt;
        if ((w.Target is null) || (!_validTarget(w.Target)))
        {
            _retarget(w);
        }
        var key = w.Target;
        Vector3 tp = (key is null) ? (Vector3)(null) : (Vector3)(_posOfTarget(key));
        var o74_ = w;
        o74_.Technique = false;
        o74_.Crouch = false;
        o74_.Stagger = 0.0;
        if (tp is null)
        {
            var o75_ = w;
            o75_.State = BrainState.Recover;
            o75_.Lunging = false;
            o75_.Speed = 2.0;
            w.Goal.SetFrom(w.Home);
            return;
        }
        w.Look.SetFrom(tp);
        // Si te alejaste (o te le metiste encima), su sitio pasa a
        // [rhythmGap] de ti, del lado en que está, y camina hasta ahí
        // (§18.15): siempre queda a su distancia de golpe.
        double gap = _flatDist(w.Home, tp);
        if (System.Math.Abs((gap - RhythmGap)) > RhythmSlack)
        {
            var up = tp.Normalized();
            var side = w.Pos - tp;
            side = side - (up * side.Dot(up));
            if (side.Length2 < 1e-6)
            {
                side = w.Home - tp;
                side = side - (up * side.Dot(up));
            }
            if (side.Length2 > 1e-6)
            {
                side.Normalize();
                double h = w.Home.Length - tp.Length;
                var o76_ = w.Home;
                o76_.SetFrom(tp + (side * RhythmGap));
                o76_.Normalize();
                o76_.Scale(tp.Length + h);
            }
        }
        bool crossed = D.Floor((w.RhythmT / RhythmPeriod)) > D.Floor((before / RhythmPeriod));
        if (crossed)
        {
            // El impacto: siempre la mordida (el patrón vuelve al principio).
            var o77_ = w;
            o77_.Attacks = 0L;
            o77_.Lunging = false;
            _impact(w, key);
            w.Goal.SetFrom(w.Pos);
            return;
        }
        double toHit = RhythmPeriod - (D.Mod(w.RhythmT, RhythmPeriod));
        // Clavada en su sitio: gira hacia ti, no se desplaza (§18.10); si la
        // sacaron de ahí, vuelve.
        w.Goal.SetFrom(w.Home);
        bool away = w.Pos.DistanceTo(w.Home) > 0.05;
        if (toHit <= BiteTime)
        {
            // La mordida de frente, en el lugar (su alcance es [rhythmReach]).
            var o78_ = w;
            o78_.State = BrainState.Strike;
            o78_.Lunging = true;
            o78_.Timer = BiteTime - toHit;
            o78_.Speed = away ? RhythmReturn : 0.0;
        }
        else if (toHit <= BiteTime + RhythmWindup)
        {
            // La preparación: quieta en su sitio, sigue al blanco el 60 %.
            double t = BiteTime + RhythmWindup - toHit;
            if (t < RhythmWindup * 0.6)
            {
                w.Aim.SetFrom(tp);
            }
            var o79_ = w;
            o79_.State = BrainState.Windup;
            o79_.Lunging = false;
            o79_.Timer = t;
            o79_.Crouch = true;
            o79_.Speed = away ? RhythmReturn : 0.0;
        }
        else
        {
            var o80_ = w;
            o80_.State = BrainState.Recover;
            o80_.Lunging = false;
            o80_.Timer = RhythmPeriod - toHit;
            o80_.Speed = away ? RhythmReturn : 0.0;
        }
    }

    public static double _flatDist(Vector3 a, Vector3 b)
    {
        var up = b.Normalized();
        var d = a - b;
        return (d - (up * d.Dot(up))).Length;
    }

    /// <summary>Si el blanco quedó más cerca que [Fighter.minGap], retrocede.</summary>
    public void _holdGap(Fighter w, Vector3 tp)
    {
        var away = w.Pos - tp;
        double d = away.Length;
        if (d < w.MinGap && d > 1e-6)
        {
            w.Goal.SetFrom(tp + ((away / d) * w.MinGap));
        }
        else
        {
            w.Goal.SetFrom(w.Pos);
        }
    }

    public void _impact(Fighter w, string key)
    {
        var o81_ = w;
        o81_.State = BrainState.Strike;
        o81_.Timer = 0.0;
        o81_.Attacks = w.Attacks + 1;
        // El corte de paso no gasta su turno en el patrón.
        if (w.LastPounce)
        {
            o81_.Attacks = w.Attacks - 1;
        }
        double weight = w.Technique ? 1.5 : w.LastMove.Weight * Often * ((w.ChainDone > 0) ? ChainWeight : 1.0);
        Events.Add(new FightEvent(FightEventKind.Impact, actor: w.Id, target: key, at: w.Aim.Clone(), value: weight, text: w.Technique ? Techniques.AtPlayer(((CreatureElement)(object)w.C.Elements.First)).Id : ""));
        // A una compañera lo resuelve la pelea; al jugador, su PC.
        var t = Fighters[key];
        if ((t is null) || t.Wild || t.Tired)
        {
            return;
        }
        bool hit = w.Technique ? t.Pos.DistanceTo(w.Aim) <= MarkRadius + t.Radius * 0.5 : t.Pos.DistanceTo(w.Pos) <= w.ContactReach + t.Radius;
        if (hit)
        {
            _creatureStrike(w, t, w.Technique ? (Technique)(Techniques.AtPlayer(((CreatureElement)(object)w.C.Elements.First))) : (Technique)(null), power: w.Technique ? 1.0 : Often * ((w.ChainDone > 0) ? ChainWeight : 1.0));
        }
    }

    // ── Cerebro de la compañera (§7.2) ───────────────────────────────────
    public string _partyTarget(Fighter f)
    {
        // La que le mandaste, antes que ninguna (§7.3).
        if (f.Ordered is not null)
        {
            return f.Ordered;
        }
        var p = Players[f.Owner];
        if ((p is not null) && (p.LastHit is not null) && p.SinceHit < 3L)
        {
            var w = Fighters[p.LastHit];
            if ((w is not null) && (!w.Tired))
            {
                return w.Id;
            }
        }
        if (p is not null)
        {
            foreach (var w in Wild)
            {
                if ((!w.Tired) && (w.Target == p.Key))
                {
                    return w.Id;
                }
            }
        }
        Fighter best = default;
        double bd = DartDouble.Infinity;
        foreach (var w in Wild)
        {
            if (w.Tired)
            {
                continue;
            }
            double d = w.Pos.DistanceTo(f.Pos);
            if (d < bd)
            {
                bd = d;
                best = w;
            }
        }
        return (best is { } t82_ ? t82_.Id : default(string));
    }

    public void _partyBrain(Fighter f, double dt)
    {
        f.Timer += dt;
        if (f.State == BrainState.Staggered)
        {
            _restGoal(f);
            if (f.Stagger <= 0L)
            {
                var o83_ = f;
                o83_.State = BrainState.Approach;
                o83_.Timer = 0.0;
            }
            return;
        }
        if (_orders(f, dt))
        {
            return;
        }
        if (f.State == BrainState.Evade)
        {
            if (f.Timer >= 0.9)
            {
                var o84_ = f;
                o84_.State = BrainState.Approach;
                o84_.Timer = 0.0;
            }
            return;
        }
        if (f.State == BrainState.Ability)
        {
            var t2 = Fighters[f.Target];
            if ((t2 is null) || t2.Tired)
            {
                f.State = BrainState.Approach;
                return;
            }
            f.Goal.SetFrom(t2.Pos);
            f.Look.SetFrom(t2.Pos);
            f.Speed = f.RunSpeed * 1.4;
            if (f.Timer >= AbilityDelay)
            {
                _landAbility(f, t2);
            }
            return;
        }
        if ((f.State != BrainState.Windup) && (f.State != BrainState.Recover))
        {
            f.Target = _partyTarget(f);
        }
        Fighter t = (f.Target is null) ? (Fighter)(null) : (Fighter)(Fighters[f.Target]);
        if ((t is null) || t.Tired)
        {
            _restGoal(f);
            f.State = BrainState.Approach;
            return;
        }
        f.Look.SetFrom(t.Pos);
        double dist = t.Pos.DistanceTo(f.Pos);
        if ((f.State != BrainState.Windup) && _ownAbility(f, t, dist))
        {
            return;
        }
        var loadout = f.C.Loadout;
        var second = MountMoves.TechniqueFor(global::Worldloom.Features.Combat.Domain.MountMove.Second, loadout);
        bool useSecond = (second is not null) && f.SecondCd <= 0L;
        bool ranged = useSecond && (second.Kind == TechniqueKind.Strike);
        double range = ranged ? 8.0 : f.Reach + t.Radius * 0.5;
        switch (f.State)
        {
            case var c85_ when c85_ == BrainState.Windup:
                f.Goal.SetFrom(f.Pos);
                f.Speed = 0.5;
                if (f.Timer >= (0.35 / f.Rel))
                {
                    Technique tech = f.Technique ? second : (MountMoves.TechniqueFor(global::Worldloom.Features.Combat.Domain.MountMove.Basic, loadout));
                    bool inRange = (f.Technique && (second.Kind == TechniqueKind.Strike)) ? dist <= 9L : dist <= f.Reach + t.Radius + 0.3;
                    if (inRange)
                    {
                        if ((tech is not null) && MountMoves.IsArea(tech))
                        {
                            foreach (var w in Wild)
                            {
                                if (w.Tired || w.Pos.DistanceTo(f.Pos) > MountMoves.AreaRadius + w.Radius)
                                {
                                    continue;
                                }
                                _creatureStrike(f, w, tech);
                            }
                        }
                        else
                        {
                            _creatureStrike(f, t, tech);
                        }
                    }
                    if (f.Technique)
                    {
                        f.SecondCd = 5L / f.Rel;
                    }
                    else
                    {
                        f.BasicCd = 1.6 / f.Rel;
                    }
                    var o86_ = f;
                    o86_.State = BrainState.Recover;
                    o86_.Timer = 0.0;
                }
                break;
            case var c87_ when c87_ == BrainState.Recover:
                _restGoal(f);
                if (f.Timer >= 0.4)
                {
                    var o88_ = f;
                    o88_.State = BrainState.Approach;
                    o88_.Timer = 0.0;
                }
                break;
            default:
                if (dist <= range && (useSecond || f.BasicCd <= 0L))
                {
                    var o89_ = f;
                    o89_.State = BrainState.Windup;
                    o89_.Timer = 0.0;
                    o89_.Technique = useSecond;
                    Events.Add(new FightEvent(FightEventKind.Windup, actor: f.Id, target: t.Id));
                }
                else if (dist > range * 0.9)
                {
                    var dir = f.Pos - t.Pos;
                    double len = dir.Length;
                    f.Goal.SetFrom((len > 1e-6) ? t.Pos + ((dir / len) * (range * 0.8)) : t.Pos);
                    f.Speed = f.RunSpeed;
                }
                else
                {
                    _restGoal(f);
                }
                break;
        }
    }

    /// <summary>
    /// Q: [player] suelta la habilidad de su criatura contra [wildId] (o la
    /// más cercana). Devuelve false si no hay carga llena o no hay blanco.
    /// </summary>
    public bool ReleaseAbility(string player, string wildId)
    {
        var f = CreatureOf(player);
        if ((f is null) || f.Tired || f.Charge < 1L || f.Ridden)
        {
            return false;
        }
        Fighter t = (wildId is null) ? (Fighter)(null) : (Fighter)(Fighters[wildId]);
        if ((t is null) || t.Tired || (!t.Wild))
        {
            t = null;
            double bd = DartDouble.Infinity;
            foreach (var w in Wild)
            {
                if (w.Tired)
                {
                    continue;
                }
                double d = w.Pos.DistanceTo(f.Pos);
                if (d < bd)
                {
                    bd = d;
                    t = w;
                }
            }
        }
        if (t is null)
        {
            return false;
        }
        f.State = BrainState.Ability;
        f.Timer = 0.0;
        f.Target = t.Id;
        f.Charge = 0.0;
        return true;
    }

    public void _landAbility(Fighter f, Fighter t)
    {
        var tech = MountMoves.Strongest(f.C.Loadout);
        bool combo = t.Stagger > 0L && t.OpenByPlayer;
        double boost = f.BoostNext ? Spells.VigorAbility : 1.0;
        f.BoostNext = false;
        _creatureStrike(f, t, tech, extra: (combo ? (double)(ComboMult) : (double)(1L)) * boost);
        if (combo)
        {
            t.Broken = ComboStagger;
            _stagger(t, ComboStagger);
        }
        else
        {
            _stagger(t, AbilityStagger);
        }
        t.Exposed = ExposedTime;
        var o90_ = f;
        o90_.State = BrainState.Recover;
        o90_.Timer = 0.0;
        Events.Add(new FightEvent(FightEventKind.Ability, actor: f.Id, target: t.Id, at: t.Pos.Clone(), value: combo ? 1.0 : 0.0, text: (tech is { } t91_ ? t91_.Id : default(string)) ?? ""));
    }

    /// <summary>
    /// La montura de [player] hace [move] contra [targets] (los que el
    /// controlador vio dentro de su alcance). Devuelve false si está en
    /// recarga o sin carga.
    /// </summary>
    public bool MountMove(string player, global::Worldloom.Features.Combat.Domain.MountMove move, DartList<string> targets)
    {
        var m = CreatureOf(player);
        if ((m is null) || m.Tired || (!m.Ridden))
        {
            return false;
        }
        var tech = MountMoves.TechniqueFor(move, m.C.Loadout);
        if (tech is null)
        {
            return false;
        }
        switch (move)
        {
            case var c92_ when c92_ == global::Worldloom.Features.Combat.Domain.MountMove.Basic:
                if (m.BasicCd > 0L)
                {
                    return false;
                }
                m.BasicCd = MountMoves.BasicCooldown / m.Rel;
                break;
            case var c93_ when c93_ == global::Worldloom.Features.Combat.Domain.MountMove.Second:
                if (m.SecondCd > 0L)
                {
                    return false;
                }
                m.SecondCd = MountMoves.SecondCooldown;
                break;
            case var c94_ when c94_ == global::Worldloom.Features.Combat.Domain.MountMove.Charged:
                if (m.Charge < 1L)
                {
                    return false;
                }
                m.Charge = 0.0;
                break;
            default: throw new DartStateError("switch");
        }
        foreach (var id in targets)
        {
            var t = Fighters[id];
            if ((t is null) || (!t.Wild) || t.Tired)
            {
                continue;
            }
            bool combo = (move == global::Worldloom.Features.Combat.Domain.MountMove.Charged) && t.Stagger > 0L && t.OpenByPlayer;
            double boost = ((move == global::Worldloom.Features.Combat.Domain.MountMove.Charged) && m.BoostNext) ? Spells.VigorAbility : 1.0;
            _creatureStrike(m, t, tech, extra: (combo ? (double)(ComboMult) : (double)(1L)) * boost);
            if (move == global::Worldloom.Features.Combat.Domain.MountMove.Charged)
            {
                _stagger(t, combo ? ComboStagger : MountMoves.ChargedStagger);
                t.Exposed = ExposedTime;
            }
            var p = Players[player];
            if (p is not null)
            {
                p.LastHit = id;
                p.SinceHit = 0.0;
            }
            if (FirstStrikePending)
            {
                FirstStrikePending = false;
                if (!Ambush)
                {
                    _stagger(t, FirstStrikeStagger, byPlayer: true);
                }
            }
        }
        if (move == global::Worldloom.Features.Combat.Domain.MountMove.Charged)
        {
            m.BoostNext = false;
            Events.Add(new FightEvent(FightEventKind.Ability, actor: m.Id, target: targets.IsEmpty ? "" : ((string)(object)targets.First), text: tech.Id));
        }
        return true;
    }

    // ── La sala (§11) ────────────────────────────────────────────────────
    public DartMap<string, object> ToJson()
    {
        return new DartMap<string, object>
        {
            { "z", ZoneId },
            { "em", Ambush },
            { "ag", WaterZone },
            { "s", Seed },
            { "rng", _rng },
            { "t", Time },
            { "fs", FirstStrikePending },
            { "r", (Result is { } t95_ ? ((long?)t95_.Index) : default(long?)) },
            { "f", D.Build(new DartList<DartMap<string, object>>(), l96_ =>
            {
                foreach (var f in Fighters.Values)
                {
                    l96_.Add(f.ToJson());
                }
            }) },
            { "j", D.Build(new DartList<DartMap<string, object>>(), l97_ =>
            {
                foreach (var p in Players.Values)
                {
                    l97_.Add(p.ToJson());
                }
            }) },
        };
    }
}
