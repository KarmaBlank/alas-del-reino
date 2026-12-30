// Traducido de features/creatures/presentation/pulido_photo.dart.
#nullable disable
namespace Worldloom.Features.Creatures.Presentation;


/// <summary>
/// `--foto-pulido &lt;carpeta&gt;` (`criaturas.md` §5.2.3, §17.13.1): en un
/// llano, (1) una salvaje territorial a 7 u con su marca sobre la cabeza,
/// de cerca y desde el hombro; (2) el Cachorro alado domado y afuera: el
/// viajero se aleja 22 u y lo alcanza volando (3 cuadros). Cada vista va
/// a `estado.txt` (la captura de afuera la toma).
/// </summary>
public partial class PulidoPhoto
{
    /// <summary>Carpeta (null: apagado). La pone `main.dart`.</summary>
    public static string On;
    /// <summary>La salvaje que te puede atacar (Lobo de ventisca) y la alada.</summary>
    public const long Hostile = 35;
    /// <summary>La salvaje que te puede atacar (Lobo de ventisca) y la alada.</summary>
    public const long Winged = 133;
    public readonly string Dir;
    public double _clock = 0.0;
    public double _at = 0.0;
    public long _phase = 0;
    public long _shot = 0;
    public Vector3 _eye;
    public Vector3 _look;
    public Vector3 _spot;
    public Vector3 _dir;
    public string _key;
    public System.Action<double> _hook;

    public PulidoPhoto(string dir)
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
        var run = new PulidoPhoto(d);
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
        var cc = CreatureController.Live;
        if (cc is null)
        {
            return true;
        }
        var game = cc.Game;
        if (!game.LoadTimes.ContainsKey("shaders"))
        {
            return true;
        }
        _clock += dt;
        if ((_hook is null) || (!D.Identical(game.OnBuildFrame, _hook)))
        {
            System.Action<double> previous = game.OnBuildFrame;
            _hook = (double dt2) =>
            {
                if (previous is { } t1_) t1_(dt2);
                if (_eye is not null)
                {
                    game.FollowOverride(_eye, D.Also((_look - _eye), o2_ => { o2_.Normalize(); }), 1.0);
                }
            };
            game.OnBuildFrame = _hook;
        }
        var w = game.FlightWorld;
        var r = game.LocalState.Rider;
        SpeciesDef sp(long n)
        {
            return CreatureFamilyLib.CodexSpecies.FirstWhere((SpeciesDef s) => s.Number == n);
        }
        switch (_phase)
        {
            case 0:
                if (_clock < 12L || game.LocalState.Mounted)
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
                    return _end();
                }
                _spot = flat.Value.Item1;
                _dir = flat.Value.Item2;
                FaunaPhoto.Stand(w, r, _spot, _dir);
                var at = _ground(w, _spot + (_dir * 7.0));
                _key = cc.DebugSpawnWild(sp(Hostile), at, heading: -_dir);
                cc.DebugHold(_key);
                _phase = 1L;
                _at = _clock;
                break;
            case 1:
                // Desde el hombro del viajero, hacia la salvaje.
                FaunaPhoto.Stand(w, r, _spot, _dir);
                var up = _spot.Normalized();
                var side = up.Cross(_dir);
                side.Normalize();
                var b = cc.DebugBody(_key);
                if (b is null)
                {
                    return true;
                }
                _look = b.HeadPosition;
                _eye = _spot - (_dir * 1.2) + (side * 0.6) + (up * 0.9);
                if (_clock - _at > 4L && (_shot == 0))
                {
                    _write("1_hostil_hombro");
                    _shot = 1L;
                }
                // Y de cerca, de lado.
                if (_clock - _at > 5L)
                {
                    _eye = b.HeadPosition + (side * 2.2) + (up * 0.4) - (_dir * 0.6);
                }
                if (_clock - _at > 6.5 && (_shot == 1))
                {
                    _write("2_hostil_cerca");
                    _shot = 2L;
                }
                if (_clock - _at < 7.5)
                {
                    return true;
                }
                cc.DebugRemoveWild(_key);
                cc.DevTame(sp(Winged));
                _phase = 2L;
                _at = _clock;
                break;
            case 2:
                // El cachorro sale a tu lado; esperar a que se asiente.
                FaunaPhoto.Stand(w, r, _spot, _dir);
                if (_clock - _at < 4L)
                {
                    return true;
                }
                _phase = 3L;
                _at = _clock;
                _shot = 0L;
                break;
            case 3:
                // El viajero se aleja 22 u de golpe: el cachorro lo alcanza
                // volando. La cámara de lado sigue al cachorro.
                var far = _ground(w, _spot + (_dir * 22.0));
                FaunaPhoto.Stand(w, r, far, _dir);
                var b2 = cc.DebugCompanion;
                if (b2 is null)
                {
                    if (_clock - _at > 10L)
                    {
                        return _end();
                    }
                    return true;
                }
                var up2 = b2.Center.Normalized();
                var side2 = up2.Cross(_dir);
                side2.Normalize();
                _look = b2.Center.Clone();
                _eye = b2.Center + (side2 * 5.0) + (up2 * 1.0);
                double t = _clock - _at;
                foreach (var it3_ in DartList<(long, double)>.Of(new (long, double)[] { (0L, 0.8), (1L, 1.6), (2L, 2.4) }))
                {
                    long k = it3_.Item1;
                    double at2 = it3_.Item2;
                    if ((_shot == k) && t > at2)
                    {
                        _write($"{3 + k}_alado_{(b2.Airborne ? "vuela" : "suelo")}");
                        _shot = k + 1;
                    }
                }
                if (t < 6L)
                {
                    return true;
                }
                if (_shot == 3)
                {
                    _write($"6_alado_llega_{(b2.Airborne ? "vuela" : "suelo")}");
                }
                _phase = 4L;
                _at = _clock;
                break;
            case 4:
                if (_clock - _at > 1L)
                {
                    return _end();
                }
                break;
        }
        return true;
    }

    public Vector3 _ground(FlightWorld w, Vector3 p)
    {
        var up = p.Normalized();
        return up * w.SurfaceRadius(up);
    }

    public bool _end()
    {
        _write("fin");
        _phase = 9L;
        return false;
    }

    public void _write(string text)
    {
        try
        {
            new DartDirectory(Dir).CreateSync(recursive: true);
            new DartFile($"{Dir}{DartPlatform.PathSeparator}estado.txt").WriteAsStringSync(text);
        }
        catch (DartFileSystemException)
        {
        }
    }
}
