// Traducido de features/fishing/domain/fishing_line.dart.
#nullable disable
namespace Worldloom.Features.Fishing.Domain;


/// <summary>
/// El sedal como cuerda (`pesca_y_cocina.md` §4.2.14, TABLERO 15): una
/// cadena de puntos con peso (Verlet, a paso fijo) atada a la punta de la
/// caña y al corcho. Flojo cuelga con su curva y la punta que toca el agua
/// flota encima; tenso se pone recto y, cerca del tope, vibra.
///
/// Desde la pesca v3 (§4.2.15) la curva sale de la gravedad: una sola
/// parábola entre la punta y el corcho, cuya flecha da el hilo que sobra
/// (con tope). El carrete recoge el sobrante y el viento apenas la mece.
/// La cadena Verlet queda solo para `--sedal-viejo` (las fotos de antes).
/// </summary>
public partial class FishingLine
{
    /// <summary>Paso fijo de la física (nunca atado al cuadro).</summary>
    public const double Step = 0.008333333333333333;
    /// <summary>Gravedad en u/s²: la cuerda es liviana y el viento la frena.</summary>
    public const double Gravity = 2.6;
    /// <summary>Frenado por el aire (por paso) de la cadena de antes.</summary>
    public const double Drag = 0.04;
    /// <summary>
    /// Solo fotos (`--sedal-viejo`): el sedal de antes de la pesca v3 (la
    /// cadena Verlet que se columpiaba), para comparar.
    /// </summary>
    public static bool Legacy = false;
    /// <summary>
    /// Rapidez (1/s) con que lo que flota sigue a las olas: la mitad del
    /// vaivén de una ola de ~2 s.
    /// </summary>
    public const double WaveFollow = 2.0;
    /// <summary>
    /// Cuánto más larga que la distancia es la cuerda floja (tenso 0) y
    /// tensa (tenso 1).
    /// </summary>
    public const double SlackLoose = 0.1;
    /// <summary>
    /// Cuánto más larga que la distancia es la cuerda floja (tenso 0) y
    /// tensa (tenso 1).
    /// </summary>
    public const double SlackTight = 0.002;
    /// <summary>Desde qué tensión vibra, y cuánto a tope (u).</summary>
    public const double Hum = 0.75;
    /// <summary>Desde qué tensión vibra, y cuánto a tope (u).</summary>
    public const double HumAmp = 0.006;
    /// <summary>Vueltas del resolvedor de largos por paso.</summary>
    public const long Iterations = 8;
    /// <summary>Lo que flota sobre el agua (u): se ve entera, sin hundirse a ratos.</summary>
    public const double Lift = 0.004;
    /// <summary>
    /// La flecha (cuánto baja el medio bajo la recta) tiene tope: 8 % de la
    /// distancia y nunca más de 0,6 u. En reposo, el carrete la deja en
    /// [sagRest] de ese tope.
    /// </summary>
    public const double SagFrac = 0.08;
    /// <summary>
    /// La flecha (cuánto baja el medio bajo la recta) tiene tope: 8 % de la
    /// distancia y nunca más de 0,6 u. En reposo, el carrete la deja en
    /// [sagRest] de ese tope.
    /// </summary>
    public const double SagMax = 0.6;
    /// <summary>
    /// La flecha (cuánto baja el medio bajo la recta) tiene tope: 8 % de la
    /// distancia y nunca más de 0,6 u. En reposo, el carrete la deja en
    /// [sagRest] de ese tope.
    /// </summary>
    public const double SagRest = 0.6;
    /// <summary>Lo más que sobra de hilo: 10 % de la distancia.</summary>
    public const double SlackMaxFrac = 0.1;
    /// <summary>El carrete recoge lo que sobra de más con algo de freno (1/s).</summary>
    public const double Reel = 1.2;
    /// <summary>
    /// El viento: lo más que corre de lado el medio del sedal (u, a fuerza 1
    /// y flojo del todo), con qué rapidez lo sigue (1/s) y el vaivén lento
    /// (s por vaivén, y cuánto de la corrida va y viene).
    /// </summary>
    public const double WindMax = 0.08;
    /// <summary>
    /// El viento: lo más que corre de lado el medio del sedal (u, a fuerza 1
    /// y flojo del todo), con qué rapidez lo sigue (1/s) y el vaivén lento
    /// (s por vaivén, y cuánto de la corrida va y viene).
    /// </summary>
    public const double WindFollow = 0.8;
    /// <summary>
    /// El viento: lo más que corre de lado el medio del sedal (u, a fuerza 1
    /// y flojo del todo), con qué rapidez lo sigue (1/s) y el vaivén lento
    /// (s por vaivén, y cuánto de la corrida va y viene).
    /// </summary>
    public const double WindPeriod = 2.4;
    /// <summary>
    /// El viento: lo más que corre de lado el medio del sedal (u, a fuerza 1
    /// y flojo del todo), con qué rapidez lo sigue (1/s) y el vaivén lento
    /// (s por vaivén, y cuánto de la corrida va y viene).
    /// </summary>
    public const double WindSway = 0.3;
    /// <summary>Tramos de la cuerda.</summary>
    public readonly long Segments;
    public readonly DartList<Vector3> Points = new DartList<Vector3>();
    public readonly DartList<Vector3> _prev = new DartList<Vector3>();
    public readonly DartList<double> _floor = new DartList<double>();
    public readonly DartList<double> _floorS = new DartList<double>();
    public double _acc = 0.0;
    public double _hum = 0.0;
    public double _clock = 0.0;
    public double _slack = DartDouble.Nan;
    public double _lastD = 0.0;
    public double _windNow = 0.0;
    public double _t = 0.0;
    public readonly Vector3 _c = new Vector3(default(Vector3.CtorZero));
    public readonly Vector3 _down = new Vector3(default(Vector3.CtorZero));
    public readonly Vector3 _sideV = new Vector3(default(Vector3.CtorZero));

