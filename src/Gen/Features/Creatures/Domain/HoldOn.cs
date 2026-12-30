// Traducido de features/creatures/domain/hold_on.dart.
#nullable disable
namespace Worldloom.Features.Creatures.Domain;


/// <summary>Los tirones de una salvaje montada (`doma_ganada.md` §2).</summary>
public sealed partial class Buck : DartEnum
{
    /// <summary>Dobla de golpe a la izquierda: te inclinas a la izquierda (A).</summary>
    public static readonly Buck Left = new("left", 0, -1.0, 0.0);
    /// <summary>Dobla de golpe a la derecha (D).</summary>
    public static readonly Buck Right = new("right", 1, 1.0, 0.0);
    /// <summary>Frena y corcovea (la de agua se hunde, la que vuela pica): atrás (S).</summary>
    public static readonly Buck Stop = new("stop", 2, 0.0, -1.0);

    public static readonly DartList<Buck> Values = DartList<Buck>.Unmodifiable(new Buck[] { Left, Right, Stop });
    /// <summary>Hacia dónde hay que inclinarse (x derecha, y adelante).</summary>
    public readonly double X;
    /// <summary>Hacia dónde hay que inclinarse (x derecha, y adelante).</summary>
    public readonly double Y;

    public Buck(string enumName, long enumIndex, double x, double y) : base(enumName, enumIndex)
    {
        this.X = x;
        this.Y = y;
    }
}

/// <summary>
/// Cómo tira cada quien (`progreso_doma.md` §7): cuánto dura el tirón y
/// el descanso, y qué parte de los tirones son «frena» (null: los tres por
/// igual).
/// </summary>
public partial class BuckStyle
{
    public readonly double Pull;
    public readonly double Rest;
    public readonly double? Stops;

    public BuckStyle(double pull = 1.0, double rest = 1.0, double? stops = default)
    {
        this.Pull = pull;
        this.Rest = rest;
        this.Stops = stops;
    }
}

/// <summary>En qué va el tirón.</summary>
public sealed partial class BuckPhase : DartEnum
{
    public static readonly BuckPhase Rest = new("rest", 0);
    public static readonly BuckPhase Tell = new("tell", 1);
    public static readonly BuckPhase Pull = new("pull", 2);

    public static readonly DartList<BuckPhase> Values = DartList<BuckPhase>.Unmodifiable(new BuckPhase[] { Rest, Tell, Pull });

