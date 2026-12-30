// Traducido de features/weather/domain/leaf_drift.dart.
#nullable disable
namespace Worldloom.Features.Weather.Domain;


/// <summary>
/// Lo que las hojas preguntan al mundo (`clima.md` §11.6): el suelo, el
/// agua y su corriente. El juego lo implementa con el planeta; las
/// pruebas, con un suelo plano.
/// </summary>
public interface LeafWorld
{

    /// <summary>Radio de lo primero sólido o del agua en la dirección [dir] (unitaria).</summary>
    double SurfaceRadius(Vector3 dir);

    /// <summary>Si en [dir] lo de arriba es agua (mar, lago o charco).</summary>
    bool IsWater(Vector3 dir);

    /// <summary>Corriente del agua en [p] (u/s, tangente); cero si no corre.</summary>
    Vector3 CurrentAt(Vector3 p);
}

/// <summary>Un árbol o arbusto del que se pueden soltar hojas.</summary>
public partial class LeafSource
{
    public readonly Vector3 Base;
    public readonly Vector3 Up;
    public readonly double Height;
    public readonly bool Bush;

    public LeafSource(Vector3 @base, Vector3 up, double height, bool bush = false)
    {
        this.Base = @base;
        this.Up = up;
        this.Height = height;
        this.Bush = bush;
    }
}

public sealed partial class LeafMode : DartEnum
{
    public static readonly LeafMode Off = new("off", 0);
    public static readonly LeafMode Air = new("air", 1);
    public static readonly LeafMode Ground = new("ground", 2);
    public static readonly LeafMode Water = new("water", 3);

    public static readonly DartList<LeafMode> Values = DartList<LeafMode>.Unmodifiable(new LeafMode[] { Off, Air, Ground, Water });

