// Traducido de features/flight/presentation/correr_photo.dart.
#nullable disable
namespace Worldloom.Features.Flight.Presentation;


/// <summary>
/// `--foto-correr &lt;carpeta&gt;` (`flight.md` «Momentum a pie»): con
/// `--prueba`, busca un llano abierto y corre de costado a la cámara:
/// arranca, corre, gira 90° derrapando, salta corriendo, aterriza, frena
/// y rueda (en cámara lenta × 0,15 para que se vea la bolita); luego baja
/// una loma si hay, corriendo y deslizándose con C. Cada vista se anuncia en `estado.txt` (el script de
/// afuera saca la foto) y lo medido va a `medidas.txt`.
/// </summary>
public partial class CorrerPhoto
{
    /// <summary>Carpeta de las fotos (null: apagado). La pone `main.dart`.</summary>
    public static string Dir;
    public static CorrerPhoto _run;
    public static readonly FlightTuning _tuning = FlightTuning.Traveler;
    public double _clock = 0.0;
    public double _at = 0.0;
    public long _phase = 0;
    public System.Action<double> _hook;
    /// <summary>Hacia dónde corre (tangente) y el lado de la cámara.</summary>
    public Vector3 _dir;
    /// <summary>Hacia dónde corre (tangente) y el lado de la cámara.</summary>
    public Vector3 _side;
    public Vector3 _mark;
    public double _best = 0.0;
    public double _peak = 0.0;
    public double _lowHead = 1e9;
    public double _lowPelvis = 1e9;
    public double? _reached;
    public double? _takeoffSpeed;
    public double? _airSpeed;
    public bool _jumped = false;
    public bool _landed = false;
    public long _step = 0;
    public string _lastShot;

    public struct CtorPrivate { }
    public CorrerPhoto(CtorPrivate _)
    {
    }

    public static void Start()
    {
        if ((Dir is null) || (_run is not null))
        {
            return;
        }
        var run = _run = new CorrerPhoto(default(CorrerPhoto.CtorPrivate));
        var last = DartDateTime.Now();
        DartTimer.Periodic(new DartDuration(milliseconds: 16L), (DartTimer t) =>
        {
            var now = DartDateTime.Now();
            double dt = now.Difference(last).InMicroseconds / 1e6;
            last = now;
            if (!run._tick(D.Clamp((double)dt, 0.0, 0.1)))
            {
                t.Cancel();
            }
        });
    }

