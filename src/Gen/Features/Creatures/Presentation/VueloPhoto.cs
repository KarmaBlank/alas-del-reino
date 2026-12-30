// Traducido de features/creatures/presentation/vuelo_photo.dart.
#nullable disable
namespace Worldloom.Features.Creatures.Presentation;


/// <summary>
/// `--foto-vuelo &lt;carpeta&gt;` (`criaturas.md` §20.3, §20.9.6), con
/// `--prueba`: en un llano, monta una montura que vuela con jinete (la
/// primera del planeta, o la de `--especie`), galopa, despega a aletazos,
/// aletea, planea sin teclas, frena con W, pica con S, aterriza, vuelve a
/// despegar y te bajas en el aire. Cada vista va a `estado.txt` (la
/// captura la saca el script con PrintWindow) y lo medido a `medidas.txt`:
/// al final, una tabla por tramo con el costo del cuadro y la silla (si
/// el jinete se hunde o cabecea al aletear).
/// </summary>
public partial class VueloPhoto
{
    /// <summary>Carpeta de las fotos (null: apagado). La pone `main.dart`.</summary>
    public static string On;
    /// <summary>
    /// `--planeo` (§20.4): en vez de la voladora, una planeadora junto a una
    /// corriente térmica: planea, gira en la columna, frena, pica, cierra y
    /// abre las alas, remonta con Shift, aterriza y te bajas en el aire.
    /// </summary>
    public static bool Glide = false;
    /// <summary>`--parte &lt;membrane|ribSail|shortWings&gt;`: qué planeadora (§20.4).</summary>
    public static GlidePart Part = GlidePart.ShortWings;
    /// <summary>
    /// `--especie &lt;nombre|número&gt;` (con `_` por espacio): cuál montar. Null:
    /// la primera que vuela del planeta (o la planeadora de [part]).
    /// </summary>
    public static string Species;
    /// <summary>
    /// `--parado` (§4.3.5): la de `--especie` (también de los planetas 7,
    /// 42 y 1234) como compañera, parada y andando detrás del jinete, de
    /// costado: para ver las rodillas. Fotos `r01`–`r04`.
    /// </summary>
    public static bool Stand = false;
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
    public SpeciesDef _sp;
    public CreatureGenome _g;
    public readonly DartList<double> _fps = new DartList<double>();
    public double _top = 0.0;
    public double _maxSpeed = 0.0;
    public double _minSpeed = 0.0;
    public double _sum = 0.0;
    public double _n = 0.0;
    public double _v0 = 0.0;
    /// <summary>Tramos medidos, en orden.</summary>
    public readonly DartMap<string, Stat> _stats = new DartMap<string, Stat>();
    public Stat _stat;
    /// <summary>
    /// La silla se mide desde 1,5 s después de empezar el tramo: el paso de
    /// uno a otro (despegar, aterrizar) no es cabeceo del aleteo.
    /// </summary>
    public double _seatFrom = 0.0;
    public Vector3 _axis;
    public double _a0 = 0.0;
    public double _maxSink = 0.0;
    public Vector3 _landAt;
    public Vector3 _landFwd;
    public string _lastShot;

