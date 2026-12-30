// Traducido de features/camp/presentation/flora_photo.dart.
#nullable disable
namespace Worldloom.Features.Camp.Presentation;


/// <summary>
/// `--foto-flora &lt;carpeta&gt;` (`scenery_v2.md` §21–22, `water.md` §13): con
/// `--prueba`, saca el sauce (de cerca, de lado y de lejos, y junto a un
/// roble o árbol alto), una planta de luz de noche con sus luciérnagas y
/// un grupo de nenúfares. Cada vista se anuncia en `estado.txt` (un
/// script saca la captura) y lo que encontró va a `medidas.txt`.
/// </summary>
public partial class FloraPhoto
{
    /// <summary>Carpeta de las fotos (null: apagado). La pone `main.dart`.</summary>
    public static string Dir;
    public static FloraPhoto _run;
    public double _clock = 0.0;
    public double _at = 0.0;
    public long _phase = 0;
    public bool _hooked = false;
    public Vector3 _eye;
    public Vector3 _look;
    public SceneryTreeSource _trees;
    public SmallNodeField _small;
    public LilyPadField _lilies;
    public ResourceNode _willow;
    public ResourceNode _other;
    public ResourceNode _glow;
    public LilyPad _pad;
    public string _lastShot;
    public WorldGame _game;
    public string _framed;

    public struct CtorPrivate { }
    public FloraPhoto(CtorPrivate _)
    {
    }

