// Traducido de features/trailer/presentation/trailer_director.dart.
#nullable disable
namespace Worldloom.Features.Trailer.Presentation;
using Inventory = global::Worldloom.Features.Inventory.Domain.Inventory;


/// <summary>Las partes del tráiler (`trailer.md` §3), en orden.</summary>
public sealed partial class Beat : DartEnum
{
    public static readonly Beat Load = new("load", 0);
    public static readonly Beat Settle = new("settle", 1);
    public static readonly Beat Still = new("still", 2);
    public static readonly Beat Day = new("day", 3);
    public static readonly Beat Night = new("night", 4);
    public static readonly Beat Mount = new("mount", 5);
    public static readonly Beat Climb = new("climb", 6);
    public static readonly Beat Fall = new("fall", 7);
    public static readonly Beat Descend = new("descend", 8);
    public static readonly Beat Land = new("land", 9);
    public static readonly Beat Fish = new("fish", 10);
    public static readonly Beat Mirror = new("mirror", 11);
    public static readonly Beat Cruise = new("cruise", 12);
    public static readonly Beat Clip = new("clip", 13);
    public static readonly Beat End = new("end", 14);

    public static readonly DartList<Beat> Values = DartList<Beat>.Unmodifiable(new Beat[] { Load, Settle, Still, Day, Night, Mount, Climb, Fall, Descend, Land, Fish, Mirror, Cruise, Clip, End });

