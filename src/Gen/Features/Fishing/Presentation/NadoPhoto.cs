// Traducido de features/fishing/presentation/nado_photo.dart.
#nullable disable
namespace Worldloom.Features.Fishing.Presentation;


/// <summary>
/// `--foto-nado &lt;carpeta&gt;` (`pesca_y_cocina.md` §11): con `--prueba`, va
/// al agua honda más cercana y deja que la física lo ponga a flotar; saca
/// la línea del agua de costado (3.ª) y en 1.ª persona, bucea con C hasta
/// el fondo (oxígeno a media y en cero, cuánto duele), y en otro buceo se
/// acerca despacio a un pez de un cardumen hasta tenerlo a mano
/// («Agarrar») y luego se aleja (sin aviso). Cada vista se anuncia en
/// `estado.txt` y lo medido va a `medidas.txt`.
/// </summary>
public partial class NadoPhoto
{
    /// <summary>Carpeta de las fotos (null: apagado). La pone `main.dart`.</summary>
    public static string Dir;
    public static NadoPhoto _run;
    /// <summary>
    /// Las vistas de hondura (`water.md` §6.2): nombre, hondura de los ojos,
    /// inclinación de la mirada (+ abajo, − arriba), 3.ª persona y si se
    /// mide el raster.
    /// </summary>
    public static readonly DartList<(double Depth, bool Measure, string Name, double Pitch, bool Third)> _depthViews = DartList<(double Depth, bool Measure, string Name, double Pitch, bool Third)>.Unmodifiable(new (double Depth, bool Measure, string Name, double Pitch, bool Third)[]
    {
        (Depth: 1.0, Measure: false, Name: "7_hondo_1u_al_frente", Pitch: 0.0, Third: false),
        (Depth: 1.0, Measure: false, Name: "8_hondo_1u_arriba", Pitch: -0.9, Third: false),
        (Depth: 3.0, Measure: true, Name: "9_hondo_3u_al_frente", Pitch: 0.0, Third: false),
        (Depth: 3.0, Measure: true, Name: "10_hondo_3u_arriba", Pitch: -0.9, Third: false),
        (Depth: 5.0, Measure: false, Name: "11_hondo_5u_al_frente", Pitch: 0.0, Third: false),
        (Depth: 5.0, Measure: true, Name: "12_hondo_5u_arriba", Pitch: -0.9, Third: false),
        (Depth: 3.0, Measure: false, Name: "13_hondo_3u_3a_persona", Pitch: 0.0, Third: true),
        (Depth: 0.02, Measure: false, Name: "14_cruzando_superficie", Pitch: 0.0, Third: false),
        (Depth: 10.0, Measure: true, Name: "15_hondo_10u_arriba", Pitch: -0.9, Third: false),
    });
    public double _clock = 0.0;
    public double _at = 0.0;
    public long _phase = 0;
    public System.Action<double> _hook;
    public Vector3 _eye;
    public Vector3 _look;
    /// <summary>Agua honda donde flota y su lado (para la cámara de costado).</summary>
    public Vector3 _side;
    public double? _divedAt;
    public double? _emptyAt;
    public double? _healthAtEmpty;
    public SchoolFish _fish;
    public long _tries = 0;
    public bool _logged = false;
    public bool _recording = false;
    public double _recAt = 0.0;
    public DartDateTime _recWall;
    public long _lastPhase = -1;
    public bool _fishLogged = false;
    public bool _refillLogged = false;
    public bool _clear = false;
    public Vector3 _deepDir;
    public bool _timed = false;
    public long _step = 0;
    public DartList<double> _ms;
    public (Vector3, Vector3)? _shore;
    public Vector3 _sea;
    public string _lastShot;

    public struct CtorPrivate { }
    public NadoPhoto(CtorPrivate _)
    {
    }