    public bool _tick(double dt)
    {
        var camp = CampController.Live;
        if (camp is null)
        {
            return true;
        }
        var game = camp.Game;
        if (!game.LoadTimes.ContainsKey("shaders"))
        {
            return true;
        }
        _clock += dt;
        var w = game.FlightWorld;
        var r = game.LocalState.Rider;
        var up = r.Position.Normalized();
        if ((_hook is null) || (!D.Identical(game.OnBuildFrame, _hook)))
        {
            System.Action<double> previous = game.OnBuildFrame;
            _hook = (double dt2) =>
            {
                if (previous is { } t1_) t1_(dt2);
                var side = _side;
                if (side is null)
                {
                    return;
                }
                // De costado, siguiéndolo, a la altura de la cadera.
                var me = game.LocalState.Rider.Position;
                var u = me.Normalized();
                var eye = me + (side * 2.4) + (u * 0.35);
                game.FollowOverride(eye, D.Also((me + (u * 0.08) - eye), o2_ => { o2_.Normalize(); }), 1.0);
            };
            game.OnBuildFrame = _hook;
        }
        double t = _clock - _at;
        switch (_phase)
        {
            case 0:
                if (_clock < 12L || game.LocalState.Mounted)
                {
                    return true;
                }
                if (game.FirstPersonAmount > 0.01)
                {
                    game.Zoom(40.0);
                    return true;
                }
                (Vector3, Vector3)? flat = _openFlat(w, r.Position);
                if (flat is null)
                {
                    return _fail("Sin llano abierto a < 600 u.");
                }
                var d = flat.Value.Item1.Normalized();
                _dir = flat.Value.Item2;
                var o3_ = d.Cross(_dir);
                o3_.Normalize();
                _side = o3_;
                r.Position.SetFrom(d * (w.SurfaceRadius(d) + _tuning.GroundOffset));
                r.Forward = _dir.Clone();
                r.Speed = 0.0;
                r.Climb = 0.0;
                r.Mode = MotionMode.Grounded;
                r.Drift.SetZero();
                _log(($"Llano a {D.ToStringAsFixed(flat.Value.Item1.DistanceTo(game.CameraPosition), 0L)} u " + "del inicio."));
                _next(1L);
                break;
            case 1:
                // Quieto un momento; luego arranca corriendo.
                if (t < 2L)
                {
                    return true;
                }
                game.DebugWalk = _tangentTo(up, _dir);
                game.DebugBoost = true;
                _next(2L);
                break;
            case 2:
                game.DebugWalk = _tangentTo(up, _dir);
                if (t > 0.2)
                {
                    _shot("1_arranque");
                }
                if ((_reached is null) && r.Speed >= 0.9 * _tuning.RunSpeed)
                {
                    _reached = t;
                    _log(($"Arranque: 90 % de correr ({D.S(_tuning.RunSpeed)} u/s) a los " + $"{D.ToStringAsFixed(t, 2L)} s."));
                }
                if (t > 2L)
                {
                    _shot("2_corriendo");
                }
                if (t > 3L)
                {
                    _log(($"Corriendo: {D.ToStringAsFixed(r.Speed, 2L)} u/s (sin gastar " + "estamina)."));
                    _best = 0.0;
                    _next(3L);
                }
                break;
            case 3:
                // Giro de 90° hacia la cámara... no: hacia el otro lado, para que
                // el derrape se vea de costado.
                var turnTo = _tangentTo(up, -_side);
                game.DebugWalk = turnTo;
                _best = System.Math.Max(_best, r.Drift.Length);
                if (t > 0.18)
                {
                    _shot("3_giro_derrape");
                }
                if (t > 1.2)
                {
                    _log(("Giro de 90° corriendo: derrape de hasta " + $"{D.ToStringAsFixed(_best, 2L)} u/s."));
                    // Vuelve a correr hacia el rumbo de antes.
                    _next(4L);
                }
                break;
            case 4:
                game.DebugWalk = _tangentTo(up, _dir);
                if (t > 1.6 && (!_jumped))
                {
                    _jumped = true;
                    _takeoffSpeed = r.Speed;
                    game.DebugJump = true;
                    _peak = 0.0;
                }
                if (_jumped && (!_landed))
                {
                    if (r.IsFalling)
                    {
                        game.DebugJump = false;
                        double above = r.Position.Length - w.SurfaceRadius(up) - _tuning.GroundOffset;
                        if (above > _peak)
                        {
                            _peak = above;
                        }
                        else if (above < _peak - 0.02)
                        {
                            _shot("4_salto_en_el_aire");
                        }
                        _airSpeed = r.Speed;
                    }
                    else if (_airSpeed is not null)
                    {
                        _landed = true;
                        _log(($"Salto corriendo: {D.ToStringAsFixed(_takeoffSpeed.Value, 2L)} u/s al " + $"saltar, {D.ToStringAsFixed(_airSpeed.Value, 2L)} u/s en el aire, " + $"{D.ToStringAsFixed(r.Speed, 2L)} u/s al aterrizar; alto " + $"{D.ToStringAsFixed(_peak, 2L)} u."));
                        _at = _clock;
                    }
                }
                if (_landed)
                {
                    _shot("5_aterrizaje");
                    if (_clock - _at > 1.2)
                    {
                        _next(5L);
                    }
                }
                break;
            case 5:
                // Suelta: frena.
                if (_step == 0)
                {
                    _step = 1L;
                    game.DebugWalk = null;
                    _mark = r.Position.Clone();
                }
                if (t > 0.12)
                {
                    _shot("6_frenada");
                }
                if ((r.Speed == 0) && (_mark is not null))
                {
                    _log(($"Frenada: se para en {D.ToStringAsFixed(t, 2L)} s y " + $"{D.ToStringAsFixed(r.Position.DistanceTo(_mark), 2L)} u."));
                    _mark = null;
                }
                if (t > 2L)
                {
                    _step = 0L;
                    _next(6L);
                }
                break;
            case 6:
                // Corre y rueda en cámara lenta.
                game.DebugWalk = _tangentTo(up, -_dir);
                if (t > 1.5 && (_step == 0))
                {
                    _step = 1L;
                    game.DebugTimeScale = 0.15;
                    game.Dodge();
                }
                if (_step == 1)
                {
                    double k = 1L - (r.Dodge / _tuning.DodgeTime);
                    if (r.Dodge > 0L)
                    {
                        _measureBall(game, w);
                        if (k > 0.2)
                        {
                            _shot("7_rodada_25");
                        }
                        if (k > 0.45)
                        {
                            _shot("8_rodada_50");
                        }
                        if (k > 0.7)
                        {
                            _shot("9_rodada_75");
                        }
                    }
                    else if (k >= 1L && t > 2L)
                    {
                        game.DebugTimeScale = 1.0;
                        _log(($"Rodada (× 0,15): coronilla a {D.ToStringAsFixed(_lowHead, 3L)} u " + "del suelo como mucho abajo, pelvis a " + $"{D.ToStringAsFixed(_lowPelvis, 3L)} u."));
                        _step = 0L;
                        _next(7L);
                    }
                }
                break;
            case 7:
                game.DebugWalk = null;
                if (t < 1L)
                {
                    return true;
                }
                (Vector3, Vector3)? hill = _slope(w, r.Position);
                if (hill is null)
                {
                    _log("Sin loma (pendiente ≥ 0,3) a < 400 u: sin vista de bajada.");
                    return _end(game);
                }
                var d2 = hill.Value.Item1.Normalized();
                _dir = hill.Value.Item2;
                var o4_ = d2.Cross(_dir);
                o4_.Normalize();
                _side = o4_;
                r.Position.SetFrom(d2 * (w.SurfaceRadius(d2) + _tuning.GroundOffset));
                r.Forward = _dir.Clone();
                r.Speed = 0.0;
                r.Mode = MotionMode.Grounded;
                r.Drift.SetZero();
                _best = 0.0;
                _next(8L);
                break;
            case 8:
                if (t < 1.5)
                {
                    return true;
                }
                game.DebugWalk = _tangentTo(up, _dir);
                game.DebugBoost = true;
                _best = System.Math.Max(_best, r.Speed);
                if (t > 3.2)
                {
                    _shot("10_bajando_loma");
                }
                if (t > 4L)
                {
                    _log(($"Bajando la loma: hasta {D.ToStringAsFixed(_best, 2L)} u/s " + $"(correr en llano: {D.S(_tuning.RunSpeed)})."));
                    _best = 0.0;
                    _next(9L);
                }
                break;
            case 9:
                // Sigue bajando, ahora deslizándose con C.
                game.DebugWalk = _tangentTo(up, _dir);
                game.CrouchHeld = true;
                _best = System.Math.Max(_best, r.Speed);
                if (t > 0.7)
                {
                    _shot("11_deslizando");
                }
                if (t > 2.5 || (t > 0.5 && (!r.Sliding)))
                {
                    _log(($"Deslizando loma abajo: {(r.Sliding ? "sigue" : "se levantó")}" + $", hasta {D.ToStringAsFixed(_best, 2L)} u/s."));
                    game.CrouchHeld = false;
                    return _end(game);
                }
                break;
        }
        return true;
    }

