// Traducido de features/camp/presentation/bosque_photo.dart.
#nullable disable
namespace Worldloom.Features.Camp.Presentation;


/// <summary>
/// `--foto-bosque &lt;carpeta&gt;` (`scenery_v2.md` §24): con `--prueba`, saca
/// un bosque de pinos (de lejos y un pino de cerca), arbustos de cerca,
/// rocas y un árbol de hoja con viento fuerte (dos cuadros a 0,6 s: el
/// pie del tronco no debe moverse entre uno y otro). Cada vista se
/// anuncia en `estado.txt` (un script saca la captura) y lo encontrado y
/// desde dónde se sacó cada foto va a `medidas.txt`.
/// </summary>
public partial class BosquePhoto
{
    /// <summary>Carpeta de las fotos (null: apagado). La pone `main.dart`.</summary>
    public static string Dir;
    /// <summary>
    /// `--roble` (§26.5): en vez de pinos, arbustos y rocas, un roble a
    /// 20/30/60/90/120 u (los fundidos de nivel), uno de cerca y un claro
    /// con robles de día.
    /// </summary>
    public static bool Oaks = false;
    /// <summary>
    /// `--pino` (o `--especie birch`) con `--roble`: la misma secuencia,
    /// sobre otra especie.
    /// </summary>
    public static PlantKind Species = PlantKind.Oak;
    /// <summary>`--distancias 6,10,14`: las distancias de la secuencia (u).</summary>
    public static DartList<double> Steps = DartList<double>.Unmodifiable(new double[] { 20.0, 30.0, 60.0, 90.0, 120.0 });
    public static BosquePhoto _run;
    public double _clock = 0.0;
    public double _at = 0.0;
    public long _phase = 0;
    public System.Action<double> _hook;
    public Vector3 _eye;
    public Vector3 _look;
    public SceneryTreeSource _trees;
    public ResourceNode _pine;
    public ResourceNode _bush;
    public ResourceNode _rock;
    public ResourceNode _windy;
    public Vector3 _grove;
    /// <summary>
    /// El rumbo de la secuencia de distancias del roble: uno solo para las
    /// cinco, como quien camina hacia él (antes cada distancia buscaba su
    /// lugar y, tapado por una loma, se quedaba mirando el pasto).
    /// </summary>
    public double? _oakLine;
    public string _lastShot;
    public string _framed;
    public WorldGame _game;
    public double? _lomaAngle;

    public struct CtorPrivate { }
    public BosquePhoto(CtorPrivate _)
    {
    }

    /// <summary>Prefijo de las fotos de la secuencia.</summary>
    public static string _tag
    {
        get => ((string)(Species switch
        {
            var c1_ when c1_ == PlantKind.Pine => "pino",
            var c2_ when c2_ == PlantKind.Oak => "roble",
            var k => k.EnumName,
        }));
    }

