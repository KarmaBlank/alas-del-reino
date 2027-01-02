// Traducido de features/colossi/domain/colossus_walker.dart.
#nullable disable
namespace Worldloom.Features.Colossi.Domain;


/// <summary>
/// Las medidas de la tortuga colosal (`colosales.md` §7.1), en u y en el
/// marco del cuerpo: x a la derecha, y arriba, z adelante; el suelo en
/// y = 0 en reposo.
/// </summary>
public static partial class ColossusShape
{
    /// <summary>Alto del caparazón (lo que se ve en el horizonte).</summary>
    public const double Height = 200.0;
    /// <summary>Largo y ancho del caparazón.</summary>
    public const double Length = 330.0;
    /// <summary>Largo y ancho del caparazón.</summary>
    public const double Width = 240.0;
    /// <summary>Altura de las caderas (y del origen del cuerpo) en reposo.</summary>
    public const double HipHeight = 70.0;
    /// <summary>Caderas: x a los lados, z adelante (+) o atrás (−).</summary>
    public const double HipX = 95.0;
    /// <summary>Caderas: x a los lados, z adelante (+) o atrás (−).</summary>
    public const double HipZ = 100.0;
    /// <summary>Dónde apoya el pie, hacia afuera de la cadera (patas abiertas).</summary>
    public const double FootX = 128.0;
    /// <summary>Muslo y pierna.</summary>
    public const double Upper = 50.0;
    /// <summary>Muslo y pierna.</summary>
    public const double Lower = 46.0;
    /// <summary>Base del cuello, su largo y el de la cabeza.</summary>
    public static readonly Vector3 NeckBase = Vector3.Create(0.0, 95.0, 150.0);
    public const double Neck = 72.0;
    public const double Head = 46.0;
    /// <summary>Base de la cola y su largo.</summary>
    public static readonly Vector3 TailBase = Vector3.Create(0.0, 62.0, -158.0);
    public const double Tail = 46.0;
    /// <summary>Articulaciones: cuerpo, cuello, cabeza, cola y dos por pata.</summary>
    public const long JointCount = 12;
    public const long Body = 0;
    public const long NeckJ = 1;
    public const long HeadJ = 2;
    public const long TailJ = 3;

    /// <summary>
    /// Muslo de la pata [leg] (0 del-izq, 1 del-der, 2 tras-izq, 3 tras-der);
    /// la pierna es el siguiente.
    /// </summary>
    public static long Thigh(long leg)
    {
        return 4 + 2 * leg;
    }

    /// <summary>Lado (−1 izquierda, 1 derecha) y adelante (1) o atrás (−1).</summary>
    public static double Side(long leg)
    {
        return D.IsEven(leg) ? -1.0 : 1.0;
    }

    public static double Front(long leg)
    {
        return (leg < 2) ? 1.0 : -1.0;
    }
}

/// <summary>
/// Un colosal que camina por una ruta (`colosales.md` §7.1): paso lento y
/// pesado de una pata a la vez, pies que no se deslizan (IK de dos
/// huesos), cuerpo a la altura de sus pisadas, giro lento y rebote al
/// apoyar. Dart puro, a paso fijo de 1/30 s. Da los marcos de sus 12
/// articulaciones (12 floats cada una:
/// posición y ejes X, Y, Z) para la malla con *skinning*.
/// </summary>
public partial class ColossusWalker
{
    /// <summary>Paso fijo (s).</summary>
    public const double Step = 0.03333333333333333;
    /// <summary>Largo de un ciclo de pasos (u): con 3 u/s, 20 s.</summary>
    public const double Stride = 60.0;
    /// <summary>Cuánto sube el pie en el aire.</summary>
    public const double Lift = 12.0;
    /// <summary>Giro máximo del cuerpo (rad/s).</summary>
    public const double MaxTurn = 0.04;
    /// <summary>
    /// Fracción del ciclo en el aire de cada pata, y cuándo empieza la de
    /// cada una: secuencia lateral (tras-izq, del-izq, tras-der, del-der).
    /// </summary>
    public const double Swing = 0.25;
    public static readonly DartList<double> Offsets = DartList<double>.Unmodifiable(new double[] { 0.25, 0.75, 0.0, 0.5 });
    public const double SwimPace = 0.5;
    [System.ThreadStatic] static DartMap<ColossusDims, double[]> _restsOwn; [System.ThreadStatic] static bool _restsHas;
    public static DartMap<ColossusDims, double[]> _rests
    {
        get { if (!_restsHas) { _restsOwn = new DartMap<ColossusDims, double[]>(); _restsHas = true; } return _restsOwn; }
        set { _restsOwn = value; _restsHas = true; }
    }
    public ColossusRoute Route;
    public readonly System.Func<Vector3, double> Ground;
    /// <summary>
    /// Tamaño respecto de [ColossusShape] (cada especie el suyo,
    /// `colosales.md` §9.4). Todo el cuerpo crece igual: medidas, paso y
    /// los ejes de los marcos (la malla con *skinning* crece con ellos).
    /// </summary>
    public readonly double Scale;
    /// <summary>
    /// Las medidas del esqueleto (`fauna_por_planeta.md` §7: cada titán del
    /// planeta las suyas). El paso crece con el largo de la pata: los de
    /// patas largas van con zancadas largas y lentas.
    /// </summary>
    public readonly ColossusDims Dims;
    public double? _swimFloor;
    public double SwimWater = 0.0;
    public double _swim = 0.0;
    /// <summary>Rapidez de crucero (u/s) y la de ahora (arranca y frena despacio).</summary>
    public readonly double Speed;
    public double CurrentSpeed = 0.0;
    /// <summary>Cuánto más rápido va de crucero (§11.1: al doble lejos de la vista).</summary>
    public double Pace = 1.0;
    public bool _hold = false;
    public double _stopAt = 0.0;
    /// <summary>Recorrido a lo largo de [route] y en total (la fase de los pasos).</summary>
    public double Distance;
    public double Travel = 0.0;
    /// <summary>Marcos de las articulaciones (12 floats cada una, en el mundo).</summary>
    public readonly double[] Frames = new double[ColossusShape.JointCount * 12];
    /// <summary>Pisadas desde la última vez que se vaciaron (el polvo y la fauna).</summary>
    public readonly DartList<Vector3> Footfalls = new DartList<Vector3>();
    public readonly DartList<Vector3> _feet = new DartList<Vector3>();
    public readonly DartList<Vector3> _lift = new DartList<Vector3>();
    public readonly DartList<Vector3> _target = new DartList<Vector3>();
    public readonly DartList<Vector3> _base = new DartList<Vector3>();
    public readonly DartList<Vector3> _knees = new DartList<Vector3>();
    public readonly DartList<bool> _swinging = new DartList<bool>();
    public readonly Vector3 _dir = new Vector3(default(Vector3.CtorZero));
    public readonly Vector3 _fwd = new Vector3(default(Vector3.CtorZero));
    public readonly Vector3 _origin = new Vector3(default(Vector3.CtorZero));
    public readonly Vector3 _up = new Vector3(default(Vector3.CtorZero));
    public readonly Vector3 _right = new Vector3(default(Vector3.CtorZero));
    public readonly Vector3 _f = new Vector3(default(Vector3.CtorZero));
    public double _acc = 0.0;
    public double _time = 0.0;
    public double _bob = 0.0;
    public double _bobV = 0.0;
    public double _pitch = 0.0;
    public double _roll = 0.0;
    public double _yawRate = 0.0;
    // Temporales.
    public readonly Vector3 _a = new Vector3(default(Vector3.CtorZero));
    // Temporales.
    public readonly Vector3 _b = new Vector3(default(Vector3.CtorZero));
    // Temporales.
    public readonly Vector3 _c = new Vector3(default(Vector3.CtorZero));
    // Temporales.
    public readonly Vector3 _d = new Vector3(default(Vector3.CtorZero));
    // Temporales.
    public readonly Vector3 _e = new Vector3(default(Vector3.CtorZero));
    // Temporales.
    public readonly Vector3 _x = new Vector3(default(Vector3.CtorZero));
    public bool _stale = false;
    public double _coastAcc = 0.0;

