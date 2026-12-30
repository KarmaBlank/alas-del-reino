// Traducido de features/wildlife/domain/sparrow_flock.dart.
#nullable disable
namespace Worldloom.Features.Wildlife.Domain;


/// <summary>
/// Un resorte amortiguado a paso fijo (1/120 s), para las alas de las aves
/// chicas: aletean con inercia y rebotan al plegarse (como el ave,
/// `pesca_y_cocina.md` §13.5). Dart puro.
/// </summary>
public partial class SmallSpring
{
    public readonly double Stiffness;
    public readonly double Damping;
    public double Value = 0.0;
    public double _velocity = 0.0;
    public double _left = 0.0;

    public SmallSpring(double stiffness, double damping)
    {
        this.Stiffness = stiffness;
        this.Damping = damping;
    }

    public void Step(double target, double dt)
    {
        const double h = 0.008333333333333333;
        _left += System.Math.Min(dt, 0.1);
        double c = 2L * Damping * System.Math.Sqrt(Stiffness);
        while (_left >= h)
        {
            _left -= h;
            _velocity += (Stiffness * (target - Value) - c * _velocity) * h;
            Value += _velocity * h;
        }
    }
}

/// <summary>Un gorrión de la bandada (§13.2).</summary>
public partial class FlockBird
{
    /// <summary>Lugar propio en la bandada (u, relativo al guía) y número propio.</summary>
    public readonly Vector3 Offset;
    public readonly double Seed;
    public readonly Vector3 Position = new Vector3(default(Vector3.CtorZero));
    public readonly Vector3 Velocity = new Vector3(default(Vector3.CtorZero));
    /// <summary>Hacia dónde mira en el suelo (tangente).</summary>
    public readonly Vector3 Heading = Vector3.Create(1.0, 0.0, 0.0);
    public bool OnGround = true;
    /// <summary>Ala abierta (0 plegada – 1 abierta, con resorte) y fase del aleteo.</summary>
    public readonly SmallSpring Wing = new SmallSpring(900.0, 0.35);
    public double Flap = 0.0;
    /// <summary>Batiendo (1) o planeando (0), suavizado.</summary>
    public double Beat = 0.0;
    /// <summary>
    /// Saltito: tiempo hasta el próximo, progreso (0–1, −1 quieto) y
    /// picoteo (0–1).
    /// </summary>
    public double HopIn = 0.0;
    /// <summary>
    /// Saltito: tiempo hasta el próximo, progreso (0–1, −1 quieto) y
    /// picoteo (0–1).
    /// </summary>
    public double Hop = -1.0;
    /// <summary>
    /// Saltito: tiempo hasta el próximo, progreso (0–1, −1 quieto) y
    /// picoteo (0–1).
    /// </summary>
    public double Peck = 0.0;
    public readonly Vector3 _hopFrom = new Vector3(default(Vector3.CtorZero));
    public readonly Vector3 _hopTo = new Vector3(default(Vector3.CtorZero));
    /// <summary>Espera para despegar (cadena, s) y giro (rad/s) para inclinarse.</summary>
    public double TakeoffIn = -1.0;
    /// <summary>Espera para despegar (cadena, s) y giro (rad/s) para inclinarse.</summary>
    public double TurnRate = 0.0;
    /// <summary>Radio del suelo bajo el ave.</summary>
    public double GroundR = 0.0;

    public FlockBird(Vector3 offset, double seed)
    {
        this.Offset = offset;
        this.Seed = seed;
    }
}

/// <summary>Qué hace la bandada.</summary>
public sealed partial class FlockState : DartEnum
{
    public static readonly FlockState Feeding = new("feeding", 0);
    public static readonly FlockState Flying = new("flying", 1);
    public static readonly FlockState Away = new("away", 2);

    public static readonly DartList<FlockState> Values = DartList<FlockState>.Unmodifiable(new FlockState[] { Feeding, Flying, Away });

