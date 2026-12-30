// Traducido de features/player/presentation/caida_photo.dart.
#nullable disable
namespace Worldloom.Features.Player.Presentation;


/// <summary>
/// `--foto-caida &lt;carpeta&gt;` (`loop_criaturas.md` §14.1, `recursos.md`
/// §9.4): con `--prueba`, en un llano: pone una fogata, la mira (el aviso
/// con «R  Fijar reaparición») y la fija como con R; cae de 25 m (la vida
/// baja un cuarto); se aleja y cae de 80 m (fundido) y reaparece junto
/// a la fogata. Después, a 25 u, la P (`volver_a_la_fogata.md`) lo
/// lleva a la fogata. Cada vista va a `estado.txt` y lo medido a
/// `medidas.txt`.
/// </summary>
public partial class CaidaPhoto
{
    /// <summary>Carpeta de las fotos (null: apagado). La pone `main.dart`.</summary>
    public static string On;
    public readonly string Dir;
    public double _clock = 0.0;
    public double _at = 0.0;
    public double _wait = 0.0;
    public double _waitLog = 0.0;
    public long _phase = 0;
    public Vector3 _eye;
    public Vector3 _look;
    public Vector3 _spot;
    public Vector3 _dir;
    public Vector3 _fire;
    public Vector3 _away;
    public System.Action<double> _hook;
    public double _hp = 0.0;
    public string _lastShot;

    public struct CtorPrivate { }
    public CaidaPhoto(CtorPrivate _, string dir)
    {
        this.Dir = dir;
    }