    public ColossusWalker(ColossusRoute route, System.Func<Vector3, double> ground, double speed = 3.0, double start = 0.0, double scale = 1.0, ColossusDims dims = null)
    {
        dims ??= ColossusDims.Classic;
        this.Route = route;
        this.Ground = ground;
        this.Speed = speed;
        this.Scale = scale;
        this.Dims = dims;
        this.Distance = start;
        _dir.SetFrom(Route.At(Distance));
        _tangentAt(Distance, _fwd);
        for (long k = 0; k < 4; k++)
        {
            _feet.Add(new Vector3(default(Vector3.CtorZero)));
            _lift.Add(new Vector3(default(Vector3.CtorZero)));
            _target.Add(new Vector3(default(Vector3.CtorZero)));
            _base.Add(new Vector3(default(Vector3.CtorZero)));
            _swinging.Add(false);
            _knees.Add(new Vector3(default(Vector3.CtorZero)));
        }
        // En C# el padre va antes que los datos del que flota: ese se para solo.
        if (!(this is ColossusFloater))
        {
            _placeFeetAtStart();
            _pose(0.0);
        }
    }

    public double _stride
    {
        get => Stride * Scale * Dims.LegScale;
    }

    /// <summary>
    /// Nadar (`colosales.md` §11.4, un domado de tierra cruzando el mar):
    /// radio del fondo virtual mientras nada (null: no nada) y del agua
    /// ([swimWater]). Con más de 3 u de agua se va hundiendo hasta este
    /// fondo (a 18 u de agua, del todo; las patas pasan por el lecho, bajo
    /// el agua; nada, a [swimPace], desde 10 u): el cuerpo va medio hundido con el lomo afuera, y a
    /// [swimPace] del paso.
    /// </summary>
    public double? SwimFloor
    {
        get => _swimFloor;
        set
        {
            if (@value == _swimFloor)
            {
                return;
            }
            _swimFloor = @value;
            // Los pies, de nuevo en su suelo (como al volver de avanzar barato).
            _stale = true;
        }
    }

    /// <summary>Si ahora va nadando (el suelo de verdad, más abajo que [swimFloor]).</summary>
    public bool Swimming
    {
        get => _swim > 0.5;
    }

    public double _floor(Vector3 d)
    {
        double g = Ground(d);
        double? f = SwimFloor;
        if ((f is null) || g < f.Value)
        {
            return f ?? g;
        }
        double t = D.Clamp((double)((SwimWater - g - 3L) / 15L), 0.0, 1.0);
        return g + (f.Value - g) * t * t * (3L - 2L * t);
    }

    /// <summary>
    /// Parar (§11.4): frena y queda quieto al terminar un paso, con las
    /// cuatro patas en el suelo. Al soltarlo sigue su ruta.
    /// </summary>
    public bool Hold
    {
        get => _hold;
        set
        {
            if (@value == _hold)
            {
                return;
            }
            _hold = @value;
            if (@value)
            {
                // El primer fin de paso (cuarto de ciclo) a ≥ 10 u.
                double q = _stride / 4L;
                _stopAt = System.Math.Ceiling((double)((Travel + 10L) / q)) * q;
            }
        }
    }

    /// <summary>Parado del todo (por [hold]).</summary>
    public bool Stopped
    {
        get => _hold && (CurrentSpeed == 0);
    }

    /// <summary>El centro del cuerpo (las caderas) en el mundo.</summary>
    public Vector3 Center
    {
        get => _origin;
    }

    public Vector3 Up
    {
        get => _up;
    }

    public Vector3 Forward
    {
        get => _f;
    }

    public Vector3 Right
    {
        get => _right;
    }

    /// <summary>Dirección (unitaria) del punto de la ruta donde va.</summary>
    public Vector3 Direction
    {
        get => _dir;
    }

    /// <summary>Rumbo en el plano del suelo (sin la inclinación).</summary>
    public Vector3 Heading
    {
        get => _fwd;
    }

    /// <summary>El pie [leg] (en el suelo o en el aire) y si está en el aire.</summary>
    public Vector3 Foot(long leg)
    {
        return _feet[leg];
    }

    public bool Swinging(long leg)
    {
        return _swinging[leg];
    }

