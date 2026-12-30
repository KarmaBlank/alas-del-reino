// Traducido de features/flight/presentation/vadeo_photo.dart.
#nullable disable
namespace Worldloom.Features.Flight.Presentation;
using Inventory = global::Worldloom.Features.Inventory.Domain.Inventory;


/// <summary>
/// `--foto-vadeo &lt;carpeta&gt;` (`pesca_y_cocina.md` §5.4.2): con `--prueba`,
/// busca una costa de mar que baje de a poco, pone al viajero con la
/// espada en la mano a cada hondura (tobillo, rodilla, cintura, nadando y
/// en la playa a ras del agua) y saca la foto de costado, cerca de las
/// piernas. Después camina del seco al hondo y vuelve, anotando cada
/// cambio de estado. Cada vista se anuncia en `estado.txt` y lo medido
/// va a `medidas.txt`.
/// </summary>
public partial class VadeoPhoto
{
    /// <summary>Carpeta de las fotos (null: apagado). La pone `main.dart`.</summary>
    public static string Dir;
    public static VadeoPhoto _run;
    /// <summary>Las vistas: (nombre, hondura buscada en u; −1: la playa a ras).</summary>
    public static readonly DartList<(string, double)> _views = DartList<(string, double)>.Unmodifiable(new (string, double)[]
    {
        ("0_banco_de_arena", -2.0),
        ("1_playa_a_ras_del_mar", -1.0),
        ("1b_playa_con_oleaje", -3.0),
        ("2_agua_al_tobillo", 0.05),
        ("3_vadeo_rodilla", 0.16),
        ("4_vadeo_cintura", 0.26),
        ("5_nadando", 0.6),
    });
    public double _clock = 0.0;
    public double _at = 0.0;
    public long _phase = 0;
    public long _view = 0;
    public bool _leftFirst = false;
    public System.Action<double> _hook;
    public Vector3 _eye;
    public Vector3 _look;
    /// <summary>La costa: un punto en tierra a ras del mar y hacia dónde baja.</summary>
    public Vector3 _beach;
    /// <summary>La costa: un punto en tierra a ras del mar y hacia dónde baja.</summary>
    public Vector3 _toSea;
    /// <summary>Hacia el agua en la vista de ahora (la cámara mira desde ahí).</summary>
    public Vector3 _viewSea;
    public WaterStance _lastStance;
    public bool? _lastAfloat;
    public double _walkFrom = 0.0;
    public long _changes = 0;
    public string _lastShot;

    public struct CtorPrivate { }
    public VadeoPhoto(CtorPrivate _)
    {
    }

