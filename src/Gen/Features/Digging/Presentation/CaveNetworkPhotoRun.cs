// Traducido de features/digging/presentation/cave_network_photo_run.dart.
#nullable disable
namespace Worldloom.Features.Digging.Presentation;


/// <summary>
/// `--foto-cueva &lt;carpeta&gt;` con `ALAS_FOTO_RED=1` (`picar.md` §16): busca
/// la red de cuevas cercana más completa (boca, bifurcación y caverna
/// amplia; si no hay, viaja de a 150 u) y la fotografía:
/// `entrada_ladera` (desde afuera), `tunel`, `caverna_hongos` (solo con
/// la luz de los hongos y de la sala), `mena_pared`, `bifurcacion` y, si
/// tiene pozo, `pozo_rayo` (de día). En los túneles la cámara lleva la luz
/// de la antorcha, como el viajero. Como las otras pruebas: escribe cada
/// nombre en `estado.txt` para que un script de afuera saque la foto, «fin»
/// al final, y lo medido en `foto_red.txt`.
/// </summary>
public partial class NetworkPhotoRun
{
    /// <summary>Si se pidió esta prueba en vez de la de la caverna.</summary>
    public static readonly bool Wanted = DartPlatform.Environment["ALAS_FOTO_RED"] == "1";
    /// <summary>
    /// `ALAS_FOTO_LLUVIA=1` (con `WL_CLIMA=lluvia`, `clima.md` §10.11): solo
    /// la boca desde afuera y desde adentro del túnel, mirando la lluvia de
    /// afuera.
    /// </summary>
    public static readonly bool RainShots = DartPlatform.Environment["ALAS_FOTO_LLUVIA"] == "1";
    public readonly DigController C;
    public double _clock = 0.0;
    public double _at = 0.0;
    public long _phase = 0;
    public long _trips = 0;
    public long _shot = 0;
    public bool _hooked = false;
    public Vector3 _eye;
    public Vector3 _look;
    public Vector3 _lamp;
    public DigCave _cave;
    public readonly DartList<string> _lines = new DartList<string>();
    public readonly DartList<(Vector3 Above, Vector3 Eye, double Hour, Vector3 Lamp, Vector3 Look, string Name)> _plan = new DartList<(Vector3 Above, Vector3 Eye, double Hour, Vector3 Lamp, Vector3 Look, string Name)>();
    public readonly Frames _frames = new Frames("durante las fotos");
    public readonly DartList<FrameTiming> _timings = new DartList<FrameTiming>();
    /// <summary>
    /// Los cuadros de más de 33 ms (hasta 24) con en qué se fue el tiempo:
    /// las partes de picar, las cuevas puestas, las plantas de cueva, los
    /// trozos mostrados y las partes del juego.
    /// </summary>
    public readonly DartList<string> _slowLines = new DartList<string>();
    public long _seenSets = 0;
    public long _seenGlows = 0;
    public long _seenShows = 0;
    public long _seenShowUs = 0;

    public NetworkPhotoRun(DigController c)
    {
        this.C = c;
    }

