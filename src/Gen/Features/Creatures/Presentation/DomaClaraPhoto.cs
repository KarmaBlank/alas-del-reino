// Traducido de features/creatures/presentation/doma_clara_photo.dart.
#nullable disable
namespace Worldloom.Features.Creatures.Presentation;


/// <summary>
/// `--foto-doma-clara &lt;carpeta&gt;` (`criaturas.md` §17.10.6): en un llano,
/// una salvaje curiosa (el Colafarol, #13) y la doma de principio a fin:
/// el aviso de la primera vez, un corazón que sube, ella que te mira, se
/// aparta si corres, se deja acariciar, «¡Le encanta!» con su comida, el
/// Códice con lo que le encanta y la doma con H. Cada vista va a
/// `estado.txt` (para la captura de afuera) y lo medido a `medidas.txt`.
/// </summary>
public partial class DomaClaraPhoto
{
    /// <summary>Encendido por `main.dart`.</summary>
    public static bool On = false;
    /// <summary>La especie: curiosa, de tierra, le encantan las bayas.</summary>
    public const long Species = 13;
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
    public double _gapBefore = 0.0;
    public string _lastShot;

    public DomaClaraPhoto(string dir)
    {
        this.Dir = dir;
    }

    public SpeciesDef _sp
    {
        get => CreatureFamilyLib.CodexSpecies.FirstWhere((SpeciesDef s) => s.Number == Species);
    }

