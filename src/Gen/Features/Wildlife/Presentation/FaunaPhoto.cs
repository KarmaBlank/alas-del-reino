// Traducido de features/wildlife/presentation/fauna_photo.dart.
#nullable disable
namespace Worldloom.Features.Wildlife.Presentation;


/// <summary>
/// `--foto-fauna &lt;carpeta&gt;` (`fauna_por_planeta.md` §8.2): en un llano, el
/// viajero de pie y, a su lado, cada animal quieto, de a uno. La cámara
/// los mira de lado a la misma distancia, para comparar los tamaños.
/// Cada vista va a `estado.txt` (la captura de afuera la toma).
/// </summary>
public partial class FaunaPhoto
{
    /// <summary>Carpeta (null: apagado). La pone `main.dart`.</summary>
    public static string On;
    public static readonly DartList<AnimalDef> Animals = DartList<AnimalDef>.Unmodifiable(new AnimalDef[]
    {
        global::Worldloom.Features.Wildlife.Domain.Animals.Deer,
        global::Worldloom.Features.Wildlife.Domain.Animals.Aurochs,
        global::Worldloom.Features.Wildlife.Domain.Animals.Sheep,
        global::Worldloom.Features.Wildlife.Domain.Animals.Pig,
        global::Worldloom.Features.Wildlife.Domain.Animals.Goat,
        global::Worldloom.Features.Wildlife.Domain.Animals.Boar,
        global::Worldloom.Features.Wildlife.Domain.Animals.Hen,
        global::Worldloom.Features.Wildlife.Domain.Animals.Rabbit,
        global::Worldloom.Features.Wildlife.Domain.Animals.Pheasant,
        global::Worldloom.Features.Wildlife.Domain.Animals.Fox,
    });
    /// <summary>
    /// `--trote` (`fauna_por_planeta.md` §6, (e)): cada animal al trote
    /// (1,3 largos de pata por segundo), la cámara de lado siguiéndolo, y 4
    /// cuadros separados 0,35 s.
    /// </summary>
    public static bool Trot = false;
    /// <summary>
    /// `--huida` (`criaturas.md` §5.2.4): cada animal arranca mirando al
    /// viajero y huye a su rapidez; la cámara de lado lo sigue y saca 3 cuadros
    /// (0,4, 0,9 y 1,4 s).
    /// </summary>
    public static bool Flee = false;
    public static readonly DartList<double> FleeShots = DartList<double>.Unmodifiable(new double[] { 0.4, 0.9, 1.4 });
    public static readonly DartList<AnimalDef> FleeAnimals = DartList<AnimalDef>.Unmodifiable(new AnimalDef[]
    {
        global::Worldloom.Features.Wildlife.Domain.Animals.Deer,
        global::Worldloom.Features.Wildlife.Domain.Animals.Aurochs,
        global::Worldloom.Features.Wildlife.Domain.Animals.Boar,
        global::Worldloom.Features.Wildlife.Domain.Animals.Pheasant,
        global::Worldloom.Features.Wildlife.Domain.Animals.Fox,
        global::Worldloom.Features.Wildlife.Domain.Animals.Rabbit,
        global::Worldloom.Features.Wildlife.Domain.Animals.Hen,
    });
    public static readonly DartList<AnimalDef> TrotAnimals = DartList<AnimalDef>.Unmodifiable(new AnimalDef[]
    {
        global::Worldloom.Features.Wildlife.Domain.Animals.Deer,
        global::Worldloom.Features.Wildlife.Domain.Animals.Aurochs,
        global::Worldloom.Features.Wildlife.Domain.Animals.Sheep,
        global::Worldloom.Features.Wildlife.Domain.Animals.Pig,
        global::Worldloom.Features.Wildlife.Domain.Animals.Hen,
    });
    /// <summary>
    /// `ALAS_FOTO_FUEGOS=1`: doce luces de fogata alrededor (el tope de
    /// Alta), para ver que cada animal recibe las suyas (`rendimiento.md`
    /// §10.17).
    /// </summary>
    public static readonly bool Fires = DartPlatform.Environment["ALAS_FOTO_FUEGOS"] == "1";
    public readonly string Dir;
    public double _clock = 0.0;
    public double _at = 0.0;
    public long _phase = 0;
    public long _i = 0;
    public Vector3 _eye;
    public Vector3 _look;
    public Vector3 _spot;
    public Vector3 _dir;
    public System.Action<double> _hook;
    public bool _lit = false;
    public Vector3 _pos;