    /// <summary>Llegó al final de la ruta (la siguiente la pone el controlador).</summary>
    public bool AtEnd
    {
        get => Distance >= Route.Length - 0.5;
    }

    /// <summary>Cambia de ruta sin saltos: la nueva empieza donde está.</summary>
    public void Follow(ColossusRoute next)
    {
        Route = next;
        Distance = 0.0;
    }

    /// <summary>
    /// Lo pone de golpe al inicio de [next], mirando por la ruta (las
    /// fotos: `--foto-titan-cruza`).
    /// </summary>
    public void Place(ColossusRoute next)
    {
        Follow(next);
        _dir.SetFrom(next.At(0.0));
        _tangentAt(0.0, _fwd);
        _stale = true;
    }

    /// <summary>Avanza [dt] (en pasos fijos de [step]).</summary>
    public void Update(double dt)
    {
        if (_stale)
        {
            // Vuelve de avanzar barato: acomoda los pies donde está.
            _stale = false;
            _coastAcc = 0.0;
            _acc = 0.0;
            _shown = false;
            _placeFeetAtStart();
            _pose(0.0);
        }
        // Se calcula el paso que viene y se muestra lo que va entre el anterior y
        // ese (§12.6.3): a 30 pasos por segundo el lomo iba a saltitos y temblaba
        // todo lo que llevaba encima.
        _acc -= System.Math.Min(dt, 0.25);
        if (_acc < -1e-9 && _shown) _showing(_now, _now, 1);
        while (_acc < -1e-9)
        {
            _acc += Step;
            (_was, _now) = (_now, _was);
            if (!_shown) _keep(_was);
            _step(Step);
            _keep(_now);
            _shown = true;
        }
        if (_shown) _showing(_was, _now, 1 - _acc / Step);
    }

    // El cuerpo entero en un paso: centro, ejes y marcos.
    double[] _was = new double[12 + ColossusShape.JointCount * 12], _now = new double[12 + ColossusShape.JointCount * 12];
    bool _shown;

    void _keep(double[] to)
    {
        var at = 0;
        foreach (var v in new[] { _origin, _right, _up, _f }) { to[at++] = v.X; to[at++] = v.Y; to[at++] = v.Z; }
        Frames.CopyTo(to, 12);
    }

    void _showing(double[] a, double[] b, double t)
    {
        double M(int i) => a[i] + (b[i] - a[i]) * t;
        _origin.SetValues(M(0), M(1), M(2));
        _right.SetValues(M(3), M(4), M(5));
        _up.SetValues(M(6), M(7), M(8));
        _f.SetValues(M(9), M(10), M(11));
        if (t < 1) { _right.Normalize(); _up.Normalize(); _f.Normalize(); }
        for (var i = 0; i < Frames.Length; i++) Frames[i] = M(12 + i);
    }

    /// <summary>
    /// Avance barato lejos de la vista (`colosales.md` §12.5): una vez por
    /// segundo corre por su ruta (distancia, rumbo y centro), sin pies,
    /// marcos ni rebote. El próximo [update] acomoda los pies.
    /// </summary>
    public void Coast(double dt)
    {
        _coastAcc += System.Math.Min(dt, 0.25);
        if (_coastAcc < 1L)
        {
            return;
        }
        double h = _coastAcc;
        _coastAcc = 0.0;
        _time += h;
        _advance(h);
        _coastPose();
        _stale = true;
    }

    /// <summary>
    /// El centro sin pies (avance barato): sobre el suelo, a la altura de
    /// la cadera.
    /// </summary>
    public virtual void _coastPose()
    {
        _up.SetFrom(_dir);
        _f.SetFrom(_fwd);
        _dir.CrossInto(_fwd, _right);
        _right.Normalize();
        var o1_ = _origin;
        o1_.SetFrom(_dir);
        o1_.Scale(_floor(_dir) + Scale * Dims.HipHeight);
    }

    public void _step(double dt)
    {
        _time += dt;
        _advance(dt);
        _stepFeet();
        _pose(dt);
    }

    /// <summary>Cuánto frena por lo que tiene delante (1: nada).</summary>
    public double _brake = 1.0;

    /// <summary>Rapidez, recorrido y rumbo de un paso de [dt].</summary>
    public void _advance(double dt)
    {
        // Arranca y frena en ~5 s; frena al final de la ruta.
        double left = Route.Length - Distance;
        // Nadando, a la mitad (entra y sale del agua en ~4 s).
        double? f = SwimFloor;
        double wet = ((f is not null) && Ground(_dir) < SwimWater - 10L) ? 1.0 : 0.0;
        _swim += (wet - _swim) * (1L - System.Math.Exp((-0.5) * dt));
        double cruise = Speed * Pace * (1L - (1L - SwimPace) * _swim) * _brake;
        double want = (left > 1L) ? System.Math.Min(cruise, System.Math.Max(0.0, left * 0.2)) : 0.0;
        if (_hold)
        {
            want = System.Math.Min(want, System.Math.Max(0.0, (_stopAt - Travel) * 0.2));
        }
        CurrentSpeed += (want - CurrentSpeed) * (1L - System.Math.Exp((-0.6) * dt));
        if (CurrentSpeed < 1e-4 && (want == 0))
        {
            CurrentSpeed = 0.0;
        }
        double ds = CurrentSpeed * dt;
        if (_hold)
        {
            // Llega justo al fin del paso y ahí queda (sin pie en el aire).
            double rest = _stopAt - Travel;
            if (rest <= 0.05 || ds >= rest)
            {
                ds = System.Math.Max(0.0, rest);
                CurrentSpeed = 0.0;
            }
        }
        Distance = System.Math.Min(Route.Length, Distance + ds);
        Travel += ds;
        _dir.SetFrom(Route.At(Distance));
        // Rumbo: hacia la tangente de la ruta, sin pasar del giro máximo.
        _tangentAt(Distance, _a);
        _projectTangent(_fwd, _dir);
        double cross = _fwd.Cross(_a).Dot(_dir);
        double ang = System.Math.Atan2(cross, D.Clamp((double)_fwd.Dot(_a), -1.0, 1.0));
        double turn = D.Clamp((double)ang, (-MaxTurn) * dt, MaxTurn * dt);
        _rotateAbout(_fwd, _dir, turn);
        _yawRate += ((turn / dt) - _yawRate) * (1L - System.Math.Exp((-2L) * dt));
    }

