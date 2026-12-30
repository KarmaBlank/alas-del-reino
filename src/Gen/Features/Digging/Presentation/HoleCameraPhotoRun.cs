// Traducido de features/digging/presentation/hole_camera_photo_run.dart.
#nullable disable
namespace Worldloom.Features.Digging.Presentation;


/// <summary>
/// `--foto-cueva &lt;carpeta&gt;` con `ALAS_FOTO_HOYO=1` (`picar.md` §6): ¿la
/// cámara de 1.ª persona ve a través de la pared de un hoyo de picado?
/// Pica un pozo de unos 0,9 u bajo el viajero (golpes de pico de verdad),
/// lo deja en el fondo y, con la cámara de siempre (sin forzarla), saca
/// `hoyo_1p_pared` (de cara a la pared), `hoyo_1p_costado` (girado 90°) y
/// `hoyo_3p` (en 3.ª persona). Escribe cada nombre en `estado.txt` para que
/// un script de afuera saque la foto, y «fin» al final. Después ahonda el
/// pozo a unos 2,4 u y sale con W y saltos, como el jugador: `hoyo_hondo`,
/// `hoyo_trepa` y `hoyo_afuera`; lo que tardó va a `medidas.txt`.
/// </summary>
public partial class HolePhotoRun
{
    /// <summary>Si se pidió esta prueba.</summary>
    public static readonly bool Wanted = DartPlatform.Environment["ALAS_FOTO_HOYO"] == "1";
    /// <summary>Golpes hacia abajo (0,3 u cada uno) y su corrimiento hacia el frente.</summary>
    public const long _strikes = 3;
    /// <summary>Golpes hacia abajo (0,3 u cada uno) y su corrimiento hacia el frente.</summary>
    public const double _ahead = 0.25;
    public readonly DigController C;
    public double _clock = 0.0;
    public double _at = 0.0;
    public long _phase = 0;
    public Vector3 _center;
    public Vector3 _up;
    public Vector3 _ahead0;
    public double _deep = 0.0;
    public bool _shotClimb = false;
    public bool _dropped = false;

    public HolePhotoRun(DigController c)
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
        double t = _clock - _at;
        var rider = C.Game.LocalState.Rider;
        switch (_phase)
        {
            case 0:
                if (_clock < 20L || C.Game.LocalState.Mounted || (rider.Mode != MotionMode.Grounded) || (C._field is null))
                {
                    return;
                }
                C.Game.SetHour(11.0);
                C.Game.FirstPersonView = true;
                _up = rider.Position.Normalized();
                _center = _up * C._baseAtDir(_up);
                var f = rider.Forward - (_up * rider.Forward.Dot(_up));
                _ahead0 = (f.Length2 > 1e-8) ? f.Normalized() : _up.Cross(Vector3.Create(0.0, 1.0, 0.0)).Normalized();
                for (long k = 0; k < _strikes; k++)
                {
                    // Un pozo apenas alargado: el viajero cabe y la pared queda cerca.
                    C._submit(DigOp.Dig(_center - (_up * (0.3 * k))));
                    C._submit(DigOp.Dig(_center - (_up * (0.3 * k)) + (_ahead0 * _ahead)));
                }
                _next();
                break;
            case 1:
                if (t < 3L)
                {
                    return;
                }
                // Al centro del pozo, un poco arriba: cae solo al fondo.
                C.Game.Carry(_center + (_up * 0.1) - rider.Position);
                _next();
                break;
            case 2:
                if (t < 3L)
                {
                    return;
                }
                rider.Forward.SetFrom(_ahead0);
                _next();
                break;
            case 3:
                if (t < 2L)
                {
                    return;
                }
                _write("estado.txt", "hoyo_1p_pared");
                _next();
                break;
            case 4:
                if (t < 2L)
                {
                    return;
                }
                rider.Forward.SetFrom(_up.Cross(_ahead0).Normalized());
                _next();
                break;
            case 5:
                if (t < 2L)
                {
                    return;
                }
                _write("estado.txt", "hoyo_1p_costado");
                _next();
                break;
            case 6:
                if (t < 2L)
                {
                    return;
                }
                C.Game.FirstPersonView = false;
                _next();
                break;
            case 7:
                if (t < 3L)
                {
                    return;
                }
                _write("estado.txt", "hoyo_3p");
                _next();
                break;
            case 8:
                if (t < 2L)
                {
                    return;
                }
                // A lo ancho también, como quien se abre sitio: si no, se quedaba
                // apoyado en el borde del primer pozo.
                var side = _up.Cross(_ahead0);
                side.Normalize();
                for (long k = 0; k < 8; k++)
                {
                    var at = _center - (_up * (0.3 * k));
                    foreach (var o in DartList<Vector3>.Of(new Vector3[]
                    {
                        new Vector3(default(Vector3.CtorZero)),
                        _ahead0 * _ahead,
                        side * _ahead,
                        side * (-_ahead),
                    }))
                    {
                        C._submit(DigOp.Dig(at + o));
                    }
                }
                _next();
                break;
            case 9:
                if (t < 3L)
                {
                    return;
                }
                // Al fondo, por si quedó sobre un escalón.
                if (!_dropped)
                {
                    _dropped = true;
                    C.Game.Carry(_center - (_up * 1.9) - rider.Position);
                }
                if (t < 5L)
                {
                    return;
                }
                _deep = _sunk;
                _write("estado.txt", "hoyo_hondo");
                _next();
                break;
            case 10:
                if (t < 2L)
                {
                    return;
                }
                C.Game.ScriptInput = (double dt2) => new FlightInput(walk: _ahead0, action: (D.Mod(_clock, 0.5)) < 0.1);
                _next();
                break;
            case 11:
                if ((!_shotClimb) && _sunk < _deep * 0.6)
                {
                    _shotClimb = true;
                    _write("estado.txt", "hoyo_trepa");
                }
                if (_sunk > 0.1 && t < 20L)
                {
                    return;
                }
                C.Game.ScriptInput = null;
                _write("medidas.txt", ($"pozo de {D.ToStringAsFixed(_deep, 2L)} u: " + $"{((_sunk <= 0.1) ? $"salió en {D.ToStringAsFixed(t, 1L)} s" : $"NO SALIÓ ({D.ToStringAsFixed(_sunk, 2L)} u abajo)")}"));
                _next();
                break;
            case 12:
                if (t < 1L)
                {
                    return;
                }
                _write("estado.txt", "hoyo_afuera");
                _next();
                break;
            case 13:
                if (t < 2L)
                {
                    return;
                }
                _write("estado.txt", "fin");
                _phase = 99L;
                break;
        }
    }

    /// <summary>Cuánto están los pies por debajo del suelo natural (u).</summary>
    public double _sunk
    {
        get
        {
            var p = C.Game.LocalState.Rider.Position;
            return C._baseAtDir(p.Normalized()) - (p.Length - 0.12);
        }
    }

    public void _next()
    {
        _phase++;
        _at = _clock;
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
