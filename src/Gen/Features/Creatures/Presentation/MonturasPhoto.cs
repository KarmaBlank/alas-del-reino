// Traducido de features/creatures/presentation/monturas_photo.dart.
#nullable disable
namespace Worldloom.Features.Creatures.Presentation;


/// <summary>
/// `--foto-monturas &lt;carpeta&gt;` (`loop_criaturas.md` §4.2, `criaturas.md`
/// §17.12): con `--prueba`, en un llano, el Caballo alado (#68, raro: pide
/// trigo dorado). Le ofrece bayas (las huele y no las quiere) y trigo («¡Le
/// encanta!»), abre el Códice con las pistas, lo doma, lo monta y galopa
/// con Shift hasta vaciar la estamina (y sigue a su velocidad normal);
/// luego le da un plato de estamina (arco dorado y más largo). Cada vista
/// va a `estado.txt` y lo medido a `medidas.txt`.
/// </summary>
public partial class MonturasPhoto
{
    /// <summary>Carpeta de las fotos (null: apagado). La pone `main.dart`.</summary>
    public static string On;
    public const long Species = 68;
    /// <summary>
    /// `--alas` (`criaturas.md` §17.13): en vez de la doma, montado en el
    /// Caballo alado quieto (las alas nuevas) y luego cayendo desde 25 u
    /// sobre el llano: abre las alas y baja planeando.
    /// </summary>
    public static bool Alas = false;
    public readonly string Dir;
    public double _maxSink = 0.0;
    public double _glideFrom = 0.0;
    public Vector3 _launch;
    public bool _sawGlide = false;
    public double _clock = 0.0;
    public double _at = 0.0;
    public double _wait = 0.0;
    public double _waitLog = 0.0;
    public long _phase = 0;
    public long _party = 0;
    public bool _offered = false;
    public Vector3 _eye;
    public Vector3 _look;
    public Vector3 _spot;
    public Vector3 _dir;
    public Vector3 _lastPos;
    public System.Action<double> _hook;
    public string _key;
    public double _speedSum = 0.0;
    public double _speedN = 0.0;
    public readonly DartList<double> _fps = new DartList<double>();
    public string _lastShot;