    /// <summary>La tangente (unitaria) de la ruta en [s], en el plano de [_dir].</summary>
    public void _tangentAt(double s, Vector3 @out)
    {
        var p = Route.At(s);
        var ahead = Route.At(System.Math.Min(Route.Length, s + 20L));
        var back = Route.At(System.Math.Max(0.0, s - 20L));
        var o2_ = @out;
        o2_.SetFrom(ahead);
        o2_.Sub(back);
        @out.Sub(p * @out.Dot(p));
        if (@out.Length2 < 1e-12)
        {
            // Ruta de un punto: cualquier rumbo en el plano.
            @out.SetFrom(p.Cross(Vector3.Create(0.0, 1.0, 0.0)));
            if (@out.Length2 < 1e-12)
            {
                @out.SetFrom(p.Cross(Vector3.Create(1.0, 0.0, 0.0)));
            }
        }
        @out.Normalize();
    }

    public static void _projectTangent(Vector3 v, Vector3 n)
    {
        v.Sub(n * v.Dot(n));
        v.Normalize();
    }

    /// <summary>
    /// Rota [v] alrededor del eje unitario [axis] en [angle] (Rodrigues; [v]
    /// es perpendicular al eje).
    /// </summary>
    public static void _rotateAbout(Vector3 v, Vector3 axis, double angle)
    {
        if (angle == 0)
        {
            return;
        }
        double c = System.Math.Cos(angle);
        double s = System.Math.Sin(angle);
        double x = axis.Y * v.Z - axis.Z * v.Y;
        double y = axis.Z * v.X - axis.X * v.Z;
        double z = axis.X * v.Y - axis.Y * v.X;
        v.SetValues(v.X * c + x * s, v.Y * c + y * s, v.Z * c + z * s);
    }

    /// <summary>
    /// Dónde va el pie [leg] (en el suelo) con el cuerpo a [s] de la ruta,
    /// corrido [ahead] u hacia adelante de la cadera.
    /// </summary>
    public void _footHome(long leg, double s, double ahead, Vector3 @out)
    {
        var p = Route.At(s);
        _tangentAt(s, _b);
        // Con el rumbo de ahora si está cerca: el cuerpo gira despacio.
        if (s - Distance < _stride)
        {
            _c.SetFrom(_fwd);
            _projectTangent(_c, p);
            _b.SetFrom(_c);
        }
        p.CrossInto(_b, _d);
        // derecha = arriba × adelante
        _d.Normalize();
        var o3_ = @out;
        o3_.SetFrom(p * _floor(p));
        o3_.AddScaled(_d, ColossusShape.Side(leg) * (Scale * Dims.FootX));
        o3_.AddScaled(_b, ColossusShape.Front(leg) * (Scale * Dims.HipZ) + ahead);
        // Al suelo de verdad en ese lugar.
        var o4_ = _e;
        o4_.SetFrom(@out);
        o4_.Normalize();
        @out.SetFrom(_e * _floor(_e));
    }

    /// <summary>Fase (0–1) de la pata [leg] dentro de su ciclo: &lt; [swing] en el aire.</summary>
    public double _phase(long leg)
    {
        double p = (Travel / _stride) - Offsets[leg];
        return p - System.Math.Floor((double)p);
    }

    public virtual void _placeFeetAtStart()
    {
        for (long k = 0; k < 4; k++)
        {
            double u = _phase(k);
            // Apoyada desde u = swing: aterrizó 0,375 de paso adelante y el
            // cuerpo avanzó desde entonces. En el aire: sale de atrás del todo.
            double ahead = (u < Swing) ? (-0.375) * _stride : 0.375 * _stride - (u - Swing) * _stride;
            _footHome(k, Distance, ahead, _feet[k]);
            _base[k].SetFrom(_feet[k]);
            _swinging[k] = false;
        }
    }

    public virtual void _stepFeet()
    {
        for (long k = 0; k < 4; k++)
        {
            double u = _phase(k);
            bool inAir = u < Swing;
            if (inAir && (!_swinging[k]))
            {
                // Levanta: de donde está a 0,375 de paso adelante de la cadera,
                // donde estará el cuerpo al aterrizar.
                _lift[k].SetFrom(_base[k]);
                double land = Distance + (Swing - u) * _stride;
                _footHome(k, System.Math.Min(Route.Length, land), 0.375 * _stride, _target[k]);
            }
            else if ((!inAir) && _swinging[k])
            {
                // Aterriza: queda clavado ahí.
                _feet[k].SetFrom(_target[k]);
                _base[k].SetFrom(_target[k]);
                // Nadando no hay pisada (ni polvo ni temblor): rema.
                if (!Swimming)
                {
                    Footfalls.Add(_target[k].Clone());
                    _bobV -= 4.5 * Scale;
                }
            }
            _swinging[k] = inAir;
            if (inAir)
            {
                double t = u / Swing;
                // Lento al salir y al llegar (pesado).
                double e = t * t * (3L - 2L * t);
                var o5_ = _base[k];
                o5_.SetFrom(_lift[k]);
                o5_.Scale(1L - e);
                o5_.AddScaled(_target[k], e);
                var o6_ = _a;
                o6_.SetFrom(_base[k]);
                o6_.Normalize();
                var o7_ = _feet[k];
                o7_.SetFrom(_base[k]);
                o7_.AddScaled(_a, Lift * Scale * System.Math.Sin(System.Math.PI * t));
            }
        }
    }

    public virtual void _pose(double dt) => _stand(dt);

    /// <summary>Cuánto alza el cuerpo para no meterse en la loma que pisa (u, §12.3.1).</summary>
    public double _hoist;
    double _liftAt = -1e9, _liftTo;