    /// <summary>Un paso; false cuando terminó.</summary>
    public bool Tick(double dt)
    {
        _wait += dt;
        var cc = CreatureController.Live;
        if (cc is null)
        {
            return _waiting("sin CreatureController");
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
        var key = _key;
        (Vector3 Center, double Gap, bool Tamed, double Trust)? wild = (key is null) ? ((Vector3 Center, double Gap, bool Tamed, double Trust)?)(null) : ((Vector3 Center, double Gap, bool Tamed, double Trust)?)(cc.DebugWild(key));
        if ((key is not null) && (wild is null))
        {
            return _fail("La salvaje se fue.");
        }
        if (wild is not null)
        {
            _frame(r, wild.Value.Center);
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
                _log(($"Llano a {D.ToStringAsFixed(flat.Value.Item1.DistanceTo(r.Position), 0L)} u " + "del inicio."));
                _stand(w, r, _spot, _dir);
                _phase = 1L;
                _at = _clock;
                break;
            case 1:
                // Quieto un rato en el llano; luego la salvaje a 7 u, delante.
                _stand(w, r, _spot, _dir);
                if (_clock - _at < 2L)
                {
                    return true;
                }
                var up = _spot.Normalized();
                var at = (_spot + (_dir * 7.0)).Normalized();
                cc.Codex.TameIntroSeen = false;
                _key = cc.DebugSpawnWild(_sp, at * w.SurfaceRadius(at), seed: 1313L);
                cc.DebugSetTrust(_key, 0.0);
                _log($"Salvaje: {_sp.Name} (#{Species}), a 7 u, confianza 0.");
                _eye = _spot + (up * 2.5) - (_dir * 4.0);
                _phase = 2L;
                _at = _clock;
                break;
            case 2:
                // El aviso grande de la primera vez (§17.10.1).
                _stand(w, r, _spot, _dir);
                if (((bool)(object)cc.TameIntro.Value) && _clock - _at > 1L)
                {
                    _log(("Aviso de la primera vez a los " + $"{D.ToStringAsFixed((_clock - _at), 1L)} s de verla."));
                    _phase = 3L;
                    _at = _clock;
                }
                else if (_clock - _at > 15L)
                {
                    return _fail("No salió el aviso de cómo se doma.");
                }
                break;
            case 3:
                _stand(w, r, _spot, _dir);
                if (_clock - _at > 1.2)
                {
                    _shot("01_aviso");
                }
                if (_clock - _at < 3L)
                {
                    return true;
                }
                // Con una baya en la mano se ve lo que come (§17.10.10).
                cc.CloseTameIntro();
                cc.InHand = () => Items.Baya;
                DietHint.Aim = 0.6;
                if (_clock - _at < 4.5) return true;
                _shot("01b_lo_que_come");
                // Casi un corazón: quieto cerca, sube solo.
                cc.DebugSetTrust(key, 18.5);
                _phase = 4L;
                _at = _clock;
                break;
            case 4:
                _stand(w, r, _spot, _dir);
                if (wild.Value.Trust >= Hearts.Each)
                {
                    // Cámara lenta para ver el salto del corazón.
                    game.SlowTime(4.0, 0.2);
                    _log(("Subió el 1.er corazón a los " + $"{D.ToStringAsFixed((_clock - _at), 1L)} s, quieto a " + $"{D.ToStringAsFixed(wild.Value.Gap, 1L)} u."));
                    _phase = 5L;
                    _at = _clock;
                }
                else if (_clock - _at > 40L)
                {
                    return _fail($"No subió el corazón (confianza {D.S(wild.Value.Trust)}).");
                }
                break;
            case 5:
                _stand(w, r, _spot, _dir);
                // Este reloj es de verdad; el juego va a 1/5: 1,2 s son 0,24 s de
                // juego (el corazón, casi en lo más alto del salto).
                if (_clock - _at > 1.2)
                {
                    _shot("02_corazon_sube");
                }
                if (_clock - _at > 4.8)
                {
                    _shot("03_te_mira");
                }
                if (_clock - _at < 5.2)
                {
                    return true;
                }
                _phase = 6L;
                _at = _clock;
                break;
            case 6:
                // A su lado, a 1 u del borde de su cuerpo: «E  Acariciar».
                if (_clock - _at < 2.5)
                {
                    _stand(w, r, _spot, _dir);
                    return true;
                }
                var up2 = wild.Value.Center.Normalized();
                var to = wild.Value.Center - r.Position;
                to = to - (up2 * to.Dot(up2));
                var pos = r.Position + (to.Normalized() * System.Math.Max(0.0, wild.Value.Gap - 1L));
                _stand(w, r, pos, to.Normalized());
                if (_clock - _at < 3.5)
                {
                    return true;
                }
                var offers = cc.InteractOffers().Where((InteractOffer o) => DartString.StartsWith($"{D.S(o.Key)}", "acariciar:"));
                if (offers.IsEmpty)
                {
                    if (_clock - _at > 8L)
                    {
                        return _fail("No salió «E  Acariciar».");
                    }
                    return true;
                }
                double before = cc.DebugWild(key).Value.Trust;
                _ = ((InteractOffer)(object)offers.First).Act();
                double after = cc.DebugWild(key).Value.Trust;
                _log(($"Acariciar: {D.ToStringAsFixed(before, 1L)} → " + $"{D.ToStringAsFixed(after, 1L)}."));
                _phase = 7L;
                _at = _clock;
                break;
            case 7:
                if (_clock - _at > 0.5)
                {
                    _shot("04_acariciar");
                }
                if (_clock - _at < 2L)
                {
                    return true;
                }
                // Un paso atrás y su comida favorita.
                _gapBefore = wild.Value.Gap;
                bool ok = cc.OfferFood(_sp.Favorite);
                _log($"Le da {_sp.Favorite.EnumName}: {(ok ? "la come" : "no la come")}.");
                if (!ok)
                {
                    return _fail("No comió.");
                }
                _phase = 8L;
                _at = _clock;
                break;
            case 8:
                if (_clock - _at > 0.6)
                {
                    _shot("05_le_encanta");
                }
                if (_clock - _at < 2L)
                {
                    return true;
                }
                // Se aleja el viajero 6 u: ella viene detrás (§17.10.3).
                var back = r.Position - (r.Forward * 6.0);
                _stand(w, r, back, r.Forward.Clone());
                _gapBefore = cc.DebugWild(key).Value.Gap;
                _phase = 9L;
                _at = _clock;
                break;
            case 9:
                if (_clock - _at > 4L)
                {
                    _shot("06_se_acerca");
                }
                if (_clock - _at < 5L)
                {
                    return true;
                }
                _log(($"Tras comer: a {D.ToStringAsFixed(_gapBefore, 1L)} u al alejarte; " + $"a {D.ToStringAsFixed(wild.Value.Gap, 1L)} u 5 s después."));
                _gapBefore = wild.Value.Gap;
                _phase = 10L;
                _at = _clock;
                break;
            case 10:
                // Corre hacia ella: se asusta y se aparta.
                var to2 = wild.Value.Center - r.Position;
                var up3 = r.Position.Normalized();
                to2 = to2 - (up3 * to2.Dot(up3));
                game.DebugBoost = true;
                game.DebugWalk = to2.Normalized();
                if (_clock - _at < 2.5 && wild.Value.Gap > 1.5)
                {
                    return true;
                }
                game.DebugWalk = null;
                game.DebugBoost = false;
                _phase = 11L;
                _at = _clock;
                break;
            case 11:
                if (_clock - _at > 0.8)
                {
                    _shot("07_se_aparta");
                }
                if (_clock - _at < 1.6)
                {
                    return true;
                }
                _log(($"Corriendo hacia ella: a {D.ToStringAsFixed(wild.Value.Gap, 1L)} u 1,6 s " + $"después (confianza {D.ToStringAsFixed(wild.Value.Trust, 1L)})."));
                cc.ToggleCodex();
                _phase = 12L;
                _at = _clock;
                break;
            case 12:
                if (_clock - _at > 1.2)
                {
                    _shot("08_codice");
                }
                if (_clock - _at < 2.5)
                {
                    return true;
                }
                cc.ToggleCodex();
                // Lista para domar: a su lado, mantén H.
                cc.DebugSetTrust(key, TrustRules.TameAt + 2L);
                _phase = 13L;
                _at = _clock;
                break;
            case 13:
                if (_clock - _at < 1.5)
                {
                    return true;
                }
                var up4 = wild.Value.Center.Normalized();
                var to3 = wild.Value.Center - r.Position;
                to3 = to3 - (up4 * to3.Dot(up4));
                var pos2 = r.Position + (to3.Normalized() * System.Math.Max(0.0, wild.Value.Gap - 1L));
                _stand(w, r, pos2, to3.Normalized());
                if (_clock - _at < 2.5)
                {
                    return true;
                }
                _shot("09_mantener_h");
                cc.SetBondHeld(true);
                _phase = 14L;
                _at = _clock;
                break;
            case 14:
                cc.SetBondHeld(true);
                (Vector3 Center, double Gap, bool Tamed, double Trust)? done = cc.DebugWild(key);
                if ((done is null) || done.Value.Tamed)
                {
                    _log("Domada con H.");
                    _key = null;
                    _phase = 15L;
                    _at = _clock;
                }
                else if (_clock - _at > 6L)
                {
                    return _fail($"No se domó con H (a {D.ToStringAsFixed(done.Value.Gap, 1L)}).");
                }
                break;
            case 15:
                if (_clock - _at > 0.6)
                {
                    _shot("10_domada");
                }
                if (_clock - _at < 3L)
                {
                    return true;
                }
                _log("Fin.");
                _write("estado.txt", "fin");
                return false;
        }
        return true;
    }

    /// <summary>Cámara de lado: el viajero y la salvaje, los dos en el cuadro.</summary>
    public void _frame(FlightState r, Vector3 wild)
    {
        var mid = (r.Position + wild) * 0.5;
        var up = mid.Normalized();
        var along = wild - r.Position;
        along = along - (up * along.Dot(up));
        double span = System.Math.Max(3.0, along.Length);
        var side = up.Cross(along.Normalized());
        side.Normalize();
        _eye = mid + (side * (2.2 + 0.9 * span)) + (up * 1.6) - (along * 0.25);
        _look = mid + (up * 0.7);
    }

    public void _stand(FlightWorld w, FlightState r, Vector3 at, Vector3 dir)
    {
        var up = at.Normalized();
        var f = dir - (up * dir.Dot(up));
        var o3_ = r;
        o3_.Position = up * (w.SurfaceRadius(up) + 0.3);
        o3_.Forward = f.Normalized();
        o3_.Speed = 0.0;
        o3_.Mode = MotionMode.Grounded;
        o3_.InWater = false;
    }

    /// <summary>Un llano cerca de [from]: 14 u sin agua y con la tierra a ±0,3 u.</summary>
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
                    for (double x = -8.0; x <= 14L && worst <= 0.3; x += 2L)
                    {
                        foreach (double y in DartList<double>.Of(new double[] { -6.0, 0.0, 6.0 }))
                        {
                            var q = ((up * h0) + (dir * x) + (side * y)).Normalized();
                            worst = w.IsWater(q) ? 99.0 : System.Math.Max(worst, System.Math.Abs((w.SurfaceRadius(q) - h0)));
                        }
                    }
                    if (worst <= 0.3)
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
        var o4_ = up.Cross((System.Math.Abs(up.Y) < 0.9) ? Vector3.Create(0.0, 1.0, 0.0) : Vector3.Create(1.0, 0.0, 0.0));
        o4_.Normalize();
        return o4_;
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