    public void _next(long phase)
    {
        _phase = phase;
        _at = _clock;
    }

    public bool _end(WorldGame game)
    {
        var o5_ = game;
        o5_.DebugWalk = null;
        o5_.DebugBoost = false;
        o5_.DebugJump = false;
        o5_.DebugTimeScale = 1.0;
        _side = null;
        game.FollowOverride(null, null, 0.0);
        _write("estado.txt", "fin");
        _log("Fin.");
        return false;
    }

    /// <summary>Lo más bajo de la coronilla y la pelvis sobre el suelo al rodar.</summary>
    public void _measureBall(WorldGame game, FlightWorld w)
    {
        var head = game.Traveler.Head.GlobalTransform.Transformed3(Vector3.Create(0.0, 0.062, 0.0));
        var pelvis = game.Traveler.Torso.GlobalTransform.Transformed3(new Vector3(default(Vector3.CtorZero)));
        double above(Vector3 p)
        {
            return p.Length - w.SurfaceRadius(p.Normalized());
        }
        _lowHead = System.Math.Min(_lowHead, above(head));
        _lowPelvis = System.Math.Min(_lowPelvis, above(pelvis));
    }

    public static Vector3 _tangentTo(Vector3 up, Vector3 v)
    {
        var o6_ = (v - (up * v.Dot(up)));
        o6_.Normalize();
        return o6_;
    }

