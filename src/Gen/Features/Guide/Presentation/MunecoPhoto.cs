// Traducido de features/guide/presentation/muneco_photo.dart.
#nullable disable
namespace Worldloom.Features.Guide.Presentation;


/// <summary>
/// `--foto-muneco &lt;carpeta&gt;` (`tutorial_combate.md` §3): con `--prueba`,
/// lleva la guía al paso «Pega 3 veces a la diana · esquiva el brazo
/// cuando brille», se para frente al muñeco de brazo y saca: la diana de
/// frente (el brazo colgando), el brazo con el aviso y la esquiva (y el
/// contador después). Cada vista se anuncia en `estado.txt`.
/// </summary>
public partial class MunecoPhoto
{
    /// <summary>Carpeta de las fotos (null: apagado). La pone `main.dart`.</summary>
    public static string Dir;
    public static MunecoPhoto _run;
    public double _clock = 0.0;
    public double _at = 0.0;
    public long _phase = 0;
    public bool _hooked = false;
    public Vector3 _eye;
    public Vector3 _look;
    public Vector3 _arm;
    public Vector3 _face;
    public string _lastShot;
    public double _away = 3.6;

    public struct CtorPrivate { }
    public MunecoPhoto(CtorPrivate _)
    {
    }

    public static void Start()
    {
        if ((Dir is null) || (_run is not null))
        {
            return;
        }
        var run = _run = new MunecoPhoto(default(MunecoPhoto.CtorPrivate));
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

    public bool _tick(double dt)
    {
        var camp = CampController.Live;
        var combat = CombatController.Live;
        var guide = GuideController.Live;
        if ((camp is null) || (combat is null) || (guide is null))
        {
            return true;
        }
        var game = camp.Game;
        if (!game.LoadTimes.ContainsKey("shaders"))
        {
            return true;
        }
        if (game.PlanetSeed is null)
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
        if ((_arm is not null) && _phase < 9)
        {
            _stand(camp);
        }
        // En 3.ª persona: que se vea el viajero.
        if (_phase >= 1 && game.FirstPersonAmount > 0.01)
        {
            game.Zoom(40.0);
        }
        switch (_phase)
        {
            case 0:
                if (_clock < 12L || game.LocalState.Mounted)
                {
                    return true;
                }
                var l = PracticeSite.Of(game.FlightWorld.Sampler);
                var d = l.ArmDummy.Normalized();
                _arm = d * game.FlightWorld.SurfaceRadius(d);
                // El de brazo mira al armero.
                var f = -l.Forward;
                var o3_ = (f - (d * f.Dot(d)));
                o3_.Normalize();
                _face = o3_;
                // La guía en el paso 4, con espada y escudo.
                guide.PhotoCourse(CourseStep.Dodge, CourseStyle.Shield);
                _log($"Muñeco de brazo en {D.S(_arm)}");
                _phase = 1L;
                _at = _clock;
                break;
            case 1:
                // Lejos (fuera de su alcance): quieto, el brazo cuelga; la diana
                // de frente.
                _away = 3.6;
                _frontView(0.25);
                if (_clock - _at > 5L)
                {
                    _shot("diana_de_frente");
                    _phase = 2L;
                    _at = _clock;
                }
                break;
            case 2:
                if (_clock - _at > 1.2)
                {
                    // Cerca, a tiro del brazo: despierta.
                    _away = 1.3;
                    _sideView();
                    _phase = 3L;
                    _at = _clock;
                }
                break;
            case 3:
                // El aviso: alzado, temblando y brillando.
                // (La captura de afuera llega ~0,4 s después: se pide al empezar.)
                if (combat.PracticeArmWarning > 0.05)
                {
                    _shot("brazo_aviso");
                    _phase = 4L;
                    _at = _clock;
                }
                break;
            case 4:
                // Al siguiente aviso, esquiva.
                if (_clock - _at > 1.0 && combat.PracticeArmWarning > 0.3)
                {
                    game.Dodge();
                    _shot("esquiva");
                    _phase = 5L;
                    _at = _clock;
                }
                break;
            case 5:
                if (_clock - _at > 1.6)
                {
                    _shot("esquiva_contador");
                    _phase = 6L;
                    _at = _clock;
                }
                break;
            case 6:
                if (_clock - _at > 1.0)
                {
                    _shot("fin");
                    return false;
                }
                break;
        }
        return true;
    }

    /// <summary>Parado frente al muñeco, a [_away] u, mirándolo.</summary>
    public void _stand(CampController camp)
    {
        if (_phase == 5)
        {
            return;
        }
        // que la esquiva se mueva
        var game = camp.Game;
        var rider = game.LocalState.Rider;
        var at = _arm + (_face * _away);
        var up = at.Normalized();
        rider.Position.SetFrom(up * (game.FlightWorld.SurfaceRadius(up) + 0.12));
        var f = -_face;
        var o4_ = (f - (up * f.Dot(up)));
        o4_.Normalize();
        rider.Forward = o4_;
        rider.Speed = 0.0;
        rider.Mode = MotionMode.Grounded;
    }

    /// <summary>Detrás del viajero, a la altura del pecho del muñeco.</summary>
    public void _frontView(double side)
    {
        var up = _arm.Normalized();
        var s = up.Cross(_face);
        s.Normalize();
        _eye = _arm + (_face * 1.5) + (up * 0.42) + (s * side);
        _look = _arm + (up * 0.36);
    }

    /// <summary>De costado y un poco atrás: el viajero, el brazo y el barrido.</summary>
    public void _sideView()
    {
        var up = _arm.Normalized();
        var s = up.Cross(_face);
        s.Normalize();
        _eye = _arm + (_face * (_away + 0.9)) + (s * 1.1) + (up * 0.6);
        _look = _arm + (_face * (_away * 0.45)) + (up * 0.38);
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
        var d = Dir;
        if (d is null)
        {
            return;
        }
        try
        {
            new DartFile($"{d}{DartPlatform.PathSeparator}{file}").WriteAsStringSync(text, mode: append ? DartFileMode.Append : DartFileMode.Write);
        }
        catch (DartFileSystemException)
        {
        }
    }
}