    /// <summary>
    /// Lo que asoma la loma bajo su cuerpo sobre el plano de sus pisadas, hasta donde
    /// las patas dan. Se mira cada 8 u andadas: no cuesta por cuadro.
    /// </summary>
    double _liftFor(double r)
    {
        if (System.Math.Abs(Distance - _liftAt) < 8) return _liftTo;
        _liftAt = Distance;
        double top = 0, wide = Scale * Dims.HipX * 1.5, len = wide;
        for (int k = 0; k < 16; k++)
        {
            double a = k * System.Math.PI / 8, u = k % 2 == 0 ? 1.0 : 0.6, x = System.Math.Cos(a) * u * wide, z = System.Math.Sin(a) * u * len;
            var d = (_dir * r + _right * x + _f * z).Normalized();
            // El plano inclinado del cuerpo en ese punto.
            top = System.Math.Max(top, Ground(d) - (r + x * _roll + z * _pitch));
        }
        return _liftTo = System.Math.Min(top, Scale * Dims.HipHeight * 0.3);
    }

    void _stand(double dt)
    {
        // Rebote al apoyar (resorte lento y pesado).
        _bobV += ((-9L) * _bob - 2.4 * _bobV) * dt;
        _bob += _bobV * dt;
        // Altura: el promedio de las cuatro pisadas (sin el arco del aire).
        double r = 0.0;
        foreach (var b in _base)
        {
            r += b.Length;
        }
        r /= 4L;
        // Inclinación por las pisadas: adelante–atrás y derecha–izquierda.
        _dir.CrossInto(_fwd, _right);
        // derecha = arriba × adelante
        _right.Normalize();
        var o8_ = _a;
        o8_.SetFrom(_base[0]);
        o8_.Add(_base[1]);
        o8_.Sub(_base[2]);
        o8_.Sub(_base[3]);
        // del − tras (×2)
        var o9_ = _b;
        o9_.SetFrom(_base[1]);
        o9_.Add(_base[3]);
        o9_.Sub(_base[0]);
        o9_.Sub(_base[2]);
        // der − izq (×2)
        double along = _a.Dot(_fwd);
        double across = _b.Dot(_right);
        double pitch = (System.Math.Abs(along) < 1L) ? 0.0 : _a.Dot(_dir) / along;
        double roll = (System.Math.Abs(across) < 1L) ? 0.0 : _b.Dot(_dir) / across;
        double k = (dt == 0) ? 1.0 : 1L - System.Math.Exp((-1.5) * dt);
        _pitch += (D.Clamp((double)pitch, -0.4, 0.4) - _pitch) * k;
        _roll += (D.Clamp((double)roll, -0.4, 0.4) - _roll) * k;
        var o10_ = _f;
        o10_.SetFrom(_fwd);
        o10_.AddScaled(_dir, _pitch);
        o10_.Normalize();
        var o11_ = _right;
        o11_.AddScaled(_dir, _roll);
        o11_.Normalize();
        _f.CrossInto(_right, _up);
        // arriba = adelante × derecha
        _up.Normalize();
        _up.CrossInto(_f, _right);
        _right.Normalize();
        // Se mece hacia el lado que apoya (el contrario a la pata en el aire).
        double sway = System.Math.Sin(2L * System.Math.PI * (Travel / _stride)) * 1.5 * Scale;
        var o12_ = _origin;
        o12_.SetFrom(_dir * r);
        _hoist += (_liftFor(r) - _hoist) * ((dt == 0) ? 1.0 : 1L - System.Math.Exp(-0.5 * dt));
        o12_.AddScaled(_up, (Scale * Dims.HipHeight) + _bob + _hoist);
        o12_.AddScaled(_right, sway);
        _writeFrames();
    }

    /// <summary>
    /// El punto del cuerpo (x, y, z en el marco del cuerpo, y desde el
    /// suelo) en el mundo.
    /// </summary>
    public void _local(double x, double y, double z, Vector3 @out)
    {
        var o13_ = @out;
        o13_.SetFrom(_origin);
        o13_.AddScaled(_right, x);
        o13_.AddScaled(_up, y - (Scale * Dims.HipHeight));
        o13_.AddScaled(_f, z);
    }

    public void _writeFrames()
    {
        double[] @out = Frames;
        _put(@out, ColossusShape.Body, _origin, _right, _up, _f);
        double phase = Travel / _stride;
        // Cuello: cabecea con el paso y mira hacia donde gira; despacio mira
        // alrededor.
        double look = 0.12 * System.Math.Sin(_time * 0.07) + 0.08 * System.Math.Sin(_time * 0.023);
        double yaw = D.Clamp((double)(_yawRate * 6L), -0.25, 0.25) + look;
        double nod = 0.05 * System.Math.Sin(2L * System.Math.PI * 2L * phase) - _bob * 0.01 + 0.03 * look;
        // Sin patas (§7.1): el cuerpo ondula en S; el cuello y la cola van con
        // la onda donde nacen.
        double wt = Travel / Scale;
        double wake = Dims.Legless ? System.Math.Min(1.0, Travel / (40L * Scale)) : 0.0;
        var (nx, nyaw) = Dims.WaveAt(Dims.NeckBaseZ, wt);
        var (tx, tyaw) = Dims.WaveAt(Dims.TailBaseZ, wt);
        var s = Dims.NeckBase * Scale;
        _local(s.X + nx * Scale * wake, s.Y, s.Z, _a);
        _dirInBody(yaw + nyaw * wake, Dims.NeckPitch + nod, _b);
        // ~20° arriba (el de siempre)
        _frameAlong(ColossusShape.NeckJ, _a, _b);
        var o14_ = _c;
        o14_.SetFrom(_a);
        o14_.AddScaled(_b, (Scale * Dims.Neck));
        _dirInBody(yaw * 1.4, 0.05 - nod * 1.5, _b);
        _frameAlong(ColossusShape.HeadJ, _c, _b);
        // Cola: atrás y abajo; sigue el giro con retraso y se mece.
        var t = Dims.TailBase * Scale;
        _local(t.X + tx * Scale * wake, t.Y, t.Z, _a);
        double tailYaw = System.Math.PI - tyaw * wake + D.Clamp((double)(_yawRate * 10L), -0.3, 0.3) + 0.08 * System.Math.Sin(2L * System.Math.PI * phase);
        _dirInBody(tailYaw, -0.35, _b);
        _frameAlong(ColossusShape.TailJ, _a, _b);
        if (Dims.Legless)
        {
            _writeSpine(wt, wake);
            return;
        }
        // Patas: IK de dos huesos; la rodilla hacia afuera y arriba.
        for (long k = 0; k < 4; k++)
        {
            double sd = ColossusShape.Side(k);
            _local(sd * (Scale * Dims.HipX), (Scale * Dims.HipHeight), ColossusShape.Front(k) * (Scale * Dims.HipZ), _a);
            var o15_ = _c;
            o15_.SetFrom(_right);
            o15_.Scale(sd * Dims.KneeOut);
            o15_.AddScaled(_up, 0.5);
            // Patas de columna (§7.1): la rodilla dobla hacia adelante.
            if (Dims.KneeOut < 1L)
            {
                _c.AddScaled(_f, (1L - Dims.KneeOut) * ColossusShape.Front(k));
            }
            LegIkLib.SolveTwoBone(_a, _feet[k], (Scale * Dims.Upper), (Scale * Dims.Lower), _c, _knees[k]);
            var o16_ = _b;
            o16_.SetFrom(_knees[k]);
            o16_.Sub(_a);
            _boneFrame(ColossusShape.Thigh(k), _a, _b);
            var o17_ = _b;
            o17_.SetFrom(_feet[k]);
            o17_.Sub(_knees[k]);
            _boneFrame(ColossusShape.Thigh(k) + 1, _knees[k], _b);
        }
    }