    public struct CtorPrivate { }
    public VueloPhoto(CtorPrivate _, string dir)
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
        var run = new VueloPhoto(default(VueloPhoto.CtorPrivate), d);
        // El costo de las criaturas propias (la montura) en cada cuadro.
        System.Action<string, double> previous = SubLaps.Sink;
        SubLaps.Sink = (string name, double ms) =>
        {
            if (previous is { } t1_) t1_(name, ms);
            if (name == "criaturas:propias")
            {
                if (run._stat is { } t2_) t2_.Mount += ms;
            }
            if (DartString.StartsWith(name, "criaturas:"))
            {
                if (run._stat is { } t3_) t3_.Creatures += ms;
            }
        };
        var last = DartDateTime.Now();
        DartTimer.Periodic(new DartDuration(milliseconds: 16L), (DartTimer t) =>
        {
            var now = DartDateTime.Now();
            double dt = now.Difference(last).InMicroseconds / 1e6;
            last = now;
            double step = D.Clamp((double)dt, 0.0, 0.1);
            bool going = Stand ? run._tickStand(step) : Glide ? run._tickGlide(step) : run._tick(step);
            if (!going)
            {
                t.Cancel();
            }
        });
    }

    /// <summary>Desde ahora, los cuadros cuentan en el tramo [name] (null: ninguno).</summary>
    public void _measure(string name)
    {
        _stat = (name is null) ? (Stat)(null) : (Stat)(_stats.PutIfAbsent(name, (() => new Stat())));
        _seatFrom = _clock + 1.5;
    }

    /// <summary>La cámara fija (si hay) y la medida de cada cuadro dibujado.</summary>
    public void _hookFrames(WorldGame game, CreatureController cc)
    {
        if ((_hook is not null) && D.Identical(game.OnBuildFrame, _hook))
        {
            return;
        }
        System.Action<double> previous = game.OnBuildFrame;
        _hook = (double dt) =>
        {
            if (previous is { } t4_) t4_(dt);
            if (_eye is not null)
            {
                // Al bajarte, el juego pasa a primera persona: atrás otra vez.
                if (game.FirstPersonAmount > 0.01)
                {
                    game.Zoom(40.0);
                }
                game.FollowOverride(_eye, D.Also((_look - _eye), o5_ => { o5_.Normalize(); }), 1.0);
            }
            else
            {
                game.FollowOverride(null, null, 0.0);
            }
            var st = _stat;
            if (st is null)
            {
                return;
            }
            st.Frame(dt);
            var ridden = cc.DebugRidden;
            if (ridden is not null)
            {
                st.Air(ridden.Airborne);
            }
            if ((ridden is null) || (_g is null) || _clock < _seatFrom)
            {
                return;
            }
            var up = game.LocalState.Rider.Position.Normalized();
            var shift = game.CreatureSeatShift;
            st.Seat(shift.Dot(up), game.CreatureSeatPitch, dt, shift.Length >= 0.6 * _g.Size - 1e-4);
        };
        game.OnBuildFrame = _hook;
    }

    public bool _tick(double dt)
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
        _hookFrames(game, cc);
        var w = game.FlightWorld;
        var r = game.LocalState.Rider;
        double t = _clock - _at;
        if (_clock > 14L)
        {
            _fps.Add(D.R(game.Fps.Value));
        }
        var up = r.Position.Normalized();
        double alt = r.Position.Length - w.SurfaceRadius(up);
        // Un aletazo cada 0,5 s (Espacio apretado un instante).
        bool flap = (D.Mod((t * 2L), 1L)) < 0.12;
        switch (_phase)
        {
            case 0:
                if (_clock > 8L)
                {
                    _measure("sin montura");
                }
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
                var all = D.Build(new DartList<SpeciesDef>(), l6_ =>
                {
                    l6_.AddAll(PlanetCodex.Active.Species);
                    l6_.AddAll(PlanetCodex.Active.Legends.Map((System.Func<Legend, SpeciesDef>)((Legend l) => l.Species)));
                });
                var fly = all.Where(MountTuning.Flies).ToList();
                _sp = _named(MountTuning.Flies) ?? (fly.IsEmpty ? (SpeciesDef)(null) : (SpeciesDef)(((SpeciesDef)(object)fly.First)));
                if (_sp is null)
                {
                    return _fail("Ninguna vuela (¿--codice planeta?).");
                }
                _g = CreatureGenome.Create(_sp, 3L);
                (Vector3, Vector3)? flat = _flatSpot(w, r.Position);
                if (flat is null)
                {
                    return _fail("Sin llano a < 600 u.");
                }
                _spot = flat.Value.Item1;
                _dir = flat.Value.Item2;
                _stand(w, r, _spot, _dir);
                _summon(cc);
                _log(($"Monta {_sp.Name} (#{_sp.Number}), tamaño " + $"{D.ToStringAsFixed(_g.Size, 2L)}, pesada " + $"{D.S(MountTuning.HeavyFlyer(_g))}, {_sp.Ways.Label}."));
                _measure(null);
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
                _measure("montada quieta");
                _next(2L);
                break;
            case 2:
                // Quieta, de lado: alas plegadas.
                // La misma foto sin los hilos de viento: ¿las rayas son hilos?
                _side(r, 5.0, 1.2);
                if (t > 2L)
                {
                    _shot("01_quieta_de_lado");
                }
                WindWispsRenderer.DebugHidden = t > 2.4 && t < 3.2;
                if (t > 2.9)
                {
                    _shot("01b_quieta_sin_hilos");
                }
                if (t < 3.3)
                {
                    return true;
                }
                WindWispsRenderer.DebugHidden = false;
                _eye = null;
                _measure("galope y despegue");
                _next(3L);
                break;
            case 3:
                // Galope 3 s y despega a aletazos.
                if (!_takeOff(game, r, t, flap))
                {
                    return _fail("No despegó.");
                }
                if (r.Mode == MotionMode.Airborne)
                {
                    _top = alt;
                    _measure("aletea");
                    _next(4L);
                }
                break;
            case 4:
                // Aletea subiendo 10 s: el jinete no se hunde ni cabecea.
                game.DebugJump = false;
                game.DebugWalk = null;
                game.DebugBoost = false;
                game.DebugAir = new FlightInput(action: flap, pitch: 0.35);
                WindWispsRenderer.DebugHidden = t > 2.6 && t < 3.4;
                if (t > 1.2 && t < 3.5)
                {
                    _side(r, 5.0, 0.5);
                    if (t > 2.2)
                    {
                        _shot("02_aletea_de_lado");
                    }
                    if (t > 3.1)
                    {
                        _shot("02b_aletea_sin_hilos");
                    }
                }
                else if (t >= 3.5 && t < 6L)
                {
                    _behind(r, 6.0, 2.0);
                    if (t > 4.5)
                    {
                        _shot("03_aletea_desde_atras");
                    }
                }
                else
                {
                    _eye = null;
                }
                if (t < 10L)
                {
                    return true;
                }
                _log(($"Aletea 10 s: sube {D.ToStringAsFixed((alt - _top), 1L)} u (a " + $"{D.ToStringAsFixed(alt, 1L)} u), a {D.ToStringAsFixed(r.Speed, 1L)} " + "u/s."));
                _sum = _n = 0.0;
                _measure("planea");
                _next(5L);
                break;
            case 5:
                // Sin teclas: planea entre aletazos.
                game.DebugAir = new FlightInput();
                if (t > 2L)
                {
                    _sum += r.Climb;
                    _n++;
                }
                if (t > 2.5 && t < 5L)
                {
                    _side(r, 5.0, 0.5);
                    if (t > 3.5)
                    {
                        _shot("04_planea_de_lado");
                    }
                }
                else
                {
                    _eye = null;
                }
                if (t < 8L)
                {
                    return true;
                }
                _log(($"Planea 8 s sin teclas: {D.ToStringAsFixed((_sum / System.Math.Max((double)1L, _n)), 2L)} " + $"u/s de subida, a {D.ToStringAsFixed(r.Speed, 1L)} u/s."));
                _v0 = _minSpeed = r.Speed;
                _measure("frena (W)");
                _next(6L);
                break;
            case 6:
                game.DebugAir = new FlightInput(pitch: 1.0);
                _minSpeed = System.Math.Min(_minSpeed, r.Speed);
                if (t > 1.5 && t < 3.5)
                {
                    _side(r, 5.0, 0.5);
                    if (t > 2.5)
                    {
                        _shot("05_frena_W_de_lado");
                    }
                }
                else
                {
                    _eye = null;
                }
                if (t < 4L)
                {
                    return true;
                }
                _log(($"Frena 4 s con W: de {D.ToStringAsFixed(_v0, 1L)} a " + $"{D.ToStringAsFixed(_minSpeed, 1L)} u/s."));
                _maxSpeed = r.Speed;
                _measure("pica (S)");
                _next(7L);
                break;
            case 7:
                game.DebugAir = new FlightInput(pitch: -1.0);
                _maxSpeed = System.Math.Max(_maxSpeed, r.Speed);
                if (t > 1L && t < 3L)
                {
                    _behind(r, 7.0, 2.5);
                    if (t > 1.8)
                    {
                        _shot("06_pica_S_desde_atras");
                    }
                }
                else
                {
                    _eye = null;
                }
                if (t < 4L && alt > 10L)
                {
                    return true;
                }
                _log(($"Pica {D.ToStringAsFixed(t, 1L)} s con S: tope " + $"{D.ToStringAsFixed(_maxSpeed, 1L)} u/s (spec " + $"{D.ToStringAsFixed(MountTuning.ForGenome(_g).MaxSpeed, 1L)})."));
                _eye = null;
                _measure("aterriza");
                _next(8L);
                break;
            case 8:
                game.DebugAir = new FlightInput(pitch: -0.6);
                if (r.IsGrounded)
                {
                    _log(($"Aterrizó en {D.ToStringAsFixed(t, 1L)} s, corriendo a " + $"{D.ToStringAsFixed(r.Speed, 1L)} u/s."));
                    _side(r, 6.0, 1.0);
                    _measure("montada en el suelo");
                    _next(9L);
                }
                else if (t > 60L)
                {
                    return _fail("No aterrizó en 60 s.");
                }
                break;
            case 9:
                game.DebugAir = null;
                _drive(game, r, boost: false, stop: true);
                if (t > 1.5)
                {
                    _shot("07_aterrizo");
                }
                if (t < 2.5)
                {
                    return true;
                }
                _eye = null;
                _measure("despega otra vez");
                _next(10L);
                break;
            case 10:
                if (r.Mode != MotionMode.Airborne)
                {
                    if (!_takeOff(game, r, t, flap))
                    {
                        return _fail("No redespegó.");
                    }
                    return true;
                }
                game.DebugJump = false;
                game.DebugWalk = null;
                game.DebugBoost = false;
                game.DebugAir = new FlightInput(action: flap, pitch: 0.35);
                if (alt < 14L && t < 30L)
                {
                    return true;
                }
                // Te bajas a ~14 u: la cámara queda fija de costado.
                _fixedSide(r, 9.0, 2.0);
                cc.DebugDismount();
                game.DebugAir = null;
                _log(($"Te bajas en el aire a {D.ToStringAsFixed(alt, 1L)} u, a " + $"{D.ToStringAsFixed(r.Speed, 1L)} u/s."));
                _measure("desmontada");
                _next(11L);
                break;
            case 11:
                if (t > 0.7)
                {
                    _shot("08_desmonta_en_el_aire");
                }
                var b = cc.DebugCompanion;
                bool landed = (b is not null) && (!b.Airborne);
                if ((!landed) && t < 40L)
                {
                    return true;
                }
                if (b is not null)
                {
                    var p = b.SaddleSpine;
                    var u = p.Normalized();
                    var f = (b.Forward - (u * b.Forward.Dot(u)));
                    f.Normalize();
                    var side = u.Cross(f);
                    side.Normalize();
                    _eye = p + (side * 6.0) + (u * 1.5);
                    _look = p;
                }
                _log(landed ? $"Ella bajó sola y se posó a los {D.ToStringAsFixed(t, 1L)} s." : "Ella no se posó en 40 s.");
                _measure(null);
                _next(12L);
                break;
            case 12:
                if (t > 0.6)
                {
                    _shot("09_baja_sola");
                }
                if (t < 1.2)
                {
                    return true;
                }
                return _finish();
        }
        return true;
    }

    public bool _tickGlide(double dt)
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
        _hookFrames(game, cc);
        var w = game.FlightWorld;
        var r = game.LocalState.Rider;
        double t = _clock - _at;
        if (_clock > 14L)
        {
            _fps.Add(D.R(game.Fps.Value));
        }
        var up = r.Position.Normalized();
        double alt = r.Position.Length - w.SurfaceRadius(up) - MountTuning.SaddleHeight(_g ?? CreatureGenome.Create(_glider(), 1L));
        switch (_phase)
        {
            case 0:
                if (_clock > 8L)
                {
                    _measure("sin montura");
                }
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
                _sp = _glider();
                _g = CreatureGenome.Create(_sp, 3L);
                // La térmica más cercana sobre tierra.
                var me = r.Position.Normalized();
                var th = w.Thermals.Thermals.ToList();
                th.Sort((Thermal a, Thermal b2) => D.Compare(me.Dot(b2.Direction), me.Dot(a.Direction)));
                if (th.IsEmpty)
                {
                    return _fail("Sin térmicas.");
                }
                // La primera con llano alrededor (sin agua, la tierra a ±3 u hasta
                // 30 u): junto a un barranco se posaba en la pared.
                var c = th.FirstWhere((Thermal c2) => _flatAround(w, c2.Direction), orElse: () => ((Thermal)(object)th.First));
                _axis = c.Direction.Clone();
                var tan = _tangent(_axis);
                var ground = (_axis * w.SurfaceRadius(_axis)) + (tan * 16.0);
                _dir = (-tan).Clone();
                _stand(w, r, ground, _dir);
                _summon(cc);
                _log(($"Monta {_sp.Name} (#{_sp.Number}), tamaño " + $"{D.ToStringAsFixed(_g.Size, 2L)}, {_sp.GlidePart.EnumName}, " + $"{_sp.Ways.Label}. Térmica: radio {D.ToStringAsFixed(c.Radius, 1L)}, " + $"empuje {D.ToStringAsFixed(c.Strength, 1L)}, alto " + $"{D.ToStringAsFixed(c.Height, 0L)} u, a " + $"{D.ToStringAsFixed((me.AngleTo(c.Direction) * w.SeaRadius), 0L)} u."));
                _measure(null);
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
                _measure("montada quieta");
                _next(2L);
                break;
            case 2:
                _side(r, 5.0, 1.2);
                if (t > 2L)
                {
                    _shot("p01_quieta_de_lado");
                }
                if (t < 3L)
                {
                    return true;
                }
                // A 25 u, 16 u afuera de la columna, mirando hacia ella.
                _launch(r, up, 25.0);
                _a0 = 25.0;
                _measure("planea");
                _next(3L);
                break;
            case 3:
                game.DebugAir = new FlightInput();
                if (t > 1.5)
                {
                    _maxSink = System.Math.Max(_maxSink, -r.Climb);
                }
                if (t > 1.2 && t < 2.4)
                {
                    _side(r, 5.0, -0.8);
                    _shot("p02_planea_de_lado");
                }
                else
                {
                    _eye = null;
                }
                if (t > 3L)
                {
                    _shot("p03_planea");
                }
                double d = _flatDist(r.Position, _axis);
                if (d > 2.5 && t < 8L)
                {
                    return true;
                }
                _log(("Planeando hacia la columna: baja a lo más " + $"{D.ToStringAsFixed(_maxSink, 2L)} u/s a " + $"{D.ToStringAsFixed(r.Speed, 1L)} u/s."));
                _a0 = alt;
                _measure("térmica");
                _next(4L);
                break;
            case 4:
                // Gira en la columna (A apretada, como el jugador).
                game.DebugAir = new FlightInput(turn: 1.0);
                if (t > 8L)
                {
                    _shot("p04_gira_en_la_termica");
                }
                if (t > 9L && t < 10L)
                {
                    _behind(r, 9.0, 6.0);
                    _shot("p05_termica_desde_atras");
                }
                else if (t >= 10L)
                {
                    _eye = null;
                }
                if (t < 18L)
                {
                    return true;
                }
                _log(($"18 s girando en la térmica: de {D.ToStringAsFixed(_a0, 1L)} a " + $"{D.ToStringAsFixed(alt, 1L)} u sobre el suelo."));
                _v0 = _minSpeed = r.Speed;
                _maxSink = 0.0;
                _measure("frena (W)");
                _next(5L);
                break;
            case 5:
                game.DebugAir = new FlightInput(pitch: 1.0);
                _minSpeed = System.Math.Min(_minSpeed, r.Speed);
                if (t > 1L)
                {
                    _maxSink = System.Math.Max(_maxSink, -r.Climb);
                }
                if (t > 1L && t < 2.5)
                {
                    _side(r, 5.0, -0.8);
                    if (t > 1.8)
                    {
                        _shot("p06_frena_W_de_lado");
                    }
                }
                else
                {
                    _eye = null;
                }
                if (t < 3L)
                {
                    return true;
                }
                _log(($"Frena 3 s con W: de {D.ToStringAsFixed(_v0, 1L)} a " + $"{D.ToStringAsFixed(_minSpeed, 1L)} u/s, baja a lo más " + $"{D.ToStringAsFixed(_maxSink, 2L)} u/s."));
                _maxSpeed = r.Speed;
                _maxSink = 0.0;
                _measure("pica (S)");
                _next(6L);
                break;
            case 6:
                game.DebugAir = new FlightInput(pitch: -1.0);
                _maxSpeed = System.Math.Max(_maxSpeed, r.Speed);
                _maxSink = System.Math.Max(_maxSink, -r.Climb);
                if (t > 0.8 && t < 2.2)
                {
                    _behind(r, 7.0, 2.5);
                    if (t > 1.4)
                    {
                        _shot("p07_pica_S_desde_atras");
                    }
                }
                else
                {
                    _eye = null;
                }
                if (t < 3L && alt > 6L)
                {
                    return true;
                }
                _log(($"Pica {D.ToStringAsFixed(t, 1L)} s con S: tope " + $"{D.ToStringAsFixed(_maxSpeed, 1L)} u/s, baja a " + $"{D.ToStringAsFixed(_maxSink, 1L)} u/s."));
                _maxSink = 0.0;
                _measure("alas cerradas");
                _next(7L);
                break;
            case 7:
                // Espacio cierra las alas; 1,5 s después, otra vez las abre.
                game.DebugAir = new FlightInput(action: t < 0.1 || (t > 1.5 && t < 1.6));
                if (t > 0.8 && t < 1.4)
                {
                    _maxSink = System.Math.Max(_maxSink, -r.Climb);
                    _shot("p08_alas_cerradas");
                }
                if (t < 3L && alt > 2L)
                {
                    return true;
                }
                _log(($"Con Espacio cierra las alas (cae a {D.ToStringAsFixed(_maxSink, 1L)} " + $"u/s) y las vuelve a abrir: ahora {D.ToStringAsFixed((-r.Climb), 2L)} " + $"u/s, cerradas {D.S(r.WingsShut)}."));
                _a0 = alt;
                _measure("remonta");
                _next(8L);
                break;
            case 8:
                game.DebugAir = new FlightInput(boost: true);
                if (t > 2L)
                {
                    _shot("p09_remonta");
                }
                if (t < 3L && (!r.IsGrounded))
                {
                    return true;
                }
                _log(($"Remonta {D.ToStringAsFixed(t, 1L)} s con Shift: " + $"{D.ToStringAsFixed((alt - _a0), 1L)} u (estamina " + $"{D.ToStringAsFixed(game.MountStamina.Value, 0L)})."));
                _measure("aterriza");
                _next(9L);
                break;
            case 9:
                game.DebugAir = new FlightInput(pitch: -1.0);
                if (r.IsGrounded)
                {
                    _log(($"Aterrizó en {D.ToStringAsFixed(t, 1L)} s, a " + $"{D.ToStringAsFixed(r.Speed, 1L)} u/s, golpe {D.ToStringAsFixed(r.Impact, 1L)}, " + $"pendiente {D.ToStringAsFixed(_slope(w, r.Position), 0L)}°."));
                    _side(r, 6.0, 1.0);
                    _measure("montada en el suelo");
                    _landAt = r.Position.Clone();
                    _landFwd = r.Forward.Clone();
                    _next(10L);
                }
                else if (t > 60L)
                {
                    return _fail("No aterrizó en 60 s.");
                }
                break;
            case 10:
                game.DebugAir = null;
                if (t > 1.5)
                {
                    _shot("p10_aterrizo");
                }
                if (t < 2.5)
                {
                    return true;
                }
                var up0 = r.Position.Normalized();
                double yawOf(Vector3 f)
                {
                    return System.Math.Atan2(f.Dot(up0.Cross(_tangent(up0))), f.Dot(_tangent(up0)));
                }
                double turn = ((yawOf(r.Forward) - yawOf(_landFwd)) * 180L) / System.Math.PI;
                turn = (D.Mod((turn + 540L), 360L)) - 180L;
                _log(($"En el suelo 2,5 s: se corrió {D.ToStringAsFixed((r.Position - _landAt).Length, 1L)} u, " + $"giró {D.ToStringAsFixed(turn, 0L)}°, pendiente {D.ToStringAsFixed(_slope(w, r.Position), 0L)}°."));
                _eye = null;
                _launch(r, r.Position.Normalized(), 16.0);
                _measure("planea otra vez");
                _next(11L);
                break;
            case 11:
                game.DebugAir = new FlightInput();
                if (t < 2L)
                {
                    return true;
                }
                _fixedSide(r, 9.0, 2.0);
                cc.DebugDismount();
                game.DebugAir = null;
                _log(($"Te bajas en el aire a {D.ToStringAsFixed(alt, 1L)} u, a " + $"{D.ToStringAsFixed(r.Speed, 1L)} u/s."));
                _measure("desmontada");
                _next(12L);
                break;
            case 12:
                if (t > 0.7)
                {
                    _shot("p11_desmonta_en_el_aire");
                }
                var b = cc.DebugCompanion;
                bool landed = (b is not null) && (!b.Airborne);
                if ((!landed) && t < 40L)
                {
                    return true;
                }
                if (b is not null)
                {
                    var p = b.SaddleSpine;
                    var u = p.Normalized();
                    var f = (b.Forward - (u * b.Forward.Dot(u)));
                    f.Normalize();
                    var side = u.Cross(f);
                    side.Normalize();
                    _eye = p + (side * 6.0) + (u * 1.5);
                    _look = p;
                }
                _log(landed ? $"Ella bajó sola y se posó a los {D.ToStringAsFixed(t, 1L)} s." : "Ella no se posó en 40 s.");
                _measure(null);
                _next(13L);
                break;
            case 13:
                if (t > 0.6)
                {
                    _shot("p12_baja_sola");
                }
                if (t < 1.2)
                {
                    return true;
                }
                return _finish();
        }
        return true;
    }

    public bool _tickStand(double dt)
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
        _hookFrames(game, cc);
        var w = game.FlightWorld;
        var r = game.LocalState.Rider;
        double t = _clock - _at;
        // La cámara de costado de la compañera, a la altura de las rodillas.
        void sideOf(double @out)
        {
            var b = cc.DebugCompanion;
            if (b is null)
            {
                return;
            }
            var p = b.SaddleSpine;
            var u = p.Normalized();
            var along = b.Spine.Point(0L) - b.Spine.Point(b.Spine.Count - 1);
            var f = (along - (u * along.Dot(u)));
            f.Normalize();
            var side = u.Cross(f);
            side.Normalize();
            double low = MountTuning.SaddleHeight(_g) * 0.5;
            _eye = p + (side * @out) - (u * (low * 0.3));
            _look = p - (u * low);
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
                _sp = _named((SpeciesDef _1) => true, seeds: DartList<long>.Unmodifiable(new long[] { 7L, 42L, 1234L }));
                if (_sp is null)
                {
                    return _fail("Falta --especie.");
                }
                _g = CreatureGenome.Create(_sp, 1L);
                (Vector3, Vector3)? flat = _flatSpot(w, r.Position);
                if (flat is null)
                {
                    return _fail("Sin llano a < 600 u.");
                }
                _spot = flat.Value.Item1;
                _dir = flat.Value.Item2;
                _stand(w, r, _spot, _dir);
                _summon(cc);
                _log(($"Compañera {_sp.Name} (#{_sp.Number}), pata " + $"{D.ToStringAsFixed(_g.LegLength, 2L)} u, lomo " + $"{D.ToStringAsFixed(_g.SpineLength, 2L)} u."));
                _next(1L);
                break;
            case 1:
                if (t < 4L)
                {
                    return true;
                }
                sideOf(6.5 * _g.Size);
                if (t > 5L)
                {
                    _shot("r01_parada_de_lado");
                }
                if (t < 6L)
                {
                    return true;
                }
                _next(2L);
                break;
            case 2:
                // El jinete anda (sin Shift) y ella lo sigue.
                _drive(game, r, boost: false);
                sideOf(6.5 * _g.Size);
                if (t > 5L)
                {
                    _shot("r02_andando_de_lado");
                }
                if (t > 5.6)
                {
                    _shot("r03_andando_de_lado_2");
                }
                if (t < 6.2)
                {
                    return true;
                }
                _drive(game, r, boost: false, stop: true);
                _next(3L);
                break;
            case 3:
                sideOf(6.5 * _g.Size);
                if (t > 3L)
                {
                    _shot("r04_parada_otra_vez");
                }
                if (t < 3.6)
                {
                    return true;
                }
                return _finish();
        }
        return true;
    }

    /// <summary>Galope 3 s y aletazos hasta despegar. False si no despegó en 9 s.</summary>
    public bool _takeOff(WorldGame game, FlightState r, double t, bool flap)
    {
        _drive(game, r, boost: true);
        game.DebugJump = t > 3L && flap;
        if ((!r.IsGrounded) && (r.Mode == MotionMode.Airborne))
        {
            _log(($"Despegó a los {D.ToStringAsFixed((t - 3L), 2L)} s de aletear, a " + $"{D.ToStringAsFixed(r.Speed, 1L)} u/s."));
            return true;
        }
        return t <= 12L;
    }

    /// <summary>La planeadora, montada, a [height] u sobre donde está, planeando.</summary>
    public void _launch(FlightState r, Vector3 up, double height)
    {
        var o7_ = r;
        o7_.Position = up * (r.Position.Length + height);
        o7_.Mode = MotionMode.Falling;
        o7_.Hop = false;
        o7_.Climb = 0.0;
        o7_.Speed = MountTuning.GlideSpeed(_g);
    }

    public void _summon(CreatureController cc)
    {
        var party = cc.Party.Party;
        if (party.Length >= CompanionParty.Size)
        {
            party.RemoveLast();
        }
        cc.Party.Add(new Companion(genome: _g, name: _sp.Name));
        cc.DebugSummon(party.Length - 1);
    }

    /// <summary>
    /// La de `--especie` que cumpla [ok], por nombre o número (null: no
    /// se pidió o no hay).
    /// </summary>
    public SpeciesDef _named(System.Func<SpeciesDef, bool> ok, DartList<long> seeds = null)
    {
        seeds ??= new DartList<long>();
        var q = Species;
        if (q is null)
        {
            return null;
        }
        var want = DartString.ToLowerCase(DartString.ReplaceAll(q, "_", " "));
        var all = D.Build(new DartList<SpeciesDef>(), l8_ =>
        {
            l8_.AddAll(PlanetCodex.Active.Species);
            l8_.AddAll(PlanetCodex.Active.Legends.Map((System.Func<Legend, SpeciesDef>)((Legend l) => l.Species)));
            l8_.AddAll(CreatureFamilyLib.ClassicSpecies);
            foreach (long seed in seeds)
            {
                l8_.AddAll(PlanetCodex.Generate(seed).Species);
            }
        });
        foreach (var s in all)
        {
            if (ok(s) && (DartString.ToLowerCase(s.Name) == want))
            {
                return s;
            }
        }
        foreach (var s in all)
        {
            if (ok(s) && ($"{s.Number}" == want))
            {
                return s;
            }
        }
        _log($"No hay «{q}» que sirva: va la de siempre.");
        return null;
    }

    /// <summary>La tabla de tramos y los FPS; cierra la corrida.</summary>
    public bool _finish()
    {
        var s = D.Build(new DartList<double>(), l9_ =>
        {
            l9_.AddAll(_fps);
        });
        s.Sort();
        double avg = _fps.IsEmpty ? (double)(0L) : (double)(_fps.Reduce((double a, double b) => a + b) / _fps.Length);
        _log(($"FPS: promedio {D.ToStringAsFixed(avg, 1L)}, el 5 % más bajo " + $"{D.S(s.IsEmpty ? (object)(0L) : (object)(D.ToStringAsFixed(s[D.DivInt(s.Length, 20)], 1L)))}."));
        _log("");
        _log(Stat.Header);
        foreach (var e in _stats.Entries)
        {
            _log(((Stat)(object)e.Value).Line(((string)(object)e.Key)));
        }
        _write("estado.txt", "fin");
        return false;
    }

    /// <summary>Pendiente del suelo (°) en [p], con muestras a ±1 u.</summary>
    public static double _slope(FlightWorld w, Vector3 p)
    {
        var axis = p.Normalized();
        var t = _tangent(axis);
        var b = axis.Cross(t);
        b.Normalize();
        double h(Vector3 d)
        {
            return w.SurfaceRadius(((axis * p.Length) + d).Normalized());
        }
        double gx = (h(t) - h(-t)) / 2L;
        double gy = (h(b) - h(-b)) / 2L;
        return (System.Math.Atan(System.Math.Sqrt(gx * gx + gy * gy)) * 180L) / System.Math.PI;
    }

    public static bool _flatAround(FlightWorld w, Vector3 axis)
    {
        double h0 = w.SurfaceRadius(axis);
        if (w.IsWater(axis))
        {
            return false;
        }
        var t = _tangent(axis);
        var b = axis.Cross(t);
        b.Normalize();
        foreach (double rad in DartList<double>.Unmodifiable(new double[] { 10.0, 20.0, 30.0 }))
        {
            for (long k = 0; k < 12; k++)
            {
                double a = (2L * System.Math.PI * k) / 12L;
                var q = ((axis * h0) + (t * (rad * System.Math.Cos(a))) + (b * (rad * System.Math.Sin(a)))).Normalized();
                if (w.IsWater(q) || System.Math.Abs((w.SurfaceRadius(q) - h0)) > 3L)
                {
                    return false;
                }
            }
        }
        return true;
    }

    public static double _flatDist(Vector3 p, Vector3 axis)
    {
        return p.Normalized().AngleTo(axis) * p.Length;
    }

    public void _behind(FlightState r, double back, double high)
    {
        var up = r.Position.Normalized();
        var f = (r.Forward - (up * r.Forward.Dot(up)));
        f.Normalize();
        _eye = r.Position - (f * back) + (up * high);
        _look = r.Position;
    }

    public void _side(FlightState r, double @out, double high)
    {
        var up = r.Position.Normalized();
        var f = (r.Forward - (up * r.Forward.Dot(up)));
        f.Normalize();
        var side = up.Cross(f);
        side.Normalize();
        _eye = r.Position + (side * @out) - (f * 1.5) + (up * high);
        _look = r.Position - (up * 0.3);
    }

    /// <summary>
    /// Cámara quieta de costado, un poco adelante, mirando hacia abajo:
    /// para ver al jinete caer y a la montura bajar sola.
    /// </summary>
    public void _fixedSide(FlightState r, double @out, double high)
    {
        var up = r.Position.Normalized();
        var f = (r.Forward - (up * r.Forward.Dot(up)));
        f.Normalize();
        var side = up.Cross(f);
        side.Normalize();
        _eye = r.Position + (side * @out) + (f * 4.0) + (up * high);
        _look = r.Position + (f * 4.0) - (up * 4.0);
    }

    public void _drive(WorldGame game, FlightState r, bool boost, bool stop = false)
    {
        var up = r.Position.Normalized();
        var f = _dir - (up * _dir.Dot(up));
        var o10_ = game;
        o10_.DebugBoost = boost && (!stop);
        o10_.DebugWalk = stop ? (Vector3)(null) : (Vector3)(f.Normalized());
    }

    public void _next(long phase)
    {
        _phase = phase;
        _at = _clock;
    }

    public void _stand(FlightWorld w, FlightState r, Vector3 at, Vector3 dir)
    {
        var up = at.Normalized();
        var f = dir - (up * dir.Dot(up));
        var o11_ = r;
        o11_.Position = up * (w.SurfaceRadius(up) + 0.3);
        o11_.Forward = f.Normalized();
        o11_.Speed = 0.0;
        o11_.Mode = MotionMode.Grounded;
        o11_.InWater = false;
    }

    /// <summary>
    /// La planeadora con la parte de [part] (alas cortas: la de la pradera,
    /// que siempre hay), o la de `--especie`.
    /// </summary>
    public SpeciesDef _glider()
    {
        var named = _named((SpeciesDef s) => s.AirStyle == AirStyle.Glide);
        if (named is not null)
        {
            return named;
        }
        var all = PlanetCodex.Active.Species;
        return all.FirstWhere((SpeciesDef s) => (s.AirStyle == AirStyle.Glide) && (s.GlidePart == Part) && ((Part != GlidePart.ShortWings) || s.Habitats.Contains(Habitat.Meadow)), orElse: () => all.FirstWhere((SpeciesDef s) => (s.AirStyle == AirStyle.Glide) && (s.GlidePart == Part), orElse: () => all.FirstWhere((SpeciesDef s) => s.AirStyle == AirStyle.Glide)));
    }

    /// <summary>
    /// Un llano cerca de [from]: 120 u por delante sin agua y la tierra a
    /// ±1,2 u (para galopar y despegar).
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
        var o12_ = up.Cross((System.Math.Abs(up.Y) < 0.9) ? Vector3.Create(0.0, 1.0, 0.0) : Vector3.Create(1.0, 0.0, 0.0));
        o12_.Normalize();
        return o12_;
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

