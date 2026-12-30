// Traducido de features/fishing/domain/fishing_minigame.dart.
#nullable disable
namespace Worldloom.Features.Fishing.Domain;


/// <summary>
/// Fases del minijuego (`pesca_y_cocina.md` §4.2): lance, espera con el
/// pez a la vista, picada y pelea por lados.
/// </summary>
public sealed partial class FishPhase : DartEnum
{
    /// <summary>Listo para lanzar.</summary>
    public static readonly FishPhase Idle = new("idle", 0);
    /// <summary>Manteniendo: carga la distancia del lance.</summary>
    public static readonly FishPhase Charging = new("charging", 1);
    /// <summary>La boya vuela.</summary>
    public static readonly FishPhase Flying = new("flying", 2);
    /// <summary>Boya en el agua: el pez se acerca, señuelos hasta la picada real.</summary>
    public static readonly FishPhase Waiting = new("waiting", 3);
    /// <summary>Picada real: hay que clavar dentro de la ventana.</summary>
    public static readonly FishPhase Bite = new("bite", 4);
    /// <summary>Pelea: el pez tira de lado o descansa cansado (§4.2.2).</summary>
    public static readonly FishPhase Fight = new("fight", 5);
    /// <summary>Sacado.</summary>
    public static readonly FishPhase Won = new("won", 6);
    /// <summary>
    /// Se perdió (antes de tiempo, tarde, sedal roto, se lo llevó o cayó
    /// en tierra).
    /// </summary>
    public static readonly FishPhase Lost = new("lost", 7);

    public static readonly DartList<FishPhase> Values = DartList<FishPhase>.Unmodifiable(new FishPhase[] { Idle, Charging, Flying, Waiting, Bite, Fight, Won, Lost });

