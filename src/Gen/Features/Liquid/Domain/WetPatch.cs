// Traducido de features/liquid/domain/wet_patch.dart.
#nullable disable
namespace Worldloom.Features.Liquid.Domain;


/// <summary>
/// La tierra mojada donde se echó un balde (`water.md` §12.12): el agua
/// de celdas se escurre o se seca en segundos, pero el suelo queda oscuro
/// un rato más y se aclara de a poco (se absorbe). Dart puro.
/// </summary>
public partial class WetPatch
{
    /// <summary>
    /// Lo que tarda en crecer hasta su tamaño (s), su radio al nacer y el
    /// final (u).
    /// </summary>
    public const double GrowTime = 2.5;
    /// <summary>
    /// Lo que tarda en crecer hasta su tamaño (s), su radio al nacer y el
    /// final (u).
    /// </summary>
    public const double StartRadius = 0.35;
    /// <summary>
    /// Lo que tarda en crecer hasta su tamaño (s), su radio al nacer y el
    /// final (u).
    /// </summary>
    public const double FullRadius = 0.95;
    /// <summary>Lo que tarda en secarse después de que ya no hay agua encima (s).</summary>
    public const double DryTime = 25.0;
    /// <summary>Lo oscura que queda (alfa de la mancha).</summary>
    public const double Darkness = 0.42;
    /// <summary>Tope de manchas a la vez (la más vieja se va).</summary>
    public const long MaxPatches = 24;
    /// <summary>Cuándo cayó el agua (s del reloj del agua).</summary>
    public readonly double Born;
    /// <summary>
    /// Cuándo se vio agua de celdas por última vez encima (null: aún no se
    /// miró). Mientras haya agua, la mancha no se aclara.
    /// </summary>
    public double? WetAt;

    public WetPatch(double born)
    {
        this.Born = born;
    }

    /// <summary>El radio a [now] (crece rápido al principio: el charco se abre).</summary>
    public double Radius(double now)
    {
        double k = D.Clamp((double)((now - Born) / GrowTime), 0.0, 1.0);
        double e = 1L - (1L - k) * (1L - k);
        return StartRadius + (FullRadius - StartRadius) * e;
    }

    /// <summary>
    /// Lo oscura a [now]: entra en 0,2 s y se aclara en [dryTime] s desde
    /// que se fue el agua.
    /// </summary>
    public double Alpha(double now)
    {
        double enter = D.Clamp((double)((now - Born) / 0.2), 0.0, 1.0);
        double since = now - (WetAt ?? Born);
        double dry = 1L - D.Clamp((double)(since / DryTime), 0.0, 1.0);
        return Darkness * enter * dry * dry;
    }

    /// <summary>Ya se secó (se puede soltar).</summary>
    public bool Done(double now)
    {
        return now - Born > 0.3 && Alpha(now) <= 0.002;
    }
}
