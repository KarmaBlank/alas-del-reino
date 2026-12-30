// Traducido de app/render_layers.dart.
#nullable disable
namespace Worldloom.App;


/// <summary>
/// Capas de dibujo compartidas entre features (`Node.layers`).
///
/// Sirven para que el reflejo plano del agua no capture lo que no debe:
/// el propio mar (se reflejaría en sí mismo) ni las nubes (se dibujan en
/// una esfera pegada a la cámara real, que en el espejo no está).
/// </summary>
public static partial class RenderLayers
{
    public const long Ocean = 2;
    public const long Clouds = 4;
}
