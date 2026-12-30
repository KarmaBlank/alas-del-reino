// Traducido de features/sky/presentation/cel_style.dart.
#nullable disable
namespace Worldloom.Features.Sky.Presentation;


/// <summary>
/// Ajustes del cel shading (`lighting.md`): los usan el terreno, las rocas,
/// los árboles y el pasto (`Light()` de sus `.fmat`). Se cambian en vivo
/// desde el panel de ajustes.
/// </summary>
public partial class CelStyle
{
    /// <summary>0 = luz realista (degradé), 1 = cel shading completo.</summary>
    public static double Strength = 1.0;
    /// <summary>Ancho del borde entre luz y sombra (0,005 duro … 0,2 suave).</summary>
    public static double Softness = 0.1;
    /// <summary>Brillo de la franja intermedia, cerca del borde (0,3 … 1).</summary>
    public static double MidTone = 0.6;
    /// <summary>Fuerza del sol frente a la sombra (0,4 … 1,6).</summary>
    public static double SunGain = 0.8;
    /// <summary>Cuánto se enfría el color de la sombra (0 gris, 1 azul lavanda).</summary>
    public static double ShadowCool = 0.7;
    /// <summary>Colores planos (Wind Waker): 0 con moteado y vetas, 1 liso.</summary>
    public static double FlatColors = 0.6;
    /// <summary>Brillo de contorno (BotW) en las siluetas al sol.</summary>
    public static double Rim = 0.25;
    /// <summary>
    /// Acuarela (`pulido_visual.md` §2.3): cuánto se corre el borde
    /// luz/sombra con un ruido fijo al mundo (bandas que respiran).
    /// </summary>
    public static double Breathe = 0.6;
    /// <summary>Pigmento que se junta donde cambia el tono (borde oscuro).</summary>
    public static double Pigment = 0.6;
    /// <summary>Textura de papel y granulado en las sombras.</summary>
    public static double Paper = 0.5;
    /// <summary>La sombra toma el color propio (lavado húmedo).</summary>
    public static double Bleed = 0.5;
    /// <summary>Nubes blandas: bultos grandes sin el detalle fino (estilo TotK).</summary>
    public static double CloudSoft = 0.6;
    /// <summary>Nubes cálidas: sol dorado y sombra azul.</summary>
    public static double CloudWarm = 0.7;
    /// <summary>
    /// Cuenta los cambios: los renderers vuelven a pasar los valores solo
    /// cuando cambió algo.
    /// </summary>
    public static long Version = 0;

    /// <summary>Lo que recibe el shader de nubes (`paint` del pase de nubes, `shaders/clouds_raymarch.frag`).</summary>
    public static Vector4 CloudParams
    {
        get => Vector4.Create(CloudSoft, CloudWarm, 0.0, 0.0);
    }

    /// <summary>Vuelve todo a los valores con los que se diseñó el juego.</summary>
    public static void Reset()
    {
        Strength = 1.0;
        Softness = 0.1;
        MidTone = 0.6;
        SunGain = 0.8;
        ShadowCool = 0.7;
        FlatColors = 0.6;
        Rim = 0.25;
        Breathe = 0.6;
        Pigment = 0.6;
        Paper = 0.5;
        Bleed = 0.5;
        CloudSoft = 0.6;
        CloudWarm = 0.7;
        Changed();
    }

    public static void Changed()
    {
        Version++;
    }

    /// <summary>Pasa los ajustes a un material con los parámetros `cel*`.</summary>
    public static void ApplyTo(PreprocessedMaterial material)
    {
        var o1_ = material.Parameters;
        o1_.SetFloat("cel", Strength);
        o1_.SetFloat("cel_soft", Softness);
        o1_.SetFloat("cel_mid", MidTone);
        o1_.SetFloat("cel_gain", SunGain);
        o1_.SetFloat("cel_flat", FlatColors);
        o1_.SetFloat("cel_rim", Rim);
        o1_.SetVec4("cel_wc", Vector4.Create(Breathe, Pigment, Paper, Bleed));
        o1_.SetVec3("cel_shadow", Vector3.Create(1L - 0.55 * ShadowCool, 1L - 0.4 * ShadowCool, 1L - 0.02 * ShadowCool));
    }
}