    public FishingLine(long segments = 24)
    {
        this.Segments = segments;
    }

    /// <summary>El largo de reposo de un tramo para [len] de punta a corcho.</summary>
    public static double RestOf(double len, double taut, long segments)
    {
        double t = D.Clamp((double)taut, 0.0, 1.0);
        double slack = SlackTight + (SlackLoose - SlackTight) * (1L - t) * (1L - t);
        return (len * (1L + slack)) / segments;
    }

    /// <summary>Pone la cuerda recta de [from] a [to] (al lanzar o al empezar).</summary>
    public void Reset(Vector3 from, Vector3 to)
    {
        Points.Clear();
        _prev.Clear();
        for (long i = 0; i <= Segments; i++)
        {
            double t = (double)i / Segments;
            var p = (from * (1L - t)) + (to * t);
            Points.Add(p);
            _prev.Add(p.Clone());
        }
        _floorS.Clear();
        _slack = DartDouble.Nan;
        _windNow = 0.0;
        _acc = 0.0;
    }

    /// <summary>
    /// Avanza [dt] segundos con los extremos en [from] (punta) y [to]
    /// (corcho). [up] es el arriba local; [surfaceAt] da el radio del agua
    /// (o del suelo) en una dirección: la cuerda no se hunde, flota sobre
    /// las olas de verdad (con el radio del corcho para todo, el agua que
    /// sube la tapaba a pedazos y se veía quebrada). Se mira una vez por
    /// punto y cuadro. [taut] 0..1, [clock] para la vibración.
    ///
    /// [wind]: hacia dónde sopla × su fuerza 0..1 (null: calma). Corre de
    /// lado el medio, a lo sumo [windMax] × (1 − tenso)², lento.
    /// [strain]: la tensión del minijuego 0..1, de la que sale la vibración
    /// (null: la da [taut], como antes).
    /// </summary>
    public void Update(double dt, Vector3 from, Vector3 to, Vector3 up, System.Func<Vector3, double> surfaceAt, double taut, double clock, Vector3 wind = null, double? strain = default)
    {
        if (Points.Length != (Segments + 1))
        {
            Reset(from, to);
        }
        while (_floor.Length < Points.Length)
        {
            _floor.Add(0.0);
        }
        for (long i = 1; i < Segments; i++)
        {
            _floor[i] = surfaceAt(Points[i].Normalized());
        }
        _floor[0] = _floor[1];
        _floor[Segments] = _floor[Segments - 1];
        // El suelo facetado de la orilla, alisado (2 pasadas de 1-2-1): si no,
        // la cuerda tirada encima copiaba cada faceta y salía en zigzag.
        for (long pass = 0; pass < 2; pass++)
        {
            double before = _floor[0];
            for (long i = 1; i < Segments; i++)
            {
                double here = _floor[i];
                _floor[i] = (before + 2L * here + _floor[i + 1]) / 4L;
                before = here;
            }
        }
        // Las olas, con retraso ([waveFollow]): lo que flota se mece menos que
        // el agua (§4.2.15). Si no, el sedal copiaba cada ola de la bahía
        // mientras el corcho seguía quieto, y se veía demasiado vaivén.
        double kf = Legacy ? 1.0 : 1L - System.Math.Exp((-WaveFollow) * dt);
        while (_floorS.Length < Points.Length)
        {
            _floorS.Add(DartDouble.Nan);
        }
        for (long i = 1; i < Segments; i++)
        {
            double s2 = _floorS[i];
            _floorS[i] = double.IsNaN(s2) ? _floor[i] : s2 + (_floor[i] - s2) * kf;
            _floor[i] = _floorS[i] + Lift;
        }
        if (!Legacy)
        {
            _updateCurve(dt, from, to, up, taut, wind);
        }
        else
        {
            _updateVerlet(dt, from, to, up, taut);
        }
        double s = strain ?? taut;
        _hum = (s > Hum) ? (HumAmp * (s - Hum)) / (1L - Hum) : 0.0;
        _clock = clock;
    }

