// Traducido de core/perf/sub_laps.dart.
#nullable disable
namespace Worldloom.Core.Perf;


/// <summary>
/// Partes finas del cuadro para `--medir` (`rendimiento.md` §4.4): un
/// sistema marca sus tramos y el juego los suma a las partes del cuadro.
/// Sin medir ([sink] null) no hace nada más que leer el reloj.
/// </summary>
public static partial class SubLaps
{
    /// <summary>A dónde van los tramos (null: no se mide).</summary>
    public static System.Action<string, double> Sink;
    public static readonly DartStopwatch _clock = D.Also(new DartStopwatch(), o1_ => { o1_.Start(); });
    public static long _from = 0;

    /// <summary>Empieza a contar.</summary>
    public static void Start()
    {
        if (Sink is null)
        {
            return;
        }
        _from = _clock.ElapsedMicroseconds;
    }

    /// <summary>Cierra el tramo [name] (desde [start] o la marca anterior).</summary>
    public static void Mark(string name)
    {
        System.Action<string, double> s = Sink;
        if (s is null)
        {
            return;
        }
        long now = _clock.ElapsedMicroseconds;
        s(name, (double)(now - _from) / 1000);
        _from = now;
    }
}
