// Traducido de features/wildlife/domain/pond_life.dart.
#nullable disable
namespace Worldloom.Features.Wildlife.Domain;


/// <summary>
/// El agua para los patos y los peces que saltan: también sabe dónde está
/// la superficie (`pesca_y_cocina.md` §13.2).
/// </summary>
public interface WaterGround : AnimalGround
{

    /// <summary>Radio de la superficie del agua en la dirección unitaria [d].</summary>
    double SurfaceRadius(Vector3 d);
}

/// <summary>Qué hace un pato (§13.2).</summary>
public sealed partial class DuckState : DartEnum
{
    public static readonly DuckState Paddle = new("paddle", 0);
    public static readonly DuckState Dabble = new("dabble", 1);
    public static readonly DuckState SwimAway = new("swimAway", 2);
    public static readonly DuckState Fly = new("fly", 3);
    public static readonly DuckState Sleep = new("sleep", 4);

    public static readonly DartList<DuckState> Values = DartList<DuckState>.Unmodifiable(new DuckState[] { Paddle, Dabble, SwimAway, Fly, Sleep });

    private DuckState(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>
/// Un pato que nada en la superficie: cabecea, se zambulle con la cola
/// arriba, se aleja nadando o despega si lo asustan, y de noche duerme
/// flotando con la cabeza bajo el ala.
/// </summary>
public partial class Duck
{
    /// <summary>
    /// Escala del pato (u): el cuerpo que se ve mide de pico a
    /// cola, ~1 × esto: un ánade real de ~58 cm junto al viajero de 0,49 u
    /// (~1,7 m; `pesca_y_cocina.md` §13.2). Antes 0,09 (~28 cm): medio
    /// pato, «muy chiquitos». Desde la 0.20, 0,27: la misma regla que el
    /// resto de la fauna (`fauna_por_planeta.md` §8.7).
    /// </summary>
    public const double Size = 0.27;
    public static readonly Vector3 _xAxis = Vector3.Create(1.0, 0.0, 0.0);
    public static readonly Vector3 _zAxis = Vector3.Create(0.0, 0.0, 1.0);
    public readonly long Id;
    /// <summary>Casa sobre la superficie del agua.</summary>
    public readonly Vector3 Home;
    public readonly double Length;
    public readonly DartRandom _rand;
    public double SleepThreshold;
    public double Shade;
    /// <summary>Macho (cabeza verde) o hembra (parda).</summary>
    public bool Drake;
    public readonly Vector3 Position = new Vector3(default(Vector3.CtorZero));
    public readonly Vector3 Heading = Vector3.Create(1.0, 0.0, 0.0);
    public DuckState State = DuckState.Paddle;
    public double Speed = 0.0;
    public double Fade = 0.0;
    /// <summary>
    /// Alto sobre el agua al volar (u), zambullida (0–1), dormido (0–1),
    /// paleo (fase) y giro (rad/s).
    /// </summary>
    public double Height = 0.0;
    /// <summary>
    /// Alto sobre el agua al volar (u), zambullida (0–1), dormido (0–1),
    /// paleo (fase) y giro (rad/s).
    /// </summary>
    public double DabbleK = 0.0;
    /// <summary>
    /// Alto sobre el agua al volar (u), zambullida (0–1), dormido (0–1),
    /// paleo (fase) y giro (rad/s).
    /// </summary>
    public double SleepK = 0.0;
    /// <summary>
    /// Alto sobre el agua al volar (u), zambullida (0–1), dormido (0–1),
    /// paleo (fase) y giro (rad/s).
    /// </summary>
    public double Paddle = 0.0;
    /// <summary>
    /// Alto sobre el agua al volar (u), zambullida (0–1), dormido (0–1),
    /// paleo (fase) y giro (rad/s).
    /// </summary>
    public double TurnRate = 0.0;
    /// <summary>
    /// Un pez a la vista que caza (`pesca_y_cocina.md` §13.2.1): nada
    /// hacia él y se zambulle encima. La misma instancia que mueve el pez,
    /// así lo sigue. null: nada lo tienta.
    /// </summary>
    public Vector3 Prey;
    /// <summary>Se zambulló sobre [prey] (lo lee y lo apaga quien lo puso).</summary>
    public bool Caught = false;
    /// <summary>Alas (resorte), fase del aleteo y cuánto bate.</summary>
    public readonly SmallSpring Wing = new SmallSpring(700.0, 0.4);
    public double Flap = 0.0;
    public double Beat = 0.0;
    public double _stateT = 0.0;
    public double _dabbleIn = 0.0;
    public double _surfaceT = 0.0;
    public double _surface = 0.0;
    public double _flyT = 0.0;
    public double _flyTime = 2.5;
    public readonly Vector3 _goal = new Vector3(default(Vector3.CtorZero));
    public readonly Vector3 _flyFrom = new Vector3(default(Vector3.CtorZero));
    public readonly Vector3 _flyTo = new Vector3(default(Vector3.CtorZero));
    public readonly Vector3 _up = new Vector3(default(Vector3.CtorZero));
    public readonly Vector3 _want = new Vector3(default(Vector3.CtorZero));
    public readonly Vector3 _tmp = new Vector3(default(Vector3.CtorZero));
    public readonly Vector3 _prev = new Vector3(default(Vector3.CtorZero));

    public Duck(long id, Vector3 home, long seed, double length = Duck.Size)
    {
        this.Id = id;
        this.Home = home;
        this.Length = length;
        this._rand = new DartRandom(seed);
        Position.SetFrom(Home);
        _goal.SetFrom(Home);
        _anyTangent(Home.Normalized(), Heading);
        SleepThreshold = 0.4 + 0.25 * _rand.NextDouble();
        _dabbleIn = 4L + _rand.NextDouble() * 10L;
        _stateT = _rand.NextDouble() * 3L;
        Shade = 0.92 + 0.16 * _rand.NextDouble();
        Drake = _rand.NextDouble() < 0.5;
    }

    public void Step(double dt, Vector3 player, double playerSpeed, Vector3 bird, double birdSpeed, double night, WaterGround g, bool mounted = false)
    {
        Fade = System.Math.Min(1.0, Fade + (dt / 0.8));
        var o1_ = _up;
        o1_.SetFrom(Position);
        o1_.Normalize();
        _prev.SetFrom(Heading);
        double dp = mounted ? DartDouble.Infinity : Position.DistanceTo(player);
        double db = (bird is null) ? DartDouble.Infinity : Position.DistanceTo(bird);
        double near = System.Math.Min(dp, db);
        Vector3 from = (dp <= db) ? player : bird;
        _stateT -= dt;
        switch (State)
        {
            case var c2_ when c2_ == DuckState.Paddle:
            case var c3_ when c3_ == DuckState.Dabble:
                if ((dp < 2.5 && playerSpeed > 3L) || db < 2.5)
                {
                    _takeOff(from, g);
                }
                else if (near < 3L)
                {
                    State = DuckState.SwimAway;
                    _stateT = 3.0;
                }
                else if (night > SleepThreshold)
                {
                    State = DuckState.Sleep;
                }
                else if (State == DuckState.Dabble)
                {
                    Speed = _ease(Speed, 0.0, 3.0, dt);
                    if (_stateT <= 0L)
                    {
                        State = DuckState.Paddle;
                        _dabbleIn = 6L + _rand.NextDouble() * 9L;
                    }
                }
                else if (Prey is not null)
                {
                    // Caza: más rápido hacia el pez y, encima, se zambulle.
                    var o4_ = _want;
                    o4_.SetFrom(Prey);
                    o4_.Sub(Position);
                    _want.AddScaled(_up, -_want.Dot(_up));
                    if (_want.Length < 0.18)
                    {
                        State = DuckState.Dabble;
                        _stateT = 1.5;
                        Caught = true;
                        Prey = null;
                    }
                    else
                    {
                        Speed = _ease(Speed, 0.5, 2.0, dt);
                        _turnToward(_want, 3.0, dt);
                    }
                }
                else
                {
                    _dabbleIn -= dt;
                    if (_dabbleIn <= 0L)
                    {
                        State = DuckState.Dabble;
                        _stateT = 1.5;
                    }
                    else
                    {
                        var o5_ = _want;
                        o5_.SetFrom(_goal);
                        o5_.Sub(Position);
                        if (_want.Length < 0.1 || _stateT <= 0L)
                        {
                            _pickGoal();
                            _stateT = 4L + _rand.NextDouble() * 4L;
                        }
                        Speed = _ease(Speed, 0.22, 2.0, dt);
                        _turnToward(_want, 1.5, dt);
                    }
                }
                break;
            case var c6_ when c6_ == DuckState.SwimAway:
                if ((dp < 2.5 && playerSpeed > 3L) || db < 2.5)
                {
                    _takeOff(from, g);
                }
                else
                {
                    Speed = _ease(Speed, 0.8, 3.0, dt);
                    var o7_ = _want;
                    o7_.SetFrom(Position);
                    o7_.Sub(from);
                    _turnToward(_want, 4.0, dt);
                    if (near > 5L && _stateT <= 0L)
                    {
                        State = DuckState.Paddle;
                    }
                }
                break;
            case var c8_ when c8_ == DuckState.Fly:
                _flyT += dt;
                double u2 = D.Clamp((double)(_flyT / _flyTime), 0.0, 1.0);
                // Corre sobre el agua aleteando, sube, planea y se posa patinando.
                Height = System.Math.Sin(System.Math.PI * u2) * 1.4 * System.Math.Min((double)1L, _flyT / 0.6);
                var o9_ = _want;
                o9_.SetFrom(_flyTo);
                o9_.Sub(Position);
                _turnToward(_want, 5.0, dt);
                Speed = _ease(Speed, (u2 < 0.9) ? 4.5 : 1.0, 3.0, dt);
                if (u2 >= 1L)
                {
                    Height = 0.0;
                    State = DuckState.Paddle;
                    _goal.SetFrom(Position);
                    _stateT = 2.0;
                }
                break;
            case var c10_ when c10_ == DuckState.Sleep:
                Speed = _ease(Speed, 0.02, 1.0, dt);
                // deriva despacio
                if (near < 1.5)
                {
                    State = DuckState.SwimAway;
                    _stateT = 3.0;
                }
                else if (night < SleepThreshold - 0.05)
                {
                    State = DuckState.Paddle;
                }
                break;
            default: throw new DartStateError("switch");
        }
        DabbleK = _ease(DabbleK, (State == DuckState.Dabble) ? 1.0 : 0.0, 5.0, dt);
        SleepK = _ease(SleepK, (State == DuckState.Sleep) ? 1.0 : 0.0, 1.5, dt);
        Paddle += dt * (2L + Speed * 10L);
        // Alas: plegadas nadando; al volar baten y al final planean.
        bool flying = State == DuckState.Fly;
        double u = flying ? _flyT / _flyTime : 1.0;
        Beat = _ease(Beat, flying ? ((u < 0.6) ? 1.0 : 0.2) : 0.0, 5.0, dt);
        Flap += dt * 9L * Beat;
        double open = flying ? 0.55 + 0.45 * System.Math.Sin(Flap * 2L * System.Math.PI) * Beat + (1L - Beat) * 0.4 : 0.0;
        Wing.Step(open, dt);
        // Avanza; en el agua no sale a la orilla. El suelo se consulta a
        // 5 Hz (cada consulta es ruido completo, §13.6): nadando va a ≤ 0,8
        // u/s, así que en 0,2 s no pasa de los 0,3 u que mira adelante.
        _surfaceT -= dt;
        bool probe = _surfaceT <= 0L || (_surface == 0);
        if (Speed > 1e-4)
        {
            if (probe && (!flying))
            {
                var o11_ = _tmp;
                o11_.SetFrom(Position);
                o11_.AddScaled(Heading, 0.3);
                o11_.Normalize();
                if (!g.IsWater(_tmp))
                {
                    Heading.Negate();
                    _pickGoal();
                }
            }
            Position.AddScaled(Heading, Speed * dt);
        }
        if (probe)
        {
            _surfaceT = 0.2;
            var o12_ = _tmp;
            o12_.SetFrom(Position);
            o12_.Normalize();
            double r = g.SurfaceRadius(_tmp);
            if (double.IsFinite(r) && r > 0L)
            {
                _surface = r;
            }
        }
        double len = Position.Length;
        if (len > 0L && _surface > 0L)
        {
            Position.Scale((_surface + Height) / len);
        }
        var o13_ = _up;
        o13_.SetFrom(Position);
        o13_.Normalize();
        Heading.AddScaled(_up, -Heading.Dot(_up));
        if (Heading.Length2 > 1e-12)
        {
            Heading.Normalize();
        }
        if (dt > 0L)
        {
            _prev.CrossInto(Heading, _tmp);
            double rate = System.Math.Asin(D.Clamp((double)_tmp.Dot(_up), -1.0, 1.0)) / dt;
            TurnRate = _ease(TurnRate, D.Clamp((double)rate, -5.0, 5.0), 5.0, dt);
        }
        if ((!double.IsFinite(Position.X)) || (!double.IsFinite(Position.Y)) || (!double.IsFinite(Position.Z)))
        {
            Position.SetFrom(Home);
            Speed = 0.0;
            Height = 0.0;
            State = DuckState.Paddle;
        }
    }

    public void _takeOff(Vector3 from, WaterGround g)
    {
        State = DuckState.Fly;
        _flyT = 0.0;
        _flyFrom.SetFrom(Position);
        var o14_ = _want;
        o14_.SetFrom(Position);
        o14_.Sub(from);
        _want.AddScaled(_up, -_want.Dot(_up));
        if (_want.Length2 < 1e-8)
        {
            _want.SetFrom(Heading);
        }
        _want.Normalize();
        // A ~10 u, en agua; si no hay, de vuelta a la casa.
        var o15_ = _flyTo;
        o15_.SetFrom(Position);
        o15_.AddScaled(_want, 10.0);
        var o16_ = _tmp;
        o16_.SetFrom(_flyTo);
        o16_.Normalize();
        if (!g.IsWater(_tmp))
        {
            _flyTo.SetFrom(Home);
        }
        double d = _flyTo.DistanceTo(Position);
        _flyTime = D.Clamp((double)(d / 4L), 1.5, 3.5);
        Heading.SetFrom(_want);
    }

    public void _pickGoal()
    {
        var up = Home.Normalized();
        _anyTangent(up, _tmp);
        up.CrossInto(_tmp, _want);
        double a = _rand.NextDouble() * 2L * System.Math.PI;
        double r = 2.5 * System.Math.Sqrt(_rand.NextDouble());
        var o17_ = _goal;
        o17_.SetFrom(Home);
        o17_.AddScaled(_tmp, System.Math.Cos(a) * r);
        o17_.AddScaled(_want, System.Math.Sin(a) * r);
    }

    public void _turnToward(Vector3 want, double rate, double dt)
    {
        want.AddScaled(_up, -want.Dot(_up));
        if (want.Length2 < 1e-10)
        {
            return;
        }
        want.Normalize();
        double k = 1L - System.Math.Exp((-rate) * dt);
        var o18_ = Heading;
        o18_.Scale(1L - k);
        o18_.AddScaled(want, k);
        if (Heading.Length2 < 1e-10)
        {
            Heading.SetFrom(want);
        }
        Heading.Normalize();
    }

    public static void _anyTangent(Vector3 up, Vector3 @out)
    {
        up.CrossInto((System.Math.Abs(up.X) < 0.9) ? _xAxis : _zAxis, @out);
        @out.Normalize();
    }

    public static double _ease(double v, double to, double rate, double dt)
    {
        return v + (to - v) * (1L - System.Math.Exp((-rate) * dt));
    }
}

/// <summary>
/// Un pez de la población que se puede ver (`pesca_y_cocina.md` §4.2.15):
/// lo arma `WildController` con `FishStock`. [home] es un punto de la
/// superficie del agua.
/// </summary>
public partial class ShadowSpec
{
    public readonly long Id;
    public readonly Vector3 Home;
    public readonly double Length;
    public readonly long Color;

    public ShadowSpec(long id, Vector3 home, double length, long color)
    {
        this.Id = id;
        this.Home = home;
        this.Length = length;
        this.Color = color;
    }
}

/// <summary>
/// Un pez que se ve desde arriba (§13.2.1, §4.2.15): uno de la población
/// que nada despacio bajo la superficie, cerca de su casa, o va al corcho.
/// </summary>
public partial class ShadowFish
{
    /// <summary>El id del pez en la población (`StockFish.id`).</summary>
    public readonly long Id;
    public readonly Vector3 Position = new Vector3(default(Vector3.CtorZero));
    public readonly Vector3 Heading = Vector3.Create(1.0, 0.0, 0.0);
    public readonly Vector3 Home = new Vector3(default(Vector3.CtorZero));
    public double Fade = 0.0;
    public double Phase = 0.0;
    public double Length = 0.1;
    public double Depth = 0.35;
    public double RiseIn = 4.0;
    public long Color = FishShadows.Shade;
    public bool Active = false;
    public bool Eaten = false;
    /// <summary>Escondido tras un pato: s que quedan para volver (§4.2.15).</summary>
    public double HideFor = 0.0;
    /// <summary>Lo tiene el sedal: es el pez de la pelea, no se mueve ni se dibuja.</summary>
    public bool Held = false;
    /// <summary>
    /// Hacia dónde va (el corcho o su ronda) y a qué velocidad; null: a lo
    /// suyo. [goalRise]: sube cerca de la superficie.
    /// </summary>
    public Vector3 Goal;
    public double GoalSpeed = 0.0;
    public bool GoalRise = false;
    public double _surface = 0.0;
    public double _probeT = 0.0;
    public double _wander = 0.0;
    public double _baseDepth = 0.3;

    public ShadowFish(long id)
    {
        this.Id = id;
    }
}

/// <summary>
/// Los peces a la vista (`pesca_y_cocina.md` §13.2.1 y §4.2.15): los de la
/// población a ≤ [range] u del jugador (o cerca del corcho), los [count]
/// más cerca, a 0,2–0,35 u bajo el agua; cada 5–13 s uno sube a picar y
/// deja un anillo ([onRise]). Entran y salen con fundido; si un pato «se
/// come» uno, se esconde [hideSec] s (la población no cambia).
/// </summary>
public partial class FishShadows
{
    public const long Count = 10;
    public const double Range = 20.0;
    public const double Leave = 26.0;
    /// <summary>Cerca del corcho se ven aunque estén más lejos del jugador (u).</summary>
    public const double FocusRange = 6.0;
    /// <summary>Qué tan lejos de su casa nada (u), y a qué velocidad (u/s).</summary>
    public const double Roam = 2.5;
    /// <summary>Qué tan lejos de su casa nada (u), y a qué velocidad (u/s).</summary>
    public const double Cruise = 0.25;
    /// <summary>Lo que dura escondido tras un pato (s).</summary>
    public const double HideSec = 60.0;
    /// <summary>El color de la sombra (el agua la tiñe y la tuerce como al fondo).</summary>
    public const long Shade = 2240570;
    public readonly DartRandom _rand;
    /// <summary>Los que se ven (o se van, o esperan tras un pato).</summary>
    public readonly DartList<ShadowFish> Fish = new DartList<ShadowFish>();
    public readonly DartMap<long, ShadowFish> _byId = new DartMap<long, ShadowFish>();
    public readonly DartList<(double, ShadowSpec)> _ranked = new DartList<(double, ShadowSpec)>();
    public readonly DartSet<long> _wanted = new DartSet<long>();
    public readonly DartList<ShadowFish> _gone = new DartList<ShadowFish>();
    public readonly Vector3 _tmp = new Vector3(default(Vector3.CtorZero));
    public readonly Vector3 _up = new Vector3(default(Vector3.CtorZero));

    public FishShadows(long seed)
    {
        this._rand = new DartRandom(seed);
    }

    /// <summary>La sombra con un 25 % del color de la especie.</summary>
    public static long Tint(long species)
    {
        long mix(long s)
        {
            long a = (D.Shr(Shade, s)) & 0xff;
            long b = (D.Shr(species, s)) & 0xff;
            return D.Shl((D.Round((a * 0.75 + b * 0.25)) & 0xff), s);
        }
        return (mix(16L) | mix(8L)) | mix(0L);
    }

    /// <summary>El pez [id] si se ve ahora.</summary>
    public ShadowFish ById(long id)
    {
        return _byId[id];
    }

    /// <summary>
    /// [specs]: los peces vivos de la población cerca; [focus]: el corcho
    /// (null sin lance); [onRise]: dónde sube uno a picar (la superficie).
    /// </summary>
    public void Step(double dt, Vector3 player, Vector3 focus, DartList<ShadowSpec> specs, WaterGround g, System.Action<Vector3> onRise)
    {
        // Cuáles se ven: los más cerca del jugador o del corcho.
        _ranked.Clear();
        foreach (var s in specs)
        {
            double dp = s.Home.DistanceTo(player);
            double df = (focus is null) ? DartDouble.Infinity : s.Home.DistanceTo(focus);
            if (dp > Range && df > FocusRange)
            {
                continue;
            }
            _ranked.Add((System.Math.Min(dp, df), s));
        }
        _ranked.Sort(((double, ShadowSpec) a, (double, ShadowSpec) b) => D.Compare(a.Item1, b.Item1));
        _wanted.Clear();
        for (long i = 0; i < _ranked.Length && i < Count; i++)
        {
            var s = _ranked[i].Item2;
            _wanted.Add(s.Id);
            if (_byId.ContainsKey(s.Id))
            {
                continue;
            }
            var f = new ShadowFish(s.Id);
            f.Active = true;
            f.Phase = _rand.NextDouble() * 6L;
            f.Length = s.Length;
            f.Color = s.Color;
            f.RiseIn = 2L + 8L * _rand.NextDouble();
            f._baseDepth = 0.2 + 0.15 * _rand.NextDouble();
            f._wander = _rand.NextDouble() * 6L;
            f.Depth = f._baseDepth;
            f._surface = s.Home.Length;
            f.Home.SetFrom(s.Home);
            // Nace en un punto cerca de su casa (no todos en el mismo lugar).
            var o19_ = _up;
            o19_.SetFrom(s.Home);
            o19_.Normalize();
            _anyTangent(_up, f.Heading);
            double a = _rand.NextDouble() * 2L * System.Math.PI;
            _up.CrossInto(f.Heading, _tmp);
            var o20_ = f.Position;
            o20_.SetFrom(s.Home);
            o20_.AddScaled(f.Heading, System.Math.Cos(a) * Roam * 0.5 * _rand.NextDouble());
            o20_.AddScaled(_tmp, System.Math.Sin(a) * Roam * 0.5 * _rand.NextDouble());
            var o21_ = _up;
            o21_.SetFrom(f.Position);
            o21_.Normalize();
            if (!g.IsWater(_up))
            {
                f.Position.SetFrom(s.Home);
            }
            f.Position.Scale((f._surface - f.Depth) / f.Position.Length);
            _byId[s.Id] = f;
            Fish.Add(f);
        }
        _gone.Clear();
        foreach (var f in Fish)
        {
            if (!_wanted.Contains(f.Id))
            {
                // Sacado (o lejos): el del sedal se va ya; los demás con fundido.
                f.Fade -= dt;
                if (f.Held || f.Fade <= 0L)
                {
                    _gone.Add(f);
                }
                continue;
            }
            if (f.Held)
            {
                continue;
            }
            if (f.HideFor > 0L)
            {
                f.HideFor -= dt;
                if (f.HideFor <= 0L)
                {
                    // Vuelve a su casa, con fundido.
                    f.Active = true;
                    f.Eaten = false;
                    f.Fade = 0.0;
                    f.Goal = null;
                    var o22_ = _up;
                    o22_.SetFrom(f.Home);
                    o22_.Normalize();
                    f.Position.SetFrom(_up * (f._surface - f.Depth));
                }
                continue;
            }
            if (f.Eaten)
            {
                f.Fade -= dt / 0.4;
                if (f.Fade <= 0L)
                {
                    f.Fade = 0.0;
                    f.Active = false;
                    f.HideFor = HideSec;
                }
                continue;
            }
            if ((focus is null) && f.Position.DistanceTo(player) > Leave)
            {
                f.Fade -= dt;
                if (f.Fade <= 0L)
                {
                    _gone.Add(f);
                }
                continue;
            }
            f.Fade = System.Math.Min(1.0, f.Fade + (dt / 1.2));
            _swim(f, dt, g);
            f.RiseIn -= dt;
            if (f.RiseIn <= 0L)
            {
                f.RiseIn = 5L + 8L * _rand.NextDouble();
                if (f.Goal is null)
                {
                    var o23_ = _tmp;
                    o23_.SetFrom(f.Position);
                    o23_.Normalize();
                    o23_.Scale(f._surface);
                    if (onRise is { } t24_) t24_(_tmp);
                }
            }
        }
        foreach (var f in _gone)
        {
            Fish.Remove(f);
            _byId.Remove(f.Id);
        }
    }

    /// <summary>La sombra viva más cerca de [p] a menos de [within] u, o null.</summary>
    public ShadowFish Nearest(Vector3 p, double within)
    {
        ShadowFish best = default;
        double bd = within;
        foreach (var f in Fish)
        {
            if ((!f.Active) || f.Eaten || f.Held || f.Fade < 0.5)
            {
                continue;
            }
            double d = f.Position.DistanceTo(p);
            if (d < bd)
            {
                bd = d;
                best = f;
            }
        }
        return best;
    }

    public void _swim(ShadowFish f, double dt, WaterGround g)
    {
        var o25_ = _up;
        o25_.SetFrom(f.Position);
        o25_.Normalize();
        f.Phase += dt * 5L;
        var goal = f.Goal;
        double speed = Cruise;
        bool stop = false;
        if (goal is not null)
        {
            // Va a su meta (el corcho o su ronda), girando rápido.
            var o26_ = _tmp;
            o26_.SetFrom(goal);
            o26_.Sub(f.Position);
            _tmp.AddScaled(_up, -_tmp.Dot(_up));
            double d = _tmp.Length;
            if (d > 0.05)
            {
                _tmp.Scale(1L / d);
                f.Heading.AddScaled(_tmp, System.Math.Min(1.0, 4L * dt));
            }
            speed = System.Math.Min(f.GoalSpeed, d / System.Math.Max(dt, 1e-3));
            stop = d <= 0.05;
            f.Phase += dt * 4L * f.GoalSpeed;
            double want = f.GoalRise ? 0.1 : f._baseDepth;
            f.Depth += (want - f.Depth) * System.Math.Min((double)1L, 2L * dt);
        }
        else
        {
            f._wander += dt * 0.7;
            // Deambula: gira suave a un lado y al otro; lejos de casa, vuelve.
            _up.CrossInto(f.Heading, _tmp);
            f.Heading.AddScaled(_tmp, System.Math.Sin(f._wander) * 0.6 * dt);
            var o27_ = _tmp;
            o27_.SetFrom(f.Home);
            o27_.Sub(f.Position);
            _tmp.AddScaled(_up, -_tmp.Dot(_up));
            if (_tmp.Length > Roam)
            {
                _tmp.Normalize();
                f.Heading.AddScaled(_tmp, 1.5 * dt);
            }
            f.Depth += (f._baseDepth - f.Depth) * System.Math.Min((double)1L, dt);
        }
        f.Heading.AddScaled(_up, -f.Heading.Dot(_up));
        if (f.Heading.Length2 < 1e-12)
        {
            _anyTangent(_up, f.Heading);
        }
        f.Heading.Normalize();
        // El agua se consulta a 4 Hz: a 0,25 u/s no llega a la orilla.
        f._probeT -= dt;
        if (f._probeT <= 0L)
        {
            f._probeT = 0.25;
            var o28_ = _tmp;
            o28_.SetFrom(f.Position);
            o28_.AddScaled(f.Heading, 0.4);
            o28_.Normalize();
            if (!g.IsWater(_tmp))
            {
                // Con meta se queda (no da media vuelta contra la orilla).
                if (goal is null)
                {
                    f.Heading.Negate();
                }
                else
                {
                    stop = true;
                }
            }
            var o29_ = _tmp;
            o29_.SetFrom(f.Position);
            o29_.Normalize();
            double r = g.SurfaceRadius(_tmp);
            if (double.IsFinite(r) && r > 0L)
            {
                f._surface = r;
            }
        }
        if (!stop)
        {
            f.Position.AddScaled(f.Heading, speed * dt);
        }
        double len = f.Position.Length;
        if (len > 0L)
        {
            f.Position.Scale((f._surface - f.Depth) / len);
        }
    }

    public static void _anyTangent(Vector3 up, Vector3 @out)
    {
        up.CrossInto((System.Math.Abs(up.X) < 0.9) ? Vector3.Create(1.0, 0.0, 0.0) : Vector3.Create(0.0, 0.0, 1.0), @out);
        @out.Normalize();
    }
}

/// <summary>Un salto de pez (§13.2): un arco sobre el agua.</summary>
public partial class FishJump
{
    public readonly Vector3 From = new Vector3(default(Vector3.CtorZero));
    public readonly Vector3 Dir = new Vector3(default(Vector3.CtorZero));
    public readonly Vector3 Up = new Vector3(default(Vector3.CtorZero));
    public double T = 0.0;
    public double Duration = 0.45;
    public double Height = 0.25;
    public double Reach = 0.4;
    public double Length = 0.1;
    public long Color = 0x9aa8a0;
    public bool Active = false;

    /// <summary>Avance 0–1.</summary>
    public double U
    {
        get => D.Clamp((double)(T / Duration), 0.0, 1.0);
    }

    /// <summary>Dónde está a [u] (0–1) y hacia dónde apunta (tangente del arco).</summary>
    public void At(double u, Vector3 @out, Vector3 forward)
    {
        var o30_ = @out;
        o30_.SetFrom(From);
        o30_.AddScaled(Dir, Reach * u);
        o30_.AddScaled(Up, 4L * Height * u * (1L - u));
        var o31_ = forward;
        o31_.SetFrom(Dir);
        o31_.Scale(Reach);
        o31_.AddScaled(Up, 4L * Height * (1L - 2L * u));
        forward.Normalize();
    }
}

/// <summary>Una salpicadura: un anillo que crece y se hunde, y unas gotas.</summary>
public partial class Splash
{
    public const double Duration = 0.6;
    public readonly Vector3 At = new Vector3(default(Vector3.CtorZero));
    public readonly Vector3 Up = new Vector3(default(Vector3.CtorZero));
    public double T = 0.0;
    public double Size = 1.0;
    public bool Active = false;
}

/// <summary>
/// Los peces que saltan cerca del jugador (§13.2): uno cada 2–6 s (más
/// seguido al amanecer y al atardecer), hasta 3 a la vez, cada uno con su
/// salpicadura al salir y al caer.
/// </summary>
public partial class FishJumps
{
    /// <summary>Cada salpicadura (para su «plop», `audio.md` §10.9.5).</summary>
    public System.Action<Vector3, double> OnSplash;
    public readonly DartRandom _rand;
    public readonly DartList<FishJump> Jumps = DartList<FishJump>.Generate(3L, (long _1) => new FishJump());
    public readonly DartList<global::Worldloom.Features.Wildlife.Domain.Splash> Splashes = DartList<global::Worldloom.Features.Wildlife.Domain.Splash>.Generate(6L, (long _1) => new global::Worldloom.Features.Wildlife.Domain.Splash());
    public double _next = 2.0;
    public readonly Vector3 _tmp = new Vector3(default(Vector3.CtorZero));
    public readonly Vector3 _fwd = new Vector3(default(Vector3.CtorZero));

    public FishJumps(long seed)
    {
        this._rand = new DartRandom(seed);
    }

    /// <summary>
    /// [pick]: un punto de la superficie (agua dulce o bahía, a 6–25 u del
    /// jugador) o null si no hay; [dusk]: 0–1, cuánto es amanecer o
    /// atardecer.
    /// </summary>
    public void Step(double dt, System.Func<DartRandom, Vector3> pick, double dusk)
    {
        foreach (var j in Jumps)
        {
            if (!j.Active)
            {
                continue;
            }
            j.T += dt;
            if (j.T >= j.Duration)
            {
                j.Active = false;
                j.At(1.0, _tmp, _fwd);
                Splash(_tmp, j.Up, 1.0);
            }
        }
        foreach (var s in Splashes)
        {
            if (!s.Active)
            {
                continue;
            }
            s.T += dt;
            if (s.T >= global::Worldloom.Features.Wildlife.Domain.Splash.Duration)
            {
                s.Active = false;
            }
        }
        _next -= dt * (1L + 1.5 * dusk);
        if (_next > 0L)
        {
            return;
        }
        _next = 2L + 4L * _rand.NextDouble();
        var free = ((FishJump)(object)Jumps.Where((FishJump j) => !j.Active).FirstOrNull);
        if (free is null)
        {
            return;
        }
        var p = pick(_rand);
        if (p is null)
        {
            return;
        }
        free.Active = true;
        free.T = 0.0;
        free.Height = 0.15 + 0.2 * _rand.NextDouble();
        free.Reach = 0.3 + 0.3 * _rand.NextDouble();
        free.Length = 0.06 + 0.06 * _rand.NextDouble();
        free.Color = DartList<long>.Unmodifiable(new long[] { 0x9aa8a0L, 0xb8a27aL, 0x8fa6b8L })[_rand.NextInt(3L)];
        free.Duration = 0.3 + 0.35 * System.Math.Sqrt(free.Height / 0.35);
        free.From.SetFrom(p);
        var o32_ = free.Up;
        o32_.SetFrom(p);
        o32_.Normalize();
        var up = free.Up;
        up.CrossInto((System.Math.Abs(up.X) < 0.9) ? Vector3.Create(1.0, 0.0, 0.0) : Vector3.Create(0.0, 0.0, 1.0), free.Dir);
        free.Dir.Normalize();
        double a = _rand.NextDouble() * 2L * System.Math.PI;
        up.CrossInto(free.Dir, _tmp);
        var o33_ = free.Dir;
        o33_.Scale(System.Math.Cos(a));
        o33_.AddScaled(_tmp, System.Math.Sin(a));
        o33_.Normalize();
        Splash(p, up, 0.8);
    }

    /// <summary>
    /// Una salpicadura en [at] (también la usa la pesca,
    /// `pesca_y_cocina.md` §4.2.3); si no hay libre, reusa la más vieja.
    /// </summary>
    public void Splash(Vector3 at, Vector3 up, double size)
    {
        if (OnSplash is { } t34_) t34_(at, size);
        var s = ((global::Worldloom.Features.Wildlife.Domain.Splash)(object)Splashes.Where((global::Worldloom.Features.Wildlife.Domain.Splash s2) => !s2.Active).FirstOrNull) ?? ((global::Worldloom.Features.Wildlife.Domain.Splash)(object)(D.Also(Splashes.ToList(), o35_ =>
        {
            o35_.Sort((global::Worldloom.Features.Wildlife.Domain.Splash a, global::Worldloom.Features.Wildlife.Domain.Splash b) => D.Compare(b.T, a.T));
        })).First);
        s.Active = true;
        s.T = 0.0;
        s.Size = size;
        s.At.SetFrom(at);
        s.Up.SetFrom(up);
    }
}
