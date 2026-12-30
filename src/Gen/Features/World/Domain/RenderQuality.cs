// Traducido de features/world/domain/render_quality.dart.
#nullable disable
namespace Worldloom.Features.World.Domain;


/// <summary>
/// Calidad gráfica (`render_quality.md`): resolución interna del 3D y
/// pasos de las nubes. Dart puro.
/// </summary>
public sealed partial class QualityMode : DartEnum
{
    public static readonly QualityMode Auto = new("auto", 0, "Automática");
    public static readonly QualityMode High = new("high", 1, "Alta");
    public static readonly QualityMode Medium = new("medium", 2, "Media");
    public static readonly QualityMode Low = new("low", 3, "Baja");

    /// <summary>Queda marcada sola al tocar una opción avanzada (`opciones_graficas.md`).</summary>
    public static readonly QualityMode Custom = new("custom", 4, "Personalizada");

    public static readonly DartList<QualityMode> Values = DartList<QualityMode>.Unmodifiable(new QualityMode[] { Auto, High, Medium, Low });
    public readonly string Label;

    public QualityMode(string enumName, long enumIndex, string label) : base(enumName, enumIndex)
    {
        this.Label = label;
    }

    public static QualityMode Parse(string s)
    {
        if (s == Custom.EnumName) return Custom;
        return Values.FirstWhere((QualityMode m) => m.EnumName == s, orElse: () => QualityMode.Auto);
    }
}

/// <summary>
/// Los escalones de resolución (1 = nativa). Las nubes dan pasos más
/// largos cuanto más baja (menos muestras por píxel).
/// </summary>
public static partial class QualityLevels
{
    public static readonly DartList<double> Scales = DartList<double>.Unmodifiable(new double[] { 1.0, 0.85, 0.7, 0.6, 0.5 });

    public static double ScaleFor(QualityMode m)
    {
        return ((double)(m switch
        {
            var c1_ when (c1_ == QualityMode.High || c1_ == QualityMode.Auto) => 1.0,
            var c2_ when c2_ == QualityMode.Medium => 0.7,
            var c3_ when c3_ == QualityMode.Low => 0.5,
            _ => global::Worldloom.Features.Graphics.Domain.GraphicsOptions.Current.Scale / 100.0,
        }));
    }

    /// <summary>Multiplicador del paso del rayo de las nubes para una escala.</summary>
    public static double CloudStepFor(double scale)
    {
        return 1.0 + D.Clamp((double)(1.0 - scale), 0.0, 0.5) * 2.0;
    }
}

/// <summary>
/// Baja la resolución cuando los FPS no llegan y la sube con cuidado
/// cuando sobran (`render_quality.md` §2).
/// </summary>
public partial class AutoQuality
{
    /// <summary>Por debajo de esto, se baja un escalón.</summary>
    public const double LowFps = 50.0;
    /// <summary>Por encima (casi 60 con vsync), se prueba subir.</summary>
    public const double HighFps = 58.5;
    /// <summary>Al abrir: el mundo carga y los primeros cuadros no cuentan.</summary>
    public const double Warmup = 6.0;
    /// <summary>
    /// ¿Sirvió bajar? (`render_quality.md` §2.1). Los FPS antes de bajar,
    /// los medidos después y cuánto se esperó.
    /// </summary>
    public const double Gain = 1.06;
    /// <summary>
    /// ¿Sirvió bajar? (`render_quality.md` §2.1). Los FPS antes de bajar,
    /// los medidos después y cuánto se esperó.
    /// </summary>
    public const double VerifyFor = 1.5;
    /// <summary>
    /// ¿Sirvió bajar? (`render_quality.md` §2.1). Los FPS antes de bajar,
    /// los medidos después y cuánto se esperó.
    /// </summary>
    public const double HoldFirst = 20.0;
    /// <summary>
    /// ¿Sirvió bajar? (`render_quality.md` §2.1). Los FPS antes de bajar,
    /// los medidos después y cuánto se esperó.
    /// </summary>
    public const double HoldMost = 120.0;
    public long _level = 0;
    public double _time = 0.0;
    public double _low = 0.0;
    public double _high = 0.0;
    public double _cooldown = 0.0;
    /// <summary>
    /// Después de una subida que hizo caer los FPS: no volver a probar en
    /// un rato (evita el sube y baja).
    /// </summary>
    public double _noRaise = 0.0;
    public double _sinceRaise = 1e9;
    public double _before = 0.0;
    public double _lowSum = 0.0;
    public double _after = 0.0;
    public double _afterTime = 0.0;
    public bool _checking = false;
    public double _noLower = 0.0;
    public double _hold = HoldFirst;

    public long Level
    {
        get => _level;
    }

    public double Scale
    {
        get => QualityLevels.Scales[_level];
    }

    /// <summary>
    /// Una muestra de [fps] promediada en [dt] segundos. [loading]: el
    /// mundo se está generando (no cuenta). Devuelve si cambió la escala.
    /// </summary>
    public bool Sample(double fps, double dt, bool loading = false)
    {
        _time += dt;
        _cooldown -= dt;
        _noRaise -= dt;
        _noLower -= dt;
        _sinceRaise += dt;
        if (loading || _time < Warmup)
        {
            _low = 0.0;
            _lowSum = 0.0;
            _high = 0.0;
            _checking = false;
            return false;
        }
        // Con la escala nueva ya asentada: si los FPS no subieron, el límite es
        // el procesador y dibujar menos píxeles solo desenfoca. Se deshace.
        if (_checking && _cooldown <= 0L)
        {
            _after += fps * dt;
            _afterTime += dt;
            if (_afterTime < VerifyFor)
            {
                return false;
            }
            _checking = false;
            if ((_after / _afterTime) < _before * Gain)
            {
                _level--;
                _noLower = _hold;
                _hold = System.Math.Min(HoldMost, _hold * 2L);
                _reset(2.5);
                return true;
            }
            _hold = HoldFirst;
        }
        _lowSum = (fps < LowFps) ? _lowSum + fps * dt : 0.0;
        _low = (fps < LowFps) ? _low + dt : 0.0;
        _high = (fps > HighFps) ? _high + dt : 0.0;
        if (_low >= 1.5 && _cooldown <= 0L && _noLower <= 0L && _level < QualityLevels.Scales.Length - 1)
        {
            if (_sinceRaise < 8L)
            {
                _noRaise = 90.0;
            }
            _level++;
            _before = _lowSum / _low;
            _after = 0.0;
            _afterTime = 0.0;
            _checking = true;
            _reset(2.5);
            return true;
        }
        if (_high >= 12L && _cooldown <= 0L && _noRaise <= 0L && _level > 0)
        {
            _level--;
            _sinceRaise = 0.0;
            _reset(4.0);
            return true;
        }
        return false;
    }

    public void _reset(double cooldown)
    {
        _low = 0.0;
        _lowSum = 0.0;
        _high = 0.0;
        _cooldown = cooldown;
    }
}