    public static void Start()
    {
        if ((Dir is null) || (_run is not null))
        {
            return;
        }
        var run = _run = new FloraPhoto(default(FloraPhoto.CtorPrivate));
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

    public static long _speciesOf(PlantKind k)
    {
        return k.Index + 1;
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
        if (!_hooked)
        {
            _hooked = true;
            System.Action<double> previous = game.OnBuildFrame;
            game.OnBuildFrame = (double dt2) =>
            {
                if (previous is { } t1_) t1_(dt2);
                if (_eye is not null)
                {
                    game.FollowOverride(_eye, D.Also((_look - _eye), o2_ => { o2_.Normalize(); }), 1.0);
                }
            };
        }
        var rider = game.LocalState.Rider;
        var sampler = game.FlightWorld.Sampler;
        double t = _clock - _at;
        switch (_phase)
        {
            case 0:
                if (_clock < 14L || game.LocalState.Mounted)
                {
                    return true;
                }
                _trees ??= new SceneryTreeSource(sampler);
                double reach = System.Math.Min(60L + 40L * (_clock - 14L), 900.0);
                ResourceNode best = default;
                double bestD = DartDouble.Infinity;
                foreach (var n in _trees.Near(rider.Position, reach))
                {
                    if ((n.Kind != NodeKind.Tree) || (n.Species != _speciesOf(PlantKind.Willow)))
                    {
                        continue;
                    }
                    double d = n.Base.DistanceTo(rider.Position);
                    if (d < bestD)
                    {
                        bestD = d;
                        best = n;
                    }
                }
                if (best is null)
                {
                    if (_clock > 40L)
                    {
                        _log("No encontré un sauce.");
                        _next(3L);
                    }
                    return true;
                }
                _willow = best;
                // Un roble o árbol alto cerca, para comparar.
                double od = DartDouble.Infinity;
                foreach (var n in _trees.Near(best.Base, 60.0))
                {
                    if (n.Kind != NodeKind.Tree)
                    {
                        continue;
                    }
                    if ((n.Species != _speciesOf(PlantKind.Oak)) && (n.Species != _speciesOf(PlantKind.TallForest)))
                    {
                        continue;
                    }
                    double d = n.Base.DistanceTo(best.Base);
                    if (d > 4L && d < od)
                    {
                        od = d;
                        _other = n;
                    }
                }
                _log(($"Sauce {best.Id} a {D.ToStringAsFixed(bestD, 0L)} u, alto " + $"{D.ToStringAsFixed(best.Height, 1L)}; vecino: " + $"{((_other is null) ? "ninguno" : $"{_other.Id} a {D.ToStringAsFixed(od, 1L)} u")}."));
                _next(1L);
                break;
            case 1:
                var w = _willow;
                double h = w.Height;
                var mid = w.Base + (w.Up * (h * 0.55));
                if (t < 3.5)
                {
                    _frame(game, "cerca", _spotAt(game, w, 0.0, h * 1.3) + (w.Up * (h * 0.15)), mid);
                    if (t > 3L)
                    {
                        _shot("sauce_cerca");
                    }
                }
                else if (t < 7L)
                {
                    _frame(game, "lado", _spotAt(game, w, System.Math.PI / 2L, h * 1.4) + (w.Up * (h * 0.1)), mid);
                    if (t > 6.5)
                    {
                        _shot("sauce_lado");
                    }
                }
                else if (t < 10.5)
                {
                    _frame(game, "lejos", _spotAt(game, w, 0.0, h * 3.2) + (w.Up * (h * 0.45)), mid);
                    if (t > 10L)
                    {
                        _shot("sauce_lejos");
                    }
                }
                else if (t < 14L)
                {
                    var o = _other;
                    if (o is null)
                    {
                        _next(2L);
                        return true;
                    }
                    var both = ((w.Base + o.Base) * 0.5) + (w.Up * (h * 0.5));
                    double span = w.Base.DistanceTo(o.Base);
                    var across = (o.Base - w.Base).Normalized();
                    var @out = w.Up.Cross(across).Normalized();
                    double dist = span * 0.9 + h * 1.4;
                    if (!_clear(game, both + (@out * dist)))
                    {
                        @out = -@out;
                    }
                    _frame(game, "vecino", _ground(game, both + (@out * dist)) + (w.Up * (h * 0.25)), both);
                    if (t > 13.5)
                    {
                        _shot("sauce_y_vecino");
                    }
                }
                else
                {
                    _next(2L);
                }
                break;
            case 2:
                if (t < 0.1)
                {
                    _eye = _look = null;
                    game.FollowOverride(null, null, 0.0);
                    game.SetHour(22.0);
                    _framed = null;
                }
                _small ??= new SmallNodeField(sampler);
                double reach2 = System.Math.Min(40L + 30L * t, 600.0);
                ResourceNode best2 = default;
                double bestD2 = DartDouble.Infinity;
                foreach (var n in _small.Near(rider.Position, reach2))
                {
                    if (n.Kind != NodeKind.GlowPlant)
                    {
                        continue;
                    }
                    double d = n.Base.DistanceTo(rider.Position);
                    if (d < bestD2)
                    {
                        bestD2 = d;
                        best2 = n;
                    }
                }
                if (best2 is null)
                {
                    if (t > 25L)
                    {
                        _log("No encontré plantas de luz.");
                        _next(4L);
                    }
                    return true;
                }
                _glow = best2;
                _log(($"Planta de luz {GlowSpecies.Of(best2.Species).Label} a " + $"{D.ToStringAsFixed(bestD2, 0L)} u."));
                _next(3L);
                break;
            case 3:
                var g = _glow;
                if (g is null)
                {
                    _next(4L);
                    return true;
                }
                var mid2 = g.Base + (g.Up * 0.15);
                if (t < 5L)
                {
                    // De cerca (4 u), a la altura de los ojos.
                    _frame(game, "n_cerca", _spotAt(game, g, 0.0, 4.0) + (g.Up * 0.55), mid2);
                    if (t > 4.5 && (_lastShot != "noche_planta"))
                    {
                        _log($"Luces locales: {camp.LocalLightsLine}");
                    }
                    if (t > 4.5)
                    {
                        _shot("noche_planta");
                    }
                }
                else if (t < 9L)
                {
                    _frame(game, "n_lejos", _spotAt(game, g, 0.0, 20.0) + (g.Up * 1.2), mid2);
                    if (t > 8.5)
                    {
                        _shot("noche_lejos");
                    }
                }
                else
                {
                    _next(4L);
                }
                break;
            case 4:
                if (t < 0.1)
                {
                    _eye = _look = null;
                    game.FollowOverride(null, null, 0.0);
                    game.SetHour(10.0);
                }
                _lilies ??= new LilyPadField(_small ?? new SmallNodeField(sampler));
                double reach3 = System.Math.Min(60L + 40L * t, 1500.0);
                LilyPad best3 = default;
                double bestD3 = DartDouble.Infinity;
                double r = sampler.Config.Radius;
                foreach (var p2 in _lilies.Near(rider.Position, reach3))
                {
                    double d = (p2.Dir * r).DistanceTo(rider.Position);
                    if (d < bestD3)
                    {
                        bestD3 = d;
                        best3 = p2;
                    }
                }
                if (best3 is null)
                {
                    if (t > 40L)
                    {
                        _log("No encontré nenúfares.");
                        _finish();
                        return false;
                    }
                    return true;
                }
                _pad = best3;
                _log($"Nenúfares a {D.ToStringAsFixed(bestD3, 0L)} u.");
                var at2 = best3.Dir * best3.Level;
                _put(game, at2 + (_tangent(best3.Dir) * 4.0));
                _next(5L);
                break;
            case 5:
                var p = _pad;
                var up = p.Dir;
                var at = up * p.Level;
                var side = _tangent(up);
                if (t > 4L && t < 7L)
                {
                    _view(at + (side * 2.2) + (up * 1.1), at);
                    if (t > 6L)
                    {
                        _shot("nenufares");
                    }
                }
                else if (t >= 7L && t < 10L)
                {
                    _view(at + (side * 0.8) + (up * 0.45), at);
                    if (t > 9L)
                    {
                        _shot("nenufares_cerca");
                    }
                }
                else if (t >= 10L)
                {
                    _finish();
                    return false;
                }
                break;
        }
        return true;
    }

    /// <summary>
    /// Una vista: la primera vez para al viajero bajo [eye] (así el pasto
    /// y lo chico se arman alrededor de la cámara) y fija la cámara.
    /// </summary>
    public void _frame(WorldGame game, string name, Vector3 eye, Vector3 look)
    {
        if (_framed != name)
        {
            _framed = name;
            _put(game, eye);
        }
        _view(eye, look);
        _aimAt(game, look);
    }

    /// <summary>
    /// Gira la vista de 1.ª persona hacia [target] (rumbo y cabeceo), como
    /// lo haría el jugador con el mouse.
    /// </summary>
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
    /// Un lugar en el suelo a [dist] u de [n], girado [angle] desde su
    /// frente, libre de agua y de troncos (prueba vueltas de 30° si no).
    /// </summary>
    public Vector3 _spotAt(WorldGame game, ResourceNode n, double angle, double dist)
    {
        var a = _away(n);
        var b = _side(n);
        for (long k = 0; k < 12; k++)
        {
            double turn = angle + (((D.IsEven(k) ? 1L : -1L) * (D.DivInt((k + 1), 2)) * System.Math.PI) / 6L);
            var p = n.Base - (((a * System.Math.Cos(turn)) + (b * System.Math.Sin(turn))) * dist);
            if (_clear(game, p))
            {
                return _ground(game, p);
            }
        }
        return _ground(game, n.Base - (((a * System.Math.Cos(angle)) + (b * System.Math.Sin(angle))) * dist));
    }

    /// <summary>Sin agua y sin un tronco a menos de 1,5 u.</summary>
    public bool _clear(WorldGame game, Vector3 p)
    {
        var d = p.Normalized();
        if (game.FlightWorld.IsWater(d))
        {
            return false;
        }
        foreach (var n in (_trees is { } t3_ ? t3_.Near(p, 6.0) : default(IEnumerable<ResourceNode>)) ?? new DartList<ResourceNode>())
        {
            if (n.Kind != NodeKind.Tree)
            {
                continue;
            }
            if (n.Base.DistanceTo(p) < n.TrunkRadius + 1.5)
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

    public void _next(long phase)
    {
        _phase = phase;
        _at = _clock;
    }

    public void _finish()
    {
        _write("estado.txt", "fin");
    }

    public void _view(Vector3 eye, Vector3 look)
    {
        _eye = eye;
        _look = look;
    }

    /// <summary>Para al viajero en [at] (sobre el suelo o el agua).</summary>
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
        var o4_ = up.Cross((System.Math.Abs(up.Y) < 0.9) ? Vector3.Create(0.0, 1.0, 0.0) : Vector3.Create(1.0, 0.0, 0.0));
        o4_.Normalize();
        return o4_;
    }

    public static Vector3 _side(ResourceNode n)
    {
        return _tangent(n.Up);
    }

    public static Vector3 _away(ResourceNode n)
    {
        return n.Up.Cross(_side(n)).Normalized();
    }

    /// <summary>
    /// Anuncia la captura y anota desde dónde se sacó de verdad: la
    /// cámara del cuadro y su distancia al objetivo (para comprobar que el
    /// viajero se movió y que mira lo que debe).
    /// </summary>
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
        // Hacia dónde mira: el rumbo inclinado por el cabeceo (positivo,
        // hacia abajo; el mismo convenio que [_aimAt]).
        var up = cam.Normalized();
        double p = game.LookPitch;
        var ahead = ((game.CameraHeading * System.Math.Cos(p)) - (up * System.Math.Sin(p)));
        ahead.Normalize();
        _log(($"{name}: cámara a {D.ToStringAsFixed(cam.DistanceTo(look), 1L)} u del " + $"objetivo, desvío {D.ToStringAsFixed(((System.Math.Acos(D.Clamp((double)to.Dot(ahead), -1.0, 1.0)) * 180L) / System.Math.PI), 0L)}°, " + $"viajero a {D.ToStringAsFixed(game.LocalState.Rider.Position.DistanceTo(look), 1L)} u."));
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
