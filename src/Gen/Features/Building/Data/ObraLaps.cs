// Traducido de features/building/data/obra_laps.dart.
#nullable disable
namespace Worldloom.Features.Building.Data;


/// <summary>
/// Lo que tardó cada etapa de las obras (y de las casas de aldea) desde la
/// última vez que alguien lo leyó (`construccion_v3.md` §10, «Sin
/// tirones»): la prueba de obra lo lee cada cuadro y guarda el del cuadro
/// peor. Dart puro; si nadie lo lee, solo suma.
/// </summary>
public static partial class ObraLaps
{
    [System.ThreadStatic] static DartMap<string, double> _msOwn; [System.ThreadStatic] static bool _msHas;
    public static DartMap<string, double> _ms
    {
        get { if (!_msHas) { _msOwn = new DartMap<string, double>(); _msHas = true; } return _msOwn; }
        set { _msOwn = value; _msHas = true; }
    }
    public static readonly DartStopwatch _clock = D.Also(new DartStopwatch(), o1_ => { o1_.Start(); });

    /// <summary>Suma [ms] a la etapa [name].</summary>
    public static void Add(string name, double ms)
    {
        _ms[name] = (_ms.Get(name) ?? 0.0) + ms;
    }

    /// <summary>Corre [fn] y suma lo que tardó a [name].</summary>
    public static T Time<T>(string name, System.Func<T> fn)
    {
        long from = _clock.ElapsedMicroseconds;
        try
        {
            return fn();
        }
        finally
        {
            Add(name, (double)(_clock.ElapsedMicroseconds - from) / 1000);
        }
    }

    /// <summary>Lo acumulado desde la última lectura (y empieza de cero).</summary>
    public static DartMap<string, double> Take()
    {
        var @out = DartMap<string, double>.Of(_ms);
        _ms.Clear();
        return @out;
    }
}
