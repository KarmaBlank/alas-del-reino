/// Capas de dibujo compartidas entre features (`Node.layers`).
///
/// Sirven para que el reflejo plano del agua no capture lo que no debe:
/// el propio mar (se reflejaría en sí mismo) ni las nubes (se dibujan en
/// una esfera pegada a la cámara real, que en el espejo no está).
abstract final class RenderLayers {
  static const ocean = 2;
  static const clouds = 4;
}