    /// <summary>La cadena de antes (0.5.4), solo con `--sedal-viejo`.</summary>
    public void _updateVerlet(double dt, Vector3 from, Vector3 to, Vector3 up, double taut)
    {
        double rest = RestOf(from.DistanceTo(to), taut, Segments);
        _acc = System.Math.Min(_acc + dt, 0.1);
        var g = up * ((-Gravity) * Step * Step);
        var tmp = new Vector3(default(Vector3.CtorZero));
        while (_acc >= Step)
        {
            _acc -= Step;
            for (long i = 1; i < Segments; i++)
            {
                var p = Points[i];
                var q = _prev[i];
                tmp.SetFrom(p);
                tmp.Sub(q);
                tmp.Scale(1L - Drag);
                q.SetFrom(p);
                p.Add(tmp);
                p.Add(g);
            }
            ((Vector3)(object)Points.First).SetFrom(from);
            ((Vector3)(object)Points.Last).SetFrom(to);
            for (long k = 0; k < Iterations; k++)
            {
                for (long i = 0; i < Segments; i++)
                {
                    var a = Points[i];
                    var b = Points[i + 1];
                    tmp.SetFrom(b);
                    tmp.Sub(a);
                    double d = tmp.Length;
                    if (d < 1e-9)
                    {
                        continue;
                    }
                    double diff = (d - rest) / d;
                    double wa = (i == 0) ? 0.0 : 0.5;
                    double wb = ((i + 1) == Segments) ? 0.0 : 0.5;
                    double s = wa + wb;
                    if (s == 0)
                    {
                        continue;
                    }
                    a.AddScaled(tmp, (diff * wa) / s);
                    b.AddScaled(tmp, ((-diff) * wb) / s);
                }
                if (taut > 0.9)
                {
                    double k2 = (taut - 0.9) * 2L;
                    for (long i = 1; i < Segments; i++)
                    {
                        double t = (double)i / Segments;
                        tmp.SetFrom(from);
                        tmp.Scale(1L - t);
                        tmp.AddScaled(to, t);
                        tmp.Sub(Points[i]);
                        Points[i].AddScaled(tmp, k2);
                    }
                }
            }
            for (long i = 1; i < Segments; i++)
            {
                var p = Points[i];
                double r = p.Length;
                if (r < _floor[i])
                {
                    p.Scale(_floor[i] / r);
                }
            }
        }
    }

    /// <summary>
    /// El hilo que sobra ahora (u): la distancia más esto es lo que hay
    /// afuera.
    /// </summary>
    public double Slack
    {
        get => double.IsNaN(_slack) ? 0.0 : _slack;
    }

    /// <summary>
    /// La flecha de [len] con [slack] de sobra (parábola: L ≈ d + 8f²/3d),
    /// con su tope.
    /// </summary>
    public static double SagOf(double len, double slack)
    {
        return System.Math.Min(System.Math.Sqrt(System.Math.Max(0.0, (3L * len * slack) / 8L)), System.Math.Min(SagFrac * len, SagMax));
    }