    private FlockState(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>
/// Una bandada de gorriones (§13.2): picotean dando saltitos, despegan
/// juntos en cadena si pasas cerca, vuelan en arco, dan la vuelta y se
/// vuelven a posar cerca de su casa. De noche se van.
/// </summary>
public partial class SparrowFlock
{
    /// <summary>Alerta al jugador a pie (u) y al ave (u).</summary>
    public const double AlertPlayer = 3.0;
    /// <summary>Alerta al jugador a pie (u) y al ave (u).</summary>
    public const double AlertBird = 6.0;
    public static readonly Vector3 _xAxis = Vector3.Create(1.0, 0.0, 0.0);
    public static readonly Vector3 _zAxis = Vector3.Create(0.0, 0.0, 1.0);
    public readonly long Id;
    public readonly Vector3 Home;
    public readonly double Length;
    public readonly DartRandom _rand;
    public readonly DartList<FlockBird> Birds = new DartList<FlockBird>();
    /// <summary>Dónde come ahora (cerca de la casa).</summary>
    public readonly Vector3 Spot = new Vector3(default(Vector3.CtorZero));
    public FlockState State = FlockState.Feeding;
    /// <summary>Fundido de la bandada (0–1): aparecer, irse de rango, la noche.</summary>
    public double Fade = 0.0;
    // Camino del guía: Bézier cúbica de [_p0] a [_p3] en [_flightTime] s.
    public readonly Vector3 _p0 = new Vector3(default(Vector3.CtorZero));
    // Camino del guía: Bézier cúbica de [_p0] a [_p3] en [_flightTime] s.
    public readonly Vector3 _p1 = new Vector3(default(Vector3.CtorZero));
    // Camino del guía: Bézier cúbica de [_p0] a [_p3] en [_flightTime] s.
    public readonly Vector3 _p2 = new Vector3(default(Vector3.CtorZero));
    // Camino del guía: Bézier cúbica de [_p0] a [_p3] en [_flightTime] s.
    public readonly Vector3 _p3 = new Vector3(default(Vector3.CtorZero));
    // Camino del guía: Bézier cúbica de [_p0] a [_p3] en [_flightTime] s.
    public readonly Vector3 _up = new Vector3(default(Vector3.CtorZero));
    // Camino del guía: Bézier cúbica de [_p0] a [_p3] en [_flightTime] s.
    public readonly Vector3 _tmp = new Vector3(default(Vector3.CtorZero));
    // Camino del guía: Bézier cúbica de [_p0] a [_p3] en [_flightTime] s.
    public readonly Vector3 _want = new Vector3(default(Vector3.CtorZero));
    // Camino del guía: Bézier cúbica de [_p0] a [_p3] en [_flightTime] s.
    public readonly Vector3 _side = new Vector3(default(Vector3.CtorZero));
    public double _flightT = 0.0;
    public double _flightTime = 8.0;
    public bool _needGround = true;

    public SparrowFlock(long id, Vector3 home, long count, long seed, double length = 0.04)
    {
        this.Id = id;
        this.Home = home;
        this.Length = length;
        this._rand = new DartRandom(seed);
        Spot.SetFrom(Home);
        for (long i = 0; i < count; i++)
        {
            var b = new FlockBird(D.Also(Vector3.Create(_rand.NextDouble() * 2L - 1L, _rand.NextDouble() * 2L - 1L, _rand.NextDouble() * 2L - 1L), o1_ => { o1_.Scale(0.6); }), _rand.NextDouble() * 100L);
            _place(b, Spot, 1.0);
            b.HopIn = _rand.NextDouble() * 1.5;
            Birds.Add(b);
        }
    }

    /// <summary>
    /// Avanza [dt]. [player], [bird]: amenazas; [night] 0–1; [visible]:
    /// la bandada está en rango (si no, se desvanece).
    /// </summary>
    public void Step(double dt, Vector3 player, double playerSpeed, Vector3 bird, double night, AnimalGround g, bool visible = true, double nightThreshold = 0.55)
    {
        bool wantAway = night > nightThreshold;
        if (_needGround)
        {
            // Recién puestos: cada uno sobre el suelo real.
            _needGround = false;
            foreach (var b in Birds)
            {
                _projectToGround(b.Position, g);
                b.GroundR = b.Position.Length;
            }
        }
        // Al irse de noche, se desvanecen pasados 3 s de vuelo.
        double fadeTarget = (visible && (!((State == FlockState.Away) && _flightT > 3L))) ? 1.0 : 0.0;
        Fade = D.Clamp((double)(Fade + ((fadeTarget > Fade) ? dt / 1.0 : (-dt) / 1.5)), 0.0, 1.0);
        if (State == FlockState.Away)
        {
            if (!wantAway)
            {
                // Amanece: vuelven a la casa, ya posados (con fundido).
                State = FlockState.Feeding;
                Spot.SetFrom(Home);
                foreach (var b in Birds)
                {
                    _place(b, Spot, 1.0);
                }
                _needGround = true;
            }
            if (Fade <= 0L)
            {
                return;
            }
        }
        if (State == FlockState.Feeding)
        {
            double pr = (playerSpeed < 1L) ? AlertPlayer * 0.5 : AlertPlayer;
            double scaredBy = -1.0;
            foreach (var b in Birds)
            {
                double dp = b.Position.DistanceTo(player);
                double db = (bird is null) ? DartDouble.Infinity : b.Position.DistanceTo(bird);
                if (dp < pr)
                {
                    scaredBy = System.Math.Max(scaredBy, 0.0);
                }
                if (db < AlertBird)
                {
                    scaredBy = System.Math.Max(scaredBy, 1.0);
                }
            }
            if (scaredBy >= 0L || wantAway)
            {
                _takeOff((scaredBy == 1) ? bird : player, leave: wantAway);
            }
        }
        if ((State == FlockState.Flying) || (State == FlockState.Away))
        {
            _flightT += dt;
            double u = D.Clamp((double)(_flightT / _flightTime), 0.0, 1.0);
            if (u >= 1L && (State == FlockState.Flying) && _allLanded())
            {
                State = FlockState.Feeding;
            }
        }
        foreach (var b in Birds)
        {
            _stepBird(b, dt, g);
        }
    }

    public bool _allLanded()
    {
        return Birds.Every((FlockBird b) => b.OnGround);
    }

    public void _takeOff(Vector3 from, bool leave)
    {
        State = leave ? FlockState.Away : FlockState.Flying;
        var o2_ = _up;
        o2_.SetFrom(Spot);
        o2_.Normalize();
        // Lejos de la amenaza, en el plano del suelo.
        var o3_ = _want;
        o3_.SetFrom(Spot);
        o3_.Sub(from);
        _want.AddScaled(_up, -_want.Dot(_up));
        if (_want.Length2 < 1e-6)
        {
            _anyTangent(_up, _want);
        }
        _want.Normalize();
        _up.CrossInto(_want, _side);
        double turn = _rand.NextBool() ? 1.0 : -1.0;
        double far = 8L + 6L * _rand.NextDouble();
        double high = 2L + 2L * _rand.NextDouble();
        var o4_ = _p0;
        o4_.SetFrom(Spot);
        o4_.AddScaled(_up, 0.3);
        var o5_ = _p1;
        o5_.SetFrom(Spot);
        o5_.AddScaled(_want, far * 0.6);
        o5_.AddScaled(_up, high);
        if (leave)
        {
            // Se van a los árboles: lejos y arriba, sin volver.
            var o6_ = _p2;
            o6_.SetFrom(Spot);
            o6_.AddScaled(_want, far * 1.6);
            o6_.AddScaled(_side, turn * far * 0.4);
            o6_.AddScaled(_up, high * 1.5);
            var o7_ = _p3;
            o7_.SetFrom(Spot);
            o7_.AddScaled(_want, far * 2.4);
            o7_.AddScaled(_up, high * 2L);
            _flightTime = 8.0;
        }
        else
        {
            // Arco, vuelta y de nuevo cerca de la casa.
            var o8_ = _p2;
            o8_.SetFrom(Spot);
            o8_.AddScaled(_want, far * 0.5);
            o8_.AddScaled(_side, turn * far * 0.9);
            o8_.AddScaled(_up, high * 0.8);
            double a = _rand.NextDouble() * 2L * System.Math.PI;
            _anyTangent(_up, _tmp);
            _up.CrossInto(_tmp, _side);
            var o9_ = _p3;
            o9_.SetFrom(Home);
            o9_.AddScaled(_tmp, System.Math.Cos(a) * 2.5);
            o9_.AddScaled(_side, System.Math.Sin(a) * 2.5);
            _flightTime = 6L + 6L * _rand.NextDouble();
        }
        _flightT = 0.0;
        // Despegan en cadena: el más cercano a la amenaza primero.
        var order = D.Build(new DartList<FlockBird>(), l10_ =>
        {
            l10_.AddAll(Birds);
        });
        order.Sort((FlockBird a, FlockBird b) => D.Compare(a.Position.DistanceTo(from), b.Position.DistanceTo(from)));
        for (long i = 0; i < order.Length; i++)
        {
            order[i].TakeoffIn = (0.25 * i) / System.Math.Max((double)1L, (double)(order.Length - 1));
        }
    }

    public void _stepBird(FlockBird b, double dt, AnimalGround g)
    {
        var o11_ = _up;
        o11_.SetFrom(b.Position);
        o11_.Normalize();
        if (b.OnGround)
        {
            b.Wing.Step(0.0, dt);
            b.Beat = 0.0;
            if (b.TakeoffIn >= 0L && (State != FlockState.Feeding))
            {
                b.TakeoffIn -= dt;
                if (b.TakeoffIn < 0L)
                {
                    b.OnGround = false;
                    b.Hop = -1.0;
                    var o12_ = b.Velocity;
                    o12_.SetFrom(_up);
                    o12_.Scale(2.5);
                }
                return;
            }
            _groundLife(b, dt, g);
            return;
        }
        // En el aire: sigue al guía (con retraso propio) más su lugar.
        double u = D.Clamp((double)(_flightT / _flightTime), 0.0, 1.0);
        bool landing = (State == FlockState.Flying) && u >= 1L;
        if (landing)
        {
            // Se posa en su lugar alrededor del sitio nuevo.
            var o13_ = _want;
            o13_.SetFrom(_p3);
            o13_.AddScaled(b.Offset, 1.2);
            _projectToGround(_want, g);
            _want.Sub(b.Position);
        }
        else
        {
            _bezier(System.Math.Max(0.0, u - 0.03 * (D.Mod(b.Seed, 3L))), _want);
            var o14_ = _want;
            o14_.AddScaled(b.Offset, 1L - 0.6 * u);
            o14_.Sub(b.Position);
        }
        double dist = _want.Length;
        double maxSpeed = landing ? System.Math.Min(5.0, 0.5 + dist * 3L) : 5.5;
        if (dist > 1e-6)
        {
            _want.Scale(maxSpeed / dist);
        }
        _tmp.SetFrom(b.Velocity);
        double k = 1L - System.Math.Exp((-(landing ? (double)(6L) : (double)(3.5))) * dt);
        b.Velocity.AddScaled(D.Also(_want, o15_ => { o15_.Sub(b.Velocity); }), k);
        // Giro (para inclinarse).
        _tmp.CrossInto(b.Velocity, _side);
        double vv = _tmp.Length * b.Velocity.Length;
        if (vv > 1e-6 && dt > 0L)
        {
            double rate = System.Math.Asin(D.Clamp((double)(_side.Dot(_up) / vv), -1.0, 1.0)) / dt;
            b.TurnRate += (D.Clamp((double)rate, -5.0, 5.0) - b.TurnRate) * k;
        }
        b.Position.AddScaled(b.Velocity, dt);
        // Aleteo: bate al subir o acelerar, planea al bajar.
        double climbing = b.Velocity.Dot(_up);
        double wantBeat = landing ? 0.6 : ((climbing > (-0.3)) ? 1.0 : 0.15);
        b.Beat += (wantBeat - b.Beat) * (1L - System.Math.Exp((-4L) * dt));
        b.Flap += dt * (13L + 3L * (D.Mod(b.Seed, 1L))) * b.Beat;
        double open = (landing && dist < 0.4) ? 1.0 : 0.55 + 0.45 * System.Math.Sin(b.Flap * 2L * System.Math.PI) * b.Beat + (1L - b.Beat) * 0.4;
        b.Wing.Step(open, dt);
        // Rumbo en el suelo = dirección de vuelo.
        _tmp.SetFrom(b.Velocity);
        _tmp.AddScaled(_up, -_tmp.Dot(_up));
        if (_tmp.Length2 > 1e-8)
        {
            b.Heading.SetFrom(_tmp.Normalized());
        }
        if (landing && dist < 0.03)
        {
            b.OnGround = true;
            b.Velocity.SetZero();
            b.TurnRate = 0.0;
            b.HopIn = 0.5 + _rand.NextDouble();
            b.GroundR = b.Position.Length;
            if (_allLanded())
            {
                Spot.SetFrom(_p3);
            }
        }
    }

    /// <summary>En el suelo: saltitos cortos y picoteo.</summary>
    public void _groundLife(FlockBird b, double dt, AnimalGround g)
    {
        b.Peck = System.Math.Max(0.0, b.Peck - dt * 4L);
        if (b.Hop >= 0L)
        {
            b.Hop += dt / 0.16;
            double t = System.Math.Min(1.0, b.Hop);
            var o16_ = b.Position;
            o16_.SetFrom(b._hopFrom);
            o16_.Scale(1L - t);
            o16_.AddScaled(b._hopTo, t);
            double r = b.GroundR + System.Math.Sin(t * System.Math.PI) * Length * 0.8;
            b.Position.Scale(r / b.Position.Length);
            if (b.Hop >= 1L)
            {
                b.Hop = -1.0;
            }
            return;
        }
        b.HopIn -= dt;
        if (b.HopIn > 0L)
        {
            return;
        }
        b.HopIn = 0.4 + _rand.NextDouble() * 1.1;
        if (_rand.NextDouble() < 0.45)
        {
            b.Peck = 1.0;
            // picotea en vez de saltar
            return;
        }
        // Un saltito de 0,05–0,15 u, sin alejarse del sitio.
        var o17_ = _up;
        o17_.SetFrom(b.Position);
        o17_.Normalize();
        _anyTangent(_up, _tmp);
        _up.CrossInto(_tmp, _side);
        double a = _rand.NextDouble() * 2L * System.Math.PI;
        var o18_ = _want;
        o18_.SetFrom(_tmp);
        o18_.Scale(System.Math.Cos(a));
        o18_.AddScaled(_side, System.Math.Sin(a));
        var o19_ = _tmp;
        o19_.SetFrom(Spot);
        o19_.Sub(b.Position);
        if (_tmp.Length > 1.2)
        {
            var o20_ = _want;
            o20_.SetFrom(_tmp);
            o20_.AddScaled(_up, -_tmp.Dot(_up));
            o20_.Normalize();
        }
        b.Heading.SetFrom(_want);
        b._hopFrom.SetFrom(b.Position);
        var o21_ = b._hopTo;
        o21_.SetFrom(b.Position);
        o21_.AddScaled(_want, 0.05 + 0.1 * _rand.NextDouble());
        _projectToGround(b._hopTo, g);
        b.GroundR = b._hopTo.Length;
        b.Hop = 0.0;
    }

    public void _place(FlockBird b, Vector3 around, double radius)
    {
        var o22_ = _up;
        o22_.SetFrom(around);
        o22_.Normalize();
        _anyTangent(_up, _tmp);
        _up.CrossInto(_tmp, _side);
        var o23_ = b.Position;
        o23_.SetFrom(around);
        o23_.AddScaled(_tmp, b.Offset.X * radius);
        o23_.AddScaled(_side, b.Offset.Z * radius);
        b.GroundR = b.Position.Length;
        // se corrige al primer saltito
        b.OnGround = true;
        b.Velocity.SetZero();
        b.TakeoffIn = -1.0;
        b.Hop = -1.0;
        b.Heading.SetFrom(_tmp);
    }

    public static void _projectToGround(Vector3 p, AnimalGround g)
    {
        double len = p.Length;
        if (len <= 0L)
        {
            return;
        }
        p.Scale(1L / len);
        double r = g.FloorRadius(p);
        p.Scale((double.IsFinite(r) && r > 0L) ? r : len);
    }

    public void _bezier(double u, Vector3 @out)
    {
        double v = 1L - u;
        var o24_ = @out;
        o24_.SetFrom(_p0);
        o24_.Scale(v * v * v);
        o24_.AddScaled(_p1, 3L * v * v * u);
        o24_.AddScaled(_p2, 3L * v * u * u);
        o24_.AddScaled(_p3, u * u * u);
    }

    public static void _anyTangent(Vector3 up, Vector3 @out)
    {
        up.CrossInto((System.Math.Abs(up.X) < 0.9) ? _xAxis : _zAxis, @out);
        @out.Normalize();
    }
}
