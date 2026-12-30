// Traducido de features/building/data/fuse_swap.dart.
#nullable disable
namespace Worldloom.Features.Building.Data;


/// <summary>
/// Cómo se dibuja una pieza quieta de una obra unida (`construccion_v3.md`
/// §5 y §10). Dart puro.
/// </summary>
public sealed partial class FuseShow : DartEnum
{
    /// <summary>Va en la malla unida de su obra (no se dibuja suelta).</summary>
    public static readonly FuseShow Fused = new("fused", 0);
    /// <summary>
    /// La de antes sigue en la malla unida (otra máscara: un hueco con X)
    /// hasta que llega la nueva: no se dibuja suelta, así no pelean dos
    /// paredes en el mismo lugar (el parpadeo).
    /// </summary>
    public static readonly FuseShow WaitFused = new("waitFused", 1);
    /// <summary>Suelta, en su capa (recién puesta, elegida, se va).</summary>
    public static readonly FuseShow Loose = new("loose", 2);

    public static readonly DartList<FuseShow> Values = DartList<FuseShow>.Unmodifiable(new FuseShow[] { Fused, WaitFused, Loose });

    private FuseShow(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

public static partial class FuseSwap
{

    /// <summary>
    /// [baked]: la malla unida tiene esta misma versión de la pieza;
    /// [older]: tiene otra versión de la misma pieza (mismo id);
    /// [bakeable]: la pieza puede ir en la malla unida (quieta, sin elegir,
    /// sin animar, su obra no viaja).
    /// </summary>
    public static FuseShow Of(bool baked, bool older, bool bakeable)
    {
        if (!bakeable)
        {
            return FuseShow.Loose;
        }
        if (baked)
        {
            return FuseShow.Fused;
        }
        if (older)
        {
            return FuseShow.WaitFused;
        }
        return FuseShow.Loose;
    }
}
