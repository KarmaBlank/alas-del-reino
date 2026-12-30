// Traducido de features/digging/presentation/cavern_photo_run.dart.
#nullable disable
namespace Worldloom.Features.Digging.Presentation;


/// <summary>
/// `--foto-cueva &lt;carpeta&gt;` (`picar.md` §15.3): con `--prueba`, saca la
/// superficie de día y de noche (`superficie_dia_antes`,
/// `superficie_noche_antes`), busca la caverna con poza más cercana (si no
/// hay, viaja de a 150 u) y la mira desde el túnel, a ~7,5 u de la
/// cascada, con la cascada en un tercio y la poza en el cuadro
/// (`caverna`); vuelve arriba y repite las de la superficie (`_despues`,
/// comparando la luz); después cava
/// un pozo de 2 u de ancho hasta dar con una mena y lo mira desde arriba
/// (`picar_abajo`). Como las otras pruebas: escribe cada nombre en
/// `estado.txt` para que un script de afuera saque la foto, «fin» al
/// final, y lo medido en `foto_cueva.txt`.
/// </summary>
public partial class CavernPhotoRun
{
    public const double ShotHold = 1.2;
    /// <summary>
    /// El recorrido: [walkTime] s a [walkSpeed] u/s (corriendo rápido o
    /// planeando bajo), cada cuadro anotado.
    /// </summary>
    public const double WalkTime = 40.0;
    /// <summary>
    /// El recorrido: [walkTime] s a [walkSpeed] u/s (corriendo rápido o
    /// planeando bajo), cada cuadro anotado.
    /// </summary>
    public const double WalkSpeed = 12.0;
    /// <summary>
    /// La cámara sobre el piso (u), la más alta que quepa: atrás, en el
    /// túnel, para ver la sala (a 0,3 u, la de los ojos, el borde de la
    /// poza tapaba el pie de la cascada; a 1,3 u la poza llenaba la mitad
    /// de abajo y no se veía el techo).
    /// </summary>
    public static readonly DartList<double> _eyeHeights = DartList<double>.Unmodifiable(new double[] { 2.0, 1.6, 1.2, 0.9, 0.6 });
    public const double _clearance = 0.9;
    /// <summary>La distancia buscada de la cámara a la cascada (u).</summary>
    public const double _photoReach = 7.5;
    /// <summary>
    /// El campo de visión horizontal de la cámara (50° de alto, 16:9 menos
    /// la barra: ~81°).
    /// </summary>
    public const double _hFov = 1.413716694115407;
    public readonly DigController C;
    public double _clock = 0.0;
    public double _at = 0.0;
    public long _phase = 0;
    public long _trips = 0;
    public bool _hooked = false;
    public Vector3 _eye;
    public Vector3 _look;
    public Vector3 _home;
    public bool _plantsFramed = false;
    public bool _plantsShot = false;
    public CavernDecor _decor;
    public readonly DartList<string> _lines = new DartList<string>();
    /// <summary>
    /// Los cuadros al entrar a la caverna (mientras se mallan sus trozos),
    /// quieto en la superficie y al cavar el pozo (`picar.md` §5).
    /// </summary>
    public readonly Frames _entering = new Frames("al entrar a la caverna (12 s)");
    /// <summary>
    /// Los cuadros al entrar a la caverna (mientras se mallan sus trozos),
    /// quieto en la superficie y al cavar el pozo (`picar.md` §5).
    /// </summary>
    public readonly Frames _still = new Frames("quieto en la superficie (3 s)");
    /// <summary>
    /// Los cuadros al entrar a la caverna (mientras se mallan sus trozos),
    /// quieto en la superficie y al cavar el pozo (`picar.md` §5).
    /// </summary>
    public readonly Frames _digging = new Frames("al cavar el pozo (3 golpes por cuadro)");
    public IEnumerator<long> _steps;
    public long _hits = 0;
    public (Vector3 At, double Depth, DigMaterial Ore, double Ring)? _site;
    /// <summary>
    /// Hora pendiente (`picar.md` §15.3): la captura de afuera llega
    /// ~0,2 s después de pedirla. Si la hora cambiaba en el mismo cuadro,
    /// la foto de día salía con el cielo de noche (el cielo cambia de golpe;
    /// la luz del suelo, suavizada, todavía de día).
    /// </summary>
    public (double At, double Value)? _hour;
    /// <summary>
    /// Los tiempos de Flutter de cada cuadro (build en el hilo de UI y
    /// raster en el de la GPU) del tramo en curso.
    /// </summary>
    public readonly DartList<FrameTiming> _timings = new DartList<FrameTiming>();
    public readonly Frames _walking = new Frames("al recorrer 480 u a 12 u/s (40 s)");
    public Vector3 _walkFrom;
    public Vector3 _walkDir;
    public long _walkSets = 0;
    public long _walkGlows = 0;
    public long _seenSets = 0;
    public long _seenGlows = 0;
    public long _worstSet = 0;
    public long _worstGlow = 0;
    public readonly DartList<string> _walkLines = new DartList<string>();
    public long _seenShows = 0;
    public long _seenShowUs = 0;
    public readonly DartList<string> _enterLines = new DartList<string>();
    public readonly DartList<string> _stillLines = new DartList<string>();
    /// <summary>La luz de la superficie en cada foto (exposición y cielo).</summary>
    public readonly DartMap<string, (double, double)> _surfaceLight = new DartMap<string, (double, double)>();
    /// <summary>Los cuadros lentos al cavar, con en qué se fue el tiempo.</summary>
    public readonly DartList<string> _slow = new DartList<string>();
    public long _hitUs = 0;

    public CavernPhotoRun(DigController c)
    {
        this.C = c;
    }

    public void _hourLater(double value)
    {
        _hour = (At: _clock + ShotHold, Value: value);
    }

    public string _dir
    {
        get => DigController.CavePhotoDir ?? DartDirectory.Current.Path;
    }

