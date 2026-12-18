/// Cómo se dibuja una pieza quieta de una obra unida (`construccion_v3.md`
/// §5 y §10). Dart puro.
enum FuseShow {
  /// Va en la malla unida de su obra (no se dibuja suelta).
  fused,

  /// La de antes sigue en la malla unida (otra máscara: un hueco con X)
  /// hasta que llega la nueva: no se dibuja suelta, así no pelean dos
  /// paredes en el mismo lugar (el parpadeo).
  waitFused,

  /// Suelta, en su capa (recién puesta, elegida, se va).
  loose,
}

abstract final class FuseSwap {
  /// [baked]: la malla unida tiene esta misma versión de la pieza;
  /// [older]: tiene otra versión de la misma pieza (mismo id);
  /// [bakeable]: la pieza puede ir en la malla unida (quieta, sin elegir,
  /// sin animar, su obra no viaja).
  static FuseShow of({
    required bool baked,
    required bool older,
    required bool bakeable,
  }) {
    if (!bakeable) return FuseShow.loose;
    if (baked) return FuseShow.fused;
    if (older) return FuseShow.waitFused;
    return FuseShow.loose;
  }
}