    public struct CtorPrivate { }
    public MonturasPhoto(CtorPrivate _, string dir)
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
        var run = new MonturasPhoto(default(MonturasPhoto.CtorPrivate), d);
        var last = DartDateTime.Now();
        DartTimer.Periodic(new DartDuration(milliseconds: 16L), (DartTimer t) =>
        {
            var now = DartDateTime.Now();
            double dt = now.Difference(last).InMicroseconds / 1e6;
            last = now;
            double step = D.Clamp((double)dt, 0.0, 0.1);
            if (!(Alas ? run._tickAlas(step) : run._tick(step)))
            {
                t.Cancel();
            }
        });
    }

    public bool _tickAlas(double dt)
    {
        _wait += dt;
        var cc = CreatureController.Live;
        if (cc is null)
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
        if (_clock > 14L)
        {
            _fps.Add(D.R(game.Fps.Value));
        }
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
                if (game.FirstPersonAmount > 0.01)
                {
                    game.Zoom(40.0);
                    return true;
                }
                (Vector3, Vector3)? flat = _flatSpot(w, r.Position);
                if (flat is null)
                {
                    return _fail("Sin llano a < 600 u.");
                }
                _spot = flat.Value.Item1;
                _dir = flat.Value.Item2;
                _stand(w, r, _spot, _dir);
                var party = cc.Party.Party;
                if (party.Length >= CompanionParty.Size)
                {
                    party.RemoveLast();
                }
                cc.Party.Add(new Companion(genome: CreatureGenome.Create(_sp, 1L), name: _sp.Name));
                cc.DebugSummon(party.Length - 1);
                _next(1L);
                break;
            case 1:
                if (t < 3L)
                {
                    return true;
                }
                cc.DebugMount();
                if (!cc.Riding)
                {
                    if (t > 8L)
                    {
                        return _fail("No se pudo montar.");
                    }
                    return true;
                }
                _next(2L);
                break;
            case 2:
                // Quieto, de lado: las alas plegadas, del largo del cuerpo.
                var up = r.Position.Normalized();
                var f = (_dir - (up * _dir.Dot(up)));
                f.Normalize();
                var side = up.Cross(f);
                side.Normalize();
                _eye = r.Position + (side * 5.0) - (f * 1.5) + (up * 1.4);
                _look = r.Position - (up * 0.4);
                if (t > 2L)
                {
                    _shot("08_caballo_alado_quieto");
                }
                if (t < 3L)
                {
                    return true;
                }
                // Desde 25 u (como saltar de un risco alto), corriendo.
                _launch = r.Position.Clone();
                _glideFrom = 25.0;
                r.Position = r.Position + (up * _glideFrom);
                r.Mode = MotionMode.Falling;
                r.Hop = true;
                r.Climb = 0.0;
                r.Speed = 10.0;
                _next(3L);
                break;
            case 3:
                _drive(game, r, boost: false);
                var up2 = r.Position.Normalized();
                var f2 = (r.Forward - (up2 * r.Forward.Dot(up2)));
                f2.Normalize();
                var side2 = up2.Cross(f2);
                side2.Normalize();
                _eye = r.Position + (side2 * 4.5) - (f2 * 3.0) + (up2 * 0.6);
                _look = r.Position + (f2 * 1.5);
                if (t > 1.5 && r.IsFalling)
                {
                    _maxSink = System.Math.Max(_maxSink, -r.Climb);
                }
                _sawGlide = _sawGlide || ((cc.DebugCompanion is { } t3_ ? ((bool?)t3_.Gliding) : default(bool?)) ?? false);
                if (t > 2.5)
                {
                    _shot("09_planea_alas_abiertas");
                }
                if (r.IsFalling && t < 30L)
                {
                    return true;
                }
                var a = _launch.Normalized();
                var b = r.Position.Normalized();
                _log(($"Desde {D.Round(_glideFrom)} u: baja a lo más " + $"{D.ToStringAsFixed(_maxSink, 2L)} u/s, avanza " + $"{D.ToStringAsFixed((a.AngleTo(b) * r.Position.Length), 1L)} u en " + $"{D.ToStringAsFixed(t, 1L)} s; alas abiertas: {D.S(_sawGlide)}."));
                _next(4L);
                break;
            case 4:
                _drive(game, r, boost: false, stop: true);
                if (t < 1.5)
                {
                    return true;
                }
                var s = D.Build(new DartList<double>(), l4_ =>
                {
                    l4_.AddAll(_fps);
                });
                s.Sort();
                double avg = _fps.IsEmpty ? (double)(0L) : (double)(_fps.Reduce((double a2, double b2) => a2 + b2) / _fps.Length);
                _log(($"FPS: promedio {D.ToStringAsFixed(avg, 1L)}, " + $"el 5 % más bajo {D.S(s.IsEmpty ? (object)(0L) : (object)(D.ToStringAsFixed(s[D.DivInt(s.Length, 20)], 1L)))}."));
                _write("estado.txt", "fin");
                return false;
        }
        return true;
    }

    public SpeciesDef _sp
    {
        get => CreatureFamilyLib.SpeciesByNumber(Species);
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
                if (previous is { } t5_) t5_(dt2);
                if (_eye is not null)
                {
                    game.FollowOverride(_eye, D.Also((_look - _eye), o6_ => { o6_.Normalize(); }), 1.0);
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
        var key = _key;
        (Vector3 Center, double Gap, bool Tamed, double Trust)? wild = (key is null) ? ((Vector3 Center, double Gap, bool Tamed, double Trust)?)(null) : ((Vector3 Center, double Gap, bool Tamed, double Trust)?)(cc.DebugWild(key));
        double t = _clock - _at;
        if (_clock > 14L)
        {
            _fps.Add(D.R(game.Fps.Value));
        }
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
                if (game.FirstPersonAmount > 0.01)
                {
                    game.Zoom(40.0);
                    return true;
                }
                (Vector3, Vector3)? flat = _flatSpot(w, r.Position);
                if (flat is null)
                {
                    return _fail("Sin llano a < 600 u.");
                }
                _spot = flat.Value.Item1;
                _dir = flat.Value.Item2;
                _stand(w, r, _spot, _dir);
                // El Códice: dos raras vistas y sin conocer (la pista).
                cc.Codex.MarkSeen(2L, at: DartList<double>.Unmodifiable(new double[] { 0.0, 0.0, 0.0 }), day: 1L);
                cc.Codex.MarkSeen(4L, at: DartList<double>.Unmodifiable(new double[] { 0.0, 0.0, 0.0 }), day: 1L);
                cc.Codex.TameIntroSeen = true;
                _next(1L);
                break;
            case 1:
                _stand(w, r, _spot, _dir);
                if (t < 2L)
                {
                    return true;
                }
                var at = (_spot + (_dir * 3.2)).Normalized();
                _key = cc.DebugSpawnWild(_sp, at * w.SurfaceRadius(at), seed: 6868L);
                cc.DebugSetTrust(_key, 25.0);
                camp.DebugHold("baya", 5L);
                game.CrouchHeld = true;
                _log(($"Salvaje: {_sp.Name} (#{Species}), pide " + $"{TameDiet.FavoriteLabel(_sp)}."));
                _next(2L);
                break;
            case 2:
                // Agachado, la baya en la mano: la huele y no la quiere.
                _stand(w, r, _spot, _dir);
                if (wild is not null)
                {
                    _frame(r, wild.Value.Center);
                }
                if (t < 2.5)
                {
                    return true;
                }
                if (!_offered)
                {
                    _offered = true;
                    bool ok2 = cc.OfferFood(Food.Berries, "baya");
                    _log(($"Bayas: {(ok2 ? "las come" : "las huele y no las quiere")} " + $"(confianza {D.S((wild is { } t7_ ? D.ToStringAsFixed(t7_.Trust, 1L) : default(string)))})."));
                }
                if (t > 3.2)
                {
                    _shot("01_la_huele_y_no_la_quiere");
                }
                if (t < 4.5)
                {
                    return true;
                }
                camp.DebugHold("trigo_dorado", 5L);
                _next(3L);
                break;
            case 3:
                _stand(w, r, _spot, _dir);
                if (wild is not null)
                {
                    _frame(r, wild.Value.Center);
                }
                if (t > 1.2)
                {
                    _shot("02_ofrece_trigo");
                }
                if (t < 2L)
                {
                    return true;
                }
                double before = (wild is { } t8_ ? t8_.Trust : default(double?)) ?? 0.0;
                bool ok = cc.OfferFood(Food.Seeds, "trigo_dorado");
                _log(($"Trigo dorado: {(ok ? "lo come" : "no lo come")} " + $"(confianza {D.ToStringAsFixed(before, 1L)} → " + $"{D.S((cc.DebugWild(key) is { } t9_ ? D.ToStringAsFixed(t9_.Trust, 1L) : default(string)))})."));
                if (!ok)
                {
                    return _fail("No comió el trigo.");
                }
                _next(4L);
                break;
            case 4:
                if (wild is not null)
                {
                    _frame(r, wild.Value.Center);
                }
                if (t > 0.6)
                {
                    _shot("03_le_encanta");
                }
                if (t < 2L)
                {
                    return true;
                }
                game.CrouchHeld = false;
                cc.ToggleCodex();
                cc.TurnPage(1L);
                _next(5L);
                break;
            case 5:
                if (t > 1.5)
                {
                    _shot("04_codice_pista");
                }
                if (t < 2.5)
                {
                    return true;
                }
                cc.ToggleCodex();
                _party = cc.Party.Party.Length;
                cc.DebugSetTrust(key, TrustRules.TameAt + 2L);
                _next(6L);
                break;
            case 6:
                // A su lado y H: domado.
                if (wild is null)
                {
                    return _fail("Se fue.");
                }
                var up = wild.Value.Center.Normalized();
                var to = wild.Value.Center - r.Position;
                to = to - (up * to.Dot(up));
                _stand(w, r, r.Position + (to.Normalized() * System.Math.Max(0.0, wild.Value.Gap - 1L)), to.Normalized());
                if (t < 1L)
                {
                    return true;
                }
                cc.SetBondHeld(true);
                if (cc.Party.Party.Length > _party)
                {
                    cc.SetBondHeld(false);
                    _key = null;
                    _log("Domado.");
                    _next(7L);
                }
                else if (t > 10L)
                {
                    return _fail("No se domó con H.");
                }
                break;
            case 7:
                if (t < 2L)
                {
                    return true;
                }
                cc.DebugSummon(cc.Party.Party.Length - 1);
                _next(8L);
                break;
            case 8:
                if (t < 3L)
                {
                    return true;
                }
                _eye = _look = null;
                cc.DebugMount();
                if (!cc.Riding)
                {
                    if (t > 8L)
                    {
                        return _fail("No se pudo montar.");
                    }
                    return true;
                }
                _log(($"Montado: estamina {D.Round(game.MountStamina.Value)} / " + $"{D.Round(game.MountStamina.Max)}."));
                _next(9L);
                break;
            case 9:
                // Al paso sin Shift: la rapidez normal.
                _drive(game, r, boost: false);
                if (t > 1.5)
                {
                    _measure(r, dt);
                }
                if (t < 3.5)
                {
                    return true;
                }
                _log($"Al paso (sin Shift): {_avg()} u/s.");
                _next(10L);
                break;
            case 10:
                // Galope con Shift: gasta.
                _drive(game, r, boost: true);
                if (t > 0.8 && t < 2.4)
                {
                    _measure(r, dt);
                }
                if (t > 2.0)
                {
                    _shot("05_galope_gasta_estamina");
                }
                if (t > 2.4 && _speedN > 0L)
                {
                    _log(($"Galope (con estamina): {_avg()} u/s, " + $"estamina {D.Round(game.MountStamina.Value)}."));
                }
                if (!game.MountStamina.Exhausted)
                {
                    if (t > 12L)
                    {
                        return _fail("No se vació la estamina.");
                    }
                    return true;
                }
                _log($"Vacía a los {D.ToStringAsFixed(t, 1L)} s de galope.");
                _next(11L);
                break;
            case 11:
                // Shift sostenido sin estamina: sigue a su rapidez normal.
                _drive(game, r, boost: true);
                // Tras 1 s casi no queda impulso del galope (a los ~2 s vuelve el
                // boost: recargó 20).
                if (t > 1.0 && t < 1.95)
                {
                    _measure(r, dt);
                }
                if (t > 0.9)
                {
                    _shot("06_sin_estamina_sigue_normal");
                }
                if (t < 1.95)
                {
                    return true;
                }
                _log(($"Shift sin estamina: {_avg()} u/s (parpadea: " + $"{D.S((((MountStaminaHud)(object)game.MountStaminaHud.Value) is { } t10_ ? ((bool?)t10_.Exhausted) : default(bool?)))})."));
                _next(12L);
                break;
            case 12:
                // Un plato de estamina para la montura: más máxima y recarga.
                _drive(game, r, boost: false);
                if (!_offered)
                {
                    _offered = true;
                    var dish = Dishes.All.FirstWhere((DishDef d) => d.Id == "pescado_asado");
                    game.CreatureMeals.Mount.Eat(dish, creature: true);
                    game.MountStamina.Eat();
                    _log(("Pescado asado: estamina +" + $"{D.Round((game.CreatureMeals.MountStaminaBonus * 100L))} % " + "por un rato; un bocado recarga 30."));
                }
                if (t < 8L)
                {
                    return true;
                }
                _log(($"Con comida: máxima {D.Round(game.MountStamina.Max)}, " + $"estamina {D.Round(game.MountStamina.Value)}."));
                _next(13L);
                break;
            case 13:
                _drive(game, r, boost: true);
                if (t > 1.6)
                {
                    _shot("07_estamina_con_comida");
                }
                if (t < 2.2)
                {
                    return true;
                }
                _drive(game, r, boost: false, stop: true);
                var s = D.Build(new DartList<double>(), l11_ =>
                {
                    l11_.AddAll(_fps);
                });
                s.Sort();
                double avg = _fps.IsEmpty ? (double)(0L) : (double)(_fps.Reduce((double a, double b) => a + b) / _fps.Length);
                _log(($"FPS: promedio {D.ToStringAsFixed(avg, 1L)}, " + $"el 5 % más bajo {D.S(s.IsEmpty ? (object)(0L) : (object)(D.ToStringAsFixed(s[D.DivInt(s.Length, 20)], 1L)))}."));
                _log("Fin.");
                _write("estado.txt", "fin");
                return false;
        }
        return true;
    }

    public void _drive(WorldGame game, FlightState r, bool boost, bool stop = false)
    {
        // Por el camino medido sin agua ([_dir]), no hacia donde mira.
        var up = r.Position.Normalized();
        var f = _dir - (up * _dir.Dot(up));
        var o12_ = game;
        o12_.DebugBoost = boost && (!stop);
        o12_.DebugWalk = stop ? (Vector3)(null) : (Vector3)(f.Normalized());
    }

    public void _measure(FlightState r, double dt)
    {
        var p = r.Position.Clone();
        var last = _lastPos;
        _lastPos = p;
        if ((last is null) || dt <= 0L)
        {
            return;
        }
        _speedSum += p.DistanceTo(last) / dt;
        _speedN++;
    }

    public string _avg()
    {
        double v = (_speedN == 0) ? (double)(0L) : (double)(_speedSum / _speedN);
        _speedSum = 0.0;
        _speedN = 0.0;
        _lastPos = null;
        return D.ToStringAsFixed(v, 2L);
    }

    public void _next(long phase)
    {
        _phase = phase;
        _at = _clock;
        _lastPos = null;
        _offered = false;
    }

    /// <summary>Cámara sobre el hombro: la mano con la comida y la salvaje delante.</summary>
    public void _frame(FlightState r, Vector3 wild)
    {
        var up = r.Position.Normalized();
        var along = wild - r.Position;
        along = along - (up * along.Dot(up));
        var dir = along.Normalized();
        var side = up.Cross(dir);
        side.Normalize();
        _eye = r.Position - (dir * 0.9) - (side * 0.45) + (up * 0.35);
        _look = r.Position + (along * 0.6) + (up * 0.15);
    }

    public void _stand(FlightWorld w, FlightState r, Vector3 at, Vector3 dir)
    {
        var up = at.Normalized();
        var f = dir - (up * dir.Dot(up));
        var o13_ = r;
        o13_.Position = up * (w.SurfaceRadius(up) + 0.3);
        o13_.Forward = f.Normalized();
        o13_.Speed = 0.0;
        o13_.Mode = MotionMode.Grounded;
        o13_.InWater = false;
    }

    /// <summary>
    /// Un llano cerca de [from]: 120 u por delante sin agua y la tierra a
    /// ±1,2 u (para galopar sin meterse en un lago).
    /// </summary>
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
                    for (double x = -6.0; x <= 120L && worst <= 1.2; x += 3L)
                    {
                        foreach (double y in DartList<double>.Of(new double[] { -5.0, 0.0, 5.0 }))
                        {
                            var q = ((up * h0) + (dir * x) + (side * y)).Normalized();
                            worst = w.IsWater(q) ? 99.0 : System.Math.Max(worst, System.Math.Abs((w.SurfaceRadius(q) - h0)));
                        }
                    }
                    if (worst <= 1.2)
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
        var o14_ = up.Cross((System.Math.Abs(up.Y) < 0.9) ? Vector3.Create(0.0, 1.0, 0.0) : Vector3.Create(1.0, 0.0, 0.0));
        o14_.Normalize();
        return o14_;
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
