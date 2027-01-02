// Traducido de features/creatures/presentation/rider_photo.dart.
#nullable disable
namespace Worldloom.Features.Creatures.Presentation;


/// <summary>
/// `--foto-doma &lt;carpeta&gt; --jinete 40,42,87` (`criaturas.md` §7.3.7 y
/// §7.3.8): por cada especie, en tierra junto a un lago hondo, la pone en
/// el grupo, la saca, la monta y fotografía al jinete desde atrás, de lado
/// y en 3/4. Luego corre a toda carrera hacia el lago: la de tierra se
/// frena en la orilla, la anfibia entra a nadar y se mide que su columna
/// no se enrosque. Al final, nadando junto a la última acuática, mira si
/// sale «E Montar» y monta. Las vistas van a `estado.txt` y lo medido a
/// `medidas.txt`, como `DomaPhoto`.
/// </summary>
public partial class RiderPhoto
{
    /// <summary>`--primera`: montado se mira desde los ojos y no desde la cámara fija.</summary>
    public static bool Own;
    double _ownAt = 0.0;
    static readonly bool _turnBack = System.Environment.GetEnvironmentVariable("WL_ATRAS") is { Length: > 0 };
    /// <summary>
    /// `--foto-montura-quieta`: en vez del recorrido, montada y sin tocar
    /// nada estos segundos (0: apagado), con fotos cada 30 s.
    /// </summary>
    public static double IdleSeconds = 0.0;
    /// <summary>
    /// `--foto-salto` (§4.3.2): en vez del recorrido, montada salta quieta
    /// y luego corriendo; el mundo se congela un instante al despegar,
    /// subiendo, arriba, cayendo y al aterrizar, para la foto de lado.
    /// </summary>
    public static bool JumpMode = false;
    public readonly string Dir;
    /// <summary>
    /// Las especies, por número del Códice. Las de agua (sin patas) van al
    /// final: se montan nadando.
    /// </summary>
    public readonly DartList<long> Species;
    public double _clock = 0.0;
    public double _at = 0.0;
    public long _phase = 0;
    public long _index = 0;
    public Vector3 _eye;
    public Vector3 _look;
    public System.Action<double> _hook;
    /// <summary>Un punto de agua honda y la tierra más cercana a él.</summary>
    public Vector3 _deep;
    /// <summary>Un punto de agua honda y la tierra más cercana a él.</summary>
    public Vector3 _land;
    public double _maxDepth = 0.0;
    public double _maxBend = 0.0;
    public double _maxHeading = 0.0;
    public bool _nan = false;
    public Vector3 _idleFwd;
    public Vector3 _idleBody;
    public Vector3 _idlePos;
    public bool _ashore = false;
    public double _logAt = 0.0;
    public double _shotAt = 0.0;
    public double _worstTurn = 0.0;
    public double _worstBody = 0.0;
    public double _worstGap = 0.0;
    public double _worstAbove = 0.0;
    /// <summary>Salto en curso (§4.3.2): 0 quieta, 1 corriendo.</summary>
    public long _jumpRun = 0;
    public double _jumpAt = -1.0;
    public double _leapAt = -1.0;
    public double _peakAir = 0.0;
    public double _lastAir = 0.0;
    public double _restBack = 0.0;
    public double _lowBack = DartDouble.Infinity;
    public double _freezeUntil = 0.0;
    public Vector3 _runDir;
    public readonly DartSet<string> _jumpShots = new DartSet<string>();
    public double? _landAt;
    /// <summary>`--foto-salto`: el llano donde salta.</summary>
    public Vector3 _flat;
    public double _wait = 0.0;
    public double _waitLog = 0.0;
    public string _lastShot;

    public RiderPhoto(string dir, DartList<long> species)
    {
        this.Dir = dir;
        this.Species = species;
    }