    private FishPhase(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>Qué hace el pez en la pelea.</summary>
public sealed partial class FishMood : DartEnum
{
    /// <summary>Nada hacia su lado ([FishingMinigame.fishSide]).</summary>
    public static readonly FishMood Run = new("run", 0);
    /// <summary>Quieto: se deja recoger.</summary>
    public static readonly FishMood Tired = new("tired", 1);

    public static readonly DartList<FishMood> Values = DartList<FishMood>.Unmodifiable(new FishMood[] { Run, Tired });

    private FishMood(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>Lo que hace el jugador contra el lado del pez (§4.2.2).</summary>
public sealed partial class PullKind : DartEnum
{
    public static readonly PullKind Counter = new("counter", 0);
    public static readonly PullKind None = new("none", 1);
    public static readonly PullKind Follow = new("follow", 2);

    public static readonly DartList<PullKind> Values = DartList<PullKind>.Unmodifiable(new PullKind[] { Counter, None, Follow });

    private PullKind(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>Números del minijuego (§4.2).</summary>
public static partial class FishingTuning
{
    // Lance y espera (§4.1, §4.2.1).
    public const double ChargeSec = 1.2;
    public const double FlySec = 0.5;
    public const double BiteMinSec = 2.5;
    public const double BiteMaxSec = 7.0;
    public const double BiteWindowSec = 1.1;
    public const long NibblesMax = 3;
    public const double NibbleSec = 0.25;
    public const double FishShowSec = 0.6;
    public const double FishFadeSec = 0.8;
    // Pelea (§4.2.2).
    public const double Step = 0.016666666666666666;
    public const double PullDeadzone = 0.35;
    public const double MousePerPx = 0.01;
    public const double MouseReturn = 2.5;
    public const double TensionRate = 1.4;
    public const double ReelTensionAdd = 0.45;
    public const double TiredTension = 0.15;
    public const double TiredReelTension = 0.35;
    public const double FollowTension = 0.15;
    public const double BreakHoldSec = 0.4;
    public const double ReelSpeed = 2.0;
    /// <summary>Recoger mientras contrarrestas un tirón acerca el pez (u/s, §4.2.8).</summary>
    public const double CounterReelSpeed = 0.5;
    public const double LandDist = 0.7;
    public const double LineExtra = 6.0;
    public const double LineMax = 20.0;
    public const double WarnSec = 0.45;
    public const double GraceSec = 0.35;
    public const double HookGraceSec = 0.6;
    public const double RecoverDecay = 0.8;
    public const double RecoverMin = 0.35;
    public const double JumpSec = 0.6;

    public static double Difficulty(FishRarity r)
    {
        return ((double)(r switch
        {
            var c1_ when c1_ == FishRarity.Common => 0.6,
            var c2_ when c2_ == FishRarity.Rare => 0.9,
            var c3_ when c3_ == FishRarity.Epic => 1.25,
            var c4_ when c4_ == FishRarity.Legendary => 1.6,
        }));
    }

    /// <summary>Lo que dura un tirón contrarrestado a la perfección (s).</summary>
    public static double RunSec(double d)
    {
        return 2.5 + 2.5 * d;
    }

    /// <summary>Lo que dura el descanso del pez cansado (s).</summary>
    public static double TiredSec(double d)
    {
        return 3.0 - 0.8 * d;
    }

    /// <summary>Cuánto se aleja por s según lo que hace el jugador.</summary>
    public static double OutSpeed(PullKind k, double d)
    {
        return ((double)(k switch
        {
            var c5_ when c5_ == PullKind.Counter => 0.08 * d,
            var c6_ when c6_ == PullKind.None => 0.45 * d,
            var c7_ when c7_ == PullKind.Follow => 0.9 * d,
        }));
    }

    /// <summary>Fuerza que gana por s (negativo: la pierde), en unidades de tirón.</summary>
    public static double StaminaRate(PullKind k)
    {
        return ((double)(k switch
        {
            var c8_ when c8_ == PullKind.Counter => -1.0,
            var c9_ when c9_ == PullKind.None => 0.0,
            var c10_ when c10_ == PullKind.Follow => 0.25,
        }));
    }

    /// <summary>Tensión hacia la que va mientras tira.</summary>
    public static double RunTension(PullKind k, double d)
    {
        return ((double)(k switch
        {
            var c11_ when c11_ == PullKind.Counter => 0.35 + 0.1 * d,
            var c12_ when c12_ == PullKind.None => 0.55 + 0.15 * d,
            var c13_ when c13_ == PullKind.Follow => FollowTension,
        }));
    }

    /// <summary>Cada cuánto cambia de lado (mínimo y máximo, s).</summary>
    public static double SwitchMin(double d)
    {
        return 2.2 - 0.6 * d;
    }

    public static double SwitchMax(double d)
    {
        return 3.4 - 0.8 * d;
    }

    /// <summary>Velocidad de lado (u/s).</summary>
    public static double SideSpeed(double d)
    {
        return 0.5 + 0.3 * d;
    }

    /// <summary>Alto del salto (u).</summary>
    public static double JumpHeight(double d)
    {
        return 0.15 + 0.1 * d;
    }
}

/// <summary>
/// Minijuego de pesca, **puro** y local de cada jugador (§2.3). La vista
/// llama [press] / [release], [steerKeys] / [steerMouse] y [tick], y lee
/// el estado para dibujar el pez, la boya, el sedal y la guía. La lógica
/// corre a paso fijo ([FishingTuning.step]).
/// </summary>
public partial class FishingMinigame
{
    /// <summary>
    /// Avisa cada cambio de fase de la pesca del jugador (los sonidos del
    /// lance y del corcho, `audio.md` §10.9.3). Lo pone el audio.
    /// </summary>
    public static System.Action<FishPhase, FishPhase> OnPhase;
    /// <summary>
    /// Lo que mira de lado antes de elegir rumbo (u), de a [roomStep], y lo
    /// menos que tiene que haber para ir hacia ese lado.
    /// </summary>
    public const double RoomLook = 2.0;
    /// <summary>
    /// Lo que mira de lado antes de elegir rumbo (u), de a [roomStep], y lo
    /// menos que tiene que haber para ir hacia ese lado.
    /// </summary>
    public const double RoomStep = 0.25;
    /// <summary>
    /// Lo que mira de lado antes de elegir rumbo (u), de a [roomStep], y lo
    /// menos que tiene que haber para ir hacia ese lado.
    /// </summary>
    public const double RoomMin = 0.6;
    /// <summary>
    /// Lo que se agrega al tirón largo hacia el agua abierta al alejarse
    /// de la orilla (s).
    /// </summary>
    public const double FleeSec = 3.0;
    public readonly System.Func<double> _rand;
    public FishPhase _phase = FishPhase.Idle;
    /// <summary>
    /// Cuánto más dura la ventana de clavar (la compañera que pesca,
    /// `granja.md` §9.2): 1 normal.
    /// </summary>
    public System.Func<double> WindowScale;
    /// <summary>
    /// La picada la deciden los peces a la vista (`BaitWatch`, §4.2.15):
    /// al caer el corcho no hay tiempo de picada ni señuelos; la vista
    /// llama [nibbleNow] y [biteNow]. Falso: el tiempo al azar de antes.
    /// </summary>
    public bool Driven = false;
    /// <summary>Por qué se perdió (para el aviso).</summary>
    public string LostReason;
    /// <summary>Carga del lance 0..1 (distancia).</summary>
    public double Power = 0.0;
    /// <summary>Tiempo en la fase actual.</summary>
    public double PhaseTime = 0.0;
    /// <summary>Picada real y los señuelos antes (s desde que cayó la boya).</summary>
    public double BiteAt = 0.0;
    public readonly DartList<double> Nibbles = new DartList<double>();
    /// <summary>Pez en juego: lo pone la vista al caer la boya (se ve el que pica).</summary>
    public FishCatch Fish;
    // ── Pelea ──────────────────────────────────────────────────────────
    public FishMood Mood = FishMood.Run;
    /// <summary>Lado al que nada: −1 izquierda, +1 derecha (visto desde el jugador).</summary>
    public long FishSide = 1;
    /// <summary>Fuerza del tirón actual (0..[staminaCap]).</summary>
    public double Stamina = 1.0;
    public double StaminaCap = 1.0;
    /// <summary>Descansos que lleva.</summary>
    public long Rests = 0;
    /// <summary>Tensión del sedal 0..1.</summary>
    public double Tension = 0.0;
    /// <summary>Distancia del pez al jugador (u) y tope del sedal.</summary>
    public double Distance = 0.0;
    public double LineMax = 0.0;
    /// <summary>Corrimiento de lado del pez (u, + derecha).</summary>
    public double Lateral = 0.0;
    /// <summary>
    /// La vista dice si el pez cabe en (distancia, corrimiento): agua de
    /// verdad, más honda que su cuerpo (§4.2.15). null: todo es agua.
    /// </summary>
    public System.Func<double, double, bool> CanSwim;
    /// <summary>
    /// Sin salida a ningún lado (poza chica o rincón): tira hacia el fondo
    /// y hacia el jugador, nunca a través del suelo.
    /// </summary>
    public bool Cornered = false;
    /// <summary>Lo que hace el jugador ahora contra el lado del pez.</summary>
    public global::Worldloom.Features.Fishing.Domain.PullKind PullKind = global::Worldloom.Features.Fishing.Domain.PullKind.None;
    /// <summary>Salto en curso: 0..1, o −1 si no salta.</summary>
    public double JumpT = -1.0;
    /// <summary>Tiempo que lleva la tensión en 1.</summary>
    public double BreakHold = 0.0;
    public double _pullKeys = 0.0;
    public double _pullMouse = 0.0;
    public double _switchIn = 0.0;
    public double _grace = 0.0;
    public double _tiredLeft = 0.0;
    public double _jumpIn = 0.0;
    public double _acc = 0.0;
    public bool _holding = false;

    public FishingMinigame(System.Func<double> _rand)
    {
        this._rand = _rand;
    }

    /// <summary>La fase (§4.2). Cada cambio avisa a [onPhase].</summary>
    public FishPhase Phase
    {
        get => _phase;
        set
        {
            if (@value == _phase)
            {
                return;
            }
            var from = _phase;
            _phase = @value;
            if (OnPhase is { } t14_) t14_(from, @value);
        }
    }

    /// <summary>Distancia del lance (u) que da la carga (§4.1).</summary>
    public double CastDistance
    {
        get => 1.5 + 4.5 * Power;
    }

    /// <summary>Hay un señuelo ahora (el pez toca la boya, pero no es la picada).</summary>
    public bool Nibbling
    {
        get => (Phase == FishPhase.Waiting) && Nibbles.Any((double n) => PhaseTime >= n && PhaseTime < n + FishingTuning.NibbleSec);
    }

    /// <summary>Cuánto se acercó el pez a la boya en la espera (0 lejos, 1 encima).</summary>
    public double Approach
    {
        get => (Phase != FishPhase.Waiting) ? 1.0 : D.Clamp((double)(double.IsFinite(BiteAt) ? PhaseTime / BiteAt : 0.0), 0.0, 1.0);
    }

    public double _d
    {
        get => FishingTuning.Difficulty((Fish is { } t15_ ? t15_.Def.Rarity : default(FishRarity)) ?? FishRarity.Common);
    }

    public bool _ok(double d, double l)
    {
        return (CanSwim is null) || CanSwim(d, l);
    }

    /// <summary>Cuánta agua hay hacia [side] desde donde está (u, hasta [roomLook]).</summary>
    public double Room(long side)
    {
        for (long k = 1; k * RoomStep <= RoomLook + 1e-9; k++)
        {
            if (!_ok(Distance, Lateral + side * RoomStep * k))
            {
                return RoomStep * (k - 1);
            }
        }
        return RoomLook;
    }

    /// <summary>Recogiendo (clic mantenido).</summary>
    public bool Reeling
    {
        get => _holding && (Phase == FishPhase.Fight);
    }

    /// <summary>Va a cambiar de lado (aviso de [FishingTuning.warnSec]).</summary>
    public bool Warning
    {
        get => (Mood == FishMood.Run) && _switchIn <= FishingTuning.WarnSec;
    }

    /// <summary>
    /// Lado al que hay que jalar (−1 / +1): contrario al pez; durante el
    /// aviso, el del lado nuevo.
    /// </summary>
    public long PullHint
    {
        get => Warning ? FishSide : -FishSide;
    }

    public double JumpHeight
    {
        get => FishingTuning.JumpHeight(_d);
    }

    /// <summary>Jalar: suma de teclas y ratón, −1..1.</summary>
    public double Pull
    {
        get => D.Clamp((double)(_pullKeys + _pullMouse), -1.0, 1.0);
    }

    /// <summary>Hay una línea afuera (boya volando o en el agua, o pez peleando).</summary>
    public bool Active
    {
        get => (Phase != FishPhase.Idle) && (Phase != FishPhase.Won) && (Phase != FishPhase.Lost);
    }

    public bool Fighting
    {
        get => Phase == FishPhase.Fight;
    }

    /// <summary>Mantener: cargar el lance o recoger el sedal.</summary>
    public void Press()
    {
        _holding = true;
        switch (Phase)
        {
            case var c16_ when ((c16_ == FishPhase.Idle || c16_ == FishPhase.Won) || c16_ == FishPhase.Lost):
                _go(FishPhase.Charging);
                Power = 0.0;
                Fish = null;
                LostReason = null;
                break;
            case var c17_ when c17_ == FishPhase.Waiting:
                // Reaccionar antes de la picada real: se pierde.
                _lose("Tiraste antes de tiempo");
                break;
            default:
                break;
        }
    }

    public void Release()
    {
        _holding = false;
        if (Phase == FishPhase.Charging)
        {
            _go(FishPhase.Flying);
        }
    }

    /// <summary>A/D o el stick: −1..1 (se mantiene hasta la próxima llamada).</summary>
    public void SteerKeys(double v)
    {
        _pullKeys = D.Clamp((double)v, -1.0, 1.0);
    }

    /// <summary>El ratón se movió [dx] píxeles de lado.</summary>
    public void SteerMouse(double dx)
    {
        _pullMouse = D.Clamp((double)(_pullMouse + dx * FishingTuning.MousePerPx), -1.0, 1.0);
    }

    /// <summary>
    /// La picada se clavó: empieza la pelea con [c] (por defecto, el pez
    /// que ya estaba a la vista) a [at] u del jugador (por defecto, la del
    /// lance; nunca menos de 1,5).
    /// </summary>
    public void Hook(FishCatch c = null, double? at = default)
    {
        if (Phase != FishPhase.Bite)
        {
            return;
        }
        Fish = c ?? Fish;
        if (Fish is null)
        {
            return;
        }
        // El clic que clavó no recoge: hay que volver a apretar.
        _holding = false;
        Mood = FishMood.Run;
        FishSide = (_rand() < 0.5) ? -1L : 1L;
        Stamina = StaminaCap = 1.0;
        Rests = 0L;
        Tension = 0.3;
        BreakHold = 0.0;
        Distance = System.Math.Max(1.5, at ?? CastDistance);
        LineMax = System.Math.Min(Distance + FishingTuning.LineExtra, FishingTuning.LineMax);
        Cornered = false;
        Lateral = 0.0;
        JumpT = -1.0;
        _grace = FishingTuning.HookGraceSec;
        _newSwitch();
        _newJump();
        _go(FishPhase.Fight);
    }

    /// <summary>Soltar la línea (clic derecho): vuelve a esperar sin aviso.</summary>
    public void ReelIn()
    {
        _holding = false;
        _go(FishPhase.Idle);
    }

    /// <summary>Un pez toca el corcho ahora (señuelo, solo esperando).</summary>
    public void NibbleNow()
    {
        if (Phase == FishPhase.Waiting)
        {
            Nibbles.Add(PhaseTime);
        }
    }

    /// <summary>El pez pica ahora (solo esperando).</summary>
    public void BiteNow()
    {
        if (Phase == FishPhase.Waiting)
        {
            _go(FishPhase.Bite);
        }
    }

    /// <summary>Se pierde el lance por [why] (p. ej. la boya cayó en tierra).</summary>
    public void Fail(string why)
    {
        _lose(why);
    }

    /// <summary>Avanza [dt] s a paso fijo (como mucho 10 s de una vez).</summary>
    public void Tick(double dt)
    {
        _acc = System.Math.Min(_acc + dt, 10.0);
        const double h = 0.016666666666666666;
        while (_acc >= h - 1e-9)
        {
            _acc -= h;
            _step(h);
        }
    }

    public void _step(double dt)
    {
        // Con un poco de holgura: 30 pasos de 1/60 suman 0,4999….
        PhaseTime += dt + 1e-9;
        // El ratón vuelve solo a 0.
        _pullMouse *= System.Math.Exp((-FishingTuning.MouseReturn) * dt);
        switch (Phase)
        {
            case var c18_ when c18_ == FishPhase.Charging:
                Power = System.Math.Min(1.0, Power + (dt / FishingTuning.ChargeSec));
                break;
            case var c19_ when c19_ == FishPhase.Flying:
                if (PhaseTime >= FishingTuning.FlySec)
                {
                    _land();
                }
                break;
            case var c20_ when c20_ == FishPhase.Waiting:
                if (PhaseTime >= BiteAt)
                {
                    _go(FishPhase.Bite);
                }
                break;
            case var c21_ when c21_ == FishPhase.Bite:
                if (PhaseTime >= FishingTuning.BiteWindowSec * ((WindowScale is { } t22_ ? t22_() : default(double?)) ?? 1L))
                {
                    _lose("Se fue sin picar");
                }
                break;
            case var c23_ when c23_ == FishPhase.Fight:
                _fight(dt);
                break;
            default:
                break;
        }
    }

    public void _land()
    {
        _go(FishPhase.Waiting);
        Nibbles.Clear();
        if (Driven)
        {
            BiteAt = DartDouble.Infinity;
            return;
        }
        BiteAt = FishingTuning.BiteMinSec + (FishingTuning.BiteMaxSec - FishingTuning.BiteMinSec) * _rand();
        Nibbles.Clear();
        long n = D.Floor((_rand() * (FishingTuning.NibblesMax + 1)));
        for (long i = 0; i < n; i++)
        {
            Nibbles.Add(BiteAt * (0.15 + 0.7 * _rand()));
        }
        Nibbles.Sort();
    }

    public void _fight(double dt)
    {
        double d = _d;
        double d0 = Distance;
        double l0 = Lateral;
        double p = Pull * FishSide;
        PullKind = (p <= (-FishingTuning.PullDeadzone)) ? global::Worldloom.Features.Fishing.Domain.PullKind.Counter : ((p >= FishingTuning.PullDeadzone) ? global::Worldloom.Features.Fishing.Domain.PullKind.Follow : global::Worldloom.Features.Fishing.Domain.PullKind.None);
        _grace = System.Math.Max(0.0, _grace - dt);
        double target = default;
        if (Mood == FishMood.Run)
        {
            // En la gracia (recién clavado o recién cambiado) y durante el
            // aviso, seguirlo no castiga: cuenta como no hacer nada. Así se
            // puede cambiar de lado con la guía, antes que el pez.
            global::Worldloom.Features.Fishing.Domain.PullKind k = ((_grace > 0L || Warning) && (PullKind == global::Worldloom.Features.Fishing.Domain.PullKind.Follow)) ? global::Worldloom.Features.Fishing.Domain.PullKind.None : PullKind;
            Stamina = System.Math.Min(StaminaCap, Stamina + (FishingTuning.StaminaRate(k) / FishingTuning.RunSec(d)) * dt);
            Distance += FishingTuning.OutSpeed(k, d) * dt;
            // Recoger contrarrestando lo acerca un poco (§4.2.8).
            if (_holding && (k == global::Worldloom.Features.Fishing.Domain.PullKind.Counter))
            {
                Distance -= FishingTuning.CounterReelSpeed * dt;
            }
            target = FishingTuning.RunTension(k, d) + (_holding ? (double)(FishingTuning.ReelTensionAdd) : (double)(0L));
            // Solo por agua de verdad (§4.2.15): si su lado se acaba, tira largo
            // hacia el otro, al agua abierta; si no hay a dónde, hacia el fondo
            // y hacia el jugador.
            Cornered = false;
            if ((CanSwim is not null) && Room(FishSide) < RoomMin)
            {
                if (Room(-FishSide) >= RoomMin)
                {
                    FishSide = -FishSide;
                    _grace = FishingTuning.GraceSec;
                    _newSwitch();
                    _switchIn += FleeSec;
                }
                else
                {
                    Cornered = true;
                }
            }
            if (Cornered)
            {
                Distance = System.Math.Max(FishingTuning.LandDist + 0.5, System.Math.Min(Distance, d0) - 0.2 * dt);
            }
            else if (!_ok(Distance, Lateral))
            {
                // Más lejos hay tierra: no sigue por ahí.
                Distance = System.Math.Min(Distance, d0);
            }
            // De lado, sin pasarse del ancho que permite el sedal.
            double lim = 0.5 + 0.35 * Distance;
            double l = D.Clamp((double)(Lateral + FishSide * FishingTuning.SideSpeed(d) * dt), -lim, lim);
            if ((!Cornered) && _ok(Distance, l))
            {
                Lateral = l;
            }
            // Cambio de lado (si del otro lado hay agua).
            _switchIn -= dt;
            if (_switchIn <= 0L)
            {
                if ((CanSwim is null) || Room(-FishSide) >= RoomMin)
                {
                    FishSide = -FishSide;
                    _grace = FishingTuning.GraceSec;
                }
                _newSwitch();
            }
            // Saltos (solo para verlo).
            if (JumpT >= 0L)
            {
                JumpT += dt / FishingTuning.JumpSec;
                if (JumpT >= 1L)
                {
                    JumpT = -1.0;
                }
            }
            else
            {
                _jumpIn -= dt;
                if (_jumpIn <= 0L)
                {
                    JumpT = 0.0;
                    _newJump();
                }
            }
            if (Stamina <= 0L)
            {
                Stamina = 0.0;
                Mood = FishMood.Tired;
                _tiredLeft = FishingTuning.TiredSec(d);
                JumpT = -1.0;
            }
        }
        else
        {
            if (_holding)
            {
                Distance -= FishingTuning.ReelSpeed * dt;
            }
            target = _holding ? FishingTuning.TiredReelTension : FishingTuning.TiredTension;
            // Se alinea con el sedal (si hay agua por ahí).
            Cornered = false;
            double l = Lateral - Lateral * System.Math.Min((double)1L, 1.5 * dt);
            if (_ok(Distance, l))
            {
                Lateral = l;
            }
            _tiredLeft -= dt;
            if (_tiredLeft <= 0L)
            {
                Rests++;
                Mood = FishMood.Run;
                StaminaCap = System.Math.Max(FishingTuning.RecoverMin, D.Pow(FishingTuning.RecoverDecay, Rests));
                Stamina = StaminaCap;
                FishSide = (_rand() < 0.5) ? -1L : 1L;
                _grace = FishingTuning.GraceSec;
                _newSwitch();
                _newJump();
            }
        }
        // Nunca a través del suelo: si quedó en tierra (y venía del agua),
        // vuelve; acercarse al jugador sí se puede (así se lo saca).
        if ((!_ok(Distance, Lateral)) && _ok(d0, l0))
        {
            Lateral = l0;
            if ((!_ok(Distance, Lateral)) && Distance > d0)
            {
                Distance = d0;
            }
        }
        // Tensión: va hacia su objetivo sin saltar.
        double step = FishingTuning.TensionRate * dt;
        Tension = D.Clamp((double)(Tension + D.Clamp((double)(target - Tension), -step, step)), 0.0, 1.0);
        if (Tension >= 1L)
        {
            BreakHold += dt;
        }
        else
        {
            BreakHold = 0.0;
        }
        if (Distance <= FishingTuning.LandDist)
        {
            Distance = FishingTuning.LandDist;
            _holding = false;
            _go(FishPhase.Won);
        }
        else if (BreakHold >= FishingTuning.BreakHoldSec)
        {
            _lose("Se rompió el sedal");
        }
        else if (Distance >= LineMax)
        {
            _lose("Se llevó todo el sedal");
        }
    }

    public void _newSwitch()
    {
        double d = _d;
        double lo = FishingTuning.SwitchMin(d);
        double hi = FishingTuning.SwitchMax(d);
        _switchIn = lo + (hi - lo) * _rand();
    }

    public void _newJump()
    {
        _jumpIn = (3L + 3L * _rand()) / (0.6 + 0.4 * _d);
    }

    public void _lose(string why)
    {
        LostReason = why;
        _holding = false;
        _go(FishPhase.Lost);
    }

    public void _go(FishPhase p)
    {
        Phase = p;
        PhaseTime = 0.0;
    }
}
