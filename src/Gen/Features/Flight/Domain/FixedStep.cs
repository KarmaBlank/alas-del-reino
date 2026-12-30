// Traducido de features/flight/domain/fixed_step.dart.
#nullable disable
namespace Worldloom.Features.Flight.Domain;


/// <summary>
/// Reloj de paso fijo (`flight.md`, «Física a paso fijo»): la simulación
/// avanza siempre en pasos de [step] segundos, sin importar los FPS. El
/// cuadro le pasa el tiempo real y este dice cuántos pasos tocan; lo que
/// sobra queda para el cuadro siguiente y sirve para interpolar el dibujo.
/// </summary>
public partial class FixedStep
{
    /// <summary>Pasos por segundo.</summary>
    public readonly long Hz;
    /// <summary>
    /// El tiempo real máximo que se recupera de un cuadro. Más que eso es una
    /// pausa (ventana arrastrada, depurador): se descarta en vez de simular
    /// segundos de golpe. A 4 FPS el juego todavía va a tiempo real.
    /// </summary>
    public readonly double MaxFrame;
    public double _left = 0.0;

    public FixedStep(long hz = 120, double maxFrame = 0.25)
    {
        this.Hz = hz;
        this.MaxFrame = maxFrame;
    }

    public double Step
    {
        get => (double)1 / Hz;
    }

    /// <summary>Suma [dt] segundos reales y devuelve cuántos pasos corren ahora.</summary>
    public long Advance(double dt)
    {
        _left += D.Clamp((double)dt, 0.0, MaxFrame);
        long n = D.Floor((_left * Hz + 1e-9));
        _left -= (double)n / Hz;
        if (_left < 0L)
        {
            _left = 0.0;
        }
        return n;
    }

    /// <summary>
    /// Qué tan entre el paso anterior y el último está el cuadro (0..1):
    /// para dibujar entre los dos estados.
    /// </summary>
    public double Alpha
    {
        get => D.Clamp((double)(_left * Hz), 0.0, 1.0);
    }

    public void Reset()
    {
        _left = 0.0;
    }
}
