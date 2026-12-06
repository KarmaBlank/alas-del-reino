import 'resource_nodes.dart';

/// Enlace con la escenografía (`recursos.md` §3), sin que una feature
/// importe a la otra:
///
/// - La escenografía (fase 2) pone en [trees] la fuente de sus árboles y
///   arbustos, con el id `(parche, capa, celda)` de cada uno.
/// - La fase 3 pone en [state] lo que se taló o tomó; la escenografía lo
///   lee para no dibujar lo talado, dibujar el tocón o escalar lo que
///   rebrota, y rearma solo cuando cambia `state.revision`.
abstract final class SceneryLink {
  static ResourceNodeSource? trees;
  static NodeStateView? state;
}
