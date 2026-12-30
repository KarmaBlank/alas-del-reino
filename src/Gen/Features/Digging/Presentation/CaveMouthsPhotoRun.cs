// Traducido de features/digging/presentation/cave_mouths_photo_run.dart.
#nullable disable
namespace Worldloom.Features.Digging.Presentation;


/// <summary>
/// `--foto-cueva &lt;carpeta&gt;` con `ALAS_FOTO_BOCAS=1` (`cuevas_v2.md` §13.10):
/// ¿se ven las bocas y los barrancos desde la superficie? Desde el
/// inicio, busca la boca de 90 u² o más más cercana a menos de 1,2 km (por el área abierta
/// a 1 u bajo el suelo) y el barranco más cercano, y saca cada uno desde
/// 200, 120, 60 y 30 u (la cámara alta, mirando abajo; el viajero en el
/// suelo bajo la cámara, así se cargan las cuevas como al jugar). Escribe
/// cada nombre en `estado.txt` para que un script de afuera saque la foto,
/// «fin» al final, y lo medido en `foto_bocas.txt`.
/// </summary>
public partial class MouthsPhotoRun
{
    /// <summary>Si se pidió esta prueba.</summary>
    public static readonly bool Wanted = DartPlatform.Environment["ALAS_FOTO_BOCAS"] == "1";
    /// <summary>Desde dónde se saca cada blanco (u).</summary>
    public static readonly DartList<double> Distances = DartList<double>.Unmodifiable(new double[] { 200.0, 120.0, 60.0, 30.0 });
    /// <summary>
    /// Para aislar qué se ve por el hueco de una boca: `ALAS_FOTO_SIN=trozos`
    /// esconde las mallas de picado; `ALAS_FOTO_SIN=hundir`, el suelo sin
    /// hundir bajo ellas.
    /// </summary>
    public static readonly string _without = DartPlatform.Environment["ALAS_FOTO_SIN"] ?? "";
    /// <summary>
    /// `ALAS_FOTO_PICAR=1`: pica el suelo del inicio en ángulo, un golpe cada
    /// 0,45 s, y saca el hoyo de cerca (`picar.md` §5.2).
    /// </summary>
    public static readonly bool _dig = DartPlatform.Environment["ALAS_FOTO_PICAR"] == "1";
    public const long _blows = 16;
    public const long _views = 4;
    public readonly DigController C;
    public double _clock = 0.0;
    public double _at = 0.0;
    public long _phase = 0;
    public bool _hooked = false;
    public bool _discarded = false;
    public Vector3 _eye;
    public Vector3 _look;
    public readonly DartList<string> _lines = new DartList<string>();
    public readonly DartList<(Vector3 Eye, Vector3 Look, string Name, Vector3 Stand)> _plan = new DartList<(Vector3 Eye, Vector3 Look, string Name, Vector3 Stand)>();
    public long _shot = 0;
    public long _shotBuilds = -1;
    public double _shotQuiet = 0.0;
    public double _shotWait = 0.0;
    public Vector3 _digAt;
    public long _hit = 0;
    public long _view = -1;
    public bool _said = false;

