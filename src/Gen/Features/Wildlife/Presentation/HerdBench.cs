// Traducido de features/wildlife/presentation/herd_bench.dart.
#nullable disable
namespace Worldloom.Features.Wildlife.Presentation;


/// <summary>
/// `--rebano &lt;carpeta&gt;` (`fauna_por_planeta.md` §6, «Rendimiento»): el
/// viajero quieto en un llano y un rebaño de [count] animales sueltos
/// delante, todos a la vista. Mide [seconds] s de cuadros y escribe la
/// media y los percentiles en `rebano.txt`. Con `--sin-cuerpos`, el mismo
/// rebaño con el dibujo simple (la comparación A/B).
/// </summary>
public partial class HerdBench
{
    public static string On;
    public const long Count = 20;
    public const double Seconds = 25.0;
    public const double Warmup = 6.0;
    public static readonly DartList<AnimalDef> _mix = DartList<AnimalDef>.Unmodifiable(new AnimalDef[]
    {
        Animals.Deer,
        Animals.Aurochs,
        Animals.Sheep,
        Animals.Pig,
        Animals.Goat,
        Animals.Boar,
    });
    public readonly string Dir;
    public double _clock = 0.0;
    public double _at = 0.0;
    public long _phase = 0;
    public Vector3 _spot;
    public Vector3 _dir;
    public Vector3 _eye;
    public Vector3 _look;
    public System.Action<double> _hook;
    public readonly DartList<double> _frames = new DartList<double>();
    public long _bodiesSeen = 0;

    public HerdBench(string dir)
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
        var run = new HerdBench(d);
        var last = DartDateTime.Now();
        DartTimer.Periodic(new DartDuration(milliseconds: 16L), (DartTimer t) =>
        {
            var now = DartDateTime.Now();
            double dt = D.Clamp((double)(now.Difference(last).InMicroseconds / 1e6), 0.0, 0.1);
            last = now;
            if (!run.Tick(dt))
            {
                t.Cancel();
            }
        });
    }

    public bool Tick(double dt)
    {
        if (_phase == 9)
        {
            return false;
        }
        var wild = WildController.Live;
        if (wild is null)
        {
            return true;
        }
        var game = wild.Game;
        if (!game.LoadTimes.ContainsKey("shaders"))
        {
            return true;
        }
        _clock += dt;
        _hookCamera(game, wild);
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
                    return true;
                }
                if (game.FirstPersonAmount > 0.01)
                {
                    game.Zoom(40.0);
                    return true;
                }
                (Vector3, Vector3)? flat = FaunaPhoto.FlatSpot(w, r.Position);
                if (flat is null)
                {
                    _write("rebano.txt", "sin llano");
                    _phase = 9L;
                    return false;
                }
                _spot = flat.Value.Item1;
                _dir = flat.Value.Item2;
                var up = _spot.Normalized();
                var side = up.Cross(_dir);
                side.Normalize();
                var rand = new DartRandom(7L);
                // En un abanico de 3–9 u delante, mirando a lados al azar.
                for (long i = 0; i < Count; i++)
                {
                    var def = _mix[D.Mod(i, _mix.Length)];
                    double ahead = 3L + rand.NextDouble() * 6L;
                    double across = (rand.NextDouble() * 2L - 1L) * 4L;
                    var at = _spot + (_dir * ahead) + (side * across);
                    double a = rand.NextDouble() * 2L * System.Math.PI;
                    var h = (_dir * System.Math.Cos(a)) + (side * System.Math.Sin(a));
                    wild.DebugPlace(def, at, h, id: 991000 + i, frozen: false);
                }
                _eye = _spot + (up * 1.2) - (_dir * 1.5);
                _look = _spot + (_dir * 6.0);
                _phase = 1L;
                _at = _clock;
                break;
            case 1:
                FaunaPhoto.Stand(w, r, _spot, _dir);
                if (_clock - _at < Warmup)
                {
                    return true;
                }
                _phase = 2L;
                _at = _clock;
                _write("estado.txt", "midiendo");
                break;
            case 2:
                FaunaPhoto.Stand(w, r, _spot, _dir);
                if (_clock - _at < Seconds)
                {
                    return true;
                }
                _report();
                _write("estado.txt", "fin");
                _phase = 9L;
                break;
        }
        return true;
    }

    public void _hookCamera(WorldGame game, WildController wild)
    {
        if ((_hook is not null) && D.Identical(game.OnBuildFrame, _hook))
        {
            return;
        }
        System.Action<double> previous = game.OnBuildFrame;
        _hook = (double dt) =>
        {
            if (previous is { } t1_) t1_(dt);
            if (_eye is not null)
            {
                game.FollowOverride(_eye, D.Also((_look - _eye), o2_ => { o2_.Normalize(); }), 1.0);
            }
            if ((_phase == 2) && dt > 0L)
            {
                _frames.Add(dt * 1000L);
                _bodiesSeen = System.Math.Max(_bodiesSeen, (wild.FaunaBodies is { } t3_ ? ((long?)t3_.Count) : default(long?)) ?? 0);
            }
        };
        game.OnBuildFrame = _hook;
    }

    public void _report()
    {
        var f = D.Build(new DartList<double>(), l4_ =>
        {
            l4_.AddAll(_frames);
        });
        f.Sort();
        double p(double q)
        {
            return f.IsEmpty ? 0.0 : f[D.Clamp(D.Round(((f.Length - 1) * q)), 0L, f.Length - 1)];
        }
        double mean = f.IsEmpty ? (double)(0L) : (double)(f.Reduce((double a, double b) => a + b) / f.Length);
        _write("rebano.txt", ($"cuadros {f.Length}\n" + $"cuerpos {(FaunaBodies.Off ? "no" : "si")} " + $"(max a la vez {_bodiesSeen})\n" + $"media {D.ToStringAsFixed(mean, 2L)} ms\n" + $"p50 {D.ToStringAsFixed(p(0.5), 2L)} ms\n" + $"p95 {D.ToStringAsFixed(p(0.95), 2L)} ms\n" + $"p99 {D.ToStringAsFixed(p(0.99), 2L)} ms\n"));
    }

    public void _write(string name, string text)
    {
        try
        {
            new DartFile($"{Dir}/{name}").WriteAsStringSync(text);
        }
        catch (System.Exception _)
        {
        }
    }
}