    /// <summary>
    /// Las 8 vértebras de los sin patas (en las articulaciones de las
    /// patas): cada una corrida de costado y girada por la onda.
    /// </summary>
    public void _writeSpine(double wt, double wake)
    {
        for (long i = 0; i < 8; i++)
        {
            double z = Dims.SpineZ(i);
            var (x, yaw) = Dims.WaveAt(z, wt);
            _local(x * Scale * wake, Scale * Dims.HipHeight, z * Scale, _a);
            double c = System.Math.Cos(yaw * wake);
            double sn = System.Math.Sin(yaw * wake);
            var o18_ = _d;
            o18_.SetFrom(_f);
            o18_.Scale(c);
            o18_.AddScaled(_right, sn);
            _up.CrossInto(_d, _x);
            // derecha = arriba × adelante
            _put(Frames, 4 + i, _a, _x, _up, _d);
        }
    }

    /// <summary>
    /// Dirección en el marco del cuerpo: [yaw] desde adelante hacia la
    /// derecha y [pitch] hacia arriba.
    /// </summary>
    public void _dirInBody(double yaw, double pitch, Vector3 @out)
    {
        double cp = System.Math.Cos(pitch);
        var o19_ = @out;
        o19_.SetFrom(_f);
        o19_.Scale(cp * System.Math.Cos(yaw));
        o19_.AddScaled(_right, cp * System.Math.Sin(yaw));
        o19_.AddScaled(_up, System.Math.Sin(pitch));
        o19_.Normalize();
    }

    /// <summary>Marco con Z a lo largo de [along] e Y hacia arriba del cuerpo.</summary>
    public void _frameAlong(long j, Vector3 at, Vector3 along)
    {
        _d.SetFrom(along);
        _d.Normalize();
        var o20_ = _e;
        o20_.SetFrom(_up);
        o20_.AddScaled(_d, -_up.Dot(_d));
        if (_e.Length2 < 1e-9)
        {
            _e.SetFrom(_f);
        }
        _e.Normalize();
        _e.CrossInto(_d, _x);
        // X = Y × Z
        _put(Frames, j, at, _x, _e, _d);
    }

    /// <summary>Marco de un hueso: Y a lo largo del hueso, Z hacia adelante.</summary>
    public void _boneFrame(long j, Vector3 at, Vector3 along)
    {
        _d.SetFrom(along);
        _d.Normalize();
        var o21_ = _e;
        o21_.SetFrom(_f);
        o21_.AddScaled(_d, -_f.Dot(_d));
        if (_e.Length2 < 1e-9)
        {
            _e.SetFrom(_up);
        }
        _e.Normalize();
        _d.CrossInto(_e, _x);
        // X = Y × Z
        _put(Frames, j, at, _x, _d, _e);
    }

    public void _put(double[] @out, long j, Vector3 p, Vector3 x, Vector3 y, Vector3 z)
    {
        _putAxes(@out, j, p, x * Scale, y * Scale, z * Scale);
    }

    public static void _putAxes(double[] @out, long j, Vector3 p, Vector3 x, Vector3 y, Vector3 z)
    {
        long o = j * 12;
        @out[o] = p.X;
        @out[o + 1] = p.Y;
        @out[o + 2] = p.Z;
        @out[o + 3] = x.X;
        @out[o + 4] = x.Y;
        @out[o + 5] = x.Z;
        @out[o + 6] = y.X;
        @out[o + 7] = y.Y;
        @out[o + 8] = y.Z;
        @out[o + 9] = z.X;
        @out[o + 10] = z.Y;
        @out[o + 11] = z.Z;
    }

    /// <summary>
    /// Los marcos de reposo (de pie, en suelo plano, cuerpo en el origen
    /// con el suelo en y = 0): la malla se arma en este marco.
    /// </summary>
    public static double[] RestFrames(ColossusDims dims = null)
    {
        dims ??= ColossusDims.Classic;
        return (_rests[dims] ??= _restFrames(dims));
    }