    public static void Start()
    {
        if ((Dir is null) || (_run is not null))
        {
            return;
        }
        // El audio no suena (la prueba va en silencio): se graba en
        // `agua.wav`, sin música, del oleaje al final de los peces, para medir
        // el agua y los plops (`audio.md` §9.6, §10.9.5). No toca los ajustes.
        MusicController.Capture = true;
        MusicController.Volume = 0.0;
        var run = _run = new NadoPhoto(default(NadoPhoto.CtorPrivate));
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

    public void _record(bool on, string where)
    {
        if (on && (!_recording))
        {
            _recording = true;
            _recAt = _clock;
            _recWall = DartDateTime.Now();
            MusicController.StartRecording();
        }
        if (!_recording)
        {
            return;
        }
        _log($"audio: {where} desde {D.ToStringAsFixed((_clock - _recAt), 1L)} s.");
        if (!on)
        {
            var t0 = _recWall;
            if (t0 is not null)
            {
                var got = (WildAmbient.Live is { } t1_ ? t1_.Plops.Where(((DartDateTime, double, double) p) => p.Item1.IsAfter(t0)) : default(IEnumerable<(DartDateTime, double, double)>)) ?? new DartList<(DartDateTime, double, double)>();
                var list = got.Map((System.Func<(DartDateTime, double, double), string>)(((DartDateTime, double, double) p) => ($"{D.ToStringAsFixed(((double)p.Item1.Difference(t0).InMilliseconds / 1000), 2L)} s " + $"(tamaño {D.ToStringAsFixed(p.Item2, 1L)}, ganancia {D.ToStringAsFixed(p.Item3, 2L)})"))).Join("; ");
                _log($"audio: {got.Length} plops: {list}");
            }
            _recording = false;
            MusicController.StopRecording();
            var path = $"{D.S(Dir)}{DartPlatform.PathSeparator}agua.wav";
            MusicController.SaveRecording(path).Then((bool ok) => { _log($"audio: agua.wav {(ok ? "guardado" : "NO se guardó")}."); });
        }
    }

    public bool _tick(double dt)
    {
        if (_phase != _lastPhase)
        {
            if (_phase == 14)
            {
                _record(true, "mar abierto");
            }
            if (_phase == 15)
            {
                _record(true, "orilla con peces");
            }
            if (_phase == 12)
            {
                _record(false, "fin");
            }
            _lastPhase = _phase;
        }
        var camp = CampController.Live;
        var wild = WildController.Live;
        if ((camp is null) || (wild is null))
        {
            return true;
        }
        var game = camp.Game;
        if (!game.LoadTimes.ContainsKey("shaders"))
        {
            return true;
        }
        _clock += dt;
        if (!_timed)
        {
            _timed = true;
            SchedulerBinding.Instance.AddTimingsCallback(_onTimings);
        }
        if ((_hook is null) || (!D.Identical(game.OnBuildFrame, _hook)))
        {
            System.Action<double> previous = game.OnBuildFrame;
            _hook = (double dt2) =>
            {
                if (previous is { } t2_) t2_(dt2);
                if (_eye is not null)
                {
                    game.FollowOverride(_eye, D.Also((_look - _eye), o3_ => { o3_.Normalize(); }), 1.0);
                }
            };
            game.OnBuildFrame = _hook;
        }
        // Cielo despejado: con lluvia el mar refleja el gris y no se ve el
        // oleaje (`water.md` §15).
        if (!_clear)
        {
            _clear = true;
            if (game.Weather is { } t4_) t4_.Force(0.0, game.WorldTime - 60L);
        }
        var w = game.FlightWorld;
        var rider = game.LocalState.Rider;
        var up = rider.Position.Normalized();
        switch (_phase)
        {
            case 0:
                // En 3.ª persona y a pie.
                if (_clock < 12L || game.LocalState.Mounted)
                {
                    return true;
                }
                if (game.FirstPersonAmount > 0.01)
                {
                    game.Zoom(40.0);
                    return true;
                }
                var deep = _deepWater(w, rider.Position, 2.5);
                if (deep is null)
                {
                    return _fail("Sin agua honda (≥ 2,5 u) a < 1500 u.");
                }
                var d = deep.Normalized();
                _log(($"Agua de {D.ToStringAsFixed((w.SurfaceRadius(d) - w.FloorRadius(d)), 1L)} u " + $"de hondo a {D.ToStringAsFixed(deep.DistanceTo(rider.Position), 0L)} u " + "del inicio."));
                _side = _tangent(d);
                // Encima del agua y quieto: la física lo hunde hasta flotar.
                rider.Position.SetFrom(d * (w.SurfaceRadius(d) + 0.12));
                rider.Forward = d.Cross(_side).Normalized();
                rider.Speed = 0.0;
                rider.Climb = 0.0;
                rider.Mode = MotionMode.Grounded;
                _phase = 1L;
                _at = _clock;
                break;
            case 1:
                // `WL_BRAZOS=1`: solo lo deja nadando en 1.ª persona (las teclas, `WL_TECLAS`).
                if (DartPlatform.Environment["WL_BRAZOS"] == "1")
                {
                    if (game.FirstPersonAmount < 0.5) game.Zoom(-40.0);
                    return true;
                }
                // Flotando, la cámara de costado a ras del agua.
                double water = w.SurfaceRadius(up);
                var me = rider.Position;
                _eye = (me - (up * (me.Length - water - 0.08))) + (_side * 1.3);
                _look = me + (up * 0.1);
                if (_clock - _at > 4L)
                {
                    _shot("1_nadando_3a_persona");
                    if (!_logged)
                    {
                        _logged = true;
                        _logHeights(game, w);
                    }
                }
                if (_clock - _at > 5.5)
                {
                    _eye = _look = null;
                    game.FollowOverride(null, null, 0.0);
                    _phase = 2L;
                    _at = _clock;
                }
                break;
            case 2:
                if (game.FirstPersonAmount < 0.5 && _clock - _at > 0.3)
                {
                    game.Zoom(-40.0);
                }
                if (game.FirstPersonAmount > 0.99 && _clock - _at > 3L)
                {
                    _shot("2_nadando_1a_persona");
                    _log(($"1.ª persona: ojos a {_aboveWaterText(w, game.CameraPosition)} u del " + "agua."));
                    _phase = 3L;
                    _at = _clock;
                }
                break;
            case 3:
                if (_clock - _at < 1.5)
                {
                    return true;
                }
                if (game.FirstPersonAmount > 0.01)
                {
                    game.Zoom(40.0);
                    return true;
                }
                // C mantenida: se sumerge y baja hasta el fondo.
                game.CrouchHeld = true;
                if (rider.IsDiving && (_divedAt is null))
                {
                    _divedAt = _clock;
                    _log($"Bajo el agua a los {D.ToStringAsFixed((_clock - _at), 1L)} s de C.");
                }
                if (_divedAt is not null)
                {
                    _frameDiver(rider);
                    if (wild.Breath.Fraction <= 0.5)
                    {
                        _shot("3_buceando_oxigeno_a_media");
                        _log(($"Oxígeno a {D.ToStringAsFixed((wild.Breath.Fraction * 100L), 0L)} % a " + $"los {D.ToStringAsFixed((_clock - _divedAt.Value), 1L)} s bajo el agua; " + $"hondo {D.ToStringAsFixed((-_aboveWater(w, rider.Position)), 2L)} u."));
                        _phase = 4L;
                        _at = _clock;
                    }
                }
                if (_clock - _at > 40L)
                {
                    return _fail("No buceó con C.");
                }
                break;
            case 4:
                game.CrouchHeld = true;
                _frameDiver(rider);
                if (wild.Breath.Empty && (_emptyAt is null))
                {
                    _emptyAt = _clock;
                    _healthAtEmpty = game.Health.Value;
                    _log(($"Oxígeno en cero a los {D.ToStringAsFixed((_clock - _divedAt.Value), 1L)} s " + $"bajo el agua (Breath.baseSec = {D.S(Breath.BaseSec)})."));
                }
                double? e = _emptyAt;
                if ((e is not null) && _clock - e.Value > 2.5)
                {
                    _shot("4_oxigeno_en_cero");
                }
                if ((e is not null) && _clock - e.Value > 4L)
                {
                    double lost = _healthAtEmpty.Value - game.Health.Value;
                    _log(($"Sin oxígeno: −{D.ToStringAsFixed(lost, 1L)} de vida en " + $"{D.ToStringAsFixed((_clock - e.Value), 1L)} s " + $"({D.ToStringAsFixed((lost / (_clock - e.Value)), 2L)}/s; vida " + $"{D.ToStringAsFixed(game.Health.Value, 0L)} de 100)."));
                    // Arriba de un salto (aquí no hay Espacio) y a respirar.
                    game.CrouchHeld = false;
                    _eye = _look = null;
                    game.FollowOverride(null, null, 0.0);
                    var d8 = rider.Position.Normalized();
                    rider.Position.SetFrom(d8 * (w.SurfaceRadius(d8) + 0.12));
                    rider.Climb = 0.0;
                    rider.Speed = 0.0;
                    rider.Mode = MotionMode.Grounded;
                    _phase = 5L;
                    _at = _clock;
                }
                if (_clock - _at > 45L)
                {
                    return _fail("El oxígeno no llegó a cero.");
                }
                break;
            case 5:
                if (_clock - _at > 1L && (!_refillLogged))
                {
                    _refillLogged = true;
                    _log(($"Al salir: {D.ToStringAsFixed((wild.Breath.Fraction * 100L), 0L)} % " + "de oxígeno a 1 s."));
                }
                if (_clock - _at < 4.5)
                {
                    return true;
                }
                _log(($"Al salir: {D.ToStringAsFixed((wild.Breath.Fraction * 100L), 0L)} % " + "de oxígeno a 4,5 s."));
                // Otro buceo, en 1.ª persona, a buscar un pez.
                if (game.FirstPersonAmount < 0.5)
                {
                    game.Zoom(-40.0);
                }
                _divedAt = null;
                _phase = 6L;
                _at = _clock;
                break;
            case 6:
                game.CrouchHeld = (!rider.IsDiving) || _clock - _at < 2.5;
                if (!rider.IsDiving)
                {
                    if (_clock - _at > 15L)
                    {
                        return _fail("No volvió a bucear.");
                    }
                    return true;
                }
                _divedAt ??= _clock;
                if (_clock - _divedAt.Value < 2.5)
                {
                    return true;
                }
                game.CrouchHeld = false;
                _fish = _nearestFish(wild, rider.Position);
                if (_fish is null)
                {
                    if ((++_tries) > 5)
                    {
                        _log("Sin cardúmenes en 5 aguas hondas: sin vista 5.");
                        _phase = 8L;
                        _at = _clock;
                        return true;
                    }
                    // Otra agua honda, más allá; sigue buceando a media agua.
                    var far = rider.Position + (_tangent(up) * 70.0);
                    var deep3 = _deepWater(w, far, 2.5);
                    if (deep3 is null)
                    {
                        return _fail("Sin más agua honda.");
                    }
                    var d8 = deep3.Normalized();
                    rider.Position.SetFrom(d8 * (w.FloorRadius(d8) + 0.5 * (w.SurfaceRadius(d8) - w.FloorRadius(d8))));
                    _divedAt = _clock;
                    return true;
                }
                var f = _fish;
                _log(($"Pez a {D.ToStringAsFixed(f.Position.DistanceTo(rider.Position), 1L)} u " + $"(intento {_tries + 1})."));
                // A 3 u del pez de un salto (fuera de los 1,5 u en que se espanta)
                // y quieto 1,5 s, para que el empujón no cuente como nadar rápido.
                var fu = f.Position.Normalized();
                var back = rider.Position - f.Position;
                back = back - (fu * back.Dot(fu));
                if (back.Length2 < 1e-8)
                {
                    back = _tangent(fu);
                }
                back.Normalize();
                if (f.Position.DistanceTo(rider.Position) > 3L)
                {
                    rider.Position.SetFrom(f.Position + (back * 3.0));
                }
                _phase = 7L;
                _at = _clock;
                break;
            case 7:
                if (_clock - _at < 1.5)
                {
                    game.CrouchHeld = false;
                    return true;
                }
                // Se acerca despacio (≤ 0,9 u/s: no lo espanta) hasta tenerlo a
                // 0,3 u delante de los ojos.
                game.CrouchHeld = false;
                var f2 = _fish;
                var eye = game.CameraPosition;
                var look = _camLook(game);
                if (look is null)
                {
                    return true;
                }
                var want = f2.Position - (look * 0.3);
                var step = want - eye;
                double d3 = step.Length;
                double most = 0.9 * dt;
                if (d3 > most)
                {
                    step.Scale(most / d3);
                }
                rider.Position.Add(step);
                rider.Speed = 0.0;
                var prompt = ((string)(object)camp.Prompt.Value) ?? "";
                if (DartString.Contains(prompt, "Agarrar") && _clock - _at > 2.5)
                {
                    _shot("5_pez_al_alcance_agarrar");
                    if ((_lastShot == "5_pez_al_alcance_agarrar") && (!_fishLogged))
                    {
                        _fishLogged = true;
                        // Contra la mirada de la cámara de verdad (`project` usa el ojo
                        // de 3.ª persona, guardado antes del fundido a 1.ª).
                        var to = (f2.Position - eye);
                        to.Normalize();
                        double deg = (System.Math.Acos(D.Clamp((double)to.Dot(look), -1.0, 1.0)) * 180L) / System.Math.PI;
                        _log(($"Pez a {D.ToStringAsFixed(f2.Position.DistanceTo(eye), 2L)} u de los " + $"ojos, a {D.ToStringAsFixed(deg, 0L)}° del centro de la vista " + $"({((deg < 25L) ? "en pantalla" : "fuera del centro")}); " + $"aviso «{prompt}»; oxígeno {D.ToStringAsFixed((wild.Breath.Fraction * 100L), 0L)} %."));
                        _phase = 8L;
                        _at = _clock;
                    }
                }
                if (_clock - _at > 20L)
                {
                    _log($"No llegó al pez en 20 s (aviso «{prompt}»).");
                    _phase = 8L;
                    _at = _clock;
                }
                break;
            case 8:
                // Se aleja de todos los peces: mirando el agua, sin aviso.
                game.CrouchHeld = false;
                var away = _awayFromFish(wild, rider.Position);
                if ((away is not null) && rider.IsDiving)
                {
                    var step2 = away * (0.9 * dt);
                    rider.Position.Add(step2);
                }
                double? near = _nearestFishDist(wild, game.CameraPosition);
                if (((near is null) || near.Value > 3L) && _clock - _at > 1.5)
                {
                    _shot("6_sin_pez_sin_aviso");
                    var prompt2 = ((string)(object)camp.Prompt.Value);
                    _log(("Sin pez: el más cerca a " + $"{((near is null) ? "—" : D.ToStringAsFixed(near.Value, 1L))} u de los ojos; " + $"aviso {((prompt2 is null) ? "ninguno" : $"«{prompt2}»")}; " + $"{(rider.IsDiving ? "buceando" : "flotando")}."));
                    _phase = 9L;
                    _at = _clock;
                }
                if (_clock - _at > 20L)
                {
                    _shot("6_sin_pez_sin_aviso");
                    _log(("No se alejó a 3 u de los peces en 20 s " + $"(aviso «{D.S(((string)(object)camp.Prompt.Value))}»)."));
                    _phase = 9L;
                    _at = _clock;
                }
                break;
            case 9:
                if (_clock - _at > 1.5)
                {
                    game.CrouchHeld = false;
                    _phase = 10L;
                    _at = _clock;
                }
                break;
            case 10:
                // Bajo el agua (`water.md` §6.2): agua de ≥ 12 u para bajar a 10
                // (si no hay, ≥ 7 u y sin la vista a 10).
                var deep2 = _deepWater(w, rider.Position, 12.0) ?? _deepWater(w, rider.Position, 7.0);
                if (deep2 is null)
                {
                    _log("Sin agua de 7 u de hondo: sin vistas de hondura.");
                    _write("estado.txt", "fin");
                    return false;
                }
                _deepDir = deep2.Normalized();
                _log(($"Agua de {D.ToStringAsFixed((w.SurfaceRadius(_deepDir) - w.FloorRadius(_deepDir)), 1L)} u " + "para las vistas de hondura."));
                if (game.FirstPersonAmount < 0.5)
                {
                    game.Zoom(-40.0);
                }
                _step = 0L;
                _phase = 11L;
                _at = _clock;
                break;
            case 11:
                // Las vistas: a 1, 3 y 5 u, al frente y mirando arriba (1.ª), y a
                // 3 u en 3.ª persona; la cámara cruzando la superficie y a 10 u
                // mirando arriba.
                var views = _depthViews;
                if (_step >= views.Length)
                {
                    _phase = 13L;
                    _step = 0L;
                    _at = _clock;
                    return true;
                }
                (double Depth, bool Measure, string Name, double Pitch, bool Third) v = views[_step];
                var d5 = _deepDir;
                double surface2 = w.SurfaceRadius(d5);
                if (v.Depth > surface2 - w.FloorRadius(d5) - 1L)
                {
                    _log($"{v.Name}: el agua no es tan honda aquí; sin esta vista.");
                    _step++;
                    _at = _clock;
                    return true;
                }
                // Quieto a esa hondura (los ojos a [v.depth] bajo el agua).
                double eyeUp = game.CameraPosition.Length - rider.Position.Length;
                double eye2 = v.Depth;
                rider.Position.SetFrom(d5 * (surface2 - eye2 - (v.Third ? 0.3 : eyeUp)));
                rider.Speed = 0.0;
                rider.Climb = 0.0;
                rider.Mode = (v.Depth < 0.05) ? rider.Mode : MotionMode.Diving;
                wild.Breath.Left = wild.Breath.Max;
                if (v.Third)
                {
                    if (game.FirstPersonAmount > 0.01)
                    {
                        game.Zoom(40.0);
                    }
                    var up3 = d5;
                    var side2 = _tangent(up3);
                    _eye = rider.Position + (side2 * 1.6) + (up3 * 0.5);
                    _look = rider.Position - (up3 * 0.4);
                }
                else
                {
                    _eye = _look = null;
                    game.FollowOverride(null, null, 0.0);
                    if (game.FirstPersonAmount < 0.5)
                    {
                        game.Zoom(-40.0);
                    }
                    double want2 = v.Pitch;
                    if (System.Math.Abs((game.LookPitch - want2)) > 0.02)
                    {
                        game.Look(0.0, (want2 - game.LookPitch) / FollowCamera.Sensitivity);
                    }
                }
                double t3 = _clock - _at;
                if (t3 > 2.5 && (_ms is null) && v.Measure)
                {
                    _ms = new DartList<double>();
                }
                if (t3 > 2.2)
                {
                    _shot(v.Name);
                }
                if (t3 > (v.Measure ? 6.5 : 3.2))
                {
                    double under = game.UnderwaterAmount;
                    _log(($"{v.Name}: ojos a {D.ToStringAsFixed((-_aboveWater(w, game.CameraPosition)), 2L)} u " + $"bajo el agua, bajo el agua {D.ToStringAsFixed((under * 100L), 0L)} %, " + $"hondura de la cámara {D.ToStringAsFixed(game.UnderwaterDepth, 2L)} u, " + $"burbujas {wild.DebugBubbles}."));
                    if (v.Measure)
                    {
                        _logMs($"raster {v.Name}");
                    }
                    _step++;
                    _at = _clock;
                }
                break;
            case 13:
                // La orilla vista desde abajo (`water.md` §6.2.1.2): a 2,5 u de
                // hondo y ~6 u de la tierra, mirando a la orilla (16) y más
                // arriba (17): la tierra, los árboles y el ave, doblados.
                if (_shore is null)
                {
                    (Vector3, Vector3)? s = _shoreWater(w, rider.Position);
                    if (s is null)
                    {
                        _log("Sin orilla con agua de 3 u: sin vistas de la orilla.");
                        _phase = 14L;
                        _step = 0L;
                        _at = _clock;
                        return true;
                    }
                    _shore = s.Value;
                    _log(($"Orilla: agua de {D.ToStringAsFixed((w.SurfaceRadius(s.Value.Item1) - w.FloorRadius(s.Value.Item1)), 1L)} u, " + "tierra a 6 u."));
                }
                var (d6, o2) = _shore.Value;
                var up2 = d6;
                double surface4 = w.SurfaceRadius(d6);
                rider.Position.SetFrom(d6 * (surface4 - 2.8));
                rider.Speed = 0.0;
                rider.Climb = 0.0;
                rider.Mode = MotionMode.Diving;
                wild.Breath.Left = wild.Breath.Max;
                if (game.FirstPersonAmount > 0.01)
                {
                    game.Zoom(40.0);
                }
                double steep = (_step == 0) ? 1.5 : 5.0;
                _eye = (d6 * (surface4 - 2.5)) - (o2 * 1.5);
                _look = (d6 * surface4) + (o2 * 6.0) + (up2 * steep);
                double t4 = _clock - _at;
                string name2 = (_step == 0) ? "16_orilla_desde_abajo" : "17_orilla_desde_abajo_arriba";
                if (t4 > 2.5 && (_ms is null) && (_step == 0))
                {
                    _ms = new DartList<double>();
                }
                if (t4 > 2.2)
                {
                    _shot(name2);
                }
                if (t4 > ((_step == 0) ? 6.5 : 3.2))
                {
                    if (_step == 0)
                    {
                        _logMs($"raster {name2}");
                    }
                    _step++;
                    _at = _clock;
                    if (_step > 1)
                    {
                        _phase = 14L;
                        _step = 0L;
                    }
                }
                break;
            case 14:
                // El oleaje (`water.md` §15): desde 2,5 u sobre el mar abierto
                // (oleaje ≥ 0,5; si no hay a ≤ 4000 u, el agua honda de antes),
                // una hoja de 6 cuadros cada 0,7 s mirando al horizonte (18_*),
                // uno contra el sol (19) y uno de cerca.
                if (_sea is null)
                {
                    var sampler = w.Sampler;
                    _sea = _openSea(w, sampler, rider.Position) ?? _deepDir;
                    var s = _sea;
                    _log(($"Oleaje: marejada {D.ToStringAsFixed(sampler.Swell(s.X, s.Y, s.Z), 2L)} " + $"a {D.ToStringAsFixed((s * w.SurfaceRadius(s)).DistanceTo(rider.Position), 0L)} u; " + "en el agua honda de las otras vistas " + $"{D.ToStringAsFixed(sampler.Swell(_deepDir.X, _deepDir.Y, _deepDir.Z), 2L)}."));
                }
                var d7 = _sea;
                double surface3 = w.SurfaceRadius(d7);
                rider.Position.SetFrom(d7 * (surface3 + 0.12));
                rider.Mode = MotionMode.Grounded;
                rider.Speed = 0.0;
                rider.Climb = 0.0;
                var side = _tangent(d7);
                var sun = game.SunDirection.Clone();
                sun.AddScaled(d7, -game.SunDirection.Dot(d7));
                Vector3 toSun = (sun.Length2 > 1e-6) ? sun.Normalized() : side;
                Vector3 along = (_step < 6) ? side : toSun;
                bool close = _step == 7;
                _eye = (d7 * (surface3 + (close ? 1.2 : 2.5))) - (along * 3.0);
                _look = (d7 * (surface3 - 0.5)) + (along * (close ? 6.0 : 14.0));
                double t2 = _clock - _at;
                if ((_step == 0) && t2 > 2.5 && (_ms is null))
                {
                    _ms = new DartList<double>();
                }
                string name = (_step < 6) ? $"18_oleaje_{_step + 1}" : (_step == 6) ? "19_oleaje_contra_el_sol" : "19_oleaje_de_cerca";
                if (t2 > ((_step == 0) ? 2.2 : ((_step >= 6) ? 1.5 : 0.7)))
                {
                    _shot(name);
                    if ((_step == 0) && t2 < 6.5)
                    {
                        return true;
                    }
                    if (_step == 0)
                    {
                        _logMs("raster oleaje");
                    }
                    _step++;
                    _at = _clock;
                    if (_step > 7)
                    {
                        _phase = 15L;
                        _step = 0L;
                    }
                }
                break;
            case 15:
                // Los peces a la vista antes de lanzar (`pesca_y_cocina.md`
                // §13.2.1): desde 2,2 u sobre la orilla, mirando al agua; 9 s para
                // que salgan las sombras (20) y 10 s más (21).
                if (_shore is null)
                {
                    _eye = _look = null;
                    game.FollowOverride(null, null, 0.0);
                    _phase = 12L;
                    _at = _clock;
                    return true;
                }
                var (d4, o) = _shore.Value;
                double surface = w.SurfaceRadius(d4);
                rider.Position.SetFrom(d4 * (surface + 0.12));
                rider.Mode = MotionMode.Grounded;
                rider.Speed = 0.0;
                rider.Climb = 0.0;
                _eye = (d4 * (surface + 1.6)) + (o * 1.0);
                _look = (d4 * surface) - (o * 4.0);
                double t = _clock - _at;
                if ((_step == 0) && t > 4L && (_ms is null))
                {
                    _ms = new DartList<double>();
                }
                double wait = (_step == 0) ? 9.0 : 10.0;
                if (t > wait)
                {
                    string name3 = (_step == 0) ? "20_peces_a_la_vista" : "21_peces_mas_tarde";
                    _shot(name3);
                    if (t < wait + 0.6)
                    {
                        return true;
                    }
                    var amb = WildAmbient.Live;
                    long sh = (amb is { } t5_ ? ((long?)t5_.Shadows.Fish.Where((ShadowFish f3) => f3.Active).Length) : default(long?)) ?? 0;
                    long near2 = (amb is { } t6_ ? ((long?)t6_.Shadows.Fish.Where((ShadowFish f3) => f3.Active && f3.Position.DistanceTo(_eye) < 12L).Length) : default(long?)) ?? 0;
                    _log(($"{name3}: sombras {sh} (a < 12 u de la cámara {near2}), " + $"patos cazando {((amb is { } t7_ ? ((long?)t7_.HuntingDucks) : default(long?)) ?? 0)}, " + $"comidos {((amb is { } t8_ ? ((long?)t8_.EatenCount) : default(long?)) ?? 0)}, saltos {((amb is { } t9_ ? ((long?)t9_.JumpCount) : default(long?)) ?? 0)}, " + $"anillos {((amb is { } t10_ ? ((long?)t10_.RiseCount) : default(long?)) ?? 0)}."));
                    if (_step == 0)
                    {
                        _logMs($"raster {name3}");
                    }
                    _step++;
                    _at = _clock;
                    if (_step > 1)
                    {
                        _eye = _look = null;
                        game.FollowOverride(null, null, 0.0);
                        _phase = 12L;
                    }
                }
                break;
            case 12:
                // El mismo raster en la superficie, flotando y mirando al frente.
                var d2 = _deepDir;
                if (_clock - _at < 0.1)
                {
                    rider.Position.SetFrom(d2 * (w.SurfaceRadius(d2) + 0.12));
                    rider.Mode = MotionMode.Grounded;
                    rider.Speed = 0.0;
                    rider.Climb = 0.0;
                    double want2 = 0.0;
                    game.Look(0.0, (want2 - game.LookPitch) / FollowCamera.Sensitivity);
                }
                if (_clock - _at > 2.5 && (_ms is null))
                {
                    _ms = new DartList<double>();
                }
                if (_clock - _at > 6.5)
                {
                    _logMs("raster flotando al frente (comparar)");
                    _write("estado.txt", "fin");
                    _log("Fin.");
                    return false;
                }
                break;
        }
        return true;
    }

    public void _onTimings(DartList<FrameTiming> list)
    {
        var ms = _ms;
        if (ms is null)
        {
            return;
        }
        foreach (var f in list)
        {
            ms.Add((double)f.RasterDuration.InMicroseconds / 1000);
        }
    }

    public void _logMs(string name)
    {
        var ms = _ms;
        _ms = null;
        if ((ms is null) || ms.IsEmpty)
        {
            return;
        }
        ms.Sort();
        double avg = ms.Reduce((double a, double b) => a + b) / ms.Length;
        double p95 = ms[D.Clamp(D.Floor((ms.Length * 0.95)), 0L, ms.Length - 1)];
        _log(($"{name} · {D.ToStringAsFixed(avg, 2L)} ms (p95 " + $"{D.ToStringAsFixed(p95, 2L)}) · {ms.Length} cuadros"));
    }

    /// <summary>
    /// Alturas sobre el agua (u, + arriba) de cabeza, hombros, pecho y
    /// pies, de la pose que se ve.
    /// </summary>
    public void _logHeights(WorldGame game, FlightWorld w)
    {
        var t = game.Traveler;
        var head = t.Head.GlobalTransform;
        var torso = t.Torso.GlobalTransform;
        var top = head.Transformed3(Vector3.Create(0.0, 0.062, 0.0));
        var mid = head.Transformed3(Vector3.Create(0.0, 0.024, 0.0));
        var shoulders = torso.Transformed3(Vector3.Create(0.0, 0.072, 0.0));
        var chest = torso.Transformed3(Vector3.Create(0.0, 0.045, 0.0));
        var r = game.LocalState.Rider;
        _log(($"Flotando (afloat {D.S(r.Afloat)}, inWater {D.S(r.InWater)}) respecto al agua: " + $"coronilla {_aboveWaterText(w, top)} u, centro de la cabeza " + $"{_aboveWaterText(w, mid)} u, hombros {_aboveWaterText(w, shoulders)} u, " + $"pecho {_aboveWaterText(w, chest)} u, centro del cuerpo " + $"{_aboveWaterText(w, r.Position)} u."));
    }

    public string _aboveWaterText(FlightWorld w, Vector3 p)
    {
        return D.ToStringAsFixed(_aboveWater(w, p), 3L);
    }

    public double _aboveWater(FlightWorld w, Vector3 p)
    {
        return p.Length - w.SurfaceRadius(p.Normalized());
    }

    /// <summary>De costado y un poco arriba del buzo, bajo el agua.</summary>
    public void _frameDiver(FlightState r)
    {
        var up = r.Position.Normalized();
        var side = _side;
        _eye = r.Position + (side * 1.2) + (up * 0.35);
        _look = r.Position.Clone();
    }

    /// <summary>Hacia dónde mira la cámara (como el pez a mano, §5.2).</summary>
    public Vector3 _camLook(WorldGame game)
    {
        var m = game.CameraNode.GlobalTransform;
        var f = Vector3.Create((double)m.Storage[8], (double)m.Storage[9], (double)m.Storage[10]);
        if (f.Length2 < 1e-8)
        {
            return null;
        }
        f.Normalize();
        return f;
    }

    public SchoolFish _nearestFish(WildController wild, Vector3 from)
    {
        SchoolFish best = default;
        double bestD = DartDouble.Infinity;
        foreach (var f in wild.DebugFish)
        {
            if (f.Fade < 0.5)
            {
                continue;
            }
            double d = f.Position.DistanceToSquared(from);
            if (d < bestD)
            {
                bestD = d;
                best = f;
            }
        }
        return best;
    }

    public double? _nearestFishDist(WildController wild, Vector3 from)
    {
        var f = _nearestFish(wild, from);
        return (f is { } t11_ ? t11_.Position.DistanceTo(from) : default(double?));
    }

    /// <summary>Dirección (en planta) que aleja de todos los peces cerca.</summary>
    public Vector3 _awayFromFish(WildController wild, Vector3 from)
    {
        var up = from.Normalized();
        var sum = new Vector3(default(Vector3.CtorZero));
        foreach (var f in wild.DebugFish)
        {
            var d = from - f.Position;
            double l = d.Length;
            if (l < 1e-6 || l > 6L)
            {
                continue;
            }
            sum.AddScaled(d, 1L / (l * l));
        }
        sum.Sub(up * sum.Dot(up));
        if (sum.Length2 < 1e-10)
        {
            return null;
        }
        sum.Normalize();
        return sum;
    }

    /// <summary>El mar abierto (marejada ≥ 0,5) más cerca de [from], a ≤ 4000 u.</summary>
    public Vector3 _openSea(FlightWorld w, TerrainSampler s, Vector3 from)
    {
        var up = from.Normalized();
        var t = _tangent(up);
        var b = up.Cross(t);
        b.Normalize();
        for (double r = 0.0; r < 4000L; r += 40L)
        {
            long n = System.Math.Max(1L, D.Ceil(((2L * System.Math.PI * r) / 40L)));
            for (long k = 0; k < n; k++)
            {
                double a = (2L * System.Math.PI * k) / n;
                var p = (from + (t * (r * System.Math.Cos(a))) + (b * (r * System.Math.Sin(a)))).Normalized();
                if (s.Swell(p.X, p.Y, p.Z) >= 0.5 && w.IsWater(p))
                {
                    return p;
                }
            }
        }
        return null;
    }

    /// <summary>
    /// Agua de 2,6–6 u de hondo con tierra a 6 u hacia algún lado: la
    /// dirección (unitaria) del punto y hacia dónde queda la tierra.
    /// </summary>
    public (Vector3, Vector3)? _shoreWater(FlightWorld w, Vector3 from)
    {
        var up = from.Normalized();
        var t = _tangent(up);
        var b = up.Cross(t);
        b.Normalize();
        for (double r = 0.0; r < 1500L; r += 6L)
        {
            long n = System.Math.Max(1L, D.Ceil(((2L * System.Math.PI * r) / 6L)));
            for (long k = 0; k < n; k++)
            {
                double a = (2L * System.Math.PI * k) / n;
                var p = (from + (t * (r * System.Math.Cos(a))) + (b * (r * System.Math.Sin(a)))).Normalized();
                if (!w.IsWater(p))
                {
                    continue;
                }
                double deep = w.SurfaceRadius(p) - w.FloorRadius(p);
                if (deep < 2.6 || deep > 6L)
                {
                    continue;
                }
                var pt = _tangent(p);
                var pb = p.Cross(pt);
                pb.Normalize();
                for (long j = 0; j < 8; j++)
                {
                    double aa = (2L * System.Math.PI * j) / 8L;
                    var o = ((pt * System.Math.Cos(aa)) + (pb * System.Math.Sin(aa)));
                    o.Normalize();
                    var land = ((p * w.SurfaceRadius(p)) + (o * 6.0)).Normalized();
                    var near = ((p * w.SurfaceRadius(p)) + (o * 3.0)).Normalized();
                    if ((!w.IsWater(land)) && w.IsWater(near))
                    {
                        return (p, o);
                    }
                }
            }
        }
        return null;
    }

    /// <summary>
    /// El punto de agua con ≥ [depth] u de hondo (y hondo a 6 u a los
    /// cuatro lados) más cerca de [from], en la superficie.
    /// </summary>
    public Vector3 _deepWater(FlightWorld w, Vector3 from, double depth)
    {
        var up = from.Normalized();
        var t = _tangent(up);
        var b = up.Cross(t);
        b.Normalize();
        for (double r = 0.0; r < 1500L; r += 12L)
        {
            long n = System.Math.Max(1L, D.Ceil(((2L * System.Math.PI * r) / 12L)));
            for (long k = 0; k < n; k++)
            {
                double a = (2L * System.Math.PI * k) / n;
                var p = (from + (t * (r * System.Math.Cos(a))) + (b * (r * System.Math.Sin(a)))).Normalized();
                if (!w.IsWater(p))
                {
                    continue;
                }
                if (w.SurfaceRadius(p) - w.FloorRadius(p) < depth)
                {
                    continue;
                }
                bool open = true;
                foreach (var o in DartList<Vector3>.Of(new Vector3[] { t, -t, b, -b }))
                {
                    var p2 = ((p * w.SurfaceRadius(p)) + (o * 6.0)).Normalized();
                    if ((!w.IsWater(p2)) || w.SurfaceRadius(p2) - w.FloorRadius(p2) < depth * 0.7)
                    {
                        open = false;
                        break;
                    }
                }
                if (!open)
                {
                    continue;
                }
                return p * w.SurfaceRadius(p);
            }
        }
        return null;
    }

    public static Vector3 _tangent(Vector3 up)
    {
        var o12_ = up.Cross((System.Math.Abs(up.Y) < 0.9) ? Vector3.Create(0.0, 1.0, 0.0) : Vector3.Create(1.0, 0.0, 0.0));
        o12_.Normalize();
        return o12_;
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
