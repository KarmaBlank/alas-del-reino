// Traducido de features/player/presentation/mano_photo.dart.
#nullable disable
namespace Worldloom.Features.Player.Presentation;
using Inventory = global::Worldloom.Features.Inventory.Domain.Inventory;


/// <summary>
/// `--foto-mano-quieta &lt;carpeta&gt;` (`primera_persona.md` §12, `criaturas.md`
/// §17.10.1): con `--prueba`, en un llano: bayas y un pez en la mano en
/// 1.ª y 3.ª persona; el aviso de cómo se doma con su botón, cerrado con
/// «Entendido» y, otra vez, cerrándose solo (mide cuánto dura); y una
/// carrera con el hacha en 1.ª persona que salta y se desliza, en cámara
/// lenta, con un cuadro cada 0,3 s para la hoja de la mano quieta. Cada
/// vista va a `estado.txt` y lo medido a `medidas.txt`.
/// </summary>
public partial class ManoPhoto
{
    /// <summary>Carpeta de las fotos (null: apagado). La pone `main.dart`.</summary>
    public static string On;
    /// <summary>La salvaje que hace salir el aviso: el Colafarol (#13).</summary>
    public const long WildSpecies = 13;
    /// <summary>Cámara lenta de la carrera con salto.</summary>
    public const double Slow = 0.25;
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
    public System.Action<double> _hook;
    public string _key;
    public double _shownAt = -1.0;
    public double _frameAt = 0.0;
    public double _slideAt = -1.0;
    public long _frame = 0;
    public bool _jumped = false;
    public bool _wasAir = false;
    /// <summary>
    /// Cuánto se mueve la mano (u, alto y de lado) pisando, en el aire y
    /// deslizando.
    /// </summary>
    public readonly DartMap<string, DartList<double>> _range = new DartMap<string, DartList<double>>();
    /// <summary>
    /// Junta cuánto se mueve la mano en cada estado (salteando los
    /// primeros cuadros de cada cambio: el resorte).
    /// </summary>
    public string _lastTag;
    public double _tagAt = 0.0;
    public string _lastShot;

