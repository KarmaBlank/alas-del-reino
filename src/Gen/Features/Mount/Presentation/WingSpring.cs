// Traducido de features/mount/presentation/wing_spring.dart.
#nullable disable
namespace Worldloom.Features.Mount.Presentation;


/// <summary>
/// Un resorte amortiguado para lo que el aire mueve (alas, brazos): sigue a
/// su objetivo con inercia y un pequeño rebote al soltarse.
///
/// Avanza en pasos fijos de 1/120 s (nunca atado a los FPS): el tiempo que
/// sobra queda para el cuadro siguiente.
/// </summary>
public partial class WingSpring
{
    public const double _step = 0.008333333333333333;
    /// <summary>Rigidez (1/s²) y amortiguación (1 = sin rebote).</summary>
    public readonly double Stiffness;
    /// <summary>Rigidez (1/s²) y amortiguación (1 = sin rebote).</summary>
    public readonly double Damping;
    public double Value = 0.0;
    public double _velocity = 0.0;
    public double _left = 0.0;

    public WingSpring(double stiffness, double damping)
    {
        this.Stiffness = stiffness;
        this.Damping = damping;
    }

    public void Step(double target, double dt)
    {
        _left += System.Math.Min(dt, 0.25);
        double c = 2L * Damping * System.Math.Sqrt(Stiffness);
        while (_left >= _step)
        {
            _left -= _step;
            double a = Stiffness * (target - Value) - c * _velocity;
            _velocity += a * _step;
            Value += _velocity * _step;
        }
    }
}
