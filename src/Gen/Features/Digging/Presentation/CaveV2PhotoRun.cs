// Traducido de features/digging/presentation/cave_v2_photo_run.dart.
#nullable disable
namespace Worldloom.Features.Digging.Presentation;


/// <summary>
/// `--foto-cueva &lt;carpeta&gt;` con `ALAS_FOTO_V2=1` (`cuevas_v2.md` §12):
/// busca cerca la caverna «queso» más ancha, deja al viajero en su piso
/// (así se cargan las secciones como al jugar) y saca `caverna_queso`
/// (vista amplia), `caverna_techo` (mirando arriba), `tunel_espagueti`, `mena_pared` y `entrada` (una boca
/// con bajada, desde afuera). Después camina 10 s por la caverna y salta
/// de la superficie a la cueva, midiendo los cuadros. Escribe cada nombre
/// en `estado.txt` para que un script de afuera saque la foto, «fin» al
/// final, y lo medido en `foto_v2.txt`.
///
/// Con `ALAS_CUEVAS_V3=1` (`cuevas_v3.md` §6.1, paso 4) la misma prueba
/// sobre las cuevas v3: la caverna es la sala (o la galería) más ancha de
/// la red cerca, la boca es una de §5.2 y se suma el vuelo bajo tierra a
/// 25 u/s por una galería (las metas de §6). Escribe `foto_v3.txt`.
/// </summary>
public partial class CaveV2PhotoRun
{
    /// <summary>Si se pidió esta prueba.</summary>
    public static readonly bool Wanted = DartPlatform.Environment["ALAS_FOTO_V2"] == "1";
    /// <summary>
    /// El vuelo bajo tierra a [flySpeed] u/s (§6): el camino (puntos en el
    /// aire de una galería, o la recta por la caverna en v2), cuadros con
    /// el viajero en el aire de una cueva y cuántos sin la malla de su
    /// sección.
    /// </summary>
    public const double FlySpeed = 25.0;
    /// <summary>
    /// Las salidas caminables (`cuevas_v2.md` §4.1): un puente de roca en
    /// arco desde un costado, la rampa en hélice de un pozo desde abajo y
    /// la rampa de una entrada de ruido desde arriba (sin pasto sobre el
    /// hoyo).
    /// `ALAS_FOTO_SALIDAS=1`: solo las vistas de las salidas, sin el resto
    /// de la prueba.
    /// </summary>
    public static readonly bool _onlyExits = DartPlatform.Environment["ALAS_FOTO_SALIDAS"] == "1";
    public readonly DigController C;
    public double _clock = 0.0;
    public double _at = 0.0;
    public long _phase = 0;
    public long _shot = 0;
    public bool _hooked = false;
    public Vector3 _eye;
    public Vector3 _look;
    public Vector3 _lamp;
    /// <summary>Dónde poner al ave (sin jinete) en cada foto, por número de foto.</summary>
    public readonly DartMap<long, Vector3> _birdAt = new DartMap<long, Vector3>();
    public readonly DartList<string> _lines = new DartList<string>();
    public readonly DartList<(Vector3 Eye, Vector3 Lamp, Vector3 Look, string Name, Vector3 Stand)> _plan = new DartList<(Vector3 Eye, Vector3 Lamp, Vector3 Look, string Name, Vector3 Stand)>();
    public readonly Frames _frames = new Frames("durante las fotos");
    public readonly Frames _walkFrames = new Frames("caminando por la caverna");
    public readonly Frames _walkLow = new Frames("caminando a 0,7 de resolución (5 s)");
    public readonly Frames _walkNoHalo = new Frames("caminando sin la oclusión (5 s)");
    /// <summary>La espera de la foto de ahora: mallas vistas y desde cuándo quieto.</summary>
    public long _shotBuilds = -1;
    public bool _discarded = false;
    /// <summary>Las fotos con la cámara de 3.ª del juego (sin [_eye]).</summary>
    public readonly DartSet<long> _freeCam = new DartSet<long>();
    public double _shotQuiet = 0.0;
    public double _shotWait = 0.0;
    /// <summary>
    /// Caminando: la suma de tick, render y draws de todos los cuadros y de
    /// los de más de 20 ms (¿qué los hace lentos?).
    /// </summary>
    public readonly DartMap<string, double> _lapSum = new DartMap<string, double>();
    /// <summary>
    /// Caminando: la suma de tick, render y draws de todos los cuadros y de
    /// los de más de 20 ms (¿qué los hace lentos?).
    /// </summary>
    public readonly DartMap<string, double> _lapSlow = new DartMap<string, double>();
    public long _lapN = 0;
    public long _lapSlowN = 0;
    public long _walkT0 = 0;
    public long _lastBuilds = 0;
    public long _arrivals = 0;
    public long _arrivalsSlow = 0;
    public long _rebuilds0 = 0;
    public long _empty0 = 0;
    public double? _walkStart;
    public long _quietBuilds = -1;
    public double _quietAt = 0.0;
    /// <summary>
    /// El cuadro anterior, que espera el render que le toca (ver
    /// [_walkLaps]).
    /// </summary>
    public (double, DartMap<string, double>)? _walkPend;
    /// <summary>
    /// Las partes finas de los sistemas ([SubLaps]) desde el último
    /// [_walkLaps]: sin `--medir` nadie las junta.
    /// </summary>
    public readonly DartMap<string, double> _subLaps = new DartMap<string, double>();
    public readonly Frames _jumpFrames = new Frames("al saltar de la superficie a la cueva");
    /// <summary>
    /// Caminando por la superficie delante de la boca grande y por el borde
    /// del barranco (rendimiento, 2026-12-14): la cámara del juego.
    /// </summary>
    public readonly Frames _surfFrames = new Frames("por la superficie, boca y barranco");
    public readonly DartList<(Vector3, Vector3)> _surfWalks = new DartList<(Vector3, Vector3)>();
    public long _surfT0 = 0;
    public readonly DartList<FrameTiming> _timings = new DartList<FrameTiming>();
    public Vector3 _center;
    public Vector3 _floor;
    public Vector3 _across;
    public double _width = 0.0;
    public DartList<Vector3> _flyPath = new DartList<Vector3>();
    public long _flyAir = 0;
    public long _flyMissing = 0;
    public double? _flyStartGap;
    public long _flyT0 = 0;
    public double _flySettle = 0.0;
    public double _flyMissFrom = 0.0;
    public double _flyMissTo = 0.0;
    public readonly Frames _flyFrames = new Frames("volando bajo tierra a 25 u/s");
    public readonly DartList<string> _slowLines = new DartList<string>();
    public readonly Frames _all = new Frames("todos");
    public long _slowPhase = -1;
    public long _slowInPhase = 0;
    public long _seenShows = 0;
    public long _seenShowUs = 0;

    public CaveV2PhotoRun(DigController c)
    {
        this.C = c;
    }