    private Beat(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>
/// `--video-trailer [carpeta] [--fotos]` (`trailer.md`): el recorrido de
/// ~30 s que corre solo, sin HUD, para que el dueño lo grabe con la barra
/// de juegos. Usa las mecánicas de verdad (montar, soltarse, llamar al
/// ave que te atrapa, la caña); el guion solo da los controles, la
/// cámara y, en la subida y la bajada, la altura (el ave sola no sube
/// 550 u en 8 s).
/// </summary>
public partial class TrailerDirector
{
    /// <summary>Encendido por `main.dart` (sin HUD ni pantalla de inicio).</summary>
    public static bool On = false;
    /// <summary>Dónde van `estado.txt` y `medidas.txt`.</summary>
    public static string Dir;
    /// <summary>`--fotos`: anuncia cada momento clave en `estado.txt`.</summary>
    public static bool Shots = false;
    /// <summary>
    /// `--espejo`: en vez del tráiler, la prueba del espejo de los lagos
    /// (`water.md` §14) en un lago de montaña con monte al fondo.
    /// </summary>
    public static bool MirrorTest = false;
    /// <summary>
    /// `--espejo-mar`: la misma prueba en el agua quieta al nivel del mar
    /// (la orilla del tráiler v2, `water.fmat`), comparando con el agua de
    /// antes de `water.md` §14.5 en vez de sin espejo.
    /// </summary>
    public static bool SeaTest = false;
    /// <summary>
    /// `--vuelo-sonido` (`audio.md` §10.9.4): en vez del tráiler, llama al
    /// ave, monta y vuela 60 s de verdad sobre el lago y el mar, bajo,
    /// aleteando a toques para sostenerse; anota la altura cada ½ s para
    /// medir el sonido del crucero en el `audio.wav`.
    /// </summary>
    public static bool SoundFlight = false;
    /// <summary>`--clip-vuelo` (§6.1): en vez del tráiler, el vuelo de [FlightClip].</summary>
    public static bool FlightClip = false;
    public static TrailerDirector _run;
    public const double _climbBack = 9.0;
    public global::Worldloom.Features.Trailer.Presentation.FlightClip _clip;
    /// <summary>`--toma` / `--tomas-fotos` (§6.2).</summary>
    public TitanClip _titanClip;
    public bool _hooked = false;
    public Beat _beat = Beat.Load;
    public double _t = 0.0;
    public double _clock = 0.0;
    public double _rec = -1.0;
    public readonly DartMap<string, double> _beatTimes = new DartMap<string, double>();
    public readonly DartList<string> _notes = new DartList<string>();
    public WorldGame _game;
    public CampController _camp;
    public (Vector3 Lake, double LakeShare, double Score, double Slope, Vector3 Stand)? _spot;
    public (double Distance, Vector3 Look, double Open, Vector3 Peak, double PeakAngle, double PeakDistance, double PeakHeight, double Score, Vector3 Stand, double Trees)? _view;
    public Vector3 _peak;
    public double _startH = TrailerPlan.StartHour;
    public double _endH = TrailerPlan.EndHour;
    public ClimbPath _path;
    public Vector3 _titan;
    public bool _titanSky = false;
    // La subida y la bajada.
    public Vector3 _from = new Vector3(default(Vector3.CtorZero));
    public Vector3 _flat = new Vector3(default(Vector3.CtorZero));
    public double _fromAlt = 0.0;
    public Vector3 _via = new Vector3(default(Vector3.CtorZero));
    public double _viaAlt = 0.0;
    public bool _walked = false;
    // Dónde se posa el ave (pegado a la orilla, tierra adentro).
    public Vector3 _landAt = new Vector3(default(Vector3.CtorZero));
    // La caída: hacia dónde quedaba atrás al soltarse.
    public Vector3 _back = new Vector3(default(Vector3.CtorZero));
    // La cámara mezclada (0..1) hacia la del guion.
    public double _override = 0.0;
    // Medidas.
    public long _frames = 0;
    // Medidas.
    public long _slow = 0;
    public double _worst = 0.0;
    public double _recTime = 0.0;
    public string _worstAt = "";
    public bool _did1 = false;
    public bool _did2 = false;
    public bool _did3 = false;
    public double _mark = 0.0;
    /// <summary>Hacia dónde hay más agua delante (u, cada ½ s).</summary>
    public double _cruiseTurn = 0.0;
    /// <summary>Hacia dónde hay más agua delante (u, cada ½ s).</summary>
    public double _cruiseLog = 0.0;
    /// <summary>Hacia dónde hay más agua delante (u, cada ½ s).</summary>
    public double _cruiseFrom = -1.0;
    /// <summary>Ms de raster por cuadro en la parte que se mide ahora.</summary>
    public DartList<double> _raster;
    public readonly DartMap<string, DartList<double>> _rasterBy = new DartMap<string, DartList<double>>();
    public bool _timing = false;
    /// <summary>
    /// La parte medida ahora y desde cuándo (hora local: se cruza con el
    /// muestreo de `nvidia-smi`, `rendimiento.md` §5).
    /// </summary>
    public string _window;
    public string _windowFrom = "";
    public System.Func<bool> _handsBefore;
    public double _fallTop = 0.0;
    public Vector3 _descHeading = new Vector3(default(Vector3.CtorZero));
    public Vector3 _camHeading;
    public Vector3 _camOff;
    public Vector3 _camView;
    public readonly DartSet<string> _shotsDone = new DartSet<string>();
    public readonly DartStopwatch _wall = D.Also(new DartStopwatch(), o1_ => { o1_.Start(); });

    public struct CtorPrivate { }
    public TrailerDirector(CtorPrivate _)
    {
    }

    public void _mirrorOff(bool off)
    {
        if (SeaTest)
        {
            _game.SeaMirrorOld = off;
        }
        else
        {
            _game.LakeMirrorOff = off;
        }
    }

    public string _p
    {
        get => SeaTest ? "mar_" : "";
    }

    public static void Start()
    {
        if (_run is not null)
        {
            return;
        }
        On = true;
        Dir ??= ($"{DartDirectory.SystemTemp.Path}{DartPlatform.PathSeparator}" + "worldloom_trailer");
        var run = _run = new TrailerDirector(default(TrailerDirector.CtorPrivate));
        new DartDirectory(Dir).CreateSync(recursive: true);
        var frames = TrailerCapture.Dir;
        if (frames is not null)
        {
            new DartDirectory(frames).CreateSync(recursive: true);
        }
        run._state("preparando");
        // Hasta que el juego cargue, un reloj propio; luego, cada cuadro del
        // juego (antes de la física, por `scriptInput`).
        DartTimer.Periodic(new DartDuration(milliseconds: 100L), (DartTimer t) =>
        {
            if (run._hooked)
            {
                t.Cancel();
                return;
            }
            run._tryHook();
        });
    }

    public void _tryHook()
    {
        var camp = CampController.Live;
        if (camp is null)
        {
            return;
        }
        var game = camp.Game;
        if (!game.LoadTimes.ContainsKey("shaders"))
        {
            return;
        }
        _camp = camp;
        _game = game;
        _hooked = true;
        game.ScriptInput = _safeFrame;
        _state(Shots ? "enganchado" : "preparando");
    }

    /// <summary>Un error del guion no debe colgar la toma: se anota y se termina.</summary>
    public FlightInput _safeFrame(double dt)
    {
        try
        {
            return _frame(dt);
        }
        catch (System.Exception e)
        {
            var st = new DartStackTrace();
            _note($"Error en {_beat.EnumName}: {D.S(e)}\n{D.S(st)}");
            _beat = Beat.End;
            _finish();
            return null;
        }
    }

    // ── Cada cuadro ────────────────────────────────────────────────────
    public FlightInput _frame(double dt)
    {
        _clock += dt;
        _t += dt;
        if (_rec >= 0L)
        {
            _rec += dt;
            _frames++;
            _recTime += dt;
            if (dt > _worst)
            {
                _worst = dt;
                _worstAt = $"{_beat.EnumName} {D.ToStringAsFixed(_t, 2L)} s";
            }
            if (dt > ((double)1L / 50L))
            {
                _slow++;
            }
        }
        FlightInput input = ((FlightInput)(_beat switch
        {
            var c2_ when c2_ == Beat.Load => _load(),
            var c3_ when c3_ == Beat.Settle => _settle(),
            var c4_ when c4_ == Beat.Still => _still(),
            var c5_ when c5_ == Beat.Day => _day(dt),
            var c6_ when c6_ == Beat.Night => _night(dt),
            var c7_ when c7_ == Beat.Mount => _mount(dt),
            var c8_ when c8_ == Beat.Climb => _climb(dt),
            var c9_ when c9_ == Beat.Fall => _fall(dt),
            var c10_ when c10_ == Beat.Descend => _descend(dt),
            var c11_ when c11_ == Beat.Land => _land(dt),
            var c12_ when c12_ == Beat.Fish => _fish(dt),
            var c13_ when c13_ == Beat.Mirror => _mirrorTest(),
            var c14_ when c14_ == Beat.Cruise => _cruise(dt),
            var c15_ when c15_ == Beat.Clip => _flyClip(dt),
            var c16_ when c16_ == Beat.End => null,
        }));
        if ((_clip is null) && (_titanClip is null))
        {
            _blendCamera(dt);
        }
        // El video por cuadros (§6): este cuadro, ya dibujado, a PNG.
        if (_rec >= 0L && (_beat != Beat.End))
        {
            TrailerCapture.Grab();
        }
        return input;
    }

    public void _next(Beat b)
    {
        _beatTimes[_beat.EnumName] = _t;
        _beat = b;
        _t = 0.0;
        _did1 = _did2 = _did3 = false;
    }

    // ── Antes de grabar ────────────────────────────────────────────────
    public FlightInput _load()
    {
        // Un momento para que todo arranque (la guía, el ave, el kit).
        if (_t < 2L)
        {
            return new FlightInput();
        }
        _game.SetQualityMode(WorldGame.MeasureQuality ?? QualityMode.High);
        var w = _game.FlightWorld;
        var s = w.Sampler;
        var r = _game.LocalState.Rider;
        var watch = new DartStopwatch();
        watch.Start();
        // v2 (`trailer.md` §2): agua quieta que refleja (lagos y ríos al nivel
        // del mar, `water.fmat`; los lagos de montaña no reflejan la escena)
        // con una montaña alta al fondo y bosque enfrente.
        var finder = new LakeViewFinder(calmWater: (Vector3 d) => w.IsWater(d) && (s.LakeLevel(d.X, d.Y, d.Z) is null) && s.Swell(d.X, d.Y, d.Z) < 0.05, elevation: (Vector3 d) => w.SurfaceRadius(d) - w.SeaRadius, forest: (Vector3 d) =>
        {
            var b = s.Sample(d.X, d.Y, d.Z).Biome;
            return (b == Biome.Forest) || (b == Biome.ColdForest);
        }, radius: w.SeaRadius);
        (double Distance, Vector3 Look, double Open, Vector3 Peak, double PeakAngle, double PeakDistance, double PeakHeight, double Score, Vector3 Stand, double Trees)? view = (MirrorTest && (!SeaTest)) ? _mountainLakeView(r.Position.Normalized()) : finder.Find(r.Position.Normalized());
        _note($"Búsqueda del lago con montaña: {watch.ElapsedMilliseconds} ms.");
        (Vector3 Lake, double LakeShare, double Score, double Slope, Vector3 Stand)? spot = default;
        if (view is not null)
        {
            _view = view.Value;
            _peak = view.Value.Peak;
            var up = view.Value.Stand.Normalized();
            var lakeDir = (view.Value.Stand + (view.Value.Look * 15.0)).Normalized();
            spot = (Lake: lakeDir * w.SurfaceRadius(lakeDir), LakeShare: 1.0, Score: view.Value.Score, Slope: 0.0, Stand: view.Value.Stand);
            _pickHours(up, view.Value.Look);
            _note(($"Lago a {D.ToStringAsFixed(view.Value.Distance, 0L)} u del inicio: " + $"montaña de {D.ToStringAsFixed(view.Value.PeakHeight, 0L)} u a " + $"{D.ToStringAsFixed(view.Value.PeakDistance, 0L)} u " + $"({D.ToStringAsFixed(((view.Value.PeakAngle * 180L) / System.Math.PI), 1L)}° sobre " + $"los ojos), {D.ToStringAsFixed(view.Value.Open, 0L)} u de agua delante, " + $"bosque enfrente {D.Round((view.Value.Trees * 100L))} %. Hora " + $"{D.ToStringAsFixed(_startH, 2L)} → {D.ToStringAsFixed(_endH, 2L)}."));
        }
        else
        {
            spot = _shoreV1(r.Position.Normalized());
            _note("Sin lago con montaña: la orilla de la v1.");
        }
        if (spot is not null)
        {
            _spot = spot.Value;
            _placeAt(spot.Value);
        }
        // El titán más cercano (solo para las medidas: puede verse de paso).
        var titans = (ColossusController.Live is { } t17_ ? t17_.TitanCenters : default(DartList<(Vector3 At, bool Sky)>)) ?? new DartList<(Vector3 At, bool Sky)>();
        double best = DartDouble.Infinity;
        var at = (_spot is { } t18_ ? t18_.Stand : default(Vector3)) ?? r.Position;
        foreach ((Vector3 At, bool Sky) t in titans)
        {
            double d = t.At.DistanceTo(at);
            if (d < best)
            {
                best = d;
                _titan = t.At;
                _titanSky = t.Sky;
            }
        }
        _note((_titan is null) ? "Sin titanes vivos." : ($"Titán {(_titanSky ? "del cielo" : "de tierra o mar")} a " + $"{D.ToStringAsFixed(best, 0L)} u."));
        _next(Beat.Settle);
        return new FlightInput();
    }

    /// <summary>
    /// La hora de la toma: el sol bajo (dorado) y detrás o de costado de la
    /// cámara, que la montaña quede iluminada. Mejor de mañana (el final
    /// también es de mañana, con la misma luz).
    /// </summary>
    public void _pickHours(Vector3 up, Vector3 look)
    {
        var cycle = new DayCycle();
        double best = -1e9;
        for (double h = 6.25; h <= 18.5; h += 0.25)
        {
            if (h > 10.5 && h < 15L)
            {
                continue;
            }
            double sec = cycle.SecondsForLocalHour(up, _game.WorldTime, h);
            var sun = cycle.SunDirection(sec);
            double el = System.Math.Asin(D.Clamp((double)sun.Dot(up), -1.0, 1.0));
            if (el < 0.06)
            {
                continue;
            }
            var flat = _flatTo(up, sun);
            double behind = -flat.Dot(look);
            double score = 1L - (System.Math.Abs((el - 0.22)) / 0.2) + 0.8 * System.Math.Max((double)0L, behind) + 0.3 * (1L - System.Math.Abs(behind)) - ((h > 12L) ? (double)(0.25) : (double)(0L));
            if (score > best)
            {
                best = score;
                _startH = h;
            }
        }
        _endH = (_startH < 12L) ? _startH + 1.25 : 8.75;
    }

    /// <summary>
    /// Para `--espejo`: la mejor vista entre los 12 lagos de montaña más
    /// cercanos (agua del lago, monte detrás).
    /// </summary>
    public (double Distance, Vector3 Look, double Open, Vector3 Peak, double PeakAngle, double PeakDistance, double PeakHeight, double Score, Vector3 Stand, double Trees)? _mountainLakeView(Vector3 here)
    {
        var w = _game.FlightWorld;
        var s = w.Sampler;
        var lakes = D.Build(new DartList<Landmark>(), l19_ =>
        {
            foreach (var l in (s.Atlas is { } t20_ ? t20_.Landmarks : default(DartList<Landmark>)) ?? new DartList<Landmark>())
            {
                if (l.Kind == LandmarkKind.MountainLake)
                {
                    l19_.Add(l);
                }
            }
        });
        lakes.Sort((Landmark a, Landmark b) => D.Compare(Vector3.Create(b.X, b.Y, b.Z).Normalized().Dot(here), Vector3.Create(a.X, a.Y, a.Z).Normalized().Dot(here)));
        (double Distance, Vector3 Look, double Open, Vector3 Peak, double PeakAngle, double PeakDistance, double PeakHeight, double Score, Vector3 Stand, double Trees)? best = default;
        foreach (var l in lakes.Take(12L))
        {
            // Las alturas, sobre el nivel de este lago (la orilla queda 0,4–0,8
            // u arriba del agua).
            double level = w.SeaRadius + l.A;
            var finder = new LakeViewFinder(calmWater: (Vector3 d) => w.IsWater(d) && (s.LakeLevel(d.X, d.Y, d.Z) is not null), elevation: (Vector3 d) => w.SurfaceRadius(d) - level, forest: (Vector3 d) =>
            {
                var b = s.Sample(d.X, d.Y, d.Z).Biome;
                return (b == Biome.Forest) || (b == Biome.ColdForest);
            }, radius: level);
            var c = Vector3.Create(l.X, l.Y, l.Z);
            c.Normalize();
            (double Distance, Vector3 Look, double Open, Vector3 Peak, double PeakAngle, double PeakDistance, double PeakHeight, double Score, Vector3 Stand, double Trees)? v = finder.Find(c, reach: l.Radius + 300L);
            if ((v is not null) && ((best is null) || v.Value.Score > best.Value.Score))
            {
                best = v.Value;
            }
        }
        return best;
    }

    /// <summary>
    /// 60 s de vuelo de verdad: despega, se queda bajo sobre el agua
    /// (5 u), sube a 15 u a mitad y vuelve a bajar; aletea a toques cuando
    /// queda bajo la altura pedida, como un jugador. Gira hacia donde hay
    /// más agua.
    /// </summary>
    public FlightInput _cruise(double dt)
    {
        var w = _game.FlightWorld;
        var b = _game.LocalState.Bird.Body;
        var up = b.Position.Normalized();
        if (_cruiseFrom < 0L)
        {
            _cruiseFrom = _rec;
            _note($"Despega a los {D.ToStringAsFixed(_rec, 2L)} s del audio.");
        }
        double want = (_t < 25L) ? 5.0 : ((_t < 45L) ? 15.0 : 4.0);
        double h = b.Position.Length - w.SurfaceRadius(up);
        // Cada ½ s: anota y elige el rumbo con más agua a 30–120 u.
        if (_t - _cruiseLog >= 0.5 || (_cruiseLog == 0))
        {
            _cruiseLog = _t;
            var fwd = _flatTo(up, b.Forward);
            var side = up.Cross(fwd);
            side.Normalize();
            double best = -1.0;
            double bestA = 0.0;
            for (double a = -1.0; a <= 1.0; a += 0.25)
            {
                var d = ((fwd * System.Math.Cos(a)) + (side * System.Math.Sin(a)));
                d.Normalize();
                double water = 0.0;
                foreach (double r in DartList<double>.Unmodifiable(new double[] { 30.0, 60.0, 90.0, 120.0 }))
                {
                    if (w.IsWater((b.Position + (d * r)).Normalized()))
                    {
                        water += 1L;
                    }
                }
                double score = water - 0.3 * System.Math.Abs(a);
                if (score > best)
                {
                    best = score;
                    bestA = a;
                }
            }
            _cruiseTurn = D.Clamp((double)(bestA * 2L), -1.0, 1.0);
            _note(($"crucero {D.ToStringAsFixed(_rec, 2L)} s: alto " + $"{D.ToStringAsFixed(h, 1L)} u (pide {D.ToStringAsFixed(want, 0L)}), " + $"{(w.IsWater(up) ? "agua" : "tierra")}, " + $"{D.ToStringAsFixed(b.Speed, 1L)} u/s, empuje " + $"{D.ToStringAsFixed(b.Lift, 2L)}, cargas " + $"{D.ToStringAsFixed(b.Charges, 1L)}"));
        }
        // Toques de aleteo: 0,3 s apretado cada 0,7 s mientras está bajo.
        bool tap = (h < want || b.IsGrounded) && (D.Mod(_t, 0.7)) < 0.3;
        if (_t >= 60L)
        {
            _note($"Fin del vuelo a los {D.ToStringAsFixed(_rec, 2L)} s del audio.");
            _next(Beat.End);
            _finish();
            return new FlightInput();
        }
        return new FlightInput(turn: _cruiseTurn, action: tap);
    }

    public void _onTimings(DartList<FrameTiming> list)
    {
        var into = _raster;
        if (into is null)
        {
            return;
        }
        foreach (var f in list)
        {
            into.Add((double)f.RasterDuration.InMicroseconds / 1000);
        }
    }

    public void _measure(string name)
    {
        if (!_timing)
        {
            _timing = true;
            SchedulerBinding.Instance.AddTimingsCallback(_onTimings);
        }
        var now = DartDateTime.Now().ToIso8601String();
        if (_window is not null)
        {
            _note($"ventana {D.S(_window)}: {_windowFrom} → {now}");
        }
        _window = name;
        _windowFrom = now;
        _raster = (name is null) ? (DartList<double>)(null) : (DartList<double>)((_rasterBy[name] = new DartList<double>()));
    }

    /// <summary>Calma con espejo, sin espejo y con viento: 4 s medidos cada una.</summary>
    public FlightInput _mirrorTest()
    {
        _aimAt(_target(), pitch: 0.1, rate: 6.0);
        if (!_did1)
        {
            _did1 = true;
            _note(($"Espejo de {(SeaTest ? "el agua al nivel del mar" : "los lagos")}: " + $"{((QualityMode)(object)_game.QualityMode.Value).EnumName}."));
        }
        if (_t > 1.5 && _t < 5.5)
        {
            if (_raster is null)
            {
                _measure("con espejo (calma)");
            }
            if (_t > 5.0)
            {
                _shot($"{_p}espejo_calma");
            }
        }
        else if (_t >= 5.5 && _t < 6.5)
        {
            _measure(null);
            _mirrorOff(true);
        }
        else if (_t >= 6.5 && _t < 10.5)
        {
            if (_raster is null)
            {
                _measure(SeaTest ? "agua de antes" : "sin espejo");
            }
            if (_t > 10.0)
            {
                _shot(SeaTest ? "mar_antes" : "sin_espejo");
            }
        }
        else if (_t >= 10.5 && _t < 13.0)
        {
            _measure(null);
            _mirrorOff(false);
            if (!_did2)
            {
                _did2 = true;
                _forceWeather(TrailerPlan.WindyIntensity);
            }
        }
        else if (_t >= 13.0 && _t < 17.0)
        {
            if (_raster is null)
            {
                _measure("con espejo (viento)");
                _note(("Viento sobre el lago: " + $"{(D.ToStringAsFixed(((_game.Weather is { } t21_ ? ((double?)t21_.Now.Wind) : default(double?)) ?? 0.0), 2L))}."));
            }
            if (_t > 16.5)
            {
                _shot($"{_p}espejo_viento");
            }
        }
        else if (_t >= 17.0)
        {
            _measure(null);
            foreach (var e in _rasterBy.Entries)
            {
                var ms = D.Build(new DartList<double>(), l22_ =>
                {
                    l22_.AddAll(((DartList<double>)(object)e.Value));
                });
                ms.Sort();
                if (ms.IsEmpty)
                {
                    continue;
                }
                double avg = ms.Reduce((double a, double b) => a + b) / ms.Length;
                double p95 = ms[D.Clamp(D.Floor((ms.Length * 0.95)), 0L, ms.Length - 1)];
                _note(($"{((string)(object)e.Key)} · raster {D.ToStringAsFixed(avg, 2L)} ms (p95 " + $"{D.ToStringAsFixed(p95, 2L)} ms, {ms.Length} cuadros)."));
            }
            SchedulerBinding.Instance.RemoveTimingsCallback(_onTimings);
            _next(Beat.End);
            _finish();
        }
        return new FlightInput();
    }

    /// <summary>La v1: la orilla de un lago de montaña del atlas.</summary>
    public (Vector3 Lake, double LakeShare, double Score, double Slope, Vector3 Stand)? _shoreV1(Vector3 here)
    {
        var w = _game.FlightWorld;
        var s = w.Sampler;
        var finder = new ShoreFinder(isLake: (Vector3 d) => (s.LakeLevel(d.X, d.Y, d.Z) is not null) && w.IsWater(d), isWater: w.IsWater, ground: w.SurfaceRadius, radius: w.SeaRadius);
        var lakes = D.Build(new DartList<Vector3>(), l23_ =>
        {
            foreach (var l in (s.Atlas is { } t24_ ? t24_.Landmarks : default(DartList<Landmark>)) ?? new DartList<Landmark>())
            {
                if (l.Kind == LandmarkKind.MountainLake)
                {
                    l23_.Add(D.Also(Vector3.Create(l.X, l.Y, l.Z), o25_ => { o25_.Normalize(); }));
                }
            }
        });
        lakes.Sort((Vector3 a, Vector3 b) => D.Compare(b.Dot(here), a.Dot(here)));
        (Vector3 Lake, double LakeShare, double Score, double Slope, Vector3 Stand)? spot = default;
        foreach (var c in lakes.Take(12L))
        {
            (Vector3 Lake, double LakeShare, double Score, double Slope, Vector3 Stand)? found = finder.Find(c, reach: 400.0);
            if ((found is not null) && ((spot is null) || found.Value.Score > spot.Value.Score))
            {
                spot = found.Value;
            }
        }
        return spot ?? finder.Find(here);
    }

    /// <summary>
    /// El viajero a la orilla, 1.ª persona; el ave espera detrás, fuera de
    /// cuadro.
    /// </summary>
    public void _placeAt((Vector3 Lake, double LakeShare, double Score, double Slope, Vector3 Stand) spot)
    {
        var w = _game.FlightWorld;
        var ride = _game.LocalState;
        var r = ride.Rider;
        var up = spot.Stand.Normalized();
        var toLake = (_view is { } t26_ ? t26_.Look : default(Vector3)) ?? _flatTo(up, spot.Lake - spot.Stand);
        r.Position.SetFrom(up * (w.SurfaceRadius(up) + FlightTuning.Traveler.GroundOffset));
        r.Forward = toLake.Clone();
        r.Speed = 0.0;
        r.Climb = 0.0;
        r.Mode = MotionMode.Grounded;
        r.Drift.SetZero();
        var birdDir = (spot.Stand - (toLake * 22.0)).Normalized();
        if (ride.Status == BirdStatus.Wild)
        {
            ride.Status = BirdStatus.Tame;
        }
        bool ok = _game.SummonBird(birdDir * w.SurfaceRadius(birdDir), toLake.Clone());
        if (!ok)
        {
            _note("No se pudo invocar el ave.");
        }
    }

    /// <summary>
    /// Hacia dónde mira la toma: la montaña, girada [yaw] rad a la
    /// izquierda.
    /// </summary>
    public Vector3 _target(double yaw = 0.0)
    {
        (Vector3 Lake, double LakeShare, double Score, double Slope, Vector3 Stand)? spot = _spot;
        if (spot is null)
        {
            return _game.LocalState.Rider.Position;
        }
        var up = spot.Value.Stand.Normalized();
        var look = (_view is { } t27_ ? t27_.Look : default(Vector3)) ?? _flatTo(up, spot.Value.Lake - spot.Value.Stand);
        var left = up.Cross(look);
        left.Normalize();
        return spot.Value.Stand + (((look * System.Math.Cos(yaw)) + (left * System.Math.Sin(yaw))) * 100.0);
    }

    public FlightInput _settle()
    {
        if (!_did1)
        {
            _did1 = true;
            // La noche una vez antes de grabar: lo que se prepara al oscurecer
            // (estrellas, luces) daba un tirón de 250 ms en pleno timelapse.
            _game.SetHour(22.0);
            _forceWeather(0.0);
            // Sin manos hasta la pesca: en el paisaje solo estorban.
            _handsBefore = _camp.HideHands;
            _camp.HideHands = () => true;
        }
        if (_t > 1.5 && (!_did2))
        {
            _did2 = true;
            _game.SetHour(_startH);
        }
        // A la izquierda de la montaña, a la altura de los ojos: el giro del
        // día la centra.
        _aimAt(_target(yaw: TrailerPlan.DayYaw), pitch: 0.0, rate: 6.0);
        if (_t < TrailerPlan.SettleSec)
        {
            return new FlightInput();
        }
        if (FlightClip)
        {
            (double Distance, Vector3 Look, double Open, Vector3 Peak, double PeakAngle, double PeakDistance, double PeakHeight, double Score, Vector3 Stand, double Trees)? view = _view;
            if (view is null)
            {
                throw new DartStateError("Sin lago con montaña.");
            }
            var clip = (_clip ??= new global::Worldloom.Features.Trailer.Presentation.FlightClip(_game, view.Value, _note));
            if (!clip.Prepare((double)1L / 60L))
            {
                return new FlightInput();
            }
        }
        if (TitanClip.On)
        {
            (double Distance, Vector3 Look, double Open, Vector3 Peak, double PeakAngle, double PeakDistance, double PeakHeight, double Score, Vector3 Stand, double Trees)? view = _view;
            if (view is null)
            {
                throw new DartStateError("Sin lago con montaña.");
            }
            var clip = (_titanClip ??= new TitanClip(_game, _camp, view.Value, _noteNow));
            if (TitanClip.Stills)
            {
                _state("fotos");
                _next(Beat.Clip);
                return new FlightInput();
            }
            if (!clip.Prepare((double)1L / 60L))
            {
                return clip.Input();
            }
        }
        // Por cuadros, el audio tiene que estar listo antes del primero.
        if (TrailerCapture.On && (!MusicController.Ready) && _t < 40L)
        {
            return new FlightInput();
        }
        if (!TitanClip.On)
        {
            _game.SetHour(_startH);
            _forceWeather(0.0);
        }
        _rec = 0.0;
        if (TrailerCapture.On)
        {
            if (MusicController.Ready)
            {
                MusicController.StartRecording();
            }
            else
            {
                _note("El audio no arrancó: el video va sin sonido.");
            }
        }
        _state("grabar");
        _next(MirrorTest ? Beat.Mirror : SoundFlight ? Beat.Mount : (FlightClip || TitanClip.On) ? Beat.Clip : Beat.Still);
        return new FlightInput();
    }

    public FlightInput _flyClip(double dt)
    {
        var titan = _titanClip;
        if (titan is not null)
        {
            if (TitanClip.Stills ? titan.Photos((double)1L / 60L) : titan.Frame(dt, _t))
            {
                _next(Beat.End);
                _finish();
            }
            return titan.Input();
        }
        if (_clip.Frame(dt, _t))
        {
            _next(Beat.End);
            _finish();
        }
        return new FlightInput();
    }

    /// <summary>
    /// El clima forzado, sin fundido (forzado desde hace un minuto del
    /// mundo).
    /// </summary>
    public void _forceWeather(double intensity)
    {
        if (_game.Weather is { } t28_) t28_.Force(intensity, _game.WorldTime - 60L);
    }

    // ── La toma ────────────────────────────────────────────────────────
    public FlightInput _still()
    {
        if (_t > 0.5)
        {
            _shot("0_quieto");
        }
        if (_t >= TrailerPlan.StillSec)
        {
            _next(Beat.Day);
        }
        return new FlightInput();
    }

    public FlightInput _day(double dt)
    {
        double k0 = D.Clamp((double)((_t - dt) / TrailerPlan.DaySec), 0.0, 1.0);
        double k1 = D.Clamp((double)(_t / TrailerPlan.DaySec), 0.0, 1.0);
        double d = TrailerPlan.Ease(k1) - TrailerPlan.Ease(k0);
        _look(TrailerPlan.DayYaw * d, TrailerPlan.DayPitch * d);
        if (k1 > 0.95)
        {
            _shot("1_montana");
        }
        if (k1 >= 1L)
        {
            _next(Beat.Night);
        }
        return new FlightInput();
    }

    public FlightInput _night(double dt)
    {
        double k = D.Clamp((double)(_t / TrailerPlan.NightSec), 0.0, 1.0);
        _game.SetHour(TrailerPlan.TimelapseHour(k, _startH, _endH));
        // Casi quieta: un giro mínimo, para que no sea una foto.
        double k0 = D.Clamp((double)((_t - dt) / TrailerPlan.NightSec), 0.0, 1.0);
        _look((-0.04) * (TrailerPlan.Smooth(k) - TrailerPlan.Smooth(k0)), 0.0);
        if (k > TrailerPlan.DuskAt - 0.04)
        {
            _shot("2_atardecer");
        }
        if (k > ((TrailerPlan.DuskAt + TrailerPlan.DawnAt) / 2L))
        {
            _shot("3_noche");
        }
        if (k > 0.93)
        {
            _shot("4_amanecer");
        }
        // En plena noche se carga un poco el cielo: más nubes para cruzar,
        // sin lluvia (`clima`: 0,32 → cobertura ~0,52, sin gotas).
        if (k > 0.5 && (!_did2))
        {
            _did2 = true;
            _forceWeather(TrailerPlan.CloudyIntensity);
        }
        if (_t >= TrailerPlan.CallAt && (!_did1))
        {
            _did1 = true;
            _game.CallBird();
        }
        if (k >= 1L)
        {
            _next(Beat.Mount);
        }
        return new FlightInput();
    }

    public FlightInput _mount(double dt)
    {
        if (SoundFlight && (!_did3))
        {
            _did3 = true;
            _game.CallBird();
            _note($"Llama al ave a los {D.ToStringAsFixed(_rec, 2L)} s del audio.");
        }
        var ride = _game.LocalState;
        var bird = ride.Bird;
        var me = ride.Rider.Position;
        // La vista sigue al ave mientras llega y se posa.
        if ((!ride.Mounted) && (!ride.Mounting))
        {
            _aimAt(bird.Body.Position + (me.Normalized() * 0.25), pitch: null, rate: 3.2);
        }
        if (_t > 0.6)
        {
            _shot("5_ave_llega");
        }
        bool close = bird.Body.Position.DistanceTo(me) < 2.2;
        if ((!ride.Mounted) && (!ride.Mounting) && (bird.Mode == BirdMode.Waiting) && close && _clock - _mark > 0.8)
        {
            _mark = _clock;
            _game.Interact(aimed: true);
        }
        if (ride.Mounting)
        {
            _shot("6_montando");
        }
        if (ride.Mounted && SoundFlight)
        {
            _note($"Montó a los {D.ToStringAsFixed(_rec, 2L)} s del audio.");
            _next(Beat.Cruise);
            return new FlightInput();
        }
        if (ride.Mounted)
        {
            _planClimb();
            _note($"Montó a los {D.ToStringAsFixed(_t, 1L)} s del final de la noche.");
            _next(Beat.Climb);
            return new FlightInput();
        }
        if (_t > TrailerPlan.MountWait && (!ride.Mounting))
        {
            _note("El ave no llegó a tiempo: se monta a la fuerza.");
            _game.Interact(aimed: true);
            if (_t > TrailerPlan.MountWait + 2L)
            {
                _next(Beat.End);
                _finish();
            }
        }
        return new FlightInput();
    }

    /// <summary>
    /// La subida por donde hay nubes (con el reloj de ahora: se mueven con
    /// el viento y con la hora).
    /// </summary>
    public void _planClimb()
    {
        var w = _game.FlightWorld;
        var b = _game.LocalState.Bird.Body;
        var up = b.Position.Normalized();
        var look = (_view is { } t29_ ? t29_.Look : default(Vector3)) ?? _flatTo(up, b.Forward);
        var cycle = new DayCycle();
        double t0 = _game.WorldTime;
        var sunFlat = _flatTo(up, cycle.SunDirection(t0));
        var f = _game.CloudField;
        var watch = new DartStopwatch();
        watch.Start();
        (double Below, double Clouds, ClimbPath Path) plan = ClimbPath.Plan(start: b.Position.Clone(), away: -look, sunFlat: sunFlat, radius: w.SeaRadius, seconds: TrailerPlan.ClimbSec, low: (Vector3 p, double t) => (f is { } t30_ ? t30_.Density(p, t0 + t) : default(double?)) ?? 0.0, high: (Vector3 p, double t) => (f is { } t31_ ? t31_.High.Density(p, t0 + t) : default(double?)) ?? 0.0);
        _path = plan.Path;
        _note(($"Subida: {watch.ElapsedMilliseconds} ms; nube cruzada " + $"{D.ToStringAsFixed(plan.Clouds, 1L)}, nube alta debajo de donde se " + $"suelta {D.ToStringAsFixed(plan.Below, 1L)}."));
    }

    public FlightInput _climb(double dt)
    {
        var b = _game.LocalState.Bird.Body;
        var path = _path;
        double k = D.Clamp((double)(_t / TrailerPlan.ClimbSec), 0.0, 1.0);
        b.Position.SetFrom(path.At(k));
        var heading = path.Heading(k);
        b.Forward = heading.Clone();
        _flat = heading;
        double alt = path.Altitude(k);
        if (alt > 70L)
        {
            _shot("7_entra_nubes");
        }
        if (alt > 250L)
        {
            _shot("8_sobre_nubes");
        }
        if (alt > 500L)
        {
            _shot("9_capa_alta");
        }
        if (k > 0.9)
        {
            _shot("10_cima");
        }
        if (k >= 1L)
        {
            // Soltarse en la cima: la vista a pie queda en 3.ª.
            _game.FootFirstPerson = false;
            _back = -heading;
            _game.Interact();
            _note($"Se soltó a {D.ToStringAsFixed(alt, 0L)} u sobre el mar.");
            _next(Beat.Fall);
            return new FlightInput();
        }
        return new FlightInput(pitch: 0.75, action: D.IsEven(D.Floor((_t * 3.2))));
    }

    public FlightInput _fall(double dt)
    {
        var ride = _game.LocalState;
        double sea = _game.FlightWorld.SeaRadius;
        if (_t <= TrailerPlan.PlungeSec && (!ride.Mounted))
        {
            // La picada del guion: la altura con easing; lo horizontal, la
            // física. Al terminar sigue la caída de verdad, ya abierto.
            var r = ride.Rider;
            if (_t <= dt + 1e-9)
            {
                _fallTop = r.Position.Length - sea;
            }
            double alt = _fallTop - TrailerPlan.Plunge(_t);
            double v = (TrailerPlan.Plunge(_t) - TrailerPlan.Plunge(_t - dt)) / dt;
            r.Position.SetFrom(r.Position.Normalized() * (sea + alt));
            r.Climb = -System.Math.Max(v, 8.0);
            // El ave baja con la picada (sin eso quedaba 280 u arriba y no
            // llegaba): la atrapada sigue siendo la del juego.
            var b = ride.Bird.Body;
            double drop = TrailerPlan.Plunge(_t) - TrailerPlan.Plunge(_t - dt);
            b.Position.SetFrom(b.Position.Normalized() * (b.Position.Length - drop));
        }
        if (_t > 0.8)
        {
            _shot("11_cayendo");
        }
        if (_t > 2.2)
        {
            _shot("12_mundo_abajo");
        }
        if (_t >= TrailerPlan.FallCallAt && (!_did1))
        {
            _did1 = true;
            _game.CallBird();
        }
        if (_did1 && _t > TrailerPlan.FallCallAt + 0.8)
        {
            _shot("13_ave_viene");
        }
        if (ride.Mounted)
        {
            _shot("14_atrapado");
            // El cielo vuelve a despejarse de a poco (las nubes tapaban la
            // montaña al final): fundido del clima ya empezado.
            if (_game.Weather is { } t32_) t32_.Force(0.0, _game.WorldTime - 8L);
            _note(($"El ave lo atrapó a los {D.ToStringAsFixed(_t, 1L)} s de soltarse, " + $"a {D.ToStringAsFixed((ride.Rider.Position.Length - _game.FlightWorld.SeaRadius), 0L)} u."));
            _startDescent();
            _next(Beat.Descend);
            return new FlightInput();
        }
        if (_t > TrailerPlan.CatchWait)
        {
            if (!_did2)
            {
                _did2 = true;
                _note("El ave no lo atrapó: se invoca debajo (la mecánica de V).");
                var r = ride.Rider;
                _game.SummonBird(r.Position, r.Forward, air: true);
            }
            if (_t > TrailerPlan.CatchWait + 2L)
            {
                _next(Beat.End);
                _finish();
            }
        }
        // En picada (W) cruza la nube de abajo; después se abre (S) para que
        // el ave lo alcance.
        if (_t < TrailerPlan.FallDiveSec)
        {
            return new FlightInput(pitch: 1.0);
        }
        if (_t >= TrailerPlan.FallBrakeAt)
        {
            return new FlightInput(pitch: -1.0);
        }
        return new FlightInput();
    }

    public void _startDescent()
    {
        var b = _game.LocalState.Bird.Body;
        var w = _game.FlightWorld;
        _from = b.Position.Clone();
        _fromAlt = _from.Length - w.SeaRadius;
        (Vector3 Lake, double LakeShare, double Score, double Slope, Vector3 Stand)? spot = _spot;
        var up0 = ((spot is { } t33_ ? t33_.Stand : default(Vector3)) ?? _from).Normalized();
        var toLake = (_view is { } t34_ ? t34_.Look : default(Vector3)) ?? ((spot is null) ? _flatTo(up0, b.Forward) : _flatTo(up0, spot.Value.Lake - spot.Value.Stand));
        // Se posa pegado a la orilla, 3,5 u tierra adentro y un poco a la
        // derecha (a un costado se iba al agua donde la orilla se curva): el
        // viajero baja a la derecha y camina hasta el borde; el ave queda
        // detrás, fuera de cuadro.
        var right = toLake.Cross(up0);
        right.Normalize();
        var endDir = ((spot is { } t35_ ? t35_.Stand : default(Vector3)) ?? _from).Normalized();
        if (spot is not null)
        {
            // Detrás de la orilla (a un costado, donde la orilla se curva, el
            // viajero bajaba al agua): la cámara fija del final mira el lago y
            // el ave se posa a su espalda.
            foreach (var it36_ in DartList<(double, double)>.Unmodifiable(new (double, double)[] { (3.5, 1.5), (3.5, -1.5), (5.0, 0.0) }))
            {
                double back = it36_.Item1;
                double side = it36_.Item2;
                var p = spot.Value.Stand - (toLake * back) + (right * side);
                var d = p.Normalized();
                if ((!w.IsWater(d)) && (!w.IsWater((p + (right * 2.6)).Normalized())))
                {
                    endDir = d;
                    break;
                }
            }
        }
        _landAt = endDir * w.SurfaceRadius(endDir);
        // Llega desde tierra hacia el lago: la montaña queda delante.
        var viaDir = (_landAt - (toLake * 150.0)).Normalized();
        _via = viaDir * w.SeaRadius;
        _viaAlt = System.Math.Max(w.SurfaceRadius(viaDir) - w.SeaRadius + 60L, 60.0);
        _flat = toLake;
    }

    public FlightInput _descend(double dt)
    {
        var b = _game.LocalState.Bird.Body;
        var w = _game.FlightWorld;
        double sea = w.SeaRadius;
        double k = D.Clamp((double)(_t / TrailerPlan.DescendSec), 0.0, 1.0);
        double s = TrailerPlan.DescendAltitude(0.0, 1.0, k);
        var endDir = _landAt.Normalized();
        double endAlt = w.SurfaceRadius(endDir) - sea + TrailerPlan.HandOffAbove;
        var p0 = _from.Normalized() * sea;
        var p2 = endDir * sea;
        var pos = ((p0 * ((1L - s) * (1L - s))) + (_via * (2L * (1L - s) * s)) + (p2 * (s * s))).Normalized();
        double alt = _fromAlt * (1L - s) * (1L - s) + _viaAlt * 2L * (1L - s) * s + endAlt * s * s;
        var before = b.Position.Clone();
        b.Position.SetFrom(pos * (sea + alt));
        var heading = _flatTo(pos, b.Position - before);
        if (heading.Length2 > 0.5 && (b.Position - before).Length > 1e-3)
        {
            // El ave mira hacia donde va (suave).
            var f = b.Forward + ((heading - b.Forward) * (1L - System.Math.Exp((-6L) * dt)));
            b.Forward = _flatTo(pos, f);
            _descHeading = heading;
        }
        if (k > 0.25)
        {
            _shot("15_picada");
        }
        if (k > 0.6)
        {
            _shot("16_montana_delante");
        }
        if (k > 0.72)
        {
            _shot("16_1_bajando");
        }
        if (k > 0.78)
        {
            _shot("16_2_bajando");
        }
        if (k > 0.84)
        {
            _shot("16_3_bajando");
        }
        if (k > 0.9)
        {
            _shot("17_llegando");
        }
        if (k >= 1L)
        {
            b.Speed = 0.0;
            _next(Beat.Land);
            return new FlightInput();
        }
        return new FlightInput(pitch: (k < 0.7) ? -0.35 : 0.0);
    }

    public FlightInput _land(double dt)
    {
        var ride = _game.LocalState;
        var b = ride.Bird.Body;
        var w = _game.FlightWorld;
        // Baja los últimos 2 u despacio, quieta sobre el lugar (sin la
        // rapidez de la física, que la llevaba al lago); se posa sola.
        if ((!b.IsGrounded) && _t < 1.6)
        {
            var dir = b.Position.Normalized();
            var to = _landAt.Normalized();
            var up = (dir + ((to - dir) * (1L - System.Math.Exp((-8L) * dt)))).Normalized();
            b.Speed = 0.0;
            b.Climb = 0.0;
            double ground = w.SurfaceRadius(up) + ride.Bird.Genome.GroundOffset;
            double target = ground + (b.Position.Length - ground) * System.Math.Exp((-4L) * dt);
            b.Position.SetFrom(up * target);
            b.Speed *= System.Math.Exp((-3L) * dt);
        }
        if ((b.IsGrounded || _t > 1.8) && (!_did1))
        {
            _did1 = true;
            _shot("18_posada");
            _game.FootFirstPerson = true;
            _game.Interact();
            _mark = _clock;
        }
        if (_did1 && (!ride.Mounted) && (!ride.Mounting) && _clock - _mark > 0.6)
        {
            _next(Beat.Fish);
        }
        if (_t > 5L)
        {
            _note("No se bajó del ave a tiempo.");
            _next(Beat.Fish);
        }
        return new FlightInput();
    }

    public FlightInput _fish(double dt)
    {
        (Vector3 Lake, double LakeShare, double Score, double Slope, Vector3 Stand)? spot = _spot;
        if (!_did1)
        {
            _did1 = true;
            System.Func<bool> hands = _handsBefore;
            if (hands is not null)
            {
                _camp.HideHands = hands;
            }
            var inv = _camp.Inventory;
            if (inv.Count(Items.Cana) == 0)
            {
                inv.Add(Items.Cana, 1L);
            }
            long? slot = inv.BringToBar(Items.Cana, swapWith: () => D.L(_camp.Selected.Value));
            if (slot is not null)
            {
                _camp.Select(slot.Value);
            }
        }
        // Camina a la orilla (el ave queda al costado) con la caña en la mano.
        if ((spot is not null) && (!_walked))
        {
            _aimAt(_target(), pitch: 0.12, rate: 5.0);
            var me = _game.LocalState.Rider.Position;
            var up = me.Normalized();
            var gap = spot.Value.Stand - me;
            var flat = gap - (up * gap.Dot(up));
            // Con margen: caminando no frena en seco (con 0,8 u entraba al agua).
            var ahead = (me + (_flatTo(up, flat) * 2.5)).Normalized();
            if (flat.Length > 0.9 && _t < 3.0 && (!_game.FlightWorld.IsWater(ahead)))
            {
                return new FlightInput(pitch: 1.0);
            }
            _walked = true;
            _t = 0.0;
        }
        // Apunta al agua cerca (el corcho cae a unos 6–9 u) y, lanzado, sube
        // la vista a la montaña y su reflejo.
        _aimAt(_target(), pitch: _did3 ? 0.04 : 0.24, rate: _did3 ? 1.6 : 4.0);
        if (_t > 0.8 && (!_did2))
        {
            _did2 = true;
            _shot("19_cana");
            _camp.Use();
            _mark = _clock;
        }
        if (_did2 && (!_did3) && _clock - _mark >= TrailerPlan.ChargeSec)
        {
            _did3 = true;
            _camp.UseUp();
            _mark = _clock;
        }
        if (_did3 && _clock - _mark > 0.9)
        {
            _shot("20_lanzado");
        }
        if (_did3 && _clock - _mark > TrailerPlan.EndShotSec - 0.4)
        {
            _shot("21_reflejo");
        }
        if (_did3 && _clock - _mark > TrailerPlan.EndShotSec)
        {
            _next(Beat.End);
            _finish();
        }
        return new FlightInput();
    }

    /// <summary>
    /// En la subida, la caída y la picada la cámara del guion se mezcla con
    /// la de siempre. Subiendo va detrás del ave mirando adelante y un poco
    /// arriba (las nubes pasan, el sol); cayendo sube detrás del viajero y
    /// se inclina a mirar abajo (el mundo bajo las nubes); en la picada va
    /// detrás del ave con la montaña en cuadro. Se suaviza relativa al
    /// viajero: al cambiar de parte no salta.
    /// </summary>
    public void _blendCamera(double dt)
    {
        bool active = (_beat == Beat.Climb) || (_beat == Beat.Fall) || (_beat == Beat.Descend) || ((_beat == Beat.Land) && (!_did1));
        double want = active ? 1.0 : 0.0;
        _override = (want > _override) ? System.Math.Min(want, _override + (dt / 0.9)) : System.Math.Max(want, _override - (dt / 0.9));
        if (_override <= 0L)
        {
            _camOff = null;
            _camView = null;
            _game.FollowOverride(null, null, 0.0);
            return;
        }
        var r = _game.LocalState.Rider.Position;
        var up = r.Normalized();
        Vector3 off = default;
        Vector3 view = default;
        double rate = 4.0;
        if (_beat == Beat.Climb)
        {
            double k2 = D.Clamp((double)(_t / TrailerPlan.ClimbSec), 0.0, 1.0);
            off = (_flat * (-_climbBack)) + (up * 2.2);
            // Arriba al subir; al llegar a la cima, un poco abajo del horizonte
            // (el mar de nubes bajo el sol).
            double top = TrailerPlan.Smooth((k2 - 0.7) / 0.3);
            double lift = 0.2 * (1L - top) - 0.22 * top;
            var o37_ = (_flat + (up * lift));
            o37_.Normalize();
            view = o37_;
            // En la cima, hacia el sol si está adelante (el sol fuerte sobre las
            // nubes).
            var cycle = new DayCycle();
            var sun = cycle.SunDirection(_game.WorldTime);
            if (_flatTo(up, sun).Dot(_flat) > 0.1 && sun.Dot(up) > 0L)
            {
                double w = 0.2 * TrailerPlan.Smooth((k2 - 0.65) / 0.3);
                var o38_ = ((view * (1L - w)) + (sun * w));
                o38_.Normalize();
                view = o38_;
            }
        }
        else if (_beat == Beat.Fall)
        {
            // Sube detrás y arriba, y mira abajo.
            double d = TrailerPlan.FallCamDistance(_t);
            off = (_back * (d * 0.7)) + (up * (d * 1.2));
            var o39_ = ((up * (-0.9)) - (_back * 0.45));
            o39_.Normalize();
            view = o39_;
            rate = 1.8;
        }
        else
        {
            // El rumbo, suave; al final, el del lago (cerca del suelo el de la
            // posición se volvía inestable y la cámara quedaba mirando al cielo).
            double kd = (_beat == Beat.Land) ? 1.0 : D.Clamp((double)(_t / TrailerPlan.DescendSec), 0.0, 1.0);
            Vector3 want2 = (_descHeading.Length2 > 0.5) ? _descHeading : _flat;
            double end = TrailerPlan.Smooth((kd - 0.75) / 0.2);
            var target = _flatTo(up, (want2 * (1L - end)) + (_flat * end));
            var h = (_camHeading ??= target.Clone());
            h.Add(D.Also((target - h), o40_ => { o40_.Scale(1L - System.Math.Exp((-3L) * dt)); }));
            h.SetFrom(_flatTo(up, h));
            var heading = h;
            off = (heading * (-10.0)) + (up * 3.2);
            var eye = r + off;
            var toBird = (r + (up * 0.8) - eye);
            toBird.Normalize();
            var peak = _peak;
            var o41_ = (peak is null) ? toBird : (((peak - eye).Normalized() * 0.45) + (toBird * 0.55));
            o41_.Normalize();
            view = o41_;
            // El final: la cámara baja a la orilla, a la altura de la cabeza,
            // mirando el lago y la montaña, y ahí espera al viajero (detrás del
            // ave, entre los árboles de la orilla, solo se veían hojas).
            (Vector3 Lake, double LakeShare, double Score, double Slope, Vector3 Stand)? spot = _spot;
            double fix = TrailerPlan.Smooth((kd - 0.68) / 0.22);
            if ((spot is not null) && fix > 0L)
            {
                var sup = spot.Value.Stand.Normalized();
                var look = (_view is { } t42_ ? t42_.Look : default(Vector3)) ?? _flatTo(sup, spot.Value.Lake - spot.Value.Stand);
                var eyeAt = (sup * (_game.FlightWorld.SurfaceRadius(sup) + TrailerPlan.ShoreEye)) - (look * 1.2);
                // En arco por encima de las copas (en línea recta cruzaba un
                // árbol: un cuadro entero verde).
                off = (off * (1L - fix)) + ((eyeAt - r) * fix) + (up * (14L * System.Math.Sin(System.Math.PI * fix)));
                var toIt = (r + (up * 0.6) - eyeAt);
                toIt.Normalize();
                var calm = (look + (sup * 0.05));
                calm.Normalize();
                var see = ((toIt * 0.4) + (calm * 0.6));
                see.Normalize();
                var o43_ = ((view * (1L - fix)) + (see * fix));
                o43_.Normalize();
                view = o43_;
            }
            // Nunca más de ~8° hacia arriba: la montaña y el lago en cuadro.
            double rise = view.Dot(up);
            if (rise > 0.14)
            {
                var o44_ = (view - (up * (rise - 0.14)));
                o44_.Normalize();
                view = o44_;
            }
            rate = 2.5;
        }
        double k = 1L - System.Math.Exp((-rate) * dt);
        var o = (_camOff ??= off.Clone());
        var v = (_camView ??= view.Clone());
        o.Add(D.Also((off - o), o45_ => { o45_.Scale(k); }));
        v.Add(D.Also((view - v), o46_ => { o46_.Scale(k); }));
        v.Normalize();
        _game.FollowOverride(r + o, v.Clone(), TrailerPlan.Smooth(_override));
    }

    /// <summary>
    /// Gira la vista (1.ª persona) [yaw] rad a la derecha y [pitch] rad
    /// abajo, como el ratón.
    /// </summary>
    public void _look(double yaw, double pitch)
    {
        double s = FollowCamera.Sensitivity;
        _game.Look(yaw / s, (FollowCamera.InvertY ? -pitch : pitch) / s);
    }

    /// <summary>
    /// Lleva la vista hacia [target] con un resorte ([rate] 1/s); con
    /// [pitch], también la inclinación (rad, + abajo).
    /// </summary>
    public void _aimAt(Vector3 target, double rate, double? pitch = default)
    {
        var eye = _game.CameraPosition;
        var up = eye.Normalized();
        var h = _game.CameraHeading;
        if (h.Length2 < 0.5)
        {
            return;
        }
        var to = _flatTo(up, target - eye);
        double angle = System.Math.Atan2(h.Cross(to).Dot(up), h.Dot(to));
        double k = 1L - System.Math.Exp((-rate) / 60L);
        double dp = 0.0;
        if (pitch is not null)
        {
            dp = (pitch.Value - _game.LookPitch) * k;
        }
        _look(angle * k, dp);
    }

    // ── Ayudas ─────────────────────────────────────────────────────────
    public static Vector3 _flatTo(Vector3 up, Vector3 v)
    {
        var f = v - (up * v.Dot(up));
        if (f.Length2 < 1e-10)
        {
            Vector3 a = (System.Math.Abs(up.X) < 0.9) ? Vector3.Create(1.0, 0.0, 0.0) : Vector3.Create(0.0, 1.0, 0.0);
            var o47_ = (a - (up * a.Dot(up)));
            o47_.Normalize();
            return o47_;
        }
        f.Normalize();
        return f;
    }

    public void _shot(string name)
    {
        if ((!Shots) || (!_shotsDone.Add(name)))
        {
            return;
        }
        _state(name);
    }

    public void _state(string s)
    {
        try
        {
            new DartFile($"{D.S(Dir)}{DartPlatform.PathSeparator}estado.txt").WriteAsStringSync(s);
        }
        catch (DartFileSystemException)
        {
        }
    }

    public void _note(string s)
    {
        _notes.Add(s);
    }

    /// <summary>Además queda en `notas.txt` en el momento (si se cierra a medias).</summary>
    public void _noteNow(string s)
    {
        _note(s);
        try
        {
            new DartFile($"{D.S(Dir)}{DartPlatform.PathSeparator}notas.txt").WriteAsStringSync($"{s}\n", mode: DartFileMode.Append);
        }
        catch (DartFileSystemException)
        {
        }
    }

    public void _finish()
    {
        _beatTimes[_beat.EnumName] = _t;
        double fps = (_recTime > 0L) ? (double)(_frames / _recTime) : (double)(0L);
        var o48_ = _notes;
        o48_.Add(($"Toma: {D.ToStringAsFixed(_rec, 1L)} s, {D.ToStringAsFixed(fps, 1L)} " + $"FPS de media, peor cuadro {D.ToStringAsFixed((_worst * 1000L), 1L)} " + $"ms (en {_worstAt}), {_slow} cuadros de más de 20 ms."));
        o48_.Add($"Partes (s): {D.Build(new DartList<string>(), l49_ =>
        {
            foreach (var e in _beatTimes.Entries)
            {
                l49_.Add($"{((string)(object)e.Key)} {D.ToStringAsFixed(D.R(e.Value), 1L)}");
            }
        }).Join(", ")}.");
        _game.ScriptInput = null;
        _game.FollowOverride(null, null, 0.0);
        // El audio termina con el último cuadro guardado (si no, seguía
        // grabando mientras se escribían los PNG: 0,7 s de más).
        if (TrailerCapture.On)
        {
            MusicController.StopRecording();
        }
        D.Unawaited(_close());
    }

    /// <summary>
    /// Por cuadros, espera a que se guarden los últimos y el audio; luego
    /// las medidas, «fin» y se cierra 1 s después.
    /// </summary>
    public async Task _close()
    {
        var frames = TrailerCapture.Dir;
        if (frames is not null)
        {
            var wait = new DartStopwatch();
            wait.Start();
            while ((!TrailerCapture.Idle) && wait.Elapsed.InSeconds < 60)
            {
                await DartFuture.Delayed(new DartDuration(milliseconds: 50L));
            }
            bool ok = MusicController.Ready && (await MusicController.SaveRecording($"{frames}{DartPlatform.PathSeparator}audio.wav"));
            var o50_ = _notes;
            o50_.Add(($"Cuadros: {TrailerCapture.Written} PNG de " + $"{TrailerCapture.Width}×{TrailerCapture.Height} a 60 por " + $"segundo ({D.ToStringAsFixed(((double)TrailerCapture.Written / 60), 1L)} s) " + $"en {_wall.Elapsed.InSeconds} s reales."));
            o50_.Add(ok ? "Audio: audio.wav, 48 kHz estéreo." : ("Audio: no se pudo " + "guardar audio.wav."));
            var err = TrailerCapture.Error;
            if (err is not null)
            {
                _notes.Add($"Error al guardar: {err}");
            }
        }
        try
        {
            new DartFile($"{D.S(Dir)}{DartPlatform.PathSeparator}medidas.txt").WriteAsStringSync($"{_notes.Join("\n")}\n");
        }
        catch (DartFileSystemException)
        {
        }
        _state("fin");
        new DartTimer(new DartDuration(seconds: 1L), () => { D.Exit(0L); });
    }
}
