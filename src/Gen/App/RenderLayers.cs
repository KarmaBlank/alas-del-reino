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
    /// <summary>Las paredes, los hongos y sus halos de una cueva: solo los refleja su lago.</summary>
    public const long Caves = 8;
    /// <summary>
    /// La hierba: los lagos la reflejan; el mar no. Entre las olas no se
    /// distingue y era la mitad de ese reflejo (`rendimiento.md` §11).
    /// </summary>
    public const long Grass = 16;
}
