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
            _choose(game, config);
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