    public static double[] _restFrames(ColossusDims dims)
    {
        // Una ruta recta y larga sobre una esfera enorme: casi un plano.
        // (1e5: los Vector3 son de 32 bits; la curva cae < 0,1 u en el cuerpo.)
        const double big = 100000.0;
        var route = new ColossusRoute(DartList<Vector3>.Of(new Vector3[]
        {
            Vector3.Create(0.0, 1.0, 0.0),
            (D.Also(Vector3.Create(0.0, 1.0, 1e-3), o22_ => { o22_.Normalize(); })),
        }), big);
        var w = new ColossusWalker(route, (Vector3 _1) => big, dims: dims);
        // Todas las patas apoyadas bajo la cadera, para el reposo.
        for (long k = 0; k < 4; k++)
        {
            w._footHome(k, 0.0, 0.0, w._feet[k]);
            w._base[k].SetFrom(w._feet[k]);
        }
        w._time = 0.0;
        w.Travel = 0.0;
        w._bob = 0.0;
        w._pose(0.0);
        // Al marco del cuerpo: origen en el suelo bajo las caderas.
        double[] @out = new double[ColossusShape.JointCount * 12];
        var o = Vector3.Create(0.0, big, 0.0);
        for (long j = 0; j < ColossusShape.JointCount; j++)
        {
            for (long a = 0; a < 4; a++)
            {
                long i = j * 12 + a * 3;
                var v = Vector3.Create(w.Frames[i], w.Frames[i + 1], w.Frames[i + 2]);
                if (a == 0)
                {
                    v.Sub(o);
                }
                // El mundo de reposo tiene arriba = +y, adelante = +z y derecha
                // = arriba × adelante = +x: ya es el marco del cuerpo.
                @out[i] = v.X;
                @out[i + 1] = v.Y;
                @out[i + 2] = v.Z;
            }
        }
        return @out;
    }
}

/// <summary>
/// Un titán de mar o de cielo (`colosales.md` §12.3): mismo esqueleto y
/// mismas rutas que [ColossusWalker], pero sin pisar. El de mar flota con
/// el agua justo bajo la plaza ([waterY], en el marco del cuerpo ya
/// escalado) y rema; el de cielo vuela a 700 u sobre el mar o 450 u sobre
/// el suelo y bate las aletas. [ground] es el suelo (el del cielo lo usa
/// para no bajar de más); [seaRadius], el radio del nivel del mar.
/// </summary>
public partial class ColossusFloater : ColossusWalker
{
    /// <summary>Tope de la capa de nubes sobre el mar (`CloudField.top`, u).</summary>
    public const double CloudTop = 170.0;
    /// <summary>
    /// Alto de vuelo (el suelo del cuerpo) sobre el mar y mínimo sobre el
    /// suelo (u, §12.3): bien arriba, ~300 u sobre las nubes (prueba
    /// 2026-12-08: a 190 u se veía bajo y a través de las nubes, como un
    /// fantasma).
    /// </summary>
    public const double SkyHeight = 450.0;
    /// <summary>
    /// Alto de vuelo (el suelo del cuerpo) sobre el mar y mínimo sobre el
    /// suelo (u, §12.3): bien arriba, ~300 u sobre las nubes (prueba
    /// 2026-12-08: a 190 u se veía bajo y a través de las nubes, como un
    /// fantasma).
    /// </summary>
    public const double SkyClear = 120.0;
    /// <summary>
    /// Alto de vuelo sobre el mar ([skyHeight] en modo clásico; los del
    /// planeta, más bajo, bajo las nubes: `fauna_por_planeta.md` §7.1).
    /// </summary>
    public readonly double FlyHeight;
    public readonly bool Flies;
    public readonly double SeaRadius;
    public readonly double WaterY;
    /// <summary>Radio del origen del cuerpo (y = 0) ahora, suavizado.</summary>
    public double _alt = -1.0;
    /// <summary>Inclinación al girar (rad), suavizada.</summary>
    public double _bank = 0.0;
    double _riseAt;

    public ColossusFloater(ColossusRoute route, System.Func<Vector3, double> ground, bool flies, double seaRadius, double waterY = 0.0, double speed = 3.0, double start = 0.0, double scale = 1.0, ColossusDims dims = null, double flyHeight = 450.0) : base(route, ground, speed: speed, start: start, scale: scale, dims: dims ?? ColossusDims.Classic)
    {
        dims ??= ColossusDims.Classic;
        this.Flies = flies;
        this.SeaRadius = seaRadius;
        this.WaterY = waterY;
        this.FlyHeight = flyHeight;
        _placeFeetAtStart();
        _pose(0.0);
    }

    // El vuelo mira todo el cuerpo y no solo su centro (§12.3.1): la montaña
    // entraba por las aletas y la cola, y llevaba por dentro a quien iba encima.
    /// <summary>Cada cuánto se mira la ruta (u), lo que sube por u andada y su tope (u/s).</summary>
    public const double Cut = 40.0, Climb = 0.5, MaxRise = 4.0;
    /// <summary>Lo más alto que puede haber delante (u): hasta dónde mirar.</summary>
    const double Tallest = 1900.0;
    readonly System.Collections.Generic.Dictionary<long, double> _cuts = new();
    ColossusRoute _cutsOf;
    double _around = double.NegativeInfinity, _aroundAt = -1e9, _rise;

    /// <summary>Medio ancho con las aletas y medio largo con cola y cabeza (u).</summary>
    double HalfWide => Scale * (Dims.HipX + (Dims.Upper + Dims.Lower) * Dims.FinReach);
    double HalfLong => Scale * System.Math.Max(Dims.NeckBaseZ + Dims.Neck + Dims.Head, System.Math.Abs(Dims.TailBaseZ) + Dims.Tail * 1.5);

    /// <summary>El suelo más alto en un corte a lo ancho, a [s] de la ruta.</summary>
    double _cutAt(double s)
    {
        var c = Route.At(s);
        _tangentAt(System.Math.Clamp(s, 0, Route.Length), _e);
        var side = c.Cross(_e);
        double top = double.NegativeInfinity;
        for (int k = -3; k <= 3; k++)
        {
            double h = Ground((c + side * (k / 3.0 * HalfWide / SeaRadius)).Normalized());
            if (h > top) top = h;
        }
        return top;
    }