    public static void Start()
    {
        if ((Dir is null) || (_run is not null))
        {
            return;
        }
        var run = _run = new BosquePhoto(default(BosquePhoto.CtorPrivate));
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

    /// <summary>Especie de un árbol en los nodos: el pino es 0, el resto índice + 1.</summary>
    public static long _speciesOf(PlantKind k)
    {
        return (k == PlantKind.Pine) ? 0L : k.Index + 1;
    }

    public bool _tick(double dt)
    {
        var camp = CampController.Live;
        if (camp is null)
        {
            return true;
        }
        var game = _game = camp.Game;
        if (!game.LoadTimes.ContainsKey("shaders"))
        {
            return true;
        }
        _clock += dt;
        // Otro sistema puede cambiar el gancho al arrancar: se vuelve a poner.
        if ((_hook is null) || (!D.Identical(game.OnBuildFrame, _hook)))
        {
            System.Action<double> previous = game.OnBuildFrame;
            _hook = (double dt2) =>
            {
                if (previous is { } t4_) t4_(dt2);
                var eye = _eye;
                if (eye is not null)
                {
                    game.FollowOverride(eye, D.Also((_look - eye), o5_ => { o5_.Normalize(); }), 1.0);
                }
            };
            game.OnBuildFrame = _hook;
        }
        // El aviso de cómo se doma tapaba la foto, y la compañera (que vuela
        // pegada a la cámara) también: se guarda.
        var cc = CreatureController.Live;
        if (cc is { } t6_) t6_.CloseTameIntro();
        if ((cc is not null) && (cc.Party.OutIndex is not null))
        {
            cc.ToggleCompanion();
        }
        var rider = game.LocalState.Rider;
        double t = _clock - _at;
        switch (_phase)
        {
            case 0:
                if (_clock < 14L || game.LocalState.Mounted)
                {
                    return true;
                }
                if (game.Weather is { } t7_) t7_.WindBaseOverride = 0.15;
                _trees ??= new SceneryTreeSource(game.FlightWorld.Sampler);
                double reach = System.Math.Min(80L + 40L * (_clock - 14L), 900.0);
                var here = rider.Position;
                var all = _trees.Near(here, reach).ToList();
                var pines = D.Build(new DartList<ResourceNode>(), l8_ =>
                {
                    foreach (var n in all)
                    {
                        if ((n.Kind == NodeKind.Tree) && (n.Species == (Oaks ? _speciesOf(Species) : 0L)))
                        {
                            l8_.Add(n);
                        }
                    }
                });
                // El pino con más pinos a menos de 14 u: el centro del bosque.
                ResourceNode best = default;
                long most = 0;
                foreach (var p2 in pines)
                {
                    long k2 = 0;
                    foreach (var q in pines)
                    {
                        if (q.Base.DistanceToSquared(p2.Base) < 14L * 14L)
                        {
                            k2++;
                        }
                    }
                    if (k2 > most || ((k2 == most) && (best is not null) && p2.Base.DistanceTo(here) < best.Base.DistanceTo(here)))
                    {
                        most = k2;
                        best = p2;
                    }
                }
                ResourceNode nearest(System.Func<ResourceNode, bool> ok)
                {
                    ResourceNode b2 = default;
                    foreach (var n in all)
                    {
                        if (!ok(n))
                        {
                            continue;
                        }
                        if (game.FlightWorld.IsWater(n.Base.Normalized()))
                        {
                            continue;
                        }
                        if ((b2 is null) || n.Base.DistanceToSquared(here) < b2.Base.DistanceToSquared(here))
                        {
                            b2 = n;
                        }
                    }
                    return b2;
                }
                // Un arbusto a campo abierto: sin rocas a menos de 6 u.
                var rocks = D.Build(new DartList<ResourceNode>(), l9_ =>
                {
                    foreach (var n in all)
                    {
                        if (n.Kind == NodeKind.Rock)
                        {
                            l9_.Add(n);
                        }
                    }
                });
                bool open(ResourceNode n)
                {
                    return rocks.Every((ResourceNode r2) => r2.Base.DistanceTo(n.Base) > 6L + r2.Scale);
                }
                var bush = nearest((ResourceNode n) => (n.Kind == NodeKind.Bush) && (n.Species == _speciesOf(PlantKind.RoundBush)) && open(n));
                var rock = nearest((ResourceNode n) => (n.Kind == NodeKind.Rock) && n.Scale > 1.0);
                var windy = nearest((ResourceNode n) => (n.Kind == NodeKind.Tree) && ((n.Species == _speciesOf(PlantKind.Oak)) || (n.Species == _speciesOf(PlantKind.TallForest))));
                if (Oaks)
                {
                    // El roble con más robles cerca (el claro) que tenga lugar para
                    // alejarse; con 3 alcanza.
                    if (((best is null) || most < 3) && _clock < 45L)
                    {
                        return true;
                    }
                    _pine = best;
                    if (best is not null)
                    {
                        var c = new Vector3(default(Vector3.CtorZero));
                        long k2 = 0;
                        foreach (var q in pines)
                        {
                            if (q.Base.DistanceToSquared(best.Base) < 14L * 14L)
                            {
                                c.Add(q.Base);
                                k2++;
                            }
                        }
                        _grove = c / (double)k2;
                    }
                    _log(($"Robles: {most} juntos; roble " + $"{((best is null) ? "ninguno" : $"{best.Id}, alto {D.ToStringAsFixed(best.Height, 1L)}")}."));
                    _next(10L);
                    return true;
                }
                if (((best is null) || most < 6 || (bush is null) || (rock is null) || (windy is null)) && _clock < 45L)
                {
                    return true;
                }
                _pine = best;
                _bush = bush;
                _rock = rock;
                _windy = windy;
                if (best is not null)
                {
                    var c = new Vector3(default(Vector3.CtorZero));
                    long k2 = 0;
                    foreach (var q in pines)
                    {
                        if (q.Base.DistanceToSquared(best.Base) < 14L * 14L)
                        {
                            c.Add(q.Base);
                            k2++;
                        }
                    }
                    _grove = c / (double)k2;
                }
                string at(ResourceNode n)
                {
                    return (n is null) ? "ninguno" : ($"{n.Id} a {D.ToStringAsFixed(n.Base.DistanceTo(here), 0L)} u, " + $"alto {D.ToStringAsFixed(n.Height, 1L)}");
                }
                _log($"Bosque de pinos: {most} pinos juntos; pino {at(best)}.");
                _log(($"Arbusto {at(bush)}. Roca {at(rock)}, ancho " + $"{D.S((rock is { } t10_ ? D.ToStringAsFixed(t10_.Scale, 1L) : default(string)))}. Árbol de hoja {at(windy)}."));
                _next(1L);
                break;
            case 1:
                var p = _pine;
                var g2 = _grove;
                if ((p is null) || (g2 is null))
                {
                    _next(2L);
                    return true;
                }
                double h3 = p.Height;
                if (t < 4L)
                {
                    var look2 = g2 + (p.Up * (h3 * 0.45));
                    _frame(game, "bosque", _spotAt(game, g2, p.Up, 0.0, h3 * 2.6 + 12L, look: look2, lift: h3 * 0.2, skip: 12.0) + (p.Up * (h3 * 0.2)), look2);
                    if (t > 3.5)
                    {
                        _shot("bosque_pinos");
                    }
                }
                else if (t < 8L)
                {
                    // Como la referencia (§25): desde abajo de la loma, lejos y con
                    // la cámara baja: los pinos contra el cielo y el pasto delante.
                    _lomaAngle ??= _downhill(game, g2, p.Up, h3 * 3.2 + 14L);
                    var look2 = g2 + (p.Up * (h3 * 0.55));
                    _frame(game, "loma", _spotAt(game, g2, p.Up, _lomaAngle.Value, h3 * 3.2 + 14L, look: look2, lift: 1.2, skip: 12.0) + (p.Up * 1.2), look2);
                    if (t > 7.5)
                    {
                        _shot("loma_referencia");
                    }
                }
                else if (t < 12L)
                {
                    var look2 = p.Base + (p.Up * (h3 * 0.5));
                    _frame(game, "pino", _spotAt(game, p.Base, p.Up, 1.2, h3 * 1.25, look: look2, lift: h3 * 0.15) + (p.Up * (h3 * 0.15)), look2);
                    if (t > 11.5)
                    {
                        _shot("pino_cerca");
                    }
                }
                else if (t < 16L)
                {
                    // Como la foto del dueño (§25): un pino entero, de costado, con
                    // la cámara a media altura.
                    var look2 = p.Base + (p.Up * (h3 * 0.45));
                    // Como la referencia: a media altura del pino y de lejos.
                    _frame(game, "pino_ref", _spotAt(game, p.Base, p.Up, 2.4, h3 * 2.6, look: look2, lift: h3 * 0.5) + (p.Up * (h3 * 0.5)), look2);
                    if (t > 15.5)
                    {
                        _shot("pino_referencia");
                    }
                }
                else
                {
                    _next(2L);
                }
                break;
            case 2:
                var b = _bush;
                var r = _rock;
                if (t < 4L)
                {
                    if (b is null)
                    {
                        _at -= 4L;
                        return true;
                    }
                    double hb = System.Math.Max(b.Height, 0.5);
                    var look2 = b.Base + (b.Up * (hb * 0.4));
                    _frame(game, "arbusto", _spotAt(game, b.Base, b.Up, 0.6, hb * 1.6 + 0.6, look: look2, lift: hb * 0.8, bushGap: hb * 1.5) + (b.Up * (hb * 0.8)), look2);
                    if (t > 3.5)
                    {
                        _shot("arbustos_cerca");
                    }
                }
                else if (t < 8L)
                {
                    if (r is null)
                    {
                        _next(3L);
                        return true;
                    }
                    double w2 = r.Scale;
                    var look2 = r.Base + (r.Up * (r.Height * 0.3));
                    _frame(game, "roca", _spotAt(game, r.Base, r.Up, 0.3, w2 * 2.2 + 2L, look: look2, lift: w2 * 0.6 + 0.4) + (r.Up * (w2 * 0.6 + 0.4)), look2);
                    if (t > 7.5)
                    {
                        _shot("rocas");
                    }
                }
                else
                {
                    _next(3L);
                }
                break;
            case 3:
                var w = _windy;
                if (w is null)
                {
                    _next(4L);
                    return true;
                }
                if (game.Weather is { } t11_) t11_.WindBaseOverride = 1.0;
                double h2 = w.Height;
                var look = w.Base + (w.Up * (h2 * 0.5));
                var eye = _spotAt(game, w.Base, w.Up, -0.8, h2 * 1.5, look: look, lift: h2 * 0.3) + (w.Up * (h2 * 0.3));
                _frame(game, "viento", eye, look);
                if (t > 6L && t < 6.5)
                {
                    _shot("viento_a");
                }
                if (t > 6.6)
                {
                    _shot("viento_b");
                }
                if (t > 7.5)
                {
                    _next(4L);
                }
                break;
            case 10:
                var o = _pine;
                var g = _grove;
                if ((o is null) || (g is null))
                {
                    _next(4L);
                    return true;
                }
                double h = o.Height;
                // A la altura de los ojos de un caminante, mirando a media copa.
                var steps = BosquePhoto.Steps;
                long k = D.Floor((t / 4L));
                // Lo que sigue a las distancias corre desde el fin de ellas.
                double u = t - (steps.Length * 4 - 20);
                if (k < steps.Length)
                {
                    double dist = steps[k];
                    var look2 = o.Base + (o.Up * (h * 0.5));
                    var a = _tangent(o.Up);
                    var b2 = o.Up.Cross(a).Normalized();
                    Vector3 eyeAt(double turn, double d)
                    {
                        return _ground(game, o.Base - (((a * System.Math.Cos(turn)) + (b2 * System.Math.Sin(turn))) * d)) + (o.Up * 1.7);
                    }
                    _oakLine ??= ((System.Func<double>)(() =>
                    {
                        double best2 = 0.0;
                        long score = -1;
                        for (long j = 0; j < 36; j++)
                        {
                            double turn = (j * System.Math.PI) / 18L;
                            long s = 0;
                            foreach (double d in steps)
                            {
                                var e = eyeAt(turn, d);
                                if (game.FlightWorld.IsWater(e.Normalized()))
                                {
                                    continue;
                                }
                                // La cámara de primera persona va más baja que el ojo
                                // pedido (el jugador se para en el suelo): la loma se
                                // mira desde ahí.
                                var low = e - (o.Up * 1.2);
                                if (_seen(e, look2, o.Base, skip: 3.0) && _overGround(game, low, look2))
                                {
                                    s += (d < 50L) ? 2L : 1L;
                                    // de cerca pesa más
                                }
                            }
                            if (s > score)
                            {
                                score = s;
                                best2 = turn;
                            }
                        }
                        _log(($"Roble: rumbo {D.Round(((best2 * 180L) / System.Math.PI))}°, " + $"se ve en {score}/8 puntos."));
                        return best2;
                    }))();
                    // Si la loma tapa desde el ojo de un caminante, el ojo sube lo
                    // justo para verlo (de lejos lo que importa es el cambio de
                    // detalle, no la altura).
                    var eye2 = eyeAt(_oakLine.Value, dist);
                    double lift = 0.0;
                    foreach (double extra in DartList<double>.Unmodifiable(new double[] { 0.0, 2.0, 4.0, 7.0, 11.0, 16.0, 24.0 }))
                    {
                        lift = extra;
                        if (_overGround(game, eye2 + (o.Up * extra), look2))
                        {
                            break;
                        }
                    }
                    eye2 = eye2 + (o.Up * lift);
                    _frame(game, $"roble_{k}", eye2, look2);
                    if (t - k * 4 > 3.5)
                    {
                        var cam = game.CameraPosition;
                        if (t - k * 4 < 3.55)
                        {
                            _log(($"{_tag}_{D.Round(dist)}u: cámara a " + $"{D.ToStringAsFixed(cam.DistanceTo(o.Base), 1L)} u, " + $"{D.ToStringAsFixed((cam.Length - game.FlightWorld.SurfaceRadius(cam.Normalized())), 2L)} " + $"sobre el suelo (subido {D.S(lift)})."));
                        }
                        _shot($"{_tag}_{D.Round(dist)}u");
                    }
                }
                else if (u < 24L)
                {
                    var look2 = o.Base + (o.Up * (h * 0.55));
                    _frame(game, "roble_cerca", _spotAt(game, o.Base, o.Up, 0.4, h * 1.3, look: look2, lift: 1.7, skip: 3.0) + (o.Up * 1.7), look2);
                    if (u > 23.5)
                    {
                        _shot($"{_tag}_cerca");
                    }
                }
                else if (u < 28L)
                {
                    var look2 = g + (o.Up * (h * 0.4));
                    _frame(game, "claro", _spotAt(game, g, o.Up, 1.6, 34.0, look: look2, lift: 1.7, skip: 10.0) + (o.Up * 1.7), look2);
                    if (u > 27.5)
                    {
                        _shot("claro_robles");
                    }
                }
                else if (u < 32L)
                {
                    // A ~12 u con el sol de costado (§26.5: el volumen de la copa).
                    var up = o.Up;
                    var sun = game.SunDirection;
                    var s = (sun - (up * sun.Dot(up)));
                    s.Normalize();
                    var off = up.Cross(s);
                    off.Normalize();
                    var a = _tangent(up);
                    var b2 = up.Cross(a).Normalized();
                    double ang = System.Math.Atan2(-off.Dot(b2), -off.Dot(a));
                    var look2 = o.Base + (up * (h * 0.55));
                    _frame(game, "roble_12", _spotAt(game, o.Base, up, ang, 12.0, look: look2, lift: 1.7, skip: 3.0) + (up * 1.7), look2);
                    if (u > 31.5)
                    {
                        _shot($"{_tag}_12u_sol_costado");
                    }
                }
                else if (u < 52L)
                {
                    // Giro a 12 u (`vegetacion_matematica.md` §3.9, el criterio del
                    // dueño: «giras el árbol y se ve como el culo»): 0, 45, 90, 135 y
                    // 180° desde el lado del sol de costado, 4 s cada uno.
                    long g3 = D.Clamp(D.Floor(((u - 32L) / 4L)), 0L, 4L);
                    var up = o.Up;
                    var sun = game.SunDirection;
                    var sv = (sun - (up * sun.Dot(up)));
                    sv.Normalize();
                    var off = up.Cross(sv);
                    off.Normalize();
                    var a = _tangent(up);
                    var bb = up.Cross(a).Normalized();
                    double ang = System.Math.Atan2(-off.Dot(bb), -off.Dot(a)) + ((g3 * System.Math.PI) / 4L);
                    var look2 = o.Base + (up * (h * 0.55));
                    var eye2 = _ground(game, o.Base - (((a * System.Math.Cos(ang)) + (bb * System.Math.Sin(ang))) * 12.0)) + (up * 1.7);
                    _frame(game, $"giro_{g3}", eye2, look2);
                    if (u - 32L - g3 * 4 > 3.5)
                    {
                        _shot($"{_tag}_giro_{g3 * 45}");
                    }
                }
                else
                {
                    _next(4L);
                }
                break;
            case 4:
                if (game.Weather is { } t12_) t12_.WindBaseOverride = null;
                _eye = _look = null;
                game.FollowOverride(null, null, 0.0);
                _write("estado.txt", "fin");
                return false;
        }
        return true;
    }

    /// <summary>
    /// Una vista: la primera vez para al viajero bajo [eye] (así el pasto
    /// y lo chico se arman alrededor de la cámara), fija la cámara y gira
    /// la vista de 1.ª persona hacia [look].
    /// </summary>
    public void _frame(WorldGame game, string name, Vector3 eye, Vector3 look)
    {
        // Nunca mirar hacia arriba: con la cámara inclinada las verticales se
        // abren hacia los bordes (un pino del costado parecía torcido 30°).
        // Si [look] está más alto que el ojo, el ojo sube a su altura y la
        // vista queda horizontal. Mirar hacia abajo (desde una loma) queda.
        // Al subir, el ojo no puede quedar dentro de una copa (la toma del
        // bosque quedó dentro de un pino): se prueba de a cuartos hacia abajo
        // y, si nada sirve, el ojo queda donde estaba (mirando hacia arriba).
        var up = eye.Normalized();
        double rise = (look - eye).Dot(up);
        // (Lo que tapa la línea ya lo miró [_spotAt] desde esta misma altura.)
        if (rise > 0L)
        {
            foreach (double f in DartList<double>.Unmodifiable(new double[] { 1.0, 0.75, 0.5, 0.25, 0.0 }))
            {
                var e = eye + (up * (rise * f));
                if ((f == 0) || (!_inCrown(e)))
                {
                    eye = e;
                    break;
                }
            }
        }
        if (_framed != name)
        {
            _framed = name;
            _put(game, eye);
        }
        _eye = eye;
        _look = look;
        _aimAt(game, look);
    }

    public void _aimAt(WorldGame game, Vector3 target)
    {
        var eye = game.CameraPosition;
        var up = eye.Normalized();
        var to = target - eye;
        var flat = to - (up * to.Dot(up));
        var h = game.CameraHeading;
        if (flat.Length2 < 1e-8 || h.Length2 < 1e-8)
        {
            return;
        }
        var want = flat.Normalized();
        double yaw = System.Math.Atan2(h.Cross(want).Dot(up), h.Dot(want));
        double pitch = -System.Math.Atan2(to.Dot(up), flat.Length);
        game.Look(yaw / FollowCamera.Sensitivity, (pitch - game.LookPitch) / FollowCamera.Sensitivity);
    }

    /// <summary>
    /// Un lugar en el suelo a [dist] u de [at], girado [angle], libre de
    /// agua y de troncos (prueba vueltas de 30° si no).
    /// [look] y [lift]: además, que nada tape la vista desde [lift] u
    /// sobre el lugar hasta [look].
    /// </summary>
    public Vector3 _spotAt(WorldGame game, Vector3 at, Vector3 up, double angle, double dist, Vector3 look = null, double lift = 0.0, double skip = 1.5, double bushGap = 2.5)
    {
        var a = _tangent(up);
        var b = up.Cross(a).Normalized();
        // Más lejos si de cerca no hay lugar (un bosque cerrado); si nada
        // sirve, el lugar con más aire alrededor.
        Vector3 roomy = default;
        double room = -1.0;
        // En un bosque cerrado, más lejos todavía antes de rendirse.
        foreach (double far in DartList<double>.Unmodifiable(new double[] { 1.0, 1.35, 1.8, 2.5, 3.5 }))
        {
            for (long k = 0; k < 12; k++)
            {
                double turn = angle + (((D.IsEven(k) ? 1L : -1L) * (D.DivInt((k + 1), 2)) * System.Math.PI) / 6L);
                var p = at - (((a * System.Math.Cos(turn)) + (b * System.Math.Sin(turn))) * (dist * far));
                double free = _room(p);
                if (free > room && (!game.FlightWorld.IsWater(p.Normalized())) && (!_inCrown(_ground(game, p) + (up * System.Math.Max(lift, 1.7)))))
                {
                    room = free;
                    roomy = p;
                }
                if (!_clear(game, p, bushGap: bushGap))
                {
                    continue;
                }
                var g = _ground(game, p);
                if (look is null)
                {
                    return g;
                }
                // Desde donde va a quedar el ojo: [_frame] lo sube hasta la altura
                // de [look] (vista horizontal).
                var e = g + (up * lift);
                double rise = (look - e).Dot(up);
                if (rise > 0L)
                {
                    e = e + (up * rise);
                }
                if ((!_inCrown(e)) && _seen(e, look, at, skip: skip))
                {
                    return g;
                }
            }
        }
        return _ground(game, roomy ?? (at - (((a * System.Math.Cos(angle)) + (b * System.Math.Sin(angle))) * dist)));
    }

    /// <summary>El giro (de 12) en el que el suelo a [dist] de [at] queda más bajo.</summary>
    public double _downhill(WorldGame game, Vector3 at, Vector3 up, double dist)
    {
        var a = _tangent(up);
        var b = up.Cross(a).Normalized();
        double best = 0.0;
        double low = DartDouble.Infinity;
        for (long k = 0; k < 12; k++)
        {
            double turn = (k * System.Math.PI) / 6L;
            var p = at - (((a * System.Math.Cos(turn)) + (b * System.Math.Sin(turn))) * dist);
            if (game.FlightWorld.IsWater(p.Normalized()))
            {
                continue;
            }
            double hgt = _ground(game, p).Length;
            if (hgt < low)
            {
                low = hgt;
                best = turn;
            }
        }
        return best;
    }

    /// <summary>Distancia al tronco o arbusto más cercano (hasta 8 u).</summary>
    public double _room(Vector3 p)
    {
        double best = 8.0;
        foreach (var n in (_trees is { } t13_ ? t13_.Near(p, 8.0) : default(IEnumerable<ResourceNode>)) ?? new DartList<ResourceNode>())
        {
            if ((n.Kind != NodeKind.Tree) && (n.Kind != NodeKind.Bush))
            {
                continue;
            }
            best = System.Math.Min(best, n.Base.DistanceTo(p));
        }
        return best;
    }

    public bool _clear(WorldGame game, Vector3 p, double bushGap = 2.5)
    {
        if (game.FlightWorld.IsWater(p.Normalized()))
        {
            return false;
        }
        foreach (var n in (_trees is { } t14_ ? t14_.Near(p, 6.0) : default(IEnumerable<ResourceNode>)) ?? new DartList<ResourceNode>())
        {
            // Ni pegado a un tronco ni bajo una copa (~3 u de radio).
            // La falda baja del pino WW llega a 0,4·H del eje (§3.15).
            if ((n.Kind == NodeKind.Tree) && n.Base.DistanceTo(p) < System.Math.Max(4.5, n.Height * 0.45))
            {
                return false;
            }
            if ((n.Kind == NodeKind.Bush) && n.Base.DistanceTo(p) < bushGap)
            {
                return false;
            }
            if ((n.Kind == NodeKind.Rock) && n.Base.DistanceTo(p) < n.Scale + 0.8)
            {
                return false;
            }
        }
        return true;
    }

    /// <summary>
    /// Que ninguna roca ni tronco quede entre [eye] y [look] (salvo lo que
    /// está a menos de 1,5 u de [target]: lo fotografiado).
    /// </summary>
    public bool _seen(Vector3 eye, Vector3 look, Vector3 target, double skip = 1.5)
    {
        var seg = look - eye;
        double len = seg.Length;
        if (len < 1e-3)
        {
            return true;
        }
        var dir = seg / len;
        double gap(Vector3 q)
        {
            double s = D.Clamp((double)(q - eye).Dot(dir), 0.0, len);
            return (eye + (dir * s)).DistanceTo(q);
        }
        var mid = (eye + look) * 0.5;
        foreach (var n in (_trees is { } t15_ ? t15_.Near(mid, len * 0.5 + 6L) : default(IEnumerable<ResourceNode>)) ?? new DartList<ResourceNode>())
        {
            if (n.Base.DistanceTo(target) < skip)
            {
                continue;
            }
            if ((n.Kind == NodeKind.Rock) && gap(n.Base + (n.Up * (n.Height * 0.4))) < n.Scale * 0.9 + 0.2)
            {
                return false;
            }
            if ((n.Kind == NodeKind.Bush) && gap(n.Base + (n.Up * (n.Height * 0.5))) < n.Height * 0.7 + 0.2)
            {
                return false;
            }
            if ((n.Kind == NodeKind.Tree) && (gap(n.Base + (n.Up * System.Math.Min(n.Height * 0.25, 2.0))) < n.TrunkRadius + 0.5 || gap(n.Base + (n.Up * (n.Height * 0.55))) < 2.4))
            {
                return false;
            }
        }
        return true;
    }

    /// <summary>
    /// Si [p] queda dentro de la copa de un árbol (a menos de 0,42·H —
    /// mínimo 3 u — de su eje y entre su pie y su punta).
    /// </summary>
    public bool _inCrown(Vector3 p)
    {
        foreach (var n in (_trees is { } t16_ ? t16_.Near(p, 8.0) : default(IEnumerable<ResourceNode>)) ?? new DartList<ResourceNode>())
        {
            if (n.Kind != NodeKind.Tree)
            {
                continue;
            }
            var d = p - n.Base;
            double h = d.Dot(n.Up);
            if (h < 0L || h > n.Height)
            {
                continue;
            }
            if ((d - (n.Up * h)).Length < System.Math.Max(3.0, n.Height * 0.42))
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>Que el suelo no tape la línea de [eye] a [look] (una loma).</summary>
    public static bool _overGround(WorldGame game, Vector3 eye, Vector3 look)
    {
        for (long i = 1; i < 24; i++)
        {
            var q = eye + ((look - eye) * ((double)i / 24));
            var d = q.Normalized();
            // 1,5 u de aire: de lejos el terreno se dibuja más grueso (sus
            // facetas quedan más altas que el suelo exacto) y una línea al ras
            // quedaba tapada.
            if (q.Length < game.FlightWorld.SurfaceRadius(d) + 1.5)
            {
                return false;
            }
        }
        return true;
    }

    public static Vector3 _ground(WorldGame game, Vector3 p)
    {
        var d = p.Normalized();
        return d * game.FlightWorld.SurfaceRadius(d);
    }

    public void _put(WorldGame game, Vector3 at)
    {
        var rider = game.LocalState.Rider;
        var up = at.Normalized();
        rider.Position.SetFrom(up * (game.FlightWorld.SurfaceRadius(up) + 0.12));
        rider.Speed = 0.0;
        rider.Mode = MotionMode.Grounded;
    }

    public static Vector3 _tangent(Vector3 up)
    {
        var o17_ = up.Cross((System.Math.Abs(up.Y) < 0.9) ? Vector3.Create(0.0, 1.0, 0.0) : Vector3.Create(1.0, 0.0, 0.0));
        o17_.Normalize();
        return o17_;
    }

    public void _next(long phase)
    {
        _phase = phase;
        _at = _clock;
    }

    /// <summary>Anuncia la captura y anota desde dónde se sacó de verdad.</summary>
    public void _shot(string name)
    {
        if (_lastShot == name)
        {
            return;
        }
        _lastShot = name;
        _write("estado.txt", name);
        var game = _game;
        var look = _look;
        if ((game is null) || (look is null))
        {
            return;
        }
        var cam = game.CameraPosition;
        var to = (look - cam);
        to.Normalize();
        var up = cam.Normalized();
        double p = game.LookPitch;
        var ahead = ((game.CameraHeading * System.Math.Cos(p)) - (up * System.Math.Sin(p)));
        ahead.Normalize();
        double off = (System.Math.Acos(D.Clamp((double)to.Dot(ahead), -1.0, 1.0)) * 180L) / System.Math.PI;
        _log(($"{name}: cámara a {D.ToStringAsFixed(cam.DistanceTo(look), 1L)} u del " + $"objetivo, desvío {D.ToStringAsFixed(off, 0L)}°."));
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
            new DartFile($"{d}/{file}").WriteAsStringSync(text, mode: append ? DartFileMode.Append : DartFileMode.Write);
        }
        catch (System.Exception _)
        {
        }
    }
}
