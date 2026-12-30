// Traducido de features/wildlife/domain/insects.dart.
#nullable disable
namespace Worldloom.Features.Wildlife.Domain;


/// <summary>Una mariposa o una luciérnaga (`pesca_y_cocina.md` §13.2).</summary>
public partial class Insect
{
    public readonly Vector3 Position = new Vector3(default(Vector3.CtorZero));
    public readonly Vector3 Velocity = new Vector3(default(Vector3.CtorZero));
    /// <summary>Hacia dónde mira (tangente), para la mariposa posada.</summary>
    public readonly Vector3 Heading = Vector3.Create(1.0, 0.0, 0.0);
    /// <summary>
    /// Luciérnaga: punto del suelo donde nació y su otra tangente. Es una
    /// partícula: su lugar sale de una fórmula sobre ese punto, sin
    /// integrar velocidad ni consultar el suelo (§13.6).
    /// </summary>
    public readonly Vector3 Anchor = new Vector3(default(Vector3.CtorZero));
    /// <summary>
    /// Luciérnaga: punto del suelo donde nació y su otra tangente. Es una
    /// partícula: su lugar sale de una fórmula sobre ese punto, sin
    /// integrar velocidad ni consultar el suelo (§13.6).
    /// </summary>
    public readonly Vector3 Side = new Vector3(default(Vector3.CtorZero));
    public double Phase = 0.0;
    public double Seed = 0.0;
    public double Fade = 0.0;
    /// <summary>Alto buscado sobre el suelo (u) y radio del suelo debajo.</summary>
    public double Height = 0.5;
    /// <summary>Alto buscado sobre el suelo (u) y radio del suelo debajo.</summary>
    public double GroundR = 0.0;
    /// <summary>Mariposa: posada (s que le quedan, −1 volando) y aleteo (fase).</summary>
    public double RestFor = -1.0;
    /// <summary>Mariposa: posada (s que le quedan, −1 volando) y aleteo (fase).</summary>
    public double RestIn = 5.0;
    /// <summary>Mariposa: posada (s que le quedan, −1 volando) y aleteo (fase).</summary>
    public double Flap = 0.0;
    /// <summary>Luciérnaga: brillo de este cuadro (0–1).</summary>
    public double Glow = 0.0;
    /// <summary>Color (RGB hex) de las alas.</summary>
    public long Color = 0xffffff;
    public bool Alive = false;
    public bool Leaving = false;
    public double _groundT = 0.0;
}

/// <summary>
/// Las mariposas de día y las luciérnagas de noche alrededor del jugador
/// (§13.2). Son partículas: no se guardan ni se sincronizan. Nacen y se
/// van con fundido; solo viven a ≤ [range] u.
/// </summary>
public partial class Insects
{
    /// <summary>
    /// Luciérnagas: pocas y sueltas por un área amplia (pedido del dueño,
    /// 2026-12-13; antes 40 a ≤ 16 u). La luz de verdad la dan los
    /// enjambres (`lighting.md`, «Luz de verdad»); estas brillan solas.
    /// </summary>
    public const long MaxButterflies = 14;
    /// <summary>
    /// Luciérnagas: pocas y sueltas por un área amplia (pedido del dueño,
    /// 2026-12-13; antes 40 a ≤ 16 u). La luz de verdad la dan los
    /// enjambres (`lighting.md`, «Luz de verdad»); estas brillan solas.
    /// </summary>
    public const long MaxFireflies = 12;
    public const double ButterflyRange = 14.0;
    public const double FireflyRange = 22.0;
    /// <summary>Cuánto se alejan de donde nacieron (u).</summary>
    public const double FireflyRoam = 2.4;
    public static readonly DartList<long> _wings = DartList<long>.Unmodifiable(new long[] { 0xf2c94cL, 0xf2f0e8L, 0xe58a3aL, 0x7fb3e0L, 0xd27ab8L });
    public static readonly Vector3 _xAxis = Vector3.Create(1.0, 0.0, 0.0);
    public static readonly Vector3 _zAxis = Vector3.Create(0.0, 0.0, 1.0);
    public readonly DartRandom _rand;
    public readonly DartList<Insect> Butterflies = DartList<Insect>.Generate(MaxButterflies, (long _1) => new Insect());
    public readonly DartList<Insect> Fireflies = DartList<Insect>.Generate(MaxFireflies, (long _1) => new Insect());
    public double _clock = 0.0;
    public double _spawnT = 0.0;
    public readonly Vector3 _up = new Vector3(default(Vector3.CtorZero));
    public readonly Vector3 _tmp = new Vector3(default(Vector3.CtorZero));
    public readonly Vector3 _want = new Vector3(default(Vector3.CtorZero));
    public readonly Vector3 _side = new Vector3(default(Vector3.CtorZero));

    public Insects(long seed)
    {
        this._rand = new DartRandom(seed);
    }