    private LeafMode(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>Una hoja o brizna del pool.</summary>
public partial class Leaf
{
    public readonly Vector3 Pos = new Vector3(default(Vector3.CtorZero));
    public readonly Vector3 Vel = new Vector3(default(Vector3.CtorZero));
    public LeafMode Mode = LeafMode.Off;
    /// <summary>Brizna de pasto (vive poco y no se queda en el suelo).</summary>
    public bool Grass = false;
    /// <summary>
    /// Edad en el modo actual (s), vida total que le toca en el suelo o el
    /// agua (s) y su fase propia (0..1).
    /// </summary>
    public double Age = 0.0;
    /// <summary>
    /// Edad en el modo actual (s), vida total que le toca en el suelo o el
    /// agua (s) y su fase propia (0..1).
    /// </summary>
    public double Life = 0.0;
    /// <summary>
    /// Edad en el modo actual (s), vida total que le toca en el suelo o el
    /// agua (s) y su fase propia (0..1).
    /// </summary>
    public double Seed = 0.0;
    /// <summary>Giro: ángulo (rad) y su eje (unitario).</summary>
    public double Spin = 0.0;
    /// <summary>Giro: ángulo (rad) y su eje (unitario).</summary>
    public double SpinRate = 0.0;
    public readonly Vector3 Axis = Vector3.Create(0.0, 1.0, 0.0);
    /// <summary>Color: 0 verde, 1 amarillo, 2 naranja.</summary>
    public long Tint = 0;
    /// <summary>Se está yendo antes de tiempo (pasó el tope de quietas).</summary>
    public bool Leaving = false;
    /// <summary>
    /// Cuánto la lleva el viento y cuánto cae, propios de cada hoja
    /// (pesada o liviana): así se separan en el aire y nunca vuelan en
    /// bandada (§11.6.1).
    /// </summary>
    public double Drag = 1.0;
    /// <summary>
    /// Cuánto la lleva el viento y cuánto cae, propios de cada hoja
    /// (pesada o liviana): así se separan en el aire y nunca vuelan en
    /// bandada (§11.6.1).
    /// </summary>
    public double Sink = 1.0;
    /// <summary>Radio del suelo medido la última vez (para no muestrear cada cuadro).</summary>
    public double Ground = 0.0;
    public long CheckIn = 0;

    /// <summary>Opacidad (0..1): entra, se queda y se desvanece.</summary>
    public double Alpha
    {
        get
        {
            switch (Mode)
            {
                case var c1_ when c1_ == LeafMode.Off:
                    return 0.0;
                case var c2_ when c2_ == LeafMode.Air:
                    double enter = D.Clamp((double)(Age / 0.4), 0.0, 1.0);
                    if (!Grass)
                    {
                        return enter;
                    }
                    return enter * (1L - D.Clamp((double)(Age - (Life - 1L)), 0.0, 1.0));
                case var c3_ when c3_ == LeafMode.Ground:
                case var c4_ when c4_ == LeafMode.Water:
                    return D.Clamp((double)((Life - Age) / (Leaving ? 2L : 6L)), 0.0, 1.0);
                default: throw new DartStateError("switch");
            }
        }
    }
}

/// <summary>
/// Hojas que se sueltan de los árboles cercanos y vuelan con el viento del
/// clima, más briznas de pasto con las ráfagas (`clima.md` §11.6). Caen y
/// se quedan en el suelo unos minutos; en el agua flotan, se mecen y las
/// lleva la corriente. Un pool fijo: nada se crea ni se borra mientras se
/// juega. Es adorno: no se guarda ni viaja en el coop.
/// </summary>
public partial class LeafDrift
{
    /// <summary>
    /// Caída en el aire quieto (u/s) y el vaivén de lado (frecuencia fija:
    /// con viento crece la amplitud, nunca la frecuencia; §11.3.1).
    /// </summary>
    public const double Fall = 0.085;
    /// <summary>
    /// Caída en el aire quieto (u/s) y el vaivén de lado (frecuencia fija:
    /// con viento crece la amplitud, nunca la frecuencia; §11.3.1).
    /// </summary>
    public const double FlutterHz = 0.9;
    /// <summary>
    /// Caída en el aire quieto (u/s) y el vaivén de lado (frecuencia fija:
    /// con viento crece la amplitud, nunca la frecuencia; §11.3.1).
    /// </summary>
    public const double FlutterAmp = 0.035;
    /// <summary>Lo que duran quietas en el suelo y flotando (s).</summary>
    public static readonly (double, double) GroundLife = (150.0, 260.0);
    /// <summary>Lo que duran quietas en el suelo y flotando (s).</summary>
    public static readonly (double, double) WaterLife = (120.0, 200.0);
    /// <summary>Brizna: vida en el aire (s).</summary>
    public static readonly (double, double) GrassLife = (2.5, 4.5);
    /// <summary>Cada cuántos cuadros una hoja en el aire mide el suelo.</summary>
    public const long CheckEvery = 6;
    /// <summary>Con ráfaga fuerte una hoja del suelo puede volver a volar.</summary>
    public const double LiftGust = 0.55;
    /// <summary>Tamaño del pool.</summary>
    public readonly long Capacity;
    /// <summary>Cuántas pueden estar vivas (calidad Baja: menos).</summary>
    public long MaxActive = 128;
    /// <summary>Tope de hojas quietas (suelo o agua): de ahí, la más vieja se va.</summary>
    public long MaxResting = 56;
    /// <summary>
    /// Tope de hojas y de briznas en el aire a la vez: con tormenta vuelan
    /// unas cuantas sueltas, nunca una nube (§11.6.1).
    /// </summary>
    public long MaxAir = 28;
    /// <summary>
    /// Tope de hojas y de briznas en el aire a la vez: con tormenta vuelan
    /// unas cuantas sueltas, nunca una nube (§11.6.1).
    /// </summary>
    public long MaxBlades = 8;
    public readonly DartList<Leaf> Leaves = new DartList<Leaf>();
    public readonly DartRandom _rng;
    public double _leafDebt = 0.0;
    public double _grassDebt = 0.0;
    public long _next = 0;
    public long _inAir = 0;
    public long _bladesInAir = 0;

    public LeafDrift(long capacity = 128, long seed = 7)
    {
        this.Capacity = capacity;
        this._rng = new DartRandom(seed);
        for (long i = 0; i < Capacity; i++)
        {
            Leaves.Add(new Leaf());
        }
    }

    /// <summary>
    /// Hojas por segundo entre todos los árboles cercanos: casi nada en
    /// calma, muchas con ráfaga y tormenta.
    /// Crece despacio y se satura: con tormenta, ~4,5 por segundo.
    /// </summary>
    public static double LeafRate(double @base, double gust)
    {
        return 0.25 + 1.2 * @base * @base + 3L * gust;
    }

    /// <summary>Briznas por segundo con la ráfaga (ninguna sin ráfaga).</summary>
    public static double GrassRate(double gust)
    {
        return (gust < 0.25) ? 0.0 : 4L * (gust - 0.25);
    }

    /// <summary>Rapidez del viento que lleva a una hoja (u/s).</summary>
    public static double WindSpeed(double @base, double gust)
    {
        return 0.06 + 0.3 * @base + 0.55 * gust;
    }

    public long Active
    {
        get => Leaves.Where((Leaf l) => l.Mode != LeafMode.Off).Length;
    }

    /// <summary>Hojas (no briznas) en el aire.</summary>
    public long Airborne
    {
        get => Leaves.Where((Leaf l) => (l.Mode == LeafMode.Air) && (!l.Grass)).Length;
    }

    /// <summary>Briznas en el aire.</summary>
    public long Blades
    {
        get => Leaves.Where((Leaf l) => (l.Mode == LeafMode.Air) && l.Grass).Length;
    }

    /// <summary>Quietas en el suelo o el agua que no se están yendo por el tope.</summary>
    public long Resting
    {
        get => Leaves.Where((Leaf l) => ((l.Mode == LeafMode.Ground) || (l.Mode == LeafMode.Water)) && (!l.Leaving)).Length;
    }

    /// <summary>
    /// Avanza [dt]. [camera]: dónde mirar; [sources] árboles cercanos;
    /// [wind] el viento donde está la cámara y [gustAt] la ráfaga en un
    /// punto; [seed] la del mundo.
    /// </summary>
    public void Update(double dt, Vector3 camera, LeafWorld world, DartList<LeafSource> sources, WindSample wind, System.Func<Vector3, double> gustAt, double range = 9.0)
    {
        if (dt <= 0L)
        {
            return;
        }
        dt = System.Math.Min(dt, 0.1);
        _spawn(dt, camera, world, sources, wind);
        var dir = WindField.Direction;
        long restingNow = 0;
        long air = 0;
        long blades = 0;
        Leaf oldestRest = default;
        foreach (var l in Leaves)
        {
            if (l.Mode == LeafMode.Off)
            {
                continue;
            }
            l.Age += dt;
            if (l.Pos.DistanceToSquared(camera) > range * range * 2.25)
            {
                l.Mode = LeafMode.Off;
                continue;
            }
            switch (l.Mode)
            {
                case var c5_ when c5_ == LeafMode.Air:
                    _air(l, dt, world, dir, wind, gustAt);
                    break;
                case var c6_ when c6_ == LeafMode.Ground:
                    _ground(l, dt, wind, gustAt);
                    break;
                case var c7_ when c7_ == LeafMode.Water:
                    _water(l, dt, world, dir, wind);
                    break;
                case var c8_ when c8_ == LeafMode.Off:
                    break;
                default: throw new DartStateError("switch");
            }
            if (l.Mode == LeafMode.Air)
            {
                if (l.Grass)
                {
                    blades++;
                }
                else
                {
                    air++;
                }
            }
            if (((l.Mode == LeafMode.Ground) || (l.Mode == LeafMode.Water)) && (!l.Leaving))
            {
                restingNow++;
                if ((oldestRest is null) || l.Age > oldestRest.Age)
                {
                    oldestRest = l;
                }
            }
        }
        _inAir = air;
        _bladesInAir = blades;
        // Tope de quietas: la más vieja se va en 2 s (una por cuadro alcanza:
        // caen pocas por segundo).
        if (restingNow > MaxResting && (oldestRest is not null))
        {
            oldestRest.Leaving = true;
            oldestRest.Life = System.Math.Min(oldestRest.Life, oldestRest.Age + 2L);
        }
    }

    public void _spawn(double dt, Vector3 camera, LeafWorld world, DartList<LeafSource> sources, WindSample wind)
    {
        if (sources.IsNotEmpty)
        {
            _leafDebt += dt * LeafRate(wind.Base, wind.Gust);
            while (_leafDebt >= 1L)
            {
                _leafDebt -= 1L;
                if (_inAir >= MaxAir)
                {
                    continue;
                }
                var s = sources[_rng.NextInt(sources.Length)];
                // Los arbustos sueltan menos.
                if (s.Bush && _rng.NextDouble() < 0.6)
                {
                    continue;
                }
                if (_leaf(s))
                {
                    _inAir++;
                }
            }
        }
        else
        {
            _leafDebt = 0.0;
        }
        _grassDebt += dt * GrassRate(wind.Gust);
        while (_grassDebt >= 1L)
        {
            _grassDebt -= 1L;
            if (_bladesInAir >= MaxBlades)
            {
                continue;
            }
            if (_blade(camera, world))
            {
                _bladesInAir++;
            }
        }
    }

    public Leaf _take()
    {
        long alive = Active;
        if (alive >= MaxActive)
        {
            return null;
        }
        for (long k = 0; k < Capacity; k++)
        {
            var l = Leaves[_next];
            _next = D.Mod((_next + 1), Capacity);
            if (l.Mode == LeafMode.Off)
            {
                return l;
            }
        }
        return null;
    }

    public bool _leaf(LeafSource s)
    {
        var l = _take();
        if (l is null)
        {
            return false;
        }
        var t1 = _tangent(s.Up);
        var t2 = s.Up.Cross(t1);
        t2.Normalize();
        double a = _rng.NextDouble() * 2L * System.Math.PI;
        double r = s.Height * (s.Bush ? 0.35 : 0.28) * System.Math.Sqrt(_rng.NextDouble());
        var o9_ = l.Pos;
        o9_.SetFrom(s.Base);
        o9_.AddScaled(s.Up, s.Height * (s.Bush ? 0.5 : 0.55 + 0.4 * _rng.NextDouble()));
        o9_.AddScaled(t1, System.Math.Cos(a) * r);
        o9_.AddScaled(t2, System.Math.Sin(a) * r);
        l.Vel.SetZero();
        _start(l, grass: false);
        return true;
    }

    public bool _blade(Vector3 camera, LeafWorld world)
    {
        var l = _take();
        if (l is null)
        {
            return false;
        }
        var up = camera.Normalized();
        var dir = WindField.Direction - (up * WindField.Direction.Dot(up));
        if (dir.Length2 < 1e-8)
        {
            return false;
        }
        dir.Normalize();
        var side = up.Cross(dir);
        side.Normalize();
        // Del lado de donde viene el viento: pasan por delante.
        var p = camera + (dir * ((-1.5) - 2.5 * _rng.NextDouble())) + (side * ((_rng.NextDouble() - 0.5) * 5L));
        var d = p.Normalized();
        if (world.IsWater(d))
        {
            return false;
        }
        l.Pos.SetFrom(d * (world.SurfaceRadius(d) + 0.01));
        var o10_ = l.Vel;
        o10_.SetFrom(up);
        o10_.Scale(0.08 + 0.08 * _rng.NextDouble());
        _start(l, grass: true);
        l.Life = GrassLife.Item1 + (GrassLife.Item2 - GrassLife.Item1) * _rng.NextDouble();
        return true;
    }

    public void _start(Leaf l, bool grass)
    {
        var o11_ = l;
        o11_.Mode = LeafMode.Air;
        o11_.Grass = grass;
        o11_.Age = 0.0;
        o11_.Life = 0.0;
        o11_.Seed = _rng.NextDouble();
        o11_.Spin = _rng.NextDouble() * 2L * System.Math.PI;
        o11_.SpinRate = (grass ? (double)(5L) : (double)(2.5)) * (0.5 + _rng.NextDouble()) * (_rng.NextBool() ? 1L : -1L);
        o11_.Tint = grass ? 0L : ((_rng.NextDouble() < 0.72) ? 0L : (_rng.NextBool() ? 1L : 2L));
        o11_.Ground = 0.0;
        o11_.Leaving = false;
        o11_.CheckIn = _rng.NextInt(CheckEvery);
        o11_.Drag = 0.5 + 0.7 * _rng.NextDouble();
        o11_.Sink = 0.7 + 0.7 * _rng.NextDouble();
        var o12_ = l.Axis;
        o12_.SetValues(_rng.NextDouble() - 0.5, _rng.NextDouble() - 0.5, _rng.NextDouble() - 0.5);
        o12_.Normalize();
    }

    public void _air(Leaf l, double dt, LeafWorld world, Vector3 dir, WindSample wind, System.Func<Vector3, double> gustAt)
    {
        var up = l.Pos.Normalized();
        double g = gustAt(l.Pos);
        var w = dir - (up * dir.Dot(up));
        if (w.Length2 > 1e-8)
        {
            w.Normalize();
        }
        double speed = WindSpeed(wind.Base, g) * l.Drag;
        var side = up.Cross(w);
        // Vaivén de hoja: de lado y un poco arriba-abajo, a frecuencia fija.
        double ph = 2L * System.Math.PI * (FlutterHz * l.Age + l.Seed);
        double amp = FlutterAmp * (1L + 1.5 * g + wind.Base);
        var target = (w * speed) + (side * (System.Math.Sin(ph) * amp)) + (up * ((-(l.Grass ? Fall * 0.6 : Fall)) * l.Sink * (0.75 + 0.5 * System.Math.Cos(ph)) + ((0.035 * g) / l.Sink)));
        // Se acerca a lo que pide el aire (las briznas, más rápido).
        double k = 1L - System.Math.Exp((-dt) * (l.Grass ? 3.0 : 1.6));
        l.Vel.AddScaled(target - l.Vel, k);
        l.Pos.AddScaled(l.Vel, dt);
        l.Spin += l.SpinRate * (1L + g) * dt;
        if (l.Grass && l.Age > l.Life)
        {
            l.Mode = LeafMode.Off;
            return;
        }
        // El suelo se mide cada pocos cuadros (es lo caro).
        if ((--l.CheckIn) <= 0 || (l.Ground == 0))
        {
            l.CheckIn = CheckEvery;
            l.Ground = world.SurfaceRadius(up);
        }
        if (l.Pos.Length > l.Ground + 0.004)
        {
            return;
        }
        // Tocó: agua o suelo.
        var d = l.Pos.Normalized();
        double surface = world.SurfaceRadius(d);
        if (world.IsWater(d))
        {
            l.Pos.SetFrom(d * surface);
            var o13_ = l;
            o13_.Mode = LeafMode.Water;
            o13_.Age = 0.0;
            o13_.Life = _between(WaterLife);
            l.Vel.SetZero();
        }
        else if (l.Grass)
        {
            l.Mode = LeafMode.Off;
        }
        else
        {
            l.Pos.SetFrom(d * (surface + 0.002));
            var o14_ = l;
            o14_.Mode = LeafMode.Ground;
            o14_.Age = 0.0;
            o14_.Life = _between(GroundLife);
            l.Vel.SetZero();
        }
    }

    public void _ground(Leaf l, double dt, WindSample wind, System.Func<Vector3, double> gustAt)
    {
        if (l.Age > l.Life)
        {
            l.Mode = LeafMode.Off;
            return;
        }
        // Una ráfaga fuerte la vuelve a levantar (pocas veces).
        if (wind.Gust > LiftGust * 0.8)
        {
            double g = gustAt(l.Pos);
            if (g > LiftGust && _inAir < MaxAir && _rng.NextDouble() < dt * 0.15 * g)
            {
                _inAir++;
                var o15_ = l.Vel;
                o15_.SetFrom(l.Pos.Normalized());
                o15_.Scale(0.1 + 0.1 * g);
                var o16_ = l;
                o16_.Mode = LeafMode.Air;
                o16_.Age = 0.5;
                o16_.Ground = 0.0;
            }
        }
    }

    public void _water(Leaf l, double dt, LeafWorld world, Vector3 dir, WindSample wind)
    {
        if (l.Age > l.Life)
        {
            l.Mode = LeafMode.Off;
            return;
        }
        var up = l.Pos.Normalized();
        // La lleva la corriente y un poco el viento; se mece a ritmo fijo.
        var cur = world.CurrentAt(l.Pos);
        var w = dir - (up * dir.Dot(up));
        var drift = cur + (w * (0.012 * (0.3 + wind.Base + wind.Gust)));
        l.Vel.AddScaled(drift - l.Vel, 1L - System.Math.Exp((-dt) * 0.8));
        l.Pos.AddScaled(l.Vel, dt);
        l.Spin += 0.25 * ((l.SpinRate > 0L) ? 1L : -1L) * dt;
        // Pegada a la superficie (se mide de a ratos: el agua es casi plana).
        if ((--l.CheckIn) <= 0 || (l.Ground == 0))
        {
            l.CheckIn = CheckEvery * 2;
            var d = l.Pos.Normalized();
            // Si la corriente la sacó a la orilla, queda en el suelo.
            if (!world.IsWater(d))
            {
                var o17_ = l;
                o17_.Mode = LeafMode.Ground;
                o17_.Age = 0.0;
                o17_.Life = _between(GroundLife);
                l.Pos.SetFrom(d * (world.SurfaceRadius(d) + 0.002));
                return;
            }
            l.Ground = world.SurfaceRadius(d);
        }
        // El mismo ritmo que todo lo que flota (`FloatRules.bobHz`), más
        // bajito: una hoja casi no tiene calado.
        double bob = 0.15 * FloatRules.BobHeight * System.Math.Sin(2L * System.Math.PI * (FloatRules.BobHz * l.Age + l.Seed));
        var o18_ = l.Pos;
        o18_.Normalize();
        o18_.Scale(l.Ground + 0.001 + bob);
    }

    public double _between((double, double) r)
    {
        return r.Item1 + (r.Item2 - r.Item1) * _rng.NextDouble();
    }

    public static Vector3 _tangent(Vector3 up)
    {
        var o19_ = up.Cross((System.Math.Abs(up.Y) < 0.9) ? Vector3.Create(0.0, 1.0, 0.0) : Vector3.Create(1.0, 0.0, 0.0));
        o19_.Normalize();
        return o19_;
    }
}