    /// <summary>El peor build y raster del tramo y cuántos pasan 33 ms; lo vacía.</summary>
    public string _threads()
    {
        if (_timings.IsEmpty)
        {
            return "";
        }
        double ms(DartDuration d)
        {
            return (double)d.InMicroseconds / 1000;
        }
        double build = _timings.Map((FrameTiming t) => ms(t.BuildDuration)).Reduce(System.Math.Max);
        double raster = _timings.Map((FrameTiming t) => ms(t.RasterDuration)).Reduce(System.Math.Max);
        double total = _timings.Map((FrameTiming t) => ms(t.TotalSpan)).Reduce(System.Math.Max);
        long slowB = _timings.Where((FrameTiming t) => ms(t.BuildDuration) > 33L).Length;
        long slowR = _timings.Where((FrameTiming t) => ms(t.RasterDuration) > 33L).Length;
        long n = _timings.Length;
        _timings.Clear();
        var cc = CreatureController.Live;
        double spawn = (cc is null) ? 0.0 : (double)cc.WorstSpawnUs / 1000;
        double popMs = (cc is null) ? 0.0 : (double)cc.WorstPopulationUs / 1000;
        if (cc is { } t1_) t1_.WorstSpawnUs = 0L;
        if (cc is { } t2_) t2_.WorstPopulationUs = 0L;
        var fight = CombatController.Live;
        double fightMs = (fight is null) ? 0.0 : (double)fight.WorstFrameUs / 1000;
        if (fight is { } t3_) t3_.WorstFrameUs = 0L;
        return ($"       Hilos ({n} cuadros): peor build " + $"{D.ToStringAsFixed(build, 1L)} ms ({slowB} sobre 33), peor raster " + $"{D.ToStringAsFixed(raster, 1L)} ms ({slowR} sobre 33), peor total " + $"{D.ToStringAsFixed(total, 1L)} ms; la criatura más cara de armar, " + $"{D.ToStringAsFixed(spawn, 1L)} ms; el repoblado más caro, " + $"{D.ToStringAsFixed(popMs, 1L)} ms; el cuadro de combate más caro, " + $"{D.ToStringAsFixed(fightMs, 1L)} ms");
    }

    public void Tick(double dt)
    {
        _clock += dt;
        if (!_hooked)
        {
            _hooked = true;
            SchedulerBinding.Instance.AddTimingsCallback(((a0) => _timings.AddAll(a0)));
            if (DartPlatform.Environment["ALAS_ALCANCE_VIEJO"] == "1")
            {
                DigOps.LegacyReach = true;
                _lines.Add("ojo    Alcance viejo (ALAS_ALCANCE_VIEJO=1): para comparar");
            }
            System.Action<double> previous = C.Game.OnBuildFrame;
            C.Game.OnBuildFrame = (double dt2) =>
            {
                if (previous is { } t4_) t4_(dt2);
                var eye = _eye;
                var look = _look;
                if ((eye is null) || (look is null))
                {
                    return;
                }
                if (C.Game.FirstPersonAmount > 0.5)
                {
                    C.Game.Zoom(1.0);
                }
                C.Game.FollowOverride(eye, D.Also((look - eye), o5_ => { o5_.Normalize(); }), 1.0);
            };
        }
        (double At, double Value)? hour = _hour;
        if ((hour is not null) && _clock >= hour.Value.At)
        {
            _hour = null;
            C.Game.SetHour(hour.Value.Value);
        }
        double t = _clock - _at;
        switch (_phase)
        {
            case 0:
                if (_clock < 20L || C.Game.LocalState.Mounted || (C.Game.LocalState.Rider.Mode != MotionMode.Grounded))
                {
                    return;
                }
                _home ??= C._me.Clone();
                _surfaceView();
                _next();
                break;
            case 1:
                if (t > 8L)
                {
                    _shot("dia_antes");
                    _hourLater(23.0);
                    _next();
                }
                break;
            case 2:
                if (t > 8L)
                {
                    _shot("noche_antes");
                    _next();
                }
                break;
            case 3:
                if (t > 1.5)
                {
                    C.Game.SetHour(11.0);
                    _eye = _look = null;
                    C.Game.FollowOverride(null, null, 0.0);
                    _next();
                }
                break;
            case 4:
                // Que las cuevas cercanas se armen (tardan ~1 s en otro hilo).
                if (t < 4L)
                {
                    return;
                }
                var d = _nearestPool();
                if (d is null)
                {
                    if ((++_trips) > 24)
                    {
                        _lines.Add($"falla  Ninguna caverna con poza en {_trips} viajes");
                        _end();
                        return;
                    }
                    _travel();
                    _at = _clock;
                    return;
                }
                _decor = d;
                _enter(d);
                _timings.Clear();
                _next();
                break;
            case 5:
                // Que se mallen los trozos de la cueva (~70 alrededor de la sala)
                // y salgan las flores.
                _entering.Add(dt);
                _slowIn(_entering, "al entrar a la caverna", _enterLines);
                if (t > 12L)
                {
                    _lines.Add(_entering.Report());
                    _lines.AddAll(_enterLines);
                    _lines.Add(_threads());
                    _lines.Add(_meshed(_decor.Hall));
                    _lines.Add($"       Luces locales: {D.S((CampController.Live is { } t6_ ? t6_.LocalLightsLine : default(string)))}");
                    _write("estado.txt", "caverna");
                    _next();
                }
                break;
            case 6:
                // Las plantas de cueva y lo que alumbran (`lighting.md`, «Luz de
                // verdad»): de cerca, desde el lado de la cámara.
                if (t < 2L)
                {
                    return;
                }
                var glow = (CampController.Live is { } t7_ ? t7_.NearestGlowLight : default(Vector3));
                if ((glow is not null) && (!_plantsFramed))
                {
                    _plantsFramed = true;
                    var cam = C.Game.CameraPosition;
                    var up2 = glow.Normalized();
                    var away = cam - glow;
                    away.Sub(up2 * away.Dot(up2));
                    double far = away.Length;
                    if (far > 1e-3)
                    {
                        away.Scale(System.Math.Min(2.6, far * 0.8) / far);
                    }
                    _eye = glow + away + (up2 * 0.8);
                    _look = glow - (up2 * 0.35);
                }
                if (_plantsFramed && (!_plantsShot) && t > 5L)
                {
                    _plantsShot = true;
                    _write("estado.txt", "caverna_plantas");
                }
                if (t > 6.5)
                {
                    _put(_home.Normalized());
                    _surfaceView();
                    _next();
                }
                break;
            case 7:
                if (t > 8L)
                {
                    _shot("dia_despues");
                    _hourLater(23.0);
                    _next();
                }
                break;
            case 8:
                if (t > 8L)
                {
                    _shot("noche_despues");
                    _next();
                }
                break;
            case 9:
                if (t > 1.5)
                {
                    C.Game.SetHour(11.0);
                    _eye = _look = null;
                    C.Game.FollowOverride(null, null, 0.0);
                    _lines.Add(_sameSurface());
                    _timings.Clear();
                    _next();
                }
                break;
            case 10:
                if (t < 3L)
                {
                    if (t > 0.5)
                    {
                        _still.Add(dt);
                        _slowIn(_still, "quieto en la superficie", _stillLines);
                    }
                    return;
                }
                _lines.Add(_still.Report());
                _lines.AddAll(_stillLines);
                _lines.Add(_threads());
                if (!_shaft())
                {
                    _lines.Add("falla  Ningún pozo de 4 u cerca dio con mena");
                    _end();
                    return;
                }
                _next();
                break;
            case 11:
                // De a 3 golpes por cuadro (un jugador da ~3 por segundo: esto es
                // 60 veces más), midiendo cada cuadro.
                _digging.Add(dt);
                _slowFrame();
                var hitClock = new DartStopwatch();
                hitClock.Start();
                for (long k = 0; k < 3; k++)
                {
                    if (_steps.MoveNext())
                    {
                        _hits = D.L(_steps.Current);
                        continue;
                    }
                    _lines.Add(_digging.Report());
                    _lines.AddAll(_slow);
                    _shaftDone();
                    _next();
                    break;
                }
                _hitUs = hitClock.ElapsedMicroseconds;
                break;
            case 12:
                if (t > 6L)
                {
                    _write("estado.txt", "picar_abajo");
                    _next();
                }
                break;
            case 13:
                if (t > 2L)
                {
                    // El recorrido (`picar.md` §5): de la superficie, parejo, a
                    // través de regiones nuevas con cuevas.
                    var up2 = C._me.Normalized();
                    var (_, e2) = CavernDecor.Axes(up2);
                    _walkFrom = C._me.Clone();
                    _walkDir = e2;
                    _walkSets = C.SetCavesCount;
                    _walkGlows = C.Camp.CaveGlowCount;
                    _timings.Clear();
                    _next();
                }
                break;
            case 14:
                _walking.Add(dt);
                _walkSlow();
                if (t >= WalkTime)
                {
                    _lines.Add(_walking.Report());
                    _lines.Add(_threads());
                    _lines.Add(("       Recorrido: cuevas puestas " + $"{C.SetCavesCount - _walkSets} veces (peor " + $"{D.ToStringAsFixed(((double)_worstSet / 1000), 1L)} ms), plantas de cueva " + $"{C.Camp.CaveGlowCount - _walkGlows} veces (peor " + $"{D.ToStringAsFixed(((double)_worstGlow / 1000), 1L)} ms)"));
                    _lines.AddAll(_walkLines);
                    _end();
                    return;
                }
                var up = _walkFrom.Normalized();
                var to = (up * C._radius) + (_walkDir * (WalkSpeed * t));
                _put(to);
                break;
        }
    }