    public static void Start()
    {
        var d = On;
        if (d is null)
        {
            return;
        }
        var run = new CaidaPhoto(default(CaidaPhoto.CtorPrivate), d);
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
        _wait += dt;
        var camp = CampController.Live;
        if (camp is null)
        {
            return _waiting("sin campamento");
        }
        var game = camp.Game;
        if (!game.LoadTimes.ContainsKey("shaders"))
        {
            return _waiting("sombreadores sin cargar");
        }
        _clock += dt;
        if ((_hook is null) || (!D.Identical(game.OnBuildFrame, _hook)))
        {
            System.Action<double> previous = game.OnBuildFrame;
            _hook = (double dt2) =>
            {
                if (previous is { } t1_) t1_(dt2);
                if (_eye is not null)
                {
                    game.FollowOverride(_eye, D.Also((_look - _eye), o2_ => { o2_.Normalize(); }), 1.0);
                }
                else
                {
                    game.FollowOverride(null, null, 0.0);
                }
            };
            game.OnBuildFrame = _hook;
        }
        var w = game.FlightWorld;
        var r = game.LocalState.Rider;
        double t = _clock - _at;
        switch (_phase)
        {
            case 0:
                if (_clock > 3L)
                {
                    _shot("00_primeros_pasos");
                }
                if (_clock < 12L)
                {
                    return true;
                }
                if (game.LocalState.Mounted)
                {
                    return _waiting("montado en el ave");
                }
                (Vector3, Vector3)? flat = _flatSpot(w, r.Position);
                if (flat is null)
                {
                    return _fail("Sin llano a < 600 u.");
                }
                _spot = flat.Value.Item1;
                _dir = flat.Value.Item2;
                var up = _spot.Normalized();
                // La fogata 0,6 u delante de donde se para (al alcance de la E).
                var f = (_spot + (_tangentTo(up, _dir) * 0.6)).Normalized();
                _fire = f * w.SurfaceRadius(f);
                camp.PlaceForProbe(Items.Fogata, _fire);
                _next(1L);
                break;
            case 1:
                _stand(w, r, _spot);
                if (game.FirstPersonAmount > 0.01)
                {
                    game.Zoom(40.0);
                    return true;
                }
                // Mira la fogata desde atrás del viajero (la mira de la E sale
                // de la cámara).
                var up2 = _spot.Normalized();
                var fw = _tangentTo(up2, _dir);
                var side = up2.Cross(fw);
                side.Normalize();
                // Desde arriba y de lado: detrás de la fogata solo hay suelo (un
                // arbusto en la línea de la vista se queda con la mira).
                _eye = r.Position - (fw * 0.3) + (side * 0.6) + (up2 * 1.1);
                _look = _fire + (up2 * 0.02);
                if (D.Floor((t * 2L)) != D.Floor(((t - dt) * 2L)))
                {
                    _log(($"t {D.ToStringAsFixed(t, 1L)}: cámara a " + $"{D.ToStringAsFixed(game.CameraPosition.DistanceTo(_fire), 2L)} u " + $"de la fogata, viajero a {D.ToStringAsFixed(r.Position.DistanceTo(_fire), 2L)} u, " + $"suelo {D.S(r.IsGrounded)}, aviso «{D.S(((string)(object)camp.Prompt.Value))}»."));
                }
                if (t > 2.5)
                {
                    _shot("01_fogata_aviso_fijar");
                }
                if (t < 3L)
                {
                    return true;
                }
                var fires = camp.Placed.Where((PlacedRecord p) => p.Type == Items.Fogata);
                _log(($"Fogatas: {D.S(D.Build(new DartList<string>(), l3_ =>
                {
                    foreach (var p in fires)
                    {
                        l3_.Add(D.ToStringAsFixed(p.Position.DistanceTo(_fire), 2L));
                    }
                }))} u de la pedida; " + $"aviso: «{D.S(((string)(object)camp.Prompt.Value))}»."));
                bool ok = camp.FixRespawnHere();
                _log(($"R mirando la fogata: {(ok ? "la fijó" : "NO la miraba")}; " + $"reaparición: {((camp.RespawnSpot is null) ? "el prado" : $"fogata a {D.ToStringAsFixed(camp.RespawnSpot.Position.DistanceTo(_fire), 2L)} u")}."));
                _next(2L);
                break;
            case 2:
                _stand(w, r, _spot);
                if (t > 0.5)
                {
                    _shot("02_fogata_fijada");
                }
                if (t < 2L)
                {
                    return true;
                }
                // Prueba de 25 m: arriba de un punto a 12 u de la fogata.
                _eye = null;
                _hp = game.Health.Value;
                _dropFrom(w, r, 12.0, 25.0);
                _log($"Cae de 25 m con {D.ToStringAsFixed(_hp, 0L)} de vida.");
                _next(3L);
                break;
            case 3:
                if (!r.IsGrounded)
                {
                    if (t > 8L)
                    {
                        return _fail("No aterrizó.");
                    }
                    return true;
                }
                _log(($"Aterrizó: cayó {D.ToStringAsFixed((game.LastFallDrop * HealthTuning.MetersPerUnit), 1L)} m; " + $"vida {D.ToStringAsFixed(_hp, 0L)} → {D.ToStringAsFixed(game.Health.Value, 0L)}."));
                _next(4L);
                break;
            case 4:
                if (t > 0.6)
                {
                    _shot("03_vida_tras_25m");
                }
                if (t < 1.2)
                {
                    return true;
                }
                // Prueba de 80 m, herido por la de 25 m (75 de vida): mata y
                // reaparece en la fogata (sano no mataría: solo 100 m, §14.1).
                _dropFrom(w, r, 14.0, 80.0);
                _log("Cae de 80 m.");
                _next(5L);
                break;
            case 5:
                if (D.R(game.Whiteout.Value) > 0.6)
                {
                    _shot("04_fundido");
                }
                if (game.Health.IsDead)
                {
                    _hp = 0.0;
                }
                if (t > 3L && (D.R(game.Whiteout.Value) == 0) && r.IsGrounded)
                {
                    double d2 = r.Position.DistanceTo(_fire);
                    _log(($"Reapareció a {D.ToStringAsFixed(d2, 2L)} u de la fogata " + $"({D.ToStringAsFixed((d2 * HealthTuning.MetersPerUnit), 1L)} m), " + $"vida {D.ToStringAsFixed(game.Health.Value, 0L)}."));
                    _next(6L);
                }
                else if (t > 15L)
                {
                    return _fail("No reapareció.");
                }
                break;
            case 6:
                // De costado: el viajero junto a la fogata.
                var up3 = r.Position.Normalized();
                var mid = (r.Position + _fire) * 0.5;
                // Desde atrás del viajero, alto: él y la fogata delante.
                var along = _tangentTo(up3, _fire - r.Position);
                _eye = r.Position - (along * 1.3) + (up3 * 1.0);
                _look = mid + (up3 * 0.1);
                if (t > 1.2)
                {
                    _shot("05_reaparece_en_la_fogata");
                }
                if (t < 1.8)
                {
                    return true;
                }
                // P (`volver_a_la_fogata.md`): a 25 u de la fogata, quieto.
                _eye = null;
                _away = (_spot - (_tangentTo(_spot.Normalized(), _dir) * 25.0)).Normalized();
                _stand(w, r, _away);
                _log(($"A {D.ToStringAsFixed(r.Position.DistanceTo(_fire), 1L)} u de la " + $"fogata, vida {D.ToStringAsFixed(game.Health.Value, 0L)}: P."));
                camp.StartRecall();
                _next(7L);
                break;
            case 7:
                // Quieto mientras canaliza (moverse la corta).
                if (r.Position.DistanceTo(_fire) > 5L)
                {
                    r.Speed = 0.0;
                    r.Mode = MotionMode.Grounded;
                }
                if (t > 1.5)
                {
                    _shot("06_canalizando_P");
                }
                if ((((string)(object)camp.RecallHint.Value) is not null) && (D.Floor((t * 2L)) != D.Floor(((t - dt) * 2L))))
                {
                    _log($"t {D.ToStringAsFixed(t, 1L)}: «{D.S(((string)(object)camp.RecallHint.Value))}».");
                }
                double d = r.Position.DistanceTo(_fire);
                if (d < 5L && (D.R(game.Whiteout.Value) == 0) && t > 1L)
                {
                    _log(($"Llegó con P: a {D.ToStringAsFixed(d, 2L)} u de la fogata " + $"({D.ToStringAsFixed(t, 1L)} s)."));
                    _next(8L);
                }
                else if (t > 20L)
                {
                    return _fail($"P no lo llevó (a {D.ToStringAsFixed(d, 1L)} u).");
                }
                break;
            case 8:
                var up4 = r.Position.Normalized();
                var along2 = _tangentTo(up4, _fire - r.Position);
                _eye = r.Position - (along2 * 1.3) + (up4 * 1.0);
                _look = ((r.Position + _fire) * 0.5) + (up4 * 0.1);
                if (t > 1.2)
                {
                    _shot("07_llego_con_P");
                }
                if (t < 1.8)
                {
                    return true;
                }
                _eye = null;
                _log("Fin.");
                _write("estado.txt", "fin");
                return false;
        }
        return true;
    }

    public void _next(long phase)
    {
        _phase = phase;
        _at = _clock;
    }

    /// <summary>Lo suelta a [meters] m sobre el suelo, [away] u del llano.</summary>
    public void _dropFrom(FlightWorld w, FlightState r, double away, double meters)
    {
        var p = (_spot - (_tangentTo(_spot.Normalized(), _dir) * away)).Normalized();
        var o4_ = r;
        o4_.Position = p * (w.SurfaceRadius(p) + 0.3 + (meters / HealthTuning.MetersPerUnit));
        o4_.Speed = 0.0;
        o4_.Climb = 0.0;
        o4_.Mode = MotionMode.Falling;
        o4_.InWater = false;
    }

    public void _stand(FlightWorld w, FlightState r, Vector3 at)
    {
        var up = at.Normalized();
        var o5_ = r;
        o5_.Position = up * (w.SurfaceRadius(up) + 0.3);
        o5_.Forward = _tangentTo(up, _dir);
        o5_.Speed = 0.0;
        o5_.Mode = MotionMode.Grounded;
        o5_.InWater = false;
    }

    public static Vector3 _tangentTo(Vector3 up, Vector3 dir)
    {
        var o6_ = (dir - (up * dir.Dot(up)));
        o6_.Normalize();
        return o6_;
    }

    /// <summary>Un llano cerca de [from]: 30 u sin agua y con la tierra a ±0,4 u.</summary>
    public (Vector3, Vector3)? _flatSpot(FlightWorld w, Vector3 from)
    {
        var up0 = from.Normalized();
        var t0 = _tangent(up0);
        var b0 = up0.Cross(t0);
        b0.Normalize();
        for (double rad = 0.0; rad < 600L; rad += 8L)
        {
            long n = System.Math.Max(1L, D.Ceil(((2L * System.Math.PI * rad) / 8L)));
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
                    for (double x = -16.0; x <= 4L && worst <= 0.4; x += 2L)
                    {
                        foreach (double y in DartList<double>.Of(new double[] { -4.0, 0.0, 4.0 }))
                        {
                            var q = ((up * h0) + (dir * x) + (side * y)).Normalized();
                            worst = w.IsWater(q) ? 99.0 : System.Math.Max(worst, System.Math.Abs((w.SurfaceRadius(q) - h0)));
                        }
                    }
                    if (worst <= 0.4)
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
        var o7_ = up.Cross((System.Math.Abs(up.Y) < 0.9) ? Vector3.Create(0.0, 1.0, 0.0) : Vector3.Create(1.0, 0.0, 0.0));
        o7_.Normalize();
        return o7_;
    }

    public bool _waiting(string why)
    {
        if (_wait - _waitLog >= 10L)
        {
            _waitLog = _wait;
            _log($"Esperando ({D.ToStringAsFixed(_wait, 0L)} s): {why}.");
        }
        return true;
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
        try
        {
            new DartFile($"{Dir}{DartPlatform.PathSeparator}{file}").WriteAsStringSync(text, mode: append ? DartFileMode.Append : DartFileMode.Write);
        }
        catch (DartFileSystemException)
        {
        }
    }
}