    /// <summary>
    /// Cuántas de cada una quiere la hora: de día mariposas, de noche
    /// luciérnagas, con fundido entre medio.
    /// </summary>
    public static double ButterflyShare(double night)
    {
        return 1L - _smooth(0.3, 0.5, night);
    }

    public static double FireflyShare(double night)
    {
        return _smooth(0.4, 0.7, night);
    }

    /// <summary>
    /// [spawnAt]: un punto del suelo a la distancia y dirección pedidas
    /// donde puede vivir una mariposa (`butterfly` true) o una luciérnaga,
    /// o null.
    /// </summary>
    public void Step(double dt, Vector3 player, double night, AnimalGround g, System.Func<Vector3, double, double, bool, Vector3> spawnAt)
    {
        _clock += dt;
        long wantB = D.Round((MaxButterflies * ButterflyShare(night)));
        long wantF = D.Round((MaxFireflies * FireflyShare(night)));
        // Nacen de a pocos (no todas de golpe).
        _spawnT -= dt;
        if (_spawnT <= 0L)
        {
            _spawnT = 0.25;
            _spawnOne(Butterflies, wantB, player, spawnAt, true);
            _spawnOne(Fireflies, wantF, player, spawnAt, false);
        }
        _cull(Butterflies, wantB, player, ButterflyRange);
        _cull(Fireflies, wantF, player, FireflyRange);
        foreach (var b in Butterflies)
        {
            if (b.Alive)
            {
                _stepButterfly(b, dt, player, g);
            }
        }
        foreach (var f in Fireflies)
        {
            if (f.Alive)
            {
                _stepFirefly(f, dt);
            }
        }
    }

    public void _spawnOne(DartList<Insect> list, long want, Vector3 player, System.Func<Vector3, double, double, bool, Vector3> spawnAt, bool bfly)
    {
        long alive = list.Where((Insect i) => i.Alive && (!i.Leaving)).Length;
        if (alive >= want)
        {
            return;
        }
        var slot = ((Insect)(object)list.Where((Insect i) => !i.Alive).FirstOrNull);
        if (slot is null)
        {
            return;
        }
        double range = bfly ? ButterflyRange : FireflyRange;
        var p = spawnAt(player, 3L + (range - 4L) * System.Math.Sqrt(_rand.NextDouble()), _rand.NextDouble() * 2L * System.Math.PI, bfly);
        if (p is null)
        {
            return;
        }
        slot.Alive = true;
        slot.Leaving = false;
        slot.Fade = 0.0;
        slot.Seed = _rand.NextDouble() * 100L;
        slot.Phase = _rand.NextDouble() * 10L;
        slot.Height = bfly ? 0.2 + 0.8 * _rand.NextDouble() : 0.1 + 1.1 * _rand.NextDouble();
        slot.RestFor = -1.0;
        slot.RestIn = 3L + 6L * _rand.NextDouble();
        slot.Color = _wings[_rand.NextInt(_wings.Length)];
        slot.GroundR = p.Length;
        var o1_ = slot.Position;
        o1_.SetFrom(p);
        o1_.Scale((p.Length + slot.Height) / p.Length);
        slot.Velocity.SetZero();
        if (!bfly)
        {
            slot.Anchor.SetFrom(p);
            var o2_ = _up;
            o2_.SetFrom(p);
            o2_.Normalize();
            _anyTangent(_up, slot.Heading);
            _up.CrossInto(slot.Heading, slot.Side);
        }
    }

    public void _cull(DartList<Insect> list, long want, Vector3 player, double range)
    {
        long alive = list.Where((Insect i) => i.Alive && (!i.Leaving)).Length;
        foreach (var i in list)
        {
            if ((!i.Alive) || i.Leaving)
            {
                continue;
            }
            if (i.Position.DistanceTo(player) > range + 2L || alive > want)
            {
                i.Leaving = true;
                alive--;
            }
        }
    }

    public void _fadeStep(Insect i, double dt)
    {
        if (i.Leaving)
        {
            i.Fade -= dt / 1.0;
            if (i.Fade <= 0L)
            {
                i.Alive = false;
            }
        }
        else
        {
            i.Fade = System.Math.Min(1.0, i.Fade + (dt / 1.0));
        }
    }

    /// <summary>
    /// El suelo bajo la mariposa, a 1 Hz (cada consulta es ruido
    /// completo).
    /// </summary>
    public void _ground(Insect i, double dt, AnimalGround g)
    {
        i._groundT -= dt;
        if (i._groundT > 0L && i.GroundR > 0L)
        {
            return;
        }
        i._groundT = 1.0;
        var o3_ = _tmp;
        o3_.SetFrom(i.Position);
        o3_.Normalize();
        double r = g.FloorRadius(_tmp);
        if (double.IsFinite(r) && r > 0L)
        {
            i.GroundR = r;
        }
    }