    /// <summary>
    /// Radio que quiere el origen del cuerpo: por encima de todo lo que va a
    /// tocar, y empezando a subir con tiempo. Mira a lo más [most] cortes
    /// nuevos, de cerca a lejos.
    /// </summary>
    double _targetAlt(int most)
    {
        if (!Flies) return SeaRadius - WaterY;
        if (!ReferenceEquals(_cutsOf, Route) || _cuts.Count > 400) { _cuts.Clear(); _cutsOf = Route; _aroundAt = -1e9; }
        double low = SeaRadius + FlyHeight, clear = SkyClear + 40 + 12L * Scale, want = low;
        // Lo que tiene alrededor ahora, también al girar.
        if (System.Math.Abs(Distance - _aroundAt) > 20)
        {
            _aroundAt = Distance;
            _around = Ground(_dir);
            for (int k = 0; k < 16; k++)
            {
                double a = k * System.Math.PI / 8, r = HalfLong * (k % 2 == 0 ? 1.0 : 0.6) / SeaRadius;
                _around = System.Math.Max(_around, Ground((_dir + _fwd * (System.Math.Cos(a) * r) + _dir.Cross(_fwd) * (System.Math.Sin(a) * r)).Normalized()));
            }
        }
        want = System.Math.Max(want, _around + clear);
        long at = (long)System.Math.Round(Distance / Cut), last = (long)System.Math.Ceiling(Route.Length / Cut);
        long far = (long)((Tallest / Climb + HalfLong) / Cut);
        for (long i = 0; i <= far; i++)
        {
            for (int w = -1; w <= 1; w += 2)
            {
                long j = at + w * i;
                if (j < 0 || j > last || (i == 0 && w > 0)) continue;
                if (!_cuts.TryGetValue(j, out double top))
                {
                    if (most-- <= 0) continue;
                    _cuts[j] = top = _cutAt(j * Cut);
                }
                want = System.Math.Max(want, top + clear - Climb * System.Math.Max(0, System.Math.Abs(j * Cut - Distance) - HalfLong - Cut));
            }
        }
        return want;
    }

    /// <summary>Sube o baja hacia [target] sin tirones; lento mientras le falte.</summary>
    void _riseTo(double target, double dt)
    {
        if (_alt < 0L) { _alt = target; return; }
        if (!Flies) { _alt += (target - _alt) * (1L - System.Math.Exp(-0.15 * dt)); return; }
        double v = System.Math.Clamp((target - _alt) * 0.15, -MaxRise * 0.5, MaxRise);
        _rise += (v - _rise) * (1L - System.Math.Exp(-0.6 * dt));
        _alt += _rise * dt;
        _brake = System.Math.Clamp(1.0 - (target - _alt - 25.0) / 50.0, 0.02, 1.0);
    }

    public override void _placeFeetAtStart()
    {
    }

    public override void _stepFeet()
    {
    }

    public override void _coastPose()
    {
        double t = _targetAlt(_alt < 0L ? int.MaxValue : 8);
        _riseTo(t, System.Math.Clamp(_time - _riseAt, 0.0, 2.0));
        _riseAt = _time;
        _up.SetFrom(_dir);
        _f.SetFrom(_fwd);
        _dir.CrossInto(_fwd, _right);
        _right.Normalize();
        var o23_ = _origin;
        o23_.SetFrom(_dir);
        o23_.Scale(_alt + Scale * Dims.HipHeight);
    }

    public override void _pose(double dt)
    {
        double target = _targetAlt(_alt < 0L ? int.MaxValue : 3);
        if (_alt < 0L || dt > 0) _riseTo(target, dt);
        _riseAt = _time;
        _dir.CrossInto(_fwd, _right);
        // derecha = arriba × adelante
        _right.Normalize();
        // Vaivén: el de mar cabecea con las olas; el de cielo se inclina al
        // girar y sube y baja despacio.
        double pitch = Flies ? 0.03 * System.Math.Sin(_time * 0.21) : 0.015 * System.Math.Sin(_time * 0.5);
        // Se inclina poco al girar (≤ 3,4°) y despacio: con 0,25 rad el lomo
        // se volcaba de golpe y el horizonte parecía saltar.
        double roll = Flies ? (_bank += (D.Clamp((double)(_yawRate * 1.5), -0.06, 0.06) - _bank) * ((dt == 0) ? (double)(0L) : (double)(1L - System.Math.Exp((-0.3) * dt)))) : 0.012 * System.Math.Sin(_time * 0.37);
        double bob = Flies ? 6L * System.Math.Sin(_time * 0.25) * Scale : 0.8 * System.Math.Sin(_time * 0.6) * Scale;
        var o24_ = _f;
        o24_.SetFrom(_fwd);
        o24_.AddScaled(_dir, pitch);
        o24_.Normalize();
        var o25_ = _right;
        o25_.AddScaled(_dir, roll);
        o25_.Normalize();
        _f.CrossInto(_right, _up);
        _up.Normalize();
        _up.CrossInto(_f, _right);
        _right.Normalize();
        var o26_ = _origin;
        o26_.SetFrom(_dir);
        o26_.Scale(_alt + bob);
        o26_.AddScaled(_up, Scale * Dims.HipHeight);
        // Aletas: reman (mar, 10 s) o baten (cielo, 14 s); las de adelante
        // y las de atrás, en contra.
        double cycle = Flies ? 14.0 : 10.0;
        double reach = (Dims.Upper + Dims.Lower) * Scale * Dims.FinReach;
        for (long k = 0; k < 4; k++)
        {
            double sd = ColossusShape.Side(k);
            double fr = ColossusShape.Front(k);
            double p = ((2L * System.Math.PI * _time) / cycle) + ((fr > 0L) ? (double)(0L) : (double)(System.Math.PI * 0.6));
            _local(sd * (Scale * Dims.HipX), Scale * Dims.HipHeight, fr * (Scale * Dims.HipZ), _a);
            // Dirección de la aleta en el cuerpo: (afuera, arriba, adelante).
            // Las del cielo baten alto: arriba asoman sobre el lomo (se ven
            // desde la plaza, §12.2).
            var (ox, oy, oz) = Flies ? (0.95, Dims.FinFlap * System.Math.Sin(p) + 0.05, (-Dims.FinSweep) + 0.05 * System.Math.Cos(p)) : (0.75, (-0.45) + 0.2 * System.Math.Sin(p), 0.35 * System.Math.Cos(p) * fr);
            var o27_ = _b;
            o27_.SetFrom(_right);
            o27_.Scale(sd * ox);
            o27_.AddScaled(_up, oy);
            o27_.AddScaled(_f, oz);
            o27_.Normalize();
            var o28_ = _feet[k];
            o28_.SetFrom(_a);
            o28_.AddScaled(_b, reach);
            _base[k].SetFrom(_feet[k]);
        }
        _writeFrames();
    }
}