    /// <summary>
    /// Si el cuadro que acaba de terminar en [f] pasó 33 ms, anota cuánto
    /// fue de cada parte (hasta 12 por tramo): las de picar, las cuevas
    /// puestas, las plantas de cueva y los trozos mostrados en ese cuadro.
    /// </summary>
    public void _slowIn(Frames f, string what, DartList<string> @out)
    {
        long sets = C.SetCavesCount;
        long glows = C.Camp.CaveGlowCount;
        bool setNow = sets != _seenSets;
        bool glowNow = glows != _seenGlows;
        long shows = C.ShowCount - _seenShows;
        double showMs = (double)(C.ShowUs - _seenShowUs) / 1000;
        _seenSets = sets;
        _seenGlows = glows;
        _seenShows = C.ShowCount;
        _seenShowUs = C.ShowUs;
        if (setNow)
        {
            _worstSet = System.Math.Max(_worstSet, C.LastSetCavesUs);
        }
        if (glowNow)
        {
            _worstGlow = System.Math.Max(_worstGlow, C.Camp.LastCaveGlowUs);
        }
        double ms = f.LastMs;
        if (ms < 33L || @out.Length >= 12)
        {
            return;
        }
        var laps = C.LastLaps.Entries.Where((DartMapEntry<string, long> e) => D.L(e.Value) > 1000).Map((System.Func<DartMapEntry<string, long>, string>)((DartMapEntry<string, long> e) => $"{((string)(object)e.Key)} {D.ToStringAsFixed(((double)D.L(e.Value) / 1000), 0L)}")).Join(", ");
        double dig = (double)C.LastLaps.Values.Fold(0L, (long a, long b) => a + b) / 1000;
        double extra = (setNow ? (double)((double)C.LastSetCavesUs / 1000) : (double)(0L)) + (glowNow ? (double)((double)C.Camp.LastCaveGlowUs / 1000) : (double)(0L)) + showMs;
        @out.Add(($"ojo    Cuadro de {D.ToStringAsFixed(ms, 0L)} ms {what} " + $"({D.ToStringAsFixed(_clock, 1L)} s)" + $"{(DartString.IsEmpty(laps) ? "" : $": {laps} ms")}" + $"{(setNow ? $"; cuevas puestas {D.ToStringAsFixed(((double)C.LastSetCavesUs / 1000), 0L)} ms" : "")}" + $"{(glowNow ? $"; plantas de cueva {D.ToStringAsFixed(((double)C.Camp.LastCaveGlowUs / 1000), 0L)} ms" : "")}" + $"{((shows > 0) ? $"; {shows} trozos mostrados {D.ToStringAsFixed(showMs, 0L)} ms" : "")}" + $"; fuera de picar {D.ToStringAsFixed((ms - dig - extra), 0L)} ms" + $" [juego: {_gameLaps()}]"));
    }