    public void _updateCurve(double dt, Vector3 from, Vector3 to, Vector3 up, double taut, Vector3 wind)
    {
        double d = from.DistanceTo(to);
        double loose = (1L - D.Clamp((double)taut, 0.0, 1.0)) * (1L - D.Clamp((double)taut, 0.0, 1.0));
        // Lo que el carrete quiere dejar: la flecha de reposo.
        double fRest = SagRest * System.Math.Min(SagFrac * d, SagMax);
        double want = (d < 1e-6) ? 0.0 : (8L * fRest * fRest) / (3L * d);
        if (double.IsNaN(_slack))
        {
            _slack = want;
            _lastD = d;
        }
        // Si el corcho se acerca, sobra hilo; si se aleja, se gasta lo que
        // sobraba. Y el carrete recoge el sobrante con freno.
        _slack = D.Clamp((double)(_slack + _lastD - d), 0.0, SlackMaxFrac * d);
        _lastD = d;
        _slack += (want - _slack) * (1L - System.Math.Exp((-Reel) * dt));
        // Tenso, la curva se endereza por más hilo que sobre (el pez que
        // tira lo estira): × (1 − tenso)².
        double f = SagOf(d, _slack) * loose;
        // Abajo, de través a la recta.
        var o1_ = _c;
        o1_.SetFrom(to);
        o1_.Sub(from);
        if (d > 1e-6)
        {
            _c.Scale(1L / d);
        }
        var o2_ = _down;
        o2_.SetFrom(up);
        o2_.Scale(-1.0);
        o2_.AddScaled(_c, up.Dot(_c));
        if (_down.Length2 > 1e-9)
        {
            _down.Normalize();
        }
        // El viento: de lado a la recta, lento y poco.
        var o3_ = _sideV;
        o3_.SetFrom(_c);
        o3_.CrossInto(up, _sideV);
        if (_sideV.Length2 > 1e-9)
        {
            _sideV.Normalize();
        }
        double target = (wind is null) ? 0.0 : wind.Dot(_sideV) * WindMax * loose;
        _windNow += (target - _windNow) * (1L - System.Math.Exp((-WindFollow) * dt));
        _t += dt;
        double lean = _windNow * (1L - WindSway + WindSway * System.Math.Sin((_t * 2L * System.Math.PI) / WindPeriod));
        for (long i = 1; i < Segments; i++)
        {
            double s = (double)i / Segments;
            double bow = 4L * s * (1L - s);
            var o4_ = Points[i];
            o4_.SetFrom(from);
            o4_.Scale(1L - s);
            o4_.AddScaled(to, s);
            o4_.AddScaled(_down, f * bow);
            o4_.AddScaled(_sideV, lean * bow);
            // Lo que toca el agua (o el suelo), encima.
            double r = Points[i].Length;
            if (r < _floor[i])
            {
                Points[i].Scale(_floor[i] / r);
            }
        }
        ((Vector3)(object)Points.First).SetFrom(from);
        ((Vector3)(object)Points.Last).SetFrom(to);
    }

    /// <summary>
    /// La vibración (u) del punto [i] cerca del tope: una onda que corre por
    /// la cuerda; 0 en los extremos.
    /// </summary>
    public double HumAt(long i)
    {
        if (_hum == 0)
        {
            return 0.0;
        }
        double t = (double)i / Segments;
        return _hum * System.Math.Sin(System.Math.PI * t) * System.Math.Sin(_clock * 55L + t * 9L);
    }

    /// <summary>
    /// Cuánto cuelga el punto más bajo bajo la recta (u), para pruebas y
    /// fotos.
    /// </summary>
    public double SagBelow(Vector3 up)
    {
        if (Points.Length < 3)
        {
            return 0.0;
        }
        var a = ((Vector3)(object)Points.First);
        var b = ((Vector3)(object)Points.Last);
        double most = 0.0;
        for (long i = 1; i < Points.Length - 1; i++)
        {
            double t = (double)i / Segments;
            var line = (a * (1L - t)) + (b * t);
            most = System.Math.Max(most, (line - Points[i]).Dot(up));
        }
        return most;
    }
}