    public FaunaPhoto(string dir)
    {
        this.Dir = dir;
    }

    /// <summary>Arranca el recorrido con su propio reloj.</summary>
    public static void Start()
    {
        var d = On;
        if (d is null)
        {
            return;
        }
        var run = new FaunaPhoto(d);
        var last = DartDateTime.Now();
        DartTimer.Periodic(new DartDuration(milliseconds: 16L), (DartTimer t) =>
        {
            var now = DartDateTime.Now();
            double dt = D.Clamp((double)(now.Difference(last).InMicroseconds / 1e6), 0.0, 0.1);
            last = now;
            if (!run.Tick(dt))
            {
                t.Cancel();
            }
        });
    }

    public DartList<AnimalDef> _list
    {
        get => Flee ? FleeAnimals : (Trot ? TrotAnimals : Animals);
    }

    /// <summary>Un paso; false al terminar.</summary>
    public bool Tick(double dt)
    {
        if (_phase == 9)
        {
            return false;
        }
        var wild = WildController.Live;
        if (wild is null)
        {
            return true;
        }
        var game = wild.Game;
        if (!game.LoadTimes.ContainsKey("shaders"))
        {
            return true;
        }
        _clock += dt;
        _hookCamera(game);
        if (Fires && (!_lit))
        {
            _lit = true;
            wild.Camp.LightHooks.Add(_askFires);
        }
        if ((Trot || Flee) && _phase >= 1 && _phase <= 2)
        {
            return _trot(wild, dt);
        }
        var w = game.FlightWorld;
        var r = game.LocalState.Rider;
        switch (_phase)
        {
            case 0:
                if (_clock < 12L)
                {
                    return true;
                }
                if (game.LocalState.Mounted)
                {
                    return true;
                }
                if (game.FirstPersonAmount > 0.01)
                {
                    game.Zoom(40.0);
                    return true;
                }
                (Vector3, Vector3)? flat = _flatSpot(w, r.Position);
                if (flat is null)
                {
                    _write("estado.txt", "fin");
                    _phase = 9L;
                    return false;
                }
                _spot = flat.Value.Item1;
                _dir = flat.Value.Item2;
                _phase = 1L;
                _at = _clock;
                break;
            case 1:
                // El viajero mirando a +dir; el animal a su lado, a la misma
                // distancia de la cámara, mirando igual (de perfil).
                _stand(w, r, _spot, _dir);
                var def = Animals[_i];
                var up = _spot.Normalized();
                var side = up.Cross(_dir);
                side.Normalize();
                double gap = 0.25 + def.Length * 0.6;
                wild.DebugPlace(def, _spot + (_dir * gap), _dir);
                var mid = _spot + (_dir * (gap * 0.5)) + (up * 0.25);
                double d = 1.4 + def.Length * 1.2;
                _eye = mid + (side * d) + (up * 0.05);
                _look = mid;
                _phase = 2L;
                _at = _clock;
                break;
            case 2:
                _stand(w, r, _spot, _dir);
                if (_clock - _at > 2.5)
                {
                    _write("estado.txt", $"{_i + 1}_{_slug(Animals[_i].Name)}");
                }
                if (_clock - _at < 3.5)
                {
                    return true;
                }
                wild.DebugRemove(990001L);
                _i++;
                _phase = (_i < Animals.Length) ? 1L : 3L;
                _at = _clock;
                break;
            case 3:
                _write("estado.txt", "fin");
                _phase = 9L;
                break;
        }
        return true;
    }

    public void _askFires(LocalLightPicker lights)
    {
        var spot = _spot;
        var dir = _dir;
        if ((spot is null) || (dir is null))
        {
            return;
        }
        var up = spot.Normalized();
        var side = up.Cross(dir);
        side.Normalize();
        for (long i = 0; i < LocalLightPicker.MaxLights; i++)
        {
            double a = i * 2.4;
            double r = 0.9 + i * 0.35;
            var o1_ = lights.Ask($"foto-fuego-{i}");
            o1_.Position.SetFrom(spot + (dir * (0.6 + r * System.Math.Cos(a))) + (side * (r * System.Math.Sin(a))) + (up * 0.35));
            o1_.Range = 2.2;
            o1_.Color.SetValues(1.0, D.IsEven(i) ? 0.55 : 0.8, 0.25);
            o1_.Intensity = 1.2;
        }
    }

