// Traducido de features/weather/domain/weather_tracker.dart.
#nullable disable
namespace Worldloom.Features.Weather.Domain;


/// <summary>
/// El clima donde está la cámara, recalculado cada [interval] segundos
/// (`clima.md` §6: la CPU del clima ≤ 0,1 ms por cuadro) y suavizado entre
/// medidas para que nada salte.
/// </summary>
public partial class WeatherTracker
{
    /// <summary>Cada cuánto se mide el clima (s).</summary>
    public const double Interval = 0.5;
    /// <summary>Tiempo (s) en que lo que se ve alcanza a la medida nueva.</summary>
    public const double Ease = 4.0;
    public readonly WeatherField Field;
    public readonly WeatherState State;
    public WeatherSample _target = WeatherSample.Clear;
    public WeatherSample _now = WeatherSample.Clear;
    public double _wait = 0.0;
    public bool _first = true;

    public WeatherTracker(WeatherField @field, WeatherState state)
    {
        this.Field = @field;
        this.State = state;
    }

    /// <summary>El clima de ahora (suavizado).</summary>
    public WeatherSample Current
    {
        get => _now;
    }

    /// <summary>La última medida, sin suavizar.</summary>
    public WeatherSample Target
    {
        get => _target;
    }

    /// <summary>
    /// Avanza [dt] segundos con la cámara en [p] (altura [altitude] sobre el
    /// mar) y el reloj del mundo en [t].
    /// </summary>
    public WeatherSample Update(double dt, Vector3 p, double t, double altitude = 0.0)
    {
        _wait -= dt;
        if (_wait <= 0L || _first)
        {
            _wait = Interval;
            _target = State.Sample(Field, p, t, altitude: altitude);
            if (_first)
            {
                _now = _target;
                _first = false;
            }
        }
        double k = D.Clamp((double)(dt / Ease), 0.0, 1.0);
        _now = _now.Lerp(_target, k);
        return _now;
    }

    /// <summary>
    /// Vuelve a medir en el próximo cuadro sin suavizar (al cargar, al
    /// teletransportarse o al forzar un clima).
    /// </summary>
    public void Snap()
    {
        _first = true;
    }
}
