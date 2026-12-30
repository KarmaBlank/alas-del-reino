// Traducido de features/combat/domain/fixed_step.dart.
#nullable disable
namespace Worldloom.Features.Combat.Domain;


/// <summary>
/// El paso fijo del combate (`combate.md` §4): todo lo del combate avanza
/// en pasos iguales de [dt], aunque el cuadro dure otra cosa. Así un combo
/// se siente igual a 30 y a 144 FPS.
/// </summary>
public partial class CombatStep
{
    public const double Dt = 0.016666666666666666;
    /// <summary>
    /// Como mucho tantos pasos por cuadro (un tirón largo no se «pone al
    /// día» de golpe).
    /// </summary>
    public const long MaxSteps = 8;
    public double _acc = 0.0;

    /// <summary>Cuántos pasos de [dt] tocan en un cuadro de [frameDt] segundos.</summary>
    public long Take(double frameDt)
    {
        if (frameDt <= 0L)
        {
            return 0;
        }
        _acc += frameDt;
        long n = D.Floor((_acc / Dt));
        _acc -= n * Dt;
        if (n > MaxSteps)
        {
            n = MaxSteps;
            _acc = 0.0;
        }
        return n;
    }

    /// <summary>Fracción del próximo paso ya transcurrida (para interpolar poses).</summary>
    public double Alpha
    {
        get => D.Clamp((double)(_acc / Dt), 0.0, 1.0);
    }
}
