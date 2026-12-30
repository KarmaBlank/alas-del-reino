// Traducido de features/camp/presentation/semillas_photo.dart.
#nullable disable
namespace Worldloom.Features.Camp.Presentation;


/// <summary>
/// `--foto-semillas &lt;carpeta&gt;` (`recursos.md` §5.16): con `--prueba`, en
/// un llano: una bellota en la mano (1.ª persona), el fantasma del brote
/// con «Clic  Plantar», el brote recién plantado (y regado), las etapas
/// con el reloj del mundo adelantado (también a mitad de cada paso entre
/// etapas) y el árbol adulto, que se tala a hachazos y suelta semillas.
/// Cada vista va a `estado.txt` y lo medido a `medidas.txt`.
/// </summary>
public partial class SemillasPhoto
{
    /// <summary>Carpeta de las fotos (null: apagado). La pone `main.dart`.</summary>
    public static string On;
    /// <summary>Las etapas que se fotografían (fracción del crecimiento) y su nombre.</summary>
    public static readonly DartList<(double, string)> _stages = DartList<(double, string)>.Unmodifiable(new (double, string)[]
    {
        (0.15, "04_etapa_brote"),
        (0.25, "05_paso_brote_a_arbolito"),
        (0.45, "06_etapa_arbolito"),
        (0.85, "07_arbolito_grande"),
        (0.97, "08_paso_a_arbol"),
        (1.0, "09_arbol_adulto"),
    });
    public readonly string Dir;
    public double _clock = 0.0;
    public double _at = 0.0;
    public double _wait = 0.0;
    public double _waitLog = 0.0;
    public long _phase = 0;
    public long _stage = 0;
    public long _hits = 0;
    public Vector3 _eye;
    public Vector3 _look;
    public Vector3 _spot;
    public Vector3 _dir;
    public System.Action<double> _hook;
    public PlantedTree _tree;
    public double _fellAt = -1.0;
    public long _logged = -1;
    public string _lastShot;

    public struct CtorPrivate { }
    public SemillasPhoto(CtorPrivate _, string dir)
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
        var run = new SemillasPhoto(default(SemillasPhoto.CtorPrivate), d);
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
                camp.DebugHold(TreeSeeds.Bellota, 5L);
                _next(1L);
                break;
            case 1:
                // La bellota en la mano, en 1.ª persona.
                _stand(w, r, _spot);
                if (game.FirstPersonAmount < 0.99)
                {
                    game.Zoom(-40.0);
                    return true;
                }
                if (t > 2L)
                {
                    _shot("01_semilla_en_la_mano");
                }
                if (t < 2.6)
                {
                    return true;
                }
                _next(2L);
                break;
            case 2:
                // El fantasma del brote y el aviso, en 3.ª persona.
                _stand(w, r, _spot);
                if (game.FirstPersonAmount > 0.01)
                {
                    game.Zoom(40.0);
                    return true;
                }
                var up = _spot.Normalized();
                var fw = _tangentTo(up, _dir);
                var side = up.Cross(fw);
                side.Normalize();
                var ghost = r.Position + (fw * 0.6);
                _eye = r.Position - (fw * 0.4) + (side * 0.7) + (up * 0.55);
                _look = ghost + (up * 0.03);
                if (t > 1.5)
                {
                    _shot("02_plantar_fantasma");
                }
                if (t < 2L)
                {
                    return true;
                }
                _log($"Aviso: «{D.S(((string)(object)camp.Prompt.Value))}».");
                camp.Use();
                _next(3L);
                break;
            case 3:
                _stand(w, r, _spot);
                var list = camp.Planted.ToList();
                if (list.IsEmpty)
                {
                    if (t > 3L)
                    {
                        return _fail("No se plantó.");
                    }
                    return true;
                }
                _tree = ((PlantedTree)(object)list.Last);
                var tr = _tree;
                _log(($"Plantado: especie {tr.Kind}, a " + $"{D.ToStringAsFixed(tr.Position.DistanceTo(r.Position), 2L)} u; " + $"quedan {((camp.InHand is { } t3_ ? ((long?)t3_.Count) : default(long?)) ?? 0)} bellotas en la mano."));
                // Regado: crece a ritmo 1 mientras está mojado.
                bool watered = camp.WaterSapling(tr.Id);
                _log($"Regado: {D.S(watered)}.");
                _next(4L);
                break;
            case 4:
                _stand(w, r, _spot);
                _closeUp(_tree, 0.22);
                if (t > 1.2)
                {
                    _shot("03_brote_recien_plantado");
                }
                if (t < 1.8)
                {
                    return true;
                }
                _log($"Mojado ahora: {D.S(_tree.WetAt(camp.WorldAge))}.");
                _next(5L);
                break;
            case 5:
                // Las etapas: adelanta el reloj hasta la que sigue.
                var tr2 = _tree;
                _standAway(w, r);
                var (goal, name) = _stages[_stage];
                if (_logged != _stage)
                {
                    _logged = _stage;
                    long guard = 0;
                    while (tr2.Growth(camp.WorldAge) < goal - 1e-6 && guard++ < 4000)
                    {
                        camp.DebugAdvanceAge(2.0);
                    }
                    (double Sprout, double Tree) look2 = tr2.Look(camp.WorldAge);
                    _log(($"{name}: crecimiento " + $"{D.ToStringAsFixed((tr2.Growth(camp.WorldAge) * 100L), 1L)} %, " + $"etapa {tr2.Stage(camp.WorldAge).EnumName}, brote " + $"{D.ToStringAsFixed(look2.Sprout, 2L)}, árbol " + $"{D.ToStringAsFixed(look2.Tree, 2L)}."));
                }
                (double Sprout, double Tree) look = tr2.Look(camp.WorldAge);
                _closeUp(tr2, System.Math.Max(0.22, look.Tree * 7L));
                if (t > 1.2)
                {
                    _shot(name);
                }
                if (t < 1.8)
                {
                    return true;
                }
                _stage++;
                if (_stage < _stages.Length)
                {
                    _next(5L);
                }
                else
                {
                    _next(6L);
                }
                break;
            case 6:
                // A hachazos, como uno del mundo.
                var tr3 = _tree;
                var up2 = tr3.Position.Normalized();
                var fw2 = _tangentTo(up2, _dir);
                var stand = tr3.Position - (fw2 * 0.45);
                _stand(w, r, stand);
                var side2 = up2.Cross(fw2);
                side2.Normalize();
                _eye = tr3.Position - (fw2 * 3.5) + (side2 * 2.5) + (up2 * 1.6);
                _look = tr3.Position + (up2 * 1.0);
                if (_fellAt < 0L && t > 0.6 + _hits * 0.35)
                {
                    if (!camp.DebugChop(tr3.Id))
                    {
                        if (t > 5L)
                        {
                            return _fail("El adulto no es un nodo de árbol.");
                        }
                        return true;
                    }
                    _hits++;
                    if (_hits == 3)
                    {
                        _shot("10_hachazos");
                    }
                }
                if (_fellAt < 0L && _isFelled(camp, tr3))
                {
                    _fellAt = _clock;
                    _log($"Cayó con {_hits} hachazos.");
                }
                if (_fellAt >= 0L && _clock - _fellAt > 0.8)
                {
                    _shot("11_cae");
                }
                if (_fellAt >= 0L && _clock - _fellAt > 6L)
                {
                    _shot("12_tocon_y_tronco");
                    _log($"Semillas en el suelo: {D.S(camp.SeedDrops)}.");
                    _next(7L);
                }
                if (t > 30L)
                {
                    return _fail($"No cayó en 30 s ({_hits} hachazos).");
                }
                break;
            case 7:
                if (t < 1L)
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