    public SpeciesDef _sp
    {
        get => CreatureFamilyLib.CodexSpecies.FirstWhere((SpeciesDef s) => s.Number == Species[_index]);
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
                if (Own && game.OnCreature)
                {
                    // Desde los ojos, bajando la vista de a poco hasta los pies.
                    if (_ownAt == 0.0) game.FollowOverride(null, null, 0.0);
                    _ownAt += dt2;
                    game.FirstPersonView = true;
                    // Con `WL_ATRAS`, además gira la vista hasta mirar atrás.
                    double turn = _turnBack && _ownAt > 2.0 && _ownAt < 6.0 ? 5.0 * 120.0 * dt2 : 0.0;
                    game.Look(turn, (game.LookPitch + D.Clamp((_ownAt - 6.0) * 0.13, 0.0, 1.3)) * 100L);
                }
                else if (_eye is not null)
                {
                    game.FollowOverride(_eye, D.Also((_look - _eye), o2_ => { o2_.Normalize(); }), 1.0);
                }
            };
            game.OnBuildFrame = _hook;
        }
        var w = game.FlightWorld;
        var r = game.LocalState.Rider;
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
                if (JumpMode)
                {
                    // El salto, en el llano: 32 u sin agua y sin desnivel.
                    (Vector3, Vector3, double)? flat = _flatRun(w, r.Position);
                    if (flat is null)
                    {
                        return _fail("Sin llano de 32 u a < 600 u.");
                    }
                    _flat = flat.Value.Item1;
                    _runDir = flat.Value.Item2;
                    _log(($"Llano a {D.ToStringAsFixed(flat.Value.Item1.DistanceTo(r.Position), 0L)} u " + $"del inicio; desnivel de {D.ToStringAsFixed(flat.Value.Item3, 2L)} u en " + "32 u."));
                    _phase = 1L;
                    _at = _clock;
                    return true;
                }
                var deep = _deepWater(w, r.Position, 3.0);
                if (deep is null)
                {
                    return _fail("Sin agua honda a < 1500 u.");
                }
                var land = _nearestLand(w, deep, 300.0);
                if (land is null)
                {
                    return _fail("Sin orilla junto al agua honda.");
                }
                _deep = deep;
                _land = land;
                _log(($"Lago hondo a {D.ToStringAsFixed(deep.DistanceTo(r.Position), 0L)} u " + $"del inicio; orilla a {D.ToStringAsFixed(land.DistanceTo(deep), 0L)} " + "u del punto hondo."));
                _phase = 1L;
                _at = _clock;
                break;
            case 1:
                // La siguiente especie: en tierra a 5 u de la orilla, mirando al
                // agua (las de agua: flotando en lo hondo).
                if (_clock - _at < 0.5)
                {
                    return true;
                }
                var sp = _sp;
                bool water = sp.Mount == MountKind.Water;
                if (JumpMode)
                {
                    var up5 = _flat.Normalized();
                    r.Position = up5 * (w.SurfaceRadius(up5) + 0.3);
                    r.Forward = _runDir.Clone();
                    r.Speed = 0.0;
                    r.Mode = MotionMode.Grounded;
                    r.InWater = false;
                    _summon(cc, sp);
                    _phase = 2L;
                    _at = _clock;
                    return true;
                }
                var up = _land.Normalized();
                var toWater = _deep - _land;
                toWater = toWater - (up * toWater.Dot(up));
                toWater.Normalize();
                Vector3 spot = water ? _deep.Normalized() : (_land - (toWater * 5.0)).Normalized();
                r.Position = spot * (w.SurfaceRadius(spot) + (water ? 0.12 : 0.3));
                r.Forward = toWater;
                r.Speed = 0.0;
                r.Mode = MotionMode.Grounded;
                // V la saca según el medio del jinete: ya en el agua.
                r.InWater = water;
                _summon(cc, sp);
                _log(($"— {sp.Name} (#{sp.Number}, {sp.Mount.EnumName}): " + $"{(water ? "nadando" : "en tierra")}, la saco con V."));
                _phase = water ? 20L : 2L;
                _at = _clock;
                break;
            case 2:
                // Montada (como E a su lado).
                if (_clock - _at < 3L)
                {
                    return true;
                }
                cc.DebugMount();
                if (!cc.Riding)
                {
                    return _fail($"No se pudo montar a {_sp.Name}.");
                }
                // La de verdad: antes salía la guardada de antes (el Nuevefaroles).
                var got = (cc.DebugRidden is { } t3_ ? t3_.Genome.Species : default(SpeciesDef));
                if ((got is { } t5_ ? ((long?)t5_.Number) : default(long?)) != _sp.Number)
                {
                    return _fail($"Montó a {D.S((got is { } t6_ ? t6_.Name : default(string)))} en vez de {_sp.Name}.");
                }
                _log($"Montado en {got.Name} (#{got.Number}).");
                _phase = JumpMode ? 40L : ((IdleSeconds > 0L) ? 30L : 3L);
                _at = _clock;
                break;
            case 3:
                // Quieta: atrás, de lado y en 3/4.
                var b = cc.DebugRidden;
                double size = (b is { } t7_ ? ((double?)t7_.Genome.Size) : default(double?)) ?? 1.0;
                var up2 = r.Position.Normalized();
                var f = (r.Forward - (up2 * r.Forward.Dot(up2)));
                f.Normalize();
                var side = up2.Cross(f);
                side.Normalize();
                var at = r.Position - (up2 * 0.1);
                double d = 1.6 + 1.2 * size;
                double t = _clock - _at;
                var name = _slug(_sp.Name);
                if (t > 2L && t < 4L)
                {
                    _eye = at - (f * d) + (up2 * (0.5 + 0.3 * size));
                    _look = at;
                    if (t > 3.4)
                    {
                        _shot($"{name}_atras");
                    }
                }
                else if (t >= 4L && t < 6L)
                {
                    _eye = at + (side * d) + (up2 * 0.3);
                    _look = at;
                    if (t > 5.4)
                    {
                        _shot($"{name}_lado");
                    }
                }
                else if (t >= 6L && t < 8L)
                {
                    _eye = at + (((side * 0.7) - (f * 0.7)) * d) + (up2 * (0.6 + 0.3 * size));
                    _look = at;
                    if (t > 7.4)
                    {
                        _shot($"{name}_3cuartos");
                    }
                }
                else if (t >= 8L)
                {
                    _eye = _look = null;
                    game.FollowOverride(null, null, 0.0);
                    _maxDepth = 0.0;
                    _maxBend = 0.0;
                    _maxHeading = 0.0;
                    _nan = false;
                    _phase = 4L;
                    _at = _clock;
                }
                break;
            case 4:
                // A toda carrera hacia el lago, 9 s.
                var up3 = r.Position.Normalized();
                var to = _deep - r.Position;
                to = to - (up3 * to.Dot(up3));
                game.DebugBoost = true;
                game.DebugWalk = to.Normalized();
                if (w.IsWater(up3))
                {
                    _maxDepth = System.Math.Max(_maxDepth, w.SurfaceRadius(up3) - w.FloorRadius(up3));
                }
                _measure(cc, r);
                double t2 = _clock - _at;
                var name2 = _slug(_sp.Name);
                if (t2 > 6L && t2 < 7.5)
                {
                    var f2 = (r.Forward - (up3 * r.Forward.Dot(up3)));
                    f2.Normalize();
                    _eye = r.Position - (f2 * 3.5) + (up3 * 1.6);
                    _look = r.Position + (f2 * 2.0);
                    if (t2 > 7L)
                    {
                        _shot($"{name2}_hacia_el_agua");
                    }
                }
                else if (t2 >= 7.5 && t2 < 9L)
                {
                    var f2 = (r.Forward - (up3 * r.Forward.Dot(up3)));
                    f2.Normalize();
                    var side3 = up3.Cross(f2);
                    side3.Normalize();
                    _eye = r.Position + (side3 * 4.5) + (up3 * 1.2);
                    _look = r.Position + (f2 * 1.0);
                    if (t2 > 8.5)
                    {
                        _shot($"{name2}_orilla_de_lado");
                    }
                }
                else if (t2 >= 9L)
                {
                    _eye = _look = null;
                    game.FollowOverride(null, null, 0.0);
                    game.DebugWalk = null;
                    game.DebugBoost = false;
                    var g = CreatureGenome.Create(_sp, 1L);
                    double wade = (MountTuning.ForGenome(g) is { } t8_ ? ((double?)t8_.WadeDepth) : default(double?)) ?? 0.0;
                    _log(("Hacia el lago 9 s: agua más honda bajo la silla " + $"{D.ToStringAsFixed(_maxDepth, 2L)} u (vadea hasta " + $"{D.ToStringAsFixed(wade, 2L)}), rapidez al final " + $"{D.ToStringAsFixed(System.Math.Abs(r.Speed), 2L)} u/s; columna dobla hasta " + $"{D.ToStringAsFixed(((_maxBend * 180L) / System.Math.PI), 0L)}°, rumbo " + $"del cuerpo hasta {D.ToStringAsFixed(((_maxHeading * 180L) / System.Math.PI), 0L)}° " + $"del jinete{(_nan ? ", ¡NaN!" : "")}."));
                    // La sombra oscura sobre el agua que vio el dueño (§7.3.8):
                    // ¿cae aquí la del titán del cielo?
                    var ts = CloudRenderer.TitanShadow;
                    if (ts is null)
                    {
                        _log("Sombra del titán del cielo: ninguna cerca.");
                    }
                    else
                    {
                        var c = Vector3.Create(ts.X, ts.Y, ts.Z);
                        var flat = (c.Normalized() * r.Position.Length) - r.Position;
                        _log(("Sombra del titán del cielo: su centro a " + $"{D.ToStringAsFixed(flat.Length, 0L)} u del jinete (medio ancho " + $"{D.ToStringAsFixed(ts.W, 0L)} u, titán a " + $"{D.ToStringAsFixed((c.Length - r.Position.Length), 0L)} u de alto)."));
                    }
                    cc.TryMount();
                    // baja
                    _phase = 5L;
                    _at = _clock;
                }
                break;
            case 5:
                if (_clock - _at < 2L)
                {
                    return true;
                }
                cc.ToggleCompanion();
                // la guarda
                return _next();
            case 20:
                // Nadando junto a la acuática: ¿sale «E Montar»?
                var b2 = cc.DebugCompanion;
                if (b2 is null)
                {
                    if (_clock - _at > 6L)
                    {
                        return _fail("No salió la acuática.");
                    }
                    return true;
                }
                var up4 = r.Position.Normalized();
                // Quieto flotando, mirando su cuello (como el jugador).
                var to2 = b2.SaddleSpine - r.Position;
                to2 = to2 - (up4 * to2.Dot(up4));
                double gap = to2.Length;
                to2.Normalize();
                // Se le acerca nadando hasta que la E alcanza (lo que mide
                // `tryMount`: el borde del eslabón más cercano, en 3D). Con la
                // distancia en planta a la silla, a la Manta (ancha y plana) no
                // llegaba y no montaba.
                var (_, edge) = MountPickup.NearestLink(b2.Spine.Pos, b2.Spine.Radii, r.Position);
                bool near = edge <= MountPickup.BodyGap * 0.7 || gap < 0.3;
                double step = near ? 0.0 : 1.2 * dt;
                var pos = (r.Position + (to2 * step)).Normalized();
                r.Position = pos * (w.SurfaceRadius(pos) + 0.12);
                r.Forward = to2;
                r.Speed = 0.0;
                r.Mode = MotionMode.Grounded;
                var side2 = up4.Cross(to2);
                side2.Normalize();
                _eye = r.Position - (to2 * 2.4) + (side2 * 0.9) + (up4 * 1.1);
                _look = b2.SaddleSpine;
                var camp = CampController.Live;
                bool aim = (camp is { } t9_ ? ((bool?)t9_.AimOnAction) : default(bool?)) ?? false;
                if (_clock - _at > 5L && near)
                {
                    if (_clock - _at > 6L)
                    {
                        _shot($"{_slug(_sp.Name)}_nadando_e_montar");
                    }
                    if (_clock - _at > 7L)
                    {
                        _log(($"Nadando a {D.ToStringAsFixed(gap, 2L)} u de su silla y " + $"{D.ToStringAsFixed(edge, 2L)} u de su borde: " + $"{(aim ? "sale «E Montar»" : "NO sale el aviso")}."));
                        bool ok = cc.TryMount();
                        _log((ok && cc.Riding) ? "E: montado." : "E: NO montó.");
                        _phase = 21L;
                        _at = _clock;
                    }
                }
                if (_clock - _at > 30L)
                {
                    return _fail("No llegó junto a la acuática.");
                }
                break;
            case 21:
                if (_clock - _at > 2L)
                {
                    _eye = r.Position + (r.Position.Normalized() * 2.0) - (r.Forward * 4.0);
                    _look = r.Position;
                    if (_clock - _at > 3L)
                    {
                        _shot($"{_slug(_sp.Name)}_montado_desde_el_agua");
                    }
                }
                if (_clock - _at > 4L)
                {
                    _eye = _look = null;
                    game.FollowOverride(null, null, 0.0);
                    if (IdleSeconds > 0L && cc.Riding)
                    {
                        _phase = 30L;
                        _at = _clock;
                        return true;
                    }
                    if (cc.Riding)
                    {
                        cc.TryMount();
                    }
                    return _next();
                }
                break;
            case 30:
                return _idle(cc, r, w);
            case 40:
                return _jump(cc, r, w);
        }
        return true;
    }

    /// <summary>
    /// Montada y quieta [idleSeconds] s (§7.3.8): cada 1 s el giro del
    /// jinete y del cuerpo desde el principio, la distancia de la silla y
    /// lo que asoma del agua; una foto cada 30 s desde atrás y arriba.
    /// </summary>
    public bool _idle(CreatureController cc, FlightState r, FlightWorld w)
    {
        var b = cc.DebugRidden;
        if (b is null)
        {
            return _fail($"Se bajó de {_sp.Name}.");
        }
        var game = cc.Game;
        var up = r.Position.Normalized();
        Vector3 flat(Vector3 v)
        {
            var f2 = v - (up * v.Dot(up));
            return (f2.Length2 > 1e-10) ? f2.Normalized() : Vector3.Create(0.0, 0.0, 0.0);
        }
        double signed(Vector3 a, Vector3 b2)
        {
            return System.Math.Atan2(a.Cross(b2).Dot(up), a.Dot(b2));
        }
        // Las de agua, primero nadan hasta la orilla (como el dueño: llegó
        // junto a la orilla y se quedó quieto) y ahí empieza la cuenta.
        if ((_idleFwd is null) && w.IsWater(up) && (!_ashore))
        {
            var to = _land - r.Position;
            to = to - (up * to.Dot(up));
            bool near = to.Length < 3L + 2L * b.Genome.Size;
            if ((!near) && _clock - _at < 40L)
            {
                game.DebugWalk = to.Normalized();
                return true;
            }
            game.DebugWalk = null;
            _ashore = true;
            _at = _clock;
            _log($"Nadó hasta {D.ToStringAsFixed(to.Length, 1L)} u de la orilla.");
        }
        if (_clock - _at < 1.5 && (_idleFwd is null))
        {
            return true;
        }
        double t = _clock - _at;
        if (_idleFwd is null)
        {
            _idleFwd = flat(r.Forward);
            _idleBody = flat(b.Forward);
            _idlePos = r.Position.Clone();
            _logAt = _shotAt = 0.0;
            _worstTurn = _worstBody = _worstGap = _worstAbove = 0.0;
            _log(($"Quieta {D.ToStringAsFixed(IdleSeconds, 0L)} s, montada en " + $"{_sp.Name}, {(w.IsWater(up) ? "en el agua" : "en tierra")}."));
        }
        double turn = signed(_idleFwd, flat(r.Forward));
        double body = signed(_idleBody, flat(b.Forward));
        double seat = MountTuning.SaddleHeight(b.Genome);
        double gap = (r.Position - (up * seat)).DistanceTo(b.SaddleSpine);
        double above = 0.0;
        if (w.IsWater(up))
        {
            double sea = w.SurfaceRadius(up);
            for (long k = 0; k < b.Spine.Count; k++)
            {
                var q = b.Spine.Point(k);
                above = System.Math.Max(above, (q.Length - sea) / b.Spine.Radii[k]);
            }
        }
        _worstTurn = System.Math.Max(_worstTurn, System.Math.Abs(turn));
        _worstBody = System.Math.Max(_worstBody, System.Math.Abs(body));
        _worstGap = System.Math.Max(_worstGap, gap);
        _worstAbove = System.Math.Max(_worstAbove, above);
        _measure(cc, r);
        if (t - _logAt >= 1L)
        {
            _logAt = t;
            string deg2(double a)
            {
                return D.ToStringAsFixed(((a * 180L) / System.Math.PI), 1L);
            }
            _log(($"t={D.ToStringAsFixed(t, 0L)} jinete {deg2(turn)}° cuerpo " + $"{deg2(body)}° silla {D.ToStringAsFixed(gap, 2L)} u asoma " + $"{D.ToStringAsFixed(above, 2L)} r se movió " + $"{D.ToStringAsFixed(r.Position.DistanceTo(_idlePos), 2L)} u " + $"v={D.ToStringAsFixed(r.Speed, 2L)} agua={D.S(r.InWater)}"));
        }
        // La foto: desde atrás y arriba del jinete de hace 30 s.
        var f = _idleFwd;
        _eye = r.Position - (f * (3L + 2L * b.Genome.Size)) + (up * (2L + b.Genome.Size));
        _look = r.Position;
        if (t - _shotAt >= 30L)
        {
            _shotAt = t;
            _shot($"{_slug(_sp.Name)}_quieta_{D.Round(t)}s");
        }
        if (t < IdleSeconds)
        {
            return true;
        }
        string deg(double a)
        {
            return D.ToStringAsFixed(((a * 180L) / System.Math.PI), 1L);
        }
        _log(($"Resumen {_sp.Name}: el jinete giró hasta {deg(_worstTurn)}°, el " + $"cuerpo {deg(_worstBody)}°; silla hasta " + $"{D.ToStringAsFixed(_worstGap, 2L)} u; asoma hasta " + $"{D.ToStringAsFixed(_worstAbove, 2L)} radios; columna dobla hasta " + $"{deg(_maxBend)}°{(_nan ? ", ¡NaN!" : "")}."));
        _idleFwd = null;
        _ashore = false;
        _eye = _look = null;
        game.FollowOverride(null, null, 0.0);
        cc.TryMount();
        _phase = 5L;
        _at = _clock;
        return true;
    }

    /// <summary>
    /// Montada: 2 s quieta, salta; luego corre 2,5 s y salta corriendo. En
    /// cada instante del salto el mundo se para 1,2 s (como el parón de un
    /// golpe) y sale la foto de lado; anota el alto del salto, lo que baja
    /// el lomo al aterrizar y si hubo NaN.
    /// </summary>
    public bool _jump(CreatureController cc, FlightState r, FlightWorld w)
    {
        var b = cc.DebugRidden;
        if (b is null)
        {
            return _fail($"Se bajó de {_sp.Name}.");
        }
        var game = cc.Game;
        var up = r.Position.Normalized();
        double seat = MountTuning.SaddleHeight(b.Genome);
        double air = r.Position.Length - (w.SurfaceRadius(up) + seat);
        double t = _clock - _at;
        bool run = _jumpRun == 1;
        var name = $"{_slug(_sp.Name)}_{(run ? "corriendo" : "quieta")}";
        _measure(cc, r);
        // Por el llano, en el rumbo que se midió.
        var f = _runDir - (up * _runDir.Dot(up));
        f = f.Normalized();
        // La cámara de lado y lejos: entra entera, con el salto (~2 u) y la
        // cola. Mira a media altura del salto, sobre el suelo bajo el jinete.
        var side = up.Cross(f);
        side.Normalize();
        var ground = r.Position - (up * (air + seat));
        double size = b.Genome.Size;
        double d = 6L + 3.5 * size;
        _eye = ground + (side * d) + (up * (1.2 + 0.6 * size)) - (f * 0.6);
        _look = ground + (up * (1.0 + 0.5 * size));
        if (_clock < _freezeUntil)
        {
            return true;
        }
        // Quieta, un paso casi nulo: [debugJump] solo cuenta con [debugWalk].
        game.DebugWalk = run ? f : f * 0.001;
        void freeze(string what)
        {
            if (!_jumpShots.Add(what))
            {
                return;
            }
            game.SlowTime(1.2, 0.0);
            _freezeUntil = _clock + 1.2;
            // El reloj del salto no cuenta lo congelado.
            _jumpAt += 1.2;
            if (_leapAt >= 0L)
            {
                _leapAt += 1.2;
            }
            if (_landAt is not null)
            {
                _landAt = _landAt.Value + 1.2;
            }
            _shot($"{name}_{what}");
            _log(($"  {what}: jinete a {D.ToStringAsFixed(air, 2L)} u del suelo, " + $"cuerpo.lift {D.ToStringAsFixed(b.Lift, 2L)} u, " + $"v={D.ToStringAsFixed(r.Speed, 2L)}."));
        }
        if (_jumpAt < 0L)
        {
            if (t > 1L && t < 1.6)
            {
                _restBack = _back(b);
            }
            if (t < (run ? (double)(2.5) : (double)(2L)))
            {
                return true;
            }
            _jumpAt = t;
            _peakAir = _lastAir = 0.0;
            _leapAt = -1.0;
            _lowBack = DartDouble.Infinity;
            _jumpShots.Clear();
            game.DebugJump = true;
            _log($"— {_sp.Name}: salta {(run ? "corriendo" : "quieta")}.");
            return true;
        }
        if (t > _jumpAt + 0.15)
        {
            game.DebugJump = false;
        }
        if (b.Leaping && _leapAt < 0L)
        {
            _leapAt = t;
        }
        if (_leapAt >= 0L)
        {
            double lt = t - _leapAt;
            _peakAir = System.Math.Max(_peakAir, air);
            if (b.Leaping)
            {
                if (lt >= 0.05)
                {
                    freeze("1_despegue");
                }
                if (lt >= 0.18 && air > _lastAir)
                {
                    freeze("2_subiendo");
                }
                if (air < _lastAir - 1e-4 && _peakAir > 0.05)
                {
                    freeze("3_arriba");
                }
                if (air < _lastAir && air < 0.6 * _peakAir)
                {
                    freeze("4_cayendo");
                }
            }
            else
            {
                _lowBack = System.Math.Min(_lowBack, _back(b));
                if ((!_jumpShots.Contains("5_aterriza")) && lt > 0L)
                {
                    _landAt ??= t;
                    if (t - _landAt.Value >= 0.08)
                    {
                        freeze("5_aterriza");
                    }
                }
            }
        }
        _lastAir = air;
        if (t < _jumpAt + 3.5)
        {
            return true;
        }
        game.DebugWalk = null;
        _log(($"  Resumen: salto de {D.ToStringAsFixed(_peakAir, 2L)} u " + $"({D.ToStringAsFixed((_peakAir / b.Genome.LegLength), 2L)} patas); el " + $"lomo bajó {D.ToStringAsFixed((_restBack - _lowBack), 2L)} u al " + $"aterrizar (de pie a {D.ToStringAsFixed(_restBack, 2L)} u); " + $"fotos {_jumpShots.Length}/5{((_leapAt < 0L) ? ", ¡no saltó!" : "")}" + $"{(_nan ? ", ¡NaN!" : "")}."));
        _jumpAt = -1.0;
        _landAt = null;
        _at = _clock;
        if (!run)
        {
            _jumpRun = 1L;
            return true;
        }
        _jumpRun = 0L;
        _eye = _look = null;
        game.FollowOverride(null, null, 0.0);
        cc.TryMount();
        _phase = 5L;
        return true;
    }

    /// <summary>Saca con V a [sp], nueva en el grupo.</summary>
    public void _summon(CreatureController cc, SpeciesDef sp)
    {
        // Con el grupo lleno (el guardado), la nueva iría al establo y V
        // sacaría otra (`--prueba` no guarda).
        if (cc.Party.Party.Length >= CompanionParty.Size)
        {
            cc.Party.Party.RemoveLast();
        }
        cc.Party.Add(new Companion(genome: CreatureGenome.Create(sp, 1L), name: sp.Name));
        cc.DebugSummon(cc.Party.Party.Length - 1);
    }

    /// <summary>
    /// Un llano cerca de [from] (anillos de 8 u hasta 600 u): 32 u en línea
    /// recta sin agua, con la tierra a ±0,4 u de la del principio, 3 u a
    /// cada lado. Devuelve el principio, el rumbo y el desnivel.
    /// </summary>
    public (Vector3, Vector3, double)? _flatRun(FlightWorld w, Vector3 from)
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
                    for (double x = 0.0; x <= 32L && worst <= 0.4; x += 2L)
                    {
                        foreach (double y in DartList<double>.Of(new double[] { -3.0, 0.0, 3.0 }))
                        {
                            var q = ((up * h0) + (dir * x) + (side * y)).Normalized();
                            worst = w.IsWater(q) ? 99.0 : System.Math.Max(worst, System.Math.Abs((w.SurfaceRadius(q) - h0)));
                        }
                    }
                    if (worst <= 0.4)
                    {
                        return (up * h0, dir, worst);
                    }
                }
            }
        }
        return null;
    }

    /// <summary>Alto del lomo (eslabón del medio) sobre el suelo.</summary>
    public static double _back(CreatureBody b)
    {
        var m = b.Spine.Point(D.DivInt(b.Spine.Count, 2));
        return b.Ground.HeightOf(m.X, m.Y, m.Z);
    }

    /// <summary>
    /// Lo que se espera al empezar, al registro cada 10 s (para saber por
    /// qué no arranca).
    /// </summary>
    public bool _waiting(string why)
    {
        if (_wait - _waitLog >= 10L)
        {
            _waitLog = _wait;
            _log($"Esperando ({D.ToStringAsFixed(_wait, 0L)} s): {why}.");
        }
        return true;
    }

    public bool _next()
    {
        _index++;
        if (_index >= Species.Length)
        {
            _log("Fin.");
            _write("estado.txt", "fin");
            return false;
        }
        _phase = 1L;
        _at = _clock;
        return true;
    }

    /// <summary>
    /// Lo que se mide del cuerpo montado: doblez de la columna (el tramo
    /// más torcido respecto del primero), rumbo y NaN.
    /// </summary>
    public void _measure(CreatureController cc, FlightState r)
    {
        var b = cc.DebugRidden;
        if (b is null)
        {
            return;
        }
        foreach (double v in b.Frames)
        {
            if (!double.IsFinite(v))
            {
                _nan = true;
            }
        }
        double[] p = b.Spine.Pos;
        Vector3 seg(long i)
        {
            var o10_ = Vector3.Create(p[i * 3 + 3] - p[i * 3], p[i * 3 + 4] - p[i * 3 + 1], p[i * 3 + 5] - p[i * 3 + 2]);
            o10_.Normalize();
            return o10_;
        }
        var first = seg(0L);
        for (long i = 1; i + 1 < b.Spine.Count; i++)
        {
            _maxBend = System.Math.Max(_maxBend, System.Math.Acos(D.Clamp((double)seg(i).Dot(first), -1.0, 1.0)));
        }
        var up = r.Position.Normalized();
        var bf = b.Forward - (up * b.Forward.Dot(up));
        var rf = r.Forward - (up * r.Forward.Dot(up));
        if (bf.Length2 > 1e-8 && rf.Length2 > 1e-8)
        {
            _maxHeading = System.Math.Max(_maxHeading, System.Math.Acos(D.Clamp((double)bf.Normalized().Dot(rf.Normalized()), -1.0, 1.0)));
        }
    }

    public static string _slug(string name)
    {
        return DartString.ReplaceAll(DartString.ReplaceAll(DartString.ReplaceAll(DartString.ReplaceAll(DartString.ReplaceAll(DartString.ReplaceAll(DartString.ReplaceAll(DartString.ToLowerCase(name), new DartRegExp("[áà]"), "a"), new DartRegExp("[éè]"), "e"), new DartRegExp("[íì]"), "i"), new DartRegExp("[óò]"), "o"), new DartRegExp("[úù]"), "u"), "ñ", "n"), new DartRegExp("[^a-z0-9]+"), "_");
    }

    /// <summary>La tierra más cerca de [from] (anillos de 2 u).</summary>
    public Vector3 _nearestLand(FlightWorld w, Vector3 from, double most)
    {
        var up = from.Normalized();
        var t = _tangent(up);
        var b = up.Cross(t);
        b.Normalize();
        for (double r = 2.0; r < most; r += 2L)
        {
            long n = System.Math.Max(8L, D.Ceil(((2L * System.Math.PI * r) / 2L)));
            for (long k = 0; k < n; k++)
            {
                double a = (2L * System.Math.PI * k) / n;
                var p = (from + (t * (r * System.Math.Cos(a))) + (b * (r * System.Math.Sin(a)))).Normalized();
                if (!w.IsWater(p))
                {
                    return p * w.SurfaceRadius(p);
                }
            }
        }
        return null;
    }

    /// <summary>Agua de ≥ [depth] u de hondo, con lo mismo a 10 u a los lados.</summary>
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
                if ((!w.IsWater(p)) || w.SurfaceRadius(p) - w.FloorRadius(p) < depth)
                {
                    continue;
                }
                bool open = true;
                foreach (var o in DartList<Vector3>.Of(new Vector3[] { t, -t, b, -b }))
                {
                    var p2 = ((p * w.SurfaceRadius(p)) + (o * 10.0)).Normalized();
                    if ((!w.IsWater(p2)) || w.SurfaceRadius(p2) - w.FloorRadius(p2) < depth * 0.7)
                    {
                        open = false;
                        break;
                    }
                }
                if (open)
                {
                    return p * w.SurfaceRadius(p);
                }
            }
        }
        return null;
    }

    public static Vector3 _tangent(Vector3 up)
    {
        var o11_ = up.Cross((System.Math.Abs(up.Y) < 0.9) ? Vector3.Create(0.0, 1.0, 0.0) : Vector3.Create(1.0, 0.0, 0.0));
        o11_.Normalize();
        return o11_;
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