    public MouthsPhotoRun(DigController c)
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
        if (_without == "trozos")
        {
            C.Root.Visible = false;
        }
        if (_without == "hundir")
        {
            if (C.Game.Terrain is { } t1_) t1_.SetSinks(new DartSet<long>());
        }
        if (!_hooked)
        {
            _hooked = true;
            System.Action<double> previous = C.Game.OnBuildFrame;
            C.Game.OnBuildFrame = (double dt2) =>
            {
                if (previous is { } t2_) t2_(dt2);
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
                C.Game.FollowOverride(eye, D.Also((look - eye), o3_ => { o3_.Normalize(); }), 1.0);
            };
        }
        double t = _clock - _at;
        switch (_phase)
        {
            case 0:
                if (_clock < 20L || C.Game.LocalState.Mounted || (C.Game.LocalState.Rider.Mode != MotionMode.Grounded) || (C._field is null) || (C._seed is null))
                {
                    return;
                }
                C.Game.SetHour(11.0);
                C.Game.FirstPersonView = false;
                _next();
                break;
            case 1:
                if (t < 2L)
                {
                    return;
                }
                _planShots();
                if (_plan.IsEmpty)
                {
                    _end();
                    return;
                }
                _next();
                C._holeWatch = null;
                break;
            case var c4_ when c4_ == 2L && _dig:
                _stepDig(t);
                break;
            case var c5_ when c5_ == 2L && HoleWatch.Wanted:
                // 4 idas y vueltas bajas frente a la boca, hasta más allá de donde
                // se suelta (`cuevas_v2.md` §13.12).
                const double far = 320.0;
                const double speed = 45.0;
                double s = t * speed;
                double leg = D.Mod(s, (2L * far));
                if (s > 8L * far)
                {
                    _lines.Add($"       {C.SectionBuilds} secciones malladas");
                    _end();
                    return;
                }
                var a = (((Vector3 Eye, Vector3 Look, string Name, Vector3 Stand))(object)_plan.First).Stand;
                var look = (((Vector3 Eye, Vector3 Look, string Name, Vector3 Stand))(object)_plan.First).Look;
                var up = look.Normalized();
                var @out = a - look;
                var dir = (@out - (up * @out.Dot(up)));
                dir.Normalize();
                double d = (leg < far) ? far - leg : leg - far;
                _put(look + (dir * (d + 8L)));
                break;
            case 2:
                if (_shot >= _plan.Length)
                {
                    _end();
                    return;
                }
                (Vector3 Eye, Vector3 Look, string Name, Vector3 Stand) s2 = _plan[_shot];
                _put(s2.Stand);
                // Sin lluvia ni nubes bajas que tapen la pared.
                if (C.Game.Weather is { } t6_) t6_.Force(0.0, C.Game.WorldTime - 60L);
                if (t < 0.05)
                {
                    _eye = s2.Eye;
                    _look = s2.Look;
                    return;
                }
                // Hasta que se dejen de mallar secciones 2 s (a lo sumo 40 s).
                if (C.SectionBuilds != _shotBuilds)
                {
                    _shotBuilds = C.SectionBuilds;
                    _shotQuiet = t;
                }
                bool far2 = (_shot == 0) || _plan[_shot - 1].Stand.DistanceTo(s2.Stand) > 150L;
                double minWait = far2 ? 14.0 : 6.0;
                if (t < 40L && (t < minWait || t - _shotQuiet < 2L))
                {
                    _shotWait = t + 1e-3;
                }
                double wait = _shotWait;
                if (t > wait && t - dt <= wait && (_shot == 0) && (!_discarded))
                {
                    // La primera captura de la ventana sale vieja: una de descarte.
                    _discarded = true;
                    _write("estado.txt", "descarte");
                    _shotWait = t + 8L;
                    return;
                }
                if (t > wait && t - dt <= wait)
                {
                    long shown = C._chunks.Values.Where(C._chunkReady).Length;
                    _lines.Add(($"       {s2.Name}: {D.ToStringAsFixed(t, 1L)} s, " + $"{shown} trozos con malla, " + $"cueva honda {D.ToStringAsFixed(C.Game.DeepCave, 2L)}"));
                    _write("estado.txt", s2.Name);
                }
                if (t > wait + 1.5)
                {
                    _shot++;
                    _at = _clock;
                    _shotWait = 0.0;
                    _shotQuiet = 0.0;
                }
                break;
        }
    }

    public void _stepDig(double t)
    {
        var up = (_digAt ?? C._me).Normalized();
        var (e1, e2) = CavernDecor.Axes(up);
        var at = (_digAt ??= ((System.Func<Vector3>)(() =>
        {
            // Al lado del viajero, para que no caiga adentro.
            var d = (C._me + (e1 * 2.2)).Normalized();
            return d * C._baseAtDir(d);
        }))());
        Vector3 eyeAt(double a, double high)
        {
            return at + (((e1 * System.Math.Cos(a)) + (e2 * System.Math.Sin(a))) * 0.8) + (up * high);
        }
        if (C.Game.Weather is { } t7_) t7_.Force(0.0, C.Game.WorldTime - 60L);
        if (_view < 0)
        {
            _eye = eyeAt(0.6, 1.3);
            _look = at;
            if (_hit < _blows && t > 3L + _hit * 0.45)
            {
                double a = _hit * 2.4;
                double r = 0.09 * System.Math.Sqrt((double)_hit);
                var aim = at + (((e1 * System.Math.Cos(a)) + (e2 * System.Math.Sin(a))) * r * 1.6);
                var look = (aim - (up * 0.2) - _eye);
                look.Normalize();
                for (double s = 0.0; s < 4L; s += 0.03)
                {
                    var p = _eye + (look * s);
                    if (C._density(p) <= 0L)
                    {
                        continue;
                    }
                    C.CarveAt(p + (look * 0.08));
                    break;
                }
                _hit++;
            }
            if (t > 3L + _blows * 0.45 + 2L)
            {
                _view = 0L;
                _at = _clock;
            }
            return;
        }
        if (_view >= _views)
        {
            _lines.Add(($"       {_hit} golpes; un golpe se ve en " + $"{D.ToStringAsFixed(C.DugMs, 0L)} ms, el peor " + $"{D.ToStringAsFixed(C.DugWorstMs, 0L)} ms"));
            _end();
            return;
        }
        _eye = eyeAt(((_view * System.Math.PI) / 2L) + 0.6, D.IsEven(_view) ? 1.1 : 0.7);
        _look = at - (up * 0.15);
        if ((!_said) && t > 2L)
        {
            _said = true;
            _write("estado.txt", $"hoyo_{_view + 1}");
        }
        if (t > 5L)
        {
            _view++;
            _said = false;
            _at = _clock;
        }
    }

    public void _planShots()
    {
        long seed = C._seed.Value;
        var @field = C._field;
        double sea = C.Game.Config.Radius;
        double ground(Vector3 d)
        {
            double g = C._baseAtDir(d);
            return (g < sea) ? sea : g;
        }
        var start = C._me.Clone();
        var regions = new DartSet<(long, long, long)>();
        for (double r = 0.0; r <= 3000L; r += 150L)
        {
            regions.AddAll(DigCaves.RegionsNear(start, r));
        }
        // La boca: la más cercana de 90 u² o más (si no hay, la más grande).
        Vector3 mouth = default;
        Vector3 biggest = default;
        long bestArea = 0;
        long mouthArea = 0;
        long mouths = 0;
        (double Depth, Vector3 From, Vector3 To)? ravine = default;
        long ravines = 0;
        foreach ((long, long, long) r in regions)
        {
            (DartList<DigOp> Bridges, DartList<Vector3> Descents, DartList<DigOp> Halls, DartList<Vector3> Openings, DartList<DigOp> Ops, DartList<(double Depth, Vector3 From, Vector3 To, double Width)> Ravines, DartList<Vector3> RimFloors) b = DigCaves.BigOf(seed, r, ground, sea, @field: @field);
            foreach (var m in b.Openings)
            {
                if (m.DistanceTo(start) > 1200L)
                {
                    continue;
                }
                long a = _area(@field, ground, m);
                if (a > 0)
                {
                    mouths++;
                }
                if (a > bestArea)
                {
                    bestArea = a;
                    biggest = m;
                }
                if (a >= 90 && ((mouth is null) || m.DistanceTo(start) < mouth.DistanceTo(start)))
                {
                    mouth = m;
                    mouthArea = a;
                }
            }
            foreach ((double Depth, Vector3 From, Vector3 To, double Width) rv2 in b.Ravines)
            {
                ravines++;
                if ((ravine is null) || rv2.From.DistanceTo(start) < ravine.Value.From.DistanceTo(start))
                {
                    ravine = (Depth: rv2.Depth, From: rv2.From, To: rv2.To);
                }
            }
        }
        _lines.Add(($"       Semilla {seed}, {regions.Length} regiones a 3 km: " + $"{mouths} bocas abiertas a 1,2 km, {ravines} barrancos"));
        if ((mouth is null) && (biggest is not null))
        {
            mouth = biggest;
            mouthArea = bestArea;
        }
        if (DartPlatform.Environment["ALAS_FOTO_PARED"] == "1")
        {
            _planCliff(regions, start, ground, sea, seed);
            return;
        }
        if (mouth is not null)
        {
            _lines.Add(($"       Boca: a {D.ToStringAsFixed(mouth.DistanceTo(start), 0L)} u " + $"del inicio, {mouthArea} u² abiertos"));
            // Más baja que la del barranco: como se la ve caminando o volando
            // bajo (y bajo las nubes de lluvia).
            _shots("boca", mouth, mouth - (mouth.Normalized() * 3.0), start, lift: 0.22);
            // Y desde arriba (40 u), para ver la forma del hueco.
            var up = mouth.Normalized();
            var side = CavernDecor.Axes(up).Item1;
            _plan.Add((Eye: mouth + (up * 40.0) + (side * 12.0), Look: mouth - (up * 4.0), Name: "boca_arriba", Stand: (((Vector3 Eye, Vector3 Look, string Name, Vector3 Stand))(object)_plan.Last).Stand));
        }
        (double Depth, Vector3 From, Vector3 To)? rv = ravine;
        if (rv is not null)
        {
            var mid = ((rv.Value.From + rv.Value.To) * 0.5);
            var d = mid.Normalized();
            var at = d * ground(d);
            _lines.Add(($"       Barranco: a {D.ToStringAsFixed(at.DistanceTo(start), 0L)} u " + $"del inicio, {D.ToStringAsFixed(rv.Value.Depth, 0L)} u de hondo, " + $"{D.ToStringAsFixed(rv.Value.From.DistanceTo(rv.Value.To), 0L)} u de largo"));
            // Mirando de costado al barranco (30° del perpendicular).
            var up = d;
            var along = (rv.Value.To - rv.Value.From);
            along.Normalize();
            var side = up.Cross(along);
            side.Normalize();
            var from = ((side * System.Math.Cos(0.5)) + (along * System.Math.Sin(0.5)));
            from.Normalize();
            _shots("barranco", at, at - (up * (rv.Value.Depth * 0.4)), start, from: from);
        }
    }

    /// <summary>
    /// `ALAS_FOTO_PARED=1`: la entrada con más desnivel a 1,2 km del inicio,
    /// vista desde lo bajo (`cuevas_v2.md` §13.11). La elige con el campo sin
    /// franja de altura, para que antes y después sea la misma.
    /// </summary>
    public void _planCliff(DartSet<(long, long, long)> regions, Vector3 start, System.Func<Vector3, double> ground, double sea, long seed)
    {
        var raw = new CaveField(seed, sea);
        Vector3 best = default;
        Vector3 down = default;
        double most = 0.0;
        foreach ((long, long, long) r in regions)
        {
            foreach (var m in DigCaves.BigOf(seed, r, ground, sea, @field: raw).Openings)
            {
                if (m.DistanceTo(start) > 1200L)
                {
                    continue;
                }
                var (e1, e2) = CavernDecor.Axes(m.Normalized());
                double lo = DartDouble.Infinity;
                double hi = 0.0;
                Vector3 low = default;
                for (long i = 0; i < 16; i++)
                {
                    double a = (i * System.Math.PI) / 8L;
                    var dir = (e1 * System.Math.Cos(a)) + (e2 * System.Math.Sin(a));
                    double g = ground((m + (dir * 10.0)).Normalized());
                    if (g < lo)
                    {
                        lo = g;
                        low = dir;
                    }
                    hi = System.Math.Max(hi, g);
                }
                if (hi - lo <= most || _area(raw, ground, m) < 40)
                {
                    continue;
                }
                most = hi - lo;
                best = m;
                down = low;
            }
        }
        _planSteepRavine(regions, start, ground, sea, raw, seed);
        if (best is null)
        {
            return;
        }
        _lines.Add(($"       Pared: a {D.ToStringAsFixed(best.DistanceTo(start), 0L)} u, " + $"{D.ToStringAsFixed(most, 0L)} u de desnivel, " + $"{_area(raw, ground, best)} u² sin franja, " + $"{_area(C._field, ground, best)} u² ahora"));
        _shots("pared", best, best, start, from: down, lift: 0.1, dists: DartList<double>.Unmodifiable(new double[] { 60.0, 30.0 }));
    }

    /// <summary>El tramo de barranco más empinado a 2 km del inicio, desde lo bajo.</summary>
    public void _planSteepRavine(DartSet<(long, long, long)> regions, Vector3 start, System.Func<Vector3, double> ground, double sea, CaveField raw, long seed)
    {
        Vector3 best = default;
        Vector3 down = default;
        double most = 0.0;
        foreach ((long, long, long) r in regions)
        {
            foreach ((double Depth, Vector3 From, Vector3 To, double Width) rv in DigCaves.BigOf(seed, r, ground, sea, @field: raw).Ravines)
            {
                long n = D.Ceil((rv.From.DistanceTo(rv.To) / 2L));
                for (long i = 0; i <= n; i++)
                {
                    var d = (rv.From + ((rv.To - rv.From) * ((double)i / n))).Normalized();
                    var p = d * ground(d);
                    if (p.DistanceTo(start) > 2000L)
                    {
                        continue;
                    }
                    var (e1, e2) = CavernDecor.Axes(d);
                    for (long k = 0; k < 8; k++)
                    {
                        double a = (k * System.Math.PI) / 4L;
                        var dir = (e1 * System.Math.Cos(a)) + (e2 * System.Math.Sin(a));
                        double drop = p.Length - ground((p + (dir * 8.0)).Normalized());
                        if (drop <= most)
                        {
                            continue;
                        }
                        most = drop;
                        best = p;
                        down = dir;
                    }
                }
            }
        }
        if (best is null)
        {
            return;
        }
        _lines.Add(("       Barranco en pared: a " + $"{D.ToStringAsFixed(best.DistanceTo(start), 0L)} u, baja " + $"{D.ToStringAsFixed(most, 0L)} u en 8"));
        _shots("raja", best, best, start, from: down, lift: 0.1, dists: DartList<double>.Unmodifiable(new double[] { 90.0, 45.0 }));
    }

    /// <summary>
    /// Las fotos de [name] desde [distances], mirando a [look]. [from]: de
    /// qué lado (en el plano); si no, del lado del inicio. [lift]: la altura
    /// de la cámara sobre el suelo, por la distancia.
    /// </summary>
    public void _shots(string name, Vector3 at, Vector3 look, Vector3 start, Vector3 from = null, double lift = 0.45, DartList<double> dists = null)
    {
        dists ??= Distances;
        var up = at.Normalized();
        var dir = from ?? (start - at);
        dir = (dir - (up * dir.Dot(up)));
        if (dir.Length2 < 1e-6)
        {
            dir = CavernDecor.Axes(up).Item1;
        }
        dir.Normalize();
        foreach (double dist in dists)
        {
            var q = (at + (dir * dist)).Normalized();
            double g = C._baseAtDir(q);
            double standG = System.Math.Max(g, C.Game.Config.Radius);
            var stand = q * standG;
            var eye = q * (System.Math.Max(standG, at.Length) + System.Math.Max((double)6L, lift * dist));
            _plan.Add((Eye: eye, Look: look, Name: $"{name}_{D.ToStringAsFixed(dist, 0L)}u", Stand: stand));
        }
    }

    /// <summary>El área abierta (u²) a 1 u bajo el suelo en el disco de 12 u de [m].</summary>
    public static long _area(CaveField @field, System.Func<Vector3, double> ground, Vector3 m)
    {
        var (e1, e2) = CavernDecor.Axes(m.Normalized());
        long n = 0;
        for (double x = -12.0; x <= 12L; x += 1L)
        {
            for (double y = -12.0; y <= 12L; y += 1L)
            {
                var q = (m + (e1 * x) + (e2 * y)).Normalized();
                double gq = ground(q);
                var p = q * (gq - 1L);
                if (@field.Air(p.X, p.Y, p.Z, gq) > 0L)
                {
                    n++;
                }
            }
        }
        return n;
    }

    public void _next()
    {
        _phase++;
        _at = _clock;
    }

    /// <summary>
    /// Lleva al viajero al suelo natural en [to] (con `surfaceAt` podía
    /// quedar dentro de una cueva: se prendía la cáscara y se cortaba la
    /// superficie, §13.9).
    /// </summary>
    public void _put(Vector3 to)
    {
        var d = to.Normalized();
        double g = System.Math.Max(C._baseAtDir(d), C.Game.Config.Radius);
        var want = d * (g + TravelerBody.FeetBelowCenter + 0.05);
        C.Game.Carry(want - C.Game.LocalState.Rider.Position);
    }

    public void _end()
    {
        _lines.Add((C._holeWatch is { } t8_ ? t8_.Report : default(string)) ?? "");
        _write("foto_bocas.txt", $"Foto de las bocas y barrancos\n{_lines.Join("\n")}\n");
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