    public string _dir
    {
        get => DigController.CavePhotoDir ?? DartDirectory.Current.Path;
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
                if (previous is { } t1_) t1_(dt2);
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
                C.Game.FollowOverride(eye, D.Also((look - eye), o2_ => { o2_.Normalize(); }), 1.0);
            };
            // La antorcha del viajero, en la cámara (en los túneles).
            C.Camp.LightHooks.Add((LocalLightPicker l) =>
            {
                var lamp = _lamp;
                if (lamp is null)
                {
                    return;
                }
                var o3_ = l.Ask(this);
                o3_.Position.SetFrom(lamp);
                o3_.Range = 6.0;
                o3_.Color.SetValues(1.0, 0.62, 0.3);
                o3_.Intensity = 4.5;
            });
        }
        double t = _clock - _at;
        if (_phase >= 2)
        {
            _frames.Add(dt);
            _slow();
        }
        switch (_phase)
        {
            case 0:
                if (_clock < 20L || C.Game.LocalState.Mounted || (C.Game.LocalState.Rider.Mode != MotionMode.Grounded))
                {
                    return;
                }
                C.Game.SetHour(11.0);
                _next();
                break;
            case 1:
                // Que las redes cercanas se armen (en otro hilo).
                if (t < 5L)
                {
                    return;
                }
                var cave = _pick();
                if (cave is null)
                {
                    if ((++_trips) > 25)
                    {
                        _lines.Add($"falla  Ninguna red completa en {_trips} viajes");
                        _end();
                        return;
                    }
                    _travel();
                    _at = _clock;
                    return;
                }
                _cave = cave;
                _describe(cave);
                _planShots(cave);
                _timings.Clear();
                _next();
                break;
            case 2:
                // Cada foto: el viajero arriba (para que se armen los trozos), la
                // cámara en su lugar, 7 s para mallar y fundir, la foto y 1,5 s.
                if (_shot >= _plan.Length)
                {
                    _lines.Add(_frames.Report());
                    _lines.Add(_threads());
                    _lines.AddAll(_slowLines);
                    _lines.Add(($"       Cuevas puestas {C.SetCavesCount} veces (la " + $"última, {D.ToStringAsFixed(((double)C.LastSetCavesUs / 1000), 1L)} ms); " + $"plantas de cueva {C.Camp.CaveGlowCount} veces (la última, " + $"{D.ToStringAsFixed(((double)C.Camp.LastCaveGlowUs / 1000), 1L)} ms)"));
                    _end();
                    return;
                }
                (Vector3 Above, Vector3 Eye, double Hour, Vector3 Lamp, Vector3 Look, string Name) s = _plan[_shot];
                if (t < 0.05)
                {
                    _put(s.Above);
                    C.Game.SetHour(s.Hour);
                    _eye = s.Eye;
                    _look = s.Look;
                    _lamp = s.Lamp;
                    return;
                }
                // La primera, más: la cámara pasa de 1.ª a 3.ª persona.
                double wait = (_shot == 0) ? 14.0 : 7.0;
                if (t > wait && t - dt <= wait)
                {
                    _lines.Add(($"       Luces locales en {s.Name}: " + $"{D.S((CampController.Live is { } t4_ ? t4_.LocalLightsLine : default(string)))}"));
                    _lines.Add(($"       {s.Name}: {D.ToStringAsFixed(D.R(C.Game.Fps.Value), 0L)} " + $"FPS · techos de lluvia {ShelterUniforms.TakeCost()}"));
                    _write("estado.txt", s.Name);
                }
                if (t > wait + 1.5)
                {
                    _shot++;
                    _at = _clock;
                }
                break;
        }
    }

    /// <summary>
    /// La red cargada más cercana con boca, bifurcación y una caverna de
    /// 4 u o más (en los primeros 15 viajes, también con pozo).
    /// </summary>
    public DigCave _pick()
    {
        var me = C._me;
        DigCave best = default;
        double bestD = DartDouble.Infinity;
        foreach (var cave in C._caves.Values)
        {
            if (cave is null)
            {
                continue;
            }
            if (cave.Entrances.IsEmpty || cave.Junctions.IsEmpty)
            {
                continue;
            }
            if (!cave.Halls.Any((DigOp h) => h.Radius >= 4L))
            {
                continue;
            }
            if (_trips < 15 && cave.Shafts.IsEmpty)
            {
                continue;
            }
            double d = cave.Chamber.DistanceTo(me);
            if (d >= bestD)
            {
                continue;
            }
            best = cave;
            bestD = d;
        }
        return best;
    }

    public void _describe(DigCave cave)
    {
        var tube = cave.Ops.Where((DigOp o) => (o.Kind == DigOpKind.Carve) && (!o.Flattened));
        _lines.Add(($"bien   Red {D.S(cave.Region)} tras {_trips} viajes: " + $"{cave.Ops.Length} esferas ({tube.Length} de túnel, ~" + $"{D.ToStringAsFixed((tube.Fold(0.0, (double s, DigOp o) => s + o.Radius * 0.75)), 0L)} " + $"u), {cave.Entrances.Length} bocas, {cave.Halls.Length} cavernas " + $"({cave.Halls.Map((System.Func<DigOp, string>)((DigOp h) => D.ToStringAsFixed(h.Radius, 1L))).Join(", ")} u), " + $"{cave.Junctions.Length} bifurcaciones, {cave.Shafts.Length} pozos, " + $"{cave.Links.Length} enlaces con las vecinas"));
    }

    public void _planShots(DigCave cave)
    {
        var ops = cave.Ops;
        Vector3 flat(Vector3 v, Vector3 up)
        {
            var u = up.Normalized();
            return v - (u * v.Dot(u));
        }
        long nearest(Vector3 p)
        {
            long k = 0;
            double best = DartDouble.Infinity;
            for (long i = 0; i < ops.Length; i++)
            {
                double d = ops[i].Center.DistanceToSquared(p);
                if (d < best)
                {
                    best = d;
                    k = i;
                }
            }
            return k;
        }
        Vector3 surface(Vector3 p)
        {
            var d = p.Normalized();
            return d * C.SurfaceAt(d);
        }
        // 1. La boca, desde afuera: 9 u ladera abajo, un poco de costado.
        {
            var e = ((Vector3)(object)cave.Entrances.First);
            long i = nearest(e);
            var up = e.Normalized();
            var inward = flat(ops[System.Math.Min(i + 6, ops.Length - 1)].Center - e, up);
            inward.Normalize();
            var side = up.Cross(inward);
            side.Normalize();
            var eyeAt = surface(e - (inward * 7.0) + (side * 1.5));
            var eye = eyeAt + (eyeAt.Normalized() * 2.6);
            double g = C.SurfaceAt(up);
            _lines.Add(("       Boca: la primera esfera asoma " + $"{D.ToStringAsFixed((e.Length + ops[i].Radius - g), 2L)} u sobre el " + $"suelo (radio {D.ToStringAsFixed(ops[i].Radius, 2L)}); la cámara a " + $"{D.ToStringAsFixed(eye.DistanceTo(e), 1L)} u, " + $"{D.ToStringAsFixed((eye.Length - e.Length), 1L)} u más arriba"));
            _plan.Add((Above: e - (inward * 6.0) - (side * 2.0), Eye: eye, Hour: 11.0, Lamp: (Vector3)(null), Look: e - (up * 0.3), Name: "entrada_ladera"));
        }
        // Lluvia (§10.11): desde adentro del túnel, a ~2 u de la boca, con
        // roca encima, mirando afuera.
        if (RainShots)
        {
            var e = ((Vector3)(object)cave.Entrances.First);
            long i = nearest(e);
            var up = e.Normalized();
            for (long k = i + 1; k < ops.Length; k++)
            {
                var o = ops[k];
                var eye = o.Center - (up * (o.Radius * 0.25));
                double roof = C.SurfaceAt(eye.Normalized()) - eye.Length;
                // Cerca de la boca: la caja de gotas mide 3,5 u de radio y se
                // apaga desde 2,5 u; más lejos no se vería la cortina de afuera.
                if (eye.DistanceTo(e) < 1.0 || roof < 0.7)
                {
                    continue;
                }
                var @out = flat(e - eye, up);
                @out.Normalize();
                _lines.Add(("       Lluvia: la cámara a " + $"{D.ToStringAsFixed(eye.DistanceTo(e), 1L)} u de la boca, con " + $"{D.ToStringAsFixed(roof, 1L)} u de roca encima"));
                _plan.Add((Above: surface(o.Center), Eye: eye, Hour: 11.0, Lamp: eye + (up * 0.25), Look: e + (@out * 2.0) - (up * 0.1), Name: "lluvia_tunel_boca"));
                break;
            }
            return;
        }
        bool farFromHalls(DigOp o, double gap)
        {
            return cave.Halls.Every((DigOp h) => h.Center.DistanceTo(o.Center) > h.Radius + o.Radius + gap);
        }
        bool tube(long i)
        {
            var o = ops[i];
            return (o.Kind == DigOpKind.Carve) && (!o.Flattened) && o.Radius > 1.0 && (!cave.Open.Contains(o));
        }
        // 2. Un túnel: un tramo de 12 esferas seguidas lejos de las cavernas
        // y de las bocas, mirando adelante con la vista despejada.
        bool tunnelDone = false;
        for (long i = 4; i < ops.Length - 10 && (!tunnelDone); i++)
        {
            bool ok = true;
            for (long k = i - 4; k <= i + 8 && ok; k++)
            {
                ok = tube(k) && farFromHalls(ops[k], 4.0) && ops[k].Center.DistanceTo(ops[k - 1].Center) < ops[k].Radius * 1.1;
            }
            if (!ok)
            {
                continue;
            }
            var o = ops[i];
            var up = o.Center.Normalized();
            var eye = o.Center - (up * (o.Radius * 0.2));
            var look = ops[i + 5].Center - (up * (o.Radius * 0.3));
            if (C.SurfaceAt(up) - o.Center.Length < 3L)
            {
                continue;
            }
            if (!_clear(eye, ops[i + 8].Center - (up * (o.Radius * 0.3))))
            {
                continue;
            }
            tunnelDone = true;
            _plan.Add((Above: surface(o.Center), Eye: eye, Hour: 11.0, Lamp: eye + (up * 0.25), Look: look, Name: "tunel"));
        }
        if (!tunnelDone)
        {
            _lines.Add("ojo    Sin un tramo de túnel despejado para la foto");
        }
        // 3. La caverna más amplia, mirando sus hongos desde el otro lado,
        // con su luz y la de la sala (sin antorcha).
        {
            var hall = cave.Halls.Reduce((DigOp a, DigOp b) => (a.Radius >= b.Radius) ? a : b);
            var up = hall.Center.Normalized();
            var glow = D.Build(new DartList<Vector3>(), l5_ =>
            {
                foreach (var p in CaveGlow.Plants(C.Ops.Natural))
                {
                    if ((p.Species == GlowSpecies.CaveMushroom.Index) && p.Base.DistanceTo(hall.Center) < hall.Radius + 0.5)
                    {
                        l5_.Add(p.Base);
                    }
                }
            });
            var toward = CavernDecor.Axes(up).Item1;
            if (glow.IsNotEmpty)
            {
                var mid = glow.Fold(new Vector3(default(Vector3.CtorZero)), (System.Func<Vector3, Vector3, Vector3>)((Vector3 s, Vector3 p) =>
                {
                    var o6_ = s;
                    o6_.Add(p);
                    return o6_;
                }));
                mid.Scale((double)1 / glow.Length);
                var f = flat(mid - hall.Center, up);
                if (f.Length2 > 1e-4)
                {
                    f.Normalize();
                    toward = f;
                }
            }
            const double k = 0.6;
            var floorAt = hall.Center - (toward * (k * hall.Radius)) - (up * hall.Drop(k * hall.Radius));
            if (!_clear(floorAt + (up * 1.8), hall.Center))
            {
                _lines.Add("ojo    La caverna no se ve despejada desde el borde");
            }
            _plan.Add((Above: surface(hall.Center), Eye: floorAt + (up * 1.8), Hour: 11.0, Lamp: (Vector3)(null), Look: hall.Center + (toward * (0.45 * hall.Radius)) - (up * (hall.Rise * 0.7)), Name: "caverna_hongos"));
            _lines.Add(($"       Caverna de la foto: {D.ToStringAsFixed(hall.Radius, 2L)} " + $"u de ancho y {D.ToStringAsFixed(hall.Rise, 2L)} de alto, " + $"{glow.Length} hongos"));
        }
        // 4. Una mena en la pared de un túnel: la pared con más puntos de mena
        // a la vista en 0,6 u alrededor.
        {
            (Vector3 At, Vector3 From, DigMaterial M, long N)? best = default;
            // En las cavernas y junto a ellas: piedra gris con la luz de la sala,
            // donde la mena contrasta (con la antorcha naranja, el cobre y el
            // hierro se pierden en la pared).
            for (long i = 0; i < ops.Length; i++)
            {
                var o = ops[i];
                if ((o.Kind != DigOpKind.Carve) || cave.Open.Contains(o))
                {
                    continue;
                }
                if (farFromHalls(o, 3.0))
                {
                    continue;
                }
                var up = o.Center.Normalized();
                var (e1, e2) = CavernDecor.Axes(up);
                for (long a = 0; a < 12; a++)
                {
                    var dir = (e1 * System.Math.Cos((a * System.Math.PI) / 6L)) + (e2 * System.Math.Sin((a * System.Math.PI) / 6L));
                    var wall = _wall(o.Center, dir, o.Radius * 2L);
                    if (wall is null)
                    {
                        continue;
                    }
                    long n = 0;
                    long count = 0;
                    DigMaterial m = default;
                    var sum = new Vector3(default(Vector3.CtorZero));
                    var (s1, s2) = (D.Also(up.Cross(dir), o7_ => { o7_.Normalize(); }), up);
                    for (long x = -3; x <= 3; x++)
                    {
                        for (long y = -3; y <= 3; y++)
                        {
                            // Solo los puntos de mena que la malla pinta (§15.3).
                            var q = wall + (s1 * (x * 0.2)) + (s2 * (y * 0.2)) + (dir * 0.03);
                            if (!DigOres.WallSpeck(q.X, q.Y, q.Z))
                            {
                                continue;
                            }
                            var mm = C._materialAtPoint(q);
                            // El hierro (pardo oscuro) casi no se distingue con la
                            // antorcha: vale menos.
                            long w = ((long)(mm switch
                            {
                                var c8_ when c8_ == DigMaterial.Crystal => 5L,
                                var c9_ when c9_ == DigMaterial.Copper => 2L,
                                var c10_ when c10_ == DigMaterial.Iron => 1L,
                                _ => 0L,
                            }));
                            if (w == 0)
                            {
                                continue;
                            }
                            n += w;
                            m = mm;
                            sum.Add(q);
                            count++;
                        }
                    }
                    if ((n == 0) || ((best is not null) && n <= best.Value.N))
                    {
                        continue;
                    }
                    var at = sum / (double)count;
                    var eye = at + ((o.Center - at).Normalized() * 0.9) + (up * 0.15);
                    if (!_clear(eye, at + ((o.Center - at).Normalized() * 0.08)))
                    {
                        continue;
                    }
                    best = (At: at, From: o.Center, M: m, N: n);
                }
            }
            if (best is not null)
            {
                var up = best.Value.At.Normalized();
                var back = (best.Value.From - best.Value.At);
                back.Normalize();
                var eye = best.Value.At + (back * 0.9) + (up * 0.15);
                _plan.Add((Above: surface(best.Value.At), Eye: eye, Hour: 11.0, Lamp: eye + (up * 0.3), Look: best.Value.At, Name: "mena_pared"));
                _lines.Add(($"bien   Mena en la pared: {best.Value.M.EnumName} (puntaje " + $"{best.Value.N} en 1,2 × 1,2 u: cristal 5, cobre 2, hierro 1 por punto " + "pintado)"));
            }
            else
            {
                _lines.Add("falla  Ninguna mena a la vista en las paredes de la red");
            }
        }
        // 5. Una bifurcación, desde atrás por el túnel: las dos salidas a la
        // vista (despejadas).
        bool forkDone = false;
        // Por las esferas mismas (los túneles suben y bajan: el rumbo plano de
        // [j.main] se mete en la roca): la que sigue en el principal y la
        // primera del ramal (la que empieza en la bifurcación, más adelante en
        // la lista).
        foreach ((Vector3 At, Vector3 Branch, Vector3 Main) j in cave.Junctions)
        {
            var up = j.At.Normalized();
            long i = nearest(j.At);
            long b = -1;
            for (long k = i + 10; k < ops.Length; k++)
            {
                if (ops[k].Center.DistanceTo(j.At) < 0.5)
                {
                    b = k;
                    break;
                }
            }
            if (b < 0 || i < 6 || i + 4 >= ops.Length || b + 4 >= ops.Length)
            {
                continue;
            }
            double r = ops[i].Radius;
            var aWay = ops[i + 3].Center - (up * (r * 0.2));
            // El ramal dobla fuerte: se busca el más lejano de los dos a la vista.
            for (long n = 0; n < 16 && (!forkDone); n++)
            {
                long back = 5 - (D.DivInt(n, 4));
                long ahead = 4 - (D.Mod(n, 4));
                var bWay = ops[b + ahead].Center - (up * (r * 0.2));
                var e = ops[i - back].Center - (up * (r * 0.1));
                if ((!_seen(e, aWay)) || (!_seen(e, bWay)))
                {
                    continue;
                }
                forkDone = true;
                _plan.Add((Above: surface(e), Eye: e, Hour: 11.0, Lamp: e + (up * 0.25), Look: (aWay + bWay) * 0.5, Name: "bifurcacion"));
            }
            if (forkDone)
            {
                break;
            }
        }
        if (!forkDone)
        {
            _lines.Add("ojo    Ninguna bifurcación con las dos salidas a la vista");
        }
        // 6. El rayo de sol de un pozo: desde la sala, junto al pie del rayo,
        // mirando hacia arriba por el pozo hasta el hueco con cielo. Se prueban
        // varios lados y distancias y se queda la primera vista despejada.
        if (cave.Shafts.IsNotEmpty)
        {
            (Vector3 Foot, double Radius, Vector3 Top) s = (((Vector3 Foot, double Radius, Vector3 Top))(object)cave.Shafts.First);
            var up = s.Foot.Normalized();
            var (e1, e2) = CavernDecor.Axes(up);
            var hall = cave.Halls.Reduce((DigOp a, DigOp b) => (a.Center.DistanceTo(s.Foot) <= b.Center.DistanceTo(s.Foot)) ? a : b);
            bool done = false;
            foreach (double back in DartList<double>.Of(new double[] { 2.6, 2.0, 1.5, 3.2 }))
            {
                for (long k = 0; k < 8 && (!done); k++)
                {
                    double ang = (k * System.Math.PI) / 4L;
                    var dir = (e1 * System.Math.Cos(ang)) + (e2 * System.Math.Sin(ang));
                    var eye = s.Foot + (up * 1.4) + (dir * back);
                    var look = s.Foot + ((s.Top - s.Foot) * 0.55);
                    if (!_clear(eye, look))
                    {
                        continue;
                    }
                    done = true;
                    _plan.Add((Above: surface(hall.Center + (dir * (hall.Radius + 6L))), Eye: eye, Hour: 11.0, Lamp: (Vector3)(null), Look: look, Name: "pozo_rayo"));
                }
                if (done)
                {
                    break;
                }
            }
            if (!done)
            {
                _lines.Add("ojo    El pozo no se ve despejado desde la sala");
            }
        }
    }

    /// <summary>Si de [a] a [b] todo es aire (cada 0,1 u), sin mirar alrededor de [a].</summary>
    public bool _seen(Vector3 a, Vector3 b)
    {
        long n = System.Math.Max(2L, D.Ceil((a.DistanceTo(b) / 0.1)));
        for (long k = 0; k <= n; k++)
        {
            if (C._density(a + ((b - a) * ((double)k / n))) >= 0L)
            {
                return false;
            }
        }
        return true;
    }

    /// <summary>
    /// Si de [a] a [b] todo es aire (cada 0,1 u) y [a] está a 0,3 u de la
    /// roca.
    /// </summary>
    public bool _clear(Vector3 a, Vector3 b)
    {
        double d = a.DistanceTo(b);
        long n = System.Math.Max(2L, D.Ceil((d / 0.1)));
        for (long k = 0; k <= n; k++)
        {
            if (C._density(a + ((b - a) * ((double)k / n))) >= 0L)
            {
                return false;
            }
        }
        var (e1, e2) = CavernDecor.Axes(a.Normalized());
        foreach (var o in DartList<Vector3>.Of(new Vector3[] { e1, -e1, e2, -e2, a.Normalized(), -a.Normalized() }))
        {
            if (C._density(a + (o * 0.3)) >= 0L)
            {
                return false;
            }
        }
        return true;
    }

    /// <summary>
    /// La pared desde [from] hacia [dir]: donde la densidad pasa a roca, a
    /// menos de [reach] u.
    /// </summary>
    public Vector3 _wall(Vector3 from, Vector3 dir, double reach)
    {
        if (C._density(from) >= 0L)
        {
            return null;
        }
        for (double s = 0.1; s <= reach; s += 0.1)
        {
            var p = from + (dir * s);
            if (C._density(p) >= 0L)
            {
                return from + (dir * (s - 0.05));
            }
        }
        return null;
    }

    public void _slow()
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
        double ms = _frames.LastMs;
        if (ms < 33L || _slowLines.Length >= 24)
        {
            return;
        }
        var laps = C.LastLaps.Entries.Where((DartMapEntry<string, long> e) => D.L(e.Value) > 1000).Map((System.Func<DartMapEntry<string, long>, string>)((DartMapEntry<string, long> e) => $"{((string)(object)e.Key)} {D.ToStringAsFixed(((double)D.L(e.Value) / 1000), 0L)}")).Join(", ");
        var game = D.Build(new DartList<string>(), l12_ =>
        {
            foreach (var e in C.Game.LastLaps.Entries)
            {
                if ((((string)(object)e.Key) == "#builds") ? D.R(e.Value) > 0L : ((!DartString.StartsWith(((string)(object)e.Key), "#")) && (D.R(e.Value) > 2L || (((string)(object)e.Key) == "tick"))))
                {
                    l12_.Add($"{((string)(object)e.Key)} {(D.ToStringAsFixed(D.R(e.Value), DartString.StartsWith(((string)(object)e.Key), "#") ? 0L : 1L))}");
                }
            }
        }).Join(", ");
        string shot = (_shot < _plan.Length) ? _plan[_shot].Name : "-";
        _slowLines.Add(($"ojo    Cuadro de {D.ToStringAsFixed(ms, 0L)} ms ({shot}, " + $"{D.ToStringAsFixed((_clock - _at), 1L)} s)" + $"{(DartString.IsEmpty(laps) ? "" : $": picar {laps} ms")}" + $"{(setNow ? $"; cuevas puestas {D.ToStringAsFixed(((double)C.LastSetCavesUs / 1000), 0L)} ms" : "")}" + $"{(glowNow ? $"; plantas de cueva {D.ToStringAsFixed(((double)C.Camp.LastCaveGlowUs / 1000), 0L)} ms" : "")}" + $"{((shows > 0) ? $"; {shows} trozos mostrados {D.ToStringAsFixed(showMs, 0L)} ms" : "")}" + $" [juego: {game}]"));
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

    public void _travel()
    {
        var up = C._me.Normalized();
        var (e1, _) = CavernDecor.Axes(up);
        _put(((up * C._radius) + (e1 * 150.0)).Normalized());
    }

    public void _put(Vector3 to)
    {
        var d = to.Normalized();
        var want = d * (C.SurfaceAt(d) + TravelerBody.FeetBelowCenter + 0.02);
        C.Game.Carry(want - C.Game.LocalState.Rider.Position);
    }

    public void _end()
    {
        var head = $"Foto de la red de cuevas: {((_cave is null) ? "sin red" : $"red {D.S(_cave.Region)}")}";
        _write("foto_red.txt", $"{head}\n{_lines.Join("\n")}\n");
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