    public bool _trot(WildController wild, double dt)
    {
        var game = wild.Game;
        var w = game.FlightWorld;
        var r = game.LocalState.Rider;
        var def = _list[_i];
        var up0 = _spot.Normalized();
        // El viajero atrás y a un lado: no lo asusta ni tapa.
        _stand(w, r, _spot - (_dir * 6.0), _dir);
        if (_phase == 1)
        {
            _pos = _spot.Clone();
            // Huyendo, arranca mirando al viajero (de espaldas a donde huye).
            wild.DebugPlace(def, _pos, Flee ? -_dir : _dir);
            _phase = 2L;
            _at = _clock;
        }
        var a = wild.DebugAgent(990001L);
        if (a is null)
        {
            return true;
        }
        var s = FaunaSpecies.Of(def.Kind);
        double leg = (s is null) ? def.Length * 0.4 : CreatureGenome.Create(s, 1L).LegLength;
        double v = Flee ? def.FleeSpeed : leg * 1.3;
        // Arranca de a poco (un segundo) y sigue derecho por el llano; huyendo,
        // el cerebro sale de golpe.
        double t = _clock - _at;
        double speed = Flee ? v : v * D.Clamp((double)(t / 1.0), 0.0, 1.0);
        var p = (_pos + (_dir * (speed * dt))).Normalized();
        _pos = p * w.FloorRadius(p);
        a.Position.SetFrom(_pos);
        a.Heading.SetFrom(_dir);
        a.Speed = speed;
        var side = up0.Cross(_dir);
        side.Normalize();
        double d = 0.35 + def.Length * 3.2;
        _look = _pos + (up0 * (def.Length * 0.45));
        _eye = _look + (side * d) + (up0 * 0.03);
        if (Flee)
        {
            // La cámara sigue al cuerpo (no al cerebro) y más lejos.
            var body = wild.DebugBodyCenter(990001L);
            if (body is not null)
            {
                _look = body + (up0 * (def.Length * 0.3));
                _eye = _look + (side * (d * 1.6)) + (up0 * 0.3);
            }
            // Quieta 1 s antes de huir, para que el cuerpo se asiente mirando.
            double ft = t - 1.0;
            if (ft < 0L)
            {
                a.Position.SetFrom(_spot);
                _pos.SetFrom(_spot);
                a.Heading.SetFrom(-_dir);
                a.Speed = 0.0;
            }
            for (long k = 0; k < FleeShots.Length; k++)
            {
                if (ft >= FleeShots[k] && (((k + 1) == FleeShots.Length) || ft < FleeShots[k + 1]))
                {
                    _write("estado.txt", $"{_i + 1}_{_slug(def.Name)}_huida_{k + 1}");
                }
            }
            if (ft < D.R(FleeShots.Last) + 0.5)
            {
                return true;
            }
        }
        else
        {
            long k = D.Floor(((t - 2.5) / 0.35));
            if (t >= 2.5 && k < 4)
            {
                _write("estado.txt", $"{_i + 1}_{_slug(def.Name)}_trote_{k + 1}");
            }
            if (t < 2.5 + 4L * 0.35 + 0.3)
            {
                return true;
            }
        }
        wild.DebugRemove(990001L);
        _i++;
        _phase = (_i < _list.Length) ? 1L : 3L;
        _at = _clock;
        return true;
    }

    public void _hookCamera(WorldGame game)
    {
        if ((_hook is not null) && D.Identical(game.OnBuildFrame, _hook))
        {
            return;
        }
        System.Action<double> previous = game.OnBuildFrame;
        _hook = (double dt) =>
        {
            if (previous is { } t2_) t2_(dt);
            if (_eye is not null)
            {
                game.FollowOverride(_eye, D.Also((_look - _eye), o3_ => { o3_.Normalize(); }), 1.0);
            }
        };
        game.OnBuildFrame = _hook;
    }