    /// <summary>
    /// Los hilos del motor caminando: build (hilo del juego), raster y el
    /// total de cada cuadro, en medianas y p90.
    /// </summary>
    public string _walkThreads(DartList<FrameTiming> ts)
    {
        if (ts.IsEmpty)
        {
            return "       Hilos caminando: sin datos";
        }
        double ms(DartDuration d)
        {
            return (double)d.InMicroseconds / 1000;
        }
        string q(DartList<double> v, double f)
        {
            v.Sort();
            return D.ToStringAsFixed(v[D.Round(((v.Length - 1) * f))], 1L);
        }
        var b = D.Build(new DartList<double>(), l1_ =>
        {
            foreach (var t in ts)
            {
                l1_.Add(ms(t.BuildDuration));
            }
        });
        var r = D.Build(new DartList<double>(), l2_ =>
        {
            foreach (var t in ts)
            {
                l2_.Add(ms(t.RasterDuration));
            }
        });
        var tot = D.Build(new DartList<double>(), l3_ =>
        {
            foreach (var t in ts)
            {
                l3_.Add(ms(t.TotalSpan));
            }
        });
        long bs = b.Where((double x) => x > 14L).Length;
        return ($"       Hilos caminando ({ts.Length}): build mediana {q(D.Build(new DartList<double>(), l4_ =>
        {
            l4_.AddAll(b);
        }), 0.5)}, " + $"p90 {q(D.Build(new DartList<double>(), l5_ =>
        {
            l5_.AddAll(b);
        }), 0.9)}, {bs} sobre 14 ms; raster mediana " + $"{q(D.Build(new DartList<double>(), l6_ =>
        {
            l6_.AddAll(r);
        }), 0.5)}, p90 {q(D.Build(new DartList<double>(), l7_ =>
        {
            l7_.AddAll(r);
        }), 0.9)}; total mediana " + $"{q(D.Build(new DartList<double>(), l8_ =>
        {
            l8_.AddAll(tot);
        }), 0.5)}, p90 {q(D.Build(new DartList<double>(), l9_ =>
        {
            l9_.AddAll(tot);
        }), 0.9)} ms. Mallas llegadas: " + $"{_arrivals} ({_arrivalsSlow} en cuadros de más de 20 ms; " + $"{C.SectionRebuilds - _rebuilds0} re-malladas, " + $"{C.SectionEmpty - _empty0} vacías)");
    }

    public void _walkLaps(double dt)
    {
        SubLaps.Sink ??= (string name, double ms) => { _subLaps[name] = (_subLaps.Get(name) ?? 0.0) + ms; };
        // [dt] es el hueco que llenó el cuadro anterior: su tick está en
        // `lastLaps`, pero el render de `lastLaps` es el de un cuadro antes (las
        // estadísticas del render llegan al cuadro siguiente). Así que cada
        // hueco se anota con su tick ahora y su render en la llamada que viene
        // (Criaturas, 2026-12-14: antes «los lentos» eran el cuadro liviano de
        // después).
        var g = C.Game.LastLaps;
        (double, DartMap<string, double>)? pend = _walkPend;
        if (pend is not null)
        {
            pend.Value.Item2["render"] = g.Get("render") ?? 0.0;
            pend.Value.Item2["#draws"] = g.Get("#draws") ?? 0.0;
            _walkLapsOf(pend.Value.Item1, pend.Value.Item2);
        }
        // Lo del juego y lo que pasa fuera del tick: aplicar mallas del picado
        // y rehacer parches del terreno por los hundidos.
        var l = D.Build(new DartMap<string, double>(), l10_ =>
        {
            l10_.AddAll(g);
            l10_.AddAll(C.ApplyLaps);
            l10_.AddAll(_subLaps);
        });
        l.RemoveOrNull("render");
        l.RemoveOrNull("#draws");
        _subLaps.Clear();
        // El costo de cada pase de render (CPU) y sus draws, como `--medir`.
        if (C.Game.Scene.RenderStats.Latest is var s11_ && s11_ is { } t12_ && t12_ is var r)
        {
            foreach (var v in r.Views)
            {
                foreach (var pass in v.Passes)
                {
                    var k = $"pase {pass.Name}";
                    l[k] = (l.Get(k) ?? 0.0) + ((double)pass.CpuMicros / 1000);
                    var d = $"#d {pass.Name}";
                    l[d] = (l.Get(d) ?? 0.0) + pass.Counters.Draws;
                }
            }
        }
        l["terreno fuera"] = TerrainRenderer.RebuildApplyMs;
        l["#parches"] = (double)TerrainRenderer.RebuiltPatches;
        l["#hundidos"] = (double)TerrainRenderer.SinkChanges;
        C.ApplyLaps.Clear();
        TerrainRenderer.RebuildApplyMs = 0.0;
        TerrainRenderer.RebuiltPatches = 0L;
        TerrainRenderer.SinkChanges = 0L;
        _walkPend = (dt, l);
    }

    public void _walkLapsOf(double dt, DartMap<string, double> l)
    {
        bool slow = dt > 0.020;
        long got = C.SectionBuilds - _lastBuilds;
        _lastBuilds = C.SectionBuilds;
        if (_lapN > 0)
        {
            _arrivals += got;
            if (slow)
            {
                _arrivalsSlow += got;
            }
        }
        _lapN++;
        if (slow)
        {
            _lapSlowN++;
        }
        foreach (var k in DartList<string>.Of(new string[]
        {
            "tick",
            "render",
            "#draws",
            "aplicar",
            "aplicar fuera",
            "#mallas",
            "#vacias",
            "#KB",
            "terreno fuera",
            "#parches",
            "#hundidos",
            "#lod",
        }))
        {
            double v = l.Get(k) ?? 0.0;
            _lapSum[k] = (_lapSum.Get(k) ?? 0.0) + v;
            if (slow)
            {
                _lapSlow[k] = (_lapSlow.Get(k) ?? 0.0) + v;
            }
        }
        foreach (var e in l.Entries)
        {
            if (DartString.StartsWith(((string)(object)e.Key), "#d "))
            {
                _lapSum[((string)(object)e.Key)] = (_lapSum.Get(((string)(object)e.Key)) ?? 0.0) + D.R(e.Value);
                continue;
            }
            if (DartString.StartsWith(((string)(object)e.Key), "#") || (((string)(object)e.Key) == "tick") || (((string)(object)e.Key) == "render"))
            {
                continue;
            }
            if (slow)
            {
                _lapSlow[((string)(object)e.Key)] = (_lapSlow.Get(((string)(object)e.Key)) ?? 0.0) + D.R(e.Value);
            }
        }
    }

    public string _walkLapsLine()
    {
        string avg(DartMap<string, double> m, long n, string k)
        {
            return (n == 0) ? "-" : D.ToStringAsFixed(((m.Get(k) ?? 0.0) / n), 1L);
        }
        var parts = (D.Also(_lapSlow.Entries.Where((DartMapEntry<string, double> e) => (!DartString.StartsWith(((string)(object)e.Key), "#")) && (!DartSet<string>.Of(new string[] { "tick", "render" }).Contains(((string)(object)e.Key)))).ToList(), o13_ =>
        {
            o13_.Sort((DartMapEntry<string, double> a, DartMapEntry<string, double> b) => D.Compare(D.R(b.Value), D.R(a.Value)));
        })).Take(12L).Map((System.Func<DartMapEntry<string, double>, string>)((DartMapEntry<string, double> e) => $"{((string)(object)e.Key)} {D.ToStringAsFixed((D.R(e.Value) / System.Math.Max((double)_lapSlowN, (double)1L)), 1L)}")).Join(", ");
        var passDraws = (D.Also(_lapSum.Entries.Where((DartMapEntry<string, double> e) => DartString.StartsWith(((string)(object)e.Key), "#d ")).ToList(), o14_ =>
        {
            o14_.Sort((DartMapEntry<string, double> a, DartMapEntry<string, double> b) => D.Compare(D.R(b.Value), D.R(a.Value)));
        })).Map((System.Func<DartMapEntry<string, double>, string>)((DartMapEntry<string, double> e) => $"{DartString.Substring(((string)(object)e.Key), 3L)} {D.ToStringAsFixed((D.R(e.Value) / System.Math.Max((double)_lapN, (double)1L)), 0L)}")).Join(", ");
        return ($"       Caminando, media por cuadro: tick {avg(_lapSum, _lapN, "tick")}" + $" ms, render {avg(_lapSum, _lapN, "render")} ms, " + $"{avg(_lapSum, _lapN, "#draws")} draws; en los de más de 20 ms " + $"({_lapSlowN}): tick {avg(_lapSlow, _lapSlowN, "tick")}, render " + $"{avg(_lapSlow, _lapSlowN, "render")}, " + $"{avg(_lapSlow, _lapSlowN, "#draws")} draws ({parts}); draws por pase: {passDraws}\n" + "       Aplicar mallas, media por cuadro (en los lentos): dentro " + $"{avg(_lapSum, _lapN, "aplicar")} ({avg(_lapSlow, _lapSlowN, "aplicar")}) ms, " + $"fuera {avg(_lapSum, _lapN, "aplicar fuera")} ({avg(_lapSlow, _lapSlowN, "aplicar fuera")}) ms; " + $"en total {(D.Round((_lapSum.Get("#mallas") ?? 0.0)))} mallas, " + $"{(D.Round((_lapSum.Get("#vacias") ?? 0.0)))} vacías, " + $"{(D.Round((_lapSum.Get("#lod") ?? 0.0)))} cambios de resolución, " + $"{(D.ToStringAsFixed(((_lapSum.Get("#KB") ?? 0.0) / 1024L), 1L))} MB. Terreno por " + $"los hundidos: {(D.Round((_lapSum.Get("#hundidos") ?? 0.0)))} cambios, " + $"{(D.Round((_lapSum.Get("#parches") ?? 0.0)))} parches, " + $"{avg(_lapSum, _lapN, "terreno fuera")} ({avg(_lapSlow, _lapSlowN, "terreno fuera")}) ms por cuadro");
    }

    public string _dir
    {
        get => DigController.CavePhotoDir ?? DartDirectory.Current.Path;
    }

    public CaveField _f
    {
        get => C._field;
    }

    /// <summary>Las cuevas v3, si están.</summary>
    public CaveWorldV3 _v3
    {
        get => (C._field is { } t15_ ? t15_.V3 : default(CaveWorldV3));
    }

    public void Tick(double dt)
    {
        _clock += dt;
        if (!_hooked)
        {
            _hooked = true;
            SchedulerBinding.Instance.AddTimingsCallback(((a0) => _timings.AddAll(a0)));
            System.Action<double> previous = C.Game.OnBuildFrame;
            C.Game.OnBuildFrame = (double dt2) =>
            {
                if (previous is { } t16_) t16_(dt2);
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
                C.Game.FollowOverride(eye, D.Also((look - eye), o17_ => { o17_.Normalize(); }), 1.0);
            };
            // La antorcha del viajero, en la cámara.
            C.Camp.LightHooks.Add((LocalLightPicker l) =>
            {
                var lamp = _lamp;
                if (lamp is null)
                {
                    return;
                }
                var o18_ = l.Ask(this);
                o18_.Position.SetFrom(lamp);
                o18_.Range = 8.0;
                o18_.Color.SetValues(1.0, 0.62, 0.3);
                o18_.Intensity = 4.5;
            });
        }
        double t = _clock - _at;
        _slow(dt);
        switch (_phase)
        {
            case 0:
                if (_clock < 20L || C.Game.LocalState.Mounted || (C.Game.LocalState.Rider.Mode != MotionMode.Grounded) || (C._field is null))
                {
                    return;
                }
                C.Game.SetHour(11.0);
                // En 3.ª persona desde ya: la primera foto salía en 1.ª.
                C.Game.FirstPersonView = false;
                _next();
                break;
            case 1:
                if (t < 3L)
                {
                    return;
                }
                var sw = new DartStopwatch();
                sw.Start();
                if (!_findCavern())
                {
                    _lines.Add("falla  Ninguna caverna grande a 150 u");
                    _end();
                    return;
                }
                _lines.Add($"       Búsqueda de la caverna: {sw.ElapsedMilliseconds} ms");
                _planShots();
                _timings.Clear();
                // Lo que tardó la búsqueda no es un cuadro del juego.
                _all.Restart();
                _frames.Restart();
                _next();
                break;
            case 2:
                _frames.Add(dt);
                if (_shot >= _plan.Length)
                {
                    _lines.Add(_frames.Report());
                    if (_onlyExits)
                    {
                        _end();
                        return;
                    }
                    _next();
                    return;
                }
                (Vector3 Eye, Vector3 Lamp, Vector3 Look, string Name, Vector3 Stand) s = _plan[_shot];
                // El viajero se queda ahí toda la foto: hasta que llegan las
                // secciones de cueva el suelo de la superficie lo subiría.
                _carry(s.Stand);
                // El ave, a su lado (cada cuadro: su física la sacaría).
                var bird = _birdAt[_shot];
                if (bird is not null)
                {
                    // Guardada o descansando no se ve: se la invoca ahí (como con V;
                    // llamarla la traía volando desde lejos y no llegaba a la foto).
                    var st = C.Game.LocalState;
                    if ((st.Status != BirdStatus.Tame) && (!st.Mounted))
                    {
                        var fwd = (s.Look - bird);
                        fwd.Normalize();
                        C.Game.SummonBird(bird, fwd);
                    }
                    if (!st.Mounted)
                    {
                        var delta = bird - st.Bird.Body.Position;
                        C.Game.CarryBird(delta);
                        C.Game.CarryBirdAnchor(delta);
                    }
                }
                if (t < 0.05)
                {
                    bool free = _freeCam.Contains(_shot);
                    bool wasFree = _shot > 0 && _freeCam.Contains(_shot - 1);
                    if (wasFree)
                    {
                        C.Game.Look(-260.0, 320.0);
                    }
                    _eye = free ? (Vector3)(null) : (Vector3)(s.Eye);
                    _look = free ? (Vector3)(null) : (Vector3)(s.Look);
                    _lamp = s.Lamp;
                    if (free)
                    {
                        C.Game.FollowOverride(null, null, 0.0);
                        // Mouse a un costado y arriba: la cámara baja y mira al techo.
                        C.Game.Look(260.0, -320.0);
                    }
                    return;
                }
                // Lejos de la foto anterior (otra región): más tiempo para armar
                // las cuevas de allá.
                bool far = _shot > 0 && _plan[_shot - 1].Stand.DistanceTo(s.Stand) > 60L;
                // Y hasta que se dejen de mallar secciones 2 s (a lo sumo 40 s).
                if (C.SectionBuilds != _shotBuilds)
                {
                    _shotBuilds = C.SectionBuilds;
                    _shotQuiet = t;
                }
                double minWait = ((_shot == 0) || far) ? 16.0 : 8.0;
                if (t < 40L && (t < minWait || t - _shotQuiet < 2L))
                {
                    _shotWait = t + 1e-3;
                }
                double wait = _shotWait;
                if (t > wait && t - dt <= wait && (_shot == 0) && (!_discarded))
                {
                    // La primera captura de la ventana sale vieja: una de descarte
                    // y la de verdad 8 s después (la ventana tarda en refrescarse).
                    _discarded = true;
                    _write("estado.txt", "descarte");
                    _shotWait = t + 8L;
                    return;
                }
                if (t > wait && t - dt <= wait)
                {
                    _lines.Add($"       {s.Name}: {_sectionsLine()}");
                    _lines.Add($"       {s.Name}, draws: {_drawsLine()}");
                    _write("estado.txt", s.Name);
                }
                if (t > wait + 1.5)
                {
                    _shot++;
                    _at = _clock;
                    _shotWait = 0.0;
                    _shotQuiet = 0.0;
                }
                break;
            case 3:
                // Caminar 10 s por el piso de la caverna, ida y vuelta, con la
                // cámara detrás del viajero: corriendo (hasta 6,4 u/s), después de
                // que se cargó todo (la última foto fue a 760 u: recargar la
                // caverna es el salto, que se mide aparte en la fase 4).
                var floor = _floor;
                var across = _across;
                var up = floor.Normalized();
                if (_walkStart is null)
                {
                    if (C.SectionBuilds != _quietBuilds)
                    {
                        _quietBuilds = C.SectionBuilds;
                        _quietAt = t;
                    }
                    if ((t > 2L && t - _quietAt > 1L) || t > 20L)
                    {
                        _walkStart = t;
                        _lines.Add(($"       Antes de caminar, {D.ToStringAsFixed(t, 1L)} s " + "cargando la caverna"));
                    }
                }
                double w2 = (_walkStart is null) ? 0.0 : t - _walkStart.Value;
                double s2 = System.Math.Sin(w2 * 0.3) * _width * 0.35;
                var at = _floorAt(floor + (across * s2)) ?? floor;
                _carry(at);
                _eye = at + (up * 1.6) - (across * 3.0);
                _look = at + (across * 4.0) + (up * 0.8);
                _lamp = at + (up * 1.2);
                if ((_walkStart is not null) && w2 > 1L && w2 <= 11L)
                {
                    _walkFrames.Add(dt);
                    _walkLaps(dt);
                }
                // Después, el mismo paseo a 0,7 de resolución (¿es el relleno de
                // la GPU?) y sin la oclusión por conectividad.
                if ((_walkStart is not null) && w2 > 1L && w2 - dt <= 1L)
                {
                    _walkT0 = _timings.Length;
                    _rebuilds0 = C.SectionRebuilds;
                    _empty0 = C.SectionEmpty;
                }
                if ((_walkStart is not null) && w2 > 11L && w2 - dt <= 11L)
                {
                    _lines.Add(_walkFrames.Report());
                    _lines.Add($"       Al terminar de caminar: {_sectionsLine()}");
                    _lines.Add(_walkLapsLine());
                    _lines.Add(_walkThreads(_timings.Sublist(System.Math.Min(_walkT0, _timings.Length))));
                    C.Game.RenderScale.Value = 0.7;
                }
                if ((_walkStart is not null) && w2 > 12L && w2 <= 17L)
                {
                    _walkLow.Add(dt);
                }
                if ((_walkStart is not null) && w2 > 17L && w2 - dt <= 17L)
                {
                    _lines.Add(_walkLow.Report());
                    C.Game.RenderScale.Value = 1.0;
                    _lines.Add($"       Con la oclusión: {_sectionsLine()}");
                    DigController.Occlusion = false;
                }
                if ((_walkStart is not null) && w2 > 20L && w2 - dt <= 20L)
                {
                    _lines.Add($"       Sin la oclusión: {_sectionsLine()}");
                }
                if ((_walkStart is not null) && w2 > 18L && w2 <= 23L)
                {
                    _walkNoHalo.Add(dt);
                }
                if ((_walkStart is not null) && w2 > 23L)
                {
                    DigController.Occlusion = true;
                    _lines.Add(_walkNoHalo.Report());
                    _next();
                }
                break;
            case 4:
                // Salto: a la superficie 5 s, y de golpe a la caverna.
                var up2 = _floor.Normalized();
                if (t < 0.05)
                {
                    _eye = null;
                    _look = null;
                    _lamp = null;
                    C.Game.FollowOverride(null, null, 0.0);
                    _put(up2);
                    return;
                }
                if (t > 5L && t - dt <= 5L)
                {
                    _carry(_floor);
                }
                if (t > 5L)
                {
                    _jumpFrames.Add(dt);
                }
                if (t > 12L)
                {
                    _lines.Add(_jumpFrames.Report());
                    _lines.Add(_threads());
                    _lines.Add(($"       Secciones: {C.SectionBuilds} malladas (la última " + $"{D.ToStringAsFixed(((double)C.LastSectionUs / 1000), 1L)} ms en el isolate)"));
                    _next();
                }
                break;
            case 5:
                // Vuelo bajo tierra a 25 u/s por el camino (ida), sin esperar a
                // nada: ¿la sección bajo los pies tiene malla?
                var path = _flyPath;
                if (path.Length < 2)
                {
                    _lines.Add("ojo    Sin camino para volar bajo tierra");
                    _next();
                    return;
                }
                // v3: el camino es la galería más larga de la región, que puede
                // quedar lejos de la caverna. Llegar ahí es un salto (como
                // reaparecer): 3 s quieto en la punta antes de volar, como en v2,
                // donde el vuelo arranca en la caverna donde ya estaba.
                if (_flyStartGap is null)
                {
                    _flyStartGap = C._me.DistanceTo(((Vector3)(object)path.First));
                    _flySettle = (_flyStartGap.Value > 20L) ? 3.0 : 0.0;
                }
                if (t < _flySettle)
                {
                    var up0 = ((Vector3)(object)path.First).Normalized();
                    _carry(((Vector3)(object)path.First) - (up0 * TravelerBody.FeetBelowCenter));
                    _eye = ((Vector3)(object)path.First) - ((path[1] - ((Vector3)(object)path.First)).Normalized() * 2.0) + (up0 * 0.4);
                    _look = path[1];
                    _lamp = ((Vector3)(object)path.First);
                    return;
                }
                double s3 = (t - _flySettle) * FlySpeed;
                long i = D.Floor(s3);
                if (i >= path.Length - 1)
                {
                    _lines.Add(_flyFrames.Report());
                    _lines.Add(DartString.ReplaceFirst(_walkLapsLine(), "Caminando", "Volando"));
                    _lines.Add(DartString.ReplaceFirst(_walkThreads(_timings.Sublist(System.Math.Min(_flyT0, _timings.Length))), "caminando", "volando"));
                    _lines.Add($"       Al terminar de volar: {_sectionsLine()}");
                    _lines.Add(($"{((_flyMissing == 0) ? "bien " : "falla")}  Volando a 25 u/s: " + $"{path.Length - 1} u, {_flyAir} cuadros en el aire de la cueva, " + $"{_flyMissing} con la sección bajo los pies sin malla" + $"{((_flyMissing == 0) ? "" : $" (entre los metros {D.ToStringAsFixed(_flyMissFrom, 0L)} y {D.ToStringAsFixed(_flyMissTo, 0L)})")}; " + $"el camino arrancaba a {D.ToStringAsFixed(_flyStartGap.Value, 0L)} u " + $"({D.ToStringAsFixed(_flySettle, 0L)} s quieto en la punta)"));
                    _next();
                    return;
                }
                var p = path[i] + ((path[i + 1] - path[i]) * (s3 - i));
                var up3 = p.Normalized();
                var ahead = (path[i + 1] - path[i]);
                ahead.Normalize();
                _carry(p - (up3 * TravelerBody.FeetBelowCenter));
                _eye = p - (ahead * 2.0) + (up3 * 0.4);
                _look = p + (ahead * 4.0);
                _lamp = p;
                if (t - _flySettle > 0.1 && t - _flySettle - dt <= 0.1)
                {
                    // Lo del vuelo, aparte de lo de antes.
                    _lapSum.Clear();
                    _walkPend = null;
                    _lapSlow.Clear();
                    _lapN = 0L;
                    _lapSlowN = 0L;
                    _flyT0 = _timings.Length;
                    _rebuilds0 = C.SectionRebuilds;
                    _empty0 = C.SectionEmpty;
                    _arrivals = 0L;
                    _arrivalsSlow = 0L;
                }
                if (t - _flySettle > 0.1)
                {
                    _flyFrames.Add(dt);
                    _walkLaps(dt);
                    // A mitad del vuelo, qué se dibuja.
                    if (s3 >= 70L && s3 - dt * FlySpeed < 70L)
                    {
                        _lines.Add($"       A mitad del vuelo: {_sectionsLine()}");
                        _lines.Add($"       A mitad del vuelo, draws: {_drawsLine()}");
                    }
                    if (C._density(p) < 0L)
                    {
                        _flyAir++;
                        if (_meshMissing(p - (up3 * 0.6)))
                        {
                            if (_flyMissing == 0)
                            {
                                _flyMissFrom = s3;
                            }
                            _flyMissTo = s3;
                            _flyMissing++;
                        }
                    }
                }
                break;
            case 6:
                // Por la superficie: ida y vuelta delante de la boca y por el
                // borde del barranco; se miden los últimos 12 s de cada uno.
                // (18 s cada uno; los primeros 6, cargando el lugar, no cuentan.)
                long k = D.ToInt((double)t / 18L);
                if (k >= _surfWalks.Length)
                {
                    _lines.Add(_surfFrames.Report());
                    _lines.Add(DartString.ReplaceFirst(_walkLapsLine(), "Caminando", "Por la superficie"));
                    _lines.Add(DartString.ReplaceFirst(_walkThreads(_timings.Sublist(System.Math.Min(_surfT0, _timings.Length))), "caminando", "por la superficie"));
                    _end();
                    return;
                }
                if (t < 0.05)
                {
                    // Lo de la superficie, aparte de lo de la caverna.
                    _lapSum.Clear();
                    _walkPend = null;
                    _lapSlow.Clear();
                    _lapN = 0L;
                    _lapSlowN = 0L;
                }
                var (from, along) = _surfWalks[k];
                double w = t - k * 18;
                if ((k == 0) && w > 6L && w - dt <= 6L)
                {
                    _surfT0 = _timings.Length;
                }
                var at2 = (from + (along * (System.Math.Sin(w * 0.35) * 14L))).Normalized();
                _put(at2);
                // Los cuadros de los primeros 6 s (el salto de lugar y la carga)
                // no cuentan: [_Frames] mide el tiempo real entre cuadros, y sin
                // `restart` el hueco del primer paseo al segundo (6 s) contaba como
                // un cuadro (el «congelón de 6 s» de m27 era eso).
                if (w > 6L)
                {
                    _surfFrames.Add(dt);
                    _walkLaps(dt);
                }
                else
                {
                    _surfFrames.Restart();
                }
                break;
        }
    }

    public string _sectionsLine()
    {
        long cave = 0;
        long ops = 0;
        long meshed = 0;
        long tris = 0;
        long shown = 0;
        long shownTris = 0;
        foreach (var s in C._secs.Values)
        {
            if (s.ByCave)
            {
                cave++;
            }
            if (s.ByOps)
            {
                ops++;
            }
            var node = s.Node;
            if (node is not null)
            {
                meshed++;
                tris += s.Tris;
                if (node.Visible && (node.Parent is not null))
                {
                    shown++;
                    shownTris += s.Tris;
                }
            }
        }
        return ($"{cave} secciones de cueva, {ops} de picado, {meshed} con malla " + $"({D.ToStringAsFixed(((double)tris / 1000), 0L)} mil triángulos); a la vista " + $"{shown} sueltas ({D.ToStringAsFixed(((double)shownTris / 1000), 0L)} mil); " + $"lotes {C.BatchesShown} de {C.BatchCount}; alcanzadas " + $"{C.LastReached}; con lago {C.WaterCount}; viajero a " + $"{D.ToStringAsFixed((_ground(C._me) - C._me.Length), 1L)} u bajo el " + "suelo, cámara a " + $"{D.ToStringAsFixed((_ground(C.Game.CameraPosition) - C.Game.CameraPosition.Length), 1L)} u " + $"({D.ToStringAsFixed(C.Game.CameraPosition.DistanceTo(C._me), 1L)} u del viajero), " + $"{C.Game.LocalState.Rider.Mode.EnumName}, ocupación " + $"{C._occ.Length}{(C._occBusy ? " (pidiendo)" : "")}");
    }

    /// <summary>
    /// Lo que se manda a dibujar, por raíz de la escena (cuevas-cull):
    /// mallas visibles y cuántas quedan enteras fuera de la cáscara de
    /// [DigController.shellRadius] (las que se podrían no mandar).
    /// </summary>
    public string _drawsLine()
    {
        var cam = C.Game.CameraPosition;
        var @out = new DartMap<string, (long, long)>();
        void walk(Node n, string root)
        {
            if (!n.Visible)
            {
                return;
            }
            long draws = ((n.Mesh is { } t19_ ? ((long?)t19_.Primitives.Length) : default(long?)) ?? 0) + n.GetComponents<InstancedMeshComponent>().Length;
            if (draws > 0)
            {
                var b = n.CombinedWorldBounds;
                bool outside = false;
                if (b is not null)
                {
                    var q = Vector3.Copy(cam);
                    q.Clamp(b.Min, b.Max);
                    outside = q.DistanceTo(cam) > DigController.ShellRadius;
                }
                var (all, far2) = @out.Get(root) ?? (0L, 0L);
                @out[root] = (all + draws, far2 + (outside ? draws : 0L));
            }
            foreach (var ch in n.Children)
            {
                walk(ch, root);
            }
        }
        foreach (var top2 in C.Game.Scene.Root.Children)
        {
            // Lo del picado, por hijo (secciones sueltas, lotes, adornos...).
            if (top2.Name == "picar")
            {
                foreach (var ch in top2.Children)
                {
                    walk(ch, $"picar:{(DartString.IsEmpty(ch.Name) ? "?" : ((string)(object)DartString.Split(ch.Name, new DartRegExp("[ _(0-9]")).First))}");
                }
                continue;
            }
            walk(top2, top2.Name);
        }
        var list = @out.Entries.ToList();
        list.Sort((DartMapEntry<string, (long, long)> a, DartMapEntry<string, (long, long)> b) => D.Compare((((long, long))(object)b.Value).Item1, (((long, long))(object)a.Value).Item1));
        long total = list.Fold(0L, (long t, DartMapEntry<string, (long, long)> e) => t + (((long, long))(object)e.Value).Item1);
        long far = list.Fold(0L, (long t, DartMapEntry<string, (long, long)> e) => t + (((long, long))(object)e.Value).Item2);
        var top = list.Take(10L).Map((System.Func<DartMapEntry<string, (long, long)>, string>)((DartMapEntry<string, (long, long)> e) => $"{((string)(object)e.Key)} {(((long, long))(object)e.Value).Item1}/{(((long, long))(object)e.Value).Item2}")).Join(", ");
        return $"{total} ({far} fuera de la cáscara): {top}";
    }

    // ── Dónde ──────────────────────────────────────────────────────────
    public double _ground(Vector3 d)
    {
        return C._baseAtDir(d.Normalized());
    }

    public double _air(Vector3 p)
    {
        return _f.Air(p.X, p.Y, p.Z, _ground(p));
    }

    public bool _solid(Vector3 p)
    {
        return C._density(p) > 0L;
    }

    /// <summary>El piso bajo [p] (de la densidad), o null.</summary>
    public Vector3 _floorAt(Vector3 p)
    {
        var up = p.Normalized();
        if (_solid(p))
        {
            return null;
        }
        for (double s = 0.0; s < 30L; s += 0.1)
        {
            var q = p - (up * s);
            if (_solid(q))
            {
                return q + (up * 0.05);
            }
        }
        return null;
    }

    /// <summary>Lo que se camina en el plano desde [p] hacia [dir] hasta la roca.</summary>
    public double _run(Vector3 p, Vector3 dir, double most)
    {
        for (double s = 0.0; s < most; s += 0.5)
        {
            if (_solid(p + (dir * s)))
            {
                return s;
            }
        }
        return most;
    }

    /// <summary>Si la sección del punto [p] debería tener malla y no la tiene.</summary>
    public bool _meshMissing(Vector3 p)
    {
        double len = p.Length;
        (long Face, double U, double V) f = VoxelGrid.FaceUv(p / len);
        long chunk = VoxelGrid.ChunkAtUv(f.Face, f.U, f.V);
        long sec = VoxelGrid.SectionKey(chunk, VoxelGrid.SectionOfLayer(D.Floor(((len - C._radius) / VoxelGrid.Layer))));
        return !((C._secs[sec] is { } t20_ ? ((bool?)t20_.Built) : default(bool?)) ?? false);
    }

    /// <summary>
    /// v3: la sala más ancha de la red entre las 6 más cercanas (o, sin
    /// salas, el medio de las galerías), y el camino del vuelo por la
    /// galería más larga de esa región.
    /// </summary>
    public bool _findCavernV3(CaveWorldV3 w)
    {
        var me = C._me;
        (long, long, long) r = CaveWorldV3.RegionOf(me.X, me.Y, me.Z);
        DartList<(Vector3, CaveNetwork)> cand = new DartList<(Vector3, CaveNetwork)>();
        for (long da = -1; da <= 1; da++)
        {
            for (long db = -1; db <= 1; db++)
            {
                long a = r.Item2 + da;
                long b = r.Item3 + db;
                if (a < 0 || b < 0 || a >= CaveNetwork.Regions || b >= CaveNetwork.Regions)
                {
                    continue;
                }
                var net2 = w.Network(r.Item1, a, b);
                var rooms = net2.Pieces.Where((CavePiece p) => p.Kind == CavePieceKind.Room);
                foreach (var p in rooms.IsEmpty ? net2.Pieces.Where((CavePiece p2) => p2.Gallery is not null) : rooms)
                {
                    var g = p.Gallery;
                    ((double, double, double) C, double R)? sp = p.Sphere;
                    Vector3 q = (sp is not null) ? Vector3.Create(sp.Value.C.Item1, sp.Value.C.Item2, sp.Value.C.Item3) : ((System.Func<Vector3>)(() =>
                    {
                        (double, double, double) m = g.PointAt(0.0, g.MeanderAt(0.0), -1.0);
                        return Vector3.Create(m.Item1, m.Item2, m.Item3);
                    }))();
                    // Del techo hacia abajo hasta el aire.
                    var up = q.Normalized();
                    for (double s = 0.0; s < 20L && _solid(q); s += 0.5)
                    {
                        q = q - (up * 0.5);
                    }
                    if (!_solid(q))
                    {
                        cand.Add((q, net2));
                    }
                }
            }
        }
        if (cand.IsEmpty)
        {
            return false;
        }
        cand.Sort(((Vector3, CaveNetwork) x, (Vector3, CaveNetwork) y) => D.Compare(x.Item1.DistanceToSquared(me), y.Item1.DistanceToSquared(me)));
        double best = -1.0;
        CaveNetwork net = default;
        foreach (var it21_ in cand.Take(6L))
        {
            var p = it21_.Item1;
            var n = it21_.Item2;
            var (a1, a2) = CavernDecor.Axes(p.Normalized());
            for (long k = 0; k < 4; k++)
            {
                double ang = (k * System.Math.PI) / 4L;
                var dir = (a1 * System.Math.Cos(ang)) + (a2 * System.Math.Sin(ang));
                double w2 = _run(p, dir, 40.0) + _run(p, -dir, 40.0);
                if (w2 <= best)
                {
                    continue;
                }
                best = w2;
                double shift = (_run(p, dir, 40.0) - _run(p, -dir, 40.0)) / 2L;
                _center = p + (dir * shift);
                _across = dir;
                net = n;
            }
        }
        _width = best;
        _floor = _floorAt(_center);
        if (_floor is null)
        {
            return false;
        }
        // El vuelo: por los puntos en el aire de la galería más larga.
        CavePiece longest = default;
        foreach (var p in net.Pieces)
        {
            if (p.Gallery is null)
            {
                continue;
            }
            if ((longest is null) || p.Probes.Length > longest.Probes.Length)
            {
                longest = p;
            }
        }
        _flyPath = D.Build(new DartList<Vector3>(), l22_ =>
        {
            foreach ((double, double, double) q in (longest is { } t23_ ? t23_.Probes : default(DartList<(double, double, double)>)) ?? new DartList<(double, double, double)>())
            {
                l22_.Add(Vector3.Create(q.Item1, q.Item2, q.Item3));
            }
        });
        double roof = 0.0;
        for (double s = 0.0; s < 30L; s += 0.2)
        {
            if (_solid(_center + (_center.Normalized() * s)))
            {
                roof = s;
                break;
            }
        }
        double height = _center.Length - _floor.Length;
        _lines.Add(($"bien   Caverna v3: {D.ToStringAsFixed(best, 0L)} u de ancho, " + $"{D.ToStringAsFixed((height + roof), 0L)} u de alto, a " + $"{D.ToStringAsFixed((_ground(_center) - _floor.Length), 0L)} u bajo el " + $"suelo, a {D.ToStringAsFixed(_center.DistanceTo(me), 0L)} u"));
        return true;
    }

    public bool _findCavern()
    {
        var w = _v3;
        if (w is not null)
        {
            return _findCavernV3(w);
        }
        var me = C._me;
        var up = me.Normalized();
        var (e1, e2) = CavernDecor.Axes(up);
        DartList<Vector3> cand = new DartList<Vector3>();
        for (long a = -24; a <= 24; a++)
        {
            for (long b = -24; b <= 24; b++)
            {
                var d = ((up * C._radius) + (e1 * (a * 5.0)) + (e2 * (b * 5.0))).Normalized();
                double g = _ground(d);
                for (double depth = 24.0; depth <= 66L; depth += 4L)
                {
                    var p = d * (g - depth);
                    if (_air(p) >= 5.9)
                    {
                        cand.Add(p);
                    }
                }
            }
        }
        if (cand.IsEmpty)
        {
            return false;
        }
        // La más ancha de las 60 más cercanas.
        cand.Sort((Vector3 x, Vector3 y) => D.Compare(x.DistanceToSquared(me), y.DistanceToSquared(me)));
        double best = -1.0;
        foreach (var p in cand.Take(60L))
        {
            var u = p.Normalized();
            var (a1, a2) = CavernDecor.Axes(u);
            for (long k = 0; k < 4; k++)
            {
                double ang = (k * System.Math.PI) / 4L;
                var dir = (a1 * System.Math.Cos(ang)) + (a2 * System.Math.Sin(ang));
                double w2 = _run(p, dir, 40.0) + _run(p, -dir, 40.0);
                if (w2 <= best)
                {
                    continue;
                }
                best = w2;
                // El medio de la corrida.
                double shift = (_run(p, dir, 40.0) - _run(p, -dir, 40.0)) / 2L;
                _center = p + (dir * shift);
                _across = dir;
            }
        }
        _width = best;
        _floor = _floorAt(_center);
        if (_floor is null)
        {
            return false;
        }
        // El vuelo en v2: 200 u en recta por la caverna, 1 u sobre el piso.
        var mid = _floor + (_floor.Normalized() * 1.0);
        _flyPath = D.Build(new DartList<Vector3>(), l24_ =>
        {
            for (long s = -100; s <= 100; s++)
            {
                l24_.Add(mid + (_across * (double)s));
            }
        });
        double height = _center.Length - _floor.Length;
        double roof = 0.0;
        for (double s = 0.0; s < 30L; s += 0.2)
        {
            if (_solid(_center + (_center.Normalized() * s)))
            {
                roof = s;
                break;
            }
        }
        _lines.Add(($"bien   Caverna: {D.ToStringAsFixed(best, 0L)} u de ancho, " + $"{D.ToStringAsFixed((height + roof), 0L)} u de alto, a " + $"{D.ToStringAsFixed((_ground(_center) - _floor.Length), 0L)} u bajo el " + $"suelo, a {D.ToStringAsFixed(_center.DistanceTo(me), 0L)} u"));
        return true;
    }

    public void _planShots()
    {
        var center = _center;
        var floor = _floor;
        var across = _across;
        var up = center.Normalized();
        // 1. La caverna a lo largo: el viajero a 12 u del medio (se ve la
        // escala) y la cámara 5 u detrás y 3,5 u arriba, mirando hacia el
        // medio (la neblina de la cueva cierra a ~20 u, `cuevas_v2.md` §5).
        var standA = _floorAt(center - (across * 12.0)) ?? floor;
        _plan.Add((Eye: standA - (across * 5.0) + (up * 3.5), Lamp: standA + (up * 1.3), Look: standA + (across * 10.0) + (up * 0.5), Name: "caverna_queso", Stand: standA));
        // 1b. El techo y los pilares: desde el piso, mirando hacia arriba y
        // a lo ancho (revisión del 2026-12-13: que se lean).
        var standB = _floorAt(center) ?? floor;
        _plan.Add((Eye: standB - (across * 6.0) + (up * 1.8), Lamp: standB + (up * 1.3), Look: standB + (across * 6.0) + (up * 9.0), Name: "caverna_techo", Stand: standB));
        // 2. Un túnel espagueti: hueco del espagueti, macizo el queso, a menos
        // de 80 u; mirando a lo largo del túnel.
        var (e1, e2) = CavernDecor.Axes(up);
        Vector3 tube = default;
        Vector3 axis = default;
        double bestD = DartDouble.Infinity;
        double[] raw = new double[CaveField.Raw];
        for (long a = -16; a <= 16 && (tube is null); a++)
        {
            for (long b = -16; b <= 16; b++)
            {
                var d = (center + (e1 * (a * 5.0)) + (e2 * (b * 5.0))).Normalized();
                double g = _ground(d);
                for (double depth = 22.0; depth <= 60L; depth += 2L)
                {
                    var p = d * (g - depth);
                    _f.Sample(p.X, p.Y, p.Z, raw, 0L);
                    double sa = raw[2];
                    double sb = raw[3];
                    double spag = (CaveField.SpaghettiWidth - System.Math.Sqrt(sa * sa + sb * sb)) * 14L;
                    double cheese = (raw[0] - CaveField.CheeseCut) * 20L;
                    if (spag < 1.2 || cheese > (-3L))
                    {
                        continue;
                    }
                    if (_solid(p))
                    {
                        continue;
                    }
                    // Que no sea un túnel de una red de gusanos (`picar.md` §16):
                    // esos tienen sus anillos.
                    if (_inNetwork(p))
                    {
                        continue;
                    }
                    double dist = p.DistanceTo(center);
                    if (dist >= bestD)
                    {
                        continue;
                    }
                    // El eje: perpendicular a los gradientes de los dos ruidos.
                    Vector3 grad(long k)
                    {
                        const double e = 0.3;
                        double[] o = new double[CaveField.Raw];
                        double at(Vector3 q)
                        {
                            _f.Sample(q.X, q.Y, q.Z, o, 0L);
                            return o[k];
                        }
                        return Vector3.Create(at(p + Vector3.Create(e, 0.0, 0.0)) - at(p - Vector3.Create(e, 0.0, 0.0)), at(p + Vector3.Create(0.0, e, 0.0)) - at(p - Vector3.Create(0.0, e, 0.0)), at(p + Vector3.Create(0.0, 0.0, e)) - at(p - Vector3.Create(0.0, 0.0, e)));
                    }
                    var ax = grad(2L).Cross(grad(3L));
                    if (ax.Length2 < 1e-12)
                    {
                        continue;
                    }
                    ax.Normalize();
                    if (_run(p, ax, 10.0) < 8L || _run(p, -ax, 4.0) < 3L)
                    {
                        continue;
                    }
                    bestD = dist;
                    tube = p;
                    axis = ax;
                }
            }
        }
        if (tube is not null)
        {
            var standB2 = _floorAt(tube) ?? tube;
            _plan.Add((Eye: tube - (axis * 2.5), Lamp: tube - (axis * 1.5), Look: tube + (axis * 8.0), Name: "espagueti_ancho", Stand: standB2));
            _lines.Add($"bien   Túnel espagueti a {D.ToStringAsFixed(bestD, 0L)} u de la caverna");
            // La cámara de 3.ª de verdad (sin la fija de las fotos), mirando
            // arriba y de costado: no se tiene que ver el cielo ni el afuera a
            // través del techo (`cuevas_v2.md` §7).
            _plan.Add((Eye: tube, Lamp: tube + (up * 0.5), Look: tube + (axis * 8.0), Name: "tunel_3a_arriba", Stand: standB2));
            _freeCam.Add(_plan.Length - 1);
        }
        else
        {
            _lines.Add("ojo    Sin túnel espagueti despejado cerca");
        }
        // 3. Una mena en la pared de la caverna, a la altura del viajero:
        // rayos desde 1,2 u sobre el piso hasta la roca; la pared con más
        // vértices de mena (cristal 5, cobre 2, hierro 1) en 1,2 × 1,2 u.
        var low = floor + (up * 1.2);
        (Vector3 At, Vector3 Dir, DigMaterial M, long N)? ore = default;
        for (long k = 0; k < 96; k++)
        {
            double ang = (k * System.Math.PI * 2L) / 96L;
            foreach (double tilt in DartList<double>.Of(new double[] { -0.15, 0.0, 0.15 }))
            {
                var dir = ((e1 * System.Math.Cos(ang)) + (e2 * System.Math.Sin(ang)) + (up * tilt));
                dir.Normalize();
                double s = _run(low, dir, 40.0);
                if (s < 3.5)
                {
                    continue;
                }
                var wall = low + (dir * (s - 0.05));
                var (w1, w2) = CavernDecor.Axes(dir);
                long n = 0;
                DigMaterial m = default;
                for (long i = -4; i <= 4; i++)
                {
                    for (long j = -4; j <= 4; j++)
                    {
                        var q = wall + (w1 * (i * 0.15)) + (w2 * (j * 0.15));
                        var mm = C._materialAtPoint(q + (dir * 0.1));
                        if (!DigOres.WallSpeck(q.X, q.Y, q.Z))
                        {
                            continue;
                        }
                        long w3 = ((long)(mm switch
                        {
                            var c25_ when c25_ == DigMaterial.Crystal => 5L,
                            var c26_ when c26_ == DigMaterial.Copper => 2L,
                            var c27_ when c27_ == DigMaterial.Iron => 1L,
                            _ => 0L,
                        }));
                        if (w3 == 0)
                        {
                            continue;
                        }
                        n += w3;
                        m = mm;
                    }
                }
                if ((n == 0) || ((ore is not null) && n <= ore.Value.N))
                {
                    continue;
                }
                ore = (At: wall, Dir: dir, M: m, N: n);
            }
        }
        if (ore is not null)
        {
            // El viajero a 1,2 u de la pared (la cámara enfoca en él) y la
            // cámara detrás, un poco más alta.
            var flat = (ore.Value.Dir - (up * ore.Value.Dir.Dot(up)));
            flat.Normalize();
            var stand = _floorAt(ore.Value.At - (flat * 1.2)) ?? floor;
            var eye = ore.Value.At - (flat * 3.4) + (up * 0.5);
            _plan.Add((Eye: eye, Lamp: stand + (up * 1.3) - (flat * 0.3), Look: ore.Value.At, Name: "mena_pared", Stand: stand));
            _lines.Add($"bien   Mena en la pared: {ore.Value.M.EnumName} (puntaje {ore.Value.N})");
        }
        else
        {
            _lines.Add("ojo    Ninguna mena a la vista en la pared de la caverna");
        }
        // 4. Una boca con bajada, desde afuera: de las redes cargadas o, si no
        // hay, de las regiones de alrededor (es la misma cuenta que hace el
        // isolate).
        DigCave best = default;
        double bd = DartDouble.Infinity;
        (long Face, double U, double V) f = VoxelGrid.FaceUv(C._me.Normalized());
        long ra = D.Floor((((f.U + 1L) / 2L) * DigCaves.Regions));
        long rb = D.Floor((((f.V + 1L) / 2L) * DigCaves.Regions));
        double sea = C._radius;
        double wet(Vector3 d)
        {
            (long Face, double U, double V) q = VoxelGrid.FaceUv(d);
            (Biome Biome, LinearColor Color, double Radius, bool Wet) g = C._b.At(q.Face, q.U, q.V);
            return g.Wet ? sea : g.Radius;
        }
        var around = D.Build(new DartList<DigCave>(), l29_ =>
        {
            l29_.AddAll(C._caves.Values);
            for (long da = -2; da <= 2; da++)
            {
                for (long db = -2; db <= 2; db++)
                {
                    l29_.Add(DigCaves.CaveOf(C._seed ?? 0, (f.Face, ra + da, rb + db), wet, sea, @field: _f));
                }
            }
        });
        foreach (var cave in around)
        {
            if ((cave is null) || cave.Descents.IsEmpty || cave.Entrances.IsEmpty)
            {
                continue;
            }
            double d = ((Vector3)(object)cave.Entrances.First).DistanceTo(C._me);
            if (d < bd)
            {
                bd = d;
                best = cave;
            }
        }
        if (best is not null)
        {
            var e = ((Vector3)(object)best.Entrances.First);
            var u = e.Normalized();
            var inward = (best.Chamber - e);
            inward.Sub(u * (best.Chamber - e).Dot(u));
            inward.Normalize();
            var sideDir = u.Cross(inward);
            sideDir.Normalize();
            var spot = (e - (inward * 7.0) + (sideDir * 1.5)).Normalized();
            var eye = spot * (C.SurfaceAt(spot) + 2.6);
            _plan.Add((Eye: eye, Lamp: (Vector3)(null), Look: e - (u * 0.3), Name: "entrada", Stand: spot * C.SurfaceAt(spot)));
            _lines.Add(($"bien   Boca con bajada a {D.ToStringAsFixed(bd, 0L)} u " + $"(la bajada llega a {D.ToStringAsFixed((_ground(((Vector3)(object)best.Descents.First)) - ((Vector3)(object)best.Descents.First).Length), 0L)} u)"));
        }
        else
        {
            _lines.Add("ojo    Ninguna boca con bajada cargada");
        }
        var w = _v3;
        if (w is not null)
        {
            _planMouthV3(w);
            return;
        }
        _planV21(around);
        _planExits(around);
    }

    /// <summary>
    /// v3: la boca más cercana (§5.2) desde afuera y su bajada desde
    /// adentro, mirando a la salida.
    /// </summary>
    public void _planMouthV3(CaveWorldV3 w)
    {
        var me = C._me;
        var m = w.NearestMouth(me.X, me.Y, me.Z);
        if (m is null)
        {
            _lines.Add("ojo    Ninguna boca v3 en las 9 regiones de alrededor");
            return;
        }
        var u = m.Normalized();
        // La bajada: la pieza cuyo eje pasa más cerca del sitio.
        (long, long, long) r = CaveWorldV3.RegionOf(m.X, m.Y, m.Z);
        CavePiece ramp = default;
        double bd = DartDouble.Infinity;
        foreach (var p in w.Network(r.Item1, r.Item2, r.Item3).Pieces)
        {
            if (p.Kind != CavePieceKind.Ramp)
            {
                continue;
            }
            double d = p.BoundDistance(m.X, m.Y, m.Z);
            double e = Vector3.Create(p.B.Item1, p.B.Item2, p.B.Item3).DistanceTo(m);
            if (d + e < bd)
            {
                bd = d + e;
                ramp = p;
            }
        }
        if (ramp is null)
        {
            return;
        }
        var a = Vector3.Create(ramp.A.Item1, ramp.A.Item2, ramp.A.Item3);
        var b = Vector3.Create(ramp.B.Item1, ramp.B.Item2, ramp.B.Item3);
        var dir = (b - a);
        dir.Normalize();
        var flat = (dir - (u * dir.Dot(u)));
        flat.Normalize();
        // Afuera: 9 u delante de la salida, 2,6 u sobre el suelo, mirando a
        // la boca.
        var exit = b - (dir * CaveRamp.Overshoot);
        var spot = (exit + (flat * 9.0)).Normalized();
        _plan.Add((Eye: spot * (C.SurfaceAt(spot) + 2.6), Lamp: (Vector3)(null), Look: exit - (u * 1.5), Name: "boca_v3", Stand: spot * C.SurfaceAt(spot)));
        // Por la superficie, ida y vuelta delante de la boca (la meta de
        // §6: p99 ≤ 27 ms).
        _surfWalks.Add((spot * C.SurfaceAt(spot), D.Also(u.Cross(flat), o30_ => { o30_.Normalize(); })));
        // Adentro: a media bajada, mirando hacia la luz.
        var midP = a + ((b - a) * 0.45);
        var stand = _floorAt(midP) ?? midP;
        _plan.Add((Eye: stand - (dir * 3.0) + (u * 1.6), Lamp: stand + (u * 1.3), Look: stand + (dir * 8.0), Name: "bajada_v3", Stand: stand));
        _lines.Add(($"bien   Boca v3 a {D.ToStringAsFixed(m.DistanceTo(me * (C._radius / me.Length)), 0L)} u, " + $"bajada de {D.ToStringAsFixed((b - a).Length, 0L)} u"));
    }

    public void _planExits(DartList<DigCave> around)
    {
        if (_onlyExits)
        {
            _plan.Clear();
            _birdAt.Clear();
            _freeCam.Clear();
        }
        var me = C._me;
        // Si de [a] a [b] hay aire (salvo el último metro).
        bool clear(Vector3 a, Vector3 b2, double skip = 1.0)
        {
            double d = b2.DistanceTo(a);
            for (double s = 0.5; s < d - skip; s += 0.5)
            {
                if (_solid(a + ((b2 - a) * (s / d))))
                {
                    return false;
                }
            }
            return true;
        }
        // Un punto en el aire cerca de [at] (a [from]–[to] u, a los lados y
        // un poco abajo), para mirar algo desde la cueva.
        Vector3 airNear(Vector3 at, double from, double to)
        {
            var up = at.Normalized();
            var (e1, e2) = CavernDecor.Axes(up);
            for (double d = from; d <= to; d += 1L)
            {
                for (long k = 0; k < 12; k++)
                {
                    double a = (k * System.Math.PI) / 6L;
                    foreach (double h in DartList<double>.Unmodifiable(new double[] { -1.5, 0.0, -3.0, 1.5 }))
                    {
                        var p = at + (((e1 * System.Math.Cos(a)) + (e2 * System.Math.Sin(a))) * d) + (up * h);
                        if ((!_solid(p)) && (!_solid(p - (up * 0.5))) && (!_solid(p + (up * 0.5))))
                        {
                            return p;
                        }
                    }
                }
            }
            return null;
        }
        // 1. El arco: de los puentes más cercanos, el primero que se ve de
        // costado desde 15–20 u por aire (dentro de la caverna que cruza).
        var bridges = D.Build(new DartList<DigOp>(), l31_ =>
        {
            foreach (var cave in around)
            {
                foreach (var o in (cave is { } t32_ ? t32_.Ops : default(DartList<DigOp>)) ?? new DartList<DigOp>())
                {
                    if ((o.Kind == DigOpKind.Add) && (o.Amount == DigCaves.BridgeAmount))
                    {
                        l31_.Add(o);
                    }
                }
            }
        });
        bridges.Sort((DigOp x, DigOp y) => D.Compare(x.Center.DistanceTo(me), y.Center.DistanceTo(me)));
        DigOp b = default;
        Vector3 eyeB = default;
        double bd = 0.0;
        foreach (var cand in bridges.Take(40L))
        {
            var up = cand.Center.Normalized();
            var (e1, e2) = CavernDecor.Axes(up);
            var target = cand.Center + (up * (cand.Radius * 0.3));
            foreach (double d in DartList<double>.Unmodifiable(new double[] { 18.0, 16.0, 20.0, 15.0 }))
            {
                for (long k = 0; k < 16; k++)
                {
                    double a = (k * System.Math.PI) / 8L;
                    foreach (double h in DartList<double>.Unmodifiable(new double[] { -1.0, -3.0, 1.0 }))
                    {
                        var p = cand.Center + (((e1 * System.Math.Cos(a)) + (e2 * System.Math.Sin(a))) * d) + (up * h);
                        if (_solid(p) || _solid(p - (up * 0.6)) || _solid(p + (up * 0.6)))
                        {
                            continue;
                        }
                        if (clear(p, target, cand.Radius + 1L))
                        {
                            b = cand;
                            eyeB = p;
                            bd = cand.Center.DistanceTo(me);
                            goto searchBreak;
                        }
                    }
                }
            }
            searchContinue: ;
        }
        searchBreak: ;
        if ((b is not null) && (eyeB is not null))
        {
            var up = b.Center.Normalized();
            _plan.Add((Eye: eyeB, Lamp: b.Center + (up * (b.Radius + 1.5)), Look: b.Center + (up * (b.Radius * 0.3)), Name: "salida_arco_de_roca", Stand: _floorAt(eyeB) ?? eyeB));
            _lines.Add($"bien   Puente de roca a {D.ToStringAsFixed(bd, 0L)} u");
        }
        else
        {
            _lines.Add("ojo    Ningún puente de roca con aire al lado");
        }
        // 2. La rampa de un pozo (red sin boca), desde el piso del pozo.
        DigCave shaftCave = default;
        double sd = DartDouble.Infinity;
        foreach (var cave in around)
        {
            if ((cave is null) || cave.Entrances.IsNotEmpty || cave.Shafts.IsEmpty)
            {
                continue;
            }
            double d = (((Vector3 Foot, double Radius, Vector3 Top))(object)cave.Shafts.First).Foot.DistanceTo(me);
            if (d < sd)
            {
                sd = d;
                shaftCave = cave;
            }
        }
        if (shaftCave is not null)
        {
            (Vector3 Foot, double Radius, Vector3 Top) s = (((Vector3 Foot, double Radius, Vector3 Top))(object)shaftCave.Shafts.First);
            var up = s.Top.Normalized();
            var foot = _floorAt(s.Foot + (up * 1.5)) ?? s.Foot;
            // Una esfera de la rampa a media altura, vista desde el eje del pozo
            // un poco más arriba: la cornisa que da vueltas.
            var ramp = D.Build(new DartList<DigOp>(), l33_ =>
            {
                foreach (var o in shaftCave.Ops)
                {
                    if ((o.Kind == DigOpKind.Carve) && (o.Radius == DigCaves.RampRadius))
                    {
                        l33_.Add(o);
                    }
                }
            });
            if (ramp.IsNotEmpty)
            {
                var m = ramp[D.DivInt(ramp.Length, 2)].Center;
                var axis = up * m.Dot(up);
                var toward = (m - axis);
                toward.Normalize();
                var eye = axis - (toward * (s.Radius * 0.5)) + (up * 2.0);
                _plan.Add((Eye: eye, Lamp: (eye + m) * 0.5, Look: m - (up * 0.6), Name: "salida_rampa_del_pozo", Stand: foot));
            }
            _plan.Add((Eye: foot + (up * 1.2), Lamp: foot + (up * 3.0), Look: s.Top - (up * 2.0), Name: "salida_rampa_del_pozo_arriba", Stand: foot));
            _lines.Add($"bien   Pozo con rampa a {D.ToStringAsFixed(sd, 0L)} u");
        }
        else
        {
            _lines.Add("ojo    Ninguna red sin boca cerca");
        }
        // 3. La rampa de una entrada de ruido, desde arriba del hoyo.
        DigOp rim = default;
        double rd = DartDouble.Infinity;
        foreach (var cave in around)
        {
            foreach (var o in (cave is { } t34_ ? t34_.Ops : default(DartList<DigOp>)) ?? new DartList<DigOp>())
            {
                if ((o.Kind != DigOpKind.Carve) || (o.Radius != DigCaves.RampRadius) || (o.Amount != DigCaves.Passage))
                {
                    continue;
                }
                double d = o.Center.DistanceTo(me);
                if (d < rd)
                {
                    rd = d;
                    rim = o;
                }
            }
        }
        if (rim is not null)
        {
            var up = rim.Center.Normalized();
            // La boca de la entrada más cercana a la rampa.
            var hole = rim.Center;
            double hd = DartDouble.Infinity;
            foreach (var cave in around)
            {
                foreach (var o in (cave is { } t35_ ? t35_.Openings : default(DartList<Vector3>)) ?? new DartList<Vector3>())
                {
                    double d = o.DistanceTo(rim.Center);
                    if (d < hd)
                    {
                        hd = d;
                        hole = o;
                    }
                }
            }
            var hu = hole.Normalized();
            var (e1, _) = CavernDecor.Axes(hu);
            var top = hu * _ground(hu);
            var side = (up - (hu * up.Dot(hu)));
            side.Normalize();
            Vector3 away = (side.Length2 > 0.5) ? side : e1;
            // El viajero de pie en el suelo (no en el hoyo ni en la rampa): a
            // 16 u y, para ver si la boca aparece de golpe, a 60, 85, 90, 95 y
            // 100 u (los trozos de la entrada se arman a menos de 90 u; más
            // lejos la pinta el terreno, §13.7.1).
            Vector3 onGround(double dist)
            {
                var best = top - (away * dist);
                for (long k = 0; k < 8; k++)
                {
                    double a = (k * System.Math.PI) / 4L;
                    var (f1, f2) = CavernDecor.Axes(hu);
                    var dir = (f1 * System.Math.Cos(a)) + (f2 * System.Math.Sin(a));
                    var q = top + (dir * dist);
                    var g = q.Normalized() * _ground(q);
                    if (!_solid(g - (g.Normalized() * 0.6)))
                    {
                        continue;
                    }
                    if (_solid(g + (g.Normalized() * 1.0)))
                    {
                        continue;
                    }
                    return g;
                }
                return best.Normalized() * _ground(best);
            }
            // La ladera de la entrada desde lejos y de arriba: la foto de la
            // etapa 1 de `cuevas_v3.md` (con ALAS_GEOLOGIA=1, los estratos).
            foreach (var it36_ in DartList<(string, double, double)>.Unmodifiable(new (string, double, double)[]
            {
                ("geologia_ladera_cerca", 14.0, 30.0),
                ("geologia_ladera_lejos", 40.0, 80.0),
            }))
            {
                var name = it36_.Item1;
                double up2 = it36_.Item2;
                double back = it36_.Item3;
                var st = onGround(back);
                _plan.Add((Eye: st + (st.Normalized() * up2), Lamp: (Vector3)(null), Look: top, Name: name, Stand: st));
            }
            foreach (double dist in DartList<double>.Unmodifiable(new double[] { 16.0, 60.0, 85.0, 90.0, 95.0, 100.0 }))
            {
                var st = onGround(dist);
                var su = st.Normalized();
                var toward = (top - st);
                toward.Normalize();
                _plan.Add((Eye: st + (su * ((dist == 16) ? 6.0 : 18.0)) - (toward * 3.0), Lamp: (Vector3)(null), Look: top - (hu * 3.0), Name: (dist == 16) ? "salida_rampa_entrada_arriba" : $"salida_boca_desde_{D.Round(dist)}", Stand: st));
            }
            var eyeR = airNear(rim.Center, 2.0, 6.0);
            if (eyeR is not null)
            {
                _plan.Add((Eye: eyeR, Lamp: eyeR, Look: rim.Center + (up * 1.0), Name: "salida_rampa_entrada_adentro", Stand: _floorAt(eyeR) ?? eyeR));
            }
            _lines.Add($"bien   Rampa de entrada a {D.ToStringAsFixed(rd, 0L)} u");
        }
        else
        {
            _lines.Add("ojo    Ninguna rampa de entrada cerca");
        }
    }

    /// <summary>
    /// Las fotos de v2.1 (`cuevas_v2.md` §12): la caverna en primera y en
    /// tercera persona con el ave, una vista amplia del queso, una boca
    /// grande desde afuera y un barranco desde el aire.
    /// </summary>
    public void _planV21(DartList<DigCave> around)
    {
        var center = _center;
        var floor = _floor;
        var across = _across;
        var up = center.Normalized();
        var side = up.Cross(across);
        side.Normalize();
        // Primera persona: a la altura de los ojos (0,8 u: con 0,42 la cámara
        // quedaba dentro de la malla del piso, de celdas de 0,3 u), mirando a
        // lo ancho y un poco arriba; el viajero, medio paso detrás.
        var standP = _floorAt(center - (across * (_width * 0.3))) ?? floor;
        _plan.Add((Eye: standP + (up * 0.8), Lamp: standP + (up * 0.5) + (across * 0.3), Look: standP + (across * 12.0) + (up * 3.5), Name: "caverna_pilares_1a", Stand: _floorAt(standP - (across * 0.7)) ?? standP));
        // Tercera persona con el ave al lado.
        var standM = _floorAt(center - (across * (_width * 0.2))) ?? floor;
        var bird = (_floorAt(standM + (up * 0.6) + (side * 1.4) + (across * 0.8)) ?? _floorAt(standM + (up * 0.6) + (side * 1.0))) ?? (standM + (side * 1.0));
        _plan.Add((Eye: standM - (across * 5.0) - (side * 1.5) + (up * 3.2), Lamp: standM + (up * 1.3), Look: standM + (side * 0.5) + (up * 0.9), Name: "caverna_montura_3a", Stand: standM));
        _birdAt[_plan.Length - 1] = bird + (up * 0.05);
        // El queso de lejos (como la foto 01 de Minecraft): de lo alto de la
        // caverna, cerca de una pared, mirando a lo ancho y abajo.
        double roof = 0.0;
        for (double s = 0.0; s < 30L; s += 0.2)
        {
            if (_solid(center + (up * s)))
            {
                break;
            }
            roof = s;
        }
        var high = center - (across * (_width * 0.42)) + (up * (roof * 0.7));
        _plan.Add((Eye: high, Lamp: high, Look: center + (across * (_width * 0.3)) - (up * 4.0), Name: "queso_amplio", Stand: _floorAt(center) ?? floor));
        // La entrada (`cuevas_v2.md` §13.7) más abierta y el barranco más
        // cercano.
        var me = C._me;
        Vector3 mouth = default;
        long mouthOpen = 0;
        (double Depth, Vector3 From, Vector3 To, double Width)? ravine = default;
        foreach (var cave in around)
        {
            if (cave is null)
            {
                continue;
            }
            // La más abierta a menos de 500 u: cuántos puntos de una rejilla de
            // 1,5 u en su disco tienen hueco a 1 u bajo el suelo.
            foreach (var m in cave.Openings)
            {
                if (m.DistanceTo(me) > 500L)
                {
                    continue;
                }
                var u = m.Normalized();
                var (e1, e2) = CavernDecor.Axes(u);
                long open = 0;
                for (double x = -9.0; x <= 9L; x += 1.5)
                {
                    for (double y = -9.0; y <= 9L; y += 1.5)
                    {
                        var q = (m + (e1 * x) + (e2 * y)).Normalized();
                        if (_air(q * (C._baseAtDir(q) - 1L)) > 0L)
                        {
                            open++;
                        }
                    }
                }
                if (open > mouthOpen)
                {
                    mouth = m;
                    mouthOpen = open;
                }
            }
            foreach ((double Depth, Vector3 From, Vector3 To, double Width) r in cave.Ravines)
            {
                if ((ravine is null) || r.From.DistanceTo(me) < ravine.Value.From.DistanceTo(me))
                {
                    ravine = r;
                }
            }
        }
        if (mouth is not null)
        {
            var e = mouth;
            var u = e.Normalized();
            var (e1, _) = CavernDecor.Axes(u);
            // Casi encima, un poco de costado y alto (las copas no lo tapan),
            // mirando el hueco y hacia abajo.
            var spot = (e + (e1 * 12.0)).Normalized();
            var eye = e + (u * 24.0) + (e1 * 9.0);
            _surfWalks.Add((spot * C.SurfaceAt(spot), D.Also(u.Cross(e1), o37_ => { o37_.Normalize(); })));
            _plan.Add((Eye: eye, Lamp: (Vector3)(null), Look: e - (u * 5.0), Name: "boca_grande", Stand: spot * C.SurfaceAt(spot)));
            _lines.Add(($"bien   Entrada a {D.ToStringAsFixed(e.DistanceTo(me), 0L)} u: " + $"{mouthOpen} de 169 puntos abiertos (≈ " + $"{D.ToStringAsFixed((mouthOpen * 2.25), 0L)} u²)"));
        }
        else
        {
            _lines.Add("ojo    Ninguna entrada abierta cerca");
        }
        if (ravine is not null)
        {
            var mid = ((ravine.Value.From + ravine.Value.To) * 0.5).Normalized();
            // El suelo de arriba (surfaceAt en el medio da el fondo).
            double g = C._baseAtDir(mid);
            var along = (ravine.Value.To - ravine.Value.From);
            along.Normalize();
            var across2 = mid.Cross(along);
            across2.Normalize();
            // El viajero en el borde (así se arma lo de alrededor); la cámara
            // alta, de costado, mirando hacia el medio y abajo.
            var lip = ((mid * g) + (across2 * (ravine.Value.Width * 0.5 + 3L))).Normalized();
            _surfWalks.Add((lip * g, along.Clone()));
            // Casi encima, un poco de costado: el fondo tiene que verse.
            var eye = (mid * (g + 42L)) + (across2 * 14.0) - (along * 18.0);
            _plan.Add((Eye: eye, Lamp: (Vector3)(null), Look: mid * (g - ravine.Value.Depth * 0.8), Name: "barranco_aire", Stand: lip * C.SurfaceAt(lip)));
            _lines.Add(($"bien   Barranco a {D.ToStringAsFixed(ravine.Value.From.DistanceTo(me), 0L)} u: " + $"{D.ToStringAsFixed(ravine.Value.Width, 1L)} u de ancho, " + $"{D.ToStringAsFixed(ravine.Value.Depth, 0L)} u de hondo, " + $"{D.ToStringAsFixed(ravine.Value.From.DistanceTo(ravine.Value.To), 0L)} u de largo"));
        }
        else
        {
            _lines.Add("ojo    Ningún barranco cerca");
        }
        _planLake(center);
    }

    /// <summary>
    /// La foto del lago (parte 2, `cuevas_v2.md` §8): el punto de agua con
    /// más hueco encima a menos de 80 u de la caverna, mirado desde 2,5 u
    /// sobre el agua y 6 u atrás.
    /// </summary>
    public void _planLake(Vector3 center)
    {
        var up = center.Normalized();
        var (e1, e2) = CavernDecor.Axes(up);
        Vector3 best = default;
        double bestRoom = 0.0;
        for (long a = -40; a <= 40; a++)
        {
            for (long b = -40; b <= 40; b++)
            {
                var d = (center + (e1 * (a * 2.0)) + (e2 * (b * 2.0))).Normalized();
                double g = _ground(d);
                double l = _f.WaterLevel(d.X * g, d.Y * g, d.Z * g);
                if ((!double.IsFinite(l)) || l > g - CaveField.AquiferDry)
                {
                    continue;
                }
                var p = d * l;
                if (_solid(p))
                {
                    continue;
                }
                double room = 0.0;
                for (double s = 0.5; s < 12L; s += 0.5)
                {
                    if (_solid(p + (d * s)))
                    {
                        break;
                    }
                    room = s;
                }
                if (room > bestRoom)
                {
                    bestRoom = room;
                    best = p;
                }
            }
        }
        if ((best is null) || bestRoom < 3L)
        {
            _lines.Add("ojo    Ningún lago cerca de la caverna");
            return;
        }
        var u = best.Normalized();
        var (f1, _) = CavernDecor.Axes(u);
        // Atrás, donde haya hueco a 2,5 u sobre el agua.
        var eye = best + (u * 2.5);
        for (long k = 0; k < 8; k++)
        {
            var dir = (f1 * System.Math.Cos((k * System.Math.PI) / 4L)) + (u.Cross(f1) * System.Math.Sin((k * System.Math.PI) / 4L));
            var e = best + (u * 2.5) - (dir * 6.0);
            if (!_solid(e))
            {
                eye = e;
                break;
            }
        }
        _plan.Add((Eye: eye, Lamp: eye, Look: best, Name: "lago", Stand: _floorAt(eye) ?? best));
        _lines.Add(($"bien   Lago a {D.ToStringAsFixed(best.DistanceTo(C._me), 0L)} u " + $"de la caverna, {D.ToStringAsFixed(bestRoom, 1L)} u de hueco encima"));
    }

    /// <summary>Si [p] está en lo picado por una red de cuevas.</summary>
    public bool _inNetwork(Vector3 p)
    {
        (long Face, double U, double V) f = VoxelGrid.FaceUv(p.Normalized());
        foreach (var o in C._opsOf(VoxelGrid.ChunkAtUv(f.Face, f.U, f.V)))
        {
            if (o.Kind != DigOpKind.Carve)
            {
                continue;
            }
            if (o.Center.DistanceTo(p) < o.Radius + 1.0)
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>Cada cuadro lento (&gt; 33 ms), con lo que tardó cada parte.</summary>
    public void _slow(double dt)
    {
        _all.Add(dt);
        long shows = C.ShowCount - _seenShows;
        double showMs = (double)(C.ShowUs - _seenShowUs) / 1000;
        _seenShows = C.ShowCount;
        _seenShowUs = C.ShowUs;
        double ms = _all.LastMs;
        if (_phase != _slowPhase)
        {
            _slowPhase = _phase;
            _slowInPhase = 0L;
        }
        if (ms < 33L || _slowInPhase >= 15 || _phase < 2)
        {
            return;
        }
        _slowInPhase++;
        var laps = C.LastLaps.Entries.Where((DartMapEntry<string, long> e) => D.L(e.Value) > 1000).Map((System.Func<DartMapEntry<string, long>, string>)((DartMapEntry<string, long> e) => $"{((string)(object)e.Key)} {D.ToStringAsFixed(((double)D.L(e.Value) / 1000), 0L)}")).Join(", ");
        var game = D.Build(new DartList<string>(), l38_ =>
        {
            foreach (var e in C.Game.LastLaps.Entries)
            {
                if ((((string)(object)e.Key) == "#builds") ? D.R(e.Value) > 0L : ((!DartString.StartsWith(((string)(object)e.Key), "#")) && (D.R(e.Value) > 2L || (((string)(object)e.Key) == "tick"))))
                {
                    l38_.Add($"{((string)(object)e.Key)} {(D.ToStringAsFixed(D.R(e.Value), DartString.StartsWith(((string)(object)e.Key), "#") ? 0L : 1L))}");
                }
            }
        }).Join(", ");
        _slowLines.Add(($"ojo    Cuadro de {D.ToStringAsFixed(ms, 0L)} ms (fase {_phase}, " + $"{D.ToStringAsFixed((_clock - _at), 1L)} s)" + $"{(DartString.IsEmpty(laps) ? "" : $": picar {laps} ms")}" + $"{((shows > 0) ? $"; {shows} secciones mostradas {D.ToStringAsFixed(showMs, 0L)} ms" : "")}" + $" [juego: {game}]"));
    }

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
        long slow = _timings.Where((FrameTiming t) => ms(t.BuildDuration) > 33L).Length;
        long n = _timings.Length;
        _timings.Clear();
        return ($"       Hilos ({n} cuadros): peor build {D.ToStringAsFixed(build, 1L)} " + $"ms ({slow} sobre 33), peor raster {D.ToStringAsFixed(raster, 1L)} ms");
    }

    public void _next()
    {
        _phase++;
        _at = _clock;
    }

    /// <summary>Lleva al viajero a [to] (con los pies ahí).</summary>
    public void _carry(Vector3 to)
    {
        var want = to + (to.Normalized() * (TravelerBody.FeetBelowCenter + 0.05));
        C.Game.Carry(want - C.Game.LocalState.Rider.Position);
    }

    public void _put(Vector3 to)
    {
        var d = to.Normalized();
        var want = d * (C.SurfaceAt(d) + TravelerBody.FeetBelowCenter + 0.02);
        C.Game.Carry(want - C.Game.LocalState.Rider.Position);
    }

    public void _end()
    {
        string v = (_v3 is not null) ? "v3" : "v2";
        _write($"foto_{v}.txt", $"Foto de las cuevas {v}\n{_lines.Join("\n")}\n{_slowLines.Join("\n")}\n");
        _eye = _look = _lamp = null;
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
