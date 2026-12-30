// Traducido de features/world/presentation/toma_fija.dart.
#nullable disable
namespace Worldloom.Features.World.Presentation;


/// <summary>
/// `--toma-bosque` con `--medir` (`rendimiento.md` §3): en vez del vuelo
/// del autopiloto, la cámara queda quieta en el bosque más tupido de la
/// cara 0 del planeta, a la altura de los ojos, mirando por la tangente.
/// La misma cuenta en cualquier rama: sirve para medir dos ramas en la
/// misma toma (`scenery_v2.md` §26.5, roble nuevo contra main).
/// </summary>
public partial class TomaFija
{
    public static bool On = false;
    public static TomaFija _run;
    public static TomaFija _spot;
    public Vector3 _eye;
    public Vector3 _look;
    public System.Action<double> _hook;
    /// <summary>
    /// `--toma-corriendo bosque|prado` (`rendimiento.md` §10.23): da vueltas de
    /// [Ring] u de radio a paso de carrera, con los ojos donde los tiene el
    /// viajero. No choca con nada: siempre es el mismo camino.
    /// </summary>
    public static string Run;
    const double Ring = 30, Pace = 6, Eyes = 0.2;
    // `WL_CARRERA_QUIETA=1`: la misma vista sin avanzar, para comparar costos.
    static readonly bool Still = System.Environment.GetEnvironmentVariable("WL_CARRERA_QUIETA") == "1";
    double _way;
    Vector3 _center;

    public struct CtorPrivate { }
    public TomaFija(CtorPrivate _)
    {
    }

    public static void Start()
    {
        if ((!On) || (_run is not null))
        {
            return;
        }
        WorldGame.AutopilotStill = true;
        var run = _run = new TomaFija(default(TomaFija.CtorPrivate));
        DartTimer.Periodic(new DartDuration(milliseconds: 16L), (DartTimer _1) => { run._tick(); });
    }

    /// <summary>
    /// Para al viajero en el bosque más tupido, mirándolo, y lo deja libre
    /// (las fases `bosque-*` de la prueba de rendimiento).
    /// </summary>
    public static void Stand(WorldGame game)
    {
        var config = game.Config;
        if (config is null)
        {
            return;
        }
        var t = (_spot ??= new TomaFija(default(TomaFija.CtorPrivate)));
        if (t._eye is null)
        {
            t._choose(game, config);
        }
        var rider = game.LocalState.Rider;
        var up = t._eye.Normalized();
        rider.Position.SetFrom(up * (game.FlightWorld.Sampler.SurfaceRadius(up.X, up.Y, up.Z) + 0.12));
        var to = t._look - rider.Position;
        rider.Forward = (to - (up * to.Dot(up))).Normalized();
        rider.Speed = 0.0;
        rider.Mode = MotionMode.Grounded;
        t._aimAt(game, t._look);
    }

    public void _tick()
    {
        var game = (CampController.Live is { } t1_ ? t1_.Game : default(WorldGame));
        if ((game is null) || (!game.LoadTimes.ContainsKey("shaders")))
        {
            return;
        }
        var config = game.Config;
        if (config is null)
        {
            return;
        }
        if (_eye is null)
        {
            if (Run == "charco")
            {
                _puddle(game, config);
            }
            else
            {
                _choose(game, config);
            }
            _center = (Run == "prado") ? game.LocalState.Rider.Position.Clone() : _look.Clone();
        }
        if (Run is not null && Run != "charco")
        {
            _lap(game);
            return;
        }
        var eye = _eye;
        var look = _look;
        if ((_hook is null) || (!D.Identical(game.OnBuildFrame, _hook)))
        {
            System.Action<double> previous = game.OnBuildFrame;
            _hook = (double dt) =>
            {
                if (previous is { } t2_) t2_(dt);
                game.FollowOverride(eye, D.Also((look - eye), o3_ => { o3_.Normalize(); }), 1.0);
            };
            game.OnBuildFrame = _hook;
        }
        // El viajero bajo la cámara (el pasto y lo cercano se arman ahí).
        var rider = game.LocalState.Rider;
        var up = eye.Normalized();
        rider.Position.SetFrom(up * (game.FlightWorld.Sampler.SurfaceRadius(up.X, up.Y, up.Z) + 0.12));
        rider.Speed = 0.0;
        rider.Mode = MotionMode.Grounded;
        _aimAt(game, look);
    }

    /// <summary>
    /// `--toma-corriendo charco`: quieto a la orilla del mejor charco a menos
    /// de 90 u, a la altura de los ojos (`clima.md` §10.6).
    /// </summary>
    void _puddle(WorldGame game, PlanetConfig config)
    {
        var sampler = game.FlightWorld.Sampler;
        var from = game.LocalState.Rider.Position.Clone();
        var up = from.Normalized();
        var a = up.Cross(Vector3.Create(1.0, 0.0, 0.0)).Normalized();
        var b = up.Cross(a);
        const double cell = 1.0;
        double Height(Vector3 p)
        {
            var d = p.Normalized();
            return sampler.SurfaceRadius(d.X, d.Y, d.Z);
        }
        Vector3 At(double x, double y) => from + (a * x) + (b * y);
        double most = -1, bx = 0, by = 0;
        for (double y = -90; y <= 90; y += 1.5)
        {
            for (double x = -90; x <= 90; x += 1.5)
            {
                double h = Height(At(x, y));
                double e = Height(At(x + cell, y)), w = Height(At(x - cell, y));
                double n = Height(At(x, y + cell)), s = Height(At(x, y - cell));
                double gx = (e - w) / (2 * cell), gy = (n - s) / (2 * cell);
                var p = At(x, y).Normalized() * h;
                double mask = Puddles.Mask((e + w + n + s) / 4 - h, cell, 1 / System.Math.Sqrt(1 + gx * gx + gy * gy), h - config.Radius, p.X, p.Y, p.Z, config.Seed);
                if (mask > most)
                {
                    (most, bx, by) = (mask, x, y);
                }
            }
        }
        System.Console.WriteLine($"[charco] máscara {most:0.00} a {System.Math.Sqrt(bx * bx + by * by):0} u");
        _look = At(bx, by).Normalized() * Height(At(bx, by));
        // `WL_CHARCO=lejos,alto`: desde dónde se mira (u).
        var place = (System.Environment.GetEnvironmentVariable("WL_CHARCO") ?? "1.8,0.45").Split(',');
        double Read(int i) => double.Parse(place[i], System.Globalization.CultureInfo.InvariantCulture);
        var stand = At(bx + Read(0), by);
        _eye = stand.Normalized() * (Height(stand) + Read(1));
    }