    public static void Stand(FlightWorld w, FlightState r, Vector3 at, Vector3 dir)
    {
        _standAt(w, r, at, dir);
    }

    public void _stand(FlightWorld w, FlightState r, Vector3 at, Vector3 dir)
    {
        _standAt(w, r, at, dir);
    }

    public static void _standAt(FlightWorld w, FlightState r, Vector3 at, Vector3 dir)
    {
        var up = at.Normalized();
        var f = dir - (up * dir.Dot(up));
        var o4_ = r;
        o4_.Position = up * (w.SurfaceRadius(up) + 0.3);
        o4_.Forward = f.Normalized();
        o4_.Speed = 0.0;
        o4_.Mode = MotionMode.Grounded;
        o4_.InWater = false;
    }

    /// <summary>
    /// Un llano cerca de [from]: 6 u sin agua y con la tierra a ±0,08 u.
    /// Un llano cerca de [from] (también para `--rebano`).
    /// </summary>
    public static (Vector3, Vector3)? FlatSpot(FlightWorld w, Vector3 from)
    {
        return _flatSpotOf(w, from);
    }

    public (Vector3, Vector3)? _flatSpot(FlightWorld w, Vector3 from)
    {
        return _flatSpotOf(w, from);
    }

    public static (Vector3, Vector3)? _flatSpotOf(FlightWorld w, Vector3 from)
    {
        var up0 = from.Normalized();
        var t0 = _tangent(up0);
        var b0 = up0.Cross(t0);
        b0.Normalize();
        for (double rad = 0.0; rad < 600L; rad += 4L)
        {
            long n = System.Math.Max(1L, D.Ceil(((2L * System.Math.PI * rad) / 4L)));
            for (long k = 0; k < n; k++)
            {
                double a = (2L * System.Math.PI * k) / n;
                var p = from + (t0 * (rad * System.Math.Cos(a))) + (b0 * (rad * System.Math.Sin(a)));
                var up = p.Normalized();
                if (w.IsWater(up))
                {
                    continue;
                }
                double h0 = w.SurfaceRadius(up);
                var t = _tangent(up);
                var b = up.Cross(t);
                b.Normalize();
                for (long j = 0; j < 8; j++)
                {
                    double c = (2L * System.Math.PI * j) / 8L;
                    var dir = (t * System.Math.Cos(c)) + (b * System.Math.Sin(c));
                    var side = up.Cross(dir);
                    side.Normalize();
                    double worst = 0.0;
                    for (double x = -2.0; x <= 3L && worst <= 0.08; x += 0.5)
                    {
                        foreach (double y in DartList<double>.Of(new double[] { -0.5, 0.0, 3.0 }))
                        {
                            var q = ((up * h0) + (dir * x) + (side * y)).Normalized();
                            worst = w.IsWater(q) ? 99.0 : System.Math.Max(worst, System.Math.Abs((w.SurfaceRadius(q) - h0)));
                        }
                    }
                    if (worst <= 0.08)
                    {
                        return (up * h0, dir);
                    }
                }
            }
        }
        return null;
    }

    public static Vector3 _tangent(Vector3 up)
    {
        var o5_ = up.Cross((System.Math.Abs(up.Y) < 0.9) ? Vector3.Create(0.0, 1.0, 0.0) : Vector3.Create(1.0, 0.0, 0.0));
        o5_.Normalize();
        return o5_;
    }

    public static string _slug(string name)
    {
        return DartString.ReplaceAll(DartString.ReplaceAll(DartString.ReplaceAll(DartString.ReplaceAll(DartString.ReplaceAll(DartString.ReplaceAll(DartString.ReplaceAll(DartString.ToLowerCase(name), new DartRegExp("[áà]"), "a"), new DartRegExp("[éè]"), "e"), new DartRegExp("[íì]"), "i"), new DartRegExp("[óò]"), "o"), new DartRegExp("[úù]"), "u"), "ñ", "n"), new DartRegExp("[^a-z0-9]+"), "_");
    }

    public void _write(string file, string text)
    {
        try
        {
            new DartDirectory(Dir).CreateSync(recursive: true);
            new DartFile($"{Dir}{DartPlatform.PathSeparator}{file}").WriteAsStringSync(text);
        }
        catch (DartFileSystemException)
        {
        }
    }
}
