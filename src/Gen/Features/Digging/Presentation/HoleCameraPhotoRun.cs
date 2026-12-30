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
/// un script de afuera saque la foto, y «fin» al final.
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
                _write("estado.txt", "fin");
                _phase = 99L;
                break;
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