/// <summary>
/// Lo medido en un tramo: el cuadro (ms), las criaturas y la montura
/// (`SubLaps`, ms por cuadro) y la silla: cuánto sube y baja el asiento
/// del jinete respecto de su base, su cabeceo y cuántos cuadros se
/// recortó (el jinete no alcanzó la silla: se hunde o flota).
/// </summary>
public partial class Stat
{
    public static readonly string Header = ("tramo | cuadros | ms prom | ms p95 | criaturas ms | montura ms | " + "silla sube/baja (u) | cabeceo (°) | cabeceo máx (°/s) | recortes | " + "aire↔suelo");
    public readonly DartList<double> _ms = new DartList<double>();
    public double Creatures = 0.0;
    public double Mount = 0.0;
    public double _vLo = DartDouble.Infinity;
    public double _vHi = -DartDouble.Infinity;
    public double _pLo = DartDouble.Infinity;
    public double _pHi = -DartDouble.Infinity;
    public double _pRate = 0.0;
    public double? _lastP;
    public long _seatN = 0;
    public long _clamped = 0;
    public bool? _wasAir;
    public long _flips = 0;

    public void Frame(double dt)
    {
        _ms.Add(dt * 1000L);
    }

    /// <summary>
    /// Cuántas veces el cuerpo montado pasó del aire al suelo o al revés:
    /// en el suelo, prenderse y apagarse cada cuadro es un vaivén.
    /// </summary>
    public void Air(bool airborne)
    {
        if ((_wasAir is not null) && (_wasAir != airborne))
        {
            _flips++;
        }
        _wasAir = airborne;
    }