    /// <summary>
    /// Las partes del cuadro del juego de más de 2 ms, el tick, el render y
    /// las compilaciones de pipeline.
    /// </summary>
    public string _gameLaps()
    {
        var l = C.Game.LastLaps;
        var parts = D.Build(new DartList<string>(), l8_ =>
        {
            foreach (var e in l.Entries)
            {
                if ((((string)(object)e.Key) == "#builds") ? D.R(e.Value) > 0L : ((!DartString.StartsWith(((string)(object)e.Key), "#")) && (D.R(e.Value) > 2L || (((string)(object)e.Key) == "tick"))))
                {
                    l8_.Add($"{((string)(object)e.Key)} {(D.ToStringAsFixed(D.R(e.Value), DartString.StartsWith(((string)(object)e.Key), "#") ? 0L : 1L))}");
                }
            }
        });
        return parts.Join(", ");
    }

    public void _walkSlow()
    {
        _slowIn(_walking, "al recorrer", _walkLines);
    }

    /// <summary>
    /// La cámara en la superficie, de costado sobre el lugar de partida,
    /// mirando el prado (a las 11; las de noche, a las 23).
    /// </summary>
    public void _surfaceView()
    {
        var home = _home.Normalized();
        var (e1, e2) = CavernDecor.Axes(home);
        var eye = ((home * C._radius) + (e1 * 2.5) + (e2 * 0.5)).Normalized();
        _eye = eye * (C.SurfaceAt(eye) + 1.2);
        _look = (home * (C.SurfaceAt(home) + 0.6)) - (e1 * 3.0);
        C.Game.SetHour(11.0);
    }

    public void _shot(string when)
    {
        var sc = C.Game.Scene;
        _surfaceLight[when] = (sc.Exposure, sc.EnvironmentIntensity);
        _lines.Add(($"       Superficie {when}: hora " + $"{D.ToStringAsFixed(D.R(C.Game.Hour.Value), 1L)}"));
        _write("estado.txt", $"superficie_{when}");
    }

    /// <summary>Si la superficie quedó igual antes y después de la cueva.</summary>
    public string _sameSurface()
    {
        DartList<string> @out = new DartList<string>();
        bool same = true;
        foreach (var when in DartList<string>.Of(new string[] { "dia", "noche" }))
        {
            (double, double)? a = _surfaceLight.Get($"{when}_antes");
            (double, double)? b = _surfaceLight.Get($"{when}_despues");
            if ((a is null) || (b is null))
            {
                return "falla  Faltan fotos de la superficie";
            }
            same &= System.Math.Abs((a.Value.Item1 - b.Value.Item1)) < 0.005 && System.Math.Abs((a.Value.Item2 - b.Value.Item2)) < 0.005;
            @out.Add(($"{when}: exposición {D.ToStringAsFixed(a.Value.Item1, 3L)} → " + $"{D.ToStringAsFixed(b.Value.Item1, 3L)}, cielo {D.ToStringAsFixed(a.Value.Item2, 3L)} → " + $"{D.ToStringAsFixed(b.Value.Item2, 3L)}"));
        }
        return ($"{(same ? "bien " : "falla")}  Superficie antes y después de la " + $"cueva: {@out.Join("; ")}");
    }

    /// <summary>
    /// Si el cuadro que acaba de terminar pasó 50 ms, anota cuánto fue de
    /// los golpes y de cada parte de picar; lo que falta es del resto del
    /// juego (dibujo, otras partes).
    /// </summary>
    public void _slowFrame()
    {
        double ms = _digging.LastMs;
        if (ms < 50L || _slow.Length >= 8)
        {
            return;
        }
        var laps = C.LastLaps.Entries.Where((DartMapEntry<string, long> e) => D.L(e.Value) > 1000).Map((System.Func<DartMapEntry<string, long>, string>)((DartMapEntry<string, long> e) => $"{((string)(object)e.Key)} {D.ToStringAsFixed(((double)D.L(e.Value) / 1000), 0L)}")).Join(", ");
        double dig = (_hitUs + C.LastLaps.Values.Fold(0L, (double a, long b) => a + b)) / 1000L;
        _slow.Add(($"ojo    Cuadro de {D.ToStringAsFixed(ms, 0L)} ms al cavar (golpe " + $"{_hits}): golpes {D.ToStringAsFixed(((double)_hitUs / 1000), 0L)} ms" + $"{(DartString.IsEmpty(laps) ? "" : $", {laps} ms")}; fuera de picar " + $"{D.ToStringAsFixed((ms - dig), 0L)} ms"));
    }

    public void _next()
    {
        _phase++;
        _at = _clock;
    }

    /// <summary>
    /// La sala con poza más cercana entre las cuevas cargadas; en los
    /// primeros 18 viajes, solo las de radio ≥ 5 u (las grandes, `picar.md`
    /// §15.3), para que la foto muestre una de esas si las hay.
    /// </summary>
    public CavernDecor _nearestPool()
    {
        double minR = (_trips < 18) ? 5.0 : 0.0;
        var me = C._me;
        CavernDecor best = default;
        double bestD = DartDouble.Infinity;
        foreach (var op in (C._ops is { } t9_ ? t9_.Natural : default(DartList<DigOp>)) ?? new DartList<DigOp>())
        {
            if ((!CavernDecor.IsHall(op)) || op.Radius < minR)
            {
                continue;
            }
            double d = op.Center.DistanceTo(me);
            if (d >= bestD)
            {
                continue;
            }
            var decor = CavernDecor.Of(op, entrance: CavernDecor.EntranceOf(C._ops.Natural, op), shape: CavernDecor.ShapeOf(C._ops.Natural, op));
            if (decor.Pool is null)
            {
                continue;
            }
            best = decor;
            bestD = d;
        }
        if (best is not null)
        {
            _lines.Add(($"bien   Caverna con poza a {D.ToStringAsFixed(bestD, 0L)} u " + $"(sala de {D.ToStringAsFixed(best.Hall.Radius, 2L)} u de ancho y " + $"{D.ToStringAsFixed(best.Hall.Rise, 2L)} de alto, " + $"{best.Flowers.Length} flores, cascada de " + $"{D.ToStringAsFixed(best.FallWidth, 2L)} u) tras {_trips} viajes"));
        }
        return best;
    }

    public void _travel()
    {
        var up = C._me.Normalized();
        var (e1, _) = CavernDecor.Axes(up);
        var to = ((up * C._radius) + (e1 * 150.0)).Normalized();
        _put(to);
    }

    /// <summary>
    /// La cámara en el borde de la sala, por donde entra el túnel, a la
    /// altura de los ojos del viajero, mirando la cascada con la poza en
    /// el cuadro; el viajero al lado (da la escala). Si no se halla la
    /// entrada, del otro lado de la cascada, lo más atrás que deje la
    /// piedra. Anota qué hay en el primer metro delante de la cámara.
    /// </summary>
    public void _enter(CavernDecor d)
    {
        var hall = d.Hall;
        double big = hall.Radius;
        var up = hall.Center.Normalized();
        var top = ((Vector3)(object)d.Fall.First);
        var foot = ((Vector3)(object)d.Fall.Last);
        var toFall = (foot - hall.Center);
        toFall.Sub(up * (foot - hall.Center).Dot(up));
        toFall.Normalize();
        var look = foot + ((top - foot) * 0.45);
        Vector3 eye = default;
        var how = "";
        // Primero desde un borde de la sala, alto, mirando en diagonal hacia
        // abajo a la poza: entera abajo, la cascada a un costado y el techo
        // o un lóbulo arriba (pedido del orquestador tras cueva_v21).
        (Vector3, Vector3, string)? edge = _edgeEye(d, toFall);
        if (edge is not null)
        {
            eye = edge.Value.Item1;
            look = edge.Value.Item2;
            how = edge.Value.Item3;
        }
        var tunnel = CavernDecor.EntranceOf((C._ops is { } t10_ ? t10_.Natural : default(DartList<DigOp>)) ?? new DartList<DigOp>(), d.Hall);
        // Primero, la esfera del túnel desde la que se ve la cascada sin
        // piedra por medio más cerca de [_photoReach] u (con 50° de alto y la
        // sala de ~8 u, de más cerca la cascada llena el cuadro; de más lejos
        // el túnel la enmarca chiquita).
        var natural = (C._ops is { } t11_ ? t11_.Natural : default(DartList<DigOp>)) ?? new DartList<DigOp>();
        long at = natural.IndexOf(hall);
        double miss = DartDouble.Infinity;
        for (long k = at - 1; (eye is null) && k >= 0 && k >= at - 40; k--)
        {
            var o = natural[k];
            if (CavernDecor.IsHall(o))
            {
                break;
            }
            var ou = o.Center.Normalized();
            foreach (double f in DartList<double>.Unmodifiable(new double[] { 0.45, 0.25, 0.05 }))
            {
                var e = o.Center + (ou * (o.Radius * f));
                double off = System.Math.Abs((e.DistanceTo(look) - _photoReach));
                if (off >= miss || (!_clear(e, 0.25)) || (!_seen(e, look)))
                {
                    continue;
                }
                miss = off;
                eye = e;
                how = ($"entrada del túnel, a {D.ToStringAsFixed(e.DistanceTo(hall.Center), 1L)} " + $"u del centro de la sala, {(at - k)} esferas atrás");
                break;
            }
        }
        if ((tunnel is not null) && (eye is null))
        {
            // Lo más atrás que se pueda, ya adentro del túnel (con 50° de alto
            // y la sala de ~8 u, de más cerca la cascada llena el cuadro), y lo
            // más alto que deje su techo.
            for (double s = 2.4; s >= 0.35 && (eye is null); s -= 0.05)
            {
                var q = hall.Center + (tunnel * (big * s));
                if (!_air(q))
                {
                    continue;
                }
                var dir = q.Normalized();
                double floor2 = _floorBelow(dir, q.Length);
                foreach (double lift in _eyeHeights)
                {
                    var e = dir * (floor2 + lift);
                    if (!_clear(e, 0.25))
                    {
                        continue;
                    }
                    eye = e;
                    how = ($"entrada del túnel, a {D.ToStringAsFixed((s * big), 1L)} u del " + $"eje y {D.ToStringAsFixed(lift, 2L)} u sobre el piso");
                    break;
                }
            }
        }
        if (eye is null)
        {
            for (double s = 0.85; s >= 0.2 && (eye is null); s -= 0.05)
            {
                var e = hall.Center - (toFall * (big * s)) - (up * (big * 0.05));
                if (_clear(e, _clearance))
                {
                    eye = e;
                    how = ($"sin entrada: del otro lado, a {D.ToStringAsFixed((s * big), 1L)} " + "u del eje");
                }
            }
        }
        eye ??= hall.Center - (toFall * (big * 0.3));
        if (DartString.IsEmpty(how))
        {
            how = "de respaldo, sin aire libre alrededor";
        }
        _eye = eye;
        // La cascada en un tercio del cuadro (16° al costado), mirando a la
        // mitad de su caída: la poza abajo y el techo arriba. Desde el borde
        // ya mira a la poza, con la cascada a un costado: sin giro.
        var eyeUp = eye.Normalized();
        var toLook = look - eye;
        double rise = toLook.Dot(eyeUp);
        var h = toLook - (eyeUp * rise);
        double reach = h.Length;
        h.Normalize();
        var across = eyeUp.Cross(h);
        across.Normalize();
        double yaw = (edge is not null) ? 0.0 : (16L * System.Math.PI) / 180L;
        _look = eye + (((h * System.Math.Cos(yaw)) + (across * System.Math.Sin(yaw))) * reach) + (eyeUp * rise);
        if (edge is not null)
        {
            // Dónde cae la cascada en el cuadro (grados al costado del centro;
            // el borde está a ±40°) y cuánto baja la mirada.
            var f = (foot - eye);
            f.Sub(eyeUp * (foot - eye).Dot(eyeUp));
            double side2 = (System.Math.Atan2(f.Dot(across), f.Dot(h)) * 180L) / System.Math.PI;
            double down = (System.Math.Atan2(-rise, reach) * 180L) / System.Math.PI;
            _lines.Add(($"{((System.Math.Abs(side2) > 8L && System.Math.Abs(side2) < 36L) ? "bien " : "ojo  ")}  " + $"Desde el borde: la cascada a {D.ToStringAsFixed(side2, 0L)}° del " + $"centro, mirando {D.ToStringAsFixed(down, 0L)}° hacia abajo"));
        }
        double wide = d.FallWidth * CavernMeshes.FallFootWidth;
        double share = wide / (2L * reach * System.Math.Tan(_hFov / 2L));
        _lines.Add(($"{((share <= 0.26) ? "bien " : "ojo  ")}  La cascada ocupa " + $"{D.ToStringAsFixed((share * 100L), 0L)} % del ancho del cuadro " + $"({D.ToStringAsFixed(wide, 1L)} u abajo, a {D.ToStringAsFixed(reach, 1L)} u)"));
        _lines.Add(($"{((DartString.StartsWith(how, "entrada") || DartString.StartsWith(how, "borde") || DartString.StartsWith(how, "boca")) ? "bien " : "ojo  ")}  Cámara: {how}; " + $"cascada de {D.ToStringAsFixed(top.DistanceTo(foot), 1L)} u, poza de " + $"radio {D.ToStringAsFixed(d.Pool.Value.Radius, 1L)} u"));
        _lines.Add(_ahead(eye, look));
        // El viajero adelante y apenas al costado: en el tercio de abajo del
        // cuadro, da la escala de la sala.
        var fwd = (look - eye);
        fwd.Sub(up * (look - eye).Dot(up));
        fwd.Normalize();
        var side = up.Cross(fwd);
        side.Normalize();
        var stand = (eye + (fwd * 1.8) + (side * 0.35)).Normalized();
        double floor = _floorBelow(stand, eye.Length);
        var want = stand * (floor + TravelerBody.FeetBelowCenter + 0.02);
        C.Game.Carry(want - C.Game.LocalState.Rider.Position);
    }

    /// <summary>
    /// La cámara desde un borde de la sala [d] (o la boca del túnel que
    /// entra a ella): lo más alta y lejos de la poza que deje la pared,
    /// corrida de quedar enfrente de la cascada para que caiga a un costado
    /// del cuadro. Mira hacia la poza con la inclinación justa para que su
    /// orilla cercana quede al pie del cuadro (25° de medio alto), entre 12°
    /// y 36° hacia abajo: el techo o la pared de enfrente entra arriba. Con
    /// aire alrededor y vista libre a la poza y a la cascada. Anota en
    /// [_lines] cuántos puntos probó y por qué los descartó.
    /// </summary>
    public (Vector3, Vector3, string)? _edgeEye(CavernDecor d, Vector3 toFall)
    {
        var hall = d.Hall;
        (Vector3 Center, double Radius)? pool = d.Pool;
        if (pool is null)
        {
            return null;
        }
        var hc = hall.Center;
        var up = hc.Normalized();
        double big = hall.Radius;
        double tall = hall.Rise;
        var across = up.Cross(toFall);
        across.Normalize();
        var foot = ((Vector3)(object)d.Fall.Last);
        var top = ((Vector3)(object)d.Fall.First);
        var mid = foot + ((top - foot) * 0.3);
        var aim = pool.Value.Center + ((mid - pool.Value.Center) * 0.3);
        // Los puntos: anillos de la sala (hasta dentro de los lóbulos) y las
        // esferas del túnel de la entrada.
        DartList<(Vector3, string)> spots = new DartList<(Vector3, string)>();
        for (double deg = 20.0; deg <= 160.0; deg += 15L)
        {
            foreach (double sign in DartList<double>.Unmodifiable(new double[] { 1.0, -1.0 }))
            {
                double a = System.Math.PI + ((sign * (180L - deg) * System.Math.PI) / 180L);
                var dir = (toFall * System.Math.Cos(a)) + (across * System.Math.Sin(a));
                foreach (double f in DartList<double>.Unmodifiable(new double[] { 1.2, 1.1, 1.0, 0.9, 0.8, 0.7, 0.6 }))
                {
                    foreach (double hf in DartList<double>.Unmodifiable(new double[] { 0.6, 0.45, 0.3, 0.15, 0.0, -0.15, -0.3 }))
                    {
                        spots.Add((hc + (dir * (f * big)) + (up * (hf * tall)), ($"borde de la sala, a {D.ToStringAsFixed((f * big), 1L)} u del eje " + $"y {D.ToStringAsFixed((hf * tall), 1L)} u sobre el centro, " + $"{D.ToStringAsFixed((180L - deg), 0L)}° de la cascada")));
                    }
                }
            }
        }
        var natural = (C._ops is { } t12_ ? t12_.Natural : default(DartList<DigOp>)) ?? new DartList<DigOp>();
        long at = natural.IndexOf(hall);
        for (long k = at - 1; k >= 0 && k >= at - 16; k--)
        {
            var o = natural[k];
            if (CavernDecor.IsHall(o))
            {
                break;
            }
            var ou = o.Center.Normalized();
            foreach (double f in DartList<double>.Unmodifiable(new double[] { 0.6, 0.4, 0.2, 0.0 }))
            {
                spots.Add((o.Center + (ou * (o.Radius * f)), $"boca del túnel, {at - k} esferas atrás"));
            }
        }
        (Vector3, Vector3, string)? best = default;
        double bestScore = -DartDouble.Infinity;
        long rock = 0;
        long blind = 0;
        long steep = 0;
        long side = 0;
        long edgeOn = 0;
        foreach (var it13_ in spots)
        {
            var e = it13_.Item1;
            var how = it13_.Item2;
            if (!_clear(e, 0.3))
            {
                rock++;
                continue;
            }
            if ((!_seen(e, aim)) || (!_seen(e, mid)))
            {
                blind++;
                continue;
            }
            var toAim = aim - e;
            var hz = (toAim - (up * toAim.Dot(up)));
            hz.Normalize();
            // La orilla cercana de la poza, al pie del cuadro.
            var near = pool.Value.Center - (hz * (pool.Value.Radius * 0.95));
            var dn = near - e;
            double nearDown = (System.Math.Atan2(-dn.Dot(up), (dn - (up * dn.Dot(up))).Length) * 180L) / System.Math.PI;
            double pitch = System.Math.Max(12.0, nearDown - 23L);
            if (pitch > 36L)
            {
                steep++;
                continue;
            }
            // La cascada a un costado del cuadro (no al medio ni afuera).
            var sd = up.Cross(hz);
            sd.Normalize();
            var fv = (foot - e);
            fv.Sub(up * (foot - e).Dot(up));
            double yaw = (System.Math.Abs(System.Math.Atan2(fv.Dot(sd), fv.Dot(hz))) * 180L) / System.Math.PI;
            if (yaw < 6L || yaw > 36L)
            {
                side++;
                continue;
            }
            // La cascada de frente (su lámina mira al centro de la sala): de
            // canto se veía como una hoja fina.
            var toEye = (e - foot);
            toEye.Sub(up * (e - foot).Dot(up));
            var face = (hc - foot);
            face.Sub(up * (hc - foot).Dot(up));
            if (toEye.Normalized().Dot(face.Normalized()) < System.Math.Cos((System.Math.PI * 50L) / 180L))
            {
                edgeOn++;
                continue;
            }
            bool fits = pool.Value.Radius < e.DistanceTo(pool.Value.Center) * 0.75;
            // Menos inclinación: el techo o la pared de enfrente entra arriba.
            double score = (fits ? 10.0 : 0.0) + e.DistanceTo(aim) * 0.5 + (e - hc).Dot(up) * 0.3 - (System.Math.Abs((pitch - 14L)) / 5L) - (System.Math.Abs((yaw - 20L)) / 15L);
            if (score <= bestScore)
            {
                continue;
            }
            bestScore = score;
            double p = (pitch * System.Math.PI) / 180L;
            best = (e, e + (((hz * System.Math.Cos(p)) - (up * System.Math.Sin(p))) * 6.0), $"{how}{(fits ? "" : " (la poza no cabe entera)")}");
        }
        _lines.Add(($"       Borde: {spots.Length} puntos; en piedra {rock}, sin " + $"vista {blind}, muy empinados {steep}, cascada fuera de lado {side}, " + $"cascada de canto {edgeOn}"));
        return best;
    }

    /// <summary>Si de [from] a [to] es todo aire (cada 0,1 u).</summary>
    public bool _seen(Vector3 from, Vector3 to)
    {
        var d = to - from;
        long n = D.Ceil((d.Length / 0.1));
        for (long k = 1; k < n; k++)
        {
            if (!_air(from + (d * ((double)k / n))))
            {
                return false;
            }
        }
        return true;
    }

    /// <summary>
    /// Qué hay en el primer metro delante de la cámara y si algo tapa la
    /// vista hasta la cascada.
    /// </summary>
    public string _ahead(Vector3 eye, Vector3 look)
    {
        var d = (look - eye);
        d.Normalize();
        double reach = eye.DistanceTo(look);
        for (double t = 0.05; t < reach; t += 0.05)
        {
            var p = eye + (d * t);
            if (_air(p))
            {
                continue;
            }
            var m = C._materialAtPoint(p).EnumName;
            return (t <= 1L) ? ($"ojo    En el primer metro: {m} a {D.ToStringAsFixed(t, 2L)} u " + "(tapa la vista)") : ($"ojo    El primer metro libre, pero {m} a {D.ToStringAsFixed(t, 1L)} " + $"u tapa la cascada (a {D.ToStringAsFixed(reach, 1L)} u)");
        }
        return ("bien   El primer metro y la vista hasta la cascada " + $"({D.ToStringAsFixed(reach, 1L)} u): aire");
    }

    /// <summary>Cuántos trozos de la sala ya tienen su malla.</summary>
    public string _meshed(DigOp hall)
    {
        var ks = C.Ops.Touched(hall);
        long done = ks.Where(C.ChunkMeshed).Length;
        return ($"{((done == ks.Length) ? "bien " : "ojo  ")}  Trozos de la sala " + $"mallados: {done} de {ks.Length}");
    }

    /// <summary>Si [p] es aire y también a [gap] u en las 6 direcciones.</summary>
    public bool _clear(Vector3 p, double gap)
    {
        if (!_air(p))
        {
            return false;
        }
        var up = p.Normalized();
        var (e1, e2) = CavernDecor.Axes(up);
        foreach (var o in DartList<Vector3>.Of(new Vector3[] { up, -up, e1, -e1, e2, -e2 }))
        {
            if (!_air(p + (o * gap)))
            {
                return false;
            }
        }
        return true;
    }

    /// <summary>
    /// Aire de verdad en [p]: la densidad (el material no lo dice: en lo
    /// picado sigue dando el de la capa).
    /// </summary>
    public bool _air(Vector3 p)
    {
        (long Face, double U, double V) f = VoxelGrid.FaceUv(p.Normalized());
        double @base = C._b.RadiusAt(f.Face, f.U, f.V);
        var list = C._opsOf(VoxelGrid.ChunkAtUv(f.Face, f.U, f.V));
        return DigOps.DensityWith(@base, p.X, p.Y, p.Z, list) < 0L;
    }

    /// <summary>
    /// El piso bajo [from] (radio) en la dirección [d]: la primera
    /// superficie de abajo (no la del suelo de encima de la cueva).
    /// </summary>
    public double _floorBelow(Vector3 d, double from)
    {
        (long Face, double U, double V) f = VoxelGrid.FaceUv(d);
        double @base = C._b.RadiusAt(f.Face, f.U, f.V);
        var list = C._opsOf(VoxelGrid.ChunkAtUv(f.Face, f.U, f.V));
        double dens(double r)
        {
            return DigOps.DensityWith(@base, d.X * r, d.Y * r, d.Z * r, list);
        }
        return DigOps.SurfaceBelow(dens, from, @base - DigOps.MaxDepth - 0.6) ?? from;
    }

    /// <summary>
    /// Busca cerca un lugar donde un pozo de 2 u de ancho y ≤ 4 u de hondo
    /// da con mena, lo cava hasta tocarla y mira desde arriba.
    /// </summary>
    public bool _shaft()
    {
        var up0 = _home.Normalized();
        var (e1, e2) = CavernDecor.Axes(up0);
        var offsets = D.Build(new DartList<(double, double)>(), l14_ =>
        {
            for (long i = -3; i <= 3; i++)
            {
                for (long j = -3; j <= 3; j++)
                {
                    if (i * i + j * j <= 9)
                    {
                        l14_.Add((i * 0.33, j * 0.33));
                    }
                }
            }
        });
        for (long ring = 0; ring < 12; ring++)
        {
            for (long k = 0; k < ((ring == 0) ? 1L : 8L); k++)
            {
                double a = (k * System.Math.PI) / 4L;
                var at = ((up0 * C._radius) + (e1 * (ring * 3.0 * System.Math.Cos(a))) + (e2 * (ring * 3.0 * System.Math.Sin(a)))).Normalized();
                (DigMaterial, double)? hit = _oreUnder(at, e1, e2, offsets);
                if (hit is null)
                {
                    continue;
                }
                var (ore, depth) = hit.Value;
                _put(at);
                _site = (At: at, Depth: depth, Ore: ore, Ring: ring * 3.0);
                _steps = _digSteps(at, e1, e2, offsets, depth).Iterator;
                return true;
            }
        }
        return false;
    }

    /// <summary>El pozo ya cavado: lo anota y mira desde arriba.</summary>
    public void _shaftDone()
    {
        (Vector3 At, double Depth, DigMaterial Ore, double Ring) s = _site.Value;
        var at = s.At;
        var (e1, e2) = CavernDecor.Axes(at);
        double @base = C._baseAtDir(at);
        double floor = C.SurfaceAt(at);
        _lines.Add(($"bien   Pozo a {D.ToStringAsFixed(s.Ring, 0L)} u: " + $"{_hits} golpes, fondo a {D.ToStringAsFixed((@base - floor), 2L)} u, " + $"mena {s.Ore.EnumName} a {D.ToStringAsFixed(s.Depth, 2L)} u"));
        // Parado en el fondo, la cámara arriba al borde mirando adentro.
        var want = at * (floor + TravelerBody.FeetBelowCenter + 0.02);
        C.Game.Carry(want - C.Game.LocalState.Rider.Position);
        _eye = (at * (@base + 1.6)) + (e1 * 1.5) + (e2 * 0.4);
        _look = at * (floor + 0.15);
    }

    /// <summary>La primera mena bajo [at] en el pozo (≤ 4 u), con su hondura.</summary>
    public (DigMaterial, double)? _oreUnder(Vector3 at, Vector3 e1, Vector3 e2, DartList<(double, double)> offsets)
    {
        double @base = C._baseAtDir(at);
        for (double dep = 0.9; dep <= 4L; dep += 0.15)
        {
            foreach (var it15_ in offsets)
            {
                double x = it15_.Item1;
                double z = it15_.Item2;
                if (x * x + z * z > 0.45)
                {
                    continue;
                }
                var p = (at * (@base - dep)) + (e1 * x) + (e2 * z);
                var m = C._materialAtPoint(p);
                if ((m == DigMaterial.Copper) || (m == DigMaterial.Iron) || (m == DigMaterial.Crystal))
                {
                    return (m, dep);
                }
            }
        }
        return null;
    }

    /// <summary>
    /// Los golpes del pozo, de a uno: cada columna hasta [depth] u o hasta
    /// asomar una mena, de a 0,15 u, saltando lo ya abierto (cuenta los
    /// golpes dados).
    /// </summary>
    public IEnumerable<long> _digSteps(Vector3 at, Vector3 e1, Vector3 e2, DartList<(double, double)> offsets, double depth)
    {
        long n = 0;
        foreach (var it16_ in offsets)
        {
            double x = it16_.Item1;
            double z = it16_.Item2;
            var d = ((at * C._radius) + (e1 * x) + (e2 * z)).Normalized();
            double @base = C._baseAtDir(d);
            for (double dep = 0.1; dep <= depth - 0.1; dep += 0.15)
            {
                var center = d * (@base - dep);
                if (_air(center))
                {
                    continue;
                }
                var m = C._materialAtPoint(center);
                if ((m == DigMaterial.Copper) || (m == DigMaterial.Iron) || (m == DigMaterial.Crystal))
                {
                    break;
                }
                if (C.DigAt(center, power: 20L, at: center + (d * 0.1), toInventory: false) is not null)
                {
                    yield return (++n);
                }
            }
        }
    }

    public void _put(Vector3 to)
    {
        var d = to.Normalized();
        var want = d * (C.SurfaceAt(d) + TravelerBody.FeetBelowCenter + 0.02);
        C.Game.Carry(want - C.Game.LocalState.Rider.Position);
    }

    public void _end()
    {
        var head = $"Foto de cueva: {((_decor is null) ? "sin caverna" : "caverna")}";
        _write("foto_cueva.txt", $"{head}\n{_lines.Join("\n")}\n");
        _eye = _look = null;
        C.Game.FollowOverride(null, null, 0.0);
        _write("estado.txt", "fin");
        _phase = 99L;
    }

    public void _write(string name, string text)
    {
        try
        {
            new DartDirectory(_dir).CreateSync(recursive: true);
            new DartFile($"{_dir}{DartPlatform.PathSeparator}{name}").WriteAsStringSync(text);
        }
        catch (System.Exception _)
        {
        }
    }
}

/// <summary>Los cuadros de un tramo de la prueba (reloj real): media y peor.</summary>
public partial class Frames
{
    public readonly string Name;
    public readonly DartList<double> _dts = new DartList<double>();
    public readonly DartStopwatch _sw = new DartStopwatch();