    private BuckPhase(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>Cómo terminó la prueba.</summary>
public sealed partial class HoldResult : DartEnum
{
    public static readonly HoldResult Going = new("going", 0);
    public static readonly HoldResult Tamed = new("tamed", 1);
    public static readonly HoldResult Thrown = new("thrown", 2);

    public static readonly DartList<HoldResult> Values = DartList<HoldResult>.Unmodifiable(new HoldResult[] { Going, Tamed, Thrown });

    private HoldResult(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>
/// Aguantar encima de una salvaje (`doma_ganada.md` §2): da tirones, los
/// avisa y te inclinas con ella. Dart puro, a paso fijo, y la misma
/// semilla da los mismos tirones.
/// </summary>
public partial class HoldOn
{
    public const double FirstRest = 1.5;
    /// <summary>Cuánto avisa antes de tirar (s): lo de la fácil y lo de la difícil.</summary>
    public const double TellTime = 1.25;
    /// <summary>Cuánto avisa antes de tirar (s): lo de la fácil y lo de la difícil.</summary>
    public const double TellHard = 0.85;
    /// <summary>Cuánto avisa antes de tirar (s): lo de la fácil y lo de la difícil.</summary>
    public const double PullTime = 0.9;
    /// <summary>
    /// Los primeros [gentle] tirones enseñan: avisan [gentleTell] s y
    /// resbalan a [gentleSlip].
    /// </summary>
    public const long Gentle = 2;
    /// <summary>
    /// Los primeros [gentle] tirones enseñan: avisan [gentleTell] s y
    /// resbalan a [gentleSlip].
    /// </summary>
    public const double GentleTell = 1.8;
    /// <summary>
    /// Los primeros [gentle] tirones enseñan: avisan [gentleTell] s y
    /// resbalan a [gentleSlip].
    /// </summary>
    public const double GentleSlip = 0.4;
    public const double Slip = 0.75;
    public const double SlipWrong = 1.1;
    public const double Regrip = 0.07;
    /// <summary>
    /// Un tirón entero sin resbalar la calma esto de más: quien lee bien
    /// termina antes.
    /// </summary>
    public const double CleanBonus = 0.03;
    /// <summary>Mal aguantada se alborota: lo que pierde de calma (por s).</summary>
    public const double Rile = 0.18;
    /// <summary>Coseno mínimo entre lo que te inclinas y lo que pide el tirón.</summary>
    public const double GoodLean = 0.8;
    public const double _step = 0.016666666666666666;
    /// <summary>Lo que se va solo por segundo con 1, 2 o 3 clases de menos.</summary>
    public static readonly DartList<double> Drains = DartList<double>.Unmodifiable(new double[] { 0.0, 0.12, 0.25, 0.5 });
    public readonly double Difficulty;
    public readonly BuckStyle Style;
    /// <summary>
    /// Clases que les faltan a tus riendas (`progreso_doma.md` §3): se te
    /// resbalan las manos y no se llega nunca.
    /// </summary>
    public readonly long Missing;
    public readonly DartRandom _rng;
    /// <summary>1 bien agarrado, 0 te tira.</summary>
    public double Grip = 1.0;
    /// <summary>0 recién montada, 1 es tuya.</summary>
    public double Calm = 0.0;
    public BuckPhase Phase = BuckPhase.Rest;
    /// <summary>El tirón de ahora o el que avisa (null en el descanso).</summary>
    public global::Worldloom.Features.Creatures.Domain.Buck Buck;
    public global::Worldloom.Features.Creatures.Domain.Buck _last;
    /// <summary>Tirones ya dados.</summary>
    public long Bucks = 0;
    public double _left = 0.0;
    public double _acc = 0.0;
    /// <summary>Lo que duraba el aviso de ahora.</summary>
    public double _tell = 1.0;
    public bool _clean = true;
    /// <summary>Tirones aguantados enteros.</summary>
    public long Cleans = 0;
    /// <summary>Inclinado como pide el tirón que avisa o que da.</summary>
    public bool Leaning = false;
    /// <summary>En un tirón y mal aguantado (la cámara y el cuerpo lo muestran).</summary>
    public bool Slipping = false;
    /// <summary>
    /// Los tres por tandas barajadas: en cada tanda salen todos, y nunca dos
    /// iguales seguidos. Siempre hay que mirarla.
    /// </summary>
    public readonly DartList<global::Worldloom.Features.Creatures.Domain.Buck> _bag = new DartList<global::Worldloom.Features.Creatures.Domain.Buck>();
    public long _stops = 0;

    public HoldOn(long seed, double difficulty = 0.0, BuckStyle style = null, long missing = 0)
    {
        style ??= new BuckStyle();
        this.Style = style;
        this.Missing = missing;
        this.Difficulty = D.Clamp((double)difficulty, 0.0, 1.0);
        this._rng = new DartRandom(seed ^ 0x40a1);
        _left = FirstRest;
    }

    /// <summary>Lo que falta para que tire: 1 recién avisa, 0 ya tira.</summary>
    public double Lead
    {
        get => (Phase == BuckPhase.Tell) ? D.Clamp((double)(_left / _tell), 0.0, 1.0) : 0.0;
    }

    public HoldResult Result
    {
        get => (Grip <= 0L) ? HoldResult.Thrown : (Calm >= 1L) ? HoldResult.Tamed : HoldResult.Going;
    }

    /// <summary>Segundos que hay que aguantar sin errores.</summary>
    public double Needed
    {
        get => 14L + 6L * Difficulty;
    }

    /// <summary>Qué tan difícil es una criatura (§2).</summary>
    public static double DifficultyOf(double size, bool picky = false, bool flies = false)
    {
        return D.Clamp((double)(((0.5 * (size - 0.8)) / 1.7) + (picky ? (double)(0.3) : (double)(0L)) + (flies ? (double)(0.2) : (double)(0L))), 0.0, 1.0);
    }

    /// <summary>
    /// Cuánto coincide la inclinación (x, y) con la del tirón [b]: 1 justa,
    /// −1 al revés, 0 sin inclinarse.
    /// </summary>
    public static double Match(global::Worldloom.Features.Creatures.Domain.Buck b, double x, double y)
    {
        double n = System.Math.Sqrt(x * x + y * y);
        return (n < 0.3) ? 0.0 : (x * b.X + y * b.Y) / n;
    }

    /// <summary>Avanza [dt] s con el viajero inclinado a (x, y).</summary>
    public void Step(double dt, double x, double y)
    {
        _acc += dt;
        while (_acc >= _step - 1e-9 && (Result == HoldResult.Going))
        {
            _acc -= _step;
            _tick(x, y);
        }
    }

    public void _tick(double x, double y)
    {
        _left -= _step;
        if (_left <= 0L)
        {
            _next();
        }
        Slipping = false;
        Leaning = (Buck is not null) && Match(Buck, x, y) >= GoodLean;
        if (Phase == BuckPhase.Pull)
        {
            double m = Match(Buck, x, y);
            if (m < GoodLean)
            {
                Slipping = true;
                _clean = false;
                Grip -= ((m < 0L) ? SlipWrong : Slip) * (1L + 0.3 * Difficulty) * ((Bucks < Gentle) ? (double)(GentleSlip) : (double)(1L)) * _step;
            }
        }
        else if (Missing == 0)
        {
            Grip += Regrip * _step;
        }
        if (Missing > 0)
        {
            Grip -= Drains[D.Clamp(Missing, 0L, 3L)] * _step;
        }
        Grip = D.Clamp((double)Grip, 0.0, 1.0);
        Calm = D.Clamp((double)(Calm + (Slipping ? -Rile : 1L / Needed) * _step), 0.0, 1.0);
    }

    public void _next()
    {
        switch (Phase)
        {
            case var c1_ when c1_ == BuckPhase.Rest:
                Phase = BuckPhase.Tell;
                Buck = _last = _draw();
                _clean = true;
                _tell = (Bucks < Gentle) ? GentleTell : TellTime + (TellHard - TellTime) * Difficulty;
                _left += _tell;
                break;
            case var c2_ when c2_ == BuckPhase.Tell:
                Phase = BuckPhase.Pull;
                _left += PullTime * Style.Pull;
                break;
            case var c3_ when c3_ == BuckPhase.Pull:
                Phase = BuckPhase.Rest;
                Buck = null;
                Bucks++;
                if (_clean)
                {
                    Cleans++;
                    if (Grip > 0L)
                    {
                        Calm = System.Math.Min(1.0, Calm + CleanBonus);
                    }
                }
                _left += (0.9 + 0.7 * _rng.NextDouble()) * (1L - 0.3 * Difficulty) * Style.Rest;
                break;
            default: throw new DartStateError("switch");
        }
    }

    public global::Worldloom.Features.Creatures.Domain.Buck _draw()
    {
        double? share = Style.Stops;
        if (share is not null)
        {
            // Nunca tres «frena» seguidos; los lados, uno y otro barajados.
            if (_stops < 2 && _rng.NextDouble() < share.Value)
            {
                _stops++;
                return global::Worldloom.Features.Creatures.Domain.Buck.Stop;
            }
            _stops = 0L;
            if (_bag.IsEmpty)
            {
                _bag.AddAll(D.Also(DartList<global::Worldloom.Features.Creatures.Domain.Buck>.Of(new global::Worldloom.Features.Creatures.Domain.Buck[]
                {
                    global::Worldloom.Features.Creatures.Domain.Buck.Left,
                    global::Worldloom.Features.Creatures.Domain.Buck.Right,
                }), o4_ => { o4_.Shuffle(_rng); }));
            }
            return _bag.RemoveLast();
        }
        if (_bag.IsEmpty)
        {
            _bag.AddAll(D.Also(global::Worldloom.Features.Creatures.Domain.Buck.Values.ToList(), o5_ => { o5_.Shuffle(_rng); }));
            if (((global::Worldloom.Features.Creatures.Domain.Buck)(object)_bag.Last) == _last)
            {
                _bag.Insert(0L, _bag.RemoveLast());
            }
        }
        return _bag.RemoveLast();
    }
}
