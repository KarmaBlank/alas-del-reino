// Traducido de features/player/domain/hand_sway.dart.
#nullable disable
namespace Worldloom.Features.Player.Domain;


/// <summary>
/// El vaivén de las manos de la vista en 1.ª persona
/// (`primera_persona.md` §4, §12.1): respiración, el ocho del paso (solo
/// pisando y sin deslizar: saltando o deslizándote la mano queda quieta),
/// la inercia al mirar, el golpe al aterrizar y el bajar y subir al
/// cambiar de casilla. Todo fórmula y resortes; Dart puro.
/// Distancias en u (espacio de la cámara: x derecha, y arriba, z
/// adelante) y ángulos en radianes.
/// </summary>
public partial class HandSway
{
    public const double _swapHalf = 0.15;
    /// <summary>Hasta dónde se atrasan las manos al mirar (rad).</summary>
    public const double MaxLag = 0.1;
    /// <summary>Cuánto tarda el paso en apagarse al saltar o deslizar (s).</summary>
    public const double StillTime = 0.08;
    /// <summary>Cuánto baja la mano al aterrizar (u).</summary>
    public const double LandDip = 0.012;
    public double X = 0.0;
    public double Y = 0.0;
    public double Z = 0.0;
    /// <summary>Alabeo de la mano con el paso (rad, + a la izquierda).</summary>
    public double Roll = 0.0;
    /// <summary>Retraso de las manos al girar la vista (+ a la derecha / abajo).</summary>
    public double LagYaw = 0.0;
    /// <summary>Retraso de las manos al girar la vista (+ a la derecha / abajo).</summary>
    public double LagPitch = 0.0;
    /// <summary>0 a la vista, 1 escondida abajo (cambio de casilla).</summary>
    public double Lower = 0.0;
    public double _clock = 0.0;
    public double _air = 0.0;
    public double _land = 0.0;
    /// <summary>0 pisando, 1 en el aire o deslizando: apaga el paso (§12.1).</summary>
    public double _still = 0.0;
    public double _lagYawV = 0.0;
    public double _lagPitchV = 0.0;
    public double _swapT = -1.0;
    public bool _swapped = false;

    /// <summary>Empieza a bajar la mano para cambiar lo que lleva.</summary>
    public void StartSwap()
    {
        if (_swapT < 0L || _swapT > _swapHalf)
        {
            _swapT = 0.0;
            _swapped = false;
        }
    }

    /// <summary>Bajando para cambiar de casilla (todavía no subió).</summary>
    public bool Swapping
    {
        get => _swapT >= 0L;
    }

    /// <summary>
    /// Avanza [dt]. [gait]: fase del paso (rad, la del cuerpo); [walk] y
    /// [run] 0–1; [grounded]; [sliding]: deslizándose con C; [yawRate],
    /// [pitchRate]: giro de la vista (rad/s). [climb] (cuánto sube o cae
    /// la cámara, u/s) ya no mueve la mano (§12.1).
    /// Devuelve true el cuadro en que la mano llegó abajo (ahí se
    /// cambia el objeto).
    /// </summary>
    public bool Step(double dt, double gait = 0.0, double walk = 0.0, double run = 0.0, bool grounded = true, bool sliding = false, double yawRate = 0.0, double pitchRate = 0.0, double climb = 0.0)
    {
        if (dt <= 0L)
        {
            return false;
        }
        _clock += dt;
        // Aire y aterrizaje.
        double wasAir = _air;
        _air += ((grounded ? 0.0 : 1.0) - _air) * (1L - System.Math.Exp((-6L) * dt));
        if (grounded && wasAir > 0.5)
        {
            _land = 1.0;
        }
        _land *= System.Math.Exp(((-dt) / 0.2) * 3L);
        // Saltando, cayendo o deslizando, el paso se apaga (§12.1).
        double still = (grounded && (!sliding)) ? 0.0 : 1.0;
        _still += (still - _still) * (1L - System.Math.Exp((-dt) / StillTime));
        // Respiración: 3 mm a 0,25 Hz.
        double breath = 0.003 * System.Math.Sin(_clock * 2L * System.Math.PI * 0.25);
        // Ocho del paso: de lado a la cadencia, de alto al doble (la mano
        // baja cuando pisa), un vaivén adelante y atrás y un alabeo chico.
        double amp = D.Clamp((double)walk, 0.0, 1.0) * (1L + 0.8 * D.Clamp((double)run, 0.0, 1.0)) * (1L - _still);
        double sx = 0.009 * amp * System.Math.Sin(gait);
        double sy = (-0.007) * amp * 0.5 * (1L - System.Math.Cos(2L * gait));
        double sz = 0.003 * amp * System.Math.Cos(2L * gait);
        Roll = 0.035 * amp * System.Math.Sin(gait);
        // Inercia: resorte crítico hacia el retraso que pide el giro.
        const double w = 14.0;
        double ty = D.Clamp((double)((-yawRate) * 0.025), -MaxLag, MaxLag);
        _lagYawV += (w * w * (ty - LagYaw) - 2L * w * _lagYawV) * dt;
        LagYaw += _lagYawV * dt;
        double tp = D.Clamp((double)((-pitchRate) * 0.025), -MaxLag, MaxLag);
        _lagPitchV += (w * w * (tp - LagPitch) - 2L * w * _lagPitchV) * dt;
        LagPitch += _lagPitchV * dt;
        // Cambio de casilla: baja 0,15 s, cambia, sube 0,15 s.
        bool swapNow = false;
        if (_swapT >= 0L)
        {
            _swapT += dt;
            if ((!_swapped) && _swapT >= _swapHalf)
            {
                _swapped = true;
                swapNow = true;
            }
            double k = (_swapT < _swapHalf) ? _swapT / _swapHalf : 1L - ((_swapT - _swapHalf) / _swapHalf);
            Lower = _smooth(k);
            if (_swapT >= 2L * _swapHalf)
            {
                _swapT = -1.0;
                Lower = 0.0;
            }
        }
        X = sx;
        // En el aire ya no sube ni se atrasa al subir o caer: quieta (§12.1).
        Y = breath + sy - LandDip * _land;
        Z = sz;
        return swapNow;
    }

    public static double _smooth(double u)
    {
        double x = D.Clamp((double)u, 0.0, 1.0);
        return x * x * (3L - 2L * x);
    }
}
