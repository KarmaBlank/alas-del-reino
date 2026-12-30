// Traducido de features/coop/domain/world_clock_sync.dart.
#nullable disable
namespace Worldloom.Features.Coop.Domain;


/// <summary>
/// Lleva la hora del mundo de un invitado hacia la del anfitrión sin
/// saltos (`coop.md` §2): la diferencia se come de a poco. Solo al entrar,
/// o con más de [snapAbove] segundos de diferencia, se pone de una vez.
/// </summary>
public partial class WorldClockSync
{
    /// <summary>Fracción de la diferencia que se corrige por segundo.</summary>
    public readonly double Rate;
    public readonly double SnapAbove;
    public double? _target;
    public double _targetAge = 0.0;

    public WorldClockSync(double rate = 0.5, double snapAbove = 60.0)
    {
        this.Rate = rate;
        this.SnapAbove = snapAbove;
    }

    /// <summary>Llegó la hora del anfitrión.</summary>
    public void Receive(double worldTime)
    {
        _target = worldTime;
        _targetAge = 0.0;
    }

    /// <summary>La hora local tras avanzar [dt] segundos.</summary>
    public double Advance(double local, double dt)
    {
        double next = local + dt;
        double? target = _target;
        if (target is null)
        {
            return next;
        }
        _targetAge += dt;
        double want = target.Value + _targetAge;
        double diff = want - next;
        if (System.Math.Abs(diff) > SnapAbove)
        {
            return want;
        }
        next += diff * D.Clamp((double)(Rate * dt), 0.0, 1.0);
        return next;
    }
}
