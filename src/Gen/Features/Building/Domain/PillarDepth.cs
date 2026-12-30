// Traducido de features/building/domain/pillar_depth.dart.
#nullable disable
namespace Worldloom.Features.Building.Domain;


/// <summary>
/// Cuánto baja un pilar de piedra bajo su pie hasta el terreno
/// (`construccion_v3.md` §2.1): va en la máscara de la pieza (el pilar no
/// tiene huecos), así el pilar es una sola pieza que llega justo al suelo,
/// con su basa hundida, en vez de quedar corto en el aire o hundido de
/// más. Dart puro.
/// </summary>
public static partial class PillarDepth
{
    /// <summary>De a cuánto se guarda (u del mundo).</summary>
    public const double Step = 0.02;
    /// <summary>Lo más que baja: lo que se hunde un cimiento (2 niveles y 0,2).</summary>
    public const double Max = 1.67;
    public static readonly long _top = 1 + D.Round((Max / Step));

    /// <summary>El pilar, el pilote y el cimiento de celda (bajan hasta el terreno).</summary>
    public static bool Applies(string type)
    {
        return (type == Pieces.PilarPiedra) || (type == Pieces.PiloteTronco) || (type == Pieces.CimientoPiedra);
    }

    /// <summary>
    /// La máscara para un pie a [gap] sobre el terreno (0 es «sin medir»:
    /// los pilares de antes, que bajan [max]).
    /// </summary>
    public static long MaskFor(double gap)
    {
        return 1 + D.Round((D.Clamp((double)gap, 0.0, Max) / Step));
    }

    /// <summary>Los postes que se apilan de a tramos: el pilar y el pilote.</summary>
    public static bool Post(string type)
    {
        return (type == Pieces.PilarPiedra) || (type == Pieces.PiloteTronco);
    }

    /// <summary>
    /// La máscara de una pieza puesta a mano a [gap] del terreno. Un poste
    /// mide un piso (`construccion_v3.md` §2.1): solo baja lo que le falta
    /// para tocar el suelo si es menos de otro piso; más arriba no se estira
    /// (va otro tramo debajo).
    /// </summary>
    public static long MaskAt(string type, double gap)
    {
        return (Post(type) && gap > BuildGrid.Level) ? MaskFor(0.0) : MaskFor(gap);
    }

    /// <summary>
    /// La de una copia ([PlanSeat.exact]) cuyo original bajaba [was]
    /// (la máscara, 0 si no se midió): llega al suelo si alcanza con lo que
    /// medía o con menos de un piso; si no, queda del largo del original.
    /// </summary>
    public static long MaskCopy(double gap, long was)
    {
        double @long = DepthOf(was);
        return MaskFor((gap <= @long || gap <= BuildGrid.Level) ? gap : @long);
    }

    /// <summary>Lo que baja bajo el pie, en u del mundo.</summary>
    public static double DepthOf(long mask)
    {
        return (mask <= 0) ? Max : (mask - 1) * Step;
    }

    public static bool Valid(long mask)
    {
        return mask >= 1 && mask <= _top;
    }
}

/// <summary>
/// La máscara de una pieza: huecos de pared (`WallHoles`) o lo que baja un
/// pilar ([PillarDepth]).
/// </summary>
public static partial class PieceMasks
{

    /// <summary>Si [mask] vale para [type] (0 siempre vale).</summary>
    public static bool Valid(string type, long mask)
    {
        return (mask == 0) || (PillarDepth.Applies(type) ? PillarDepth.Valid(mask) : WallHoles.Why(type, mask) is null);
    }

    /// <summary>Si [type] con [mask] se dibuja con una variante propia.</summary>
    public static bool Variant(string type, long mask)
    {
        return (mask != 0) && Valid(type, mask) && (PillarDepth.Applies(type) || (WallHoles.Holes(mask) != 0));
    }
}