    public void Seat(double v, double pitch, double dt, bool clamped)
    {
        _seatN++;
        if (clamped)
        {
            _clamped++;
        }
        _vLo = System.Math.Min(_vLo, v);
        _vHi = System.Math.Max(_vHi, v);
        _pLo = System.Math.Min(_pLo, pitch);
        _pHi = System.Math.Max(_pHi, pitch);
        double? last = _lastP;
        if ((last is not null) && dt > 0L)
        {
            _pRate = System.Math.Max(_pRate, System.Math.Abs((pitch - last.Value)) / dt);
        }
        _lastP = pitch;
    }

    public string Line(string name)
    {
        long n = _ms.Length;
        if (n == 0)
        {
            return $"{name} | 0";
        }
        var flips = $" | {_flips}";
        var s = D.Build(new DartList<double>(), l13_ =>
        {
            l13_.AddAll(_ms);
        });
        s.Sort();
        double avg = _ms.Reduce((double a, double b) => a + b) / n;
        string f(double x, long d = 2)
        {
            return D.ToStringAsFixed(x, d);
        }
        const double deg = 57.29577951308232;
        string seat = (_seatN == 0) ? "- | - | - | -" : ($"{f(_vLo)}..{f(_vHi)} ({f(_vHi - _vLo)}) | " + $"{f(_pLo * deg, 1L)}..{f(_pHi * deg, 1L)} | " + $"{f(_pRate * deg, 0L)} | {_clamped} de {_seatN}");
        return ($"{name} | {n} | {f(avg)} | {f(s[D.Clamp(D.Floor((n * 0.95)), 0L, n - 1)])} | " + $"{f(Creatures / n, 3L)} | {f(Mount / n, 3L)} | {seat}{flips}");
    }
}
