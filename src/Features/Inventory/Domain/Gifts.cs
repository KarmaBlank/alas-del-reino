#nullable disable
namespace Worldloom.Features.Inventory.Domain;

/// <summary>Algo que te dan: qué es, para qué sirve y su dibujo (objetos, una criatura o una mejora tuya).</summary>
public sealed record Gift(string Title, string Detail = null, DartMap<string, long> Items = null, CreatureGenome Pal = null, string Power = null);

/// <summary>
/// Lo que recibes, al medio de la pantalla y de a uno (`ui.md` §12.4). Si llegan
/// varios juntos, esperan su turno.
/// </summary>
public class Gifts
{
    /// <summary>Lo que se ve cada uno, y lo que tarda en entrar y en irse (s).</summary>
    public const double Shown = 3.6, In = 0.35, Out = 0.5;
    readonly System.Collections.Generic.Queue<Gift> _next = new();
    public readonly ValueNotifier<long> Tick = new(0);

    public Gift Now { get; private set; }
    public double T { get; private set; }

    public void Give(Gift g) => _next.Enqueue(g);

    /// <summary>[wait]: hay un menú abierto; el que sigue espera.</summary>
    public void Step(double dt, bool wait = false)
    {
        if (Now is null && (wait || _next.Count == 0)) return;
        if (Now is null) (Now, T) = (_next.Dequeue(), 0);
        else if ((T += dt) >= Shown) Now = null;
        Tick.Value++;
    }

    public static double Alpha(double t) => Ease(t / In) * Ease((Shown - t) / Out);

    /// <summary>Entra pasándose un poco de su tamaño y se acomoda.</summary>
    public static double Scale(double t) { var x = System.Math.Clamp(t / 0.55, 0, 1); return 1 - System.Math.Exp(-6 * x) * System.Math.Cos(9 * x) * (1 - x) * 0.6; }

    static double Ease(double x) { x = System.Math.Clamp(x, 0, 1); return x * x * (3 - 2 * x); }
}