    /// <summary>
    /// Revolotea en curvas con ruido; a ratos se posa y abre y cierra las
    /// alas despacio; si pasas muy cerca, se aparta.
    /// </summary>
    public void _stepButterfly(Insect b, double dt, Vector3 player, AnimalGround g)
    {
        _fadeStep(b, dt);
        _ground(b, dt, g);
        var o4_ = _up;
        o4_.SetFrom(b.Position);
        o4_.Normalize();
        double dp = b.Position.DistanceTo(player);
        if (b.RestFor >= 0L)
        {
            b.RestFor -= dt;
            b.Flap += dt * 0.5;
            if (b.RestFor < 0L || dp < 0.8)
            {
                b.RestFor = -1.0;
                b.RestIn = 3L + 6L * _rand.NextDouble();
                b.Velocity.SetFrom(_up);
            }
            return;
        }
        b.RestIn -= dt;
        double t = _clock + b.Phase;
        // Rumbo con ruido: suma de senos por mariposa, en el plano del suelo.
        _anyTangent(_up, _tmp);
        _up.CrossInto(_tmp, _side);
        double a = System.Math.Sin(t * 0.7 + b.Seed) * 2.2 + System.Math.Sin(t * 1.9 + b.Seed * 3L);
        var o5_ = _want;
        o5_.SetFrom(_tmp);
        o5_.Scale(System.Math.Cos(a));
        o5_.AddScaled(_side, System.Math.Sin(a));
        o5_.Scale(0.6);
        // Alto: sube y baja en saltos cortos; al posarse baja al suelo.
        bool landing = b.RestIn <= 0L;
        double targetH = landing ? 0.0 : b.Height + 0.15 * System.Math.Sin(t * 5L + b.Seed);
        double h = b.Position.Length - b.GroundR;
        _want.AddScaled(_up, (targetH - h) * (landing ? 1.5 : 2.5));
        if (dp < 0.8)
        {
            // Se aparta hacia arriba y lejos.
            var o6_ = _tmp;
            o6_.SetFrom(b.Position);
            o6_.Sub(player);
            o6_.Normalize();
            var o7_ = _want;
            o7_.AddScaled(_tmp, 1.5);
            o7_.AddScaled(_up, 0.8);
        }
        double k = 1L - System.Math.Exp((-4L) * dt);
        b.Velocity.AddScaled(D.Also(_want, o8_ => { o8_.Sub(b.Velocity); }), k);
        b.Position.AddScaled(b.Velocity, dt);
        // Bate rápido (con sacudidas que suben y bajan el cuerpo).
        b.Flap += dt * 11L;
        _tmp.SetFrom(b.Velocity);
        _tmp.AddScaled(_up, -_tmp.Dot(_up));
        if (_tmp.Length2 > 1e-8)
        {
            b.Heading.SetFrom(_tmp.Normalized());
        }
        if (landing && h < 0.02)
        {
            b.RestFor = 2L + 3L * _rand.NextDouble();
            b.Velocity.SetZero();
            b.Position.Scale((b.GroundR + 0.005) / b.Position.Length);
        }
        if (b.Position.Length < b.GroundR)
        {
            b.Position.Scale((b.GroundR + 0.005) / b.Position.Length);
        }
    }

    /// <summary>
    /// Flota lento a poca altura y parpadea: deriva en curvas suaves
    /// (≤ [fireflyRoam] u) alrededor de donde nació, sin lógica propia.
    /// </summary>
    public void _stepFirefly(Insect f, double dt)
    {
        _fadeStep(f, dt);
        double t = _clock + f.Phase;
        double a = (System.Math.Sin(t * 0.17 + f.Seed) * 0.7 + System.Math.Sin(t * 0.41 + f.Seed * 3L) * 0.3) * FireflyRoam;
        double b = (System.Math.Sin(t * 0.21 + f.Seed * 2L) * 0.7 + System.Math.Sin(t * 0.37 + f.Seed * 5L) * 0.3) * FireflyRoam;
        double h = f.Height + 0.2 * System.Math.Sin(t * 0.8 + f.Seed);
        var p = f.Position;
        p.SetFrom(f.Anchor);
        p.AddScaled(f.Heading, a);
        p.AddScaled(f.Side, b);
        p.Scale((f.GroundR + h) / p.Length);
        // Parpadeo: un pulso cada 1–3 s, con ratos largos apagada.
        double period = 1L + 2L * (D.Mod((f.Seed * 7.3), 1L));
        double pulse = System.Math.Max(0.0, System.Math.Sin((t * 2L * System.Math.PI) / period));
        double on = _smooth(-0.6, -0.2, System.Math.Sin(t * 0.21 + f.Seed * 5L));
        f.Glow = pulse * pulse * pulse * on;
    }

    public static void _anyTangent(Vector3 up, Vector3 @out)
    {
        up.CrossInto((System.Math.Abs(up.X) < 0.9) ? _xAxis : _zAxis, @out);
        @out.Normalize();
    }

    public static double _smooth(double a, double b, double x)
    {
        double t = D.Clamp((double)((x - a) / (b - a)), 0.0, 1.0);
        return t * t * (3L - 2L * t);
    }
}