    public static Vector3 _tangent(Vector3 up)
    {
        var o7_ = up.Cross((System.Math.Abs(up.Y) < 0.9) ? Vector3.Create(0.0, 1.0, 0.0) : Vector3.Create(1.0, 0.0, 0.0));
        o7_.Normalize();
        return o7_;
    }

    /// <summary>
    /// Un punto de tierra con 14 u parejas (± 0,5) y sin obstáculos en una
    /// cruz de 8 u, y el rumbo para correr.
    /// </summary>
    public (Vector3, Vector3)? _openFlat(FlightWorld w, Vector3 from)
    {
        var up = from.Normalized();
        var t = _tangent(up);
        var b = up.Cross(t);
        b.Normalize();
        for (double r = 0.0; r < 600L; r += 10L)
        {
            long n = System.Math.Max(1L, D.Ceil(((2L * System.Math.PI * r) / 10L)));
            for (long k = 0; k < n; k++)
            {
                double a = (2L * System.Math.PI * k) / n;
                var p = (from + (t * (r * System.Math.Cos(a))) + (b * (r * System.Math.Sin(a)))).Normalized();
                if (w.IsWater(p))
                {
                    continue;
                }
                double h = w.SurfaceRadius(p);
                var pt = p * h;
                bool ok = true;
                foreach (var o in DartList<Vector3>.Of(new Vector3[] { t, -t, b, -b }))
                {
                    for (double s = 2.0; s <= 14L && ok; s += 2L)
                    {
                        var q = (pt + (o * s)).Normalized();
                        if (w.IsWater(q) || System.Math.Abs((w.SurfaceRadius(q) - h)) > 0.5)
                        {
                            ok = false;
                        }
                        if (s <= 8L && (w.ObstaclePush(q * (w.SurfaceRadius(q) + 0.12), 0.4) is not null))
                        {
                            ok = false;
                        }
                    }
                }
                if (ok)
                {
                    return (pt, t.Clone());
                }
            }
        }
        return null;
    }

    /// <summary>
    /// Un punto en lo alto de una loma que baja ≥ 0,3 por u durante 8 u
    /// (sin agua ni obstáculos), y el rumbo de bajada.
    /// </summary>
    public (Vector3, Vector3)? _slope(FlightWorld w, Vector3 from)
    {
        var up = from.Normalized();
        var t = _tangent(up);
        var b = up.Cross(t);
        b.Normalize();
        for (double r = 0.0; r < 400L; r += 8L)
        {
            long n = System.Math.Max(1L, D.Ceil(((2L * System.Math.PI * r) / 8L)));
            for (long k = 0; k < n; k++)
            {
                double a = (2L * System.Math.PI * k) / n;
                var p = (from + (t * (r * System.Math.Cos(a))) + (b * (r * System.Math.Sin(a)))).Normalized();
                if (w.IsWater(p))
                {
                    continue;
                }
                var pt = p * w.SurfaceRadius(p);
                for (long j = 0; j < 8; j++)
                {
                    double ang = (j * System.Math.PI) / 4L;
                    var o = (t * System.Math.Cos(ang)) + (b * System.Math.Sin(ang));
                    bool ok = true;
                    double last = w.SurfaceRadius(p);
                    for (double s = 1.0; s <= 8L && ok; s += 1L)
                    {
                        var q = (pt + (o * s)).Normalized();
                        double h = w.SurfaceRadius(q);
                        double drop = last - h;
                        if (w.IsWater(q) || drop < 0.3 || drop > 0.9)
                        {
                            ok = false;
                        }
                        if (w.ObstaclePush(q * (h + 0.12), 0.4) is not null)
                        {
                            ok = false;
                        }
                        last = h;
                    }
                    if (ok)
                    {
                        return (pt, o);
                    }
                }
            }
        }
        return null;
    }

    public bool _fail(string why)
    {
        _log(why);
        _write("estado.txt", "fin");
        return false;
    }

    public void _shot(string name)
    {
        if (_lastShot == name)
        {
            return;
        }
        _lastShot = name;
        _write("estado.txt", name);
    }

    public void _log(string text)
    {
        _write("medidas.txt", $"{text}\n", append: true);
    }

    public void _write(string file, string text, bool append = false)
    {
        var d = Dir;
        if (d is null)
        {
            return;
        }
        try
        {
            new DartFile($"{d}{DartPlatform.PathSeparator}{file}").WriteAsStringSync(text, mode: append ? DartFileMode.Append : DartFileMode.Write);
        }
        catch (DartFileSystemException)
        {
        }
    }
}
