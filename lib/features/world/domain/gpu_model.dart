/// Modelo para estimar el costo de la GPU en otras tarjetas a partir de
/// lo medido con `nvidia-smi` en la del dueño (`rendimiento.md` §5).
/// Dart puro.
library;

import 'dart:math' as math;

class GpuSpec {
  const GpuSpec(this.name, this.tflops, this.bandwidth, this.archEff);

  final String name;

  /// TFLOPS FP32 de fábrica.
  final double tflops;

  /// Ancho de banda de memoria (GB/s).
  final double bandwidth;

  /// Cuánto de sus TFLOPS rinde en juegos (doble emisión FP32 desde
  /// Ampere: ~0,6).
  final double archEff;

  double get effectiveTflops => tflops * archEff;

  static const rtx5070 = GpuSpec('RTX 5070', 30.9, 672, 0.6);
  static const rtx2060 = GpuSpec('RTX 2060', 6.5, 336, 1.0);
  static const gtx1660 = GpuSpec('GTX 1660', 5.0, 192, 1.0);
  static const gtx1650 = GpuSpec('GTX 1650', 3.0, 128, 1.0);
  static const gtx1060 = GpuSpec('GTX 1060 6 GB', 4.4, 192, 1.0);
  static const rx580 = GpuSpec('RX 580', 6.2, 256, 0.85);
  static const gtx1050ti = GpuSpec('GTX 1050 Ti', 2.1, 112, 1.0);
  static const irisXe = GpuSpec('Iris Xe 96 UE', 2.2, 68, 0.8);

  /// Las GPUs objetivo, de la más fuerte a la más débil.
  static const targets = [
    rtx2060,
    rx580,
    gtx1660,
    gtx1060,
    gtx1650,
    gtx1050ti,
    irisXe,
  ];
}

/// Una muestra de `nvidia-smi`.
class GpuSample {
  const GpuSample({
    required this.wallMs,
    required this.utilization,
    required this.clockMhz,
  });

  final int wallMs;

  /// 0–1.
  final double utilization;
  final double clockMhz;
}

abstract final class GpuModel {
  /// Peso del cómputo frente a la memoria en el *roofline* mezclado.
  static const alpha = 0.5;

  /// Parte del costo que no depende de los píxeles (mapas de sombra,
  /// reflejo, vértices del terreno y el pasto).
  static const fixedShare = 0.25;

  /// Resolución de referencia.
  static const refPixels = 1920 * 1080;

  /// ms de GPU por cuadro en la GPU medida, normalizados a su reloj
  /// máximo: con poca carga el reloj baja y el uso sube.
  static double busyMsAtMaxClock(
          GpuSample s, double frameMs, double maxClockMhz) =>
      s.utilization * frameMs * (s.clockMhz / maxClockMhz).clamp(0.0, 1.0);

  /// Factor por el que se multiplica el tiempo al pasar de [from] a [to].
  static double scale(GpuSpec from, GpuSpec to) =>
      alpha * from.effectiveTflops / to.effectiveTflops +
      (1 - alpha) * from.bandwidth / to.bandwidth;

  /// ms estimados en [to] a 1080p con la escala de resolución
  /// [renderScale] (1 = nativa), desde [refMs] medidos en [from] con
  /// [measuredPixels] píxeles en pantalla y escala [measuredScale].
  static double estimate({
    required double refMs,
    required GpuSpec from,
    required GpuSpec to,
    int measuredPixels = refPixels,
    double measuredScale = 1,
    double renderScale = 1,
  }) {
    final measured = measuredPixels * measuredScale * measuredScale;
    final target = refPixels * renderScale * renderScale;
    final pixelRatio = target / math.max(1, measured);
    return refMs *
        scale(from, to) *
        ((1 - fixedShare) * pixelRatio + fixedShare);
  }

  /// FPS con vsync a 60 dado un costo de [ms] (el más lento manda).
  static double fps(double ms) => ms <= 1000 / 60 ? 60 : 1000 / ms;
}