    public struct CtorPrivate { }
    public ManoPhoto(CtorPrivate _, string dir)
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
        var run = new ManoPhoto(default(ManoPhoto.CtorPrivate), d);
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
        var cc = CreatureController.Live;
        var camp = CampController.Live;
        if ((cc is null) || (camp is null))
        {
            return _waiting("sin controladores");
        }
        var game = cc.Game;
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
                // Que el aviso no salga antes de tiempo.
                cc.Codex.TameIntroSeen = true;
                _stand(w, r);
                _log($"1.ª persona: {D.ToStringAsFixed(game.FirstPersonAmount, 2L)}.");
                _next(1L);
                break;
            case 1:
                _stand(w, r);
                if (game.FirstPersonAmount < 0.99)
                {
                    game.Zoom(-40.0);
                    return true;
                }
                if (t < 1L)
                {
                    return true;
                }
                _hold(camp, Items.Baya);
                _next(2L);
                break;
            case 2:
                _stand(w, r);
                if (t > 1.5)
                {
                    _shot("01_bayas_1a_persona");
                }
                if (t < 2L)
                {
                    return true;
                }
                _hold(camp, FishCatalog.All[1].ItemId);
                _next(3L);
                break;
            case 3:
                _stand(w, r);
                if (t > 1.5)
                {
                    _shot("02_pez_1a_persona");
                }
                if (t < 2L)
                {
                    return true;
                }
                game.Zoom(40.0);
                _next(4L);
                break;
            case 4:
                _stand(w, r);
                _closeUp(r);
                if (t > 2L)
                {
                    _shot("03_pez_3a_persona");
                }
                if (t < 2.5)
                {
                    return true;
                }
                _hold(camp, Items.Baya);
                _next(5L);
                break;
            case 5:
                _stand(w, r);
                _closeUp(r);
                if (t > 1.5)
                {
                    _shot("04_bayas_3a_persona");
                }
                if (t < 2L)
                {
                    return true;
                }
                // El aviso: una salvaje delante y la cámara detrás del viajero,
                // mirándola (el aviso pide que esté a la vista).
                _hold(camp, null);
                var sp = CreatureFamilyLib.CodexSpecies.FirstWhere((SpeciesDef s) => s.Number == WildSpecies);
                var at = (_spot + (_dir * 4.0)).Normalized();
                var wild = at * w.SurfaceRadius(at);
                _key = cc.DebugSpawnWild(sp, wild, seed: 1616L);
                var up = _spot.Normalized();
                _eye = r.Position - (_tangentTo(up, _dir) * 2.2) + (up * 1.1);
                _look = wild + (up * 0.3);
                cc.Codex.TameIntroSeen = false;
                _shownAt = -1.0;
                _next(6L);
                break;
            case 6:
                _stand(w, r);
                if (((bool)(object)cc.TameIntro.Value) && _shownAt < 0L)
                {
                    _shownAt = _clock;
                }
                if (_shownAt < 0L)
                {
                    if (t > 15L)
                    {
                        return _fail("El aviso no salió.");
                    }
                    return true;
                }
                if (_clock - _shownAt > 1.2)
                {
                    _shot("05_cartel_con_boton");
                }
                if (_clock - _shownAt < 2L)
                {
                    return true;
                }
                bool closed = cc.CloseTameIntro();
                _log(("Aviso cerrado con «Entendido» a los " + $"{D.ToStringAsFixed((_clock - _shownAt), 1L)} s: " + $"{(closed ? "sí" : "NO")}."));
                _next(7L);
                break;
            case 7:
                _stand(w, r);
                if (t > 0.8)
                {
                    _shot("06_cartel_cerrado");
                }
                if (t < 1.2)
                {
                    return true;
                }
                // Otra vez, y ahora que se cierre solo: otra salvaje, sin
                // confianza y más lejos (si le sube un corazón el aviso se va en
                // 1,5 s, §17.10.1, y no se mediría el tiempo).
                cc.DebugRemoveWild(_key);
                var sp2 = CreatureFamilyLib.CodexSpecies.FirstWhere((SpeciesDef s) => s.Number == WildSpecies);
                var up2 = _spot.Normalized();
                var at2 = (_spot + (_dir * 10.0)).Normalized();
                var wild2 = at2 * w.SurfaceRadius(at2);
                _key = cc.DebugSpawnWild(sp2, wild2, seed: 1717L);
                cc.DebugSetTrust(_key, 0.0);
                _look = wild2 + (up2 * 0.3);
                cc.Codex.TameIntroSeen = false;
                _shownAt = -1.0;
                _next(8L);
                break;
            case 8:
                _stand(w, r);
                if (((bool)(object)cc.TameIntro.Value) && _shownAt < 0L)
                {
                    _shownAt = _clock;
                }
                if (_shownAt >= 0L && (!((bool)(object)cc.TameIntro.Value)))
                {
                    _log(("Sin tocarlo se cerró solo a los " + $"{D.ToStringAsFixed((_clock - _shownAt), 1L)} s."));
                    cc.DebugRemoveWild(_key);
                    _next(9L);
                }
                else if (t > 30L)
                {
                    return _fail("El aviso no se cerró solo en 30 s.");
                }
                break;
            case 9:
                // La carrera con el hacha en 1.ª persona.
                _eye = null;
                _stand(w, r);
                if (game.FirstPersonAmount < 0.99)
                {
                    game.Zoom(-40.0);
                    return true;
                }
                if (t < 1L)
                {
                    return true;
                }
                _hold(camp, Items.Hacha);
                _next(10L);
                break;
            case 10:
                if (t < 1.5)
                {
                    _stand(w, r);
                    return true;
                }
                game.DebugWalk = _tangentTo(r.Position.Normalized(), _dir);
                game.DebugBoost = true;
                if (t < 3.5)
                {
                    return true;
                }
                game.DebugTimeScale = Slow;
                _frame = 0L;
                _frameAt = _clock;
                _jumped = false;
                _wasAir = false;
                _next(11L);
                break;
            case 11:
                game.DebugWalk = _tangentTo(r.Position.Normalized(), _dir);
                bool air = !r.IsGrounded;
                _measure(camp, r.Sliding ? "deslizando" : (air ? "aire" : "suelo"));
                if (t > 0.9 && (!_jumped))
                {
                    _jumped = true;
                    game.DebugJump = true;
                }
                if (air)
                {
                    game.DebugJump = false;
                    _wasAir = true;
                }
                if (_clock - _frameAt >= 0.3)
                {
                    _frameAt = _clock;
                    _frame++;
                    string tag = r.Sliding ? "deslizando" : (air ? "aire" : "suelo");
                    _shot($"salto_{DartString.PadLeft(D.S(_frame), 2L, "0")}_{tag}");
                }
                // Ya aterrizó: corre un poco y se desliza con C.
                if (_wasAir && (!air) && _slideAt < 0L)
                {
                    _slideAt = _clock + 0.8;
                }
                if (_slideAt >= 0L && _clock >= _slideAt)
                {
                    game.CrouchHeld = true;
                }
                if (_slideAt >= 0L && _clock - _slideAt > 2.4)
                {
                    game.CrouchHeld = false;
                    game.DebugWalk = null;
                    game.DebugBoost = false;
                    game.DebugTimeScale = 1.0;
                    foreach (var e in _range.Entries)
                    {
                        var v = ((DartList<double>)(object)e.Value);
                        _log(($"Mano {((string)(object)e.Key)}: se mueve {D.ToStringAsFixed(((v[1] - v[0]) * 1000L), 1L)} mm " + $"de alto y {D.ToStringAsFixed(((v[3] - v[2]) * 1000L), 1L)} mm de lado " + $"({D.ToInt(v[4])} cuadros)."));
                    }
                    _log("Fin.");
                    _write("estado.txt", "fin");
                    return false;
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

    public void _measure(CampController camp, string tag)
    {
        var s = camp.DebugHandSway;
        if (s is null)
        {
            return;
        }
        if (tag != _lastTag)
        {
            _lastTag = tag;
            _tagAt = _clock;
        }
        if (_clock - _tagAt < (0.25 / Slow) * 0.25 + 0.06)
        {
            return;
        }
        var v = _range.PutIfAbsent(tag, () => DartList<double>.Of(new double[]
        {
            DartDouble.Infinity,
            -DartDouble.Infinity,
            DartDouble.Infinity,
            -DartDouble.Infinity,
            0.0,
        }));
        v[0] = System.Math.Min(v[0], s.Y);
        v[1] = System.Math.Max(v[1], s.Y);
        v[2] = System.Math.Min(v[2], s.X);
        v[3] = System.Math.Max(v[3], s.X);
        v[4]++;
    }

    /// <summary>[item] en la última casilla de la barra, elegida (null: vacía).</summary>
    public void _hold(CampController camp, string item)
    {
        const long slot = 7;
        camp.Inventory.Slots[slot] = (item is null) ? (ItemStack)(null) : (ItemStack)(new ItemStack(item, 6L));
        camp.Select(slot);
    }

    /// <summary>
    /// Cámara cerca, de costado (la derecha del viajero) y un poco
    /// adelante: se ve la mano que ofrece.
    /// </summary>
    public void _closeUp(FlightState r)
    {
        var up = r.Position.Normalized();
        var f = (r.Forward - (up * r.Forward.Dot(up)));
        f.Normalize();
        var right = f.Cross(up);
        right.Normalize();
        _eye = r.Position + (right * 1.0) + (f * 0.45) + (up * 0.25);
        _look = r.Position + (f * 0.12) + (up * 0.15);
    }

    public void _stand(FlightWorld w, FlightState r)
    {
        var up = _spot.Normalized();
        var o3_ = r;
        o3_.Position = up * (w.SurfaceRadius(up) + 0.3);
        o3_.Forward = _tangentTo(up, _dir);
        o3_.Speed = 0.0;
        o3_.Mode = MotionMode.Grounded;
        o3_.InWater = false;
    }

    public static Vector3 _tangentTo(Vector3 up, Vector3 dir)
    {
        var o4_ = (dir - (up * dir.Dot(up)));
        o4_.Normalize();
        return o4_;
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
                    for (double x = -4.0; x <= 30L && worst <= 0.4; x += 2L)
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
        var o5_ = up.Cross((System.Math.Abs(up.Y) < 0.9) ? Vector3.Create(0.0, 1.0, 0.0) : Vector3.Create(1.0, 0.0, 0.0));
        o5_.Normalize();
        return o5_;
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