    public bool _isFelled(CampController camp, PlantedTree tr)
    {
        return !camp.TreeStandingDebug(tr.Id);
    }

    /// <summary>La cámara de costado mirando el plantado, a [size] u de alto.</summary>
    public void _closeUp(PlantedTree tr, double size)
    {
        var up = tr.Position.Normalized();
        var fw = _tangentTo(up, _dir);
        var side = up.Cross(fw);
        side.Normalize();
        // Desde arriba del pasto (el brote mide ~0,22 u).
        double d = 0.45 + size * 0.9;
        // Chico, casi desde arriba: el pasto del prado lo tapa de costado.
        double high = (size < 0.3) ? 0.75 : 0.3;
        _eye = tr.Position - (fw * d * 0.5) + (side * d * 0.5) + (up * (high + size * 0.45));
        _look = tr.Position + (up * (size * 0.4));
    }

    public void _next(long phase)
    {
        _phase = phase;
        _at = _clock;
    }

    /// <summary>El viajero a un lado, fuera de cuadro.</summary>
    public void _standAway(FlightWorld w, FlightState r)
    {
        var up = _spot.Normalized();
        var fw = _tangentTo(up, _dir);
        _stand(w, r, _spot - (fw * 3.0));
    }

    public void _stand(FlightWorld w, FlightState r, Vector3 at)
    {
        var up = at.Normalized();
        var o4_ = r;
        o4_.Position = up * (w.SurfaceRadius(up) + 0.3);
        o4_.Forward = _tangentTo(up, _dir);
        o4_.Speed = 0.0;
        o4_.Mode = MotionMode.Grounded;
        o4_.InWater = false;
    }

    public static Vector3 _tangentTo(Vector3 up, Vector3 dir)
    {
        var o5_ = (dir - (up * dir.Dot(up)));
        o5_.Normalize();
        return o5_;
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
                    // Sin nada sólido donde va el árbol.
                    if (worst <= 0.4 && (w.ObstaclePush((up * h0) + (dir * 0.6) + (up * 0.3), 1.2) is null))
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
        var o6_ = up.Cross((System.Math.Abs(up.Y) < 0.9) ? Vector3.Create(0.0, 1.0, 0.0) : Vector3.Create(1.0, 0.0, 0.0));
        o6_.Normalize();
        return o6_;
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