    public static void Start()
    {
        if ((Dir is null) || (_run is not null))
        {
            return;
        }
        var run = _run = new VadeoPhoto(default(VadeoPhoto.CtorPrivate));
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
            };
            game.OnBuildFrame = _hook;
        }
        var w = game.FlightWorld;
        var rider = game.LocalState.Rider;
        switch (_phase)
        {
            case 0:
                if (_clock < 12L || game.LocalState.Mounted)
                {
                    return true;
                }
                if (game.FirstPersonAmount > 0.01)
                {
                    if (!_leftFirst)
                    {
                        _leftFirst = true;
                        game.Zoom(1.0);
                    }
                    return true;
                }
                if (((bool)(object)camp.HudVisible.Value))
                {
                    camp.HudVisible.Value = false;
                }
                if (game.Weather is { } t3_) t3_.Force(0.0, game.WorldTime - 60L);
                var inv = camp.Inventory;
                if (inv.Count(CombatItems.Espada) == 0)
                {
                    inv.Add(CombatItems.Espada, 1L);
                }
                long? slot = inv.BringToBar(CombatItems.Espada, swapWith: () => D.L(camp.Selected.Value));
                if (slot is not null)
                {
                    camp.Select(slot.Value);
                }
                (Vector3, Vector3)? c = _coast(w, rider.Position);
                if (c is null)
                {
                    return _fail("Sin costa de mar que baje de a poco.");
                }
                _beach = c.Value.Item1;
                _toSea = c.Value.Item2;
                var b = _beach.Normalized();
                _log(($"Costa: la playa a {D.ToStringAsFixed((w.SurfaceRadius(b) - w.SeaRadius), 3L)} " + $"u sobre el mar; oleaje {D.ToStringAsFixed(w.Sampler.Swell(b.X, b.Y, b.Z), 3L)}."));
                _profile(w);
                _next(1L);
                break;
            case 1:
                // Cada vista: ponerlo, esperar que se asiente y sacar.
                var (name, depth) = _views[_view];
                double t = _clock - _at;
                if (t < 0.05)
                {
                    _viewSea = _toSea;
                    Vector3 at = (depth < (-2.5)) ? _surfBeach(w, rider.Position) : (depth < (-1.5)) ? _sandbar(w, rider.Position) : ((depth < 0L) ? _beach : _spotAt(w, depth));
                    if (at is null)
                    {
                        _log($"{name}: no hay agua de {D.ToStringAsFixed(depth, 2L)} u en la costa.");
                        _advance();
                        return true;
                    }
                    var d = at.Normalized();
                    rider.Position = d * (w.SurfaceRadius(d) + 0.12);
                    rider.Forward = _side(d);
                    rider.Speed = 0.0;
                    rider.Climb = 0.0;
                    rider.Mode = MotionMode.Grounded;
                    rider.Stance = WaterStance.Walk;
                    rider.StanceHeld = 0.0;
                    rider.WadeDepth = 0.0;
                }
                // De costado, a la altura de las piernas.
                var up = rider.Position.Normalized();
                var feet = rider.Position - (up * 0.12);
                _look = feet + (up * 0.18);
                _eye = feet + (_viewSea * 1.6) + (up * 0.3) - (rider.Forward * 0.2);
                if (t > 2.5 && (_lastShot != name))
                {
                    _shot(name);
                    _measure(name, w, rider);
                }
                if (t > 3.2)
                {
                    _advance();
                }
                break;
            case 2:
                // Camina del seco al hondo y vuelve: cada cambio de estado.
                double t2 = _clock - _at;
                if (t2 < 0.05)
                {
                    var d = _beach.Normalized();
                    rider.Position = d * (w.SurfaceRadius(d) + 0.12);
                    rider.Forward = _toSea.Clone();
                    rider.Speed = 0.0;
                    rider.Mode = MotionMode.Grounded;
                    _eye = null;
                    _lastStance = null;
                    _changes = 0L;
                    _walkFrom = 0.0;
                }
                bool back = t2 > 9L;
                game.DebugWalk = (back ? -_toSea : _toSea) * 0.5;
                if ((_lastStance != rider.Stance) || (_lastAfloat != rider.Afloat))
                {
                    if (_lastStance is not null)
                    {
                        _changes++;
                        _log(($"Caminando ({(back ? "vuelve" : "entra")}): a los " + $"{D.ToStringAsFixed((t2 - _walkFrom), 2L)} s, {rider.Stance.EnumName}" + $"{(rider.Afloat ? " (flota)" : "")}, hondura " + $"{D.ToStringAsFixed(rider.WadeDepth, 3L)} u."));
                    }
                    _lastStance = rider.Stance;
                    _lastAfloat = rider.Afloat;
                }
                if (t2 > 18L)
                {
                    game.DebugWalk = null;
                    _log($"Caminando: {_changes} cambios de estado en total.");
                    _write("estado.txt", "fin");
                    return false;
                }
                break;
        }
        return true;
    }

    /// <summary>La hondura del agua en [d] (0 en tierra).</summary>
    public static double _depth(PlanetFlightWorld w, Vector3 d)
    {
        return w.IsWater(d) ? w.SurfaceRadius(d) - w.FloorRadius(d) : 0.0;
    }

    /// <summary>
    /// Lo que se ve y lo que mide: hondura, estado, el agua dibujada contra
    /// los pies.
    /// </summary>
    public void _measure(string name, PlanetFlightWorld w, FlightState rider)
    {
        var d = rider.Position.Normalized();
        double r = w.SeaRadius;
        double feet = rider.Position.Length - 0.12;
        double swell = w.Sampler.Swell(d.X, d.Y, d.Z);
        double wave = w.SurfaceRadius(d) - r;
        _log(($"{name}: hondura {D.ToStringAsFixed(_depth(w, d), 3L)} u, " + $"estado {rider.Stance.EnumName}{(rider.Afloat ? " (flota)" : "")}, " + $"en el agua {D.S(rider.InWater)}; pies a {D.ToStringAsFixed((feet - r), 3L)} u " + $"del nivel del mar, el agua dibujada a {D.ToStringAsFixed(wave, 3L)} " + $"(oleaje {D.ToStringAsFixed(swell, 3L)})."));
    }

    /// <summary>
    /// Una playa que da al mar abierto (oleaje ≥ 0,3): tierra a ≤ 0,15 u
    /// sobre el mar con agua a 1,5 u. Ahí las olas (hasta ±1,2 u) tapaban la
    /// arena; anota cuánto suben ahora a 1, 2 y 4 u mar adentro.
    /// </summary>
    public Vector3 _surfBeach(PlanetFlightWorld w, Vector3 from)
    {
        var up = from.Normalized();
        var t = _tangent(up);
        var b = up.Cross(t);
        b.Normalize();
        double r = w.SeaRadius;
        // Grueso cada 25 u (oleaje entre 0,3 y 0,95: cerca de una costa
        // abierta) y, en cada candidato, fino cada 1 u.
        for (double rad = 0.0; rad < 6000L; rad += 25L)
        {
            long n = System.Math.Max(1L, D.Ceil(((2L * System.Math.PI * rad) / 25L)));
            for (long k = 0; k < n; k++)
            {
                double a = (2L * System.Math.PI * k) / n;
                var c = from + (t * (rad * System.Math.Cos(a))) + (b * (rad * System.Math.Sin(a)));
                var cn = c.Normalized();
                double cs = w.Sampler.Swell(cn.X, cn.Y, cn.Z);
                if (cs < 0.3 || cs > 0.95)
                {
                    continue;
                }
                for (long fi = -12; fi <= 12; fi++)
                {
                    for (long fj = -12; fj <= 12; fj++)
                    {
                        var p = (c + (t * (double)fi) + (b * (double)fj)).Normalized();
                        if (w.Sampler.Swell(p.X, p.Y, p.Z) < 0.3)
                        {
                            continue;
                        }
                        if (w.IsWater(p))
                        {
                            continue;
                        }
                        double h = w.SurfaceRadius(p) - r;
                        if (h < 0L || h > 0.15)
                        {
                            continue;
                        }
                        var pt = p * w.SurfaceRadius(p);
                        for (long j = 0; j < 8; j++)
                        {
                            double ang = (j * System.Math.PI) / 4L;
                            var o = (t * System.Math.Cos(ang)) + (b * System.Math.Sin(ang));
                            if (!w.IsWater((pt + (o * 1.5)).Normalized()))
                            {
                                continue;
                            }
                            double sw = w.Sampler.Swell(p.X, p.Y, p.Z);
                            DartList<string> parts = new DartList<string>();
                            foreach (double s in DartList<double>.Of(new double[] { 1.0, 2.0, 4.0 }))
                            {
                                var q = (pt + (o * s)).Normalized();
                                double dd = w.IsWater(q) ? r - w.FloorRadius(q) : 0.0;
                                parts.Add(($"a {D.S(s)} u (hondura {D.ToStringAsFixed(dd, 2L)}): " + $"±{D.ToStringAsFixed((w.Waves.MaxHeight * w.Sampler.Swell(q.X, q.Y, q.Z) * SeaWaves.Shore(dd)), 3L)}"));
                            }
                            _log(($"Playa con oleaje: a {D.ToStringAsFixed(rad, 0L)} u, la arena a " + $"{D.ToStringAsFixed(h, 3L)} u sobre el mar, oleaje {D.ToStringAsFixed(sw, 2L)}; " + $"sin apagar, las olas llegaban a ±{D.ToStringAsFixed((w.Waves.MaxHeight * sw), 2L)} u. " + $"Ahora: {parts.Join("; ")}."));
                            var o4_ = (o - (up * o.Dot(up)));
                            o4_.Normalize();
                            _viewSea = o4_;
                            return pt;
                        }
                    }
                }
            }
        }
        return null;
    }

    /// <summary>
    /// Un banco de arena angosto: tierra a ≤ 0,15 u sobre el mar con agua a
    /// los dos lados a ≤ 1 u (como la orilla de las fotos de la pesca).
    /// </summary>
    public Vector3 _sandbar(PlanetFlightWorld w, Vector3 from)
    {
        var up = from.Normalized();
        var t = _tangent(up);
        var b = up.Cross(t);
        b.Normalize();
        double r = w.SeaRadius;
        for (double rad = 0.0; rad < 2500L; rad += 2L)
        {
            long n = System.Math.Max(1L, D.Ceil(((2L * System.Math.PI * rad) / 2L)));
            for (long k = 0; k < n; k++)
            {
                double a = (2L * System.Math.PI * k) / n;
                var p = (from + (t * (rad * System.Math.Cos(a))) + (b * (rad * System.Math.Sin(a)))).Normalized();
                if (w.IsWater(p))
                {
                    continue;
                }
                double h = w.SurfaceRadius(p) - r;
                if (h < 0L || h > 0.15)
                {
                    continue;
                }
                var pt = p * w.SurfaceRadius(p);
                for (long j = 0; j < 4; j++)
                {
                    double ang = (j * System.Math.PI) / 4L;
                    var o = (t * System.Math.Cos(ang)) + (b * System.Math.Sin(ang));
                    if (w.IsWater((pt + (o * 1.0)).Normalized()) && w.IsWater((pt - (o * 1.0)).Normalized()))
                    {
                        DartList<double> c = new DartList<double>();
                        foreach (double dx in DartList<double>.Of(new double[] { -0.3, 0.3 }))
                        {
                            foreach (double dy in DartList<double>.Of(new double[] { -0.3, 0.3 }))
                            {
                                var q = (pt + (t * dx) + (b * dy)).Normalized();
                                c.Add(w.FloorRadius(q) - r);
                            }
                        }
                        _log(($"Banco de arena: a {D.ToStringAsFixed(rad, 0L)} u, el suelo a " + $"{D.ToStringAsFixed(h, 3L)} u sobre el mar; las esquinas de una " + $"celda de 0,6 u: {c.Map((System.Func<double, string>)((double e) => D.ToStringAsFixed(e, 2L))).Join(" ")} " + $"(promedio {D.ToStringAsFixed((c.Reduce((double x, double y) => x + y) / 4L), 3L)})."));
                        var o5_ = (o - (up * o.Dot(up)));
                        o5_.Normalize();
                        _viewSea = o5_;
                        return pt;
                    }
                }
            }
        }
        return null;
    }

    /// <summary>La hondura a lo largo de la costa, para el registro.</summary>
    public void _profile(PlanetFlightWorld w)
    {
        DartList<string> parts = new DartList<string>();
        for (double s = 0.0; s <= 8L; s += 0.5)
        {
            var d = (_beach + (_toSea * s)).Normalized();
            parts.Add($"{D.ToStringAsFixed(s, 1L)}:{D.ToStringAsFixed(_depth(w, d), 2L)}");
        }
        _log($"Perfil (u desde la playa: hondura): {parts.Join(" ")}");
    }

    /// <summary>El primer punto hacia el mar con [depth] de hondura (± 0,03).</summary>
    public Vector3 _spotAt(PlanetFlightWorld w, double depth)
    {
        for (double s = 0.0; s <= 12L; s += 0.05)
        {
            var p = _beach + (_toSea * s);
            double dd = _depth(w, p.Normalized());
            if (System.Math.Abs((dd - depth)) < 0.03)
            {
                return p;
            }
        }
        return null;
    }

    /// <summary>La derecha de quien mira al mar.</summary>
    public Vector3 _side(Vector3 up)
    {
        var o6_ = up.Cross(_viewSea);
        o6_.Normalize();
        return o6_;
    }

    /// <summary>
    /// Una costa de mar (no lago) cerca de [from]: tierra a ≤ 0,15 u sobre
    /// el mar y, hacia un lado, agua que baja de a poco hasta ≥ 0,7 u en
    /// 3–10 u.
    /// </summary>
    public (Vector3, Vector3)? _coast(PlanetFlightWorld w, Vector3 from)
    {
        var up = from.Normalized();
        var t = _tangent(up);
        var b = up.Cross(t);
        b.Normalize();
        double r = w.SeaRadius;
        for (double rad = 0.0; rad < 2000L; rad += 4L)
        {
            long n = System.Math.Max(1L, D.Ceil(((2L * System.Math.PI * rad) / 4L)));
            for (long k = 0; k < n; k++)
            {
                double a = (2L * System.Math.PI * k) / n;
                var p = (from + (t * (rad * System.Math.Cos(a))) + (b * (rad * System.Math.Sin(a)))).Normalized();
                if (w.IsWater(p))
                {
                    continue;
                }
                double h = w.SurfaceRadius(p) - r;
                if (h < 0L || h > 0.15)
                {
                    continue;
                }
                if (w.Sampler.LakeLevel(p.X, p.Y, p.Z) is not null)
                {
                    continue;
                }
                var pt = p * w.SurfaceRadius(p);
                for (long j = 0; j < 8; j++)
                {
                    double ang = (j * System.Math.PI) / 4L;
                    var o = (t * System.Math.Cos(ang)) + (b * System.Math.Sin(ang));
                    double last = 0.0;
                    bool ok = true;
                    bool deep = false;
                    for (double s = 0.5; s <= 10L && ok && (!deep); s += 0.25)
                    {
                        var q = (pt + (o * s)).Normalized();
                        double dd = _depth(w, q);
                        if (s > 1.5 && dd <= 0L)
                        {
                            ok = false;
                        }
                        if (dd < last - 0.05)
                        {
                            ok = false;
                        }
                        last = System.Math.Max(last, dd);
                        if (dd >= 0.7)
                        {
                            deep = s >= 3L;
                        }
                    }
                    if (ok && deep)
                    {
                        return (pt, D.Also((o - (up * o.Dot(up))), o7_ => { o7_.Normalize(); }));
                    }
                }
            }
        }
        return null;
    }

    public static Vector3 _tangent(Vector3 up)
    {
        Vector3 a = (System.Math.Abs(up.X) < 0.9) ? Vector3.Create(1.0, 0.0, 0.0) : Vector3.Create(0.0, 0.0, 1.0);
        var o8_ = (a - (up * a.Dot(up)));
        o8_.Normalize();
        return o8_;
    }

    public void _advance()
    {
        _view++;
        _at = _clock;
        if (_view >= _views.Length)
        {
            _next(2L);
        }
    }

    public void _next(long phase)
    {
        _phase = phase;
        _at = _clock;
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
