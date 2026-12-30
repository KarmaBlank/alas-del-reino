// Traducido de features/world/domain/gpu_model.dart.
#nullable disable
namespace Worldloom.Features.World.Domain;


public partial class GpuSpec
{
    public static readonly GpuSpec Rtx5070 = new GpuSpec("RTX 5070", 30.9, 672.0, 0.6);
    public static readonly GpuSpec Rtx2060 = new GpuSpec("RTX 2060", 6.5, 336.0, 1.0);
    public static readonly GpuSpec Gtx1660 = new GpuSpec("GTX 1660", 5.0, 192.0, 1.0);
    public static readonly GpuSpec Gtx1650 = new GpuSpec("GTX 1650", 3.0, 128.0, 1.0);
    public static readonly GpuSpec Gtx1060 = new GpuSpec("GTX 1060 6 GB", 4.4, 192.0, 1.0);
    public static readonly GpuSpec Rx580 = new GpuSpec("RX 580", 6.2, 256.0, 0.85);
    public static readonly GpuSpec Gtx1050ti = new GpuSpec("GTX 1050 Ti", 2.1, 112.0, 1.0);
    public static readonly GpuSpec IrisXe = new GpuSpec("Iris Xe 96 UE", 2.2, 68.0, 0.8);
    /// <summary>Las GPUs objetivo, de la más fuerte a la más débil.</summary>
    public static readonly DartList<GpuSpec> Targets = DartList<GpuSpec>.Unmodifiable(new GpuSpec[]
    {
        Rtx2060,
        Rx580,
        Gtx1660,
        Gtx1060,
        Gtx1650,
        Gtx1050ti,
        IrisXe,
    });
    public readonly string Name;
    /// <summary>TFLOPS FP32 de fábrica.</summary>
    public readonly double Tflops;
    /// <summary>Ancho de banda de memoria (GB/s).</summary>
    public readonly double Bandwidth;
    /// <summary>
    /// Cuánto de sus TFLOPS rinde en juegos (doble emisión FP32 desde
    /// Ampere: ~0,6).
    /// </summary>
    public readonly double ArchEff;

    public GpuSpec(string name, double tflops, double bandwidth, double archEff)
    {
        this.Name = name;
        this.Tflops = tflops;
        this.Bandwidth = bandwidth;
        this.ArchEff = archEff;
    }

    public double EffectiveTflops
    {
        get => Tflops * ArchEff;
    }
}

/// <summary>Una muestra de `nvidia-smi`.</summary>
public partial class GpuSample
{
    public readonly long WallMs;
    /// <summary>0–1.</summary>
    public readonly double Utilization;
    public readonly double ClockMhz;

    public GpuSample(long wallMs, double utilization, double clockMhz)
    {
        this.WallMs = wallMs;
        this.Utilization = utilization;
        this.ClockMhz = clockMhz;
    }
}

public static partial class GpuModel
{
    /// <summary>Peso del cómputo frente a la memoria en el *roofline* mezclado.</summary>
    public const double Alpha = 0.5;
    /// <summary>
    /// Parte del costo que no depende de los píxeles (mapas de sombra,
    /// reflejo, vértices del terreno y el pasto).
    /// </summary>
    public const double FixedShare = 0.25;
    /// <summary>Resolución de referencia.</summary>
    public const long RefPixels = 2073600;

    /// <summary>
    /// ms de GPU por cuadro en la GPU medida, normalizados a su reloj
    /// máximo: con poca carga el reloj baja y el uso sube.
    /// </summary>
    public static double BusyMsAtMaxClock(GpuSample s, double frameMs, double maxClockMhz)
    {
        return s.Utilization * frameMs * D.Clamp((double)(s.ClockMhz / maxClockMhz), 0.0, 1.0);
    }

    /// <summary>Factor por el que se multiplica el tiempo al pasar de [from] a [to].</summary>
    public static double Scale(GpuSpec from, GpuSpec to)
    {
        return ((Alpha * from.EffectiveTflops) / to.EffectiveTflops) + (((1L - Alpha) * from.Bandwidth) / to.Bandwidth);
    }

    /// <summary>
    /// ms estimados en [to] a 1080p con la escala de resolución
    /// [renderScale] (1 = nativa), desde [refMs] medidos en [from] con
    /// [measuredPixels] píxeles en pantalla y escala [measuredScale].
    /// </summary>
    public static double Estimate(double refMs, GpuSpec from, GpuSpec to, long measuredPixels = 2073600, double measuredScale = 1.0, double renderScale = 1.0)
    {
        double measured = measuredPixels * measuredScale * measuredScale;
        double target = RefPixels * renderScale * renderScale;
        double pixelRatio = target / System.Math.Max((double)1L, measured);
        return refMs * Scale(from, to) * ((1L - FixedShare) * pixelRatio + FixedShare);
    }

    /// <summary>FPS con vsync a 60 dado un costo de [ms] (el más lento manda).</summary>
    public static double Fps(double ms)
    {
        return (ms <= ((double)1000L / 60L)) ? 60.0 : 1000L / ms;
    }
}