    /// <summary>La vuelta: la cámara avanza en cada cuadro y el viajero va debajo.</summary>
    void _lap(WorldGame game)
    {
        var up = _center.Normalized();
        var a = up.Cross(Vector3.Create(1.0, 0.0, 0.0)).Normalized();
        var b = up.Cross(a);
        Vector3 At(double way, double lift)
        {
            double t = way / Ring;
            var d = (_center + (((a * System.Math.Cos(t)) + (b * System.Math.Sin(t))) * Ring)).Normalized();
            return d * (game.FlightWorld.Sampler.SurfaceRadius(d.X, d.Y, d.Z) + lift);
        }
        if ((_hook is null) || (!D.Identical(game.OnBuildFrame, _hook)))
        {
            System.Action<double> previous = game.OnBuildFrame;
            _hook = (double dt) =>
            {
                if (previous is { } t2_) t2_(dt);
                _way += Still ? 0 : System.Math.Min(dt, 0.1) * Pace;
                var eye = At(_way, Eyes);
                game.FollowOverride(eye, (At(_way + 4, Eyes) - eye).Normalized(), 1.0);
            };
            game.OnBuildFrame = _hook;
        }
        var rider = game.LocalState.Rider;
        rider.Position.SetFrom(At(_way, 0.12));
        rider.Speed = 0.0;
        rider.Mode = MotionMode.Grounded;
    }

    /// <summary>
    /// Gira la vista de 1.ª persona hacia [target] (sin esto la cámara
    /// quedaba rodada).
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

    public void _choose(WorldGame game, PlanetConfig config)
    {
        var sampler = game.FlightWorld.Sampler;
        long level = SceneryObjectsLib.SceneryPatchLevel(config);
        long n = D.Shl(1L, level);
        long trees(PatchKey k)
        {
            return SceneryObjectsLib.SceneryObjects(sampler, k).Where((SceneryObject o) => o.Kind == SceneryObjectKind.Tree).Length;
        }
        var best = new PatchKey(0L, level, D.DivInt(n, 2), D.DivInt(n, 2));
        long most = -1;
        for (long y = D.DivInt(n, 8); y < n; y += D.DivInt(n, 8))
        {
            for (long x = D.DivInt(n, 8); x < n; x += D.DivInt(n, 8))
            {
                var k = new PatchKey(0L, level, x, y);
                long c = trees(k);
                if (c > most)
                {
                    most = c;
                    best = k;
                }
            }
        }
        var coarse = best;
        for (long dy = -6; dy <= 6; dy += 2L)
        {
            for (long dx = -6; dx <= 6; dx += 2L)
            {
                var k = new PatchKey(0L, level, coarse.X + dx, coarse.Y + dy);
                long c = trees(k);
                if (c > most)
                {
                    most = c;
                    best = k;
                }
            }
        }
        var center = best.CenterDirection * config.Radius;
        var nearTrees = D.Build(new DartList<SceneryObject>(), l4_ =>
        {
            for (long dy = -2; dy <= 2; dy++)
            {
                for (long dx = -2; dx <= 2; dx++)
                {
                    l4_.AddAll(SceneryObjectsLib.SceneryObjects(sampler, new PatchKey(0L, level, best.X + dx, best.Y + dy)).Where((SceneryObject o) => o.Kind == SceneryObjectKind.Tree));
                }
            }
        });
        Vector3 ground(Vector3 p, double lift)
        {
            var d = p.Normalized();
            return d * (sampler.SurfaceRadius(d.X, d.Y, d.Z) + lift);
        }
        // A 25 u del centro del bosque, mirándolo: el primer lugar (de 16
        // vueltas) a más de 5 u de todo tronco y fuera del agua.
        var up = center.Normalized();
        var a = up.Cross(Vector3.Create(1.0, 0.0, 0.0));
        a.Normalize();
        var b = up.Cross(a);
        b.Normalize();
        var eye = ground(center + (a * 25.0), 1.7);
        for (long k = 0; k < 16; k++)
        {
            double ang = (k * System.Math.PI) / 8L;
            var p = ground(center + (((a * System.Math.Cos(ang)) + (b * System.Math.Sin(ang))) * 25.0), 1.7);
            if (game.FlightWorld.IsWater(p.Normalized()))
            {
                continue;
            }
            if (nearTrees.Every((SceneryObject o) => o.Base.DistanceTo(p) > 5L))
            {
                eye = p;
                break;
            }
        }
        _eye = eye;
        // Al centro del bosque, a 3 u del suelo (la mitad de las copas).
        _look = ground(center, 3.0);
    }
}