    public Frames(string name)
    {
        this.Name = name;
    }

    /// <summary>
    /// Un cuadro más: el tiempo real desde el anterior (no el dt del juego,
    /// que puede venir recortado).
    /// </summary>
    public void Add(double _)
    {
        if (_sw.IsRunning)
        {
            _dts.Add(_sw.ElapsedMicroseconds / 1e6);
        }
        var o17_ = _sw;
        o17_.Reset();
        o17_.Start();
    }

    /// <summary>
    /// Vuelve a medir desde ahora (sin contar lo que pasó desde el último
    /// cuadro, p. ej. una búsqueda de la prueba).
    /// </summary>
    public void Restart()
    {
        var o18_ = _sw;
        o18_.Reset();
        o18_.Start();
    }

    /// <summary>El último cuadro (ms).</summary>
    public double LastMs
    {
        get => _dts.IsEmpty ? 0.0 : D.R(_dts.Last) * 1000L;
    }

    public string Report()
    {
        if (_dts.IsEmpty)
        {
            return $"ojo    Cuadros {Name}: ninguno";
        }
        double total = _dts.Reduce((double a, double b) => a + b);
        double worst = _dts.Reduce(System.Math.Max) * 1000L;
        long slow = _dts.Where((double d) => d > ((double)1L / 58L)).Length;
        double fps = _dts.Length / total;
        // El reparto: si pasan de 17,2 ms por poco (el reloj del juego
        // baila alrededor de 16,7) o son tirones de verdad.
        var sorted = D.Build(new DartList<double>(), l19_ =>
        {
            l19_.AddAll(_dts);
        });
        sorted.Sort();
        string pct(double q)
        {
            return D.ToStringAsFixed((sorted[D.Round(((sorted.Length - 1) * q))] * 1000L), 1L);
        }
        long over20 = _dts.Where((double d) => d > 0.020).Length;
        long over25 = _dts.Where((double d) => d > 0.025).Length;
        return ($"{((fps >= 58L && worst < 34L) ? "bien " : "ojo  ")}  Cuadros {Name}: " + $"{_dts.Length}, {D.ToStringAsFixed(fps, 1L)} FPS de media, peor " + $"{D.ToStringAsFixed(worst, 1L)} ms, {slow} sobre 17,2 ms " + $"({over20} sobre 20, {over25} sobre 25; mediana {pct(0.5)}, " + $"p90 {pct(0.9)}, p95 {pct(0.95)}, p98 {pct(0.98)}, p99 {pct(0.99)} ms)");
    }
}
